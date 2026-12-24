using System;
using System.Collections.Generic;

namespace Grenzmark.Art
{
    /// <summary>
    /// Die Musik des Spiels: eigene Stücke in alten Kirchentonarten für Laute, Harfe, Blockflöte, Fidel, Bordun und Rahmentrommel.
    /// Wie die Geräusche wird sie beim Spielen errechnet, nichts davon liegt als Datei bei.
    /// </summary>
    public static class Songs
    {
        public enum Mood { Title, Day, Night, Battle }
        public static readonly (string name, Mood mood)[] List = { ("Am Grenzstein", Mood.Title), ("Morgen in der Mark", Mood.Day), ("Markttag", Mood.Day), ("Alte Wälder", Mood.Day), ("Abendfeuer", Mood.Night), ("Schilde", Mood.Battle), ("Der lange Weg", Mood.Day), ("Mondwacht", Mood.Night) };

        // ---------------------------------------------------------------- Noten
        /// <summary>Tonhöhe in Halbtönen (a4 = 69), Beginn und Länge in Achteln.</summary>
        public struct Note { public int Key; public float At, Len; }
        /// <summary>Liest "d5.3 e5.1 -.2": Ton, Oktave, Länge in Achteln; '-' ist eine Pause, '|' nur zum Lesen.</summary>
        public static List<Note> Read(string text, out float length)
        {
            var l = new List<Note>(); float at = 0;
            foreach (var w in text.Split(new[] { ' ', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int dot = w.IndexOf('.'); float len = float.Parse(w.Substring(dot + 1), System.Globalization.CultureInfo.InvariantCulture); if (w[0] != '-') { int i = 1, key = Step(w[0]); if (w[i] == '#') { key++; i++; } else if (w[i] == 'b' && i + 1 < dot) { key--; i++; } l.Add(new Note { Key = key + 12 * (w[i] - '0' + 1), At = at, Len = len }); } at += len;
            }
            length = at; return l;
        }
        static int Step(char c) => c switch { 'c' => 0, 'd' => 2, 'e' => 4, 'f' => 5, 'g' => 7, 'a' => 9, 'b' => 11, _ => throw new ArgumentException("Ton " + c) };
        /// <summary>Akkord wie "Dm", "C", "Bb", "F#m": Grundton und Töne als Halbtöne über c.</summary>
        public static int[] Chord(string s) { int i = 1, k = Step(char.ToLowerInvariant(s[0])); if (i < s.Length && s[i] == '#') { k++; i++; } else if (i < s.Length && s[i] == 'b') { k--; i++; } bool minor = i < s.Length && s[i] == 'm'; return new[] { (k + 12) % 12, (k + (minor ? 3 : 4)) % 12, (k + 7) % 12 }; }
        static float Hz(int key) => 440 * MathF.Pow(2, (key - 69) / 12f);

        /// <summary>Abschnitt: Melodie und je Takt ein Akkord.</summary>
        public sealed class Part { public List<Note> Tune; public int[][] Chords; public float Length; public Part(string chords, string tune) { Tune = Read(tune, out Length); var c = chords.Split(' '); Chords = new int[c.Length][]; for (int i = 0; i < c.Length; i++) Chords[i] = Chord(c[i]); } }
        /// <summary>Alle Abschnitte eines Stücks (auch für die Prüfung, ob Melodie und Akkorde zusammenpassen).</summary>
        public static (int bar, Part[] parts) Score(int id)
        {
            switch (id)
            {
                case 0: return (6, new[] {
                    new Part("Dm Am G Am Dm C Am Dm", "d5.3 e5.1 f5.2 | e5.2 c5.2 a4.2 | b4.3 c5.1 d5.2 | a4.6 | d5.3 e5.1 f5.2 | g5.2 f5.2 e5.2 | f5.1 e5.1 d5.2 c5.2 | d5.6"),
                    new Part("F C Dm Am F C Am Dm", "a5.3 g5.1 f5.2 | g5.3 f5.1 e5.2 | f5.2 d5.2 f5.2 | e5.4 c5.2 | f5.3 g5.1 a5.2 | g5.2 e5.2 c5.2 | d5.1 e5.1 f5.1 e5.1 c5.2 | d5.6") });
                case 1: return (8, new[] {
                    new Part("G C F Dm G C F G", "g4.2 b4.1 c5.1 d5.4 | e5.2 d5.1 c5.1 g4.4 | c5.2 b4.1 a4.1 f4.2 a4.2 | a4.2 f4.2 d4.4 | g4.2 b4.1 c5.1 d5.4 | g5.2 e5.1 d5.1 c5.2 e5.2 | c5.2 b4.1 c5.1 a4.2 f4.2 | g4.8"),
                    new Part("Dm C G F C G F G", "d5.3 e5.1 f5.2 a5.2 | g5.3 f5.1 e5.4 | d5.3 c5.1 b4.2 g5.2 | f5.2 e5.2 c5.4 | e5.2 g5.2 e5.2 c5.2 | d5.2 e5.2 d5.2 b4.2 | a4.2 b4.1 c5.1 a4.2 f4.2 | g4.8") });
                case 2: return (6, new[] {
                    new Part("D C D C D G Am D", "d5.2 e5.1 f#5.2 d5.1 | e5.2 c5.1 g4.3 | d5.2 e5.1 f#5.1 g5.1 a5.1 | g5.2 e5.1 c5.3 | d5.2 e5.1 f#5.2 d5.1 | d5.2 c5.1 b4.1 a4.1 g4.1 | a4.2 b4.1 c5.2 e5.1 | d5.3 d5.3"),
                    new Part("G D C Am Am D C D", "b5.2 a5.1 b5.2 g5.1 | a5.2 f#5.1 d5.3 | g5.2 f#5.1 e5.2 c5.1 | e5.1 f#5.1 g5.1 a5.3 | a5.2 b5.1 c6.2 b5.1 | a5.2 f#5.1 d5.3 | g5.1 f#5.1 e5.1 c5.2 e5.1 | d5.6"),
                    new Part("D G C D D G Am D", "f#4.2 g4.1 a4.3 | b4.2 a4.1 g4.3 | g4.2 a4.1 c5.3 | b4.1 a4.1 g4.1 a4.3 | f#4.2 g4.1 a4.3 | b4.2 a4.1 g4.2 b4.1 | c5.1 b4.1 a4.1 e5.2 c5.1 | d5.6") });
                case 3: return (8, new[] {
                    new Part("Am Am F G Am Dm Em Am", "a4.4 b4.2 c5.2 | e5.6 d5.2 | c5.4 b4.2 a4.2 | g4.6 a4.2 | a4.4 c5.2 e5.2 | f5.4 e5.2 d5.2 | b4.2 c5.2 b4.2 g4.2 | a4.8"),
                    new Part("C G F G Am Dm G Am", "e5.4 g5.2 e5.2 | d5.6 c5.2 | f5.4 e5.2 c5.2 | d5.4 b4.4 | a5.4 g5.2 e5.2 | f5.3 e5.1 d5.2 c5.2 | b4.2 c5.2 d5.2 b4.2 | a4.8") });
                case 4: return (6, new[] {
                    new Part("Am G Am G Am G Em Am", "a4.2 c5.1 e5.3 | d5.2 c5.1 b4.3 | c5.2 d5.1 e5.2 f#5.1 | g5.2 e5.1 d5.3 | e5.2 d5.1 c5.2 a4.1 | b4.2 c5.1 d5.3 | b4.1 a4.1 g4.1 e4.2 g4.1 | a4.6"),
                    new Part("Em D C G Am D Em Am", "e5.2 f#5.1 g5.3 | a5.2 g5.1 f#5.2 d5.1 | e5.2 g5.1 e5.2 c5.1 | d5.3 b4.3 | c5.2 e5.1 a5.3 | f#5.2 e5.1 d5.2 f#5.1 | e5.1 d5.1 c5.1 b4.2 g4.1 | a4.6") });
                case 5: return (8, new[] {
                    new Part("Dm Am Bb C Dm F C Dm", "d5.2 d5.1 e5.1 f5.2 e5.2 | e5.2 c5.2 a4.4 | bb4.2 c5.2 d5.2 f5.2 | e5.4 c5.4 | d5.2 d5.1 e5.1 f5.2 g5.2 | a5.4 g5.2 f5.2 | e5.2 f5.1 e5.1 c5.2 e5.2 | d5.8"),
                    new Part("F C Bb Am Bb Dm C Dm", "f5.3 e5.1 f5.2 a5.2 | g5.4 c5.4 | d5.3 c5.1 d5.2 f5.2 | e5.6 c5.2 | f5.3 g5.1 a5.2 bb5.2 | a5.2 g5.2 f5.2 d5.2 | e5.2 d5.2 e5.1 d5.1 c5.2 | d5.8") });
                case 6: return (8, new[] {
                    new Part("Em D Em G Em C D Em", "e4.2 g4.2 b4.3 a4.1 | f#4.2 a4.2 d5.4 | e5.2 d5.1 b4.1 g4.2 b4.2 | d5.3 b4.1 g4.4 | e5.3 d5.1 b4.2 g4.2 | c5.2 b4.1 a4.1 g4.2 e4.2 | f#4.2 a4.2 d4.2 f#4.2 | e4.8"),
                    new Part("G D C D G Am D Em", "g4.2 b4.2 d5.4 | a4.2 d5.2 f#5.4 | g5.3 f#5.1 e5.2 c5.2 | d5.6 a4.2 | b4.2 d5.2 g5.3 f#5.1 | e5.2 c5.2 a4.4 | a4.1 b4.1 d5.2 f#4.2 a4.2 | e4.8") });
                default: return (6, new[] {
                    new Part("Dm Dm C Dm F C Am Dm", "a4.4 g4.2 | f4.3 e4.1 d4.2 | e4.2 g4.2 c5.2 | a4.6 | c5.4 a4.2 | g4.3 a4.1 g4.2 | e4.2 c4.2 e4.2 | d4.6"),
                    new Part("F C Dm Am Dm G C Dm", "c5.3 d5.1 f5.2 | e5.4 c5.2 | d5.2 a4.2 f4.2 | e4.6 | d5.3 c5.1 a4.2 | b4.2 a4.2 g4.2 | e4.2 g4.2 c5.2 | d5.6") });
            }
        }

        // ---------------------------------------------------------------- Musiker
        /// <summary>Spielt Abschnitte auf eine Spur; Schläge fallen nie ganz genau und die Zeit atmet, wie bei Menschen.</summary>
        sealed class Players
        {
            public readonly Track T; readonly float unit, sway; readonly int bar, bars; readonly Random dice; readonly float[] clock;
            public Players(uint seed, float unit, int bar, int bars, float sway)
            {
                this.unit = unit; this.bar = bar; this.bars = bars; this.sway = sway; dice = new Random((int)seed); int n = bar * bars; clock = new float[n + bar * 2 + 1]; float t = .15f;
                for (int i = 0; i < clock.Length; i++) { clock[i] = t; float phrase = (i % (bar * 8)) / (bar * 8f), slow = 1 + sway * (.045f * MathF.Pow(MathF.Abs(2 * phrase - 1), 3) - .012f) + (i > n - bar * 2 && i <= n ? .55f * (i - n + bar * 2) / (bar * 2f) * sway : 0); t += unit * slow; }
                T = new Track(clock[n] + 4.5f, seed);
            }
            public float When(float e) { int i = Math.Clamp((int)e, 0, clock.Length - 2); return clock[i] + (clock[i + 1] - clock[i]) * (e - i); }
            float Loose(float ms) => ((float)dice.NextDouble() + (float)dice.NextDouble() - 1) * ms * .001f;
            float Vary(float by) => 1 + ((float)dice.NextDouble() * 2 - 1) * by;
            /// <summary>Betonung: Taktanfang stark, Taktmitte mittel, dazu ein Bogen über die ganze Melodie.</summary>
            float Stress(float at, float whole) { float b = at % bar; return (b < .01f ? 1.12f : MathF.Abs(b - bar / 2f) < .01f ? 1.02f : .9f) * (.88f + .2f * MathF.Sin(MathF.PI * Math.Clamp(at / whole, 0, 1))); }

            // Melodieinstrumente. from = Beginn in Takten, shift = Halbtöne
            public void Flute(Part p, float from, float gain, int shift = 12, float pan = .25f, bool fancy = true, bool second = false) => Lead(p, from, gain, shift, pan, fancy, second, 0);
            public void Fiddle(Part p, float from, float gain, int shift = 0, float pan = -.3f, bool fancy = true, bool second = false) => Lead(p, from, gain, shift, pan, fancy, second, 1);
            public void Horn(Part p, float from, float gain, int shift = 0, float pan = 0, bool second = false) => Lead(p, from, gain, shift, pan, false, second, 2);
            void Lead(Part p, float from, float gain, int shift, float pan, bool fancy, bool second, int kind)
            {
                float prev = 0, last = -9;
                for (int i = 0; i < p.Tune.Count; i++)
                {
                    var n = p.Tune[i]; int key = second ? Below(n.Key, p.Chords[(int)(n.At / bar) % p.Chords.Length]) : n.Key; key += shift; float e = from * bar + n.At, t = When(e) + Loose(kind == 0 ? 9 : 12), end = When(e + n.Len), len = end - t, f = Hz(key), g = gain * Stress(n.At, p.Length) * Vary(.07f); T.Pan = pan;
                    bool breath = n.Len >= bar * .6f || i == p.Tune.Count - 1; len -= breath ? .09f : kind == 0 ? .012f : 0; bool tied = kind != 2 && MathF.Abs(t - last) < .06f && n.At % bar > .01f && Math.Abs(12 * MathF.Log2(f / MathF.Max(1, prev))) < 5; float glide = tied ? prev : 0;
                    // Verzierungen: kurzer Vorschlag von oben, auf langen Tönen ein Pralltriller
                    if (fancy && !tied && n.Len >= 2 && dice.NextDouble() < .33 && t > .3f) { int up = Next(key, p, 1); float k = .055f; One(kind, t, k, Hz(up), g * .8f, 0); t += k; len -= k; glide = Hz(up); }
                    else if (fancy && n.Len >= 3 && dice.NextDouble() < .4) { int up = Next(key, p, 1); float k = MathF.Min(.085f, len * .1f), a = len * .42f; One(kind, t, a, f, g, glide); One(kind, t + a, k, Hz(up), g * .85f, f); t += a + k; len -= a + k; glide = Hz(up); }
                    One(kind, t, len, f, g, glide); prev = f; last = t + len;
                }
            }
            void One(int kind, float at, float len, float f, float g, float from) { if (kind == 0) T.Flute(at, len, f, g * .42f, from); else if (kind == 1) T.Bow(at, len, f, g, from); else T.Horn(at, MathF.Max(.12f, len - .05f), f, g * .8f, .8f); }
            /// <summary>Nächster Ton der Leiter (aus allen Tönen des Abschnitts).</summary>
            static int Next(int key, Part p, int dir) { for (int d = 1; d < 4; d++) { int k = key + dir * d; foreach (var n in p.Tune) if ((n.Key - k) % 12 == 0) return k; } return key + 2 * dir; }
            /// <summary>Zweite Stimme: Akkordton eine Terz bis Sexte unter der Melodie.</summary>
            static int Below(int key, int[] chord) { for (int d = 3; d <= 9; d++) foreach (int c in chord) if ((key - d - c) % 12 == 0) return key - d; return key - 12; }

            /// <summary>Laute allein mit der Melodie.</summary>
            public void LuteTune(Part p, float from, float gain, int shift = 0, float pan = -.1f)
            { foreach (var n in p.Tune) { T.Pan = pan; float e = from * bar + n.At, g = gain * Stress(n.At, p.Length) * Vary(.1f); T.Pluck(When(e) + Loose(10), Hz(n.Key + shift), g * 2.1f, 1.1f + .35f * n.Len, .5f); if (n.Len >= bar * .6f && dice.NextDouble() < .6) T.Pluck(When(e + n.Len * .5f) + Loose(10), Hz(n.Key + shift - 12), g * 1.1f, 1.6f, .35f); } }
            /// <summary>Töne eines Akkords aufsteigend ab einer Lage: Grundton, Quinte, Oktave, Terz, Quinte …</summary>
            static int[] Voicing(int[] c, int low) { var l = new int[6]; int root = low + ((c[0] - low) % 12 + 12) % 12; l[0] = root; l[1] = root + ((c[2] - c[0]) % 12 + 12) % 12; l[2] = root + 12; l[3] = root + 12 + ((c[1] - c[0]) % 12 + 12) % 12; l[4] = l[1] + 12; l[5] = root + 24; return l; }
            /// <summary>Zerlegte Akkorde; steps gibt je Achtel die Stimme an, -1 = Pause.</summary>
            public void Broken(Part p, float from, float gain, int[] steps, int low = 45, float pan = -.35f, float ring = 1.8f, float bright = .42f, bool pair = true)
            {
                for (int b = 0; b < p.Chords.Length; b++) { var v = Voicing(p.Chords[b], low); for (int i = 0; i < steps.Length; i++) { if (steps[i] < 0) continue; T.Pan = pan + .06f * steps[i]; float e = (from + b) * bar + i * bar / (float)steps.Length; T.Pluck(When(e) + Loose(11), Hz(v[steps[i]]), gain * (i == 0 ? 1.15f : .8f) * Vary(.14f), ring, bright, pair); } }
            }
            /// <summary>Geschlagene Laute: Bass auf die Schwere, Akkorde auf die leichten Schläge.</summary>
            public void Strum(Part p, float from, float gain, int[] on, int low = 45, float pan = -.3f)
            {
                for (int b = 0; b < p.Chords.Length; b++) { var v = Voicing(p.Chords[b], low); T.Pan = pan; T.Pluck(When((from + b) * bar) + Loose(8), Hz(v[0]), gain * 1.2f, 1.1f, .4f); T.Pluck(When((from + b) * bar + bar / 2f) + Loose(8), Hz(v[1]), gain * .95f, .9f, .4f); foreach (int o in on) { float t = When((from + b) * bar + o) + Loose(8); bool up = o % 2 == 1; for (int k = 0; k < 4; k++) T.Pluck(t + .011f * k, Hz(v[up ? 5 - k : 2 + k]), gain * .42f * Vary(.15f), .55f, .5f, false); } }
            }
            /// <summary>Bordun: Grundton und Quinte klingen durch, wie bei Drehleier und Sackpfeife.</summary>
            public void Drone(float from, float len, int key, float gain, float pan = 0)
            {
                float t = When(from * bar), whole = When((from + len) * bar) - t; int parts = Math.Max(1, (int)(whole / 5)); for (int i = 0; i < parts; i++) { float a = t + whole * i / parts, l = whole / parts; T.Pan = pan - .25f; T.Bow(a - (i > 0 ? .12f : 0), l + .1f, Hz(key), gain, 0, .15f, .5f); T.Pan = pan + .25f; T.Bow(a - (i > 0 ? .2f : 0), l + .16f, Hz(key + 7), gain * .7f, 0, .15f, .5f); }
            }
            /// <summary>Rahmentrommel: 'D' tief in der Mitte, 'd' leiser, 't' am Rand, '.' Pause; ein Zeichen je Achtel.</summary>
            public void Drum(float from, int count, float gain, string beat, float deep = 82)
            {
                for (int b = 0; b < count; b++) for (int i = 0; i < beat.Length; i++)
                    {
                        char c = beat[i]; if (c == '.') continue; float t = When((from + b) * bar + i * bar / (float)beat.Length) + Loose(7), g = gain * Vary(.12f); T.Pan = .1f;
                        if (c == 't') { T.Strike(t, g * .5f, 1.1f, .4f, T.Skin(deep * 3.4f, .13f)); T.Hiss(t, .06f, g * .10f, x => MathF.Exp(-x / .012f), _ => 900, _ => 4200); }
                        else { float k = c == 'D' ? 1 : .55f; T.Strike(t, g * .9f * k, 5, .2f, T.Skin(deep, .5f)); T.Boom(t, deep * 1.25f, deep * .82f, .11f, g * .5f * k, .03f); }
                    }
            }
            /// <summary>Schellenkranz.</summary>
            public void Bells(float from, int count, float gain, string beat)
            { for (int b = 0; b < count; b++) for (int i = 0; i < beat.Length; i++) if (beat[i] != '.') { float t = When((from + b) * bar + i * bar / (float)beat.Length) + Loose(8), g = gain * (beat[i] == 'x' ? 1 : .5f); T.Pan = .45f; T.Grains(t, .07f, 7, 1.6f, (x, a) => T.Strike(x, g * a, .16f, .2f, T.Iron(T.Between(2900, 5200), 4, .14f))); } }
            public float[] End(float hall, float wet, float db) { T.Space(hall, wet, 3000); return T.Finish(db); }
        }

        // ---------------------------------------------------------------- Stücke
        static readonly int[] Six = { 0, 2, 3, 4, 3, 2 }, Eight = { 0, 2, 3, 4, 1, 3, 4, 3 }, Slow = { 0, 2, 4, 5 }, Harp = { 0, 1, 2, 3, 4, 5, 4, 3 }, Harp6 = { 0, 1, 2, 4, 5, 3 };
        /// <summary>Errechnet ein Stück: abwechselnd linker und rechter Kanal, 44100 je Sekunde. Dauert einige Sekunden, gehört in den Hintergrund.</summary>
        public static float[] Render(int id)
        {
            var (bar, s) = Score(id); Part A = s[0], B = s[1];
            switch (id)
            {
                case 0:
                    {
                        var p = new Players(101, .30f, bar, 52, 1); p.Broken(new Part("Dm Dm C Dm", "-.24"), 0, .20f, Six); p.LuteTune(A, 4, .30f); p.Broken(A, 4, .15f, new[] { 0, -1, 2, -1, 3, -1 }); p.Flute(A, 12, .30f, 0); p.Broken(A, 12, .19f, Six); p.Fiddle(B, 20, .30f, 0); p.Broken(B, 20, .19f, Six); p.Drum(20, 8, .12f, "D...d.");
                        p.Flute(A, 28, .30f, 0); p.Fiddle(A, 28, .20f, 0, second: true); p.Broken(A, 28, .19f, Six); p.Drum(28, 8, .15f, "D..td."); p.Drone(28, 16, 38, .09f); p.Flute(B, 36, .30f, 0); p.Fiddle(B, 36, .22f, -12); p.Broken(B, 36, .19f, Six); p.Drum(36, 8, .17f, "D.td.t"); p.LuteTune(A, 44, .28f); p.Fiddle(A, 44, .15f, 0, second: true); p.Broken(A, 44, .15f, new[] { 0, -1, 2, -1, 3, -1 }); return p.End(1.7f, .30f, -15);
                    }
                case 1:
                    {
                        var p = new Players(202, .345f, bar, 40, 1); p.Broken(new Part("G G F G", "-.32"), 0, .17f, Harp, 43, .3f, 2.8f, .32f, false); p.LuteTune(A, 4, .29f); p.Broken(A, 4, .12f, Slow, 43, .3f, 2.8f, .32f, false); p.LuteTune(B, 12, .28f); p.Broken(B, 12, .15f, Harp, 43, .3f, 2.8f, .32f, false);
                        p.Flute(A, 20, .27f, 0); p.Broken(A, 20, .16f, Eight); p.Broken(A, 20, .09f, Harp, 43, .35f, 2.8f, .3f, false); p.Flute(B, 28, .27f, 0); p.Fiddle(B, 28, .15f, 0, second: true); p.Broken(B, 28, .16f, Eight); p.LuteTune(new Part("G C F G", "g4.2 b4.1 c5.1 d5.4 | e5.2 d5.1 c5.1 g4.4 | a4.2 c5.2 a4.2 f4.2 | g4.8"), 36, .25f); p.Broken(new Part("G C F G", "-.32"), 36, .12f, Slow, 43, .3f, 2.8f, .32f, false); return p.End(1.9f, .32f, -14);
                    }
                case 2:
                    {
                        var C = s[2]; var p = new Players(303, .178f, bar, 84, .35f); string d1 = "D.td.t", d2 = "D.tdtt"; p.Drum(0, 4, .20f, d1); p.Bells(2, 2, .05f, "x..o.."); int[] on = { 2, 5 };
                        void Round(Part q, int at, int who) { if (who == 0) p.Flute(q, at, .29f, 0); else if (who == 1) p.Fiddle(q, at, .30f, 0); else { p.Flute(q, at, .27f, 0); p.Fiddle(q, at, .22f, q == C ? 0 : -12); } p.Strum(q, at, .17f, on, 43); p.Drum(at, 8, .19f, who == 2 ? d2 : d1); p.Bells(at, 8, .045f, who == 2 ? "x.ox.o" : "x..o.."); }
                        Round(A, 4, 0); Round(A, 12, 2); Round(B, 20, 0); Round(C, 28, 1); Round(C, 36, 2); Round(A, 44, 1); Round(B, 52, 2); Round(C, 60, 0); Round(A, 68, 2); Round(B, 76, 2); p.Drone(12, 8, 38, .06f); p.Drone(52, 32, 38, .06f); return p.End(1.2f, .22f, -18);
                    }
                case 3:
                    {
                        var p = new Players(404, .40f, bar, 34, 1); p.Drone(0, 34, 45 - 12, .085f); p.Broken(new Part("Am Am", "-.16"), 0, .16f, Harp, 45, .3f, 3.2f, .3f, false); p.Fiddle(A, 2, .28f, 0); p.Broken(A, 2, .13f, Slow, 45, .3f, 3.4f, .3f, false); p.Flute(B, 10, .25f, 0); p.Broken(B, 10, .15f, Harp, 45, .3f, 3.2f, .3f, false);
                        p.Fiddle(A, 18, .26f, 0); p.Flute(A, 18, .16f, 0, second: true); p.Broken(A, 18, .15f, Harp, 45, .3f, 3.2f, .3f, false); p.Drum(18, 16, .10f, "D......."); p.Fiddle(B, 26, .28f, 0); p.Fiddle(B, 26, .15f, 0, .35f, false, true); p.Broken(B, 26, .15f, Harp, 45, .3f, 3.2f, .3f, false); return p.End(2.3f, .42f, -18);
                    }
                case 4:
                    {
                        var p = new Players(505, .285f, bar, 58, 1); p.Broken(new Part("Am G", "-.12"), 0, .17f, Six); p.LuteTune(A, 2, .27f); p.Broken(A, 2, .13f, new[] { 0, -1, 2, 3, -1, 2 }); p.Fiddle(A, 10, .24f, 0); p.Broken(A, 10, .17f, Six); p.Fiddle(B, 18, .25f, 0); p.Broken(B, 18, .17f, Six); p.LuteTune(B, 26, .26f); p.Broken(B, 26, .13f, new[] { 0, -1, 2, 3, -1, 2 });
                        p.Flute(A, 34, .22f, 0); p.Fiddle(A, 34, .15f, 0, second: true); p.Broken(A, 34, .16f, Six); p.Drone(34, 16, 45, .05f); p.Fiddle(B, 42, .23f, -12); p.Flute(B, 42, .17f, 0); p.Broken(B, 42, .16f, Six); p.LuteTune(A, 50, .24f); p.Broken(A, 50, .12f, new[] { 0, -1, 2, 3, -1, 2 }); return p.End(1.5f, .28f, -15);
                    }
                case 5:
                    {
                        var p = new Players(606, .178f, bar, 60, .3f); string beat = "D..dD.t.", hard = "D.tdD.tt"; p.Drum(0, 4, .30f, beat, 68); p.Drone(0, 60, 38, .11f); void Low(Part q, int at) => p.Broken(q, at, .24f, new[] { 0, -1, 0, 1, 0, -1, 1, 2 }, 38, -.35f, .7f, .5f);
                        p.Fiddle(A, 4, .30f, -12); Low(A, 4); p.Drum(4, 8, .28f, beat, 68); p.Fiddle(A, 12, .27f, 0); p.Fiddle(A, 12, .22f, -12, .3f); Low(A, 12); p.Drum(12, 8, .30f, hard, 68); p.Horn(B, 20, .25f, -12); p.Fiddle(B, 20, .2f, 0, second: true); Low(B, 20); p.Drum(20, 8, .32f, hard, 68); p.Drum(28, 4, .34f, "DdtDdtDd", 68); Low(new Part("Dm C Bb C", "-.32"), 28);
                        p.Flute(A, 32, .22f, 12); p.Fiddle(A, 32, .28f, 0); Low(A, 32); p.Drum(32, 8, .30f, hard, 68); p.Horn(B, 40, .25f, -12); p.Fiddle(B, 40, .26f, 0); Low(B, 40); p.Drum(40, 8, .33f, hard, 68); p.Horn(A, 48, .24f, -12); p.Fiddle(A, 48, .27f, 0); Low(A, 48); p.Drum(48, 8, .34f, hard, 68); p.Drum(56, 4, .30f, beat, 68); return p.End(1.3f, .22f, -16);
                    }
                case 6:
                    {
                        var p = new Players(707, .255f, bar, 52, .8f); p.Drum(0, 2, .13f, "D..d..t."); p.Broken(new Part("Em D", "-.16"), 0, .17f, Eight, 40); p.Flute(A, 2, .27f, 12); p.Broken(A, 2, .18f, Eight, 40); p.Drum(2, 16, .13f, "D..d..t."); p.LuteTune(B, 10, .27f); p.Broken(B, 10, .15f, new[] { 0, -1, 2, 3, 1, -1, 3, 4 }, 40); p.Fiddle(A, 18, .28f, 0); p.Flute(A, 18, .15f, 12, second: true); p.Broken(A, 18, .18f, Eight, 40); p.Drum(18, 16, .16f, "D.td..t."); p.Fiddle(B, 26, .28f, 0); p.Broken(B, 26, .18f, Eight, 40);
                        p.LuteTune(A, 34, .28f); p.Broken(A, 34, .14f, Slow, 40, .3f, 2.6f, .32f, false); p.Flute(B, 42, .27f, 0); p.Fiddle(B, 42, .17f, 0, second: true); p.Broken(B, 42, .18f, Eight, 40); p.Drum(42, 8, .15f, "D..d.tt."); p.Broken(new Part("G Em", "-.16"), 50, .16f, new[] { 0, 2, 3, 4, -1, -1, -1, -1 }, 40); return p.End(1.6f, .28f, -16);
                    }
                default:
                    {
                        var p = new Players(808, .42f, bar, 42, 1); p.Broken(new Part("Dm Dm", "-.12"), 0, .15f, Harp6, 38, .25f, 3.4f, .28f, false); p.Flute(A, 2, .22f, 12); p.Broken(A, 2, .14f, new[] { 0, 2, 4 }, 38, .25f, 3.4f, .28f, false); p.Fiddle(B, 10, .20f, 0); p.Broken(B, 10, .14f, Harp6, 38, .25f, 3.4f, .28f, false); p.Drone(10, 24, 38, .05f); p.Flute(A, 18, .2f, 12); p.Fiddle(A, 18, .17f, 0); p.Broken(A, 18, .14f, Harp6, 38, .25f, 3.4f, .28f, false);
                        p.Flute(B, 26, .2f, 0); p.Fiddle(B, 26, .13f, 0, second: true); p.Broken(B, 26, .14f, Harp6, 38, .25f, 3.4f, .28f, false); p.LuteTune(A, 34, .22f, 12); p.Broken(A, 34, .11f, new[] { 0, 2, 4 }, 38, .25f, 3.4f, .28f, false); return p.End(2.4f, .42f, -18);
                    }
            }
        }
    }
}
