using System;
using Grenzmark.Sim;

namespace Grenzmark.Art
{
    /// <summary>Kampfweise der Völkertruppen: Axtwurf, zwei Äxte und die Muskete.</summary>
    public sealed partial class Act
    {
        /// <summary>Raserei des Berserkers, 0 bis 1.</summary>
        public float Rage;
        float rage, held, slip, ram; V3 barrel;
        static readonly V3 LeftGrip = P(-Bones.Grip.X, Bones.Grip.Y, Bones.Grip.Z);

        // ------------------------------------------------------------ Wurfaxt
        static void ThrowPoses(int n, out Stance idle, out Stance march, out Stance guard, out Stance back, out Stance hit, out Stance after)
        {
            idle = Stand(); march = idle; idle.R = P(.225f, .37f, .08f); idle.RD = P(.05f, -.42f, .9f); march.R = P(.2f, .5f, .13f); march.RD = P(.08f, .78f, -.62f); guard = Fight(.035f, 30, 22, P(.23f, .7f, .0f), P(-.08f, .92f, .32f)); guard.HeadY = -6;
            back = Coil(guard, .075f, -11, 48, P(.2f, .9f, -.15f), P(.02f, .42f, -.9f)); back.FootL += P(0, .035f, .03f); back.ToeL = -14; back.HeadP = 4;
            if (n % 3 == 1) { back.R = P(.3f, .8f, -.12f); back.RD = P(.62f, .5f, -.6f); }     // seitlich ausgeholt
            hit = Lunge(guard, .12f, .05f, 19, -30, P(.03f, .77f, .33f), P(-.02f, .28f, 1)); after = Lunge(guard, .11f, .075f, 32, -46, P(-.1f, .4f, .22f), P(-.45f, -.72f, .5f)); after.HeadP = -10; after.HeadY = 12;
        }
        /// <summary>Nach dem Wurf greift die Hand hinter sich an den Gürtel und zieht die nächste Axt.</summary>
        Stance Redraw(Stance s)
        {
            float t = Since / Cool; if (Since > 20 || t < .2f || t > .72f) return s; var g = s; g.R = P(.19f, .4f, -.09f); g.RD = P(.2f, .92f, -.2f); g.ChestY = MathF.Max(s.ChestY, 16); g.ChestP = 6; var up = s; up.R = P(.27f, .56f, .02f); up.RD = P(.1f, .95f, .1f);
            return t < .42f ? Stance.Mix(s, g, S01(.2f, .38f, t)) : t < .55f ? Stance.Mix(g, up, S01(.44f, .55f, t)) : Stance.Mix(up, s, S01(.55f, .72f, t));
        }

        // ------------------------------------------------------------ Zwei Äxte
        static void TwinPoses(int n, out Stance idle, out Stance march, out Stance guard, out Stance back, out Stance hit, out Stance after)
        {
            idle = Stand(); idle.FootR = P(.105f, Sole, -.02f); idle.FootL = P(-.105f, Sole, .03f); idle.ChestP = 4; idle.R = P(.235f, .365f, .09f); idle.RD = P(.12f, -.38f, .9f); idle.L = P(-.235f, .37f, .09f); idle.LD = P(-.14f, -.34f, .9f);
            march = idle; march.R = P(.21f, .43f, .1f); march.RD = P(.1f, .12f, 1); march.L = P(-.21f, .43f, .1f); march.LD = P(-.1f, .12f, 1); march.ChestP = 7;
            guard = Fight(.055f, 16, 6, P(.215f, .62f, .1f), P(-.12f, .86f, .48f)); guard.L = P(-.19f, .55f, .2f); guard.LD = P(.18f, .82f, .52f); guard.FootR.X = .125f; guard.FootL.X = -.105f; guard.ChestP = 11; guard.HeadP = -6;
            switch (n % 4)
            {
                case 0:     // rechts von oben, die Linke hakt den Schild weg
                    back = Coil(guard, .03f, -9, 34, P(.18f, .93f, -.08f), P(.08f, .5f, -.86f)); back.L = P(-.08f, .56f, .3f); back.LD = P(.1f, .6f, .8f); hit = Lunge(guard, .11f, .06f, 24, -26, P(.04f, .55f, .32f), P(-.05f, -.02f, 1)); hit.L = P(-.24f, .47f, .06f); hit.LD = P(-.3f, .1f, .95f);
                    after = Lunge(guard, .09f, .075f, 30, -40, P(-.07f, .37f, .22f), P(-.45f, -.62f, .65f)); after.L = P(-.25f, .7f, -.05f); after.LD = P(-.2f, .75f, -.6f); break;
                case 1:     // links von oben, aus der Gegendrehung
                    back = Coil(guard, .02f, -8, -30, P(.1f, .56f, .3f), P(-.1f, .6f, .8f)); back.L = P(-.18f, .92f, -.08f); back.LD = P(-.08f, .5f, -.86f); hit = Lunge(guard, .1f, .06f, 24, 26, P(.25f, .48f, .06f), P(.3f, .1f, .95f)); hit.L = P(-.04f, .55f, .32f); hit.LD = P(.05f, -.02f, 1);
                    after = Lunge(guard, .08f, .075f, 29, 40, P(.25f, .7f, -.05f), P(.2f, .75f, -.6f)); after.L = P(.07f, .37f, .22f); after.LD = P(.45f, -.62f, .65f); break;
                case 2:     // beide zugleich
                    back = Coil(guard, .05f, -18, 0, P(.15f, .95f, -.1f), P(.1f, .4f, -.92f)); back.L = P(-.15f, .95f, -.1f); back.LD = P(-.1f, .4f, -.92f); back.HeadP = -4; hit = Lunge(guard, .13f, .085f, 34, 0, P(.09f, .5f, .32f), P(-.06f, -.08f, 1)); hit.L = P(-.09f, .5f, .32f); hit.LD = P(.06f, -.08f, 1);
                    after = Lunge(guard, .11f, .1f, 40, 0, P(.13f, .33f, .2f), P(.05f, -.7f, .7f)); after.L = P(-.13f, .33f, .2f); after.LD = P(-.05f, -.7f, .7f); break;
                default:    // Schere: beide von außen nach innen
                    back = Coil(guard, .03f, -4, 10, P(.34f, .7f, -.03f), P(.75f, .42f, -.5f)); back.L = P(-.34f, .68f, -.03f); back.LD = P(-.75f, .42f, -.5f); hit = Lunge(guard, .1f, .06f, 16, -6, P(.09f, .6f, .31f), P(-.32f, .04f, .95f)); hit.L = P(-.09f, .56f, .31f); hit.LD = P(.32f, .0f, .95f);
                    after = Lunge(guard, .09f, .065f, 18, -10, P(-.11f, .53f, .25f), P(-.93f, -.05f, .3f)); after.L = P(.11f, .47f, .23f); after.LD = P(.93f, -.12f, .3f); break;
            }
        }
        /// <summary>Raserei: tief geduckt, bebend, stoßweiser Atem; zwischendurch reißt er die Arme auseinander und brüllt.</summary>
        void Frenzy(ref Stance s, ref Extra e)
        {
            Ease(ref rage, Rage, 5); if (rage < .01f) return; float pant = Sin(Time * 1.35f + Rnd(6)), shake = Sin(Time * 6.1f) * Sin(Time * 1.9f), calm = 1 - go * .6f; e.ChestP += rage * calm * (4 * pant + 1.4f * shake); e.Hip += P(.004f * shake, -.012f + .007f * pant, 0) * (rage * calm); e.HeadY += 4 * rage * shake; e.HeadP += rage * (3 * pant - 4); e.R += P(.003f * shake, .012f * pant, 0) * rage; e.L += P(-.003f * shake, .012f * pant, 0) * rage;
            float every = 4.6f, t = Time + Rnd(13) * every, u = (t - MathF.Floor(t / every) * every) / 1.5f; if (u < 1 && (ready < .5f || Since > .5f && Until > .75f)) { var g = s; float w = S01(0, .2f, u) * (1 - S01(.72f, 1, u)) * rage * (1 - go), q = Sin(u * 7); g.R = P(.33f, .62f + .02f * q, .04f); g.RD = P(.7f, .55f, .4f); g.L = P(-.33f, .62f - .02f * q, .04f); g.LD = P(-.7f, .55f, .4f); g.ChestP = -15; g.HeadP = -24; g.HeadY = 8 * q; g.Hip = P(0, -.03f, .02f); s = Stance.Mix(s, g, w); }
        }

        // ------------------------------------------------------------ Schwert für zwei Hände
        /// <summary>In Ruhe steht die Klinge mit der Spitze am Boden, beide Hände auf dem Heft; auf dem Marsch liegt sie über der Schulter.</summary>
        static void NoblePoses(int n, out Stance idle, out Stance march, out Stance guard, out Stance back, out Stance hit, out Stance after, out float two)
        {
            two = Models.HiltFore; idle = Stand(); idle.FootR = P(.115f, Sole, -.015f); idle.FootL = P(-.115f, Sole, .02f); idle.ChestP = -3; idle.HeadP = -2; idle.R = P(.012f, .53f, .225f); idle.RD = P(0, -1, .035f); march = Stand(); march.R = P(.165f, .5f, .15f); march.RD = P(.16f, .72f, -.68f); march.ChestP = -1; guard = Fight(.04f, 26, 16, P(.15f, .57f, .16f), P(-.2f, .86f, .42f)); guard.ChestP = 4;
            switch (n % 4)
            {
                case 0:     // Oberhau
                    back = Coil(guard, .035f, -12, 26, P(.1f, .95f, -.03f), P(.06f, .42f, -.9f)); hit = Lunge(guard, .1f, .07f, 26, -14, P(.03f, .52f, .31f), P(0, -.04f, 1)); after = Lunge(guard, .09f, .085f, 31, -20, P(-.03f, .38f, .25f), P(-.18f, -.55f, .8f)); break;
                case 1:     // Mittelhau von rechts
                    back = Coil(guard, .025f, 0, 52, P(.27f, .66f, -.06f), P(.78f, .32f, -.54f)); hit = Lunge(guard, .08f, .055f, 12, -18, P(.07f, .57f, .32f), P(-.2f, .02f, 1)); after = Lunge(guard, .06f, .055f, 12, -50, P(-.14f, .55f, .24f), P(-.96f, .08f, .22f)); break;
                case 2:     // Unterhau von links
                    back = Coil(guard, .02f, 8, -34, P(-.08f, .45f, .19f), P(-.72f, -.5f, .4f)); hit = Lunge(guard, .08f, .045f, 10, 8, P(.09f, .56f, .32f), P(.12f, .12f, 1)); after = Lunge(guard, .05f, .03f, 0, 34, P(.2f, .78f, .16f), P(.5f, .84f, .15f)); break;
                default:    // Stich
                    back = Coil(guard, .06f, 2, 36, P(.2f, .6f, -.02f), P(-.12f, .06f, 1)); hit = Lunge(guard, .13f, .07f, 16, -22, P(.03f, .6f, .37f), P(0, 0, 1)); after = Stance.Mix(hit, guard, .5f); break;
            }
        }

        // ------------------------------------------------------------ Muskete
        static Stance Fore(Stance s) { s.L = s.R + s.RD.Normalized() * Models.GunFore; s.LD = s.RD; return s; }
        static void GunPoses(int seed, out Stance idle, out Stance march, out Stance guard)
        {
            // LU trägt hier, wohin der Lauf auf dem Schaft liegt: beim Zielen oben, bei Fuß zum Körper hin
            idle = Stand(); idle.R = P(.225f, .52f, .1f); idle.RD = P(0, 1, .05f); idle.LU = P(0, 0, -1); march = idle; march.R = P(.17f, .455f, .13f); march.RD = P(.05f, .74f, -.67f); march.LU = P(0, -.67f, -.74f);
            guard = Fight(.02f, 30, 20, P(.078f, .682f, .105f), P(-.025f, .035f, 1)); guard.HeadR = -10; guard.HeadP = 5; guard.ChestP = 6; guard.LU = P(0, 1, 0);
            if (seed % 3 == 0) { guard.Hip = P(0, -.175f, -.02f); guard.FootR = P(.1f, .06f, -.2f); guard.ToeR = 58; guard.TurnR = 20; guard.FootL = P(-.085f, Sole, .14f); guard.R.Y -= .172f; guard.HipY = 20; }     // das erste Glied kniet
            guard = Fore(guard);
        }
        /// <summary>Rückstoß, Kolben auf den Boden, Pulver aus der Flasche, mit dem Ladestock nachstoßen, wieder anlegen. Beim Laden hält die Linke die Muskete, die Rechte ist frei.</summary>
        Stance Reload(in Stance aim)
        {
            held = ram = 0; float t = Since / Cool; if (Since > 20 || t >= .95f) return aim; var kick = aim; kick.R += P(.004f, .028f, -.045f); kick.RD = P(-.03f, .2f, 1); kick.ChestP = -5; kick.HeadP = -3; kick.Hip += P(0, 0, -.018f); kick = Fore(kick);
            if (Since < .05f) return Stance.Mix(aim, kick, Since / .05f); if (t < .075f) return Stance.Mix(kick, aim, S01(.05f / Cool + .012f, .07f, t));
            var port = Fight(.03f, 12, 4, P(.1f, .455f, .17f), P(-.26f, .88f, .3f)); port.ChestP = 7; port.HeadP = 12; port.LU = P(0, .3f, -.95f); port = Fore(port);
            var load = port; var up = P(.03f, 1, -.05f); load.L = P(-.035f, .222f, .215f) + up.Normalized() * Models.GunFore; load.LD = up; load.LU = P(0, 0, -1); load.ChestP = 13; load.HeadP = 17; load.HeadY = 6; load.Hip = P(.01f, -.035f, -.01f); load.FootL = P(-.1f, Sole, .1f);
            var flask = load; flask.R = P(.215f, .37f, .06f); flask.RD = P(.2f, -.55f, .8f); flask.HeadY = 24; flask.ChestY = 12; float beat = .5f - .5f * Cos((t - .45f) / .085f), tap = Sin((t - .33f) / .03f);
            var pour = load; pour.R = P(.03f, .845f + .006f * tap, .2f); pour.RD = P(-.95f, .32f, .1f); pour.ChestP = 9; var push = load; push.R = P(-.018f, .795f + .1f * beat, .198f); push.RD = up; push.ChestP = 7 + 6 * (1 - beat); push.HeadP = 14;
            if (t < .15f) return Stance.Mix(aim, port, S01(.075f, .14f, t)); if (t > .84f) return Stance.Mix(port, aim, S01(.84f, .95f, t)); held = S01(.14f, .155f, t) * (1 - S01(.82f, .84f, t));
            if (t < .23f) return Stance.Mix(port, flask, S01(.15f, .23f, t)); if (t < .35f) return Stance.Mix(flask, pour, S01(.265f, .345f, t)); if (t < .45f) return Stance.Mix(pour, push, S01(.42f, .45f, t));
            if (t < .75f) { ram = 1; return push; } return Stance.Mix(push, port, S01(.75f, .82f, t));
        }
        /// <summary>Muskete zwischen den Händen, dazu der Ladestock unter oder in dem Lauf.</summary>
        void Gun(Rig r, in Xf root, int o)
        {
            var hr = Skin[o + Bones.HandR]; var hl = Skin[o + Bones.HandL]; V3 zr = hr.Dir(P(0, 0, 1)), zl = hl.Dir(P(0, 0, 1)), z = Stance.Slerp(zr, zl, held).Normalized(), at = V3.Mix(hr.At(Bones.Grip) + zr * slip, hl.At(LeftGrip) - zl * Models.GunFore, held); var m = Xf.Look(z, root.Dir(barrel)); m.O = at; Skin[o + Bones.Extra] = m * Xf.Move(r.Joint[o + Bones.Extra] * -1);
            float shift = ram > 0 ? MathF.Max(0, V3.Dot(hr.At(Bones.Grip) - at, z) - Models.GunRod) : 0; Rod(o, m, shift);
        }
        void Rod(int o, in Xf gun, float shift) { var rod = new Xf { X = gun.X, Y = gun.Z, Z = gun.Y * -1, O = gun.At(P(0, shift > 0 ? .021f : -.0125f, Models.GunRod - .5f + shift)) }; Skin[o + Bones.Cape2] = rod; }
    }
}
