using System;
using Grenzmark.Sim;

namespace Grenzmark.Art
{
    /// <summary>Vierbeiner, Reiter und Belagerungsgeräte mit Mannschaft.</summary>
    public sealed partial class Act
    {
        // ------------------------------------------------------------ Vierbeiner
        /// <summary>Nachschwingendes Haar: je Glied Winkel und Geschwindigkeit (Schweif hoch und seitlich, zweimal; Mähne).</summary>
        readonly float[] sway = new float[12]; bool swung; float lastY;
        float Swing(int i, float to, float stiff, float damp, bool fresh) { if (fresh) { sway[i] = to; sway[i + 1] = 0; } float h = MathF.Min(Dt, .05f) / 3; for (int k = 0; k < 3; k++) { sway[i + 1] += (stiff * (to - sway[i]) - damp * sway[i + 1]) * h; sway[i] += sway[i + 1] * h; } return sway[i]; }
        /// <summary>Stellt einen Vierbeiner: Rumpf, Hals und Schweif nach q, die Hufe an ihre Orte, die Beine dazwischen nach der Anatomie.</summary>
        void Limbs(Rig r, int o, in Xf root, in Quad q)
        {
            var J = r.Joint; var body = Xf.Move(q.Body) * Xf.Rot(q.Pitch, q.Yaw, q.Roll).Around(J[o]); var rump = body * Xf.Rot(q.Flex).Around((J[o] + J[o + 1]) * .5f); var bow = Xf.Rot(q.NeckP * .5f, q.NeckY * .5f); var neck = body * bow.Around(J[o + Bones.Neck]); var neck2 = neck * bow.Around(J[o + Bones.Neck2]); var skull = neck2 * Xf.Rot(q.HeadP, q.HeadY, q.HeadR).Around(J[o + Bones.Skull]);
            Skin[o] = body; Skin[o + 1] = rump; Skin[o + Bones.Neck] = neck; Skin[o + Bones.Neck2] = neck2; Skin[o + Bones.Skull] = skull; foreach (int e in stackalloc[] { 0, 1 }) { float s = e == 0 ? -1 : 1, twitch = 22 * MathF.Pow(MathF.Max(0, Sin(Time * (.41f + .07f * e) + Rnd(43 + e))), 14) * Sin(Time * 5); Skin[o + Bones.EarL + e] = skull * Xf.Rot(q.EarP, s * q.EarY + twitch).Around(J[o + Bones.EarL + e]); }
            // Schweif: jedes Glied folgt dem vorigen verzögert und hängt schwer nach unten; fällt der Rumpf, fliegt das Haar auf
            bool fresh = !swung; swung = true; float kick = fresh || Dt <= 0 ? 0 : Math.Clamp((lastY - q.Body.Y) / Dt * 34, -16, 26), level = q.Pitch + q.Flex; lastY = q.Body.Y; float p1 = q.TailP, p2 = Swing(0, .60f * p1 - .5f * level + kick, 85, 7.5f, fresh), p3 = Swing(2, .55f * p2 - .3f * level + .6f * kick, 60, 6, fresh), y2 = Swing(4, q.TailY * .8f, 70, 6.5f, fresh), y3 = Swing(6, y2 * .9f, 50, 5, fresh);
            var tail = rump * Xf.Rot(p1, 0, q.TailY).Around(J[o + Bones.Tail]); var tail2 = tail * Xf.Rot(p2 - p1, 0, y2 - q.TailY + 2 * Sin(Time * .8f + Rnd(20))).Around(J[o + Bones.Tail2]); Skin[o + Bones.Tail] = tail; Skin[o + Bones.Tail2] = tail2; Skin[o + Bones.Tail3] = tail2 * Xf.Rot(p3 - p2, 0, y3 - y2 + 3 * Sin(Time * .8f + Rnd(20) - .12f)).Around(J[o + Bones.Tail3]);
            float lift = r.ManeSide * Swing(8, MathF.Max(0, kick) * 1.3f + 5 * go * MathF.Min(1, Speed), 110, 8, fresh), back = Swing(10, -.35f * kick, 90, 8, fresh); Skin[o + Bones.Mane] = neck * Xf.Rot(back, 0, lift).Around(J[o + Bones.Mane]); Skin[o + Bones.Mane2] = neck2 * Xf.Rot(back, 0, lift * 1.1f).Around(J[o + Bones.Mane2]);
            V3 X = P(1, 0, 0); for (int i = 0; i < 4; i++)
            {
                int l = o + Bones.Legs + i * Bones.Leg; V3 U = J[l], E = J[l + 1], K = J[l + 2], F = J[l + 3], off = i == 0 ? q.A : i == 1 ? q.B : i == 2 ? q.C : q.D; float toe = i == 0 ? q.Ta : i == 1 ? q.Tb : i == 2 ? q.Tc : q.Td, air = i == 0 ? q.Fa : i == 1 ? q.Fb : i == 2 ? q.Fc : q.Fd; bool front = i < 2; float side = i % 2 == 0 ? -1 : 1, fold = front ? q.FoldF : q.FoldH; var trunk = front ? body : rump; V3 a = trunk.At(U), f;
                V3 to = F + off; float l2 = (K - E).Length(); if (toe != 0) { var arm = F - r.Tread[i * 2 + (toe > 0 ? 0 : 1)]; to += Xf.Rot(toe).Dir(arm) - arm; } if (fold > 0) toe = Lerp(toe, front ? 108 : -62, fold);
                if (front)
                {
                    // Die Schulter schwingt mit, das Schulterblatt gleitet am Rumpf; unter Last steht das Bein gestreckt
                    float l3 = (F - K).Length(), full = (l2 + l3) * .9985f; V3 e = trunk.At(E), d = to - e, rest = F - E; float reach = (MathF.Atan2(d.Z, -d.Y) - MathF.Atan2(rest.Z, -rest.Y)) * 57.3f, bent = 1 - Math.Clamp(d.Length() / full, .5f, 1); e = a + trunk.Dir(Xf.Rot(-Math.Clamp(reach * .42f, -15, 20) - 34 * bent * (1 - fold)).Dir(E - U));
                    d = e - to; float len = d.Length(), slip = Math.Clamp(full - len, -.035f, .022f * (1 - air) * (1 - fold)); if (len > 1e-4f) { d *= slip / len; e += d; a += d * .55f; } Bend(e, to, l2, l3, trunk.Dir(P(side * .12f, 0, 1)), out var k, out f, out var ax); if (V3.Dot(ax, X) < 0) ax *= -1;
                    if (fold > 0)
                    {
                        // Untergeschlagen: der Unterarm liegt am Boden nach vorn, die Röhre darunter zurück
                        V3 e1 = trunk.At(E), k1 = Lay(e1, .5f * F.Y, l2, side * .14f, 1), f1 = Lay(k1, .3f * F.Y, l3, -side * .16f, -1); Tuck(a, (E - U).Length(), l2, l3, e1, k1, f1, fold, ref e, ref k, ref f); ax = V3.Mix(ax, X, fold);
                    }
                    Skin[l] = Bone(a, e, ax, U, E, X); Skin[l + 1] = Bone(e, k, ax, E, K, X); Skin[l + 2] = Bone(k, f, ax, K, F, X);
                }
                else
                {
                    // Knie und Sprunggelenk beugen sich gemeinsam: Oberschenkel und Röhre bleiben zueinander, wie sie sind
                    V3 v1 = E - U, w = v1 + (F - K), d = to - a; float l1 = w.Length(), miss = d.Length() - (l1 + l2) * .998f; if (miss > 0) { a += d.Normalized() * MathF.Min(miss, .055f); d = to - a; } float len = Math.Clamp(d.Length(), MathF.Abs(l1 - l2) + .01f, (l1 + l2) * .9985f); var dir = d.Normalized(); var pole = trunk.Dir(P(side * .22f, 0, 1)); pole = (pole - dir * V3.Dot(pole, dir)).Normalized(); float c = Math.Clamp((l1 * l1 + len * len - l2 * l2) / (2 * l1 * len), -1, 1), s = MathF.Sqrt(1 - c * c); var ax = V3.Cross(dir, pole); if (V3.Dot(ax, X) < 0) ax *= -1; var up = dir * c + pole * s;
                    var turn = Frame(default, up, ax) * Frame(default, w, X).Inv(); V3 e = a + turn.Dir(v1), k = e + (dir * len - up * l1); f = k + turn.Dir(F - K);
                    if (fold > 0)
                    {
                        // Das Knie liegt vorn an der Flanke, das Sprunggelenk hinten am Boden, der Lauf zeigt nach vorn; das Tier ruht auf einer Keule, das obere Bein liegt weiter außen
                        bool over = side > 0 == (Seed % 2 == 0); float l0 = v1.Length(), l3 = (F - K).Length(); V3 e1 = a + P(side * (over ? .55f : .34f), -.36f, .8f).Normalized() * l0, k1 = Lay(e1, .5f * F.Y, l2, side * (over ? .1f : -.1f), -1), f1 = Lay(k1, .3f * F.Y, l3, side * (over ? .24f : -.05f), 1); Tuck(a, l0, l2, l3, e1, k1, f1, fold, ref e, ref k, ref f); ax = V3.Mix(ax, X, fold);
                        Skin[l] = Bone(a, e, ax, U, E, X); Skin[l + 1] = Bone(e, k, ax, E, K, X); Skin[l + 2] = Bone(k, f, ax, K, F, X);
                    }
                    else { Skin[l] = Xf.Move(a) * turn * Xf.Move(U * -1); Skin[l + 1] = Bone(e, k, ax, E, K, X); Skin[l + 2] = Xf.Move(k) * turn * Xf.Move(K * -1); }
                }
                var h = Xf.Rot(toe); h.O = f; Skin[l + 3] = h * Xf.Move(F * -1);
            }
            if (r.Dress >= 0 && o == r.Horse) Billow(r, o, root);
            for (int i = o; i < o + Bones.Quad; i++) Skin[i] = root * Skin[i];
        }
        /// <summary>Endpunkt eines Knochens der Länge l, der von a aus auf der Höhe y zu liegen kommt und nach vorn (to = 1) oder zurück (−1) zeigt; aside: seitliche Abweichung.</summary>
        static V3 Lay(V3 a, float y, float l, float aside, float to) { float v = Math.Clamp((y - a.Y) / l, -.97f, .5f), h = MathF.Sqrt(1 - v * v); var d = P(aside, 0, to).Normalized(); return a + P(d.X * h, v, d.Z * h) * l; }
        /// <summary>Führt ein Bein in die liegende Haltung über, ohne dass sich Knochen strecken.</summary>
        static void Tuck(V3 a, float l1, float l2, float l3, V3 e1, V3 k1, V3 f1, float w, ref V3 e, ref V3 k, ref V3 f) { e = a + (V3.Mix(e, e1, w) - a).Normalized() * l1; k = e + (V3.Mix(k, k1, w) - e).Normalized() * l2; f = k + (V3.Mix(f, f1, w) - k).Normalized() * l3; }
        /// <summary>Rosskleid: Jede Bahn hängt an Brust oder Flanke lotrecht herab, wird vom ausgreifenden Bein mitgenommen und schwingt träge nach. Ein Harnisch aus Lamellen gibt weniger nach.</summary>
        void Billow(Rig r, int o, in Xf root)
        {
            bool fresh = (draped & 4) == 0; draped |= 4; var J = r.Joint; float h = MathF.Min(Dt, .05f) / 3, give = 1 - .55f * r.DressStiff, wind = go * MathF.Min(1.5f, Speed) * give, up = S01(.35f, .85f, root.Y.Y); var down0 = root.Inv().Dir(P(0, -1, 0));
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2; float side = i % 2 == 0 ? -1 : 1; int l = o + Bones.Legs + i * Bones.Leg; var trunk = Skin[front ? o : o + 1]; var inv = trunk.Inv(); V3 at = Rig.Drop[i], down = inv.Dir(down0).Normalized();
                float Fore(V3 p) => MathF.Atan2(p.Z - at.Z, at.Y - p.Y) * 57.3f; V3 k = inv.At(Skin[l + 2].At(J[l + 2])), f = inv.At(Skin[l + 3].At(J[l + 3])); float knee = Fore(k) - Fore(J[l + 2]), foot = Fore(f) - Fore(J[l + 3]), lead = Math.Clamp(.6f * knee + .4f * foot, -40, 40), wide = MathF.Max(0, side * (k.X - J[l + 2].X)) * 57.3f / .22f;
                // Lot, Fahrtwind und das Bein: nach vorn stößt es die geschlossene Brust, nach hinten den Behang der Kruppe
                float pitch = up * Math.Clamp(MathF.Atan2(-down.Z, -down.Y) * 57.3f, -35, 35) + 6 * wind + 2.6f * wind * Sin(Time * 1.3f + Rnd(46) + 1.7f * i) - .34f * give * lead, roll = up * Math.Clamp(MathF.Atan2(down.X, -down.Y) * 57.3f, -30, 30) + side * (1.5f + 4.5f * wind + 2.2f * wind * Sin(Time * 1.9f + Rnd(47) + 2.1f * i)); float hold = Lerp(58, 120, r.DressStiff), damp = Lerp(5.4f, 13, r.DressStiff); int s = 16 + i * 4;
                if (fresh) { hang[s] = pitch; hang[s + 2] = roll; hang[s + 1] = hang[s + 3] = 0; } for (int n = 0; n < 3; n++) { hang[s + 1] += (hold * (pitch - hang[s]) - damp * hang[s + 1]) * h; hang[s] += hang[s + 1] * h; hang[s + 3] += (hold * (roll - hang[s + 2]) - damp * hang[s + 3]) * h; hang[s + 2] += hang[s + 3] * h; }
                float push = -.66f * lead; if (front ? lead > 0 && hang[s] > push : lead < 0 && hang[s] < push) { float old = hang[s]; hang[s] = Lerp(old, push, fresh ? 1 : 1 - MathF.Exp(-45 * Dt)); if (Dt > 0) hang[s + 1] = Lerp(hang[s + 1], (hang[s] - old) / Dt, .35f); }
                if (wide > 0 && side * hang[s + 2] < wide) { hang[s + 2] = Lerp(hang[s + 2], side * MathF.Min(wide, 34), fresh ? 1 : 1 - MathF.Exp(-45 * Dt)); hang[s + 3] *= .6f; }
                Skin[r.Dress + i] = root * trunk * Xf.Rot(hang[s], 0, hang[s + 2]).Around(at);
            }
        }
        static void Hoof(float p, float duty, float a, float lift, out V3 off, out float toe, out float air)
        {
            float heel = MathF.Min(10, lift * 170); p = Frac(p); if (p < duty) { float t = p / duty, u = Ramp(.72f, 1, t); off = P(0, 0, a * (1 - 2 * t)); toe = 30 * u * u - heel * (1 - Ramp(0, .15f, t)); air = 0; }
            else { float t = (p - duty) / (1 - duty), q = t * t * (3 - 2 * t), back = (1 - t) * (1 - t), keep = MathF.Min(.85f, 2 * (1 - duty) / (MathF.PI * duty)); off = P(0, lift * MathF.Sin(MathF.PI * MathF.Pow(t, 1.05f)), -a + 2 * a * q + a * keep * MathF.Sin(MathF.PI * t) * (t * t - back)); toe = 30 * back + 55 * MathF.Sin(MathF.PI * MathF.Min(1, t * 1.35f)) * (1 - t) - heel * t * t; air = MathF.Min(1, MathF.Sin(MathF.PI * t) * 2.5f); }
        }
        static readonly float[] WalkAt = { .25f, .75f, 0, .5f }, TrotAt = { 0, .5f, .5f, 0 }, GallopAt = { .52f, .36f, .1f, 0 }, BoundAt = { .5f, .44f, .04f, 0 };
        /// <summary>Beinfolge aus Schritt (g = 0), Trab (1) und Galopp (2).</summary>
        static void Hooves(ref Quad q, float ph, float g, float w, float stride, float lift, bool bound)
        {
            float duty = g < 1 ? Lerp(.64f, .46f, g) : Lerp(.46f, .30f, g - 1), a = stride * duty / 2; for (int i = 0; i < 4; i++)
            {
                float fast = bound ? BoundAt[i] : GallopAt[i], at = g < 1 ? Lerp(WalkAt[i], TrotAt[i] + (i == 1 && g > .5f ? 0 : 0), g) : Lerp(TrotAt[i] + (i == 0 && !bound ? .5f : 0) * 0, fast, g - 1); Hoof(ph - at, duty, a, lift * (g < 1 ? Lerp(.45f, .75f, g) : Lerp(.75f, i < 2 ? 1.15f : .9f, g - 1)), out var off, out float toe, out float air); off *= w; toe *= w; air *= w;
                if (i == 0) { q.A += off; q.Ta += toe; q.Fa = air; } else if (i == 1) { q.B += off; q.Tb += toe; q.Fb = air; } else if (i == 2) { q.C += off; q.Tc += toe; q.Fc = air; } else { q.D += off; q.Td += toe; q.Fd = air; }
            }
        }

        // ------------------------------------------------------------ Reiterei
        /// <summary>So hoch liegen die Hüftgelenke eines Menschen in Ruhelage über dem Sattel.</summary>
        const float Saddle = .318f;
        void Mounted(Rig r)
        {
            int h = r.Horse, o = r.Man;
            if (Dead >= 0)
            {
                Limbs(r, h, Topple(Dead, .19f, out var d, r, h), d); float u = S01(.08f, .55f, Dead); var off = Xf.Move(P(.72f * u, Lerp(r.Seat.Y - Saddle, 0, u) + .14f * MathF.Sin(MathF.PI * u), .18f * u)) * Xf.Rot(0, 70 * u + 20 * (Seed % 3)); FallOver(r, o, off, MathF.Max(0, Dead - .06f), (Seed & 1) * 3, StyleOf(Kind), .3f); return;
            }
            var q = Paces(r, 2, out float gal, out float trot, out float idle); Limbs(r, h, Xf.Id, q);
            // Reiter: sitzt im Sattel, geht federnd mit
            var e = new Extra(); Breathe(ref e, idle); e.HipR = 0; e.Hip = P(0, .008f * trot * Cos(phase * 2 - .1f) + .012f * gal * (1 + Cos(phase - .8f)), 0); var s = Armed(r, true, ref e, out float two, out _); s.Hip = P(0, 0, 0); s.HipP = 7 * gal; s.HipY = s.HipR = 0; s.ChestP += 9 * gal + 3 * trot + 4 * gal * Cos(phase - .9f) - q.Pitch * .5f; s.HeadP -= 5 * gal;
            if (V3.Dot(s.LU, s.LU) < .01f && ready < .4f) { s.L = P(-.045f, .54f, .24f); s.LD = P(.2f, .9f, .3f); }
            s.FootR = P(r.FootX, .095f, .1f); s.FootL = P(-r.FootX, .095f, .1f); s.ToeR = s.ToeL = -8 + 6 * gal * Cos(phase); s.TurnR = 9; s.TurnL = -9; var seat = Skin[h] * Xf.Move(0, r.Seat.Y - Saddle, r.Seat.Z); var arm = StyleOf(Kind); flag = arm == Style.Lance || arm == Style.Banner ? P(0, -.5f, -1) : default; Man(r, o, seat, s, e, two, 24, 1); Finish(r, seat);
        }
        /// <summary>Zügel, Leinen und Bügel gehen mit Hand und Fuß; ohne Reiter liegen sie auf dem Widerrist und hängen am Sattel, die Leinen auf dem Fußbrett.</summary>
        void Knot(Rig r)
        {
            int o = r.Man, h = r.Horse, k = r.Tie; bool cart = r.Cart >= 0; if (Dead < 0) { if (cart) { Skin[k] = Skin[o + Bones.HandR]; Skin[k + 1] = Skin[o + Bones.HandL]; } else { Skin[k] = Skin[o + Bones.HandL]; Skin[k + 1] = Skin[o + Bones.FootR]; Skin[k + 2] = Skin[o + Bones.FootL]; } return; }
            if (cart) { for (int i = 0; i < 2; i++) { float s = i == 0 ? 1 : -1; Skin[k + i] = Skin[r.Cart] * Xf.Move(P(s * .09f, .45f, Models.CartBench + .24f) - P(s * Bones.Grip.X, Bones.Grip.Y, Bones.Grip.Z)); } return; }
            Skin[k] = Skin[h + Bones.Neck] * Xf.Move(P(0, .806f, .25f) - LeftGrip); for (int i = 1; i < 3; i++) { float s = i == 1 ? 1 : -1; Skin[k + i] = Skin[h] * Xf.Move(P(s * .172f, .30f, r.Seat.Z + .04f) - P(s * .056f, -.002f, .036f)); }
        }
        /// <summary>Gangart eines Pferdes vom Schritt bis zum Galopp, dazu Kopf, Schweif und Ruhe; top 0 = nur Schritt, 1 = bis Trab, 2 = bis Galopp.</summary>
        Quad Paces(Rig r, float top, out float gal, out float trot, out float idle)
        {
            float g = MathF.Min(top, Lerp(S01(.35f, .9f, Speed), 2, S01(1.0f, 1.45f, Speed))), stride = g > 1 ? Lerp(.85f, r.Stride, g - 1) : Lerp(.62f, .85f, g); phase += Moved / stride; gal = MathF.Max(0, g - 1) * go; trot = (g < 1 ? g : 2 - g) * go; idle = 1 - go; var q = new Quad(); Hooves(ref q, phase, g, go, stride, .15f, false);
            q.Body = P(0, -.012f * go - .028f * gal + .034f * gal * Cos(phase - .87f) + .016f * trot * Cos(phase * 2 - .25f), 0); q.Pitch = -5.5f * gal * Cos(phase - .2f); q.Flex = -8 * gal * Cos(phase - .87f); q.Roll = 1.6f * (go - gal) * Sin(phase); q.NeckP = 10 * gal + 7 * gal * Cos(phase - .62f) + 3.5f * (go - gal) * Cos(phase * 2) - 2 * idle; q.HeadP = -5 * gal - 5 * gal * Cos(phase - .7f) - 2 * (go - gal) * Cos(phase * 2);
            q.TailP = 6 + 34 * gal + 12 * trot + 6 * gal * Cos(phase); q.TailY = (3 + 9 * idle) * Sin(Time * .37f + Rnd(21)) + 22 * idle * MathF.Pow(MathF.Max(0, Sin(Time * .13f + Rnd(22))), 6) * Sin(Time * 1.6f);
            // Ruhe: schnauben, nicken, umsehen, ein Hinterbein entlasten, scharren
            float calm = idle * (1 - ready), nod = MathF.Pow(MathF.Max(0, Sin(Time * .071f + Rnd(23))), 10); q.Body.Y += .003f * Sin(Time * .3f + Rnd(24)) * idle; q.NeckP += idle * (4 * Sin(Time * .083f + Rnd(25)) + 9 * nod * Sin(Time * 1.4f)) + calm * 34 * S01(.55f, .95f, Sin(Time * .031f + Rnd(26))); q.NeckY += idle * 13 * MathF.Tanh(2 * Sin(Time * .047f + Rnd(27))); q.HeadY += idle * 8 * Sin(Time * .047f + Rnd(27)); q.HeadR = 6 * nod * Sin(Time * 1.4f) * idle;
            float rest = idle * S01(.1f, .5f, Sin(Time * .037f + Rnd(28))); if (Seed % 2 == 0) { q.C += P(0, .018f, .035f) * rest; q.Tc += 34 * rest; } else { q.D += P(0, .018f, .035f) * rest; q.Td += 34 * rest; }
            if (ready > .1f) { float paw = MathF.Max(0, Sin(Time * .9f + Rnd(29))) * S01(.3f, .7f, Sin(Time * .11f + Rnd(30))) * ready * idle; q.A += P(0, .07f * paw, .06f * paw * Cos(Time * .9f + Rnd(29))); q.Ta += 40 * paw; }
            // Im Nahkampf wirft sich das Pferd in den Stoß
            if (Kind != Kind.HorseArcher && Since < .7f) { float k = MathF.Sin(MathF.PI * MathF.Sqrt(Ramp(0, .7f, Since))) * idle; q.Pitch -= 9 * k; q.Body += P(0, .03f * k, .05f * k); q.A += P(0, .1f * k, .06f * k); q.B += P(0, .06f * k, .05f * k); q.Ta += 40 * k; q.Tb += 30 * k; q.NeckP -= 8 * k; } q.Pitch -= 5 * Hurt * Hurt * idle; q.NeckP -= 16 * Hurt * Hurt;
            return q;
        }
        // ------------------------------------------------------------ Handelskarren
        /// <summary>Das Pferd zieht, der Wagen wiegt sich um die Deichsel, die Räder rollen, der Fuhrmann hält die Zügel.</summary>
        void Carter(Rig r)
        {
            int h = r.Horse, o = r.Man, c = r.Cart; var J = r.Joint; var ahead = Xf.Move(0, 0, Models.CartHorse);
            if (Dead >= 0)
            {
                // Pferd stürzt, der Karren kippt auf ein Rad, der Fuhrmann springt ab
                Limbs(r, h, ahead * Topple(Dead, .19f, out var d, r, h), d); float side = Seed % 2 == 0 ? 1 : -1, k = Ramp(.2f, .95f, Dead); k *= k; float hit = MathF.Max(0, Dead - .95f), jump = Dead > .95f ? MathF.Exp(-5 * hit) * MathF.Abs(MathF.Sin(hit * 13)) : 0; var tilt = Xf.Rot(6 * S01(0, .4f, Dead), 0, -side * (62 * k - 6 * jump)).Around(P(side * .38f, 0, Models.CartAxle)); Skin[c] = tilt; Skin[c + 1] = tilt * Xf.Rot(wheel + 200 * (1 - MathF.Exp(-1.2f * Dead))).Around(J[c + 1]);
                float u = S01(.05f, .5f, Dead); FallOver(r, o, Xf.Move(P(-side * .7f * u, Lerp(Models.CartSeat, 0, u) + .16f * MathF.Sin(MathF.PI * u), Models.CartBench + .1f * u)) * Xf.Rot(0, -side * 60 * u), MathF.Max(0, Dead - .08f), (Seed & 1) * 3, Style.Tool, .3f); return;
            }
            var q = Paces(r, 1, out _, out float trot, out float idle); q.HeadP += 3 * go; Limbs(r, h, ahead, q); wheel += Moved / r.WheelRadius * 57.3f; float bump = go * (.5f * Sin(phase * 2 + .4f) + .8f * Sin(Time * 1.9f + Rnd(70)) + .5f * Sin(Time * 3.1f + Rnd(71)));
            var body = Xf.Move(P(0, .004f * go * Sin(Time * 2.7f), 0)) * Xf.Rot(.5f * bump, 0, .9f * go * Sin(Time * 1.3f + Rnd(72))).Around(P(0, .31f, Models.CartAxle)); Skin[c] = body; Skin[c + 1] = Xf.Rot(wheel).Around(J[c + 1]);
            // Fuhrmann: sitzt, federt nach, treibt an; im Stand legt er die Hände in den Schoß und blickt sich um
            var e = new Extra(); Breathe(ref e, idle); e.HipR = 0; e.Hip = P(0, 0, 0); var s = Stand(); s.Fix = 0; float lash = go * MathF.Pow(MathF.Max(0, Sin(Time * .21f + Rnd(73))), 12), look = MathF.Tanh(2.4f * Sin(Time * .07f + Rnd(74)));
            s.R = P(.12f, .45f + .1f * lash + .012f * trot * Sin(phase * 2), .2f + .03f * lash); s.RD = P(-.25f, .75f - 1.1f * lash, .7f); s.L = P(-.1f, .44f + .012f * trot * Sin(phase * 2 + .5f), .21f); s.LD = P(0, .1f, 1); s.FootR = P(.085f, .105f, .235f); s.FootL = P(-.085f, .105f, .235f); s.ToeR = s.ToeL = -12; s.TurnR = 8; s.TurnL = -8; s.ChestP = 9 + 2 * bump - 5 * lash; s.HeadP = -4; s.HeadY = 24 * look * idle; e.ChestR += 1.2f * bump;
            var seat = body * Xf.Move(P(0, Models.CartSeat, Models.CartBench)); Man(r, o, seat, s, e, 0, 24, 1); Finish(r, seat);
        }
        /// <summary>Tier bricht vorn ein und rollt auf die Seite; thick = halbe Körperbreite.</summary>
        static Xf Topple(float t, float thick, out Quad q, Rig r, int o)
        {
            float knees = S01(0, .28f, t) * (1 - S01(.35f, .8f, t)), roll = Ramp(.18f, .85f, t); roll *= roll; float wob = t > .85f ? MathF.Exp(-(t - .85f) * 6) * MathF.Sin((t - .85f) * 17) : 0, leg = r.Joint[o + Bones.Legs + 1].Y, lie = S01(.4f, 1, t); q = new Quad { Pitch = 15 * knees, Body = P(0, -.24f * leg * knees, 0), NeckP = 24 * knees + 30 * lie, NeckY = -9 * lie, HeadP = -14 * lie, TailP = 6, TailY = -14 * lie };
            q.A = P(-.05f, .10f * leg, .20f * leg) * lie; q.B = P(-.09f, .02f * leg, .38f * leg) * lie; q.C = P(-.04f, .06f * leg, -.16f * leg) * lie; q.D = P(-.09f, .12f * leg, .02f) * lie; q.Ta = 34 * lie; q.Tb = 20 * lie; q.Tc = 40 * lie; q.Td = 28 * lie; return Xf.Move(P(0, thick * roll, 0)) * Xf.Rot(0, 0, 87 * roll - 4 * wob);
        }

        // ------------------------------------------------------------ Wild und Vieh
        void Beast(Rig r)
        {
            int o = r.Beast; bool deer = Kind == Kind.Deer, boar = Kind == Kind.Boar; float leg = r.Joint[o + Bones.Legs + 1].Y; if (Dead >= 0) { Limbs(r, o, Topple(Dead, deer ? .1f : boar ? .095f : .115f, out var d, r, o), d); return; }
            Ease(ref pull, Fleeing || boar && Combat ? go : 0, 6); 
            // Ab welchem Tempo ein Tier trabt, hängt an der Länge seiner Beine
            float quick = 1.55f * MathF.Sqrt(r.Joint[o + Bones.Legs].Y), g = MathF.Max(2 * pull, S01(.85f * quick, 1.3f * quick, Speed)), gal = MathF.Max(0, g - 1), trot = g < 1 ? g : 2 - g, stride = r.Stride * (g < 1 ? Lerp(deer ? .55f : .52f, .78f, g) : Lerp(.78f, 1, gal)); phase += Moved / stride; float idle = 1 - go; var q = new Quad(); Hooves(ref q, phase, g, go, stride, leg * Lerp(.27f, .36f, gal), deer);
            float hop = deer ? .12f : boar ? .03f : .035f, tilt = deer ? 10 : 6; q.Body = P(0, -.03f * leg * go - .07f * leg * gal + (hop * MathF.Max(-.25f, Cos(phase - .87f))) * gal * go + .006f * (1 - trot - gal) * go * Cos(phase * 2) + .05f * leg * trot * go * Cos(phase * 2 - .25f), 0); q.Pitch = -tilt * gal * go * Cos(phase - .2f); q.Flex = -9 * gal * go * Cos(phase - .87f); q.Roll = 2.2f * go * (1 - trot - gal) * Sin(phase); q.NeckP = go * (4 * Cos(phase * 2) * (1 - gal - .6f * trot) + gal * (deer ? 16 + 9 * Cos(phase - .6f) : 6 * Cos(phase - .6f))); q.HeadP = -.7f * q.NeckP;
            if (deer && gal > .1f) { float air = MathF.Max(0, Cos(phase - .87f)) * gal * go; q.A += P(0, .1f, .02f) * air; q.B += P(0, .1f, .0f) * air; q.C += P(0, .06f, -.09f) * air; q.D += P(0, .06f, -.11f) * air; q.Ta += 40 * air; q.Tb += 45 * air; }
            // Ruhe: äsen, sichern, sich hinlegen
            float look = Sin(Time * .059f + Rnd(31)), nap = Sin(Time * .0131f + Rnd(32)); bool calm = !Moving && !Combat && Hurt <= 0; Ease(ref lie, calm && !boar && nap > .62f ? 1 : 0, 1.6f); Ease(ref graze, calm && lie < .3f && (look > -.3f || Grazing) ? 1 : 0, 2.6f); float n = graze * (1 - go), nib = n * (1.6f * Sin(Time * 1.1f + Rnd(33)) + MathF.Max(0, Sin(Time * .23f + Rnd(34))) * 2.2f * Sin(Time * 2.3f));
            if (deer) { bool doe = r.Joint[o + Bones.Skull].Z - r.Joint[o + Bones.Neck].Z > .11f; q.NeckP += (doe ? 112 : 126) * n + nib * 1.4f; q.HeadP += (doe ? -84 : -62) * n + nib * 2; q.Pitch += 8 * n; q.Body.Y -= .06f * n; q.A.Z += .06f * n; q.B.Z -= .035f * n; } else if (boar) { q.NeckP += 26 * n + nib; q.HeadP += 13 * n + nib * 2.4f; q.HeadY += 7 * n * Sin(Time * .5f + Rnd(35)); q.Pitch += 5 * n; } else { q.NeckP += 108 * n + nib * 1.4f; q.HeadP += -90 * n + nib * 2; q.Pitch += 7 * n; q.Body.Y -= .026f * n; q.A.Z += .025f * n; }
            float alert = (1 - n) * idle; q.NeckY += alert * 30 * MathF.Tanh(2.2f * Sin(Time * .09f + Rnd(36))); q.HeadY += alert * 22 * MathF.Tanh(3 * Sin(Time * .09f + Rnd(36) + .04f)); q.HeadR += alert * 5 * Sin(Time * .07f + Rnd(37)); q.HeadP += (idle * (1 - n)) * 2.5f * Sin(Time * .9f) * S01(.2f, .6f, Sin(Time * .05f + Rnd(38))); q.Body.Y += idle * .0025f * Sin(Time * .35f + Rnd(39));
            q.TailY = 10 * Sin(Time * (.6f + go) + Rnd(40)) + 26 * MathF.Pow(MathF.Max(0, Sin(Time * .17f + Rnd(41))), 5) * Sin(Time * 3.4f); q.TailP = deer ? Lerp(2, 120, pull) : boar ? 10 + 60 * pull : 4 + 14 * pull;
            if (lie > .01f) { float w = S01(0, 1, lie), drop = r.Belly + .004f; float front = S01(0, .6f, lie), hind = S01(.35f, 1, lie); q.Body.Y -= drop * (front + hind) / 2; q.Pitch += 13 * (front - hind); q.FoldF = front; q.FoldH = hind; q.Roll += (Seed % 2 == 0 ? 5 : -5) * w; q.NeckP += 8 * w; q.HeadP += 3 * w * Sin(Time * .6f + Rnd(42)); }
            if (Since < .5f && boar) { float k = MathF.Sin(MathF.PI * MathF.Sqrt(Ramp(0, .5f, Since))); q.Body += P(0, 0, .07f * k); q.NeckP += 22 * k - 58 * S01(.0f, .16f, Since) * (1 - S01(.2f, .5f, Since)); q.Pitch += 5 * k; } if (Hurt > 0) { q.Pitch -= 7 * Hurt * Hurt; q.NeckP -= 24 * Hurt * Hurt; q.Flex += 6 * Hurt; }
            Limbs(r, o, Xf.Id, q);
        }

        // ------------------------------------------------------------ Geräte
        /// <summary>Ein Mann der Bedienung geht zu seinem Platz und blickt dort in die Richtung yaw.</summary>
        Xf Post(int i, V3 to, float yaw, float speed = 1.25f)
        {
            var w = crew[i]; if (!w.Set) { w.Set = true; w.Pos = to; w.Yaw = yaw; w.Phase = Rnd(50 + i); } var d = to - w.Pos; float len = d.Length(), step = MathF.Min(len, speed * Dt); bool walk = len > .02f; if (walk) { w.Pos += d * (step / len); if (len > .12f) yaw = MathF.Atan2(d.X, d.Z) * 180 / MathF.PI; }
            float turn = yaw - w.Yaw; turn -= 360 * MathF.Round(turn / 360); w.Yaw += turn * (1 - MathF.Exp(-11 * Dt)); float moved = step; if (Moving) moved = MathF.Max(moved, Moved); w.Tread(moved, Dt); w.Go += ((walk && len > .03f || Moving ? 1 : 0) - w.Go) * (1 - MathF.Exp(-10 * Dt)); return Xf.Move(w.Pos) * Xf.Rot(0, w.Yaw);
        }
        /// <summary>Springt die Haltung, weil der Mann etwas Neues anpackt, gleitet er in einem Augenblick hinüber, statt zu zucken.</summary>
        void Settle(Walker w, ref Stance s, ref float two)
        {
            if (two != 0 && w.Fade > 0) s.L = s.R + s.RD.Normalized() * two; if (w.Held && ((s.R - w.Aim.R).Length() + (s.L - w.Aim.L).Length() > .1f || MathF.Abs(s.ChestP - w.Aim.ChestP) > 9)) { w.From = w.Shown; w.Fade = 1; if (two != 0) s.L = s.R + s.RD.Normalized() * two; }
            w.Aim = s; w.Held = true; if (w.Fade > 0) { w.Fade = MathF.Max(0, w.Fade - Dt / .24f); s = Stance.Mix(s, w.From, S01(0, 1, w.Fade)); if (w.Fade > 0) two = 0; } w.Shown = s;
        }
        void Crewman(Rig r, int i, in Xf at, Stance s, float two = 0)
        {
            var w = crew[i]; Settle(w, ref s, ref two); var e = new Extra(); float b = Sin(Time * .3f + Rnd(60 + i)); e.ChestP = 1.2f * b - 10 * Hurt * Hurt; e.HeadY = 14 * MathF.Tanh(2 * Sin(Time * .07f + Rnd(62 + i))) * (1 - w.Go); Gait(ref s, ref e, w.Phase, w.Go, 0, w.Speed, two != 0 ? .1f : .8f * w.Go); int o = i == 0 ? r.Man : r.Mate; float g = go; go = 0; Man(r, o, at, s, e, two); go = g;
        }
        /// <summary>Beide Hände an Punkten des Geräts.</summary>
        static Stance Reach(in Xf at, V3 r, V3 l, V3 axis, float lean, float down = 0) { var inv = at.Inv(); var s = Stand(); s.Fix = 1; s.R = inv.At(r); s.L = inv.At(l); s.RD = s.LD = inv.Dir(axis); s.ChestP = lean; s.HeadP = lean * .3f; s.Hip = P(0, -down, 0); s.FootL.Z += .07f; s.FootR.Z -= .07f; return s; }
        void Machine(Rig r)
        {
            var J = r.Joint; if (Dead >= 0) { Wreck(r); return; }
            wheel += (Back ? -Moved : Moved) / r.WheelRadius * 57.3f; float t = Since / Cool, roll = go * .5f; var frame = Xf.Move(P(0, .005f * go * Sin(Time * 2.1f), 0)) * Xf.Rot(roll * Sin(Time * 1.3f + Rnd(70)), 0, roll * 1.4f * Sin(Time * 1.7f + Rnd(71))); float turnBack = 0;
            if (Kind == Kind.Cannon) { float rec = Since < .07f ? Since / .07f : 1 - S01(.9f, 2.4f, Since); frame = Xf.Move(P(0, Since < .4f ? .025f * MathF.Sin(MathF.PI * Ramp(0, .4f, Since)) : 0, -.17f * rec)) * frame * Xf.Rot(Since < .5f ? -4 * MathF.Sin(MathF.PI * Ramp(0, .5f, Since)) : 0); turnBack = -.17f * rec / r.WheelRadius * 57.3f; }
            for (int i = 0; i < Gears.Count; i++) Skin[i] = frame; foreach (int a in new[] { Gears.AxleA, Gears.AxleB }) Skin[a] = frame * Xf.Rot(wheel + turnBack).Around(J[a]);
            switch (Kind) { case Kind.Catapult: Throw(r, frame, t); break; case Kind.BoltThrower: Loose(r, frame, t); break; case Kind.Cannon: Fire(r, frame, t); break; case Kind.SiegeTower: Roll(r, frame); break; default: Batter(r, frame); break; }
        }
        void Throw(Rig r, in Xf f, float t)
        {
            var J = r.Joint; bool fresh = Since < 20 && t < 1; float wound = fresh ? S01(.12f, .56f, t) : 1, arm = fresh ? Since < .1f ? 64 * Ramp(0, .1f, Since) * Ramp(0, .1f, Since) : Lerp(64 - 9 * MathF.Exp(-5 * (Since - .1f)) * MathF.Abs(MathF.Sin((Since - .1f) * 15)), 0, wound) : 0, crank = wound * 1500; var jolt = Since < .6f ? f * Xf.Rot(3.2f * MathF.Exp(-6 * Since) * MathF.Sin(Since * 24)).Around(P(0, 0, .42f)) : f; Skin[0] = jolt;
            Skin[Gears.Mover] = jolt * Xf.Rot(arm).Around(J[Gears.Mover]); Skin[Gears.Winch] = jolt * Xf.Rot(-crank).Around(J[Gears.Winch]); bool away = fresh && t < .6f, lifting = fresh && t >= .6f && t < .8f; if (Since < .085f) away = false;
            // Erster dreht die Winde, zweiter legt den Stein ein; auf dem Marsch schieben beide
            bool march = go > .3f; var pa = Post(0, march ? P(.2f, 0, -1.03f) : P(.58f, 0, -.64f), march ? 0 : -90); var pb = Post(1, march ? P(-.2f, 0, -1.03f) : t < .55f && fresh ? P(-.6f, 0, -.3f) : t < .85f && fresh ? P(-.36f, 0, -.93f) : P(-.62f, 0, -.45f), march ? 0 : t < .85f && fresh && t >= .55f ? 70 : 90);
            Stance a, b; if (march) { a = Push(pa, .2f); b = Push(pb, -.2f); } else
            {
                float w = -crank / 57.3f; V3 c = J[Gears.Winch] + P(.37f, 0, 0), h1 = c + P(0, .12f * MathF.Cos(w), .12f * MathF.Sin(w)), h2 = c - P(0, .12f * MathF.Cos(w), .12f * MathF.Sin(w)); a = Reach(pa, h1.Z < h2.Z ? h2 : h1, h1.Z < h2.Z ? h1 : h2, P(1, 0, 0), 24, .05f); if (!fresh || t > .6f) { a = Stand(); a.L = P(-.1f, .43f, .12f); a.R = P(.22f, .4f, .05f); if (Until < .3f && Combat) { a.R = P(.12f, .8f, .2f); a.ChestP = -5; } } if (Since < .5f) { a.ChestP = -8; a.HeadP = -16; }
                b = Stand(); if (lifting) { var inv = pb.Inv(); V3 cup = Skin[Gears.Mover].At(J[Gears.Shot]), st = V3.Mix(pb.At(P(0, .42f, .24f)), cup, S01(.68f, .79f, t)); b = Reach(pb, st + pb.Dir(P(.085f, -.02f, 0)), st + pb.Dir(P(-.085f, -.02f, 0)), P(0, 0, 1), 14 + 12 * S01(.68f, .79f, t), .03f); var sh = Xf.Move(st) * Xf.Rot(0, 40 * t); Skin[Gears.Shot] = sh * Xf.Move(J[Gears.Shot] * -1); } else if (Since < .6f) { b.HeadP = -18; b.R = P(.08f, .86f, .12f); b.RD = P(-1, .1f, 0); }
            }
            if (away) Skin[Gears.Shot] = jolt * Xf.Id.Scaled(.001f).Around(J[Gears.Shot]); else if (!lifting) Skin[Gears.Shot] = Skin[Gears.Mover]; Crewman(r, 0, pa, a); Crewman(r, 1, pb, b);
        }
        static Stance Push(in Xf at, float x) { var s = Reach(at, P(x + .13f, .5f, -.76f), P(x - .13f, .5f, -.76f), P(1, 0, 0), 27, .03f); s.HipP = 8; s.HeadP = -12; return s; }
        void Loose(Rig r, in Xf f, float t)
        {
            var J = r.Joint; bool fresh = Since < 20 && t < 1; float set = fresh ? Since < .06f ? 1 - Ramp(0, .06f, Since) : S01(.14f, .58f, t) : 1; float quiver = Since < .5f ? MathF.Exp(-9 * Since) * MathF.Sin(Since * 60) : 0; var top = f * Xf.Move(P(0, 0, -.05f * (Since < .4f ? MathF.Sin(MathF.PI * MathF.Sqrt(Ramp(0, .4f, Since))) : 0))) * Xf.Rot(1.5f * quiver).Around(J[Gears.Mover]); Skin[Gears.Mover] = top;
            Skin[Gears.Winch] = top * Xf.Rot(-set * 1100).Around(J[Gears.Winch]); float open = 21 * (1 - set) + 3 * quiver; Skin[Gears.BowR] = f * Xf.Rot(0, -open).Around(J[Gears.BowL]); Skin[Gears.BowL] = f * Xf.Rot(0, open).Around(J[Gears.BowR]); bool bolt = !fresh || t > .74f || Since < .03f; float ride = .27f * (1 - set); Skin[Gears.Shot] = top * Xf.Move(P(0, .012f * (1 - set), ride)) * Xf.Id.Scaled(bolt ? 1 : .001f).Around(J[Gears.Shot]);
            bool march = go > .3f; var pa = Post(0, march ? P(.24f, 0, -1.0f) : P(.44f, 0, -.47f), march ? 0 : -88); var pb = Post(1, march ? P(-.24f, 0, -1.0f) : P(-.42f, 0, -.22f), march ? 0 : 72); Stance a, b;
            if (march) { a = Reach(pa, P(.3f, .36f, -.66f), P(.17f, .33f, -.72f), P(1, 0, 0), 30, .05f); b = Reach(pb, P(-.17f, .33f, -.72f), P(-.3f, .36f, -.66f), P(1, 0, 0), 30, .05f); a.HeadP = b.HeadP = -14; }
            else
            {
                float w = -set * 1100 / 57.3f; V3 c = J[Gears.Winch] + P(.17f, 0, 0), k = P(0, .115f * MathF.Cos(w), .115f * MathF.Sin(w)), h1 = c + k, h2 = c - k; if (h1.Z < h2.Z) { var q = h1; h1 = h2; h2 = q; } bool winding = fresh && t < .62f && Since > .3f; a = Reach(pa, h1, h2, P(1, 0, 0), 13); if (!winding) { a = Stand(); a.L = P(-.2f, .42f, .1f); a.HeadY = 60; if (Until < .35f && Combat) { a.R = P(.1f, .56f, .27f); a.ChestP = 10; } }
                b = Stand(); b.HeadY = -50; if (fresh && t > .6f && t < .82f) { float g = S01(.64f, .74f, t) * (1 - S01(.76f, .82f, t)); var way = Reach(pb, P(-.02f, .72f, -.02f), P(-.03f, .72f, -.18f), P(0, 0, 1), 20); b = Stance.Mix(b, way, g); }
            }
            Crewman(r, 0, pa, a); Crewman(r, 1, pb, b);
        }
        void Fire(Rig r, in Xf f, float t)
        {
            var J = r.Joint; bool fresh = Since < 20 && t < 1, march = go > .3f; Skin[Gears.Mover] = f * Xf.Rot(Since < .5f ? -5 * MathF.Exp(-6 * Since) * MathF.Sin(Since * 20) : 0).Around(J[Gears.Mover]); Skin[Gears.Winch] = Xf.Id.Scaled(MathF.Max(.001f, 1 - go)).Around(J[Gears.Winch]);
            // Wischer: nach dem Schuss zur Mündung, auswischen und laden, zurück ans Rad
            bool swab = fresh && t > .12f && t < .74f; var pa = Post(0, march ? P(.24f, 0, -1.18f) : swab ? P(.17f, 0, 1.12f) : P(.62f, 0, -.32f), march ? 0 : swab ? 188 : 4, 1.5f); var pb = Post(1, march ? P(-.24f, 0, -1.18f) : P(-.42f, 0, -.42f), march ? 0 : 55); Stance a, b; float two = 0;
            if (march) { a = Reach(pa, P(.3f, .3f, -.86f), P(.14f, .3f, -.9f), P(1, 0, 0), 32, .06f); b = Reach(pb, P(-.14f, .3f, -.9f), P(-.3f, .3f, -.86f), P(1, 0, 0), 32, .06f); a.HeadP = b.HeadP = -14; a.R = P(.17f, .56f, .1f); a.RD = P(.06f, .62f, -.78f); b.R = P(.17f, .56f, .1f); b.RD = P(.06f, .62f, -.78f); }
            else
            {
                a = Stand(); a.R = P(.24f, .47f, .08f); a.RD = P(.02f, 1, .06f); bool there = swab && crew[0].Go < .35f && (crew[0].Pos - P(.17f, 0, 1.12f)).Length() < .06f;
                if (there) { float k = t < .44f ? .5f - .5f * Cos((t - .2f) * 9) : S01(.46f, .6f, t); var inv = pa.Inv(); V3 bore = f.At(P(0, .61f, .74f)), dir = f.Dir(P(0, -.139f, -1)).Normalized(); a.Fix = 1; a.R = inv.At(bore - dir * (.62f - .42f * k)); a.RD = inv.Dir(dir); two = .2f; a.ChestP = 10 + 16 * k; a.Hip = P(0, -.02f, .04f * k); a.HeadP = 8; }
                b = Stand(); b.R = P(.17f, .62f, .13f); b.RD = P(-.1f, .92f, .4f); b.L = P(-.18f, .4f, .06f); b.HeadY = -20; if (Combat && Until < .55f && Since > 1) { float k = S01(.5f, .1f, Until); var inv = pb.Inv(); V3 hole = inv.At(f.At(P(0, .61f, -.21f))); var low = b; low.R = P(.08f, .64f, .2f); low.RD = (hole - low.R).Normalized(); low.ChestP = 9; b = Stance.Mix(b, low, k); }
            }
            if (Since < .8f) { float k = S01(0, .06f, Since) * (1 - S01(.4f, .8f, Since)); foreach (int i in new[] { 0, 1 }) { ref var s = ref (i == 0 ? ref a : ref b); if (two != 0 && i == 0) continue; s.ChestP += 15 * k; s.Hip.Y -= .05f * k; s.L = V3.Mix(s.L, P(-.12f, .8f, .04f), k); s.LD = Stance.Slerp(s.LD, P(.5f, .5f, .5f), k); s.HeadR += 12 * k; s.HeadP += 14 * k; } }
            Crewman(r, 0, pa, a, two); Crewman(r, 1, pb, b); foreach (int o in new[] { r.Man, r.Mate }) Skin[o + Bones.Extra] = Skin[o + Bones.HandR];
        }
        void Batter(Rig r, in Xf f)
        {
            float z = Since < 2.6f ? .21f * MathF.Cos(Since * 4.6f) * MathF.Exp(-1.25f * Since) : 0; if (Combat && Until < .95f && Since > .3f) { float u = 1 - Until / .95f; z = Lerp(z, u < .72f ? -.36f * S01(0, .72f, u) : Lerp(-.36f, .21f, Ramp(.72f, 1, u) * Ramp(.72f, 1, u)), S01(0, .2f, u)); } z += .02f * go * Sin(Time * 1.1f); var log = f * Xf.Move(P(0, z * z * .5f, z)); Skin[Gears.Mover] = log;
            var pa = Post(0, P(.225f, 0, -.42f), 0); var pb = Post(1, P(-.225f, 0, .02f), 0); for (int i = 0; i < 2; i++) { var at = i == 0 ? pa : pb; float hz = i == 0 ? -.28f : .16f, x = i == 0 ? 1 : -1; Stance s; if (go > .3f) { s = Reach(at, P(x * .225f + .12f, .46f, hz - .04f), P(x * .225f - .1f, .47f, hz), P(1, 0, 0), 22, .04f); if (i == 0) s.R = P(.12f, .5f, .22f); else s.L = P(-.12f, .5f, .22f); s.HeadP = -8; } else { s = Reach(at, log.At(P(x * .18f + .05f, .47f, hz)), log.At(P(x * .18f - .05f, .47f, hz)), P(1, 0, 0), 12 + 40 * z, .03f); s.Hip = P(0, -.03f, z * .45f); } Crewman(r, i, at, s); }
        }
        /// <summary>Belagerungsturm: zwei Mann schieben. Die Brücke fällt mit eigener Wucht und zittert nach, hinauf geht sie gleichmäßig an der Winde.</summary>
        void Roll(Rig r, in Xf f)
        {
            var J = r.Joint; float k = Bridge * Bridge; if (Bridge < 1) landed = 99; else landed = landed > 90 ? 0 : landed + Dt; float jolt = landed < 1.2f ? MathF.Exp(-6 * landed) * MathF.Sin(landed * 34) : 0; var body = f * Xf.Rot(-.7f * jolt); for (int i = 0; i < Gears.Count; i++) if (i != Gears.AxleA && i != Gears.AxleB) Skin[i] = body;
            Skin[Gears.Mover] = body * Xf.Move(0, Rise / Models.Size(Kind) * k, 0) * Xf.Rot(98 * k - 5 * MathF.Abs(jolt)).Around(J[Gears.Mover]); Skin[Gears.Winch] = body * Xf.Rot(-900 * k).Around(J[Gears.Winch]);
            bool march = go > .3f; var pa = Post(0, march ? P(.18f, 0, -.8f) : P(.64f, 0, -.34f), march ? 0 : -24); var pb = Post(1, march ? P(-.18f, 0, -.8f) : P(-.2f, 0, -.84f), 0); Stance a, b; V3 bar = P(0, .54f, -.5f);
            if (march) { a = Reach(pa, bar + P(.31f, 0, 0), bar + P(.05f, 0, 0), P(1, 0, 0), 27, .03f); b = Reach(pb, bar - P(.05f, 0, 0), bar - P(.31f, 0, 0), P(1, 0, 0), 27, .03f); a.HipP = b.HipP = 8; a.HeadP = b.HeadP = -12; }
            else
            {
                // Einer blickt hinauf und weist ein, der andere hält den Turm an seinem Platz
                a = Stand(); a.HeadP = -20; a.L = P(-.19f, .37f, .06f); if (Bridge > .02f && Bridge < 1) { a.R = P(.16f, .86f, .16f); a.RD = P(-.2f, 1, .2f); a.ChestP = -7; } b = Reach(pb, bar + P(-.06f, 0, 0), bar + P(-.32f, 0, 0), P(1, 0, 0), 14, .02f); b.HeadP = -16;
            }
            Crewman(r, 0, pa, a); Crewman(r, 1, pb, b);
        }
        /// <summary>Ein Turm kippt auf die Seite, schlägt auf und bricht in sich zusammen.</summary>
        void Collapse(Rig r)
        {
            var J = r.Joint; float t = Dead, side = Seed % 2 == 0 ? 1 : -1, k = Ramp(.1f, 1.25f, t); k = k * k * (.35f + .65f * k); float hit = t - 1.25f, jump = hit > 0 ? MathF.Exp(-5 * hit) * MathF.Abs(MathF.Sin(hit * 11)) : 0, flat = 1 - .52f * S01(0, .5f, hit);
            var f = Xf.Rot(3 * S01(0, .3f, t) * (1 - k), 0, -side * (88 * k - 5 * jump)).Around(P(side * .43f, 0, 0)); f.X.Y *= flat; f.Y.Y *= flat; f.Z.Y *= flat; f.O.Y *= flat; f.O.Y -= .03f * k; for (int i = 0; i < Gears.Count; i++) Skin[i] = f;
            float off = S01(0, .7f, hit); Skin[Gears.Mover] = Xf.Move(P(side * .16f * off, 0, .3f * off)) * f * Xf.Rot(46 * S01(.2f, 1.2f, t)).Around(J[Gears.Mover]); Skin[Gears.AxleA] = Xf.Move(P(-side * .2f * off, 0, .24f * off)) * f; Skin[Gears.AxleB] = Xf.Move(P(-side * .1f * off, 0, -.2f * off)) * f;
            for (int i = 0; i < 2; i++) { var c = crew[i]; if (!c.Set) { c.Set = true; c.Pos = P(i == 0 ? .6f : -.6f, 0, -.8f); } float away = -side * .75f; if (MathF.Abs(c.Pos.X - away) > .3f && c.Pos.X * side > -.3f) c.Pos.X += (away - c.Pos.X) * (1 - MathF.Exp(-4 * Dt)); FallOver(r, i == 0 ? r.Man : r.Mate, Xf.Move(c.Pos) * Xf.Rot(0, i == 0 ? 60 : -40), MathF.Max(0, t - .25f - .2f * i), i, Style.Tool); }
        }
        void Wreck(Rig r)
        {
            if (Kind == Kind.SiegeTower) { Collapse(r); return; }
            var J = r.Joint; float t = Dead, k = Ramp(0, .45f, t); k *= k; float w = t > .45f ? MathF.Exp(-(t - .45f) * 6) * MathF.Sin((t - .45f) * 19) : 0; float side = Seed % 2 == 0 ? 1 : -1; var f = Xf.Move(P(0, -.09f * k, 0)) * Xf.Rot(7 * k + 2 * w, 0, side * (15 * k - 3 * w)); for (int i = 0; i < Gears.Count; i++) Skin[i] = f; float off = S01(.05f, .8f, t); if (Kind == Kind.Catapult) { V3 s0 = J[Gears.Shot], s1 = P(side * .34f, .075f, -1.02f); float g = Ramp(.05f, .5f, t); Skin[Gears.Shot] = Xf.Move(P(Lerp(s0.X, s1.X, g), Lerp(s0.Y, s1.Y, g * g), Lerp(s0.Z, s1.Z, g))) * Xf.Rot(-260 * S01(0, .9f, t), 0, 60 * g) * Xf.Move(s0 * -1); } Skin[Gears.AxleA] = Xf.Move(P(side * .12f * off, -.05f * off, .16f * off)) * Xf.Rot(0, 24 * side * off, side * -13 * off).Around(J[Gears.AxleA]); Skin[Gears.Mover] = f * Xf.Rot(Kind == Kind.Catapult ? 22 * k : 5 * k).Around(J[Gears.Mover]);
            for (int i = 0; i < 2; i++) { var c = crew[i]; float a = i == 0 ? .62f : -.62f; if (c.Set) { if (MathF.Abs(c.Pos.X) < .45f) c.Pos.X += (a - c.Pos.X) * (1 - MathF.Exp(-6 * Dt)); } else { c.Set = true; c.Pos = P(a, 0, -.4f); } FallOver(r, i == 0 ? r.Man : r.Mate, Xf.Move(c.Pos) * Xf.Rot(0, i == 0 ? 80 : -75), MathF.Max(0, t - .1f * i), i, Style.Tool); }
        }
    }
}
