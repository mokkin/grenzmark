using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Axtwerfer der Franken, Berserker der Wikinger und Janitschar der Osmanen samt ihren Waffen.</summary>
    public static partial class Models
    {
        static readonly Rgb Gilded = new Rgb(0xDDB24C, Mat.Metal), Felt = new Rgb(0xF3EDDF, Mat.Cloth), Bone = new Rgb(0xE6DCC2, Mat.Plain);
        /// <summary>So weit vor der rechten Hand am Abzug fasst die linke den Schaft der Muskete; die Mündung und das obere Ende des Ladestocks, alles entlang der Muskete.</summary>
        public const float GunFore = .215f, GunMuzzle = .575f, GunRod = .555f;

        /// <summary>Setzt ein Teil, das entlang +Z gebaut ist (Schneide nach -Y), beliebig gedreht an einen Knochen.</summary>
        static void Placed(MeshData b, int bone, V3 at, V3 along, V3 edge, Action<MeshData> a, float s = 1)
        {
            var t = new MeshData(); a(t); var z = along.Normalized(); var y = edge * -1; y = (y - z * V3.Dot(y, z)).Normalized(); var x = V3.Cross(y, z);
            for (int i = 0; i < t.Pos.Count; i++) { V3 p = t.Pos[i] * s, n = t.Nor[i]; b.Set(at + x * p.X + y * p.Y + z * p.Z, x * n.X + y * n.Y + z * n.Z, t.Col[i], t.Uv[i], bone, bone, 0); }
        }

        // ------------------------------------------------------------ Äxte
        /// <summary>Axtblatt am Schaft bei z, Schneide nach -Y. type 0 = Franziska mit hochgezogener Spitze, 1 = Bartaxt, 2 = breite Dänenaxt.</summary>
        public static void AxeHead(MeshData b, float z, float s, Rgb iron, int type)
        {
            float len = (type == 0 ? .118f : type == 1 ? .098f : .125f) * s;
            float Hi(float u) => s * (type == 0 ? .019f + .078f * MathF.Pow(u, 1.6f) : type == 1 ? .02f + .02f * u * u : .017f + .072f * MathF.Pow(u, 2.3f));
            float Lo(float u) => -s * (type == 0 ? .02f - .026f * MathF.Sin(MathF.PI * MathF.Min(1, u * 1.15f)) + .012f * u * u : type == 1 ? .02f + .082f * Step(.28f, .62f, u) : .017f + .078f * MathF.Pow(u, 2.3f));
            float Thick(float u) => s * Lerp(.0165f, .0012f, MathF.Pow(u, .62f));
            V3 At(float u, float v, float side) { float bow = 1 - .13f * u * (2 * v - 1) * (2 * v - 1); return P(side * Thick(u), -u * len * bow, z + Lo(u) + (Hi(u) - Lo(u)) * v); }
            Rgb C(float u, float v) => u > .84f ? iron * 1.5f : iron * (.78f + .24f * u);
            b.At(0, 0, 0).Shell(7, 5, (u, v) => At(u, v, 1), C, true); b.Shell(7, 5, (u, v) => At(u, v, -1), C); b.Shell(7, 1, (u, w) => At(u, 1, 2 * w - 1), (u, w) => iron * .9f); b.Shell(7, 1, (u, w) => At(u, 0, 2 * w - 1), (u, w) => iron * .7f, true);
            b.At(0, 0, z - .021f * s, 0, 90).Lathe(9, iron * .8f, 1, 1.15f, (.012f * s, 0), (.0215f * s, .001f), (.0215f * s, .041f * s), (.012f * s, .042f * s)); b.At(0, 0, 0).Limb(P(0, .008f, z), P(0, .031f * s, z), .0165f * s, .0135f * s, iron * .82f, 6);
        }
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        /// <summary>Wurfaxt mit kurzem Schaft; der Griff liegt im Ursprung.</summary>
        public static void Francisca(MeshData b) { Haft(b, -.055f, .245f, .0125f, Wood * .95f); Wrap(b, -.045f, .05f, .0135f, Leather * .8f, 4); b.At(0, 0, -.058f).Blob(.0155f, .0155f, .012f, Wood * .8f, 0, 0, 7); AxeHead(b, .222f, 1.12f, Iron * 1.02f, 0); }

        static void AxeThrower(Model m, MeshData b, Rgb team, int v)
        {
            var wool = new Rgb(v == 0 ? 0xB0683E : v == 1 ? 0x9A8A58 : 0x7E6F5A, Mat.Cloth); int o = Person(m, wool, team, v, beard: v != 1, sleeves: 1, arms: wool * .94f, hem: .165f, hose: new Rgb(0xB9AB8E, Mat.Cloth));
            // Brettchenborte an Saum und Halsausschnitt
            Trunked(b, o); for (int i = 0; i < 16; i++) { float a = i * .3927f; b.At(MathF.Sin(a) * .1645f, .172f, MathF.Cos(a) * .1185f, a * 57.3f).Box(.017f, .017f, .004f, i % 2 == 0 ? Linen : Gilded, .4f); } b.At(0, 0, 0).Lathe(18, Linen * .95f, 1, .725f, (.15f, .205f), (.1585f, .2055f), (.158f, .213f), (.15f, .2135f));
            b.At(0, 0, 0).Beam(P(0, .605f, .084f), P(0, .49f, .1115f), .034f, .008f, team); foreach (int s in new[] { -1, 1 }) b.Beam(P(s * .019f, .605f, .086f), P(s * .019f, .49f, .1125f), .006f, .01f, Gilded);
            // Über Kreuz geschnürte Wadenbinden
            foreach (int s in new[] { 1, -1 }) { b.Group(); b.Weigh = null; b.Bone = o + (s > 0 ? Bones.ShinR : Bones.ShinL); float x = s * .067f; for (int k = 0; k < 4; k++) for (int q = 0; q < 6; q++) { float a = q * 1.047f, c = a + 1.047f; int up = (k + q) % 2; float y0 = .018f + .022f * (k + up), y1 = .018f + .022f * (k + 1 - up); b.At(0, 0, 0).Limb(P(x + MathF.Sin(a) * .0485f, y0, MathF.Cos(a) * .054f - .002f), P(x + MathF.Sin(c) * .0485f, y1, MathF.Cos(c) * .054f - .002f), .0052f, .0052f, Leather * .75f, 4); } }
            if (v == 1) { var mail = Iron * .72f; MailRows(b, o, mail, .235f); Trunked(b, o); b.At(0, 0, 0).Lathe(18, mail, 1, .745f, (.158f, .238f), (.149f, .3f), (.137f, .36f), (.138f, .42f), (.152f, .49f), (.158f, .54f), (.15f, .58f), (.12f, .61f)); }
            else { Trunked(b, o); b.At(0, .47f, 0).Lathe(16, Leather * (v == 0 ? 1.05f : .85f), 1.04f, .775f, (.132f, -.1f), (.14f, -.05f), (.15f, .02f), (.152f, .07f), (.13f, .115f)); for (int k = 0; k < 3; k++) for (int i = 0; i < 12; i++) { float a = i * .5236f + k * .26f; b.At(MathF.Cos(a) * (.147f + .004f * k), .41f + .055f * k, MathF.Sin(a) * (.109f + .003f * k)).Blob(.0075f, .0075f, .0075f, Gilded, 0, 0, 5); } }
            Belted(b, o); Gear(b, o, v); On(b, o + Bones.Head); Spangen(b, .787f, Iron * 1.02f, Gilded); Mantle(b, o, team, team * .5f, .34f, .25f, false, .03f); On(b, o + Bones.Chest); b.At(.085f, .585f, .083f, 25, 80).Lathe(12, Gilded, 1, 1, (0, 0), (.027f, .001f), (.027f, .008f), (.018f, .012f), (.009f, .017f), (0, .018f)); b.At(.09f, .59f, .1f).Blob(.008f, .008f, .006f, new Rgb(0xB02A2E, Mat.Metal), 0, 0, 6);
            // Zwei Äxte stecken griffbereit im Gürtel
            for (int i = 0; i < 2; i++) Placed(b, o + Bones.Hips, P(.142f - .062f * i, .225f + .014f * i, -.05f - .062f * i), P(.12f, 1, -.1f - .12f * i), P(.75f, 0, -.65f - .5f * i), Francisca, .92f);
            InHand(b, o, false, a => Shield(a, 0, .05f, .035f, .172f, team.As(Mat.Planks))); InHand(b, o, false, a => { for (int i = 0; i < 8; i++) { float q = i * .785f; a.At(0, 0, 0).Beam(P(MathF.Cos(q) * .05f, .05f + MathF.Sin(q) * .05f, .078f), P(MathF.Cos(q + .5f) * .155f, .05f + MathF.Sin(q + .5f) * .155f, .046f), .02f, .006f, i % 2 == 0 ? Linen.As(Mat.Planks) : Gilded * .9f); } });
            On(b, o + Bones.Extra); b.Group(0, .255f, 0); Francisca(b); b.Group();
        }
        /// <summary>Fränkischer Spangenhelm: Eisenplatten zwischen vergoldeten Bändern, Wangenklappen und Nackenschutz aus Ringen.</summary>
        static void Spangen(MeshData b, float y, Rgb iron, Rgb gold)
        {
            float R(float h) => h < .03f ? .088f : .088f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((h - .03f) / .115f, 1.8f))); b.At(0, y, -.004f).Lathe(20, iron * .92f, 1, 1.13f, (.082f, -.022f), (.088f, -.018f), (.0885f, .01f), (R(.045f), .045f), (R(.07f), .07f), (R(.095f), .095f), (R(.12f), .12f), (R(.138f), .138f), (0, .147f));
            for (int i = 0; i < 6; i++) { float a = i * 1.0472f; V3 At(float h) { float r = R(h) + .003f; return P(MathF.Sin(a) * r, y + h, -.004f + MathF.Cos(a) * r * 1.13f); } b.At(0, 0, 0); for (int k = 0; k < 5; k++) { float h0 = .0f + .028f * k, h1 = h0 + .029f; b.Beam(At(h0), At(MathF.Min(h1, .143f)), .021f - .0025f * k, .006f, gold * (.95f + .1f * (k % 2))); } for (int k = 0; k < 3; k++) { var q = At(.022f + .036f * k); b.At(q.X, q.Y, q.Z).Blob(.0045f, .0045f, .0045f, gold * 1.2f, 0, 0, 5); } }
            b.At(0, y, -.004f).Lathe(20, gold, 1, 1.13f, (.085f, -.032f), (.0945f, -.029f), (.0945f, .002f), (.085f, .005f)); for (int i = 0; i < 18; i++) { float a = i * .349f; b.At(MathF.Sin(a) * .0955f, y - .0135f, -.004f + MathF.Cos(a) * .1075f).Blob(.004f, .007f, .004f, i % 3 == 0 ? new Rgb(0xA82C30, Mat.Metal) : gold * .7f, 0, 0, 5); } b.At(0, y + .143f, -.004f).Lathe(9, gold, 1, 1, (.016f, 0), (.02f, .006f), (.011f, .014f), (.012f, .022f), (0, .032f));
            foreach (int s in new[] { -1, 1 }) { b.At(s * .083f, y - .115f, .022f, s * 10).Box(.009f, .09f, .06f, iron, 1.1f); b.At(0, 0, 0); foreach (float dz in new[] { -.006f, .051f }) b.Beam(P(s * .0885f, y - .112f, dz), P(s * .0895f, y - .03f, dz), .007f, .006f, gold); b.Beam(P(s * .0885f, y - .112f, -.005f), P(s * .0885f, y - .112f, .051f), .007f, .006f, gold); }
            var mail = Iron * .66f; b.At(0, 0, 0).Hull(14, 6, (u, t) => { float a = (.26f + .48f * u) * MathF.PI * 2, r = .088f + .022f * t; return P(MathF.Sin(a) * r, y - .025f - .1f * t, -.004f + MathF.Cos(a) * r * 1.1f); }, (u, t) => mail * (((int)(t * 12) & 1) == 0 ? .85f : 1.12f)); b.At(0, 0, 0);
        }

        // ------------------------------------------------------------ Berserker
        /// <summary>Bloßer Oberkörper: Brust, Bauch und Schulterblätter aus einem Guss, mit Narben und Kriegsbemalung.</summary>
        static void Brawn(MeshData b, int o, Rgb skin, Rgb paint, int v)
        {
            var prof = new[] { (.3f, .13f), (.34f, .129f), (.37f, .126f), (.42f, .131f), (.47f, .146f), (.52f, .158f), (.56f, .157f), (.59f, .138f), (.615f, .094f), (.645f, .056f) };
            float R(float y) { int i = 1; while (i < prof.Length - 1 && y > prof[i].Item1) i++; var (a, p) = prof[i - 1]; var (c, q) = prof[i]; return Lerp(p, q, Step(0, 1, (y - a) / (c - a)) * .5f + .5f * Math.Clamp((y - a) / (c - a), 0, 1)); }
            V3 F(float u, float t)
            {
                float a = u * MathF.PI * 2, y = .3f + .345f * t, sx = MathF.Sin(a), cz = MathF.Cos(a), r = R(y), ax = MathF.Abs(sx), front = Step(-.05f, .45f, cz), back = Step(.05f, .5f, -cz), e = 0;
                e += front * (.0135f * Hump(ax, y, .43f, .532f, .26f, .028f) - .006f * Hump(ax, y, .42f, .493f, .28f, .008f) - .007f * Hump(ax, y, 0, .53f, .07f, .04f) - .004f * Hump(ax, y, 0, .42f, .05f, .06f)); foreach (float row in new[] { .378f, .413f, .449f }) e += front * .0055f * Hump(ax, y, .2f, row, .13f, .0115f);
                e += back * (.011f * Hump(ax, y, .5f, .538f, .24f, .03f) - .009f * Hump(ax, y, 0, .47f, .07f, .09f)) + .005f * Hump(MathF.Abs(cz), y, 0, .5f, .4f, .035f); return P(sx * (r + e), y, cz * (r * .73f + e));
            }
            Rgb C(float u, float t)
            {
                float a = u * MathF.PI * 2, y = .3f + .345f * t, sx = MathF.Sin(a), cz = MathF.Cos(a), ax = MathF.Abs(sx), front = Step(-.05f, .45f, cz); var c = skin * (1 - front * (.17f * Hump(ax, y, .42f, .495f, .3f, .008f) + .12f * Hump(ax, y, 0, .5f, .05f, .08f) + .1f * Hump(ax, y, .2f, .431f, .16f, .005f) + .1f * Hump(ax, y, .2f, .396f, .16f, .005f)) - .12f * (1 - front) * Hump(ax, y, 0, .5f, .06f, .08f));
                // Waidblaue Streifen, schräg über Brust und Schulter gewischt
                float d = y * 7.5f + sx * (v == 1 ? -1.3f : 1.3f), w = d - MathF.Floor(d); if (y > .45f && y < .58f && w < .3f && (v == 2 ? ax > .3f : sx * (v == 1 ? -1 : 1) > .05f)) c = Rgb.Mix(c, paint, .62f); return c;
            }
            Trunked(b, o); b.At(0, 0, 0).Hull(34, 24, F, C); foreach (int s in new[] { -1, 1 }) b.At(s * .062f, .517f, .1135f).Blob(.0085f, .007f, .004f, skin * .68f, 0, 0, 6); b.At(0, .398f, .0955f).Blob(.005f, .008f, .003f, skin * .5f, 0, 0, 5);
            var scar = Rgb.Mix(skin, new Rgb(0xE8B8A4, Mat.Skin), .75f); b.At(0, 0, 0).Limb(P(-.075f, .478f, .1015f), P(-.02f, .438f, .1015f), .0042f, .003f, scar, 5); b.Limb(P(.05f, .455f, .0985f), P(.088f, .43f, .0845f), .0036f, .0026f, scar, 5);
        }
        static void Berserk(Model m, MeshData b, Rgb team, int v)
        {
            // Zwei tragen das Bärenfell, einer das des Wolfs
            bool wolf = v == 2; var fur = new Rgb(wolf ? 0x8C8880 : v == 1 ? 0x46362C : 0x6E4E34, Mat.Fur); var skin = Skins[(v * 5 + 1) % 3]; var paint = new Rgb(0x2F4C6B, Mat.Skin); m.Rig ??= new Rig(); int o = AddMan(m.Rig); m.Rig.Man = o;
            Brawn(b, o, skin, paint, v); On(b, o + Bones.Head); Head(b, 0, v, 3, team, true, wolf ? .34f : .42f); Legs(b, o, team * .92f, Leather * (.7f + .1f * v)); Arms(b, o, skin, Gilded, v, 4);
            // Geflochtener Bart mit Ringen
            On(b, o + Bones.Head); var hair = Hair[(v * 3 + (int)(team.R * 7)) % 5]; foreach (int s in v == 1 ? new[] { 0 } : new[] { -1, 1 }) { b.At(0, 0, 0); for (int i = 0; i < 4; i++) b.At(s * (.018f + .003f * i), .656f - .021f * i, .071f - .004f * i, 0, 12).Blob(.0125f - .0015f * i, .0125f, .0115f - .001f * i, hair * (.8f + .1f * (i % 2)), 0, 0, 6); b.At(s * .029f, .578f, .058f).Blob(.0085f, .006f, .0085f, Gilded, 0, 0, 6); b.At(0, 0, 0).Limb(P(s * .029f, .574f, .057f), P(s * .031f, .548f, .055f), .008f, .003f, hair * .8f, 5); }
            // Gestreifte Pluderhose, Fellschurz, breiter Gürtel und ein Tuch in den Farben des Herrn
            foreach (int s in new[] { 1, -1 }) { int l = o + (s > 0 ? Bones.LegR : Bones.LegL); b.Group(); b.Weigh = p => (l, l + 1, Step(.15f, .08f, p.Y)); float x = s * .066f; for (int i = 0; i < 7; i++) { float a = i * .8976f; b.At(0, 0, 0).Beam(P(x + MathF.Sin(a) * .0535f, .27f, MathF.Cos(a) * .0565f), P(x + MathF.Sin(a) * .0495f, .19f, MathF.Cos(a) * .053f + .002f), .012f, .004f, Linen * .9f); b.Beam(P(x + MathF.Sin(a) * .0495f, .19f, MathF.Cos(a) * .053f + .002f), P(x + MathF.Sin(a) * .0455f, .118f, MathF.Cos(a) * .049f + .004f), .01f, .004f, Linen * .9f); } b.Weigh = null; b.Bone = l + 1; for (int k = 0; k < 3; k++) b.At(x, .02f + .027f * k, -.002f).Lathe(11, fur * (.8f + .16f * (k % 2)), 1, 1.08f, (.043f, 0), (.055f, .003f), (.057f, .02f), (.045f, .027f)); }
            Trunked(b, o); b.At(0, 0, 0).Lathe(18, fur * .85f, 1, .8f, (.13f, .235f), (.164f, .222f), (.159f, .28f), (.147f, .335f), (.132f, .352f)); for (int i = 0; i < 26; i++) { float a = i * .2417f, q = MeshData.Hash(i, v + 31); b.At(0, 0, 0).Limb(P(MathF.Sin(a) * .158f, .252f + .03f * q, MathF.Cos(a) * .126f), P(MathF.Sin(a) * (.168f + .008f * q), .198f + .014f * q, MathF.Cos(a) * (.135f + .008f * q)), .013f, .002f, fur * (.7f + .45f * q), 4); }
            b.At(0, 0, 0).Sheet(3, 6, (u, t) => P((u - .5f) * (.085f + .02f * t), .352f - .2f * t, .118f + .026f * t + MathF.Cos((u - .5f) * 9) * .006f), team, team * .7f); b.Beam(P(-.05f, .158f, .1455f), P(.05f, .158f, .1455f), .014f, .006f, Gilded * .95f);
            b.At(0, 0, 0).Lathe(18, Leather * .62f, 1, .78f, (.126f, .328f), (.15f, .332f), (.1495f, .398f), (.126f, .404f)); foreach (float y in new[] { .336f, .39f }) b.At(0, 0, 0).Lathe(18, Leather * .95f, 1, .78f, (.148f, y), (.1525f, y + .001f), (.1525f, y + .006f), (.148f, y + .007f)); b.At(0, .366f, .112f, 0, 90).Lathe(14, Gilded, 1, 1, (0, 0), (.04f, .001f), (.04f, .01f), (.026f, .014f), (.024f, .009f), (.012f, .016f), (0, .018f)); for (int i = 0; i < 10; i++) { float a = .55f + i * .576f; b.At(MathF.Sin(a) * .152f, .365f, MathF.Cos(a) * .1185f).Blob(.0095f, .0095f, .0095f, Gilded * .9f, 0, 0, 6); }
            Gear(b, o, v); Pelt(b, o, fur, skin, v, wolf);
            InHand(b, o, true, a => { Haft(a, -.13f, .4f, .0142f, DarkWood * 1.15f); Wrap(a, -.07f, .07f, .0155f, Leather * .8f, 6); for (int i = 0; i < 3; i++) a.At(0, 0, .2f + .03f * i, 0, 90).Lathe(7, Gilded * .9f, 1, 1, (.013f, 0), (.0165f, .001f), (.0165f, .008f), (.013f, .009f)); AxeHead(a, .36f, 1.25f, Iron * .98f, v == 1 ? 2 : 1); });
            InHand(b, o, false, a => { Haft(a, -.1f, .33f, .0135f, Wood * .95f); Wrap(a, -.06f, .06f, .015f, Leather, 5); a.At(0, 0, -.105f).Blob(.017f, .017f, .013f, Iron * .8f, 0, 0, 7); AxeHead(a, .295f, 1.08f, Iron * 1.03f, v == 0 ? 2 : 1); });
        }
        /// <summary>Fell mit Kopf und Tatzen: der Oberkiefer sitzt als Kapuze auf der Stirn, die Vorderläufe sind über der Brust geknotet.</summary>
        static void Pelt(MeshData b, int o, Rgb fur, Rgb skin, int v, bool wolf)
        {
            const float Off = .036f; Mantle(b, o, fur, Rgb.Mix(fur, new Rgb(0xC9A98A, Mat.Fur), .55f), .43f, .29f, true, Off); b.Group(); b.Weigh = p => p.Y > .43f ? (o + Bones.Chest, o + Bones.Cape, Step(.575f, .47f, p.Y)) : (o + Bones.Cape, o + Bones.Cape2, Step(.43f, .3f, p.Y));
            for (int i = 0; i < 54; i++) { float u = (MeshData.Hash(i, 61) - .5f) * 2, t = MeshData.Hash(i, 62), q = MeshData.Hash(i, 63); V3 r = P(u * .29f * (.52f + .3f * t), .6f - .43f * t, -.094f - .05f * t - Off * MathF.Min(1, t * 14) * (1 - .45f * t) + (.062f + Off * .3f) * u * u * (1 - .35f * t)); b.At(0, 0, 0).Limb(r, r + P(u * .012f, -.045f - .02f * q, -.018f), .0125f, .002f, fur * (.68f + .5f * q), 4); }
            On(b, o + Bones.Chest); for (int i = 0; i < 22; i++) { float a = i * .2856f, q = MeshData.Hash(i, 71), s = MathF.Sin(a), c = MathF.Cos(a); if (c > .55f) continue; b.At(0, 0, 0).Limb(P(s * .112f, .624f, c * .082f), P(s * (.165f + .02f * q), .575f - .015f * q, c * (.125f + .02f * q)), .024f, .005f, fur * (.72f + .42f * q), 5); }
            foreach (int s in new[] { -1, 1 })
            {   // Vorderläufe mit Krallen
                b.At(0, 0, 0).Tube(fur * 1.02f, 8, (P(s * .128f, .598f, .03f), .034f, .03f), (P(s * .112f, .565f, .088f), .03f, .022f), (P(s * .06f, .528f, .124f), .024f, .017f), (P(-s * .008f, .5f, .13f + (s > 0 ? .012f : 0)), .021f, .015f), (P(-s * .032f, .468f, .126f + (s > 0 ? .012f : 0)), .026f, .016f)); for (int i = 0; i < 4; i++) b.Limb(P(-s * .036f + (i - 1.5f) * .012f, .452f, .134f + (s > 0 ? .012f : 0)), P(-s * .038f + (i - 1.5f) * .014f, .43f, .139f + (s > 0 ? .012f : 0)), .0052f, .001f, Bone, 5);
            }
            // Kopf des Tiers
            On(b, o + Bones.Head); b.At(0, 0, 0).Hull(24, 10, (u, t) => { float a = u * MathF.PI * 2, fr = .5f + .5f * MathF.Cos(a), lo = Lerp(-.95f, .36f, MathF.Pow(fr, 1.4f)), f = lo + (1.57f - lo) * t, c = MathF.Cos(f), n = .004f * MeshData.Hash((int)(u * 24 + .5f), (int)(t * 10 + .5f) + 80); return P(MathF.Sin(a) * (.1f + n) * c, .782f + MathF.Sin(f) * (.112f + n), MathF.Cos(a) * (.112f + n) * c - .008f); }, (u, t) => fur * (.76f + .4f * MeshData.Hash((int)(u * 24 + .5f), (int)(t * 10 + .5f) + 90)));
            float len = wolf ? .125f : .098f, wide = wolf ? .036f : .046f; b.At(0, 0, 0).Tube(fur * (wolf ? 1.15f : 1.1f), 11, (P(0, .868f, .035f), .07f, .05f), (P(0, .862f, .085f), wide * 1.2f, .036f), (P(0, .852f, .085f + len * .55f), wide * .86f, .026f), (P(0, .842f, .085f + len), wide * .62f, .02f)); b.At(0, .851f, .09f + len).Blob(.019f, .013f, .013f, new Rgb(0x1F1A18, Mat.Leather), 0, 0, 8);
            foreach (int s in new[] { -1, 1 })
            {
                b.At(s * .038f, .892f, .078f).Blob(.0095f, .0085f, .0075f, new Rgb(0x15110E, Mat.Glow), 0, 0, 7); b.At(s * .0395f, .894f, .0835f).Blob(.0045f, .0045f, .003f, new Rgb(0xD69A3C, Mat.Glow), 0, 0, 5); b.At(0, 0, 0).Limb(P(s * .018f, .906f, .086f), P(s * .056f, .9f, .062f), .0095f, .007f, fur * .7f, 5);
                if (wolf) { b.At(0, 0, 0).Limb(P(s * .058f, .905f, .012f), P(s * .072f, .985f, -.004f), .027f, .003f, fur * .8f, 6); b.Limb(P(s * .058f, .912f, .02f), P(s * .07f, .965f, .008f), .015f, .002f, fur * 1.35f, 5); } else { b.At(s * .074f, .908f, .0f, s * 20).Blob(.029f, .031f, .014f, fur * .8f, 0, 0, 9); b.At(s * .074f, .907f, .01f, s * 20).Blob(.018f, .02f, .008f, Rgb.Mix(fur, new Rgb(0xC9A98A, Mat.Fur), .5f), 0, 0, 8); }
                // Reißzähne und Schneidezähne hängen über der Stirn
                b.At(0, 0, 0).Limb(P(s * wide * .56f, .836f, .075f + len), P(s * wide * .58f, .8f, .08f + len), .0068f, .0012f, Bone, 6); for (int i = 0; i < 4; i++) { float z = .09f + len * (.12f + .2f * i); b.Limb(P(s * wide * (.98f - .1f * i), .832f, z), P(s * wide * (.98f - .1f * i), .817f, z), .0045f, .001f, Bone * .97f, 5); }
            }
            for (int i = 0; i < 30; i++) { float a = 1.05f + i * .144f, q = MeshData.Hash(i, 75), h = .9f - .16f * MeshData.Hash(i, 76), r = .1f * MathF.Sqrt(MathF.Max(.12f, 1 - MathF.Pow((h - .782f) / .12f, 2))); b.At(0, 0, 0).Limb(P(MathF.Sin(a) * r, h, MathF.Cos(a) * r * 1.1f - .008f), P(MathF.Sin(a) * (r + .016f), h - .042f - .02f * q, MathF.Cos(a) * (r + .016f) * 1.1f - .012f), .013f, .002f, fur * (.66f + .5f * q), 4); }
        }

        // ------------------------------------------------------------ Janitschar
        static void Janissary(Model m, MeshData b, Rgb team, int v)
        {
            var silk = new Rgb(v == 0 ? 0xD0A53A : v == 1 ? 0xB8403A : 0xE2D6B8, Mat.Cloth); var sash = new Rgb(v == 0 ? 0xA83A38 : v == 1 ? 0xD9B24A : 0x3E7F86, Mat.Cloth); var boot = new Rgb(v == 1 ? 0xC9A24A : 0xA23A2E, Mat.Leather); var skin = Skins[(v * 5 + 1) % 3]; var hair = new Rgb(v == 2 ? 0x6E4A2C : 0x2A211C, Mat.Fur);
            int o = Person(m, team, Gilded, v, sleeves: 1, arms: silk, hem: .1f, hose: Linen, bald: true, boot: boot, flare: .176f);
            // Halbe Ärmel des Rocks über dem Seidenhemd
            foreach (int s in new[] { 1, -1 }) { int a = o + (s > 0 ? Bones.ArmR : Bones.ArmL); b.Group(); b.Weigh = p => (a, a + 1, Step(.462f, .388f, p.Y)); b.At(0, 0, 0).Tube(team * .96f, 11, (P(s * .14f, .6f, 0), .045f, .05f), (P(s * .16f, .556f, 0), .058f, .06f), (P(s * .164f, .5f, 0), .056f, .058f), (P(s * .1685f, .452f, -.002f), .06f, .062f)); b.At(s * .1685f, .448f, -.002f).Lathe(12, Gilded, 1, 1.02f, (.05f, 0), (.063f, .001f), (.063f, .009f), (.052f, .011f)); }
            Trunked(b, o);
            // Die vorderen Schöße sind hochgesteckt: helles Futter, darunter die weiße Pluderhose
            b.At(0, 0, 0).Sheet(5, 6, (u, t) => P((u - .5f) * (.03f + .15f * t), .352f - .262f * t, .1165f + .032f * t - MathF.Abs(u - .5f) * .03f * t + MathF.Cos(u * 25) * .0025f), Linen * .97f, Linen * .7f);
            foreach (int s in new[] { -1, 1 }) { V3 e = P(s * .015f, .35f, .12f), f = P(s * .095f, .092f, .143f), g = P(s * .128f, .345f, .1f), h = P(s * .15f, .19f, .114f); b.Slab(e, f, h, g, .006f, P(0, .2f, 0), silk * .92f, silk * .6f); b.Beam(e, f, .011f, .009f, Gilded); b.Beam(f, h, .011f, .009f, Gilded); }
            // Schärpe in Lagen, Schnüre und Knöpfe auf der Brust, gestickter Kragen
            for (int i = 0; i < 5; i++) b.At(0, .338f + .0145f * i, 0, 0, i % 2 == 0 ? 3 : -3).Lathe(18, sash * (i % 2 == 0 ? 1 : .84f), 1, .77f, (.13f, 0), (.1475f, .002f), (.1485f, .012f), (.13f, .0165f)); b.At(0, 0, 0).Sheet(2, 5, (u, t) => P(-.075f - .03f * u - .006f * t, .345f - .165f * t, .107f - .016f * u + .03f * t), sash, sash * .7f); for (int i = 0; i < 4; i++) b.Limb(P(-.079f - .009f * i, .18f, .135f - .004f * i), P(-.08f - .009f * i, .158f, .137f - .004f * i), .0035f, .002f, Gilded, 4);
            for (int i = 0; i < 6; i++) { float y = .43f + .028f * i, w = .046f - .002f * i, z = .1005f + .0135f * Step(.42f, .53f, y) - .012f * Step(.55f, .6f, y); foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(0, y, z + .003f), P(s * w, y + .003f, z - .006f), .008f, .006f, Gilded); b.At(s * w, y + .003f, z - .005f).Blob(.0065f, .0065f, .0045f, Gilded, 0, 0, 5); } b.At(0, y, z + .006f).Blob(.0065f, .0065f, .006f, Gilded * 1.1f, 0, 0, 6); }
            // Riemen mit zwölf Pulverladungen, Kugelbeutel und Pulverflasche
            Strap(b, o, 1, .024f, Leather * .75f, .009f); for (int i = 0; i < 7; i++) { float k = i / 6f; V3 at = P(Lerp(.092f, -.098f, k), Lerp(.578f, .432f, k), Lerp(.088f, .104f, MathF.Sin(k * 2.6f))); b.At(0, 0, 0).Limb(at, at + P(0, -.036f, .008f), .0088f, .0098f, i % 2 == 0 ? Wood * 1.1f : silk * .95f, 6); b.At(at.X, at.Y + .003f, at.Z).Blob(.008f, .006f, .008f, Gilded, 0, 0, 5); }
            On(b, o + Bones.Hips); b.At(.146f, .3f, .032f, 70, 0).Blob(.036f, .046f, .019f, Gilded * .92f, 0, 0, 10); b.At(0, 0, 0).Limb(P(.148f, .338f, .034f), P(.15f, .372f, .036f), .011f, .006f, Gilded * .8f, 7); b.At(.128f, .29f, -.062f).Blob(.03f, .036f, .026f, Leather * .8f, 3, .05f, 8);
            // Krummsäbel in der Schärpe
            var pts = new[] { P(-.128f, .392f, .055f), P(-.15f, .32f, -.005f), P(-.166f, .24f, -.068f), P(-.172f, .165f, -.128f), P(-.168f, .1f, -.176f), P(-.155f, .055f, -.205f) }; b.At(0, 0, 0); for (int i = 0; i + 1 < pts.Length; i++) b.Limb(pts[i], pts[i + 1], .0165f - .001f * i, .0155f - .001f * i, i == 0 || i == 4 ? Gilded * .85f : new Rgb(0x5A2624, Mat.Leather), 7); b.Limb(P(-.126f, .398f, .062f), P(-.118f, .442f, .1f), .0105f, .011f, Bone, 6); b.Limb(P(-.118f, .442f, .1f), P(-.12f, .452f, .122f), .0125f, .009f, Bone * .95f, 6); b.Limb(P(-.108f, .392f, .042f), P(-.146f, .404f, .08f), .0065f, .0065f, Gilded, 5);
            // Kopf mit Schnurrbart, darüber die weiße Filzmütze mit dem Löffelhalter
            On(b, o + Bones.Head); b.At(0, 0, 0).Tube(skin * .92f, 11, (P(0, .585f, -.012f), .06f, .058f), (P(0, .63f, -.01f), .046f, .049f), (P(0, .7f, -.008f), .044f, .05f)); Skull(b, 0, skin, v, hair); foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Limb(P(s * .003f, .7225f, .095f), P(s * .026f, .7135f, .0865f), .0082f, .0068f, hair, 6); b.Limb(P(s * .026f, .7135f, .0865f), P(s * .046f, .7185f, .0715f), .0068f, .0045f, hair * 1.05f, 6); b.Limb(P(s * .046f, .7185f, .0715f), P(s * .056f, .737f, .0625f), .0045f, .0015f, hair * 1.1f, 5); }
            b.Weigh = p => (o + Bones.Head, o + Bones.Chest, .55f * Step(.76f, .6f, p.Y)); b.At(0, 0, 0).Tube(Felt, 18, (P(0, .802f, -.006f), .089f, .1f), (P(0, .86f, -.007f), .09f, .1f), (P(0, .93f, -.012f), .0895f, .097f), (P(0, .99f, -.026f), .089f, .088f), (P(0, 1.03f, -.064f), .088f, .062f), (P(0, 1.022f, -.112f), .085f, .038f), (P(0, .97f, -.145f), .081f, .026f), (P(0, .88f, -.162f), .077f, .02f), (P(0, .78f, -.17f), .073f, .016f), (P(0, .69f, -.172f), .069f, .012f), (P(0, .625f, -.166f), .062f, .007f));
            On(b, o + Bones.Head); b.At(0, 0, -.006f).Lathe(20, Gilded, 1, 1.12f, (.086f, .789f), (.0935f, .791f), (.0945f, .828f), (.088f, .831f)); for (int i = 0; i < 16; i++) { float a = i * .3927f; b.At(MathF.Sin(a) * .0955f, .81f, -.006f + MathF.Cos(a) * .107f).Blob(.0055f, .0075f, .0045f, i % 2 == 0 ? new Rgb(0xA82C30, Mat.Metal) : new Rgb(0x2E7E78, Mat.Metal), 0, 0, 5); }
            b.At(0, .812f, .1035f, 0, -4).Box(.034f, .09f, .016f, Gilded, .8f); b.At(0, .902f, .1f).Blob(.017f, .021f, .01f, Gilded * 1.08f, 0, 0, 8); b.At(0, .848f, .1135f).Blob(.008f, .013f, .006f, new Rgb(0xB02A2E, Mat.Metal), 0, 0, 7); if (v == 0) { b.At(0, 0, 0).Blade(P(0, .915f, .1f), P(.004f, .985f, .108f), P(.012f, 1.05f, .08f), P(1, 0, 0), .004f, .015f, P(0, .4f, .9f), Felt); b.Blade(P(0, .915f, .1f), P(-.014f, .965f, .104f), P(-.026f, 1.01f, .08f), P(1, 0, 0), .003f, .011f, P(0, .4f, .9f), Felt * .9f); }
            On(b, o + Bones.Extra); b.Group(0, .255f, 0); Musket(b); b.Group(); On(b, o + Bones.Cape2); b.At(0, 0, 0).Limb(P(0, 0, 0), P(0, .5f, 0), .0085f, .0085f, Wood * .9f, 6); b.Limb(P(0, .478f, 0), P(0, .5f, 0), .0125f, .0125f, Gilded, 7);
        }
        /// <summary>Lange Luntenmuskete: achteckiger Lauf, Messingbänder, eingelegter Kolben, Hahn mit glimmender Lunte. Abzug im Ursprung, Mündung nach +Z.</summary>
        static void Musket(MeshData a)
        {
            var stock = new Rgb(0x7A4A2C, Mat.Planks); a.At(0, 0, 0).Tube(stock, 6, (P(0, -.026f, -.21f), .0165f, .034f), (P(0, -.019f, -.14f), .0155f, .027f), (P(0, -.007f, -.06f), .0145f, .019f), (P(0, .001f, .0f), .0155f, .0185f), (P(0, .003f, .1f), .0155f, .0175f), (P(0, .006f, .5f), .012f, .0125f)); a.At(0, -.027f, -.216f).Block(.036f, .001f, .012f, Bone, 1, 0); a.At(0, -.061f, -.213f).Box(.034f, .068f, .008f, Bone);
            a.At(0, 0, 0).Tube(Iron * .62f, 8, (P(0, .021f, -.035f), .0145f, .0145f), (P(0, .021f, .16f), .0122f, .0122f), (P(0, .021f, .54f), .0098f, .0098f), (P(0, .021f, .556f), .0135f, .0135f), (P(0, .021f, GunMuzzle), .0125f, .0125f)); a.At(0, .021f, GunMuzzle + .002f).Blob(.0072f, .0072f, .004f, Dark, 0, 0, 7); a.At(0, .036f, .52f).Box(.004f, .009f, .012f, Gilded);
            foreach (float z in new[] { .07f, .17f, .27f, .37f, .47f }) a.At(0, 0, 0).Tube(Gilded, 9, (P(0, .0125f, z), .0165f - .008f * (z - .07f), .0215f - .01f * (z - .07f)), (P(0, .0125f, z + .013f), .0165f - .008f * (z - .07f), .0215f - .01f * (z - .07f)));
            foreach (int s in new[] { -1, 1 }) { a.At(s * .0165f, -.006f, -.03f, 0, 90).Box(.004f, .075f, .022f, s > 0 ? Iron * .8f : Gilded * .85f); for (int i = 0; i < 4; i++) a.At(s * (.0158f + .0002f * i), -.012f - .0042f * i, -.085f - .03f * i).Blob(.0022f, .0065f, .0075f, Bone, 0, 0, 6); }
            // Hahn mit Lunte, Pfanne, Abzug
            a.At(0, 0, 0).Limb(P(.0205f, .004f, -.012f), P(.0205f, .034f, -.03f), .0045f, .004f, Iron * .9f, 5); a.Limb(P(.0205f, .034f, -.03f), P(.0165f, .05f, -.008f), .004f, .0035f, Iron * .9f, 5); a.At(.0155f, .046f, .003f).Blob(.0065f, .0065f, .0065f, new Rgb(0xFF7A2A, Mat.Glow), 0, 0, 6); a.At(.0175f, .018f, .02f).Box(.012f, .01f, .022f, Gilded * .9f); a.At(0, 0, 0).Limb(P(0, -.016f, -.012f), P(0, -.036f, -.004f), .0035f, .003f, Iron * .8f, 5);
            V3 L(float t) => P(.024f, .044f - .09f * MathF.Sin(t * 2.7f), -.02f - .13f * t); for (int i = 0; i < 6; i++) a.At(0, 0, 0).Limb(L(i / 6f), L((i + 1) / 6f), .0036f, .0036f, Rope * .9f, 4);
        }
    }
}
