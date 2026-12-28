using System;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Klingen, Spitzen, Armbrust und Werkzeugköpfe. Griff im Ursprung, Schaft entlang +Z, Schneide nach −Y.</summary>
    public static partial class Models
    {
        // ------------------------------------------------------------ Klingen und Spitzen
        /// <summary>
        /// Zweischneidige Klinge: gewölbte Flächen mit Hohlkehle, blank geschliffene Schneiden. w = halbe Breite, t = halbe Dicke,
        /// keel = wie weit die Hohlkehle reicht (0 = keine), slim = Verjüngung bis zur Spitze.
        /// </summary>
        static void Honed(MeshData b, float z, float len, float w, float t, Rgb c, float keel = .62f, float slim = .30f)
        {
            float Wide(float u) => w * (1 - slim * u) * MathF.Min(1, MathF.Pow(MathF.Max(0, (1 - u) / .13f), .62f)); float Groove(float u, float k) => u > keel ? 0 : MathF.Max(0, 1 - k * k * 9) * Math.Clamp((keel - u) * 9, 0, 1);
            V3 At(float u, float v, int s) { float k = 2 * v - 1, x = t * (1 - .42f * u) * (1 - MathF.Pow(MathF.Abs(k), 1.7f)) * MathF.Min(1, MathF.Sqrt(MathF.Max(0, (1 - u) / .10f))); return P(s * x * (1 - .62f * Groove(u, k)), k * Wide(u), z + u * len); }
            Rgb Tint(float u, float v) { float k = MathF.Abs(2 * v - 1); return c * (Groove(u, 2 * v - 1) > .25f ? .74f : k > .7f ? 1.16f : 1); }
            b.At(0, 0, 0); foreach (int s in new[] { -1, 1 }) b.Shell(11, 8, (u, v) => At(u, v, s), Tint, s > 0);
        }
        /// <summary>Blattförmige Spieß- oder Lanzenspitze mit Mittelgrat und Tülle.</summary>
        static void Point(MeshData b, float z, float l, float w, Rgb c)
        {
            w *= .74f; float Wide(float u) => w * (u < .30f ? .30f + .70f * MathF.Sin(u / .30f * MathF.PI / 2) : MathF.Pow(MathF.Max(0, 1 - (u - .30f) / .70f), .86f)); b.At(0, 0, 0);
            foreach (int s in new[] { -1, 1 }) b.Shell(9, 4, (u, v) => { float k = 2 * v - 1; return P(s * w * .34f * (1 - .55f * u) * (1 - MathF.Abs(k)) * MathF.Min(1, (1 - u) * 6), k * Wide(u), z + u * l); }, (u, v) => c * (MathF.Abs(2 * v - 1) > .8f ? 1.14f : .96f), s > 0);
            b.Tube(Iron * .74f, 8, (P(0, 0, z - .062f), w * .62f, w * .62f), (P(0, 0, z - .056f), w * .66f, w * .66f), (P(0, 0, z - .020f), w * .50f, w * .50f), (P(0, 0, z + l * .16f), w * .30f, w * .34f), (P(0, 0, z + l * .34f), w * .10f, w * .12f));
        }
        /// <summary>Dünnes Blech oder Brett: Vorder- und Rückseite im Abstand t, ringsum geschlossen.</summary>
        static void Plate(MeshData b, int nu, int nv, Func<float, float, V3> f, float t, Func<float, float, Rgb> c, Rgb edge)
        {
            const float e = .01f; V3 Side(float u, float v, float q) { float x = Math.Clamp(u, e, 1 - e), y = Math.Clamp(v, e, 1 - e); return f(u, v) + V3.Cross(f(x + e, y) - f(x - e, y), f(x, y + e) - f(x, y - e)).Normalized() * (q * t); }
            b.At(0, 0, 0).Shell(nu, nv, (u, v) => Side(u, v, .5f), c); b.Shell(nu, nv, (u, v) => Side(u, v, -.5f), c, true); if (MeshData.Coarse) return;
            b.Shell(nu, 1, (u, q) => Side(u, 0, q - .5f), (u, q) => edge, true); b.Shell(nu, 1, (u, q) => Side(u, 1, q - .5f), (u, q) => edge); b.Shell(nv, 1, (v, q) => Side(0, v, q - .5f), (v, q) => edge); b.Shell(nv, 1, (v, q) => Side(1, v, q - .5f), (v, q) => edge, true);
        }
        /// <summary>Einhändiges Schwert mit Scheibenknauf.</summary>
        static void Blade(MeshData b)
        {
            Haft(b, -.055f, .048f, .0125f, Leather * .6f); Wrap(b, -.05f, .045f, .0125f, Leather * .72f, 7); b.At(-.0105f, 0, -.069f, 90, 90).Lathe(16, Brass, 1, 1, (0, 0), (.0135f, .0008f), (.0205f, .0055f), (.0215f, .0105f), (.0205f, .0155f), (.0135f, .0202f), (0, .021f));
            b.At(0, 0, 0).Tube(Brass * .95f, 8, (P(0, -.068f, .060f), .0062f, .0082f), (P(0, -.062f, .059f), .0064f, .0078f), (P(0, -.030f, .054f), .0066f, .0066f), (P(0, 0, .053f), .0108f, .0082f), (P(0, .030f, .054f), .0066f, .0066f), (P(0, .062f, .059f), .0064f, .0078f), (P(0, .068f, .060f), .0062f, .0082f));
            Honed(b, .058f, .47f, .0245f, .0068f, Iron * 1.16f);
        }

        // ------------------------------------------------------------ Armbrust
        /// <summary>
        /// Armbrust in der rechten Hand: gerundete Säule mit Nuss, langem Abzug und Steigbügel, der Bogen aus Horn und Sehne geschichtet.
        /// Die Sehnenmitte mit dem Bolzen hängt am Knochen Extra.
        /// </summary>
        static void CrossbowIn(Model m, int o, Rgb team)
        {
            var b = m.Parts[0].Mesh; InHand(b, o, true, a =>
            {
                var wood = Wood * .80f; a.At(0, 0, 0).Tube(wood, 10, (P(0, .021f, -.206f), .0060f, .0150f), (P(0, .021f, -.200f), .0092f, .0205f), (P(0, .023f, -.150f), .0098f, .0190f), (P(0, .027f, -.080f), .0100f, .0158f), (P(0, .033f, -.022f), .0112f, .0176f), (P(0, .038f, .024f), .0126f, .0200f), (P(0, .041f, .075f), .0118f, .0170f), (P(0, .045f, .190f), .0106f, .0140f), (P(0, .049f, .280f), .0118f, .0146f), (P(0, .050f, .312f), .0118f, .0146f), (P(0, .050f, .318f), .0080f, .0100f));
                // Laufrinne aus Bein, Schlossplatte, Nuss, Abzugsstange
                a.Beam(P(0, .0585f, .034f), P(0, .0625f, .304f), .0080f, .0036f, Bone * .86f); foreach (int s in new[] { -1, 1 }) a.Beam(P(s * .0122f, .038f, -.006f), P(s * .0122f, .040f, .052f), .0022f, .0190f, Iron * .72f); a.Limb(P(-.0105f, .0565f, .014f), P(.0105f, .0565f, .014f), .0098f, .0098f, Bone, 10);
                a.Tube(Iron * .62f, 6, (P(0, .020f, .022f), .0034f, .0034f), (P(0, .004f, .004f), .0034f, .0034f), (P(0, -.012f, -.040f), .0032f, .0032f), (P(0, -.016f, -.105f), .0030f, .0042f), (P(0, -.013f, -.128f), .0028f, .0046f));
                // Bogen: außen Sehnenbelag, innen Horn, in der Mitte mit Hanf verschnürt
                foreach (int s in new[] { -1, 1 })
                {
                    a.Tube(DarkWood * .86f, 8, (P(0, .051f, .292f), .0084f, .0135f), (P(s * .040f, .051f, .291f), .0082f, .0132f), (P(s * .085f, .052f, .284f), .0074f, .0122f), (P(s * .130f, .053f, .266f), .0064f, .0108f), (P(s * .172f, .054f, .238f), .0052f, .0088f), (P(s * .203f, .055f, .205f), .0042f, .0066f), (P(s * .214f, .055f, .190f), .0040f, .0056f), (P(s * .222f, .055f, .184f), .0030f, .0040f));
                    foreach (var (x, z) in new[] { (.090f, .283f), (.150f, .254f) }) a.Limb(P(s * (x - .006f), .0525f, z + .0025f), P(s * (x + .006f), .0535f, z - .0025f), .0128f, .0124f, team.As(Mat.Leather) * .9f, 8);
                    for (int i = 0; i < 4; i++) a.Limb(P(s * (.013f + .0072f * i), .051f, .292f), P(s * (.0188f + .0072f * i), .051f, .2918f), .0150f, .0150f, Rope * (i % 2 == 0 ? .95f : .8f), 8); a.Limb(P(s * .013f, .064f, .280f), P(s * .036f, .040f, .300f), .0040f, .0040f, Rope, 5);
                }
                // Steigbügel zum Spannen
                V3 Loop(float q) => P(MathF.Sin(q) * .031f * (1 - .25f * MathF.Cos(q)), .049f, .350f - MathF.Cos(q) * .036f); const int n = 12; for (int i = 0; i < n; i++) a.At(0, 0, 0).Limb(Loop(i * MathF.PI * 2 / n), Loop((i + 1) * MathF.PI * 2 / n), .0036f, .0036f, Iron * .72f, 6);
            });
            var hook = P(0, .07f, .19f); m.Rig.Joint[o + Bones.Extra] = GripR + hook; b.Group(GripR.X, GripR.Y, GripR.Z); b.Weigh = p => (o + Bones.HandR, o + Bones.Extra, MathF.Abs(p.X - GripR.X) < .02f ? 1 : 0); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(s * .213f, .057f, .19f), P(s * .003f, .07f, .19f), .0034f, .0034f, new Rgb(0xD8CFB8)); b.Group();
            On(b, o + Bones.Extra); b.Group(GripR.X, GripR.Y + .07f, GripR.Z + .19f); Arrow(b, P(0, .004f, 0), P(0, .004f, .175f), 1.25f); b.Group();
        }

        // ------------------------------------------------------------ Werkzeugköpfe
        /// <summary>Spitzhacke am Schaft bei z: nach vorn (−Y) spitz, hinten zur Breithacke ausgeschmiedet.</summary>
        static void PickHead(MeshData a, float z, float s, Rgb iron)
        {
            V3 Arc(float y) => P(0, y * s, z - 1.3f * y * y * s); a.At(0, 0, 0).Tube(iron, 8, (Arc(-.215f), .0014f * s, .0014f * s), (Arc(-.190f), .0052f * s, .0056f * s), (Arc(-.140f), .0098f * s, .0104f * s), (Arc(-.080f), .0132f * s, .0138f * s), (Arc(-.030f), .0150f * s, .0172f * s), (Arc(.030f), .0150f * s, .0172f * s), (Arc(.080f), .0150f * s, .0128f * s), (Arc(.130f), .0186f * s, .0078f * s), (Arc(.172f), .0228f * s, .0030f * s));
            a.Tube(iron * .74f, 10, (P(0, 0, z - .034f * s), .0190f * s, .0225f * s), (P(0, 0, z - .028f * s), .0215f * s, .0255f * s), (P(0, 0, z + .022f * s), .0215f * s, .0255f * s), (P(0, 0, z + .028f * s), .0190f * s, .0225f * s)); a.Limb(P(0, 0, z + .020f * s), P(0, 0, z + .036f * s), .0110f, .0110f, Wood * .9f, 7);
        }
        /// <summary>Schmiedehammer: runde Bahn nach −Y, gegenüber die Finne.</summary>
        static void HammerHead(MeshData a, float z, float s, Rgb iron)
        {
            V3 Q(float y) => P(0, y * s, z); a.At(0, 0, 0).Tube(iron, 10, (Q(-.080f), .0205f * s, .0205f * s), (Q(-.077f), .0222f * s, .0222f * s), (Q(-.058f), .0222f * s, .0222f * s), (Q(-.044f), .0172f * s, .0172f * s), (Q(-.022f), .0172f * s, .0190f * s), (Q(-.012f), .0196f * s, .0228f * s), (Q(.012f), .0196f * s, .0228f * s), (Q(.022f), .0172f * s, .0185f * s), (Q(.048f), .0178f * s, .0100f * s), (Q(.064f), .0184f * s, .0030f * s)); a.Limb(P(0, 0, z + .014f * s), P(0, 0, z + .030f * s), .0100f, .0100f, Wood * .9f, 7);
        }
        /// <summary>Haue: geschwungenes Blatt an einer Tülle, vom Schmiedefeuer dunkel und voller Erde, nur die Schneide ist vom Gebrauch blank. Das Blatt steht nach oben ab: Beim Hacken liegt die Hand so am Stiel, dass es zum Boden zeigt.</summary>
        static void HoeHead(MeshData a, float z, Rgb iron)
        {
            var dull = Rgb.Mix(iron, new Rgb(.165f, .120f, .082f, Mat.Metal), .62f) * .62f; a.At(0, 0, 0).Tube(dull * .9f, 9, (P(0, 0, z - .045f), .0140f, .0140f), (P(0, 0, z - .040f), .0162f, .0162f), (P(0, 0, z + .012f), .0170f, .0170f), (P(0, 0, z + .020f), .0130f, .0130f));
            Plate(a, 8, 8, (u, v) => { float x = 2 * u - 1, half = .019f + .035f * MathF.Pow(v, .60f); return P(-x * half, .010f + .102f * v - .009f * x * x * v, z + .004f - .012f * v - .036f * v * v + .006f * x * x); }, .0056f, (u, v) => v > .88f ? iron * .74f : dull * (.86f + .28f * MathF.Abs(MathF.Sin(u * 5 + v * 3))), dull * .8f);
        }
    }
}
