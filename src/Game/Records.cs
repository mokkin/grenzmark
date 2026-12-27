using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Grenzmark.Net;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Spielstände und Aufzeichnungen auf der Platte: aufzählen, lesen, behalten, aufräumen.</summary>
    static class Records
    {
        /// <summary>So viele Aufzeichnungen bleiben von selbst erhalten; ein Plus am Ende des Namens schützt eine auf Dauer.</summary>
        public const int Keep = 20;
        const string Stamp = "yyyy-MM-dd HH-mm-ss";
        static readonly Regex own = new Regex(@"^\d{4}-\d\d-\d\d \d\d-\d\d-\d\d( \d+)?\.gmrec$");

        /// <summary>Was in der Liste von einer Partie zu sehen ist.</summary>
        public sealed class Entry
        {
            public string File, Fault; public bool Tape, Kept, Net, Guest, Saved, Lost; public DateTime When, Began; public int Seconds, Slot, Winner = -1; public MapType Map; public (string Name, int Id, int Team, bool Human)[] Players = Array.Empty<(string, int, int, bool)>();
            /// <summary>Der Inhalt ist gelesen.</summary>
            public volatile bool Read;
            /// <summary>Abgebrochene Partie, die sich fortsetzen lässt und nicht ohnehin zuletzt von Hand gespeichert wurde.</summary>
            public bool Open => Tape && !Guest && Winner < 0 && !Lost && !Saved && Seconds >= 30 && Fault == null;
            public bool Won => Winner >= 0 && Array.Exists(Players, p => p.Id == Slot && p.Team == Winner);
        }

        public static string Saves => ProjectSettings.GlobalizePath("user://saves");
        public static string Tapes => ProjectSettings.GlobalizePath("user://wiederholungen");
        /// <summary>Ein neuer Dateiname mit Datum und Uhrzeit.</summary>
        public static string Fresh(string dir, string ending)
        {
            Directory.CreateDirectory(dir); string name = Path.Combine(dir, DateTime.Now.ToString(Stamp)); for (int i = 1; ; i++) { string path = name + (i == 1 ? "" : " " + i) + ending; if (!File.Exists(path)) return path; }
        }
        public static SaveGame Read(string file) { using (var f = new FileStream(file, FileMode.Open, System.IO.FileAccess.Read, FileShare.ReadWrite, 1 << 16)) return SaveGame.Read(f); }

        /// <summary>Zählt die Dateien auf, die neueste zuerst, und liest ihren Inhalt nebenher.</summary>
        public static List<Entry> List(bool saves)
        {
            var list = new List<Entry>(); void From(string dir, string pattern, bool tape) { if (Directory.Exists(dir)) foreach (string f in Directory.GetFiles(dir, pattern)) list.Add(new Entry { File = f, Tape = tape, Kept = Path.GetFileNameWithoutExtension(f).EndsWith('+'), When = File.GetLastWriteTime(f), Began = File.GetLastWriteTime(f) }); }
            if (saves) From(Saves, "*.gmsave", false); From(Tapes, "*.gmrec", true); list.Sort((a, b) => b.When.CompareTo(a.When)); var all = list.ToArray(); Task.Run(() => { foreach (var e in all) Fill(e); }); return list;
        }
        static void Fill(Entry e)
        {
            try
            {
                var s = Read(e.File); e.Seconds = s.Seconds; e.Slot = s.Slot; e.Winner = s.Winner; e.Lost = s.Winner == Fallen; if (e.Lost) e.Winner = -1; e.Net = s.Net; e.Guest = s.Guest; e.Saved = s.Recorded && s.Kept > 0 && s.Turns.Count - s.Kept < 100; e.Map = s.Setup.Map; if (s.Recorded) e.Began = s.Began; var who = new List<(string, int, int, bool)>();
                for (int i = 0; i < GameSetup.MaxPlayers; i++) { var p = s.Setup.Slots[i]; if (p.Type == SlotType.Human || p.Type == SlotType.Ai) who.Add((p.Name == "" ? "Spieler " + (i + 1) : p.Name, i, p.Team, p.Type == SlotType.Human)); } e.Players = who.ToArray();
            }
            catch (Exception x) when (x is IOException || x is UnauthorizedAccessException || x is ArgumentException) { e.Fault = x is EndOfStreamException ? "Die Datei ist unvollständig." : x.Message; }
            e.Read = true;
        }
        /// <summary>Als Ausgang vermerkt, wenn der Spieler besiegt ist, während andere noch kämpfen.</summary>
        public const int Fallen = 100;

        /// <summary>Schützt eine Aufzeichnung vor dem Aufräumen oder gibt sie wieder frei.</summary>
        public static void Protect(Entry e, bool on)
        {
            string dir = Path.GetDirectoryName(e.File), name = Path.GetFileNameWithoutExtension(e.File).TrimEnd('+'), to = Path.Combine(dir, name + (on ? "+" : "") + ".gmrec"); if (to == e.File || File.Exists(to)) return; File.Move(e.File, to); e.File = to; e.Kept = on;
        }
        /// <summary>Entfernt die ältesten selbst angelegten Aufzeichnungen, sobald es mehr als erlaubt sind. Umbenannte und behaltene bleiben liegen.</summary>
        public static void Tidy()
        {
            try { var l = new List<string>(); foreach (string f in Directory.GetFiles(Tapes, "*.gmrec")) if (own.IsMatch(Path.GetFileName(f))) l.Add(f); l.Sort((a, b) => string.CompareOrdinal(Path.GetFileName(b), Path.GetFileName(a))); for (int i = Keep; i < l.Count; i++) File.Delete(l[i]); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }
    }
}
