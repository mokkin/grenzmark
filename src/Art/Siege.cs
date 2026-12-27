using System;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Belagerungsturm, Mineur und Stolleneingang.</summary>
    public static partial class Models
    {
        /// <summary>So hoch über dem Boden (in Feldern) liegt die Plattform der Schützen und das Gelenk der Fallbrücke, wenn sie auf eine gewöhnliche Mauer fällt.</summary>
        public const float PlatformAt = 2.46f, BridgeAt = WallTop + .47f;
        const float Tall = 1.1f;     // Größe der Geräte, siehe Size
        static readonly Rgb[] Hides = { new Rgb(0xA07A56, Mat.Fur), new Rgb(0x7A5840, Mat.Fur), new Rgb(0xC4AE92, Mat.Fur), new Rgb(0x6A5444, Mat.Fur) };

        /// <summary>Aufgenagelte Rohhaut gegen Brandpfeile: unregelmäßiger Umriss, leicht gewellt. Sie liegt in der Gruppe auf der Ebene z.</summary>
        static void Hide(MeshData b, float x, float y, float z, float w, float h, int seed)
        {
            float J(int k) => MeshData.Hash(seed, k) - .5f; var c = Hides[seed % Hides.Length];
            b.At(0, 0, 0).Sheet(6, 6, (u, v) =>
            {
                float a = (u - .5f) * 2, t = (v - .5f) * 2, legs = MathF.Pow(MathF.Abs(t), 3), wide = .74f + .26f * legs + .07f * MathF.Sin(t * 5 + seed), high = .8f + .2f * MathF.Pow(MathF.Abs(a), 3) + .06f * MathF.Sin(a * 4 + seed * 2);
                return P(x + a * w * .5f * wide + J(1) * .04f * t, y - t * h * .5f * high, z + .012f + .009f * MathF.Sin(a * 4.2f + seed) * MathF.Cos(t * 3.1f + seed * 1.7f) + .006f * legs);
            }, c * .6f, c);
            if (!MeshData.Coarse) foreach (int s in new[] { -1, 1 }) foreach (int q in new[] { -1, 1 }) b.At(x + s * w * .43f, y + q * h * .43f, z + .02f).Blob(.011f, .011f, .009f, Iron, 0, 0, 5); b.At(0, 0, 0);
        }
        /// <summary>
        /// Fahrbarer Holzturm mit vier Stockwerken: hinten offen mit Leitern, vorn und seitlich beplankt und mit Häuten behängt, vorn die Fallbrücke, oben die Plattform.
        /// Das Netz zeigt die Brücke hochgeklappt.
        /// </summary>
        static void Belfry(Model m, MeshData b, Rgb team, int v)
        {
            const float Low = .24f, Floor = PlatformAt / Tall, Gate = BridgeAt / Tall, Span = .47f; bool fine = !MeshData.Coarse; var paint = team.As(Mat.Planks);
            Engine(m, .185f, P(0, Gate, .4f), P(0, Gate + .36f, .16f), P(0, .185f, .27f), P(0, .185f, -.29f), P(0, 0, 0));
            Pair(b, Gears.AxleA, .4f, .185f, .27f, .185f, .07f); Pair(b, Gears.AxleB, .4f, .185f, -.29f, .185f, .07f); b.Bone = Gears.Frame;
            // Nach oben leicht verjüngt: halbe Breite, vordere und hintere Wand in der Höhe y
            float W(float y) => .372f - .03f * y / Floor; float F(float y) => .385f - .015f * y / Floor; float R(float y) => -.4f + .05f * y / Floor; float K(int i, int j) => MeshData.Hash(v * 31 + i, j);
            Rgb Board(int i, int j) => Wood * (.74f + .3f * K(i, j));

            // Fahrgestell mit Schubstange, Eckpfosten
            foreach (int s in new[] { -1, 1 })
            {
                b.At(0, 0, 0).Beam(P(s * .315f, Low, -.5f), P(s * .315f, Low, .47f), .085f, .11f, DarkWood); foreach (float z in new[] { .27f, -.29f }) b.At(s * .315f, Low - .07f, z).Box(.1f, .14f, .1f, Iron * .55f);
                b.At(0, 0, 0).Beam(P(s * .315f, Low, -.47f), P(s * .315f, .56f, -.5f), .05f, .05f, DarkWood * 1.15f);
                foreach (bool front in new[] { true, false }) b.Beam(P(s * W(0), .18f, front ? F(0) : R(0)), P(s * W(Floor), Floor + (front ? .42f : .3f), front ? F(Floor) : R(Floor)), .075f, .075f, DarkWood);
                if (fine) foreach (bool front in new[] { true, false }) foreach (float y in new[] { .46f, 1.3f, 2.02f }) b.At(s * W(y), y, front ? F(y) : R(y)).Box(.092f, .035f, .092f, Iron * .6f);
                b.At(s * W(Floor), Floor + .41f, F(Floor)).Cone(.05f, .004f, .1f, 6, Iron * .7f);
            }
            b.At(0, 0, 0).Beam(P(-.4f, .54f, -.5f), P(.4f, .54f, -.5f), .05f, .05f, Wood * 1.1f); foreach (float z in new[] { -.44f, 0, .42f }) b.Beam(P(-.33f, Low, z), P(.33f, Low, z), .08f, .08f, DarkWood * 1.1f);

            // Stockwerke; hinten bleibt der Schacht für die Leitern frei
            float[] floors = { .33f, .93f, Gate - .05f };
            foreach (float y in floors)
            {
                b.At(0, 0, 0).Beam(P(-W(y), y - .03f, R(y)), P(W(y), y - .03f, R(y)), .06f, .07f, DarkWood * 1.1f);
                if (!fine) { b.At(0, y, .1f).Box(.68f, .025f, .5f, Wood * .8f); continue; } for (int i = 0; i < 4; i++) b.At(0, y, .3f - i * .132f).Box(.68f, .024f, .125f, Board(i, (int)(y * 100)));
            }
            float from = .02f, deep = -.6f; for (int f = 0; f < 4; f++)
            {
                // Leitern abwechselnd links und rechts
                float to = f < 3 ? floors[f] + .2f : Floor + .16f, x = f % 2 == 0 ? -.15f : .15f, near = f == 0 ? -.45f : -.3f; if (f > 0) { from = floors[f - 1]; deep = -.35f; }
                foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Limb(P(x + s * .09f, from, deep), P(x + s * .085f, to, near), .017f, .015f, Wood * 1.05f, 6); int n = (int)((to - from) / .13f); if (fine) for (int i = 0; i < n; i++) { float t = (i + .6f) / n; b.Limb(P(x - .09f, from + (to - from) * t, deep + (near - deep) * t), P(x + .09f, from + (to - from) * t, deep + (near - deep) * t), .011f, .011f, Wood * 1.15f, 5); }
            }

            // Beplankung: Bretter waagerecht, in den Seiten Schießscharten
            int rows = fine ? 13 : 4; float high = (Floor - .36f) / rows;
            for (int i = 0; i < rows; i++)
            {
                float y = .36f + (i + .5f) * high, h = high * .965f; if (y + high * .5f < Gate + .01f) b.At(0, 0, 0).Beam(P(-W(y) - .03f, y, F(y) + .03f), P(W(y) + .03f, y, F(y) + .03f), .026f, h, Board(i, 1));
                foreach (int s in new[] { -1, 1 })
                {
                    float x = s * (W(y) + .034f), a = R(y) - .03f + .03f * K(i, s + 4), e = F(y) + .035f; bool slit = fine && (i == 4 || i == 5 || i == 8 || i == 9); float mid = i < 7 ? -.12f : .12f;
                    if (!slit) { b.At(0, 0, 0).Beam(P(x, y, a), P(x, y, e), .026f, h, Board(i, s + 7)); continue; } b.At(0, 0, 0).Beam(P(x, y, a), P(x, y, mid - .035f), .026f, h, Board(i, s + 7)); b.Beam(P(x, y, mid + .035f), P(x, y, e), .026f, h, Board(i, s + 9));
                }
            }
            foreach (int s in new[] { -1, 1 })
            {
                // Riegel und Streben über den Brettern
                float X(float y) => s * (W(y) + .06f); foreach (float y in new[] { .4f, .95f, 1.5f, Floor - .05f }) { b.At(0, 0, 0).Beam(P(X(y), y, R(y) - .02f), P(X(y), y, F(y) + .03f), .034f, .06f, DarkWood * 1.12f); if (fine) foreach (float z in new[] { -.33f, 0, .34f }) b.At(X(y) + s * .018f, y, z).Blob(.009f, .013f, .013f, Iron, 0, 0, 5); }
                b.At(0, 0, 0).Beam(P(X(.42f), .42f, -.36f), P(X(.94f), .94f, .36f), .028f, .05f, DarkWood * 1.05f); b.Beam(P(X(1.52f), 1.52f, .35f), P(X(Floor), Floor - .06f, -.33f), .028f, .05f, DarkWood * 1.05f);
                b.Group(0, 0, 0, s * 90); Hide(b, .1f * s, 1.2f, W(1.2f) + .055f, .5f, .52f, v + 1 + s); Hide(b, -.14f * s, .66f, W(.66f) + .055f, .34f, .42f, v + 6 + s); b.Group();
                b.Group(0, 0, 0, s * 90); Drape(b, -.02f * s, Floor - .1f, W(Floor) + .06f, team, .52f); b.Group();
            }
            Hide(b, -.17f, .98f, F(1) + .045f, .4f, .5f, v + 3); Hide(b, .18f, .72f, F(1) + .045f, .36f, .46f, v + 8); for (int i = 0; i < 3; i++) Shield(b, -.24f + .24f * i, 1.33f, F(1.3f) + .075f, .1f, i == 1 ? Linen.As(Mat.Planks) : paint); b.At(0, .47f, F(.5f) + .02f).Box(.74f, .07f, .05f, DarkWood * 1.1f);

            // Öffnung über der Brücke mit Führungsschienen, Sturz und Rollen
            foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(s * .3f, Gate - .04f, F(Gate) + .025f), P(s * .285f, Floor, F(Floor) + .025f), .09f, .045f, DarkWood * 1.15f); b.Beam(P(s * .262f, Gate - .02f, F(Gate) + .05f), P(s * .25f, Floor - .04f, F(Floor) + .05f), .016f, .012f, Iron * .55f); b.At(s * .2f, Floor - .035f, F(Floor) + .06f, 90, 90).Lathe(10, Iron * .7f, 1, 1, (0, -.016f), (.045f, -.016f), (.036f, 0), (.045f, .016f), (0, .016f)); }
            b.At(0, 0, 0).Beam(P(-.36f, Floor - .035f, F(Floor) + .02f), P(.36f, Floor - .035f, F(Floor) + .02f), .07f, .08f, DarkWood);
            b.Bone = Gears.Winch; Drum(b, P(0, Gate + .36f, .16f), .17f, .042f, .1f); b.Bone = Gears.Frame; foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(s * .25f, Gate + .36f, .16f), P(s * .335f, Gate + .36f, .16f), .05f, .05f, DarkWood);

            // Plattform mit Brustwehr; hinten steigt man ein
            float r0 = R(Floor) - .02f, f0 = F(Floor) + .05f, w0 = W(Floor) + .05f; if (fine) for (int i = 0; i < 6; i++) { float d = (f0 - r0) / 6; b.At(i > 3 ? .13f : 0, Floor - .012f, f0 - (i + .5f) * d).Box(i > 3 ? 2 * w0 - .26f : 2 * w0, .028f, d * .95f, Board(i, 21)); } else b.At(0, Floor - .012f, .02f).Box(2 * w0, .028f, f0 - r0, Wood * .85f);
            for (int side = 0; side < 3; side++)
            {
                // 0 vorn, 1 und 2 seitlich
                float half = side == 0 ? w0 : (f0 - r0) / 2, face = side == 0 ? f0 : w0, off = side == 0 ? 0 : (f0 + r0) / 2; b.Group(0, 0, side == 0 ? 0 : off, side == 0 ? 0 : side == 1 ? 90 : -90); b.At(0, Floor, face).Box(half * 2 + .03f, .17f, .032f, Board(side, 31)); b.At(0, Floor + .165f, face).Box(half * 2 + .05f, .026f, .05f, DarkWood * 1.1f);
                for (int i = 0; i < 3; i++) { b.At((i - 1) * half * .68f, Floor + .19f, face).Box(half * .42f, .15f, .034f, i == 1 ? Wood : paint, .96f); b.At((i - 1) * half * .68f, Floor + .335f, face).Box(half * .45f, .022f, .05f, DarkWood * 1.1f); }
                if (fine) for (int i = 0; i < 4; i++) b.At((i - 1.5f) * half * .5f, Floor + .08f, face + .018f).Blob(.01f, .01f, .008f, Iron, 0, 0, 5); b.Group();
            }
            b.At(0, 0, 0).Beam(P(.02f, Floor + .2f, r0), P(w0, Floor + .2f, r0), .035f, .035f, DarkWood * 1.1f); b.Beam(P(.02f, Floor, r0), P(.02f, Floor + .22f, r0), .035f, .035f, DarkWood * 1.1f); Banner(b, -w0 + .03f, Floor, r0 + .03f, team, .78f); Barrel(b, w0 - .1f, Floor + .01f, r0 + .1f, .055f, .13f);

            // Fallbrücke: Bohlen auf zwei Trägern, an der Spitze eiserne Klauen; Seile zu den Rollen
            b.Bone = Gears.Mover; float g = .405f; if (fine) for (int i = 0; i < 6; i++) b.At(0, Gate + .012f + i * Span / 6, g).Box(.47f, Span / 6 * .94f, .028f, Board(i, 41)); else b.At(0, Gate, g).Box(.47f, Span, .028f, Wood * .9f);
            foreach (int s in new[] { -1, 1 })
            {
                b.At(0, 0, 0).Beam(P(s * .17f, Gate - .01f, g + .028f), P(s * .17f, Gate + Span, g + .028f), .05f, .034f, DarkWood * 1.1f); b.Beam(P(s * .09f, Gate, g + .02f), P(s * .09f, Gate + Span, g + .02f), .03f, .01f, Iron * .55f);
                b.Limb(P(s * .17f, Gate + Span - .02f, g + .03f), P(s * .17f, Gate + Span + .05f, g + .04f), .016f, .013f, Iron * .8f, 6); b.Limb(P(s * .17f, Gate + Span + .05f, g + .04f), P(s * .17f, Gate + Span + .035f, g + .1f), .013f, .003f, Iron * .9f, 6); b.At(s * .2f, Gate + Span - .05f, g - .012f, 0, 90).Lathe(8, Iron * .7f, 1, 1, (.012f, -.006f), (.024f, -.006f), (.024f, .008f), (.012f, .008f), (.012f, -.006f));
            }
            b.At(0, 0, 0).Limb(P(-.27f, Gate, g), P(.27f, Gate, g), .02f, .02f, Iron * .6f, 7); b.Weigh = p => p.Y > Floor - .05f ? (Gears.Frame, Gears.Frame, 0) : (Gears.Mover, Gears.Mover, 0); foreach (int s in new[] { -1, 1 }) b.Limb(P(s * .2f, Gate + Span - .05f, g + .005f), P(s * .2f, Floor + .01f, F(Floor) + .06f), .011f, .011f, Rope, 5);
            b.Weigh = null; Crew(m, team, v); m.Height = 2.9f;
        }

        /// <summary>Mineur mit Gugel, Arschleder, Knieschützern, Grubenlampe und Keilhaue.</summary>
        static void Miner(Model m, Rgb team, int v)
        {
            var grime = new Rgb(0x8E7E68, Mat.Wool) * (.80f + .07f * v); var hide = Strapped * .9f; var f = new Folk(m, v + 1).Gown("kittelkurz", grime, grime * .75f, Strapped).Legs(Umber * .68f, "stiefel", Strapped * .8f).Sleeves("krempel", Linen * .70f).Cowl("kragen", team * .85f, team * .6f);
            if (v == 1) f.Cast(team * .8f).Cap("bundhaube", Linen * .72f).Head(2, beard: "bart1", hue: 0); else f.Hood("kapuze", team * .82f, team * .6f).Head(v == 0 ? 1 : 3, beard: v == 0 ? "bart0" : "bart2", hue: v == 0 ? 3 : 4);
            f.Flap(180, .345f, .150f, .115f, .135f, hide, hide * .7f, .005f, .012f).Buckle(Iron * .8f, Strapped, 0).Pouch(-116, 1.05f, Waxed * .85f);
            // Seilrolle über der Schulter
            for (int i = 0; i < 4; i++) f.Strap(1, .0085f, Rope * (.80f + .07f * (i % 3)), .0030f + .0030f * (i % 2), .598f - .004f * i, .378f + .0075f * i);
            // Knieschützer aus Leder
            foreach (int s in new[] { 1, -1 }) f.At(s > 0 ? Bones.ShinR : Bones.ShinL, b => { b.At(s * .0505f, .126f, .0225f).Blob(.0285f, .0330f, .0180f, Waxed * .8f, 1, .02f, 11); foreach (float y in new[] { .108f, .143f }) b.At(s * .0500f, y, -.002f).Lathe(12, Strapped * .7f, 1, 1.05f, (.0300f, 0), (.0345f, .001f), (.0345f, .008f), (.0300f, .009f)); });
            // Lampe am Gürtel
            var h = f.Touch(v % 2 == 0 ? -76 : 76, .330f, out var n); var l = h + n * .022f; f.At(Bones.Hips, b => { b.Limb(P(h.X, .345f, h.Z), P(l.X, .312f, l.Z), .0032f, .0032f, Iron * .6f, 5); b.At(l.X, .252f, l.Z).Lathe(11, Iron * .5f, 1, 1, (0, 0), (.0215f, .0014f), (.0215f, .0080f), (.0130f, .0095f)); b.At(l.X, .260f, l.Z).Lathe(10, new Rgb(0xFFC060, Mat.Glow), 1, 1, (.0130f, 0), (.0155f, .013f), (.0110f, .030f)); b.At(l.X, .289f, l.Z).Cone(.0215f, .0050f, .018f, 11, Iron * .55f); for (int i = 0; i < 4; i++) { float a = i * 1.571f + .4f; b.At(0, 0, 0).Limb(P(l.X + MathF.Cos(a) * .0190f, .258f, l.Z + MathF.Sin(a) * .0190f), P(l.X + MathF.Cos(a) * .0190f, .291f, l.Z + MathF.Sin(a) * .0190f), .0022f, .0022f, Iron * .55f, 4); } });
            f.Hold(true, a =>
            {
                Haft(a, -.34f, .42f, .0165f, Wood * .95f); Wrap(a, -.27f, -.14f, .018f, Leather, 5); a.At(0, -.03f, .385f).Box(.046f, .062f, .056f, Iron * .62f); a.At(0, 0, 0); var steel = Iron * .95f;
                a.Limb(P(0, .01f, .412f), P(0, -.1f, .405f), .024f, .018f, steel * .8f, 6); a.Limb(P(0, -.1f, .405f), P(0, -.215f, .355f), .018f, .002f, steel, 6); a.Limb(P(0, 0, .412f), P(0, .09f, .403f), .023f, .017f, steel * .8f, 6); a.Limb(P(0, .09f, .403f), P(0, .165f, .375f), .017f, .009f, steel, 6); a.At(0, .172f, .372f, 0, -20).Box(.05f, .012f, .02f, steel);
            }, .80f);
        }

        /// <summary>Stolleneingang: ein Erdhügel mit verzimmertem Mundloch, davor Aushub, Körbe und Werkzeug. Gegraben wird nach +z, hinein geht es von hinten.</summary>
        static void Adit(Model m, MeshData b, Rgb team)
        {
            var soil = new Rgb(0x7A5C3E, Mat.Dirt); var clay = new Rgb(0x94704A, Mat.Dirt); var turf = new Rgb(0x7C9A4C, Mat.Grass); var beam = DarkWood * 1.1f; float K(int i, int j) => MeshData.Hash(i + 5, j);
            // Hügel: vorn steil am Zimmerwerk, nach hinten flach auslaufend; am Rand greift das Gras über
            float H(float x, float z) { float d = MathF.Sqrt(x * x / .2f + (z - .02f) * (z - .02f) / (z < .02f ? .1f : .21f)); return .6f * MathF.Max(0, 1 - d * d) + .022f * (MathF.Sin(x * 17 + z * 9) + MathF.Sin(x * 31 - z * 23) * .6f) * MathF.Max(0, 1.1f - d) - .03f; }
            V3 Q(float u, float t) { float x = -.47f + .94f * u, z = -.205f + .68f * t; return P(x, H(x, z), z); }
            b.At(0, 0, 0).Relief(16, 12, Q, (u, t) => { var p = Q(u, t); var c = Rgb.Mix(soil, clay, .5f + .5f * MathF.Sin(p.X * 13 + p.Z * 7 + p.Y * 11)) * (.9f + .2f * K((int)(u * 16 + .5f), (int)(t * 12 + .5f))); return Rgb.Mix(c, turf, Step(.11f, .01f, p.Y) * .8f).As(Mat.Dirt); });
            if (!MeshData.Coarse) for (int i = 0; i < 16; i++) { float x = -.38f + .76f * K(i, 1), z = -.12f + .5f * K(i, 2), y = H(x, z); if (y < .02f) continue; if (i % 3 == 0) b.At(x, y - .02f, z, i * 40).Block(.06f, .045f, .05f, Rock * .9f, i, .3f); else for (int q = 0; q < 4; q++) b.At(0, 0, 0).Limb(P(x + .012f * q, y - .01f, z), P(x + .03f * q - .025f, y + .05f + .02f * K(i, q + 5), z + .02f * (q - 1)), .006f, .0008f, turf * (.8f + .3f * K(i, q)), 4); }
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) b.At(0, 0, 0).Beam(P(s * .2f, .04f + i * .085f, -.215f), P(s * (.4f - .045f * i), .04f + i * .085f, -.215f), .03f, .08f, Wood * (.7f + .2f * K(i, s + 13)));
            // Mundloch
            b.At(0, 0, -.2f).Box(.42f, .5f, .06f, Dark * .6f); for (int f = 0; f < 2; f++) { float z = -.3f + .1f * f, x = .215f - .03f * f, y = .5f - .05f * f; foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(s * (x + .03f), -.04f, z), P(s * x, y, z), .07f, .07f, beam); b.Beam(P(-x - .1f, y + .03f, z), P(x + .1f, y + .03f, z), .08f, .075f, beam); if (f == 0) foreach (int s in new[] { -1, 1 }) b.Beam(P(s * x, y - .13f, z), P(s * (x - .12f), y, z), .04f, .04f, beam * 1.1f); }
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) b.At(0, 0, 0).Beam(P(s * .3f, .05f + i * .115f, -.3f), P(s * (.44f - .06f * i), .03f + i * .115f, -.12f), .03f, .1f, Wood * (.72f + .25f * K(i, s + 3))); for (int i = 0; i < 4; i++) b.At(0, 0, 0).Beam(P(-.3f, .575f + .012f * i, -.29f + .06f * i), P(.3f, .575f + .012f * i, -.29f + .06f * i), .056f, .025f, Wood * (.75f + .2f * K(i, 9)));
            // Laufbohlen, Aushub, Körbe, Werkzeug, Lampe
            foreach (float x in new[] { -.09f, .07f }) b.At(0, 0, 0).Beam(P(x, .012f, -.5f), P(x + .01f, .03f, -.2f), .13f, .025f, Wood * (.85f + x)); void Heap(float x, float z, float r, int k) { b.At(x, -.04f, z, k * 40).Blob(r, r * .62f, r * .85f, k % 2 == 0 ? soil : clay, k, .16f, 10); for (int i = 0; i < 5; i++) { float a = i * 1.3f + k; b.At(x + MathF.Cos(a) * r * .75f, r * .12f, z + MathF.Sin(a) * r * .65f, i * 50).Block(.05f, .045f, .045f, Rock * .85f, i + k * 7, .3f); } }
            Heap(-.37f, -.36f, .13f, 2); Heap(.39f, -.33f, .1f, 5); Heap(.42f, .04f, .08f, 4);
            foreach (var (x, z, full) in new[] { (.27f, -.42f, true), (-.2f, -.46f, false) }) { b.At(x, 0, z).Lathe(11, new Rgb(0xA08050, Mat.Straw), 1, 1, (0, 0), (.048f, 0), (.062f, .05f), (.066f, .09f), (.058f, .094f), (.05f, full ? .075f : .02f), (0, full ? .09f : .02f)); if (full) b.At(x, .085f, z).Blob(.052f, .028f, .052f, soil, 3, .2f, 8); }
            b.At(0, 0, 0).Limb(P(.33f, .0f, -.37f), P(.3f, .46f, -.335f), .013f, .012f, Wood, 6); b.Limb(P(.22f, .425f, -.345f), P(.3f, .455f, -.34f), .003f, .016f, Iron, 6); b.Limb(P(.3f, .455f, -.34f), P(.385f, .42f, -.34f), .016f, .003f, Iron, 6); b.Limb(P(-.31f, 0, -.38f), P(-.285f, .4f, -.335f), .012f, .012f, Wood * 1.1f, 6); b.At(-.31f, -.01f, -.385f, 0, 4).Box(.09f, .12f, .012f, Iron * .8f, .9f);
            b.At(0, 0, 0).Limb(P(.13f, .52f, -.33f), P(.13f, .44f, -.35f), .005f, .005f, Iron * .5f, 4); b.At(.13f, .36f, -.35f).Lathe(8, new Rgb(0xFFC060, Mat.Glow), 1, 1, (.022f, 0), (.028f, .03f), (.018f, .06f)); b.At(.13f, .35f, -.35f).Cone(.036f, .034f, .014f, 9, Iron * .5f); b.At(.13f, .42f, -.35f).Cone(.036f, .008f, .03f, 9, Iron * .5f);
            b.At(0, 0, 0).Limb(P(-.3f, .3f, -.2f), P(-.3f, .98f, -.2f), .014f, .011f, DarkWood, 6); b.FlagCloth(P(-.29f, .87f, -.2f), .27f, .17f, team, Rgb.Mix(team, new Rgb(0xFFFFFF), .6f)); b.At(0, 0, 0); m.Fire.Add(P(0, .5f, -.25f)); m.Height = .75f;
        }
        /// <summary>Seil an der Mauer: Haken über der Brüstung, Knoten im Fußabstand. Lage wie bei <see cref="Ladder"/>.</summary>
        public static MeshData ClimbRope(float top)
        {
            var b = new MeshData(); var hemp = new Rgb(0xC9B48A, Mat.Fur); float high = top + .4f; V3 At(float t) => P(.012f * MathF.Sin(t * 9), .02f + high * t, -.045f + .02f * MathF.Sin(t * 5)); const int n = 14; for (int i = 0; i < n; i++) b.Limb(At(i / (float)n), At((i + 1f) / n), .0125f, .0125f, hemp * (i % 2 == 0 ? 1 : .92f), 5);
            for (float y = .3f; y < high; y += .28f) b.At(At(y / high).X, y, At(y / high).Z).Blob(.024f, .02f, .024f, hemp * .85f, 0, 0, 6); b.At(0, 0, 0).Limb(At(1), P(0, high + .03f, .06f), .016f, .014f, Iron, 5); b.Limb(P(0, high + .03f, .06f), P(0, high - .06f, .12f), .014f, .006f, Iron, 5);
            for (int i = 0; i < 5; i++) { float a = i * 1.257f; b.At(0, 0, 0).Limb(P(MathF.Cos(a) * .075f + .05f, .012f, MathF.Sin(a) * .06f - .12f), P(MathF.Cos(a + 1.257f) * .075f + .05f, .014f, MathF.Sin(a + 1.257f) * .06f - .12f), .012f, .012f, hemp * .9f, 5); } return b;
        }
    }
}
