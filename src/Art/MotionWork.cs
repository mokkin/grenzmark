using System;
using System.Collections.Generic;

namespace Grenzmark.Art
{
    /// <summary>
    /// Arbeiten und Hiebe mit Werkzeug in beiden Händen, von Hand gesetzt: Die hintere Hand führt am Körper, die vordere greift weiter vorn am Stiel,
    /// und der Stiel weist auf ein Ziel im Raum. So liegen beide Hände immer vor dem Leib, und die Schneide trifft, wo sie soll.
    /// </summary>
    public sealed partial class Act
    {
        /// <summary>Stellung zu einer Zeit: Hüfte, Neigung und Drehung von Becken und Brust, Blick, hintere Hand (im Raum des Oberkörpers) und Punkt, auf den der Stiel weist (im Raum).</summary>
        readonly struct Key
        {
            public readonly float T; readonly float[] v; public const int Wide = 16;
            public Key(float t, V3 hip, float hipP, float hipY, float chestP, float chestY, float chestR, float headP, float headY, V3 rear, V3 aim, float heel = 0) { T = t; v = new[] { hip.X, hip.Y, hip.Z, hipP, hipY, chestP, chestY, chestR, headP, headY, rear.X, rear.Y, rear.Z, aim.X, aim.Y, aim.Z, heel }; }
            public float this[int i] => v[i];
        }
        /// <summary>Weicher Zug durch alle Stellungen; ring = der Takt schließt sich.</summary>
        static void Through(Key[] k, float t, bool ring, Span<float> o)
        {
            int n = k.Length; float T(int i) => ring ? k[(i % n + n) % n].T + MathF.Floor((float)i / n) : k[Math.Clamp(i, 0, n - 1)].T + (i < 0 ? i : i >= n ? i - n + 1 : 0) * .1f; Key K(int i) => ring ? k[(i % n + n) % n] : k[Math.Clamp(i, 0, n - 1)];
            int b = ring ? -1 : 0; while (b < n - (ring ? 0 : 2) && t >= T(b + 1)) b++; float t0 = T(b - 1), t1 = T(b), t2 = T(b + 1), t3 = T(b + 2), d = t2 - t1, u = Math.Clamp((t - t1) / d, 0, 1), u2 = u * u, u3 = u2 * u; Key a0 = K(b - 1), a1 = K(b), a2 = K(b + 1), a3 = K(b + 2);
            for (int i = 0; i < o.Length; i++)
            {
                float s1 = (a1[i] - a0[i]) / (t1 - t0), s = (a2[i] - a1[i]) / d, s2 = (a3[i] - a2[i]) / (t3 - t2);
                // Umkehrpunkte schwingen nicht über
                static float Slope(float l, float r, float dl, float dr) => l * r <= 0 ? 0 : 3 * (dl + dr) / ((2 * dr + dl) / l + (dr + 2 * dl) / r);
                float m1 = Slope(s1, s, t1 - t0, d), m2 = Slope(s, s2, d, t3 - t2); o[i] = (2 * u3 - 3 * u2 + 1) * a1[i] + (u3 - 2 * u2 + u) * d * m1 + (-2 * u3 + 3 * u2) * a2[i] + (u3 - u2) * d * m2;
            }
        }
        /// <summary>Haltung aus den Stellungen; gap = Abstand der linken Hand von der rechten am Stiel. Die Hüfte eilt voraus, Arme und Werkzeug folgen.</summary>
        static Stance Pose(Key[] k, float t, bool ring, in Stance feet, float gap, float lead)
        {
            Span<float> v = stackalloc float[Key.Wide + 1], w = stackalloc float[Key.Wide + 1]; Through(k, t, ring, v); Through(k, ring ? (t + lead) % 1 : t + lead, ring, w);
            var s = feet; s.Hip = P(w[0], w[1], w[2]); s.HipP = w[3]; s.HipY = w[4]; s.ChestP = Lerp(v[5], w[5], .5f); s.ChestY = Lerp(v[6], w[6], .5f); s.ChestR = v[7]; s.HeadP = v[8]; s.HeadY = v[9]; s.ToeR += v[16]; s.FootR.Y += MathF.Sin(v[16] / 57.3f) * .056f; s.Fix = 1;
            Hold(ref s, P(v[10], v[11], v[12]), P(v[13], v[14], v[15]), gap); return s;
        }
        /// <summary>Beide Hände an einen Stiel: rear = hintere Hand im Raum des Oberkörpers, aim = Punkt im Raum, auf den der Stiel weist. gap wie oben; long = so weit von der hinteren Hand liegt der Kopf des Werkzeugs, er kommt genau auf die Höhe von aim (0 = gleichgültig).</summary>
        static void Hold(ref Stance s, V3 rear, V3 aim, float gap, float far = 0)
        {
            rear = Torso(s).At(Within(rear, gap < 0 ? -1 : 1)); var dir = (aim - rear).Normalized(); if (far > 0) { float drop = Math.Clamp(aim.Y - rear.Y, -.96f * far, .96f * far); var flat = P(aim.X - rear.X, 0, aim.Z - rear.Z).Normalized(); dir = (flat * MathF.Sqrt(far * far - drop * drop) + P(0, drop, 0)) * (1 / far); }
            var front = rear + dir * MathF.Abs(gap); s.R = gap < 0 ? front : rear; s.L = gap < 0 ? rear : front; s.RD = s.LD = dir; s.Fix = 1;
        }
        /// <summary>Haltung ohne zweite Hand am Stiel.</summary>
        static Stance Pose(Key[] k, float t, in Stance feet, float gap, float far, float lead = .03f)
        {
            Span<float> v = stackalloc float[Key.Wide + 1], w = stackalloc float[Key.Wide + 1]; Through(k, t, true, v); Through(k, (t + lead) % 1, true, w); var s = feet; s.Hip = P(w[0], w[1], w[2]); s.HipP = w[3]; s.HipY = w[4]; s.ChestP = Lerp(v[5], w[5], .5f); s.ChestY = Lerp(v[6], w[6], .5f); s.ChestR = v[7]; s.HeadP = v[8]; s.HeadY = v[9]; s.ToeR += v[16]; s.FootR.Y += MathF.Sin(v[16] / 57.3f) * .056f;
            Hold(ref s, P(v[10], v[11], v[12]), P(v[13], v[14], v[15]), gap, far); return s;
        }
        /// <summary>Stand: Füße seitlich und nach vorn versetzt, Spitzen nach außen gedreht.</summary>
        static Stance Tread(float rx, float rz, float turnR, float lx, float lz, float turnL) => new Stance { FootR = P(rx / Feet, Sole, rz), FootL = P(lx / Feet, Sole, lz), TurnR = turnR, TurnL = turnL };
        static Take Worked(Key[] k, in Stance feet, float gap, V3 side, float lead = .03f) { var f = feet; var q = Take.Make(48, true, 1, 1, 0, t => Pose(k, t, true, f, gap, lead)); q.Side = side.Normalized(); return q; }
        static Take Struck(float wind, float rest, Key[] k, in Stance feet, float gap, V3 side, float lead = .03f) { var f = feet; int n = (int)MathF.Round((wind + rest) * 40) + 1; var q = Take.Make(n, false, wind + rest, 0, wind, t => Pose(k, t * (wind + rest) - wind, false, f, gap, lead)); q.Side = side.Normalized(); return q; }

        // ------------------------------------------------------------ Arbeit, 0 = Treffer
        /// <summary>Hacken: ausheben, aus der Hüfte niederschlagen, die Erde zu sich heranziehen.</summary>
        static Take Hoeing => Worked(new[]
        {
            new Key(0, P(.006f, -.040f, -.045f), 16, -12, 20, -14, 0, 20, 0, P(-.120f, .405f, .050f), P(.02f, -.02f, .43f)),
            new Key(.10f, P(.006f, -.038f, -.047f), 16, -12, 19, -14, 0, 20, 0, P(-.122f, .408f, .045f), P(.02f, -.03f, .41f)),
            new Key(.30f, P(.002f, -.026f, -.040f), 13, -16, 13, -19, 0, 20, 0, P(-.130f, .430f, .015f), P(.02f, -.02f, .30f)),
            new Key(.46f, P(0, -.018f, -.028f), 9, -14, 9, -16, 0, 14, 0, P(-.118f, .440f, .060f), P(.05f, .34f, .46f)),
            new Key(.64f, P(-.004f, -.010f, -.012f), 5, -9, 3, -9, 0, 8, 0, P(-.095f, .450f, .105f), P(.09f, .92f, .44f)),
            new Key(.76f, P(-.005f, -.010f, -.008f), 4, -7, 1, -6, 0, 7, 0, P(-.088f, .455f, .115f), P(.10f, 1.04f, .36f)),
            new Key(.90f, P(.002f, -.026f, -.026f), 10, -10, 12, -11, 0, 14, 0, P(-.105f, .430f, .090f), P(.05f, .52f, .58f)),
        }, Tread(.060f, .105f, 6, -.070f, -.090f, -34), -.19f, P(-1, 0, 0));
        /// <summary>Fällen: waagerechter Hieb, die Axt steckt kurz im Stamm.</summary>
        static Take Felling => Worked(new[]
        {
            new Key(0, P(-.012f, -.034f, .012f), 7, -22, 13, -20, 3, 8, -4, P(-.030f, .430f, .150f), P(-.06f, .44f, .56f)),
            new Key(.13f, P(-.012f, -.034f, .012f), 7, -21, 13, -19, 3, 8, -4, P(-.030f, .430f, .148f), P(-.06f, .44f, .56f)),
            new Key(.26f, P(-.004f, -.030f, 0), 6, -10, 11, -8, 1, 7, -3, P(-.020f, .430f, .140f), P(.16f, .47f, .55f)),
            new Key(.46f, P(.010f, -.026f, -.010f), 3, 12, 6, 20, -3, 4, -6, P(.012f, .470f, .140f), P(.62f, .76f, .22f)),
            new Key(.66f, P(.016f, -.024f, -.014f), 1, 22, 1, 34, -5, 3, -10, P(.030f, .520f, .130f), P(.52f, 1.02f, -.14f)),
            new Key(.78f, P(.010f, -.028f, -.006f), 2, 10, 4, 28, -4, 4, -8, P(.026f, .510f, .140f), P(.62f, .84f, -.04f)),
            new Key(.90f, P(-.002f, -.034f, .006f), 5, -10, 10, 4, 0, 6, -5, P(0, .460f, .160f), P(.50f, .52f, .42f)),
        }, Tread(.090f, -.050f, 30, -.080f, .065f, -10), -.155f, P(.77f, -.64f, 0), .035f);
        /// <summary>Brechen: die Hacke über die Schulter heben, niederfahren lassen, hebeln.</summary>
        static Take Mining => Worked(new[]
        {
            new Key(0, P(0, -.050f, -.040f), 18, 4, 25, 2, 0, 18, 0, P(-.030f, .420f, .135f), P(.03f, .06f, .46f)),
            new Key(.10f, P(0, -.050f, -.040f), 18, 4, 25, 2, 0, 18, 0, P(-.030f, .420f, .135f), P(.03f, .07f, .46f)),
            new Key(.24f, P(0, -.036f, -.030f), 14, 6, 20, 4, 0, 16, 0, P(-.034f, .455f, .140f), P(.04f, .14f, .42f)),
            new Key(.42f, P(.002f, -.018f, -.010f), 6, 9, 7, 8, 0, 8, 0, P(-.034f, .510f, .165f), P(.10f, .88f, .46f)),
            new Key(.58f, P(.004f, -.006f, .004f), 0, 12, -3, 11, -2, -2, 0, P(-.020f, .610f, .165f), P(.16f, 1.25f, .02f)),
            new Key(.74f, P(.004f, -.002f, .012f), -3, 12, -8, 12, -3, -4, 0, P(-.010f, .670f, .140f), P(.20f, 1.12f, -.26f)),
            new Key(.86f, P(.002f, -.014f, .004f), 3, 9, 1, 9, -1, 2, 0, P(-.016f, .655f, .175f), P(.14f, 1.25f, .10f)),
            new Key(.94f, P(0, -.034f, -.020f), 11, 6, 15, 5, 0, 10, 0, P(-.026f, .520f, .190f), P(.06f, .74f, .62f)),
        }, Tread(.075f, -.070f, 24, -.065f, .085f, -6), -.155f, P(1, 0, 0));

        /// <summary>Mähen: weiter Bogen von rechts nach links dicht über dem Boden, mit leicht gehobenem Blatt zurück.</summary>
        static readonly Key[] mowing =
        {
            new Key(0, P(.024f, -.046f, -.012f), 8, 22, 13, 30, 0, 12, -18, P(-.050f, .435f, .135f), P(.52f, .030f, .34f)),
            new Key(.10f, P(.022f, -.050f, -.008f), 8, 18, 14, 24, 0, 12, -16, P(-.065f, .430f, .135f), P(.46f, .020f, .44f)),
            new Key(.24f, P(0, -.052f, .004f), 9, 0, 15, 0, 0, 12, -4, P(-.110f, .430f, .120f), P(.02f, .018f, .62f)),
            new Key(.40f, P(-.022f, -.048f, .002f), 8, -18, 13, -26, 0, 12, 12, P(-.140f, .425f, .085f), P(-.44f, .024f, .44f)),
            new Key(.50f, P(-.022f, -.044f, 0), 7, -19, 12, -27, 0, 12, 12, P(-.140f, .430f, .085f), P(-.47f, .060f, .40f)),
            new Key(.74f, P(.002f, -.040f, -.006f), 6, 2, 11, 2, 0, 11, -2, P(-.105f, .440f, .120f), P(.04f, .100f, .62f)),
            new Key(.92f, P(.022f, -.042f, -.012f), 7, 20, 12, 28, 0, 11, -16, P(-.055f, .440f, .135f), P(.48f, .070f, .36f)),
        };
        static Stance Mow(float t) => Pose(mowing, t, Tread(.100f, -.050f, 26, -.085f, .080f, -12), -.20f, .665f, .04f);
        /// <summary>Backen: Der Schieber liegt rechts an der Hüfte, geht tief in den Ofen, kippt das Brot ab und kommt leer heraus.</summary>
        static readonly Key[] baking =
        {
            new Key(.02f, P(.004f, -.020f, -.040f), 2, 16, 4, 24, 0, 6, -24, P(.128f, .405f, -.020f), P(-.03f, .45f, .95f)),
            new Key(.10f, P(.004f, -.022f, -.036f), 3, 15, 5, 22, 0, 6, -22, P(.128f, .405f, -.018f), P(-.03f, .45f, .95f)),
            new Key(.32f, P(0, -.036f, .062f), 7, 4, 15, -6, 0, 4, 0, P(.118f, .425f, .125f), P(.00f, .44f, 1.20f), 22),
            new Key(.40f, P(0, -.034f, .058f), 6, 5, 13, -4, 0, 6, 0, P(.118f, .455f, .115f), P(.00f, .38f, 1.20f), 22),
            new Key(.50f, P(0, -.034f, .050f), 6, 6, 13, -2, 0, 4, 0, P(.118f, .425f, .105f), P(.00f, .44f, 1.15f), 18),
            new Key(.76f, P(.004f, -.022f, -.034f), 3, 15, 5, 22, 0, 6, -20, P(.128f, .405f, -.014f), P(-.03f, .46f, .95f)),
        };
        static Stance Bake(float t) => Pose(baking, t, Tread(.080f, -.125f, 36, -.060f, .095f, -4), .21f, 0);
        /// <summary>Rühren: Oben hält die Linke, unten führt die Rechte das Holz im Kreis durch den Kessel.</summary>
        static Stance Stir(float a)
        {
            float c = Cos(a), q = Sin(a); var s = Tread(.080f, -.055f, 24, -.072f, .070f, -12); s.Hip = P(.014f * c, -.018f, .004f + .012f * q); s.HipP = 5; s.HipY = 4 * c; s.ChestP = 13 + 3 * q; s.ChestY = 8 * c; s.HeadP = 14; s.HeadY = -4 * c; Hold(ref s, P(-.030f + .012f * c, .590f, .205f + .010f * q), P(.02f + .085f * c, .10f, .43f + .065f * q), -.17f); return s;
        }

        // ------------------------------------------------------------ Hiebe mit beiden Händen, Zeiten in Sekunden vom Treffer aus
        static Take[] MaulSet() => new[]
        {
            // von oben über die Schulter
            Struck(.62f, .62f, new[]
            {
                new Key(-.62f, P(0, -.040f, -.006f), 3, 20, 4, 14, 0, 0, 0, P(-.020f, .455f, .130f), P(.22f, 1.05f, .25f)),
                new Key(-.40f, P(.002f, -.026f, -.030f), 0, 26, -3, 20, -3, -2, 0, P(.005f, .570f, .150f), P(.28f, 1.18f, -.04f)),
                new Key(-.22f, P(.002f, -.022f, -.034f), -2, 24, -8, 22, -4, -4, 0, P(.010f, .660f, .135f), P(.26f, 1.05f, -.26f)),
                new Key(-.10f, P(0, -.036f, .010f), 4, 10, 2, 14, -2, 0, 0, P(0, .650f, .170f), P(.16f, 1.20f, .12f), 8),
                new Key(0, P(0, -.064f, .052f), 12, -4, 20, -6, 0, 4, 0, P(-.030f, .470f, .190f), P(.02f, .52f, .80f), 20),
                new Key(.12f, P(0, -.076f, .056f), 15, -8, 27, -10, 2, 4, 0, P(-.045f, .415f, .140f), P(-.03f, .14f, .62f), 24),
                new Key(.30f, P(0, -.068f, .040f), 12, -4, 20, -4, 1, 4, 0, P(-.040f, .420f, .130f), P(.02f, .26f, .60f), 16),
                new Key(.62f, P(0, -.042f, 0), 4, 18, 5, 14, 0, 0, 0, P(-.020f, .455f, .130f), P(.22f, 1.02f, .30f)),
            }, Tread(.074f, -.110f, 32, -.056f, .130f, -4), -.18f, P(1, -.15f, 0), .035f),
            // schräg von rechts
            Struck(.55f, .70f, new[]
            {
                new Key(-.55f, P(0, -.040f, -.006f), 3, 22, 4, 16, 0, 0, 0, P(-.010f, .460f, .130f), P(.30f, 1.00f, .18f)),
                new Key(-.30f, P(.012f, -.036f, -.030f), 0, 34, 1, 32, -5, 0, -4, P(.030f, .520f, .130f), P(.62f, .96f, -.16f)),
                new Key(-.18f, P(.010f, -.038f, -.020f), 1, 26, 3, 32, -5, 0, -4, P(.028f, .515f, .140f), P(.66f, .82f, -.06f)),
                new Key(-.07f, P(0, -.050f, .016f), 6, 4, 9, 12, -1, 2, -2, P(.005f, .480f, .165f), P(.62f, .62f, .36f), 8),
                new Key(0, P(-.008f, -.058f, .038f), 8, -12, 12, -10, 2, 3, 0, P(-.025f, .460f, .170f), P(.06f, .56f, .80f), 16),
                new Key(.13f, P(-.014f, -.058f, .040f), 8, -26, 13, -28, 4, 3, 0, P(-.060f, .450f, .140f), P(-.60f, .52f, .40f), 22),
                new Key(.32f, P(-.010f, -.050f, .026f), 6, -20, 9, -22, 3, 2, 0, P(-.060f, .460f, .130f), P(-.56f, .74f, .30f), 14),
                new Key(.70f, P(0, -.042f, 0), 4, 18, 5, 14, 0, 0, 0, P(-.020f, .455f, .130f), P(.22f, 1.02f, .30f)),
            }, Tread(.078f, -.110f, 34, -.056f, .125f, -4), -.18f, P(.25f, -1, 0), .04f),
        };
        /// <summary>Großes Schwert: gerade herab, schräg von rechts, schräg von links.</summary>
        static Take[] GreatSet() => new[]
        {
            Struck(.55f, .55f, new[]
            {
                new Key(-.55f, P(0, -.040f, -.004f), 3, 20, 3, 14, 0, 0, 0, P(.005f, .470f, .170f), P(.10f, 1.05f, .42f)),
                new Key(-.30f, P(0, -.026f, -.026f), -1, 24, -6, 20, -2, -4, 0, P(.035f, .650f, .150f), P(.14f, 1.30f, -.05f)),
                new Key(-.17f, P(0, -.026f, -.022f), -2, 20, -8, 20, -2, -4, 0, P(.035f, .690f, .140f), P(.14f, 1.10f, -.35f)),
                new Key(-.07f, P(0, -.044f, .024f), 6, 6, 6, 10, 0, 0, 0, P(.022f, .650f, .200f), P(.06f, 1.24f, .40f), 10),
                new Key(0, P(0, -.062f, .056f), 11, -4, 17, -4, 0, 3, 0, P(0, .480f, .225f), P(0, .56f, .90f), 20),
                new Key(.11f, P(0, -.072f, .060f), 13, -8, 23, -8, 0, 4, 0, P(-.030f, .415f, .165f), P(-.12f, .10f, .66f), 24),
                new Key(.28f, P(0, -.064f, .044f), 10, -2, 17, -2, 0, 4, 0, P(-.025f, .420f, .155f), P(-.06f, .26f, .66f), 16),
                new Key(.55f, P(0, -.042f, 0), 4, 18, 4, 14, 0, 0, 0, P(.005f, .470f, .170f), P(.10f, 1.05f, .44f)),
            }, Tread(.074f, -.110f, 32, -.056f, .130f, -4), Models.HiltFore, P(1, 0, 0), .035f),
            Struck(.55f, .70f, new[]
            {
                new Key(-.55f, P(0, -.040f, -.004f), 3, 20, 3, 14, 0, 0, 0, P(.005f, .470f, .170f), P(.10f, 1.05f, .42f)),
                new Key(-.30f, P(.012f, -.034f, -.030f), 0, 34, 0, 32, -5, 0, -4, P(.080f, .560f, .150f), P(.60f, 1.06f, -.16f)),
                new Key(-.18f, P(.010f, -.038f, -.020f), 1, 27, 2, 32, -5, 0, -4, P(.085f, .550f, .155f), P(.72f, .86f, -.06f)),
                new Key(-.07f, P(0, -.050f, .018f), 6, 4, 9, 12, -1, 2, -2, P(.050f, .510f, .200f), P(.66f, .62f, .42f), 8),
                new Key(0, P(-.008f, -.058f, .040f), 8, -12, 12, -10, 2, 3, 0, P(.005f, .480f, .215f), P(.04f, .56f, .92f), 16),
                new Key(.13f, P(-.014f, -.058f, .042f), 8, -26, 13, -28, 4, 3, 0, P(-.060f, .450f, .170f), P(-.66f, .46f, .42f), 22),
                new Key(.32f, P(-.010f, -.050f, .026f), 6, -20, 9, -22, 3, 2, 0, P(-.050f, .460f, .155f), P(-.52f, .78f, .36f), 14),
                new Key(.70f, P(0, -.042f, 0), 4, 18, 4, 14, 0, 0, 0, P(.005f, .470f, .170f), P(.10f, 1.05f, .44f)),
            }, Tread(.078f, -.110f, 34, -.056f, .125f, -4), Models.HiltFore, P(.35f, -1, 0), .04f),
            Struck(.55f, .60f, new[]
            {
                new Key(-.55f, P(0, -.040f, -.004f), 3, 20, 3, 14, 0, 0, 0, P(.005f, .470f, .170f), P(.10f, 1.05f, .42f)),
                new Key(-.30f, P(-.010f, -.034f, -.022f), 0, -6, 0, -26, 4, 0, 4, P(-.070f, .560f, .150f), P(-.56f, 1.04f, -.10f)),
                new Key(-.18f, P(-.010f, -.038f, -.016f), 1, -4, 2, -28, 4, 0, 4, P(-.075f, .550f, .155f), P(-.68f, .86f, 0)),
                new Key(-.07f, P(-.002f, -.050f, .018f), 6, 2, 9, -10, 1, 2, 2, P(-.045f, .510f, .200f), P(-.62f, .62f, .44f), 8),
                new Key(0, P(.004f, -.058f, .040f), 8, 8, 12, 8, -2, 3, 0, P(0, .480f, .215f), P(.02f, .56f, .92f), 14),
                new Key(.13f, P(.010f, -.058f, .038f), 8, 22, 12, 28, -4, 3, 0, P(.060f, .460f, .180f), P(.68f, .48f, .40f), 10),
                new Key(.30f, P(.008f, -.050f, .020f), 6, 24, 8, 24, -3, 2, 0, P(.050f, .470f, .165f), P(.50f, .84f, .30f), 6),
                new Key(.60f, P(0, -.042f, 0), 4, 18, 4, 14, 0, 0, 0, P(.005f, .470f, .170f), P(.10f, 1.05f, .44f)),
            }, Tread(.078f, -.110f, 34, -.056f, .125f, -4), Models.HiltFore, P(.35f, 1, 0), .04f),
        };
    }
}
