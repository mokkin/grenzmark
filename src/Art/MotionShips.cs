using System;
using Grenzmark.Sim;

namespace Grenzmark.Art
{
    /// <summary>
    /// Bewegung der Schiffe: Segel setzen, trimmen und bergen, Riemen und Ruderer im Takt, Ruder, Netz, Bugklappe, Geschütz und die Mannschaft an Deck.
    /// Das Schaukeln auf den Wellen kommt von außen, damit auch die Fahrgäste mitgehen.
    /// </summary>
    public sealed partial class Act
    {
        /// <summary>Winkel in Grad gegen den Bug, rechts positiv: wohin der Wind weht und wo das Ziel liegt.</summary>
        public float Wind, Aim;
        /// <summary>Ruderlage -1..1, Füllung des Fangs 0..1, Stärke der Böe 0..1.</summary>
        public float Helm, Cargo, Gust = .5f;
        float sail, sailV, trim, vane, belly = .5f, bellyV, row, rowV, stroke, helm, aim, hoard, haul, mode; readonly float[] draw = new float[2];

        /// <summary>Lage eines Skeletts in einer festen Haltung, für Leute, die zum Schiff gehören.</summary>
        public static Xf[] Hold(Rig r, Stance s) { var a = new Act { Time = 3 }; for (int i = 0; i < r.Count; i++) a.Skin[i] = Xf.Id; a.Man(r, r.Man, Xf.Id, s, new Extra(), 0, 3, 1); return a.Skin; }

        /// <summary>Staucht alles in Richtung n auf den Anteil f; der Punkt at bleibt liegen.</summary>
        static Xf Squash(V3 n, float f, V3 at) { V3 A(V3 e, float c) => e - n * ((1 - f) * c); return new Xf { X = A(P(1, 0, 0), n.X), Y = A(P(0, 1, 0), n.Y), Z = A(P(0, 0, 1), n.Z), O = n * ((1 - f) * V3.Dot(n, at)) }; }
        static float Near(float a) { a %= 360; return a > 180 ? a - 360 : a < -180 ? a + 360 : a; }
        void Swing(ref float v, float to, float rate) => v = Near(v + Near(to - v) * (1 - MathF.Exp(-rate * Dt)));

        void Vessel(Rig r)
        {
            var J = r.Joint; float dead = Dead, sink = dead < 0 ? 0 : S01(0, 2.2f, dead); bool lateen = r.Blow.X > .5f; if (!begun2) { begun2 = true; trim = Math.Clamp(Near(Wind) * .5f, -42, 42); vane = Wind; sail = Moving || Combat ? 1 : 0; hoard = Cargo; stroke = Rnd(80); }
            for (int i = 0; i < Spars.Count; i++) Skin[i] = Xf.Id;
            // Segel: gesetzt in Fahrt und im Gefecht, sonst an die Rah geholt. Vor dem Wind bläht es sich, gegen ihn killt es.
            bool fishing = Kind == Kind.FishingBoat && Working; Heavy(ref sail, ref sailV, (Moving || Combat && !fishing) && dead < 0 ? 1 : 0, 2.6f); float w = Near(Wind), against = S01(95, 160, MathF.Abs(w)), flap = against * sail; Swing(ref trim, lateen ? Math.Clamp(-w * .3f, -26, 26) : Math.Clamp(w * .5f, -44, 44), 1.4f); Swing(ref vane, Wind, 3.2f);
            float full = (.62f + .38f * Gust + .16f * go) * (1 - .55f * against); { float h = MathF.Min(Dt, .05f), a = (full - belly) * 26 - bellyV * 4.2f; bellyV += a * h; belly = Math.Clamp(belly + bellyV * h, .1f, 1.4f); }
            float up = Lerp(.085f, 1, sail), shake = Sin(Time * 2.7f + Rnd(81)) * (.05f + .16f * flap) + Sin(Time * 1.1f + Rnd(82)) * .05f, puff = Lerp(.3f, belly + shake, sail); var mast = P(0, J[Spars.Yard].Y, J[Spars.Yard].Z - .025f); float sway = Sin(Time * .23f + Rnd(83)) * 1.6f + flap * 2 * Sin(Time * 1.9f);
            var yard = Xf.Rot(0, trim + sway * .6f, lateen ? 0 : sway).Around(mast); if (sink > 0) { float k = S01(.3f, 1.6f, dead); yard = Xf.Move(P(0, -.35f * k, 0)) * Xf.Rot(6 * k, trim + 14 * k, (Seed % 2 == 0 ? 1 : -1) * 34 * k).Around(mast); up = Lerp(up, .55f, k); puff = Lerp(puff, .15f, k); }
            Skin[Spars.Yard] = yard; if (lateen) { float lee = w >= 0 ? 1 : -1; Ease(ref mode, lee, 2.2f); puff *= mode; } var cloth = yard * Squash(r.Furl, up, J[Spars.Cloth]); Skin[Spars.Cloth] = cloth; Skin[Spars.Belly] = cloth * Squash(r.Blow, puff, J[Spars.Belly] + (lateen ? P(.045f, 0, 0) : P(0, 0, .03f)));
            Skin[Spars.Flag] = Xf.Rot(6 * Sin(Time * .8f + Rnd(84)) - 5 + 14 * (1 - Gust), vane + 180 + 7 * Sin(Time * .9f + Rnd(85))).Around(J[Spars.Flag]);
            // Ruder
            Ease(ref helm, Moving ? Math.Clamp(Helm, -1, 1) : .15f * Sin(Time * .07f + Rnd(86)), 5); bool stern = Kind == Kind.Cog || Kind == Kind.ThunderCog || Kind == Kind.FishingBoat; Skin[Spars.Rudder] = Xf.Rot(0, (stern ? 30 : 16) * helm, stern ? 0 : 3 * helm).Around(J[Spars.Rudder]);
            // Riemen: eintauchen, durchziehen, ausheben, vorholen; in Ruhe schweben sie über dem Wasser
            Heavy(ref row, ref rowV, Moving && dead < 0 ? 1 : 0, 3.2f); stroke = Frac(stroke + Dt * (.3f + .34f * MathF.Min(1, Speed / 1.6f)) * row); float x0 = J[Spars.OarR].X, pull0 = stroke < .46f ? Cos(stroke / .92f) : -Cos((stroke - .46f) / 1.08f), wet = stroke < .46f ? MathF.Sin(MathF.PI * MathF.Min(1, stroke / .46f)) : -.85f * MathF.Sin(MathF.PI * (stroke - .46f) / .54f), sweep = .5f * pull0 * row + .02f * Sin(Time * .21f + Rnd(87)) * (1 - row), dip = (-.13f * wet - .02f) * row + (.1f + .015f * Sin(Time * .31f + Rnd(88))) * (1 - row);
            if (sink > 0) { sweep = Lerp(sweep, -.75f, sink); dip = Lerp(dip, -.25f, sink); } Skin[Spars.OarR] = new Xf { X = P(1, dip, sweep), Y = P(0, 1, 0), Z = P(0, 0, 1), O = P(0, -dip * x0, -sweep * x0) }; Skin[Spars.OarL] = new Xf { X = P(1, -dip, -sweep), Y = P(0, 1, 0), Z = P(0, 0, 1), O = P(0, -dip * x0, -sweep * x0) };
            float lean = -sweep * r.Lever, y0 = J[Spars.Row].Y; Skin[Spars.Row] = new Xf { X = P(1, 0, 0), Y = P(0, 1, lean), Z = P(0, 0, 1), O = P(0, 0, -lean * y0) };
            // Geschütz und Feuerrohr folgen dem Ziel
            Swing(ref aim, Combat ? Aim : 0, Combat ? 5 : 1.5f); if (Kind == Kind.ThunderCog || Kind == Kind.Dromon) { float back = Kind == Kind.Dromon ? 0 : Since < .06f ? Since / .06f : Since > 20 ? 0 : 1 - S01(.7f, 2.2f, Since); var turn = Xf.Rot(0, aim).Around(J[Spars.Gun]); Skin[Spars.Load] = turn; Skin[Spars.Gun] = turn * Xf.Move(P(0, .02f * back, -.13f * back)) * Xf.Rot(Kind == Kind.Dromon ? -4 * ready : -5 * back - 2).Around(J[Spars.Gun]); }
            if (Kind == Kind.Ferry) { float k = Bridge * Bridge * (3 - 2 * Bridge); Skin[Spars.Gear] = Xf.Rot(112 * k - (Moving ? 0 : 1.2f * (1 - k))).Around(J[Spars.Gear]); }
            if (Kind == Kind.FishingBoat) { Ease(ref hoard, Cargo, 2.5f); float s = MathF.Pow(MathF.Max(0, hoard), .45f); Skin[Spars.Load] = Xf.Id.Scaled(MathF.Max(.001f, s)).Around(J[Spars.Load]); Ease(ref haul, fishing ? 1 : 0, 3); float rise = S01(.12f, .8f, Beat) * (1 - S01(.9f, 1, Beat)); Skin[Spars.Gear] = haul < .02f || dead >= 0 ? Xf.Id.Scaled(.001f).Around(J[Spars.Gear]) : Xf.Move(P(.02f * Sin(Time * .5f), -.3f * (1 - rise) * haul - .1f * (1 - haul), 0)) * Xf.Rot(5 * Sin(Time * .37f), 0, -10 * rise).Around(J[Spars.Gear]); }
            if (dead >= 0) { Overboard(r, 0); if (r.Mate >= 0) Overboard(r, 1); return; } Hands(r, fishing);
        }
        bool begun2;

        /// <summary>Platz eines Mannes an Deck; er geht dorthin und dreht sich um yaw. Die Fahrt des Schiffs bewegt seine Beine nicht.</summary>
        Xf Berth(Rig r, int i, V3 to, float yaw, float speed = .55f)
        {
            var w = crew[i]; if (!w.Set) { w.Set = true; w.Pos = to; w.Yaw = yaw; w.Phase = Rnd(50 + i); } var d = to - w.Pos; float len = d.Length(), step = MathF.Min(len, speed * Dt); bool walk = len > .02f; if (walk) { w.Pos += d * (step / len); if (len > .07f) yaw = MathF.Atan2(d.X, d.Z) * 180 / MathF.PI; }
            Swing(ref w.Yaw, yaw, 9); w.Tread(step / r.Crew, Dt); w.Go += ((walk ? 1 : 0) - w.Go) * (1 - MathF.Exp(-10 * Dt)); return Xf.Move(w.Pos) * Xf.Rot(0, w.Yaw).Scaled(r.Crew);
        }
        /// <summary>Haltung mit beiden Händen an Punkten des Schiffs; at ist verkleinert, deshalb eigene Umrechnung.</summary>
        static Stance Grasp(in Xf at, float size, V3 r, V3 l, V3 axis, float lean) { var t = at; t.X *= 1 / size; t.Y *= 1 / size; t.Z *= 1 / size; var inv = t.Inv(); var s = Stand(); s.Fix = 1; s.R = inv.At(r) * (1 / size); s.L = inv.At(l) * (1 / size); s.RD = s.LD = inv.Dir(axis); s.ChestP = lean; s.HeadP = -lean * .4f; s.FootL.Z += .07f; s.FootR.Z -= .06f; return s; }
        void Sailor(Rig r, int i, in Xf at, Stance s, float two = 0, float calm = 1)
        {
            var w = crew[i]; Settle(w, ref s, ref two); var e = new Extra(); float b = Sin(Time * .28f + Rnd(60 + i)), roll = Sin(Time * .19f + Rnd(64 + i)); e.ChestP = 1.4f * b - 10 * Hurt * Hurt; e.HeadY = 34 * MathF.Tanh(2 * Sin(Time * .06f + Rnd(62 + i))) * calm * (1 - w.Go); e.Hip = P(.012f * roll, -.004f, 0); e.ChestR = -2.4f * roll; Gait(ref s, ref e, w.Phase, w.Go, 0, w.Speed, .6f * w.Go); int o = i == 0 ? r.Man : r.Mate; float g = go; go = 0; Man(r, o, at, s, e, two, 3 + 5 * Gust * S01(0, 1, g)); go = g; Skin[o + Bones.Extra] = Skin[o + Bones.HandR];
        }
        /// <summary>Führt etwas so aus, als wäre dieser Mann eine eigene Einheit der Art k.</summary>
        void As(Rig r, int i, Kind k, float lag, Action<int> what)
        {
            var kind = Kind; float since = Since, until = Until, was = pull, g = go; if (Since < 20) { Since -= lag; if (Since < 0) Since += Cool; Until = Combat ? Cool - Since : 99; } Kind = k; pull = draw[i]; go = 0; what(i == 0 ? r.Man : r.Mate); draw[i] = pull; pull = was; Kind = kind; Since = since; Until = until; go = g;
        }
        void Bowman(Rig r, int i, in Xf at, float lag)
        {
            var place = at; As(r, i, Kind.Archer, lag, o =>
            {
                var e = new Extra(); var man = r.Man; Breathe(ref e, 1); Poses(Style.Bow, 0, out var idle, out _, out var guard, out _, out _, out _, out _, out _); idle.R = P(.2f, .36f, .05f); if (i == 1) { idle.HeadY = 20; idle.L = P(-.19f, .42f, .12f); } var s = Stance.Mix(idle, Shoot(guard, false), ready); Man(r, o, place, s, e, 0, 3); Finish(r, place, o);
            });
        }
        void Spearman(Rig r, int i, in Xf at)
        {
            var place = at; As(r, i, Kind.Harpooner, 0, o =>
            {
                int n = (int)(MeshData.Hash(Seed, blow + 40) * 97); var e = new Extra(); Breathe(ref e, 1); Poses(Style.Harpoon, n, out var idle, out _, out var guard, out var back, out var hit, out var after, out _, out _); var s = Stance.Mix(idle, Strike(guard, back, hit, after, MathF.Min(.5f, Cool * .4f)), ready); Man(r, o, place, s, e, 0, 3); Finish(r, place, o);
            });
        }

        void Hands(Rig r, bool fishing)
        {
            var J = r.Joint; V3 b0 = r.Berth[0].O, b1 = r.Berth[1].O; float c = r.Crew;
            // Der Steuermann hält die Pinne oder den Riemen
            void Steer(int i, V3 at, float yaw, V3 grip, V3 axis, float lean = 6) { var p = Berth(r, i, at, yaw); var t = Skin[Spars.Rudder]; V3 g = t.At(grip), a = t.Dir(axis).Normalized(); var s = Grasp(p, c, g + a * (.05f * c), g - a * (.06f * c), axis, lean); var f = Stand(); f.R = P(.2f, .4f, .06f); s = Stance.Mix(s, f, crew[i].Go); s.HeadY = 12 * Sin(Time * .11f + Rnd(66)); Sailor(r, i, p, s, 0, .6f); }
            Stance Rest(int i) { var s = Stand(); if (Rnd(70 + i) > .5f) { s.L = P(-.15f, .43f, .1f); s.LD = P(.8f, .1f, .2f); } else { s.R = P(.17f, .42f, .13f); s.RD = P(-.5f, .2f, .8f); } return s; }
            switch (Kind)
            {
                case Kind.FishingBoat:
                    {
                        V3 t = P(0, .33f, -.5f); if (fishing)
                        {
                            // Hand über Hand holt er das Netz ein und schüttet den Fang ins Boot
                            var p = Berth(r, 0, b1 + P(-.03f, 0, -.06f), 90); float k = Beat, rise = S01(.12f, .8f, k), dump = S01(.8f, .92f, k) * (1 - S01(.96f, 1, k)), q = Sin(k * 4.5f); var s = Grasp(p, c, P(.27f, .25f + .06f * MathF.Max(0, q) + .1f * rise, .02f), P(.27f, .25f + .06f * MathF.Max(0, -q) + .1f * rise, -.13f), P(0, 0, 1), 34 - 22 * rise); s.Hip = P(0, -.05f + .03f * rise, -.03f * rise); s.HipP = 8 * (1 - rise);
                            if (dump > 0) { var d = Stand(); d.Fix = 1; d.R = P(.1f, .5f, .12f); d.L = P(-.1f, .5f, .12f); d.RD = d.LD = P(0, -.4f, 1); d.ChestP = 22; d.ChestY = -40; s = Stance.Mix(s, d, dump); } s = Stance.Mix(s, Rest(0), crew[0].Go); Sailor(r, 0, p, s, 0, .2f);
                        }
                        else Steer(0, b0 + P(.1f, .0f, -.02f), Moving ? 0 : 20, t, P(0, 0, 1), 10); break;
                    }
                case Kind.Ferry:
                    {
                        Steer(0, b0, 0, P(.255f, .43f, -.98f), P(.13f, -.86f, -1), 8); var p = Berth(r, 1, b1, -20); var s = Stand(); if (go > .05f) { float k = Frac(Time * .33f + Rnd(75)), push = S01(.1f, .7f, k) * (1 - S01(.82f, 1, k)); s.R = P(.05f, .62f - .12f * push, .2f - .1f * push); s.RD = P(-.25f, .92f, .25f + .4f * push); s.ChestP = 6 + 22 * push; s.HeadP = -8; s.FootL.Z += .08f; s.FootR.Z -= .1f; Sailor(r, 1, p, Stance.Mix(Hold1(), s, go), -.24f, .4f); } else Sailor(r, 1, p, Hold1()); break;
                    }
                case Kind.Cog: Bowman(r, 0, Berth(r, 0, b0, Combat ? aim : 150 + 40 * Sin(Time * .031f + Rnd(76))), 0); Bowman(r, 1, Berth(r, 1, b1, Combat ? aim : 30 * Sin(Time * .037f + Rnd(77))), .13f); break;
                case Kind.FireShip:
                    {
                        Steer(0, b0, 0, r.Tiller, P(.09f, -.5f, -.42f)); bool near = Combat; var p = Berth(r, 1, b1, near ? aim : 170 * MathF.Sign(Rnd(78) - .5f) * (Moving ? 0 : 1)); var s = Rest(1); s.R = P(.2f, .62f, .12f); s.RD = P(.1f, 1, .1f); if (near) { float q = Sin(Time * .9f); s.R = P(.2f + .05f * q, .95f, .02f); s.RD = P(.3f * q, 1, -.1f); s.ChestP = -7; s.HeadP = -8; s.L = P(-.2f, .86f - .05f * q, .1f); } Sailor(r, 1, p, s); break;
                    }
                case Kind.ThunderCog:
                    {
                        // Der eine wischt und lädt, der andere richtet und zündet; vor dem Rückstoß weichen beide aus
                        float t = Since / Cool; bool fresh = Since < 20 && t < 1, swab = fresh && t > .1f && t < .62f; var piv = J[Spars.Gun]; var g = Skin[Spars.Load]; V3 deck = P(0, b0.Y, piv.Z); V3 On(float x, float z) { var q = g.At(P(x, 0, piv.Z + z)); q.Y = b0.Y; return q; }
                        var pa = Berth(r, 0, swab ? On(.2f, .25f) : On(.25f, -.04f), swab ? aim + 200 : aim + 8); var a = Stand(); a.R = P(.22f, .47f, .1f); a.RD = P(.03f, 1, .06f); float two = 0; if (swab && crew[0].Go < .3f) { float k = t < .36f ? .5f - .5f * Cos((t - .14f) * 11) : S01(.38f, .5f, t); V3 bore = Skin[Spars.Gun].At(piv + P(0, 0, .5f)), dir = Skin[Spars.Gun].Dir(P(0, 0, -1)); var h = Grasp(pa, c, bore - dir * (.3f - .2f * k), bore - dir * (.42f - .2f * k), dir, 12 + 14 * k); h.FootL.Z = .05f; a = h; two = .2f; }
                        var pb = Berth(r, 1, On(-.18f, -.24f), aim + 24); var b = Stand(); b.R = P(.16f, .62f, .13f); b.RD = P(-.1f, .92f, .4f); if (Combat && Until < .5f && Since > 1) { float k = S01(.5f, .1f, Until); var low = b; low.R = P(.08f, .64f, .22f); low.RD = P(-.05f, -.25f, 1); low.ChestP = 12; b = Stance.Mix(b, low, k); }
                        if (Since < .9f) { float k = S01(0, .06f, Since) * (1 - S01(.45f, .9f, Since)); a.ChestP += 17 * k; a.Hip.Y -= .06f * k; b.ChestP += 17 * k; b.Hip.Y -= .06f * k; a.L = V3.Mix(a.L, P(-.12f, .8f, .04f), k); b.L = V3.Mix(b.L, P(-.12f, .8f, .04f), k); } Sailor(r, 0, pa, a, two, swab ? 0 : .6f); Sailor(r, 1, pb, b, 0, Combat ? .1f : 1); break;
                    }
                case Kind.Longship: case Kind.Drekkar: Steer(0, b0, 8, r.Tiller, P(1, 0, 0)); Spearman(r, 1, Berth(r, 1, b1, Combat ? aim : 24 * Sin(Time * .033f + Rnd(79)))); break;
                case Kind.Dromon:
                    {
                        Steer(0, b0, 0, r.Tiller, P(1, 0, -.05f)); var g = Skin[Spars.Gun]; V3 piv = J[Spars.Gun], at = g.At(P(0, 0, piv.Z - .22f)); at.Y = b1.Y; var p = Berth(r, 1, at, aim); float kick = Combat ? .4f + .6f * MathF.Max(0, Sin(Time * 1.25f)) : 0; var s = Grasp(p, c, g.At(P(.08f, .598f, .95f)), g.At(P(-.08f, .598f, .95f)), g.Dir(P(0, .1f, 1)), 14 + 8 * kick); s.Hip = P(0, -.03f - .03f * kick, 0); Sailor(r, 1, p, s, 0, Combat ? 0 : .7f); break;
                    }
            }
            Stance Hold1() { var s = Stand(); s.R = P(.2f, .56f, .1f); s.RD = P(.02f, 1, .08f); s.L = P(-.16f, .4f, .08f); return s; }
        }
        /// <summary>Beim Untergang springt die Mannschaft über Bord und verschwindet im Wasser.</summary>
        void Overboard(Rig r, int i)
        {
            var c = crew[i]; int o = i == 0 ? r.Man : r.Mate; if (!c.Set) { c.Set = true; c.Pos = r.Berth[i].O; c.Yaw = 0; } float t = MathF.Max(0, Dead - .35f - .5f * i - .3f * Rnd(90 + i)), side = (Seed + i) % 2 == 0 ? 1 : -1, k = MathF.Min(t, 1.6f); if (t > 2.4f) { for (int b = 0; b < Bones.Man; b++) Skin[o + b] = Xf.Id.Scaled(.0001f); return; }
            var at = c.Pos + P(side * .62f * k, .95f * k - 1.25f * k * k, .12f * k); var s = Stand(); float w = Sin(Time * 1.6f + i * .4f), air = S01(0, .25f, t); s.R = V3.Mix(s.R, P(.24f, .86f + .08f * w, .1f), air); s.RD = P(.3f, 1, .1f); s.L = V3.Mix(s.L, P(-.24f, .86f - .08f * w, .12f), air); s.LD = P(-.3f, 1, .1f); s.FootR = P(.1f, .08f + .1f * air, .14f * air); s.FootL = P(-.1f, .12f, -.12f * air); s.ChestP = 14 * air; Man(r, o, Xf.Move(at) * Xf.Rot(20 * k, Lerp(c.Yaw, side * 90, air)).Scaled(r.Crew), s, new Extra(), 0, 3); Skin[o + Bones.Extra] = Xf.Id.Scaled(.0001f);
        }
    }
}
