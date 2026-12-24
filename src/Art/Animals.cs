using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Tiere: jagdbare (Schaf, Rotwild, Wildschwein) und Kleingetier zur Belebung (Huhn, Ente, Vogel, Falter).</summary>
    public static partial class Models
    {
        static void Animal(Model m, Kind k, int v)
        {
            switch (k) { case Kind.Sheep: Sheep(m, v); break; case Kind.Deer: Deer(m, v); break; default: Boar(m, v); break; }
        }
        static void Leg(Model m, float x, float y, float z, int i, float r0, float r1, Rgb upper, Rgb lower, Rgb hoof, float bend)
        {
            var l = new Part { Motion = i % 2 == 0 ? Motion.LegA : Motion.LegB, Pivot = P(x, y, z) }; var a = l.Mesh; float knee = -y * .5f;
            a.Limb(P(0, .05f, 0), P(0, knee, -bend), r0, r1 * 1.25f, upper, 8); a.Limb(P(0, knee + .01f, -bend), P(0, -y + .035f, bend * .4f), r1 * 1.1f, r1 * .85f, lower, 7);
            a.At(0, -y, bend * .4f + .006f).Lathe(7, hoof, 1, 1.25f, (r1 * 1.35f, 0), (r1 * 1.1f, .04f), (0, .045f)); a.At(0, 0, 0); m.Parts.Add(l);
        }
        static void Eyes(MeshData a, float x, float y, float z, float r) { foreach (int s in new[] { -1, 1 }) { a.At(s * x, y, z).Blob(r, r * 1.05f, r, Dark, 0, 0, 7); a.At(s * (x + r * .55f), y + r * .5f, z + r * .4f).Blob(r * .3f, r * .3f, r * .3f, new Rgb(0xFFFFFF), 0, 0, 5); } }

        static void Sheep(Model m, int v)
        {
            var b = m.Parts[0].Mesh; var wool = v % 9 == 4 ? new Rgb(0x6E5A4A, Mat.Fur) : v % 3 == 1 ? new Rgb(0xE3D9C4, Mat.Fur) : new Rgb(0xF2ECDF, Mat.Fur); var face = v % 3 == 2 ? new Rgb(0xD9C6A8, Mat.Fur) : new Rgb(0x3E352F, Mat.Fur);
            b.At(0, .27f, 0).Blob(.115f, .105f, .18f, wool * .8f, v, 0, 12); const int n = 46;
            for (int i = 0; i < n; i++) { float yy = 1 - 1.75f * (i + .5f) / n, r = MathF.Sqrt(MathF.Max(0, 1 - yy * yy)), a = i * 2.39996f, q = .042f + .014f * MeshData.Hash(v, i); b.At(MathF.Cos(a) * r * .112f, .275f + yy * .098f, MathF.Sin(a) * r * .178f).Blob(q, q * .9f, q, wool * (.9f + .14f * MeshData.Hash(v + 3, i)), i, .22f, 7); }
            b.At(0, .27f, -.2f, 0, 20).Blob(.025f, .05f, .025f, wool, 3, .2f, 7);
            var h = new Part { Motion = Motion.Head, Pivot = P(0, .31f, .15f) }; var c = h.Mesh; c.Limb(P(0, -.01f, -.02f), P(0, .06f, .06f), .058f, .046f, wool, 9); c.Limb(P(0, .075f, .06f), P(0, .035f, .145f), .044f, .027f, face, 9); c.At(0, .032f, .158f).Blob(.021f, .016f, .012f, face * .6f, 0, 0, 7);
            c.At(0, .112f, .045f).Blob(.045f, .03f, .04f, wool, 5, .2f, 8); foreach (int s in new[] { -1, 1 }) c.At(s * .06f, .08f, .05f, 0, 0).Blob(.034f, .012f, .017f, face, 0, 0, 7); Eyes(c, .034f, .075f, .1f, .0085f);
            if (v % 3 == 0) foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { float a = i * .75f, d = (i + 1) * .75f; V3 Q(float t) => P(s * (.045f + .012f * t), .1f + .032f * MathF.Sin(t + .6f), .03f - .035f * MathF.Cos(t + .6f) + .02f); c.At(0, 0, 0).Limb(Q(a), Q(d), .015f - .002f * i, .0135f - .002f * i, new Rgb(0xB9A27C, Mat.Bark), 6); }
            m.Parts.Add(h); int k = 0; foreach (var (x, z) in new[] { (-.06f, .11f), (.06f, .11f), (.06f, -.11f), (-.06f, -.11f) }) Leg(m, x, .2f, z, k++, .035f, .017f, wool * .9f, face, Dark, .004f); m.Height = .45f;
        }
        static void Deer(Model m, int v)
        {
            bool stag = v % 3 == 0; var c = v % 3 == 1 ? new Rgb(0xB07A4C, Mat.Fur) : new Rgb(0x9C6A42, Mat.Fur); var pale = new Rgb(0xE8D8BC, Mat.Fur); var b = m.Parts[0].Mesh;
            b.At(0, .5f, 0).Blob(.098f, .108f, .25f, c, 0, 0, 14); b.At(0, .515f, .16f).Blob(.1f, .125f, .115f, c * .96f, 0, 0, 12); b.At(0, .515f, -.15f).Blob(.108f, .12f, .13f, c * 1.03f, 0, 0, 12); b.At(0, .445f, .01f).Blob(.075f, .072f, .2f, pale, 0, 0, 12);
            b.At(0, .54f, -.268f, 0, 25).Blob(.034f, .05f, .022f, pale, 0, 0, 8); b.At(0, .565f, -.275f, 0, 35).Blob(.024f, .045f, .016f, c * .6f, 0, 0, 7);
            if (!stag) for (int i = 0; i < 26; i++) { float z = -.22f + .4f * MeshData.Hash(v, i), s = i % 2 * 2 - 1, a = .35f + .75f * MeshData.Hash(v + 1, i); b.At(s * MathF.Sin(a) * .094f, .5f + MathF.Cos(a) * .104f, z).Blob(.012f, .011f, .014f, pale, 0, 0, 5); }
            var h = new Part { Motion = Motion.Head, Pivot = P(0, .56f, .2f) }; var a2 = h.Mesh; a2.Limb(P(0, -.03f, -.02f), P(0, .12f, .075f), .078f, .056f, c, 11); a2.Limb(P(0, .11f, .07f), P(0, .24f, .11f), .057f, .043f, c, 10); a2.Limb(P(0, .02f, .05f), P(0, .16f, .12f), .045f, .034f, pale, 9);
            a2.Limb(P(0, .25f, .1f), P(0, .215f, .225f), .05f, .026f, c, 10); a2.At(0, .213f, .242f).Blob(.023f, .02f, .014f, Dark, 0, 0, 7); a2.At(0, .2f, .2f).Blob(.023f, .014f, .035f, pale, 0, 0, 7); Eyes(a2, .038f, .252f, .14f, .0105f);
            foreach (int s in new[] { -1, 1 }) { a2.At(0, 0, 0).Limb(P(s * .035f, .275f, .085f), P(s * .115f, .315f, .05f), .022f, .006f, c, 6); a2.Limb(P(s * .045f, .28f, .094f), P(s * .105f, .312f, .062f), .012f, .003f, pale, 5); }
            if (stag)
            {
                var horn = new Rgb(0xC9AE84, Mat.Bark);
                foreach (int s in new[] { -1, 1 })
                {
                    var q = new[] { P(s * .022f, .285f, .1f), P(s * .06f, .36f, .06f), P(s * .12f, .45f, .04f), P(s * .135f, .55f, .06f), P(s * .105f, .63f, .1f) };
                    for (int i = 0; i < 4; i++) a2.Limb(q[i], q[i + 1], .013f - .002f * i, .011f - .002f * i, horn, 6);
                    a2.Limb(q[0] + P(s * .008f, .02f, 0), P(s * .05f, .34f, .18f), .009f, .002f, horn, 5); a2.Limb(q[1], P(s * .09f, .4f, .15f), .009f, .002f, horn, 5); a2.Limb(q[2], P(s * .19f, .5f, .1f), .008f, .002f, horn, 5); a2.Limb(q[3], P(s * .18f, .62f, .03f), .007f, .002f, horn, 5); a2.Limb(q[3], P(s * .16f, .64f, .1f), .006f, .002f, horn, 5);
                }
                a2.At(0, .08f, .07f, 0, -30).Blob(.066f, .1f, .055f, c * .72f, 4, .1f, 10);
            }
            m.Parts.Add(h); int k = 0; foreach (var (x, z) in new[] { (-.055f, .17f), (.055f, .17f), (.062f, -.17f), (-.062f, -.17f) }) Leg(m, x, .44f, z, k++, .05f, .017f, c, c * .8f, Dark, z < 0 ? .025f : -.006f); m.Height = .85f;
        }
        static void Boar(Model m, int v)
        {
            var c = new Rgb(v % 2 == 0 ? 0x5B4637 : 0x6E513C, Mat.Fur); var dk = c * .62f; var b = m.Parts[0].Mesh;
            b.At(0, .3f, -.02f).Blob(.13f, .135f, .27f, c, 1, .03f, 14); b.At(0, .335f, .13f).Blob(.135f, .16f, .15f, c * .92f, 2, .04f, 13); b.At(0, .29f, -.17f).Blob(.122f, .125f, .13f, c * 1.05f, 3, .03f, 12);
            for (int i = 0; i < 22; i++) { float t = i / 21f, z = .24f - .44f * t, y = .485f - .09f * t * t - .03f * MathF.Abs(t - .3f); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Limb(P(s * .008f, y - .03f, z), P(s * (.018f + .01f * MeshData.Hash(i, 2)), y + .035f + .02f * MeshData.Hash(i, 1), z - .035f), .012f, .002f, dk, 4); }
            b.At(0, 0, 0).Limb(P(0, .32f, -.28f), P(.02f, .22f, -.325f), .011f, .007f, c, 5); b.At(.022f, .2f, -.327f).Blob(.015f, .028f, .013f, dk, 1, .2f, 6);
            var h = new Part { Motion = Motion.Head, Pivot = P(0, .31f, .23f) }; var a = h.Mesh; a.Limb(P(0, .015f, -.03f), P(0, -.01f, .09f), .11f, .082f, c * .95f, 12); a.Limb(P(0, -.012f, .08f), P(0, -.052f, .225f), .076f, .038f, c * .88f, 11); a.At(0, -.056f, .243f, 0, 78).Cone(.038f, .036f, .018f, 10, new Rgb(0x8E6858, Mat.Skin));
            foreach (int s in new[] { -1, 1 }) { a.At(s * .014f, -.052f, .263f).Blob(.007f, .009f, .004f, Dark, 0, 0, 5); a.At(0, 0, 0).Limb(P(s * .034f, -.066f, .18f), P(s * .056f, -.05f, .2f), .011f, .009f, new Rgb(0xF0E8D2), 6); a.Limb(P(s * .056f, -.05f, .2f), P(s * .055f, .005f, .205f), .009f, .002f, new Rgb(0xF6F0E0), 6); a.Limb(P(s * .055f, .06f, .015f), P(s * .085f, .15f, .0f), .03f, .006f, dk, 6); }
            Eyes(a, .056f, .025f, .115f, .009f); m.Parts.Add(h); int k = 0; foreach (var (x, z) in new[] { (-.075f, .15f), (.075f, .15f), (.075f, -.17f), (-.075f, -.17f) }) Leg(m, x, .22f, z, k++, .052f, .023f, c * .9f, dk, Dark, .006f); m.Height = .55f;
        }

        // ------------------------------------------------------------ Kleingetier
        public static MeshData Hen(int v)
        {
            var b = new MeshData(); var c = v == 0 ? new Rgb(0xEFE8DA, Mat.Fur) : v == 1 ? new Rgb(0xA8653A, Mat.Fur) : new Rgb(0x4A3C36, Mat.Fur); var red = new Rgb(0xD23B2E);
            b.At(0, .1f, 0, 0, -8).Blob(.048f, .046f, .07f, c, v, .04f, 10); for (int i = -2; i <= 2; i++) b.At(0, 0, 0).Limb(P(0, .11f, -.05f), P(i * .012f, .175f - .008f * i * i, -.1f), .02f, .008f, c * .82f, 5); foreach (int s in new[] { -1, 1 }) { b.At(s * .043f, .105f, -.005f).Blob(.014f, .03f, .048f, c * .88f, 0, 0, 8); b.At(0, 0, 0).Limb(P(s * .02f, .06f, 0), P(s * .02f, .004f, .01f), .006f, .005f, new Rgb(0xE0A030), 4); b.At(s * .02f, 0, .018f).Box(.018f, .005f, .03f, new Rgb(0xE0A030)); }
            b.At(0, 0, 0).Limb(P(0, .115f, .045f), P(0, .165f, .07f), .031f, .022f, c, 8); b.At(0, .18f, .073f).Blob(.024f, .025f, .025f, c, 0, 0, 8); b.At(0, 0, 0).Limb(P(0, .177f, .093f), P(0, .17f, .115f), .009f, .002f, new Rgb(0xE8A834), 5); for (int i = 0; i < 3; i++) b.At(0, .203f + .004f * (i % 2), .085f - .014f * i).Blob(.005f, .012f, .009f, red, 0, 0, 5); b.At(0, .158f, .095f).Blob(.006f, .012f, .006f, red, 0, 0, 5); Eyes(b, .02f, .185f, .083f, .0045f); return b;
        }
        public static MeshData Duck(int v)
        {
            var b = new MeshData(); var body = v == 0 ? new Rgb(0xB9AFA2, Mat.Fur) : new Rgb(0x9A7450, Mat.Fur); var head = v == 0 ? new Rgb(0x2F7A54, Mat.Fur) : body * .85f; b.At(0, .03f, 0).Blob(.06f, .045f, .1f, body, v, .02f, 11); b.At(0, .035f, .06f).Blob(.05f, .042f, .045f, v == 0 ? new Rgb(0x7A4630, Mat.Fur) : body, 0, 0, 10);
            b.At(0, 0, 0).Limb(P(0, .05f, -.08f), P(0, .085f, -.13f), .03f, .006f, body * .8f, 7); foreach (int s in new[] { -1, 1 }) b.At(s * .048f, .05f, -.015f).Blob(.014f, .028f, .07f, body * .82f, 0, 0, 8); b.At(0, 0, 0).Limb(P(0, .055f, .07f), P(0, .115f, .085f), .026f, .021f, head, 8); b.At(0, .128f, .092f).Blob(.027f, .026f, .031f, head, 0, 0, 9);
            if (v == 0) b.At(0, .075f, .075f).Lathe(9, new Rgb(0xF4F0E6), 1, 1, (.027f, 0), (.027f, .009f)); b.At(0, .12f, .13f).Blob(.015f, .006f, .024f, new Rgb(0xE6B23A), 0, 0, 7); Eyes(b, .022f, .135f, .108f, .0048f); return b;
        }
        public static MeshData Bird(Rgb c) { var b = new MeshData(); b.At(0, 0, 0).Blob(.03f, .028f, .085f, c, 0, 0, 8); b.At(0, .012f, .085f).Blob(.021f, .02f, .025f, c * .9f, 0, 0, 7); b.At(0, 0, 0).Limb(P(0, .01f, .1f), P(0, .005f, .13f), .007f, .001f, new Rgb(0xE0A83A), 4); b.Slab(P(-.012f, 0, -.07f), P(.012f, 0, -.07f), P(.035f, 0, -.15f), P(-.035f, 0, -.15f), .006f, P(0, -.1f, 0), c * .8f, c * .8f); return b; }
        /// <summary>Rechter Flügel, Drehpunkt an der Schulter.</summary>
        public static MeshData Wing(Rgb c) { var b = new MeshData(); b.Slab(P(0, 0, .04f), P(0, 0, -.035f), P(.11f, .012f, -.04f), P(.11f, .012f, .05f), .006f, P(.05f, -.1f, 0), c, c * .8f); b.Slab(P(.11f, .012f, .05f), P(.11f, .012f, -.04f), P(.24f, 0, -.06f), P(.22f, 0, -.005f), .005f, P(.15f, -.1f, 0), c * .75f, c * .7f); return b; }
        public static MeshData Moth() { var b = new MeshData(); var w = new Rgb(1, 1, 1); b.Slab(P(0, 0, .004f), P(0, 0, -.012f), P(.03f, 0, -.028f), P(.045f, 0, .03f), .001f, P(.02f, -.1f, 0), w, w * .6f); b.Slab(P(0, 0, -.01f), P(0, 0, -.022f), P(.018f, 0, -.045f), P(.03f, 0, -.026f), .001f, P(.02f, -.1f, 0), w * .85f, w * .6f); return b; }

        // ------------------------------------------------------------ Siedler: Werkzeug je Arbeit und Last auf dem Rücken
        public enum Job { Hoe, Axe, Pick, Hammer, Javelin }
        public static MeshData ToolOf(Job j)
        {
            var a = new MeshData(); a.Limb(P(0, -.1f, -.12f), P(0, j == Job.Javelin ? .1f : .12f, j == Job.Javelin ? .5f : .34f), .016f, .014f, Wood, 7);
            switch (j)
            {
                case Job.Hoe: a.At(0, .1f, .33f, 0, 20).Box(.03f, .07f, .06f, Iron * .8f); a.At(0, .05f, .36f, 0, 24).Box(.022f, .15f, .09f, Iron, .75f); break;
                case Job.Axe: a.At(0, .085f, .31f, 0, 28).Box(.034f, .07f, .06f, Iron * .7f); a.Group(0, .09f, .325f); a.Slab(P(.012f, -.03f, .02f), P(.012f, .035f, .0f), P(.004f, .03f, -.0f), P(.004f, -.03f, .02f), .004f, P(0, 0, -.1f), Iron, Iron); a.At(0, -.085f, .0f, 0, 28).Box(.016f, .1f, .1f, Iron * 1.05f, 1.25f); a.Group(); break;
                case Job.Pick: a.At(0, .08f, .31f, 0, 28).Box(.036f, .06f, .05f, Iron * .7f); a.At(0, 0, 0); a.Limb(P(0, .11f, .325f), P(0, -.03f, .4f), .018f, .003f, Iron, 6); a.Limb(P(0, .11f, .325f), P(0, .23f, .235f), .018f, .004f, Iron, 6); break;
                case Job.Hammer: a.At(0, .075f, .315f, 0, 28).Block(.06f, .06f, .13f, Iron * .72f, 5, .02f); a.At(0, .07f, .315f, 0, 28).Box(.065f, .068f, .025f, Brass * .8f); break;
                case Job.Javelin: a.Limb(P(0, .1f, .5f), P(0, .125f, .62f), .024f, .002f, Iron, 5); break;
            }
            return a.At(0, 0, 0);
        }
        /// <summary>Traglast: 0 Nahrung, 1 Holz, 2 Stein, 3 Silber.</summary>
        public static MeshData LoadOf(int res)
        {
            var b = new MeshData(); b.Group(0, .4f, -.17f);
            if (res == 1) { for (int i = 0; i < 6; i++) { float x = -.045f + .045f * (i % 3), y = -.02f + .05f * (i / 3); b.At(0, 0, 0).Limb(P(-.2f, y + .01f * (i % 2), x), P(.2f, y, x), .026f, .024f, new Rgb(0x7E5E42, Mat.Bark), 7); foreach (int s in new[] { -1, 1 }) b.At(s * .212f, y, x, 0, 0).Blob(.004f, .022f, .022f, new Rgb(0xE0BA84), 0, 0, 7); } foreach (int s in new[] { -1, 1 }) b.At(s * .1f, .006f, .0f).Lathe(9, Rope, .16f, 1, (.075f, -.06f), (.084f, 0), (.075f, .07f)); }
            else
            {
                b.At(0, -.13f, 0).Lathe(11, new Rgb(0xA98250, Mat.Straw), 1, .8f, (0, 0), (.075f, .0f), (.1f, .1f), (.115f, .2f), (.105f, .2f), (.09f, .17f), (0, .17f)); foreach (float y in new[] { -.06f, .055f }) b.At(0, y, 0).Lathe(11, DarkWood * 1.3f, 1, .8f, (.1f, 0), (.118f, .004f), (.118f, .02f), (.1f, .022f));
                for (int i = 0; i < 10; i++) { float a = i * 2.4f, r = .075f * MathF.Sqrt((i + .5f) / 10); var at = P(MathF.Cos(a) * r, .065f + .02f * (1 - i / 10f), MathF.Sin(a) * r * .8f); if (res == 0) b.At(at.X, at.Y, at.Z).Blob(.028f, .027f, .028f, i % 3 == 0 ? new Rgb(0xE2B84E) : i % 3 == 1 ? new Rgb(0xC9412F) : new Rgb(0x86AC44), i, 0, 7); else b.At(at.X, at.Y - .02f, at.Z, i * 50).Block(.055f, .05f, .05f, res == 2 ? Rock * 1.05f : new Rgb(0x8A909C, Mat.Silver), i, .25f); }
            }
            foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(s * .07f, -.05f, .06f), P(s * .085f, .16f, .1f), .02f, .012f, Leather); b.Group(); return b;
        }
        public static MeshData Stump()
        {
            var b = new MeshData(); var bark = new Rgb(0x6E523C, Mat.Bark); b.At(0, -.05f, 0).Lathe(10, bark, 1, 1, (.13f, 0), (.09f, .08f), (.08f, .17f), (.07f, .175f)); b.At(0, .118f, 0).Cone(.078f, .072f, .012f, 10, new Rgb(0xDDB680, Mat.Straw)); b.At(0, .128f, 0).Cone(.045f, .04f, .004f, 10, new Rgb(0xC79A62)); b.At(0, .13f, 0).Cone(.016f, .012f, .003f, 8, new Rgb(0xA87A48));
            for (int i = 0; i < 5; i++) { float a = i * 1.257f; b.At(0, 0, 0).Limb(P(MathF.Cos(a) * .06f, .03f, MathF.Sin(a) * .06f), P(MathF.Cos(a) * .19f, -.03f, MathF.Sin(a) * .19f), .03f, .01f, bark, 5); } b.At(.07f, .0f, .1f, 30).Block(.05f, .02f, .03f, new Rgb(0xDDB680, Mat.Planks), 3, .3f); b.At(-.12f, .0f, .07f, 80).Block(.045f, .018f, .025f, new Rgb(0xDDB680, Mat.Planks), 5, .3f); return b.At(0, 0, 0);
        }
    }
}
