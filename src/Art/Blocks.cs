using System;

namespace Grenzmark.Art
{
    /// <summary>
    /// Packt Bilder in die Blockformate der Grafikkarten (BC3 und BC5): je 4 × 4 Bildpunkte 16 Byte, ein Viertel des Platzes.
    /// Alle verkleinerten Stufen kommen gleich mit.
    /// </summary>
    public static class Blocks
    {
        /// <summary>Länge aller Stufen eines Bildes mit n × n Bildpunkten.</summary>
        public static int Length(int n) { int l = 0; for (; ; n /= 2) { int b = Math.Max(1, (n + 3) / 4); l += b * b * 16; if (n <= 1) return l; } }

        /// <summary>BC3: Farbe (rgb, je Bildpunkt drei Byte) und ein vierter Kanal. cut &gt; 0: Der vierte Kanal ist Deckkraft, ab cut gilt ein Punkt als gedeckt; auch aus der Ferne bleibt dann so viel stehen wie aus der Nähe.</summary>
        public static byte[] Color(byte[] rgb, byte[] a, int n, int cut = 0)
        {
            var o = new byte[Length(n)]; int at = 0; double full = cut > 0 ? Share(a, cut) : 0;
            for (; ; )
            {
                Span<byte> v = stackalloc byte[16], c = stackalloc byte[48];
                for (int y = 0; y < n; y += 4) for (int x = 0; x < n; x += 4)
                    {
                        for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) { int p = Math.Min(n - 1, y + j) * n + Math.Min(n - 1, x + i), k = j * 4 + i; v[k] = a[p]; c[k * 3] = rgb[p * 3]; c[k * 3 + 1] = rgb[p * 3 + 1]; c[k * 3 + 2] = rgb[p * 3 + 2]; }
                        Put(o, at, One(v)); Put(o, at + 8, Three(c)); at += 16;
                    }
                if (n == 1) return o; rgb = Half(rgb, n, 3); a = Half(a, n, 1); n /= 2; if (cut > 0 && n >= 8) Thicken(a, full, cut);
            }
        }
        /// <summary>BC5: zwei voneinander unabhängige Kanäle, etwa die Neigung einer Fläche.</summary>
        public static byte[] Pair(byte[] r, byte[] g, int n)
        {
            var o = new byte[Length(n)]; int at = 0;
            for (; ; )
            {
                Span<byte> v = stackalloc byte[16], w = stackalloc byte[16];
                for (int y = 0; y < n; y += 4) for (int x = 0; x < n; x += 4)
                    {
                        for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++) { int p = Math.Min(n - 1, y + j) * n + Math.Min(n - 1, x + i); v[j * 4 + i] = r[p]; w[j * 4 + i] = g[p]; }
                        Put(o, at, One(v)); Put(o, at + 8, One(w)); at += 16;
                    }
                if (n == 1) return o; r = Half(r, n, 1); g = Half(g, n, 1); n /= 2;
            }
        }
        static double Share(byte[] a, int cut) { int c = 0; foreach (byte b in a) if (b >= cut) c++; return c / (double)a.Length; }
        /// <summary>Hebt die Deckkraft so an, dass wieder derselbe Anteil als gedeckt gilt.</summary>
        static void Thicken(byte[] a, double full, int cut)
        {
            var count = new int[256]; foreach (byte b in a) count[b]++; int want = (int)(full * a.Length), sum = 0, edge = 255; while (edge > 1 && (sum += count[edge]) < want) edge--; float k = Math.Clamp(cut / (float)edge, 1, 4); for (int i = 0; i < a.Length; i++) a[i] = (byte)Math.Min(255, a[i] * k);
        }
        static void Put(byte[] o, int at, ulong v) { for (int i = 0; i < 8; i++) o[at + i] = (byte)(v >> i * 8); }
        /// <summary>Halbe Größe, je vier Bildpunkte gemittelt.</summary>
        public static byte[] Half(byte[] s, int n, int ch)
        {
            int m = n / 2; var o = new byte[m * m * ch]; for (int y = 0; y < m; y++) for (int x = 0; x < m; x++) for (int c = 0; c < ch; c++) { int p = (y * 2 * n + x * 2) * ch + c; o[(y * m + x) * ch + c] = (byte)(s[p] + s[p + ch] + s[p + n * ch] + s[p + n * ch + ch] + 2 >> 2); } return o;
        }
        /// <summary>Ein Kanal: zwei Eckwerte und je Bildpunkt eine von acht Stufen dazwischen.</summary>
        static ulong One(ReadOnlySpan<byte> v)
        {
            int lo = 255, hi = 0; foreach (byte b in v) { if (b < lo) lo = b; if (b > hi) hi = b; } ulong r = (ulong)hi | (ulong)lo << 8; if (hi == lo) return r;
            int d = hi - lo, bit = 16; foreach (byte b in v) { int t = ((b - lo) * 14 + d) / (2 * d); r |= (ulong)(t == 7 ? 0 : t == 0 ? 1 : 8 - t) << bit; bit += 3; } return r;
        }
        /// <summary>Farbe: zwei Eckfarben entlang der stärksten Streuung, je Bildpunkt eine von vier Stufen dazwischen.</summary>
        static ulong Three(ReadOnlySpan<byte> c)
        {
            float mr = 0, mg = 0, mb = 0; for (int i = 0; i < 48; i += 3) { mr += c[i]; mg += c[i + 1]; mb += c[i + 2]; } mr /= 16; mg /= 16; mb /= 16;
            float rr = 0, rg = 0, rb = 0, gg = 0, gb = 0, bb = 0; for (int i = 0; i < 48; i += 3) { float r = c[i] - mr, g = c[i + 1] - mg, b = c[i + 2] - mb; rr += r * r; rg += r * g; rb += r * b; gg += g * g; gb += g * b; bb += b * b; }
            float x = 1, y = 1, z = 1; for (int k = 0; k < 4; k++) { float a = rr * x + rg * y + rb * z, b = rg * x + gg * y + gb * z, d = rb * x + gb * y + bb * z, m = MathF.Max(MathF.Abs(a), MathF.Max(MathF.Abs(b), MathF.Abs(d))); if (m < 1e-6f) break; x = a / m; y = b / m; z = d / m; }
            float l = x * x + y * y + z * z, lo = 1e9f, hi = -1e9f; for (int i = 0; i < 48; i += 3) { float t = ((c[i] - mr) * x + (c[i + 1] - mg) * y + (c[i + 2] - mb) * z) / l; if (t < lo) lo = t; if (t > hi) hi = t; }
            float inset = (hi - lo) / 32; lo += inset; hi -= inset; static int Pack(float r, float g, float b) { static int Q(float v, int m) => (int)Math.Clamp(v / 255 * m + .5f, 0, m); return Q(r, 31) << 11 | Q(g, 63) << 5 | Q(b, 31); }
            int e0 = Pack(mr + hi * x, mg + hi * y, mb + hi * z), e1 = Pack(mr + lo * x, mg + lo * y, mb + lo * z); if (e0 == e1) return (ulong)e0 | (ulong)e1 << 16; if (e0 < e1) (e0, e1) = (e1, e0);
            static (float, float, float) Un(int e) => ((e >> 11) * (255 / 31f), (e >> 5 & 63) * (255 / 63f), (e & 31) * (255 / 31f)); var (r0, g0, b0) = Un(e0); var (r1, g1, b1) = Un(e1); float dr = r1 - r0, dg = g1 - g0, db = b1 - b0, q = 3 / (dr * dr + dg * dg + db * db);
            ulong o = (ulong)e0 | (ulong)e1 << 16; int bit = 32; for (int i = 0; i < 48; i += 3) { int t = (int)Math.Clamp(((c[i] - r0) * dr + (c[i + 1] - g0) * dg + (c[i + 2] - b0) * db) * q + .5f, 0, 3); o |= (ulong)(t == 0 ? 0 : t == 3 ? 1 : t + 1) << bit; bit += 2; } return o;
        }
    }
}
