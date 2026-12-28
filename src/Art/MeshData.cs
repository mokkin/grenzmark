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
        public V3 Normalized() { float l = Length(); return !(l > 1e-9f) ? new V3(0, 1, 0) : this * (1 / l); }
        public static V3 Mix(V3 a, V3 b, float t) => a + (b - a) * t;
    }

    /// <summary>Oberfläche; bestimmt Textur und Glanz. Reihenfolge wie die Felder in common.gdshaderinc, höchstens 63.</summary>
    public enum Mat : byte { Plain, Thatch, Shingle, Tile, Planks, Masonry, Plaster, Cloth, Metal, Skin, Leather, Bark, Rock, Straw, Leaf, Pane, Glow, Fur, Flag, Grass, Dirt, Water, Silver, Hewn, Timber, Wool, Mail, Hair, Wicker, Quilt, Pine, Birch, Fleece, Oak, Beech, BirchLeaf, Maple, Spruce, PineLeaf, Shrub, Blades, Herb, Boulder, Crop, Shake, Clay, Felt }

    /// <summary>Farbe samt Oberfläche.</summary>
    public struct Rgb
    {
        public float R, G, B; public Mat M;
        /// <summary>Anteil der Spielerfarbe statt fester Farbe: erst die Grafikkarte färbt ein, so genügt ein Netz für alle Spieler. 1 = <see cref="Full"/>.</summary>
        public bool Team; public const float Full = .75f;
        public Rgb(float r, float g, float b, Mat m = Mat.Plain) { R = r; G = g; B = b; M = m; Team = false; }
        public Rgb(int hex, Mat m = Mat.Plain) { R = (hex >> 16 & 255) / 255f; G = (hex >> 8 & 255) / 255f; B = (hex & 255) / 255f; M = m; Team = false;
            // Naturstoffe: weniger bunt und dunkler, als man sie mischt; (Entsättigung, Helligkeit)
            var (mute, dim) = m switch
            {
                Mat.Leaf or Mat.Grass => (.24f, .70f), Mat.Thatch or Mat.Straw => (.42f, .74f), Mat.Tile or Mat.Shingle => (.34f, .84f), Mat.Masonry or Mat.Rock => (.15f, .74f), Mat.Plaster or Mat.Hewn => (.22f, .84f),
                Mat.Planks or Mat.Timber or Mat.Bark or Mat.Pine or Mat.Birch or Mat.Wicker => (.2f, .88f), Mat.Fur or Mat.Fleece or Mat.Hair or Mat.Leather => (.18f, .92f), Mat.Cloth or Mat.Wool or Mat.Quilt => (.12f, .92f), Mat.Metal or Mat.Mail => (.2f, .94f), _ => (0f, 1f)
            };
            float l = .3f * R + .55f * G + .15f * B; R = (R + (l - R) * mute) * dim; G = (G + (l - G) * mute) * dim; B = (B + (l - B) * mute) * dim;
        }
        public readonly Rgb As(Mat m) { var c = this; c.M = m; return c; }
        public static Rgb operator *(Rgb c, float f) => new Rgb(Math.Min(1, c.R * f), Math.Min(1, c.G * f), Math.Min(1, c.B * f), c.M) { Team = c.Team };
        public static Rgb Mix(Rgb a, Rgb b, float t) => new Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.M) { Team = a.Team && b.Team };
        /// <summary>Setzt die Spielerfarbe ein.</summary>
        public Rgb Dyed(Rgb by) => Team ? new Rgb(Math.Min(1, by.R * R / Full), Math.Min(1, by.G * G / Full), Math.Min(1, by.B * B / Full), M) : this;
    }

    /// <summary>
    /// Bildlage einer Ecke: u und v für den Stoff (NaN = aus der Fläche ableiten); f und g für die Faltenkarte, f = Stofflage + Lage darin (0 = keine).
    /// Fit: Die Ecke stammt aus der Kleiderkammer und hat schon Menschenmaß.
    /// </summary>
    public readonly struct Lay
    {
        public readonly float u, v, f, g; public readonly bool Fit;
        public Lay(float u, float v, float f = 0, float g = 0, bool fit = false) { this.u = u; this.v = v; this.f = f; this.g = g; Fit = fit; }
        public static implicit operator Lay((float u, float v) p) => new Lay(p.u, p.v);
    }

    /// <summary>Dreiecksnetz mit Farbe, Oberfläche und Texturlage je Ecke; alle Modelle des Spiels entstehen hieraus.</summary>
    public sealed class MeshData
    {
        public readonly List<V3> Pos = new List<V3>(), Nor = new List<V3>();
        public readonly List<Rgb> Col = new List<Rgb>();
        /// <summary>Texturlage; NaN = aus der Fläche ableiten (u waagerecht, v abwärts).</summary>
        public readonly List<Lay> Uv = new List<Lay>();
        static readonly Lay Auto = new Lay(float.NaN, float.NaN);
        /// <summary>Grobe Fassung für entfernte Figuren: weniger Segmente, winzige Teile entfallen.</summary>
        [ThreadStatic] public static bool Coarse;
        static int Seg(int n) => Coarse ? Math.Max(n < 5 ? 3 : 4, (n * 8 + 10) / 20) : n;
        /// <summary>Knochen je Ecke: zwei Knochen und der Anteil des zweiten (weiche Haut an Gelenken).</summary>
        public readonly List<(byte a, byte b, float w)> Skin = new List<(byte, byte, float)>();
        /// <summary>Knochen für alles Folgende; Weigh bestimmt ihn stattdessen nach der Lage der Ecke.</summary>
        public int Bone; public Func<V3, (int a, int b, float w)> Weigh;
        /// <summary>Eckenbereiche des Körpers selbst; an der Hand unterscheidet das Finger von Gehaltenem.</summary>
        public readonly List<(int from, int to)> Own = new List<(int, int)>();
        void Hold(V3 p) { if (Weigh == null) { Skin.Add(((byte)Bone, (byte)Bone, 0)); return; } var (a, b, w) = Weigh(p); Skin.Add(((byte)a, (byte)b, w < 0 ? 0 : w > 1 ? 1 : w)); }

        // Aktuelle Lage: erst um X kippen, dann um Y drehen, dann verschieben; danach die äußere Gruppe
        V3 origin, gOrigin; float yaw, tilt, gYaw, gSize = 1;
        /// <summary>Alles Folgende hat schon Menschenmaß und wird nicht mehr umgeformt (siehe Natural.cs).</summary>
        public bool Fitted;
        public MeshData At(float x, float y, float z, float yawDeg = 0, float tiltDeg = 0)
        { origin = new V3(x, y, z); yaw = yawDeg * MathF.PI / 180; tilt = tiltDeg * MathF.PI / 180; return this; }
        /// <summary>Flammen, die am Modell brennen: Fuß, Breite und Höhe. Sie gehören nicht zum Netz, sondern drehen sich als Karten zur Kamera.</summary>
        public readonly List<(V3 At, float W, float H)> Fires = new List<(V3, float, float)>();
        public MeshData Flame(float x, float y, float z, float w, float h) { Fires.Add((T(new V3(x, y, z)), w * gSize, h * gSize)); return this; }
        /// <summary>Verschiebt, dreht und vergrößert alles Folgende als Gruppe.</summary>
        public MeshData Group(float x = 0, float y = 0, float z = 0, float yawDeg = 0, float size = 1) { gOrigin = new V3(x, y, z); gYaw = yawDeg * MathF.PI / 180; gSize = size; return At(0, 0, 0); }
        static V3 RotY(V3 p, float a) { if (a == 0) return p; float c = MathF.Cos(a), s = MathF.Sin(a); return new V3(p.X * c + p.Z * s, p.Y, -p.X * s + p.Z * c); }
        V3 Dir(V3 p)
        {
            if (tilt != 0) { float c = MathF.Cos(tilt), s = MathF.Sin(tilt); p = new V3(p.X, p.Y * c - p.Z * s, p.Y * s + p.Z * c); }
            return RotY(RotY(p, yaw), gYaw);
        }
        V3 T(V3 p) => (Dir(p) + RotY(origin, gYaw)) * gSize + gOrigin;

        /// <summary>Dreieck, dessen Vorderseite von 'inside' wegzeigt (im Uhrzeigersinn, linkshändig).</summary>
        void Tri(V3 a, V3 b, V3 c, V3 inside, Rgb col) => Tri(a, b, c, inside, col, Auto, Auto, Auto);
        void Tri(V3 a, V3 b, V3 c, V3 inside, Rgb col, Lay ua, Lay ub, Lay uc, V3? na = null, V3? nb = null, V3? nc = null)
        {
            a = T(a); b = T(b); c = T(c); inside = T(inside);
            var n = V3.Cross(b - a, c - a); if (V3.Dot(n, n) < 1e-14f) return;
            bool flip = V3.Dot(n, a - inside) < 0; n = (flip ? n * -1 : n).Normalized();
            V3 A = na.HasValue ? Dir(na.Value).Normalized() : n, B = nb.HasValue ? Dir(nb.Value).Normalized() : n, C = nc.HasValue ? Dir(nc.Value).Normalized() : n;
            if (flip) { Put(a, A, col, ua); Put(c, C, col, uc); Put(b, B, col, ub); } else { Put(a, A, col, ua); Put(b, B, col, ub); Put(c, C, col, uc); }
        }
        void Put(V3 p, V3 n, Rgb c, Lay uv) { Pos.Add(p); Nor.Add(n); Col.Add(c); Uv.Add(Fitted ? new Lay(uv.u, uv.v, uv.f, uv.g, true) : uv); Hold(p); }
        /// <summary>Übernimmt eine fertige Ecke samt Knochen, etwa aus einer eingefrorenen Haltung.</summary>
        public void Set(V3 p, V3 n, Rgb c, Lay uv, int a, int b, float w) { Pos.Add(p); Nor.Add(n); Col.Add(c); Uv.Add(uv); Skin.Add(((byte)a, (byte)b, w)); }
        public void Raw(V3 a, V3 b, V3 c, V3 n, Rgb ca, Rgb cb, Rgb cc) { Put(a, n, ca, Auto); Put(b, n, cb, Auto); Put(c, n, cc, Auto); }
        /// <summary>Weich schattiertes Höhenfeld über nx × nz Feldern; f und c mit u, v von 0 bis 1 liefern Lage und Farbe.</summary>
        public MeshData Relief(int nx, int nz, Func<float, float, V3> f, Func<float, float, Rgb> c)
        {
            if (Coarse) { nx = (nx + 1) / 2; nz = (nz + 1) / 2; } const float e = .02f; V3 N(float u, float v) { var n = V3.Cross(f(u, v + e) - f(u, v - e), f(u + e, v) - f(u - e, v)); return (n.Y < 0 ? n * -1 : n).Normalized(); }
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { float u = i / (float)nx, v = j / (float)nz, u2 = (i + 1f) / nx, v2 = (j + 1f) / nz; void Corner(float a, float b) => Put(T(f(a, b)), Dir(N(a, b)), c(a, b), Auto); Corner(u, v); Corner(u, v2); Corner(u2, v2); Corner(u, v); Corner(u2, v2); Corner(u2, v); }
            return this;
        }
        /// <summary>Ebenes Stück einer Deckung (Schindel, Schiefer, Brett) mit eigener Lage der Maserung; die Ecken laufen reihum, lay verschiebt den Ausschnitt.</summary>
        public void Shake(V3[] p, (float u, float v)[] uv, V3 n, Rgb c, float lay)
        {
            bool turn = V3.Dot(V3.Cross(p[1] - p[0], p[2] - p[0]), n) < 0; void Corner(int i) => Put(T(p[i]), Dir(n), c, (uv[i].u + lay, uv[i].v + lay * 2.7f)); for (int i = 1; i + 1 < p.Length; i++) { Corner(0); if (turn) { Corner(i + 1); Corner(i); } else { Corner(i); Corner(i + 1); } }
        }
        /// <summary>Gewölbter Streifen a–b (unten) nach d–c (oben), auf der Seite von a mit der Normalen na, auf der von b mit nb.</summary>
        public void Shake(V3 a, V3 b, V3 c, V3 d, V3 na, V3 nb, Rgb col, (float u, float v) ua, (float u, float v) ub, (float u, float v) uc, (float u, float v) ud, float lay)
        {
            Lay L((float u, float v) q) => (q.u + lay, q.v + lay * 2.7f); bool turn = V3.Dot(V3.Cross(b - a, c - a), na + nb) < 0; void Three(V3 p, V3 q, V3 r, V3 np, V3 nq, V3 nr, Lay up, Lay uq, Lay ur) { Put(T(p), Dir(np), col, up); if (turn) { Put(T(r), Dir(nr), col, ur); Put(T(q), Dir(nq), col, uq); } else { Put(T(q), Dir(nq), col, uq); Put(T(r), Dir(nr), col, ur); } }
            Three(a, b, c, na, nb, nb, L(ua), L(ub), L(uc)); Three(a, c, d, na, nb, na, L(ua), L(uc), L(ud));
        }
        /// <summary>Fläche über einem Punktgitter: flache Übergänge werden weich schattiert, Kanten bleiben Kanten. facing zeigt grob nach außen, uv gibt die Lage der Oberfläche in Feldern, closed schließt die letzte Spalte an die erste an.</summary>
        public MeshData Mantle(V3[,] p, Func<int, int, Rgb> c, V3 facing, Func<int, int, (float, float)> uv, float crease = .72f, bool closed = false)
        {
            int a = p.GetLength(0) - 1, b = p.GetLength(1) - 1; var n = new V3[a, b]; var sum = new V3(0, 0, 0); for (int i = 0; i < a; i++) for (int j = 0; j < b; j++) { n[i, j] = V3.Cross(p[i + 1, j + 1] - p[i, j], p[i, j + 1] - p[i + 1, j]); sum += n[i, j]; }
            bool turn = V3.Dot(sum, facing) < 0; for (int i = 0; i < a; i++) for (int j = 0; j < b; j++) n[i, j] = V3.Dot(n[i, j], n[i, j]) < 1e-16f ? new V3(0, 0, 0) : n[i, j].Normalized() * (turn ? -1 : 1);
            for (int i = 0; i < a; i++) for (int j = 0; j < b; j++)
                {
                    var o = n[i, j]; if (V3.Dot(o, o) < .5f) continue;
                    void Corner(int r, int s) { var m = new V3(0, 0, 0); for (int x = r - 1; x <= r; x++) for (int e = s - 1; e <= s; e++) { int y = closed ? (e + b) % b : e; if (x >= 0 && y >= 0 && x < a && y < b && V3.Dot(n[x, y], o) > crease) m += n[x, y]; } Put(T(p[r, s]), Dir(m).Normalized(), c(r, s), uv(r, s)); }
                    if (turn) { Corner(i, j); Corner(i + 1, j + 1); Corner(i + 1, j); Corner(i, j); Corner(i, j + 1); Corner(i + 1, j + 1); } else { Corner(i, j); Corner(i + 1, j); Corner(i + 1, j + 1); Corner(i, j); Corner(i + 1, j + 1); Corner(i, j + 1); }
                }
            return this;
        }
        void Quad(V3 a, V3 b, V3 c, V3 d, V3 inside, Rgb col) { Tri(a, b, c, inside, col); Tri(a, c, d, inside, col); }
        /// <summary>Fügt ein anderes Netz verschoben an.</summary>
        public void Add(MeshData o, V3 by) { for (int i = 0; i < o.Pos.Count; i++) Put(o.Pos[i] + by, o.Nor[i], o.Col[i], o.Uv[i]); }
        /// <summary>Setzt ein fertiges Teil um yaw Grad gedreht an die Stelle at; Rundung und Lage der Oberfläche bleiben erhalten.</summary>
        public void Turn(MeshData o, V3 at, float yaw) { float a = yaw * MathF.PI / 180, k = MathF.Cos(a), s = MathF.Sin(a); V3 R(V3 p) => new V3(p.X * k + p.Z * s, p.Y, -p.X * s + p.Z * k); for (int i = 0; i < o.Pos.Count; i++) Put(T(R(o.Pos[i]) + at), Dir(R(o.Nor[i])).Normalized(), o.Col[i], o.Uv[i]); foreach (var f in o.Fires) Fires.Add((T(R(f.At) + at), f.W * gSize, f.H * gSize)); }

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
            if (c.M == Mat.Planks) c.M = Mat.Timber;   // Balken haben Maserung, aber keine Fugen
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

        /// <summary>Dreieck einer Geländefläche: Normale und Farbe je Ecke, die Oberfläche liegt von oben darauf.</summary>
        public MeshData Patch(V3 a, V3 b, V3 c, V3 na, V3 nb, V3 nc, Rgb ca, Rgb cb, Rgb cc) { void On(V3 p, V3 n, Rgb k) => Put(T(p), Dir(n).Normalized(), k, (p.X, p.Z)); On(a, na, ca); On(b, nb, cb); On(c, nc, cc); return this; }
        /// <summary>Glatte Hülle aus einer Fläche F(u, t), u und t von 0 bis 1, Farbe je Ecke; Vorderseite zeigt von der Mitte weg.</summary>
        public MeshData Hull(int nu, int nt, Func<float, float, V3> F, Func<float, float, Rgb> C)
        {
            nu = Coarse ? Math.Max(8, nu / 2) : nu; nt = Coarse ? Math.Max(6, nt / 2) : nt; var p = new V3[nu + 1, nt + 1]; var n = new V3[nu + 1, nt + 1]; var c = new Rgb[nu + 1, nt + 1]; V3 mid = new V3(0, 0, 0);
            for (int i = 0; i <= nu; i++) for (int j = 0; j <= nt; j++) { p[i, j] = F(i / (float)nu, j / (float)nt); c[i, j] = C(i / (float)nu, j / (float)nt); mid += p[i, j]; } mid *= 1f / ((nu + 1) * (nt + 1));
            const float e = .012f; for (int i = 0; i <= nu; i++) for (int j = 0; j <= nt; j++) { float u = i / (float)nu, t = Math.Clamp(j / (float)nt, .02f, .98f); var d = V3.Cross(F(u + e, t) - F(u - e, t), F(u, t + e) - F(u, t - e)); if (V3.Dot(d, F(u, t) - mid) < 0) d *= -1; n[i, j] = d.Normalized(); }
            for (int i = 0; i < nu; i++) for (int j = 0; j < nt; j++) { Face(i, j, i + 1, j, i + 1, j + 1); Face(i, j, i + 1, j + 1, i, j + 1); } return this;
            void Face(int a, int b, int x, int y, int r, int s)
            {
                V3 A = T(p[a, b]), B = T(p[x, y]), D = T(p[r, s]), g = V3.Cross(B - A, D - A); if (V3.Dot(g, g) < 1e-14f) return; V3 na = Dir(n[a, b]), nb = Dir(n[x, y]), nd = Dir(n[r, s]); (float, float) U(int i, int j) => (i / (float)nu, 1 - j / (float)nt);
                if (V3.Dot(g, na + nb + nd) < 0) { Put(A, na, c[a, b], U(a, b)); Put(D, nd, c[r, s], U(r, s)); Put(B, nb, c[x, y], U(x, y)); } else { Put(A, na, c[a, b], U(a, b)); Put(B, nb, c[x, y], U(x, y)); Put(D, nd, c[r, s], U(r, s)); }
            }
        }

        /// <summary>
        /// Einseitige, weich schattierte Fläche über einem Gitter: Planken, Decks. Sichtbar ist die Seite, nach der du × dv zeigt, mit back die andere;
        /// die Maserung läuft längs u.
        /// </summary>
        public MeshData Shell(int nu, int nv, Func<float, float, V3> f, Func<float, float, Rgb> c, bool back = false)
        {
            if (Coarse) { nu = Math.Max(3, nu / 2); nv = Math.Max(1, nv / 2); } const float e = .01f; var p = new V3[nu + 1, nv + 1]; var n = new V3[nu + 1, nv + 1]; var k = new Rgb[nu + 1, nv + 1]; var t = new (float u, float v)[nu + 1, nv + 1];
            for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++)
                {
                    float u = i / (float)nu, v = j / (float)nv, a = Math.Clamp(u, e, 1 - e), b = Math.Clamp(v, e, 1 - e); p[i, j] = f(u, v); k[i, j] = c(u, v); n[i, j] = V3.Cross(f(a + e, v) - f(a - e, v), f(a, b + e) - f(a, b - e)).Normalized() * (back ? -1 : 1);
                    t[i, j] = (i > 0 ? t[i - 1, j].u + (p[i, j] - p[i - 1, j]).Length() : 0, j > 0 ? t[i, j - 1].v + (p[i, j] - p[i, j - 1]).Length() : 0);
                }
            for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++) { Face(i, j, i + 1, j, i + 1, j + 1); Face(i, j, i + 1, j + 1, i, j + 1); } return this;
            void Face(int a, int b, int x, int y, int r, int s)
            {
                V3 A = T(p[a, b]), B = T(p[x, y]), D = T(p[r, s]), g = V3.Cross(B - A, D - A); if (V3.Dot(g, g) < 1e-14f) return; V3 na = Dir(n[a, b]), nb = Dir(n[x, y]), nd = Dir(n[r, s]);
                if (back) { Put(A, na, k[a, b], t[a, b]); Put(D, nd, k[r, s], t[r, s]); Put(B, nb, k[x, y], t[x, y]); } else { Put(A, na, k[a, b], t[a, b]); Put(B, nb, k[x, y], t[x, y]); Put(D, nd, k[r, s], t[r, s]); }
            }
        }
        /// <summary>Drehkörper aus Radien und Höhen, rundum weich schattiert; sx/sz stauchen zur Ellipse.</summary>
        public MeshData Lathe(int n, Rgb c, float sx, float sz, params (float r, float y)[] prof)
        {
            float peri = 0; n = Seg(n); if (Coarse) { float big = 0; foreach (var (r, y) in prof) big = MathF.Max(big, r); if (big < .03f) n = 3; }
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
        /// <summary>Drehkörper um eine beliebige Achse mit eigener Farbe je Ring: Tauwicklungen, gedrechselte Pfosten. s läuft längs, r ist der Halbmesser.</summary>
        public MeshData Spun(V3 at, V3 axis, int n, params (float s, float r, Rgb c)[] p)
        {
            n = Seg(n); axis = axis.Normalized(); var x = V3.Cross(MathF.Abs(axis.Y) > .9f ? new V3(0, 0, 1) : new V3(0, 1, 0), axis).Normalized(); var y = V3.Cross(axis, x);
            void Corner(int j, int e)
            {
                float a = MathF.PI * 2 * e / n; var o = x * MathF.Cos(a) + y * MathF.Sin(a); int lo = Math.Max(0, j - 1), hi = Math.Min(p.Length - 1, j + 1); float slope = (p[hi].r - p[lo].r) / MathF.Max(1e-4f, p[hi].s - p[lo].s); Put(T(at + axis * p[j].s + o * p[j].r), Dir((o - axis * Math.Clamp(slope, -4, 4)).Normalized()), p[j].c, (p[j].s, a * MathF.Max(p[0].r, .01f)));
            }
            for (int i = 0; i + 1 < p.Length; i++) for (int k = 0; k < n; k++) { if (p[i].r > 1e-5f) { Corner(i, k); Corner(i, k + 1); Corner(i + 1, k + 1); } if (p[i + 1].r > 1e-5f) { Corner(i, k); Corner(i + 1, k + 1); Corner(i + 1, k); } }
            return this;
        }
        /// <summary>Kegelstumpf mit Deckeln.</summary>
        public MeshData Cone(float r0, float r1, float h, int n, Rgb c) => Lathe(n, c, 1, 1, (0, 0), (r0, 0), (r1, h), (0, h));
        /// <summary>Runder, sich verjüngender Arm/Ast/Stab zwischen zwei Punkten.</summary>
        public MeshData Limb(V3 p, V3 q, float r0, float r1, Rgb c, int n = 7)
        {
            if (c.M == Mat.Planks) c.M = Mat.Timber;
            var ax = q - p; float len = ax.Length(); if (len < 1e-5f || Coarse && MathF.Max(r0, r1) < .0125f && len < .12f) return this; ax = ax * (1 / len); n = Seg(n);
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
        /// <summary>
        /// Schlauch durch beliebig viele elliptische Ringe (a quer, b in der Tiefe), längs und rundum weich schattiert: Arme, Beine, Hälse, Leiber.
        /// </summary>
        public MeshData Tube(Rgb c, int n, params (V3 p, float a, float b)[] r)
        {
            n = Seg(n); int m = r.Length; var pos = new V3[m, n + 1]; var nor = new V3[m, n + 1]; var len = new float[m]; float most = 0; for (int i = 1; i < m; i++) len[i] = len[i - 1] + (r[i].p - r[i - 1].p).Length(); foreach (var q in r) most = MathF.Max(most, MathF.Max(q.a, q.b));
            for (int i = 0; i < m; i++)
            {
                var t = ((i + 1 < m ? r[i + 1].p : r[i].p) - (i > 0 ? r[i - 1].p : r[i].p)).Normalized(); var s = new V3(1, 0, 0) - t * t.X; if (s.Length() < .3f) s = new V3(0, 0, 1) - t * t.Z; s = s.Normalized(); var u = V3.Cross(t, s);
                float d = MathF.Max(1e-5f, (i + 1 < m ? len[i + 1] : len[i]) - (i > 0 ? len[i - 1] : len[i])), sa = ((i + 1 < m ? r[i + 1].a : r[i].a) - (i > 0 ? r[i - 1].a : r[i].a)) / d, sb = ((i + 1 < m ? r[i + 1].b : r[i].b) - (i > 0 ? r[i - 1].b : r[i].b)) / d;
                for (int k = 0; k <= n; k++)
                {
                    float w = MathF.PI * 2 * k / n, co = MathF.Cos(w), si = MathF.Sin(w); pos[i, k] = r[i].p + s * (co * r[i].a) + u * (si * r[i].b);
                    nor[i, k] = (s * (co * MathF.Max(r[i].b, .001f)) + u * (si * MathF.Max(r[i].a, .001f))).Normalized() - t * Math.Clamp(sa * co * co + sb * si * si, -3, 3);
                }
            }
            float per = MathF.PI * 2 * most; var o = new V3(0, 0, 0);
            for (int i = 0; i + 1 < m; i++) for (int k = 0; k < n; k++)
                {
                    var mid = (r[i].p + r[i + 1].p) * .5f; float ua = per * k / n, ub = per * (k + 1) / n;
                    Tri(pos[i, k], pos[i, k + 1], pos[i + 1, k + 1], mid, c, (len[i], ua), (len[i], ub), (len[i + 1], ub), nor[i, k], nor[i, k + 1], nor[i + 1, k + 1]); Tri(pos[i, k], pos[i + 1, k + 1], pos[i + 1, k], mid, c, (len[i], ua), (len[i + 1], ub), (len[i + 1], ua), nor[i, k], nor[i + 1, k + 1], nor[i + 1, k]);
                }
            // Enden: flach schließen, Außenringe bestimmen die Rundung
            foreach (int e in new[] { 0, m - 1 }) { if (r[e].a < .002f) continue; var ax = (e == 0 ? r[0].p - r[1].p : r[m - 1].p - r[m - 2].p).Normalized(); for (int k = 0; k < n; k++) Tri(pos[e, k], pos[e, k + 1], r[e].p + ax * (MathF.Min(r[e].a, r[e].b) * .35f), r[e].p - ax, c, (0, 0), (.02f, 0), (.01f, .02f), nor[e, k], nor[e, k + 1], ax); }
            return this;
        }
        /// <summary>Dünnes, beidseitiges Tuch über einem Gitter; f(u, v) mit u, v von 0 bis 1 gibt die Lage.</summary>
        public MeshData Sheet(int nu, int nv, Func<float, float, V3> f, Rgb outer, Rgb inner)
        {
            if (Coarse) { nu = (nu + 1) / 2; nv = (nv + 1) / 2; }
            V3 At2(int i, int j) => f(i / (float)nu, j / (float)nv); V3 Nm(int i, int j) { float u = i / (float)nu, v = j / (float)nv; const float e = .01f; return V3.Cross(f(u + e, v) - f(u - e, v), f(u, v + e) - f(u, v - e)).Normalized(); }
            for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++)
                {
                    V3 a = At2(i, j), b = At2(i + 1, j), c = At2(i + 1, j + 1), d = At2(i, j + 1), na = Nm(i, j), nb = Nm(i + 1, j), nc = Nm(i + 1, j + 1), nd = Nm(i, j + 1); float w = (b - a).Length(), h = (d - a).Length();
                    foreach (int q in new[] { 1, -1 }) { var col = q == 1 ? outer : inner; var ins = (a + c) * .5f - na * (.05f * q); Tri(a, b, c, ins, col, (i * w, j * h), (i * w + w, j * h), (i * w + w, j * h + h), na * q, nb * q, nc * q); Tri(a, c, d, ins, col, (i * w, j * h), (i * w + w, j * h + h), (i * w, j * h + h), na * q, nc * q, nd * q); }
                }
            return this;
        }
        /// <summary>Gerundeter Körper für Köpfe, Laub und Felsen; rough &gt; 0 verbeult ihn, hart = kantig.</summary>
        public MeshData Blob(float rx, float ry, float rz, Rgb c, int seed = 0, float rough = 0, int seg = 10, bool hard = false)
        {
            if (Coarse) { if (MathF.Max(rx, MathF.Max(ry, rz)) < .021f) return this; seg = Seg(seg); }
            int rings = Math.Max(Coarse ? 3 : 4, seg * 6 / 10);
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
        /// <summary>Halm, Blatt oder Ähre: flaches, beidseitiges Band von a über m zur Spitze q, w0 und w1 sind die halben Breiten bei a und m. n bestimmt das Licht.</summary>
        public MeshData Blade(V3 a, V3 m, V3 q, V3 side, float w0, float w1, V3 n, Rgb c)
        {
            V3 a0 = a - side * w0, a1 = a + side * w0, m0 = m - side * w1, m1 = m + side * w1; var f = V3.Cross(side, q - a).Normalized() * .01f; float h = (m - a).Length(), l = h + (q - m).Length();
            foreach (int s in new[] { 1, -1 }) { var ins = m + f * s; Tri(a0, a1, m1, ins, c, (0, 0), (w0 * 2, 0), (w1 * 2, h), n, n, n); Tri(a0, m1, m0, ins, c, (0, 0), (w1 * 2, h), (0, h), n, n, n); Tri(m0, m1, q, ins, c, (0, h), (w1 * 2, h), (w1, l), n, n, n); }
            return this;
        }
        /// <summary>Laubkarte: beidseitiges Viereck mit durchbrochener Textur. n bestimmt das Licht (weiche Kronen).</summary>
        public MeshData Card(V3 center, V3 right, V3 up, V3 n, Rgb c)
        {
            V3 a = center - right - up, b = center - right + up, d = center + right + up, e = center + right - up; var f = V3.Cross(right, up).Normalized() * .01f;
            foreach (int s in new[] { 1, -1 }) { var ins = center + f * s; Tri(a, b, d, ins, c, (0, 1), (0, 0), (1, 0), n, n, n); Tri(a, d, e, ins, c, (0, 1), (1, 0), (1, 1), n, n, n); }
            return this;
        }
        /// <summary>Fügt ein Bauteil aus der Werkstatt an der aktuellen Lage ein, um size vergrößert; seine Bildlagen bleiben.</summary>
        public MeshData Shape(Piece p, Rgb c, float size = 1, float high = 1)
        { for (int k = 0; k < p.Tri.Length; k++) { int i = p.Tri[k]; var q = p.Pos[i]; var n = p.Nor[i]; Put(T(new V3(q.X * size, q.Y * size * high, q.Z * size)), Dir(high == 1 ? n : new V3(n.X, n.Y / high, n.Z).Normalized()), c, p.Uv[i]); } return this; }
        /// <summary>
        /// Zieht ein Stück aus der Kleiderkammer an: Es bringt Maße, Knochen (ab o) und Faltenkarte mit. dye färbt nach Bereich (0 Stoff, 1 Borte, 2 Gürtel …), null lässt ihn weg.
        /// right spiegelt ein linkes Stück auf die rechte Seite; keep behält nur Dreiecke, deren Mitte es bejaht; bend verschiebt eine Ecke noch, bevor sie sitzt.
        /// </summary>
        public MeshData Wear(Piece p, int o, Func<int, Rgb?> dye, bool right = false, Func<V3, bool> keep = null, Func<V3, V3> bend = null)
        {
            if (Coarse && Shapes.Rough(p) is Piece far) p = far; static V3 Turn(V3 q) => new V3(-q.X, q.Y, q.Z);
            for (int k = 0; k < p.Tri.Length; k += 3)
            {
                int t0 = p.Tri[k], t1 = p.Tri[right ? k + 2 : k + 1], t2 = p.Tri[right ? k + 1 : k + 2]; var mid = (p.Pos[t0] + p.Pos[t1] + p.Pos[t2]) * (1 / 3f); if (keep != null && !keep(right ? Turn(mid) : mid)) continue;
                // Ein Dreieck gehört ganz zu dem Bereich, den die Mehrheit seiner Ecken nennt
                int za = p.At(t0).r, zb = p.At(t1).r, zc = p.At(t2).r, zone = zb == zc ? zb : za; var dyed = dye(zone); if (dyed == null) continue;
                Corner(t0); Corner(t1); Corner(t2);
                void Corner(int i)
                {
                    V3 q = p.Pos[i], n = p.Nor[i]; if (right) { q = Turn(q); n = Turn(n); } if (bend != null) q = bend(q); var c = dyed.Value; int light = p.At(i).a; if (light < 255) c = c * (light / 255f);
                    var (a, b, w) = p.Skin.Length > 0 ? p.Skin[i] : ((byte)Bone, (byte)Bone, 0f); int Side(int x) => !right ? x : x >= 3 && x < 6 || x >= 9 && x < 12 ? x + 3 : x >= 6 && x < 9 || x >= 12 && x < 15 ? x - 3 : x;
                    var f = p.Fold.Length > 0 ? p.Fold[i] : (0, 0); Set(q, n, c, new Lay(p.Uv[i].u, p.Uv[i].v, f.f, f.g, true), o + Side(a), o + Side(b), w);
                }
            }
            return this;
        }
        /// <summary>Vertauscht zwei Ecken, etwa um gespiegelte Dreiecke zu wenden.</summary>
        public void Swap(int i, int j) { (Pos[i], Pos[j]) = (Pos[j], Pos[i]); (Nor[i], Nor[j]) = (Nor[j], Nor[i]); (Col[i], Col[j]) = (Col[j], Col[i]); (Uv[i], Uv[j]) = (Uv[j], Uv[i]); (Skin[i], Skin[j]) = (Skin[j], Skin[i]); }
        /// <summary>Haut eines Tieres: wie <see cref="Wear"/>, aber die Farbe gilt je Ecke; dye erhält Knochen und die vier Werte der Ecke.</summary>
        public MeshData Hide(Piece p, int o, Func<int, (byte r, byte g, byte b, byte a), Rgb> dye)
        {
            if (Coarse && Shapes.Rough(p) is Piece far) p = far;
            for (int k = 0; k < p.Tri.Length; k++) { int i = p.Tri[k]; var (a, b, w) = p.Skin[i]; var f = p.Fold.Length > 0 ? p.Fold[i] : (0, 0); Set(p.Pos[i], p.Nor[i], dye(a, p.At(i)), new Lay(p.Uv[i].u, p.Uv[i].v, f.f, f.g, true), o + a, o + b, w); }
            return this;
        }
        /// <summary>Futter: verdoppelt alles ab from nach innen gewendet, damit ein offenes Kleid oder ein Umhang auch von der anderen Seite zu sehen ist.</summary>
        public MeshData Lining(int from, float dark, Func<V3, bool> keep = null)
        {
            if (Coarse) return this; int to = Pos.Count; for (int i = from; i + 2 < to; i += 3)
            {
                if (keep != null && !keep((Pos[i] + Pos[i + 1] + Pos[i + 2]) * (1 / 3f))) continue;
                for (int k = 0; k < 3; k++) { int j = i + (3 - k) % 3; Set(Pos[j], Nor[j] * -1, Col[j] * dark, Uv[j], Skin[j].a, Skin[j].b, Skin[j].w); }
            }
            return this;
        }
        /// <summary>Runde Scheibe mit Blick nach +Z (back: nach −Z), Bretter senkrecht: high = Wölbung je Anteil des Halbmessers, c = Farbe je Feld (Sektor von 32, Ring), twist verdreht die Sektoren zum Rand hin.</summary>
        public MeshData Disc(float r, int rings, Func<float, float> high, Func<int, int, Rgb> c, float grain, bool back = false, float twist = 0)
        {
            int n = Coarse ? 10 : 32; if (Coarse) rings = Math.Max(1, rings / 3); V3 Q(int i, int k) { float q = k / (float)rings, a = i * MathF.PI * 2 / n + twist * q; return new V3(MathF.Sin(a) * r * q, MathF.Cos(a) * r * q, high(q)); }
            V3 N(int i, int k) { float q = k / (float)rings, a = i * MathF.PI * 2 / n + twist * q, s = (high(MathF.Min(1, q + .05f)) - high(MathF.Max(0, q - .05f))) / (r * (MathF.Min(1, q + .05f) - MathF.Max(0, q - .05f))); return new V3(-MathF.Sin(a) * s, -MathF.Cos(a) * s, 1).Normalized() * (back ? -1 : 1); }
            for (int k = 0; k < rings; k++) for (int i = 0; i < n; i++)
                {
                    var col = c(i * 32 / n, k); void Face(int a, int x, int b, int y, int d, int z) { V3 A = Q(a, x), B = Q(b, y), D = Q(d, z); if (V3.Dot(V3.Cross(B - A, D - A), new V3(0, 0, back ? -1 : 1)) < 0) { var t = B; B = D; D = t; int u = b; b = d; d = u; u = y; y = z; z = u; } Put(T(A), Dir(N(a, x)), col, (A.Y * grain, A.X * grain)); Put(T(B), Dir(N(b, y)), col, (B.Y * grain, B.X * grain)); Put(T(D), Dir(N(d, z)), col, (D.Y * grain, D.X * grain)); }
                    Face(i, k, i, k + 1, i + 1, k + 1); if (k > 0) Face(i, k, i + 1, k + 1, i + 1, k);
                }
            return this;
        }
        /// <summary>Band auf einer Oberfläche: p sind Punkte darauf, n ihre Normalen; w breit, t dick, mit Kanten. closed schließt es zum Ring.</summary>
        public MeshData Band(V3[] p, V3[] n, float w, float t, Rgb c, bool closed = false)
        {
            int m = p.Length; var l = new V3[m]; var r = new V3[m]; var up = new V3[m]; var len = new float[m]; for (int i = 0; i < m; i++)
            {
                V3 a = p[closed ? (i + m - 1) % m : Math.Max(0, i - 1)], b = p[closed ? (i + 1) % m : Math.Min(m - 1, i + 1)]; up[i] = n[i].Normalized(); var s = V3.Cross(up[i], b - a).Normalized() * (w / 2); l[i] = p[i] - s; r[i] = p[i] + s; if (i > 0) len[i] = len[i - 1] + (p[i] - p[i - 1]).Length();
            }
            int step = Coarse ? 2 : 1; for (int i = 0; i < (closed ? m : m - 1); i += step)
            {
                int j = i + step; if (!closed) j = Math.Min(j, m - 1); else if (j > m) j = m; int k = j % m; float a = len[i], b = j < m ? len[j] : len[m - 1] + (p[0] - p[m - 1]).Length(); V3 A = l[i] + up[i] * t, B = l[k] + up[k] * t, C = r[k] + up[k] * t, D = r[i] + up[i] * t, ins = (A + C) * .5f - up[i] * .05f;
                Tri(A, B, C, ins, c, (a, 0), (b, 0), (b, w), up[i], up[k], up[k]); Tri(A, C, D, ins, c, (a, 0), (b, w), (a, w), up[i], up[k], up[i]); if (Coarse) continue;
                V3 core = (p[i] + p[k]) * .5f; Tri(l[i], l[k], B, core, c * .8f, (a, 0), (b, 0), (b, t)); Tri(l[i], B, A, core, c * .8f, (a, 0), (b, t), (a, t)); Tri(r[i], r[k], C, core, c * .8f, (a, 0), (b, 0), (b, t)); Tri(r[i], C, D, core, c * .8f, (a, 0), (b, t), (a, t));
            }
            return this;
        }
        /// <summary>
        /// Zweigkarte: beginnt am Fuß, läuft in Richtung dir und hängt um droop ihrer Länge durch; die Ränder liegen um fold tiefer als die Mittelrippe.
        /// slim ist die Breite am Fuß im Verhältnis zu der an der Spitze, tile der Ausschnitt der Laublage (Stiel unten), light die Lichtrichtung und shade die Farbe an einem Punkt. Einseitig, foliage.gdshader zeichnet beide Seiten.
        /// </summary>
        public MeshData Spray(V3 foot, V3 dir, V3 side, float len, float wide, (float u, float v, float w, float h) tile, Func<V3, V3> light, Func<V3, Rgb> shade, float droop = 0, float fold = 0, int seg = 1, float slim = 1)
        {
            var up = V3.Cross(side, dir).Normalized(); if (up.Y < 0) up = up * -1; int cols = fold > 0 ? 2 : 1; var p = new V3[(seg + 1) * (cols + 1)]; var uv = new (float, float)[p.Length];
            for (int i = 0; i <= seg; i++) for (int j = 0; j <= cols; j++)
                {
                    float t = i / (float)seg, e = j * 2f / cols - 1; int k = i * (cols + 1) + j; p[k] = foot + dir * (len * t * (1 - .25f * droop * t)) - up * (droop * len * t * t * .6f + fold * wide * .5f * MathF.Abs(e)) + side * (e * wide * .5f * (slim + (1 - slim) * t)); uv[k] = (tile.u + tile.w * (e + 1) * .5f, tile.v + tile.h * (1 - t));
                }
            void Corner(int k) { var q = p[k]; Put(T(q), Dir(light(q)).Normalized(), shade(q), uv[k]); }
            for (int i = 0; i < seg; i++) for (int j = 0; j < cols; j++) { int a = i * (cols + 1) + j, b = a + 1, c = b + cols + 1, d = a + cols + 1; Corner(a); Corner(b); Corner(c); Corner(a); Corner(c); Corner(d); }
            return this;
        }
        /// <summary>Gewölbte Scheibe mit einem Ausschnitt der Laublage, von oben gesehen: Kohlköpfe, Blattrosetten, Kronen von Ranken. shape nennt Halbmesser und Höhe je Ring, vom Scheitel zum Rand.</summary>
        public MeshData Dish(V3 at, float r, float high, (float u, float v, float w, float h) tile, Func<V3, Rgb> shade, float turn, int n, params (float q, float h)[] shape)
        {
            V3 On(int i, int k) { float a = k * 6.28318f / n + turn; return at + new V3(MathF.Cos(a) * shape[i].q * r, shape[i].h * high, MathF.Sin(a) * shape[i].q * r); }
            void Corner(int i, int k)
            {
                float a = k * 6.28318f / n, q = shape[i].q * .5f; int o = Math.Max(0, i - 1), u = Math.Min(shape.Length - 1, i + 1); float fall = (shape[o].h - shape[u].h) * high / MathF.Max(.001f, (shape[u].q - shape[o].q) * r); var p = On(i, k);
                Put(T(p), Dir(i == 0 ? new V3(0, 1, 0) : new V3(MathF.Cos(a + turn) * fall, 1, MathF.Sin(a + turn) * fall).Normalized()), shade(p), (tile.u + tile.w * (.5f + q * MathF.Cos(a)), tile.v + tile.h * (.5f - q * MathF.Sin(a))));
            }
            for (int i = 0; i + 1 < shape.Length; i++) for (int k = 0; k < n; k++) { Corner(i, k); Corner(i + 1, k + 1); Corner(i + 1, k); if (shape[i].q > 0) { Corner(i, k); Corner(i, k + 1); Corner(i + 1, k + 1); } }
            return this;
        }
        /// <summary>Tuch, das im Wind weht: Aufhängung bei u = 0, Länge entlang +X (oder abwärts, wenn hängend). Freie Tücher drehen sich um ihren Mast in den Wind (common.gdshaderinc).</summary>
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
                        float free = hanging ? 0 : Free(len); Tri(p, q, r, ins, col, (a, lo + free), (a, hi + free), (b, hi + free)); Tri(p, r, t, ins, col, (a, lo + free), (b, hi + free), (b, lo + free));
                    }
                }
            return this;
        }
        /// <summary>Damit sich ein Tuch um den Mast drehen kann, steckt seine Länge in ganzen geraden Zahlen der zweiten Texturlage; auf dem gekachelten Stoffbild fällt das nicht auf.</summary>
        static float Free(float len) => 2 * MathF.Round(len * 100);
        /// <summary>Beidseitiges Stück eines freien Fahnentuchs, das sich in den Wind dreht: u = Abstand vom Mast (0 bis 1), len = Länge des ganzen Tuchs.</summary>
        public void Cloth(V3 p, V3 q, V3 r, V3 t, (float u, float v) a, (float u, float v) b, (float u, float v) c, (float u, float v) d, float len, Rgb col)
        {
            float free = Free(len); a.v += free; b.v += free; c.v += free; d.v += free; var n = V3.Cross(r - p, t - q).Normalized() * .01f; foreach (int s in new[] { 1, -1 }) { var ins = (p + r) * .5f - n * s; Tri(p, q, r, ins, col, a, b, c); Tri(p, r, t, ins, col, a, c, d); }
        }
        /// <summary>Beidseitiges Stück Fahnentuch; u0/u1 sind der Abstand zur Stange und steuern das Wehen.</summary>
        public void Ribbon(V3 p, V3 q, V3 r, V3 t, float u0, float u1, Rgb c)
        {
            var n = V3.Cross(q - p, r - p).Normalized() * .01f; foreach (int s in new[] { 1, -1 }) { var ins = (p + r) * .5f - n * s; Tri(p, q, r, ins, c, (u0, 0), (u0, 1), (u1, 1)); Tri(p, r, t, ins, c, (u0, 0), (u1, 1), (u1, 0)); }
        }
        public static float Hash(int a, int b)
        {
            uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ h >> 13) * 1274126177; h ^= h >> 16;
            return (h & 0xffff) / 65535f;
        }
    }
}
