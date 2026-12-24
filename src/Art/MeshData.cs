using System;
using System.Collections.Generic;

namespace Grenzmark.Art
{
    public struct V3
    {
        public float X, Y, Z;
        public V3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static V3 operator +(V3 a, V3 b) => new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static V3 operator *(V3 a, float f) => new V3(a.X * f, a.Y * f, a.Z * f);
        public static float Dot(V3 a, V3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public static V3 Cross(V3 a, V3 b) => new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public V3 Normalized() { float l = MathF.Sqrt(Dot(this, this)); return l < 1e-9f ? new V3(0, 1, 0) : this * (1 / l); }
    }

    public struct Rgb
    {
        public float R, G, B;
        public Rgb(float r, float g, float b) { R = r; G = g; B = b; }
        public Rgb(int hex) { R = (hex >> 16 & 255) / 255f; G = (hex >> 8 & 255) / 255f; B = (hex & 255) / 255f; }
        public static Rgb operator *(Rgb c, float f) => new Rgb(Math.Min(1, c.R * f), Math.Min(1, c.G * f), Math.Min(1, c.B * f));
        public static Rgb Mix(Rgb a, Rgb b, float t) => new Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
    }

    /// <summary>Flach schattiertes Dreiecksnetz mit Farben je Ecke; alle Modelle des Spiels entstehen hieraus.</summary>
    public sealed class MeshData
    {
        public readonly List<V3> Pos = new List<V3>(), Nor = new List<V3>();
        public readonly List<Rgb> Col = new List<Rgb>();

        // Aktuelle Lage: erst um X kippen, dann um Y drehen, dann verschieben
        V3 origin; float yaw, tilt;
        public MeshData At(float x, float y, float z, float yawDeg = 0, float tiltDeg = 0)
        { origin = new V3(x, y, z); yaw = yawDeg * MathF.PI / 180; tilt = tiltDeg * MathF.PI / 180; return this; }
        V3 T(V3 p)
        {
            float c = MathF.Cos(tilt), s = MathF.Sin(tilt);
            p = new V3(p.X, p.Y * c - p.Z * s, p.Y * s + p.Z * c);
            c = MathF.Cos(yaw); s = MathF.Sin(yaw);
            return new V3(p.X * c + p.Z * s, p.Y, -p.X * s + p.Z * c) + origin;
        }

        /// <summary>Dreieck, dessen Vorderseite von 'inside' wegzeigt (Unity: im Uhrzeigersinn).</summary>
        void Tri(V3 a, V3 b, V3 c, V3 inside, Rgb col)
        {
            a = T(a); b = T(b); c = T(c); inside = T(inside);
            var n = V3.Cross(b - a, c - a);
            if (V3.Dot(n, a - inside) < 0) { var t = b; b = c; c = t; n = n * -1; }
            Raw(a, b, c, n.Normalized(), col, col, col);
        }
        public void Raw(V3 a, V3 b, V3 c, V3 n, Rgb ca, Rgb cb, Rgb cc)
        {
            Pos.Add(a); Pos.Add(b); Pos.Add(c); Nor.Add(n); Nor.Add(n); Nor.Add(n); Col.Add(ca); Col.Add(cb); Col.Add(cc);
        }
        void Quad(V3 a, V3 b, V3 c, V3 d, V3 inside, Rgb col) { Tri(a, b, c, inside, col); Tri(a, c, d, inside, col); }

        /// <summary>Quader, Ursprung mittig auf der Unterseite; top verjüngt die Oberseite.</summary>
        public MeshData Box(float w, float h, float d, Rgb c, float top = 1)
        {
            float x = w / 2, z = d / 2, tx = x * top, tz = z * top;
            V3 a = new V3(-x, 0, -z), b = new V3(x, 0, -z), e = new V3(x, 0, z), f = new V3(-x, 0, z);
            V3 A = new V3(-tx, h, -tz), B = new V3(tx, h, -tz), E = new V3(tx, h, tz), F = new V3(-tx, h, tz), m = new V3(0, h / 2, 0);
            Quad(a, b, B, A, m, c); Quad(b, e, E, B, m, c); Quad(e, f, F, E, m, c); Quad(f, a, A, F, m, c); Quad(A, B, E, F, m, c * 1.06f); Quad(a, b, e, f, m, c * 0.7f);
            return this;
        }
        /// <summary>Satteldach, First entlang Z.</summary>
        public MeshData Gable(float w, float h, float d, Rgb c, Rgb gable, float ridge = 1)
        {
            float x = w / 2, z = d / 2, r = z * ridge;
            V3 a = new V3(-x, 0, -z), b = new V3(x, 0, -z), e = new V3(x, 0, z), f = new V3(-x, 0, z), R = new V3(0, h, -r), S = new V3(0, h, r), m = new V3(0, h * .3f, 0);
            Quad(a, R, S, f, m, c); Quad(b, R, S, e, m, c * 0.93f); Tri(a, b, R, m, gable); Tri(f, e, S, m, gable); Quad(a, b, e, f, m, c * .6f);
            return this;
        }
        /// <summary>Kegelstumpf mit n Seiten.</summary>
        public MeshData Cone(float r0, float r1, float h, int n, Rgb c)
        {
            var m = new V3(0, h / 2, 0); V3 lo = new V3(0, 0, 0), hi = new V3(0, h, 0);
            for (int i = 0; i < n; i++)
            {
                float a = MathF.PI * 2 * (i + .5f) / n, b = MathF.PI * 2 * (i + 1.5f) / n;
                V3 p = new V3(MathF.Cos(a), 0, MathF.Sin(a)), q = new V3(MathF.Cos(b), 0, MathF.Sin(b));
                V3 p0 = p * r0, q0 = q * r0, p1 = p * r1 + hi, q1 = q * r1 + hi;
                Rgb s = c * (i % 2 == 0 ? 1 : .95f);
                if (r0 > 0) { Tri(p0, q0, r1 > 0 ? q1 : hi, m, s); Tri(p0, q0, lo, m, c * .6f); }
                if (r1 > 0) { Tri(p0, q1, p1, m, s); Tri(p1, q1, hi, m, c * 1.06f); }
            }
            return this;
        }
        /// <summary>Unregelmäßiger Klumpen für Laub, Felsen und Köpfe.</summary>
        public MeshData Blob(float rx, float ry, float rz, Rgb c, int seed = 0, float rough = 0)
        {
            const int rings = 4, seg = 7;
            V3 P(int i, int j)
            {
                j %= seg;
                float v = MathF.PI * i / rings, u = MathF.PI * 2 * (j + (i % 2) * .5f) / seg;
                float k = 1 + (i == 0 || i == rings ? 0 : rough * (Hash(seed, i * 31 + j) - .5f) * 2);
                return new V3(MathF.Sin(v) * MathF.Cos(u) * rx * k, MathF.Cos(v) * ry * k, MathF.Sin(v) * MathF.Sin(u) * rz * k);
            }
            var o = new V3(0, 0, 0);
            for (int i = 0; i < rings; i++) for (int j = 0; j < seg; j++)
                {
                    Rgb s = c * (.92f + .16f * Hash(seed + 5, i * 13 + j));
                    bool even = i % 2 == 0;     // ungerade Ringe sind um eine halbe Teilung versetzt
                    if (i < rings - 1) Tri(even ? P(i, j + 1) : P(i, j), P(i + 1, j), P(i + 1, j + 1), o, s);
                    if (i > 0) Tri(P(i, j), P(i, j + 1), even ? P(i + 1, j) : P(i + 1, j + 1), o, s);
                }
            return this;
        }
        public static float Hash(int a, int b)
        {
            uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ h >> 13) * 1274126177; h ^= h >> 16;
            return (h & 0xffff) / 65535f;
        }
    }
}
