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
        /// <summary>Axtblatt am Schaft bei z, Schneide nach -Y. type 0 = Franziska mit hochgezogener Spitze, 1 = Bartaxt, 2 = breite Dänenaxt, 3 = Holzfälleraxt.</summary>
        public static void AxeHead(MeshData b, float z, float s, Rgb iron, int type)
        {
            float len = (type == 0 ? .118f : type == 1 ? .098f : type == 3 ? .108f : .125f) * s;
            float Hi(float u) => s * (type == 0 ? .019f + .078f * MathF.Pow(u, 1.6f) : type == 1 ? .02f + .02f * u * u : type == 3 ? .021f + .022f * u * u : .017f + .072f * MathF.Pow(u, 2.3f));
            float Lo(float u) => -s * (type == 0 ? .02f - .026f * MathF.Sin(MathF.PI * MathF.Min(1, u * 1.15f)) + .012f * u * u : type == 1 ? .02f + .082f * Step(.28f, .62f, u) : type == 3 ? .021f + .040f * MathF.Pow(u, 1.7f) : .017f + .078f * MathF.Pow(u, 2.3f));
            float Thick(float u) => s * Lerp(.0165f, .0012f, MathF.Pow(u, .62f));
            V3 At(float u, float v, float side) { float bow = 1 - .13f * u * (2 * v - 1) * (2 * v - 1); return P(side * Thick(u), -u * len * bow, z + Lo(u) + (Hi(u) - Lo(u)) * v); }
            Rgb C(float u, float v) => u > .84f ? iron * 1.5f : iron * (.78f + .24f * u);
            b.At(0, 0, 0).Shell(7, 5, (u, v) => At(u, v, 1), C, true); b.Shell(7, 5, (u, v) => At(u, v, -1), C); b.Shell(7, 1, (u, w) => At(u, 1, 2 * w - 1), (u, w) => iron * .9f); b.Shell(7, 1, (u, w) => At(u, 0, 2 * w - 1), (u, w) => iron * .7f, true);
            b.At(0, 0, z - .021f * s, 0, 90).Lathe(9, iron * .8f, 1, 1.15f, (.012f * s, 0), (.0215f * s, .001f), (.0215f * s, .041f * s), (.012f * s, .042f * s)); b.At(0, 0, 0).Limb(P(0, .008f, z), P(0, .031f * s, z), .0165f * s, .0135f * s, iron * .82f, 6);
        }
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        /// <summary>Wurfaxt mit kurzem Schaft; der Griff liegt im Ursprung.</summary>
        public static void Francisca(MeshData b) { Haft(b, -.055f, .245f, .0125f, Wood * .95f); Wrap(b, -.045f, .05f, .0135f, Leather * .8f, 4); b.At(0, 0, -.058f).Blob(.0155f, .0155f, .012f, Wood * .8f, 0, 0, 7); AxeHead(b, .222f, 1.12f, Iron * 1.02f, 0); }

        static void AxeThrower(Model m, Rgb team, int v)
        {
            var wool = new Rgb(v == 0 ? 0xA8683E : v == 1 ? 0x9A8A58 : 0x7E6F5A, Mat.Wool); var gold = Gilded.As(Mat.Cloth) * .85f; var mail = Mailed * .82f; var f = new Folk(m, v + 1);
            if (v == 1) f.Gown("kette", mail, mail, Strapped).Legs(Undyed * .9f, "schuh", Strapped * .8f, wraps: Linen * .62f).Sleeves("kettenarm", mail, null, null); else f.Gown("kittelkurz", wool, gold, Strapped, null, true).Armor("lederharnisch", Waxed * (v == 0 ? .95f : .75f), Strapped, Strapped * .8f, wool).Legs(Undyed * .9f, "schuh", Strapped * .8f, wraps: Linen * .62f).Sleeves("aermel", wool, gold);
            f.Bracers(Strapped, Strapped * .7f).Cape(team, team * .55f, 1.05f, .66f).Cap("spangenhelm", Iron * 1.02f, Gilded).Head(v == 0 ? 1 : v == 1 ? 2 : 0, "haar1", v == 0 ? "bart0" : v == 1 ? "schnurrbart" : "bart1", v == 0 ? 3 : v == 1 ? 1 : 0).Buckle(Gilded, Strapped).Pouch(-112, .95f, Waxed).Knife(-88, Strapped * .7f, 1.35f);
            var b = m.Parts[0].Mesh; if (v != 1) for (int k = 0; k < 3; k++) for (int i = 0; i < 12; i++) { var p = f.Touch(i * 30 + k * 15, .405f + .042f * k, out var n); f.Stud(p, n, q => q.At(0, 0, .0006f).Blob(.0042f, .0042f, .0026f, Gilded, 0, 0, 6)); }
            f.Brooch(38, .575f, .0165f, Gilded, new Rgb(0xB02A2E, Mat.Metal));
            // Zwei Äxte stecken griffbereit im Gürtel
            foreach (int s in new[] { 1, -1 }) { var p = f.Touch(s * 36, .345f, out var n); f.Stick(Bones.Hips, p + n * .010f + P(0, s > 0 ? -.120f : -.110f, 0), P(s * .10f, 1, .02f), n + P(s * .60f, 0, .12f), Francisca, .74f); }
            f.Hold(false, a => Shield(a, 0, .05f, .035f, .165f, Paint(team), v == 1 ? 4 : 1, v == 1 ? Gilded.As(Mat.Leather) * .8f : Linen.As(Mat.Leather) * .92f));
            On(b, f.O + Bones.Extra); b.Group(0, .255f, 0); Francisca(b); b.Group();
        }

        // ------------------------------------------------------------ Berserker
        static void Berserk(Model m, Rgb team, int v)
        {
            // Zwei tragen das Bärenfell, einer das des Wolfs
            bool wolf = v == 2; var fur = new Rgb(wolf ? 0x8C8478 : v == 1 ? 0x4E3C30 : 0x72523A, Mat.Fur); var pale = Rgb.Mix(fur, new Rgb(0xC9A98A, Mat.Fur), .55f); var f = new Folk(m, v, v == 0 ? 0 : v == 1 ? 3 : 1); int hue = v == 0 ? 3 : v == 1 ? 1 : 4; var hair = Tresses[hue];
            f.Gown("fellweste", Rgb.Mix(fur, Strapped.As(Mat.Fur), .35f) * .9f, pale, Strapped * .8f).Legs(Undyed * .82f, "schuh", Strapped * .75f, cut: "pluder", wraps: fur * .95f).Bare().Bracers(Strapped * .85f, fur).Cape(fur, pale, 1.06f, .80f).Cowl("pelz", fur, null, 1.04f).Head(v == 0 ? 1 : v == 1 ? 2 : 3, "haar1", "bart2", hue);
            f.Flap(0, .345f, .165f, .060f, .072f, team, Gilded.As(Mat.Cloth) * .85f).Flap(180, .345f, .150f, .085f, .095f, team * .92f, Gilded.As(Mat.Cloth) * .8f).Hoop("nacktarm", true, .497f, .0085f, .0026f, Gilded).Hoop("nacktarm", false, .497f, .0085f, .0026f, Gilded); if (v != 1) f.Hoop("nacktarm", v == 0, .466f, .0050f, .0022f, Gilded);
            // Breite Gürtelplatte, Knochenanhänger, Messer
            var c = f.Touch(0, .353f, out _); f.At(Bones.Hips, b => { b.At(c.X, .353f, c.Z + .001f, 0, 88).Lathe(16, Gilded, 1, 1, (0, 0), (.0225f, .001f), (.0225f, .0045f), (.0165f, .0065f), (.0155f, .0045f), (.0075f, .0068f), (0, .0078f)); }).Pouch(-118, 1, Strapped).Knife(92, Strapped * .65f, 1.4f);
            f.Tufts("umhang", 90, 61, fur, .034f, .0066f, (p, n) => p.Y > .16f && n.Z < .1f).Tufts("pelz", 80, 71, fur, .030f, .0072f).Tufts("fellweste", 60, 81, Rgb.Mix(fur, Strapped.As(Mat.Fur), .35f) * .9f, .022f, .0052f, (p, n) => p.Y < .325f || p.Y > .38f);
            // Vorderläufe des Fells, über der Brust gekreuzt
            foreach (int s in new[] { -1, 1 })
            {
                var q = new V3[6]; for (int i = 0; i < 6; i++) { float k = i / 5f; q[i] = f.Touch(s * Lerp(58, -13, k), Lerp(.590f, .462f, k * k * .45f + k * .55f), out var n) + n * (s > 0 ? .010f : .004f); }
                f.At(Bones.Chest, b => { b.Tube(fur * 1.03f, 9, (q[0], .0165f, .0120f), (q[1], .0160f, .0095f), (q[2], .0140f, .0085f), (q[3], .0125f, .0080f), (q[4], .0130f, .0085f), (q[5], .0165f, .0095f)); for (int i = 0; i < 4; i++) { var e = q[5] + P((i - 1.5f) * .0068f, -.006f, .005f); b.Limb(e, e + P(-s * .001f, -.0135f, .0025f), .0028f, .0005f, Bone, 5); } });
            }
            // Zöpfe im Bart
            foreach (int s in v == 1 ? new[] { 0 } : new[] { -1, 1 }) f.Braid(P(s * .0125f, .582f, .0885f), 5, .0082f, hair, Gilded);
            f.Atop(b => BeastHead(b, fur, v, wolf));
            f.Hold(true, a => { Haft(a, -.13f, .4f, .0142f, DarkWood * 1.15f); Wrap(a, -.07f, .07f, .0155f, Leather * .8f, 6); for (int i = 0; i < 3; i++) a.At(0, 0, .2f + .03f * i, 0, 90).Lathe(7, Gilded * .9f, 1, 1, (.013f, 0), (.0165f, .001f), (.0165f, .008f), (.013f, .009f)); AxeHead(a, .36f, 1.25f, Iron * .98f, v == 1 ? 2 : 1); }, .84f);
            f.Hold(false, a => { Haft(a, -.1f, .33f, .0135f, Wood * .95f); Wrap(a, -.06f, .06f, .015f, Leather, 5); a.At(0, 0, -.105f).Blob(.017f, .017f, .013f, Iron * .8f, 0, 0, 7); AxeHead(a, .295f, 1.08f, Iron * 1.03f, v == 0 ? 2 : 1); }, .84f);
        }
        /// <summary>Tierkopf als Kapuze: Der Oberkiefer sitzt auf der Stirn, die Zähne hängen davor. Maße wie in <see cref="Folk.Atop"/>.</summary>
        static void BeastHead(MeshData b, Rgb fur, int v, bool wolf)
        {
            b.At(0, 0, 0).Hull(28, 12, (u, t) => { float a = u * MathF.PI * 2, fr = .5f + .5f * MathF.Cos(a), lo = Lerp(-1.05f, .36f, MathF.Pow(fr, 1.4f)), f = lo + (1.57f - lo) * t, c = MathF.Cos(f), n = .006f * MeshData.Hash((int)(u * 28 + .5f) % 28, (int)(t * 12 + .5f) + 80); return P(MathF.Sin(a) * (.104f + n) * c, .782f + MathF.Sin(f) * (.112f + n), MathF.Cos(a) * (.118f + n) * c - .012f); }, (u, t) => fur * (.80f + .28f * MeshData.Hash((int)(u * 28 + .5f) % 28, (int)(t * 12 + .5f) + 90)));
            float len = wolf ? .125f : .098f, wide = wolf ? .036f : .046f; b.At(0, 0, 0).Tube(fur * (wolf ? 1.15f : 1.1f), 13, (P(0, .868f, .035f), .07f, .05f), (P(0, .864f, .075f), wide * 1.32f, .040f), (P(0, .858f, .085f + len * .3f), wide * 1.02f, .032f), (P(0, .852f, .085f + len * .6f), wide * .84f, .026f), (P(0, .844f, .085f + len), wide * .66f, .022f), (P(0, .846f, .096f + len), wide * .36f, .012f)); b.At(0, .853f, .094f + len).Blob(.0185f, .0125f, .012f, new Rgb(0x2A2422, Mat.Leather), 0, 0, 9);
            foreach (int s in new[] { -1, 1 })
            {
                b.At(s * .038f, .892f, .076f).Blob(.0100f, .0085f, .0075f, new Rgb(0x2A2018, Mat.Metal), 0, 0, 8); b.At(0, 0, 0).Limb(P(s * .016f, .904f, .090f), P(s * .056f, .902f, .060f), .0105f, .0085f, fur * .82f, 6);
                if (wolf) { b.At(0, 0, 0).Limb(P(s * .058f, .900f, .004f), P(s * .074f, .985f, -.012f), .029f, .003f, fur * .86f, 7); b.Limb(P(s * .056f, .908f, .014f), P(s * .071f, .965f, .002f), .017f, .002f, fur * 1.3f, 6); } else { b.At(s * .076f, .906f, -.004f, s * 24).Blob(.030f, .032f, .013f, fur * .86f, 0, 0, 10); b.At(s * .077f, .905f, .005f, s * 24).Blob(.019f, .021f, .008f, Rgb.Mix(fur, new Rgb(0xC9A98A, Mat.Fur), .45f), 0, 0, 9); }
                b.At(0, 0, 0).Limb(P(s * wide * .56f, .836f, .075f + len), P(s * wide * .58f, .796f, .082f + len), .0068f, .0010f, Bone, 6); for (int i = 0; i < 4; i++) { float z = .09f + len * (.12f + .2f * i); b.Limb(P(s * wide * (.98f - .1f * i), .832f, z), P(s * wide * (.98f - .1f * i), .815f, z), .0045f, .0008f, Bone * .97f, 5); }
            }
            for (int i = 0; i < 44; i++) { float a = 1.02f + i * .0985f, q = MeshData.Hash(i, 75), h = .91f - .20f * MeshData.Hash(i, 76), r = .104f * MathF.Sqrt(MathF.Max(.12f, 1 - MathF.Pow((h - .782f) / .124f, 2))); b.At(0, 0, 0).Limb(P(MathF.Sin(a) * r, h, MathF.Cos(a) * r * 1.13f - .012f), P(MathF.Sin(a) * (r + .012f), h - .042f - .02f * q, MathF.Cos(a) * (r + .012f) * 1.13f - .016f), .0115f, .0015f, fur * (.72f + .45f * q), 4); }
        }

        // ------------------------------------------------------------ Janitschar
        static void Janissary(Model m, Rgb team, int v)
        {
            var silk = new Rgb(v == 0 ? 0xC49A3A : v == 1 ? 0xA83C38 : 0xD8CCAE, Mat.Cloth); var sash = new Rgb(v == 0 ? 0xA83A38 : v == 1 ? 0xD0AA4A : 0x3E7F86, Mat.Cloth); var boot = new Rgb(v == 1 ? 0xB8924A : 0x96382E, Mat.Leather); var gold = Gilded.As(Mat.Cloth) * .9f;
            var f = new Folk(m, v, v == 0 ? 1 : 2).Gown("kaftan", team, gold, sash).Legs(Linen * .97f, "stiefel", boot, boot * 1.15f, "pluder").Sleeves("aermel", silk, gold).Over("krempel", team * .97f, gold, .0045f).Cap("boerk", Felt * .96f, Gilded).Head(v == 0 ? 2 : v == 1 ? 1 : 3, beard: v == 2 ? "bart1" : "schnurrbart", hue: v == 2 ? 0 : 2);
            var b = m.Parts[0].Mesh;
            // Schärpe in Lagen, ein Ende hängt herab
            for (int i = 0; i < 4; i++) { const int N = 30; var p = new V3[N]; var n = new V3[N]; float y0 = .333f + .0118f * i, lean = i % 2 == 0 ? .0035f : -.0035f; for (int k = 0; k < N; k++) { float a = k * 12f; p[k] = f.Touch(a, y0 + lean * MathF.Sin(a * MathF.PI / 180), out n[k]) + n[k] * .0012f; } b.Group(); b.Fitted = true; b.Bone = f.O + Bones.Hips; b.Band(p, n, .0135f, .0045f, sash * (i % 2 == 0 ? 1 : .88f), true); b.Fitted = false; }
            f.Flap(-32, .342f, .205f, .030f, .036f, sash, Gilded.As(Mat.Cloth) * .9f, .008f, .012f);
            // Schnüre und Knöpfe auf der Brust
            for (int i = 0; i < 6; i++) { float y = .405f + .026f * i, w = 26 - 1.2f * i; f.Stripe(-w, y + .002f, w, y + .002f, .0050f, Gilded, .0006f, .0020f); var p = f.Touch(0, y + .002f, out var n); f.Stud(p, n, q => q.At(0, 0, .0030f).Blob(.0042f, .0042f, .0038f, Gilded * 1.1f, 0, 0, 7)); foreach (int s in new[] { -1, 1 }) { p = f.Touch(s * w, y + .002f, out n); f.Stud(p, n, q => q.At(0, 0, .0018f).Blob(.0040f, .0040f, .0028f, Gilded, 0, 0, 6)); } }
            // Riemen mit Pulverladungen, Kugelbeutel und Pulverflasche
            f.Strap(1, .0165f, Strapped * .75f, .0018f); for (int i = 0; i < 7; i++) { float a = 52 - 17.5f * i, y = (.597f + .352f) / 2 + (.597f - .352f) / 2 * MathF.Cos((a - 90) * MathF.PI / 180); var p = f.Touch(a, y - .004f, out var n) + n * .0085f; f.At(Bones.Chest, q => { q.Limb(p, p + P(0, -.026f, .001f), .0056f, .0062f, i % 2 == 0 ? Wood * 1.1f : silk.As(Mat.Planks) * .9f, 7); q.At(p.X, p.Y + .002f, p.Z).Blob(.0052f, .0040f, .0052f, Gilded, 0, 0, 6); }); }
            f.Pouch(118, .95f, Strapped * .8f); var h = f.Touch(84, .30f, out _); f.At(Bones.Hips, q => { q.At(h.X + .010f, .292f, h.Z, 84).Blob(.0205f, .0275f, .0105f, Gilded * .92f, 0, 0, 11); q.At(0, 0, 0).Limb(P(h.X + .010f, .316f, h.Z), P(h.X + .009f, .338f, h.Z), .0068f, .0038f, Gilded * .8f, 7); });
            // Krummsäbel in der Schärpe
            f.Curved(new Rgb(0x5A2624, Mat.Leather), Gilded, true);
            // Löffelhalter und Reiherfeder an der Filzmütze
            f.At(Bones.Head, q => { q.At(0, .694f, .0800f, 0, -5).Box(.0185f, .052f, .0070f, Gilded, .8f); q.At(0, .748f, .0765f).Blob(.0092f, .0115f, .0055f, Gilded * 1.08f, 0, 0, 9); q.At(0, .715f, .0845f).Blob(.0046f, .0075f, .0032f, new Rgb(0xB02A2E, Mat.Metal), 0, 0, 7); for (int i = 0; i < (v == 0 ? 3 : 1); i++) q.At(0, 0, 0).Blade(P(0, .752f, .0770f), P(.004f - .006f * i, .800f - .008f * i, .0830f), P(.010f - .014f * i, .846f - .016f * i, .0640f), P(1, 0, 0), .0018f, .0072f, P(0, .4f, .9f), Felt); });
            On(b, f.O + Bones.Extra); b.Group(0, .255f, 0); Musket(b); b.Group(); On(b, f.O + Bones.Cape2); b.At(0, 0, 0).Limb(P(0, 0, 0), P(0, .5f, 0), .0085f, .0085f, Wood * .9f, 6); b.Limb(P(0, .478f, 0), P(0, .5f, 0), .0125f, .0125f, Gilded, 7);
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
