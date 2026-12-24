using System;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Knochen der Geräte, danach folgen zwei Mann Bedienung.</summary>
    public static class Gears { public const int Frame = 0, Mover = 1, Winch = 2, AxleA = 3, AxleB = 4, Shot = 5, BowL = 6, BowR = 7, Count = 8; }

    /// <summary>Belagerungsgeräte mit drehenden Rädern, beweglichen Teilen und Mannschaft.</summary>
    public static partial class Models
    {
        static void Engine(Model m, float r, V3 mover, V3 winch, V3 axleA, V3 axleB, V3 shot, V3? bow = null)
        {
            var g = m.Rig = new Rig(); g.Engine = g.Add(0, 0, 0); g.WheelRadius = r; foreach (var p in new[] { mover, winch, axleA, axleB, shot, bow ?? P(0, 0, 0), Flip(bow ?? P(0, 0, 0)) }) g.Add(p.X, p.Y, p.Z);
        }
        static void Crew(Model m, Rgb team, int v)
        {
            for (int i = 0; i < 2; i++)
            {
                int w = v + 1 + i; int o = Person(m, i == 0 ? team : Cloth * .92f, i == 0 ? Leather : team, w, hat: i == 0 ? 1 : 0, sleeves: 0, arms: Linen); var b = m.Parts[0].Mesh; Trunked(b, o);
                b.At(0, .37f, .1f).Box(.15f, .16f, .02f, Leather * 1.15f, .8f); b.At(0, .2f, .112f, 0, 5).Box(.17f, .15f, .012f, Leather * 1.15f, .92f); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(s * .055f, .525f, .112f), P(s * .075f, .612f, .055f), .018f, .01f, Leather); Gear(b, o, w);
            }
        }
        static void Pair(MeshData b, int bone, float x, float y, float z, float r, float w) { b.Weigh = null; b.Bone = bone; foreach (int s in new[] { -1, 1 }) { Wheel(b, s * x, y, z, r, w); for (int i = 0; i < 8; i++) { float a = (i + .5f) * .785f; b.At(s * (x + w * .55f), y + MathF.Cos(a) * r * .9f, z + MathF.Sin(a) * r * .9f).Blob(.008f, .011f, .011f, Iron, 0, 0, 5); } b.At(s * (x + w), y, z).Blob(.018f, r * .2f, r * .2f, Iron * .7f, 0, 0, 8); } b.At(0, 0, 0).Limb(P(-x - w * .5f, y, z), P(x + w * .5f, y, z), .03f, .03f, DarkWood, 8); }
        static void Coil(MeshData b, V3 p, V3 q, float r, int n) { b.At(0, 0, 0); b.Limb(p, q, r * .88f, r * .88f, Rope * .8f, 9); for (int i = 0; i < n; i++) { float t = (i + .1f) / n, u = (i + .75f) / n; b.Limb(V3.Mix(p, q, t), V3.Mix(p, q, u), r, r, Rope * (i % 2 == 0 ? 1.05f : .92f), 9); } }
        /// <summary>Winde mit Trommel und Speichengriffen an beiden Enden.</summary>
        static void Drum(MeshData b, V3 c, float half, float r, float grip)
        {
            b.At(0, 0, 0).Limb(P(-half - .05f, c.Y, c.Z), P(half + .05f, c.Y, c.Z), r * .7f, r * .7f, Wood, 9); Coil(b, P(-half * .45f, c.Y, c.Z), P(half * .45f, c.Y, c.Z), r, 9); foreach (int s in new[] { -1, 1 }) { b.At(s * half * .55f, c.Y, c.Z, 0, 0).Blob(.012f, r * 1.7f, r * 1.7f, Iron * .7f, 0, 0, 10); for (int i = 0; i < 4; i++) { float a = i * 1.571f; b.At(0, 0, 0).Limb(P(s * (half + .04f), c.Y, c.Z), P(s * (half + .04f), c.Y + MathF.Cos(a) * grip, c.Z + MathF.Sin(a) * grip), .013f, .011f, Wood * 1.1f, 6); b.At(s * (half + .04f), c.Y + MathF.Cos(a) * grip, c.Z + MathF.Sin(a) * grip).Blob(.016f, .016f, .016f, Leather, 0, 0, 6); } }
            b.At(0, 0, 0);
        }
        static void Bolts(MeshData b, float x, float y, float z, float w, float d, int nx, int nz) { for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) b.At(x + (nx > 1 ? (i / (nx - 1f) - .5f) * w : 0), y, z + (nz > 1 ? (j / (nz - 1f) - .5f) * d : 0)).Blob(.011f, .011f, .011f, Iron, 0, 0, 5); b.At(0, 0, 0); }

        static void Catapult(Model m, MeshData b, Rgb team, int v)
        {
            Engine(m, .21f, P(0, .4f, .1f), P(0, .42f, -.64f), P(0, .21f, .42f), P(0, .21f, -.42f), P(0, .82f, -.83f)); const int F = Gears.Frame; b.Bone = F;
            foreach (int s in new[] { -1, 1 })
            {
                b.At(0, 0, 0).Beam(P(s * .27f, .3f, -.76f), P(s * .27f, .3f, .64f), .1f, .12f, Wood); b.Beam(P(s * .27f, .32f, .1f), P(s * .27f, .88f, .1f), .09f, .12f, Wood * .92f); b.Beam(P(s * .27f, .34f, .52f), P(s * .27f, .82f, .14f), .07f, .07f, DarkWood * 1.15f); b.Beam(P(s * .27f, .34f, -.35f), P(s * .27f, .76f, .06f), .07f, .07f, DarkWood * 1.15f);
                foreach (float y in new[] { .4f, .62f, .8f }) b.At(s * .27f, y, .1f).Box(.105f, .025f, .135f, Iron * .6f); foreach (float z in new[] { -.7f, -.2f, .3f, .58f }) b.At(s * .27f, .235f, z).Box(.112f, .134f, .035f, Iron * .6f); foreach (float z in new[] { -.7f, -.2f, .3f, .58f }) Bolts(b, s * .327f, .3f, z, 0, 0, 1, 1); b.At(s * .27f, .36f, -.64f).Box(.08f, .13f, .08f, DarkWood * 1.2f, .8f);
                b.At(0, 0, 0).Limb(P(s * .33f, .4f, .1f), P(s * .37f, .4f, .1f), .09f, .09f, Iron * .7f, 10); for (int i = 0; i < 8; i++) { float a = i * .785f; b.At(s * .378f, .4f + MathF.Cos(a) * .07f, .1f + MathF.Sin(a) * .07f).Blob(.01f, .012f, .012f, Iron * 1.1f, 0, 0, 5); }
            }
            foreach (float z in new[] { -.58f, -.2f, .55f }) b.At(0, 0, 0).Beam(P(-.3f, .32f, z), P(.3f, .32f, z), .09f, .1f, DarkWood); b.Beam(P(-.36f, .9f, .1f), P(.36f, .9f, .1f), .13f, .1f, Wood); Coil(b, P(-.17f, .9f, .1f), P(.17f, .9f, .1f), .088f, 7); Coil(b, P(-.31f, .4f, .1f), P(.31f, .4f, .1f), .07f, 13);
            b.FlagCloth(P(0, .56f, .59f), .26f, .42f, team, Linen, true); b.Beam(P(-.27f, .57f, .58f), P(.27f, .57f, .58f), .035f, .035f, DarkWood); foreach (int s in new[] { -1, 1 }) b.Beam(P(s * .22f, .32f, .56f), P(s * .22f, .58f, .58f), .04f, .04f, DarkWood);
            // Steine in einem Kasten vorn, Eimer, Seilrolle
            b.At(0, .37f, .38f).Box(.4f, .02f, .24f, DarkWood * 1.2f); foreach (float z in new[] { .27f, .49f }) b.At(0, .37f, z).Box(.4f, .09f, .02f, Wood); for (int i = 0; i < 6; i++) b.At(-.13f + .13f * (i % 3), .44f + .02f * (i % 2), .33f + .1f * (i / 3)).Blob(.062f, .058f, .06f, Rock, i, .15f, 7, true); Coil(b, P(-.33f, .44f, -.12f), P(-.33f, .4f, -.1f), .06f, 3); b.At(.34f, .33f, .32f).Lathe(9, Wood * .9f, 1, 1, (0, -.09f), (.045f, -.09f), (.055f, .02f), (.047f, .02f), (.042f, -.05f), (0, -.05f)); b.At(0, 0, 0);
            Pair(b, Gears.AxleA, .4f, .21f, .42f, .21f, .07f); Pair(b, Gears.AxleB, .4f, .21f, -.42f, .21f, .07f); b.Bone = Gears.Winch; Drum(b, P(0, .42f, -.64f), .33f, .04f, .12f);
            // Zugseil von der Winde zum Arm
            b.Weigh = p => (Gears.Winch, Gears.Mover, p.Y > .5f ? 1 : 0); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Limb(P(s * .05f, .455f, -.63f), P(s * .03f, .625f, -.6f), .009f, .009f, Rope, 5); b.Weigh = null; b.Bone = Gears.Mover;
            b.At(0, 0, 0).Beam(P(0, .4f, .1f), P(0, .72f, -.76f), .075f, .085f, Wood); b.Beam(P(0, .4f, .1f), P(0, .37f, .19f), .09f, .1f, Wood * .9f); foreach (float t in new[] { .2f, .35f, .5f, .65f, .8f }) b.Limb(P(0, .4f + .32f * t, .1f - .86f * t), P(0, .4f + .32f * t + .012f, .1f - .86f * t - .035f), .062f, .062f, Rope, 8); b.At(0, .64f, -.6f).Blob(.03f, .03f, .03f, Iron, 0, 0, 7);
            b.At(0, .73f, -.83f).Lathe(13, Leather, 1, 1, (0, -.03f), (.09f, 0), (.14f, .07f), (.125f, .075f), (.08f, .02f), (0, 0)); for (int i = 0; i < 8; i++) { float a = i * .785f; b.At(MathF.Cos(a) * .135f, .797f, -.83f + MathF.Sin(a) * .135f).Blob(.009f, .009f, .009f, Brass, 0, 0, 5); } b.Bone = Gears.Shot; b.At(0, .82f, -.83f).Blob(.09f, .085f, .09f, Rock, 5, .12f, 9, true); b.At(0, 0, 0); Crew(m, team, v); m.Height = 1.15f;
        }

        static void BoltThrower(Model m, MeshData b, Rgb team, int v)
        {
            Engine(m, .27f, P(0, .6f, .1f), P(0, .58f, -.45f), P(0, .27f, -.05f), P(0, .27f, -.05f), P(0, .68f, -.18f), P(.18f, .63f, .3f)); b.Bone = Gears.Frame; Pair(b, Gears.AxleA, .36f, .27f, -.05f, .27f, .07f); b.Bone = Gears.Frame;
            foreach (int s in new[] { -1, 1 })
            {
                b.At(0, 0, 0).Beam(P(s * .2f, .3f, -.55f), P(s * .2f, .34f, .5f), .08f, .1f, Wood); b.Beam(P(s * .2f, .34f, .3f), P(s * .2f, .8f, .3f), .08f, .1f, Wood * .92f); b.Beam(P(s * .2f, .32f, -.2f), P(s * .2f, .7f, .24f), .05f, .06f, DarkWood * 1.2f); foreach (float y in new[] { .42f, .74f }) b.At(s * .2f, y, .3f).Box(.095f, .025f, .115f, Iron * .6f); Coil(b, P(s * .2f, .38f, .3f), P(s * .2f, .78f, .3f), .056f, 11); foreach (float z in new[] { -.45f, -.1f, .15f, .45f }) Bolts(b, s * .245f, .33f, z, 0, 0, 1, 1);
                b.At(s * .2f, .84f, .3f).Lathe(9, Iron * .75f, 1, 1, (0, 0), (.06f, 0), (.055f, .025f), (0, .03f));
            }
            b.At(0, 0, 0).Beam(P(-.27f, .82f, .3f), P(.27f, .82f, .3f), .11f, .06f, Wood); b.Beam(P(-.27f, .36f, .3f), P(.27f, .36f, .3f), .11f, .06f, Wood); b.Beam(P(0, .3f, -.5f), P(0, .06f, -.92f), .08f, .08f, Wood); b.At(0, .0f, -.93f).Block(.16f, .07f, .12f, Iron * .6f, 2, .05f); b.At(0, 0, 0).Limb(P(-.17f, .16f, -.77f), P(.17f, .16f, -.77f), .018f, .018f, Wood, 7);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { b.At(s * (.13f + .1f * i), .3f, .42f - .02f * i, s * 8).Box(.095f, .34f - .05f * i, .03f, i % 2 == 0 ? team.As(Mat.Planks) : Linen.As(Mat.Planks)); } foreach (float y in new[] { .36f, .54f }) foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(s * .08f, y, .445f), P(s * .37f, y, .405f), .03f, .02f, Iron * .7f); for (int i = 0; i < 3; i++) b.At(s * (.13f + .1f * i), y, .455f - .014f * i).Blob(.01f, .01f, .01f, Iron, 0, 0, 5); }
            for (int i = 0; i < 5; i++) { b.At(0, 0, 0).Limb(P(-.13f + .065f * i, .41f, -.5f), P(-.13f + .065f * i, .43f, -.02f), .014f, .014f, Wood * 1.2f, 6); b.Limb(P(-.13f + .065f * i, .43f, -.02f), P(-.13f + .065f * i, .435f, .07f), .026f, .002f, Iron, 5); } foreach (float z in new[] { -.42f, -.1f }) b.At(0, .37f, z).Box(.36f, .045f, .04f, DarkWood * 1.2f);
            // Lade mit Schieber und Spannwinde
            b.Bone = Gears.Mover; b.At(0, 0, 0).Beam(P(0, .58f, -.52f), P(0, .62f, .6f), .1f, .08f, Wood * 1.05f); foreach (int s in new[] { -1, 1 }) b.Beam(P(s * .04f, .62f, -.46f), P(s * .04f, .666f, .6f), .02f, .03f, Iron * .75f); b.At(0, .66f, -.28f).Box(.05f, .05f, .05f, Iron * .8f, .7f); b.At(0, .5f, .1f).Lathe(10, Iron * .7f, 1, 1, (0, 0), (.06f, 0), (.05f, .08f), (0, .08f)); foreach (float z in new[] { -.4f, 0, .5f }) b.At(0, .555f + .035f * (z + .5f), z).Box(.112f, .095f, .03f, Iron * .6f); b.At(0, 0, 0); b.Bone = Gears.Winch; Drum(b, P(0, .58f, -.45f), .13f, .033f, .115f);
            foreach (int s in new[] { -1, 1 })
            {
                int arm = s < 0 ? Gears.BowL : Gears.BowR; b.Weigh = null; b.Bone = arm; b.At(0, 0, 0).Limb(P(s * .14f, .63f, .31f), P(s * .42f, .64f, .25f), .034f, .027f, DarkWood * 1.1f, 9); b.Limb(P(s * .42f, .64f, .25f), P(s * .62f, .65f, .12f), .027f, .014f, DarkWood * 1.1f, 8); for (int i = 0; i < 3; i++) b.Limb(P(s * (.28f + .06f * i), .635f, .28f - .013f * i), P(s * (.305f + .06f * i), .636f, .275f - .013f * i), .036f - .002f * i, .035f - .002f * i, i == 1 ? team.As(Mat.Cloth) : Iron * .7f, 9);
                b.Weigh = p => (arm, Gears.Shot, MathF.Abs(p.X) < .05f ? 1 : 0); b.At(0, 0, 0).Beam(P(s * .615f, .652f, .115f), P(s * .004f, .68f, -.18f), .012f, .012f, new Rgb(0xEFE8D4));
            }
            b.Weigh = null; b.Bone = Gears.Shot; b.At(0, 0, 0).Limb(P(0, .685f, -.18f), P(0, .69f, .52f), .018f, .018f, Wood * 1.2f, 8); b.Limb(P(0, .69f, .52f), P(0, .69f, .7f), .042f, .002f, Iron, 6); foreach (float x in new[] { -1f, 0, 1f }) b.Beam(P(x * .03f, .687f + (x == 0 ? .03f : 0), -.17f), P(x * .02f, .69f + (x == 0 ? .02f : 0), .0f), .02f, .02f, team);
            Crew(m, team, v); m.Height = 1.1f;
        }

        static void Cannon(Model m, MeshData b, Rgb team, int v)
        {
            var bronze = new Rgb(0xB98544, Mat.Metal); Engine(m, .3f, P(0, .47f, .08f), P(-.62f, .24f, -.3f), P(0, .3f, .06f), P(0, .3f, .06f), P(0, 0, 0)); b.Bone = Gears.Frame; Pair(b, Gears.AxleA, .33f, .3f, .06f, .3f, .08f); b.Bone = Gears.Frame;
            foreach (int s in new[] { -1, 1 })
            {
                b.At(0, 0, 0).Slab(P(s * .15f, .22f, .34f), P(s * .15f, .46f, .3f), P(s * .15f, .46f, -.16f), P(s * .15f, .04f, -.95f), .07f, P(0, .3f, 0), Wood, Wood * .85f); b.Beam(P(s * .19f, .47f, .32f), P(s * .19f, .47f, -.18f), .08f, .025f, Iron * .65f); b.Beam(P(s * .19f, .46f, -.18f), P(s * .19f, .07f, -.95f), .08f, .025f, Iron * .65f);
                b.At(s * .225f, .4f, .08f, 90).Blob(.05f, .05f, .02f, Iron * .7f, 0, 0, 9); foreach (float z in new[] { .24f, -.08f, -.34f, -.55f }) b.At(s * .222f, .36f - (z < -.5f ? .19f : z < -.2f ? .1f : 0), z).Blob(.014f, .014f, .014f, Iron, 0, 0, 5); b.At(s * .23f, .36f, -.02f, 90).Box(.16f, .1f, .012f, team.As(Mat.Planks)); b.At(s * .15f, .44f, .04f).Box(.075f, .05f, .12f, Iron * .55f, .8f);
            }
            foreach (float z in new[] { .26f, -.3f, -.6f }) b.At(0, 0, 0).Beam(P(-.17f, .26f + z * .2f, z), P(.17f, .26f + z * .2f, z), .08f, .09f, DarkWood * 1.2f); b.Beam(P(-.19f, .06f, -.95f), P(.19f, .06f, -.95f), .09f, .09f, Iron * .6f); foreach (int s in new[] { -1, 1 }) { b.Limb(P(s * .12f, .08f, -.99f), P(s * .12f, .14f, -1.08f), .012f, .012f, Iron * .7f, 6); b.Limb(P(s * .12f, .14f, -1.08f), P(s * .04f, .14f, -1.08f), .012f, .012f, Iron * .7f, 6); }
            // Richtkeil, Kugelkasten zwischen den Holmen, Fähnchen
            b.At(0, .34f, -.2f, 0, -8).Box(.16f, .06f, .16f, Wood * 1.1f, .9f); b.At(0, .2f, -.6f, 0, -14).Box(.2f, .07f, .2f, Wood); for (int i = 0; i < 4; i++) b.At(-.045f + .09f * (i % 2), .3f, -.645f + .09f * (i / 2)).Blob(.045f, .045f, .045f, Iron * .42f, 0, 0, 9); Banner(b, .3f, .12f, -.62f, team, .9f);
            // Pulverfass und Ladeschaufel stehen neben dem Geschütz (Winch: werden beim Fahren versteckt)
            b.Bone = Gears.Winch; Barrel(b, -.62f, 0, -.3f, .1f, .24f); b.At(-.62f, .242f, -.3f).Cone(.02f, .02f, .02f, 6, Dark); for (int i = 0; i < 5; i++) b.At(-.64f + .1f * (i < 4 ? i % 2 : .5f), i < 4 ? .05f : .125f, -.62f + .1f * (i < 4 ? i / 2 : .5f)).Blob(.05f, .05f, .05f, Iron * .42f, 0, 0, 9); b.At(-.45f, 0, -.42f).Lathe(9, Wood * .85f, 1, 1, (0, .01f), (.05f, 0), (.062f, .11f), (.054f, .11f), (.05f, .08f), (0, .08f));
            b.Bone = Gears.Mover; b.At(0, .47f, -.28f, 0, 82).Lathe(18, bronze, 1, 1, (0, -.1f), (.022f, -.095f), (.032f, -.07f), (.02f, -.045f), (.07f, -.03f), (.122f, 0), (.125f, .05f), (.112f, .06f), (.11f, .32f), (.122f, .33f), (.122f, .37f), (.098f, .385f), (.088f, .7f), (.1f, .71f), (.1f, .74f), (.083f, .75f), (.078f, .9f), (.095f, .94f), (.105f, .98f), (.1f, 1.0f), (.058f, 1.0f), (.056f, .8f), (0, .8f)); b.At(0, .47f, -.28f, 0, 82).Lathe(18, team.As(Mat.Metal), 1, 1, (.1f, .43f), (.107f, .435f), (.103f, .49f), (.09f, .495f));
            b.At(0, 0, 0).Limb(P(-.17f, .5f, .06f), P(.17f, .5f, .06f), .035f, .035f, bronze, 9); foreach (int s in new[] { -1, 1 }) { b.Limb(P(s * .035f, .6f, 0), P(s * .035f, .635f, .05f), .012f, .012f, bronze, 6); b.Limb(P(s * .035f, .635f, .05f), P(s * .035f, .61f, .11f), .012f, .012f, bronze, 6); } b.At(0, .565f, -.21f).Cone(.012f, .012f, .035f, 6, Dark); b.At(0, .61f, .3f).Blob(.03f, .012f, .035f, Brass, 0, 0, 8);
            Crew(m, team, v); int a = m.Rig.Man, c = m.Rig.Mate;
            InHand(b, a, true, d => { Haft(d, -.3f, .72f, .0135f, Wood * 1.1f); d.At(0, 0, 0).Limb(P(0, 0, .64f), P(0, 0, .76f), .04f, .038f, Cloth * .85f, 9); d.Limb(P(0, 0, .6f), P(0, 0, .64f), .02f, .03f, Leather, 7); d.Limb(P(0, 0, -.32f), P(0, 0, -.27f), .035f, .035f, Wood, 8); });
            InHand(b, c, true, d => { Haft(d, -.2f, .42f, .012f, Wood * 1.1f); foreach (int s in new[] { -1, 1 }) d.At(0, 0, 0).Limb(P(0, 0, .41f), P(s * .04f, 0, .5f), .009f, .004f, Iron * .8f, 5); for (int i = 0; i < 5; i++) { float q = i * 1.3f; d.Limb(P(MathF.Cos(q) * .016f, MathF.Sin(q) * .016f, .18f + .05f * i), P(MathF.Cos(q + 1.3f) * .016f, MathF.Sin(q + 1.3f) * .016f, .23f + .05f * i), .007f, .007f, Rope, 4); } d.At(0, 0, .47f).Blob(.015f, .015f, .02f, Glow, 0, 0, 6); d.At(0, 0, 0); }); m.Height = 1.05f;
        }

        static void Ram(Model m, MeshData b, Rgb team, int v)
        {
            Engine(m, .19f, P(0, .82f, 0), P(0, 0, 0), P(0, .19f, .46f), P(0, .19f, -.46f), P(0, 0, 0)); b.Bone = Gears.Frame; Pair(b, Gears.AxleA, .43f, .19f, .46f, .19f, .07f); Pair(b, Gears.AxleB, .43f, .19f, -.46f, .19f, .07f); b.Bone = Gears.Frame;
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float z in new[] { -.46f, .46f }) { b.At(0, 0, 0).Beam(P(s * .35f, .2f, z), P(s * .35f, .98f, z), .07f, .07f, Wood); b.At(s * .35f, .3f, z).Box(.082f, .03f, .082f, Iron * .6f); b.At(s * .35f, .86f, z).Box(.082f, .03f, .082f, Iron * .6f); } b.At(0, 0, 0).Beam(P(s * .35f, .24f, -.66f), P(s * .35f, .24f, .66f), .08f, .1f, Wood); b.Beam(P(s * .35f, .3f, -.42f), P(s * .35f, .9f, .4f), .05f, .05f, DarkWood * 1.2f); b.Beam(P(s * .37f, .96f, -.68f), P(s * .37f, .96f, .68f), .08f, .08f, DarkWood);
                // Seitenbohlen mit Häuten, unten offen
                for (int i = 0; i < 6; i++) b.At(s * .395f, .66f + .012f * (i % 2), -.52f + .208f * i, 90).Box(.2f, .27f, .025f, i % 3 == 1 ? Leather * 1.15f : Wood * (.88f + .06f * (i % 2))); for (int i = 0; i < 4; i++) Bolts(b, s * .412f, .88f, -.45f + .3f * i, 0, 0, 1, 1);
            }
            foreach (float z in new[] { -.46f, .46f }) b.At(0, 0, 0).Beam(P(-.38f, 1.0f, z), P(.38f, 1.0f, z), .06f, .07f, DarkWood); b.Beam(P(-.35f, .3f, -.64f), P(.35f, .3f, -.64f), .06f, .06f, DarkWood);
            var st = new Style { Roof = Leather * 1.25f, Timber = DarkWood, Thick = .05f, Courses = 3 }; Roof(b, st, .84f, 1.32f, 1.0f, .32f, .1f);
            foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Triangle(P(-.41f, 1.0f, s * .66f), P(.41f, 1.0f, s * .66f), P(0, 1.31f, s * .66f), P(0, 1.0f, 0), team); for (int i = 0; i < 5; i++) for (int j = 0; j < 2; j++) b.At(s * (.14f + .2f * j), 1.28f - .155f * j, -.52f + i * .26f).Blob(.018f, .018f, .018f, Iron, 1, 0, 6); } b.At(.1f, 1.23f, -.2f, 30, 8).Block(.22f, .03f, .3f, new Rgb(0x8A6A4C, Mat.Fur), 3, .2f); b.At(-.2f, 1.17f, .22f, -20, 0).Block(.2f, .03f, .26f, new Rgb(0x6E5038, Mat.Fur), 6, .2f); b.At(0, 0, 0);
            // Stamm in Seilen: oben am Rahmen, unten am Stamm
            b.Bone = Gears.Mover; b.At(0, 0, 0).Limb(P(0, .46f, -.72f), P(0, .46f, .74f), .095f, .1f, new Rgb(0x7A5638, Mat.Bark), 12); b.Limb(P(0, .46f, .68f), P(0, .46f, .88f), .118f, .108f, Iron * .8f, 12); b.Limb(P(0, .46f, .86f), P(0, .455f, 1.0f), .1f, .055f, Iron, 12); foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Limb(P(s * .05f, .54f, .82f), P(s * .13f, .6f, .84f), .024f, .02f, Iron * .9f, 7); b.Limb(P(s * .13f, .6f, .84f), P(s * .15f, .56f, .94f), .02f, .006f, Iron * .9f, 7); b.At(s * .06f, .49f, .93f).Blob(.015f, .015f, .02f, Dark, 0, 0, 6); }
            foreach (float z in new[] { -.46f, -.1f, .3f, .46f }) b.At(0, 0, 0).Limb(P(0, .46f, z - .03f), P(0, .46f, z + .03f), .108f, .108f, Iron * .55f, 12); foreach (float z in new[] { -.28f, .16f }) b.Limb(P(-.19f, .47f, z), P(.19f, .47f, z), .014f, .014f, Wood * 1.1f, 6); b.Weigh = p => (Gears.Frame, Gears.Mover, p.Y < .8f ? 1 : 0); foreach (float z in new[] { -.46f, .46f }) foreach (int s in new[] { -1, 1 }) b.Limb(P(s * .09f, .5f, z), P(s * .16f, .98f, z), .013f, .013f, Rope, 5); b.Weigh = null; Crew(m, team, v); m.Height = 1.3f;
        }
    }
}
