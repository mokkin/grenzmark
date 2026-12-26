using System;
using static Grenzmark.Art.Ashlar;

namespace Grenzmark.Art
{
    /// <summary>Handschrift der Baumeister: Satteldach und Fachwerk wie überall, fränkischer Kalkstein unter bunten Ziegeln, nordische Stabwände mit Drachengiebeln, osmanische Kuppeln.</summary>
    public enum Manner { Plain, Frankish, Stave, Ottoman }

    static partial class Kit
    {
        public static readonly Rgb Brick = new Rgb(0xA9523B, Mat.Plaster), Chalk = new Rgb(0xEFE5CF, Mat.Plaster), Gilt = new Rgb(0xDDB24C, Mat.Metal), Ochre = new Rgb(0xC48C36, Mat.Planks), Faience = new Rgb(0x2C8C94, Mat.Plaster), Cobalt = new Rgb(0x2B4F92, Mat.Plaster), Tar = new Rgb(0x453730, Mat.Planks);
        static readonly int[] Both = { -1, 1 };

        // ------------------------------------------------------------ Gemeinsames
        public static void Face(MeshData b, V3 p, V3 q, V3 r, V3 s, V3 inside, Rgb c) { b.Triangle(p, q, r, inside, c); b.Triangle(p, r, s, inside, c); }
        /// <summary>Bogenlinie der Spannweite w mit frei gewählter Höhe.</summary>
        static V3[] Span(float w, float rise, bool pointed, int n) { var o = Arc(w, pointed, n); float k = rise / Rise(w, pointed); for (int i = 0; i < o.Length; i++) o[i].Y *= k; return o; }
        /// <summary>Kranz aus Keilsteinen in zwei Farben um einen Bogen; at setzt Punkte der Wandebene in den Raum.</summary>
        public static void Voussoirs(MeshData b, Func<float, float, float, V3> at, float w, float spring, float rise, bool pointed, int n, float t, float deep, Rgb c, Rgb d)
        {
            var p = Span(w, rise, pointed, n); var q = Span(w + 2 * t, rise + t, pointed, n); var ins = at(0, spring, -1); b.At(0, 0, 0);
            for (int i = 0; i + 1 < p.Length; i++) { var k = Math.Min(i, p.Length - 2 - i) % 2 == 0 ? c : d; b.Slab(at(p[i].X, spring + p[i].Y, 0), at(q[i].X, spring + q[i].Y, 0), at(q[i + 1].X, spring + q[i + 1].Y, 0), at(p[i + 1].X, spring + p[i + 1].Y, 0), deep, ins, k, k * .8f); }
        }
        /// <summary>Fläche unter einem Bogen, unten bis y0 gerade.</summary>
        public static void Fill(MeshData b, Func<float, float, float, V3> at, float w, float y0, float spring, float rise, bool pointed, int n, float z, Rgb c)
        {
            var p = Span(w, rise, pointed, n); var ins = at(0, spring, -1); b.At(0, 0, 0); if (spring > y0) Face(b, at(-w / 2, y0, z), at(w / 2, y0, z), at(w / 2, spring, z), at(-w / 2, spring, z), ins, c); for (int i = 0; i + 1 < p.Length; i++) b.Triangle(at(0, spring, z), at(p[i].X, spring + p[i].Y, z), at(p[i + 1].X, spring + p[i + 1].Y, z), ins, c);
        }
        /// <summary>Goldene Lilie der Franken.</summary>
        public static void Lily(MeshData b, float x, float y, float z, float s, Rgb c, bool alongX = true)
        {
            V3 Q(float u, float v) => alongX ? P(x + u * s, y + v * s, z) : P(x, y + v * s, z + u * s); b.At(0, 0, 0).Limb(Q(0, 0), Q(0, .34f), .035f * s, .03f * s, c, 6); b.Limb(Q(0, .34f), Q(0, .62f), .05f * s, .095f * s, c, 6); b.Limb(Q(0, .62f), Q(0, 1.05f), .095f * s, .004f, c, 6); b.Limb(Q(-.17f, .38f), Q(.17f, .38f), .045f * s, .045f * s, c * .9f, 6);
            foreach (int k in Both) { b.Limb(Q(0, .4f), Q(k * .2f, .68f), .055f * s, .06f * s, c, 5); b.Limb(Q(k * .2f, .68f), Q(k * .36f, .72f), .06f * s, .045f * s, c, 5); b.Limb(Q(k * .36f, .72f), Q(k * .4f, .56f), .045f * s, .01f * s, c, 5); b.Limb(Q(0, .36f), Q(k * .2f, .16f), .045f * s, .012f * s, c, 5); }
        }
        /// <summary>Alem: goldene Kugeln, darüber der liegende Halbmond.</summary>
        public static void Alem(MeshData b, float x, float y, float z, float s, bool alongX = true)
        {
            b.At(x, y, z).Lathe(9, Gold, 1, 1, (.05f * s, -.02f * s), (.035f * s, .06f * s), (.02f * s, .1f * s), (.085f * s, .18f * s), (.085f * s, .26f * s), (.02f * s, .34f * s), (.055f * s, .4f * s), (.055f * s, .46f * s), (.015f * s, .52f * s), (.012f * s, .6f * s), (0, .61f * s)); b.At(0, 0, 0); const int n = 8; V3 Q(int i) { float a = -.9f - 4.5f * i / n; return P(alongX ? x + MathF.Cos(a) * .17f * s : x, y + .78f * s + MathF.Sin(a) * .17f * s, alongX ? z : z + MathF.Cos(a) * .17f * s); }
            for (int i = 0; i < n; i++) { float k = MathF.Sin(MathF.PI * (i + .0f) / n), e = MathF.Sin(MathF.PI * (i + 1f) / n); b.Limb(Q(i), Q(i + 1), (.006f + .036f * k) * s, (.006f + .036f * e) * s, Gold, 5); }
        }
        /// <summary>Geschnitzter Drachenkopf am Ende eines Balkens: Hals ab p entlang dir, der Kopf blickt nach look, das Maul steht offen.</summary>
        public static void Wyrm(MeshData b, V3 p, V3 dir, V3 look, float s, Rgb wood, Rgb gold)
        {
            dir = dir.Normalized(); look = look.Normalized(); var side = V3.Cross(look, P(0, 1, 0)).Normalized(); var up = V3.Cross(side, look).Normalized(); V3 a = p + dir * (.42f * s) - look * (.05f * s), c = a + (dir * .8f + look * .1f).Normalized() * (.24f * s), h = c + (look * .75f + dir * .5f).Normalized() * (.16f * s); float k = s * 1.5f; V3 H(float f, float u, float r = 0) => h + look * (f * k) + up * (u * k) + side * (r * k);
            b.At(0, 0, 0).Tube(wood, 7, (p, .085f * s, .085f * s), (a, .074f * s, .078f * s), (c, .078f * s, .084f * s), (H(-.02f, .0f), .085f * s, .1f * s)); b.Tube(wood * 1.08f, 7, (H(-.06f, .0f), .05f * k, .052f * k), (H(.03f, .012f), .068f * k, .064f * k), (H(.12f, .012f), .052f * k, .046f * k), (H(.22f, .004f), .04f * k, .032f * k));
            // Schnauze mit aufgerollter Nase, darunter Zunge und Unterkiefer
            b.Tube(gold, 6, (H(.19f, .006f), .043f * k, .034f * k), (H(.3f, .012f), .036f * k, .027f * k), (H(.36f, .045f), .026f * k, .024f * k), (H(.345f, .085f), .016f * k, .016f * k), (H(.315f, .08f), .006f * k, .006f * k)); b.Tube(wood * 1.12f, 6, (H(.02f, -.04f), .042f * k, .024f * k), (H(.14f, -.095f), .034f * k, .017f * k), (H(.255f, -.12f), .026f * k, .014f * k), (H(.285f, -.1f), .008f * k, .008f * k)); var red = new Rgb(0xB5392A, Mat.Cloth); b.Limb(H(.06f, -.03f), H(.22f, -.062f), .015f * k, .012f * k, red, 5); b.Limb(H(.22f, -.062f), H(.31f, -.045f), .012f * k, .002f * k, red, 4);
            foreach (int q in Both) { for (int i = 0; i < 3; i++) { b.Limb(H(.17f + .055f * i, -.018f, q * .026f), H(.172f + .055f * i, -.056f, q * .024f), .009f * k, .001f, Chalk.As(Mat.Planks), 4); if (i < 2) b.Limb(H(.17f + .05f * i, -.092f, q * .02f), H(.17f + .05f * i, -.062f, q * .02f), .008f * k, .001f, Chalk.As(Mat.Planks), 4); } var o = H(.075f, .042f, q * .052f); b.At(o.X, o.Y, o.Z).Blob(.026f * k, .026f * k, .026f * k, gold * 1.15f, 0, 0, 7); o = H(.088f, .044f, q * .068f); b.At(o.X, o.Y, o.Z).Blob(.013f * k, .013f * k, .013f * k, Dark, 0, 0, 6); b.At(0, 0, 0).Tube(gold, 5, (H(.02f, .05f, q * .04f), .026f * k, .026f * k), (H(-.08f, .1f, q * .062f), .02f * k, .02f * k), (H(-.17f, .11f, q * .075f), .012f * k, .012f * k), (H(-.23f, .165f, q * .075f), .002f, .002f)); }
            // Kamm den Hals hinab, vergoldete Bänder
            for (int i = 0; i < 5; i++) { var q = i < 3 ? V3.Mix(p, a, .35f + .32f * i) : V3.Mix(a, c, (i - 2) * .5f); b.Limb(q - look * (.055f * s), q - look * (.19f * s) + dir * (.075f * s), .04f * s, .004f * s, i % 2 == 0 ? gold : wood * 1.2f, 5); } foreach (float t in new[] { .3f, .85f }) { var q = V3.Mix(p, a, t); b.Limb(q, q + (a - p).Normalized() * (.045f * s), .096f * s, .096f * s, gold, 7); }
        }

        // ------------------------------------------------------------ Dächer
        /// <summary>Dach mit glasierten Ziegeln in Rautenmuster zwischen steinernen Giebelkanten.</summary>
        static void Glazed(MeshData b, Style s, float w, float d, float y, float h, float over)
        {
            over *= .72f; float slope = h / (w / 2), ex = w / 2 + over, ey = y - over * slope, z = d / 2 + .055f, run = MathF.Sqrt(ex * ex + (y + h - ey) * (y + h - ey)); var ins = P(0, y - 1.5f, 0); b.At(0, 0, 0); var stone = s.Wall * 1.1f; bool plain = s.Homely || w < .7f;
            int rows = Math.Clamp((int)MathF.Round(run / (plain ? .13f : .1f)), 3, 15), cols = Math.Clamp((int)MathF.Round(2 * z / (plain ? .19f : .128f)), 3, 24); var ochre = new Rgb(0xBF8D3E, Mat.Tile); var leek = new Rgb(0x4E6A4A, Mat.Tile);
            foreach (int q in Both)
            {
                float nx = (y + h - ey) / run, ny = ex / run; V3 On(float t, float u, float up) => P(q * (ex * (1 - t) + up * nx * (t > .99f ? 0 : 1)), ey + (y + h - ey) * t + up * ny, u); b.Slab(On(0, -z, 0), On(1, -z, 0), On(1, z, 0), On(0, z, 0), .012f, ins, s.Timber * .8f, s.Timber * .8f);
                for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++)
                    {
                        float t0 = i / (float)rows, t1 = MathF.Min(1, (i + 1.1f) / rows), z0 = -z + 2 * z * j / cols, z1 = -z + 2 * z * (j + 1) / cols; int e = j - cols / 2 + 60, m = (i + e) % 6, n = (i - e + 120) % 6; bool line = m == 0 || n == 0, core = m == 3 && n == 3 || m == 2 && n == 4;
                        var c = (plain ? (MeshData.Hash(i + 3, j + q) > .9f ? s.Roof * 1.35f : s.Roof) : line ? ochre : core ? leek : s.Roof) * (.88f + .22f * MeshData.Hash(i * 7 + q, j)); Face(b, On(t0, z0, .058f), On(t1, z0, .03f), On(t1, z1, .03f), On(t0, z1, .058f), ins, c); Face(b, On(t0, z0, .058f), On(t0, z1, .058f), On(t0, z1, .02f), On(t0, z0, .02f), On(1, (z0 + z1) / 2, 0), c * .6f);
                    }
                foreach (int g in Both) { b.Beam(P(q * (ex + .01f), ey + .03f, g * z), P(0, y + h + .085f, g * z), .095f, .1f, stone); b.At(q * (ex - .02f), ey - .05f, g * z).Box(.11f, .13f, .12f, stone * .95f); b.At(0, 0, 0); }
                for (float u = -d / 2 + .08f; u < d / 2 - .05f; u += .165f) b.At(q * (w / 2 + .03f), y - .085f, u).Box(.075f, .07f, .06f, stone * .94f); b.At(0, 0, 0);
            }
            b.Limb(P(0, y + h + .055f, -z), P(0, y + h + .055f, z), .042f, .042f, s.Roof * .75f, 6); if (w > 1.25f) for (int i = 0, n = (int)(2 * z / .17f); i < n; i++) b.Limb(P(0, y + h + .08f, -z + .1f + i * .17f), P(0, y + h + .17f, -z + .1f + i * .17f), .022f, .006f, i % 2 == 0 ? ochre : s.Roof, 5);
            foreach (int g in Both) if (s.Wing && g < 0) continue; else if (w > .7f) { b.At(0, y + h + .06f, g * z).Box(.12f, .1f, .13f, stone); if (s.Homely) b.At(0, y + h + .19f, g * z).Blob(.045f, .05f, .045f, stone, 0, 0, 8); else Lily(b, 0, y + h + .15f, g * z, .26f + .06f * MathF.Min(1.5f, w), Gilt); } else b.At(0, y + h + .1f, g * z).Blob(.03f, .03f, .03f, stone, 0, 0, 7); b.At(0, 0, 0);
        }
        /// <summary>Dach wie ein umgestülpter Schiffsrumpf: gewölbte Flanken, zu den Enden steigender First, gekreuzte Windbretter mit Drachenköpfen; Bauernhäuser tragen Grassoden.</summary>
        static void Keel(MeshData b, Style s, float w, float d, float y, float h, float over)
        {
            bool sod = s.Homely, small = w < .7f; float slope = h / (w / 2), ex = w / 2 + over, ey = y - over * slope * .8f, z = d / 2 + over * .95f, lift = small ? .04f : sod ? .06f : .08f + .09f * h, bulge = .055f * h; var above = P(0, y + h + 2, 0); b.At(0, 0, 0); var gold = Gilt * .95f;
            float Up(float u) { float t = u / z; return lift * t * t * (.35f + .65f * t * t); } V3 On(int q, float t, float u, float up) => P(q * ex * (1 - t), ey + (y + h - ey) * t + bulge * MathF.Sin(MathF.PI * t) + Up(u) * (.3f + .7f * t) + up, u);
            int nz = Math.Clamp((int)(2 * z / .4f), 3, 8);
            foreach (int q in Both)
            {
                for (int i = 0; i < 3; i++) for (int j = 0; j < nz; j++) { float t0 = i / 3f, t1 = (i + 1) / 3f, z0 = -z + 2 * z * j / nz, z1 = -z + 2 * z * (j + 1) / nz; Face(b, On(q, t0, z0, 0), On(q, t1, z0, 0), On(q, t1, z1, 0), On(q, t0, z1, 0), above, s.Timber * .75f); if (!sod) Face(b, On(q, t0, z0, .012f), On(q, t1, z0, .012f), On(q, t1, z1, .012f), On(q, t0, z1, .012f), P(0, y - 1.2f, 0), s.Roof * .66f); }
                if (sod)
                {
                    var turf = new Rgb(0x5F7440, Mat.Grass); var soil = new Rgb(0x5E4632, Mat.Dirt); const int nu = 13, nt = 7; float N(int i, int j) => .085f + (j > 0 && j < nt || i > 0 && i < nu ? .035f * MeshData.Hash(i + (int)(w * 50) + q * 3, j + 20) : 0); V3 G(int i, int j) => On(q, j / (float)nt, -z + 2 * z * i / nu, j == nt ? .1f + .02f * MeshData.Hash(i, 9) : N(i, j));
                    for (int i = 0; i < nu; i++) for (int j = 0; j < nt; j++) { var c = Rgb.Mix(turf * (.93f + .12f * MeshData.Hash(i * 5 + q, j * 3 + 2)), new Rgb(0x8F8A48, Mat.Grass), .3f * MeshData.Hash(i / 2 + q * 7, j / 2 + 41)); Face(b, G(i, j), G(i, j + 1), G(i + 1, j + 1), G(i + 1, j), P(0, y - 1, 0), c); }
                    for (int i = 0; i < nu; i++) { float z0 = -z + 2 * z * i / nu, z1 = -z + 2 * z * (i + 1) / nu; Face(b, On(q, 0, z0, 0), On(q, 0, z1, 0), G(i + 1, 0), G(i, 0), P(0, y, 0), soil); } foreach (int g in Both) for (int j = 0; j < nt; j++) { int i = g < 0 ? 0 : nu; Face(b, On(q, j / (float)nt, g * z, 0), On(q, (j + 1f) / nt, g * z, 0), G(i, j + 1), G(i, j), P(0, y, 0), soil * (.9f + .1f * (j % 2))); }
                    // Haltehölzer an der Traufe, Halme und Blüten
                    b.Limb(On(q, -.02f, -z - .05f, .06f), On(q, -.02f, z + .05f, .06f), .035f, .03f, new Rgb(0x6B5038, Mat.Bark), 7); for (int i = 0; i < 90; i++) { float t = .04f + .94f * MeshData.Hash(i, 11 + q), u = z * (1.9f * MeshData.Hash(i, 12 + q) - .95f), l = .045f + .05f * MeshData.Hash(i, 13); var o = On(q, t, u, .09f); var e = o + P(q * (.02f + .03f * MeshData.Hash(i, 14)), l, .05f * (MeshData.Hash(i, 15) - .5f)); var c = turf * (.95f + .4f * MeshData.Hash(i, 16)); foreach (int k in Both) b.Triangle(o + P(0, 0, -.012f), o + P(0, 0, .012f), e, o - P(k, 0, 0), c); if (i % 6 == 0) b.At(e.X, e.Y, e.Z).Blob(.014f, .012f, .014f, i % 12 == 0 ? new Rgb(0xF1ECDD) : new Rgb(0xE6C84E), 0, 0, 5); b.At(0, 0, 0); }
                }
                else
                {
                    // Spitz zugeschnittene Schindeln, jede Reihe um eine halbe versetzt
                    float run = MathF.Sqrt(ex * ex + (y + h - ey) * (y + h - ey)); int rows = Math.Clamp((int)MathF.Round(run / .135f), 3, 11), cols = Math.Clamp((int)MathF.Round(2 * z / .145f), 4, 24); var ins = P(0, y - 1.2f, 0);
                    for (int i = 0; i < rows; i++) for (int j = 0; j <= cols; j++)
                        {
                            float z0 = MathF.Max(-z, -z + 2 * z * (j - .5f * (i % 2)) / cols), z1 = MathF.Min(z, -z + 2 * z * (j + 1 - .5f * (i % 2)) / cols); if (z1 - z0 < .02f) continue; float m = (z0 + z1) / 2, t0 = i / (float)rows, tb = (i + .42f) / rows, t1 = MathF.Min(1, (i + 1.12f) / rows); var c = s.Roof * (.88f + .26f * MeshData.Hash(i * 3 + q, j)); var ho = On(q, .98f, m, -.3f);
                            Face(b, On(q, tb, z0, .058f), On(q, t1, z0, .03f), On(q, t1, z1, .03f), On(q, tb, z1, .058f), ins, c); b.Triangle(On(q, tb, z0, .058f), On(q, tb, z1, .058f), On(q, t0, m, .066f), ins, c); Face(b, On(q, tb, z0, .058f), On(q, t0, m, .066f), On(q, t0, m, .026f), On(q, tb, z0, .018f), ho, c * .62f); Face(b, On(q, tb, z1, .058f), On(q, t0, m, .066f), On(q, t0, m, .026f), On(q, tb, z1, .018f), ho, c * .62f);
                        }
                }
                // Windbretter in vier Stücken, mit goldenen Nägeln
                foreach (int g in Both) { for (int i = 0; i < 4; i++) { b.Beam(On(q, i / 4f - (i == 0 ? .04f : 0), g * (z + .025f), .05f), On(q, (i + 1.04f) / 4f, g * (z + .025f), .05f), .045f, sod ? .1f : .125f, s.Timber); if (!small) { var o = On(q, (i + .5f) / 4, g * (z + .05f), .05f); b.At(o.X, o.Y, o.Z).Blob(.018f, .018f, .008f, gold, 0, 0, 6); b.At(0, 0, 0); } } if (!small && !(s.Wing && g < 0)) { var a = On(q, 1, g * (z + .025f), .06f); var dir = P(-q, slope * .8f, 0).Normalized(); if (sod) b.Beam(a - dir * .06f, a + dir * .3f, .045f, .085f, s.Timber); else Wyrm(b, a - dir * .05f, (dir + P(0, .35f, 0)).Normalized(), P(-q, .08f, 0), .34f + .2f * MathF.Min(1.3f, w * .6f), s.Timber * 1.25f, gold); } }
                for (float u = -d / 2; u <= d / 2 + .01f; u += d / MathF.Max(3, MathF.Round(d / .45f))) b.Beam(P(q * (w / 2 - .02f), y - .03f, u), On(q, .02f, u, -.03f), .05f, .06f, s.Timber * 1.1f);
            }
            for (int i = 0; i < 6; i++) { float u = -z + z * i / 3f, e = -z + z * (i + 1) / 3f; b.Limb(On(1, 1, u, sod ? .12f : .065f), On(1, 1, e, sod ? .12f : .065f), small ? .03f : .05f, small ? .03f : .05f, sod ? s.Timber * 1.2f : s.Roof * .8f, 6); } if (!small && !sod) for (int i = 0, n = (int)(2 * z / .2f); i < n; i++) { float u = -z + .12f + i * .2f; b.Limb(On(1, 1, u, .09f), On(1, 1, u, .2f), .024f, .006f, i % 3 == 0 ? gold : s.Timber * 1.1f, 5); }
        }
        /// <summary>Flaches Walmdach mit weitem Überstand und Hohlziegeln, First entlang der längeren Seite.</summary>
        static void Hip(MeshData b, Rgb tile, Rgb wood, float w, float d, float y, float h, float over, int rows)
        {
            float ex = w / 2 + over, ez = d / 2 + over, rx = MathF.Max(0, (w - d) / 2), rz = MathF.Max(0, (d - w) / 2); var ins = P(0, y - 1, 0); b.At(0, 0, 0); b.At(0, y - .035f, 0).Box(ex * 2 - .02f, .035f, ez * 2 - .02f, wood); b.At(0, y - .075f, 0).Box(w + over * .7f, .045f, d + over * .7f, Chalk * .97f); b.At(0, 0, 0);
            for (int side = 0; side < 4; side++)
            {
                bool front = side % 2 == 0; float lo = front ? ex : ez, hi = front ? rx : rz, out0 = front ? ez : ex, out1 = front ? rz : rx; float ca = MathF.Cos(side * MathF.PI / 2), sa = MathF.Sin(side * MathF.PI / 2); int cols = Math.Max(3, (int)MathF.Round(2 * lo / .15f)); float step = 2 * lo / cols; float Half(float t) => lo + (hi - lo) * t; V3 At(float t, float u, float up) { float o = out0 + (out1 - out0) * t; return P(u * ca + o * sa, y + h * t + up, -u * sa + o * ca); }
                for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++)
                    {
                        // Jede Bahn läuft gerade hinauf und endet am Grat
                        float t0 = i / (float)rows, t1 = MathF.Min(1, (i + 1.08f) / rows), u0 = -lo + j * step, u1 = u0 + step, k0 = Half(t0), k1 = Half(t1); if (u1 <= -k0 || u0 >= k0) continue; float C(float u, float k) => Math.Clamp(u, -k, k); float um = (u0 + u1) / 2; var c = tile * (.88f + .2f * MeshData.Hash(i * 5 + side, j)); V3 a = At(t0, C(u0, k0), .018f), m = At(t0, C(um, k0), .056f), e = At(t0, C(u1, k0), .018f), A = At(t1, C(u0, k1), .01f), M = At(t1, C(um, k1), .044f), E = At(t1, C(u1, k1), .01f); var under = P(0, y - 1.5f, 0);
                        b.Triangle(a, m, M, under, c); b.Triangle(a, M, A, under, c); b.Triangle(m, e, E, under, c * .94f); b.Triangle(m, E, M, under, c * .94f); b.Triangle(a, m, e, At(1, 0, 0), c * .5f);
                    }
            }
            // Grate und First
            V3[] foot = { P(ex, y + .03f, ez), P(ex, y + .03f, -ez), P(-ex, y + .03f, -ez), P(-ex, y + .03f, ez) }, head = { P(rx, y + h + .04f, rz), P(rx, y + h + .04f, -rz), P(-rx, y + h + .04f, -rz), P(-rx, y + h + .04f, rz) }; for (int i = 0; i < 4; i++) b.Limb(foot[i], head[i], .034f, .034f, tile * .8f, 6); if (rx + rz > .02f) b.Limb(head[rz > 0 ? 0 : 0], head[rz > 0 ? 1 : 3], .04f, .04f, tile * .8f, 6);
        }
        /// <summary>Bleigedeckte Kuppeln auf Tambouren mit Fenstern; lange Häuser bekommen mehrere in einer Reihe.</summary>
        static void Domes(MeshData b, Style s, float w, float d, float y, float h, float over)
        {
            if (s.Homely) { Hip(b, s.Tiles, s.Timber, w + .16f, d, y + h * .5f, h * .5f, over, Math.Clamp((int)(w / .2f), 3, 6)); return; }
            if (w < .7f || d < .45f) { Hip(b, s.Roof, s.Timber, w, d, y + h * .1f, h * .62f, over * .8f, 2); Alem(b, 0, y + h * .74f, 0, .16f); return; }
            int n = Math.Max(1, (int)MathF.Round(d / w * .92f)); float cell = d / n, r = MathF.Min(w, cell) * .42f, drum = h * .24f, top = y + .06f; b.At(0, y - .01f, 0).Box(w + .16f, .07f, d + .16f, s.Wall * 1.1f); b.At(0, top, 0).Box(w + .04f, .03f, d + .04f, s.Roof * .92f); b.At(0, 0, 0);
            for (int i = 0; i < n; i++)
            {
                float z = -d / 2 + (i + .5f) * cell; Prism(b, 0, top + .02f, z, 8, 0, s.Roof * .95f, (r * 1.13f, 0), (r * 1.1f, drum * .3f), (r, drum * .42f)); b.At(0, top, z).Lathe(r > .6f ? 28 : 20, s.Wall * 1.06f, 1, 1, (r * .99f, drum * .2f), (r * .99f, drum * .94f), (r * 1.05f, drum * .96f), (r * 1.05f, drum * 1.06f), (r * .9f, drum * 1.08f)); int m = r > .6f ? 14 : r > .4f ? 10 : 8;
                for (int j = 0; j < m; j++) { float a = (j + .5f) * MathF.PI * 2 / m; b.At(MathF.Sin(a) * r * .985f, top + drum * .44f, z + MathF.Cos(a) * r * .985f, a * 57.2958f).Box(r * .13f, drum * .4f, .02f, Glow); b.At(MathF.Sin(a) * r * .985f, top + drum * .84f, z + MathF.Cos(a) * r * .985f, a * 57.2958f).Box(r * .17f, drum * .06f, .03f, Brick); }
                float rise = MathF.Min(r * .98f, h - drum); Dome(b, 0, top + drum * 1.06f, z, r * 1.02f, rise, s.Roof, r > .6f ? 14 : r > .4f ? 10 : 0, false); Alem(b, 0, top + drum * 1.06f + rise, z, r > .6f ? .34f : r > .4f ? .25f : .2f);
            }
            if (w > .9f) foreach (int p in Both) foreach (int q in Both) { float x = p * (w / 2 - .1f), z = q * (d / 2 - .1f); Prism(b, x, top + .02f, z, 8, 0, s.Wall * 1.08f, (.075f, 0), (.075f, .16f), (.095f, .175f), (.095f, .2f)); Dome(b, x, top + .22f, z, .09f, .11f, s.Roof, 0, false); b.At(x, top + .33f, z).Lathe(6, Gold, 1, 1, (.014f, -.01f), (.02f, .02f), (.005f, .035f), (.012f, .055f), (0, .08f)); } b.At(0, 0, 0);
        }

        // ------------------------------------------------------------ Wände
        /// <summary>Farbiges Schachband, eine oder zwei Reihen hoch, rund um einen Baukörper.</summary>
        static void Checks(MeshData b, float w, float d, float y, float size, int rows, Rgb c, Rgb e)
        {
            b.At(0, 0, 0); for (int side = 0; side < 4; side++) { float len = side % 2 == 0 ? w : d, off = (side % 2 == 0 ? d : w) / 2 + .006f, a = side * MathF.PI / 2, ca = MathF.Cos(a), sa = MathF.Sin(a); int n = Math.Max(3, (int)MathF.Round(len / size)); V3 At(float u, float v) => P(u * ca + off * sa, v, -u * sa + off * ca); for (int i = 0; i < n; i++) for (int j = 0; j < rows; j++) { float u0 = -len / 2 + len * i / n, u1 = u0 + len / n; Face(b, At(u0, y + j * size), At(u1, y + j * size), At(u1, y + (j + 1) * size), At(u0, y + (j + 1) * size), P(0, y, 0), ((i + j) % 2 == 0 ? c : e) * (.92f + .14f * MeshData.Hash(i + side * 9, j))); } }
        }
        static void Limestone(MeshData b, Style s, float w, float d, float h, float rh, int seed, float y0)
        {
            Footing(b, w + .1f, d + .1f, .16f, seed, y0); b.At(0, y0 + .1f, 0).Box(w, h - .1f, d, s.Wall); b.At(0, 0, 0); float y = y0 + h; var light = s.Wall * 1.1f; bool tall = h > .72f; float band = tall ? .062f : .04f; b.At(0, y - .05f, 0).Box(w + .1f, .055f, d + .1f, light); Checks(b, w, d, y - .055f - band * (tall ? 2 : 1), band, tall ? 2 : 1, Brick, Chalk); if (tall) { b.At(0, y - .07f - band * 2, 0).Box(w + .035f, .016f, d + .035f, light); b.At(0, 0, 0); }
            foreach (int p in Both) foreach (int q in Both) { b.At(p * (w / 2 - .045f), y0 + .1f, q * (d / 2 - .045f)).Box(.16f, h - .13f, .16f, light); b.At(p * (w / 2 - .045f), y - .12f, q * (d / 2 - .045f)).Box(.2f, .07f, .2f, light * 1.04f, 1.08f); }
            b.At(0, 0, 0); foreach (int q in Both)
            {
                float z = q * d / 2; V3 At(float u, float v, float k) => P(u, y + v, z + q * k); b.Triangle(At(-w / 2, 0, 0), At(w / 2, 0, 0), At(0, rh, 0), P(0, y, 0), s.Gable); if (rh < .45f) continue;
                // Rautenfeld im Giebel, darüber ein kleines Rundfenster
                float e = rh > .7f ? .075f : .055f; int n = (int)(w * .84f / (2 * e)); for (int row = 0; row < 2; row++) for (int i = 0; i < n - row; i++) { float u = (i - (n - row - 1) / 2f) * 2 * e, v = .05f + e * (1 + row); var c = row % 2 == 0 ? Brick : Chalk; if (MathF.Abs(u) + e > (w / 2) * (1 - (v + e * .4f) / rh)) continue; Face(b, At(u - e, v, .007f), At(u, v - e, .007f), At(u + e, v, .007f), At(u, v + e, .007f), P(0, y, 0), c * (.94f + .1f * MeshData.Hash(i, row + 4))); }
                float o = rh * (rh > .7f ? .78f : .8f); b.At(0, y + o, z + q * .004f, 0, 90 * q).Cone(.05f, .05f, .006f, 12, Glow); Hoop(b, 0, y + o, z + q * .014f, .06f, .024f, light, 10);
            }
            b.At(0, 0, 0);
        }
        static void Staves(MeshData b, Style s, float w, float d, float h, float rh, int seed, float y0)
        {
            Footing(b, w + .12f, d + .12f, .17f, seed, y0); b.At(0, y0 + .1f, 0).Box(w - .03f, h - .1f, d - .03f, s.Wall * .55f); b.At(0, 0, 0); float y = y0 + h; var gold = Gilt * .95f; bool rich = !s.Homely;
            for (int side = 0; side < 4; side++) { float len = (side % 2 == 0 ? w : d) - .06f, off = (side % 2 == 0 ? d : w) / 2 - .012f, a = side * MathF.PI / 2, ca = MathF.Cos(a), sa = MathF.Sin(a); int n = Math.Max(3, (int)MathF.Round(len / .125f)); for (int i = 0; i < n; i++) { float u = -len / 2 + (i + .5f) * len / n, e = .006f * (MeshData.Hash(i + seed, side) - .5f); b.At(u * ca + (off + e) * sa, y0 + .12f, -u * sa + (off + e) * ca, side * 90).Box(len / n * .93f, h - .14f, .034f, s.Wall * (.84f + .32f * MeshData.Hash(i * 3 + seed, side + 5))); } }
            b.At(0, y0 + .12f, 0).Box(w + .055f, .075f, d + .055f, s.Timber); b.At(0, y - .1f, 0).Box(w + .055f, .1f, d + .055f, s.Timber); if (rich) Checks(b, w + .05f, d + .05f, y - .078f, .056f, 1, Ochre, s.Shutter * .9f);
            foreach (int p in Both) foreach (int q in Both) { float x = p * w / 2, z = q * d / 2; b.At(0, 0, 0).Limb(P(x, y0 - .05f, z), P(x, y + .02f, z), .064f, .056f, s.Timber * 1.12f, 9); foreach (float k in rich ? new[] { .3f, .8f } : new[] { .8f }) b.At(x, y0 + h * k, z).Lathe(9, rich ? gold : s.Timber * 1.3f, 1, 1, (.055f, 0), (.071f, .004f), (.071f, .035f), (.055f, .04f)); if (h > .7f) { b.At(0, 0, 0).Beam(P(x + p * .2f, y0 - .04f, z - q * .16f), P(x + p * .015f, y - .1f, z - q * .16f), .05f, .06f, s.Timber * .95f); } }
            b.At(0, 0, 0); foreach (int q in Both)
            {
                float z = q * (d / 2 - .012f); b.Triangle(P(-w / 2, y, z - q * .02f), P(w / 2, y, z - q * .02f), P(0, y + rh, z - q * .02f), P(0, y, 0), s.Gable * .6f); int n = Math.Max(4, (int)MathF.Round(w / .135f)); for (int i = 0; i < n; i++) { float u = -w / 2 + (i + .5f) * w / n, e = w / n * .46f; Slant(b, 0, u - e, u + e, y - .01f, z + q * .017f, w, rh, q, s.Gable * (.86f + .28f * MeshData.Hash(i + seed, 77 + q))); }
                b.At(0, 0, 0).Beam(P(-w / 2 - .02f, y, z + q * .02f), P(w / 2 + .02f, y, z + q * .02f), .07f, .11f, s.Timber); if (rh < .45f) continue; if (rich) { b.Beam(P(-w * .22f, y + rh * .56f, z + q * .02f), P(w * .22f, y + rh * .56f, z + q * .02f), .05f, .06f, s.Timber); float r = MathF.Min(.115f, rh * .13f); Roundel(b, 0, y + rh * .73f, z + q * .035f, r, q, Ochre, s.Shutter, seed); }
            }
            b.At(0, 0, 0);
        }
        /// <summary>Bemalter Schild an der Wand: Wirbel in zwei Farben, Eisenbuckel und Rand. face: +1 nach +Z, -1 nach -Z.</summary>
        public static void Roundel(MeshData b, float x, float y, float z, float r, int face, Rgb c, Rgb e, int seed = 0, float yaw = 0)
        {
            float yy = (yaw + (face < 0 ? 180 : 0)) * MathF.PI / 180, ca = MathF.Cos(yy), sa = MathF.Sin(yy); V3 At(float a, float q, float k) => P(x + MathF.Sin(a) * r * q * ca + k * sa, y + MathF.Cos(a) * r * q, z - MathF.Sin(a) * r * q * sa + k * ca); var ins = P(x - sa, y, z - ca); b.At(0, 0, 0); const int n = 12;
            for (int i = 0; i < n; i++) { float a0 = i * MathF.PI * 2 / n, a1 = (i + 1) * MathF.PI * 2 / n, tw = seed % 3 == 1 ? .5f : 0; var k = (seed % 3 == 2 ? i / 3 % 2 == 0 : i / 2 % 2 == 0) ? c : e; Face(b, At(a0 + tw, .2f, r * .2f), At(a0, 1, .012f), At(a1, 1, .012f), At(a1 + tw, .2f, r * .2f), ins, k); b.Triangle(At(a0 + tw, .2f, r * .2f), At(a1 + tw, .2f, r * .2f), At(0, 0, r * .22f), ins, k); b.Beam(At(a0, 1, .008f), At(a1, 1, .008f), r * .12f, r * .12f, Leather * .75f); }
            var o = At(0, 0, r * .24f); b.At(o.X, o.Y, o.Z).Blob(r * .24f, r * .24f, r * .24f, Iron, 0, 0, 8); b.At(0, 0, 0);
        }
        static void Coursed(MeshData b, Style s, float w, float d, float h, float rh, int seed, float y0)
        {
            Footing(b, w + .1f, d + .1f, .16f, seed, y0); b.At(0, y0 + .1f, 0).Box(w, h - .1f, d, s.Wall); float y = y0 + h; Stripes(b, 0, 0, w, d, y0 + .24f, y - .1f); b.At(0, 0, 0);
            if (s.Homely)
            {
                // Obergeschoss: weiß verputzt, dunkles Holz, an den Langseiten auf Knaggen vorgekragt
                float up = rh * .5f, wide = w + .16f; var white = new Rgb(0xEFE6D4, Mat.Plaster); b.At(0, y - .02f, 0).Box(wide, up + .02f, d, white); b.At(0, y - .05f, 0).Box(wide + .04f, .05f, d + .04f, s.Timber); b.At(0, y + up - .05f, 0).Box(wide + .02f, .05f, d + .02f, s.Timber); b.At(0, 0, 0);
                foreach (int p in Both) { foreach (int q in Both) b.At(p * (wide / 2 - .02f), y, q * (d / 2 - .02f)).Box(.06f, up, .06f, s.Timber); int n = Math.Max(2, (int)MathF.Round(d / .42f)); for (int i = 0; i <= n; i++) { float z = -d / 2 + .04f + (d - .08f) * i / n; b.At(0, 0, 0).Beam(P(p * (w / 2 - .01f), y - .2f, z), P(p * (wide / 2 + .01f), y - .045f, z), .035f, .05f, s.Timber); } for (int i = 0; i < n; i++) { float z = -d / 2 + (i + .5f) * d / n; Window(b, s, p * (wide / 2 + .004f), y + up * .16f, z, p * 90, .15f, up * .56f, false); } }
                b.At(0, 0, 0); return;
            }
            b.At(0, y - .1f, 0).Box(w + .05f, .03f, d + .05f, Brick * 1.05f); b.At(0, y - .07f, 0).Box(w + .1f, .07f, d + .1f, s.Wall * 1.1f); foreach (int p in Both) foreach (int q in Both) b.At(p * w / 2, y0 + .1f, q * d / 2).Lathe(9, Marble, 1, 1, (.045f, 0), (.045f, .04f), (.033f, .055f), (.031f, h - .24f), (.048f, h - .2f), (.048f, h - .17f)); b.At(0, 0, 0); if (rh < .3f) return;
            // Großer Schildbogen vor der Kuppel
            float W = w * .84f, H = rh * .84f; var arc = Span(W, H, false, 8); var edge = Span(W + .1f, H + .05f, false, 8); foreach (int q in Both)
            {
                float z = q * d / 2; V3 At(float u, float v, float k) => P(u, y + v, z + q * k); for (int i = 0; i + 1 < arc.Length; i++) { b.Triangle(At(0, 0, 0), At(arc[i].X, arc[i].Y, 0), At(arc[i + 1].X, arc[i + 1].Y, 0), P(0, y, 0), s.Gable); b.Triangle(At(0, 0, -.13f), At(edge[i].X, edge[i].Y, -.13f), At(edge[i + 1].X, edge[i + 1].Y, -.13f), P(0, y, z + q), s.Gable * .9f); Face(b, At(edge[i].X, edge[i].Y, .03f), At(edge[i + 1].X, edge[i + 1].Y, .03f), At(edge[i + 1].X, edge[i + 1].Y, -.13f), At(edge[i].X, edge[i].Y, -.13f), P(0, y, z), s.Roof); }
                Voussoirs(b, (u, v, k) => At(u, v, k), W - .02f, 0, H - .01f, false, 7, .06f, .03f, Brick, Marble); float r = H * .15f, v0 = H * .68f; Star(b, 0, y + v0, z + q * .012f, r, q);
                if (w < 1.7f && w > .85f && H > .4f) for (int i = -1; i <= 1; i++) { float hh = H * (i == 0 ? .3f : .25f); Window(b, s, i * W * .24f, y + H * .1f, z + q * .004f, q > 0 ? 0 : 180, W * .1f, hh, false); }
            }
            b.At(0, 0, 0);
        }
        /// <summary>Runde Fayence mit achtzackigem Stern; face: +1 nach +Z, -1 nach -Z.</summary>
        public static void Star(MeshData b, float x, float y, float z, float r, int face)
        {
            V3 At(float a, float q, float k) => P(x + MathF.Sin(a) * r * q, y + MathF.Cos(a) * r * q, z + face * k); var ins = P(x, y, z - face); b.At(0, 0, 0); for (int i = 0; i < 16; i++) { float a = i * MathF.PI / 8, e = a + MathF.PI / 8; Face(b, At(a, 1, .008f), At(e, 1, .008f), At(e, 1.28f, .012f), At(a, 1.28f, .012f), ins, Marble); b.Triangle(At(a, 1, .004f), At(e, 1, .004f), At(0, 0, .004f), ins, Faience); float p = i % 2 == 0 ? .92f : .56f, q = i % 2 == 0 ? .56f : .92f; b.Triangle(At(a, p, .009f), At(e, q, .009f), At(0, 0, .02f), ins, i % 2 == 0 ? Chalk : Chalk * .92f); } b.At(x, y, z + face * .02f).Blob(r * .24f, r * .24f, .012f, Cobalt, 0, 0, 8); b.At(0, 0, 0);
        }
        /// <summary>Ziegelbänder zwischen den Steinlagen.</summary>
        public static void Stripes(MeshData b, float x, float z, float w, float d, float y0, float y1, float step = .145f) { for (float y = y0; y < y1; y += step) b.At(x, y, z).Box(w + .012f, .024f, d + .012f, Rgb.Mix(Brick, new Rgb(0xDCCDAF, Mat.Plaster), .3f) * (.95f + .08f * MeshData.Hash((int)(y * 40), 3))); b.At(0, 0, 0); }

        // ------------------------------------------------------------ Fenster und Türen
        static void FolkWindow(MeshData b, Style s, float x, float y, float z, float yaw, float w, float h, bool shutters, bool flowers)
        {
            float a = yaw * MathF.PI / 180, c = MathF.Cos(a), q = MathF.Sin(a); MeshData L(float lx, float ly, float lz) => b.At(x + lx * c + lz * q, y + ly, z - lx * q + lz * c, yaw); V3 At(float lx, float ly, float lz) => P(x + lx * c + lz * q, y + ly, z - lx * q + lz * c); bool big = w >= .17f;
            switch (s.Manner)
            {
                case Manner.Frankish:
                    {
                        float rise = MathF.Min(w / 2, h * .45f), spring = h - rise, t = Math.Clamp(w * .24f, .024f, .055f); var light = s.Wall * 1.14f; Fill(b, At, w, 0, spring, rise, false, big ? 4 : 2, .014f, Glow); Voussoirs(b, At, w, spring, rise, false, big ? 4 : 2, t, .036f, Brick, Chalk); foreach (int k in Both) L(k * (w / 2 + t / 2), 0, .018f).Box(t, spring, .036f, light); L(0, -.035f, .025f).Box(w + t * 3, .037f, .075f, light);
                        if (big) { b.At(0, 0, 0).Limb(At(0, 0, .026f), At(0, spring, .026f), .013f, .012f, light, 6); L(0, spring - .02f, .026f).Box(.045f, .03f, .035f, light); foreach (int k in Both) { b.At(0, 0, 0).Beam(At(0, spring, .022f), At(k * w * .25f, spring + rise * .42f, .022f), .018f, .018f, light); b.Beam(At(k * w * .25f, spring + rise * .42f, .022f), At(k * w * .5f, spring, .022f), .018f, .018f, light); } for (int i = 1; i < 3; i++) b.Beam(At(-w / 2, spring * i / 3, .018f), At(w / 2, spring * i / 3, .018f), .008f, .008f, Dark); }
                        if (shutters && s.Homely) foreach (int k in Both) { L(k * (w * .78f + t), 0, .03f).Box(w * .46f, spring + rise * .3f, .028f, s.Shutter); foreach (float v in new[] { .2f, .72f }) L(k * (w * .78f + t), h * v, .04f).Box(w * .46f, .022f, .03f, Iron * .55f); } break;
                    }
                case Manner.Stave:
                    {
                        float t = Math.Clamp(w * .2f, .03f, .05f); x += q * .024f; z += c * .024f; L(0, 0, .0f).Box(w, h, .05f, Glow); L(0, 0, .02f).Box(.02f, h, .04f, s.Timber); L(0, h * .5f, .02f).Box(w, .02f, .04f, s.Timber); foreach (int k in Both) L(k * (w / 2 + t / 2), -.03f, .025f).Box(t, h + .06f, .06f, s.Timber * 1.2f); L(0, -.055f, .03f).Box(w + t * 3, .045f, .08f, s.Timber * 1.2f); b.At(0, 0, 0);
                        foreach (int k in Both) { b.Beam(At(k * (w / 2 + t * 1.4f), h, .035f), At(-k * w * .16f, h + w * .5f, .035f), .03f, .042f, s.Timber * 1.3f); if (big && !s.Homely) { var o = At(-k * w * .2f, h + w * .53f, .045f); b.At(o.X, o.Y, o.Z).Blob(.017f, .017f, .017f, Gilt, 0, 0, 6); b.At(0, 0, 0); } }
                        if (shutters) { L(w * .82f + t, 0, .03f).Box(w * .52f, h, .03f, s.Shutter); foreach (float v in new[] { .2f, .75f }) L(w * .82f + t, h * v, .042f).Box(w * .52f, .022f, .03f, Iron * .5f); } break;
                    }
                default:
                    if (s.Homely)
                    {   // Holzgitter vor der unteren Hälfte
                        L(0, 0, 0).Box(w, h, .04f, Glow); foreach (int k in Both) L(k * (w / 2 + .012f), -.02f, .015f).Box(.026f, h + .04f, .05f, s.Timber); foreach (float v in new[] { -.03f, h }) L(0, v, .015f).Box(w + .07f, .03f, .06f, s.Timber); float e = h * .55f; for (int i = 1; i < 4; i++) L(-w / 2 + w * i / 4, 0, .024f).Box(.009f, e, .012f, s.Timber * 1.2f); for (int i = 1; i <= 3; i++) L(0, e * i / 3 - .006f, .026f).Box(w, .009f, .012f, s.Timber * 1.2f);
                    }
                    else
                    {
                        float low = h * .62f, t = Math.Clamp(w * .16f, .02f, .04f), rise = MathF.Max(.05f, h - low); L(0, 0, 0).Box(w, low, .035f, Glow); for (int i = 1; i < (big ? 4 : 2); i++) L(-w / 2 + w * i / (big ? 4f : 2f), 0, .018f).Box(.008f, low, .01f, Dark); for (int i = 1; i < 3; i++) L(0, low * i / 3, .018f).Box(w, .008f, .01f, Dark); foreach (int k in Both) L(k * (w / 2 + t / 2), 0, .014f).Box(t, low, .045f, Marble); L(0, -t, .018f).Box(w + t * 2.6f, t, .06f, Marble); L(0, low, .014f).Box(w + t * 2, t * .8f, .045f, Marble);
                        Fill(b, At, w, low + t * .8f, low + t * .8f, rise, true, big ? 3 : 2, .02f, Faience); Voussoirs(b, At, w, low + t * .8f, rise, true, big ? 4 : 2, t * 1.15f, .032f, Brick, Marble); if (big) { var o = At(0, low + t + rise * .36f, .024f); b.At(o.X, o.Y, o.Z, yaw).Blob(w * .13f, w * .13f, .006f, Chalk, 0, 0, 8); b.At(o.X, o.Y, o.Z, yaw).Blob(w * .07f, w * .07f, .011f, Cobalt, 0, 0, 7); foreach (int k in Both) { o = At(k * w * .27f, low + t + rise * .16f, .024f); b.At(o.X, o.Y, o.Z, yaw).Blob(w * .06f, w * .06f, .006f, Cobalt, 0, 0, 6); } }
                    }
                    break;
            }
            if (flowers) { L(0, -.09f, .09f).Box(w + .04f, .08f, .09f, DarkWood); for (int i = 0; i < 5; i++) { L((i - 2) * w * .22f, .01f, .1f).Blob(.035f, .04f, .035f, new Rgb(0x4F8A3A), i, .2f, 6); L((i - 2) * w * .22f, .045f, .11f).Blob(.022f, .022f, .022f, i % 2 == 0 ? new Rgb(0xD8483E) : s.Manner == Manner.Ottoman ? new Rgb(0xE86A8A) : new Rgb(0xF0D060), i, .1f, 5); } }
            b.At(0, 0, 0);
        }
        static void FolkDoor(MeshData b, Style s, float x, float y, float z, float yaw, float w, float h)
        {
            float a = yaw * MathF.PI / 180, c = MathF.Cos(a), q = MathF.Sin(a); MeshData L(float lx, float ly, float lz) => b.At(x + lx * c + lz * q, y + ly, z - lx * q + lz * c, yaw); V3 At(float lx, float ly, float lz) => P(x + lx * c + lz * q, y + ly, z - lx * q + lz * c); int n = Math.Max(4, (int)(w / .085f)); L(0, -.08f, .12f).Block(w + .24f, .12f, .27f, Rock * 1.05f, 7, .06f);
            switch (s.Manner)
            {
                case Manner.Frankish:
                    {
                        float rise = MathF.Min(w / 2, h * .45f), spring = h - rise, t = Math.Clamp(w * .17f, .04f, .085f); var light = s.Wall * 1.14f; Fill(b, At, w, 0, spring, rise, false, 5, .012f, Dark); for (int i = 0; i < n; i++) { float u = -w / 2 + (i + .5f) * w / n; L(u, .01f, .02f).Box(w / n * .92f, spring + rise * MathF.Sqrt(MathF.Max(0, 1 - 4 * u * u / (w * w))) - .02f, .035f, new Rgb(0x7E5636, Mat.Planks) * (.86f + .22f * MeshData.Hash(i, 6))); }
                        foreach (float v in new[] { .2f, .62f }) { b.At(0, 0, 0).Beam(At(-w * .46f, h * v, .044f), At(w * .3f, h * v, .044f), .012f, .03f, Iron * .5f); foreach (int k in Both) b.Beam(At(w * .1f, h * v, .044f), At(w * .22f, h * v + k * .055f, .044f), .012f, .018f, Iron * .5f); }
                        L(w * .3f, h * .42f, .05f).Blob(.022f, .022f, .018f, Brass, 1, 0, 6); Voussoirs(b, At, w, spring, rise, false, 5, t, .06f, Brick, Chalk); Voussoirs(b, At, w + 2 * t, spring, rise + t, false, 5, t * .42f, .035f, light, light); foreach (int k in Both) { L(k * (w / 2 + t * .55f), 0, .03f).Box(t * 1.1f, spring, .05f, light); b.At(0, 0, 0).Limb(At(k * (w / 2 + t * .6f), .04f, .07f), At(k * (w / 2 + t * .6f), spring - .03f, .07f), .021f, .019f, new Rgb(0x8A5A4A, Mat.Plaster), 8); L(k * (w / 2 + t * .6f), spring - .045f, .05f).Box(t * 1.35f, .05f, .09f, light); L(k * (w / 2 + t * .6f), 0, .05f).Box(t * 1.2f, .045f, .09f, light); } break;
                    }
                case Manner.Stave:
                    {
                        float t = Math.Clamp(w * .2f, .055f, .1f); bool rich = !s.Homely; var post = s.Timber * 1.25f; L(0, 0, .0f).Box(w, h, .05f, Dark); for (int i = 0; i < n; i++) L(-w / 2 + (i + .5f) * w / n, .01f, .022f).Box(w / n * .9f, h - .02f, .04f, s.Shutter * (.84f + .2f * MeshData.Hash(i, 8))); foreach (float v in new[] { .2f, .7f }) { L(-.02f, h * v, .046f).Box(w * .84f, .032f, .02f, Iron * .5f); } L(w * .3f, h * .45f, .056f).Blob(.024f, .024f, .02f, Gilt, 1, 0, 6);
                        foreach (int k in Both) { L(k * (w / 2 + t / 2), -.02f, .03f).Box(t, h + .05f, .09f, post); if (!rich) continue; b.At(0, 0, 0); V3 I(float v, int e) => At(k * (w / 2 + t / 2) + e * t * .3f * MathF.Sin(v * MathF.PI * 4), h * (.04f + .92f * v), .082f); foreach (int e in Both) for (int i = 0; i < 12; i++) b.Beam(I(i / 12f, e), I((i + 1) / 12f, e), .014f, .012f, e > 0 ? Gilt : Ochre); }
                        L(0, h + .02f, .035f).Box(w + t * 2.9f, .085f, .11f, post); if (rich) foreach (int k in Both) Wyrm(b, At(k * (w / 2 + t * .9f), h + .05f, .05f), P(k * c * .35f, 1, -k * q * .35f), P(k * c, .1f, -k * q), .2f + .16f * w, post, Gilt); break;
                    }
                default:
                    {
                        float wide = w + (s.Homely ? .16f : .3f), high = h + (s.Homely ? .08f : .16f), spring = h * .66f, rise = h * .32f; var panel = s.Homely ? s.Wall * 1.1f : Marble; L(0, 0, .0f).Box(wide, high, .07f, panel); V3 F(float u, float v, float k) => At(u, v, k + .035f); Fill(b, F, w, 0, spring, rise, true, 4, .004f, Dark); Fill(b, F, w * .96f, spring + .012f, spring + .012f, rise * .95f, true, 4, .008f, Faience);
                        for (int k = 0; k < 2; k++) { float u = (k - .5f) * w * .49f; L(u, .01f, .048f).Box(w * .47f, spring - .01f, .025f, new Rgb(0x6A4028, Mat.Planks) * (1 + .08f * k)); foreach (float v in new[] { .1f, .56f }) L(u, spring * v, .062f).Box(w * .33f, spring * .34f, .014f, new Rgb(0x84552F, Mat.Planks)); foreach (float v in new[] { .04f, .5f, .95f }) for (int i = 0; i < 3; i++) { var o = F(u + (i - 1) * w * .16f, spring * v, .03f); b.At(o.X, o.Y, o.Z).Blob(.011f, .011f, .011f, Gilt, 0, 0, 5); } }
                        { var o = F(0, spring + rise * .36f, .012f); b.At(o.X, o.Y, o.Z, yaw).Blob(w * .12f, w * .12f, .008f, Chalk, 0, 0, 9); b.At(o.X, o.Y, o.Z, yaw).Blob(w * .07f, w * .07f, .014f, Cobalt, 0, 0, 8); foreach (int k in Both) { o = F(k * w * .27f, spring + rise * .15f, .012f); b.At(o.X, o.Y, o.Z, yaw).Blob(w * .055f, w * .055f, .009f, Chalk, 0, 0, 7); } }
                        Voussoirs(b, F, w, spring, rise, true, 4, .042f, .03f, Brick, Chalk); foreach (int k in Both) L(k * (w / 2 + .021f), 0, .045f).Box(.042f, spring, .035f, panel * 1.05f); if (s.Homely) break;
                        // Fliesenrahmen und Zinnenkrone
                        foreach (int k in Both) L(k * (wide / 2 - .032f), .03f, .038f).Box(.03f, high - .06f, .006f, Cobalt); L(0, high - .062f, .038f).Box(wide - .034f, .032f, .006f, Cobalt); L(0, high - .002f, .0f).Box(wide + .05f, .03f, .1f, panel * 1.04f); int m = Math.Max(5, (int)(wide / .085f)); for (int i = 0; i < m; i++) { float u = -wide / 2 + (i + .5f) * wide / m; L(u, high + .026f, .02f).Box(wide / m * .7f, .035f, .028f, panel); L(u, high + .06f, .02f).Box(wide / m * .7f, .035f, .028f, panel, .1f); } break;
                    }
            }
            b.At(0, 0, 0);
        }

        // ------------------------------------------------------------ Türme
        /// <summary>Haube eines runden Turms: schlanker Ziegelkegel mit Lilie, gestaffeltes Schindeldach oder bleierner Spitzhelm mit Halbmond.</summary>
        public static void Cap(MeshData b, Style s, float x, float y, float z, float r, float h, bool finial = true)
        {
            switch (s.Manner)
            {
                case Manner.Frankish:
                    {
                        const int n = 5; for (int i = 0; i < n; i++) { float t = i / (float)n, u = (i + 1.12f) / n, r0 = r * MathF.Pow(1 - t, .92f), r1 = r * MathF.Pow(MathF.Max(0, 1 - u), .92f); b.At(x, y + h * t, z).Lathe(18, (i % 2 == 0 ? s.Roof : Rgb.Mix(s.Roof, new Rgb(0xC9963E, Mat.Tile), .5f)) * (1 - .02f * i), 1, 1, (0, -.02f), (r0 * .96f, -.04f), (r0, 0), (r1, h * (u - t))); }
                        b.At(x, y - .055f, z).Lathe(18, s.Wall * 1.1f, 1, 1, (r * .7f, 0), (r * .97f, .005f), (r * .97f, .035f), (r * .7f, .04f)); if (finial) { b.At(x, y + h * 1.0f, z).Blob(.035f, .035f, .035f, Gilt, 0, 0, 8); Lily(b, x, y + h * 1.02f, z, MathF.Max(.16f, r * .36f), Gilt); }
                        // Gauben
                        if (r > .5f) for (int i = 0; i < 4; i++) { float a = i * MathF.PI / 2 + .785f; V3 At(float o, float v, float u) => P(x + MathF.Sin(a) * o + MathF.Cos(a) * u, y + v, z + MathF.Cos(a) * o - MathF.Sin(a) * u); b.At(x + MathF.Sin(a) * r * .66f, y + h * .1f, z + MathF.Cos(a) * r * .66f, i * 90 + 45).Box(.15f, h * .16f, .22f, s.Wall); b.At(x + MathF.Sin(a) * (r * .66f + .112f), y + h * .13f, z + MathF.Cos(a) * (r * .66f + .112f), i * 90 + 45).Box(.075f, h * .1f, .01f, Glow); b.At(0, 0, 0); foreach (int k in Both) b.Slab(At(r * .66f - .14f, h * .24f, k * .1f), At(r * .66f - .14f, h * .39f, 0), At(r * .66f + .14f, h * .39f, 0), At(r * .66f + .14f, h * .24f, k * .1f), .02f, At(r * .66f, 0, 0), s.Roof, s.Roof * .7f); }
                        break;
                    }
                case Manner.Stave:
                    {
                        // Drei Dächer übereinander, dazwischen niedrige Stabwände
                        float[] r0 = { r, r * .7f, r * .42f }, y0 = { 0, h * .36f, h * .66f }, rise = { h * .32f, h * .27f, h * .46f }; for (int i = 0; i < 3; i++) { float q = i == 2 ? 0 : r0[i + 1] * .82f; if (i > 0) { b.At(x, y + y0[i] - h * .1f, z).Lathe(12, s.Wall * .8f, 1, 1, (r0[i] * .82f, 0), (r0[i] * .82f, h * .12f)); for (int k = 0; k < 10; k++) { float a = k * .628f; b.At(x + MathF.Sin(a) * r0[i] * .83f, y + y0[i] - h * .1f, z + MathF.Cos(a) * r0[i] * .83f, a * 57.3f).Box(.03f, h * .11f, .025f, s.Timber * 1.3f); } } Shingled(b, x, y + y0[i], z, r0[i], q, rise[i], i == 0 ? 3 : 2, i == 0 ? 20 : i == 1 ? 15 : 10, s.Roof); }
                        b.At(x, y + h * 1.1f, z).Lathe(8, Gilt, 1, 1, (.03f, -.03f), (.045f, .01f), (.03f, .045f), (.012f, .06f), (0, .16f)); if (r > .5f) for (int i = 0; i < 4; i++) { float a = i * MathF.PI / 2 + .785f; var o = P(MathF.Sin(a), 0, MathF.Cos(a)); Wyrm(b, P(x, y + .01f, z) + o * (r * .86f), (o + P(0, .75f, 0)).Normalized(), (o + P(0, .1f, 0)).Normalized(), .34f, s.Timber * 1.25f, Gilt); } break;
                    }
                default:
                    {
                        b.At(x, y - .06f, z).Lathe(16, Marble, 1, 1, (r * .7f, 0), (r * .92f, .004f), (r * .97f, .04f), (r * .7f, .05f)); Prism(b, x, y - .02f, z, 12, 0, s.Roof, (r * 1.02f, -.03f), (r * 1.02f, 0), (r * .78f, h * .18f), (r * .46f, h * .55f), (r * .16f, h * .94f), (.012f, h * 1.12f)); for (int i = 0; i < 12; i++) { float a = (i + .5f) * MathF.PI / 6, k = 1.035f; V3 At(float o, float v) => P(x + MathF.Sin(a) * o * k, y - .02f + v, z + MathF.Cos(a) * o * k); b.At(0, 0, 0).Limb(At(r * 1.02f, .0f), At(r * .78f, h * .18f), .013f, .012f, s.Roof * .82f, 4); b.Limb(At(r * .78f, h * .18f), At(r * .46f, h * .55f), .012f, .01f, s.Roof * .82f, 4); b.Limb(At(r * .46f, h * .55f), At(r * .16f, h * .94f), .01f, .007f, s.Roof * .82f, 4); }
                        if (finial) Alem(b, x, y + h * 1.08f, z, MathF.Max(.2f, r * .5f)); break;
                    }
            }
            b.At(0, 0, 0);
        }
        /// <summary>Kegeliger Dachring aus spitzen Schindeln.</summary>
        public static void Shingled(MeshData b, float x, float y, float z, float r0, float r1, float h, int rows, int n, Rgb c)
        {
            b.At(0, 0, 0); V3 On(float t, float a, float up) { float r = r0 + (r1 - r0) * t, k = h * (t + .1f * MathF.Sin(MathF.PI * t)); return P(x + MathF.Sin(a) * r, y + k + up, z + MathF.Cos(a) * r); } float da = MathF.PI * 2 / n; var ins = P(x, y - h, z); b.At(x, y, z).Lathe(n, c * .6f, 1, 1, (r1 * .8f, .012f), (r0 * .97f, .004f), (r0 * .97f, .012f)); b.At(0, 0, 0);
            for (int i = 0; i < rows; i++) for (int j = 0; j < n; j++) { float a0 = (j + .5f * (i % 2)) * da, a1 = a0 + da, am = a0 + da / 2, t0 = i / (float)rows, tb = (i + .4f) / rows, t1 = MathF.Min(1, (i + 1.1f) / rows); var k = c * (.88f + .26f * MeshData.Hash(i * 3 + 1, j)); Face(b, On(tb, a0, .03f), On(t1, a0, .012f), On(t1, a1, .012f), On(tb, a1, .03f), ins, k); b.Triangle(On(tb, a0, .03f), On(tb, a1, .03f), On(t0, am, .034f), ins, k); var ho = On(1, am, -.1f); Face(b, On(tb, a0, .03f), On(t0, am, .034f), On(t0, am, .005f), On(tb, a0, .0f), ho, k * .62f); Face(b, On(tb, a1, .03f), On(t0, am, .034f), On(t0, am, .005f), On(tb, a1, .0f), ho, k * .62f); }
        }
        /// <summary>Zier eines runden Turmschafts: Farbbänder und Lisenen, Stäbe mit Eisenreifen und Schilden oder Ziegellagen mit Fliesenband.</summary>
        public static void Dress(MeshData b, Style s, float x, float z, float r0, float r1, float y0, float y1, Rgb paint)
        {
            float R(float y) => r0 + (r1 - r0) * (y - y0) / (y1 - y0); float h = y1 - y0; switch (s.Manner)
            {
                case Manner.Frankish:
                    foreach (float t in new[] { .3f, .94f }) { float y = y0 + h * t, r = R(y) + .006f; int n = 22; for (int j = 0; j < 2; j++) for (int i = 0; i < n; i++) { float a = (i + .5f * j) * MathF.PI * 2 / n, e = a + MathF.PI * 2 / n, v = y + j * .055f; b.At(0, 0, 0); Face(b, P(x + MathF.Sin(a) * r, v, z + MathF.Cos(a) * r), P(x + MathF.Sin(e) * r, v, z + MathF.Cos(e) * r), P(x + MathF.Sin(e) * r, v + .055f, z + MathF.Cos(e) * r), P(x + MathF.Sin(a) * r, v + .055f, z + MathF.Cos(a) * r), P(x, v, z), i % 2 == 0 ? Brick : Chalk); } foreach (float v in new[] { -.022f, .11f }) b.At(x, y + v, z).Lathe(20, s.Wall * 1.12f, 1, 1, (r - .02f, 0), (r + .02f, .002f), (r + .02f, .02f), (r - .02f, .024f)); }
                    for (int i = 0; i < 8; i++) { float a = i * .7854f; b.At(0, 0, 0).Limb(P(x + MathF.Sin(a) * R(y0 + h * .36f), y0 + h * .36f, z + MathF.Cos(a) * R(y0 + h * .36f)), P(x + MathF.Sin(a) * R(y0 + h * .93f), y0 + h * .93f, z + MathF.Cos(a) * R(y0 + h * .93f)), .02f, .02f, s.Wall * 1.14f, 6); } break;
                case Manner.Stave:
                    { int n = (int)(r0 * 44); for (int i = 0; i < n; i++) { float a = i * MathF.PI * 2 / n; b.At(0, 0, 0).Beam(P(x + MathF.Sin(a) * r0, y0, z + MathF.Cos(a) * r0), P(x + MathF.Sin(a) * r1, y1, z + MathF.Cos(a) * r1), r0 * 5.6f / n, .045f, s.Tower * (.84f + .32f * MeshData.Hash(i, 21))); } foreach (float t in new[] { .16f, .56f, .93f }) b.At(x, y0 + h * t, z).Lathe(16, t == .56f ? Gilt * .9f : Iron * .5f, 1, 1, (R(y0 + h * t), 0), (R(y0 + h * t) + .036f, .003f), (R(y0 + h * t) + .036f, .04f), (R(y0 + h * t), .044f)); if (r0 > .3f) for (int i = 0; i < 5; i++) { float a = i * 1.2566f + .4f, y = y0 + h * (h > 1.7f ? .74f : .87f), r = R(y) + .035f; Roundel(b, x + MathF.Sin(a) * r, y, z + MathF.Cos(a) * r, .105f, 1, i % 2 == 0 ? paint : Ochre, i % 2 == 0 ? Chalk.As(Mat.Planks) : Tar, i, a * 57.2958f); } break; }
                case Manner.Ottoman:
                    for (float y = y0 + .1f; y < y1 - .22f; y += .13f) b.At(x, y, z).Lathe(18, Rgb.Mix(Brick, new Rgb(0xDCCDAF, Mat.Plaster), .3f) * (.95f + .08f * MeshData.Hash((int)(y * 40), 3)), 1, 1, (R(y) - .02f, 0), (R(y) + .008f, .001f), (R(y + .025f) + .008f, .025f), (R(y) - .02f, .026f)); { float y = y1 - .16f, r = R(y) + .008f; b.At(x, y, z).Lathe(20, Faience, 1, 1, (r - .02f, 0), (r, .001f), (r, .1f), (r - .02f, .101f)); for (int i = 0; i < 12; i++) { float a = i * .5236f; b.At(x + MathF.Sin(a) * r, y + .05f, z + MathF.Cos(a) * r, a * 57.3f).Blob(.026f, .026f, .008f, i % 2 == 0 ? Chalk : Cobalt, 0, 0, 7); } foreach (float v in new[] { -.018f, .1f }) b.At(x, y + v, z).Lathe(18, Marble, 1, 1, (r - .02f, 0), (r + .012f, .002f), (r + .012f, .018f), (r - .02f, .02f)); } break;
            }
            b.At(0, 0, 0);
        }
        /// <summary>Dasselbe für einen viereckigen Turm mit der Achse in x, z.</summary>
        public static void DressBox(MeshData b, Style s, float x, float z, float w, float d, float y0, float y1)
        {
            float h = y1 - y0; if (s.Manner == Manner.Plain) return; var hold = new MeshData(); switch (s.Manner)
            {
                case Manner.Frankish: foreach (float t in new[] { .34f, .9f }) { float y = y0 + h * t; Checks(hold, w, d, y, .062f, 2, Brick, Chalk); foreach (float v in new[] { -.02f, .124f }) hold.At(0, y + v, 0).Box(w + .04f, .022f, d + .04f, s.Wall * 1.12f); } foreach (int p in Both) foreach (int q in Both) hold.At(p * (w / 2 - .04f), y0, q * (d / 2 - .04f)).Box(.14f, h, .14f, s.Wall * 1.1f); break;
                case Manner.Stave: for (int side = 0; side < 4; side++) { float len = side % 2 == 0 ? w : d, off = (side % 2 == 0 ? d : w) / 2 + .006f, a = side * MathF.PI / 2, ca = MathF.Cos(a), sa = MathF.Sin(a); int n = Math.Max(4, (int)MathF.Round(len / .125f)); for (int i = 0; i < n; i++) { float u = -len / 2 + (i + .5f) * len / n; hold.At(u * ca + off * sa, y0, -u * sa + off * ca, side * 90).Box(len / n * .92f, h, .03f, s.Tower * (.84f + .32f * MeshData.Hash(i * 3, side + 15))); } } foreach (int p in Both) foreach (int q in Both) hold.At(0, 0, 0).Limb(P(p * w / 2, y0 - .05f, q * d / 2), P(p * w / 2, y1, q * d / 2), .06f, .055f, s.Timber * 1.15f, 8); foreach (float t in new[] { .06f, .52f }) hold.At(0, y0 + h * t, 0).Box(w + .07f, .06f, d + .07f, s.Timber); break;
                default: Stripes(hold, 0, 0, w, d, y0 + .1f, y1 - .2f); hold.At(0, y1 - .15f, 0).Box(w + .02f, .1f, d + .02f, Faience); foreach (float v in new[] { -.17f, -.05f }) hold.At(0, y1 + v, 0).Box(w + .04f, .02f, d + .04f, Marble); foreach (int p in Both) foreach (int q in Both) hold.At(p * w / 2, y0, q * d / 2).Lathe(8, Marble, 1, 1, (.04f, 0), (.032f, .04f), (.03f, h - .22f), (.045f, h - .18f)); break;
            }
            b.At(0, 0, 0); Turned(b, hold, P(x, 0, z), 0);
        }
        /// <summary>Umlaufendes Pultdach aus spitzen Schindeln: außen hx0 mal hz0 (halbe Kanten) auf y0, innen hx1 mal hz1 auf y1.</summary>
        public static void Skirt(MeshData b, Style s, float x, float z, float hx0, float hz0, float y0, float hx1, float hz1, float y1)
        {
            float dy = y1 - y0, run = MathF.Sqrt((hx0 - hx1) * (hx0 - hx1) + dy * dy); int rows = Math.Max(2, (int)MathF.Round(run / .115f)); b.At(0, 0, 0); for (int side = 0; side < 4; side++)
            {
                bool front = side % 2 == 0; float l0 = front ? hx0 : hz0, l1 = front ? hx1 : hz1, o0 = front ? hz0 : hx0, o1 = front ? hz1 : hx1, a = side * MathF.PI / 2, ca = MathF.Cos(a), sa = MathF.Sin(a); int cols = Math.Max(3, (int)MathF.Round(2 * l0 / .14f)); V3 On(float t, float u, float v) { float l = l0 + (l1 - l0) * t, o = o0 + (o1 - o0) * t; return P(x + u * l * ca + o * sa, y0 + dy * t + v + .04f * u * u * u * u * (1 - t), z - u * l * sa + o * ca); }
                var low = On(.5f, 0, -1); var high = On(.5f, 0, 1); Face(b, On(0, -1, 0), On(0, 1, 0), On(1, 1, 0), On(1, -1, 0), high, s.Timber * .7f); Face(b, On(0, -1, .01f), On(0, 1, .01f), On(1, 1, .01f), On(1, -1, .01f), low, s.Roof * .66f); b.Beam(On(.02f, -1, -.01f), On(.02f, 1, -.01f), .035f, .045f, s.Timber * 1.1f);
                for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++) { float t0 = i / (float)rows - (i == 0 ? .05f : 0), tb = t0 + .42f / rows, t1 = MathF.Min(1, (i + 1.1f) / rows), e = .5f * (i % 2), u0 = MathF.Max(-1, -1 + 2f * (j - e) / cols), u1 = -1 + 2f * (j + 1 - e) / cols; if (j == cols - 1) u1 = 1; float um = (u0 + u1) / 2; var c = s.Roof * (.88f + .26f * MeshData.Hash(i * 3 + side, j)); Face(b, On(tb, u0, .045f), On(t1, u0, .02f), On(t1, u1, .02f), On(tb, u1, .045f), low, c); b.Triangle(On(tb, u0, .045f), On(tb, u1, .045f), On(t0, um, .052f), low, c); var ho = On(1, um, -.2f); Face(b, On(tb, u0, .045f), On(t0, um, .052f), On(t0, um, .015f), On(tb, u0, .008f), ho, c * .62f); Face(b, On(tb, u1, .045f), On(t0, um, .052f), On(t0, um, .015f), On(tb, u1, .008f), ho, c * .62f); }
                b.Limb(On(-.03f, 1, .05f), On(1, 1, .03f), .03f, .026f, s.Timber * 1.15f, 6);
            }
        }
        /// <summary>Stabwand zwischen Schwelle und Rähm mit runden Säulen an den Ecken; Mitte in x, z.</summary>
        public static void Boards(MeshData b, Style s, float x, float z, float w, float d, float y0, float y1)
        {
            float h = y1 - y0; b.At(x, y0, z).Box(w - .04f, h, d - .04f, s.Wall * .5f); for (int side = 0; side < 4; side++) { float len = (side % 2 == 0 ? w : d) - .05f, off = (side % 2 == 0 ? d : w) / 2 - .014f, a = side * MathF.PI / 2, ca = MathF.Cos(a), sa = MathF.Sin(a); int n = Math.Max(3, (int)MathF.Round(len / .1f)); for (int i = 0; i < n; i++) { float u = -len / 2 + (i + .5f) * len / n; b.At(x + u * ca + off * sa, y0, z - u * sa + off * ca, side * 90).Box(len / n * .92f, h, .03f, s.Wall * (.84f + .32f * MeshData.Hash(i * 3 + side, (int)(y0 * 20)))); } }
            b.At(x, y0, z).Box(w + .04f, .05f, d + .04f, s.Timber); b.At(x, y1 - .06f, z).Box(w + .04f, .06f, d + .04f, s.Timber); foreach (int p in Both) foreach (int q in Both) b.At(0, 0, 0).Limb(P(x + p * w / 2, y0 - .02f, z + q * d / 2), P(x + p * w / 2, y1 + .02f, z + q * d / 2), .042f, .038f, s.Timber * 1.15f, 8); b.At(0, 0, 0);
        }
        /// <summary>Ein Giebelbrett von u0 bis u1, oben nach der Dachneigung geschnitten.</summary>
        static void Slant(MeshData b, float x, float u0, float u1, float y, float z, float w, float rh, int face, Rgb c)
        {
            float H(float u) => rh * MathF.Max(0, 1 - MathF.Abs(u) / (w / 2)); var ins = P(x + (u0 + u1) / 2, y, z - face); b.At(0, 0, 0); void Part(float a, float e) { V3 p = P(x + a, y, z), q = P(x + e, y, z), r = P(x + e, y + H(e), z), t = P(x + a, y + H(a), z); b.Triangle(p, q, r, ins, c); b.Triangle(p, r, t, ins, c); } if (u0 < 0 && u1 > 0) { Part(u0, 0); Part(0, u1); } else Part(u0, u1);
        }
        /// <summary>Bretter in einem Giebeldreieck der Breite w; face: Blickrichtung +1 nach +Z, -1 nach -Z.</summary>
        public static void GableBoards(MeshData b, Style s, float x, float y, float z, float w, float rh, int face)
        {
            b.At(0, 0, 0).Triangle(P(x - w / 2, y, z - face * .02f), P(x + w / 2, y, z - face * .02f), P(x, y + rh, z - face * .02f), P(x, y, z - face), s.Gable * .55f); int n = Math.Max(4, (int)MathF.Round(w / .1f)); for (int i = 0; i < n; i++) { float u = -w / 2 + (i + .5f) * w / n, e = w / n * .46f; Slant(b, x, u - e, u + e, y - .01f, z + face * .015f, w, rh, face, s.Gable * (.86f + .28f * MeshData.Hash(i, 77 + face))); } b.At(0, 0, 0).Beam(P(x - w / 2, y, z + face * .02f), P(x + w / 2, y, z + face * .02f), .06f, .08f, s.Timber);
        }
        /// <summary>Haube über quadratischem Grundriss mit der halben Kante e.</summary>
        public static void Canopy(MeshData b, Style s, float e, float y, float h)
        {
            b.At(0, 0, 0); switch (s.Manner)
            {
                case Manner.Frankish:
                    {
                        h *= 1.22f; int rows = Math.Max(4, (int)(h / .13f)), cols = Math.Max(4, (int)MathF.Round(2 * e / .15f)); var ochre = new Rgb(0xC9963E, Mat.Tile); for (int side = 0; side < 4; side++) { float a = side * MathF.PI / 2, ca = MathF.Cos(a), sa = MathF.Sin(a); V3 On(float t, float u, float up) { float k = e * (1 - t) + .008f; return P(u * k * ca + k * sa, y + h * t + up, -u * k * sa + k * ca); } for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++) { float t0 = i / (float)rows, t1 = MathF.Min(1, (i + 1.1f) / rows), u0 = -1 + 2f * j / cols, u1 = -1 + 2f * (j + 1) / cols; int g = Math.Abs(j * 2 - cols + 1), m = (i * 2 + g) % 10; var c = (m < 2 ? ochre : s.Roof) * (.88f + .22f * MeshData.Hash(i * 5 + side, j)); Face(b, On(t0, u0, .03f), On(t1, u0, .012f), On(t1, u1, .012f), On(t0, u1, .03f), P(0, y - .5f, 0), c); Face(b, On(t0, u0, .03f), On(t0, u1, .03f), On(t0, u1, 0), On(t0, u0, 0), P(0, y + h, 0), c * .6f); } b.Limb(On(0, 1, .03f), On(1, 1, .02f), .03f, .016f, s.Roof * .75f, 6); if (e > .5f) { var o = On(.24f, 0, 0); var hold = new MeshData(); hold.At(0, 0, 0).Box(.2f, .2f, .3f, s.Wall); hold.At(0, .05f, .152f).Box(.09f, .12f, .01f, Glow); hold.At(0, 0, 0); foreach (int k in Both) { hold.Slab(P(k * .13f, .18f, -.16f), P(0, .34f, -.16f), P(0, .34f, .18f), P(k * .13f, .18f, .18f), .022f, P(0, 0, 0), s.Roof, s.Roof * .7f); hold.Triangle(P(-.1f, .2f, .15f), P(.1f, .2f, .15f), P(0, .33f, .15f), P(0, .2f, 0), s.Wall); } Turned(b, hold, o - P(sa * .08f, .02f, ca * .08f), side * 90); } }
                        b.At(0, y - .05f, 0).Box(e * 2 - .02f, .05f, e * 2 - .02f, s.Wall * 1.1f); b.At(0, y + h + .02f, 0).Blob(.04f, .04f, .04f, Gilt, 0, 0, 8); Lily(b, 0, y + h + .03f, 0, .2f + .14f * e, Gilt); break;
                    }
                case Manner.Stave:
                    {
                        float[] r = { e, e * .66f, e * .38f }, y0 = { 0, h * .36f, h * .66f }, up = { h * .32f, h * .27f, h * .5f }; for (int i = 0; i < 3; i++)
                        {
                            if (i > 0) { b.At(0, y + y0[i] - h * .1f, 0).Box(r[i] * 1.6f, h * .12f, r[i] * 1.6f, s.Wall * .8f); for (int k = 0; k < 4; k++) for (int j = -1; j <= 1; j++) b.At((k % 2 == 0 ? j * r[i] * .55f : (k - 2) * r[i] * .81f), y + y0[i] - h * .1f, k % 2 == 0 ? (k - 1) * r[i] * .81f : j * r[i] * .55f).Box(.03f, h * .11f, .03f, s.Timber * 1.3f); b.At(0, 0, 0); }
                            float q = i == 2 ? .001f : r[i + 1] * .8f; int rows = i == 0 ? 3 : 2, cols = Math.Max(3, (int)MathF.Round(2 * r[i] / .13f)); for (int side = 0; side < 4; side++) { float a = side * MathF.PI / 2, ca = MathF.Cos(a), sa = MathF.Sin(a), bot = y + y0[i], ri = r[i], hi = up[i]; V3 On(float t, float u, float v) { float k = ri + (q - ri) * t; return P(u * k * ca + k * sa, bot + hi * (t + .1f * MathF.Sin(MathF.PI * t)) + v + .05f * u * u * (1 - t), -u * k * sa + k * ca); } for (int m = 0; m < rows; m++) for (int j = 0; j < cols; j++) { float t0 = m / (float)rows, tb = (m + .4f) / rows, t1 = MathF.Min(1, (m + 1.1f) / rows), u0 = -1 + 2f * j / cols, u1 = -1 + 2f * (j + 1) / cols, um = (u0 + u1) / 2; var c = s.Roof * (.88f + .26f * MeshData.Hash(m * 3 + side, j)); var ins = P(0, bot - hi, 0); if (m == 0 && j == 0) { Face(b, On(0, -1, .004f), On(0, 1, .004f), On(1, 1, .004f), On(1, -1, .004f), ins, s.Roof * .66f); Face(b, On(.01f, -1, 0), On(.01f, 1, 0), On(1, 1, 0), On(1, -1, 0), P(0, bot + hi * 3, 0), s.Timber * .75f); } Face(b, On(tb, u0, .035f), On(t1, u0, .012f), On(t1, u1, .012f), On(tb, u1, .035f), ins, c); b.Triangle(On(tb, u0, .035f), On(tb, u1, .035f), On(t0, um, .04f), ins, c); var ho = On(1, um, -.1f); Face(b, On(tb, u0, .035f), On(t0, um, .04f), On(t0, um, .01f), On(tb, u0, .005f), ho, c * .62f); Face(b, On(tb, u1, .035f), On(t0, um, .04f), On(t0, um, .01f), On(tb, u1, .005f), ho, c * .62f); } b.Limb(On(0, 1, .03f), On(1, 1, .03f), .026f, .02f, s.Timber * 1.1f, 5); if (i == 0 && e > .3f) { var o = On(.04f, 1, .02f); var dir = P(o.X, 0, o.Z).Normalized(); Wyrm(b, o, (dir + P(0, .7f, 0)).Normalized(), (dir + P(0, .1f, 0)).Normalized(), .2f + .2f * e, s.Timber * 1.25f, Gilt); } }
                        }
                        b.At(0, y + h * 1.15f, 0).Lathe(8, Gilt, 1, 1, (.03f, -.03f), (.045f, .01f), (.03f, .045f), (.012f, .06f), (0, .17f)); break;
                    }
                default:
                    {
                        b.At(0, y - .05f, 0).Box(e * 2, .07f, e * 2, s.Wall * 1.1f); b.At(0, y + .02f, 0).Box(e * 1.94f, .02f, e * 1.94f, s.Roof * .92f); float r = e * .86f, drum = h * .26f; Prism(b, 0, y + .03f, 0, 8, 0, s.Roof * .95f, (r * 1.1f, 0), (r * 1.06f, drum * .3f), (r, drum * .4f)); b.At(0, y + .03f, 0).Lathe(20, s.Wall * 1.06f, 1, 1, (r * .98f, drum * .2f), (r * .98f, drum * .94f), (r * 1.04f, drum * .96f), (r * 1.04f, drum * 1.06f), (r * .9f, drum * 1.08f)); for (int i = 0; i < 8; i++) { float a = (i + .5f) * MathF.PI / 4; b.At(MathF.Sin(a) * r * .975f, y + .03f + drum * .42f, MathF.Cos(a) * r * .975f, a * 57.2958f).Box(r * .17f, drum * .42f, .02f, Glow); }
                        float rise = MathF.Max(r * .8f, h - drum); Dome(b, 0, y + .03f + drum * 1.06f, 0, r * 1.02f, rise, s.Roof, e > .4f ? 12 : 8, false); Alem(b, 0, y + .03f + drum * 1.06f + rise, 0, .16f + .2f * e); break;
                    }
            }
            b.At(0, 0, 0);
        }
        /// <summary>Pultdach nach Landesart von der Traufe (y0, z0) hinauf zur Wand (y1, z1), entlang X von x0 bis x1.</summary>
        public static void LeanTo(MeshData b, Style s, float x0, float x1, float z0, float y0, float z1, float y1)
        {
            var ins = P((x0 + x1) / 2, MathF.Min(y0, y1) - 1, (z0 + z1) / 2); b.At(0, 0, 0).Slab(P(x0, y0, z0), P(x1, y0, z0), P(x1, y1, z1), P(x0, y1, z1), .012f, ins, s.Timber * .8f, s.Timber * .8f); float len = MathF.Sqrt((z1 - z0) * (z1 - z0) + (y1 - y0) * (y1 - y0)), w = x1 - x0; V3 On(float t, float x, float up) => P(x, y0 + (y1 - y0) * t + up * MathF.Abs(z1 - z0) / len, z0 + (z1 - z0) * t - MathF.Sign(z1 - z0) * up * (y1 - y0) / len);
            if (s.Manner == Manner.Ottoman && !s.Homely) { b.Slab(On(-.03f, x0 - .01f, .012f), On(-.03f, x1 + .01f, .012f), On(1, x1 + .01f, .012f), On(1, x0 - .01f, .012f), .014f, ins, s.Roof, s.Roof * .8f); int k = Math.Max(2, (int)MathF.Round(w / .17f)); for (int i = 0; i <= k; i++) b.Limb(On(-.02f, x0 + w * i / k, .028f), On(1, x0 + w * i / k, .028f), .009f, .009f, s.Roof * .84f, 4); return; }
            int rows = Math.Max(2, (int)MathF.Round(len / .115f)), cols = Math.Max(3, (int)MathF.Round(w / .135f)); bool stave = s.Manner == Manner.Stave; var tile = s.Homely ? s.Tiles : s.Roof;
            for (int i = 0; i < rows; i++) for (int j = 0; j <= cols; j++)
                {
                    float off = stave ? .5f * (i % 2) : 0, a = MathF.Max(x0, x0 + w * (j - off) / cols), e = MathF.Min(x1, x0 + w * (j + 1 - off) / cols), m = (a + e) / 2; if (e - a < .02f) continue; float t0 = i / (float)rows - (i == 0 ? .04f : 0), tb = stave ? t0 + .4f / rows : t0, t1 = MathF.Min(1, (i + 1.1f) / rows); var c = (s.Manner == Manner.Frankish && !s.Homely && (i + j) % 4 == 0 ? new Rgb(0xBF8D3E, Mat.Tile) : tile) * (.84f + .3f * MeshData.Hash(i * 3 + 5, j)); Face(b, On(tb, a, .045f), On(t1, a, .022f), On(t1, e, .022f), On(tb, e, .045f), ins, c); if (stave) b.Triangle(On(tb, a, .045f), On(tb, e, .045f), On(t0, m, .05f), ins, c); else Face(b, On(t0, a, .045f), On(t0, e, .045f), On(t0, e, .008f), On(t0, a, .008f), On(1, m, 0), c * .6f);
                }
        }
        /// <summary>Setzt ein fertiges Teil gedreht ein.</summary>
        public static void Turned(MeshData b, MeshData part, V3 at, float yaw) { float a = yaw * MathF.PI / 180, c = MathF.Cos(a), s = MathF.Sin(a); V3 R(V3 p) => P(p.X * c + p.Z * s, p.Y, -p.X * s + p.Z * c); for (int i = 0; i + 2 < part.Pos.Count; i += 3) { V3 p = R(part.Pos[i]) + at, q = R(part.Pos[i + 1]) + at, r = R(part.Pos[i + 2]) + at, n = R(part.Nor[i]); b.Triangle(p, q, r, (p + q + r) * (1 / 3f) - n, part.Col[i]); } }
        /// <summary>Schornstein nach Landesart: Stein, hölzerner Rauchabzug oder Rohr mit durchbrochener Haube; reicht bis unter das Dach.</summary>
        public static void Chimney(MeshData b, Style s, float x, float y, float z, float h, float w = .24f)
        {
            if (s.Manner == Manner.Stave)
            {
                float lo = y - .35f, k = w * 1.25f; b.At(x, lo, z).Box(k, h + .22f, k, s.Wall * .8f); foreach (int p in Both) foreach (int q in Both) b.At(x + p * k / 2, lo, z + q * k / 2).Box(.04f, h + .3f, .04f, s.Timber * 1.2f); b.At(x, y + h - .16f, z).Box(k * 1.02f, .09f, k * 1.02f, Dark); b.At(0, 0, 0); foreach (int q in Both) b.Slab(P(x + q * k * .85f, y + h - .03f, z - k * .8f), P(x, y + h + .13f, z - k * .8f), P(x, y + h + .13f, z + k * .8f), P(x + q * k * .85f, y + h - .03f, z + k * .8f), .03f, P(x, y, z), s.Roof, s.Roof * .6f); b.Limb(P(x, y + h + .15f, z - k * .85f), P(x, y + h + .15f, z + k * .85f), .024f, .024f, s.Timber, 6); return;
            }
            if (s.Manner == Manner.Ottoman)
            {
                float lo = y - .55f, r = w * .52f; Prism(b, x, lo, z, 8, 0, new Rgb(0xE9DFCB, Mat.Plaster), (r, 0), (r * .86f, h + .4f), (r * 1.15f, h + .43f), (r * 1.15f, h + .47f), (r * .8f, h + .47f)); Prism(b, x, lo + h + .47f, z, 8, 0, new Rgb(0xE9DFCB, Mat.Plaster), (r * .8f, 0), (r * .8f, .12f), (r * 1.02f, .13f)); for (int i = 0; i < 8; i++) { float a = i * .7854f; b.At(x + MathF.Sin(a) * r * .8f, lo + h + .49f, z + MathF.Cos(a) * r * .8f, i * 45).Box(r * .3f, .085f, .012f, Dark); } Prism(b, x, lo + h + .6f, z, 8, 0, s.Roof, (r * 1.05f, 0), (r * .5f, .09f), (.006f, .2f)); return;
            }
            Chimney(b, x, y, z, h, w);
        }
    }
}
