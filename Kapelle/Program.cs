using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Grenzmark.Art;
using Grenzmark.Kapelle;

// Aufruf: dotnet run -c Release -- spielen [Zielordner] [Nummern]   spielt die Stücke ein (Aufnahmen in ./toene oder unter KAPELLE_TOENE)
//         dotnet run -c Release -- signale [Zielordner] [Namen]     spielt die kurzen Signale ein
//         dotnet run -c Release -- messen Gruppe                    zeigt die Messwerte einer Instrumentengruppe
Bank.Root = Environment.GetEnvironmentVariable("KAPELLE_TOENE") ?? Path.Combine(AppContext.BaseDirectory, "../../../toene");
string what = args.Length > 0 ? args[0] : "spielen";
if (what == "messen")
{
    var bank = (System.Collections.Generic.List<Tone>)typeof(Bank).GetProperty(args[1]).GetValue(null); foreach (var t in bank.OrderBy(t => t.Key)) Console.WriteLine($"{t.Name,-44} Ton {t.Key,6:0.00}  Lage {t.Layer} Fassung {t.Take}  Beginn {t.On * 1000f / Dsp.Rate,4:0} ms  Länge {t.Length,5:0.0} s"); return;
}
string folder = args.Length > 1 ? args[1] : Path.Combine(AppContext.BaseDirectory, "../../../../musik", what == "signale" ? "signale" : ""); Directory.CreateDirectory(folder); bool wav = Environment.GetEnvironmentVariable("WAV") == "1", stems = Environment.GetEnvironmentVariable("STIMMEN") == "1";
if (what == "signale")
{
    foreach (var (tone, file, takes) in Songs.Calls) if (args.Length < 3 || args.Skip(2).Contains(file)) for (int take = 0; take < takes; take++)
            {
                var (e, hall, aim) = Signals.Arrange(tone, take); string name = $"{file}-{take + 1}"; var (l, r, loud) = Perform(e, hall, name); (l, r) = Master.Brief(l, r, aim, -1.2f); Save(name, name, l, r);
                Console.WriteLine($"{name,-14} {l.Length / (float)Dsp.Rate:0.00} s  lauteste Stelle {Master.Loudest(l, r):0.0} LUFS  Spitze {Top(l, r):0.00}   " + string.Join("  ", e.Players.Select((p, i) => $"{p.Name} {loud[i]:0.0}")));
            }
    return;
}
var ids = args.Length > 2 ? args.Skip(2).Select(int.Parse).ToArray() : Enumerable.Range(0, Songs.List.Length).ToArray();
foreach (int id in ids)
{
    var clock = Stopwatch.StartNew(); var (title, _, file) = Songs.List[id]; var (e, hall, lufs) = Works.Arrange(id); var (l, r, loud) = Perform(e, hall, file); Master.Finish(l, r, lufs, -1.2f, e.Ring); Save(file, title, l, r); int n = l.Length;
    Console.WriteLine($"{id,2} {title,-22} {n / Dsp.Rate / 60}:{n / Dsp.Rate % 60:00}  Lautheit {Master.Loudness(l, r):0.0} LUFS  Spitze {Top(l, r):0.00}  {new FileInfo(Path.Combine(folder, file) + ".ogg").Length / 1e6:0.00} MB  in {clock.Elapsed.TotalSeconds:0.0} s"); Console.WriteLine("     " + string.Join("  ", e.Players.Select((p, i) => $"{p.Name} {loud[i]:0.0}")));
}

// Alle Spieler im selben Raum: jeder auf seinen Pegel gebracht, an seinen Platz gestellt, dazu der gemeinsame Nachhall
(float[] l, float[] r, float[] loud) Perform(Ensemble e, Hall hall, string file)
{
    int n = (int)(e.Length * Dsp.Rate); var l = new float[n]; var r = new float[n]; var send = new float[n]; var gate = new object(); var loud = new float[e.Players.Count];
    Parallel.For(0, e.Players.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
    {
        var p = e.Players[i]; bool wide = p.Wide > 0; var a = new float[n]; var b = wide ? new float[n] : null; p.Render(a, b); float have = Master.Loudness(a, b ?? a) - (wide ? 0 : 3), g = Dsp.Db(-20 + p.Gain - have); loud[i] = have < -60 ? -99 : -20 + p.Gain; if (have < -60) g = 0; for (int k = 0; k < n; k++) a[k] *= g; if (wide) for (int k = 0; k < n; k++) b[k] *= g; var ol = new float[n]; var or = new float[n]; for (int k = 0; k < (wide ? 2 : 1); k++) { var (hl, hr) = hall.Early(p.Angle + (wide ? (k * 2 - 1) * p.Wide / 2 : 0), p.Far, 11 + i * 2 + k); Dsp.Convolve(k == 0 ? a : b, hl, hr, ol, or, wide ? .7f : 1); }
        float s = hall.Send(p.Far) * (wide ? .7f : 1); lock (gate) { for (int k = 0; k < n; k++) { l[k] += ol[k]; r[k] += or[k]; send[k] += s * (a[k] + (b != null ? b[k] : 0)); } }
        if (stems) { float peak = 0; foreach (var v in ol) peak = MathF.Max(peak, MathF.Abs(v)); foreach (var v in or) peak = MathF.Max(peak, MathF.Abs(v)); Files.Wav(Path.Combine(folder, $"{file}-{i:00}-{p.Name}.wav"), ol, or, .8f / MathF.Max(.01f, peak)); }
    });
    hall.Ring(send, l, r); return (l, r, loud);
}
float Top(float[] l, float[] r) { float top = 0; for (int k = 0; k < l.Length; k++) top = MathF.Max(top, MathF.Max(MathF.Abs(l[k]), MathF.Abs(r[k]))); return top; }
void Save(string file, string title, float[] l, float[] r) { string target = Path.Combine(folder, file); Files.Wav(target + ".wav", l, r, 1); Files.Ogg(target + ".wav", target + ".ogg", title); if (!wav) File.Delete(target + ".wav"); }

static class Files
{
    public static void Wav(string file, float[] l, float[] r, float gain)
    {
        using var w = new BinaryWriter(File.Create(file)); int n = l.Length, bytes = n * 6; w.Write("RIFF"u8.ToArray()); w.Write(36 + bytes); w.Write("WAVEfmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(Dsp.Rate); w.Write(Dsp.Rate * 6); w.Write((short)6); w.Write((short)24); w.Write("data"u8.ToArray()); w.Write(bytes);
        var b = new byte[bytes]; int o = 0; for (int i = 0; i < n * 2; i++) { int q = (int)(Math.Clamp((i % 2 == 0 ? l : r)[i / 2] * gain, -1f, 1f) * 8388607); b[o++] = (byte)q; b[o++] = (byte)(q >> 8); b[o++] = (byte)(q >> 16); } w.Write(b);
    }
    public static void Ogg(string wav, string ogg, string title)
    {
        var i = new ProcessStartInfo("ffmpeg") { UseShellExecute = false }; foreach (var a in new[] { "-v", "error", "-y", "-i", wav, "-map_metadata", "-1", "-metadata", "title=" + title, "-metadata", "artist=Grenzmark", "-c:a", "libvorbis", "-q:a", "4.5", "-fflags", "+bitexact", "-flags:a", "+bitexact", ogg }) i.ArgumentList.Add(a); using var p = Process.Start(i); p.WaitForExit(); if (p.ExitCode != 0) throw new Exception("ffmpeg konnte " + ogg + " nicht schreiben");
    }
}
