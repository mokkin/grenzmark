using System;
using System.Collections.Generic;
using Grenzmark.Sim;

namespace Grenzmark.Art
{
    /// <summary>
    /// Natürliche Körpermaße. Die Kleidung in Figures.cs ist auf eine breite Gliederpuppe geschneidert; hier wird jede Ecke samt Gelenken
    /// auf einen Menschen von knapp sieben Kopflängen umgeformt. Was in der Hand liegt, wandert nur mit und behält seine Maße.
    /// </summary>
    public static partial class Models
    {
        static readonly V3[] Doll = Joints(false), Human = Joints(true);
        static V3[] Joints(bool human)
        {
            var j = new List<V3> { P(0, .33f, 0), P(0, .4f, 0), P(0, .635f, 0) };
            foreach (int s in new[] { 1, -1 }) { j.Add(P(s * .155f, .565f, 0)); j.Add(P(s * .172f, .425f, 0)); j.Add(P(s * .178f, .29f, 0)); }
            foreach (int s in new[] { 1, -1 }) { j.Add(P(s * .065f, .3f, 0)); j.Add(P(s * .068f, .115f, 0)); j.Add(P(s * .07f, -.05f, 0)); }
            j.Add(P(0, .6f, -.085f)); j.Add(P(0, .38f, -.13f)); j.Add(P(0, .255f, 0)); if (!human) return j.ToArray();
            j[Bones.Head] = P(0, .593f, 0); j[Bones.Cape] = P(0, .572f, -.065f); j[Bones.Cape2] = P(0, .38f, -.1f);
            foreach (int s in new[] { 1, -1 })
            {
                int a = s > 0 ? Bones.ArmR : Bones.ArmL, l = s > 0 ? Bones.LegR : Bones.LegL;
                j[a] = P(s * .094f, .553f, 0); j[a + 1] = P(s * .1072f, .413f, 0); j[a + 2] = P(s * .113f, .278f, 0); j[l] = P(s * .048f, .31f, 0); j[l + 1] = P(s * .0502f, .125f, 0); j[l + 2] = P(s * .0517f, -.05f, 0);
            }
            return j.ToArray();
        }
        /// <summary>Lage einer Ecke nach dem Umformen, dazu die Streckung für die Normalen.</summary>
        static V3 Shape(int bone, V3 p, out V3 k)
        {
            V3 d = Doll[bone], h = Human[bone];
            switch (bone)
            {
                case Bones.Hips: case Bones.Chest: case Bones.Cape: case Bones.Cape2: { bool top = p.Y > .53f; float z = .76f + .12f * Step(.33f, .2f, p.Y); k = P(.7f, top ? .6f : 1, z); return P(p.X * .7f, top ? .53f + (p.Y - .53f) * .6f : p.Y, p.Z * z); }
                case Bones.Head: k = P(.64f, .64f, .64f); break;
                case Bones.ArmR: case Bones.ArmL: case Bones.ForeR: case Bones.ForeL: k = P(.72f, 1, .74f); break;
                case Bones.HandR: case Bones.HandL: k = P(.74f, .78f, .74f); break;
                case Bones.LegR: case Bones.LegL: k = P(.74f, 1, .76f); break;
                case Bones.ShinR: case Bones.ShinL: k = P(.74f, 1.06f, .76f); break;
                case Bones.FootR: case Bones.FootL: k = P(.76f, 1, .8f); break;
                default: k = P(1, 1, 1); return p;
            }
            return P(h.X + (p.X - d.X) * k.X, h.Y + (p.Y - d.Y) * k.Y, h.Z + (p.Z - d.Z) * k.Z);
        }
        /// <summary>Griff der umgeformten Hand; siehe <see cref="Bones.Grip"/>.</summary>
        public static V3 NewGrip() => Shape(Bones.HandR, GripR, out _);
        /// <summary>So weit rücken Waffen mit der rechten Hand zum Körper (links gespiegelt).</summary>
        public static V3 Moved(int side) { var d = Bones.Grip - GripR; return P(d.X * side, d.Y, d.Z); }
        static void Natural(MeshData b, int o)
        {
            int own = 0; for (int i = 0; i < b.Pos.Count; i++)
            {
                while (own < b.Own.Count && i >= b.Own[own].to) own++; bool flesh = own < b.Own.Count && i >= b.Own[own].from; var (sa, sb, w) = b.Skin[i]; int ba = sa - o, bb = sb - o; if (ba < 0 || ba >= Bones.Man || b.Uv[i].Fit) continue;
                V3 One(int bone, out V3 k) { if (!flesh && (bone == Bones.HandR || bone == Bones.HandL)) { k = P(1, 1, 1); return b.Pos[i] + Moved(bone == Bones.HandR ? 1 : -1); } return Shape(bone, b.Pos[i], out k); }
                V3 p = One(ba, out var ka); if (w > 0 && bb >= 0 && bb < Bones.Man) { p = V3.Mix(p, One(bb, out var kb), w); ka = V3.Mix(ka, kb, w); }
                b.Pos[i] = p; var n = b.Nor[i]; b.Nor[i] = P(n.X / ka.X, n.Y / ka.Y, n.Z / ka.Z).Normalized();
            }
        }
        static void Natural(Model m) { var b = m.Parts[0].Mesh; if (m.Rig.Man >= 0) Natural(b, m.Rig.Man); if (m.Rig.Mate >= 0) Natural(b, m.Rig.Mate); }
        /// <summary>Größe im Spiel: Menschen sind für den Überblick etwas größer als im Maßstab der Häuser.</summary>
        public static float Size(Kind k) => k == Kind.Lord ? 1.25f : k.Beast() || k == Kind.TradeCart || k >= Kind.FishingBoat && k <= Kind.Dromon || k == Kind.Drekkar ? 1 : k == Kind.Scout || k == Kind.Rider || k == Kind.HorseArcher || k == Kind.Cataphract || k == Kind.Lancer ? 1.08f : k == Kind.Catapult || k == Kind.Ram || k == Kind.BoltThrower || k == Kind.Cannon || k == Kind.SiegeTower ? Tall : 1.15f;

        // ------------------------------------------------------------ Kopf
        static float Hump(float x, float y, float x0, float y0, float sx, float sy) { x = (x - x0) / sx; y = (y - y0) / sy; return MathF.Exp(-x * x - y * y); }
        /// <summary>Schädel mit Stirn, Augenhöhlen, Nase, Wangenknochen, Mund und Kinn aus einem Guss.</summary>
        static void Skull(MeshData b, float y, Rgb skin, int v, Rgb stubble, float shade = 0)
        {
            float wide = .072f + .003f * (v % 3), chin = .8f + .1f * (v % 2), nose = .85f + .15f * ((v + 1) % 3); var lip = Rgb.Mix(skin, new Rgb(0x8E4438, Mat.Skin), .45f);
            V3 F(float u, float t)
            {
                // Die Spalten liegen vorn dichter, dort sitzt das Gesicht
                float q = (u - .5f) * 2, a = MathF.PI * (q * .62f + q * MathF.Abs(q) * .38f), f = (t - .5f) * MathF.PI, dx = MathF.Sin(a) * MathF.Cos(f), dy = MathF.Sin(f), dz = MathF.Cos(a) * MathF.Cos(f), low = MathF.Max(0, -dy), front = Step(-.05f, .5f, dz), ax = MathF.Abs(dx);
                float e = 0; if (front > 0)
                    e = front * (.021f * nose * Hump(dx, dy, 0, -.24f, .12f, .12f) + .0115f * nose * MathF.Exp(-dx * dx / .0072f) * Step(-.34f, -.12f, dy) * Step(.22f, .02f, dy) - .0125f * Hump(ax, dy, .33f, .035f, .17f, .115f) + .0055f * Hump(ax, dy, .3f, .21f, .25f, .075f) + .0055f * Hump(ax, dy, .56f, -.12f, .17f, .13f)
                        - .006f * Hump(ax, dy, .5f, -.45f, .18f, .17f) + .0052f * Hump(dx, dy, 0, -.475f, .17f, .035f) + .0055f * Hump(dx, dy, 0, -.575f, .14f, .035f) - .0035f * Hump(dx, dy, 0, -.52f, .2f, .02f) - .004f * Hump(dx, dy, 0, -.67f, .22f, .045f) + .011f * chin * Hump(dx, dy, 0, -.82f, .24f, .13f));
                float x = dx * wide * (1 - .3f * low * low - .05f * MathF.Max(0, dy)), z = dz * .088f * (dz < 0 ? 1.04f - .22f * low : 1 - .04f * low) - .006f * low, h = dy * (dy > 0 ? .094f : .1f); return P(x + dx * e, y + .757f + h + dy * e * .4f, z + dz * e);
            }
            Rgb C(float u, float t)
            {
                float q = (u - .5f) * 2, a = MathF.PI * (q * .62f + q * MathF.Abs(q) * .38f), f = (t - .5f) * MathF.PI, dx = MathF.Sin(a) * MathF.Cos(f), dy = MathF.Sin(f), dz = MathF.Cos(a) * MathF.Cos(f), ax = MathF.Abs(dx); if (dz < 0) return skin * (.9f - shade * .3f);
                var c = skin * (1 - .24f * Hump(ax, dy, .33f, .05f, .2f, .1f) - shade * Step(-.1f, .6f, dy)); c = Rgb.Mix(c, new Rgb(0xB4624C, Mat.Skin), .16f * Hump(ax, dy, .5f, -.2f, .2f, .16f) + .14f * Hump(dx, dy, 0, -.26f, .14f, .1f)); c = Rgb.Mix(c, stubble.As(Mat.Skin), .2f * Step(-.36f, -.56f, dy) * (v % 3 == 1 ? 1.5f : .7f)); return Rgb.Mix(c, lip, .85f * Step(.19f, .11f, ax) * Step(-.42f, -.46f, dy) * Step(-.63f, -.58f, dy));
            }
            b.At(0, 0, 0).Hull(26, 18, F, C);
            foreach (int s in new[] { -1, 1 })
            {
                // Augapfel sitzt in der Höhle, Lid und Braue werfen Schatten darauf
                b.At(s * .0262f, y + .7605f, .0712f).Blob(.0112f, .0088f, .0082f, new Rgb(0xD8CFC0), 0, 0, 7); b.At(s * .0258f, y + .7603f, .0778f).Blob(.0052f, .0058f, .0026f, v % 2 == 0 ? new Rgb(0x2E231A) : new Rgb(0x2B3A46), 0, 0, 6); b.At(s * .0264f, y + .7682f, .0722f).Blob(.0135f, .0046f, .0092f, skin * .82f, 0, 0, 6);
                b.At(0, 0, 0).Limb(P(s * .012f, y + .7765f, .0845f), P(s * .042f, y + .7785f, .073f), .0034f, .0022f, stubble * .8f, 4); b.At(s * (wide - .002f), y + .748f, -.006f, s * 14).Blob(.0065f, .021f, .0135f, skin * .92f, 0, 0, 7); b.At(s * (wide + .003f), y + .75f, -.002f, s * 14).Blob(.0035f, .012f, .007f, skin * .7f, 0, 0, 5);
            }
            b.At(0, 0, 0);
        }
        /// <summary>Kettenhaube: fällt vom Helmrand über Hals und Schultern.</summary>
        static void Coif(MeshData b, int o, Rgb mail)
        {
            b.Group(); b.Weigh = p => (o + Bones.Chest, o + Bones.Head, Step(.625f, .69f, p.Y)); b.At(0, 0, 0).Lathe(18, mail, 1, .9f, (.176f, .583f), (.172f, .598f), (.132f, .632f), (.096f, .662f), (.086f, .69f)); for (int i = 0; i < 4; i++) b.At(0, .598f + .018f * i, 0).Lathe(18, mail * (i % 2 == 0 ? .82f : 1.12f), 1, .9f, (.166f - .023f * i, 0), (.1715f - .0225f * i, .002f), (.1655f - .0235f * i, .008f), (.158f - .024f * i, .009f));
            On(b, o + Bones.Head); b.At(0, 0, 0).Hull(20, 9, (u, t) => { float a = (.17f + .66f * u) * MathF.PI * 2, f = -.95f + 1.75f * t, c = MathF.Cos(f); return P(MathF.Sin(a) * .0855f * c * (f < 0 ? 1 - .1f * f * f : 1), .757f + MathF.Sin(f) * .104f, MathF.Cos(a) * .097f * c - .004f); }, (u, t) => mail * (((int)(t * 18) & 1) == 0 ? .9f : 1.08f)); b.At(0, .676f, .03f).Blob(.056f, .024f, .052f, mail * .95f, 0, 0, 10); b.At(0, 0, 0);
        }
    }
}
