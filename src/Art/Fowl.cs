using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Federvieh und Vögel: Hühner, Enten, Möwen und ziehende Graugänse, dazu Falter. Flügel aus einzelnen Schwingen, Leiber in den Farben ihres Gefieders.</summary>
    public static partial class Models
    {
        static readonly Rgb Down = new Rgb(.640f, .665f, .680f), Mantled = new Rgb(.372f, .410f, .442f), Soot = new Rgb(.020f, .020f, .022f), Yellow = new Rgb(.700f, .430f, .060f), Pinkish = new Rgb(.560f, .330f, .270f);

        /// <summary>Vogelleib um eine Linie in der Längsebene (y, z, halbe Breite, halbe Höhe), vom Schwanz zum Kopf; dye färbt nach Lage und Drehwinkel (1 oben, −1 unten).</summary>
        static void Plume(MeshData b, (float y, float z, float rx, float ry)[] r, Func<V3, float, Rgb> dye, int around = 12)
        {
            int n = r.Length - 1; V3 F(float u, float v)
            {
                float q = Math.Clamp(u, 0, 1) * n; int i = Math.Min((int)q, n - 1); float k = q - i; float L(Func<(float y, float z, float rx, float ry), float> of) => of(r[i]) + (of(r[i + 1]) - of(r[i])) * k;
                (float y, float z) Way(int j) { var a = r[Math.Max(j - 1, 0)]; var c = r[Math.Min(j + 1, n)]; float dy = c.y - a.y, dz = c.z - a.z, l = MathF.Sqrt(dy * dy + dz * dz); return (dy / l, dz / l); }
                var s = Way(i); var e = Way(i + 1); float wy = s.y + (e.y - s.y) * k, wz = s.z + (e.z - s.z) * k, len = MathF.Sqrt(wy * wy + wz * wz), a = v * MathF.PI * 2, up = MathF.Cos(a) * L(x => x.ry); return P(MathF.Sin(a) * L(x => x.rx), L(x => x.y) + up * wz / len, L(x => x.z) - up * wy / len);
            }
            b.Shell(n, around, F, (u, v) => dye(F(u, v), MathF.Cos(v * MathF.PI * 2)));
        }

        // ------------------------------------------------------------ Schwingen
        /// <summary>Gefieder eines Flügels: Vorderkante, Deckfedern, Armschwingen mit Hinterrand, Handschwingen mit Spitze, dazu die Unterseite. Dark = ab wo nach außen die Handschwingen dunkel sind (0 innen, 1 außen).</summary>
        struct Pinions { public Rgb Lead, Cover, Arm, Rim, Hand, Tip, Below; public float Dark, Span, Chord; }
        static readonly Pinions GullPinions = new Pinions { Lead = Down * .75f, Cover = Mantled, Arm = Mantled * .90f, Rim = Down, Hand = Soot, Tip = Down, Below = Down * .86f, Dark = .55f, Span = 1, Chord = 1 };
        static readonly Pinions GoosePinions = new Pinions { Lead = new Rgb(.430f, .440f, .440f), Cover = new Rgb(.265f, .245f, .218f), Arm = new Rgb(.118f, .104f, .092f), Rim = new Rgb(.098f, .086f, .076f), Hand = new Rgb(.062f, .056f, .052f), Tip = new Rgb(.070f, .062f, .056f), Below = new Rgb(.360f, .345f, .320f), Dark = -1, Span = 1.36f, Chord = 1.52f };
        /// <summary>Flügel (side 1 rechts, −1 links) in zwei Teilen: Arm (0) mit dem Drehpunkt an der Schulter, Hand (1) mit dem Drehpunkt am Bug. Die Handschwingen liegen einzeln gefächert.</summary>
        static MeshData Pinion(int part, int side, Pinions f)
        {
            var b = new MeshData(); b.At(0, 0, 0); float sx = f.Span * side, sz = f.Chord; if (part == 0)
            {
                // Arm: gewölbtes Profil, Deckfedern und Armschwingen, der Hinterrand leicht gezackt
                const int n = 8; float[] s = { 0, .07f, .22f, .48f, .80f, .80f, 1 }; foreach (bool up in new[] { true, false })
                {
                    var q = new V3[n + 1, s.Length]; for (int i = 0; i <= n; i++) for (int k = 0; k < s.Length; k++) { float t = i / (float)n, lead = .036f + .022f * MathF.Pow(t, 1.4f), trail = -.056f + .002f * t - (i % 2 == 0 ? .0045f : 0), hump = MathF.Sin(MathF.PI * MathF.Pow(s[k], .62f)) * (.0125f - .003f * t); q[i, k] = P(.118f * t * sx, hump * (up ? 1 : .35f) + (up ? .0004f : -.0004f), (lead + (trail - lead) * s[k]) * sz); }
                    b.Mantle(q, (i, k) => up ? k == 0 ? f.Lead : k < 3 ? f.Cover : k < 5 ? f.Arm : f.Rim : k > 1 && k < 5 ? f.Below : f.Rim * .95f, P(0, up ? 1 : -1, 0), (i, k) => (0, 0), .5f);
                }
                return b;
            }
            // Hand: neun Schwingen fächern sich vom Bug zur Spitze auf, darüber die Deckfedern
            for (int j = 0; j < 9; j++)
            {
                float t = j / 8f; var root = P(-.004f + .092f * t, .0012f * t, .050f - .021f * t * t); var tip = P(.010f + .168f * MathF.Pow(t, .92f), -.0025f, -.060f + .008f * t + .032f * t * t * t); var way = tip - root; var wide = V3.Cross(P(0, 1, 0), way.Normalized()); bool dark = t > f.Dark; float[] at = { 0, .40f, .62f, .80f, .92f, 1 }, half = { .0050f, .0105f - .002f * t, .0100f - .002f * t, .0088f - .002f * t, .0060f - .001f * t, .0008f };
                foreach (bool up in new[] { true, false })
                {
                    var q = new V3[6, 2]; for (int i = 0; i < 6; i++) for (int k = 0; k < 2; k++) { var v = root + way * at[i] + wide * (half[i] * (k * 2 - 1)) + P(0, .0052f * MathF.Sin(MathF.PI * MathF.Min(1, at[i] * .9f)) + .0007f * j + (k == 1 ? .0010f : 0) + (up ? .0003f : -.0003f), 0); q[i, k] = P(v.X * sx, v.Y, v.Z * sz); }
                    Rgb Dye(int i) { float a = at[i]; bool black = dark && a < .99f && a > .55f - .5f * (t - .3f) && !(j >= 7 && i == 4 && f.Dark > 0); return a > (dark ? .98f : .9f) || dark && !black && a > .5f ? f.Tip : black ? up ? f.Hand : f.Hand * 2.0f : up ? f.Cover : f.Below; }
                    b.Mantle(q, (i, k) => Dye(i), P(0, up ? 1 : -1, 0), (i, k) => (0, 0), .4f);
                }
            }
            foreach (bool up in new[] { true, false })
            {
                var q = new V3[6, 4]; for (int i = 0; i < 6; i++) for (int k = 0; k < 4; k++) { float t = i / 5f, s = k / 3f, lead = .058f - .024f * t * t, trail = .058f - .024f * t * t - (.054f - .036f * t); q[i, k] = P((-.004f + .108f * t) * sx, (up ? 1 : .3f) * (.0100f - .004f * t) * MathF.Sin(MathF.PI * (.10f + .72f * MathF.Pow(s, .7f))) + (up ? .0010f : -.0030f), (lead + (trail - lead) * s) * sz); }
                b.Mantle(q, (i, k) => up ? k == 0 ? f.Lead : f.Cover * (1 - .05f * k) : f.Below * (1.2f - .08f * k), P(0, up ? 1 : -1, 0), (i, k) => (0, 0), .4f);
            }
            return b;
        }
        /// <summary>Gefächerter Schwanz ab at nach hinten; spread = halber Öffnungswinkel, len = Länge der Federn.</summary>
        static void Fan(MeshData b, V3 at, float spread, float len, Rgb upper, Rgb lower) => b.At(at.X, at.Y, at.Z).Sheet(10, 2, (u, w) => { float a = (u * 2 - 1) * spread, l = w * (len - len * .14f * MathF.Abs(MathF.Sin(u * 5 * MathF.PI))); return P(MathF.Sin(a) * (l + len * .3f), -.010f * a * a, -MathF.Cos(a) * l); }, upper, lower);

        // ------------------------------------------------------------ Möwe
        /// <summary>Schnabel mit rotem Fleck und Augen; at = Ansatz des Schnabels.</summary>
        static void Beak(MeshData b, V3 at, float eye)
        {
            b.Limb(at, at + P(0, -.0015f, .020f), .0050f, .0036f, Yellow, 6); b.Limb(at + P(0, -.0015f, .020f), at + P(0, -.0060f, .029f), .0036f, .0010f, Yellow, 6); b.Limb(at + P(0, -.0040f, .017f), at + P(0, -.0052f, .022f), .0022f, .0018f, new Rgb(.420f, .030f, .018f), 5);
            foreach (int s in Sides) { b.Limb(at + P(s * eye, .0045f, -.0130f), at + P(s * (eye + .0022f), .0046f, -.0128f), .0031f, .0026f, Yellow * .8f, 6); b.Limb(at + P(s * (eye + .0016f), .0045f, -.0128f), at + P(s * (eye + .0030f), .0046f, -.0126f), .0019f, .0015f, Soot, 5); }
        }
        /// <summary>Fliegende Möwe: Rumpf mit grauem Mantel, gefächerter Schwanz, Schnabel und angelegte Füße; Flügel siehe <see cref="GullWing"/>.</summary>
        public static MeshData GullBody()
        {
            var b = new MeshData(); b.At(0, 0, 0); Plume(b, new[] { (.004f, -.122f, .006f, .004f), (.003f, -.098f, .0165f, .0085f), (.001f, -.066f, .0240f, .0170f), (-.001f, -.028f, .0300f, .0250f), (-.002f, .010f, .0320f, .0275f), (-.001f, .044f, .0275f, .0250f), (.002f, .072f, .0205f, .0200f), (.005f, .092f, .0178f, .0180f), (.0065f, .110f, .0158f, .0158f), (.006f, .124f, .0105f, .0108f), (.005f, .131f, .0030f, .0030f) }, (p, up) => up > .3f && p.Z > -.080f && p.Z < .050f ? Mantled : Down * (up < -.4f ? .92f : 1));
            Beak(b, P(0, .0045f, .127f), .0118f); Fan(b, P(0, .004f, -.094f), .46f, .072f, Down, Down * .82f); b.At(0, 0, 0);
            foreach (int s in Sides) { b.Limb(P(s * .011f, -.019f, -.046f), P(s * .009f, -.0095f, -.094f), .0030f, .0022f, Pinkish, 5); b.Limb(P(s * .009f, -.0095f, -.094f), P(s * .010f, -.0070f, -.118f), .0034f, .0052f, Pinkish * .9f, 5); } return b;
        }
        /// <summary>Möwenflügel: oben grau mit weißem Hinterrand, außen schwarze Schwingen mit weißen Spitzen.</summary>
        public static MeshData GullWing(int part, int side) => Pinion(part, side, GullPinions);
        /// <summary>Ruhende Möwe: aufrechter Hals, angelegte Flügel mit gekreuzten schwarzen Spitzen, Füße auf der Unterlage bei at.</summary>
        static void Gull(MeshData b, V3 at, float yaw)
        {
            b.Group(at.X, at.Y, at.Z, yaw, 1.28f); b.At(0, .028f, 0); Plume(b, new[] { (.016f, -.096f, .005f, .003f), (.020f, -.076f, .0130f, .0075f), (.026f, -.050f, .0200f, .0160f), (.033f, -.014f, .0270f, .0240f), (.042f, .018f, .0265f, .0265f), (.060f, .038f, .0200f, .0215f), (.079f, .046f, .0158f, .0165f), (.094f, .055f, .0156f, .0158f), (.0985f, .068f, .0118f, .0120f), (.0985f, .076f, .0030f, .0030f) }, (p, up) => Down * (up < -.4f ? .9f : 1)); Beak(b, P(0, .0980f, .072f), .0112f);
            foreach (int s in Sides)
            {
                // Flügel: grau, dahinter die weiße Schirmfederkante, dann die langen schwarzen Handschwingen
                b.At(s * .0165f, .062f, -.014f, s * -5, -13).Blob(.0135f, .0205f, .0500f, Mantled, 0, 0, 11); b.At(s * .0135f, .0535f, -.055f, s * -7, -10).Blob(.0100f, .0130f, .0170f, Down, 0, 0, 8); b.At(0, .028f, 0).Limb(P(s * .0125f, .0250f, -.056f), P(s * -.004f, .0210f, -.122f), .0062f, .0012f, Soot, 6); b.Limb(P(s * .0065f, .0290f, -.080f), P(s * .0045f, .0285f, -.084f), .0030f, .0022f, Down, 5);
                b.Limb(P(s * .0115f, .016f, -.004f), P(s * .0120f, -.026f, .002f), .0030f, .0026f, Pinkish, 6); foreach (int k in new[] { -1, 0, 1 }) b.Limb(P(s * .0120f, -.026f, .002f), P(s * .0120f + k * .0075f, -.0275f, .018f), .0024f, .0014f, Pinkish * .92f, 5);
            }
            b.Group(); b.At(0, 0, 0);
        }

        // ------------------------------------------------------------ Graugans
        /// <summary>Ziehende Graugans mit gestrecktem Hals; Flügel siehe <see cref="GooseWing"/>.</summary>
        public static MeshData GooseBody()
        {
            var b = new MeshData(); var back = new Rgb(.205f, .180f, .155f); var neck = new Rgb(.262f, .230f, .198f); var belly = new Rgb(.430f, .405f, .370f); var white = new Rgb(.620f, .610f, .585f); var bill = new Rgb(.620f, .245f, .060f); b.At(0, 0, 0);
            Plume(b, new[] { (.006f, -.185f, .010f, .006f), (.004f, -.150f, .026f, .015f), (.000f, -.100f, .042f, .034f), (-.004f, -.045f, .052f, .046f), (-.004f, .010f, .050f, .045f), (.000f, .055f, .040f, .037f), (.006f, .090f, .026f, .025f), (.010f, .125f, .0185f, .0190f), (.013f, .165f, .0155f, .0160f), (.016f, .200f, .0150f, .0155f), (.019f, .222f, .0190f, .0195f), (.019f, .243f, .0170f, .0175f), (.016f, .258f, .0100f, .0110f), (.015f, .264f, .0030f, .0030f) },
                (p, up) => (p.Z < -.10f ? up > .5f && p.Z < -.14f ? white : up > 0 ? white * .75f : white : p.Z > .10f ? neck : up > .25f ? back : up > -.3f ? neck : belly * (.72f + .5f * MeshData.Hash((int)(p.Z * 900), (int)(p.X * 900)))));
            b.Limb(P(0, .0165f, .256f), P(0, .0140f, .276f), .0095f, .0072f, bill, 7); b.Limb(P(0, .0140f, .276f), P(0, .0105f, .292f), .0072f, .0032f, bill * 1.1f, 7); foreach (int s in Sides) b.At(s * .0165f, .0250f, .2340f).Blob(.0034f, .0034f, .0034f, Soot, 0, 0, 6); Fan(b, P(0, .006f, -.158f), .42f, .072f, new Rgb(.120f, .105f, .092f), white * .8f); b.At(0, 0, 0);
            foreach (int s in Sides) b.Limb(P(s * .014f, -.026f, -.095f), P(s * .012f, -.012f, -.175f), .0060f, .0075f, Pinkish * .8f, 5); return b;
        }
        /// <summary>Gänseflügel: breit, vorn silbergrau, die Schwingen dunkel.</summary>
        public static MeshData GooseWing(int part, int side) => Pinion(part, side, GoosePinions);

        // ------------------------------------------------------------ Hühner und Enten
        /// <summary>Huhn beim Picken: 0 weiße Henne, 1 rotbraune Henne, 2 Hahn mit goldenem Behang und Sichelfedern.</summary>
        public static MeshData Hen(int v)
        {
            bool cock = v == 2; var b = new MeshData(); var body = (v == 0 ? new Rgb(.600f, .570f, .505f) : v == 1 ? new Rgb(.255f, .108f, .044f) : new Rgb(.046f, .038f, .034f)).As(Mat.Fur); var hackle = (v == 0 ? body * 1.04f : v == 1 ? new Rgb(.360f, .165f, .058f) : new Rgb(.440f, .175f, .036f)).As(Mat.Fur); var tail = (v == 0 ? body * .88f : v == 1 ? new Rgb(.060f, .036f, .028f) : new Rgb(.014f, .040f, .030f)).As(Mat.Fur);
            var red = new Rgb(.400f, .016f, .014f); var horn = new Rgb(.500f, .330f, .100f); var shank = new Rgb(.500f, .320f, .085f); b.At(0, 0, 0); float m(V3 p) => .86f + .28f * MeshData.Hash((int)(p.Z * 700) + 90, (int)(p.X * 700) + (int)(p.Y * 700));
            Plume(b, new[] { (.122f, -.078f, .010f, .010f), (.112f, -.058f, .0290f, .0280f), (.100f, -.024f, .0440f, .0425f), (.099f, .012f, .0445f, .0445f), (.111f, .040f, .0350f, .0360f), (.131f, .055f, .0262f, .0270f), (.152f, .062f, .0196f, .0204f), (.170f, .066f, .0165f, .0170f), (.184f, .072f, .0170f, .0170f), (.1895f, .084f, .0135f, .0135f), (.188f, .093f, .0060f, .0060f) }, (p, up) => (p.Y > .122f && p.Z > .02f || cock && p.Z < -.030f && up > 0 ? hackle : p.Y > .176f ? hackle * .95f : body) * m(p));
            foreach (int s in Sides)
            {
                // angelegter Flügel, darüber zwei Reihen Deckfedern, hinten die Schwingen
                b.At(s * .0350f, .108f, -.012f, s * 13, -9).Blob(.0120f, .0250f, .0480f, (cock ? hackle * .62f : body * .88f), 0, 0, 10); for (int i = 0; i < 3; i++) b.At(0, 0, 0).Limb(P(s * .0375f, .113f - .009f * i, -.034f), P(s * .0235f, .113f - .010f * i, -.082f + .006f * i), .0066f, .0022f, tail * (cock ? 1.6f : .95f), 5);
                b.At(s * .021f, .062f, .006f).Blob(.0135f, .0220f, .0165f, body * .92f, 0, 0, 7); b.At(0, 0, 0).Limb(P(s * .021f, .048f, .004f), P(s * .021f, .008f, .010f), .0046f, .0040f, shank, 6); foreach (int k in new[] { -1, 0, 1 }) b.Limb(P(s * .021f, .007f, .010f), P(s * .021f + k * .0125f, .0025f, .034f - .004f * k * k), .0034f, .0018f, shank * .92f, 5); b.Limb(P(s * .021f, .007f, .010f), P(s * .021f, .0025f, -.005f), .0030f, .0016f, shank * .9f, 5); if (cock) b.Limb(P(s * .021f, .020f, .006f), P(s * .020f, .021f, -.006f), .0028f, .0008f, horn, 5);
                b.At(s * .0068f, .166f - (cock ? .004f : 0), .0900f).Blob(.0034f, cock ? .0135f : .0085f, .0052f, red, 0, 0, 7); b.At(s * .0145f, .1885f, .0790f).Blob(.0030f, .0044f, .0046f, red * 1.1f, 0, 0, 7); b.At(s * .0168f, .1895f, .0795f).Blob(.0018f, .0025f, .0025f, Soot, 0, 0, 5);
            }
            b.At(0, 0, 0).Limb(P(0, .1880f, .0915f), P(0, .1835f, .1130f), .0066f, .0014f, horn, 6); for (int i = 0; i < 5; i++) { float k = MathF.Sin((i + .8f) / 5.6f * MathF.PI) * (cock ? 1.75f : 1); b.At(0, .2005f - .0010f * i * (i > 2 ? 1 : 0), .0930f - .0088f * i, 0, -14).Blob(.0026f, .0100f * k, .0056f, red, 0, 0, 6); }
            // Schwanz: Hennen ein steiler Fächer, der Hahn trägt Sicheln im Bogen
            b.At(0, 0, 0); if (!cock) for (int i = -3; i <= 3; i++) b.Shake(new[] { P(i * .0030f, .114f, -.060f), P(i * .0105f - .0062f, .160f - .0030f * i * i, -.092f), P(i * .0130f, .176f - .0036f * i * i, -.106f), P(i * .0105f + .0062f, .160f - .0030f * i * i, -.092f) }, new[] { (0f, 0f), (.05f, -.01f), (.07f, 0f), (.05f, .01f) }, P(i * .3f, .5f, .8f).Normalized(), tail * (1 - .05f * Math.Abs(i)), i * .1f);
            if (!cock) for (int i = -3; i <= 3; i++) b.Shake(new[] { P(i * .0030f, .114f, -.060f), P(i * .0105f + .0062f, .160f - .0030f * i * i, -.092f), P(i * .0130f, .176f - .0036f * i * i, -.106f), P(i * .0105f - .0062f, .160f - .0030f * i * i, -.092f) }, new[] { (0f, 0f), (.05f, .01f), (.07f, 0f), (.05f, -.01f) }, P(i * -.3f, -.5f, -.8f).Normalized(), tail * .75f, i * .1f);
            else for (int i = 0; i < 9; i++) { float x = (i % 3 - 1) * .0090f, k = 1 - .12f * (i / 3) - .06f * MathF.Abs(i % 3 - 1); var q = new (V3 p, float a, float d)[6]; for (int j = 0; j < 6; j++) { float t = j / 5f, a = .55f + 2.35f * t; q[j] = (P(x * (1 + 1.6f * t), .114f + .070f * k * MathF.Sin(a * .92f) * (.35f + .65f * MathF.Min(1, t * 2.2f)) - .018f * (i / 3), -.060f - .092f * k * t), .0060f * MathF.Sin(MathF.PI * (.18f + .78f * t)) + .0008f, .0022f); } b.Tube(tail * (1 + .5f * MeshData.Hash(i, 71)), 6, q); }
            return b;
        }
        /// <summary>Stockente auf dem Wasser (Wasserlinie bei 0): 0 Erpel, 1 Ente.</summary>
        public static MeshData Duck(int v)
        {
            bool drake = v == 0; var b = new MeshData(); b.At(0, 0, 0); Rgb F(float r, float g, float c) => new Rgb(r, g, c, Mat.Fur); Rgb green = F(.010f, .062f, .034f), white = F(.560f, .545f, .505f), chest = F(.108f, .044f, .026f), flank = F(.560f, .550f, .530f), back = F(.250f, .215f, .180f), rump = F(.018f, .018f, .018f), dun = F(.225f, .150f, .088f);
            float m(V3 p) => .62f + .76f * MeshData.Hash((int)(p.Z * 800) + 60, (int)(p.X * 800) + (int)(p.Y * 800));
            Plume(b, new[] { (.056f, -.128f, .009f, .005f), (.047f, -.104f, .0260f, .0150f), (.036f, -.084f, .0400f, .0290f), (.028f, -.050f, .0540f, .0420f), (.024f, -.006f, .0590f, .0480f), (.026f, .038f, .0520f, .0450f), (.034f, .066f, .0400f, .0380f), (.050f, .082f, .0285f, .0290f), (.0620f, .0860f, .0235f, .0240f), (.0690f, .0870f, .0218f, .0224f), (.0860f, .0890f, .0196f, .0206f), (.1040f, .0940f, .0212f, .0216f), (.1130f, .1080f, .0205f, .0200f), (.1100f, .1230f, .0130f, .0125f), (.1080f, .1280f, .0040f, .0040f) },
                (p, up) => !drake ? dun * m(p) * (p.Y > .10f && up > .5f ? .6f : 1) : p.Y > .078f && p.Z > .05f ? green * (up > .2f ? 1.5f : 1) : p.Y > .064f && p.Z > .05f ? white : p.Z > .040f ? chest : p.Z < -.112f ? white : p.Z < -.074f ? rump : up > .35f ? back : flank * (.86f + .28f * m(p)), 14);
            foreach (int s in Sides)
            {
                b.At(s * .0400f, .0485f, -.026f, s * 13, -7).Blob(.0135f, .0235f, .0660f, drake ? back * 1.25f : dun * .74f, 0, 0, 11); b.At(s * .0445f, .0455f, -.056f, s * 16, -7).Blob(.0062f, .0085f, .0180f, F(.030f, .052f, .210f), 0, 0, 7); for (int i = 0; i < 2; i++) b.At(0, 0, 0).Limb(P(s * .029f, .055f - .008f * i, -.068f), P(s * .006f, .058f - .006f * i, -.120f), .0070f, .0018f, (drake ? back : dun) * .55f, 5);
                b.At(s * .0188f, .1165f, .1090f).Blob(.0030f, .0036f, .0036f, Soot, 0, 0, 6);
            }
            var bill = drake ? new Rgb(.480f, .420f, .065f) : new Rgb(.400f, .200f, .070f); b.At(0, .1060f, .1290f, 0, 10).Blob(.0108f, .0072f, .0130f, bill, 0, 0, 8); b.At(0, .1015f, .1440f, 0, 4).Blob(.0120f, .0036f, .0150f, bill, 0, 0, 8); b.At(0, .0985f, .1570f).Blob(.0035f, .0016f, .0025f, Soot, 0, 0, 5);
            if (drake) foreach (int s in Sides) b.At(0, 0, 0).Tube(rump, 5, (P(s * .005f, .056f, -.104f), .0042f, .0030f), (P(s * .007f, .072f, -.112f), .0036f, .0026f), (P(s * .008f, .078f, -.104f), .0026f, .0020f), (P(s * .008f, .072f, -.098f), .0010f, .0010f)); return b;
        }

        // ------------------------------------------------------------ Falter
        /// <summary>Rechtes Flügelpaar eines Falters, Drehpunkt am Leib: heller Grund, dunkler Saum.</summary>
        public static MeshData Moth()
        {
            var b = new MeshData(); b.At(0, 0, 0); var fore = new[] { P(0, 0, .002f), P(.020f, 0, .024f), P(.041f, 0, .032f), P(.046f, 0, .026f), P(.040f, 0, .006f), P(.028f, 0, -.006f), P(0, 0, -.004f) }; var hind = new[] { P(0, 0, -.002f), P(.026f, 0, -.004f), P(.033f, 0, -.014f), P(.028f, 0, -.028f), P(.016f, 0, -.033f), P(.006f, 0, -.024f) };
            void Lobe(V3[] p, float h) { var c = P(0, 0, 0); foreach (var q in p) c += q; c *= 1f / p.Length; for (int i = 0; i < p.Length; i++) { var q = p[i]; var r = p[(i + 1) % p.Length]; foreach (int up in Sides) { var inside = c + P(0, -up, 0); V3 In(V3 a) => c + (a - c) * .74f + P(0, h, 0); V3 Up(V3 a) => a + P(0, h, 0); b.Triangle(P(c.X, h, c.Z), In(q), In(r), inside, new Rgb(1, 1, 1) * (up > 0 ? 1 : .6f)); b.Triangle(In(q), Up(q), Up(r), inside, new Rgb(.16f, .13f, .12f)); b.Triangle(In(q), Up(r), In(r), inside, new Rgb(.16f, .13f, .12f)); } } }
            Lobe(hind, 0); Lobe(fore, .0006f); b.Limb(P(0, 0, -.016f), P(0, .001f, .012f), .0014f, .0018f, new Rgb(.05f, .04f, .035f), 5); return b;
        }
    }
}
