using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Felder, Werkstätten und Schenke: alles, was die Leute satt und zufrieden macht. Dazu die Plätze, an denen gearbeitet und getrunken wird.</summary>
    public static partial class Models
    {
        static readonly Rgb Soil = new Rgb(0x8A6440, Mat.Dirt), Furrow = new Rgb(0x7A5636, Mat.Dirt), Copper = new Rgb(0xC97B48, Mat.Metal), Crust = new Rgb(0xB98A56, Mat.Plain), Loaf = new Rgb(0x966640, Mat.Plain);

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
                        Bed(b, 7, .26f);
                        // Kohl, Rüben und Lauch in wechselnden Reihen
                        for (int i = 0; i < 7; i++)
                        {
                            int crop = (i / 2 + v) % 3; float x = -.78f + i * .26f; int n = crop == 0 ? 8 : crop == 1 ? 11 : 15;
                            for (int j = 0; j < n; j++) { float z = -.84f + 1.68f * (j + .5f) / n + (R(i, j) - .5f) * .05f, q = x + (R(i + 20, j) - .5f) * .04f; if (crop == 0) Cabbage(b, q, z, .8f + .35f * R(i + 40, j), i * 31 + j); else if (crop == 1) Turnip(b, q, z, .8f + .4f * R(i + 40, j), i * 31 + j); else Leek(b, q, z, .8f + .4f * R(i + 40, j), i * 31 + j); }
                        }
                        Kerb(b, team); if (v % 3 != 1) Scarecrow(b, team, .66f, .6f);
                        // Schubkarre mit Ernte
                        if (v % 3 == 1) { b.Group(.62f, 0, .62f, 35); b.At(0, .14f, 0).Box(.24f, .1f, .34f, Wood, 1.25f); foreach (int q in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(q * .1f, .13f, .16f), P(q * .13f, .24f, -.42f), .022f, .026f, DarkWood); b.Limb(P(q * .1f, .14f, -.12f), P(q * .12f, .0f, -.14f), .014f, .014f, DarkWood, 5); } Wheel(b, 0, .1f, .26f, .1f, .03f); for (int i = 0; i < 5; i++) Cabbage(b, -.06f + .06f * (i % 3), -.06f + .1f * (i / 2), .72f, i, .24f); b.Group(); }
                        Fire(.3f, .2f, .2f); m.Height = .3f; break;
                    }
                case Kind.Wheat:
                    {
                        Bed(b, 8, .22f); var straw = new Rgb(0xC0913E, Mat.Straw); bool cut = v % 3 == 1; const float C = .26f; if (cut) { b.At(-.31f, .02f, 0).Box(1.14f, .06f, 1.78f, straw * 1.12f); b.At(.57f, .02f, -.32f).Box(.62f, .06f, 1.14f, straw * 1.12f); } else b.At(0, .02f, 0).Box(1.78f, .06f, 1.78f, straw * 1.12f); b.At(0, 0, 0);
                        // Dichtes Korn: Halm, Blatt und nickende Ähre; ein Eck kann schon abgeerntet sein
                        for (int i = 0; i < 25; i++) for (int j = 0; j < 26; j++)
                            {
                                float g = R(i, j), q = R(i + 50, j), x = -.88f + i * .0733f + (g - .5f) * .09f, z = -.88f + j * .0704f + (q - .5f) * .09f, h = .29f + .035f * MathF.Sin(x * 5 + z * 3 + v) + .06f * R(i + 90, j); if (cut && x > C && z > C) continue;
                                float a = R(i + 130, j) * MathF.PI; V3 side = P(MathF.Cos(a), 0, MathF.Sin(a)), cross = P(-side.Z, 0, side.X), light = P((g - .5f) * .7f, 1, (q - .5f) * .7f + .25f).Normalized(); var c = Rgb.Mix(new Rgb(0xE9BC58), new Rgb(0xC48D32), q);
                                V3 foot = P(x, 0, z), neck = P(x + (q - .5f) * .05f, h, z + (g - .5f) * .05f), belly = neck + P(.012f, .042f, .004f), tip = neck + P(.036f, .092f, .01f); b.Blade(foot, foot + (neck - foot) * .5f, neck + P(0, .01f, 0), side, .0055f, .005f, light, c * .8f);
                                b.Blade(neck, belly, tip, side, .006f, .0135f, light, c); if ((i + j) % 2 == 0) b.Blade(neck, belly, tip, cross, .006f, .0135f, light, c * .94f); else b.Blade(P(x, .02f, z), P(x, .02f, z) + cross * .035f + P(0, h * .55f, 0), P(x, 0, z) + cross * .1f + P(0, h * .62f, 0), side, .009f, .008f, light, c * .7f);
                            }
                        // Stoppeln auf dem abgeernteten Eck
                        if (cut) for (int i = 0; i < 26; i++) { float x = .32f + .54f * R(i, 60), z = .32f + .54f * R(i, 61); b.Limb(P(x, .0f, z), P(x + .012f, .085f, z), .011f, .008f, straw * 1.1f, 4); }
                        // Mohn und Kornblumen am Rain
                        for (int i = 0; i < 16; i++) { float a = -.88f + 1.76f * R(i, 7), side = i % 4 < 2 ? .9f : -.9f; V3 o = i % 2 == 0 ? P(a, 0, side) : P(side, 0, a), t = o + P(.02f * (R(i, 8) - .5f), .13f + .08f * R(i, 9), 0); b.Limb(o, t, .005f, .004f, new Rgb(0x6E8A44), 3); b.At(t.X, t.Y, t.Z).Blob(.026f, .016f, .026f, i % 3 == 0 ? new Rgb(0x4E6CC0) : new Rgb(0xCB3A28), i, .15f, 6); b.At(0, 0, 0); }
                        Kerb(b, team); if (v % 3 == 1) { Shock(b, .66f, .66f, 1); Shock(b, .36f, .74f, 2, .8f); } else if (v % 3 == 2) Scarecrow(b, team, -.6f, .5f);
                        Fire(.3f, .3f, .2f); m.Height = .45f; m.Airy = true; break;
                    }
                case Kind.Hopyard:
                    {
                        Bed(b, 4, .46f); var leaf = new Rgb(0x6C9A44, Mat.Leaf); var vine = new Rgb(0x5E8A3C); var cone = new Rgb(0xB9CC74); float[] xs = { -.69f, -.23f, .23f, .69f }, zs = { -.72f, -.24f, .24f, .72f };
                        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++)
                            {
                                // Hohe Stange, an der sich die Rebe hochwindet
                                float x = xs[i], z = zs[j], h = 1.12f + .16f * R(i, j); int id = i * 4 + j; V3 top = P(x + (R(i, j + 9) - .5f) * .07f, h, z + (R(i + 9, j) - .5f) * .07f), foot = P(x, -.05f, z); V3 On(float t) => V3.Mix(foot, top, t); b.At(0, 0, 0).Limb(foot, top, .021f, .015f, DarkWood * (1 + .2f * R(i, 3)), 6);
                                for (int q = 0; q < 14; q++) { float t = q / 14f, w = (q + 1) / 14f, a = q * 1.25f + id, c = a + 1.25f; V3 o = On(t) + P(MathF.Cos(a) * .034f, 0, MathF.Sin(a) * .034f), e = On(w) + P(MathF.Cos(c) * .034f, 0, MathF.Sin(c) * .034f); b.Limb(o, e, .009f, .009f, vine, 4); }
                                for (int q = 0; q < 13; q++) { float t = .12f + .86f * q / 12f, a = q * 2.4f + id, r = .075f + .035f * MathF.Sin(t * 3); V3 o = P(MathF.Cos(a), 0, MathF.Sin(a)), side = P(-o.Z, 0, o.X); b.Card(On(t) + o * r, side * .105f, (P(0, 1, 0) + o * .35f).Normalized() * .1f, (o + P(0, .6f, 0)).Normalized(), leaf * (.82f + .3f * R(id, q))); }
                                for (int q = 0; q < 12; q++) { float t = .38f + .56f * R(id, q + 20), a = q * 2.1f + id * 1.3f; V3 o = On(t) + P(MathF.Cos(a) * .12f, -.02f, MathF.Sin(a) * .12f); b.At(o.X, o.Y, o.Z).Blob(.021f, .031f, .021f, cone * (.88f + .2f * R(id, q)), q, .1f, 6); }
                                b.At(0, 0, 0);
                            }
                        // Spannschnüre von Stange zu Stange
                        for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) { float h0 = 1.06f + .16f * R(i, j), h1 = 1.06f + .16f * R(i, j + 1); b.Limb(P(xs[i], h0, zs[j]), P(xs[i], h1, zs[j + 1]), .006f, .006f, Rope, 4); b.Limb(P(xs[j], 1.06f + .16f * R(j, i), zs[i]), P(xs[j + 1], 1.06f + .16f * R(j + 1, i), zs[i]), .006f, .006f, Rope, 4); }
                        Kerb(b, team); foreach (int q in new[] { -1, 1 }) Garland(b, P(-.69f, 1.13f, q * .72f), P(.69f, 1.13f, q * .72f), team, 9, q + 4); Fire(.2f, .6f, .2f); Fire(-.4f, .7f, -.2f); m.Height = 1.25f; break;
                    }
                case Kind.Mill:
                    {
                        // Rundhaus: Hier lagern Korn und Mehl, darüber dreht sich der Kasten auf dem Bock
                        var wall = s.Wall.M == Mat.Planks ? Stone : s.Wall; b.At(0, 0, -.06f).Lathe(20, wall, 1, 1, (.76f, -.1f), (.74f, .08f), (.70f, .56f)); for (int i = 0; i < 18; i++) { float a = i * MathF.PI / 9; b.At(MathF.Cos(a) * .72f, -.07f, -.06f + MathF.Sin(a) * .72f, 90 - i * 20).Block(.25f, .2f, .12f, Rock, i + 11, .12f); }
                        for (int i = 0; i < 3; i++) b.At(0, .56f + i * .105f, -.06f).Lathe(20, s.Roof * (1 - .03f * i), 1, 1, (.6f - i * .16f, .0f), (.86f - i * .19f, -.06f), (.875f - i * .19f, -.02f), (.62f - i * .19f, .16f)); b.At(0, .8f, -.06f).Lathe(12, s.Timber * .9f, 1, 1, (.34f, 0), (.2f, .16f), (0, .16f));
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
                        b.At(.57f, .22f, -.24f).Lathe(22, Copper, 1, 1, (.16f, 0), (.29f, .06f), (.335f, .16f), (.325f, .27f), (.3f, .33f), (.335f, .37f), (.325f, .385f), (.29f, .355f)); b.At(.57f, .55f, -.24f).Lathe(18, new Rgb(0xA8702E), 1, 1, (.3f, 0), (.25f, .008f), (0, .012f)); b.At(.57f, .553f, -.24f).Lathe(18, new Rgb(0xE6D29C), 1, 1, (.302f, .002f), (.285f, .014f), (.262f, .006f)); for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .23f * MathF.Sqrt((i + .5f) / 9); b.At(.57f + MathF.Cos(a) * r, .562f, -.24f + MathF.Sin(a) * r).Blob(.05f, .016f, .045f, new Rgb(0xEAD9A8), i, .2f, 7); } foreach (int q in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { float a = (i / 5f - .5f) * 3, c = ((i + 1) / 5f - .5f) * 3; b.At(0, 0, 0).Limb(P(.57f + q * (.33f + .06f * MathF.Cos(a)), .47f, -.24f + .07f * MathF.Sin(a)), P(.57f + q * (.33f + .06f * MathF.Cos(c)), .47f, -.24f + .07f * MathF.Sin(c)), .012f, .012f, Iron * .6f, 5); }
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
                            Mug(b, -.28f, .365f, .02f); Mug(b, .1f, .365f, -.06f); Mug(b, .33f, .365f, .05f); Bread(b, -.1f, .365f, .05f, 3, 1.15f); b.At(.21f, .365f, .06f).Lathe(12, new Rgb(0xE6BE5A), 1, 1, (0, 0), (.055f, 0), (.055f, .04f), (0, .04f)); b.At(-.02f, .365f, -.07f).Lathe(12, new Rgb(0x8C5A3E, Mat.Plaster), 1, 1, (0, 0), (.035f, 0), (.052f, .05f), (.03f, .1f), (.036f, .125f), (.026f, .12f), (.02f, .06f), (0, .05f)); b.Group();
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
        static void Bed(MeshData b, int rows, float step) { b.At(0, -.06f, 0).Box(1.9f, .08f, 1.9f, Soil); b.At(0, 0, 0); for (int i = 0; i < rows; i++) { float x = (i - (rows - 1) / 2f) * step; b.Limb(P(x, 0, -.9f), P(x, 0, .9f), .07f, .07f, Furrow, 6); } }
        /// <summary>Feldsteine am Rain und vorn zwei Grenzpfähle mit dem Band des Besitzers.</summary>
        static void Kerb(MeshData b, Rgb team)
        {
            foreach (int q in new[] { -1, 1 })
            {
                for (int i = 0; i < 5; i++) b.At(q * .97f, -.03f, -.84f + i * .42f).Block(.09f, .1f, .16f, Rock * .95f, i + q * 7, .2f); float x = q * .95f, z = .95f; b.At(0, 0, 0).Limb(P(x, -.05f, z), P(x, .42f, z), .026f, .022f, DarkWood * 1.15f, 7); b.At(x, .42f, z).Blob(.027f, .014f, .027f, Wood, 2, 0, 7);
                b.At(x, .33f, z).Lathe(8, team, 1, 1, (.02f, 0), (.031f, .002f), (.03f, .05f), (.02f, .052f)); b.At(0, 0, 0).Sheet(3, 2, (u, w) => P(x - q * (.028f + .012f * MathF.Sin(u * 3)), .37f - .2f * u, z + .028f + .015f * u + (w - .5f) * .045f), team, team * .85f);
            }
            b.At(0, 0, 0);
        }
        static void Cabbage(MeshData b, float x, float z, float s, int seed, float y = .05f)
        {
            var c = Rgb.Mix(new Rgb(0x9DBB78, Mat.Grass), new Rgb(0x6F9A66, Mat.Grass), MeshData.Hash(seed, 1)); if (seed % 5 == 0) c = new Rgb(0x7C5A78, Mat.Grass); b.At(x, y + .045f * s, z).Blob(.062f * s, .056f * s, .062f * s, c * 1.25f, seed, .05f, 8); b.At(0, 0, 0);
            for (int i = 0; i < 6; i++) { float a = i * 1.047f + seed; V3 o = P(MathF.Cos(a), 0, MathF.Sin(a)), t = P(-o.Z, 0, o.X), at = P(x, y, z); V3 p0 = at + o * (.02f * s), p1 = at + o * (.085f * s) + P(0, .045f * s, 0) + t * (.04f * s), p2 = at + o * (.125f * s) + P(0, .062f * s, 0), p3 = at + o * (.085f * s) + P(0, .045f * s, 0) - t * (.04f * s); var g = c * (.86f + .12f * (i % 2)); b.Slab(p0, p1, p2, p3, .006f, at + P(0, -.2f, 0), g, g * .8f); }
        }
        static void Turnip(MeshData b, float x, float z, float s, int seed)
        {
            b.At(x, .05f, z).Blob(.036f * s, .034f * s, .036f * s, seed % 3 == 0 ? new Rgb(0xD8C8B8) : new Rgb(0xA0587C), seed, .05f, 7); b.At(0, 0, 0); var g = new Rgb(0x6E9C46, Mat.Grass);
            for (int i = 0; i < 5; i++) { float a = i * 1.257f + seed; V3 o = P(MathF.Cos(a), 0, MathF.Sin(a)), at = P(x, .075f, z), m = at + o * (.035f * s) + P(0, .075f * s, 0), e = at + o * (.095f * s) + P(0, .085f * s, 0); b.Limb(at, m, .007f, .012f, g * .9f, 4); b.Limb(m, e, .021f * s, .005f, g * (.95f + .15f * (i % 2)), 5); }
        }
        static void Leek(MeshData b, float x, float z, float s, int seed)
        {
            b.At(0, 0, 0).Limb(P(x, .02f, z), P(x, .1f * s, z), .015f, .014f, new Rgb(0xDCE4C8), 6); var g = new Rgb(0x5E8C64, Mat.Grass);
            for (int i = 0; i < 4; i++) { float a = i * 1.571f + seed * .7f; V3 o = P(MathF.Cos(a), 0, MathF.Sin(a)), m = P(x, .17f * s, z) + o * .025f, e = m + o * (.05f * s) + P(0, (.05f - .03f * (i % 2)) * s, 0); b.Limb(P(x, .09f * s, z), m, .012f, .012f, g, 4); b.Limb(m, e, .012f, .002f, g * 1.1f, 4); }
        }
        /// <summary>Zusammengestellte Garben auf dem abgeernteten Eck.</summary>
        static void Shock(MeshData b, float x, float z, int seed, float s = 1)
        {
            var c = new Rgb(0xE0B84E, Mat.Straw); for (int i = 0; i < 5; i++) { float a = i * 1.257f + seed; V3 foot = P(x + MathF.Cos(a) * .11f * s, .0f, z + MathF.Sin(a) * .11f * s), tie = P(x + MathF.Cos(a) * .035f * s, .21f * s, z + MathF.Sin(a) * .035f * s), top = P(x + MathF.Cos(a + .3f) * .07f * s, .36f * s, z + MathF.Sin(a + .3f) * .07f * s); b.At(0, 0, 0).Limb(foot, tie, .062f * s, .036f * s, c * (.9f + .05f * i), 7); b.Limb(tie, top, .036f * s, .062f * s, c * (.98f + .05f * (i % 2)), 7); b.At(tie.X, tie.Y - .012f, tie.Z).Lathe(8, Rope * .8f, 1, 1, (.03f * s, 0), (.046f * s, .004f), (.046f * s, .02f), (.03f * s, .024f)); }
            b.At(0, 0, 0);
        }
        static void Scarecrow(MeshData b, Rgb team, float x, float z)
        {
            b.At(0, 0, 0).Limb(P(x, 0, z), P(x, .62f, z), .02f, .018f, DarkWood, 6); b.Limb(P(x - .22f, .46f, z), P(x + .22f, .47f, z), .016f, .016f, DarkWood, 6); b.At(x, .3f, z).Lathe(9, team, 1, .6f, (.1f, 0), (.085f, .1f), (.1f, .19f), (.03f, .24f)); b.At(x, .6f, z).Blob(.06f, .065f, .06f, Cloth, 1, .05f, 8); b.At(x, .63f, z).Lathe(10, Straw, 1, 1, (.13f, 0), (.06f, .02f), (.05f, .07f), (0, .08f));
            foreach (int q in new[] { -1, 1 }) for (int i = 0; i < 3; i++) b.At(0, 0, 0).Limb(P(x + q * .2f, .465f, z), P(x + q * (.26f + .01f * i), .44f - .03f * i, z + .02f * (i - 1)), .007f, .003f, Straw, 3); b.At(0, 0, 0);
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
