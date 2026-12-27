"""
Geschirr der Pferde: Zaumzeug, Sattel, Decken, Rossharnisch, Kumt. Alles liegt auf der Haut der Pferde aus tiere.py und übernimmt deren Knochen.
Achsen wie dort: x = linke Seite, −y = vorn, z = oben. Farbbereiche: bei Riemenzeug 0 Leder, 1 Metall, 2 Farbe des Spielers, 3 Holz; sonst siehe bei den Stücken.
"""
import os
import bpy   # stellt auch mathutils bereit
import numpy as np
from scipy import ndimage as nd
from scipy.spatial import ConvexHull
import netz, relief, tiere as T
from relief import Stueck, norm, weich, richtungen
from tiere import KN, stufe, berg, teil

TUCH = T.ZAHL; VOLL = TUCH + 4   # hinter den Knochen des Pferdes: vier Stoffbahnen (vorn links, vorn rechts, hinten links, hinten rechts)
WEB = 1.0
_h = {}
def haut(name):
    if name not in _h: _h[name] = Haut(name)
    return _h[name]
class Haut:
    """Fertige Haut eines Tieres mit schnellem Zugriff auf Fläche, Gewichte und Schnitte."""
    def __init__(s, name):
        from mathutils.bvhtree import BVHTree
        d = np.load(f'{T.LAGER}/{name}.npz'); n = len(d['p']) - 3; s.name, s.p, s.t, s.W, s.G, s.n, s.sitz = name, d['p'][:n], d['t'], d['W'][:n], d['G'], d['n'][:n], d['p'][-1]; s.baum = BVHTree.FromPolygons(s.p.tolist(), s.t.tolist())
    def nah(s, q):
        """Nächster Punkt der Haut: Ort, Richtung, Gewichte und Abstand (negativ = innen)."""
        q = np.asarray(q, float); f = q.reshape(-1, 3); O, N_, W, A = [], [], [], []
        for x in f:
            h, m, i, d = s.baum.find_nearest(x.tolist()); h = np.array(h); k = s.t[i]; a, c, e = s.p[k]; e0, e1, e2 = c - a, e - a, h - a; d00, d01, d11, d20, d21 = e0 @ e0, e0 @ e1, e1 @ e1, e2 @ e0, e2 @ e1; g = max(d00 * d11 - d01 * d01, 1e-18); y, z = (d11 * d20 - d01 * d21) / g, (d00 * d21 - d01 * d20) / g; b = np.clip([1 - y - z, y, z], 0, 1); b /= b.sum(); n = b @ s.n[k]; n /= np.linalg.norm(n); O.append(h); N_.append(n); W.append(b @ s.W[k]); A.append((x - h) @ np.array(m))
        g = q.shape[:-1]; return np.array(O).reshape(g + (3,)), np.array(N_).reshape(g + (3,)), np.array(W).reshape(g + (-1,)), np.array(A).reshape(g)
    def strahl(s, o, d, weit=2.0): h = s.baum.ray_cast(np.asarray(o, float).tolist(), np.asarray(d, float).tolist(), weit); return None if h[0] is None else np.array(h[0])
    def schnitt(s, o, n):
        """Geschlossene Umrisse der Haut in einer Ebene."""
        d = (s.p - o) @ np.asarray(n, float); d = np.where(abs(d) < 1e-9, 1e-9, d); a = d[s.t] > 0; m = a.any(1) & ~a.all(1); nach, ort = {}, {}
        for t in s.t[m]:
            ein = aus = None
            for i in range(3):
                u, v = int(t[i]), int(t[(i + 1) % 3])
                if (d[u] > 0) != (d[v] > 0):
                    k = (min(u, v), max(u, v)); ort[k] = s.p[u] + (s.p[v] - s.p[u]) * d[u] / (d[u] - d[v])
                    if d[u] > 0: ein = k
                    else: aus = k
            if ein and aus: nach[ein] = aus
        o_ = []
        while nach:
            k, z = nach.popitem(); w = [ort[k]]
            while z in nach: w.append(ort[z]); z = nach.pop(z)
            if len(w) > 5: o_.append(np.array(w))
        return o_
    def umriss(s, o, n, mitte=None, luft=0.0, nur=None, rahmen=None):
        """Konvexe Hülle eines Schnittes als dichter, geschlossener Zug: Punkte und Richtungen nach außen. mitte wählt den nächstgelegenen Umriss, nur(p) filtert Punkte."""
        n = norm(np.asarray(n, float)); l = s.schnitt(np.asarray(o, float), n); l = [l_ for l_ in l] if mitte is None else [min(l, key=lambda w: np.linalg.norm(w.mean(0) - mitte))]; p = np.concatenate(l); p = p if nur is None else p[nur(p)]; e1 = norm(np.array([1.0, 0, 0]) - n * n[0]) if rahmen is None else rahmen; e2 = np.cross(n, e1); q = np.stack([p @ e1, p @ e2], 1); h = q[ConvexHull(q).vertices]   # gegen den Uhrzeiger
        g = np.r_[h, h[:1]]; w = np.r_[0, np.cumsum(np.linalg.norm(np.diff(g, axis=0), axis=1))]; k = max(120, int(w[-1] / .003)); t = np.linspace(0, w[-1], k, endpoint=False); q = np.stack([np.interp(t, w, g[:, i]) for i in (0, 1)], 1); q = nd.gaussian_filter1d(q, .006 / (w[-1] / k), axis=0, mode='wrap'); d = np.roll(q, -1, 0) - np.roll(q, 1, 0); a = norm(np.stack([d[:, 1], -d[:, 0]], 1)); q = q + a * luft; o = np.asarray(o, float); c = o - e1 * (o @ e1) - e2 * (o @ e2); return c + q[:, :1] * e1 + q[:, 1:] * e2, a[:, :1] * e1 + a[:, 1:] * e2
def bogen(p, a, von, bis, ueber):
    """Stück eines geschlossenen Zuges vom Punkt nächst „von“ zum Punkt nächst „bis“, auf der Seite von „ueber“."""
    i, j = [int(np.linalg.norm(p - np.asarray(x), axis=1).argmin()) for x in (von, bis)]; k = len(p); f = np.arange(i, i + ((j - i) % k or k) + 1) % k; r = np.arange(i, i - (i - j) % k - 1, -1) % k; w = min((f, r), key=lambda z: np.linalg.norm(p[z] - np.asarray(ueber), axis=1).min() if len(z) else 9); return p[w], a[w]
def teilen(p, a, abstand):
    """Gleichmäßige Stützpunkte auf einem Zug."""
    l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; k = max(2, int(round(l[-1] / abstand)) + 1); t = np.linspace(0, l[-1], k); g = lambda v: np.stack([np.interp(t, l, v[:, i]) for i in range(3)], 1); return g(p), norm(g(a))

class Zeug:
    """Riemen, Ringe und Beschläge ohne eigene Karte; genaue und grobe Fassung."""
    bild = None; schaufarbe = {0: '4a2c1a', 1: 'b8924a', 2: '2a5aa0', 3: '7a5a36'}
    def __init__(s, name, h): s.name, s.h, s.netze = name, h, ([], [])
    def __getstate__(s): return {k: v for k, v in s.__dict__.items() if k != 'h'}
    def dazu(s, stufe_, p, n, uv, zone, hell, w, t): k = len(p); s.netze[stufe_].append((np.asarray(p, float), np.asarray(n, float), np.asarray(uv, float), zone, np.broadcast_to(np.asarray(hell, float), k), np.broadcast_to(w, (k, w.shape[-1])), np.asarray(t)))
    def streifen(s, p, a, breit, dick=.0024, zone=0, zu=False, abstand=.018, hell=1.0, w=None, nur_genau=False):
        """Riemen entlang p mit Außenrichtung a; zu = geschlossener Zug."""
        if zu: p, a = np.r_[p, p[:1]], np.r_[a, a[:1]]
        for st, ds in ((0, abstand), (1, abstand * 2.4)):
            if st and nur_genau: continue
            q, m = teilen(p, a, ds); d = norm(np.gradient(q, axis=0)); m = norm(m - d * (m * d).sum(1, keepdims=True)); quer = np.cross(m, d); g = s.h.nah(q)[2] if w is None else np.broadcast_to(w, (len(q), w.shape[-1])); l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]; k = len(q)
            prof = ((-1, -.2, -1.0), (-.72, 1, -.35), (.72, 1, .35), (1, -.2, 1.0)) if st == 0 else ((-1, .7, 0), (1, .7, 0)); P, N_, U, H = [], [], [], []
            for x, h_, neig in prof: P.append(q + quer * x * breit * .5 + m * dick * h_); N_.append(norm(m * (1 - abs(neig) * .6) + quer * neig)); U.append(np.stack([l, np.full(k, x * breit * .5)], 1)); H.append(np.full(k, hell * (1 if h_ > 0 else .62)))
            t = []
            for r in range(len(prof) - 1):
                for i in range(k - 1): x, y = r * k + i, (r + 1) * k + i; t += [(x, y, y + 1), (x, y + 1, x + 1)]
            t = np.array(t); P, N_ = np.concatenate(P), np.concatenate(N_); f = np.cross(P[t[0, 1]] - P[t[0, 0]], P[t[0, 2]] - P[t[0, 0]]); t = t if f @ N_[t[0, 0]] > 0 else t[:, [0, 2, 1]]; s.dazu(st, P, N_, np.concatenate(U), zone, np.concatenate(H), np.tile(g, (len(prof), 1)), t)
        return s
    def ring(s, mitte, achse, r, dick=.0022, zone=1, w=None, n=10):
        achse = norm(np.asarray(achse, float)); e = norm(np.cross(achse, [0, 0, 1] if abs(achse[2]) < .9 else [1, 0, 0])); f = np.cross(achse, e); w = s.h.nah(np.asarray(mitte)[None])[2][0] if w is None else w; P, N_, t = [], [], []
        for i in range(n):
            u = 2 * np.pi * i / n; c = e * np.cos(u) + f * np.sin(u)
            for j in range(4): v = np.pi / 2 * j; m = c * np.cos(v) + achse * np.sin(v); P.append(mitte + c * r + m * dick); N_.append(m)
        for i in range(n):
            for j in range(4): a, b, c, d = i * 4 + j, (i + 1) % n * 4 + j, (i + 1) % n * 4 + (j + 1) % 4, i * 4 + (j + 1) % 4; t += [(a, b, c), (a, c, d)]
        s.dazu(0, P, N_, np.zeros((len(P), 2)), zone, 1, w, t); return s
    def knopf(s, mitte, a, r, hoch=.003, zone=1, w=None, n=7):
        """Flache Rosette oder Niete."""
        a = norm(np.asarray(a, float)); e = norm(np.cross(a, [0, .3, 1])); f = np.cross(a, e); w = s.h.nah(np.asarray(mitte)[None])[2][0] if w is None else w; u = np.arange(n) * 2 * np.pi / n; c = np.cos(u)[:, None] * e + np.sin(u)[:, None] * f; P = np.r_[mitte + c * r, [mitte + a * hoch]]; N_ = np.r_[norm(c + a * .7), [a]]; s.dazu(0, P, N_, np.zeros((n + 1, 2)), zone, 1, w, [(i, (i + 1) % n, n) for i in range(n)]); return s
    def anhaenger(s, oben, a, lang, breit, zone=1, feld=2, w=None):
        """Schildförmiger Schmuckanhänger."""
        a = norm(np.asarray(a, float) * [1, 1, .2]); q = norm(np.cross([0, 0, 1], a)); w = s.h.nah(np.asarray(oben)[None])[2][0] if w is None else w; form = np.array([(-1, 0), (1, 0), (1, .5), (.62, .8), (0, 1), (-.62, .8), (-1, .5)]); P = oben + form[:, :1] * q * breit * .5 - form[:, 1:] * np.array([0, 0, lang]) + a * .003; innen = P.mean(0) + (P - P.mean(0)) * .68 + a * .0012; k = len(form); t = [(0, i + 1, i) for i in range(1, k - 1)]
        for pp, z in ((P, zone), (innen, feld)): f = np.cross(pp[t[0][1]] - pp[t[0][0]], pp[t[0][2]] - pp[t[0][0]]) @ a > 0; s.dazu(0, pp, np.tile(a, (k, 1)), np.zeros((k, 2)), z, 1, w, t if f else [(x, z_, y) for x, y, z_ in t])
        return s
    def stab(s, p, r, zone=3, n=6, abstand=.02, w=None, hell=1.0):
        """Rundstab entlang p; r = Halbmesser, fest oder je Punkt."""
        p = np.asarray(p, float); r = np.broadcast_to(np.asarray(r, float), len(p)); l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]
        for st, (m, ds) in enumerate(((n, abstand), (3, abstand * 2.2))):
            k = max(2, int(round(l[-1] / ds)) + 1); t = np.linspace(0, l[-1], k); q = np.stack([np.interp(t, l, p[:, i]) for i in range(3)], 1); rr = np.interp(t, l, r); d = norm(np.gradient(q, axis=0)); e = norm(np.cross(d, [.2, .3, 1])); f = np.cross(d, e); u = np.arange(m + 1) * 2 * np.pi / m; c = np.cos(u)[:, None, None] * e + np.sin(u)[:, None, None] * f; g = s.h.nah(q)[2] if w is None else np.broadcast_to(w, (k, w.shape[-1])); P = (q + c * rr[:, None]).reshape(-1, 3); U = np.stack([np.broadcast_to(t, (m + 1, k)), np.broadcast_to((u * np.median(rr))[:, None], (m + 1, k))], -1).reshape(-1, 2); i = np.arange((m + 1) * k).reshape(m + 1, k); a, b, cc, dd = i[:-1, :-1].ravel(), i[1:, :-1].ravel(), i[1:, 1:].ravel(), i[:-1, 1:].ravel(); tt = np.r_[np.c_[a, b, cc], np.c_[a, cc, dd]]; z = np.cross(P[tt[0, 1]] - P[tt[0, 0]], P[tt[0, 2]] - P[tt[0, 0]]) @ c.reshape(-1, 3)[tt[0, 0]]; tt = tt if z > 0 else tt[:, [0, 2, 1]]; s.dazu(st, P, c.reshape(-1, 3), U, zone, hell, np.tile(g, (m + 1, 1)), tt)
        return s
    def teile(s, platz=None):
        aus = []; sicht = lambda v: np.stack([-v[:, 0], v[:, 2], -v[:, 1]], 1)
        for i, liste in enumerate(s.netze):
            if not liste: continue
            o = np.cumsum([0] + [len(x[0]) for x in liste[:-1]]); P, N_, U, H, W = [np.concatenate([x[k] for x in liste]) for k in (0, 1, 2, 4, 5)]; Z = np.concatenate([np.full(len(x[0]), x[3]) for x in liste]) / 255; t = np.concatenate([x[6] + o_ for x, o_ in zip(liste, o)]); aus.append(netz.teil(s.name + ('~' if i else ''), sicht(P), sicht(N_), t[:, [0, 2, 1]], U, np.stack([Z, np.zeros(len(P)), np.zeros(len(P)), np.clip(H, 0, 1)], 1), T.zwei(W)))
        return aus

# ---- Zaumzeug und Riemen ---------------------------------------------------------------------------------------------------------------------------
KOPF = np.eye(T.ZAHL)[KN['Kopf']]
def seitlich(h, zug, luft=.0008, seite=1, innen=0.0):
    """Zug aus der Seitenansicht (y, z), von der Seite auf die Haut gelegt und gespannt."""
    q = np.asarray(zug, float); l = np.r_[0, np.cumsum(np.hypot(*np.diff(q, axis=0).T))]; t = np.linspace(0, l[-1], max(8, int(l[-1] / .004))); q = np.stack([np.interp(t, l, q[:, i]) for i in (0, 1)], 1); x = []
    for y, z in q: r = h.strahl((.5, y, z), (-1, 0, 0)); x.append(r[0] if r is not None else np.nan)
    x = np.array(x); gut = np.isfinite(x); x = np.interp(t, t[gut], x[gut]); k = ConvexHull(np.r_[np.c_[t, x], [[t[0], -1], [t[-1], -1]]]).vertices; k = np.sort(k[k < len(t)]); x = nd.gaussian_filter1d(np.interp(t, t[k], x[k]), 1.2, mode='nearest') + luft; p = np.c_[x * seite, q]; a = h.nah(p)[1]; a = norm(nd.gaussian_filter1d(a, 2, axis=0, mode='nearest') + [.6 * seite, 0, 0]); return p, a
def zaum(name, h, m, gebiss, schmuck=True, scheuklappen=False):
    """Zaumzeug; m: Maße in der Seitenansicht (siehe ROSSKOPF)."""
    z = Zeug(name, h); ge = np.array(m['maul'])
    ecke = h.strahl((.5, *m['schnalle']), (-1, 0, 0))
    for (oben, unten), breit, ganz in ((m['nase'], .0095, True), (m['stirn'], .0095, False), (m['genick'], .0105, False), (m['kehle'], .0070, True)):
        o = np.array([0, *oben]); u = np.array([0, *unten]); d = norm(u - o); p, a = h.umriss(o, np.cross([1, 0, 0], d), mitte=(o + u) / 2, luft=.0008); q, b = (p, a) if ganz else bogen(p, a, ecke, ecke * [-1, 1, 1], o); z.streifen(q, b, breit, zu=ganz, abstand=.014, w=KOPF)
    for s_ in (1, -1):
        p, a = seitlich(h, [m['schnalle'], (ge[0], ge[1] + .010)], seite=s_); z.streifen(p, a, .0088, abstand=.02, w=KOPF); c = h.strahl((.5, *ge), (-1, 0, 0)); c = np.array([(c[0] if c is not None else .03) + .003, *ge]) * [s_, 1, 1]; z.ring(c, (1, .25 * s_, 0), gebiss, .0019, w=KOPF)
        z.knopf(ecke * [s_, 1, 1] + np.array([s_, 0, 0]) * .003, (s_, -.15, .1), .0085 if schmuck else .006, .0045, w=KOPF)
        if scheuklappen: y, zz = m['auge']; r = h.strahl((.5, y + .012, zz), (-1, 0, 0)) * [s_, 1, 1]; e = np.array([0, -.62, -.12]); P = np.array([r + [s_ * .004, .012, .016], r + [s_ * .004, .012, -.018], r + [s_ * .020, -.026, -.016], r + [s_ * .020, -.024, .018]]); n = norm(np.cross(P[1] - P[0], P[3] - P[0])); n = n * np.sign(n[0] * s_); t = [(0, 1, 2), (0, 2, 3)]; vor = np.cross(P[1] - P[0], P[2] - P[0]) @ n > 0; t = t if vor else [(a_, c_, b_) for a_, b_, c_ in t]; [z.dazu(0, P + n * d, np.tile(n * v, (4, 1)), P[:, 1:], 0, hell, KOPF, t if v > 0 else [(a_, c_, b_) for a_, b_, c_ in t]) for d, v, hell in ((.0015, 1, 1), (-.0015, -1, .6))]
    z.gebiss = np.array([abs(c[0]), *ge]); return z
ROSSKOPF = dict(maul=(-.654, .778), nase=((-.655, .862), (-.606, .752)), stirn=((-.586, .931), (-.500, .9055)), genick=((-.503, .966), (-.535, .800)), kehle=((-.497, .962), (-.508, .772)), schnalle=(-.518, .911), auge=(-.580, .891))
def gurte(name, h, sy, bauch=True, vorn=True, hinten=True, schmuck=True, breit=.014):
    """Bauchgurt, Vorder- und Hinterzeug. sy: Mitte des Sattels."""
    z = Zeug(name, h); o = np.array([0, sy - .055, .74]); u = np.array([0, sy - .085, .36]); p, a = h.umriss(o, np.cross([1, 0, 0], norm(u - o)), mitte=(0, sy, .56), luft=.001); p = p + a * (.0095 * stufe(.445, .475, p[:, 2]))[:, None]; bauch and z.streifen(p, a, .022, zu=True, abstand=.026)
    def zug(von, um, breite, ueber):
        o = np.array([0, *von]); u = np.array([0, *um]); p, a = h.umriss(o, np.cross([1, 0, 0], norm(u - o)), luft=.0015, nur=lambda q: abs(q[:, 0]) < .17); L = p[p[:, 0] > 0]; kand = L[np.abs(L[:, 1] - von[0]) < .006]; e = kand[np.abs(kand[:, 2] - von[1]).argmin()]; q, b = bogen(p, a, e, e * [-1, 1, 1], (0, *um)); q = q + b * (.0100 * stufe(.165, .140, abs(q[:, 1] - sy - .004)))[:, None]; z.streifen(q, b, breite, abstand=.022); return q, b
    if vorn:
        q, b = zug((sy - .045, .660), (-.405, .545), breit, 0); l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]
        if schmuck:
            for i in range(9): k = int(np.argmin(abs(l - l[-1] * (.17 + .66 * i / 8)))); z.anhaenger(q[k] - [0, 0, breit * .4], b[k], .026 if i != 4 else .034, .018 if i != 4 else .024)
            for i in range(10): k = int(np.argmin(abs(l - l[-1] * (.128 + .744 * i / 9)))); z.knopf(q[k] + b[k] * .0022, b[k], .0045, .002)
    if hinten:
        q, b = zug((sy + .080, .668), (.415, .560), breit, 0); l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]
        if schmuck:
            for i in range(8): k = int(np.argmin(abs(l - l[-1] * (.17 + .66 * i / 7)))); z.anhaenger(q[k] - [0, 0, breit * .4], b[k], .024, .017)
        # Riemen über die Kruppe
        o = np.array([0, .215, .755]); p, a = h.umriss(o, (0, 1, -.12), luft=.001, nur=lambda q: q[:, 2] > .45); ziel = [q[(q[:, 0] * s_ > .02)][np.abs(q[q[:, 0] * s_ > .02][:, 1] - .215).argmin()] for s_ in (1, -1)]; r, b = bogen(p, a, ziel[0], ziel[1], o); z.streifen(r, b, breit * .8, abstand=.022)
        y = np.linspace(sy + .12, .372, 40); r = np.array([h.strahl((0.0, v, 1.2), (0, 0, -1)) for v in y]); r[:, 2] = nd.gaussian_filter1d(r[:, 2], 2, mode='nearest') + .0015; z.streifen(r, norm(np.c_[np.zeros(40), -np.gradient(r[:, 2], y), np.ones(40)]), breit * .8, abstand=.03); k = int(np.argmin(abs(y - .215))); z.knopf(r[k] + [0, 0, .003], (0, 0, 1), .014, .006)
    return z

# ---- Sattel und Decken -----------------------------------------------------------------------------------------------------------------------------
def flanken(h, ys):
    """Querschnitte des Rumpfes: je y eine Funktion von der Bogenlänge ab der Rückenlinie (links positiv) auf Ort und Richtung."""
    P, N_ = [], []; u = np.linspace(-.42, .42, 281)
    for y in ys:
        p, a = h.umriss((0, y, .6), (0, 1, 0), mitte=(0, y, .56)); p = np.c_[p[:, 0], np.full(len(p), y), p[:, 2]]; i = np.argmax(p[:, 2] - 4 * abs(p[:, 0])); p, a = np.roll(p, -i, 0), np.roll(a, -i, 0); l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.r_[p, p[:1]], axis=0), axis=1))]; g, m = np.r_[p, p[:1]], np.r_[a, a[:1]]; r = np.sign(g[5, 0]) or 1; t = np.where(u * r >= 0, abs(u), l[-1] - abs(u)); P.append(np.stack([np.interp(t, l, g[:, k]) for k in range(3)], 1)); N_.append(np.stack([np.interp(t, l, m[:, k]) for k in range(3)], 1))
    P, N_ = nd.gaussian_filter1d(np.array(P), 2.5, axis=0, mode='nearest'), nd.gaussian_filter1d(np.array(N_), 2.5, axis=0, mode='nearest')
    def lies(i, q): return np.stack([np.interp(q, u, P[i, :, k]) for k in range(3)], -1), norm(np.stack([np.interp(q, u, N_[i, :, k]) for k in range(3)], -1))
    return lies
def rumpfgewicht(h, p, glatt=3):
    """Gewichte eines Rasters von der Haut darunter, geglättet."""
    s_ = max(1, min(p.shape[:2]) // 40); w = h.nah(p[::s_, ::s_])[2]; g = nd.zoom(w, (p.shape[0] / w.shape[0], p.shape[1] / w.shape[1], 1), order=1, grid_mode=False)[:p.shape[0], :p.shape[1]]; g = nd.gaussian_filter(g, (glatt, glatt, 0), mode='nearest'); return g / g.sum(-1, keepdims=True)
def sattel(name, h, hoch=1.0, vorn=-.092, hinten=.100, felder=(16, 14), bild=(256, 256)):
    """Bereiche: 0 Leder, 1 bemalte Bögen, 2 Beschlag an den Kanten."""
    R, C = 220, 170; sy = h.sitz[1] + .004; v = np.linspace(vorn - .034, hinten + .032, R); f = flanken(h, sy + v); breite = np.interp(v, [v[0], vorn, vorn + .03, .03, hinten - .02, hinten, v[-1]], [.072, .092, .150, .150, .100, .094, .070]); t = np.linspace(-1, 1, C); P = np.zeros((R, C, 3)); zone = np.zeros((R, C), int); fa = np.ones((R, C, 3)); glanz = np.full((R, C), .55); ruecken = h.sitz[2] - .020
    for i in range(R):
        u = breite[i] * t; p, n = f(i, u); a = abs(u); r = min((v[i] - v[0]) / .03, (v[-1] - v[i]) / .03, 1); rand = np.clip((1 - abs(t)) * breite[i] / .010, 0, 1); dick = .0045 + .0085 * np.sqrt(rand) * np.sqrt(max(r, 0)) + .0011 * berg(abs(t) * breite[i], breite[i] - .012, .0018)
        mitte = np.clip(1 - (a / .064) ** 2, 0, 1); sitz = (ruecken - f(i, np.zeros(1))[0][0, 2] + .010 + .9 * max(0, v[i] - .045) ** 1.3 * 1.2 + .5 * max(0, -.045 - v[i])) * mitte * stufe(vorn - .022, vorn, v[i]) * stufe(hinten + .022, hinten, v[i]); w1 = .084 * hoch * np.sqrt(np.clip(1 - (a / .082) ** 2.2, 0, 1)) * stufe(vorn - .0125, vorn - .005, v[i]) * stufe(vorn + .0085, vorn + .001, v[i]); w2 = .088 * hoch * np.sqrt(np.clip(1 - (a / .098) ** 2.4, 0, 1)) * stufe(hinten - .0085, hinten - .001, v[i]) * stufe(hinten + .0125, hinten + .005, v[i]); auf = np.maximum(np.clip(sitz, 0, None), 0) + w1 + w2
        lehne = np.stack([np.sign(u) * .10 * (w1 + w2) / .085, np.full(C, -.10 if v[i] < 0 else .30), np.ones(C)], 1); P[i] = p + n * dick[:, None] + lehne * auf[:, None]; hochw = np.maximum(w1, w2); zone[i] = np.where(hochw > .010, 1, 0); glanz[i] = .5 + .25 * mitte; fa[i] *= (1 - .30 * berg(abs(t) * breite[i], breite[i] - .0085, .0016))[:, None]
    m = np.zeros((R, C)); wand = abs(np.gradient(P[..., 2], axis=0)); oben = (zone == 1) & (wand < .0016); zone[oben] = 2; fa *= (.86 + .14 * nd.gaussian_filter(np.random.default_rng(4).normal(0, 1, (R, C)), 3)[..., None] * 3).clip(.7, 1.15); G = rumpfgewicht(h, P)
    marken = [0] + [int(np.argmin(abs(v - x))) for x in (vorn - .016, vorn - .008, vorn - .002, vorn + .004, vorn + .012, -.045, 0, .05, hinten - .012, hinten - .004, hinten + .002, hinten + .008, hinten + .016)] + [R - 1]; return Stueck(name, P, G, marken, felder[1], bild, rund=False, farbe=fa, zone=zone, glanz=glanz, innen=np.array([0, sy, .55]), fein=.0016, weite=.07, web=WEB, glatt=.16, grob=2)
def decke(name, h, vorn=-.145, hinten=.150, lang=.265, borte=.017, bild=(256, 256), wellen=.0035, saat=2):
    """Satteldecke; Bereich 1 = Borte."""
    R, C = 150, 210; sy = h.sitz[1] + .004; v = np.linspace(vorn, hinten, R); f = flanken(h, sy + v); t = np.linspace(-1, 1, C); P = np.zeros((R, C, 3)); g = np.random.default_rng(saat); zone = np.zeros((R, C), int); fa = np.ones((R, C, 3)); ph = g.uniform(0, 6.28, 6)
    for i in range(R):
        s_ = (v[i] - vorn) / (hinten - vorn); l = lang * (1 - .22 * max(0, 1 - min(s_, 1 - s_) / .10) ** 2.2); u = l * t; p, n = f(i, u); tief = np.clip((abs(u) - .13) / .14, 0, 1); w = sum(np.sin(v[i] * k + ph[j] + 2.1 * np.sign(u) + 3 * abs(u)) / (j + 1) for j, k in enumerate((95, 150, 60))); P[i] = p + n * (.0040 + .0050 * tief + wellen * tief ** 1.5 * (w + 1.2))[:, None]; rand = np.minimum(np.minimum(v[i] - vorn, hinten - v[i]), l - abs(u)); zone[i] = rand < borte; fa[i] *= (1 - .35 * berg(rand, borte, .0014) - .12 * (rand < .003))[:, None]
    G = rumpfgewicht(h, P); b = int(borte / (hinten - vorn) * R); c = int(borte / (2 * lang) * C); return Stueck(name, P, G, sorted({0, b, R - 1 - b, R - 1} | set(np.linspace(b, R - 1 - b, 7).astype(int))), sorted({0, c, C - 1 - c, C - 1} | set(np.linspace(c, C - 1 - c, 15).astype(int))), bild, rund=False, farbe=fa, zone=zone, innen=np.array([0, sy, .55]), web=WEB)
def rolle(name, h, y=.150, r=.026, breit=.105, saat=3, bild=(128, 96)):
    """Zusammengerollter Mantel hinter dem Sattel; Bereich 1: Schnüre."""
    R, C = 120, 72; sy = h.sitz[1]; x = np.linspace(-breit, breit, R); w = np.linspace(0, 2 * np.pi, C, endpoint=False); p = np.zeros((R, C, 3)); zone = np.zeros((R, C), int); g = np.random.default_rng(saat); ph = g.uniform(0, 6.28, 4)
    for i in range(R):
        q = h.strahl((x[i], sy + y, 1.2), (0, 0, -1)); q = q if q is not None else np.array([x[i], sy + y, .6]); e = np.sqrt(np.clip(1 - (abs(x[i]) / breit) ** 8, 0, 1)); s_ = min(abs(abs(x[i]) - .058), 1); eng = 1 - .20 * np.exp(-(s_ / .006) ** 2); rad = r * e * eng * (1 + .05 * np.sin(5 * w + x[i] * 40 + ph[0]) + .06 * np.sin(2 * w + ph[1] + x[i] * 25) + .035 * np.sin(9 * w + ph[2] - x[i] * 60)); spir = .10 * ((w / (2 * np.pi) * 1 + .1) % 1); p[i] = np.stack([np.full(C, x[i]), sy + y + np.cos(w) * rad * (1 + spir), q[2] + r * .92 - abs(x[i]) * .10 + np.sin(w) * rad * (1 + spir)], 1); zone[i] = s_ < .0035
    G = np.tile(rumpfgewicht(h, p[:, :1].repeat(2, 1), 2)[:, :1], (1, C, 1)); a = [int(np.argmin(abs(x - k))) for k in (-.0615, -.0545, .0545, .0615)]; return Stueck(name, p, G, sorted({0, R - 1, 4, R - 5} | set(a) | {R // 2, R // 3, 2 * R // 3}), 10, bild, zone=zone, innen=np.stack([x, np.full(R, sy + y), np.full(R, .77)], 1)[:, None], web=WEB)
def tasche(name, h, y=.085, z=.600, maß=(.022, .044, .052), bild=(96, 96)):
    """Satteltasche an der linken Seite (im Spiel gespiegelt); Bereich 1: Schnalle."""
    R, C = 90, 80; sy = h.sitz[1]; o = h.strahl((.5, sy + y, z), (-1, 0, 0)); a = h.nah(o[None])[1][0]; a = norm(a * [1, .3, .5]); q = norm(np.cross([0, 0, 1], a)); hoch = np.cross(a, q); s_ = np.linspace(-1, 1, R); w = np.linspace(0, 2 * np.pi, C, endpoint=False); se = lambda x, k: np.sign(x) * abs(x) ** k; rad = np.sqrt(np.clip(1 - abs(s_) ** 5, 0, 1)); klappe = s_ > -.05; p = o + a * maß[0] * .82 + (se(np.cos(w), .5)[None] * rad[:, None] * maß[1])[..., None] * q + (se(np.sin(w), .62)[None] * rad[:, None] * maß[0] * (1 + .10 * klappe * 1.0)[:, None])[..., None] * a + (s_ * maß[2])[:, None, None] * hoch; zone = np.zeros((R, C), int); zone[(abs(s_ + .10) < .10)[:, None] & (abs(w - np.pi / 2) < .16)[None]] = 1; fa = np.ones((R, C, 3)); fa *= (1 - .45 * berg(s_, -.07, .025))[:, None, None]; G = np.tile(h.nah(o[None])[2], (R, C, 1)); return Stueck(name, p, G, 7, 10, bild, zone=zone, farbe=fa, innen=np.broadcast_to(o + a * maß[0] * .82, (R, C, 3)), web=WEB)

# ---- Rossstirn, Kanz, Schabracke, Lamellen -----------------------------------------------------------------------------------------------------------
def kopfmantel(h, achse, winkel, reihen, luft):
    """Raster über dem Gesicht: achse = Punkte (y, z) im Kopf von den Nüstern zum Genick, vorn = Richtung quer dazu."""
    q = np.asarray(achse, float); l = np.r_[0, np.cumsum(np.hypot(*np.diff(q, axis=0).T))]; t = np.linspace(0, l[-1], reihen); m = np.stack([np.interp(t, l, q[:, i]) for i in (0, 1)], 1); d = nd.gaussian_filter1d(np.gradient(m, axis=0), 6, axis=0, mode='nearest'); d /= np.linalg.norm(d, axis=1, keepdims=True); vor = np.c_[np.zeros(reihen), -d[:, 1], d[:, 0]]; P = np.zeros((reihen, len(winkel), 3))
    for i in range(reihen):
        o = np.array([0, *m[i]])
        for j, w in enumerate(winkel): r = np.array([np.sin(w), 0, 0]) + np.cos(w) * vor[i]; k = h.strahl(o + r * .25, -r, .25); P[i, j] = (k if k is not None else o + r * .02) + r * luft
    return P, t
def rossstirn(h, name='ross.stirn'):
    """Bereiche: 0 Stahl, 1 Beschlag, 2 Farbe."""
    R, C = 170, 130; w = np.linspace(-1.30, 1.30, C); achse = [(-.690, .790), (-.610, .860), (-.540, .915), (-.512, .940)]; breite = np.interp(np.linspace(0, 1, R), [0, .06, .3, .52, .62, .72, .84, 1], [.30, .46, .62, .74, .84, .86, .60, .50]); P, l = kopfmantel(h, achse, w, R, 0)
    # Breite je Reihe: das Raster neu auf den gewünschten Winkelbereich legen
    Q = np.zeros_like(P)
    for i in range(R): q = np.linspace(-1.30 * breite[i], 1.30 * breite[i], C); Q[i] = np.stack([np.interp(q, w, P[i, :, k]) for k in range(3)], 1)
    P = weich(Q, (5, 5), False); P[..., 0] = (P[..., 0] - P[:, ::-1, 0]) / 2; n = richtungen(P, False); n = n if n[R // 2, C // 2, 1] < 0 else -n; x = np.linspace(-1, 1, C)[None]; s_ = (l / l[-1])[:, None]; grat = .0046 * np.exp(-(abs(x) / .16) ** 1.2) * stufe(.02, .18, s_); auge = np.hypot((s_ - .60) / .085, (abs(x) - .98) / .30); wulst = .0075 * berg(auge, 1.0, .22); rand = np.minimum(np.minimum(s_, 1 - s_) * 4.5, 1 - abs(x)); boerdel = .0020 * berg(rand, .05, .04); mulde = .0014 * berg(s_, .30, .012) + .0014 * berg(s_, .83, .012); P = P + n * (.0050 + grat + wulst + boerdel - mulde)[..., None]; da = auge > .80; zone = np.where(rand < .085, 1, 0); zone[(np.hypot((s_ - .735) / .055, x / .30) < 1)] = 2; fa = np.ones((R, C, 3)) * (1 - .4 * berg(np.hypot((s_ - .735) / .055, x / .30), 1, .07))[..., None]; G = np.zeros((R, C, VOLL)); G[..., KN['Kopf']] = 1; return Stueck(name, P, G, 14, 14, (192, 224), rund=False, da=np.broadcast_to(da, (R, C)).copy(), farbe=fa, zone=zone, innen=np.array([0, -.56, .86]), fein=.0010, weite=.04, web=1.0, glatt=.2)
def kanz(h, name='ross.kanz', platten=7):
    """Halspanzer aus übergreifenden Platten auf dem Kamm; Bereich 1: Ränder."""
    R, C = 210, 90; a, e = np.array([-.255, .640]), np.array([-.478, .872]); s_ = np.linspace(0, 1, R); w = np.linspace(-1.25, 1.25, C); P = np.zeros((R, C, 3)); d = (e - a) / np.linalg.norm(e - a); vor = np.array([0, d[1], -d[0]]); vor = vor if vor[2] > 0 else -vor
    for i in range(R):
        o = np.array([0, *(a + (e - a) * s_[i])])
        for j in range(C): r = np.array([np.sin(w[j]), 0, 0]) + np.cos(w[j]) * vor; k = h.strahl(o + r * .4, -r, .4); P[i, j] = k if k is not None else o + r * .05
    P = weich(P, (6, 5), False); n = norm(P - np.stack([np.zeros(R), a[0] + (e - a)[0] * s_, a[1] + (e - a)[1] * s_], 1)[:, None]); f = s_ * platten; luft = .0065 + .0055 * (1 - f % 1); x = np.linspace(-1, 1, C); grat = .0055 * np.exp(-(abs(x) / .14) ** 1.3); P = P + n * (luft[:, None] + grat[None])[..., None]; zone = (abs((f % 1)[:, None] - .06) < .06).astype(int) * np.ones((1, C), int); zone[:, abs(x) > .955] = 1; fa = np.ones((R, C, 3)) * (1 - .6 * berg(f % 1, 1.0, .05))[:, None, None]; marken = sorted({0, R - 1} | {min(R - 1, int(k * R / platten) + v) for k in range(platten) for v in (0, -1) if k * R / platten + v > 0} | {int((k + .5) * R / platten) for k in range(platten)}); G = rumpfgewicht(h, P, 4); G = np.concatenate([G, np.zeros((R, C, VOLL - T.ZAHL))], -1); return Stueck(name, P, G, marken, 10, (160, 256), rund=False, farbe=fa, zone=zone, innen=np.array([0, -.36, .72]), fein=.0012, web=1.0, glatt=.12)
def mantel(h, E, F, reihen, spalten, luft, weiter, unten=.47, haengt=.60, kappe=0):
    """
    Ringe zwischen einer Kantenlinie E und einer Mittellinie F (beide als Punkte (y, z) der Seitenansicht, von oben nach unten); jeder Ring ist die gespannte Hülle des Körpers in der Ebene durch beide.
    Unterhalb von haengt rückt nichts mehr nach innen, dort fällt der Stoff. kappe: so viele Reihen schließen oben vom Rückgrat zum ersten Ring.
    """
    lauf = lambda q, k: np.stack([np.interp(np.linspace(0, 1, k), np.linspace(0, 1, len(q)), np.asarray(q, float)[:, i]) for i in (0, 1)], 1); schwanz = h.W[:, [KN[n] for n in ('Schweif', 'Schweif2', 'Schweif3')]].sum(1) > .3; t_alt = h.t; vorn = F[-1][0] < E[-1][0]; h.t = h.t if vorn else h.t[~schwanz[h.t].any(1)]; first = lambda y: (lambda r: r[2] if r is not None else -1)(h.strahl((0.0, y, 1.3), (0, 0, -1)))
    ringe = reihen - kappe; e, f = lauf(E, ringe), lauf(F, ringe); o = []; s_ = 1 - abs(np.linspace(-1, 1, spalten))
    for i in range(ringe):
        ze, zf = max(e[i, 1], unten), max(f[i, 1], unten); a, b = np.array([0, e[i, 0], ze]), np.array([0, f[i, 0], zf]); d = norm(b - a); n = np.cross([1, 0, 0], d); l = h.schnitt(a, n); p = np.concatenate(l); p = p[(p[:, 1] < e[i, 0] + .02) if vorn else (p[:, 1] > e[i, 0] - .02)]; e2 = np.cross(n, [1.0, 0, 0]); q = np.stack([p[:, 0], (p - a) @ e2], 1); q = np.r_[q, q * [-1, 1]]; k = q[ConvexHull(q).vertices]; g = np.r_[k, k[:1]]; w = np.r_[0, np.cumsum(np.linalg.norm(np.diff(g, axis=0), axis=1))]; z = max(160, int(w[-1] / .0025)); t = np.linspace(0, w[-1], z, endpoint=False); q = np.stack([np.interp(t, w, g[:, k_]) for k_ in (0, 1)], 1); q = nd.gaussian_filter1d(q, .006 / (w[-1] / z), axis=0, mode='wrap'); dq = np.roll(q, -1, 0) - np.roll(q, 1, 0); q = q + norm(np.stack([dq[:, 1], -dq[:, 0]], 1)) * luft; p = a + q[:, :1] * np.array([1.0, 0, 0]) + q[:, 1:] * e2
        L = p[p[:, 0] >= 0]; kamm = ze > first(e[i, 0]) - .014; K = L[np.linalg.norm(L[:, 1:] - a[1:], axis=1) < .045] if kamm else L[abs(L[:, 1] - e[i, 0]) < abs(L[:, 1] - e[i, 0]).min() + .004]; ecke = K[K[:, 0].argmin()] if kamm else K[abs(K[:, 2] - ze).argmin()]; q, _ = bogen(p, p, ecke, ecke * [-1, 1, 1], (0, f[i, 0], zf)); w = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]; t = np.linspace(0, w[-1], spalten); q = np.stack([np.interp(t, w, q[:, k]) for k in range(3)], 1); q = (q + q[::-1] * [-1, 1, 1]) / 2
        if kamm: q[:3, 0] *= [0, .5, .85]; q[-3:, 0] *= [.85, .5, 0]
        if min(e[i, 1], f[i, 1]) < unten: q[:, 2] = np.minimum(q[:, 2], e[i, 1] + (f[i, 1] - e[i, 1]) * s_)
        o.append(q)
    o = np.array(o); h.t = t_alt; m = np.array([0, (E[-1][0] + F[-1][0]) / 2]); v = o[..., :2] - m; r = np.linalg.norm(v, axis=-1); hoch = o[..., 2]; frei = np.clip((haengt - hoch) / .04, 0, 1); lauf_ = r.copy()
    for i in range(1, ringe): lauf_[i] = np.where(frei[i] > 0, np.maximum(r[i], r[i] + (lauf_[i - 1] - r[i]) * frei[i]), r[i])
    tief = np.clip(haengt - .05 - hoch, 0, None); o[..., :2] = m + v * ((lauf_ + tief * weiter) / np.maximum(r, 1e-6))[..., None]
    if kappe:
        y = F[0][0] + (E[0][0] - F[0][0]) * (1 - s_) ** 1.0; grat = np.stack([np.zeros(spalten), y, np.array([first(v_) for v_ in y]) + luft], 1); k = []
        for i in range(kappe):
            t = i / kappe; q = grat * (1 - t) + o[0] * t; q[:, 2] += .06 * np.sin(np.pi * t); fuss, n, _, d = h.nah(q); k.append(np.where((t > 0), fuss + n * luft, grat))
        o = np.concatenate([np.array(k), o]); o[:kappe + 6] = nd.gaussian_filter(o, (1.5, 1.5, 0), mode='nearest')[:kappe + 6]
    return o
VORN = dict(kappe=0, E=[(-.448, .915), (-.396, .888), (-.320, .815), (-.245, .755), (-.188, .738), (-.186, .690), (-.184, .600), (-.184, .480), (-.184, .360), (-.184, .240)], F=[(-.494, .752), (-.474, .706), (-.448, .650), (-.425, .600), (-.408, .560), (-.404, .520), (-.404, .470), (-.408, .400), (-.412, .320), (-.415, .240)])
HINTEN = dict(kappe=.16, E=[(.052, .712), (.052, .700), (.052, .680), (.052, .630), (.052, .560), (.052, .480), (.052, .400), (.052, .320), (.052, .240)], F=[(.372, .690), (.392, .655), (.402, .610), (.408, .560), (.412, .500), (.414, .440), (.416, .380), (.418, .310), (.420, .240)])
def scheitel(n, p, vorn, hoch=.70):
    """Entlang Kamm und Rückgrat stoßen zwei Seiten aneinander; dort zeigt der Versatz nach oben statt zur Seite."""
    k = abs(p[..., 0]); t = np.clip(1 - k / .022, 0, 1) * (p[..., 2] > hoch); auf = norm(np.array([0, -.30 if vorn else 0, 1.0])); return norm(n * (1 - t[..., None]) + auf * t[..., None])
def aufliegen(st, h, luft=.0055, mal=6):
    """Hebt ein fertig beschriebenes Stück an, bis auch sein grobes Netz überall über der Haut liegt."""
    R, C, _ = st.p.shape; ab = (np.median(np.diff(st.reihen)) * st.glatt, np.median(np.diff(st.spalten)) * st.glatt); ri, ci = st.reihen, st.spalten; u = np.linspace(0, 1, 4); I = np.unique(np.concatenate([ri[:-1, None] + (ri[1:] - ri[:-1])[:, None] * u]).ravel()); J = np.unique(np.concatenate([ci[:-1, None] + (ci[1:] - ci[:-1])[:, None] * u]).ravel()); gi, gj = np.meshgrid(I, J, indexing='ij'); fi, fj = np.interp(I, ri, np.arange(len(ri))), np.interp(J, ci, np.arange(len(ci))); gg = np.meshgrid(fi, fj, indexing='ij')
    st.fest = True; naht = abs(st.p[-1, :, 0]).max() < .02   # die oberste Reihe liegt auf dem Rückgrat
    if naht: st.p[-3:, :, 0] *= np.array([.9, .6, 0])[:, None]
    for _ in range(mal):
        P = st.glaetten(ab)[np.ix_(ri, ci)]; q = np.stack([nd.map_coordinates(P[..., k], gg, order=1, mode='nearest') for k in range(3)], -1); fuss, n, _w, a = h.nah(q); tief = np.where(a < luft, luft - a, 0); tief = np.where(np.linalg.norm(q - fuss, axis=-1) < .05, tief, 0)
        if tief.max() < .0006: break
        weg = np.zeros((R, C, 3)); m = np.zeros((R, C)); r_, c_ = np.round(gi).astype(int), np.round(gj).astype(int); v = n * tief[..., None]; stark = tief > m[r_, c_]; m[r_[stark], c_[stark]] = tief[stark]; weg[r_[stark], c_[stark]] = v[stark]; s_ = (ab[0] / st.glatt * .55, ab[1] / st.glatt * .55); hoechst = nd.maximum_filter(m, size=(int(s_[0] * 2) | 1, int(s_[1] * 2) | 1)); g = nd.gaussian_filter(m, s_); r = np.stack([nd.gaussian_filter(weg[..., k], s_) for k in range(3)], -1); r = norm(r); r[..., 0] *= np.clip(abs(st.p[..., 0]) / .012, 0, 1); st.p = st.p + r * np.where(g > 1e-9, nd.gaussian_filter(hoechst, (s_[0] * .7, s_[1] * .7)), 0)[..., None] * 1.15
    st.rest = float(tief.max()); return st
def tuchgewicht(h, p, vorn, oben=.52, unten=.33):
    """Oben die Haut darunter, nach unten die Stoffbahnen."""
    g = rumpfgewicht(h, p, 4); erlaubt = [KN[n] for n in (('Rumpf', 'Hals', 'Hals2', 'Kopf') if vorn else ('Rumpf', 'Kruppe'))]; m = np.zeros(T.ZAHL); m[erlaubt] = 1; rest = g[..., m == 0].sum(-1); g = g * m; g[..., KN['Rumpf' if vorn else 'Kruppe']] += rest; t = stufe(oben, unten, p[..., 2]); s_ = stufe(-.085, .085, p[..., 0]); G = np.concatenate([g * (1 - t)[..., None], np.zeros(p.shape[:2] + (4,))], -1); k = TUCH + (0 if vorn else 2); G[..., k] = t * s_; G[..., k + 1] = t * (1 - s_); return G
def genaeht(name, f):
    """Fertige Tücher werden aufgehoben."""
    pfad = f'{T.LAGER}/{name}-tuch.npy'
    if not os.path.exists(pfad): np.save(pfad, f())
    return np.load(pfad)
def schabracke(h, vorn, name, saum=.235, felder=(13, 26), bild=(384, 256)):
    """Rosskleid aus Tuch; Bereiche: 1 Borte, 2 Wappenfigur."""
    import schneider as sn
    m = VORN if vorn else HINTEN; R, C = 128, 220
    def f():
        E = [(y, max(z, saum) if i < len(m['E']) - 1 else saum) for i, (y, z) in enumerate(m['E'])]; F = [(y, max(z, saum) if i < len(m['F']) - 1 else saum) for i, (y, z) in enumerate(m['F'])]; p = mantel(h, E, F, R, C, .010, .10, kappe=int(m['kappe'] * R)); u = np.linspace(-1, 1, C); t = np.linspace(0, 1, R)[:, None]; a = norm((p - p.mean(1, keepdims=True)) * [1, 1, 0]); g = np.random.default_rng(6 + vorn); ph = g.uniform(0, 6.28, 5); w = sum(np.sin(np.pi * u * k + ph[j]) / (1 + .4 * j) for j, k in enumerate((11, 17, 7, 23))); p = p + a * (.014 * stufe(.45, 1, t) * (w[None] * .55 + .6))[..., None]; p[..., 1] *= 1; halt = np.zeros((R, C)); halt[:3] = 1; rand = np.minimum(np.arange(C), np.arange(C)[::-1]); oben = p[..., 2] > (.700 if vorn else .690); halt[(rand[None] < 3) & oben] = 1; r = sn.fallen(sn.Raster(p, rund=False), h.p, h.t.tolist(), halt, None, bilder=46, abstand=.0045, masse=.35, biegung=.6); return r.p
    p = genaeht(name, f)[::-1]; z = p[..., 2]; n = richtungen(weich(p, 2, False), False); innen = np.array([0, -.28 if vorn else .20, .55]); u = np.linspace(-1, 1, C); l = np.linalg.norm(np.diff(p, axis=0), axis=2).mean(1); l = np.r_[0, np.cumsum(l)]; b = int(np.searchsorted(l, .020)); zone = np.zeros((R, C), int); zone[:b] = 1; seit = np.linalg.norm(np.diff(p, axis=1), axis=2).mean(0); q = np.r_[0, np.cumsum(seit)]; c = int(np.searchsorted(q, .016)); saumreihe = z < (.70 if vorn else .71); zone[:, :c] = np.where(saumreihe[:, :c], 1, zone[:, :c]); zone[:, -c:] = np.where(saumreihe[:, -c:], 1, zone[:, -c:]); fa = np.ones((R, C, 3)); fa[b:b + 1] *= .65
    # Kreuz auf jeder Seite, entlang der Rasterlinien, damit die Farbgrenzen auch im groben Netz stimmen
    zeile = lambda w: int(np.clip(round(np.interp(w, l, np.arange(R))), 0, R - 1)); spalte = lambda w: int(np.clip(round(np.interp(w, q, np.arange(C))), 0, C - 1)); extra_r, extra_s = set(), set(); lang, dick = (.074, .0125) if vorn else (.080, .0135)
    for s_ in (-1, 1):
        mj = int((.5 + s_ * (.262 if vorn else .262)) * C); mi = int(np.argmin(abs(z[:, mj] - (.455 if vorn else .470)))); ra, rb, rc, rd = [zeile(l[mi] + w) for w in (-lang, -dick, dick, lang * .82)]; ca, cb, cc, cd = [spalte(q[mj] + w) for w in (-lang * .82, -dick, dick, lang * .82)]; zone[ra:rd, cb:cc] = 2; zone[rb:rc, ca:cd] = 2; extra_r |= {ra, rb, rc, rd}; extra_s |= {ca, cb, cc, cd}
    fa *= (1 - .25 * berg(z, z.min(), .05))[..., None]; G = tuchgewicht(h, p, vorn)
    def linien(fest, von, bis, zahl, eng):
        """Gleichmäßige Rasterlinien, die den festen ausweichen."""
        fest = sorted(set(fest)); return sorted(set(fest) | {int(v) for v in np.linspace(von, bis, zahl) if min(abs(int(v) - w) for w in fest) > eng})
    return aufliegen(Stueck(name, p, G, linien({0, b, R - 1} | extra_r, b, R - 1, felder[0], 3), linien({0, c, C - 1 - c, C - 1} | extra_s, c, C - 1 - c, felder[1], 3), bild, rund=False, farbe=fa, zone=zone, innen=innen, web=WEB, fein=.0035), h)
def lamellen(h, vorn, name, saum=.375, hoch=.026, breit=.0165, felder=(12, 24), bild=(384, 256)):
    """Rosspanzer aus Lamellen; Bereich 1: Ledersaum."""
    m = VORN if vorn else HINTEN; R, C = 200, 420; schneide = lambda q: [(y, max(z, saum)) for y, z in q]; p = mantel(h, schneide(m['E']), schneide(m['F']), 90, 160, .010, .06, kappe=int(m['kappe'] * 90)); p = nd.zoom(p, (R / 90, C / 160, 1), order=1); p = weich(p, (5, 5), False)[::-1]; n = richtungen(p, False); innen = np.array([0, -.28 if vorn else .20, .55]); n = scheitel(n * np.sign((n * (p - innen)).sum(-1).mean()), p, vorn); l = np.linalg.norm(np.diff(p, axis=0), axis=2); l = np.concatenate([np.zeros((1, C)), np.cumsum(l, 0)]); q = np.linalg.norm(np.diff(p, axis=1), axis=2); q = np.concatenate([np.zeros((R, 1)), np.cumsum(q, 1)], 1); q = q - q[:, C // 2:C // 2 + 1]; f = l / hoch; g = (q / breit + .5 * (np.floor(f) % 2)); fx, gx = f % 1, abs(g % 1 - .5) * 2; platte = .0045 * (1 - fx * .75) * np.sqrt(np.clip(1 - np.clip((gx - .70) / .30, 0, 1) ** 2, 0, 1)); rund_ = np.clip(1 - ((.30 - fx) / .30).clip(0) ** 2 * (gx ** 2) * 1.2, 0, 1); p = p + n * (.005 + platte * rund_)[..., None]; dunkel = (1 - .55 * stufe(.80, 1, gx)) * (1 - .55 * stufe(.90, 1.0, fx)) * (1 - .55 * (np.hypot((g % 1 - .5) * 1.0, (fx - .62) * 1.6) < .09)); fa = np.ones((R, C, 3)) * dunkel[..., None]; zone = np.zeros((R, C), int); b = int(np.searchsorted(l.mean(1), .012)); zone[:b] = 1; rand = np.minimum(np.arange(C), np.arange(C)[::-1]) < 9; zone[:, rand] = 1; G = tuchgewicht(h, p, vorn, .30, .20); return aufliegen(Stueck(name, p, G, sorted({0, b, R - 1} | set(np.linspace(b, R - 1, felder[0]).astype(int))), sorted({0, 9, C - 10, C - 1} | set(np.linspace(9, C - 10, felder[1]).astype(int))), bild, rund=False, farbe=fa, zone=zone, innen=innen, web=1.0, fein=.0014), h)

# ---- Zugpferd ----------------------------------------------------------------------------------------------------------------------------------------
def uebertragen(von, nach, q):
    """Punkte der Seitenansicht (y, z) von einem Pferd aufs andere; beide haben dieselbe Vorlage, also dieselben Dreiecke."""
    aus = []
    for y, z in np.atleast_2d(q):
        h, _, i, _ = von.baum.find_nearest([0.0, float(y), float(z)]); k = von.t[i]; a, c, e = von.p[k]; e0, e1, e2 = c - a, e - a, np.array(h) - a; m = np.linalg.lstsq(np.stack([e0, e1], 1), e2, rcond=None)[0]; g = np.array([1 - m.sum(), *m]); r = np.array([0, y, z]) - np.array(h); aus.append((g @ nach.p[k] + r)[1:])
    return np.array(aus)
def aussen(von, nach, yz):
    """Wie oben, aber für einen Punkt auf der Flanke oder Wange."""
    o = von.strahl((.5, *yz), (-1, 0, 0)); h, _, i, _ = von.baum.find_nearest(o.tolist()); k = von.t[i]; a, c, e = von.p[k]; m = np.linalg.lstsq(np.stack([c - a, e - a], 1), np.array(h) - a, rcond=None)[0]; return tuple((np.array([1 - m.sum(), *m]) @ nach.p[k])[1:])
def kumt(name, h, oben, unten, bild=(384, 96)):
    """Gepolstertes Kumt; Bereich 1: Wulst vorn, 2: Farbstreifen."""
    o, u = np.array([0, *oben]), np.array([0, *unten]); d = norm(u - o); ax = np.cross([1, 0, 0], d); ax = ax if ax[1] < 0 else -ax; p, a = h.umriss(o, ax, mitte=(o + u) / 2, luft=.016); i = np.argmax(p[:, 2]); p, a = np.roll(p, -i, 0), np.roll(a, -i, 0); C = 150; l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.r_[p, p[:1]], axis=0), axis=1))]; t = np.linspace(0, l[-1], C, endpoint=False); g = lambda v: np.stack([np.interp(t, l, np.r_[v, v[:1]][:, k]) for k in range(3)], 1); m, n = g(p), norm(g(a)); s_ = t / l[-1]; dick = .80 + .42 * np.sin(np.pi * np.clip(s_ * 2 % 1, 0, 1)) ** 1.4; R = 84; w = np.linspace(-np.pi, np.pi, R); wulst = berg(w, .95, .38); ra = .017 + .0085 * np.cos(w) * 0 + .0070 * wulst; rb = .024 + .0070 * wulst; falten = 1 + .02 * np.sin(s_ * 2 * np.pi * 38)[None] * berg(w, -.6, .8)[:, None]; P = m[None] + (np.cos(w)[:, None] * ra[:, None] * dick[None] * falten)[..., None] * n[None] + (np.sin(w)[:, None] * rb[:, None] * dick[None])[..., None] * ax; kehle = berg(w, .42, .10); P = P - n[None] * (kehle[:, None] * .0055)[..., None]; zone = np.zeros((R, C), int); zone[(w > .52) & (w < 1.9)] = 1; zone[abs(w - .42) < .09] = 2; fa = np.ones((R, C, 3)) * (1 - .55 * berg(w, .54, .05) - .4 * berg(w, .30, .05))[:, None, None]; G = np.tile(h.nah(m)[2][None], (R, 1, 1)); st = Stueck(name, P, G, 10, 26, bild, farbe=fa, zone=zone, innen=np.broadcast_to(m, (R, C, 3)), web=WEB); st.zug = (m, n, ax, s_); return st
def fahrzeug(h, r):
    """Alles, was das Zugpferd trägt: Kumthölzer, Kammdeckel, Bauchgurt, Umgang; r = Reitpferd als Maß."""
    k = kumt('gaul.kumt', h, *uebertragen(r, h, [(-.292, .790), (-.418, .566)])); m, n, ax, s_ = k.zug; z = Zeug('gaul.sielen', h); C = len(m); z.augen = []
    for s in (1, -1):
        j = np.array([i for i in range(C) if .035 < (s_[i] if s > 0 else 1 - s_[i]) < .46]); j = j if s > 0 else j[::-1]; s = np.sign(m[j[len(j) // 2], 0]); q = m[j] + n[j] * .021 + ax * .010; spitze = q[0] + np.array([s * .012, .006, .042]); q = np.r_[[spitze + [s * .004, .004, .028]], [spitze], q]; z.stab(q, np.r_[.0050, .0075, np.full(len(j), .0085)], zone=1, abstand=.03); z.stab([q[0] - [0, 0, .004], q[0] + [0, 0, .004], q[0] + [0, 0, .016]], [.004, .0105, .005], zone=1, n=7, abstand=.008); k_ = q[2 + int(len(j) * .52)]; z.ring(k_ + [s * .008, 0, 0], (0, 1, .2), .012, .003); o_ = q[2 + int(len(j) * .16)] + [s * .006, 0, .010]; z.ring(o_, (0, 1, .2), .009, .0022)
        if s > 0: z.augen = np.array([o_, k_])   # Zügelauge und Zughaken links
    sy = h.sitz[1]; o = np.array([0, sy - .02, .76]); u = np.array([0, sy - .05, .33]); p, a = h.umriss(o, np.cross([1, 0, 0], norm(u - o)), mitte=(0, sy, .56), luft=.001); z.streifen(p, a, .026, zu=True, abstand=.03); e = p[p[:, 0] > 0][np.abs(p[p[:, 0] > 0][:, 2] - .655).argmin()]; q, b = bogen(p, a, e, e * [-1, 1, 1], o); z.streifen(q + b * .003, b, .060, .0065, abstand=.024); z.streifen(q + b * .0095, b, .018, .0020, zone=2, abstand=.024)
    for s in (1, -1): e = p[p[:, 0] * s > 0][np.abs(p[p[:, 0] * s > 0][:, 2] - .575).argmin()]; z.knopf(e + [s * .004, 0, 0], (s, 0, 0), .014, .008)
    # Umgang um die Hinterhand mit Tragriemen, Schweifriemen
    a_, b_ = uebertragen(r, h, [(.392, .655), (.405, .540)]); o = np.array([0, sy + .02, .570]); u = np.array([0, b_[0], b_[1]]); p, a = h.umriss(o, np.cross([1, 0, 0], norm(u - o)), luft=.0015, nur=lambda q: abs(q[:, 0]) < .2); L = p[p[:, 0] > 0]; L = L[np.abs(L[:, 1] - sy - .02) < .008]; e = L[np.abs(L[:, 2] - .57).argmin()]; q, b = bogen(p, a, e, e * [-1, 1, 1], u); z.streifen(q, b, .022, abstand=.024)
    for y in (.17, .26): o = np.array([0, y, .8]); p, a = h.umriss(o, (0, 1, -.1), luft=.001, nur=lambda v: v[:, 2] > .4); ziel = [q[q[:, 0] * s > .02][np.abs(q[q[:, 0] * s > .02][:, 1] - y).argmin()] for s in (1, -1)]; r_, c_ = bogen(p, a, ziel[0], ziel[1], o); z.streifen(r_, c_, .013, abstand=.024)
    y = np.linspace(sy + .02, a_[0] - .02, 40); q = np.array([h.strahl((0.0, v, 1.2), (0, 0, -1)) for v in y]); q[:, 2] = nd.gaussian_filter1d(q[:, 2], 2, mode='nearest') + .0015; z.streifen(q, norm(np.c_[np.zeros(40), -np.gradient(q[:, 2], y), np.ones(40)]), .013, abstand=.03); return [k.fertig(), z]
@teil
def gaulzeug():
    h, r = haut('gaul'), haut('ross'); m = {k: (aussen(r, h, v) if k in ('maul', 'schnalle', 'auge') else tuple(map(tuple, uebertragen(r, h, v)))) for k, v in ROSSKOPF.items()}; z = zaum('gaul.zaum', h, m, .0125, schmuck=False, scheuklappen=True); f = fahrzeug(h, r); return [z] + f + [T.Gelenke('gaul.punkte', np.r_[z.gebiss[None], f[1].augen])]
gaulzeug.braucht = 'gaul'

# ---- Zusammenstellung -------------------------------------------------------------------------------------------------------------------------------
@teil
def rosszeug():
    h = haut('ross'); z = zaum('ross.zaum', h, ROSSKOPF, .0125); return [z, gurte('ross.gurt', h, h.sitz[1], vorn=False, hinten=False), gurte('ross.schmuck', h, h.sitz[1], bauch=False), gurte('ross.riemen', h, h.sitz[1], bauch=False, schmuck=False, breit=.011), T.Gelenke('ross.punkte', z.gebiss[None])]
@teil
def rosssattel():
    h = haut('ross'); return [x.fertig() for x in (sattel('ross.sattel', h), sattel('ross.reitsattel', h, .55, bild=(192, 192)), decke('ross.decke', h), rolle('ross.rolle', h), tasche('ross.tasche', h))]
@teil
def rossharnisch():
    h = haut('ross'); return [x.fertig() for x in (rossstirn(h), kanz(h), lamellen(h, True, 'ross.panzer.v'), lamellen(h, False, 'ross.panzer.h'))]
@teil
def rosskleidv(): return [schabracke(haut('ross'), True, 'ross.kleid.v').fertig()]
@teil
def rosskleidh(): return [schabracke(haut('ross'), False, 'ross.kleid.h').fertig()]
for f in (rosszeug, rosssattel, rossharnisch, rosskleidv, rosskleidh): f.braucht = 'ross'
def bedeckt(stuecke):
    """Prüft Dreiecke einer Haut: Trifft jeder Strahl nach außen eines der Stücke, sieht sie niemand mehr."""
    from mathutils.bvhtree import BVHTree
    v, f = [], []
    for s in stuecke:
        for P in (s.P,): r, c, _ = P.shape; o = sum(len(x) for x in v); i = np.arange(r * c).reshape(r, c) + o; v.append(P.reshape(-1, 3)); f += np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 4).tolist()
    baum = BVHTree.FromPolygons(np.concatenate(v).tolist(), f)
    def frei(p, n):
        """p, n: (Dreiecke, 3, 3); True = bleibt."""
        aus = np.ones(len(p), bool)
        for i, (q, m) in enumerate(zip(p, n)):
            d = norm(m.mean(0)); a = norm(np.cross(d, [0, 0, 1] if abs(d[2]) < .9 else [1, 0, 0])); b = np.cross(d, a); mitte = q.mean(0); ok = True
            for w in [None] + list(np.arange(8) * np.pi / 4):
                r = d if w is None else norm(d + 1.25 * (np.cos(w) * a + np.sin(w) * b))
                for x in ((mitte, *q) if w is None else (mitte,)):
                    if baum.ray_cast((x - d * .012).tolist(), r.tolist(), .45)[0] is None: ok = False; break
                if not ok: break
            aus[i] = not ok
        return aus
    return frei
def unterkleid(alle):
    """Leiber ohne die Dreiecke, die unter Rosskleid oder Rosspanzer ohnehin verschwinden: So scheint nie Fell durch das Tuch."""
    n = {s.name: s for s in alle}
    for name, teile_ in (('ross.unterkleid', ('ross.kleid.v', 'ross.kleid.h')), ('ross.unterpanzer', ('ross.panzer.v', 'ross.panzer.h'))):
        if 'ross' in n and all(t in n for t in teile_): n['ross'].varianten[name] = bedeckt([n[t] for t in teile_])
