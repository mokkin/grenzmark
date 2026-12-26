using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Grenzmark.Kapelle
{
    /// <summary>Eine Aufnahme: zwei Mikrofone, gemessene Tonhöhe, Beginn des Tons und bei gehaltenen Tönen der Lautstärkeverlauf.</summary>
    sealed class Tone
    {
        public const int Hop = 256; public string Name; public float[] X, Y; public float Key; public int On, Layer = 1, Take = 1; public float[] Env; public float Steady;
        public float Length => (X.Length - On) / (float)Dsp.Rate;
        /// <summary>Ausgleich der Lautstärke an einer Stelle: Der Anstrich bleibt, wie er war, danach hält der Ton seinen Pegel.</summary>
        public float Level(double pos)
        {
            if (Env == null) return 1; float t = (float)(pos - On) / Dsp.Rate, lead = Look(On + .28 * Dsp.Rate); if (t <= .12f) return lead; float now = Look(pos); return t >= .34f ? now : lead + (now - lead) * Dsp.Smooth((t - .12f) / .22f);
        }
        float Look(double pos) { double h = Math.Clamp(pos / Hop, 0, Env.Length - 1.001); int i = (int)h; float e = Env[i] + (Env[i + 1] - Env[i]) * (float)(h - i); return Math.Clamp(Steady / MathF.Max(1e-6f, e), .3f, 3.2f); }
    }

    /// <summary>Lädt die Aufnahmen der Instrumente, misst sie aus und bringt sie auf gleiche Lautstärke und Stimmung.</summary>
    static class Bank
    {
        public enum Kind { Held, Plucked, Struck }
        public static string Root = "toene";
        static readonly ConcurrentDictionary<string, Lazy<List<Tone>>> shelf = new();
        const string Strings = "VSCO-2-CE/Strings/", Winds = "VCSL/Aerophones/Edge-blown Aerophones/", Plucks = "VCSL/Chordophones/", Skins = "VCSL/Membranophones/Struck Membranophones/", Metal = "VCSL/Idiophones/Struck Idiophones/", Old = "VSCO-2-CE/VSCO 1 Percussion/drums/";

        // Oktave: Manche Sammlungen zählen eine Oktave tiefer, dann kommen zwölf Halbtöne dazu
        public static List<Tone> Fiddle => Get(Strings + "Solo Violin/Arco Vib", Kind.Held, 0);
        public static List<Tone> FiddleShort => Get(Strings + "Solo Violin/spic", Kind.Plucked, 12);
        public static List<Tone> Viol => Get(Strings + "Solo Contrabass/SusNV", Kind.Held, 12);
        public static List<Tone> ViolSoft => Get(Strings + "Solo Contrabass/SusVib", Kind.Held, 12);
        public static List<Tone> ViolPluck => Get(Strings + "Solo Contrabass/Pizz", Kind.Plucked, 12);
        public static List<Tone> Celli => Get(Strings + "Cello Section/susvib", Kind.Held, 12);
        public static List<Tone> CelliShort => Get(Strings + "Cello Section/spic", Kind.Plucked, 12);
        public static List<Tone> Violas => Get(Strings + "Viola Section/susvib", Kind.Held, 12);
        public static List<Tone> Horn => Get("VSCO-2-CE/Brass/F Horn/sus", Kind.Held, 12);
        public static List<Tone> Sackbut => Get("VSCO-2-CE/Brass/Tenor Trombone/sus", Kind.Held, 12);
        public static List<Tone> Trumpet => Get("VSCO-2-CE/Brass/Trumpet/sus", Kind.Held, 12);
        public static List<Tone> Shawm => Get("VSCO-2-CE/Woodwinds/Oboe/Sus", Kind.Held, 12);
        public static List<Tone> ShawmShort => Get("VSCO-2-CE/Woodwinds/Oboe/Stacc", Kind.Plucked, 12);
        public static List<Tone> Alto => Get(Winds + "Baroque Alto Recorder/Sustain", Kind.Held, 12);
        public static List<Tone> AltoWarm => Get(Winds + "Baroque Alto Recorder/SusVib", Kind.Held, 12);
        public static List<Tone> AltoShort => Get(Winds + "Baroque Alto Recorder/Staccato", Kind.Plucked, 12);
        public static List<Tone> Tenor => Get(Winds + "Baroque Tenor Recorder/Sustain", Kind.Held, 12);
        public static List<Tone> Soprano => Get(Winds + "Baroque Soprano Recorder/Sustain", Kind.Held, 12);
        public static List<Tone> Bass => Get(Winds + "Baroque Bass Recorder/Sustain", Kind.Held, 12);
        public static List<Tone> Organ => Get(Winds + "Renaissance Organ/8'", Kind.Held, 12);
        public static List<Tone> Pipe => Get("Dudelsack/samples", Kind.Held, 0, "^[A-G]");
        public static List<Tone> PipeDrone => Get("Dudelsack/samples", Kind.Held, 0, "^drone");
        public static List<Tone> Lute => Get("Gitarre/samples", Kind.Plucked, 0);
        public static List<Tone> Harp => Get(Plucks + "Composite Chordophones/Folk Harp", Kind.Plucked, 12);
        public static List<Tone> Cittern => Get(Plucks + "Composite Chordophones/Strumstick/Finger", Kind.Plucked, 12);
        public static List<Tone> Psaltery => Get(Plucks + "Zithers/Psaltery, Bowed and Plucked/Pluck", Kind.Plucked, 12);
        public static List<Tone> BowedPsaltery => Get(Plucks + "Zithers/Psaltery, Bowed and Plucked/LongBow", Kind.Held, 12);
        public static List<Tone> FrameDeep => Get(Skins + "Frame Drum", Kind.Struck, 0, "^HDrumL_Hit_");
        public static List<Tone> FrameHigh => Get(Skins + "Frame Drum", Kind.Struck, 0, "^HDrumS_Hit_");
        public static List<Tone> FrameTap => Get(Skins + "Frame Drum", Kind.Struck, 0, "^HDrumS_HitMuted_v3");
        public static List<Tone> FrameSlap => Get(Skins + "Frame Drum", Kind.Struck, 0, "^HDrumL_HitMuted_v3");
        public static List<Tone> Field => Get(Old + "tenor/tenor_lower", Kind.Struck, 0);
        public static List<Tone> FieldHigh => Get(Old + "tenor/tenor_higher", Kind.Struck, 0);
        public static List<Tone> Great => Get(Old + "other/ethnic/giant/mallet", Kind.Struck, 0);
        public static List<Tone> Snare => Get(Skins + "Snare Drum, Rope Tension/Low", Kind.Struck, 0, "_tsn_|_sn_");
        /// <summary>Kesselpauken eins bis fünf; ihre Grundtöne liegen bei f, h, d, e und g.</summary>
        public static List<Tone> Kettle(int size) => Get("VSCO-2-CE/Percussion/Timpani", Kind.Struck, 0, "^Timpani" + size + "_Hit");
        public static List<Tone> Clash => Get(Metal + "Clash Cymbals 1", Kind.Struck, 0, "_(ff|mf)");
        public static List<Tone> ClashShort => Get(Metal + "Clash Cymbals 1", Kind.Struck, 0, "_short");
        public static List<Tone> Tambourine => Get(Metal + "Tambourine 1", Kind.Struck, 0, "Hit|Shake");
        public static List<Tone> Bells => Get(Metal + "Sleigh Bells", Kind.Struck, 0, "Hit|hit");
        public static List<Tone> Block => Get(Metal + "Woodblock", Kind.Struck, 0, "^wood_click_(f|ff|mp)");
        public static List<Tone> Box => Get(Metal + "Cajon", Kind.Struck, 0, "_hit1_(f|mp)");
        public static List<Tone> Hand => Get(Metal + "Hand Bells, Nepalese", Kind.Struck, 0, "^HB_1");
        public static List<Tone> Chimes => Get(Metal + "Tubular Bells 1", Kind.Plucked, 12);

        static List<Tone> Get(string folder, Kind kind, int octave, string only = null) => shelf.GetOrAdd(folder + "|" + only, _ => new Lazy<List<Tone>>(() => Load(folder, kind, octave, only))).Value;

        static List<Tone> Load(string folder, Kind kind, int octave, string only)
        {
            string dir = Path.Combine(Root, folder); if (!Directory.Exists(dir)) throw new Exception($"Aufnahmen fehlen: {dir} (zuerst holen.sh ausführen)");
            var files = Directory.GetFiles(dir).Where(f => f.EndsWith(".wav") || f.EndsWith(".flac")).Where(f => only == null || Regex.IsMatch(Path.GetFileName(f), only)).OrderBy(f => f, StringComparer.Ordinal).ToArray(); var tones = new Tone[files.Length];
            // Erst alle lesen: X soll bei jedem Ton dasselbe, nämlich das nähere Mikrofon sein
            var raw = new float[files.Length][]; var near = new double[files.Length]; Parallel.For(0, files.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { var f = raw[i] = Decode(files[i]); double a = 1e-9, b = 1e-9; for (int k = 0; k + 1 < f.Length; k += 2) { a += f[k] * f[k]; b += f[k + 1] * f[k + 1]; } near[i] = Math.Log(b / a); });
            bool swap = near.Average() > 0; Parallel.For(0, files.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { tones[i] = Prepare(files[i], raw[i], swap, kind, octave); raw[i] = null; }); return tones.Where(t => t != null).ToList();
        }
        static readonly int[] steps = { 9, 11, 0, 2, 4, 5, 7 };
        static Tone Prepare(string file, float[] raw, bool swap, Kind kind, int octave)
        {
            string name = Path.GetFileNameWithoutExtension(file); var t = new Tone { Name = name }; int n = raw.Length / 2; t.X = new float[n]; t.Y = new float[n]; for (int i = 0; i < n; i++) { t.X[i] = raw[i * 2 + (swap ? 1 : 0)]; t.Y[i] = raw[i * 2 + (swap ? 0 : 1)]; } if (n < 2000) return null;
            var m = Regex.Match(name, @"(?:^|_)([A-Ga-g])(#?)(\d)(?=$|_)"); float key = 60; if (m.Success) key = steps[char.ToUpper(m.Groups[1].Value[0]) - 'A'] + (m.Groups[2].Value == "#" ? 1 : 0) + 12 * (m.Groups[3].Value[0] - '0' + 1) + octave;
            var v = Regex.Match(name, @"_vl?(\d)"); if (v.Success) t.Layer = v.Groups[1].Value[0] - '0'; else t.Layer = Regex.IsMatch(name, @"_(f|ff|fff)(_|$)") ? 3 : Regex.IsMatch(name, @"_(mf|mp)(_|$)") ? 2 : 1; var r = Regex.Match(name, @"(?:rr|RR|_)(\d+)$"); if (r.Success) t.Take = int.Parse(r.Groups[1].Value);
            var mid = t.X; var w = Dsp.Weigh(mid); int win = kind == Kind.Held ? 220 : 88; float peak = 0; var fast = new float[n / win]; for (int i = 0; i < fast.Length; i++) { fast[i] = Dsp.Rms(mid, i * win, (i + 1) * win); peak = MathF.Max(peak, fast[i]); }
            float level; if (kind == Kind.Held)
            {
                // Fester Teil des Tons: Mittelwert aus der ersten Hälfte ohne den Anfang
                level = Dsp.Rms(mid, (int)(n * .12f), (int)(n * .6f)); int on = 0; while (on < fast.Length - 1 && fast[on] < level * .2f) on++; t.On = on * win; t.Key = Dsp.Pitch(mid, t.On + (int)(.35f * Dsp.Rate), (int)(1.6f * Dsp.Rate), key);
                float loud = Dsp.Rms(w, t.On + (int)(.4f * Dsp.Rate), t.On + (int)(3.2f * Dsp.Rate)); float s = .1f / MathF.Max(1e-6f, loud); int hops = n / Tone.Hop + 2; t.Env = new float[hops]; int wide = (int)(.22f * Dsp.Rate); var sum = new double[n + 1]; for (int i = 0; i < n; i++) sum[i + 1] = sum[i] + mid[i] * (double)mid[i] * s * s;
                for (int h = 0; h < hops; h++) { int c = h * Tone.Hop, a = Math.Clamp(c - wide, 0, n), b = Math.Clamp(c + wide, 0, n); t.Env[h] = b > a ? (float)Math.Sqrt((sum[b] - sum[a]) / (b - a)) : 1e-6f; } t.Steady = Dsp.Rms(mid, t.On + (int)(.4f * Dsp.Rate), t.On + (int)(3.2f * Dsp.Rate)) * s; Scale(t, s);
            }
            else
            {
                int on = 0; while (on < fast.Length - 1 && fast[on] < peak * .12f) on++; t.On = Math.Max(0, on * win - 40); if (kind == Kind.Plucked) t.Key = m.Success ? Dsp.Pitch(mid, t.On + (int)(.06f * Dsp.Rate), (int)(.8f * Dsp.Rate), key) : key;
                float loud = Dsp.Rms(w, t.On, t.On + (int)((kind == Kind.Struck ? .22f : .4f) * Dsp.Rate)); Scale(t, .1f / MathF.Max(1e-6f, loud));
            }
            int tail = Math.Min(n, 3000); for (int i = 0; i < tail; i++) { float g = i / (float)tail; t.X[n - 1 - i] *= g; t.Y[n - 1 - i] *= g; } if (MathF.Abs(t.Key - key) > .9f) t.Key = key; return t;
        }
        static void Scale(Tone t, float g) { for (int i = 0; i < t.X.Length; i++) { t.X[i] *= g; t.Y[i] *= g; } }
        static float[] Decode(string file)
        {
            var i = new ProcessStartInfo("ffmpeg") { RedirectStandardOutput = true, UseShellExecute = false }; foreach (var a in new[] { "-v", "error", "-i", file, "-f", "f32le", "-ac", "2", "-ar", Dsp.Rate.ToString(), "-" }) i.ArgumentList.Add(a);
            using var p = Process.Start(i); using var m = new MemoryStream(); p.StandardOutput.BaseStream.CopyTo(m); p.WaitForExit(); if (p.ExitCode != 0) throw new Exception("ffmpeg kann " + file + " nicht lesen"); var b = m.ToArray(); var f = new float[b.Length / 4]; Buffer.BlockCopy(b, 0, f, 0, f.Length * 4); return f;
        }
    }
}
