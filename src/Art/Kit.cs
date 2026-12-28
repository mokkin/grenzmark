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
            Rock = new Rgb(0xA8A294, Mat.Rock), Cloth = new Rgb(0xC2AE8A, Mat.Cloth), Leather = new Rgb(0x7A5236, Mat.Leather), Straw = new Rgb(0xDDBC5E, Mat.Straw), Dark = new Rgb(0x2A2523), Brass = new Rgb(0xD0A848, Mat.Metal), Rope = new Rgb(0xC0A878, Mat.Cloth), Glow = new Rgb(0xF6C46A, Mat.Glow);
        static readonly Style[] styles =
        {
            new Style { Roof = new Rgb(0xC09650, Mat.Thatch), Wall = new Rgb(0xE6D8B8, Mat.Plaster), Gable = new Rgb(0xE0D0AC, Mat.Plaster), Timber = new Rgb(0x6A4830, Mat.Planks), Shutter = new Rgb(0x7E8F4E, Mat.Planks), Frame = true, Thick = .13f, Courses = 3 },
            new Style { Roof = new Rgb(0x6B7886, Mat.Shingle), Wall = new Rgb(0xA9A79F, Mat.Masonry), Gable = new Rgb(0x7D5E45, Mat.Planks), Timber = new Rgb(0x4E3A2C, Mat.Planks), Shutter = new Rgb(0x4F6478, Mat.Planks), Frame = false, Thick = .06f, Courses = 5 },
            new Style { Roof = new Rgb(0xB0604A, Mat.Cloth), Wall = new Rgb(0xB48A5C, Mat.Planks), Gable = new Rgb(0xDCC59A, Mat.Cloth), Timber = new Rgb(0x7A4B2E, Mat.Planks), Shutter = new Rgb(0xC98A3C, Mat.Planks), Frame = true, Thick = .06f, Courses = 2 },
            new Style { Roof = new Rgb(0x66A08E, Mat.Shingle), Wall = new Rgb(0x9FAFB2, Mat.Planks), Gable = new Rgb(0x8FA2A8, Mat.Planks), Timber = new Rgb(0xE2DED0, Mat.Planks), Shutter = new Rgb(0x35596B, Mat.Planks), Frame = true, Thick = .06f, Courses = 5 },
            new Style { Roof = new Rgb(0xD8794A, Mat.Tile), Wall = new Rgb(0xEBC98E, Mat.Plaster), Gable = new Rgb(0xEBC98E, Mat.Plaster), Timber = new Rgb(0x8A5A3A, Mat.Planks), Shutter = new Rgb(0x3E7D86, Mat.Planks), Frame = false, Thick = .07f, Courses = 4 },
            new Style { Roof = new Rgb(0x6F8A42, Mat.Shingle), Wall = new Rgb(0x7E5B3E, Mat.Planks), Gable = new Rgb(0x8E6A48, Mat.Planks), Timber = new Rgb(0x4C3526, Mat.Bark), Shutter = new Rgb(0xA0713A, Mat.Planks), Frame = true, Thick = .09f, Courses = 4 },
            new Style { Manner = Manner.Frankish, Roof = new Rgb(0x86333A, Mat.Tile), Wall = new Rgb(0xD9CBA8, Mat.Hewn), Gable = new Rgb(0xD6C8A6, Mat.Hewn), Timber = new Rgb(0x6B4A34, Mat.Planks), Shutter = new Rgb(0x34588A, Mat.Planks), Frame = false, Thick = .05f, Courses = 6, Body = new Rgb(0xD2C5A4, Mat.Masonry) },
            new Style { Manner = Manner.Stave, Roof = new Rgb(0x7C6A58, Mat.Planks), Wall = new Rgb(0x8F6A49, Mat.Planks), Gable = new Rgb(0xA0764E, Mat.Planks), Timber = new Rgb(0x5F4432, Mat.Planks), Shutter = new Rgb(0xAE4430, Mat.Planks), Frame = true, Thick = .06f, Courses = 5, Body = new Rgb(0x86634A, Mat.Planks) },
            new Style { Manner = Manner.Ottoman, Roof = new Rgb(0x93A0A8, Mat.Plaster), Wall = new Rgb(0xDCCDAF, Mat.Hewn), Gable = new Rgb(0xE6DAC2, Mat.Plaster), Timber = new Rgb(0x6E4030, Mat.Planks), Shutter = new Rgb(0x2C8C94, Mat.Planks), Frame = false, Thick = .05f, Courses = 5, Body = new Rgb(0xDACBAA, Mat.Masonry), Tile = new Rgb(0xB5603F, Mat.Leather) },
        };
        public static Style Of(int faction) => styles[faction % styles.Length];
        static V3 P(float x, float y, float z) => new V3(x, y, z);

        // ------------------------------------------------------------ Gebäudeteile
        /// <summary>Satteldach, First entlang Z, Traufe auf Höhe y, mit Lagen, Ortgang, Sparrenköpfen und Firstbalken.</summary>
        public static void Roof(MeshData b, Style s, float w, float d, float y, float h, float over = .2f)
        {
            if (s.Manner != Manner.Plain) { if (s.Manner == Manner.Frankish) Glazed(b, s, w, d, y, h, over); else if (s.Manner == Manner.Stave) Keel(b, s, w, d, y, h, over); else Domes(b, s, w, d, y, h, over); return; }
            float slope = h / (w / 2), ex = w / 2 + over, ey = y - over * slope, z = d / 2 + over * .9f; var inside = P(0, y - 1, 0);
            foreach (int sx in new[] { -1, 1 })
            {
                b.Slab(P(sx * ex, ey, -z), P(0, y + h, -z), P(0, y + h, z), P(sx * ex, ey, z), .035f, inside, s.Timber * .8f, s.Timber * .8f);
                for (int i = 0; i < s.Courses; i++)
                {
                    // Jede Lage liegt etwas über der unteren, dadurch entstehen echte Schattenkanten
                    float a = i / (float)s.Courses, c = (i + 1.18f) / s.Courses; c = MathF.Min(1.0f, c); float la = .035f + s.Thick * .55f, lc = .035f; float zz = z + .015f * (i % 2);
                    float ax = sx * ex * (1 - a), cx = sx * ex * (1 - c), ay = ey + (y + h - ey) * a, cy = ey + (y + h - ey) * c;
                    b.Slab(P(ax, ay + la, -zz), P(cx, cy + lc, -zz), P(cx, cy + lc, zz), P(ax, ay + la, zz), s.Thick, inside, s.Roof * (.95f + .1f * MeshData.Hash(i, sx + 5)), s.Roof * .72f);
                }
                foreach (int sz in new[] { -1, 1 }) b.Beam(P(sx * (ex + .02f), ey + .01f, sz * (z + .02f)), P(-sx * .06f, y + h + .06f + s.Thick, sz * (z + .02f)), .05f, .12f, s.Timber);
                for (float q = -d / 2; q <= d / 2 + .01f; q += d / MathF.Max(3, MathF.Round(d / .42f))) b.Beam(P(sx * (w / 2 - .02f), y - .02f, q), P(sx * (ex + .03f), ey - .035f, q), .05f, .06f, s.Timber * .9f);
            }
            b.Limb(P(0, y + h + s.Thick + .05f, -z - .03f), P(0, y + h + s.Thick + .05f, z + .03f), .055f + s.Thick * .25f, .055f + s.Thick * .25f, s.Roof * .8f, 6);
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
            L(0, 0, .0f).Box(w, h, .05f, Glow); L(0, 0, .02f).Box(.025f, h, .04f, s.Timber); L(0, h * .5f, .02f).Box(w, .025f, .04f, s.Timber);
            L(-w / 2, -.02f, .02f).Box(.045f, h + .05f, .08f, s.Timber); L(w / 2, -.02f, .02f).Box(.045f, h + .05f, .08f, s.Timber); L(0, h, .02f).Box(w + .08f, .05f, .09f, s.Timber); L(0, -.045f, .035f).Box(w + .12f, .045f, .12f, s.Timber);
            if (shutters) foreach (int k in new[] { -1, 1 }) { L(k * (w * .78f + .03f), 0, .03f).Box(w * .46f, h, .03f, s.Shutter); L(k * (w * .78f + .03f), h * .2f, .04f).Box(w * .46f, .025f, .03f, s.Timber); L(k * (w * .78f + .03f), h * .75f, .04f).Box(w * .46f, .025f, .03f, s.Timber); }
            if (flowers) { L(0, -.09f, .09f).Box(w + .04f, .08f, .09f, DarkWood); for (int i = 0; i < 5; i++) { L((i - 2) * w * .22f, .01f, .1f).Blob(.035f, .04f, .035f, new Rgb(0x4F8A3A), i, .2f, 6); L((i - 2) * w * .22f, .045f, .11f).Blob(.022f, .022f, .022f, i % 2 == 0 ? new Rgb(0xD8483E) : new Rgb(0xF0D060), i, .1f, 5); } }
            b.At(0, 0, 0);
        }
        public static void Door(MeshData b, Style s, float x, float y, float z, float yaw, float w = .4f, float h = .62f)
        {
            if (s.Manner != Manner.Plain) { FolkDoor(b, s, x, y, z, yaw, w, h); return; }
            float a = yaw * MathF.PI / 180, c = MathF.Cos(a), q = MathF.Sin(a); MeshData L(float lx, float ly, float lz) => b.At(x + lx * c + lz * q, y + ly, z - lx * q + lz * c, yaw);
            L(0, 0, .0f).Box(w, h, .06f, DarkWood * 1.15f); int n = Math.Max(3, (int)(w / .11f)); for (int i = 0; i < n; i++) L(-w / 2 + (i + .5f) * w / n, .01f, .03f).Box(w / n * .9f, h - .02f, .04f, Wood * (.82f + .1f * (i % 2)));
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
            b.At(x, y, z).Lathe(12, Wood * .9f, 1, 1, (0, 0), (r * .82f, 0), (r * .97f, h * .25f), (r, h * .5f), (r * .97f, h * .75f), (r * .82f, h), (r * .72f, h), (r * .72f, h * .94f), (0, h * .94f));
            foreach (float k in new[] { .14f, .36f, .64f, .86f }) { float q = r * (1.02f - .72f * (k - .5f) * (k - .5f)); b.At(x, y + h * k - .012f, z).Lathe(12, Iron * .55f, 1, 1, (q * .95f, 0), (q + .008f, .002f), (q + .008f, .024f), (q * .95f, .026f)); }
            if (open) b.At(x, y + h * .95f, z).Blob(r * .7f, .04f, r * .7f, new Rgb(0xB8442E), 3, .1f, 8); b.At(0, 0, 0);
        }
        public static void Crate(MeshData b, float x, float y, float z, float w, float yaw = 0)
        {
            b.At(x, y, z, yaw).Box(w * .92f, w * .9f, w * .92f, Wood); b.Group(x, y, z, yaw); float e = w / 2, t = w * .13f;
            foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) { b.Beam(P(i * e, 0, j * e), P(i * e, w * .92f, j * e), t, t, DarkWood); b.Beam(P(-e, w * (.46f + .43f * j), i * e), P(e, w * (.46f + .43f * j), i * e), t * .8f, t * .8f, DarkWood); b.Beam(P(i * e, w * (.46f + .43f * j), -e), P(i * e, w * (.46f + .43f * j), e), t * .8f, t * .8f, DarkWood); }
            foreach (int i in new[] { -1, 1 }) b.Beam(P(-e, .05f * w, i * e), P(e, w * .88f, i * e), t * .7f, t * .7f, DarkWood * 1.1f); b.Group();
        }
        /// <summary>Sack: zugebunden mit Strick und Rüsche oder, wenn etwas darin zu sehen sein soll, offen mit umgeschlagenem Rand.</summary>
        public static void Sack(MeshData b, float x, float y, float z, float s = .14f, int seed = 1, Rgb? fill = null)
        {
            var c = Cloth * (.86f + .2f * MeshData.Hash(seed, 3)); float yaw = seed * 50; b.At(x, y, z, yaw, seed % 3 * 3 - 3);
            if (fill is Rgb f)
            {
                b.Lathe(11, c, 1.04f, .9f, (0, 0), (s * .78f, 0), (s * 1.02f, s * .26f), (s * 1.0f, s * .8f), (s * .84f, s * 1.16f), (s * .96f, s * 1.24f), (s * .94f, s * 1.38f), (s * .8f, s * 1.4f), (s * .72f, s * 1.22f)); b.At(x, y + s * 1.24f, z, yaw).Blob(s * .76f, s * .3f, s * .68f, f, seed, .12f, 9);
            }
            else
            {
                b.Lathe(11, c, 1.1f, .86f, (0, 0), (s * .8f, 0), (s * 1.04f, s * .24f), (s * 1.0f, s * .72f), (s * .84f, s * 1.06f), (s * .5f, s * 1.32f), (s * .2f, s * 1.42f), (s * .19f, s * 1.5f), (s * .44f, s * 1.72f), (s * .36f, s * 1.76f), (0, s * 1.6f)); b.Lathe(8, Leather * .8f, 1.1f, .95f, (s * .19f, s * 1.41f), (s * .27f, s * 1.43f), (s * .27f, s * 1.5f), (s * .19f, s * 1.52f));
                // Falten laufen vom Strick über die Schultern
                for (int i = 0; i < 6; i++) { float a = i * 1.047f + seed, u = MathF.Cos(a), w = MathF.Sin(a); b.Limb(P(u * s * .24f, s * 1.38f, w * s * .2f), P(u * s * .9f, s * 1.0f, w * s * .72f), s * .05f, s * .012f, c * .8f, 4); }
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
        public static void Wheel(MeshData b, float x, float y, float z, float r, float w = .07f)
        {
            // Achse entlang X
            b.At(0, 0, 0); const int n = 14; V3 Q(float a, float rr, float xx) => P(x + xx, y + MathF.Cos(a) * rr, z + MathF.Sin(a) * rr);
            for (int i = 0; i < n; i++) { float a = i * MathF.PI * 2 / n, c = (i + 1) * MathF.PI * 2 / n; b.Beam(Q(a, r * .9f, 0), Q(c, r * .9f, 0), w, r * .2f, DarkWood * 1.1f); b.Beam(Q(a, r, 0), Q(c, r, 0), w * 1.05f, .012f, Iron * .55f); }
            for (int i = 0; i < 8; i++) { float a = i * MathF.PI / 4; b.Beam(Q(a, r * .12f, 0), Q(a, r * .85f, 0), w * .5f, r * .1f, Wood); }
            b.Limb(P(x - w * .8f, y, z), P(x + w * .8f, y, z), r * .2f, r * .2f, DarkWood, 8);
        }
        public static void Torch(MeshData b, float x, float y, float z) { b.At(0, 0, 0).Limb(P(x, y, z), P(x, y + .5f, z), .02f, .026f, DarkWood, 6); b.At(x, y + .47f, z).Cone(.035f, .06f, .07f, 7, Iron * .5f); b.At(x, y + .58f, z).Lathe(7, new Rgb(0xFFA636, Mat.Glow), 1, 1, (0, -.05f), (.045f, 0), (.03f, .07f), (0, .15f)); b.At(0, 0, 0); }
        public static void Hay(MeshData b, float x, float y, float z, float yaw, float w = .42f) { b.At(x, y, z, yaw).Block(w, w * .62f, w * .7f, Straw, 4, .05f); b.Group(x, y, z, yaw); foreach (int k in new[] { -1, 1 }) b.Beam(P(k * w * .25f, w * .632f, -w * .36f), P(k * w * .25f, w * .632f, w * .36f), .02f, .012f, Rope * .8f); b.Group(); }
        public static void Bush(MeshData b, float x, float z, float r, int seed) { b.At(x, r * .5f, z, seed * 40).Blob(r, r * .8f, r * .95f, new Rgb(0x5C8A3C, Mat.Grass), seed, .16f, 9); for (int i = 0; i < 6; i++) { float a = i * 1.05f + seed; b.At(x + MathF.Cos(a) * r * .8f, r * (.5f + .5f * MeshData.Hash(seed, i)), z + MathF.Sin(a) * r * .8f).Blob(.028f, .028f, .028f, i % 2 == 0 ? new Rgb(0xEDE6D0) : new Rgb(0xD86A8A), i, 0, 5); } b.At(0, 0, 0); }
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
            b.At(x, y, z).Disc(r, 6, High, Paint, 4.6f, false, pattern == 1 ? 1.15f : 0); b.Disc(r, 3, q => High(q) - .009f, (i, k) => Kit.Wood * .8f, 4.6f, true);
            // Rand aus genähter Rohhaut, Buckel mit Flansch und Nägeln, hinten die Griffleiste
            var hide = rim ?? new Rgb(0x8E7352, Mat.Leather); b.At(x, y, z, 0, 90).Lathe(32, hide, 1, 1, (r * .955f, -.0045f), (r * 1.005f, -.0062f), (r * 1.026f, .0015f), (r * 1.005f, .0092f), (r * .950f, .0105f + r * .010f));
            b.At(x, y, z + High(0) - .002f - r * .012f, 0, 90).Lathe(18, Iron * .92f, 1, 1, (r * .315f, 0), (r * .315f, .0035f), (r * .215f, .0055f), (r * .200f, r * .075f), (r * .150f, r * .145f), (r * .070f, r * .180f), (0, r * .188f));
            if (fine) for (int i = 0; i < 6; i++) { float a = i * 1.0472f + .26f, q = r * .268f; b.At(x + MathF.Cos(a) * q, y + MathF.Sin(a) * q, z + High(.268f) + .004f).Blob(r * .024f, r * .024f, r * .016f, Iron * .7f, 0, 0, 6); }
            if (fine) for (int i = 0; i < 16; i++) { float a = i * .3927f, q = r * .905f; b.At(x + MathF.Cos(a) * q, y + MathF.Sin(a) * q, z + High(.905f)).Blob(r * .016f, r * .016f, r * .010f, Iron * .62f, 0, 0, 5); }
            b.At(0, 0, 0).Beam(P(x, y - r * .72f, z - .004f), P(x, y + r * .72f, z - .004f), r * .11f, .008f, Kit.Wood * .7f);
        }
        /// <summary>Bogen samt Sehne und aufgelegtem Pfeil; Ebene YZ, Wölbung nach +Z.</summary>
        public static void Bow(MeshData a, float x, float y, float z, float r, Rgb wood)
        {
            const int n = 10; V3 Q(int i) { float t = (i / (float)n * 2 - 1) * 1.25f; return P(x, y + MathF.Sin(t) * r, z + (MathF.Cos(t) - .32f) * r * .62f - (i == 0 || i == n ? -.02f : 0)); }
            for (int i = 0; i < n; i++) { float k = 1 - MathF.Abs(i + .5f - n / 2f) / n; a.Limb(Q(i), Q(i + 1), .010f + .010f * k, .010f + .010f * k, wood, 5); }
            a.Limb(Q(n / 2 - 1), Q(n / 2 + 1), .024f, .024f, Leather, 6); a.Beam(Q(0), P(x, y, z - .05f), .006f, .006f, new Rgb(0xEDE6D0)); a.Beam(Q(n), P(x, y, z - .05f), .006f, .006f, new Rgb(0xEDE6D0)); Arrow(a, P(x + .015f, y, z - .06f), P(x + .015f, y, z + r * .75f));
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
