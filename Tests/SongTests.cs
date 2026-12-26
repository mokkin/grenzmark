using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Grenzmark.Art;
using Grenzmark.Kapelle;

static partial class Program
{
    /// <summary>Prüft Satz und Dateien aller Musikstücke: volle Takte, Zusammenklang der Stimmen, zu jedem Stück eine heile Ogg-Datei.</summary>
    static void SongTests()
    {
        Console.WriteLine("Musik"); string bars = "", chords = "", clash = "", cross = "", deep = ""; int n = Songs.List.Length, notes = 0;
        for (int id = 0; id < n; id++)
        {
            var (bar, parts) = Score.Piece(id); bool old = id >= 9 && id <= 11 || id == 14 || id == 15;     // überlieferte Weisen dürfen mehr Vorhalte haben
            for (int k = 0; k < parts.Length; k++)
            {
                var p = parts[k]; string name = $" {Songs.List[id].name} {(char)('A' + k)}"; var tune = Score.Read(p.Tune, out _);
                foreach (var (voice, text) in p.Voices())
                {
                    var l = Score.Read(text, out float length); notes += l.Count; if (MathF.Abs(length - bar * p.Chords.Length) > .01f) bars += $"{name} {voice} ({length} statt {bar * p.Chords.Length})";
                    foreach (var note in l) if ((int)(note.At / bar) != (int)((note.At + note.Len - .01f) / bar)) bars += $"{name} {voice} (Ton über den Taktstrich bei {note.At})";
                    // Auf jeder Taktschwere soll ein Akkordton liegen, höchstens ein Vorhalt je Abschnitt; der Bass kennt keine Ausnahme
                    int off = l.Count(x => x.At % bar < .01f && !p.Chords[(int)(x.At / bar)].Open && !p.Chords[(int)(x.At / bar)].Holds(x.Key)); if (off > (old ? 3 : voice == "Bass" ? 0 : 1)) chords += $"{name} {voice} ({off})";
                    if (voice == "Melodie" || voice == "Auszierung") continue;
                    foreach (var x in l) foreach (var t in tune)
                        {
                            if (t.At > x.At + .01f || t.At + t.Len < x.At + .01f) continue; int gap = t.Key - x.Key, k12 = ((gap % 12) + 12) % 12; bool heavy = x.At % (bar / 2f) < .01f && MathF.Abs(t.At - x.At) < .01f;
                            if (gap < 0) cross += $"{name} {voice} bei {x.At}"; if (heavy && voice == "Unterstimme" && (k12 == 1 || k12 == 2 || k12 == 6 || k12 == 10 || k12 == 11)) clash += $"{name} bei {x.At}"; if (voice == "Bass" && x.Key > 57) deep += $"{name} bei {x.At}";
                        }
                }
            }
        }
        Check(bars == "", $"alle Takte vollständig, {notes} Noten" + bars); Check(chords == "", "Stimmen passen zu den Akkorden" + chords); Check(clash == "", "Unterstimmen klingen auf den schweren Zeiten mit der Melodie zusammen" + clash); Check(cross == "", "keine Unterstimme über der Melodie" + cross); Check(deep == "", "Bässe bleiben tief" + deep);
        string bad = "", odd = ""; float all = 0; double size = 0; string root = Path.Combine(AppContext.BaseDirectory, "../../../../musik"); var known = new HashSet<string>();
        for (int i = 0; i < n; i++)
        {
            var (name, mood, file) = Songs.List[i]; string path = Path.Combine(root, file + ".ogg"); known.Add(file + ".ogg"); if (!File.Exists(path)) { bad += $" {name} fehlt"; continue; }
            var b = File.ReadAllBytes(path); var (rate, channels, length, title) = Ogg(b); bool brief = mood == Songs.Mood.Win || mood == Songs.Mood.Lose; all += length; size += b.Length; if (rate != 44100 || channels != 2 || title != name) bad += $" {name} ({rate} Hz, {channels} Kanäle, Titel „{title}“)"; if (brief ? length < 6 || length > 30 : length < 75 || length > 150) odd += $" {name} {length:0} s";
        }
        foreach (var f in Directory.Exists(root) ? Directory.GetFiles(root, "*.ogg") : Array.Empty<string>()) if (!known.Contains(Path.GetFileName(f))) bad += $" {Path.GetFileName(f)} gehört zu keinem Stück";
        string calls = Path.Combine(root, "signale"); int total = Songs.Calls.Sum(c => c.takes); float spoken = 0; if (Directory.Exists(calls) && Directory.GetFiles(calls, "*.ogg").Length != total) bad += " falsche Zahl von Signalen";
        foreach (var (tone, file, takes) in Songs.Calls) for (int v = 1; v <= takes; v++) { string path = Path.Combine(calls, $"{file}-{v}.ogg"); if (!File.Exists(path)) { bad += $" {file}-{v} fehlt"; continue; } var (rate, channels, length, _) = Ogg(File.ReadAllBytes(path)); spoken += length; if (rate != 44100 || channels != 2 || length < .4f || length > 6) bad += $" {file}-{v} ({rate} Hz, {channels} Kanäle, {length:0.0} s)"; }
        Console.WriteLine($"   {total} Signale, zusammen {spoken:0} s");
        Check(bad == "", $"zu jedem der {n} Stücke eine heile Datei ({all / 60:0.0} min, {size / 1e6:0.0} MB)" + bad); Check(odd == "", "Längen passen" + odd); foreach (Songs.Mood m in Enum.GetValues(typeof(Songs.Mood))) if (!Songs.List.Any(s => s.mood == m)) bad += " " + m; Check(bad == "", "für jede Stimmung ein Stück" + bad);
    }
    /// <summary>Liest Abtastrate, Kanäle, Länge und Titel aus einer Ogg-Vorbis-Datei und prüft, dass die Seiten lückenlos aufeinander folgen.</summary>
    static (int rate, int channels, float length, string title) Ogg(byte[] b)
    {
        int at = 0, rate = 0, channels = 0; long last = 0; string title = ""; while (at + 27 <= b.Length) { if (b[at] != 'O' || b[at + 1] != 'g' || b[at + 2] != 'g' || b[at + 3] != 'S') return (0, 0, 0, "beschädigt"); long pos = BitConverter.ToInt64(b, at + 6); int segs = b[at + 26], body = 0; for (int i = 0; i < segs; i++) body += b[at + 27 + i]; int data = at + 27 + segs; if (at == 0) { channels = b[data + 11]; rate = BitConverter.ToInt32(b, data + 12); } if (pos > 0) last = pos; at = data + body; }
        var key = Encoding.ASCII.GetBytes("title="); for (int i = 0; i + key.Length < Math.Min(b.Length, 8000) && title == ""; i++) { int k = 0; while (k < key.Length && char.ToLowerInvariant((char)b[i + k]) == key[k]) k++; if (k == key.Length) title = Encoding.UTF8.GetString(b, i + k, BitConverter.ToInt32(b, i - 4) - k); }
        return at == b.Length && rate > 0 ? (rate, channels, last / (float)rate, title) : (0, 0, 0, "unvollständig");
    }
}
