using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Drachenschiff der Wikinger: länger und breiter als das Langschiff, vergoldeter Drache, geschnitztes Schanzkleid, Segel mit Rautennetz.</summary>
    public static partial class Models
    {
        /// <summary>Stehplätze der zehn Krieger an Deck.</summary>
        public static readonly V3[] DrekkarRoom = { P(0, .12f, .52f), P(0, .12f, .3f), P(0, .12f, -.2f), P(0, .12f, -.42f), P(0, .12f, .74f), P(0, .12f, -.64f), P(.07f, .12f, .14f), P(0, .12f, -.84f), P(-.12f, .21f, 1.0f), P(.05f, .12f, -.02f) };

        /// <summary>Bemalter Rundschild, Vorderseite nach +Z. pattern: 0 geviertelt, 1 Wirbel, 2 Ring mit Punkten, 3 Kreuz.</summary>
        static void Targe(MeshData b, float r, Rgb ground, Rgb mark, int pattern, bool rich = true)
        {
            if (MeshData.Coarse) { b.At(0, 0, 0, 0, 90).Cone(r, r * .62f, r * .3f, 7, ground); b.At(0, 0, 0); return; }
            float Z(float q) => .006f + r * (.2f - .17f * q * q); V3 Q(float a, float q) => P(MathF.Sin(a) * r * q, MathF.Cos(a) * r * q, Z(q)); b.At(0, 0, 0, 0, 90).Lathe(16, ground, 1, 1, (0, -r * .05f), (r, -r * .05f), (r, r * .03f + .006f), (r * .7f, r * .117f + .006f), (r * .35f, r * .179f + .006f), (0, r * .2f + .006f)); b.At(0, 0, 0);
            var lift = P(0, 0, .0022f + r * .012f); void Patch(float a0, float a1, float q0, float q1, float twist = 0) { int n = Math.Max(1, (int)((a1 - a0) * 2.4f)), k = twist == 0 ? 2 : 4; b.Shell(n, k, (u, t) => Q(a0 + (a1 - a0) * u + twist * t, q0 + (q1 - q0) * t) + lift, (u, t) => mark); }
            switch (pattern)
            {
                case 0: Patch(0, 1.571f, .3f, .95f); Patch(3.142f, 4.712f, .3f, .95f); break;
                case 1: for (int i = 0; i < 6; i++) Patch(i * 1.047f, i * 1.047f + .52f, .3f, .95f, .95f); break;
                case 2: Patch(0, 6.283f, .66f, .8f); if (rich) for (int i = 0; i < 8; i++) { var p = Q(i * .785f, .5f); b.At(p.X, p.Y, p.Z + r * .02f).Blob(r * .06f, r * .06f, r * .03f, mark, 0, 0, 6); } b.At(0, 0, 0); break;
                default: for (int i = 0; i < 4; i++) Patch(i * 1.571f - .2f, i * 1.571f + .2f, .28f, .95f); break;
            }
            // Randbeschlag aus Leder, Eisenbuckel, Nägel
            b.At(0, 0, 0, 0, 90).Lathe(16, Leather * .8f, 1, 1, (r * .94f, -r * .07f), (r * 1.045f, -r * .06f), (r * 1.045f, r * .07f), (r * .94f, r * .1f)); b.At(0, 0, r * .19f, 0, 90).Lathe(9, Iron, 1, 1, (0, 0), (r * .32f, 0), (r * .32f, r * .03f), (r * .22f, r * .05f), (r * .19f, r * .14f), (r * .1f, r * .21f), (0, r * .23f)); if (rich) for (int i = 0; i < 6; i++) { float a = i * 1.047f; var p = Q(a, .27f); b.At(p.X, p.Y, p.Z + r * .045f).Blob(r * .035f, r * .035f, r * .02f, Iron * .7f, 0, 0, 5); } b.At(0, 0, 0);
        }
        /// <summary>Aufgenähter Riemen auf beiden Seiten des Segels, von (u0, v0) nach (u1, v1).</summary>
        static void Webbing(MeshData b, Func<float, float, V3> at, Func<V3, (int, int, float)> weigh, float u0, float v0, float u1, float v1, float half, Rgb c, float off = .0085f)
        {
            float du = u1 - u0, dv = v1 - v0, len = MathF.Sqrt(du * du + dv * dv), nu = -dv / len * half, nv = du / len * half; int n = Math.Max(2, (int)(len * (MeshData.Coarse ? 5 : 13))); b.Weigh = weigh; foreach (bool front in new[] { true, false }) b.At(0, 0, 0).Shell(n, 1, (t, w) => at(Math.Clamp(u0 + du * t + nu * (2 * w - 1), 0, 1), Math.Clamp(v0 + dv * t + nv * (2 * w - 1), 0, 1)) + P(0, 0, front ? off : -off), (t, w) => c, front); b.Weigh = null;
        }
        /// <summary>Vergoldetes Flechtband entlang der Bordwand zwischen den Höhen t0 und t1.</summary>
        static void Interlace(MeshData b, Lines l, float t0, float t1, float u0, float u1, int loops, float r, Rgb c)
        {
            if (MeshData.Coarse) return; b.At(0, 0, 0); foreach (int s in Sides) foreach (int k in Sides) { V3 A(float q) => l.At(u0 + (u1 - u0) * q, (t0 + t1) / 2 + k * (t1 - t0) / 2 * MathF.Sin(q * loops * MathF.PI), s) + P(s * (.012f + .003f * k * MathF.Cos(q * loops * MathF.PI)), 0, 0); int n = loops * 3; for (int i = 0; i < n; i++) b.Limb(A(i / (float)n), A((i + 1f) / n), r, r, c * (k > 0 ? 1 : .86f), 4); }
        }
        /// <summary>Haupt des großen Drachen: geschuppter Hals, tiefe Augen unter wulstigen Brauen, eingerollte Lefzen, Zähne, gespaltene Zunge, Hörner und eine Mähne aus Flammen.</summary>
        static void GreatHead(MeshData b, V3 at, float k, Rgb wood, Rgb gold, Rgb red)
        {
            bool fine = !MeshData.Coarse; b.At(0, 0, 0); V3 Q(float y, float z, float x = 0) => at + P(x * k, y * k, z * k); (V3, float, float) R(float y, float z, float rx, float ry, float x = 0) => (Q(y, z, x), rx * k, ry * k); int n = fine ? 12 : 7; var garnet = new Rgb(0xC2281E, Mat.Metal); var dark = gold * .72f;
            b.Tube(gold, n, R(-.36f, -.105f, .042f, .072f), R(-.24f, -.082f, .04f, .066f), R(-.11f, -.078f, .037f, .06f), R(.0f, -.066f, .036f, .056f), R(.09f, -.036f, .037f, .054f), R(.16f, .008f, .041f, .054f), R(.212f, .062f, .047f, .053f), R(.232f, .125f, .046f, .046f), R(.23f, .18f, .038f, .036f));
            // Ober- und Unterkiefer mit eingerollten Lefzen
            b.Tube(gold * 1.06f, n, R(.243f, .13f, .039f, .034f), R(.238f, .2f, .03f, .026f), R(.236f, .262f, .027f, .024f), R(.243f, .305f, .029f, .027f), R(.262f, .337f, .021f, .021f), R(.29f, .344f, .013f, .014f), R(.306f, .322f, .008f, .01f), R(.294f, .303f, .003f, .005f));
            b.Tube(gold * .95f, n, R(.176f, .1f, .036f, .024f), R(.15f, .175f, .026f, .017f), R(.138f, .245f, .02f, .013f), R(.14f, .29f, .016f, .012f), R(.126f, .322f, .011f, .01f), R(.1f, .325f, .006f, .007f), R(.092f, .306f, .002f, .004f));
            b.Tube(red, 7, R(.182f, .12f, .02f, .008f), R(.176f, .21f, .015f, .007f), R(.186f, .285f, .011f, .006f), R(.199f, .33f, .008f, .005f)); foreach (int s in Sides) b.Limb(Q(.199f, .33f), Q(.192f + .012f * s, .385f, s * .018f), .006f * k, .001f, red, 5);
            if (!fine) { for (int i = 0; i < 4; i++) b.Limb(Q(.2f - .14f * i, -.02f - .03f * i), Q(.27f - .14f * i, -.15f - .02f * i), .022f * k, .004f, gold * .9f, 4); return; }
            foreach (int s in Sides)
            {
                // Augen, Brauen, die als Spirale hinter dem Kopf auslaufen, Nüstern
                b.At(at.X + s * .0405f * k, at.Y + .242f * k, at.Z + .128f * k, s * 12).Blob(.0085f * k, .0135f * k, .019f * k, garnet, 0, 0, 10); b.At(at.X + s * .0475f * k, at.Y + .242f * k, at.Z + .134f * k).Blob(.0025f * k, .0095f * k, .0045f * k, Dark, 0, 0, 6); b.At(at.X + s * .021f * k, at.Y + .262f * k, at.Z + .308f * k).Blob(.009f * k, .008f * k, .011f * k, Dark, 0, 0, 6); b.At(0, 0, 0);
                b.Tube(gold * 1.12f, 7, R(.253f, .19f, .008f, .007f, s * .03f), R(.268f, .155f, .013f, .01f, s * .038f), R(.276f, .115f, .014f, .012f, s * .042f), R(.27f, .07f, .013f, .012f, s * .046f), R(.247f, .035f, .012f, .011f, s * .05f), R(.216f, .03f, .01f, .01f, s * .052f), R(.2f, .055f, .008f, .008f, s * .053f), R(.216f, .072f, .003f, .004f, s * .053f));
                // Hörner
                b.Tube(wood, 8, R(.262f, .05f, .015f, .015f, s * .026f), R(.312f, .008f, .0135f, .0135f, s * .046f), R(.35f, -.055f, .011f, .011f, s * .058f), R(.368f, -.125f, .0075f, .0075f, s * .056f), R(.392f, -.18f, .001f, .001f, s * .046f)); foreach (float q in new[] { .2f, .5f }) { var a = V3.Mix(Q(.262f, .05f, s * .026f), Q(.35f, -.055f, s * .058f), q); b.Limb(a, a + P(0, .006f * k, -.007f * k), .0175f * k, .0165f * k, gold, 8); }
                // Zähne oben und unten, vorn die Fänge
                for (int i = 0; i < 6; i++) { float z = .172f + .024f * i, r = i == 5 ? .0068f : .0048f, len = i == 5 ? .034f : .018f + .004f * (i % 2); b.Limb(Q(.222f, z, s * (.0255f - .0008f * i)), Q(.222f - len, z + .003f, s * (.025f - .0008f * i)), r * k, .0008f, Bone, 5); if (i > 0 && i < 5) b.Limb(Q(.15f - .002f * i, z, s * (.021f - .0012f * i)), Q(.17f + .003f * (i % 2), z + .002f, s * (.021f - .0012f * i)), .0045f * k, .0008f, Bone, 5); }
                // Kinnbart und Backenflossen
                for (int i = 0; i < 3; i++) b.Limb(Q(.142f - .008f * i, .2f - .045f * i, s * .012f), Q(.09f - .012f * i, .185f - .055f * i, s * .02f), .0085f * k, .0012f, dark, 5); for (int i = 0; i < 4; i++) b.Limb(Q(.195f - .02f * i, .075f - .012f * i, s * .043f), Q(.2f - .035f * i, .005f - .02f * i, s * (.078f - .004f * i)), .012f * k, .0015f, i % 2 == 0 ? gold : red.As(Mat.Planks), 5);
            }
            // Kamm auf dem Kopf, Mähne aus Flammen am Nacken
            for (int i = 0; i < 4; i++) b.Limb(Q(.266f + .006f * i, .165f - .036f * i), Q(.3f + .012f * i, .135f - .042f * i), .0095f * k, .0012f, gold * (i % 2 == 0 ? .85f : 1.1f), 5);
            for (int i = 0; i < 9; i++) { float t = i / 8f, y = .19f - .5f * t, z = t < .3f ? -.02f - .28f * t : -.104f - .05f * (t - .3f), len = .115f - .03f * t; var c = i % 2 == 0 ? gold * 1.04f : red.As(Mat.Planks); b.Tube(c, 7, (Q(y, z + .012f), .017f * k, .03f * k), (Q(y + .008f, z - len * .45f), .0145f * k, .025f * k), (Q(y + .034f, z - len * .85f), .0095f * k, .016f * k), (Q(y + .078f, z - len * .92f), .002f * k, .003f * k)); }
            // Schuppen in versetzten Reihen, Reifen mit Steinen
            for (int j = 0; j < 8; j++) for (int i = 0; i < 3; i++) foreach (int s in Sides) { float y = -.275f + .045f * j, w = -.078f + (i - 1 + .5f * (j % 2)) * .038f + (j > 6 ? .012f : 0), e = 1 - MathF.Pow((w + .078f) / .075f, 2); if (e < .1f) continue; b.At(at.X + s * .0395f * k * MathF.Sqrt(e), at.Y + y * k, at.Z + w * k, s * (90 - 40 * (w + .078f) / .06f), -20).Blob(.0165f * k, .02f * k, .005f * k, (i + j) % 3 == 0 ? dark : gold * (1.02f + .1f * (i % 2)), 0, 0, 7); } b.At(0, 0, 0);
            foreach (var (y, z) in new[] { (-.335f, -.1f), (.075f, -.046f) }) { b.Tube(gold * 1.12f, 12, R(y - .014f, z - .003f, .0445f, .068f + (y < 0 ? .008f : 0)), R(y + .014f, z + .003f, .0445f, .068f + (y < 0 ? .008f : 0))); foreach (int s in Sides) foreach (float o in new[] { -.03f, 0, .03f }) b.At(at.X + s * .044f * k, at.Y + y * k, at.Z + (z + o) * k).Blob(.006f * k, .0095f * k, .0095f * k, garnet, 0, 0, 7); b.At(0, 0, 0); }
        }
        /// <summary>Vergoldete Wetterfahne in Gestalt eines Viertelkreises mit Tier und Troddeln, dreht sich mit dem Wimpel.</summary>
        static void GiltVane(MeshData b, V3 at, float r, Rgb gold, Rgb team)
        {
            b.Weigh = null; b.Bone = Spars.Flag; b.At(0, 0, 0); int n = MeshData.Coarse ? 3 : 7; V3 E(float t) => at + P(0, -r * .82f * MathF.Cos(t * 1.571f), -r * MathF.Sin(t * 1.571f)); foreach (int s in Sides) for (int i = 0; i < n; i++) b.Triangle(at + P(s * .004f, 0, 0), E(i / (float)n) + P(s * .004f, 0, 0), E((i + 1f) / n) + P(s * .004f, 0, 0), at - P(s, 0, 0), gold); if (!MeshData.Coarse)
            {
                for (int i = 0; i < n; i++) { b.Limb(E(i / (float)n), E((i + 1f) / n), .007f, .007f, gold * .8f, 5); if (i > 0) { var p = E((i + .5f) / n); b.Limb(p, p + P(0, -.045f, -.012f), .006f, .0025f, team, 4); } } b.Limb(at, E(1), .008f, .006f, gold * .8f, 5); b.Limb(at + P(0, .01f, 0), E(0) - P(0, .03f, 0), .009f, .009f, gold * .75f, 6);
                foreach (int s in Sides) for (int q = 0; q < 2; q++) { V3 C(float t) => at + P(s * .0065f, -r * (.26f + .16f * q) - r * .11f * MathF.Sin(t * 6.283f), -r * (.42f - .16f * q) - r * .11f * MathF.Cos(t * 6.283f)); for (int i = 0; i < 7; i++) b.Limb(C(i / 8f), C((i + 1) / 8f), .0045f, .0045f, gold * .6f, 4); }
                // Schreitendes Tier obenauf
                b.Tube(gold * 1.1f, 6, (at + P(0, .035f, -r * .62f), .008f, .006f), (at + P(0, .046f, -r * .42f), .012f, .015f), (at + P(0, .052f, -r * .2f), .011f, .014f), (at + P(0, .085f, -r * .08f), .008f, .01f), (at + P(0, .09f, .0f), .005f, .006f)); foreach (float z in new[] { .44f, .24f }) b.Limb(at + P(0, .04f, -r * z), at + P(0, 0, -r * (z - .04f)), .005f, .004f, gold, 4);
            }
            b.Bone = Spars.Hull;
        }

        static void GreatDragon(Model m, MeshData b, Rgb team, int v)
        {
            var l = new Lines { Length = 2.72f, Beam = .84f, Draft = .1f, Free = .205f, Bow = .44f, Stern = .42f, RakeBow = .2f, RakeStern = .16f, Fore = 2.25f, Aft = 2.35f, Taper = .95f, Round = .52f, Curve = 4.6f }; bool fine = !MeshData.Coarse; const float deck = .055f, mast = .04f, step = .222f, z0 = -.86f;
            var yard = P(0, 1.62f, mast + .035f); var paint = team.As(Mat.Planks); var wood = new Rgb(0x5E4230, Mat.Planks); var gold = new Rgb(0xDCAF48, Mat.Metal); var black = new Rgb(0x2E2824, Mat.Planks); var white = SailWhite.As(Mat.Planks); var ochre = new Rgb(0xC08A34, Mat.Planks);
            Vessel(m, yard, P(.4f, .29f, -.98f), P(.415f, .21f, 0), .12f, P(0, 0, 0), P(0, 1.95f, mast), P(0, 0, 0), P(0, 0, 0), .56f);
            Strakes(b, l, 9, wood * 1.18f, j => j == 8 ? paint : j == 7 ? wood * .8f : j == 5 ? ochre * .8f : null); Inside(b, l, deck, wood * 1.25f, 18, .05f, .95f); Deck(b, l, deck, .07f, .93f, Pine * .78f); Rail(b, l, .038f, .028f, wood * .9f); Rail(b, l, .02f, .018f, gold, .885f, .014f, .03f, .97f); Rail(b, l, .02f, .016f, gold * .9f, .775f, .014f, .03f, .97f); Interlace(b, l, .8f, .862f, .03f, .24f, 9, .0055f, gold); Interlace(b, l, .8f, .862f, .76f, .97f, 9, .0055f, gold);
            var head = Stem(b, l, true, .054f, .084f, .06f, wood * .95f); var tail = Stem(b, l, false, .054f, .084f, .2f, wood * .95f); GreatHead(b, head + P(0, .215f, .09f), 1.3f, wood * 1.2f, gold, new Rgb(0xB5392A, Mat.Cloth));
            // Beschlagene Steven, eingerollter Schwanz mit Flossen
            foreach (bool bow in new[] { true, false }) for (int i = 0; i < (fine ? 5 : 0); i++) { float t = .52f + .1f * i; var p = l.At(bow ? 1 : 0, t, 1); p.X = 0; var d = (l.At(bow ? 1 : 0, t + .04f, 1) - l.At(bow ? 1 : 0, t, 1)).Normalized(); b.At(0, 0, 0).Beam(p - d * .013f, p + d * .013f, .062f, .093f, gold * (.9f + .1f * (i % 2))); }
            { V3 c = tail + P(0, .044f, .162f); V3 p = tail; int n = fine ? 22 : 7; for (int i = 1; i <= n; i++) { float t = i / (float)n, a = -.35f + t * 8.6f, r = .182f * MathF.Pow(1 - t, .72f) + .018f; var q = c + P(0, MathF.Sin(a) * r + .02f, -MathF.Cos(a) * r + .02f); b.At(0, 0, 0).Limb(p, q, .046f - .026f * t, .045f - .026f * t, i % 4 == 3 ? wood * 1.2f : gold, 8); if (fine && i > 2 && i < 13) { var fin = (q - c).Normalized(); b.Limb(q + fin * .02f, q + fin * (.075f - .003f * i) + (q - p) * .8f, .014f, .002f, gold * .85f, 5); } p = q; } b.At(p.X, p.Y, p.Z).Blob(.032f, .032f, .032f, new Rgb(0xB5392A, Mat.Metal), 0, 0, 8); b.At(0, 0, 0); }
            // Schilde dicht an dicht am Dollbord, jeder deckt den nächsten halb; darunter die Riemenpforten
            foreach (int s in Sides) for (int i = 0; i < 14; i++)
                {
                    float z = -1.0f + .146f * i; var p = l.At(l.U(z), .985f, s); float yaw = MathF.Atan2(l.Half(l.U(z - .05f)) - l.Half(l.U(z + .05f)), .1f) * 57.3f; b.Group(p.X + s * (.026f + .012f * (i % 2)), p.Y + .03f, p.Z, s * (90 - yaw)); int q = i % 4; Targe(b, .1f, q == 0 ? paint : q == 1 ? black : q == 2 ? ochre : white, q == 0 ? ochre : q == 1 ? ochre : q == 2 ? black : paint, (i * 5 + (s > 0 ? 1 : 0) + v) % 4, false); b.Group();
                }
            Rowers(m, b, P(.415f, .235f, 0), z0, step, 8, .6f, .225f, deck, .1f, .5f, Shaft, new Rgb(0xB5392A, Mat.Planks), q => (q % 6) switch { 0 => team, 1 => new Rgb(0x8A7A5E, Mat.Cloth), 2 => new Rgb(0x4E5F66, Mat.Cloth), 3 => new Rgb(0x7A4A34, Mat.Cloth), 4 => new Rgb(0x6A6E48, Mat.Cloth), _ => Linen * .85f }, v);
            // Mast mit Mastfisch, Takelage
            b.At(0, deck, mast).Box(.12f, .05f, .34f, Oak * .75f, .85f); Mast(b, mast, deck, 1.92f, .038f); Shrouds(b, l, P(0, 1.7f, mast), mast - .1f, .12f, 3, false); Line(b, P(0, 1.76f, mast), l.At(.975f, 1, 1) + P(0, .06f, 0), 0, .0065f, Tar); Line(b, P(0, 1.76f, mast), l.At(.025f, 1, 1) + P(0, .05f, 0), 0, .0065f, Tar);
            // Segel in Bahnen, darüber ein Netz aus hellen Riemen mit vergoldeten Knöpfen auf den Kreuzungen
            const float T0 = 1.42f, F0 = 1.56f, D0 = 1.02f; var f = Square(b, yard, T0, F0, D0, .24f, 12, i => i / 2 % 2 == 0 ? team : team * .74f, .027f); var hold = Weight(yard, T0, F0, D0); Sheets(m, b, yard, T0, F0, D0, .035f, -.8f, .36f, .26f);
            const int nu = 6, nv = 4; for (int i = -nv; i < nu; i++) foreach (bool up in new[] { true, false })
                {
                    // Raute für Raute: Riemen laufen schräg von Kante zu Kante
                    float a0 = MathF.Max(0, -i / (float)nv), a1 = MathF.Min(1, (nu - i) / (float)nv); if (a1 <= a0) continue; float U(float t) => (i + t * nv) / nu; Webbing(b, f, hold, U(a0), up ? a0 : 1 - a0, U(a1), up ? a1 : 1 - a1, .011f, SailWhite, up ? .0085f : .0105f);
                }
            foreach (float e in new[] { .018f, .982f }) { Webbing(b, f, hold, e, .01f, e, .99f, .016f, SailWhite * .94f, .0135f); Webbing(b, f, hold, .01f, e, .99f, e, .02f, SailWhite * .94f, .0135f); }
            if (fine) { b.Weigh = hold; for (int j = 0; j <= 2 * nv; j++) for (int i = 0; i <= 2 * nu; i++) if ((i + j) % 2 == 0 && i > 0 && i < 2 * nu && j > 0 && j < 2 * nv) { var p = f(i / (2f * nu), j / (2f * nv)); foreach (int q in Sides) b.At(p.X, p.Y, p.Z + q * .014f).Blob(.016f, .016f, .006f, gold, 0, 0, 7); } b.Weigh = null; b.At(0, 0, 0); }
            Streamer(m, b, P(0, 1.95f, mast), .72f, .12f, team); GiltVane(b, P(0, 2.12f, mast), .17f, gold, team); b.At(0, 0, 0).Limb(P(0, 1.9f, mast), P(0, 2.17f, mast), .013f, .01f, wood, 6); b.At(0, 2.18f, mast).Blob(.02f, .024f, .02f, gold, 0, 0, 7); b.At(0, 0, 0);
            // Vorder- und Achterplattform aus Bohlen
            foreach (bool bow in new[] { true, false }) { float y = bow ? .17f : .2f, a = bow ? .9f : -1.2f, e = bow ? 1.16f : -.94f; int n = fine ? 5 : 2; for (int i = 0; i < n; i++) { float z = a + (e - a) * (i + .5f) / n, x = l.Side(l.U(z), y, 1).X * .96f; b.Beam(P(-x, y, z), P(x, y, z), (e - a) / n * .95f, .024f, Pine * (.84f + .1f * (i % 2))); } float w = l.Side(l.U(bow ? a : e), y - .11f, 1).X * .93f, zf = bow ? a - .004f : e + .004f; b.Beam(P(-w, y - .055f, zf), P(w, y - .055f, zf), .012f, .1f, wood * 1.1f); if (fine) for (int i = 0; i < 9; i++) { float x = -w * .85f + w * 1.7f * i / 8; b.At(x, y - .055f, zf + (bow ? -.009f : .009f), 0, 90).Cone(.014f, .014f, .003f, 7, gold); } b.At(0, 0, 0); }
            // Truhen als Bänke, Speerbündel, Fässer, Taurollen, Anker, Schöpfeimer
            if (fine) foreach (int s in Sides) for (int i = 0; i < 8; i += 2) { float z = z0 + step * i + .15f; b.At(s * .2f, deck, z, 90).Box(.15f, .085f, .09f, i % 4 == 0 ? wood * 1.35f : Oak * .8f); b.At(s * .2f, deck + .085f, z, 90).Box(.155f, .012f, .095f, Iron * .5f); }
            Barrel(b, -.13f, deck, -.98f, .05f, .115f); Barrel(b, .15f, deck, -1.0f, .045f, .1f); Ring(b, P(.13f, .19f, 1.04f), .065f, .011f, Hemp, 3); foreach (int s in Sides) Anchor(b, l.At(.9f, .9f, s) + P(s * .035f, -.05f, 0), .8f, s * 26);
            if (fine) { for (int i = 0; i < 7; i++) b.At(0, 0, 0).Limb(P(-.05f + .012f * i, deck + .13f + .008f * (i % 3), -.62f), P(-.045f + .013f * i, deck + .14f, .42f), .0065f, .0055f, Pine * (1.05f + .05f * (i % 2)), 4); for (int i = 0; i < 7; i++) b.Limb(P(-.045f + .013f * i, deck + .14f, .42f), P(-.045f + .013f * i, deck + .141f, .5f), .012f, .001f, Iron, 4); foreach (float z in new[] { -.4f, .2f }) b.Beam(P(-.09f, deck + .125f, z), P(.09f, deck + .125f, z), .03f, .02f, Oak * .8f); }
            // Seitenruder an Steuerbord mit geschnitztem Kopf
            b.Bone = Spars.Rudder; b.At(0, 0, 0).Limb(P(.375f, .66f, -.92f), P(.43f, -.02f, -1.02f), .02f, .02f, Oak * .9f, 8); b.Slab(P(.42f, .08f, -.97f), P(.425f, .08f, -1.06f), P(.442f, -.23f, -1.17f), P(.437f, -.23f, -1.01f), .018f, P(0, 0, -1.05f), Oak * .95f, Oak * .7f); b.At(.374f, .675f, -.918f).Blob(.027f, .032f, .027f, gold, 0, 0, 8); b.At(0, 0, 0).Limb(P(.378f, .62f, -.926f), P(.14f, .64f, -.9f), .0125f, .0095f, Pine * 1.1f, 6); b.At(.136f, .64f, -.9f).Blob(.016f, .016f, .016f, gold, 0, 0, 7); b.Bone = Spars.Hull; b.At(.405f, .23f, -.985f).Blob(.036f, .04f, .04f, Hemp * .8f, 0, 0, 8); b.At(0, 0, 0);
            // Der Jarl steuert, am Bug steht ein Berserker im Wolfsfell mit dem Speer
            int o = Person(m, team * .8f, Gilded, v, sleeves: 1, beard: true); Belted(b, o); Mantle(b, o, new Rgb(0x5E4A3A, Mat.Fur), Leather * .6f, .4f, .27f, true); Gear(b, o, v); On(b, o + Bones.Head); Spangen(b, .787f, Iron, Gilded); On(b, o + Bones.Chest); foreach (int s in Sides) b.At(s * .09f, .59f, .088f).Blob(.02f, .02f, .008f, Gilded, 0, 0, 8); b.At(0, 0, 0);
            int c1 = AddMan(m.Rig); m.Rig.Mate = c1; var skin = Skins[1]; var fur = new Rgb(0x8C8880, Mat.Fur); Brawn(b, c1, skin, new Rgb(0x2F4C6B, Mat.Skin), 0); On(b, c1 + Bones.Head); Head(b, 0, v + 1, 3, team, true, .34f); Legs(b, c1, team * .9f, Leather * .75f); Arms(b, c1, skin, Gilded, v, 4); Trunked(b, c1); b.At(0, 0, 0).Lathe(16, fur * .85f, 1, .8f, (.13f, .235f), (.164f, .215f), (.159f, .28f), (.147f, .335f), (.132f, .352f)); b.At(0, 0, 0).Lathe(16, Leather * .62f, 1, .78f, (.126f, .328f), (.15f, .332f), (.1495f, .398f), (.126f, .404f)); b.At(0, .366f, .112f, 0, 90).Cone(.04f, .03f, .014f, 12, Gilded); Pelt(b, c1, fur, skin, v, true);
            InHand(b, c1, false, a => { a.Group(0, .04f, .03f); Targe(a, .165f, black, ochre, 1); a.Group(); }); On(b, c1 + Bones.Extra); b.Group(0, .255f, 0); Haft(b, -.42f, .52f, .0145f, Pine); b.At(0, 0, 0).Limb(P(0, 0, .5f), P(0, 0, .56f), .02f, .034f, Iron * .9f, 6); b.Limb(P(0, 0, .56f), P(0, 0, .75f), .034f, .002f, Iron * 1.1f, 6); foreach (int s in Sides) b.Limb(P(0, 0, .52f), P(s * .045f, 0, .53f), .008f, .004f, Iron * .9f, 5); b.Group();
            m.Rig.Berth[0] = Xf.Move(.05f, .213f, -1.05f); m.Rig.Berth[1] = Xf.Move(.03f, .183f, .99f); m.Rig.Tiller = P(.155f, .64f, -.902f); m.Height = 1.75f;
        }
    }
}
