using System;
using System.Threading.Tasks;

namespace Grenzmark.Art
{
    /// <summary>
    /// Im Code erzeugte Bilder, kachelbar: Rauschen und Wasser. Je Bildpunkt: R = Helligkeit (0,5 = unverändert),
    /// G/B = Neigung der Oberfläche, A = Lichtnetze. Alle anderen Oberflächen kommen aus Aufnahmen (Ordner „stoffe“).
    /// </summary>
    public static class Textures
    {
        public const int Size = 512;
        /// <summary>Reihenfolge der Ebenen: NOISE und WAVES in common.gdshaderinc.</summary>
        static readonly Mat[] kinds = { Mat.Grass, Mat.Water };
        public static byte[][] All()
        {
            var r = new byte[kinds.Length][]; Parallel.For(0, r.Length, i => r[i] = Layer(kinds[i])); return r;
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
                            case Mat.Grass: { float q = Fbm(u, v, 6, 46, 5), p = N(u + .03f * q, v, 90, 40, 47), c = Fbm(u, v, 24, 48, 3); a = .5f * q + .4f * p; t = .28f + .2f * q + .12f * p + .1f * c; depth = 2.5f; break; }
                            case Mat.Water: { float q = Fbm(u, v, 5, 54, 4), p = Fbm(u + .3f * q, v + .3f * q, 7, 55, 3); a = p; t = q; depth = 3; g = 1 - MathF.Abs(p * 2 - 1); break; }
                            default: a = 0; t = .5f; break;
                        }
                        h[y * n + x] = a; tone[y * n + x] = t; alpha[y * n + x] = g;
                    }
            depth *= n / 256f;
            var o = new byte[n * n * 4]; static byte B(float v) => (byte)Math.Clamp(v * 255 + .5f, 0, 255);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float dx = (h[y * n + (x + n - 1) % n] - h[y * n + (x + 1) % n]) * depth, dy = (h[(y + 1) % n * n + x] - h[(y + n - 1) % n * n + x]) * depth, l = 1 / MathF.Sqrt(dx * dx + dy * dy + 1); int i = y * n + x;
                    o[i * 4] = B(tone[i]); o[i * 4 + 1] = B(dx * l * .5f + .5f); o[i * 4 + 2] = B(dy * l * .5f + .5f); o[i * 4 + 3] = B(alpha[i]);
                }
            return o;
        }
    }
}
