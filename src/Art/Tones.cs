using System;
using System.Collections.Generic;

namespace Grenzmark.Art
{
    public enum Sfx { Click, Order, Chop, Dig, Clash, Bow, Boulder, Death, Collapse, Built, Ready, Research, Alarm, Capture, Win, Lose, Denied, Chat, Cannon, Bleat, Grunt, Chirp, Cricket, Trap, Ignite, Pour, Creak, Slam, Rumble, CaveIn, Flood, Mill, Oven, Brew, Tavern, Bell, Gloom,
        // Seefahrt
        Waves, Gull, Timber, Oars, Net, Splash, Embark, Mallet, Siphon, Blast, Sink }

    /// <summary>Eine Eigenschwingung eines Körpers: Frequenz, Nachklingzeit bis -60 dB, Stärke.</summary>
    struct Mode { public float F, T60, A; public Mode(float f, float t60, float a) { F = f; T60 = t60; A = a; } }

    /// <summary>
    /// Stereospur mit Klangerzeugern, die einen Vorgang nachrechnen statt einen Ton zu setzen: Schläge regen die vielen
    /// Eigenschwingungen eines Körpers an, Saiten laufen als Welle hin und her, Hörner und Stimmen klingen durch Resonanzen.
    /// </summary>
    sealed class Track
    {
        public const int Rate = Tones.Rate;
        public readonly float[] L, R;
        /// <summary>Lage im Raum für alles Folgende, -1 links bis 1 rechts.</summary>
        public float Pan;
        uint state;

        public Track(float seconds, uint seed) { L = new float[(int)(seconds * Rate)]; R = new float[L.Length]; state = seed * 2654435761u ^ 0x9E3779B9u; if (state == 0) state = 1; for (int i = 0; i < 8; i++) N(); }

        // ---------------------------------------------------------------- Zufall
        public float N() { state ^= state << 13; state ^= state >> 17; state ^= state << 5; return state / 2147483648f - 1; }
        public float U() => (N() + 1) * .5f;
        public float Between(float a, float b) => a + (b - a) * U();

        void Add(int i, float v) { if (i < 0 || i >= L.Length) return; L[i] += v * gl; R[i] += v * gr; }
        float gl = 1, gr = 1;
        void Aim() { float a = (Pan + 1) * MathF.PI / 4; gl = MathF.Cos(a) * 1.414f; gr = MathF.Sin(a) * 1.414f; }

        // ---------------------------------------------------------------- Körper
        /// <summary>Holz: wenige tiefe Schwingungen, hohe Anteile sterben sofort.</summary>
        public Mode[] Wood(float f0, int count, float t60)
        {
            var m = new Mode[count]; float[] bar = { 1, 2.76f, 5.4f, 8.93f };
            for (int i = 0; i < count; i++)
            {
                float f = i < 4 ? f0 * bar[i] * Between(.94f, 1.06f) : f0 * MathF.Pow(11, U()) * 1.2f;
                m[i] = new Mode(f, t60 / (1 + MathF.Pow(f / 800, 1.15f)), Between(.45f, 1) / (1 + MathF.Pow(f / 1000, 1.3f)));
            }
            return m;
        }
        /// <summary>Stein: dicht liegende Schwingungen, alle sehr kurz, dadurch keine erkennbare Tonhöhe.</summary>
        public Mode[] Stone(float low, float high, int count, float t60)
        {
            var m = new Mode[count];
            for (int i = 0; i < count; i++) { float f = low * MathF.Pow(high / low, (i + U()) / count); m[i] = new Mode(f, t60 * Between(.6f, 1.3f) / (1 + f / 4000), Between(.3f, 1) / MathF.Sqrt(1 + f / low)); }
            return m;
        }
        /// <summary>Eisen in der Hand: viele verstimmte Paare; Griff und Rüstung schlucken das Klingeln.</summary>
        public Mode[] Iron(float f0, int count, float t60)
        {
            var m = new Mode[count];
            for (int i = 0; i < count; i += 2)
            {
                float k = i / 2 + 1, f = f0 * MathF.Pow(k, 1.45f) * Between(.92f, 1.08f), a = Between(.4f, 1) / (1 + MathF.Pow(f / 2600, 2)), t = t60 * Between(.6f, 1.2f) / (1 + f / 2400);
                m[i] = new Mode(f, t, a); if (i + 1 < count) m[i + 1] = new Mode(f * Between(1.003f, 1.011f), t * .8f, a * .8f);
            }
            return m;
        }
        public Mode[] Skin(float f0, float t60)
        {
            float[] q = { 1, 1.59f, 2.14f, 2.3f, 2.65f, 2.92f, 3.5f, 4.2f }; var m = new Mode[q.Length];
            for (int i = 0; i < q.Length; i++) m[i] = new Mode(f0 * q[i] * Between(.98f, 1.02f), t60 / (1 + i * .55f), 1f / (1 + i * .8f));
            return m;
        }

        /// <summary>
        /// Ein Schlag. Die Berührung dauert contact Millisekunden: weich (lang) regt nur tiefe Schwingungen an, hart (kurz) auch hohe.
        /// rough rauht den Stoß auf, so wie Holzfasern oder Schmutz es tun.
        /// </summary>
        public void Strike(float at, float gain, float contact, float rough, Mode[] modes)
        {
            Aim(); int start = (int)(at * Rate), hit = Math.Max(3, (int)(contact * .001f * Rate)); var push = new float[hit]; float sum = 0;
            for (int i = 0; i < hit; i++) { float s = MathF.Sin(MathF.PI * (i + .5f) / hit); push[i] = s * s * (1 + rough * N()); sum += s * s; }
            for (int i = 0; i < hit; i++) push[i] /= sum;
            foreach (var m in modes)
            {
                if (m.F > 15000 || m.F < 20) continue;
                float r = MathF.Exp(-6.9078f / (m.T60 * Rate)), w = 2 * MathF.PI * m.F / Rate, a1 = 2 * r * MathF.Cos(w), a2 = r * r, y1 = 0, y2 = 0, g = MathF.Sin(w) * m.A * gain;
                int n = Math.Min(L.Length - start, hit + (int)(m.T60 * 1.3f * Rate));
                for (int i = 0; i < n; i++) { float y = a1 * y1 - a2 * y2 + (i < hit ? push[i] * g : 0); y2 = y1; y1 = y; Add(start + i, y); }
            }
        }
        /// <summary>Tiefer Stoß mit fallender Tonhöhe: Erschütterung des Bodens.</summary>
        public void Boom(float at, float f0, float f1, float tau, float gain, float drop = .05f)
        {
            Aim(); int start = (int)(at * Rate), n = (int)(tau * 7 * Rate); float ph = 0;
            for (int i = 0; i < n; i++) { float t = i / (float)Rate, f = f1 + (f0 - f1) * MathF.Exp(-t / drop); ph += 2 * MathF.PI * f / Rate; Add(start + i, gain * (1 - MathF.Exp(-t / .003f)) * MathF.Exp(-t / tau) * (MathF.Sin(ph) + .22f * MathF.Sin(2 * ph + .6f) + .09f * MathF.Sin(3 * ph))); }
        }
        /// <summary>Rauschen zwischen zwei Grenzfrequenzen, die sich über die Zeit bewegen dürfen.</summary>
        public void Hiss(float at, float len, float gain, Func<float, float> env, Func<float, float> low, Func<float, float> high)
        {
            Aim(); int start = (int)(at * Rate), n = (int)(len * Rate); var hp = new Svf(); var lp = new Svf(); var lp2 = new Svf();
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate; if ((i & 15) == 0) { hp.Set(low(t), .6f); float h = high(t); lp.Set(h, .6f); lp2.Set(h * 1.3f, .6f); }
                Add(start + i, gain * env(t) * MathF.Min(1, (n - i) / 200f) * lp2.Low(lp.Low(hp.High(N()))));
            }
        }
        /// <summary>Viele kleine Teilchen, anfangs dicht, dann immer seltener.</summary>
        public void Grains(float at, float len, int count, float thin, Action<float, float> one)
        { float keep = Pan; for (int i = 0; i < count; i++) { float u = MathF.Pow(U(), thin); Pan = Math.Clamp(keep + N() * .6f, -1, 1); one(at + u * len, (1 - u * .8f) * Between(.35f, 1)); } Pan = keep; }

        // ---------------------------------------------------------------- Saite
        /// <summary>Gezupfte Darmsaite: eine Welle läuft durch die Saite und verliert bei jedem Umlauf Höhen; der Korpus färbt.</summary>
        public void Pluck(float at, float f, float gain, float t60, float bright, bool pair = true)
        {
            Aim(); int start = (int)(at * Rate), n = Math.Min(L.Length - start, (int)(t60 * 1.2f * Rate)); if (n <= 0) return; var sum = new float[n];
            for (int s = 0; s < (pair ? 2 : 1); s++)
            {
                float g = f * (s == 0 ? 1 : 1.0022f), soft = .5f * (1 - bright), period = Rate / g - soft; int len = (int)period; float frac = period - len; var d = new float[len + 1];
                float lp = 0, dc = 0; for (int i = 0; i <= len; i++) { lp += (N() - lp) * (.12f + .5f * bright); d[i] = lp; dc += lp; } dc /= len + 1; for (int i = 0; i <= len; i++) d[i] -= dc;
                int pick = (int)(len * .19f); var e = new float[len + 1]; for (int i = 0; i <= len; i++) e[i] = d[i] - .8f * d[(i + len + 1 - pick) % (len + 1)];
                float rho = MathF.Pow(10, -3 / (g * t60)), x1 = 0; int p = 0;
                for (int i = 0; i < n; i++)
                {
                    float a = e[p], b = e[(p + 1) % (len + 1)], y = b * (1 - frac) + a * frac; sum[i] += a;
                    float z = rho * ((1 - soft) * y + soft * x1); x1 = y; e[p] = z; p = (p + 1) % (len + 1);
                }
            }
            var body = new[] { new Svf(118, 5), new Svf(215, 4), new Svf(390, 3), new Svf(720, 2) }; float[] w = { .5f, .7f, .5f, .3f }; var air = new Svf(3400, .6f);
            for (int i = 0; i < n; i++) { float x = sum[i], y = .55f * air.Low(x); for (int k = 0; k < 4; k++) y += w[k] * body[k].Band(x); Add(start + i, gain * y * MathF.Min(1, i / 40f) * MathF.Min(1, (n - i) / 2000f)); }
        }

        // ---------------------------------------------------------------- Fidel
        /// <summary>
        /// Gestrichene Darmsaite: Der Bogen zieht die Saite mit und lässt sie los (Sägezahnschwingung), das Rosshaar rauscht im Takt der Schwingung,
        /// der Holzkorpus hebt einige Lagen hervor. from = Ton, aus dem herübergeglitten wird (0 = neuer Bogenstrich).
        /// </summary>
        public void Bow(float at, float len, float f, float gain, float from = 0, float vibrato = 1, float bite = 1)
        {
            Aim(); int start = (int)(at * Rate), n = (int)((len + .1f) * Rate); float ph = U(), rate = Between(4.7f, 5.5f), drift = 0, aim = 0, press = 0, want = 0, hair = 0; var body = new[] { new Svf(275, 4.5f), new Svf(450, 5), new Svf(560, 4), new Svf(980, 3), new Svf(2350, 1.6f) }; float[] w = { .75f, .8f, .5f, .42f, .3f }; var top = new Svf(3600, .6f); var top2 = new Svf(4600, .6f); var rub = new Svf(2600, .7f); var low = new Svf(150, .7f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate; if ((i & 2047) == 0) { aim = N(); want = N(); } drift += (aim - drift) * .0003f; press += (want - press) * .0002f;
                float env = (from > 0 ? .55f + .45f * Smooth(t / .05f) : Smooth(t / (.05f + .05f * U0(len)))) * Smooth((len + .07f - t) / .13f) * (1 + .10f * press) * (.86f + .14f * MathF.Sin(MathF.PI * Math.Clamp(t / len, 0, 1))); if (env <= 0) continue;
                float cents = drift * 7 + vibrato * 15 * Smooth((t - .16f) / .4f) * MathF.Sin(6.2832f * rate * t) - (from > 0 ? 0 : 18 * MathF.Exp(-t / .02f)), g = f * MathF.Pow(2, cents / 1200); if (from > 0) g += (from - f) * MathF.Exp(-t / .016f);
                float d = g / Rate; ph += d; if (ph >= 1) ph -= 1; float saw = 2 * ph - 1; if (ph < d) { float x = ph / d; saw -= x + x - x * x - 1; } else if (ph > 1 - d) { float x = (ph - 1) / d; saw -= x * x + x + x + 1; }
                hair += (N() - hair) * .6f; float slip = ph < .16f ? 1 : .25f, src = low.High(saw) * .5f + rub.Band(hair) * slip * (.05f + .22f * MathF.Exp(-t / .035f) * (from > 0 ? .3f : 1)) * bite, y = .3f * src; for (int k = 0; k < 5; k++) y += w[k] * body[k].Band(src); Add(start + i, gain * env * top2.Low(top.Low(y)));
            }
        }
        static float U0(float len) => len > .6f ? 1 : 0;

        // ---------------------------------------------------------------- Blockflöte
        /// <summary>Holzflöte: weicher Grundton mit wenigen Obertönen, Anblasgeräusch, hörbarer Atem; das Beben kommt aus dem Luftdruck, kaum aus der Tonhöhe.</summary>
        public void Flute(float at, float len, float f, float gain, float from = 0)
        {
            Aim(); int start = (int)(at * Rate), n = (int)((len + .08f) * Rate); float ph = U() * 6.28f, rate = Between(4.4f, 5.2f), drift = 0, aim = 0; var a1 = new Svf(f * 1.05f, 3); var a2 = new Svf(MathF.Min(9000, f * 3.1f), 1.2f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate; if ((i & 2047) == 0) aim = N(); drift += (aim - drift) * .0003f; float env = (from > 0 ? .7f + .3f * Smooth(t / .03f) : Smooth(t / .045f)) * Smooth((len + .045f - t) / .07f); if (env <= 0) continue;
                float beat = Smooth((t - .22f) / .5f) * MathF.Sin(6.2832f * rate * t), air = env * (1 + .13f * beat + .05f * drift), cents = drift * 5 + 5 * beat - (from > 0 ? 0 : 22 * MathF.Exp(-t / .018f)), g = f * MathF.Pow(2, cents / 1200); if (from > 0) g += (from - f) * MathF.Exp(-t / .009f);
                ph += 6.2832f * g / Rate; if (ph > 6.2832f) ph -= 6.2832f; float hot = air * air, chiff = from > 0 ? 0 : MathF.Exp(-t / .022f), noise = N();
                float y = MathF.Sin(ph) + (.17f * hot + .25f * chiff) * MathF.Sin(2 * ph + .4f) + .10f * hot * MathF.Sin(3 * ph + 1.1f) + .03f * hot * MathF.Sin(4 * ph) + .02f * hot * MathF.Sin(5 * ph + .7f); Add(start + i, gain * (air * .8f * y + env * (a1.Band(noise) * (.10f + .5f * chiff) + a2.Band(noise) * (.030f + .14f * chiff))));
            }
        }

        // ---------------------------------------------------------------- Horn
        /// <summary>Drei Bläser, leicht verstimmt. Lauter heißt heller, der Ansatz rutscht von unten hinein, dazu Atem.</summary>
        public void Horn(float at, float len, float f, float gain, float force = 1, float fall = 0)
        {
            float keep = Pan; int n = (int)((len + .12f) * Rate), start = (int)(at * Rate);
            for (int v = 0; v < 3; v++)
            {
                Pan = Math.Clamp(keep + (v - 1) * .45f, -1, 1); Aim(); float cents = Between(-7, 7) + (v - 1) * 4, late = v * .017f + U() * .012f, rate = Between(4.3f, 5.2f), ph = U() * 6, drift = 0, aim = 0, noise = 0; var breath = new Svf(f * 3.2f, .8f);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate - late; if (t < 0) continue; if ((i & 1023) == 0) aim = N(); drift += (aim - drift) * .0004f;
                    float env = Smooth(t / .085f) * Smooth((len + .06f - t) / .16f) * (1 - .18f * Smooth((t - .1f) / .5f) + .1f * Smooth((t - len * .5f) / len)); if (env <= 0) continue;
                    float tune = cents + drift * 9 - 75 * MathF.Exp(-t / .028f) + 11 * Smooth((t - .3f) / .5f) * MathF.Sin(6.2832f * rate * t) - fall * Smooth((t - len * .55f) / (len * .5f));
                    float g = f * MathF.Pow(2, tune / 1200); ph += 6.2832f * g / Rate; if (ph > 6.2832f) ph -= 6.2832f;
                    float y = 0, loud = env * force, step = .30f + .42f * loud, a = 1;
                    for (int k = 1; k <= 14; k++) { float h = k * g; if (h > 5200) break; y += a * (.55f + 1.1f * Bell(h, 430, 300) + .35f * Bell(h, 1250, 500)) * MathF.Sin(k * ph + k * k * .35f); a *= step + .16f / k; }
                    noise = breath.Band(N()); Add(start + i, gain * env * (.33f * y + noise * (.05f + .35f * MathF.Exp(-t / .03f))));
                }
            }
            Pan = keep;
        }
        static float Bell(float x, float at, float width) { x = (x - at) / width; return MathF.Exp(-x * x); }
        public static float Smooth(float x) { x = x < 0 ? 0 : x > 1 ? 1 : x; return x * x * (3 - 2 * x); }

        // ---------------------------------------------------------------- Stimme
        /// <summary>Stimme: unregelmäßige Pulse der Stimmlippen und Atem laufen durch die Resonanzen des Mundraums.</summary>
        public void Voice(float at, float len, float gain, Func<float, float> pitch, Func<float, float> env, Func<float, float[]> mouth, float breath, float jitter)
        {
            Aim(); int start = (int)(at * Rate), n = (int)(len * Rate); float ph = 0, wob = 1, prev = 0, amp = 1; var band = new Svf[4]; for (int k = 0; k < 4; k++) band[k] = new Svf(); var top = new Svf(3800, .6f); float[] width = { 5, 9, 11, 12 }, level = { 1, .62f, .3f, .14f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate; if ((i & 31) == 0) { var f = mouth(t); for (int k = 0; k < 4; k++) band[k].Set(f[k], width[k] * .8f); }
                ph += pitch(t) * wob / Rate; if (ph >= 1) { ph -= 1; wob = 1 + jitter * N(); amp = 1 + jitter * 2 * N(); }
                float open = ph < .42f ? .5f - .5f * MathF.Cos(MathF.PI * ph / .42f) : ph < .6f ? MathF.Cos(MathF.PI * .5f * (ph - .42f) / .18f) : 0;
                float x = (open - prev) * 9 * amp + breath * N() * (.35f + open) * .5f; prev = open; float y = 0; for (int k = 0; k < 4; k++) y += level[k] * band[k].Band(x);
                Add(start + i, gain * env(t) * top.Low(y));
            }
        }
        /// <summary>Pfeifton eines Vogels: gleitende Tonhöhe, weiche Kanten, etwas Luft.</summary>
        public void Whistle(float at, float len, float gain, Func<float, float> pitch, float second = .05f)
        {
            Aim(); int start = (int)(at * Rate), n = (int)(len * Rate); float ph = 0, rough = 0;
            for (int i = 0; i < n; i++) { float u = i / (float)n; ph += 6.2832f * pitch(u) / Rate; rough += (N() - rough) * .02f; float e = MathF.Sin(MathF.PI * MathF.Pow(u, .7f)); Add(start + i, gain * e * e * (1 + rough * 1.6f) * (MathF.Sin(ph) + second * MathF.Sin(2 * ph))); }
        }

        /// <summary>Schrei eines Seevogels: viele Obertöne aus enger Kehle, rau durch schnelles Flattern der Stimmhäute.</summary>
        public void Cry(float at, float len, float gain, Func<float, float> pitch, float harsh)
        {
            Aim(); int start = (int)(at * Rate), n = (int)(len * Rate); float ph = 0, jitter = 0, flutter = Between(52, 74), wob = U() * 6; var a = new Svf(1550, 2.2f); var b = new Svf(2850, 2.6f); var c = new Svf(4300, 2);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, u = i / (float)n, f = pitch(u); jitter += (N() - jitter) * .05f; float rough = harsh * Smooth((u - .1f) / .3f), beat = MathF.Sin(6.2832f * flutter * t + wob); ph += f * (1 + rough * (.018f * beat + .05f * jitter)) / Rate; if (ph > 1) ph -= 1;
                float x = 0; for (int k = 1; k <= 8 && k * f < 9500; k++) x += MathF.Sin(6.2832f * k * ph + k * .7f) / MathF.Pow(k, .7f); x = x * (1 + .45f * rough * beat) + rough * .55f * N(); float e = Smooth(u / .09f) * Smooth((1 - u) / .28f);
                Add(start + i, gain * e * (.75f * a.Band(x) + .6f * b.Band(x) + .22f * c.Band(x)));
            }
        }
        /// <summary>Trockenes Holz auf Holz: Es haftet, ruckt los und haftet wieder. from und to = Rucke je Sekunde am Anfang und am Ende.</summary>
        public void Groan(float at, float len, float gain, float from, float to, Mode[] body, float contact = 1.1f)
        {
            for (float u = 0; u < len;) { float q = u / len, rate = from + (to - from) * q; Strike(at + u, gain * MathF.Sin(MathF.PI * MathF.Pow(q, .8f)) * Between(.55f, 1), contact, .5f, body); u += Between(.8f, 1.2f) / rate; }
        }
        /// <summary>Tropfen und Blasen: jede ist ein kurzer Pfiff, der beim Aufsteigen höher wird.</summary>
        public void Bubbles(float at, float len, int count, float thin, float gain, float low, float high)
        { Grains(at, len, count, thin, (a, g) => { float f = low * MathF.Pow(high / low, U()), up = Between(1.2f, 1.8f); Whistle(a, Between(.02f, .06f), g * gain, u => f * (1 + (up - 1) * u), .03f); }); }

        // ---------------------------------------------------------------- Raum und Abschluss
        /// <summary>
        /// Raumklang als Faltung mit einem diffusen, dunkler werdenden Nachhall. Feste Verzögerungen (der übliche Kunsthall) würden
        /// bei kurzen Schlägen selbst metallisch klingeln, Rauschen kann das nicht. wet ist das Verhältnis Hall zu Direktschall.
        /// </summary>
        public void Space(float t60, float wet, float damp = 3200)
        {
            // Lange Stücke werden abschnittsweise gefaltet, kurze am Stück
            int n = L.Length, len = Math.Min(n, (int)(t60 * 1.15f * Rate)), size = 1; while (size < n + len && size < 262144) size <<= 1; int hop = size >= n + len ? n : size - len; var hr = new float[size]; var hi = new float[size]; double energy = 0;
            for (int side = 0; side < 2; side++)
            {
                var h = side == 0 ? hr : hi; var lp = new Svf(); var hp = new Svf(140, .6f);
                for (int i = 0; i < len; i++) { float t = i / (float)Rate; if ((i & 63) == 0) lp.Set(damp * (.35f + 1.1f * MathF.Exp(-t / (t60 * .28f))), .6f); h[i] = hp.High(lp.Low(N())) * Smooth((t - .004f) / .022f) * MathF.Exp(-6.9078f * t / t60); }
                for (int k = 0; k < 6; k++) { int at = (int)(Rate * (.007f + .008f * k + .006f * U())); float g = (U() < .5f ? -1 : 1) * 3.2f / (1 + k * .5f); for (int i = 0; i < 40; i++) if (at + i < len) h[at + i] += g * .06f * (1 - MathF.Cos(6.2832f * i / 40)); }     // Boden, Wände, Bäume in der Nähe
                for (int i = 0; i < len; i++) energy += h[i] * h[i];
            }
            float norm = 1.15f * wet * MathF.Sqrt(damp / (Rate * .5f)) / MathF.Sqrt((float)energy * .5f); Fft(hr, hi, false); var outL = new float[n]; var outR = new float[n]; var xr = new float[size]; var xi = new float[size]; var yr = new float[size]; var yi = new float[size];
            for (int from = 0; from < n; from += hop)
            {
                int part = Math.Min(hop, n - from); Array.Clear(xr, 0, size); Array.Clear(xi, 0, size); for (int i = 0; i < part; i++) { float l = L[from + i], r = R[from + i]; xr[i] = l * .72f + r * .28f; xi[i] = r * .72f + l * .28f; }
                Fft(xr, xi, false);
                for (int k = 0; k < size; k++)
                {   // zwei reelle Signale stecken in einer komplexen Folge: trennen, je Seite falten, wieder zusammensetzen
                    int m = (size - k) & size - 1; float ar = (xr[k] + xr[m]) * .5f, ai = (xi[k] - xi[m]) * .5f, br = (xi[k] + xi[m]) * .5f, bi = (xr[m] - xr[k]) * .5f, cr = (hr[k] + hr[m]) * .5f, ci = (hi[k] - hi[m]) * .5f, dr = (hi[k] + hi[m]) * .5f, di = (hr[m] - hr[k]) * .5f;
                    float pr = ar * cr - ai * ci, pi = ar * ci + ai * cr, qr = br * dr - bi * di, qi = br * di + bi * dr; yr[k] = pr - qi; yi[k] = pi + qr;
                }
                Fft(yr, yi, true); for (int i = 0; i < size && from + i < n; i++) { outL[from + i] += yr[i]; outR[from + i] += yi[i]; }
            }
            for (int i = 0; i < n; i++) { L[i] += norm * outL[i]; R[i] += norm * outR[i]; }
        }
        static void Fft(float[] re, float[] im, bool back)
        {
            int n = re.Length; for (int i = 1, j = 0; i < n; i++) { int bit = n >> 1; for (; (j & bit) != 0; bit >>= 1) j ^= bit; j ^= bit; if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); } }
            for (int len = 2; len <= n; len <<= 1)
            {
                int half = len / 2; var c = new float[half]; var s = new float[half]; for (int k = 0; k < half; k++) { double a = (back ? 2 : -2) * Math.PI * k / len; c[k] = (float)Math.Cos(a); s[k] = (float)Math.Sin(a); }
                for (int i = 0; i < n; i += len) for (int k = 0; k < half; k++) { int a = i + k, b = a + half; float x = re[b] * c[k] - im[b] * s[k], y = re[b] * s[k] + im[b] * c[k]; re[b] = re[a] - x; im[b] = im[a] - y; re[a] += x; im[a] += y; }
            }
            if (back) for (int i = 0; i < n; i++) { re[i] /= n; im[i] /= n; }
        }
        public void Dull(float hz) { foreach (var d in new[] { L, R }) { var a = new Svf(hz, .6f); var b = new Svf(hz * 1.4f, .6f); for (int i = 0; i < d.Length; i++) d[i] = b.Low(a.Low(d[i])); } }
        /// <summary>Später, leiser und dumpfer wiederkehrender Schall ferner Wände und Waldränder.</summary>
        public void Echo(params (float at, float gain, float hz)[] list)
        {
            var dl = (float[])L.Clone(); var dr = (float[])R.Clone(); bool flip = false;
            foreach (var (at, gain, hz) in list) { int o = (int)(at * Rate); var a = new Svf(hz, .55f); var a2 = new Svf(hz, .55f); var b = new Svf(hz, .55f); var b2 = new Svf(hz, .55f); for (int i = 0; i + o < L.Length; i++) { L[i + o] += gain * a2.Low(a.Low(flip ? dr[i] : dl[i])) * (flip ? .7f : 1); R[i + o] += gain * b2.Low(b.Low(flip ? dl[i] : dr[i])) * (flip ? 1 : .7f); } flip = !flip; }
        }
        public void Drive(float k) { float s = 1 / MathF.Tanh(k); for (int i = 0; i < L.Length; i++) { L[i] = MathF.Tanh(L[i] * k) * s; R[i] = MathF.Tanh(R[i] * k) * s; } }

        /// <summary>Bringt die Spur auf Lautheit (dB, lauteste 50 ms, etwa wie das Ohr gewichtet), rundet Spitzen ab, schneidet Stille weg.</summary>
        public float[] Finish(float db)
        {
            int n = L.Length, win = Rate / 20; foreach (var d in new[] { L, R }) { var hp = new Svf(32, .7f); for (int i = 0; i < n; i++) d[i] = hp.High(d[i]); }
            var ear = new Svf(170, .5f); double acc = 0, best = 0; var q = new float[n]; for (int i = 0; i < n; i++) { float m = (L[i] + R[i]) * .5f, h = .3f * m + .7f * ear.High(m); q[i] = h * h; acc += q[i]; if (i >= win) acc -= q[i - win]; if (acc > best) best = acc; }
            float g = MathF.Pow(10, db / 20) / MathF.Sqrt((float)(best / win) + 1e-12f), top = 0; int end = 0;
            for (int i = 0; i < n; i++) { L[i] = Round(L[i] * g); R[i] = Round(R[i] * g); top = MathF.Max(top, MathF.Max(MathF.Abs(L[i]), MathF.Abs(R[i]))); }
            for (int i = 0; i < n; i++) if (MathF.Abs(L[i]) > top * .0012f || MathF.Abs(R[i]) > top * .0012f) end = i; end = Math.Min(n, end + 1);
            var o = new float[end * 2]; int fade = Math.Min(end / 3, Rate / 25); for (int i = 0; i < end; i++) { float e = i >= end - fade ? .5f + .5f * MathF.Cos(MathF.PI * (i - end + fade + 1) / fade) : 1; o[i * 2] = L[i] * e; o[i * 2 + 1] = R[i] * e; }
            return o;
        }
        static float Round(float x) { float a = MathF.Abs(x); return a < .6f ? x : MathF.Sign(x) * (.6f + .32f * MathF.Tanh((a - .6f) / .32f)); }
    }

    /// <summary>Filter mit verstellbarer Grenzfrequenz (Tief-, Hoch- und Bandpass in einem).</summary>
    sealed class Svf
    {
        float g, k, a1, a2, a3, s1, s2;
        public Svf() { }
        public Svf(float hz, float q) { Set(hz, q); }
        public void Set(float hz, float q) { g = MathF.Tan(MathF.PI * Math.Clamp(hz, 10, 20000) / Tones.Rate); k = 1 / q; a1 = 1 / (1 + g * (g + k)); a2 = g * a1; a3 = g * a2; }
        void Step(float x, out float v1, out float v2) { float v3 = x - s2; v1 = a1 * s1 + a2 * v3; v2 = s2 + a2 * s1 + a3 * v3; s1 = 2 * v1 - s1; s2 = 2 * v2 - s2; }
        public float Low(float x) { Step(x, out _, out float l); return l; }
        public float High(float x) { Step(x, out float b, out float l); return x - k * b - l; }
        public float Band(float x) { Step(x, out float b, out _); return b * k; }
    }

    /// <summary>Alle Geräusche des Spiels, jedes in mehreren Fassungen. Es gibt keine Audiodateien.</summary>
    public static class Tones
    {
        public const int Rate = 44100;
        public static int Variants(Sfx s)
        {
            switch (s)
            {
                case Sfx.Clash: return 9; case Sfx.Chop: case Sfx.Dig: case Sfx.Bow: case Sfx.Death: case Sfx.Chirp: return 7; case Sfx.Click: case Sfx.Order: return 5;
                case Sfx.Creak: return 5; case Sfx.Boulder: case Sfx.Bleat: case Sfx.Grunt: case Sfx.Cricket: case Sfx.Rumble: return 4; case Sfx.Cannon: case Sfx.Collapse: case Sfx.Ready: case Sfx.Trap: case Sfx.Pour: case Sfx.Slam: return 3; case Sfx.Mill: case Sfx.Oven: case Sfx.Brew: return 4;
                case Sfx.Waves: case Sfx.Gull: case Sfx.Timber: case Sfx.Oars: case Sfx.Mallet: return 6; case Sfx.Net: case Sfx.Splash: case Sfx.Embark: return 4; case Sfx.Siphon: return 3; case Sfx.Blast: case Sfx.Sink: return 2; case Sfx.Tavern: return 5; case Sfx.Ignite: case Sfx.Built: case Sfx.CaveIn: case Sfx.Flood: return 2; default: return 1;
            }
        }
        const float D3 = 146.83f, E3 = 164.81f, Fis3 = 185, F3 = 174.61f, G3 = 196, A3 = 220, H3 = 246.94f, Cis4 = 277.18f, D4 = 293.66f, Fis4 = 369.99f, A4 = 440, A2 = 110, C3 = 130.81f, B2 = 116.54f, G2 = 98, D2 = 73.42f;
        static Func<float, float> Fall(float tau, float rise = .001f) => t => (1 - MathF.Exp(-t / rise)) * MathF.Exp(-t / tau);
        static Func<float, float> At(float hz) => _ => hz;

        /// <summary>Stereo, abwechselnd links und rechts, 44,1 kHz.</summary>
        public static float[] Render(Sfx s, int v)
        {
            uint seed = (uint)((int)s * 97 + v * 7 + 11); Track t;
            switch (s)
            {
                // ------------------------------------------------ Bedienung: Holz und Laute, leise und kurz
                case Sfx.Click: t = new Track(.35f, seed); t.Strike(0, 1, 1.1f, .2f, t.Wood(t.Between(420, 540), 6, .045f)); t.Boom(0, 190, 150, .012f, .35f); t.Space(.25f, .25f, 2600); return t.Finish(-30);
                case Sfx.Order: t = new Track(.8f, seed); t.Pluck(.012f, new[] { D3, E3, Fis3, G3, A3 }[v], .8f, .5f, .35f); t.Strike(0, .3f, 1.6f, .4f, t.Wood(t.Between(280, 340), 5, .04f)); t.Space(.4f, .3f, 2600); return t.Finish(-27);
                case Sfx.Denied: t = new Track(.6f, seed); t.Strike(0, 1, 3, .3f, t.Wood(135, 6, .09f)); t.Strike(.115f, .8f, 3, .3f, t.Wood(118, 6, .1f)); t.Space(.3f, .25f, 2000); return t.Finish(-23);
                case Sfx.Chat: t = new Track(1, seed); t.Pluck(0, D4, .7f, .7f, .4f); t.Pluck(.09f, A4, .55f, .7f, .4f); t.Space(.5f, .3f, 3000); return t.Finish(-26);

                // ------------------------------------------------ Arbeit
                case Sfx.Chop:
                    t = new Track(1.1f, seed); t.Strike(0, 1, 1.5f, .5f, t.Wood(t.Between(150, 215), 10, .13f)); t.Boom(0, 118, 74, .035f, .3f); t.Hiss(0, .07f, 1.5f, Fall(.011f), At(900), At(4300)); t.Strike(0, .45f, .5f, .7f, t.Wood(t.Between(640, 880), 8, .05f));
                    t.Strike(.001f, .16f, .5f, .2f, t.Iron(t.Between(820, 1050), 6, .035f));
                    t.Grains(.05f, .3f, 5, 1.3f, (a, g) => t.Strike(a, g * .1f, .7f, .5f, t.Wood(t.Between(620, 1500), 4, .03f))); t.Dull(6500); t.Space(.55f, .34f, 2800); return t.Finish(-18);
                case Sfx.Dig:
                    t = new Track(1.1f, seed); t.Strike(0, .9f, .45f, .6f, t.Stone(520, 5200, 18, .055f)); t.Boom(0, 165, 96, .028f, .4f); t.Strike(.0006f, .2f, .5f, .2f, t.Iron(t.Between(560, 700), 8, .09f));
                    t.Hiss(.004f, .22f, .22f, Fall(.05f, .004f), At(500), u => 3800 - 9000 * u); t.Grains(.035f, .42f, 16, 1.6f, (a, g) => t.Strike(a, g * .13f, .4f, .6f, t.Stone(t.Between(900, 1700), 5200, 6, .018f))); t.Dull(6200); t.Space(.5f, .3f, 3000); return t.Finish(-20);

                // ------------------------------------------------ Kampf
                case Sfx.Clash:
                    t = new Track(1.3f, seed);
                    if (v % 3 == 0)            // Klinge auf Klinge
                    {
                        t.Strike(0, .9f, .3f, .3f, t.Iron(t.Between(390, 520), 30, .3f)); t.Strike(.0016f, .8f, .35f, .3f, t.Iron(t.Between(560, 720), 24, .2f)); float hz = t.Between(65, 105);
                        t.Hiss(.003f, .13f, .8f, u => MathF.Exp(-u / .045f) * (.55f + .45f * MathF.Sin(6.2832f * hz * u)), At(1300), At(5200)); t.Boom(0, 210, 120, .03f, .28f);
                    }
                    else if (v % 3 == 1)       // Hieb auf den Holzschild
                    {
                        t.Strike(0, 1, 1.8f, .4f, t.Wood(t.Between(125, 175), 10, .15f)); t.Boom(0, 130, 82, .045f, .3f); t.Strike(.0005f, .5f, .45f, .3f, t.Iron(t.Between(480, 620), 14, .12f)); t.Hiss(0, .08f, 1.1f, Fall(.015f), At(650), At(3600));
                    }
                    else                       // Treffer auf Rüstung und Kettenhemd
                    {
                        t.Hiss(0, .12f, .7f, Fall(.026f, .002f), At(110), At(1500)); t.Boom(0, 150, 85, .04f, .25f); t.Strike(0, .7f, .55f, .4f, t.Iron(t.Between(290, 380), 18, .11f));
                        t.Grains(.004f, .13f, 13, 1.4f, (a, g) => t.Strike(a, g * .22f, .3f, .3f, t.Iron(t.Between(1400, 2400), 6, .035f)));
                    }
                    t.Dull(6800); t.Space(.6f, .34f, 2900); return t.Finish(-17.5f);
                case Sfx.Bow:
                    t = new Track(.9f, seed); { float whirr = t.Between(42, 60); t.Pluck(0, t.Between(84, 112), .5f, .16f, .3f, false); t.Strike(0, .4f, 1.4f, .3f, t.Wood(t.Between(210, 300), 6, .05f));
                    t.Hiss(.006f, .3f, .55f, u => Track.Smooth(u / .02f) * MathF.Exp(-u / .075f) * (.8f + .2f * MathF.Sin(6.2832f * whirr * u)), u => 420 + 500 * MathF.Exp(-u / .05f), u => 1500 + 2100 * MathF.Exp(-u / .06f)); } t.Space(.45f, .28f, 3000); return t.Finish(-22);
                case Sfx.Boulder:
                    t = new Track(2.2f, seed); t.Boom(0, 96, 41, .15f, 1); t.Boom(0, 170, 90, .06f, .5f); t.Hiss(0, .6f, 1.5f, Fall(.085f, .002f), At(45), u => 190 + 1700 * MathF.Exp(-u / .06f)); t.Strike(0, .7f, 2.4f, .6f, t.Stone(210, 2600, 16, .07f));
                    t.Grains(.05f, 1.05f, 26, 1.5f, (a, g) => t.Strike(a, g * .17f, 1, .6f, t.Stone(t.Between(320, 1100), 3600, 7, .028f))); t.Hiss(.04f, 1.2f, .2f, u => Track.Smooth(u / .07f) * MathF.Exp(-u / .32f), At(420), At(2400)); t.Space(.9f, .4f, 2300); return t.Finish(-15.5f);
                case Sfx.Cannon:
                    t = new Track(4, seed); t.Hiss(0, .006f, 1.4f, Fall(.0016f, .0002f), At(200), At(7000)); t.Hiss(0, 1.9f, 3.2f, u => (1 - MathF.Exp(-u / .0008f)) * (MathF.Exp(-u / .055f) + .2f * MathF.Exp(-u / .38f)), At(34), u => 180 + 2400 * MathF.Exp(-u / .04f));
                    t.Boom(0, 88, 33, .24f, 1.3f, .07f); t.Boom(0, 190, 78, .085f, .9f, .04f); t.Drive(1.7f); t.Strike(.07f, .22f, 2.5f, .5f, t.Wood(t.Between(120, 160), 8, .14f)); t.Strike(.19f, .14f, 2.5f, .5f, t.Wood(t.Between(150, 190), 8, .12f));
                    t.Echo((.23f, .26f, 900), (.41f, .19f, 700), (.68f, .13f, 520), (1.08f, .09f, 380)); t.Space(2.1f, .42f, 1500); return t.Finish(-13);
                case Sfx.Death:
                {
                    t = new Track(1.5f, seed); float len = t.Between(.26f, .4f), from = t.Between(135, 185), size = t.Between(.94f, 1.08f); float[] m = new float[4], a = { 690, 1180, 2450, 3400 }, o = { 440, 880, 2300, 3300 };
                    t.Voice(0, len + .08f, 1.1f, u => from * (1 + .1f * MathF.Sin(MathF.PI * MathF.Min(1, u / (len * .4f)))) * (1 - .42f * Track.Smooth(u / len)), u => Track.Smooth(u / .03f) * Track.Smooth((len + .08f - u) / .16f), u => { float q = Track.Smooth(u / len); for (int k = 0; k < 4; k++) m[k] = (a[k] + (o[k] - a[k]) * q) * size; return m; }, .5f, .035f);
                    float fall = len - .02f; t.Boom(fall, 112, 62, .06f, .5f); t.Hiss(fall, .2f, .8f, Fall(.04f, .004f), At(70), At(700)); t.Grains(fall, .22f, 7, 1.2f, (q, g) => t.Strike(q, g * .06f, .7f, .4f, t.Iron(t.Between(700, 1500), 4, .05f)));
                    t.Dull(4800); t.Space(.6f, .32f, 2600); return t.Finish(-20);
                }
                case Sfx.Collapse:
                    t = new Track(4, seed); t.Hiss(0, 3, 1.5f, u => Track.Smooth(u / .12f) * MathF.Exp(-u / .75f) * (.75f + .25f * MathF.Sin(u * 17 + 3 * MathF.Sin(u * 5))), At(38), u => 130 + 240 * MathF.Exp(-u / .6f)); t.Hiss(.1f, 3.2f, .32f, u => Track.Smooth(u / .4f) * MathF.Exp(-u / .85f), At(480), At(2600));
                    t.Grains(0, .95f, 9, 1, (a, g) => { t.Strike(a, g, 1.1f, .9f, t.Wood(t.Between(85, 260), 11, .2f)); t.Hiss(a, .05f, g * .5f, Fall(.01f), At(900), At(4200)); });
                    t.Grains(.1f, 2.1f, 48, 1.5f, (a, g) => { if (t.U() < .5f) t.Strike(a, g * .5f, 1.8f, .6f, t.Wood(t.Between(140, 520), 7, .1f)); else t.Strike(a, g * .45f, 1.5f, .7f, t.Stone(t.Between(200, 700), 3200, 9, .05f)); }); for (int i = 0; i < 5; i++) t.Boom(.05f + i * .27f + t.U() * .15f, 105, t.Between(44, 62), .11f, t.Between(.4f, .8f));
                    t.Dull(6000); t.Space(1.1f, .42f, 2200); return t.Finish(-15.5f);

                // ------------------------------------------------ Meldungen: Laute, Trommel, Hörner
                case Sfx.Trap:
                    // Reisig bricht, dann der dumpfe Aufschlag in der Grube
                    t = new Track(2.4f, seed); t.Grains(0, .34f, 16, .8f, (a, g) => t.Strike(a, g * .5f, .8f, .5f, t.Wood(t.Between(420, 1500), 7, .035f))); t.Hiss(0, .5f, .35f, Fall(.12f, .02f), At(700), At(3600)); t.Boom(.36f, 120, 52, .1f, .9f); t.Strike(.37f, .7f, 1.6f, .7f, t.Wood(t.Between(130, 190), 9, .12f));
                    t.Grains(.38f, 1.1f, 18, 1.6f, (a, g) => t.Strike(a, g * .16f, 1, .6f, t.Stone(t.Between(400, 1200), 3200, 6, .022f))); t.Dull(5200); t.Space(.8f, .34f, 2400); return t.Finish(-18);
                case Sfx.Ignite:
                    // Auflodern und Knistern
                    t = new Track(4.2f, seed); t.Hiss(0, 3.6f, 1.5f, u => Track.Smooth(u / .22f) * (.45f + .55f * MathF.Exp(-u / .5f)) * Track.Smooth((3.6f - u) / 1.2f) * (.8f + .2f * MathF.Sin(u * 23 + 3 * MathF.Sin(u * 7))), At(60), u => 260 + 700 * MathF.Exp(-u / .4f)); t.Hiss(.02f, 3.4f, .16f, u => Track.Smooth(u / .3f) * Track.Smooth((3.4f - u) / 1.4f), At(900), At(3800));
                    t.Grains(.15f, 3.7f, 60, 1.1f, (a, g) => { t.Pan = t.Between(-.7f, .7f); t.Strike(a, g * .2f, .5f, .5f, t.Wood(t.Between(900, 2600), 5, .012f)); }); t.Dull(6400); t.Space(.8f, .3f, 2600); return t.Finish(-19);
                case Sfx.Pour:
                    // Schwerer Guss, dann Zischen und Dampf
                    t = new Track(3, seed); t.Strike(0, .3f, 1.4f, .5f, t.Iron(t.Between(210, 260), 9, .35f)); t.Hiss(.1f, .9f, 1, u => Track.Smooth(u / .1f) * MathF.Exp(-u / .28f) * (.7f + .3f * MathF.Sin(u * 41 + 4 * MathF.Sin(u * 13))), At(150), At(900)); t.Boom(.3f, 130, 62, .07f, .5f);
                    t.Hiss(.32f, 2.4f, .5f, u => Track.Smooth(u / .05f) * MathF.Exp(-u / .55f), At(1400), At(6200)); t.Grains(.34f, 1.8f, 30, 1.4f, (a, g) => t.Hiss(a, .03f, g * .22f, Fall(.007f), At(1800), At(5200))); t.Dull(6600); t.Space(.8f, .32f, 2800); return t.Finish(-19);
                // ------------------------------------------------ Belagerung
                case Sfx.Creak:
                    // Schwere Räder auf weichem Boden, dazu hakt und löst sich die trockene Achse im Holz
                    {
                        t = new Track(2.6f, seed); float hub = t.Between(6, 9), to = t.Between(1.6f, 1.9f); t.Hiss(0, to + .3f, 1.5f, u => Track.Smooth(u / .25f) * Track.Smooth((to + .3f - u) / .5f) * (.62f + .38f * MathF.Sin(u * hub + MathF.Sin(u * 2.3f))), At(42), u => 210 + 60 * MathF.Sin(u * 5)); t.Grains(.1f, to, 14, 1, (a, g) => t.Strike(a, g * .16f, 2.2f, .7f, t.Wood(t.Between(90, 240), 7, .07f)));
                        for (int c = 0; c < 2 + v % 2; c++)
                        {
                            float at = .12f + c * t.Between(.5f, .7f), len = t.Between(.26f, .48f), low = t.Between(26, 40), high = low * t.Between(1.5f, 2.2f), loud = t.Between(.5f, 1); var axle = t.Wood(t.Between(190, 330), 14, .055f); t.Pan = t.Between(-.25f, .25f);
                            for (float u = 0; u < len;) { float q = u / len; t.Strike(at + u, loud * .15f * MathF.Sin(MathF.PI * MathF.Pow(q, .7f)) * t.Between(.7f, 1), .9f, .5f, axle); u += t.Between(.88f, 1.12f) / (low + (high - low) * MathF.Sin(MathF.PI * .8f * q)); }
                        }
                        t.Pan = 0; t.Dull(3600); t.Space(.6f, .3f, 2300); return t.Finish(-24);
                    }
                case Sfx.Slam:
                    // Seile rauschen aus, dann schlagen die Bohlen auf die Mauerkrone
                    t = new Track(2.6f, seed); t.Hiss(0, .16f, .4f, u => Track.Smooth(u / .12f), At(500), At(2600)); t.Strike(.13f, 1, 2.6f, .6f, t.Wood(t.Between(72, 92), 14, .3f)); t.Strike(.131f, .7f, 1.2f, .6f, t.Wood(t.Between(170, 230), 10, .14f)); t.Boom(.13f, 112, 47, .12f, .9f); t.Strike(.133f, .4f, 1, .6f, t.Stone(300, 3200, 14, .05f)); t.Strike(.14f, .16f, .6f, .3f, t.Iron(t.Between(300, 380), 10, .16f));
                    t.Strike(.29f, .34f, 2.2f, .6f, t.Wood(t.Between(80, 100), 10, .2f)); t.Grains(.16f, .9f, 16, 1.6f, (a, g) => t.Strike(a, g * .13f, .8f, .6f, t.Stone(t.Between(500, 1300), 3600, 6, .02f))); t.Dull(5200); t.Space(.9f, .36f, 2400); return t.Finish(-16.5f);
                case Sfx.Rumble:
                    // Grollen im Boden: dumpfe Schläge tief unten, Erde rieselt nach
                    t = new Track(2.4f, seed); t.Hiss(0, 1.9f, 1.6f, u => Track.Smooth(u / .35f) * MathF.Exp(-u / .7f) * (.7f + .3f * MathF.Sin(u * 21 + 2 * MathF.Sin(u * 7))), At(46), At(260)); for (int i = 0; i < 3 + v % 2; i++) { float at = .08f + i * t.Between(.3f, .42f); t.Boom(at, 104, t.Between(48, 60), .07f, t.Between(.25f, .45f)); t.Strike(at, .5f, 3, .7f, t.Stone(t.Between(170, 220), 1200, 10, .08f)); }
                    t.Dull(1500); t.Grains(.25f, 1.5f, 20, 1.2f, (a, g) => t.Hiss(a, .05f, g * .1f, Fall(.012f, .003f), At(500), At(2100))); t.Space(1, .4f, 1300); return t.Finish(-20);
                case Sfx.CaveIn:
                    // Der Boden gibt nach: tiefer Stoß, die Mauer rutscht nach, Steine poltern
                    t = new Track(5, seed); t.Hiss(0, 4.2f, 2, u => Track.Smooth(u / .3f) * MathF.Exp(-u / 1.05f) * (.75f + .25f * MathF.Sin(u * 15 + 3 * MathF.Sin(u * 4))), At(32), u => 110 + 300 * MathF.Exp(-MathF.Abs(u - .45f) / .5f)); t.Boom(.3f, 92, 30, .34f, 1.3f, .12f); t.Boom(.55f, 120, 44, .16f, .8f); t.Boom(.98f, 100, 40, .15f, .6f); t.Hiss(.35f, 3.8f, .4f, u => Track.Smooth(u / .25f) * MathF.Exp(-u / .95f), At(380), At(2400));
                    t.Grains(.32f, 2.6f, 58, 1.7f, (a, g) => t.Strike(a, g * .5f, 1.8f, .7f, t.Stone(t.Between(170, 620), 3000, 10, .06f))); t.Grains(.25f, .8f, 7, 1, (a, g) => t.Strike(a, g * .6f, 1.4f, .8f, t.Wood(t.Between(95, 230), 10, .16f))); t.Dull(5600); t.Space(1.4f, .44f, 2000); return t.Finish(-14.5f);
                case Sfx.Flood:
                    // Wasser schießt aus dem Mundloch, gluckert und läuft ab
                    t = new Track(4.2f, seed); t.Boom(0, 130, 58, .1f, .6f); t.Hiss(0, 3.6f, 1, u => Track.Smooth(u / .09f) * (.35f + .65f * MathF.Exp(-u / .7f)) * Track.Smooth((3.6f - u) / 1.6f) * (.75f + .25f * MathF.Sin(u * 19 + 4 * MathF.Sin(u * 6.3f))), u => 190 + 60 * MathF.Sin(u * 9), u => 1500 + 2300 * MathF.Exp(-u / .5f)); t.Hiss(.02f, 1.6f, .3f, u => Track.Smooth(u / .04f) * MathF.Exp(-u / .4f), At(1700), At(6000));
                    t.Grains(.12f, 3.1f, 46, .9f, (a, g) => { float f = t.Between(230, 820), up = t.Between(1.25f, 1.8f); t.Whistle(a, t.Between(.03f, .075f), g * .16f, u => f * (1 + (up - 1) * u), .03f); }); t.Dull(6200); t.Space(.8f, .34f, 2600); return t.Finish(-18);
                // ------------------------------------------------ Versorgung
                case Sfx.Mill:
                    // Hölzerne Kammräder greifen ineinander, darunter mahlt der Stein
                    {
                        t = new Track(2.3f, seed); float beat = t.Between(.19f, .23f), low = t.Between(120, 150), high = t.Between(230, 290); t.Hiss(0, 1.8f, 1.1f, u => Track.Smooth(u / .3f) * Track.Smooth((1.8f - u) / .5f) * (.62f + .38f * MathF.Sin(6.2832f * u / (beat * 4))), At(90), u => 620 + 160 * MathF.Sin(6.2832f * u / (beat * 4)));
                        for (int i = 0; i < 7; i++) { float at = .1f + i * beat + t.Between(-.008f, .008f), g = (i % 4 == 0 ? 1 : .62f) * t.Between(.8f, 1); t.Pan = t.Between(-.2f, .2f); t.Strike(at, g, 2.4f, .6f, t.Wood(low * t.Between(.97f, 1.03f), 9, .09f)); t.Strike(at + beat * t.Between(.42f, .5f), g * .3f, 1.6f, .5f, t.Wood(high * t.Between(.95f, 1.05f), 7, .05f)); }
                        t.Pan = 0; t.Dull(3000); t.Space(.5f, .3f, 2200); return t.Finish(-25);
                    }
                case Sfx.Oven:
                    // Der Schieber schabt über den Stein, die Laibe rutschen herunter, das Feuer knistert
                    {
                        t = new Track(2.4f, seed); float push = t.Between(.42f, .55f), rasp = t.Between(21, 29); t.Hiss(.02f, push + .1f, .9f, u => Track.Smooth(u / .1f) * Track.Smooth((push + .1f - u) / .12f) * (.72f + .28f * MathF.Sin(6.2832f * rasp * u + 2 * MathF.Sin(u * 17))), At(420), u => 1500 + 900 * u / push);
                        t.Strike(push + .06f, .8f, 3.5f, .6f, t.Wood(t.Between(140, 175), 8, .08f)); for (int i = 0; i < 2 + v % 2; i++) t.Hiss(push + .1f + i * t.Between(.09f, .13f), .09f, .5f, Fall(.022f, .004f), At(90), At(620)); if (v % 2 == 0) t.Hiss(push + .55f, .3f, .55f, u => Track.Smooth(u / .08f) * Track.Smooth((.3f - u) / .12f) * (.7f + .3f * MathF.Sin(6.2832f * rasp * u)), At(450), At(1700));
                        t.Grains(0, 2, 24, 1, (a, g) => t.Strike(a, g * .09f, .5f, .5f, t.Wood(t.Between(800, 2300), 5, .012f))); t.Hiss(0, 2.1f, .25f, u => Track.Smooth(u / .3f) * Track.Smooth((2.1f - u) / .7f), At(70), At(420)); t.Dull(4600); t.Space(.5f, .3f, 2500); return t.Finish(-26);
                    }
                case Sfx.Brew:
                    // Das Rührholz zieht durch die Würze, dicke Blasen steigen auf
                    {
                        t = new Track(2.6f, seed); float turn = t.Between(.85f, 1.05f); t.Hiss(0, 2.2f, .8f, u => Track.Smooth(u / .3f) * Track.Smooth((2.2f - u) / .6f) * (.3f + .7f * MathF.Pow(.5f - .5f * MathF.Cos(6.2832f * u / turn), 2)), u => 170 + 50 * MathF.Sin(u * 9), u => 700 + 420 * (.5f - .5f * MathF.Cos(6.2832f * u / turn)));
                        t.Grains(.05f, 2, 34, 1, (a, g) => { float f = t.Between(120, 380), up = t.Between(1.3f, 1.9f); t.Whistle(a, t.Between(.03f, .08f), g * .3f, u => f * (1 + (up - 1) * u), .03f); }); t.Strike(turn * .55f, .3f, 3, .5f, t.Wood(t.Between(170, 230), 7, .07f)); if (v % 2 == 1) t.Strike(turn * 1.5f, .24f, 3, .5f, t.Wood(t.Between(190, 250), 7, .06f)); t.Dull(3400); t.Space(.5f, .3f, 2200); return t.Finish(-26);
                    }
                case Sfx.Tavern:
                    // Krüge klopfen aufs Holz, gedämpfte Stimmen, dazu ein paar Töne auf der Laute
                    {
                        t = new Track(5.2f, seed); float[] m = new float[4]; float[][] vowel = { new[] { 640f, 1100, 2400, 3300 }, new[] { 420f, 1750, 2500, 3400 }, new[] { 460f, 850, 2350, 3300 }, new[] { 330f, 1950, 2600, 3500 }, new[] { 540f, 1500, 2450, 3400 } };
                        for (int who = 0; who < 3; who++)
                        {
                            t.Pan = who - 1; float size = t.Between(.92f, 1.1f), deep = who == 1 ? t.Between(165, 195) : t.Between(98, 128), at = .1f + who * t.Between(.7f, 1.2f); for (int k = 0; k < 7; k++) { float len = t.Between(.11f, .24f), from = deep * t.Between(.92f, 1.18f); var a = vowel[(int)(t.U() * 4.99f)]; var o = vowel[(int)(t.U() * 4.99f)]; t.Voice(at, len + .06f, .5f, u => from * (1 - .16f * u / len), u => Track.Smooth(u / .035f) * Track.Smooth((len + .06f - u) / .07f), u => { float q = Track.Smooth(u / len); for (int i = 0; i < 4; i++) m[i] = (a[i] + (o[i] - a[i]) * q) * size; return m; }, .35f, .02f); at += len + (t.U() < .25f ? t.Between(.3f, .6f) : t.Between(.02f, .07f)); if (at > 4.2f) break; }
                        }
                        t.Dull(1250); t.Pan = 0; foreach (float a in new[] { t.Between(.3f, .7f), t.Between(1.6f, 2.3f), t.Between(3, 3.7f) }) { t.Pan = t.Between(-.6f, .6f); t.Strike(a, .55f, 1.5f, .5f, t.Wood(t.Between(330, 430), 7, .06f)); t.Strike(a + .012f, .25f, 2.4f, .5f, t.Wood(t.Between(170, 210), 7, .08f)); }
                        // Kleine Wendungen in D, jede Fassung eine andere
                        float[][] tune = { new[] { D4, E3 * 2, Fis4, A4, Fis4, D4 }, new[] { A3, D4, E3 * 2, D4, H3, A3 }, new[] { Fis4, E3 * 2, D4, A3, D4 }, new[] { D4, Fis4, G3 * 2, Fis4, E3 * 2, D4 }, new[] { A3, H3, Cis4, D4, A3, D4 } }; t.Pan = .25f; float s2 = .27f, start = t.Between(.5f, .9f); for (int i = 0; i < tune[v].Length; i++) t.Pluck(start + s2 * (i + (i > 2 ? .5f : 0)), tune[v][i], i % 3 == 0 ? .34f : .26f, 1.3f, .42f); t.Pluck(start, D3, .3f, 1.8f, .35f); t.Pluck(start + s2 * 3.5f, A2, .26f, 1.8f, .35f);
                        t.Dull(5200); t.Space(.7f, .36f, 2400); return t.Finish(-26);
                    }
                case Sfx.Bell:
                    // Glöckchen am Tor: zwei Anschläge mit den Teiltönen einer gegossenen Glocke, weich und nicht zu lang
                    {
                        t = new Track(3.6f, seed); foreach (var (at, g) in new[] { (0f, .8f), (.36f, 1f) })
                        {
                            float f = 523.25f; var bell = new[] { new Mode(f * .5f, 2.6f, .5f), new Mode(f, 2, .7f), new Mode(f * 1.004f, 1.9f, .35f), new Mode(f * 1.19f, 1.5f, .45f), new Mode(f * 1.5f, 1.1f, .22f), new Mode(f * 2, 1.2f, .4f), new Mode(f * 2.006f, 1.1f, .2f), new Mode(f * 2.67f, .6f, .14f), new Mode(f * 3.02f, .45f, .1f), new Mode(f * 4.1f, .3f, .05f) }; t.Strike(at, g, 1.8f, .2f, bell); t.Strike(at, g * .1f, .8f, .4f, t.Iron(1500, 5, .03f));
                        }
                        t.Dull(4200); t.Space(1.3f, .42f, 2600); return t.Finish(-24);
                    }
                case Sfx.Gloom: t = new Track(3.6f, seed); t.Strike(0, .8f, 4.5f, .3f, t.Skin(70, .6f)); t.Pluck(.05f, A3, .5f, 1.8f, .35f); t.Pluck(.42f, F3, .5f, 1.9f, .32f); t.Pluck(.84f, D3, .55f, 2.6f, .3f); t.Pluck(.86f, A2, .4f, 2.6f, .3f); t.Strike(.84f, .6f, 5, .3f, t.Skin(62, .7f)); t.Dull(3200); t.Space(1.4f, .42f, 2100); return t.Finish(-21);
                case Sfx.Built:
                    t = new Track(3, seed); foreach (var (a, g) in new[] { (0f, .8f), (.2f, 1f) }) { t.Strike(a, g, 1.3f, .4f, t.Wood(t.Between(235, 275), 9, .1f)); t.Strike(a, g * .12f, .5f, .2f, t.Iron(880, 6, .06f)); }
                    { float[] c = v == 0 ? new[] { D3, A3, D4, Fis4 } : new[] { G3, D4, H3 * 2, D4 * 2 }; for (int i = 0; i < c.Length; i++) { t.Pan = -.3f + i * .2f; t.Pluck(.44f + i * .042f, c[i], .6f, 2.1f, .5f); } } t.Space(.9f, .34f, 3000); return t.Finish(-20);
                case Sfx.Ready:
                    t = new Track(2, seed); t.Strike(0, .9f, 3, .3f, t.Skin(98, .32f)); t.Strike(.15f, .6f, 2.6f, .3f, t.Skin(98, .3f)); { float[] c = v == 0 ? new[] { A3, D4 } : v == 1 ? new[] { D3, A3 } : new[] { G3, D4 }; t.Pluck(.03f, c[0], .5f, 1.1f, .45f); t.Pluck(.18f, c[1], .5f, 1.3f, .45f); } t.Space(.8f, .32f, 2800); return t.Finish(-21.5f);
                case Sfx.Research:
                    t = new Track(4, seed); { float[] c = { D3, A3, D4, Fis4, A4 }; for (int i = 0; i < c.Length; i++) { t.Pan = -.4f + i * .2f; t.Pluck(i * .15f, c[i], .6f, 2.6f, .5f); } t.Pan = 0; t.Pluck(.76f, D3, .5f, 3, .45f); t.Pluck(.79f, D4 * 2, .3f, 2.2f, .5f); } t.Space(1.4f, .42f, 3000); return t.Finish(-19.5f);
                case Sfx.Alarm: t = new Track(3.6f, seed); t.Horn(0, .5f, 155.6f, 1, 1.1f); t.Horn(.68f, 1.15f, 155.6f, 1.1f, 1.2f, 130); t.Echo((.31f, .12f, 900), (.55f, .07f, 700)); t.Space(1.9f, .5f, 2200); return t.Finish(-16.5f);
                case Sfx.Capture: t = new Track(3.8f, seed); t.Strike(0, .9f, 4, .3f, t.Skin(74, .6f)); t.Horn(0, .34f, D3, .9f, .9f); t.Strike(.42f, 1, 4, .3f, t.Skin(74, .7f)); t.Horn(.42f, 1.25f, A3, 1); t.Horn(.44f, 1.2f, D3, .6f, .8f); t.Space(1.7f, .46f, 2400); return t.Finish(-16.5f);
                case Sfx.Win:
                    t = new Track(7, seed); void Chord(float at, float len, float force, params float[] f) { for (int i = 0; i < f.Length; i++) { t.Pan = f.Length == 1 ? 0 : -.5f + i / (f.Length - 1f); t.Horn(at + i * .008f, len, f[i], .62f, force); } t.Pan = 0; t.Strike(at, 1, 4, .3f, t.Skin(D2, .8f)); }
                    Chord(0, .42f, .9f, D3, A3, D4); Chord(.5f, .2f, .9f, D3, A3, D4); Chord(.74f, .42f, .95f, G2, G3, D4); Chord(1.24f, .5f, 1, A2, E3, Cis4); Chord(1.86f, 2.3f, 1.1f, D3, A3, D4, Fis4); for (int i = 0; i < 9; i++) t.Strike(1.86f + i * .085f, .25f + i * .05f, 3.5f, .3f, t.Skin(D2 * 1.5f, .4f)); t.Strike(2.66f, 1.1f, 4.5f, .3f, t.Skin(D2, 1.1f)); t.Space(2.1f, .48f, 2600); return t.Finish(-15);
                case Sfx.Lose:
                    t = new Track(7.5f, seed); void Low(float at, float len, float force, params float[] f) { for (int i = 0; i < f.Length; i++) { t.Pan = -.5f + i / (f.Length - 1f); t.Horn(at + i * .012f, len, f[i], .62f, force, 12); } t.Pan = 0; t.Strike(at, 1, 5, .3f, t.Skin(62, 1)); }
                    Low(0, .85f, .7f, D3, F3, A3); Low(1, .85f, .65f, C3, E3, G3); Low(2, .85f, .6f, B2, D3, F3); Low(3, 2.2f, .5f, A2, D3, F3); t.Dull(2600); t.Space(2.4f, .52f, 1700); return t.Finish(-16);

                // ------------------------------------------------ Seefahrt
                case Sfx.Waves:
                    // Eine Welle läuft auf: erst das Rollen, dann bricht der Kamm von einer Seite zur anderen, zuletzt sickert das Wasser knisternd in den Sand
                    {
                        t = new Track(8, seed); float crest = t.Between(1.3f, 1.9f), hush = t.Between(1, 1.5f), dir = v % 2 == 0 ? 1 : -1;
                        t.Hiss(0, crest + 4.6f, 1.7f, u => Track.Smooth(u / crest) * MathF.Exp(-MathF.Max(0, u - crest) / .55f), At(38), u => 130 + 210 * Track.Smooth(u / crest));
                        for (int k = 0; k < 7; k++) { t.Pan = dir * (k / 3f - 1) * .85f; float a = crest - .28f + k * t.Between(.07f, .12f), top = t.Between(3000, 4600), g = t.Between(.5f, .9f); t.Hiss(a, 3, g, u => Track.Smooth(u / .16f) * (.72f * MathF.Exp(-u / .34f) + .28f * MathF.Exp(-u / hush)), u => 240 + 500 * u, u => 900 + top * MathF.Exp(-u / .7f)); }
                        for (int k = 0; k < 3; k++) { t.Pan = k - 1; float ph = t.U() * 6; t.Hiss(crest + .5f, 4.2f, .17f, u => Track.Smooth(u / .7f) * MathF.Exp(-u / 1.15f) * (.8f + .2f * MathF.Sin(u * 5 + ph)), At(1500), At(6200)); }
                        t.Pan = 0; t.Bubbles(crest + .7f, 3.6f, 60, 1.2f, .035f, 700, 2600); t.Dull(6000); t.Space(1.1f, .3f, 2600); return t.Finish(-27);
                    }
                case Sfx.Gull:
                    // Möwen: einzelne Rufe, das lange Lachen, zwei Vögel durcheinander
                    {
                        t = new Track(4.2f, seed); float f = t.Between(980, 1180), at = 0; t.Pan = t.N() * .5f;
                        void Call(float len, float g, float k) { float a = f * k; t.Cry(at, len, g, u => a * (.82f + .55f * Track.Smooth(u / .22f) - .62f * Track.Smooth((u - .3f) / .8f)), .8f); at += len; }
                        if (v < 2) { Call(t.Between(.34f, .46f), 1, 1); at += t.Between(.12f, .3f); if (v == 1) Call(t.Between(.4f, .55f), .8f, .95f); }
                        else if (v < 4) { Call(.42f, .8f, .94f); at += .1f; for (int i = 0; i < 6 + v; i++) { Call(.15f - .004f * i, 1 - .07f * i, 1.1f - .012f * i); at += .055f + .004f * i; } }
                        else { Call(.3f, .8f, 1); at += .1f; t.Pan = -t.Pan; Call(.36f, .55f, 1.16f); at -= .1f; t.Pan = -t.Pan; Call(.44f, .7f, .92f); }
                        t.Dull(5000); t.Space(1.4f, .8f, 2900); return t.Finish(-31);
                    }
                case Sfx.Timber:
                    // Der Rumpf arbeitet in den Wellen: Planken ächzen, ein Tau spannt sich, Wasser gluckst an der Bordwand
                    {
                        t = new Track(4, seed); var hull = t.Wood(t.Between(105, 140), 16, .16f); var beam = t.Wood(t.Between(210, 300), 14, .09f); float a = t.Between(.1f, .3f), l = t.Between(.7f, 1.05f), low = t.Between(13, 19); t.Pan = -.25f; t.Groan(a, l, .22f, low, low * t.Between(1.5f, 2.1f), hull, 1.8f); t.Pan = .3f; t.Groan(a + l * .7f, l * .6f, .12f, low * 2.4f, low * 1.5f, beam);
                        if (v % 2 == 1) t.Groan(a + l * 1.6f, .35f, .08f, 55, 88, t.Wood(520, 10, .05f), .7f);
                        for (int k = 0; k < 3; k++) { t.Pan = t.Between(-.7f, .7f); float at = .2f + k * t.Between(.55f, .8f), len = t.Between(.35f, .6f); t.Hiss(at, len, .32f, u => MathF.Sin(MathF.PI * MathF.Min(1, u / len)), At(170), u => 520 + 700 * MathF.Sin(MathF.PI * u / len)); t.Bubbles(at + .1f, .5f, 7, 1, .09f, 230, 700); }
                        t.Pan = 0; t.Dull(3600); t.Space(.5f, .28f, 2300); return t.Finish(-28);
                    }
                case Sfx.Oars:
                    // Riemen tauchen ein, ziehen durch, Tropfen fallen zurück; dazu ruckt das Holz in den Dollen
                    {
                        t = new Track(2.4f, seed); for (int k = 0; k < 6; k++) { t.Pan = (k % 2 == 0 ? -1 : 1) * t.Between(.2f, .8f); float at = .06f + t.U() * .09f; t.Strike(at - .03f, .28f, 2.4f, .6f, t.Wood(t.Between(170, 260), 8, .06f)); t.Hiss(at, .5f, .5f, u => Track.Smooth(u / .05f) * MathF.Exp(-u / .13f), u => 260 + 300 * u, u => 1500 + 1400 * MathF.Exp(-u / .1f)); }
                        t.Pan = 0; t.Hiss(.12f, .8f, .5f, u => MathF.Sin(MathF.PI * MathF.Min(1, u / .75f)), At(120), At(760)); t.Groan(.2f, .4f, .06f, 34, 52, t.Wood(t.Between(300, 380), 10, .05f)); t.Bubbles(.3f, 1.3f, 30, 1.3f, .07f, 700, 2400); t.Dull(5200); t.Space(.45f, .26f, 2600); return t.Finish(-28);
                    }
                case Sfx.Net:
                    // Das volle Netz kommt über die Bordwand: Wasser strömt heraus, Fische zappeln auf den Planken
                    {
                        t = new Track(2.8f, seed); t.Hiss(0, 1.1f, .9f, u => Track.Smooth(u / .18f) * MathF.Exp(-u / .36f), At(300), u => 1500 + 1900 * MathF.Exp(-u / .3f)); t.Bubbles(.1f, 1.5f, 40, 1.3f, .1f, 500, 2300); t.Strike(.5f, .5f, 5, .6f, t.Wood(t.Between(130, 165), 9, .1f));
                        for (float at = .62f; at < 1.7f; at += t.Between(.05f, .16f)) { t.Pan = t.Between(-.4f, .4f); t.Strike(at, .24f * (2 - at), 1.6f, .8f, t.Wood(t.Between(260, 420), 7, .03f)); t.Hiss(at, .04f, .2f * (2 - at), Fall(.009f), At(900), At(3600)); }
                        t.Pan = 0; t.Dull(5000); t.Space(.45f, .28f, 2700); return t.Finish(-25);
                    }
                case Sfx.Splash:
                    // Einschlag: dumpfer Schlag, die Wassersäule steigt und prasselt zurück
                    {
                        t = new Track(3.4f, seed); float big = t.Between(.85f, 1.15f); t.Boom(0, 150, 48, .11f * big, 1, .06f); t.Hiss(0, 1.5f, 1.5f, u => Track.Smooth(u / .012f) * (.6f * MathF.Exp(-u / .07f) + .4f * MathF.Exp(-u / .42f)), u => 90 + 260 * u, u => 900 + 3300 * MathF.Exp(-u / .22f)); t.Bubbles(.05f, .7f, 12, 1, .3f, 140, 460);
                        for (int k = 0; k < 3; k++) { t.Pan = k - 1; float late = .42f + .1f * k; t.Hiss(late, 1.7f, .5f, u => Track.Smooth(u / .2f) * MathF.Exp(-u / .36f), At(700), At(4600)); } t.Pan = 0; t.Bubbles(.55f, 1.6f, 70, 1.4f, .07f, 700, 2800); t.Dull(6200); t.Space(1, .34f, 2700); return t.Finish(-18.5f);
                    }
                case Sfx.Embark:
                    // Schritte auf hohlen Planken, etwas Eisen klirrt
                    {
                        t = new Track(2.4f, seed); int steps = 5 + v % 2; float at = 0, pace = t.Between(.2f, .26f); for (int i = 0; i < steps; i++) { t.Pan = -.4f + .8f * i / steps; float g = t.Between(.7f, 1); t.Strike(at, g, 2.6f, .7f, t.Wood(t.Between(120, 165), 11, .13f)); t.Boom(at, 118, 76, .03f, .12f * g); t.Hiss(at, .05f, .4f * g, Fall(.01f), At(500), At(3000)); t.Strike(at + .035f, .45f * g, 1.4f, .7f, t.Wood(t.Between(260, 380), 8, .05f)); if (i % 2 == v % 2) t.Grains(at, .1f, 4, 1.2f, (x, q) => t.Strike(x, q * .05f, .5f, .4f, t.Iron(t.Between(900, 1900), 5, .05f))); at += pace * t.Between(.88f, 1.12f); }
                        t.Pan = 0; t.Groan(.2f, .5f, .05f, 24, 36, t.Wood(270, 10, .07f)); t.Dull(4400); t.Space(.4f, .28f, 2400); return t.Finish(-24);
                    }
                case Sfx.Mallet:
                    // Der Kalfaterer treibt Werg in die Fuge: Holzhammer auf breitem Eisen, dahinter schwingt der hohle Rumpf
                    {
                        t = new Track(1.5f, seed); var chest = t.Wood(t.Between(125, 160), 12, .2f); int hits = 2 + v % 3; float at = 0; for (int i = 0; i < hits; i++) { float g = i == hits - 1 ? 1 : t.Between(.6f, .85f); t.Strike(at, 1 * g, .8f, .4f, t.Wood(t.Between(470, 560), 9, .07f)); t.Strike(at, .14f * g, 2.4f, .4f, chest); t.Strike(at + .0005f, .3f * g, .45f, .2f, t.Iron(t.Between(1050, 1300), 8, .1f)); t.Hiss(at, .04f, .5f * g, Fall(.006f), At(900), At(4600)); at += t.Between(.17f, .22f); }
                        t.Dull(5200); t.Space(.6f, .34f, 2700); return t.Finish(-23);
                    }
                case Sfx.Siphon:
                    // Griechisches Feuer: Luft wird durch das Bronzerohr gepresst, dann faucht und grollt der Strahl
                    {
                        t = new Track(3, seed); float puff = t.Between(11, 15); t.Hiss(0, .16f, .5f, u => Track.Smooth(u / .1f), At(700), At(3800)); t.Hiss(.08f, 1.5f, 2.1f, u => Track.Smooth(u / .05f) * Track.Smooth((1.25f - u) / .75f) * (.74f + .26f * MathF.Sin(u * puff * 6.2832f + 3 * MathF.Sin(u * 29))), At(52), u => 420 + 900 * MathF.Exp(-u / .5f));
                        for (int k = 0; k < 2; k++) { t.Pan = k * 1.4f - .7f; float ph = t.U() * 6; t.Hiss(.1f, 1.4f, .5f, u => Track.Smooth(u / .06f) * MathF.Exp(-u / .42f) * (.8f + .2f * MathF.Sin(u * 47 + ph)), At(700), u => 2600 + 1400 * MathF.Exp(-u / .2f)); }
                        t.Pan = 0; t.Boom(.08f, 104, 58, .16f, .7f, .1f); t.Grains(.4f, 2.1f, 42, 1.1f, (a, g) => { t.Pan = t.Between(-.7f, .7f); t.Strike(a, g * .16f, .5f, .5f, t.Wood(t.Between(800, 2400), 5, .012f)); }); t.Pan = 0; t.Dull(5600); t.Space(.9f, .32f, 2400); return t.Finish(-18);
                    }
                case Sfx.Blast:
                    // Brander: Pulverfässer gehen kurz nacheinander hoch, das Feuer rollt darüber, dann regnet es Trümmer ins Wasser
                    {
                        t = new Track(6, seed); float second = t.Between(.09f, .15f); foreach (var (a, g) in new[] { (0f, 1f), (second, .8f) }) { t.Hiss(a, .008f, 1.2f * g, Fall(.002f, .0002f), At(180), At(6500)); t.Boom(a, 84, 28, .32f, 1.35f * g, .08f); t.Boom(a, 170, 66, .1f, .8f * g, .05f); t.Hiss(a, 2.4f, 5 * g, u => (1 - MathF.Exp(-u / .001f)) * (MathF.Exp(-u / .08f) + .3f * MathF.Exp(-u / .55f)), At(30), u => 170 + 2000 * MathF.Exp(-u / .06f)); }
                        t.Hiss(.2f, 3.2f, 2.4f, u => Track.Smooth(u / .3f) * MathF.Exp(-u / .8f) * (.7f + .3f * MathF.Sin(u * 21 + 3 * MathF.Sin(u * 6))), At(46), u => 320 + 500 * MathF.Exp(-u / .6f)); t.Drive(1.6f);
                        t.Grains(.12f, .7f, 12, 1, (a, g) => t.Strike(a, g * .3f, 1.2f, .8f, t.Wood(t.Between(120, 420), 9, .12f))); t.Grains(.9f, 2.6f, 22, 1.2f, (a, g) => { t.Pan = t.Between(-.8f, .8f); t.Boom(a, 170, 90, .025f, .16f * g); t.Hiss(a, .3f, .3f * g, Fall(.06f, .004f), At(420), At(3400)); }); t.Pan = 0; t.Bubbles(1.1f, 3, 60, 1.2f, .06f, 500, 2300);
                        t.Echo((.27f, .22f, 800), (.52f, .15f, 600), (.94f, .1f, 420)); t.Space(2, .4f, 1500); return t.Finish(-13);
                    }
                case Sfx.Sink:
                    // Der Kiel bricht, das Schiff ächzt und legt sich über, Wasser schießt hinein, zuletzt steigt die Luft auf
                    {
                        t = new Track(7.5f, seed); t.Grains(0, .7f, 9, 1.2f, (a, g) => { t.Strike(a, g, 1.2f, .9f, t.Wood(t.Between(95, 240), 12, .22f)); t.Hiss(a, .05f, g * .5f, Fall(.01f), At(800), At(4000)); }); t.Boom(0, 104, 46, .16f, .7f); var hull = t.Wood(t.Between(74, 92), 18, .3f); t.Pan = -.3f; t.Groan(.55f, 1.7f, .34f, 9, 24, hull, 2.4f); t.Pan = .3f; t.Groan(1.5f, 1.5f, .2f, 26, 13, t.Wood(150, 14, .2f), 1.8f);
                        t.Pan = 0; t.Hiss(.4f, 5.4f, 1.6f, u => Track.Smooth(u / 1.2f) * Track.Smooth((5.4f - u) / 2.6f) * (.75f + .25f * MathF.Sin(u * 17 + 4 * MathF.Sin(u * 5.3f))), u => 80 + 50 * MathF.Sin(u * 7), u => 480 + 900 * Track.Smooth(u / 1.4f) * MathF.Exp(-MathF.Max(0, u - 1.6f) / 1.3f));
                        for (int k = 0; k < 2; k++) { t.Pan = k * 1.4f - .7f; t.Hiss(.8f, 4.2f, .34f, u => Track.Smooth(u / .8f) * MathF.Exp(-u / 1.4f), At(900), At(4200)); } t.Pan = 0; t.Bubbles(.9f, 5, 110, .8f, .2f, 110, 520); t.Bubbles(2.4f, 3.6f, 60, .7f, .1f, 420, 1500); for (int i = 0; i < 4; i++) t.Boom(2.6f + i * t.Between(.5f, .7f), 92, 58, .09f, .3f);
                        t.Dull(5600); t.Space(1.2f, .38f, 2200); return t.Finish(-17);
                    }

                // ------------------------------------------------ Tiere
                case Sfx.Bleat:
                {
                    t = new Track(1.6f, seed); float len = t.Between(.55f, .8f), f0 = t.Between(185, 250), size = t.Between(1, 1.15f), rate = t.Between(8, 10.5f); float[] m = new float[4], shut = { 290, 1050, 2300, 3300 }, open = { 680, 1620, 2500, 3500 };
                    t.Voice(0, len, .6f, u => f0 * (.92f + .12f * Track.Smooth(u / .12f) - .1f * Track.Smooth((u - len * .5f) / len)) * (1 + .045f * MathF.Sin(6.2832f * rate * u) * Track.Smooth(u / .15f)), u => Track.Smooth(u / .05f) * Track.Smooth((len - u) / .14f) * (.72f + .28f * MathF.Sin(6.2832f * rate * u - .8f)), u => { float q = Track.Smooth((u - .05f) / .09f); for (int k = 0; k < 4; k++) m[k] = (shut[k] + (open[k] - shut[k]) * q) * size; return m; }, .4f, .03f); t.Dull(4200); t.Space(.6f, .3f, 2800); return t.Finish(-22.5f);
                }
                case Sfx.Grunt:
                {
                    t = new Track(1.4f, seed); float[] m = new float[4], q = { 260, 690, 1450, 2300 }; float at = 0; for (int i = 0; i < 2 + v % 2; i++) { float len = t.Between(.13f, .22f), f0 = t.Between(52, 78), size = t.Between(.9f, 1.15f); t.Voice(at, len, .8f, u => f0 * (1 + .35f * MathF.Sin(MathF.PI * u / len)), u => Track.Smooth(u / .025f) * Track.Smooth((len - u) / .08f), u => { for (int k = 0; k < 4; k++) m[k] = q[k] * size * (1 + .25f * MathF.Sin(MathF.PI * u / len)); return m; }, .9f, .16f); at += len + t.Between(.05f, .13f); }
                    t.Dull(3200); t.Space(.5f, .28f, 2300); return t.Finish(-21);
                }
                case Sfx.Chirp: return Bird(new Track(3.2f, seed), v);
                default:        // Grillen: Schrillleiste an Schrillkante, mehrere Tiere verschieden weit weg
                    t = new Track(2.8f, seed); for (int c = 0; c < 3; c++)
                    {
                        float hz = t.Between(3500, 4500), at = t.U() * .4f, every = t.Between(.36f, .55f), loud = c == 0 ? 1 : t.Between(.3f, .6f); t.Pan = t.N() * .9f; var ring = new[] { new Mode(hz, .02f, 1), new Mode(hz * 1.013f, .014f, .5f) };
                        for (float b = at; b < 2; b += every * t.Between(.93f, 1.07f)) for (int k = 0; k < 3; k++) for (int z = 0; z < 12; z++) t.Strike(b + k * .034f + z * .00125f + t.U() * .0004f, loud * .12f * MathF.Sin(MathF.PI * (z + 1) / 13f), .12f, .5f, ring);
                    }
                    t.Pan = 0; t.Dull(5200); t.Space(1.1f, .55f, 3600); return t.Finish(-36);
            }
        }

        /// <summary>Vogelstimmen: Amsel, Kuckuck, Ringeltaube, Kohlmeise, Spatz, Buchfink. Immer aus einiger Entfernung.</summary>
        static float[] Bird(Track t, int v)
        {
            t.Pan = t.N() * .3f; float at = 0, db = -31;
            switch (v)
            {
                case 0: case 6: for (int i = 0; i < 6; i++) { float len = t.Between(.09f, .24f), a = t.Between(1650, 2500), b = a * t.Between(.8f, 1.25f), wave = t.Between(0, 60); t.Whistle(at, len, 1, u => a + (b - a) * Track.Smooth(u) + wave * MathF.Sin(u * 14), .07f); at += len + t.Between(.02f, .1f); } break;
                case 1: for (int i = 0; i < 2; i++) { t.Whistle(at, .2f, 1, u => 668 - 14 * u, .1f); t.Whistle(at + .32f, .27f, .95f, u => 540 - 16 * u, .1f); at += 1.05f; } db = -30; break;
                case 2: foreach (var (len, f, g) in new[] { (.22f, 440f, .7f), (.5f, 480f, 1f), (.38f, 455f, .8f), (.2f, 430f, .6f), (.24f, 432f, .6f) }) { float z = f; t.Whistle(at, len, g, u => z * (1 + .025f * MathF.Sin(MathF.PI * u)), .16f); t.Hiss(at, len, .1f, u => MathF.Sin(MathF.PI * MathF.Min(1, u / len)), At(f * .8f), At(f * 1.6f)); at += len + .07f; } db = -30; break;
                case 3: for (int i = 0; i < 3; i++) { t.Whistle(at, .1f, .8f, u => 3950 + 120 * u, .03f); t.Whistle(at + .125f, .13f, 1, u => 3080 - 90 * u, .04f); at += .3f; } db = -34; break;
                case 4: for (int i = 0; i < 4; i++) { float a = t.Between(2700, 3200); t.Whistle(at, .085f, t.Between(.6f, 1), u => a * (1 + .32f * MathF.Sin(MathF.PI * u) - .1f * u), .12f); at += t.Between(.14f, .34f); } db = -34; break;
                default: { float f = 4000; for (int i = 0; i < 11; i++) { float a = f; t.Whistle(at, .062f, .5f + i * .05f, u => a * (1.1f - .24f * u), .04f); at += .084f; f *= .962f; } t.Whistle(at, .2f, 1, u => 2500 + 900 * MathF.Sin(u * 3), .05f); db = -34; } break;
            }
            t.Dull(5200); t.Space(1.5f, .85f, 3000); return t.Finish(db);
        }
    }
}
