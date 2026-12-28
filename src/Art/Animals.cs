using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Tiere: jagdbare (Schaf, Rotwild, Wildschwein) und Kleingetier zur Belebung (Huhn, Ente, Vogel, Falter).</summary>
    public static partial class Models
    {
        static void Animal(Model m, Kind k, int v)
        {
            switch (k) { case Kind.Sheep: Sheep(m, v); break; case Kind.Deer: Deer(m, v); break; default: Boar(m, v); break; }
        }
        static void Eyes(MeshData a, float x, float y, float z, float r) { foreach (int s in new[] { -1, 1 }) { a.At(s * x, y, z).Blob(r, r * 1.05f, r, Dark, 0, 0, 7); a.At(s * (x + r * .55f), y + r * .5f, z + r * .4f).Blob(r * .3f, r * .3f, r * .3f, new Rgb(0xFFFFFF), 0, 0, 5); } }
        /// <summary>Haut, Augen und Skelett eines Wildtiers aus der Werkstatt; liefert den ersten Knochen.</summary>
        static int Wild(Model m, string name, float stride, float height, Coat c)
        {
            int o = Creature(m, name, stride, out _); m.Rig.Beast = o; m.Height = height; c.Wild = true; var b = m.Parts[0].Mesh; b.Hide(Gear(name), o, c.At); Gaze(b, name, o); return o;
        }
        /// <summary>Hängt fest, wie tief Bauch und Brust reichen: So weit sinkt das Tier, wenn es sich hinlegt.</summary>
        static void Belly(Model m, int o) { var b = m.Parts[0].Mesh; float low = 9; for (int i = 0; i < b.Pos.Count; i++) { var k = b.Skin[i]; if ((k.a == o || k.a == o + 1) && k.w < .5f) low = MathF.Min(low, b.Pos[i].Y); } m.Rig.Belly = low; }
        static void Sheep(Model m, int v)
        {
            bool ram = v % 3 == 0, pale = v % 3 == 2, brown = v % 9 == 4; var wool = (brown ? new Rgb(.235f, .158f, .108f) : v % 3 == 1 ? new Rgb(.585f, .52f, .395f) : new Rgb(.64f, .605f, .50f)).As(Mat.Fleece);
            var c = pale ? new Coat(new Rgb(.50f, .41f, .30f), new Rgb(.17f, .125f, .095f), wool) { Dark = .8f, White = new Rgb(.55f, .45f, .36f) } : brown ? new Coat(new Rgb(.150f, .100f, .070f), new Rgb(.070f, .052f, .042f), wool) { White = new Rgb(.16f, .11f, .085f) } : new Coat(new Rgb(.110f, .088f, .072f), new Rgb(.066f, .055f, .048f), wool) { White = new Rgb(.12f, .085f, .07f) };
            int o = Wild(m, "schaf", .42f, .42f, c); var b = m.Parts[0].Mesh; b.Wear(Gear("schaf.vlies"), o, _ => wool).Wear(Gear("schaf.schwanz"), o, _ => wool * .92f); foreach (string part in new[] { "schaf.hose.v", "schaf.hose.h" }) foreach (bool right in new[] { false, true }) Flank(b, Gear(part), o, _ => wool * .92f, right); if (ram) b.Wear(Gear("schaf.horn"), o, _ => new Rgb(.34f, .27f, .175f)); Belly(m, o);
        }
        static void Deer(Model m, int v)
        {
            if (v % 3 == 0)
            {
                var c = new Coat(v == 0 ? new Rgb(.250f, .152f, .092f) : v == 3 ? new Rgb(.205f, .142f, .098f) : new Rgb(.275f, .160f, .092f), new Rgb(.095f, .068f, .050f), new Rgb(.225f, .158f, .110f)) { White = new Rgb(.52f, .42f, .29f), Horn = new Rgb(.19f, .125f, .075f), Tine = new Rgb(.56f, .48f, .35f), Shade = .5f };
                int o = Wild(m, "hirsch", 1.02f, .95f, c); var b = m.Parts[0].Mesh; b.Hide(Gear("hirsch.geweih"), o, c.At); Locks(b, "hirsch.maehne", o, c.Mane); Belly(m, o);
            }
            else
            {
                var c = new Coat(v % 3 == 1 ? new Rgb(.330f, .185f, .100f) : new Rgb(.270f, .168f, .102f), new Rgb(.105f, .072f, .050f), default) { White = new Rgb(.50f, .41f, .285f), Shade = .5f }; if (v > 5) c.Body = c.Body * .82f; Belly(m, Wild(m, "hindin", .92f, .78f, c));
            }
        }
        static void Boar(Model m, int v)
        {
            var c = new Coat(v % 3 == 0 ? new Rgb(.175f, .130f, .094f) : v % 3 == 1 ? new Rgb(.215f, .152f, .104f) : new Rgb(.140f, .110f, .086f), new Rgb(.088f, .070f, .057f), new Rgb(.130f, .100f, .076f)) { White = new Rgb(.36f, .30f, .225f), Bare = new Rgb(.20f, .125f, .105f), Shade = .55f };
            int o = Wild(m, "eber", .74f, .5f, c); var b = m.Parts[0].Mesh; b.Wear(Gear("eber.hauer"), o, _ => new Rgb(.60f, .53f, .39f)); Locks(b, "eber.kamm", o, c.Mane); Locks(b, "eber.zotteln", o, c.Mane * 1.15f); Belly(m, o);
        }

        // ------------------------------------------------------------ Kleingetier
        public static MeshData Hen(int v)
        {
            var b = new MeshData(); var c = v == 0 ? new Rgb(0xEFE8DA, Mat.Fur) : v == 1 ? new Rgb(0xA8653A, Mat.Fur) : new Rgb(0x4A3C36, Mat.Fur); var red = new Rgb(0xD23B2E);
            b.At(0, .1f, 0, 0, -8).Blob(.048f, .046f, .07f, c, v, .04f, 10); for (int i = -2; i <= 2; i++) b.At(0, 0, 0).Limb(P(0, .11f, -.05f), P(i * .012f, .175f - .008f * i * i, -.1f), .02f, .008f, c * .82f, 5); foreach (int s in new[] { -1, 1 }) { b.At(s * .043f, .105f, -.005f).Blob(.014f, .03f, .048f, c * .88f, 0, 0, 8); b.At(0, 0, 0).Limb(P(s * .02f, .06f, 0), P(s * .02f, .004f, .01f), .006f, .005f, new Rgb(0xE0A030), 4); b.At(s * .02f, 0, .018f).Box(.018f, .005f, .03f, new Rgb(0xE0A030)); }
            b.At(0, 0, 0).Limb(P(0, .115f, .045f), P(0, .165f, .07f), .031f, .022f, c, 8); b.At(0, .18f, .073f).Blob(.024f, .025f, .025f, c, 0, 0, 8); b.At(0, 0, 0).Limb(P(0, .177f, .093f), P(0, .17f, .115f), .009f, .002f, new Rgb(0xE8A834), 5); for (int i = 0; i < 3; i++) b.At(0, .203f + .004f * (i % 2), .085f - .014f * i).Blob(.005f, .012f, .009f, red, 0, 0, 5); b.At(0, .158f, .095f).Blob(.006f, .012f, .006f, red, 0, 0, 5); Eyes(b, .02f, .185f, .083f, .0045f); return b;
        }
        public static MeshData Duck(int v)
        {
            var b = new MeshData(); var body = v == 0 ? new Rgb(0xB9AFA2, Mat.Fur) : new Rgb(0x9A7450, Mat.Fur); var head = v == 0 ? new Rgb(0x2F7A54, Mat.Fur) : body * .85f; b.At(0, .03f, 0).Blob(.06f, .045f, .1f, body, v, .02f, 11); b.At(0, .035f, .06f).Blob(.05f, .042f, .045f, v == 0 ? new Rgb(0x7A4630, Mat.Fur) : body, 0, 0, 10);
            b.At(0, 0, 0).Limb(P(0, .05f, -.08f), P(0, .085f, -.13f), .03f, .006f, body * .8f, 7); foreach (int s in new[] { -1, 1 }) b.At(s * .048f, .05f, -.015f).Blob(.014f, .028f, .07f, body * .82f, 0, 0, 8); b.At(0, 0, 0).Limb(P(0, .055f, .07f), P(0, .115f, .085f), .026f, .021f, head, 8); b.At(0, .128f, .092f).Blob(.027f, .026f, .031f, head, 0, 0, 9);
            if (v == 0) b.At(0, .075f, .075f).Lathe(9, new Rgb(0xF4F0E6), 1, 1, (.027f, 0), (.027f, .009f)); b.At(0, .12f, .13f).Blob(.015f, .006f, .024f, new Rgb(0xE6B23A), 0, 0, 7); Eyes(b, .022f, .135f, .108f, .0048f); return b;
        }
        public static MeshData Bird(Rgb c) { var b = new MeshData(); b.At(0, 0, 0).Blob(.03f, .028f, .085f, c, 0, 0, 8); b.At(0, .012f, .085f).Blob(.021f, .02f, .025f, c * .9f, 0, 0, 7); b.At(0, 0, 0).Limb(P(0, .01f, .1f), P(0, .005f, .13f), .007f, .001f, new Rgb(0xE0A83A), 4); b.Slab(P(-.012f, 0, -.07f), P(.012f, 0, -.07f), P(.035f, 0, -.15f), P(-.035f, 0, -.15f), .006f, P(0, -.1f, 0), c * .8f, c * .8f); return b; }
        /// <summary>Rechter Flügel, Drehpunkt an der Schulter.</summary>
        public static MeshData Wing(Rgb c) { var b = new MeshData(); b.Slab(P(0, 0, .04f), P(0, 0, -.035f), P(.11f, .012f, -.04f), P(.11f, .012f, .05f), .006f, P(.05f, -.1f, 0), c, c * .8f); b.Slab(P(.11f, .012f, .05f), P(.11f, .012f, -.04f), P(.24f, 0, -.06f), P(.22f, 0, -.005f), .005f, P(.15f, -.1f, 0), c * .75f, c * .7f); return b; }
        public static MeshData Moth() { var b = new MeshData(); var w = new Rgb(1, 1, 1); b.Slab(P(0, 0, .004f), P(0, 0, -.012f), P(.03f, 0, -.028f), P(.045f, 0, .03f), .001f, P(.02f, -.1f, 0), w, w * .6f); b.Slab(P(0, 0, -.01f), P(0, 0, -.022f), P(.018f, 0, -.045f), P(.03f, 0, -.026f), .001f, P(.02f, -.1f, 0), w * .85f, w * .6f); return b; }

        // ------------------------------------------------------------ Siedler: Werkzeug je Arbeit und Last auf dem Rücken
        /// <summary>Scythe Sense, Peel Brotschieber, Paddle Rührholz, Mug Bierkrug eines Gastes, Stick Wanderstab, Rod Angel.</summary>
        public enum Job { Hoe, Axe, Pick, Hammer, Javelin, Basket, Knife, Scythe, Peel, Paddle, Mug, Stick, Hops, Rod }
        public const int Jobs = 14;
        /// <summary>Werkzeug in der rechten Hand: Griff im Ursprung der Faust, Stiel entlang +Z, Schneide nach unten.</summary>
        public static MeshData ToolOf(Job j)
        {
            var a = new MeshData { Bone = Bones.HandR }; a.Group(GripR.X, GripR.Y, GripR.Z);
            switch (j)
            {
                case Job.Hoe: Haft(a, -.26f, .46f, .0145f, Wood); HoeHead(a, .46f, Iron * .95f); break;
                case Job.Axe: Haft(a, -.2f, .35f, .0155f, Wood * 1.05f); Wrap(a, -.17f, -.07f, .017f, Leather, 4); AxeHead(a, .315f, 1.08f, Iron * .92f, 3); break;
                case Job.Pick: Haft(a, -.22f, .38f, .0155f, Wood); Wrap(a, -.19f, -.08f, .017f, Leather, 4); PickHead(a, .355f, .92f, Iron * .9f); break;
                case Job.Hammer: Haft(a, -.08f, .22f, .0135f, Wood * 1.1f); HammerHead(a, .212f, 1.02f, Iron * .82f); break;
                case Job.Javelin: Haft(a, -.36f, .42f, .0125f, Wood * 1.1f); Wrap(a, -.05f, .05f, .014f, Rope, 5); Point(a, .42f, .13f, .026f, Iron); break;
                case Job.Knife: Haft(a, -.045f, .04f, .012f, DarkWood * 1.2f); Honed(a, .038f, .135f, .0135f, .0030f, Iron * 1.15f, 0); break;
                case Job.Scythe: // Blatt nach links, damit der Schwung von rechts schneidet
                    {
                        a.At(0, 0, 0).Limb(P(0, 0, -.36f), P(0, .012f, .06f), .0135f, .0135f, Wood, 7); a.Limb(P(0, .012f, .06f), P(0, -.02f, .47f), .0135f, .012f, Wood, 7); foreach (float z in new[] { -.2f, .02f }) a.Limb(P(0, .004f, z), P(0, .062f, z), .009f, .01f, DarkWood * 1.3f, 6); a.At(0, -.02f, .45f).Box(.03f, .03f, .045f, Iron * .7f);
                        V3 Edge(float t, float w) => P(-.36f * t, -.02f, .465f + .075f * MathF.Sin(t * 2.6f) + w * (1 - .75f * t)); for (int i = 0; i < 7; i++) { float t = i / 7f, u = (i + 1) / 7f; a.At(0, 0, 0).Slab(Edge(t, -.024f), Edge(u, -.024f), Edge(u, .026f), Edge(t, .026f), .005f, P(-.18f, -1, .4f), Iron * 1.3f, Iron * 1.1f); a.Beam(Edge(t, .026f), Edge(u, .026f), .012f, .012f, Iron * .8f); } break;
                    }
                case Job.Peel: Haft(a, -.44f, .52f, .0125f, Wood * 1.1f); a.At(0, -.008f, .61f).Box(.17f, .012f, .22f, Wood * 1.2f, .96f); a.At(0, 0, 0).Slab(P(-.02f, 0, .44f), P(.02f, 0, .44f), P(.08f, 0, .52f), P(-.08f, 0, .52f), .008f, P(0, -1, .5f), Wood * 1.15f, Wood); foreach (int s in new[] { -1, 1 }) a.At(s * .042f, .022f, .61f + .03f * s, 40 * s).Blob(.046f, .028f, .04f, Loaf * 1.05f, s + 2, .05f, 9); break;
                case Job.Paddle: Haft(a, -.32f, .3f, .0135f, Wood * 1.05f); a.At(0, -.006f, .37f).Box(.08f, .013f, .19f, Wood * .95f, .9f); foreach (int s in new[] { -1, 1 }) a.At(s * .02f, -.0075f, .38f).Box(.018f, .0155f, .07f, DarkWood * .6f); break;
                case Job.Mug: a.At(0, -.045f, .028f).Lathe(11, Wood * .95f, 1, 1, (0, 0), (.037f, 0), (.0335f, .088f), (.027f, .088f), (.027f, .072f), (0, .072f)); foreach (float y in new[] { -.03f, .018f }) a.At(0, y, .028f).Lathe(11, Iron * .6f, 1, 1, (.032f, 0), (.0385f, .001f), (.0375f, .011f), (.032f, .012f)); a.At(0, .036f, .028f).Blob(.028f, .015f, .028f, new Rgb(0xF6EED6), 3, .14f, 8); break;
                case Job.Stick: Haft(a, -.55f, .36f, .0125f, DarkWood * 1.3f); a.At(0, 0, .37f).Blob(.021f, .021f, .024f, DarkWood * 1.4f, 2, .15f, 8); break;
                case Job.Rod: Rod(a); break;
                case Job.Basket: case Job.Hops: // Korb am linken Arm
                    a.Bone = Bones.HandL; a.Group(GripL.X - .01f, GripL.Y - .16f, GripL.Z); a.At(0, 0, 0).Lathe(12, new Rgb(0xA98250, Mat.Straw), 1, .85f, (0, 0), (.065f, .0f), (.09f, .06f), (.1f, .105f), (.09f, .105f), (.075f, .08f), (0, .08f)); foreach (float y in new[] { .03f, .09f }) a.At(0, y, 0).Lathe(12, DarkWood * 1.4f, 1, .85f, (.075f + y * .2f, 0), (.09f + y * .15f, .003f), (.09f + y * .15f, .014f), (.075f + y * .2f, .016f));
                    a.At(0, 0, 0); for (int i = 0; i < 8; i++) { float q = i * MathF.PI / 8, w = (i + 1) * MathF.PI / 8; a.Limb(P(0, .1f + MathF.Sin(q) * .075f, MathF.Cos(q) * .08f), P(0, .1f + MathF.Sin(w) * .075f, MathF.Cos(w) * .08f), .008f, .008f, DarkWood * 1.4f, 5); } for (int i = 0; i < 14; i++) { float q = i * 2.4f, r = .07f * MathF.Sqrt((i + .5f) / 14); a.At(MathF.Cos(q) * r, .088f + .014f * (1 - i / 14f), MathF.Sin(q) * r * .85f).Blob(.0165f, j == Job.Hops ? .021f : .0165f, .0165f, j == Job.Hops ? i % 3 == 0 ? new Rgb(0x8FB04E) : new Rgb(0xBFD37C) : i % 4 == 0 ? new Rgb(0x8E2A4E) : new Rgb(0xC23A3A), 0, 0, 6); } break;
            }
            a.Group(); Natural(a, 0); return a;
        }
        /// <summary>Traglast in der Reihenfolge der Waren, dazu 9 = Bündel eines Wanderers, 10 = Korb mit Fischen und 11 = Reliquienschrein.</summary>
        public const int Loads = 12;
        public static MeshData LoadOf(int res)
        {
            var b = new MeshData { Bone = Bones.Chest }; b.Group(0, .4f, -.17f);
            if (res >= 4) { Wares(b, res); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(s * .07f, -.05f, .06f), P(s * .085f, .16f, .1f), .02f, .012f, Leather); b.Group(); Natural(b, 0); return b; }
            if (res == 1) { for (int i = 0; i < 6; i++) { float x = -.045f + .045f * (i % 3), y = -.02f + .05f * (i / 3); b.At(0, 0, 0).Limb(P(-.2f, y + .01f * (i % 2), x), P(.2f, y, x), .026f, .024f, new Rgb(0x7E5E42, Mat.Bark), 7); foreach (int s in new[] { -1, 1 }) b.At(s * .212f, y, x, 0, 0).Blob(.004f, .022f, .022f, new Rgb(0xE0BA84), 0, 0, 7); } foreach (int s in new[] { -1, 1 }) b.At(s * .1f, .006f, .0f).Lathe(9, Rope, .16f, 1, (.075f, -.06f), (.084f, 0), (.075f, .07f)); }
            else
            {
                b.At(0, -.13f, 0).Lathe(11, new Rgb(0xA98250, Mat.Straw), 1, .8f, (0, 0), (.075f, .0f), (.1f, .1f), (.115f, .2f), (.105f, .2f), (.09f, .17f), (0, .17f)); foreach (float y in new[] { -.06f, .055f }) b.At(0, y, 0).Lathe(11, DarkWood * 1.3f, 1, .8f, (.1f, 0), (.118f, .004f), (.118f, .02f), (.1f, .022f));
                for (int i = 0; i < 10; i++) { float a = i * 2.4f, r = .075f * MathF.Sqrt((i + .5f) / 10); var at = P(MathF.Cos(a) * r, .065f + .02f * (1 - i / 10f), MathF.Sin(a) * r * .8f); if (res == 0) b.At(at.X, at.Y, at.Z).Blob(.028f, .027f, .028f, i % 3 == 0 ? new Rgb(0xE2B84E) : i % 3 == 1 ? new Rgb(0xC9412F) : new Rgb(0x86AC44), i, 0, 7); else b.At(at.X, at.Y - .02f, at.Z, i * 50).Block(.055f, .05f, .05f, res == 2 ? Rock * 1.05f : new Rgb(0x8A909C, Mat.Silver), i, .25f); }
            }
            foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(s * .07f, -.05f, .06f), P(s * .085f, .16f, .1f), .02f, .012f, Leather); b.Group(); Natural(b, 0); return b;
        }
        static void Wares(MeshData b, int res)
        {
            var straw = new Rgb(0xE0B84E, Mat.Straw); switch (res)
            {
                case 4: // Garbe: Halme, in der Mitte gebunden, oben nicken die Ähren
                    {
                        bool rough = MeshData.Coarse; float R(int i, int j) => MeshData.Hash(i, j + 580); var stalk = new Rgb(.590f, .470f, .250f, Mat.Straw); var gold = new Rgb(.700f, .490f, .180f, Mat.Straw); b.At(0, 0, 0).Limb(P(0, -.195f, -.012f), P(0, .01f, 0), .066f, .036f, stalk * .72f, 8); b.Limb(P(0, .01f, 0), P(0, .17f, -.026f), .036f, .064f, stalk * .72f, 8); int n = rough ? 14 : 46;
                        for (int i = 0; i < n; i++)
                        {
                            float a = i * 2.39996f, q = MathF.Sqrt((i + .5f) / n); var d = P(MathF.Cos(a), 0, MathF.Sin(a)); var side = P(-d.Z, 0, d.X); V3 foot = d * (.030f + .064f * q) + P(0, -.200f - .022f * R(i, 0), -.012f), waist = d * (.018f + .026f * q) + P(0, .01f, 0), neck = d * (.026f + .066f * q) + P(0, .150f + .050f * R(i, 1), -.028f); var c = stalk * (.78f + .42f * R(i, 2)); b.Blade(foot, waist, neck, side, rough ? .014f : .0062f, rough ? .010f : .0052f, (d + P(0, .25f, 0)).Normalized(), c);
                            if (rough && i % 2 == 0) continue; var g = gold * (.80f + .38f * R(i, 3)); var lean = (d * (.25f + .55f * R(i, 4)) + P(0, 1 - .45f * R(i, 5), 0)).Normalized(); var tip = neck + lean * (.046f + .014f * R(i, 6)); b.Limb(neck - lean * .008f, V3.Mix(neck, tip, .55f), .0062f, .0092f, g, rough ? 3 : 5); b.Limb(V3.Mix(neck, tip, .55f), tip, .0092f, .0030f, g * 1.08f, rough ? 3 : 5); if (rough) continue;
                            for (int e = 0; e < 3; e++) { var h = (lean + side * ((e - 1) * .42f) + d * (.18f * R(i, 7 + e))).Normalized(); var o = V3.Mix(neck, tip, .45f + .2f * e); b.Blade(o, o + h * .020f, o + h * .042f, side, .0016f, .0012f, d, g * 1.12f); }
                        }
                        foreach (float y in new[] { -.006f, .012f }) b.At(0, y, 0).Lathe(9, Rope * .8f, 1, 1, (.036f, 0), (.0475f, .004f), (.0475f, .013f), (.036f, .017f)); b.At(0, 0, 0); break;
                    }
                case 5: // Mehlsack quer über der Schulter
                    { var c = new Rgb(.560f, .485f, .365f, Mat.Cloth); b.At(0, .1f, .01f, 8).Blob(.18f, .085f, .1f, c, 3, .05f, 12); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Limb(P(s * .15f, .1f, .01f), P(s * .215f, .115f, .02f), .045f, .03f, c * .95f, 8); b.At(.17f, .105f, .015f, 90, 90).Lathe(9, Rope, 1, 1, (.03f, 0), (.048f, .004f), (.048f, .014f), (.03f, .018f)); break; }
                case 8: // Fässchen auf dem Tragreff
                    foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(s * .075f, -.17f, .045f), P(s * .07f, .2f, .06f), .02f, .022f, DarkWood); b.Beam(P(s * .075f, -.13f, .04f), P(s * .075f, -.13f, -.12f), .02f, .02f, DarkWood); } b.At(-.14f, -.015f, -.045f, 90, 90).Lathe(13, Wood * .95f, 1, 1, (0, 0), (.08f, 0), (.103f, .07f), (.108f, .14f), (.103f, .21f), (.08f, .28f), (0, .28f));
                    foreach (float k in new[] { .02f, .075f, .185f, .24f }) { float q = .108f * (1.0f - .7f * (k / .28f - .5f) * (k / .28f - .5f)); b.At(-.14f + k, -.015f, -.045f, 90, 90).Lathe(13, Iron * .55f, 1, 1, (q * .95f, 0), (q + .006f, .002f), (q + .006f, .019f), (q * .95f, .021f)); } break;
                case 10: Catch(b); break;
                case 11: // Schrein auf einem Tragreff
                    foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(s * .1f, -.17f, .045f), P(s * .09f, .26f, .06f), .022f, .024f, DarkWood); b.Beam(P(s * .1f, -.09f, .04f), P(s * .1f, -.09f, -.2f), .022f, .022f, DarkWood); } b.At(0, -.08f, -.08f).Box(.4f, .025f, .22f, Wood); b.At(0, -.056f, -.08f).Box(.36f, .008f, .21f, new Rgb(0x8E2F38, Mat.Cloth)); Reliquary(b, 0, -.055f, -.08f, .34f); break;
                case 9: // Bündel und zusammengerollte Decke
                    b.At(0, .0f, -.02f).Blob(.105f, .1f, .085f, new Rgb(0xA8794E, Mat.Cloth), 5, .1f, 10); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Limb(P(0, .085f, -.02f), P(s * .05f, .13f, -.03f), .02f, .012f, new Rgb(0xA8794E, Mat.Cloth) * .9f, 6); b.Limb(P(-.16f, .13f, .01f), P(.16f, .13f, .01f), .046f, .046f, new Rgb(0x6E7E8A, Mat.Cloth), 10); foreach (int s in new[] { -1, 1 }) b.At(s * .09f, .13f, .01f, 90, 90).Lathe(10, Leather, 1, 1, (.04f, 0), (.051f, .002f), (.051f, .018f), (.04f, .02f)); break;
                default: // Korb mit Broten oder Hopfendolden
                    {
                        bool hop = res == 7; float hi = hop ? .26f : .2f; b.At(0, -.13f, 0).Lathe(11, new Rgb(0xA98250, Mat.Straw), 1, .8f, (0, 0), (.075f, .0f), (.1f, .1f), (.118f, hi), (.108f, hi), (.092f, hi - .03f), (0, hi - .03f)); foreach (float y in new[] { -.06f, hi - .145f }) b.At(0, y, 0).Lathe(11, DarkWood * 1.3f, 1, .8f, (.1f, 0), (.12f, .004f), (.12f, .02f), (.1f, .022f)); int n = hop ? 22 : 7;
                        for (int i = 0; i < n; i++) { float a = i * 2.4f, r = .085f * MathF.Sqrt((i + .5f) / n), y = hi - .125f + .03f * (1 - i / (float)n); if (hop) b.At(MathF.Cos(a) * r, y, MathF.Sin(a) * r * .8f).Blob(.02f, .026f, .02f, new Rgb(0xA9C060) * (.85f + .06f * (i % 5)), i, .12f, 6); else b.At(MathF.Cos(a) * r, y + .008f, MathF.Sin(a) * r * .8f, i * 53).Blob(.05f, .031f, .038f, (i % 2 == 0 ? Crust : Loaf) * 1.05f, i, .05f, 8); } break;
                    }
            }
        }
        public static MeshData Stump()
        {
            // Umriss des Stamms: unregelmäßig rund, unten laufen fünf Wurzeln aus
            var b = new MeshData(); var bark = new Rgb(.250f, .205f, .150f, Mat.Bark); const float Tau = MathF.PI * 2; float Round(float a) => 1 + .07f * MathF.Sin(a * 2 + .6f) + .05f * MathF.Sin(a * 3 + 2) + .03f * MathF.Sin(a * 7); float Root(float a) { float q = MathF.Max(0, MathF.Cos(a * 5 + .9f * MathF.Sin(a) + .4f)); return q * q * (.7f + .3f * MathF.Sin(a + 1)); }
            // Die Fällkerbe liegt tiefer als der Rückschnitt, dazwischen steht der Rest der Bruchleiste
            float Top(float a, float r) { float x = MathF.Cos(a) * r; return x > .022f ? .118f + .10f * (x - .022f) : .150f + .06f * x + .010f * MathF.Sin(a * 9) * r / .085f; }
            V3 Side(float u, float v) { float a = u * Tau, h = v * v * (3 - 2 * v), rim = .086f * Round(a), foot = 1 - v; float r = rim * (1 + .10f * foot) + (.022f + .115f * Root(a)) * foot * foot * foot; return P(MathF.Cos(a) * r, -.045f + (Top(a, rim) + .045f) * h, -MathF.Sin(a) * r); }
            b.Shell(30, 7, Side, (u, v) => bark * (.62f + .42f * v + .12f * MathF.Sin(u * 40)));
            // Schnittfläche mit Jahresringen, zur Mitte hin dunkler, außen heller Splint und ein Rand Borke
            var wood = new Rgb(.60f, .485f, .320f, Mat.Straw); Rgb Ring(float a, float r) { float q = r / (.086f * Round(a)), ring = .5f + .5f * MathF.Sin(q * 44 + 1.5f * MathF.Sin(a * 2)); return q > .94f ? bark * .8f : wood * (.70f + .34f * q + .16f * ring - (MathF.Abs(MathF.Sin(a * 1.5f + .8f)) < .03f ? .30f : 0)); }
            b.Shell(30, 11, (u, v) => { float a = u * Tau, r = .086f * Round(a) * (1 - v * .985f); return P(MathF.Cos(a) * r, Top(a, r), -MathF.Sin(a) * r); }, (u, v) => { float a = u * Tau; return Ring(a, .086f * Round(a) * (1 - v)); });
            for (int i = 0; i < 9; i++) { float z = -.060f + .015f * i, h = .012f + .030f * MeshData.Hash(i, 71); b.At(0, 0, 0).Limb(P(.018f, .118f, z), P(.012f + .008f * MeshData.Hash(i, 72), .150f + h, z + .004f), .0065f, .0008f, wood * (.85f + .3f * MeshData.Hash(i, 73)), 4); }
            // Späne ringsum
            for (int i = 0; i < 11; i++) { float a = 2.4f * i, r = .16f + .13f * MeshData.Hash(i, 74), w = .014f + .016f * MeshData.Hash(i, 75); b.At(MathF.Cos(a) * r + .05f, .001f, MathF.Sin(a) * r, 77 * i, 20 * (MeshData.Hash(i, 76) - .5f)).Box(w * 1.7f, .006f, w, wood * (.9f + .35f * MeshData.Hash(i, 77))); }
            return b.At(0, 0, 0);
        }
    }
}
