"""
Aus feinen Rastern werden Spielnetze: ein grobes Netz für die Form und eine Faltenkarte (Neigung, Farbe mit Verschattung) für alles Feine.
Alle Karten liegen gemeinsam in den Lagen „leute…“ des Stoffstapels. Achsen hier wie in Blender, Maße des Spiels; Reihen laufen von unten nach oben.
"""
import os, sys
import numpy as np
from scipy import ndimage as nd
import netz, stoffe

ERSTE = 43   # so viele Stofflagen liegen davor
N = 1024
RAND = 4

def norm(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)
def richtungen(p, rund, glatt=0):
    """Richtungen eines Rasters; zeigen nach außen, wenn die Spalten von oben gesehen gegen den Uhrzeiger laufen."""
    if glatt: p = weich(p, glatt, rund)
    du = (np.roll(p, -1, 1) - np.roll(p, 1, 1)) if rund else np.gradient(p, axis=1); dv = np.gradient(p, axis=0); n = np.cross(du, dv); leer = np.linalg.norm(n, axis=-1) < 1e-12; n = norm(n)
    if leer.any(): n[leer] = norm(nd.gaussian_filter(np.where(leer[..., None], 0, n), (2, 2, 0), mode=('nearest', 'wrap' if rund else 'nearest', 'nearest')))[leer]
    return n
def weich(p, s, rund): s = (s, s) if np.isscalar(s) else s; return nd.gaussian_filter(p, tuple(s) + (0,) * (p.ndim - 2), mode=('nearest', 'wrap' if rund else 'nearest') + ('nearest',) * (p.ndim - 2))

class Stueck:
    """
    p: Raster (R, C, 3) in Ruhelage. reihen, spalten: Zahl der groben Felder oder Liste feiner Nummern. knochen: (R, C, k) Gewichte oder Funktion p -> (a, b, w). bild: Bildgröße (Breite, Höhe).
    farbe: (R, C, 3) Verhältnis zur Grundfarbe; zone: (R, C) Nummer des Farbbereichs; glanz: (R, C) von 0 bis 1, 0,5 = wie der Stoff; web: Maßstab des Gewebes.
    """
    def __init__(s, name, p, knochen, reihen=14, spalten=24, bild=(192, 192), rund=True, da=None, farbe=None, zone=None, glanz=None, web=1.0, glatt=.35, verdecker=None, schatten=1.0, fein=.002, weite=.09, grob=2, innen=None):
        s.name, s.p, s.knochen, s.bild, s.rund, s.web, s.glatt, s.verdecker, s.schatten, s.fein, s.weite, s.grob = name, np.asarray(p, float), knochen, bild, rund, web, glatt, verdecker, schatten, fein, weite, grob; R, C, _ = s.p.shape
        s.da = np.ones((R, C), bool) if da is None else da; s.farbe = np.ones((R, C, 3)) if farbe is None else np.asarray(farbe, float); s.zone = np.zeros((R, C), int) if zone is None else zone; s.glanz = np.full((R, C), .5) if glanz is None else glanz; ende = C if rund else C - 1
        s.reihen = np.unique(np.round(np.linspace(0, R - 1, reihen + 1)).astype(int)) if np.isscalar(reihen) else np.asarray(sorted(set(reihen))); s.spalten = np.unique(np.round(np.linspace(0, ende, spalten + 1)).astype(int)) if np.isscalar(spalten) else np.asarray(sorted(set(spalten)))
        n = richtungen(s.p, rund, 2); m = s.p.mean(1, keepdims=True) if innen is None else np.asarray(innen, float)
        if (rund or innen is not None) and np.nanmean(np.einsum('ijk,ijk->ij', n, s.p - m)) < 0:   # Spalten laufen andersherum
            f = lambda x: x[:, ::-1]; s.p, s.da, s.farbe, s.zone, s.glanz = f(s.p), f(s.da), f(s.farbe), f(s.zone), f(s.glanz); s.spalten = np.asarray(sorted(set(C - c for c in s.spalten) | {0, C})) if rund else np.asarray(sorted(C - 1 - c for c in s.spalten))
            if not callable(knochen): s.knochen = f(knochen)

    fest = False   # True: Kanten bleiben beim Glätten genau, wo sie sind (Nähte, an denen zwei Seiten zusammenstoßen)
    def glaetten(s, ab):
        if not s.fest: return weich(s.p, ab, s.rund)
        r = [int(4 * a) + 1 for a in ab]; r = [min(r[0], s.p.shape[0] - 1), min(r[1], s.p.shape[1] - 1)]; q = np.pad(s.p, ((r[0], r[0]), (r[1], r[1]), (0, 0)), mode='reflect', reflect_type='odd'); return nd.gaussian_filter(q, (ab[0], ab[1], 0))[r[0]:-r[0], r[1]:-r[1]]
    def verdeckung(s, n):
        """Anteil des freien Himmels je Rasterpunkt; Strahlen gegen das Stück selbst und den Verdecker."""
        from mathutils.bvhtree import BVHTree
        from mathutils import Vector
        R, C, _ = s.p.shape; idx = np.arange(R * C).reshape(R, C); f = []; e = C if s.rund else C - 1; j2 = (np.arange(C) + 1) % C; a, b, c, d = idx[:-1, :e], idx[:-1, j2][:, :e], idx[1:, j2][:, :e], idx[1:, :e]; gut = (s.da[:-1, :e] & s.da[:-1, j2][:, :e] & s.da[1:, j2][:, :e] & s.da[1:, :e]); f = np.stack([a[gut], b[gut], c[gut], d[gut]], 1).tolist(); v = s.p.reshape(-1, 3)
        if s.verdecker is not None: vv, vf = s.verdecker; f += [tuple(i + len(v) for i in g) for g in vf]; v = np.r_[v, vv]
        baum = BVHTree.FromPolygons(v.tolist(), f); st = max(1, round(min(R, C) / 48)); ri, ci = np.arange(0, R, st), np.arange(0, C, st); rng = np.random.default_rng(5); z = 40; u1, u2 = (np.arange(z) + .5) / z, (np.arange(z) * .61803) % 1; rr = np.sqrt(u1); lo = np.stack([rr * np.cos(2 * np.pi * u2), rr * np.sin(2 * np.pi * u2), np.sqrt(1 - u1)], 1); aus = np.ones((len(ri), len(ci)))
        for i, r in enumerate(ri):
            for j, q in enumerate(ci):
                if not s.da[r, q]: continue
                m = n[r, q]; t = np.cross(m, [0, 0, 1] if abs(m[2]) < .9 else [1, 0, 0]); t /= np.linalg.norm(t); k = np.cross(m, t); w = lo @ np.stack([t, k, m]); o = Vector(s.p[r, q] + m * s.fein * .8); summe = 0
                for x in w.tolist():
                    h = baum.ray_cast(o, x, s.weite)
                    if h[3] is not None: summe += 1 - h[3] / s.weite * .7
                aus[i, j] = 1 - summe / z
        aus = nd.gaussian_filter(aus, .6, mode=('nearest', 'wrap' if s.rund else 'nearest')); return nd.map_coordinates(np.c_[aus, aus[:, :1]] if s.rund else aus, np.meshgrid(np.arange(R) / st, np.arange(C) / st, indexing='ij'), order=1, mode='nearest')

    def fertig(s):
        """Rechnet Netz und Karte aus."""
        R, C, _ = s.p.shape; rund = s.rund; p = s.p; n = richtungen(p, rund); ab = (np.median(np.diff(s.reihen)) * s.glatt, np.median(np.diff(s.spalten)) * s.glatt); ps = s.glaetten(ab); ns = richtungen(ps, rund, 0)
        ao = s.verdeckung(n); hoehe = np.einsum('ijk,ijk->ij', p - weich(p, 5, rund), n); kehle = np.tanh(hoehe / s.fein); licht = np.clip(1 - s.schatten * .85 * (1 - ao) ** 1.15, .22, 1) * (1 + .16 * s.schatten * kehle); farbe = s.farbe * licht[..., None]
        # grobes Netz
        ri, ci = s.reihen, s.spalten; cm = ci % C; P = ps[np.ix_(ri, cm)]; NN = norm(ns[np.ix_(ri, cm)]); s.P, s.NN = P, NN
        # Karte: für jeden Bildpunkt die feine Richtung im Rahmen des groben Dreiecks
        w, h = s.bild; e = C if rund else C - 1; t = (1 - (np.arange(h) + .5) / h) * (R - 1); c = (np.arange(w) + .5) / w * e; i = np.clip(np.searchsorted(ri, t, 'right') - 1, 0, len(ri) - 2); j = np.clip(np.searchsorted(ci, c, 'right') - 1, 0, len(ci) - 2); ft = ((t - ri[i]) / (ri[i + 1] - ri[i]))[:, None]; fs = ((c - ci[j]) / (ci[j + 1] - ci[j]))[None, :]; I, J = np.meshgrid(i, j, indexing='ij'); unten = ft <= fs
        ga, gb, gc, gd = np.where(unten, 1 - fs, 1 - ft), np.where(unten, fs - ft, 0), np.where(unten, ft, fs), np.where(unten, 0, ft - fs); a, b, cc, d = (I, J), (I, J + 1), (I + 1, J + 1), (I + 1, J); nl = norm(ga[..., None] * NN[a] + gb[..., None] * NN[b] + gc[..., None] * NN[cc] + gd[..., None] * NN[d])
        T = np.where(unten[..., None], P[b] - P[a], P[cc] - P[d]); hoch = np.where(unten[..., None], P[cc] - P[b], P[d] - P[a]); T = norm(T - nl * np.sum(T * nl, -1, keepdims=True)); B = np.cross(nl, T); B *= np.where(np.sum(B * hoch, -1, keepdims=True) < 0, -1, 1)
        def hol(x): x = x if x.ndim == 3 else x[..., None]; y = np.concatenate([x, x[:, :1]], 1) if rund else x; g = np.meshgrid(t, c, indexing='ij'); return np.stack([nd.map_coordinates(y[..., k], g, order=1, mode='nearest') for k in range(x.shape[2])], -1)
        nf = norm(hol(n)); s.tx, s.ty = np.clip(np.sum(nf * T, -1), -.97, .97), np.clip(np.sum(nf * B, -1), -.97, .97); s.bf = hol(farbe); s.bg = hol(s.glanz)[..., 0]
        # Bildlage des Gewebes: Umfang und Höhe in Feldern
        lu = np.linalg.norm(np.diff(ps[:, np.r_[0:C, 0] if rund else np.arange(C)], axis=1), axis=2).sum(1); lv = np.r_[0, np.cumsum(np.linalg.norm(np.diff(ps, axis=0), axis=2).mean(1))]; s.gw = (np.median(lu) * s.web, lv * s.web)
        return s

    def teile(s, platz):
        """Netzteile für das Spiel: das genaue und das grobe (Name mit ~). platz: (Lage, x, y) der Karte."""
        lage, x0, y0 = platz; R, C, _ = s.p.shape; aus = []; w, h = s.bild; e = C if s.rund else C - 1
        for stufe in (1, s.grob):
            zi, zj = np.arange(len(s.reihen)), np.arange(len(s.spalten))
            if stufe > 1: zi = np.unique(np.r_[zi[::stufe], zi[-1]]); zj = np.unique(np.r_[zj[::stufe], zj[-1]])
            ri, ci = s.reihen[zi], s.spalten[zj]; cm = ci % C; P, NN = s.P[np.ix_(zi, zj)], s.NN[np.ix_(zi, zj)]; r, c = len(ri), len(ci); fu = (x0 + ci / e * w) / N; fv = (y0 + (1 - ri / (R - 1)) * h) / N; U = np.stack([np.broadcast_to(ci / e * s.gw[0], (r, c)), np.broadcast_to(s.gw[1][-1] - s.gw[1][ri][:, None], (r, c))], -1); F = np.stack([np.broadcast_to(fu, (r, c)), np.broadcast_to(fv[:, None], (r, c))], -1)
            if callable(s.knochen): ka, kb, kw = s.knochen(P)
            else: ka, kb, kw = zwei(s.knochen[np.ix_(ri, cm)])
            idx = np.arange(r * c).reshape(r, c); a, b, cc, d = idx[:-1, :-1], idx[:-1, 1:], idx[1:, 1:], idx[1:, :-1]; gut = np.zeros((r - 1, c - 1), bool); zone = np.zeros((r - 1, c - 1), int)
            for i in range(r - 1):
                for j in range(c - 1): mi, mj = (ri[i] + ri[i + 1]) // 2, ((ci[j] + ci[j + 1]) // 2) % C; gut[i, j] = s.da[mi, mj]; zone[i, j] = s.zone[mi, mj]
            tri = []; zz = []
            for i, j in zip(*np.where(gut)): tri += [(a[i, j], b[i, j], cc[i, j]), (a[i, j], cc[i, j], d[i, j])]; zz += [zone[i, j]] * 2
            tri = np.array(tri).reshape(-1, 3); zz = np.array(zz); q = P.reshape(-1, 3); nn = NN.reshape(-1, 3); fl = lambda v: v.reshape(r * c, -1); k = tri.ravel()
            # Zone gilt je Dreieck: Ecken daher einzeln schreiben, netz.verschmelzen fasst Gleiches zusammen
            sp = lambda v: np.stack([-v[:, 0], v[:, 2], -v[:, 1]], 1); farbe = np.stack([np.repeat(zz, 3) / 255, np.repeat(ci / e, 1)[k % c], (ri / (R - 1))[k // c], np.ones(len(k))], 1)
            t = netz.teil(s.name + ('' if stufe == 1 else '~'), sp(q[k]), sp(nn[k]), np.arange(len(k)).reshape(-1, 3)[:, [0, 2, 1]], fl(U)[k], farbe, tuple(np.asarray(x).reshape(-1)[k] for x in (ka, kb, kw))); t['f'] = fl(F)[k]; t['lage'] = ERSTE + lage; aus.append(t)
        return aus

def zwei(g):
    """Die beiden stärksten Knochen je Punkt."""
    o = np.argsort(-g, -1); a, b = o[..., 0], o[..., 1]; wa, wb = np.take_along_axis(g, o[..., :1], -1)[..., 0], np.take_along_axis(g, o[..., 1:2], -1)[..., 0]; w = wb / np.maximum(wa + wb, 1e-9); return a, np.where(w < .004, a, b), np.where(w < .004, 0, w)

def packen(stuecke):
    """Verteilt die Karten in Regalen auf Lagen; liefert Name -> (Lage, x, y)."""
    o = {}; lage = x = y = zeile = 0
    for s in sorted(stuecke, key=lambda s: (-s.bild[1], -s.bild[0])):
        w, h = s.bild[0] + 2 * RAND, s.bild[1] + 2 * RAND
        if x + w > N: x = 0; y += zeile; zeile = 0
        if y + h > N: lage += 1; x = y = zeile = 0
        o[s.name] = (lage, x + RAND, y + RAND); x += w; zeile = max(zeile, h)
    return o, lage + 1

def schreiben(datei, stuecke, erste=0):
    """Karten in Stofflagen, Netze in formen/<datei>.netz."""
    from PIL import Image
    frei = [s for s in stuecke if s.bild is None]; leihen = [s for s in stuecke if getattr(s, 'leiht', None)]; stuecke = [s for s in stuecke if s.bild is not None and not getattr(s, 'leiht', None)]; ort, zahl = packen(stuecke); lagen = [(np.full((N, N, 3), .5), np.full((3, N, N), .5)) for _ in range(zahl)]; teile = []
    for s in stuecke:
        l, x, y = ort[s.name]; w, h = s.bild; q = lambda b: np.pad(np.pad(b, ((RAND, RAND), (0, 0)) + ((0, 0),) * (b.ndim - 2), mode='edge'), ((0, 0), (RAND, RAND)) + ((0, 0),) * (b.ndim - 2), mode='wrap' if s.rund else 'edge'); sl = (slice(y - RAND, y + h + RAND), slice(x - RAND, x + w + RAND)); f, g = lagen[l]
        f[sl] = np.sqrt(np.clip(q(s.bf), 0, 4) / 4); g[0][sl] = q(s.tx) * .5 + .5; g[1][sl] = q(s.ty) * .5 + .5; g[2][sl] = q(s.bg); teile += s.teile((l + erste, x, y))
    for s in leihen: l, x, y = ort[s.leiht]; teile += s.teile((l + erste, x, y))
    for s in frei: teile += s.teile()
    b8 = lambda v: (np.clip(v, 0, 1) * 255 + .5).astype('uint8')
    for i, (f, g) in enumerate(lagen):
        nr = ERSTE + erste + i; name = f'{nr:02d}-{datei}{i}'; Image.fromarray(b8(f)).save(f'{stoffe.ZIEL}/{name}.farbe', 'WEBP', quality=90, method=6); Image.fromarray(b8(g.reshape(3 * N, N))).save(f'{stoffe.ZIEL}/{name}.form', 'WEBP', quality=90, method=6)
    netz.schreibe(datei, teile); print(zahl, 'Lagen', flush=True); return zahl

class Frei:
    """Netz ohne Karte (Hände, Kleinteile): Ecken, Dreiecke, Verschattung aus dem feinen Netz. knochen: (a, b, w) je Ecke oder ein Knochen."""
    def __init__(s, name, p, t, knochen, fein=None, farbe=None, zone=None, weite=.02, stark=.8, grob=None, web=1.0): s.name, s.p, s.t, s.knochen, s.fein, s.farbe, s.zone, s.weite, s.stark, s.grob, s.web, s.bild = name, np.asarray(p, float), np.asarray(t), knochen, fein, farbe, zone, weite, stark, grob, web, None
    def fertig(s):
        from mathutils.bvhtree import BVHTree
        s.n = _eckrichtung(s.p, s.t); v, f = s.fein if s.fein is not None else (s.p, s.t); baum = BVHTree.FromPolygons(np.asarray(v).tolist(), [tuple(int(i) for i in g) for g in f]); z = 48; u1, u2 = (np.arange(z) + .5) / z, (np.arange(z) * .61803) % 1; r = np.sqrt(u1); lo = np.stack([r * np.cos(2 * np.pi * u2), r * np.sin(2 * np.pi * u2), np.sqrt(1 - u1)], 1); s.ao = np.ones(len(s.p))
        for i, (q, m) in enumerate(zip(s.p, s.n)):
            t = np.cross(m, [0, 0, 1] if abs(m[2]) < .9 else [1, 0, 0]); t /= np.linalg.norm(t); w = lo @ np.stack([t, np.cross(m, t), m]); o = (q + m * s.weite * .08).tolist(); e = 0
            for x in w.tolist():
                h = baum.ray_cast(o, x, s.weite); e += 0 if h[3] is None else 1 - h[3] / s.weite * .7
            s.ao[i] = 1 - e / z
        return s
    def teile(s, platz=None):
        aus = []
        for stufe, (p, t, n, ao) in enumerate([(s.p, s.t, s.n, s.ao)] + ([s.grob] if s.grob is not None else [])):
            k = np.asarray(t).ravel(); sp = lambda v: np.stack([-v[:, 0], v[:, 2], -v[:, 1]], 1); a, b, w = s.knochen if isinstance(s.knochen, tuple) else (np.full(len(p), s.knochen), np.full(len(p), s.knochen), np.zeros(len(p))); zz = np.repeat(np.asarray(s.zone), 3) / 255 if s.zone is not None and stufe == 0 else np.zeros(len(k)); hell = np.clip(1 - s.stark * (1 - ao), .25, 1); uv = np.stack([p[:, 0] + p[:, 1], -p[:, 2]], 1) * s.web
            aus.append(netz.teil(s.name + ('~' if stufe else ''), sp(p[k]), sp(n[k]), np.arange(len(k)).reshape(-1, 3)[:, [0, 2, 1]], uv[k], np.stack([zz, np.zeros(len(k)), np.zeros(len(k)), hell[k]], 1), (np.asarray(a)[k], np.asarray(b)[k], np.asarray(w)[k])))
        return aus
def _eckrichtung(p, t):
    n = np.zeros_like(p); a, b, c = p[t[:, 0]], p[t[:, 1]], p[t[:, 2]]; f = np.cross(b - a, c - a)
    for i in range(3): np.add.at(n, t[:, i], f)
    return norm(n)
