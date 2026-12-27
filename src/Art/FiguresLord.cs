using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Burgherr in der Tracht seines Volkes und der Heerführer der Angreifer.</summary>
    public static partial class Models
    {
        /// <summary>Spielart des Heerführers; die davor gehören je Volk einem Burgherrn.</summary>
        public const int Warlord = 9;
        /// <summary>So weit hinter der rechten Hand fasst die linke das Heft.</summary>
        public const float HiltFore = -.084f;
        static readonly Rgb Ermine = new Rgb(0xF4EEE0, Mat.Fur), Sable = new Rgb(0x43332A, Mat.Fur), Tail = new Rgb(0x2A2320, Mat.Fur), Garnet = new Rgb(0xC4212F, Mat.Metal), Sapphire = new Rgb(0x2C62C8, Mat.Metal), Emerald = new Rgb(0x27985A, Mat.Metal), Pearl = new Rgb(0xF6F0E4, Mat.Metal), Black = new Rgb(0x4A4F56, Mat.Metal);
        static Rgb Jewel(int i) => (i % 3) switch { 0 => Garnet, 1 => Sapphire, _ => Emerald };

        static void Lord(Model m, Rgb team, int v)
        {
            if (v == Warlord) { Dread(m, team); return; }
            var folk = (Faction)(v % 9); var gold = Gilded.As(Mat.Cloth) * .92f; var mail = Mailed * .94f; var grey = new Rgb(0x8C8880, Mat.Fur); var bear = new Rgb(0x6A4C36, Mat.Fur); var shoe = Strapped * .7f; Folk f; var b = m.Parts[0].Mesh;
            switch (folk)
            {
                case Faction.Boehmen: // Bügelkrone mit Lilien, Hermelin über dem langen Gewand
                    f = new Folk(m, 0, 0).Gown("robe", team, gold, gold).Legs(Umber, "schuh", shoe).Sleeves("aermel", Linen * .9f, gold).Over("aermelweit", team * .97f, Ermine, .003f).Cape(team * .84f, Ermine, 1.10f, 1.02f).Cowl("pelz", Ermine, null, 1.06f).Head(1, "haar1", "bart0", 0).Ermined();
                    Sown(f, 3, .165f, .055f, gold); Chain(f, Gilded, Garnet); f.At(Bones.Head, q => Diadem(q, Brow(), 4, true, true)); Girdle(f); break;
                case Faction.Sachsen: // Herzogshut, knielanger Rock mit goldener Borte
                    f = new Folk(m, 1, 3).Gown("kittel", team, gold, gold).Legs(new Rgb(0x8A2F2C, Mat.Wool), "stiefel", shoe).Sleeves("aermel", team * .96f, gold).Cape(Velvet.As(Mat.Wool) * .95f, Ermine, 1.08f, .98f).Cowl("pelz", Ermine, null, 1.05f).Head(2, "haar2", "bart0", 1).Ermined();
                    Chain(f, Gilded, Sapphire); f.At(Bones.Head, DukeHat); Girdle(f).Scabbard(Strapped * .7f, Gilded).Stripe(0, .345f, 0, .135f, .020f, gold, .0012f, .0014f); break;
                case Faction.Mongolen: // Zobelmütze mit goldenen Spangen und Rossschweif, Seidenkaftan mit Pelzkante
                    f = new Folk(m, 2, 2).Gown("kaftan", team, Sable, gold).Legs(Umber * .8f, "stiefel", shoe, team * .8f, "pluder").Sleeves("aermel", new Rgb(0x8E3A34, Mat.Cloth), gold).Over("krempel", team * .97f, Sable, .005f).Cape(team * .8f, Sable, 1.08f, .92f).Cowl("pelz", Sable, null, 1.05f).Cap("pelzmuetze", team, Sable).Head(2, "haar0", "schnurrbart", 2);
                    f.Tufts("pelz", 60, 21, Sable, .020f, .0055f).Staves(); foreach (int s in new[] { -1, 1 }) f.At(Bones.Head, q => { V3 c = P(s * .0185f, .6325f, .0835f); q.Limb(c, c + P(s * .0035f, -.032f, .002f), .0026f, .0008f, Tresses[2], 5); }); f.At(Bones.Head, q => q.Limb(P(0, .611f, .0830f), P(0, .578f, .0850f), .0062f, .0012f, Tresses[2], 6)); Sown(f, 2, .15f, .070f, gold); Girdle(f).Curved(new Rgb(0x6A2624, Mat.Leather), Gilded, false); break;
                case Faction.Normannen: // Kettenhemd, Waffenrock, gekrönter Nasalhelm
                    f = new Folk(m, 3, 1).Gown("rock", team, gold, Strapped, mail).Legs(mail * .92f, "stiefel", shoe).Sleeves("kettenarm", mail, null, Strapped * .8f).Cuffs(Strapped * .75f).Cape(team * .82f, Ermine, 1.10f, .98f).Cowl("pelz", Ermine, null, 1.08f).Hood("kettenhaube", mail, gold).Cap("nasalhelm", Iron * 1.06f).Head(1, beard: "schnurrbart", hue: 3).Ermined();
                    Chain(f, Gilded, Sapphire); f.At(Bones.Head, q => Diadem(q, Brow(.6920f, .0478f, .0668f, .0155f), 0, false, false)); Leopard(f); f.Buckle(Gilded, Strapped).Scabbard(Strapped * .7f, Gilded); break;
                case Faction.Byzantiner: // Kaiser mit Loros, Perlgehängen und Bügelkrone
                    f = new Folk(m, 4, 1).Gown("robe", team, gold, gold).Legs(Velvet.As(Mat.Wool), "schuh", Velvet.As(Mat.Leather)).Sleeves("aermel", new Rgb(0x6A2350, Mat.Cloth), gold).Over("aermelweit", team * .97f, gold, .003f).Cape(new Rgb(0x6A2350, Mat.Cloth), gold, 1.10f, 1.04f).Cowl("kragen", gold, Garnet.As(Mat.Cloth), 1.05f).Head(1, "haar1", "bart2", 4);
                    Loros(f, gold); f.At(Bones.Head, Imperial); break;
                case Faction.Schotten: // offene Krone, roter Bart, gewürfeltes Plaid über der Schulter
                    f = new Folk(m, 5, 0).Gown("kittel", new Rgb(0xB49A5E, Mat.Cloth), gold, Strapped).Legs(Lichen * .7f, "schuh", shoe, wraps: grey * .9f).Sleeves("aermel", new Rgb(0xB49A5E, Mat.Cloth) * .97f, gold).Bracers(Strapped, Strapped * .7f).Cape(team * .72f, team * .45f, 1.08f, .96f).Cowl("pelz", grey, null, 1.04f).Head(2, "haar1", "bart2", 3);
                    Plaid(f, team); f.Tufts("pelz", 90, 31, grey, .026f, .0062f).Tufts("wickel", 50, 41, grey * .9f, .016f, .0040f).Brooch(-38, .560f, .0205f, Gilded, Emerald).Buckle(Gilded, Strapped).Pouch(0, .95f, grey * .8f).Scabbard(Strapped * .7f, Gilded); f.At(Bones.Head, q => Diadem(q, Brow(), 2, false, false)); break;
                case Faction.Franken: // Lilienkrone, Lilien auf Rock und Mantel
                    f = new Folk(m, 6, 0).Gown("robe", team, Ermine, gold).Legs(Umber, "schuh", shoe).Sleeves("aermel", Linen * .92f, gold).Over("aermelweit", team * .97f, Ermine, .003f).Cape(team * .9f, Ermine, 1.10f, 1.02f).Cowl("pelz", Ermine, null, 1.06f).Head(0, "haar1", "", 5).Ermined();
                    Fleurs(f); Chain(f, Gilded, Sapphire); f.At(Bones.Head, q => Diadem(q, Brow(), 8, false, false)); Girdle(f); break;
                case Faction.Wikinger: // Brillenhelm mit Gold, geflochtener Bart, Bärenfell
                    f = new Folk(m, 7, 3).Gown("kette", mail, Gilded.As(Mat.Mail), Strapped).Legs(team * .9f, "schuh", shoe, cut: "pluder", wraps: bear).Sleeves("kettenarm", mail, null, null).Bracers(Strapped, Gilded).Cape(bear, bear * .8f, 1.14f, .96f).Cowl("pelz", bear, null, 1.12f).Cap("spangenhelm", Iron * 1.04f, Gilded).Head(1, "haar1", "bart2", 1);
                    f.Tufts("pelz", 130, 51, bear, .032f, .0074f).Tufts("umhang", 110, 53, bear, .034f, .0068f, (p, n) => p.Y > .1f && n.Z < .1f).Flap(0, .345f, .120f, .066f, .078f, team, gold).Flap(180, .345f, .120f, .085f, .095f, team * .9f, gold); Goggles(f); foreach (int s in new[] { -1, 1 }) f.Braid(P(s * .0125f, .585f, .0890f), 6, .0085f, Tresses[1], Gilded); f.Brooch(34, .566f, .0185f, Gilded, Garnet).Brooch(-34, .566f, .0185f, Gilded, Garnet); Girdle(f).Knife(96, Strapped * .65f, 1.5f); break;
                default: // Osmanen: gewundener Turban mit Reiherbusch, pelzverbrämter Kaftan
                    f = new Folk(m, 8, 1).Gown("kaftan", team, Sable, gold).Legs(new Rgb(0xD0AA4A, Mat.Cloth), "stiefel", new Rgb(0xB8924A, Mat.Leather), cut: "pluder").Sleeves("aermel", new Rgb(0xD0AA4A, Mat.Cloth), Gilded.As(Mat.Cloth)).Over("aermelweit", team * .97f, Sable, .004f).Cape(team * .86f, Sable, 1.08f, 1.02f).Cowl("pelz", Sable, null, 1.04f).Cap("turban", Felt).Head(1, "", "bart0", 2);
                    f.Tufts("pelz", 60, 21, Sable, .018f, .0055f); Sown(f, 3, .13f, .060f, gold); for (int i = 0; i < 6; i++) { float y = .400f + .024f * i, w = 27 - 1.4f * i; f.Stripe(-w, y, w, y, .0058f, Gilded, .0008f, .0022f); var p = f.Touch(0, y, out var n); f.Stud(p, n, q => q.At(0, 0, .0032f).Blob(.0046f, .0046f, .0042f, i % 2 == 0 ? Garnet : Gilded * 1.1f, 0, 0, 8)); } f.At(Bones.Head, Aigrette); Girdle(f).Curved(new Rgb(0x5A2624, Mat.Leather), Gilded, false); break;
            }
            f.Hold(true, folk == Faction.Osmanen || folk == Faction.Mongolen ? a => Kilij(a, folk == Faction.Osmanen) : folk == Faction.Wikinger ? DaneAxe : (Action<MeshData>)(a => Claymore(a, folk)), .84f);
        }

        // ------------------------------------------------------------ Schmuck auf dem Gewand
        /// <summary>Gürtel aus vergoldeten Gliedern mit Steinen, vorn hängt das Ende herab.</summary>
        static Folk Girdle(Folk f)
        {
            for (int i = 0; i < 16; i++) { var p = f.Touch(i * 22.5f, .352f, out var n); f.Stud(p, n, q => { q.At(0, -.0085f, .0012f).Box(.0205f, .0170f, .0034f, Gilded, .94f); q.At(0, 0, .0052f).Blob(.0040f, .0048f, .0024f, Jewel(i), 0, 0, 7); }); }
            f.Stripe(7, .345f, 11, .225f, .0125f, Strapped * .7f, .0018f, .0024f); for (int i = 0; i < 4; i++) { var p = f.Touch(8.2f + .7f * i, .325f - .024f * i, out var n); f.Stud(p, n, q => q.At(0, 0, .0048f).Blob(.0036f, .0036f, .0020f, Gilded, 0, 0, 6)); } var e = f.Touch(11, .222f, out var k); return f.Stud(e, k, q => q.At(0, -.003f, .004f).Blob(.0080f, .0105f, .0034f, Gilded * 1.05f, 0, 0, 9));
        }
        /// <summary>Goldene Amtskette mit Kleinod über Kragen und Brust.</summary>
        static void Chain(Folk f, Rgb c, Rgb gem)
        {
            for (int i = 0; i <= 16; i++) { float d = (i - 8) * 8.6f, y = .478f + .098f * MathF.Pow(MathF.Abs(d) / 69, 1.7f); var p = f.Touch(d, y, out var n); f.Stud(p, n, q => { if (i % 2 == 0) { q.At(0, 0, .0022f, 0, 90).Lathe(10, c, 1, 1, (.0034f, -.0010f), (.0082f, 0), (.0082f, .0022f), (.0034f, .0030f)); q.At(0, 0, .0040f).Blob(.0034f, .0034f, .0022f, i % 4 == 0 ? gem : Pearl, 0, 0, 7); } else q.At(0, 0, .0020f).Blob(.0088f, .0036f, .0026f, c * .92f, 0, 0, 8); }); }
            var m = f.Touch(0, .458f, out var k); f.Stud(m, k, q => { q.At(0, 0, .0030f, 0, 90).Lathe(18, c * 1.04f, 1, 1, (0, 0), (.0165f, .0006f), (.0165f, .0040f), (.0125f, .0056f), (0, .0058f)); q.At(0, 0, .0092f).Blob(.0070f, .0078f, .0036f, gem, 0, 0, 10); for (int i = 0; i < 8; i++) { float a = i * .7854f; q.At(MathF.Cos(a) * .0138f, MathF.Sin(a) * .0138f, .0082f).Blob(.0024f, .0024f, .0022f, Pearl, 0, 0, 6); } });
        }
        /// <summary>Goldene Rauten, in Reihen auf Rock und Schoß gestickt.</summary>
        static void Sown(Folk f, int rows, float y0, float step, Rgb c)
        { if (MeshData.Coarse) return; for (int r = 0; r < rows; r++) for (int i = 0; i < 14; i++) { float d = (i + r % 2 * .5f) * 25.7f + 12.9f; if (MathF.Abs(d - 180) < 40) continue; var p = f.Touch(d, y0 + step * r, out var n); f.Stud(p, n, q => { for (int k = 0; k < 4; k++) { float a = k * 1.5708f; q.At(0, 0, .0004f).Limb(P(0, 0, 0), P(MathF.Sin(a) * .0082f, MathF.Cos(a) * .0110f, 0), .0026f, .0006f, c, 4); } }); } }
        /// <summary>Goldene Lilien auf Gewand und Mantel.</summary>
        static void Fleurs(Folk f)
        {
            if (MeshData.Coarse) return; void Fleur(MeshData q) { q.At(0, .004f, .0006f).Blob(.0030f, .0095f, .0012f, Gilded, 0, 0, 7); foreach (int k in new[] { -1, 1 }) { q.At(0, 0, .0008f).Limb(P(0, -.003f, 0), P(k * .0070f, .0050f, 0), .0018f, .0024f, Gilded, 4); q.Limb(P(k * .0070f, .0050f, 0), P(k * .0098f, -.0005f, 0), .0024f, .0010f, Gilded, 4); } q.At(0, 0, .0010f).Beam(P(-.0052f, -.0040f, 0), P(.0052f, -.0040f, 0), .0024f, .0020f, Gilded); q.Limb(P(0, -.0050f, 0), P(0, -.0125f, 0), .0026f, .0010f, Gilded, 4); }
            for (int r = 0; r < 6; r++) for (int i = 0; i < 9; i++) { float d = (i + r % 2 * .5f) * 40; if (MathF.Abs(d - 180) < 50) continue; var p = f.Touch(d, .025f + .055f * r, out var n); f.Stud(p, n, Fleur); }
            for (int r = 0; r < 7; r++) for (int i = 0; i < 5; i++) { float x = (i - 2 + r % 2 * .5f) * .046f; if (MathF.Abs(x) > .075f + .012f * (6 - r)) continue; var p = f.Back(x, .045f + .066f * r, out var n); if (p.Z > -.03f) continue; f.Stud(p, n, Fleur); }
        }
        /// <summary>Schreitender Löwe auf der Brust, in Gold.</summary>
        static void Leopard(Folk f)
        {
            var c = Gilded; V3 S(float x, float y) { var p = f.Touch(x * 620, .452f + y, out var n); return p + n * .0014f; } void L(float x0, float y0, float x1, float y1, float r0, float r1) { var p = S(x0, y0); var q = S(x1, y1); f.At(Bones.Chest, b => b.Limb(p, q, r0, r1, c, 5)); }
            L(-.022f, .004f, .012f, .008f, .0062f, .0070f); L(.012f, .010f, .022f, .020f, .0068f, .0072f); L(.022f, .020f, .029f, .017f, .0050f, .0030f); L(.014f, .004f, .026f, -.004f, .0036f, .0024f); L(.010f, .002f, .012f, -.017f, .0036f, .0022f); L(-.018f, .002f, -.012f, -.017f, .0040f, .0022f); L(-.022f, .002f, -.028f, -.017f, .0040f, .0022f); L(-.026f, .007f, -.036f, .017f, .0024f, .0020f); L(-.036f, .017f, -.028f, .028f, .0020f, .0030f);
        }
        /// <summary>Loros: goldene, mit Steinen besetzte Bahn über Schulter und Brust, dazu der Kragen mit Perlen.</summary>
        static void Loros(Folk f, Rgb gold)
        {
            void Set(V3 p, V3 n, int i, float s) => f.Stud(p, n, q => { q.At(0, 0, .0012f).Blob(.0056f * s, .0064f * s, .0028f, Jewel(i), 0, 0, 8); for (int k = 0; k < 4; k++) { float a = k * 1.5708f + .7854f; q.At(MathF.Cos(a) * .0092f * s, MathF.Sin(a) * .0098f * s, .0010f).Blob(.0022f, .0022f, .0018f, Pearl, 0, 0, 5); } });
            f.Stripe(0, .555f, 0, -.030f, .0400f, gold, .0016f, .0022f); foreach (int s in new[] { -1, 1 }) f.Stripe(s * 11, .545f, s * 9, -.028f, .0034f, Garnet.As(Mat.Cloth), .0040f, .0012f); for (int i = 0; i < 13; i++) foreach (int s in new[] { -1, 1 }) { var p = f.Touch(s * 4.6f, .530f - .042f * i, out var n); Set(p + n * .0036f, n, i + (s > 0 ? 1 : 0), .82f); }
            f.Strap(1, .034f, gold, .0022f, .600f, .372f); for (int i = 0; i < 9; i++) { float a = 62 - 18 * i, y = .486f + .114f * MathF.Cos((a - 90) * MathF.PI / 180); if (MathF.Abs(a) < 14) continue; var p = f.Touch(a, y, out var n); Set(p + n * .0048f, n, i, .9f); }
            for (int i = 0; i < 20; i++) { var p = f.Touch(i * 18, .562f, out var n); Set(p, n, i, .95f); } Girdle(f);
        }
        /// <summary>Plaid: vier Falten schräg über die Schulter, mit hellen und roten Fäden gewürfelt.</summary>
        static void Plaid(Folk f, Rgb team)
        { for (int i = 0; i < 4; i++) { float d = (i - 1.5f) * .021f; f.Strap(-1, .0245f, team * (.66f + .08f * (i % 2)), .0022f + .0016f * i, .592f + d * .35f, .372f + d); f.Strap(-1, .0032f, i % 2 == 0 ? Linen * .85f : Garnet.As(Mat.Cloth) * .8f, .0052f + .0016f * i, .592f + d * .35f, .372f + d); } }
        /// <summary>Vergoldete Brille am Helm, wie sie die Fürsten im Norden trugen.</summary>
        static void Goggles(Folk f) => f.At(Bones.Head, b =>
        {
            foreach (int s in new[] { -1, 1 }) { const int n = 14; V3 A(int i) { float a = i * MathF.PI * 2 / n, x = s * (.0178f + MathF.Cos(a) * .0142f), y = .6655f + MathF.Sin(a) * .0112f; return P(x, y, .0862f - 5.5f * x * x); } for (int i = 0; i < n; i++) b.At(0, 0, 0).Limb(A(i), A(i + 1), .0030f, .0030f, Gilded, 6); for (int i = 0; i < 6; i++) { float x = s * (.004f + .0062f * i); b.Limb(P(x, .6815f + .0022f * i, .0885f - 5.5f * x * x), P(x + s * .0062f, .6837f + .0022f * i, .0885f - 5.5f * (x + s * .0062f) * (x + s * .0062f)), .0036f - .0003f * i, .0033f - .0003f * i, Gilded * (i % 2 == 0 ? 1.05f : .85f), 6); } }
            b.Limb(P(0, .694f, .0870f), P(0, .640f, .0935f), .0042f, .0058f, Gilded, 7);
        });

        // ------------------------------------------------------------ Kronen, Hüte, Turban
        /// <summary>Linie rund um den Schädel: Winkel (0 vorn), Höhe über dem unteren Rand, Abstand nach außen; vorn etwas höher.</summary>
        static Func<float, float, float, V3> Brow(float y = .6965f, float rx = .0505f, float rz = .0605f, float z = .0190f) => (a, h, o) => { float d = MathF.Cos(a) * (rz + o); return P(MathF.Sin(a) * (rx + o), y + h + .15f * d, z + d); };
        /// <summary>Reif auf dieser Linie, w hoch und t dick; inner schließt ihn auch innen.</summary>
        static void Rimmed(MeshData b, Func<float, float, float, V3> R, float h, float w, float t, Rgb c, float o = 0, bool inner = false)
        { const int N = 36; var p = new V3[N]; var n = new V3[N]; for (int i = 0; i < N; i++) { float a = i * MathF.PI * 2 / N; p[i] = R(a, h, o); n[i] = (R(a, h, o + .01f) - p[i]).Normalized(); } b.At(0, 0, 0).Band(p, n, w, t, c, true); if (!inner) return; for (int i = 0; i < N; i++) n[i] = n[i] * -1; b.Band(p, n, w, .0004f, c * .7f, true); }
        /// <summary>Wulst auf dieser Linie, etwa ein Pelzrand.</summary>
        static void Roll(MeshData b, Func<float, float, float, V3> R, float h, float o, float r, float high, Rgb c) => b.At(0, 0, 0).Shell(32, 8, (u, v) => { float a = u * MathF.PI * 2, w = v * MathF.PI * 2; return R(a, h + MathF.Sin(w) * r * high, o + MathF.Cos(w) * r); }, (u, v) => c * (.92f + .12f * MeshData.Hash((int)(u * 32 + .5f) % 32, (int)(v * 8 + .5f) % 8)));
        static void Orbed(MeshData b, V3 at, float h, Rgb c) { b.At(at.X, at.Y + .004f, at.Z).Blob(.0072f, .0068f, .0072f, c, 0, 0, 9); b.At(0, 0, 0).Beam(at + P(0, .008f, 0), at + P(0, h, 0), .0048f, .0044f, c); b.Beam(at + P(-h * .30f, h * .68f, 0), at + P(h * .30f, h * .68f, 0), .0044f, .0048f, c); }
        /// <summary>Krone: lilies = Zahl der Lilien (0 nur Zacken, 2 Kugelzacken), dazu Steine; closed mit Bügeln und Kreuz, cap mit rotem Futter.</summary>
        static void Diadem(MeshData b, Func<float, float, float, V3> R, int lilies, bool closed, bool cap)
        {
            Rimmed(b, R, .0092f, .0184f, .0020f, Gilded, 0, true); Rimmed(b, R, .0012f, .0032f, .0040f, Gilded * 1.06f); Rimmed(b, R, .0176f, .0032f, .0040f, Gilded * 1.06f);
            for (int i = 0; i < 12; i++) { float a = i * .5236f; var g = R(a, .0094f, .0026f); b.At(g.X, g.Y, g.Z, a * 57.3f).Blob(.0048f, .0056f, .0030f, Jewel(i), 0, 0, 8); var d = R(a + .2618f, .0094f, .0024f); foreach (float h in new[] { -.0032f, .0032f }) b.At(d.X, d.Y + h, d.Z).Blob(.0024f, .0024f, .0024f, Pearl, 0, 0, 6); }
            int n = lilies == 0 || lilies == 2 ? 8 : lilies; for (int i = 0; i < n; i++)
            {
                float a = i * MathF.PI * 2 / n; if (lilies == 0) { b.At(0, 0, 0).Limb(R(a, .017f, .0006f), R(a, .034f, .0030f), .0068f, .0010f, Gilded, 6); continue; }
                if (lilies == 2) { b.At(0, 0, 0).Limb(R(a, .016f, .0006f), R(a, .043f, .0042f), .0088f, .0020f, Gilded, 7); var t = R(a, .047f, .0048f); b.At(t.X, t.Y, t.Z).Blob(.0046f, .0046f, .0046f, Gilded * 1.08f, 0, 0, 9); continue; }
                Lily(b, a, h => R(a, h, .0010f + h * .10f), .0175f, lilies == 4 ? 1.25f : i % 2 == 0 ? 1.08f : .74f); if (lilies == 4) { float q = a + .7854f; b.At(0, 0, 0).Limb(R(q, .017f, .0006f), R(q, .030f, .0022f), .0062f, .0012f, Gilded, 6); var p = R(q, .0325f, .0024f); b.At(p.X, p.Y, p.Z).Blob(.0036f, .0036f, .0036f, Pearl, 0, 0, 8); }
            }
            V3 mid = (R(0, .016f, 0) + R(MathF.PI, .016f, 0)) * .5f; if (cap) b.At(mid.X, mid.Y - .002f, mid.Z).Blob(.0470f, .0400f, .0565f, Velvet, 2, .02f, 18); if (!closed) return;
            for (int k = 0; k < 2; k++) for (int i = 0; i < 12; i++) { V3 e = R(k == 0 ? MathF.PI / 2 : 0, .016f, -.0005f), g = R(k == 0 ? -MathF.PI / 2 : MathF.PI, .016f, -.0005f), c = (e + g) * .5f; V3 A(float q) { float w = q * MathF.PI / 12; return c + (e - c) * MathF.Cos(w) + P(0, .0465f * MathF.Sin(w), 0); } b.At(0, 0, 0).Beam(A(i), A(i + 1), .0076f, .0036f, Gilded); if (i % 2 == 1) { var p = A(i + .5f); b.At(p.X, p.Y + .0024f, p.Z).Blob(.0026f, .0026f, .0026f, Pearl, 0, 0, 6); } }
            Orbed(b, mid + P(0, .0465f, 0), .036f, Gilded);
        }
        /// <summary>Wappenlilie auf dem Reif: at gibt die Mitte in Höhe h, a die Richtung nach außen.</summary>
        static void Lily(MeshData b, float a, Func<float, V3> at, float h0, float s)
        {
            var side = P(MathF.Cos(a), 0, -MathF.Sin(a)); float yaw = a * 57.3f; b.At(0, 0, 0).Limb(at(h0), at(h0 + .0125f * s), .0052f * s, .0042f * s, Gilded, 7); var m = at(h0 + .0235f * s); b.At(m.X, m.Y, m.Z, yaw).Blob(.0056f * s, .0148f * s, .0034f, Gilded * 1.05f, 0, 0, 10); var k = at(h0 + .0100f * s); b.At(k.X, k.Y, k.Z, yaw).Box(.0172f * s, .0036f * s, .0072f, Gilded * 1.08f);
            foreach (int q in new[] { -1, 1 }) { V3 u = at(h0 + .0110f * s), w = at(h0 + .0230f * s) + side * (q * .0098f * s), e = at(h0 + .0160f * s) + side * (q * .0150f * s); b.At(0, 0, 0).Limb(u, w, .0030f * s, .0040f * s, Gilded, 7); b.Limb(w, e, .0040f * s, .0020f * s, Gilded, 7); }
        }
        /// <summary>Herzogshut: Hermelinrand, roter Samt, zwei goldene Bügel mit Reichsapfel.</summary>
        static void DukeHat(MeshData b)
        {
            var R = Brow(.7020f, .0505f, .0605f); b.At(0, .7205f, .0190f).Blob(.0500f, .0440f, .0590f, Velvet, 3, .03f, 20); Roll(b, R, .004f, .0030f, .0098f, 1.25f, Ermine); for (int i = 0; i < 13; i++) { float a = i * .4833f; b.At(0, 0, 0).Limb(R(a, .009f, .0128f), R(a, -.004f, .0132f), .0026f, .0007f, Tail, 5); }
            V3 mid = (R(0, .012f, 0) + R(MathF.PI, .012f, 0)) * .5f; for (int k = 0; k < 2; k++) for (int i = 0; i < 12; i++) { V3 e = R(k == 0 ? MathF.PI / 2 : 0, .012f, .0030f), g = R(k == 0 ? -MathF.PI / 2 : MathF.PI, .012f, .0030f), c = (e + g) * .5f; V3 A(float q) { float w = q * MathF.PI / 12; return c + (e - c) * MathF.Cos(w) + P(0, .0510f * MathF.Sin(w), 0); } b.At(0, 0, 0).Beam(A(i), A(i + 1), .0080f, .0036f, Gilded); if (i % 2 == 0) { var p = A(i + .5f); b.At(p.X, p.Y + .0022f, p.Z).Blob(.0026f, .0026f, .0026f, Pearl, 0, 0, 6); } } Orbed(b, mid + P(0, .0505f, 0), .034f, Gilded);
        }
        /// <summary>Rossschweif auf der Zobelmütze.</summary>
        static void HordeHat(MeshData b)
        {
            b.At(0, .797f, .0178f).Lathe(10, Gilded, 1, 1, (.0095f, 0), (.0118f, .006f), (.0050f, .013f), (.0034f, .038f), (0, .042f)); var hair = Garnet.As(Mat.Hair) * .8f; for (int i = 0; i < 16; i++) { float a = i * .3927f, q = MeshData.Hash(i, 8); V3 k = P(MathF.Sin(a) * .0085f, .836f + .004f * q, .0158f + MathF.Cos(a) * .0085f), e = k + P(MathF.Sin(a) * .010f, -.040f - .014f * q, -.018f); b.At(0, 0, 0).Limb(P(0, .829f, .0178f), k, .0030f, .0040f, hair, 5); b.Limb(k, e, .0040f, .0030f, hair * (.8f + .3f * q), 5); b.Limb(e, e + P(0, -.030f, -.004f), .0030f, .0006f, hair * (.75f + .3f * q), 5); }
        }
        /// <summary>Kaiserkrone mit geschlossener Haube, Kreuz und Perlgehängen an den Schläfen.</summary>
        static void Imperial(MeshData b)
        {
            var R = Brow(); V3 mid = (R(0, .02f, 0) + R(MathF.PI, .02f, 0)) * .5f; b.At(mid.X, mid.Y - .003f, mid.Z).Blob(.0498f, .0460f, .0598f, Gilded * .95f, 0, 0, 22); Rimmed(b, R, .0110f, .0220f, .0022f, Gilded); foreach (float h in new[] { .0014f, .0206f }) Rimmed(b, R, h, .0036f, .0042f, Gilded * 1.08f);
            for (int i = 0; i < 14; i++) { float a = i * .4488f; var g = R(a, .0110f, .0028f); b.At(g.X, g.Y, g.Z, a * 57.3f).Blob(.0052f, .0064f, .0030f, Jewel(i), 0, 0, 8); foreach (float h in new[] { .0014f, .0110f, .0206f }) { var p = R(a + .2244f, h, .0040f); b.At(p.X, p.Y, p.Z).Blob(.0026f, .0026f, .0026f, Pearl, 0, 0, 6); } }
            for (int k = 0; k < 4; k++) for (int i = 0; i < 6; i++) { float a = k * 1.5708f, w = .30f + i * .22f, c = MathF.Cos(w); b.At(MathF.Sin(a) * .0505f * c, mid.Y - .003f + .0470f * MathF.Sin(w), mid.Z + MathF.Cos(a) * .0605f * c).Blob(.0030f, .0030f, .0030f, Pearl, 0, 0, 6); } Orbed(b, mid + P(0, .0425f, 0), .036f, Gilded);
            foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 3; k++) { var h = R(s * (1.35f + .22f * k), -.003f, .0030f); for (int i = 0; i < 7 - k % 2; i++) b.At(h.X + s * .0004f * i, h.Y - .0078f * i, h.Z).Blob(.0030f, .0034f, .0030f, i == 6 - k % 2 ? Garnet : Pearl, 0, 0, 7); }
        }
        /// <summary>Roter Kern, Agraffe und Reiherbusch am Turban.</summary>
        static void Aigrette(MeshData b)
        {
            b.At(0, .754f, .0200f).Blob(.0330f, .0260f, .0400f, Garnet.As(Mat.Cloth), 0, 0, 16); b.At(0, .7280f, .1020f, 0, 78).Lathe(14, Gilded, 1, 1, (0, 0), (.0115f, .0006f), (.0115f, .0032f), (.0072f, .0058f), (0, .0062f)); b.At(0, .7292f, .1090f).Blob(.0054f, .0054f, .0034f, Garnet, 0, 0, 9); for (int i = 0; i < 8; i++) { float a = i * .7854f; b.At(MathF.Cos(a) * .0098f, .7288f + MathF.Sin(a) * .0098f, .1062f).Blob(.0020f, .0020f, .0018f, Pearl, 0, 0, 5); }
            for (int i = 0; i < 9; i++) { float x = (i - 4) * .0052f; b.At(0, 0, 0).Blade(P(x * .3f, .736f, .1035f), P(x * 1.1f, .786f, .1040f), P(x * 2.4f, .838f - MathF.Abs(x) * .7f, .0820f), P(1, 0, 0), .0016f, .0054f, P(0, .4f, .9f), i % 2 == 0 ? Felt : Felt * .88f); }
        }

        // ------------------------------------------------------------ Waffen für zwei Hände: rechts am Ursprung, links dahinter
        /// <summary>Langes, gerades Schwert mit vergoldetem Gefäß; je Volk andere Parierstange.</summary>
        static void Claymore(MeshData b, Faction folk)
        {
            var gem = folk == Faction.Boehmen ? Garnet : folk == Faction.Schotten ? Emerald : Sapphire; float droop = folk == Faction.Schotten ? .035f : folk == Faction.Franken ? -.018f : 0; Hilt(b, gem); foreach (int s in new[] { -1, 1 }) { V3 e = P(0, s * .1f, .062f + droop); b.At(0, 0, 0).Limb(P(0, 0, .058f), e, .0125f, .0085f, Gilded, 8); if (folk == Faction.Schotten) for (int i = 0; i < 4; i++) { float a = i * 1.5708f; b.At(0, e.Y + s * .01f + MathF.Cos(a) * .0085f, e.Z + MathF.Sin(a) * .0085f).Blob(.0055f, .008f, .008f, Gilded, 0, 0, 7); } else b.At(0, e.Y, e.Z).Blob(.0125f, .0125f, .0125f, Gilded * 1.06f, 0, 0, 9); }
            b.At(0, 0, .058f).Blob(.0165f, .02f, .0165f, gem, 0, 0, 9); Edge(b, .064f, .5f, .0315f, Iron * 1.28f);
        }
        static void Hilt(MeshData b, Rgb gem)
        {
            Haft(b, -.118f, .055f, .0125f, Leather * .45f); for (int i = 0; i < 11; i++) b.At(0, 0, -.112f + i * .0145f, 0, 90).Lathe(8, Gilded * (i % 2 == 0 ? .95f : .7f), 1, 1, (.0115f, 0), (.0148f, .002f), (.0148f, .0055f), (.0115f, .0075f)); b.At(0, 0, -.138f, 90, 90).Lathe(14, Gilded, 1, 1, (0, -.0145f), (.017f, -.0125f), (.0245f, 0), (.017f, .0125f), (0, .0145f)); foreach (int s in new[] { -1, 1 }) b.At(s * .0145f, 0, -.138f).Blob(.0055f, .0095f, .0095f, gem, 0, 0, 7);
        }
        /// <summary>Zweischneidige Klinge mit Hohlkehle: vier Flächen, dazu die Spitze.</summary>
        static void Edge(MeshData b, float z, float len, float w, Rgb c)
        {
            const int n = 7; b.At(0, 0, 0); for (int i = 0; i < n; i++) { float t = i / (float)n, u = (i + 1f) / n, z0 = z + len * .86f * t, z1 = z + len * .86f * u, h0 = w * (1 - .3f * t), h1 = w * (1 - .3f * u); foreach (int s in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { var k = c * (s > 0 ? 1 : .84f); V3 A = P(0, s * h0, z0), B = P(f * .0088f, 0, z0), C = P(f * .0084f, 0, z1), D = P(0, s * h1, z1), mid = P(0, 0, (z0 + z1) / 2); b.Triangle(A, B, C, mid, k); b.Triangle(A, C, D, mid, k); } }
            float e = z + len * .86f; foreach (int s in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) b.Triangle(P(0, s * w * .7f, e), P(f * .0084f, 0, e), P(0, 0, z + len), P(0, 0, e), c * (s > 0 ? 1.04f : .88f)); b.Beam(P(0, 0, z + .008f), P(0, 0, z + len * .62f), .0095f, .0195f, c * .62f);
        }
        /// <summary>Krummschwert: Die Klinge schwingt nach hinten aus und wird vor der Spitze noch einmal breit.</summary>
        static void Kilij(MeshData b, bool rich)
        {
            Haft(b, -.115f, .05f, .0125f, rich ? Bone : Leather * .5f); for (int i = 0; i < 6; i++) b.At(0, 0, -.1f + i * .024f, 0, 90).Lathe(8, Gilded, 1, 1, (.0115f, 0), (.0148f, .002f), (.0148f, .006f), (.0115f, .008f)); b.At(0, 0, 0).Limb(P(0, 0, -.112f), P(0, -.03f, -.145f), .0145f, .0125f, rich ? Bone : Gilded, 8); b.At(0, -.032f, -.148f).Blob(.0135f, .0135f, .0135f, Gilded, 0, 0, 8); b.At(0, 0, 0).Limb(P(0, -.082f, .06f), P(0, .082f, .06f), .0095f, .0095f, Gilded, 8); foreach (int s in new[] { -1, 1 }) b.At(0, s * .085f, .06f).Blob(.0125f, .0125f, .0125f, Gilded, 0, 0, 8); b.At(0, 0, .058f).Blob(.0165f, .021f, .0165f, Garnet, 0, 0, 9);
            const int n = 12; float Y(float t) => .13f * t * t - .012f * t; float W(float t) => t < .62f ? .023f - .005f * t : t < .8f ? .0199f + .009f * ((t - .62f) / .18f) : .0289f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow((t - .8f) / .2f, 1.6f))); V3 M(float t) => P(0, Y(t), .064f + .485f * t); b.At(0, 0, 0);
            for (int i = 0; i < n; i++) { float t = i / (float)n, u = (i + 1f) / n; foreach (int f in new[] { -1, 1 }) { V3 e0 = M(t) + P(0, -W(t), 0), e1 = M(u) + P(0, -W(u), 0), r0 = M(t) + P(f * .0068f, W(t) * .45f, 0), r1 = M(u) + P(f * .0062f, W(u) * .45f, 0), s0 = M(t) + P(f * .0045f, W(t), 0), s1 = M(u) + P(f * .004f, W(u), 0), mid = (M(t) + M(u)) * .5f; b.Triangle(e0, r0, r1, mid, Iron * 1.32f); b.Triangle(e0, r1, e1, mid, Iron * 1.32f); b.Triangle(r0, s0, s1, mid, Iron * .95f); b.Triangle(r0, s1, r1, mid, Iron * .95f); } }
        }
        static void DaneAxe(MeshData b)
        {
            Haft(b, -.18f, .52f, .0155f, DarkWood * 1.25f); Wrap(b, -.15f, .06f, .0165f, Leather * .75f, 9); b.At(0, 0, -.185f).Blob(.0205f, .0205f, .017f, Gilded, 0, 0, 9); foreach (float z in new[] { .12f, .2f, .28f, .36f }) b.At(0, 0, z, 0, 90).Lathe(9, Gilded, 1, 1, (.0135f, 0), (.0185f, .002f), (.0185f, .01f), (.0135f, .012f)); AxeHead(b, .435f, 1.32f, Iron * 1.12f, 2); b.At(0, 0, .53f).Blob(.017f, .017f, .02f, Gilded, 0, 0, 8);
            // Vergoldete Ranken auf dem Blatt
            foreach (int f in new[] { -1, 1 }) for (int i = 0; i < 9; i++) { V3 C(float q) => P(f * .0195f * (1 - .55f * q), -.035f - .075f * q, .435f + .035f * MathF.Sin(q * 7.5f)); b.At(0, 0, 0).Limb(C(i / 9f), C((i + 1) / 9f), .0036f, .0036f, Gilded, 5); }
        }

        // ------------------------------------------------------------ Heerführer der Angreifer
        /// <summary>Geschwärzter Harnisch, geschlossener Helm mit Hörnern, Wolfspelz und eine Doppelaxt, so lang wie er selbst.</summary>
        static void Dread(Model m, Rgb team)
        {
            var rim = new Rgb(0xB9843C, Mat.Metal); var wolf = new Rgb(0x5C564F, Mat.Fur); var steel = Black; var mail = Black.As(Mat.Mail) * .85f; var b = m.Parts[0].Mesh;
            var f = new Folk(m, 2, 2).Gown("rock", team * .9f, team * .5f, Strapped * .5f, mail, true).Armor("brustpanzer", steel * 1.08f, rim, Strapped * .5f, mail).Legs(mail, "schuh", steel * .7f).Greaves(steel).Sleeves("kettenarm", mail, null, steel * .7f).Shoulders(steel * 1.1f).Bracers(steel * 1.05f, rim).Cuffs(steel * .9f).Cape(team * .85f, team * .4f, 1.18f, .92f).Cowl("pelz", wolf, null, 1.20f).Cap("topfhelm", steel * 1.1f, rim);
            f.Tufts("pelz", 150, 91, wolf, .036f, .0080f).Tufts("umhang", 60, 93, wolf, .030f, .0060f, (p, n) => p.Y > .46f && n.Z < .1f);
            // Zerschlissene Bahnen in seiner Farbe, Sonne auf der Brust, schwere Gürtelplatte
            foreach (var (deg, low, w) in new[] { (-26f, .105f, .040f), (0f, .070f, .046f), (27f, .120f, .040f), (-155f, .110f, .046f), (180f, .080f, .050f), (155f, .125f, .046f) }) f.Flap(deg, .340f, low, w, w * 1.12f, team, team * .55f, .006f, .022f, .028f);
            var c = f.Touch(0, .470f, out var n0); f.Stud(c, n0, q => { q.At(0, 0, .0004f, 0, 90).Lathe(16, rim, 1, 1, (0, 0), (.0170f, .0008f), (.0165f, .0040f), (.0120f, .0052f), (0, .0056f)); for (int i = 0; i < 12; i++) { float a = i * .5236f; q.At(0, 0, .0026f).Limb(P(MathF.Cos(a) * .015f, MathF.Sin(a) * .015f, 0), P(MathF.Cos(a) * (i % 2 == 0 ? .031f : .025f), MathF.Sin(a) * (i % 2 == 0 ? .031f : .025f), -.001f), .0036f, .0006f, rim, 5); } q.At(0, 0, .0066f).Blob(.0070f, .0070f, .0040f, Garnet, 0, 0, 9); });
            var g = f.Touch(0, .353f, out _); f.At(Bones.Hips, q => q.At(0, .353f, g.Z + .001f, 0, 88).Lathe(14, rim, 1, 1, (0, 0), (.0250f, .001f), (.0245f, .0060f), (.0170f, .0084f), (0, .0092f))); for (int i = 0; i < 9; i++) { float a = 55 + i * 31.2f; var p = f.Touch(a, .353f, out var n); f.Stud(p, n, q => q.At(0, 0, .0012f).Blob(.0062f, .0062f, .0040f, rim, 0, 0, 7)); }
            // Dornen auf den Schultern
            foreach (int s in new[] { 1, -1 }) foreach (var (x, y, z) in new[] { (.128f, .588f, .004f), (.136f, .570f, .030f), (.136f, .570f, -.024f) }) f.At(s > 0 ? Bones.ArmR : Bones.ArmL, q => { V3 e = P(s * x, y, z); q.Limb(e, e + P(s * .024f, .034f, z * .55f), .0084f, .0007f, rim * 1.05f, 7); });
            // Helm: glühende Sehschlitze, geschwungene Hörner, Rossschweif
            f.At(Bones.Head, q =>
            {
                foreach (int s in new[] { -1, 1 }) q.At(s * .0205f, .6655f, .0995f - .0040f, s * 14).Blob(.0092f, .0026f, .0022f, new Rgb(0xF0541E, Mat.Glow), 0, 0, 8);
                var horn = new Rgb(0xB9AA8C, Mat.Plain); foreach (int s in new[] { -1, 1 }) { q.At(s * .0500f, .716f, .0200f).Blob(.0115f, .0135f, .0135f, rim, 0, 0, 10); var h = new[] { P(s * .050f, .716f, .020f), P(s * .074f, .724f, .024f), P(s * .096f, .746f, .031f), P(s * .105f, .778f, .039f), P(s * .100f, .810f, .048f), P(s * .089f, .834f, .056f) }; var r = new[] { .0122f, .0118f, .0100f, .0072f, .0040f, .0008f }; q.At(0, 0, 0).Tube(horn * .82f, 10, (h[0], r[0], r[0]), (h[1], r[1], r[1]), (h[2], r[2], r[2]), (h[3], r[3], r[3]), (h[4], r[4], r[4]), (h[5], r[5], r[5])); for (int i = 0; i < 9; i++) { float k = i / 9f * 3.2f; int j = (int)k; var p = V3.Mix(h[j], h[j + 1], k - j); var d = (h[j + 1] - h[j]).Normalized() * .0016f; float w = Lerp(r[j], r[j + 1], k - j) * 1.05f; q.Limb(p - d, p + d, w, w, horn * .55f, 9); } }
                q.At(0, .754f, .0205f).Lathe(10, rim, 1, 1, (.0095f, 0), (.0115f, .007f), (.0052f, .020f), (0, .022f)); var tail = team.As(Mat.Hair); for (int i = 0; i < 26; i++) { float a = i * .2417f, z = MeshData.Hash(i, 15); V3 k = P(MathF.Cos(a) * (.007f + .007f * z), .794f + .008f * z, .004f + MathF.Sin(a) * .010f), e = k + P(MathF.Cos(a) * .013f, -.050f - .020f * z, -.052f - .012f * z); q.At(0, 0, 0).Limb(P(0, .772f, .0205f), k, .0034f, .0052f, tail * (.8f + .2f * z), 5); q.Limb(k, e, .0052f, .0044f, tail * (.75f + .25f * z), 5); q.Limb(e, e + P(MathF.Cos(a) * .005f, -.062f, -.010f), .0044f, .0008f, tail * (.65f + .25f * z), 5); }
            });
            f.Hold(true, a =>
            {
                Haft(a, -.2f, .5f, .0165f, new Rgb(0x3A2C26, Mat.Planks)); Wrap(a, -.17f, .07f, .0175f, Leather * .45f, 10); a.At(0, 0, -.205f).Blob(.023f, .023f, .02f, rim, 0, 0, 9); for (int i = 0; i < 4; i++) a.At(0, 0, .12f + .07f * i, 0, 90).Lathe(9, rim, 1, 1, (.0145f, 0), (.0195f, .002f), (.0195f, .009f), (.0145f, .011f)); AxeHead(a, .4f, 1.38f, steel * 1.35f, 2); var back = new MeshData(); AxeHead(back, .4f, 1.38f, steel * 1.35f, 2); for (int i = 0; i < back.Pos.Count; i++) { V3 p = back.Pos[i], n = back.Nor[i]; back.Pos[i] = P(-p.X, -p.Y, p.Z); back.Nor[i] = P(-n.X, -n.Y, n.Z); } a.Add(back, GripR); a.At(0, 0, 0).Limb(P(0, 0, .48f), P(0, 0, .575f), .016f, .0015f, steel * 1.4f, 6); foreach (int s in new[] { -1, 1 }) a.At(s * .021f, 0, .402f).Blob(.007f, .017f, .017f, Garnet, 0, 0, 8);
            }, .88f); b.Group();
        }
    }
}
