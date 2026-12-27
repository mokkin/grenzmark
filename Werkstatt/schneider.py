"""
Schneiderei: lässt Stoff über den Körper fallen und liefert feine Netze mit echtem Faltenwurf.
Jedes Stück ist ein Schlauch oder Bogen mit rechteckigem Raster (Reihen von unten nach oben, Spalten rundherum); so passen grobes Netz, Bildlage und Neigungskarte ohne Umweg zueinander.
"""
import numpy as np, bpy
from scipy import ndimage as nd
import mensch

class Raster:
    """Punkte (reihen, spalten, 3); rund = Spalten schließen sich."""
    def __init__(s, p, rund=True, da=None): s.p = np.asarray(p, float); s.rund = rund; s.da = np.ones(s.p.shape[:2], bool) if da is None else da
    def flaechen(s):
        r, c, _ = s.p.shape; f = []; n = c if s.rund else c - 1; i = np.arange(r * c).reshape(r, c)
        for a in range(r - 1):
            for b in range(n):
                d = (b + 1) % c
                if s.da[a, b] and s.da[a, d] and s.da[a + 1, b] and s.da[a + 1, d]: f.append((i[a, b], i[a, d], i[a + 1, d], i[a + 1, b]))
        return f

def huelle(koerper, z, spalten, luft, teile, glatt=2.0):
    """Umriss des Körpers in der Höhe z, von oben gesehen, als konvexe Hülle mit etwas Luft; teile = Gewichtsspalten, die mitzählen. Beginnt hinten (y > 0) und läuft über −x nach vorn."""
    p, g = koerper['probe'], koerper['gewicht'][:, teile].sum(1); s = p[(abs(p[:, 2] - z) < .012) & (g > .5)]; w = np.linspace(0, 2 * np.pi, 180, endpoint=False); d = np.stack([-np.sin(w), np.cos(w)], 1); h = (s[:, :2] @ d.T).max(0) + luft
    # Stützfunktion -> Radius der Hülle
    dh = (np.roll(h, -1) - np.roll(h, 1)) / (2 * (w[1] - w[0])); t = np.stack([-np.cos(w), -np.sin(w)], 1); k = d * h[:, None] + t * dh[:, None]; k = nd.gaussian_filter1d(k, glatt, axis=0, mode='wrap')
    l = np.r_[0, np.cumsum(np.linalg.norm(np.diff(np.r_[k, k[:1]], axis=0), axis=1))]; q = np.linspace(0, l[-1], spalten, endpoint=False); kk = np.r_[k, k[:1]]; return np.stack([np.interp(q, l, kk[:, 0]), np.interp(q, l, kk[:, 1])], 1), l[-1]

def fallen(raster, koerper_p, koerper_f, halt=None, ziel=None, bilder=70, masse=.25, biegung=.4, zug=12, schrumpf=0.0, abstand=.004, wind=0.0, dichte=0.0, selbst=False, reibung=12, sicht=None):
    """Simuliert das Raster als Tuch über dem Körper. halt: (r, c) von 0 bis 1 = festgesteckt; ziel: Punkte, zu denen Festgestecktes in der ersten Hälfte wandert. Maßstab: eine Figur ist hier 1,75 m groß."""
    M = 2.12; mensch.leer(); sc = bpy.context.scene; sc.frame_start = 1; sc.frame_end = bilder; sc.gravity = (0, 0, -9.81)
    k = mensch.netz('koerper', koerper_p * M, koerper_f); k.modifiers.new('c', 'COLLISION'); k.collision.thickness_outer = abstand * M; k.collision.cloth_friction = reibung; k.collision.damping = .6
    r, c, _ = raster.p.shape; o = mensch.netz('stoff', raster.p.reshape(-1, 3) * M, raster.flaechen()); mo = o.modifiers.new('t', 'CLOTH'); s = mo.settings; s.quality = 7; s.mass = masse; s.tension_stiffness = s.compression_stiffness = zug; s.shear_stiffness = zug * .4; s.bending_stiffness = biegung; s.tension_damping = s.compression_damping = 5; s.shear_damping = 5; s.bending_damping = .5; s.air_damping = 1.2; s.shrink_min = schrumpf
    mo.collision_settings.distance_min = .003; mo.collision_settings.collision_quality = 3; mo.collision_settings.use_self_collision = selbst; mo.collision_settings.self_distance_min = .003
    if halt is not None:
        v = o.vertex_groups.new(name='halt'); h = np.asarray(halt).reshape(-1)
        for i in np.where(h > 0)[0]: v.add([int(i)], float(h[i]), 'REPLACE')
        s.vertex_group_mass = 'halt'; s.pin_stiffness = 50
        if ziel is not None:
            o.shape_key_add(name='Basis'); b = o.shape_key_add(name='ziel'); b.data.foreach_set('co', (np.asarray(ziel).reshape(-1, 3) * M).ravel()); b.value = 0; b.keyframe_insert('value', frame=1); b.value = 1; b.keyframe_insert('value', frame=bilder // 2)
    mo.point_cache.frame_start = 1; mo.point_cache.frame_end = bilder
    for f in range(1, bilder + 1): sc.frame_set(f)
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); p = mensch.punkte(e.data) / M; return Raster(p.reshape(r, c, 3), raster.rund, raster.da)

# ---- Schnitte ---------------------------------------------------------------------------------------------------------------------------
from mensch import NR
RUMPF = [NR[n] for n in ('Hips', 'Chest', 'LegR', 'LegL', 'ShinR', 'ShinL')]
GURT = .352
def strecke(p, a, b): d = b - a; t = np.clip(((p - a) @ d) / (d @ d), 0, 1); return np.linalg.norm(p - (a + t[..., None] * d), axis=-1), t

def gewand(koerper, saum=.13, weite=1.5, luft=.014, gurt=True, bausch=.012, spalten=168, dicht=.0036, kragen=(.040, .044), loch=.034, bilder=60, schlitz=0.0, **stoff):
    """Kittel, Rock oder Robe: Schlauch vom Saum bis zum Hals mit Armlöchern; gurt rafft die Taille. weite: Weite des Rocks je Höhe. Gibt das Raster und die Reihen des Gürtels zurück."""
    k = koerper; oben = .515; zs = np.linspace(saum, oben, int((oben - saum + bausch) / dicht)); ringe = []
    fuss = max(.31, saum)
    for z in zs:
        if z > GURT: u, _ = huelle(k, z, spalten, luft + .010 * np.clip((.47 - z) / .08, 0, 1), RUMPF)
        else:
            u, _ = huelle(k, max(z, .30), spalten, luft + .010, RUMPF); w = 1 + (GURT - z) * weite; m = u.mean(0); u = m + (u - m) * w
        ringe.append(np.c_[u, np.full(spalten, z)])
    # Schulterkappe: vom weitesten Ring über die Schultern zum Hals
    u = ringe[-1]; m = np.array([0, .012]); n = 30; ha = np.arctan2(u[:, 1] - m[1], u[:, 0]); hals = np.c_[np.cos(ha) * kragen[0], m[1] + np.sin(ha) * kragen[1]]
    for i in range(1, n + 1): t = i / n; b = np.sin(t * np.pi / 2); xy = u[:, :2] * (1 - t) + hals * t; hoch = oben + (.603 - oben) * b; ringe.append(np.c_[xy, np.full(spalten, hoch)])
    p = np.array(ringe); a, e = mensch.ziel('Arm', 1, 24), mensch.ziel('Fore', 1, 24); a = a + (0, .006, 0); q = p * [1, 1, 1]; q[..., 0] = abs(q[..., 0]); d, t = strecke(q, a, e); da = ~((d < loch) & (q[..., 0] > .062)); da = nd.binary_opening(da, iterations=1, border_value=1)
    if schlitz: da[:int((schlitz - saum) / dicht), :2] = False; da[:int((schlitz - saum) / dicht), spalten // 2:spalten // 2 + 2] = False
    halt = np.zeros(p.shape[:2]); ziel = p.copy(); halt[-2:] = 1; reihen = []
    if gurt:
        g, _ = huelle(k, GURT, spalten, .005, RUMPF)
        for i in range(len(zs)):
            if abs(zs[i] - GURT) < .011: halt[i] = 1; ziel[i, :, :2] = g; ziel[i, :, 2] = zs[i] - bausch * .3; reihen.append(i)
            elif zs[i] > GURT and bausch: pass
        # Überlänge über dem Gürtel: die Kappe beginnt höher und sackt ab
        if bausch: p[reihen[-1] + 1:, :, 2] += bausch; ziel[reihen[-1] + 1:, :, 2] += bausch * .2
    r = fallen(Raster(p, da=da), k['probe'], k['flaechen'], halt, ziel, bilder, **stoff); return r, reihen

def aermel(koerper, seite=1, von=.0, bis=1.0, luft=.010, enden=(.013, .006), spalten=64, reihen=110, bilder=36, stau=1.14, nackt=False, **stoff):
    """Ärmel als Schlauch um den Arm: von/bis entlang Schulter–Ellbogen–Handgelenk (0 bis 1), stau = Überlänge, die sich zu Falten staucht."""
    k = koerper; s, e, h = (mensch.ziel(n, seite, 24) for n in ('Arm', 'Fore', 'Hand')); arme = [NR[a + ('L' if seite > 0 else 'R')] for a in ('Arm', 'Fore', 'Hand')]; pr = k['probe'][k['gewicht'][:, arme].sum(1) > .35]
    # die Achse folgt der Mitte des Arms
    def achse(t): l1, l2 = np.linalg.norm(e - s), np.linalg.norm(h - e); x = t * (l1 + l2); return s + (e - s) * x / l1 if x < l1 else e + (h - e) * (x - l1) / l2
    ts = np.linspace(bis, von, reihen); d = (h - s) / np.linalg.norm(h - s); q1 = np.cross(d, [0, 1, 0]); q1 /= np.linalg.norm(q1); q2 = np.cross(q1, d); w = np.linspace(0, 2 * np.pi, spalten, endpoint=False); ringe = []; mitten = []
    for t in ts:
        a = achse(t); n = pr[abs((pr - a) @ d) < .010]; m = a + (((n - a) @ q1).min() + ((n - a) @ q1).max()) / 2 * q1 + (((n - a) @ q2).min() + ((n - a) @ q2).max()) / 2 * q2; rr = np.array([((n - m) @ (np.cos(b) * q1 + np.sin(b) * q2)).max() for b in w]); mitten.append((m, rr))
    mm = nd.gaussian_filter1d(np.array([m for m, _ in mitten]), 3, axis=0); rr = nd.gaussian_filter(np.array([r for _, r in mitten]), (3, 3), mode=('nearest', 'wrap'))
    glied = Raster([mm[i] + np.outer(np.cos(w) * rr[i], q1) + np.outer(np.sin(w) * rr[i], q2) for i in range(len(ts))])
    if nackt: return glied
    for i, t in enumerate(ts): f = (ts[0] - t) / max(1e-6, ts[0] - ts[-1]); l = enden[1] + (enden[0] - enden[1]) * f + luft * np.sin(f * np.pi) * .6; ringe.append(mm[i] + np.outer(np.cos(w) * (rr[i] + l), q1) + np.outer(np.sin(w) * (rr[i] + l), q2))
    p = np.array(ringe); halt = np.zeros(p.shape[:2]); halt[:2] = 1; halt[-3:] = 1; return fallen(Raster(p), glied.p.reshape(-1, 3), glied.flaechen(), halt, None, bilder, schrumpf=1 - stau, **stoff)

def bein(koerper, seite=1, von=.0, bis=1.0, luft=.006, enden=(.010, .004), stau=1.10, spalten=64, reihen=120, bilder=36, nackt=False, **stoff):
    """Hosenbein vom Schritt (0) bis zum Knöchel (1)."""
    k = koerper; s, e, h = (mensch.ziel(n, seite, 0, 6) for n in ('Leg', 'Shin', 'Foot')); s = s + (0, 0, .02); b = [NR[a + ('L' if seite > 0 else 'R')] for a in ('Leg', 'Shin', 'Foot')]; pr = k['probe'][k['gewicht'][:, b].sum(1) > .3]; ts = np.linspace(bis, von, reihen); w = np.linspace(0, 2 * np.pi, spalten, endpoint=False); mitten = []
    for t in ts:
        z = h[2] + .012 + (s[2] - h[2]) * (1 - t); n = pr[(abs(pr[:, 2] - z) < .010) & (pr[:, 0] * seite > .002)]; m = np.array([(n[:, 0].min() + n[:, 0].max()) / 2, (n[:, 1].min() + n[:, 1].max()) / 2, z]); mitten.append((m, np.array([((n - m)[:, :2] @ [np.cos(a), np.sin(a)]).max() for a in w])))
    mm = nd.gaussian_filter1d(np.array([m for m, _ in mitten]), 3, axis=0); rr = nd.gaussian_filter(np.array([r for _, r in mitten]), (3, 3), mode=('nearest', 'wrap')); p = []; glied = Raster([mm[i] + np.c_[np.cos(w) * rr[i], np.sin(w) * rr[i], np.zeros(spalten)] for i in range(reihen)])
    if nackt: return glied
    for i in range(reihen): f = i / (reihen - 1); l = enden[1] + (enden[0] - enden[1]) * f + luft * np.sin(f * np.pi) * .6; p.append(mm[i] + np.c_[np.cos(w) * (rr[i] + l), np.sin(w) * (rr[i] + l), np.zeros(spalten)])
    p = np.array(p); halt = np.zeros(p.shape[:2]); halt[:2] = 1; halt[-3:] = 1; return fallen(Raster(p), glied.p.reshape(-1, 3), glied.flaechen(), halt, None, bilder, schrumpf=1 - stau, **stoff)
