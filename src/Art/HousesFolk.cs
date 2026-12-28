using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;
using static Grenzmark.Art.Ashlar;

namespace Grenzmark.Art
{
    /// <summary>Höfe an der Markthalle und Klöster der Franken, Wikinger und Osmanen.</summary>
    public static partial class Models
    {
        static readonly int[] Ends = { -1, 1 };
        static readonly Rgb RedMarble = new Rgb(0x9A5A4C, Mat.Plaster), Runestone = new Rgb(0xA3A19A, Mat.Rock), RuneRed = new Rgb(0xA8382A, Mat.Plaster), Stockfish = new Rgb(0xD2C6A2, Mat.Plain), Tulip = new Rgb(0xD8382E), Leafy = new Rgb(0x55863E);

        // ------------------------------------------------------------ Markthalle
        /// <summary>Was vor der Markthalle steht: Säulengang und Adlersäule, Runenstein und Fischgestell oder Brunnenhaus, Teppiche und Tulpen.</summary>
        static void Yard(MeshData b, Style s, Rgb team)
        {
            b.At(0, 0, 0); switch (s.Manner)
            {
                case Manner.Frankish:
                    // Säulengang vor der Westseite
                    b.Group(-1.56f, 0, .7f, -90); b.At(0, 0, -.2f).Box(1.36f, .07f, .52f, Rock * 1.05f); Arcade(b, -.62f, .62f, .07f, .7f, 0, 4, .1f, s.Wall * 1.08f, RedMarble, false, .032f); b.At(0, .62f, .055f).Box(1.34f, .03f, .02f, Brick); LeanTo(b, s, -.7f, .7f, .1f, .7f, -.52f, .94f); foreach (int q in Ends) b.At(0, 0, 0).Triangle(P(q * .66f, .7f, .04f), P(q * .66f, .7f, -.5f), P(q * .66f, .9f, -.5f), P(0, .7f, -.2f), s.Wall); b.At(0, .07f, -.32f).Box(.9f, .16f, .16f, Wood); b.Group();
                    // Porphyrsäule mit goldenem Adler
                    b.At(1.46f, -.02f, 1.46f).Box(.36f, .1f, .36f, Rock * 1.08f); b.At(1.46f, .08f, 1.46f).Box(.26f, .16f, .26f, Marble); b.At(1.46f, .24f, 1.46f).Lathe(14, RedMarble * .95f, 1, 1, (.085f, 0), (.085f, .03f), (.06f, .06f), (.056f, .3f), (.05f, .92f)); b.At(1.46f, 1.14f, 1.46f).Lathe(14, Marble, 1, 1, (.05f, 0), (.062f, .02f), (.06f, .05f), (.1f, .13f)); b.At(1.46f, 1.27f, 1.46f).Box(.22f, .045f, .22f, Marble); Eagle(b, 1.46f, 1.32f, 1.46f, 1); break;
                case Manner.Stave:
                    Runes(b, 1.48f, 1.48f, -24, 1); Rack(b, -1.46f, .12f, 1.2f); foreach (var (x, z, yaw, i) in new[] { (-1.085f, .28f, -90f, 0), (-1.085f, .775f, -90f, 1), (-1.085f, 1.2f, -90f, 2), (1.085f, .56f, 90f, 1), (1.085f, 1.22f, 90f, 2) }) Roundel(b, x, .8f, z, .125f, 1, i == 1 ? team.As(Mat.Planks) : Ochre, i == 2 ? new Rgb(0x34506E, Mat.Planks) : Chalk.As(Mat.Planks), i, yaw); break;
                default:
                    Fountain(b, s, 1.44f, 1.44f, 1); Carpets(b, -1.5f, .12f, 1.28f); foreach (int q in Ends) Tulips(b, q * .8f, 1.53f, .5f, .13f, q); Cypress(b, 1.62f, -1.45f, 1.5f, 3); break;
            }
            b.Group(); b.At(0, 0, 0);
        }
        /// <summary>Goldener Adler mit ausgebreiteten Schwingen; blickt nach +Z, steht auf y.</summary>
        static void Eagle(MeshData b, float x, float y, float z, float s)
        {
            var g = Gilt * 1.05f; V3 Q(float u, float v, float w) => P(x + u * s, y + v * s, z + w * s); b.At(x, y + .02f * s, z).Blob(.05f * s, .035f * s, .05f * s, g, 0, 0, 9); b.At(0, 0, 0).Tube(g, 8, (Q(0, .06f, -.03f), .02f * s, .02f * s), (Q(0, .12f, 0), .05f * s, .045f * s), (Q(0, .2f, .02f), .055f * s, .045f * s), (Q(0, .26f, .022f), .03f * s, .03f * s), (Q(0, .3f, .035f), .034f * s, .036f * s), (Q(0, .33f, .035f), .015f * s, .02f * s)); b.Limb(Q(0, .305f, .06f), Q(0, .285f, .105f), .015f * s, .002f, g * .85f, 6);
            foreach (int q in Ends)
            {
                // Handschwingen aus einzelnen Federn, nach außen länger
                b.Tube(g, 6, (Q(q * .03f, .22f, .0f), .03f * s, .022f * s), (Q(q * .11f, .28f, -.02f), .024f * s, .018f * s), (Q(q * .19f, .33f, -.03f), .012f * s, .012f * s)); for (int i = 0; i < 7; i++) { float t = i / 6f; V3 a = Q(q * (.04f + .15f * t), .215f + .115f * t, -.012f - .016f * t), e = Q(q * (.055f + .215f * t), .055f + .07f * t + .02f * MathF.Sin(t * 3), -.02f - .025f * t); var side = P(q * .016f * s, 0, 0); b.Slab(a - side, a + side, e + side * .7f, e - side * .7f, .007f * s, Q(0, .2f, .5f), g * (.9f + .1f * (i % 2)), g * .8f); }
                b.Limb(Q(q * .02f, .09f, .012f), Q(q * .024f, .035f, .03f), .014f * s, .009f * s, g * .9f, 5); b.Limb(Q(q * .012f, .1f, -.03f), Q(q * .035f, -.0f, -.09f), .022f * s, .02f * s, g * .92f, 5);
            }
            b.At(0, 0, 0);
        }
        /// <summary>Runenstein: ein Schlangenband mit Runen läuft am Rand entlang und schlingt sich in der Mitte zum Kreuz.</summary>
        static void Runes(MeshData b, float x, float z, float yaw, float s)
        {
            b.Group(x, 0, z, yaw); for (int i = 0; i < 6; i++) { float a = i * 1.047f; b.At(MathF.Cos(a) * .24f * s, -.05f, MathF.Sin(a) * .15f * s, i * 50).Block(.16f * s, .13f * s, .13f * s, Rock * (.86f + .1f * (i % 2)), i + 30, .15f); }
            (float u, float v)[] rim = { (-.2f, -.06f), (-.23f, .3f), (-.215f, .62f), (-.12f, .83f), (.03f, .9f), (.16f, .8f), (.225f, .55f), (.235f, .26f), (.2f, -.06f) }; b.At(0, 0, 0); foreach (int q in Ends) for (int i = 0; i + 1 < rim.Length; i++) b.Triangle(P(rim[i].u * s, rim[i].v * s, q * .062f * s), P(rim[i + 1].u * s, rim[i + 1].v * s, q * .062f * s), P(0, .4f * s, q * .078f * s), P(0, .4f * s, 0), Runestone * (.95f + .06f * MeshData.Hash(i, q + 3)));
            for (int i = 0; i + 1 < rim.Length; i++) { V3 A(int k, float w) => P(rim[k].u * s, rim[k].v * s, w * .062f * s); b.Triangle(A(i, -1), A(i, 1), A(i + 1, 1), P(0, .4f * s, 0), Runestone * .85f); b.Triangle(A(i, -1), A(i + 1, 1), A(i + 1, -1), P(0, .4f * s, 0), Runestone * .85f); }
            foreach (int q in Ends) b.Triangle(P(-.2f * s, -.06f * s, q * .062f * s), P(.2f * s, -.06f * s, q * .062f * s), P(0, .4f * s, q * .078f * s), P(0, .4f * s, 0), Runestone * .98f);
            // Schlangenband
            (float u, float v)[] band = { (-.05f, .16f), (-.13f, .13f), (-.175f, .22f), (-.185f, .42f), (-.165f, .6f), (-.09f, .755f), (.02f, .8f), (.125f, .71f), (.175f, .53f), (.185f, .32f), (.165f, .17f), (.09f, .115f), (.03f, .19f), (.05f, .3f) }; V3 B(int i, float up = 0) => P(band[i].u * s, band[i].v * s, (.072f + up) * s); b.At(0, 0, 0); for (int i = 0; i + 1 < band.Length; i++) { b.Beam(B(i), B(i + 1), .058f * s, .014f * s, RuneRed); if (i == 0 || i > 10) continue; for (int k = 0; k < 3; k++) { var o = V3.Mix(B(i), B(i + 1), (k + .5f) / 3); var d = (B(i + 1) - B(i)).Normalized(); var n = P(-d.Y, d.X, 0); b.Beam(o - n * (.021f * s) + P(0, 0, .009f * s), o + n * (.021f * s) + P(0, 0, .009f * s), .008f * s, .006f * s, Chalk); if ((i + k) % 2 == 0) b.Beam(o + n * (.012f * s) + P(0, 0, .009f * s), o + d * (.016f * s) + P(0, 0, .009f * s), .007f * s, .006f * s, Chalk); } }
            b.At(B(13).X, B(13).Y, B(13).Z).Blob(.034f * s, .042f * s, .012f * s, RuneRed * 1.1f, 0, 0, 8); b.At(B(13).X + .008f * s, B(13).Y + .012f * s, B(13).Z + .01f * s).Blob(.008f * s, .008f * s, .005f * s, Chalk, 0, 0, 5); b.At(0, 0, 0); foreach (var (u, v) in new[] { (.075f, 0f), (0f, .085f) }) { b.Beam(P((-u) * s, (.52f - v) * s, .078f * s), P(u * s, (.52f + v) * s, .078f * s), .034f * s, .012f * s, RuneRed); foreach (int q in Ends) b.At(q * u * s, (.52f + q * v) * s, .079f * s).Blob(.024f * s, .024f * s, .009f * s, RuneRed, 0, 0, 7); b.At(0, 0, 0); }
            for (int i = 0; i < 6; i++) b.At((.36f * MeshData.Hash(i, 51) - .18f) * s, .02f, (.1f + .05f * MeshData.Hash(i, 52)) * s).Blob(.035f * s, .03f * s, .03f * s, new Rgb(0x6E8848, Mat.Grass) * (.9f + .2f * MeshData.Hash(i, 53)), i, .2f, 6); b.Group();
        }
        /// <summary>Stockfisch an einem Gestell entlang Z.</summary>
        static void Rack(MeshData b, float x, float z0, float z1)
        {
            var pole = new Rgb(0x8A7458, Mat.Bark); foreach (float z in new[] { z0, (z0 + z1) / 2, z1 }) foreach (int q in Ends) b.At(0, 0, 0).Limb(P(x + q * .22f, -.03f, z), P(x - q * .035f, .92f, z + .02f * q), .022f, .017f, pole, 6); b.Limb(P(x, .84f, z0 - .1f), P(x, .84f, z1 + .1f), .02f, .018f, pole, 6); foreach (int q in Ends) b.Limb(P(x + q * .1f, .52f, z0 - .08f), P(x + q * .1f, .52f, z1 + .08f), .016f, .016f, pole, 6);
            int n = (int)((z1 - z0) / .075f); for (int i = 0; i <= n; i++) for (int k = 0; k < 3; k++) { float z = z0 + (z1 - z0) * (i + .2f * k) / (n + .5f), top = k == 0 ? .82f : .5f, u = k == 0 ? (i % 2 * 2 - 1) * .03f : (k * 2 - 3) * .1f, len = .17f + .05f * MeshData.Hash(i, k + 60); var c = Stockfish * (.82f + .3f * MeshData.Hash(i, k + 63)); DryCod(b, x + u, top, z, len * 1.15f, 90 * MeshData.Hash(i, k + 66), c); }
            b.At(0, 0, 0);
        }
        /// <summary>Brunnenhaus: achteckiges Becken mit Fliesen, schlanke Säulen, Bleidach mit weitem Rand und kleiner Kuppel.</summary>
        static void Fountain(MeshData b, Style s, float x, float z, float k)
        {
            Prism(b, x, -.04f, z, 8, 0, Rock * 1.12f, (.4f * k, 0), (.4f * k, .08f), (.33f * k, .08f), (.33f * k, .12f), (0, .12f)); Prism(b, x, .06f, z, 8, 0, Marble, (.21f * k, 0), (.21f * k, .19f * k), (.225f * k, .2f * k), (.225f * k, .23f * k), (.18f * k, .23f * k), (.18f * k, .19f * k)); b.At(x, .06f + .2f * k, z).Cone(.19f * k, .19f * k, .004f, 12, Pool); b.At(x, .06f + .19f * k, z).Lathe(8, Marble, 1, 1, (.05f * k, 0), (.02f * k, .04f * k), (.02f * k, .1f * k), (.07f * k, .13f * k), (.06f * k, .13f * k), (0, .115f * k));
            for (int i = 0; i < 8; i++)
            {
                float a = i * MathF.PI / 4, e = a + MathF.PI / 8, w = a - MathF.PI / 8, R = .3f * k / MathF.Cos(MathF.PI / 8); b.At(x + MathF.Sin(a) * .214f * k, .1f, z + MathF.Cos(a) * .214f * k, i * 45).Box(.12f * k, .12f * k, .006f, i % 2 == 0 ? Faience : Cobalt); b.At(x + MathF.Sin(a) * .219f * k, .1f + .06f * k, z + MathF.Cos(a) * .219f * k, i * 45).Blob(.03f * k, .03f * k, .004f, Chalk, 0, 0, 7); b.At(x + MathF.Sin(a) * .226f * k, .06f + .17f * k, z + MathF.Cos(a) * .226f * k).Blob(.01f, .01f, .016f, Brass, 0, 0, 5);
                b.At(x + MathF.Sin(e) * R, .06f, z + MathF.Cos(e) * R).Lathe(8, Marble * 1.03f, 1, 1, (.03f * k, 0), (.03f * k, .03f * k), (.019f * k, .045f * k), (.017f * k, .48f * k), (.032f * k, .52f * k), (.032f * k, .55f * k));
                // Bogen zwischen zwei Säulen
                V3 p = P(MathF.Sin(w) * R, 0, MathF.Cos(w) * R), q = P(MathF.Sin(e) * R, 0, MathF.Cos(e) * R); float len = (q - p).Length(); var arc = Arc(len - .04f * k, true, 2); float rise = Grenzmark.Art.Ashlar.Rise(len - .04f * k, true) * .62f; V3 At(float t, float y) => P(x, .06f + .54f * k + y, z) + V3.Mix(p, q, .5f + t / len); b.At(0, 0, 0); var half = P(MathF.Sin(a), 0, MathF.Cos(a)) * (.018f * k); for (int j = 0; j + 1 < arc.Length; j++) { float y0 = arc[j].Y / Grenzmark.Art.Ashlar.Rise(len - .04f * k, true) * rise, y1 = arc[j + 1].Y / Grenzmark.Art.Ashlar.Rise(len - .04f * k, true) * rise; Panel(b, At(arc[j].X, y0), At(arc[j + 1].X, y1), At(arc[j + 1].X, .17f * k), At(arc[j].X, .17f * k), half, j % 2 == 0 ? Marble : Brick); }
            }
            float top = .06f + .7f * k; Prism(b, x, top, z, 8, 0, s.Timber, (.3f * k, 0), (.44f * k, .01f), (.44f * k, .025f), (0, .03f)); Prism(b, x, top + .025f, z, 8, 0, s.Roof, (.46f * k, -.012f), (.46f * k, .008f), (.24f * k, .11f * k), (.2f * k, .12f * k)); b.At(x, top + .13f * k, z).Lathe(16, s.Wall * 1.1f, 1, 1, (.19f * k, 0), (.19f * k, .06f * k), (.205f * k, .065f * k), (.205f * k, .08f * k), (.17f * k, .08f * k)); Dome(b, x, top + .21f * k, z, .195f * k, .17f * k, s.Roof, 8, false); Alem(b, x, top + .38f * k, z, .2f * k); b.At(0, 0, 0);
        }
        /// <summary>Drei Knüpfteppiche über einer Stange entlang Z.</summary>
        static void Carpets(MeshData b, float x, float z0, float z1)
        {
            foreach (float z in new[] { z0, (z0 + z1) / 2, z1 }) { b.At(0, 0, 0).Limb(P(x, -.03f, z), P(x, .7f, z), .024f, .02f, DarkWood, 7); b.At(x, .71f, z).Blob(.03f, .03f, .03f, Gilt, 0, 0, 7); b.At(x, -.03f, z).Box(.2f, .06f, .07f, DarkWood); } b.At(0, 0, 0).Limb(P(x, .66f, z0 - .04f), P(x, .66f, z1 + .04f), .018f, .018f, DarkWood * 1.2f, 7);
            Rgb[] field = { new Rgb(0xA8322E, Mat.Cloth), new Rgb(0x274C7E, Mat.Cloth), new Rgb(0xB4702E, Mat.Cloth), new Rgb(0x8E2436, Mat.Cloth) }, edge = { new Rgb(0x23406E, Mat.Cloth), new Rgb(0xB23A30, Mat.Cloth), new Rgb(0x6E2430, Mat.Cloth), new Rgb(0x2E6E66, Mat.Cloth) }; var cream = new Rgb(0xE8D8B4, Mat.Cloth); var gold = new Rgb(0xD9A53E, Mat.Cloth); float w = (z1 - z0) / 4 - .03f;
            for (int i = 0; i < 4; i++)
            {
                float z = z0 + (z1 - z0) * (i + .5f) / 4; foreach (int q in Ends)
                {
                    float low = q < 0 ? .09f : .2f; V3 A(float u, float t, float o) { float y = .68f + (low - .68f) * t; return P(x + q * (.022f + .035f * t + o), y, z + u * w / 2); } void Quad(float u0, float u1, float t0, float t1, float o, Rgb c) { V3 p = A(u0, t0, o), r = A(u1, t0, o), k = A(u1, t1, o), l = A(u0, t1, o), ins = P(x - q, .4f, z); b.Triangle(p, r, k, ins, c); b.Triangle(p, k, l, ins, c); ins = P(x + q, .4f, z); if (o == 0) { b.Triangle(p, r, k, ins, c * .7f); b.Triangle(p, k, l, ins, c * .7f); } }
                    b.At(0, 0, 0); Quad(-1, 1, 0, 1, 0, edge[i]); Quad(-.86f, .86f, .04f, .95f, .003f, cream); Quad(-.78f, .78f, .06f, .93f, .005f, edge[(i + 1) % 4]); Quad(-.62f, .62f, .1f, .89f, .007f, field[i]); int m = 3; for (int j = 0; j < m; j++) { float t = .1f + .79f * (j + .5f) / m, r = .11f; V3 c = A(0, t, .012f), n = A(0, t - r, .01f), e = A(.5f, t, .01f), so = A(0, t + r, .01f), we = A(-.5f, t, .01f), ins = P(x - q, .4f, z); var k = j % 2 == 0 ? gold : cream; b.Triangle(n, e, c, ins, k); b.Triangle(e, so, c, ins, k); b.Triangle(so, we, c, ins, k); b.Triangle(we, n, c, ins, k); V3 G(V3 v) => c + (v - c) * .5f + P(q * .003f, 0, 0); b.Triangle(G(n), G(e), G(c), ins, edge[i]); b.Triangle(G(e), G(so), G(c), ins, edge[i]); b.Triangle(G(so), G(we), G(c), ins, edge[i]); b.Triangle(G(we), G(n), G(c), ins, edge[i]); }
                    for (int j = 0; j < 7; j++) b.Beam(A(-.9f + .3f * j, 1, 0), A(-.9f + .3f * j, 1, 0) - P(0, .035f, 0), .008f, .006f, cream);
                }
                b.At(0, 0, 0).Limb(P(x, .675f, z - w / 2), P(x, .675f, z + w / 2), .026f, .026f, edge[i], 7);
            }
            b.At(0, 0, 0);
        }
        /// <summary>Beet mit Tulpen, eingefasst von Stein.</summary>
        static void Tulips(MeshData b, float x, float z, float w, float d, int seed)
        {
            b.At(x, -.02f, z).Box(w, .09f, d, Rock * 1.1f); b.At(x, .065f, z).Box(w - .05f, .012f, d - .05f, new Rgb(0x5E4632, Mat.Dirt)); int n = Math.Max(4, (int)(w / .05f)); Rgb[] c = { Tulip, new Rgb(0xE8C24A), Tulip * 1.15f, new Rgb(0xE07A9A), new Rgb(0xF0E8DC) };
            for (int i = 0; i < n; i++) for (int j = 0; j < 2; j++) { float u = x - w / 2 + .04f + (w - .08f) * (i + .5f * j) / (n - .5f), v = z + (j - .5f) * d * .42f, h = .085f + .035f * MeshData.Hash(i + seed * 9, j + 80); b.At(0, 0, 0).Limb(P(u, .07f, v), P(u, .07f + h, v), .005f, .004f, Leafy, 4); b.At(u, .075f + h, v).Lathe(5, c[(i + j * 2 + seed + 5) % 5], 1, 1, (.004f, -.012f), (.016f, 0), (.017f, .016f), (.009f, .034f)); if ((i + j) % 2 == 0) b.At(0, 0, 0).Triangle(P(u - .008f, .07f, v), P(u + .008f, .07f, v), P(u + .03f, .07f + h * .7f, v + .01f), P(u, .1f, v - 1), Leafy * 1.1f); b.At(0, 0, 0).Triangle(P(u, .07f, v - .008f), P(u, .07f, v + .008f), P(u - .028f, .07f + h * .75f, v), P(u + 1, .1f, v), Leafy); }
            b.At(0, 0, 0);
        }
        /// <summary>Rheinischer Rautenhelm über quadratischem Turm: vier Giebel, vier Rauten, eine Spitze.</summary>
        static void RhenishHelm(MeshData b, Style s, float x, float y, float z, float e, float g, float round)
        {
            b.At(0, 0, 0); for (int f = 0; f < 4; f++)
            {
                float a = f * MathF.PI / 2, ca = MathF.Cos(a), sa = MathF.Sin(a); V3 At(float u, float v, float w) => P(x + u * ca + w * sa, y + v, z - u * sa + w * ca); V3 c = At(-e, 0, e), g0 = At(0, g, e), g1 = At(-e, g, 0), top = P(x, y + 2 * g, z); var ins = P(x, y - g, z); b.Triangle(At(-e, 0, e), At(e, 0, e), g0, P(x, y, z), s.Wall); const int n = 6; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { V3 R(float p, float q) => c + (g0 - c) * p + (g1 - c) * q; float p0 = i / (float)n, p1 = (i + 1f) / n, q0 = j / (float)n, q1 = (j + 1f) / n; var up = P(0, .012f, 0) + (c - P(x, y, z)).Normalized() * .012f; var k = ((i + j) % 4 == 0 ? new Rgb(.324f, .206f, .060f, Mat.Tile) : s.Roof) * (.9f + .2f * MeshData.Hash(i * 7 + f, j)); k = k.As(Mat.Clay); b.Triangle(R(p0, q0) + up, R(p1, q0) + up, R(p1, q1) + up, ins, k); b.Triangle(R(p0, q0) + up, R(p1, q1) + up, R(p0, q1) + up, ins, k); }
                b.Beam(c, g0 + P(0, .02f, 0), .05f, .05f, s.Wall * 1.12f); b.Beam(At(e, 0, e), g0 + P(0, .02f, 0), .05f, .05f, s.Wall * 1.12f); b.Limb(g0 + P(0, .015f, 0), top, .02f, .014f, s.Roof * .75f, 5); b.Limb(c, top, .016f, .012f, s.Roof * .8f, 5); b.Group(x + sa * (e + .004f), 0, z + ca * (e + .004f), f * 90); Hoop(b, 0, y + g * .4f, .004f, round, round * .4f, s.Wall * 1.15f, 9); b.At(0, y + g * .4f, 0, 0, 90).Cone(round, round, .006f, 9, Glazing); b.Group(); b.At(0, 0, 0);
            }
        }

        // ------------------------------------------------------------ Klöster
        /// <summary>Stockfisch: ausgenommener Dorsch ohne Kopf, am Schwanz aufgehängt; der Rücken ist dunkler als der Bauch.</summary>
        static void DryCod(MeshData b, float x, float top, float z, float len, float yaw, Rgb c)
        {
            float a = yaw * MathF.PI / 180; var side = P(MathF.Cos(a), 0, -MathF.Sin(a)); var face = P(MathF.Sin(a), 0, MathF.Cos(a)); V3 At(float s, float h, float f) => P(x, top, z) + side * (s * len) + P(0, -h * len, 0) + face * (f * len);
            (float h, float w, float d)[] p = { (.13f, .016f, .012f), (.32f, .050f, .026f), (.56f, .100f, .036f), (.80f, .122f, .034f), (.97f, .070f, .018f) }; int m = MeshData.Coarse ? 4 : 7; var g = new V3[p.Length, m + 1]; for (int i = 0; i < p.Length; i++) for (int j = 0; j <= m; j++) { float q = j * MathF.PI * 2 / m; g[i, j] = At(MathF.Cos(q) * p[i].w, p[i].h, MathF.Sin(q) * p[i].d * (MathF.Sin(q) > 0 ? .55f : 1)); }
            var ins = At(0, .6f, 0); for (int i = 0; i + 1 < p.Length; i++) for (int j = 0; j < m; j++) { var k = c * (j * 2 >= m ? .66f : 1.02f); var o = (g[i, j] + g[i + 1, j + 1]) * .5f; var mid = P(ins.X, o.Y, ins.Z); b.Triangle(g[i, j], g[i, j + 1], g[i + 1, j + 1], mid, k); b.Triangle(g[i, j], g[i + 1, j + 1], g[i + 1, j], mid, k); }
            foreach (int s in Ends) b.Blade(At(0, .14f, 0), At(s * .035f, .06f, 0), At(s * .085f, -.02f, .01f), side, len * .020f, len * .034f, face, c * .72f); b.At(0, 0, 0).Limb(At(0, .16f, 0), At(0, .02f, 0), .0035f, .0035f, Rope, 4);
        }
        /// <summary>Eine Staude im Kräuterbeet: Salbei, Lavendel mit Blütenähren, blühendes Johanniskraut oder Petersilie.</summary>
        static void Herb(MeshData b, float x, float z, int kind, int seed)
        {
            float R(int i, int j) => MeshData.Hash(seed * 29 + i, j + 560); Rgb[] leaf = { new Rgb(.190f, .235f, .150f, Mat.Grass), new Rgb(.165f, .200f, .140f, Mat.Grass), new Rgb(.150f, .205f, .070f, Mat.Grass), new Rgb(.085f, .165f, .050f, Mat.Grass) }; var c = leaf[kind]; int n = MeshData.Coarse ? 5 : 13;
            for (int i = 0; i < n; i++) { float a = i * 2.39996f + seed, q = MathF.Sqrt((i + .5f) / n), l = (MeshData.Coarse ? .050f : .034f) * (.8f + .5f * R(i, 1)); var d = P(MathF.Cos(a), 0, MathF.Sin(a)); Leaflet(b, P(x, .092f, z) + d * (.026f * q) + P(0, .036f * (1 - q * q) * (1 + .5f * R(i, 2)), 0), (d * (.4f + q) + P(0, .75f - .5f * q, 0)).Normalized(), (P(0, 1, 0) + d * .35f).Normalized(), l, c * (.75f + .5f * R(i, 3))); }
            if (!MeshData.Coarse && (kind == 1 || kind == 2)) for (int i = 0; i < 5; i++) { float a = i * 2.39996f + seed, h = .055f + .030f * R(i, 4); var foot = P(x + MathF.Cos(a) * .014f, .107f, z + MathF.Sin(a) * .014f); var top = foot + P(MathF.Cos(a) * .016f, h, MathF.Sin(a) * .016f); b.Blade(foot, V3.Mix(foot, top, .5f), top, P(-MathF.Sin(a), 0, MathF.Cos(a)), .0018f, .0014f, P(0, 1, 0), c); if (kind == 1) b.Limb(V3.Mix(foot, top, .55f), top + P(0, .010f, 0), .0050f, .0022f, new Rgb(.215f, .165f, .340f, Mat.Grass) * (.85f + .4f * R(i, 5)), 4); else b.At(top.X, top.Y, top.Z).Lathe(5, new Rgb(.520f, .400f, .060f, Mat.Grass), 1, 1, (0, 0), (.0095f, .004f), (0, .006f)); b.At(0, 0, 0); }
        }
        /// <summary>Kräuterbeet mit Holzeinfassung.</summary>
        static void Herbs(MeshData b, float x, float z, float w, float d, int n)
        {
            b.At(x, .01f, z).Box(w, .084f, d, new Rgb(.150f, .108f, .072f, Mat.Dirt)); foreach (int e in Ends) { b.At(x, .01f, z + e * d / 2).Box(w + .02f, .096f, .02f, Wood * .8f); b.At(x + e * w / 2, .01f, z).Box(.02f, .096f, d + .02f, Wood * .8f); } int cols = Math.Max(2, (int)(w / .088f)), rows = Math.Max(2, (int)(d / .1f)); for (int i = 0; i < cols; i++) for (int j = 0; j < rows; j++) Herb(b, x - w / 2 + w * (i + .5f) / cols, z - d / 2 + d * (j + .5f) / rows, (n + j) % 4, n * 31 + i * 7 + j); b.At(0, 0, 0);
        }
        static void BellAt(Model m, float x, float y, float z, float s = 1)
        {
            var bell = Mover(m, x, y, z, Motion.Sway, 4); bell.Lathe(14, Bronze * 1.15f, 1, 1, (0, -.05f * s), (.035f * s, -.055f * s), (.06f * s, -.09f * s), (.075f * s, -.17f * s), (.1f * s, -.25f * s), (.115f * s, -.27f * s), (.1f * s, -.268f * s), (.06f * s, -.2f * s)); bell.At(0, 0, 0).Limb(P(0, 0, 0), P(0, -.06f * s, 0), .018f * s, .018f * s, DarkWood, 6); bell.Limb(P(0, -.12f * s, 0), P(0, -.28f * s, 0), .008f * s, .016f * s, Iron * .6f, 6);
        }
        /// <summary>Glockenhaus: gespreizte Beine, offene Glockenstube, gestaffelte Haube.</summary>
        static void Belfry(Model m, MeshData b, Style s, float x, float z, float k)
        {
            b.At(x, -.05f, z).Box(.62f * k, .12f, .62f * k, Rock * .92f); b.At(0, 0, 0); V3 K(float u, float y, float w) => P(x + u * k, y * k, z + w * k); foreach (int p in Ends) foreach (int q in Ends) { b.Beam(K(p * .29f, .02f, q * .29f), K(p * .19f, 1.36f, q * .19f), .06f * k, .06f * k, s.Timber * 1.2f); b.At(x + p * .19f * k, 1.36f * k, z + q * .19f * k).Box(.055f * k, .44f * k, .055f * k, s.Timber * 1.2f); b.At(0, 0, 0); }
            for (int f = 0; f < 4; f++)
            {
                float a = f * MathF.PI / 2, ca = MathF.Cos(a), sa = MathF.Sin(a); V3 At(float u, float y, float w) => K(u * ca + w * sa, y, -u * sa + w * ca); float W(float y) => .29f - .075f * y; int n = k > 1.1f ? 9 : 7; for (int i = 0; i < n; i++) { float u = (i - (n - 1) / 2f) / (n / 2f); b.Beam(At(u * W(.1f), .08f, W(.1f)), At(u * W(.95f), .95f, W(.95f)), .48f * k / n, .025f, s.Wall * (.86f + .3f * MeshData.Hash(i, f + 90))); }
                b.Beam(At(-W(.95f), .95f, W(.95f)), At(W(.95f), .95f, W(.95f)), .05f * k, .06f * k, s.Timber); foreach (int q in Ends) b.Beam(At(q * W(.98f), .98f, W(.98f)), At(-q * W(1.32f), 1.34f, W(1.32f)), .035f * k, .04f * k, s.Timber * 1.2f); b.Beam(At(-.22f, 1.37f, .2f), At(.22f, 1.37f, .2f), .05f * k, .06f * k, s.Timber); b.Beam(At(-.22f, 1.78f, .19f), At(.22f, 1.78f, .19f), .05f * k, .06f * k, s.Timber);
            }
            b.At(x, 1.37f * k, z).Box(.42f * k, .03f, .42f * k, s.Wall); b.At(0, 0, 0).Beam(K(-.19f, 1.75f, 0), K(.19f, 1.75f, 0), .045f * k, .045f * k, DarkWood); b.Group(x, 0, z); Pyramid(b, s, .31f * k, 1.82f * k, .74f * k); b.Group(); b.At(0, 0, 0); BellAt(m, x, 1.74f * k, z, .95f * k);
        }
        /// <summary>Kloster der Wikinger: Stabkapelle mit Laubengang, freistehendes Glockenhaus, Langhaus unter Grassoden, Feldsteinmauer mit geschnitztem Tor.</summary>
        static void StaveAbbey(Model m, MeshData b, Rgb team)
        {
            var s = Of((int)Faction.Wikinger); var h = s; h.Homely = true; Paving(b, -1.42f, -1.42f, 1.42f, 1.42f, 71, .33f); const float cx = .22f, cz = -.86f;
            // Kapelle: Laubengang ringsum, Schiff, Chor und Dachreiter
            b.Group(cx, 0, cz, 90); b.At(0, 0, 0).Box(1.24f, .08f, 1.6f, Rock * .9f); foreach (int q in Ends) { LeanToAt(b, s, q * .62f, .4f, q * .4f, .58f, -.8f, .8f); for (int i = 0; i <= 6; i++) { float z = -.76f + i * .2533f; b.At(0, 0, 0).Limb(P(q * .585f, .06f, z), P(q * .585f, .41f, z), .021f, .019f, s.Timber * 1.25f, 7); b.At(q * .585f, .38f, z).Blob(.032f, .016f, .032f, Gilt, 0, 0, 7); } b.At(q * .585f, .06f, 0).Box(.03f, .15f, 1.52f, s.Wall); } b.Group();
            foreach (int q in Ends) { b.Group(cx + q * .8f, 0, cz, q * 90); LeanTo(b, s, -.6f, .6f, .03f, .4f, -.18f, .58f); for (int i = 0; i <= 4; i++) { float x = -.56f + i * .28f; b.At(0, 0, 0).Limb(P(x, .06f, 0), P(x, .41f, 0), .021f, .019f, s.Timber * 1.25f, 7); } if (q > 0) b.At(0, .06f, 0).Box(1.1f, .15f, .03f, s.Wall); b.Group(); }
            b.Group(cx, 0, cz, 90); Walls(b, s, .8f, 1.24f, .92f, .92f, 51, .04f); Roof(b, s, .8f, 1.24f, .96f, .92f, .13f); foreach (int q in Ends) foreach (float z in new[] { -.4f, 0, .4f }) Window(b, s, q * .405f, .68f, z, q * 90, .1f, .15f, false); b.Group();
            // Dachreiter in zwei Stufen
            b.At(cx, 1.62f, cz).Box(.36f, .46f, .36f, s.Wall); foreach (int p in Ends) foreach (int q in Ends) b.At(0, 0, 0).Limb(P(cx + p * .18f, 1.6f, cz + q * .18f), P(cx + p * .18f, 2.1f, cz + q * .18f), .026f, .024f, s.Timber * 1.2f, 7); for (int f = 0; f < 4; f++) { float a = f * MathF.PI / 2; Window(b, s, cx + MathF.Sin(a) * .182f, 1.84f, cz + MathF.Cos(a) * .182f, f * 90, .09f, .13f, false); } b.Group(cx, 0, cz); Pyramid(b, s, .29f, 2.06f, .72f); b.Group(); b.At(0, 0, 0);
            // Portal im Westen unter eigenem Giebel
            b.Group(cx - .86f, 0, cz, -90); Door(b, s, 0, .06f, -.02f, 0, .24f, .42f); foreach (int q in Ends) b.At(0, 0, 0).Limb(P(q * .24f, 0, .16f), P(q * .24f, .56f, .16f), .028f, .024f, s.Timber * 1.25f, 7); b.Group();
            b.Group(cx - .82f, 0, cz, 90); b.At(0, 0, 0); Roof(b, s, .5f, .42f, .56f, .34f, .06f); b.Triangle(P(-.24f, .57f, -.2f), P(.24f, .57f, -.2f), P(0, .87f, -.2f), P(0, .7f, 1), s.Gable); b.Group();
            const float tx = -1.02f, tz = -.18f; Belfry(m, b, s, tx, tz, 1);
            // Langhaus der Mönche unter Gras, mit Rauchloch
            b.Group(1.06f, 0, .42f); Walls(b, h, .56f, 1.42f, .42f, .42f, 57); Roof(b, h, .56f, 1.42f, .42f, .42f, .1f); Door(b, h, 0, .04f, .715f, 0, .2f, .34f); foreach (float z in new[] { -.42f, .0f, .42f }) Window(b, h, -.285f, .16f, z, -90, .12f, .14f, false); b.Group(); Chimney(b, s, 1.06f, .72f, .1f, .26f, .13f); m.Smoke.Add(P(1.06f, 1.12f, .1f));
            // Garten: Beete, Steinkreuz, Apfelbaum
            Herbs(b, -.26f, .22f, .5f, .3f, 0); Herbs(b, .32f, .22f, .5f, .3f, 1); Herbs(b, -.26f, .76f, .5f, .3f, 2); Herbs(b, .32f, .76f, .5f, .3f, 3); HighCross(b, .03f, .49f, .62f); Tree(b, -.86f, 0, .72f, .82f, 8); Runes(b, -1.2f, .34f, 74, .62f);
            // Mauer aus Feldsteinen, Tor mit Drachen
            foreach (var (x0, x1) in new[] { (-1.38f, -.5f), (.2f, .78f) }) { int n = (int)((x1 - x0) / .15f); for (int i = 0; i < n; i++) for (int j = 0; j < 2; j++) b.At(x0 + (x1 - x0) * (i + .5f + .3f * j) / n, -.04f + j * .13f, 1.26f, 6 * MeshData.Hash(i, j) - 3).Block((x1 - x0) / n * 1.04f, .16f, .17f - .03f * j, Rock * (.84f + .24f * MeshData.Hash(i, j + 70)), i * 3 + j, .16f); } b.At(0, 0, 0);
            foreach (int q in Ends) { b.Limb(P(-.15f + q * .3f, -.05f, 1.26f), P(-.15f + q * .3f, .74f, 1.26f), .05f, .044f, s.Timber * 1.25f, 9); b.At(-.15f + q * .3f, .3f, 1.26f).Lathe(9, Gilt, 1, 1, (.045f, 0), (.058f, .004f), (.058f, .035f), (.045f, .04f)); b.At(0, 0, 0); Drape(b, -.15f + q * .3f, .66f, 1.3f, team, .3f); } b.Group(-.15f, 0, 1.26f); Roof(b, s, .74f, .3f, .72f, .34f, .07f); b.Group(); Lantern(m, -.15f, .7f, 1.32f); Banner(b, 1.32f, 0, 1.34f, team, 1.05f); Fence(b, P(-1.38f, 0, .9f), P(-1.38f, 0, 1.2f), s.Timber, .24f);
            Blazes(m, P(cx + .3f, 1.5f, cz), P(cx - .3f, 1.3f, cz + .2f), P(1.06f, .8f, .5f), P(tx, 1.7f, tz)); m.Height = 2.9f; b.Group(); b.At(0, 0, 0);
        }
        /// <summary>Hochkreuz mit Ring, die Arme mit Flechtband.</summary>
        static void HighCross(MeshData b, float x, float z, float h)
        {
            var c = Runestone; b.At(x, -.03f, z).Box(h * .42f, h * .13f, h * .34f, c * .9f, .8f); b.At(x, h * .08f, z).Box(h * .17f, h * .6f, h * .12f, c, .82f); float y = h * .72f; b.At(0, 0, 0).Beam(P(x - h * .24f, y, z), P(x + h * .24f, y, z), h * .11f, h * .13f, c * 1.04f); b.Beam(P(x, y - h * .1f, z), P(x, h, z), h * .13f, h * .11f, c * 1.04f); Hoop(b, x, y, z, h * .17f, h * .045f, c, 12); foreach (int q in Ends) for (int i = 0; i < 5; i++) b.At(x + (i % 2 == 0 ? -1 : 1) * h * .025f, h * (.16f + .1f * i), z + q * h * .056f).Blob(h * .035f, h * .035f, h * .012f, c * 1.18f, 0, 0, 6); b.At(0, 0, 0);
        }
        /// <summary>Derwischkloster der Osmanen: Moschee mit Vorhalle und Minarett, Zellen unter kleinen Kuppeln, Brunnenhaus und Zypressen im ummauerten Hof.</summary>
        static void Tekke(Model m, MeshData b, Rgb team)
        {
            var s = Of((int)Faction.Osmanen); var st = s.Wall; Paving(b, -1.42f, -1.42f, 1.42f, 1.42f, 83, .33f); const float cx = .06f, cz = -.76f, half = .56f; float top = .98f;
            // Gebetssaal: Würfel, darüber achteckiger Tambour und Kuppel
            b.At(cx, -.05f, cz).Box(half * 2, top + .05f, half * 2, st); Stripes(b, cx, cz, half * 2, half * 2, .12f, top - .1f, .145f); b.At(cx, top - .08f, cz).Box(half * 2 + .03f, .03f, half * 2 + .03f, Brick); b.At(cx, top - .05f, cz).Box(half * 2 + .1f, .07f, half * 2 + .1f, st * 1.1f); b.At(cx, top + .02f, cz).Box(half * 2, .03f, half * 2, s.Roof * .92f);
            for (int f = 0; f < 4; f++) { float a = f * MathF.PI / 2; b.Group(cx + MathF.Sin(a) * half, 0, cz + MathF.Cos(a) * half, f * 90); foreach (int i in new[] { -1, 0, 1 }) { if (f != 0) Window(b, s, i * .32f, .2f, .004f, 0, .17f, .28f, false); Window(b, s, i * .32f, .62f, .004f, 0, .12f, .2f, false); } b.Group(); }
            Prism(b, cx, top + .04f, cz, 8, 0, st * 1.04f, (half * .99f, 0), (half * .99f, .16f), (half * 1.03f, .165f), (half * 1.03f, .2f), (half * .9f, .2f)); for (int i = 0; i < 8; i++) { float a = i * MathF.PI / 4; Window(b, s, cx + MathF.Sin(a) * half * .99f, top + .06f, cz + MathF.Cos(a) * half * .99f, i * 45, .1f, .13f, false); float e = a + MathF.PI / 8; b.At(cx + MathF.Sin(e) * half * 1.07f, top + .04f, cz + MathF.Cos(e) * half * 1.07f).Lathe(8, st * 1.08f, 1, 1, (.05f, 0), (.045f, .26f), (.058f, .27f), (.058f, .295f), (0, .295f)); Dome(b, cx + MathF.Sin(e) * half * 1.07f, top + .335f, cz + MathF.Cos(e) * half * 1.07f, .054f, .07f, s.Roof, 0, true); }
            Dome(b, cx, top + .24f, cz, half * .98f, .5f, s.Roof, 16, false); Alem(b, cx, top + .73f, cz, .36f); foreach (int p in Ends) foreach (int q in Ends) { b.At(cx + p * (half - .09f), top + .04f, cz + q * (half - .09f)).Lathe(10, st * 1.08f, 1, 1, (.085f, 0), (.085f, .1f), (.1f, .11f), (.1f, .13f)); Dome(b, cx + p * (half - .09f), top + .17f, cz + q * (half - .09f), .095f, .1f, s.Roof, 0, true); }
            // Vorhalle mit drei Kuppeln auf Säulen
            float pz = cz + half + .3f; b.Group(cx, 0, pz); Arcade(b, -half, half, .02f, .62f, 0, 3, .08f, st * 1.06f, Marble, true, .03f); b.Group(); foreach (int q in Ends) { b.Group(cx + q * half, 0, cz + half + .15f, q * 90); Arcade(b, -.15f, .15f, .02f, .62f, 0, 1, .08f, st * 1.06f, Marble, true, .03f); b.Group(); } b.At(cx, .62f, cz + half + .15f).Box(half * 2 + .12f, .06f, .42f, st * 1.1f); for (int i = -1; i <= 1; i++) { float x = cx + i * half * .667f; b.At(x, .68f, cz + half + .15f).Lathe(14, st * 1.06f, 1, 1, (.165f, 0), (.165f, .05f), (.175f, .055f), (.175f, .07f)); Dome(b, x, .75f, cz + half + .15f, .172f, .15f, s.Roof, 8, i != 0); } Alem(b, cx, .9f, cz + half + .15f, .16f); Door(b, s, cx, .04f, cz + half + .01f, 0, .24f, .42f); foreach (int q in Ends) Window(b, s, cx + q * .36f, .16f, cz + half + .004f, 0, .14f, .24f, false);
            // Minarett
            Minaret(b, s, cx - half - .2f, cz - .28f, .13f, 2.55f, 1, 0); 
            // Zellen der Derwische entlang der Ostseite, davor ein Bogengang
            const float qx = 1.12f; b.At(qx, -.05f, .42f).Box(.5f, .62f, 1.62f, st); Stripes(b, qx, .42f, .5f, 1.62f, .14f, .46f, .145f); b.At(qx, .55f, .42f).Box(.56f, .06f, 1.68f, st * 1.1f); b.At(qx, .61f, .42f).Box(.5f, .02f, 1.62f, s.Roof * .92f); for (int i = 0; i < 4; i++) { float z = -.18f + i * .4f; b.At(qx + .02f, .62f, z).Lathe(14, st * 1.06f, 1, 1, (.175f, 0), (.175f, .05f), (.185f, .055f), (.185f, .07f)); Dome(b, qx + .02f, .69f, z, .18f, .16f, s.Roof, 8, true); if (i < 3) Chimney(b, s, qx + .2f, 1.1f, z + .2f, -.18f, .1f); Window(b, s, qx + .254f, .2f, z, 90, .11f, .2f, false); }
            b.Group(qx - .34f, 0, .42f, -90); Arcade(b, -.8f, .8f, .02f, .48f, 0, 6, .06f, st * 1.06f, Marble, true, .022f); LeanTo(b, s, -.84f, .84f, .07f, .47f, -.1f, .56f); b.Group(); foreach (float z in new[] { -.05f, .42f, .9f }) Door(b, s, qx - .255f, .03f, z, -90, .13f, .26f); m.Smoke.Add(P(qx + .2f, 1.12f, .02f));
            // Hof: Brunnenhaus, Rosen und Tulpen, Zypressen, ein Grabstein mit Turban
            Fountain(b, s, -.3f, .55f, .82f); Tulips(b, -.3f, 1.06f, .5f, .12f, 1); Tulips(b, .34f, .3f, .3f, .12f, 2); Tulips(b, .34f, .84f, .3f, .12f, 3); Cypress(b, -1.2f, .1f, 1.25f, 1); Cypress(b, -.98f, .34f, 1.0f, 2); Cypress(b, -1.22f, .62f, 1.15f, 5); Cypress(b, 1.28f, -1.24f, 1.3f, 7); for (int i = 0; i < 3; i++) { float x = -1.08f + .15f * i, z = .92f - .04f * i; b.At(x, 0, z, 8 * i - 8).Box(.07f, .2f + .03f * i, .025f, Marble, 1.2f); b.At(x, .225f + .03f * i, z).Blob(.045f, .036f, .04f, i == 1 ? new Rgb(0x4E7E5A) : Chalk, i, .08f, 8); }
            // Hofmauer mit vergitterten Fenstern, in der Mitte das Tor
            foreach (int q in Ends) { float x0 = q < 0 ? -1.4f : .1f, x1 = q < 0 ? -.7f : .84f, w = x1 - x0; b.At((x0 + x1) / 2, -.04f, 1.28f).Box(w, .4f, .09f, st); Stripes(b, (x0 + x1) / 2, 1.28f, w, .09f, .1f, .3f, .145f); b.At((x0 + x1) / 2, .36f, 1.28f).Box(w + .02f, .05f, .14f, s.Roof); for (int i = 0; i < 3; i++) Window(b, s, x0 + w * (i + .5f) / 3, .12f, 1.328f, 0, .1f, .17f, false); } b.At(-1.38f, -.04f, .82f).Box(.09f, .4f, .9f, st); b.At(-1.38f, .36f, .82f).Box(.14f, .05f, .92f, s.Roof);
            b.At(-.3f, -.04f, 1.27f).Box(.78f, .84f, .22f, st); Stripes(b, -.3f, 1.27f, .78f, .22f, .1f, .7f, .145f); b.At(-.3f, .8f, 1.27f).Box(.86f, .05f, .3f, st * 1.1f); b.At(-.3f, .85f, 1.27f).Box(.7f, .05f, .2f, s.Roof); Dome(b, -.3f, .9f, 1.27f, .14f, .14f, s.Roof, 8, false); Alem(b, -.3f, 1.03f, 1.27f, .18f); Door(b, s, -.3f, .02f, 1.375f, 0, .28f, .5f); foreach (int q in Ends) Drape(b, -.3f + q * .33f, .74f, 1.445f, team, .4f); Lantern(m, -.3f, .82f, 1.44f); Banner(b, 1.34f, 0, 1.34f, team, 1.05f);
            Blazes(m, P(cx + .3f, 1.3f, cz), P(cx - .2f, 1.2f, cz + .2f), P(qx, .8f, .6f), P(-.3f, .9f, 1.2f)); m.Height = 3.1f; b.Group(); b.At(0, 0, 0);
        }
        /// <summary>Minarett: eckiger Fuß, gerippter Schaft, Umgänge auf Stalaktiten, bleierner Helm. swirl: 0 glatt, 1 rote Schlangenlinie, 2 Zickzack, 3 Rauten.</summary>
        static void Minaret(MeshData b, Style s, float x, float z, float r, float h, int balconies, int swirl)
        {
            var st = s.Wall * 1.06f; Prism(b, x, -.05f, z, 8, 0, s.Wall, (r * 1.7f, 0), (r * 1.7f, h * .2f), (r * 1.75f, h * .205f), (r * 1.75f, h * .22f), (r * 1.05f, h * .285f)); for (int i = 0; i < 8; i++) { float a = i * MathF.PI / 4; b.At(x + MathF.Sin(a) * r * 1.7f, h * .1f, z + MathF.Cos(a) * r * 1.7f, i * 45).Box(r * .8f, h * .055f, .008f, i % 2 == 0 ? Faience : Brick); }
            float y0 = h * .27f; for (int k = 0; k <= balconies; k++)
            {
                float a0 = k / (float)(balconies + 1), y1 = k == balconies ? h * .86f : h * (.27f + .62f * (k + 1f) / (balconies + .72f)), q = r * (1 - .13f * k), next = q * .97f; Prism(b, x, y0, z, 16, 0, st, (q, 0), (next, y1 - y0)); const int ribs = 16; for (int i = 0; i < ribs; i++) { float a = (i + .5f) * MathF.PI * 2 / ribs; if (swirl == 0) b.At(0, 0, 0).Limb(P(x + MathF.Sin(a) * q, y0, z + MathF.Cos(a) * q), P(x + MathF.Sin(a) * next, y1, z + MathF.Cos(a) * next), q * .085f, q * .08f, st * 1.05f, 4); }
                if (swirl > 0) { int n = Math.Max(6, (int)((y1 - y0) / (r * .55f))), bands = swirl == 1 ? 4 : swirl == 2 ? 8 : 6; b.At(0, 0, 0); for (int c = 0; c < bands; c++) for (int i = 0; i < n; i++) { float Turn(int j) => c * MathF.PI * 2 / bands + (swirl == 1 ? j * .34f : swirl == 2 ? (j % 2) * MathF.PI * 2 / bands : (c % 2 == 0 ? 1 : -1) * j * .26f); V3 On(int j) { float t = j / (float)n, a = Turn(j), o = q + (next - q) * t + .004f; return P(x + MathF.Sin(a) * o, y0 + (y1 - y0) * t, z + MathF.Cos(a) * o); } b.Beam(On(i), On(i + 1), r * .17f, r * .1f, Brick); } }
                if (k < balconies)
                {
                    // Umgang: drei Reihen Stalaktiten, Brüstung mit Gitter
                    for (int j = 0; j < 3; j++) { float o = next * (1.06f + .2f * j), y = y1 - r * (.95f - .3f * j); int n = 14; b.At(x, y, z).Lathe(16, Marble * (.9f + .05f * j), 1, 1, (next * .9f, -r * .1f), (o, r * .12f), (o + r * .1f, r * .3f), (next * .9f, r * .3f)); for (int i = 0; i < n; i++) { float a = (i + .5f * (j % 2)) * MathF.PI * 2 / n; b.At(x + MathF.Sin(a) * (o + r * .06f), y - r * .02f, z + MathF.Cos(a) * (o + r * .06f)).Cone(r * .02f, r * .13f, r * .3f, 5, Marble); } }
                    float R = next * 1.62f; b.At(x, y1, z).Lathe(18, Marble, 1, 1, (next * .9f, -r * .06f), (R, -r * .06f), (R, r * .05f), (R * .96f, r * .06f), (R * .96f, r * .55f), (R * 1.03f, r * .56f), (R * 1.03f, r * .66f), (R * .9f, r * .66f), (R * .9f, r * .06f), (next * .8f, r * .06f)); for (int i = 0; i < 12; i++) { float a = i * MathF.PI / 6; b.At(x + MathF.Sin(a) * R * .965f, y1 + r * .16f, z + MathF.Cos(a) * R * .965f, i * 30).Box(r * .42f, r * .28f, .006f, i % 2 == 0 ? st * .72f : st * .62f); } b.At(x + MathF.Sin(.4f) * next * .84f, y1 + r * .06f, z + MathF.Cos(.4f) * next * .84f, 23).Box(r * .5f, r * 1.1f, .02f, Dark);
                }
                y0 = y1;
            }
            float t0 = r * (1 - .13f * balconies); b.At(x, y0 - r * .3f, z).Lathe(16, Faience, 1, 1, (t0 * .9f, 0), (t0 * 1.03f, .002f), (t0 * 1.03f, r * .22f), (t0 * .9f, r * .23f)); b.At(x, y0 - r * .05f, z).Lathe(16, Marble, 1, 1, (t0 * .9f, 0), (t0 * 1.16f, r * .12f), (t0 * 1.16f, r * .22f), (0, r * .22f)); Prism(b, x, y0 + r * .14f, z, 12, 0, s.Roof, (t0 * 1.14f, 0), (t0 * .98f, h * .03f), (t0 * .5f, h * .15f), (.006f, h * .27f)); for (int i = 0; i < 12; i++) { float a = (i + .5f) * MathF.PI / 6; b.At(0, 0, 0).Limb(P(x + MathF.Sin(a) * t0 * 1.0f, y0 + r * .14f + h * .03f, z + MathF.Cos(a) * t0 * 1.0f), P(x + MathF.Sin(a) * t0 * .52f, y0 + r * .14f + h * .15f, z + MathF.Cos(a) * t0 * .52f), t0 * .05f, t0 * .04f, s.Roof * .82f, 4); } Alem(b, x, y0 + r * .14f + h * .262f, z, r * 1.6f); b.At(0, 0, 0);
        }
        /// <summary>Pultdach entlang Z: Traufe bei x0, Wand bei x1.</summary>
        static void LeanToAt(MeshData b, Style s, float x0, float y0, float x1, float y1, float z0, float z1)
        {
            var part = new MeshData(); LeanTo(part, s, z0, z1, 0, y0, -MathF.Abs(x1 - x0), y1); int q = x0 > x1 ? 1 : -1; b.At(0, 0, 0); for (int i = 0; i + 2 < part.Pos.Count; i += 3) { V3 R(V3 p) => P(x0 + q * p.Z, p.Y, -q * p.X); V3 a = R(part.Pos[i]), c = R(part.Pos[i + 1]), e = R(part.Pos[i + 2]), n = R(part.Nor[i]) - P(x0, 0, 0); b.Triangle(a, c, e, (a + c + e) * (1 / 3f) - n, part.Col[i]); }
        }
    }
}
