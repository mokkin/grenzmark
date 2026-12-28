"""
Setzt aus einzelnen Blatt-, Nadel- und Halmaufnahmen (CC0) ganze Zweige, Kräuter und Grasbüschel zusammen und zeichnet sie mit Blender als Kacheln
für die Laubkarten des Spiels. Je Lage 1024 × 1024 Bildpunkte: <nr>-<name>.farbe (Farbe im Verhältnis zur mittleren) und .form (Neigung, Deckkraft).
Aufruf: python pflanzen.py [name…]
"""
import math, os, sys, tempfile
import bpy, numpy as np
from PIL import Image
from scipy import ndimage as nd
import quellen as q

N = 1024; ZIEL = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'stoffe'); rnd = np.random.default_rng(5)
def zuf(a, b): return float(rnd.uniform(a, b))
def einheit(v): return v / max(1e-9, np.linalg.norm(v))

class Vorlage:
    """Eine Aufnahme mit mehreren Blättern: Ausschnitte in Bildkoordinaten (0 bis 1, v nach oben) und wo der Stiel sitzt."""
    alle = {}
    def __init__(s, name, stiel='u', kaesten=None, teil='', wahl=None, hell=1.0, satt=1.0, ton=(1, 1, 1), weg=(), mind=.05):
        k = q.ambientcg(name) if name[0].isupper() else q.blattwerk(name, teil); s.name = name; s.stiel = stiel
        f = np.asarray(Image.open(k['farbe']).convert('RGB').resize((2048, 2048)), np.float32) / 255; m = np.asarray(Image.open(k['deckung']).convert('L').resize((2048, 2048)), np.float32) / 255
        if kaesten is None:
            l, _ = nd.label(m > .4); kaesten = [(b[1].start / 2048, 1 - b[0].stop / 2048, b[1].stop / 2048, 1 - b[0].start / 2048) for b in nd.find_objects(l) if max(b[0].stop - b[0].start, b[1].stop - b[1].start) > 2048 * mind]
        if len(weg):   # Fremdes, das in die Ausschnitte ragt
            l, _ = nd.label(m > .4); teile = [i + 1 for i, b in enumerate(nd.find_objects(l)) if max(b[0].stop - b[0].start, b[1].stop - b[1].start) > 100]
            for i in weg: m = np.where(nd.binary_dilation(l == teile[i], iterations=4), 0, m)
        l, _ = nd.label(m > .4); duenn = [i + 1 for i, b in enumerate(nd.find_objects(l)) if min(b[0].stop - b[0].start, b[1].stop - b[1].start) < 16]; m = np.where(nd.binary_dilation(np.isin(l, duenn), iterations=2), 0, m)
        s.kaesten = [kaesten[i] for i in wahl] if wahl else kaesten
        f = np.where(f <= .04045, f / 12.92, ((f + .055) / 1.055) ** 2.4); g = f.mean(-1, keepdims=True); f = np.clip((g + (f - g) * satt) * hell * np.array(ton, np.float32), 0, 1)
        # Farbe über den Rand hinausziehen, damit kein Hintergrund durchschimmert
        weit = nd.distance_transform_edt(m < .6, return_distances=False, return_indices=True); f = f[weit[0], weit[1]]
        n = np.asarray(Image.open(k['form']).convert('RGB').resize((2048, 2048)), np.float32) / 255
        def bild(a, b): i = bpy.data.images.new(name + b, 2048, 2048, alpha=True, float_buffer=True); i.colorspace_settings.name = 'Non-Color'; i.pixels.foreach_set(a[::-1].ravel()); i.pack(); return i
        s.farbe = bild(np.dstack([f, m]).astype(np.float32), '-f'); s.form = bild(np.dstack([n, np.ones_like(m)]).astype(np.float32), '-n'); s.stoff = s.mach()
    def mach(s):
        """Zwei Stoffe: beleuchtet für die Farbe, leuchtend mit der Neigung zur Kamera hin."""
        r = []
        for art in ('farbe', 'form'):
            m = bpy.data.materials.new(s.name + art); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); L = t.links.new; k = lambda n, **w: (lambda x: ([setattr(x, a, b) for a, b in w.items()], x)[1])(t.nodes.new(n))
            f = k('ShaderNodeTexImage', image=s.farbe); aus = k('ShaderNodeOutputMaterial'); mix = k('ShaderNodeMixShader'); durch = k('ShaderNodeBsdfTransparent'); L(f.outputs['Alpha'], mix.inputs[0]); L(durch.outputs[0], mix.inputs[1])
            if art == 'farbe':
                ton = k('ShaderNodeAttribute', attribute_name='ton'); mal = k('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY'); mal.inputs['Factor'].default_value = 1; L(f.outputs['Color'], mal.inputs['A']); L(ton.outputs['Color'], mal.inputs['B'])
                b = k('ShaderNodeBsdfDiffuse'); L(mal.outputs['Result'], b.inputs['Color']); L(b.outputs[0], mix.inputs[2])
            else:
                n = k('ShaderNodeTexImage', image=s.form); nm = k('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value = .8; L(n.outputs['Color'], nm.inputs['Color']); geo = k('ShaderNodeNewGeometry')
                # Rückseiten zur Kamera drehen
                v = k('ShaderNodeVectorTransform', vector_type='NORMAL', convert_from='WORLD', convert_to='CAMERA'); L(nm.outputs[0], v.inputs[0]); mu = k('ShaderNodeVectorMath', operation='MULTIPLY_ADD'); mu.inputs[1].default_value = (.5, .5, -.5); mu.inputs[2].default_value = (.5, .5, .5); L(v.outputs[0], mu.inputs[0])
                e = k('ShaderNodeEmission'); L(mu.outputs[0], e.inputs['Color']); L(e.outputs[0], mix.inputs[2])
            L(mix.outputs[0], aus.inputs[0]); r.append(m)
        return r

class Stiel:
    """Einfarbiger Stoff für Äste und Stängel."""
    def __init__(s, farbe):
        s.stoff = []
        for art in ('farbe', 'form'):
            m = bpy.data.materials.new('stiel' + art); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); L = t.links.new; aus = t.nodes.new('ShaderNodeOutputMaterial')
            if art == 'farbe': b = t.nodes.new('ShaderNodeBsdfDiffuse'); b.inputs['Color'].default_value = (*farbe, 1); L(b.outputs[0], aus.inputs[0])
            else:
                geo = t.nodes.new('ShaderNodeNewGeometry'); v = t.nodes.new('ShaderNodeVectorTransform'); v.vector_type = 'NORMAL'; v.convert_from = 'WORLD'; v.convert_to = 'CAMERA'; L(geo.outputs['Normal'], v.inputs[0])
                mu = t.nodes.new('ShaderNodeVectorMath'); mu.operation = 'MULTIPLY_ADD'; mu.inputs[1].default_value = (.5, .5, -.5); mu.inputs[2].default_value = (.5, .5, .5); L(v.outputs[0], mu.inputs[0]); e = t.nodes.new('ShaderNodeEmission'); L(mu.outputs[0], e.inputs['Color']); L(e.outputs[0], aus.inputs[0])
            s.stoff.append(m)

class Netz:
    """Sammelt Blätter und Stiele für eine Kachel."""
    def __init__(s): s.v, s.f, s.uv, s.m, s.ton, s.stoffe = [], [], [], [], [], []
    def nr(s, stoff):
        if stoff not in s.stoffe: s.stoffe.append(stoff)
        return s.stoffe.index(stoff)
    def gitter(s, p, uv, stoff, ton=(1, 1, 1)):
        """p und uv als Felder [längs, quer]."""
        a, b = p.shape[:2]; o = len(s.v); s.v += [tuple(x) for x in p.reshape(-1, 3)]; m = s.nr(stoff)
        for i in range(a - 1):
            for j in range(b - 1):
                e = [(i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)]; s.f.append([o + x * b + y for x, y in e]); s.uv += [tuple(uv[x, y]) for x, y in e]; s.m.append(m); s.ton += [(*ton, 1)] * 4
    def blatt(s, vor, i, fuss, dir, oben, laenge, biegung=0.5, falz=0.12, ton=(1, 1, 1), breit=1.0, dreh=0.0, stufen=5):
        """Ein Blatt aus der Vorlage: vom Fuß in Richtung dir, Oberseite nach oben; es biegt sich über seine Länge nach unten."""
        x0, y0, x1, y1 = vor.kaesten[i % len(vor.kaesten)]; w, h = x1 - x0, y1 - y0
        if vor.stiel in 'lr': w, h = h, w
        d = einheit(np.asarray(dir, float)); o = np.asarray(oben, float); o = einheit(o - d * (o @ d)); quer = np.cross(d, o)
        if dreh: quer, o = quer * math.cos(dreh) + o * math.sin(dreh), o * math.cos(dreh) - quer * math.sin(dreh)
        b = laenge * w / h * breit; t = np.linspace(0, 1, stufen); wink = biegung * t; dt = laenge / (stufen - 1); mitte = [np.asarray(fuss, float)]
        for k in range(1, stufen): a = (wink[k] + wink[k - 1]) / 2; mitte.append(mitte[-1] + (d * math.cos(a) - o * math.sin(a)) * dt)
        p = np.zeros((stufen, 3, 3)); uv = np.zeros((stufen, 3, 2))
        for k in range(stufen):
            hoch = o * math.cos(wink[k]) + d * math.sin(wink[k])
            for j, e in enumerate((-1, 0, 1)):
                p[k, j] = mitte[k] + quer * (e * b / 2) + hoch * (falz * b * abs(e))
                u, v = (e + 1) / 2, t[k]; uv[k, j] = {'u': (x0 + u * (x1 - x0), y0 + v * (y1 - y0)), 'o': (x1 - u * (x1 - x0), y1 - v * (y1 - y0)), 'r': (x1 - v * (x1 - x0), y0 + u * (y1 - y0)), 'l': (x0 + v * (x1 - x0), y1 - u * (y1 - y0))}[vor.stiel]
        s.gitter(p, uv, vor, ton); return mitte[-1]
    def rohr(s, punkte, r0, r1, stoff, ecken=6):
        punkte = [np.asarray(p, float) for p in punkte]; n = len(punkte); p = np.zeros((n, ecken + 1, 3))
        for k in range(n):
            t = einheit(punkte[min(n - 1, k + 1)] - punkte[max(0, k - 1)]); a = einheit(np.cross(t, (0, 0, 1) if abs(t[2]) < .9 else (1, 0, 0))); b = np.cross(t, a); r = r0 + (r1 - r0) * k / (n - 1)
            for j in range(ecken + 1): w = 2 * math.pi * j / ecken; p[k, j] = punkte[k] + (a * math.cos(w) + b * math.sin(w)) * r
        s.gitter(p, np.zeros((n, ecken + 1, 2)), stoff)

def szene():
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; sc.render.engine = 'CYCLES'; c = sc.cycles; c.device = 'CPU'; c.max_bounces = 1; c.diffuse_bounces = 1; c.transparent_max_bounces = 48; c.use_denoising = False; c.pixel_filter_type = 'BLACKMAN_HARRIS'; c.filter_width = 1.2
    sc.render.threads_mode = 'FIXED'; sc.render.threads = int(os.environ.get('KERNE', 4)); sc.render.film_transparent = True; sc.view_settings.view_transform = 'Raw'; sc.render.image_settings.file_format = 'OPEN_EXR'; sc.render.image_settings.color_depth = '32'; sc.render.image_settings.color_mode = 'RGBA'
    w = bpy.data.worlds.new('Welt'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1)
    k = bpy.data.cameras.new('Kamera'); k.type = 'ORTHO'; o = bpy.data.objects.new('Kamera', k); sc.collection.objects.link(o); sc.camera = o; o.location = (0, 0, 20); k.clip_end = 60; return sc

def kachel(sc, netz, hoch, breit, px, py, proben=40, hub=0.0):
    """Zeichnet, was zwischen ±breit/2 und ±hoch/2 (um hub nach oben versetzt) liegt; gibt Farbe (geradezu), Neigung und Deckkraft."""
    sc.camera.location = (0, hub, 20)
    me = bpy.data.meshes.new('n'); me.from_pydata(netz.v, [], netz.f); uv = me.uv_layers.new(name='uv'); uv.data.foreach_set('uv', np.asarray(netz.uv, np.float32).ravel()); ton = me.color_attributes.new('ton', 'FLOAT_COLOR', 'CORNER'); ton.data.foreach_set('color', np.asarray(netz.ton, np.float32).ravel())
    ob = bpy.data.objects.new('n', me); sc.collection.objects.link(ob); me.polygons.foreach_set('use_smooth', np.ones(len(netz.f), bool)); r = []; sc.camera.data.ortho_scale = max(hoch, breit); sc.render.resolution_x, sc.render.resolution_y = px, py; pfad = tempfile.mktemp('.exr')
    for art in (0, 1):
        me.materials.clear(); [me.materials.append(x.stoff[art]) for x in netz.stoffe]; me.polygons.foreach_set('material_index', np.asarray(netz.m, np.int32)); me.update(); sc.cycles.samples = proben if art == 0 else 24; sc.render.filepath = pfad; bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(pfad); a = np.zeros(px * py * 4, np.float32); im.pixels.foreach_get(a); r.append(a.reshape(py, px, 4)[::-1].copy()); bpy.data.images.remove(im); os.remove(pfad)
    bpy.data.objects.remove(ob); bpy.data.meshes.remove(me); d = r[0][..., 3]; w = np.maximum(d, 1e-4)[..., None]; f = r[0][..., :3] / w; n = r[1][..., :3] / np.maximum(r[1][..., 3:], 1e-4) * 2 - 1; hinten = n[..., 2] < 0; n[hinten] *= -1
    return f, n, d

def schreibe(nr, name, teile, mittel=None):
    """teile: (x, y, Farbe, Neigung, Deckkraft) in Bildpunkten."""
    f = np.zeros((N, N, 3), np.float32); n = np.zeros((N, N, 3), np.float32); d = np.zeros((N, N), np.float32)
    for x, y, a, b, c in teile: h, w = c.shape; f[y:y + h, x:x + w] = a; n[y:y + h, x:x + w] = b; d[y:y + h, x:x + w] = c
    voll = d > .5; m = f[voll].mean(0) if mittel is None else np.asarray(mittel, np.float32); weit = nd.distance_transform_edt(~voll, return_distances=False, return_indices=True); f = f[weit[0], weit[1]]; n = n[weit[0], weit[1]]; g = np.clip(np.sqrt(np.clip(f / m, 0, 4) / 4), 0, 1); weich = nd.gaussian_filter((~voll).astype(np.float32), 6)[..., None]; g = g * (1 - weich) + .5 * weich * 1.0
    n = n / np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-4); b = lambda v: np.clip(v * 255 + .5, 0, 255).astype(np.uint8)
    Image.fromarray(b(g)).save(f'{ZIEL}/{nr:02}-{name}.farbe', 'WEBP', quality=86, method=6); Image.fromarray(np.vstack([b(n[..., 0] * .5 + .5), b(n[..., 1] * .5 + .5), b(d)])).save(f'{ZIEL}/{nr:02}-{name}.form', 'WEBP', quality=84, method=6)
    print(f'{nr} {name:9} {(os.path.getsize(f"{ZIEL}/{nr:02}-{name}.farbe") + os.path.getsize(f"{ZIEL}/{nr:02}-{name}.form")) // 1024:5} KB  mittlere Farbe linear ({m[0]:.3f}, {m[1]:.3f}, {m[2]:.3f})  gedeckt {voll.mean():.2f}', flush=True)

# ---------------------------------------------------------------- Zweige
def bogen(a, ziel, hub=0.0, n=8, wirr=0.0):
    """Leicht gekrümmter Weg von a nach ziel."""
    a, z = np.asarray(a, float), np.asarray(ziel, float); quer = np.cross(einheit(z - a), (0, 0, 1)); w = zuf(-wirr, wirr); return [a + (z - a) * t + quer * (w * math.sin(t * math.pi)) + np.array((0, 0, hub * math.sin(t * math.pi))) for t in np.linspace(0, 1, n)]
def entlang(weg, t): x = t * (len(weg) - 1); i = min(len(weg) - 2, int(x)); return weg[i] + (weg[i + 1] - weg[i]) * (x - i), einheit(weg[i + 1] - weg[i])
def spross(netz, vor, weg, r, stiel, laub, abstand, winkel, streu, ton, ende=1, hang=0.0):
    """Blätter wechselständig an einem Zweig, eins oder mehrere an der Spitze."""
    netz.rohr(weg, r, r * .35, stiel); lang = sum(np.linalg.norm(b - a) for a, b in zip(weg, weg[1:])); n = max(2, int(lang / abstand))
    for i in range(n + ende):
        t = min(1, (i + .6) / n); p, d = entlang(weg, t); seite = (1 if i % 2 else -1) if i < n else zuf(-.5, .5); w = math.radians(winkel) * seite * (1 - .45 * t) + zuf(-streu, streu); quer = einheit(np.cross(d, (0, 0, 1))); ri = d * math.cos(w) + quer * math.sin(w) + np.array((0, 0, zuf(-.35, .35) - hang)); l = laub * zuf(.72, 1.12) * (1 - .25 * abs(t - .45)); h = zuf(.72, 1.18); fb = (ton[0] * h * zuf(.92, 1.1), ton[1] * h, ton[2] * h * zuf(.8, 1.1))
        netz.blatt(vor, int(rnd.integers(0, 99)), p, ri, np.array((zuf(-.45, .45), zuf(-.45, .45), 1)), l, zuf(.15, .75), zuf(.02, .16), fb, dreh=zuf(-.35, .35))

def laubwolke(vor, stiel, laub, ballen=11, dicht=1.0, breit=.92, ton=(1, 1, 1), hang=0.0, locker=.0):
    """
    Großer belaubter Ast in der Aufsicht, wie ihn ein Baum im Kleinen trägt: viele Laubballen aus lauter kleinen Blättern in verschiedener Höhe, dazwischen dunkle
    Tiefe und Lücken, der Umriss zerrissen. Aus der Ferne bleiben so Licht und Schatten der Ballen übrig statt eines einzigen glatten Lappens.
    """
    k = Netz(); achse = bogen((zuf(-.05, .05), -1.0, -.45), (zuf(-.12, .12), .45, -.12), .05, 10, .10); k.rohr(achse, .026, .008, stiel); mitten = []
    for versuch in range(4000):
        if len(mitten) >= ballen: break
        y = zuf(-.72, 1.02); rand = breit * math.sqrt(max(0, 1 - ((y - .12) / 1.0) ** 2)) * zuf(.35, 1.0); x = zuf(-rand, rand); r = zuf(.19, .33) * (1.12 - .25 * abs(x))
        if abs(x) + r < 1.10 and -.90 < y - r and y + r < 1.28 and all(math.hypot(x - a, y - b) > (r + c) * .72 for a, b, _, c in mitten): mitten.append((x, y, zuf(-.18, .22) + .16 * (1 - math.hypot(x, y - .1)), r))
    def blatt(p, ri, oben, tief):
        h = zuf(.78, 1.22) * (.20 + .90 * tief); f = (ton[0] * h * zuf(.92, 1.12) * (.92 + .14 * tief), ton[1] * h, ton[2] * h * zuf(.85, 1.1) * (1.10 - .16 * tief)); k.blatt(vor, int(rnd.integers(0, 99)), p, ri, oben, laub * zuf(.72, 1.18), zuf(.1, .8), zuf(.02, .2), f, dreh=zuf(-.5, .5), stufen=3)
    # Untere, dunkle Schicht: schließt die Mitte, nicht den Rand
    for i in range(int(230 * dicht * (.10 / laub) ** 1.5)):
        a, q = zuf(0, 6.283), math.sqrt(zuf(0, 1)); p = np.array((math.cos(a) * q * breit * .70, .10 + math.sin(a) * q * .78, zuf(-.50, -.30))); blatt(p, (math.cos(a) + zuf(-.8, .8), math.sin(a) + zuf(-.8, .8), zuf(-.3, .2)), (zuf(-.4, .4), zuf(-.4, .4), 1), .0)
    for x, y, z, r in mitten:
        c = np.array((x, y, z)); fuss, _ = entlang(achse, min(1, max(.12, (y + 1.0) / 1.45 - .18))); k.rohr(bogen(fuss, c - np.array((0, 0, r * .3)), .03, 6, .06), .010, .004, stiel, 5); n = int(92 * dicht * (r / .26) ** 2 * (.10 / laub) ** 1.7)
        for i in range(max(3, n // 14)): d = np.array((zuf(-.42, .42), zuf(-.42, .42), 1.0)); blatt(c + d * r * np.array((.9, .9, .80)), (zuf(-1, 1), zuf(-1, 1), zuf(-.2, .2)), d + np.array((zuf(-.3, .3), zuf(-.3, .3), 0)), .95 + .45 * z)     # Kuppe schließen
        for i in range(n):
            u = 1 - 1.12 * ((i + .5) / n) ** 1.45; q = math.sqrt(max(0, 1 - u * u)); a = i * 2.39996 + x * 9; d = np.array((math.cos(a) * q, math.sin(a) * q, u)); s = r * zuf(.70, 1.08 + locker * zuf(0, 1)); p = c + d * s * np.array((1, 1, .78)); ri = np.array((d[0] + zuf(-.55, .55), d[1] + zuf(-.55, .55) - hang, .25 * d[2] - .25 + zuf(-.3, .3) - hang)); blatt(p, ri, d + np.array((zuf(-.4, .4), zuf(-.4, .4), .55)), .30 + .62 * max(0, u) + .45 * z)
    # Einzelne Triebe ragen heraus
    for i in range(int(16 * (1 + locker))):
        x, y, z, r = mitten[int(rnd.integers(0, len(mitten)))]; a = math.atan2(y - .05, x) + zuf(-.7, .7); d = np.array((math.cos(a), math.sin(a), zuf(-.2, .4))); s = np.array((x, y, z)) + d * r * .7; weg = bogen(s, s + d * zuf(.16, .34), .02, 4, .04); spross(k, vor, weg, .005, stiel, laub * .95, laub * .62, 50, .4, (ton[0] * .95, ton[1] * .95, ton[2] * .9), 1, hang)
    return k
def nadelast(vor, stiel, wahl):
    """Fichtenast in der Aufsicht: schmaler Wedel, Spitze oben, 1 breit und 2 hoch. Seitenzweige sind ungleich lang und tragen selbst Nebenzweige; darunter liegt eine dunkle zweite Lage."""
    k = Netz(); achse = bogen((0, -1.0, -.02), (zuf(-.05, .05), .70, 0), .05, 14, .05); k.rohr(achse, .016, .005, stiel); n = 21
    def zweig(p, ri, l, h, z):
        f = (h * zuf(.9, 1.1), h, h * zuf(.82, 1.05)); k.blatt(vor, wahl[int(rnd.integers(0, len(wahl)))], p + np.array((0, 0, z)), ri, (0, 0, 1), l, zuf(.05, .35), .0, f, zuf(.62, .85), zuf(-.3, .3), 4)
    for schicht in range(3):
        for i in range(n):
            t = .05 + .92 * (i + zuf(-.3, .3)) / (n - 1); t = min(.98, max(.03, t)); p, d = entlang(achse, t)
            for seite in (-1, 1):
                l = (.44 * (1 - t) ** .62 + .10) * zuf(.55, 1.12) * (1.0, .86, .62)[schicht]; w = math.radians(zuf(44, 66) - 14 * t) * seite; ri = np.array((d[0] * math.cos(w) + d[1] * math.sin(w), d[1] * math.cos(w) - d[0] * math.sin(w), zuf(-.18, .05) + .16 * schicht)); h = zuf(.8, 1.2) * (.36, .80, 1.15)[schicht]; z = -.22 + .16 * schicht + .004 * i; zweig(p, ri, l, h, z)
                for s in (-1, 1):
                    if l > .2: u = zuf(.30, .62); a = math.radians(zuf(32, 52)) * s; r2 = np.array((ri[0] * math.cos(a) + ri[1] * math.sin(a), ri[1] * math.cos(a) - ri[0] * math.sin(a), ri[2])); zweig(p + ri * l * u, r2, l * zuf(.38, .56), h * 1.06, z + .02)
    k.blatt(vor, wahl[0], entlang(achse, .95)[0] + np.array((0, 0, .2)), (0, 1, .1), (0, 0, 1), .30, .1, 0, breit=.8); return k
def bueschel(halme, n, hoch, weit, ton, dicht=.10, aehren=None, zahl=0, blumen=None, blumenzahl=0, breite=1.0, stiel=None, kippen=.55):
    """Grasbüschel von der Seite, Fuß in der Mitte unten: Kachel 1 × 1, Boden bei y = -0,5. Gezeichnet wird in der x-y-Ebene, z zeigt zum Betrachter."""
    k = Netz()
    for i in range(n):
        a = zuf(0, 2 * math.pi); r = dicht * math.sqrt(zuf(0, 1)); fuss = np.array((math.cos(a) * r, -.52, math.sin(a) * r * .8)); s = zuf(.55, 1) * hoch * (1 - .25 * r / dicht); aus = np.array((math.cos(a) * zuf(.4, 1) + zuf(-.4, .4), 0, math.sin(a) * .8)); ri = np.array((0, 1, 0)) + aus * weit * zuf(.25, .8); h = zuf(.62, 1.22); t = ton[int(rnd.integers(0, len(ton)))]
        oben = np.array((0, .4, 1.0)) - aus * .8; k.blatt(halme, int(rnd.integers(0, 99)), fuss, ri, oben, s, zuf(.2, 1.5) * kippen, .1, (t[0] * h, t[1] * h, t[2] * h), breite, zuf(-.7, .7), 7)
    for i in range(zahl): a = zuf(-1, 1); h = zuf(.8, 1.15); k.blatt(aehren, i + int(rnd.integers(0, 4)), (a * dicht, -.5, zuf(-.05, .1)), (a * weit * .8 + zuf(-.1, .1), 1, zuf(-.1, .2)), (0, 0, 1), hoch * zuf(1.0, 1.22), zuf(-.25, .25), 0, (h, h, h), 1, 0, 7)
    for i in range(blumenzahl):
        a = zuf(-1, 1); fuss = np.array((a * dicht, -.5, zuf(-.05, .1))); ende = np.array((min(.42, max(-.42, a * weit * .62 + zuf(-.05, .05))), min(.42, -.5 + hoch * zuf(.70, 1.05)), zuf(.0, .15))); k.rohr(bogen(fuss, ende, 0, 5, .03), .005, .004, stiel, 4); g = zuf(.085, .125); o = np.array((zuf(-.5, .5), zuf(.25, 1.0), 1.0)); d = einheit(np.cross(o, (1, .2, 0))); k.blatt(blumen, int(rnd.integers(0, 99)), ende - d * g / 2 + np.array((0, 0, .03)), d, o, g, 0, .04, (1, 1, 1), 1, 0, 3)
    return k

# ---------------------------------------------------------------- Feldfrüchte
def korn(k, mitte, d, quer, lang, dick, stoff):
    """Längliches Korn in Spelzen: Ellipsoid entlang d."""
    d = einheit(d); a = einheit(quer - d * (quer @ d)); b = np.cross(d, a); p = np.zeros((6, 7, 3))
    for i in range(6):
        u = -1 + 2 * i / 5; r = dick * math.sqrt(max(0, 1 - u * u)) * (1.0 - .25 * u)
        for j in range(7): w = 2 * math.pi * j / 6; p[i, j] = mitte + d * (u * lang) + (a * math.cos(w) + b * math.sin(w)) * r
    k.gitter(p, np.zeros((6, 7, 2)), stoff)
def aehre(k, fuss, d, lang, stoffe, nick=.5, grannen=True):
    """Weizenähre: zwei Zeilen Körner, die sich zur Spitze verjüngen, dazwischen feine Grannen. Sie nickt zur Seite."""
    d = einheit(np.asarray(d, float)); quer = einheit(np.cross(d, (0, 0, 1)) + np.array((0, 0, zuf(-.8, .8)))); n = 9; p = np.asarray(fuss, float); neig = nick * (1 if d[0] >= 0 else -1)
    for i in range(n):
        t = i / (n - 1); w = neig / n; d = einheit(np.array((d[0] * math.cos(w) + d[1] * math.sin(w), d[1] * math.cos(w) - d[0] * math.sin(w), d[2]))); p = p + d * lang / n; r = lang * (.062 + .022 * math.sin(math.pi * min(1, t * 1.15 + .1)))
        for s in (-1, 1):
            m = p + quer * (s * r * .72); ri = einheit(d + quer * (s * .42)); korn(k, m, ri, quer, lang * .092, r * .62, stoffe[int(rnd.integers(0, 3))])
            if grannen: k.rohr([m + ri * lang * .07, m + ri * lang * .20 + d * lang * .10, m + ri * lang * .26 + d * lang * zuf(.26, .42)], lang * .008, lang * .003, stoffe[3], 3)
    korn(k, p + d * lang * .06, d, quer, lang * .08, lang * .045, stoffe[1]); return p
def weizen(halm, stoffe, n=30, hoch=.70, weit=.34):
    """Dichtes Büschel reifen Korns von der Seite: Halme mit trockenen Blättern, darüber die Ähren in wechselnder Höhe."""
    k = Netz(); st = [(2.6, 1.9, 1.7), (2.1, 1.6, 1.4), (1.5, 1.35, 1.1), (3.0, 2.2, 2.0)]
    for i in range(n):
        x, z = zuf(-weit, weit), zuf(-.22, .22); h = hoch * zuf(.78, 1.04) - .10 * abs(z); neig = x * .22 + zuf(-.09, .09); fuss = np.array((x, -.52, z)); kopf = np.array((min(.42, max(-.42, x + neig * .6)), -.5 + h, z + zuf(-.05, .05))); weg = bogen(fuss, kopf, 0, 6, .02); k.rohr(weg, .0052, .0036, stoffe[4 + i % 2], 5); d = einheit(weg[-1] - weg[-2]) + np.array((zuf(-.1, .1), 0, 0)); aehre(k, kopf, d, zuf(.135, .175), stoffe, zuf(.1, 1.1))
        for j in range(2): u = zuf(.12, .72); q, e = entlang(weg, u); s = 1 if rnd.random() < .5 else -1; g = st[int(rnd.integers(0, 4))]; h2 = zuf(.6, 1.0); k.blatt(halm, int(rnd.integers(0, 99)), q, e + np.array((s * zuf(.4, .9), 0, zuf(-.4, .4))), (-s * .5, .6, .6), zuf(.16, .30), zuf(1.0, 2.4), .1, (g[0] * h2, g[1] * h2, g[2] * h2), 1.5, zuf(-.8, .8), 7)
    return k
def garbe(halm, stoffe, band):
    """Gebundene Garbe von der Seite."""
    k = Netz()
    for i in range(120):
        a = zuf(0, 6.283); q = math.sqrt(zuf(0, 1)); c, s = math.cos(a), math.sin(a); unten = np.array((c * q * .24, -.50, s * q * .24)); mitte = np.array((c * q * .085, -.06, s * q * .085)); w = a + zuf(-.4, .4); oben = np.array((math.cos(w) * q * .25, .20 + zuf(-.07, .05) - .10 * q, math.sin(w) * q * .25)); k.rohr([unten, unten * .5 + mitte * .5 + np.array((c, 0, s)) * .012 * q, mitte, mitte * .5 + oben * .5 - np.array((c, 0, s)) * .01 * q, oben], .0062, .0046, stoffe[4 + i % 2], 4)
        if i % 2 == 0: aehre(k, oben, oben - mitte + np.array((zuf(-.1, .1), 0, 0)), zuf(.13, .16), stoffe, zuf(.2, 1.2))
    for y in (-.075, -.055, -.035): k.rohr([np.array((math.cos(a) * .098, y + .006 * math.sin(3 * a), math.sin(a) * .098)) for a in np.linspace(0, 2 * math.pi, 25)], .012, .012, band, 6)
    return k
def dolde(k, fuss, lang, stoffe):
    """Hopfendolde: eiförmiger Zapfen aus dachziegelartig liegenden Deckblättern, nach unten hängend."""
    fuss = np.asarray(fuss, float); d = einheit(np.array((zuf(-.25, .25), -1, zuf(-.1, .35)))); a = einheit(np.cross(d, (0, 0, 1))); b = np.cross(d, a)
    for i in range(26):
        t = i / 25; r = lang * .34 * math.sin(math.pi * min(1, .16 + t * .84)) ** .8; w = i * 2.39996; ri = a * math.cos(w) + b * math.sin(w); m = fuss + d * (lang * t * .92) + ri * r * .80; korn(k, m, d + ri * (.35 - .5 * t), np.cross(d, ri), lang * .20, lang * .115 * (1 - .35 * t), stoffe[i % len(stoffe)])
def hopfen(laub, ranke, zapfen, n=15):
    """Hopfenrebe an der Stange, von der Seite: 1 breit und 2 hoch. Unten schmal, zur Spitze hin buschig, die Dolden hängen in Trauben."""
    k = Netz(); weg = [np.array((math.cos(a * 5.2) * .05, -1.0 + 1.86 * a, math.sin(a * 5.2) * .05)) for a in np.linspace(0, 1, 40)]
    for w0 in (0, 2.1): k.rohr([np.array((math.cos(a * 15 + w0) * .055, -1.02 + 1.9 * a, math.sin(a * 15 + w0) * .055)) for a in np.linspace(0, 1, 60)], .013, .007, ranke, 5)
    for i in range(n * 4):
        t = (i + zuf(0, 1)) / (n * 4); y = -.97 + 1.80 * t; a = i * 2.39996; weit = (.12 + .20 * math.sin(math.pi * min(1, t * .80 + .12)) + .05 * t) * zuf(.75, 1.25); d = np.array((math.cos(a), 0, math.sin(a) * .9)); p = np.array((0, y, 0)) + d * .05; e = p + d * weit * .55 + np.array((0, .05, 0)); e[0] = max(-.30, min(.30, e[0])); k.rohr([p, p * .5 + e * .5 + np.array((0, .02, 0)), e], .006, .004, ranke, 4); h = zuf(.72, 1.2) * (.62 + .55 * max(0, d[2] * .5 + .5)); k.blatt(laub, int(rnd.integers(0, 99)), e, d * .8 + np.array((zuf(-.3, .3), -.55 + zuf(-.3, .3), .25)), np.array((d[0] * .5, .75, d[2] * .5 + .7)), zuf(.20, .31) * (1.0 if t > .1 else .75), zuf(.1, .7), .06, (h * zuf(.9, 1.15), h, h * zuf(.75, 1.05)), 1.0, zuf(-.3, .3), 5)
    for i in range(n):
        t = .26 + .70 * (i + zuf(0, .8)) / n; a = i * 2.39996 + 1; d = np.array((math.cos(a), 0, abs(math.sin(a)) * .8 + .15)); e = np.array((0, -.95 + 1.80 * t, 0)) + d * zuf(.14, .30); e[0] = max(-.34, min(.34, e[0]))
        for j in range(int(rnd.integers(2, 5))): f = e + np.array((zuf(-.07, .07), zuf(-.07, .05), zuf(0, .08))); k.rohr([e + np.array((0, .06, 0)), f], .004, .003, ranke, 3); dolde(k, f, zuf(.085, .115), zapfen)
    return k
def schopf(laub, ranke, zapfen):
    """Spitze der Hopfenrebe von oben."""
    k = Netz()
    for i in range(34): a = i * 2.39996; q = .34 * math.sqrt(i / 34); h = zuf(.75, 1.2) * (1.12 - .9 * q); d = np.array((math.cos(a), math.sin(a), 0)); k.blatt(laub, int(rnd.integers(0, 99)), d * (q * .72 - .10) + np.array((0, 0, .25 - .5 * q)), d + np.array((zuf(-.4, .4), zuf(-.4, .4), -.1)), (0, 0, 1), zuf(.19, .27), zuf(.2, .9), .06, (h * zuf(.9, 1.15), h, h * .9), 1, zuf(-.4, .4), 5)
    for i in range(13): a = i * 2.39996 + .6; q = zuf(.10, .36); dolde(k, (math.cos(a) * q, math.sin(a) * q + .04, .30 - .3 * q), .085, zapfen)
    return k
class Beere:
    """Reife Beere: durchscheinend rot, oben ein Glanzlicht, unten vom Licht durchleuchtet."""
    def __init__(s, dunkel, hell):
        form = Stiel(dunkel).stoff[1]; m = bpy.data.materials.new('beere'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); L = t.links.new; aus = t.nodes.new('ShaderNodeOutputMaterial'); geo = t.nodes.new('ShaderNodeNewGeometry')
        def richtung(v, hoch, mal):
            p = t.nodes.new('ShaderNodeVectorMath'); p.operation = 'DOT_PRODUCT'; p.inputs[1].default_value = einheit(np.asarray(v, float)); L(geo.outputs['Normal'], p.inputs[0]); a = t.nodes.new('ShaderNodeMath'); a.operation = 'MAXIMUM'; a.inputs[1].default_value = 0; L(p.outputs['Value'], a.inputs[0]); q = t.nodes.new('ShaderNodeMath'); q.operation = 'POWER'; q.inputs[1].default_value = hoch; L(a.outputs[0], q.inputs[0]); r = t.nodes.new('ShaderNodeMath'); r.operation = 'MULTIPLY'; r.inputs[1].default_value = mal; r.use_clamp = True; L(q.outputs[0], r.inputs[0]); return r.outputs[0]
        def misch(f, a, b): x = t.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; L(f, x.inputs[0]); (L(a, x.inputs[6]) if hasattr(a, 'node') else setattr(x.inputs[6], 'default_value', (*a, 1))); x.inputs[7].default_value = (*b, 1); return x.outputs[2]
        d = t.nodes.new('ShaderNodeBsdfDiffuse'); L(misch(richtung((-.38, .62, .68), 38, .80), misch(richtung((.30, -.62, .72), 2.2, 1.0), dunkel, hell), (1.0, .80, .74)), d.inputs['Color']); L(d.outputs[0], aus.inputs[0]); s.stoff = [m, form]
def kugel(k, m, r, stoff, n=12):
    """Kleine Kugel aus Ringen."""
    p = np.zeros((n // 2 + 1, n + 1, 3))
    for i in range(n // 2 + 1):
        for j in range(n + 1): a, b = math.pi * i / (n // 2), 2 * math.pi * j / n; p[i, j] = np.asarray(m) + r * np.array((math.sin(a) * math.cos(b), math.cos(a), -math.sin(a) * math.sin(b)))
    k.gitter(p, np.zeros((n // 2 + 1, n + 1, 2)), stoff)
def rispe(rot, stiel, kelch, n):
    """Johannisbeertraube, 1 breit und 2 hoch: oben dicke, reife Beeren, zur Spitze hin kleinere."""
    k = Netz(); weg = bogen((zuf(-.05, .05), 1.02, 0), (zuf(-.12, .12), -.80, .02), 0, 14, .07); k.rohr(weg, .020, .010, stiel, 6)
    for i in range(n):
        t = .10 + .90 * i / (n - 1); p, d = entlang(weg, t); r = (.158 - .070 * t) * zuf(.88, 1.10); a = i * 2.39996 + zuf(-.3, .3); weit = (.205 - .125 * t) if i < n - 1 else 0; m = p + np.array((math.cos(a) * weit, -.05 - .04 * t, math.sin(a) * weit)); k.rohr([p, p * .5 + m * .5 + np.array((0, .02, 0)), m], .009, .007, stiel, 4); kugel(k, m, r, rot[int(rnd.integers(0, len(rot)))]); u = einheit(np.array((math.cos(a) * .55, -1, math.sin(a) * .55 + .35))); k.rohr([m + u * r * .93, m + u * r * 1.10, m + u * r * 1.24], r * .16, r * .07, kelch, 5)
    return k
def kohlkopf(laub, ton, kraus=0.0):
    """Kohl von oben: außen flache, geäderte Blätter, innen der geschlossene Kopf, um den sich die Blätter bis über den Scheitel legen."""
    k = Netz(); f = lambda h: (ton[0] * h, ton[1] * h, ton[2] * h)
    for r, (n, fuss, lang, bieg, z, hell) in enumerate([(7, .05, .43, .50, -.16, .62), (6, .08, .36, .15, -.08, .78)]):
        for i in range(n): a = i * 2 * math.pi / n + r * .7 + zuf(-.18, .18); k.blatt(laub, int(rnd.integers(0, 6)), (math.cos(a) * fuss, math.sin(a) * fuss, z), (math.cos(a), math.sin(a), .35 + .25 * r), (0, 0, 1), lang * zuf(.92, 1.08), bieg, .07 + kraus, f(hell * zuf(.88, 1.1)), 1.35, zuf(-.25, .25), 8)
    for i in range(7):
        a = i * 2.39996; R = .215 + .006 * i; d = np.array((math.cos(a), math.sin(a), 0)); lang = R * (1.75 + .10 * (i % 3)); k.blatt(laub, i % 6, d * R + np.array((0, 0, .02)), d * -.05 + np.array((0, 0, 1)), d, lang, lang / R, -.16, f((.86 + .055 * i) * zuf(.94, 1.06)), 1.30, 0, 10)
    return k
def riemen(k, weg, breit, stoff, falz=.35):
    """Riemenförmiges Blatt entlang eines Weges, in der Mitte gefaltet, zur Spitze hin schmal."""
    n = len(weg); p = np.zeros((n, 3, 3))
    for i in range(n):
        d = einheit(np.asarray(weg[min(n - 1, i + 1)]) - np.asarray(weg[max(0, i - 1)])); quer = einheit(np.cross(d, (0, .15, 1))); hoch = np.cross(quer, d); t = i / (n - 1); b = breit * min(1, (1 - t) * 2.6 + .04) * (.75 + .25 * min(1, t * 4))
        for j, e in enumerate((-1, 0, 1)): p[i, j] = np.asarray(weg[i]) + quer * (e * b / 2) + hoch * (falz * b * abs(e))
    k.gitter(p, np.zeros((n, 3, 2)), stoff)

# Bezugsfarbe der Feldfrüchte: bleibt fest, damit neue Kacheln die alten nicht umfärben
FELD = (.210, .232, .077)
def lage(name):
    sc = szene(); braun, gruen, rinde = Stiel((.11, .075, .045)), Stiel((.13, .19, .05)), Stiel((.075, .055, .042)); t = []; vier = [(0, 0), (512, 0), (0, 512), (512, 512)]
    def zweige(mach, breit=2.36):
        for x, y in vier: t.append((x, y, *kachel(sc, mach(), breit, breit, 512, 512, hub=breit / 2 - 1)))
    def wolken(mach, breit=2.36):
        for x, y in vier: t.append((x, y, *kachel(sc, mach(), breit, breit, 512, 512, 20, breit / 2 - 1)))
    if name == 'eiche': v = Vorlage('LeafSet016', hell=.62, satt=.95, ton=(.86, 1, .80)); wolken(lambda: laubwolke(v, braun, .092, 12)); schreibe(33, name, t)
    if name == 'buche': v = Vorlage('LeafSet024', hell=1.0, satt=1.0); wolken(lambda: laubwolke(v, braun, .074, 13, 1.0, .95)); schreibe(34, name, t)
    if name == 'birkenlaub': v = Vorlage('LeafSet014', hell=.72, satt=.95, ton=(1, 1, .8)); wolken(lambda: laubwolke(v, braun, .062, 14, .62, .86, hang=.35, locker=.5)); schreibe(35, name, t)
    if name == 'ahorn': v = Vorlage('LeafSet010', hell=.95, satt=.92); wolken(lambda: laubwolke(v, braun, .100, 12)); schreibe(36, name, t)
    if name == 'fichte':
        v = Vorlage('fir_tree_01', 'u', teil='twig_', wahl=[1, 2, 4, 6, 7], hell=1.5, satt=1.0, weg=[8]); 
        for x in (0, 512): t.append((x, 0, *kachel(sc, nadelast(v, rinde, [0, 3, 4, 1, 3]), 2.0, 1.0, 512, 1024)))
        schreibe(37, name, t)
    if name == 'kiefernadeln': v = Vorlage('pine_tree_01', 'u', teil='twig_', wahl=[1], hell=1.7, satt=1.0, ton=(.92, 1, .95)); wolken(lambda: laubwolke(v, rinde, .20, 9, 1.35, .95, locker=.15)); schreibe(38, name, t)
    if name == 'strauch':
        v, w = Vorlage('LeafSet025', hell=.80, satt=.95), Vorlage('LeafSet014', hell=.62, satt=.95, ton=(.85, 1, .85)); wolken(lambda: laubwolke(v if len(t) < 2 else w, braun, .135 if len(t) < 2 else .105, 11)); schreibe(39, name, t)
    if name == 'halme':
        a, b, c = Vorlage('Foliage001', wahl=[0, 1, 2, 3, 5, 6, 7], hell=1.5, satt=.95, ton=(1.05, 1, .7)), Vorlage('Foliage002', mind=.6), Vorlage('Foliage003', hell=.9, mind=.5); bl = Vorlage('FlowerSet001', hell=.9); ge = Vorlage('celandine_01', 'u', [(.284, .129, .408, .258), (.458, .076, .562, .184), (.067, .044, .188, .174)], hell=1.1); gr = [(1, 1, 1), (.85, .95, .9), (1.2, 1.08, .9), (1.05, 1, .8)]; st = [(2.6, 1.9, 1.7), (2.1, 1.6, 1.4), (1.5, 1.35, 1.1), (3.0, 2.2, 2.0)]
        for i in range(16):
            r, s = divmod(i, 4)
            if r == 0: k = bueschel(a, 170, .50 + .06 * s, .80, gr, .33, breite=.9)
            elif r == 1: k = bueschel(a, 70, .66, .85, gr, .12, *((c, 7) if s < 2 else (None, 0)), blumen=bl if s == 2 else ge if s == 3 else None, blumenzahl=7 if s > 1 else 0, stiel=gruen)
            elif r == 2: k = bueschel(a, 75, .70 + .05 * s, .9, st if s % 2 else st + gr, .12, b if s % 2 else c, 5)
            else: k = bueschel(a, 60, .80, .45, gr, .10, b, 5, breite=1.0, kippen=.35)
            t.append((s * 256, r * 256, *kachel(sc, k, 1.0, 1.0, 256, 256, 64)))
        schreibe(40, name, t)
    if name == 'kraut':
        fa = Vorlage('fern_02', 'u', [(.313, .237, .456, .976), (.508, .500, .660, .974), (.714, .103, .837, .892), (.087, .050, .235, .889), (.511, .034, .629, .490)], hell=1.25); ne = Vorlage('LeafSet014', hell=.46, ton=(.8, 1, .8)); am = Vorlage('LeafSet024', hell=.8, ton=(.9, 1, .95)); bl = Vorlage('FlowerSet001', hell=.95); ge = Vorlage('celandine_01', 'u', [(.284, .129, .408, .258), (.458, .076, .562, .184), (.067, .044, .188, .174)], hell=1.15); sc_ = lambda k, w, h, px, py: kachel(sc, k, h, w, px, py, 64)
        # Farnwedel: vier Spielarten zu 256 × 512
        for i in range(4):
            k = Netz(); k.blatt(fa, [0, 3, 2, 4][i], (0, -.98, 0), (0, 1, .1), (0, 0, 1), 1.92, .35, .05, (1, 1, 1), 1.75, 0, 12); t.append((i * 256, 0, *sc_(k, 1.0, 2.0, 256, 512)))
        # Brennnesseln von der Seite, zwei zu 256 × 512
        for i in range(2):
            k = Netz(); weg = bogen((0, -1, 0), (zuf(-.06, .06), .72, 0), 0, 10, .05); k.rohr(weg, .014, .007, gruen)
            for j in range(13):
                u = .10 + .88 * j / 12; p, d = entlang(weg, u); l = .50 * (1 - .60 * u) + .06
                for s in (0, 1): a = j * math.pi / 2 + s * math.pi + .55 + zuf(-.3, .3); h = zuf(.75, 1.25); k.blatt(ne, int(rnd.integers(0, 9)), p, (math.cos(a), .10 + .55 * u + zuf(-.1, .1), math.sin(a) * .8 + .25), (0, .8, .8), l * zuf(.85, 1.15), zuf(.5, 1.1), .12, (h, h, h), 1.1)
            t.append((i * 256, 512, *sc_(k, 1.0, 2.0, 256, 512)))
        # Blattrosette (Ampfer) in der Aufsicht, zwei zu 256 × 256
        for i in range(2):
            k = Netz()
            for j in range(13): a = j * 2.4 + i; h = zuf(.8, 1.15); k.blatt(am, j, (0, 0, .02 * j), (math.cos(a), math.sin(a), .5), (0, 0, 1), .50 * (1 - .045 * j), .9, .08, (h, h, h), .62 if i else .8)
            t.append((512 + i * 256, 512, *sc_(k, 1.0, 1.0, 256, 256)))
        # Blüten von oben: Kamille, Scharbockskraut, dazu weiß eingefärbte für Mohn und Kornblume, je 128 × 128
        for i, (v, n, g) in enumerate([(bl, 0, 1), (bl, 3, 1), (ge, 0, 1), (ge, 1, 1), (bl, 1, .9), (bl, 4, .9), (bl, 2, 1), (bl, 5, 1)]):
            k = Netz(); k.blatt(v, n, (0, -.47, 0), (0, 1, 0), (0, 0, 1), .94, 0, .02, (g, g, g), 1, 0, 4); t.append((512 + i % 4 * 128, 768 + i // 4 * 128, *sc_(k, 1.0, 1.0, 128, 128)))
        schreibe(41, name, t)

    if name == 'feldfrucht':
        halm = Vorlage('Foliage001', wahl=[0, 1, 2, 3, 5, 6, 7], hell=1.5, satt=.95, ton=(1.05, 1, .7)); gold = [Stiel((.60, .39, .125)), Stiel((.68, .46, .165)), Stiel((.50, .31, .090)), Stiel((.74, .55, .26)), Stiel((.56, .41, .16)), Stiel((.46, .34, .13))]; band = Stiel((.36, .25, .10)); sc_ = lambda k, w, h, px, py: kachel(sc, k, h, w, px, py, 64)
        for i in range(4): t.append((i * 256, 0, *sc_(weizen(halm, gold, 34), 1.0, 1.0, 256, 256)))
        # Stoppeln: kurz geschnittene Halme in Reihen
        k = Netz()
        for i in range(90): x = zuf(-.46, .46); h = zuf(.16, .27); z = zuf(-.3, .3); k.rohr([(x, -.52, z), (x + zuf(-.03, .03), -.5 + h, z)], .0070, .0066, gold[int(rnd.integers(2, 6))], 5)
        t.append((0, 256, *sc_(k, 1.0, 1.0, 256, 256)))
        # Lauch: Fächer breiter, blaugrüner Blätter über dem hellen Schaft
        k = Netz(); weiss = Stiel((.62, .66, .45)); gruene = [Stiel((.085, .150, .085)), Stiel((.115, .195, .105)), Stiel((.155, .240, .120)), Stiel((.21, .29, .15))]; k.rohr([(0, -.52, 0), (0, -.32, 0), (0, -.16, 0)], .046, .044, weiss, 10)
        for i in range(12): s = -1 if i % 2 else 1; u = (i // 2) / 5; a = (1.05 - .95 * u) * s + zuf(-.08, .08); lang = zuf(.50, .66); f = np.array((s * .010, -.30 + .030 * i, .012 * i - .06)); hang = zuf(.10, .55) * (1 - .4 * u); riemen(k, [f + np.array((math.sin(a) * lang * x, math.cos(a) * lang * x - hang * lang * x ** 3, .10 * x)) for x in np.linspace(0, 1, 12)], .062, gruene[min(3, i // 3)])
        t.append((256, 256, *sc_(k, 1.0, 1.0, 256, 256)))
        # Rübenkraut: langstielige Blätter, die nach außen überhängen
        k = Netz(); ru = Vorlage('LeafSet014', hell=.60, satt=.95, ton=(.80, 1, .75)); rot = Stiel((.30, .075, .085))
        for i in range(17): a = i * 2.39996; q = .20 + .60 * (i / 17); d = np.array((math.cos(a) * q, 1, math.sin(a) * q * .9)); f = np.array((math.cos(a) * .03, -.5, math.sin(a) * .03)); e = f + einheit(d) * zuf(.20, .34) * (1.1 - .3 * i / 17); e[0] = max(-.26, min(.26, e[0])); k.rohr(bogen(f, e, 0, 4, .02), .011, .007, rot, 5); h = zuf(.72, 1.2) * (.85 + .25 * math.sin(a)); k.blatt(ru, int(rnd.integers(0, 99)), e, d + np.array((math.cos(a) * .5, -.1, .15)), (-math.cos(a), .6, .9), zuf(.26, .36), zuf(.5, 1.5), .14, (h, h, h), .92, zuf(-.4, .4), 7)
        t.append((512, 256, *sc_(k, 1.0, 1.0, 256, 256))); t.append((768, 256, *sc_(garbe(halm, gold, band), 1.0, 1.0, 256, 256)))
        # Hopfen: zwei Reben zu 256 × 512 und ihre Spitze von oben
        la = Vorlage('LeafSet010', hell=.62, satt=.90, ton=(.86, 1, .95)); ra = Stiel((.20, .24, .07)); za = [Stiel((.42, .50, .15)), Stiel((.50, .58, .21)), Stiel((.36, .44, .12))]
        for i in range(2): t.append((i * 256, 512, *sc_(hopfen(la, ra, za, 15 + i * 2), 1.0, 2.0, 256, 512)))
        t.append((768, 768, *sc_(schopf(la, ra, za), 1.0, 1.0, 256, 256)))
        # Kohl von oben, zweimal, und ein einzelnes Außenblatt
        ko = Vorlage('LeafSet024', hell=1.15, satt=.62, ton=(.86, 1, 1.12)); t.append((512, 512, *sc_(kohlkopf(ko, (1, 1, 1)), 1.0, 1.0, 256, 256))); t.append((512, 768, *sc_(kohlkopf(ko, (1.05, 1, .8), .06), 1.0, 1.0, 256, 256)))
        k = Netz(); k.blatt(ko, 1, (0, -.48, 0), (0, 1, 0), (0, 0, 1), .96, .15, .05, (.9, .9, .9), 1.25, 0, 9); t.append((768, 512, *sc_(k, 1.0, 1.0, 128, 128)))
        # Johannisbeeren: sechs Trauben zu 64 × 128
        rot = [Beere((.235, .0060, .0100), (.560, .030, .022)), Beere((.180, .0040, .0090), (.450, .018, .018)), Beere((.290, .0085, .0100), (.640, .055, .030))]; ast, kelch = Stiel((.24, .30, .09)), Stiel((.050, .032, .020))
        for i, (x, y) in enumerate([(896, 512), (960, 512), (896, 640), (960, 640), (768, 640), (832, 640)]): t.append((x, y, *sc_(rispe(rot, ast, kelch, 17 + i % 3 * 2), 1.0, 2.0, 64, 128)))
        schreibe(50, name, t, FELD)

ALLE = ['eiche', 'buche', 'birkenlaub', 'ahorn', 'fichte', 'kiefernadeln', 'strauch', 'halme', 'kraut', 'feldfrucht']
if __name__ == '__main__':
    for x in sys.argv[1:] or ALLE: rnd = np.random.default_rng(5 + ALLE.index(x)); lage(x)
