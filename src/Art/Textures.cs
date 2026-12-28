using System;
using System.Threading.Tasks;

namespace Grenzmark.Art
{
    /// <summary>
    /// Im Code erzeugte Bilder, kachelbar: Rauschen und Wasser. Je Bildpunkt: R = Helligkeit (0,5 = unverändert),
    /// G/B = Neigung der Oberfläche, A = Lichtnetze; beim Rauschen sind es vier Körnungen. Alle anderen Oberflächen kommen aus Aufnahmen (Ordner „stoffe“).
    /// </summary>
    public static class Textures
    {
        public const int Size = 512;
        /// <summary>Reihenfolge der Ebenen: NOISE und WAVES in common.gdshaderinc.</summary>
        static readonly Mat[] kinds = { Mat.Grass, Mat.Water };
        /// <summary>Alle Ebenen, zuletzt RIPPLES: Rauschen, Schaum und Wasserwellen.</summary>
        public static byte[][] All()
        {
            var r = new byte[kinds.Length + 1][]; Parallel.For(0, r.Length, i => r[i] = i < kinds.Length ? Layer(kinds[i]) : Ripples()); return r;
        }

        /// <summary>
        /// Vom Wind gekräuseltes Wasser: Wellen vieler Längen und Richtungen, überlagert nach einem natürlichen Spektrum und kachelbar. G/B = Neigung, R = Höhe,
        /// A = Lichtnetz am Grund (ein Viertel = mittlere Helligkeit): Die Oberfläche bricht das Sonnenlicht wie lauter kleine Linsen.
        /// </summary>
        static byte[] Ripples()
        {
            const int n = Size; var re = new float[n * n]; var im = new float[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    int kx = x < n / 2 ? x : x - n, ky = y < n / 2 ? y : y - n; float k = MathF.Sqrt(kx * kx + ky * ky); if (k < 1 || k > 150) continue;
                    // Am stärksten sind Wellen mit 7 bis 12 Kämmen je Kachel; die meisten laufen ungefähr mit dem Wind
                    float along = (kx * .82f + ky * .57f) / k, a = MathF.Pow(k, -2.9f) * MathF.Exp(-(9 / k) * (9 / k)) * MathF.Exp(-(k / 64) * (k / 64)) * (.30f + .70f * along * along);
                    float u = MathF.Max(1e-6f, H(x, y, 71)), turn = H(x, y, 72) * MathF.PI * 2, size = a * MathF.Sqrt(-2 * MathF.Log(u)); re[y * n + x] = size * MathF.Cos(turn); im[y * n + x] = size * MathF.Sin(turn);
                }
            for (int y = 0; y < n; y++) Fourier(re, im, y * n, 1, n); for (int x = 0; x < n; x++) Fourier(re, im, x, n, n);
            var dx = new float[n * n]; var dy = new float[n * n]; double sum = 0, high = 0;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int i = y * n + x; dx[i] = re[y * n + (x + n - 1) % n] - re[y * n + (x + 1) % n]; dy[i] = re[(y + 1) % n * n + x] - re[(y + n - 1) % n * n + x]; sum += dx[i] * dx[i] + dy[i] * dy[i]; high += re[i] * re[i]; }
            float slope = .42f / (float)Math.Sqrt(sum / (2 * n * n)), lift = .17f / (float)Math.Sqrt(high / (n * n));
            // Lichtnetz: jeder Strahl wandert ein Stück in Richtung der Neigung, wo viele zusammentreffen, wird es hell
            var light = new float[n * n]; const int Fine = 3; const float Far = 9.5f;
            for (int j = 0; j < n * Fine; j++) for (int i = 0; i < n * Fine; i++)
                {
                    float px = (i + .5f) / Fine - .5f, py = (j + .5f) / Fine - .5f; int x0 = (int)MathF.Floor(px), y0 = (int)MathF.Floor(py); float fx = px - x0, fy = py - y0; int x1 = (x0 + 1) % n, y1 = (y0 + 1) % n; x0 = (x0 + n) % n; y0 = (y0 + n) % n;
                    float Mix(float[] m) => (m[y0 * n + x0] * (1 - fx) + m[y0 * n + x1] * fx) * (1 - fy) + (m[y1 * n + x0] * (1 - fx) + m[y1 * n + x1] * fx) * fy;
                    float tx = px + Mix(dx) * slope * Far, ty = py - Mix(dy) * slope * Far; int a = (int)MathF.Floor(tx), b = (int)MathF.Floor(ty); float gx = tx - a, gy = ty - b; int a1 = (a + 1 + n * 4) % n, b1 = (b + 1 + n * 4) % n; a = (a + n * 4) % n; b = (b + n * 4) % n;
                    const float One = 1f / (Fine * Fine); light[b * n + a] += (1 - gx) * (1 - gy) * One; light[b * n + a1] += gx * (1 - gy) * One; light[b1 * n + a] += (1 - gx) * gy * One; light[b1 * n + a1] += gx * gy * One;
                }
            var o = new byte[n * n * 4]; static byte B(float v) => (byte)Math.Clamp(v * 255 + .5f, 0, 255);
            for (int i = 0; i < n * n; i++) { float a = dx[i] * slope, b = dy[i] * slope, l = 1 / MathF.Sqrt(a * a + b * b + 1); o[i * 4] = B(.5f + re[i] * lift); o[i * 4 + 1] = B(a * l * .5f + .5f); o[i * 4 + 2] = B(b * l * .5f + .5f); o[i * 4 + 3] = B(light[i] * .25f); }
            return o;
        }
        /// <summary>Schnelle Fourier-Umkehr über n Werte (Zweierpotenz) im Abstand step.</summary>
        static void Fourier(float[] re, float[] im, int from, int step, int n)
        {
            for (int i = 1, j = 0; i < n; i++) { int bit = n >> 1; for (; (j & bit) != 0; bit >>= 1) j ^= bit; j ^= bit; if (i < j) { int a = from + i * step, b = from + j * step; (re[a], re[b]) = (re[b], re[a]); (im[a], im[b]) = (im[b], im[a]); } }
            for (int len = 2; len <= n; len <<= 1)
            {
                double turn = 2 * Math.PI / len; for (int k = 0; k < len / 2; k++)
                {
                    float c = (float)Math.Cos(turn * k), s = (float)Math.Sin(turn * k); for (int i = k; i < n; i += len) { int a = from + i * step, b = from + (i + len / 2) * step; float x = re[b] * c - im[b] * s, y = re[b] * s + im[b] * c; re[b] = re[a] - x; im[b] = im[a] - y; re[a] += x; im[a] += y; }
                }
            }
        }

        static float H(int a, int b, int s) => MeshData.Hash(a + s * 7919, b + s * 104729);
        static float Frac(float v) => v - MathF.Floor(v);
        /// <summary>Kachelbares Rauschen mit px × py Zellen.</summary>
        static float N(float u, float v, int px, int py, int s)
        {
            u = Frac(u) * px; v = Frac(v) * py; int x = (int)u, y = (int)v; float fx = u - x, fy = v - y; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int x1 = (x + 1) % px, y1 = (y + 1) % py; x %= px; y %= py;
            return (H(x, y, s) * (1 - fx) + H(x1, y, s) * fx) * (1 - fy) + (H(x, y1, s) * (1 - fx) + H(x1, y1, s) * fx) * fy;
        }
        static float Fbm(float u, float v, int p, int s, int oct = 4) { float a = 0, w = .5f, t = 0; for (int i = 0; i < oct; i++) { a += w * N(u, v, p << i, p << i, s + i); t += w; w *= .55f; } return a / t; }

        static byte[] Layer(Mat m)
        {
            const int n = Size; var h = new float[n * n]; var tone = new float[n * n]; var alpha = new float[n * n]; float depth = 1;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                    {
                        float u = (x + .5f) / n, v = (y + .5f) / n, a = 0, t = .5f, g = .1f;
                        switch (m)
                        {
                            case Mat.Grass: { float q = Fbm(u, v, 6, 46, 5), p = N(u + .03f * q, v, 90, 40, 47), c = Fbm(u, v, 24, 48, 3); t = .28f + .2f * q + .12f * p + .1f * c; break; }
                            case Mat.Water: { float q = Fbm(u, v, 5, 54, 4), p = Fbm(u + .3f * q, v + .3f * q, 7, 55, 3); a = p; t = q; depth = 3; g = 1 - MathF.Abs(p * 2 - 1); break; }
                            default: a = 0; t = .5f; break;
                        }
                        h[y * n + x] = a; tone[y * n + x] = t; alpha[y * n + x] = g;
                    }
            depth *= n / 256f;
            var o = new byte[n * n * 4]; static byte B(float v) => (byte)Math.Clamp(v * 255 + .5f, 0, 255);
            if (m == Mat.Grass)
            {
                // Rauschen: statt der Neigung drei weitere, voneinander unabhängige Körnungen (8, 22 und 58 Zellen je Kachel)
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int i = (y * n + x) * 4; float u = (x + .5f) / n, v = (y + .5f) / n; o[i] = B(tone[y * n + x]); o[i + 1] = B(N(u, v, 8, 8, 61)); o[i + 2] = B(N(u, v, 22, 22, 62)); o[i + 3] = B(N(u, v, 58, 58, 63)); }
                return o;
            }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float dx = (h[y * n + (x + n - 1) % n] - h[y * n + (x + 1) % n]) * depth, dy = (h[(y + 1) % n * n + x] - h[(y + n - 1) % n * n + x]) * depth, l = 1 / MathF.Sqrt(dx * dx + dy * dy + 1); int i = y * n + x;
                    o[i * 4] = B(tone[i]); o[i * 4 + 1] = B(dx * l * .5f + .5f); o[i * 4 + 2] = B(dy * l * .5f + .5f); o[i * 4 + 3] = B(alpha[i]);
                }
            return o;
        }
    }
}
