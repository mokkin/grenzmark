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
            s.ToeR = F(a.ToeR, b.ToeR, t); s.ToeL = F(a.ToeL, b.ToeL, t); s.TurnR = F(a.TurnR, b.TurnR, t); s.TurnL = F(a.TurnL, b.TurnL, t); s.Fix = F(a.Fix, b.Fix, t); return s;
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
        float go, run, ready, goV, runV, readyV, cock, hips, phase, pull, lie, graze, cape, capeV, wheel, lastSince = 99, carry, climb, landed = 99; int blow; bool begun; V3 tip, tipOld, flag; readonly Walker[] crew = { new Walker(), new Walker() };
        sealed class Walker { public V3 Pos; public float Yaw, Go, Phase; public bool Set; }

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
        const float Lift = .08f, Sole = .036f;
        static V3 Slim(V3 p, float fix) { float a = MathF.Abs(p.X), x = a < .155f ? a * .7f : .1085f + (a - .155f) * .95f; return P(Lerp(p.X < 0 ? -x : x, p.X, fix), p.Y, p.Z); }
        void Man(Rig r, int o, in Xf root, Stance s, in Extra e, float two = 0, float capeBase = 3, float feet = .74f)
        {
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
                var pole = Xf.Rot(0, (turn + s.HipY + e.HipY) * .5f).Dir(P(side * .12f, 0, 1)); Bend(a, t, (J[l + 1] - J[l]).Length(), (J[l + 2] - J[l + 1]).Length(), pole, out var k, out var f, out var ax); ax *= -1;
                Skin[l] = Bone(a, k, ax, J[l], J[l + 1], P(1, 0, 0)); Skin[l + 1] = Bone(k, f, ax, J[l + 1], J[l + 2], P(1, 0, 0)); knee[i] = k; ankle[i] = f; var fo = Xf.Rot(toe, turn); fo.O = f; Skin[l + 2] = fo * Xf.Move(J[l + 2] * -1);
            }
            Drape(r, o, hs, root);
            // Arme: rechts zuerst, bei Zweihandwaffen greift links auf denselben Schaft
            V3 rg = carryAlong.At(s.R) + e.R, rd = carryAlong.Dir(s.RD), lg = carryAlong.At(s.L) + e.L, ld = carryAlong.Dir(s.LD); if (two != 0)
            {
                // Die linke Hand gleitet am Schaft, soweit der Arm reicht
                var ax = rd.Normalized(); var from = cs.At(G(Bones.ArmL)) - rg; float along = V3.Dot(from, ax), off = (from - ax * along).Length(), reach = (G(Bones.ForeL) - G(Bones.ArmL)).Length() + (G(Bones.HandL) - G(Bones.ForeL)).Length() + .012f; if (off > reach) { rg += (from - ax * along) * ((off - reach + .004f) / off); off = reach - .004f; } float room = off < reach ? MathF.Sqrt(reach * reach - off * off) : 0;
                two = Math.Clamp(two, along - room, along + room); lg = rg + ax * two; ld = rd;
            }
            Arm(r, o, 1, cs, rg, rd, V3.Dot(flag, flag) > 0 ? carryAlong.Dir(flag) : default); Arm(r, o, -1, cs, lg, ld, two != 0 ? default : carryAlong.Dir(s.LU));
            // Umhang hängt lotrecht, liegt aber am Rücken an; Fahrtwind und Trägheit heben ihn
            float want = MathF.Max(capeBase, -(s.HipP + s.ChestP + e.HipP + e.ChestP)) + go * (9 + 26 * run) + (1.5f + 7 * go) * Sin(Time * (1.1f + go) + Rnd(3)); float acc = (want - cape) * 70 - capeV * 9; capeV += acc * MathF.Min(Dt, .03f); cape += capeV * MathF.Min(Dt, .03f);
            Skin[o + Bones.Cape] = cs * Xf.Rot(cape).Around(G(Bones.Cape)); Skin[o + Bones.Cape2] = Skin[o + Bones.Cape] * Xf.Rot(cape * .35f + capeV * .02f + (2 + 8 * go) * Sin(Time * 1.7f + Rnd(4)), 0, 3 * Sin(Time * .9f + Rnd(5))).Around(G(Bones.Cape2)); Skin[o + Bones.Extra] = Skin[o + Bones.HandR];
            for (int i = o; i < o + Bones.Man; i++) Skin[i] = root * Skin[i];
        }
        readonly V3[] knee = new V3[2], ankle = new V3[2]; readonly float[] hang = new float[32]; int draped;
        /// <summary>
        /// Langes Gewand: Jede der vier Bahnen hängt am Gürtel nach unten, wird von Knien und Schienbeinen gestoßen und schwingt träge nach.
        /// Gerechnet wird im Raum der Hüfte, so liegt der Stoff in jeder Haltung richtig an.
        /// </summary>
        void Drape(Rig r, int o, in Xf hips, in Xf root)
        {
            bool mate = o != r.Man; int q = mate ? r.MateSkirt : r.Skirt; if (q < 0) return; int m = mate ? 16 : 0, flagged = mate ? 2 : 1; float hem = mate ? r.MateHem : r.Hem; bool fresh = (draped & flagged) == 0; draped |= flagged; var inv = hips.Inv(); var down = inv.Dir(root.Inv().Dir(P(0, -1, 0))).Normalized(); float up = S01(.35f, .85f, root.Y.Y);
            float gp = Math.Clamp(MathF.Atan2(-down.Z, -down.Y) * 57.3f, -42, 42) * up, gr = Math.Clamp(MathF.Atan2(down.X, -down.Y) * 57.3f, -30, 30) * up; float h = MathF.Min(Dt, .05f) / 3; Span<float> push = stackalloc float[8];
            for (int i = 0; i < 4; i++)
            {
                int near = i < 2 ? 0 : 1; bool front = i == 0 || i == 3; float side = i < 2 ? 1 : -1, lead = 0, wide = 0; for (int l = 0; l < 2; l++)
                {
                    V3 k = inv.At(knee[l]), f = inv.At(ankle[l]); float share = l == near ? 1 : .55f; void Touch(V3 p, float rad, ref float lead, ref float wide) { float dy = MathF.Max(.05f, .345f - p.Y), z = front ? p.Z + rad - .064f : -.060f - p.Z + rad; lead = MathF.Max(lead, MathF.Atan2(z, dy) * 57.3f * share); if (l == near) wide = MathF.Max(wide, MathF.Atan2(side * p.X + rad - .106f, dy) * 57.3f); }
                    if (k.Y > hem) Touch(k, front ? .050f : .040f, ref lead, ref wide); if (f.Y < hem && k.Y > hem) f = V3.Mix(k, f, (k.Y - hem) / (k.Y - f.Y)); Touch(f, front ? .047f : .024f, ref lead, ref wide);
                }
                push[i] = front ? MathF.Min(lead * 1.10f, 58) : MathF.Min(lead * .9f, 44); push[i + 4] = MathF.Min(wide, 40);
            }
            for (int i = 0; i < 4; i++)
            {
                bool front = i == 0 || i == 3; float side = i < 2 ? 1 : -1, stir = up * ((1.1f + 2.6f * go) * Sin(Time * (.55f + .5f * go) + Rnd(3) + .19f * i)), pitch = gp + up * go * (3.5f + 10 * run) + stir, roll = gr + .8f * stir;
                // Der Stoff ist rundum einer: Was vorn hinausgedrückt wird, fehlt hinten
                pitch += front ? .22f * push[i == 0 ? 1 : 2] : -.22f * push[i == 1 ? 0 : 3]; int s = m + i * 4; if (fresh) { hang[s] = pitch; hang[s + 2] = roll; hang[s + 1] = hang[s + 3] = 0; }
                for (int k = 0; k < 3; k++) { hang[s + 1] += (62 * (pitch - hang[s]) - 5.2f * hang[s + 1]) * h; hang[s] += hang[s + 1] * h; hang[s + 3] += (62 * (roll - hang[s + 2]) - 5.2f * hang[s + 3]) * h; hang[s + 2] += hang[s + 3] * h; }
                float kp = front ? -push[i] : push[i]; if (front ? hang[s] > kp : hang[s] < kp) { float old = hang[s]; hang[s] = Lerp(old, kp, fresh ? 1 : 1 - MathF.Exp(-55 * Dt)); if (Dt > 0) hang[s + 1] = Lerp(hang[s + 1], (hang[s] - old) / Dt, .35f); }
                float kr = side * push[i + 4]; if (push[i + 4] > 0 && side * hang[s + 2] < push[i + 4]) { hang[s + 2] = Lerp(hang[s + 2], kr, fresh ? 1 : 1 - MathF.Exp(-55 * Dt)); hang[s + 3] *= .6f; }
                Skin[q + i] = root * hips * Xf.Rot(hang[s], 0, hang[s + 2]).Around(Rig.Hinge[i]);
            }
        }
        void Arm(Rig r, int o, int side, in Xf chest, V3 grip, V3 dir, V3 up)
        {
            var J = r.Joint; int a = o + (side > 0 ? Bones.ArmR : Bones.ArmL); V3 g = P(Bones.Grip.X * side, Bones.Grip.Y, Bones.Grip.Z), sh = chest.At(J[a]); float l1 = (J[a + 1] - J[a]).Length(), l2 = (J[a + 2] - J[a + 1]).Length();
            // Reicht der Arm nicht, kommt die Schulter ein Stück mit
            var far = grip - sh; float over = far.Length() - (l1 + l2 + .026f); if (over > 0) sh += far.Normalized() * MathF.Min(over, .045f);
            float high = S01(-.02f, .2f, grip.Y - sh.Y); var pole = chest.Dir(P(side * Lerp(.42f, 1f, high), Lerp(-.62f, -.1f, high), Lerp(-.8f, .35f, high))); dir = dir.Normalized(); bool free = V3.Dot(up, up) < .01f; V3 wrist = grip, el = grip, en = grip, ax = P(1, 0, 0); var h = Xf.Id;
            for (int k = 0; k < 3; k++) { Bend(sh, wrist, l1, l2, pole, out el, out en, out ax); h = Xf.Look(dir, free ? (el - en).Normalized() + P(0, .22f, 0) : up); wrist = grip + h.Dir(J[a + 2] - g); }
            Bend(sh, wrist, l1, l2, pole, out el, out en, out ax); h.O = en + h.Dir(g - J[a + 2]); Skin[a + 2] = h * Xf.Move(g * -1);
            // Drehung der Hand verteilt sich auf den Unterarm
            Skin[a] = Bone(sh, el, ax, J[a], J[a + 1], P(1, 0, 0)); var tw = V3.Mix(ax, V3.Dot(h.X, ax) < 0 ? h.X * -1 : h.X, .5f); Skin[a + 1] = Bone(el, en, tw, J[a + 1], J[a + 2], P(1, 0, 0));
        }

        // ------------------------------------------------------------ Gehen und Laufen
        /// <summary>Schrittlänge je Doppelschritt; die Füße stehen fest auf dem Boden, solange sie tragen.</summary>
        static float StrideOf(float run) => Lerp(.66f, 1.0f, run);
        static void FootStep(float p, float duty, float a, float lift, out float z, out float y, out float toe)
        {
            p = Frac(p);
            if (p < duty) { float t = p / duty, u = Ramp(.62f, 1, t), v = 1 - Ramp(0, .16f, t); z = a * (1 - 2 * t); toe = 38 * u * u - 16 * v; y = Sole + .04f * u * u + .008f * v; }
            else { float t = (p - duty) / (1 - duty), q = t * t * (3 - 2 * t), back = (1 - t) * (1 - t); z = -a + 2 * a * q + a * .14f * MathF.Sin(MathF.PI * t) * t; y = Sole + .04f * back + .008f * t * t + lift * MathF.Sin(MathF.PI * MathF.Pow(t, .75f)); toe = 38 * back + 22 * MathF.Sin(MathF.PI * MathF.Min(1, t * 1.6f)) * (1 - t) - 16 * t * t; }
        }
        static void Gait(ref Stance s, ref Extra e, float ph, float w, float run, float arms)
        {
            if (w < .01f) return; float duty = Lerp(.62f, .40f, run), a = StrideOf(run) * duty / 2, lift = Lerp(.035f, .1f, run), wide = Lerp(.055f, .038f, run);
            FootStep(ph, duty, a, lift, out var z, out var y, out var t); s.FootR = V3.Mix(s.FootR, P(wide, y, z), w); s.ToeR = Lerp(s.ToeR, t, w); s.TurnR = Lerp(s.TurnR, 5, w); FootStep(ph + .5f, duty, a, lift, out z, out y, out t); s.FootL = V3.Mix(s.FootL, P(-wide, y, z), w); s.ToeL = Lerp(s.ToeL, t, w); s.TurnL = Lerp(s.TurnL, -5, w);
            float mid = ph - duty / 2; e.Hip += P(.014f * Cos(mid) * (1 - .5f * run), Lerp(-.012f, -.03f, run) + Cos(mid * 2) * Lerp(.010f, -.024f, run), 0) * w; e.HipY += -(5 + 3 * run) * Cos(ph) * w; e.HipR += -3.2f * Cos(mid) * w; e.ChestY += (8 + 7 * run) * Cos(ph - .03f) * w * (.6f + .4f * arms); e.ChestR += 3 * Cos(mid) * w; e.ChestP += Lerp(3, 11, run) * w; e.HipP += 4 * run * w; e.HeadP += -3 * run * w + 1.5f * Cos(mid * 2) * w;
            float sw = Cos(ph - .035f) * w * arms * (.75f + .3f * run); e.R += P(-.01f * MathF.Abs(sw), .035f * run * w * arms + .02f * MathF.Abs(sw), -.115f * sw); e.L += P(.01f * MathF.Abs(sw), .035f * run * w * arms + .02f * MathF.Abs(sw), .115f * sw);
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
        /// <summary>Haltungen je Waffe: Ruhe, Marsch, Kampf, Ausholen, Treffer, Nachschwung; arms = wie weit die Arme beim Gehen pendeln.</summary>
        void Poses(Style st, int n, out Stance idle, out Stance march, out Stance guard, out Stance back, out Stance hit, out Stance after, out float two, out float arms)
        {
            idle = Stand(); march = idle; two = 0; arms = .3f; bool shield = false; V3 si = P(-.22f, .44f, .09f), sg = P(-.09f, .54f, .22f);
            switch (st)
            {
                case Style.Spear:
                    shield = true; idle.R = P(.25f, .53f, .09f); idle.RD = P(0, 1, .05f); march.R = P(.22f, .52f, .1f); march.RD = P(.06f, .93f, .36f); guard = Fight(.04f, 22, 14, P(.21f, .55f, .0f), P(-.12f, .04f, 1));
                    if (n % 3 == 1) { back = Coil(guard, .04f, -4, 34, P(.21f, .82f, -.1f), P(-.04f, -.1f, 1)); hit = Lunge(guard, .09f, .05f, 16, -22, P(.07f, .7f, .33f), P(-.02f, -.24f, 1)); } else { back = Coil(guard, .05f, 2, 38, P(.22f, .52f, -.15f), P(-.1f, .03f, 1)); hit = Lunge(guard, .1f, .055f, 13, -26, P(.06f, .57f, .36f), P(0, .02f, 1)); }
                    after = Stance.Mix(hit, guard, .55f); break;
                case Style.Sword:
                    shield = true; idle.R = P(.23f, .37f, .08f); idle.RD = P(.05f, -.5f, .85f); march.R = P(.22f, .4f, .1f); march.RD = P(.1f, .75f, .65f); guard = Fight(.04f, 24, 14, P(.22f, .6f, .03f), P(-.1f, .85f, .5f)); sg = P(-.06f, .53f, .23f);
                    if (n % 3 == 0) { back = Coil(guard, .03f, -8, 36, P(.17f, .92f, -.07f), P(.08f, .5f, -.86f)); hit = Lunge(guard, .08f, .05f, 18, -24, P(.05f, .56f, .3f), P(-.05f, .0f, 1)); after = Lunge(guard, .06f, .06f, 24, -34, P(-.04f, .36f, .22f), P(-.35f, -.6f, .7f)); }
                    else if (n % 3 == 1) { back = Coil(guard, .02f, 0, 48, P(.33f, .7f, -.05f), P(.75f, .4f, -.52f)); hit = Lunge(guard, .07f, .045f, 9, -20, P(.06f, .6f, .32f), P(-.2f, .05f, 1)); after = Lunge(guard, .05f, .045f, 10, -46, P(-.13f, .55f, .24f), P(-.95f, .02f, .3f)); }
                    else { back = Coil(guard, .05f, 3, 40, P(.23f, .54f, -.13f), P(-.05f, .06f, 1)); hit = Lunge(guard, .11f, .06f, 14, -28, P(.05f, .61f, .37f), P(0, .02f, 1)); after = Stance.Mix(hit, guard, .5f); }
                    break;
                case Style.Hammer:
                    two = -.22f; idle.R = P(.13f, .5f, .15f); idle.RD = P(-.25f, -1, .12f); idle.ChestP = 5; march.R = P(.17f, .55f, .1f); march.RD = P(.1f, .72f, -.68f); arms = .12f; guard = Fight(.045f, 26, 16, P(.19f, .56f, .08f), P(-.25f, .82f, .5f));
                    if (n % 2 == 0) { back = Coil(guard, .03f, -14, 24, P(.09f, .93f, -.05f), P(.05f, .35f, -.94f)); hit = Lunge(guard, .1f, .09f, 32, -12, P(.03f, .47f, .29f), P(0, -.12f, 1)); after = Lunge(guard, .09f, .1f, 36, -14, P(.02f, .36f, .24f), P(-.05f, -.55f, .83f)); }
                    else { back = Coil(guard, .02f, 2, 52, P(.27f, .62f, -.08f), P(.8f, .25f, -.55f)); hit = Lunge(guard, .08f, .06f, 14, -18, P(.07f, .54f, .3f), P(-.2f, 0, 1)); after = Lunge(guard, .06f, .06f, 14, -48, P(-.14f, .52f, .22f), P(-.96f, .05f, .2f)); }
                    break;
                case Style.Flail:
                    two = -.19f; idle.R = P(.2f, .5f, .13f); idle.RD = P(-.12f, .95f, .22f); march.R = P(.17f, .56f, .1f); march.RD = P(.12f, .7f, -.7f); arms = .12f; guard = Fight(.035f, 24, 14, P(.18f, .56f, .1f), P(-.15f, .8f, .55f));
                    if (n % 2 == 0) { back = Coil(guard, .03f, -10, 26, P(.11f, .91f, -.05f), P(.1f, .55f, -.83f)); hit = Lunge(guard, .09f, .06f, 24, -16, P(.04f, .56f, .3f), P(0, .12f, 1)); after = Lunge(guard, .07f, .06f, 26, -22, P(-.02f, .45f, .25f), P(-.2f, -.25f, .95f)); }
                    else { back = Coil(guard, .02f, 0, 50, P(.26f, .72f, -.07f), P(.75f, .5f, -.43f)); hit = Lunge(guard, .07f, .05f, 12, -18, P(.07f, .6f, .3f), P(-.15f, .12f, 1)); after = Lunge(guard, .05f, .05f, 12, -46, P(-.12f, .58f, .22f), P(-.95f, .15f, .25f)); }
                    break;
                case Style.Harpoon:
                    shield = true; si = P(-.22f, .44f, .09f); idle.R = P(.25f, .5f, .09f); idle.RD = P(0, 1, .06f); march.R = P(.22f, .5f, .1f); march.RD = P(.05f, .9f, .42f); guard = Fight(.025f, 30, 24, P(.22f, .74f, -.04f), P(-.06f, .1f, 1)); sg = P(-.12f, .58f, .22f);
                    back = Coil(guard, .06f, -9, 44, P(.21f, .84f, -.16f), P(-.03f, .16f, 1)); hit = Lunge(guard, .1f, .04f, 18, -30, P(.04f, .78f, .3f), P(0, -.12f, 1)); after = Lunge(guard, .08f, .05f, 26, -40, P(-.04f, .5f, .26f), P(-.2f, -.5f, .85f)); break;
                case Style.Staff:
                    idle.R = P(.24f, .56f, .1f); idle.RD = P(0, 1, .03f); march.R = P(.23f, .56f, .12f); march.RD = P(0, 1, .12f); arms = .55f; idle.L = P(-.17f, .38f, .09f); guard = Stand(); guard.R = P(.21f, .72f, .16f); guard.RD = P(-.04f, 1, .16f); guard.L = P(-.09f, .68f, .29f); guard.LD = P(-.75f, .1f, .3f); guard.HeadP = 6; guard.ChestP = 5; guard.FootL = P(-.08f, Sole, .09f);
                    back = guard; back.R = P(.2f, .82f, .1f); hit = guard; hit.R = P(.14f, .74f, .26f); hit.RD = P(-.05f, .8f, .6f); after = guard; break;
                case Style.Lance:
                    shield = true; idle.R = P(.25f, .5f, .06f); idle.RD = P(.04f, 1, .04f); march.R = P(.24f, .5f, .07f); march.RD = P(.05f, .86f, .5f); guard = Stand(); guard.R = P(.21f, .56f, .02f); guard.RD = P(-.05f, .02f, 1); guard.ChestP = 7; guard.ChestY = 10; sg = P(-.1f, .56f, .2f);
                    back = guard; back.R = P(.22f, .55f, -.14f); back.ChestY = 32; back.ChestP = 0; hit = guard; hit.R = P(.11f, .58f, .3f); hit.RD = P(-.03f, -.1f, 1); hit.ChestY = -22; hit.ChestP = 18; after = Stance.Mix(hit, guard, .5f); break;
                case Style.Mace:
                    shield = true; idle.R = P(.24f, .46f, .1f); idle.RD = P(.02f, .8f, .6f); march.R = P(.24f, .46f, .1f); march.RD = P(.02f, .8f, .6f); guard = Stand(); guard.R = P(.25f, .68f, .04f); guard.RD = P(-.02f, .95f, .3f); guard.ChestY = 12; guard.ChestP = 4; sg = P(-.1f, .56f, .2f); back = guard; back.R = P(.22f, .94f, -.07f); back.RD = P(.1f, .5f, -.86f); back.ChestY = 32; back.ChestP = -8;
                    hit = guard; hit.R = P(.2f, .54f, .28f); hit.RD = P(0, -.25f, 1); hit.ChestY = -16; hit.ChestP = 22; after = hit; after.R = P(.18f, .4f, .2f); after.RD = P(-.05f, -.75f, .65f); after.ChestP = 26; break;
                case Style.Banner:
                    idle.R = P(.24f, .52f, .1f); idle.RD = P(0, 1, .02f); march.R = P(.23f, .53f, .11f); march.RD = P(.03f, .97f, -.16f); idle.L = march.L = P(-.05f, .5f, .2f); guard = idle; guard.RD = P(-.02f, .35f, .95f); guard.R = P(.22f, .55f, .04f); guard.L = P(-.05f, .5f, .2f); guard.ChestP = 6; back = guard; back.R = P(.23f, .54f, -.1f); back.ChestY = 24; hit = guard; hit.R = P(.12f, .57f, .28f); hit.RD = P(0, .02f, 1); hit.ChestY = -18; hit.ChestP = 14; after = Stance.Mix(hit, guard, .5f); break;
                case Style.Bow:
                    idle.L = P(-.21f, .4f, .09f); idle.LD = P(.05f, .6f, .8f); march = idle; march.LD = P(.1f, .25f, .96f); arms = .5f; guard = new Stance { HipY = 40, ChestY = 40, FootL = P(-.02f, Sole, .14f), FootR = P(.03f, Sole, -.14f), TurnL = 14, TurnR = 74, L = P(-.02f, .67f, .42f), LD = P(.04f, 1, -.1f), R = P(.03f, .67f, .29f), RD = P(0, 1, 0), HeadR = -6 }; back = hit = after = guard; break;
                case Style.Cross:
                    two = .2f; idle.R = P(.12f, .47f, .12f); idle.RD = P(-.62f, .16f, .75f); march.R = P(.12f, .5f, .13f); march.RD = P(-.66f, .3f, .68f); arms = .12f; guard = Fight(.02f, 26, 14, P(.075f, .68f, .1f), P(-.02f, .05f, 1)); guard.HeadR = -9; back = hit = after = guard; break;
                case Style.Throw: shield = true; ThrowPoses(n, out idle, out march, out guard, out back, out hit, out after); break;
                case Style.Twin: arms = .55f; TwinPoses(n, out idle, out march, out guard, out back, out hit, out after); break;
                case Style.Noble: NoblePoses(n, out idle, out march, out guard, out back, out hit, out after, out two); arms = .1f; break;
                case Style.Gun: arms = .3f; GunPoses(Seed, out idle, out march, out guard); back = hit = after = guard; break;
                default:
                    idle.R = P(.23f, .42f, .1f); idle.RD = P(.05f, -.92f, .38f); idle.L = P(-.19f, .37f, .06f); march.R = P(.17f, .56f, .1f); march.RD = P(.06f, .62f, -.78f); arms = .75f; guard = Fight(.03f, 18, 12, P(.2f, .6f, .06f), P(-.1f, .8f, .55f)); back = Coil(guard, .03f, -8, 34, P(.17f, .9f, -.06f), P(.08f, .5f, -.86f)); hit = Lunge(guard, .07f, .04f, 18, -20, P(.05f, .56f, .3f), P(-.05f, -.05f, 1)); after = Stance.Mix(hit, guard, .4f); break;
            }
            if (st == Style.Banner || st == Style.Tool || st == Style.Staff || st == Style.Bow || st == Style.Twin || st == Style.Gun || two != 0) return;
            if (shield) { Guarded(ref idle, si, P(-.6f, 0, .8f)); Guarded(ref march, P(-.2f, .46f, .12f), P(-.42f, .02f, .9f)); Guarded(ref guard, sg, P(-.12f, .06f, 1)); Guarded(ref back, sg + P(.02f, .03f, .02f), P(-.05f, .1f, 1)); Guarded(ref hit, P(-.2f, .5f, .08f), P(-.6f, .05f, .8f)); Guarded(ref after, P(-.17f, .5f, .12f), P(-.45f, .05f, .9f)); }
        }
        /// <summary>So lange braucht die Waffe, bis sie wieder in der Deckung ist: Schweres schwingt länger nach.</summary>
        static float Drag(Style st) => st == Style.Hammer ? .95f : st == Style.Noble ? .84f : st == Style.Twin ? .62f : st == Style.Flail || st == Style.Mace ? .86f : st == Style.Spear || st == Style.Lance ? .6f : .72f;
        /// <summary>Hieb: ausholen vor dem Treffer, durchschlagen, nachschwingen, zurück in die Deckung. Die Kraft kommt aus der Hüfte: sie dreht vor, Schultern und Arme folgen.</summary>
        Stance Strike(in Stance guard, in Stance back, in Stance hit, in Stance after, float wind)
        {
            float rest = MathF.Min(Drag(StyleOf(Kind)), Cool * .55f); if (Since > MathF.Min(.4f, rest * .7f)) { if (Combat) { cock = S01(wind * .9f, .03f, Until); hips = S01(wind * 1.15f, .13f, Until); } else { cock = MathF.Max(0, cock - Dt * 4); hips = MathF.Max(0, hips - Dt * 3); } }
            var arm = Swing(guard, back, hit, after, Since, cock, rest); var body = Swing(guard, back, hit, after, Since + .045f * S01(0, .02f, Since + (Until < .05f ? .02f : 0)), hips, rest * 1.12f);
            arm.Hip = body.Hip; arm.HipP = body.HipP; arm.HipY = body.HipY; arm.HipR = body.HipR; arm.ChestP = Lerp(arm.ChestP, body.ChestP, .6f); arm.ChestY = Lerp(arm.ChestY, body.ChestY, .6f); arm.FootR = body.FootR; arm.FootL = body.FootL; arm.ToeR = body.ToeR; return arm;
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
            Dt = Math.Clamp(Dt, 0, .1f); float size = Models.Size(Kind) * (r.Engine < 0 && r.Horse < 0 && r.Beast < 0 ? .965f + .07f * Rnd(15) : 1), real = Moved; Moved /= size; if (!begun) { begun = true; phase = Rnd(1); cape = 4; go = Moving ? 1 : 0; }
            float over = MathF.Min(.95f, Cool * .55f); if (lastSince < over && Since >= over) blow++; lastSince = Since;
            Heavy(ref go, ref goV, Moving && Dead < 0 ? 1 : 0, Moving ? 17 : 13); Heavy(ref run, ref runV, S01(1.15f, 1.7f, Speed) * go, 9); Heavy(ref ready, ref readyV, Combat && Dead < 0 ? 1 : 0, Combat ? 13 : 5); HideTool = false; for (int i = 0; i < r.Count; i++) Skin[i] = Xf.Id;
            if (r.Ship) Vessel(r); else if (r.Engine >= 0) Machine(r); else if (r.Beast >= 0) Beast(r); else if (r.Cart >= 0) Carter(r); else if (r.Horse >= 0) Mounted(r); else OnFoot(r);
            Moved = real; if (size != 1) { var big = Xf.Id.Scaled(size); for (int i = 0; i < r.Count; i++) Skin[i] = big * Skin[i]; }
        }
        void OnFoot(Rig r)
        {
            if (Dead >= 0) { FallOver(r, r.Man, Xf.Id, Dead, Seed % 3, StyleOf(Kind)); return; }
            if (Sit > 0) { float k = S01(0, 1, Sit); var calm = new Extra(); Breathe(ref calm, 1 - .6f * k); Man(r, r.Man, Xf.Id, Stance.Mix(Served(), Drinking(), k), calm, 0, 3, Lerp(.74f, 1, k)); Finish(r, Xf.Id); return; }
            if (Kind == Kind.Settler) flag = Working && (Job == Models.Job.Peel || Job == Models.Job.Scythe) ? P(0, 1, 0) : default;     // Blatt und Sense bleiben waagerecht
            Ease(ref climb, Climbing ? 1 : 0, 11); phase += Moved / (Climbing ? .38f : StrideOf(run)); var e = new Extra(); Breathe(ref e, 1 - climb);
            // Jeder hält sich anders; der Aufprall des Hiebs geht durch den ganzen Körper
            e.ChestP += 4 * Rnd(16) - 1; e.HipY += 3 * (Rnd(17) - .5f); if (Combat && Since < .8f && StyleOf(Kind) != Style.Bow && StyleOf(Kind) != Style.Gun) { float q = MathF.Exp(-7 * Since), w = MathF.Sin(Since * 26); e.Hip += P(0, -.012f * q * MathF.Abs(w), .008f * q * w); e.ChestP += 3.5f * q * w; e.HeadP += 5 * q * MathF.Sin(Since * 26 - .8f); } var s = Armed(r, false, ref e, out float two, out float arms); if (Working && Kind == Kind.Settler) s = Labour(s, ref two); if (Loaded) { e.ChestP += 9 + 7 * go; e.HeadP -= 7; s.L = V3.Mix(s.L, P(-.1f, .6f, .12f), .85f); s.LD = Stance.Slerp(s.LD, P(.3f, .8f, .4f), .85f); }
            if (climb > .01f) { s = Stance.Mix(s, Rungs(StyleOf(Kind)), climb); if (climb > .4f) two = 0; }
            if (Kind == Kind.Berserker) Frenzy(ref s, ref e); else if (Kind == Kind.Janissary) { barrel = s.LU; s.LU = default; slip = Lerp(Lerp(-.3f, .07f, go), 0, ready); slip = Lerp(slip, .07f, climb); if (climb > .5f) barrel = P(0, -.67f, -.74f); }
            Gait(ref s, ref e, phase, go * (1 - climb), run, arms); Man(r, r.Man, Xf.Id, s, e, two, 3, Lerp(.74f, 1, climb)); Finish(r, Xf.Id);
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
            float calm = (1 - go) * (1 - ready) * k; if (calm < .02f || Working) return; float w = Sin(Time * .043f + Rnd(7)), shift = MathF.Tanh(w * 4), look = Sin(Time * .061f + Rnd(8)) + .6f * Sin(Time * .143f + Rnd(9)); e.Hip += P(.02f * shift, -.004f, 0) * calm; e.HipR += 2.6f * shift * calm; e.ChestR -= 3 * shift * calm; e.HeadY += 38 * MathF.Tanh(look * 1.6f) * calm * MathF.Abs(look) / 1.6f; e.ChestY += 5 * look * calm; e.HeadP += 3 * Sin(Time * .09f + Rnd(10)) * calm;
        }
        /// <summary>Haltung mit Waffe: Ruhe, Marsch oder Kampf, dazu kleine Gesten im Leerlauf.</summary>
        Stance Armed(Rig r, bool seated, ref Extra e, out float two, out float arms)
        {
            var st = StyleOf(Kind); int n = (int)(MeshData.Hash(Seed, blow + 40) * 97); Poses(st, n, out var idle, out var march, out var guard, out var back, out var hit, out var after, out two, out arms); if (seated) arms = 0;
            if (st == Style.Tool && !Loaded && Rnd(11) > .5f) { march.R = P(.21f, .4f, .06f); march.RD = P(0, -.25f, 1); }
            if (Kind == Kind.Settler && Bare) { idle = Stand(); march.R = idle.R; march.RD = idle.RD; march.L = idle.L; arms = .95f; } else if (Kind == Kind.Settler && Job == Models.Job.Mug) { idle = march = Served(); arms = .3f; }
            if (Kind == Kind.Settler && Job == Models.Job.Stick) { idle.R = P(.22f, .47f, .13f); idle.RD = P(.02f, 1, .1f); march.R = P(.2f, .5f, .15f); march.RD = P(.03f, 1, .16f); arms = .45f; }
            if (Kind == Kind.Settler && Combat && Job == Models.Job.Javelin) { guard = Fight(.02f, 28, 22, P(.22f, .76f, -.04f), P(-.05f, .12f, 1)); back = Coil(guard, .05f, -8, 42, P(.2f, .85f, -.15f), P(-.03f, .18f, 1)); hit = Lunge(guard, .09f, .03f, 16, -28, P(.05f, .8f, .3f), P(0, -.1f, 1)); after = Lunge(guard, .07f, .04f, 22, -36, P(-.02f, .52f, .26f), P(-.2f, -.4f, .9f)); HideTool = Since < MathF.Min(.75f, Cool * .5f); }
            if (st == Style.Staff) { float sway = Sin(Time * .55f + Rnd(2)); var heal = guard; heal.R += P(-.02f * sway, .03f * sway, .02f); heal.L += P(0, .025f * Sin(Time * .55f + .3f), .015f * sway); heal.ChestY = 6 * sway; guard = heal; Ease(ref carry, Working ? 1 : 0, 6); var h = Stance.Mix(idle, Strike(heal, back, hit, after, .4f), MathF.Max(carry, ready)); return Stance.Mix(h, march, go); }
            if (!Working && go < .3f && ready < .3f) Gesture(ref idle, st, r);
            var calm = Stance.Mix(idle, march, go); Stance fight = st == Style.Bow ? Shoot(guard, seated) : st == Style.Cross ? Crank(guard, ref two) : st == Style.Gun ? Reload(guard) : Strike(guard, back, hit, after, MathF.Min(.5f, Cool * .4f)); if (st == Style.Bow && go > .05f) fight = Stance.Mix(fight, march, go * .85f);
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
        Stance Shoot(in Stance aim, bool seated)
        {
            var s = aim; if (seated) { s.HipY = 0; s.ChestY = 62; s.L = P(-.03f, .69f, .4f); s.R = P(.04f, .69f, .28f); }
            float t = Since / Cool; bool drawn = Combat && t > .6f; if (Since < .1f) pull = 0; else Ease(ref pull, drawn ? S01(.6f, .92f, t) : 0, 22); V3 rest = s.L + P(0, .012f, -.124f), full = P(s.L.X + .05f, s.L.Y + .035f, .055f);
            var at = V3.Mix(rest, full, pull); if (t < .1f) at = V3.Mix(full, P(.09f, .73f, -.03f), S01(0, .1f, t)); else if (t < .34f) at = V3.Mix(P(.09f, .73f, -.03f), P(.08f, .84f, -.13f), S01(.1f, .3f, t)); else if (t < .56f) at = V3.Mix(P(.08f, .84f, -.13f), rest, S01(.34f, .54f, t));
            s.R = at; if (t < .56f && t > .1f) s.RD = P(.1f, .8f, .5f); s.ChestP = -2 - 3 * pull; s.HeadY = 4; s.HeadP = -2; if (Since < .25f) s.L += P(-.01f, -.02f, .015f) * (1 - Since / .25f); return s;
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
        Stance Labour(in Stance s, ref float two)
        {
            float up = Heave(Beat), jar = Beat < .14f ? MathF.Sin(Beat / .14f * 6.28f) * (1 - Beat / .14f) : 0; Stance a, b; var f = Fight(.03f, 16, 0, P(.1f, .5f, .2f), P(0, 0, 1));
            switch (Job)
            {
                case Models.Job.Axe: two = Lerp(-.15f, -.07f, up); a = Lunge(f, .02f, .035f, 17, -16, P(.07f, .5f, .26f), P(-.62f, -.12f + .05f * jar, .78f)); b = Coil(f, .02f, -3, 44, P(.21f, .77f, -.05f), P(.42f, .55f, -.72f)); break;
                case Models.Job.Pick: two = Lerp(-.17f, -.09f, up); a = Lunge(f, .02f, .07f, 34, -8, P(.05f, .44f, .27f), P(0, -.5f + .05f * jar, .87f)); b = Coil(f, .02f, -11, 14, P(.09f, .93f, .0f), P(.02f, .5f, -.86f)); break;
                case Models.Job.Hammer: two = 0; a = Lunge(f, .0f, .02f, 9, -8, P(.07f, .62f, .27f), P(-.1f, -.02f + .1f * jar, 1)); b = Coil(f, 0, 2, 20, P(.2f, .8f, .06f), P(.1f, .85f, -.5f)); a.L = b.L = P(-.09f, .55f, .27f); a.LD = b.LD = P(.7f, .2f, .6f); a.HeadP = b.HeadP = 5; break;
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
        void FallOver(Rig r, int o, in Xf root, float t, int way, Style st)
        {
            float down = Ramp(.12f, .72f, t); down *= down; float settle = t > .72f ? MathF.Exp(-(t - .72f) * 7) * MathF.Sin((t - .72f) * 20) : 0, buckle = S01(0, .3f, t), lie01 = S01(.3f, .95f, t); var e = new Extra(); var s = Stand(); Stance d; Xf fall;
            if (way == 1)
            {   // nach vorn, erst auf die Knie
                fall = Xf.Move(0, .115f * down, .04f * down) * Xf.Rot(84 * down - 5 * settle); d = Stand(); d.R = P(.29f, .74f, .07f); d.RD = P(.35f, .94f, .05f); d.L = P(-.26f, .6f, .06f); d.LD = P(-.2f, .9f, .1f); d.HeadY = 60; d.HeadP = -14; d.FootR = P(.12f, .04f, -.02f); d.FootL = P(-.1f, .07f, -.04f); d.ToeR = d.ToeL = 62; d.TurnR = 20; d.TurnL = -26;
                s.Hip = P(0, -.13f * buckle * (1 - lie01), .02f); s.ChestP = 26 * buckle * (1 - lie01); s.HeadP = 24 * buckle; s.R = V3.Mix(s.R, P(.05f, .52f, .12f), buckle); s.L = V3.Mix(s.L, P(-.06f, .5f, .12f), buckle);
            }
            else
            {   // nach hinten oder zur Seite
                float yaw = way == 2 ? 62 * down : 0; fall = Xf.Move(0, .115f * down, 0) * Xf.Rot(-86 * down + 5 * settle, yaw * .5f); d = Stand(); d.R = P(.34f, .68f, -.02f); d.RD = P(.55f, .83f, .02f); d.L = P(-.31f, .5f, -.01f); d.LD = P(-.1f, .15f, 1); d.HeadY = way == 2 ? 40 : -34; d.HeadP = -8; d.FootR = P(.13f, .03f, .03f); d.FootL = P(-.09f, .1f, .11f); d.ToeR = 46; d.ToeL = 20; d.TurnR = 40; d.TurnL = -22; if (way == 2) { d.HipR = 6; d.ChestR = -9; }
                s.Hip = P(0, -.07f * buckle * (1 - lie01), -.04f * buckle); s.ChestP = -20 * buckle; s.HeadP = -26 * buckle; s.R = V3.Mix(s.R, P(.3f, .72f, .1f), buckle); s.RD = Stance.Slerp(s.RD, P(.4f, .8f, .4f), buckle); s.L = V3.Mix(s.L, P(-.29f, .74f, .1f), buckle);
            }
            if (st == Style.Bow) d.LD = P(-.5f, .86f, 0); s = Stance.Mix(s, d, lie01); float g = go; go = 0; Man(r, o, root * fall, s, e, 0, 1); go = g; int x = o + Bones.Extra; var h = Skin[o + (st == Style.Bow ? Bones.HandL : Bones.HandR)]; if (st == Style.Bow || st == Style.Cross) Skin[x] = h * Xf.Id.Scaled(.001f).Around(r.Joint[x]); else if (st == Style.Flail) { var m = h; m.O = h.At(Bones.Grip + P(0, 0, .5f)); Skin[x] = m * Xf.Rot(0, 34 * lie01, 0) * Xf.Move(r.Joint[x] * -1); } else if (st == Style.Harpoon || st == Style.Throw || st == Style.Gun) { var m = h; m.O = h.At(Bones.Grip); Skin[x] = m * Xf.Move(r.Joint[x] * -1); if (st == Style.Gun) Rod(o, m, 0); }
        }
    }
}
