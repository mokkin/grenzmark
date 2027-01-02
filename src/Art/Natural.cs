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
        static void Natural(Model m) { var b = m.Parts[0].Mesh; if (m.Rig.Man >= 0) { Natural(b, m.Rig.Man); m.Rig.Fist = Fists(m.Rig, b, m.Rig.Man); } if (m.Rig.Mate >= 0) { Natural(b, m.Rig.Mate); m.Rig.MateFist = Fists(m.Rig, b, m.Rig.Mate); } }
        /// <summary>Trennt die Fäuste von dem, was sie halten: Haut, Handschuh und Stulpe hängen an eigenen Knochen.</summary>
        static int Fists(Rig r, MeshData b, int o)
        {
            int f = r.Count; r.Joint.Add(r.Joint[o + Bones.HandR]); r.Joint.Add(r.Joint[o + Bones.HandL]); int Of(int bone) => bone == o + Bones.HandR ? f : bone == o + Bones.HandL ? f + 1 : bone;
            for (int i = 0; i < b.Pos.Count; i++) if (b.Uv[i].Fit) { var (sa, sb, w) = b.Skin[i]; b.Skin[i] = ((byte)Of(sa), (byte)Of(sb), w); } return f;
        }
        /// <summary>Größe im Spiel: Menschen sind für den Überblick etwas größer als im Maßstab der Häuser.</summary>
        public static float Size(Kind k) => k == Kind.Lord ? 1.25f : k.Beast() || k == Kind.TradeCart || k >= Kind.FishingBoat && k <= Kind.Dromon || k == Kind.Drekkar ? 1 : k == Kind.Scout || k == Kind.Rider || k == Kind.HorseArcher || k == Kind.Cataphract || k == Kind.Lancer ? 1.08f : k == Kind.Catapult || k == Kind.Ram || k == Kind.BoltThrower || k == Kind.Cannon || k == Kind.SiegeTower ? Tall : 1.15f;
    }
}
