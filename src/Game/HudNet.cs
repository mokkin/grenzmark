using System;
using System.Collections.Generic;
using System.Linq;
using Grenzmark.Art;
using Grenzmark.Net;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Zu mehreren im Netz: Tafeln beim Anhalten, beim Sammeln und beim Wechsel des Gastgebers, die Leiste der Zuschauer, Nachrichten, Zeichen auf der Karte.</summary>
    sealed partial class Hud
    {
        /// <summary>Darf dieser Spieler die Partie anhalten und weiterlaufen lassen?</summary>
        bool Bides => !m.Watching && !W.Over && !m.Client.Seeking && !m.Client.Adrift && (!m.P.Defeated || m.Client.IsHost);

        // ------------------------------------------------------------ Die Partie steht
        Rect haltBox;
        /// <summary>Tafel oben in der Mitte, solange die Partie für alle steht. Karte und Befehle bleiben dabei frei.</summary>
        void Standstill()
        {
            const float w = 580; haltBox = default; var c = m.Client; if (m.Solo || m.Replay || W.Over || Gathering || !c.Seeking && c.Halted == Net.Halt.None) return;
            bool mine = c.HaltedBy >= 0 && c.HaltedBy == c.Slot; string title, lacking = m.Names(c.Missing), without = Lacks(c.Missing) > 1 ? "Ohne die Fehlenden weiter (P)" : $"Ohne {lacking} weiter (P)"; var ink = Ui.Gold; var lines = new List<string>(); var keys = new List<(string Label, Action Do)>();
            if (c.Seeking)
            {
                title = $"Die Verbindung zu {(c.HostSlot >= 0 ? m.NameOf(c.HostSlot) : "dem Gastgeber")} ist abgerissen"; ink = Bad; int next = c.Successor;
                lines.Add(next >= 0 && next == c.Slot ? "Meldet sich niemand, führst du die Partie gleich selbst weiter." : next >= 0 && next != c.HostSlot ? $"Dein Spiel sucht den Weg zu {m.NameOf(next)}. Dort geht die Partie weiter." : "Dein Spiel versucht, die Verbindung wiederherzustellen."); if (c.SeekSeconds > 3) lines.Add($"Es sucht seit {c.SeekSeconds} Sekunden."); keys.Add(("Partie verlassen", AskToQuit));
            }
            else if (c.GoesIn >= 0) { title = $"Weiter in {Math.Max(1, (c.GoesIn + 999) / 1000)} …"; if (c.Missing != 0) lines.Add($"Ohne {lacking}. {(Lacks(c.Missing) > 1 ? "Ihre Siedlungen führt" : "Die Siedlung führt")} solange der Computer."); if (Bides) keys.Add(("Doch noch warten (P)", m.Hold)); }
            else if (c.Halted == Net.Halt.Lost)
            {
                title = $"Die Verbindung zu {(lacking == "" ? "einem Mitspieler" : lacking)} ist abgerissen"; ink = Bad;
                // Passen die Namen nicht in eine Zeile, stehen sie darunter
                bool wide = Ui.Width(title, Ui.Center) > w - 30; if (wide) title = $"Die Verbindung zu {Lacks(c.Missing)} Mitspielern ist abgerissen"; Coming(lines, wide); if (c.WaitsFor >= 0) lines.Add($"Die Partie wartet noch {Many((c.WaitsFor + 999) / 1000, "eine Sekunde", "Sekunden")}. Danach übernimmt der Computer.");
                if (Bides) { keys.Add(("Länger warten", () => c.Pause(true))); keys.Add((without, m.Hold)); }
            }
            else if (c.Halted == Net.Halt.Heir)
            {
                title = mine ? "Du führst die Partie jetzt weiter" : $"{m.NameOf(c.HaltedBy)} führt die Partie weiter"; Coming(lines, true); lines.Add(c.WaitsFor >= 0 ? $"Weiter geht es, sobald alle da sind, spätestens in {Many((c.WaitsFor + 999) / 1000, "einer Sekunde", "Sekunden")}." : c.Missing == 0 ? "Alle sind da." : mine ? "Du kannst warten oder gleich weiterspielen." : "Weiter geht es, sobald alle da sind.");
                if (c.IsHost && Bides) keys.Add((c.Missing == 0 ? "Jetzt weiter (P)" : without, m.Hold));
            }
            else
            {
                title = "Partie angehalten"; lines.Add(mine ? "Du hast sie angehalten." : $"{m.NameOf(c.HaltedBy)} hat sie angehalten."); Coming(lines, true); if (!m.Watching && !m.P.Defeated) lines.Add("Befehle kannst du schon erteilen. Sie gelten, sobald es weitergeht."); if (Bides) keys.Add((c.Missing == 0 ? "Weiterspielen (P)" : without, m.Hold));
            }
            string text = string.Join("\n", lines); float th = text == "" ? 0 : Ui.Height(text, Ui.Center, w - 48) + 8, h = 50 + th + (keys.Count > 0 ? 50 : 4); var r = haltBox = new Rect((Ui.W - w) / 2, 46 + Below + Crest, w, h);
            for (int i = 1; i < 5; i++) Ui.Fill_(new Rect(r.x - i * 1.5f, r.yMax, r.width + i * 3, i * 1.5f), new Color(0, 0, 0, .07f)); Ui.Panel(r); Ui.Label(new Rect(r.x + 12, r.y + 10, w - 24, 32), title, Ui.Width(title, Ui.CenterHead) > w - 30 ? Ui.Center : Ui.CenterHead, ink); if (text != "") Ui.Label(new Rect(r.x + 24, r.y + 44, w - 48, th), text, Ui.Center);
            float all = -14; foreach (var (s, _) in keys) all += KeyW(s) + 14; float x = r.x + (w - all) / 2; foreach (var (s, go) in keys) { if (Ui.Btn(new Rect(x, r.yMax - 48, KeyW(s), 36), s)) go(); x += KeyW(s) + 14; }
        }
        /// <summary>Nach dem Ende führt niemand die Partie weiter, wenn der Gastgeber geht.</summary>
        const string Stranded = "Der Gastgeber ist gegangen. Die Partie steht hier still.";
        static float KeyW(string s) => Mathf.Max(190, Ui.Width(s, Ui.Text) + 34);
        static int Lacks(int bits) => System.Numerics.BitOperations.PopCount((uint)bits);
        /// <summary>Wer fehlt und wer schon wieder lädt. absent: auch die nennen, von denen noch nichts zu hören ist.</summary>
        void Coming(List<string> lines, bool absent)
        {
            var c = m.Client; var gone = new List<string>(); for (int i = 0; i < W.Players.Length; i++) { if ((c.Missing >> i & 1) == 0) continue; if (c.Seats[i] >= Seat.Loading) lines.Add($"{m.NameOf(i)} ist wieder da und lädt … {c.Loads[i]} %"); else gone.Add(m.NameOf(i)); } if (absent && gone.Count > 0) lines.Add((gone.Count == 1 ? "Es fehlt noch " : "Es fehlen noch ") + Match.Listed(gone) + ".");
        }

        // ------------------------------------------------------------ Einsteigen und Sammeln
        /// <summary>Solange der bisherige Verlauf nachgerechnet wird, gibt es noch nichts zu sehen.</summary>
        void Loading()
        {
            Ui.Fill_(new Rect(0, 0, Ui.W, Ui.H), new Color(.05f, .06f, .07f)); var c = m.Client; int t = W.Tick / 20, left = c.BehindTurns * Protocol.TicksPerTurn; float done = W.Tick / (float)Math.Max(1, W.Tick + left);
            if (!Gathering)
            {
                Ui.Label(new Rect(0, Ui.H / 2 - 64, Ui.W, 40), m.Solo || c.IsHost ? "Der Spielstand wird geladen …" : m.Live ? "Du siehst gleich zu …" : "Du steigst in eine laufende Partie ein …", Ui.CenterHead); Ui.Label(new Rect(0, Ui.H / 2 - 18, Ui.W, 30), $"Spielzeit {t / 60:00}:{t % 60:00} nachgerechnet", Ui.Center); Progress(new Rect(Ui.W / 2 - 160, Ui.H / 2 + 14, 320, 8), done);
                if (Ui.Btn(new Rect(Ui.W / 2 - 90, Ui.H / 2 + 50, 180, 40), "Abbrechen")) App.I.Leave(); return;
            }
            Ui.Live = !App.I.Inviting; Gather(); Ui.Live = true; if (App.I.Inviting) App.I.InviteBoard();
        }
        static void Progress(Rect r, float f) { Ui.Fill_(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), Colors.Black); Ui.Fill_(r, new Color(.2f, .17f, .13f)); Ui.Fill_(new Rect(r.x, r.y, r.width * Util.Clamp01(f), r.height), Ui.Gold); }

        /// <summary>Eine gespeicherte Netzpartie ist offen, und alle warten, bis die Mitspieler von damals wieder da sind.</summary>
        public bool Gathering => !m.Solo && !m.Replay && m.Client.Halted == Net.Halt.Gather && !W.Over;
        string saying = ""; const string Talk = "sammeln";
        void Gather()
        {
            var c = m.Client; var all = new List<Player>(); foreach (var p in W.Players) if (p.Active && !p.Raider) all.Add(p); bool host = c.IsHost, count = c.GoesIn >= 0; int absent = 0; foreach (var p in all) if (!p.Defeated && (c.Seats[p.Id] == Seat.Away || c.Seats[p.Id] == Seat.Loading)) absent++;
            var r = Window(800, 356 + all.Count * 33); float x = r.x + 28, wide = r.width - 56, y = r.y + 14; int s = Math.Max(0, W.Tick + (m.Arrived ? 0 : c.BehindTurns * Protocol.TicksPerTurn)); Ui.Label(new Rect(x, y, 500, 32), "Gemeinsam weiterspielen", Ui.Head); Ui.Label(new Rect(r.xMax - 328, y + 2, 300, 28), "Stand bei " + When(s), Ui.Right, Ui.Gold); y += 38;
            Ui.Label(new Rect(x, y, wide, 44), host ? "Deine Mitspieler kommen über „Mehrspieler“ herein, im eigenen Netz über die Liste, sonst mit einer Einladung. Jeder bekommt den Platz, den er damals hatte." : "Wenn alle da sind, setzt der Gastgeber die Partie fort. Du kannst auf einen freien Platz wechseln.", Ui.Text); y += 50;
            foreach (var p in all)
            {
                var q = new Rect(x, y, wide, 31); bool own = p.Id == c.Slot; var seat = c.Seats[p.Id]; Ui.Fill_(q, own ? new Color(.16f, .34f, .32f, .6f) : new Color(0, 0, 0, .2f)); Ui.Fill_(new Rect(x + 9, y + 9, 13, 13), Util.Team(p.Id)); Ui.Label(new Rect(x + 34, y, 190, 31), Ui.Clip(p.Name, Ui.Entry, 186), Ui.Entry); Ui.Label(new Rect(x + 230, y, 104, 31), Defs.FactionNames[(int)p.Faction], Ui.Entry, Ui.Small.Color);
                bool loads = own ? !m.Arrived || c.CatchingUp : seat == Seat.Loading; int share = own ? (int)(100L * W.Tick / Math.Max(1, W.Tick + c.BehindTurns * Protocol.TicksPerTurn)) : c.Loads[p.Id]; string far = !own && seat == Seat.Here && c.Pings[p.Id] > 0 ? ", " + App.I.Distance(p.Id) : "";
                Ui.Label(new Rect(x + 340, y, 210, 31), p.Defeated ? "ausgeschieden" : loads ? $"lädt … {share} %" : own ? "das bist du" : seat == Seat.Here ? "ist da" + far : seat == Seat.Away ? "fehlt noch" : "führt der Computer", Ui.Entry, p.Defeated || seat == Seat.Nobody && !own ? Ui.Small.Color : loads ? Ui.Text.Color : own || seat == Seat.Here ? Good : Bad);
                if (!own && !m.Live && c.Slot >= 0 && !p.Defeated && seat < Seat.Loading && !count && Ui.Btn(new Rect(q.xMax - 170, y + 2, 168, 27), "Hierher wechseln")) c.Sit(p.Id); y += 33;
            }
            y += 6; string foot = host ? App.I.Whereabouts : ""; if (c.Audience.Length > 0) foot += (foot == "" ? "" : "   ·   ") + "Es sehen zu: " + string.Join(", ", c.Audience); Ui.Label(new Rect(x, y, wide, 20), Ui.Clip(foot, Ui.Small, wide), Ui.Small); y += 26;
            for (int i = 0; i < 3; i++, y += 22) { int k = c.Chat.Count - 3 + i; if (k >= 0) { string line = App.Spoken(c.Chat[k], m.NameOf, out var ink); Ui.Shadow(new Rect(x, y, wide, 22), Ui.Clip(line, Ui.Text, wide), Ui.Text, ink); } }
            y += 6; if (Ui.Live && !Ui.Focused && (In.Pressed(Key.Enter) || In.Pressed(Key.KpEnter))) { Ui.Focus(Talk); In.Typed.Clear(); } saying = Ui.TextField(new Rect(x, y, wide - 172, 32), Talk, saying, 160, out bool send); if ((Ui.Btn(new Rect(r.xMax - 28 - 160, y, 160, 32), "Senden") || send) && saying.Trim() != "") { c.Say(saying); saying = ""; }
            float at = r.yMax - 56; if (Ui.Btn(new Rect(x, at, 150, 40), "Verlassen")) { App.I.Leave(); return; }
            if (count) { Ui.Label(new Rect(x + 160, at, wide - 420, 40), $"Weiter in {Math.Max(1, (c.GoesIn + 999) / 1000)} …", new Style { Size = 20, Bold = true, Align = HorizontalAlignment.Center, Middle = true }, Ui.Gold); if (host && Ui.Btn(new Rect(r.xMax - 28 - 250, at, 250, 40), "Doch noch warten")) c.Pause(true); return; }
            if (host) { if (Ui.Btn(new Rect(x + 166, at, 240, 40), "Übers Internet einladen")) App.I.Invite(); if (Ui.Btn(new Rect(r.xMax - 28 - 310, at, 310, 40), !m.Arrived ? "Der Stand wird geladen …" : absent > 0 ? "Ohne die Fehlenden fortsetzen" : "Fortsetzen", m.Arrived)) c.Pause(false); }
            else if (m.Live && Ui.Btn(new Rect(r.xMax - 28 - 160, at, 160, 40), "Mitspielen")) c.Switch(false);
        }

        // ------------------------------------------------------------ Zuschauen
        /// <summary>Gibt es einen Platz, den ein Zuschauer übernehmen könnte?</summary>
        bool Vacancy => !W.Over && Array.Exists(W.Players, p => p.Active && p.IsAi && !p.Raider && !p.Defeated);
        void Gallery()
        {
            var b = ReelBox; Ui.Panel(b); const float H = 28; float y = b.y + (b.height - H) / 2; bool later = m.Client.Eyes == Eyes.Later && !Raid; Ui.Eye(new Vector2(b.x + 27, y + 14), 9, Ui.Gold); Ui.Label(new Rect(b.x + 48, y, 300, H), later ? "Du siehst zu, zwei Minuten später" : "Du siehst zu", Ui.Entry, Ui.Gold);
            Hint(new Rect(b.x + 8, y, 330, H), later ? "So wünscht es der Gastgeber: Was du siehst, liegt zwei Minuten zurück.\nWas du schreibst, lesen bis zum Ende nur Zuschauer und Ausgeschiedene." : Raid ? "Bei Überfällen sieht jeder Zuschauer alles sofort und darf mitreden." : "Du siehst alles sofort.\nWas du schreibst, lesen bis zum Ende nur Zuschauer und Ausgeschiedene.");
            var play = new Rect(b.xMax - 10 - 124, y, 124, H); if (Ui.Btn(play, "Mitspielen", Vacancy && m.Client.GoesIn < 0)) m.Client.Switch(false); Hint(play, Vacancy ? "Einen Platz übernehmen, den gerade der Computer führt" : "Der Computer führt zurzeit keinen Platz, den du übernehmen könntest."); Sight(new Rect(play.x - 6 - 184, y, 184, H), "sieht und kennt");
        }
        /// <summary>Umschalter zwischen der ganzen Karte und dem, was ein Spieler sieht.</summary>
        void Sight(Rect view, string knows)
        {
            if (Ui.Btn(view, "")) m.Regard(m.Me, !m.AllSeeing); Ui.Eye(new Vector2(view.x + 18, view.y + view.height / 2), 8, m.AllSeeing ? new Color(.96f, .93f, .82f) : Util.Team(m.Me).Lerp(Colors.White, .4f)); Ui.Label(new Rect(view.x + 34, view.y, view.width - 40, view.height), m.AllSeeing ? "Alles sichtbar" : Ui.Clip("Sicht: " + m.P.Name, Ui.Entry, view.width - 42), Ui.Entry);
            Hint(view, m.AllSeeing ? $"Jetzt ist die ganze Karte aufgedeckt.\nKlick zeigt nur, was {m.P.Name} gerade sieht. Taste V" : $"Zu sehen ist nur, was {m.P.Name} {knows}.\nKlick deckt alles auf. Taste V");
        }

        // ------------------------------------------------------------ Menü
        void NetMenu()
        {
            var c = m.Client; bool live = m.Live, host = App.I.Hosting; var r = Window(340, live ? 332 : host ? 482 : 432); Ui.Label(new Rect(r.x, r.y + 14, r.width, 34), live ? "Zuschauen" : "Menü", Ui.CenterHead); float y = r.y + 62; bool B(string s, bool on = true) { bool h = Ui.Btn(new Rect(r.x + 40, y, 260, 40), s, on); y += 50; return h; }
            if (B(live ? "Weiter zusehen" : "Zurück zum Spiel")) Resume();
            if (live) { if (B("Mitspielen", Vacancy && c.GoesIn < 0)) { c.Switch(false); Resume(); } }
            else
            {
                bool on = c.Halted == Net.Halt.None; if (B(on ? "Partie anhalten (P)" : c.GoesIn >= 0 ? "Doch noch warten (P)" : "Partie fortsetzen (P)", Bides && (on || c.Halted < Net.Halt.Gather || c.IsHost))) { m.Hold(); Resume(); }
                if (host && B("Übers Internet einladen")) App.I.Invite(); if (B("Partie speichern (F5)", !c.CatchingUp)) { App.I.SaveGame(); Resume(); }
            }
            if (B("Optionen")) options = true; if (B("Steuerung")) ShowHelp = true; if (!live && B("Aufgeben", !m.P.Defeated && !W.Over)) ask = Question.Resign; if (B("Zum Hauptmenü")) AskToQuit();
        }
        /// <summary>Was geschieht, wenn man eine Netzpartie jetzt verlässt.</summary>
        string Farewell()
        {
            var c = m.Client; if (m.Live) return "Die anderen spielen weiter."; if (W.Over) return "Die Partie ist entschieden."; if (!c.IsHost) return m.P.Defeated ? "Die anderen spielen weiter." : "Deine Siedlung führt der Computer, bis du zurückkommst: über die Liste der Partien oder mit derselben Einladung.";
            int next = c.Successor; return next >= 0 ? $"{m.NameOf(next)} führt die Partie dann weiter" + (m.P.Defeated ? "." : ", deine Siedlung der Computer. Zurück kommst du über die Liste der Partien oder mit einer Einladung.") : "Außer dir ist gerade niemand da, die Partie endet dann. Gespeichert könnt ihr sie später gemeinsam fortsetzen.";
        }

        // ------------------------------------------------------------ Nachrichten
        /// <summary>Geht die Nachricht nur an die eigene Seite?</summary>
        bool aside;
        /// <summary>Eine Wahl gibt es nur, wo Menschen auf der eigenen Seite stehen und zugleich andere mitlesen.</summary>
        bool Choosy
        {
            get
            {
                if (m.Solo || m.Watching) return false; bool mates = false, others = m.Client.Audience.Length > 0; foreach (var p in W.Players) { if (!p.Active || p.IsAi || p.Raider || p.Id == m.Me) continue; if (p.Team == m.P.Team) mates = true; else others = true; } return mates && others;
            }
        }
        public void OpenChat(bool team) { chat = true; focusChat = true; chatText = ""; aside = team && Choosy; }
        void Chat()
        {
            if (!chat) return; if (focusChat) { focusChat = false; Ui.Focus("chat"); In.Typed.Clear(); } bool pick = Choosy; aside &= pick; var r = new Rect(Ui.W / 2 - 290, Bottom.y - 250, 580, 30); float w = m.Solo ? 0 : 128; string to = m.Live ? Raid ? "An alle" : "An Zuschauer" : aside ? "Ans Team" : "An alle";
            if (w > 0)
            {
                var tag = new Rect(r.x, r.y, w - 6, 30); bool over = pick && Ui.Hover(tag); Ui.Fill_(new Rect(tag.x - 1, tag.y - 1, tag.width + 2, tag.height + 2), new Color(.05f, .04f, .03f)); Ui.Fill_(tag, over ? new Color(.42f, .33f, .2f) : new Color(.24f, .19f, .13f)); Ui.Label(tag, to, Ui.Middle, aside ? Util.Team(m.Me).Lerp(Colors.White, .45f) : Ui.Text.Color);
                if (pick && (over && In.Down(MouseButton.Left) || In.Pressed(Key.Tab))) { aside = !aside; Ui.Focus("chat"); } if (pick) Ui.Shadow(new Rect(r.x, r.y - 22, 400, 20), "Tab: an alle oder nur ans Team", Ui.Small, Ui.Text.Color);
            }
            chatText = Ui.TextField(new Rect(r.x + w, r.y, r.width - w, 30), "chat", chatText, 160, out bool enter); if (enter && chatText.Trim() != "") m.Client.Say(chatText, aside); if (enter || In.Pressed(Key.Escape) || !Ui.Focused) { chat = false; Ui.Unfocus(); }
        }

        // ------------------------------------------------------------ Zeichen auf der Karte
        Rect MarkBox => new Rect(Ui.W - MapR * 2 - 28, Bottom.y - 44, 34, 34);
        /// <summary>Knopf an der Übersichtskarte: den Verbündeten etwas zeigen.</summary>
        void Beckon()
        {
            if (!m.Allied || W.Over) return; var r = MarkBox; if (Ui.SlotBtn(r, on: m.Marking)) { if (m.Marking) m.Marking = false; else m.BeginMark(); } Ui.Beacon(new Vector2(r.x + 17, r.y + 17), 11.5f, m.Marking ? Ui.Gold : Ui.Text.Color); if (Ui.Hover(r)) mapNote = "Den Verbündeten etwas zeigen (Taste M)\nDann die Stelle anklicken, auch hier auf der Karte.\nEin Gegner heißt: Angriff. Etwas Eigenes heißt: Hilfe!";
        }
        /// <summary>Wellen auf der Übersichtskarte.</summary>
        void Flares(Func<Vector2, Vector2> on)
        {
            foreach (var f in m.Flares)
            {
                float t = App.Now - f.Since, a = Util.Clamp01((Match.FlareTime - t) * .8f); if (a <= 0) continue; var p = on(f.At); var c = Match.InkOf(f.What); Ui.Dial(p, 3.2f, 1, c with { A = a }); for (int i = 0; i < 2; i++) { float q = (t * 1.15f + i * .5f) % 1; Ui.Circle(p, 4 + 15 * q, 2.4f * (1 - q) + .8f, c with { A = a * (1 - q) }); }
            }
        }
        /// <summary>Wer das Zeichen gab, steht über der Stelle. Liegt sie außerhalb des Bildes, weist am Rand ein Pfeil dorthin.</summary>
        void Beacons()
        {
            m.Flares.RemoveAll(f => App.Now - f.Since > Match.FlareTime); if (m.Flares.Count == 0) return;
            float low = Bottom.y - 30, top = 60; var taken = Taken().Select(r => new Rect(r.x - 30, r.y - 30, r.width + 60, r.height + 60)).ToList(); foreach (var r in taken) if (r.x < Ui.W / 2 && r.xMax > Ui.W / 2) { if (r.y < Ui.H / 3) top = Mathf.Max(top, r.yMax); else low = Mathf.Min(low, r.y); }
            var mid = new Vector2(Ui.W / 2, (top + low) / 2); var frame = new Rect(34, 60, Ui.W - 68, Bottom.y - 90);
            foreach (var f in m.Flares)
            {
                float t = App.Now - f.Since, a = Util.Clamp01((Match.FlareTime - t) * .8f); var c = Match.InkOf(f.What); bool front = m.Rig.Project(m.View.Over(f.At.X, f.At.Y, .2f), out var foot); foot /= Ui.Scale; string what = f.What == Plea.Strike ? ": Angriff!" : f.What == Plea.Aid ? ": Hilfe!" : "", s = (f.By == m.Me && !m.Watching ? "Du" : m.NameOf(f.By)) + what;
                if (front && foot.X > 0 && foot.X < Ui.W && foot.Y > 36 && foot.Y < Bottom.y) { if (!m.Rig.Project(m.View.Over(f.At.X, f.At.Y, f.High), out var up)) continue; up /= Ui.Scale; Ui.Shadow(new Rect(up.X - 150, Mathf.Max(42 + Below, up.Y - 26), 300, 22), s, Ui.Center, c with { A = a }); continue; }
                // Richtung vom Bildmittelpunkt aus; hinter der Kamera kehrt sie sich um. Der Pfeil geht bis an den Rand oder bis an das, was davor steht
                var d = front ? foot - mid : mid - foot; d = d.Length() < 1 ? Vector2.Down : d.Normalized(); float far = Reach(mid, d, frame); foreach (var r in taken) far = Mathf.Min(far, Reach(mid, d, r)); var at = mid + d * Mathf.Max(40, far); float beat = .5f + .5f * Mathf.Sin(t * 7);
                Ui.Invader(at + d * (8 + 6 * beat), 13, Mathf.RadToDeg(Mathf.Atan2(d.X, -d.Y)), c with { A = a }); float w = Ui.Width(s, Ui.Text) + 8; Ui.Shadow(new Rect(Mathf.Clamp(at.X - d.X * (w / 2 + 20) - w / 2, 10, Ui.W - w - 10), at.Y - d.Y * 34 - 11, w, 22), s, Ui.Center, c with { A = a });
            }
        }
        /// <summary>Tafeln, Knöpfe und Meldungen, hinter denen ein Pfeil verschwände.</summary>
        IEnumerable<Rect> Taken()
        {
            if (haltBox.height > 0) yield return haltBox; if (raidH > 0) yield return RaidBox; else for (int i = 0; i < terms; i++) yield return TermBox(i);
            if (logWide > 0) yield return new Rect((Ui.W - logWide) / 2, logTop, logWide, Bottom.y - logTop); if (pointsLow > 0) yield return new Rect(12, 44, 210, pointsLow - 44);
            yield return new Rect(MapCenter.X - MapR, MapCenter.Y - MapR, MapR * 2, MapR * 2); if (m.Allied) yield return MarkBox; if (m.Watching) yield return ReelBox; else yield return new Rect(Ui.W - 196, 40, 196, 34);
            if (wide > 0) yield return VacantBox; if (ShowMood) yield return MoodBox; if (ShowAid) yield return AidBox;
        }
        /// <summary>Wie weit es von p in Richtung d bis zum Rechteck ist; liegt p darin, bis hinaus.</summary>
        static float Reach(Vector2 p, Vector2 d, Rect r)
        {
            float dx = Mathf.Abs(d.X) < .001f ? .001f : d.X, dy = Mathf.Abs(d.Y) < .001f ? .001f : d.Y, x1 = (r.x - p.X) / dx, x2 = (r.xMax - p.X) / dx, y1 = (r.y - p.Y) / dy, y2 = (r.yMax - p.Y) / dy;
            float enter = Mathf.Max(Mathf.Min(x1, x2), Mathf.Min(y1, y2)), exit = Mathf.Min(Mathf.Max(x1, x2), Mathf.Max(y1, y2)); return exit < 0 || enter > exit ? float.MaxValue : enter > 0 ? enter : exit;
        }
    }
}
