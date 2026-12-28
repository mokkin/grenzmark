using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Felder, Werkstätten und Schenke: alles, was die Leute satt und zufrieden macht. Dazu die Plätze, an denen gearbeitet und getrunken wird.</summary>
    public static partial class Models
    {
        static readonly Rgb Soil = new Rgb(.198f, .142f, .092f, Mat.Dirt), Copper = new Rgb(0xC97B48, Mat.Metal), Crust = new Rgb(0xB98A56, Mat.Plain), Loaf = new Rgb(0x966640, Mat.Plain);

        /// <summary>Arbeitsplatz am Modell: Lage der Füße und Blickrichtung (0 = zur Schauseite hinaus). Inside: Der Meister verschwindet durch die Tür.</summary>
        public static bool Bench(Kind k, out V3 at, out float yaw, out bool inside)
        {
            inside = k == Kind.Mill; yaw = 180;
            switch (k)
            {
                case Kind.Mill: at = P(.56f, 0, .62f); yaw = 222; return true;
                case Kind.Bakery: at = P(.55f, 0, .70f); return true;
                case Kind.Brewery: at = P(.56f, .15f, .30f); return true;
                default: at = P(0, 0, 0); return false;
            }
        }
        /// <summary>Sitzplätze an den Tischen der Schenke: Lage und Blickrichtung am Modell.</summary>
        public static readonly (float x, float z, float yaw)[] Seats =
        {
            (-.90f, .50f, 0), (-.54f, 1.12f, 180), (.50f, .56f, 0), (.86f, 1.18f, 180), (-.54f, .50f, 0), (.86f, .56f, 0), (-.90f, 1.12f, 180), (.50f, 1.18f, 180)
        };
        public const float SeatAt = .19f;

        static void Provide(Model m, Kind k, Rgb team, int faction, int v)
        {
            var b = m.Parts[0].Mesh; var s = Of(faction); s.Homely = Homely(k, s); void Smoke(float x, float y, float z) => m.Smoke.Add(P(x, y, z)); void Fire(float x, float y, float z) => m.Fire.Add(P(x, y, z)); float R(int i, int j) => MeshData.Hash(i + v * 97, j);
            switch (k)
            {
                case Kind.Field:
                    {
                        Bed(b, 7, .26f, v);
                        // Kohl, Rüben und Lauch in wechselnden Reihen
                        for (int i = 0; i < 7; i++)
                        {
                            int crop = (i / 2 + v) % 3; float x = -.78f + i * .26f; int n = crop == 0 ? 8 : crop == 1 ? 11 : 15;
                            for (int j = 0; j < n; j++) { float z = -.84f + 1.68f * (j + .5f) / n + (R(i, j) - .5f) * .05f, q = x + (R(i + 20, j) - .5f) * .04f; if (crop == 0) Cabbage(b, q, z, .8f + .35f * R(i + 40, j), i * 31 + j); else if (crop == 1) Turnip(b, q, z, .8f + .4f * R(i + 40, j), i * 31 + j); else Leek(b, q, z, .8f + .4f * R(i + 40, j), i * 31 + j); }
                        }
                        Kerb(b, team); if (v % 3 != 1) Scarecrow(b, team, .66f, .6f);
                        // Schubkarre mit Ernte
                        if (v % 3 == 1) { b.Group(.62f, 0, .62f, 35); b.At(0, .145f, 0).Box(.20f, .014f, .32f, Wood); b.At(0, 0, 0); foreach (int q in new[] { -1, 1 }) { b.Beam(P(q * .112f, .185f, -.17f), P(q * .112f, .185f, .17f), .014f, .085f, Wood * 1.05f); b.Beam(P(-.105f, .18f, q * .165f), P(.105f, .18f, q * .165f), .014f, .075f, Wood * .95f); } foreach (int q in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(q * .1f, .13f, .16f), P(q * .13f, .24f, -.42f), .022f, .026f, DarkWood); b.Limb(P(q * .1f, .14f, -.12f), P(q * .12f, .0f, -.14f), .014f, .014f, DarkWood, 5); } Wheel(b, 0, .1f, .26f, .1f, .03f); for (int i = 0; i < 5; i++) Cabbage(b, -.06f + .06f * (i % 3), -.06f + .1f * (i / 2), .72f, i, .24f); b.Group(); }
                        Fire(.3f, .2f, .2f); m.Height = .3f; break;
                    }
                case Kind.Wheat:
                    {
                        Bed(b, 12, .15f, v, new Rgb(.170f, .118f, .066f, Mat.Dirt)); bool cut = v % 3 == 1; const float C = .26f;
                        // Dichtes Korn: gekreuzte Büschel in versetzten Reihen; ein Eck kann schon abgeerntet sein, dort stehen Stoppeln
                        for (int i = 0; i < 13; i++) for (int j = 0; j < 13; j++)
                            {
                                float x = -.86f + i * .1433f + (R(i, j) - .5f) * .07f, z = -.86f + j * .1433f + (R(i + 50, j) - .5f) * .07f, turn = R(i + 130, j) * 3.14f, patch = .5f + .5f * MathF.Sin(x * 3.1f + v * 2) * MathF.Cos(z * 2.7f + v); bool stub = cut && x > C - .03f && z > C - .03f;
                                float high = stub ? .20f : .41f + .035f * MathF.Sin(x * 5 + z * 3 + v) + .05f * R(i + 90, j); var c = Rgb.Mix(new Rgb(.252f, .268f, .108f, Mat.Crop), new Rgb(.225f, .248f, .092f, Mat.Crop), patch) * (.88f + .24f * R(i + 170, j));
                                for (int q = 0; q < 2; q++) Stand(b, P(x, stub ? .045f : .02f, z), turn + q * 1.5708f, stub ? .20f : .30f, high, Flora.Plot(stub ? 0 : (i * 5 + j * 3 + q) & 3, stub ? 1 : 0), c, stub ? 0 : .10f, .55f);
                            }
                        // Mohn und Kornblumen am Rain
                        for (int i = 0; i < 22; i++) { float a = -.90f + 1.8f * R(i, 7), side = (i % 4 < 2 ? 1 : -1) * (.86f + .08f * R(i, 11)); V3 o = i % 2 == 0 ? P(a, 0, side) : P(side, 0, a), t = o + P(.05f * (R(i, 8) - .5f), .15f + .13f * R(i, 9), .04f * (R(i, 10) - .5f)); float w = .034f + .012f * R(i, 12), y = i * 2.4f; V3 d = P(MathF.Cos(y), 0, MathF.Sin(y)); b.Limb(o, t, .0032f, .0026f, new Rgb(.12f, .17f, .06f), 3); b.Spray(t - d * (w * .5f), (d + P(0, .3f, 0)).Normalized(), P(-d.Z, 0, d.X), w, w, Flora.Plot(2 + i % 4 * .5f, 3.5f, .5f, .5f), _ => P(0, 1, 0), _ => i % 3 == 0 ? new Rgb(.10f, .16f, .62f, Mat.Herb) : new Rgb(.66f, .055f, .028f, Mat.Herb)); }
                        Kerb(b, team); if (v % 3 == 1) { Shock(b, .66f, .66f, 1); Shock(b, .36f, .74f, 2, .8f); } else if (v % 3 == 2) Scarecrow(b, team, -.6f, .5f);
                        Fire(.3f, .3f, .2f); m.Height = .45f; m.Airy = true; break;
                    }
                case Kind.Hopyard:
                    {
                        Bed(b, 4, .46f, v); var leaf = new Rgb(.255f, .235f, .098f, Mat.Crop); var vine = new Rgb(0x55713A); float[] xs = { -.69f, -.23f, .23f, .69f }, zs = { -.72f, -.24f, .24f, .72f };
                        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++)
                            {
                                // Hohe Stange, an der sich die Rebe hochwindet
                                float x = xs[i], z = zs[j], h = 1.12f + .16f * R(i, j); int id = i * 4 + j; V3 top = P(x + (R(i, j + 9) - .5f) * .07f, h, z + (R(i + 9, j) - .5f) * .07f), foot = P(x, -.05f, z); V3 On(float t) => V3.Mix(foot, top, t); b.At(0, 0, 0).Limb(foot, top, .021f, .015f, DarkWood * (1 + .2f * R(i, 3)), 6);
                                for (int q = 0; q < 14; q++) { float t = q / 14f, w = (q + 1) / 14f, a = q * 1.25f + id, c = a + 1.25f; V3 o = On(t) + P(MathF.Cos(a) * .034f, 0, MathF.Sin(a) * .034f), e = On(w) + P(MathF.Cos(c) * .034f, 0, MathF.Sin(c) * .034f); b.Limb(o, e, .009f, .009f, vine, 4); }
                                // Belaubte Rebe rings um die Stange: Karten, die nach außen schauen, dazu zwei quer durch die Mitte und die Spitze von oben
                                var lean = (top - foot) * (1 / h); for (int q = 0; q < 6; q++) { bool cross = q > 3; float a = cross ? id + q * 1.5708f : id * .7f + q * 1.5708f; V3 o = P(MathF.Cos(a), 0, MathF.Sin(a)), side = P(-o.Z, 0, o.X); float w = (cross ? .50f : .44f) * (.92f + .16f * R(id, q)); b.Spray(foot + P(0, .03f, 0) + o * (cross ? 0 : .045f), (lean + o * (cross ? 0 : .055f)).Normalized(), side, h * (.99f + .05f * R(id, q + 7)), w, Flora.Plot((id + q) & 1, 2, 1, 2), p => (P(p.X - x, 0, p.Z - z).Normalized() * .8f + P(0, .6f, 0)).Normalized(), p => leaf * (.62f + .48f * MathF.Min(1, p.Y / h) + .12f * R(id, q + 30)), 0, 0, 3, .62f); }
                                for (int q = 0; q < 2; q++) b.Dish(top + P(q * .05f * (R(id, 41) - .5f), -.04f - .13f * q, q * .05f * (R(id, 42) - .5f)), .165f + .05f * q, .12f, Flora.Plot(3, 3), p => leaf * ((q == 0 ? 1.04f : .80f) + .12f * R(id, 40)), id * 1.7f + q * 2, 7, (0, 1), (.55f, .62f), (1, -.45f));
                                b.At(0, 0, 0);
                            }
                        // Spannschnüre von Stange zu Stange
                        for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) { float h0 = 1.06f + .16f * R(i, j), h1 = 1.06f + .16f * R(i, j + 1); b.Limb(P(xs[i], h0, zs[j]), P(xs[i], h1, zs[j + 1]), .006f, .006f, Rope, 4); b.Limb(P(xs[j], 1.06f + .16f * R(j, i), zs[i]), P(xs[j + 1], 1.06f + .16f * R(j + 1, i), zs[i]), .006f, .006f, Rope, 4); }
                        Kerb(b, team); foreach (int i in new[] { 0, 3 }) foreach (int j in new[] { 0, 3 }) { float x = xs[i], z = zs[j], o = i == 0 ? -1 : 1; b.At(x, .86f, z).Lathe(8, team, 1, 1, (.02f, 0), (.030f, .003f), (.030f, .07f), (.02f, .073f)); b.At(0, 0, 0).Sheet(3, 2, (u, w) => P(x + o * (.028f + .10f * u * u), .92f - .26f * u, z + (w - .5f) * .055f), team, team * .85f); } Fire(.2f, .6f, .2f); Fire(-.4f, .7f, -.2f); m.Height = 1.25f; break;
                    }
                case Kind.Mill:
                    {
                        // Rundhaus: Hier lagern Korn und Mehl, darüber dreht sich der Kasten auf dem Bock
                        var wall = s.Wall.M == Mat.Planks ? Stone : s.Wall; b.At(0, 0, -.06f).Lathe(20, wall, 1, 1, (.76f, -.1f), (.74f, .08f), (.70f, .56f)); for (int i = 0; i < 18; i++) { float a = i * MathF.PI / 9; b.At(MathF.Cos(a) * .72f, -.07f, -.06f + MathF.Sin(a) * .72f, 90 - i * 20).Block(.25f, .2f, .12f, Rock, i + 11, .12f); }
                        if (s.Manner == Manner.Plain) Spire(b, s, 0, .515f, -.06f, .86f, .43f, false, .28f); else for (int i = 0; i < 3; i++) b.At(0, .56f + i * .105f, -.06f).Lathe(20, s.Roof * (1 - .03f * i), 1, 1, (.6f - i * .16f, .0f), (.86f - i * .19f, -.06f), (.875f - i * .19f, -.02f), (.62f - i * .19f, .16f)); b.At(0, .8f, -.06f).Lathe(12, s.Timber * .9f, 1, 1, (.34f, 0), (.2f, .16f), (0, .16f));
                        b.Group(.47f, 0, .46f, 42); Door(b, s, 0, .04f, .03f, 0, .3f, .46f); Drape(b, .34f, .56f, -.13f, team, .34f); b.Group(); Window(b, s, -.5f, .2f, .46f, -46, .16f, .2f);
                        // Kasten aus Brettern mit Leisten und Lüftungsladen
                        var plank = s.Wall.M == Mat.Planks ? s.Wall : Rgb.Mix(Wood, s.Timber, .35f); b.At(0, .92f, -.08f).Box(.86f, .1f, 1.0f, s.Timber); b.At(0, 1.0f, -.08f).Box(.78f, .86f, .92f, plank, .97f); b.At(0, 0, 0); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) b.Beam(P(x * .385f, .98f, -.08f + z * .455f), P(x * .372f, 1.86f, -.08f + z * .445f), .07f, .07f, s.Timber);
                        foreach (int x in new[] { -1, 1 }) { b.Beam(P(x * .4f, 1.42f, -.54f), P(x * .4f, 1.42f, .38f), .035f, .05f, s.Timber); b.Beam(P(x * .4f, 1.02f, -.5f), P(x * .395f, 1.4f, -.1f), .03f, .045f, s.Timber); b.Beam(P(x * .4f, 1.02f, .34f), P(x * .395f, 1.4f, -.06f), .03f, .045f, s.Timber); Window(b, s, x * .395f, 1.5f, -.08f, x * 90, .16f, .18f, false); }
                        b.Beam(P(-.39f, 1.3f, .385f), P(.39f, 1.3f, .385f), .035f, .05f, s.Timber); Window(b, s, -.2f, 1.04f, .385f, 0, .14f, .18f, false); b.Group(0, 0, -.08f); if (s.Manner != Manner.Ottoman) { b.Triangle(P(-.4f, 1.86f, .46f), P(.4f, 1.86f, .46f), P(0, 2.2f, .46f), P(0, 1.8f, 0), s.Gable); b.Triangle(P(-.4f, 1.86f, -.46f), P(.4f, 1.86f, -.46f), P(0, 2.2f, -.46f), P(0, 1.8f, 0), s.Gable); } Roof(b, s, .8f, .92f, 1.86f, .36f, .1f); b.Group();
                        // Steert zum Drehen in den Wind, Flügelwelle
                        b.Beam(P(0, 1.0f, -.54f), P(0, .06f, -1.02f), .075f, .085f, s.Timber); b.Limb(P(0, 1.6f, .3f), P(0, 1.66f, .72f), .062f, .05f, DarkWood, 9); b.At(0, 1.655f, .7f).Blob(.085f, .085f, .06f, Iron * .55f, 1, 0, 10); b.At(0, 0, 0);
                        // Säcke und ein ausgedienter Mühlstein vor der Wand
                        Sack(b, -.12f, 0, .84f, .115f, 2); Sack(b, .1f, 0, .88f, .11f, 5); Sack(b, -.02f, .14f, .8f, .1f, 7); b.At(-.74f, .2f, .6f, -42, 72).Lathe(16, Rock * 1.02f, 1, 1, (.05f, 0), (.2f, 0), (.2f, .07f), (.05f, .07f), (.05f, 0)); b.At(0, 0, 0); if (v % 2 == 0) Wheel(b, .92f, .2f, -.42f, .2f, .05f); else Logs(b, .86f, 0, -.5f, 2, .5f, .055f);
                        var sail = Mover(m, 0, 1.67f, .78f, Motion.Sails); var dye = team.As(Mat.Cloth); sail.At(0, 0, -.03f, 0, 90).Cone(.075f, .06f, .09f, 10, DarkWood * 1.1f); sail.At(0, 0, 0);
                        for (int i = 0; i < 4; i++)
                        {
                            float a = i * MathF.PI / 2 + .5f, c = MathF.Cos(a), q = MathF.Sin(a); V3 A(float along, float across, float z = 0) => P(c * along - q * across, q * along + c * across, z);
                            sail.Beam(A(0, 0), A(1.06f, 0), .04f, .05f, DarkWood * 1.25f); for (int r = 0; r < 7; r++) { float l = .24f + r * .132f; sail.Beam(A(l, -.03f, .012f), A(l, .235f, .03f), .016f, .02f, Wood); } sail.Beam(A(.24f, .235f, .03f), A(1.035f, .235f, .03f), .018f, .022f, Wood); sail.Beam(A(.24f, .11f, .022f), A(1.035f, .11f, .022f), .012f, .016f, Wood);
                            // Segeltuch, zur Spitze hin in der Farbe des Besitzers
                            for (int r = 0; r < 3; r++) { float l0 = .26f + r * .255f, l1 = l0 + .255f; var col = r == 2 ? dye : Linen; sail.Sheet(3, 2, (u, w) => A(l0 + (l1 - l0) * u, .02f + .205f * w, .04f + .022f * MathF.Sin(w * 3.14f)), col, col * .85f); }
                        }
                        Weathervane(m, s, 0, 2.34f, -.5f, v % 4); Fire(.1f, 1.7f, 0); Fire(-.3f, .8f, .4f); m.Height = 2.2f; break;
                    }
                case Kind.Bakery:
                    {
                        Paving(b, .06f, .2f, .98f, .98f, 23, .28f); b.Group(-.43f, 0, -.2f); Walls(b, s, 1.0f, 1.32f, .74f, .56f, 31); Roof(b, s, 1.0f, 1.32f, .74f, .56f, .14f); Door(b, s, .24f, .08f, .665f, 0, .28f, .46f); Window(b, s, -.2f, .34f, .665f, 0, .3f, .24f, false); Window(b, s, 0, .86f, .665f, 0, .15f, .16f, false); foreach (float z in new[] { -.35f, .3f }) Window(b, s, -.505f, .32f, z, -90, .2f, .24f); Chimney(b, s, -.22f, .95f, -.4f, .55f, .2f);
                        // Verkaufsbrett mit frischem Brot unter dem Fenster
                        b.At(-.2f, .28f, .74f).Box(.44f, .03f, .17f, Wood * 1.05f); for (int i = 0; i < 4; i++) Bread(b, -.36f + i * .108f, .31f, .75f, i, .9f); b.Group(); Drape(b, -.86f, .72f, .535f, team, .4f);
                        // Kuppelofen aus Lehm auf steinernem Sockel, vorn das glühende Ofenloch
                        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) if (i == 0 || i == 3 || j == 3) b.At(.27f + i * .19f, -.06f, -.72f + j * .21f, 90 * ((i + j) % 2)).Block(.2f, .38f, .2f, Rock * (.94f + .1f * MeshData.Hash(i, j)), i * 5 + j, .08f); b.At(.555f, .28f, -.4f).Box(.8f, .06f, .86f, Rock * .85f); var clay = new Rgb(0xC9A47A, Mat.Plaster);
                        b.At(.555f, .33f, -.44f).Lathe(20, clay, 1, 1.05f, (.385f, 0), (.385f, .1f), (.35f, .23f), (.27f, .33f), (.15f, .395f), (0, .415f)); 
                        // Vorbau mit Ziegelbogen, darin die Glut
                        b.At(.555f, .34f, -.1f).Box(.43f, .3f, .22f, clay * .97f, .8f); b.At(.555f, .34f, .004f).Lathe(18, new Rgb(0x1E120E), 1, .02f, (0, 0), (.128f, 0), (.128f, .1f), (.118f, .15f), (.09f, .195f), (.05f, .22f), (0, .228f)); Embers(b, .555f, .345f, .012f, .1f, 9);
                        b.At(0, 0, 0); for (int i = 0; i < 11; i++) { float a = i / 10f * MathF.PI, u = MathF.Cos(a), w = MathF.Sin(a); b.Beam(P(.555f + u * .122f, .44f + w * .122f, .012f), P(.555f + u * .182f, .44f + w * .182f, .012f), .05f, .046f, Rgb.Mix(new Rgb(0xA8593C, Mat.Tile), new Rgb(0x7E4230, Mat.Tile), MeshData.Hash(i, 5))); } foreach (int q in new[] { -1, 1 }) for (int i = 0; i < 2; i++) b.At(.555f + q * .152f, .335f + i * .05f, .012f).Box(.06f, .045f, .05f, Rgb.Mix(new Rgb(0xA8593C, Mat.Tile), new Rgb(0x7E4230, Mat.Tile), MeshData.Hash(i, q + 9)));
                        b.At(.555f, .305f, .08f).Box(.46f, .035f, .16f, Rock * .95f);
                        Chimney(b, s, .555f, .66f, -.68f, .5f, .2f); Smoke(.555f, 1.36f, -.68f);
                        // Backtrog, Brettregal voller Laibe, Brennholz und Mehlsäcke
                        b.Group(-.32f, 0, .8f, -6); foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) b.Beam(P(x * .32f, 0, z * .09f), P(x * .3f, .28f, z * .08f), .035f, .035f, DarkWood); b.At(0, .27f, 0).Box(.74f, .035f, .27f, Wood * 1.08f); for (int i = 0; i < 9; i++) Bread(b, -.29f + .145f * (i % 5), .305f, -.06f + .125f * (i / 5), i + 5); b.Group();
                        Sack(b, .16f, 0, .32f, .115f, 3, new Rgb(0xEDE6D6)); Sack(b, .15f, 0, .55f, .11f, 6); Logs(b, .93f, 0, .3f, 3, .42f, .042f); b.At(0, 0, 0).Limb(P(.98f, .02f, -.02f), P(.9f, .98f, -.3f), .012f, .012f, Wood, 6); b.At(.895f, .98f, -.31f, 0, 72).Box(.14f, .2f, .014f, Wood * 1.1f);
                        Sign(m, b, .06f, .82f, .44f, 0, team, 2); Weathervane(m, s, -.43f, 1.42f, -.86f, 1); Fire(-.4f, 1.0f, 0); Fire(-.5f, .9f, -.5f); m.Height = 1.45f; break;
                    }
                case Kind.Brewery:
                    {
                        Paving(b, .06f, .1f, .98f, .98f, 29, .3f); b.Group(-.4f, 0, -.22f); Walls(b, s, 1.06f, 1.38f, .84f, .72f, 37); Roof(b, s, 1.06f, 1.38f, .84f, .72f, .14f); Door(b, s, .1f, .08f, .695f, 0, .4f, .56f); Window(b, s, 0, 1.0f, .695f, 0, .2f, .22f, false); foreach (float z in new[] { -.4f, .3f }) Window(b, s, -.535f, .36f, z, -90, .2f, .26f); Window(b, s, -.33f, .36f, .695f, 0, .15f, .22f, false); b.Group();
                        // Darre: Laterne auf dem First, aus der es dampft
                        b.At(-.4f, 1.5f, -.4f).Box(.3f, .24f, .3f, s.Gable); foreach (int q in new[] { -1, 1 }) { b.At(-.4f + q * .155f, 1.56f, -.4f).Box(.012f, .13f, .2f, Dark); b.At(-.4f, 1.56f, -.4f + q * .155f).Box(.2f, .13f, .012f, Dark); } b.Group(-.4f, 0, -.4f); Pyramid(b, s.Lean(.04f, 3), .23f, 1.74f, .3f); b.Group();
                        // Sudkessel aus Kupfer über dem Feuer, davor ein Tritt für den Brauer
                        for (int i = 0; i < 11; i++) { float a = i / 11f * MathF.PI * 2 + .3f; if (MathF.Sin(a) > .8f) continue; b.At(.57f + MathF.Cos(a) * .3f, -.05f, -.24f + MathF.Sin(a) * .3f, 90 - a * 57.296f).Block(.2f, .33f, .17f, Rock * (.88f + .1f * MeshData.Hash(i, 3)), i + 8, .1f); } b.At(.57f, -.02f, .0f).Box(.24f, .24f, .06f, new Rgb(0x1E120E)); Embers(b, .57f, .015f, .035f, .1f, 4); for (int i = 0; i < 5; i++) b.At(0, 0, 0).Limb(P(.47f + .05f * i, .025f + .03f * (i % 2), .1f + .02f * (i % 3)), P(.53f + .02f * i, .05f, -.1f), .02f, .018f, new Rgb(0x5A4030, Mat.Bark), 6);
                        b.At(.57f, .22f, -.24f).Lathe(22, Copper, 1, 1, (.16f, 0), (.29f, .06f), (.335f, .16f), (.325f, .27f), (.3f, .33f), (.335f, .37f), (.325f, .385f), (.29f, .355f)); b.At(.57f, .55f, -.24f).Lathe(18, new Rgb(0xA8702E), 1, 1, (.3f, 0), (.25f, .008f), (0, .012f)); b.At(.57f, .553f, -.24f).Lathe(18, new Rgb(0xE6D29C), 1, 1, (.302f, .002f), (.285f, .014f), (.262f, .006f)); for (int i = 0; i < 30; i++) { float a = i * 2.4f + .3f * R(i, 31), r = i < 13 ? .245f + .03f * R(i, 32) : .22f * MathF.Sqrt(R(i, 32)), e = i < 13 ? .020f + .026f * R(i, 33) : .006f + .022f * R(i, 33) * R(i, 34); b.At(.57f + MathF.Cos(a) * r, .558f, -.24f + MathF.Sin(a) * r, i * 50).Lathe(7, new Rgb(.62f, .50f, .30f) * (.86f + .2f * R(i, 35)), 1.25f, .85f, (e, 0), (e * .8f, .006f), (0, .009f)); } foreach (int q in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { float a = (i / 5f - .5f) * 3, c = ((i + 1) / 5f - .5f) * 3; b.At(0, 0, 0).Limb(P(.57f + q * (.33f + .06f * MathF.Cos(a)), .47f, -.24f + .07f * MathF.Sin(a)), P(.57f + q * (.33f + .06f * MathF.Cos(c)), .47f, -.24f + .07f * MathF.Sin(c)), .012f, .012f, Iron * .6f, 5); }
                        b.At(.56f, 0, .33f).Box(.46f, .13f, .34f, DarkWood * 1.1f, .96f); b.At(.56f, .125f, .33f).Box(.5f, .025f, .36f, Wood); Smoke(.57f, .72f, -.24f);
                        // Fässer auf dem Lager, Hopfensäcke, Maischbottich
                        foreach (float z in new[] { .62f, .88f }) b.At(0, 0, 0).Beam(P(-.94f, .04f, z), P(-.18f, .04f, z), .07f, .08f, DarkWood); for (int i = 0; i < 3; i++) Cask(b, -.78f + i * .25f, .08f, .75f, .118f, .36f, 0); for (int i = 0; i < 2; i++) Cask(b, -.655f + i * .25f, .285f, .75f, .118f, .36f, 0); Sack(b, .15f, 0, .28f, .12f, 4, new Rgb(0xAFC46C)); Sack(b, .12f, 0, .5f, .11f, 1); b.At(.88f, 0, .52f).Lathe(14, Wood * .95f, 1, 1, (0, 0), (.13f, 0), (.15f, .2f), (.135f, .2f), (.125f, .16f), (0, .16f)); foreach (float y in new[] { .05f, .15f }) b.At(.88f, y, .52f).Lathe(14, Iron * .55f, 1, 1, (.13f + y * .1f, 0), (.14f + y * .1f, .002f), (.14f + y * .1f, .02f), (.13f + y * .1f, .022f)); b.At(0, 0, 0);
                        Drape(b, -.84f, .84f, .485f, team, .44f); Sign(m, b, .02f, .9f, .46f, 0, team, 3); Weathervane(m, s, -.4f, 2.14f, -.4f, 2); Fire(-.4f, 1.2f, 0); Fire(-.3f, 1.0f, -.6f); m.Height = 1.9f; break;
                    }
                case Kind.Tavern:
                    {
                        Paving(b, -1.42f, .0f, 1.42f, 1.42f, 47, .37f); b.Group(-.12f, 0, -.74f, 90); Walls(b, s, 1.22f, 2.5f, 1.06f, .82f, 43); Roof(b, s, 1.22f, 2.5f, 1.06f, .82f, .18f); Window(b, s, 0, .5f, 1.26f, 0, .22f, .28f); Window(b, s, 0, 1.24f, 1.26f, 0, .16f, .2f, false); Window(b, s, 0, .5f, -1.26f, 180, .22f, .28f); Window(b, s, 0, 1.24f, -1.26f, 180, .16f, .2f, false); b.Group();
                        // Eingang mit Laternen, Fenster mit Blumenkästen, Zwerchgiebel
                        Door(b, s, -.12f, .1f, -.115f, 0, .38f, .62f); foreach (float x in new[] { -1.02f, -.6f, .36f, .78f }) Window(b, s, x, .42f, -.125f, 0, .2f, .27f, x != -.6f && x != .36f, true); Lantern(m, -.42f, .86f, -.04f); Lantern(m, .18f, .86f, -.04f); foreach (float x in new[] { -.42f, .18f }) b.At(0, 0, 0).Limb(P(x, .86f, -.13f), P(x, .87f, -.03f), .009f, .009f, Iron * .5f, 5);
                        if (!s.Homely) { b.Group(-.12f, 0, -.46f); b.At(0, 1.04f, .0f).Box(.62f, .5f, .62f, s.Wall); Window(b, s, 0, 1.14f, .315f, 0, .22f, .26f); b.Triangle(P(-.31f, 1.54f, .31f), P(.31f, 1.54f, .31f), P(0, 1.84f, .31f), P(0, 1.4f, 0), s.Gable); Roof(b, s.Lean(s.Thick, Math.Min(3, s.Courses)), .62f, .62f, 1.52f, .32f, .09f); b.Group(); } Chimney(b, s, .72f, 1.5f, -.86f, .72f, .26f); Smoke(.72f, 2.42f, -.86f); Drape(b, -.81f, .98f, -.1f, team, .5f); Drape(b, .57f, .98f, -.1f, team, .5f);
                        // Tische mit Bänken, darauf Krüge, Brot und Käse
                        foreach (var (x, z) in new[] { (-.72f, .81f), (.68f, .87f) })
                        {
                            b.Group(x, 0, z); b.At(0, .33f, 0).Box(.86f, .035f, .32f, Wood * 1.06f); foreach (int q in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(q * .32f, 0, -.12f), P(q * .32f, .33f, .08f), .045f, .04f, DarkWood); b.Beam(P(q * .32f, 0, .12f), P(q * .32f, .33f, -.08f), .045f, .04f, DarkWood); b.At(0, SeatAt - .03f, q * .31f).Box(.84f, .03f, .15f, Wood * .95f); foreach (int p in new[] { -1, 1 }) b.At(p * .34f, 0, q * .31f).Box(.05f, SeatAt - .03f, .12f, DarkWood); }
                            Mug(b, -.28f, .365f, .02f); Mug(b, .1f, .365f, -.06f); Mug(b, .33f, .365f, .05f); Bread(b, -.1f, .365f, .05f, 3, 1.15f); b.At(.21f, .365f, .06f).Lathe(16, new Rgb(.52f, .37f, .15f), 1, 1, (0, 0), (.048f, 0), (.055f, .008f), (.056f, .028f), (.050f, .038f), (0, .040f)); b.At(-.02f, .365f, -.07f).Lathe(12, new Rgb(0x8C5A3E, Mat.Plaster), 1, 1, (0, 0), (.035f, 0), (.052f, .05f), (.03f, .1f), (.036f, .125f), (.026f, .12f), (.02f, .06f), (0, .05f)); b.Group();
                        }
                        // Fass mit Zapfhahn, Vorrat an der Hauswand
                        foreach (float z in new[] { .16f, .4f }) { b.At(1.16f, 0, z).Box(.3f, .16f, .045f, DarkWood); } Cask(b, 1.16f, .15f, .28f, .17f, .44f, 0); b.At(0, 0, 0).Limb(P(1.16f, .24f, .5f), P(1.16f, .23f, .57f), .014f, .012f, Brass, 6); b.Limb(P(1.16f, .23f, .55f), P(1.16f, .28f, .55f), .008f, .012f, Brass, 5); Barrel(b, 1.32f, 0, -.32f, .13f, .32f); Barrel(b, 1.32f, 0, -.64f, .13f, .32f); Barrel(b, 1.36f, .0f, -.98f, .12f, .3f, true); Crate(b, 1.3f, 0, -1.24f, .24f, 14); Sack(b, -1.4f, 0, .2f, .12f, 5);
                        // Pfosten mit Wirtshausschild und Laterne, dazwischen eine Wimpelschnur
                        foreach (int q in new[] { -1, 1 }) { V3 foot = P(q * 1.38f, -.05f, 1.38f), head = P(q * 1.38f, 1.12f, 1.38f); b.Limb(foot, head, .035f, .028f, DarkWood, 7); b.At(head.X, head.Y, head.Z).Blob(.045f, .05f, .045f, Brass, 1, 0, 7); b.At(0, 0, 0).Beam(P(q * 1.4f, 1.0f, 1.38f), P(q * 1.14f, 1.0f, 1.38f), .028f, .028f, DarkWood); Lantern(m, q * 1.18f, .99f, 1.38f); Garland(b, head + P(0, -.04f, 0), P(q * 1.12f, 1.12f, -.1f), team, 9, q + 3); }
                        Garland(b, P(-1.38f, 1.08f, 1.38f), P(1.38f, 1.08f, 1.38f), team, 17, 7); Sign(m, b, .02f, 1.04f, -.1f, 0, team, 3); Bush(b, -1.36f, .56f, .14f, 3); Bush(b, 1.38f, .82f, .13f, 5); Weathervane(m, s, -1.3f, 2.02f, -.74f, 0); Fire(-.3f, 1.4f, -.7f); Fire(.5f, 1.3f, -.6f); m.Height = 2.0f; break;
                    }
            }
            b.Group(); b.At(0, 0, 0);
        }

        // ------------------------------------------------------------ Feldfrüchte
        /// <summary>Aufgehäufelte Reihen aus bröckeliger Erde; der Rand läuft unregelmäßig im Boden aus.</summary>
        static void Bed(MeshData b, int rows, float step, int v, Rgb? soil = null)
        {
            var c = soil ?? Soil; float half = rows * step * .5f; int nx = rows * 4 + 4, nz = 16; float N(float x, float z) => MeshData.Hash((int)MathF.Round(x * 40) + v * 13, (int)MathF.Round(z * 40) + 7) - .5f;
            V3 At(int i, int k)
            {
                float x = i <= 1 ? -half - (i == 0 ? .10f : .02f) : i >= nx - 1 ? half + (i == nx ? .10f : .02f) : -half + (i - 2) * step / 4, z = -.93f + 1.86f * k / nz; bool rim = i == 0 || i == nx || k == 0 || k == nz; x += N(x, z) * (rim ? .11f : .025f); z += N(z, x + 3) * (rim ? .11f : .05f);
                return P(x, rim ? -.09f : .046f + .036f * MathF.Cos((x + half) / step * 6.28318f + MathF.PI) + .024f * N(x + 9, z), z);
            }
            var p = new V3[nx + 1, nz + 1]; for (int i = 0; i <= nx; i++) for (int k = 0; k <= nz; k++) p[i, k] = At(i, k);
            V3 Nm(int i, int k) => V3.Cross(p[i, Math.Min(nz, k + 1)] - p[i, Math.Max(0, k - 1)], p[Math.Min(nx, i + 1), k] - p[Math.Max(0, i - 1), k]).Normalized(); Rgb Tone(V3 q) => c * (.70f + 4.2f * Math.Clamp(q.Y, 0, .09f) + .14f * N(q.Z, q.X));
            b.At(0, 0, 0); for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) { V3 q0 = p[i, k], q1 = p[i + 1, k], q2 = p[i + 1, k + 1], q3 = p[i, k + 1]; b.Patch(q0, q3, q2, Nm(i, k), Nm(i, k + 1), Nm(i + 1, k + 1), Tone(q0), Tone(q3), Tone(q2)); b.Patch(q0, q2, q1, Nm(i, k), Nm(i + 1, k + 1), Nm(i + 1, k), Tone(q0), Tone(q2), Tone(q1)); }
        }
        /// <summary>Lesesteine am Rain und vorn zwei Grenzpfähle mit dem Band des Besitzers.</summary>
        static void Kerb(MeshData b, Rgb team)
        {
            foreach (int q in new[] { -1, 1 })
            {
                for (int i = 0; i < 7; i++) { float w = .045f + .075f * MeshData.Hash(i + q * 7, 41); b.At(q * (.95f + .05f * MeshData.Hash(i, q + 42)), -.035f, -.88f + i * .28f + .20f * MeshData.Hash(i, q + 43), i * 77).Shape(Shapes.All("felsen")["fels" + (i + q + 7) % 7 + "g"], new Rgb(.40f, .375f, .33f, Mat.Boulder) * (.80f + .30f * MeshData.Hash(i, q + 44)), w, .9f); } float x = q * .95f, z = .95f; b.At(0, 0, 0).Limb(P(x, -.05f, z), P(x, .42f, z), .026f, .022f, DarkWood * 1.15f, 7); b.At(x, .42f, z).Blob(.027f, .014f, .027f, Wood, 2, 0, 7);
                b.At(x, .33f, z).Lathe(8, team, 1, 1, (.02f, 0), (.031f, .002f), (.03f, .05f), (.02f, .052f)); b.At(0, 0, 0).Sheet(3, 2, (u, w) => P(x - q * (.028f + .012f * MathF.Sin(u * 3)), .37f - .2f * u, z + .028f + .015f * u + (w - .5f) * .045f), team, team * .85f);
            }
            b.At(0, 0, 0);
        }
        /// <summary>Aufrechte Karte mit einem Büschel aus der Lage der Feldfrüchte; unten steht sie im Schatten der übrigen.</summary>
        static void Stand(MeshData b, V3 foot, float turn, float wide, float high, (float, float, float, float) tile, Rgb c, float lean = 0, float low = .6f)
        {
            V3 side = P(MathF.Cos(turn), 0, MathF.Sin(turn)), to = P(-side.Z, 0, side.X); b.Spray(foot, (P(0, 1, 0) + to * lean).Normalized(), side, high, wide, tile, _ => P(to.X * .15f, 1, to.Z * .15f), p => c * (low + (1 - low) * Math.Clamp((p.Y - foot.Y) / high, 0, 1)));
        }
        static void Cabbage(MeshData b, float x, float z, float s, int seed, float y = .082f)
        {
            float H(int i) => MeshData.Hash(seed, i); var c = Rgb.Mix(new Rgb(.285f, .262f, .118f, Mat.Crop), new Rgb(.245f, .245f, .128f, Mat.Crop), H(1)); if (seed % 5 == 0) c = new Rgb(.26f, .128f, .140f, Mat.Crop); c *= .9f + .2f * H(2);
            b.At(0, 0, 0).Dish(P(x, y, z), .128f * s, .100f * s, Flora.Plot(2, 2 + (seed & 1)), p => c * (.62f + .38f * Math.Clamp((p.Y - y) / (.09f * s), 0, 1)), seed * 1.9f, 9, (0, 1), (.28f, .90f), (.46f, .52f), (.64f, .34f), (1, .18f));
            for (int i = 0; i < 3; i++) { float a = i * 2.1f + seed; V3 o = P(MathF.Cos(a), 0, MathF.Sin(a)); b.Spray(P(x, y + .005f, z) + o * (.05f * s), (o + P(0, .32f, 0)).Normalized(), P(-o.Z, 0, o.X), .105f * s, .095f * s, Flora.Plot(3, 2), _ => (o * .3f + P(0, 1, 0)).Normalized(), _ => c * (.70f + .12f * H(i + 4)), .5f, .18f); }
        }
        static void Turnip(MeshData b, float x, float z, float s, int seed)
        {
            b.At(x, .072f, z).Blob(.034f * s, .030f * s, .034f * s, seed % 3 == 0 ? new Rgb(.40f, .33f, .23f) : new Rgb(.25f, .085f, .125f), seed, .05f, 7); b.At(0, 0, 0); var g = new Rgb(.280f, .250f, .105f, Mat.Crop) * (.88f + .24f * MeshData.Hash(seed, 1));
            for (int i = 0; i < 3; i++) Stand(b, P(x, .078f, z), seed * 1.3f + i * 1.0472f, .185f * s, .185f * s, Flora.Plot(2, 1), g, i == 1 ? .16f : -.12f, .7f); b.Dish(P(x, .110f, z), .082f * s, .030f * s, Flora.Plot(2 + (seed & 1), 2), _ => Flora.Herb * .92f, seed, 6, (0, 1), (1, 0));
        }
        static void Leek(MeshData b, float x, float z, float s, int seed) { var g = new Rgb(.262f, .252f, .100f, Mat.Crop) * (.88f + .28f * MeshData.Hash(seed, 1)); for (int i = 0; i < 2; i++) Stand(b, P(x, .055f, z), seed * .9f + i * 1.5708f, .20f * s, .225f * s, Flora.Plot(1, 1), g, .08f, .75f); }
        /// <summary>Zusammengestellte Garben auf dem abgeernteten Eck.</summary>
        static void Shock(MeshData b, float x, float z, int seed, float s = 1)
        {
            var c = new Rgb(.252f, .268f, .106f, Mat.Crop); b.At(0, 0, 0); for (int i = 0; i < 5; i++) { float a = i * 1.257f + seed; V3 o = P(MathF.Cos(a), 0, MathF.Sin(a)); for (int q = 0; q < 3; q++) { float t = a + q * 1.0472f; b.Spray(P(x, .01f, z) + o * (.115f * s), (P(0, 1, 0) - o * .22f).Normalized(), P(MathF.Cos(t), 0, MathF.Sin(t)), .44f * s, .44f * s, Flora.Plot(3, 1), _ => (o * .35f + P(0, 1, 0)).Normalized(), p => c * ((.62f + .42f * Math.Clamp(p.Y / (.4f * s), 0, 1)) * (.92f + .16f * MeshData.Hash(seed, i)))); } }
        }
        static void Scarecrow(MeshData b, Rgb team, float x, float z)
        {
            // Alter Kittel über dem Querholz, aus Ärmeln, Kragen und Saum schaut das Stroh; das Halstuch trägt die Farbe des Hofs
            var smock = new Rgb(.235f, .185f, .115f, Mat.Cloth); var hay = Straw * .8f; float H(int i, int j) => MeshData.Hash(i * 7 + 3, j); b.At(0, 0, 0).Limb(P(x, 0, z), P(x + .01f, .62f, z), .020f, .017f, DarkWood, 6); b.Limb(P(x - .21f, .455f, z), P(x + .21f, .475f, z + .01f), .014f, .013f, DarkWood, 6);
            b.At(x, .235f, z, 0, 3).Lathe(11, smock, 1, .62f, (.098f, 0), (.088f, .07f), (.070f, .14f), (.084f, .215f), (.062f, .262f), (.028f, .285f), (0, .287f)); b.At(0, 0, 0);
            foreach (int q in new[] { -1, 1 })
            {
                b.Limb(P(x + q * .055f, .478f, z), P(x + q * .185f, .446f + q * .01f, z + .004f), .038f, .031f, smock * .95f, 8); for (int i = 0; i < 6; i++) b.Limb(P(x + q * .175f, .45f + q * .01f, z), P(x + q * (.225f + .035f * H(i, q)), .43f - .05f * H(i, q + 4), z + .06f * (H(i, q + 8) - .5f)), .005f, .0025f, hay, 3);
            }
            for (int i = 0; i < 11; i++) { float a = i * .571f; b.Limb(P(x + MathF.Cos(a) * .078f, .25f, z + MathF.Sin(a) * .05f), P(x + MathF.Cos(a) * (.09f + .02f * H(i, 20)), .175f + .03f * H(i, 21), z + MathF.Sin(a) * .066f), .0055f, .0025f, hay, 3); }
            b.At(x + .004f, .505f, z, 0, 14).Lathe(9, team.As(Mat.Cloth), 1, .85f, (.046f, 0), (.058f, .012f), (.046f, .034f), (.026f, .040f)); b.At(x + .008f, .585f, z + .008f).Blob(.050f, .060f, .052f, new Rgb(.40f, .33f, .22f, Mat.Cloth), 3, .06f, 9); foreach (int q in new[] { -1, 1 }) b.At(x + .008f + q * .017f, .592f, z + .056f).Blob(.0055f, .0055f, .004f, new Rgb(.03f, .025f, .02f), 1, 0, 5);
            b.At(x + .008f, .618f, z + .004f, 0, 9).Lathe(12, Straw * .82f, 1, 1, (.112f, -.012f), (.115f, -.004f), (.058f, .012f), (.050f, .050f), (.028f, .068f), (0, .070f)); b.At(0, 0, 0);
        }

        // ------------------------------------------------------------ Hausrat
        /// <summary>Rundes, eingeschnittenes Brot.</summary>
        static void Bread(MeshData b, float x, float y, float z, int seed, float s = 1)
        {
            float a = seed * 47 * MathF.PI / 180, c = MathF.Cos(a), q = MathF.Sin(a); V3 On(float u, float w) => P(x + (u * c + w * q) * s, y + (.0215f + .035f * MathF.Sqrt(MathF.Max(0, 1 - u * u / .003136f - w * w / .002116f))) * s, z + (w * c - u * q) * s);
            b.At(x, y + .022f * s, z, seed * 47).Blob(.056f * s, .035f * s, .046f * s, Rgb.Mix(Crust, Loaf, MeshData.Hash(seed, 2)), seed, .04f, 9); b.At(0, 0, 0); for (int i = -1; i < 2; i++) { V3 e = On(i * .024f - .007f, -.022f), f = On(i * .024f + .007f, .022f), n = On(i * .024f, 0); b.Beam(e, n, .0075f * s, .003f, new Rgb(0xD9B98A)); b.Beam(n, f, .0075f * s, .003f, new Rgb(0xD9B98A)); }
        }
        /// <summary>Glut: dunkle Brocken, zwischen denen es orange und gelb leuchtet.</summary>
        static void Embers(MeshData b, float x, float y, float z, float w, int seed)
        {
            for (int i = 0; i < 11; i++) { float u = (i - 5) / 5f, h = MeshData.Hash(seed, i); var c = i % 3 == 0 ? new Rgb(0x4A2A20, Mat.Bark) : i % 3 == 1 ? new Rgb(0xE8641C, Mat.Glow) : new Rgb(0xFFA63A, Mat.Glow); b.At(x + u * w, y + .012f + .022f * h * (1.3f - MathF.Abs(u)), z + .012f * h).Blob(.017f + .008f * h, .013f + .01f * h, .012f, c, i, .2f, 6); }
            b.At(0, 0, 0);
        }
        static void Mug(MeshData b, float x, float y, float z) { b.At(x, y, z).Lathe(10, Wood * .9f, 1, 1, (0, 0), (.026f, 0), (.023f, .06f), (.019f, .06f), (.019f, .052f), (0, .052f)); b.At(x, y + .055f, z).Blob(.02f, .012f, .02f, new Rgb(0xF4ECD0), 1, .15f, 7); b.At(0, 0, 0).Limb(P(x + .024f, y + .046f, z), P(x + .042f, y + .034f, z), .005f, .005f, Wood * .8f, 4); b.Limb(P(x + .042f, y + .034f, z), P(x + .024f, y + .014f, z), .005f, .005f, Wood * .8f, 4); }
        /// <summary>Liegendes Fass, Achse entlang Z.</summary>
        static void Cask(MeshData b, float x, float y, float z, float r, float len, float yaw)
        {
            b.Group(x, y + r, z, yaw); b.At(0, 0, -len / 2, 0, 90).Lathe(14, Wood * .92f, 1, 1, (0, -.0f), (r * .8f, 0), (r * .97f, len * .28f), (r, len * .5f), (r * .97f, len * .72f), (r * .8f, len), (r * .7f, len), (r * .7f, len * .955f), (0, len * .955f)); b.At(0, 0, -len / 2 + .002f, 0, 90).Lathe(14, Wood * .8f, 1, 1, (0, .0f), (r * .72f, 0), (r * .72f, .012f));
            foreach (float k in new[] { .1f, .3f, .7f, .9f }) { float q = r * (1.02f - .72f * (k - .5f) * (k - .5f) * 1.1f); b.At(0, 0, -len / 2 + len * k - .01f, 0, 90).Lathe(14, Iron * .5f, 1, 1, (q * .94f, 0), (q + .007f, .002f), (q + .007f, .022f), (q * .94f, .024f)); } b.Group();
        }
        /// <summary>Durchhängende Schnur mit Wimpeln.</summary>
        static void Garland(MeshData b, V3 p, V3 q, Rgb team, int n, int seed)
        {
            float sag = (q - p).Length() * .075f; V3 At(float t) => V3.Mix(p, q, t) + P(0, -4 * sag * t * (1 - t), 0); var dir = (q - p); dir.Y = 0; dir = dir.Normalized(); b.At(0, 0, 0);
            for (int i = 0; i < n; i++) { V3 a = At(i / (float)n), c = At((i + 1f) / n), m = V3.Mix(a, c, .5f); b.Limb(a, c, .005f, .005f, Rope, 3); var col = (i % 2 == 0 ? team : Linen).As(Mat.Cloth); var side = P(-dir.Z, 0, dir.X) * .01f; foreach (int w in new[] { -1, 1 }) b.Triangle(m - dir * .045f, m + dir * .045f, m + P(0, -.12f, 0), m + side * w, col); }
        }
    }
}
