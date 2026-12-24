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
        public static V3 Cross(V3 a, V3 b) => new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        public static float Dot(V3 a, V3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        public float Length() => MathF.Sqrt(Dot(this, this));
        public V3 Normalized() { float l = Length(); return l < 1e-9f ? new V3(0, 1, 0) : this * (1 / l); }
        public static V3 Mix(V3 a, V3 b, float t) => a + (b - a) * t;
    }

    /// <summary>Oberfläche; bestimmt Textur und Glanz. Reihenfolge = Ebene in <see cref="Textures"/>.</summary>
    public enum Mat : byte { Plain, Thatch, Shingle, Tile, Planks, Masonry, Plaster, Cloth, Metal, Skin, Leather, Bark, Rock, Straw, Leaf, Needle, Glow, Fur, Flag, Grass, Dirt, Water, Silver }

    /// <summary>Farbe samt Oberfläche.</summary>
    public struct Rgb
    {
        public float R, G, B; public Mat M;
        public Rgb(float r, float g, float b, Mat m = Mat.Plain) { R = r; G = g; B = b; M = m; }
        public Rgb(int hex, Mat m = Mat.Plain) { R = (hex >> 16 & 255) / 255f; G = (hex >> 8 & 255) / 255f; B = (hex & 255) / 255f; M = m; }
        public Rgb As(Mat m) { M = m; return this; }
        public static Rgb operator *(Rgb c, float f) => new Rgb(Math.Min(1, c.R * f), Math.Min(1, c.G * f), Math.Min(1, c.B * f), c.M);
        public static Rgb Mix(Rgb a, Rgb b, float t) => new Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.M);
    }

    /// <summary>Dreiecksnetz mit Farbe, Oberfläche und Texturlage je Ecke; alle Modelle des Spiels entstehen hieraus.</summary>
    public sealed class MeshData
    {
        public readonly List<V3> Pos = new List<V3>(), Nor = new List<V3>();
        public readonly List<Rgb> Col = new List<Rgb>();
        /// <summary>Texturlage; NaN = aus der Fläche ableiten (u waagerecht, v abwärts).</summary>
        public readonly List<(float u, float v)> Uv = new List<(float, float)>();
        static readonly (float, float) Auto = (float.NaN, float.NaN);

        // Aktuelle Lage: erst um X kippen, dann um Y drehen, dann verschieben; danach die äußere Gruppe
        V3 origin, gOrigin; float yaw, tilt, gYaw;
        public MeshData At(float x, float y, float z, float yawDeg = 0, float tiltDeg = 0)
        { origin = new V3(x, y, z); yaw = yawDeg * MathF.PI / 180; tilt = tiltDeg * MathF.PI / 180; return this; }
        /// <summary>Verschiebt und dreht alles Folgende als Gruppe.</summary>
        public MeshData Group(float x = 0, float y = 0, float z = 0, float yawDeg = 0) { gOrigin = new V3(x, y, z); gYaw = yawDeg * MathF.PI / 180; return At(0, 0, 0); }
        static V3 RotY(V3 p, float a) { if (a == 0) return p; float c = MathF.Cos(a), s = MathF.Sin(a); return new V3(p.X * c + p.Z * s, p.Y, -p.X * s + p.Z * c); }
        V3 Dir(V3 p)
        {
            if (tilt != 0) { float c = MathF.Cos(tilt), s = MathF.Sin(tilt); p = new V3(p.X, p.Y * c - p.Z * s, p.Y * s + p.Z * c); }
            return RotY(RotY(p, yaw), gYaw);
        }
        V3 T(V3 p) => Dir(p) + RotY(origin, gYaw) + gOrigin;

        /// <summary>Dreieck, dessen Vorderseite von 'inside' wegzeigt (im Uhrzeigersinn, linkshändig).</summary>
        void Tri(V3 a, V3 b, V3 c, V3 inside, Rgb col) => Tri(a, b, c, inside, col, Auto, Auto, Auto);
        void Tri(V3 a, V3 b, V3 c, V3 inside, Rgb col, (float, float) ua, (float, float) ub, (float, float) uc, V3? na = null, V3? nb = null, V3? nc = null)
        {
            a = T(a); b = T(b); c = T(c); inside = T(inside);
            var n = V3.Cross(b - a, c - a); if (V3.Dot(n, n) < 1e-14f) return;
            bool flip = V3.Dot(n, a - inside) < 0; n = (flip ? n * -1 : n).Normalized();
            V3 A = na.HasValue ? Dir(na.Value).Normalized() : n, B = nb.HasValue ? Dir(nb.Value).Normalized() : n, C = nc.HasValue ? Dir(nc.Value).Normalized() : n;
            if (flip) { Put(a, A, col, ua); Put(c, C, col, uc); Put(b, B, col, ub); } else { Put(a, A, col, ua); Put(b, B, col, ub); Put(c, C, col, uc); }
        }
        void Put(V3 p, V3 n, Rgb c, (float, float) uv) { Pos.Add(p); Nor.Add(n); Col.Add(c); Uv.Add(uv); }
        public void Raw(V3 a, V3 b, V3 c, V3 n, Rgb ca, Rgb cb, Rgb cc) { Put(a, n, ca, Auto); Put(b, n, cb, Auto); Put(c, n, cc, Auto); }
        void Quad(V3 a, V3 b, V3 c, V3 d, V3 inside, Rgb col) { Tri(a, b, c, inside, col); Tri(a, c, d, inside, col); }
        /// <summary>Fügt ein anderes Netz verschoben an.</summary>
        public void Add(MeshData o, V3 by) { for (int i = 0; i < o.Pos.Count; i++) Put(o.Pos[i] + by, o.Nor[i], o.Col[i], o.Uv[i]); }

        /// <summary>Quader, Ursprung mittig auf der Unterseite; top verjüngt die Oberseite.</summary>
        public MeshData Box(float w, float h, float d, Rgb c, float top = 1)
        {
            float x = w / 2, z = d / 2, tx = x * top, tz = z * top;
            V3 a = new V3(-x, 0, -z), b = new V3(x, 0, -z), e = new V3(x, 0, z), f = new V3(-x, 0, z);
            V3 A = new V3(-tx, h, -tz), B = new V3(tx, h, -tz), E = new V3(tx, h, tz), F = new V3(-tx, h, tz), m = new V3(0, h / 2, 0);
            Quad(a, b, B, A, m, c); Quad(b, e, E, B, m, c); Quad(e, f, F, E, m, c); Quad(f, a, A, F, m, c); Quad(A, B, E, F, m, c * 1.05f); Quad(a, b, e, f, m, c * .7f);
            return this;
        }
        /// <summary>Unregelmäßiger, abgekanteter Block (Mauerstein, Feldstein), Ursprung mittig unten.</summary>
        public MeshData Block(float w, float h, float d, Rgb c, int seed, float rough = .12f)
        {
            var p = new V3[2, 4]; var q = new V3[4]; float bevel = MathF.Min(w, MathF.Min(h, d)) * .22f;
            float J(int k) => 1 + (Hash(seed, k) - .5f) * rough * 2;
            for (int i = 0; i < 4; i++)
            {
                float sx = i == 0 || i == 3 ? -1 : 1, sz = i < 2 ? -1 : 1, x = sx * w / 2 * J(i), z = sz * d / 2 * J(i + 4);
                p[0, i] = new V3(x, 0, z); p[1, i] = new V3(x, h - bevel, z); q[i] = new V3(x - sx * bevel, h * (1 + (J(i + 8) - 1) * .5f), z - sz * bevel);
            }
            var m = new V3(0, h / 2, 0); c *= .92f + .16f * Hash(seed, 20);
            for (int i = 0; i < 4; i++) { int j = (i + 1) % 4; Quad(p[0, i], p[0, j], p[1, j], p[1, i], m, c); Quad(p[1, i], p[1, j], q[j], q[i], m, c * 1.08f); }
            Quad(q[0], q[1], q[2], q[3], m, c * 1.04f);
            return this;
        }
        /// <summary>Balken von p nach q mit Querschnitt w × t; Maserung läuft längs.</summary>
        public MeshData Beam(V3 p, V3 q, float w, float t, Rgb c)
        {
            var ax = q - p; float len = ax.Length(); if (len < 1e-5f) return this; ax = ax * (1 / len);
            var side = MathF.Abs(ax.Y) > .95f ? new V3(1, 0, 0) : V3.Cross(new V3(0, 1, 0), ax).Normalized(); var up = V3.Cross(ax, side).Normalized();
            V3 s = side * (w / 2), u = up * (t / 2), m = (p + q) * .5f; var k = new[] { u * -1 - s, u * -1 + s, u + s, u - s }; float v = 0;
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4; float dv = (k[j] - k[i]).Length();
                Tri(p + k[i], p + k[j], q + k[j], m, c, (0, v), (0, v + dv), (len, v + dv)); Tri(p + k[i], q + k[j], q + k[i], m, c, (0, v), (len, v + dv), (len, v)); v += dv;
            }
            Quad(p + k[0], p + k[1], p + k[2], p + k[3], m, c * .9f); Quad(q + k[0], q + k[1], q + k[2], q + k[3], m, c * .9f);
            return this;
        }
        /// <summary>Platte aus vier Ecken, nach außen (weg von inside) um t verdickt.</summary>
        public MeshData Slab(V3 a, V3 b, V3 c, V3 d, float t, V3 inside, Rgb top, Rgb edge)
        {
            var n = V3.Cross(b - a, c - a).Normalized(); if (V3.Dot(n, a - inside) < 0) n = n * -1; n = n * t;
            V3 A = a + n, B = b + n, C = c + n, D = d + n, m = (a + b + c + d + A + B + C + D) * .125f;
            Quad(A, B, C, D, m, top); Quad(a, b, c, d, m, edge * .7f); Quad(a, b, B, A, m, edge); Quad(b, c, C, B, m, edge); Quad(c, d, D, C, m, edge); Quad(d, a, A, D, m, edge);
            return this;
        }
        /// <summary>Dreieckige Wand (Giebel) in der Ebene z, beidseitig sichtbar.</summary>
        public MeshData Triangle(V3 a, V3 b, V3 c, V3 inside, Rgb col) { Tri(a, b, c, inside, col); return this; }

        /// <summary>Drehkörper aus Radien und Höhen, rundum weich schattiert; sx/sz stauchen zur Ellipse.</summary>
        public MeshData Lathe(int n, Rgb c, float sx, float sz, params (float r, float y)[] prof)
        {
            float peri = 0;
            for (int k = 0; k + 1 < prof.Length; k++)
            {
                var (r0, y0) = prof[k]; var (r1, y1) = prof[k + 1]; float seg = MathF.Sqrt((r1 - r0) * (r1 - r0) + (y1 - y0) * (y1 - y0)); if (seg < 1e-6f) continue;
                // Knicke über 50° bleiben hart, flachere werden geglättet
                (float x, float y) N(int i) { var (a, b) = prof[i]; var (d, e) = prof[i + 1]; float l = MathF.Max(1e-6f, MathF.Sqrt((d - a) * (d - a) + (e - b) * (e - b))); return ((e - b) / l, (a - d) / l); }
                var me = N(k); var lo = me; var hi = me;
                if (k > 0) { var o = N(k - 1); if (o.x * me.x + o.y * me.y > .64f) lo = ((o.x + me.x) / 2, (o.y + me.y) / 2); }
                if (k + 2 < prof.Length) { var o = N(k + 1); if (o.x * me.x + o.y * me.y > .64f) hi = ((o.x + me.x) / 2, (o.y + me.y) / 2); }
                float u = MathF.Max(.05f, MathF.Max(r0, r1)) * MathF.PI * 2;
                for (int i = 0; i < n; i++)
                {
                    float a = MathF.PI * 2 * i / n, b = MathF.PI * 2 * (i + 1) / n, ca = MathF.Cos(a), sa = MathF.Sin(a), cb = MathF.Cos(b), sb = MathF.Sin(b);
                    V3 P(float r, float y, float co, float si) => new V3(r * co * sx, y, r * si * sz); V3 Q((float x, float y) m, float co, float si) => new V3(m.x * co / sx, m.y, m.x * si / sz);
                    V3 p = P(r0, y0, ca, sa), q = P(r0, y0, cb, sb), s = P(r1, y1, cb, sb), t = P(r1, y1, ca, sa); var face = new V3(me.x * (ca + cb) / 2, me.y, me.x * (sa + sb) / 2); var ins = (p + s) * .5f - face;
                    float ua = u * i / n, ub = u * (i + 1) / n, va = -peri, vb = -peri - seg;
                    if (r0 > 1e-5f) Tri(p, q, s, ins, c, (ua, va), (ub, va), (ub, vb), Q(lo, ca, sa), Q(lo, cb, sb), Q(hi, cb, sb));
                    if (r1 > 1e-5f) Tri(p, s, t, ins, c, (ua, va), (ub, vb), (ua, vb), Q(lo, ca, sa), Q(hi, cb, sb), Q(hi, ca, sa));
                }
                peri += seg;
            }
            return this;
        }
        /// <summary>Kegelstumpf mit Deckeln.</summary>
        public MeshData Cone(float r0, float r1, float h, int n, Rgb c) => Lathe(n, c, 1, 1, (0, 0), (r0, 0), (r1, h), (0, h));
        /// <summary>Runder, sich verjüngender Arm/Ast/Stab zwischen zwei Punkten.</summary>
        public MeshData Limb(V3 p, V3 q, float r0, float r1, Rgb c, int n = 7)
        {
            var ax = q - p; float len = ax.Length(); if (len < 1e-5f) return this; ax = ax * (1 / len);
            var s = MathF.Abs(ax.Y) > .95f ? new V3(1, 0, 0) : V3.Cross(new V3(0, 1, 0), ax).Normalized(); var t = V3.Cross(ax, s).Normalized(); float per = MathF.PI * 2 * MathF.Max(r0, r1);
            for (int i = 0; i < n; i++)
            {
                float a = MathF.PI * 2 * i / n, b = MathF.PI * 2 * (i + 1) / n; V3 na = s * MathF.Cos(a) + t * MathF.Sin(a), nb = s * MathF.Cos(b) + t * MathF.Sin(b), m = (p + q) * .5f;
                float va = per * i / n, vb = per * (i + 1) / n;
                Tri(p + na * r0, p + nb * r0, q + nb * r1, m, c, (0, va), (0, vb), (len, vb), na, nb, nb); Tri(p + na * r0, q + nb * r1, q + na * r1, m, c, (0, va), (len, vb), (len, va), na, nb, na);
                // Gerundete Enden
                Tri(p + na * r0, p + nb * r0, p - ax * (r0 * .5f), m, c, (0, va), (0, vb), (.03f, va), na, nb, ax * -1); Tri(q + na * r1, q + nb * r1, q + ax * (r1 * .5f), m, c, (len, va), (len, vb), (len + .03f, va), na, nb, ax);
            }
            return this;
        }
        /// <summary>Gerundeter Körper für Köpfe, Laub und Felsen; rough &gt; 0 verbeult ihn, hart = kantig.</summary>
        public MeshData Blob(float rx, float ry, float rz, Rgb c, int seed = 0, float rough = 0, int seg = 10, bool hard = false)
        {
            int rings = Math.Max(4, seg * 6 / 10);
            float K(int i, int j) => i == 0 || i == rings ? 1 : 1 + rough * (Hash(seed, i * 31 + j % seg) - .5f) * 2;
            V3 P(int i, int j) { float v = MathF.PI * i / rings, u = MathF.PI * 2 * j / seg, k = K(i, j); return new V3(MathF.Sin(v) * MathF.Cos(u) * rx * k, MathF.Cos(v) * ry * k, MathF.Sin(v) * MathF.Sin(u) * rz * k); }
            V3 N(V3 p) => new V3(p.X / (rx * rx), p.Y / (ry * ry), p.Z / (rz * rz));
            (float, float) U(int i, int j) => (MathF.PI * 2 * rx * j / seg, MathF.PI * ry * i / rings);
            var o = new V3(0, 0, 0);
            for (int i = 0; i < rings; i++) for (int j = 0; j < seg; j++)
                {
                    V3 a = P(i, j), b = P(i, j + 1), d = P(i + 1, j + 1), e = P(i + 1, j); Rgb s = hard ? c * (.9f + .2f * Hash(seed + 5, i * 13 + j)) : c;
                    if (hard) { if (i > 0) Tri(a, b, d, o, s); if (i < rings - 1) Tri(a, d, e, o, s); }
                    else { if (i > 0) Tri(a, b, d, o, s, U(i, j), U(i, j + 1), U(i + 1, j + 1), N(a), N(b), N(d)); if (i < rings - 1) Tri(a, d, e, o, s, U(i, j), U(i + 1, j + 1), U(i + 1, j), N(a), N(d), N(e)); }
                }
            return this;
        }
        /// <summary>Laubkarte: beidseitiges Viereck mit durchbrochener Textur. n bestimmt das Licht (weiche Kronen).</summary>
        public MeshData Card(V3 center, V3 right, V3 up, V3 n, Rgb c)
        {
            V3 a = center - right - up, b = center - right + up, d = center + right + up, e = center + right - up; var f = V3.Cross(right, up).Normalized() * .01f;
            foreach (int s in new[] { 1, -1 }) { var ins = center + f * s; Tri(a, b, d, ins, c, (0, 1), (0, 0), (1, 0), n, n, n); Tri(a, d, e, ins, c, (0, 1), (1, 0), (1, 1), n, n, n); }
            return this;
        }
        /// <summary>Tuch, das im Wind weht: Aufhängung bei u = 0, Länge entlang +X (oder abwärts, wenn hängend).</summary>
        public MeshData FlagCloth(V3 at, float len, float h, Rgb c, Rgb stripe, bool hanging = false)
        {
            const int n = 7; c = c.As(Mat.Flag); stripe = stripe.As(Mat.Flag);
            for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++)
                {
                    float a = i / (float)n, b = (i + 1) / (float)n, lo = k == 0 ? 0 : k == 1 ? .38f : .62f, hi = k == 0 ? .38f : k == 1 ? .62f : 1; var col = k == 1 ? stripe : c;
                    V3 P(float u, float v)
                    {
                        if (hanging) { float tip = MathF.Max(0, u - .8f) * 1.6f * (1 - MathF.Abs(v - .5f) * 2) * -1; return at + new V3((v - .5f) * h, -(u + tip * .3f) * len, 0); }
                        return at + new V3(u * len, (v - .5f) * h * (1 - .35f * u), 0);
                    }
                    foreach (int s in new[] { 1, -1 })
                    {
                        V3 p = P(a, lo), q = P(a, hi), r = P(b, hi), t = P(b, lo), ins = (p + r) * .5f + new V3(0, 0, -.01f * s);
                        Tri(p, q, r, ins, col, (a, lo), (a, hi), (b, hi)); Tri(p, r, t, ins, col, (a, lo), (b, hi), (b, lo));
                    }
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
