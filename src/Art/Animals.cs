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
        static void Eyes(MeshData a, float x, float y, float z, float r) { foreach (int s in new[] { -1, 1 }) { a.At(s * x, y, z).Blob(r, r * 1.05f, r, Dark, 0, 0, 7); a.At(s * (x + r * .55f), y + r * .5f, z + r * .4f).Blob(r * .3f, r * .3f, r * .3f, new Rgb(0xFFFFFF), 0, 0, 5); } }
        /// <summary>Skelett eines Vierbeiners; die Beinpunkte gelten für die linke Seite (Schulter, Knie, Fessel vorn, dann hinten).</summary>
        static int Beast(Model m, V3 body, V3 rump, V3 neck, V3 skull, V3 tail, V3 tail2, float stride, params V3[] l)
        {
            m.Rig = new Rig { Stride = stride }; return m.Rig.Beast = AddQuad(m.Rig, body, rump, neck, skull, tail, tail2, l[0], l[1], l[2], Flip(l[0]), Flip(l[1]), Flip(l[2]), l[3], l[4], l[5], Flip(l[3]), Flip(l[4]), Flip(l[5]));
        }
        /// <summary>Bein mit Muskeln oben, Knie und Fessel; r0/d0 Breite und Tiefe am Rumpf, r1 am Lauf. Gespaltene Klauen.</summary>
        static void Leg(Model m, int i, float r0, float d0, float r1, Rgb upper, Rgb lower, Rgb hoof)
        {
            var b = m.Parts[0].Mesh; int l = Bones.Legs + i * Bones.Leg + 1; V3 a = m.Rig.Joint[l], k = m.Rig.Joint[l + 1], f = m.Rig.Joint[l + 2]; float e = (a.Y - f.Y) * .08f; b.Group(); b.Weigh = p => p.Y > (k.Y + f.Y) / 2 ? (l, l + 1, Step(k.Y + e, k.Y - e, p.Y)) : (l + 1, l + 2, Step(f.Y + e * .6f, f.Y - e * .3f, p.Y));
            b.At(0, 0, 0).Tube(upper, 10, (a + P(0, r0 * 1.1f, 0), r0 * .8f, d0 * .85f), (a, r0, d0), (V3.Mix(a, k, .4f), r0 * .78f, d0 * .7f), (V3.Mix(a, k, .8f), r1 * 1.35f, r1 * 1.6f), (k, r1 * 1.25f, r1 * 1.4f), (V3.Mix(k, f, .25f), r1, r1 * 1.1f)); b.Tube(lower, 8, (V3.Mix(k, f, .12f), r1 * 1.08f, r1 * 1.22f), (V3.Mix(k, f, .5f), r1 * .92f, r1 * 1.02f), (V3.Mix(k, f, .85f), r1 * .95f, r1 * 1.05f), (f, r1 * 1.2f, r1 * 1.3f), (f + P(0, -f.Y * .5f, r1 * .3f), r1 * 1.05f, r1 * 1.2f));
            On(b, l + 2); foreach (int s in new[] { -1, 1 }) b.At(f.X + s * r1 * .55f, 0, f.Z + r1 * .55f).Lathe(7, hoof, .62f, 1.35f, (0, 0), (r1 * 1.05f, 0), (r1 * .9f, f.Y * .4f), (0, f.Y * .62f));
        }

        static void Sheep(Model m, int v)
        {
            var wool = v % 9 == 4 ? new Rgb(0x6E5A4A, Mat.Fur) : v % 3 == 1 ? new Rgb(0xE3D9C4, Mat.Fur) : new Rgb(0xF2ECDF, Mat.Fur); var face = v % 3 == 2 ? new Rgb(0xD9C6A8, Mat.Fur) : new Rgb(0x3E352F, Mat.Fur);
            Beast(m, P(0, .27f, .05f), P(0, .27f, -.05f), P(0, .3f, .14f), P(0, .375f, .215f), P(0, .3f, -.18f), P(0, .24f, -.205f), .42f, P(-.055f, .21f, .1f), P(-.055f, .115f, .108f), P(-.055f, .034f, .102f), P(-.06f, .215f, -.1f), P(-.06f, .118f, -.135f), P(-.06f, .034f, -.12f)); var b = m.Parts[0].Mesh;
            Barreled(b, 0, -.08f, .08f); b.At(0, .27f, 0).Blob(.115f, .105f, .18f, wool * .8f, v, 0, 12); const int n = 52;
            for (int i = 0; i < n; i++) { float yy = 1 - 1.75f * (i + .5f) / n, r = MathF.Sqrt(MathF.Max(0, 1 - yy * yy)), a = i * 2.39996f, q = .042f + .014f * MeshData.Hash(v, i); b.At(MathF.Cos(a) * r * .112f, .275f + yy * .098f, MathF.Sin(a) * r * .178f).Blob(q, q * .9f, q, wool * (.9f + .14f * MeshData.Hash(v + 3, i)), i, .22f, 7); }
            b.Weigh = p => (Bones.Tail, Bones.Tail2, Step(.28f, .23f, p.Y)); b.At(0, 0, 0).Tube(wool, 7, (P(0, .31f, -.175f), .02f, .02f), (P(0, .285f, -.2f), .026f, .024f), (P(0, .24f, -.21f), .022f, .02f), (P(0, .2f, -.21f), .008f, .008f));
            b.Weigh = p => p.Z < .19f ? (Bones.Body, Bones.Neck, Step(.1f, .17f, p.Z)) : (Bones.Neck, Bones.Skull, Step(.19f, .225f, p.Z)); b.At(0, 0, 0).Tube(wool, 10, (P(0, .285f, .1f), .068f, .075f), (P(0, .32f, .165f), .057f, .062f), (P(0, .37f, .215f), .046f, .048f)); for (int i = 0; i < 9; i++) { float a = i * 2.4f, t = i / 9f; b.At(MathF.Cos(a) * .045f, .3f + .06f * t + MathF.Sin(a) * .03f, .13f + .075f * t).Blob(.027f, .025f, .027f, wool * (.93f + .1f * MeshData.Hash(i, v)), i, .2f, 6); }
            On(b, Bones.Skull); b.Group(0, .31f, .15f); b.At(0, 0, 0).Tube(face, 10, (P(0, .098f, .035f), .03f, .032f), (P(0, .08f, .07f), .044f, .046f), (P(0, .055f, .115f), .035f, .037f), (P(0, .036f, .15f), .025f, .026f), (P(0, .028f, .168f), .017f, .016f)); b.At(0, .032f, .168f).Blob(.019f, .013f, .009f, face * .6f, 0, 0, 7); for (int i = 0; i < 5; i++) b.At((i - 2) * .018f, .118f + .006f * (i % 2), .048f + .01f * (i % 2)).Blob(.024f, .021f, .024f, wool, i + 5, .2f, 6);
            foreach (int s in new[] { -1, 1 }) { b.At(s * .06f, .082f, .05f, 0, 0).Blob(.034f, .012f, .017f, face, 0, 0, 7); b.At(s * .062f, .083f, .056f).Blob(.024f, .006f, .009f, new Rgb(0xB08878, Mat.Skin), 0, 0, 6); } Eyes(b, .037f, .083f, .092f, .0085f);
            if (v % 3 == 0) foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 7; i++) { float a = i * .7f, d = (i + 1) * .7f; V3 Q(float t) => P(s * (.045f + .012f * t), .1f + .034f * MathF.Sin(t + .6f), .03f - .037f * MathF.Cos(t + .6f) + .02f); b.At(0, 0, 0).Limb(Q(a), Q(d), .016f - .0018f * i, .0145f - .0018f * i, new Rgb(0xB9A27C, Mat.Bark) * (i % 2 == 0 ? 1 : .88f), 6); }
            for (int i = 0; i < 4; i++) Leg(m, i, .036f, .044f, .0145f, wool * .9f, face, Dark); m.Height = .45f;
        }
        static void Deer(Model m, int v)
        {
            bool stag = v % 3 == 0; var c = v % 3 == 1 ? new Rgb(0xB07A4C, Mat.Fur) : new Rgb(0x9C6A42, Mat.Fur); var pale = new Rgb(0xE8D8BC, Mat.Fur);
            Beast(m, P(0, .5f, .08f), P(0, .5f, -.08f), P(0, .54f, .2f), P(0, .8f, .305f), P(0, .56f, -.26f), P(0, .52f, -.285f), .95f, P(-.052f, .43f, .165f), P(-.052f, .235f, .175f), P(-.052f, .055f, .165f), P(-.06f, .44f, -.17f), P(-.06f, .255f, -.245f), P(-.06f, .055f, -.215f)); var b = m.Parts[0].Mesh;
            Barreled(b, 0, -.13f, .12f); b.At(0, 0, 0).Tube(c, 15, (P(0, .53f, -.285f), .03f, .035f), (P(0, .525f, -.25f), .075f, .085f), (P(0, .52f, -.18f), .102f, .115f), (P(0, .505f, -.08f), .092f, .1f), (P(0, .5f, .03f), .094f, .105f), (P(0, .505f, .13f), .092f, .118f), (P(0, .52f, .21f), .07f, .1f), (P(0, .53f, .25f), .035f, .05f)); b.At(0, .448f, .02f).Blob(.07f, .062f, .19f, pale, 0, 0, 12);
            foreach (int s in new[] { -1, 1 }) { b.At(s * .055f, .485f, -.18f).Blob(.055f, .095f, .08f, c * 1.02f, 0, 0, 10); b.At(s * .05f, .475f, .16f).Blob(.048f, .092f, .062f, c * .97f, 0, 0, 10); } b.At(0, .535f, -.272f, 0, 20).Blob(.045f, .055f, .024f, pale, 0, 0, 9);
            for (int i = 0; i < 9; i++) b.At(0, .605f + .012f * MathF.Cos(i * .8f), -.2f + .05f * i).Blob(.016f, .014f, .032f, c * .72f, i, .1f, 6); if (!stag) for (int i = 0; i < 30; i++) { float z = -.22f + .4f * MeshData.Hash(v, i), s = i % 2 * 2 - 1, a = .35f + .75f * MeshData.Hash(v + 1, i); b.At(s * MathF.Sin(a) * .094f, .505f + MathF.Cos(a) * .102f, z).Blob(.012f, .011f, .014f, pale, 0, 0, 5); }
            b.Weigh = p => (Bones.Tail, Bones.Tail2, Step(.55f, .51f, p.Y)); b.At(0, 0, 0).Tube(c * .7f, 7, (P(0, .57f, -.25f), .02f, .018f), (P(0, .55f, -.285f), .024f, .018f), (P(0, .5f, -.3f), .016f, .012f), (P(0, .47f, -.3f), .005f, .005f)); b.At(0, .515f, -.288f, 0, -8).Blob(.018f, .04f, .01f, pale, 0, 0, 7);
            b.Weigh = p => p.Y < .7f ? (Bones.Body, Bones.Neck, Step(.5f, .6f, p.Y)) : (Bones.Neck, Bones.Skull, Step(.755f, .8f, p.Y)); b.At(0, 0, 0).Tube(c, 12, (P(0, .5f, .165f), .07f, .095f), (P(0, .575f, .225f), .058f, .078f), (P(0, .66f, .265f), .046f, .059f), (P(0, .74f, .29f), .041f, .05f), (P(0, .8f, .305f), .042f, .046f), (P(0, .825f, .31f), .03f, .03f)); b.Limb(P(0, .57f, .28f), P(0, .74f, .325f), .033f, .024f, pale, 8);
            On(b, Bones.Skull); b.Group(0, .56f, .2f); b.At(0, 0, 0).Tube(c, 11, (P(0, .262f, .068f), .03f, .032f), (P(0, .262f, .1f), .046f, .044f), (P(0, .245f, .145f), .041f, .04f), (P(0, .225f, .19f), .028f, .028f), (P(0, .213f, .225f), .022f, .021f), (P(0, .21f, .24f), .014f, .013f)); b.At(0, .217f, .241f).Blob(.017f, .014f, .011f, Dark, 0, 0, 8); b.At(0, .203f, .205f).Blob(.02f, .012f, .035f, pale, 0, 0, 7); Eyes(b, .041f, .253f, .14f, .0105f);
            foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Tube(c, 7, (P(s * .033f, .28f, .083f), .012f, .012f), (P(s * .07f, .3f, .066f), .024f, .012f), (P(s * .1f, .318f, .053f), .017f, .009f), (P(s * .122f, .326f, .045f), .003f, .003f)); b.Limb(P(s * .055f, .294f, .082f), P(s * .1f, .316f, .064f), .011f, .003f, pale, 5); }
            if (stag)
            {
                var horn = new Rgb(0xC9AE84, Mat.Bark);
                foreach (int s in new[] { -1, 1 })
                {
                    var q = new[] { P(s * .022f, .285f, .1f), P(s * .06f, .36f, .06f), P(s * .12f, .45f, .04f), P(s * .135f, .55f, .06f), P(s * .105f, .63f, .1f) }; b.At(q[0].X, q[0].Y, q[0].Z).Blob(.018f, .011f, .018f, horn * .8f, 3, .15f, 7); b.At(0, 0, 0);
                    for (int i = 0; i < 4; i++) b.Limb(q[i], q[i + 1], .013f - .002f * i, .011f - .002f * i, horn, 6);
                    b.Limb(q[0] + P(s * .008f, .02f, 0), P(s * .05f, .34f, .18f), .009f, .002f, horn, 5); b.Limb(q[1], P(s * .09f, .4f, .15f), .009f, .002f, horn, 5); b.Limb(q[2], P(s * .19f, .5f, .1f), .008f, .002f, horn, 5); b.Limb(q[3], P(s * .18f, .62f, .03f), .007f, .002f, horn, 5); b.Limb(q[3], P(s * .16f, .64f, .1f), .006f, .002f, horn, 5);
                }
                b.Group(); b.Weigh = p => (Bones.Body, Bones.Neck, Step(.52f, .62f, p.Y)); for (int i = 0; i < 12; i++) { float a = -1.5f + i * .27f, y = .6f + .06f * (i % 3); b.At(MathF.Sin(a) * .058f, y, .235f + .02f * (i % 3) + MathF.Cos(a) * .045f, a * 57, 14).Blob(.024f, .055f, .018f, c * (.68f + .06f * (i % 3)), i, .15f, 6); }
            }
            b.Group(); for (int i = 0; i < 4; i++) Leg(m, i, i < 2 ? .036f : .045f, i < 2 ? .05f : .075f, .0145f, c, c * .8f, Dark); m.Height = .85f;
        }
        static void Boar(Model m, int v)
        {
            var c = new Rgb(v % 2 == 0 ? 0x5B4637 : 0x6E513C, Mat.Fur); var dk = c * .62f;
            Beast(m, P(0, .31f, .07f), P(0, .3f, -.07f), P(0, .32f, .2f), P(0, .31f, .3f), P(0, .34f, -.27f), P(0, .25f, -.315f), .72f, P(-.07f, .235f, .14f), P(-.07f, .13f, .152f), P(-.07f, .042f, .142f), P(-.072f, .24f, -.16f), P(-.072f, .135f, -.205f), P(-.072f, .042f, -.185f)); var b = m.Parts[0].Mesh;
            Barreled(b, 0, -.1f, .1f); b.At(0, 0, 0).Tube(c, 15, (P(0, .31f, -.29f), .035f, .04f), (P(0, .3f, -.25f), .09f, .095f), (P(0, .295f, -.17f), .12f, .125f), (P(0, .295f, -.05f), .128f, .132f), (P(0, .315f, .07f), .13f, .15f), (P(0, .33f, .16f), .122f, .148f), (P(0, .325f, .23f), .085f, .11f)); foreach (int s in new[] { -1, 1 }) b.At(s * .075f, .27f, .14f).Blob(.06f, .1f, .075f, c * .95f, 2, .03f, 9);
            for (int i = 0; i < 26; i++) { float t = i / 25f, z = .24f - .46f * t, y = .485f - .09f * t * t - .03f * MathF.Abs(t - .3f); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Limb(P(s * .008f, y - .03f, z), P(s * (.018f + .01f * MeshData.Hash(i, 2)), y + .035f + .024f * MeshData.Hash(i, 1), z - .035f), .012f, .002f, dk, 4); } for (int i = 0; i < 40; i++) { float a = (MeshData.Hash(i, 7) - .5f) * 3.6f, z = -.22f + .42f * MeshData.Hash(i, 8); var q = P(MathF.Sin(a) * .13f, .3f + MathF.Cos(a) * .135f, z); b.Limb(q, q + P(MathF.Sin(a) * .012f, -.012f, -.035f), .006f, .001f, dk, 3); }
            b.Weigh = p => (Bones.Tail, Bones.Tail2, Step(.28f, .24f, p.Y)); b.At(0, 0, 0).Limb(P(0, .34f, -.275f), P(.01f, .27f, -.315f), .012f, .009f, c, 6); b.Limb(P(.01f, .27f, -.315f), P(.02f, .2f, -.32f), .009f, .006f, c, 5); b.At(.022f, .185f, -.32f).Blob(.014f, .03f, .012f, dk, 1, .2f, 6);
            b.Weigh = p => p.Z < .27f ? (Bones.Body, Bones.Neck, Step(.17f, .25f, p.Z)) : (Bones.Neck, Bones.Skull, Step(.27f, .32f, p.Z)); b.At(0, 0, 0).Tube(c * .95f, 12, (P(0, .33f, .17f), .112f, .128f), (P(0, .325f, .25f), .098f, .108f), (P(0, .31f, .32f), .082f, .086f), (P(0, .29f, .38f), .055f, .058f));
            On(b, Bones.Skull); b.Group(0, .31f, .23f); b.At(0, 0, 0).Tube(c * .88f, 11, (P(0, 0, .09f), .074f, .076f), (P(0, -.02f, .145f), .055f, .056f), (P(0, -.04f, .2f), .04f, .041f), (P(0, -.053f, .235f), .037f, .035f)); b.At(0, -.056f, .243f, 0, 78).Cone(.038f, .036f, .018f, 11, new Rgb(0x8E6858, Mat.Skin));
            foreach (int s in new[] { -1, 1 }) { b.At(s * .014f, -.052f, .263f).Blob(.007f, .009f, .004f, Dark, 0, 0, 5); b.At(0, 0, 0).Limb(P(s * .034f, -.066f, .18f), P(s * .056f, -.05f, .2f), .011f, .009f, new Rgb(0xF0E8D2), 6); b.Limb(P(s * .056f, -.05f, .2f), P(s * .055f, .005f, .205f), .009f, .002f, new Rgb(0xF6F0E0), 6); b.Tube(dk, 6, (P(s * .055f, .055f, .02f), .016f, .012f), (P(s * .072f, .1f, .008f), .026f, .012f), (P(s * .086f, .15f, -.005f), .004f, .004f)); }
            Eyes(b, .057f, .028f, .115f, .009f); b.Group(); for (int i = 0; i < 4; i++) Leg(m, i, .05f, i < 2 ? .058f : .068f, .02f, c * .9f, dk, Dark); m.Height = .55f;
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
        /// <summary>Scythe Sense, Peel Brotschieber, Paddle Rührholz, Mug Bierkrug eines Gastes, Stick Wanderstab, Rod Angel.</summary>
        public enum Job { Hoe, Axe, Pick, Hammer, Javelin, Basket, Knife, Scythe, Peel, Paddle, Mug, Stick, Hops, Rod }
        public const int Jobs = 14;
        /// <summary>Werkzeug in der rechten Hand: Griff im Ursprung der Faust, Stiel entlang +Z, Schneide nach unten.</summary>
        public static MeshData ToolOf(Job j)
        {
            var a = new MeshData { Bone = Bones.HandR }; a.Group(GripR.X, GripR.Y, GripR.Z);
            switch (j)
            {
                case Job.Hoe: Haft(a, -.26f, .46f, .0145f, Wood); a.At(0, 0, .45f).Box(.03f, .035f, .04f, Iron * .8f); a.At(0, 0, 0).Slab(P(-.055f, -.005f, .47f), P(.055f, -.005f, .47f), P(.066f, -.12f, .43f), P(-.066f, -.12f, .43f), .01f, P(0, -.06f, .2f), Iron, Iron * 1.2f); break;
                case Job.Axe: Haft(a, -.2f, .36f, .0155f, Wood * 1.05f); Wrap(a, -.17f, -.07f, .017f, Leather, 4); a.At(0, -.03f, .315f).Box(.036f, .06f, .055f, Iron * .7f); foreach (int s in new[] { -1, 1 }) a.At(0, 0, 0).Slab(P(0, -.02f, .295f), P(0, -.02f, .335f), P(0, -.13f, .375f), P(0, -.13f, .25f), .011f, P(-s, -.07f, .315f), Iron * .95f, Iron * 1.25f); a.At(0, .03f, .315f).Box(.03f, .025f, .045f, Iron * .6f); break;
                case Job.Pick: Haft(a, -.22f, .38f, .0155f, Wood); Wrap(a, -.19f, -.08f, .017f, Leather, 4); a.At(0, -.028f, .355f).Box(.04f, .056f, .05f, Iron * .7f); a.At(0, 0, 0).Limb(P(0, 0, .36f), P(0, -.1f, .35f), .02f, .014f, Iron, 6); a.Limb(P(0, -.1f, .35f), P(0, -.19f, .315f), .014f, .002f, Iron * 1.1f, 6); a.Limb(P(0, 0, .36f), P(0, .1f, .35f), .02f, .013f, Iron, 6); a.Limb(P(0, .1f, .35f), P(0, .17f, .325f), .013f, .003f, Iron * 1.1f, 6); break;
                case Job.Hammer: Haft(a, -.08f, .24f, .0135f, Wood * 1.1f); a.At(0, -.075f, .215f).Block(.055f, .15f, .06f, Iron * .72f, 5, .02f); a.At(0, -.02f, .215f).Box(.062f, .04f, .067f, Brass * .8f); break;
                case Job.Javelin: Haft(a, -.36f, .42f, .0125f, Wood * 1.1f); Wrap(a, -.05f, .05f, .014f, Rope, 5); a.At(0, 0, 0).Limb(P(0, 0, .42f), P(0, 0, .56f), .024f, .001f, Iron, 6); break;
                case Job.Knife: Haft(a, -.045f, .04f, .012f, DarkWood * 1.2f); a.At(0, 0, .04f, 0, 90).Lathe(4, Iron * 1.2f, .3f, 1, (.016f, 0), (.018f, .05f), (.012f, .11f), (0, .15f)); break;
                case Job.Scythe: // Blatt nach links, damit der Schwung von rechts schneidet
                    {
                        a.At(0, 0, 0).Limb(P(0, 0, -.36f), P(0, .012f, .06f), .0135f, .0135f, Wood, 7); a.Limb(P(0, .012f, .06f), P(0, -.02f, .47f), .0135f, .012f, Wood, 7); foreach (float z in new[] { -.2f, .02f }) a.Limb(P(0, .004f, z), P(0, .062f, z), .009f, .01f, DarkWood * 1.3f, 6); a.At(0, -.02f, .45f).Box(.03f, .03f, .045f, Iron * .7f);
                        V3 Edge(float t, float w) => P(-.36f * t, -.02f, .465f + .075f * MathF.Sin(t * 2.6f) + w * (1 - .75f * t)); for (int i = 0; i < 7; i++) { float t = i / 7f, u = (i + 1) / 7f; a.At(0, 0, 0).Slab(Edge(t, -.024f), Edge(u, -.024f), Edge(u, .026f), Edge(t, .026f), .005f, P(-.18f, -1, .4f), Iron * 1.3f, Iron * 1.1f); a.Beam(Edge(t, .026f), Edge(u, .026f), .012f, .012f, Iron * .8f); } break;
                    }
                case Job.Peel: Haft(a, -.44f, .52f, .0125f, Wood * 1.1f); a.At(0, -.008f, .61f).Box(.17f, .012f, .22f, Wood * 1.2f, .96f); a.At(0, 0, 0).Slab(P(-.02f, 0, .44f), P(.02f, 0, .44f), P(.08f, 0, .52f), P(-.08f, 0, .52f), .008f, P(0, -1, .5f), Wood * 1.15f, Wood); foreach (int s in new[] { -1, 1 }) a.At(s * .042f, .022f, .61f + .03f * s, 40 * s).Blob(.046f, .028f, .04f, Loaf * 1.05f, s + 2, .05f, 9); break;
                case Job.Paddle: Haft(a, -.32f, .3f, .0135f, Wood * 1.05f); a.At(0, -.006f, .37f).Box(.08f, .013f, .19f, Wood * .95f, .9f); foreach (int s in new[] { -1, 1 }) a.At(s * .02f, -.0075f, .38f).Box(.018f, .0155f, .07f, DarkWood * .6f); break;
                case Job.Mug: a.At(0, -.045f, .028f).Lathe(11, Wood * .95f, 1, 1, (0, 0), (.037f, 0), (.0335f, .088f), (.027f, .088f), (.027f, .072f), (0, .072f)); foreach (float y in new[] { -.03f, .018f }) a.At(0, y, .028f).Lathe(11, Iron * .6f, 1, 1, (.032f, 0), (.0385f, .001f), (.0375f, .011f), (.032f, .012f)); a.At(0, .036f, .028f).Blob(.028f, .015f, .028f, new Rgb(0xF6EED6), 3, .14f, 8); break;
                case Job.Stick: Haft(a, -.55f, .36f, .0125f, DarkWood * 1.3f); a.At(0, 0, .37f).Blob(.021f, .021f, .024f, DarkWood * 1.4f, 2, .15f, 8); break;
                case Job.Rod: Rod(a); break;
                case Job.Basket: case Job.Hops: // Korb am linken Arm
                    a.Bone = Bones.HandL; a.Group(GripL.X - .01f, GripL.Y - .16f, GripL.Z); a.At(0, 0, 0).Lathe(12, new Rgb(0xA98250, Mat.Straw), 1, .85f, (0, 0), (.065f, .0f), (.09f, .06f), (.1f, .105f), (.09f, .105f), (.075f, .08f), (0, .08f)); foreach (float y in new[] { .03f, .09f }) a.At(0, y, 0).Lathe(12, DarkWood * 1.4f, 1, .85f, (.075f + y * .2f, 0), (.09f + y * .15f, .003f), (.09f + y * .15f, .014f), (.075f + y * .2f, .016f));
                    a.At(0, 0, 0); for (int i = 0; i < 8; i++) { float q = i * MathF.PI / 8, w = (i + 1) * MathF.PI / 8; a.Limb(P(0, .1f + MathF.Sin(q) * .075f, MathF.Cos(q) * .08f), P(0, .1f + MathF.Sin(w) * .075f, MathF.Cos(w) * .08f), .008f, .008f, DarkWood * 1.4f, 5); } for (int i = 0; i < 14; i++) { float q = i * 2.4f, r = .07f * MathF.Sqrt((i + .5f) / 14); a.At(MathF.Cos(q) * r, .088f + .014f * (1 - i / 14f), MathF.Sin(q) * r * .85f).Blob(.0165f, j == Job.Hops ? .021f : .0165f, .0165f, j == Job.Hops ? i % 3 == 0 ? new Rgb(0x8FB04E) : new Rgb(0xBFD37C) : i % 4 == 0 ? new Rgb(0x8E2A4E) : new Rgb(0xC23A3A), 0, 0, 6); } break;
            }
            a.Group(); Natural(a, 0); return a;
        }
        /// <summary>Traglast in der Reihenfolge der Waren, dazu 9 = Bündel eines Wanderers, 10 = Korb mit Fischen und 11 = Reliquienschrein.</summary>
        public const int Loads = 12;
        public static MeshData LoadOf(int res)
        {
            var b = new MeshData { Bone = Bones.Chest }; b.Group(0, .4f, -.17f);
            if (res >= 4) { Wares(b, res); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(s * .07f, -.05f, .06f), P(s * .085f, .16f, .1f), .02f, .012f, Leather); b.Group(); Natural(b, 0); return b; }
            if (res == 1) { for (int i = 0; i < 6; i++) { float x = -.045f + .045f * (i % 3), y = -.02f + .05f * (i / 3); b.At(0, 0, 0).Limb(P(-.2f, y + .01f * (i % 2), x), P(.2f, y, x), .026f, .024f, new Rgb(0x7E5E42, Mat.Bark), 7); foreach (int s in new[] { -1, 1 }) b.At(s * .212f, y, x, 0, 0).Blob(.004f, .022f, .022f, new Rgb(0xE0BA84), 0, 0, 7); } foreach (int s in new[] { -1, 1 }) b.At(s * .1f, .006f, .0f).Lathe(9, Rope, .16f, 1, (.075f, -.06f), (.084f, 0), (.075f, .07f)); }
            else
            {
                b.At(0, -.13f, 0).Lathe(11, new Rgb(0xA98250, Mat.Straw), 1, .8f, (0, 0), (.075f, .0f), (.1f, .1f), (.115f, .2f), (.105f, .2f), (.09f, .17f), (0, .17f)); foreach (float y in new[] { -.06f, .055f }) b.At(0, y, 0).Lathe(11, DarkWood * 1.3f, 1, .8f, (.1f, 0), (.118f, .004f), (.118f, .02f), (.1f, .022f));
                for (int i = 0; i < 10; i++) { float a = i * 2.4f, r = .075f * MathF.Sqrt((i + .5f) / 10); var at = P(MathF.Cos(a) * r, .065f + .02f * (1 - i / 10f), MathF.Sin(a) * r * .8f); if (res == 0) b.At(at.X, at.Y, at.Z).Blob(.028f, .027f, .028f, i % 3 == 0 ? new Rgb(0xE2B84E) : i % 3 == 1 ? new Rgb(0xC9412F) : new Rgb(0x86AC44), i, 0, 7); else b.At(at.X, at.Y - .02f, at.Z, i * 50).Block(.055f, .05f, .05f, res == 2 ? Rock * 1.05f : new Rgb(0x8A909C, Mat.Silver), i, .25f); }
            }
            foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(s * .07f, -.05f, .06f), P(s * .085f, .16f, .1f), .02f, .012f, Leather); b.Group(); Natural(b, 0); return b;
        }
        static void Wares(MeshData b, int res)
        {
            var straw = new Rgb(0xE0B84E, Mat.Straw); switch (res)
            {
                case 4: // Garbe
                    b.At(0, 0, 0).Limb(P(0, -.19f, -.01f), P(0, .01f, 0), .088f, .058f, straw * .9f, 10); b.Limb(P(0, .01f, 0), P(0, .2f, -.03f), .058f, .105f, straw, 10); b.At(0, -.004f, 0).Lathe(10, Rope * .8f, 1, 1, (.05f, 0), (.069f, .005f), (.069f, .026f), (.05f, .03f));
                    for (int i = 0; i < 14; i++) { float a = i * 2.4f, r = .1f * MathF.Sqrt((i + .5f) / 14); V3 o = P(MathF.Cos(a) * r, .2f, -.03f + MathF.Sin(a) * r); b.At(0, 0, 0).Limb(o, o + P(MathF.Cos(a) * .03f, .08f + .02f * (i % 3), MathF.Sin(a) * .03f), .014f, .005f, straw * (1 + .06f * (i % 3)), 4); } break;
                case 5: // Mehlsack quer über der Schulter
                    { var c = new Rgb(0xEAE2D0, Mat.Cloth); b.At(0, .1f, .01f, 8).Blob(.18f, .085f, .1f, c, 3, .05f, 12); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Limb(P(s * .15f, .1f, .01f), P(s * .215f, .115f, .02f), .045f, .03f, c * .95f, 8); b.At(.17f, .105f, .015f, 90, 90).Lathe(9, Rope, 1, 1, (.03f, 0), (.048f, .004f), (.048f, .014f), (.03f, .018f)); break; }
                case 8: // Fässchen auf dem Tragreff
                    foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(s * .075f, -.17f, .045f), P(s * .07f, .2f, .06f), .02f, .022f, DarkWood); b.Beam(P(s * .075f, -.13f, .04f), P(s * .075f, -.13f, -.12f), .02f, .02f, DarkWood); } b.At(-.14f, -.015f, -.045f, 90, 90).Lathe(13, Wood * .95f, 1, 1, (0, 0), (.08f, 0), (.103f, .07f), (.108f, .14f), (.103f, .21f), (.08f, .28f), (0, .28f));
                    foreach (float k in new[] { .02f, .075f, .185f, .24f }) { float q = .108f * (1.0f - .7f * (k / .28f - .5f) * (k / .28f - .5f)); b.At(-.14f + k, -.015f, -.045f, 90, 90).Lathe(13, Iron * .55f, 1, 1, (q * .95f, 0), (q + .006f, .002f), (q + .006f, .019f), (q * .95f, .021f)); } break;
                case 10: Catch(b); break;
                case 11: // Schrein auf einem Tragreff
                    foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(s * .1f, -.17f, .045f), P(s * .09f, .26f, .06f), .022f, .024f, DarkWood); b.Beam(P(s * .1f, -.09f, .04f), P(s * .1f, -.09f, -.2f), .022f, .022f, DarkWood); } b.At(0, -.08f, -.08f).Box(.4f, .025f, .22f, Wood); b.At(0, -.056f, -.08f).Box(.36f, .008f, .21f, new Rgb(0x8E2F38, Mat.Cloth)); Reliquary(b, 0, -.055f, -.08f, .34f); break;
                case 9: // Bündel und zusammengerollte Decke
                    b.At(0, .0f, -.02f).Blob(.105f, .1f, .085f, new Rgb(0xA8794E, Mat.Cloth), 5, .1f, 10); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Limb(P(0, .085f, -.02f), P(s * .05f, .13f, -.03f), .02f, .012f, new Rgb(0xA8794E, Mat.Cloth) * .9f, 6); b.Limb(P(-.16f, .13f, .01f), P(.16f, .13f, .01f), .046f, .046f, new Rgb(0x6E7E8A, Mat.Cloth), 10); foreach (int s in new[] { -1, 1 }) b.At(s * .09f, .13f, .01f, 90, 90).Lathe(10, Leather, 1, 1, (.04f, 0), (.051f, .002f), (.051f, .018f), (.04f, .02f)); break;
                default: // Korb mit Broten oder Hopfendolden
                    {
                        bool hop = res == 7; float hi = hop ? .26f : .2f; b.At(0, -.13f, 0).Lathe(11, new Rgb(0xA98250, Mat.Straw), 1, .8f, (0, 0), (.075f, .0f), (.1f, .1f), (.118f, hi), (.108f, hi), (.092f, hi - .03f), (0, hi - .03f)); foreach (float y in new[] { -.06f, hi - .145f }) b.At(0, y, 0).Lathe(11, DarkWood * 1.3f, 1, .8f, (.1f, 0), (.12f, .004f), (.12f, .02f), (.1f, .022f)); int n = hop ? 22 : 7;
                        for (int i = 0; i < n; i++) { float a = i * 2.4f, r = .085f * MathF.Sqrt((i + .5f) / n), y = hi - .125f + .03f * (1 - i / (float)n); if (hop) b.At(MathF.Cos(a) * r, y, MathF.Sin(a) * r * .8f).Blob(.02f, .026f, .02f, new Rgb(0xA9C060) * (.85f + .06f * (i % 5)), i, .12f, 6); else b.At(MathF.Cos(a) * r, y + .008f, MathF.Sin(a) * r * .8f, i * 53).Blob(.05f, .031f, .038f, (i % 2 == 0 ? Crust : Loaf) * 1.05f, i, .05f, 8); } break;
                    }
            }
        }
        public static MeshData Stump()
        {
            var b = new MeshData(); var bark = new Rgb(0x6E523C, Mat.Bark); b.At(0, -.05f, 0).Lathe(10, bark, 1, 1, (.13f, 0), (.09f, .08f), (.08f, .17f), (.07f, .175f)); b.At(0, .118f, 0).Cone(.078f, .072f, .012f, 10, new Rgb(0xDDB680, Mat.Straw)); b.At(0, .128f, 0).Cone(.045f, .04f, .004f, 10, new Rgb(0xC79A62)); b.At(0, .13f, 0).Cone(.016f, .012f, .003f, 8, new Rgb(0xA87A48));
            for (int i = 0; i < 5; i++) { float a = i * 1.257f; b.At(0, 0, 0).Limb(P(MathF.Cos(a) * .06f, .03f, MathF.Sin(a) * .06f), P(MathF.Cos(a) * .19f, -.03f, MathF.Sin(a) * .19f), .03f, .01f, bark, 5); } b.At(.07f, .0f, .1f, 30).Block(.05f, .02f, .03f, new Rgb(0xDDB680, Mat.Planks), 3, .3f); b.At(-.12f, .0f, .07f, 80).Block(.045f, .018f, .025f, new Rgb(0xDDB680, Mat.Planks), 5, .3f); return b.At(0, 0, 0);
        }
    }
}
