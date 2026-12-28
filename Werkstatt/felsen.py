"""
Felsen aus Aufnahmen: verkleinert die sieben Brocken von „rock_moss_set_02“ (Poly Haven) auf wenige hundert Dreiecke (formen/felsen.netz: fels0 bis fels6, dazu grob mit „g“ am Ende)
und schreibt ihre Bilder als Lage „findling“. Jeder Brocken liegt mittig auf dem Boden und ist in der Breite ein Feld groß. Beim Laden wachsen die an den Bildnähten
getrennten Ecken zusammen, sonst reißen beim Verkleinern Löcher auf. Aufruf: python felsen.py
"""
import io, os, sys
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, quellen, netz
from stoffe import ZIEL, linear

NR, NAME, N = 42, 'findling', 1024
VORLAGE = 'rock_moss_set_02'

def ecken(o):
    """Lage, Richtung, Bildlage je Dreiecksecke in den Achsen des Spiels."""
    m = o.data; m.calc_loop_triangles(); t = np.zeros(len(m.loop_triangles) * 3, int); m.loop_triangles.foreach_get('loops', t); vi = np.zeros(len(m.loops), int); m.loops.foreach_get('vertex_index', vi)
    co = np.zeros(len(m.vertices) * 3); m.vertices.foreach_get('co', co); co = co.reshape(-1, 3); w = np.array(o.matrix_world); co = co @ w[:3, :3].T + w[:3, 3]
    no = np.zeros(len(m.loops) * 3); m.corner_normals.foreach_get('vector', no); no = no.reshape(-1, 3) @ np.linalg.inv(w[:3, :3]); no /= np.linalg.norm(no, axis=1, keepdims=True); uv = np.zeros(len(m.loops) * 2); m.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    spiel = lambda a: np.stack([-a[:, 0], a[:, 2], -a[:, 1]], 1); return spiel(co[vi]), spiel(no), np.stack([uv[:, 0], 1 - uv[:, 1]], 1), t.reshape(-1, 3)[:, [0, 2, 1]]

def hauptteil():
    pfad = quellen.modell(VORLAGE, '2k'); bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=pfad, merge_vertices=True); teile = []; maske = Image.new('L', (N, N)); z = ImageDraw.Draw(maske)
    for i, o in enumerate(sorted((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: o.name)):
        for zahl, ende in ((420, ''), (110, 'g')):
            k = o.copy(); k.data = o.data.copy(); bpy.context.collection.objects.link(k); d = k.modifiers.new('d', 'DECIMATE'); d.ratio = zahl / len(k.data.polygons)
            u = k.modifiers.new('n', 'DATA_TRANSFER'); u.object = o; u.use_loop_data = True; u.data_types_loops = {'CUSTOM_NORMAL'}; u.loop_mapping = 'POLYINTERP_NEAREST'; dg = bpy.context.evaluated_depsgraph_get(); e = k.evaluated_get(dg); f = bpy.data.objects.new('f', bpy.data.meshes.new_from_object(e)); f.matrix_world = o.matrix_world.copy()
            p, n, uv, t = ecken(f); lo, hi = p.min(0), p.max(0); q = 1 / max(hi[0] - lo[0], hi[2] - lo[2]); p = (p - [(lo[0] + hi[0]) / 2, lo[1], (lo[2] + hi[2]) / 2]) * q; teile.append(netz.teil(f'fels{i}{ende}', p, n, t, uv))
            if not ende:
                for a in t: z.polygon([tuple(uv[j] * N) for j in a], fill=255, outline=255)
    netz.schreibe('felsen', teile)
    ort = os.path.dirname(pfad) + '/textures'; lies = lambda art: np.asarray(Image.open(f'{ort}/{VORLAGE}_{art}_2k.jpg').convert('RGB').resize((N, N), Image.LANCZOS), 'float32') / 255
    f = linear(lies('diff')); m = f[np.asarray(maske) > 0].mean(0); nn = lies('nor_gl'); r = lies('rough')[..., 0]; b8 = lambda v: (np.clip(v, 0, 1) * 255 + .5).astype('uint8'); g = 0
    for art, b, q in (('farbe', Image.fromarray(b8(np.sqrt(np.clip(f / m, 0, 4) / 4))), 84), ('form', Image.fromarray(b8(np.concatenate([nn[..., 0], nn[..., 1], 1 - r], 0))), 86)):
        o = io.BytesIO(); b.save(o, 'WEBP', quality=q, method=6); g += len(o.getvalue()); open(f'{ZIEL}/{NR:02d}-{NAME}.{art}', 'wb').write(o.getvalue())
    print(f'{NR} {NAME} {g // 1024} KB  mittlere Farbe linear ({m[0]:.3f}, {m[1]:.3f}, {m[2]:.3f})')

if __name__ == '__main__': hauptteil()
