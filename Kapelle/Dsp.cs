using System;

namespace Grenzmark.Kapelle
{
    /// <summary>Rechenwerkzeuge für Ton: Pegel, Filter, Fouriertransformation, Faltung.</summary>
    static class Dsp
    {
        public const int Rate = 44100;
        public static float Db(float db) => MathF.Pow(10, db / 20);
        public static float ToDb(double x) => 20 * (float)Math.Log10(Math.Max(1e-9, x));
        public static float Hz(float key) => 440 * MathF.Pow(2, (key - 69) / 12f);
        public static float Smooth(float u) { u = Math.Clamp(u, 0, 1); return u * u * (3 - 2 * u); }

        // Fensterfunktion mal Spaltfunktion: tastet Aufnahmen zwischen zwei Werten ab, ohne sie rau zu machen
        const int Taps = 24, Phases = 512; static readonly float[] sinc = MakeSinc();
        static float[] MakeSinc()
        {
            var s = new float[(Phases + 1) * Taps]; for (int p = 0; p <= Phases; p++)
            { double sum = 0; for (int k = 0; k < Taps; k++) { double x = k - Taps / 2 + 1 - p / (double)Phases, w = .5 + .5 * Math.Cos(Math.PI * Math.Clamp(x / (Taps / 2), -1, 1)), v = (Math.Abs(x) < 1e-9 ? 1 : Math.Sin(Math.PI * x * .94) / (Math.PI * x * .94)) * w; s[p * Taps + k] = (float)v; sum += v; } for (int k = 0; k < Taps; k++) s[p * Taps + k] /= (float)sum; }
            return s;
        }
        public static float At(float[] x, double pos)
        {
            int i = (int)Math.Floor(pos); int p = (int)((pos - i) * Phases) * Taps; int a = i - Taps / 2 + 1; if (a < 0 || a + Taps >= x.Length) return i >= 0 && i < x.Length && a >= -Taps ? Edge(x, a, p) : 0;
            float y = 0; for (int k = 0; k < Taps; k++) y += x[a + k] * sinc[p + k]; return y;
        }
        static float Edge(float[] x, int a, int p) { float y = 0; for (int k = 0; k < Taps; k++) { int j = a + k; if (j >= 0 && j < x.Length) y += x[j] * sinc[p + k]; } return y; }

        /// <summary>Filter zweiter Ordnung mit zwei Speicherwerten.</summary>
        public struct Biquad
        {
            float b0, b1, b2, a1, a2, x, y;
            Biquad(double b0, double b1, double b2, double a0, double a1, double a2) { this.b0 = (float)(b0 / a0); this.b1 = (float)(b1 / a0); this.b2 = (float)(b2 / a0); this.a1 = (float)(a1 / a0); this.a2 = (float)(a2 / a0); x = y = 0; }
            public float Run(float v) { float o = b0 * v + x; x = b1 * v - a1 * o + y; y = b2 * v - a2 * o; return o; }
            static (double c, double al) W(double f, double q) { double w = 2 * Math.PI * f / Rate; return (Math.Cos(w), Math.Sin(w) / (2 * q)); }
            public static Biquad Low(double f, double q = .707) { var (c, a) = W(f, q); return new Biquad((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + a, -2 * c, 1 - a); }
            public static Biquad High(double f, double q = .707) { var (c, a) = W(f, q); return new Biquad((1 + c) / 2, -1 - c, (1 + c) / 2, 1 + a, -2 * c, 1 - a); }
            public static Biquad Peak(double f, double db, double q) { var (c, a) = W(f, q); double g = Math.Pow(10, db / 40); return new Biquad(1 + a * g, -2 * c, 1 - a * g, 1 + a / g, -2 * c, 1 - a / g); }
            public static Biquad Shelf(double f, double db, bool high)
            {
                var (c, a) = W(f, .707); double g = Math.Pow(10, db / 40), s = 2 * Math.Sqrt(g) * a; if (high) return new Biquad(g * (g + 1 + (g - 1) * c + s), -2 * g * (g - 1 + (g + 1) * c), g * (g + 1 + (g - 1) * c - s), g + 1 - (g - 1) * c + s, 2 * (g - 1 - (g + 1) * c), g + 1 - (g - 1) * c - s);
                return new Biquad(g * (g + 1 - (g - 1) * c + s), 2 * g * (g - 1 - (g + 1) * c), g * (g + 1 - (g - 1) * c - s), g + 1 + (g - 1) * c + s, -2 * (g - 1 + (g + 1) * c), g + 1 + (g - 1) * c - s);
            }
            public static Biquad Band(double f, double q) { var (c, a) = W(f, q); return new Biquad(a, 0, -a, 1 + a, -2 * c, 1 - a); }
        }
        public static float[] Filter(float[] x, params Biquad[] f) { var y = new float[x.Length]; for (int i = 0; i < x.Length; i++) { float v = x[i]; for (int k = 0; k < f.Length; k++) v = f[k].Run(v); y[i] = v; } return y; }
        /// <summary>Gewichtung nach dem Gehör (ITU-R BS.1770).</summary>
        public static float[] Weigh(float[] x) => Filter(x, Biquad.Shelf(1500, 4, true), Biquad.High(38, .5));
        public static float Rms(float[] x, int a, int b) { a = Math.Max(0, a); b = Math.Min(x.Length, b); double s = 0; for (int i = a; i < b; i++) s += x[i] * (double)x[i]; return b > a ? (float)Math.Sqrt(s / (b - a)) : 0; }

        // ---------------------------------------------------------------- Fouriertransformation und Faltung
        public sealed class Fft
        {
            readonly int n; readonly int[] rev; readonly float[] cos, sin;
            public Fft(int n) { this.n = n; int bits = (int)Math.Log2(n); rev = new int[n]; for (int i = 0; i < n; i++) { int r = 0; for (int b = 0; b < bits; b++) if ((i >> b & 1) != 0) r |= 1 << (bits - 1 - b); rev[i] = r; } cos = new float[n / 2]; sin = new float[n / 2]; for (int i = 0; i < n / 2; i++) { cos[i] = (float)Math.Cos(2 * Math.PI * i / n); sin[i] = (float)Math.Sin(2 * Math.PI * i / n); } }
            public void Run(float[] re, float[] im, bool back)
            {
                for (int i = 0; i < n; i++) { int r = rev[i]; if (r > i) { (re[i], re[r]) = (re[r], re[i]); (im[i], im[r]) = (im[r], im[i]); } }
                for (int len = 2; len <= n; len <<= 1)
                {
                    int half = len / 2, step = n / len; for (int a = 0; a < n; a += len) for (int k = 0, t = 0; k < half; k++, t += step)
                        { float wr = cos[t], wi = back ? sin[t] : -sin[t]; int p = a + k, q = p + half; float xr = re[q] * wr - im[q] * wi, xi = re[q] * wi + im[q] * wr; re[q] = re[p] - xr; im[q] = im[p] - xi; re[p] += xr; im[p] += xi; }
                }
                if (back) { float s = 1f / n; for (int i = 0; i < n; i++) { re[i] *= s; im[i] *= s; } }
            }
        }
        /// <summary>Faltet eine Spur mit einem zweikanaligen Raumabdruck und mischt das Ergebnis zu L und R.</summary>
        public static void Convolve(float[] x, float[] hl, float[] hr, float[] outL, float[] outR, float gain)
        {
            int m = Math.Max(hl.Length, hr.Length), n = 4096; while (n < m * 2) n <<= 1; int hop = n - m; var fft = new Fft(n); var hre = new float[n]; var him = new float[n]; Array.Copy(hl, hre, hl.Length); Array.Copy(hr, him, hr.Length); fft.Run(hre, him, false);
            var re = new float[n]; var im = new float[n]; for (int a = 0; a < x.Length; a += hop)
            {
                bool any = false; Array.Clear(re); Array.Clear(im); int c = Math.Min(hop, x.Length - a); for (int i = 0; i < c; i++) { float v = x[a + i]; re[i] = v; any |= v != 0; } if (!any) continue; fft.Run(re, im, false);
                for (int i = 0; i < n; i++) { float r = re[i] * hre[i] - im[i] * him[i], q = re[i] * him[i] + im[i] * hre[i]; re[i] = r; im[i] = q; } fft.Run(re, im, true); int e = Math.Min(n, outL.Length - a); for (int i = 0; i < e; i++) { outL[a + i] += re[i] * gain; outR[a + i] += im[i] * gain; }
            }
        }
        /// <summary>Tonhöhe in Halbtönen: größte Selbstähnlichkeit nahe der erwarteten Schwingung, gemessen über mehrere Perioden.</summary>
        public static float Pitch(float[] x, int from, int count, float guess)
        {
            from = Math.Max(0, from); count = Math.Min(count, x.Length - from); if (count < 4096) return guess; float f = Hz(guess), period = Rate / f; int many = Math.Clamp((int)(count * .3f / period), 1, 24); double lag = period * many; int lo = (int)(lag * .958), hi = (int)(lag * 1.044) + 2, n = count - hi - 1; if (n < 1000) { many = 1; lag = period; lo = (int)(lag * .955); hi = (int)(lag * 1.047) + 2; n = count - hi - 1; if (n < 1000) return guess; }
            // Erst grob über eine Periode, damit die feine Suche nicht eine Schwingung danebengreift
            double Like(int d) { double s = 0, e = 0, g = 0; int st = n > 20000 ? 2 : 1; for (int i = 0; i < n; i += st) { float a = x[from + i], b = x[from + i + d]; s += a * b; e += b * b; g += a * a; } return s / Math.Sqrt(e * g + 1e-12); }
            int l1 = (int)(period * .95), h1 = (int)(period * 1.055) + 2; double best = -9; int at = 0; for (int d = l1; d <= h1; d++) { double v = Like(d); if (v > best) { best = v; at = d; } } if (many > 1) { double u0 = Like(at - 1), u1 = Like(at), u2 = Like(at + 1), uq = u0 - 2 * u1 + u2, mid = (at + (uq == 0 ? 0 : .5 * (u0 - u2) / uq)) * many, w = Math.Min(many * .3 + 2, period * .42); lo = (int)(mid - w); hi = (int)(mid + w) + 1; best = -9; for (int d = lo; d <= hi; d++) { double v = Like(d); if (v > best) { best = v; at = d; } } }
            double p0 = Like(at - 1), p1 = Like(at), p2 = Like(at + 1), q = p0 - 2 * p1 + p2, fine = at + (q == 0 ? 0 : .5 * (p0 - p2) / q); return 69 + 12 * (float)Math.Log2(Rate * many / fine / 440);
        }
    }
}
