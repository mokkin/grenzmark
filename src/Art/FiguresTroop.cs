using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Siedler, Fußvolk und Reiter in ihrer Tracht; die Stücke zieht <see cref="Folk"/> an.</summary>
    public static partial class Models
    {
        /// <summary>So viele Gesichter und Trachten gibt es je Einheit.</summary>
        public static int Looks(Kind k) => k == Kind.Settler ? 6 : k.Beast() ? 9 : 3;
        /// <summary>Bemaltes Leder oder Leinen auf Holz: Schilde, Sattelbögen, Lanzenschäfte.</summary>
        static Rgb Paint(Rgb team) => team.As(Mat.Leather);

        static void Settler(Model m, Rgb team, int v)
        {
            var f = new Folk(m, v); var linen = Linen * .92f; var shoe = Strapped * .9f;
            switch (v % 6)
            {
                case 0: // Knecht mit Bundhaube, die Gugel zurückgeschlagen
                    f.Gown("kittelkurz", Umber * 1.1f, Umber * .8f).Legs(Undyed * .8f, "schuh", shoe, wraps: Linen * .72f).Sleeves("krempel", linen).Cowl("kragen", team, team * .8f).Cast(team * .92f).Cap("bundhaube", linen).Head(0, beard: "bart1", hue: 0).Buckle(Brass, Strapped).Pouch(118, 1.05f, Waxed).Knife(-100, Strapped * .7f); break;
                case 1: // Handwerker mit Lederschürze und Filzhut
                    f.Gown("kittelschurz", team, team * .75f, Strapped, Waxed * 1.05f).Legs(Lichen * .72f, "stiefel", shoe).Sleeves("krempel", linen * .96f).Cap("filzhut", Umber * .75f).Head(1, "haar0", "bart0", 3).Pouch(-112, 1.1f, Strapped); break;
                case 2: // Bäuerin mit Kopftuch und Leinenschürze
                    f.Gown("kleid", team * .95f, team * .72f, Strapped, linen).Legs(linen, "schuh", shoe).Sleeves("aermel", linen).Cap("kopftuch", Linen).Head(5).Pouch(104, .95f, Waxed); break;
                case 3: // Feldarbeiter unter dem Strohhut
                    f.Gown("kittel", Linen * .84f, Undyed * .8f).Legs(Umber * .8f, "schuh", shoe, wraps: Undyed * .72f).Sleeves("krempel", Linen * .84f).Cowl("kragen", team, team * .78f).Cap("strohhut", Straw * 1.1f, team).Head(3, "haar0", "bart2", 4).Buckle(Iron, Strapped).Pouch(110, 1, Waxed * .9f); break;
                case 4: // Fuhrmann mit langem Haar
                    f.Gown("kittelkurz", team, Undyed).Legs(Umber * .7f, "stiefel", shoe * .85f).Sleeves("aermel", team * .96f, Undyed).Head(2, "haar1", "bart0", 5).Buckle(Brass, Strapped).Strap(-1, .017f, Waxed).Pouch(96, 1.45f, Waxed).Knife(-92, Strapped * .7f); break;
                default: // Magd mit Zopf und Schultertuch
                    f.Gown("kleid", Woad * 1.1f, Woad * .7f, Strapped, linen * .95f).Legs(linen, "schuh", shoe).Sleeves("krempel", linen).Cowl("kragen", team, team * .8f).Head(5, "zopf", hue: 1).Pouch(-106, .95f, Strapped); break;
            }
        }
        static void Spearman(Model m, Rgb team, int v)
        {
            var f = new Folk(m, v + 1).Gown("wams", team, Strapped, Strapped); f.Legs(v == 1 ? Umber * .8f : Lichen * .7f, "schuh", Strapped * .85f, wraps: Undyed * .7f).Sleeves("wamsarm", team * .95f, Strapped).Cap("lederkappe", Waxed * .82f, v == 1 ? Iron * .8f : Strapped * .7f);
            f.Head((v + 1) % 4, "haar0", v == 0 ? "" : v == 1 ? "bart0" : "bart1", v + 1).Buckle(Brass, Strapped).Strap(1, .016f, Strapped * .85f).Knife(100, Strapped * .7f, 1.25f).Pouch(140, .9f, Waxed);
            f.Hold(false, a => Shield(a, 0, .05f, .035f, .165f, Paint(team))).Hold(true, a => Pike(a, -.52f, .62f, team, true), .58f);
        }
        static void Swordsman(Model m, Rgb team, int v)
        {
            var mail = Mailed * .92f; var f = new Folk(m, v).Gown("rock", team, team * .7f, Strapped, mail).Legs(mail * .9f, "stiefel", Strapped * .7f).Sleeves("kettenarm", mail, null, Strapped * .85f).Cuffs(Strapped * .8f).Hood("kettenhaube", mail, Strapped * .8f).Cap("nasalhelm", Iron).Head(v == 0 ? 0 : v == 1 ? 2 : 1, beard: v == 1 ? "bart0" : v == 2 ? "schnurrbart" : "", hue: v);
            f.Stripe(0, .562f, 0, .385f, .0165f, Linen).Stripe(-33, .492f, 33, .492f, .0165f, Linen).Buckle(Brass, Strapped).Scabbard(Strapped * .6f, Brass).Hold(false, a => KiteShield(a, Paint(team), v), 1, .94f).Hold(true, Blade, .72f, .90f);
        }
        static void Archer(Model m, Rgb team, int v)
        {
            var f = new Folk(m, v + 2).Gown("kittelkurz", team * .92f, Strapped).Legs(v == 1 ? Umber * .8f : Lichen * .72f, "stiefel", Strapped * .9f).Sleeves("aermel", Linen * .85f).Bracers(Strapped, Strapped * .7f, right: false).Cowl("kragen", team * .68f, Strapped);
            if (v == 1) f.Cast(team * .62f).Head(1, "haar2", "bart1", 3); else f.Hood("kapuze", team * .66f, team * .5f).Head(v == 0 ? 0 : 2, beard: v == 0 ? "" : "bart0", hue: v == 0 ? 1 : 0);
            f.Buckle(Brass, Strapped).Strap(-1, .017f, Strapped * .8f).Quiver(team).Pouch(104, .9f, Waxed).Knife(-104, Strapped * .7f, 1.15f); LongBow(m, f.O, .34f, Wood); Nocked(m, f.O, .4f);
        }
        static void Monk(Model m, Rgb team, int v)
        {
            var robe = (v == 0 ? new Rgb(0x6E5440, Mat.Wool) : v == 1 ? new Rgb(0xC9BC9E, Mat.Wool) : new Rgb(0x59534B, Mat.Wool)); var f = new Folk(m, v).Gown("robe", robe, robe * .72f, Rope * .95f).Legs(robe, "schuh", Strapped * .8f).Sleeves("aermelweit", robe, robe * .72f).Cowl("kragen", team, team * .75f);
            if (v == 1) f.Hood("kapuze", team * .9f, team * .65f).Head(0); else f.Cast(team * .9f).Head(v == 0 ? 2 : 3, v == 0 ? "tonsur" : "haarkranz", v == 0 ? "" : "bart2", v == 0 ? 0 : 4);
            // Strickgürtel mit Knoten, Umhängetasche mit Kräutern, Fläschchen
            f.Stripe(16, .350f, 19, .150f, .0085f, Rope, .0025f, .006f).Stripe(24, .350f, 30, .215f, .0085f, Rope * .92f, .0025f, .006f).Strap(-1, .015f, Strapped).Pouch(98, 1.5f, Waxed * .9f);
            f.At(Bones.Hips, b => { var g = f.Touch(98, .33f, out _); for (int i = 0; i < 4; i++) b.At(g.X + .012f + .004f * (i % 2), .336f + .004f * (i % 2), g.Z - .018f + .011f * i, i * 60, 25).Blob(.008f, .020f, .005f, new Rgb(0x6E8F48, Mat.Grass), i, .1f, 6); });
            f.Hold(true, a =>
            {   // Wanderstab mit Vortragekreuz
                Haft(a, -.5f, .53f, .0125f, Wood * .95f); Wrap(a, -.06f, .07f, .0135f, Strapped, 6); a.At(0, 0, .53f, 0, 90).Lathe(10, Brass, 1, 1, (.008f, -.022f), (.0185f, -.018f), (.0185f, -.004f), (.011f, .004f), (0, .008f)); a.At(0, 0, 0).Beam(P(0, 0, .535f), P(0, 0, .70f), .0165f, .0085f, Brass * 1.05f); a.Beam(P(0, -.050f, .633f), P(0, .050f, .633f), .0085f, .0165f, Brass * 1.05f);
                foreach (var e in new[] { P(0, 0, .705f), P(0, -.055f, .633f), P(0, .055f, .633f) }) a.At(e.X, e.Y, e.Z).Blob(.0065f, .0125f, .0125f, Brass * 1.1f, 0, 0, 8); a.At(0, 0, .633f).Blob(.0085f, .0125f, .0125f, new Rgb(0xA32A30, Mat.Metal), 0, 0, 8);
            });
        }
        static void Thresher(Model m, Rgb team, int v)
        {
            var wool = v == 0 ? Undyed : v == 1 ? Umber * 1.15f : Lichen * 1.1f; var f = new Folk(m, v + 1).Gown("kittelkurz", wool, wool * .75f, team).Legs(Umber * .75f, "schuh", Strapped * .9f, wraps: Linen * .68f).Sleeves("krempel", Linen * .85f).Cowl("kragen", team, team * .78f);
            if (v == 0) f.Cap("strohhut", Straw, team).Head(1, "haar0", "bart1", 0); else if (v == 1) f.Cast(team * .9f).Cap("bundhaube", Linen * .9f).Head(2, beard: "bart0", hue: 3); else f.Cap("filzhut", Umber * .7f).Head(3, "haar1", "bart0", 4);
            f.Strap(-1, .022f, team * .9f).Pouch(100, 1.1f, Waxed).Knife(-98, Strapped * .7f);
            f.Hold(true, a => { Haft(a, -.34f, .5f, .0175f, Wood); Wrap(a, -.24f, -.12f, .019f, Leather, 5); Wrap(a, -.05f, .06f, .019f, Leather, 5); a.At(0, 0, .5f).Blob(.026f, .026f, .03f, Iron * .8f, 0, 0, 8); }, .74f);
            var b = m.Parts[0].Mesh; On(b, f.O + Bones.Extra); b.Group(0, .255f, 0); for (int i = 0; i < 4; i++) b.At(0, 0, 0).Limb(P(0, 0, .012f + .022f * i), P(0, .002f, .026f + .022f * i), .009f, .009f, Iron * (i % 2 == 0 ? .8f : 1), 6); b.Limb(P(0, 0, .1f), P(0, 0, .4f), .022f, .027f, DarkWood * 1.1f, 9); foreach (float z in new[] { .13f, .25f, .37f }) b.Limb(P(0, 0, z), P(0, 0, z + .018f), .030f, .030f, Iron * .8f, 9); for (int i = 0; i < 6; i++) { float q = i * 1.047f; b.Limb(P(MathF.Cos(q) * .022f, MathF.Sin(q) * .022f, .31f), P(MathF.Cos(q) * .046f, MathF.Sin(q) * .046f, .315f), .008f, .001f, Iron, 4); } b.Group();
        }
        static void Hammerer(Model m, Rgb team, int v)
        {
            var mail = Mailed * .72f; var steel = Iron * .86f; var f = new Folk(m, v).Gown("rock", team, team * .7f, Strapped, mail, true).Armor("brustpanzer", steel, steel * .75f, Strapped * .8f, mail).Legs(mail, "schuh", Strapped * .6f).Greaves(steel).Sleeves("kettenarm", mail, null, Strapped * .6f).Shoulders(steel * 1.04f).Bracers(steel, Brass).Cuffs(steel * .9f);
            f.Cowl("kettenkragen", mail, null, 1.12f).Hood("kettenhaube", mail).Cap(v == 1 ? "spangenhelm" : "nasalhelm", steel, v == 1 ? Brass : (Rgb?)null).Head(v == 0 ? 2 : v == 1 ? 1 : 3, beard: "bart2", hue: v == 0 ? 3 : v == 1 ? 0 : 4).Buckle(Brass, Strapped, 0);
            f.Hold(true, a => { Haft(a, -.36f, .49f, .0145f, DarkWood * 1.1f); Wrap(a, -.27f, -.12f, .0165f, Leather, 6); Wrap(a, -.06f, .07f, .0165f, Leather, 6); a.At(0, -.100f, .465f).Lathe(12, Iron * .78f, 1, 1.06f, (0, 0), (.0315f, .0006f), (.0360f, .0050f), (.0360f, .0240f), (.0285f, .0330f), (.0270f, .0640f), (.0300f, .0760f), (.0300f, .1240f), (.0255f, .1300f), (0, .1310f)); a.At(0, 0, 0).Tube(Iron * .86f, 8, (P(0, .028f, .465f), .0190f, .0190f), (P(0, .070f, .461f), .0130f, .0130f), (P(0, .108f, .450f), .0062f, .0062f), (P(0, .132f, .440f), .0006f, .0006f)); foreach (int s in new[] { -1, 1 }) a.Beam(P(s * .02f, 0, .44f), P(s * .02f, 0, .3f), .012f, .006f, Iron * .6f); a.Limb(P(0, 0, .49f), P(0, 0, .56f), .014f, .002f, Iron, 6); a.At(0, 0, 0); }, .84f, .94f);
        }
        static void Harpooner(Model m, Rgb team, int v)
        {
            var sea = new Rgb(0x55707C, Mat.Wool); var hide = new Rgb(0x4A5A5E, Mat.Leather); var f = new Folk(m, v + 1).Gown("kittelkurz", sea, sea * .7f, team).Legs(Undyed * .7f, "stiefel", Strapped * .7f).Sleeves("aermel", sea * .95f, sea * .7f).Cowl("kragen", hide, team);
            if (v == 1) f.Cast(hide).Head(1, "haar1", "bart0", 1); else f.Hood("kapuze", hide, hide * .75f).Head(v == 0 ? 2 : 3, beard: v == 0 ? "bart1" : "bart2", hue: v == 0 ? 2 : 4);
            f.Strap(-1, .024f, team).Buckle(Bone, Strapped, 0).Knife(100, Strapped * .7f, 1.2f);
            // Aufgeschossenes Tau an der Hüfte, zwei Ersatzharpunen auf dem Rücken
            var hip = f.Touch(-86, .30f, out _); f.At(Bones.Hips, b => { for (int k = 0; k < 3; k++) for (int i = 0; i < 10; i++) { float a = i * .6283f, c = a + .6283f, r = .036f + .004f * k; V3 At(float q) => P(hip.X - .009f - .005f * k, .288f + MathF.Cos(q) * r * 1.25f, hip.Z + MathF.Sin(q) * r); b.Limb(At(a), At(c), .0048f, .0048f, Rope * (.85f + .1f * k), 5); } });
            f.At(Bones.Chest, b => { for (int i = 0; i < 2; i++) { V3 p = P(-.062f + i * .066f, .24f, -.083f), q = P(-.034f + i * .064f, .86f, -.118f), d = (q - p).Normalized(); b.Limb(p, q, .0092f, .0085f, Wood, 6); b.Limb(q, q + d * .095f, .0165f, .0015f, Iron, 5); } b.At(0, .405f, -.085f).Box(.12f, .030f, .016f, Strapped, .95f); });
            f.Hold(false, a => Shield(a, 0, .04f, .03f, .12f, Paint(team))); var b2 = m.Parts[0].Mesh; On(b2, f.O + Bones.Extra); b2.Group(0, .255f, 0); Haft(b2, -.4f, .5f, .0115f, Wood); Wrap(b2, -.05f, .06f, .013f, Rope, 6); b2.Limb(P(0, 0, .5f), P(0, 0, .72f), .022f, .002f, Iron * 1.1f, 6); foreach (int s in new[] { -1, 1 }) b2.Limb(P(0, 0, .6f), P(0, s * .05f, .5f), .0095f, .002f, Iron, 5); b2.Group();
        }
        static void Stalker(Model m, Rgb team, int v)
        {
            var moss = new Rgb(0x5E6E40, Mat.Wool); var f = new Folk(m, v).Gown("kittelkurz", moss * 1.1f, moss * .7f, Strapped).Legs(Umber * .7f, "stiefel", Strapped * .8f).Sleeves("aermel", moss * .9f).Bracers(Strapped, Strapped * .7f).Cape(moss * .72f, moss * .5f, 1.06f, .78f).Cowl("kragen", moss * .8f, team, 1.05f).Hood("kapuze", moss * .8f, team * .8f).Head(v == 0 ? 0 : v == 1 ? 1 : 2, beard: v == 1 ? "bart0" : v == 2 ? "bart1" : "", hue: v).Strap(-1, .020f, team).Buckle(Brass, Strapped).Pouch(104, 1, Waxed);
            // Laub und Zweige am Umhang
            var b = m.Parts[0].Mesh; int o = f.O; b.Group(); b.Fitted = true; b.Weigh = p => p.Y > .43f ? (o + Bones.Chest, o + Bones.Cape, Step(.52f, .43f, p.Y)) : (o + Bones.Cape, o + Bones.Cape2, Step(.43f, .2f, p.Y)); var cut = Stock("umhang");
            for (int i = 0; i < 30; i++) { int k = (int)(MeshData.Hash(i, 1 + v) * cut.Pos.Length); V3 q = cut.Pos[k], n = cut.Nor[k]; if (n.Z > -.1f || q.Y < .2f) continue; q.Y = q.Y < .5f ? .5f - (.5f - q.Y) * .78f : q.Y; b.At(q.X * 1.06f + n.X * .006f, q.Y, .012f + (q.Z - .012f) * 1.06f + n.Z * .006f, i * 40, 60).Blob(.015f, .006f, .023f, new Rgb(i % 3 == 0 ? 0x8E8A46 : 0x5F7F40, Mat.Grass), i, .15f, 6); }
            b.Fitted = false; b.Weigh = null; CrossbowIn(m, o, team);
        }
        static void Crossbowman(Model m, Rgb team, int v)
        {
            var mail = Mailed * .9f; var f = new Folk(m, v + 2).Gown("wams", team, Strapped, Strapped).Legs(v == 1 ? Umber * .75f : mail, "stiefel", Strapped * .75f).Sleeves("wamsarm", team * .95f, Strapped, Strapped * .8f).Cowl("kettenkragen", mail).Hood("kettenhaube", mail, Strapped * .8f).Cap("eisenhut", Iron).Head(v == 0 ? 1 : v == 1 ? 0 : 2, beard: v == 0 ? "bart0" : v == 1 ? "" : "schnurrbart", hue: v + 1);
            f.Buckle(Brass, Strapped).Strap(1, .017f, Strapped * .8f).Quiver(team, true).Pouch(-116, 1, Waxed); var paint = Paint(team);
            // Setzschild auf dem Rücken
            f.At(Bones.Chest, b => { b.Group(0, 0, .055f, 0, .82f); for (int i = 0; i < 5; i++) { float x = (i - 2) * .058f, dz = -.016f * MathF.Abs(i - 2), d2 = -.016f * MathF.Max(0, MathF.Abs(i - 2) - 1); b.At(x, .23f + .012f * MathF.Abs(i - 2), -.190f - dz).Box(.0572f, .46f - .03f * MathF.Abs(i - 2), .018f, i == 2 ? Linen.As(Mat.Leather) : paint); foreach (float y in new[] { .275f, .625f }) { float s = MathF.Sign(i - 2); V3 e0 = P(x - .029f, y, -.2015f - (i < 2 ? dz : i > 2 ? (dz + d2) / 2 : dz)), e1 = P(x + .029f, y, -.2015f - (i > 2 ? dz : i < 2 ? (dz + d2) / 2 : dz)); b.At(0, 0, 0).Beam(e0, e1, .0060f, .0170f, Iron * .7f); if (i != 2) b.At(x, y, -.2050f - dz).Blob(.0050f, .0050f, .0030f, Iron * .55f, 0, 0, 6); } } b.At(0, .45f, -.204f).Blob(.026f, .026f, .013f, Brass, 1, 0, 10); });
            CrossbowIn(m, f.O, team);
        }

        // ------------------------------------------------------------ Berittene
        static void Outrider(Model m, Rgb team, int v)
        {
            var f = new Folk(m, v).Gown("kittelkurz", team, Strapped).Legs(Umber * .8f, "stiefel", Strapped * .85f).Sleeves("aermel", Linen * .88f).Bracers(Strapped, Strapped * .7f).Cowl("kragen", team * .8f, team * .6f).Cap("filzhut", Umber * .8f).Head(v == 0 ? 0 : v == 1 ? 1 : 2, "haar0", v == 1 ? "bart1" : v == 2 ? "schnurrbart" : "", v);
            f.At(Bones.Head, b => { for (int i = 0; i < 2; i++) b.At(0, 0, 0).Blade(P(.050f, .712f, .004f), P(.070f, .770f - .012f * i, -.040f), P(.072f + .01f * i, .800f - .02f * i, -.115f), P(.3f, 1, 0), .003f, .0085f, P(.5f, .6f, 0), i == 0 ? Linen : team); }).Buckle(Brass, Strapped).Strap(-1, .017f, Strapped).Pouch(130, 1.15f, Waxed).Knife(-104, Strapped * .7f, 1.25f);
            f.Hold(true, a => { Haft(a, -.5f, .78f, .0115f, Wood); a.At(0, 0, .8f).Blob(.018f, .018f, .024f, Brass, 0, 0, 8); a.Group(GripR.X, GripR.Y, GripR.Z); FlagOn(a, .6f, .4f, .26f, team); }); Steed(m, v == 0 ? Coat.Dun(v) : v == 1 ? Coat.Chestnut(v) : Coat.Bay(v), new Tack { Team = team, Leather = Strapped, Metal = Brass, Saddle = Strapped * 1.25f, Pommel = Strapped, Blanket = team * .9f, BlanketHem = Linen, Bags = true, Roll = true, RollCloth = Umber * 1.2f }, v);
        }
        static void Knight(Model m, Rgb team, int v)
        {
            var mail = Mailed * .92f; var f = new Folk(m, v + 1).Gown("rock", team, team * .7f, Strapped, mail).Legs(mail * .9f, "stiefel", Strapped * .7f).Sleeves("kettenarm", mail, null, Strapped * .85f).Cuffs(Strapped * .8f).Cape(team * .82f, Linen * .85f, 1.05f, .74f).Cowl("kettenkragen", mail).Hood("kettenhaube", mail).Cap("nasalhelm", Iron).Head(v == 0 ? 2 : v == 1 ? 1 : 0, beard: v == 1 ? "bart0" : v == 0 ? "schnurrbart" : "", hue: v);
            f.Atop(b => Crest(b, .925f, team)).Buckle(Brass, Strapped).Scabbard(Strapped * .6f, Brass, .3f).Hold(false, a => Shield(a, 0, .05f, .035f, .155f, Paint(team)));
            f.Hold(true, a => { Haft(a, -.5f, .92f, .0135f, Wood); Wrap(a, -.06f, .07f, .015f, Leather, 6); Point(a, .92f, .24f, .027f, Iron * 1.12f); a.Group(GripR.X, GripR.Y, GripR.Z); FlagOn(a, .74f, .24f, .13f, team); }); Steed(m, v == 0 ? Coat.Bay(0) : v == 1 ? Coat.DarkBay(1) : Coat.Black(1), new Tack { Team = team, Leather = Strapped * .8f, Metal = Brass, Trim = Brass, Saddle = Strapped, Pommel = Paint(team), Blanket = team, BlanketHem = Linen, War = true, Straps = true, Pendants = true, Face = Iron }, v);
        }
        static void SteppeArcher(Model m, Rgb team, int v)
        {
            var fur = new Rgb(0x75553C, Mat.Fur); var f = new Folk(m, v, 2).Gown("kaftan", team, fur * .9f, Strapped).Legs(Umber * .7f, "stiefel", Strapped * .8f, cut: "pluder").Sleeves("aermel", new Rgb(0xC9B48C, Mat.Cloth), Strapped).Bracers(Strapped, Strapped * .7f, right: false).Cap("pelzmuetze", team * .95f, fur).Head(v == 0 ? 2 : v == 1 ? 1 : 0, "haar0", v == 1 ? "bart1" : "schnurrbart", 2);
            f.Buckle(Brass, Strapped).Strap(1, .017f, Strapped * .8f).Quiver(team, true).Pouch(-100, 1, Waxed); LongBow(m, f.O, .28f, DarkWood * 1.25f); Nocked(m, f.O, .36f); Steed(m, v == 0 ? Coat.Dun(0) : v == 1 ? Coat.Grey(1) : Coat.Chestnut(0), new Tack { Team = team, Leather = Strapped * .9f, Metal = Brass, Saddle = Strapped * 1.1f, Pommel = Paint(team), Blanket = new Rgb(0xD8C7A0, Mat.Wool), BlanketHem = team, Straps = true, Roll = true, RollCloth = fur, Loose = true }, v);
        }
        static void Cataphract(Model m, Rgb team, int v)
        {
            var gold = new Rgb(0xC79A48, Mat.Metal); var mail = Mailed * .8f; var f = new Folk(m, v + 1, 1).Gown("rock", team, gold.As(Mat.Cloth), Strapped, mail, true).Armor("lamellen", gold * .95f, Strapped, Strapped * .8f, mail).Legs(mail, "schuh", Strapped * .6f).Greaves(gold * .9f).Sleeves("kettenarm", mail, null, Strapped * .7f).Shoulders(gold).Bracers(gold * .95f, team).Cape(Linen * .92f, team, 1.16f, .74f);
            f.Cowl("kettenkragen", mail, null, 1.10f).Hood("kettenhaube", mail).Cap("spangenhelm", Iron * 1.02f, gold).Head(v == 0 ? 1 : v == 1 ? 2 : 0, beard: v == 2 ? "bart1" : "bart0", hue: v == 1 ? 0 : 2).Atop(b => Crest(b, .925f, team)).Strap(1, .024f, team, .0015f).Hold(false, a => Shield(a, 0, .05f, .035f, .16f, Paint(team)));
            f.Hold(true, a => { Haft(a, -.12f, .36f, .017f, Wood); Wrap(a, -.06f, .07f, .019f, Leather, 6); a.At(0, 0, .4f).Blob(.056f, .056f, .062f, Iron * .95f, 2, 0, 11); for (int i = 0; i < 8; i++) { float q = i * .785f; a.At(0, 0, 0).Beam(P(MathF.Cos(q) * .03f, MathF.Sin(q) * .03f, .35f), P(MathF.Cos(q) * .075f, MathF.Sin(q) * .075f, .4f), .012f, .03f, gold); a.Limb(P(MathF.Cos(q) * .05f, MathF.Sin(q) * .05f, .4f), P(MathF.Cos(q) * .1f, MathF.Sin(q) * .1f, .405f), .013f, .002f, Iron * 1.1f, 5); } a.At(0, 0, -.13f).Blob(.024f, .024f, .02f, Brass, 0, 0, 8); }, .74f);
            Steed(m, v == 1 ? Coat.Palomino(1) : Coat.Grey(v), new Tack { Team = team, Leather = Strapped * .7f, Metal = gold, Trim = gold, Saddle = Strapped * .8f, Pommel = Paint(team), War = true, Scales = gold * .9f, Face = gold * .95f, Crest = gold * .85f }, v);
        }
        static void Lancer(Model m, Rgb team, int v)
        {
            var mail = Mailed * .95f; var steel = Iron * 1.02f; var f = new Folk(m, v).Gown("rock", team, team * .7f, Strapped, mail).Legs(mail, "schuh", steel * .8f).Greaves(steel).Sleeves("kettenarm", mail, null, steel * .75f).Shoulders(steel).Bracers(steel, Brass).Cuffs(steel * .9f).Cowl("kettenkragen", mail, null, 1.04f).Cap("topfhelm", steel, Brass);
            f.Stripe(0, .562f, 0, .385f, .0165f, Linen).Stripe(-33, .492f, 33, .492f, .0165f, Linen).Buckle(Brass, Strapped).Scabbard(Strapped * .6f, Brass, .3f).Hold(false, a => KiteShield(a, Paint(team), 3 - v), 1, .92f);
            // Federbusch
            f.At(Bones.Head, b => { b.At(0, .752f, .020f).Lathe(8, Brass * .9f, 1, 1, (.012f, 0), (.014f, .008f), (.006f, .018f), (0, .02f)); b.At(0, 0, 0); for (int q = 0; q < 5; q++) for (int i = 0; i < 7; i++) { float t = i / 7f, t2 = (i + 1) / 7f, s = (q - 2) * .5f; V3 A(float k) => P(s * .034f * MathF.Sin(k * 2.2f) + s * .012f, .766f + (.075f - .012f * MathF.Abs(s)) * MathF.Sin(k * 2.5f), .018f - .135f * k * (1 - .12f * MathF.Abs(s))); b.Limb(A(t), A(t2), .0155f * MathF.Sin(.5f + 2.3f * t), .0155f * MathF.Sin(.5f + 2.3f * t2), (q % 2 == 0 ? team : Linen).As(Mat.Hair) * (.9f + .15f * (q % 2)), 5); } });
            f.Hold(true, a => { a.At(0, 0, 0).Limb(P(0, 0, -.5f), P(0, 0, .06f), .018f, .023f, Paint(team), 9); a.At(0, 0, .055f, 0, 90).Lathe(13, Iron, 1, 1, (.024f, 0), (.066f, .012f), (.059f, .03f), (.021f, .1f)); for (int i = 0; i < 9; i++) { float t = i / 9f, t2 = (i + 1) / 9f; a.At(0, 0, 0).Limb(P(0, 0, .1f + 1.05f * t), P(0, 0, .1f + 1.05f * t2), .021f - .009f * t, .021f - .009f * t2, i % 2 == 0 ? Paint(team) : Linen.As(Mat.Leather), 9); } Point(a, 1.15f, .2f, .024f, Iron * 1.12f); a.Group(GripR.X, GripR.Y, GripR.Z); FlagOn(a, .92f, .34f, .18f, team); });
            Steed(m, v == 0 ? Coat.Black(0) : v == 1 ? Coat.Grey(1) : Coat.DarkBay(0), new Tack { Team = team, Leather = Strapped * .7f, Metal = Brass, Trim = Brass, Saddle = Strapped * .8f, Pommel = Paint(team), War = true, Dress = team, DressHem = Linen, DressSign = Linen, Face = steel, Crest = steel }, v);
        }
    }
}
