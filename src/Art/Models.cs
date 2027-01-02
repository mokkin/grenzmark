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
    /// <summary>Smoke: Schornsteine; Fire: Stellen, an denen ein beschädigtes Gebäude brennt; Flames: Fackeln und Feuerkörbe, die immer brennen. Airy: wirft keinen Schatten, dichtes Korn läge sonst selbst im Dunkeln.</summary>
    public sealed class Model { public Rig Rig; public readonly List<Part> Parts = new List<Part>(); public float Height = 1; public bool Airy; public readonly List<V3> Smoke = new List<V3>(), Fire = new List<V3>(); public readonly List<(V3 At, float W, float H)> Flames = new List<(V3, float, float)>(); }

    /// <summary>Alle Figuren und Gebäude, vollständig per Code entworfen. Blickrichtung +Z, ein Feld = 1 Einheit.</summary>
    public static partial class Models
    {
        public static readonly Rgb[] PlayerColors = { new Rgb(0x17A398), new Rgb(0xE4572E), new Rgb(0x8E5BD0), new Rgb(0xF2C230), new Rgb(0x3F6FD8), new Rgb(0xE77FB3), new Rgb(0xE8E6DF), new Rgb(0x4B5320) };
        /// <summary>Dieselben Farben als pflanzengefärbter Stoff: gedeckter, wie Krapp, Waid und Wau sie hergeben. Die Oberfläche nutzt die kräftigen.</summary>
        public static readonly Rgb[] Dyes = { new Rgb(0x2E7D76), new Rgb(0xA9432B), new Rgb(0x6B4B8A), new Rgb(0xC39A36), new Rgb(0x365490), new Rgb(0xB56E8B), new Rgb(0xD2CDBF), new Rgb(0x555B2C) };
        static readonly Rgb Linen = new Rgb(0xECE4D0, Mat.Cloth);
        static V3 P(float x, float y, float z) => new V3(x, y, z);

        /// <summary>Als Besitzer: Spielerfarbe offen lassen, eingefärbt wird beim Zeichnen.</summary>
        public const int Dyeable = -2;
        public static Rgb TeamColor(int owner) => owner >= 0 ? Dyes[owner % 8] : new Rgb(0xA8A498);
        public static Rgb SignalColor(int owner) => owner >= 0 ? PlayerColors[owner % 8] : new Rgb(0xB8B4AA);
        public static Model Build(Kind k, int owner, Faction faction, int variant = 0)
        {
            var team = (owner == Dyeable ? new Rgb(Rgb.Full, Rgb.Full, Rgb.Full) { Team = true } : TeamColor(owner)).As(Mat.Cloth);
            var m = new Model(); m.Parts.Add(new Part());
            if (k.Mobile()) { Unit(m, k, team, variant); Natural(m); m.Rig.Measure(m.Parts[0].Mesh); } else if (k.Beast()) Animal(m, k, variant); else if (k.Scenery()) Nature(m, k, variant); else if (k == Kind.Relic) Relic(m, m.Parts[0].Mesh, variant); else if (Fits(k)) Raise(m, k, team, Of((int)faction), variant); else { House(m, k, team, (int)faction, variant); Moving(m, k, team, (int)faction, variant); }
            return m;
        }

        /// <summary>Lederköcher mit Zierband in der Farbe des Herrn und einem Bund befiederter Pfeile.</summary>
        static void Quiver(MeshData b, float x, float y, float z, Rgb team)
        {
            V3 low = P(x + .06f, y - .06f, z), top = P(x - .05f, y + .22f, z - .01f), d = (top - low).Normalized(); b.At(0, 0, 0).Limb(low, top, .034f, .044f, Leather, 11); b.Limb(low - d * .006f, low + d * .020f, .036f, .037f, Leather * .6f, 11); b.Limb(top - d * .040f, top - d * .010f, .0455f, .0470f, team, 11); b.Limb(top - d * .008f, top + d * .004f, .0475f, .0475f, Leather * .6f, 11); b.Limb(top - d * .02f, top + d * .001f, .040f, .040f, new Rgb(0x1E1712), 9);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, r = .030f * MathF.Sqrt((i + .3f) / 9), far = .062f + .022f * MeshData.Hash(i, 5); V3 o = P(MathF.Cos(a) * r, MathF.Cos(a) * r * .4f, MathF.Sin(a) * r), p = top + o, q = p + d * far + o * .35f; b.Limb(p - d * .02f, q, .0042f, .0042f, Wood, 4); var side = P(MathF.Cos(a * 1.7f), 0, MathF.Sin(a * 1.7f)); foreach (int s in new[] { 0, 1 }) { var w = s == 0 ? side : V3.Cross(side, d); b.Beam(q - d * .042f, q - d * .004f, .0016f, .0150f, (i % 3 == 0 ? new Rgb(0x9A8A74, Mat.Cloth) : new Rgb(0xE8E1D0, Mat.Cloth)) * (s == 0 ? 1 : .9f)); if (s == 0) b.Beam(q - d * .042f + w * .0045f, q - d * .004f + w * .0045f, .0140f, .0016f, new Rgb(0xDDD5C2, Mat.Cloth)); }
            }
        }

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
                    if (!plain) Cap(b, s, -1.12f, 2.84f, -1.05f, .82f, s.Manner == Manner.Frankish ? 1.35f : 1.12f, false); else Spire(b, s, -1.12f, 2.79f, -1.05f, .82f, 1.02f); Banner(b, -1.12f, 3.72f, -1.05f, team, .95f);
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
                    Hay(b, .95f, 0, .55f, 15); Hay(b, 1.05f, .26f, .5f, 40, .36f); Hay(b, 1.0f, 0, .92f, 80); Trough(b, -.75f, .85f, .74f, .21f, .27f, Wood * .9f); Barrel(b, -1.12f, 0, .4f, .12f, .28f, true); Banner(b, -1.32f, 0, .02f, team, 1.7f); Drape(b, .42f, .82f, -.02f, team, .45f); Drape(b, -.42f, .82f, -.02f, team, .45f); Fire(.5f, 1.3f, -.6f); Fire(-.6f, 1.3f, -.6f); m.Height = 1.7f; break;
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
                        // Gestreifte Markise mit ausgebogtem Rand
                        Awning(b, 1.10f, 1.07f, -.47f, .84f, .52f, cl.As(Mat.Cloth), Rgb.Mix(cl, i == 1 ? team : new Rgb(.62f, .57f, .46f), i == 1 ? .8f : .82f).As(Mat.Cloth), 7, i + 3);
                        b.At(0, .03f, .2f).Box(.92f, .36f, .3f, Wood); b.At(0, .39f, .2f).Box(1f, .035f, .38f, DarkWood * 1.2f);
                        for (int q = 0; q < 3; q++) { b.At(-.31f + q * .31f, .42f, .2f).Box(.25f, .06f, .26f, Wood * 1.1f, 1.1f); for (int r = 0; r < 9; r++) b.At(-.31f + q * .31f + (r % 3 - 1) * .075f, .5f + .015f * (r % 2), .2f + (r / 3 - 1) * .075f).Blob(.042f, .04f, .042f, fruit[(q + i) % 4] * (.9f + .2f * MeshData.Hash(q, r)), r, 0, 7); }
                        b.Group();
                    }
                    Barrel(b, -1.12f, .04f, -1f, .15f, .36f); Barrel(b, -.82f, .04f, -1.14f, .13f, .3f, true); Crate(b, 1.06f, .04f, -.95f, .36f, 10); Crate(b, 1.02f, .38f, -.97f, .26f, 30); Sack(b, .72f, .04f, -1.12f, .14f, 3, Straw); Sack(b, -1.2f, .04f, -.6f, .13f, 5); Sack(b, 1.2f, .04f, -.5f, .13f, 6);
                    // Brunnen in der Mitte
                    b.At(0, .02f, -.05f).Lathe(14, Stone, 1, 1, (.27f, 0), (.27f, .24f), (.2f, .24f), (.2f, .1f), (0, .1f)); b.At(0, .13f, -.05f).Cone(.2f, .2f, .02f, 14, new Rgb(.040f, .070f, .064f, Mat.Water)); foreach (int q in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(q * .24f, .2f, -.05f), P(q * .24f, .72f, -.05f), .05f, .05f, s.Timber); b.Limb(P(-.26f, .62f, -.05f), P(.26f, .62f, -.05f), .03f, .03f, Wood, 7); b.Group(0, 0, -.05f, 90); Roof(b, s.Lean(.03f, 2), .38f, .5f, .74f, .2f, .06f); b.Group(); Banner(b, 1.28f, 0, 1.25f, team, 1.6f); Fire(-.8f, .9f, .5f); Fire(0, .9f, -.8f); m.Height = 1.5f; break;
                case Kind.Smithy:
                    b.Group(-.28f, 0, -.15f); Walls(b, s, 1.0f, 1.35f, .74f, .56f, 21); Roof(b, s, 1.0f, 1.35f, .74f, .56f, .16f); Door(b, s, -.12f, .08f, .69f, 0, .3f, .5f); Window(b, s, -.51f, .28f, 0, -90, .24f, .24f); Window(b, s, 0, .8f, .685f, 0, .13f, .15f, false); Drape(b, .28f, .72f, .69f, team, .46f); b.Group();
                    // Esse mit Glut und offenem Vordach
                    for (int i = 0; i < 5; i++) b.At(.58f, i * .17f - .04f, -.55f, i % 2 * 90).Block(.56f - .02f * i, .175f, .56f - .02f * i, Rock * .85f, i + 4, .05f); Chimney(b, s, .58f, .78f, -.55f, .85f, .3f); Smoke(.58f, 1.8f, -.55f); b.At(.58f, .22f, -.27f).Box(.32f, .26f, .05f, Dark); Coals(b, .58f, .235f, -.235f, .125f, .030f, 15, 3);
                    b.At(0, 0, 0); foreach (float z in new[] { -.2f, .72f }) b.Beam(P(.88f, 0, z), P(.88f, .66f, z), .06f, .06f, s.Timber); b.Beam(P(.88f, .66f, -.28f), P(.88f, .66f, .8f), .06f, .07f, s.Timber); Lean(b, s, .985f, .715f, .24f, .935f, -.22f, .80f);
                    b.At(.56f, 0, .3f).Lathe(10, new Rgb(0x7A5638, Mat.Bark), 1, 1, (.13f, -.02f), (.12f, .22f), (0, .22f)); Anvil(b, .56f, .22f, .30f);
                    Barrel(b, .72f, 0, .64f, .11f, .24f); b.At(.72f, .226f, .64f).Cone(.082f, .082f, .006f, 16, new Rgb(.040f, .070f, .064f, Mat.Water)); for (int i = 0; i < 6; i++) b.At(.2f + .09f * (i % 3), -.02f + .07f * (i / 3), .82f + .05f * (i % 2)).Blob(.06f, .05f, .06f, new Rgb(0x34302E, Mat.Rock), i, .2f, 7, true); Shield(b, -.72f, .3f, .64f, .15f, paint); b.At(0, 0, 0); Fire(-.2f, 1.0f, 0); Fire(-.3f, .9f, -.4f); m.Height = 1.7f; break;
                case Kind.Tower:
                    // Spielart 1 steht in der Mauer: Was der Sockel aus Joints verdeckt, fehlt, und nichts hängt vor den Türen zum Wehrgang
                    if (v == 1) { b.At(0, 0, 0).Lathe(16, s.Tower, 1, 1, (.392f, 1), (.36f, TowerTop - .36f), (.47f, TowerTop - .1f)); Dress(b, s, 0, 0, .385f, .362f, WallTop + .02f, TowerTop - .38f, paint, false); }
                    else { b.At(0, 0, 0).Lathe(16, s.Tower, 1, 1, (.5f, -.1f), (.48f, .1f), (.415f, .22f), (.36f, TowerTop - .36f), (.47f, TowerTop - .1f)); Dress(b, s, 0, 0, .415f, .362f, .22f, TowerTop - .38f, paint); for (int i = 0; i < 12; i++) b.At(MathF.Cos(i * .5236f) * .45f, -.05f, MathF.Sin(i * .5236f) * .45f, 90 - i * 30).Block(.24f, .2f, .13f, Rock, i + 80, .12f); }
                    // Rundum auskragende Plattform, auf der die Besatzung zwischen Brüstung und Dachstütze steht
                    b.At(0, TowerTop - .07f, 0).Lathe(24, s.Timber, 1, 1, (0, 0), (.64f, 0), (.64f, .07f), (0, .07f)); for (int i = 0; i < 16; i++) { float a = i * .3927f; b.At(0, 0, 0).Beam(P(MathF.Cos(a) * .2f, TowerTop + .004f, MathF.Sin(a) * .2f), P(MathF.Cos(a) * .63f, TowerTop + .004f, MathF.Sin(a) * .63f), .012f, .012f, s.Timber * .62f); }
                    for (int i = 0; i < 8; i++) { float a = i * .7854f; V3 At(float r, float y, float o = 0) => P(MathF.Cos(a + o) * r, y, MathF.Sin(a + o) * r); b.At(0, 0, 0).Beam(At(.37f, TowerTop - .50f, .3927f), At(.58f, TowerTop - .06f, .3927f), .055f, .055f, s.Timber); b.Beam(At(.6f, TowerTop), At(.6f, TowerTop + .33f), .05f, .05f, s.Timber); for (int j = 0; j < 3; j++) { float o = .3927f + (j - 1) * .235f; b.At(MathF.Cos(a + o) * .605f, TowerTop, MathF.Sin(a + o) * .605f, 90 - (a + o) * 57.296f).Box(.135f, j == 1 ? .2f : .29f, .03f, (i % 2 == 0 ? paint : s.Timber * 1.25f) * (.94f + .1f * MeshData.Hash(i, j))); } b.At(0, 0, 0).Beam(At(.6f, TowerTop + .19f), At(.6f, TowerTop + .19f, .7854f), .03f, .045f, s.Timber * .85f); }
                    for (int i = 0; i < 4; i++) { float a = i * 1.5708f + .7854f, c = MathF.Cos(a), q = MathF.Sin(a); b.At(0, 0, 0).Beam(P(c * .17f, TowerTop, q * .17f), P(c * .17f, TowerTop + .96f, q * .17f), .055f, .055f, s.Timber); b.Beam(P(c * .17f, TowerTop + .68f, q * .17f), P(c * .32f, TowerTop + .92f, q * .32f), .04f, .04f, s.Timber); }
                    if (!plain) Cap(b, s, 0, TowerTop + .94f, 0, .43f, s.Manner == Manner.Frankish ? .82f : .68f, false); else Spire(b, s, 0, TowerTop + .89f, 0, .42f, .58f); Banner(b, 0, TowerTop + 1.40f, 0, team, .55f);
                    Hatch(b, s, towerHatch, .36f, 1); b.At(0, 0, 0); Drape(b, 0, TowerTop - .38f, .405f, team, .62f); Fire(0, TowerTop + .36f, 0); m.Height = TowerTop + 1.26f; if (v == 1) break;
                    for (int i = 0; i < 4; i++) Loop(b, s, i * 1.5708f + .7854f, .376f, 1.52f, .30f, i * 9 + 60); Door(b, s, 0, .06f, .42f, 0, .26f, .50f); foreach (float a in new[] { 90f, 270f }) Window(b, s, MathF.Sin(a / 57.296f) * .381f, .86f, MathF.Cos(a / 57.296f) * .381f, a, .07f, .24f, false); Shield(b, 0, .84f, .425f, .12f, paint); Torch(b, .33f, .1f, .5f); break;
                case Kind.Fortress:
                    {
                        // Stroh und Zeltbahnen taugen nicht für eine Feste
                        s.Roof = s.Roof.M == Mat.Thatch ? new Rgb(.250f, .152f, .086f, Mat.Shingle) : s.Roof.M == Mat.Cloth ? new Rgb(.360f, .135f, .075f, Mat.Tile) : s.Roof;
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
                            if (!plain) Cap(b, s, x, 2.66f + up, z, .56f, s.Manner == Manner.Frankish ? 1.05f : .86f, false); else Spire(b, s, x, 2.61f + up, z, .565f, .82f); Banner(b, x, 3.36f + up, z, team, .55f); for (int i = 0; i < 3; i++) { float a = MathF.Atan2(z, x) + (i == 1 ? MathF.PI : 0); Window(b, s, x + MathF.Cos(a) * .375f, .72f + i * .38f, z + MathF.Sin(a) * .375f, 90 - a * 57.296f, .08f, .22f, false); } tw++;
                        }
                        Exits(b, s);
                        // Bergfried mit steilem Dach und Erkern
                        b.At(0, -.05f, -.25f).Box(1.42f, 2.75f, 1.3f, wall, .97f); if (!plain) DressBox(b, s, 0, -.25f, 1.39f, 1.27f, 1.0f, 2.6f); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Quoins(b, x * .69f, 0, -.25f + z * .63f, 2.6f, x * 3 + z + 70, Rock); foreach (float y in new[] { .95f, 1.85f }) b.At(0, y, -.25f).Box(1.47f, .06f, 1.35f, Rock * .88f); b.At(0, 2.62f, -.25f).Box(1.62f, .1f, 1.5f, Rock * .92f);
                        Merlons(0, .43f, 0, 1.56f, 2.7f, 6); Merlons(0, -.93f, 0, 1.56f, 2.7f, 6); Merlons(.74f, -.25f, 90, 1.3f, 2.7f, 5); Merlons(-.74f, -.25f, 90, 1.3f, 2.7f, 5); b.Group(0, 0, -.25f); Pyramid(b, s.Lean(s.Thick, 6), .62f, 2.72f, 1.05f); b.Group(); Banner(b, 0, 3.72f, -.25f, team, .95f);
                        for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) { Window(b, s, (i - 1) * .42f, 1.18f + j * .86f, .4f - .01f * j, 0, .15f, .34f, false); Window(b, s, .7f, 1.18f + j * .86f, -.67f + i * .42f, 90, .15f, .34f, false); Window(b, s, -.7f, 1.18f + j * .86f, -.67f + i * .42f, -90, .15f, .34f, false); } foreach (int q in new[] { -1, 1 }) Drape(b, q * .21f, 1.8f, .4f, team, .8f);
                        // Torhaus mit Fallgitter
                        foreach (int q in new[] { -1, 1 }) { b.At(q * .52f, -.05f, 1.5f).Box(.34f, 1.85f, .62f, wall, .97f); Quoins(b, q * .67f, 0, 1.8f, 1.7f, q + 90, Rock); Torch(b, q * .52f, .62f, 1.88f); Drape(b, q * .52f, 1.62f, 1.8f, team, .62f); } b.At(0, 1.05f, 1.5f).Box(.74f, .74f, .56f, wall); b.At(0, 1.76f, 1.5f).Box(1.5f, .08f, .76f, Rock * .92f); Merlons(0, 1.8f, 0, 1.44f, 1.83f, 6); Merlons(0, 1.18f, 0, 1.44f, 1.83f, 6);
                        b.At(0, 0, 1.42f).Box(.7f, 1.05f, .05f, Dark); for (int i = 0; i < 6; i++) { b.At(0, 0, 0).Beam(P(-.29f + i * .116f, .12f, 1.74f), P(-.29f + i * .116f, 1.06f, 1.74f), .03f, .03f, Iron * .6f); b.Limb(P(-.29f + i * .116f, .12f, 1.74f), P(-.29f + i * .116f, .03f, 1.74f), .02f, .002f, Iron * .6f, 4); } for (int i = 0; i < 4; i++) b.Beam(P(-.34f, .25f + i * .24f, 1.75f), P(.34f, .25f + i * .24f, 1.75f), .025f, .035f, Iron * .55f); for (int i = 0; i < 7; i++) { float a = MathF.PI * (i + .5f) / 7; b.At(MathF.Cos(a) * .38f, .8f + MathF.Sin(a) * .3f, 1.8f).Block(.15f, .13f, .1f, Rock * 1.08f, i + 120, .06f); } Window(b, s, 0, 1.3f, 1.785f, 0, .16f, .24f, false); b.At(0, 1.28f, 1.8f); Shield(b, 0, 1.66f, 1.8f, .11f, paint); Hatch(b, s, gateHatch, .1f, 2);
                        Barrel(b, -.95f, 0, .95f); Barrel(b, -.8f, 0, 1.08f, .11f, .26f); Crate(b, .95f, 0, .95f, .28f, 20); Hay(b, 1.0f, 0, .3f, 80); Logs(b, -1.05f, 0, .2f, 3, .6f, .06f); Smoke(.35f, 3.3f, -.6f); Fire(.5f, 2.7f, .2f); Fire(-1.4f, 2.4f, 1.4f); Fire(-.4f, 2.6f, -.5f); m.Height = 4.2f; break;
                    }
                case Kind.Wonder: Wonder(m, b, team, faction % 9); break;
                case Kind.Abbey: if (s.Manner == Manner.Stave) StaveAbbey(m, b, team); else if (s.Manner == Manner.Ottoman) Tekke(m, b, team); else Abbey(m, b, team, faction); break;
                case Kind.Marker:
                    var gray = new Rgb(0x9DA0A4, Mat.Rock); for (int i = 0; i < 9; i++) { float a = i * .698f; b.At(MathF.Cos(a) * .52f, -.05f, MathF.Sin(a) * .52f, 90 - i * 40).Block(.32f, .16f + .05f * (i % 2), .22f, Rock, i, .14f); } b.At(0, -.03f, 0).Cone(.5f, .46f, .15f, 14, new Rgb(0x8A8478, Mat.Masonry));
                    b.At(0, .1f, 0, 20).Lathe(6, gray, 1, .72f, (.33f, 0), (.31f, .3f), (.27f, 1.1f), (.21f, 1.72f), (.1f, 1.95f), (0, 1.99f)); b.At(0, 0, 0); foreach (float y in new[] { .68f, 1.22f }) { float r = y < 1 ? .31f : .278f; b.At(0, y, 0, 20).Lathe(6, team, 1, .74f, (r * .8f, 0), (r, .01f), (r * .985f, .13f), (r * .8f, .14f)); b.At(0, y - .02f, 0, 20).Lathe(6, Brass, 1, .74f, (r * .8f, 0), (r * 1.02f, 0), (r * 1.02f, .025f), (r * .8f, .025f)); }
                    // Auf beiden Schauseiten das Wappen des Herrn, dem der Stein gehört, darüber eine Krone; auf der Spitze weht sein Banner
                    foreach (int side in new[] { 0, 1 })
                    {
                        b.Group(0, .1f, 0, 20 + 180 * side); float Face(float y) => .6235f * (y < 1.1f ? .31f - .04f * (y - .3f) / .8f : .27f - .06f * (y - 1.1f) / .62f) + .003f; const float Head = 1.02f, Tall = .235f; float Half(float u) => .088f * (u < .42f ? 1 : MathF.Sqrt(MathF.Max(0, 1 - (u - .42f) * (u - .42f) / .3364f)));
                        V3 On(float u, float w) { float y = Head - u * Tall; return P((2 * w - 1) * Half(u), y, Face(y) + .012f - .008f * (2 * w - 1) * (2 * w - 1)); } b.Shell(12, 4, On, (u, w) => MathF.Abs(w - .5f) < .1f ? Rgb.Mix(team, new Rgb(1, 1, 1), .55f) : team);
                        for (int i = 0; i < 12; i++) foreach (int rim in new[] { 0, 1 }) b.Limb(On(i / 12f, rim), On((i + 1) / 12f, rim), .0075f, .0075f, Brass, 5); b.Limb(On(0, 0), On(0, 1), .0075f, .0075f, Brass, 5);
                        float up = Head + .030f; b.Beam(P(-.052f, up, Face(up) + .004f), P(.052f, up, Face(up) + .004f), .018f, .016f, Brass); for (int i = -2; i <= 2; i++) { float high = i % 2 == 0 ? .046f : .028f; b.Limb(P(i * .024f, up, Face(up) + .005f), P(i * .026f, up + high, Face(up + high) + .005f), .0080f, .0030f, Brass, 5); if (i % 2 == 0) b.At(i * .026f, up + high, Face(up + high) + .005f).Blob(.0085f, .0085f, .0085f, Brass, 0, 0, 7); b.At(0, 0, 0); }
                        b.Group();
                    }
                    b.At(0, 1.985f, 0).Lathe(12, Iron * .45f, 1, 1, (.02f, 0), (.066f, 0), (.052f, .075f), (.040f, .085f), (.020f, .15f)); Banner(b, 0, 2.02f, 0, team, .80f); for (int i = 0; i < 3; i++) Torch(b, MathF.Cos(i * 2.094f) * .68f, 0, MathF.Sin(i * 2.094f) * .68f); m.Height = 2.85f; break;
            }
        }
        /// <summary>Amboss auf dem Klotz: breiter Fuß, schmale Taille, Bahn mit Horn und Absatz. Quer darüber liegt ein Eisen, vorn noch glühend.</summary>
        static void Anvil(MeshData b, float x, float y, float z)
        {
            var worn = Iron * .50f; var face = Iron * .78f;
            V3 At(float px, float py, float pz) => P(x + px, y + py, z + pz);
            // Schnitt von unten nach oben: halbe Breite und halbe Länge
            (float w, float l, float h)[] cut = { (.062f, .090f, 0), (.060f, .088f, .016f), (.036f, .052f, .034f), (.032f, .046f, .052f), (.042f, .092f, .072f), (.043f, .098f, .080f), (.043f, .098f, .112f) };
            for (int i = 0; i < cut.Length - 1; i++) { var (w, l, h) = cut[i]; var (v, m, g) = cut[i + 1]; V3[] p = { At(-w, h, -l), At(w, h, -l), At(w, h, l), At(-w, h, l) }, q = { At(-v, g, -m), At(v, g, -m), At(v, g, m), At(-v, g, m) }; var o = At(0, (h + g) / 2, 0); b.At(0, 0, 0); for (int k = 0; k < 4; k++) { int n = (k + 1) % 4; b.Triangle(p[k], p[n], q[n], o, worn); b.Triangle(p[k], q[n], q[k], o, worn); } }
            b.At(x, y + .110f, z).Box(.087f, .006f, .197f, face); b.Tube(worn, 12, (At(0, .090f, .090f), .040f, .021f), (At(0, .093f, .118f), .034f, .019f), (At(0, .099f, .150f), .022f, .012f), (At(0, .106f, .178f), .009f, .005f), (At(0, .108f, .184f), .002f, .001f));
            b.At(0, 0, 0).Limb(At(.235f, .134f, -.055f), At(.055f, .124f, -.022f), .0095f, .0095f, worn, 7); (float a, Rgb c)[] heat = { (.055f, new Rgb(.13f, .016f, .006f, Mat.Glow)), (.030f, new Rgb(.42f, .046f, .008f, Mat.Glow)), (.005f, new Rgb(.86f, .150f, .014f, Mat.Glow)), (-.020f, new Rgb(1, .40f, .055f, Mat.Glow)) };
            foreach (var (a, c) in heat) b.Limb(At(a, .124f, -.022f * a / .055f), At(a - .026f, .124f, -.022f * (a - .026f) / .055f), .0098f, .0098f, c, 7);
        }
        /// <summary>Schlichte Häuser: bei den Osmanen verputzt mit Ziegeldach, bei den Wikingern unter Grassoden.</summary>
        static bool Homely(Kind k, Style s) => k is Kind.Hut or Kind.Bakery or Kind.Depot || k is Kind.Tavern or Kind.Mill && s.Manner == Manner.Ottoman;
        static void Pyramid(MeshData b, Style s, float e, float y, float h)
        {
            if (s.Manner != Manner.Plain) { Canopy(b, s, e, y, h); return; }
            Spire(b, s, 0, y, 0, e, h, true);
        }

        // ------------------------------------------------------------ Umgebung
        /// <summary>Felsgruppe aus einem großen und mehreren kleinen Findlingen mit Geröll; jeder Brocken ist die verkleinerte Aufnahme eines echten.</summary>
        static void Boulders(MeshData b, Rgb c, int v, Rgb scree)
        {
            float R(int i) => MeshData.Hash(v * 17 + 3, i); var set = Shapes.All("felsen"); string low = MeshData.Coarse ? "g" : "";
            void Stone(float x, float y, float z, float w, int kind, int seed) => b.At(x, y, z, 360 * R(seed), 16 * (R(seed + 1) - .5f)).Shape(set["fels" + kind % 7 + low], c * (.9f + .2f * R(seed + 2)), w, .9f + .3f * R(seed + 3));
            Stone(0, -.05f, 0, .78f, v, 1); Stone(.31f, -.06f, .19f, .40f, v + 3, 11); Stone(-.29f, -.05f, .22f, .34f, v + 5, 21); Stone(-.19f, -.05f, -.29f, .42f, v + 1, 31); if (v % 2 == 0) Stone(.25f, -.04f, -.28f, .28f, v + 4, 41);
            for (int i = 0; i < 9; i++) { float a = i * 2.4f + v, q = .38f + .17f * R(i + 60), w = .07f + .09f * R(i + 80); b.At(MathF.Cos(a) * q, -.02f, MathF.Sin(a) * q, i * 70).Shape(set["fels" + (i + v) % 7 + "g"], scree * (.85f + .25f * R(i + 90)), w); }
        }
        /// <summary>Ein paar lose Steine, halb im Boden.</summary>
        public static MeshData Pebbles()
        {
            var b = new MeshData(); var set = Shapes.All("felsen"); var c = new Rgb(.40f, .375f, .33f, Mat.Boulder); void Stone(float x, float z, float w, int kind, float turn, float tone) => b.At(x, -.16f * w, z, turn, 8).Shape(set["fels" + kind + "g"], c * tone, w, .85f);
            Stone(0, 0, .135f, 2, 30, 1); Stone(.105f, .035f, .080f, 5, 200, .86f); Stone(-.07f, .085f, .052f, 1, 95, 1.1f); return b.At(0, 0, 0);
        }
        static void Nature(Model m, Kind k, int v)
        {
            var b = m.Parts[0].Mesh; float R(int i) => MeshData.Hash(v * 13 + 5, i); var bark = new Rgb(0x7A5C44, Mat.Bark);
            switch (k)
            {
                case Kind.Tree: m.Height = Flora.Tree(b, v) * .8f; break;
                case Kind.Shoal: case Kind.ShoreFish: School(m, k == Kind.Shoal, v); break;
                case Kind.Berries: m.Height = Flora.Bush(b, v); break;
                case Kind.StoneRock:
                    var sc = new Rgb(.47f, .45f, .41f, Mat.Boulder); Boulders(b, sc, v, sc * 1.05f); b.At(0, 0, 0); m.Height = .6f; break;
                case Kind.SilverRock:
                    // Dunkles Gestein mit eingelagerten, schimmernden Adern
                    var ore = new Rgb(.255f, .258f, .268f, Mat.Silver); Boulders(b, ore, v + 4, new Rgb(.24f, .235f, .23f, Mat.Boulder)); b.At(0, 0, 0); m.Height = .6f; break;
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
        readonly World w; readonly float[] land, floor; readonly bool[] wet; readonly int m, n; readonly float flat, steep;
        public const float WaterLevel = -.16f;
        /// <summary>Tiefer steht niemand: Am äußersten Rand einer Landspitze werden die Schuhe nass, mehr nicht.</summary>
        public const float Wade = WaterLevel - .04f;
        const float Bed = -.42f, Deep = -.55f, Abyss = -1.75f;
        /// <summary>
        /// Anteil des Wassers ringsum, bei dem die Uferlinie liegt. An einer geraden Küste ist er genau auf der Feldgrenze ½: Mit diesem Wert liegt das Ufer ein Stück im Wasserfeld, und niemand läuft durchs Nasse.
        /// </summary>
        const float Brink = .66f;

        public Terrain(World world)
        {
            // Stützpunkte im halben Feldabstand: Feldecken, Kanten und Feldmitten. Land und Grund haben je eigene Höhen, dazwischen vermittelt die Uferlinie.
            w = world; n = w.Size; m = 2 * n + 1; land = new float[m * m]; floor = new float[m * m]; wet = new bool[n * n]; float Land(int x, int y) => Roll(x, y) + .05f * MeshData.Hash(x, y);
            for (int i = 0; i < wet.Length; i++) wet[i] = w.Ground[i] == Ground.Water; flat = w.Setup.Maritime ? .62f : .42f; steep = w.Setup.Maritime ? .34f : .46f;
            // Vor der Küste flach und hell, dann stetig tiefer; Lachen und Flüsse haben ein festes Bett
            var off = w.Nautical ? Offshore(true) : null; float Floor(int i, int j, bool open)
            {
                if (off == null) return open ? Deep : Bed; float sum = 0; int c = 0; for (int y = (j - 1) >> 1; y <= j >> 1; y++) for (int x = (i - 1) >> 1; x <= i >> 1; x++) if (w.InMap(x, y)) { sum += off[y * n + x]; c++; }
                float d = MathF.Max(0, sum / c - 1); return MathF.Max(Abyss, -.33f - .12f * d - .11f * MathF.Max(0, d - 1)) + .06f * MathF.Min(1, d * .4f) * MathF.Sin(i * .21f + 1) * MathF.Sin(j * .17f);
            }
            for (int j = 0; j < m; j++) for (int i = 0; i < m; i++)
                {
                    bool open = true; for (int y = (j - 2) >> 1; open && y <= (j + 1) >> 1; y++) for (int x = (i - 2) >> 1; x <= (i + 1) >> 1; x++) if (w.InMap(x, y) && !Is(x, y)) open = false;
                    int a = i >> 1, b = j >> 1, c = (i + 1) >> 1, d = (j + 1) >> 1; land[j * m + i] = (Land(a, b) + Land(c, b) + Land(a, d) + Land(c, d)) / 4; floor[j * m + i] = Floor(i, j, open);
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
        /// <summary>Weite, flache Wellen des Landes; „terrain.gdshader“ rechnet mit denselben Zahlen.</summary>
        static float Roll(float x, float y) => .07f * MathF.Sin(x * .55f) * MathF.Cos(y * .47f);
        /// <summary>Glatte Fläche dicht über dem Land, ohne dessen kleine Unebenheiten. Darauf liegt, was über mehrere Felder durchgeht.</summary>
        public static float Smooth(float x, float y) => Roll(x, y) + .060f;
        bool Is(int x, int y) => w.InMap(x, y) && w.Ground[y * w.Size + x] == Ground.Water;
        /// <summary>Weicher Verlauf zwischen den Stützpunkten.</summary>
        float At(float[] h, float x, float z)
        {
            int ix = (int)MathF.Floor(2 * x), iz = (int)MathF.Floor(2 * z); float fx = 2 * x - ix, fz = 2 * z - iz; fx = fx * fx * (3 - 2 * fx); fz = fz * fz * (3 - 2 * fz);
            int a = Math.Clamp(ix, 0, m - 1), b = Math.Clamp(ix + 1, 0, m - 1), c = Math.Clamp(iz, 0, m - 1) * m, d = Math.Clamp(iz + 1, 0, m - 1) * m; return (h[c + a] * (1 - fx) + h[c + b] * fx) * (1 - fz) + (h[d + a] * (1 - fx) + h[d + b] * fx) * fz;
        }
        /// <summary>Anteil des Wassers ringsum, 0 bis 1: halb aus den vier, halb aus den neun nächsten Feldern, das eine hält schmale Bäche offen, das andere rundet die Ufer.</summary>
        float Share(float x, float z)
        {
            int cx = (int)MathF.Floor(x), cz = (int)MathF.Floor(z); bool W(int a, int b) => wet[Math.Clamp(cz + b, 0, n - 1) * n + Math.Clamp(cx + a, 0, n - 1)];
            int all = 0; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) if (W(a, b)) all++; if (all == 0) return 0; if (all == 9) return 1;
            float u = x - cx - .5f, v = z - cz - .5f, sum = 0; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) if (W(a, b)) sum += (Near(a, u) * Near(b, v) + Tent(a, u) * Tent(b, v)) * .5f; return sum;
        }
        static float Near(int a, float u) => a == 0 ? .75f - u * u : a < 0 ? .5f * (.5f - u) * (.5f - u) : .5f * (.5f + u) * (.5f + u);
        static float Tent(int a, float u) => MathF.Max(0, 1 - MathF.Abs(u - a));
        /// <summary>Geländehöhe an beliebiger Stelle. Die Ufer schwingen in kleinen Buchten und laufen flach aus.</summary>
        public float Height(float x, float z)
        {
            float bx = x + .065f * MathF.Sin(z * 2.3f + x * .7f) + .04f * MathF.Sin(z * 5.1f - x * 1.3f) + .02f * MathF.Sin(z * 11.3f + x * 3.1f), bz = z + .065f * MathF.Sin(x * 2.1f - z * .6f) + .04f * MathF.Sin(x * 4.7f + z * 1.6f) + .02f * MathF.Sin(x * 10.7f - z * 2.7f), s = Share(bx, bz);
            if (s <= 0) return At(land, x, z); if (s >= 1) return At(floor, x, z);
            float k = s - Brink + .05f * MathF.Sin(x * 1.3f + z * .4f) * MathF.Sin(z * 1.1f - x * .5f), wide = k < 0 ? flat : .30f, q = MathF.Min(1, MathF.Abs(k) / wide), to = At(k < 0 ? land : floor, x, z);
            return WaterLevel * (2 * q * q * q - 3 * q * q + 1) - steep * k / MathF.Max(.0001f, MathF.Abs(k)) * wide * (q * q * q - 2 * q * q + q) + to * (3 * q * q - 2 * q * q * q);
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
