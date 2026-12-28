using System;
using System.Collections.Generic;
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
            for (int i = 0; i < panels; i++) { float u0 = i / (float)panels, w = 1f / panels; var col = dye(i); if (fine) foreach (bool front in new[] { true, false }) b.Shell(4, 9, (u, v) => F(u0 + w * Seam(u), v), (u, v) => col * (Worn(u0 + w * u, v, u) * (front ? 1 : .90f)), front); else b.Sheet(2, 5, (u, v) => F(u0 + w * u, v), col * .95f, col * .86f); }
            if (fine) { for (int i = 0; i < 12; i++) { b.Limb(F(i / 12f, 1), F((i + 1) / 12f, 1), .008f, .008f, Hemp, 4); b.Limb(F(1, i / 12f), F(1, (i + 1) / 12f), .008f, .008f, Hemp, 4); } }
            b.Weigh = null; b.Bone = Spars.Yard; Pole(b, a - along * .06f, e + along * .05f, .42f, r, .46f, Spar * .90f); if (fine) for (int i = 0; i <= panels; i++) { float q = .02f + .96f * i / panels, d = q < .42f ? (.42f - q) / .42f : (q - .42f) / .58f; Woold(b, V3.Mix(a, e, q), along, r * (1 - .54f * MathF.Pow(d, 1.7f)), 2, r * .26f); }
            var cross = V3.Mix(a, e, (J.Z - a.Z) / (e.Z - a.Z)); foreach (int i in new[] { -1, 0, 1 }) Noose(b, P(cross.X / 2, cross.Y + i * .013f, J.Z), P(cross.X / 2 + r + .012f, 0, 0), P(0, 0, .036f), .0062f, Hemp * (.74f + .07f * i)); foreach (int i in Sides) Woold(b, cross + along * (.05f * i), along, r, 3, r * .26f, Hemp * .82f); b.At(0, 0, 0); b.Bone = Spars.Hull;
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
                    float z = z0 + step * i; int look = v * 7 + i * 2 + (q > 0 ? 1 : 0); var c = tunic(look); Hand(b, P(q * grip, deck, z + .3f * size), 180, size, c, Leather, look, plain, s, W);
                }
            // Duchten quer durchs Schiff
            for (int i = 0; i < n; i++) Thwart(b, deck + bank - .022f, z0 + step * i + .3f * size, oar.X * .93f, .085f, Pine * (.68f + .1f * (i % 2)));
        }

        // ------------------------------------------------------------ Brander
        static void Brander(Model m, MeshData b, Rgb team, int v)
        {
            var l = new Lines { Length = 1.58f, Beam = .68f, Draft = .11f, Free = .22f, Bow = .17f, Stern = .13f, RakeBow = .2f, RakeStern = .06f, Fore = 2.2f, Aft = 2.9f, Taper = .8f, Round = .5f }; bool fine = !MeshData.Coarse; const float floor = .08f, mast = .34f; var yard = P(0, 1.08f, mast + .034f); var paint = Painted(team); var old = new Rgb(0x6E5844, Mat.Timber);
            Vessel(m, yard, P(.2f, .33f, -.76f), P(.32f, .25f, 0), .12f, P(0, 0, 0), P(0, 1.26f, mast), P(0, 0, 0), P(0, 0, 0), .56f);
            Strakes(b, l, 7, old, j => j == 6 ? paint * .8f : j == 2 || j == 4 ? old * .8f : null); Inside(b, l, floor, old * .8f, 9); Deck(b, l, floor, .012f, .988f, old * .8f); Rail(b, l, .036f, .026f, old * .7f); Stem(b, l, true, .04f, .055f, .1f, Pitch * 1.4f); Stem(b, l, false, .04f, .055f, .05f, Pitch * 1.4f);
            // Aufgenagelte Flicken
            if (fine) foreach (var (z, y, s) in new[] { (.28f, .14f, 1), (-.3f, .1f, 1), (-.1f, .16f, -1), (.42f, .17f, -1) }) { var p = l.Side(l.U(z), y, s); b.At(p.X + s * .012f, y - .05f, z, s * 88).Box(.17f, .1f, .014f, Pine * .8f); foreach (int a in Sides) foreach (float h in new[] { .02f, .08f }) b.At(p.X + s * .022f, y - .05f + h, z + a * .065f).Blob(.007f, .007f, .007f, Iron, 0, 0, 5); }
            Mast(b, mast, floor, 1.22f, .025f); Shrouds(b, l, P(0, 1.12f, mast), mast - .06f, .1f, 2, false); Line(b, P(0, 1.14f, mast), l.At(.985f, 1, 1) + P(0, .08f, 0), 0, .0055f, Tar); Line(b, P(0, 1.14f, mast), P(0, l.Sheer(.02f), -.8f), 0, .0055f, Tar);
            var soot = new Rgb(0x8C7C66, Mat.Cloth); var f = Square(b, yard, .62f, .72f, .62f, .12f, 5, i => i % 2 == 0 ? soot : soot * .86f, .016f, .018f); var hold = Weight(yard, .62f, .72f, .62f); Mark(b, f, hold, .16f, .3f, .34f, .52f, soot * 1.2f); Mark(b, f, hold, .6f, .55f, .76f, .74f, team * .75f); Mark(b, f, hold, .5f, .16f, .64f, .3f, soot * .7f); Sheets(m, b, yard, .62f, .72f, .62f, .02f, -.5f, .27f, .28f); Streamer(m, b, P(0, 1.24f, mast), .34f, .08f, team);
            // Reisigbündel über Kreuz, Stroh und Pechfässer dazwischen
            var twig = new Rgb(.215f, .152f, .100f, Mat.Timber); var bare = new Rgb(.330f, .292f, .238f, Mat.Timber);
            void Bundle(V3 c, float yaw, float pitch, float len, float r, int seed)
            {
                b.Group(c.X, c.Y, c.Z, yaw); if (!fine) { b.At(0, 0, 0).Limb(P(0, -pitch * len / 2, -len / 2), P(0, pitch * len / 2, len / 2), r, r * .9f, twig, 6); b.Group(); return; }
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 2.4f, q = r * MathF.Sqrt((i + .5f) / 16), e = MeshData.Hash(seed, i), g = MeshData.Hash(seed, i + 30), k = r * (.115f + .095f * g); V3 o = P(MathF.Cos(a) * q, MathF.Sin(a) * q, 0), p0 = o * 1.18f + P(0, -pitch * len / 2, -len * (.42f + .15f * e)), p1 = o * .86f + P(.010f * (g - .5f), .008f * (e - .5f), 0), p2 = o * 1.38f + P(.03f * (e - .5f), pitch * len / 2 + .016f * (g - .5f), len * (.43f + .16f * g)); var d = Rgb.Mix(twig, bare, g * g) * (.68f + .75f * e);
                    b.At(0, 0, 0).Tube(d, 5, (p0, k, k), (p1, k * .90f, k * .90f), (p2, k * .45f, k * .45f)); if (i % 2 == 0) { var f = V3.Mix(p1, p2, .35f + .3f * e); b.Limb(f, f + P(MathF.Cos(a) * .030f, MathF.Sin(a) * .030f + .006f, len * .13f), k * .42f, k * .16f, d * 1.1f, 4); }
                }
                foreach (float z in new[] { -.25f, .22f }) foreach (int s in Sides) Noose(b, P(0, z * pitch * len, z * len + s * .0045f), P(r * .99f, .004f * s, 0), P(0, r * .99f, 0), .0036f, Hemp * .66f); b.Group();
            }
            for (int i = 0; i < 4; i++) Bundle(P(0, floor + .06f, -.36f + .15f * i), 84 + 5 * (i % 3), 0, .44f, .055f, i); for (int i = 0; i < 3; i++) Bundle(P(-.12f + .12f * i, floor + .165f, -.14f), 4 * (i - 1), .06f, .56f, .055f, 10 + i); for (int i = 0; i < 2; i++) Bundle(P(0, floor + .26f, -.24f + .2f * i), 78 + 16 * i, .1f, .4f, .05f, 20 + i); Bundle(P(.03f, floor + .33f, -.12f), 26, .22f, .4f, .045f, 30);
            if (fine) for (int i = 0; i < 16; i++) { float a = MeshData.Hash(i, 41) * 6.28f, x = (MeshData.Hash(i, 42) - .5f) * .4f, z = -.14f + (MeshData.Hash(i, 43) - .5f) * .5f; b.At(0, 0, 0).Limb(P(x, floor + .1f + .1f * MeshData.Hash(i, 44), z), P(x + MathF.Cos(a) * .1f, floor + .17f + .13f * MeshData.Hash(i, 45), z + MathF.Sin(a) * .1f), .006f, .003f, Straw * (.8f + .3f * MeshData.Hash(i, 46)), 3); }
            var tar = new Rgb(.012f, .010f, .009f, Mat.Leather); foreach (var (x, z, r) in new[] { (-.2f, .16f, .07f), (.2f, .13f, .07f), (.0f, .52f, .062f), (-.17f, -.5f, .06f) }) { float y = floor; Barrel(b, x, y, z, r, r * 2.3f); b.At(x, y + r * 2.3f * .945f, z).Lathe(13, tar, 1, 1, (r * .725f, 0), (r * .5f, .0012f), (0, .0015f)); b.At(0, 0, 0); if (fine) for (int i = 0; i < 3; i++) { float a = i * 2.2f + x * 9; b.At(0, 0, 0).Limb(P(x + MathF.Cos(a) * r * .98f, y + r * 2.3f, z + MathF.Sin(a) * r * .98f), P(x + MathF.Cos(a) * r * 1.1f, y + r * (1.1f + .3f * i), z + MathF.Sin(a) * r * 1.1f), .012f, .006f, tar, 5); } }
            // Enterhaken am Bug, damit er am Ziel hängen bleibt
            foreach (int s in Sides) { V3 p = l.At(.93f, .95f, s), q = p + P(s * .1f, .1f, .24f); b.At(0, 0, 0).Limb(p, q, .013f, .011f, Pine, 6); foreach (int a in new[] { 0, 1, 2 }) { float t = a * 2.09f; var c = q + P(MathF.Cos(t) * .045f, MathF.Sin(t) * .045f, .03f); b.Limb(q, c, .009f, .008f, Iron * .55f, 5); b.Limb(c, c + P(MathF.Cos(t) * .012f, MathF.Sin(t) * .012f, -.045f), .008f, .003f, Iron * .55f, 4); } }
            // Feuerkorb am Heck
            b.At(0, 0, 0).Limb(P(-.16f, .3f, -.72f), P(-.18f, .62f, -.78f), .011f, .01f, Iron * .5f, 6); b.At(-.18f, .62f, -.78f).Lathe(8, Iron * .5f, 1, 1, (.0f, 0), (.03f, 0), (.052f, .06f), (.044f, .06f), (.026f, .01f), (0, .01f)); b.Group(-.18f, .648f, -.78f, 20, .52f); Coals(b, 0, 0, 0, .070f, .070f, fine ? 9 : 3, 5); b.Group(); b.Flame(-.18f, .662f, -.78f, .120f, .230f); m.Fire.Add(P(-.18f, .7f, -.78f)); m.Smoke.Add(P(0, .44f, -.12f));
            b.Bone = Spars.Rudder; b.At(0, 0, 0).Limb(P(.15f, .5f, -.58f), P(.24f, .0f, -1.0f), .013f, .012f, Pine, 6); Palm(b, P(.236f, .02f, -.985f), P(.272f, -.16f, -1.13f), P(0, .62f, -.78f), .042f, .009f, Pine.As(Mat.Timber), Pine.As(Mat.Timber) * .9f); b.Bone = Spars.Hull;
            Firemen(m, team, v);
            m.Rig.Berth[0] = Xf.Move(.06f, floor, -.62f); m.Rig.Berth[1] = Xf.Move(.02f, floor + .02f, .3f); m.Rig.Tiller = P(.155f, .46f, -.6f); m.Height = 1.15f;
        }

        // ------------------------------------------------------------ Donnerkogge
        /// <summary>Donnerrohr aus geschmiedeten Stäben unter dicht gesetzten Reifen: hinten die engere Pulverkammer, vorn der Mündungswulst.</summary>
        static void Ordnance(MeshData b, V3 at, float k, Rgb iron)
        {
            var p = new List<(float s, float r, Rgb c)>(); void R(float s, float r, float tone) => p.Add((s * k, r * k, iron * tone)); foreach (var (s, r) in new[] { (-.100f, 0f), (-.095f, .022f), (-.070f, .032f), (-.045f, .020f), (-.032f, .062f), (-.020f, .090f) }) R(s, r, .9f); int n = MeshData.Coarse ? 3 : 13; for (int i = 0; i < n; i++)
            {
                float s = i * .94f / n, w = .94f / n, r = s < .30f ? .098f : .122f - .020f * (s - .30f); if (i % 5 == 4) r += .012f; float tone = .84f + .34f * MeshData.Hash(i, 97); R(s, r - .013f, .42f); R(s + w * .14f, r, tone); R(s + w * .80f, r, tone * .92f); R(s + w * .94f, r - .013f, .42f);
            }
            R(.945f, .112f, .5f); R(.955f, .136f, 1.1f); R(.995f, .136f, 1.15f); R(1.004f, .126f, .9f); R(1.005f, .070f, .5f); R(.90f, .066f, .10f); R(.86f, 0, .05f); b.At(0, 0, 0).Spun(at - P(0, 0, .28f * k), P(0, .052f, .9986f), 16, p.ToArray()); b.At(0, 0, 0).Limb(at - P(.17f * k, 0, 0), at + P(.17f * k, 0, 0), .035f * k, .035f * k, iron, 9);
        }
        static void GreatCog(Model m, MeshData b, Rgb team, int v)
        {
            var l = new Lines { Length = 2.4f, Beam = 1.06f, Draft = .24f, Free = .46f, Bow = .2f, Stern = .2f, RakeBow = .32f, RakeStern = .1f, Fore = 2.6f, Aft = 3.2f, Taper = .7f, Round = .42f }; bool fine = !MeshData.Coarse; const float deck = .27f, mast = .06f, plat = .82f; var yard = P(0, 2.14f, mast + .065f); var paint = Painted(team); var dark = new Rgb(0x76502F, Mat.Timber); var white = Chalk;
            Vessel(m, yard, P(0, .54f, -1.27f), P(.45f, .4f, 0), .1f, P(0, plat + .27f, 1.02f), P(0, 2.76f, mast), P(0, plat, 1.02f), P(0, 0, 0), .52f);
            Strakes(b, l, 10, dark, j => j == 9 ? paint : j == 8 ? white * .9f : j == 7 ? paint : null); Inside(b, l, deck, dark, 13); Deck(b, l, deck, .012f, .988f, Pine * .82f); Rail(b, l, .05f, .04f, dark * .7f); foreach (float t in new[] { .52f, .66f }) Rail(b, l, .034f, .045f, dark * .55f, t, .018f); Stem(b, l, true, .062f, .08f, .16f, DarkWood); Stem(b, l, false, .062f, .08f, .04f, DarkWood);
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
            var boat = new Lines { Length = .62f, Beam = .24f, Draft = .06f, Free = .05f, Bow = .05f, Stern = .03f, RakeBow = .06f, RakeStern = .02f, Fore = 2.2f, Aft = 3f, Taper = .8f, Round = .55f }; b.Group(-.02f, deck + .1f, .42f, 90); foreach (int s in Sides) for (int j = 0; j < 3; j++) { float t0 = j / 3f; b.Shell(fine ? 10 : 4, 1, (u, w) => boat.At(u, t0 + w / 3f, s), (u, w) => (j == 2 ? paint : Pine) * (.8f + .2f * w), s > 0); } Inside(b, boat, -.02f, Pine * .7f, 0); foreach (float z in new[] { -.1f, .1f }) b.At(0, .015f, z).Box(.2f, .012f, .05f, Pine * .62f); b.Group();
            // Bugspriet mit Anker
            b.At(0, 0, 0).Limb(P(0, .78f, 1.2f), P(0, 1.16f, 1.92f), .03f, .018f, Pine * .9f, 8); Line(b, P(0, 1.14f, 1.88f), P(0, 2.5f, mast), 0, .007f, Tar); Line(b, P(0, .95f, 1.55f), P(0, .2f, 1.36f), 0, .006f, Tar); foreach (int s in Sides) Anchor(b, l.At(.9f, .84f, s) + P(s * .07f, -.02f, 0), 1.05f, s * 24);
            Mast(b, mast, deck, 2.72f, .048f); Shrouds(b, l, P(0, 2.34f, mast), mast - .02f, .1f, 6, true); Line(b, P(0, 2.36f, mast), P(0, plat + .2f, -1.0f), 0, .007f, Tar); Nest(b, 2.32f, mast, .135f, dark * 1.1f, paint);
            const float T0 = 1.36f, F0 = 1.54f, D0 = 1.12f; var f = Square(b, yard, T0, F0, D0, .27f, 9, i => i % 2 == 0 ? SailWhite : team, .031f, .034f); var hold = Weight(yard, T0, F0, D0); Sheets(m, b, yard, T0, F0, D0, .04f, -1.04f, .42f, plat + .02f);
            // Sonne mit geschwungenen Strahlen
            var gold = new Rgb(0xC9983A, Mat.Cloth); var rim = SailWhite * 1.02f; Disc(b, f, hold, .5f, .5f, .36f, T0 * 1.06f, D0, rim); for (int i = 0; i < 12; i++) Ray(b, f, hold, .5f, .5f, i * .5236f, .17f, .34f, .04f, i % 2 == 0 ? .16f : -.16f, T0 * 1.06f, D0, i % 2 == 0 ? gold : team); Disc(b, f, hold, .5f, .5f, .18f, T0 * 1.06f, D0, gold, 0, .015f);
            // Besanmast mit festgemachtem Lateinsegel
            const float mz = -.94f; Mast(b, mz, plat, 2.0f, .028f); { V3 a = P(.03f, 1.2f, mz + .42f), e = P(.03f, 2.04f, mz - .4f); b.At(0, 0, 0).Limb(a, e, .017f, .011f, Pine * .85f, 7); int n = fine ? 9 : 3; for (int i = 0; i < n; i++) { V3 p = V3.Mix(a, e, .08f + .84f * i / n), q = V3.Mix(a, e, .08f + .84f * (i + 1f) / n); p.Y -= .034f; q.Y -= .034f; float r = .03f + .016f * MathF.Sin(MathF.PI * (i + .5f) / n); b.Limb(p, q, r, r, i % 2 == 0 ? team : SailWhite, 8); if (fine) b.Limb(p + (q - p) * -.05f, p + (q - p) * .08f, r * 1.12f, r * 1.12f, Hemp, 7); } } foreach (int s in Sides) Line(b, P(0, 1.86f, mz), P(s * .42f, plat + .15f, mz - .12f), 0, .006f, Tar); Line(b, P(0, 1.9f, mz), P(0, 2.3f, mast), 0, .005f, Tar);
            Streamer(m, b, P(0, 2.76f, mast), 1.05f, .15f, team); SternRudder(b, P(0, .54f, -1.27f), .24f, .23f, .34f, dark * .85f);
            // Drehbare Lafette mit Donnerrohr
            b.Bone = Spars.Load; b.At(0, plat, 1.02f).Lathe(12, dark * .9f, 1, 1, (0, 0), (.15f, 0), (.14f, .05f), (.06f, .07f), (.05f, .16f), (0, .16f)); foreach (int s in Sides) b.At(0, 0, 0).Beam(P(s * .09f, plat + .14f, 1.02f), P(s * .1f, plat + .29f, 1.02f), .03f, .07f, Iron * .5f); b.At(0, plat + .13f, 1.02f).Box(.22f, .035f, .09f, Iron * .5f); b.Bone = Spars.Gun; Ordnance(b, P(0, plat + .27f, 1.02f), .78f, Iron * .40f); b.Bone = Spars.Hull;
            Gunners(m, team, v);
            m.Rig.Berth[0] = Xf.Move(.24f, plat, .98f); m.Rig.Berth[1] = Xf.Move(-.2f, plat, .84f); m.Smoke.Add(P(0, plat + .3f, 1.0f)); m.Height = 2.5f;
        }

        // ------------------------------------------------------------ Langschiff
        /// <summary>Drachenkopf auf dem Vordersteven: Hals, Maul mit Zähnen, Augen, Mähne aus Locken.</summary>
        static void DragonHead(MeshData b, V3 at, float k, Rgb wood, Rgb gold, Rgb red)
        {
            bool fine = !MeshData.Coarse; wood = wood.As(Mat.Timber); b.At(0, 0, 0); V3 Q(float y, float z, float x = 0) => at + P(x * k, y * k, z * k); (V3 p, float a, float b) R(float y, float z, float a, float c, float x = 0) => (Q(y, z, x), a * k, c * k);
            var neck = Rounded(new[] { R(-.34f, -.10f, .036f, .060f), R(-.18f, -.05f, .034f, .058f), R(-.02f, -.045f, .034f, .056f), R(.12f, 0, .039f, .058f), R(.20f, .065f, .044f, .054f), R(.217f, .125f, .041f, .046f), R(.213f, .172f, .030f, .032f), R(.206f, .200f, .012f, .014f) }, 4); b.Tube(wood, 12, neck); Knotwork(b, neck, .04f, .45f, 5, .0058f * k, .62f, Ochre * 1.05f); foreach (float t in new[] { .028f, .48f }) if (fine) Collar(b, neck, t, .011f * k, 1.13f, Ochre * 1.15f);
            // Ober- und Unterkiefer mit eingerollten Lefzen, dazwischen Zunge und Zähne
            Carved(b, wood * 1.06f, 10, 3, R(.216f, .075f, .022f, .018f), R(.230f, .125f, .038f, .032f), R(.237f, .19f, .033f, .026f), R(.244f, .25f, .027f, .022f), R(.262f, .31f, .024f, .021f), R(.292f, .338f, .015f, .015f), R(.312f, .320f, .009f, .010f), R(.302f, .300f, .004f, .005f)); Carved(b, wood * .95f, 9, 3, R(.190f, .045f, .026f, .020f), R(.172f, .105f, .035f, .022f), R(.146f, .18f, .027f, .015f), R(.134f, .25f, .019f, .011f), R(.128f, .295f, .012f, .009f), R(.108f, .305f, .006f, .007f), R(.100f, .288f, .003f, .004f)); Carved(b, red, 6, 2, R(.186f, .12f, .020f, .008f), R(.180f, .22f, .015f, .006f), R(.196f, .30f, .010f, .005f), R(.224f, .355f, .004f, .003f));
            if (fine) foreach (int s in Sides)
                {
                    for (int i = 0; i < 6; i++) { float z = .165f + .026f * i, len = i == 5 ? .036f : .019f + .005f * (i % 2); b.Limb(Q(.224f + .003f * i, z, s * (.026f - .0012f * i)), Q(.224f + .003f * i - len, z + .004f, s * (.0245f - .0012f * i)), .0048f * k, .0007f, Bone, 5); if (i is > 0 and < 5) b.Limb(Q(.150f - .003f * i, z, s * (.020f - .0014f * i)), Q(.170f - .003f * i, z + .003f, s * (.019f - .0014f * i)), .0040f * k, .0007f, Bone, 5); }
                    // Auge unter einer Braue, die hinter dem Kopf ausläuft, und Nüster
                    Orb(b, Q(.247f, .112f, s * .037f), P(s, .10f, .16f).Normalized(), .0200f * k, Ochre * 1.1f, new Rgb(.030f, .022f, .016f, Mat.Leather)); Carved(b, wood * 1.18f, 7, 2, R(.258f, .182f, .007f, .006f, s * .029f), R(.274f, .145f, .012f, .010f, s * .036f), R(.280f, .100f, .013f, .011f, s * .040f), R(.268f, .055f, .011f, .010f, s * .043f), R(.240f, .030f, .008f, .008f, s * .045f), R(.226f, .050f, .003f, .003f, s * .045f)); b.At(at.X + s * .016f * k, at.Y + .278f * k, at.Z + .300f * k).Blob(.0065f * k, .0055f * k, .0085f * k, Dark, 0, 0, 6); b.At(0, 0, 0);
                }
            // Ohren und Locken der Mähne
            foreach (int s in Sides) Carved(b, wood, 6, 2, R(.250f, .065f, .014f, .017f, s * .028f), R(.300f, .010f, .013f, .018f, s * .043f), R(.335f, -.050f, .003f, .004f, s * .050f)); int locks = fine ? 9 : 4; for (int i = 0; i < locks; i++) { float t = i / (locks - 1f); var q = Slice(neck, .60f - .52f * t); var back = q.up.Z < 0 ? q.up : q.up * -1; Curl(b, q.p + back * (q.b * .55f), back, (q.along + P(0, .5f, 0)).Normalized(), (.150f - .040f * t) * k, (.030f - .007f * t) * k, .58f, 4.4f, i % 2 == 0 ? wood * 1.12f : Ochre * 1.05f); }
        }
        static void DragonBoat(Model m, MeshData b, Rgb team, int v)
        {
            var l = new Lines { Length = 2.3f, Beam = .7f, Draft = .09f, Free = .19f, Bow = .36f, Stern = .32f, RakeBow = .16f, RakeStern = .12f, Fore = 2.3f, Aft = 2.4f, Taper = .95f, Round = .55f, Curve = 5 }; bool fine = !MeshData.Coarse; const float deck = .05f, mast = .05f; var yard = P(0, 1.42f, mast + .047f); var paint = Painted(team); var wood = new Rgb(0x7E5836, Mat.Timber); var gold = new Rgb(.560f, .360f, .100f, Mat.Metal); var white = Chalk;
            Vessel(m, yard, P(.33f, .26f, -.82f), P(.35f, .2f, 0), .12f, P(0, 0, 0), P(0, 1.66f, mast), P(0, 0, 0), P(0, 0, 0), .55f);
            Strakes(b, l, 7, wood, j => j == 6 ? Ochre : j == 5 ? paint : null); Inside(b, l, deck, wood, 14); Deck(b, l, deck, .012f, .988f, Pine * .74f); Rail(b, l, .034f, .026f, wood * .7f); var head = Stem(b, l, true, .046f, .07f, .16f, wood * .85f); var tail = Stem(b, l, false, .046f, .07f, .14f, wood * .85f);
            DragonHead(b, head + P(0, .05f, .03f), 1.05f, wood * 1.1f, gold, new Rgb(0xB03A28, Mat.Cloth));
            // Schwanz: eingerollte Spirale
            { var up = l.At(0, 1, 1) - l.At(0, .9f, 1); up.X = 0; var roll = Volute(tail, up.Normalized(), .118f, .026f, .85f, 7.9f, .031f, .012f, fine ? 42 : 7); b.At(0, 0, 0).Tube(wood * .85f, 10, roll); if (fine) foreach (float t in new[] { .075f, .20f, .33f, .47f }) Collar(b, roll, t, .0085f, 1.14f, Ochre * 1.1f); var tip = roll[roll.Length - 1].p; b.At(tip.X, tip.Y, tip.Z).Blob(.019f, .019f, .019f, gold, 0, 0, 9); b.At(0, 0, 0); }
            // Schildreihe am Dollbord, abwechselnd in Spielerfarbe
            foreach (int s in Sides) for (int i = 0; i < 9; i++) { float z = -.78f + .19f * i; var p = l.At(l.U(z), .93f, s); float yaw = MathF.Atan2(l.Half(l.U(z - .05f)) - l.Half(l.U(z + .05f)), .1f) * 57.3f; b.Group(p.X + s * .032f, p.Y + .012f, p.Z, s * (90 - yaw)); var c = i % 3 == 0 ? paint : i % 3 == 1 ? white : new Rgb(.040f, .034f, .030f, Mat.Leather); if (fine) Targe(b, .092f, c, i % 3 == 1 ? paint : white, new[] { 1, 0, 3, 2 }[(i + (s > 0 ? 1 : 0)) % 4], false); else b.At(0, 0, 0, 0, 90).Cone(.092f, .06f, .035f, 7, c); b.Group(); }
            Rowers(m, b, P(.35f, .23f, 0), -.66f, .235f, 6, .5f, .2f, deck, .1f, .5f, Shaft, paint, q => (q % 5) switch { 0 => team, 1 => new Rgb(0x8A7A5E, Mat.Cloth), 2 => new Rgb(0x5E6E72, Mat.Cloth), 3 => new Rgb(0x7A4A34, Mat.Cloth), _ => Linen * .72f }, v);
            Mast(b, mast, deck, 1.62f, .032f); Shrouds(b, l, P(0, 1.48f, mast), mast - .1f, .12f, 2, false); Line(b, P(0, 1.52f, mast), l.At(.97f, 1, 1) * 1f + P(0, .02f, 0), 0, .006f, Tar); Line(b, P(0, 1.52f, mast), l.At(.03f, 1, 1), 0, .006f, Tar);
            const float T0 = 1.18f, F0 = 1.28f, D0 = .86f; var f = Square(b, yard, T0, F0, D0, .2f, 10, i => i % 2 == 0 ? team : SailWhite, .024f, .023f); var hold = Weight(yard, T0, F0, D0); Sheets(m, b, yard, T0, F0, D0, .03f, -.66f, .3f, .24f);
            // Rabe mit ausgebreiteten Schwingen
            var black = new Rgb(0x211D1C, Mat.Cloth); Disc(b, f, hold, .5f, .47f, .25f, T0 * 1.05f, D0, SailWhite); Disc(b, f, hold, .5f, .47f, .25f, T0 * 1.05f, D0, new Rgb(0xB9862E, Mat.Cloth), .9f, .0115f); Disc(b, f, hold, .5f, .5f, .055f, T0 * 1.05f, D0, black, 0, .0115f); Disc(b, f, hold, .5f, .4f, .036f, T0 * 1.05f, D0, black, 0, .0115f); Ray(b, f, hold, .5f, .4f, 1.9f, .02f, .085f, .016f, 0, T0 * 1.05f, D0, black); Ray(b, f, hold, .5f, .52f, 3.14f, .03f, .19f, .04f, 0, T0 * 1.05f, D0, black);
            foreach (int s in Sides) for (int i = 0; i < 5; i++) Ray(b, f, hold, .5f, .47f, s * (1.0f + .24f * i), .03f, .215f - .022f * i, .03f, s * .1f, T0 * 1.05f, D0, black);
            Streamer(m, b, P(0, 1.65f, mast), .5f, .11f, team);
            // Seitenruder an Steuerbord
            b.Bone = Spars.Rudder; b.At(0, 0, 0).Limb(P(.31f, .52f, -.76f), P(.36f, -.02f, -.86f), .017f, .017f, Pine, 7); Palm(b, P(.352f, .08f, -.838f), P(.374f, -.21f, -.925f), P(0, -.28f, .96f), .056f, .010f, Pine.As(Mat.Timber), Pine.As(Mat.Timber) * .9f); b.Limb(P(.31f, .5f, -.76f), P(.1f, .52f, -.74f), .011f, .009f, Pine * 1.1f, 6); b.Bone = Spars.Hull; Lashing(b, P(.335f, .2f, -.82f), P(.09f, -.96f, -.17f), .019f);
            Barrel(b, -.12f, deck, -.86f, .045f, .1f); Ring(b, P(.0f, deck + .012f, .84f), .06f, .01f, Hemp, 3); b.At(.1f, deck, .82f, 20).Box(.14f, .08f, .1f, wood); if (fine) for (int i = 0; i < 5; i++) b.At(0, 0, 0).Limb(P(-.06f + .012f * i, deck + .1f + .008f * i, -.8f), P(-.05f + .012f * i, deck + .11f, .0f), .006f, .005f, Pine * 1.15f, 4);
            Norsemen(m, team, v, paint);
            m.Rig.Berth[0] = Xf.Move(.06f, deck, -.9f); m.Rig.Berth[1] = Xf.Move(0, deck + .02f, .8f); m.Rig.Tiller = P(.12f, .52f, -.74f); m.Height = 1.5f;
        }

        // ------------------------------------------------------------ Dromone
        /// <summary>Löwenkopf an der Mündung des Feuerrohrs: aufgerissenes Maul, Brauen, Ohren, Mähne aus zwei Lockenkränzen. at = Halsansatz, das Maul zeigt nach +Z.</summary>
        static void LionSpout(MeshData b, V3 at, Rgb bronze)
        {
            V3 Q(float x, float y, float z) => at + P(x, y, z); var dark = bronze * .55f; b.At(0, 0, 0).Tube(bronze, 12, (Q(0, 0, -.045f), .030f, .030f), (Q(0, .004f, -.010f), .046f, .044f), (Q(0, .010f, .030f), .050f, .045f), (Q(0, .014f, .062f), .041f, .034f), (Q(0, .013f, .090f), .032f, .023f), (Q(0, .009f, .120f), .028f, .018f), (Q(0, .006f, .134f), .016f, .010f));
            b.Tube(bronze * .92f, 9, (Q(0, -.024f, .015f), .034f, .018f), (Q(0, -.034f, .065f), .028f, .013f), (Q(0, -.038f, .105f), .021f, .009f), (Q(0, -.037f, .118f), .010f, .005f)); b.At(at.X, at.Y - .014f, at.Z + .085f).Blob(.020f, .014f, .030f, new Rgb(.020f, .014f, .010f), 0, 0, 7); b.At(at.X, at.Y - .014f, at.Z + .106f).Blob(.011f, .008f, .008f, new Rgb(1f, .42f, .10f, Mat.Glow), 1, .2f, 6); b.At(at.X, at.Y + .018f, at.Z + .126f).Blob(.013f, .008f, .009f, dark, 0, 0, 7); if (MeshData.Coarse) { b.At(0, 0, 0); return; }
            foreach (int s in Sides) { b.At(at.X + s * .023f, at.Y + .036f, at.Z + .066f).Blob(.0075f, .0065f, .0070f, dark * .6f, 0, 0, 6); b.At(0, 0, 0).Limb(Q(s * .010f, .043f, .070f), Q(s * .034f, .046f, .056f), .0075f, .0050f, bronze * 1.1f, 6); b.Limb(Q(s * .036f, .040f, .016f), Q(s * .052f, .064f, .004f), .013f, .005f, bronze, 6); foreach (float z in new[] { .098f, .110f }) b.Limb(Q(s * .015f, -.004f, z), Q(s * .014f, -.017f, z + .002f), .0042f, .0010f, new Rgb(.52f, .46f, .34f), 5); }
            for (int ring = 0; ring < 2; ring++) for (int i = 0; i < 11; i++) { float a = (i + ring * .5f) * .5712f, c = MathF.Cos(a), s = MathF.Sin(a), r = .043f - .004f * ring, z = .012f - .034f * ring, o = .022f + .010f * MeshData.Hash(i, 59 + ring); var p = Q(c * r, s * r + .004f, z); b.At(0, 0, 0).Tube(bronze * (.80f + .30f * MeshData.Hash(i, 60 + ring)), 5, (p, .012f, .012f), (p + P(c * o * .8f, s * o * .8f, -.018f), .0115f, .0115f), (p + P(c * o, s * o, -.040f), .008f, .008f), (p + P(c * o * .7f, s * o * .7f, -.056f), .002f, .002f)); }
        }
        static void Galley(Model m, MeshData b, Rgb team, int v)
        {
            var l = new Lines { Length = 2.3f, Beam = .78f, Draft = .12f, Free = .3f, Bow = .07f, Stern = .24f, RakeBow = .12f, RakeStern = .3f, Fore = 3f, Aft = 2.5f, Taper = .85f, Round = .5f, Curve = 3.4f }; bool fine = !MeshData.Coarse; const float deck = .17f, mast = .12f; var yard = P(0, 1.36f, mast); var paint = Painted(team); var wood = new Rgb(0x8E6238, Mat.Timber); var gold = new Rgb(.560f, .360f, .100f, Mat.Metal); var white = Chalk; var bronze = new Rgb(.485f, .330f, .165f, Mat.Metal);
            Vessel(m, yard, P(.36f, .4f, -.98f), P(.4f, .3f, 0), .24f, P(0, .56f, 1.1f), P(0, 1.62f, mast), P(0, 0, 0), P(0, 0, 0), .52f);
            Strakes(b, l, 8, wood, j => j == 7 ? paint : j == 6 ? Ochre : j == 5 ? paint * .85f : null); Inside(b, l, deck, wood, 13); Deck(b, l, deck, .012f, .988f, Pine * .8f); Rail(b, l, .04f, .03f, wood * .7f); Rail(b, l, .034f, .04f, wood * .55f, .55f, .016f); Stem(b, l, true, .05f, .07f, .05f, DarkWood); var tail = Stem(b, l, false, .05f, .07f, .1f, DarkWood);
            // Rammsporn über der Wasserlinie, mit Ketten gehalten
            b.At(0, 0, 0).Beam(P(0, .17f, .98f), P(0, .2f, 1.44f), .08f, .1f, wood * .85f); b.Tube(bronze * .72f, 10, (P(0, .19f, 1.32f), .056f, .066f), (P(0, .197f, 1.42f), .05f, .06f), (P(0, .205f, 1.5f), .03f, .05f), (P(0, .213f, 1.57f), .008f, .03f)); foreach (float y in new[] { -.03f, .0f, .03f }) b.At(0, 0, 0).Slab(P(-.05f, .2f + y, 1.4f), P(.05f, .2f + y, 1.4f), P(.03f, .206f + y, 1.555f), P(-.03f, .206f + y, 1.555f), .009f, P(0, .1f, 1.4f), bronze * .8f, bronze * .6f); foreach (float z in new[] { 1.12f, 1.28f }) b.At(0, .13f + (z - 1) * .06f, z).Box(.092f, .115f, .03f, Iron * .55f); foreach (int s in Sides) for (int i = 0; i < (fine ? 6 : 0); i++) { var p = V3.Mix(l.At(.97f, .95f, s), P(s * .04f, .24f, 1.34f), (i + .5f) / 6); b.At(p.X, p.Y - .02f * MathF.Sin(i * .52f), p.Z, 20, i % 2 * 60).Blob(.007f, .014f, .014f, Iron * .6f, 0, 0, 5); }
            // Augen am Bug
            foreach (int s in Sides) { var p = l.Side(.93f, .24f, s); float yaw = s * 58; b.Group(p.X + s * .012f, p.Y, p.Z, yaw); b.At(0, 0, -.001f).Blob(.060f, .037f, .008f, new Rgb(.045f, .035f, .030f, Mat.Leather), 0, 0, 12); b.At(0, 0, 0).Blob(.051f, .029f, .009f, white, 0, 0, 12); b.At(0, 0, .003f).Blob(.021f, .023f, .009f, new Rgb(.060f, .135f, .190f, Mat.Leather), 0, 0, 10); b.At(0, 0, .006f).Blob(.010f, .012f, .008f, new Rgb(.020f, .018f, .017f, Mat.Leather), 0, 0, 8); b.Group(); }
            // Zwei Reihen Riemen: die untere kommt aus Pforten, die obere bedienen die Ruderer an Deck
            foreach (int s in Sides) for (int i = 0; i < 7; i++) { float z = -.76f + .215f * i; var p = l.Side(l.U(z), .15f, s); b.At(p.X + s * .012f, .125f, z, s * 90).Box(.06f, .05f, .014f, Dark); if (fine) b.At(p.X + s * .016f, .17f, z, s * 90).Box(.075f, .012f, .018f, wood * .6f); }
            Oars(b, P(.4f, .15f, 0), -.76f, .215f, 7, .34f, .44f, .1f, Shaft * .95f, paint); Rowers(m, b, P(.4f, .33f, 0), -.65f, .215f, 6, .56f, .3f, deck, .1f, .48f, Shaft, white, q => (q % 4) switch { 0 => team * .9f, 1 => Linen * .74f, 2 => new Rgb(0xA08A62, Mat.Cloth), _ => new Rgb(0x8E4A38, Mat.Cloth) }, v, true);
            // Schilde über den Riemen
            foreach (int s in Sides) for (int i = 0; i < 7; i++) { float z = -.76f + .215f * i + .05f; var p = l.At(l.U(z), 1, s); b.Group(p.X + s * .03f, p.Y + .03f, p.Z, s * 90); if (fine) Targe(b, .07f, i % 2 == 0 ? white : paint, i % 2 == 0 ? paint : white, -1, false); else b.At(0, 0, 0, 0, 90).Cone(.07f, .05f, .03f, 6, i % 2 == 0 ? white : paint); b.Group(); }
            // Achterdeck mit Baldachin, geschwungener Heckzier und Feldzeichen
            const float poop = .4f; b.At(0, 0, 0); for (int i = 0; i < 5; i++) { float z = -1.14f + .08f * i, x = l.Side(l.U(z), poop, 1).X * .96f; b.Beam(P(-x, poop, z), P(x, poop, z), .076f, .022f, Pine * (.85f + .1f * (i % 2))); } foreach (int s in Sides) foreach (float z in new[] { -1.19f, -.79f }) Post(b, P(s * .262f, poop - .02f, z), .355f, .0110f, wood * 1.1f, gold);
            Baldachin(b, poop + .39f, -1.22f, -.76f, .29f, .19f, team * .82f, new Rgb(.430f, .275f, .075f, Mat.Cloth), wood * .9f);
            for (int i = 0; i < (fine ? 5 : 3); i++) { float x = i - (fine ? 2 : 1), k = 1 - .10f * MathF.Abs(x), w = x * (fine ? .016f : .03f); (V3 p, float a, float b) F(float y, float z, float o, float a, float c) => (tail + P(w * o, y * k - .02f, z * k), a, c); Carved(b, i % 2 == 0 ? paint : Ochre, 7, 3, F(-.06f, .030f, .45f, .010f, .024f), F(.06f, -.030f, .85f, .010f, .025f), F(.18f, -.062f, 1.5f, .009f, .024f), F(.30f, -.038f, 2.2f, .008f, .021f), F(.375f, .025f, 2.9f, .0075f, .018f), F(.395f, .092f, 3.3f, .007f, .015f), F(.362f, .126f, 3.4f, .006f, .012f), F(.332f, .104f, 3.4f, .005f, .008f)); }
            b.At(0, 0, 0).Limb(P(-.2f, poop, -.74f), P(-.2f, 1.18f, -.74f), .0095f, .0080f, wood * 1.2f, 7); b.FlagCloth(P(-.2f, .94f, -.735f), .24f, .24f, team, new Rgb(.430f, .275f, .075f, Mat.Cloth), true); b.Limb(P(-.33f, .95f, -.735f), P(-.07f, .95f, -.735f), .0075f, .0075f, wood * 1.2f, 6); b.At(-.2f, 1.2f, -.74f).Blob(.03f, .035f, .014f, gold, 0, 0, 8);
            // Lateinsegel
            Mast(b, mast, deck, 1.58f, .034f); foreach (int s in Sides) foreach (float z in new[] { -.12f, -.3f }) Line(b, P(0, 1.48f, mast), l.At(l.U(mast + z), 1, s), 0, .006f, Tar); Line(b, P(0, 1.52f, mast), P(0, .5f, .92f), 0, .006f, Tar); Lateen(m, b, P(.045f, .66f, .92f), P(.045f, 1.95f, -.6f), P(.045f, .62f, -.62f), .24f, 9, i => i == 2 || i == 6 ? gold.As(Mat.Cloth) * .95f : i % 2 == 0 ? team : SailWhite, .024f); Streamer(m, b, P(0, 1.61f, mast), .4f, .09f, team);
            foreach (int s in Sides) { if (s < 0) { b.At(0, 0, 0).Limb(P(-.33f, .62f, -.94f), P(-.4f, -.02f, -1.06f), .015f, .015f, Pine, 6); Palm(b, P(-.394f, .07f, -1.045f), P(-.416f, -.21f, -1.125f), P(0, -.28f, .96f), .056f, .010f, Pine.As(Mat.Timber), Pine.As(Mat.Timber) * .9f); continue; } b.Bone = Spars.Rudder; b.At(0, 0, 0).Limb(P(.33f, .64f, -.93f), P(.4f, -.02f, -1.06f), .015f, .015f, Pine, 6); Palm(b, P(.394f, .07f, -1.045f), P(.416f, -.21f, -1.125f), P(0, -.28f, .96f), .056f, .010f, Pine.As(Mat.Timber), Pine.As(Mat.Timber) * .9f); b.Limb(P(.33f, .62f, -.935f), P(.14f, .64f, -.92f), .01f, .008f, Pine * 1.1f, 6); b.Bone = Spars.Hull; }
            // Vorderkastell mit Feuerrohr: Kessel über der Glut, Pumpe, drehbares Rohr mit Löwenkopf
            Castle(b, .74f, 1.16f, .56f, .36f, .4f, .11f, wood * 1.05f, paint, 3, .28f, l); b.At(0, .4f, .84f).Lathe(12, bronze, 1, 1, (0, .03f), (.075f, .03f), (.095f, .08f), (.09f, .14f), (.05f, .18f), (.02f, .2f), (0, .2f)); b.At(0, .4f, .84f).Lathe(9, Iron * .5f, 1, 1, (.09f, 0), (.1f, .01f), (.085f, .05f), (.06f, .05f)); b.At(0, .405f, .84f).Cone(.07f, .06f, .02f, 8, new Rgb(0xFF7A2C, Mat.Glow)); b.At(0, 0, 0).Limb(P(0, .55f, .86f), P(0, .56f, .98f), .016f, .016f, bronze * .9f, 7);
            b.At(0, .42f, 1.1f).Lathe(9, Iron * .6f, 1, 1, (.05f, 0), (.03f, .03f), (.024f, .13f), (0, .13f)); b.Bone = Spars.Gun; b.At(0, 0, 0).Tube(bronze, 10, (P(0, .56f, .98f), .026f, .026f), (P(0, .565f, 1.14f), .03f, .03f), (P(0, .575f, 1.3f), .024f, .024f), (P(0, .583f, 1.42f), .029f, .029f)); foreach (float z in new[] { 1.06f, 1.22f, 1.36f }) b.Limb(P(0, .566f + (z - 1.1f) * .06f, z - .01f), P(0, .566f + (z - 1.1f) * .06f, z + .01f), .035f, .035f, gold, 9);
            foreach (int s in Sides) b.At(0, 0, 0).Limb(P(s * .02f, .57f, 1.0f), P(s * .09f, .6f, .94f), .009f, .009f, wood * .7f, 6); LionSpout(b, P(0, .586f, 1.44f), bronze); b.Bone = Spars.Hull; m.Fire.Add(P(0, .585f, 1.58f)); m.Smoke.Add(P(0, .6f, .84f));
            Marines(m, team, v, bronze);
            m.Rig.Berth[0] = Xf.Move(.08f, poop + .012f, -1.0f); m.Rig.Berth[1] = Xf.Move(0, .4f, .98f); m.Rig.Tiller = P(.16f, .64f, -.92f); m.Height = 1.6f;
        }
    }
}
