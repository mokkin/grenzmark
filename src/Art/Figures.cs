using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Knochen, gezählt ab dem ersten Knochen des jeweiligen Körpers.</summary>
    public static class Bones
    {
        public const int Hips = 0, Chest = 1, Head = 2, ArmR = 3, ForeR = 4, HandR = 5, ArmL = 6, ForeL = 7, HandL = 8, LegR = 9, ShinR = 10, FootR = 11, LegL = 12, ShinL = 13, FootL = 14, Cape = 15, Cape2 = 16, Extra = 17, Man = 18;
        /// <summary>Vierbeiner: danach je Bein drei Knochen (vorn links, vorn rechts, hinten links, hinten rechts).</summary>
        public const int Body = 0, Rump = 1, Neck = 2, Skull = 3, Tail = 4, Tail2 = 5, Legs = 6, Quad = 18;
        public const int Frame = 0, Mover = 1, Winch = 2, Wheel = 3;
        /// <summary>Griffmitte der rechten Hand in Ruhelage; links gespiegelt.</summary>
        public static readonly V3 Grip = Models.NewGrip();
    }

    /// <summary>Einheiten mit Skelett und weicher Haut. Ruhelage: aufrecht, Arme hängen; Waffen zeigen in der Hand nach +Z.</summary>
    public static partial class Models
    {
        static V3 GripR => new V3(.18f, .255f, .012f); static V3 GripL => new V3(-.18f, .255f, .012f);     // Schnittmaß vor dem Umformen
        static float Step(float a, float b, float x) { x = (x - a) / (b - a); x = x < 0 ? 0 : x > 1 ? 1 : x; return x * x * (3 - 2 * x); }

        static int AddMan(Rig r)
        {
            int o = r.Count; foreach (var j in Human) r.Add(j.X, j.Y, j.Z); return o;
        }
        // ------------------------------------------------------------ Körper
        static void Trunked(MeshData b, int o) => b.Weigh = p =>
        {
            if (p.Y < .31f) { float t = Step(.325f, .16f, p.Y) * .86f * Step(0, .045f, MathF.Abs(p.X)); return (o + Bones.Hips, o + (p.X > 0 ? Bones.LegR : Bones.LegL), t); }
            if (p.Y < .5f) return (o + Bones.Hips, o + Bones.Chest, Step(.35f, .48f, p.Y)); return (o + Bones.Chest, o + Bones.Head, Step(.615f, .67f, p.Y));
        };
        static void On(MeshData b, int bone) { b.Weigh = null; b.Bone = bone; b.Group(); }

        static void Trunk(MeshData b, int o, Rgb tunic, Rgb trim, float hem = .18f, float flare = .158f, bool belt = true)
        {
            Trunked(b, o); b.At(0, 0, 0).Lathe(18, tunic, 1, .72f, (0, hem + .04f), (flare, hem), (flare * .94f, hem + .06f), (.139f, .315f), (.124f, .368f), (.128f, .42f), (.142f, .48f), (.151f, .53f), (.148f, .567f), (.118f, .612f), (.055f, .642f));
            b.At(0, 0, 0).Lathe(18, trim, 1, .72f, (flare - .004f, hem - .002f), (flare + .008f, hem), (flare + .004f, hem + .03f), (flare - .006f, hem + .032f)); b.At(0, 0, 0).Lathe(12, trim, 1, .82f, (.05f, .622f), (.083f, .617f), (.079f, .648f), (.05f, .66f));
            // Falten im Schoß
            for (int i = 0; i < 12; i++) { float a = i * MathF.PI / 6 + .2f, c = MathF.Cos(a), s = MathF.Sin(a); b.At(0, 0, 0).Beam(P(c * .131f, .335f, s * .131f * .72f), P(c * (flare + .001f), hem + .034f, s * (flare + .001f) * .72f), .014f, .007f, tunic * (i % 2 == 0 ? .82f : 1.08f)); }
            if (!belt) return;
            b.At(0, 0, 0).Lathe(18, Leather * .8f, 1, .75f, (.12f, .35f), (.144f, .354f), (.142f, .396f), (.12f, .402f)); b.At(0, .355f, .104f).Box(.048f, .042f, .014f, Brass); b.At(0, .364f, .108f).Box(.026f, .022f, .014f, Leather * .55f); b.At(0, 0, 0).Beam(P(.034f, .372f, .108f), P(.05f, .255f, .122f), .02f, .007f, Leather * .75f);
            for (int i = 0; i < 6; i++) { float a = -.4f + i * .75f + (i > 2 ? .6f : 0); b.At(MathF.Sin(a) * .144f, .376f, MathF.Cos(a) * .108f).Blob(.007f, .007f, .007f, Brass, 0, 0, 5); }
        }
        /// <summary>Riemen schräg über Brust und Rücken, liegt am Körper an; side = Schulter, über die er läuft.</summary>
        static void Strap(MeshData b, int o, float side, float w, Rgb c, float off = .006f)
        {
            static float Girth(float y) => y < .42f ? .124f + (y - .36f) * .07f : y < .53f ? .128f + (y - .42f) * .21f : y < .567f ? .151f - (y - .53f) * .08f : .148f - (y - .567f) * .9f;
            Trunked(b, o); V3 Q(float a) { float s = MathF.Sin(a), y = .497f + .107f * MathF.Cos(a), r = Girth(y) + off, x = side * MathF.Cos(a) * MathF.Min(r * .92f, .1f), z = .73f * MathF.Sqrt(MathF.Max(0, r * r - x * x)); return P(x, y, z * MathF.Tanh(s * 4)); }
            for (int i = 0; i < 24; i++) { V3 p = Q(i * .2618f), q = Q((i + 1) * .2618f), m = (p + q) * .5f, n = P(m.X, 0, m.Z * 1.8f).Normalized() * .006f; b.At(0, 0, 0).Slab(p + P(0, w * .5f, 0), q + P(0, w * .5f, 0), q - P(0, w * .5f, 0), p - P(0, w * .5f, 0), .006f, m - n * 10, c, c * .7f); }
        }
        /// <summary>Umhängetasche, Beutel und Messer am Gürtel.</summary>
        static void Gear(MeshData b, int o, int v)
        {
            On(b, o + Bones.Hips); float s = v % 2 == 0 ? 1 : -1; b.At(s * .128f, .27f, -.035f, s * 70).Box(.075f, .078f, .036f, Leather * 1.1f, .88f); b.At(s * .134f, .31f, -.034f, s * 70).Box(.08f, .042f, .042f, Leather * .85f, .92f); b.At(s * .156f, .318f, -.028f).Blob(.008f, .008f, .008f, Brass, 0, 0, 5);
            b.At(0, 0, 0).Limb(P(-s * .13f, .375f, .035f), P(-s * .148f, .265f, .03f), .014f, .009f, Leather * .6f, 6); b.Limb(P(-s * .129f, .38f, .035f), P(-s * .126f, .425f, .037f), .009f, .011f, DarkWood * 1.3f, 6); b.At(-s * .127f, .38f, .036f).Blob(.017f, .006f, .012f, Brass, 0, 0, 6); b.At(0, 0, 0);
        }
        static void Legs(MeshData b, int o, Rgb hose, Rgb boot, int plate = 0)
        {
            foreach (int s in new[] { 1, -1 })
            {
                int l = o + (s > 0 ? Bones.LegR : Bones.LegL); float x = s * .066f; b.Group(); b.Weigh = p => p.Y > .02f ? (l, l + 1, Step(.15f, .08f, p.Y)) : (l + 1, l + 2, Step(-.03f, -.062f, p.Y));
                b.At(0, 0, 0).Tube(hose, 11, (P(x, .33f, 0), .046f, .05f), (P(x, .27f, 0), .053f, .056f), (P(x, .2f, .002f), .051f, .054f), (P(x, .145f, .004f), .046f, .049f), (P(x, .11f, .005f), .044f, .048f), (P(x, .075f, .0f), .043f, .047f), (P(x, .03f, -.005f), .041f, .047f), (P(x, -.02f, -.003f), .032f, .035f));
                for (int i = 0; i < 3; i++) b.At(x, .088f - .028f * i, -.002f).Lathe(10, hose * .8f, 1, 1.08f, (.041f, 0), (.0465f, .003f), (.0465f, .009f), (.041f, .012f));         // Wadenwickel
                b.At(0, 0, 0).Tube(boot, 11, (P(x, .026f, -.004f), .049f, .053f), (P(x, .0f, -.004f), .045f, .05f), (P(x, -.035f, -.001f), .037f, .043f), (P(x, -.062f, .004f), .038f, .046f)); b.At(x, .008f, -.004f).Lathe(11, boot * 1.18f, 1, 1.06f, (.046f, 0), (.055f, .004f), (.057f, .024f), (.048f, .03f)); b.At(x, -.026f, -.001f).Lathe(11, boot * .7f, 1, 1.12f, (.036f, 0), (.043f, .002f), (.043f, .012f), (.036f, .014f)); b.At(x + s * .041f, -.02f, .01f).Blob(.007f, .008f, .008f, Brass, 0, 0, 5);
                if (plate > 0)
                {
                    b.At(0, 0, 0).Tube(Iron * .95f, 11, (P(x, .082f, .006f), .046f, .052f), (P(x, .06f, .004f), .05f, .057f), (P(x, .02f, .0f), .047f, .053f), (P(x, -.03f, .0f), .04f, .044f)); b.At(0, 0, 0).Beam(P(x, .075f, .06f), P(x, -.02f, .048f), .008f, .008f, Iron * 1.15f);
                    b.Weigh = null; b.Bone = l + 1; b.At(x, .112f, .036f).Blob(.043f, .036f, .026f, Iron * 1.08f, 0, 0, 10); b.At(x + s * .036f, .112f, .012f).Blob(.012f, .028f, .026f, Iron * .9f, 0, 0, 8); if (plate > 1) { b.Bone = l; b.At(0, 0, 0).Tube(Iron, 11, (P(x, .26f, .004f), .063f, .067f), (P(x, .2f, .004f), .06f, .064f), (P(x, .145f, .006f), .051f, .055f)); }
                }
                b.Weigh = null; b.Bone = l + 2; b.At(0, 0, 0).Tube(plate > 0 ? Iron * .85f : boot, 9, (P(x, -.05f, -.042f), .02f, .02f), (P(x, -.056f, -.022f), .036f, .029f), (P(x, -.052f, .012f), .038f, .032f), (P(x, -.061f, .05f), .038f, .023f), (P(x, -.067f, .084f), .032f, .017f), (P(x, -.07f, .104f), .016f, .011f));
                b.At(x, -.086f, .03f).Box(.07f, .012f, .125f, boot * .45f, .97f); b.At(x, -.086f, -.028f).Box(.056f, .018f, .04f, boot * .4f, .95f);
            }
            b.At(0, 0, 0);
        }
        /// <summary>Arm. kind: 0 aufgekrempeltes Hemd, 1 langer Ärmel mit Armschiene, 2 Kettenhemd mit Lederstulpe, 3 Platte, 4 bloß und kräftig mit Armreif.</summary>
        static void ArmOf(MeshData b, int o, int s, Rgb sleeve, Rgb trim, int v, int kind)
        {
            var skin = Skins[(v * 5 + 1) % 3]; int own = b.Pos.Count, a = o + (s > 0 ? Bones.ArmR : Bones.ArmL); b.Group(); b.Weigh = p => p.Y > .34f ? p.Y > .59f ? (o + Bones.Chest, a, .75f) : (a, a + 1, Step(.462f, .388f, p.Y)) : (a + 1, a + 2, Step(.31f, .275f, p.Y));
            float end = kind == 0 ? .372f : .312f; if (kind == 4) Bared(b, s, sleeve, trim, v); else b.At(0, 0, 0).Tube(sleeve, 11, (P(s * .118f, .606f, 0), .028f, .036f), (P(s * .146f, .59f, 0), .045f, .05f), (P(s * .16f, .555f, 0), .052f, .054f), (P(s * .164f, .5f, 0), .048f, .05f), (P(s * .169f, .45f, -.002f), .043f, .045f), (P(s * .172f, .42f, -.004f), .043f, .045f), (P(s * .174f, .385f, 0), .042f, .043f), (P(s * (.174f + (.372f - end) * .06f), end, 0), kind == 0 ? .04f : .032f, kind == 0 ? .041f : .033f));
            b.At(0, 0, 0).Tube(skin, 9, (P(s * .174f, .385f, 0), .031f, .033f), (P(s * .176f, .34f, 0), .03f, .032f), (P(s * .178f, .3f, 0), .023f, .025f), (P(s * .179f, .28f, 0), .022f, .026f));
            if (kind == 0) b.At(s * .1735f, .365f, 0).Lathe(11, sleeve * 1.12f, 1, 1, (.04f, 0), (.047f, .003f), (.047f, .02f), (.04f, .024f));
            if (kind == 1) { b.At(0, 0, 0).Tube(Leather * .95f, 10, (P(s * .1755f, .366f, 0), .042f, .043f), (P(s * .1765f, .335f, 0), .038f, .039f), (P(s * .178f, .304f, 0), .031f, .033f)); for (int i = 0; i < 3; i++) b.At(s * (.147f + .003f * i), .312f + .018f * i, .012f).Box(.006f, .005f, .03f, Linen); }
            if (kind == 2 || kind == 3) { var g = kind == 2 ? Leather * .7f : Iron * 1.04f; b.At(0, 0, 0).Tube(g, 11, (P(s * .1755f, .368f, 0), .046f, .048f), (P(s * .176f, .35f, 0), .044f, .046f), (P(s * .178f, .305f, 0), .032f, .034f)); b.At(s * .1755f, .36f, 0).Lathe(11, trim, 1, 1, (.044f, 0), (.05f, .002f), (.05f, .009f), (.044f, .011f)); }
            if (kind == 3) { b.At(0, 0, 0).Tube(Iron, 11, (P(s * .163f, .525f, 0), .054f, .056f), (P(s * .167f, .48f, 0), .05f, .052f), (P(s * .169f, .452f, 0), .047f, .049f)); b.Weigh = null; b.Bone = a + 1; b.At(s * .176f, .424f, -.026f).Blob(.037f, .035f, .03f, Iron * 1.1f, 0, 0, 9); b.At(s * .21f, .424f, -.006f).Blob(.009f, .026f, .028f, Iron * .9f, 0, 0, 8); }
            // Hand mit Fingern um den Griff
            b.Weigh = null; b.Bone = a + 2; var h = kind == 3 ? Iron * .8f : kind == 2 ? Leather * .8f : skin; b.At(s * .184f, .264f, .008f).Blob(.018f, .029f, .029f, h, 0, 0, 9);
            for (int i = 0; i < 4; i++) { float z = -.013f + .0145f * i; b.At(0, 0, 0).Limb(P(s * .192f, .247f, z), P(s * .176f, .234f, z), .0082f, .0078f, h, 5); b.Limb(P(s * .176f, .234f, z), P(s * .163f, .245f, z), .0078f, .007f, h * .97f, 5); } b.Limb(P(s * .174f, .278f, .03f), P(s * .164f, .258f, .036f), .0095f, .0078f, h, 5); b.At(0, 0, 0); b.Own.Add((own, b.Pos.Count));
        }
        /// <summary>Schulter, Bizeps und Unterarm ohne Ärmel; Armreif, eintätowierte Ringe und lederne Handgelenkwickel.</summary>
        static void Bared(MeshData b, int s, Rgb skin, Rgb ring, int v)
        {
            b.At(0, 0, 0).Tube(skin, 13, (P(s * .118f, .606f, 0), .03f, .038f), (P(s * .146f, .592f, 0), .05f, .055f), (P(s * .162f, .56f, .001f), .058f, .06f), (P(s * .166f, .522f, .002f), .053f, .057f), (P(s * .167f, .485f, .004f), .052f, .058f), (P(s * .169f, .45f, .002f), .046f, .049f), (P(s * .172f, .42f, -.003f), .042f, .044f), (P(s * .1745f, .388f, .001f), .045f, .046f), (P(s * .1755f, .355f, .001f), .041f, .041f), (P(s * .177f, .318f, 0), .031f, .032f), (P(s * .179f, .28f, 0), .024f, .027f));
            b.At(s * .1665f, .5f, .003f).Lathe(12, ring, 1, 1.08f, (.05f, 0), (.0585f, .002f), (.0585f, .012f), (.05f, .014f)); foreach (float y in new[] { .455f, .443f, .431f }) if ((s > 0) == (v % 2 == 0)) b.At(s * (.169f + (.455f - y) * .08f), y, .001f).Lathe(12, new Rgb(0x34506B, Mat.Skin), 1, 1.06f, (.04f, 0), (.0478f - (.455f - y) * .16f, .001f), (.0475f - (.455f - y) * .16f, .006f), (.04f, .007f));
            for (int i = 0; i < 4; i++) b.At(s * (.1765f + .0006f * i), .302f + .0125f * i, 0).Lathe(10, Leather * (i % 2 == 0 ? .7f : .9f), 1, 1.02f, (.026f, 0), (.0335f + .0014f * i, .001f), (.0345f + .0014f * i, .0105f), (.026f, .0125f));
        }
        static void Arms(MeshData b, int o, Rgb sleeve, Rgb trim, int v, int kind) { ArmOf(b, o, 1, sleeve, trim, v, kind); ArmOf(b, o, -1, sleeve, trim, v, kind); }

        /// <summary>Rumpf, Kopf, Arme und Beine. hat: 0 Haare, 1 Mütze, 2 Strohhut. sleeves wie bei ArmOf.</summary>
        static int Person(Model m, Rgb tunic, Rgb trim, int v, int hat = 0, bool beard = false, int sleeves = 1, Rgb? arms = null, float hem = .18f, int plate = 0, Rgb? hose = null, bool bald = false, Rgb? boot = null, float flare = .158f)
        {
            m.Rig ??= new Rig(); var b = m.Parts[0].Mesh; int o = AddMan(m.Rig); if (m.Rig.Man < 0) m.Rig.Man = o; else m.Rig.Mate = o;
            Trunk(b, o, tunic, trim, hem, flare); On(b, o + Bones.Head); if (!bald) Head(b, 0, v, hat, trim, beard || v % 3 == 2); Legs(b, o, hose ?? Trousers * (.86f + .12f * (v % 3)), boot ?? Leather * (.72f + .12f * (v % 3)), plate); Arms(b, o, arms ?? tunic * .96f, trim, v, sleeves); On(b, o + Bones.Chest); return o;
        }
        static void InHand(MeshData b, int o, bool right, Action<MeshData> a) { On(b, o + (right ? Bones.HandR : Bones.HandL)); var g = right ? GripR : GripL; b.Group(g.X, g.Y, g.Z); a(b); b.Group(); }

        static void Head(MeshData b, float y, int v, int hat, Rgb trim, bool beard, float shade = 0)
        {
            var skin = Skins[(v * 5 + 1) % 3]; var hair = Hair[(v * 3 + (int)(trim.R * 7)) % 5]; b.At(0, 0, 0).Tube(skin * .92f, 11, (P(0, y + .585f, -.012f), .06f, .058f), (P(0, y + .63f, -.01f), .046f, .049f), (P(0, y + .7f, -.008f), .044f, .05f)); Skull(b, y, skin, v, hair, shade);
            // Haar: anliegend, im Nacken länger, mit einzelnen Strähnen
            b.At(0, 0, 0).Hull(22, 9, (u, t) => { float a = (.2f + .6f * u) * MathF.PI * 2, edge = -.5f + .62f * MathF.Pow(MathF.Abs(u - .5f) * 2, 2.2f), f = edge + (1.56f - edge) * t, c = MathF.Cos(f), n = MeshData.Hash((int)(u * 22 + .5f), v + 3) * .004f; return P(MathF.Sin(a) * (.081f + n) * c, y + .762f + MathF.Sin(f) * .1f, MathF.Cos(a) * (.0945f + n) * c - .003f); }, (u, t) => hair * (.78f + .3f * MeshData.Hash((int)(u * 22 + .5f), v) - .12f * (1 - t)));
            if (hat == 0) for (int i = 0; i < 9; i++) { float a = -1.2f + i * .3f, q = MeshData.Hash(i, v + 9); b.At(0, 0, 0).Limb(P(MathF.Sin(a) * .03f, y + .858f, .02f), P(MathF.Sin(a) * .066f, y + .826f - .01f * q, .058f * MathF.Cos(a) + .01f), .015f, .009f, hair * (.85f + .2f * q), 5); }
            for (int i = 0; i < 7; i++) { float a = 2.2f + i * .314f, q = MeshData.Hash(i, v + 19); b.At(0, 0, 0).Limb(P(MathF.Sin(a) * .078f, y + .74f, MathF.Cos(a) * .088f), P(MathF.Sin(a) * .07f, y + .685f - .02f * q, MathF.Cos(a) * .082f), .017f, .008f, hair * (.8f + .2f * q), 5); }
            if (beard)
            {
                b.At(0, 0, 0).Hull(18, 7, (u, t) => { float a = (u - .5f) * 2.9f, f = -.92f + (.62f + .5f * MathF.Pow(MathF.Abs(u - .5f) * 2, 3)) * t, c = MathF.Cos(f), n = MeshData.Hash((int)(u * 18 + .5f), v + 7) * .008f; return P(MathF.Sin(a) * (.071f + n) * c * 1.05f, y + .757f + MathF.Sin(f) * (.108f + n * 1.4f) - .004f, MathF.Cos(a) * (.094f + n) * c); }, (u, t) => hair * (.72f + .3f * MeshData.Hash((int)(u * 18 + .5f), v + 5))); for (int i = 0; i < 7; i++) { float x = (i - 3) * .0125f; b.At(0, 0, 0).Limb(P(x, y + .676f, .07f - x * x * 6), P(x * .7f, y + .646f - .008f * MeshData.Hash(i, v), .07f - x * x * 8), .0105f, .003f, hair * (.75f + .2f * MeshData.Hash(i, 2)), 5); }
                foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Limb(P(0, y + .7215f, .0945f), P(s * .031f, y + .707f, .08f), .0062f, .003f, hair * .85f, 5);
            }
            if (hat == 1) { b.At(0, y + .792f, -.006f).Lathe(16, trim * .85f, 1, 1.13f, (.078f, -.012f), (.087f, -.008f), (.0885f, .012f), (.083f, .02f), (.082f, .045f), (.062f, .072f), (.025f, .082f), (0, .083f)); b.At(0, y + .794f, -.006f).Lathe(16, trim * .62f, 1, 1.13f, (.084f, -.012f), (.091f, -.01f), (.092f, .008f), (.084f, .012f)); }
            if (hat == 2) { b.At(0, y + .81f, -.005f, 0, -5).Lathe(20, Straw * .85f, 1, 1.04f, (0, -.004f), (.13f, -.012f), (.182f, -.03f), (.184f, -.022f), (.095f, .006f), (.084f, .05f), (.05f, .066f), (0, .068f)); b.At(0, y + .816f, -.005f, 0, -5).Lathe(16, trim * .75f, 1, 1.04f, (.085f, 0), (.0965f, 0), (.094f, .016f), (.08f, .016f)); for (int i = 0; i < 14; i++) { float a = i * .449f; b.At(MathF.Cos(a) * .181f, y + .784f, -.005f + MathF.Sin(a) * .188f, i * 37, 80).Cone(.003f, .001f, .02f, 4, Straw * .75f); } }
            b.At(0, 0, 0);
        }
        // ------------------------------------------------------------ Kleidung und Rüstung
        /// <summary>Umhang mit Kragen und Fibeln; schwingt an zwei Knochen.</summary>
        static void Mantle(MeshData b, int o, Rgb c, Rgb lining, float length, float width = .27f, bool fur = false, float off = 0)
        {
            b.Group(); b.Weigh = p => p.Y > .43f ? (o + Bones.Chest, o + Bones.Cape, Step(.575f, .47f, p.Y)) : (o + Bones.Cape, o + Bones.Cape2, Step(.43f, .3f, p.Y));
            V3 F(float u, float v) { float a = (u - .5f) * 2, w = width * (.52f + .3f * v); return P(a * w, .605f - .012f * a * a * (1 - v) - length * v, -.088f - .05f * v - off * MathF.Min(1, v * 14) * (1 - .45f * v) + (.062f + off * .3f) * a * a * (1 - .35f * v) + MathF.Cos(a * 9.5f) * .011f * (.25f + v)); }
            b.At(0, 0, 0).Sheet(14, 8, F, c, lining); for (int i = 0; i < 14; i++) b.Limb(F(i / 14f, .985f), F((i + 1) / 14f, .985f), .006f, .006f, fur ? c * .8f : Rgb.Mix(c, Linen, .55f), 4);
            On(b, o + Bones.Chest); for (int i = 0; i < 9; i++) { float a = (i - 4) * .42f, d = (i - 3) * .42f; if (i < 8) b.Limb(P(MathF.Sin(a) * .118f, .606f, -MathF.Cos(a) * .086f), P(MathF.Sin(d) * .118f, .606f, -MathF.Cos(d) * .086f), fur ? .034f : .02f, fur ? .034f : .02f, fur ? new Rgb(0x8A7560, Mat.Fur) : c * .9f, 7); }
            foreach (int s in new[] { -1, 1 }) b.At(s * .1f, .6f, .062f).Blob(.018f, .018f, .01f, Brass, 0, 0, 8); b.At(0, 0, 0).Beam(P(-.1f, .6f, .066f), P(.1f, .6f, .066f), .008f, .006f, Brass * .9f);
        }
        static void Pauldrons(MeshData b, int o, Rgb c, float r = .066f, int plates = 3)
        {
            foreach (int s in new[] { 1, -1 }) { On(b, o + (s > 0 ? Bones.ArmR : Bones.ArmL)); for (int i = 0; i < plates; i++) b.At(s * (.158f + .009f * i), .578f - .028f * i, 0, 0, 0).Blob(r - .004f * i, r * .62f, r * 1.02f - .003f * i, c * (1.06f - .05f * i), 0, 0, 12); b.At(s * (.158f + r), .575f, 0).Blob(.009f, .009f, .009f, Brass, 0, 0, 5); }
        }
        /// <summary>Kettenhemd: gezackter Saum und Reihen von Ringen.</summary>
        static void MailRows(MeshData b, int o, Rgb mail, float hem)
        {
            Trunked(b, o); for (int i = 0; i < 24; i++) { float a = i * MathF.PI / 12, c = MathF.Cos(a), s = MathF.Sin(a); b.At(0, 0, 0).Triangle(P(c * .163f - s * .02f, hem + .004f, s * .118f + c * .016f), P(c * .163f + s * .02f, hem + .004f, s * .118f - c * .016f), P(c * .164f, hem - .026f, s * .119f), P(0, hem, 0), mail * .9f); }
            for (int k = 0; k < 5; k++) { float y = .425f + .032f * k, r = k < 1 ? .1295f : k < 2 ? .1365f : k < 3 ? .144f : k < 4 ? .1505f : .1495f; b.At(0, y, 0).Lathe(18, mail * (k % 2 == 0 ? .84f : 1.1f), 1, .725f, (r - .003f, 0), (r + .003f, .003f), (r + .003f, .01f), (r - .003f, .013f)); }
        }
        static void Surcoat(MeshData b, int o, Rgb team, float hem = .16f)
        {
            Trunked(b, o); b.At(0, 0, 0).Lathe(18, team, 1, .745f, (.17f, hem), (.158f, .24f), (.142f, .32f), (.13f, .37f), (.134f, .42f), (.148f, .485f), (.156f, .535f), (.144f, .578f)); b.At(0, 0, 0).Lathe(18, Linen, 1, .745f, (.166f, hem - .003f), (.175f, hem), (.172f, hem + .018f), (.163f, hem + .02f));
            b.At(0, 0, 0).Beam(P(0, .555f, .118f), P(0, .43f, .108f), .024f, .01f, Linen); b.Beam(P(-.05f, .51f, .114f), P(.05f, .51f, .114f), .024f, .008f, Linen);
        }
        /// <summary>0 = Lederkappe mit Eisenrand, 1 = Nasalhelm, 2 = Brillenhelm mit Wangenschutz.</summary>
        static void Helmet(MeshData b, float y, Rgb c, int type)
        {
            float tall = type == 0 ? .098f : .122f; b.At(0, y, -.004f).Lathe(18, c * .92f, 1, 1.14f, (.085f, -.026f), (.09f, -.02f), (.09f, .006f), (.0845f, .036f), (.066f, .074f), (.034f, tall - .014f), (0, tall)); b.At(0, y, -.004f).Lathe(18, c * .66f, 1, 1.14f, (.086f, -.03f), (.0945f, -.028f), (.0945f, -.006f), (.086f, -.003f));
            for (int i = 0; i < 12; i++) { float a = i * .5236f + .26f; b.At(MathF.Cos(a) * .095f, y - .017f, -.004f + MathF.Sin(a) * .108f).Blob(.0042f, .0042f, .0042f, c * 1.15f, 0, 0, 5); }
            for (int i = 0; i < 4; i++) { float a = i * 1.5708f; V3 At(float r, float h) => P(MathF.Cos(a) * r, y + h, -.004f + MathF.Sin(a) * r * 1.14f); b.At(0, 0, 0).Beam(At(.092f, .0f), At(.0855f, .04f), .015f, .006f, c * .7f); b.Beam(At(.0865f, .036f), At(.066f, .078f), .014f, .006f, c * .7f); b.Beam(At(.067f, .076f), At(.012f, tall + .001f), .011f, .006f, c * .7f); }
            if (type >= 1) { b.At(0, y - .082f, .102f, 0, -4).Box(.0145f, .062f, .008f, c * .85f, 1.2f); }
            if (type == 2) { foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 6; i++) { float a = -.2f + i * .62f, q = a + .62f; b.At(0, 0, 0).Limb(P(s * (.029f + MathF.Cos(a) * .022f), y - .036f + MathF.Sin(a) * .018f, .1f - .012f * MathF.Cos(a)), P(s * (.029f + MathF.Cos(q) * .022f), y - .036f + MathF.Sin(q) * .018f, .1f - .012f * MathF.Cos(q)), .0045f, .0045f, c * .85f, 5); } b.At(s * .083f, y - .098f, .022f, s * 12).Box(.01f, .076f, .062f, c * .85f, 1.1f); } } b.At(0, 0, 0);
        }
        /// <summary>Kurzer Rosshaarbusch auf der Helmspitze.</summary>
        static void Crest(MeshData b, float y, Rgb c) { b.At(0, y - .014f, -.004f).Lathe(8, Brass * .8f, 1, 1, (.012f, 0), (.014f, .01f), (.006f, .026f), (0, .03f)); for (int i = 0; i < 11; i++) { float a = i * .571f, q = MeshData.Hash(i, 5), r = .012f + .012f * q; V3 k = P(MathF.Cos(a) * r, y + .03f + .012f * q, -.03f + MathF.Sin(a) * r); b.At(0, 0, 0).Limb(P(0, y + .01f, -.004f), k, .006f, .008f, c.As(Mat.Fur) * (.62f + .25f * q), 5); b.Limb(k, k + P(MathF.Cos(a) * .01f, -.055f - .03f * q, -.05f), .008f, .002f, c.As(Mat.Fur) * (.55f + .25f * q), 5); } b.At(0, 0, 0); }
        static void Hood(MeshData b, int o, float y, Rgb c, int v)
        {
            On(b, o + Bones.Head); b.At(0, y, -.018f).Lathe(15, c, 1, 1, (.086f, -.1f), (.099f, -.03f), (.098f, .04f), (.074f, .09f), (.03f, .113f), (0, .116f)); b.At(0, 0, 0).Limb(P(0, y + .05f, -.085f), P(0, y - .05f, -.13f), .046f, .014f, c * .9f, 8);
            b.Weigh = p => (o + Bones.Chest, o + Bones.Head, Step(.62f, .68f, p.Y)); b.At(0, y - .125f, 0).Lathe(16, c, 1, .85f, (.178f, -.04f), (.165f, -.01f), (.12f, .03f), (.1f, .05f)); for (int i = 0; i < 14; i++) { float a = i * .4488f; b.At(MathF.Cos(a) * .176f, y - .172f, MathF.Sin(a) * .15f, 90 - a * 57.3f).Box(.05f, .022f, .012f, c * .82f, .6f); }
            On(b, o + Bones.Head); var skin = Skins[(v * 5 + 1) % 3]; b.At(0, 0, 0).Tube(skin * .8f, 10, (P(0, .6f, -.01f), .05f, .05f), (P(0, .7f, -.006f), .044f, .05f)); Skull(b, y - .755f, skin, v, Hair[v % 5], .3f);
            // Saum der Kapuze, mit Faltenwurf
            V3 Rim(float a, float r) => P(MathF.Sin(a) * .083f * r, y + .004f + MathF.Cos(a) * (.1f + (MathF.Cos(a) < 0 ? .004f : 0)) * r, .05f + .024f * MathF.Cos(a)); for (int i = 0; i < 16; i++) { float a = i * .3927f, q = a + .3927f; b.At(0, 0, 0).Limb(Rim(a, 1), Rim(q, 1), .0125f, .0125f, c * .82f, 6); } b.At(0, 0, 0);
        }
        /// <summary>Drachenschild am Unterarm: in Ruhe quer, denn der Arm liegt beim Tragen waagerecht hinter dem aufrechten Schild.</summary>
        static void KiteShield(MeshData b, Rgb c)
        {
            V3 K(float x, float y, float z) => P(y, .055f - x, .035f + z); var pts = new[] { (0f, -.26f), (.075f, -.15f), (.12f, -.02f), (.15f, .1f), (.125f, .19f), (.06f, .222f), (0f, .23f), (-.06f, .222f), (-.125f, .19f), (-.15f, .1f), (-.12f, -.02f), (-.075f, -.15f) }; V3 mid = K(0, .03f, .045f), back = K(0, 0, -.1f);
            for (int i = 0; i < pts.Length; i++)
            {
                var (a0, a1) = pts[i]; var (c0, c1) = pts[(i + 1) % pts.Length]; V3 p = K(a0, a1, 0), q = K(c0, c1, 0), pm = V3.Mix(p, mid, .5f) + P(0, 0, .008f), qm = V3.Mix(q, mid, .5f) + P(0, 0, .008f); b.At(0, 0, 0);
                b.Triangle(p, q, pm, back, c); b.Triangle(q, qm, pm, back, c); b.Triangle(pm, qm, mid, back, c * 1.04f); b.Triangle(p, q, K(0, 0, -.012f), K(0, 0, .1f), DarkWood); b.Limb(p, q, .012f, .012f, Iron * .85f, 5); var n = K(a0 * .9f, a1 * .9f, .012f); b.At(n.X, n.Y, n.Z).Blob(.008f, .008f, .008f, Iron, 0, 0, 5);
            }
            b.At(0, 0, 0).Beam(K(0, -.22f, .026f), K(0, .21f, .028f), .032f, .024f, Linen); b.Beam(K(-.125f, .08f, .022f), K(.125f, .08f, .022f), .032f, .044f, Linen); var h = K(0, .08f, .055f); b.At(h.X, h.Y, h.Z).Blob(.036f, .036f, .024f, Brass, 1, 0, 9); foreach (float d in new[] { -.05f, .05f }) b.At(0, 0, 0).Beam(K(d, -.05f, -.02f), K(d, .05f, -.02f), .02f, .01f, Leather * .8f); b.At(0, 0, 0);
        }
        // ------------------------------------------------------------ Waffen, Griff im Ursprung, Schaft entlang +Z, Schneide nach unten
        static void Haft(MeshData b, float z0, float z1, float r, Rgb c) => b.At(0, 0, 0).Limb(P(0, 0, z0), P(0, 0, z1), r, r * .92f, c, 7);
        static void Wrap(MeshData b, float z0, float z1, float r, Rgb c, int n = 5) { for (int i = 0; i < n; i++) { float t = (i + .5f) / n, h = (z1 - z0) / n; b.At(0, 0, z0 + (z1 - z0) * t - h * .45f, 0, 90).Lathe(8, c * (i % 2 == 0 ? 1 : .85f), 1, 1, (r * .9f, 0), (r * 1.12f, h * .2f), (r * 1.12f, h * .7f), (r * .9f, h * .9f)); } b.At(0, 0, 0); }
        static void Point(MeshData b, float z, float l, float w, Rgb c) { b.At(0, 0, z, 0, 90).Lathe(4, c, .35f, 1, (w * .5f, 0), (w, l * .32f), (w * .62f, l * .65f), (0, l)); b.At(0, 0, 0).Limb(P(0, 0, z - .06f), P(0, 0, z + .02f), w * .55f, w * .42f, Iron * .75f, 7); }
        static void Blade(MeshData b)
        {
            Haft(b, -.055f, .045f, .013f, Leather * .7f); Wrap(b, -.05f, .04f, .013f, Leather * .75f); b.At(0, 0, -.068f).Blob(.019f, .021f, .017f, Brass, 1, 0, 9); b.At(0, 0, 0).Limb(P(0, -.062f, .056f), P(0, 0, .05f), .009f, .013f, Brass, 7); b.Limb(P(0, .062f, .056f), P(0, 0, .05f), .009f, .013f, Brass, 7);
            b.At(0, 0, .055f, 0, 90).Lathe(4, Iron * 1.22f, .3f, 1, (.026f, 0), (.029f, .03f), (.024f, .34f), (.018f, .4f), (0, .47f)); b.At(0, 0, 0).Beam(P(0, 0, .065f), P(0, 0, .33f), .02f, .012f, Iron * .72f);
        }
        static void Pike(MeshData b, float z0, float z1, Rgb team, bool pennon) { Haft(b, z0, z1, .0155f, Wood); Wrap(b, -.06f, .07f, .0165f, Leather, 6); Point(b, z1, .19f, .029f, Iron * 1.12f); b.At(0, 0, z0).Blob(.02f, .02f, .024f, Iron * .7f, 0, 0, 7); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Limb(P(0, 0, z1 + .015f), P(0, s * .052f, z1 + .045f), .009f, .003f, Iron, 5); if (pennon) { for (int i = 0; i < 6; i++) { float a = i * 1.047f; b.At(0, 0, 0).Limb(P(MathF.Cos(a) * .014f, MathF.Sin(a) * .014f, z1 - .05f), P(MathF.Cos(a) * .034f, MathF.Sin(a) * .034f, z1 - .13f), .012f, .003f, team.As(Mat.Fur), 5); } } b.At(0, 0, 0); }

        /// <summary>
        /// Bogen in der linken Hand. Arm in Ruhe hängend: Wurfarme entlang Z, Schussrichtung -Y (Verlängerung des Unterarms).
        /// Sehnenmitte und Pfeil hängen am Knochen Extra; sein Gelenk liegt auf der Sehne.
        /// </summary>
        static void LongBow(Model m, int o, float r, Rgb wood)
        {
            var b = m.Parts[0].Mesh; const int n = 14; On(b, o + Bones.HandL); b.Group(GripL.X, GripL.Y, GripL.Z); V3 Q(int i) { float t = (i / (float)n * 2 - 1) * 1.25f; return P(0, (1 - MathF.Cos(t)) * r * .62f - (i == 0 || i == n ? .02f : 0), MathF.Sin(t) * r); }
            for (int i = 0; i < n; i++) { float k = 1 - MathF.Abs(i + .5f - n / 2f) / n; b.At(0, 0, 0).Limb(Q(i), Q(i + 1), .009f + .010f * k, .009f + .010f * k, wood, 6); } b.Limb(P(0, 0, -.035f), P(0, 0, .035f), .0215f, .0215f, Leather, 8); foreach (int i in new[] { 0, n }) b.At(Q(i).X, Q(i).Y, Q(i).Z).Blob(.011f, .011f, .013f, Linen, 0, 0, 6);
            var hook = P(0, Q(0).Y, 0); m.Rig.Joint[o + Bones.Extra] = GripL + hook; b.Weigh = p => (o + Bones.HandL, o + Bones.Extra, MathF.Abs(p.Z - GripL.Z) < .02f ? 1 : 0);
            b.At(0, 0, 0).Beam(Q(0), hook + P(0, 0, -.003f), .005f, .005f, new Rgb(0xEFE8D4)); b.Beam(Q(n), hook + P(0, 0, .003f), .005f, .005f, new Rgb(0xEFE8D4)); b.Group();
        }
        /// <summary>Pfeil auf der Sehne; wird zum Verstecken am Gelenk auf null geschrumpft.</summary>
        static void Nocked(Model m, int o, float len) { var b = m.Parts[0].Mesh; On(b, o + Bones.Extra); var h = m.Rig.Joint[o + Bones.Extra]; b.Group(h.X, h.Y, h.Z); Arrow(b, P(.013f, 0, 0), P(.013f, -len, 0)); b.Group(); }
        static void CrossbowIn(Model m, int o, Rgb team)
        {
            var b = m.Parts[0].Mesh; InHand(b, o, true, a =>
            {
                a.At(0, 0, 0).Beam(P(0, .024f, -.2f), P(0, .034f, .02f), .03f, .046f, Wood); a.Beam(P(0, .036f, .0f), P(0, .046f, .3f), .028f, .034f, Wood * 1.05f); a.Beam(P(0, .066f, -.02f), P(0, .068f, .3f), .014f, .008f, Iron * .75f); a.Limb(P(0, .0f, .02f), P(0, -.024f, -.05f), .006f, .005f, Iron * .7f, 5); a.At(0, .062f, .01f).Blob(.014f, .016f, .016f, Brass, 0, 0, 7);
                foreach (int s in new[] { -1, 1 }) { a.At(0, 0, 0).Limb(P(0, .05f, .29f), P(s * .09f, .052f, .284f), .018f, .0165f, DarkWood, 7); a.Limb(P(s * .09f, .052f, .284f), P(s * .17f, .054f, .245f), .0165f, .013f, DarkWood, 7); a.Limb(P(s * .17f, .054f, .245f), P(s * .215f, .055f, .19f), .013f, .008f, DarkWood, 6); for (int i = 0; i < 3; i++) a.Limb(P(s * (.03f + .014f * i), .05f, .289f), P(s * (.036f + .014f * i), .05f, .2885f), .021f, .021f, Rope, 7); }
                for (int i = 0; i < 6; i++) { float q = i * 1.047f, w = (i + 1) * 1.047f; a.Limb(P(MathF.Cos(q) * .036f, .045f, .335f + MathF.Sin(q) * .036f), P(MathF.Cos(w) * .036f, .045f, .335f + MathF.Sin(w) * .036f), .006f, .006f, Iron * .8f, 5); } a.At(.021f, .035f, .14f, 90).Box(.07f, .022f, .004f, team.As(Mat.Planks));
            });
            var hook = P(0, .07f, .19f); m.Rig.Joint[o + Bones.Extra] = GripR + hook; b.Group(GripR.X, GripR.Y, GripR.Z); b.Weigh = p => (o + Bones.HandR, o + Bones.Extra, MathF.Abs(p.X - GripR.X) < .02f ? 1 : 0); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(s * .213f, .058f, .19f), P(s * .003f, .07f, .19f), .0055f, .0055f, new Rgb(0xEFE8D4)); b.Group();
            On(b, o + Bones.Extra); b.Group(GripR.X, GripR.Y + .07f, GripR.Z + .19f); Arrow(b, P(0, .008f, 0), P(0, .008f, .25f)); b.Group();
        }

        // ------------------------------------------------------------ Pferd
        static int AddQuad(Rig r, V3 body, V3 rump, V3 neck, V3 skull, V3 tail, V3 tail2, params V3[] legs) { int o = r.Add(body.X, body.Y, body.Z); foreach (var p in new[] { rump, neck, skull, tail, tail2 }) r.Add(p.X, p.Y, p.Z); foreach (var p in legs) r.Add(p.X, p.Y, p.Z); return o; }
        static V3 Flip(V3 p) => P(-p.X, p.Y, p.Z);
        static void Barreled(MeshData b, int o, float z0, float z1) => b.Weigh = p => (o + Bones.Rump, o + Bones.Body, Step(z0, z1, p.Z));

        static int Steed(Model m, Rgb c, Rgb mane, Rgb team, int armor, int v, bool draught = false)
        {
            m.Rig ??= new Rig(); V3 s0 = P(-.078f, .47f, .25f), k0 = P(-.078f, .262f, .262f), f0 = P(-.078f, .066f, .252f), s1 = P(-.088f, .5f, -.25f), k1 = P(-.088f, .27f, -.325f), f1 = P(-.088f, .066f, -.3f);
            int o = AddQuad(m.Rig, P(0, .6f, .12f), P(0, .6f, -.12f), P(0, .66f, .3f), P(0, .935f, .475f), P(0, .655f, -.4f), P(0, .47f, -.5f), s0, k0, f0, Flip(s0), Flip(k0), Flip(f0), s1, k1, f1, Flip(s1), Flip(k1), Flip(f1)); m.Rig.Horse = o; m.Rig.Stride = 1.25f;
            var b = m.Parts[0].Mesh; bool blaze = v % 3 != 1; b.Group(); Barreled(b, o, -.16f, .14f);
            b.At(0, 0, 0).Tube(c, 16, (P(0, .635f, -.415f), .03f, .04f), (P(0, .62f, -.385f), .09f, .095f), (P(0, .6f, -.31f), .142f, .152f), (P(0, .59f, -.22f), .15f, .158f), (P(0, .565f, -.1f), .143f, .145f), (P(0, .55f, .02f), .149f, .15f), (P(0, .56f, .14f), .143f, .158f), (P(0, .575f, .24f), .13f, .165f), (P(0, .6f, .32f), .105f, .135f), (P(0, .62f, .37f), .055f, .08f));
            foreach (int s in new[] { -1, 1 }) { b.At(s * .075f, .57f, -.27f).Blob(.085f, .13f, .12f, c, 0, 0, 11); b.At(s * .075f, .545f, .25f).Blob(.07f, .13f, .095f, c, 0, 0, 11); }
            b.Weigh = p => p.Z < .3f && p.Y < .72f ? (o + Bones.Body, o + Bones.Neck, Step(.6f, .74f, p.Y + (p.Z - .25f) * .6f)) : (o + Bones.Neck, o + Bones.Skull, Step(.89f, .95f, p.Y));
            b.At(0, 0, 0).Tube(c, 13, (P(0, .6f, .24f), .1f, .15f), (P(0, .68f, .315f), .088f, .13f), (P(0, .77f, .385f), .072f, .1f), (P(0, .86f, .435f), .062f, .08f), (P(0, .925f, .465f), .058f, .07f), (P(0, .965f, .49f), .045f, .045f));
            // Mähne: überlappende Strähnen, fällt auf eine Seite
            for (int i = 0; i < 15; i++) { float t = i / 14f, z = .2f + .245f * t, y = .755f + .23f * t; b.At(0, 0, 0).Limb(P(0, y, z), P(.052f + .018f * MeshData.Hash(i, v), y - .075f, z + .012f), .02f, .011f, mane * (.92f + .16f * MeshData.Hash(i, 3)), 5); b.Limb(P(.055f + .015f * MeshData.Hash(i, v), y - .07f, z + .012f), P(.075f, y - .145f - .03f * MeshData.Hash(i, 4), z + .005f), .013f, .003f, mane * (.88f + .16f * MeshData.Hash(i, 5)), 5); }
            On(b, o + Bones.Skull); b.At(0, 0, 0).Tube(c, 11, (P(0, .97f, .455f), .03f, .035f), (P(0, .945f, .5f), .056f, .064f), (P(0, .905f, .55f), .055f, .068f), (P(0, .855f, .61f), .043f, .05f), (P(0, .815f, .665f), .036f, .038f), (P(0, .79f, .7f), .037f, .036f), (P(0, .775f, .72f), .024f, .024f));
            if (blaze) b.At(0, 0, 0).Beam(P(0, .975f, .535f), P(0, .845f, .69f), .024f, .012f, new Rgb(0xF2ECE0, Mat.Fur)); b.At(0, .782f, .712f).Blob(.036f, .028f, .026f, Rgb.Mix(c, Dark, .45f).As(Mat.Skin), 0, 0, 9);
            foreach (int s in new[] { -1, 1 }) { b.At(s * .036f, .985f, .468f, s * 18, -8).Lathe(7, c, 1, .55f, (.014f, 0), (.024f, .03f), (.016f, .065f), (0, .1f)); b.At(s * .037f, .99f, .478f, s * 18, -4).Lathe(6, new Rgb(0xB08878, Mat.Skin), 1, .3f, (.008f, 0), (.015f, .03f), (0, .075f)); b.At(s * .05f, .928f, .55f).Blob(.013f, .0165f, .0175f, Dark, 0, 0, 8); b.At(s * .058f, .935f, .556f).Blob(.004f, .004f, .004f, new Rgb(0xFFFFFF), 0, 0, 5); b.At(s * .05f, .944f, .548f).Blob(.015f, .006f, .02f, c * .85f, 0, 0, 7); b.At(s * .023f, .796f, .727f).Blob(.008f, .011f, .008f, Dark, 0, 0, 6); }
            for (int i = 0; i < 5; i++) b.At(0, 0, 0).Limb(P((i - 2) * .008f, .99f, .475f), P((i - 2) * .014f, .925f - .01f * (i % 2), .555f), .013f, .004f, mane * (.92f + .06f * (i % 3)), 5);
            // Schweif
            b.Weigh = p => (o + Bones.Tail, o + Bones.Tail2, Step(.56f, .4f, p.Y)); b.At(0, 0, 0).Tube(mane, 8, (P(0, .665f, -.385f), .022f, .022f), (P(0, .65f, -.43f), .032f, .034f), (P(0, .57f, -.475f), .042f, .044f), (P(0, .46f, -.505f), .046f, .046f), (P(0, .34f, -.52f), .036f, .036f), (P(0, .22f, -.52f), .012f, .012f)); for (int i = 0; i < 7; i++) { float a = i * .9f; b.At(0, 0, 0).Limb(P(MathF.Cos(a) * .03f, .55f, -.48f + MathF.Sin(a) * .03f), P(MathF.Cos(a) * .042f, .27f - .03f * (i % 3), -.515f + MathF.Sin(a) * .036f), .014f, .004f, mane * (.88f + .05f * (i % 4)), 5); }
            // Zaumzeug und Zügel
            On(b, o + Bones.Skull); var strap = Leather * .65f; foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(s * .054f, .965f, .478f), P(s * .042f, .835f, .645f), .013f, .008f, strap); b.At(s * .044f, .825f, .65f).Blob(.007f, .016f, .016f, Brass, 0, 0, 7); b.At(0, 0, 0).Beam(P(s * .056f, .955f, .53f), P(s * .004f, .986f, .535f), .012f, .008f, strap); } b.Limb(P(0, .846f, .613f), P(0, .838f, .626f), .055f, .053f, strap, 11); b.At(0, .978f, .54f).Blob(.013f, .013f, .008f, team.As(Mat.Metal), 0, 0, 7);
            if (draught) Harness(b, o, team);
            else
            {
            b.Weigh = p => (o + Bones.Body, o + Bones.Skull, Step(.18f, .62f, p.Z)); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { float t = i / 6f, t2 = (i + 1) / 6f; V3 Q(float q) => V3.Mix(P(s * .03f, .84f, .14f), P(s * .045f, .82f, .645f), q) + P(s * .035f * MathF.Sin(q * 3.14f), -.05f * MathF.Sin(q * 3.14f), 0); b.At(0, 0, 0).Limb(Q(t), Q(t2), .0055f, .0055f, strap, 4); }
            // Decke, Sattel, Gurt, Steigbügel
            Barreled(b, o, -.16f, .14f); b.At(0, .545f, -.03f).Lathe(20, team, 1, 1.42f, (.183f, -.13f), (.176f, -.05f), (.168f, .06f), (.135f, .15f), (.07f, .195f), (0, .205f)); b.At(0, .545f, -.03f).Lathe(20, Rgb.Mix(team, Linen, .7f), 1, 1.42f, (.176f, -.137f), (.191f, -.134f), (.189f, -.102f), (.174f, -.1f)); for (int i = 0; i < 16; i++) { float a = i * .3927f; b.At(MathF.Cos(a) * .188f, .383f, -.03f + MathF.Sin(a) * .267f, 90 - a * 57.3f).Box(.03f, .03f, .006f, Brass * .95f, .5f); }
            On(b, o + Bones.Body); b.Weigh = p => (o + Bones.Rump, o + Bones.Body, .5f); b.At(0, .735f, -.02f).Blob(.088f, .034f, .135f, Leather, 0, 0, 13); b.At(0, .765f, .095f, 0, -15).Blob(.05f, .05f, .022f, Leather * .85f, 0, 0, 10); b.At(0, .765f, -.135f, 0, 18).Blob(.078f, .056f, .024f, Leather * .85f, 0, 0, 11); b.At(0, .545f, .045f).Lathe(18, strap, 1, 1, (.0f, 0), (.0f, 0)); foreach (int s in new[] { -1, 1 }) { b.At(s * .125f, .52f, .0f, 0, 0).Box(.02f, .2f, .16f, Leather * .9f, .8f); float fx = m.Rig.FootX; b.At(0, 0, 0).Beam(P(s * .15f, .66f, .03f), P(s * fx, .515f, .07f), .014f, .006f, strap); b.At(0, 0, 0).Limb(P(s * (fx - .038f), .442f, .07f), P(s * (fx + .038f), .442f, .07f), .0075f, .0075f, Iron * .8f, 5); foreach (float x in new[] { -.038f, .038f }) b.Limb(P(s * (fx + x), .442f, .07f), P(s * fx, .515f, .07f), .0055f, .0055f, Iron * .8f, 5); }
            b.At(0, 0, 0); foreach (int s in new[] { -1, 1 }) b.At(s * .13f, .63f, -.2f).Blob(.045f, .06f, .055f, Leather * 1.05f, 2, .03f, 9);            // Satteltaschen
            // Brust- und Hinterzeug mit Schellen
            Barreled(b, o, -.16f, .14f); for (int i = 0; i < 9; i++) { float a = -1.5f + i * .333f, d = a + .333f; V3 Q(float q) => P(MathF.Sin(q) * .14f, .59f - .035f * MathF.Cos(q), .21f + MathF.Cos(q) * .18f); b.At(0, 0, 0).Beam(Q(a), Q(d), .02f, .009f, team * .9f); var h = Q(a); b.At(h.X, h.Y - .018f, h.Z).Blob(.009f, .012f, .009f, Brass, 0, 0, 6); }
            }
            // Beine: vier Mal Schulter, Knie, Fessel, Huf
            for (int i = 0; i < 4; i++)
            {
                int l = o + Bones.Legs + i * 3; bool front = i < 2; V3 a = m.Rig.Joint[l], k = m.Rig.Joint[l + 1], f = m.Rig.Joint[l + 2]; b.Weigh = p => p.Y > .16f ? (l, l + 1, Step(k.Y + .035f, k.Y - .035f, p.Y)) : (l + 1, l + 2, Step(.09f, .055f, p.Y)); var low = i == (v % 4) ? new Rgb(0xF0EADC, Mat.Fur) : Rgb.Mix(c, mane, .45f);
                if (front) b.At(0, 0, 0).Tube(c, 10, (a + P(0, .08f, .0f), .05f, .075f), (a, .056f, .072f), (V3.Mix(a, k, .4f), .044f, .054f), (V3.Mix(a, k, .8f), .031f, .036f), (k, .032f, .036f), (V3.Mix(k, f, .25f), .024f, .027f), (V3.Mix(k, f, .7f), .021f, .024f), (f, .027f, .03f));
                else b.At(0, 0, 0).Tube(c, 10, (a + P(0, .08f, .02f), .06f, .1f), (a + P(0, 0, .015f), .066f, .1f), (V3.Mix(a, k, .4f) + P(0, 0, .012f), .05f, .068f), (V3.Mix(a, k, .8f), .031f, .04f), (k, .029f, .038f), (V3.Mix(k, f, .25f), .024f, .03f), (V3.Mix(k, f, .7f), .021f, .025f), (f, .027f, .031f));
                b.At(0, 0, 0).Tube(low, 9, (V3.Mix(k, f, .55f), .0245f, .0275f), (V3.Mix(k, f, .85f), .025f, .028f), (f, .031f, .034f), (f + P(0, -.018f, .006f), .03f, .034f)); On(b, l + 2); b.At(f.X, 0, f.Z + .014f).Lathe(11, Rgb.Mix(Dark, new Rgb(0x6A5A4A), .4f), 1, 1.15f, (0, 0), (.045f, 0), (.043f, .012f), (.032f, .052f), (0, .056f)); b.At(f.X, 0, f.Z + .014f).Lathe(11, Iron * .6f, 1, 1.15f, (.04f, 0), (.0465f, .001f), (.046f, .008f), (.04f, .008f)); for (int q = 0; q < 5; q++) { float w = 2.2f + q * .47f; b.At(0, 0, 0).Limb(P(f.X + MathF.Cos(w) * .026f, .07f, f.Z - .004f + MathF.Sin(w) * -.028f), P(f.X + MathF.Cos(w) * .036f, .03f, f.Z - .008f + MathF.Sin(w) * -.036f), .011f, .003f, low * .9f, 4); }
            }
            if (armor == 1) { On(b, o + Bones.Skull); b.At(0, .955f, .563f, 0, 42).Box(.066f, .016f, .11f, Iron * .95f, .85f); b.At(0, .895f, .63f, 0, 42).Box(.05f, .014f, .07f, Iron * .9f, .8f); b.At(0, .965f, .572f).Blob(.014f, .014f, .012f, Brass, 0, 0, 7); }
            return o;
        }
        /// <summary>Rossharnisch: Schabracke mit Zacken, Hals- und Kopfpanzer.</summary>
        static void Barding(MeshData b, int o, Rgb team, Rgb steel)
        {
            Barreled(b, o, -.16f, .14f); b.At(0, .36f, -.01f).Lathe(24, team, 1, 1.86f, (.222f, 0), (.214f, .1f), (.195f, .2f), (.158f, .315f), (.08f, .37f)); b.At(0, .355f, -.01f).Lathe(24, Linen, 1, 1.86f, (.216f, 0), (.23f, .004f), (.227f, .032f), (.21f, .034f)); for (int i = 0; i < 24; i++) { float a = i * .2618f, c = MathF.Cos(a), q = MathF.Sin(a); b.At(0, 0, 0).Triangle(P(c * .225f - q * .028f, .36f, -.01f + q * .418f + c * .052f), P(c * .225f + q * .028f, .36f, -.01f + q * .418f - c * .052f), P(c * .224f, .305f, -.01f + q * .416f), P(0, .36f, 0), team * .9f); b.At(c * .224f, .3f, -.01f + q * .416f).Blob(.008f, .011f, .008f, Brass, 0, 0, 5); }
            foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 2; k++) { float z = k == 0 ? .19f : -.23f; b.At(0, 0, 0).Beam(P(s * .212f, .53f, z), P(s * .216f, .41f, z), .022f, .008f, Linen); b.Beam(P(s * .211f, .475f, z - .05f), P(s * .211f, .475f, z + .05f), .022f, .01f, Linen); }
            b.Weigh = p => (o + Bones.Body, o + Bones.Neck, Step(.62f, .76f, p.Y)); for (int i = 0; i < 6; i++) { float t = i / 5f; b.At(0, .69f + .215f * t, .305f + .145f * t, 0, 38).Lathe(13, steel * (1 - .07f * (i % 2)), 1, 1.32f, (.102f - .036f * t, -.036f), (.109f - .036f * t, -.031f), (.1f - .036f * t, .026f)); }
            On(b, o + Bones.Skull); b.At(0, 0, 0).Tube(steel, 10, (P(0, .985f, .505f), .05f, .04f), (P(0, .945f, .57f), .056f, .05f), (P(0, .87f, .63f), .046f, .042f), (P(0, .825f, .685f), .038f, .034f)); b.Limb(P(0, .985f, .555f), P(0, 1.05f, .635f), .013f, .002f, Brass, 7); foreach (int q in new[] { -1, 1 }) { b.At(q * .053f, .925f, .562f).Blob(.012f, .013f, .018f, Dark, 0, 0, 7); b.At(q * .05f, .925f, .562f).Blob(.01f, .02f, .026f, steel * .8f, 0, 0, 8); } b.At(0, 0, 0);
        }

        // ------------------------------------------------------------ Einheiten
        static void Unit(Model m, Kind k, Rgb team, int v)
        {
            var b = m.Parts[0].Mesh; var paint = team.As(Mat.Planks); var mail = Iron * .72f; int o;
            switch (k)
            {
                case Kind.Settler:
                    o = Person(m, Cloth * (.9f + .1f * v), team, v, hat: v == 2 ? 2 : 1, sleeves: 0, arms: Linen); Trunked(b, o); b.At(0, .2f, .112f, 0, 5).Box(.16f, .15f, .012f, Leather * 1.2f, .92f); b.At(0, .37f, .1f, 0, 0).Box(.14f, .15f, .02f, Leather * 1.2f, .8f); b.At(0, 0, 0); foreach (int s in new[] { -1, 1 }) b.Beam(P(s * .055f, .515f, .112f), P(s * .075f, .612f, .055f), .018f, .01f, Leather); b.At(.03f, .225f, .124f, 0, 5).Box(.055f, .05f, .01f, Leather, .95f); Gear(b, o, v); On(b, o + Bones.Chest); if (v == 1) { b.At(0, .6f, 0).Lathe(14, team, 1, .85f, (.09f, -.012f), (.108f, 0), (.09f, .03f), (.07f, .034f)); b.At(.02f, .565f, .098f, 0, 12).Box(.05f, .06f, .012f, team, .3f); }
                    break;
                case Kind.Spearman:
                    o = Person(m, team, Leather, v, arms: Linen * .95f, bald: false); On(b, o + Bones.Head); Helmet(b, .797f, Leather * .95f, 0); Trunked(b, o); b.At(0, .52f, 0).Lathe(14, Leather, 1.05f, .78f, (.135f, -.11f), (.148f, -.05f), (.155f, 0), (.14f, .05f), (.1f, .09f)); for (int i = 0; i < 12; i++) { float a = i * .5236f; b.At(MathF.Cos(a) * .163f, .5f, MathF.Sin(a) * .12f).Blob(.009f, .009f, .009f, Iron, 0, 0, 5); }
                    Gear(b, o, v); InHand(b, o, false, a => Shield(a, 0, .05f, .035f, .18f, paint)); InHand(b, o, true, a => Pike(a, -.52f, .62f, team, true)); break;
                case Kind.Swordsman:
                    o = Person(m, mail, team, v, sleeves: 2, plate: 1, beard: v == 1); MailRows(b, o, mail, .18f); Surcoat(b, o, team, .15f); Belted(b, o); Gear(b, o, v); On(b, o + Bones.Head); Helmet(b, .79f, Iron, 1); Coif(b, o, mail); Mantle(b, o, team * .85f, team * .5f, .36f, .24f);
                    On(b, o + Bones.Hips); b.At(0, 0, 0).Limb(P(-.135f, .36f, .03f), P(-.165f, .04f, -.13f), .02f, .014f, Leather * .55f, 7); b.At(-.166f, .035f, -.133f).Blob(.017f, .02f, .017f, Brass, 0, 0, 7); InHand(b, o, false, a => KiteShield(a, paint)); InHand(b, o, true, Blade); break;
                case Kind.Archer:
                    o = Person(m, team * .92f, Leather, v, arms: Linen, bald: true); Hood(b, o, .755f, team * .72f, v); Gear(b, o, v); On(b, o + Bones.Chest); Quiver(b, .06f, .4f, -.13f, team); Strap(b, o, -1, .026f, Leather * .8f); LongBow(m, o, .34f, Wood); Nocked(m, o, .4f); break;
                case Kind.Healer:
                    o = Person(m, Linen, team, v, arms: Linen, hem: .02f, bald: true); Trunked(b, o); b.At(0, .0f, 0).Lathe(18, Linen * .97f, 1, .82f, (.2f, 0), (.18f, .1f), (.16f, .22f), (.14f, .32f)); b.At(0, 0, 0).Lathe(18, team, 1, .82f, (.196f, .0f), (.204f, .01f), (.196f, .045f), (.186f, .046f)); Hood(b, o, .755f, Linen * .93f, v); Mantle(b, o, team, Linen * .8f, .46f, .25f);
                    On(b, o + Bones.Chest); Strap(b, o, -1, .028f, Leather * .85f); On(b, o + Bones.Hips); b.At(.16f, .24f, .03f, 60).Box(.12f, .11f, .06f, Leather, .9f); b.At(.165f, .33f, .03f, 60).Box(.125f, .03f, .066f, Leather * .8f, .95f); for (int i = 0; i < 4; i++) b.At(.14f + .02f * (i % 2), .355f, .005f + .018f * i, i * 60, 25).Blob(.014f, .034f, .008f, new Rgb(0x78B04E, Mat.Grass), i, .1f, 6); for (int i = 0; i < 3; i++) { b.At(-.12f + .012f * i, .27f, .07f + .028f * (i - 1) * .6f).Lathe(8, i == 1 ? new Rgb(0xB64A3A) : new Rgb(0x4F8F9C), 1, 1, (0, 0), (.015f, .002f), (.017f, .025f), (.007f, .038f), (.007f, .05f), (0, .05f)); }
                    InHand(b, o, true, a => { Haft(a, -.5f, .52f, .0165f, Wood * 1.05f); Wrap(a, -.07f, .08f, .018f, Leather, 6); for (int i = 0; i < 9; i++) { float q = i * .9f; a.At(MathF.Cos(q) * .045f, MathF.Sin(q) * .045f, .5f + .03f * (i % 3), i * 50, 60).Blob(.022f, .05f, .012f, new Rgb(0x6FAE4E, Mat.Grass), i, .1f, 6); } a.At(0, 0, .57f).Blob(.036f, .036f, .036f, Glow, 1, 0, 9); foreach (int s in new[] { 0, 1, 2 }) { float q = s * 2.09f; a.At(0, 0, 0).Limb(P(MathF.Cos(q) * .02f, MathF.Sin(q) * .02f, .5f), P(MathF.Cos(q) * .046f, MathF.Sin(q) * .046f, .57f), .009f, .008f, Brass, 5); a.Limb(P(MathF.Cos(q) * .046f, MathF.Sin(q) * .046f, .57f), P(MathF.Cos(q) * .01f, MathF.Sin(q) * .01f, .63f), .008f, .003f, Brass, 5); } }); break;
                case Kind.Thresher:
                    o = Person(m, Cloth * .9f, team, v, hat: 2, sleeves: 0, arms: Linen); Trunked(b, o); b.At(0, .47f, 0).Lathe(14, team, 1.05f, .77f, (.13f, -.09f), (.137f, -.06f), (.142f, -.02f), (.13f, 0)); Strap(b, o, -1, .045f, team); Gear(b, o, v); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { On(b, o + (s > 0 ? Bones.ForeR : Bones.ForeL)); b.At(s * .1765f, .3f + .014f * i, 0).Lathe(9, Linen * (.9f + .05f * i), 1, 1, (.026f, 0), (.031f, .002f), (.031f, .01f), (.026f, .013f)); }
                    InHand(b, o, true, a => { Haft(a, -.34f, .5f, .0175f, Wood); Wrap(a, -.24f, -.12f, .019f, Leather, 5); Wrap(a, -.05f, .06f, .019f, Leather, 5); a.At(0, 0, .5f).Blob(.026f, .026f, .03f, Iron * .8f, 0, 0, 8); });
                    On(b, o + Bones.Extra); b.Group(0, .255f, 0); for (int i = 0; i < 4; i++) b.At(0, 0, 0).Limb(P(0, 0, .012f + .022f * i), P(0, .002f, .026f + .022f * i), .012f, .012f, Iron * (i % 2 == 0 ? .8f : 1), 6); b.Limb(P(0, 0, .1f), P(0, 0, .4f), .03f, .036f, DarkWood * 1.1f, 9); foreach (float z in new[] { .13f, .25f, .37f }) b.Limb(P(0, 0, z), P(0, 0, z + .018f), .04f, .04f, Iron * .8f, 9); for (int i = 0; i < 6; i++) { float q = i * 1.047f; b.Limb(P(MathF.Cos(q) * .03f, MathF.Sin(q) * .03f, .31f), P(MathF.Cos(q) * .058f, MathF.Sin(q) * .058f, .315f), .009f, .001f, Iron, 4); } b.Group(); break;
                case Kind.Hammerer:
                    o = Person(m, Iron * .62f, team, v, beard: true, sleeves: 2, plate: 1); MailRows(b, o, Iron * .62f, .18f); Trunked(b, o); b.At(0, .55f, 0).Lathe(16, Iron, 1.08f, .86f, (.128f, -.16f), (.142f, -.1f), (.152f, -.03f), (.15f, .02f), (.1f, .09f)); b.At(0, 0, 0).Beam(P(0, .59f, .115f), P(0, .4f, .118f), .014f, .014f, Iron * 1.15f); b.At(0, .17f, 0).Lathe(16, team, 1, .78f, (.172f, 0), (.156f, .1f), (.142f, .19f), (.134f, .22f)); b.At(0, .165f, 0).Lathe(16, Brass, 1, .78f, (.17f, 0), (.178f, .003f), (.176f, .016f), (.168f, .018f)); Belted(b, o);
                    On(b, o + Bones.Head); Helmet(b, .79f, Iron * .9f, 2); Coif(b, o, Iron * .55f); Pauldrons(b, o, Iron * .9f, .07f, 3); Mantle(b, o, new Rgb(0x7A6654, Mat.Fur), Leather * .6f, .3f, .25f, true); InHand(b, o, true, a => { Haft(a, -.36f, .49f, .0145f, DarkWood * 1.1f); Wrap(a, -.27f, -.12f, .0165f, Leather, 6); Wrap(a, -.06f, .07f, .0165f, Leather, 6); a.At(0, -.085f, .465f).Block(.056f, .14f, .062f, Iron * .7f, 8, .02f); a.At(0, -.092f, .465f).Box(.066f, .024f, .072f, Iron * .9f); a.At(0, 0, 0).Limb(P(0, .05f, .465f), P(0, .125f, .445f), .024f, .003f, Iron * .85f, 6); foreach (int s in new[] { -1, 1 }) a.Beam(P(s * .02f, 0, .44f), P(s * .02f, 0, .3f), .012f, .006f, Iron * .6f); a.Limb(P(0, 0, .49f), P(0, 0, .56f), .014f, .002f, Iron, 6); a.At(0, 0, 0); }); break;
                case Kind.Harpooner:
                    var sea = new Rgb(0x5F7F8E, Mat.Cloth); o = Person(m, sea, team, v, beard: v == 1, arms: sea * .95f, bald: true); Hood(b, o, .757f, new Rgb(0x3E5F6C, Mat.Leather), v); Trunked(b, o); b.At(0, .46f, .0f).Lathe(16, team, 1.03f, .76f, (.132f, -.02f), (.138f, 0), (.15f, .07f), (.145f, .09f)); for (int i = 0; i < 9; i++) b.At(0, .43f - .012f * i, 0).Lathe(14, Rope * (.9f + .05f * (i % 2)), 1, .77f, (.133f, 0), (.139f, .002f), (.139f, .009f), (.133f, .011f)); Gear(b, o, v);
                    On(b, o + Bones.Chest); for (int i = 0; i < 2; i++) { b.At(0, 0, 0).Limb(P(-.1f + i * .1f, .22f, -.14f), P(-.06f + i * .1f, 1.0f, -.2f), .013f, .012f, Wood, 6); b.Limb(P(-.06f + i * .1f, 1.0f, -.2f), P(-.055f + i * .1f, 1.12f, -.21f), .026f, .002f, Iron, 5); } b.At(0, .4f, -.15f).Box(.16f, .1f, .05f, Leather, .95f); On(b, o + Bones.Hips); b.At(-.15f, .27f, .04f, 0, 90).Lathe(12, Rope, 1, 1, (.04f, 0), (.065f, .01f), (.065f, .04f), (.04f, .05f));
                    InHand(b, o, false, a => Shield(a, 0, .04f, .03f, .12f, paint)); On(b, o + Bones.Extra); b.Group(0, .255f, 0); Haft(b, -.4f, .5f, .015f, Wood); Wrap(b, -.05f, .06f, .017f, Rope, 6); b.Limb(P(0, 0, .5f), P(0, 0, .72f), .03f, .002f, Iron * 1.1f, 6); foreach (int s in new[] { -1, 1 }) b.Limb(P(0, 0, .6f), P(0, s * .062f, .5f), .012f, .002f, Iron, 5); b.Group(); break;
                case Kind.Stalker:
                    var moss = new Rgb(0x64803F, Mat.Cloth); o = Person(m, moss, team, v, arms: moss * .85f, bald: true); Hood(b, o, .755f, moss * .78f, v); Mantle(b, o, moss * .7f, moss * .45f, .42f, .27f); b.Weigh = p => p.Y > .43f ? (o + Bones.Chest, o + Bones.Cape, Step(.575f, .47f, p.Y)) : (o + Bones.Cape, o + Bones.Cape2, Step(.43f, .3f, p.Y)); for (int i = 0; i < 26; i++) { float u = (MeshData.Hash(i, 1) - .5f) * 2, t = MeshData.Hash(i, 2); b.At(u * .27f * (.5f + .3f * t), .57f - .37f * t, -.1f - .05f * t + .06f * u * u, i * 40, 60).Blob(.024f, .01f, .036f, new Rgb(i % 3 == 0 ? 0x8E9A46 : 0x6F9644, Mat.Grass), i, .15f, 6); }
                    On(b, o + Bones.Chest); Strap(b, o, -1, .034f, team); Gear(b, o, v); CrossbowIn(m, o, team); break;
                case Kind.Crossbow:
                    o = Person(m, mail, team, v, sleeves: 2, plate: 1); MailRows(b, o, mail, .18f); Surcoat(b, o, team, .15f); Belted(b, o); Trunked(b, o); b.At(0, .56f, 0).Lathe(15, Leather * .85f, 1.05f, .88f, (.16f, -.05f), (.153f, 0), (.1f, .07f));
                    On(b, o + Bones.Head); b.At(0, .802f, -.004f).Lathe(18, Iron, 1, 1.04f, (.088f, -.02f), (.142f, -.044f), (.144f, -.036f), (.095f, .0f), (.087f, .04f), (.056f, .085f), (0, .1f)); b.At(0, .802f, -.004f).Lathe(16, Iron * .7f, 1, 1.04f, (.09f, .0f), (.0985f, .002f), (.096f, .014f), (.085f, .016f)); Coif(b, o, mail); On(b, o + Bones.Head); b.At(0, 0, 0).Beam(P(0, .81f, .102f), P(0, .905f, .0f), .012f, .012f, Iron * 1.15f); b.Beam(P(0, .81f, -.11f), P(0, .905f, 0), .012f, .012f, Iron * 1.15f); for (int i = 0; i < 10; i++) { float a = i * .628f; b.At(MathF.Cos(a) * .126f, .774f, MathF.Sin(a) * .131f).Blob(.005f, .005f, .005f, Iron * 1.2f, 0, 0, 5); } b.At(0, 0, 0); foreach (int q in new[] { -1, 1 }) b.Beam(P(q * .088f, .772f, .02f), P(q * .04f, .665f, .06f), .012f, .008f, Leather);
                    On(b, o + Bones.Chest); for (int i = 0; i < 5; i++) { float x = (i - 2) * .066f, dz = -.018f * MathF.Abs(i - 2); b.At(x, .2f + .012f * MathF.Abs(i - 2), -.155f - dz).Box(.064f, .47f - .03f * MathF.Abs(i - 2), .022f, i == 2 ? Linen.As(Mat.Planks) : paint); } b.At(0, .43f, -.172f).Blob(.03f, .03f, .015f, Brass, 1, 0, 8); foreach (float y in new[] { .25f, .6f }) b.At(0, y, -.17f).Box(.3f, .022f, .012f, Iron * .7f); On(b, o + Bones.Hips); Quiver(b, .13f, .3f, -.02f, team); CrossbowIn(m, o, team); break;

                case Kind.Sapper: Miner(m, b, team, v); break;
                case Kind.Axeman: AxeThrower(m, b, team, v); break;
                case Kind.Berserker: Berserk(m, b, team, v); break;
                case Kind.Janissary: Janissary(m, b, team, v); break;
                case Kind.Lord: Lord(m, b, team, v); break;
                case Kind.FishingBoat: case Kind.Ferry: case Kind.Cog: case Kind.FireShip: case Kind.ThunderCog: case Kind.Longship: case Kind.Dromon: case Kind.Drekkar: Ship(m, k, team, v); return;

                // ---------------------------------------------------- Berittene
                case Kind.Scout:
                    o = Person(m, team, Leather, v, arms: Linen); On(b, o + Bones.Head); b.At(0, .795f, -.02f).Lathe(14, Leather, 1, 1, (.09f, -.004f), (.17f, 0), (.168f, .013f), (.1f, .025f), (.088f, .08f), (.05f, .1f), (0, .105f)); b.At(0, .815f, -.02f).Lathe(14, team, 1, 1, (.09f, 0), (.102f, .002f), (.1f, .018f), (.088f, .02f)); b.At(0, 0, 0).Limb(P(.09f, .83f, -.04f), P(.15f, .93f, -.14f), .012f, .004f, new Rgb(0xE8E2D4, Mat.Fur), 6); Mantle(b, o, team * .8f, team * .5f, .42f, .25f); Gear(b, o, v);
                    InHand(b, o, true, a => { Haft(a, -.5f, .78f, .0145f, Wood); a.At(0, 0, .8f).Blob(.022f, .022f, .026f, Brass, 0, 0, 8); a.Group(GripR.X, GripR.Y, GripR.Z); FlagOn(a, .6f, .4f, .26f, team); }); Steed(m, new Rgb(0xB08A5E, Mat.Fur), new Rgb(0x4A3526, Mat.Fur), team, 0, v); m.Height = 1.62f; return;
                case Kind.Rider:
                    o = Person(m, mail, team, v, sleeves: 2, plate: 1); MailRows(b, o, mail, .18f); Surcoat(b, o, team, .17f); Belted(b, o); On(b, o + Bones.Head); Helmet(b, .79f, Iron, 1); Crest(b, .912f, team); Coif(b, o, mail); Mantle(b, o, team * .85f, team * .5f, .34f, .24f); InHand(b, o, false, a => Shield(a, 0, .05f, .035f, .16f, paint));
                    InHand(b, o, true, a => { Haft(a, -.5f, .92f, .0185f, Wood); Wrap(a, -.06f, .07f, .02f, Leather, 6); Point(a, .92f, .24f, .036f, Iron * 1.12f); a.Group(GripR.X, GripR.Y, GripR.Z); FlagOn(a, .74f, .24f, .13f, team); }); Steed(m, new Rgb(v == 1 ? 0x8A5A3C : 0x6A4A38, Mat.Fur), new Rgb(0x241C18, Mat.Fur), team, 1, v); m.Height = 1.62f; return;
                case Kind.HorseArcher:
                    o = Person(m, team, Leather, v, arms: new Rgb(0xD8C49C, Mat.Cloth), beard: v == 1); On(b, o + Bones.Head); b.At(0, .8f, 0).Lathe(15, new Rgb(0x8A6444, Mat.Fur), 1, 1, (.1f, -.045f), (.128f, -.03f), (.13f, .02f), (.108f, .04f)); b.At(0, .82f, 0).Lathe(13, team, 1, 1, (.108f, 0), (.09f, .06f), (.045f, .115f), (0, .15f)); b.At(0, .975f, 0).Blob(.018f, .02f, .018f, Brass, 0, 0, 7); foreach (int s in new[] { -1, 1 }) b.At(s * .102f, .73f, .0f).Blob(.018f, .055f, .04f, new Rgb(0x8A6444, Mat.Fur), 2, .08f, 8);
                    Trunked(b, o); b.At(0, .5f, 0).Lathe(15, Leather * 1.1f, 1.04f, .78f, (.138f, -.09f), (.15f, -.02f), (.158f, .03f), (.13f, .09f)); for (int k2 = 0; k2 < 3; k2++) for (int i = 0; i < 14; i++) { float a = i * .4488f + k2 * .22f; b.At(MathF.Cos(a) * (.146f + .006f * k2), .435f + .035f * k2, MathF.Sin(a) * (.108f + .005f * k2), 90 - a * 57.3f).Box(.05f, .034f, .008f, Iron * (.7f + .08f * (i % 2)), .9f); } Gear(b, o, v); On(b, o + Bones.Hips); Quiver(b, -.17f, .24f, -.1f, team); LongBow(m, o, .28f, DarkWood * 1.25f); Nocked(m, o, .36f); Steed(m, new Rgb(0xCDB48C, Mat.Fur), new Rgb(0x6A5238, Mat.Fur), team, 0, v); m.Height = 1.6f; return;
                case Kind.Cataphract:
                    var gold = new Rgb(0xE2B94E, Mat.Metal); o = Person(m, gold * .92f, team, v, sleeves: 3, arms: gold * .8f, plate: 2); Surcoat(b, o, team, .16f); Belted(b, o); Trunked(b, o); b.At(0, .55f, 0).Lathe(16, gold, 1.06f, .84f, (.14f, -.09f), (.152f, -.03f), (.15f, .02f), (.1f, .08f)); b.At(0, .5f, .128f, 0, 90).Lathe(12, Brass * 1.1f, 1, 1, (0, 0), (.035f, .002f), (.03f, .012f), (0, .018f)); On(b, o + Bones.Head); Helmet(b, .79f, gold, 1); Crest(b, .912f, team); Coif(b, o, mail);
                    Pauldrons(b, o, gold * 1.05f, .07f, 3); Mantle(b, o, Linen, team * .7f, .4f, .27f); InHand(b, o, false, a => Shield(a, 0, .05f, .035f, .17f, paint)); InHand(b, o, true, a => { Haft(a, -.12f, .36f, .017f, Wood); Wrap(a, -.06f, .07f, .019f, Leather, 6); a.At(0, 0, .4f).Blob(.056f, .056f, .062f, Iron * .95f, 2, 0, 11); for (int i = 0; i < 8; i++) { float q = i * .785f; a.At(0, 0, 0).Beam(P(MathF.Cos(q) * .03f, MathF.Sin(q) * .03f, .35f), P(MathF.Cos(q) * .075f, MathF.Sin(q) * .075f, .4f), .012f, .03f, gold); a.Limb(P(MathF.Cos(q) * .05f, MathF.Sin(q) * .05f, .4f), P(MathF.Cos(q) * .1f, MathF.Sin(q) * .1f, .405f), .013f, .002f, Iron * 1.1f, 5); } a.At(0, 0, -.13f).Blob(.024f, .024f, .02f, Brass, 0, 0, 8); });
                    Steed(m, new Rgb(0xEDE6D6, Mat.Fur), new Rgb(0xD9C08A, Mat.Fur), team, 1, v); m.Height = 1.7f; return;
                case Kind.Lancer:
                    o = Person(m, Iron, team, v, sleeves: 3, arms: Iron * .9f, plate: 2, bald: true); Surcoat(b, o, team, .17f); Belted(b, o); Trunked(b, o); b.At(0, .55f, 0).Lathe(16, Iron * 1.05f, 1.07f, .87f, (.138f, -.12f), (.152f, -.04f), (.15f, .02f), (.1f, .08f)); b.At(0, 0, 0).Beam(P(0, .6f, .112f), P(0, .43f, .124f), .014f, .014f, Iron * 1.2f);
                    On(b, o + Bones.Head); b.At(0, .757f, 0).Lathe(16, Iron * 1.05f, 1, 1.06f, (.075f, -.115f), (.1f, -.085f), (.112f, .0f), (.108f, .06f), (.075f, .12f), (0, .15f)); b.At(0, .762f, .106f).Box(.15f, .014f, .03f, Dark); for (int i = 0; i < 9; i++) b.At(-.04f + .02f * (i % 5), .7f + .022f * (i / 5), .11f).Blob(.0055f, .0055f, .0055f, Dark, 0, 0, 5); b.At(0, .72f, .106f, 0, 8).Box(.02f, .14f, .03f, Brass); b.At(0, .748f, .1f).Box(.18f, .012f, .02f, Brass); foreach (int s in new[] { -1, 1 }) b.At(s * .11f, .765f, .01f).Blob(.014f, .024f, .024f, Brass, 0, 0, 8);
                    b.At(0, 0, 0); for (int q = 0; q < 3; q++) for (int i = 0; i < 8; i++) { float t = i / 7f, x = (q - 1) * .022f * (1 + t); b.Limb(P(x, .895f + .075f * MathF.Sin(t * 2.4f), -.02f - .2f * t), P(x * 1.15f, .915f + .075f * MathF.Sin(t * 2.4f + .4f) - .05f * t, -.05f - .22f * t), .026f - .01f * t, .016f - .008f * t, Rgb.Mix(team, Linen, (i + q) % 2 * .5f).As(Mat.Fur), 6); }
                    Pauldrons(b, o, Iron * 1.05f, .082f, 4); InHand(b, o, false, a => KiteShield(a, paint));
                    InHand(b, o, true, a => { a.At(0, 0, 0).Limb(P(0, 0, -.5f), P(0, 0, .06f), .024f, .031f, paint, 9); a.At(0, 0, .055f, 0, 90).Lathe(13, Iron, 1, 1, (.03f, 0), (.078f, .012f), (.07f, .03f), (.026f, .1f)); for (int i = 0; i < 9; i++) { float t = i / 9f, t2 = (i + 1) / 9f; a.At(0, 0, 0).Limb(P(0, 0, .1f + 1.05f * t), P(0, 0, .1f + 1.05f * t2), .027f - .012f * t, .027f - .012f * t2, i % 2 == 0 ? paint : Linen.As(Mat.Planks), 9); } Point(a, 1.15f, .2f, .03f, Iron * 1.12f); a.Group(GripR.X, GripR.Y, GripR.Z); FlagOn(a, .92f, .34f, .18f, team); });
                    m.Rig.FootX = .25f; int h = Steed(m, new Rgb(0x4E3C34, Mat.Fur), new Rgb(0x1E1816, Mat.Fur), team, 0, v); Barding(b, h, team, Iron * .97f); m.Height = 1.7f; return;

                case Kind.Catapult: Catapult(m, b, team, v); return;
                case Kind.Ram: Ram(m, b, team, v); return;
                case Kind.SiegeTower: Belfry(m, b, team, v); return;
                case Kind.TradeCart: TradeCart(m, b, team, v); return;
                case Kind.BoltThrower: BoltThrower(m, b, team, v); return;
                case Kind.Cannon: Cannon(m, b, team, v); return;
            }
            m.Height = 1.0f;
        }
        static void Belted(MeshData b, int o)
        {
            Trunked(b, o); b.At(0, 0, 0).Lathe(18, Leather * .7f, 1, .78f, (.128f, .348f), (.151f, .353f), (.149f, .397f), (.128f, .403f)); b.At(0, .354f, .115f).Box(.052f, .044f, .012f, Brass); b.At(0, .364f, .119f).Box(.028f, .024f, .012f, Leather * .5f); for (int i = 0; i < 8; i++) { float a = .5f + i * .755f; b.At(MathF.Sin(a) * .151f, .376f, MathF.Cos(a) * .118f).Blob(.008f, .008f, .008f, Brass, 0, 0, 5); } b.At(0, 0, 0).Beam(P(-.035f, .37f, .118f), P(-.055f, .22f, .13f), .022f, .008f, Leather * .7f); b.At(-.056f, .215f, .131f).Blob(.011f, .012f, .006f, Brass, 0, 0, 6);
        }
        /// <summary>Fahne am Schaft: weht entlang der Hochachse der Hand.</summary>
        static void FlagOn(MeshData a, float z, float len, float h, Rgb team)
        {
            var c = team.As(Mat.Flag); var w = Linen.As(Mat.Flag); const int n = 7; a.At(0, 0, 0);
            for (int i = 0; i < n; i++) { float t = i / (float)n, t2 = (i + 1) / (float)n; for (int k = 0; k < 3; k++) { float lo = k == 0 ? 0 : k == 1 ? .38f : .62f, hi = k == 0 ? .38f : k == 1 ? .62f : 1; a.Ribbon(P(0, .012f + t * len, z + (lo - .5f) * h * (1 - .45f * t)), P(0, .012f + t * len, z + (hi - .5f) * h * (1 - .45f * t)), P(0, .012f + t2 * len, z + (hi - .5f) * h * (1 - .45f * t2)), P(0, .012f + t2 * len, z + (lo - .5f) * h * (1 - .45f * t2)), t, t2, k == 1 ? w : c); } }
        }
    }
}
