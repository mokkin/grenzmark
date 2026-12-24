using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Grenzmark.Art;

static partial class Program
{
    /// <summary>Prüft Noten und Klang aller Musikstücke; mit einem Ordner als zweitem Argument werden sie als WAV abgelegt.</summary>
    static void SongTests(string folder)
    {
        Console.WriteLine("Musik"); string bars = "", clash = ""; int n = Songs.List.Length;
        for (int id = 0; id < n; id++)
        {
            var (bar, parts) = Songs.Score(id);
            for (int k = 0; k < parts.Length; k++)
            {
                var p = parts[k]; string name = $" {Songs.List[id].name} {(char)('A' + k)}"; if (MathF.Abs(p.Length - bar * p.Chords.Length) > .01f) bars += $"{name} ({p.Length} statt {bar * p.Chords.Length})";
                // Auf jeder Taktschwere soll ein Akkordton liegen, höchstens ein Vorhalt je Abschnitt
                int off = 0; foreach (var note in p.Tune) if (note.At % bar < .01f && !p.Chords[(int)(note.At / bar)].Contains(note.Key % 12)) off++; if (off > 1) clash += $"{name} ({off})";
                foreach (var note in p.Tune) if ((int)(note.At / bar) != (int)((note.At + note.Len - .01f) / bar)) bars += $"{name} (Ton über den Taktstrich bei {note.At})";
            }
        }
        Check(bars == "", "alle Takte vollständig" + bars); Check(clash == "", "Melodien passen zu den Akkorden" + clash);
        // Stimmung: Die Instrumente müssen untereinander sauber klingen
        string flat = ""; float worst = 0; foreach (int key in new[] { 50, 57, 62, 69, 74, 81 }) for (int k = 0; k < 3; k++)
            { var t = new Track(1.6f, 5); float hz = 440 * MathF.Pow(2, (key - 69) / 12f); if (k == 0) t.Pluck(.1f, hz, .5f, 1.8f, .45f, false); else if (k == 1) t.Bow(.1f, 1.3f, hz, .4f, 0, 0); else t.Flute(.1f, 1.3f, hz, .3f); float c = Cents(t.L, hz); if (MathF.Abs(c) > worst) worst = MathF.Abs(c); if (MathF.Abs(c) > 12) flat += $" {"Laute Fidel Flöte".Split(' ')[k]} {key}: {c:0} Cent"; }
        Check(flat == "", $"Instrumente gestimmt (größte Abweichung {worst:0.0} Cent){flat}");
        var made = new float[n][]; var ms = new double[n]; Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { var t = Stopwatch.StartNew(); made[i] = Songs.Render(i); ms[i] = t.Elapsed.TotalMilliseconds; });
        string bad = "", hole = "", edge = "";
        for (int i = 0; i < n; i++)
        {
            var m = made[i]; float len = m.Length / 2 / (float)Tones.Rate, peak = 0; double sum = 0; foreach (var x in m) { peak = MathF.Max(peak, MathF.Abs(x)); sum += x * x; if (float.IsNaN(x)) peak = 9; }
            int win = Tones.Rate; float quiet = 9, gap = 0; for (int a = win * 2; a + win * 2 < m.Length - win * 12; a += win) { double e = 0; for (int k = 0; k < win * 2; k++) e += m[a + k] * m[a + k]; float r = (float)Math.Sqrt(e / win / 2); if (r < quiet) { quiet = r; gap = a / 2f / Tones.Rate; } }
            float rms = (float)Math.Sqrt(sum / m.Length); Console.WriteLine($"   {Songs.List[i].name,-20} {len / 60:0.0} min  Spitze {peak:0.00}  mittlerer Pegel {20 * MathF.Log10(rms):0.0} dB  leiseste Sekunde {20 * MathF.Log10(quiet):0.0} dB bei {gap:0} s  gerechnet in {ms[i] / 1000:0.0} s");
            if (peak > .95f || rms < .01f) bad += " " + Songs.List[i].name; if (quiet < rms * .06f) hole += $" {Songs.List[i].name} bei {gap:0} s"; if (MathF.Abs(m[0]) > .02f || MathF.Abs(m[^1]) > .002f) edge += " " + Songs.List[i].name; if (folder != null) Wav(Path.Combine(folder, $"{i + 1}-{Songs.List[i].name}.wav"), m);
        }
        Check(bad == "", "keine Übersteuerung, überall hörbarer Pegel" + bad); Check(hole == "", "keine Löcher" + hole); Check(edge == "", "kein Knacken an Anfang und Ende" + edge);
    }
    /// <summary>Abweichung vom Sollton: größte Selbstähnlichkeit nahe zehn Schwingungen.</summary>
    static float Cents(float[] x, float hz)
    {
        int a = Tones.Rate / 2, n = Tones.Rate / 4; float p = Tones.Rate / hz * 10, best = -9, at = 0; int lo = (int)(p * .965f), hi = (int)(p * 1.035f) + 1; var r = new float[hi - lo + 1];
        for (int d = lo; d <= hi; d++) { double s = 0, e = 0; for (int i = a; i < a + n; i++) { s += x[i] * x[i + d]; e += x[i + d] * x[i + d]; } r[d - lo] = (float)(s / Math.Sqrt(e + 1e-9)); }
        for (int i = 1; i + 1 < r.Length; i++) if (r[i] > best && r[i] >= r[i - 1] && r[i] >= r[i + 1]) { best = r[i]; float q = r[i - 1] - 2 * r[i] + r[i + 1]; at = lo + i + (q == 0 ? 0 : .5f * (r[i - 1] - r[i + 1]) / q); }
        return 1200 * MathF.Log2(p / MathF.Max(1, at));
    }
}
