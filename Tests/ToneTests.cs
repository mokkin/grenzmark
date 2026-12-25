using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Grenzmark.Art;

static partial class Program
{
    /// <summary>Prüft alle Geräusche in allen Fassungen; mit einem Ordner als zweitem Argument werden sie als WAV abgelegt.</summary>
    static void ToneTests(string folder)
    {
        Console.WriteLine("Geräusche"); var sw = Stopwatch.StartNew();
        var all = (from Sfx s in Enum.GetValues(typeof(Sfx)) from v in Enumerable.Range(0, Tones.Variants(s)) select (s, v)).ToArray(); var made = new float[all.Length][]; var ms = new double[all.Length];
        Parallel.For(0, all.Length, i => { var t = Stopwatch.StartNew(); made[i] = Tones.Render(all[i].s, all[i].v); ms[i] = t.Elapsed.TotalMilliseconds; });
        Console.WriteLine($"   {all.Length} Fassungen, {made.Sum(m => m.Length) / 2 / (float)Tones.Rate:0} s Klang, {made.Sum(m => (long)m.Length) * 2 / 1048576f:0.0} MB, erzeugt in {sw.ElapsedMilliseconds} ms (Rechenzeit {ms.Sum():0} ms, längste {all[Array.IndexOf(ms, ms.Max())].s} {ms.Max():0} ms)");
        string bad = "", edge = "", still = "", offset = "";
        for (int i = 0; i < all.Length; i++)
        {
            var m = made[i]; string name = all[i].s + "-" + all[i].v; float peak = m.Max(x => MathF.Abs(x));
            if (m.Any(x => float.IsNaN(x) || MathF.Abs(x) > .95f)) bad += " " + name; if (peak < .008f) still += " " + name; if (MathF.Abs(m.Average()) > .003f) offset += " " + name;
            if (MathF.Abs(m[0]) > .02f || MathF.Abs(m[^1]) > .002f || MathF.Abs(m[^2]) > .002f) edge += " " + name;
            if (folder != null) Wav(Path.Combine(folder, name + ".wav"), m);
        }
        Check(bad == "", "keine Übersteuerung, keine ungültigen Werte" + bad); Check(still == "", "alle hörbar" + still); Check(offset == "", "kein Gleichanteil" + offset); Check(edge == "", "kein Knacken an Anfang und Ende" + edge);
        var played = Songs.Calls.Select(c => c.tone).Concat(new[] { Sfx.Win, Sfx.Lose }).ToHashSet(); Check(Enum.GetValues(typeof(Sfx)).Cast<Sfx>().All(x => Tones.Variants(x) == 0 == played.Contains(x)), "jeder Ton wird errechnet oder ist eingespielt, keiner beides");
        Check(Tones.Render(Sfx.Chop, 1).SequenceEqual(Tones.Render(Sfx.Chop, 1)) && !Tones.Render(Sfx.Chop, 1).SequenceEqual(Tones.Render(Sfx.Chop, 2)), "Fassungen wiederholbar und verschieden");
    }
    static void Wav(string path, float[] d)
    {
        using var f = new BinaryWriter(File.Create(path)); void T(string s) { foreach (char c in s) f.Write((byte)c); }
        T("RIFF"); f.Write(36 + d.Length * 2); T("WAVEfmt "); f.Write(16); f.Write((short)1); f.Write((short)2); f.Write(Tones.Rate); f.Write(Tones.Rate * 4); f.Write((short)4); f.Write((short)16); T("data"); f.Write(d.Length * 2); foreach (var x in d) f.Write((short)(x * 32767));
    }
}
