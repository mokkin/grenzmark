using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Brander, Donnerkogge, Langschiff und Dromone.</summary>
    public static partial class Models
    {
        // ------------------------------------------------------------ Zeichen auf dem Segel
        /// <summary>Runde Scheibe auf dem Segel; w und h sind die Maße des Tuchs, damit sie rund bleibt.</summary>
        static void Disc(MeshData b, Func<float, float, V3> at, Func<V3, (int, int, float)> weigh, float u, float v, float r, float w, float h, Rgb c, float inner = 0, float off = .008f)
        {
            b.Weigh = weigh; foreach (bool front in new[] { true, false }) b.At(0, 0, 0).Shell(MeshData.Coarse ? 16 : 30, 2, (a, k) => { float q = r * (inner + (1 - inner) * k), t = a * MathF.PI * 2; return at(u + MathF.Sin(t) * q / w, v - MathF.Cos(t) * q / h) + P(0, 0, front ? off : -off); }, (a, k) => c, !front); b.Weigh = null;
        }
        /// <summary>Strahl von der Mitte nach außen, spitz zulaufend und leicht geschwungen.</summary>
        static void Ray(MeshData b, Func<float, float, V3> at, Func<V3, (int, int, float)> weigh, float u, float v, float a, float r0, float r1, float wide, float bend, float w, float h, Rgb c, float off = .0115f)
        {
            b.Weigh = weigh; V3 Q(float k, float s) { float r = r0 + (r1 - r0) * k, t = a + bend * MathF.Sin(k * MathF.PI * 1.5f) + s * wide * (1 - k) / MathF.Max(r, .02f); return at(u + MathF.Sin(t) * r / w, v - MathF.Cos(t) * r / h); }
            foreach (bool front in new[] { true, false }) b.At(0, 0, 0).Shell(4, 1, (k, s) => Q(k, s * 2 - 1) + P(0, 0, front ? off : -off), (k, s) => c, front); b.Weigh = null;
        }

        /// <summary>Lateinsegel: Dreieck an einer schrägen Rute in der Längsebene, bläht sich zur Seite. a = unteres Ende vorn, e = oberes hinten, c = Schothorn.</summary>
        static void Lateen(Model m, MeshData b, V3 a, V3 e, V3 c, float belly, int panels, Func<int, Rgb> dye, float r)
        {
            var rig = m.Rig; V3 J = rig.Joint[Spars.Yard], along = (e - a).Normalized(), down = c - a; down = (down - along * V3.Dot(down, along)).Normalized(); rig.Furl = down; rig.Blow = P(1, 0, 0); float deep = V3.Dot(c - a, down); bool fine = !MeshData.Coarse;
            V3 F(float u, float v) { var p = V3.Mix(V3.Mix(a, e, u), V3.Mix(a, c, u), v); float hump = MathF.Pow(MathF.Max(0, MathF.Sin(MathF.PI * Math.Clamp(.05f + .85f * v, 0, 1))), .8f) * MathF.Sin(MathF.PI * MathF.Pow(u, 1.25f) * .92f); return p + P(belly * hump + .02f, -.02f * (1 - v), 0); }
            b.Weigh = p => { float q = V3.Dot(p - a, down) / deep; return (Spars.Cloth, Spars.Belly, Math.Clamp(4 * q * (1.05f - q), 0, 1)); }; b.At(0, 0, 0);
            // Bahnen laufen gleichlaufend zum Achterliek
            for (int i = 0; i < panels; i++) { float u0 = i / (float)panels, w = 1f / panels; var col = dye(i); b.Sheet(2, fine ? 9 : 5, (u, v) => F(u0 + w * u, v), col * (.95f + .08f * (i % 2)), col * (.86f + .06f * (i % 2))); }
            if (fine) { for (int i = 0; i < 12; i++) { b.Limb(F(i / 12f, 1), F((i + 1) / 12f, 1), .008f, .008f, Hemp, 4); b.Limb(F(1, i / 12f), F(1, (i + 1) / 12f), .008f, .008f, Hemp, 4); } }
            b.Weigh = null; b.Bone = Spars.Yard; var mid = V3.Mix(a, e, .45f); b.At(0, 0, 0).Limb(a - along * .06f, mid, r * .7f, r, Spar * .85f, 8); b.Limb(mid, e + along * .05f, r, r * .5f, Spar * .8f, 8); if (fine) for (int i = 0; i < 9; i++) { var q = V3.Mix(a, e, (i + .5f) / 9f); b.Limb(q - along * .008f, q + along * .008f, r * 1.2f, r * 1.2f, Hemp, 7); }
            b.At(J.X, J.Y, J.Z).Blob(r * 1.7f, r * 1.7f, r * 1.7f, Hemp * .8f, 0, 0, 8); b.At(0, 0, 0); b.Bone = Spars.Hull;
        }

        // ------------------------------------------------------------ Ruderer
        /// <summary>
        /// Eine Reihe Ruderer mit ihren Riemen, je Seite n Mann mit Blick zum Heck. bank: Höhe des Duchts über Deck, sit: Abstand der Hände vom Dollbord.
        /// Der Oberkörper hängt an Row; Rig.Lever übersetzt den Ausschlag der Riemen in das Vor- und Zurücklehnen.
        /// </summary>
        static void Rowers(Model m, MeshData b, V3 oar, float z0, float step, int n, float reach, float dip, float deck, float bank, float size, Rgb wood, Rgb tip, Func<int, Rgb> tunic, int v, bool plain = false)
        {
            float inner = oar.X * .3f, slope = dip / reach, grip = inner + .075f, hand = oar.Y - (grip - oar.X) * slope; Oars(b, oar, z0, step, n, inner, reach, dip, wood, tip); m.Rig.Lever = (oar.X - grip) / MathF.Max(.05f, hand - m.Rig.Joint[Spars.Row].Y);
            float lift = .08f, up = (hand - deck) / size, hip = bank / size - .33f - lift + .075f;
            var s = new Stance { Fix = 1, Hip = P(0, hip, 0), HipP = -4, ChestP = 13, HeadP = -5, FootR = P(.07f, .04f, .22f), FootL = P(-.07f, .04f, .22f), TurnR = 6, TurnL = -6, ToeR = -14, ToeL = -14, R = P(.075f, up, .3f), L = P(-.075f, up, .3f), RD = P(-1, 0, 0), LD = P(1, 0, 0) };
            (int, int, float) W(int bone) => bone == Bones.Hips ? (Spars.Hull, Spars.Row, .5f) : bone >= Bones.LegR && bone <= Bones.FootL ? (Spars.Hull, Spars.Hull, 0f) : (Spars.Row, Spars.Row, 0f);
            foreach (int q in Sides) for (int i = 0; i < n; i++)
                {
                    float z = z0 + step * i; int look = v * 7 + i * 2 + (q > 0 ? 1 : 0); var c = tunic(look); Hand(b, P(q * grip, deck, z + .3f * size), 180, size, c, Leather, look, plain ? 0 : look % 3 == 0 ? 1 : 0, s, W);
                }
            // Duchten quer durchs Schiff
            for (int i = 0; i < n; i++) b.At(0, deck + bank - .022f, z0 + step * i + .3f * size).Box(oar.X * 1.86f, .02f, .075f, Pine * (.8f + .1f * (i % 2)));
        }

        // ------------------------------------------------------------ Brander
        static void Brander(Model m, MeshData b, Rgb team, int v)
        {
            var l = new Lines { Length = 1.58f, Beam = .68f, Draft = .11f, Free = .22f, Bow = .17f, Stern = .13f, RakeBow = .2f, RakeStern = .06f, Fore = 2.2f, Aft = 2.9f, Taper = .8f, Round = .5f }; bool fine = !MeshData.Coarse; const float floor = .08f, mast = .34f; var yard = P(0, 1.08f, mast + .025f); var paint = team.As(Mat.Planks); var old = new Rgb(0x6E5844, Mat.Planks);
            Vessel(m, yard, P(.2f, .33f, -.76f), P(.32f, .25f, 0), .12f, P(0, 0, 0), P(0, 1.26f, mast), P(0, 0, 0), P(0, 0, 0), .56f);
            Strakes(b, l, 7, old, j => j == 6 ? paint * .8f : j == 2 || j == 4 ? old * .8f : null); Inside(b, l, floor, old * .8f, 9); Deck(b, l, floor, .06f, .94f, old * .8f); Rail(b, l, .036f, .026f, old * .7f); Stem(b, l, true, .04f, .055f, .1f, Pitch * 1.4f); Stem(b, l, false, .04f, .055f, .05f, Pitch * 1.4f);
            // Aufgenagelte Flicken
            if (fine) foreach (var (z, y, s) in new[] { (.28f, .14f, 1), (-.3f, .1f, 1), (-.1f, .16f, -1), (.42f, .17f, -1) }) { var p = l.Side(l.U(z), y, s); b.At(p.X + s * .012f, y - .05f, z, s * 88).Box(.17f, .1f, .014f, Pine * .8f); foreach (int a in Sides) foreach (float h in new[] { .02f, .08f }) b.At(p.X + s * .022f, y - .05f + h, z + a * .065f).Blob(.007f, .007f, .007f, Iron, 0, 0, 5); }
            Mast(b, mast, floor, 1.22f, .025f); Shrouds(b, l, P(0, 1.12f, mast), mast - .06f, .1f, 2, false); Line(b, P(0, 1.14f, mast), l.At(.985f, 1, 1) + P(0, .08f, 0), 0, .0055f, Tar); Line(b, P(0, 1.14f, mast), P(0, l.Sheer(.02f), -.8f), 0, .0055f, Tar);
            var soot = new Rgb(0x8C7C66, Mat.Cloth); var f = Square(b, yard, .62f, .72f, .62f, .12f, 5, i => i % 2 == 0 ? soot : soot * .86f, .016f); var hold = Weight(yard, .62f, .72f, .62f); Mark(b, f, hold, .16f, .3f, .34f, .52f, soot * 1.2f); Mark(b, f, hold, .6f, .55f, .76f, .74f, team * .75f); Mark(b, f, hold, .5f, .16f, .64f, .3f, soot * .7f); Sheets(m, b, yard, .62f, .72f, .62f, .02f, -.5f, .27f, .28f); Streamer(m, b, P(0, 1.24f, mast), .34f, .08f, team);
            // Reisigbündel über Kreuz, Stroh und Pechfässer dazwischen
            var twig = new Rgb(0x6B4C30, Mat.Bark);
            void Bundle(V3 c, float yaw, float pitch, float len, float r, int seed)
            {
                b.Group(c.X, c.Y, c.Z, yaw); int n = fine ? 13 : 1; if (!fine) b.At(0, 0, 0).Limb(P(0, -pitch * len / 2, -len / 2), P(0, pitch * len / 2, len / 2), r, r * .9f, twig, 6);
                for (int i = 0; i < n && fine; i++) { float a = i * 2.4f, q = r * MathF.Sqrt((i + .5f) / n), e = MeshData.Hash(seed, i); V3 o = P(MathF.Cos(a) * q, MathF.Sin(a) * q, 0); b.At(0, 0, 0).Limb(o + P(0, -pitch * len / 2, -len * (.44f + .12f * e)), o * 1.3f + P(.02f * (e - .5f), pitch * len / 2, len * (.46f + .1f * e)), .0095f, .0045f, twig * (.8f + .5f * e), 4); }
                foreach (float z in new[] { -.25f, .22f }) b.At(0, 0, 0).Limb(P(0, z * pitch * len, z * len - .012f), P(0, z * pitch * len, z * len + .012f), r * 1.1f, r * 1.12f, Hemp * .9f, 9); b.Group();
            }
            for (int i = 0; i < 4; i++) Bundle(P(0, floor + .06f, -.36f + .15f * i), 84 + 5 * (i % 3), 0, .44f, .055f, i); for (int i = 0; i < 3; i++) Bundle(P(-.12f + .12f * i, floor + .165f, -.14f), 4 * (i - 1), .06f, .56f, .055f, 10 + i); for (int i = 0; i < 2; i++) Bundle(P(0, floor + .26f, -.24f + .2f * i), 78 + 16 * i, .1f, .4f, .05f, 20 + i); Bundle(P(.03f, floor + .33f, -.12f), 26, .22f, .4f, .045f, 30);
            if (fine) for (int i = 0; i < 16; i++) { float a = MeshData.Hash(i, 41) * 6.28f, x = (MeshData.Hash(i, 42) - .5f) * .4f, z = -.14f + (MeshData.Hash(i, 43) - .5f) * .5f; b.At(0, 0, 0).Limb(P(x, floor + .1f + .1f * MeshData.Hash(i, 44), z), P(x + MathF.Cos(a) * .1f, floor + .17f + .13f * MeshData.Hash(i, 45), z + MathF.Sin(a) * .1f), .006f, .003f, Straw * (.8f + .3f * MeshData.Hash(i, 46)), 3); }
            var tar = new Rgb(0x17120F, Mat.Metal); foreach (var (x, z, r) in new[] { (-.2f, .16f, .07f), (.2f, .13f, .07f), (.0f, .52f, .062f), (-.17f, -.5f, .06f) }) { float y = floor; Barrel(b, x, y, z, r, r * 2.3f, true); b.At(x, y + r * 2.06f, z).Cone(r * .8f, r * .8f, .012f, 10, tar); if (fine) for (int i = 0; i < 3; i++) { float a = i * 2.2f + x * 9; b.At(0, 0, 0).Limb(P(x + MathF.Cos(a) * r * .98f, y + r * 2.3f, z + MathF.Sin(a) * r * .98f), P(x + MathF.Cos(a) * r * 1.1f, y + r * (1.1f + .3f * i), z + MathF.Sin(a) * r * 1.1f), .012f, .006f, tar, 5); } }
            // Enterhaken am Bug, damit er am Ziel hängen bleibt
            foreach (int s in Sides) { V3 p = l.At(.93f, .95f, s), q = p + P(s * .1f, .1f, .24f); b.At(0, 0, 0).Limb(p, q, .013f, .011f, Pine, 6); foreach (int a in new[] { 0, 1, 2 }) { float t = a * 2.09f; var c = q + P(MathF.Cos(t) * .045f, MathF.Sin(t) * .045f, .03f); b.Limb(q, c, .009f, .008f, Iron * .55f, 5); b.Limb(c, c + P(MathF.Cos(t) * .012f, MathF.Sin(t) * .012f, -.045f), .008f, .003f, Iron * .55f, 4); } }
            // Feuerkorb am Heck
            b.At(0, 0, 0).Limb(P(-.16f, .3f, -.72f), P(-.18f, .62f, -.78f), .011f, .01f, Iron * .5f, 6); b.At(-.18f, .62f, -.78f).Lathe(8, Iron * .5f, 1, 1, (.0f, 0), (.03f, 0), (.052f, .06f), (.044f, .06f), (.026f, .01f), (0, .01f)); b.At(-.18f, .65f, -.78f).Blob(.034f, .03f, .034f, new Rgb(0xFF9A3C, Mat.Glow), 3, .2f, 7); m.Fire.Add(P(-.18f, .7f, -.78f)); m.Smoke.Add(P(0, .44f, -.12f));
            b.Bone = Spars.Rudder; b.At(0, 0, 0).Limb(P(.15f, .5f, -.58f), P(.24f, .0f, -1.0f), .013f, .012f, Pine, 6); b.Beam(P(.235f, .02f, -.98f), P(.27f, -.15f, -1.12f), .075f, .014f, Pine * .9f); b.Bone = Spars.Hull;
            int o = Person(m, new Rgb(0x5B4A3C, Mat.Cloth), team, v, hat: 1, beard: true, sleeves: 0, arms: Linen * .8f); Gear(b, o, v); int c0 = Person(m, new Rgb(0x6A5848, Mat.Cloth), team, v + 1, hat: 0, sleeves: 0); InHand(b, c0, true, d => { Haft(d, -.12f, .34f, .014f, DarkWood); d.At(0, 0, .37f).Blob(.04f, .04f, .06f, new Rgb(0x2A2018, Mat.Cloth), 2, .15f, 7); d.At(0, 0, .43f).Blob(.03f, .03f, .06f, new Rgb(0xFFB040, Mat.Glow), 4, .25f, 7); });
            m.Rig.Berth[0] = Xf.Move(.06f, floor, -.62f); m.Rig.Berth[1] = Xf.Move(.02f, floor + .02f, .3f); m.Rig.Tiller = P(.155f, .46f, -.6f); m.Height = 1.15f;
        }

        // ------------------------------------------------------------ Donnerkogge
        static void Ordnance(MeshData b, V3 at, float k, Rgb bronze, Rgb band)
        {
            b.At(at.X, at.Y, at.Z - .28f * k, 0, 87).Lathe(MeshData.Coarse ? 10 : 18, bronze, 1, 1, (0, -.1f * k), (.022f * k, -.095f * k), (.032f * k, -.07f * k), (.02f * k, -.045f * k), (.07f * k, -.03f * k), (.122f * k, 0), (.125f * k, .05f * k), (.112f * k, .06f * k), (.11f * k, .32f * k), (.122f * k, .33f * k), (.122f * k, .37f * k), (.098f * k, .385f * k), (.088f * k, .7f * k), (.1f * k, .71f * k), (.1f * k, .74f * k), (.083f * k, .75f * k), (.078f * k, .9f * k), (.095f * k, .94f * k), (.105f * k, .98f * k), (.1f * k, 1.0f * k), (.058f * k, 1.0f * k), (.056f * k, .8f * k), (0, .8f * k));
            b.At(at.X, at.Y, at.Z - .28f * k, 0, 87).Lathe(MeshData.Coarse ? 8 : 16, band, 1, 1, (.1f * k, .43f * k), (.107f * k, .435f * k), (.103f * k, .49f * k), (.09f * k, .495f * k)); b.At(0, 0, 0).Limb(at - P(.17f * k, 0, 0), at + P(.17f * k, 0, 0), .035f * k, .035f * k, bronze, 9);
        }
        static void GreatCog(Model m, MeshData b, Rgb team, int v)
        {
            var l = new Lines { Length = 2.4f, Beam = 1.06f, Draft = .24f, Free = .46f, Bow = .2f, Stern = .2f, RakeBow = .32f, RakeStern = .1f, Fore = 2.6f, Aft = 3.2f, Taper = .7f, Round = .42f }; bool fine = !MeshData.Coarse; const float deck = .27f, mast = .06f, plat = .82f; var yard = P(0, 2.14f, mast + .05f); var paint = team.As(Mat.Planks); var dark = new Rgb(0x76502F, Mat.Planks); var white = SailWhite.As(Mat.Planks);
            Vessel(m, yard, P(0, .54f, -1.27f), P(.45f, .4f, 0), .1f, P(0, plat + .27f, 1.02f), P(0, 2.76f, mast), P(0, plat, 1.02f), P(0, 0, 0), .52f);
            Strakes(b, l, 10, dark, j => j == 9 ? paint : j == 8 ? white * .9f : j == 7 ? paint : null); Inside(b, l, deck, dark, 13); Deck(b, l, deck, .05f, .95f, Pine * .82f); Rail(b, l, .05f, .04f, dark * .7f); foreach (float t in new[] { .52f, .66f }) Rail(b, l, .034f, .045f, dark * .55f, t, .018f); Stem(b, l, true, .062f, .08f, .16f, DarkWood); Stem(b, l, false, .062f, .08f, .04f, DarkWood);
            // Stückpforten mit kleinen Rohren
            foreach (int s in Sides) foreach (float z in new[] { -.34f, .02f, .38f }) { var p = l.Side(l.U(z), .36f, s); b.At(p.X + s * .004f, .3f, z, s * 90).Box(.12f, .11f, .02f, Dark); b.At(p.X + s * .02f, .415f, z, s * 90, -58).Box(.13f, .11f, .014f, paint * .9f); b.At(0, 0, 0).Limb(P(p.X - s * .08f, .35f, z), P(p.X + s * .1f, .36f, z), .032f, .026f, Iron * .45f, 9); b.Limb(P(p.X + s * .085f, .36f, z), P(p.X + s * .105f, .36f, z), .033f, .033f, Iron * .55f, 9); }
            if (fine) foreach (int s in Sides) for (int i = 0; i < 15; i++) { float u = .12f + .054f * i; foreach (float t in new[] { .52f, .66f }) { var p = l.At(u, t, s); b.At(p.X + s * .036f, p.Y, p.Z).Blob(.008f, .009f, .009f, Iron, 0, 0, 5); } }
            Castle(b, -1.36f, -.5f, .74f, .96f, plat, .24f, dark * 1.1f, paint, 5, l.Free, l); Castle(b, .74f, 1.36f, .82f, .42f, plat, .2f, dark * 1.1f, paint, 3, l.Free + .04f, l);
            // Hütte unter dem Achterkastell mit Tür und Fenstern, darüber die Laterne
            b.At(0, 0, 0).Slab(P(-.36f, deck, -.6f), P(.36f, deck, -.6f), P(.4f, plat - .03f, -.6f), P(-.4f, plat - .03f, -.6f), .022f, P(0, .5f, -1), dark * .95f, dark * .7f); b.At(.0f, deck, -.572f).Box(.17f, .36f, .014f, paint * .8f); b.At(0, deck + .36f, -.57f).Box(.22f, .025f, .03f, DarkWood); foreach (int s in Sides) { b.At(s * .085f, deck, -.568f).Box(.02f, .37f, .022f, DarkWood); b.At(s * .24f, deck + .19f, -.574f).Box(.1f, .12f, .012f, new Rgb(0xE8B45A, Mat.Glow) * .8f); b.At(s * .24f, deck + .24f, -.566f).Box(.11f, .014f, .012f, DarkWood); b.At(s * .24f, deck + .185f, -.566f).Box(.014f, .13f, .012f, DarkWood); } b.At(.055f, deck + .17f, -.56f).Blob(.012f, .012f, .012f, Brass, 0, 0, 6);
            foreach (int s in Sides) b.At(0, 0, 0).Limb(P(.3f + s * .06f, deck, -.32f), P(.3f + s * .06f, plat + .02f, -.5f), .013f, .013f, Pine, 5); if (fine) for (int i = 0; i < 7; i++) b.Limb(P(.24f, deck + .07f + .072f * i, -.34f - .0235f * i), P(.36f, deck + .07f + .072f * i, -.34f - .0235f * i), .008f, .008f, Pine * 1.1f, 4);
            b.At(0, 0, 0).Limb(P(0, plat + .2f, -1.36f), P(0, plat + .5f, -1.44f), .012f, .01f, Brass * .8f, 6); b.At(0, plat + .5f, -1.44f).Lathe(8, Brass * .8f, 1, 1, (0, 0), (.036f, .0f), (.042f, .02f), (0, .02f)); b.At(0, plat + .52f, -1.44f).Cone(.03f, .042f, .085f, 8, new Rgb(0xFFC86A, Mat.Glow)); b.At(0, plat + .605f, -1.44f).Lathe(8, Brass * .8f, 1, 1, (.052f, 0), (.03f, .035f), (.008f, .055f), (0, .07f));
            // Kugeln, Pulverfässer, Seilrollen, Beiboot auf der Luke
            for (int i = 0; i < 6; i++) b.At(-.33f + .062f * (i % 3), deck + .03f + (i > 2 ? .05f : 0), .5f + (i > 2 ? .03f : 0)).Blob(.031f, .031f, .031f, Iron * .42f, 0, 0, 8); Barrel(b, .34f, deck, .42f, .06f, .14f); Barrel(b, .32f, deck, .56f, .055f, .13f); Ring(b, P(-.32f, deck + .012f, -.26f), .08f, .012f, Hemp, 3); Ring(b, P(.34f, deck + .012f, .14f), .07f, .011f, Hemp, 3);
            var boat = new Lines { Length = .62f, Beam = .24f, Draft = .06f, Free = .05f, Bow = .05f, Stern = .03f, RakeBow = .06f, RakeStern = .02f, Fore = 2.2f, Aft = 3f, Taper = .8f, Round = .55f }; b.Group(-.02f, deck + .1f, .42f, 90); foreach (int s in Sides) for (int j = 0; j < 3; j++) { float t0 = j / 3f; b.Shell(fine ? 10 : 4, 1, (u, w) => boat.At(u, t0 + w / 3f, s), (u, w) => (j == 2 ? paint : Pine) * (.8f + .2f * w), s > 0); } Inside(b, boat, -.02f, Pine * .7f, 0, .06f, .94f); foreach (float z in new[] { -.1f, .1f }) b.At(0, .015f, z).Box(.2f, .012f, .05f, Pine); b.Group();
            // Bugspriet mit Anker
            b.At(0, 0, 0).Limb(P(0, .78f, 1.2f), P(0, 1.16f, 1.92f), .03f, .018f, Pine * .9f, 8); Line(b, P(0, 1.14f, 1.88f), P(0, 2.5f, mast), 0, .007f, Tar); Line(b, P(0, .95f, 1.55f), P(0, .2f, 1.36f), 0, .006f, Tar); foreach (int s in Sides) Anchor(b, l.At(.9f, .84f, s) + P(s * .07f, -.02f, 0), 1.05f, s * 24);
            Mast(b, mast, deck, 2.72f, .048f); Shrouds(b, l, P(0, 2.34f, mast), mast - .02f, .1f, 6, true); Line(b, P(0, 2.36f, mast), P(0, plat + .2f, -1.0f), 0, .007f, Tar); Nest(b, 2.32f, mast, .135f, dark * 1.1f, paint);
            const float T0 = 1.36f, F0 = 1.54f, D0 = 1.12f; var f = Square(b, yard, T0, F0, D0, .27f, 9, i => i % 2 == 0 ? SailWhite : team, .031f); var hold = Weight(yard, T0, F0, D0); Sheets(m, b, yard, T0, F0, D0, .04f, -1.04f, .42f, plat + .02f);
            // Sonne mit geschwungenen Strahlen
            var gold = new Rgb(0xC9983A, Mat.Cloth); var rim = SailWhite * 1.02f; Disc(b, f, hold, .5f, .5f, .36f, T0 * 1.06f, D0, rim); for (int i = 0; i < 12; i++) Ray(b, f, hold, .5f, .5f, i * .5236f, .17f, .34f, .04f, i % 2 == 0 ? .16f : -.16f, T0 * 1.06f, D0, i % 2 == 0 ? gold : team); Disc(b, f, hold, .5f, .5f, .18f, T0 * 1.06f, D0, gold, 0, .015f);
            // Besanmast mit festgemachtem Lateinsegel
            const float mz = -.94f; Mast(b, mz, plat, 2.0f, .028f); { V3 a = P(.03f, 1.2f, mz + .42f), e = P(.03f, 2.04f, mz - .4f); b.At(0, 0, 0).Limb(a, e, .017f, .011f, Pine * .85f, 7); int n = fine ? 9 : 3; for (int i = 0; i < n; i++) { V3 p = V3.Mix(a, e, .08f + .84f * i / n), q = V3.Mix(a, e, .08f + .84f * (i + 1f) / n); p.Y -= .034f; q.Y -= .034f; float r = .03f + .016f * MathF.Sin(MathF.PI * (i + .5f) / n); b.Limb(p, q, r, r, i % 2 == 0 ? team : SailWhite, 8); if (fine) b.Limb(p + (q - p) * -.05f, p + (q - p) * .08f, r * 1.12f, r * 1.12f, Hemp, 7); } } foreach (int s in Sides) Line(b, P(0, 1.86f, mz), P(s * .42f, plat + .15f, mz - .12f), 0, .006f, Tar); Line(b, P(0, 1.9f, mz), P(0, 2.3f, mast), 0, .005f, Tar);
            Streamer(m, b, P(0, 2.76f, mast), 1.05f, .15f, team); SternRudder(b, P(0, .54f, -1.27f), .24f, .23f, .34f, dark * .85f);
            // Drehbare Lafette mit Donnerrohr
            b.Bone = Spars.Load; b.At(0, plat, 1.02f).Lathe(12, dark * .9f, 1, 1, (0, 0), (.15f, 0), (.14f, .05f), (.06f, .07f), (.05f, .16f), (0, .16f)); foreach (int s in Sides) b.At(0, 0, 0).Beam(P(s * .09f, plat + .14f, 1.02f), P(s * .1f, plat + .29f, 1.02f), .03f, .07f, Iron * .5f); b.At(0, plat + .13f, 1.02f).Box(.22f, .035f, .09f, Iron * .5f); b.Bone = Spars.Gun; Ordnance(b, P(0, plat + .27f, 1.02f), .78f, new Rgb(0xB98544, Mat.Metal), paint.As(Mat.Metal)); b.Bone = Spars.Hull;
            foreach (int s in Sides) for (int i = 0; i < 3; i++) { var p = l.At(l.U(-.42f + .4f * i), .965f, s); if (!fine || i == 1) continue; b.Group(p.X + s * .036f, p.Y - .05f, p.Z, s * 90); b.Group(); }
            int o = Person(m, team, Leather, v, hat: 1, sleeves: 0, arms: Linen, beard: true); Trunked(b, o); b.At(0, .37f, .1f).Box(.15f, .16f, .02f, Leather * 1.15f, .8f); Gear(b, o, v); InHand(b, o, true, d => { Haft(d, -.3f, .6f, .0135f, Pine); d.At(0, 0, 0).Limb(P(0, 0, .56f), P(0, 0, .67f), .045f, .042f, Cloth * .85f, 9); });
            int c1 = Person(m, Cloth * .9f, team, v + 1, hat: 0, sleeves: 0, arms: Linen); InHand(b, c1, true, d => { Haft(d, -.2f, .42f, .012f, Pine); foreach (int s in Sides) d.At(0, 0, 0).Limb(P(0, 0, .41f), P(s * .04f, 0, .5f), .009f, .004f, Iron * .8f, 5); for (int i = 0; i < 5; i++) { float q = i * 1.3f; d.Limb(P(MathF.Cos(q) * .016f, MathF.Sin(q) * .016f, .18f + .05f * i), P(MathF.Cos(q + 1.3f) * .016f, MathF.Sin(q + 1.3f) * .016f, .23f + .05f * i), .007f, .007f, Hemp, 4); } d.At(0, 0, .47f).Blob(.016f, .016f, .022f, Glow, 0, 0, 6); d.At(0, 0, 0); });
            m.Rig.Berth[0] = Xf.Move(.24f, plat, .98f); m.Rig.Berth[1] = Xf.Move(-.2f, plat, .84f); m.Smoke.Add(P(0, plat + .3f, 1.0f)); m.Height = 2.5f;
        }

        // ------------------------------------------------------------ Langschiff
        /// <summary>Drachenkopf auf dem Vordersteven: Hals, Maul mit Zähnen, Augen, Mähne aus Locken.</summary>
        static void DragonHead(MeshData b, V3 at, float k, Rgb wood, Rgb gold, Rgb red)
        {
            b.At(0, 0, 0); V3 Q(float y, float z) => at + P(0, y * k, z * k); b.Tube(wood, 9, (Q(-.34f, -.1f), .036f * k, .06f * k), (Q(-.18f, -.05f), .034f * k, .058f * k), (Q(-.02f, -.045f), .034f * k, .056f * k), (Q(.12f, 0), .04f * k, .06f * k), (Q(.2f, .07f), .046f * k, .054f * k), (Q(.215f, .15f), .04f * k, .046f * k));
            // Ober- und Unterkiefer, dazwischen Zunge und Zähne
            b.Tube(wood * 1.08f, 8, (Q(.225f, .11f), .044f * k, .034f * k), (Q(.24f, .22f), .032f * k, .024f * k), (Q(.262f, .31f), .024f * k, .02f * k), (Q(.29f, .345f), .012f * k, .012f * k)); b.Tube(wood * .95f, 8, (Q(.17f, .11f), .036f * k, .022f * k), (Q(.14f, .2f), .026f * k, .015f * k), (Q(.13f, .28f), .016f * k, .01f * k)); b.Tube(red, 6, (Q(.19f, .15f), .018f * k, .008f * k), (Q(.185f, .26f), .014f * k, .006f * k), (Q(.21f, .34f), .005f * k, .004f * k));
            if (!MeshData.Coarse) foreach (int s in Sides) { for (int i = 0; i < 4; i++) { float z = .19f + .034f * i; b.Limb(Q(.222f + .008f * i, z) + P(s * .024f * k, 0, 0), Q(.187f + .012f * i, z + .004f) + P(s * .022f * k, 0, 0), .0055f * k, .001f, SailWhite, 4); } b.At(at.X + s * .037f * k, at.Y + .262f * k, at.Z + .125f * k).Blob(.012f * k, .017f * k, .017f * k, gold, 0, 0, 8); b.At(at.X + s * .046f * k, at.Y + .262f * k, at.Z + .132f * k).Blob(.006f * k, .008f * k, .008f * k, Dark, 0, 0, 6); b.At(0, 0, 0); }
            // Ohren und Locken der Mähne
            foreach (int s in Sides) b.Limb(Q(.24f, .06f) + P(s * .028f * k, 0, 0), Q(.33f, -.02f) + P(s * .05f * k, 0, 0), .016f * k, .003f, wood, 5); for (int i = 0; i < (MeshData.Coarse ? 4 : 8); i++)
            {
                float t = i / (MeshData.Coarse ? 3f : 7f); var p = Q(.25f - .52f * t, .045f - .125f * MathF.Sin(.4f + t * 2.2f)); float len = .1f - .035f * t; var c = i % 2 == 0 ? wood * 1.15f : gold.As(Mat.Planks) * .9f;
                b.Tube(c, 6, (p, .017f * k, .03f * k), (p + P(0, .012f * k, -len * .5f * k), .014f * k, .024f * k), (p + P(0, .045f * k, -len * .95f * k), .009f * k, .014f * k), (p + P(0, .09f * k, -len * .9f * k), .003f * k, .004f * k));
            }
        }
        static void DragonBoat(Model m, MeshData b, Rgb team, int v)
        {
            var l = new Lines { Length = 2.3f, Beam = .7f, Draft = .09f, Free = .19f, Bow = .36f, Stern = .32f, RakeBow = .16f, RakeStern = .12f, Fore = 2.3f, Aft = 2.4f, Taper = .95f, Round = .55f, Curve = 5 }; bool fine = !MeshData.Coarse; const float deck = .05f, mast = .05f; var yard = P(0, 1.42f, mast + .03f); var paint = team.As(Mat.Planks); var wood = new Rgb(0x7E5836, Mat.Planks); var gold = new Rgb(0xD0A040, Mat.Metal); var white = SailWhite.As(Mat.Planks);
            Vessel(m, yard, P(.33f, .26f, -.82f), P(.35f, .2f, 0), .12f, P(0, 0, 0), P(0, 1.66f, mast), P(0, 0, 0), P(0, 0, 0), .55f);
            Strakes(b, l, 7, wood, j => j == 6 ? gold.As(Mat.Planks) * .8f : j == 5 ? paint : null); Inside(b, l, deck, wood, 14, .06f, .94f); Deck(b, l, deck, .08f, .92f, Pine * .74f); Rail(b, l, .034f, .026f, wood * .7f); var head = Stem(b, l, true, .046f, .07f, .16f, wood * .85f); var tail = Stem(b, l, false, .046f, .07f, .14f, wood * .85f);
            DragonHead(b, head + P(0, .05f, .03f), 1.05f, wood * 1.1f, gold, new Rgb(0xB03A28, Mat.Cloth));
            // Schwanz: eingerollte Spirale
            { V3 c = tail + P(0, .06f, -.02f); V3 p = tail; int n = fine ? 14 : 6; for (int i = 1; i <= n; i++) { float t = i / (float)n, a = -.4f + t * 6.4f, r = .11f * (1 - .75f * t); var q = c + P(0, MathF.Sin(a) * r + .05f, -MathF.Cos(a) * r - .02f); b.Limb(p, q, .03f - .014f * t, .029f - .014f * t, wood, 7); p = q; } b.At(p.X, p.Y, p.Z).Blob(.024f, .024f, .024f, gold, 0, 0, 7); b.At(0, 0, 0); }
            // Schildreihe am Dollbord, abwechselnd in Spielerfarbe
            foreach (int s in Sides) for (int i = 0; i < 9; i++) { float z = -.78f + .19f * i; var p = l.At(l.U(z), .93f, s); float yaw = MathF.Atan2(l.Half(l.U(z - .05f)) - l.Half(l.U(z + .05f)), .1f) * 57.3f; b.Group(p.X + s * .032f, p.Y + .012f, p.Z, s * (90 - yaw)); var c = i % 3 == 0 ? paint : i % 3 == 1 ? white : new Rgb(0x3A332C, Mat.Planks); if (fine) { Shield(b, 0, 0, 0, .092f, c); for (int q = 0; q < 4; q++) b.At(0, 0, .0115f, 0, 0).Beam(P(0, 0, .012f), P(MathF.Cos(q * 1.571f + .78f) * .074f, MathF.Sin(q * 1.571f + .78f) * .074f, .001f), .02f, .012f, i % 3 == 1 ? paint : white); } else b.At(0, 0, 0, 0, 90).Cone(.092f, .06f, .035f, 7, c); b.Group(); }
            Rowers(m, b, P(.35f, .23f, 0), -.66f, .235f, 6, .5f, .2f, deck, .1f, .5f, Shaft, paint, q => (q % 5) switch { 0 => team, 1 => new Rgb(0x8A7A5E, Mat.Cloth), 2 => new Rgb(0x5E6E72, Mat.Cloth), 3 => new Rgb(0x7A4A34, Mat.Cloth), _ => Linen * .85f }, v);
            Mast(b, mast, deck, 1.62f, .032f); Shrouds(b, l, P(0, 1.48f, mast), mast - .1f, .12f, 2, false); Line(b, P(0, 1.52f, mast), l.At(.97f, 1, 1) * 1f + P(0, .02f, 0), 0, .006f, Tar); Line(b, P(0, 1.52f, mast), l.At(.03f, 1, 1), 0, .006f, Tar);
            const float T0 = 1.18f, F0 = 1.28f, D0 = .86f; var f = Square(b, yard, T0, F0, D0, .2f, 10, i => i % 2 == 0 ? team : SailWhite, .024f); var hold = Weight(yard, T0, F0, D0); Sheets(m, b, yard, T0, F0, D0, .03f, -.66f, .3f, .24f);
            // Rabe mit ausgebreiteten Schwingen
            var black = new Rgb(0x211D1C, Mat.Cloth); Disc(b, f, hold, .5f, .47f, .25f, T0 * 1.05f, D0, SailWhite); Disc(b, f, hold, .5f, .47f, .25f, T0 * 1.05f, D0, new Rgb(0xB9862E, Mat.Cloth), .9f, .0115f); Disc(b, f, hold, .5f, .5f, .055f, T0 * 1.05f, D0, black, 0, .0115f); Disc(b, f, hold, .5f, .4f, .036f, T0 * 1.05f, D0, black, 0, .0115f); Ray(b, f, hold, .5f, .4f, 1.9f, .02f, .085f, .016f, 0, T0 * 1.05f, D0, black); Ray(b, f, hold, .5f, .52f, 3.14f, .03f, .19f, .04f, 0, T0 * 1.05f, D0, black);
            foreach (int s in Sides) for (int i = 0; i < 5; i++) Ray(b, f, hold, .5f, .47f, s * (1.0f + .24f * i), .03f, .215f - .022f * i, .03f, s * .1f, T0 * 1.05f, D0, black);
            Streamer(m, b, P(0, 1.65f, mast), .5f, .11f, team);
            // Seitenruder an Steuerbord
            b.Bone = Spars.Rudder; b.At(0, 0, 0).Limb(P(.31f, .52f, -.76f), P(.36f, -.02f, -.86f), .017f, .017f, Pine, 7); b.Slab(P(.35f, .06f, -.82f), P(.355f, .06f, -.89f), P(.37f, -.2f, -.98f), P(.365f, -.2f, -.85f), .016f, P(0, 0, -.9f), Pine * .95f, Pine * .7f); b.Limb(P(.31f, .5f, -.76f), P(.1f, .52f, -.74f), .011f, .009f, Pine * 1.1f, 6); b.Bone = Spars.Hull; b.At(.335f, .2f, -.82f).Blob(.03f, .035f, .035f, Hemp * .8f, 0, 0, 8);
            Barrel(b, -.12f, deck, -.86f, .045f, .1f); Ring(b, P(.0f, deck + .012f, .84f), .06f, .01f, Hemp, 3); b.At(.1f, deck, .82f, 20).Box(.14f, .08f, .1f, wood); if (fine) for (int i = 0; i < 5; i++) b.At(0, 0, 0).Limb(P(-.06f + .012f * i, deck + .1f + .008f * i, -.8f), P(-.05f + .012f * i, deck + .11f, .0f), .006f, .005f, Pine * 1.15f, 4);
            int o = Person(m, team, Leather, v, sleeves: 1, beard: true, hat: 0); Belted(b, o); Mantle(b, o, new Rgb(0x6E5A46, Mat.Fur), Leather * .6f, .36f, .25f, true); Gear(b, o, v); On(b, o + Bones.Head); Helmet(b, .79f, Iron, 1);
            int c1 = Person(m, Iron * .7f, team, v + 1, sleeves: 2, plate: 1, beard: true); MailRows(b, c1, Iron * .7f, .18f); Belted(b, c1); On(b, c1 + Bones.Head); Helmet(b, .79f, Iron, 1); InHand(b, c1, false, a => Shield(a, 0, .04f, .03f, .16f, paint)); On(b, c1 + Bones.Extra); b.Group(0, .255f, 0); Haft(b, -.4f, .5f, .014f, Pine); b.Limb(P(0, 0, .5f), P(0, 0, .68f), .028f, .002f, Iron * 1.1f, 6); b.Group();
            m.Rig.Berth[0] = Xf.Move(.06f, deck, -.9f); m.Rig.Berth[1] = Xf.Move(0, deck + .02f, .8f); m.Rig.Tiller = P(.12f, .52f, -.74f); m.Height = 1.5f;
        }

        // ------------------------------------------------------------ Dromone
        static void Galley(Model m, MeshData b, Rgb team, int v)
        {
            var l = new Lines { Length = 2.3f, Beam = .78f, Draft = .12f, Free = .3f, Bow = .07f, Stern = .24f, RakeBow = .12f, RakeStern = .3f, Fore = 3f, Aft = 2.5f, Taper = .85f, Round = .5f, Curve = 3.4f }; bool fine = !MeshData.Coarse; const float deck = .17f, mast = .12f; var yard = P(0, 1.36f, mast); var paint = team.As(Mat.Planks); var wood = new Rgb(0x8E6238, Mat.Planks); var gold = new Rgb(0xD0A040, Mat.Metal); var white = SailWhite.As(Mat.Planks); var bronze = new Rgb(0xB98544, Mat.Metal);
            Vessel(m, yard, P(.36f, .4f, -.98f), P(.4f, .3f, 0), .24f, P(0, .56f, 1.1f), P(0, 1.62f, mast), P(0, 0, 0), P(0, 0, 0), .52f);
            Strakes(b, l, 8, wood, j => j == 7 ? paint : j == 6 ? gold.As(Mat.Planks) * .85f : j == 5 ? paint * .8f : null); Inside(b, l, deck, wood, 13); Deck(b, l, deck, .06f, .97f, Pine * .8f); Rail(b, l, .04f, .03f, wood * .7f); Rail(b, l, .034f, .04f, wood * .55f, .55f, .016f); Stem(b, l, true, .05f, .07f, .05f, DarkWood); var tail = Stem(b, l, false, .05f, .07f, .1f, DarkWood);
            // Rammsporn über der Wasserlinie, mit Ketten gehalten
            b.At(0, 0, 0).Beam(P(0, .17f, .98f), P(0, .2f, 1.44f), .08f, .1f, wood * .85f); b.Tube(bronze * .72f, 10, (P(0, .19f, 1.32f), .056f, .066f), (P(0, .197f, 1.42f), .05f, .06f), (P(0, .205f, 1.5f), .03f, .05f), (P(0, .213f, 1.57f), .008f, .03f)); foreach (float y in new[] { -.03f, .0f, .03f }) b.At(0, 0, 0).Slab(P(-.05f, .2f + y, 1.4f), P(.05f, .2f + y, 1.4f), P(.03f, .206f + y, 1.555f), P(-.03f, .206f + y, 1.555f), .009f, P(0, .1f, 1.4f), bronze * .8f, bronze * .6f); foreach (float z in new[] { 1.12f, 1.28f }) b.At(0, .13f + (z - 1) * .06f, z).Box(.092f, .115f, .03f, Iron * .55f); foreach (int s in Sides) for (int i = 0; i < (fine ? 6 : 0); i++) { var p = V3.Mix(l.At(.97f, .95f, s), P(s * .04f, .24f, 1.34f), (i + .5f) / 6); b.At(p.X, p.Y - .02f * MathF.Sin(i * .52f), p.Z, 20, i % 2 * 60).Blob(.007f, .014f, .014f, Iron * .6f, 0, 0, 5); }
            // Augen am Bug
            foreach (int s in Sides) { var p = l.Side(.93f, .24f, s); float yaw = s * 58; b.Group(p.X + s * .012f, p.Y, p.Z, yaw); b.At(0, 0, 0).Blob(.055f, .034f, .008f, white, 0, 0, 10); b.At(0, 0, .006f).Blob(.024f, .026f, .008f, new Rgb(0x2C6E8E), 0, 0, 9); b.At(0, 0, .012f).Blob(.012f, .014f, .006f, Dark, 0, 0, 7); b.At(0, .038f, .002f).Box(.12f, .012f, .012f, Dark); b.Group(); }
            // Zwei Reihen Riemen: die untere kommt aus Pforten, die obere bedienen die Ruderer an Deck
            foreach (int s in Sides) for (int i = 0; i < 7; i++) { float z = -.76f + .215f * i; var p = l.Side(l.U(z), .15f, s); b.At(p.X + s * .012f, .125f, z, s * 90).Box(.06f, .05f, .014f, Dark); if (fine) b.At(p.X + s * .016f, .17f, z, s * 90).Box(.075f, .012f, .018f, wood * .6f); }
            Oars(b, P(.4f, .15f, 0), -.76f, .215f, 7, .34f, .44f, .1f, Shaft * .95f, paint); Rowers(m, b, P(.4f, .33f, 0), -.65f, .215f, 6, .56f, .3f, deck, .1f, .48f, Shaft, white, q => (q % 4) switch { 0 => team * .9f, 1 => Linen * .9f, 2 => new Rgb(0xA08A62, Mat.Cloth), _ => new Rgb(0x8E4A38, Mat.Cloth) }, v, true);
            // Schilde über den Riemen
            foreach (int s in Sides) for (int i = 0; i < 7; i++) { float z = -.76f + .215f * i + .05f; var p = l.At(l.U(z), 1, s); b.Group(p.X + s * .03f, p.Y + .03f, p.Z, s * 90); if (fine) { Shield(b, 0, 0, 0, .07f, i % 2 == 0 ? white : paint); } else b.At(0, 0, 0, 0, 90).Cone(.07f, .05f, .03f, 6, i % 2 == 0 ? white : paint); b.Group(); }
            // Achterdeck mit Baldachin, geschwungener Heckzier und Feldzeichen
            const float poop = .4f; b.At(0, 0, 0); for (int i = 0; i < 5; i++) { float z = -1.14f + .08f * i, x = l.Side(l.U(z), poop, 1).X * .96f; b.Beam(P(-x, poop, z), P(x, poop, z), .076f, .022f, Pine * (.85f + .1f * (i % 2))); } foreach (int s in Sides) foreach (float z in new[] { -1.16f, -.82f }) b.Limb(P(s * .25f, poop, z), P(s * .25f, poop + .4f, z), .014f, .012f, gold * .9f, 6);
            b.Sheet(8, 3, (u, w) => { float a = MathF.PI * u; return P(MathF.Cos(a) * .29f, poop + .39f + MathF.Sin(a) * .19f, -1.22f + .46f * w); }, team, team * .7f); for (int i = 0; i < 9; i++) { float a = MathF.PI * i / 8; if (fine) foreach (float z in new[] { -1.225f, -.755f }) b.At(MathF.Cos(a) * .29f, poop + .39f + MathF.Sin(a) * .19f, z).Blob(.016f, .016f, .016f, gold, 0, 0, 6); } b.At(0, 0, 0);
            foreach (float x in new[] { -.05f, 0, .05f }) { V3 p = tail + P(x * .4f, 0, 0); for (int i = 1; i <= (fine ? 7 : 3); i++) { float t = i / (fine ? 7f : 3f); var q = tail + P(x * (.4f + 1.8f * t), .34f * MathF.Sin(t * 1.9f), -.06f + .3f * t * t - .1f * t); b.Limb(p, q, .022f - .012f * t, .021f - .012f * t, x == 0 ? gold : paint, 6); p = q; } }
            b.At(0, 0, 0).Limb(P(-.2f, poop, -.78f), P(-.2f, 1.18f, -.78f), .011f, .009f, gold * .9f, 6); b.FlagCloth(P(-.2f, .94f, -.775f), .24f, .24f, team, gold.As(Mat.Cloth), true); b.Beam(P(-.33f, .95f, -.775f), P(-.07f, .95f, -.775f), .016f, .016f, gold * .9f); b.At(-.2f, 1.2f, -.78f).Blob(.03f, .035f, .014f, gold, 0, 0, 8);
            // Lateinsegel
            Mast(b, mast, deck, 1.58f, .034f); foreach (int s in Sides) foreach (float z in new[] { -.12f, -.3f }) Line(b, P(0, 1.48f, mast), l.At(l.U(mast + z), 1, s), 0, .006f, Tar); Line(b, P(0, 1.52f, mast), P(0, .5f, .92f), 0, .006f, Tar); Lateen(m, b, P(.045f, .66f, .92f), P(.045f, 1.95f, -.6f), P(.045f, .62f, -.62f), .24f, 9, i => i == 2 || i == 6 ? gold.As(Mat.Cloth) * .95f : i % 2 == 0 ? team : SailWhite, .024f); Streamer(m, b, P(0, 1.61f, mast), .4f, .09f, team);
            foreach (int s in Sides) { if (s < 0) { b.At(0, 0, 0).Limb(P(-.33f, .62f, -.94f), P(-.4f, -.02f, -1.06f), .015f, .015f, Pine, 6); b.Slab(P(-.39f, .06f, -1.02f), P(-.395f, .06f, -1.09f), P(-.41f, -.2f, -1.18f), P(-.405f, -.2f, -1.05f), .015f, P(0, 0, -1.1f), Pine * .95f, Pine * .7f); continue; } b.Bone = Spars.Rudder; b.At(0, 0, 0).Limb(P(.33f, .64f, -.93f), P(.4f, -.02f, -1.06f), .015f, .015f, Pine, 6); b.Slab(P(.39f, .06f, -1.02f), P(.395f, .06f, -1.09f), P(.41f, -.2f, -1.18f), P(.405f, -.2f, -1.05f), .015f, P(0, 0, -1.1f), Pine * .95f, Pine * .7f); b.Limb(P(.33f, .62f, -.935f), P(.14f, .64f, -.92f), .01f, .008f, Pine * 1.1f, 6); b.Bone = Spars.Hull; }
            // Vorderkastell mit Feuerrohr: Kessel über der Glut, Pumpe, drehbares Rohr mit Löwenkopf
            Castle(b, .74f, 1.16f, .56f, .36f, .4f, .11f, wood * 1.05f, paint, 3, .28f, l); b.At(0, .4f, .84f).Lathe(12, bronze, 1, 1, (0, .03f), (.075f, .03f), (.095f, .08f), (.09f, .14f), (.05f, .18f), (.02f, .2f), (0, .2f)); b.At(0, .4f, .84f).Lathe(9, Iron * .5f, 1, 1, (.09f, 0), (.1f, .01f), (.085f, .05f), (.06f, .05f)); b.At(0, .405f, .84f).Cone(.07f, .06f, .02f, 8, new Rgb(0xFF7A2C, Mat.Glow)); b.At(0, 0, 0).Limb(P(0, .55f, .86f), P(0, .56f, .98f), .016f, .016f, bronze * .9f, 7);
            b.At(0, .42f, 1.1f).Lathe(9, Iron * .6f, 1, 1, (.05f, 0), (.03f, .03f), (.024f, .13f), (0, .13f)); b.Bone = Spars.Gun; b.At(0, 0, 0).Tube(bronze, 10, (P(0, .56f, .98f), .026f, .026f), (P(0, .565f, 1.14f), .03f, .03f), (P(0, .575f, 1.3f), .024f, .024f), (P(0, .585f, 1.42f), .03f, .03f), (P(0, .59f, 1.5f), .046f, .042f), (P(0, .592f, 1.545f), .036f, .03f)); foreach (float z in new[] { 1.06f, 1.22f, 1.36f }) b.Limb(P(0, .566f + (z - 1.1f) * .06f, z - .01f), P(0, .566f + (z - 1.1f) * .06f, z + .01f), .035f, .035f, gold, 9);
            for (int i = 0; i < (fine ? 9 : 0); i++) { float a = i * .698f; b.Limb(P(MathF.Cos(a) * .035f, .588f + MathF.Sin(a) * .035f, 1.44f), P(MathF.Cos(a) * .068f, .588f + MathF.Sin(a) * .068f, 1.41f), .013f, .005f, gold, 5); } foreach (int s in Sides) { b.At(s * .022f, .612f, 1.51f).Blob(.008f, .008f, .008f, Dark, 0, 0, 5); b.At(0, 0, 0).Limb(P(s * .02f, .57f, 1.0f), P(s * .09f, .6f, .94f), .009f, .009f, wood * .7f, 6); } b.At(0, .585f, 1.555f).Blob(.018f, .016f, .012f, new Rgb(0xFFA040, Mat.Glow), 1, .2f, 7); b.Bone = Spars.Hull; m.Fire.Add(P(0, .585f, 1.58f)); m.Smoke.Add(P(0, .6f, .84f));
            int o = Person(m, Linen, team, v, sleeves: 0, arms: Linen, beard: true); Mantle(b, o, team, team * .5f, .4f, .26f); Belted(b, o); Gear(b, o, v); int c1 = Person(m, Leather * .9f, team, v + 1, sleeves: 1, plate: 1, hat: 0); Belted(b, c1); On(b, c1 + Bones.Head); Helmet(b, .79f, bronze, 0); Mantle(b, c1, team, team * .5f, .26f, .24f);
            m.Rig.Berth[0] = Xf.Move(.08f, poop + .012f, -1.0f); m.Rig.Berth[1] = Xf.Move(0, .4f, .98f); m.Rig.Tiller = P(.16f, .64f, -.92f); m.Height = 1.6f;
        }
    }
}
