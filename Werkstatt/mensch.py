"""
Körpervorlagen: bringt die Grundkörper der „Human Base Meshes“ (Blender Studio, CC0) auf die Gelenke der Spielfiguren.
Alle Maße in Feldern des Spiels, Achsen wie in Blender: x zur linken Hand der Figur, −y nach vorn, z nach oben. Der Boden liegt bei z = −0,086.
„ruhe“ ist die Lage, in der das Spiel Knochen und Netz verbindet (Arme hängen), „probe“ die Haltung, in der die Schneiderei Stoffe fallen lässt (Arme abgespreizt).
"""
import os, sys, zipfile, io
import numpy as np
import bpy
from mathutils import Matrix, Vector
import quellen

HBM = 'https://download.blender.org/demo/asset-bundles/human-base-meshes/human-base-meshes-bundle-v1.4.1.zip'
KNOCHEN = ['Hips', 'Chest', 'Head', 'ArmR', 'ForeR', 'HandR', 'ArmL', 'ForeL', 'HandL', 'LegR', 'ShinR', 'FootR', 'LegL', 'ShinL', 'FootL']
NR = {n: i for i, n in enumerate(KNOCHEN)}
# Gelenke des Spiels (rechts = +x im Spiel = −x in Blender); siehe Models.Joints in src/Art/Natural.cs
ZIEL = dict(Hips=(0, 0, .33), Chest=(0, 0, .40), Head=(0, 0, .593), Arm=(.094, 0, .553), Fore=(.1072, 0, .413), Hand=(.1130, 0, .278), Leg=(.048, 0, .31), Shin=(.0502, 0, .125), Foot=(.0517, 0, -.05))
# dieselben Gelenke in den Vorlagen (Meter)
QUELLE = dict(
    m=dict(Hips=(0, .0, .93), Chest=(0, .0, 1.05), Head=(0, .0, 1.435), Arm=(.190, .020, 1.345), Fore=(.292, .008, 1.085), Hand=(.372, -.066, .865), Leg=(.092, -.005, .875), Shin=(.146, .010, .470), Foot=(.176, .055, .085), Tip=(.420, -.115, .700), Top=(0, -.02, 1.69), Toe=(.200, -.080, .02)),
    f=dict(Hips=(0, .0, .92), Chest=(0, .0, 1.03), Head=(0, .0, 1.395), Arm=(.160, .015, 1.310), Fore=(.236, .022, 1.065), Hand=(.318, -.020, .860), Leg=(.082, -.005, .860), Shin=(.112, .008, .465), Foot=(.124, .045, .085), Tip=(.405, -.075, .700), Top=(0, -.02, 1.645), Toe=(.145, -.080, .02)))

def bundle():
    ort = f'{quellen.LAGER}/hbm'; pfad = f'{ort}/human_base_meshes_bundle.blend'
    if not os.path.exists(pfad):
        os.makedirs(ort, exist_ok=True); z = zipfile.ZipFile(io.BytesIO(quellen.hole(HBM, 600))); n = next(n for n in z.namelist() if n.endswith('.blend') and '__MACOSX' not in n); open(pfad, 'wb').write(z.read(n))
    return pfad

def leer(): bpy.ops.wm.read_factory_settings(use_empty=True)
def lade(*namen):
    with bpy.data.libraries.load(bundle()) as (a, b): b.objects = list(namen)
    for o in b.objects: bpy.context.collection.objects.link(o); o.parent = None; o.matrix_world = Matrix.Identity(4)
    bpy.context.view_layer.update(); return b.objects

def punkte(m): c = np.zeros(len(m.vertices) * 3); m.vertices.foreach_get('co', c); return c.reshape(-1, 3)
def netz(name, p, flaechen):
    m = bpy.data.meshes.new(name); m.from_pydata([tuple(map(float, q)) for q in p], [], [tuple(int(i) for i in f) for f in flaechen]); m.update(); o = bpy.data.objects.new(name, m); bpy.context.collection.objects.link(o); return o
def flaechen(m): return [tuple(f.vertices) for f in m.polygons]

def _dreh(a, b):
    """Drehung, die die Richtung a auf b legt."""
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); v = np.cross(a, b); c = a @ b; k = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + k + k @ k / (1 + c)

def ziel(art, seite, arm=0.0, bein=0.0):
    """Gelenk des Spiels in Blender-Achsen; arm und bein: um so viel Grad abgespreizt."""
    x, y, z = ZIEL[art]; p = np.array([x, y, z], float)
    def kippen(p, um, grad): w = np.radians(grad); d = p - um; return um + np.array([d[0] * np.cos(w) - d[2] * np.sin(w), d[1], d[0] * np.sin(w) + d[2] * np.cos(w)])
    if art in ('Fore', 'Hand'): p = kippen(p, np.array(ZIEL['Arm']), arm)
    if art in ('Shin', 'Foot'): p = kippen(p, np.array(ZIEL['Leg']), bein)
    return p * [seite, 1, 1]

def koerper(wer='m', breit=1.0, tief=1.0, glied=1.0):
    """Liefert dict mit ruhe, probe (n, 3), flaechen, gewicht (n, 15) des Grundkörpers."""
    lager = f'{quellen.LAGER}/koerper-{wer}-{breit}-{tief}-{glied}.npz'
    if os.path.exists(lager): d = np.load(lager, allow_pickle=True); return {k: d[k] for k in d.files} | {'flaechen': [tuple(f) for f in d['flaechen']]}
    leer(); o, = lade('GEO-body_male_realistic' if wer == 'm' else 'GEO-body_female_realistic'); o.modifiers.clear(); q = QUELLE[wer]
    # Gewichte aus der Wärmeausbreitung von Blender
    arm = bpy.data.armatures.new('a'); ao = bpy.data.objects.new('a', arm); bpy.context.collection.objects.link(ao); bpy.context.view_layer.objects.active = ao; bpy.ops.object.mode_set(mode='EDIT')
    def bone(n, a, b): e = arm.edit_bones.new(n); e.head = a; e.tail = b
    s_ = lambda n, s: tuple(np.array(q[n]) * [s, 1, 1]); bone('Hips', q['Hips'], q['Chest']); bone('Chest', q['Chest'], q['Head']); bone('Head', q['Head'], q['Top'])
    for t, s in (('R', -1), ('L', 1)):
        for a, b in (('Arm', 'Fore'), ('Fore', 'Hand'), ('Hand', 'Tip'), ('Leg', 'Shin'), ('Shin', 'Foot'), ('Foot', 'Toe')): bone(a + t, s_(a, s), s_(b, s))
    bpy.ops.object.mode_set(mode='OBJECT'); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); ao.select_set(True); bpy.context.view_layer.objects.active = ao; ao.scale = o.scale = (10, 10, 10); bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    if len(o.vertex_groups) == 0 or not any(v.groups for v in o.data.vertices): raise RuntimeError('Wärmeausbreitung fand keine Lösung')
    p = punkte(o.data); g = np.zeros((len(p), 15)); namen = {v.index: NR[v.name] for v in o.vertex_groups}
    for i, v in enumerate(o.data.vertices):
        for e in v.groups: g[i, namen[e.group]] = e.weight
    g /= np.maximum(g.sum(1, keepdims=True), 1e-9)
    # Knochen für Knochen in die Maße des Spiels: längs nach der Gelenklänge gestreckt, quer mit festem Maß
    mass = .488
    def lage(armw, beinw):
        aus = np.zeros_like(p)
        for n in KNOCHEN:
            seite = -1 if n.endswith('R') else 1; art = n[:-1] if n[:-1] in ZIEL and n not in ('Hips', 'Chest', 'Head') else n; s0 = np.array(q[art]) * [seite, 1, 1]; t0 = ziel(art, seite, armw, beinw)
            if art in ('Hips', 'Chest', 'Head'):
                nach = {'Hips': 'Chest', 'Chest': 'Head'}.get(art); hoch = (ZIEL[nach][2] - ZIEL[art][2]) / (q[nach][2] - q[art][2]) if nach else mass; k = np.array([mass * (breit if art != 'Head' else 1), mass * (tief if art != 'Head' else 1), hoch]); r = (p - s0) * k + t0
                if art == 'Head': r = (p - s0) * mass * 1.0 + t0
            else:
                nach = {'Arm': 'Fore', 'Fore': 'Hand', 'Leg': 'Shin', 'Shin': 'Foot'}.get(art)
                if nach: s1 = np.array(q[nach]) * [seite, 1, 1]; t1 = ziel(nach, seite, armw, beinw)
                else: s1 = np.array(q['Tip' if art == 'Hand' else 'Toe']) * [seite, 1, 1]; t1 = t0 + (ziel('Hand', seite, armw, beinw) - ziel('Fore', seite, armw, beinw) if art == 'Hand' else (s1 - s0) * [.6, 1, 1])
                a, b = s1 - s0, t1 - t0; la = np.linalg.norm(a); e = a / la; laengs = np.linalg.norm(b) / la if nach else mass; d = p - s0; h = d @ e; quer = d - h[:, None] * e; r = (quer * mass * glied + (h * laengs)[:, None] * e) @ _dreh(a, b).T + t0
            aus += g[:, [NR[n]]] * r
        return aus
    r = dict(ruhe=lage(0, 0), probe=lage(24, 6), gewicht=g, flaechen=np.array(flaechen(o.data), dtype=object)); np.savez(lager, **r); return r | {'flaechen': flaechen(o.data)}

def kopfraster(wer='m', reihen=256, spalten=256, gross=1.08, stufe=2):
    """Kopf und Hals als Raster: Strahlen von außen auf die Mittelachse. Spalte 0 liegt hinten, die Mitte vorn; Reihen von unten nach oben. Gibt (p, winkel, höhe) in Maßen des Spiels zurück."""
    lager = f'{quellen.LAGER}/kopf-{wer}-{reihen}-{spalten}-{gross}-{stufe}.npy'
    if os.path.exists(lager): return np.load(lager)
    from mathutils.bvhtree import BVHTree
    leer(); o, = lade('GEO-body_male_realistic' if wer == 'm' else 'GEO-body_female_realistic'); m = o.modifiers[0]; m.levels = stufe; dg = bpy.context.evaluated_depsgraph_get(); m = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); p = punkte(m); q = QUELLE[wer]; oben = p[:, 2] > q['Head'][2] - .16; f = [g for g in flaechen(m) if all(oben[i] for i in g)]; b = BVHTree.FromPolygons([tuple(map(float, x)) for x in p], f)
    kopf = p[(p[:, 2] > q['Head'][2] + .06) & (abs(p[:, 0]) < .12)]; top = kopf[:, 2].max(); vorn, hinten = kopf[:, 1].min(), kopf[:, 1].max(); mitte = np.array([0, (vorn + hinten) / 2 + .012, top - .098]); aus = np.zeros((reihen, spalten, 3))
    fuss = q['Head'][2] - .075; hals = p[(abs(p[:, 2] - q['Head'][2]) < .01) & (abs(p[:, 0]) < .07)]; halsy = (hals[:, 1].min() + hals[:, 1].max()) / 2
    for i in range(reihen):
        t = i / (reihen - 1); s = t * 1.45   # bis 1 senkrechte Achse, danach Halbkugel
        for j in range(spalten):
            u = (j / spalten - .5) * 2; a = np.pi * (u * .62 + u * abs(u) * .38); rx, ry = np.sin(a), -np.cos(a)   # u = 0 blickt nach vorn (-y), u > 0 zur linken Hand (+x)
            if s < 1: z = fuss + (mitte[2] - fuss) * s; k = min(1, max(0, (z - q['Head'][2]) / .06)); z0 = np.array([0, halsy + (mitte[1] - halsy) * k, z]); d = np.array([rx, ry, 0.0])
            else: w = (s - 1) / .45 * np.pi / 2; z0 = mitte; d = np.array([rx * np.cos(w), ry * np.cos(w), np.sin(w)])
            h = b.ray_cast(Vector(z0 + d * .3), Vector(-d), .32); aus[i, j] = h[0] if h[0] else (np.nan,) * 3
    r = (aus - np.array(q['Head'])) * .488 * gross + ZIEL['Head']; np.save(lager, r); return r

if __name__ == '__main__':
    for w in ('m', 'f'):
        k = koerper(w); print(w, len(k['ruhe']), 'Ecken', np.round(k['ruhe'].min(0), 3), np.round(k['ruhe'].max(0), 3), np.round(k['probe'].min(0), 3), np.round(k['probe'].max(0), 3), 'ohne Gewicht', int((k['gewicht'].sum(1) < .5).sum()))
