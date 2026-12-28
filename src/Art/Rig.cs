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
        public int Count => Joint.Count;
        public int Add(float x, float y, float z) { Joint.Add(new V3(x, y, z)); return Joint.Count - 1; }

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
