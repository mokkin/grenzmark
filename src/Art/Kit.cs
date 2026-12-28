using System;

namespace Grenzmark.Art
{
    /// <summary>Bauweise eines Volkes: Dach, Wand, Holz und ob Fachwerk sichtbar ist.</summary>
    public struct Style
    {
        public Rgb Roof, Wall, Gable, Timber, Shutter; public bool Frame; public float Thick; public int Courses;
        /// <summary>Handschrift, Mauerwerk der Türme und Ziegel der Wohnhäuser, wo sie vom Üblichen abweichen; Homely: schlichtes Haus statt Prachtbau.</summary>
        public Manner Manner; public Rgb? Body, Tile; public bool Homely;
        /// <summary>Anbau: Nur der vordere Giebel trägt Schmuck, der hintere steckt im Hauptdach.</summary>
        public bool Wing; public Style AsWing() { var s = this; s.Wing = true; return s; }
        public Rgb Tower => Body ?? Kit.Stone; public Rgb Tiles => Tile ?? Roof;
        /// <summary>Dieselbe Bauweise mit anderer Dachdicke und Zahl der Lagen.</summary>
        public Style Lean(float thick, int courses) { var s = this; s.Thick = thick; s.Courses = courses; return s; }
    }

    /// <summary>Wiederkehrende Bauteile und Gegenstände, aus denen die Modelle zusammengesetzt sind.</summary>
    static partial class Kit
    {
        public static readonly Rgb Skin = new Rgb(0xD9A47C, Mat.Skin), Wood = new Rgb(0x9A7048, Mat.Planks), DarkWood = new Rgb(0x6A4B34, Mat.Planks), Iron = new Rgb(0xA3ADB4, Mat.Metal), Stone = new Rgb(0xB4AD9F, Mat.Masonry),
            Rock = new Rgb(0xA8A294, Mat.Rock), Cloth = new Rgb(0xC2AE8A, Mat.Cloth), Leather = new Rgb(0x7A5236, Mat.Leather), Straw = new Rgb(0xDDBC5E, Mat.Straw), Dark = new Rgb(0x2A2523), Brass = new Rgb(0xD0A848, Mat.Metal), Rope = new Rgb(0xC0A878, Mat.Cloth), Glow = new Rgb(0xF6C46A, Mat.Glow), Glazing = new Rgb(0xF6C46A, Mat.Pane);
        static readonly Style[] styles =
        {
            new Style { Roof = new Rgb(0xC09650, Mat.Thatch), Wall = new Rgb(0xE6D8B8, Mat.Plaster), Gable = new Rgb(0xE0D0AC, Mat.Plaster), Timber = new Rgb(0x6A4830, Mat.Planks), Shutter = new Rgb(.262f, .306f, .150f, Mat.Planks), Frame = true, Thick = .13f, Courses = 3 },
            new Style { Roof = new Rgb(.205f, .226f, .262f, Mat.Shingle), Wall = new Rgb(0xA9A79F, Mat.Masonry), Gable = new Rgb(0x7D5E45, Mat.Planks), Timber = new Rgb(0x4E3A2C, Mat.Planks), Shutter = new Rgb(.190f, .258f, .322f, Mat.Planks), Frame = false, Thick = .06f, Courses = 5 },
            new Style { Roof = new Rgb(.430f, .365f, .275f, Mat.Cloth), Wall = new Rgb(0xB48A5C, Mat.Planks), Gable = new Rgb(0xDCC59A, Mat.Cloth), Timber = new Rgb(0x7A4B2E, Mat.Planks), Shutter = new Rgb(.480f, .292f, .118f, Mat.Planks), Frame = true, Thick = .06f, Courses = 2 },
            new Style { Roof = new Rgb(.300f, .312f, .276f, Mat.Shingle), Wall = new Rgb(.440f, .425f, .385f, Mat.Planks), Gable = new Rgb(.390f, .374f, .334f, Mat.Planks), Timber = new Rgb(.500f, .470f, .410f, Mat.Planks), Shutter = new Rgb(.128f, .226f, .284f, Mat.Planks), Frame = true, Thick = .06f, Courses = 5 },
            new Style { Roof = new Rgb(.385f, .180f, .108f, Mat.Tile), Wall = new Rgb(0xEBC98E, Mat.Plaster), Gable = new Rgb(0xEBC98E, Mat.Plaster), Timber = new Rgb(0x8A5A3A, Mat.Planks), Shutter = new Rgb(.132f, .300f, .322f, Mat.Planks), Frame = false, Thick = .07f, Courses = 4 },
            new Style { Roof = new Rgb(.196f, .166f, .102f, Mat.Shingle), Wall = new Rgb(0x7E5B3E, Mat.Planks), Gable = new Rgb(0x8E6A48, Mat.Planks), Timber = new Rgb(0x5A412E, Mat.Planks), Shutter = new Rgb(.390f, .254f, .120f, Mat.Planks), Frame = true, Thick = .09f, Courses = 4 },
            new Style { Manner = Manner.Frankish, Roof = new Rgb(.292f, .140f, .100f, Mat.Tile), Wall = new Rgb(0xD9CBA8, Mat.Hewn), Gable = new Rgb(0xD6C8A6, Mat.Hewn), Timber = new Rgb(0x6B4A34, Mat.Planks), Shutter = new Rgb(.118f, .212f, .350f, Mat.Planks), Frame = false, Thick = .05f, Courses = 6, Body = new Rgb(0xD2C5A4, Mat.Masonry) },
            new Style { Manner = Manner.Stave, Roof = new Rgb(.262f, .216f, .164f, Mat.Planks), Wall = new Rgb(0x8F6A49, Mat.Planks), Gable = new Rgb(0xA0764E, Mat.Planks), Timber = new Rgb(0x5F4432, Mat.Planks), Shutter = new Rgb(.420f, .130f, .084f, Mat.Planks), Frame = true, Thick = .06f, Courses = 5, Body = new Rgb(0x86634A, Mat.Planks) },
            new Style { Manner = Manner.Ottoman, Roof = new Rgb(0x93A0A8, Mat.Plaster), Wall = new Rgb(0xDCCDAF, Mat.Hewn), Gable = new Rgb(0xE6DAC2, Mat.Plaster), Timber = new Rgb(0x6E4030, Mat.Planks), Shutter = new Rgb(.092f, .292f, .304f, Mat.Planks), Frame = false, Thick = .05f, Courses = 5, Body = new Rgb(0xDACBAA, Mat.Masonry), Tile = new Rgb(.430f, .215f, .130f, Mat.Tile) },
        };
        public static Style Of(int faction) => styles[faction % styles.Length];
        static V3 P(float x, float y, float z) => new V3(x, y, z);

        // ------------------------------------------------------------ Gebäudeteile
        /// <summary>Satteldach, First entlang Z, Traufe auf Höhe y; Bauweise und Deckung bestimmt der Stil.</summary>
        public static void Roof(MeshData b, Style s, float w, float d, float y, float h, float over = .2f)
        {
            if (s.Manner != Manner.Plain) { if (s.Manner == Manner.Frankish) Glazed(b, s, w, d, y, h, over); else if (s.Manner == Manner.Stave) Keel(b, s, w, d, y, h, over); else Domes(b, s, w, d, y, h, over); return; }
            if (s.Roof.M == Mat.Thatch) { Reed(b, s, w, d, y, h, over); return; }
            if (s.Roof.M == Mat.Cloth) Felted(b, s, w, d, y, h, over); else Laid(b, s, w, d, y, h, over);
        }
        /// <summary>Wände mit Sockel, Fachwerk und Giebeln; Ursprung Mitte Boden, First entlang Z.</summary>
        public static void Walls(MeshData b, Style s, float w, float d, float h, float rh, int seed, float y0 = 0)
        {
            if (s.Manner != Manner.Plain) { if (s.Manner == Manner.Frankish) Limestone(b, s, w, d, h, rh, seed, y0); else if (s.Manner == Manner.Stave) Staves(b, s, w, d, h, rh, seed, y0); else Coursed(b, s, w, d, h, rh, seed, y0); return; }
            Footing(b, w + .1f, d + .1f, .16f, seed, y0);
            b.At(0, y0 + .1f, 0).Box(w, h - .1f, d, s.Wall); b.At(0, 0, 0); float y = y0 + h;
            foreach (int sz in new[] { -1, 1 })
            {
                float z = sz * d / 2; b.Triangle(P(-w / 2, y, z), P(w / 2, y, z), P(0, y + rh, z), P(0, y, 0), s.Gable);
                b.Beam(P(-w / 2, y, z), P(w / 2, y, z), .09f, .1f, s.Timber); b.Beam(P(0, y, z), P(0, y + rh * .93f, z), .08f, .07f, s.Timber);
                if (rh > .55f) { b.Beam(P(-w * .25f, y + rh * .48f, z), P(w * .25f, y + rh * .48f, z), .07f, .07f, s.Timber); foreach (int q in new[] { -1, 1 }) b.Beam(P(q * w * .3f, y, z), P(0, y + rh * .48f, z), .06f, .055f, s.Timber); }
            }
            foreach (int sx in new[] { -1, 1 }) { b.Beam(P(sx * w / 2, y, -d / 2), P(sx * w / 2, y, d / 2), .09f, .1f, s.Timber); foreach (int sz in new[] { -1, 1 }) if (s.Frame) b.Beam(P(sx * w / 2, y0 + .1f, sz * d / 2), P(sx * w / 2, y, sz * d / 2), .11f, .11f, s.Timber); else Quoins(b, sx * w / 2, y0 + .1f, sz * d / 2, h - .12f, seed + sx * 2 + sz); }
            if (!s.Frame) return;
            foreach (int k in new[] { -1, 1 })
            {
                Studs(b, s, P(k * w / 2, y0 + .16f, -d / 2), P(k * w / 2, y0 + .16f, d / 2), h - .16f); Studs(b, s, P(-w / 2, y0 + .16f, k * d / 2), P(w / 2, y0 + .16f, k * d / 2), h - .16f);
            }
        }
        /// <summary>Ständer, Riegel und Streben entlang einer Wand.</summary>
        static void Studs(MeshData b, Style s, V3 p, V3 q, float h)
        {
            float len = (q - p).Length(); int n = Math.Max(2, (int)MathF.Round(len / .62f)); var up = P(0, h, 0);
            b.Beam(p + P(0, .03f, 0), q + P(0, .03f, 0), .075f, .08f, s.Timber); b.Beam(p + up * .56f, q + up * .56f, .06f, .055f, s.Timber);
            for (int i = 1; i < n; i++) { var a = V3.Mix(p, q, i / (float)n); b.Beam(a, a + up, .065f, .065f, s.Timber); }
            var c = V3.Mix(p, q, 1f / n); b.Beam(p + up * .06f, c + up * .54f, .05f, .05f, s.Timber); c = V3.Mix(p, q, 1 - 1f / n); b.Beam(q + up * .06f, c + up * .54f, .05f, .05f, s.Timber);
        }
        public static void Quoins(MeshData b, float x, float y, float z, float h, int seed, Rgb? stone = null)
        { int n = Math.Max(3, (int)(h / .17f)); for (int i = 0; i < n; i++) b.At(x, y + i * h / n, z, i % 2 * 90).Block(.24f, h / n * .97f, .15f, (stone ?? Rock) * 1.08f, seed * 31 + i, .08f); b.At(0, 0, 0); }
        /// <summary>Sockel aus einzelnen Feldsteinen.</summary>
        public static void Footing(MeshData b, float w, float d, float h, int seed, float y = 0)
        {
            b.At(0, y - .1f, 0).Box(w - .06f, h + .06f, d - .06f, Rock * .7f); int k = 0;
            for (int side = 0; side < 4; side++)
            {
                float len = side % 2 == 0 ? w : d, off = side % 2 == 0 ? d / 2 : w / 2; int n = Math.Max(2, (int)(len / .27f)); float a = side * 90 * MathF.PI / 180;
                for (int i = 0; i < n; i++, k++) { float t = -len / 2 + (i + .5f) * len / n, hh = h * (.85f + .35f * MeshData.Hash(seed, k)); float lx = t, lz = off - .04f; b.At(lx * MathF.Cos(a) + lz * MathF.Sin(a), y - .06f, -lx * MathF.Sin(a) + lz * MathF.Cos(a), side * 90).Block(len / n * .98f, hh + .06f, .16f, Rock, seed * 17 + k, .1f); }
            }
            b.At(0, 0, 0);
        }
        /// <summary>Fenster in einer Wand; yaw = Blickrichtung nach außen.</summary>
        public static void Window(MeshData b, Style s, float x, float y, float z, float yaw, float w = .26f, float h = .32f, bool shutters = true, bool flowers = false)
        {
            if (s.Manner != Manner.Plain) { FolkWindow(b, s, x, y, z, yaw, w, h, shutters, flowers); return; }
            float a = yaw * MathF.PI / 180, c = MathF.Cos(a), q = MathF.Sin(a); MeshData L(float lx, float ly, float lz) => b.At(x + lx * c + lz * q, y + ly, z - lx * q + lz * c, yaw);
            L(0, 0, .0f).Box(w, h, .05f, Glazing); L(0, 0, .02f).Box(.025f, h, .04f, s.Timber); L(0, h * .5f, .02f).Box(w, .025f, .04f, s.Timber);
            L(-w / 2, -.02f, .02f).Box(.045f, h + .05f, .08f, s.Timber); L(w / 2, -.02f, .02f).Box(.045f, h + .05f, .08f, s.Timber); L(0, h, .02f).Box(w + .08f, .05f, .09f, s.Timber); L(0, -.045f, .035f).Box(w + .12f, .045f, .12f, s.Timber);
            if (shutters) foreach (int k in new[] { -1, 1 }) { Boards(b, L, k * (w * .78f + .03f), 0, .03f, w * .46f, h, .026f, 3, s.Shutter, (int)(x * 17 + z * 5) + k); L(k * (w * .78f + .03f), h * .2f, .04f).Box(w * .46f, .025f, .03f, s.Timber); L(k * (w * .78f + .03f), h * .75f, .04f).Box(w * .46f, .025f, .03f, s.Timber); }
            if (flowers) { L(0, -.09f, .09f).Box(w + .04f, .08f, .09f, DarkWood); Posy(b, L, w, (int)(x * 13 + z * 7)); }
            b.At(0, 0, 0);
        }
        public static void Door(MeshData b, Style s, float x, float y, float z, float yaw, float w = .4f, float h = .62f)
        {
            if (s.Manner != Manner.Plain) { FolkDoor(b, s, x, y, z, yaw, w, h); return; }
            float a = yaw * MathF.PI / 180, c = MathF.Cos(a), q = MathF.Sin(a); MeshData L(float lx, float ly, float lz) => b.At(x + lx * c + lz * q, y + ly, z - lx * q + lz * c, yaw);
            L(0, 0, .0f).Box(w, h, .06f, DarkWood * 1.15f); Boards(b, L, 0, .01f, .03f, w, h - .02f, .04f, Math.Max(3, (int)(w / .095f)), Wood * .92f, (int)(x * 19 + z * 7));
            foreach (float yy in new[] { .2f, .72f }) L(-.02f, h * yy, .055f).Box(w * .8f, .035f, .02f, Iron * .55f); L(w * .3f, h * .45f, .07f).Blob(.022f, .022f, .022f, Brass, 1, 0, 6);
            foreach (int k in new[] { -1, 1 }) L(k * (w / 2 + .03f), 0, .02f).Box(.075f, h + .04f, .1f, s.Timber); L(0, h + .02f, .02f).Box(w + .2f, .08f, .12f, s.Timber); L(0, -.08f, .12f).Block(w + .2f, .12f, .26f, Rock, 7, .06f); b.At(0, 0, 0);
        }
        public static void Chimney(MeshData b, float x, float y, float z, float h, float w = .24f)
        {
            int n = Math.Max(2, (int)(h / .16f)); for (int i = 0; i < n; i++) b.At(x, y + i * h / n, z, i * 90).Block(w * (1.02f - .1f * i / n), h / n, w * (1.02f - .1f * i / n), Stone.As(Mat.Rock) * .92f, i + 3, .07f);
            b.At(x, y + h, z).Block(w * 1.25f, .06f, w * 1.25f, Rock * .8f, 5, .05f); b.At(x, y + h + .05f, z).Cone(w * .28f, w * .24f, .12f, 8, new Rgb(0x8A4E38, Mat.Plaster)); b.At(0, 0, 0);
        }
        public static void Banner(MeshData b, float x, float y, float z, Rgb c, float h)
        {
            b.At(0, 0, 0).Limb(P(x, y, z), P(x, y + h, z), .03f, .022f, DarkWood, 6); b.At(x, y + h, z).Blob(.04f, .05f, .04f, Brass, 1, 0, 7); b.At(0, 0, 0).Beam(P(x - .03f, y + h - .06f, z), P(x + .1f, y + h - .06f, z), .025f, .025f, DarkWood);
            b.FlagCloth(P(x + .02f, y + h - .24f, z), .56f, .34f, c, Rgb.Mix(c, new Rgb(0xFFFFFF), .6f)); if (y < .1f) for (int i = 0; i < 4; i++) { float a = i * 1.57f; b.At(x + MathF.Cos(a) * .09f, -.03f, z + MathF.Sin(a) * .09f, i * 40).Block(.13f, .1f, .12f, Rock, i + 60, .2f); } b.At(0, 0, 0);
        }
        /// <summary>Hängendes Wappentuch an einer Wand.</summary>
        public static void Drape(MeshData b, float x, float top, float z, Rgb c, float h = .8f)
        { b.At(0, 0, 0).Beam(P(x - .17f, top + .02f, z + .03f), P(x + .17f, top + .02f, z + .03f), .03f, .03f, DarkWood); b.FlagCloth(P(x, top, z + .04f), h, .28f, c, Rgb.Mix(c, new Rgb(0xFFF6E0), .7f), true); }

        // ------------------------------------------------------------ Gegenstände
        public static void Barrel(MeshData b, float x, float y, float z, float r = .13f, float h = .3f, bool open = false)
        {
            // Dauben mit hellem Bauch und dunklen Fugen, oben ein eingelassener Boden aus Brettern, an den Enden Bünde aus Weidenreifen
            int seed = (int)(MathF.Abs(x * 97 + z * 61 + y * 31)); float R(int i, int j) => MeshData.Hash(seed + i, j + 640); const int Staves = 13; b.At(x, y, z); float Wide(float u) => r * (.815f + .185f * MathF.Sqrt(MathF.Max(0, 1 - (2 * u - 1) * (2 * u - 1) * .98f)));
            for (int i = 0; i < Staves; i++)
            {
                float a0 = i * MathF.Tau / Staves, wide = MathF.Tau / Staves, high = h * (1 + .012f * (R(i, 1) - .5f)); var c = new Rgb(.262f, .176f, .102f, Mat.Timber) * (.74f + .46f * R(i, 0));
                b.Shell(4, 2, (u, v) => { float q = Wide(u) * (1 + .018f * (1 - (2 * v - 1) * (2 * v - 1))), a = a0 + wide * v; return P(MathF.Cos(a) * q, u * high, MathF.Sin(a) * q); }, (u, v) => c * (MathF.Abs(v - .5f) > .4f ? .42f : 1));
            }
            b.Lathe(Staves, new Rgb(.215f, .148f, .088f, Mat.Timber), 1, 1, (r * .815f, h), (r * .72f, h), (r * .72f, h * .93f)); float lid = r * .73f; if (!open) for (int i = 0; i < 4; i++) { float u0 = -lid + i * lid / 2, u1 = u0 + lid / 2, l0 = MathF.Sqrt(MathF.Max(0, lid * lid - u0 * u0)), l1 = MathF.Sqrt(MathF.Max(0, lid * lid - u1 * u1)); var c = new Rgb(.275f, .192f, .114f, Mat.Timber) * (.78f + .40f * R(i, 2)); b.Shell(2, 1, (u, v) => { float l = MathF.Max(i is 0 or 3 ? lid * .35f : 0, l0 + (l1 - l0) * v); return P(u0 + (u1 - u0) * v, h * .935f, l * (2 * u - 1)); }, (u, v) => c); }
            foreach (float k in new[] { .055f, .125f, .195f, .755f, .825f, .895f }) { float q = Wide(k + .035f) * 1.012f, t = r * .040f, d = h * .030f; b.At(x, y + h * k, z).Lathe(Staves, new Rgb(.300f, .222f, .130f, Mat.Bark) * (.80f + .34f * R((int)(k * 100), 3)), 1, 1, (q * .92f, 0), (q + t, d * .5f), (q + t, d * 1.5f), (q * .92f, d * 2)); }
            if (open) for (int i = 0; i < 17; i++) { float a = i * 2.39996f, q = r * .60f * MathF.Sqrt((i + .4f) / 17), v = MeshData.Hash(i, (int)(x * 40)); b.At(x + MathF.Cos(a) * q, y + h * .97f + .020f * (1 - i / 17f) + .008f * v, z + MathF.Sin(a) * q, i * 70, 20 * v).Lathe(7, Rgb.Mix(new Rgb(.40f, .055f, .035f), new Rgb(.52f, .36f, .09f), v * v), 1, 1, (0, -.016f), (.019f, -.008f), (.022f, .004f), (.016f, .016f), (.005f, .013f)); } b.At(0, 0, 0);
        }
        /// <summary>Kiste: Bretter ringsum auf Eckleisten genagelt, Deckel mit Querleisten.</summary>
        public static void Crate(MeshData b, float x, float y, float z, float w, float yaw = 0)
        {
            var pale = new Rgb(.300f, .222f, .140f, Mat.Timber); int seed = (int)(x * 977 + z * 463) & 1023; float R(int i) => MeshData.Hash(seed, i + 410); pale *= .82f + .30f * R(0); float e = w / 2, h = w * .90f, t = w * .055f; b.Group(x, y, z, yaw); b.At(0, .003f, 0).Box(w - t * 2.2f, h - t * .6f, w - t * 2.2f, new Rgb(.045f, .034f, .025f)); if (MeshData.Coarse) { b.At(0, 0, 0).Box(w, h, w, pale); b.Group(); return; }
            for (int s = 0; s < 4; s++)
            {
                b.At(0, 0, 0, s * 90); for (int i = 0; i < 4; i++) { float c = h * (i + .5f) / 4; b.Beam(P(-e + (s % 2) * t, c, e - t / 2), P(e - (s % 2) * t, c, e - t / 2), t, h / 4 * .93f, pale * (.80f + .36f * R(s * 4 + i + 1))); } foreach (int q in new[] { -1, 1 }) { b.Beam(P(q * (e - w * .085f), 0, e + t * .45f), P(q * (e - w * .085f), h, e + t * .45f), w * .125f, t * .9f, pale * (.70f + .16f * R(s + 20))); foreach (float k in new[] { .13f, .37f, .63f, .87f }) b.At(0, 0, 0, s * 90).Shake(new[] { P(q * (e - w * .085f) - w * .014f, h * k, e + t * .93f), P(q * (e - w * .085f), h * k + w * .014f, e + t * .93f), P(q * (e - w * .085f) + w * .014f, h * k, e + t * .93f), P(q * (e - w * .085f), h * k - w * .014f, e + t * .93f) }, new[] { (0f, 0f), (.01f, 0f), (.01f, .01f), (0f, .01f) }, P(0, 0, 1), new Rgb(.060f, .052f, .046f), 0); }
            }
            b.At(0, 0, 0); for (int i = 0; i < 4; i++) { float c = -e + w * (i + .5f) / 4; b.Beam(P(-e - t * .4f, h + t * .4f, c), P(e + t * .4f, h + t * .4f, c), w / 4 * .94f, t * .9f, pale * (.88f + .34f * R(i + 30))); } foreach (int q in new[] { -1, 1 }) b.Beam(P(q * w * .30f, h + t * 1.2f, -e), P(q * w * .30f, h + t * 1.2f, e), w * .11f, t * .8f, pale * .80f); b.Group();
        }
        /// <summary>Sack: zugebunden mit Strick und Rüsche oder, wenn etwas darin zu sehen sein soll, offen mit umgeschlagenem Rand.</summary>
        public static void Sack(MeshData b, float x, float y, float z, float s = .14f, int seed = 1, Rgb? fill = null)
        {
            var c = new Rgb(.45f, .375f, .255f, Mat.Cloth) * (.84f + .26f * MeshData.Hash(seed, 3)); float yaw = seed * 50; b.At(x, y, z, yaw, seed % 3 * 3 - 3);
            if (fill is Rgb f)
            {
                b.Lathe(11, c, 1.04f, .9f, (0, 0), (s * .78f, 0), (s * 1.02f, s * .26f), (s * 1.0f, s * .8f), (s * .84f, s * 1.16f), (s * .96f, s * 1.24f), (s * .94f, s * 1.38f), (s * .8f, s * 1.4f), (s * .72f, s * 1.22f)); b.At(x, y + s * 1.24f, z, yaw).Blob(s * .76f, s * .3f, s * .68f, f, seed, .12f, 9);
            }
            else
            {
                // Prall gefüllt, unten breit gesackt, oben mit einem Strick gerafft; der Zipfel darüber steht auf
                (float t, float r, float y)[] cut = { (0, 0, .015f), (.10f, .74f, 0), (.22f, 1.00f, .16f), (.38f, 1.05f, .46f), (.54f, .97f, .82f), (.68f, .74f, 1.10f), (.78f, .40f, 1.28f), (.84f, .20f, 1.36f), (.90f, .24f, 1.46f), (1, .40f, 1.66f) };
                V3 Skin2(float u, float t)
                {
                    int i = 0; while (i < cut.Length - 2 && t > cut[i + 1].t) i++; float k = (t - cut[i].t) / (cut[i + 1].t - cut[i].t), r = cut[i].r + (cut[i + 1].r - cut[i].r) * k, high = cut[i].y + (cut[i + 1].y - cut[i].y) * k, a = u * 6.28318f, pleat = Math.Clamp((t - .46f) / .32f, 0, 1);
                    r *= 1 + .05f * MathF.Sin(a * 2 + seed) + .10f * pleat * MathF.Sin(a * 7 + seed * 2) * (.6f + .4f * MathF.Sin(a * 3 + seed)); return P(MathF.Cos(a) * r * s * 1.06f, (high + (t > .92f ? .10f * MathF.Sin(a * 2 + seed) : 0)) * s, MathF.Sin(a) * r * s * .90f);
                }
                b.Hull(MeshData.Coarse ? 10 : 18, 13, Skin2, (u, t) => c * ((t < .2f ? .72f : 1) * (1 - .20f * Math.Clamp((t - .46f) / .32f, 0, 1) * (.5f - .5f * MathF.Sin(u * 43.98f + seed * 2))))); b.Lathe(8, Leather * .8f, 1.1f, .95f, (s * .17f, s * 1.33f), (s * .25f, s * 1.35f), (s * .25f, s * 1.41f), (s * .17f, s * 1.43f));
            }
            b.At(0, 0, 0);
        }
        /// <summary>Holzstapel, Stämme entlang Z.</summary>
        public static void Logs(MeshData b, float x, float y, float z, int rows, float len, float r = .07f)
        {
            for (int i = 0; i < rows; i++) for (int j = 0; j < rows - i; j++) { float X = x + (j - (rows - i - 1) / 2f) * r * 2.05f, Y = y + r + i * r * 1.75f, k = .05f * (MeshData.Hash(i, j) - .5f); b.At(0, 0, 0).Limb(P(X, Y, z - len / 2 + k), P(X, Y, z + len / 2 + k), r, r * .93f, new Rgb(0x7A5A40, Mat.Bark), 8); foreach (int s in new[] { -1, 1 }) b.At(X, Y, z + s * (len / 2 + r * .3f) + k, 0, 90 * s).Cone(r * .86f, r * .8f, .03f, 9, new Rgb(0xD8B27C, Mat.Planks)); }
            b.At(0, 0, 0);
        }
        public static void Fence(MeshData b, V3 p, V3 q, Rgb c, float h = .42f)
        {
            float len = (q - p).Length(); int n = Math.Max(1, (int)MathF.Round(len / .5f)); b.At(0, 0, 0);
            for (int i = 0; i <= n; i++) { var a = V3.Mix(p, q, i / (float)n); b.Limb(a - P(0, .1f, 0), a + P(0, h * (.95f + .12f * MeshData.Hash(i, (int)(p.X * 10))), 0), .038f, .03f, c, 6); }
            for (int i = 0; i < n; i++) { V3 a = V3.Mix(p, q, i / (float)n), d = V3.Mix(p, q, (i + 1f) / n); foreach (float k in new[] { .4f, .78f }) b.Beam(a + P(0, h * (k + .03f * (i % 2)), 0), d + P(0, h * (k + .04f * ((i + 1) % 2)), 0), .03f, .055f, c * 1.08f); }
        }
        /// <summary>Speichenrad, Achse entlang X, Mitte bei x, y, z: Felgenkranz mit Eisenreifen, verjüngte Speichen, gedrechselte Nabe mit Ringen.</summary>
        public static void Wheel(MeshData b, float x, float y, float z, float r, float w = .07f)
        {
            int n = MeshData.Coarse ? 24 : 28, spokes = r < .16f ? 6 : r < .27f ? 8 : 10; float h = w * .5f, tyre = MathF.Min(.013f, r * .055f), ra = r - tyre, ri = r * .795f; Rgb iron = Iron * .52f, rim = (DarkWood * 1.12f).As(Mat.Timber), hub = (DarkWood * .95f).As(Mat.Timber);
            b.At(x, y, z); void Ring(float r0, float x0, float r1, float x1, Rgb c) => b.Shell(n, 1, (u, v) => { float a = u * MathF.PI * 2, q = r0 + (r1 - r0) * v; return P(x0 + (x1 - x0) * v, MathF.Cos(a) * q, MathF.Sin(a) * q); }, (u, v) => c);
            Ring(ra, -h * 1.05f, r, -h * 1.02f, iron); Ring(r, -h * 1.02f, r, h * 1.02f, iron); Ring(r, h * 1.02f, ra, h * 1.05f, iron); Ring(ra, h, ri, h * .92f, rim); Ring(ri, h * .92f, ri, -h * .92f, rim * .8f); Ring(ri, -h * .92f, ra, -h, rim);
            for (int i = 0; i < spokes; i++) { float a = (i + .25f) * MathF.PI * 2 / spokes, c = MathF.Cos(a), s = MathF.Sin(a); b.Limb(P(0, c * r * .13f, s * r * .13f), P(0, c * ri * 1.02f, s * ri * 1.02f), MathF.Min(r * .062f, h * .72f), MathF.Min(r * .046f, h * .6f), Wood * (.94f + .12f * MeshData.Hash(i, 57)), 6); }
            b.Spun(P(0, 0, 0), P(1, 0, 0), 12, (-w * .84f, 0, hub * .7f), (-w * .84f, r * .135f, hub), (-w * .82f, r * .160f, iron), (-w * .62f, r * .172f, iron), (-w * .60f, r * .178f, hub), (-w * .2f, r * .215f, hub), (w * .2f, r * .215f, hub), (w * .60f, r * .178f, hub), (w * .62f, r * .172f, iron), (w * .82f, r * .160f, iron), (w * .84f, r * .135f, hub), (w * .84f, 0, hub * .7f)); b.At(0, 0, 0);
        }
        /// <summary>Glut in einer Schale oder Esse: verkohlte Scheite und Kohlen, zwischen denen es rot und orange leuchtet.</summary>
        public static void Coals(MeshData b, float x, float y, float z, float rx, float rz, int n, int seed)
        {
            float R(int i, int j) => MeshData.Hash(seed * 23 + i, j + 630); for (int i = 0; i < n; i++)
            {
                float a = i * 2.39996f + seed, q = MathF.Sqrt((i + .5f) / n), s = .030f + .018f * R(i, 1); bool dead = i % 4 == 0; int from = b.Col.Count; b.At(x + MathF.Cos(a) * rx * q, y + .020f * (1 - q) + .012f * R(i, 2), z + MathF.Sin(a) * rz * q, 360 * R(i, 3)).Block(s * 1.25f, s * .8f, s, dead ? new Rgb(.050f, .040f, .036f, Mat.Rock) : new Rgb(1, 1, 1, Mat.Glow), seed + i, .3f);
                // Jede Kohle ist an einer Ecke weiß- bis gelbglühend, an der anderen schon schwarz
                if (!dead) for (int k = from; k < b.Col.Count; k++) { var o = b.Pos[k]; float g = MeshData.Hash((int)MathF.Round(o.X * 260), (int)MathF.Round(o.Z * 260 + o.Y * 610)); b.Col[k] = (g < .45f ? Rgb.Mix(new Rgb(.055f, .010f, .004f), new Rgb(.90f, .150f, .014f), g / .45f) : Rgb.Mix(new Rgb(.90f, .150f, .014f), new Rgb(1, .52f, .10f), (g - .45f) / .55f)).As(Mat.Glow); }
            }
            b.At(0, 0, 0);
        }
        /// <summary>Flamme aus drei Zungen für Fackeln, die sich mit einer Figur bewegen: unten gelb, an den Spitzen rot.</summary>
        public static void Lick(MeshData b, float x, float y, float z, V3 up, float r, float h)
        {
            Rgb G(float a, float c, float d) => new Rgb(a, c, d, Mat.Glow); for (int i = 0; i < (MeshData.Coarse ? 1 : 3); i++) { float a = i * 2.09f + .5f, k = i == 0 ? 1 : .66f, o = i == 0 ? 0 : r * .5f; var out_ = P(MathF.Cos(a), 0, MathF.Sin(a)); if (MathF.Abs(up.Y) < .7f) out_ = P(MathF.Cos(a), MathF.Sin(a), 0); b.At(0, 0, 0).Spun(P(x, y, z) + out_ * o, up + out_ * (i == 0 ? .10f : .24f), 7, (0, r * .45f * k, G(1f, .56f, .13f)), (h * .20f * k, r * .92f * k, G(1f, .50f, .09f)), (h * .46f * k, r * .68f * k, G(1f, .32f, .045f)), (h * .74f * k, r * .32f * k, G(.90f, .17f, .020f)), (h * k, 0, G(.55f, .06f, .010f))); }
        }
        public static void Torch(MeshData b, float x, float y, float z) { b.At(0, 0, 0).Limb(P(x, y, z), P(x, y + .5f, z), .02f, .026f, DarkWood, 6); b.At(x, y + .47f, z).Cone(.035f, .06f, .07f, 7, Iron * .5f); b.At(x, y + .535f, z).Blob(.044f, .020f, .044f, new Rgb(.62f, .13f, .016f, Mat.Glow), 2, .2f, 7); b.At(0, 0, 0); b.Flame(x, y + .53f, z, .150f, .270f); }
        public static void Paving(MeshData b, float x0, float z0, float x1, float z1, int seed, float size = .34f)
        {
            int nx = Math.Max(1, (int)MathF.Round((x1 - x0) / size)), nz = Math.Max(1, (int)MathF.Round((z1 - z0) / size)); float dx = (x1 - x0) / nx, dz = (z1 - z0) / nz;
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { int k = seed * 101 + i * 17 + j; float o = (j % 2) * dx * .3f; b.At(MathF.Min(x1 - dx * .4f, x0 + (i + .5f) * dx + o), -.05f, z0 + (j + .5f) * dz, (MeshData.Hash(k, 1) - .5f) * 10).Block(dx * .95f, .1f + .025f * MeshData.Hash(k, 2), dz * .94f, Rock * (.92f + .16f * MeshData.Hash(k, 3)), k, .08f); }
            b.At(0, 0, 0);
        }
        public static void Shield(MeshData b, float x, float y, float z, float r, Rgb c, int pattern = -1, Rgb? mark = null, Rgb? rim = null)
        {
            bool fine = !MeshData.Coarse; if (c.M == Mat.Planks || c.M == Mat.Plain) c = c.As(Mat.Leather) * 1.02f; var ink = (mark ?? c * .42f).As(c.M); float High(float q) => .006f + r * .17f * (1 - q * q);
            Rgb Paint(int i, int k) => k == 5 && pattern < 0 ? ink : pattern switch { 0 => (i / 8) % 2 == 0 ? ink : c, 1 => i / 4 % 2 == 0 ? ink : c, 2 => k == 4 || k == 2 && i % 4 < 2 ? ink : c, 3 => (i + 2) % 8 < 4 ? ink : c, 4 => i / 2 % 2 == 0 ? ink : c, _ => c };
            b.At(x, y, z).Disc(r, 6, High, Paint, 4.6f, false, pattern == 1 ? 1.15f : 0); if (!fine) b.Disc(r, 3, q => High(q) - .009f, (i, k) => Kit.Wood * .8f, 4.6f, true);
            // Rand aus genähter Rohhaut, Buckel mit Flansch und Nägeln, hinten die Griffleiste
            var hide = rim ?? new Rgb(0x8E7352, Mat.Leather); b.At(x, y, z, 0, 90).Lathe(32, hide, 1, 1, (r * .955f, -.0045f), (r * 1.005f, -.0062f), (r * 1.026f, .0015f), (r * 1.005f, .0092f), (r * .950f, .0105f + r * .010f));
            b.At(x, y, z + High(0) - .002f - r * .012f, 0, 90).Lathe(18, Iron * .92f, 1, 1, (r * .315f, 0), (r * .315f, .0035f), (r * .215f, .0055f), (r * .200f, r * .075f), (r * .150f, r * .145f), (r * .070f, r * .180f), (0, r * .188f));
            if (fine) for (int i = 0; i < 6; i++) { float a = i * 1.0472f + .26f, q = r * .268f; b.At(x + MathF.Cos(a) * q, y + MathF.Sin(a) * q, z + High(.268f) + .004f).Blob(r * .024f, r * .024f, r * .016f, Iron * .7f, 0, 0, 6); }
            if (fine) for (int i = 0; i < 16; i++) { float a = i * .3927f, q = r * .905f; b.At(x + MathF.Cos(a) * q, y + MathF.Sin(a) * q, z + High(.905f)).Blob(r * .016f, r * .016f, r * .010f, Iron * .62f, 0, 0, 5); }
            b.At(0, 0, 0); if (fine)
            {
                // Rückseite: sieben Bretter, quer darüber die Griffleiste, von zwei Leisten gehalten
                const int boards = 7, rows = 6; for (int j = 0; j < boards; j++)
                {
                    float x0 = -r + 2 * r * j / boards - .003f, x1 = -r + 2 * r * (j + 1) / boards + .003f, tone = .82f + .34f * MeshData.Hash(j, (int)(r * 900)); var g = new V3[rows + 1, 3]; float wide = r * 1.02f;
                    for (int i = 0; i <= rows; i++) for (int k = 0; k < 3; k++) { float px = Math.Clamp(x0 + (x1 - x0) * k / 2, -wide, wide), e = MathF.Sqrt(MathF.Max(0, wide * wide - px * px)), py = -e + 2 * e * i / rows, q = MathF.Min(1, MathF.Sqrt(px * px + py * py) / r); g[i, k] = P(x + px, y + py, z + High(q) - .0085f - .0010f * (j * 5 % 3)); }
                    b.Mantle(g, (i, k) => new Rgb(.245f, .172f, .108f, Mat.Timber) * tone, P(0, 0, -1), (i, k) => (i * r / 3 + j * .29f, k * .025f + j * .13f), .5f);
                }
                foreach (int s in new[] { -1, 1 }) { float yy = y + s * r * .56f, half = r * .66f; for (int i = 0; i < 4; i++) { float a = -half + half * .5f * i, c2 = a + half * .5f; float Z(float px) => z + High(MathF.Min(1, MathF.Sqrt(px * px + r * r * .31f) / r)) - .0125f; b.Beam(P(x + a, yy, Z(a)), P(x + c2, yy, Z(c2)), r * .10f, .007f, Kit.Wood.As(Mat.Timber) * .72f); } }
            }
            b.Beam(P(x, y - r * .72f, z - .004f), P(x, y + r * .72f, z - .004f), r * .11f, .008f, Kit.Wood.As(Mat.Timber) * .78f);
        }
        /// <summary>Bogen samt Sehne und aufgelegtem Pfeil; Ebene YZ, Wölbung nach +Z.</summary>
        public static void Bow(MeshData a, float x, float y, float z, float r, Rgb wood)
        {
            const int n = 10; V3 Q(int i) { float t = (i / (float)n * 2 - 1) * 1.25f; return P(x, y + MathF.Sin(t) * r, z + (MathF.Cos(t) - .32f) * r * .62f - (i == 0 || i == n ? -.02f : 0)); }
            for (int i = 0; i < n; i++) { float k = 1 - MathF.Abs(i + .5f - n / 2f) / n; a.Limb(Q(i), Q(i + 1), .010f + .010f * k, .010f + .010f * k, wood, 5); }
            a.Limb(Q(n / 2 - 1), Q(n / 2 + 1), .024f, .024f, Leather, 6); a.Beam(Q(0), P(x, y, z - .05f), .006f, .006f, new Rgb(0xEDE6D0)); a.Beam(Q(n), P(x, y, z - .05f), .006f, .006f, new Rgb(0xEDE6D0)); Arrow(a, P(x + .015f, y, z - .06f), P(x + .015f, y, z + r * .75f));
        }
        /// <summary>Laterne ab der Unterkante y: Teller, Scheiben aus Horn zwischen Eisenstäben, Dach mit Rauchloch und Ring. Tags stehen die Scheiben matt, nachts leuchten sie.</summary>
        public static void Lamp(MeshData b, float x, float y, float z, float r, float h, Rgb frame, int n = 6)
        {
            if (MeshData.Coarse) { b.At(x, y, z).Cone(r, r, h * .7f, n, Glazing); b.At(x, y + h * .7f, z).Cone(r * 1.3f, r * .2f, h * .3f, n, frame); b.At(0, 0, 0); return; }
            V3 Q(int i, float k, float at) { float a = (i + .5f) * MathF.PI * 2 / n; return P(MathF.Sin(a) * r * k, h * at, MathF.Cos(a) * r * k); }
            b.At(x, y, z).Lathe(n * 2, frame, 1, 1, (0, 0), (r * 1.22f, 0), (r * 1.26f, h * .025f), (r * 1.22f, h * .055f), (r * .98f, h * .085f), (0, h * .085f)); for (int i = 0; i < n; i++)
            {
                V3 c = Q(i, .94f, .08f), d = Q(i + 1, .94f, .08f), e = Q(i, .86f, .70f), f = Q(i + 1, .86f, .70f); var o = (c + d) * .5f; o.Y = 0; b.Shake(c, d, f, e, o.Normalized(), o.Normalized(), Glazing, (0, 0), (.02f, 0), (.02f, .05f), (0, .05f), i * .07f);
                b.Limb(Q(i, 1, .06f), Q(i, .92f, .72f), r * .085f, r * .075f, frame, 5); b.Limb(Q(i, .975f, .40f), Q(i + 1, .975f, .40f), r * .045f, r * .045f, frame, 4);
            }
            b.Lathe(n * 2, frame, 1, 1, (0, h * .69f), (r * 1.10f, h * .69f), (r * 1.20f, h * .715f), (r * .72f, h * .83f), (r * .44f, h * .885f), (r * .44f, h * .94f), (r * .58f, h * .95f), (r * .20f, h * 1.0f), (0, h * 1.005f));
            var ring = new (V3 p, float a, float b)[9]; for (int i = 0; i < 9; i++) { float a = i * MathF.PI / 4; ring[i] = (P(MathF.Sin(a) * r * .30f, h * 1.0f + r * .30f - MathF.Cos(a) * r * .30f, 0), r * .055f, r * .055f); } b.Tube(frame, 5, ring); b.At(0, 0, 0);
        }
        /// <summary>Pfeil mit Spitze und drei Federn; fat macht ihn für den Flug kräftiger.</summary>
        public static void Arrow(MeshData a, V3 p, V3 q, float fat = 1)
        {
            a.Limb(p, q, .0034f * fat, .0032f * fat, Wood * 1.2f, 5); var d = (q - p).Normalized(); a.Limb(q - d * .004f, q + d * .014f, .0048f * fat, .0085f * fat, Iron, 5); a.Limb(q + d * .014f, q + d * .044f, .0085f * fat, .0006f, Iron * 1.15f, 5);
            var u = V3.Cross(d, MathF.Abs(d.Y) > .9f ? P(1, 0, 0) : P(0, 1, 0)).Normalized(); var w = V3.Cross(d, u); for (int i = 0; i < 3; i++) { float k = i * 2.094f; var o = (u * MathF.Cos(k) + w * MathF.Sin(k)) * (.0072f * fat); a.Beam(p + d * .006f + o, p + d * .062f + o * .75f, .0012f, .0118f * fat, i == 0 ? new Rgb(0xB8A68A, Mat.Cloth) : new Rgb(0xE6DFCE, Mat.Cloth)); }
        }
        public static void Spear(MeshData a, float y0, float y1, Rgb? pennon = null) { a.Limb(P(0, y0, 0), P(0, y1, 0), .017f, .015f, Wood, 6); a.At(0, y1, 0).Lathe(4, Iron * 1.1f, 1, .4f, (.016f, 0), (.045f, .07f), (.03f, .14f), (0, .24f)); if (pennon is Rgb c) a.At(0, 0, 0).FlagCloth(P(.01f, y1 - .1f, 0), .3f, .16f, c, Rgb.Mix(c, new Rgb(0xFFFFFF), .6f)); }
    }
}
