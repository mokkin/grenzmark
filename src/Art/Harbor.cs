using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Hafen und Reuse. Die Schauseite (+Z) des Hafens liegt zur See: hinten Kai und Speicher auf Stein, vorn Stege auf Pfählen, dazwischen Beiboot und Helling.</summary>
    public static partial class Models
    {
        const float QuayTop = .15f, PierTop = .14f, Tide = Terrain.WaterLevel;
        static readonly Rgb Pile = new Rgb(0x5E4836, Mat.Bark), Wicker = new Rgb(0x94724A, Mat.Bark);
        /// <summary>Standplätze der Schiffszimmerleute an der Helling: Ort am Modell und Blickrichtung.</summary>
        public static readonly (float x, float y, float z, float yaw)[] Shipwrights = { (.70f, .13f, .02f, 90), (1.42f, .12f, .24f, -90), (.98f, .15f, -.52f, 0) };

        static void Haven(Model m, Rgb team, int faction, int v)
        {
            var b = m.Parts[0].Mesh; var s = Of(faction); var paint = team.As(Mat.Planks); float R(int i, int j) => MeshData.Hash(i + v * 61, j + 500); var algae = new Rgb(0x5C6A4C, Mat.Rock);
            // Kai aus Quadern, unten grün von Algen
            b.At(0, -1.05f, -.9f).Box(2.84f, 1.16f, 1.12f, Rock * .55f); for (int j = 0; j < 4; j++)
            {
                float y = -.62f + .185f * j; Rgb Tone(int i) => Rgb.Mix(algae, Rock, j < 2 ? .12f : j == 2 ? .4f + .3f * R(i, 7) : 1) * (.76f + .3f * R(i, j));
                for (int i = 0; i < 10; i++) { float w = .3f, x = -1.35f + w * i + (j % 2 == 0 ? 0 : w * .5f); if (x > 1.45f) x = -1.41f; b.At(x, y, -.36f).Block(w * .97f, .182f, .16f, Tone(i), i * 7 + j, .07f); }
                foreach (int q in Sides) for (int i = 0; i < 4; i++) b.At(q * 1.41f, y, -1.36f + .29f * i + (j % 2) * .06f, 90).Block(.285f, .182f, .16f, Tone(i + 20), i * 11 + j + q, .07f);
            }
            for (int i = 0; i < 9; i++) b.At(-1.33f + .3325f * i, QuayTop - .055f, -.37f).Block(.325f, .06f, .22f, Rock * (1.0f + .12f * R(i, 9)), i + 40, .05f); b.Group(0, QuayTop - .07f, 0); Paving(b, -1.42f, -1.46f, 1.42f, -.44f, 5 + v); b.Group();
            b.At(-.86f, -.06f, -1.52f).Block(.62f, .14f, .16f, Rock, 71, .06f); b.At(.12f, -.06f, -1.52f).Block(.5f, .14f, .16f, Rock * .95f, 72, .06f);

            // Zwei Speicher mit dem Giebel zur See; am hohen ein Lastaufzug
            b.Group(-.86f, QuayTop - .02f, -.93f); Walls(b, s, .92f, .98f, .92f, .58f, 31); Roof(b, s, .92f, .98f, .92f, .58f, .13f); Door(b, s, 0, .03f, .5f, 0, .32f, .46f); Window(b, s, .47f, .42f, .1f, 90, .16f, .2f, false); Window(b, s, -.47f, .42f, .1f, -90, .16f, .2f); Door(b, s, 0, .03f, -.5f, 180, .28f, .44f);
            b.At(0, .7f, .495f).Box(.3f, .34f, .03f, Dark); foreach (int q in Sides) { b.At(q * .215f, .7f, .55f, q * 28).Box(.15f, .34f, .024f, paint * (1 + .06f * q)); foreach (float y in new[] { .76f, .95f }) b.At(q * .215f, y, .566f, q * 28).Box(.14f, .022f, .014f, Iron * .55f); } b.At(0, 1.045f, .5f).Box(.4f, .05f, .07f, s.Timber); b.At(0, .665f, .52f).Box(.38f, .035f, .1f, s.Timber);
            b.At(0, 0, 0).Beam(P(0, 1.24f, .3f), P(0, 1.24f, .84f), .06f, .07f, s.Timber); b.Beam(P(0, 1.02f, .5f), P(0, 1.21f, .72f), .04f, .04f, s.Timber); b.Group();
            var winch = Mover(m, -.86f, 1.34f, -.14f, Motion.Wind, .5f); winch.Limb(P(-.045f, 0, 0), P(.045f, 0, 0), .04f, .04f, DarkWood * 1.2f, 9); for (int i = 0; i < 3; i++) { float a = i * 2.094f; winch.Beam(P(0, 0, 0), P(.04f, MathF.Cos(a) * .07f, MathF.Sin(a) * .07f), .012f, .012f, Iron * .6f); }
            var cord = Mover(m, -.86f, 1.31f, -.14f, Motion.Rope, .62f); cord.Limb(P(0, 0, 0), P(0, -1, 0), .008f, .008f, Rope * .9f, 5); var sacks = Mover(m, -.86f, 1.31f, -.14f, Motion.Hoist, .62f); Sack(sacks, 0, -.27f, 0, .1f, 3); sacks.At(0, 0, 0).Limb(P(0, -.1f, 0), P(0, 0, 0), .008f, .008f, Rope, 4);
            b.Group(.12f, QuayTop - .02f, -.95f); Walls(b, s, .8f, .92f, .64f, .46f, 32); Roof(b, s, .8f, .92f, .64f, .46f, .12f); Door(b, s, -.14f, .03f, .47f, 0, .26f, .44f); Window(b, s, .2f, .27f, .465f, 0, .17f, .2f, false, true); Window(b, s, 0, .75f, .465f, 0, .13f, .14f, false); Window(b, s, .41f, .27f, -.1f, 90, .16f, .18f); Door(b, s, 0, .03f, -.47f, 180, .26f, .42f); b.Group();
            Chimney(b, s, .34f, .84f, -1.2f, .5f, .17f); m.Smoke.Add(P(.34f, 1.5f, -1.2f)); Drape(b, -.33f, .8f, s.Manner == Manner.Plain ? -.47f : -.41f, team, .5f); Weathervane(m, s, .12f, 1.42f, -.62f, 2);

            // Stockfisch auf dem Gerüst
            for (int r = 0; r < 2; r++)
            {
                float z = -1.24f + .42f * r; foreach (float x in new[] { .7f, 1.38f }) { foreach (int q in Sides) b.At(0, 0, 0).Limb(P(x, QuayTop - .02f, z + q * .13f), P(x, QuayTop + .5f, z - q * .02f), .018f, .014f, Wood * .75f, 6); b.Beam(P(x, QuayTop + .3f, z - .07f), P(x, QuayTop + .3f, z + .07f), .016f, .016f, Wood * .7f); }
                foreach (var (y, dz) in new[] { (.49f, 0f), (.31f, -.062f), (.31f, .062f) })
                {
                    b.At(0, 0, 0).Limb(P(.66f, QuayTop + y, z + dz), P(1.42f, QuayTop + y, z + dz), .011f, .009f, Wood, 5); for (int i = 0; i < 9; i++)
                    {
                        if (R(i + r * 9, (int)(y * 50 + dz * 90)) < .14f) continue; float x = .73f + .076f * i, len = .115f + .03f * R(i, r + 3); var c = new Rgb(0xC9B99A, Mat.Leather) * (.8f + .35f * R(i, r * 5 + 4)); var p = P(x, QuayTop + y - .012f, z + dz + .012f);
                        b.At(p.X, p.Y - len * .55f, p.Z, 90 + 25 * (R(i, 8) - .5f)).Blob(.011f, len * .5f, .024f, c, 0, 0, 6); b.At(0, 0, 0).Triangle(p + P(0, -.018f, 0), p + P(-.004f, .016f, -.022f), p + P(-.004f, .016f, .022f), p + P(-1, 0, 0), c * .8f); b.Triangle(p + P(0, -.018f, 0), p + P(.004f, .016f, -.022f), p + P(.004f, .016f, .022f), p + P(1, 0, 0), c * .8f);
                    }
                }
            }

            // Stege: Bohlen auf Balken und Pfählen
            void Post(float x, float z, float top, bool moor, float r = .046f) { b.At(0, 0, 0).Limb(P(x, -1.3f, z), P(x, Tide + .03f, z), r * 1.12f, r * 1.05f, Rgb.Mix(Pile, algae.As(Mat.Bark), .55f) * .7f, 8); b.Limb(P(x, Tide + .03f, z), P(x, top, z), r * 1.05f, r, Pile * (.9f + .25f * R((int)(x * 9), (int)(z * 9))), 8); if (!moor) return; b.At(x, top, z).Lathe(8, Iron * .5f, 1, 1, (r * 1.15f, -.05f), (r * 1.18f, 0), (r * .7f, .022f), (0, .03f)); for (int i = 0; i < 4; i++) b.At(x, PierTop + .05f + .02f * i, z).Lathe(8, Rope * (.8f + .06f * i), 1, 1, (r, 0), (r + .014f, .004f), (r + .014f, .016f), (r, .02f)); }
            for (int i = 0; i < 16; i++) { float z = -.27f + .117f * i; b.At(0, 0, 0).Beam(P(-1.45f - .02f * R(i, 1), PierTop - .018f, z), P(-.5f + .025f * R(i, 2), PierTop - .018f + .006f * (R(i, 3) - .5f), z), .108f, .034f, Wood * (.68f + .34f * R(i, 4))); }
            foreach (float x in new[] { -1.38f, -.97f, -.57f }) b.Beam(P(x, PierTop - .08f, -.34f), P(x, PierTop - .08f, 1.5f), .07f, .09f, DarkWood * .85f); foreach (float x in new[] { -1.4f, -.56f }) foreach (float z in new[] { -.1f, .42f, .94f, 1.43f }) { Post(x, z, PierTop - .06f, false); if (x < -1) b.Beam(P(-1.4f, -.02f, z), P(-.56f, -.02f, z), .05f, .07f, DarkWood * .75f); }
            for (int i = 0; i < 9; i++) { float x = -.42f + .118f * i; b.At(0, 0, 0).Beam(P(x, PierTop - .018f, 1.08f - .02f * R(i, 11)), P(x, PierTop - .018f + .006f * (R(i, 12) - .5f), 1.49f + .02f * R(i, 13)), .109f, .034f, Wood * (.7f + .34f * R(i, 14))); }
            foreach (float z in new[] { 1.14f, 1.43f }) { b.Beam(P(-.5f, PierTop - .08f, z), P(.6f, PierTop - .08f, z), .07f, .09f, DarkWood * .85f); foreach (float x in new[] { .02f, .54f }) Post(x, z, PierTop - .06f, false); }
            Post(-1.5f, .3f, PierTop + .2f, true, .05f); Post(-1.5f, 1.08f, PierTop + .2f, true, .05f); Post(-.94f, 1.55f, PierTop + .2f, true, .05f); Post(.12f, 1.55f, PierTop + .2f, true, .05f); Post(.62f, 1.2f, PierTop + .19f, true, .045f); Gull(b, P(-1.5f, PierTop + .23f, 1.08f), 220); Gull(b, P(.12f, PierTop + .23f, 1.55f), 35);
            // Reifen und Fender aus Tau, Leiter zum Wasser
            foreach (float x in new[] { -1.2f, -.72f, .33f }) { b.At(x, -.12f, 1.53f).Lathe(7, Rope * .6f, 1, .8f, (0, 0), (.035f, .02f), (.042f, .1f), (.03f, .2f), (0, .22f)); b.At(0, 0, 0).Limb(P(x, .08f, 1.53f), P(x, PierTop, 1.46f), .008f, .008f, Rope * .8f, 4); } foreach (float z in new[] { .52f, .7f }) b.Limb(P(-.47f, -.6f, z), P(-.47f, PierTop + .02f, z), .016f, .014f, Wood * .7f, 5); for (int i = 0; i < 4; i++) b.Limb(P(-.47f, -.3f + .11f * i, .5f), P(-.47f, -.3f + .11f * i, .72f), .011f, .011f, Wood * .75f, 5);

            // Tretradkran: Gerüst, Laufrad, Dach und Ausleger über dem Wasser
            const float Kx = -.97f, Kz = .6f; b.Group(Kx, PierTop, Kz); foreach (int q in Sides) foreach (int r in Sides) { b.Beam(P(q * .3f, -.02f, r * .27f), P(q * .27f, .92f, r * .25f), .06f, .06f, s.Timber); b.Beam(P(q * .285f, .5f, r * .25f), P(q * .27f, .9f, -r * .02f), .035f, .035f, s.Timber); }
            foreach (int q in Sides) { b.Beam(P(q * .27f, .9f, -.32f), P(q * .27f, .9f, .32f), .06f, .07f, s.Timber); b.Beam(P(q * .29f, .42f, -.28f), P(q * .29f, .42f, .28f), .04f, .05f, s.Timber); b.Beam(P(-.3f, .9f, q * .25f), P(.3f, .9f, q * .25f), .06f, .07f, s.Timber); }
            Roof(b, s, .6f, .56f, .93f, .24f, .09f); foreach (int q in Sides) { b.At(0, 0, 0).Beam(P(q * .055f, .72f, -.1f), P(q * .03f, 1.36f, 1.1f), .05f, .075f, s.Timber * 1.05f); b.Beam(P(q * .05f, .34f, .3f), P(q * .04f, 1.08f, .62f), .04f, .045f, s.Timber); } for (int i = 0; i < 4; i++) { float k = .3f + .2f * i; b.Beam(P(-.07f, .72f + .64f * k, -.1f + 1.2f * k), P(.07f, .72f + .64f * k, -.1f + 1.2f * k), .03f, .03f, s.Timber); }
            b.Limb(P(0, 1.38f, 1.08f), P(0, .98f, -.3f), .009f, .009f, Rope * .7f, 4); b.At(0, 1.39f, 1.1f).Box(.12f, .07f, .1f, paint); b.Group();
            var wheel = Mover(m, Kx, PierTop + .42f, Kz, Motion.Wind, .42f); Treadwheel(wheel, .34f, .2f); wheel.Limb(P(-.3f, 0, 0), P(.3f, 0, 0), .035f, .035f, DarkWood, 8); wheel.Limb(P(.15f, 0, 0), P(.23f, 0, 0), .052f, .052f, Rope * .85f, 9);
            var rope = Mover(m, Kx, PierTop + 1.36f, Kz + 1.1f, Motion.Rope, .95f); rope.Limb(P(0, 0, 0), P(0, -1, 0), .009f, .009f, Rope * .9f, 5); var load = Mover(m, Kx, PierTop + 1.36f, Kz + 1.1f, Motion.Hoist, .95f); load.At(0, -.29f, 0).Box(.34f, .025f, .26f, Wood * .9f); Barrel(load, -.085f, -.27f, 0, .07f, .16f); Barrel(load, .085f, -.27f, .01f, .07f, .16f); foreach (int q in Sides) foreach (int r in Sides) load.At(0, 0, 0).Limb(P(q * .16f, -.28f, r * .12f), P(0, 0, 0), .006f, .006f, Rope, 4);

            // Leuchtfeuer auf dem Kopf des Stegs
            b.Group(.42f, PierTop, 1.3f); foreach (int q in Sides) foreach (int r in Sides) { b.At(0, 0, 0).Beam(P(q * .11f, -.02f, r * .11f), P(q * .06f, .86f, r * .06f), .032f, .032f, DarkWood * 1.15f); b.Beam(P(q * .1f, .1f, r * .1f), P(-q * .08f, .45f, r * .083f), .018f, .018f, DarkWood); b.Beam(P(r * .083f, .45f, q * .08f), P(r * .07f, .8f, -q * .065f), .018f, .018f, DarkWood); b.Limb(P(q * .06f, .9f, r * .06f), P(q * .06f, 1.06f, r * .06f), .009f, .009f, Iron * .5f, 5); }
            b.At(0, .86f, 0).Box(.22f, .035f, .22f, Wood); b.At(0, .9f, 0).Lathe(8, Glow, 1, 1, (0, 0), (.045f, .01f), (.05f, .1f), (.03f, .15f), (0, .155f)); b.At(0, 1.06f, 0, 45).Cone(.13f, .008f, .11f, 4, s.Roof * .9f); b.At(0, 1.18f, 0).Blob(.014f, .02f, .014f, Brass, 0, 0, 6); b.Group();

            // Netz zum Trocknen, Fässer, Kisten, Fischkorb, Taurolle, Anker
            foreach (float z in new[] { -.27f, .24f }) b.At(0, 0, 0).Limb(P(-1.41f, PierTop - .05f, z), P(-1.41f, PierTop + .64f, z), .019f, .015f, Wood * .8f, 6); b.Limb(P(-1.41f, PierTop + .6f, -.3f), P(-1.41f, PierTop + .6f, .27f), .011f, .011f, Wood * .8f, 5);
            Netting(b, (u, w) => P(-1.41f - .1f * w * w + .015f * MathF.Sin(u * 19), PierTop + .6f - .56f * w - .05f * MathF.Sin(MathF.PI * u) * w, -.27f + .5f * u), 9, 8, .0032f, new Rgb(0x6E8074, Mat.Cloth)); for (int i = 0; i < 6; i++) b.At(-1.51f, PierTop + .03f, -.24f + .09f * i).Blob(.018f, .018f, .024f, new Rgb(0xB07A48, Mat.Bark), 0, 0, 6);
            Barrel(b, -1.3f, PierTop, 1.3f, .085f, .2f); Barrel(b, -1.12f, PierTop, 1.38f, .08f, .19f); Crate(b, -.66f, PierTop, 1.3f, .2f, 14); Crate(b, -.67f, PierTop + .185f, 1.3f, .14f, 40); Ring(b, P(-.2f, PierTop + .012f, 1.3f), .09f, .013f, Hemp, 4); Ring(b, P(-1.28f, PierTop + .012f, 1.04f), .075f, .012f, Hemp, 3);
            b.At(-.66f, PierTop, 1.03f).Lathe(11, Wicker * 1.1f, 1, .8f, (0, 0), (.08f, 0), (.11f, .09f), (.1f, .095f), (.075f, .02f)); for (int i = 0; i < 7; i++) Fish(b, P(-.66f + .1f * (R(i, 21) - .5f), PierTop + .085f + .006f * i, 1.03f + .07f * (R(i, 22) - .5f)), .12f, 360 * R(i, 23), 20 * (R(i, 24) - .5f), new Rgb(0xA9B4B8, Mat.Metal)); Anchor(b, P(.5f, QuayTop + .15f, -.42f), 1.35f, 72); Barrel(b, .62f, QuayTop, -.52f, .07f, .17f);

            // Beiboot im Becken
            var dinghy = new Lines { Length = .88f, Beam = .31f, Draft = .06f, Free = .085f, Bow = .06f, Stern = .035f, RakeBow = .07f, RakeStern = .03f, Fore = 2.2f, Aft = 3f, Taper = .8f, Round = .55f }; b.Group(.06f, Tide, .74f, 86); Dinghy(b, dinghy, paint); b.Group(); Line(b, P(.44f, Tide + .13f, .76f), P(.6f, PierTop + .1f, 1.18f), .03f, .006f, Hemp);

            // Helling mit dem Schiff, das gerade gebaut wird; es wächst Spant um Spant und Planke um Planke
            foreach (float x in new[] { .88f, 1.24f }) { b.At(0, 0, 0).Beam(P(x, QuayTop - .05f, -.36f), P(x, .07f, .5f), .07f, .08f, DarkWood); b.Beam(P(x, .07f, .5f), P(x, -.5f, 1.52f), .07f, .08f, DarkWood * .8f); foreach (float z in new[] { .1f, .52f, .92f }) Post(x, z, .09f - MathF.Max(0, z - .5f) * .55f, false, .036f); }
            for (int i = 0; i < 10; i++) { float z = -.24f + .17f * i, y = z < .5f ? QuayTop - .03f - .035f * (z + .36f) : .1f - .56f * (z - .5f); b.At(0, 0, 0).Beam(P(.74f, y + .01f, z), P(1.38f, y + .01f, z), .07f, .035f, Wood * (.62f + .3f * R(i, 31))); }
            var ship = new Lines { Length = 1.22f, Beam = .42f, Draft = .14f, Free = .17f, Bow = .13f, Stern = .1f, RakeBow = .1f, RakeStern = .05f, Fore = 2.2f, Aft = 2.6f, Taper = .8f, Round = .6f }; const float Hx = 1.06f, Hy = .32f, Hz = .2f; MeshData Stage(float from) => Mover(m, Hx, Hy, Hz, Motion.Stage, from);
            var keel = Stage(.02f); keel.Beam(P(0, -.15f, -.52f), P(0, -.15f, .5f), .05f, .05f, Oak); foreach (int q in Sides) for (int i = 0; i < 4; i++) keel.Limb(ship.At(q > 0 ? 1 : 0, i / 4f, 1), ship.At(q > 0 ? 1 : 0, (i + 1) / 4f, 1), .026f, .024f, Oak, 6); foreach (float z in new[] { -.3f, 0, .3f }) keel.Beam(P(-.2f, -.185f, z), P(.2f, -.185f, z), .06f, .05f, DarkWood);
            for (int k = 0; k < 3; k++) { var ribs = Stage(.09f + .07f * k); for (int i = k; i < 9; i += 3) { float u = .12f + .095f * i; foreach (int q in Sides) for (int j = 0; j < 4; j++) ribs.Limb(ship.At(u, j / 4f, q), ship.At(u, (j + 1) / 4f, q), .015f, .013f, Oak * 1.1f, 5); } }
            for (int j = 0; j < 6; j++) { var plank = Stage(.32f + .11f * j); float t0 = j / 6f, t1 = (j + 1) / 6f; foreach (int q in Sides) foreach (bool back in new[] { false, true }) plank.Shell(12, 1, (u, w) => ship.At(u, t0 + (t1 - t0) * w, q) + P(q * (back ? .006f : .014f) * (1 - .6f * w), 0, 0), (u, w) => (j == 5 ? paint : Pine) * (back ? .6f : 1.02f - .25f * w), (q > 0) != back); }
            foreach (int q in Sides) { b.At(0, 0, 0).Beam(P(Hx + q * .33f, QuayTop - .1f, .05f), P(Hx + q * .33f, .42f, .05f), .03f, .03f, Wood * .8f); b.Beam(P(Hx + q * .33f, QuayTop - .1f, .42f), P(Hx + q * .33f, .4f, .42f), .03f, .03f, Wood * .8f); b.Beam(P(Hx + q * .35f, .36f, -.02f), P(Hx + q * .35f, .35f, .5f), .07f, .022f, Wood); } for (int i = 0; i < 6; i++) b.Beam(P(1.34f - .04f * i, QuayTop + .02f + .026f * (i % 3), -.46f + .035f * (i / 2)), P(.72f - .03f * i, QuayTop + .02f + .026f * (i % 3), -.48f + .035f * (i / 2)), .05f, .022f, Pine * (.85f + .06f * i));

            Banner(b, -1.38f, PierTop, 1.42f, team, 1.2f); Lantern(m, -.52f, 1.02f, -.3f); b.At(0, 0, 0).Beam(P(-.52f, 1.04f, -.44f), P(-.52f, 1.04f, -.26f), .02f, .02f, Iron * .5f); Lantern(m, Kx + .33f, PierTop + .84f, Kz + .3f);
            m.Fire.Add(P(-.86f, 1.25f, -.62f)); m.Fire.Add(P(.12f, .95f, -.7f)); m.Fire.Add(P(-.97f, 1.1f, .6f)); m.Height = 1.75f; b.At(0, 0, 0);
        }
        /// <summary>Laufrad, in dem Kranknechte gehen: zwei Felgen mit Speichen, dazwischen Trittbretter. Achse entlang X.</summary>
        static void Treadwheel(MeshData b, float r, float w)
        {
            const int n = 16; V3 Q(int i, float k, float x) { float a = i * MathF.PI * 2 / n; return P(x, MathF.Cos(a) * r * k, MathF.Sin(a) * r * k); }
            b.At(0, 0, 0); for (int i = 0; i < n; i++)
            {
                foreach (int q in Sides) { b.Beam(Q(i, .93f, q * w / 2), Q(i + 1, .93f, q * w / 2), .03f, r * .14f, DarkWood * (1.05f + .1f * (i % 2))); if (i % 4 == 0) b.Beam(Q(i, .1f, q * w / 2), Q(i, .9f, q * w / 2), .026f, .04f, Wood * .9f); }
                b.Beam(Q(i, .985f, -w / 2) , Q(i, .985f, w / 2), .115f * r / .34f, .014f, Wood * (.78f + .24f * MeshData.Hash(i, 77)));
            }
        }
        /// <summary>Ruderboot mit Duchten, eingelegten Riemen und Schöpfeimer.</summary>
        static void Dinghy(MeshData b, Lines l, Rgb paint)
        {
            bool fine = !MeshData.Coarse; b.At(0, 0, 0); foreach (int s in Sides) for (int j = 0; j < 4; j++) { float t0 = j / 4f; b.Shell(fine ? 12 : 5, 1, (u, w) => l.At(u, t0 + w / 4f, s) + P(s * .007f * (1 - w), 0, 0), (u, w) => (j == 3 ? paint : Pine * .85f) * (.94f - .3f * w), s > 0); }
            Inside(b, l, -.02f, Pine * .75f, 7, .05f, .95f); Deck(b, l, -.02f, .05f, .95f, Pine * .7f); Rail(b, l, .026f, .018f, Oak * .8f); foreach (float z in new[] { -.24f, .02f, .24f }) { float x = l.Side(l.U(z), .045f, 1).X; b.At(0, .04f, z).Box(x * 1.96f, .014f, .07f, Pine); }
            foreach (int s in Sides) { b.At(0, 0, 0).Limb(P(s * .05f, .062f, -.4f), P(s * .075f, .066f, .2f), .0085f, .0085f, Shaft, 5); b.Beam(P(s * .075f, .066f, .2f), P(s * .085f, .068f, .38f), .034f, .009f, Shaft * 1.05f); } b.At(.03f, -.01f, -.12f).Cone(.028f, .036f, .05f, 8, Wood); b.At(0, 0, 0);
        }
        /// <summary>Ruhende Möwe.</summary>
        static void Gull(MeshData b, V3 at, float yaw)
        {
            var white = new Rgb(0xEDEBE4); var gray = new Rgb(0xA4ACB2); b.Group(at.X, at.Y + .035f, at.Z, yaw); b.At(0, .012f, 0, 0, -12).Blob(.028f, .029f, .062f, white, 0, 0, 9); b.At(0, .055f, .045f).Blob(.019f, .019f, .022f, white, 0, 0, 8); b.At(0, 0, 0).Limb(P(0, .052f, .062f), P(0, .046f, .092f), .006f, .002f, new Rgb(0xE8A838), 5);
            foreach (int s in Sides) { b.At(s * .022f, .02f, -.012f, s * -4, -10).Blob(.011f, .023f, .062f, gray, 0, 0, 7); b.At(0, 0, 0).Limb(P(s * .02f, .018f, -.055f), P(s * .012f, .012f, -.1f), .009f, .002f, Dark, 5); b.Limb(P(s * .011f, -.012f, .002f), P(s * .011f, -.036f, .004f), .003f, .003f, new Rgb(0xD98E48), 4); b.At(s * .015f, .06f, .055f).Blob(.003f, .003f, .003f, Dark, 0, 0, 4); } b.At(0, 0, 0).Triangle(P(0, .008f, -.05f), P(-.022f, .002f, -.09f), P(.022f, .002f, -.09f), P(0, -1, 0), white); b.Group();
        }

        /// <summary>Fischreuse: zwei Flechtzäune leiten den Schwarm in eine runde Kammer, darüber hängt der Fangkorb am Dreibein.</summary>
        static void Creel(Model m, Rgb team, int v)
        {
            var b = m.Parts[0].Mesh; float R(int i, int j) => MeshData.Hash(i + v * 43, j + 700); const float Cz = -.46f, Ring = .4f;
            void Hurdle(Func<float, V3> way, int n, int seed)
            {
                for (int i = 0; i <= n; i++) { var p = way(i / (float)n); b.At(0, 0, 0).Limb(p + P(0, -1.2f, 0), p + P(.02f * (R(i, seed) - .5f), .1f + .1f * R(i, seed + 1), 0), .023f, .017f, Pile * (1.3f + .5f * R(i, seed + 2)), 6); }
                for (int k = 0; k < 9; k++) for (int i = 0; i < n; i++)
                    {
                        V3 p = way(i / (float)n), q = way((i + 1f) / n), d = (q - p).Normalized(), o = P(d.Z, 0, -d.X) * .024f; float y = -.27f + .042f * k, side = (i + k) % 2 == 0 ? 1 : -1; if (k > 6 && R(i, seed + k) < .3f) continue;
                        b.Limb(p + o * side + P(0, y + .012f * (R(i, k + seed) - .5f), 0), q - o * side + P(0, y + .012f * (R(i + 1, k + seed) - .5f), 0), .0155f, .0135f, Wicker * (.9f + .6f * R(i, k * 3 + seed)), 5);
                    }
            }
            foreach (int s in Sides) Hurdle(t => P(s * (.93f - .8f * t), 0, .92f - 1.06f * t), 8, 10 + s * 5); Hurdle(t => { float a = .34f + t * (MathF.PI * 2 - .68f); return P(MathF.Sin(a) * Ring, 0, Cz + MathF.Cos(a) * Ring); }, 15, 40);
            // Dreibein mit Fangkorb
            var top = P(.02f, .62f, Cz); for (int i = 0; i < 3; i++) { float a = i * 2.094f + .5f; b.At(0, 0, 0).Limb(P(MathF.Sin(a) * .3f, -1.1f, Cz + MathF.Cos(a) * .3f), top + P(-MathF.Sin(a) * .04f, .07f, -MathF.Cos(a) * .04f), .021f, .014f, Pile * 1.6f, 6); } b.At(top.X, top.Y - .015f, top.Z).Lathe(8, Rope * .8f, 1, 1, (.02f, 0), (.036f, .006f), (.036f, .04f), (.02f, .046f));
            var trap = Mover(m, top.X, top.Y, top.Z, Motion.Sway, .8f); trap.Limb(P(0, 0, 0), P(0, -.2f, 0), .006f, .006f, Rope, 4); for (int i = 0; i < 4; i++) { float a = i * 1.571f; trap.Limb(P(0, -.17f, 0), P(MathF.Sin(a) * .07f, -.27f, MathF.Cos(a) * .07f), .005f, .005f, Rope, 4); } trap.At(0, -.55f, 0).Lathe(12, Wicker * .9f, 1, 1, (0, 0), (.055f, .005f), (.092f, .07f), (.1f, .16f), (.082f, .25f), (.066f, .28f), (.05f, .26f), (0, .2f)); foreach (float y in new[] { .05f, .11f, .17f, .23f, .275f }) { float r = y < .1f ? .083f : y < .2f ? .1f : y < .25f ? .088f : .069f; trap.At(0, -.55f + y, 0).Lathe(12, Wicker * 1.25f, 1, 1, (r, -.007f), (r + .011f, 0), (r, .007f)); }
            for (int i = 0; i < 10; i++) { float a = i * .628f; trap.At(0, -.55f, 0).Limb(P(MathF.Sin(a) * .06f, .01f, MathF.Cos(a) * .06f), P(MathF.Sin(a) * .103f, .13f, MathF.Cos(a) * .103f), .005f, .005f, Wicker * .7f, 4); trap.Limb(P(MathF.Sin(a) * .103f, .13f, MathF.Cos(a) * .103f), P(MathF.Sin(a) * .07f, .28f, MathF.Cos(a) * .07f), .005f, .005f, Wicker * .7f, 4); }
            // Wimpel am Eckpfahl, Schwimmer an einer Leine, eine Möwe hält Wache
            b.At(0, 0, 0).Limb(P(-.93f, 0, .92f), P(-.93f, .56f, .92f), .017f, .012f, Wood, 6); b.FlagCloth(P(-.92f, .45f, .92f), .24f, .13f, team, Rgb.Mix(team, new Rgb(0xFFFFFF), .6f)); for (int i = 0; i < 6; i++) b.At(-.72f + .29f * i, Tide + .008f, .97f + .05f * MathF.Sin(i * 1.7f)).Blob(.034f, .03f, .034f, i % 2 == 0 ? new Rgb(0xC08A50, Mat.Bark) : team.As(Mat.Planks), 0, 0, 8); for (int i = 0; i < 5; i++) Line(b, P(-.72f + .29f * i, Tide + .01f, .97f + .05f * MathF.Sin(i * 1.7f)), P(-.43f + .29f * i, Tide + .01f, .97f + .05f * MathF.Sin(i * 1.7f + 1.7f)), 0, .006f, Hemp);
            Gull(b, P(.93f, .19f, .92f), 200); m.Fire.Add(P(0, .1f, -.1f)); m.Height = .65f; b.At(0, 0, 0);
        }
    }
}
