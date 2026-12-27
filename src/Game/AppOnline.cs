using System;
using System.Collections.Generic;
using Grenzmark.Net;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Einladen und Beitreten über das Internet: die Tafel des Gastgebers, das Feld für die Einladung und die Antwort des Gastes.</summary>
    sealed partial class App
    {
        static readonly Color Good = new Color(.62f, .86f, .52f), Bad = new Color(1, .62f, .48f);
        /// <summary>Die Tafel des Gastgebers ist offen.</summary>
        public bool Inviting { get; private set; }
        string invitation = "", reply = "", replyNote = "", broker = "", copied = ""; bool replyBad;
        /// <summary>Der Verbindungsaufbau mit einer Einladung, solange er läuft.</summary>
        public Visit Visit => client?.State == ClientState.Connecting ? client.Visit : null; public Online Guests => server?.Online;

        /// <summary>Öffnet die Tafel und beim ersten Mal den Weg ins Internet.</summary>
        public void Invite() { if (!Hosting) return; if (server.Online == null) { broker = Options.Broker; server.GoOnline(broker); } Inviting = true; reply = replyNote = ""; }
        static string Letter(string code) => "Komm in meine Grenzmark-Partie! Im Spiel „Mehrspieler“ öffnen und diese Einladung einfügen:\n" + code;
        static string Reply(string code) => "Meine Antwort auf deine Grenzmark-Einladung. Im Spiel unter „Übers Internet einladen“ einfügen:\n" + code;
        void Copy(string code, string text) { DisplayServer.ClipboardSet(text); copied = code; }
        /// <summary>Tritt mit der Einladung bei, die irgendwo in diesem Text steht.</summary>
        bool Accept(string text)
        {
            var g = Net.Invite.Find(text); if (g == null || g.Answer) { error = g != null ? "Das ist eine Antwort. Sie gehört zum Gastgeber, unter „Übers Internet einladen“." : text.Trim() == "" ? "Die Zwischenablage ist leer. Kopiere zuerst die Einladung, die dir der Gastgeber geschickt hat." : "Darin steht keine Einladung. Sie beginnt mit GME."; return false; }
            browser?.Dispose(); browser = null; var visit = new Visit(g, Options.Door); Options.Door = visit.Port; client = new GameClient(visit, Options.Name); solo = false; page = Page.Lobby; error = copied = ""; choosing = -1; picked = null; greeted = false; return true;
        }

        /// <summary>Zeile mit einem langen Wort und dem Knopf, der es in die Zwischenablage legt.</summary>
        void Code(Rect r, string code, Func<string, string> letter)
        {
            Ui.Shown(new Rect(r.x, r.y, r.width - 186, r.height), code == "" ? "…" : code); bool done = code != "" && copied == code;
            if (Ui.Btn(new Rect(r.xMax - 176, r.y, 176, r.height), done ? "Kopiert" : "Kopieren", code != "")) Copy(code, letter(code)); if (done) Ui.Tick(new Vector2(r.xMax - 150, r.y + r.height / 2), 6, Good);
        }
        /// <summary>Tafel des Gastgebers, im Warteraum und in der laufenden Partie. Verdunkelt, was dahinter liegt.</summary>
        public void InviteBoard()
        {
            var on = Guests; if (on == null || In.Pressed(Key.Escape)) { Inviting = false; return; }
            const float w = 860, h = 596; Ui.Fill_(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, .55f)); var r = new Rect((Ui.W - w) / 2, (Ui.H - h) / 2, w, h); Ui.Panel(r); float x = r.x + 26, wide = w - 52, y = r.y + 14;
            Ui.Label(new Rect(x, y, wide, 30), "Übers Internet einladen", Ui.Head); y += 44;
            string code = on.Code; var way = on.Reach; Code(new Rect(x, y, wide, 34), code, Letter); y += 44;
            var (title, text, tint) = way switch
            {
                Reach.Searching => ("Der Weg ins Internet wird gesucht …", "Das Spiel fragt, unter welcher Adresse dein Rechner von außen zu sehen ist, und bittet deinen Router um eine Freigabe.", Ui.Text.Color),
                Reach.Open => ("Die Einladung genügt.", "Dein Router lässt Gäste herein. Schick die Einladung deinen Mitspielern; sie öffnen „Mehrspieler“ und fügen sie ein.", Good),
                Reach.Broker => ("Die Einladung genügt.", $"Der Vermittler {on.BrokerName} bringt euch zusammen. Schick die Einladung deinen Mitspielern; sie öffnen „Mehrspieler“ und fügen sie ein.", Good),
                Reach.Asking => ("Einladung schicken, Antwort einfügen.", "Dein Router gibt keinen Zugang frei. Kommt ein Gast nicht gleich herein, zeigt ihm sein Spiel eine Antwort an. Lass sie dir schicken und füg sie unten ein, dann finden sich beide.", Ui.Gold),
                Reach.Fickle => ("Direkt wird es schwierig.", "Dein Router wechselt für jede Gegenstelle den Anschluss. Versuch es mit Einladung und Antwort. Klappt es nicht, eröffnet besser ein Mitspieler die Partie, oder ihr nutzt einen Vermittler.", Bad),
                _ => ("Kein Internet gefunden.", "Die Einladung gilt so nur im eigenen Netz oder in einem gemeinsamen VPN.", Bad)
            };
            Ui.Label(new Rect(x, y, wide, 24), title, Ui.Text, tint); Ui.Label(new Rect(x, y + 23, wide, 44), text, Ui.Text); y += 82;

            Ui.Label(new Rect(x, y + 6, 180, 26), "Antwort eines Gastes", Ui.Text); reply = Ui.TextField(new Rect(x + 186, y, wide - 186 - 186, 34), "antwort", reply, 1500, out bool enter, true);
            if (Ui.Btn(new Rect(r.xMax - 26 - 176, y, 176, 34), reply.Trim() == "" ? "Einfügen" : "Eintragen") || enter && reply.Trim() != "")
            {
                string s = reply.Trim() == "" ? DisplayServer.ClipboardGet() : reply; replyNote = on.Answer(s); replyBad = replyNote != ""; if (!replyBad) { reply = ""; replyNote = "Eingetragen. Dein Spiel klopft jetzt bei diesem Gast an."; }
            }
            y += 38; if (replyNote != "") Ui.Label(new Rect(x + 186, y, wide - 186, 22), replyNote, Ui.Small, replyBad ? Bad : Good); y += 28;

            // Wer schon eine Antwort geschickt hat, und wer da ist
            Ui.Label(new Rect(x, y, 300, 24), "Gäste", Ui.Text, Ui.Gold); y += 26; int rows = 0; var setup = match != null ? null : client?.Setup;
            for (int i = 0; i < GameSetup.MaxPlayers && client?.Setup != null && rows < 7; i++)
            {
                var p = client.Setup.Slots[i]; if (i == client.Slot || p.Type != SlotType.Human || match != null && match.W.Players[i].IsAi) continue; Row(p.Name, client.Pings[i] < 0 ? "verbunden" : "verbunden, " + Distance(i), Good);
            }
            var guests = on.Visitors; for (int i = guests.Length - 1; i >= 0 && rows < 7; i--) if (!guests[i].Tried && guests[i].Seconds < 180) Row("Neuer Gast", guests[i].Seconds < 25 ? "Beide klopfen beieinander an …" : "Noch kein Weg gefunden. Versucht es andersherum: Der Gast eröffnet die Partie und lädt dich ein.", guests[i].Seconds < 25 ? Ui.Text.Color : Bad);
            void Row(string name, string state, Color c) { Ui.Label(new Rect(x + 8, y, 150, 22), name, Ui.Text); Ui.Label(new Rect(x + 170, y + 2, wide - 170, 22), state, Ui.Small, c); y += 23; rows++; }
            if (rows == 0) { Ui.Label(new Rect(x + 8, y, wide, 22), "Noch niemand.", Ui.Small); y += 23; }
            int free = 0; if (match != null) { foreach (var p in match.W.Players) if (p.Active && p.IsAi && !p.Raider && !p.Defeated) free++; } else if (setup != null) foreach (var p in setup.Slots) if (p.Type == SlotType.Open) free++;
            if (free == 0 || match != null) Ui.Label(new Rect(x + 8, y + 2, wide, 22), free == 0 ? match != null ? "Zurzeit führt der Computer keinen Platz, den ein Gast übernehmen könnte." : "Kein Platz ist frei. Stell im Warteraum einen auf „offen“." : "Wer jetzt noch kommt, übernimmt einen Platz, den gerade der Computer führt.", Ui.Small, free == 0 ? Bad : null);

            y = r.yMax - 138; Ui.Label(new Rect(x, y + 6, 180, 26), "Vermittler (freiwillig)", Ui.Text); broker = Ui.TextField(new Rect(x + 186, y, wide - 186 - 186, 34), "vermittler", broker, 120, out bool set, true);
            if (Ui.Btn(new Rect(r.xMax - 26 - 176, y, 176, 34), broker.Trim() == "" && on.BrokerName != "" ? "Ohne Vermittler" : "Übernehmen", broker.Trim() != on.BrokerName) || set && broker.Trim() != on.BrokerName) { broker = broker.Trim(); Options.Broker = broker; server.GoOnline(broker); }
            Ui.Label(new Rect(x + 186, y + 38, wide - 186, 40), on.BrokerTrouble != "" ? on.BrokerTrouble : "Adresse eines eigenen Vermittlers, etwa beispiel.de:47812/geheim. Damit klappt es immer, auch ohne Antworten. Das Programm dafür gibt es als eigenes Paket.", Ui.Small, on.BrokerTrouble != "" ? Bad : null);
            Ui.Label(new Rect(x, r.yMax - 44, wide - 200, 36), "Um deine Adresse zu erfahren, fragt das Spiel STUN-Server von Cloudflare, Google, sipgate und Nextcloud. Sie sehen dabei nur deine IP-Adresse.", Ui.Small);
            if (Ui.Btn(new Rect(r.xMax - 26 - 176, r.yMax - 52, 176, 38), "Fertig")) Inviting = false;
        }
        /// <summary>„34 ms“, bei Umwegen mit Zusatz.</summary>
        public string Distance(int slot) => client.Pings[slot] < 0 ? "" : client.Pings[slot] + " ms" + (client.Relayed[slot] ? " über den Vermittler" : "");

        /// <summary>Was der Gast sieht, bis der Gastgeber ihn hört.</summary>
        void Knocking(Rect r)
        {
            var v = Visit; float x = r.x + 40, wide = r.width - 80, y = r.y + 170; int dots = (int)(Now * 2) % 4; Ui.Label(new Rect(r.x, y, r.width, 34), "Verbinde mit dem Gastgeber " + new string('.', dots), Ui.CenterHead); y += 56;
            if (!v.Asking) { Ui.Label(new Rect(x, y, wide, 60), "Dein Spiel klopft auf allen Wegen an, die in der Einladung stehen.", Ui.Center); return; }
            Ui.Label(new Rect(x, y, wide, 48), "Der Router des Gastgebers lässt dich noch nicht herein. Schick ihm diese Antwort zurück; er fügt sie unter „Übers Internet einladen“ ein. Lass dein Spiel so lange offen.", Ui.Text); y += 58;
            Code(new Rect(x, y, wide, 34), v.Answer, Reply); y += 54;
            string more = v.Seconds > 150 ? "Hat der Gastgeber deine Antwort eingefügt? Dann führt zwischen euren Routern kein direkter Weg hindurch. Versucht es andersherum: Du eröffnest die Partie und lädst ihn ein. Hilft auch das nicht, braucht ihr einen Vermittler."
                : v.Fickle ? "Dein Router wechselt für jede Gegenstelle den Anschluss. Es kann sein, dass ihr einen Vermittler braucht oder besser du die Partie eröffnest." : ""; Ui.Label(new Rect(x, y, wide, 70), more, Ui.Text, Ui.Gold);
        }
    }
}
