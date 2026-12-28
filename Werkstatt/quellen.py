"""Holt die frei verwendbaren Vorlagen von ambientCG, Poly Haven, OpenGameArt und aus der Bewegungssammlung der Carnegie Mellon University und legt sie in ein Lager außerhalb des Projekts."""
import io, json, os, time, urllib.request, zipfile
from concurrent.futures import ThreadPoolExecutor
from PIL import Image

LAGER = os.environ.get('WERKSTATT_LAGER', os.path.expanduser('~/.cache/grenzmark-werkstatt'))
KOPF = {'User-Agent': 'werkstatt/1.0'}

def hole(adresse, frist=90):
    for n in range(4):
        try:
            return urllib.request.urlopen(urllib.request.Request(adresse, headers=KOPF), timeout=frist).read()
        except Exception as e:
            fehler = e; time.sleep(2 ** n)
    raise fehler

def _datei(pfad, machen):
    if not os.path.exists(pfad):
        os.makedirs(os.path.dirname(pfad), exist_ok=True)
        roh = machen()
        with open(pfad + '.teil', 'wb') as f: f.write(roh)
        os.replace(pfad + '.teil', pfad)
    return pfad

def ambientcg(name, stufe='2K'):
    """Entpackt die Karten einer Oberfläche: farbe, form (Neigung, OpenGL), rau, hoehe, schatten, deckung, metall."""
    ziel = f'{LAGER}/ambientcg/{name}-{stufe}'
    if not os.path.exists(ziel + '/fertig'):
        os.makedirs(ziel, exist_ok=True)
        z = zipfile.ZipFile(io.BytesIO(hole(f'https://ambientcg.com/get?file={name}_{stufe}-JPG.zip')))
        art = {'Color': 'farbe', 'NormalGL': 'form', 'Roughness': 'rau', 'Displacement': 'hoehe', 'AmbientOcclusion': 'schatten', 'Opacity': 'deckung', 'Metalness': 'metall'}
        for n in z.namelist():
            teil = os.path.splitext(os.path.basename(n))[0].rsplit('_', 1)[-1]
            if teil in art and n.lower().endswith(('.jpg', '.png')):
                with open(f'{ziel}/{art[teil]}.jpg', 'wb') as f: f.write(z.read(n))
        open(ziel + '/fertig', 'w').close()
    return {os.path.splitext(n)[0]: f'{ziel}/{n}' for n in os.listdir(ziel) if n.endswith('.jpg')}

def _verzeichnis(name):
    return json.load(open(_datei(f'{LAGER}/polyhaven/{name}.json', lambda: hole('https://api.polyhaven.com/files/' + name))))

def polyhaven(name, stufe='2k'):
    """Karten einer Oberfläche von Poly Haven, gleiche Namen wie oben."""
    d = _verzeichnis(name); art = {'Diffuse': 'farbe', 'nor_gl': 'form', 'Rough': 'rau', 'Displacement': 'hoehe', 'AO': 'schatten'}; r = {}
    for k, n in art.items():
        if k in d and stufe in d[k] and 'jpg' in d[k][stufe]:
            u = d[k][stufe]['jpg']['url']; r[n] = _datei(f'{LAGER}/polyhaven/{name}-{stufe}/{n}.jpg', lambda: hole(u))
    return r

def modell(name, stufe='1k'):
    """Lädt ein Modell von Poly Haven als glTF samt Bildern und gibt den Pfad der glTF-Datei zurück."""
    g = _verzeichnis(name)['gltf'][stufe]['gltf']; ort = f'{LAGER}/polyhaven/{name}-modell-{stufe}'
    pfad = _datei(f'{ort}/{name}.gltf', lambda: hole(g['url']))
    with ThreadPoolExecutor(6) as ex:
        list(ex.map(lambda kv: _datei(f'{ort}/{kv[0]}', lambda: hole(kv[1]['url'], 300)), g['include'].items()))
    return pfad

def bewegung(name):
    """Bewegungsaufnahme als BVH-Datei; 07_08 heißt Person 7, Aufnahme 8."""
    return _datei(f'{LAGER}/bvh/roh/{name}.bvh', lambda: hole(f'https://raw.githubusercontent.com/una-dinosauria/cmu-mocap/master/data/{name.split("_")[0].zfill(3)}/{name}.bvh', 300))

def karten(name, stufe='2K'):
    """Oberfläche nach Namen: Großbuchstabe am Anfang = ambientCG, sonst Poly Haven."""
    return ambientcg(name, stufe) if name[0].isupper() else polyhaven(name, stufe.lower())

def bild(pfad, art='RGB'):
    b = Image.open(pfad)
    if b.mode.startswith('I'):   # 16 Bit
        import numpy as np
        a = np.asarray(b).astype('float32'); a = a / max(1.0, a.max()) * 255; b = Image.fromarray(a.astype('uint8'))
    return b.convert(art)

def blattwerk(name, teil='', stufe='2k'):
    """Farbe, Neigung und Deckkraft der Blätter eines Pflanzenmodells von Poly Haven, ohne das Modell selbst."""
    d = _verzeichnis(name); r = {}
    for n, arten in (('farbe', ('diff', 'diffuse')), ('form', ('nor_gl',)), ('deckung', ('alpha', 'mask'))):
        for k in d:
            if k.lower() in [teil + a for a in arten] and n not in r:
                e = d[k].get(stufe) or d[k]['1k']; f = e.get('png' if n == 'deckung' else 'jpg') or e.get('jpg') or e.get('png'); u = f['url']
                r[n] = _datei(f'{LAGER}/polyhaven/{name}-{teil}{stufe}/{n}{os.path.splitext(u)[1]}', lambda: hole(u))
    return r

TIERE = {'hirsch': ('deer1.blend', ''), 'hindin': ('doe.blend', ''), 'pferd': ('horse.zip', 'horse_aus/horse')}

def tier(name):
    """Tiervorlage von OpenGameArt: Pfad der Datei, bei einem Archiv der des entpackten Ordners."""
    datei, innen = TIERE[name]; ort = f'{LAGER}/tiere/{name}'; pfad = _datei(f'{ort}/{datei}', lambda: hole('https://opengameart.org/sites/default/files/' + datei, 300))
    if not innen: return pfad
    if not os.path.exists(f'{ort}/{innen}'): zipfile.ZipFile(pfad).extractall(f'{ort}/{innen.split("/")[0]}')
    return f'{ort}/{innen}'
