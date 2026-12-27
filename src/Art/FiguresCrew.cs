using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Mannschaften auf Wagen, Geschützen und Schiffen, gekleidet aus derselben Kammer wie die Truppen (<see cref="Folk"/>).</summary>
    public static partial class Models
    {
        /// <summary>Einfacher Mann in Arbeitskleidung: hat = Kopfbedeckung aus der Kammer oder leer, apron = Lederschürze.</summary>
        static Folk Workman(Model m, int v, Rgb cloth, Rgb trim, string hat, Rgb felt, bool apron = false, string sleeves = "krempel", Rgb? shirt = null)
        {
            var f = new Folk(m, v).Gown(apron ? "kittelschurz" : "kittelkurz", cloth, trim, Strapped, Waxed).Legs((v % 3) switch { 0 => Umber * .8f, 1 => Lichen * .72f, _ => Undyed * .75f }, "stiefel", Strapped * (.75f + .08f * (v % 3))).Sleeves(sleeves, shirt ?? Linen * .88f); if (hat != "") f.Cap(hat, felt, trim);
            return f.Head(v % 4, hat == "bundhaube" ? "" : v % 4 == 2 ? "haar1" : "haar0", (v % 5) switch { 0 => "bart1", 1 => "bart0", 2 => "schnurrbart", 3 => "bart2", _ => "" }, v % 4 == 3 ? 4 : v * 2 % 6);
        }
        static void Aproned(Folk f, Rgb hide) { f.Flap(0, .345f, .150f, .110f, .135f, hide, hide * .7f, .005f, .016f); }

        /// <summary>Fuhrmann mit Hut, Schultertuch und Peitsche.</summary>
        static Folk Carter(Model m, Rgb team, int v)
        {
            var f = new Folk(m, v + 1).Gown("kittel", new Rgb(0x8A5A3A, Mat.Wool), Umber * .7f, Strapped).Legs(Umber * .8f, "stiefel", Strapped * .85f).Sleeves("aermel", Linen * .85f).Cowl("kragen", team, team * .75f).Cap(v == 1 ? "strohhut" : "filzhut", v == 1 ? Straw * 1.05f : Umber * .75f, team).Head(v == 0 ? 1 : v == 1 ? 3 : 2, "haar0", v == 1 ? "bart2" : "bart0", v == 1 ? 4 : v);
            f.Buckle(Brass, Strapped, 0).Pouch(98, 1.2f, Waxed).Knife(-100, Strapped * .7f); return f.Hold(true, a => { Haft(a, -.12f, .5f, .0072f, Wood); a.At(0, 0, 0).Limb(P(0, 0, .5f), P(0, -.04f, .68f), .004f, .0016f, Leather * .6f, 4); });
        }
        /// <summary>Zwei Geschützknechte: der eine mit Schürze in der Farbe des Herrn, der andere in Leinen.</summary>
        static void Crew(Model m, Rgb team, int v)
        {
            Workman(m, v + 1, team, team * .7f, v == 1 ? "lederkappe" : "bundhaube", v == 1 ? Waxed * .8f : Linen * .9f, true).Pouch(-112, 1, Strapped).Knife(100, Strapped * .7f);
            Workman(m, v + 2, Undyed * .95f, team, v == 2 ? "filzhut" : "", Umber * .7f).Cowl("kragen", team, team * .75f).Buckle(Iron * .8f, Strapped).Pouch(104, .95f, Waxed);
        }

        // ------------------------------------------------------------ Seeleute
        static readonly Rgb Tarred = new Rgb(0x5B4A3C, Mat.Wool), Seaworn = new Rgb(0x6F8794, Mat.Wool);
        static Folk Fisher(Model m, Rgb team, int v) { var f = Workman(m, v, Seaworn * .95f, team, v == 1 ? "pelzmuetze" : "strohhut", v == 1 ? Tarred : Straw, false, "krempel", Linen * .85f); Aproned(f, Strapped * .95f); return f.Cowl("kragen", team * .9f, team * .65f); }
        static void Ferrymen(Model m, Rgb team, int v)
        { Workman(m, v, team, team * .7f, "filzhut", Umber * .7f, false, "aermel", team * .95f).Cowl("kragen", Tarred, team).Buckle(Brass, Strapped).Pouch(-110, 1, Waxed); Workman(m, v + 1, Undyed, team, "strohhut", Straw).Strap(-1, .016f, Strapped).Hold(true, d => { Haft(d, -.8f, .95f, .012f, Kit.Wood); d.At(0, 0, .95f).Blob(.016f, .016f, .028f, Iron * .7f, 0, 0, 6); }); }
        /// <summary>Zwei Bogenschützen auf der Kogge.</summary>
        static void Marksmen(Model m, Rgb team, int v)
        {
            for (int i = 0; i < 2; i++)
            {
                var f = new Folk(m, v + i * 2).Gown("wams", i == 0 ? team : Undyed, Strapped, Strapped).Legs(Lichen * .72f, "stiefel", Strapped * .85f).Sleeves("wamsarm", i == 0 ? team * .95f : Undyed * .95f, Strapped).Bracers(Strapped, Strapped * .7f, right: false).Cowl("kragen", team * .8f, team * .55f).Cap(i == 0 ? "lederkappe" : "eisenhut", i == 0 ? Waxed * .8f : Iron, Strapped * .7f).Head(i == 0 ? 0 : 1, "haar0", i == 0 ? "bart1" : "bart0", v + i);
                f.Buckle(Brass, Strapped).Strap(-1, .016f, Strapped * .8f).Quiver(team); LongBow(m, f.O, .4f, new Rgb(0x8E6238, Mat.Planks)); Nocked(m, f.O, .34f);
            }
        }
        /// <summary>Brandschiffer: der eine steuert, der andere hält die Fackel.</summary>
        static void Firemen(Model m, Rgb team, int v)
        {
            Workman(m, v, Tarred, team, "lederkappe", Strapped * .7f, false, "aermel", Tarred * .95f).Cowl("kragen", team, team * .6f).Buckle(Iron * .7f, Strapped).Knife(98, Strapped * .7f);
            Workman(m, v + 1, new Rgb(0x6A5848, Mat.Wool), team, "bundhaube", Linen * .7f).Strap(1, .017f, team * .9f).Pouch(-108, 1.1f, Strapped * .8f).Hold(true, d => { Haft(d, -.12f, .34f, .0125f, DarkWood); d.At(0, 0, .37f).Blob(.034f, .034f, .055f, new Rgb(0x2A2018, Mat.Cloth), 2, .15f, 9); d.At(0, 0, .43f).Blob(.026f, .026f, .055f, new Rgb(0xFFB040, Mat.Glow), 4, .25f, 9); });
        }
        /// <summary>Büchsenmeister mit Wischer und Lunte auf der Donnerkogge.</summary>
        static void Gunners(Model m, Rgb team, int v)
        {
            Workman(m, v, team, team * .7f, "lederkappe", Waxed * .75f, true).Pouch(-110, 1.1f, Strapped).Knife(102, Strapped * .7f).Hold(true, d => { Haft(d, -.3f, .6f, .0120f, Kit.Wood); d.At(0, 0, 0).Limb(P(0, 0, .56f), P(0, 0, .67f), .040f, .037f, Linen * .7f, 10); });
            Workman(m, v + 1, Undyed * .95f, team, "bundhaube", Linen * .85f).Cowl("kragen", team, team * .7f).Buckle(Brass, Strapped).Hold(true, d => { Haft(d, -.2f, .42f, .0105f, Kit.Wood); foreach (int s in new[] { -1, 1 }) d.At(0, 0, 0).Limb(P(0, 0, .41f), P(s * .034f, 0, .5f), .0075f, .0034f, Iron * .8f, 6); for (int i = 0; i < 5; i++) { float q = i * 1.3f; d.Limb(P(MathF.Cos(q) * .014f, MathF.Sin(q) * .014f, .18f + .05f * i), P(MathF.Cos(q + 1.3f) * .014f, MathF.Sin(q + 1.3f) * .014f, .23f + .05f * i), .0055f, .0055f, Rope * .8f, 5); } d.At(0, 0, .47f).Blob(.013f, .013f, .019f, Glow, 0, 0, 7); });
        }
        /// <summary>Steuermann im Pelz und Krieger mit Schild und Speer auf dem Langschiff.</summary>
        static void Norsemen(Model m, Rgb team, int v, Rgb paint)
        {
            var fur = new Rgb(0x6E5A46, Mat.Fur); new Folk(m, v, 0).Gown("kittelkurz", team, team * .6f, Strapped).Legs(Undyed * .8f, "schuh", Strapped * .8f, wraps: Linen * .6f).Sleeves("aermel", team * .95f, team * .6f).Cape(fur, fur * .75f, 1.05f, .8f).Cowl("pelz", fur).Cap("nasalhelm", Iron).Head(1, "haar1", "bart0", 1).Buckle(Brass, Strapped).Pouch(-108, 1, Waxed).Tufts("pelz", 50, 21, fur, .024f, .0066f);
            var mail = Mailed * .9f; var f = new Folk(m, v + 1, 3).Gown("kette", mail, mail, Strapped).Legs(Umber * .8f, "schuh", Strapped * .75f, wraps: Undyed * .7f).Sleeves("kettenarm", mail).Bracers(Strapped, Strapped * .7f).Cowl("kragen", team, team * .6f).Cap("nasalhelm", Iron * .96f).Head(2, "haar1", "bart2", 3).Buckle(Brass, Strapped).Knife(-98, Strapped * .7f, 1.4f).Hold(false, a => Shield(a, 0, .04f, .03f, .16f, paint)); Lance(m, f.O, .5f, .18f);
        }
        /// <summary>Speer, der beim Wurf aus der Hand verschwindet.</summary>
        static void Lance(Model m, int o, float shaft, float head) { var b = m.Parts[0].Mesh; On(b, o + Bones.Extra); b.Group(0, .255f, 0); Haft(b, -.4f, shaft, .0115f, Kit.Wood); b.At(0, 0, 0).Limb(P(0, 0, shaft - .02f), P(0, 0, shaft + .045f), .0165f, .0250f, Iron * .9f, 7); b.Limb(P(0, 0, shaft + .045f), P(0, 0, shaft + head), .0250f, .0015f, Iron * 1.1f, 7); b.Group(); }
        /// <summary>Byzantinischer Schiffsführer im langen Rock und Seesoldat in Lamellen.</summary>
        static void Marines(Model m, Rgb team, int v, Rgb bronze)
        {
            var gold = Gilded.As(Mat.Cloth) * .9f; new Folk(m, v, 1).Gown("kittel", Linen * .95f, gold, Strapped).Legs(Undyed * .9f, "stiefel", Strapped).Sleeves("aermel", Linen * .93f, gold).Cape(team, gold, 1.05f, .85f).Cowl("kragen", team * .9f, gold).Head(1, "haar0", "bart0", 2).Buckle(Brass, Strapped).Brooch(36, .570f, .0160f, Gilded, Garnet).Pouch(-106, .9f, Waxed);
            var mail = Mailed * .85f; new Folk(m, v + 1, 2).Gown("rock", team, gold, Strapped, mail, true).Armor("lamellen", bronze, Strapped, Strapped * .8f, mail).Legs(Umber * .8f, "stiefel", Strapped * .8f).Sleeves("wamsarm", Strapped * .9f, Strapped * .7f).Bracers(bronze, Strapped).Shoulders(bronze).Cowl("kettenkragen", mail, null, 1.10f).Hood("kettenhaube", mail).Cap("spangenhelm", bronze * 1.05f, Iron).Head(0, beard: "bart1", hue: 2).Strap(1, .022f, team, .0015f);
        }
        /// <summary>Jarl am Ruder, am Bug ein Berserker im Wolfsfell mit Speer.</summary>
        static void Jarl(Model m, Rgb team, int v, Rgb black, Rgb ochre)
        {
            var bear = new Rgb(0x5E4A3A, Mat.Fur); var mail = Mailed * .9f; new Folk(m, v, 0).Gown("kette", mail, Gilded.As(Mat.Mail), Strapped).Legs(team * .85f, "schuh", Strapped * .8f, wraps: bear).Sleeves("kettenarm", mail).Bracers(Strapped, Gilded).Cape(bear, bear * .8f, 1.08f, .86f).Cowl("pelz", bear, null, 1.06f).Cap("spangenhelm", Iron, Gilded).Head(1, "haar1", "bart2", 1).Tufts("pelz", 70, 51, bear, .026f, .0068f).Flap(0, .345f, .150f, .060f, .072f, team).Brooch(34, .566f, .0170f, Gilded, Garnet).Brooch(-34, .566f, .0170f, Gilded, Garnet).Buckle(Gilded, Strapped, 0);
            var f = Wolfskin(m, team, v + 1); f.Hold(false, a => { a.Group(GripL.X, GripL.Y + .04f, GripL.Z + .03f); Targe(a, .165f, black, ochre, 1); a.Group(GripL.X, GripL.Y, GripL.Z); }); Lance(m, f.O, .52f, .22f);
        }
        static Folk Wolfskin(Model m, Rgb team, int v)
        {
            var fur = new Rgb(0x8C8478, Mat.Fur); var pale = Rgb.Mix(fur, new Rgb(0xC9A98A, Mat.Fur), .55f); var f = new Folk(m, v, 1).Gown("fellweste", Rgb.Mix(fur, Strapped.As(Mat.Fur), .35f) * .9f, pale, Strapped * .8f).Legs(Undyed * .82f, "schuh", Strapped * .75f, cut: "pluder", wraps: fur * .95f).Bare().Bracers(Strapped * .85f, fur).Cape(fur, pale, 1.06f, .80f).Cowl("pelz", fur, null, 1.04f).Head(2, "haar1", "bart2", 4);
            return f.Flap(0, .345f, .165f, .060f, .072f, team).Hoop("nacktarm", true, .497f, .0085f, .0026f, Gilded).Hoop("nacktarm", false, .497f, .0085f, .0026f, Gilded).Tufts("umhang", 70, 61, fur, .034f, .0066f, (p, n) => p.Y > .16f && n.Z < .1f).Tufts("pelz", 60, 71, fur, .030f, .0072f).Atop(b => BeastHead(b, fur, 2, true));
        }
        /// <summary>Ruderer: im Boot sitzend, halb verdeckt, darum aus den groben Fassungen der Stücke.</summary>
        static void Rower(Model m, int v, Rgb cloth, Rgb trim, bool plain)
        {
            var f = new Folk(m, v).Gown("kittelkurz", cloth, cloth * .7f, Strapped).Legs((v % 2 == 0 ? Umber : Undyed) * .8f, "schuh", Strapped * .8f).Sleeves(v % 3 == 0 ? "krempel" : "aermel", v % 3 == 0 ? Linen * .88f : cloth * .95f); if (!plain && v % 3 == 0) f.Cap("lederkappe", Waxed * .8f, Strapped * .7f); else if (v % 3 == 1) f.Cap("bundhaube", Linen * .85f); f.Head(v % 4, "haar0", v % 2 == 0 ? "bart0" : v % 3 == 0 ? "bart1" : "", v % 6);
        }
    }
}
