using System;
using System.Collections.Generic;
using System.IO;
using Grenzmark.Net;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Jede Partie wird nebenher aufgezeichnet: zum Ansehen und damit nach einem Absturz nichts verloren ist. Dazu die Listen „Spiel laden“ und „Wiederholungen“.</summary>
    sealed partial class App
    {
        /// <summary>Selbsttätig gesicherte Partie, die gerade fortgesetzt wird: Sobald die neue Aufzeichnung über sie hinausreicht, hat ihre Datei ausgedient.</summary>
        string replaced; int loaded; readonly List<(int Tick, int Slot, string Text)> spoken = new List<(int, int, string)>();
        Recorder tape; int told, leaps; bool outcome; Page back = Page.Tapes; List<Records.Entry> shelf = new List<Records.Entry>();
        /// <summary>Wird die laufende Partie gerade mitgeschrieben?</summary>
        public bool Taping => tape != null && !tape.Broken; const int Scrap = 10 * Defs.TicksPerSecond / Protocol.TicksPerTurn;
        /// <summary>Gibt es von der laufenden Partie schon genug zu sehen?</summary>
        public bool Worth => Taping && tape.Turns >= Scrap;

        /// <summary>Beginnt die Aufzeichnung der Partie, die gerade losgeht. Bei einem geladenen Spielstand steht alles Bisherige gleich mit darin.</summary>
        void Tape()
        {
            var so = client.Save(); so.Lines.AddRange(spoken); try { tape = new Recorder(Records.Fresh(Records.Tapes, ".gmrec"), so, solo); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { tape = null; return; }
            client.Turned += tape.Turn; client.Named += tape.Name; client.Manned += Manned; told = client.Chat.Count; outcome = false; Records.Tidy();
        }
        void Manned() => tape?.Crew(client.Save().Marks);
        void Untape() { client.Turned -= tape.Turn; client.Named -= tape.Name; client.Manned -= Manned; tape.Dispose(); tape = null; }
        /// <summary>Netzpartie: Die Welt wurde neu aufgebaut, oder der eigene Platz ist ein anderer. Die Aufzeichnung beginnt noch einmal, mit allem, was schon geschah.</summary>
        void Retape() { if (tape != null) { string file = tape.Path; Untape(); Scrap_(file); } fallen = false; Tape(); }
        static void Scrap_(string file) { try { File.Delete(file); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } }
        /// <summary>Nachrichten und den Ausgang festhalten.</summary>
        void Follow()
        {
            if (tape == null) return; for (; told < client.Chat.Count; told++)
            {
                var c = client.Chat[told]; if (c.slot > GameServer.Watcher) continue; string s = c.slot == GameServer.Watcher ? c.name + " (Zuschauer): " + c.text : (c.to == 1 ? "(Team) " : "") + c.text; spoken.Add((client.World.Tick, c.slot, s)); tape.Chat(client.World.Tick, c.slot, s);
            }
            if (replaced != null && !tape.Broken && tape.Turns >= loaded + Scrap) { Scrap_(replaced); replaced = null; }
            var w = client.World; if (outcome || client.CatchingUp) return; if (!arrived) { arrived = true; stale = w.Over; sunk = client.Slot >= 0 && w.Players[client.Slot].Defeated; } if (w.Over) { outcome = true; tape.End(w.WinnerTeam, w.WonBy); } else if (client.Slot >= 0 && w.Players[client.Slot].Defeated && !fallen) { fallen = true; tape.End(Records.Fallen, default); }
        }
        /// <summary>Nachgerechnet ist alles; und da war die Partie schon entschieden oder man selbst besiegt. wanted: Gleich will jemand die Aufzeichnung sehen.</summary>
        bool fallen, arrived, stale, sunk, wanted;
        void StopTape()
        {
            // Nur kurz hineingeschaut: Das soll keine richtige Partie aus der Liste drängen, und ein geladener Stand bleibt, wie er war
            if (tape != null) { string file = tape.Path; bool scrap = !wanted && tape.Turns < loaded + Scrap && !(outcome && !stale) && !(fallen && !sunk); Untape(); if (scrap) Scrap_(file); else if (replaced != null) Scrap_(replaced); } fallen = outcome = arrived = stale = sunk = wanted = false; replaced = null;
        }

        /// <summary>Spielt eine Aufzeichnung oder einen Spielstand vor.</summary>
        void Watch(string file, Page from)
        {
            try { client = new GameClient(Records.Read(file)); solo = true; leaps = 0; back = from; page = Page.Lobby; Hud.ShowTab(Hud.ReelTab); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { error = "Aufzeichnung nicht lesbar: " + e.Message; }
        }
        /// <summary>Die eben gespielte Partie gleich ansehen.</summary>
        public void Rewatch() { string file = tape?.Path; wanted = true; Leave(); if (file != null && File.Exists(file)) { Go(Page.Tapes); Watch(file, Page.Tapes); } }
        /// <summary>Zurück zur Liste, aus der die Aufzeichnung kam.</summary>
        public void LeaveTape() { Leave(); Hud.ShowTab(0); Go(back); }
        /// <summary>Übernimmt die Partie an der Stelle, die gerade zu sehen ist.</summary>
        public void Fork(int slot) { var g = client.Branch(slot); Leave(); Hud.ShowTab(0); StartSolo(g.Setup, g); }

        // ------------------------------------------------------------ Listen
        const int Lines = 7; const float LineH = 66; Records.Entry doomed; float doomedAt;
        void Load(float cx) => Shelf(cx, "Spiel laden", shelf.FindAll(e => !e.Tape || e.Read && e.Open), "Noch keine Spielstände vorhanden.", false);
        void Tapes(float cx) => Shelf(cx, "Wiederholungen", shelf.FindAll(e => e.Tape && (!e.Read || e.Seconds >= 10 || e.Fault != null)), "Noch keine Partie aufgezeichnet. Das geschieht von selbst, sobald du spielst.", true);
        static string Length(int s) => s < 60 ? s + " Sekunden" : s < 120 ? "1 Minute" : s < 3600 ? s / 60 + " Minuten" : $"{s / 3600}:{s / 60 % 60:00} Stunden";
        void Shelf(float cx, string title, List<Records.Entry> list, string none, bool tapes)
        {
            var r = Box(cx, tapes ? 900 : 1000, 646); Ui.Label(new Rect(r.x + 24, r.y + 14, 400, 30), title, Ui.Head); if (tapes) Ui.Label(new Rect(r.x + 230, r.y + 20, 646, 22), $"Jede Partie wird aufgezeichnet. Die letzten {Records.Keep} bleiben erhalten, mit „Behalten“ auch länger.", Ui.Small);
            if (list.Count == 0) Ui.Label(new Rect(r.x + 24, r.y + 64, 800, 30), none, Ui.Text);
            // Sieben Zeilen sichtbar, Mausrad blättert
            scroll = Mathf.Clamp(scroll - In.Wheel, 0, Mathf.Max(0, list.Count - Lines)); int first = (int)scroll; string act = null; Records.Entry on = null; Rect net; (Rect, string)? hint = null;
            for (int i = first; i < list.Count && i < first + Lines; i++)
            {
                var e = list[i]; var q = new Rect(r.x + 24, r.y + 56 + (i - first) * LineH, r.width - 48, LineH - 6); Ui.Fill_(q, new Color(0, 0, 0, .22f)); float x = q.xMax - 8; void B(string s, float w, bool can = true) { x -= w; if (Ui.Btn(new Rect(x, q.y + 13, w, 34), s, can)) { act = s; on = e; } x -= 6; }
                bool fine = e.Read && e.Fault == null; bool sure = e == doomed && Now - doomedAt < 4; B(sure ? "Wirklich?" : "Löschen", 88); if (tapes) B(e.Kept ? "Behalten ✓" : "Behalten", 116, fine); B("Ansehen", 100, fine); if (!tapes) { B("Im Netz weiter", 136, fine); net = new Rect(x + 6, q.y + 13, 136, 34); if (Ui.Hover(net)) hint = (net, e.Net ? "Mit denselben Leuten fortsetzen: Die Partie wartet, bis alle wieder da sind. Jeder findet auf seinen Platz zurück." : "Gemeinsam fortsetzen: Wer dazukommt, übernimmt einen Platz, den bisher der Computer führte."); B("Weiterspielen", 130, fine); if (e.Net && Ui.Hover(net = new Rect(x + 6, q.y + 13, 130, 34))) hint = (net, "Allein fortsetzen: Die Leute der anderen führt der Computer."); }
                string day = (tapes ? e.Began : e.When).ToString("dd.MM.yyyy, HH:mm"); float room = x - q.x - 12; Ui.Label(new Rect(q.x + 12, q.y + 8, room, 24), day, Ui.Entry); float at = q.x + 12 + Ui.Width(day, Ui.Entry) + 16; var (tag, tint) = Tag(e, tapes); Ui.Label(new Rect(at, q.y + 8, q.x + 12 + room - at, 24), tag, Ui.Entry, tint);
                float px = q.x + 12, py = q.y + 36; if (e.Fault != null) { Ui.Label(new Rect(px, py, room, 18), e.Fault, Ui.Small, new Color(1, .6f, .5f)); continue; } if (!e.Read) { Ui.Label(new Rect(px, py, room, 18), "…", Ui.Small); continue; }
                string about = $"{Maps[(int)e.Map]}, {Length(e.Seconds)}"; Ui.Label(new Rect(px, py, room, 18), about, Ui.Small); px += Ui.Width(about, Ui.Small) + 14; float end = q.x + room; int left = e.Players.Length;
                foreach (var p in e.Players) { float w = Ui.Width(p.Name, Ui.Small) + 24; if (px + w > end - (left > 1 ? 44 : 0)) { Ui.Label(new Rect(px, py, 60, 18), "+ " + left, Ui.Small); break; } Ui.Fill_(new Rect(px, py + 3, 9, 9), Util.Team(p.Id)); Ui.Label(new Rect(px + 13, py, w, 18), p.Name, Ui.Small, p.Id == e.Slot ? Ui.Text.Color : null); px += w; left--; }
            }
            if (list.Count > Lines) { float h = Lines * LineH - 6, bar = h * Lines / list.Count; Ui.Fill_(new Rect(r.xMax - 18, r.y + 56, 5, h), new Color(0, 0, 0, .35f)); Ui.Fill_(new Rect(r.xMax - 18, r.y + 56 + (h - bar) * first / (list.Count - Lines), 5, bar), Ui.Gold); }
            if (Ui.Btn(new Rect(r.x + 24, r.yMax - 60, 180, 42), "Zurück")) { Go(Page.Main); return; } if (hint is (Rect spot, string s2)) Tell(spot, s2);
            if (on == null) return;
            try
            {
                if (act == "Löschen") { doomed = on; doomedAt = Now; } else if (act == "Wirklich?") { File.Delete(on.File); shelf.Remove(on); } else if (act == "Weiterspielen") LoadGame(on, false); else if (act == "Im Netz weiter") LoadGame(on, true); else if (act == "Ansehen") Watch(on.File, page); else Records.Protect(on, !on.Kept);
            }
            catch (Exception x) when (x is IOException || x is UnauthorizedAccessException) { error = x.Message; }
        }
        static (string, Color) Tag(Records.Entry e, bool tapes)
        {
            var quiet = new Color(.78f, .74f, .66f); if (!e.Read || e.Fault != null) return ("", quiet); if (!tapes) return e.Tape ? (e.Net ? "Netzpartie, automatisch gesichert" : "Automatisch gesichert", Ui.Gold) : (e.Net ? "Netzpartie" : "", quiet);
            if (e.Guest) return ("Zugesehen", quiet); return e.Winner >= 0 ? e.Won ? ("Sieg", new Color(.6f, .88f, .5f)) : ("Niederlage", new Color(1, .56f, .45f)) : e.Lost ? ("Niederlage", new Color(1, .56f, .45f)) : (e.Net ? "Netzpartie, abgebrochen" : "Abgebrochen", quiet);
        }
        /// <param name="net">Gemeinsam im Netz fortsetzen statt allein.</param>
        void LoadGame(Records.Entry e, bool net)
        {
            try { var s = Records.Read(e.File); if (net) Host(s); else StartSolo(s.Setup, s); if (client != null && e.Tape && !e.Kept) replaced = e.File; }
            catch (Exception x) when (x is IOException || x is UnauthorizedAccessException || x is ArgumentException) { error = "Spielstand nicht lesbar: " + x.Message; }
        }
    }
}
