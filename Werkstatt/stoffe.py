"""
Rechnet die Oberflächen des Spiels aus den Vorlagen: je Stoff eine kachelbare Lage mit 1024 × 1024 Bildpunkten.
  <nr>-<name>.farbe  Farbe im Verhältnis zur mittleren Farbe des Stoffs: Wurzel aus (Verhältnis / 4), 0,5 = unverändert (WebP)
  <nr>-<name>.form   drei Graustufenbilder untereinander: Neigung nach rechts, Neigung nach oben, dritter Kanal (WebP)
Der dritte Kanal ist bei Böden die Höhe, sonst der Glanz. Aufruf: python stoffe.py [name…]
"""
import io, os, sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image
from scipy import ndimage as nd
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import quellen

N = 1024
ZIEL = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'stoffe')
linear = lambda s: np.where(s <= .04045, s / 12.92, ((s + .055) / 1.055) ** 2.4).astype('float32')
srgb = lambda l: np.where(l <= .0031308, l * 12.92, 1.055 * np.clip(l, 0, None) ** (1 / 2.4) - .055).astype('float32')

class Stoff:
    """Farbe (linear), Neigung, Rauheit, Höhe, Schatten einer kachelbaren Fläche."""
    def __init__(s, name=None, stufe='2K'):
        if name is None: return
        k = quellen.karten(name, stufe); lies = lambda n, art='L': np.asarray(quellen.bild(k[n], art).resize((2048, 2048), Image.LANCZOS), 'float32') / 255
        s.f = linear(lies('farbe', 'RGB')); eins = np.ones((2048, 2048), 'float32')
        if 'form' in k: n = lies('form', 'RGB') * 2 - 1; s.x, s.y = n[..., 0], n[..., 1]
        else: s.x = s.y = eins * 0
        s.r = lies('rau') if 'rau' in k else eins * .8; s.h = lies('hoehe') if 'hoehe' in k else eins * .5; s.s = lies('schatten') if 'schatten' in k else eins
    def alle(s, tun):
        for n in ('f', 'x', 'y', 'r', 'h', 's'): setattr(s, n, tun(getattr(s, n)))
        return s
    def dreh(s, k=1):
        """Viertelkreise gegen den Uhrzeiger"""
        s.alle(lambda a: np.rot90(a, k).copy())
        for _ in range(k % 4): s.x, s.y = -s.y, s.x
        return s
    def ausschnitt(s, x0, y0, w, h, saum=.12):
        """Schneidet einen Teil heraus (Anteile von 0 bis 1) und macht ihn wieder kachelbar."""
        n = 2048; a, b, c, d = int(x0 * n), int(y0 * n), int(w * n), int(h * n); sx, sy = int(c * saum), int(d * saum)
        rng = np.random.default_rng(5); r = nd.gaussian_filter(rng.standard_normal((d + sy, c + sx)), 14, mode='wrap'); r = r / r.std() * .16
        def rampe(m, laenge): return np.clip(np.linspace(0, 1, laenge), 0, 1) if laenge else np.zeros(0)
        def tun(v):
            t = v[b:b + d + sy, a:a + c + sx]
            if t.shape[0] < d + sy or t.shape[1] < c + sx: raise ValueError('Ausschnitt mit Saum passt nicht ins Bild')
            t = t.copy(); q = (lambda z: z[..., None]) if t.ndim == 3 else (lambda z: z)
            g = np.clip((rampe(0, sx)[None, :] + r[:, :sx] - .5) * 3 + .5, 0, 1); t[:, :sx] = t[:, :sx] * q(g) + t[:, c:c + sx] * q(1 - g); t = t[:, :c]
            g = np.clip((rampe(0, sy)[:, None] + r[:sy, :c] - .5) * 3 + .5, 0, 1); t[:sy] = t[:sy] * q(g) + t[d:d + sy] * q(1 - g); t = t[:d]
            if t.ndim == 3: return np.stack([nd.zoom(t[..., i], (n / d, n / c), order=1) for i in range(3)], -1)
            return nd.zoom(t, (n / d, n / c), order=1)
        return s.alle(tun)
    def eben(s, weite=.18, anteil=.7):
        """Nimmt großflächige Helligkeitsunterschiede zurück, damit man die Kachel nicht wiederkehren sieht."""
        m = s.f.mean((0, 1)); k = 16; g = s.f.reshape(2048 // k, k, 2048 // k, k, 3).mean((1, 3)); g = np.stack([nd.gaussian_filter(g[..., i], weite * 2048 / k, mode='wrap', truncate=2.5) for i in range(3)], -1)
        w = np.stack([np.asarray(Image.fromarray(np.pad(g[..., i], 2, mode='wrap')).resize((2048 + 4 * k, 2048 + 4 * k), Image.BICUBIC))[2 * k:-2 * k, 2 * k:-2 * k] for i in range(3)], -1); s.f = s.f * (m / np.maximum(w, 1e-4)) ** anteil; return s
    def satt(s, k): l = s.f @ np.array([.3, .59, .11], 'float32'); s.f = np.clip(l[..., None] + (s.f - l[..., None]) * k, 0, 1); return s
    def kontrast(s, k): m = s.f.mean((0, 1)); s.f = np.clip(m * (np.maximum(s.f, 1e-4) / m) ** k, 0, 1); return s
    def hohl(s, k=1.0): s.f = s.f * (np.clip(s.s, .02, 1) ** k)[..., None]; return s
    def aus_hoehe(s, tiefe):
        """Neigung aus der Höhe statt aus der Vorlage"""
        s.x = (np.roll(s.h, 1, 1) - np.roll(s.h, -1, 1)) * tiefe; s.y = (np.roll(s.h, -1, 0) - np.roll(s.h, 1, 0)) * tiefe; l = 1 / np.sqrt(s.x ** 2 + s.y ** 2 + 1); s.x = s.x * l; s.y = s.y * l; return s
    def misch(s, o, m):
        """Legt o nach der Maske m (0 bis 1) darüber."""
        for n in ('x', 'y', 'r', 'h', 's'): setattr(s, n, getattr(s, n) * (1 - m) + getattr(o, n) * m)
        s.f = s.f * (1 - m[..., None]) + o.f * m[..., None]; return s

def rauschen(n, fx, fy, saat, tief=1.0):
    """Kachelbares Rauschen: fx, fy = größte Frequenz je Kachel (Wellen quer und hochkant), nach außen weich abfallend; Mittel 0, Streuung 1."""
    rng = np.random.default_rng(saat); g = np.fft.rfft2(rng.standard_normal((n, n))); ky = np.fft.fftfreq(n) * n; kx = np.fft.rfftfreq(n) * n
    q = (kx[None, :] / fx) ** 2 + (ky[:, None] / fy) ** 2; g *= np.exp(-q) * (q + .02) ** (-.25 * tief); g[0, 0] = 0; r = np.fft.irfft2(g, (n, n)); return (r / r.std()).astype('float32')
def weich(a, b, v): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def eigen(farbe, hoehe, rau, tiefe):
    s = Stoff(); s.f = np.clip(farbe, 0, 1).astype('float32'); s.h = hoehe.astype('float32'); s.r = rau.astype('float32'); s.s = np.ones_like(s.h); return s.aus_hoehe(tiefe)
def grau(v): return np.repeat(v[..., None], 3, -1)

# ---- Rezepte -------------------------------------------------------------------------------------------------------------------------
def haar():
    n = 2048; fein = rauschen(n, 620, 7, 1, .6); str_ = rauschen(n, 120, 4, 2, .8); loc = rauschen(n, 22, 3, 3); h = .30 * fein + .5 * str_ + .7 * loc
    return eigen(grau(np.exp(.14 * fein + .17 * str_ + .13 * loc) * .3), h * .4, .55 - .05 * str_, 1.0)
def fell():
    n = 2048; fein = rauschen(n, 420, 46, 4, .4); mit = rauschen(n, 90, 20, 5, .6); gross = rauschen(n, 7, 5, 6); h = .5 * fein + .5 * mit
    return eigen(grau(np.exp(.17 * fein + .12 * mit + .10 * gross) * .3), h * .5, .62 - .04 * mit, .8)
def haut():
    n = 2048; pore = rauschen(n, 300, 300, 7, .2); fleck = rauschen(n, 9, 9, 8); fein = rauschen(n, 60, 60, 9); f = np.stack([np.exp(.012 * fleck + .015 * fein), np.exp(-.022 * fleck + .022 * fein), np.exp(-.026 * fleck + .022 * fein)], -1) * .3
    return eigen(f, pore * .12 + fein * .10, .55 + .06 * fein, .6)
def birke():
    n = 2048; papier = rauschen(n, 14, 90, 10, .7); gross = rauschen(n, 4, 6, 11); f = np.stack([.66 + .05 * papier + .03 * gross, .64 + .05 * papier + .02 * gross, .59 + .05 * papier], -1)
    a = rauschen(n, 26, 150, 12, .1) + .35 * rauschen(n, 5, 6, 13); poren = weich(1.35, 1.75, a); b = rauschen(n, 9, 22, 14, .4) + .5 * rauschen(n, 40, 60, 15); risse = weich(1.65, 2.05, b)
    dunkel = np.clip(poren * .75 + risse, 0, 1)[..., None]; f = f * (1 - dunkel) + np.array([.055, .045, .038]) * dunkel; h = .10 * papier - .5 * poren + risse * (.7 + .4 * rauschen(n, 90, 60, 16)); return eigen(f, h, .75 + .1 * risse, 1.2)
def silber():
    s = Stoff('Rock026').kontrast(1.15).satt(.6); n = 2048; w = rauschen(n, 5, 5, 20) * .5 + rauschen(n, 14, 14, 21) * .18; ader = 1 - weich(.02, .16, np.abs(w)); ader *= weich(-.35, .5, rauschen(n, 4, 4, 22)); haarl = (1 - weich(.0, .07, np.abs(rauschen(n, 17, 17, 23) * .5 + .3 * rauschen(n, 40, 40, 24)))) * weich(.2, 1.1, rauschen(n, 5, 5, 25)) * .7
    s.r = 1 - np.clip(np.maximum(ader, haarl), 0, 1); return s
def stroh():
    s = Stoff('reed_roof_04').ausschnitt(.04, .16, .72, .68).hohl(.5); return s.eben(.12, .8).kontrast(1.15)
def dach():
    s = Stoff('ThatchedRoof001A').hohl(1.0); o = Stoff('reed_roof_04').ausschnitt(.04, .16, .72, .68).eben(.10, .8); s.f = s.f / s.f.mean((0, 1)); o.f = o.f / o.f.mean((0, 1)); s.f = np.clip(s.f ** .9 * o.f ** .75 * .25, 0, 1); s.x = s.x * .8 + o.x * .6; s.y = s.y * .8 + o.y * .6; return s
def leinen(): s = Stoff('Fabric066').hohl(.6).kontrast(.55); s.x *= .5; s.y *= .5; return s
def leder():
    s = Stoff('Leather033A').satt(.6).kontrast(.30); s.x *= .55; s.y *= .55; s.r = s.r.mean() + (s.r - s.r.mean()) * .5; return s
def wams():   # gesteppt: senkrechte Bahnen mit eingezogenen Nähten
    n = 2048; s = Stoff('Fabric066').alle(lambda a: np.roll(a, 300, 0)); u = np.arange(n) / n * 8 % 1; bahn = np.sqrt(np.clip(1 - (2 * u - 1) ** 2, 0, 1))[None, :] * np.ones((n, 1)); falt = rauschen(n, 40, 60, 30) * .10 * (1 - bahn); h = bahn + falt
    s.x = s.x * .4 + (np.roll(h, 1, 1) - np.roll(h, -1, 1)) * 42; s.y = s.y * .4 + (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 42; l = 1 / np.sqrt(s.x ** 2 + s.y ** 2 + 1); s.x *= l; s.y *= l; s.f = s.f * (.35 + .65 * np.clip(bahn * 1.25, 0, 1))[..., None]; return s

BODEN = dict(
    wiese=lambda: Stoff('Grass004').hohl(.7).satt(.85),
    trift=lambda: Stoff('Ground003').hohl(.8).satt(.85),
    erde=lambda: Stoff('brown_mud_dry').hohl(.6),
    hof=lambda: Stoff('Ground072').hohl(.8),
    wald=lambda: Stoff('forest_leaves_02').hohl(.5).satt(.8),
    matsch=lambda: Stoff('brown_mud_03').hohl(.5),
    sand=lambda: Stoff('Ground080').hohl(.6),
    kiesel=lambda: Stoff('ganges_river_pebbles').hohl(.6))
BAU = dict(
    dach=dach, schindel=lambda: Stoff('roof_slates_02').hohl(.6), ziegel=lambda: Stoff('roof_09').hohl(.6).satt(.8),
    bretter=lambda: Stoff('Planks012').hohl(1.0).kontrast(1.1), balken=lambda: Stoff('Wood051').hohl(.8).kontrast(1.2),
    mauer=lambda: Stoff('Bricks113A').hohl(1.0).satt(.72).kontrast(.70), quader=lambda: Stoff('medieval_blocks_03').hohl(.7), putz=lambda: Stoff('Plaster006').hohl(.6).kontrast(1.3),
    stroh=stroh, borke=lambda: Stoff('Bark012').hohl(.8), kiefer=lambda: Stoff('pine_bark').hohl(.7), birke=birke, fels=lambda: Stoff('rock_boulder_dry').hohl(.7).satt(.8).eben(.05, .85).kontrast(.64), silber=silber, geflecht=lambda: Stoff('Wicker011B').hohl(.9))
KLEID = dict(
    leinen=leinen, wolle=lambda: Stoff('Fabric044').hohl(.6).satt(.4), wams=wams, leder=leder, kette=lambda: Stoff('Chainmail004').hohl(1.0),
    stahl=lambda: Stoff('Metal055A').kontrast(1.4), haut=haut, haar=haar, fell=fell, vlies=lambda: Stoff('curly_teddy_natural').hohl(1.0))
ALLE = {**BODEN, **BAU, **KLEID}

def klein(a): return a.reshape(N, a.shape[0] // N, N, a.shape[1] // N, *a.shape[2:]).mean((1, 3))
def rechne(name):
    s = ALLE[name](); s.eben() if name not in ('haar', 'dach') else s
    f = klein(s.f); m = f.mean((0, 1)); x, y, r, h = klein(s.x), klein(s.y), klein(s.r), klein(s.h)
    if name in BODEN: lo, hi = np.percentile(h, 1), np.percentile(h, 99); a = np.clip((h - lo) / max(1e-4, hi - lo), 0, 1)
    else: a = np.clip(1 - r, 0, 1)
    farbe = np.sqrt(np.clip(f / m, 0, 4) / 4); form = np.concatenate([x * .5 + .5, y * .5 + .5, a], 0); nr = list(ALLE).index(name); os.makedirs(ZIEL, exist_ok=True); b8 = lambda v: (np.clip(v, 0, 1) * 255 + .5).astype('uint8')
    groesse = 0
    for art, b, q in (('farbe', Image.fromarray(b8(farbe)), 84), ('form', Image.fromarray(b8(form)), 86)):
        o = io.BytesIO(); b.save(o, 'WEBP', quality=q, method=6); groesse += len(o.getvalue()); open(f'{ZIEL}/{nr:02d}-{name}.{art}', 'wb').write(o.getvalue())
    return name, nr, groesse, srgb(m), m, float(a.mean())

if __name__ == '__main__':
    namen = sys.argv[1:] or list(ALLE)
    with ProcessPoolExecutor(int(os.environ.get('KERNE', 3))) as ex:
        for name, nr, g, s, m, a in ex.map(rechne, namen): print(f'{nr:2d} {name:9s} {g/1024:6.0f} KB  Farbe #{"".join(f"{int(v*255):02x}" for v in s)}  linear ({m[0]:.3f}, {m[1]:.3f}, {m[2]:.3f})  dritter Kanal {a:.2f}', flush=True)
