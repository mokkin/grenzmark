using System;
using Grenzmark.Sim;

namespace Grenzmark.Art
{
    /// <summary>
    /// Haltung eines Menschen, aufrecht auf Boden 0. Hände und Füße sind Ziele, Arme und Beine werden dazu gerechnet.
    /// Winkel in Grad; der Kopf blickt unabhängig vom Oberkörper.
    /// </summary>
    public struct Stance
    {
        public V3 Hip, FootR, FootL, R, L, RD, LD, LU; public float HipP, HipY, HipR, ChestP, ChestY, ChestR, HeadP, HeadY, HeadR, ToeR, ToeL, TurnR, TurnL;
        /// <summary>1 = Hände fassen feste Punkte (Geräte), 0 = Lage folgt der Körperbreite.</summary>
        public float Fix;
        /// <summary>Neigung des ganzen Körpers beim Fallen.</summary>
        public float Tilt;
        /// <summary>Wohin Knie und Ellbogen zeigen; null = nach der Regel.</summary>
        public V3 KR, KL, ER, EL;
        static readonly V3 Core = new V3(0, .62f, 0);
        static float F(float a, float b, float t) => a + (b - a) * t;
        public static V3 Slerp(V3 a, V3 b, float t)
        {
            float la = a.Length(), lb = b.Length(); if (la < 1e-5f || lb < 1e-5f) return V3.Mix(a, b, t); a *= 1 / la; b *= 1 / lb; float d = Math.Clamp(V3.Dot(a, b), -1, 1); V3 r;
            if (d > .9995f) r = V3.Mix(a, b, t).Normalized();
            else { if (d < -.995f) b = (b + new V3(.12f, .05f, .02f)).Normalized(); d = Math.Clamp(V3.Dot(a, b), -1, 1); float w = MathF.Acos(d), s = MathF.Sin(w); r = a * (MathF.Sin((1 - t) * w) / s) + b * (MathF.Sin(t * w) / s); }
            return r * F(la, lb, t);
        }
        /// <summary>Überblendung; Hände wandern auf Bögen um die Schultern.</summary>
        public static Stance Mix(in Stance a, in Stance b, float t)
        {
            if (t <= 0) return a; if (t >= 1) return b; Stance s;
            s.Hip = V3.Mix(a.Hip, b.Hip, t); s.FootR = V3.Mix(a.FootR, b.FootR, t); s.FootL = V3.Mix(a.FootL, b.FootL, t); s.R = Core + Slerp(a.R - Core, b.R - Core, t); s.L = Core + Slerp(a.L - Core, b.L - Core, t); s.RD = Slerp(a.RD, b.RD, t); s.LD = Slerp(a.LD, b.LD, t); s.LU = V3.Mix(a.LU, b.LU, t);
            s.HipP = F(a.HipP, b.HipP, t); s.HipY = F(a.HipY, b.HipY, t); s.HipR = F(a.HipR, b.HipR, t); s.ChestP = F(a.ChestP, b.ChestP, t); s.ChestY = F(a.ChestY, b.ChestY, t); s.ChestR = F(a.ChestR, b.ChestR, t); s.HeadP = F(a.HeadP, b.HeadP, t); s.HeadY = F(a.HeadY, b.HeadY, t); s.HeadR = F(a.HeadR, b.HeadR, t);
            s.ToeR = F(a.ToeR, b.ToeR, t); s.ToeL = F(a.ToeL, b.ToeL, t); s.TurnR = F(a.TurnR, b.TurnR, t); s.TurnL = F(a.TurnL, b.TurnL, t); s.Fix = F(a.Fix, b.Fix, t); s.KR = V3.Mix(a.KR, b.KR, t); s.KL = V3.Mix(a.KL, b.KL, t); s.ER = V3.Mix(a.ER, b.ER, t); s.EL = V3.Mix(a.EL, b.EL, t); s.Tilt = F(a.Tilt, b.Tilt, t); return s;
        }
    }
    /// <summary>Zusatzbewegung aus Schritt, Atem und Treffern; nimmt Hände und Waffe mit.</summary>
    public struct Extra { public V3 Hip, R, L; public float HipP, HipY, HipR, ChestP, ChestY, ChestR, HeadP, HeadY; }

    /// <summary>Gangart und Haltung eines Vierbeiners.</summary>
    public struct Quad { public V3 Body; public float Pitch, Yaw, Roll, Flex, NeckP, NeckY, HeadP, HeadY, HeadR, TailP, TailY, EarP, EarY; public V3 A, B, C, D; public float Ta, Tb, Tc, Td, FoldF, FoldH; /* Beine in der Luft: 1 = schwingt */ public float Fa, Fb, Fc, Fd; }

    /// <summary>
    /// Bewegung einer Figur: die Darstellung trägt je Bild ein, was sie tut, <see cref="Step"/> rechnet daraus die Lage aller Knochen.
    /// Hier entsteht jede Bewegung des Spiels: Gehen, Laufen, Kämpfen, Arbeiten, Reiten, Laden, Grasen, Sterben.
    /// </summary>
    public sealed partial class Act
    {
        // ---- von außen gesetzt
        public Kind Kind; public int Seed; public float Time, Dt;
        /// <summary>In diesem Bild zurückgelegter Weg und Geschwindigkeit in Feldern je Sekunde.</summary>
        public float Moved, Speed;
        public bool Moving, Combat, Working, Fleeing, Loaded, Grazing;
        /// <summary>Gerät rollt rückwärts.</summary>
        public bool Back;
        /// <summary>Steigt an Leiter oder Seil; Moved ist dann der Weg nach oben oder unten.</summary>
        public bool Climbing;
        /// <summary>Bare: Werkzeug bleibt weg, die Hände sind frei. Sit: 0 steht, 1 sitzt als Gast auf der Wirtshausbank. Mood: Laune -1, 0 oder 1, zeigt sich in den Gesten.</summary>
        public bool Bare; public float Sit; public int Mood;
        /// <summary>Sekunden seit dem letzten Angriff, bis zum nächsten und dazwischen.</summary>
        public float Since = 99, Until = 99, Cool = 2;
        /// <summary>Arbeitstakt 0..1; bei 0 trifft das Werkzeug (und ertönt das Geräusch).</summary>
        public float Beat; public Models.Job Job;
        /// <summary>Frischer Treffer 1 → 0; Dead: Sekunden seit dem Tod, sonst negativ.</summary>
        public float Hurt, Dead = -1;
        /// <summary>Belagerungsturm: Fallbrücke 0 = oben, 1 = liegt auf; Rise = um so viel liegt die Mauer höher als eine gewöhnliche.</summary>
        public float Bridge, Rise;
        // ---- Ergebnis
        public readonly Xf[] Skin = new Xf[Rig.Most]; public bool HideTool;
        // ---- eigener Zustand
        float go, run, ready, goV, runV, readyV, cock, hips, phase, pull, lie, graze, cape, capeV, cape2, capeV2, wheel, lastSince = 99, carry, climb, landed = 99; int blow; bool begun, caped; V3 tip, tipOld, flag; readonly Walker[] crew = { new Walker(), new Walker() };
        sealed class Walker { public V3 Pos; public float Yaw, Go, Phase, Speed = .8f; public bool Set; public void Tread(float way, float dt) { if (dt > 0 && way > 0) Speed += (Math.Clamp(way / dt, .3f, 1.1f) - Speed) * (1 - MathF.Exp(-8 * dt)); Phase += way / StrideOf(0, Speed); } }

        // ------------------------------------------------------------ Rechenhilfen
        static V3 P(float x, float y, float z) => new V3(x, y, z);
        static float Sin(float turns) => MathF.Sin(turns * MathF.PI * 2);
        static float Cos(float turns) => MathF.Cos(turns * MathF.PI * 2);
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        static float S01(float a, float b, float x) { x = (x - a) / (b - a); x = x < 0 ? 0 : x > 1 ? 1 : x; return x * x * (3 - 2 * x); }
        static float Ramp(float a, float b, float x) { x = (x - a) / (b - a); return x < 0 ? 0 : x > 1 ? 1 : x; }
        static float Frac(float x) => x - MathF.Floor(x);
        void Ease(ref float v, float to, float rate) => v += (to - v) * (1 - MathF.Exp(-rate * Dt));
        /// <summary>Träge Annäherung: läuft an und kommt weich zur Ruhe, statt sofort loszuspringen.</summary>
        void Heavy(ref float x, ref float v, float to, float w) { float h = Dt * .25f; for (int i = 0; i < 4; i++) { v += (w * w * (to - x) - 2 * w * v) * h; x += v * h; } x = Math.Clamp(x, 0, 1); }
        float Rnd(int k) => MeshData.Hash(Seed * 7 + 3, k);

        /// <summary>Zwei-Glieder-Gelenk: Lage von Knie/Ellbogen und Ende, dazu die Achse des Scharniers.</summary>
        static void Bend(V3 a, V3 to, float l1, float l2, V3 pole, out V3 mid, out V3 end, out V3 axis)
        {
            var d = to - a; float len = d.Length(); var dir = len > 1e-5f ? d * (1 / len) : P(0, -1, 0); len = Math.Clamp(len, MathF.Abs(l1 - l2) + .02f, l1 + l2 - .0012f);
            var perp = pole - dir * V3.Dot(pole, dir); if (V3.Dot(perp, perp) < 1e-5f) perp = V3.Cross(dir, P(1, 0, 0)); perp = perp.Normalized();
            float c = Math.Clamp((l1 * l1 + len * len - l2 * l2) / (2 * l1 * len), -1, 1), s = MathF.Sqrt(1 - c * c); mid = a + dir * (l1 * c) + perp * (l1 * s); end = a + dir * len; axis = V3.Cross(dir, perp);
        }
        /// <summary>Knochenrahmen: Y zeigt zum Körper zurück, X liegt möglichst auf der Achse.</summary>
        static Xf Frame(V3 at, V3 along, V3 axis) { var y = along.Normalized() * -1; var x = axis - y * V3.Dot(axis, y); x = V3.Dot(x, x) < 1e-6f ? V3.Cross(y, P(0, 0, 1)).Normalized() : x.Normalized(); return new Xf { X = x, Y = y, Z = V3.Cross(x, y), O = at }; }
        static Xf Bone(V3 p, V3 q, V3 axis, V3 rp, V3 rq, V3 raxis) => Frame(p, q - p, axis) * Frame(rp, rq - rp, raxis).Inv();

        // ------------------------------------------------------------ Mensch
        /// <summary>Hüfte steht so viel höher als in der Ruhelage des Netzes, dass die Sohlen den Boden berühren.</summary>
        const float Lift = .08f, Sole = .036f; internal const float Feet = .74f;
        static V3 Slim(V3 p, float fix) { float a = MathF.Abs(p.X), x = a < .155f ? a * .7f : .1085f + (a - .155f) * .95f; return P(Lerp(p.X < 0 ? -x : x, p.X, fix), p.Y, p.Z); }
        void Man(Rig r, int o, in Xf root, Stance s, in Extra e, float two = 0, float capeBase = 3, float feet = Feet, float floor = float.NaN)
        {
            if (Dead < 0 && o == r.Man) { alive = s; alive.Hip += e.Hip; alive.HipP += e.HipP; alive.HipY += e.HipY; alive.HipR += e.HipR; alive.ChestP += e.ChestP; alive.ChestY += e.ChestY; alive.ChestR += e.ChestR; alive.HeadP += e.HeadP; alive.HeadY += e.HeadY; if (feet > .9f) { alive.FootR.X /= Feet; alive.FootL.X /= Feet; } lived = true; }
            s.R = Slim(s.R, s.Fix); s.L = Slim(s.L, s.Fix); s.FootR.X *= feet; s.FootL.X *= feet;
            var J = r.Joint; var stand = P(0, Lift, 0) + s.Hip; V3 G(int b) => J[o + b]; Xf HipsAt(float p, float y, float l, V3 off) => Xf.Move(stand + off) * Xf.Rot(p, y, l).Around(G(Bones.Hips));
            var hb = HipsAt(s.HipP, s.HipY, s.HipR, P(0, 0, 0)); var cb = hb * Xf.Rot(s.ChestP, s.ChestY, s.ChestR).Around(G(Bones.Chest));
            var hs = HipsAt(s.HipP + e.HipP, s.HipY + e.HipY, s.HipR + e.HipR, e.Hip); var cs = hs * Xf.Rot(s.ChestP + e.ChestP, s.ChestY + e.ChestY, s.ChestR + e.ChestR).Around(G(Bones.Chest)); var carryAlong = cs * cb.Inv();
            Skin[o + Bones.Hips] = hs; Skin[o + Bones.Chest] = cs; float lean = (s.HipP + s.ChestP + e.HipP + e.ChestP) * .3f;
            var neck = cs.At(G(Bones.Head)); var hd = Xf.Rot(s.HeadP + e.HeadP + lean, s.HeadY + e.HeadY, s.HeadR); hd.O = neck; Skin[o + Bones.Head] = hd * Xf.Move(G(Bones.Head) * -1);
            // Beine
            for (int i = 0; i < 2; i++)
            {
                int l = o + (i == 0 ? Bones.LegR : Bones.LegL); V3 a = hs.At(J[l]), t = i == 0 ? s.FootR : s.FootL; float turn = i == 0 ? s.TurnR : s.TurnL, toe = i == 0 ? s.ToeR : s.ToeL, side = i == 0 ? 1 : -1;
                var pole = Lead(Xf.Rot(0, (turn + s.HipY + e.HipY) * .5f).Dir(P(side * .12f, 0, 1)), i == 0 ? s.KR : s.KL); Bend(a, t, (J[l + 1] - J[l]).Length(), (J[l + 2] - J[l + 1]).Length(), pole, out var k, out var f, out var ax); ax *= -1;
                Skin[l] = Bone(a, k, ax, J[l], J[l + 1], P(1, 0, 0)); Skin[l + 1] = Bone(k, f, ax, J[l + 1], J[l + 2], P(1, 0, 0)); knee[i] = k; ankle[i] = f; var fo = Xf.Rot(toe, turn); fo.O = f; Skin[l + 2] = fo * Xf.Move(J[l + 2] * -1);
            }
            Drape(r, o, hs, root, float.IsNaN(floor) ? root.O.Y : floor);
            // Arme: rechts zuerst, bei Zweihandwaffen greift links auf denselben Schaft
            V3 rg = carryAlong.At(s.R) + e.R, rd = carryAlong.Dir(s.RD), lg = carryAlong.At(s.L) + e.L, ld = carryAlong.Dir(s.LD); if (two != 0)
            {
                // Der Schaft bleibt, wo beide Arme hinreichen; die linke Hand gleitet an ihm entlang
                var ax = rd.Normalized(); var sr = cs.At(G(Bones.ArmR)); V3 Near(V3 p) { var d = p - sr; float l = d.Length(); return l > .325f ? sr + d * (.325f / l) : p; } rg = Near(rg); var from = cs.At(G(Bones.ArmL)) - rg; float along = V3.Dot(from, ax), off = (from - ax * along).Length(), reach = (G(Bones.ForeL) - G(Bones.ArmL)).Length() + (G(Bones.HandL) - G(Bones.ForeL)).Length() + .012f; if (off > reach) { rg = Near(rg + (from - ax * along) * ((off - reach + .004f) / off)); from = cs.At(G(Bones.ArmL)) - rg; along = V3.Dot(from, ax); off = MathF.Min(reach - .004f, (from - ax * along).Length()); } float room = off < reach ? MathF.Sqrt(reach * reach - off * off) : 0;
                two = Math.Clamp(two, along - room, along + room); lg = rg + ax * two; ld = rd;
            }
            Arm(r, o, 1, cs, rg, rd, V3.Dot(flag, flag) > 0 ? carryAlong.Dir(flag) : default, carryAlong.Dir(s.ER)); Arm(r, o, -1, cs, lg, ld, two != 0 ? default : carryAlong.Dir(s.LU), carryAlong.Dir(s.EL));
            // Umhang: oben liegt er am Rücken, unten hängt er lotrecht und nicht durch Hüfte und Beine; Fahrtwind und Trägheit heben ihn. Winkel gegen die Lotrechte
            float back = s.HipP + s.ChestP + e.HipP + e.ChestP, seat = s.HipP + e.HipP; var dn = root.Inv().Dir(P(0, -1, 0)); float erect = S01(.35f, .85f, root.Y.Y), plumb = Math.Clamp(MathF.Atan2(-dn.Z, -dn.Y) * 57.3f, -60, 60) * erect, h = MathF.Min(Dt, .05f) / 2, air = go * (3.5f + 15 * run), stir = Sin(Time * (.9f + .7f * go) + Rnd(3)), flap = Sin(Time * (1.3f + .9f * go) + Rnd(4));
            float low1 = back + capeBase * .7f - 5 * (1 - erect), low2 = seat + (capeBase > 10 ? capeBase * 1.35f : capeBase) - 14 * (1 - erect); if (!caped) { caped = true; cape = low1 + 1; cape2 = low2 + 1; capeV = capeV2 = 0; } for (int k = 0; k < 2; k++)
            {
                capeV += ((MathF.Max(low1 + capeBase * .3f, plumb) + .6f * air + (1.2f + 3 * go) * stir - cape) * 90 - capeV * 11) * h; cape += capeV * h; if (cape < low1) { cape = low1; capeV = MathF.Max(0, capeV); }
                capeV2 += ((MathF.Max(low2, plumb) + 1.25f * air + (1.5f + 6.5f * go) * flap - cape2) * 46 - capeV2 * 5.5f) * h; cape2 += capeV2 * h; if (cape2 < low2) { cape2 = low2; capeV2 = MathF.Max(0, capeV2); }
            }
            Skin[o + Bones.Cape] = cs * Xf.Rot(cape - back).Around(G(Bones.Cape)); if (!float.IsNaN(floor))
            {
                // Beim Sturz breitet sich der Umhang auf dem Boden aus
                float yy = root.Y.Y, zy = root.Z.Y, a = MathF.Sqrt(yy * yy + zy * zy), c = MathF.Max(0, (root.At(Skin[o + Bones.Cape].At(G(Bones.Cape2))).Y - floor - .02f) / .39f); if (a > .4f && c < a)
                { float mid = MathF.Atan2(zy, yy) * 57.3f, arc = MathF.Acos(c / a) * 57.3f; if (MathF.Abs(cape2 - mid) < arc) { cape2 = Lerp(cape2, mid + arc < 125 ? mid + arc : mid - arc, 1 - MathF.Exp(-55 * Dt)); capeV2 *= .5f; } }
            }
            Skin[o + Bones.Cape2] = Skin[o + Bones.Cape] * Xf.Rot(Math.Clamp(cape2 - cape, -75, 95), 0, (2 + 2 * go) * Sin(Time * .9f + Rnd(5))).Around(G(Bones.Cape2)); Skin[o + Bones.Extra] = Skin[o + Bones.HandR];
            for (int i = o; i < o + Bones.Man; i++) Skin[i] = root * Skin[i];
        }
        readonly V3[] knee = new V3[2], ankle = new V3[2]; readonly float[] hang = new float[48]; int draped;
        /// <summary>
        /// Langes Gewand: Jede der vier Bahnen hängt am Gürtel nach unten und knickt auf Kniehöhe. Schenkel, Knie und Schienbeine stoßen sie an, sie schwingt träge nach
        /// und legt sich auf den Boden, statt hineinzuragen. Gerechnet wird im Raum der Hüfte, so liegt der Stoff in jeder Haltung richtig an.
        /// </summary>
        void Drape(Rig r, int o, in Xf hips, in Xf root, float floor)
        {
            bool mate = o != r.Man; int q = mate ? r.MateSkirt : r.Skirt; if (q < 0) return; int m = mate ? 24 : 0, flagged = mate ? 2 : 1; float hem = mate ? r.MateHem : r.Hem, below = Rig.Fold - hem; const float Upper = Rig.Belt - Rig.Fold, Deg = 180 / MathF.PI; bool fresh = (draped & flagged) == 0; draped |= flagged;
            var inv = hips.Inv(); var all = root * hips; float size = all.Y.Length(); var down = P(-all.X.Y, -all.Y.Y, -all.Z.Y) * (1 / size); float up = S01(.35f, .85f, -down.Y), gp = Math.Clamp(MathF.Atan2(-down.Z, -down.Y) * Deg, -110, 110), gr = Math.Clamp(MathF.Atan2(down.X, -down.Y) * Deg, -30, 30) * up, h = MathF.Min(Dt, .05f) / 3, rush = fresh ? 1 : 1 - MathF.Exp(-55 * Dt);
            // Winkel nach außen, mit dem der Stoff von (w, y) aus gerade noch außen an einer Rundung vorbeikommt, und wie weit es bis dahin ist
            static float Past(float w, float y, float cw, float cy, float rad, out float reach) { float dx = cw - w, dy = y - cy, d = MathF.Sqrt(dx * dx + dy * dy); if (d <= rad) { reach = 0; return MathF.Atan2(dx, dy) * Deg + 90; } reach = MathF.Sqrt(d * d - rad * rad); return (MathF.Atan2(dx, dy) + MathF.Asin(rad / d)) * Deg; }
            static float Turned(float a) => a > 180 ? a - 360 : a < -180 ? a + 360 : a;
            float upright = MathF.Sqrt(down.Y * down.Y + down.Z * down.Z), mid = MathF.Atan2(-down.Z, -down.Y) * Deg; gp *= S01(.15f, .5f, upright);
            // Kein Stoff unter dem Boden: aus dem verbotenen Bogen heraus zur nächsten Seite, die die Beine frei lassen
            float Rest(float turn, V3 at, float len, float roll, float sign, float least, float gap)
            {
                float c = MathF.Max(0, ((all.At(at).Y - floor) / size - gap - len * MathF.Sin(roll / Deg) * down.X) / (len * MathF.Cos(roll / Deg))); if (upright < .4f || c >= upright) return turn; float arc = MathF.Acos(c / upright) * Deg; if (MathF.Abs(Turned(turn - mid)) >= arc) return turn;
                float outer = mid + sign * arc, inner = mid - sign * arc; bool far = sign * outer < 135, close = sign * inner >= least - 10; return far && (!close || MathF.Abs(outer - turn) < MathF.Abs(inner - turn)) ? outer : inner;
            }
            // Liegt die Figur auf der Seite, legt sich der Stoff seitwärts auf den Boden
            float Laid(float roll, V3 at, float len, float turn, float side)
            {
                float c = MathF.Max(-.3f, ((all.At(at).Y - floor) / size - .010f - MathF.Max(0, side * .05f * down.X)) / len), k = MathF.Cos(turn / Deg) * down.Y + MathF.Sin(turn / Deg) * down.Z, a; if (upright >= .4f) k = MathF.Max(k, -MathF.Max(0, c)); a = MathF.Sqrt(down.X * down.X + k * k); if (c >= a) return roll;
                float free = MathF.Atan2(-down.X, k) * Deg, arc = MathF.Acos(Math.Clamp(-c / a, -1, 1)) * Deg, off = Turned(roll - free); return MathF.Abs(off) <= arc + .01f ? roll : Math.Clamp(Turned(free + MathF.Sign(off) * arc), -55, 55);
            }
            Span<float> push = stackalloc float[8];
            for (int i = 0; i < 4; i++)
            {
                int near = i < 2 ? 0 : 1; bool front = i == 0 || i == 3; float side = i < 2 ? 1 : -1, sign = front ? -1 : 1, from = front ? .060f : .040f, lead = -25, wide = 0; for (int l = 0; l < 2; l++)
                {
                    V3 k = inv.At(knee[l]), f = inv.At(ankle[l]), t = V3.Mix(P(k.X, .31f, 0), k, .5f); for (int n = 0; n < 3; n++)
                    {
                        var p = n == 0 ? t : n == 1 ? k : f; float rad = front ? n == 0 ? .052f : n == 1 ? .050f : .047f : n == 0 ? .050f : n == 1 ? .040f : .026f, a = Past(from, Rig.Belt, -sign * p.Z, p.Y, rad, out float reach); if (reach > Upper) a *= a > 0 ? MathF.Max(.45f, 1 - (reach - Upper) * 5) : 1;
                        if (l == near) lead = MathF.Max(lead, a); else if (a > 0) lead = MathF.Max(lead, a * .55f); if (l == near && n > 0 && reach < Upper + below) wide = MathF.Max(wide, MathF.Atan2(side * p.X + rad - .106f, MathF.Max(.05f, reach)) * Deg);
                    }
                }
                push[i] = MathF.Min(lead, 112); push[i + 4] = MathF.Min(wide, 40);
            }
            for (int i = 0; i < 4; i++)
            {
                int near = i < 2 ? 0 : 1, s = m + i * 6; bool front = i == 0 || i == 3; float side = i < 2 ? 1 : -1, sign = front ? -1 : 1, phase = Time * (.55f + .5f * go) + Rnd(3) + .19f * i, stir = up * (1.1f + 2.6f * go) * Sin(phase), late = up * (1.6f + 4 * go) * Sin(phase - .12f), air = up * go * (3.5f + 10 * run), roll = gr + .8f * stir, lean = front ? 0 : 4.4f;
                // Der Stoff ist rundum einer: Was vorn hinausgedrückt wird, fehlt hinten; wer sitzt, sitzt auf seinem Kleid
                float pull = MathF.Max(0, push[front ? i == 0 ? 1 : 2 : i == 1 ? 0 : 3]), tug = up * (.22f * pull + (front ? 0 : 50 * S01(62, 98, pull))), pitch = gp + air + stir - sign * tug, low = gp + 1.7f * air + late - sign * tug; if (fresh) { hang[s] = pitch; hang[s + 2] = roll; hang[s + 4] = low; hang[s + 1] = hang[s + 3] = hang[s + 5] = 0; }
                for (int k = 0; k < 3; k++) { hang[s + 1] += (62 * (pitch - hang[s]) - 5.2f * hang[s + 1]) * h; hang[s] += hang[s + 1] * h; hang[s + 3] += (62 * (roll - hang[s + 2]) - 5.2f * hang[s + 3]) * h; hang[s + 2] += hang[s + 3] * h; hang[s + 5] += (70 * (low + .16f * (hang[s] - low) - hang[s + 4]) - 5.6f * hang[s + 5]) * h; hang[s + 4] += hang[s + 5] * h; }
                void Shove(int n, float to) { float old = hang[n]; hang[n] = Lerp(old, to, rush); if (Dt > 0) hang[n + 1] = Lerp(hang[n + 1], (hang[n] - old) / Dt, .35f); }
                float least = push[i] - lean; if (sign * hang[s] < least) Shove(s, sign * least);                 float laid = Rest(hang[s], Rig.Hinge[i], Upper, hang[s + 2], sign, least, .018f); if (laid != hang[s]) Shove(s, laid);
                float kr = push[i + 4]; if (kr > 0 && side * hang[s + 2] < kr) { hang[s + 2] = Lerp(hang[s + 2], side * kr, rush); hang[s + 3] *= .6f; } laid = Laid(hang[s + 2], Rig.Hinge[i], Upper + below * MathF.Abs(down.X), hang[s], side); if (laid != hang[s + 2]) Shove(s + 2, laid);
                var top = Xf.Rot(hang[s], 0, hang[s + 2]).Around(Rig.Hinge[i]);
                // Untere Hälfte ab dem Knick: wieder an Knie und Schienbein vorbei, soweit sie reicht
                float a = (sign * hang[s] + lean) / Deg, cw = (front ? .060f : .040f) + Upper * MathF.Sin(a), cy = Rig.Belt - Upper * MathF.Cos(a), need = -45; for (int l = 0; l < 2; l++)
                {
                    V3 k = inv.At(knee[l]), f = inv.At(ankle[l]); float kw = -sign * k.Z, fw = -sign * f.Z, dw = fw - kw, dy = f.Y - k.Y, ow = kw - cw, oy = k.Y - cy, qa = dw * dw + dy * dy, qb = ow * dw + oy * dy, qc = ow * ow + oy * oy - below * below, root2 = qb * qb - qa * qc, share = l == near ? 1 : .55f; float end = root2 <= 0 ? 0 : Math.Clamp((-qb + MathF.Sqrt(root2)) / qa, 0, 1);
                    float g, reach; if (ow * ow + oy * oy > .0036f) { g = Past(cw, cy, kw, k.Y, front ? .046f : .036f, out reach); if (reach < below) need = MathF.Max(need, g > 0 ? g * share : l == near ? g : -45); } if (end > 0) { g = Past(cw, cy, kw + dw * end, k.Y + dy * end, front ? .044f : .024f, out _); need = MathF.Max(need, g > 0 ? g * share : l == near ? g : -45); }
                }
                need = MathF.Min(need, 125); if (sign * hang[s + 4] < need) Shove(s + 4, sign * need); laid = Rest(hang[s + 4], top.At(Rig.Hinge[i + 4]), below, hang[s + 2], sign, need, .008f); if (laid != hang[s + 4]) Shove(s + 4, laid);
                Skin[q + i] = all * top; Skin[q + 4 + i] = Skin[q + i] * Xf.Rot(hang[s + 4] - hang[s]).Around(Rig.Hinge[i + 4]);
            }
        }
        /// <summary>Vorgegebene Richtung eines Gelenks tritt an die Stelle der Regel, so weit sie reicht.</summary>
        static V3 Lead(V3 rule, V3 way) { float l = way.Length(); return l < .01f ? rule : V3.Mix(rule.Normalized(), way * (1 / l), MathF.Min(1, l)); }
        void Arm(Rig r, int o, int side, in Xf chest, V3 grip, V3 dir, V3 up, V3 elbow = default)
        {
            var J = r.Joint; int a = o + (side > 0 ? Bones.ArmR : Bones.ArmL); V3 g = P(Bones.Grip.X * side, Bones.Grip.Y, Bones.Grip.Z), sh = chest.At(J[a]); float l1 = (J[a + 1] - J[a]).Length(), l2 = (J[a + 2] - J[a + 1]).Length();
            // Reicht der Arm nicht, kommt die Schulter ein Stück mit
            var far = grip - sh; float over = far.Length() - (l1 + l2 + .026f); if (over > 0) sh += far.Normalized() * MathF.Min(over, .045f);
            float high = S01(-.02f, .2f, grip.Y - sh.Y); var pole = chest.Dir(P(side * Lerp(.42f, 1f, high), Lerp(-.62f, -.1f, high), Lerp(-.8f, .35f, high))); pole = Lead(pole, elbow); dir = dir.Normalized(); bool free = V3.Dot(up, up) < .01f; V3 wrist = grip, el = grip, en = grip, ax = P(1, 0, 0); var h = Xf.Id;
            for (int k = 0; k < 3; k++) { Bend(sh, wrist, l1, l2, pole, out el, out en, out ax); h = Xf.Look(dir, free ? (el - en).Normalized() + P(0, .22f, 0) : up); wrist = grip + h.Dir(J[a + 2] - g); }
            Bend(sh, wrist, l1, l2, pole, out el, out en, out ax); h.O = en + h.Dir(g - J[a + 2]); Skin[a + 2] = h * Xf.Move(g * -1);
            // Drehung der Hand verteilt sich auf den Unterarm
            Skin[a] = Bone(sh, el, ax, J[a], J[a + 1], P(1, 0, 0)); var tw = V3.Mix(ax, V3.Dot(h.X, ax) < 0 ? h.X * -1 : h.X, .5f); Skin[a + 1] = Bone(el, en, tw, J[a + 1], J[a + 2], P(1, 0, 0));
        }

        // ------------------------------------------------------------ Gehen und Laufen
        static Take slow, brisk, jog; static Take Slow => slow ??= Take.Get("gehen"); static Take Brisk => brisk ??= Take.Get("eilen"); static Take Jog => jog ??= Take.Get("traben");
        /// <summary>Welche Aufnahmen gerade gelten: ruhiger und eiliger Gang oder Gang und Laufschritt; dazu der Weg eines Doppelschritts, der mit dem Tempo wächst.</summary>
        static void Gaits(float run, float speed, out Take a, out Take b, out float mix, out float way)
        {
            if (run > .001f) { a = Brisk; b = Jog; mix = run; } else { a = Slow; b = Brisk; mix = S01(.5f, .84f, speed); }
            float Reach(Take t, float most) => t.Way * Math.Clamp(MathF.Pow(MathF.Max(.05f, speed) * t.Long / t.Way, .55f), .5f, most); way = Lerp(Reach(a, 1), Reach(b, run > .001f ? 1.1f : 1), mix);
        }
        /// <summary>Schrittlänge je Doppelschritt; die Füße stehen fest auf dem Boden, solange sie tragen.</summary>
        static float StrideOf(float run, float speed) { Gaits(run, speed, out _, out _, out _, out float way); return way; }
        /// <summary>Kehrt um, was <see cref="Slim"/> mit der Handlage tut.</summary>
        static V3 Broad(V3 p) { float a = MathF.Abs(p.X), x = a < .1085f ? a / .7f : .155f + (a - .1085f) / .95f; p.X = p.X < 0 ? -x : x; return p; }
        /// <summary>Gehen und Laufen nach Aufnahmen: w = wie weit im Gang, arms = wie frei die Arme schwingen (1 = leere Hände).</summary>
        static void Gait(ref Stance s, ref Extra e, float ph, float w, float run, float speed, float arms)
        {
            if (w < .01f) return; Gaits(run, speed, out var a, out var b, out float mix, out float way); var t = Take.At(a, b, ph, mix); float k = way / Lerp(a.Way, b.Way, mix), low = MathF.Max(0, k - 1) * .09f;
            s.FootR = V3.Mix(s.FootR, P(t.FootR.X, t.FootR.Y, t.FootR.Z * k), w); s.FootL = V3.Mix(s.FootL, P(t.FootL.X, t.FootL.Y, t.FootL.Z * k), w); s.ToeR = Lerp(s.ToeR, t.ToeR, w); s.ToeL = Lerp(s.ToeL, t.ToeL, w); s.TurnR = Lerp(s.TurnR, t.TurnR, w); s.TurnL = Lerp(s.TurnL, t.TurnL, w); s.KR = V3.Mix(s.KR, t.KR, w); s.KL = V3.Mix(s.KL, t.KL, w);
            e.Hip += (t.Hip - P(0, low, 0)) * w; e.HipP += t.HipP * w; e.HipY += t.HipY * w; e.HipR += t.HipR * w; e.ChestP += t.ChestP * w; e.ChestY += t.ChestY * w * (.55f + .45f * arms); e.ChestR += t.ChestR * w; e.HeadP += t.HeadP * w; e.HeadY += t.HeadY * w;
            float free = S01(.8f, 1, arms) * w, swing = arms * w * (1 - free); V3 mr = V3.Mix(a.R, b.R, mix), ml = V3.Mix(a.L, b.L, mix); s.R += (t.R - mr) * swing; s.L += (t.L - ml) * swing;
            if (free > 0) { s.R = V3.Mix(s.R, Broad(t.R), free); s.L = V3.Mix(s.L, Broad(t.L), free); s.RD = Stance.Slerp(s.RD, t.RD, free); s.LD = Stance.Slerp(s.LD, t.LD, free); s.ER = V3.Mix(s.ER, t.ER, free); s.EL = V3.Mix(s.EL, t.EL, free); }
        }

        // ------------------------------------------------------------ Grundhaltungen
        static Stance Stand() => new Stance { FootR = P(.08f, Sole, -.012f), FootL = P(-.08f, Sole, .012f), TurnR = 14, TurnL = -12, R = P(.2f, .345f, .035f), L = P(-.2f, .345f, .035f), RD = P(0, 0, 1), LD = P(0, 0, 1) };
        /// <summary>Schild am linken Arm, n = Blickrichtung der Schildfläche.</summary>
        static void Guarded(ref Stance s, V3 at, V3 n) { s.L = at; s.LD = n; s.LU = V3.Cross(n, P(0, 1, 0)); }
        static Stance Fight(float crouch, float hipYaw, float chestYaw, V3 r, V3 rd) => new Stance { Hip = P(0, -crouch, 0), HipY = hipYaw, ChestY = chestYaw, ChestP = 5, FootR = P(.1f, Sole, -.12f), FootL = P(-.075f, Sole, .13f), TurnR = 34, TurnL = -4, R = r, RD = rd, L = P(-.12f, .5f, .2f), LD = P(0, 0, 1) };
        static Stance Lunge(Stance s, float fwd, float down, float chestP, float chestYaw, V3 r, V3 rd) { s.Hip = P(0, -down, fwd); s.ChestP = chestP; s.ChestY = chestYaw; s.HipY *= .4f; s.FootL.Z += fwd * .9f; s.ToeR = 24; s.FootR.Y += .024f; s.R = r; s.RD = rd; return s; }
        static Stance Coil(Stance s, float back, float chestP, float chestYaw, V3 r, V3 rd) { s.Hip = P(0, s.Hip.Y - .01f, -back); s.ChestP = chestP; s.ChestY = chestYaw; s.R = r; s.RD = rd; return s; }

        enum Style { Tool, Spear, Sword, Bow, Cross, Flail, Hammer, Harpoon, Staff, Lance, Mace, Banner, Throw, Twin, Gun, Noble }
        static Style StyleOf(Kind k)
        {
            switch (k)
            {
                case Kind.Spearman: return Style.Spear; case Kind.Swordsman: return Style.Sword; case Kind.Archer: case Kind.HorseArcher: return Style.Bow; case Kind.Stalker: case Kind.Crossbow: return Style.Cross; case Kind.Thresher: return Style.Flail; case Kind.Hammerer: case Kind.Sapper: return Style.Hammer;
                case Kind.Axeman: return Style.Throw; case Kind.Berserker: return Style.Twin; case Kind.Janissary: return Style.Gun; case Kind.Lord: return Style.Noble; case Kind.Harpooner: return Style.Harpoon; case Kind.Healer: return Style.Staff; case Kind.Rider: case Kind.Lancer: return Style.Lance; case Kind.Cataphract: return Style.Mace; case Kind.Scout: return Style.Banner; default: return Style.Tool;
            }
        }
        /// <summary>Haltungen je Waffe: Ruhe, Marsch, Kampf; arms = wie weit die Arme beim Gehen pendeln. Ausholen, Treffer und Nachschwung nur, wo der Hieb nicht aus einer Aufnahme kommt: Reiter, zwei Äxte, Stab.</summary>
        void Poses(Style st, int n, out Stance idle, out Stance march, out Stance guard, out Stance back, out Stance hit, out Stance after, out float two, out float arms)
        {
            idle = Stand(); march = idle; two = 0; arms = .3f; bool shield = false, own = false; guard = back = hit = after = default; V3 si = P(-.22f, .44f, .09f), sg = P(-.09f, .54f, .22f);
            switch (st)
            {
                case Style.Spear:
                    shield = true; idle.R = P(.25f, .53f, .09f); idle.RD = P(0, 1, .05f); march.R = P(.22f, .52f, .1f); march.RD = P(.06f, .93f, .36f); guard = Fight(.04f, 22, 14, P(.21f, .55f, .0f), P(-.12f, .04f, 1));
                    break;
                case Style.Sword:
                    shield = true; idle.R = P(.23f, .37f, .08f); idle.RD = P(.05f, -.5f, .85f); march.R = P(.22f, .4f, .1f); march.RD = P(.1f, .75f, .65f); guard = Fight(.04f, 24, 14, P(.22f, .6f, .03f), P(-.1f, .85f, .5f)); sg = P(-.06f, .53f, .23f);
                    break;
                case Style.Hammer:
                    two = -.22f; idle.R = P(.13f, .5f, .15f); idle.RD = P(-.25f, -1, .12f); idle.ChestP = 5; march.R = P(.17f, .55f, .1f); march.RD = P(.1f, .72f, -.68f); arms = .12f; guard = Fight(.045f, 26, 16, P(.19f, .56f, .08f), P(-.25f, .82f, .5f));
                    break;
                case Style.Flail:
                    two = -.19f; idle.R = P(.2f, .5f, .13f); idle.RD = P(-.12f, .95f, .22f); march.R = P(.17f, .56f, .1f); march.RD = P(.12f, .7f, -.7f); arms = .12f; guard = Fight(.035f, 24, 14, P(.18f, .56f, .1f), P(-.15f, .8f, .55f));
                    break;
                case Style.Harpoon:
                    shield = true; si = P(-.22f, .44f, .09f); idle.R = P(.25f, .5f, .09f); idle.RD = P(0, 1, .06f); march.R = P(.22f, .5f, .1f); march.RD = P(.05f, .9f, .42f); guard = Fight(.025f, 30, 24, P(.22f, .74f, -.04f), P(-.06f, .1f, 1)); sg = P(-.12f, .58f, .22f);
                    break;
                case Style.Staff:
                    idle.R = P(.24f, .56f, .1f); idle.RD = P(0, 1, .03f); march.R = P(.23f, .56f, .12f); march.RD = P(0, 1, .12f); arms = .55f; idle.L = P(-.17f, .38f, .09f); guard = Stand(); guard.R = P(.21f, .72f, .16f); guard.RD = P(-.04f, 1, .16f); guard.L = P(-.09f, .68f, .29f); guard.LD = P(-.75f, .1f, .3f); guard.HeadP = 6; guard.ChestP = 5; guard.FootL = P(-.08f, Sole, .09f);
                    back = guard; back.R = P(.2f, .82f, .1f); hit = guard; hit.R = P(.14f, .74f, .26f); hit.RD = P(-.05f, .8f, .6f); after = guard; break;
                case Style.Lance: own = true;
                    shield = true; idle.R = P(.25f, .5f, .06f); idle.RD = P(.04f, 1, .04f); march.R = P(.24f, .5f, .07f); march.RD = P(.05f, .86f, .5f); guard = Stand(); guard.R = P(.21f, .56f, .02f); guard.RD = P(-.05f, .02f, 1); guard.ChestP = 7; guard.ChestY = 10; sg = P(-.1f, .56f, .2f);
                    back = guard; back.R = P(.22f, .55f, -.14f); back.ChestY = 32; back.ChestP = 0; hit = guard; hit.R = P(.11f, .58f, .3f); hit.RD = P(-.03f, -.1f, 1); hit.ChestY = -22; hit.ChestP = 18; after = Stance.Mix(hit, guard, .5f); break;
                case Style.Mace: own = true;
                    shield = true; idle.R = P(.24f, .46f, .1f); idle.RD = P(.02f, .8f, .6f); march.R = P(.24f, .46f, .1f); march.RD = P(.02f, .8f, .6f); guard = Stand(); guard.R = P(.25f, .68f, .04f); guard.RD = P(-.02f, .95f, .3f); guard.ChestY = 12; guard.ChestP = 4; sg = P(-.1f, .56f, .2f); back = guard; back.R = P(.22f, .94f, -.07f); back.RD = P(.1f, .5f, -.86f); back.ChestY = 32; back.ChestP = -8;
                    hit = guard; hit.R = P(.2f, .54f, .28f); hit.RD = P(0, -.25f, 1); hit.ChestY = -16; hit.ChestP = 22; after = hit; after.R = P(.18f, .4f, .2f); after.RD = P(-.05f, -.75f, .65f); after.ChestP = 26; break;
                case Style.Banner:
                    idle.R = P(.24f, .52f, .1f); idle.RD = P(0, 1, .02f); march.R = P(.23f, .53f, .11f); march.RD = P(.03f, .97f, -.16f); idle.L = march.L = P(-.05f, .5f, .2f); guard = idle; guard.RD = P(-.02f, .35f, .95f); guard.R = P(.22f, .55f, .04f); guard.L = P(-.05f, .5f, .2f); guard.ChestP = 6; back = guard; back.R = P(.23f, .54f, -.1f); back.ChestY = 24; hit = guard; hit.R = P(.12f, .57f, .28f); hit.RD = P(0, .02f, 1); hit.ChestY = -18; hit.ChestP = 14; after = Stance.Mix(hit, guard, .5f); break;
                case Style.Bow:
                    idle.L = P(-.21f, .4f, .09f); idle.LD = P(.05f, .6f, .8f); march = idle; march.LD = P(.1f, .25f, .96f); arms = .5f; guard = new Stance { HipY = 40, ChestY = 40, FootL = P(-.02f, Sole, .14f), FootR = P(.03f, Sole, -.14f), TurnL = 14, TurnR = 74, L = P(-.02f, .67f, .42f), LD = P(.04f, 1, -.1f), R = P(.03f, .67f, .29f), RD = P(0, 1, 0), HeadR = -6 }; break;
                case Style.Cross:
                    two = .2f; idle.R = P(.12f, .47f, .12f); idle.RD = P(-.62f, .16f, .75f); march.R = P(.12f, .5f, .13f); march.RD = P(-.66f, .3f, .68f); arms = .12f; guard = Fight(.02f, 26, 14, P(.075f, .68f, .1f), P(-.02f, .05f, 1)); guard.HeadR = -9; break;
                case Style.Throw: shield = true; ThrowPoses(out idle, out march, out guard); break;
                case Style.Twin: arms = .55f; TwinPoses(n, out idle, out march, out guard, out back, out hit, out after); break;
                case Style.Noble: NoblePoses(out idle, out march, out guard, out two); arms = .1f; break;
                case Style.Gun: arms = .3f; GunPoses(Seed, out idle, out march, out guard); break;
                default:
                    idle.R = P(.23f, .42f, .1f); idle.RD = P(.05f, -.92f, .38f); idle.L = P(-.19f, .37f, .06f); march.R = P(.17f, .56f, .1f); march.RD = P(.06f, .62f, -.78f); arms = .75f; guard = Fight(.03f, 18, 12, P(.2f, .6f, .06f), P(-.1f, .8f, .55f)); break;
            }
            if (shield) { Guarded(ref idle, si, P(-.6f, 0, .8f)); Guarded(ref march, P(-.2f, .46f, .12f), P(-.42f, .02f, .9f)); Guarded(ref guard, sg, P(-.12f, .06f, 1)); if (!own) return; Guarded(ref back, sg + P(.02f, .03f, .02f), P(-.05f, .1f, 1)); Guarded(ref hit, P(-.2f, .5f, .08f), P(-.6f, .05f, .8f)); Guarded(ref after, P(-.17f, .5f, .12f), P(-.45f, .05f, .9f)); }
        }
        /// <summary>So lange braucht die Waffe, bis sie wieder in der Deckung ist: Schweres schwingt länger nach.</summary>
        static float Drag(Style st) => st == Style.Twin ? .62f : st == Style.Mace ? .86f : st == Style.Lance ? .6f : .72f;
        /// <summary>Hieb: ausholen vor dem Treffer, durchschlagen, nachschwingen, zurück in die Deckung. Die Kraft kommt aus der Hüfte: sie dreht vor, Schultern und Arme folgen.</summary>
        Stance Strike(in Stance guard, in Stance back, in Stance hit, in Stance after, float wind)
        {
            float rest = MathF.Min(Drag(StyleOf(Kind)), Cool * .55f); if (Since > MathF.Min(.4f, rest * .7f)) { if (Combat) { cock = S01(wind * .9f, .03f, Until); hips = S01(wind * 1.15f, .13f, Until); } else { cock = MathF.Max(0, cock - Dt * 4); hips = MathF.Max(0, hips - Dt * 3); } }
            var arm = Swing(guard, back, hit, after, Since, cock, rest); var body = Swing(guard, back, hit, after, Since + .045f * S01(0, .02f, Since + (Until < .05f ? .02f : 0)), hips, rest * 1.12f);
            arm.Hip = body.Hip; arm.HipP = body.HipP; arm.HipY = body.HipY; arm.HipR = body.HipR; arm.ChestP = Lerp(arm.ChestP, body.ChestP, .6f); arm.ChestY = Lerp(arm.ChestY, body.ChestY, .6f); arm.FootR = body.FootR; arm.FootL = body.FootL; arm.ToeR = body.ToeR; return arm;
        }
        static Take[] stabs, cuts; static Take[] Set(ref Take[] set, params string[] names) => set ??= Array.ConvertAll(names, Take.Get);
        static Take[] Stabs => Set(ref stabs, "stoss1", "stoss2", "stoss3"); static Take[] Cuts => Set(ref cuts, "hieb1", "hieb4", "hieb3", "hieb2");
        static Take[] maul, two2, hurl, tool; static Take[] Mauls => Set(ref maul, "schlag1", "schlag2"); static Take[] Greats => Set(ref two2, "schlag3", "schlag2", "schlag4"); static Take[] Hurls => Set(ref hurl, "wurf1", "wurf2", "speerwurf"); static Take[] Tools => Set(ref tool, "hieb4", "hieb1");
        /// <summary>Oberkörper einer Haltung.</summary>
        static Xf Torso(in Stance s) => Xf.Move(P(0, Lift, 0) + s.Hip) * Xf.Rot(s.HipP, s.HipY, s.HipR).Around(P(0, .33f, 0)) * Xf.Rot(s.ChestP, s.ChestY, s.ChestR).Around(P(0, .4f, 0));
        /// <summary>Fuß wechselt den Platz mit einem kleinen Schritt, statt zu gleiten.</summary>
        static V3 Tread(V3 a, V3 b, float w) { var p = V3.Mix(a, b, w); float d = MathF.Sqrt((b.X - a.X) * (b.X - a.X) * .55f + (b.Z - a.Z) * (b.Z - a.Z)); p.Y += 4 * w * (1 - w) * MathF.Min(.045f, d * .45f); return p; }
        Stance shown, seamed; float seam, played = 99;
        /// <summary>
        /// Aufgenommener Hieb: Der Treffer liegt genau auf dem Augenblick des Angriffs, ausgeholt wird davor. Der Schildarm bleibt in Deckung und geht mit dem Oberkörper mit.
        /// Kommt ein Angriff unerwartet, gleitet die Figur in kurzer Zeit hinein, statt zu springen.
        /// </summary>
        Stance Blow(in Stance guard, Take t, bool shield, float aside = 1)
        {
            float wind = t.Duty, rest = t.Long - wind, pace = MathF.Max(1, t.Long / (Cool * .94f)), at = Since * pace < rest ? Since * pace : Combat && Until * pace < wind ? -Until * pace : 99; var s = guard;
            if (at < 99)
            {
                var q = t.At((at + wind) / t.Long); if (shield)
                {
                    // Der Schild geht halb mit dem Oberkörper mit und gibt dem eigenen Hieb den Weg frei
                    var with = Torso(q) * Torso(guard).Inv(); float open = S01(-.16f, -.02f, at) * (1 - S01(.18f, .42f, at)) * aside; q.L = V3.Mix(V3.Mix(guard.L + q.Hip - guard.Hip, with.At(guard.L), .6f), P(-.215f, .52f, .1f) + q.Hip, .8f * open); q.LD = V3.Mix(V3.Mix(guard.LD, with.Dir(guard.LD), .45f), P(-.62f, .04f, .78f), .8f * open); q.LU = V3.Cross(q.LD, P(0, 1, 0)); q.EL = guard.EL;
                }
                float w = S01(-wind, -wind + .19f, at) * (1 - S01(rest - .29f, rest, at)), wr = S01(0, .62f, w), wl = S01(.38f, 1, w); s = Stance.Mix(guard, q, w); s.FootR = Tread(guard.FootR, q.FootR, wr); s.FootL = Tread(guard.FootL, q.FootL, wl);
            }
            if (MathF.Abs(at - played) > Dt * pace + .06f && (at < 99 || played < rest - .1f)) { seam = 1; seamed = shown; } played = at; s = Stance.Mix(s, seamed, seam * seam * (3 - 2 * seam)); seam = MathF.Max(0, seam - Dt / .11f); return shown = s;
        }
        static Stance Swing(in Stance guard, in Stance back, in Stance hit, in Stance after, float t, float cock, float rest)
        {
            const float Hit = .085f, Through = .23f; if (t >= rest) return Stance.Mix(guard, back, cock);
            if (t < Hit) return Stance.Mix(Stance.Mix(guard, back, cock), hit, Ramp(0, Hit, t)); if (t < Through) { float u = Ramp(Hit, Through, t); return Stance.Mix(hit, after, 1 - (1 - u) * (1 - u)); }
            // Auspendeln, kurz halten, dann erst wieder heben
            float k = S01(Through + .06f, rest, t); return Stance.Mix(after, Stance.Mix(guard, back, cock), k);
        }

        // ------------------------------------------------------------ Ablauf
        public void Step(Rig r)
        {
            Dt = Math.Clamp(Dt, 0, .1f); float size = Models.Size(Kind) * (r.Engine < 0 && r.Horse < 0 && r.Beast < 0 ? .965f + .07f * Rnd(15) : 1), real = Moved; Moved /= size; if (!begun) { begun = true; phase = Rnd(1); go = Moving ? 1 : 0; }
            float over = MathF.Min(.95f, Cool * .55f); if (lastSince < over && Since >= over) blow++; lastSince = Since;
            Heavy(ref go, ref goV, Moving && Dead < 0 ? 1 : 0, Moving ? 17 : 13); Heavy(ref run, ref runV, Trots() && go > .02f ? 1 : 0, 9); Heavy(ref ready, ref readyV, Combat && Dead < 0 ? 1 : 0, Combat ? 13 : 5); HideTool = false; for (int i = 0; i < r.Count; i++) Skin[i] = Xf.Id;
            if (r.Ship) Vessel(r); else if (r.Engine >= 0) Machine(r); else if (r.Beast >= 0) Beast(r); else if (r.Cart >= 0) Carter(r); else if (r.Horse >= 0) Mounted(r); else OnFoot(r);
            if (r.Tie >= 0) Knot(r); Moved = real; if (size != 1) { var big = Xf.Id.Scaled(size); for (int i = 0; i < r.Count; i++) Skin[i] = big * Skin[i]; }
        }
        /// <summary>Ab welchem Tempo jemand in den Laufschritt fällt: Wer trägt oder in Ruhe arbeitet, eilt lieber zu Fuß.</summary>
        bool Trots() { float from = Fleeing ? .6f : Loaded ? 1.5f : Kind == Kind.Settler || Kind == Kind.Healer ? 1.16f : 1.04f; return Speed > (run > .5f ? from - .05f : from + .02f); }
        void OnFoot(Rig r)
        {
            if (Dead >= 0) { FallOver(r, r.Man, Xf.Id, Dead, (Seed ^ Seed >> 3) & 3, StyleOf(Kind)); return; }
            if (Sit > 0) { float k = S01(0, 1, Sit); var calm = new Extra(); Breathe(ref calm, 1 - .6f * k); Man(r, r.Man, Xf.Id, Stance.Mix(Served(), Drinking(), k), calm, 0, 3, Lerp(.74f, 1, k)); Finish(r, Xf.Id); return; }
            if (Kind == Kind.Settler) flag = Working && (Job == Models.Job.Peel || Job == Models.Job.Scythe) ? P(0, 1, 0) : default;     // Blatt und Sense bleiben waagerecht
            Ease(ref climb, Climbing ? 1 : 0, 11); phase += Moved / (Climbing ? .38f : StrideOf(run, Speed)); var e = new Extra(); Breathe(ref e, 1 - climb);
            // Jeder hält sich anders; der Aufprall des Hiebs geht durch den ganzen Körper
            e.ChestP += 4 * Rnd(16) - 1; e.HipY += 3 * (Rnd(17) - .5f); if (Combat && Since < .8f && StyleOf(Kind) != Style.Bow && StyleOf(Kind) != Style.Gun) { float q = MathF.Exp(-7 * Since), w = MathF.Sin(Since * 26); e.Hip += P(0, -.012f * q * MathF.Abs(w), .008f * q * w); e.ChestP += 3.5f * q * w; e.HeadP += 5 * q * MathF.Sin(Since * 26 - .8f); } var s = Armed(r, false, ref e, out float two, out float arms); if (Kind == Kind.Settler) s = Busy(s, ref two); if (Loaded) { e.ChestP += 9 + 7 * go; e.HeadP -= 7; s.L = V3.Mix(s.L, P(-.1f, .6f, .12f), .85f); s.LD = Stance.Slerp(s.LD, P(.3f, .8f, .4f), .85f); }
            if (climb > .01f) { s = Stance.Mix(s, Rungs(StyleOf(Kind)), climb); if (climb > .4f) two = 0; }
            if (Kind == Kind.Berserker) Frenzy(ref s, ref e); else if (Kind == Kind.Janissary) { barrel = s.LU; s.LU = default; slip = Lerp(Lerp(-.3f, .07f, go), 0, ready); slip = Lerp(slip, .07f, climb); if (climb > .5f) barrel = P(0, -.67f, -.74f); }
            AtRest(ref s, ref e, (1 - go) * (1 - ready) * (1 - climb) * (1 - toil)); Gait(ref s, ref e, phase, go * (1 - climb), run, Speed, arms); Man(r, r.Man, Xf.Id, s, e, two, 3, Lerp(.74f, 1, climb)); Finish(r, Xf.Id);
        }
        /// <summary>Hand über Hand: Die Linke greift nach oben und zieht, die Füße treten abwechselnd eine Sprosse höher, die Waffe bleibt an der Seite. Wer einen Schild trägt, hält ihn über den Kopf.</summary>
        Stance Rungs(Style st)
        {
            float a = .5f + .5f * Sin(phase), up = a * a * (3 - 2 * a), low = 1 - up; bool shield = st == Style.Spear || st == Style.Sword || st == Style.Harpoon || st == Style.Throw;
            var s = new Stance { Hip = P(.012f * (up - low), .015f, -.02f), HipP = 6, HipR = 3.5f * (up - low), ChestP = 7, ChestY = 7 * (up - low), HeadP = -20, FootR = P(.062f, Sole + .02f + .19f * up, .12f), FootL = P(-.062f, Sole + .02f + .19f * low, .12f), ToeR = 6, ToeL = 6, TurnR = 6, TurnL = -6 };
            // Die Waffenhand stützt sich auf die Sprosse, lange Schäfte liegen über der Schulter
            bool bow = st == Style.Bow; s.R = P(.15f, .56f + .12f * low, .15f); s.RD = bow ? P(-1, 0, .1f) : st == Style.Cross ? P(.1f, .35f, -1) : P(.14f, .74f, -.66f);
            if (shield) Guarded(ref s, P(-.07f, .83f + .025f * up, .13f), P(.05f, .86f, .5f)); else { s.L = P(-.1f, .62f + .2f * up, .19f - .02f * up); s.LD = bow ? P(.2f, .9f, -.4f) : P(1, 0, 0); }
            return s;
        }
        void Breathe(ref Extra e, float k)
        {
            float b = Sin(Time * .26f + Rnd(6)), quick = Hurt * Hurt; e.ChestP += 1.3f * b * k - 13 * quick; e.HeadP += -.8f * b * k - 9 * quick; e.ChestY += 9 * quick * (Seed % 2 == 0 ? 1 : -1); e.Hip += P(0, -.0025f * b * k - .012f * quick, -.02f * quick);
            // Gewicht verlagern und umsehen, jeder zu seiner Zeit
            float calm = (1 - go) * (1 - ready) * k; if (calm < .02f || Working) return; float look = Sin(Time * .061f + Rnd(8)) + .6f * Sin(Time * .143f + Rnd(9)); e.HeadY += 38 * MathF.Tanh(look * 1.6f) * calm * MathF.Abs(look) / 1.6f; e.ChestY += 5 * look * calm; e.HeadP += 3 * Sin(Time * .09f + Rnd(10)) * calm;
        }
        /// <summary>Arbeit beginnt und endet mit einem Übergang: Hände und Füße gehen in Ruhe an ihren Platz.</summary>
        Stance Busy(in Stance s, ref float two)
        {
            if (Working) { float grip = two; toiled = Labour(s, ref grip); toiledTwo = grip; if (grip != 0) { toiled.L = toiled.R + toiled.RD.Normalized() * grip; toiled.LD = toiled.RD; toiled.LU = default; } } Ease(ref toil, Working ? 1 : 0, Working ? 9 : 7); if (toil < .02f) return s; if (toil > .985f) { two = toiledTwo; return toiled; }
            float k = S01(0, 1, toil); var m = Stance.Mix(s, toiled, k); m.FootR = Tread(s.FootR, toiled.FootR, S01(0, .6f, k)); m.FootL = Tread(s.FootL, toiled.FootL, S01(.4f, 1, k)); two = 0; return m;
        }
        Stance toiled; float toil, toiledTwo; static Take ease; static Take AtEase => ease ??= Take.Get("ruhe");
        /// <summary>
        /// Stehen: Das Gewicht ruht auf einem Bein, das andere steht locker; dann und wann wechselt das Standbein mit einem kleinen Schritt.
        /// Darüber liegt das feine Schwanken aus einer Aufnahme, bei jedem anders versetzt.
        /// </summary>
        void AtRest(ref Stance s, ref Extra e, float k)
        {
            if (k < .02f) return; float every = 7 + 9 * Rnd(31), x = (Time + Rnd(32) * 40) / every; int turn = (int)MathF.Floor(x); float u = S01(0, .75f / every, x - turn);
            Stance Pose(int i, in Stance of)
            {
                float side = MeshData.Hash(Seed, i + 200) - .5f, loose = MathF.Abs(side) < .11f ? 0 : 1, m = side > 0 ? 1 : -1, wide = .012f * MeshData.Hash(Seed, i + 300), ahead = Lerp(-.03f, .062f, MeshData.Hash(Seed, i + 400)); var p = of; p.FootR.X += wide; p.FootL.X -= wide; if (loose == 0) return p;
                // m = 1: Standbein rechts, das linke steht locker
                p.Hip += P(.017f * m, -.003f, 0); p.HipR += 2.6f * m; p.HipY -= 3 * m; p.ChestR -= 3.2f * m; p.ChestY += 2 * m; ref V3 free = ref p.FootL; if (m < 0) free = ref p.FootR; free += P(-.022f * m, 0, ahead); if (m > 0) { p.TurnL -= 13; p.ToeL += ahead < 0 ? 10 : 0; if (ahead < 0) p.FootL.Y += .011f; } else { p.TurnR += 13; p.ToeR += ahead < 0 ? 10 : 0; if (ahead < 0) p.FootR.Y += .011f; } return p;
            }
            var a = Pose(turn - 1, s); var b = Pose(turn, s); var q = Stance.Mix(a, b, u); q.FootR = Tread(a.FootR, b.FootR, S01(0, .6f, u)); q.FootL = Tread(a.FootL, b.FootL, S01(.4f, 1, u)); s = k > .98f ? q : Stance.Mix(s, q, k);
            var t = AtEase; var r = t.Rest; var h = t.At(Time / t.Long * (.55f + .3f * Rnd(33)) + Rnd(34)); float f = (Seed & 1) == 0 ? 1 : -1, w = k * .8f; e.Hip += P((h.Hip.X - r.Hip.X) * f * .5f, h.Hip.Y - r.Hip.Y, h.Hip.Z - r.Hip.Z) * w; e.HipP += (h.HipP - r.HipP) * w; e.HipY += (h.HipY - r.HipY) * f * w; e.HipR += (h.HipR - r.HipR) * f * w * .5f; e.ChestP += (h.ChestP - r.ChestP) * w; e.ChestY += (h.ChestY - r.ChestY) * f * w; e.ChestR += (h.ChestR - r.ChestR) * f * w; e.HeadP += (h.HeadP - r.HeadP) * w * .6f; e.HeadY += (h.HeadY - r.HeadY) * f * w;
        }
        /// <summary>Haltung mit Waffe: Ruhe, Marsch oder Kampf, dazu kleine Gesten im Leerlauf.</summary>
        Stance Armed(Rig r, bool seated, ref Extra e, out float two, out float arms)
        {
            var st = StyleOf(Kind); int n = (int)(MeshData.Hash(Seed, blow + 40) * 97); Poses(st, n, out var idle, out var march, out var guard, out var back, out var hit, out var after, out two, out arms); if (seated) arms = 0;
            if (st == Style.Tool && !Loaded && Rnd(11) > .5f) { march.R = P(.21f, .4f, .06f); march.RD = P(0, -.25f, 1); }
            if (Kind == Kind.Settler && Bare) { idle = Stand(); march.R = idle.R; march.RD = idle.RD; march.L = idle.L; arms = .95f; } else if (Kind == Kind.Settler && Job == Models.Job.Mug) { idle = march = Served(); arms = .3f; }
            if (Kind == Kind.Settler && Job == Models.Job.Stick) { idle.R = P(.22f, .47f, .13f); idle.RD = P(.02f, 1, .1f); march.R = P(.2f, .5f, .15f); march.RD = P(.03f, 1, .16f); arms = .45f; }
            if (Kind == Kind.Settler && Combat && Job == Models.Job.Javelin) { guard = Fight(.02f, 28, 22, P(.22f, .76f, -.04f), P(-.05f, .12f, 1)); HideTool = Since < MathF.Min(.75f, Cool * .5f); }
            if (st == Style.Staff) { float sway = Sin(Time * .55f + Rnd(2)); var heal = guard; heal.R += P(-.02f * sway, .03f * sway, .02f); heal.L += P(0, .025f * Sin(Time * .55f + .3f), .015f * sway); heal.ChestY = 6 * sway; guard = heal; Ease(ref carry, Working ? 1 : 0, 6); var h = Stance.Mix(idle, Strike(heal, back, hit, after, .4f), MathF.Max(carry, ready)); return Stance.Mix(h, march, go); }
            if (!Working && go < .3f && ready < .3f) Gesture(ref idle, st, r);
            var calm = Stance.Mix(idle, march, go); Stance fight = st == Style.Bow ? Shoot(guard, seated) : st == Style.Cross ? Crank(guard, ref two) : st == Style.Gun ? Reload(guard) : st == Style.Spear ? Blow(guard, Stabs[n % 3], true, .5f) : st == Style.Sword ? Blow(guard, Cuts[n % 4], true) : st == Style.Hammer || st == Style.Flail ? Blow(guard, Mauls[n % 2], false) : st == Style.Noble ? Blow(guard, Greats[n % 3], false) : st == Style.Throw || st == Style.Harpoon ? Blow(guard, Hurls[st == Style.Harpoon ? 2 : n % 2], true)
                : st == Style.Tool ? Blow(guard, Job == Models.Job.Javelin ? Hurls[2] : Tools[n % 2], false) : Strike(guard, back, hit, after, MathF.Min(.5f, Cool * .4f)); if (st == Style.Bow && go > .05f) fight = Stance.Mix(fight, march, go * .85f);
            if (st == Style.Throw) fight = Redraw(fight); if (st == Style.Gun && ready < .5f) held = ram = 0;
            return Stance.Mix(calm, fight, ready * (1 - .55f * go * (Since < .7f ? 0 : 1)));
        }
        /// <summary>Kleine Gesten: am Kopf kratzen, Stirn wischen, sich strecken, die Waffe prüfen.</summary>
        void Gesture(ref Stance s, Style st, Rig r)
        {
            float every = 7 + 5 * Rnd(12), t = Time + Rnd(13) * every; int turn = (int)MathF.Floor(t / every); float u = (t - turn * every) / 2.6f; if (u > 1) return; float w = S01(0, .22f, u) * (1 - S01(.78f, 1, u)); int pick = (int)(MeshData.Hash(Seed, turn + 60) * 5); bool shield = st != Style.Gun && V3.Dot(s.LU, s.LU) > .01f; if (st == Style.Twin && pick < 2) pick += 7; float q = Sin(u * 5.2f); if (Mood > 0 && pick > 2) pick = 5; else if (Mood < 0 && pick > 1) pick = 6;
            var g = s; switch (pick)
            {
                case 0: if (shield) { g.L += P(.05f, .1f, .06f); g.HeadY = -14; g.HeadP = 18; } else { g.L = P(-.07f + .012f * q, .8f, .06f); g.LD = P(.6f, .3f, .2f); g.HeadR = 9; g.HeadP = 6; } break;          // Kopf kratzen / Schild prüfen
                case 1: if (!shield && st != Style.Bow) { g.L = P(-.02f + .05f * q, .79f, .1f); g.LD = P(1, .1f, 0); g.HeadP = -6; } else { g.HeadY = 42; g.ChestY = 14; } break;                                      // Stirn wischen
                case 2: g.R += P(0, .06f, .02f); g.HeadP = 14; g.HeadY = 16; g.Hip = P(0, -.006f, 0); break;                                                                                                               // Waffe mustern
                case 3: g.ChestP = -9; g.HeadP = -13; g.Hip = P(0, .004f, .012f); if (!shield) { g.L = P(-.27f, .62f + .02f * q, .02f); g.LD = P(-.3f, .5f, .6f); } break;                                                       // Strecken
                case 5: g.R = P(.2f, .93f + .05f * q, .06f); g.RD = P(.12f, 1, .15f); g.L = P(-.2f, .93f - .05f * q, .06f); g.LD = P(-.12f, 1, .15f); g.ChestP = -9; g.HeadP = -12; g.Hip = P(0, -.02f + .035f * MathF.Abs(q), 0); break;                                                                                 // Jubeln
                case 6: g.L = P(-.13f, .74f + .05f * MathF.Abs(q), .19f); g.LD = P(.25f, .9f, .4f); g.HeadY = 20 * Sin(u * 4); g.HeadP = 10; g.ChestP = 9; g.Hip = P(0, -.008f, .012f); break;                                                                                                                         // Faust schütteln
                case 7: g.R = P(.05f + .07f * MathF.Abs(q), .72f, .28f); g.RD = P(-.62f, .74f, .25f); g.L = P(-.05f - .07f * MathF.Abs(q), .7f, .3f); g.LD = P(.62f, .74f, .25f); g.HeadP = -5; g.ChestP = 7; break;                                                       // Äxte aneinanderschlagen
                case 8: g.L = P(-.06f, .56f, .27f); g.LD = P(.55f, .62f, .55f); g.R = P(.24f, .42f, .1f); g.HeadP = 17; g.HeadY = -10; g.ChestP = 6; break;                                                                                                                  // Schneide mustern
                default: g.FootL = P(-.1f, Sole + .03f * MathF.Abs(q), .06f); g.HeadP = 16; g.HeadY = -10; g.TurnL = -20; break;                                                                                                   // Fuß scharren
            }
            s = Stance.Mix(s, g, w);
        }

        // ------------------------------------------------------------ Fernwaffen
        /// <summary>Lösen und nachhalten, Bogen senken, über die Schulter in den Köcher greifen, Pfeil auflegen und dabei hinsehen, heben und in einem Zug spannen.</summary>
        Stance Shoot(in Stance aim, bool seated)
        {
            var s = aim; if (seated) { s.HipY = 0; s.ChestY = 62; s.L = P(-.03f, .69f, .4f); s.R = P(.04f, .69f, .28f); } var held = s;
            float t = Since > 20 ? .58f : Since / Cool; bool drawn = Combat && t > .6f; if (Since < .1f) pull = 0; else Ease(ref pull, drawn ? S01(.6f, .92f, t) : 0, 22); if (Since > 20) t = 1;
            float low = S01(.1f, .27f, t) * (1 - S01(.54f, .76f, t)) * (seated ? .55f : 1), fetch = S01(.1f, .22f, t) * (1 - S01(.29f, .42f, t)), nock = S01(.36f, .48f, t) * (1 - S01(.58f, .72f, t)), loose = MathF.Exp(-6 * MathF.Min(Since, 9)) * S01(0, .05f, Since), sway = pull * .5f;
            s.L += P(.035f, -.135f, -.085f) * low + P(-.012f, -.028f, .02f) * loose + P(.0025f * Sin(Time * .9f + Rnd(2)), .0035f * Sin(Time * .63f + Rnd(3)), 0) * sway; s.LD = P(aim.LD.X + .42f * low, aim.LD.Y, aim.LD.Z + .16f * low + .55f * loose);
            V3 rest = s.L + P(-.045f * low, .012f, -.124f), full = P(held.L.X + .05f, held.L.Y + .035f, .055f), after = P(.115f, .72f, -.065f), quiver = P(.08f, .85f, -.135f);
            var at = V3.Mix(rest, full, pull); if (t < .1f) at = V3.Mix(full, after, S01(0, .1f, t)); else if (t < .34f) at = V3.Mix(after, quiver, S01(.1f, .3f, t)); else if (t < .56f) at = V3.Mix(quiver, rest, S01(.34f, .54f, t)) + P(.03f, .05f, .03f) * (4 * S01(.34f, .54f, t) * (1 - S01(.34f, .54f, t)));
            s.R = at; if (t < .56f && t > .1f) s.RD = Stance.Slerp(P(0, 1, 0), P(.1f, .8f, .5f), S01(.1f, .16f, t) * (1 - S01(.5f, .56f, t))); s.ChestP = -2 - 3.5f * pull + 7 * nock - 3 * fetch + 3 * loose; s.ChestY += -13 * fetch - 9 * nock + 5 * pull; s.ChestR = -3 * fetch + 2 * pull; s.HeadY = 4 + 6 * nock - 8 * fetch; s.HeadP = -2 + 17 * nock + 4 * fetch;
            if (!seated) { s.Hip = P(.004f * pull, -.006f - .012f * nock, .016f * pull - .012f * fetch); s.HipP = 2 * nock; } return s;
        }
        Stance Crank(in Stance aim, ref float two)
        {
            float t = Since / Cool; if (t >= .84f || Since > 20) return aim; var kick = aim; kick.R += P(0, .025f, -.045f); kick.RD = P(-.02f, .22f, 1); kick.ChestP = -4;
            var down = aim; down.R = P(.06f, .57f, .19f); down.RD = P(-.03f, -.9f, .32f); down.ChestP = 24; down.HeadP = 22; down.Hip = P(0, -.05f, -.01f); down.HeadR = 0; float hands = S01(.3f, .6f, t); two = Lerp(.2f, .06f, S01(.18f, .3f, t)) ; if (t > .3f && t < .62f) two = Lerp(.18f, -.02f, hands); if (t >= .62f) two = Lerp(-.02f, .2f, S01(.7f, .82f, t)); if (MathF.Abs(two) < .02f) two = .02f;
            down.ChestP += -9 * hands; if (Since < .09f) return Stance.Mix(aim, kick, Since / .09f); if (t < .3f) return Stance.Mix(kick, down, S01(.08f, .28f, t)); return t < .66f ? down : Stance.Mix(down, aim, S01(.68f, .84f, t));
        }
        /// <summary>Sehne, Pfeil, Bolzen, Harpune und Flegelschlägel: der Knochen Extra.</summary>
        void Finish(Rig r, in Xf root, int o = -1)
        {
            if (o < 0) o = r.Man; int x = o + Bones.Extra; var J = r.Joint[x]; float t = Since / Cool; var hr = Skin[o + Bones.HandR];
            switch (StyleOf(Kind))
            {
                case Style.Bow:
                    {
                        var hl = Skin[o + Bones.HandL]; V3 rest = hl.At(J + Models.Moved(-1)), grip = hr.At(Bones.Grip), at = V3.Mix(rest, grip, pull > .02f ? 1 : 0); if (pull > .02f && (at - rest).Length() < .004f) at = rest; V3 bow = hl.At(P(-Bones.Grip.X, Bones.Grip.Y, Bones.Grip.Z)), f = (bow - at).Normalized(), up = hl.Dir(P(0, 0, 1)); up = (up - f * V3.Dot(up, f)).Normalized();
                        var m = new Xf { Y = f * -1, Z = up, X = V3.Cross(f * -1, up), O = at }; bool arrow = ready > .5f && t > .54f && go < .5f; Skin[x] = m * Xf.Id.Scaled(arrow ? 1 : .001f) * Xf.Move(J * -1); break;
                    }
                case Style.Cross:
                    {
                        float set = Since > 20 ? 1 : Since < .05f ? 0 : S01(.3f, .6f, t); bool bolt = Since > 20 || t > .66f; var m = hr; m.O = hr.At(J + Models.Moved(1) + P(0, -.012f * set, -.155f * set)); Skin[x] = m * Xf.Id.Scaled(bolt ? 1 : .001f) * Xf.Move(J * -1); break;
                    }
                case Style.Gun: Gun(r, root, o); break;
                case Style.Throw: case Style.Harpoon: { bool have = Since > 20 || t > (Kind == Kind.Axeman ? .4f : .5f); var m = hr; m.O = hr.At(Bones.Grip); Skin[x] = m * Xf.Id.Scaled(have ? 1 : .001f) * Xf.Move(J * -1); break; }
                case Style.Flail:
                    {
                        // Schlägel an der Kette: träge Masse, die dem Schaft folgt
                        const float Len = .4f; V3 at = hr.At(Bones.Grip + P(0, 0, .5f)), shaft = hr.Dir(P(0, 0, 1)); if (V3.Dot(tip, tip) < 1e-6f || (tip - at).Length() > 2) tip = tipOld = at + P(0, -Len, 0); float h = MathF.Min(Dt, .033f); var v = (tip - tipOld) * MathF.Exp(-1.6f * h); tipOld = tip; tip += v + P(0, -9.5f * h * h, 0);
                        var d = (tip - at).Normalized(); float bend = V3.Dot(d, shaft); if (bend < -.55f) d = (d + shaft * (-.55f - bend)).Normalized(); tip = at + d * Len; if (tip.Y < .05f) { tip.Y = .05f; d = (tip - at).Normalized(); tip = at + d * Len; } Skin[x] = Xf.Move(at) * Xf.Look(d, P(0, 1, .2f)) * Xf.Move(J * -1); break;
                    }
            }
        }

        // ------------------------------------------------------------ Arbeit
        /// <summary>Heben, oben kurz halten, zuschlagen: 0 = Treffer, 1 = ausgeholt.</summary>
        static float Heave(float b) => b < .14f ? 0 : b < .68f ? S01(.14f, .68f, b) : b < .82f ? 1 : 1 - Ramp(.82f, 1, b) * Ramp(.82f, 1, b);
        float beatWas; int hew;
        /// <summary>Arbeit nach Aufnahmen: Jeder Takt ist einer von mehreren, leicht verschiedenen Hieben.</summary>
        Stance Toil(Take t, out float two) { if (Beat < beatWas - .5f) hew++; beatWas = Beat; int many = Math.Max(1, (int)t.Way); var s = t.At(((hew + Seed) % many + Beat) / many); two = V3.Dot(s.L - s.R, s.RD.Normalized()); return s; }
        static Take fell, quarry, till; static Take Fell => fell ??= Take.Get("axt"); static Take Quarry => quarry ??= Take.Get("spitzhacke"); static Take Till => till ??= Take.Get("hauen");
        Stance Labour(in Stance s, ref float two)
        {
            if (Job == Models.Job.Axe) return Toil(Fell, out two); if (Job == Models.Job.Pick) return Toil(Quarry, out two); if (Job == Models.Job.Hoe) return Toil(Till, out two);
            float up = Heave(Beat), jar = Beat < .14f ? MathF.Sin(Beat / .14f * 6.28f) * (1 - Beat / .14f) : 0; Stance a, b; var f = Fight(.03f, 16, 0, P(.1f, .5f, .2f), P(0, 0, 1));
            switch (Job)
            {
                case Models.Job.Hammer: two = 0; a = Lunge(f, .016f, .034f, 13, -12, P(.07f, .62f, .27f), P(-.1f, -.02f + .1f * jar, 1)); b = Coil(f, .016f, -4, 25, P(.2f, .82f, .05f), P(.1f, .8f, -.58f)); a.HipP = 4; b.HipY = 24; b.HeadR = 4; a.L = b.L = P(-.09f, .55f, .27f); a.LD = b.LD = P(.7f, .2f, .6f); a.HeadP = b.HeadP = 5; break;
                case Models.Job.Basket: case Models.Job.Hops: // eine Hand pflückt, die andere hält den Korb
                    {
                        two = 0; float k = Frac(Beat * 1 + .0f), reach = MathF.Max(S01(.45f, .8f, k), 1 - S01(0, .18f, k)); a = Stand(); a.ChestP = 16; a.HeadP = 14; a.FootL = P(-.09f, Sole, .1f); a.Hip = P(0, -.03f, 0); a.L = P(-.15f, .47f, .16f); a.LD = P(0, 0, 1); a.LU = P(0, 1, 0); b = a; a.R = P(-.1f, .46f, .17f); a.RD = P(-.5f, 0, .8f); a.HeadY = -14; b.R = P(.13f + .06f * Sin(Time * .47f), .7f + .09f * Sin(Time * .31f), .27f); b.RD = P(0, .6f, .8f); b.ChestP = 9; b.ChestY = -20; b.HeadY = 6; b.HeadP = 2; b.Hip = P(0, 0, .03f); return Stance.Mix(s, Stance.Mix(a, b, reach), 1);
                    }
                case Models.Job.Knife:
                    {
                        two = 0; float k = Sin(Beat * 2); a = Stand(); a.Hip = P(0, -.19f, -.03f); a.FootR = P(.085f, .062f, -.21f); a.ToeR = 58; a.FootL = P(-.09f, Sole, .1f); a.HipP = 12; a.ChestP = 24; a.HeadP = 16; a.R = P(.07f + .03f * k, .24f, .27f + .05f * k); a.RD = P(-.45f, -.42f, .8f); a.L = P(-.1f, .2f, .27f); a.LD = P(.5f, 0, .8f); a.ChestY = 6 * k; return a;
                    }
                case Models.Job.Scythe: // weiter Bogen von rechts nach links, dann zurückholen
                    {
                        float t = Frac(Time * .6f + Rnd(18)), k = S01(0, .42f, t) * (1 - S01(.52f, 1, t)), back = S01(.45f, .6f, t) * (1 - S01(.88f, 1, t)), w = Lerp(58, -56, k) * MathF.PI / 180, sw = MathF.Sin(w), cw = MathF.Cos(w); two = -.2f; a = Stand(); a.FootR = P(.13f, Sole, -.06f); a.FootL = P(-.12f, Sole, .1f); a.TurnR = 26; a.TurnL = -10;
                        a.Hip = P(.025f * sw, -.045f, .01f); a.HipY = 12 * sw; a.ChestP = 20; a.ChestY = 30 * sw; a.HeadP = 10; a.HeadY = -10 * sw; a.R = P(.07f + .14f * sw, .44f + .05f * back, .17f + .06f * cw); a.RD = P(.74f * sw, -.62f + .14f * back, .74f * cw); return a;
                    }
                case Models.Job.Peel: // Schieber in den Ofen, kurz halten, herausziehen
                    {
                        float t = Frac(Time * .4f + Rnd(18)), k = S01(.08f, .32f, t) * (1 - S01(.5f, .76f, t)), tip = S01(.3f, .38f, t) * (1 - S01(.42f, .52f, t)); two = .21f; a = Stand(); a.FootR = P(.1f, Sole, -.13f); a.FootL = P(-.08f, Sole, .1f); a.TurnR = 34; a.ToeR = 20 * k; a.FootR.Y += .02f * k;
                        a.Hip = P(0, -.02f - .012f * k, -.03f + .09f * k); a.HipY = 14; a.ChestP = 7 + 15 * k; a.ChestY = 26 - 34 * k; a.HeadP = 6; a.HeadY = -18 + 20 * k; a.R = P(.13f - .03f * k, .47f + .02f * tip, -.06f + .24f * k); a.RD = P(-.08f, -.2f - .06f * tip, 1); return a;
                    }
                case Models.Job.Rod: // warten, anschlagen, den Fisch abnehmen, neu auswerfen
                    {
                        float k = Beat, hold = S01(0, .03f, k) * (1 - S01(.2f, .235f, k)), swing = S01(.2f, .25f, k) * (1 - S01(.265f, .295f, k)), take = S01(.05f, .09f, k) * (1 - S01(.17f, .2f, k)), nod = k > .3f ? Sin(Time * .31f + Rnd(18)) : 0, tug = k > .93f ? Sin(k * 46) * S01(.93f, .96f, k) : 0; two = Lerp(-.19f, 0, take); if (take > .5f) two = 0;
                        a = Stand(); a.FootR = P(.1f, Sole, -.1f); a.FootL = P(-.09f, Sole, .1f); a.TurnR = 34; a.TurnL = -8; a.Hip = P(0, -.014f, -.02f * hold); a.HipY = 10; a.ChestP = 6 - 10 * hold - 5 * swing + 1.5f * nod; a.ChestY = 8; a.HeadP = 8 + 5 * nod - 6 * hold; a.HeadY = -6 + 16 * nod * (1 - hold);
                        a.R = P(.1f, .46f, .2f); a.RD = P(-.02f, .3f + .025f * nod - .06f * tug, 1); a.L = P(-.09f, .4f, .16f); a.LD = P(.6f, .3f, .7f); b = a; b.R = P(.13f, .62f, .13f); b.RD = P(-.02f, 1.05f, .62f); var c = a; c.R = P(.15f, .72f, -.02f); c.RD = P(.05f, .8f, -.75f);
                        if (take > 0) { b.L = V3.Mix(b.L, P(-.04f, .6f, .33f), take); b.LD = P(.3f, .8f, .5f); b.HeadP = 2; } a = Stance.Mix(a, b, hold); return Stance.Mix(a, c, swing);
                    }
                case Models.Job.Paddle: // im Kessel rühren
                    {
                        float c = Cos(Time * .42f + Rnd(18)), q = Sin(Time * .42f + Rnd(18)); two = -.17f; a = Stand(); a.FootR = P(.1f, Sole, -.07f); a.FootL = P(-.09f, Sole, .07f); a.TurnR = 24; a.Hip = P(.02f * c, -.015f, .02f + .014f * q); a.ChestP = 15 + 4 * q; a.ChestY = 9 * c; a.HeadP = 13; a.R = P(.05f + .075f * c, .6f, .27f + .05f * q); a.RD = P(-.2f * c, -1, .22f - .16f * q); return a;
                    }
                default: // Hacke: in den Boden und zu sich ziehen
                    {
                        two = -.22f; float drag = S01(.0f, .3f, Beat) * (1 - up); a = Lunge(f, .0f, .05f, 24 - 6 * drag, -6, P(.08f, .5f, .24f - .08f * drag), P(-.05f, -.72f - .12f * drag, .7f - .1f * drag)); b = Coil(f, .01f, 5, 12, P(.13f, .72f, .14f), P(.04f, .38f, .92f)); break;
                    }
            }
            a.HeadP = 8; b.HeadP = 4; return Stance.Mix(a, b, up);
        }

        /// <summary>Mit dem vollen Krug in der Hand.</summary>
        static Stance Served() { var s = Stand(); s.R = P(.17f, .45f, .19f); s.RD = P(-.2f, 0, 1); return s; }
        /// <summary>Gast auf der Bank: Krug auf dem Tisch, dazwischen trinken, anstoßen, lachen und erzählen; jeder zu seiner Zeit.</summary>
        Stance Drinking()
        {
            float every = 5 + 3 * Rnd(20), t = Time + Rnd(21) * every * 5; int turn = (int)MathF.Floor(t / every); float u = (t - turn * every) / 3f; int pick = (int)(MeshData.Hash(Seed, turn + 80) * 5); float q = Sin(Time * .9f + Rnd(22));
            var s = Stand(); s.Hip = P(0, Models.SeatAt / 1.15f + .045f - .39f, -.03f); s.HipP = -3; s.ChestP = 9; s.FootR = P(.07f, Sole, .17f); s.FootL = P(-.075f, Sole, .15f); s.TurnR = 12; s.TurnL = -14; s.R = P(.13f, .375f, .2f); s.RD = P(-.25f, 0, 1); s.L = P(-.14f, .345f, .19f); s.LD = P(.55f, 0, .8f); s.HeadY = 26 * MathF.Tanh(2 * Sin(Time * .09f + Rnd(23))); s.HeadP = 4; if (u > 1) return s;
            float w = S01(0, .24f, u) * (1 - S01(.76f, 1, u)); var g = s; switch (pick)
            {
                case 0: case 1: g.R = P(.05f, .555f, .125f); g.RD = P(-.35f, .62f, .7f); g.HeadP = -15; g.HeadY = 0; g.ChestP = 2; break;
                case 2: g.R = P(.09f, .56f + .012f * q, .3f); g.RD = P(-.1f, .12f, 1); g.ChestP = 15; g.HeadP = -4; g.HeadY = 0; break;
                case 3: g.L = P(-.15f, .5f + .035f * q, .2f); g.LD = P(-.1f, .9f, .45f); g.HeadY = -24; g.ChestY = -9; break;
                default: g.ChestP = -5 + 3 * MathF.Abs(q); g.HeadP = -13 + 5 * q; g.Hip.Y += .006f * MathF.Abs(q); break;
            }
            return Stance.Mix(s, g, w);
        }

        // ------------------------------------------------------------ Sterben
        static Take[] falls; static Take[] Falls => Set(ref falls, "sturz1", "sturz2", "sturz3", "sturz4");
        Stance alive; bool lived;
        /// <summary>Wie weit die Waffe über und unter die Hand hinausragt.</summary>
        static void Heft(Style st, out float tip, out float butt)
        {
            tip = .5f; butt = .3f; switch (st) { case Style.Spear: case Style.Lance: case Style.Harpoon: tip = .95f; butt = .7f; break; case Style.Bow: tip = butt = .5f; break; case Style.Tool: case Style.Hammer: tip = .72f; butt = .4f; break; case Style.Flail: tip = .75f; butt = .4f; break; case Style.Staff: case Style.Banner: tip = 1.1f; butt = .7f; break; case Style.Noble: tip = .85f; butt = .2f; break; case Style.Gun: tip = .8f; butt = .5f; break; case Style.Throw: case Style.Twin: tip = .4f; butt = .15f; break; }
        }
        /// <summary>
        /// Fallen nach Aufnahmen: vornüber auf die Knie und aufs Gesicht, rückwärts über das Gesäß, seitlich, lang hintenüber. Aus der letzten Haltung im Leben gleitet der Körper hinein.
        /// Die Haltung gilt im mitkippenden Raum; Waffe und Schild kommen flach zu liegen.
        /// </summary>
        void FallOver(Rig r, int o, in Xf root, float t, int way, Style st, float skip = 0)
        {
            var take = Falls[way % 4]; float into = S01(0, .2f, t), at = (t + skip) / take.Long, flat = S01(.3f, .95f, at); var from = o == r.Man && lived ? alive : Stand(); var s = take.At(at); var end = take.At(1); if (into < 1) s = Stance.Mix(from, s, into);
            // Der Aufprall federt kurz nach
            float hit = (at - .8f) * take.Long, jar = hit > 0 ? MathF.Exp(-9 * hit) * MathF.Sin(24 * hit) : 0; Xf Tip(float a) => Xf.Rot(0, take.Way) * Xf.Rot(a) * Xf.Rot(0, -take.Way); var fall = Tip(s.Tilt + 1.6f * jar * MathF.Sign(s.Tilt)); var inv = fall.Inv(); var last = Tip(end.Tilt); var e = new Extra { HeadP = 4 * jar }; var sky = P(0, 1, 0);
            // Waffe und Bogen sinken aus der letzten Lage flach zu Boden, ohne mit einem Ende hineinzustechen
            Heft(st, out float tip, out float butt); V3 Sink(V3 was, V3 to, V3 hand) { var d = Stance.Slerp(was.Normalized(), to.Normalized(), flat); float h = MathF.Max(0, fall.At(hand).Y - .02f); d.Y = Math.Clamp(d.Y, -h / tip, h / butt); return inv.Dir(d.Normalized()); }
            if (st == Style.Spear || st == Style.Sword || st == Style.Harpoon || st == Style.Throw || st == Style.Lance || st == Style.Mace) { s.LD = inv.Dir(Stance.Slerp(from.LD.Normalized(), sky, flat)); var side = inv.Dir(P(.3f, 0, .95f)); s.LU = V3.Mix(V3.Mix(from.LU, V3.Cross(s.LD, P(0, 1, 0)), into), side - s.LD * V3.Dot(side, s.LD), flat); } else if (st == Style.Bow) { s.LU = default; s.LD = Sink(from.LD, last.Dir(end.LD), s.L); }
            if (st != Style.Bow) s.RD = Sink(from.RD, last.Dir(end.RD), s.R);
            float g = go; go = 0; Man(r, o, root * fall, s, e, 0, 1, floor: 0); go = g; int x = o + Bones.Extra; var h = Skin[o + (st == Style.Bow ? Bones.HandL : Bones.HandR)];
            if (st == Style.Bow || st == Style.Cross) Skin[x] = h * Xf.Id.Scaled(.001f).Around(r.Joint[x]);
            else if (st == Style.Flail) { var m = h; m.O = h.At(Bones.Grip + P(0, 0, .5f)); Skin[x] = m * Xf.Rot(0, 34 * flat, 0) * Xf.Move(r.Joint[x] * -1); }
            else if (st == Style.Harpoon || st == Style.Throw || st == Style.Gun) { var m = h; m.O = h.At(Bones.Grip); Skin[x] = m * Xf.Move(r.Joint[x] * -1); if (st == Style.Gun) Rod(o, m, 0); }
        }
    }
}
