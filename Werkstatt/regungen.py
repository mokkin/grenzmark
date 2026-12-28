"""Überträgt Bewegungsaufnahmen auf die Menschen des Spiels und legt sie in formen/regungen.netz ab.

    python regungen.py            alles rechnen und packen
    python regungen.py gehen …    nur prüfen, was genannt ist (Maße ausgeben, nichts schreiben)

Jede Regung ist eine Reihe von Haltungen in gleichen Abständen. Gangarten sind ein Doppelschritt, der sich
schließt: Während ein Fuß trägt, rollt er ohne jedes Rutschen über Ferse, Sohle und Ballen ab.
"""
import os
import struct
import sys
import zlib
import numpy as np
from scipy.interpolate import PchipInterpolator
from aufnahme import Aufnahme, dreh, glatt

ZIEL = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "formen", "regungen.netz")

# ---- Körpermaße der Spielfigur (src/Art/Natural.cs, Ruhelage)
BEIN1, BEIN2, SOHLE, HUB = .18502, .17501, .036, .08
HUEFTE, BRUST, KOPF = np.array([0, .33, 0]), np.array([0, .4, 0]), np.array([0, .593, 0])
ARM1, ARM2 = np.hypot(.0132, .14), np.hypot(.0058, .135)
SCHULTER = {1: np.array([.094, .553, 0]), -1: np.array([-.094, .553, 0])}
LEISTE = {1: np.array([.048, .31, 0]), -1: np.array([-.048, .31, 0])}
GRIFF = np.array([.0015, -.0273, .0089])                    # Griffmitte vom Handgelenk aus
FERSE, BALLEN, TIEF = -.029, .056, -.037                    # Schuh: Ferse, Ballen, Sohle vom Knöchel aus
SEITE = {1: "Right", -1: "Left"}

# Reihenfolge der Werte je Haltung; Teiler: Winkel feiner als ein achtzigstel Grad braucht niemand
FELDER = ("Hip", 3), ("HipA", 3), ("ChestA", 3), ("HeadA", 3), ("FootR", 3), ("FootL", 3), ("ToeR", 1), ("ToeL", 1), ("TurnR", 1), ("TurnL", 1), \
    ("KneeR", 3), ("KneeL", 3), ("R", 3), ("L", 3), ("RD", 3), ("LD", 3), ("ElbowR", 3), ("ElbowL", 3), ("Tilt", 1)
WINKEL = {"HipA", "ChestA", "HeadA", "ToeR", "ToeL", "TurnR", "TurnL", "Tilt"}


# ------------------------------------------------------------ Rechenhilfen
def norm(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def rot(p, y=0, r=0):
    """Wie Xf.Rot im Spiel: erst kippen, dann neigen, dann drehen (Grad)."""
    p, y, r = (np.radians(np.atleast_1d(np.asarray(q, float))) for q in np.broadcast_arrays(p, y, r))
    n = len(p)
    X, Y, Z = np.zeros((n, 3, 3)), np.zeros((n, 3, 3)), np.zeros((n, 3, 3))
    X[:, 0, 0] = Y[:, 1, 1] = Z[:, 2, 2] = 1
    X[:, 1, 1], X[:, 2, 1], X[:, 1, 2], X[:, 2, 2] = np.cos(p), np.sin(p), -np.sin(p), np.cos(p)
    Y[:, 0, 0], Y[:, 2, 0], Y[:, 0, 2], Y[:, 2, 2] = np.cos(y), -np.sin(y), np.sin(y), np.cos(y)
    Z[:, 0, 0], Z[:, 1, 0], Z[:, 0, 1], Z[:, 1, 1] = np.cos(r), np.sin(r), -np.sin(r), np.cos(r)
    return Y @ X @ Z


def winkel(m):
    """Umkehrung von rot(): Neigung, Drehung, Kippung in Grad."""
    return np.degrees(np.stack([np.arcsin(np.clip(-m[..., 1, 2], -1, 1)), np.arctan2(m[..., 0, 2], m[..., 2, 2]), np.arctan2(m[..., 1, 0], m[..., 1, 1])], -1))


def stetig(w):
    """Entfernt Sprünge um 360 Grad und legt die Reihe um null."""
    w = np.degrees(np.unwrap(np.radians(w), axis=0))
    return w - 360 * np.round(np.mean(w, 0) / 360)


def mal(m, v):
    return np.einsum("nij,nj->ni", m, np.broadcast_to(v, (len(m), 3)))


def weich(a, b, x):
    x = np.clip((x - a) / (b - a), 0, 1)
    return x * x * (3 - 2 * x)


# ------------------------------------------------------------ Körper übertragen
class Koerper:
    """Rechnet einen Abschnitt einer Aufnahme auf die Spielfigur um. `ruhe` = Zeitraum, in dem die Person aufrecht steht."""

    def __init__(self, a, bilder, blick, ruhe=None, ruhewinkel=None, spiegeln=False, mitte=None):
        self.a, n = a, len(bilder)
        D = blick if np.ndim(blick) == 3 else np.tile(blick, (n, 1, 1))
        M = (a.p["LeftUpLeg"] + a.p["RightUpLeg"])[bilder] / 2
        self.s = s = (BEIN1 + BEIN2) / a.bein
        ort = np.zeros((n, 3)) if mitte is None else mitte[bilder] * [1, 0, 1]
        P = lambda g: np.einsum("nij,nj->ni", D, a.p[g][bilder] - ort) * s
        self.knoechel = np.median(np.minimum(a.p["LeftFoot"][:, 1], a.p["RightFoot"][:, 1])) if ruhe is None else np.mean([a.p[f + "Foot"][ruhe, 1].mean() for f in ("Left", "Right")])
        y0 = SOHLE - self.knoechel * s
        hoch = np.array([0, y0, 0])
        # Drehungen gegen die aufrechte Haltung derselben Person
        neutral = {}
        for g in ("Hips", "Spine1", "Head"):
            if ruhe is not None:
                q = (a.p["LeftUpLeg"] - a.p["RightUpLeg"])[ruhe].mean(0)
                D0 = dreh(1, np.array([np.arctan2(-q[2], -q[0])]))[0]
                w = winkel((D0 @ a.r[g][ruhe])).mean(0)
                w[1] = w[1] if g == "Hips" else 0
            else:
                w = np.zeros(3)
            if ruhewinkel and g in ruhewinkel:
                w = np.array(ruhewinkel[g], float)
            neutral[g] = rot(*w)[0]
        R = {g: D @ a.r[g][bilder] @ neutral[g].T for g in neutral}
        self.RH, self.RC, self.RK = R["Hips"], R["Spine1"], R["Head"]
        self.M = P("LeftUpLeg") / 2 + P("RightUpLeg") / 2 + hoch
        self.fuss = {i: P(SEITE[i] + "Foot") + hoch for i in (1, -1)}
        self.ballen = {i: P(SEITE[i] + "ToeBase") + hoch for i in (1, -1)}
        self.knie = {i: P(SEITE[i] + "Leg") + hoch for i in (1, -1)}
        self.leiste = {i: P(SEITE[i] + "UpLeg") + hoch for i in (1, -1)}
        d = lambda x, y: norm(P(y) - P(x))
        self.oberarm = {i: d(SEITE[i] + "Arm", SEITE[i] + "ForeArm") for i in (1, -1)}
        self.unterarm = {i: d(SEITE[i] + "ForeArm", SEITE[i] + "Hand") for i in (1, -1)}
        self.daumen = {i: mal(D @ a.r[SEITE[i] + "Hand"][bilder], np.array([0, 0, 1.0])) for i in (1, -1)}
        flach = [np.degrees(np.arctan2(-(self.ballen[i] - self.fuss[i])[:, 1], np.linalg.norm((self.ballen[i] - self.fuss[i])[:, [0, 2]], axis=1))) for i in (1, -1)]
        if ruhe is not None:
            v = [(a.p[SEITE[i] + "ToeBase"] - a.p[SEITE[i] + "Foot"])[ruhe].mean(0) for i in (1, -1)]
            self.flach = {i: np.degrees(np.arctan2(-q[1], np.hypot(q[0], q[2]))) for i, q in zip((1, -1), v)}
        else:
            self.flach = {i: np.percentile(f, 35) for i, f in zip((1, -1), flach)}
        self.zehe = {i: f - self.flach[i] for i, f in zip((1, -1), flach)}
        self.dreh = {}
        for i in (1, -1):
            v = self.ballen[i] - self.fuss[i]
            gut = np.abs(self.zehe[i]) < 28
            w = np.degrees(np.arctan2(v[:, 0], v[:, 2]))
            if gut.sum() < 3:
                self.dreh[i] = np.full(n, 6.0 * i)
                continue
            m = np.degrees(np.arctan2(np.sin(np.radians(w[gut])).mean(), np.cos(np.radians(w[gut])).mean()))
            w = m + (w - m + 180) % 360 - 180
            self.dreh[i] = np.interp(np.arange(n), np.arange(n)[gut], w[gut])
        if spiegeln:
            self._spiegeln()

    def _spiegeln(self):
        S = np.diag([-1.0, 1, 1])
        for k in ("RH", "RC", "RK"):
            setattr(self, k, S @ getattr(self, k) @ S)
        self.M = self.M @ S
        for k in ("fuss", "ballen", "knie", "leiste", "oberarm", "unterarm", "daumen"):
            q = getattr(self, k)
            setattr(self, k, {i: q[-i] @ S for i in (1, -1)})
        self.zehe = {i: self.zehe[-i] for i in (1, -1)}
        self.dreh = {i: -self.dreh[-i] for i in (1, -1)}

    def haltung(self, amkoerper=False):
        """Werte in der Reihenfolge von FELDER; amkoerper: Hände bezogen auf den aufrechten Oberkörper statt auf den Raum."""
        o, RH, RC = {}, self.RH, self.RC
        n = len(RH)
        C = np.transpose(RH, (0, 2, 1)) @ RC
        o["Hip"] = self.M - np.array([0, .41, 0]) - mal(RH, np.array([0, -.02, 0]))
        o["HipA"], o["ChestA"] = stetig(winkel(RH)), stetig(winkel(C))
        k = stetig(winkel(self.RK))
        k[:, 0] -= .3 * (o["HipA"][:, 0] + o["ChestA"][:, 0])
        o["HeadA"] = k
        huefte = np.array([0, HUB, 0]) + o["Hip"] + HUEFTE
        brust = huefte + mal(RH, BRUST - HUEFTE)
        for i, S in ((1, "R"), (-1, "L")):
            o["Foot" + S], o["Toe" + S], o["Turn" + S] = self.fuss[i], self.zehe[i][:, None], self.dreh[i][:, None]
            achse = norm(self.fuss[i] - self.leiste[i])
            q = self.knie[i] - self.leiste[i]
            o["Knee" + S] = norm(q - achse * (q * achse).sum(1, keepdims=True) + np.array([0, 0, 1e-4]))
            sch = brust + mal(RC, SCHULTER[i] - BRUST)
            el = sch + self.oberarm[i] * ARM1
            hg = el + self.unterarm[i] * ARM2
            z = self.daumen[i]
            y = -self.unterarm[i]
            z = norm(z - y * (z * y).sum(1, keepdims=True) * .75)      # Faust um einen Schaft: fast quer zum Unterarm
            y = norm(y - z * (y * z).sum(1, keepdims=True))
            griff = hg + y * GRIFF[1] + z * GRIFF[2]
            achse = norm(hg - sch)
            pol = norm(el - sch - achse * ((el - sch) * achse).sum(1, keepdims=True))
            if amkoerper:
                zurueck = np.transpose(RC, (0, 2, 1))
                griff = mal(zurueck, griff - brust) + BRUST + np.array([0, HUB, 0])
                z, pol = mal(zurueck, z), mal(zurueck, pol)
            o[S], o[S + "D"], o["Elbow" + S] = griff, z, pol
        return o


def erreichbar(o, hoch=None):
    """Senkt die Hüfte, wo ein Bein sonst nicht bis zum Fuß reicht."""
    n = len(o["Hip"])
    RH = rot(*o["HipA"].T)
    tief = np.zeros(n)
    for i, S in ((1, "R"), (-1, "L")):
        for _ in range(3):
            a = np.array([0, HUB, 0]) + o["Hip"] + HUEFTE + mal(RH, LEISTE[i] - HUEFTE) - np.outer(tief, [0, 1, 0])
            d = a - o["Foot" + S]
            weit = np.hypot(d[:, 0], d[:, 2])
            darf = np.sqrt(np.maximum((BEIN1 + BEIN2 - .0035) ** 2 - weit ** 2, 0))
            tief += np.maximum(0, d[:, 1] - darf)
    return tief


# ------------------------------------------------------------ Gangarten
def abrollen(zehe):
    """Lage des Knöchels über dem festen Fußpunkt: Höhe und Vorlauf gegenüber der flach stehenden Sohle."""
    w = np.radians(zehe)
    punkt = np.where(zehe > 0, BALLEN, FERSE)
    y = -(np.cos(w) * TIEF - np.sin(w) * punkt)
    z = punkt - (np.cos(w) * punkt + np.sin(w) * TIEF)
    return y, z - (0 - 0)


def gang(name, von=None, bis=None, n=40, schritt=None, gleich=True, ruhewinkel=None, neigung=0, spur=.03, aufrecht=None, heben=0, vor=0):
    """Ein Doppelschritt aus einer Geh- oder Laufaufnahme; Phase 0 = der rechte Fuß setzt auf."""
    a = Aufnahme(name)
    hz = 1 / a.takt
    M = (a.p["LeftUpLeg"] + a.p["RightUpLeg"]) / 2
    fahrt = glatt(M, hz * .28)
    v = np.gradient(fahrt, axis=0) * hz
    tempo = np.hypot(v[:, 0], v[:, 2])
    r = {}
    for i in (1, -1):
        q = a.p[SEITE[i] + "Foot"] - M
        r[i] = (q[:, 0] * v[:, 0] + q[:, 2] * v[:, 2]) / np.maximum(tempo, 1e-3)
    # Fuß ganz vorn = kurz vor dem Aufsetzen
    def vorn(x):
        x = glatt(x, hz * .025)
        k = int(hz * .18)
        return [j for j in range(2, a.n - 2) if x[j] >= x[max(0, j - k):j + k + 1].max() - 1e-9 and x[j] > .3 * x.max()]
    # Boden trägt, solange Ferse oder Ballen stillstehen
    fest = {}
    for i in (1, -1):
        v2 = [np.linalg.norm(np.gradient(glatt(a.p[SEITE[i] + g], hz * .012), axis=0), axis=1) * hz for g in ("Foot", "ToeBase")]
        fest[i] = ((np.minimum(*v2) < .55 * np.maximum(tempo, 1)) & (a.p[SEITE[i] + "ToeBase"][:, 1] - a.boden < .13 * a.bein)).astype(float)
    ev = vorn(r[1])
    i0, i1 = int((von or 0) * hz), int((bis or 1e9) * hz)
    paare = [(p, q) for p, q in zip(ev[:-1], ev[1:]) if p >= i0 and q <= i1 and .4 < (q - p) / hz < 2.2]
    spiegel = False
    if not paare:                                   # kurze Aufnahme: vom linken Fuß an
        ev = vorn(r[-1])
        paare = [(p, q) for p, q in zip(ev[:-1], ev[1:]) if p >= i0 and q <= i1 and .4 < (q - p) / hz < 2.2]
        spiegel = True
    if not paare:
        raise SystemExit(f"{name}: kein ganzer Doppelschritt")
    summe, gewicht, T, W = None, 0, [], []
    fein = 160
    for p, q in paare:
        # Fahrtrichtung über den ganzen Doppelschritt, die Mitte fährt gleichmäßig mit
        weg = M[q] - M[p]
        D = dreh(1, np.array([-np.arctan2(weg[0], weg[2])]))[0]
        t = np.arange(p, q + 1)
        gleichm = M[p] + np.outer((np.arange(a.n) - p) / (q - p), weg)
        versatz = (M[t] - gleichm[t]).mean(0)
        koerper = Koerper(a, t, D, ruhewinkel=ruhewinkel, mitte=gleichm + versatz, spiegeln=spiegel)
        o = koerper.haltung(amkoerper=True)
        neu = {}
        for k, x in o.items():
            u = np.linspace(0, len(t) - 1, fein, endpoint=False)
            y = np.stack([np.interp(u, np.arange(len(t)), x[:, c]) for c in range(x.shape[1])], 1)
            # Anfang und Ende schließen
            sprung = x[-1] - x[0]
            y = y - np.outer(np.arange(fein) / fein - .5, sprung)
            neu[k] = y
        for i, F in ((1, "FestR"), (-1, "FestL")):
            neu[F] = np.interp(np.linspace(0, len(t) - 1, fein, endpoint=False), np.arange(len(t)), fest[-i if spiegel else i][t])[:, None]
        summe = neu if summe is None else {k: summe[k] + neu[k] for k in neu}
        gewicht += 1
        T.append((q - p) / hz)
        W.append(np.hypot(weg[0], weg[2]) * koerper.s)
    o = {k: x / gewicht for k, x in summe.items()}
    T, W = np.mean(T), np.mean(W)
    fest = {1: o.pop("FestR")[:, 0], -1: o.pop("FestL")[:, 0]}
    if gleich:                                      # linke und rechte Seite angleichen
        halb = fein // 2
        def dreh_um(k, x):
            f = np.array([-1.0, 1, 1]) if k not in WINKEL else np.array([1.0, -1, -1])
            if x.shape[1] == 1:
                f = np.array([1.0]) if k.startswith("Toe") else np.array([-1.0])
            return np.roll(x, halb, 0) * f
        gegen = {"R": "L", "L": "R", "RD": "LD", "LD": "RD"}
        def partner(k):
            return gegen.get(k) or (k[:-1] + gegen[k[-1]] if k[-1] in "RL" and k not in ("Hip",) and k[:-1] in ("Foot", "Toe", "Turn", "Knee", "Elbow") else k)
        o = {k: (x + dreh_um(k, o[partner(k)])) / 2 for k, x in o.items()}
        fest = {i: (fest[i] + np.roll(fest[-i], halb)) / 2 for i in (1, -1)}
    for k, x in o.items():                          # leicht glätten, ringförmig
        o[k] = np.roll(glatt(np.concatenate([x[-20:], x, x[:20]]), 1.6)[20:-20], 0, 0)
    S = W if schritt is None else schritt
    k = S / W
    # ---- Stand suchen: Der Fuß wandert gegenüber der Hüfte gleichmäßig zurück
    ph = np.arange(fein) / fein
    stand = {}
    for i, F in ((1, "R"), (-1, "L")):
        traegt = fest[i] >= .5
        # längster zusammenhängender Bogen
        best, lauf, start = (0, 0), 0, 0
        for j in range(2 * fein):
            if traegt[j % fein]:
                if lauf == 0:
                    start = j
                lauf += 1
                if lauf > best[0] and lauf <= fein:
                    best = (lauf, start)
            else:
                lauf = 0
        stand[i] = (best[1] % fein, best[0])
    # Phase 0 = rechter Fuß setzt auf
    los = stand[1][0]
    o = {q: np.roll(x, -los, 0) for q, x in o.items()}
    duty = np.mean([s[1] for s in stand.values()]) / fein
    for i, F in ((1, "R"), (-1, "L")):
        anfang = (stand[i][0] - los) % fein
        p = (ph - anfang / fein) % 1
        lang = stand[i][1] / fein
        w = np.clip(o["Toe" + F][:, 0], -24, 66)
        an = p < lang
        # flache Sohle in der Mitte des Standes
        mitte = weich(0, .12, p / lang) * (1 - weich(.52, .72, p / lang)) * an
        w = np.where(an, w * (1 - mitte), w)
        w = np.where(an & (p / lang < .5), np.minimum(w, 0), np.where(an, np.maximum(w, 0), w))
        y, z = abrollen(w)
        rz = o["Foot" + F][:, 2] * k
        # Lage des Standpunkts: bestes Mittel gegenüber der Aufnahme
        Z0 = np.mean((rz - z + S * p)[an])
        zs, ys = Z0 + z - S * p, y
        u = (p - lang) / (1 - lang)
        # Schwungphase: Aufnahme, an beiden Enden an den Stand angeschlossen
        j1 = np.argmin(np.where(an, 9, p))                         # erstes Bild in der Luft
        wert = lambda x, q: np.interp(q % 1, np.concatenate([np.sort(p), [1]]), np.concatenate([x[np.argsort(p)], [x[np.argsort(p)][0]]]))
        def ende(q):
            wq = wert(w, q)
            yq, zq = abrollen(np.array([wq]))
            return Z0 + zq[0] - S * q, yq[0]
        ez, ey = ende(lang - 1e-6)
        az, ay = Z0 + abrollen(np.array([wert(w, 0)]))[1][0], abrollen(np.array([wert(w, 0)]))[0][0]
        d0z, d0y = ez - wert(rz, lang), ey - wert(o["Foot" + F][:, 1], lang)
        d1z, d1y = az - wert(rz, 1 - 1e-6), ay - wert(o["Foot" + F][:, 1], 1 - 1e-6)
        g = weich(0, 1, u)
        zl = rz + d0z * (1 - g) + d1z * g
        yl = o["Foot" + F][:, 1] + d0y * (1 - weich(0, .6, u)) + d1y * weich(.4, 1, u)
        yb, _ = abrollen(w)
        yl = np.maximum(yl, yb + .002 * np.sin(np.pi * np.clip(u, 0, 1)))        # nie durch den Boden
        o["Foot" + F] = np.stack([o["Foot" + F][:, 0], np.where(an, ys, yl), np.where(an, zs, zl)], 1)
        o["Toe" + F] = w[:, None]
    breit = np.abs(o["FootR"][:, 0][ph < duty].mean())
    for F, q in (("R", 1), ("L", -1)):
        o["Foot" + F][:, 0] += q * max(0, spur - breit)
        m = o["Turn" + F][:, 0]
        o["Turn" + F][:, 0] = np.clip(m.mean() + (m - m.mean()) * .4, -4, 14) if q > 0 else np.clip(m.mean() + (m - m.mean()) * .4, -14, 4)
    o["HipA"][:, 0] += neigung * .35
    o["ChestA"][:, 0] += neigung * .65
    o["Hip"][:, 1] += heben
    for F in "RL":
        o["Foot" + F][:, 2] += vor
    if aufrecht:
        # Die Aufnahmen beugen das Standbein durchweg um gut fünfzehn Grad zu viel (Lage des Hüftgelenks im Messanzug):
        # Hüfthöhe neu aus dem Standbein, das beim Aufsetzen kurz nachgibt und sich dann streckt
        j = int(round(stand[1][0] - los)) % fein                    # beim Aufsetzen rechts steht der Körper mitten zwischen den Füßen
        mitte = (o["FootR"][j, 2] + o["FootL"][j, 2]) / 2
        for F in "RL":
            o["Foot" + F][:, 2] -= mitte
        beuge = np.interp(ph / duty, [0, .22, .5, .78, 1], aufrecht)
        RH = rot(*o["HipA"].T)
        grenze = np.full(fein, 9.0)
        for i, F in ((1, "R"), (-1, "L")):
            anfang = (stand[i][0] - los) % fein
            f = np.roll(np.where(ph < duty, beuge, np.nan), anfang)
            lang = np.sqrt(BEIN1 ** 2 + BEIN2 ** 2 + 2 * BEIN1 * BEIN2 * np.cos(np.radians(f)))
            versatz = HUEFTE + mal(RH, LEISTE[i] - HUEFTE) + np.array([0, HUB, 0])
            d = o["Foot" + F] - o["Hip"] - versatz
            hoehe = o["Foot" + F][:, 1] + np.sqrt(np.maximum(lang ** 2 - d[:, 0] ** 2 - d[:, 2] ** 2, .04)) - versatz[:, 1]
            grenze = np.fmin(grenze, hoehe)
        neu = np.where(grenze < 5, grenze, o["Hip"][:, 1])
        o["Hip"][:, 1] = glatt(np.concatenate([neu] * 3), 7)[fein:2 * fein]
    tief = erreichbar(o)
    if tief.max() > 0:                              # Hüfte weich absenken, nicht ruckweise
        t3 = np.concatenate([tief] * 3)
        huelle = np.array([t3[fein + j - 14:fein + j + 15].max() for j in range(fein)])
        o["Hip"][:, 1] -= np.maximum(tief, glatt(np.concatenate([huelle] * 3), 6)[fein:2 * fein])
    # auf n Haltungen ausdünnen
    j = np.arange(n) * fein / n
    aus = {}
    for q, x in o.items():
        r3 = np.concatenate([x, x[:1]])
        aus[q] = np.stack([np.interp(j, np.arange(fein + 1), r3[:, c]) for c in range(x.shape[1])], 1)
    print(f"{name}: {gewicht} Doppelschritte, {T:.2f} s, Weg {W:.3f} Felder (Tempo {W / T:.2f}), trägt {duty:.2f}, Hüfte {aus['Hip'][:, 1].min():.3f}…{aus['Hip'][:, 1].max():.3f}, Absenkung {tief.max():.3f}, Fuß vorn {aus['FootR'][:, 2].max():.3f} hinten {aus['FootR'][:, 2].min():.3f}, Hub {aus['FootR'][:, 1].max():.3f}")
    return dict(werte=aus, ring=True, dauer=T, weg=S, stand=duty)


# ------------------------------------------------------------ Arbeit, Kampf, Fallen
def drehvektor(a, b):
    """Kürzeste Drehung von a nach b als Vektor (Achse mal Winkel)."""
    a, b = norm(a), norm(b)
    k = np.cross(a, b)
    s, c = np.linalg.norm(k), a @ b
    if s < 1e-6:
        return np.zeros(3)
    return k / s * np.arctan2(s, c)


def gedreht(v, w):
    """Dreht die Reihe v um die Vektoren w."""
    th = np.linalg.norm(w, axis=1, keepdims=True)
    k = w / np.maximum(th, 1e-9)
    return v * np.cos(th) + np.cross(k, v) * np.sin(th) + k * (k * v).sum(1, keepdims=True) * (1 - np.cos(th))


def zwischen(p, stellen, werte, ring):
    """Weicher Übergang zwischen festgelegten Werten; `stellen` aufsteigend, bei ring in 0…1."""
    s, w = np.array(stellen, float), np.array(werte, float)
    if ring:
        s, w = np.concatenate([s - 1, s, s + 1]), np.concatenate([w, w, w])
    if len(s) == 1:
        return np.tile(w[0], (len(p), 1))
    return PchipInterpolator(s, w)(np.clip(p, s[0], s[-1]))


def fuesse_fest(o, hz, ruhig=.10, kurz=.13):
    """Stehende Füße stehen wirklich: Der Ballen bleibt auf seinem Fleck, die Ferse darf sich heben."""
    n = len(o["Hip"])
    for F in "RL":
        w, y = o["Toe" + F][:, 0].copy(), o["Turn" + F][:, 0]
        punkt = o["Foot" + F] + mal(rot(w, y), np.array([0, TIEF, BALLEN]))
        v = np.linalg.norm(np.gradient(glatt(punkt, hz * .02), axis=0), axis=1) * hz
        steht = (v < ruhig) & (punkt[:, 1] < .035)
        lauf, j = [], 0
        while j < n:
            if steht[j]:
                k = j
                while k + 1 < n and steht[k + 1]:
                    k += 1
                if (k - j + 1) / hz >= kurz or j == 0 or k == n - 1:
                    lauf.append((j, k))
                j = k + 1
            else:
                j += 1
        if not lauf:
            j = int(np.argmin(v))
            lauf = [(j, j)]
        # zusammenlegen, was am selben Fleck steht
        fleck = []
        for j, k in lauf:
            m = np.median(punkt[j:k + 1], 0) * [1, 0, 1]
            if fleck and np.linalg.norm(m - fleck[-1][2]) < .02 and (j - fleck[-1][1]) / hz < .5:
                j0, _, m0 = fleck[-1]
                fleck[-1] = (j0, k, (m + m0) / 2)
            else:
                fleck.append((j, k, m))
        korr, dreh_, an = np.zeros((n, 3)), np.zeros(n), np.zeros(n, bool)
        for j, k, m in fleck:
            korr[j:k + 1] = m - punkt[j:k + 1]
            dreh_[j:k + 1] = np.median(y[j:k + 1]) - y[j:k + 1]
            an[j:k + 1] = True
        t = np.arange(n)
        for c in range(3):
            korr[:, c] = np.interp(t, t[an], korr[an, c])
        dreh_ = np.interp(t, t[an], dreh_[an])
        hebt = np.where(w > 0, np.maximum(0, w - 7) * np.where(w < 21, w / 21, 1), 0)
        w = np.where(an, hebt, w)
        ziel = punkt + korr
        ziel[:, 1] = np.where(an, 0, np.maximum(ziel[:, 1], 0))
        w = glatt(w, hz * .02)
        o["Toe" + F], o["Turn" + F] = w[:, None], (y + dreh_)[:, None]
        o["Foot" + F] = ziel - mal(rot(w, y + dreh_), np.array([0, TIEF, BALLEN]))
    return o


def huefte_frei(o, hz, heben=0):
    o["Hip"][:, 1] += heben
    tief = erreichbar(o)
    if tief.max() > 0:
        b = max(1, int(hz * .08))
        huelle = np.array([tief[max(0, j - b):j + b + 1].max() for j in range(len(tief))])
        o["Hip"][:, 1] -= np.maximum(tief, glatt(huelle, hz * .05))
    return tief.max()


def ausschnitt(name, von, bis, blick, ruhewinkel, spiegeln=False, mitte=None, heben=.008, weichheit=.02):
    """Haltungen von … bis mit fester Blickrichtung; blick = Sekunde, in der die Hände vorn sind, oder (von, bis) für die Richtung des Beckens; dazu eine Drehung in Grad."""
    a = Aufnahme(name)
    hz = 1 / a.takt
    i = np.clip(np.arange(int(round(von * hz)), int(round(bis * hz)) + 1), 0, a.n - 1)
    M = (a.p["LeftUpLeg"] + a.p["RightUpLeg"]) / 2
    art, dazu, *hand = blick
    if isinstance(art, tuple):
        j = slice(int(art[0] * hz), int(art[1] * hz) + 1)
        q = (a.p["LeftUpLeg"] - a.p["RightUpLeg"])[j].mean(0)
        D = dreh(1, np.array([np.arctan2(-q[2], -q[0]) + np.radians(dazu)]))[0]
    else:
        j = int(art * hz)
        q = (a.p["RightHand"][j] if hand else (a.p["LeftHand"] + a.p["RightHand"])[j] / 2) - M[j]
        D = dreh(1, np.array([-np.arctan2(q[0], q[2]) + np.radians(dazu)]))[0]
    if mitte is None:
        m = M[i].mean(0)
    else:
        m = M[int(mitte * hz)]
    koerper = Koerper(a, i, D, ruhewinkel=ruhewinkel, mitte=np.tile(m, (a.n, 1)), spiegeln=spiegeln)
    # Bodenhöhe aus den stehenden Füßen dieses Ausschnitts
    unten = min(np.percentile(koerper.ballen[f][:, 1], 12) for f in (1, -1))
    for f in (1, -1):
        for q in (koerper.fuss, koerper.ballen, koerper.knie, koerper.leiste):
            q[f][:, 1] += .012 - unten
    koerper.M[:, 1] += .012 - unten
    o = {k: glatt(x, hz * weichheit) for k, x in koerper.haltung().items()}
    fuesse_fest(o, hz)
    huefte_frei(o, hz, heben)
    return o, i / hz, hz


def einfangen(o, p, haende, ring):
    """Zieht Hände und Schaft an festgelegten Stellen auf vorgegebene Lagen, dazwischen klingt die Abweichung weich aus.
    haende: Liste (Phase, {R, RD, L, LD}); fehlende Werte bleiben, wie sie aufgenommen sind."""
    for was in ("R", "L", "RD", "LD"):
        q = [(s, w[was]) for s, w in haende if was in w]
        if not q:
            continue
        stellen, ab = [s for s, _ in q], []
        for s, w in q:
            ist = np.array([np.interp(s, p, o[was][:, c]) for c in range(3)])
            ab.append(np.zeros(3) if w is None else np.array(w, float) - ist if len(was) == 1 else drehvektor(ist, np.array(w, float)))
        z = zwischen(p, stellen, ab, ring)
        o[was] = o[was] + z if len(was) == 1 else gedreht(o[was], z)
    return o


def takte(name, treffer, blick, haende, schaft=None, n=24, ruhewinkel=None, blende=.3, **k):
    """Arbeit im Takt: Reihe von Treffer zu Treffer, jeder Takt auf gleiche Länge gebracht; schließt sich zum Kreis."""
    vor = blende
    o, t, hz = ausschnitt(name, treffer[0] - vor, treffer[-1] + .02, blick, ruhewinkel, **k)
    zahl = len(treffer) - 1
    p = (np.arange(n * zahl)) / n                                    # in Takten
    zeit = np.interp(p, np.arange(zahl + 1), treffer)
    T = treffer[-1] - treffer[0]
    aus = {}
    g = weich(treffer[-1] - vor, treffer[-1], zeit)[:, None]
    for q, x in o.items():
        hole = lambda s: np.stack([np.interp(s, t, x[:, c]) for c in range(x.shape[1])], 1)
        aus[q] = hole(zeit) * (1 - g) + hole(np.maximum(zeit - T, t[0])) * g
    for j in range(zahl):
        s = slice(j * n, (j + 1) * n)
        teil = {q: np.concatenate([aus[q][s], aus[q][[(j + 1) * n % (n * zahl)]]]) for q in ("R", "L", "RD", "LD")}
        einfangen(teil, np.arange(n + 1) / n, haende, True)
        for q in teil:
            aus[q][s] = teil[q][:-1]
    fertig(aus, schaft, p % 1)
    print(f"{name}: {zahl} Takte in {T:.2f} s, Hüfte {aus['Hip'][:, 1].min():.3f}…{aus['Hip'][:, 1].max():.3f}, rechte Hand {np.round(aus['R'].min(0), 2)}…{np.round(aus['R'].max(0), 2)}")
    return dict(werte=aus, ring=True, dauer=T, weg=zahl, stand=0)


def hieb(name, treffer, vor, nach, blick, haende, schaft=None, ruhewinkel=None, tempo=1.0, takt=40, fuss=((.082, -.11), (-.072, .13)), breit=.11, **k):
    """Hieb, Stoß oder Wurf: `vor` Sekunden vor bis `nach` Sekunden nach dem Treffer (Spielzeit; tempo > 1 spielt die Aufnahme schneller).
    haende: Lagen zu Zeiten in Sekunden vom Treffer aus. Die Füße stehen im Mittel dort, wo die Kampfhaltung sie hat."""
    o, t, hz = ausschnitt(name, treffer - vor * tempo - .12, treffer + nach * tempo + .12, blick, ruhewinkel, **k)
    n = int(round((vor + nach) * takt)) + 1
    p = np.linspace(-vor, nach, n)
    aus = {q: np.stack([np.interp(treffer + p * tempo, t, x[:, c]) for c in range(x.shape[1])], 1) for q, x in o.items()}
    steht = (aus["FootR"][0] + aus["FootL"][0]) / 2
    schub = np.array([(fuss[0][0] + fuss[1][0]) / 2 - steht[0], 0, (fuss[0][1] + fuss[1][1]) / 2 - steht[2]])
    for q in ("Hip", "FootR", "FootL", "R", "L"):
        aus[q] = aus[q] + schub
    eng = max(0, breit - (aus["FootR"][0, 0] - aus["FootL"][0, 0])) / 2
    aus["FootR"][:, 0] += eng
    aus["FootL"][:, 0] -= eng
    einfangen(aus, p, haende, False)
    if schaft is not None:                      # beide Hände am Schaft: die Richtung gilt, wie sie vorgegeben ist
        z = zwischen(p, [s for s, _ in schaft], [[w] for _, w in schaft], False)
        aus["RD"] = norm(zwischen(p, [s for s, w in haende if "RD" in w], [norm(np.array(w["RD"], float)) for s, w in haende if "RD" in w], False))
        aus["L"], aus["LD"] = aus["R"] + aus["RD"] * z, aus["RD"].copy()
    fertig(aus, None, p)
    print(f"{name} Treffer {treffer}: Füße am Anfang rechts {np.round(aus['FootR'][0], 2)} links {np.round(aus['FootL'][0], 2)}, Hüfte {np.round(aus['Hip'].min(0), 2)}…{np.round(aus['Hip'].max(0), 2)}, Hand am Treffer {np.round(aus['R'][int(round(vor * takt))], 2)}")
    return dict(werte=aus, ring=False, dauer=vor + nach, weg=0, stand=vor)


def sturz(name, zeiten, blick, achse=0, ruhewinkel=None, takt=30, boden=None, waffe=.45, spiegeln=False):
    """Fallen, meist eine rückwärts gespielte Aufnahme vom Aufstehen. zeiten: Paare (Spielzeit, Aufnahmezeit).
    Der ganze Körper kippt um `Tilt` in Richtung `achse` (Grad, 0 = nach vorn, 90 = nach rechts), die Haltung gilt in diesem mitgekippten Raum."""
    a = Aufnahme(name)
    hz = 1 / a.takt
    von, bis = min(z for _, z in zeiten), max(z for _, z in zeiten)
    i = np.clip(np.arange(int(max(0, von - .1) * hz), int((bis + .1) * hz) + 1), 0, a.n - 1)
    M = (a.p["LeftUpLeg"] + a.p["RightUpLeg"]) / 2
    j = slice(int(blick[0] * hz), int(blick[1] * hz) + 1)
    q = (a.p["LeftUpLeg"] - a.p["RightUpLeg"])[j].mean(0)
    D = dreh(1, np.array([np.arctan2(-q[2], -q[0]) + np.radians(blick[2] if len(blick) > 2 else 0)]))[0]
    fuss = (a.p["LeftFoot"] + a.p["RightFoot"])[int(zeiten[0][1] * hz)] / 2
    K = Koerper(a, i, D, ruhewinkel=ruhewinkel, mitte=np.tile(fuss, (a.n, 1)), spiegeln=spiegeln)
    kippung = lambda w: rot(0, achse) @ rot(w) @ rot(0, -achse)
    unten = min(np.percentile(K.ballen[f][:, 1], 10) for f in (1, -1)) if boden is None else boden
    hub = np.array([0, .012 - unten, 0])
    for f in (1, -1):
        for w in (K.fuss, K.ballen, K.knie, K.leiste):
            w[f] += hub
    K.M += hub
    o = {}
    n = int(round(zeiten[-1][0] * takt)) + 1
    s = np.arange(n) / takt
    # Zeitverlauf ohne Knicke
    zeit = PchipInterpolator([z for z, _ in zeiten], [z for _, z in zeiten])(s)
    ti = i / hz
    # Kippwinkel: Achse des Beckens und der Brust in der Ebene, in die der Körper fällt
    auf = norm(K.RH[:, :, 1] + K.RC[:, :, 1])
    hin = auf @ np.array([np.sin(np.radians(achse)), 0, np.cos(np.radians(achse))])
    gut = np.hypot(auf[:, 1], hin) > .45
    w = np.unwrap(np.arctan2(hin, auf[:, 1])[gut])
    kipp = np.interp(np.arange(len(i)), np.arange(len(i))[gut], w)
    kipp = glatt(kipp, hz * .05)
    kipp -= 2 * np.pi * np.round(np.interp(zeiten[0][1], ti, kipp) / (2 * np.pi))
    Z = kippung(-np.degrees(kipp))
    dreher = lambda v: np.einsum("nij,nj->ni", Z, v)
    K.RH, K.RC, K.RK = Z @ K.RH, Z @ K.RC, Z @ K.RK
    K.M = dreher(K.M)
    for f in (1, -1):
        for w in ("fuss", "ballen", "knie", "leiste", "oberarm", "unterarm", "daumen"):
            getattr(K, w)[f] = dreher(getattr(K, w)[f])
        # Fuß im gekippten Raum; hängt er steil, bleibt seine Richtung stehen
        v = K.ballen[f] - K.fuss[f]
        flach = np.hypot(v[:, 0], v[:, 2])
        zehe = np.degrees(np.arctan2(-v[:, 1], np.maximum(flach, 1e-6)))
        richt = np.degrees(np.unwrap(np.arctan2(v[:, 0], v[:, 2])))
        fest = np.abs(zehe) < 62
        richt = np.interp(np.arange(len(i)), np.arange(len(i))[fest], richt[fest]) if fest.sum() > 2 else np.zeros(len(i))
        K.zehe[f], K.dreh[f] = np.clip(zehe - K.flach[f], -45, 80), richt - 360 * np.round(richt.mean() / 360)
    roh = {q: glatt(x, hz * .03) for q, x in K.haltung().items()}
    for q, x in roh.items():
        o[q] = np.stack([np.interp(zeit, ti, x[:, c]) for c in range(x.shape[1])], 1)
    tilt = np.interp(zeit, ti, np.degrees(kipp))
    o["Tilt"] = tilt[:, None]
    # Nichts taucht in den Boden: Lage im Raum prüfen und anheben
    Rk = kippung(tilt)
    zurueck = np.transpose(Rk, (0, 2, 1))
    def heben(q, hoehe, mitte=np.zeros(3)):
        welt = np.einsum("nij,nj->ni", Rk, o[q] + mitte)
        welt[:, 1] = np.maximum(welt[:, 1], hoehe)
        o[q] = np.einsum("nij,nj->ni", zurueck, welt) - mitte
    heben("Hip", .066, np.array([0, .41, 0]))
    # Am Ende liegen die Arme: neben dem Körper am Boden, quer darüber auf dem Leib
    g = weich(.55, .97, s / s[-1])
    laengs = np.einsum("nij,j->ni", Rk, np.array([0, 1.0, 0]))
    for q in "RL":
        welt = np.einsum("nij,nj->ni", Rk, o[q])
        d = welt - np.einsum("nij,nj->ni", Rk, o["Hip"] + np.array([0, .5, 0]))
        d[:, 1] = 0
        quer = np.linalg.norm(d - laengs * [1, 0, 1] * (d * laengs).sum(1, keepdims=True), axis=1)
        auf_ihm = (1 - weich(.10, .19, quer)) * (np.abs((d * laengs).sum(1)) < .3)
        hoehe = .035 + .13 * auf_ihm
        welt[:, 1] = np.where(welt[:, 1] > hoehe, welt[:, 1] + (hoehe - welt[:, 1]) * g, welt[:, 1])
        o[q] = np.einsum("nij,nj->ni", zurueck, welt)
    for q, h in (("R", .03), ("L", .03), ("FootR", .034), ("FootL", .034)):
        heben(q, h)
    # Die Waffe kommt flach zu liegen
    g = weich(waffe, .92, s / s[-1])[:, None]
    for q in ("RD", "LD"):
        v = np.einsum("nij,nj->ni", Rk, o[q])
        v[:, 1:2] *= 1 - g
        o[q] = np.einsum("nij,nj->ni", zurueck, norm(v))
    fertig(o, None, s)
    print(f"{name}: Sturz {s[-1]:.2f} s, Neigung am Ende {tilt[-1]:.0f}, Hüfte über Boden {np.einsum('nij,nj->ni', Rk, o['Hip'] + np.array([0, .41, 0]))[[0, n // 2, -1], 1].round(3)}")
    return dict(werte=o, ring=False, dauer=s[-1], weg=achse, stand=0)


def ruhen(name, von, bis, blick, n=60, ruhewinkel=None, blende=1.0, **k):
    """Stehen: langsam das Gewicht verlagern; schließt sich zum Kreis."""
    o, t, hz = ausschnitt(name, von, bis + blende, blick, ruhewinkel, weichheit=.06, **k)
    zeit = von + np.arange(n) / n * (bis - von)
    g = weich(von, von + blende, zeit)[:, None]
    aus = {}
    for q, x in o.items():
        hole = lambda s: np.stack([np.interp(s, t, x[:, c]) for c in range(x.shape[1])], 1)
        aus[q] = hole(zeit) * g + hole(zeit + bis - von) * (1 - g)
    fertig(aus, None, zeit)
    print(f"{name}: Ruhe {bis - von:.1f} s, Hüfte {np.round(aus['Hip'].min(0), 3)}…{np.round(aus['Hip'].max(0), 3)}")
    return dict(werte=aus, ring=True, dauer=bis - von, weg=0, stand=0)


def fertig(o, schaft, p):
    o["RD"] = norm(o["RD"])
    if schaft is not None:                                           # linke Hand am selben Schaft
        z = zwischen(p, [s for s, _ in schaft], [[w] for _, w in schaft], True)
        o["L"], o["LD"] = o["R"] + o["RD"] * z, o["RD"].copy()
    o["LD"] = norm(o["LD"])
    for q in ("KneeR", "KneeL", "ElbowR", "ElbowL"):
        o[q] = norm(o[q])
    o["HipA"], o["ChestA"], o["HeadA"] = (stetig(o[q]) for q in ("HipA", "ChestA", "HeadA"))
    return o


# ------------------------------------------------------------ Liste
def alles():
    ruhig = {"Hips": (6, 0, 0), "Spine1": (1, 0, 0), "Head": (15, 0, 0)}
    return {
        "gehen": lambda: gang("07_08", schritt=.7, ruhewinkel=ruhig, aufrecht=(9, 19, 11, 9, 30)),
        "eilen": lambda: gang("07_12", von=.5, schritt=.74, ruhewinkel=ruhig, aufrecht=(12, 26, 16, 10, 30)),
        "traben": lambda: gang("35_17", ruhewinkel=ruhig, neigung=4, heben=.011, vor=.016),
        "axt": lambda: takte("79_01", [1.93, 2.93], (2.93, 0), [
            (0, dict(R=(.07, .5, .26), RD=(-.62, -.12, .78))), (.14, dict(R=(.08, .5, .25), RD=(-.6, -.1, .79))), (.42, dict(R=(.2, .47, .1), RD=(.62, .1, .78))),
            (.62, dict(R=(.24, .68, -.04), RD=(.5, .45, -.74))), (.8, dict(R=(.17, .84, -.02), RD=(.1, .65, -.75))), (.92, dict(R=(.12, .72, .2), RD=(.2, .75, .62)))],
            schaft=[(0, -.15), (.14, -.15), (.6, -.08), (.8, -.1)], ruhewinkel=ruhig, blende=.05),
        "spitzhacke": lambda: takte("80_71", [4.38, 5.33, 6.28], (4.38, 0), [
            (0, dict(R=(.05, .44, .27), RD=(0, -.5, .87))), (.12, dict(R=(.05, .45, .26), RD=(0, -.45, .87))), (.32, dict(R=(.07, .58, .2), RD=(.1, .85, .1))), (.5, dict(R=(.09, .74, .1), RD=(.12, .45, -.88))),
            (.7, dict(R=(.07, .9, .03), RD=(.06, .25, -.97))), (.82, dict(R=(.05, .97, .08), RD=(0, .75, -.66))), (.92, dict(R=(.05, .8, .25), RD=(0, .92, .38)))],
            schaft=[(0, -.17), (.12, -.17), (.6, -.09), (.85, -.11)], ruhewinkel=ruhig),
        "hauen": lambda: takte("80_34", [10.60, 11.16, 11.62], (11.16, 0), [
            (0, dict(R=(.08, .47, .27), RD=(-.05, -.72, .7))), (.3, dict(R=(.09, .45, .14), RD=(-.06, -.86, .5))), (.55, dict(R=(.12, .6, .12), RD=(.02, -.1, 1))), (.8, dict(R=(.12, .76, .15), RD=(.03, .52, .85)))],
            schaft=[(0, -.22), (.3, -.2), (.8, -.2)], ruhewinkel=ruhig),
        "stoss1": lambda: hieb("02_05", 5.70, .42, .5, (5.70, 0, "R"), [(-.42, dict(R=(.2, .53, -.07), RD=(-.1, .03, 1))), (-.25, dict(R=(.19, .54, -.1), RD=(-.08, .04, 1))), (0, dict(R=(.06, .59, .37), RD=(0, .02, 1))), (.08, dict(R=(.06, .59, .36), RD=(0, .02, 1))), (.5, dict(R=(.2, .55, .02), RD=(-.1, .04, 1)))], ruhewinkel=ruhig),
        "stoss2": lambda: hieb("02_05", 2.80, .42, .5, (2.80, 0, "R"), [(-.42, dict(R=(.21, .7, -.05), RD=(-.06, -.05, 1))), (-.22, dict(R=(.21, .8, -.1), RD=(-.04, -.1, 1))), (0, dict(R=(.06, .73, .35), RD=(-.02, -.2, 1))), (.08, dict(R=(.06, .72, .34), RD=(-.02, -.22, 1))), (.5, dict(R=(.2, .58, .02), RD=(-.1, .04, 1)))], ruhewinkel=ruhig),
        "stoss3": lambda: hieb("02_05", 11.50, .42, .5, (11.50, 0, "R"), [(-.42, dict(R=(.2, .5, -.07), RD=(-.1, .02, 1))), (-.25, dict(R=(.19, .47, -.1), RD=(-.08, .04, 1))), (0, dict(R=(.07, .5, .37), RD=(0, .1, 1))), (.08, dict(R=(.07, .5, .36), RD=(0, .1, 1))), (.5, dict(R=(.2, .53, .02), RD=(-.1, .04, 1)))], ruhewinkel=ruhig),
        "hieb1": lambda: hieb("02_08", 1.93, .5, .55, (1.93, 0, "R"), [(-.5, dict(RD=(.35, .85, -.2))), (-.26, dict(RD=(.62, .45, -.65))), (-.1, dict(RD=(.95, .05, -.1))), (0, dict(R=(.07, .62, .33), RD=(.12, .0, 1))), (.1, dict(RD=(-.75, -.12, .65))), (.24, dict(RD=(-.9, .1, -.1))), (.55, dict(RD=(-.4, .85, .3)))], ruhewinkel=ruhig),
        "hieb2": lambda: hieb("02_08", 7.05, .5, .5, (7.05, 0, "R"), [(-.5, dict(RD=(.4, .6, -.4))), (-.28, dict(RD=(.6, -.3, -.7))), (-.1, dict(RD=(.45, -.75, .4))), (0, dict(R=(.07, .6, .33), RD=(.05, .05, 1))), (.1, dict(RD=(-.35, .75, .55))), (.24, dict(RD=(-.5, .8, -.2))), (.5, dict(RD=(-.2, .9, .3)))], ruhewinkel=ruhig),
        "hieb3": lambda: hieb("02_09", 2.10, .42, .5, (2.10, 0, "R"), [(-.42, dict(RD=(-.5, .75, .1))), (-.2, dict(RD=(-.95, .25, -.15))), (-.07, dict(RD=(-.8, .05, .5))), (0, dict(R=(.1, .62, .33), RD=(-.05, 0, 1))), (.1, dict(RD=(.8, .1, .5))), (.25, dict(RD=(.85, .45, -.3))), (.5, dict(RD=(.2, .9, .3)))], ruhewinkel=ruhig),
        "hieb4": lambda: hieb("02_07", 5.47, .5, .5, (5.47, 0, "R"), [(-.5, dict(R=(.16, .8, .08), RD=(.05, .9, -.3))), (-.25, dict(R=(.15, .92, -.03), RD=(.08, .45, -.88))), (-.08, dict(R=(.1, .86, .18), RD=(.02, .95, .3))), (0, dict(R=(.05, .62, .32), RD=(-.04, .1, 1))), (.1, dict(R=(-.02, .42, .26), RD=(-.25, -.55, .8))), (.25, dict(R=(-.03, .4, .22), RD=(-.3, -.6, .7))), (.5, dict(R=(.12, .55, .14), RD=(-.1, .6, .75)))], ruhewinkel=ruhig),
        "schlag1": lambda: hieb("80_71", 5.33, .62, .62, (5.33, 0), [(-.62, dict(R=(.12, .7, .12), RD=(.12, .5, -.86))), (-.32, dict(R=(.09, .92, -.02), RD=(.08, .2, -.97))), (-.14, dict(R=(.07, .99, .06), RD=(0, .75, -.66))), (-.06, dict(R=(.06, .86, .22), RD=(0, .95, .3))), (0, dict(R=(.04, .56, .32), RD=(0, -.05, 1))), (.1, dict(R=(.02, .4, .26), RD=(-.04, -.6, .8))), (.3, dict(R=(.03, .4, .23), RD=(-.05, -.6, .8))), (.62, dict(R=(.17, .55, .12), RD=(-.2, .75, .62)))],
                               schaft=[(-.62, -.17), (-.2, -.1), (0, -.2), (.3, -.22), (.62, -.22)], ruhewinkel=ruhig),
        "schlag2": lambda: hieb("124_07", 3.17, .55, .7, (3.17, 0), [(-.55, dict(R=(.2, .66, .05), RD=(.3, .85, -.4))), (-.3, dict(R=(.26, .66, -.06), RD=(.7, .3, -.65))), (-.1, dict(R=(.2, .58, .16), RD=(.9, -.05, .1))), (0, dict(R=(.08, .55, .31), RD=(.15, -.02, 1))), (.1, dict(R=(-.08, .56, .26), RD=(-.85, .05, .5))), (.28, dict(R=(-.13, .66, .14), RD=(-.75, .5, -.4))), (.7, dict(R=(.17, .56, .12), RD=(-.22, .78, .58)))],
                               schaft=[(-.55, -.2), (-.3, -.13), (0, -.2), (.7, -.22)], ruhewinkel=ruhig),
        "schlag3": lambda: hieb("02_07", 5.47, .55, .55, (5.47, 0), [(-.55, dict(R=(.14, .8, .06), RD=(.05, .9, -.3))), (-.25, dict(R=(.1, .95, -.03), RD=(.06, .42, -.9))), (-.08, dict(R=(.08, .88, .18), RD=(.02, .95, .3))), (0, dict(R=(.03, .54, .31), RD=(0, -.04, 1))), (.1, dict(R=(-.02, .4, .26), RD=(-.16, -.55, .82))), (.28, dict(R=(-.02, .4, .24), RD=(-.18, -.5, .84))), (.55, dict(R=(.14, .56, .15), RD=(-.2, .8, .56)))],
                               schaft=[(-.55, -.1), (.55, -.1)], ruhewinkel=ruhig),
        "schlag4": lambda: hieb("02_07", 9.42, .55, .6, (9.42, 0), [(-.55, dict(R=(.16, .82, .02), RD=(.2, .7, -.68))), (-.25, dict(R=(.17, .9, -.05), RD=(.35, .4, -.85))), (-.08, dict(R=(.14, .78, .17), RD=(.5, .75, .4))), (0, dict(R=(.05, .55, .31), RD=(-.05, -.02, 1))), (.12, dict(R=(-.1, .42, .22), RD=(-.7, -.5, .5))), (.3, dict(R=(-.11, .43, .2), RD=(-.75, -.4, .5))), (.6, dict(R=(.14, .56, .15), RD=(-.2, .8, .56)))],
                               schaft=[(-.55, -.1), (.6, -.1)], ruhewinkel=ruhig),
        "wurf1": lambda: hieb("33_01", 4.69, .55, .55, (4.72, 0, "R"), [(-.55, dict(R=(.23, .7, .0), RD=(-.02, .92, .32))), (-.25, dict(R=(.21, .88, -.14), RD=(.02, .42, -.9))), (0, dict(R=(.05, .82, .3), RD=(-.02, .28, 1))), (.14, dict(R=(-.06, .5, .27), RD=(-.4, -.6, .6))), (.55, dict(R=(.22, .5, .1), RD=(0, .4, .9)))], ruhewinkel=ruhig),
        "wurf2": lambda: hieb("33_01", 2.62, .5, .5, (2.62, 0, "R"), [(-.5, dict(R=(.25, .55, -.03), RD=(.1, .7, .1))), (-.25, dict(R=(.3, .72, -.14), RD=(.55, .5, -.65))), (0, dict(R=(.1, .76, .3), RD=(.1, .28, 1))), (.14, dict(R=(-.04, .48, .27), RD=(-.6, -.4, .6))), (.5, dict(R=(.22, .5, .1), RD=(0, .4, .9)))], ruhewinkel=ruhig),
        "speerwurf": lambda: hieb("33_01", 4.69, .55, .55, (4.72, 0, "R"), [(-.55, dict(R=(.22, .72, -.04), RD=(-.05, .1, 1))), (-.25, dict(R=(.21, .88, -.15), RD=(-.02, .24, 1))), (0, dict(R=(.05, .84, .29), RD=(-.02, .1, 1))), (.14, dict(R=(-.06, .5, .27), RD=(-.3, -.5, .8))), (.55, dict(R=(.22, .55, .06), RD=(0, .3, .95)))], ruhewinkel=ruhig),
        "sturz1": lambda: sturz("139_16", [(0, 3.62), (.3, 3.3), (.62, 2.62), (.86, 2.2), (1.15, 1.55), (1.5, .95)], (3.6, 5), ruhewinkel=ruhig),
        "sturz2": lambda: sturz("140_08", [(0, 5.3), (.3, 5.0), (.62, 4.25), (.9, 3.3), (1.15, 2.5), (1.4, 1.75), (1.7, 1.2)], (5.3, 7), ruhewinkel=ruhig),
        "sturz3": lambda: sturz("139_18", [(0, 4.62), (.32, 4.2), (.62, 3.55), (.9, 2.7), (1.2, 1.75), (1.5, 1.05), (1.75, .7)], (4.7, 6), achse=-140, ruhewinkel=ruhig),
        "sturz4": lambda: sturz("90_18", [(0, .5), (.2, .68), (.36, .85), (.62, 1.12), (.95, 1.5), (1.2, 1.7)], (.2, .5), ruhewinkel=ruhig),
        "ruhe": lambda: ruhen("139_02", .3, 6.8, ((0, 7), 0), ruhewinkel=ruhig),
    }


def packen(regungen):
    b = bytearray(struct.pack("<i", len(regungen)))
    for name, r in regungen.items():
        q = name.encode()
        n = len(r["werte"]["Hip"])
        b += struct.pack("<B", len(q)) + q + struct.pack("<iBfff", n, 1 if r.get("ring") else 0, r["dauer"], r.get("weg", 0), r.get("stand", 0))
        r["werte"].setdefault("Tilt", np.zeros((n, 1)))
        zeile = np.concatenate([np.clip(r["werte"][k] * (80 if k in WINKEL else 16000), -32767, 32767) for k, _ in FELDER], 1)
        b += np.round(zeile).astype("<i2").tobytes()
    with open(ZIEL, "wb") as f:
        f.write(zlib.compress(bytes(b), 9))
    print(f"{len(regungen)} Regungen, {os.path.getsize(ZIEL) / 1024:.0f} KB")


if __name__ == "__main__":
    liste = alles()
    if len(sys.argv) > 1:
        for q in sys.argv[1:]:
            liste[q]()
    else:
        packen({k: f() for k, f in liste.items()})
