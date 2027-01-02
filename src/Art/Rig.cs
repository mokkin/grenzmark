using System;
using System.Collections.Generic;

namespace Grenzmark.Art
{
    /// <summary>Lage im Raum: drei Achsen und ein Ursprung. a * b wendet erst b an, dann a.</summary>
    public struct Xf
    {
        public V3 X, Y, Z, O;
        public static readonly Xf Id = new Xf { X = new V3(1, 0, 0), Y = new V3(0, 1, 0), Z = new V3(0, 0, 1) };
        public V3 Dir(V3 p) => new V3(X.X * p.X + Y.X * p.Y + Z.X * p.Z, X.Y * p.X + Y.Y * p.Y + Z.Y * p.Z, X.Z * p.X + Y.Z * p.Y + Z.Z * p.Z);
        public V3 At(V3 p) => Dir(p) + O;
        public static Xf operator *(in Xf a, in Xf b) => new Xf { X = a.Dir(b.X), Y = a.Dir(b.Y), Z = a.Dir(b.Z), O = a.At(b.O) };
        public static Xf Move(float x, float y, float z) { var r = Id; r.O = new V3(x, y, z); return r; }
        public static Xf Move(V3 p) { var r = Id; r.O = p; return r; }
        /// <summary>Winkel in Grad. pitch &gt; 0 neigt nach vorn, yaw &gt; 0 dreht nach rechts, roll &gt; 0 kippt nach links.</summary>
        public static Xf Rot(float pitch, float yaw = 0, float roll = 0)
        {
            const float K = MathF.PI / 180; float cp = MathF.Cos(pitch * K), sp = MathF.Sin(pitch * K), cy = MathF.Cos(yaw * K), sy = MathF.Sin(yaw * K), cr = MathF.Cos(roll * K), sr = MathF.Sin(roll * K);
            var x = new Xf { X = new V3(1, 0, 0), Y = new V3(0, cp, sp), Z = new V3(0, -sp, cp) }; var y = new Xf { X = new V3(cy, 0, -sy), Y = new V3(0, 1, 0), Z = new V3(sy, 0, cy) }; var z = new Xf { X = new V3(cr, sr, 0), Y = new V3(-sr, cr, 0), Z = new V3(0, 0, 1) };
            return y * x * z;
        }
        /// <summary>Achse Z zeigt nach dir, Y möglichst nach up.</summary>
        public static Xf Look(V3 dir, V3 up)
        {
            var z = dir.Normalized(); var x = V3.Cross(up, z); if (V3.Dot(x, x) < 1e-6f) x = V3.Cross(MathF.Abs(z.Y) > .9f ? new V3(0, 0, z.Y > 0 ? -1 : 1) : new V3(0, 1, 0), z); x = x.Normalized(); return new Xf { X = x, Y = V3.Cross(z, x), Z = z };
        }
        /// <summary>Drehung um einen festen Punkt.</summary>
        public Xf Around(V3 p) => Move(p) * this * Move(p * -1);
        /// <summary>Umkehrung einer reinen Drehung mit Verschiebung.</summary>
        public Xf Inv() { var r = new Xf { X = new V3(X.X, Y.X, Z.X), Y = new V3(X.Y, Y.Y, Z.Y), Z = new V3(X.Z, Y.Z, Z.Z) }; r.O = r.Dir(O) * -1; return r; }
        public Xf Scaled(float f) => new Xf { X = X * f, Y = Y * f, Z = Z * f, O = O };
        public bool Finite => float.IsFinite(X.X + X.Y + X.Z + Y.X + Y.Y + Y.Z + Z.X + Z.Y + Z.Z + O.X + O.Y + O.Z);
    }

    /// <summary>Skelett: Gelenke in Ruhelage. Mehrere Körper (Reiter und Pferd, Geschütz und Mannschaft) teilen sich eines.</summary>
    public sealed class Rig
    {
        public const int Most = 64;
        public readonly List<V3> Joint = new List<V3>();
        /// <summary>Erster Knochen je Körper, -1 = nicht vorhanden.</summary>
        public int Man = -1, Mate = -1, Horse = -1, Engine = -1, Beast = -1, Cart = -1;
        /// <summary>Fäuste (rechts, links) eines Menschen: Sie folgen dem Handgelenk, HandR und HandL dagegen dem, was die Hand hält. -1 = keine.</summary>
        public int Fist = -1, MateFist = -1;
        /// <summary>Stoffbahnen eines langen Gewandes: erst vier am Gürtel (vorn rechts, hinten rechts, hinten links, vorn links), dann die vier, die auf Kniehöhe daran hängen; -1 = der Schoß folgt den Beinen. Hem = Höhe des Saums, Fold = Höhe des Knicks.</summary>
        public int Skirt = -1, MateSkirt = -1; public float Hem, MateHem; public const float Belt = .345f, Fold = .135f; public static readonly V3[] Hinge = { new V3(.055f, Belt, .060f), new V3(.055f, Belt, -.040f), new V3(-.055f, Belt, -.040f), new V3(-.055f, Belt, .060f), new V3(.055f, Fold, .060f), new V3(.055f, Fold, -.056f), new V3(-.055f, Fold, -.056f), new V3(-.055f, Fold, .060f) };
        /// <summary>Schrittlänge der Vierbeiner, Fußabstand des Reiters, Radhalbmesser der Geräte.</summary>
        public float Stride = .5f, FootX = .2f, WheelRadius = .2f;
        /// <summary>Sitzpunkt des Reiters auf dem Pferd in Ruhelage; ManeSide: Seite, auf die die Mähne fällt (1 = rechts); Belly: tiefster Punkt von Brust und Bauch eines Tieres.</summary>
        public V3 Seat; public float ManeSide = 1, Belly;
        /// <summary>Vierbeiner: je Bein Zehe und Ferse am Boden; um sie rollt der Huf ab.</summary>
        public readonly V3[] Tread = new V3[8];
        /// <summary>Erste der vier Bahnen eines Rosskleids (vorn links, vorn rechts, hinten links, hinten rechts) oder -1; DressHem = Höhe des Saums, DressStiff = Steife des Harnischs. Drop: Aufhängepunkte.</summary>
        public int Dress = -1; public float DressHem = .24f, DressStiff; public static readonly V3[] Drop = { new V3(-.10f, .50f, .35f), new V3(.10f, .50f, .35f), new V3(-.10f, .50f, -.34f), new V3(.10f, .50f, -.34f) };
        /// <summary>Enden der Riemen, die der Reiter hält: Zügel in der Linken, rechter und linker Steigbügel; beim Karren die Leinen rechts und links. Stürzt er, bleiben sie am Pferd. -1 = keine.</summary>
        public int Tie = -1;
        /// <summary>Schiffe: Standplätze der Mannschaft an Deck und ihre Größe dort.</summary>
        public bool Ship; public readonly Xf[] Berth = { Xf.Id, Xf.Id }; public float Crew = 1;
        /// <summary>Segel: Richtung, in der das Tuch von der Rah hängt, und die, in die es sich bläht. Tiller: Griff des Ruders; Lever: Übersetzung vom Riemen auf den Ruderer.</summary>
        public V3 Furl = new V3(0, -1, 0), Blow = new V3(0, 0, 1), Tiller; public float Lever = 1;
        /// <summary>Am fertigen Netz gemessen: wie weit die Waffe in der Rechten vor und hinter den Griff ragt; äußerste Punkte von Rumpf, Kopf und Beinen je Knochen; Mitte des Saums je Stoffbahn und des Umhangs.</summary>
        public V3 Train; public float Tip, Butt; public readonly List<(int Bone, V3 At)> Rind = new List<(int, V3)>(); public readonly V3[] Seam = new V3[8];
        public int Count => Joint.Count;
        public int Add(float x, float y, float z) { Joint.Add(new V3(x, y, z)); return Joint.Count - 1; }

        /// <summary>Vermisst eine fertige Figur, siehe Tip, Rind und Seam. Was vom Leib absteht (Scheiden, Taschen, Federbüsche), zählt nicht mit.</summary>
        public void Measure(MeshData m)
        {
            var seam = new V3[8]; var many = new int[8]; for (int i = 0; i < 8; i++) Seam[i] = new V3(Hinge[i % 4 + 4].X * 1.25f, Hem, Hinge[i % 4 + 4].Z * 1.3f);
            for (int body = 0; body < 2; body++)
            {
                int o = body == 0 ? Man : Mate; if (o < 0) continue; int skirt = body == 0 ? Skirt : MateSkirt; float hem = body == 0 ? Hem : MateHem; var far = new float[Bones.Man * 14]; var at = new V3[far.Length]; Array.Fill(far, -9);
                for (int i = 0; i < m.Pos.Count; i++)
                {
                    var (a, b, w) = m.Skin[i]; int bone = w > .5f ? b : a, k = bone - o; var p = m.Pos[i]; if (skirt >= 0 && bone >= skirt + 4 && bone < skirt + 8 && p.Y < hem + .02f) { int n = body * 4 + bone - skirt - 4; seam[n] += p; many[n]++; }
                    if (k < 0 || k >= Bones.Man) continue; var q = p - Joint[bone]; if (body == 0 && a == b && k == Bones.HandR) { Tip = MathF.Max(Tip, p.Z - Bones.Grip.Z); Butt = MathF.Max(Butt, Bones.Grip.Z - p.Z); } else if (body == 0 && a == b && k == Bones.Extra) { Tip = MathF.Max(Tip, q.Z); Butt = MathF.Max(Butt, -q.Z); }
                    float wide = MathF.Abs(q.X), deep = MathF.Abs(q.Z); bool mine = k == Bones.Hips ? wide < .13f && deep < .12f && q.Y > -.08f && q.Y < .14f : k == Bones.Chest ? wide < .16f && deep < .13f : k == Bones.Head ? wide < .10f && deep < .12f && q.Y < .2f : k >= Bones.LegR && k <= Bones.FootL && wide < .08f && deep < ((k - Bones.LegR) % 3 == 2 ? .14f : .08f); if (!mine) continue;
                    for (int d = 0; d < 14; d++) { float l = d < 6 ? (d % 2 == 0 ? 1 : -1) * (d < 2 ? p.X : d < 4 ? p.Y : p.Z) : .57735f * ((d & 1) == 0 ? p.X : -p.X) + .57735f * ((d - 6 & 2) == 0 ? p.Y : -p.Y) + .57735f * ((d - 6 & 4) == 0 ? p.Z : -p.Z); int n = k * 14 + d; if (l > far[n] || far[n] == -9) { far[n] = l; at[n] = p; } }
                }
                for (int n = 0; n < far.Length; n++) if (far[n] != -9 && !Rind.Contains((o + n / 14, at[n]))) Rind.Add((o + n / 14, at[n]));
            }
            if (Man >= 0) { int c = Man + Bones.Cape2; float low = Joint[c].Y - .2f; foreach (var (p, s) in Tail(m, c)) low = MathF.Min(low, p.Y); V3 sum = default; int n = 0; foreach (var (p, s) in Tail(m, c)) if (p.Y < low + .02f) { sum += p; n++; } Train = n > 0 ? sum * (1f / n) : new V3(0, low, Joint[c].Z); }
            for (int i = 0; i < 8; i++) if (many[i] > 0) Seam[i] = seam[i] * (1f / many[i]);
        }
        static IEnumerable<(V3, float)> Tail(MeshData m, int bone) { for (int i = 0; i < m.Pos.Count; i++) { var (a, b, w) = m.Skin[i]; if ((w > .5f ? b : a) == bone) yield return (m.Pos[i], w); } }
        /// <summary>Wendet Knochenlagen auf ein Netz an (Symbole, Standbilder).</summary>
        public static MeshData Pose(MeshData m, Xf[] skin)
        {
            var o = new MeshData();
            for (int i = 0; i < m.Pos.Count; i++)
            {
                var (a, b, w) = m.Skin[i]; V3 p = V3.Mix(skin[a].At(m.Pos[i]), skin[b].At(m.Pos[i]), w), n = V3.Mix(skin[a].Dir(m.Nor[i]), skin[b].Dir(m.Nor[i]), w).Normalized();
                o.Pos.Add(p); o.Nor.Add(n); o.Col.Add(m.Col[i]); o.Uv.Add(m.Uv[i]); o.Skin.Add((0, 0, 0));
            }
            return o;
        }
    }
}
