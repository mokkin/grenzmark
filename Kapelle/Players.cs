using System;
using System.Collections.Generic;
using System.Linq;

namespace Grenzmark.Kapelle
{
    /// <summary>
    /// Ein Stück im Entstehen: gemeinsame Zeit mit Atem und Schwankung, gemeinsamer Spannungsbogen, dazu die Spieler.
    /// Nichts fällt genau auf den Schlag: Jeder hat seine eigene, langsam wandernde Lage zum Takt.
    /// </summary>
    sealed class Ensemble
    {
        public readonly int Bar, Bars; public readonly float Unit; public readonly bool[] Scale = new bool[12]; readonly double[] clock; readonly float[] swell, phrase; readonly bool[] cut; public readonly List<Player> Players = new(); readonly int seed; public readonly float Ring; /// <summary>Achtel, die zusammengehören: 2, im wiegenden Takt 3.</summary>
        public int Group = 2;
        /// <param name="unit">Dauer eines Achtels</param><param name="sway">Wie frei das Tempo atmet: 0 = Tanz, 1 = Lied</param><param name="lilt">ungleiche Achtel im Takt</param><param name="cuts">Takte, mit denen eine Zeile beginnt; sonst alle vier</param>
        public Ensemble(int seed, float unit, int bar, int bars, string scale, float sway, float[] lilt = null, float ring = 3.5f, int[] cuts = null)
        {
            this.seed = seed; Unit = unit; Bar = bar; Bars = bars; Ring = ring; foreach (var s in scale.Split(' ')) Scale[Score.Tone(s) % 12] = true; int n = bar * bars; int all = n + bar * 4 + 1; clock = new double[all]; swell = new float[all]; phrase = new float[all]; cut = new bool[all];
            var starts = new List<int>(); if (cuts == null) for (int b = 0; b * bar < all; b += 4) starts.Add(b * bar); else foreach (int b in cuts) starts.Add(b * bar); starts.Add(all + bar * 4); for (int k = 0; k + 1 < starts.Count; k++) { if (starts[k] < all) cut[starts[k]] = true; for (int i = starts[k]; i < Math.Min(all, starts[k + 1]); i++) phrase[i] = (i - starts[k]) / (float)(Math.Min(n, starts[k + 1]) - starts[k] is var w && w > 0 ? w : bar * 4); }
             var dice = new Random(seed); double t = .35; float drift = 0, aim = 0;
            for (int i = 0; i < clock.Length; i++)
            {
                clock[i] = t; if (i % 3 == 0) aim = ((float)dice.NextDouble() * 2 - 1) * .016f; drift += (aim - drift) * .3f; float four = phrase[i], eight = cuts == null ? (i % (bar * 8)) / (bar * 8f) : .3f; float slow = 1 + drift + sway * (.075f * MathF.Pow(2 * four - 1, 4) + .04f * MathF.Pow(2 * eight - 1, 2) - .03f);
                if (lilt != null) slow *= lilt[i % lilt.Length]; if (i > n - bar * 2) slow *= 1 + (.12f + .55f * MathF.Max(.25f, sway)) * MathF.Pow(MathF.Min(1, (i - n + bar * 2) / (bar * 2f)), 2); t += unit * slow;
            }
        }
        public double When(float e) { int i = Math.Clamp((int)MathF.Floor(e), 0, clock.Length - 2); return clock[i] + (clock[i + 1] - clock[i]) * (e - i); }
        /// <summary>Stelle innerhalb der Zeile, 0 bis 1.</summary>
        public float Phrase(float e) { int i = Math.Clamp((int)MathF.Floor(e + .01f), 0, phrase.Length - 1); return Math.Clamp(phrase[i], 0, 1); }
        /// <summary>Beginnt hier eine neue Zeile?</summary>
        public bool Cut(float e) { int i = (int)MathF.Round(e); return MathF.Abs(e - i) < .01f && i >= 0 && i < cut.Length && cut[i]; }
        public double Length => When(Bar * Bars) + Ring;
        /// <summary>Gemeinsames An- und Abschwellen zwischen zwei Takten in dB.</summary>
        public Ensemble Swell(float from, float to, float a, float b) { for (int i = 0; i < swell.Length; i++) { float q = i / (float)Bar; if (q >= from && q < to) swell[i] = a + (b - a) * (q - from) / (to - from); } return this; }
        public float Mood(float e) { int i = Math.Clamp((int)e, 0, swell.Length - 1); return swell[i]; }
        public T Add<T>(T p) where T : Player { p.Join(this, seed * 31 + Players.Count * 977 + 5); Players.Add(p); return p; }
        /// <summary>Nächster Ton der Leiter über (1) oder unter (-1) einem Ton.</summary>
        public int Next(int key, int dir) { for (int k = key + dir; ; k += dir) if (Scale[((k % 12) + 12) % 12]) return k; }
    }

    abstract class Player
    {
        public string Name = ""; public float Angle, Far = 3, Gain; /// <summary>Breite: zweites Mikrofon der Aufnahme um so viele Grad versetzt, 0 = einzelner Punkt.</summary>
        public float Wide; public float Early = 0, Loose = 6, Free = 1; protected Ensemble E; protected Random Dice; float p1, p2, p3;
        public virtual void Join(Ensemble e, int seed) { E = e; Dice = new Random(seed); p1 = (float)Dice.NextDouble() * 6; p2 = (float)Dice.NextDouble() * 6; p3 = (float)Dice.NextDouble() * 6; }
        protected float U() => (float)Dice.NextDouble();
        protected float N() => (U() + U() + U() - 1.5f) * 1.15f;
        /// <summary>Zeitpunkt eines Schlags, wie dieser Spieler ihn empfindet: langsam wandernde Lage und ein kleiner Zufall, der mit dem Tempo schrumpft.</summary>
        protected double Feel(float e, float jitter = 1) { double t = E.When(e); return t + .001 * (Early + Loose * (.75 * Math.Sin(t * .53 + p1) + .6 * Math.Sin(t * 1.31 + p2) + .4 * Math.Sin(t * 3.1 + p3)) ) + jitter * Free * .047 * E.Unit * N(); }
        public abstract void Render(float[] a, float[] b);
        protected static void Mix(float[] o, int i, float v) { if ((uint)i < (uint)o.Length) o[i] += v; }
    }

    /// <summary>Spielweise eines gehaltenen Instruments.</summary>
    sealed class Touch
    {
        /// <summary>Lücke zwischen zwei neu angesetzten Tönen, Ausklang nach dem Loslassen, Übergang gebundener Töne (Sekunden).</summary>
        public float Gap = .02f, Fall = .05f, Tie = .035f;
        /// <summary>Wie stark Lautstärke und Farbe mitgehen (0 = Sackpfeife, 1 = Fidel); Bauch des Bogenstrichs in dB; Anteil gebundener Paare.</summary>
        public float Flex = 1, Belly = 2, Pairs = .8f; public bool Endless; public float Bright = 0;
        public static Touch Bow => new() { Gap = .004f, Fall = .085f, Tie = .034f, Flex = 1, Belly = 2.4f, Pairs = .8f };
        public static Touch Breath => new() { Gap = .032f, Fall = .032f, Tie = .02f, Flex = .4f, Belly = 1, Pairs = .55f };
        public static Touch Brass => new() { Gap = .045f, Fall = .06f, Tie = .03f, Flex = .8f, Belly = 1.5f, Pairs = .15f };
        /// <summary>Rohrblatt mit gestütztem Atem: kaum Unterschiede in der Stärke, scharf im Klang.</summary>
        public static Touch Reed => new() { Gap = .012f, Fall = .045f, Tie = .018f, Flex = .25f, Belly = .6f, Pairs = .7f, Bright = 3.5f };
        public static Touch Bag => new() { Gap = 0, Fall = .05f, Tie = .012f, Flex = 0, Belly = 0, Pairs = 1, Endless = true };
        public static Touch Pipes => new() { Gap = .03f, Fall = .07f, Tie = .02f, Flex = .1f, Belly = 0, Pairs = .3f };
    }

    /// <summary>Einstimmiger Spieler mit gehaltenen Tönen: Fidel, Gambe, Flöte, Horn, Sackpfeife.</summary>
    sealed class Singer : Player
    {
        struct Stroke { public double On, Off; public float Key, Db, Belly, Accent, Taper; public bool Tied, Short; }
        readonly List<Tone> plain, warm; readonly Touch t; readonly List<Stroke> strokes = new(); readonly int lowLayer, highLayer;
        public Singer(string name, List<Tone> plain, Touch touch, float angle, float far, float gain, List<Tone> warm = null, float wide = 0) { Name = name; this.plain = plain; this.warm = warm ?? plain; t = touch; Angle = angle; Far = far; Gain = gain; Wide = wide; lowLayer = plain.Min(x => x.Layer); highLayer = plain.Max(x => x.Layer); }

        /// <summary>Kurz angestoßene oder angestrichene Aufnahmen für Töne, die kürzer als ein Fünftel einer Sekunde sind.</summary>
        public List<Tone> Brief; /// <summary>Um so viele Halbtöne neben der reinen Stimmung: Mehrere Bläser im Einklang schweben gegeneinander.</summary>
        public float Off; /// <summary>Klangfarbe des Instruments, wo die Aufnahme von einem Verwandten stammt; wirkt auf alles, was der Spieler spielt.</summary>
        public Dsp.Biquad[] Voice;
        /// <summary>Spielt eine Stimme ab einem Takt.</summary>
        public Singer Play(string tune, float from, float db = 0, int shift = 0) { var l = Score.Read(tune, out float whole); return Play(l, whole, from, db, shift); }
        public Singer Play(List<Note> l, float whole, float from, float db = 0, int shift = 0)
        {
            float mean = 0, sum = 0; foreach (var n in l) { mean += n.Key * n.Len; sum += n.Len; } mean /= MathF.Max(1, sum); int bar = E.Bar; double last = -9; int lastKey = 0;
            for (int i = 0; i < l.Count; i++)
            {
                var n = l[i]; int key = n.Key + shift; float e = from * bar + n.At, beat = n.At % bar, phrase = E.Phrase(e); double on = Feel(e), end = Feel(e + n.Len, .4f); bool close = i == l.Count - 1 || E.Cut(e + n.Len) && n.Len >= 2 || l[i + 1].At > n.At + n.Len + .01f;
                // Betonung: Schwere des Takts, Bogen der Phrase, hohe Töne kräftiger, kurze leichter
                float db2 = db + E.Mood(e) + t.Flex * ((beat < .01f ? 1.1f : MathF.Abs(beat - bar / 2f) < .01f ? .4f : beat % 1 > .01f ? -1.1f : -.35f) + 2.6f * MathF.Sin(MathF.PI * MathF.Min(1, phrase * 1.05f)) - 1.3f + .2f * (n.Key - mean) - (n.Len <= 1 ? .7f : 0) + .6f * N()) + (n.Has('>') ? 2.2f : 0);
                bool tied = strokes.Count > 0 && on - last < .09 && n.At > .01f && (t.Endless || i > 0 && Tied(l, i, bar)); if (t.Endless && tied && key == lastKey) { var cut = strokes[^1]; strokes.Add(new Stroke { On = on, Off = on + .042, Key = E.Next(E.Next(key, 1), 1), Db = db2, Tied = true }); on += .042; }
                double len = end - on; float gap = tied || t.Endless ? 0 : t.Gap; bool nextTied = i + 1 < l.Count && (t.Endless || Tied(l, i + 1, bar)); double off = end; if (!nextTied) off = close ? end - Math.Min(.16, len * .12) - gap : n.Has('\'') ? on + len * .52 : end - gap - (n.Len > 1 && t.Gap > .01f ? Math.Min(.03, len * .06) : 0);
                float belly = t.Belly * Math.Clamp((float)len / .8f, .35f, 1.25f), accent = t.Flex * (tied ? 0 : beat < .01f ? 1.6f : .9f); void Put(double a, double b, float k, float d, bool tie, float be) { if (b - a > .012) strokes.Add(new Stroke { On = a, Off = b, Key = k, Db = d, Tied = tie, Belly = be, Accent = tie ? 0 : accent, Taper = b >= off - .001 && close ? 3 : 0, Short = n.Has('\'') }); }
                int up = E.Next(key, 1), down = E.Next(key, -1); double s = Math.Clamp(len * .11, .05, .075);
                if (n.Has('^')) { Put(on, on + s * 1.1, up, db2 + .5f, tied, 0); Put(on + s * 1.1, off, key, db2, true, belly); }
                else if (n.Has('_')) { Put(on, on + s * 1.1, down, db2 + .5f, tied, 0); Put(on + s * 1.1, off, key, db2, true, belly); }
                else if (n.Has('*')) { Put(on, on + s, key, db2 + .6f, tied, 0); Put(on + s, on + 2 * s, down, db2, true, 0); Put(on + 2 * s, off, key, db2, true, belly); }
                else if (n.Has('%')) { Put(on, on + s, key, db2 + .6f, tied, 0); Put(on + s, on + 2 * s, up, db2, true, 0); Put(on + 2 * s, off, key, db2, true, belly); }
                else if (n.Has('+'))
                {
                    // Triller: beginnt ruhig auf dem Hauptton, wird schneller und schließt über den unteren Nachbarn
                    double hold = Math.Min(len * .28, .3), a = on + hold, stop = off - Math.Min(.22, len * .24), step = .098; Put(on, a, key, db2, tied, 0); bool hi = true; while (a + step < stop) { Put(a, a + step, hi ? up : key, db2 - .4f, true, 0); a += step; hi = !hi; step = Math.Max(.068, step * .95); }
                    if (hi) { Put(a, off - .15, key, db2, true, 0); a = off - .15; } if (off - a > .13 && !close) { Put(a, a + .07, down, db2 - .5f, true, 0); Put(a + .07, off, key, db2, true, 0); } else Put(a, off, key, db2, true, 0);
                }
                else if (n.Has('&')) { double q = on + len * .5, k = Math.Clamp(len * .11, .06, .095); Put(on, q, key, db2, tied, belly * .5f); Put(q, q + k, up, db2, true, 0); Put(q + k, q + 2 * k, key, db2, true, 0); Put(q + 2 * k, q + 3 * k, down, db2 - .3f, true, 0); Put(q + 3 * k, off, key, db2, true, 0); }
                else Put(on, off, key, db2, tied, belly); last = off; lastKey = key;
            }
            return this;
        }
        /// <summary>Gebunden wird, was geschrieben steht, sonst punktierte Paare und Schritte zu zweit vom Schlag weg.</summary>
        bool Tied(List<Note> l, int i, int bar)
        {
            var a = l[i - 1]; var b = l[i]; if (a.At + a.Len < b.At - .01f || a.Has('\'') || a.Key == b.Key) return false; if (a.Has('~')) return true; if (a.Has('.') || b.Has('>')) return false; int gap = Math.Abs(a.Key - b.Key); bool same = (int)(a.At / bar) == (int)(b.At / bar); if (!same || gap > 5) return false;
            if (a.Len >= 2.9f && b.Len <= 1.01f) return t.Pairs > .3f; return a.Len <= 1.01f && b.Len <= 1.01f && gap <= 3 && a.At % 1 < .01f && ((int)MathF.Round(a.At % bar) % E.Group == 0) && Hash(i) < t.Pairs || a.Len < .9f && b.Len <= 1.01f && gap <= 3;
        }
        static float Hash(int i) => ((uint)(i * 2654435761) >> 16) % 1000 / 1000f;
        /// <summary>Liegeton: wird alle paar Takte unauffällig neu angesetzt.</summary>
        public Singer Drone(int key, float from, float bars, float db = 0, float every = 4)
        { float most = plain.Max(x => x.Length) - 1.2f; while (every > .5f && every * E.Bar * E.Unit > most) every /= 2; for (float b = 0; b < bars; b += every) { double on = Feel((from + b) * E.Bar, .3f) + .2 * U(), off = Feel((from + MathF.Min(bars, b + every)) * E.Bar, .3f) + (b + every < bars ? .45 : 0); strokes.Add(new Stroke { On = on, Off = off, Key = key, Db = db + E.Mood((from + b) * E.Bar), Belly = 1.2f, Accent = b == 0 ? 0 : -9, Taper = 0 }); } return this; }

        public override void Render(float[] a, float[] b)
        {
            Tone last = null; for (int i = 0; i < strokes.Count; i++)
            {
                var s = strokes[i]; bool next = i + 1 < strokes.Count && strokes[i + 1].Tied && strokes[i + 1].On - s.Off < .03; double len = s.Off - s.On; int want = highLayer == lowLayer ? highLayer : s.Db < -7 ? lowLayer : s.Db > 1.5f ? highLayer : s.Db < -3 && highLayer - lowLayer > 1 ? lowLayer + 1 : highLayer;
                bool dab = Brief != null && !s.Tied && !next && (len < .2 || s.Short); var pool = dab ? Brief : len > .85 ? warm : plain; Tone best = null; float low = 1e9f; foreach (var x in pool) { float c = MathF.Abs(x.Key - s.Key) + 1.4f * MathF.Abs(Math.Clamp(want, pool.Min(q => q.Layer), pool.Max(q => q.Layer)) - x.Layer) + (x == last ? 1.3f : 0) + (float)(Math.Max(0, len + .4 - x.Length) * 4); if (c < low) { low = c; best = x; } } last = best;
                bool swellIn = s.Accent < -5; float fade = s.Tied ? t.Tie : swellIn ? .4f : .004f; double lead = s.Tied ? fade * .5 : swellIn ? .1 : Math.Min(.03, best.On / (double)Dsp.Rate); double t0 = s.On - lead; int i0 = (int)(t0 * Dsp.Rate); double off = next ? strokes[i + 1].On + t.Tie * .5 : s.Off, dur = off - t0; float fall = next ? 0 : t.Fall * (s.Taper > 0 ? 1.5f : 1); int n = (int)((dur + (next ? 0 : fall * 7)) * Dsp.Rate);
                double rate = Math.Pow(2, (s.Key + Off - best.Key) / 12), pos = s.Tied || swellIn ? best.On + (.2 + .12 * U()) * Dsp.Rate : best.On - lead * Dsp.Rate; float slide = s.Tied && i > 0 && t.Flex > .6f ? Math.Clamp(strokes[i - 1].Key - s.Key, -2, 2) * .3f : 0; var la = new OnePole(1700); var lb = new OnePole(1700); double end = best.X.Length - 30;
                for (int k = 0; k < n; k++)
                {
                    int o = i0 + k; double tt = k / (double)Dsp.Rate; float u = (float)Math.Clamp((tt - lead) / Math.Max(.05, len), 0, 1); float db = s.Db + s.Belly * (MathF.Sin(MathF.PI * MathF.Pow(u, .85f)) - .45f) + (s.Accent > 0 ? s.Accent * MathF.Exp(-(float)(tt / .13)) : 0) - s.Taper * u * u;
                    float g = Dsp.Db(db + Gain) * best.Level(pos); if (tt < fade) g *= s.Tied ? MathF.Sin(1.5708f * (float)(tt / fade)) : Dsp.Smooth((float)(tt / fade)); if (next) { double r = dur - tt; if (r < t.Tie) g *= MathF.Sin(1.5708f * (float)(Math.Max(0, r) / t.Tie)); } else if (tt > dur) g *= MathF.Exp(-(float)((tt - dur) / fall));
                    float tint = Dsp.Db(Math.Clamp(db * .55f, -9, 2.5f) * t.Flex + t.Bright); if (pos < end) { float v = Dsp.At(best.X, pos), w = la.Run(v); Mix(a, o, g * (w + (v - w) * tint)); if (b != null) { v = Dsp.At(best.Y, pos); w = lb.Run(v); Mix(b, o, g * (w + (v - w) * tint)); } }
                    pos += slide == 0 ? rate : rate * Math.Pow(2, slide * Math.Exp(-tt / .022) / 12);
                }
            }
            if (Voice != null) foreach (var x in new[] { a, b }) if (x != null) Array.Copy(Dsp.Filter(x, (Dsp.Biquad[])Voice.Clone()), x, x.Length);
        }
    }
    struct OnePole { readonly float k; float y; public OnePole(float f) { k = 1 - MathF.Exp(-6.2832f * f / Dsp.Rate); y = 0; } public float Run(float x) => y += k * (x - y); }
}
