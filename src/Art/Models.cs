using System;
using System.Collections.Generic;
using Grenzmark.Sim;

namespace Grenzmark.Art
{
    public enum Motion { None, LegA, LegB, Arm, Wheel, Throw }
    public sealed class Part { public MeshData Mesh = new MeshData(); public V3 Pivot; public Motion Motion; }
    public sealed class Model { public readonly List<Part> Parts = new List<Part>(); public float Height = 1; }

    /// <summary>Alle Figuren und Gebäude, vollständig per Code entworfen. Blickrichtung +Z, ein Feld = 1 Einheit.</summary>
    public static class Models
    {
        public static readonly Rgb[] PlayerColors = { new Rgb(0x17A398), new Rgb(0xE4572E), new Rgb(0x8E5BD0), new Rgb(0xF2C230), new Rgb(0x3F6FD8), new Rgb(0xE77FB3), new Rgb(0xE8E6DF), new Rgb(0x4B5320) };
        public static readonly string[] PlayerColorNames = { "Türkis", "Rost", "Violett", "Gelb", "Blau", "Rosa", "Weiß", "Oliv" };
        static readonly Rgb Skin = new Rgb(0xD9A47C), Wood = new Rgb(0x8A6240), DarkWood = new Rgb(0x5C4230), Iron = new Rgb(0x9AA5AD), Stone = new Rgb(0xA8A296),
            Plaster = new Rgb(0xDCCDAE), Cloth = new Rgb(0xB9A684), Leather = new Rgb(0x6E4B33), Straw = new Rgb(0xD8B858), Dark = new Rgb(0x2E2A28);
        // Dachfarben der vier Völker: Stroh, Schiefer, Filz, Kupfergrün
        static readonly Rgb[] Roofs = { new Rgb(0xC79A4B), new Rgb(0x5F6B78), new Rgb(0xA4553F), new Rgb(0x5E9482), new Rgb(0xD9883A), new Rgb(0x55702F) };

        public static Model Build(Kind k, int owner, Faction faction, int variant = 0)
        {
            var team = owner >= 0 ? PlayerColors[owner % 8] : new Rgb(0xB8B4AA);
            var m = new Model();
            var body = new Part(); m.Parts.Add(body);
            var b = body.Mesh; var roof = Roofs[(int)faction];
            switch (k)
            {
                case Kind.Settler: Person(m, Cloth, team, .8f); m.Parts.Add(Arm(a => { a.At(0, -.02f, 0, 0, 70).Box(.035f, .42f, .035f, Wood); a.At(0, .1f, .4f).Box(.05f, .16f, .09f, Iron); })); break;
                case Kind.Spearman:
                    Person(m, team, Leather, .9f); b.At(0, .83f, 0).Cone(.13f, .02f, .12f, 6, Leather);
                    b.At(-.2f, .33f, .1f, 0, 90).Cone(.17f, .17f, .04f, 6, team * .8f);
                    m.Parts.Add(Arm(a => { a.At(0, -.45f, .05f, 0, 8).Box(.035f, 1.25f, .035f, Wood); a.At(0, .78f, .22f, 0, 8).Cone(.05f, 0, .18f, 4, Iron); })); break;
                case Kind.Swordsman:
                    Person(m, Iron * .85f, team, .95f); b.At(0, .82f, 0).Cone(.13f, .07f, .13f, 7, Iron); b.At(0, .94f, 0).Box(.04f, .12f, .2f, team);
                    b.At(-.22f, .3f, .12f).Box(.3f, .42f, .05f, team, .8f); b.At(-.22f, .46f, .15f).Box(.08f, .08f, .04f, Iron);
                    m.Parts.Add(Arm(a => { a.At(0, 0, .05f, 0, 30).Box(.045f, .5f, .02f, Iron * 1.15f); a.At(0, 0, .05f, 0, 30).Box(.15f, .04f, .05f, DarkWood); })); break;
                case Kind.Archer:
                    Person(m, team * .85f, Leather, .85f); b.At(0, .74f, -.02f).Cone(.15f, .02f, .2f, 6, team * .7f); b.At(.05f, .38f, -.14f, 0, -15).Cone(.05f, .06f, .3f, 5, Leather);
                    m.Parts.Add(Arm(a => { a.At(0, -.02f, .2f, 0, 25).Box(.03f, .32f, .03f, Wood); a.At(0, -.02f, .2f, 0, 155).Box(.03f, .32f, .03f, Wood); a.At(0, 0, 0, 0, 90).Box(.05f, .2f, .05f, Skin); })); break;
                case Kind.Scout: Horse(m, new Rgb(0xB08A5E)); Rider(b, team, Leather); b.At(.2f, .75f, -.1f).Box(.02f, .75f, .02f, Wood); b.At(.2f, 1.28f, -.24f).Box(.02f, .2f, .28f, team); m.Height = 1.5f; break;
                case Kind.Rider:
                    Horse(m, new Rgb(0x5A4438)); b.At(0, .5f, 0).Box(.33f, .14f, .62f, team, .9f); Rider(b, Iron * .85f, team); b.At(0, 1.27f, 0).Cone(.12f, .03f, .13f, 7, Iron);
                    m.Parts.Add(Arm(a => { a.At(0, 0, -.3f, 0, 80).Box(.04f, 1.3f, .04f, Wood); a.At(0, .22f, .97f, 0, 80).Cone(.05f, 0, .2f, 4, Iron); }, new V3(.2f, .92f, .05f))); m.Height = 1.5f; break;
                case Kind.Catapult:
                    b.At(-.28f, .22f, 0).Box(.1f, .12f, 1.2f, Wood); b.At(.28f, .22f, 0).Box(.1f, .12f, 1.2f, Wood);
                    b.At(0, .22f, .5f).Box(.6f, .1f, .1f, DarkWood); b.At(0, .22f, -.5f).Box(.6f, .1f, .1f, DarkWood);
                    b.At(-.28f, .3f, .1f).Box(.09f, .5f, .12f, DarkWood); b.At(.28f, .3f, .1f).Box(.09f, .5f, .12f, DarkWood); b.At(0, .74f, .1f).Box(.66f, .08f, .1f, Wood); b.At(0, .45f, .52f).Box(.5f, .2f, .03f, team);
                    foreach (var (x, z) in new[] { (-.38f, .4f), (.38f, .4f), (-.38f, -.4f), (.38f, -.4f) }) { b.At(x + .04f, .2f, z, 90, 90).Cone(.2f, .2f, .08f, 9, DarkWood); }
                    var arm = new Part { Motion = Motion.Throw, Pivot = new V3(0, .35f, .1f) };
                    arm.Mesh.At(0, 0, 0, 180, 70).Box(.07f, .9f, .07f, Wood); arm.Mesh.At(0, .32f, -.85f).Cone(.08f, .15f, .1f, 6, Leather); m.Parts.Add(arm); break;

                case Kind.Healer:
                    Person(m, new Rgb(0xE9E2CF), team, .85f); b.At(0, 0.12f, 0).Cone(.17f, .13f, .25f, 7, new Rgb(0xE9E2CF)); b.At(.16f, .28f, -.06f).Box(.14f, .14f, .1f, Leather);
                    m.Parts.Add(Arm(a => { a.At(0, -.4f, .05f).Box(.035f, .95f, .035f, Wood); a.At(0, .55f, .05f).Blob(.1f, .09f, .1f, new Rgb(0x6FAE4E), 3, .2f); })); break;
                case Kind.Ram:
                    foreach (var (x, z) in new[] { (-.36f, .42f), (.36f, .42f), (-.36f, -.42f), (.36f, -.42f) }) { b.At(x, .17f, z, 90, 90).Cone(.17f, .17f, .08f, 9, DarkWood); b.At(x * .85f, .15f, z).Box(.07f, .6f, .07f, Wood); }
                    b.At(0, .72f, 0).Gable(.95f, .38f, 1.35f, Leather, team); b.At(0, .15f, 0).Box(.62f, .07f, 1.2f, Wood);
                    var log = new Part { Motion = Motion.Arm, Pivot = new V3(0, .8f, 0) }; log.Mesh.At(0, -.38f, -.7f, 0, 90).Cone(.1f, .1f, 1.5f, 7, DarkWood); log.Mesh.At(0, -.38f, .8f, 0, 90).Cone(.13f, .06f, .18f, 6, Iron); m.Parts.Add(log); m.Height = 1.2f; break;
                case Kind.Thresher:
                    Person(m, Cloth * .9f, team, .9f); b.At(0, .79f, 0).Cone(.24f, .06f, .1f, 8, Straw); b.At(0, .5f, 0).Box(.29f, .1f, .2f, team);
                    m.Parts.Add(Arm(a => { a.At(0, -.1f, .05f, 0, 20).Box(.035f, .8f, .035f, Wood); a.At(0, .62f, .32f, 0, 115).Box(.06f, .38f, .06f, DarkWood); })); break;
                case Kind.Hammerer:
                    Person(m, Iron * .7f, team, .95f); b.At(0, .5f, 0).Box(.38f, .12f, .26f, Iron); b.At(0, .8f, 0).Cone(.14f, .11f, .1f, 8, Iron * .9f); b.At(0, .62f, .09f).Box(.13f, .12f, .06f, new Rgb(0x9A5B34));
                    m.Parts.Add(Arm(a => { a.At(0, -.1f, .05f, 0, 15).Box(.045f, .7f, .045f, Wood); a.At(0, .52f, .2f, 0, 15).Box(.16f, .17f, .34f, Iron * .8f); })); break;
                case Kind.HorseArcher:
                    Horse(m, new Rgb(0xC9B08A)); Rider(b, team, Leather); b.At(0, 1.24f, 0).Cone(.17f, .05f, .12f, 7, new Rgb(0x7A5A40)); b.At(-.16f, .5f, -.22f, 0, -20).Cone(.05f, .07f, .32f, 5, team * .8f);
                    m.Parts.Add(Arm(a => { a.At(0, 0, .25f, 0, 30).Box(.03f, .28f, .03f, DarkWood); a.At(0, 0, .25f, 0, 150).Box(.03f, .28f, .03f, DarkWood); a.At(0, 0, 0, 0, 90).Box(.05f, .25f, .05f, Skin); }, new V3(.17f, .98f, .02f))); m.Height = 1.5f; break;
                case Kind.Harpooner:
                    Person(m, new Rgb(0x4E6A78), team, .9f); b.At(0, .76f, -.02f).Cone(.16f, .08f, .1f, 7, new Rgb(0x35505C)); b.At(-.08f, .3f, -.16f, 0, -8).Box(.03f, .8f, .03f, Wood); b.At(.02f, .3f, -.17f, 0, -8).Box(.03f, .8f, .03f, Wood); b.At(0, .34f, .1f).Box(.22f, .2f, .03f, team);
                    m.Parts.Add(Arm(a => { a.At(0, .1f, -.35f, 0, 80).Box(.04f, .9f, .04f, Wood); a.At(0, .26f, .52f, 0, 80).Cone(.07f, 0, .2f, 4, Iron); })); break;
                case Kind.SunRider:
                    Horse(m, new Rgb(0xE6DDCB)); b.At(0, .42f, 0).Box(.36f, .26f, .8f, team, .85f); Rider(b, new Rgb(0xD9B24A), team); b.At(0, 1.26f, 0).Cone(.13f, .08f, .12f, 8, new Rgb(0xE8C45A)); b.At(0, 1.42f, -.05f, 90, 90).Cone(.13f, .13f, .03f, 10, new Rgb(0xF6D870)); b.At(-.24f, .74f, .1f, 90, 90).Cone(.2f, .2f, .05f, 10, team);
                    m.Parts.Add(Arm(a => { a.At(0, -.1f, .05f, 0, 30).Box(.04f, .6f, .04f, Wood); a.At(0, .38f, .33f, 0, 30).Blob(.09f, .1f, .09f, Iron, 2, .3f); }, new V3(.2f, .95f, .05f))); m.Height = 1.6f; break;
                case Kind.Stalker:
                    Person(m, new Rgb(0x56703A), team, .85f); b.At(0, .36f, -.13f).Box(.32f, .32f, .06f, new Rgb(0x3E5A2C), .7f); b.At(0, .74f, -.02f).Cone(.15f, .03f, .17f, 6, new Rgb(0x3E5A2C)); b.At(0, .5f, .09f).Box(.2f, .06f, .03f, team);
                    m.Parts.Add(Arm(a => { a.At(0, 0, -.1f, 0, 90).Box(.06f, .5f, .05f, Wood); a.At(0, .02f, .3f, 90, 90).Box(.03f, .3f, .03f, DarkWood); a.At(0, .02f, .3f, -90, 90).Box(.03f, .3f, .03f, DarkWood); })); break;

                case Kind.Hall:
                    b.At(0, 0, 0).Box(3.5f, .25f, 3.5f, Stone); b.At(0, .25f, 0).Box(2.5f, 1.05f, 3.1f, Plaster); Beams(b, 2.5f, 1.05f, 3.1f, .25f);
                    b.At(0, 1.25f, 0).Gable(3.2f, 1.55f, 3.5f, roof, DarkWood, .85f); b.At(0, .2f, 1.62f).Box(.7f, .85f, .12f, DarkWood); b.At(0, .25f, 1.6f).Box(1f, 1.0f, .06f, Wood);
                    b.At(-1.2f, 0, -1.1f).Cone(.62f, .55f, 2.5f, 8, Stone); b.At(-1.2f, 2.5f, -1.1f).Cone(.78f, 0, 1.0f, 8, roof * .85f); Banner(b, -1.2f, 3.35f, -1.1f, team, 1.1f);
                    Drape(b, -.85f, 1.15f, 1.6f, team); Drape(b, .85f, 1.15f, 1.6f, team); m.Height = 3.4f; break;
                case Kind.Hut:
                    b.At(0, 0, 0, 90).Box(1.3f, .65f, 1.5f, Plaster); b.At(0, .6f, 0, 90).Gable(1.7f, .85f, 1.75f, roof, Wood); b.At(.1f, 0, .66f).Box(.32f, .5f, .06f, DarkWood);
                    b.At(-.45f, .9f, -.25f).Box(.2f, .7f, .2f, Stone); Drape(b, .5f, .6f, .67f, team, .6f); m.Height = 1.5f; break;
                case Kind.Depot:
                    b.At(0, 0, 0).Box(1.8f, .12f, 1.8f, Wood); foreach (var (x, z) in Corners(.75f)) b.At(x, 0, z).Box(.12f, .95f, .12f, DarkWood);
                    b.At(0, .95f, 0).Gable(1.95f, .5f, 1.95f, roof, team); b.At(-.4f, .12f, -.35f).Box(.5f, .4f, .5f, Wood); b.At(.3f, .12f, -.4f).Cone(.2f, .2f, .45f, 7, DarkWood);
                    for (int i = 0; i < 3; i++) b.At(.45f, .2f + i * .15f, .1f + (i % 2) * .05f, 0, 90).Cone(.08f, .08f, .6f, 6, Wood * 1.1f); m.Height = 1.4f; break;
                case Kind.Field:
                    b.At(0, 0, 0).Box(1.95f, .05f, 1.95f, new Rgb(0x7A5A3A));
                    for (int i = 0; i < 6; i++) for (int j = 0; j < 7; j++) { float g = MeshData.Hash(i, j); b.At(-.8f + i * .32f, .05f, -.84f + j * .28f, g * 40).Box(.12f, .2f + g * .14f, .14f, Rgb.Mix(Straw, new Rgb(0x8FA848), g * .6f), .4f); }
                    m.Height = .3f; break;
                case Kind.Barracks:
                    b.At(-.55f, 0, 0).Box(1.5f, .95f, 2.6f, Stone); b.At(-.55f, .95f, 0).Gable(1.85f, .85f, 2.8f, roof, Wood); b.At(.85f, 0, -.85f).Box(1.1f, 1.5f, .9f, Plaster); Beams(b, 1.1f, 1.5f, .9f, 0, .85f, -.85f);
                    b.At(.85f, 1.5f, -.85f).Cone(.95f, 0, .75f, 4, roof * .85f); b.At(.22f, 0, .5f).Box(.06f, .65f, .5f, DarkWood);
                    b.At(.9f, 0, .75f).Box(.08f, .75f, .08f, Wood); b.At(.9f, .5f, .75f).Box(.5f, .07f, .07f, Wood); b.At(.9f, .72f, .75f).Blob(.13f, .13f, .13f, Straw); Banner(b, 1.3f, 0, 1.25f, team, 1.6f); m.Height = 2.2f; break;
                case Kind.Range:
                    b.At(-.8f, 0, 0).Box(.95f, .85f, 2.5f, Wood); b.At(-.8f, .85f, 0).Gable(1.35f, .6f, 2.75f, roof, DarkWood);
                    for (int i = 0; i < 3; i++) { float z = -.9f + i * .85f; b.At(.95f, 0, z).Box(.07f, .5f, .07f, DarkWood); b.At(.95f, .6f, z, 90, 90).Cone(.3f, .3f, .08f, 10, Straw); b.At(.86f, .6f, z, 90, 90).Cone(.15f, .15f, .06f, 8, team); b.At(.84f, .6f, z, 90, 90).Cone(.05f, .05f, .07f, 6, Dark); }
                    Banner(b, -.1f, 0, 1.25f, team, 1.6f); m.Height = 1.5f; break;
                case Kind.Stable:
                    b.At(0, 0, -.6f).Box(2.7f, .85f, 1.3f, Wood); b.At(0, .85f, -.6f, 90).Gable(1.75f, .8f, 2.95f, roof, DarkWood);
                    for (int i = 0; i < 3; i++) b.At(-.85f + i * .85f, 0, .07f).Box(.5f, .65f, .05f, Dark);
                    foreach (float x in new[] { -1.3f, -.65f, 0, .65f, 1.3f }) b.At(x, 0, 1.3f).Box(.08f, .45f, .08f, DarkWood); b.At(0, .3f, 1.3f).Box(2.7f, .06f, .05f, Wood);
                    b.At(.8f, 0, .8f).Box(.55f, .3f, .4f, Straw); Banner(b, -1.3f, 0, .45f, team, 1.7f); m.Height = 1.7f; break;
                case Kind.Workshop:
                    b.At(-.3f, 0, -.4f).Box(2.1f, 1.2f, 1.7f, Plaster); Beams(b, 2.1f, 1.2f, 1.7f, 0, -.3f, -.4f); b.At(-.3f, 1.2f, -.4f, 90).Gable(2.05f, .8f, 2.4f, roof, DarkWood); b.At(-.3f, 0, .46f).Box(1.0f, .9f, .05f, DarkWood);
                    b.At(.95f, .05f, .95f, 0, 90).Cone(.12f, .12f, .9f, 7, Wood); b.At(1.2f, .05f, .9f, 0, 90).Cone(.12f, .12f, .9f, 7, Wood * .9f); b.At(1.25f, .4f, -.3f, 90, 90).Cone(.4f, .4f, .08f, 10, DarkWood); Banner(b, -1.3f, 0, 1.2f, team, 1.7f); m.Height = 1.9f; break;
                case Kind.Market:
                    b.At(0, 0, 0).Box(2.8f, .07f, 2.8f, Stone * .95f);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = i == 0 ? -.8f : i == 1 ? .8f : 0, z = i == 2 ? -.8f : .55f; var cl = i == 0 ? team : i == 1 ? new Rgb(0xE9E2CF) : roof;
                        foreach (var (u, v) in Corners(.45f)) b.At(x + u, .07f, z + v).Box(.06f, .85f, .06f, DarkWood);
                        b.At(x, .92f, z).Cone(.85f, 0, .45f, 4, cl); b.At(x, .07f, z + .2f).Box(.85f, .35f, .3f, Wood); b.At(x - .2f, .42f, z + .2f).Blob(.11f, .09f, .11f, new Rgb(0xC8502E)); b.At(x + .15f, .42f, z + .2f).Blob(.12f, .09f, .11f, Straw);
                    }
                    b.At(-1.1f, .07f, -1f).Cone(.18f, .18f, .4f, 7, Wood); b.At(1.05f, .07f, -.9f).Box(.4f, .35f, .4f, Wood); Banner(b, 1.25f, 0, 1.25f, team, 1.6f); m.Height = 1.5f; break;
                case Kind.Smithy:
                    b.At(-.2f, 0, -.1f).Box(1.2f, .8f, 1.4f, Stone); b.At(-.2f, .8f, -.1f).Gable(1.55f, .6f, 1.6f, roof, DarkWood); b.At(.6f, 0, -.5f).Box(.5f, 1.7f, .5f, Stone * .8f, .75f); b.At(.6f, .1f, -.23f).Box(.3f, .3f, .06f, new Rgb(0xFF8A30));
                    b.At(.62f, 0, .4f).Box(.16f, .25f, .16f, DarkWood); b.At(.62f, .25f, .4f).Box(.2f, .1f, .4f, Iron * .6f); Drape(b, -.2f, .75f, .62f, team, .7f); m.Height = 1.7f; break;
                case Kind.Tower:
                    b.At(0, 0, 0).Cone(.48f, .36f, 1.9f, 8, Stone); b.At(0, 1.9f, 0).Cone(.52f, .52f, .3f, 8, Wood); b.At(0, 2.2f, 0).Cone(.58f, 0, .6f, 8, roof); Drape(b, 0, 1.7f, .42f, team, .7f); Banner(b, 0, 2.7f, 0, team, .6f); m.Height = 2.7f; break;
                case Kind.Wall: b.At(0, 0, 0).Box(1f, .8f, 1f, Stone * (.95f + .08f * (variant % 3))); foreach (var (x, z) in Corners(.34f)) b.At(x, .8f, z).Box(.3f, .2f, .3f, Stone * .92f); m.Height = 1; break;
                case Kind.Gate:
                    foreach (var (x, z) in Corners(.4f)) b.At(x, 0, z).Box(.2f, 1.15f, .2f, Stone); b.At(0, 1.1f, 0).Box(1.04f, .22f, 1.04f, Wood); b.At(0, 1.32f, 0).Box(.8f, .1f, .8f, team); m.Height = 1.4f; break;

                case Kind.Tree:
                    float s = .85f + .35f * MeshData.Hash(variant, 1); int t = variant % 3;
                    b.At(0, -.1f, 0).Cone(.09f * s, .05f * s, .7f * s, 5, DarkWood);
                    if (t < 2) { var g = Rgb.Mix(new Rgb(0x2F6B4A), new Rgb(0x3E7F45), MeshData.Hash(variant, 2)); for (int i = 0; i < 3; i++) b.At(0, (.35f + i * .4f) * s, 0, variant * 37 + i * 25).Cone((.52f - i * .12f) * s, 0, .65f * s, 7, g * (1 + i * .08f)); m.Height = 1.8f * s; }
                    else { var g = Rgb.Mix(new Rgb(0x6E9A3C), new Rgb(0xA8A03C), MeshData.Hash(variant, 3)); b.At(0, .95f * s, 0, variant * 53).Blob(.5f * s, .5f * s, .48f * s, g, variant, .18f); b.At(.22f * s, .7f * s, .1f).Blob(.28f * s, .26f * s, .28f * s, g * .9f, variant + 9, .18f); m.Height = 1.5f * s; }
                    break;
                case Kind.Berries:
                    b.At(0, .22f, 0, variant * 40).Blob(.42f, .32f, .4f, new Rgb(0x4F8240), variant, .15f);
                    for (int i = 0; i < 9; i++) { float a = i * .7f + variant; b.At(MathF.Cos(a) * .36f, .2f + .22f * MeshData.Hash(variant, i), MathF.Sin(a) * .34f).Blob(.06f, .06f, .06f, new Rgb(0xD6336C)); } m.Height = .6f; break;
                case Kind.StoneRock: b.At(0, .1f, 0, variant * 47).Blob(.46f, .42f, .44f, new Rgb(0xB5AD9C), variant, .25f); b.At(.24f, .08f, .2f).Blob(.22f, .2f, .22f, new Rgb(0x9A9384), variant + 3, .25f); m.Height = .6f; break;
                case Kind.SilverRock:
                    b.At(0, .08f, 0, variant * 47).Blob(.45f, .34f, .43f, new Rgb(0x59606E), variant, .25f);
                    for (int i = 0; i < 4; i++) b.At(-.2f + .15f * i, .2f, .15f - .12f * (i % 3), i * 50, 14).Cone(.07f, 0, .42f - .05f * i, 5, new Rgb(0xDCEBF5)); m.Height = .6f; break;
                case Kind.Marker:
                    b.At(0, 0, 0).Cone(.62f, .55f, .15f, 6, Stone * .8f); b.At(0, .15f, 0, 20).Box(.5f, 1.9f, .36f, new Rgb(0x8C8F94), .6f); b.At(0, .7f, 0, 20).Box(.5f, .16f, .37f, team, .97f); b.At(0, 1.25f, 0, 20).Box(.43f, .12f, .33f, team, .97f);
                    b.At(0, 2.25f, 0, 45).Cone(.13f, 0, .22f, 4, team); b.At(0, 2.25f, 0, 45, 180).Cone(.13f, 0, .22f, 4, team); m.Height = 2.5f; break;
            }
            return m;
        }

        static (float, float)[] Corners(float r) => new[] { (-r, -r), (r, -r), (r, r), (-r, r) };
        static void Person(Model m, Rgb tunic, Rgb trim, float s)
        {
            var b = m.Parts[0].Mesh;
            b.At(0, .26f, 0).Box(.27f, .34f, .18f, tunic, .85f); b.At(0, .3f, 0).Box(.28f, .05f, .19f, trim); b.At(0, .7f, 0).Blob(.115f, .13f, .115f, Skin); b.At(-.17f, .32f, .02f).Box(.07f, .26f, .08f, tunic * .9f);
            b.At(0, .77f, -.03f).Blob(.12f, .08f, .11f, trim * .8f);
            foreach (int i in new[] { 0, 1 }) { var l = new Part { Motion = i == 0 ? Motion.LegA : Motion.LegB, Pivot = new V3(i == 0 ? -.07f : .07f, .28f, 0) }; l.Mesh.At(0, -.28f, 0).Box(.09f, .28f, .1f, Leather); m.Parts.Add(l); }
            m.Height = s;
        }
        static Part Arm(Action<MeshData> tool, V3? pivot = null)
        {
            var p = new Part { Motion = Motion.Arm, Pivot = pivot ?? new V3(.18f, .54f, .02f) };
            if (pivot == null) { p.Mesh.At(0, 0, 0, 0, 110).Box(.07f, .24f, .07f, Skin); p.Mesh.At(0, 0, 0); var hold = new MeshData(); tool(hold); for (int i = 0; i < hold.Pos.Count; i += 3) { var o = new V3(0, -.08f, .2f); p.Mesh.Raw(hold.Pos[i] + o, hold.Pos[i + 1] + o, hold.Pos[i + 2] + o, hold.Nor[i], hold.Col[i], hold.Col[i], hold.Col[i]); } }
            else tool(p.Mesh);
            return p;
        }
        static void Horse(Model m, Rgb c)
        {
            var b = m.Parts[0].Mesh;
            b.At(0, .38f, 0).Box(.27f, .28f, .78f, c, .88f); b.At(0, .55f, .32f, 0, 35).Box(.15f, .4f, .2f, c); b.At(0, .82f, .58f, 0, 25).Box(.14f, .17f, .3f, c * 1.05f, .8f); b.At(0, .6f, .3f, 0, 30).Box(.05f, .4f, .14f, Dark); b.At(0, .3f, -.42f, 0, -12).Box(.07f, .34f, .07f, Dark);
            int i = 0;
            foreach (var (x, z) in new[] { (-.09f, .28f), (.09f, .28f), (.09f, -.28f), (-.09f, -.28f) }) { var l = new Part { Motion = i++ % 2 == 0 ? Motion.LegA : Motion.LegB, Pivot = new V3(x, .42f, z) }; l.Mesh.At(0, -.42f, 0).Box(.08f, .42f, .09f, c * .85f); m.Parts.Add(l); }
        }
        static void Rider(MeshData b, Rgb tunic, Rgb trim)
        {
            b.At(0, .68f, 0).Box(.25f, .36f, .18f, tunic, .85f); b.At(0, .72f, 0).Box(.26f, .05f, .19f, trim); b.At(0, 1.15f, 0).Blob(.115f, .13f, .115f, Skin); b.At(0, 1.21f, -.03f).Blob(.12f, .08f, .11f, trim * .8f);
            b.At(-.17f, .42f, .06f).Box(.08f, .3f, .1f, Leather); b.At(.17f, .42f, .06f).Box(.08f, .3f, .1f, Leather);
        }
        static void Beams(MeshData b, float w, float h, float d, float y, float ox = 0, float oz = 0)
        {
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) b.At(ox + sx * w / 2, y, oz + sz * d / 2).Box(.12f, h, .12f, DarkWood);
            foreach (int sz in new[] { -1, 1 }) b.At(ox, y + h * .55f, oz + sz * d / 2).Box(w, .08f, .06f, DarkWood);
            foreach (int sx in new[] { -1, 1 }) b.At(ox + sx * w / 2, y + h * .55f, oz).Box(.06f, .08f, d, DarkWood);
        }
        static void Banner(MeshData b, float x, float y, float z, Rgb c, float h) { b.At(x, y, z).Box(.05f, h, .05f, DarkWood); b.At(x + .27f, y + h - .38f, z).Box(.5f, .34f, .03f, c); b.At(x + .27f, y + h - .26f, z).Box(.5f, .08f, .04f, c * 1.3f); }
        static void Drape(MeshData b, float x, float top, float z, Rgb c, float h = .8f) { b.At(x, top - h, z).Box(.26f, h, .03f, c); b.At(x, top - h * .6f, z).Box(.12f, .12f, .05f, new Rgb(0xF4EAD2)); }
    }

    /// <summary>Geländenetz und Geländehöhen; rein optisch.</summary>
    public sealed class Terrain
    {
        readonly World w; readonly float[] h;
        public const float WaterLevel = -.16f;
        static readonly Rgb Grass = new Rgb(0x7FA650), Meadow = new Rgb(0x98B25A), Dirt = new Rgb(0xB79A66), Sand = new Rgb(0xCDB987), Bed = new Rgb(0x4E7F86);

        public Terrain(World world)
        {
            w = world; int n = w.Size; h = new float[(n + 1) * (n + 1)];
            for (int y = 0; y <= n; y++) for (int x = 0; x <= n; x++)
                {
                    bool water = Is(x, y) || Is(x - 1, y) || Is(x, y - 1) || Is(x - 1, y - 1);
                    h[y * (n + 1) + x] = water ? -.4f : .07f * MathF.Sin(x * .55f) * MathF.Cos(y * .47f) + .05f * MeshData.Hash(x, y);
                }
        }
        bool Is(int x, int y) => w.InMap(x, y) && w.Ground[y * w.Size + x] == Ground.Water;
        float C(int x, int y) => h[Math.Clamp(y, 0, w.Size) * (w.Size + 1) + Math.Clamp(x, 0, w.Size)];
        public float Height(float x, float z)
        {
            int ix = (int)MathF.Floor(x), iz = (int)MathF.Floor(z); float fx = x - ix, fz = z - iz;
            return (C(ix, iz) * (1 - fx) + C(ix + 1, iz) * fx) * (1 - fz) + (C(ix, iz + 1) * (1 - fx) + C(ix + 1, iz + 1) * fx) * fz;
        }
        Rgb Tile(int x, int y)
        {
            x = Math.Clamp(x, 0, w.Size - 1); y = Math.Clamp(y, 0, w.Size - 1);
            switch (w.Ground[y * w.Size + x]) { case Ground.Meadow: return Meadow; case Ground.Dirt: return Dirt; case Ground.Water: return Bed; default: return Grass; }
        }
        Rgb Corner(int x, int y)
        {
            var c = Rgb.Mix(Rgb.Mix(Tile(x, y), Tile(x - 1, y), .5f), Rgb.Mix(Tile(x, y - 1), Tile(x - 1, y - 1), .5f), .5f);
            if (C(x, y) < -.3f) c = Rgb.Mix(c, Sand, .55f);
            return c;
        }
        public MeshData Build()
        {
            var m = new MeshData(); int n = w.Size;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    V3 a = new V3(x, C(x, y), y), b = new V3(x, C(x, y + 1), y + 1), c = new V3(x + 1, C(x + 1, y + 1), y + 1), d = new V3(x + 1, C(x + 1, y), y);
                    float s = .95f + .1f * MeshData.Hash(x + 7, y); Rgb ca = Corner(x, y) * s, cb = Corner(x, y + 1) * s, cc = Corner(x + 1, y + 1) * s, cd = Corner(x + 1, y) * s;
                    m.Raw(a, b, c, V3.Cross(b - a, c - a).Normalized(), ca, cb, cc);
                    m.Raw(a, c, d, V3.Cross(c - a, d - a).Normalized(), ca, cc, cd);
                    if (Math.Min(Math.Min(a.Y, b.Y), Math.Min(c.Y, d.Y)) < WaterLevel)
                    {
                        a.Y = b.Y = c.Y = d.Y = WaterLevel; var up = new V3(0, 1, 0); Rgb wa = new Rgb(0x3F8FA8) * (.97f + .06f * MeshData.Hash(x, y + 3));
                        m.Raw(a, b, c, up, wa, wa, wa); m.Raw(a, c, d, up, wa, wa * 1.04f, wa);
                    }
                }
            // Kartenrand
            Rgb e = new Rgb(0x4A4238);
            void Side(float x0, float z0, float x1, float z1, V3 nn) { V3 a = new V3(x0, .1f, z0), b = new V3(x1, .1f, z1), c = new V3(x1, -2.5f, z1), d = new V3(x0, -2.5f, z0); if (V3.Dot(V3.Cross(b - a, c - a), nn) < 0) { var t = a; a = b; b = t; t = c; c = d; d = t; } m.Raw(a, b, c, nn, e, e, e); m.Raw(a, c, d, nn, e, e, e); }
            Side(0, 0, n, 0, new V3(0, 0, -1)); Side(0, n, n, n, new V3(0, 0, 1)); Side(0, 0, 0, n, new V3(-1, 0, 0)); Side(n, 0, n, n, new V3(1, 0, 0));
            return m;
        }
    }
}
