"""
Rotwild, Wildschwein und Schaf. Hirsch und Hirschkuh sind umgeformte gemeinfreie Vorlagen (siehe README); Schwein und Schaf entstehen aus derselben Hirschkuh, das Vlies aus eigener Form.
Achsen, Knochen und Farben je Ecke wie in tiere.py; g = helle Zeichnung gilt hier am ganzen Tier, bei Horn (r = 250) ist b die Helligkeit von dunkel bis blank.
"""
import os
import bpy   # stellt auch mathutils bereit
import numpy as np
from scipy import ndimage as nd
from scipy.spatial import cKDTree
import quellen, relief, tiere as T
from relief import norm
from tiere import KN, stufe, berg, drin, teil, HUF, HAUT, HORN, Fell, Gelenke, Haar

HIRSCH, HINDIN = 'hirsch', 'hindin'
GRAU = np.array([.3, .55, .15]); BEINE = ('VL', 'VR', 'HL', 'HR')

# ---- Werkzeug ---------------------------------------------------------------------------------------------------------------------------------
def vereint(datei, netze, rund=1, naht=.012):
    """Fügt mehrere Netze einer Vorlage zusammen; ihre Karten liegen danach nebeneinander (u durch die Zahl der Netze geteilt). Liefert Ecken, Dreiecke, Bildlagen und die Nummer des Netzes je Dreieck."""
    import bmesh
    d = T.lade(datei, netze); P, F, U = [], [], []; k = 0
    for i, n in enumerate(netze): v, f, uv = d[n]; P.append(v); F += [tuple(int(x) + k for x in q) for q in f]; U.append((uv + [i, 0]) / [len(netze), 1]); k += len(v)
    m = bpy.data.meshes.new('v'); m.from_pydata(np.concatenate(P).tolist(), [], F); m.uv_layers.new(name='u').data.foreach_set('uv', np.concatenate(U).ravel().astype('float32')); b = bmesh.new(); b.from_mesh(m); bmesh.ops.remove_doubles(b, verts=[v for v in b.verts if v.is_boundary], dist=naht); b.to_mesh(m); b.free(); o = bpy.data.objects.new('v', m); bpy.context.scene.collection.objects.link(o)
    if rund: s = o.modifiers.new('g', 'SUBSURF'); s.levels = s.render_levels = rund; s.uv_smooth = 'PRESERVE_BOUNDARIES'
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data; v = np.zeros(len(e.vertices) * 3); e.vertices.foreach_get('co', v); u = np.zeros(len(e.loops) * 2); e.uv_layers.active.data.foreach_get('uv', u); t, uv = T.dreiecke([tuple(q.vertices) for q in e.polygons], u.reshape(-1, 2)); return v.reshape(-1, 3), t, uv, np.clip((uv[..., 0].mean(1) * len(netze)).astype(int), 0, len(netze) - 1)
def bilder(datei, namen, w, h):
    """Karten einer Vorlage nebeneinander, jede w × h."""
    T.lade(datei, []); return np.concatenate([T.groesse(T.bilddaten(n), w, h) for n in namen], 1)
def augpunkte(datei): v = T.lade(datei, ['Eyes'])['Eyes'][0]; v = v[v[:, 0] > 0]; m = (v.max(0) + v.min(0)) / 2; return [tuple(m), (-m[0], m[1], m[2])], np.ptp(v[:, 2]) / 2
def bemalen(bild, p, t, uv, weite, neigung=None, satt=.30, tiefe=.75):
    """Trennt die Karte einer Vorlage in feine Zeichnung und natürliche Helligkeit je Ecke; liefert (Zeichnung, Neigung, Glanz) und die Helligkeit."""
    h, w = bild.shape[:2]; nr, g, da = T.abdruck(uv, w, h); ton, mittel, _ = T.farbtrennung(np.clip(bild, .004, 1) ** 2.2, p, t, nr, g, da, weite, None, satt, tiefe); feld = np.log(np.maximum(ton.mean(-1), .2)); feld = nd.gaussian_filter(feld, .7) - nd.gaussian_filter(feld, 5); n = np.stack([-np.gradient(feld, axis=1), np.gradient(feld, axis=0)], -1) * 1.1
    saum = np.clip(nd.distance_transform_edt(da) / 6, 0, 1); saum = saum * saum * (3 - 2 * saum); ton = 1 + (ton - 1) * (.35 + .65 * saum)[..., None]   # an den Rändern der Karteninseln läuft die Zeichnung aus, damit keine Naht bleibt
    if neigung is not None: z = neigung * 2 - 1; gut = z[..., 2] > .2; l = np.maximum(np.linalg.norm(z, axis=-1), .2); n += np.stack([nd.gaussian_filter(np.where(gut, np.clip(z[..., k] / l, -.85, .85), 0), .6) for k in (0, 1)], -1)
    return (ton, n * saum[..., None], np.clip(.60 + .5 * (ton.mean(-1) - 1), .3, .9)), mittel @ GRAU
def himmel(p, t, weite=.16, stark=.80): hz = T.freiheit(p, T.eckrichtung(p, t), p, t, weite); return np.clip(1 - stark * (1 - hz) ** 1.15, .42, 1)
def marken(p, g, kopf, hals2, hals, ohr, schweif, mitte, schulter, keule, vorn, hinten, weiten):
    """
    Zu welchem Knochen eine Ecke gehört und wie weit der Übergang dort reicht. kopf, hals2, hals: Grenze als (y, z, Richtung y, Richtung z); ohr: Prüfung (x, y, z); schweif: Vieleck samt größtem x; mitte: y zwischen Rumpf und Kruppe;
    schulter, keule: Vielecke (y, z) samt kleinstem x; vorn, hinten: Prüfung des freien Beins (x, y, z) mit Höhen von Sprunggelenk (oder Karpus) und Fessel; weiten: Rumpf, Hals, Kopf, Ohr, Schweif, Ober, Unter, Röhre, Huf.
    """
    x, y, z = abs(p[:, 0]), p[:, 1], p[:, 2]; L = p[:, 0] > 0; m = np.where(y > mitte, KN['Kruppe'], KN['Rumpf']); r = np.full(len(p), weiten[0]); jenseits = lambda e: (y - e[0]) * e[2] + (z - e[1]) * e[3] > 0; a = y < mitte
    for e, n, w in ((hals, 'Hals', weiten[1]), (hals2, 'Hals2', weiten[1]), (kopf, 'Kopf', weiten[2])): a = a & jenseits(e); m[a] = KN[n]; r[a] = w
    o = a & ohr(x, y, z); m[o] = np.where(L, KN['OhrL'], KN['OhrR'])[o]; r[o] = weiten[3]; s = drin(p, schweif[0]) & (x < schweif[1]); g3 = np.stack([np.linalg.norm(p[:, 1:] - g[KN[n]][1:], axis=1) for n in ('Schweif', 'Schweif2', 'Schweif3')], 1).argmin(1); m[s] = KN['Schweif'] + g3[s]; r[s] = weiten[4]
    for maske, w in ((o, weiten[3]), (s, weiten[4])): r = np.minimum(r, w + .5 * cKDTree(p[maske]).query(p)[0])   # Kleines strahlt nicht weit ins Große
    for b, (ecken, xk), (frei, z1, z2) in (('V', schulter, vorn), ('H', keule, hinten)):
        a = drin(p, ecken) & (x > xk) & (m < 2); f = frei(x, y, z)
        for maske, n, w in ((a & ~f, 'Ober', weiten[5]), (f, 'Unter', weiten[6]), (f & (z < z1), 'Roehre', weiten[7]), (f & (z < z2), 'Huf', weiten[8])): m[maske] = np.where(L, KN[n + b + 'L'], KN[n + b + 'R'])[maske]; r[maske] = w
    return m, r

class Tier:
    """Eine Vorlage auf dem Weg ins Spiel: p Ecken (zuletzt beide Augen und ein Sitzpunkt), p0 dieselben in den Maßen der Vorlage, G Gelenke, W Gewichte."""
    def __init__(s, datei, gelenke, sitz, grenzen):
        s.datei = datei; s.p, s.t, s.uv, s.netz = vereint(datei, ['Body', 'Head']); s.auge, s.ar = augpunkte(datei); s.p = np.r_[s.p, np.array(s.auge + [sitz])]; s.G0 = s.G = T.gelenke(gelenke); m, r = marken(s.p, s.G, **grenzen); s.W = T.gewichte(s.p, s.t, m, r); s.p0 = s.p.copy(); s.x, s.y, s.z = abs(s.p0[:, 0]), s.p0[:, 1], s.p0[:, 2]; s.kopf = np.zeros(len(s.p), bool); s.kopf[np.unique(s.t[s.netz == 1])] = True; s.M = np.eye(3); s.null = np.zeros(3); s.s = 1.0; s.winkel = {}
        s.augab = np.linalg.norm(s.p0 - np.c_[np.sign(s.p0[:, 0]) * s.auge[0][0], np.full(len(s.p0), s.auge[0][1]), np.full(len(s.p0), s.auge[0][2])], axis=1)
    def w(s, *namen): return s.W[:, [KN[n] for n in namen]].sum(1)
    def glieder(s, vorn, hinten):
        """Dicke von Unterarm (Unterschenkel) und Röhre gegenüber der Vorlage."""
        paare = {}
        for b in BEINE:
            for a, e, k in zip(('Unter', 'Roehre'), ('Roehre', 'Huf'), vorn if b[0] == 'V' else hinten): paare[KN[a + b]] = (s.G[KN[e + b]], k)
        s.p = T.auf_achse(s.p, s.W, s.G, paare)
    def stellen(s, **winkel): s.winkel, s.G0 = winkel, s.G; s.p, s.G = T.stellen(s.p, s.W, s.G, winkel)
    def aufstellen(s, hoehe, rist, mitte):
        """Alle Hufe auf den Boden, dann auf Spielmaß: rist = y im Maß der Vorlage, an dem die Höhe gilt."""
        p, W, G = s.p, s.W, s.G; tiefst = {b: p[W[:, KN['Huf' + b]] > .8][:, 2].min() for b in BEINE}; boden = min(tiefst.values())
        for b, z0 in tiefst.items(): a = W[:, [KN[n + b] for n in ('Unter', 'Roehre', 'Huf')]].sum(1); o = G[KN['Unter' + b]][2]; k = (o - boden) / (o - z0); p[:, 2] -= np.clip(o - p[:, 2], 0, None) * (k - 1) * a; [G.__setitem__((KN[n + b], 2), o - (o - G[KN[n + b]][2]) * k) for n in ('Roehre', 'Huf')]
        s.s = hoehe / (p[(s.x < .3) & (abs(s.y - rist) < .3)][:, 2].max() - boden); s.null = np.array([0, mitte, boden]); s.p, s.G = (p - s.null) * s.s, (G - s.null) * s.s
    def anbau(s, p, knochen='Kopf'): W = np.zeros((len(p), T.ZAHL)); W[:, KN[knochen]] = 1; return (T.stellen(p, W, s.G0, s.winkel)[0] - s.null) * s.s, W
    def fertig(s, name, farbe, karte, anteile, blick, auge=.86, leiht=None, bedeckt=None):
        if bedeckt is not None: b = ~bedeckt[s.t].all(1); s.t, s.uv = s.t[b], s.uv[b]
        k = len(s.p) - 3; n = T.eckrichtung(s.p, s.t); os.makedirs(T.LAGER, exist_ok=True); np.savez(f'{T.LAGER}/{name}.npz', p=s.p, t=s.t, W=s.W, G=s.G, p0=s.p0, n=n); haut = Fell(name, s.p, s.t, s.uv, s.W, farbe, *karte, anteile); haut.leiht = leiht; q = s.p[:k]; print(name, 'Dreiecke', len(s.t), 'davon', [int(len(s.t) * a) for a in anteile], 'Länge', np.ptp(q[:, 1]).round(3), 'Breite', np.ptp(q[:, 0]).round(3), 'Höhe', q[:, 2].max().round(3), 'Boden', q[:, 2].min().round(4))
        return [haut, Gelenke(name + '.gelenke', np.r_[s.G, s.p[k + 2:k + 3], T.sohlen(s.p, s.W, s.G)]), T.augen(name + '.auge', s.p[k:k + 2], s.ar * s.s * auge, blick)]
def farben(dunkel, hell, nat, licht): return np.stack([np.clip(dunkel, 0, 1) * 200, np.clip(hell, 0, 1) * 255, nat * 128, licht * 255], 1)
def natur(hell, maske, stark, lo, hi): return np.clip((hell / np.median(hell[maske])) ** stark, lo, hi)
def zottel(name, tier, orte, laenge, stufen, breit, dick, knochen, los, ziel, saat=4, luft=.004, zug=.35):
    """Lose Haarbüschel an gegebenen Punkten der Haut; knochen(ort) liefert (a, b, Gewicht)."""
    from mathutils.bvhtree import BVHTree
    rnd = np.random.default_rng(saat); baum = BVHTree.FromPolygons(tier.p.tolist(), tier.t.tolist()); form = lambda q, d: np.minimum(1, q * 4 + .4) * (1 - q ** 2.2) * d; q = np.linspace(0, 1, stufen + 1); o = []
    for i, (ort, n) in enumerate(orte): weg = T.fall(baum, ort - n * .002, norm(n * los[0] + np.asarray(los[1])), laenge * rnd.uniform(.7, 1.15), stufen, zug, luft, rnd, .10, norm(np.asarray(ziel, float))); a, b, g = knochen(ort); o.append((weg, form(q, breit * rnd.uniform(.75, 1.2)), form(q, dick), np.broadcast_to(norm(np.cross(n, ziel) + 1e-4), weg.shape), (.66 + .30 * q) * rnd.uniform(.84, 1.10), a, b, np.full(len(weg), g)))
    grob = [(w[::stufen // 2 or 1][:3], b[::stufen // 2 or 1][:3] * 1.9, d[::stufen // 2 or 1][:3], r[::stufen // 2 or 1][:3], h[::stufen // 2 or 1][:3], a, k, g[::stufen // 2 or 1][:3]) for w, b, d, r, h, a, k, g in o[::4]]; h = Haar(name, o, grob); h.seiten = 3; return h

# ---- Hirsch -----------------------------------------------------------------------------------------------------------------------------------
HIRSCHGELENKE = dict(Rumpf=(0, -.6, 3.0), Kruppe=(0, .9, 3.2), Hals=(0, -1.45, 3.35), Hals2=(0, -2.0, 3.95), Kopf=(0, -2.2, 4.60), OhrL=(.32, -2.12, 4.84), Schweif=(0, 2.1, 3.62), Schweif2=(0, 2.32, 3.55), Schweif3=(0, 2.43, 3.40), Maehne=(0, -1.4, 4.1), Maehne2=(0, -1.95, 4.6),
    OberV=(.55, -1.18, 3.05), UnterV=(.50, -.98, 2.28), RoehreV=(.42, -1.05, 1.42), HufV=(.45, -1.04, .42), OberH=(.42, 1.45, 3.2), UnterH=(.55, 1.42, 2.38), RoehreH=(.47, 2.24, 1.62), HufH=(.47, 2.20, .42))
HIRSCHGRENZEN = dict(kopf=(-2.375, 4.52, -.591, .806), hals2=(-2.0, 3.95, -.555, .832), hals=(-1.35, 3.6, -.86, .51), ohr=lambda x, y, z: (x > .27) & (y > -2.22) & (z > 4.70) & (y + (z - 4.9) * .4 > -2.2), schweif=([(2.07, 3.8), (2.12, 3.5), (2.27, 3.45), (2.27, 3.0), (2.7, 3.0), (2.7, 3.8)], .22), mitte=.5,
    schulter=([(-.95, 3.95), (-1.75, 3.05), (-1.68, 2.45), (-1.3, 2.2), (-.65, 2.2), (-.50, 3.0)], .44), keule=([(.95, 3.1), (1.3, 3.95), (2.0, 3.65), (2.35, 3.1), (2.25, 2.1), (1.5, 2.0), (1.05, 2.4)], .30), vorn=(lambda x, y, z: (z < 2.32 - .25 * (y + 1)) & (x > .2) & (y < -.62) & (y > -1.6), 1.40, .44), hinten=(lambda x, y, z: (z < 2.30 + .30 * (y - 1.5)) & (y > 1.12) & (x > .12), 1.62, .44), weiten=(1.0, .85, .40, .10, .14, .60, .34, .20, .13))
def spitzen(p, umkreis=.16):
    """Wie dünn das Geweih an einer Ecke ist: an den Enden der Sprosse 1, an der Stange 0."""
    aus = []
    for q in p: i = p[np.linalg.norm(p - q, axis=1) < umkreis]; aus.append(np.ptp((i - i.mean(0)) @ np.linalg.svd(i - i.mean(0))[2][-1]) if len(i) > 4 else 0)
    return stufe(.115, .035, np.array(aus))
@teil
def hirsch():
    a = Tier(HIRSCH, HIRSCHGELENKE, (0, -.2, 3.9), HIRSCHGRENZEN); x, y, z = a.x, a.y, a.z; a.glieder((.94, .84), (.94, .84)); a.stellen(Hals=9, Hals2=5, Kopf=-9, Schweif=16); a.aufstellen(.64, -.8, .30)
    karte, hell = bemalen(bilder(HIRSCH, ['body', 'head'], 500, 500), a.p, a.t, a.uv, .045, bilder(HIRSCH, ['deer-body-normal.png', 'deer-head-normal.png'], 500, 500)); hals = a.w('Hals', 'Hals2'); kw = a.w('Kopf', 'OhrL', 'OhrR'); nat = natur(hell, (abs(y) < 1) & (z > 2.5), .55, .6, 1.5); nat = np.where(hals > .4, natur(hell, hals > .8, .5, .7, 1.4), nat); nat = np.where(a.kopf, natur(hell, a.kopf, .75, .5, 1.7), nat)
    # Mähne am Hals, dunkle Läufe und Bauchlinie; hell sind Spiegel, Kinn und ein Schimmer ums Auge
    dunkel = np.maximum.reduce([stufe(-1.15, -1.75, y + (3.4 - z) * .30) * stufe(.95, .30, kw) * .95, .60 * stufe(2.0, .9, z), .50 * stufe(2.35, 2.1, z) * stufe(-.9, -.5, y) * stufe(.55, .25, x), .55 * stufe(-3.1, -3.45, y) * stufe(4.75, 4.95, z + (y + 3.4) * -.2), .85 * stufe(.150, .105, a.augab)]); spiegel = stufe(1.78, 2.08, y + (z - 3.4) * .10) * stufe(2.55, 2.85, z) * stufe(.62, .36, x)
    f = farben(dunkel, np.maximum.reduce([.95 * spiegel, .55 * stufe(4.45, 4.32, z) * stufe(-2.9, -3.2, y), .22 * berg(a.augab, .19, .06)]), nat, himmel(a.p, a.t)); f[a.w('Schweif', 'Schweif2', 'Schweif3') > .5, 1] = 90; f[z < .22, 0] = HUF; f[a.kopf & (y < -3.44) & (z > 4.47) & (x < .16), 0] = HAUT; aus = a.fertig('hirsch', f, karte, (.27, .04), (.70, -.62, .22))
    # Geweih: sitzt fest am Kopf, an der Rose dunkel und geperlt, an den Enden blank
    v, g, u = T.lade(HIRSCH, ['Horns'])['Horns']; t, uv = T.dreiecke(g, u); c = np.array(HIRSCHGELENKE['Kopf']); q, W = a.anbau(c + (v - c) * [.86, .90, .90] + [0, 0, .035]); karte, _ = bemalen(bilder(HIRSCH, ['deer-antlers.png'], 200, 200), q, t, uv, .02, bilder(HIRSCH, ['deer-antlers-normal.png'], 200, 200), .2, .9); weit = np.linalg.norm(v - np.array([0, -2.3, 5.0]), axis=1)
    f = np.stack([np.full(len(q), HORN), np.zeros(len(q)), np.clip(.10 + .28 * stufe(.3, 1.6, weit) + .62 * spitzen(v), 0, 1) * 255, np.clip(himmel(q, t, .05, .6), .6, 1) * 255], 1); aus.append(Fell('hirsch.geweih', q, t, uv, W, f, karte[0], karte[1], np.clip(karte[2] + .12, 0, 1), (.62, .13)))
    # Brunftmähne: Zotteln an Kehle und Halsunterseite
    rnd = np.random.default_rng(6); n = T.eckrichtung(a.p, a.t); k = np.where((hals > .75) & (n[:, 2] < .25) & (y + (3.4 - z) * .30 < -1.75) & (x < .34))[0]; k = k[rnd.permutation(len(k))]; orte = []; [orte.append((a.p[i], n[i])) for i in k if all(np.linalg.norm(a.p[i] - o[0]) > .0125 for o in orte)]
    def an(ort): u = (ort - a.G[KN['Hals']]) @ norm(a.G[KN['Hals2']] - a.G[KN['Hals']]) / np.linalg.norm(a.G[KN['Hals2']] - a.G[KN['Hals']]); return (KN['Hals'], KN['Rumpf'], float(stufe(.35, -.45, u))) if u < .45 else (KN['Hals2'], KN['Hals'], float(stufe(1.35, .55, u)))
    print('Zotteln', len(orte)); aus.append(zottel('hirsch.maehne', a, orte, .062, 3, .0085, .0030, an, (.55, (0, .10, -.55)), (0, .28, -1))); return aus

# ---- Hirschkuh --------------------------------------------------------------------------------------------------------------------------------
HINDINGELENKE = dict(Rumpf=(0, -.7, 3.1), Kruppe=(0, .7, 3.3), Hals=(0, -1.75, 3.5), Hals2=(0, -2.3, 4.15), Kopf=(0, -2.72, 4.88), OhrL=(.30, -2.82, 5.06), Schweif=(0, 1.62, 4.0), Schweif2=(0, 1.95, 3.86), Schweif3=(0, 2.05, 3.62), Maehne=(0, -1.7, 4.15), Maehne2=(0, -2.3, 4.7),
    OberV=(.42, -1.15, 3.1), UnterV=(.40, -.95, 2.45), RoehreV=(.36, -1.15, 1.55), HufV=(.35, -1.16, .45), OberH=(.42, 1.15, 3.3), UnterH=(.50, .95, 2.5), RoehreH=(.51, 1.68, 1.62), HufH=(.51, 1.42, .45))
HINDINGRENZEN = dict(kopf=(-2.80, 4.80, -.921, .39), hals2=(-2.3, 4.15, -.57, .822), hals=(-1.75, 3.5, -.9445, .3285), ohr=lambda x, y, z: (x > .27) & (y > -2.99) & (y < -2.64) & ((z - 5.02) + .9 * (x - .30) > 0), schweif=([(1.62, 4.2), (1.72, 3.95), (1.885, 3.75), (1.885, 3.1), (2.3, 3.1), (2.3, 4.05)], .20), mitte=.2,
    schulter=([(-1.0, 4.0), (-1.6, 3.3), (-1.5, 2.6), (-1.3, 2.4), (-.7, 2.4), (-.55, 3.1)], .36), keule=([(.6, 3.1), (1.0, 4.1), (1.6, 3.95), (1.9, 3.2), (1.75, 2.2), (1.2, 2.1), (.65, 2.6)], .26), vorn=(lambda x, y, z: (z < 2.45) & (x > .18) & (y < -.6) & (y > -1.6), 1.53, .47), hinten=(lambda x, y, z: (z < 2.30 + .25 * (y - 1)) & (y > .75) & (x > .2), 1.62, .47), weiten=(1.0, .80, .36, .10, .14, .55, .32, .18, .12))
@teil
def hindin():
    a = Tier(HINDIN, HINDINGELENKE, (0, -.2, 4.0), HINDINGRENZEN); x, y, z = a.x, a.y, a.z; a.glieder((.92, .88), (.94, .88)); a.stellen(Hals=-4, Hals2=-3, Kopf=2, Schweif=24, Schweif2=6, UnterV=-6, RoehreV=5, HufV=1, RoehreH=-9, HufH=9); a.aufstellen(.565, -.8, -.10)
    karte, hell = bemalen(bilder(HINDIN, ['doe-body', 'doe-head'], 500, 500), a.p, a.t, a.uv, .045); kw = a.w('Kopf', 'OhrL', 'OhrR'); oben = (z > 3.4) & ~a.kopf & (abs(y) < 1.5); nat = natur(hell, oben, .35, .72, 1.3); nat = np.where(a.kopf, natur(hell, a.kopf & (z < 5.0), .8, .4, 1.6), nat); n = T.eckrichtung(a.p, a.t)
    dunkel = np.maximum.reduce([.35 * stufe(2.0, .8, z), .45 * stufe(-3.55, -3.85, y) * stufe(4.62, 4.75, z), .80 * stufe(.125, .085, a.augab), .30 * stufe(4.05, 4.16, z) * stufe(.22, .08, x) * stufe(-1.6, -1.2, y)]); spiegel = stufe(1.50, 1.74, y + (z - 3.6) * .22) * stufe(2.5, 2.9, z) * stufe(.52, .30, x); bauch = stufe(2.75, 2.42, z) * stufe(.44, .18, x) * stufe(-1.5, -1.0, y); innen = stufe(.15, -.55, n[:, 0] * np.sign(a.p[:, 0])) * stufe(1.3, 1.9, z) * stufe(3.0, 2.6, z) * (y > .3); ohr = a.w('OhrL', 'OhrR') * stufe(.0, -.35, n[:, 1])
    f = farben(dunkel, np.maximum.reduce([.92 * spiegel, .60 * bauch, .45 * innen, .55 * stufe(4.52, 4.40, z) * stufe(-3.1, -3.4, y), .50 * ohr, .20 * berg(a.augab, .16, .05), .30 * stufe(-1.7, -2.1, y) * stufe(.22, .08, x) * stufe(0, -.6, n[:, 2])]), nat, himmel(a.p, a.t)); f[a.w('Schweif', 'Schweif2', 'Schweif3') > .5, 1] = 60; f[z < .20, 0] = HUF; f[a.kopf & (y < -3.88) & (z > 4.52) & (x < .13), 0] = HAUT; return a.fertig('hindin', f, karte, (.21, .032), (.70, -.62, .22))

# ---- Andere Tiere aus der Hirschkuh -----------------------------------------------------------------------------------------------------------
def umriss(p, maske, y, breite=.10):
    """Halbe Breite, Oberkante und Unterkante des Rumpfes samt Hals und Kopf an den Stellen y; Kanten auf der Mittellinie gemessen, maske gilt für die Breite."""
    aus = []
    for m in y: n = abs(p[:, 1] - m) < breite; q = p[maske & n]; k = p[(abs(p[:, 0]) < .13) & n & (p[:, 2] > 2.0)]; aus.append((abs(q[:, 0]).max(), k[:, 2].max(), k[:, 2].min()) if len(q) and len(k) else (np.nan,) * 3)
    a = np.array(aus); gut = ~np.isnan(a[:, 0]); return np.stack([nd.gaussian_filter1d(np.interp(y, y[gut], a[gut, k]), 1.2) for k in range(3)], 1)
def umformen(a, tafel, beine, dicke, klaue=(1, 1, 1)):
    """
    Bringt die Hirschkuh in eine andere Gestalt. Vorher stehen Hals und Kopf waagerecht. tafel: Stationen (y alt, y neu, halbe Breite, Oberkante, Unterkante); beine: je Lauf (V, H) die neuen Orte (x, y, z) von Ellbogen/Knie, Karpus/Sprunggelenk und Fessel;
    dicke: je Lauf Faktoren für Unterarm, Röhre und Klaue gegenüber der Vorlage nach dem Verkleinern; klaue: zusätzliche Faktoren der Klaue je Achse.
    """
    p, W, G = a.p, a.W, a.G; tafel = np.asarray(tafel, float); frei = [KN[n + b] for b in BEINE for n in ('Unter', 'Roehre', 'Huf')]; wf = W[:, frei].sum(1); ohr = a.w('OhrL', 'OhrR'); schweif = a.w('Schweif', 'Schweif2', 'Schweif3'); maske = (wf < .10) & (ohr < .05) & (schweif < .05); y = np.linspace(p[maske, 1].min() + .03, p[maske, 1].max() - .03, 90); alt = umriss(np.where((schweif > .3)[:, None], 99, p), maske, y); al = tafel[:, 0]; o = np.argsort(al); neu = lambda q, k: np.interp(q, al[o], tafel[o, k])
    def rumpf(q):
        """Rumpf, Hals und Kopf: Querschnitt für Querschnitt auf den neuen Umriss."""
        m = q[:, 1]; b, zo, zu = [np.interp(m, y, alt[:, k]) for k in range(3)]; B, ZO, ZU = [neu(m, k) for k in (2, 3, 4)]; f = np.clip((q[:, 2] - zu) / np.maximum(zo - zu, 1e-6), -.03, 1.10); return np.stack([q[:, 0] * B / b, neu(m, 1) + 0 * m, ZU + f * (ZO - ZU)], 1)
    # Nahe Ellbogen und Knie geht die Schulter (der Schenkel) schon mit dem Lauf
    U = {b: W[:, KN['Unter' + b]] + W[:, KN['Ober' + b]] * stufe(*((.75, .10) if b[0] == 'V' else (.60, .0)), p[:, 2] - G[KN['Unter' + b]][2]) for b in BEINE}; rest = 1 - sum(U.values()) - W[:, [KN[n + b] for b in BEINE for n in ('Roehre', 'Huf')] + [KN['OhrL'], KN['OhrR'], KN['Schweif'], KN['Schweif2'], KN['Schweif3']]].sum(1)
    q = rumpf(p) * rest[:, None]; N_ = rumpf(G)
    for b in BEINE:
        s = 1 if b[1] == 'L' else -1; orte = [np.array(e) * [s, 1, 1] for e in beine[b[0]]]; fuss = orte[2] * [1, 1, 0]; alt_ = [G[KN[n + b]] for n in ('Unter', 'Roehre', 'Huf')]; alt_.append(np.array([alt_[2][0], alt_[2][1], 0.0])); masse = np.linalg.norm(orte[0] - orte[2]) / np.linalg.norm(alt_[0] - alt_[2]); orte.append(fuss)
        for i, n in enumerate(('Unter', 'Roehre', 'Huf')):
            a0, a1, b0, b1 = alt_[i], alt_[i + 1], orte[i], orte[i + 1]; d, e = a1 - a0, b1 - b0; t = (p - a0) @ d / (d @ d); r = p - a0 - t[:, None] * d; k = dicke[b[0]][i] * masse; g = np.linalg.norm(e) / np.linalg.norm(d)
            if n == 'Huf': r = r * klaue
            q += (U[b] if n == 'Unter' else W[:, KN[n + b]])[:, None] * (b0 + t[:, None] * e + r * k); N_[KN[n + b]] = b0
    # Ohren und Schweif wandern mit ihrem Ansatz und behalten vorerst ihre Form
    for n, basis in (('OhrL', 'OhrL'), ('OhrR', 'OhrR'), ('Schweif', 'Schweif'), ('Schweif2', 'Schweif'), ('Schweif3', 'Schweif')): i = KN[n]; q += W[:, i:i + 1] * (N_[KN[basis]] + (p - G[KN[basis]]) * a.klein); N_[i] = N_[KN[basis]] + (G[i] - G[KN[basis]]) * a.klein
    a.p, a.G = q, N_
def entspannen(a, wo, radius):
    """Glättet die Haut, wo der Anteil wo es zulässt, über die angegebene Weite."""
    k = len(a.p) - 3; q = T.verteilen(a.p[:k], a.t, a.p[:k], np.maximum(radius * wo[:k], 1e-4)); a.p[:k] += (q - a.p[:k]) * np.clip(wo[:k, None], 0, 1)
def lidspalt(a, mass, innen=.10, aussen=.24):
    """Zieht die Lider zum Auge zusammen (Faktoren für x, y, z)."""
    for s in (1, -1):
        c = a.p[-3 if s > 0 else -2]; d = np.linalg.norm(a.p - c, axis=1); g = stufe(aussen, innen, d)[:, None] * (a.p[:, :1] * s > 0); a.p += (a.p - c) * (np.asarray(mass, float) - 1) * g
def anhaengsel(a, knochen, mass, dreh=None, anker=None):
    """Formt Ohr oder Schweif um: mass = Faktoren je Achse, dreh = Drehmatrix für die linke Seite (rechts gespiegelt)."""
    for n in knochen:
        i = KN[n]; s = -1 if n[-1] == 'R' and n[:3] == 'Ohr' else 1; S = np.diag([s, 1, 1]); M = np.diag(mass).astype(float); M = (S @ (dreh if dreh is not None else np.eye(3)) @ S) @ M; c = a.G[KN[anker or n]]; w = a.W[:, i:i + 1]; a.p = a.p * (1 - w) + w * (c + (a.p - c) @ M.T); a.G[i] = c + M @ (a.G[i] - c)
def dreh(achse, grad): w = np.radians(grad); k = np.asarray(achse, float) / np.linalg.norm(achse); K = np.array([[0, -k[2], k[1]], [k[2], 0, -k[0]], [-k[1], k[0], 0]]); return np.eye(3) + np.sin(w) * K + (1 - np.cos(w)) * K @ K

def rausch(q, saat=0):
    """Weiches Rauschen im Raum von −1 bis 1."""
    i = np.floor(q).astype(np.int64); f = q - i; f = f * f * (3 - 2 * f); aus = 0
    for e in range(8):
        k = np.array([e & 1, e >> 1 & 1, e >> 2]); h = (i + k) @ np.array([73856093, 19349663, 83492791]) + saat * 2654435761; h = (h ^ (h >> 13)) * 1274126177 & 0x7fffffff; h = (h ^ (h >> 16)) & 0xffff; aus = aus + h / 32767.5 * np.prod(np.where(k, f, 1 - f), -1)
    return aus - 1
def zellen(q, saat=0):
    """Abstand zum nächsten und zweitnächsten Zellkern samt dessen Richtung und Zufallswert."""
    i = np.floor(q).astype(np.int64); d1 = np.full(q.shape[:-1], 9.0); d2 = d1.copy(); nr = np.zeros(q.shape[:-1]); ab = np.zeros_like(q)
    for e in np.ndindex(3, 3, 3):
        c = i + np.array(e) - 1; h = c @ np.array([73856093, 19349663, 83492791]) + saat * 2654435761; h = (h ^ (h >> 13)) * 1274126177 & 0x7fffffff; z = np.stack([(h >> s & 1023) / 1023 for s in (0, 10, 20)], -1); r = c + .15 + .7 * z - q; d = np.linalg.norm(r, axis=-1); naeher = d < d1; d2 = np.where(naeher, d1, np.minimum(d2, d)); nr = np.where(naeher, z[..., 0], nr); ab = np.where(naeher[..., None], -r, ab); d1 = np.where(naeher, d, d1)
    return d1, d2, nr, ab

# ---- Wildschwein ------------------------------------------------------------------------------------------------------------------------------
STRECKUNG = dict(Hals=-46, Hals2=-14, Kopf=74)
#        y alt   y neu  halbe Breite  oben  unten   (Risthöhe = 1)
EBERTAFEL = [(1.85, .56, .070, .745, .58), (1.50, .50, .125, .835, .50), (1.15, .40, .155, .885, .455), (.60, .22, .162, .915, .41), (0, .02, .175, .945, .375), (-.60, -.17, .188, .980, .36), (-1.10, -.33, .192, 1.0, .36), (-1.60, -.48, .183, .985, .365), (-2.40, -.60, .170, .945, .37), (-3.10, -.70, .156, .885, .365), (-3.50, -.79, .140, .815, .36), (-3.85, -.90, .108, .700, .35), (-4.20, -1.03, .072, .570, .335), (-4.50, -1.160, .046, .468, .325), (-4.62, -1.212, .054, .458, .316), (-4.82, -1.224, .052, .446, .322)]
EBERBEINE = dict(V=[(.125, -.28, .46), (.115, -.30, .260), (.115, -.295, .085)], H=[(.135, .34, .49), (.13, .50, .285), (.13, .455, .085)])
def kegel(weg, dick, seiten=7):
    """Gebogener, spitz zulaufender Zahn oder Dorn: Ecken und Dreiecke."""
    weg = np.asarray(weg, float); d = norm(np.gradient(weg, axis=0)); q = norm(np.cross(d, [.3, 1, .2])); o = np.cross(d, q); w = np.arange(seiten) * 2 * np.pi / seiten; P = np.concatenate([weg[i] + dick[i] * (np.cos(w)[:, None] * q[i] + np.sin(w)[:, None] * o[i]) for i in range(len(weg))] + [weg[-1:] + d[-1] * dick[-1]]); t = []
    for i in range(len(weg) - 1):
        for j in range(seiten): a, b = i * seiten + j, i * seiten + (j + 1) % seiten; t += [(a, b, b + seiten), (a, b + seiten, a + seiten)]
    e = len(P) - 1; return P, np.array(t + [(e - seiten + j, e - seiten + (j + 1) % seiten, e) for j in range(seiten)])
@teil
def eber():
    a = Tier(HINDIN, HINDINGELENKE, (0, -.2, 4.0), HINDINGRENZEN); x, y, z = a.x, a.y, a.z; a.stellen(**STRECKUNG); lidspalt(a, (.7, .75, .42)); a.klein = .235; umformen(a, EBERTAFEL, EBERBEINE, dict(V=(1.2, 1.75, 1.45), H=(1.15, 1.6, 1.45)), (1, .74, 1)); kw = a.w('Kopf', 'OhrL', 'OhrR'); laeufe = a.W[:, [KN[n + b] for b in BEINE for n in ('Roehre', 'Huf')]].sum(1)
    anhaengsel(a, ('OhrL', 'OhrR'), (1.25, 1.30, .74), dreh((1, 0, 0), 24)); anhaengsel(a, ('Schweif', 'Schweif2', 'Schweif3'), (.42, .60, 1.35), None, 'Schweif'); entspannen(a, stufe(.5, .1, kw) * stufe(.3, .0, laeufe) * stufe(.3, .05, a.w('Schweif', 'Schweif2', 'Schweif3')), .055)
    # Rüsselscheibe und zurückgesetzter Unterkiefer
    q = a.p; kiefer = a.kopf * stufe(-1.02, -1.17, q[:, 1]) * stufe(.372, .346, q[:, 2]); q[:, 1] += .058 * kiefer; q[:, 2] += .010 * kiefer
    a.stellen(Kopf=-5, Schweif=14); a.ar = .0165; a.aufstellen(.44, -1.1, 0)
    karte, hell = bemalen(bilder(HINDIN, ['doe-body', 'doe-head'], 500, 500), a.p, a.t, a.uv, .03, satt=.15, tiefe=.8); n = T.eckrichtung(a.p, a.t); m = 1 / .44; X, Y, Z = abs(a.p[:, 0]) * m, a.p[:, 1] * m, a.p[:, 2] * m
    # Grobes Deckhaar: lange Striche von vorn nach hinten unten, dazu helle Spitzen
    h, w = karte[0].shape[:2]; nr, g, da = T.abdruck(a.uv, w, h); ort = T.auftragen(a.p * m, a.t, nr, g); lauf = np.where(ort[..., 2:3] < .33, [[[0, .10, -1.0]]], [[[0, .88, -.47]]]); kopf_ = T.auftragen(kw[:, None], a.t, nr, g); lauf = norm(lauf * (1 - kopf_) + kopf_ * np.array([0, .97, .25])); quer = norm(np.cross(lauf, [1., 0, 0])); wirr = np.stack([rausch(ort * 9, k) for k in (1, 2, 3)], -1) * .035; o = ort + wirr; s_, u_ = (o * lauf).sum(-1), (o * quer).sum(-1); strich = sum(k * rausch(np.stack([s_ * f * .10, u_ * f, o[..., 0] * f], -1), i) for i, (f, k) in enumerate(((60, .34), (110, .40), (190, .26)))); fleck = rausch(o * 6, 9); strich = np.where(da, strich, 0); fein = np.clip(1 + .62 * strich + .10 * fleck, .35, 2.1); ton = np.clip(karte[0] ** .45 * fein[..., None] * np.stack([1 + .05 * strich, 1 + 0 * strich, 1 - .10 * strich], -1), .3, 2.4); loch = np.minimum(*[np.linalg.norm((ort - np.array([k * .0175, -1.224, .392])) / [1, 2.5, 1.35], axis=-1) for k in (-1, 1)]); ton *= (1 - .85 * stufe(.0125, .0075, loch))[..., None]; feld = nd.gaussian_filter(strich, .6); neig = karte[1] * .45 + np.stack([-np.gradient(feld, axis=1), np.gradient(feld, axis=0)], -1) * .75; karte = (ton, np.clip(neig, -.8, .8), np.clip(.50 + .22 * strich, .2, .8))
    nat = np.where(a.kopf, natur(hell, a.kopf & (z < 5.0), .5, .5, 1.4), 1.0) * (1 + .20 * rausch(a.p * m * 5, 4)); f = farben(np.maximum.reduce([.95 * stufe(.36, .22, Z), .80 * stufe(-.98, -1.12, Y) * a.kopf, .85 * a.w('OhrL', 'OhrR'), .55 * stufe(.30, .75, n[:, 2]) * stufe(.10, .03, X), .9 * stufe(.034, .022, np.linalg.norm(a.p - np.where(a.p[:, :1] > 0, a.p[-3], a.p[-2]), axis=1) * m)]), .30 * berg(Y, -1.0, .07) * stufe(.52, .40, Z) * a.kopf + .10 * stufe(.50, .38, Z) * stufe(.1, -.5, n[:, 2]), nat, himmel(a.p, a.t)); f[z < .20, 0] = HUF; f[a.kopf & (Y < -1.195) & (z > 4.3), 0] = HAUT; aus = a.fertig('eber', f, karte, (.20, .032), (.78, -.55, .16), 1.0)
    # Gewehre (Unterkiefer) und Haderer (Oberkiefer)
    P, F, Q = [], [], 0
    for s in (1, -1):
        for weg, dick in (([(.040, -1.085, .355), (.062, -1.095, .368), (.073, -1.085, .398), (.071, -1.062, .432)], (.0125, .0115, .0085, .0030)), ([(.044, -1.050, .378), (.060, -1.050, .384), (.066, -1.044, .400)], (.0105, .0085, .0035))): v, t = kegel(np.array(weg) * [s, 1, 1], dick); F.append((t if s > 0 else t) + Q); P.append(v); Q += len(v)
    v = np.concatenate(P); t = np.concatenate(F); g = v[t]; aussen = np.concatenate([np.repeat(p_.mean(0)[None], len(f_), 0) for p_, f_ in zip(P, F)]); innen = np.einsum('ij,ij->i', np.cross(g[:, 1] - g[:, 0], g[:, 2] - g[:, 0]), g.mean(1) - aussen) < 0; t[innen] = t[innen][:, [0, 2, 1]]; q, W = a.anbau(v); aus.append(relief.Frei('eber.hauer', q, t, KN['Kopf'], weite=.01, stark=.4).fertig()); aus[-1].schaufarbe = {0: 'e6dcc0'}
    # Federn: Borstenkamm von der Stirn bis zur Kruppe, dazu Zotteln an Backen, Brust und Bauch
    from mathutils.bvhtree import BVHTree
    baum = BVHTree.FromPolygons(a.p.tolist(), a.t.tolist()); rnd = np.random.default_rng(8); kamm = []
    for i in range(96):
        s = (i + rnd.uniform(0, 1)) / 96; yy = (-.80 + 1.05 * s) / m; h = baum.ray_cast((rnd.normal(0, .010) / m * 1.6, yy, 1.0), (0, 0, -1)); 
        if h[0] is not None: kamm.append((np.array(h[0]), np.array(h[1])))
    def ruecken(ort): u = ort[1]; g_ = a.G; return (KN['Rumpf'], KN['Kruppe'], float(stufe(-.02, .10, u))) if u > g_[KN['Hals']][1] + .02 else (KN['Hals'], KN['Rumpf'], float(stufe(-.10, .03, u - g_[KN['Hals']][1]))) if u > g_[KN['Hals2']][1] - .01 else (KN['Kopf'], KN['Hals2'], .5)
    hoch = zottel('eber.kamm', a, kamm, .040, 2, .0036, .0022, ruecken, (1.0, (0, .62, .25)), (0, 1, .12), 4, .001, .30); aus.append(hoch); k = np.where((Z < .50) & (n[:, 2] < -.25) & (Y > -.98) & (Y < .42) & (a.W[:, [KN[n_ + b] for b in BEINE for n_ in ('Roehre', 'Huf')]].sum(1) < .05) & (a.w(*['Unter' + b for b in BEINE]) < .4))[0]; k = k[rnd.permutation(len(k))]; orte = []; [orte.append((a.p[i], n[i])) for i in k if all(np.linalg.norm(a.p[i] - o_[0]) > .017 for o_ in orte)]
    def nah(ort): i = np.linalg.norm(a.p[:-3] - ort, axis=1).argmin(); g_ = np.argsort(-a.W[i])[:2]; return int(g_[0]), int(g_[1]), float(a.W[i, g_[1]] / a.W[i, g_].sum())
    print('Borsten', len(kamm), len(orte)); aus.append(zottel('eber.zotteln', a, orte, .034, 2, .0030, .0018, nah, (.45, (0, .55, -.45)), (0, .75, -.75), 5)); return aus

# ---- Schaf ------------------------------------------------------------------------------------------------------------------------------------
SCHAFTAFEL = [(1.85, .55, .10, .80, .55), (1.50, .48, .15, .87, .50), (1.15, .38, .165, .90, .46), (.60, .20, .17, .90, .43), (0, .0, .175, .90, .41), (-.60, -.20, .165, .91, .42), (-1.10, -.34, .15, .92, .46), (-1.60, -.46, .12, .92, .55), (-2.40, -.58, .088, .90, .64), (-3.10, -.69, .078, .89, .665), (-3.50, -.755, .083, .905, .655), (-3.85, -.845, .088, .905, .665), (-4.20, -.955, .062, .865, .680), (-4.52, -1.060, .050, .805, .695), (-4.66, -1.100, .043, .780, .700), (-4.82, -1.120, .028, .750, .705)]
SCHAFBEINE = dict(V=[(.105, -.29, .53), (.098, -.305, .30), (.098, -.300, .095)], H=[(.125, .29, .55), (.118, .47, .33), (.118, .42, .095)])
#       y  halbe Breite  oben  unten  (gestreckte Haltung, Risthöhe des nackten Tieres = .91)
VLIESTAFEL = [(.672, .004, .700, .690), (.669, .06, .765, .62), (.660, .12, .835, .56), (.63, .185, .895, .485), (.55, .245, .955, .430), (.42, .284, .998, .402), (.22, .300, 1.012, .390), (.02, .303, 1.006, .383), (-.18, .294, 1.008, .388), (-.33, .270, 1.022, .410), (-.44, .228, 1.026, .455), (-.53, .188, 1.012, .510), (-.61, .156, .996, .560), (-.68, .128, .972, .600), (-.725, .108, .945, .632), (-.750, .090, .918, .660), (-.766, .060, .885, .690), (-.775, .030, .850, .720)]
def bausch(o, saat):
    """Wulstige Wolken mit geschwungenen Furchen (1 = Kuppe, 0 = Furche)."""
    return 1 - np.exp(-(rausch(o, saat) / .16) ** 2 / 2) * .85 - .15 * abs(rausch(o * 1.7, saat + 1))
def locken(ort):
    """Vlies: bauschige Zotten, darin feinere Büschel und gedrehte Locken; liefert Höhe und Helligkeit (Furchen liegen tief)."""
    w = np.stack([rausch(ort * 13, k) for k in (11, 12, 13)], -1) * .022 + np.stack([rausch(ort * 41, k) for k in (14, 15, 16)], -1) * .007; o = (ort + w) * [1, 1, .78]; a, b = bausch(o * 12, 3), bausch(o * 26, 5); d1, d2, nr, r = zellen(o * 52, 7); locke = np.clip((d2 - d1) * 1.8, 0, 1) ** .7; dreh_ = np.sin(np.arctan2(r[..., 2] + r[..., 1] * .5, r[..., 0] + r[..., 1] * .7) + d1 * 15 + nr * 6.28) * locke
    return .0100 * a + .0052 * b + .0026 * locke + .0010 * dreh_, .74 + .15 * a + .10 * b + .07 * locke + .05 * dreh_ + .08 * rausch(ort * 5, 21)
@teil
def schaf():
    a = Tier(HINDIN, HINDINGELENKE, (0, -.2, 4.0), HINDINGRENZEN); x, y, z = a.x, a.y, a.z; a.stellen(**STRECKUNG); lidspalt(a, (.85, .95, .62)); a.klein = .235; umformen(a, SCHAFTAFEL, SCHAFBEINE, dict(V=(.80, 1.18, 1.15), H=(.78, 1.12, 1.15)), (1, .80, 1)); kw = a.w('Kopf', 'OhrL', 'OhrR'); laeufe = a.W[:, [KN[n + b] for b in BEINE for n in ('Roehre', 'Huf')]].sum(1)
    anhaengsel(a, ('OhrL', 'OhrR'), (1.05, 1.10, .86), dreh((0, 1, 0), 84) @ dreh((1, 0, 0), 12)); anhaengsel(a, ('Schweif', 'Schweif2', 'Schweif3'), (.9, .75, 1.5), None, 'Schweif'); entspannen(a, stufe(.5, .1, kw) * stufe(.3, .0, laeufe) * stufe(.3, .05, a.w('Schweif', 'Schweif2', 'Schweif3')), .05)
    q = a.p; q[:, 2] += a.kopf * .022 * berg(q[:, 1], -.955, .075) * stufe(.79, .86, q[:, 2])   # Ramsnase
    # Vlies in gestreckter Haltung auf eigenen Querschnitten, danach mit dem Tier in Stellung gebracht
    haltung = dict(Hals=30, Hals2=20, Kopf=-74); W, k = a.W, len(a.p) - 3; from_ = cKDTree(a.p[:k]); T_ = np.array(VLIESTAFEL); R, C = 230, 240; l = np.r_[0, np.cumsum(np.hypot(np.diff(T_[:, 0]), np.diff(T_[:, 1:].mean(1))))]; u = np.interp(np.linspace(0, l[-1], R), l, np.arange(len(l))); st = np.stack([nd.gaussian_filter1d(np.interp(u, np.arange(len(l)), T_[:, i]), 5, mode='nearest') for i in range(4)], 1); phi = np.linspace(0, 2 * np.pi, C, endpoint=False); co, si = np.cos(phi), np.sin(phi); e = .86
    form = np.stack([st[:, 1:2] * np.sign(co) * abs(co) ** e, np.broadcast_to(st[:, :1], (R, C)), (st[:, 2:3] + st[:, 3:4]) / 2 + (st[:, 2:3] - st[:, 3:4]) / 2 * np.sign(si) * abs(si) ** e], -1); yv = st[:, :1]
    form[..., 0] *= 1 + .05 * berg(yv, .34, .13) * berg(si, -.2, .5) + .04 * berg(yv, -.30, .10) * berg(si, -.2, .5) - .04 * berg(yv, .05, .12) * berg(si, .2, .5); form[..., 2] -= .012 * berg(yv, .06, .2) * stufe(.1, .95, si); form[..., 1] -= .060 * stufe(-.60, -.75, yv) * stufe(-.1, .9, si)
    def wolle(name, form, reihen, spalten, bild, gew, rund=True, ende=None):
        n = relief.richtungen(form, rund, 1); m = form.mean(1, keepdims=True); n *= np.sign((n * (form - m)).sum(-1).mean()); h, hell = locken(form); hell = hell[..., None] * (1 - np.array([.12, .17, .26]) * stufe(.56, .36, form[..., 2:3])); h = h * (1 if ende is None else ende); p = form + n * h[..., None]; q = (T.stellen(p.reshape(-1, 3), gew.reshape(-1, T.ZAHL), a.G0, haltung)[0].reshape(p.shape) - a.null) * a.s
        s = relief.Stueck(name, q, gew, reihen=reihen, spalten=spalten, bild=bild, rund=rund, farbe=hell, glanz=np.full(hell.shape[:2], .35), glatt=.20, schatten=.8, fein=.0014, weite=.05, web=1.0); return s.fertig()
    def gewicht(form, radius=.05, nur=None):
        q = form.reshape(-1, 3); d, i = from_.query(q, 24); w = np.exp(-(d - d[:, :1]) / radius); g = np.einsum('ij,ijk->ik', w, W[i]); g /= g.sum(1, keepdims=True)
        for b in BEINE:   # Der Lauf nimmt das Rumpfvlies nur an der Schulter mit
            f = g[:, [KN[n + b] for n in ('Unter', 'Roehre', 'Huf')]].sum(1); g[:, KN['Ober' + b]] += f; g[:, [KN[n + b] for n in ('Unter', 'Roehre', 'Huf')]] = 0
        for n in ('Schweif', 'Schweif2', 'Schweif3', 'OhrL', 'OhrR'): g[:, KN['Kruppe' if n[0] == 'S' else 'Kopf']] += g[:, KN[n]]; g[:, KN[n]] = 0
        g = g.reshape(form.shape[:2] + (-1,)); weich = nd.gaussian_filter(g, (13, 5, 0), mode=('nearest', 'wrap', 'nearest')); kopf_ = stufe(-.66, -.73, form[..., 1:2]); return weich * (1 - kopf_) + g * kopf_
    bedeckt = (1 - kw - laeufe - sum(a.w('Unter' + b) for b in BEINE) + sum(a.w('Unter' + b) * (q[:, 2] > (.43 if b[0] == 'V' else .46)) for b in BEINE) > .985) & (q[:, 1] > -.60)   # Haut unter dem Vlies entfällt
    a.stellen(**haltung); a.ar = .0195; a.aufstellen(.345, -1.1, 0); teile = [wolle('schaf.vlies', form, 23, 24, (488, 400), gewicht(form))]
    # Schwanz: hängt am Skelett des Schweifs
    r = np.linspace(0, 1, 70)[:, None]; weg = np.stack([0 * r[:, 0], .612 + .062 * np.sin(np.clip(r[:, 0] * 2.2, 0, np.pi / 2)) - .02 * r[:, 0] ** 2, .845 - .30 * r[:, 0]], 1); dick_ = np.interp(r[:, 0], [0, .2, .8, .95, 1], [.040, .042, .036, .024, .006]); w_ = np.linspace(0, 2 * np.pi, 80, endpoint=False); fo = weg[:, None] + np.stack([np.cos(w_) * 1.0, np.sin(w_) * .75, 0 * w_], -1)[None] * dick_[:, None, None]; v_ = np.repeat(r[:, 0], 80); g = np.zeros((len(v_), T.ZAHL)); a1, a2 = stufe(.22, .42, v_), stufe(.55, .75, v_); g[:, KN['Schweif']] = 1 - a1; g[:, KN['Schweif2']] = a1 - a2 * a1; g[:, KN['Schweif3']] = a1 * a2; oben_ = stufe(.12, .0, v_); g *= (1 - oben_)[:, None]; g[:, KN['Kruppe']] += oben_
    for i, n_ in enumerate(('Schweif', 'Schweif2', 'Schweif3')): a.G0[KN[n_]] = weg[(3, 22, 44)[i]]; a.G[KN[n_]] = (T.stellen(weg[(3, 22, 44)[i]][None], np.eye(T.ZAHL)[KN['Kruppe']][None], a.G0, haltung)[0][0] - a.null) * a.s
    teile.append(wolle('schaf.schwanz', fo, 6, 7, (120, 130), g.reshape(70, 80, -1)))
    # Hosen an Schulter und Keule
    for b, oben, unten, dick, neigung in (('V', .60, .315, ((.105, .130), (.050, .058)), 0), ('H', .66, .365, ((.125, .172), (.056, .066)), 1)):
        G_ = a.G0; o, e_ = G_[KN['Ober' + b + 'L']], G_[KN['Unter' + b + 'L']]; f_ = G_[KN['Roehre' + b + 'L']]; r = np.linspace(0, 1, 90)[:, None]; weg = np.where(r < .55, o + [0, 0, .0] + (e_ - o) * r / .55, e_ + (f_ - e_) * (r - .55) / .45 * .86); weg = nd.gaussian_filter1d(weg, 7, axis=0, mode='nearest'); d = norm(np.gradient(weg, axis=0)); qx = norm(np.array([1., 0, 0]) - d * d[:, :1]); qy = np.cross(d, qx); w_ = np.linspace(0, 2 * np.pi, 120, endpoint=False); bx, by = [np.interp(r[:, 0], [0, .5, .88, .96, 1], [dick[0][i], (dick[0][i] * .62 + dick[1][i] * .5), dick[1][i], dick[1][i] * .78, dick[1][i] * .40]) for i in (0, 1)]
        fo = weg[:, None] + qx[:, None] * (np.cos(w_)[None] * bx[:, None])[..., None] + qy[:, None] * (np.sin(w_)[None] * by[:, None])[..., None]; d_, i_ = from_.query(fo.reshape(-1, 3), 16); g = np.einsum('ij,ijk->ik', np.exp(-(d_ - d_[:, :1]) / .03), W[i_]); hier = [KN[n + b + 'L'] for n in ('Ober', 'Unter', 'Roehre')]; g2 = np.zeros_like(g); v_ = np.repeat(r[:, 0], 120); g2[:, hier[0]] = stufe(.62, .42, v_); g2[:, hier[1]] = 1 - g2[:, hier[0]]; teile.append(wolle('schaf.hose.' + b.lower(), fo, 6, 9, (200, 150), g2.reshape(90, 120, -1)))
    karte, hell = bemalen(bilder(HINDIN, ['doe-body', 'doe-head'], 500, 500), a.p, a.t, a.uv, .03, satt=.15, tiefe=.6); n = T.eckrichtung(a.p, a.t); nat = np.where(a.kopf, natur(hell, a.kopf & (z < 5.0), .25, .75, 1.2), 1.0); f = farben(np.maximum.reduce([.25 * stufe(1.6, .8, z), .8 * stufe(.030, .020, np.linalg.norm(a.p - np.where(a.p[:, :1] > 0, a.p[-3], a.p[-2]), axis=1) / a.s)]), .25 * a.w('OhrL', 'OhrR') * stufe(0, -.35, n[:, 1]), nat, himmel(a.p, a.t)); f[z < .20, 0] = HUF; f[a.kopf & (y < -3.90) & (z > 4.52) & (x < .10), 0] = HAUT; aus = a.fertig('schaf', f, karte, (.17, .032), (.76, -.60, .20), 1.0, 'hindin', bedeckt); aus[0].varianten = {}
    # Hörner eines Widders: eine Windung, quer gerippt
    P, F, Q, Z = [], [], 0, []
    for s in (1, -1):
        w = np.linspace(0, 1, 34); wi = np.radians(186 - 390 * w); r = .070 * (1 - .28 * w); weg = np.stack([.042 + .150 * w ** .9, -.768 + r * np.cos(wi), .872 + r * np.sin(wi)], 1); dick = .0260 * (1 - .82 * w ** 1.2) * (1 + .09 * np.cos(np.arange(34) * np.pi)); v, t = kegel(weg * [s, 1, 1], dick, 8); P.append(v); F.append(t + Q); Q += len(v)
    v, t = np.concatenate(P), np.concatenate(F); g = v[t]; mitte = np.concatenate([np.repeat(np.linspace(0, 1, 34), 8), [1]]); achse = np.concatenate([np.r_[np.repeat(np.array([p_[i * 8:i * 8 + 8].mean(0) for i in range(34)]), 8, 0), p_[-1:] * 0 + p_[-9:-1].mean(0)] for p_ in P]); falsch = np.einsum('ij,ij->i', np.cross(g[:, 1] - g[:, 0], g[:, 2] - g[:, 0]), g.mean(1) - achse[t].mean(1)) < 0; t[falsch] = t[falsch][:, [0, 2, 1]]; q, _ = a.anbau(v); aus.append(relief.Frei('schaf.horn', q, t, KN['Kopf'], weite=.012, stark=.7).fertig()); aus[-1].schaufarbe = {0: 'b09a72'}
    return aus + teile
