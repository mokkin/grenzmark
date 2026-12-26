using System;
using System.Collections.Generic;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Bewegte Bauteile an Gebäuden: Turn dreht um X, Spin um Y, Sway pendelt, Pump hebt und senkt; Grate und Bridge öffnen sich für eigene Leute.</summary>
    /// <summary>
    /// Bewegung eines Gebäudeteils: Turn Wetterfahne, Spin dreht um X, Sway pendelt, Pump Blasebalg, Quintain Drehpuppe, Nod Pferdekopf,
    /// Hoist hebt und senkt eine Last am Seil (Rope) mit der Haspel (Wind); Speed ist dort der Hub. Sails: Mühlenflügel. Grate und Bridge: Burgtore. Stage: sichtbar, sobald das Schiff auf der Helling so weit gebaut ist (Speed = Anteil).
    /// </summary>
    public enum Motion { None, Turn, Spin, Sway, Pump, Grate, Bridge, Quintain, Nod, Hoist, Rope, Wind, Sails, Stage }
    public sealed class Part { public MeshData Mesh = new MeshData(); public V3 Pivot; public Motion Motion; public float Speed = 1; }
    /// <summary>Smoke: Schornsteine; Fire: Stellen, an denen ein beschädigtes Gebäude brennt. Airy: wirft keinen Schatten, dichtes Korn läge sonst selbst im Dunkeln.</summary>
    public sealed class Model { public Rig Rig; public readonly List<Part> Parts = new List<Part>(); public float Height = 1; public bool Airy; public readonly List<V3> Smoke = new List<V3>(), Fire = new List<V3>(); }

    /// <summary>Alle Figuren und Gebäude, vollständig per Code entworfen. Blickrichtung +Z, ein Feld = 1 Einheit.</summary>
    public static partial class Models
    {
        public static readonly Rgb[] PlayerColors = { new Rgb(0x17A398), new Rgb(0xE4572E), new Rgb(0x8E5BD0), new Rgb(0xF2C230), new Rgb(0x3F6FD8), new Rgb(0xE77FB3), new Rgb(0xE8E6DF), new Rgb(0x4B5320) };
        /// <summary>Dieselben Farben als pflanzengefärbter Stoff: gedeckter, wie Krapp, Waid und Wau sie hergeben. Die Oberfläche nutzt die kräftigen.</summary>
        public static readonly Rgb[] Dyes = { new Rgb(0x2E7D76), new Rgb(0xA9432B), new Rgb(0x6B4B8A), new Rgb(0xC39A36), new Rgb(0x365490), new Rgb(0xB56E8B), new Rgb(0xD2CDBF), new Rgb(0x555B2C) };
        public static readonly string[] PlayerColorNames = { "Türkis", "Rost", "Violett", "Gelb", "Blau", "Rosa", "Weiß", "Oliv" };
        static readonly Rgb[] Hair = { new Rgb(0x5A3A24, Mat.Fur), new Rgb(0xB9853E, Mat.Fur), new Rgb(0x2E2620, Mat.Fur), new Rgb(0x8E4A28, Mat.Fur), new Rgb(0x9A948A, Mat.Fur) };
        static readonly Rgb[] Skins = { new Rgb(0xE0AC84, Mat.Skin), new Rgb(0xC98F66, Mat.Skin), new Rgb(0xA87350, Mat.Skin) };
        static readonly Rgb Trousers = new Rgb(0x6E6250, Mat.Cloth), Linen = new Rgb(0xECE4D0, Mat.Cloth);
        static V3 P(float x, float y, float z) => new V3(x, y, z);

        /// <summary>Als Besitzer: Spielerfarbe offen lassen, eingefärbt wird beim Zeichnen.</summary>
        public const int Dyeable = -2;
        public static Rgb TeamColor(int owner) => owner >= 0 ? Dyes[owner % 8] : new Rgb(0xA8A498);
        public static Rgb SignalColor(int owner) => owner >= 0 ? PlayerColors[owner % 8] : new Rgb(0xB8B4AA);
        public static Model Build(Kind k, int owner, Faction faction, int variant = 0)
        {
            var team = (owner == Dyeable ? new Rgb(Rgb.Full, Rgb.Full, Rgb.Full) { Team = true } : TeamColor(owner)).As(Mat.Cloth);
            var m = new Model(); m.Parts.Add(new Part());
            if (k.Mobile()) { Unit(m, k, team, variant); Natural(m); } else if (k.Beast()) Animal(m, k, variant); else if (k.Scenery()) Nature(m, k, variant); else if (k == Kind.Relic) Relic(m, m.Parts[0].Mesh, variant); else if (Fits(k)) Raise(m, k, team, Of((int)faction), variant); else { House(m, k, team, (int)faction, variant); Moving(m, k, team, (int)faction, variant); }
            return m;
        }

        static void Quiver(MeshData b, float x, float y, float z, Rgb team) { b.At(0, 0, 0).Limb(P(x + .06f, y - .06f, z), P(x - .05f, y + .22f, z - .01f), .042f, .05f, Leather, 9); b.Limb(P(x - .035f, y + .185f, z - .01f), P(x - .045f, y + .21f, z - .01f), .055f, .055f, team, 9); for (int i = 0; i < 5; i++) { float a = i * 1.3f; V3 o = P(MathF.Cos(a) * .024f, 0, MathF.Sin(a) * .024f); b.Limb(P(x - .05f, y + .22f, z - .01f) + o, P(x - .08f, y + .33f, z - .012f) + o * 1.3f, .006f, .006f, Wood, 4); b.Beam(P(x - .07f, y + .28f, z - .012f) + o * 1.2f, P(x - .087f, y + .35f, z - .012f) + o * 1.3f, .022f, .006f, Linen); } }

        // ------------------------------------------------------------ Gebäude
        static void House(Model m, Kind k, Rgb team, int faction, int v)
        {
            var b = m.Parts[0].Mesh; var s = Of(faction); s.Homely = Homely(k, s); var paint = team.As(Mat.Planks); bool plain = s.Manner == Manner.Plain;
            void Smoke(float x, float y, float z) => m.Smoke.Add(P(x, y, z)); void Fire(float x, float y, float z) => m.Fire.Add(P(x, y, z)); void Drape(MeshData b, float x, float top, float z, Rgb c, float h = .8f) => Kit.Drape(b, x, top, z + (plain ? 0 : z < -.7f ? -.03f : .04f), c, h);
            switch (k)
            {
                case Kind.Hall:
                    Paving(b, -1.75f, -1.75f, 1.75f, 1.75f, 3); Paving(b, -.5f, 1.6f, .5f, 1.95f, 9);
                    Walls(b, s, 2.1f, 2.7f, 1.2f, 1.25f, 1); Roof(b, s, 2.1f, 2.7f, 1.2f, 1.25f, .26f);
                    // Querflügel
                    b.Group(.62f, 0, -.25f, 90); Walls(b, s, 1.35f, 1.7f, 1.05f, .85f, 2); Roof(b, s.AsWing(), 1.35f, 1.7f, 1.05f, .85f, .2f); Window(b, s, 0, .42f, .86f, 0, .34f, .38f); Window(b, s, 0, 1.2f, .86f, 0, .2f, .24f, false); b.Group();
                    // Rundturm mit Wehrgang
                    b.At(-1.12f, 0, -1.05f).Lathe(18, s.Tower, 1, 1, (.66f, -.1f), (.64f, .12f), (.56f, .22f), (.52f, 2.2f), (.62f, 2.34f)); Dress(b, s, -1.12f, -1.05f, .56f, .522f, .22f, 2.14f, paint); b.At(-1.12f, 2.34f, -1.05f).Lathe(18, s.Timber, 1, 1, (0, 0), (.68f, 0), (.68f, .07f), (0, .07f));
                    for (int i = 0; i < 10; i++) { float a = i * .628f, c = MathF.Cos(a), q = MathF.Sin(a); b.At(0, 0, 0).Beam(P(-1.12f + c * .62f, 2.4f, -1.05f + q * .62f), P(-1.12f + c * .62f, 2.86f, -1.05f + q * .62f), .06f, .06f, s.Timber); b.Beam(P(-1.12f + c * .54f, 2.1f, -1.05f + q * .54f), P(-1.12f + c * .66f, 2.36f, -1.05f + q * .66f), .06f, .06f, s.Timber); b.At(-1.12f + MathF.Cos(a + .314f) * .62f, 2.41f, -1.05f + MathF.Sin(a + .314f) * .62f, 90 - (a + .314f) * 57.296f).Box(.36f, .2f, .035f, i % 2 == 0 ? paint : s.Timber * 1.2f); }
                    if (!plain) Cap(b, s, -1.12f, 2.84f, -1.05f, .82f, s.Manner == Manner.Frankish ? 1.35f : 1.12f, false); else for (int i = 0; i < 4; i++) b.At(-1.12f, 2.82f + i * .24f, -1.05f).Lathe(18, s.Roof * (1 - .03f * i), 1, 1, (.0f, -.02f), (.82f - i * .2f, -.05f), (.84f - i * .2f, .0f), (.56f - i * .185f, .3f)); Banner(b, -1.12f, 3.72f, -1.05f, team, .95f);
                    for (int i = 0; i < 3; i++) { float a = 2.2f + i * 1.2f; Window(b, s, -1.12f + MathF.Cos(a) * .54f, .8f + i * .5f, -1.05f + MathF.Sin(a) * .54f, 90 - a * 57.296f, .13f, .26f, false); }
                    // Tor mit Vordach
                    Door(b, s, 0, .12f, 1.37f, 0, .62f, .82f); foreach (int q in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(q * .5f, .02f, 1.78f), P(q * .5f, 1.02f, 1.78f), .09f, .09f, s.Timber); Torch(b, q * .5f, .55f, 1.86f); Drape(b, q * .78f, 1.08f, 1.36f, team, .75f); Window(b, s, q * .42f, 1.42f, 1.36f, 0, .17f, .24f, false); }
                    b.Group(0, 0, 1.55f); Roof(b, s, .95f, .4f, 1.02f, .34f, .1f); b.Group(); foreach (float z in new[] { .55f, 1f }) Window(b, s, -1.06f, .5f, z, -90, .24f, .32f, true, true); Window(b, s, 1.06f, .5f, .95f, 90, .24f, .32f, true, true);
                    Chimney(b, s, .55f, 1.6f, .72f, 1.05f, .28f); Smoke(.55f, 2.85f, .72f); Barrel(b, 1.35f, 0, 1.25f); Barrel(b, 1.55f, 0, 1.02f, .11f, .26f); Crate(b, 1.4f, 0, .78f, .27f, 12); if (plain) { Sack(b, -1.42f, 0, .9f, .14f, 2); Sack(b, -1.55f, 0, .65f, .15f, 3); Hay(b, -1.45f, 0, .2f, 80); Bush(b, 1.55f, 1.55f, .17f, 2); } else Yard(b, s, team); Bush(b, -1.5f, 1.5f, .17f, 1);
                    Fire(.3f, 1.9f, .5f); Fire(-.5f, 1.8f, -.6f); Fire(.9f, 1.5f, -.3f); m.Height = 3.4f; break;
                case Kind.Hut:
                    b.Group(0, 0, -.12f, 90); Walls(b, s, 1.15f, 1.4f, .62f, .72f, 1 + v % 3); Roof(b, s, 1.15f, 1.4f, .62f, .72f, .18f); Window(b, s, 0, .2f, .71f, 0, .2f, .24f); Window(b, s, 0, .78f, .71f, 0, .13f, .16f, false); Window(b, s, 0, .2f, -.71f, 180, .2f, .24f); b.Group();
                    Door(b, s, .15f, .08f, .47f, 0, .28f, .46f); Window(b, s, -.32f, .24f, .465f, 0, .2f, .22f, true, true); Drape(b, .5f, .6f, .47f, team, .42f); Chimney(b, s, -.42f, .85f, -.3f, .75f, .2f); Smoke(-.42f, 1.8f, -.3f);
                    Logs(b, .78f, 0, -.35f, 3, .5f, .05f); Barrel(b, .74f, 0, .32f, .1f, .24f); Fence(b, P(-.9f, 0, .85f), P(-.15f, 0, .85f), s.Timber, .28f); Fence(b, P(.45f, 0, .85f), P(.9f, 0, .85f), s.Timber, .28f); for (int i = 0; i < 6; i++) b.At(-.75f + .11f * i, .03f, .68f + .05f * (i % 2)).Blob(.05f, .055f, .05f, new Rgb(0x6EA048, Mat.Grass), i, .15f, 7); b.At(0, 0, 0); Fire(.1f, 1.1f, 0); Fire(-.3f, .9f, .2f); m.Height = 1.5f; break;
                case Kind.Depot:
                    b.At(0, 0, 0); Footing(b, 1.75f, 1.6f, .12f, 4); for (int i = 0; i < 9; i++) b.Beam(P(-.84f, .125f, -.7f + i * .175f), P(.84f, .125f, -.7f + i * .175f), .165f, .04f, Wood * (.92f + .12f * (i % 2)));
                    foreach (int x in new[] { -1, 1 }) foreach (float z in new[] { -.7f, 0, .7f }) { b.Beam(P(x * .74f, .1f, z), P(x * .74f, .98f, z), .1f, .1f, s.Timber); b.Beam(P(x * .74f, .7f, z), P(x * .5f, .97f, z), .055f, .055f, s.Timber); }
                    foreach (int x in new[] { -1, 1 }) b.Beam(P(x * .74f, .98f, -.8f), P(x * .74f, .98f, .8f), .09f, .1f, s.Timber); foreach (float z in new[] { -.7f, 0, .7f }) b.Beam(P(-.8f, .98f, z), P(.8f, .98f, z), .08f, .09f, s.Timber);
                    Roof(b, s, 1.5f, 1.55f, 1f, .52f, .15f); foreach (int z in new[] { -1, 1 }) { if (s.Manner != Manner.Ottoman) b.At(0, 0, 0).Triangle(P(-.72f, 1.03f, z * .74f), P(.72f, 1.03f, z * .74f), P(0, 1.5f, z * .74f), P(0, 1, 0), s.Gable); Drape(b, 0, s.Manner == Manner.Ottoman ? 1.06f : 1.36f, z > 0 ? .76f : -.83f, team, .3f); }
                    b.At(0, .14f, -.68f).Box(1.4f, .5f, .04f, s.Wall.M == Mat.Planks ? s.Wall : Wood * .9f); Crate(b, -.46f, .14f, -.42f, .36f, 4); Crate(b, -.42f, .47f, -.43f, .24f, 20); Crate(b, -.08f, .14f, -.47f, .26f, -8); Barrel(b, .28f, .14f, -.45f, .13f, .32f); Barrel(b, .53f, .14f, -.3f, .13f, .32f, true); Sack(b, -.5f, .14f, .12f, .13f, 1); Sack(b, -.3f, .14f, .2f, .13f, 2, Straw); Sack(b, -.42f, .14f, .42f, .12f, 4);
                    Logs(b, .42f, .14f, .32f, 3, .62f, .062f); for (int i = 0; i < 5; i++) b.At(-.02f + .13f * (i % 3), .14f + .1f * (i / 3), .42f + .05f * (i % 2), i * 30).Block(.13f, .1f, .12f, Rock * 1.05f, i, .15f); Wheel(b, .93f, .22f, -.1f, .22f, .05f); b.At(0, 0, 0); Fire(.2f, 1.3f, 0); Fire(-.4f, 1.1f, .2f); m.Height = 1.4f; break;
                case Kind.Field: case Kind.Wheat: case Kind.Hopyard: case Kind.Mill: case Kind.Bakery: case Kind.Brewery: case Kind.Tavern: Provide(m, k, team, faction, v); break;
                case Kind.Harbor: Haven(m, team, faction, v); break;
                case Kind.Weir: Creel(m, team, v); break;
                case Kind.Barracks:
                    Paving(b, -.0f, .1f, 1.35f, 1.35f, 5); b.Group(-.62f, 0, 0); Walls(b, s, 1.3f, 2.5f, .95f, .8f, 6); Roof(b, s, 1.3f, 2.5f, .95f, .8f, .18f); Door(b, s, .66f, .08f, .45f, 90, .46f, .66f); foreach (float z in new[] { -.3f, 1f }) Window(b, s, .66f, .4f, z, 90, .18f, .28f); foreach (float z in new[] { -.8f, 0, .8f }) Window(b, s, -.66f, .42f, z, -90, .18f, .26f); Window(b, s, 0, .38f, 1.26f, 0, .26f, .32f); Drape(b, .42f, .92f, 1.27f, team, .62f); Drape(b, -.42f, .92f, 1.27f, team, .62f); b.Group();
                    b.Group(.78f, 0, -.8f); Footing(b, 1.02f, 1.02f, .2f, 8); b.At(0, .1f, 0).Box(.92f, 1.25f, .92f, s.Tower); DressBox(b, s, 0, 0, .92f, .92f, .14f, 1.3f); b.At(0, 1.3f, 0).Box(1.14f, .08f, 1.14f, s.Timber); b.At(0, 1.38f, 0).Box(1.04f, .42f, 1.04f, s.Gable); b.At(0, 0, 0); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { b.Beam(P(x * .52f, 1.36f, z * .52f), P(x * .52f, 1.82f, z * .52f), .08f, .08f, s.Timber); b.Beam(P(x * .46f, 1.02f, z * .46f), P(x * .55f, 1.32f, z * .55f), .06f, .06f, s.Timber); }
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
                    b.At(0, 0, 0); Fence(b, P(-1.35f, 0, .1f), P(-1.35f, 0, 1.35f), s.Timber); Fence(b, P(-1.35f, 0, 1.35f), P(.35f, 0, 1.35f), s.Timber); Fence(b, P(.95f, 0, 1.35f), P(1.35f, 0, 1.35f), s.Timber); Fence(b, P(1.35f, 0, 1.35f), P(1.35f, 0, .1f), s.Timber);
                    Hay(b, .95f, 0, .55f, 15); Hay(b, 1.05f, .26f, .5f, 40, .36f); Hay(b, 1.0f, 0, .92f, 80); b.At(-.75f, 0, .85f).Box(.7f, .2f, .26f, Wood, 1.12f); b.At(-.75f, .185f, .85f).Box(.7f, .02f, .24f, new Rgb(0x40595A)); Barrel(b, -1.12f, 0, .4f, .12f, .28f, true); Banner(b, -1.32f, 0, .02f, team, 1.7f); Drape(b, .42f, .82f, -.02f, team, .45f); Drape(b, -.42f, .82f, -.02f, team, .45f); Fire(.5f, 1.3f, -.6f); Fire(-.6f, 1.3f, -.6f); m.Height = 1.7f; break;
                case Kind.Workshop:
                    b.Group(-.32f, 0, -.42f, 90); Walls(b, s, 1.6f, 2.0f, 1.12f, .78f, 15); Roof(b, s, 1.6f, 2.0f, 1.12f, .78f, .2f); Window(b, s, 0, .5f, 1.01f, 0, .28f, .34f); Window(b, s, 0, 1.32f, 1.01f, 0, .18f, .2f, false); Window(b, s, 0, .5f, -1.01f, 180, .28f, .34f); b.Group();
                    b.At(-.32f, .06f, .385f).Box(1.02f, .84f, .05f, Dark); b.At(0, 0, 0); foreach (int q in new[] { -1, 1 }) { b.Group(-.32f + q * .52f, .06f, .42f, q * -62 + (q < 0 ? 0 : 0)); b.At(-q * .25f, 0, 0).Box(.5f, .82f, .05f, Wood); b.At(0, 0, 0).Beam(P(0, .08f, .04f), P(-q * .5f, .74f, .04f), .02f, .06f, s.Timber); b.Beam(P(0, .72f, .04f), P(-q * .5f, .72f, .04f), .02f, .06f, s.Timber); b.Beam(P(0, .1f, .04f), P(-q * .5f, .1f, .04f), .02f, .06f, s.Timber); b.Group(); } b.Beam(P(-.9f, .94f, .42f), P(.26f, .94f, .42f), .1f, .1f, s.Timber);
                    b.Beam(P(-.32f, 1.62f, .2f), P(-.32f, 1.62f, .85f), .08f, .09f, s.Timber); b.Limb(P(-.32f, 1.58f, .78f), P(-.32f, .95f, .78f), .01f, .01f, Rope, 5); b.At(-.32f, .88f, .78f).Blob(.03f, .05f, .03f, Iron, 1, 0, 7); b.At(0, 0, 0);
                    Logs(b, 1.1f, 0, .75f, 3, 1.05f, .085f); foreach (float x in new[] { -.85f, -.35f }) foreach (int q in new[] { -1, 1 }) { b.Beam(P(x, 0, .98f + q * .13f), P(x, .36f, .98f - q * .08f), .045f, .045f, DarkWood); } b.Beam(P(-1.15f, .32f, .98f), P(.05f, .32f, .98f), .13f, .1f, Wood * 1.08f); Wheel(b, 1.15f, .32f, -.35f, .32f, .07f); Wheel(b, 1.24f, .3f, -.55f, .3f, .07f); for (int i = 0; i < 4; i++) b.Beam(P(1.0f + i * .06f, 0, -.95f), P(.72f + i * .05f, 1.0f, -.98f), .05f, .1f, Wood * (.95f + .1f * (i % 2))); Barrel(b, .45f, 0, 1.2f, .11f, .26f); Banner(b, -1.32f, 0, 1.25f, team, 1.7f); Drape(b, .42f, 1.02f, .4f, team, .55f); Fire(-.3f, 1.6f, -.4f); Fire(.2f, 1.4f, -.2f); Fire(-.9f, 1.4f, -.5f); m.Height = 1.9f; break;
                case Kind.Market:
                    Paving(b, -1.38f, -1.38f, 1.38f, 1.38f, 17, .36f); var fruit = new[] { new Rgb(0x9C4630), new Rgb(0xB98B42), new Rgb(0x788748), new Rgb(0x5E3A4C) };
                    for (int i = 0; i < 3; i++)
                    {
                        float x = i == 0 ? -.78f : i == 1 ? .78f : 0, z = i == 2 ? -.8f : .5f; var cl = (i == 0 ? team : i == 1 ? Linen.As(Mat.Cloth) : s.Roof.As(Mat.Cloth)); b.Group(x, 0, z, i == 0 ? 8 : i == 1 ? -8 : 180);
                        foreach (int u in new[] { -1, 1 }) foreach (int w in new[] { -1, 1 }) b.Beam(P(u * .46f, .03f, w * .36f), P(u * .46f, w > 0 ? .82f : 1.02f, w * .36f), .05f, .05f, s.Timber);
                        // Gestreifte Markise mit Zackenrand
                        for (int q = 0; q < 6; q++) { float a = -.54f + q * .18f; var c = (q % 2 == 0 ? cl : Rgb.Mix(cl, i == 1 ? team : new Rgb(0xFFF8E8), i == 1 ? .8f : .75f)).As(Mat.Cloth); b.Slab(P(a, .8f, .52f), P(a, 1.06f, -.46f), P(a + .18f, 1.06f, -.46f), P(a + .18f, .8f, .52f), .02f, P(0, 0, 0), c, c * .85f); b.Triangle(P(a, .81f, .525f), P(a + .18f, .81f, .525f), P(a + .09f, .7f, .53f), P(a, .8f, .4f), c * .92f); b.Triangle(P(a, .81f, .525f), P(a + .18f, .81f, .525f), P(a + .09f, .7f, .53f), P(a, .8f, .7f), c * .8f); }
                        b.At(0, .03f, .2f).Box(.92f, .36f, .3f, Wood); b.At(0, .39f, .2f).Box(1f, .035f, .38f, DarkWood * 1.2f);
                        for (int q = 0; q < 3; q++) { b.At(-.31f + q * .31f, .42f, .2f).Box(.25f, .06f, .26f, Wood * 1.1f, 1.1f); for (int r = 0; r < 9; r++) b.At(-.31f + q * .31f + (r % 3 - 1) * .075f, .5f + .015f * (r % 2), .2f + (r / 3 - 1) * .075f).Blob(.042f, .04f, .042f, fruit[(q + i) % 4] * (.9f + .2f * MeshData.Hash(q, r)), r, 0, 7); }
                        b.Group();
                    }
                    Barrel(b, -1.12f, .04f, -1f, .15f, .36f); Barrel(b, -.82f, .04f, -1.14f, .13f, .3f, true); Crate(b, 1.06f, .04f, -.95f, .36f, 10); Crate(b, 1.02f, .38f, -.97f, .26f, 30); Sack(b, .72f, .04f, -1.12f, .14f, 3, Straw); Sack(b, -1.2f, .04f, -.6f, .13f, 5); Sack(b, 1.2f, .04f, -.5f, .13f, 6);
                    // Brunnen in der Mitte
                    b.At(0, .02f, -.05f).Lathe(14, Stone, 1, 1, (.27f, 0), (.27f, .24f), (.2f, .24f), (.2f, .1f), (0, .1f)); b.At(0, .13f, -.05f).Cone(.2f, .2f, .02f, 14, new Rgb(0x3B5355)); foreach (int q in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(q * .24f, .2f, -.05f), P(q * .24f, .72f, -.05f), .05f, .05f, s.Timber); b.Limb(P(-.26f, .62f, -.05f), P(.26f, .62f, -.05f), .03f, .03f, Wood, 7); b.Group(0, 0, -.05f, 90); Roof(b, s.Lean(.03f, 2), .38f, .5f, .74f, .2f, .06f); b.Group(); Banner(b, 1.28f, 0, 1.25f, team, 1.6f); Fire(-.8f, .9f, .5f); Fire(0, .9f, -.8f); m.Height = 1.5f; break;
                case Kind.Smithy:
                    b.Group(-.28f, 0, -.15f); Walls(b, s, 1.0f, 1.35f, .74f, .56f, 21); Roof(b, s, 1.0f, 1.35f, .74f, .56f, .16f); Door(b, s, -.12f, .08f, .69f, 0, .3f, .5f); Window(b, s, -.51f, .28f, 0, -90, .24f, .24f); Window(b, s, 0, .8f, .685f, 0, .13f, .15f, false); Drape(b, .28f, .72f, .69f, team, .46f); b.Group();
                    // Esse mit Glut und offenem Vordach
                    for (int i = 0; i < 5; i++) b.At(.58f, i * .17f - .04f, -.55f, i % 2 * 90).Block(.56f - .02f * i, .175f, .56f - .02f * i, Rock * .85f, i + 4, .05f); Chimney(b, s, .58f, .78f, -.55f, .85f, .3f); Smoke(.58f, 1.8f, -.55f); b.At(.58f, .22f, -.27f).Box(.32f, .26f, .05f, Dark); b.At(.58f, .22f, -.25f).Box(.28f, .13f, .05f, new Rgb(0xFF7A22, Mat.Glow)); b.At(.58f, .33f, -.235f).Blob(.08f, .07f, .03f, new Rgb(0xFFD060, Mat.Glow), 3, .2f, 7);
                    b.At(0, 0, 0); foreach (float z in new[] { -.2f, .72f }) b.Beam(P(.88f, 0, z), P(.88f, .66f, z), .06f, .06f, s.Timber); b.Beam(P(.88f, .66f, -.28f), P(.88f, .66f, .8f), .06f, .07f, s.Timber); b.Slab(P(.96f, .66f, -.24f), P(.28f, .86f, -.24f), P(.28f, .86f, .8f), P(.96f, .66f, .8f), .05f, P(.5f, 0, 0), s.Roof, s.Roof * .7f);
                    b.At(.56f, 0, .3f).Lathe(10, new Rgb(0x7A5638, Mat.Bark), 1, 1, (.13f, -.02f), (.12f, .22f), (0, .22f)); b.At(.56f, .22f, .3f).Box(.13f, .05f, .2f, Iron * .5f, .7f); b.At(.56f, .27f, .3f).Box(.11f, .08f, .26f, Iron * .62f); b.At(0, 0, 0).Limb(P(.56f, .32f, .43f), P(.56f, .33f, .56f), .045f, .008f, Iron * .62f, 7); b.Beam(P(.56f, .36f, .2f), P(.56f, .36f, .42f), .03f, .015f, new Rgb(0xFF8A30, Mat.Glow));
                    Barrel(b, .72f, 0, .64f, .11f, .24f); b.At(.72f, .225f, .64f).Cone(.085f, .085f, .012f, 10, new Rgb(0x3B5355)); for (int i = 0; i < 6; i++) b.At(.2f + .09f * (i % 3), -.02f + .07f * (i / 3), .82f + .05f * (i % 2)).Blob(.06f, .05f, .06f, new Rgb(0x34302E, Mat.Rock), i, .2f, 7, true); Shield(b, -.72f, .3f, .64f, .15f, paint); b.At(0, 0, 0); Fire(-.2f, 1.0f, 0); Fire(-.3f, .9f, -.4f); m.Height = 1.7f; break;
                case Kind.Tower:
                    b.At(0, 0, 0).Lathe(16, s.Tower, 1, 1, (.5f, -.1f), (.48f, .1f), (.41f, .22f), (.36f, 1.5f), (.47f, 1.74f)); Dress(b, s, 0, 0, .41f, .362f, .22f, 1.46f, paint); for (int i = 0; i < 12; i++) b.At(MathF.Cos(i * .5236f) * .45f, -.05f, MathF.Sin(i * .5236f) * .45f, 90 - i * 30).Block(.24f, .2f, .13f, Rock, i + 80, .12f);
                    // Rundum auskragende Plattform, auf der die Besatzung zwischen Brüstung und Dachstütze steht
                    b.At(0, TowerTop - .07f, 0).Lathe(24, s.Timber, 1, 1, (0, 0), (.64f, 0), (.64f, .07f), (0, .07f)); for (int i = 0; i < 16; i++) { float a = i * .3927f; b.At(0, 0, 0).Beam(P(MathF.Cos(a) * .2f, TowerTop + .004f, MathF.Sin(a) * .2f), P(MathF.Cos(a) * .63f, TowerTop + .004f, MathF.Sin(a) * .63f), .012f, .012f, s.Timber * .62f); }
                    for (int i = 0; i < 8; i++) { float a = i * .7854f; V3 At(float r, float y, float o = 0) => P(MathF.Cos(a + o) * r, y, MathF.Sin(a + o) * r); b.At(0, 0, 0).Beam(At(.38f, 1.38f), At(.58f, TowerTop - .06f), .055f, .055f, s.Timber); b.Beam(At(.6f, TowerTop), At(.6f, TowerTop + .33f), .05f, .05f, s.Timber); for (int j = 0; j < 3; j++) { float o = .3927f + (j - 1) * .235f; b.At(MathF.Cos(a + o) * .605f, TowerTop, MathF.Sin(a + o) * .605f, 90 - (a + o) * 57.296f).Box(.135f, j == 1 ? .2f : .29f, .03f, (i % 2 == 0 ? paint : s.Timber * 1.25f) * (.94f + .1f * MeshData.Hash(i, j))); } b.At(0, 0, 0).Beam(At(.6f, TowerTop + .19f), At(.6f, TowerTop + .19f, .7854f), .03f, .045f, s.Timber * .85f); }
                    for (int i = 0; i < 4; i++) { float a = i * 1.5708f + .7854f, c = MathF.Cos(a), q = MathF.Sin(a); b.At(0, 0, 0).Beam(P(c * .17f, TowerTop, q * .17f), P(c * .17f, 2.8f, q * .17f), .055f, .055f, s.Timber); b.Beam(P(c * .17f, 2.52f, q * .17f), P(c * .32f, 2.76f, q * .32f), .04f, .04f, s.Timber); }
                    if (!plain) Cap(b, s, 0, 2.78f, 0, .43f, s.Manner == Manner.Frankish ? .82f : .68f, false); else for (int i = 0; i < 3; i++) b.At(0, 2.76f + i * .17f, 0).Lathe(16, s.Roof * (1 - .03f * i), 1, 1, (0, -.01f), (.41f - i * .125f, -.035f), (.425f - i * .125f, 0), (.27f - i * .118f, .21f)); Banner(b, 0, 3.24f, 0, team, .55f); Door(b, s, 0, .06f, .42f, 0, .24f, .44f); foreach (float a in new[] { 90f, 200f, 300f }) Window(b, s, MathF.Sin(a / 57.296f) * .375f, 1f, MathF.Cos(a / 57.296f) * .375f, a, .07f, .24f, false); Drape(b, 0, 1.4f, .38f, team, .62f); Torch(b, .33f, .1f, .5f); Fire(0, 2.2f, 0); m.Height = 3.1f; break;
                case Kind.Fortress:
                    {
                        // Stroh und Zeltbahnen taugen nicht für eine Feste
                        s.Roof = s.Roof.M == Mat.Thatch ? new Rgb(0x9C6B42, Mat.Shingle) : s.Roof.M == Mat.Cloth ? new Rgb(0xB0604A, Mat.Tile) : s.Roof;
                        var wall = s.Manner == Manner.Stave ? new Rgb(0x9A958A, Mat.Masonry) : s.Tower * 1.02f; var Rock = plain || s.Manner == Manner.Stave ? Kit.Rock : Rgb.Mix(Kit.Rock, s.Tower.As(Mat.Rock), .72f); Paving(b, -1.8f, -1.8f, 1.8f, 1.8f, 41, .4f); void Merlons(float x, float z, float yaw, float len, float y, int n) { float a = yaw * MathF.PI / 180; for (int i = 0; i < n; i++) { float t = -len / 2 + (i + .5f) * len / n; b.At(x + t * MathF.Cos(a), y, z - t * MathF.Sin(a), yaw).Block(len / n * .58f, .24f, .17f, Rock * 1.04f, i + (int)(x * 9 + z * 5) + 40, .05f); } }
                        // Ringmauer mit Strebepfeilern und Wehrgang
                        for (int side = 0; side < 4; side++)
                        {
                            float a = side * MathF.PI / 2; V3 R(float lx, float y, float lz) => P(lx * MathF.Cos(a) + lz * MathF.Sin(a), y, -lx * MathF.Sin(a) + lz * MathF.Cos(a)); var c = R(0, 0, 1.42f); float gap = side == 0 ? .42f : 0;
                            foreach (int q in new[] { -1, 1 }) { float mid = q * (1.42f + gap) / 2, len = 1.42f - gap; var w1 = R(mid, -.1f, 1.42f); b.At(w1.X, w1.Y, w1.Z, side * 90).Box(len, 1.42f, .34f, wall, .985f); w1 = R(mid, 1.3f, 1.42f); b.At(w1.X, w1.Y, w1.Z, side * 90).Box(len, .07f, .44f, Rock * .92f); w1 = R(mid, 0, 1.56f); Merlons(w1.X, w1.Z, side * 90, len, 1.36f, 5); w1 = R(q * (side == 0 ? .82f : .6f), -.1f, 1.64f); b.At(w1.X, w1.Y, w1.Z, side * 90).Block(.2f, 1.0f, .2f, Rock, side * 3 + q + 5, .05f); for (int i = 0; i < 9; i++) { w1 = R(q * (gap + .05f + i * (1.36f - gap) / 9), -.06f, 1.62f); b.At(w1.X, w1.Y, w1.Z, side * 90).Block(.17f, .2f + .08f * MeshData.Hash(side, i), .12f, Rock * .9f, side * 31 + i + q + 7, .12f); } w1 = R(q * (side == 0 ? 1f : .3f), .62f, 1.6f); b.At(w1.X, w1.Y, w1.Z, side * 90).Box(.05f, .28f, .03f, Dark); }
                        }
                        // Ecktürme
                        int tw = 0; foreach (var (x, z) in new[] { (-1.42f, 1.42f), (1.42f, 1.42f), (1.42f, -1.42f), (-1.42f, -1.42f) })
                        {
                            float up = tw < 2 ? 0 : .35f; b.At(x, 0, z).Lathe(16, wall, 1, 1, (.5f, -.1f), (.48f, .12f), (.4f, .26f), (.37f, 1.9f + up), (.47f, 2.08f + up), (.47f, 2.16f + up)); Dress(b, s, x, z, .4f, .372f, .28f, 1.84f + up, paint); b.At(x, 2.16f + up, z).Lathe(16, Rock * .9f, 1, 1, (0, 0), (.5f, 0), (.5f, .06f), (0, .06f)); for (int i = 0; i < 8; i++) { float a = i * .7854f + .39f; b.At(x + MathF.Cos(a) * .42f, 2.21f + up, z + MathF.Sin(a) * .42f, 90 - a * 57.296f).Block(.2f, .26f, .12f, Rock * 1.04f, i + tw * 9, .05f); b.At(0, 0, 0).Beam(P(x + MathF.Cos(a) * .37f, 1.86f + up, z + MathF.Sin(a) * .37f), P(x + MathF.Cos(a) * .47f, 2.12f + up, z + MathF.Sin(a) * .47f), .07f, .07f, Rock * .85f); if (i % 2 == 0) b.Beam(P(x + MathF.Cos(a - .39f) * .33f, 2.2f + up, z + MathF.Sin(a - .39f) * .33f), P(x + MathF.Cos(a - .39f) * .33f, 2.66f + up, z + MathF.Sin(a - .39f) * .33f), .06f, .06f, s.Timber); }
                            if (!plain) Cap(b, s, x, 2.66f + up, z, .56f, s.Manner == Manner.Frankish ? 1.05f : .86f, false); else for (int i = 0; i < 4; i++) b.At(x, 2.64f + up + i * .19f, z).Lathe(16, s.Roof * (1 - .03f * i), 1, 1, (0, -.02f), (.56f - i * .135f, -.04f), (.575f - i * .135f, 0), (.38f - i * .125f, .24f)); Banner(b, x, 3.36f + up, z, team, .55f); for (int i = 0; i < 3; i++) { float a = i * 2.1f + tw * 1.57f; Window(b, s, x + MathF.Cos(a) * .375f, .85f + i * .32f, z + MathF.Sin(a) * .375f, 90 - a * 57.296f, .08f, .22f, false); } tw++;
                        }
                        // Bergfried mit steilem Dach und Erkern
                        b.At(0, -.05f, -.25f).Box(1.42f, 2.75f, 1.3f, wall, .97f); if (!plain) DressBox(b, s, 0, -.25f, 1.39f, 1.27f, 1.0f, 2.6f); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Quoins(b, x * .69f, 0, -.25f + z * .63f, 2.6f, x * 3 + z + 70, Rock); foreach (float y in new[] { .95f, 1.85f }) b.At(0, y, -.25f).Box(1.47f, .06f, 1.35f, Rock * .88f); b.At(0, 2.62f, -.25f).Box(1.62f, .1f, 1.5f, Rock * .92f);
                        Merlons(0, .43f, 0, 1.56f, 2.7f, 6); Merlons(0, -.93f, 0, 1.56f, 2.7f, 6); Merlons(.74f, -.25f, 90, 1.3f, 2.7f, 5); Merlons(-.74f, -.25f, 90, 1.3f, 2.7f, 5); b.Group(0, 0, -.25f); Pyramid(b, s.Lean(s.Thick, 6), .62f, 2.72f, 1.05f); b.Group(); Banner(b, 0, 3.72f, -.25f, team, .95f);
                        for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) { Window(b, s, (i - 1) * .42f, 1.18f + j * .86f, .4f - .01f * j, 0, .15f, .34f, false); Window(b, s, .7f, 1.18f + j * .86f, -.67f + i * .42f, 90, .15f, .34f, false); Window(b, s, -.7f, 1.18f + j * .86f, -.67f + i * .42f, -90, .15f, .34f, false); } foreach (int q in new[] { -1, 1 }) Drape(b, q * .21f, 1.8f, .4f, team, .8f);
                        // Torhaus mit Fallgitter
                        foreach (int q in new[] { -1, 1 }) { b.At(q * .52f, -.05f, 1.5f).Box(.34f, 1.85f, .62f, wall, .97f); Quoins(b, q * .67f, 0, 1.8f, 1.7f, q + 90, Rock); Torch(b, q * .52f, .62f, 1.88f); Drape(b, q * .52f, 1.62f, 1.8f, team, .62f); } b.At(0, 1.05f, 1.5f).Box(.74f, .74f, .56f, wall); b.At(0, 1.76f, 1.5f).Box(1.5f, .08f, .76f, Rock * .92f); Merlons(0, 1.8f, 0, 1.44f, 1.83f, 6); Merlons(0, 1.18f, 0, 1.44f, 1.83f, 6);
                        b.At(0, 0, 1.42f).Box(.7f, 1.05f, .05f, Dark); for (int i = 0; i < 6; i++) { b.At(0, 0, 0).Beam(P(-.29f + i * .116f, .12f, 1.74f), P(-.29f + i * .116f, 1.06f, 1.74f), .03f, .03f, Iron * .6f); b.Limb(P(-.29f + i * .116f, .12f, 1.74f), P(-.29f + i * .116f, .03f, 1.74f), .02f, .002f, Iron * .6f, 4); } for (int i = 0; i < 4; i++) b.Beam(P(-.34f, .25f + i * .24f, 1.75f), P(.34f, .25f + i * .24f, 1.75f), .025f, .035f, Iron * .55f); for (int i = 0; i < 7; i++) { float a = MathF.PI * (i + .5f) / 7; b.At(MathF.Cos(a) * .38f, .8f + MathF.Sin(a) * .3f, 1.8f).Block(.15f, .13f, .1f, Rock * 1.08f, i + 120, .06f); } Window(b, s, 0, 1.3f, 1.785f, 0, .16f, .24f, false); b.At(0, 1.28f, 1.8f); Shield(b, 0, 1.66f, 1.8f, .11f, paint);
                        Barrel(b, -.95f, 0, .95f); Barrel(b, -.8f, 0, 1.08f, .11f, .26f); Crate(b, .95f, 0, .95f, .28f, 20); Hay(b, 1.0f, 0, .3f, 80); Logs(b, -1.05f, 0, .2f, 3, .6f, .06f); Smoke(.35f, 3.3f, -.6f); Fire(.5f, 2.7f, .2f); Fire(-1.4f, 2.4f, 1.4f); Fire(-.4f, 2.6f, -.5f); m.Height = 4.2f; break;
                    }
                case Kind.Wonder: Wonder(m, b, team, faction % 9); break;
                case Kind.Abbey: if (s.Manner == Manner.Stave) StaveAbbey(m, b, team); else if (s.Manner == Manner.Ottoman) Tekke(m, b, team); else Abbey(m, b, team, faction); break;
                case Kind.Marker:
                    var gray = new Rgb(0x9DA0A4, Mat.Rock); for (int i = 0; i < 9; i++) { float a = i * .698f; b.At(MathF.Cos(a) * .52f, -.05f, MathF.Sin(a) * .52f, 90 - i * 40).Block(.32f, .16f + .05f * (i % 2), .22f, Rock, i, .14f); } b.At(0, -.03f, 0).Cone(.5f, .46f, .15f, 14, new Rgb(0x8A8478, Mat.Masonry));
                    b.At(0, .1f, 0, 20).Lathe(6, gray, 1, .72f, (.33f, 0), (.31f, .3f), (.27f, 1.1f), (.21f, 1.72f), (.1f, 1.95f), (0, 1.99f)); b.At(0, 0, 0); foreach (float y in new[] { .68f, 1.22f }) { float r = y < 1 ? .31f : .278f; b.At(0, y, 0, 20).Lathe(6, team, 1, .74f, (r * .8f, 0), (r, .01f), (r * .985f, .13f), (r * .8f, .14f)); b.At(0, y - .02f, 0, 20).Lathe(6, Brass, 1, .74f, (r * .8f, 0), (r * 1.02f, 0), (r * 1.02f, .025f), (r * .8f, .025f)); }
                    for (int i = 0; i < 5; i++) { b.At(-.05f + .025f * (i % 2), .9f + i * .06f, .2f - .008f * i, 20).Box(.06f - .01f * (i % 3), .02f, .02f, new Rgb(0xE8D49A, Mat.Glow)); }
                    b.At(0, 2.22f, 0).Lathe(6, Rgb.Mix(team, new Rgb(0xFFFFFF), .25f).As(Mat.Glow), 1, 1, (0, -.17f), (.12f, 0), (0, .2f)); for (int i = 0; i < 3; i++) Torch(b, MathF.Cos(i * 2.094f) * .68f, 0, MathF.Sin(i * 2.094f) * .68f); m.Height = 2.5f; break;
            }
        }
        /// <summary>Schlichte Häuser: bei den Osmanen verputzt mit Ziegeldach, bei den Wikingern unter Grassoden.</summary>
        static bool Homely(Kind k, Style s) => k is Kind.Hut or Kind.Bakery or Kind.Depot || k is Kind.Tavern or Kind.Mill && s.Manner == Manner.Ottoman;
        static void Pyramid(MeshData b, Style s, float e, float y, float h)
        {
            if (s.Manner != Manner.Plain) { Canopy(b, s, e, y, h); return; }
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
                        float h = 1.95f * s; b.Limb(P(0, -.05f, 0), P(0, h * .55f, 0), .075f * s, .045f * s, bark, 8); b.Limb(P(0, h * .55f, 0), P(0, h, 0), .045f * s, .01f, bark, 6); var g = Rgb.Mix(new Rgb(0x477A48, Mat.Needle), new Rgb(0x62894A, Mat.Needle), R(2)); const int levels = 14;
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
                        var puffs = new List<(V3 c, float r)> { (P(.05f * s * (R(50) - .5f), 1.2f * s, 0), .29f * s), (P(0, .98f * s, 0), .3f * s) }; for (int i = 0; i < 10; i++) { float a = i * 2.39996f + v + R(i) * .7f, q = (.24f + .2f * R(i + 30)) * s; puffs.Add((P(MathF.Cos(a) * q, (.74f + .056f * i + .1f * R(i + 9)) * s, MathF.Sin(a) * q), (.15f + .1f * R(i + 20)) * s)); }
                        foreach (var (c, r) in puffs)
                        {
                            b.Limb(fork, V3.Mix(fork, c, .85f), .035f * s, .012f, bark, 5); b.At(c.X, c.Y, c.Z).Blob(r * .7f, r * .62f, r * .7f, (g * .58f).As(Mat.Grass), v, .2f, 7); b.At(0, 0, 0); const int n = 13;
                            for (int i = 0; i < n; i++) { float yy = 1 - 2 * (i + .5f) / n, rr = MathF.Sqrt(1 - yy * yy), a = i * 2.39996f + c.X * 9; var d = P(MathF.Cos(a) * rr, yy, MathF.Sin(a) * rr); var side = V3.Cross(MathF.Abs(d.Y) > .9f ? P(1, 0, 0) : P(0, 1, 0), d).Normalized(); var up = V3.Cross(d, side); float tw = i * 1.7f; V3 e = side * MathF.Cos(tw) + up * MathF.Sin(tw), f = up * MathF.Cos(tw) - side * MathF.Sin(tw), n2 = (d + (c + d * r - P(0, .95f * s, 0)).Normalized() * .8f).Normalized(); b.Card(c + d * (r * (.74f + .3f * R(i * 3 + 7))), (e + d * .45f) * (r * .82f), (f - d * .2f) * (r * .82f), n2, g * (.8f + .22f * (yy * .5f + .5f) + .14f * R(i + 40))); }
                        }
                        m.Height = 1.5f * s;
                    }
                    break;
                case Kind.Shoal: case Kind.ShoreFish: School(m, k == Kind.Shoal, v); break;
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

    /// <summary>
    /// Dünung auf tiefem Wasser; am Ufer läuft sie aus. Dieselben Zahlen stehen in shaders/swell.gdshaderinc, damit Schiffe genau auf den gezeichneten Wellen liegen.
    /// </summary>
    public static class Swell
    {
        static readonly (float x, float y, float k, float a, float w)[] waves = { (.69f, .72f, .80f, .040f, 1.05f), (-.05f, 1.00f, 1.37f, .023f, 1.45f), (.98f, .20f, 2.35f, .011f, 2.05f), (.42f, .91f, 3.10f, .007f, 2.45f) };
        /// <summary>So stark wogt es über dieser Wassertiefe, 0 bis 1.</summary>
        public static float Force(float depth) { float q = Math.Clamp((depth - .14f) / .9f, 0, 1); return q * q * (3 - 2 * q); }
        public static float Height(float x, float y, float t) { float h = 0; foreach (var w in waves) h += w.a * MathF.Sin((x * w.x + y * w.y) * w.k - t * w.w); return h; }
    }

    /// <summary>Geländenetz und Geländehöhen; rein optisch.</summary>
    public sealed class Terrain
    {
        readonly World w; readonly float[] h; readonly int m;
        public const float WaterLevel = -.16f;
        /// <summary>Höhe der Uferkante und Tiefe des Grunds. Die Kante bleibt trocken: Wasser steht nur auf Wasserfeldern, sonst liefe jeder am Ufer durchs Nasse.</summary>
        const float Bank = -.09f, Bed = -.42f, Deep = -.55f, Abyss = -1.75f;

        public Terrain(World world)
        {
            // Stützpunkte im halben Feldabstand: Feldecken, Kanten und Feldmitten
            w = world; int n = w.Size; m = 2 * n + 1; h = new float[m * m]; float Land(int x, int y) => .07f * MathF.Sin(x * .55f) * MathF.Cos(y * .47f) + .05f * MeshData.Hash(x, y);
            // Vor der Küste flach und hell, dann stetig tiefer; Lachen und Flüsse haben ein festes Bett
            var off = w.Nautical ? Offshore(true) : null; float Floor(int i, int j, bool open)
            {
                if (off == null) return open ? Deep : Bed; float sum = 0; int c = 0; for (int y = (j - 1) >> 1; y <= j >> 1; y++) for (int x = (i - 1) >> 1; x <= i >> 1; x++) if (w.InMap(x, y)) { sum += off[y * n + x]; c++; }
                float d = sum / c - 1; return MathF.Max(Abyss, -.33f - .12f * d - .11f * MathF.Max(0, d - 1)) + .06f * MathF.Min(1, d * .4f) * MathF.Sin(i * .21f + 1) * MathF.Sin(j * .17f);
            }
            // In der Ecke zwischen zwei Landfeldern reicht das Ufer bis zur Feldmitte: So läuft die Küste schräg statt in Stufen
            bool Nook(int x, int y) { bool e = Is(x + 1, y), o = Is(x - 1, y), u = Is(x, y + 1), s = Is(x, y - 1); return e != o && u != s && (!w.InMap(x, y) || Is(x + (e ? 1 : -1), y + (u ? 1 : -1))); }
            for (int j = 0; j < m; j++) for (int i = 0; i < m; i++)
                {
                    int wet = 0, all = 0; for (int y = (j - 1) >> 1; y <= j >> 1; y++) for (int x = (i - 1) >> 1; x <= i >> 1; x++) if (w.InMap(x, y)) { all++; if (Is(x, y)) wet++; }
                    bool open = wet == all; if (open) for (int y = (j - 2) >> 1; y <= (j + 1) >> 1; y++) for (int x = (i - 2) >> 1; x <= (i + 1) >> 1; x++) if (w.InMap(x, y) && !Is(x, y)) open = false;
                    int a = i >> 1, b = j >> 1, c = (i + 1) >> 1, d = (j + 1) >> 1, x0 = a, y0 = b; h[j * m + i] = wet == all ? (i & j & 1) == 1 && x0 > 0 && y0 > 0 && x0 < n - 1 && y0 < n - 1 && Nook(x0, y0) ? -.147f : Floor(i, j, open) : wet > 0 ? Bank : (Land(a, b) + Land(c, b) + Land(a, d) + Land(c, d)) / 4;
                }
        }
        /// <summary>Abstand jedes Wasserfelds vom Land in Feldern, oder umgekehrt jedes Landfelds vom Wasser.</summary>
        float[] Offshore(bool sea)
        {
            int n = w.Size; var d = new float[n * n]; for (int t = 0; t < d.Length; t++) d[t] = w.Ground[t] == Ground.Water == sea ? 99 : 0;
            for (int pass = 0; pass < 2; pass++) for (int q = 0; q < n * n; q++)
                {
                    int t = pass == 0 ? q : n * n - 1 - q, x = t % n, y = t / n, s = pass == 0 ? -1 : 1; void By(int a, int b, float c) { if (w.InMap(x + a, y + b)) d[t] = MathF.Min(d[t], d[(y + b) * n + x + a] + c); }
                    By(s, 0, 1); By(0, s, 1); By(s, s, 1.414f); By(-s, s, 1.414f);
                }
            return d;
        }
        bool Is(int x, int y) => w.InMap(x, y) && w.Ground[y * w.Size + x] == Ground.Water;
        float C(int x, int y) => h[Math.Clamp(y, 0, m - 1) * m + Math.Clamp(x, 0, m - 1)];
        /// <summary>Geländehöhe an beliebiger Stelle: weich zwischen den Stützpunkten, Uferlinien leicht verschlungen.</summary>
        public float Height(float x, float z)
        {
            float wx = 2 * (x + .1f * MathF.Sin(z * 2.3f + x * .7f) + .04f * MathF.Sin(z * 5.1f)), wz = 2 * (z + .1f * MathF.Sin(x * 2.1f - z * .6f) + .04f * MathF.Sin(x * 4.7f));
            int ix = (int)MathF.Floor(wx), iz = (int)MathF.Floor(wz); float fx = wx - ix, fz = wz - iz; fx = fx * fx * (3 - 2 * fx); fz = fz * fz * (3 - 2 * fz);
            return (C(ix, iz) * (1 - fx) + C(ix + 1, iz) * fx) * (1 - fz) + (C(ix, iz + 1) * (1 - fx) + C(ix + 1, iz + 1) * fx) * fz;
        }
        public V3 Normal(float x, float z) { const float e = .12f; return new V3(Height(x - e, z) - Height(x + e, z), 2 * e, Height(x, z - e) - Height(x, z + e)).Normalized(); }
        /// <summary>Bodenart je Feld als Anteile: R Wiese, G Erde, B Nähe zum Meer (Strand), A Wald.</summary>
        public byte[] Splat()
        {
            int n = w.Size; var o = new byte[n * n * 4]; var inland = w.Setup.Maritime ? Offshore(false) : null;
            for (int i = 0; i < n * n; i++) { var g = w.Ground[i]; o[i * 4] = (byte)(g == Ground.Meadow ? 255 : 0); o[i * 4 + 1] = (byte)(g == Ground.Dirt ? 255 : 0); o[i * 4 + 2] = (byte)(inland == null ? 0 : 255 * Math.Clamp(1.12f - inland[i] * .27f, 0, 1)); int near = 0, cx = i % n, cy = i / n; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { if (!w.InMap(cx + a, cy + b)) continue; var t = w.Get(w.Occ[(cy + b) * n + cx + a]); if (t != null && t.Kind == Kind.Tree) near++; } o[i * 4 + 3] = (byte)Math.Min(255, near * 42); }
            return o;
        }
        public bool Water(int x, int y) => Is(x, y);
    }
}
