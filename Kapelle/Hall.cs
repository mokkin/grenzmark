using System;
using System.Collections.Generic;

namespace Grenzmark.Kapelle
{
    /// <summary>
    /// Der Saal: Jedes Instrument steht an seinem Platz, seine ersten Rückwürfe kommen von Wänden, Boden und Decke, danach trägt ein
    /// gemeinsamer Nachhall, der in den Höhen schneller verklingt als in der Tiefe.
    /// </summary>
    sealed class Hall
    {
        readonly float w, d, h, live, dull, wet; readonly float[] tailL, tailR;
        /// <param name="ring">Nachhallzeit der Mitten in Sekunden</param><param name="wet">Anteil des Nachhalls, 1 = wie in drei Meter Abstand</param>
        public Hall(float width, float depth, float height, float ring, float wet, float live = .8f, float dull = 6500, int seed = 7) { w = width; d = depth; h = height; this.live = live; this.dull = dull; this.wet = wet; (tailL, tailR) = Tail(ring, seed); }

        /// <summary>Direkter Schall und frühe Rückwürfe für zwei Mikrofone, die nebeneinander stehen und leicht nach außen zeigen.</summary>
        public (float[] l, float[] r) Early(float angle, float far, int seed)
        {
            var dice = new Random(seed); const float c = 343, span = .11f; int n = (int)(span * Dsp.Rate) + 64; var parts = new float[2, 6][]; for (int m = 0; m < 2; m++) for (int b = 0; b < 6; b++) parts[m, b] = new float[n];
            float a = angle * MathF.PI / 180; double mx = w * .5, my = d * .28, mz = 1.8, sx = Math.Clamp(mx + far * Math.Sin(a), .4, w - .4), sy = Math.Clamp(my + far * Math.Cos(a), .4, d - .4), sz = 1.25; double first = far / c;
            for (int nx = -3; nx <= 3; nx++) for (int px = 0; px < 2; px++) for (int ny = -2; ny <= 2; ny++) for (int py = 0; py < 2; py++) for (int nz = -3; nz <= 3; nz++) for (int pz = 0; pz < 2; pz++)
                                {
                                    int bounce = Math.Abs(nx - px) + Math.Abs(nx) + Math.Abs(ny - py) + Math.Abs(ny) + Math.Abs(nz - pz) + Math.Abs(nz); if (bounce > 6) continue; double jig = bounce == 0 ? 0 : .12 + .1 * bounce;
                                    double x = (1 - 2 * px) * sx + 2 * nx * w + jig * (dice.NextDouble() * 2 - 1), y = (1 - 2 * py) * sy + 2 * ny * d + jig * (dice.NextDouble() * 2 - 1), z = (1 - 2 * pz) * sz + 2 * nz * h + jig * (dice.NextDouble() * 2 - 1); float keep = MathF.Pow(live, Math.Abs(nx - px) + Math.Abs(nx) + Math.Abs(ny - py) + Math.Abs(ny)) * MathF.Pow(live * .9f, Math.Abs(nz - pz) + Math.Abs(nz));
                                    for (int m = 0; m < 2; m++)
                                    {
                                        double ex = mx + (m == 0 ? -.09 : .09), dx = x - ex, dy = y - my, dz = z - mz, r = Math.Sqrt(dx * dx + dy * dy + dz * dz), t = r / c - first + .004; if (t >= span || t < 0) continue; double ax = (m == 0 ? -1 : 1) * Math.Sin(.9), ay = Math.Cos(.9), cos = (dx * ax + dy * ay) / r; float g = (float)((.55 + .45 * cos) * far / r) * keep; if (t > .06) g *= 1 - Dsp.Smooth((float)((t - .06) / (span - .06)));
                                        double pos = t * Dsp.Rate; int i0 = (int)pos; float fr = (float)(pos - i0); var o = parts[m, Math.Min(bounce, 5)]; for (int k = -7; k <= 8; k++) { double u = k - fr, wi = .5 + .5 * Math.Cos(Math.PI * Math.Clamp(u / 8, -1, 1)); if (i0 + k >= 0 && i0 + k < n) o[i0 + k] += g * (float)((Math.Abs(u) < 1e-6 ? 1 : Math.Sin(Math.PI * u) / (Math.PI * u)) * wi); }
                                    }
                                }
            var res = new float[2][]; float air = MathF.Exp(-6.2832f * dull / Dsp.Rate);
            for (int m = 0; m < 2; m++) { var sum = new float[n]; for (int b = 0; b < 6; b++) { var p = parts[m, b]; for (int k = 0; k < b; k++) { float y = 0; for (int i = 0; i < n; i++) { y += (1 - air) * (p[i] - y); p[i] = y; } } for (int i = 0; i < n; i++) sum[i] += p[i]; } res[m] = sum; }
            return (res[0], res[1]);
        }

        static (float[], float[]) Tail(float ring, int seed)
        {
            var dice = new Random(seed); int n = (int)(ring * 1.25f * Dsp.Rate); float[] f = { 90, 180, 360, 720, 1440, 2880, 5760, 11500 }, k = { 1.12f, 1.12f, 1.06f, 1, .9f, .72f, .48f, .28f }, g = { .8f, .95f, 1, 1, .95f, .82f, .6f, .35f }; var res = new float[2][];
            float Gauss() { double u = 1 - dice.NextDouble(), v = dice.NextDouble(); return (float)(Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v)); }
            var common = new float[n]; for (int i = 0; i < n; i++) common[i] = Gauss();
            for (int m = 0; m < 2; m++)
            {
                var own = new float[n]; for (int i = 0; i < n; i++) own[i] = Gauss(); var o = new float[n];
                for (int b = 0; b < f.Length; b++) { float same = f[b] < 150 ? .8f : f[b] < 300 ? .55f : f[b] < 500 ? .3f : 0, else_ = MathF.Sqrt(1 - same * same), fall = MathF.Exp(-6.9078f / (ring * k[b] * Dsp.Rate)), e = 1; var q1 = Dsp.Biquad.Band(f[b], 1.1); var q2 = Dsp.Biquad.Band(f[b], 1.1); for (int i = 0; i < n; i++) { o[i] += g[b] * e * q2.Run(q1.Run(same * common[i] + else_ * own[i])); e *= fall; } }
                for (int i = 0; i < n; i++) { float t = i / (float)Dsp.Rate; o[i] *= Dsp.Smooth((t - .012f) / .075f); if (i > n - 4000) o[i] *= (n - i) / 4000f; } res[m] = o;
            }
            double s = 0; for (int m = 0; m < 2; m++) foreach (var v in res[m]) s += v * (double)v; float norm = (float)(1 / Math.Sqrt(s / 2)); for (int m = 0; m < 2; m++) for (int i = 0; i < n; i++) res[m][i] *= norm; return (res[0], res[1]);
        }
        /// <summary>Nachhall über die Summe aller Instrumente.</summary>
        public void Ring(float[] send, float[] l, float[] r) => Dsp.Convolve(send, tailL, tailR, l, r, 1);
        public float Send(float far) => wet * far / 3;
        public float TailLength => tailL.Length / (float)Dsp.Rate;
    }

    /// <summary>Endfassung: gleiche Lautheit für alle Stücke, sanfte Begrenzung der Spitzen, sauberes Ende.</summary>
    static class Master
    {
        /// <summary>Lautheit nach BS.1770 mit Schwelle, in LUFS.</summary>
        public static float Loudness(float[] l, float[] r)
        {
            var a = Dsp.Weigh(l); var b = Dsp.Weigh(r); int win = (int)(.4f * Dsp.Rate), hop = win / 4; var e = new List<double>(); for (int i = 0; i + win <= a.Length; i += hop) { double s = 0; for (int k = 0; k < win; k++) s += a[i + k] * (double)a[i + k] + b[i + k] * (double)b[i + k]; e.Add(s / win); }
            double Mean(double gate) { double s = 0; int n = 0; foreach (var x in e) if (x > gate) { s += x; n++; } return n == 0 ? 1e-9 : s / n; } double first = Mean(Math.Pow(10, (-70 + .691) / 10)); return (float)(-.691 + 10 * Math.Log10(Mean(first * .1)));
        }
        /// <summary>
        /// Zieht am Pult leise Stellen etwas nach oben und laute etwas zurück, so langsam, dass man es nicht als Regeln hört:
        /// Ein Solo soll auch neben den Geräuschen des Spiels noch zu verstehen sein.
        /// </summary>
        static void Ride(float[] l, float[] r, float much, float tail)
        {
            var a = Dsp.Weigh(l); var b = Dsp.Weigh(r); int hop = Dsp.Rate / 2, win = Dsp.Rate * 3, n = l.Length, k = n / hop + 2; var sum = new double[n + 1]; for (int i = 0; i < n; i++) sum[i + 1] = sum[i] + a[i] * (double)a[i] + b[i] * (double)b[i]; var level = new float[k]; float mean = Loudness(l, r), held = 0;
            for (int i = 0; i < k; i++) { int c = i * hop, x = Math.Clamp(c - win / 2, 0, n - 1), y = Math.Clamp(c + win / 2, x + 1, n); if (c < n - (tail + 1) * Dsp.Rate) held = Math.Clamp(much * (mean - (float)(-.691 + 10 * Math.Log10((sum[y] - sum[x]) / (y - x) + 1e-12))), -3, 4); level[i] = held; }
            for (int i = 0; i < n; i++) { float q = i / (float)hop; int j = (int)q; float g = Dsp.Db(level[j] + (level[j + 1] - level[j]) * Dsp.Smooth(q - j)); l[i] *= g; r[i] *= g; }
        }
        public static void Finish(float[] l, float[] r, float lufs, float top, float tail)
        {
            Ride(l, r, .38f, tail); Rumble(l, r); Limit(l, r, lufs - Loudness(l, r), top); int n = l.Length, end = (int)(.6f * Dsp.Rate);
            for (int i = 0; i < n; i++) { float f = i > n - end ? (n - 1 - i) / (float)end : 1; f *= MathF.Min(1, i / 400f); l[i] *= f; r[i] *= f; }
        }
        /// <summary>Lautheit der lautesten 0,4 Sekunden in LUFS.</summary>
        public static float Loudest(float[] l, float[] r)
        {
            var a = Dsp.Weigh(l); var b = Dsp.Weigh(r); int win = (int)(.4f * Dsp.Rate); double s = 0, most = 1e-12; for (int i = 0; i < a.Length; i++) { s += a[i] * (double)a[i] + b[i] * (double)b[i]; if (i >= win) s -= a[i - win] * (double)a[i - win] + b[i - win] * (double)b[i - win]; most = Math.Max(most, s); } return (float)(-.691 + 10 * Math.Log10(most / win));
        }
        /// <summary>Endfassung eines kurzen Signals: Pegel nach der lautesten Stelle, sofortiger Beginn, kein stummes Ende.</summary>
        public static (float[] l, float[] r) Brief(float[] l, float[] r, float loud, float top)
        {
            Rumble(l, r); Limit(l, r, loud - Loudest(l, r), top); float peak = 0; for (int i = 0; i < l.Length; i++) peak = MathF.Max(peak, MathF.Max(MathF.Abs(l[i]), MathF.Abs(r[i]))); int from = 0, to = l.Length - 1;
            while (from < to && MathF.Max(MathF.Abs(l[from]), MathF.Abs(r[from])) < peak * .012f) from++; from = Math.Max(0, from - 130); while (to > from && MathF.Max(MathF.Abs(l[to]), MathF.Abs(r[to])) < peak * .002f) to--;
            int n = to - from + 1, end = Math.Min(n / 3, (int)(.12f * Dsp.Rate)); var a = new float[n]; var b = new float[n]; for (int i = 0; i < n; i++) { float f = MathF.Min(1, i / 90f) * (i > n - end ? .5f + .5f * MathF.Cos(MathF.PI * (i - n + end) / end) : 1); a[i] = l[from + i] * f; b[i] = r[from + i] * f; } return (a, b);
        }
        static void Rumble(float[] l, float[] r) { foreach (var x in new[] { l, r }) { var y = Dsp.Filter(x, Dsp.Biquad.High(34, .6)); Array.Copy(y, x, x.Length); } }
        /// <summary>Verstärkt um db und begrenzt vorausschauend auf top dB: Die Verstärkung sinkt schon kurz vor der Spitze und erholt sich langsam.</summary>
        static void Limit(float[] l, float[] r, float db, float top)
        {
            float g = Dsp.Db(db); int n = l.Length, look = 220; float lim = Dsp.Db(top), cur = 1; var need = new float[n]; for (int i = 0; i < n; i++) { l[i] *= g; r[i] *= g; float p = MathF.Max(MathF.Abs(l[i]), MathF.Abs(r[i])); need[i] = p > lim ? lim / p : 1; }
            var gain = new float[n]; float hold = 1; var q = new LinkedList<int>(); for (int i = 0; i < n; i++) { int j = i + look; if (j < n) { while (q.Count > 0 && need[q.Last.Value] >= need[j]) q.RemoveLast(); q.AddLast(j); } while (q.Count > 0 && q.First.Value < i) q.RemoveFirst(); hold = q.Count > 0 ? need[q.First.Value] : 1; cur = hold < cur ? cur + (hold - cur) * .03f : cur + (hold - cur) * .00012f; gain[i] = cur; }
            for (int i = 0; i < n; i++) { l[i] = Math.Clamp(l[i] * gain[i], -lim, lim); r[i] = Math.Clamp(r[i] * gain[i], -lim, lim); }
        }
    }
}
