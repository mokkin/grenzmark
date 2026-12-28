"""Liest Bewegungsaufnahmen (BVH) und rechnet daraus Gelenklagen in Spielrichtung.

Quelle: Carnegie Mellon Graphics Lab Motion Capture Database (mocap.cs.cmu.edu),
frei verwendbar, BVH-Fassung von B. Hahne. Spielrichtung: x rechts, y hoch, z vorn.
"""
import numpy as np

from quellen import bewegung


class Aufnahme:
    """Alle Gelenke einer Aufnahme: Lage `p[name]` (Bilder × 3) und Drehung `r[name]` (Bilder × 3 × 3)."""

    def __init__(self, name, jedes=2):
        text = open(bewegung(name)).read()
        kopf, rest = text.split("MOTION")
        self.name, self.eltern, self.versatz, kanaele, stapel, letzter = name, {}, {}, [], [], None
        for zeile in kopf.split("\n"):
            w = zeile.split()
            if not w:
                continue
            if w[0] in ("ROOT", "JOINT"):
                letzter = w[1]
                self.eltern[letzter] = stapel[-1] if stapel else None
            elif w[0] == "End":
                letzter = (stapel[-1] or "") + "Ende"
                self.eltern[letzter] = stapel[-1]
            elif w[0] == "OFFSET":
                self.versatz[letzter] = np.array([float(x) for x in w[1:4]])
            elif w[0] == "CHANNELS":
                kanaele.append((letzter, w[2:]))
            elif w[0] == "{":
                stapel.append(letzter)
            elif w[0] == "}":
                stapel.pop()
        zeilen = rest.strip().split("\n")
        werte = np.array([[float(x) for x in z.split()] for z in zeilen[2:] if z.strip()])
        self.takt = float(zeilen[1].split()[-1]) * jedes
        werte = werte[1::jedes]                     # das erste Bild ist die Grundhaltung
        n = len(werte)
        self.n = n
        lokal, ort, sp = {}, {}, 0
        for g, ks in kanaele:
            m = np.tile(np.eye(3), (n, 1, 1))
            for k in ks:
                v = werte[:, sp]
                sp += 1
                if k.endswith("position"):
                    ort.setdefault(g, np.zeros((n, 3)))[:, "XYZ".index(k[0])] = v
                else:
                    m = m @ dreh("XYZ".index(k[0]), np.radians(v))
            lokal[g] = m
        p, r = {}, {}
        for g, e in self.eltern.items():
            if e is None:
                p[g] = ort[g] + self.versatz[g]
                r[g] = lokal[g]
            else:
                p[g] = p[e] + np.einsum("nij,j->ni", r[e], self.versatz[g])
                r[g] = r[e] @ lokal[g] if g in lokal else r[e]
        # Spielrichtung: x nach rechts
        s = np.diag([-1.0, 1, 1])
        self.p = {g: q @ s for g, q in p.items()}
        self.r = {g: s @ q @ s for g, q in r.items()}
        bein = lambda a: np.linalg.norm(self.versatz[a + "Leg"]) + np.linalg.norm(self.versatz[a + "Foot"])
        self.bein = (bein("Left") + bein("Right")) / 2
        self.schenkel = (np.linalg.norm(self.versatz["LeftLeg"]) + np.linalg.norm(self.versatz["RightLeg"])) / 2
        self.boden = min(np.percentile(self.p[f + "ToeBase"][:, 1], 3) for f in ("Left", "Right"))


def dreh(achse, w):
    c, s, n = np.cos(w), np.sin(w), len(w)
    m = np.zeros((n, 3, 3))
    a, b = [(1, 2), (2, 0), (0, 1)][achse]
    m[:, achse, achse] = 1
    m[:, a, a], m[:, b, b], m[:, a, b], m[:, b, a] = c, c, -s, s
    return m


def glatt(x, breite):
    """Weicht eine Reihe (Bilder zuerst) mit einem Glockenfenster auf."""
    if breite <= 0:
        return x
    k = int(3 * breite + 1)
    g = np.exp(-0.5 * (np.arange(-k, k + 1) / breite) ** 2)
    g /= g.sum()
    y = np.concatenate([np.repeat(x[:1], k, 0), x, np.repeat(x[-1:], k, 0)])
    return np.apply_along_axis(lambda s: np.convolve(s, g, "valid"), 0, y)
