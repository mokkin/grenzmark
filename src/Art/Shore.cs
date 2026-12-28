using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Kleinteile der Küste: Fische, Treibgut, Angel und Fischkorb.</summary>
    public static partial class Models
    {
        /// <summary>Verschiedene Trümmer; das letzte ist ein Pfahl, den nur Hafen und Reuse zurücklassen. Danach folgt der Schwimmer der Angel.</summary>
        public const int Flotsams = 8, Bobber = Flotsams;
        /// <summary>Rutenspitze in Ruhelage an der rechten Hand.</summary>
        public static readonly V3 RodTip = Bones.Grip + P(0, .055f, 1.16f);

        /// <summary>Fisch in voller Gestalt, wie er aus dem Wasser schnellt; Maul nach +Z.</summary>
        static void Salmon(MeshData b, float len, Rgb belly, Rgb back)
        {
            b.At(0, 0, 0).Blob(len * .105f, len * .15f, len * .4f, belly, 0, 0, 10); b.At(0, len * .055f, -len * .01f).Blob(len * .088f, len * .115f, len * .375f, back, 0, 0, 10);
            b.At(0, 0, 0); foreach (int s in Sides) { b.Triangle(P(s * .002f, 0, -len * .33f), P(s * .002f, len * .19f, -len * .6f), P(s * .002f, len * .02f, -len * .5f), P(-s, 0, -len * .5f), back * 1.1f); b.Triangle(P(s * .002f, 0, -len * .33f), P(s * .002f, -len * .17f, -len * .58f), P(s * .002f, len * .02f, -len * .5f), P(-s, 0, -len * .5f), back * 1.1f); b.Triangle(P(s * .002f, len * .15f, len * .06f), P(s * .002f, len * .24f, -len * .07f), P(s * .002f, len * .13f, -len * .15f), P(-s, len * .1f, 0), back); b.Triangle(P(s * len * .08f, -len * .05f, len * .16f), P(s * len * .19f, -len * .13f, len * .03f), P(s * len * .07f, -len * .07f, len * .05f), P(0, len, 0), back * 1.2f); b.At(s * len * .078f, len * .035f, len * .285f).Blob(len * .012f, len * .02f, len * .02f, Dark, 0, 0, 5); b.At(0, 0, 0); }
        }
        public static MeshData Leaper() { var b = new MeshData(); Salmon(b, .24f, new Rgb(0xD3DBDE, Mat.Metal), new Rgb(0x4B6470, Mat.Metal)); return b; }
        /// <summary>Schwarm als Bild für Auswahl und Symbol; im Wasser zeichnet ihn die Ansicht als ziehende Schatten.</summary>
        static void School(Model m, bool deep, int v)
        {
            var b = m.Parts[0].Mesh; int n = deep ? 5 : 3; for (int i = 0; i < n; i++) { float a = i * 2.4f + v, r = i == 0 ? 0 : .3f; b.Group(MathF.Cos(a) * r, .12f + .1f * i, MathF.Sin(a) * r * .6f, 70 + 14 * (i % 3)); Salmon(b, deep ? .62f : .5f, new Rgb(0xD3DBDE, Mat.Metal), deep ? new Rgb(0x46606E, Mat.Metal) : new Rgb(0x7B7A4E, Mat.Metal)); } b.Group(); m.Height = .3f;
        }
        /// <summary>Treibgut, das nach einem Untergang auf den Wellen liegt; Ursprung = Wasserlinie.</summary>
        public static MeshData Flotsam(int i)
        {
            var b = new MeshData(); var wet = new Rgb(0x6B4E33, Mat.Planks); switch (i)
            {
                case 0: b.At(0, .004f, 0, 0, 90).Box(.11f, .62f, .026f, wet, .9f); b.At(.012f, .02f, .16f).Blob(.01f, .008f, .01f, Iron * .5f, 0, 0, 5); break;                                                                             // Planke
                case 1: foreach (int s in Sides) b.At(s * .062f, .0f, .02f * s, 0, 90).Box(.115f, .5f + .08f * s, .026f, wet * (1 + .1f * s), .94f); b.At(0, 0, 0).Beam(P(-.15f, .025f, .1f), P(.15f, .028f, .12f), .045f, .035f, wet * .8f); b.Beam(P(-.14f, .025f, -.14f), P(.13f, .027f, -.13f), .045f, .035f, wet * .75f); break;     // Bordwand mit Spanten
                case 2: b.At(-.13f, .0f, 0, 90, 90).Lathe(12, wet * 1.15f, 1, 1, (0, 0), (.075f, 0), (.096f, .07f), (.1f, .13f), (.096f, .19f), (.075f, .26f), (0, .26f)); foreach (float k in new[] { .03f, .075f, .175f, .22f }) { float q = .1f * (1 - .9f * (k / .26f - .5f) * (k / .26f - .5f)); b.At(-.13f + k, 0, 0, 90, 90).Lathe(12, Iron * .5f, 1, 1, (q * .95f, 0), (q + .006f, .002f), (q + .006f, .016f), (q * .95f, .018f)); } break;                                                  // Fass
                case 3: b.Group(0, -.075f, 0, 0); Crate(b, 0, 0, 0, .21f, 20); b.Group(); break;                                                                                                                                           // Kiste
                case 4: { b.At(0, 0, 0).Limb(P(-.62f, .01f, .1f), P(.55f, .015f, -.06f), .03f, .022f, Spar, 8); int n = 7; b.Sheet(n, 4, (u, w) => P(-.5f + .86f * u, .012f + .016f * MathF.Sin(u * 9 + w * 4) - .05f * w * w, .07f - .12f * u + .42f * w + .04f * MathF.Sin(u * 6)), SailWhite * .86f, SailWhite * .7f); b.At(0, 0, 0); Line(b, P(-.4f, .03f, .08f), P(.2f, .01f, -.35f), .02f, .006f, Hemp); break; }        // Rah mit Tuch
                case 5: b.At(0, 0, 0).Limb(P(-.42f, .008f, 0), P(.25f, .01f, .02f), .012f, .012f, Shaft, 6); b.Beam(P(.24f, .01f, .02f), P(.46f, .008f, .03f), .06f, .014f, Shaft * 1.05f); break;                                      // Riemen
                case 6: for (int k = 0; k < 3; k++) b.At(-.09f + .09f * k, .004f, .03f * (k % 2), 0, 90).Box(.085f, .4f - .05f * k, .022f, wet * (.9f + .12f * k), .92f); b.At(0, 0, 0).Beam(P(-.13f, .022f, -.09f), P(.13f, .024f, -.08f), .04f, .022f, wet * .8f); Ring(b, P(.02f, .028f, .07f), .06f, .011f, Hemp, 3); break;             // Lukendeckel mit Tau
                case 7: b.At(0, 0, 0).Limb(P(-.45f, -.01f, .02f), P(.5f, .02f, -.03f), .042f, .036f, Pile * 1.3f, 8); b.At(-.45f, -.01f, .02f, 90, 90).Cone(.042f, .004f, .1f, 8, Pile * 1.6f); break;                                   // Pfahl
                default: b.At(0, 0, 0).Limb(P(0, -.02f, 0), P(0, .035f, 0), .014f, .005f, new Rgb(0xB8402E), 7); b.Limb(P(0, .03f, 0), P(0, .06f, 0), .0035f, .003f, Linen, 4); break;                                                       // Schwimmer
            }
            return b.At(0, 0, 0);
        }
        /// <summary>Felsgruppe, an der sich die Brandung bricht; Ursprung = Wasserlinie.</summary>
        public static MeshData Skerry(int v)
        {
            var b = new MeshData(); var set = Shapes.All("felsen"); var stone = new Rgb(.40f, .375f, .335f, Mat.Boulder); var wet = new Rgb(.105f, .115f, .075f, Mat.Boulder); float R(int i, int j) => MeshData.Hash(i + v * 37, j + 900); int n = 3 + v;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f + v, r = i == 0 ? 0 : .24f + .12f * R(i, 1), w = (i == 0 ? .52f : .33f) * (.8f + .5f * R(i, 2)), x = MathF.Cos(a) * r, z = MathF.Sin(a) * r; int from = b.Pos.Count; b.At(x, -.42f * w, z, 360 * R(i, 4), 14 * (R(i, 5) - .5f)).Shape(set["fels" + (i * 3 + v) % 7], stone * (.85f + .3f * R(i, 6)), w, 1.15f + .5f * R(i, 3));
                for (int k = from; k < b.Pos.Count; k++) b.Col[k] = Rgb.Mix(b.Col[k], wet, 1 - Math.Clamp((b.Pos[k].Y - .015f) / .07f, 0, 1));     // bis zur Wasserlinie nass und voller Algen
            }
            if (v == 1) Gull(b, P(.0f, .2f, .0f), 60); return b.At(0, 0, 0);
        }
        /// <summary>Angeschwemmter Stamm, von Salz und Sonne gebleicht.</summary>
        public static MeshData Driftwood()
        {
            var b = new MeshData(); var pale = new Rgb(0xA89A86, Mat.Bark); V3 p = P(-.42f, .03f, .02f); for (int i = 1; i <= 5; i++) { var q = P(-.42f + .17f * i, .035f + .02f * MathF.Sin(i * 1.3f), .02f + .05f * MathF.Sin(i * .9f)); b.At(0, 0, 0).Limb(p, q, .052f - .006f * i, .047f - .006f * i, pale * (1 + .05f * (i % 2)), 8); p = q; }
            b.Limb(P(-.1f, .05f, .05f), P(-.02f, .16f, .15f), .02f, .008f, pale * 1.08f, 6); b.Limb(P(.12f, .05f, .02f), P(.24f, .13f, -.08f), .017f, .006f, pale, 6); for (int i = 0; i < 5; i++) { float a = i * 1.257f; b.Limb(P(-.42f, .03f, .02f), P(-.5f, .03f + .07f * MathF.Sin(a), .02f + .07f * MathF.Cos(a)), .017f, .005f, pale * .9f, 5); } return b;
        }
        public static MeshData Shells()
        {
            var b = new MeshData(); Rgb[] c = { new Rgb(0xE8DCC8), new Rgb(0xD9B7A0), new Rgb(0xC9C2B4) }; for (int i = 0; i < 5; i++) { float a = i * 2.4f, r = .05f + .04f * i, s = .017f + .006f * (i % 3); b.At(MathF.Cos(a) * r, .003f, MathF.Sin(a) * r, i * 77).Blob(s, s * .42f, s * .85f, c[i % 3], i, .12f, 7); }
            for (int i = 0; i < 5; i++) { float a = i * 1.257f; b.At(0, 0, 0).Limb(P(.13f, .005f, -.09f), P(.13f + MathF.Cos(a) * .036f, .003f, -.09f + MathF.Sin(a) * .036f), .008f, .003f, new Rgb(0xC46A45), 5); } return b;
        }
        /// <summary>Fliegende Möwe: Rumpf, Schwanz und Schnabel; Flügel siehe <see cref="GullWing"/>.</summary>
        public static MeshData GullBody()
        {
            var b = new MeshData(); var white = new Rgb(0xF0EEE8); b.At(0, 0, 0).Lathe(9, white, 1, .9f, (0, 0)); V3 p = P(0, .002f, -.1f); float[] z = { -.1f, -.06f, -.01f, .04f, .075f, .1f, .12f }, r = { .008f, .02f, .029f, .026f, .019f, .017f, .009f }; for (int i = 0; i + 1 < z.Length; i++) b.At(0, 0, 0).Limb(P(0, .002f + .0006f * i, z[i]), P(0, .002f + .0006f * (i + 1), z[i + 1]), r[i], r[i + 1], white, 9);
            b.Limb(P(0, .004f, .122f), P(0, -.004f, .148f), .0055f, .0015f, new Rgb(0xE2A93A), 5); foreach (int s in Sides) b.At(s * .0125f, .011f, .112f).Blob(.003f, .003f, .003f, Dark, 0, 0, 4); b.At(0, 0, 0).Sheet(4, 2, (u, w) => P((u - .5f) * (.03f + .06f * w), .002f, -.085f - .062f * w + .012f * MathF.Abs(u - .5f)), white, white * .92f); return b;
        }
        /// <summary>Flügel (side 1 rechts, -1 links) in zwei Teilen: Arm (0) mit dem Drehpunkt an der Schulter, Hand (1) mit dem Drehpunkt am Bug; hinten hell, die Spitze schwarz.</summary>
        public static MeshData GullWing(int part, int side)
        {
            var b = new MeshData(); var gray = new Rgb(0xA9B3BA); var light = new Rgb(0xE9EAE8); var black = new Rgb(0x2B2C2E); int n = part == 0 ? 3 : 6; for (int i = 0; i < n; i++)
            {
                float t0 = i / (float)n, t1 = (i + 1f) / n; (float x, float lead, float trail) At(float t) => part == 0 ? (.115f * t, .036f + .018f * t, -.044f - .004f * t) : (.175f * t, .054f - .052f * t * t - .022f * t, -.048f + .006f * t - .03f * t * t * (1 - .5f * t)); var a = At(t0); var c = At(t1); Rgb top = part == 1 && t0 > .55f ? black : gray;
                foreach (bool up in new[] { true, false }) { float h = up ? .0035f : -.0035f; Rgb q = up ? top : part == 1 && t0 > .55f ? black * 1.3f : light; float xa = a.x * side, xc = c.x * side; var inside = P(xa, up ? -1 : 1, 0); float m0 = a.trail + (a.lead - a.trail) * .3f, m1 = c.trail + (c.lead - c.trail) * .3f; b.At(0, 0, 0).Triangle(P(xa, h, a.lead), P(xc, h, c.lead), P(xa, h * .6f, m0), inside, q); b.Triangle(P(xc, h, c.lead), P(xc, h * .6f, m1), P(xa, h * .6f, m0), inside, q); b.Triangle(P(xa, h * .6f, m0), P(xc, h * .6f, m1), P(xa, 0, a.trail), inside, light); b.Triangle(P(xc, h * .6f, m1), P(xc, 0, c.trail), P(xa, 0, a.trail), inside, part == 1 && t0 > .7f ? black : light); }
            }
            return b;
        }
        /// <summary>Angel: Haselrute, hinten umwickelt, vorn dünn auslaufend und leicht gebogen.</summary>
        static void Rod(MeshData a)
        {
            const int n = 6; V3 Q(int i) { float t = i / (float)n; return P(0, .055f * t * t, 1.16f * t); } a.At(0, 0, 0).Limb(P(0, -.004f, -.3f), P(0, 0, 0), .0135f, .0125f, Wood * 1.05f, 7); for (int i = 0; i < n; i++) a.Limb(Q(i), Q(i + 1), .0125f - .0015f * i, .011f - .0015f * i, Wood * (1.05f + .05f * i), 6); Wrap(a, -.26f, -.03f, .0145f, Rope, 9);
        }
        /// <summary>Korb voller Fische auf dem Rücken.</summary>
        static void Catch(MeshData b)
        {
            b.At(0, -.13f, 0).Lathe(11, new Rgb(0x9C7748, Mat.Straw), 1, .8f, (0, 0), (.078f, 0), (.102f, .1f), (.116f, .19f), (.106f, .19f), (.09f, .16f), (0, .16f)); foreach (float y in new[] { -.06f, .045f }) b.At(0, y, 0).Lathe(11, DarkWood * 1.3f, 1, .8f, (.1f, 0), (.118f, .004f), (.118f, .02f), (.1f, .022f));
            for (int i = 0; i < 7; i++) { float q = i * 2.4f, r = .06f * MathF.Sqrt((i + .5f) / 7); b.Group(MathF.Cos(q) * r, .425f + .012f * (i % 3), -.17f + MathF.Sin(q) * r * .8f, i * 51); var c = new Rgb(i % 3 == 0 ? 0xAFBAC0 : i % 3 == 1 ? 0x8E9CA2 : 0xB9B79A, Mat.Metal); b.At(0, .02f, 0, 0, 58 + 9 * (i % 4)).Blob(.02f, .03f, .085f, c, 0, 0, 7); b.At(0, 0, 0).Triangle(P(0, .085f, .045f), P(-.03f, .135f, .06f), P(.03f, .135f, .06f), P(0, .1f, -1), c * .8f); b.Triangle(P(0, .085f, .047f), P(-.03f, .135f, .062f), P(.03f, .135f, .062f), P(0, .1f, 1), c * .8f); }
            b.Group(0, .4f, -.17f);
        }
    }
}
