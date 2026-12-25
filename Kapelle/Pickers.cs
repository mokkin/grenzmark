using System;
using System.Collections.Generic;
using System.Linq;

namespace Grenzmark.Kapelle
{
    /// <summary>Gezupfte Saiten: Laute mit doppelten Saiten, Harfe, Cister, Psalter. Eine Saite verstummt, wenn sie neu angeschlagen wird.</summary>
    sealed class Picker : Player
    {
        struct Pluck { public double At, Until; public float Key, Db; public bool Soft; }
        readonly List<Tone> tones; readonly List<Pluck> plucks = new(); readonly bool pairs; readonly float lift, fall; readonly int low, top; readonly float warm; int[] hand;
        /// <param name="pairs">doppelte Saiten</param><param name="lift">so viele Halbtöne tiefer gegriffene Aufnahmen: kleinerer Körper, hellerer Klang</param><param name="fall">Ausklang beim Dämpfen</param><param name="low">tiefster Basston</param><param name="warm">nimmt Höhen weg, dB</param>
        public Picker(string name, List<Tone> tones, float angle, float far, float gain, bool pairs, float lift, float fall, int low, int top, float wide = 0, float warm = 0) { Name = name; this.tones = tones; Angle = angle; Far = far; Gain = gain; this.pairs = pairs; this.lift = lift; this.fall = fall; this.low = low; this.top = top; Wide = wide; this.warm = warm; Loose = 7; }

        /// <summary>Melodie auf den hohen Saiten; Schritte dämpfen den vorigen Ton, Sprünge lassen ihn klingen.</summary>
        public Picker Tune(string text, float from, float db = 0, int shift = 0, bool ring = false)
        {
            var l = Score.Read(text, out float whole); float mean = 0; foreach (var n in l) mean += n.Key; mean /= Math.Max(1, l.Count); int bar = E.Bar;
            for (int i = 0; i < l.Count; i++)
            {
                var n = l[i]; int key = n.Key + shift; float e = from * bar + n.At, beat = n.At % bar, phrase = E.Phrase(e); double at = Feel(e), end = Feel(e + n.Len, 0); if (i + 1 < l.Count) { int gap = Math.Abs(l[i + 1].Key - n.Key); end = Feel(l[i + 1].At + from * bar, 0) + (gap <= 2 && !ring ? .02 : ring ? 1.6 : .5); } else end += 2.5;
                float d = db + E.Mood(e) + (beat < .01f ? 1.4f : MathF.Abs(beat - bar / 2f) < .01f ? .5f : beat % 1 > .01f ? -1.6f : -.4f) + 2.2f * MathF.Sin(MathF.PI * MathF.Min(1, phrase * 1.05f)) - 1 + .16f * (n.Key - mean) + 1.7f * N() + (n.Has('>') ? 2.5f : 0); int up = E.Next(key, 1), down = E.Next(key, -1); double s = Math.Clamp((end - at) * .1, .055, .08);
                if (n.Has('*')) { Add(at, at + s, key, d, false); Add(at + s, at + 2 * s, down, d - 5, true); Add(at + 2 * s, end, key, d - 2.5f, true); }
                else if (n.Has('%') || n.Has('+')) { Add(at, at + s, key, d, false); Add(at + s, at + 2 * s, up, d - 5, true); Add(at + 2 * s, end, key, d - 2.5f, true); }
                else if (n.Has('^') || n.Has('_')) { Add(at, at + s, n.Has('^') ? up : down, d - 1, false); Add(at + s, end, key, d - 2, true); }
                else Add(at, n.Has('\'') ? at + (Feel(e + n.Len, 0) - at) * .6 : end, key, d, false);
            }
            return this;
        }
        /// <summary>
        /// Begleitung aus Griffen: Der Bass ist Stimme 0, die Oberstimmen 1 bis 4 gehen von Griff zu Griff den kürzesten Weg. Ein Muster je Takt, etwa "0 . 2 3 . 2";
        /// mehrere Ziffern zusammen sind ein gerollter Akkord, rückwärts geschrieben von oben nach unten. Mehrere Muster wechseln sich ab.
        /// </summary>
        public Picker Pattern(Part p, float from, float db, params string[] patterns) => Pattern(p.Chords, from, db, patterns);
        public Picker Pattern(string chords, float from, float db, params string[] patterns) => Pattern(chords.Split(' ').Select(Score.Chord).ToArray(), from, db, patterns);
        public Picker Pattern(Chord[] chords, float from, float db, params string[] patterns)
        {
            for (int b = 0; b < chords.Length; b++)
            {
                var v = hand = Grip(chords[b], hand); var steps = patterns[b % patterns.Length].Split(' '); double over = Feel((from + b + 1) * E.Bar, 0); var next = b + 1 < chords.Length ? chords[b + 1] : (Chord?)null;
                for (int i = 0; i < steps.Length; i++)
                {
                    string s = steps[i]; if (s[0] == '.') continue; float e = (from + b) * E.Bar + i * E.Bar / (float)steps.Length; double at = Feel(e); bool hard = s[^1] == '!'; if (hard) s = s[..^1]; float spread = s.Length > 1 ? (s.Length > 3 ? .017f : .013f) * (.7f + .6f * U()) * Roll : 0, phrase = E.Phrase(e);
                    for (int k = 0; k < s.Length; k++)
                    {
                        int voice = s[k] - '0'; if (voice >= v.Length) continue; int key = v[voice]; double t = at + spread * (k - (s.Length - 1) * .35) + .0015 * N(), until = 1e9; for (int j = i + 1; j < steps.Length && until > 1e8; j++) if (steps[j].IndexOf((char)('0' + voice)) >= 0) until = Feel((from + b) * E.Bar + j * E.Bar / (float)steps.Length, 0) - .004; if (until > 1e8) until = next.HasValue && next.Value.Holds(key) ? over + 1.2 : over + (voice == 0 ? .02 : .1) + (next.HasValue ? 0 : 3);
                        Add(t, until, key, db + E.Mood(e) + (hard ? 2.5f : 0) + (i == 0 ? 1.2f : i * 2 == steps.Length ? .2f : -.9f) + (voice == 0 ? 1 : .45f * (voice - 2.5f)) + 2.2f * MathF.Sin(MathF.PI * phrase) - 1.1f + 2.2f * N() - (s.Length > 2 ? 2.5f : s.Length > 1 ? 1 : 0), false);
                    }
                }
            }
            return this;
        }
        public float Roll = 1;
        /// <summary>Ein einzelner Akkord, langsam von unten nach oben gerollt.</summary>
        public Picker Strike(string chord, float at, float db, string voices = "01234", float slow = 3) { var v = hand = Grip(Score.Chord(chord), hand); double t = Feel(at * E.Bar); for (int k = 0; k < voices.Length; k++) Add(t + k * .018 * slow * (.8 + .4 * U()), t + 6, v[voices[k] - '0'], db + E.Mood(at * E.Bar) + .5f * k + N(), false); return this; }
        void Add(double at, double until, int key, float db, bool soft) => plucks.Add(new Pluck { At = at, Until = Math.Max(at + .03, until), Key = key, Db = db, Soft = soft });

        /// <summary>Griff: Basston und vier Oberstimmen, die sich gegenüber dem vorigen Griff möglichst wenig bewegen.</summary>
        int[] Grip(Chord c, int[] old)
        {
            int bass = low + ((c.Bass - low) % 12 + 12) % 12; if (old != null && bass - old[0] > 7 && bass - 12 >= low - 3) bass -= 12; var able = new List<int>(); for (int k = Math.Max(low + 9, bass + 4); k <= top; k++) if (c.Holds(k)) able.Add(k); int[] best = null; float least = 1e9f; int m = able.Count; float mid = (low + 10 + top) / 2f;
            for (int a = 0; a < m; a++) for (int b = a + 1; b < m; b++) for (int d = b + 1; d < m; d++) for (int e = d + 1; e < m; e++)
                        {
                            int[] v = { bass, able[a], able[b], able[d], able[e] }; float cost = .22f * MathF.Abs((v[1] + v[2] + v[3] + v[4]) / 4f - mid); int thirds = 0, fifths = 0, roots = 0; for (int i = 1; i < 5; i++) { int k = v[i] % 12; if (k == c.Third) thirds++; if (k == c.Fifth) fifths++; if (k == c.Root) roots++; if (old != null) cost += .55f * MathF.Abs(v[i] - old[i]); if (i > 1) { int gap = v[i] - v[i - 1]; cost += gap < 3 ? 2.2f : gap > 7 ? .5f * (gap - 7) : 0; } }
                            cost += (thirds == 0 ? 3 : 0) + (c.Third != c.Fifth && thirds > 1 ? 1.8f * (thirds - 1) : 0) + (fifths == 0 ? 1.2f : 0) + (roots == 0 ? .8f : 0) + (v[1] - bass > 16 ? 2 : 0); if (cost < least) { least = cost; best = v; }
                        }
            return best ?? new[] { bass, bass + 7, bass + 12, bass + 16, bass + 19 };
        }

        public override void Render(float[] a, float[] b)
        {
            Tone last = null; int high = tones.Max(x => x.Layer), deep = tones.Min(x => x.Layer); foreach (var p in plucks.OrderBy(x => x.At))
                for (int two = 0; two < (pairs ? 2 : 1); two++)
                {
                    // Tiefe Saitenpaare der Laute sind mit einer Oktavsaite bezogen, hohe klingen im Einklang und schweben ganz leicht
                    bool octave = two == 1 && p.Key < 53; float key = p.Key + (octave ? 12 : 0), aim = key - lift, db = p.Db + Gain - (two == 1 ? octave ? 9.5f : 3.2f : 0); int want = p.Db > -4 ? high : deep; Tone best = null; float low_ = 1e9f;
                    foreach (var x in tones) { float c = MathF.Abs(x.Key - aim) + (x == last ? 1.1f : 0) + .9f * U() * (lift > 0 ? 1.6f : .6f) + (x.Layer == want ? 0 : .8f); if (c < low_) { low_ = c; best = x; } } last = best;
                    double rate = Math.Pow(2, (key - best.Key + (two == 1 ? .035f + .02f * U() : -.012f * U())) / 12), t0 = p.At + (two == 1 ? .006 + .007 * U() : 0), pos = best.On; int i0 = (int)(t0 * Dsp.Rate); double until = p.Until - t0; int n = (int)(Math.Min((best.X.Length - best.On - 30) / rate / Dsp.Rate, until + fall * 5) * Dsp.Rate);
                    float soft = Math.Clamp(p.Db + (p.Soft ? -8 : 0) + warm, -20, 0), g = Dsp.Db(db); var fa = Dsp.Biquad.Low(soft < -.5f ? 14000 * MathF.Pow(2, soft / 4.4f) + 900 : 15000, .62); var fb = fa; double period = Dsp.Rate / Dsp.Hz(key), touch = (.1 + .1 * U()) * period, hollow = .16 + .2 * U();
                    for (int k = 0; k < n; k++) { double t = k / (double)Dsp.Rate; float e = g * (k < 30 ? k / 30f : 1); if (t > until) { e *= MathF.Exp(-(float)((t - until) / fall)); if (e < 1e-6f) break; } float v = Dsp.At(best.X, pos); if (lift > 0) v -= (float)hollow * Dsp.At(best.X, pos - touch * rate); Mix(a, i0 + k, e * fa.Run(v)); if (b != null) Mix(b, i0 + k, e * fb.Run(Dsp.At(best.Y, pos))); pos += rate; }
                }
        }
    }

    /// <summary>Schlagwerk: Jedes Zeichen eines Musters ist ein Schlag auf ein Instrument des Satzes.</summary>
    sealed class Drummer : Player
    {
        public readonly struct Skin { public readonly List<Tone> Set; public readonly float Db, Shift; public readonly bool Hard; public Skin(List<Tone> set, float db, float shift = 0, bool hard = true) { Set = set; Db = db; Shift = shift; Hard = hard; } }
        struct Hit { public double At; public Skin On; public float Db; } readonly Dictionary<char, Skin> kit; readonly List<Hit> hits = new();
        public Drummer(string name, float angle, float far, float gain, float wide, params (char c, Skin s)[] kit) { Name = name; Angle = angle; Far = far; Gain = gain; Wide = wide; this.kit = kit.ToDictionary(k => k.c, k => k.s); Loose = 5; Free = .6f; }
        /// <summary>Spielt Muster im Wechsel; der letzte Eintrag hinter "|" ist der Übergang im letzten Takt.</summary>
        public Drummer Beat(float from, int bars, float db, string beats)
        {
            var part = beats.Split('|'); var l = part[0].Split(' ', StringSplitOptions.RemoveEmptyEntries); for (int b = 0; b < bars; b++)
            {
                string s = b == bars - 1 && part.Length > 1 ? part[1].Trim() : l[b % l.Length]; for (int i = 0; i < s.Length; i++)
                {
                    char c = s[i]; if (c == '.' || c == '-') continue; float slot = E.Bar / (float)s.Length, e = (from + b) * E.Bar + i * slot; double at = Feel(e); float d = db + E.Mood(e) + (i == 0 ? .8f : -.4f) + 1.8f * N(); if (c == '~') { double end = Feel(e + slot, 0); char r = kit.ContainsKey('r') ? 'r' : kit.Keys.First(); int k = 0; for (double t = at; t < end - .02; t += .062 + .006 * U(), k++) hits.Add(new Hit { At = t, On = kit[r], Db = d - 6 + 5 * (float)((t - at) / (end - at)) + (k % 2) * -1.2f }); continue; }
                    hits.Add(new Hit { At = at, On = kit[c], Db = d + kit[c].Db });
                }
            }
            return this;
        }
        public override void Render(float[] a, float[] b)
        {
            Tone last = null; foreach (var h in hits.OrderBy(x => x.At))
            {
                int high = h.On.Set.Max(x => x.Layer), deep = h.On.Set.Min(x => x.Layer), want = h.On.Hard && h.Db - h.On.Db > -5 ? high : h.Db - h.On.Db > -9 ? (high + deep + 1) / 2 : deep; var pool = h.On.Set.Where(x => x.Layer == want).ToList(); if (pool.Count < 2) pool = h.On.Set; Tone t; int tries = 0; do t = pool[Dice.Next(pool.Count)]; while (t == last && tries++ < 6); last = t;
                double rate = Math.Pow(2, (h.On.Shift + .35 * N()) / 12), pos = Math.Max(0, t.On - 40); int i0 = (int)(h.At * Dsp.Rate) - 40, n = (int)((t.X.Length - pos - 30) / rate); float soft = Math.Clamp(h.Db - h.On.Db, -14, 0), g = Dsp.Db(h.Db + Gain); var fa = Dsp.Biquad.Low(15000 * MathF.Pow(2, soft / 5), .6); var fb = fa;
                for (int k = 0; k < n; k++) { Mix(a, i0 + k, g * fa.Run(Dsp.At(t.X, pos))); if (b != null) Mix(b, i0 + k, g * fb.Run(Dsp.At(t.Y, pos))); pos += rate; }
            }
        }
    }
}
