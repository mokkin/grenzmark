using System;

namespace Grenzmark.Art
{
    /// <summary>Stürzen: Die Haltung kommt aus Aufnahmen; Leib, Waffe und Gewand legen sich auf den Boden, statt hineinzuragen.</summary>
    public sealed partial class Act
    {
        static Take[] falls; static Take[] Falls => Set(ref falls, "sturz1", "sturz2", "sturz3", "sturz4");
        /// <summary>So weit hebt der Boden den Leib an, je Körper.</summary>
        readonly float[] raise = new float[2];
        /// <summary>Wie weit die Waffe vor und hinter die Hand ragt: gemessen am Modell, nur der Bogen in der Linken nach Maß.</summary>
        static void Heft(Rig r, Style st, out float tip, out float butt)
        {
            tip = MathF.Max(.05f, r.Tip); butt = MathF.Max(.05f, r.Butt); if (st == Style.Bow) tip = butt = .5f; else if (st == Style.Flail) tip = MathF.Max(tip, .75f);
        }
        /// <summary>
        /// Fallen nach Aufnahmen: vornüber auf die Knie und aufs Gesicht, rückwärts über das Gesäß, seitlich, lang hintenüber. Aus der letzten Haltung im Leben gleitet der Körper hinein.
        /// Die Haltung gilt im mitkippenden Raum; Waffe und Schild kommen flach zu liegen.
        /// </summary>
        void FallOver(Rig r, int o, in Xf root, float t, int way, Style st, float skip = 0)
        {
            var take = Falls[way % 4]; float into = S01(0, .2f, t), at = (t + skip) / take.Long, flat = S01(.3f, .95f, at); var from = o == r.Man && lived ? alive : Stand(); var s = take.At(at); var end = take.At(1); if (into < 1) s = Stance.Mix(from, s, into);
            // Der Aufprall federt kurz nach
            float hit = (at - .8f) * take.Long, jar = hit > 0 ? MathF.Exp(-9 * hit) * MathF.Sin(24 * hit) : 0; Xf Tip(float a) => Xf.Rot(0, take.Way) * Xf.Rot(a) * Xf.Rot(0, -take.Way); int body = o == r.Man ? 0 : 1; if (t < .02f) raise[body] = 0; var stand = Xf.Move(0, raise[body], 0) * root;
            var fall = Tip(s.Tilt + 1.6f * jar * MathF.Sign(s.Tilt)); var inv = fall.Inv(); var last = Tip(end.Tilt); var e = new Extra { HeadP = 4 * jar }; var sky = P(0, 1, 0); var all = stand * fall;
            // Waffe und Bogen sinken aus der letzten Lage flach zu Boden. Stößt ein Ende auf, legt sich der Schaft dorthin, wohin er ohnehin fällt
            Heft(r, st, out float tip, out float butt);
            V3 Sink(V3 was, V3 to, V3 hand)
            {
                var d = Stance.Slerp(was.Normalized(), to.Normalized(), flat); float h = MathF.Max(.006f, all.At(hand).Y - .016f), y = Math.Clamp(d.Y - flat * h / tip, -h / tip, h / butt); if (y != d.Y) { var q = P(d.X + .35f * to.X, 0, d.Z + .35f * to.Z); if (V3.Dot(q, q) < 1e-5f) q = P(0, 0, 1); q = q.Normalized() * MathF.Sqrt(MathF.Max(0, 1 - y * y)); d = P(q.X, y, q.Z); } return inv.Dir(d);
            }
            if (st == Style.Spear || st == Style.Sword || st == Style.Harpoon || st == Style.Throw || st == Style.Lance || st == Style.Mace) { float lies = MathF.Max(flat, into * (1 - S01(.06f, .30f, all.At(s.L).Y))); s.LD = inv.Dir(Stance.Slerp(from.LD.Normalized(), sky, lies)); var side = inv.Dir(P(.3f, 0, .95f)); s.LU = V3.Mix(V3.Mix(from.LU, V3.Cross(s.LD, P(0, 1, 0)), into), side - s.LD * V3.Dot(side, s.LD), lies); } else if (st == Style.Bow) { s.LU = default; s.LD = Sink(from.LD, last.Dir(end.LD), s.L); }
            if (st != Style.Bow) s.RD = Sink(from.RD, last.Dir(end.RD), s.R);
            // Der Schild liegt flach, sobald die Hand am Boden ist. Die Armbrust landet auf dem Bauch, alles mit Klinge oder Kopf auf der flachen Seite
            flag = default; var rest = fall.Dir(s.RD); lay = inv.Dir(st == Style.Cross ? sky : V3.Cross(rest, sky)) * (6 * flat);
            float g = go; go = 0; Man(r, o, all, s, e, 0, 1, floor: 0); go = g; lay = default; int x = o + Bones.Extra; var h1 = Skin[o + (st == Style.Bow ? Bones.HandL : Bones.HandR)];
            if (st == Style.Bow || st == Style.Cross) Skin[x] = h1 * Xf.Id.Scaled(.001f).Around(r.Joint[x]);
            else if (st == Style.Flail) { var m = h1; m.O = h1.At(Bones.Grip + P(0, 0, .5f)); Skin[x] = m * Xf.Rot(0, 34 * flat, 0) * Xf.Move(r.Joint[x] * -1); }
            else if (st == Style.Harpoon || st == Style.Throw || st == Style.Gun) { var m = h1; m.O = h1.At(Bones.Grip); Skin[x] = m * Xf.Move(r.Joint[x] * -1); if (st == Style.Gun) Rod(o, m, 0); }
            // Wo läge der Leib auf? Danach richtet sich, wie weit ihn der Boden im nächsten Bild anhebt
            float low = 9; foreach (var (bone, p) in r.Rind) if (bone >= o && bone < o + Bones.Man) low = MathF.Min(low, Skin[bone].At(p).Y); if (low < 9) raise[body] = Math.Clamp(raise[body] - low - .012f, 0, .4f);
        }
    }
}
