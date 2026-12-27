"""
Schreibt Dreiecksnetze für das Spiel (formen/*.netz, gelesen von src/Art/Shapes.cs). Aufbau, alles little-endian und als Ganzes mit zlib gepackt:
Zahl der Teile; je Teil Name (Länge, UTF-8), Zahl der Ecken und Dreieckskanten, Kasten (6 float), Kasten der Bildlagen (4 float), Kennzeichen (1 = mit Knochen, 2 = mit Faltenkarte),
dann Lagen (3 × u16), Richtungen (3 × i8), Bildlagen (2 × u16), Farben (4 × u8), auf Wunsch Knochen (a, b, Gewicht von b: 3 × u8), bei Kennzeichen 2 die Nummer der Stofflage (u8) und die Lage in der Faltenkarte (2 × u16), Dreiecke (u16).
Achsen wie im Spiel: x nach rechts, y nach oben, z nach vorn.
"""
import os, struct, zlib
import numpy as np

ORT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'formen')

def teil(name, lage, richtung, dreiecke, uv=None, farbe=None, knochen=None):
    """lage und richtung (n, 3), dreiecke (m, 3), uv (n, 2), farbe (n, 4) von 0 bis 1, knochen (a (n), b (n), Gewicht (n))."""
    return dict(name=name, p=np.asarray(lage, np.float64), n=np.asarray(richtung, np.float64), t=np.asarray(dreiecke, np.int64), uv=uv, c=farbe, k=knochen)

def verschmelzen(t):
    """Fasst gleiche Ecken zusammen."""
    n = len(t['p']); sp = [np.round(t['p'] * 1e5), np.round(t['n'] * 60)]; sp += [np.round(t['uv'] * 8192)] if t['uv'] is not None else []; sp += [np.round(t['c'] * 255)] if t['c'] is not None else []; sp += [np.stack([t['k'][0], t['k'][1], np.round(t['k'][2] * 255)], 1)] if t['k'] is not None else []; sp += [np.round(t['f'] * 65535)] if 'f' in t else []
    _, erste, neu = np.unique(np.hstack(sp), axis=0, return_index=True, return_inverse=True); neu = neu.ravel(); t['t'] = neu[t['t']]; t['t'] = t['t'][(t['t'][:, 0] != t['t'][:, 1]) & (t['t'][:, 1] != t['t'][:, 2]) & (t['t'][:, 0] != t['t'][:, 2])]
    for k in ('p', 'n', 'uv', 'c', 'f'): t[k] = t[k][erste] if t.get(k) is not None else None
    t['k'] = tuple(x[erste] for x in t['k']) if t['k'] is not None else None; return t

def schreibe(datei, teile):
    o = [struct.pack('<i', len(teile))]
    for t in teile:
        t = verschmelzen(t); n = len(t['p']); assert n < 65536, f"{t['name']}: zu viele Ecken"
        lo, hi = t['p'].min(0), t['p'].max(0); w = np.maximum(hi - lo, 1e-9); uv = t['uv'] if t['uv'] is not None else np.zeros((n, 2)); ul, uh = uv.min(0), uv.max(0); uw = np.maximum(uh - ul, 1e-9); c = t['c'] if t['c'] is not None else np.ones((n, 4)); name = t['name'].encode()
        o += [struct.pack('<B', len(name)), name, struct.pack('<ii', n, t['t'].size), struct.pack('<10f', *lo, *hi, *ul, *uh), struct.pack('<B', (1 if t['k'] is not None else 0) | (2 if t.get('f') is not None else 0))]
        o += [np.round((t['p'] - lo) / w * 65535).astype('<u2').tobytes(), np.clip(np.round(t['n'] / np.maximum(np.linalg.norm(t['n'], axis=1, keepdims=True), 1e-9) * 127), -127, 127).astype('i1').tobytes(), np.round((uv - ul) / uw * 65535).astype('<u2').tobytes(), np.clip(np.round(c * 255), 0, 255).astype('u1').tobytes()]
        if t['k'] is not None: o.append(np.stack([t['k'][0], t['k'][1], np.clip(np.round(t['k'][2] * 255), 0, 255)], 1).astype('u1').tobytes())
        if t.get('f') is not None: o += [struct.pack('<B', t['lage']), np.clip(np.round(t['f'] * 65535), 0, 65535).astype('<u2').tobytes()]
        o.append(t['t'].astype('<u2').tobytes())
    os.makedirs(ORT, exist_ok=True); roh = b''.join(o); pfad = f'{ORT}/{datei}.netz'; open(pfad, 'wb').write(zlib.compress(roh, 9)); print(f"{datei}: {len(teile)} Teile, {sum(len(t['t']) for t in teile)} Dreiecke, {os.path.getsize(pfad) // 1024} KB", flush=True)
