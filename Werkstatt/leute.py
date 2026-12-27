"""
Kleiderkammer: Körper, Gesichter, Haare, Kleidung und Rüstung der Menschen. Ergebnis: formen/leute.netz und die Stofflagen „leute…“.
Aufruf: python leute.py          alles zusammensetzen (fehlende Teile vorher nähen)
        python leute.py NAME …   nur diese Teile neu nähen
"""
import os, sys, glob, pickle, subprocess, time
import numpy as np
from scipy import ndimage as nd
from scipy.spatial import cKDTree
import quellen, mensch, schneider as sn, relief
from mensch import NR, ziel
from relief import Stueck, weich, norm, richtungen
from schneider import GURT

LAGER = f'{quellen.LAGER}/leute'
TEILE = {}       # Name -> Funktion, die ein Stueck oder eine Liste davon liefert
def teil(f): TEILE[f.__name__] = f; return f
_k = {}
def koerper(wer='m'):
    if wer not in _k: _k[wer] = mensch.koerper(wer); _k[wer]['baum'] = cKDTree(_k[wer]['probe'])
    return _k[wer]
def stufe(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def berg(x, m, s): return np.exp(-((x - m) / s) ** 2)
def rauschen(r, c, fr, fc, saat, oktaven=3):
    """Rauschen über einem Raster, in Spaltenrichtung geschlossen; fr, fc: Zahl der Wellen."""
    g = np.random.default_rng(saat); aus = np.zeros((r, c)); a = 1.0
    for _ in range(oktaven):
        n = g.standard_normal((max(2, int(fr)) + 3, max(3, int(fc)))); t = np.linspace(0, max(2, int(fr)), r) + 1; u = np.arange(c) / c * n.shape[1]; aus += a * nd.map_coordinates(np.c_[n, n[:, :4]], np.meshgrid(t, u, indexing='ij'), order=3, mode='nearest', prefilter=True); fr *= 2; fc *= 2; a *= .5
    return aus / 1.3

# ---- Gewichte und Rückkehr in die Ruhelage
def haut(p, nur=None, wer='m', glatt=1.5, rund=True):
    k = koerper(wer); d, i = k['baum'].query(p.reshape(-1, 3), k=8); w = 1 / (d + .004) ** 2; g = (k['gewicht'][i] * w[..., None]).sum(1) / w.sum(1)[:, None]
    if nur is not None: m = np.zeros(15); m[[NR[n] for n in nur]] = 1; g = g * m + 1e-7 * m
    g = g.reshape(p.shape[:-1] + (15,)); g = weich(g, glatt, rund) if g.ndim == 3 and glatt else g; return g / g.sum(-1, keepdims=True)
def _dreh(p, um, grad): w = np.radians(grad); d = p - um; return um + np.stack([d[..., 0] * np.cos(w) - d[..., 2] * np.sin(w), d[..., 1], d[..., 0] * np.sin(w) + d[..., 2] * np.cos(w)], -1)
def zurueck(p, g):
    """Aus der Haltung der Schneiderei in die Ruhelage."""
    aus = np.zeros_like(p)
    for n, i in NR.items():
        if g[..., i].max() < 1e-6: continue
        art, s = (n[:-1], -1 if n[-1] == 'R' else 1) if n not in ('Hips', 'Chest', 'Head') else (n, 1); q = p
        if art in ('Arm', 'Fore', 'Hand'): q = _dreh(p, ziel('Arm', s), -24 * s)
        elif art in ('Leg', 'Shin'): q = _dreh(p, ziel('Leg', s), -6 * s)
        elif art == 'Foot': q = p - ziel('Foot', s, 24, 6) + ziel('Foot', s)
        aus += g[..., [i]] * q
    return aus
def fuellen(p, da):
    """Schließt Löcher im Raster weich."""
    if da.all(): return p
    m = nd.binary_dilation(~da, iterations=2); q = np.where(m[..., None], 0, p); w = (~m).astype(float)
    for s in (2, 4, 8, 16):
        a = weich(q * w[..., None], s, True); b = weich(w[..., None], s, True); neu = np.where(b > .02, a / np.maximum(b, 1e-9), np.nan)[..., :]; p = np.where(m[..., None] & ~np.isnan(neu) & (np.isnan(p) | (s == 2)), neu, np.where(m[..., None] & (s == 2), np.nan, p))
    p = np.where(np.isnan(p), 0, p)
    for _ in range(60): p = np.where(m[..., None], weich(p, 1.5, True), p)
    return p
def genaeht(name, f):
    """Merkt sich das Ergebnis einer Stoffsimulation."""
    o = f'{LAGER}/{name}.tuch'
    if os.path.exists(o): return pickle.load(open(o, 'rb'))
    r = f(); os.makedirs(LAGER, exist_ok=True); pickle.dump(r, open(o, 'wb')); return r
def aufteilen(marken, felder):
    """Grobe Reihen: alle Marken und dazwischen möglichst gleiche Abstände."""
    m = sorted(set(int(x) for x in marken)); l = m[-1] - m[0]; aus = [m[0]]
    for a, b in zip(m, m[1:]): n = max(1, round((b - a) / l * felder)); aus += [round(a + (b - a) * i / n) for i in range(1, n + 1)]
    return aus

WEB = 2.4     # so oft wiederholt sich das Gewebe gegenüber den Flächen am Bau
KETTE = 2.0   # Kettengeflecht
def halsausschnitt(p, tief):
    """Senkt den oberen Rand vorn ab, damit der Hals frei liegt."""
    R, C, _ = p.shape; o = p.copy(); w = abs(np.arctan2(p[-1, :, 0], -(p[-1, :, 1] - p[-1, :, 1].mean()))); K = min(60, R // 3)
    for c in range(C):
        l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p[::-1, c], axis=0), axis=1))]; ab = np.interp(tief * (.18 + .82 * np.exp(-(w[c] / .95) ** 2)), l, np.arange(R)); r = np.arange(R, dtype=float); m = r > R - 1 - K; r[m] = np.interp(r[m], [R - 1 - K, R - 1], [R - 1 - K, R - 1 - ab])
        for i in range(3): o[:, c, i] = np.interp(r, np.arange(R), p[:, c, i])
    return o

# ---- Kleider am Rumpf ----------------------------------------------------------------------------------------------------------------------
def rumpf(name, r, gurt, wer='m', felder=15, spalten=26, bild=(256, 224), borte=.011, guertel=.0105, dick=.0036, schoss=1.0, saum=None, farbe=None, versatz=None, kragen=3, ausschnitt=.021, web=WEB, schmutz=.35, bereiche=None, unterzeug=False, **mehr):
    """Kleid vom Saum bis zum Hals. Bereiche: 0 Stoff, 1 Borte an Saum und Hals, 2 Gürtel."""
    p = halsausschnitt(fuellen(r.p, r.da), ausschnitt); R, C, _ = p.shape; z = p[..., 2].mean(1); saum = z[0]; g = haut(p, ('Hips', 'Chest', 'ArmL', 'ArmR'), wer, 2); brust = stufe(.355, .47, p[..., 2]); arm = np.clip(g[..., NR['ArmL']] + g[..., NR['ArmR']], 0, .85) * stufe(.44, .50, p[..., 2]) * stufe(.03, .06, abs(p[..., 0])); G = np.zeros((R, C, 17)); G[..., NR['Hips']] = 1 - brust; G[..., NR['Chest']] = brust; G *= 1 - arm[..., None]; links = p[..., 0] > 0; G[..., NR['ArmL']] += arm * links; G[..., NR['ArmR']] += arm * ~links; p = zurueck(p, G[..., :15])
    # Schoß folgt den Beinen, unter dem Knie zum Teil dem Schienbein
    t = stufe(GURT - .012, .235, p[..., 2]) ** .8 * schoss * stufe(0, .026, abs(p[..., 0])); w = .60 * stufe(.150, .03, p[..., 2]) * t; unten = p[..., 2] < GURT; G[unten] = 0; G[..., NR['Hips']] += unten * (1 - t); G[..., NR['LegL']] += unten * (t - w) * links; G[..., NR['LegR']] += unten * (t - w) * ~links; G[..., NR['ShinL']] += unten * w * links; G[..., NR['ShinR']] += unten * w * ~links; zone = np.zeros((R, C), int); f = np.ones((R, C, 3)); marken = [0, R - 1]; glanz = np.full((R, C), .5); n = richtungen(p, True)
    if versatz is not None: p = p + n * versatz(p, z)[..., None]
    if borte: b = int(np.argmax(z > saum + borte)); zone[:b] = 1; marken.append(b); p[:b] += n[:b] * .0009; f[b:b + 1] *= .72
    if kragen: zone[-kragen:] = 1; marken.append(R - kragen)
    if len(gurt) and guertel:
        m = z[gurt].mean(); a = int(np.argmax(z > m - guertel)); b = int(np.argmax(z > m + guertel)); kern = weich(p[a:b], (3, 5), True); mitte = kern.mean(1, keepdims=True); ring = norm((kern - mitte) * [1, 1, 0]); p[a:b] = kern + ring * dick; zone[a:b] = 2; marken += [a, b]; f[a:b] = 1; f[[a + 1, b - 2]] *= .74; f[[a - 1, b]] *= .55; glanz[a:b] = .62
    if unterzeug: zone[~nd.binary_erosion(r.da, iterations=1, border_value=1)] = 3
    if bereiche is not None: p, zone, f, m = bereiche(p, n, z, zone, f); marken += m
    # Erde am Saum
    f = f * (1 - schmutz * (berg(p[..., 2], saum, .055) * (.6 + .5 * rauschen(R, C, 9, 14, 7)))[..., None] * np.array([.55, .75, 1.0])); f = f if farbe is None else f * farbe(p, z)
    return Stueck(name, p, G, aufteilen(marken, felder), spalten, bild, farbe=np.clip(f, .15, 2.5), zone=zone, glanz=glanz, web=web, **mehr)

@teil
def kittel(): r, g = genaeht('kittel', lambda: sn.gewand(koerper(), saum=.125, weite=1.55, bilder=55)); return rumpf('kittel', r, g)

# ---- Ärmel, Beine, Schuhe ---------------------------------------------------------------------------------------------------------------------
def schulterkugel(p, G, reihen=22, hoch=.027, ziel_=(.050, .004, .553)):
    """Zieht den Ärmel über die Schulter bis unter das Kleid. Der Ansatz bleibt an der Brust, darunter folgt der Stoff zunehmend dem Arm."""
    ring = p[-1]; auf = norm(np.array([-.094 + .0, 0, 1.0]) * [.1, 0, 1]); T = np.array(ziel_); aus = []; l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p.mean(1), axis=0), axis=1))]; rest = l[-1] - l; innen = stufe(.02, -.03, p[..., 0] - p.mean(1, keepdims=True)[..., 0]); b = np.clip(.60 * stufe(.095, 0, rest)[:, None] + .28 * stufe(.060, 0, rest)[:, None] * innen, 0, 1); G = G * (1 - b[..., None]); G[..., NR['Chest']] += b; GG = []
    for i in range(1, reihen + 1):
        s = i / reihen; a, e = np.cos(s * np.pi / 2), np.sin(s * np.pi / 2); aus.append(ring * a + T * (1 - a) + auf * hoch * e); k = b[-1] + (1 - b[-1]) * stufe(0, .8, s); g = np.zeros((p.shape[1], G.shape[2])); g[:, NR['Chest']] = k; g[:, NR['ArmL']] = 1 - k; GG.append(g)
    q = np.concatenate([p, np.array(aus)]); R = len(p); w = weich(q, (2.5, 1), True); m = np.exp(-((np.arange(len(q)) - R + 1) / 6.0) ** 2)[:, None, None]; return q * (1 - m) + w * m, np.concatenate([G, np.array(GG)])
ARM = ('ArmL', 'ForeL', 'HandL'); BEIN = ('Hips', 'LegL', 'ShinL', 'FootL')
def glied(name, r, nur, felder=9, spalten=12, bild=(96, 128), borte=.006, farbe=None, versatz=None, web=WEB, wer='m', zone=None, kugel=None, **mehr):
    """Ärmel oder Hosenbein der linken Seite; das Spiel spiegelt es nach rechts. Bereich 1: Bündchen."""
    p = r.p; R, C, _ = p.shape; g = haut(p, nur, wer, (5, 3)); G = np.zeros((R, C, 17)); G[..., :15] = g; p = zurueck(p, g); ende = len(p) - 1; kugel = nur is ARM and name not in ('armschiene', 'stulpe', 'schulter') if kugel is None else kugel
    if kugel: p, G = schulterkugel(p, G); R = len(p); felder += 3
    n = richtungen(p, True); l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p.mean(1), axis=0), axis=1))]; marken = [0, R - 1]; z = np.zeros((R, C), int) if zone is None else zone(l); f = np.ones((R, C, 3))
    if (np.einsum('ijk,ijk->ij', n[:ende], (p - p.mean(1, keepdims=True))[:ende]).mean()) < 0: n = -n
    if versatz is not None: p = p + n * versatz(p, l)[..., None]
    if borte: b = max(2, int(np.argmax(l > borte))); z[:b] = 1; marken.append(b); f[b:b + 1] *= .75
    for a in np.where(np.diff(z[:, 0]))[0]: marken.append(a + 1)
    if kugel: marken.append(ende)
    return Stueck(name, p, G, aufteilen(marken, felder), spalten, bild, farbe=f if farbe is None else f * farbe(p, l), zone=z, web=web, **mehr)
@teil
def aermel(): return glied('aermel', genaeht('aermel', lambda: sn.aermel(koerper(), luft=.010, enden=(.013, .005), stau=1.16)), ARM)
@teil
def hose(): return glied('hose', genaeht('hose', lambda: sn.bein(koerper(), luft=.003, enden=(.007, .003), stau=1.09)), BEIN, felder=11, bild=(96, 160), borte=0)

def fussraster(hoch=.03, luft=.0045, reihen=90, spalten=72, wer='m', spitz=.004):
    """Schuh um den linken Fuß: vom Schaft hinab, um die Ferse herum und nach vorn zur Spitze."""
    from mathutils.bvhtree import BVHTree
    from mathutils import Vector
    k = koerper(wer); p = k['ruhe']; w = k['gewicht']; links = p[:, 0] > .004; b = BVHTree.FromPolygons(p.tolist(), [f for f in k['flaechen'] if all(links[i] and p[i, 2] < .16 for i in f)]); fuss = p[(w[:, NR['FootL']] > .5) & links]; spitze = fuss[fuss[:, 1] < fuss[:, 1].min() + .012].mean(0); ferse = fuss[fuss[:, 1] > fuss[:, 1].max() - .008].mean(0); vorn = norm((spitze - ferse) * [1, 1, 0]); seite = np.cross([0, 0, 1], vorn); knoechel = np.array([*(ferse + vorn * .023)[:2], -.034]); lang = (spitze - knoechel) @ vorn; schaft = p[(abs(p[:, 2] - hoch) < .012) & links & (w[:, NR['ShinL']] + w[:, NR['FootL']] > .5)]; oben = np.array([*(schaft.min(0) + schaft.max(0))[:2] / 2, hoch]); aus = []; h1 = hoch - knoechel[2]; r0 = .030; weg = [h1, r0 * 1.7, lang - r0 - .012]; ges = sum(weg); a = np.linspace(0, 2 * np.pi, spalten, endpoint=False)
    for s in np.linspace(0, ges, reihen):
        if s < weg[0]: t = s / weg[0]; m = oben + (knoechel - oben) * t; phi = 0
        elif s < weg[0] + weg[1]: t = (s - weg[0]) / weg[1]; phi = t * np.pi / 2; m = knoechel + vorn * r0 * (1 - np.cos(phi)) + np.array([0, 0, -r0 * np.sin(phi)])
        else:
            t = (s - weg[0] - weg[1]) / weg[2]; phi = np.pi / 2; w_ = r0 + (lang - r0 - .012) * t; m = knoechel + vorn * w_ + np.array([0, 0, -r0 - .010 * t]); q = fuss[abs((fuss - knoechel) @ vorn - w_) < .009]
            if len(q) > 6: qs, qz = (q - knoechel) @ seite, q[:, 2]; k = stufe(.0, .45, t); m = m + seite * ((qs.min() + qs.max()) / 2 * k); m[2] = m[2] * (1 - k) + (qz.min() + qz.max()) / 2 * k
        e2 = np.cos(phi) * -vorn + np.sin(phi) * np.array([0, 0, -1.0]); r = []
        for x in a: d = np.cos(x) * seite + np.sin(x) * e2; h = b.ray_cast(Vector(m + d * .075), Vector(-d), .08); r.append(max(.004, (np.array(h[0]) - m) @ d) if h[0] else np.nan)
        r = np.array(r); r = np.where(np.isnan(r), np.nanmedian(r) if not np.isnan(r).all() else .01, r); aus.append((m, e2, r))
    rr = nd.gaussian_filter(np.array([x[2] for x in aus]), (2.5, 2.5), mode=('nearest', 'wrap')) + luft; q = np.array([m + np.outer(np.cos(a) * rr[i], seite) + np.outer(np.sin(a) * rr[i], e2) for i, (m, e2, _) in enumerate(aus)]); ende = aus[-1][0] + vorn * spitz
    for i in range(1, 9): t = i / 8; q = np.concatenate([q, (q[reihen - 1] * np.sqrt(max(0, 1 - t * t)) + ende * (1 - np.sqrt(max(0, 1 - t * t))))[None] + vorn * .011 * np.sin(t * np.pi / 2)])
    q[..., 2] = np.maximum(q[..., 2], -.0875); return q, h1 / (ges + .012), vorn
def schuhwerk(name, hoch, falten=0.0, umschlag=0.0, felder=(3, 5), bild=(96, 128), **mehr):
    p, t0, vorn = fussraster(hoch, **mehr); R, C, _ = p.shape; n = richtungen(p, True); n = n if np.sum(n[:9] * (p[:9] - p[:9].mean(1, keepdims=True))) > 0 else -n; l = np.linspace(0, 1, R); p = p + n * (falten * rauschen(R, C, 9, 5, 3) * stufe(t0 * 1.15, t0 * .8, l)[:, None])[..., None]; zone = np.zeros((R, C), int); sohle = p[..., 2] < -.0795; f = np.ones((R, C, 3)); u = int(R * t0 * umschlag / max(hoch + .05, .01)) if umschlag else 0
    if hoch > .03: p = p + n * (.0052 * stufe(t0 * .85, t0 * .35, l))[:, None, None]
    if u: p[:u] += n[:u] * .0045; zone[:u] = 1; f[u:u + 2] *= .5
    f *= np.where(sohle, .45, 1)[..., None]; f *= (1 - .30 * stufe(-.045, -.08, p[..., 2]) * (.7 + .4 * rauschen(R, C, 9, 9, 5)))[..., None] * np.array([1, .97, .93]); f[max(u, 0):max(u, 0) + 1] *= .8; G = np.zeros((R, C, 17)); t = stufe(-.035, -.062, p[..., 2] - .25 * np.maximum(0, (p - p[0].mean(0)) @ vorn - .02)); G[..., NR['ShinL']] = 1 - t; G[..., NR['FootL']] = t; k = int(R * t0); marken = [0, u, k, R - 1]; o = p[::-1].copy(); q = lambda x: x[::-1]
    return Stueck(name, o, q(G), aufteilen([R - 1 - m for m in marken], sum(felder)), 11, bild, farbe=q(f), zone=q(zone), fein=.0015, weite=.04, **mehr.get('stueck', {}))
@teil
def schuh(): return schuhwerk('schuh', -.012)
@teil
def stiefel(): return schuhwerk('stiefel', .070, falten=.0022, umschlag=.022, bild=(112, 160), felder=(5, 5))

# ---- Köpfe ---------------------------------------------------------------------------------------------------------------------------------------
MERK = dict(m=dict(auge=(.0195, .6655), braue=.6775, nase=.6480, mund=(.0155, .6295), kinn=.608), f=dict(auge=(.0185, .6665), braue=.6780, nase=.6505, mund=(.0135, .6305), kinn=.6125))
def kopfform(wer, nase=1.0, kiefer=0.0, wange=0.0, stirn=0.0, breit=1.0, alter=0.0, saat=1):
    """Raster des Kopfes, leicht verformt: nase (Größe), kiefer, wange (hohl < 0), stirn (Wulst), breit, alter (Falten)."""
    p = mensch.kopfraster(wer).copy(); m = MERK[wer]; x, y, z = p[..., 0], p[..., 1], p[..., 2]; vorn = stufe(-.03, -.06, y); ax = abs(x); oben = z > .600; d = np.zeros_like(p)
    d[..., 1] -= vorn * (nase - 1) * .012 * berg(ax, 0, .008) * berg(z, m['nase'], .010); d[..., 0] += np.sign(x) * vorn * (nase - 1) * .004 * berg(ax, .007, .004) * berg(z, m['nase'] - .003, .005); d[..., 0] += np.sign(x) * kiefer * .004 * stufe(.008, .022, ax) * berg(z, .618, .014) * stufe(.02, -.01, y); d[..., 1] -= vorn * kiefer * .003 * berg(z, m['kinn'] + .002, .008) * berg(ax, 0, .014)
    d[..., 0] += np.sign(x) * wange * .0035 * berg(ax, .030, .010) * berg(z, .637, .011) * stufe(.0, -.03, y); d[..., 1] -= wange * .003 * berg(ax, .026, .010) * berg(z, .637, .011) * vorn; d[..., 1] -= vorn * stirn * .0035 * berg(ax, .014, .013) * berg(z, m['braue'], .005); p = p + d * oben[..., None]; p[..., 0] *= 1 + (breit - 1) * stufe(.600, .625, z)
    if alter:   # Stirnfalten, Nasolabialfalte, Krähenfüße
        n = richtungen(p, True); e = np.zeros_like(x)
        for h in (.687, .692, .697): e -= .0007 * berg(z + .05 * ax ** 1.5, h, .0009) * stufe(.027, .015, ax)
        na = .0085 + (m['nase'] - z) * .62; e -= .0016 * berg(ax, na, .0016) * stufe(m['mund'][1] - .006, m['mund'][1] + .002, z) * stufe(m['nase'] + .002, m['nase'] - .003, z); e -= .0009 * berg(z, m['auge'][1] + .0035 + (ax - .029) * .5, .0008) * berg(ax, .031, .004); e -= .0009 * berg(z, m['auge'][1] - .0062, .0013) * berg(ax, m['auge'][0], .007); p = p + n * (e * alter * vorn)[..., None]
    return p
def kopf(name, wer='m', iris=(.30, .22, .16), braue=.42, stoppel=.0, rot=1.0, felder=26, spalten=None, bild=(224, 288), **form):
    p = kopfform(wer, **form); m = MERK[wer]; R0, C, _ = p.shape; ab = int(np.argmax(np.nanmean(p[..., 2], 1) > .5555)); p = np.nan_to_num(p[ab:]); eng = np.hypot(p[..., 0], p[..., 1] - .004); eng = np.minimum(1, .050 / np.maximum(eng, 1e-6)); t_ = stufe(.592, .580, p[..., 2]); eng = 1 - (1 - eng) * t_; p[..., 0] *= eng; p[..., 1] = .004 + (p[..., 1] - .004) * eng; R = len(p); x, y, z = p[..., 0], p[..., 1], p[..., 2]; ax = abs(x); vorn = stufe(-.035, -.055, y); f = np.ones((R, C, 3)); glanz = np.full((R, C), .5); rng = rauschen(R, C, 26, 34, 11)
    def mal(maske, farbe): nonlocal f; f = f * (1 - maske[..., None]) + np.array(farbe) * maske[..., None]
    f *= 1 + .05 * rng[..., None]; f *= 1 + (berg(ax, .022, .010) * berg(z, .650, .010) * .5 + berg(ax, 0, .007) * berg(z, m['nase'], .007) * .8 + (ax > .041) * berg(z, .655, .016) * .8)[..., None] * vorn_oder(vorn, ax)[..., None] * rot * np.array([.05, -.07, -.09])
    f *= (1 - .10 * berg(ax, m['auge'][0], .010) * berg(z, m['auge'][1], .008) * vorn)[..., None]   # Schatten der Augenhöhle
    if stoppel: mal(stoppel * .5 * vorn_oder(stufe(.0, -.02, y), ax * 0) * stufe(.645, .634, z + .25 * np.maximum(0, ax - .02)) * stufe(.596, .606, z) * (1 - berg(ax, 0, m['mund'][0]) * berg(z, m['mund'][1], .0032)), (.42, .42, .46))
    ex, ez = m['auge']; dx, dz = ax - ex, z - ez - .06 * (ax - ex); lid = np.sqrt(np.clip(1 - (dx / .0074) ** 2, 0, 1)) * .0030; offen = stufe(.0005, -.0003, abs(dz) - lid) * vorn; mal(offen, (1.02, 1.22, 1.45)); r = np.hypot(dx + .0002, dz); mal(offen * stufe(.0032, .0026, r), iris); mal(offen * stufe(.0014, .0010, r), (.06, .06, .08)); glanz += offen * .4
    mal(.75 * vorn * berg(dz - lid, .0004, .0007) * (abs(dx) < .0082), (.25, .20, .18)); mal(.3 * vorn * berg(dz + lid, -.0003, .0006) * (abs(dx) < .0078), (.5, .38, .34)); mal(.8 * vorn * berg(ax, ex - .0072, .0010) * berg(dz, 0, .0012), (.95, .55, .5))
    bz = m['braue'] + .10 * (ax - .010) * stufe(.024, .010, ax) - .28 * np.maximum(0, ax - .024); strich = .8 + .3 * rauschen(R, C, 40, 110, 21, 1); mal(np.clip(vorn * berg(z, bz, .0019 if wer == 'm' else .0012) * stufe(.0055, .0085, ax) * stufe(.0325, .027, ax) * strich, 0, .95), (braue, braue * .82, braue * .68))
    mx, mz = m['mund']; w = np.clip(1 - (ax / (mx + .0008)) ** 2, 0, 1); ober = stufe(-.0003, .0004, z - mz) * stufe(.0034, .0022, (z - mz) / np.maximum(w, .05)); unter = stufe(.0003, -.0004, z - mz) * stufe(-.0052, -.0036, (z - mz) / np.maximum(w ** .7, .05)); mal(vorn * (.62 if wer == 'm' else .8) * np.maximum(ober * .95, unter) * (w > 0), (.98, .62, .60) if wer == 'm' else (1.0, .50, .50)); mal(.75 * vorn * berg(z, mz, .0007) * stufe(mx + .001, mx - .002, ax), (.34, .22, .22)); mal(.7 * vorn * berg(ax, .0042, .0018) * berg(z, m['nase'] - .0046, .0014), (.30, .20, .18)); glanz += .12 * vorn * unter
    G = np.zeros((R, C, 17)); t = stufe(.583, .618, z + .25 * np.maximum(0, y)); G[..., NR['Chest']] = 1 - t; G[..., NR['Head']] = t
    # Felder: im Gesicht eng, hinten weit
    c = C; s = lambda *g: [round(c * (.5 + a)) for a in g]; sp = sorted({0, c} | set(s(0, .017, -.017, .036, -.036, .058, -.058, .083, -.083, .110, -.110, .143, -.143, .18, -.18, .22, -.22, .262, -.262, .30, -.30, .35, -.35, .41, -.41))); zv = z[:, C // 2]; lz = [.574, .592, .601, .6085, .616, .6215, .6262, .6295, .633, .638, .6435, .6485, .6545, .6605, .6655, .6705, .6765, .684, .694, .705, .7135]; re = sorted({0, R - 1} | {int(np.argmax(zv > q)) for q in lz if (zv > q).any()} | {R - 1 - round((R - 1) * .055), R - 1 - round((R - 1) * .12)})
    return Stueck(name, p, G, re, sp, bild, farbe=f, glanz=glanz, glatt=.12, fein=.0012, weite=.03, schatten=.9)
def vorn_oder(v, ax): return np.maximum(v, (ax > .04).astype(float))
@teil
def kopf0(): return kopf('kopf0', stoppel=.35)

# ---- Haar und Bart ---------------------------------------------------------------------------------------------------------------------------------
def straehnen(R, C, saat, fein=70, lang=5, krumm=.02):
    """Strähnen laufen die Reihen hinab und schwingen leicht zur Seite."""
    a = rauschen(R, C, lang, fein, saat, 2); s = rauschen(R, C, 3, 6, saat + 1, 1) * krumm * C; i, j = np.meshgrid(np.arange(R), np.arange(C), indexing='ij'); return nd.map_coordinates(a, [i, (j + s) % C], order=1, mode='wrap')
def ohrlos(p):
    """Kopf ohne Ohren, damit Haar und Tuch glatt darüber liegen."""
    x, y, z = abs(p[..., 0]), p[..., 1], p[..., 2]; o = nd.binary_dilation((x > .0385) & (z > .630) & (z < .677) & (y > -.030) & (y < .032), iterations=5); return fuellen(p, ~o)
def schopf(name, wer='m', dicke=.0055, rand=None, laenge=None, saat=3, tiefe=.0016, felder=9, spalten=20, bild=(192, 128), farbe=1.0, mat='haar', **form):
    """Haar über dem Schädel. rand(a): unterer Rand als Höhe je Winkel (0 vorn, 1 hinten); laenge: so weit fällt es unter den Rand hinab."""
    p = ohrlos(kopfform(wer, **form)); R0, C, _ = p.shape; u = (np.arange(C) / C - .5) * 2; a = abs(u * .62 + u * abs(u) * .38); rand = rand or (lambda a: np.interp(a, [0, .16, .24, .30, .40, .47, .56, .7, 1], [.7035, .7010, .690, .676, .668, .664, .640, .622, .614])); z = p[..., 2]; mitte = p[-1].mean(0) - [0, 0, .06]
    # neue Reihen vom Rand bis zum Scheitel
    R = 120; o = np.zeros((R, C, 3)); hoehe = rand(a)
    for j in range(C):
        k = int(np.argmax(z[:, j] > hoehe[j])); t = np.linspace(k, R0 - 1, R); o[:, j] = np.stack([np.interp(t, np.arange(R0), p[:, j, i]) for i in range(3)], -1)
    n = richtungen(weich(o, 3, True), True); t = np.linspace(0, 1, R)[:, None]; s = straehnen(R, C, saat) if mat == 'haar' else rauschen(R, C, 5, 11, saat) * .8 + 1.2 * np.exp(-((np.minimum(abs(u), 1)[None]) / .03) ** 2) * 0; d = dicke * (.12 + .88 * stufe(0, .16, t)) * (1 + .10 * stufe(.5, 1, a)[None]); p = o + n * (d + tiefe * s * stufe(-.02, .10, t))[..., None]
    if laenge is not None:   # nach unten verlängert, hängt frei
        l = laenge(a); m = 60; unten = p[0]; aus = []
        for i in range(m, 0, -1): q = i / m; r = norm((unten - mitte) * [1, 1, 0]); f = unten + r * (.006 * np.sin(q * np.pi * .5))[None] * 1.0 if False else unten + r * (.007 * np.sin(q * np.pi / 2)); f = f + np.outer(l * q, [0, 0, -1]); aus.append(f)
        zusatz = np.array(aus); s2 = straehnen(R + m, C, saat)[:m]; nn = norm((zusatz - zusatz.mean(1, keepdims=True)) * [1, 1, 0]); p = np.concatenate([zusatz + nn * (tiefe * 1.3 * s2)[..., None], p]); s = np.concatenate([s2, s])
    R = len(p); f = np.repeat(((.95 + .12 * s) * farbe if mat == 'haar' else np.ones((R, C)))[..., None], 3, -1); G = np.zeros((R, C, 17)); t = stufe(.575, .62, p[..., 2]); G[..., NR['Head']] = t; G[..., NR['Chest']] = 1 - t
    return Stueck(name, p, G, felder, spalten, bild, farbe=np.clip(f, .3, 2), glatt=.25, fein=.0016, weite=.03)
@teil
def haar0(): return schopf('haar0')

# ---- Hände ----------------------------------------------------------------------------------------------------------------------------------------
def faustnetz(ziel_dreiecke=190, dicker=1.0):
    """Geschlossene linke Hand um einen Schaft, der nach vorn läuft."""
    import bpy, bmesh
    from mathutils import Vector
    mensch.leer(); g = np.array([.1145, -.0089, .2507]); v = []; f = []
    def rohr(a, b, ra, rb, n=14):
        a, b = np.array(a, float) + g, np.array(b, float) + g; d = norm(b - a); q = norm(np.cross(d, [0, 0, 1] if abs(d[2]) < .9 else [1, 0, 0])); w = np.cross(d, q); ringe = []
        for t, r, m in [(-np.cos(x), np.sin(x), a) for x in np.linspace(.15, np.pi / 2, 5)] + [(np.sin(x), np.cos(x), b) for x in np.linspace(0, np.pi / 2 - .15, 5)]: rad = (ra if m is a else rb) * dicker; ringe.append([m + d * t * rad + (np.cos(y) * q + np.sin(y) * w) * r * rad for y in np.linspace(0, 2 * np.pi, n, endpoint=False)])
        o = len(v); v.extend(np.array(ringe).reshape(-1, 3)); m = len(ringe)
        for i in range(m - 1):
            for j in range(n): f.append((o + i * n + j, o + i * n + (j + 1) % n, o + (i + 1) * n + (j + 1) % n, o + (i + 1) * n + j))
        f.append(tuple(o + j for j in reversed(range(n)))); f.append(tuple(o + (m - 1) * n + j for j in range(n)))
    for i, y in enumerate((-.0150, -.0050, .0050, .0145)):
        r = (.0054, .0056, .0053, .0046)[i]; kn = (.0128 - .0012 * (i == 3), y, -.0005 - .001 * i); p1 = (.0098, y, -.0148 + .0014 * (i == 3)); p2 = (-.0062, y * .97, -.0150 + .001 * (i == 3)); tip = (-.0100, y * .94, -.0045); rohr((.0012, y * .55, .0265), kn, .0085, r * 1.12); rohr(kn, p1, r * 1.05, r); rohr(p1, p2, r, r * .93); rohr(p2, tip, r * .92, r * .82)
    rohr((-.0015, -.0075, .0215), (-.0085, -.0190, .0085), .0084, .0064); rohr((-.0085, -.0190, .0085), (-.0118, -.0120, -.0035), .0062, .0050); rohr((-.0010, .0070, .0200), (-.0060, .0100, .0040), .0078, .0062); rohr((0, 0, .036), (0, 0, .024), .0118, .0125)
    o = mensch.netz('f', v, f); m = o.modifiers.new('r', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = .0011; s = o.modifiers.new('s', 'SMOOTH'); s.iterations = 6; s.factor = .5; dg = bpy.context.evaluated_depsgraph_get(); hoch = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); h = bpy.data.objects.new('h', hoch); bpy.context.collection.objects.link(h); d = h.modifiers.new('d', 'DECIMATE'); d.ratio = ziel_dreiecke / max(1, sum(len(q.vertices) - 2 for q in hoch.polygons)); t = h.modifiers.new('t', 'TRIANGULATE'); dg = bpy.context.evaluated_depsgraph_get(); tief = bpy.data.meshes.new_from_object(h.evaluated_get(dg)); return mensch.punkte(hoch), mensch.flaechen(hoch), mensch.punkte(tief), np.array(mensch.flaechen(tief))
@teil
def faust(): hp, hf, p, t = faustnetz(200); _, _, q, u = faustnetz(70); s = relief.Frei('faust', p, t, NR['HandL'], fein=(hp, hf)).fertig(); g = relief.Frei('g', q, u, NR['HandL'], fein=(hp, hf)).fertig(); s.grob = (g.p, g.t, g.n, g.ao); return s
@teil
def unterarm():
    k = koerper(); r = sn.aermel(k, von=.42, bis=1.03, nackt=True); return glied('unterarm', r, ARM, felder=6, spalten=9, bild=(64, 64), borte=0, glatt=.2)

# ---- Weitere Kleider --------------------------------------------------------------------------------------------------------------------------------
def winkel(p): m = p.mean(1, keepdims=True); return np.arctan2(p[..., 0] - m[..., 0], -(p[..., 1] - m[..., 1]))   # 0 vorn, ±pi hinten
def schurz(oben, unten, breit, dick=.0030):
    """Schürze vor dem Kittel als Bereich 3."""
    def f(p, n, z, zone, farbe):
        a, h = winkel(p), p[..., 2]; m = (abs(a) < breit * (1 + .35 * stufe(.36, .20, h))) & (z[:, None] < oben) & (z[:, None] > unten); gurt = zone == 2; m &= ~gurt; w = nd.gaussian_filter(m.astype(float), .7); rand = np.clip(1 - abs(w - .5) * 2, 0, 1); zone = np.where(m, 3, zone); return p + n * (dick * stufe(.25, .75, w))[..., None], zone, farbe * (1 - .4 * rand)[..., None], [int(np.argmax(z > oben)), int(np.argmax(z > unten))]
    return f
@teil
def kittelschurz(): r, g = genaeht('kittel', lambda: sn.gewand(koerper(), saum=.125, weite=1.55, bilder=55)); return rumpf('kittelschurz', r, g, bereiche=schurz(.455, .165, .62))
@teil
def kittelkurz(): r, g = genaeht('kittelkurz', lambda: sn.gewand(koerper(), saum=.185, weite=1.25, bausch=.018, bilder=50)); return rumpf('kittelkurz', r, g, felder=14)
@teil
def robe(): r, g = genaeht('robe', lambda: sn.gewand(koerper(), saum=-.058, weite=.72, luft=.018, bausch=.014, bilder=60)); return rumpf('robe', r, g, felder=18, spalten=26, bild=(256, 288), guertel=.0065, dick=.0050, schmutz=.5)
@teil
def kleid(): r, g = genaeht('kleid', lambda: sn.gewand(koerper('f'), saum=-.060, weite=.85, luft=.010, bausch=.004, kragen=(.050, .054), bilder=60)); return rumpf('kleid', r, g, wer='f', felder=18, spalten=26, bild=(256, 288), guertel=.0070, schmutz=.5, bereiche=schurz(.350, -.02, .75))
@teil
def rock(): r, g = genaeht('rock', lambda: sn.gewand(koerper(), saum=.085, weite=1.15, luft=.024, bausch=.010, loch=.043, schlitz=.215, bilder=55)); return rumpf('rock', r, g, felder=17, spalten=28, unterzeug=True)
@teil
def kaftan(): r, g = genaeht('kaftan', lambda: sn.gewand(koerper(), saum=.020, weite=1.0, luft=.016, bausch=.006, bilder=55, masse=.4, biegung=2.0)); return rumpf('kaftan', r, g, felder=18, spalten=26, bild=(256, 256), guertel=.0150, dick=.0060, bereiche=naht_vorn, farbe=None)
def naht_vorn(p, n, z, zone, f):
    """Vorn übereinandergeschlagen: ein Bahnrand und Knebel bis zum Gürtel."""
    a = winkel(p) - .10 * np.clip((p[..., 2] - .35) / .2, 0, 1); k = stufe(.06, .0, a) * stufe(-.9, -.4, a) * (zone != 2); d = berg(a, .055, .018) * (zone != 2); knebel = berg(a, -.05, .16) * (np.sin(p[..., 2] * 2 * np.pi / .034) > .55) * (p[..., 2] > .38) * (zone != 2); zone = np.where((abs(a) < .20) & (zone == 0) & (p[..., 2] > .38), 1, zone); return p + n * (.0022 * k + .0020 * knebel)[..., None], zone, f * (1 - .45 * d)[..., None], [int(np.argmax(z > .38))]
def steppung(p, z):
    """Senkrechte Steppnähte eines wattierten Wamses."""
    u = np.arange(p.shape[1]) / p.shape[1] * 28; return (np.sqrt(abs(np.sin(np.pi * u))) - .8)[None] * .0048 * np.ones((p.shape[0], 1))
def steppfarbe(p, z): u = np.arange(p.shape[1]) / p.shape[1] * 28; return (1 - .42 * np.exp(-(np.sin(np.pi * u) / .16) ** 2))[None, :, None] * np.ones((p.shape[0], 1, 3))
@teil
def wams(): r, g = genaeht('wams', lambda: sn.gewand(koerper(), saum=.175, weite=.75, luft=.020, bausch=.0, masse=.6, biegung=9, zug=30, bilder=45)); return rumpf('wams', r, g, felder=14, versatz=steppung, farbe=steppfarbe)
@teil
def kette(): r, g = genaeht('kette', lambda: sn.gewand(koerper(), saum=.150, weite=.95, luft=.018, bausch=.020, masse=1.4, biegung=.05, zug=20, schlitz=.215, bilder=60)); return rumpf('kette', r, g, felder=15, web=KETTE, borte=.004)

@teil
def krempel():
    """Bis unter den Ellbogen aufgerollter Ärmel."""
    def wulst(p, l): t = l / l[-1]; return (.0050 * np.sqrt(np.clip(1 - ((t - .055) / .055) ** 2, 0, 1)) + .0030 * np.sqrt(np.clip(1 - ((t - .135) / .03) ** 2, 0, 1)))[:, None] * np.ones((1, p.shape[1]))
    r = genaeht('krempel', lambda: sn.aermel(koerper(), bis=.62, luft=.012, enden=(.013, .006), stau=1.10, reihen=80)); return glied('krempel', r, ARM, felder=8, borte=0, versatz=wulst)
@teil
def aermelweit(): return glied('aermelweit', genaeht('aermelweit', lambda: sn.aermel(koerper(), bis=.98, luft=.012, enden=(.014, .024), stau=1.06, biegung=1.2)), ARM, spalten=13)
@teil
def wamsarm(): return glied('wamsarm', genaeht('wamsarm', lambda: sn.aermel(koerper(), bis=.96, luft=.012, enden=(.016, .008), stau=1.03, biegung=8)), ARM, versatz=lambda p, l: ((np.sqrt(abs(np.sin(l * np.pi / .0195))) - .8) * .0040)[:, None] * np.ones((1, p.shape[1])), farbe=lambda p, l: (1 - .42 * np.exp(-(np.sin(l * np.pi / .0195) / .2) ** 2))[:, None, None] * np.ones((1, p.shape[1], 3)))
@teil
def kettenarm(): return glied('kettenarm', genaeht('kettenarm', lambda: sn.aermel(koerper(), bis=.80, luft=.012, enden=(.015, .010), stau=1.08, masse=1.2, biegung=.05)), ARM, web=KETTE, borte=.004)
@teil
def pluder(): return glied('pluder', genaeht('pluder', lambda: sn.bein(koerper(), bis=.80, luft=.036, enden=(.014, .005), stau=1.16, spalten=80)), BEIN, felder=11, spalten=14, bild=(128, 160))
def wickelung(p, l):
    """Schräg gewickelte Binden."""
    u = np.arange(p.shape[1]) / p.shape[1]; q = (l[:, None] / .0155 + u[None] * 1.0) % 1; return .0032 + .0026 * q
@teil
def wickel(): r = sn.bein(koerper(), von=.55, bis=1.0, reihen=90, nackt=True); return glied('wickel', r, BEIN, felder=6, spalten=11, borte=0, versatz=wickelung, farbe=lambda p, l: (1 - .5 * stufe(.90, 1, (l[:, None] / .0155 + (np.arange(p.shape[1]) / p.shape[1])[None]) % 1) - .15 * stufe(.1, 0, (l[:, None] / .0155 + (np.arange(p.shape[1]) / p.shape[1])[None]) % 1))[..., None] * np.ones(3))
@teil
def nacktarm(): return glied('nacktarm', sn.aermel(koerper(), von=-.02, bis=1.03, nackt=True, reihen=110), ARM, felder=9, spalten=11, borte=0, glatt=.2, versatz=lambda p, l: np.full(p.shape[:2], .0012) + .0030 * berg(l / l[-1], .74, .10)[:, None] + .0022 * berg(l / l[-1], .30, .10)[:, None])

# ---- Gugel, Umhang, Kettenhaube ------------------------------------------------------------------------------------------------------------------------
def schwer(p, von=.36, bis=.50):
    """Gewichte für Stücke auf den Schultern: Brust, an der Seite ein Stück weit der Oberarm."""
    G = np.zeros(p.shape[:2] + (17,)); a = .55 * stufe(.070, .105, abs(p[..., 0])); G[..., NR['Chest']] = 1 - a; G[..., NR['ArmL']] = a * (p[..., 0] > 0); G[..., NR['ArmR']] = a * (p[..., 0] <= 0); return G
_u = {}
def unterlage(*namen):
    """Kleider, die unter einem Umhang oder Kragen liegen: Fläche (BVH), Punkte und Gewichte; Ärmel auf beiden Seiten."""
    if namen in _u: return _u[namen]
    from mathutils.bvhtree import BVHTree
    P, G, F, o = [], [], [], 0
    for n in namen:
        s = TEILE[n](); g = np.asarray(s.knochen, float); q = np.concatenate([s.p, s.p[:, :1]], 1); idx = np.arange(q.shape[0] * q.shape[1]).reshape(q.shape[:2]); f = np.stack([idx[:-1, :-1], idx[:-1, 1:], idx[1:, 1:], idx[1:, :-1]], -1).reshape(-1, 4); g = np.concatenate([g, g[:, :1]], 1)
        for seite in ((1, -1) if n in ('aermel', 'krempel', 'aermelweit', 'wamsarm', 'kettenarm', 'nacktarm') else (1,)):
            h = g.reshape(-1, g.shape[-1]).copy()
            if seite < 0: h[:, [NR[a + 'L'] for a in ('Arm', 'Fore', 'Hand')] + [NR[a + 'R'] for a in ('Arm', 'Fore', 'Hand')]] = h[:, [NR[a + 'R'] for a in ('Arm', 'Fore', 'Hand')] + [NR[a + 'L'] for a in ('Arm', 'Fore', 'Hand')]]
            P.append(q.reshape(-1, 3) * [seite, 1, 1]); G.append(h); F.append(f + o); o += len(P[-1])
    P = np.concatenate(P); _u[namen] = (BVHTree.FromPolygons(P.tolist(), np.concatenate(F).tolist()), cKDTree(P), np.concatenate(G)); return _u[namen]
def auflegen(p, unter, luft=.004, weite=.055, rund=True, glatt=(2.5, 2.5), male=2, von=.47):
    """Hebt ein Raster an, bis es überall über den Kleidern darunter liegt."""
    from mathutils import Vector
    b = unter[0]
    for _ in range(male):
        n = richtungen(weich(p, 4, rund), rund); m = np.array([0, .005, .50]); n = -n if np.sum(n * (p - m)) < 0 else n; h = np.zeros(p.shape[:2])
        for i in range(p.shape[0]):
            for j in range(p.shape[1]):
                if p[i, j, 2] < von: continue
                t = b.ray_cast(Vector(p[i, j] + n[i, j] * weite), Vector(-n[i, j]), weite + luft)
                if t[0] is not None: h[i, j] = weite - t[3] + luft
        h = nd.maximum_filter(h, 5, mode=('nearest', 'wrap' if rund else 'nearest')); h = nd.gaussian_filter(h, glatt, mode=('nearest', 'wrap' if rund else 'nearest')); p = p + n * h[..., None]
    return p
def mitgehen(p, unter, glatt=4, rund=True):
    """Gewichte der Kleider darunter."""
    d, i = unter[1].query(p.reshape(-1, 3), k=6); w = 1 / (d + .003) ** 2; g = (unter[2][i] * w[..., None]).sum(1) / w.sum(1)[:, None]; g = weich(g.reshape(p.shape[:2] + (17,)), glatt, rund); return g / g.sum(-1, keepdims=True)
def kopfnetz(wer='m'):
    q = mensch.kopfraster(wer); q = np.nan_to_num(q); return q
def koll(wer='m', rest='ruhe'):
    """Körper samt vergrößertem Kopf als Hindernis."""
    k = koerper(wer); q = kopfnetz(wer)[::4, ::4]; v = k[rest]; f = k['flaechen']; r = sn.Raster(q); return np.r_[v, q.reshape(-1, 3)], f + [tuple(i + len(v) for i in g) for g in r.flaechen()]
def drapiert(winkel_, lang, reihen, luft=.006, steil=80, start=.043, wellen=0.0, weiter=0.0, saat=1, wer='m'):
    """Tuch vom Hals aus über die Schultern gelegt: läuft Schritt für Schritt nach außen und so steil hinab, wie es der Körper darunter zulässt. Reihe 0 ist der Saum."""
    from mathutils.bvhtree import BVHTree
    from mathutils import Vector
    k = koerper(wer); b = BVHTree.FromPolygons(k['ruhe'].tolist(), k['flaechen']); g = np.random.default_rng(saat); ph = g.uniform(0, 6.28, 4); C = len(winkel_); ds = lang / (reihen - 1); auf = np.zeros((reihen, C, 3)); w = np.radians(np.linspace(6, steil, 26))
    for j, a in enumerate(winkel_):
        d = np.array([-np.sin(a), np.cos(a)]); z = .610; h = [b.ray_cast(Vector((d[0] * .085, .012 + d[1] * .085, q)), Vector((-d[0], -d[1], 0)), .08) for q in (.594, .600)]; r = max([start - .012] + [np.hypot(x[0][0], x[0][1] - .012) + luft for x in h if x[0] is not None])
        for i in range(reihen):
            auf[i, j] = [d[0] * r, .012 + d[1] * r, z]; wahl = w[0]
            for q in w:
                rr, zz = r + ds * np.cos(q), z - ds * np.sin(q); h = b.ray_cast(Vector((d[0] * rr, .012 + d[1] * rr, .625)), Vector((0, 0, -1)), 1.0)
                if h[0] is not None and h[0][2] + luft > zz: break
                wahl = q
            r += ds * np.cos(wahl); z -= ds * np.sin(wahl)
    auf = nd.gaussian_filter(auf, (3, 2.5, 0), mode='nearest') if winkel_[-1] - winkel_[0] < 6 else weich(auf, (3, 2.5), True); t = np.linspace(0, 1, reihen)[:, None]; e = sum(np.sin(n * winkel_ + ph[i]) / (i + 1) for i, n in enumerate((9, 14, 5, 19))) / 1.6; aussen = norm((auf - [0, .012, 0]) * [1, 1, 0]); auf = auf + (aussen * np.abs(e)[None, :, None] + np.array([0, 0, .6]) * np.maximum(e, 0)[None, :, None]) * (wellen * t ** .8)[..., None]; auf[..., :2] += (auf[..., :2] - [0, .012]) * (weiter * t)[..., None]; auf[..., 2] += .002 + .004 * t; return auf[::-1]
def kragenstueck(name, aussen=.098, wellen=.010, versatz=None, farbe=None, bild=(256, 96), felder=6, spalten=26, borte=.007, web=WEB, start=.043, unter=('kittelkurz', 'aermel'), luft=.0035, **stoff):
    def f():
        p = drapiert(np.linspace(0, 2 * np.pi, 150, endpoint=False), aussen, 64, wellen=wellen, start=start); v, fl = koll(); halt = np.zeros(p.shape[:2]); halt[-3:] = 1; return sn.fallen(sn.Raster(p), v, fl, halt, None, bilder=36, abstand=.0045, **stoff)
    u = unterlage(*unter); p = auflegen(genaeht(name, f).p, u, luft); R, C, _ = p.shape; n = richtungen(p, True); zone = np.zeros((R, C), int); fa = np.ones((R, C, 3)); b = max(2, int(borte / aussen * R))
    if borte: zone[:b] = 1; fa[b:b + 1] *= .7
    if versatz is not None: p = p + n * versatz(p)[..., None]
    if farbe is not None: fa = fa * farbe(p)
    return Stueck(name, p, mitgehen(p, u), aufteilen([0, b, R - 1] if borte else [0, R - 1], felder), spalten, bild, farbe=fa, zone=zone, web=web)
def haube(name, luft=.008, fall=.6, falte=.0022, punkt=.0, kinn=.606, borte=5, bild=(224, 160), web=WEB, saat=51, felder=11, spalten=22, farbe=None, unten=.574, weit=.012, wer='m'):
    """Gugel oder Kettenhaube aus zwei Stücken: Kopf, Nacken und Wangen; dazu das Stück unter dem Kinn (name.a). Bereich 1: Rand um das Gesicht."""
    p = ohrlos(kopfform(wer)); R0, C, _ = p.shape; u = (np.arange(C) / C - .5) * 2; a = abs(u * .62 + u * abs(u) * .38); z = p[..., 2]; m = np.array([0, -.012, 0]); rv = p - m; r = np.hypot(rv[..., 0], rv[..., 1]); hof = np.maximum.accumulate(r[::-1], 0)[::-1]; q = p.copy(); f = np.clip((.715 - z) / .02, 0, 1); rn = r + (hof - r) * fall * f; s = rn / np.maximum(r, 1e-6); q[..., 0] = m[0] + rv[..., 0] * s; q[..., 1] = m[1] + rv[..., 1] * s
    rand = np.interp(a, [0, .16, .235, .275, .30, .318, .335, .36, 1], [.7035, .7005, .690, .668, .640, .618, .598, unten, unten]); R = 130; o = np.zeros((R, C, 3))
    for j in range(C):
        k = int(np.argmax(z[:, j] > rand[j])); t = np.linspace(k, R0 - 1, R); o[:, j] = np.stack([np.interp(t, np.arange(R0), q[:, j, i]) for i in range(3)], -1)
    o = weich(o, (2.0, 2.0), True); n = richtungen(weich(o, 3, True), True); zz = o[..., 2]; w = np.linspace(0, 1, R)[:, None]; hals = stufe(.655, .600, zz); fa = rauschen(R, C, 7, 12, saat) * .6 + np.sin(zz / .0125 * 2 * np.pi + 2.2 * rauschen(R, C, 3, 5, saat + 1)) * .9 * hals * stufe(.25, .45, a)[None]; d = luft * (.45 + .55 * stufe(0, .08, w)) + falte * fa * stufe(0, .10, w) + weit * stufe(.612, unten, zz) * stufe(.30, .42, a)[None]; o = o + n * d[..., None]
    if punkt: g = berg(o[..., 2], .728, .020) * stufe(.72, .98, a)[None]; o[..., 1] += punkt * g; o[..., 2] -= punkt * .35 * g
    zone = np.zeros((R, C), int); vorn = (a < .345)[None]; zone = np.where((np.arange(R)[:, None] < borte) & vorn, 1, 0); f1 = np.ones((R, C, 3)); f1[borte:borte + 1] *= np.where(vorn, .7, 1)[..., None]; o = o + n * (.0014 * zone)[..., None]
    def gew(x): G = np.zeros(x.shape[:2] + (17,)); t = stufe(.578, .630, x[..., 2]); G[..., NR['Head']] = t; G[..., NR['Chest']] = 1 - t; return G
    haupt = Stueck(name, o, gew(o), aufteilen([0, borte, R - 1], felder), spalten, bild, farbe=f1 if farbe is None else f1 * farbe(o), zone=zone, web=web, innen=np.array([0, -.012, .665]))
    # unter dem Kinn
    wahl = np.where(a < .40)[0]; aa = a[wahl]; K = 44; e = np.zeros((K, len(wahl), 3)); ob = np.interp(aa, [0, .10, .20, .30, .40], [kinn, kinn + .002, kinn + .010, kinn + .026, kinn + .040])
    for i, j in enumerate(wahl):
        k = int(np.argmax(z[:, j] > ob[i])); oben = p[k, j]; v = norm((p[int(np.argmax(z[:, j] > .58)), j] - m) * [1, 1, 0]); r0 = np.hypot(*(p[int(np.argmax(z[:, j] > .58)), j] - m)[:2]); fuss = m + v * (r0 + .010 + weit * .6); fuss[2] = unten; t = np.linspace(0, 1, K)[:, None]; e[:, i] = fuss + (oben - fuss) * t; e[:, i] -= norm((oben - m) * [1, 1, 0]) * .008 * np.sin(np.pi * t) * (1 - t)
    e = weich(e, (1.5, 2.5), False); ne = richtungen(e, False); ne = -ne if np.sum(ne * (e - [0, .0, .62])) < 0 else ne; 
    from mathutils.bvhtree import BVHTree
    from mathutils import Vector
    idx = np.arange(R * C).reshape(R, C); wand = BVHTree.FromPolygons(o.reshape(-1, 3).tolist(), np.stack([idx[:-1], np.roll(idx, -1, 1)[:-1], np.roll(idx, -1, 1)[1:], idx[1:]], -1).reshape(-1, 4).tolist())
    for _ in range(2):
        ho = np.zeros(e.shape[:2])
        for i in range(K):
            for j in range(len(wahl)):
                h = wand.ray_cast(Vector(e[i, j] + ne[i, j] * .04), Vector(-ne[i, j]), .043)
                if h[0] is not None: ho[i, j] = .04 - h[3] + .003
        ho = nd.gaussian_filter(nd.maximum_filter(ho, 3), 1.5); e = e + ne * ho[..., None]
    e = weich(e, (1.0, 1.5), False); t = np.linspace(0, 1, K)[:, None]; e = e + ne * (.0030 + falte * .8 * np.sin(e[..., 2] / .0110 * 2 * np.pi + 2 * rauschen(K, len(wahl), 3, 4, saat + 5)) * np.sin(np.pi * t))[..., None]; ez = np.zeros(e.shape[:2], int); ez[-borte:] = 1; return [haupt, Stueck(name + '.a', e, gew(e), 4, 9, (96, 48), rund=False, zone=ez, web=web, innen=np.array([0, -.012, .60]), farbe=None if farbe is None else farbe(e))]
@teil
def kragen(): return kragenstueck('kragen', aussen=.108, wellen=.014)
@teil
def kapuze(): return haube('kapuze', luft=.0095, fall=.75, falte=.0026, punkt=.022)
@teil
def kettenkragen(): return kragenstueck('kettenkragen', aussen=.092, wellen=.006, web=KETTE, borte=0, unter=('rock', 'kettenarm', 'wams', 'wamsarm'), luft=.0025, masse=1.2, biegung=.05)
@teil
def kettenhaube(): return haube('kettenhaube', luft=.0042, fall=.45, falte=.0011, web=KETTE, borte=4, kinn=.609, weit=.008)
@teil
def pelz():
    def zotten(p): s = straehnen(*p.shape[:2], 31, 60, 7); return .005 + .0042 * s
    return kragenstueck('pelz', aussen=.080, wellen=.003, versatz=zotten, farbe=lambda p: (1 + .25 * straehnen(*p.shape[:2], 31, 60, 7))[..., None], borte=0, biegung=3)
@teil
def gugelab():
    """Zurückgeschlagene Kapuze: ein weicher Wulst um den Hals, im Rücken dicker."""
    C, R = 150, 64; a = np.linspace(0, 2 * np.pi, C, endpoint=False); hinten = stufe(-.3, 1, np.cos(a)); t = np.linspace(-1.9, 2.9, R)[:, None]; h = .0085 + .0135 * hinten; ri = .040; z0 = .592 + .006 * hinten; r = ri + h * (1 + np.cos(t)); z = z0 + h * 1.15 * np.sin(t) - .014 * hinten * stufe(.6, 0, np.sin(t) * .5 + .5); fa = rauschen(R, C, 5, 11, 9) * .0030 + .0022 * np.sin(a * 5 + t * 2.2 + 1.5 * np.sin(a * 2)); r = r + fa * np.cos(t); z = z + fa * np.sin(t); p = np.stack([-np.sin(a) * r, .010 + np.cos(a) * r * (1 + .25 * hinten), z], -1); m = np.stack([-np.sin(a) * (ri + h), .010 + np.cos(a) * (ri + h) * (1 + .25 * hinten), z0], -1)[None]; return Stueck('gugelab', p, schwer(p), 8, 22, (192, 64), innen=m, web=WEB)
@teil
def umhang():
    R, C = 150, 130; a = np.linspace(-1.62, 1.62, C)
    def f():
        p = drapiert(a, .625, R, steil=85.5, wellen=.030, weiter=.10, start=.045, saat=5); v, fl = koll(); halt = np.zeros((R, C)); halt[-3:] = 1; l = np.linspace(.625, 0, R); halt[(l > .03) & (l < .085)] = .18; return sn.fallen(sn.Raster(p, rund=False), v, fl, halt, None, bilder=60, abstand=.006, masse=.35, biegung=.8)
    u = unterlage('kittelkurz', 'aermel', 'rock', 'kettenarm'); p = auflegen(genaeht('umhang', f).p, u, .005, rund=False, glatt=(4, 3)); z = p[..., 2]; G = np.zeros((R, C, 17)); k1 = stufe(.52, .43, z); k2 = stufe(.43, .20, z); G = mitgehen(p, u, 5, False) * (1 - k1)[..., None]; G[..., 15] = k1 * (1 - k2); G[..., 16] = k1 * k2; fa = np.ones((R, C, 3)); zone = np.zeros((R, C), int); zone[:4] = 1; zone[:, :3] = 1; zone[:, -3:] = 1; fa[4] *= .7; fa *= (1 - .35 * berg(z, z.min(), .06) * (.7 + .4 * rauschen(R, C, 9, 12, 8)))[..., None]
    return Stueck('umhang', p, G, aufteilen([0, 4, R - 1], 15), [0, 3] + aufteilen([3, C - 4], 18)[1:] + [C - 1], (256, 256), rund=False, farbe=fa, zone=zone, innen=np.array([0, -.02, .35]), web=WEB)

# ---- Helme und Hüte ----------------------------------------------------------------------------------------------------------------------------------
def haubenform(profil, ax=.0445, ay=.0640, cy=-.0145, reihen=110, spalten=170, glatt=1.2):
    """Drehkörper über dem Kopf; profil: (Halbmesser im Verhältnis zum Kopf, Höhe) vom Rand zum Scheitel."""
    q = np.array(profil, float); l = np.r_[0, np.cumsum(np.hypot(np.diff(q[:, 0]) * .055, np.diff(q[:, 1])))]; t = np.linspace(0, l[-1], reihen); r = nd.gaussian_filter1d(np.interp(t, l, q[:, 0]), glatt, mode='nearest'); z = nd.gaussian_filter1d(np.interp(t, l, q[:, 1]), glatt, mode='nearest'); r[-1] = 0; a = np.linspace(0, 2 * np.pi, spalten, endpoint=False); return np.stack([-np.sin(a)[None] * r[:, None] * ax, cy + np.cos(a)[None] * r[:, None] * ay, np.repeat(z[:, None], spalten, 1)], -1), a, z, r
def nieten(a, z, wo, r=.0022):
    """Nietköpfe an den Stellen (Winkel, Höhe)."""
    e = 0
    for wa, wz in wo: d = np.hypot(((a - wa + np.pi) % (2 * np.pi) - np.pi)[None] * .05, z[:, None] - wz); e = e + np.sqrt(np.clip(1 - (d / r) ** 2, 0, 1)) * r * .7
    return e
NEIGUNG = .15   # so steil steigen Hüte und Helme nach vorn an
def geneigt(p, neig=NEIGUNG): p = p.copy(); p[..., 2] -= neig * (p[..., 1] + .0145); return p
def helm(name, profil, versatz=None, farbe=None, zone=None, marken=(), felder=8, spalten=20, bild=(160, 96), maß={}, web=1.0, glanz=None, neig=NEIGUNG, **mehr):
    p, a, z, r = haubenform(profil, **maß); n = richtungen(p, True); R, C, _ = p.shape
    if n[R // 2, 0, 1] < 0: n = -n
    if versatz is not None: p = p + n * versatz(a, z, r)[..., None]
    G = np.zeros((R, C, 17)); G[..., NR['Head']] = 1; zo = np.zeros((R, C), int) if zone is None else zone(a, z, r); fa = np.ones((R, C, 3)) if farbe is None else farbe(a, z, r); return Stueck(name, geneigt(p, neig), G, aufteilen([0, R - 1] + [int(np.argmin(abs(z - m))) for m in marken], felder), spalten, bild, farbe=fa, zone=zo, fein=.0012, weite=.04, web=web, glatt=.15, innen=np.array([0, -.0145, .690]), glanz=None if glanz is None else glanz(a, z, r), **mehr)
def band(x, breit, hoch, rand=.0008): return hoch * stufe(breit + rand, breit - rand, abs(x))
def bogen(a, w): return (a - w + np.pi) % (2 * np.pi) - np.pi
def a_(a): return bogen(a, np.pi)   # 0 = vorn
def leiste(name, linie, breit, dick=.0022, felder=5, bild=(32, 64), farbe=None):
    """Schmaler Streifen entlang einer Linie von oben nach unten (Nasenschutz, Wangenklappe): linie = Punkte, breit = halbe Breite je Punkt, quer zur Blickrichtung."""
    q = np.array(linie, float); R, C = 60, 24; t = np.linspace(0, 1, R); s = np.linspace(0, 1, len(q)); m = np.stack([np.interp(t, s, q[:, i]) for i in range(3)], -1)[::-1]; b = np.interp(t, s, np.broadcast_to(breit, len(q)))[::-1]; laengs = norm(np.gradient(m, axis=0)); aussen = norm((m - [0, -.0145, 0]) * [1, 1, 0]); quer = norm(np.cross(laengs, aussen)); w = np.linspace(0, 2 * np.pi, C, endpoint=False); c, d = np.cos(w), np.sin(w); p = m[:, None] + quer[:, None] * (np.sign(c) * abs(c) ** .5 * b[:, None])[..., None] + aussen[:, None] * (d * dick)[..., None]; G = np.zeros((R, C, 17)); G[..., NR['Head']] = 1; return Stueck(name, geneigt(p), G, felder, 6, bild, fein=.001, weite=.03, web=1.0, glatt=.1)
KUPPEL = [(1.0, .674), (1.03, .686), (1.0, .701), (.92, .717), (.78, .732), (.58, .7445), (.32, .7535), (.10, .7575), (0, .758)]
KEGEL = [(1.0, .674), (1.03, .686), (1.0, .701), (.91, .719), (.74, .738), (.50, .757), (.25, .772), (.07, .780), (0, .7815)]
KREUZ = [0, np.pi / 2, np.pi, -np.pi / 2]
@teil
def nasalhelm():
    v = lambda a, z, r: band(z - .679, .0062, .0014)[:, None] + sum(band(bogen(a, w)[None] * np.maximum(r, .1)[:, None], .13, .0012, .02) for w in KREUZ) + nieten(a, z, [(w, .679) for w in np.linspace(-np.pi, np.pi, 17)[:-1]] + [(w + s, h) for w in KREUZ for h in (.700, .722, .744) for s in (.0,)])
    return [helm('nasalhelm', KEGEL, v, marken=(.6855,)), leiste('nasalhelm.a', [(0, -.0790, .690), (0, -.0865, .676), (0, -.0920, .660), (0, -.0945, .643)], [.0050, .0042, .0046, .0066])]
@teil
def spangenhelm():
    s6 = np.linspace(-np.pi, np.pi, 7)[:-1]; v = lambda a, z, r: band(z - .680, .0072, .0020)[:, None] + sum(band(bogen(a, w)[None] * np.maximum(r, .1)[:, None], .15, .0020, .02) for w in s6) + nieten(a, z, [(w, .680) for w in np.linspace(-np.pi, np.pi, 19)[:-1]] + [(w + d, h) for w in s6 for h in (.697, .714, .730) for d in (-.09, .09)], .0017)
    zone = lambda a, z, r: np.where((abs(z - .680) < .0075)[:, None] | (np.min([abs(bogen(a, w)) for w in s6], 0)[None] * r[:, None] < .16), 1, 0)
    return [helm('spangenhelm', KEGEL, v, zone=zone, marken=(.6878,), spalten=24), leiste('spangenhelm.a', [(.0405, -.040, .682), (.0425, -.045, .655), (.0370, -.052, .632), (.0300, -.060, .618)], [.0135, .0140, .0110, .0050], bild=(48, 64))]
@teil
def eisenhut():
    v = lambda a, z, r: np.where((r < 1.04)[:, None], band(bogen(a, 0)[None] * r[:, None], .05, .0016, .03) + band(bogen(a, np.pi)[None] * r[:, None], .05, .0016, .03), 0) + nieten(a, z, [(w, .7045) for w in np.linspace(-np.pi, np.pi, 13)[:-1]]); return helm('eisenhut', [(1.03, .692), (1.60, .6720), (1.64, .6735), (1.60, .6760), (1.25, .690), (1.07, .698), (1.04, .7035), (1.01, .714), (.92, .729), (.73, .743), (.45, .7545), (.18, .7600), (0, .761)], v, marken=(.6985,), felder=10, spalten=22, bild=(192, 128))
@teil
def topfhelm():
    schlitz = lambda a, z: stufe(.0024, .0014, abs(z[:, None] - .6665)) * stufe(.98, .92, abs(a_(a))[None]) * stufe(.05, .09, abs(a_(a))[None])
    def farbe(a, z, r):
        f = 1 - .93 * schlitz(a, z)
        for i in range(5):
            for j in range(4): d = np.hypot((abs(a_(a)) - .28 - .13 * j)[None] * .052, z[:, None] - .648 + .0085 * i + .004 * (j % 2)); f = f * (1 - .85 * stufe(.0017, .0010, d))
        return f[..., None] * (1 - .25 * berg(z, .686, .0012)[:, None, None]) * np.ones(3)
    v = lambda a, z, r: -.004 * schlitz(a, z) + band(z - .6665, .0062, .0016)[:, None] * stufe(1.15, 1.0, abs(a_(a)))[None] + band(a_(a)[None], .085, .0022, .02) * stufe(.612, .616, z)[:, None] * (r > .9)[:, None] + band(z - .7345, .004, .0012)[:, None] + nieten(a, z, [(w, .7345) for w in np.linspace(-np.pi, np.pi, 17)[:-1]], .0016)
    zone = lambda a, z, r: np.where(((abs(z - .6665) < .0064)[:, None] & (abs(a_(a)) < 1.05)[None]) | ((abs(a_(a)) < .10)[None] & (r > .9)[:, None]), 1, 0)
    return helm('topfhelm', [(.99, .600), (1.03, .604), (1.06, .640), (1.07, .690), (1.04, .722), (.98, .740), (.92, .748), (.55, .7545), (0, .7565)], v, farbe, zone, marken=(.6602, .6728), felder=10, spalten=24, bild=(224, 144), maß=dict(ax=.0480, ay=.0730, cy=-.0205), neig=0)
@teil
def lederkappe():
    s6 = np.linspace(-np.pi, np.pi, 7)[:-1]; naht = lambda a, r: sum(np.exp(-(bogen(a, w)[None] * np.maximum(r, .12)[:, None] / .035) ** 2) for w in s6); return helm('lederkappe', [(1.02, .673), (1.05, .683), (1.03, .699), (.95, .716), (.80, .732), (.58, .7445), (.30, .7530), (.08, .7560), (0, .7565)], lambda a, z, r: band(z - .678, .0058, .0014)[:, None] - .0012 * naht(a, r) + .0008 * rauschen(len(z), len(a), 6, 9, 4), lambda a, z, r: (1 - .35 * naht(a, r).clip(0, 1))[..., None] * np.ones(3), lambda a, z, r: np.where((abs(z - .678) < .0062)[:, None] & np.ones(len(a), bool)[None], 1, 0), marken=(.6842,))
@teil
def filzhut(): return helm('filzhut', [(1.05, .692), (1.20, .690), (1.30, .699), (1.24, .7065), (1.08, .704), (1.05, .714), (1.0, .732), (.88, .748), (.62, .7585), (.3, .7615), (0, .7605)], lambda a, z, r: .0030 * rauschen(len(z), len(a), 3, 5, 14), marken=(.704,), web=WEB)
@teil
def strohhut(): return helm('strohhut', [(1.05, .695), (2.0, .679), (2.06, .6805), (2.0, .6825), (1.5, .692), (1.10, .700), (1.05, .706), (1.02, .728), (.88, .7425), (.55, .7485), (0, .7495)], lambda a, z, r: .0010 * np.sin(np.cumsum(np.r_[0, np.hypot(np.diff(r) * .055, np.diff(z))]) / .0042 * 2 * np.pi)[:, None] + .0022 * rauschen(len(z), len(a), 2, 7, 15), lambda a, z, r: (1 + .10 * np.sin(np.cumsum(np.r_[0, np.hypot(np.diff(r) * .055, np.diff(z))]) / .0042 * 2 * np.pi))[:, None, None] * (1 + .12 * rauschen(len(z), len(a), 30, 60, 16))[..., None] * np.ones(3), lambda a, z, r: np.where(((r < 1.09) & (z > .700) & (z < .7125))[:, None] & np.ones(len(a), bool)[None], 1, 0), marken=(.7005, .7125), felder=10, spalten=24, bild=(192, 128))
@teil
def turban():
    def v(a, z, r): u = a[None] * 1.5 / np.pi + (z[:, None] - .69) / .022; return .0052 * (np.sqrt(abs(np.sin(np.pi * (u + .35 * np.sin(a)[None])))) - .7) * stufe(.748, .738, z)[:, None] + .0012 * rauschen(len(z), len(a), 6, 12, 19)
    return helm('turban', [(1.04, .686), (1.22, .692), (1.38, .706), (1.40, .720), (1.28, .735), (1.05, .746), (.8, .751), (.45, .757), (0, .759)], v, web=WEB, felder=9, spalten=24, bild=(192, 128))
@teil
def boerk():
    """Hohe Filzhaube der Janitscharen: steigt auf und fällt im Nacken herab."""
    R, C = 130, 120; w = np.linspace(0, 2 * np.pi, C, endpoint=False); t = np.linspace(0, 1, R); knoten = np.array([(0, -.0145, .688), (0, -.0150, .715), (0, -.0110, .752), (0, .0060, .786), (0, .0360, .790), (0, .0600, .757), (0, .0680, .705), (0, .0700, .650), (0, .0700, .615)]); s = np.linspace(0, 1, len(knoten)); m = np.stack([nd.gaussian_filter1d(np.interp(t, s, knoten[:, i]), 5, mode='nearest') for i in range(3)], -1); lang = norm(np.gradient(m, axis=0)); quer = np.array([1.0, 0, 0]); hoch = norm(np.cross(lang, quer)); hx = np.interp(t, [0, .2, .4, .55, .8, 1], [.0455, .0450, .0420, .0410, .0430, .0440]); hy = np.interp(t, [0, .2, .4, .55, .8, .985, 1], [.0650, .0600, .0330, .0140, .0085, .0080, .002]); p = m[:, None] + (np.cos(w)[None] * hx[:, None])[..., None] * quer + (np.sin(w)[None] * hy[:, None])[..., None] * hoch[:, None]; n = richtungen(p, True); p = p + n * (.0018 * rauschen(R, C, 7, 7, 22))[..., None] * stufe(.1, .25, t)[:, None, None]; zone = np.zeros((R, C), int); zone[:20] = 1; G = np.zeros((R, C, 17)); G[..., NR['Head']] = 1; fa = np.ones((R, C, 3)); fa[20:21] *= .6; return Stueck('boerk', geneigt(p, .10), G, aufteilen([0, 20, R - 1], 13), 14, (128, 192), farbe=fa, zone=zone, web=WEB)
@teil
def pelzmuetze():
    """Spitze Filzmütze mit breitem Pelzrand (Bereich 1)."""
    zotte = lambda a, z: (straehnen(len(z), len(a), 61, 70, 4)); rand = lambda z: stufe(.7125, .7085, z)[:, None]
    return helm('pelzmuetze', [(1.00, .676), (1.22, .674), (1.40, .682), (1.44, .694), (1.36, .706), (1.12, .712), (1.02, .720), (.86, .742), (.60, .765), (.32, .785), (.10, .797), (0, .799)], lambda a, z, r: rand(z) * (.0040 * zotte(a, z) + .001) + (1 - rand(z)) * .0020 * rauschen(len(z), len(a), 4, 7, 63), lambda a, z, r: (1 + .22 * rand(z) * zotte(a, z) - .35 * berg(z, .7120, .0012)[:, None])[..., None] * np.ones(3), lambda a, z, r: np.where((z < .7105)[:, None] & np.ones(len(a), bool)[None], 1, 0), marken=(.7105,), felder=11, spalten=22, bild=(192, 128), web=WEB)
@teil
def fellweste():
    """Zottiges Fell ohne Ärmel, in der Taille gegürtet."""
    def zotten(p, z): R, C = p.shape[:2]; return .0045 + .0050 * straehnen(R, C, 71, 46, 12) + .0020 * rauschen(R, C, 26, 60, 73)
    r, g = genaeht('kittelkurz', lambda: sn.gewand(koerper(), saum=.185, weite=1.25, bausch=.018, bilder=50)); return rumpf('fellweste', r, g, felder=14, borte=0, kragen=0, versatz=zotten, farbe=lambda p, z: (1 + .30 * straehnen(*p.shape[:2], 71, 46, 12))[..., None] * np.ones(3), dick=.004, web=1.0, schmutz=.2)
@teil
def bundhaube(): return schopf('bundhaube', dicke=.0042, tiefe=.0011, saat=41, rand=lambda a: np.interp(a, [0, .16, .24, .29, .36, .45, .56, .7, 1], [.7025, .7000, .688, .662, .634, .624, .618, .610, .604]), farbe=1.0, mat='tuch')
@teil
def kopftuch(): return schopf('kopftuch', wer='f', dicke=.0075, tiefe=.0024, saat=43, rand=lambda a: np.interp(a, [0, .16, .24, .29, .36, .45, .56, .7, 1], [.6985, .6970, .688, .668, .642, .626, .614, .600, .592]), farbe=1.0, mat='tuch', felder=10)

# ---- Weitere Köpfe, Haare, Bärte -----------------------------------------------------------------------------------------------------------------------
KOPF1 = dict(nase=1.35, kiefer=.4, wange=-.3, stirn=.9, alter=.8); KOPF2 = dict(nase=1.1, kiefer=1.3, wange=.5, stirn=1.0, breit=1.05, alter=.35); KOPF3 = dict(nase=1.5, kiefer=-.4, wange=-1.2, stirn=.7, breit=.97, alter=1.5)
@teil
def kopf1(): return kopf('kopf1', stoppel=.8, iris=(.26, .32, .42), braue=.36, rot=.9, **KOPF1)
@teil
def kopf2(): return kopf('kopf2', stoppel=.55, iris=(.20, .15, .12), braue=.30, **KOPF2)
@teil
def kopf3(): return kopf('kopf3', stoppel=.5, iris=(.34, .42, .52), braue=.62, rot=.8, **KOPF3)
@teil
def kopf5(): return kopf('kopf5', wer='f', iris=(.24, .28, .24), braue=.42, rot=.8)
@teil
def haar1(): return schopf('haar1', dicke=.0075, laenge=lambda a: np.interp(a, [0, .27, .33, .40, .6, 1], [0, .0, .034, .050, .040, .034]), tiefe=.0020, saat=8, felder=12, bild=(192, 160))
@teil
def haar2(): return schopf('haar2', dicke=.0088, tiefe=.0014, saat=12, rand=lambda a: np.interp(a, [0, .16, .24, .30, .40, .47, .56, .7, 1], [.6890, .6885, .6860, .678, .668, .662, .655, .650, .646]))
@teil
def tonsur():
    s = schopf('tonsur', dicke=.0070, tiefe=.0014, saat=17, felder=10); z = s.p[..., 2]; k = stufe(.7055, .7085, z); mitte = np.array([0, -.012, .66]); r = s.p - mitte; s.p = mitte + r * (1 - k * .0090 / np.linalg.norm(r, axis=-1))[..., None]; s.farbe = np.clip(s.farbe, .3, 2); s.zone = np.where(z > .7070, 1, 0); s.farbe = np.where((s.zone == 1)[..., None], 1.0, s.farbe); j = int(np.argmax(z.mean(1) > .7070)); s.reihen = np.asarray(sorted(set(s.reihen) | {j})); return s
@teil
def haarkranz():
    """Halbglatze: nur an den Seiten und im Nacken."""
    s = schopf('haarkranz', dicke=.0060, tiefe=.0015, saat=19, felder=10, rand=lambda a: np.interp(a, [0, .20, .27, .32, .40, .47, .56, .7, 1], [.712, .712, .705, .676, .668, .664, .640, .622, .614])); z = s.p[..., 2]; k = stufe(.690, .696, z); mitte = np.array([0, -.012, .66]); r = s.p - mitte; s.p = mitte + r * (1 - k * .0085 / np.linalg.norm(r, axis=-1))[..., None]; s.zone = np.where(z > .6935, 1, 0); s.farbe = np.where((s.zone == 1)[..., None], 1.0, s.farbe); j = int(np.argmax(z.mean(1) > .6935)); s.reihen = np.asarray(sorted(set(s.reihen) | {j})); return s
@teil
def zopf(): return schopf('zopf', wer='f', dicke=.0070, tiefe=.0016, saat=23, laenge=lambda a: np.interp(a, [0, .27, .33, .40, .55, .8, 1], [0, .0, .020, .048, .060, .075, .085]), felder=12, bild=(192, 160))
def bart(name, lang=.010, dicke=.0055, saat=5, tiefe=.0013, wer='m', schmal=1.0, bild=(160, 128), felder=9, spalten=15, **form):
    """Bart als Schale über Wangen und Kinn; lang: so weit hängt er unter das Kinn."""
    p = kopfform(wer, **form); R0, C, _ = p.shape; u = (np.arange(C) / C - .5) * 2; a = u * .62 + u * abs(u) * .38; wahl = np.where(abs(a) < .355 * schmal)[0]; p, a = p[:, wahl], abs(a[wahl]); n = richtungen(weich(p, 2, False), False); C = len(wahl); z = p[..., 2]; oben = np.interp(a, [0, .035, .075, .11, .17, .24, .30, .355], [.6420, .6425, .6400, .6335, .6330, .6390, .6500, .6620]); unten = np.interp(a, [0, .10, .17, .24, .30, .355], [.6030, .6030, .6060, .6130, .6230, .6400]); R = 70; o = np.zeros((R, C, 3)); m = np.zeros((R, C, 3))
    for j in range(C):
        i0, i1 = np.argmax(z[:, j] > unten[j]), np.argmax(z[:, j] > oben[j]); t = np.linspace(i0, i1, R)
        for i in range(3): o[:, j, i] = np.interp(t, np.arange(R0), p[:, j, i]); m[:, j, i] = np.interp(t, np.arange(R0), n[:, j, i])
    t = np.linspace(0, 1, R)[:, None]; s = straehnen(R, C, saat, 34, 4); rand = stufe(1.0, .90, t) * stufe(.355 * schmal, .335 * schmal, a)[None]; mitte = berg(a, 0, .13)[None]; p = o + norm(m) * ((dicke * (.7 + .5 * mitte) + tiefe * s) * rand - .0012 * (1 - rand))[..., None]; k = 26; aus = []
    for i in range(k, 0, -1): q = i / k; f = p[0] + np.outer(lang * (.10 + .90 * mitte[0]) * q * (1 + .14 * s[0]), [0, -.10, -1]); zug = (q ** 1.8 * .75 * mitte[0] ** .5)[:, None]; f = f + (np.array([0, -.064, .600 - lang]) - f) * zug; aus.append(f)
    p = np.concatenate([np.array(aus), p]); s = np.concatenate([straehnen(R + k, C, saat, 34, 4)[:k], s]); R = len(p); fa = np.repeat((.96 + .11 * s)[..., None], 3, -1); x, zz = abs(p[..., 0]), p[..., 2]; mund = berg(zz, MERK[wer]['mund'][1] - .0004, .0011) * stufe(.0150, .0125, x) * (p[..., 1] < -.05); fa *= (1 - .6 * mund)[..., None]; G = np.zeros((R, C, 17)); G[..., NR['Head']] = 1; g = stufe(.600, .575, zz) * .5; G[..., NR['Head']] = 1 - g; G[..., NR['Chest']] = g; return Stueck(name, p, G, felder, spalten, bild, rund=False, farbe=np.clip(fa * 1.1, .25, 2), glatt=.2, fein=.0016, weite=.03, schatten=.55, innen=np.array([0, 0, .655]))
@teil
def bart0(): return bart('bart0')
@teil
def bart1(): return bart('bart1', lang=.002, dicke=.0026, tiefe=.0008, saat=9)
@teil
def bart2(): return bart('bart2', lang=.034, dicke=.0075, tiefe=.0016, saat=13, felder=11, bild=(160, 160))
@teil
def schnurrbart():
    """Voller Schnurrbart: in der Mitte gescheitelt, die Enden laufen spitz hinab."""
    t = np.linspace(-1, 1, 72); x = t * .0215; m = np.stack([x, -.0872 + .85 * abs(x) ** 1.25 + .0008 * berg(t, 0, .1), .6365 + .0012 * berg(abs(t), .25, .2) - .0125 * abs(t) ** 2.0], -1); w = np.linspace(0, 2 * np.pi, 28, endpoint=False); r = .0033 * np.clip(1 - abs(t) ** 1.7, 0, 1) ** .75 * (1 - .30 * berg(t, 0, .07)) + .0003; lang = norm(np.gradient(m, axis=0)); vor = np.array([0, -1.0, 0]); q = norm(vor - lang * (lang @ vor)[:, None]); h = np.cross(lang, q); s = straehnen(28, 72, 27, 5, 9).T; p = m[:, None] + (np.cos(w)[None] * (r[:, None] * .75 + .0007 * s))[..., None] * q[:, None] + (np.sin(w)[None] * (r[:, None] * 1.2 + .0007 * s))[..., None] * h[:, None]; G = np.zeros((72, 28, 17)); G[..., NR['Head']] = 1; return Stueck('schnurrbart', p, G, 10, 7, (48, 80), farbe=np.repeat((.9 + .25 * s)[..., None], 3, -1), fein=.0010, weite=.02)

# ---- Rüstung ------------------------------------------------------------------------------------------------------------------------------------------
def schale(name, versatz, unten=.285, oben=.578, luft=.0225, zone=None, farbe=None, felder=13, spalten=24, bild=(224, 192), kragen=(.050, .056), loch=.045, marken=(), web=1.0, taille=.0, **mehr):
    """Feste Schale um den Rumpf, ohne Stoffsimulation: für Lamellen und Platten; Bereich 3 = Armloch."""
    k = koerper(); C = 170; zs = np.linspace(unten, .515, 90); ringe = []
    for z in zs: u, _ = sn.huelle(k, max(z, .30), C, luft * (1 - .25 * berg(z, .36, .05)), sn.RUMPF, 5); m = u.mean(0); w = 1 + max(0, .335 - z) * 1.25 - taille * berg(z, .372, .045); ringe.append(np.c_[m + (u - m) * w, np.full(C, z)])
    u = ringe[-1]; m = np.array([0, .012]); ha = np.arctan2(u[:, 1] - m[1], u[:, 0]); hals = np.c_[np.cos(ha) * kragen[0], m[1] + np.sin(ha) * kragen[1]]
    for i in range(1, 27): t = i / 26; ringe.append(np.c_[u[:, :2] * (1 - t) + hals * t, np.full(C, .515 + (oben + .012 - .515) * np.sin(t * np.pi / 2))])
    p = np.array(ringe); p = weich(p, (2, 1), True); R = len(p); z = p[..., 2]; a, e = ziel('Arm', 1, 0), ziel('Fore', 1, 0); q = p * 1.0; q[..., 0] = abs(q[..., 0]); d, _ = sn.strecke(q, a + (.0, .006, -.004), e); arm = (d < loch) & (q[..., 0] > .060); n = richtungen(p, True); p = p + n * versatz(p, winkel(p))[..., None]; zo = np.zeros((R, C), int) if zone is None else zone(p, winkel(p)); zo = np.where(arm, 3, zo); f = np.ones((R, C, 3)) if farbe is None else farbe(p, winkel(p)); f = np.where((nd.binary_dilation(arm, iterations=1) & ~arm)[..., None], f * .5, f); G = np.zeros((R, C, 17)); br = stufe(.35, .46, z); un = z < GURT; G[..., NR['Hips']] = 1 - br; G[..., NR['Chest']] = br; t = stufe(.335, .20, z) * .7 * stufe(0, .034, abs(p[..., 0])) * un; G *= (1 - t)[..., None]; G[..., NR['LegL']] = t * (p[..., 0] > 0); G[..., NR['LegR']] = t * (p[..., 0] <= 0); return Stueck(name, p, G, aufteilen([0, R - 1] + [int(np.argmin(abs(z.mean(1) - m))) for m in marken], felder), spalten, bild, farbe=f, zone=zo, fein=.0014, weite=.05, web=web, **mehr)
def schuppen(p, w, hoch=.0165, zahl=44, dick=.0042):
    """Reihen kleiner Platten, jede überlappt die untere; Reihen versetzt."""
    z = p[..., 2]; q = z / hoch; i = np.floor(q); f = q - i; s = (np.arange(p.shape[1]) / p.shape[1] * zahl)[None] + .5 * (i % 2); g = abs((s % 1) - .5) * 2; bogenrand = f + .35 * g ** 3; return dick * (1 - np.clip(f, 0, 1)) * (bogenrand < 1.25) - .0016 * stufe(.82, 1, g) , np.clip(f, 0, 1), g
@teil
def lamellen():
    def farbe(p, w): _, f, g = schuppen(p, w); return ((1 - .55 * stufe(.86, 1, f)) * (1 - .40 * stufe(.84, 1, g)) * (1 - .55 * (np.hypot((g - .0) * .5, (f - .62) * 1.6) < .10)))[..., None] * np.ones(3)
    return schale('lamellen', lambda p, w: schuppen(p, w)[0], unten=.215, farbe=farbe, zone=lambda p, w: np.where((p[..., 2] < .226) | (p[..., 2] > .572), 1, np.where(abs(p[..., 2] - .372) < .008, 2, 0)), marken=(.226, .364, .380, .572), felder=15)
@teil
def brustpanzer():
    def v(p, w): z = p[..., 2]; grat = .0060 * np.exp(-(abs(w) / .16) ** 1.3) * berg(z, .455, .075); stufen = sum(.0040 * np.clip(1 - (z - u) / .024, 0, 1) * (z >= u) for u in (.215, .239, .263, .287, .311)); return .004 + grat + .005 * berg(z, .47, .05) * berg(w, 0, .9) + np.where(z < .335, stufen, 0) - .0020 * berg(z, .336, .002)
    return schale('brustpanzer', v, unten=.215, farbe=lambda p, w: (1 - .5 * sum(berg(p[..., 2], u, .0011) for u in (.239, .263, .287, .311, .3355)))[..., None] * np.ones(3), zone=lambda p, w: np.where((abs(p[..., 2] - .352) < .008), 2, np.where(p[..., 2] > .574, 1, 0)), marken=(.344, .360, .574), taille=.10, felder=15)
@teil
def lederharnisch():
    def v(p, w): z = p[..., 2]; streifen = abs(((np.arange(p.shape[1]) / p.shape[1] * 26) % 1)[None] - .5) * 2; unten_ = z < .335; return np.where(unten_, .0038 - .0040 * stufe(.80, .98, streifen), .0030) + .0025 * berg(z, .47, .05) * berg(w, 0, .9)
    def f(p, w): z = p[..., 2]; streifen = abs(((np.arange(p.shape[1]) / p.shape[1] * 26) % 1)[None] - .5) * 2; return (np.where(z < .335, 1 - .6 * stufe(.82, .98, streifen), 1) * (1 - .35 * berg(z, .452, .0016) - .35 * berg(z, .520, .0016)))[..., None] * np.ones(3)
    return schale('lederharnisch', v, unten=.225, farbe=f, zone=lambda p, w: np.where(abs(p[..., 2] - .352) < .010, 2, np.where(p[..., 2] > .574, 1, 0)), marken=(.342, .362, .574))
def ring(name, r, nur, versatz, farbe=None, felder=6, spalten=12, bild=(64, 64), zone=None, **mehr): return glied(name, r, nur, felder=felder, spalten=spalten, bild=bild, borte=0, versatz=versatz, farbe=farbe, zone=zone, web=1.0, glatt=.1, **mehr)
def stufig(p, l, zahl, dick, luft, um=False): f = l / l[-1] * zahl; return (luft + dick * ((f % 1) if um else 1 - (f % 1)))[:, None] * np.ones((1, p.shape[1]))
def fuge(p, l, zahl): f = l / l[-1] * zahl; return (1 - .5 * np.exp(-(np.minimum(f % 1, 1 - f % 1) / .05) ** 2))[:, None, None] * np.ones((1, p.shape[1], 3))
@teil
def schulter():
    s = ring('schulter', sn.aermel(koerper(), von=-.10, bis=.235, reihen=60, nackt=True), ARM, lambda p, l: stufig(p, l, 4, .0040, .0105) + .004 * stufe(.6, 1, l / l[-1])[:, None], lambda p, l: fuge(p, l, 4), felder=8, spalten=14, bild=(96, 80)); b = np.linspace(.22, .80, len(s.p))[:, None]; s.knochen = s.knochen * (1 - b[..., None]); s.knochen[..., NR['Chest']] += b; return s
@teil
def armschiene(): return ring('armschiene', sn.aermel(koerper(), von=.60, bis=.99, reihen=60, nackt=True), ARM, lambda p, l: (.0048 + .0030 * stufe(.86, 1, l / l[-1]) + .0022 * stufe(.10, .0, l / l[-1]))[:, None] * np.ones((1, p.shape[1])), zone=lambda l: np.repeat(np.where((l / l[-1] > .90) | (l / l[-1] < .09), 1, 0)[:, None], 64, 1))
@teil
def beinschiene(): return ring('beinschiene', sn.bein(koerper(), von=.50, bis=.985, reihen=80, nackt=True), BEIN, lambda p, l: (.0060 + .0050 * berg(l / l[-1], .90, .05) + .0020 * stufe(.08, 0, l / l[-1]))[:, None] + .0024 * np.exp(-(abs(winkel(p)) / .25) ** 1.4), lambda p, l: (1 - .45 * berg(l / l[-1], .81, .012) - .4 * berg(l / l[-1], .985, .012))[:, None, None] * np.ones((1, p.shape[1], 3)), felder=8, bild=(80, 96))
@teil
def stulpe(): return ring('stulpe', sn.aermel(koerper(), von=.80, bis=1.03, reihen=50, nackt=True), ARM, lambda p, l: (.0040 + .0085 * stufe(.35, 1, l / l[-1]))[:, None] * np.ones((1, p.shape[1])), felder=5, bild=(64, 48))

# ---- Zusammensetzen --------------------------------------------------------------------------------------------------------------------------------
def naehen(name):
    o = f'{LAGER}/{name}.stueck'; t = time.time(); r = TEILE[name](); r = r if isinstance(r, list) else [r]
    for s in r:
        if s.bild is not None: s.fertig(); s.knochen = s.knochen if callable(s.knochen) else np.asarray(s.knochen, 'float32'); s.verdecker = None
    os.makedirs(LAGER, exist_ok=True); pickle.dump(r, open(o, 'wb')); print(f'{name}: {len(r)} Stück, {time.time() - t:.0f} s', flush=True)
if __name__ == '__main__':
    wahl = [a for a in sys.argv[1:] if a in TEILE]
    if '--eins' in sys.argv: [naehen(a) for a in wahl]; sys.exit()
    fehlt = wahl or [n for n in TEILE if not os.path.exists(f'{LAGER}/{n}.stueck')]; os.makedirs(LAGER, exist_ok=True); laeuft = []; warten = list(fehlt)
    while warten or laeuft:   # drei Näherinnen gleichzeitig
        while warten and len(laeuft) < 3: n = warten.pop(0); laeuft.append((n, subprocess.Popen([sys.executable, '-W', 'ignore', __file__, '--eins', n], stdout=open(f'{LAGER}/{n}.log', 'w'), stderr=subprocess.STDOUT)))
        for n, q in laeuft[:]:
            if q.poll() is not None: laeuft.remove((n, q)); text = open(f'{LAGER}/{n}.log').read().strip().splitlines(); print(text[-1] if q.returncode == 0 and text else f'FEHLER {n}:\n' + '\n'.join(text[-6:]), flush=True)
        time.sleep(.2)
    alle = [s for n in TEILE if os.path.exists(f'{LAGER}/{n}.stueck') for s in pickle.load(open(f'{LAGER}/{n}.stueck', 'rb'))]; relief.schreiben('leute', alle)
