using System;
using System.Threading.Tasks;

namespace Grenzmark.Art
{
    /// <summary>
    /// Erzeugt alle Oberflächentexturen im Code, kachelbar. Je Bildpunkt: R = Helligkeit (0,5 = unverändert),
    /// G/B = Neigung der Oberfläche, A = Glanz oder bei Laub die Deckkraft.
    /// </summary>
    public static class Textures
    {
        public const int Size = 512;
        public static byte[][] All()
        {
            var r = new byte[Enum.GetValues(typeof(Mat)).Length][];
            Parallel.For(0, r.Length, i => r[i] = Layer((Mat)i));
            return r;
        }

        static float H(int a, int b, int s) => MeshData.Hash(a + s * 7919, b + s * 104729);
        static float Frac(float v) => v - MathF.Floor(v);
        static float Smooth(float a, float b, float v) { v = Math.Clamp((v - a) / (b - a), 0, 1); return v * v * (3 - 2 * v); }
        /// <summary>Kachelbares Rauschen mit px × py Zellen.</summary>
        static float N(float u, float v, int px, int py, int s)
        {
            u = Frac(u) * px; v = Frac(v) * py; int x = (int)u, y = (int)v; float fx = u - x, fy = v - y; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int x1 = (x + 1) % px, y1 = (y + 1) % py; x %= px; y %= py;
            return (H(x, y, s) * (1 - fx) + H(x1, y, s) * fx) * (1 - fy) + (H(x, y1, s) * (1 - fx) + H(x1, y1, s) * fx) * fy;
        }
        static float Fbm(float u, float v, int p, int s, int oct = 4) { float a = 0, w = .5f, t = 0; for (int i = 0; i < oct; i++) { a += w * N(u, v, p << i, p << i, s + i); t += w; w *= .55f; } return a / t; }
        /// <summary>Zellmuster: Abstand zum nächsten und zweitnächsten Kern, dazu die Zellnummer.</summary>
        static (float d1, float d2, int id) Cells(float u, float v, int p, int s)
        {
            u = Frac(u) * p; v = Frac(v) * p; int cx = (int)u, cy = (int)v; float a = 9, b = 9; int id = 0;
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                {
                    int x = (cx + i + p) % p, y = (cy + j + p) % p; float dx = cx + i + .15f + .7f * H(x, y, s) - u, dy = cy + j + .15f + .7f * H(x, y, s + 1) - v, d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < a) { b = a; a = d; id = y * p + x; } else if (d < b) b = d;
                }
            return (a, b, id);
        }

        static byte[] Layer(Mat m)
        {
            const int n = Size; var h = new float[n * n]; var tone = new float[n * n]; var alpha = new float[n * n]; float depth = 1;
            if (m == Mat.Leaf || m == Mat.Needle) { Foliage(m, h, tone, alpha); depth = 1.5f; }
            else
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                    {
                        float u = (x + .5f) / n, v = (y + .5f) / n, a = 0, t = .5f, g = .1f;
                        switch (m)
                        {
                            case Mat.Thatch:
                                {
                                    float row = v * 4 + .25f * N(u, 0, 16, 1, 3), f = Frac(row), st = N(u + .02f * N(u, v, 8, 8, 5), v, 90, 6, 1), st2 = N(u, v, 40, 12, 2);
                                    a = .55f * (1 - f) + .3f * st + .15f * st2; t = .32f + .22f * st + .12f * st2 + .16f * Smooth(0, .25f, 1 - f) * f; if (f > .93f) t *= .6f; depth = 3; break;
                                }
                            case Mat.Shingle:
                                {
                                    float row = v * 7; int r = (int)row; float f = row - r, c = u * 6 + (r % 2) * .5f + .12f * (H(r, 0, 4) - .5f); int k = ((int)MathF.Floor(c) + 6) % 6; float fc = Frac(c), end = .9f + .1f * H(r, k, 5);
                                    float edge = Smooth(0, .05f, fc) * Smooth(0, .05f, 1 - fc) * Smooth(0, .06f, end - f + .02f), grain = Fbm(u, v, 12, 6);
                                    a = edge * (.35f + .65f * f) + .12f * grain; t = (.36f + .24f * H(r, k, 7) + .1f * grain) * (.45f + .55f * edge); g = .22f; depth = 4; break;
                                }
                            case Mat.Tile:
                                {
                                    float row = v * 6; int r = (int)row; float f = row - r, c = u * 8; int k = (int)c; float fc = c - k, round = MathF.Sqrt(MathF.Max(0, 1 - (fc * 2 - 1) * (fc * 2 - 1)));
                                    float lip = Smooth(0, .08f, 1 - f); a = round * .8f + .3f * f * lip; t = (.38f + .2f * H(r, k, 8) + .06f * Fbm(u, v, 16, 9)) * (.5f + .5f * Smooth(0, .5f, round)) * (.55f + .45f * lip); g = .25f; depth = 5; break;
                                }
                            case Mat.Planks:
                                {
                                    float row = v * 5; int r = (int)row; float f = row - r, off = H(r, 1, 10), jx = Frac(u + off), gap = Smooth(0, .06f, f) * Smooth(0, .06f, 1 - f) * Smooth(0, .008f, MathF.Min(jx, 1 - jx));
                                    float ring = N(u, v + .04f * N(u, v, 4, 5, 11), 6, 70, 12 + r), fine = N(u, v, 20, 128, 13), knot = Cells(u, v, 4, 14).d1; float kn = Smooth(.03f, .13f, knot);
                                    a = gap * (.75f + .15f * ring + .08f * fine); t = (.36f + .13f * H(r, 2, 15) + .13f * ring + .07f * fine) * (.4f + .6f * gap) * (.6f + .4f * kn); depth = 3; break;
                                }
                            case Mat.Masonry:
                                {
                                    float row = v * 5 + .05f * (N(u, v, 6, 6, 16) - .5f); int r = ((int)MathF.Floor(row) + 5) % 5; float f = Frac(row); int cols = 3 + r % 2; float c = Frac(u + H(r, 3, 17)) * cols; int k = (int)c; float w = .3f * (H(r, k, 18) - .5f);
                                    float fc = c - k; float left = fc - MathF.Max(0, w) * .5f, right = 1 - fc - MathF.Max(0, -w) * .5f, e = MathF.Min(MathF.Min(f, 1 - f) * .2f, MathF.Min(left, right) / cols) * 5;
                                    float s = Smooth(.03f, .17f, e + .05f * (Fbm(u, v, 16, 19) - .5f)), rough = Fbm(u, v, 14, 20, 5);
                                    a = s * (.7f + .15f * H(r, k, 21)) + .25f * rough; t = s * (.32f + .24f * H(r, k, 22) + .16f * rough) + (1 - s) * .27f; g = .12f; depth = 5; break;
                                }
                            case Mat.Hewn:
                                {   // sauber behauene Quader mit schmalen, hellen Fugen, vom Wetter gestreift
                                    float row = v * 8; int r = (int)MathF.Floor(row) % 8; float f = Frac(row), c = Frac(u + .5f * (r % 2) / 5 + .05f * H(r, 1, 61)) * 5; int k = (int)c; float w = .24f * (H(r, k, 62) - .5f), fc = c - k, e = MathF.Min(MathF.Min(f, 1 - f) / 8, MathF.Min(fc - MathF.Max(0, w) * .5f, 1 - fc - MathF.Max(0, -w) * .5f) / 5) * 8;
                                    float s = Smooth(.015f, .075f, e), rough = Fbm(u, v, 18, 63, 4), run = N(u, v, 40, 3, 64) * Fbm(u, v, 5, 65);
                                    a = s * .7f + .12f * rough; t = (.40f + .10f * (H(r, k, 66) - .5f) + .16f * rough - .13f * run) * (.8f + .2f * s); g = .16f; depth = 2.6f; break;
                                }
                            case Mat.Plaster:
                                {
                                    float q = Fbm(u, v, 4, 23, 5), fine = N(u, v, 100, 100, 24); var c = Cells(u, v, 4, 25); float crack = 1 - Smooth(0, .02f, c.d2 - c.d1) ; crack *= Smooth(.55f, .7f, N(u, v, 5, 5, 26));
                                    a = q * .6f + fine * .1f - crack * .35f; t = .4f + .16f * q + .04f * fine - .14f * crack; depth = 2; break;
                                }
                            case Mat.Cloth:
                            case Mat.Flag:
                                { float wv = .5f + .25f * MathF.Sin(u * MathF.PI * 2 * 56) + .25f * MathF.Sin(v * MathF.PI * 2 * 56), fold = N(u + .1f * N(u, v, 3, 3, 28), v, 6, 3, 27); a = wv * .12f + fold * .22f; t = .43f + .05f * wv + .08f * fold; g = .05f; depth = 2; break; }
                            case Mat.Metal:
                                { float br = N(u, v, 6, 120, 29), dent = Fbm(u, v, 6, 30); a = dent * .4f + br * .05f; t = .38f + .12f * br + .14f * dent; g = .75f; depth = 1.5f; break; }
                            case Mat.Skin: a = Fbm(u, v, 10, 31) * .2f; t = .47f + .06f * Fbm(u, v, 6, 32); g = .25f; break;
                            case Mat.Leather: { var c = Cells(u, v, 22, 33); float q = Fbm(u, v, 5, 34); a = Smooth(0, .3f, c.d2 - c.d1) * .3f + q * .3f; t = .34f + .1f * Smooth(0, .2f, c.d2 - c.d1) + .14f * q; g = .35f; depth = 2; break; }
                            case Mat.Bark: { float w2 = u + .05f * N(u, v, 6, 6, 35), rg = MathF.Abs(N(w2, v, 12, 4, 36) * 2 - 1), rg2 = MathF.Abs(N(w2, v, 26, 9, 37) * 2 - 1); a = rg * .7f + rg2 * .4f; t = .24f + .26f * rg + .14f * rg2; depth = 5; break; }
                            case Mat.Rock: { float q = Fbm(u, v, 5, 38, 6), rg = 1 - MathF.Abs(Fbm(u, v, 3, 39) * 2 - 1); var c = Cells(u + .05f * q, v + .05f * q, 4, 40); float cr = 1 - (1 - Smooth(0, .03f, c.d2 - c.d1)) * Smooth(.5f, .62f, N(u, v, 4, 4, 41)), grit = N(u, v, 128, 128, 43), pit = Smooth(.12f, .3f, Cells(u, v, 26, 44).d1); a = q * 1.05f + rg * .3f + cr * .1f + grit * .07f + pit * .06f; t = (.26f + .3f * q + .08f * rg + .07f * grit) * (.86f + .14f * cr) * (.9f + .1f * pit); g = .12f; depth = 4.5f; break; }
                            case Mat.Straw: { float p = N(u + .15f * v, v, 80, 5, 41), q = N(u - .2f * v + 0, v, 60, 7, 42); a = p * .6f + q * .5f; t = .3f + .25f * p + .15f * q; depth = 3; break; }
                            case Mat.Fur: { float p = N(u, v + .03f * N(u, v, 5, 5, 43), 14, 80, 44), q = Fbm(u, v, 4, 45); a = p * .3f + q * .4f; t = .38f + .1f * p + .14f * q; g = .22f; break; }
                            case Mat.Grass: { float q = Fbm(u, v, 6, 46, 5), p = N(u + .03f * q, v, 90, 40, 47), c = Fbm(u, v, 24, 48, 3); a = .5f * q + .4f * p; t = .28f + .2f * q + .12f * p + .1f * c; depth = 2.5f; break; }
                            case Mat.Dirt:
                                {
                                    float q = Fbm(u, v, 5, 49, 5); var c = Cells(u, v, 13, 50); float peb = H(c.id, 0, 51) > .62f ? 1 - Smooth(.12f, .3f, c.d1) : 0; float fine = N(u, v, 110, 110, 52);
                                    a = .5f * q + .5f * peb + .1f * fine; t = .32f + .22f * q + .08f * fine + peb * (.1f + .12f * H(c.id, 1, 53)); depth = 3; break;
                                }
                            case Mat.Water: { float q = Fbm(u, v, 5, 54, 4), p = Fbm(u + .3f * q, v + .3f * q, 7, 55, 3); a = p; t = q; depth = 3; g = 1 - MathF.Abs(p * 2 - 1); break; }
                            case Mat.Silver:
                                {
                                    // Dunkles Gestein, darin geäderte Bänder: A = Silberanteil
                                    float q = Fbm(u, v, 5, 60, 6), w1 = Fbm(u, v, 3, 61, 4), w2 = Fbm(u, v, 3, 62, 4); var c = Cells(u + .06f * q, v + .06f * q, 4, 63); float cr = Smooth(0, .05f, c.d2 - c.d1);
                                    float vein = 1 - Smooth(.01f, .085f, MathF.Abs(Fbm(u + .16f * w1, v + .16f * w2, 3, 64, 4) - .5f)); vein *= Smooth(.3f, .52f, N(u, v, 5, 5, 65)); float hair = Smooth(.52f, .74f, Fbm(u + .1f * w2, v + .1f * w1, 6, 66, 5)) * .6f; float speck = N(u, v, 96, 96, 67) > .86f ? .55f : 0;
                                    g = Math.Clamp(MathF.Max(vein, MathF.Max(hair, speck * Smooth(.45f, .6f, q))), 0, 1); a = q * .9f + cr * .12f + g * .16f; t = (.26f + .32f * q) * (.74f + .26f * cr); depth = 4; break;
                                }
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

        /// <summary>Laubbüschel aus einzelnen Blättern bzw. ein Nadelzweig (Stiel links in der Mitte, Spitze rechts).</summary>
        static void Foliage(Mat m, float[] h, float[] tone, float[] alpha)
        {
            const int n = Size; Array.Fill(tone, .42f);
            void Leaf(float cx, float cy, float ang, float len, float wid, float t, float z)
            {
                float ca = MathF.Cos(ang), sa = MathF.Sin(ang); int r = (int)(len * n) + 2;
                for (int y = (int)(cy * n) - r; y <= cy * n + r; y++) for (int x = (int)(cx * n) - r; x <= cx * n + r; x++)
                    {
                        if (x < 1 || y < 1 || x >= n - 1 || y >= n - 1) continue;
                        float dx = (x + .5f) / n - cx, dy = (y + .5f) / n - cy, a = (dx * ca + dy * sa) / len, b = (-dx * sa + dy * ca) / wid; if (a < 0 || a > 1) continue;
                        float half = MathF.Sin(MathF.PI * MathF.Pow(a, .75f)); if (MathF.Abs(b) > half) continue; int i = y * n + x;
                        tone[i] = t * (.8f + .3f * a) * (MathF.Abs(b) < .12f ? 1.15f : 1); alpha[i] = 1; h[i] = z + .15f * (1 - MathF.Abs(b));
                    }
            }
            if (m == Mat.Leaf)
                for (int k = 0; k < 330; k++)
                {
                    float q = k / 330f, a = H(k, 0, 60) * 6.283f, r = (.30f + .15f * H(k, 5, 60)) * MathF.Sqrt(H(k, 1, 60)) * (1.12f - .3f * q), z = q;
                    Leaf(.5f + MathF.Cos(a) * r, .5f + MathF.Sin(a) * r, a + (H(k, 2, 60) - .5f) * 2.6f, .045f + .03f * H(k, 3, 60), .0135f + .005f * H(k, 6, 60), .22f + .32f * q + .16f * H(k, 4, 60), z);
                }
            else
            {
                Leaf(.0f, .5f, 0, .98f, .012f, .3f, .2f);
                for (int k = 0; k < 168; k++)
                {
                    float q = (k / 2) / 84f, side = k % 2 == 0 ? 1 : -1, len = (.33f * (1 - q) + .06f) * (.8f + .3f * H(k, 0, 61));
                    Leaf(.03f + q * .87f, .5f, side * (1.05f - .35f * q), len, .0088f, .28f + .3f * H(k, 1, 61) + .1f * q, .4f + .4f * H(k, 2, 61));
                }
            }
        }
    }
}
