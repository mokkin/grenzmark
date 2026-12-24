using System;
using System.Collections.Generic;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    public enum Motion { None, LegA, LegB, Arm, Wheel, Throw, ArmL, Head, Slide, Tool }
    public sealed class Part { public MeshData Mesh = new MeshData(); public V3 Pivot; public Motion Motion; }
    /// <summary>Smoke: Schornsteine; Fire: Stellen, an denen ein beschädigtes Gebäude brennt.</summary>
    public sealed class Model { public readonly List<Part> Parts = new List<Part>(); public float Height = 1; public readonly List<V3> Smoke = new List<V3>(), Fire = new List<V3>(); }

    /// <summary>Alle Figuren und Gebäude, vollständig per Code entworfen. Blickrichtung +Z, ein Feld = 1 Einheit.</summary>
    public static partial class Models
    {
        public static readonly Rgb[] PlayerColors = { new Rgb(0x17A398), new Rgb(0xE4572E), new Rgb(0x8E5BD0), new Rgb(0xF2C230), new Rgb(0x3F6FD8), new Rgb(0xE77FB3), new Rgb(0xE8E6DF), new Rgb(0x4B5320) };
        public static readonly string[] PlayerColorNames = { "Türkis", "Rost", "Violett", "Gelb", "Blau", "Rosa", "Weiß", "Oliv" };
        static readonly Rgb[] Hair = { new Rgb(0x5A3A24, Mat.Fur), new Rgb(0xB9853E, Mat.Fur), new Rgb(0x2E2620, Mat.Fur), new Rgb(0x8E4A28, Mat.Fur), new Rgb(0x9A948A, Mat.Fur) };
        static readonly Rgb[] Skins = { new Rgb(0xE0AC84, Mat.Skin), new Rgb(0xC98F66, Mat.Skin), new Rgb(0xA87350, Mat.Skin) };
        static readonly Rgb Trousers = new Rgb(0x6E6250, Mat.Cloth), Linen = new Rgb(0xECE4D0, Mat.Cloth);
        static V3 P(float x, float y, float z) => new V3(x, y, z);

        public static Model Build(Kind k, int owner, Faction faction, int variant = 0)
        {
            var team = (owner >= 0 ? PlayerColors[owner % 8] : new Rgb(0xB8B4AA)).As(Mat.Cloth);
            var m = new Model(); m.Parts.Add(new Part());
            if ((byte)k < 20) Unit(m, k, team, variant); else if (k >= Kind.Sheep) Animal(m, k, variant); else if (k >= Kind.Tree && k != Kind.Marker) Nature(m, k, variant); else House(m, k, team, (int)faction, variant);
            return m;
        }

        // ------------------------------------------------------------ Einheiten
        static void Unit(Model m, Kind k, Rgb team, int v)
        {
            var b = m.Parts[0].Mesh; var paint = team.As(Mat.Planks); var mail = Iron * .72f;
            switch (k)
            {
                case Kind.Settler:
                    Person(m, Cloth * (.9f + .1f * v), team, .8f, v, hat: 1); b.At(0, .36f, .098f, 0, 6).Box(.17f, .2f, .02f, Leather * 1.15f, .85f); b.At(.13f, .27f, -.05f).Block(.09f, .1f, .07f, Leather, 3);
Arm(m, team * .95f, v, a => { }); m.Parts.Add(new Part { Motion = Motion.Tool, Pivot = P(.155f, .57f, 0) }); m.Parts[^1].Mesh.Add(ToolOf(Job.Hoe), P(.035f, -.1f, .2f)); break;
                case Kind.Spearman:
                    Person(m, team, Leather, .9f, v, left: false); Helmet(b, .79f, Leather * .9f, 0); LeftArm(b, team * .9f, v, .1f); Shield(b, -.2f, .43f, .15f, .19f, paint); b.At(.0f, .53f, 0).Lathe(12, Leather, 1.05f, .75f, (.13f, -.06f), (.15f, 0), (.1f, .07f));
                    Arm(m, team * .9f, v, a => { a.Group(0, 0, .0f); Spear(a, -.45f, .72f); a.Group(); }); break;
                case Kind.Swordsman:
                    Person(m, mail, team, .95f, v, left: false); b.At(0, .22f, .0f).Lathe(12, team, 1, .74f, (.165f, 0), (.14f, .14f), (.128f, .2f), (.15f, .3f), (.11f, .4f)); Helmet(b, .775f, Iron, 1); Crest(b, .9f, team); LeftArm(b, mail, v, .1f);
                    foreach (int s in new[] { -1, 1 }) b.At(s * .165f, .585f, .01f).Blob(.065f, .05f, .065f, Iron, 2, 0, 9);
                    KiteShield(b, -.2f, .4f, .16f, paint); Arm(m, mail, v, Sword); break;
                case Kind.Archer:
                    Person(m, team * .92f, Leather, .85f, v); Hood(b, .74f, team * .72f); Quiver(b, .06f, .4f, -.13f, team); Arm(m, team * .85f, v, a => Bow(a, 0, .02f, .04f, .33f, Wood)); break;
                case Kind.Scout:
                    Horse(m, new Rgb(0xB08A5E, Mat.Fur), new Rgb(0x4A3526, Mat.Fur), team, false); Rider(b, team, Leather, v); b.At(0, 1.2f, -.02f).Lathe(10, Leather, 1, 1, (.17f, 0), (.165f, .015f), (.1f, .03f), (.08f, .1f), (0, .12f)); b.At(0, 1.06f, -.1f).Lathe(9, team * .8f, 1, .6f, (.17f, -.4f), (.15f, -.1f), (.09f, .02f));
                    b.At(0, 0, 0).Limb(P(.2f, .62f, -.1f), P(.2f, 1.72f, -.16f), .015f, .013f, Wood, 6); b.FlagCloth(P(.21f, 1.55f, -.15f), .38f, .24f, team, Linen); BothArms(b, team * .9f, v); m.Height = 1.5f; break;
                case Kind.Rider:
                    Horse(m, new Rgb(0x6A4A38, Mat.Fur), new Rgb(0x241C18, Mat.Fur), team, true); Rider(b, mail, team, v); Helmet(b, 1.195f, Iron, 1); Crest(b, 1.32f, team); LeftArm(b, mail, v, .52f); Shield(b, -.22f, .87f, .16f, .15f, paint);
                    foreach (int s in new[] { -1, 1 }) b.At(s * .165f, 1.0f, .01f).Blob(.06f, .05f, .06f, Iron, 2, 0, 9);
                    Tool(m, P(.2f, .92f, .05f), a => { ArmShape(a, mail, v, P(-.03f, .06f, 0), P(0, -.05f, .16f)); a.Limb(P(0, -.12f, -.45f), P(0, .16f, .95f), .02f, .016f, Wood, 7); a.Limb(P(0, .16f, .95f), P(0, .2f, 1.16f), .035f, .002f, Iron, 5); a.Limb(P(0, -.05f, .02f), P(0, -.03f, .09f), .03f, .045f, Iron * .8f, 8); a.FlagCloth(P(0, .1f, .78f), .22f, .12f, team, Linen); }); m.Height = 1.5f; break;
                case Kind.Catapult: Catapult(m, b, team); break;
                case Kind.Healer:
                    Person(m, Linen, team, .85f, v); b.At(0, .05f, 0).Lathe(14, Linen, 1, .8f, (.19f, 0), (.165f, .1f), (.145f, .25f), (.13f, .32f)); b.At(0, .06f, 0).Lathe(14, team, 1, .8f, (.188f, .0f), (.193f, .01f), (.185f, .04f), (.17f, .04f)); Hood(b, .74f, Linen * .93f);
                    b.At(0, 0, 0).Beam(P(-.1f, .62f, .08f), P(.13f, .34f, .1f), .03f, .012f, Leather); b.At(.16f, .26f, .03f).Block(.12f, .12f, .09f, Leather, 4); b.At(.16f, .31f, .078f).Blob(.03f, .03f, .012f, new Rgb(0x78B04E), 1, 0, 6);
                    Arm(m, Linen, v, a => { a.Limb(P(0, -.44f, 0), P(0, .5f, 0), .017f, .02f, Wood, 6); for (int i = 0; i < 7; i++) { float q = i * .9f; a.At(MathF.Cos(q) * .05f, .5f + .035f * (i % 3), MathF.Sin(q) * .05f, i * 50, 30).Blob(.022f, .05f, .012f, new Rgb(0x6FAE4E, Mat.Grass), i, .1f, 6); } a.At(0, .56f, 0).Blob(.035f, .035f, .035f, Brass, 1, 0, 7); a.At(0, 0, 0); }); break;
                case Kind.Ram: Ram(m, b, team); break;
                case Kind.Thresher:
                    Person(m, Cloth * .9f, team, .9f, v, hat: 2); b.At(0, .47f, 0).Lathe(12, team, 1.04f, .74f, (.125f, -.09f), (.13f, -.06f), (.135f, -.02f), (.125f, 0)); b.At(0, 0, 0).Beam(P(-.12f, .62f, .06f), P(.1f, .38f, .11f), .05f, .015f, team);
                    Arm(m, Cloth, v, a => { a.Limb(P(0, -.18f, -.12f), P(0, .56f, .2f), .018f, .016f, Wood, 6); for (int i = 0; i < 3; i++) a.Limb(P(0, .57f + i * .005f, .2f + i * .025f), P(0, .575f, .22f + i * .025f), .012f, .012f, Iron, 5); a.Limb(P(0, .56f, .28f), P(0, .38f, .58f), .03f, .034f, DarkWood, 7); foreach (float q in new[] { .3f, .8f }) a.Limb(P(0, .56f - .18f * q, .28f + .3f * q), P(0, .555f - .18f * q, .295f + .3f * q), .039f, .039f, Iron, 7); }); break;
                case Kind.Hammerer:
                    Person(m, Iron * .62f, team, .95f, v, beard: true); b.At(0, .55f, 0).Lathe(12, Iron, 1.1f, .85f, (.13f, -.16f), (.15f, -.04f), (.15f, .02f), (.1f, .09f)); b.At(0, .22f, 0).Lathe(12, team, 1, .76f, (.17f, 0), (.142f, .13f), (.13f, .17f)); Helmet(b, .785f, Iron * .9f, 2);
                    foreach (int s in new[] { -1, 1 }) b.At(s * .18f, .585f, 0).Blob(.085f, .06f, .08f, Iron * .95f, 2, 0, 10);
                    Arm(m, Iron * .7f, v, a => { a.Limb(P(0, -.22f, -.1f), P(0, .52f, .14f), .02f, .02f, DarkWood, 7); a.At(0, .46f, .13f, 0, 18).Block(.13f, .15f, .3f, Iron * .72f, 8, .02f); a.At(0, .455f, .13f, 0, 18).Box(.14f, .16f, .05f, Brass * .85f); a.At(0, 0, 0); }); break;
                case Kind.HorseArcher:
                    Horse(m, new Rgb(0xCDB48C, Mat.Fur), new Rgb(0x6A5238, Mat.Fur), team, false); Rider(b, team, Leather, v); b.At(0, 1.2f, 0).Lathe(12, new Rgb(0x8A6444, Mat.Fur), 1, 1, (.115f, -.05f), (.15f, -.02f), (.15f, .05f), (.11f, .06f)); b.At(0, 1.24f, 0).Cone(.11f, .02f, .13f, 9, team); Quiver(b, -.17f, .62f, -.12f, team);
                    Tool(m, P(.17f, .98f, .02f), a => { ArmShape(a, team * .9f, v, P(0, 0, 0), P(.02f, -.03f, .24f)); Bow(a, .02f, -.02f, .24f, .27f, DarkWood * 1.2f); }); LeftArm(b, team * .9f, v, .5f); m.Height = 1.5f; break;
                case Kind.Harpooner:
                    Person(m, new Rgb(0x5F7F8E, Mat.Cloth), team, .9f, v, beard: v == 1); Hood(b, .745f, new Rgb(0x3E5F6C, Mat.Leather)); b.At(0, .46f, .0f).Lathe(12, team, 1.03f, .74f, (.13f, -.02f), (.135f, 0), (.147f, .07f), (.142f, .09f));
                    for (int i = 0; i < 2; i++) { b.At(0, 0, 0).Limb(P(-.1f + i * .1f, .22f, -.14f), P(-.06f + i * .1f, 1.02f, -.2f), .013f, .012f, Wood, 5); b.Limb(P(-.06f + i * .1f, 1.02f, -.2f), P(-.055f + i * .1f, 1.14f, -.21f), .026f, .002f, Iron, 4); }
                    b.At(-.14f, .33f, .04f, 0, 90).Lathe(10, Rope, 1, 1, (.04f, 0), (.065f, .01f), (.065f, .04f), (.04f, .05f));
                    Arm(m, new Rgb(0x5F7F8E, Mat.Cloth), v, a => { a.Limb(P(0, .0f, -.4f), P(0, .1f, .5f), .016f, .014f, Wood, 6); a.Limb(P(0, .1f, .5f), P(0, .125f, .7f), .034f, .002f, Iron, 5); a.Limb(P(0, .11f, .58f), P(0, .2f, .5f), .014f, .002f, Iron, 4); a.Limb(P(0, .11f, .58f), P(0, .03f, .49f), .014f, .002f, Iron, 4); }); break;
                case Kind.SunRider:
                    var gold = new Rgb(0xE2B94E, Mat.Metal); Horse(m, new Rgb(0xEDE6D6, Mat.Fur), new Rgb(0xD9C08A, Mat.Fur), team, true); Rider(b, gold * .92f, team, v); Helmet(b, 1.195f, gold, 1); b.At(0, 1.4f, -.02f, 0, 90).Lathe(16, gold * 1.1f, 1, 1, (0, -.015f), (.11f, -.012f), (.11f, .012f), (0, .02f));
                    for (int i = 0; i < 9; i++) { float a = (i - 4) * .42f; b.At(0, 0, 0).Limb(P(MathF.Sin(a) * .11f, 1.4f + MathF.Cos(a) * .11f, -.02f), P(MathF.Sin(a) * .18f, 1.4f + MathF.Cos(a) * .18f, -.02f), .014f, .002f, gold, 4); }
                    LeftArm(b, gold * .85f, v, .52f); Shield(b, -.23f, .86f, .15f, .2f, paint); Tool(m, P(.2f, .95f, .05f), a => { ArmShape(a, gold * .85f, v, P(-.02f, .02f, 0), P(0, -.06f, .18f)); a.Limb(P(0, -.18f, .12f), P(0, .32f, .32f), .018f, .018f, Wood, 6); a.At(0, .38f, .345f).Blob(.065f, .075f, .065f, Iron, 2, 0, 9); for (int i = 0; i < 6; i++) { float q = i * 1.047f; a.At(0, 0, 0).Limb(P(MathF.Cos(q) * .05f, .38f, .345f + MathF.Sin(q) * .05f), P(MathF.Cos(q) * .1f, .39f, .345f + MathF.Sin(q) * .1f), .016f, .002f, Iron, 4); } }); m.Height = 1.6f; break;
                case Kind.Stalker:
                    var moss = new Rgb(0x64803F, Mat.Cloth); Person(m, moss, team, .85f, v); Hood(b, .74f, moss * .78f); b.At(0, .2f, -.03f).Lathe(12, moss * .7f, 1.05f, .85f, (.2f, 0), (.17f, .2f), (.15f, .36f), (.09f, .44f)); for (int i = 0; i < 9; i++) { float a = 1.8f + i * .35f; b.At(MathF.Cos(a) * .18f, .24f + .035f * (i * 5 % 9), -.03f - MathF.Abs(MathF.Sin(a)) * .15f, i * 40, 40).Blob(.03f, .012f, .045f, new Rgb(0x7FA048, Mat.Grass), i, .1f, 6); }
                    b.At(0, 0, 0).Beam(P(-.1f, .62f, .07f), P(.1f, .4f, .105f), .035f, .015f, team);
                    Arm(m, moss, v, CrossbowShape); break;
case Kind.Crossbow:
                    Person(m, mail, team, .92f, v); b.At(0, .22f, 0).Lathe(12, team, 1, .74f, (.165f, 0), (.14f, .14f), (.128f, .2f), (.15f, .3f), (.13f, .385f)); b.At(0, .56f, 0).Lathe(13, Leather * .85f, 1.05f, .85f, (.155f, -.05f), (.15f, 0), (.1f, .07f));
                    // Eisenhut mit breiter Krempe, Setzschild auf dem Rücken
                    b.At(0, .79f, -.004f).Lathe(16, Iron, 1, 1.04f, (.1f, -.03f), (.165f, -.045f), (.168f, -.035f), (.11f, .0f), (.098f, .04f), (.06f, .085f), (0, .1f)); b.At(0, .79f, -.004f).Lathe(14, team, 1, 1.04f, (.1f, .0f), (.113f, .002f), (.108f, .022f), (.095f, .024f)); b.At(0, 0, 0); foreach (int q in new[] { -1, 1 }) b.Beam(P(q * .09f, .76f, .02f), P(q * .04f, .655f, .06f), .012f, .008f, Leather);
                    for (int i = 0; i < 5; i++) { float x = (i - 2) * .066f, dz = -.018f * MathF.Abs(i - 2); b.At(x, .2f + .012f * MathF.Abs(i - 2), -.155f - dz).Box(.064f, .47f - .03f * MathF.Abs(i - 2), .022f, i == 2 ? Linen.As(Mat.Planks) : paint); } b.At(0, .43f, -.172f).Blob(.03f, .03f, .015f, Brass, 1, 0, 8); foreach (float y in new[] { .25f, .6f }) b.At(0, y, -.17f).Box(.3f, .022f, .012f, Iron * .7f); Quiver(b, .13f, .3f, -.02f, team);
                    Arm(m, mail, v, CrossbowShape); break;
                case Kind.Lancer:
                    Horse(m, new Rgb(0x4E3C34, Mat.Fur), new Rgb(0x1E1816, Mat.Fur), team, true); Rider(b, Iron, team, v);
                    // Rossharnisch: Schabracke bis zu den Knien, Kopf- und Halsschutz
                    b.At(0, .33f, 0).Lathe(18, team, 1, 1.95f, (.222f, 0), (.212f, .1f), (.19f, .22f), (.15f, .33f), (.07f, .37f)); b.At(0, .325f, 0).Lathe(18, Linen, 1, 1.94f, (.216f, 0), (.229f, .004f), (.226f, .035f), (.21f, .037f)); for (int i = 0; i < 18; i++) { float a = i * .349f, c = MathF.Cos(a), q = MathF.Sin(a); b.At(0, 0, 0).Triangle(P(c * .224f - q * .036f, .33f, q * .435f + c * .07f), P(c * .224f + q * .036f, .33f, q * .435f - c * .07f), P(c * .222f, .27f, q * .43f), P(0, .33f, 0), team * .9f); }
                    for (int i = 0; i < 5; i++) { float t = i / 4f; b.At(0, .69f + .22f * t, .315f + .155f * t, 0, 40).Lathe(10, Iron * (.95f - .04f * (i % 2)), 1, 1.15f, (.112f - .03f * t, -.035f), (.118f - .03f * t, -.03f), (.11f - .03f * t, .03f)); } b.At(0, 0, 0).Limb(P(0, .95f, .5f), P(0, .84f, .67f), .08f, .052f, Iron, 9); b.Limb(P(0, .965f, .56f), P(0, 1.03f, .66f), .014f, .002f, Brass, 6); foreach (int q in new[] { -1, 1 }) b.At(q * .066f, .905f, .565f).Blob(.014f, .012f, .018f, Dark, 0, 0, 6);
                    // Geschlossener Helm mit Federbusch
                    b.At(0, 1.165f, 0).Lathe(14, Iron * 1.05f, 1, 1.06f, (.075f, -.11f), (.1f, -.08f), (.112f, .0f), (.108f, .06f), (.075f, .12f), (0, .15f)); b.At(0, 1.17f, .105f).Box(.15f, .014f, .03f, Dark); for (int i = 0; i < 6; i++) b.At(-.035f + .035f * (i % 3), 1.11f + .025f * (i / 3), .112f).Blob(.006f, .006f, .006f, Dark, 0, 0, 5); b.At(0, 1.13f, .105f, 0, 8).Box(.02f, .13f, .03f, Brass);
                    for (int i = 0; i < 7; i++) { float t = i / 6f; b.At(0, 0, 0).Limb(P(0, 1.31f + .07f * MathF.Sin(t * 2.4f), -.02f - .2f * t), P(0, 1.33f + .07f * MathF.Sin(t * 2.4f + .4f) - .05f * t, -.05f - .22f * t), .034f - .012f * t, .02f - .01f * t, Rgb.Mix(team, Linen, i % 2 * .6f).As(Mat.Fur), 6); }
                    foreach (int s in new[] { -1, 1 }) { b.At(s * .17f, 1.0f, .01f).Blob(.08f, .062f, .078f, Iron * 1.05f, 2, 0, 11); b.At(s * .205f, .985f, .01f).Blob(.035f, .035f, .035f, Brass, 0, 0, 7); b.At(0, 0, 0).Limb(P(s * .185f, .6f, .14f), P(s * .19f, .4f, .06f), .055f, .045f, Iron, 8); b.At(s * .185f, .6f, .16f).Blob(.045f, .045f, .035f, Iron * 1.05f, 0, 0, 8); }
                    LeftArm(b, Iron, v, .52f); KiteShield(b, -.235f, .82f, .15f, paint);
                    Tool(m, P(.21f, .92f, .05f), a => { ArmShape(a, Iron, v, P(-.03f, .06f, 0), P(0, -.05f, .16f)); a.Limb(P(0, -.13f, -.5f), P(0, -.05f, .1f), .026f, .034f, paint, 8); a.At(0, -.045f, .13f, 0, 82).Cone(.075f, .02f, .09f, 11, Iron); a.At(0, 0, 0); for (int i = 0; i < 6; i++) { float t = i / 6f, t2 = (i + 1) / 6f; V3 p = P(0, -.04f, .17f), q = P(0, .16f, 1.25f); a.Limb(V3.Mix(p, q, t), V3.Mix(p, q, t2), .026f - .010f * t, .026f - .010f * t2, i % 2 == 0 ? paint : Linen.As(Mat.Planks), 8); } a.Limb(P(0, .16f, 1.25f), P(0, .195f, 1.45f), .032f, .002f, Iron * 1.1f, 6); a.FlagCloth(P(0, .1f, 1.02f), .3f, .16f, team, Linen); }); m.Height = 1.6f; break;
                case Kind.BoltThrower: BoltThrower(m, b, team); break;
                case Kind.Cannon: Cannon(m, b, team); break;
            }
        }
        /// <summary>Rumpf, Kopf, linker Arm und Beine. hat: 0 Haare, 1 Mütze, 2 Strohhut.</summary>
        static void Person(Model m, Rgb tunic, Rgb trim, float height, int v, int hat = 0, bool left = true, bool beard = false)
        {
            var b = m.Parts[0].Mesh; Torso(b, 0, tunic, trim); Head(b, 0, v, hat, trim, beard || v == 2);
            foreach (int i in new[] { 0, 1 })
            {
                float s = i == 0 ? -1 : 1; var l = new Part { Motion = i == 0 ? Motion.LegA : Motion.LegB, Pivot = P(s * .065f, .3f, 0) }; var a = l.Mesh;
                a.Limb(P(0, 0, 0), P(0, -.14f, .012f), .058f, .046f, Trousers, 8); a.Limb(P(0, -.13f, .012f), P(0, -.27f, 0), .046f, .036f, Leather * .85f, 8); a.At(0, -.15f, .01f).Lathe(8, Leather, 1, 1, (.045f, 0), (.056f, .01f), (.054f, .035f), (.045f, .04f)); a.At(0, -.3f, .025f).Block(.075f, .055f, .145f, Leather * .75f, 3, .03f); m.Parts.Add(l);
            }
            if (left) { var l = new Part { Motion = Motion.ArmL, Pivot = P(-.155f, .57f, 0) }; ArmShape(l.Mesh, tunic * .95f, v, P(0, 0, 0), P(-.03f, -.25f, .05f)); m.Parts.Add(l); }
            m.Height = height;
        }
        static void Torso(MeshData b, float y, Rgb tunic, Rgb trim)
        {
            b.At(0, y, 0).Lathe(14, tunic, 1, .7f, (.0f, .23f), (.155f, .2f), (.142f, .3f), (.125f, .37f), (.128f, .42f), (.148f, .51f), (.152f, .565f), (.12f, .615f), (.055f, .645f));
            b.At(0, y, 0).Lathe(14, trim, 1, .7f, (.156f, .198f), (.166f, .2f), (.16f, .235f), (.15f, .236f)); b.At(0, y, 0).Lathe(14, Leather * .8f, 1, .74f, (.12f, .352f), (.146f, .357f), (.142f, .397f), (.12f, .402f)); b.At(0, y + .36f, .104f).Box(.045f, .036f, .015f, Brass);
            b.At(0, y, 0).Lathe(10, trim, 1, .8f, (.05f, .625f), (.082f, .62f), (.078f, .65f), (.05f, .66f));
        }
        static void Head(MeshData b, float y, int v, int hat, Rgb trim, bool beard)
        {
            var skin = Skins[(v * 5 + 1) % 3]; var hair = Hair[(v * 3 + (int)(trim.R * 7)) % 5]; b.At(0, 0, 0).Limb(P(0, y + .61f, 0), P(0, y + .68f, .005f), .045f, .045f, skin, 8);
            b.At(0, y + .745f, .005f).Blob(.088f, .102f, .092f, skin, 0, 0, 12); b.At(0, y + .738f, .098f, 0, 20).Blob(.014f, .024f, .018f, skin * .95f, 0, 0, 6);
            foreach (int s in new[] { -1, 1 }) { b.At(s * .034f, y + .757f, .085f).Blob(.013f, .012f, .01f, new Rgb(0xF4F0E8), 0, 0, 6); b.At(s * .034f, y + .757f, .0935f).Blob(.007f, .008f, .005f, Dark, 0, 0, 5); b.At(s * .034f, y + .776f, .09f).Box(.03f, .008f, .012f, hair * .8f); b.At(s * .088f, y + .745f, 0).Blob(.014f, .026f, .018f, skin * .95f, 0, 0, 6); }
            if (beard) { b.At(0, y + .69f, .052f).Blob(.066f, .058f, .05f, hair, v + 3, .06f, 9); b.At(0, y + .715f, .095f).Box(.055f, .014f, .014f, hair * .9f); } else b.At(0, y + .707f, .088f).Box(.03f, .006f, .008f, new Rgb(0xA0584A));
            b.At(0, y + .775f, -.018f).Blob(.096f, .085f, .092f, hair, v, .05f, 11);
            if (hat == 1) { b.At(0, y + .78f, -.008f).Lathe(12, trim, 1, 1, (.09f, -.005f), (.108f, .0f), (.106f, .03f), (.095f, .035f), (.085f, .07f), (.05f, .095f), (0, .1f)); }
            if (hat == 2) { b.At(0, y + .795f, -.005f, 0, -5).Lathe(16, Straw, 1, 1, (0, -.004f), (.215f, -.02f), (.215f, -.008f), (.1f, .008f), (.09f, .06f), (.05f, .08f), (0, .083f)); b.At(0, y + .803f, -.005f, 0, -5).Lathe(14, trim, 1, 1, (.09f, 0), (.103f, 0), (.1f, .028f), (.085f, .028f)); }
            b.At(0, 0, 0);
        }
        /// <summary>Arm mit Ärmel, Unterarm und Hand.</summary>
        static void ArmShape(MeshData a, Rgb sleeve, int v, V3 shoulder, V3 hand)
        {
            var skin = Skins[(v * 5 + 1) % 3]; var mid = V3.Mix(shoulder, hand, .5f) + P(shoulder.X >= 0 && hand.X >= shoulder.X ? .015f : -.015f, -.035f, -.03f);
            a.At(0, 0, 0).Limb(shoulder, mid, .05f, .04f, sleeve, 8); a.Limb(mid, V3.Mix(mid, hand, .45f), .041f, .038f, sleeve * .92f, 8); a.Limb(V3.Mix(mid, hand, .4f), hand, .03f, .024f, skin, 7); a.At(hand.X, hand.Y, hand.Z).Blob(.032f, .034f, .036f, skin, 1, .06f, 8); a.At(0, 0, 0);
        }
        static void LeftArm(MeshData b, Rgb sleeve, int v, float y) => ArmShape(b, sleeve, v, P(-.15f, .46f + y, 0), P(-.2f, .3f + y, .12f));
        static void BothArms(MeshData b, Rgb sleeve, int v) { ArmShape(b, sleeve, v, P(-.15f, .98f, 0), P(-.07f, .83f, .2f)); ArmShape(b, sleeve, v, P(.15f, .98f, 0), P(.08f, .83f, .2f)); }
        /// <summary>Rechter Arm mit Werkzeug; Ursprung des Werkzeugs ist die Hand.</summary>
        static void Arm(Model m, Rgb sleeve, int v, Action<MeshData> tool)
        {
            var p = new Part { Motion = Motion.Arm, Pivot = P(.155f, .57f, 0) }; var hand = P(.035f, -.1f, .2f); ArmShape(p.Mesh, sleeve, v, P(0, 0, 0), hand); var t = new MeshData(); tool(t); p.Mesh.Add(t, hand); m.Parts.Add(p);
        }
        static void Tool(Model m, V3 pivot, Action<MeshData> a) { var p = new Part { Motion = Motion.Arm, Pivot = pivot }; a(p.Mesh); m.Parts.Add(p); }

        static void Helmet(MeshData b, float y, Rgb c, int type)
        {
            b.At(0, y, -.004f).Lathe(14, c, 1, 1.04f, (.098f, -.045f), (.108f, -.04f), (.108f, -.01f), (.1f, .035f), (.075f, .08f), (.03f, type == 0 ? .115f : .125f), (0, type == 0 ? .12f : .15f)); b.At(0, y, -.004f).Lathe(14, c * .75f, 1, 1.04f, (.1f, -.05f), (.116f, -.046f), (.116f, -.018f), (.1f, -.014f));
            if (type >= 1) { b.At(0, y - .1f, .1f).Box(.02f, .1f, .018f, c * .85f); foreach (int s in new[] { -1, 1 }) b.At(s * .092f, y - .125f, .025f).Box(.016f, .11f, .07f, c * .9f, .85f); }
            if (type == 2) foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Limb(P(s * .1f, y + .02f, 0), P(s * .16f, y + .1f, 0), .022f, .003f, Linen, 6); b.At(0, 0, 0);
        }
        static void Crest(MeshData b, float y, Rgb c) { for (int i = 0; i < 6; i++) { float a = (i - 2.2f) * .36f; b.At(0, y - .075f + MathF.Cos(a) * .09f, -.004f - MathF.Sin(a) * .11f, 0, -a * 57).Box(.022f, .06f, .05f, c.As(Mat.Fur), .8f); } b.At(0, 0, 0); }
        static void Hood(MeshData b, float y, Rgb c) { b.At(0, y, -.018f).Lathe(13, c, 1, 1, (.1f, -.1f), (.118f, -.03f), (.113f, .04f), (.08f, .1f), (.03f, .125f), (0, .13f)); b.At(0, y + .02f, -.11f, 0, -115).Cone(.055f, .005f, .1f, 8, c); b.At(0, y - .125f, 0).Lathe(13, c, 1, .85f, (.175f, -.035f), (.15f, 0), (.1f, .035f)); b.At(0, y - .005f, .062f).Blob(.07f, .082f, .05f, Skins[1], 0, 0, 10); foreach (int s in new[] { -1, 1 }) b.At(s * .028f, y + .012f, .108f).Blob(.009f, .01f, .006f, Dark, 0, 0, 5); b.At(0, y - .008f, .113f).Blob(.012f, .02f, .014f, Skins[1] * .95f, 0, 0, 6); b.At(0, 0, 0); }
        static void Quiver(MeshData b, float x, float y, float z, Rgb team) { b.At(0, 0, 0).Limb(P(x + .06f, y - .06f, z), P(x - .05f, y + .22f, z - .01f), .042f, .05f, Leather, 9); b.Limb(P(x - .035f, y + .185f, z - .01f), P(x - .045f, y + .21f, z - .01f), .055f, .055f, team, 9); for (int i = 0; i < 5; i++) { float a = i * 1.3f; V3 o = P(MathF.Cos(a) * .024f, 0, MathF.Sin(a) * .024f); b.Limb(P(x - .05f, y + .22f, z - .01f) + o, P(x - .08f, y + .33f, z - .012f) + o * 1.3f, .006f, .006f, Wood, 4); b.Beam(P(x - .07f, y + .28f, z - .012f) + o * 1.2f, P(x - .087f, y + .35f, z - .012f) + o * 1.3f, .022f, .006f, Linen); } }
        static void KiteShield(MeshData b, float x, float y, float z, Rgb c)
        {
            var pts = new[] { (0f, -.24f), (.1f, -.08f), (.15f, .1f), (.12f, .19f), (0f, .22f), (-.12f, .19f), (-.15f, .1f), (-.1f, -.08f) }; V3 mid = P(x, y + .03f, z + .035f); b.At(0, 0, 0);
            for (int i = 0; i < pts.Length; i++) { var (a0, a1) = pts[i]; var (c0, c1) = pts[(i + 1) % pts.Length]; V3 p = P(x + a0, y + a1, z), q = P(x + c0, y + c1, z); b.Triangle(p, q, mid, P(x, y, z - .1f), c); b.Triangle(p, q, P(x, y, z - .012f), P(x, y, z + .1f), DarkWood); b.Limb(p, q, .013f, .013f, Iron * .85f, 5); }
            b.Beam(P(x, y - .2f, z + .02f), P(x, y + .2f, z + .025f), .03f, .02f, Linen); b.Beam(P(x - .12f, y + .08f, z + .018f), P(x + .12f, y + .08f, z + .018f), .03f, .035f, Linen); b.At(x, y + .08f, z + .045f).Blob(.035f, .035f, .025f, Brass, 1, 0, 8); b.At(0, 0, 0);
        }
        static void Sword(MeshData a) { a.Limb(P(0, -.06f, -.04f), P(0, .04f, .03f), .015f, .015f, Leather, 6); a.At(0, -.075f, -.05f).Blob(.022f, .022f, .022f, Brass, 1, 0, 7); a.At(0, 0, 0).Beam(P(-.07f, .045f, .035f), P(.07f, .045f, .035f), .025f, .025f, Brass); a.Group(0, .045f, .035f); a.At(0, 0, 0, 0, 36).Lathe(4, Iron * 1.2f, 1, .3f, (.026f, 0), (.03f, .02f), (.024f, .4f), (0, .5f)); a.Group(); }

        static void Horse(Model m, Rgb c, Rgb mane, Rgb team, bool armor)
        {
            var b = m.Parts[0].Mesh;
            b.At(0, .555f, 0).Blob(.145f, .155f, .34f, c, 0, 0, 14); b.At(0, .575f, .24f).Blob(.135f, .165f, .16f, c, 0, 0, 12); b.At(0, .585f, -.24f).Blob(.15f, .165f, .18f, c, 0, 0, 12); b.At(0, 0, 0);
            b.Limb(P(0, .62f, .28f), P(0, .8f, .43f), .12f, .085f, c, 10); b.Limb(P(0, .78f, .41f), P(0, .93f, .5f), .087f, .07f, c, 10); b.Limb(P(0, .93f, .49f), P(0, .82f, .68f), .075f, .046f, c, 10); b.At(0, .81f, .69f).Blob(.045f, .042f, .05f, c * .8f, 0, 0, 8);
            foreach (int s in new[] { -1, 1 }) { b.At(s * .035f, .97f, .48f, s * 15, -10).Cone(.026f, .003f, .085f, 6, c); b.At(s * .058f, .905f, .56f).Blob(.012f, .014f, .014f, Dark, 0, 0, 6); b.At(s * .026f, .815f, .73f).Blob(.008f, .008f, .008f, Dark, 0, 0, 5); }
            for (int i = 0; i < 9; i++) { float t = i / 8f; b.At(.01f * (i % 2 * 2 - 1), .7f + .27f * t, .245f + .21f * t, 0, 35).Block(.035f, .1f, .085f, mane, i, .15f); } b.At(0, .975f, .55f, 0, 125).Cone(.03f, .008f, .11f, 6, mane);
            b.At(0, 0, 0).Limb(P(0, .66f, -.38f), P(0, .6f, -.48f), .035f, .05f, mane, 7); b.Limb(P(0, .6f, -.48f), P(0, .27f, -.52f), .055f, .015f, mane, 7);
            // Zaumzeug, Decke, Sattel
            foreach (int s in new[] { -1, 1 }) { b.Beam(P(s * .06f, .96f, .47f), P(s * .055f, .85f, .63f), .014f, .014f, Leather * .7f); b.Beam(P(s * .055f, .85f, .63f), P(s * .06f, .84f, .2f), .012f, .012f, Leather * .7f); } b.Limb(P(0, .872f, .6f), P(0, .862f, .612f), .064f, .062f, Leather * .7f, 8);
            b.At(0, .53f, -.02f).Lathe(14, team, 1, 1.35f, (.175f, -.12f), (.172f, 0), (.14f, .12f), (.07f, .175f), (0, .185f)); b.At(0, .53f, -.02f).Lathe(14, Rgb.Mix(team, Linen, .7f), 1, 1.35f, (.17f, -.125f), (.182f, -.122f), (.18f, -.09f), (.165f, -.088f));
            b.At(0, .69f, -.01f).Blob(.095f, .04f, .15f, Leather, 0, 0, 10); b.At(0, .71f, .12f).Blob(.05f, .05f, .03f, Leather * .85f, 0, 0, 8); b.At(0, .71f, -.14f).Blob(.08f, .06f, .03f, Leather * .85f, 0, 0, 8);
            if (armor) { b.At(0, .55f, .29f).Blob(.15f, .15f, .13f, Iron * .85f, 0, 0, 12); b.At(0, .9f, .6f, 0, 30).Box(.07f, .05f, .13f, Iron * .9f, .8f); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) b.At(s * .145f, .5f - .03f * i, .1f - .12f * i).Blob(.02f, .045f, .045f, Brass * .9f, 0, 0, 7); }
            b.At(0, 0, 0); int k = 0;
            foreach (var (x, z) in new[] { (-.075f, .27f), (.075f, .27f), (.08f, -.27f), (-.08f, -.27f) })
            {
                var l = new Part { Motion = k++ % 2 == 0 ? Motion.LegA : Motion.LegB, Pivot = P(x, .47f, z) }; float bend = z < 0 ? -.035f : .012f; var a = l.Mesh;
                a.Limb(P(0, .06f, 0), P(0, -.18f, -bend * .4f), .07f, .04f, c, 8); a.Limb(P(0, -.17f, -bend * .4f), P(0, -.4f, bend), .036f, .027f, c * .85f, 7); a.At(0, -.4f, bend).Lathe(8, mane, 1, 1, (.026f, .06f), (.042f, .02f), (.03f, 0)); a.At(0, -.47f, bend + .008f).Cone(.047f, .034f, .07f, 9, Dark); a.At(0, 0, 0); m.Parts.Add(l);
            }
        }
        static void Rider(MeshData b, Rgb tunic, Rgb trim, int v)
        {
            Torso(b, .42f, tunic, trim); Head(b, .42f, v, 0, trim, v == 2);
            foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Limb(P(s * .07f, .7f, .02f), P(s * .185f, .6f, .13f), .065f, .052f, Trousers, 8); b.Limb(P(s * .185f, .6f, .13f), P(s * .185f, .38f, .05f), .048f, .038f, Leather * .85f, 8); b.At(s * .185f, .335f, .08f).Block(.07f, .055f, .14f, Leather * .75f, 3, .03f); b.At(s * .185f, .32f, .08f).Box(.09f, .015f, .05f, Iron * .7f); }
            b.At(0, 0, 0);
        }
        static void Catapult(Model m, MeshData b, Rgb team)
        {
            foreach (int s in new[] { -1, 1 })
            {
                b.Beam(P(s * .27f, .3f, -.62f), P(s * .27f, .3f, .62f), .1f, .12f, Wood); b.Beam(P(s * .27f, .32f, .1f), P(s * .27f, .86f, .1f), .09f, .12f, Wood * .92f); b.Beam(P(s * .27f, .34f, .5f), P(s * .27f, .8f, .14f), .07f, .07f, DarkWood * 1.15f); b.Beam(P(s * .27f, .34f, -.35f), P(s * .27f, .74f, .06f), .07f, .07f, DarkWood * 1.15f);
                foreach (float z in new[] { -.42f, .42f }) Wheel(b, s * .4f, .21f, z, .21f, .07f); foreach (float y in new[] { .4f, .62f, .8f }) b.At(s * .27f, y, .1f).Box(.105f, .025f, .135f, Iron * .6f);
            }
            foreach (float z in new[] { -.42f, .42f }) b.Limb(P(-.42f, .21f, z), P(.42f, .21f, z), .03f, .03f, DarkWood, 7); foreach (float z in new[] { -.55f, -.2f, .55f }) b.Beam(P(-.3f, .32f, z), P(.3f, .32f, z), .09f, .1f, DarkWood);
            b.Beam(P(-.36f, .88f, .1f), P(.36f, .88f, .1f), .13f, .1f, Wood); b.Limb(P(-.2f, .88f, .1f), P(.2f, .88f, .1f), .085f, .085f, Rope, 9); b.Limb(P(-.3f, .4f, .1f), P(.3f, .4f, .1f), .07f, .07f, Rope, 9); foreach (int s in new[] { -1, 1 }) { b.Limb(P(s * .33f, .4f, .1f), P(s * .37f, .4f, .1f), .09f, .09f, Iron * .7f, 9); b.Limb(P(s * .33f, .4f, -.4f), P(s * .37f, .4f, -.4f), .06f, .06f, Iron * .6f, 8); }
            b.Limb(P(-.28f, .4f, -.4f), P(.28f, .4f, -.4f), .035f, .035f, Wood, 7); b.FlagCloth(P(0, .56f, .57f), .26f, .42f, team, Linen, true); b.Beam(P(-.27f, .57f, .56f), P(.27f, .57f, .56f), .035f, .035f, DarkWood); for (int i = 0; i < 4; i++) b.At(-.12f + .16f * (i % 2), .38f, -.6f + .13f * (i / 2)).Blob(.075f, .07f, .075f, Rock, i, .15f, 7, true); b.At(0, 0, 0);
            var arm = new Part { Motion = Motion.Throw, Pivot = P(0, .4f, .1f) }; var a = arm.Mesh; a.Beam(P(0, 0, 0), P(0, .32f, -.86f), .075f, .085f, Wood); foreach (float t in new[] { .2f, .5f, .75f }) a.Limb(P(0, .32f * t, -.86f * t), P(0, .32f * t + .012f, -.86f * t - .035f), .062f, .062f, Rope, 8);
            a.At(0, .33f, -.93f).Lathe(11, Leather, 1, 1, (0, -.03f), (.09f, 0), (.14f, .07f), (.125f, .075f), (.08f, .02f), (0, 0)); a.At(0, .42f, -.93f).Blob(.09f, .085f, .09f, Rock, 5, .12f, 8, true); m.Parts.Add(arm); m.Height = 1.1f;
        }
        static void CrossbowShape(MeshData a)
        {
            a.Beam(P(0, 0, -.14f), P(0, .02f, .3f), .045f, .05f, Wood); a.Beam(P(0, .028f, -.05f), P(0, .046f, .29f), .016f, .012f, Iron * .7f); a.Limb(P(-.03f, .02f, .31f), P(.03f, .02f, .31f), .03f, .03f, Iron * .7f, 6);
            foreach (int s in new[] { -1, 1 }) { a.Limb(P(0, .03f, .27f), P(s * .1f, .03f, .255f), .018f, .016f, DarkWood, 6); a.Limb(P(s * .1f, .03f, .255f), P(s * .2f, .03f, .17f), .016f, .009f, DarkWood, 6); a.Beam(P(s * .2f, .035f, .17f), P(0, .04f, .04f), .007f, .007f, Linen); a.Limb(P(s * .045f, .03f, .262f), P(s * .06f, .03f, .26f), .021f, .021f, Rope, 6); }
            Arrow(a, P(0, .055f, .02f), P(0, .06f, .34f));
        }
        static void BoltThrower(Model m, MeshData b, Rgb team)
        {
            foreach (int s in new[] { -1, 1 }) { Wheel(b, s * .36f, .27f, -.05f, .27f, .07f); b.Beam(P(s * .2f, .3f, -.55f), P(s * .2f, .34f, .5f), .08f, .1f, Wood); b.Beam(P(s * .2f, .34f, .3f), P(s * .2f, .78f, .3f), .08f, .1f, Wood * .92f); b.Beam(P(s * .2f, .32f, -.2f), P(s * .2f, .7f, .24f), .05f, .06f, DarkWood * 1.2f); foreach (float y in new[] { .42f, .66f }) b.At(s * .2f, y, .3f).Box(.095f, .025f, .115f, Iron * .6f); b.At(0, 0, 0).Limb(P(s * .2f, .36f, .3f), P(s * .2f, .8f, .3f), .055f, .055f, Rope, 9); }
            b.Limb(P(-.4f, .27f, -.05f), P(.4f, .27f, -.05f), .032f, .032f, DarkWood, 8); b.Beam(P(-.26f, .8f, .3f), P(.26f, .8f, .3f), .1f, .07f, Wood); b.Beam(P(-.26f, .36f, .3f), P(.26f, .36f, .3f), .1f, .07f, Wood); b.Beam(P(0, .3f, -.5f), P(0, .02f, -.95f), .08f, .08f, Wood); b.At(0, -.02f, -.95f).Block(.16f, .06f, .12f, Iron * .6f, 2, .05f); b.At(0, 0, 0);
            // Schutzschild mit Teamfarbe
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { b.At(s * (.13f + .1f * i), .4f, .4f - .02f * i, s * 8).Box(.095f, .5f - .06f * i, .03f, i % 2 == 0 ? team.As(Mat.Planks) : Linen.As(Mat.Planks)); } b.At(0, 0, 0); foreach (float y in new[] { .48f, .74f }) foreach (int s in new[] { -1, 1 }) b.Beam(P(s * .08f, y, .425f), P(s * .37f, y, .385f), .03f, .02f, Iron * .7f);
            var top = new Part { Motion = Motion.Slide, Pivot = P(0, .6f, .1f) }; var a = top.Mesh; a.Beam(P(0, -.02f, -.62f), P(0, .02f, .5f), .1f, .08f, Wood * 1.05f); a.Beam(P(0, .03f, -.55f), P(0, .066f, .5f), .03f, .02f, Iron * .7f); a.Limb(P(-.13f, -.02f, -.55f), P(.13f, -.02f, -.55f), .035f, .035f, DarkWood, 8); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { float q = i * 1.05f; a.At(0, 0, 0).Limb(P(s * .14f, -.02f - MathF.Sin(q) * .1f, -.55f - MathF.Cos(q) * .1f), P(s * .14f, -.02f + MathF.Sin(q) * .1f, -.55f + MathF.Cos(q) * .1f), .01f, .01f, Wood, 5); }
            foreach (int s in new[] { -1, 1 }) { a.At(0, 0, 0).Limb(P(s * .17f, .03f, .2f), P(s * .42f, .04f, .13f), .034f, .026f, DarkWood * 1.1f, 8); a.Limb(P(s * .42f, .04f, .13f), P(s * .6f, .05f, -.03f), .026f, .014f, DarkWood * 1.1f, 7); a.Beam(P(s * .6f, .055f, -.03f), P(0, .07f, -.28f), .012f, .012f, Linen); a.Limb(P(s * .3f, .035f, .165f), P(s * .33f, .036f, .155f), .036f, .035f, Iron * .7f, 8); }
            a.Limb(P(0, .085f, -.28f), P(0, .1f, .5f), .018f, .018f, Wood * 1.2f, 7); a.Limb(P(0, .1f, .5f), P(0, .105f, .68f), .045f, .002f, Iron, 6); foreach (float x in new[] { -1f, 0, 1f }) a.Beam(P(x * .03f, .087f + (x == 0 ? .03f : 0), -.26f), P(x * .02f, .09f + (x == 0 ? .02f : 0), -.08f), .02f, .02f, team); m.Parts.Add(top);
            for (int i = 0; i < 4; i++) { b.At(0, 0, 0).Limb(P(-.12f + .08f * i, .4f, -.5f), P(-.12f + .08f * i, .42f, -.02f), .014f, .014f, Wood * 1.2f, 6); b.Limb(P(-.12f + .08f * i, .42f, -.02f), P(-.12f + .08f * i, .425f, .07f), .028f, .002f, Iron, 5); } m.Height = 1.1f;
        }
        static void Cannon(Model m, MeshData b, Rgb team)
        {
            var bronze = new Rgb(0xB98544, Mat.Metal);
            foreach (int s in new[] { -1, 1 })
            {
                Wheel(b, s * .33f, .3f, .06f, .3f, .08f); b.Slab(P(s * .15f, .22f, .34f), P(s * .15f, .46f, .3f), P(s * .15f, .46f, -.16f), P(s * .15f, .02f, -.95f), .07f, P(0, .3f, 0), Wood, Wood * .85f); b.Beam(P(s * .19f, .47f, .32f), P(s * .19f, .47f, -.18f), .08f, .025f, Iron * .65f); b.Beam(P(s * .19f, .46f, -.18f), P(s * .19f, .05f, -.95f), .08f, .025f, Iron * .65f);
                b.At(s * .225f, .4f, .08f, 90).Blob(.05f, .05f, .02f, Iron * .7f, 0, 0, 9); foreach (float z in new[] { .24f, -.08f, -.34f }) b.At(s * .222f, .36f - (z < -.2f ? .1f : 0), z).Blob(.014f, .014f, .014f, Iron, 0, 0, 5); b.At(s * .23f, .36f, -.02f, 90).Box(.16f, .1f, .012f, team.As(Mat.Planks));
            }
            b.At(0, 0, 0).Limb(P(-.36f, .3f, .06f), P(.36f, .3f, .06f), .035f, .035f, DarkWood, 8); foreach (float z in new[] { .26f, -.3f }) b.Beam(P(-.17f, .26f + z * .2f, z), P(.17f, .26f + z * .2f, z), .08f, .09f, DarkWood * 1.2f); b.Beam(P(-.19f, .05f, -.95f), P(.19f, .05f, -.95f), .09f, .09f, Iron * .6f);
            Barrel(b, -.55f, 0, -.35f, .11f, .26f); b.At(-.55f, .262f, -.35f).Cone(.02f, .02f, .02f, 6, Dark); for (int i = 0; i < 7; i++) b.At(.48f + .1f * (i < 4 ? i % 2 : .5f), i < 4 ? .055f : .135f, -.45f + .1f * (i < 4 ? i / 2 : (i - 4) * .5f)).Blob(.055f, .055f, .055f, Iron * .42f, 0, 0, 9); b.At(0, 0, 0).Limb(P(-.42f, .02f, -.15f), P(-.36f, .75f, .1f), .014f, .014f, Wood, 6); b.At(-.355f, .77f, .105f).Blob(.045f, .05f, .045f, Cloth * .8f, 3, .12f, 8); Banner(b, .3f, .1f, -.6f, team, .95f);
            var gun = new Part { Motion = Motion.Slide, Pivot = P(0, .47f, .08f) }; var a = gun.Mesh; a.At(0, .0f, -.36f, 0, 82).Lathe(16, bronze, 1, 1, (0, -.1f), (.022f, -.095f), (.032f, -.07f), (.02f, -.045f), (.07f, -.03f), (.122f, 0), (.125f, .05f), (.112f, .06f), (.11f, .32f), (.122f, .33f), (.122f, .37f), (.098f, .385f), (.088f, .7f), (.1f, .71f), (.1f, .74f), (.083f, .75f), (.078f, .9f), (.095f, .94f), (.105f, .98f), (.1f, 1.0f), (.058f, 1.0f), (.056f, .8f), (0, .8f));
            a.At(0, 0, 0).Limb(P(-.17f, .03f, -.02f), P(.17f, .03f, -.02f), .035f, .035f, bronze, 9); foreach (int s in new[] { -1, 1 }) { a.Limb(P(s * .035f, .13f, -.08f), P(s * .035f, .165f, -.03f), .012f, .012f, bronze, 6); a.Limb(P(s * .035f, .165f, -.03f), P(s * .035f, .14f, .03f), .012f, .012f, bronze, 6); } a.At(0, .1f, -.29f).Cone(.012f, .012f, .035f, 6, Dark); m.Parts.Add(gun); m.Height = 1.05f;
        }
        static void Ram(Model m, MeshData b, Rgb team)
        {
            foreach (int s in new[] { -1, 1 }) { foreach (float z in new[] { -.42f, .42f }) { Wheel(b, s * .4f, .19f, z, .19f, .07f); b.Beam(P(s * .32f, .2f, z), P(s * .32f, .82f, z), .07f, .07f, Wood); } b.Beam(P(s * .32f, .24f, -.62f), P(s * .32f, .24f, .62f), .08f, .1f, Wood); b.Beam(P(s * .32f, .3f, -.4f), P(s * .32f, .78f, .38f), .05f, .05f, DarkWood * 1.2f); b.Beam(P(s * .34f, .8f, -.66f), P(s * .34f, .8f, .66f), .08f, .08f, DarkWood); }
            foreach (float z in new[] { -.42f, .42f }) { b.Limb(P(-.42f, .19f, z), P(.42f, .19f, z), .028f, .028f, DarkWood, 7); b.Beam(P(-.36f, .84f, z), P(.36f, .84f, z), .06f, .07f, DarkWood); }
            var st = new Style { Roof = Leather * 1.25f, Timber = DarkWood, Thick = .05f, Courses = 3 }; Roof(b, st, .78f, 1.25f, .84f, .34f, .1f); foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Triangle(P(-.38f, .84f, s * .63f), P(.38f, .84f, s * .63f), P(0, 1.17f, s * .63f), P(0, .84f, 0), team); for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) b.At(s * (.14f + .2f * j), 1.13f - .175f * j, -.48f + i * .32f).Blob(.02f, .02f, .02f, Iron, 1, 0, 6); } b.At(0, 0, 0);
            var log = new Part { Motion = Motion.Slide, Pivot = P(0, .8f, 0) }; var a = log.Mesh; a.Limb(P(0, -.34f, -.7f), P(0, -.34f, .72f), .1f, .1f, new Rgb(0x7A5638, Mat.Bark), 10); a.Limb(P(0, -.34f, .66f), P(0, -.34f, .86f), .118f, .105f, Iron * .8f, 10); a.Limb(P(0, -.34f, .86f), P(0, -.34f, 1f), .1f, .04f, Iron, 10); foreach (float z in new[] { -.42f, .42f }) { a.Limb(P(0, -.34f, z - .03f), P(0, -.34f, z + .03f), .11f, .11f, Iron * .55f, 10); foreach (int s in new[] { -1, 1 }) a.Limb(P(s * .09f, -.3f, z), P(s * .16f, .03f, z), .013f, .013f, Rope, 5); } m.Parts.Add(log); m.Height = 1.2f;
        }

        // ------------------------------------------------------------ Gebäude
        static void House(Model m, Kind k, Rgb team, int faction, int v)
        {
            var b = m.Parts[0].Mesh; var s = Of(faction); var paint = team.As(Mat.Planks);
            void Smoke(float x, float y, float z) => m.Smoke.Add(P(x, y, z)); void Fire(float x, float y, float z) => m.Fire.Add(P(x, y, z));
            switch (k)
            {
                case Kind.Hall:
                    Paving(b, -1.75f, -1.75f, 1.75f, 1.75f, 3); Paving(b, -.5f, 1.6f, .5f, 1.95f, 9);
                    Walls(b, s, 2.1f, 2.7f, 1.2f, 1.25f, 1); Roof(b, s, 2.1f, 2.7f, 1.2f, 1.25f, .26f);
                    // Querflügel
                    b.Group(.62f, 0, -.25f, 90); Walls(b, s, 1.35f, 1.7f, 1.05f, .85f, 2); Roof(b, s, 1.35f, 1.7f, 1.05f, .85f, .2f); Window(b, s, 0, .42f, .86f, 0, .34f, .38f); Window(b, s, 0, 1.2f, .86f, 0, .2f, .24f, false); b.Group();
                    // Rundturm mit Wehrgang
                    b.At(-1.12f, 0, -1.05f).Lathe(18, Stone, 1, 1, (.66f, -.1f), (.64f, .12f), (.56f, .22f), (.52f, 2.2f), (.62f, 2.34f)); b.At(-1.12f, 2.34f, -1.05f).Lathe(18, s.Timber, 1, 1, (0, 0), (.68f, 0), (.68f, .07f), (0, .07f));
                    for (int i = 0; i < 10; i++) { float a = i * .628f, c = MathF.Cos(a), q = MathF.Sin(a); b.At(0, 0, 0).Beam(P(-1.12f + c * .62f, 2.4f, -1.05f + q * .62f), P(-1.12f + c * .62f, 2.86f, -1.05f + q * .62f), .06f, .06f, s.Timber); b.Beam(P(-1.12f + c * .54f, 2.1f, -1.05f + q * .54f), P(-1.12f + c * .66f, 2.36f, -1.05f + q * .66f), .06f, .06f, s.Timber); b.At(-1.12f + MathF.Cos(a + .314f) * .62f, 2.41f, -1.05f + MathF.Sin(a + .314f) * .62f, 90 - (a + .314f) * 57.296f).Box(.36f, .2f, .035f, i % 2 == 0 ? paint : s.Timber * 1.2f); }
                    for (int i = 0; i < 4; i++) b.At(-1.12f, 2.82f + i * .24f, -1.05f).Lathe(18, s.Roof * (1 - .03f * i), 1, 1, (.0f, -.02f), (.82f - i * .2f, -.05f), (.84f - i * .2f, .0f), (.56f - i * .185f, .3f)); Banner(b, -1.12f, 3.72f, -1.05f, team, .95f);
                    for (int i = 0; i < 3; i++) { float a = 2.2f + i * 1.2f; Window(b, s, -1.12f + MathF.Cos(a) * .54f, .8f + i * .5f, -1.05f + MathF.Sin(a) * .54f, 90 - a * 57.296f, .13f, .26f, false); }
                    // Tor mit Vordach
                    Door(b, s, 0, .12f, 1.37f, 0, .62f, .82f); foreach (int q in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(q * .5f, .02f, 1.78f), P(q * .5f, 1.02f, 1.78f), .09f, .09f, s.Timber); Torch(b, q * .5f, .55f, 1.86f); Drape(b, q * .78f, 1.08f, 1.36f, team, .75f); Window(b, s, q * .42f, 1.42f, 1.36f, 0, .17f, .24f, false); }
                    b.Group(0, 0, 1.55f); Roof(b, s, .95f, .4f, 1.02f, .34f, .1f); b.Group(); foreach (float z in new[] { .55f, 1f }) Window(b, s, -1.06f, .5f, z, -90, .24f, .32f, true, true); Window(b, s, 1.06f, .5f, .95f, 90, .24f, .32f, true, true);
                    Chimney(b, .55f, 1.6f, .72f, 1.05f, .28f); Smoke(.55f, 2.85f, .72f); Barrel(b, 1.35f, 0, 1.25f); Barrel(b, 1.55f, 0, 1.02f, .11f, .26f); Crate(b, 1.4f, 0, .78f, .27f, 12); Sack(b, -1.42f, 0, .9f, .14f, 2); Sack(b, -1.55f, 0, .65f, .15f, 3); Hay(b, -1.45f, 0, .2f, 80); Bush(b, -1.5f, 1.45f, .19f, 1); Bush(b, 1.55f, 1.55f, .17f, 2);
                    Fire(.3f, 1.9f, .5f); Fire(-.5f, 1.8f, -.6f); Fire(.9f, 1.5f, -.3f); m.Height = 3.4f; break;
                case Kind.Hut:
                    b.Group(0, 0, -.12f, 90); Walls(b, s, 1.15f, 1.4f, .62f, .72f, 1 + v % 3); Roof(b, s, 1.15f, 1.4f, .62f, .72f, .18f); Window(b, s, 0, .2f, .71f, 0, .2f, .24f); Window(b, s, 0, .78f, .71f, 0, .13f, .16f, false); Window(b, s, 0, .2f, -.71f, 180, .2f, .24f); b.Group();
                    Door(b, s, .15f, .08f, .47f, 0, .28f, .46f); Window(b, s, -.32f, .24f, .465f, 0, .2f, .22f, true, true); Drape(b, .5f, .6f, .47f, team, .42f); Chimney(b, -.42f, .85f, -.3f, .75f, .2f); Smoke(-.42f, 1.8f, -.3f);
                    Logs(b, .78f, 0, -.35f, 3, .5f, .05f); Barrel(b, .74f, 0, .32f, .1f, .24f); Fence(b, P(-.9f, 0, .85f), P(-.15f, 0, .85f), s.Timber, .28f); Fence(b, P(.45f, 0, .85f), P(.9f, 0, .85f), s.Timber, .28f); for (int i = 0; i < 6; i++) b.At(-.75f + .11f * i, .03f, .68f + .05f * (i % 2)).Blob(.05f, .055f, .05f, new Rgb(0x6EA048, Mat.Grass), i, .15f, 7); b.At(0, 0, 0); Fire(.1f, 1.1f, 0); Fire(-.3f, .9f, .2f); m.Height = 1.5f; break;
                case Kind.Depot:
                    b.At(0, 0, 0); Footing(b, 1.75f, 1.6f, .12f, 4); for (int i = 0; i < 9; i++) b.Beam(P(-.84f, .125f, -.7f + i * .175f), P(.84f, .125f, -.7f + i * .175f), .165f, .04f, Wood * (.92f + .12f * (i % 2)));
                    foreach (int x in new[] { -1, 1 }) foreach (float z in new[] { -.7f, 0, .7f }) { b.Beam(P(x * .74f, .1f, z), P(x * .74f, .98f, z), .1f, .1f, s.Timber); b.Beam(P(x * .74f, .7f, z), P(x * .5f, .97f, z), .055f, .055f, s.Timber); }
                    foreach (int x in new[] { -1, 1 }) b.Beam(P(x * .74f, .98f, -.8f), P(x * .74f, .98f, .8f), .09f, .1f, s.Timber); foreach (float z in new[] { -.7f, 0, .7f }) b.Beam(P(-.8f, .98f, z), P(.8f, .98f, z), .08f, .09f, s.Timber);
                    Roof(b, s, 1.5f, 1.55f, 1f, .52f, .15f); foreach (int z in new[] { -1, 1 }) { b.At(0, 0, 0).Triangle(P(-.72f, 1.03f, z * .74f), P(.72f, 1.03f, z * .74f), P(0, 1.5f, z * .74f), P(0, 1, 0), s.Gable); Drape(b, 0, 1.36f, z > 0 ? .76f : -.83f, team, .3f); }
                    b.At(0, .14f, -.68f).Box(1.4f, .5f, .04f, s.Wall.M == Mat.Planks ? s.Wall : Wood * .9f); Crate(b, -.46f, .14f, -.42f, .36f, 4); Crate(b, -.42f, .47f, -.43f, .24f, 20); Crate(b, -.08f, .14f, -.47f, .26f, -8); Barrel(b, .28f, .14f, -.45f, .13f, .32f); Barrel(b, .53f, .14f, -.3f, .13f, .32f, true); Sack(b, -.5f, .14f, .12f, .13f, 1); Sack(b, -.3f, .14f, .2f, .13f, 2, Straw); Sack(b, -.42f, .14f, .42f, .12f, 4);
                    Logs(b, .42f, .14f, .32f, 3, .62f, .062f); for (int i = 0; i < 5; i++) b.At(-.02f + .13f * (i % 3), .14f + .1f * (i / 3), .42f + .05f * (i % 2), i * 30).Block(.13f, .1f, .12f, Rock * 1.05f, i, .15f); Wheel(b, .93f, .22f, -.1f, .22f, .05f); b.At(0, 0, 0); Fire(.2f, 1.3f, 0); Fire(-.4f, 1.1f, .2f); m.Height = 1.4f; break;
                case Kind.Field:
                    b.At(0, -.06f, 0).Box(1.9f, .08f, 1.9f, new Rgb(0x8A6440, Mat.Dirt)); for (int i = 0; i < 7; i++) b.At(0, 0, 0).Limb(P(-.78f + i * .26f, .0f, -.9f), P(-.78f + i * .26f, .0f, .9f), .07f, .07f, new Rgb(0x7A5636, Mat.Dirt), 6);
                    for (int i = 0; i < 7; i++) for (int j = 0; j < 26; j++) { float g = MeshData.Hash(i, j), g2 = MeshData.Hash(i + 50, j), x = -.78f + i * .26f + (g - .5f) * .13f, z = -.88f + j * .07f + (g2 - .5f) * .05f, h = .24f + .1f * g; var c = Rgb.Mix(new Rgb(0xE2C060), new Rgb(0xA8AE52), g2 * .55f); V3 top = P(x + (g2 - .5f) * .09f, .03f + h, z + (g - .5f) * .09f); b.Limb(P(x, .03f, z), top, .008f, .006f, c * .85f, 3); b.Limb(top, top + P((g2 - .5f) * .05f, .085f, (g - .5f) * .06f), .02f, .008f, c, 4); }
                    foreach (int q in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { b.At(q * .97f, -.03f, -.84f + i * .42f).Block(.09f, .1f, .16f, Rock * .95f, i + q * 7, .2f); } b.At(0, 0, 0);
                    if (v % 2 == 0) { b.Limb(P(.66f, 0, .6f), P(.66f, .62f, .6f), .02f, .018f, DarkWood, 6); b.Limb(P(.44f, .46f, .6f), P(.88f, .47f, .6f), .016f, .016f, DarkWood, 6); b.At(.66f, .3f, .6f).Lathe(9, team, 1, .6f, (.1f, 0), (.085f, .1f), (.1f, .19f), (.03f, .24f)); b.At(.66f, .6f, .6f).Blob(.06f, .065f, .06f, Cloth, 1, .05f, 8); b.At(.66f, .63f, .6f).Lathe(10, Straw, 1, 1, (.13f, 0), (.06f, .02f), (.05f, .07f), (0, .08f)); }
                    b.At(0, 0, 0); Fire(.3f, .2f, .2f); m.Height = .3f; break;
                case Kind.Barracks:
                    Paving(b, -.0f, .1f, 1.35f, 1.35f, 5); b.Group(-.62f, 0, 0); Walls(b, s, 1.3f, 2.5f, .95f, .8f, 6); Roof(b, s, 1.3f, 2.5f, .95f, .8f, .18f); Door(b, s, .66f, .08f, .45f, 90, .46f, .66f); foreach (float z in new[] { -.3f, 1f }) Window(b, s, .66f, .4f, z, 90, .18f, .28f); foreach (float z in new[] { -.8f, 0, .8f }) Window(b, s, -.66f, .42f, z, -90, .18f, .26f); Window(b, s, 0, .38f, 1.26f, 0, .26f, .32f); Drape(b, .42f, .92f, 1.27f, team, .62f); Drape(b, -.42f, .92f, 1.27f, team, .62f); b.Group();
                    b.Group(.78f, 0, -.8f); Footing(b, 1.02f, 1.02f, .2f, 8); b.At(0, .1f, 0).Box(.92f, 1.25f, .92f, Stone); b.At(0, 1.3f, 0).Box(1.14f, .08f, 1.14f, s.Timber); b.At(0, 1.38f, 0).Box(1.04f, .42f, 1.04f, s.Gable); b.At(0, 0, 0); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { b.Beam(P(x * .52f, 1.36f, z * .52f), P(x * .52f, 1.82f, z * .52f), .08f, .08f, s.Timber); b.Beam(P(x * .46f, 1.02f, z * .46f), P(x * .55f, 1.32f, z * .55f), .06f, .06f, s.Timber); }
                    for (int i = 0; i < 4; i++) { Window(b, s, MathF.Sin(i * 1.571f) * .53f, 1.46f, MathF.Cos(i * 1.571f) * .53f, i * 90, .22f, .22f, false); Window(b, s, MathF.Sin(i * 1.571f) * .465f, .66f, MathF.Cos(i * 1.571f) * .465f, i * 90, .1f, .28f, false); } Pyramid(b, s, .72f, 1.8f, .66f); Banner(b, 0, 2.44f, 0, team, .62f); b.Group();
                    // Übungsplatz
                    foreach (float x in new[] { .45f, .95f }) { b.At(0, 0, 0).Limb(P(x, 0, .55f), P(x, .5f, .55f), .03f, .026f, DarkWood, 6); b.Limb(P(x - .18f, .42f, .55f), P(x + .18f, .42f, .55f), .02f, .02f, DarkWood, 6); b.At(x, .2f, .55f).Lathe(10, Straw, 1, .75f, (.05f, 0), (.1f, .05f), (.11f, .22f), (.05f, .3f)); b.At(x, .56f, .55f).Blob(.07f, .08f, .07f, Cloth, 2, .04f, 8); } Shield(b, .95f, .36f, .66f, .1f, paint);
                    b.At(0, 0, 0).Beam(P(1.38f, .4f, .0f), P(1.38f, .4f, .75f), .05f, .05f, s.Timber); foreach (float z in new[] { 0f, .75f }) b.Beam(P(1.38f, 0, z), P(1.38f, .46f, z), .06f, .06f, s.Timber); for (int i = 0; i < 5; i++) { b.Limb(P(1.3f, 0, .1f + i * .14f), P(1.43f, .82f, .1f + i * .14f), .013f, .012f, Wood, 5); b.Limb(P(1.43f, .82f, .1f + i * .14f), P(1.45f, .95f, .1f + i * .14f), .026f, .002f, Iron, 4); } Banner(b, 1.32f, 0, 1.28f, team, 1.5f); Barrel(b, .22f, 0, 1.28f, .12f, .28f); Torch(b, .1f, 0, 1.0f); Fire(-.6f, 1.4f, .5f); Fire(-.6f, 1.4f, -.7f); Fire(.8f, 1.8f, -.8f); m.Height = 2.2f; break;
                case Kind.Range:
                    b.Group(-.85f, 0, 0); Walls(b, s, .95f, 2.4f, .8f, .55f, 11); Roof(b, s, .95f, 2.4f, .8f, .55f, .18f); Door(b, s, .485f, .08f, -.55f, 90, .34f, .54f); foreach (float z in new[] { .2f, .8f }) Window(b, s, .485f, .32f, z, 90, .22f, .26f); foreach (float z in new[] { -.7f, .1f, .8f }) Window(b, s, -.485f, .34f, z, -90, .18f, .24f); Window(b, s, 0, .32f, 1.21f, 0); Drape(b, .3f, .76f, 1.22f, team, .4f); b.Group();
                    for (int i = 0; i < 3; i++) { float z = -.95f + i * .85f; b.At(0, 0, 0); foreach (int q in new[] { -1, 1 }) b.Limb(P(1.12f, 0, z + q * .2f), P(1.0f, .86f, z + q * .04f), .025f, .02f, DarkWood, 6); b.Limb(P(1.32f, 0, z), P(1.04f, .8f, z), .025f, .02f, DarkWood, 6); float x0 = 1.0f; foreach (var (r, c, d) in new[] { (.31f, Straw, .1f), (.235f, Linen, .11f), (.165f, team, .12f), (.09f, Linen, .13f), (.045f, new Rgb(0xC8382E, Mat.Cloth), .14f) }) b.At(x0 + .05f, .56f, z, -90, 78).Cone(r, r, d, 18, c); for (int j = 0; j <= i; j++) Arrow(b.At(0, 0, 0), P(.62f, .66f + .05f * j, z + .06f - .07f * j), P(.9f, .6f + .05f * j, z + .04f - .05f * j)); Paving(b, -.05f, z - .16f, .2f, z + .16f, i + 20, .3f); }
                    Fence(b, P(-.2f, 0, -1.35f), P(1.35f, 0, -1.35f), s.Timber); Fence(b, P(.45f, 0, 1.3f), P(1.35f, 0, 1.3f), s.Timber, .36f); Banner(b, -.12f, 0, 1.28f, team, 1.5f); Barrel(b, -.22f, 0, -1.1f, .12f, .28f); for (int i = 0; i < 6; i++) Arrow(b, P(-.24f + .025f * i, .56f, -1.12f + .02f * (i % 3)), P(-.23f + .02f * i, .2f, -1.1f)); Hay(b, 1.2f, 0, 1.08f, 20); Fire(-.8f, 1.1f, .4f); Fire(-.8f, 1.1f, -.6f); m.Height = 1.5f; break;
                case Kind.Stable:
                    b.Group(0, 0, -.62f, 90); Walls(b, s, 1.15f, 2.6f, .85f, .7f, 13); Roof(b, s, 1.15f, 2.6f, .85f, .7f, .2f); Window(b, s, 0, 1.0f, 1.31f, 0, .22f, .24f, false); Window(b, s, 0, 1.0f, -1.31f, 180, .22f, .24f, false); b.Group();
                    for (int i = 0; i < 3; i++) { float x = -.84f + i * .84f; b.At(x, .08f, -.05f).Box(.52f, .64f, .05f, Dark); b.At(x, .08f, -.01f).Box(.52f, .3f, .04f, Wood); b.At(0, 0, 0).Beam(P(x - .24f, .1f, .02f), P(x + .24f, .36f, .02f), .02f, .045f, s.Timber); foreach (int q in new[] { -1, 1 }) b.Beam(P(x + q * .28f, .06f, -.02f), P(x + q * .28f, .78f, -.02f), .07f, .07f, s.Timber); b.Beam(P(x - .32f, .76f, -.02f), P(x + .32f, .76f, -.02f), .07f, .08f, s.Timber); }
                    // Ein Pferd schaut aus der Box
                    var hc = new Rgb(0x8A5E3E, Mat.Fur); b.Limb(P(0, .42f, -.1f), P(0, .62f, .08f), .1f, .07f, hc, 9); b.Limb(P(0, .63f, .07f), P(0, .53f, .25f), .068f, .042f, hc, 9); foreach (int q in new[] { -1, 1 }) { b.At(q * .035f, .67f, .06f).Cone(.024f, .003f, .08f, 5, hc); b.At(q * .053f, .605f, .14f).Blob(.011f, .012f, .012f, Dark, 0, 0, 5); }
                    b.At(0, 0, 0); Fence(b, P(-1.35f, 0, .1f), P(-1.35f, 0, 1.35f), s.Timber); Fence(b, P(-1.35f, 0, 1.35f), P(.35f, 0, 1.35f), s.Timber); Fence(b, P(.95f, 0, 1.35f), P(1.35f, 0, 1.35f), s.Timber); Fence(b, P(1.35f, 0, 1.35f), P(1.35f, 0, .1f), s.Timber);
                    Hay(b, .95f, 0, .55f, 15); Hay(b, 1.05f, .26f, .5f, 40, .36f); Hay(b, 1.0f, 0, .92f, 80); b.At(-.75f, 0, .85f).Box(.7f, .2f, .26f, Wood, 1.12f); b.At(-.75f, .185f, .85f).Box(.7f, .02f, .24f, new Rgb(0x5AA0B8)); Barrel(b, -1.12f, 0, .4f, .12f, .28f, true); Banner(b, -1.32f, 0, .02f, team, 1.7f); Drape(b, .42f, .82f, -.02f, team, .45f); Drape(b, -.42f, .82f, -.02f, team, .45f); Fire(.5f, 1.3f, -.6f); Fire(-.6f, 1.3f, -.6f); m.Height = 1.7f; break;
                case Kind.Workshop:
                    b.Group(-.32f, 0, -.42f, 90); Walls(b, s, 1.6f, 2.0f, 1.12f, .78f, 15); Roof(b, s, 1.6f, 2.0f, 1.12f, .78f, .2f); Window(b, s, 0, .5f, 1.01f, 0, .28f, .34f); Window(b, s, 0, 1.32f, 1.01f, 0, .18f, .2f, false); Window(b, s, 0, .5f, -1.01f, 180, .28f, .34f); b.Group();
                    b.At(-.32f, .06f, .385f).Box(1.02f, .84f, .05f, Dark); b.At(0, 0, 0); foreach (int q in new[] { -1, 1 }) { b.Group(-.32f + q * .52f, .06f, .42f, q * -62 + (q < 0 ? 0 : 0)); b.At(-q * .25f, 0, 0).Box(.5f, .82f, .05f, Wood); b.At(0, 0, 0).Beam(P(0, .08f, .04f), P(-q * .5f, .74f, .04f), .02f, .06f, s.Timber); b.Beam(P(0, .72f, .04f), P(-q * .5f, .72f, .04f), .02f, .06f, s.Timber); b.Beam(P(0, .1f, .04f), P(-q * .5f, .1f, .04f), .02f, .06f, s.Timber); b.Group(); } b.Beam(P(-.9f, .94f, .42f), P(.26f, .94f, .42f), .1f, .1f, s.Timber);
                    b.Beam(P(-.32f, 1.62f, .2f), P(-.32f, 1.62f, .85f), .08f, .09f, s.Timber); b.Limb(P(-.32f, 1.58f, .78f), P(-.32f, .95f, .78f), .01f, .01f, Rope, 5); b.At(-.32f, .88f, .78f).Blob(.03f, .05f, .03f, Iron, 1, 0, 7); b.At(0, 0, 0);
                    Logs(b, 1.1f, 0, .75f, 3, 1.05f, .085f); foreach (float x in new[] { -.85f, -.35f }) foreach (int q in new[] { -1, 1 }) { b.Beam(P(x, 0, .98f + q * .13f), P(x, .36f, .98f - q * .08f), .045f, .045f, DarkWood); } b.Beam(P(-1.15f, .32f, .98f), P(.05f, .32f, .98f), .13f, .1f, Wood * 1.08f); Wheel(b, 1.15f, .32f, -.35f, .32f, .07f); Wheel(b, 1.24f, .3f, -.55f, .3f, .07f); for (int i = 0; i < 4; i++) b.Beam(P(1.0f + i * .06f, 0, -.95f), P(.72f + i * .05f, 1.0f, -.98f), .05f, .1f, Wood * (.95f + .1f * (i % 2))); Barrel(b, .45f, 0, 1.2f, .11f, .26f); Banner(b, -1.32f, 0, 1.25f, team, 1.7f); Drape(b, .42f, 1.02f, .4f, team, .55f); Fire(-.3f, 1.6f, -.4f); Fire(.2f, 1.4f, -.2f); Fire(-.9f, 1.4f, -.5f); m.Height = 1.9f; break;
                case Kind.Market:
                    Paving(b, -1.38f, -1.38f, 1.38f, 1.38f, 17, .36f); var fruit = new[] { new Rgb(0xC8502E), new Rgb(0xE0A83A), new Rgb(0x7FA83C), new Rgb(0x8A3F6A) };
                    for (int i = 0; i < 3; i++)
                    {
                        float x = i == 0 ? -.78f : i == 1 ? .78f : 0, z = i == 2 ? -.8f : .5f; var cl = (i == 0 ? team : i == 1 ? Linen : s.Roof.As(Mat.Cloth)); b.Group(x, 0, z, i == 0 ? 8 : i == 1 ? -8 : 180);
                        foreach (int u in new[] { -1, 1 }) foreach (int w in new[] { -1, 1 }) b.Beam(P(u * .46f, .03f, w * .36f), P(u * .46f, w > 0 ? .82f : 1.02f, w * .36f), .05f, .05f, s.Timber);
                        // Gestreifte Markise mit Zackenrand
                        for (int q = 0; q < 6; q++) { float a = -.54f + q * .18f; var c = q % 2 == 0 ? cl : Rgb.Mix(cl, i == 1 ? team : new Rgb(0xFFF8E8), i == 1 ? .8f : .75f); b.Slab(P(a, .8f, .52f), P(a, 1.06f, -.46f), P(a + .18f, 1.06f, -.46f), P(a + .18f, .8f, .52f), .02f, P(0, 0, 0), c, c * .85f); b.Triangle(P(a, .81f, .525f), P(a + .18f, .81f, .525f), P(a + .09f, .7f, .53f), P(a, .8f, .4f), c * .92f); b.Triangle(P(a, .81f, .525f), P(a + .18f, .81f, .525f), P(a + .09f, .7f, .53f), P(a, .8f, .7f), c * .8f); }
                        b.At(0, .03f, .2f).Box(.92f, .36f, .3f, Wood); b.At(0, .39f, .2f).Box(1f, .035f, .38f, DarkWood * 1.2f);
                        for (int q = 0; q < 3; q++) { b.At(-.31f + q * .31f, .42f, .2f).Box(.25f, .06f, .26f, Wood * 1.1f, 1.1f); for (int r = 0; r < 9; r++) b.At(-.31f + q * .31f + (r % 3 - 1) * .075f, .5f + .015f * (r % 2), .2f + (r / 3 - 1) * .075f).Blob(.042f, .04f, .042f, fruit[(q + i) % 4] * (.9f + .2f * MeshData.Hash(q, r)), r, 0, 7); }
                        b.Group();
                    }
                    Barrel(b, -1.12f, .04f, -1f, .15f, .36f); Barrel(b, -.82f, .04f, -1.14f, .13f, .3f, true); Crate(b, 1.06f, .04f, -.95f, .36f, 10); Crate(b, 1.02f, .38f, -.97f, .26f, 30); Sack(b, .72f, .04f, -1.12f, .14f, 3, Straw); Sack(b, -1.2f, .04f, -.6f, .13f, 5); Sack(b, 1.2f, .04f, -.5f, .13f, 6);
                    // Brunnen in der Mitte
                    b.At(0, .02f, -.05f).Lathe(14, Stone, 1, 1, (.27f, 0), (.27f, .24f), (.2f, .24f), (.2f, .1f), (0, .1f)); b.At(0, .13f, -.05f).Cone(.2f, .2f, .02f, 14, new Rgb(0x4F98B4)); foreach (int q in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(q * .24f, .2f, -.05f), P(q * .24f, .72f, -.05f), .05f, .05f, s.Timber); b.Limb(P(-.26f, .62f, -.05f), P(.26f, .62f, -.05f), .03f, .03f, Wood, 7); b.Group(0, 0, -.05f, 90); Roof(b, new Style { Roof = s.Roof, Timber = s.Timber, Thick = .03f, Courses = 2 }, .38f, .5f, .74f, .2f, .06f); b.Group(); Banner(b, 1.28f, 0, 1.25f, team, 1.6f); Fire(-.8f, .9f, .5f); Fire(0, .9f, -.8f); m.Height = 1.5f; break;
                case Kind.Smithy:
                    b.Group(-.28f, 0, -.15f); Walls(b, s, 1.0f, 1.35f, .74f, .56f, 21); Roof(b, s, 1.0f, 1.35f, .74f, .56f, .16f); Door(b, s, -.12f, .08f, .69f, 0, .3f, .5f); Window(b, s, -.51f, .28f, 0, -90, .24f, .24f); Window(b, s, 0, .8f, .685f, 0, .13f, .15f, false); Drape(b, .28f, .72f, .69f, team, .46f); b.Group();
                    // Esse mit Glut und offenem Vordach
                    for (int i = 0; i < 5; i++) b.At(.58f, i * .17f - .04f, -.55f, i % 2 * 90).Block(.56f - .02f * i, .175f, .56f - .02f * i, Rock * .85f, i + 4, .05f); Chimney(b, .58f, .78f, -.55f, .85f, .3f); Smoke(.58f, 1.8f, -.55f); b.At(.58f, .22f, -.27f).Box(.32f, .26f, .05f, Dark); b.At(.58f, .22f, -.25f).Box(.28f, .13f, .05f, new Rgb(0xFF7A22, Mat.Glow)); b.At(.58f, .33f, -.235f).Blob(.08f, .07f, .03f, new Rgb(0xFFD060, Mat.Glow), 3, .2f, 7);
                    b.At(0, 0, 0); foreach (float z in new[] { -.2f, .72f }) b.Beam(P(.88f, 0, z), P(.88f, .66f, z), .06f, .06f, s.Timber); b.Beam(P(.88f, .66f, -.28f), P(.88f, .66f, .8f), .06f, .07f, s.Timber); b.Slab(P(.96f, .66f, -.24f), P(.28f, .86f, -.24f), P(.28f, .86f, .8f), P(.96f, .66f, .8f), .05f, P(.5f, 0, 0), s.Roof, s.Roof * .7f);
                    b.At(.56f, 0, .3f).Lathe(10, new Rgb(0x7A5638, Mat.Bark), 1, 1, (.13f, -.02f), (.12f, .22f), (0, .22f)); b.At(.56f, .22f, .3f).Box(.13f, .05f, .2f, Iron * .5f, .7f); b.At(.56f, .27f, .3f).Box(.11f, .08f, .26f, Iron * .62f); b.At(0, 0, 0).Limb(P(.56f, .32f, .43f), P(.56f, .33f, .56f), .045f, .008f, Iron * .62f, 7); b.Beam(P(.56f, .36f, .2f), P(.56f, .36f, .42f), .03f, .015f, new Rgb(0xFF8A30, Mat.Glow));
                    Barrel(b, .72f, 0, .64f, .11f, .24f); b.At(.72f, .225f, .64f).Cone(.085f, .085f, .012f, 10, new Rgb(0x4F98B4)); for (int i = 0; i < 6; i++) b.At(.2f + .09f * (i % 3), -.02f + .07f * (i / 3), .82f + .05f * (i % 2)).Blob(.06f, .05f, .06f, new Rgb(0x34302E, Mat.Rock), i, .2f, 7, true); Shield(b, -.72f, .3f, .64f, .15f, paint); b.At(0, 0, 0); Fire(-.2f, 1.0f, 0); Fire(-.3f, .9f, -.4f); m.Height = 1.7f; break;
                case Kind.Tower:
                    b.At(0, 0, 0).Lathe(16, Stone, 1, 1, (.5f, -.1f), (.48f, .1f), (.41f, .22f), (.35f, 1.62f), (.45f, 1.78f)); for (int i = 0; i < 12; i++) b.At(MathF.Cos(i * .5236f) * .45f, -.05f, MathF.Sin(i * .5236f) * .45f, 90 - i * 30).Block(.24f, .2f, .13f, Rock, i + 80, .12f); b.At(0, 1.78f, 0).Lathe(16, s.Timber, 1, 1, (0, 0), (.52f, 0), (.52f, .06f), (0, .06f));
                    for (int i = 0; i < 8; i++) { float a = i * .7854f, c = MathF.Cos(a), q = MathF.Sin(a), e = a + .3927f; b.At(0, 0, 0).Beam(P(c * .47f, 1.82f, q * .47f), P(c * .47f, 2.3f, q * .47f), .055f, .055f, s.Timber); b.Beam(P(c * .37f, 1.52f, q * .37f), P(c * .5f, 1.79f, q * .5f), .05f, .05f, s.Timber); b.At(MathF.Cos(e) * .46f, 1.84f, MathF.Sin(e) * .46f, 90 - e * 57.296f).Box(.36f, .22f, .035f, i % 2 == 0 ? paint : s.Timber * 1.25f); }
                    for (int i = 0; i < 3; i++) b.At(0, 2.28f + i * .2f, 0).Lathe(16, s.Roof * (1 - .03f * i), 1, 1, (0, -.01f), (.64f - i * .2f, -.04f), (.655f - i * .2f, 0), (.4f - i * .185f, .25f)); Banner(b, 0, 2.86f, 0, team, .55f); Door(b, s, 0, .06f, .42f, 0, .24f, .44f); foreach (float a in new[] { 90f, 200f, 300f }) Window(b, s, MathF.Sin(a / 57.296f) * .375f, 1f, MathF.Cos(a / 57.296f) * .375f, a, .07f, .24f, false); Drape(b, 0, 1.5f, .37f, team, .62f); Torch(b, .33f, .1f, .5f); Fire(0, 2.2f, 0); m.Height = 2.7f; break;
                case Kind.Fortress:
                    {
                        // Stroh und Zeltbahnen taugen nicht für eine Feste
                        s.Roof = s.Roof.M == Mat.Thatch ? new Rgb(0x9C6B42, Mat.Shingle) : s.Roof.M == Mat.Cloth ? new Rgb(0xB0604A, Mat.Tile) : s.Roof;
                        var wall = Stone * 1.02f; Paving(b, -1.8f, -1.8f, 1.8f, 1.8f, 41, .4f); void Merlons(float x, float z, float yaw, float len, float y, int n) { float a = yaw * MathF.PI / 180; for (int i = 0; i < n; i++) { float t = -len / 2 + (i + .5f) * len / n; b.At(x + t * MathF.Cos(a), y, z - t * MathF.Sin(a), yaw).Block(len / n * .58f, .24f, .17f, Rock * 1.04f, i + (int)(x * 9 + z * 5) + 40, .05f); } }
                        // Ringmauer mit Strebepfeilern und Wehrgang
                        for (int side = 0; side < 4; side++)
                        {
                            float a = side * MathF.PI / 2; V3 R(float lx, float y, float lz) => P(lx * MathF.Cos(a) + lz * MathF.Sin(a), y, -lx * MathF.Sin(a) + lz * MathF.Cos(a)); var c = R(0, 0, 1.42f); float gap = side == 0 ? .42f : 0;
                            foreach (int q in new[] { -1, 1 }) { float mid = q * (1.42f + gap) / 2, len = 1.42f - gap; var w1 = R(mid, -.1f, 1.42f); b.At(w1.X, w1.Y, w1.Z, side * 90).Box(len, 1.42f, .34f, wall, .985f); w1 = R(mid, 1.3f, 1.42f); b.At(w1.X, w1.Y, w1.Z, side * 90).Box(len, .07f, .44f, Rock * .92f); w1 = R(mid, 0, 1.56f); Merlons(w1.X, w1.Z, side * 90, len, 1.36f, 5); w1 = R(q * (side == 0 ? .82f : .6f), -.1f, 1.64f); b.At(w1.X, w1.Y, w1.Z, side * 90).Block(.2f, 1.0f, .2f, Rock, side * 3 + q + 5, .05f); for (int i = 0; i < 9; i++) { w1 = R(q * (gap + .05f + i * (1.36f - gap) / 9), -.06f, 1.62f); b.At(w1.X, w1.Y, w1.Z, side * 90).Block(.17f, .2f + .08f * MeshData.Hash(side, i), .12f, Rock * .9f, side * 31 + i + q + 7, .12f); } w1 = R(q * (side == 0 ? 1f : .3f), .62f, 1.6f); b.At(w1.X, w1.Y, w1.Z, side * 90).Box(.05f, .28f, .03f, Dark); }
                        }
                        // Ecktürme
                        int tw = 0; foreach (var (x, z) in new[] { (-1.42f, 1.42f), (1.42f, 1.42f), (1.42f, -1.42f), (-1.42f, -1.42f) })
                        {
                            float up = tw < 2 ? 0 : .35f; b.At(x, 0, z).Lathe(16, wall, 1, 1, (.5f, -.1f), (.48f, .12f), (.4f, .26f), (.37f, 1.9f + up), (.47f, 2.08f + up), (.47f, 2.16f + up)); b.At(x, 2.16f + up, z).Lathe(16, Rock * .9f, 1, 1, (0, 0), (.5f, 0), (.5f, .06f), (0, .06f)); for (int i = 0; i < 8; i++) { float a = i * .7854f + .39f; b.At(x + MathF.Cos(a) * .42f, 2.21f + up, z + MathF.Sin(a) * .42f, 90 - a * 57.296f).Block(.2f, .26f, .12f, Rock * 1.04f, i + tw * 9, .05f); b.At(0, 0, 0).Beam(P(x + MathF.Cos(a) * .37f, 1.86f + up, z + MathF.Sin(a) * .37f), P(x + MathF.Cos(a) * .47f, 2.12f + up, z + MathF.Sin(a) * .47f), .07f, .07f, Rock * .85f); if (i % 2 == 0) b.Beam(P(x + MathF.Cos(a - .39f) * .33f, 2.2f + up, z + MathF.Sin(a - .39f) * .33f), P(x + MathF.Cos(a - .39f) * .33f, 2.66f + up, z + MathF.Sin(a - .39f) * .33f), .06f, .06f, s.Timber); }
                            for (int i = 0; i < 4; i++) b.At(x, 2.64f + up + i * .19f, z).Lathe(16, s.Roof * (1 - .03f * i), 1, 1, (0, -.02f), (.56f - i * .135f, -.04f), (.575f - i * .135f, 0), (.38f - i * .125f, .24f)); Banner(b, x, 3.36f + up, z, team, .55f); for (int i = 0; i < 3; i++) { float a = i * 2.1f + tw * 1.57f; Window(b, s, x + MathF.Cos(a) * .375f, .85f + i * .32f, z + MathF.Sin(a) * .375f, 90 - a * 57.296f, .08f, .22f, false); } tw++;
                        }
                        // Bergfried mit steilem Dach und Erkern
                        b.At(0, -.05f, -.25f).Box(1.42f, 2.75f, 1.3f, wall, .97f); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Quoins(b, x * .69f, 0, -.25f + z * .63f, 2.6f, x * 3 + z + 70); foreach (float y in new[] { .95f, 1.85f }) b.At(0, y, -.25f).Box(1.47f, .06f, 1.35f, Rock * .88f); b.At(0, 2.62f, -.25f).Box(1.62f, .1f, 1.5f, Rock * .92f);
                        Merlons(0, .43f, 0, 1.56f, 2.7f, 6); Merlons(0, -.93f, 0, 1.56f, 2.7f, 6); Merlons(.74f, -.25f, 90, 1.3f, 2.7f, 5); Merlons(-.74f, -.25f, 90, 1.3f, 2.7f, 5); b.Group(0, 0, -.25f); Pyramid(b, new Style { Roof = s.Roof, Timber = s.Timber, Thick = s.Thick, Courses = 6 }, .62f, 2.72f, 1.05f); b.Group(); Banner(b, 0, 3.72f, -.25f, team, .95f);
                        for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) { Window(b, s, (i - 1) * .42f, 1.18f + j * .86f, .4f - .01f * j, 0, .15f, .34f, false); Window(b, s, .7f, 1.18f + j * .86f, -.67f + i * .42f, 90, .15f, .34f, false); Window(b, s, -.7f, 1.18f + j * .86f, -.67f + i * .42f, -90, .15f, .34f, false); } foreach (int q in new[] { -1, 1 }) Drape(b, q * .21f, 1.8f, .4f, team, .8f);
                        // Torhaus mit Fallgitter
                        foreach (int q in new[] { -1, 1 }) { b.At(q * .52f, -.05f, 1.5f).Box(.34f, 1.85f, .62f, wall, .97f); Quoins(b, q * .67f, 0, 1.8f, 1.7f, q + 90); Torch(b, q * .52f, .62f, 1.88f); Drape(b, q * .52f, 1.62f, 1.8f, team, .62f); } b.At(0, 1.05f, 1.5f).Box(.74f, .74f, .56f, wall); b.At(0, 1.76f, 1.5f).Box(1.5f, .08f, .76f, Rock * .92f); Merlons(0, 1.8f, 0, 1.44f, 1.83f, 6); Merlons(0, 1.18f, 0, 1.44f, 1.83f, 6);
                        b.At(0, 0, 1.42f).Box(.7f, 1.05f, .05f, Dark); for (int i = 0; i < 6; i++) { b.At(0, 0, 0).Beam(P(-.29f + i * .116f, .12f, 1.74f), P(-.29f + i * .116f, 1.06f, 1.74f), .03f, .03f, Iron * .6f); b.Limb(P(-.29f + i * .116f, .12f, 1.74f), P(-.29f + i * .116f, .03f, 1.74f), .02f, .002f, Iron * .6f, 4); } for (int i = 0; i < 4; i++) b.Beam(P(-.34f, .25f + i * .24f, 1.75f), P(.34f, .25f + i * .24f, 1.75f), .025f, .035f, Iron * .55f); for (int i = 0; i < 7; i++) { float a = MathF.PI * (i + .5f) / 7; b.At(MathF.Cos(a) * .38f, .8f + MathF.Sin(a) * .3f, 1.8f).Block(.15f, .13f, .1f, Rock * 1.08f, i + 120, .06f); } Window(b, s, 0, 1.3f, 1.785f, 0, .16f, .24f, false); b.At(0, 1.28f, 1.8f); Shield(b, 0, 1.66f, 1.8f, .11f, paint);
                        Barrel(b, -.95f, 0, .95f); Barrel(b, -.8f, 0, 1.08f, .11f, .26f); Crate(b, .95f, 0, .95f, .28f, 20); Hay(b, 1.0f, 0, .3f, 80); Logs(b, -1.05f, 0, .2f, 3, .6f, .06f); Smoke(.35f, 3.3f, -.6f); Fire(.5f, 2.7f, .2f); Fire(-1.4f, 2.4f, 1.4f); Fire(-.4f, 2.6f, -.5f); m.Height = 4.2f; break;
                    }
                case Kind.Wall:
                    b.At(0, -.1f, 0).Box(.98f, .88f, .98f, Stone * .8f); int seed = v * 40;
                    for (int side = 0; side < 4; side++) for (int row = 0; row < 3; row++) for (int c = 0; c < 3; c++) { float a = side * MathF.PI / 2, lx = -.34f + c * .34f + (row % 2 == 0 ? .04f : -.04f), lz = .46f; b.At(lx * MathF.Cos(a) + lz * MathF.Sin(a), -.06f + row * .285f, -lx * MathF.Sin(a) + lz * MathF.Cos(a), side * 90).Block(.325f, .275f, .11f, Rock * (.96f + .1f * MeshData.Hash(seed, side * 9 + row * 3 + c)), seed + side * 9 + row * 3 + c, .07f); }
                    Paving2(b, seed); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) b.At(x * .36f, .82f, z * .36f, x * z * 4).Block(.29f, .24f, .29f, Rock * 1.03f, seed + x * 3 + z + 9, .07f); b.At(0, 0, 0); m.Height = 1; break;
                case Kind.Gate:
                    foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) for (int i = 0; i < 5; i++) b.At(x * .39f, -.05f + i * .24f, z * .39f, i % 2 * 90).Block(.25f, .245f, .23f, Rock, i + x * 3 + z * 7 + 30, .06f);
                    b.At(0, 0, 0); for (int i = 0; i < 6; i++) b.Beam(P(-.53f, 1.18f, -.43f + i * .172f), P(.53f, 1.18f, -.43f + i * .172f), .165f, .07f, Wood * (.92f + .1f * (i % 2))); foreach (int z in new[] { -1, 1 }) { b.Beam(P(-.54f, 1.12f, z * .5f), P(.54f, 1.12f, z * .5f), .09f, .13f, s.Timber); b.Beam(P(z * .5f, 1.12f, -.54f), P(z * .5f, 1.12f, .54f), .09f, .13f, s.Timber); foreach (int x in new[] { -1, 1 }) b.At(x * .4f, 1.21f, z * .4f).Block(.22f, .2f, .22f, Rock, x + z * 5 + 90, .06f); foreach (int x in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(x * .3f, .8f, z * .45f), P(x * .1f, 1.08f, z * .45f), .06f, .06f, s.Timber); }
                    Drape(b, 0, 1.12f, .52f, team, .34f); Banner(b, .4f, 1.4f, .4f, team, .5f); m.Height = 1.4f; break;
                case Kind.Marker:
                    var gray = new Rgb(0x9DA0A4, Mat.Rock); for (int i = 0; i < 9; i++) { float a = i * .698f; b.At(MathF.Cos(a) * .52f, -.05f, MathF.Sin(a) * .52f, 90 - i * 40).Block(.32f, .16f + .05f * (i % 2), .22f, Rock, i, .14f); } b.At(0, -.03f, 0).Cone(.5f, .46f, .15f, 14, new Rgb(0x8A8478, Mat.Masonry));
                    b.At(0, .1f, 0, 20).Lathe(6, gray, 1, .72f, (.33f, 0), (.31f, .3f), (.27f, 1.1f), (.21f, 1.72f), (.1f, 1.95f), (0, 1.99f)); b.At(0, 0, 0); foreach (float y in new[] { .68f, 1.22f }) { float r = y < 1 ? .31f : .278f; b.At(0, y, 0, 20).Lathe(6, team, 1, .74f, (r * .8f, 0), (r, .01f), (r * .985f, .13f), (r * .8f, .14f)); b.At(0, y - .02f, 0, 20).Lathe(6, Brass, 1, .74f, (r * .8f, 0), (r * 1.02f, 0), (r * 1.02f, .025f), (r * .8f, .025f)); }
                    for (int i = 0; i < 5; i++) { b.At(-.05f + .025f * (i % 2), .9f + i * .06f, .2f - .008f * i, 20).Box(.06f - .01f * (i % 3), .02f, .02f, new Rgb(0xE8D49A, Mat.Glow)); }
                    b.At(0, 2.22f, 0).Lathe(6, Rgb.Mix(team, new Rgb(0xFFFFFF), .25f).As(Mat.Glow), 1, 1, (0, -.17f), (.12f, 0), (0, .2f)); for (int i = 0; i < 3; i++) Torch(b, MathF.Cos(i * 2.094f) * .68f, 0, MathF.Sin(i * 2.094f) * .68f); m.Height = 2.5f; break;
            }
        }
        static void Paving2(MeshData b, int seed) { for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) b.At(-.32f + i * .32f, .76f, -.32f + j * .32f).Block(.31f, .075f, .31f, Rock * .95f, seed + i * 3 + j + 60, .06f); b.At(0, 0, 0); }
        static void Pyramid(MeshData b, Style s, float e, float y, float h)
        {
            for (int side = 0; side < 4; side++) for (int i = 0; i < s.Courses; i++)
                {
                    float a = side * MathF.PI / 2, t0 = i / (float)s.Courses, t1 = MathF.Min(1, (i + 1.15f) / s.Courses), e0 = e * (1 - t0) + .015f, e1 = e * (1 - t1) + .004f, y0 = y + h * t0 + s.Thick * .4f, y1 = y + h * t1;
                    V3 R(float x, float yy, float z) => P(x * MathF.Cos(a) + z * MathF.Sin(a), yy, -x * MathF.Sin(a) + z * MathF.Cos(a)); b.At(0, 0, 0).Slab(R(-e0, y0, e0), R(-e1, y1, e1), R(e1, y1, e1), R(e0, y0, e0), s.Thick, P(0, y - .5f, 0), s.Roof * (.95f + .1f * MeshData.Hash(i, side)), s.Roof * .7f);
                }
        }

        // ------------------------------------------------------------ Umgebung
        /// <summary>Felsgruppe aus einem großen und mehreren kleinen Brocken mit Geröll.</summary>
        static void Boulders(MeshData b, Rgb c, int v, Rgb scree)
        {
            float R(int i) => MeshData.Hash(v * 17 + 3, i);
            void Stone(float x, float y, float z, float w, float h, float d, int seed) { b.At(x, y, z, 360 * R(seed), 10 * (R(seed + 1) - .5f)).Blob(w, h, d, c * (.94f + .12f * R(seed + 2)), seed + v * 7, .1f, 15); b.At(x + w * .1f, y - h * .1f, z, 90 * R(seed + 3), 14 * (R(seed + 4) - .5f)).Block(w * 1.34f, h * .86f, d * 1.3f, c * (.9f + .12f * R(seed + 5)), seed + v, .16f); }
            Stone(0, .13f, 0, .34f, .33f, .3f, 1); Stone(.29f, .06f, .17f, .19f, .19f, .17f, 11); Stone(-.27f, .05f, .2f, .16f, .16f, .17f, 21); Stone(-.17f, .07f, -.26f, .19f, .2f, .15f, 31); if (v % 2 == 0) Stone(.22f, .05f, -.25f, .13f, .13f, .13f, 41);
            for (int i = 0; i < 16; i++) { float a = i * 2.4f + v, q = .36f + .16f * R(i + 60), w = .04f + .055f * R(i + 80); b.At(MathF.Cos(a) * q, -.02f, MathF.Sin(a) * q, i * 70).Block(w, w * .7f, w * .85f, scree * (.88f + .2f * R(i + 90)), i + v, .28f); }
        }
        static void Frond(MeshData b, float x, float z, float size, int n, int seed, Rgb g)
        { for (int i = 0; i < n; i++) { float a = i * 6.283f / n + seed; V3 o = P(MathF.Cos(a), 0, MathF.Sin(a)), side = P(-o.Z, 0, o.X), dir = (o + P(0, .75f, 0)).Normalized(), up = V3.Cross(side, dir); if (up.Y < 0) up = up * -1; b.At(0, 0, 0).Card(P(x, -.01f, z) + dir * (size * .5f), dir * (size * .5f), side * (size * .42f), P(0, 1, 0), g * (.85f + .25f * MeshData.Hash(seed, i))); } }
        static void Mushrooms(MeshData b, float x, float z, int n, int seed)
        { for (int i = 0; i < n; i++) { float a = i * 2.1f + seed, q = .035f * i, h = .04f + .03f * MeshData.Hash(seed, i), px = x + MathF.Cos(a) * q, pz = z + MathF.Sin(a) * q; b.At(0, 0, 0).Limb(P(px, -.02f, pz), P(px, h, pz), .009f, .008f, new Rgb(0xEFE6D2), 6); b.At(px, h, pz).Lathe(9, seed % 2 == 0 ? new Rgb(0xC4412E) : new Rgb(0xA9713E), 1, 1, (.0f, -.002f), (.03f, -.004f), (.027f, .012f), (.014f, .023f), (0, .026f)); if (seed % 2 == 0) for (int j = 0; j < 4; j++) b.At(px + MathF.Cos(j * 1.6f) * .016f, h + .019f, pz + MathF.Sin(j * 1.6f) * .016f).Blob(.004f, .003f, .004f, new Rgb(0xFFF8E8), 0, 0, 4); } b.At(0, 0, 0); }
        static void Nature(Model m, Kind k, int v)
        {
            var b = m.Parts[0].Mesh; float R(int i) => MeshData.Hash(v * 13 + 5, i); var bark = new Rgb(0x7A5C44, Mat.Bark);
            switch (k)
            {
                case Kind.Tree:
                    float s = .9f + .35f * R(1);
                    for (int i = 0; i < 4; i++) { float a = i * 1.57f + v; b.Limb(P(0, .1f * s, 0), P(MathF.Cos(a) * .17f * s, -.04f, MathF.Sin(a) * .17f * s), .045f * s, .015f, bark, 5); }
                    // Unterholz am Stammfuß
                    var fern = new Rgb(0x5E8E44, Mat.Needle); for (int i = 0; i < 2 + v % 2; i++) { float a = i * 2.3f + v * 1.3f; Frond(b, MathF.Cos(a) * (.3f + .1f * R(i + 70)), MathF.Sin(a) * (.3f + .1f * R(i + 71)), .24f + .08f * R(i + 72), 6, i + v, fern); }
                    if (v % 3 == 1) Mushrooms(b, .2f, -.16f, 4, v); if (v % 4 == 2) { b.Limb(P(-.38f, .03f, .1f), P(-.1f, .035f, .38f), .035f, .026f, bark * .9f, 7); b.Limb(P(-.26f, .04f, .22f), P(-.3f, .11f, .3f), .012f, .004f, bark * .9f, 5); }
                    if (v == 6 || v == 7)
                    {
                        // Birke: schlanker heller Stamm, lockere hängende Krone
                        var white = new Rgb(0xE9E4D8, Mat.Plaster); float h = 1.75f * s; V3 S(float t) => P(.07f * s * MathF.Sin(t * 2.4f + v), h * t - .05f, .05f * s * MathF.Sin(t * 3.1f)); for (int i = 0; i < 7; i++) b.Limb(S(i / 7f), S((i + 1) / 7f), (.062f - .0075f * i) * s, (.0545f - .0075f * i) * s, white, 9);
                        for (int i = 0; i < 16; i++) { float t = .04f + .68f * i / 16f, a = i * 2.4f, q = (.060f - .052f * t) * s; var c = S(t); b.At(c.X + MathF.Cos(a) * q, c.Y, c.Z + MathF.Sin(a) * q, 90 - a * 57.3f).Box(.05f * s * (1 - t * .5f), .014f, .012f, Dark); } b.At(0, 0, 0);
                        var g = Rgb.Mix(new Rgb(0xA3BC52, Mat.Leaf), new Rgb(0xD0B848, Mat.Leaf), v == 7 ? .42f : .04f); for (int p = 0; p < 11; p++)
                        {
                            float t = .42f + .056f * p, a = p * 2.39996f + v, q = (.4f - .3f * MathF.Abs(t - .62f) * 1.8f) * s * (p % 3 == 0 ? .5f : 1); var o = S(t); V3 c = o + P(MathF.Cos(a) * q, .06f * s, MathF.Sin(a) * q); b.Limb(o, c, .014f * s, .005f, white * .8f, 5); float r = (.2f - .06f * MathF.Max(0, t - .6f)) * s;
                            for (int i = 0; i < 13; i++) { float yy = 1 - 2 * (i + .5f) / 13, rr = MathF.Sqrt(1 - yy * yy), w = i * 2.39996f + p; var d = P(MathF.Cos(w) * rr, yy, MathF.Sin(w) * rr); var side = V3.Cross(MathF.Abs(d.Y) > .9f ? P(1, 0, 0) : P(0, 1, 0), d).Normalized(); var up = V3.Cross(d, side); b.Card(c + P(d.X, d.Y * 1.25f - .15f, d.Z) * (r * .75f), side * (r * .66f), (up + P(0, -.35f, 0)) * (r * .66f), (d + P(MathF.Cos(a), .5f, MathF.Sin(a)) * .7f).Normalized(), g * (.82f + .2f * (yy * .5f + .5f) + .12f * R(i + p * 13))); }
                        }
                        m.Height = 1.7f * s;
                    }
                    else if (v % 3 < 2)
                    {
                        // Nadelbaum: Zweigquirle, nach oben kürzer, leicht hängend
                        float h = 1.95f * s; b.Limb(P(0, -.05f, 0), P(0, h * .55f, 0), .075f * s, .045f * s, bark, 8); b.Limb(P(0, h * .55f, 0), P(0, h, 0), .045f * s, .01f, bark, 6); var g = Rgb.Mix(new Rgb(0x3E8058, Mat.Needle), new Rgb(0x5A8F48, Mat.Needle), R(2)); const int levels = 14;
                        for (int i = 0; i < levels; i++)
                        {
                            float t = i / (levels - 1f), y = h * (.17f + .8f * t), len = (.56f * MathF.Pow(1 - t, .9f) + .13f) * s; int n = Math.Max(5, 9 - i / 3);
                            for (int j = 0; j < n; j++) { float a = (j + .5f * (i % 2) + .3f * R(i * 11 + j)) * MathF.PI * 2 / n, l = len * (.88f + .24f * R(i * 7 + j)); V3 o = P(MathF.Cos(a), 0, MathF.Sin(a)), side = P(-o.Z, 0, o.X); V3 dir = (o + P(0, -.5f + .75f * t * t, 0)).Normalized(), up = V3.Cross(side, dir); if (up.Y < 0) up = up * -1; b.Card(P(0, y, 0) + dir * (l * .5f), dir * (l * .5f), side * (l * .5f), (up + o * .7f).Normalized(), g * (.78f + .34f * t + .1f * R(i + j))); }
                        }
                        for (int j = 0; j < 3; j++) { float a = j * 2.1f; b.Card(P(0, h * 1.0f, 0), P(0, .17f * s, 0), P(MathF.Cos(a), 0, MathF.Sin(a)) * (.07f * s), P(0, 1, 0), g * 1.15f); } m.Height = 1.8f * s;
                    }
                    else
                    {
                        // Laubbaum: Äste und Krone aus Blattbüscheln
                        var g = Rgb.Mix(new Rgb(0x6E9A3C, Mat.Leaf), new Rgb(0xA9A342, Mat.Leaf), R(3) * .8f); var fork = P(0, .55f * s, 0); b.Limb(P(0, -.05f, 0), fork, .085f * s, .062f * s, bark, 8);
                        var puffs = new List<(V3 c, float r)> { (P(0, 1.18f * s, 0), .36f * s) }; for (int i = 0; i < 6; i++) { float a = i * 1.047f + v + R(i) * .5f, q = .34f * s; puffs.Add((P(MathF.Cos(a) * q, (.88f + .22f * R(i + 9)) * s, MathF.Sin(a) * q), (.25f + .07f * R(i + 20)) * s)); }
                        foreach (var (c, r) in puffs)
                        {
                            b.Limb(fork, V3.Mix(fork, c, .85f), .035f * s, .012f, bark, 5); b.At(c.X, c.Y, c.Z).Blob(r * .72f, r * .66f, r * .72f, (g * .62f).As(Mat.Grass), v, .1f, 8); b.At(0, 0, 0); const int n = 17;
                            for (int i = 0; i < n; i++) { float yy = 1 - 2 * (i + .5f) / n, rr = MathF.Sqrt(1 - yy * yy), a = i * 2.39996f + c.X * 9; var d = P(MathF.Cos(a) * rr, yy, MathF.Sin(a) * rr); var side = V3.Cross(MathF.Abs(d.Y) > .9f ? P(1, 0, 0) : P(0, 1, 0), d).Normalized(); var up = V3.Cross(d, side); float tw = i * 1.7f; V3 e = side * MathF.Cos(tw) + up * MathF.Sin(tw), f = up * MathF.Cos(tw) - side * MathF.Sin(tw), n2 = (d + (c + d * r - P(0, .95f * s, 0)).Normalized() * .8f).Normalized(); b.Card(c + d * (r * .82f), (e + d * .25f) * (r * .62f), f * (r * .62f), n2, g * (.8f + .22f * (yy * .5f + .5f) + .14f * R(i + 40))); }
                        }
                        m.Height = 1.5f * s;
                    }
                    break;
                case Kind.Berries:
                    var bg = new Rgb(0x5F9446, Mat.Leaf); for (int p = 0; p < 4; p++) { float a = p * 1.7f + v, q = p == 0 ? 0 : .2f; V3 c = P(MathF.Cos(a) * q, p == 0 ? .3f : .19f, MathF.Sin(a) * q); float r = p == 0 ? .27f : .2f; b.At(c.X, c.Y, c.Z).Blob(r * .75f, r * .7f, r * .75f, (bg * .6f).As(Mat.Grass), v + p, .12f, 8); b.At(0, 0, 0); for (int i = 0; i < 12; i++) { float yy = 1 - 1.5f * (i + .5f) / 12, rr = MathF.Sqrt(MathF.Max(0, 1 - yy * yy)), t = i * 2.39996f + p; var d = P(MathF.Cos(t) * rr, yy, MathF.Sin(t) * rr); var side = V3.Cross(MathF.Abs(d.Y) > .9f ? P(1, 0, 0) : P(0, 1, 0), d).Normalized(); b.Card(c + d * (r * .85f), side * (r * .68f), V3.Cross(d, side) * (r * .68f), d, bg * (.82f + .3f * R(i + p * 12))); if (i > 1) for (int z = 0; z < 2; z++) b.At(c.X + d.X * r * (1.08f + .1f * z), c.Y + d.Y * r - .035f * z, c.Z + d.Z * r * (1.08f - .1f * z)).Blob(.03f, .032f, .03f, new Rgb(0xDB2F5E), i, 0, 7); } } b.At(0, 0, 0); m.Height = .6f; break;
                case Kind.StoneRock:
                    var sc = new Rgb(0xC6BDAB, Mat.Rock); Boulders(b, sc, v, sc * 1.02f); for (int i = 0; i < 4; i++) { float a = i * 1.7f + v; b.At(MathF.Cos(a) * .2f, .34f - .05f * i, MathF.Sin(a) * .18f).Blob(.1f, .03f, .085f, new Rgb(0x7E9A4C, Mat.Grass), i, .25f, 8); } b.At(0, 0, 0); m.Height = .6f; break;
                case Kind.SilverRock:
                    // Glattes dunkles Gestein mit eingelagerten, schimmernden Adern
                    var ore = new Rgb(0x8E8E90, Mat.Silver); Boulders(b, ore, v + 4, new Rgb(0x7E7C7A, Mat.Rock)); b.At(0, 0, 0); m.Height = .6f; break;
            }
        }
    }

    /// <summary>Geländenetz und Geländehöhen; rein optisch.</summary>
    public sealed class Terrain
    {
        readonly World w; readonly float[] h;
        public const float WaterLevel = -.16f;

        public Terrain(World world)
        {
            w = world; int n = w.Size; h = new float[(n + 1) * (n + 1)];
            for (int y = 0; y <= n; y++) for (int x = 0; x <= n; x++)
                {
                    bool water = Is(x, y) || Is(x - 1, y) || Is(x, y - 1) || Is(x - 1, y - 1);
                    h[y * (n + 1) + x] = water ? -.4f : .07f * MathF.Sin(x * .55f) * MathF.Cos(y * .47f) + .05f * MeshData.Hash(x, y);
                }
            // Vorkommen, die allein zwischen Wasserfeldern liegen, bekommen eine kleine Insel
            foreach (var e in w.Nodes)
                for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { ref float c = ref h[(e.TY + j) * (n + 1) + e.TX + i]; if (c < 0) c = MathF.Max(c, .03f + .04f * MeshData.Hash(e.TX + i, e.TY + j)); }
        }
        bool Is(int x, int y) => w.InMap(x, y) && w.Ground[y * w.Size + x] == Ground.Water;
        float C(int x, int y) => h[Math.Clamp(y, 0, w.Size) * (w.Size + 1) + Math.Clamp(x, 0, w.Size)];
        /// <summary>Geländehöhe an beliebiger Stelle: weich zwischen den Feldecken, Uferlinien leicht verschlungen.</summary>
        public float Height(float x, float z)
        {
            float wx = x + .22f * MathF.Sin(z * 2.3f + x * .7f) + .1f * MathF.Sin(z * 5.1f), wz = z + .22f * MathF.Sin(x * 2.1f - z * .6f) + .1f * MathF.Sin(x * 4.7f);
            int ix = (int)MathF.Floor(wx), iz = (int)MathF.Floor(wz); float fx = wx - ix, fz = wz - iz; fx = fx * fx * (3 - 2 * fx); fz = fz * fz * (3 - 2 * fz);
            return (C(ix, iz) * (1 - fx) + C(ix + 1, iz) * fx) * (1 - fz) + (C(ix, iz + 1) * (1 - fx) + C(ix + 1, iz + 1) * fx) * fz;
        }
        public V3 Normal(float x, float z) { const float e = .12f; return new V3(Height(x - e, z) - Height(x + e, z), 2 * e, Height(x, z - e) - Height(x, z + e)).Normalized(); }
        /// <summary>Bodenart je Feld als Anteile: R Wiese, G Erde, B Wasser.</summary>
        public byte[] Splat()
        {
            int n = w.Size; var o = new byte[n * n * 4];
            for (int i = 0; i < n * n; i++) { var g = w.Ground[i]; o[i * 4] = (byte)(g == Ground.Meadow ? 255 : 0); o[i * 4 + 1] = (byte)(g == Ground.Dirt ? 255 : 0); o[i * 4 + 2] = (byte)(g == Ground.Water ? 255 : 0); int near = 0, cx = i % n, cy = i / n; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { if (!w.InMap(cx + a, cy + b)) continue; var t = w.Get(w.Occ[(cy + b) * n + cx + a]); if (t != null && t.Kind == Kind.Tree) near++; } o[i * 4 + 3] = (byte)Math.Min(255, near * 42); }
            return o;
        }
        public bool Water(int x, int y) => Is(x, y);
    }
}
