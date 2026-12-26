using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Bewegte Teile an Gebäuden: Windfahnen, Aushängeschilder, Kräne, Blasebalg, Übungspuppe. Bewegt werden sie in der Darstellung.</summary>
    public static partial class Models
    {
        static MeshData Mover(Model m, float x, float y, float z, Motion how, float speed = 1) { var p = new Part { Pivot = P(x, y, z), Motion = how, Speed = speed }; m.Parts.Add(p); return p.Mesh; }

        static void Moving(Model m, Kind k, Rgb team, int faction, int v)
        {
            var s = Of(faction); var b = m.Parts[0].Mesh; b.Group(); b.At(0, 0, 0); var paint = team.As(Mat.Planks); void Vane(Model m, float x, float y, float z, int form) => Weathervane(m, s, x, y, z, form);
            switch (k)
            {
                case Kind.Hall: Vane(m, 0, 2.5f, -1.38f, 0); Lantern(m, .5f, .98f, 1.95f); Lantern(m, -.5f, .98f, 1.95f); break;
                case Kind.Hut:
                    if (v % 3 == 0)
                    {
                        // Wäscheleine hinter der Hütte
                        foreach (float x in new[] { -.8f, .72f }) b.Limb(P(x, 0, -.86f), P(x, .66f, -.86f), .022f, .018f, DarkWood, 6); for (int i = 0; i < 6; i++) { float u = i / 6f, w = (i + 1) / 6f; b.Limb(P(-.8f + 1.52f * u, .64f - .2f * u * (1 - u), -.86f), P(-.8f + 1.52f * w, .64f - .2f * w * (1 - w), -.86f), .006f, .006f, Rope, 4); }
                        for (int i = 0; i < 4; i++) { float x = -.56f + i * .36f; b.FlagCloth(P(x, .6f - .03f * (i % 2), -.86f), .26f + .08f * (i % 2), .2f, i == 1 ? team : Cloth * (.94f + .04f * i), i == 1 ? team : Cloth * .98f, true); }
                    }
                    else if (v % 3 == 1)
                    {
                        // Bienenkörbe auf einer Bank
                        b.At(-.1f, .16f, -.84f).Box(.86f, .035f, .24f, Wood); foreach (float x in new[] { -.44f, .24f }) b.At(x, 0, -.84f).Box(.05f, .17f, .2f, DarkWood);
                        for (int i = 0; i < 3; i++) { b.At(-.38f + i * .28f, .195f, -.84f).Lathe(12, Straw * (.9f + .07f * i), 1, 1, (.1f, 0), (.112f, .06f), (.1f, .13f), (.066f, .19f), (0, .215f)); for (int q = 0; q < 3; q++) b.At(-.38f + i * .28f, .22f + .05f * q, -.84f).Lathe(12, Rope, 1, 1, (.1f - .012f * q * q, 0), (.117f - .012f * q * q, .008f), (.1f - .012f * q * q, .016f)); b.At(-.38f + i * .28f, .21f, -.735f).Box(.04f, .025f, .02f, Dark); }
                    }
                    else
                    {
                        // Hackklotz mit Axt und Spalterscheiten
                        b.At(.35f, 0, -.84f).Lathe(10, new Rgb(0x7A5638, Mat.Bark), 1, 1, (.12f, -.02f), (.11f, .19f), (0, .19f)); b.At(.35f, .19f, -.84f).Cone(.1f, .1f, .012f, 10, new Rgb(0xD0AA78, Mat.Planks)); b.At(0, 0, 0).Limb(P(.36f, .22f, -.84f), P(.56f, .44f, -.8f), .013f, .015f, Wood, 6); b.At(.35f, .2f, -.845f, 0, 40).Box(.035f, .1f, .07f, Iron * .8f, .7f);
                        for (int i = 0; i < 8; i++) { float a = i * 1.3f; b.At(.05f + .11f * (i % 4) - .5f, .02f + .06f * (i / 4), -.84f + .03f * MathF.Sin(a), 82 + 8 * MathF.Sin(a * 3)).Box(.2f, .055f, .07f, new Rgb(0xC09A68, Mat.Planks) * (.9f + .1f * (i % 3))); }
                    }
                    if (v % 2 == 1) Vane(m, .62f, 1.36f, -.12f, v); break;
                case Kind.Depot:
                    {
                        // Lastkran am Giebel: Haspel, Seil und schaukelnde Kiste
                        b.Beam(P(0, 1.36f, .5f), P(0, 1.36f, 1.12f), .07f, .08f, s.Timber); b.Beam(P(0, 1.06f, .74f), P(0, 1.33f, 1.0f), .05f, .05f, s.Timber); var drum = Mover(m, 0, 1.3f, 1.05f, Motion.Wind, .6f); drum.Limb(P(-.05f, 0, 0), P(.05f, 0, 0), .05f, .05f, DarkWood * 1.2f, 9); for (int i = 0; i < 4; i++) { float a = i * 1.571f; drum.Beam(P(0, 0, 0), P(.045f, MathF.Cos(a) * .085f, MathF.Sin(a) * .085f), .014f, .014f, Iron * .6f); }
                        var rope = Mover(m, 0, 1.26f, 1.05f, Motion.Rope, .42f); rope.Limb(P(0, 0, 0), P(0, -1, 0), .009f, .009f, Rope * .9f, 5);
                        var load = Mover(m, 0, 1.26f, 1.05f, Motion.Hoist, .42f); Crate(load, 0, -.32f, 0, .23f, 12); foreach (int q in new[] { -1, 1 }) { load.At(0, 0, 0).Limb(P(q * .1f, -.1f, 0), P(0, .0f, 0), .007f, .007f, Rope, 4); load.Limb(P(0, -.1f, q * .1f), P(0, 0, 0), .007f, .007f, Rope, 4); } break;
                    }
                case Kind.Barracks:
                    {
                        // Drehpuppe: Schild auf der einen, Sandsack auf der anderen Seite
                        b.Limb(P(.7f, 0, 1.08f), P(.7f, .62f, 1.08f), .034f, .028f, DarkWood, 7); foreach (int q in new[] { -1, 1 }) b.Beam(P(.7f + q * .16f, 0, 1.08f), P(.7f, .2f, 1.08f), .03f, .03f, DarkWood);
                        var arm = Mover(m, .7f, .64f, 1.08f, Motion.Quintain); arm.Beam(P(-.32f, 0, 0), P(.3f, 0, 0), .04f, .045f, Wood); arm.At(0, .02f, 0).Blob(.04f, .035f, .04f, Iron * .7f, 0, 0, 8); Shield(arm, -.3f, -.02f, .03f, .115f, paint); arm.At(0, 0, 0).Limb(P(.28f, 0, 0), P(.28f, -.12f, 0), .007f, .007f, Rope, 4); Sack(arm, .28f, -.27f, 0, .062f, 2);
                        Vane(m, -.62f, 1.76f, -1.2f, 2); break;
                    }
                case Kind.Range: Sign(m, b, -.32f, .74f, .1f, 90, team, 0); Vane(m, -.85f, 1.36f, -1.1f, 1); break;
                case Kind.Stable:
                    {
                        // Das Pferd in der mittleren Box nickt und schaut sich um
                        var hc = new Rgb(0x8A5E3E, Mat.Fur); var h = Mover(m, 0, .46f, -.1f, Motion.Nod); h.Limb(P(0, -.06f, -.02f), P(0, .17f, .17f), .1f, .068f, hc, 10); h.At(0, .185f, .175f).Blob(.056f, .058f, .062f, hc, 0, 0, 10); h.At(0, 0, 0).Limb(P(0, .18f, .18f), P(0, .08f, .345f), .056f, .038f, hc, 10); h.At(0, .075f, .35f).Blob(.041f, .036f, .036f, hc * .7f, 0, 0, 9);
                        foreach (int q in new[] { -1, 1 }) { h.At(q * .033f, .235f, .15f).Cone(.021f, .003f, .075f, 6, hc); h.At(q * .049f, .17f, .225f).Blob(.01f, .012f, .012f, Dark, 0, 0, 6); h.At(q * .02f, .08f, .382f).Blob(.007f, .007f, .006f, Dark, 0, 0, 5); } h.At(0, .135f, .268f, 0, 28).Box(.02f, .09f, .012f, Linen); for (int i = 0; i < 6; i++) h.At(0, 0, 0).Limb(P(0, .235f - .04f * i, .15f - .032f * i), P(.06f, .17f - .045f * i, .15f - .03f * i), .02f, .008f, Dark * 1.6f, 5);
                        h.At(0, 0, 0).Limb(P(-.05f, .12f, .27f), P(.05f, .12f, .27f), .012f, .012f, Leather, 5); Vane(m, 1.05f, 1.68f, -.62f, 0); break;
                    }
                case Kind.Workshop:
                    {
                        // Laufradkran und Schleifstein
                        b.Beam(P(.86f, 0, .02f), P(.86f, 1.66f, .02f), .1f, .1f, s.Timber); b.Beam(P(.86f, 1.6f, -.28f), P(.86f, 1.72f, .86f), .08f, .09f, s.Timber); b.Beam(P(.86f, 1.12f, .02f), P(.86f, 1.6f, .46f), .06f, .06f, s.Timber); foreach (int q in new[] { -1, 1 }) b.Beam(P(.86f + q * .26f, 0, .02f), P(.86f, .42f, .02f), .05f, .05f, s.Timber);
                        var wheel = Mover(m, .74f, .74f, .02f, Motion.Wind, .42f); Wheel(wheel, 0, 0, 0, .3f, .1f); var rope = Mover(m, .86f, 1.66f, .8f, Motion.Rope, .55f); rope.Limb(P(0, 0, 0), P(0, -1, 0), .009f, .009f, Rope * .9f, 5);
                        var load = Mover(m, .86f, 1.66f, .8f, Motion.Hoist, .55f); load.Limb(P(-.3f, -.15f, 0), P(.3f, -.15f, 0), .055f, .05f, new Rgb(0x7A5A40, Mat.Bark), 9); foreach (int q in new[] { -1, 1 }) { load.At(q * .305f, -.15f, 0, 90 * q, 90).Cone(.05f, .047f, .012f, 9, new Rgb(0xD8B27C, Mat.Planks)); load.At(0, 0, 0).Limb(P(q * .16f, -.09f, 0), P(0, 0, 0), .007f, .007f, Rope, 4); }
                        foreach (int q in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(-1.15f + q * .07f, 0, .28f), P(-1.15f + q * .07f, .3f, .4f), .035f, .035f, DarkWood); b.Beam(P(-1.15f + q * .07f, 0, .52f), P(-1.15f + q * .07f, .3f, .4f), .035f, .035f, DarkWood); }
                        var grind = Mover(m, -1.15f, .3f, .4f, Motion.Spin, 5); grind.At(0, 0, 0, 90, 90).Cone(.15f, .15f, .001f, 18, Rock * .95f); grind.At(-.03f, 0, 0, 0, 0); for (int i = 0; i < 18; i++) { float a = i * MathF.PI / 9, c = a + MathF.PI / 9; grind.At(0, 0, 0).Beam(P(0, MathF.Cos(a) * .13f, MathF.Sin(a) * .13f), P(0, MathF.Cos(c) * .13f, MathF.Sin(c) * .13f), .06f, .06f, Rock * (.92f + .06f * (i % 2))); } for (int i = 0; i < 6; i++) { float a = i * MathF.PI / 6; grind.Beam(P(0, MathF.Cos(a) * -.12f, MathF.Sin(a) * -.12f), P(0, MathF.Cos(a) * .12f, MathF.Sin(a) * .12f), .054f, .075f, Rock); }
                        grind.Limb(P(-.12f, 0, 0), P(.13f, 0, 0), .013f, .013f, Iron * .7f, 6); grind.Limb(P(.13f, 0, 0), P(.13f, .07f, 0), .01f, .01f, Iron * .7f, 5); grind.Limb(P(.13f, .07f, 0), P(.19f, .07f, 0), .013f, .013f, Wood, 6); break;
                    }
                case Kind.Market:
                    {
                        var bucket = Mover(m, 0, .6f, -.05f, Motion.Hoist, .2f); bucket.At(0, -.16f, 0).Lathe(10, Wood * .95f, 1, 1, (0, 0), (.042f, 0), (.055f, .085f), (.046f, .085f), (.04f, .02f)); foreach (int q in new[] { -1, 1 }) bucket.At(0, 0, 0).Limb(P(q * .05f, -.08f, 0), P(0, 0, 0), .005f, .005f, Iron * .6f, 4);
                        var rope = Mover(m, 0, .6f, -.05f, Motion.Rope, .2f); rope.Limb(P(0, 0, 0), P(0, -1, 0), .006f, .006f, Rope, 4); var crank = Mover(m, .27f, .62f, -.05f, Motion.Wind, .2f); crank.Limb(P(0, 0, 0), P(0, .1f, 0), .01f, .01f, Iron * .7f, 5); crank.Limb(P(0, .1f, 0), P(.07f, .1f, 0), .013f, .013f, Wood, 6);
                        Lantern(m, -.5f, .8f, .95f); Lantern(m, .5f, .8f, .95f);
                        // Waage am Stand
                        b.Limb(P(.92f, .42f, .58f), P(.92f, .74f, .58f), .009f, .011f, Brass, 6); var beam = Mover(m, .92f, .74f, .58f, Motion.Sway, .8f); beam.Beam(P(-.12f, 0, 0), P(.12f, 0, 0), .011f, .014f, Brass); foreach (int q in new[] { -1, 1 }) { foreach (int r in new[] { -1, 1 }) beam.Limb(P(q * .12f, 0, 0), P(q * .12f + r * .035f, -.13f, 0), .003f, .003f, Brass * .8f, 4); beam.At(q * .12f, -.145f, 0).Lathe(10, Brass, 1, 1, (0, 0), (.035f, .006f), (.045f, .018f), (.034f, .012f), (0, .008f)); } break;
                    }
                case Kind.Smithy:
                    {
                        // Blasebalg neben der Esse
                        b.Beam(P(.2f, 0, -.72f), P(.2f, .2f, -.72f), .05f, .05f, DarkWood); b.Beam(P(.2f, 0, -.42f), P(.2f, .2f, -.42f), .05f, .05f, DarkWood); b.At(.78f, .16f, .05f, 0).Box(.26f, .035f, .38f, DarkWood * 1.2f); b.At(.78f, 0, .05f).Box(.06f, .17f, .3f, DarkWood); b.At(0, 0, 0).Limb(P(.76f, .23f, -.12f), P(.7f, .27f, -.26f), .018f, .012f, Iron * .6f, 6);
                        var bag = Mover(m, .78f, .2f, -.12f, Motion.Pump); bag.Beam(P(0, .01f, 0), P(0, .13f, .34f), .22f, .028f, Wood); for (int i = 0; i < 4; i++) bag.Beam(P(0, -.004f, .03f + i * .02f), P(0, .02f + .022f * i, .31f), .19f - .012f * i, .018f, Leather * (.8f + .08f * i)); bag.Limb(P(0, .13f, .33f), P(0, .16f, .5f), .014f, .014f, Wood, 6);
                        Sign(m, b, -.79f, .82f, .5f, -90, team, 1); break;
                    }
                case Kind.Tower: Lantern(m, 0, 1.72f, .68f); break;
                case Kind.Fortress: Vane(m, 1.42f, 4.0f, -1.42f, 3); Lantern(m, .3f, 1.02f, 1.98f); Lantern(m, -.3f, 1.02f, 1.98f); break;
            }
            b.Group(); b.At(0, 0, 0);
        }
        /// <summary>Wetterfahne nach Landesart: Franken zeigen den Hahn, Wikinger den Drachen, osmanische Kuppeln tragen schon den Halbmond.</summary>
        static void Weathervane(Model m, Style s, float x, float y, float z, int form) { if (s.Manner != Manner.Ottoman) Vane(m, x, y, z, s.Manner == Manner.Frankish ? 0 : s.Manner == Manner.Stave ? 3 : form); }
        /// <summary>Wetterfahne: Hahn, Pfeil, Fisch oder Drache.</summary>
        static void Vane(Model m, float x, float y, float z, int form)
        {
            var b = m.Parts[0].Mesh; b.At(0, 0, 0).Limb(P(x, y - .22f, z), P(x, y + .12f, z), .013f, .009f, Iron * .55f, 6); b.At(x, y + .02f, z).Blob(.022f, .022f, .022f, Brass, 0, 0, 7); var d = Mover(m, x, y + .13f, z, Motion.Turn); var c = Iron * .5f; d.Beam(P(0, 0, -.17f), P(0, 0, .19f), .011f, .011f, c); d.Limb(P(0, 0, .19f), P(0, 0, .26f), .026f, .001f, c, 4);
            void Plate(params (float z, float y)[] o) { for (int i = 1; i + 1 < o.Length; i++) { V3 A = P(0, o[0].y, o[0].z), B = P(0, o[i].y, o[i].z), C = P(0, o[i + 1].y, o[i + 1].z); d.Triangle(A, B, C, P(-1, .05f, 0), Brass * .8f); d.Triangle(A, B, C, P(1, .05f, 0), Brass * .8f); } }
            Plate((-.17f, 0), (-.23f, .07f), (-.15f, .055f), (-.08f, .0f), (-.15f, -.055f), (-.23f, -.07f));
            switch (form % 4)
            {
                case 0: Plate((0, .03f), (.05f, .06f), (.075f, .13f), (.05f, .17f), (.02f, .12f), (-.05f, .1f), (-.1f, .17f), (-.12f, .09f), (-.06f, .04f)); Plate((.075f, .14f), (.105f, .135f), (.07f, .12f)); break;
                case 1: Plate((.0f, .02f), (.07f, .07f), (.0f, .13f), (-.07f, .07f)); break;
                case 2: Plate((.12f, .075f), (.05f, .115f), (-.04f, .085f), (-.04f, .065f), (.05f, .035f)); Plate((-.03f, .075f), (-.11f, .12f), (-.09f, .075f), (-.11f, .03f)); break;
                default: Plate((.02f, .03f), (.12f, .1f), (.09f, .16f), (.03f, .12f), (-.04f, .2f), (-.07f, .1f), (-.14f, .12f), (-.08f, .04f)); break;
            }
        }
        static void Lantern(Model m, float x, float y, float z)
        {
            var d = Mover(m, x, y, z, Motion.Sway); var c = Iron * .5f; d.Limb(P(0, 0, 0), P(0, -.07f, 0), .005f, .005f, c, 4); d.At(0, -.1f, 0).Cone(.045f, .006f, .035f, 6, c); d.At(0, -.17f, 0).Cone(.026f, .03f, .07f, 6, new Rgb(0xFFC86A, Mat.Glow)); d.At(0, -.18f, 0).Cone(.038f, .036f, .014f, 6, c);
            for (int i = 0; i < 6; i++) { float a = i * 1.047f; d.At(0, 0, 0).Limb(P(MathF.Cos(a) * .033f, -.17f, MathF.Sin(a) * .033f), P(MathF.Cos(a) * .036f, -.1f, MathF.Sin(a) * .036f), .004f, .004f, c, 4); }
        }
        static float Mathx(float t, float a, float b, float from, float to) => from + (to - from) * (t - a) / (b - a);
        /// <summary>Aushängeschild an einem Ausleger; yaw zeigt von der Wand weg. trade: 0 Scheibe, 1 Hammer, 2 Brezel, 3 Krug.</summary>
        static void Sign(Model m, MeshData b, float x, float y, float z, float yaw, Rgb team, int trade)
        {
            float a = yaw * MathF.PI / 180, sx = MathF.Sin(a), sz = MathF.Cos(a); b.At(0, 0, 0).Beam(P(x, y, z), P(x + sx * .3f, y, z + sz * .3f), .022f, .022f, Iron * .5f); b.Limb(P(x, y - .12f, z), P(x + sx * .2f, y, z + sz * .2f), .009f, .009f, Iron * .5f, 5);
            var d = Mover(m, x + sx * .17f, y - .01f, z + sz * .17f, Motion.Sway, .7f); foreach (int q in new[] { -1, 1 }) d.Limb(P(sx * q * .07f, 0, sz * q * .07f), P(sx * q * .07f, -.05f, sz * q * .07f), .004f, .004f, Iron * .6f, 4); d.At(0, -.21f, 0, yaw + 90).Box(.21f, .16f, .022f, team.As(Mat.Planks)); d.At(0, -.215f, 0, yaw + 90).Box(.225f, .014f, .03f, DarkWood); d.At(0, -.06f, 0, yaw + 90).Box(.225f, .014f, .03f, DarkWood);
            foreach (int q in new[] { -1, 1 }) { float nx = sz * q * .016f, nz = -sx * q * .016f; if (trade == 0) { d.At(nx, -.135f, nz, yaw + 90, 90).Cone(.055f, .055f, .006f, 14, Linen); d.At(nx * 1.4f, -.135f, nz * 1.4f, yaw + 90, 90).Cone(.03f, .03f, .006f, 12, Brass); }
                else if (trade >= 2)
                {
                    // Brezel oder Krug
                    V3 On(float u, float w) => P(nx * 1.25f + sx * u, -.13f + w, nz * 1.25f + sz * u); d.At(0, 0, 0);
                    if (trade == 2) for (int i = 0; i < 14; i++) { V3 Knot(float t) { float a = -.9f + t * 4.94f; return t < .8f ? On(MathF.Cos(a * 1.0f) * .062f, MathF.Sin(a) * .048f) : On(Mathx(t, .8f, 1, MathF.Cos(-.9f + .8f * 4.94f) * .062f, -.03f), Mathx(t, .8f, 1, MathF.Sin(-.9f + .8f * 4.94f) * .048f, -.044f)); } d.Limb(Knot(i / 14f), Knot((i + 1) / 14f), .0105f, .0105f, Loaf * 1.15f, 5); if (i == 0) d.Limb(On(MathF.Cos(-.9f) * .062f, MathF.Sin(-.9f) * .048f), On(-.02f, .012f), .0105f, .0105f, Loaf * 1.15f, 5); }
                    else { d.Beam(On(-.012f, -.045f), On(-.012f, .03f), .055f, .02f, Wood * 1.2f); d.Beam(On(-.045f, .036f), On(.021f, .036f), .02f, .02f, new Rgb(0xF6F0DC)); d.Limb(On(.018f, .02f), On(.048f, .008f), .006f, .006f, Wood * 1.1f, 4); d.Limb(On(.048f, .008f), On(.018f, -.03f), .006f, .006f, Wood * 1.1f, 4); }
                } else { d.At(nx, -.12f, nz, yaw + 90).Box(.09f, .035f, .012f, Iron); d.At(nx, -.18f, nz, yaw + 90).Box(.018f, .07f, .012f, Brass); } }
        }
    }
}
