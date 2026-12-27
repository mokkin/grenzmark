"""
Tiere: Reitpferd, Zugpferd, Hirsch und Hirschkuh aus gemeinfreien Vorlagen (siehe README), Eber und Schaf aus eigener Form. Ergebnis: formen/tiere.netz und die Stofflagen „tiere…“.
Aufruf: python tiere.py          alles zusammensetzen (fehlende Teile vorher rechnen)
        python tiere.py NAME …   nur diese Teile neu rechnen
Achsen wie in Blender: x = linke Seite des Tieres, −y = vorn, z = oben; Boden bei z = 0, Maße des Spiels.
Farben je Ecke: r = Abzeichen (0–200 dunkle Gliedmaßen, darüber feste Bereiche: 210 Huf, 230 nackte Haut, 250 Horn), g = weiße Zeichnung, b = natürliche Helligkeit (128 = Mittel), a = Verschattung.
"""
import os, sys, pickle, subprocess, time
import numpy as np
from scipy import ndimage as nd, sparse as sp
from scipy.sparse.linalg import splu
from scipy.spatial import cKDTree
import quellen, netz, relief
from relief import norm

LAGER = f'{quellen.LAGER}/tierkammer'
KN = {n: i for i, n in enumerate(('Rumpf', 'Kruppe', 'Hals', 'Hals2', 'Kopf', 'OhrL', 'OhrR', 'Schweif', 'Schweif2', 'Schweif3', 'Maehne', 'Maehne2'))}
for i, s in enumerate(('VL', 'VR', 'HL', 'HR')):
    for j, t in enumerate(('Ober', 'Unter', 'Roehre', 'Huf')): KN[t + s] = 12 + i * 4 + j
ZAHL = 28; HUF, HAUT, HORN = 210, 230, 250
TEILE = {}
def teil(f): TEILE[f.__name__] = f; return f
def stufe(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def berg(x, m, s): return np.exp(-((x - m) / s) ** 2)
def drin(p, ecken):
    """Liegt ein Punkt der Seitenansicht (y, z) in einem Vieleck?"""
    y, z = p[:, 1], p[:, 2]; o = np.zeros(len(p), bool); e = np.asarray(ecken, float)
    for (a, b), (c, d) in zip(e, np.roll(e, -1, 0)):
        m = ((b > z) != (d > z)); o ^= m & (y < (c - a) * (z - b) / np.where(d == b, 1e-9, d - b) + a)
    return o

# ---- Netze ------------------------------------------------------------------------------------------------------------------------------------
def lade(pfad, namen, rund=0):
    """Ecken, Flächen und Bildlagen (je Flächenecke) der genannten Netze einer Vorlage (Name oder Pfad); rund = so oft geglättet unterteilt. Skripte der Datei bleiben aus."""
    import bpy
    if pfad in quellen.TIERE: pfad = quellen.tier(pfad)
    if pfad.endswith('.blend'): bpy.ops.wm.open_mainfile(filepath=pfad, load_ui=False, use_scripts=False)
    else: bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.wm.obj_import(filepath=pfad)
    aus = {}
    for n in namen:
        o = bpy.data.objects[n]; m = np.array(o.matrix_world)
        if rund: o.modifiers.clear(); d = o.modifiers.new('g', 'SUBSURF'); d.levels = d.render_levels = rund; d.uv_smooth = 'PRESERVE_BOUNDARIES'
        o_ = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data if rund else o.data; v = np.zeros(len(o_.vertices) * 3); o_.vertices.foreach_get('co', v); v = v.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]; u = np.zeros(len(o_.loops) * 2); (o_.uv_layers.active.data.foreach_get('uv', u) if o_.uv_layers.active else None); aus[n] = (v, [tuple(f.vertices) for f in o_.polygons], u.reshape(-1, 2))
    return aus
def bilddaten(name):
    """Eingebettetes Bild der zuletzt geöffneten Vorlage als Feld."""
    import bpy
    b = bpy.data.images[name]; a = np.zeros(b.size[0] * b.size[1] * b.channels, 'float32'); b.pixels.foreach_get(a); return a.reshape(b.size[1], b.size[0], b.channels)[::-1, :, :3]
def dreiecke(f, uv):
    t, u = [], []; k = 0
    for g in f:
        for i in range(1, len(g) - 1): t.append((g[0], g[i], g[i + 1])); u.append((k, k + i, k + i + 1))
        k += len(g)
    return np.array(t), uv[np.array(u)]
def kanten(t): return np.unique(np.sort(np.r_[t[:, :2], t[:, 1:], t[:, [2, 0]]], 1), axis=0)
def verteilen(p, t, w, radius):
    """Lässt Werte über die Haut auseinanderlaufen; radius (je Ecke oder fest) = Weite des Übergangs."""
    e = kanten(t); r = np.broadcast_to(np.asarray(radius, float), len(p)); l = np.linalg.norm(p[e[:, 0]] - p[e[:, 1]], axis=1); c = .5 * (r[e[:, 0]] ** 2 + r[e[:, 1]] ** 2) / np.maximum(l, np.median(l) * .25) ** 2 * .25; n = len(p); W = sp.coo_matrix((np.r_[c, c], (np.r_[e[:, 0], e[:, 1]], np.r_[e[:, 1], e[:, 0]])), shape=(n, n)).tocsc(); A = sp.eye(n, format='csc') + sp.diags(np.asarray(W.sum(1)).ravel(), format='csc') - W; return splu(A.tocsc()).solve(np.asarray(w, float).reshape(n, -1))
def eckrichtung(p, t):
    """Richtungen, gewichtet nach dem Winkel des Dreiecks an der Ecke."""
    n = np.zeros_like(p); a = p[t]; f = norm(np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]))
    for i in range(3): u, v = norm(a[:, (i + 1) % 3] - a[:, i]), norm(a[:, (i + 2) % 3] - a[:, i]); np.add.at(n, t[:, i], f * np.arccos(np.clip((u * v).sum(1), -1, 1))[:, None])
    return norm(n)
def freiheit(p, n, v, f, weite, z=48):
    """Anteil des freien Himmels je Punkt."""
    from mathutils.bvhtree import BVHTree
    b = BVHTree.FromPolygons(np.asarray(v).tolist(), np.asarray(f).tolist()); u1, u2 = (np.arange(z) + .5) / z, (np.arange(z) * .61803) % 1; r = np.sqrt(u1); lo = np.stack([r * np.cos(2 * np.pi * u2), r * np.sin(2 * np.pi * u2), np.sqrt(1 - u1)], 1); o = np.ones(len(p))
    for i, (q, m) in enumerate(zip(p, n)):
        t = np.cross(m, [0, 0, 1] if abs(m[2]) < .9 else [1, 0, 0]); t /= np.linalg.norm(t); w = lo @ np.stack([t, np.cross(m, t), m]); a = (q + m * weite * .02).tolist(); s = 0
        for x in w.tolist():
            h = b.ray_cast(a, x, weite); s += 0 if h[3] is None else 1 - h[3] / weite * .8
        o[i] = 1 - s / z
    return o

# ---- Haltung ----------------------------------------------------------------------------------------------------------------------------------
def drehung(grad):
    """Drehung in der Seitenansicht; positiv hebt, was vorn liegt, und führt Hängendes nach vorn."""
    w = np.radians(-grad); return np.array([[1, 0, 0], [0, np.cos(w), -np.sin(w)], [0, np.sin(w), np.cos(w)]])
def stellen(p, W, gelenke, winkel):
    """Bringt ein Netz mit weichen Gewichten in eine neue Haltung. winkel: Name -> Grad gegenüber dem Vorgänger. Liefert Punkte und Gelenke."""
    M = {}; eltern = dict(Hals='Rumpf', Hals2='Hals', Kopf='Hals2', OhrL='Kopf', OhrR='Kopf', Maehne='Hals', Maehne2='Hals2', Schweif='Kruppe', Schweif2='Schweif', Schweif3='Schweif2')
    for s in ('VL', 'VR', 'HL', 'HR'): eltern.update({'Ober' + s: 'Rumpf' if s[0] == 'V' else 'Kruppe', 'Unter' + s: 'Ober' + s, 'Roehre' + s: 'Unter' + s, 'Huf' + s: 'Roehre' + s})
    def lage(n):
        if n not in M:
            R, o = lage(eltern[n]) if n in eltern else (np.eye(3), np.zeros(3)); g = gelenke[KN[n]]; r = drehung(winkel.get(n, winkel.get(n[:-1], 0) if n[-2:] in ('VL', 'VR', 'HL', 'HR') else 0)); M[n] = (R @ r, R @ (g - r @ g) + o)
        return M[n]
    q = np.zeros_like(p); neu = gelenke.copy()
    for n, i in KN.items(): R, o = lage(n); q += W[:, i:i + 1] * (p @ R.T + o); neu[i] = R @ gelenke[i] + o
    return q, neu
def zwei(W):
    """Nur die beiden stärksten Knochen; der Übergang wird dabei so nachgezogen, dass ein dritter nicht springt."""
    o = np.argsort(-W, 1); w = np.take_along_axis(W, o[:, :3], 1); a, b = np.maximum(w[:, 0] - w[:, 2], 1e-6), np.maximum(w[:, 1] - w[:, 2], 0); s = b / (a + b); return o[:, 0], np.where(s < .004, o[:, 0], o[:, 1]), np.where(s < .004, 0, s)

# ---- Fellkarte --------------------------------------------------------------------------------------------------------------------------------
def abdruck(uv, w, h):
    """Für jeden Bildpunkt das Dreieck, das ihn trägt, und die Anteile seiner Ecken. uv: (m, 3, 2), v nach oben; Lücken übernehmen den nächsten Rand."""
    from PIL import Image, ImageDraw
    q = np.stack([uv[..., 0] * w, (1 - uv[..., 1]) * h], -1); im = Image.new('I', (w, h), -1); d = ImageDraw.Draw(im)
    for i, e in enumerate(q): d.polygon([(x - .5, y - .5) for x, y in e], fill=i)
    nr = np.asarray(im).copy(); da = nr >= 0; k = nd.distance_transform_edt(~da, return_distances=False, return_indices=True); nr = nr[k[0], k[1]]; e = q[nr]; y, x = np.meshgrid(np.arange(h) + .5, np.arange(w) + .5, indexing='ij'); a, b, c = e[..., 0, :], e[..., 1, :], e[..., 2, :]; det = (b[..., 0] - a[..., 0]) * (c[..., 1] - a[..., 1]) - (c[..., 0] - a[..., 0]) * (b[..., 1] - a[..., 1]); det = np.where(abs(det) < 1e-9, 1e-9, det)
    u = ((x - a[..., 0]) * (c[..., 1] - a[..., 1]) - (c[..., 0] - a[..., 0]) * (y - a[..., 1])) / det; v = ((b[..., 0] - a[..., 0]) * (y - a[..., 1]) - (x - a[..., 0]) * (b[..., 1] - a[..., 1])) / det; g = np.clip(np.stack([1 - u - v, u, v], -1), 0, 1); return nr, g / g.sum(-1, keepdims=True), da
def auftragen(werte, t, nr, g): return np.einsum('hwk,hwkc->hwc', g, np.asarray(werte, float).reshape(len(werte), -1)[t[nr]])
def ablesen(bild, t, nr, g, da, n):
    """Mittlere Farbe des Bildes je Ecke."""
    k = np.take_along_axis(t[nr], g.argmax(-1)[..., None], -1)[..., 0][da]; z = np.bincount(k, minlength=n); return np.stack([np.bincount(k, bild[..., c][da], n) for c in range(bild.shape[-1])], 1) / np.maximum(z, 1)[:, None], z
def groesse(b, w, h):
    from PIL import Image
    return np.stack([np.asarray(Image.fromarray(b[..., k].astype('float32')).resize((w, h), Image.LANCZOS)) for k in range(b.shape[-1])], -1)

class Fell:
    """Haut eines Tieres: p, t, uv (je Dreiecksecke), W (volle Gewichte), farbe (n, 4) in 0–255, Karten für Farbe (Verhältnis), Neigung und Glanz. Anteile = Dreiecke der genauen und der groben Fassung."""
    rund = False; leiht = None   # leiht: Name des Tieres, dessen Karte mitbenutzt wird
    def __init__(s, name, p, t, uv, W, farbe, ton, neigung, glanz, anteile=(1, .15)): s.name, s.p, s.t, s.uv, s.W, s.farbe, s.bf, s.tx, s.ty, s.bg, s.anteile = name, p, t, uv, W, farbe, ton, neigung[..., 0], neigung[..., 1], glanz, anteile; s.bild = (ton.shape[1], ton.shape[0]); s.n = eckrichtung(p, t); s.varianten = {}   # Name -> Prüfung (Ecken, Richtungen), welche Dreiecke bleiben
    def fassung(s, anteil):
        """Weniger Dreiecke; Richtung, Farbe und Gewichte kommen vom genauen Netz."""
        if anteil >= 1: return s.p[s.t], s.n[s.t], s.uv, s.farbe[s.t], s.W[s.t], s.t
        import bpy
        from mathutils.bvhtree import BVHTree
        bpy.ops.wm.read_factory_settings(use_empty=True); m = bpy.data.meshes.new('m'); m.from_pydata(s.p.tolist(), [], s.t.tolist()); l = m.uv_layers.new(name='u'); l.data.foreach_set('uv', s.uv.reshape(-1).astype('float32')); o = bpy.data.objects.new('o', m); bpy.context.scene.collection.objects.link(o); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = anteil; d.use_collapse_triangulate = True; e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; e.calc_loop_triangles(); v = np.array([x.co for x in e.vertices]); t = np.array([x.vertices for x in e.loop_triangles]); lo = np.array([x.loops for x in e.loop_triangles]); u = np.zeros(len(e.loops) * 2); e.uv_layers.active.data.foreach_get('uv', u); u = u.reshape(-1, 2)[lo]
        b = BVHTree.FromPolygons(s.p.tolist(), s.t.tolist()); n, f, w = [], [], []
        for q in v.tolist():
            h, _, i, _ = b.find_nearest(q); a, c, d_ = s.p[s.t[i]]; e0, e1, e2 = c - a, d_ - a, np.array(h) - a; d00, d01, d11, d20, d21 = e0 @ e0, e0 @ e1, e1 @ e1, e2 @ e0, e2 @ e1; x = max(d00 * d11 - d01 * d01, 1e-18); y, z = (d11 * d20 - d01 * d21) / x, (d00 * d21 - d01 * d20) / x; g = np.clip([1 - y - z, y, z], 0, 1); g /= g.sum(); k = s.t[i]; n.append(g @ s.n[k]); f.append(g @ s.farbe[k]); w.append(g @ s.W[k])
        return v[t], norm(np.array(n))[t], u, np.array(f)[t], np.array(w)[t], t
    def fassungen(s):
        for i, anteil in enumerate(s.anteile):
            f = s.fassung(anteil); yield s.name, i, f
            for name, frei in s.varianten.items(): k = frei(f[0], f[1]); yield name, i, tuple(x[k] for x in f)
    def teile(s, platz):
        lage, x0, y0 = platz; w, h = s.bild; sicht = lambda v: np.stack([-v[..., 0], v[..., 2], -v[..., 1]], -1).reshape(-1, 3); aus = []
        for name, stufe_, (p, n, uv, f, W, t) in s.fassungen():
            a, b, g = zwei(W.reshape(-1, ZAHL)); u, v = uv[..., 0].ravel(), 1 - uv[..., 1].ravel(); r = netz.teil(name + ('~' if stufe_ else ''), sicht(p), sicht(n), np.arange(len(p) * 3).reshape(-1, 3)[:, [0, 2, 1]], np.stack([u, v], 1) * 2, np.clip(f.reshape(-1, 4), 0, 255) / 255, (a, b, g)); r['f'] = np.stack([(x0 + u * w) / relief.N, (y0 + v * h) / relief.N], 1); r['lage'] = relief.ERSTE + lage; aus.append(r)
        return aus
class Gelenke:
    """Gelenkpunkte eines Skeletts, als Ecken der Reihe nach abgelegt (Reihenfolge = Dreiecksliste); danach folgen weitere benannte Punkte."""
    bild = None
    def __init__(s, name, punkte): s.name, s.q = name, np.asarray(punkte, float)
    def teile(s, platz=None):
        q = s.q; fehlt = -len(q) % 3; q = np.r_[q, q[:1] + np.arange(1, fehlt + 1)[:, None] * [0, 0, .01]]; k = np.stack([-q[:, 0], q[:, 2], -q[:, 1]], 1); return [netz.teil(s.name, k, np.tile([0, 1., 0], (len(k), 1)), np.arange(len(k)).reshape(-1, 3), None, np.stack([np.arange(len(k)) / 255] + [np.ones(len(k))] * 3, 1))]

def sohlen(p, W, G):
    """Je Bein Zehe und Ferse am Boden: Um sie rollt der Huf ab."""
    aus = []
    for b in ('VL', 'VR', 'HL', 'HR'): i = KN['Huf' + b]; q = p[W[:, i] > .6]; q = q[q[:, 2] < q[:, 2].min() + .02 * (G[i][2] / .1)]; aus += [(G[i][0], q[:, 1].min() * .85 + q[:, 1].max() * .15, 0), (G[i][0], q[:, 1].max() * .85 + q[:, 1].min() * .15, 0)]
    return np.array(aus)

# ---- Augen und Haare --------------------------------------------------------------------------------------------------------------------------
def augen(name, mitten, r, blick):
    """Zwei glänzende Halbkugeln; Bereich 1 = Lichtpunkt."""
    P, T_, Z = [], [], []; b, h = 10, 6
    for c, s in zip(mitten, (1, -1)):
        d = norm(np.array(blick) * [s, 1, 1]); q = norm(np.cross([0, 0, 1], d)); o = np.cross(d, q); a0 = len(P); licht = norm(d + .45 * o + .25 * q * s)
        for i in range(h):
            w = i / (h - 1) * np.pi * .52
            for j in range(b): u = 2 * np.pi * j / b; P.append(c + r * (np.cos(w) * d + np.sin(w) * (np.cos(u) * q + np.sin(u) * o)))
        for i in range(h - 1):
            for j in range(b): a, e = a0 + i * b + j, a0 + i * b + (j + 1) % b; T_ += [(a, a + b, e + b), (a, e + b, e)]; Z += [0, 0]
        a0 = len(P); m = c + r * 1.015 * licht; q, o = norm(np.cross(licht, [0, 0, 1])), norm(np.cross(licht, q)); P += [m + r * .24 * (np.cos(u) * q + np.sin(u) * o) for u in np.arange(6) * np.pi / 3]; k = np.arange(6); v = np.cross(P[a0 + 1] - m, P[a0 + 2] - m) @ licht > 0; T_ += [(a0, a0 + i, a0 + i + 1) if v else (a0, a0 + i + 1, a0 + i) for i in range(1, 5)]; Z += [1] * 4
    P, T_ = np.array(P), np.array(T_); g = np.linalg.norm(np.cross(P[T_[:, 1]] - P[T_[:, 0]], P[T_[:, 2]] - P[T_[:, 0]]), axis=1) > 1e-12; s = relief.Frei(name, P, T_[g], KN['Kopf'], zone=np.array(Z)[g], weite=.004, stark=.3).fertig(); s.schaufarbe = {0: '1c120c', 1: 'f4f0ea'}; return s
class Haar:
    """Strähnen als flache, spitz zulaufende Bänder mit rundem Querschnitt; die Haarfasern laufen der Länge nach. genau und grob: Listen aus (Weg, halbe Breiten, Dicke, Querrichtung, Helligkeit, Knochen a, b, Gewichte)."""
    bild = None; schaufarbe = {0: '2a1c14'}; seiten = 4
    def __init__(s, name, genau, grob): s.name, s.genau, s.grob = name, genau, grob
    def bau(s, liste, seiten):
        P, N_, U, C, A, B, G, T_ = [], [], [], [], [], [], [], []; k0 = 0
        for weg, breit, dick, quer, hell, a, b, g in liste:
            weg = np.asarray(weg); k = len(weg); d = norm(np.gradient(weg, axis=0)); q = norm(quer - d * (quer * d).sum(1, keepdims=True)); o = np.cross(d, q); l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(weg, axis=0), axis=1))]
            for j in range(seiten): w = 2 * np.pi * j / seiten; e = q * np.cos(w) * breit[:, None] + o * np.sin(w) * dick[:, None]; P.append(weg + e); N_.append(norm(q * np.cos(w) * dick[:, None] + o * np.sin(w) * breit[:, None] + d * .15)); U.append(np.stack([np.full(k, (j / seiten - .5) * 2.4 * breit.max() + k0 * .0137), l], 1)); C.append(np.broadcast_to(hell * (1 - .10 * (np.sin(w) < -.5)), (k,)))
            A += [np.broadcast_to(a, (k,))] * seiten; B += [np.broadcast_to(b, (k,))] * seiten; G += [np.broadcast_to(g, (k,))] * seiten
            for j in range(seiten):
                x, y = k0 + j * k, k0 + (j + 1) % seiten * k
                for i in range(k - 1): T_ += ([(x + i, y + i, y + i + 1)] if breit[i] > 1e-6 else []) + ([(x + i, y + i + 1, x + i + 1)] if breit[i + 1] > 1e-6 else [])
            k0 += seiten * k
        P, N_, U, C, A, B, G = [np.concatenate(x) for x in (P, N_, U, C, A, B, G)]; T_ = np.array(T_); return P, N_, U, C, (A, B, G), T_
    def teile(s, platz=None):
        aus = []; sicht = lambda v: np.stack([-v[:, 0], v[:, 2], -v[:, 1]], 1)
        for i, (l, n) in enumerate(((s.genau, s.seiten), (s.grob, 3))): P, N_, U, C, K, t = s.bau(l, n); aus.append(netz.teil(s.name + ('~' if i else ''), sicht(P), sicht(N_), t[:, [0, 2, 1]], U, np.stack([np.zeros(len(P)), np.zeros(len(P)), np.zeros(len(P)), np.clip(C, 0, 1)], 1), K))
        return aus
def fall(baum, start, los, laenge, schritte, zug, luft, rnd, wirr=.0, ziel=(0, 0, -1)):
    """Weg einer Strähne: startet in Richtung los, sinkt mit der Schwere und bleibt über der Haut."""
    from mathutils import Vector
    q = np.asarray(start, float); d = norm(np.asarray(los, float)); weg = [q]; h = laenge / schritte; drift = rnd.normal(0, wirr, 3)
    for i in range(schritte):
        d = norm(d * (1 - zug) + np.asarray(ziel, float) * zug + drift * (i / schritte)); n = q + d * h; o, m, _, w = baum.find_nearest(Vector(n)); o, m = np.array(o), np.array(m); a = (n - o) @ m
        if a < luft: n = n + m * (luft - a)
        n = q + norm(n - q) * h; d = norm(n - q); q = n; weg.append(q)
    return np.array(weg)
def behaarung(name, haut, G, maehne=.155, seite=-1, schweif=.47, koeten=0.0, schopf=.095, saat=3, voll=1.0):
    """Mähne (seite: −1 fällt rechts, 1 links, 0 kurz geschoren), Schopf, Schweif und Kötenhaar."""
    from mathutils.bvhtree import BVHTree
    rnd = np.random.default_rng(saat); p, t = haut.p, haut.t; baum = BVHTree.FromPolygons(p.tolist(), t.tolist()); aus = []; form = lambda s, dick: np.minimum(1, (s * 5.0 + .35)) * (1 - s ** 2.4) * dick
    # Kammlinie vom Genick zum Widerrist
    g = norm(G[KN['Kopf']] - G[KN['Hals']]); a, e = G[KN['Kopf']] + [0, -.012, .05], G[KN['Hals']] + [0, .075, .12]; kamm = []
    for s in np.linspace(0, 1, 60):
        q = a + (e - a) * s; h = baum.ray_cast((q + np.array([0, 0, .3])).tolist(), (0, 0, -1)); kamm.append(np.array(h[0]) if h[0] is not None else q)
    kamm = np.array(kamm); kamm[:, 0] = 0; l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(kamm, axis=0), axis=1))]; punkt = lambda s: np.array([np.interp(s * l[-1], l, kamm[:, i]) for i in range(3)]); mitte = np.linalg.norm(kamm - G[KN['Hals2']], axis=1).argmin() / 59; paar = lambda s: (KN['Hals2'], KN['Maehne2']) if s < mitte else (KN['Hals'], KN['Maehne'])
    def maehnen(zahl, stufen, breit, dick):
        o = []
        for i in range(zahl):
            s = (i + .5 + rnd.uniform(-.35, .35)) / zahl; lage = i % 3; w = (.62 + .38 * np.sin(np.pi * np.clip(s * .86 + .12, 0, 1))) * rnd.uniform(.82, 1.12) * maehne * (1 - .10 * lage); r = punkt(np.clip(s, 0, 1)); x = seite * (.004 + .003 * lage); nach = norm(kamm[min(59, int(s * 59) + 3)] - kamm[max(0, int(s * 59) - 3)])
            weg = fall(baum, r + [x, 0, -.004], np.array([seite * .85, 0, .75 - .18 * lage]) + nach * .25, w, stufen, .34, .0050 + .0030 * (2 - lage), rnd, .05, norm(np.array([seite * .10, .16, -1]))); q = np.linspace(0, 1, stufen + 1); quer = np.broadcast_to(nach, weg.shape); ka, kb = paar(s); o.append((weg, form(q, breit * rnd.uniform(.75, 1.2)), form(q, dick), quer, (.62 + .30 * q) * rnd.uniform(.84, 1.10), ka, kb, .78 * stufe(.10, 1, q)))
        return o
    if seite: aus.append(Haar(name + '.maehne', maehnen(int(46 * voll), 6, .0125, .0042), maehnen(9, 3, .030, .006)))
    else:   # Stehmähne
        def buerste(zahl, breit): return [(np.linspace(punkt((i + .5) / zahl) - [0, 0, .006], punkt((i + .5) / zahl) + np.array([rnd.normal(0, .004), -.012, .050 + .010 * rnd.random()]), 3), np.array([1, .9, 0]) * breit, np.array([1, .8, 0]) * .0075, np.broadcast_to(norm(kamm[40] - kamm[20]), (3, 3)), rnd.uniform(.75, 1), *paar((i + .5) / zahl), 0) for i in range(zahl)]
        aus.append(Haar(name + '.maehne', buerste(34, .0105), buerste(10, .034)))
    # Schopf zwischen den Ohren über die Stirn
    st = norm((p[-3] + p[-2]) / 2 - G[KN['Kopf']]); auge = (p[-3] + p[-2]) / 2; oben = kamm[0]
    def schoepfe(zahl, stufen, breit): o = []; [o.append((fall(baum, oben + [(i - (zahl - 1) / 2) * .0075, .004 * (i % 2), -.002], [(i - (zahl - 1) / 2) * .10, -.9, .35], schopf * rnd.uniform(.8, 1.1), stufen, .30, .0040 + .002 * (i % 2), rnd, .06, norm(auge + [0, -.02, -.05] - oben)), form(np.linspace(0, 1, stufen + 1), breit), form(np.linspace(0, 1, stufen + 1), .0036), np.broadcast_to([1., 0, 0], (stufen + 1, 3)), (.68 + .28 * np.linspace(0, 1, stufen + 1)) * rnd.uniform(.88, 1.08), KN['Kopf'], KN['Kopf'], 0)) for i in range(zahl)]; return o
    if schopf: aus.append(Haar(name + '.schopf', schoepfe(8, 5, .0095), schoepfe(2, 2, .020)))
    # Schweif: aus der Rübe nach hinten hinaus, dann schwer hinab
    w0, w1 = G[KN['Schweif']], G[KN['Schweif2']]; zwei_ = G[KN['Schweif3']]
    def schweife(zahl, stufen, breit, dick):
        o = []
        for i in range(zahl):
            u = i * 2.39996; r = np.sqrt((i + .5) / zahl); s = rnd.uniform(0, .55) * (i > zahl * .3); start = w0 + (w1 - w0) * s * .7 + np.array([np.cos(u) * .016 * r, .006 + np.sin(u) * .010 * r, .006]); lang = schweif * rnd.uniform(.80, 1.05) * (1 - .22 * s); q = np.linspace(0, 1, stufen + 1); weg = [start]; d = norm(np.array([np.cos(u) * .30 * r, .95, .05 - .5 * s])); h = lang / stufen
            for k in range(stufen): z = np.array([np.cos(u) * .030 * r * (1 if k < stufen * .55 else -.6), .05 * (k < 2), -1]); d = norm(d * .58 + z * .42 + rnd.normal(0, .035, 3)); weg.append(weg[-1] + d * h)
            weg = np.array(weg); z = weg[:, 2]; g1 = stufe(w0[2] - .02, w1[2] - .05, z); g2 = stufe(w1[2] - .06, zwei_[2] - .06, z); a = np.where(g2 > 0, KN['Schweif2'], KN['Schweif']); b = np.where(g2 > 0, KN['Schweif3'], KN['Schweif2']); o.append((weg, form(q, breit * rnd.uniform(.8, 1.2)) * (.55 + .45 * np.sin(np.pi * np.clip(q * .9 + .1, 0, 1))), form(q, dick), np.broadcast_to(norm(np.array([-np.sin(u), np.cos(u) * .4, 0]) + 1e-3), weg.shape), (.60 + .34 * r) * rnd.uniform(.86, 1.08) * (.80 + .20 * q), a, b, np.where(g2 > 0, g2, g1)))
        return o
    aus.append(Haar(name + '.schweif', schweife(int(34 * voll), 8, .0165, .0085), schweife(5, 4, .034, .020)))
    if koeten:
        def koetenhaar(zahl, stufen, breit):
            o = []
            for s in ('VL', 'VR', 'HL', 'HR'):
                f = G[KN['Huf' + s]]
                for i in range(zahl): u = (i - (zahl - 1) / 2) / zahl * 5.2; d = np.array([np.sin(u), np.cos(u), 0]); hin = baum.ray_cast((f + d * .1 + [0, 0, .016 - .022 * (i % 3)]).tolist(), (-d).tolist()); q0 = np.array(hin[0]) if hin[0] is not None else f + d * .03; weg = fall(baum, q0 - d * .003, d * .45 + [0, 0, -1], koeten * rnd.uniform(.75, 1.15), stufen, .45, .0030, rnd, .05); q = np.linspace(0, 1, stufen + 1); o.append((weg, form(q, breit), form(q, .0045), np.broadcast_to(np.cross(d, [0, 0, 1.]), weg.shape), (.72 + .25 * q) * rnd.uniform(.88, 1.08), KN['Huf' + s], KN['Roehre' + s], .35))
            return o
        aus.append(Haar(name + '.koeten', koetenhaar(17, 4, .0085), koetenhaar(4, 2, .024)))
    return aus

# ---- Pferd ------------------------------------------------------------------------------------------------------------------------------------
AUGEN = [(.435, -7.17, 3.12), (-.435, -7.17, 3.12)]
# Gelenke der Vorlage in ihren eigenen Maßen (Hufe der linken Seite; die rechte ist gespiegelt)
PFERDGELENKE = dict(Rumpf=(0, -1.5, 1.3), Kruppe=(0, 1.7, 1.7), Hals=(0, -3.05, 2.05), Hals2=(0, -4.75, 2.95), Kopf=(0, -6.35, 3.45), OhrL=(.50, -6.72, 3.98), Schweif=(0, 4.55, 2.15), Schweif2=(0, 5.0, 1.2), Schweif3=(0, 5.2, -.6), Maehne=(0, -3.6, 3.55), Maehne2=(0, -5.4, 4.0),
    OberV=(.95, -2.6, 1.7), UnterV=(1.15, -2.42, -.55), RoehreV=(1.29, -2.08, -2.45), HufV=(1.34, -1.77, -3.92), OberH=(.85, 2.75, 1.5), UnterH=(1.05, 2.55, -.40), RoehreH=(1.0, 3.15, -2.02), HufH=(1.0, 2.80, -3.85))
def gelenke(d):
    g = np.zeros((ZAHL, 3))
    for n, i in KN.items():
        r = n.endswith('R') and n not in d; k = n if n in d else n[:-1] if n[:-1] in d else n[:-1] + 'L'; g[i] = np.array(d[k]) * ([-1, 1, 1] if r else 1)
    return g
def pferdmarken(p):
    """Zu welchem Knochen eine Ecke der Vorlage gehört und wie weit der Übergang dort reicht."""
    x, y, z = abs(p[:, 0]), p[:, 1], p[:, 2]; L = p[:, 0] > 0; m = np.where(y > .9, KN['Kruppe'], KN['Rumpf']); r = np.full(len(p), 1.25)
    vorn = (z > .6) & (y < -2.6 - .5 * (3.6 - z)); m[vorn] = KN['Hals']; m[vorn & (y < -4.55 - (3.9 - z) * .364)] = KN['Hals2']; kopf = vorn & (y < -6.25 + (4.3 - z) * .256); m[kopf] = KN['Kopf']; r[vorn] = 1.1; r[kopf] = .45; ohr = kopf & ((z - 3.92) + .9 * (x - .45) > .16) & (x > .40) & (y < -6.4); m[ohr] = np.where(L, KN['OhrL'], KN['OhrR'])[ohr]; r[ohr] = .16
    m[(y > 4.55) & (z > 1.2)] = KN['Schweif']; r[(y > 4.4) & (z > 1.2)] = .3
    def bein(s, ober, unter, roehre, huf):
        for maske, n, weite in ((ober, 'Ober', .95), (unter, 'Unter', .55), (roehre, 'Roehre', .30), (huf, 'Huf', .22)): m[maske] = np.where(L, KN[n + s + 'L'], KN[n + s + 'R'])[maske]; r[maske] = weite
    b = drin(p, [(-2.6, 2.7), (-3.55, 1.3), (-3.95, .1), (-3.6, -.9), (-1.7, -.7), (-1.65, .4), (-1.9, 1.7)]) & (x > .62); u = (y < -.8) & (x > .55) & (z < -1.0 + (y + 3.5) * .40) | (y < 0) & (z < -1.06); bein('V', b & ~u, u & (z > -2.45), u & (z <= -2.45) & (z > -3.92), u & (z <= -3.92))
    b = drin(p, [(2.1, 2.0), (3.2, 2.4), (4.3, 1.7), (4.6, .3), (4.4, -.9), (2.3, -1.1), (1.95, -.1), (1.85, .9)]) & (x > .42); u = ((y > 1.7) | (y > 0) & (z < -1.2)) & (x > .2) & (z < -.45 - (y - 2.1) * .20); k = u & (z < -2.15 + (y - 2.6) * .6); bein('H', b & ~u, u & ~k, k & (z > -3.85), k & (z <= -3.85)); return m, r
def gewichte(p, t, m, r):
    W = verteilen(p, t, np.eye(ZAHL)[m], r); W = np.clip(W, 0, None); W[W < .02] = 0; return W / W.sum(1, keepdims=True)
def auf_achse(p, W, G, paare):
    """Macht Glieder dünner: zieht jede Ecke zur Achse ihres Knochens. paare: Knochen -> (Ende, Anteil der Dicke)."""
    q = p * W[:, [i for i in range(ZAHL) if i not in paare]].sum(1)[:, None]
    for i, (e, k) in paare.items(): a = G[i]; d = e - a; s_ = (p - a) @ d / (d @ d); c = a + s_[:, None] * d; q += W[:, i:i + 1] * (c + (p - c) * k)
    return q
def farbtrennung(bild, p, t, nr, g, da, weite, weiss=None, satt=.35, tiefe=1.0):
    """Trennt ein Fellbild in die Farbe je Ecke und feine Zeichnung (Verhältnis dazu); helle Abzeichen werden getrennt gemittelt, damit ihr Rand nicht als Schatten bleibt."""
    n = len(p); f = np.zeros_like(bild); mitte = np.zeros((n, 3)); w = np.zeros(bild.shape[:2], bool) if weiss is None else weiss; summe = np.zeros(n)
    for klasse in (w, ~w):
        c, z = ablesen(bild, t, nr, g, da & klasse, n); l = verteilen(p, t, np.c_[c * z[:, None], z + 1e-4], weite); l = np.clip(l[:, :3], 1e-5, None) / np.clip(l[:, 3:], 1e-5, None); f += np.where(klasse[..., None], bild / np.maximum(auftragen(l, t, nr, g), 1e-3), 0); mitte += l * z[:, None]; summe += z
    h = f @ np.array([.3, .55, .15]); h = np.where(np.isfinite(h), h, 1); f = np.where(f > 0, f, 1); ton = np.clip(h[..., None] + (f - h[..., None]) * satt, .05, 4) ** tiefe
    # Am Rand der Abzeichen mischen sich beide Farben: Dort gilt die Zeichnung der Umgebung
    if w.any(): band = nd.binary_dilation(w, iterations=5) & ~nd.binary_erosion(w, iterations=5); m = (da & ~band).astype(float); z = nd.gaussian_filter(m, 5) + 1e-4; e = np.stack([nd.gaussian_filter(ton[..., k] * m, 5) / z for k in range(3)], -1); a = np.clip(nd.gaussian_filter(band.astype(float), 1.5) * 1.3, 0, 1)[..., None]; ton = ton * (1 - a) + e * a
    return np.clip(ton, .35, 2.4), mitte / np.maximum(summe, 1)[:, None], ablesen(w[..., None].astype(float), t, nr, g, da, n)[0][:, 0]
def pferd(name, breit, tief, bein, glied, kopf, hals, hoehe, anteile, leiht=None, **haare):
    from PIL import Image
    d = lade(f'{quellen.tier("pferd")}/LD_HorseRtime02.obj', ['Plane'], 1); p, f, uv = d['Plane']; t, uv = dreiecke(f, uv); p = np.r_[p, np.array(AUGEN + [(0, -.55, 3.1)])]   # zuletzt Augen und Sitzpunkt, die alles mitmachen
    m, r = pferdmarken(p); W = gewichte(p, t, m, r); G = gelenke(PFERDGELENKE); p0 = p.copy()
    # Bau: schmaler, weniger Bauch, längere und feinere Beine
    hoch = lambda z: np.where(z > 1.0, z, np.where(z > -1.0, 1 + (z - 1) * tief, 1 - 2 * tief + (z + 1) * bein)); quer = lambda q: np.where(q[..., 2] > -.6, breit, breit + (1 - breit) * .35)
    for q in (p, G): b = quer(q); q[:, 0] = q[:, 0] * b; q[:, 2] = hoch(q[:, 2])
    paare = {}
    for s in ('VL', 'VR', 'HL', 'HR'):
        for a, e, k in (('Unter', 'Roehre', glied[0]), ('Roehre', 'Huf', glied[1])): paare[KN[a + s]] = (G[KN[e + s]], k)
        h = G[KN['Huf' + s]]; paare[KN['Huf' + s]] = (h - [0, 0, 1], glied[2] * (.72 if s[0] == 'H' else 1))
    p = auf_achse(p, W, G, paare); c = G[KN['Kopf']]; kp = W[:, [KN['Kopf'], KN['OhrL'], KN['OhrR']]].sum(1)[:, None]; p = p + kp * (p - c) * (np.array([kopf * .97, kopf, kopf]) - 1)
    for i in (KN['OhrL'], KN['OhrR']): G[i] = c + (G[i] - c) * [kopf * .97, kopf, kopf]
    p, G = stellen(p, W, G, dict(Hals=hals[0], Hals2=hals[1], Kopf=hals[2], UnterV=8, RoehreV=3, HufV=-11, UnterH=-4, RoehreH=-8.5, HufH=12.5))
    # alle Hufe auf den Boden, dann auf Spielmaß
    tiefst = {s: p[W[:, KN['Huf' + s]] > .8][:, 2].min() for s in ('VL', 'VR', 'HL', 'HR')}; boden = min(tiefst.values())
    for s, z0 in tiefst.items(): a = W[:, [KN[n + s] for n in ('Unter', 'Roehre', 'Huf')]].sum(1); o = G[KN['Unter' + s]][2]; k = (o - boden) / (o - z0); g_ = np.clip((o - p[:, 2]), 0, None) * (k - 1) * a; p[:, 2] -= g_; [G.__setitem__((KN[n + s], 2), o - (o - G[KN[n + s]][2]) * k) for n in ('Roehre', 'Huf')]
    rist = p[(abs(p0[:, 0]) < .2) & (abs(p0[:, 1] + 2.0) < .25) & (p0[:, 2] > 3)][:, 2].max(); s = hoehe / (rist - boden); null = np.array([0, .25, boden]); p = (p - null) * s; G = (G - null) * s
    # Karte: Zeichnung und Relief der Vorlage
    w = relief.N - 2 * relief.RAND; nr, g, da = abdruck(uv, w, w); bild = groesse(np.asarray(Image.open(f'{quellen.tier("pferd")}/HorseMain2k00.png').convert('RGB'), 'float32') / 255, w, w); bild = np.clip(bild, 0, 1) ** 2.2; ort = auftragen(p0, t, nr, g); hell = bild @ np.array([.3, .55, .15]); bunt = (bild.max(-1) - bild.min(-1)) / np.maximum(bild.max(-1), 1e-3)
    weiss = (hell > .30) & (bunt < .42) & ((ort[..., 2] < -2.6) | (abs(ort[..., 0]) < .62) & (ort[..., 1] < -6.2)); weiss = nd.binary_opening(weiss, iterations=2) & da; ton, mittel, zeichnung = farbtrennung(bild, p, t, nr, g, da, .055, weiss, tiefe=.68); ao = groesse(np.asarray(Image.open(f'{quellen.tier("pferd")}/HorseMain2k00AO00.png').convert('RGB'), 'float32') / 255, w, w)[..., 0]; ton *= np.where(da, np.clip(ao / np.median(ao[da]), .55, 1.08) ** .45, 1)[..., None]
    n = groesse(np.asarray(Image.open(f'{quellen.tier("pferd")}/HorseMain2k00Norm00.png').convert('RGB'), 'float32') / 127.5 - 1, w, w); gut = n[..., 2] > .2; tx, ty = [nd.gaussian_filter(np.where(gut, np.clip(n[..., k] / np.maximum(np.linalg.norm(n, axis=-1), .2), -.85, .85), 0), .6) for k in (0, 1)]; feld = np.log(np.maximum(ton.mean(-1), .2)); feld = nd.gaussian_filter(feld, .7) - nd.gaussian_filter(feld, 5); neig = np.stack([tx - np.gradient(feld, axis=1) * .9, ty + np.gradient(feld, axis=0) * .9], -1)
    glanz = np.clip(.62 + .5 * (ton.mean(-1) - 1), .3, .9)
    # Farbbereiche je Ecke
    x, y, z = abs(p0[:, 0]), p0[:, 1], p0[:, 2]; dunkel = np.maximum(stufe(-1.7, -2.7, z), .9 * stufe(-7.35, -7.9, y) * stufe(2.4, 1.7, z)); dunkel = np.maximum(dunkel, .75 * W[:, [KN['OhrL'], KN['OhrR']]].sum(1) * stufe(4.05, 4.5, z)); l = mittel @ np.array([.3, .55, .15]); braun = np.median(l[(z > 0) & (z < 2) & (abs(y) < 2)]); nat = np.clip(l / braun, .45, 1.6); nat = np.where(zeichnung > .3, 1, nat); r = dunkel * 200
    huf = (z < -4.30 - .10 * (y - np.where(y < 0, -1.9, 2.2)) ) & (z < -4.2); r[huf] = HUF; r[(y < -7.75) & (z < 1.75)] = HAUT; hz = freiheit(p, eckrichtung(p, t), p, t, .16); hz = np.clip(1 - .80 * (1 - hz) ** 1.15, .42, 1); farbe = np.stack([r, np.clip(zeichnung, 0, 1) * 255, nat * 128, hz * 255], 1); print(name, 'Ecken', len(p), 'Dreiecke', len(t), 'Boden', p[:, 2].min().round(4), 'Länge', np.ptp(p[:, 1]).round(3), 'Breite', np.ptp(p[:, 0]).round(3), 'Höhe', p[:, 2].max().round(3))
    k = len(p) - 3; n = eckrichtung(p, t); np.savez(f'{LAGER}/{name}.npz', p=p, t=t, W=W, G=G, p0=p0, n=n); haut = Fell(name, p, t, uv, W, farbe, ton, neig, glanz, anteile); haut.leiht = leiht; return [haut, Gelenke(name + '.gelenke', np.r_[G, p[k + 2:k + 3], sohlen(p, W, G)]), augen(name + '.auge', p[k:k + 2], .186 * s * kopf * 1.02, (.62, -.72, .30))] + behaarung(name, haut, G, **haare)
@teil
def ross(): return pferd('ross', .84, .92, 1.09, (.86, .80, .77), .93, (19, 15, -11), .745, (.18, .034))
@teil
def gaul(): return pferd('gaul', .97, 1.0, 1.0, (1.0, .98, .92), 1.0, (11, 9, -7), .765, (.18, .034), leiht='ross', maehne=.145, seite=1, schweif=.36, koeten=.060, schopf=.10, saat=8)

def rechnen(name):
    t = time.time(); os.makedirs(LAGER, exist_ok=True); r = TEILE[name](); pickle.dump(r, open(f'{LAGER}/{name}.stueck', 'wb')); print(f'{name}: {len(r)} Stück, {time.time() - t:.0f} s', flush=True)
def haupt():
    wahl = [a for a in sys.argv[1:] if a in TEILE]
    if '--eins' in sys.argv: return [rechnen(a) for a in wahl]
    fehlt = wahl or [n for n in TEILE if not os.path.exists(f'{LAGER}/{n}.stueck')]; laeuft = []; warten = list(fehlt); os.makedirs(LAGER, exist_ok=True)
    while warten or laeuft:
        offen = set(warten) | {n for n, _ in laeuft}; bereit = [n for n in warten if getattr(TEILE[n], 'braucht', '') not in offen]
        while bereit and len(laeuft) < 3: n = bereit.pop(0); warten.remove(n); laeuft.append((n, subprocess.Popen([sys.executable, '-W', 'ignore', __file__, '--eins', n], stdout=open(f'{LAGER}/{n}.log', 'w'), stderr=subprocess.STDOUT)))
        for n, q in laeuft[:]:
            if q.poll() is not None: laeuft.remove((n, q)); text = open(f'{LAGER}/{n}.log').read().strip().splitlines(); print(text[-1] if q.returncode == 0 and text else f'FEHLER {n}:\n' + '\n'.join(text[-8:]), flush=True)
        time.sleep(.2)
    alle = [s for n in TEILE if os.path.exists(f'{LAGER}/{n}.stueck') for s in pickle.load(open(f'{LAGER}/{n}.stueck', 'rb'))]
    import geschirr; geschirr.unterkleid(alle); relief.schreiben('tiere', alle, erste=3)
if __name__ == '__main__': import tiere, geschirr, wild; tiere.haupt()   # über das Modul, damit abgelegte Stücke ihre Klasse wiederfinden
