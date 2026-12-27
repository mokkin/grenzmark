using System;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Spielart in Einzelspiel und Warteraum: freie Partie jeder gegen jeden oder gemeinsam eine Burg gegen Überfälle halten.</summary>
    sealed partial class App
    {
        static readonly string[] Modes = { "Freie Partie", "Überfälle" }, WaveNames = { "10 Wellen", "15 Wellen", "20 Wellen", "Wellen ohne Ende" };
        static readonly byte[] WaveCounts = { 10, 15, 20, GameSetup.Endless };
        static readonly string[] FuryInfos =
        {
            "Leicht: Die erste Welle kommt nach sechs Minuten, und jede ist gut ein Drittel schwächer als bei „mittel“.",
            "Mittel: Die erste Welle kommt nach fünf Minuten. Bald bringen die Angreifer Rammböcke und Leitern mit, später Türme, Mineure und Geschütze.",
            "Schwer: Die erste Welle kommt nach viereinhalb Minuten. Jede ist gut ein Fünftel stärker, und das schwere Gerät rückt früher an.",
            "Meisterlich: Die erste Welle kommt nach vier Minuten. Jede ist um fast die Hälfte stärker und besser gerüstet, und die Pausen sind kürzer."
        };
        static readonly string[] MateInfos =
        {
            "Friedlich: siedelt gemächlich und stellt höchstens zehn Soldaten.", "Leicht: wächst langsam, forscht nicht und bleibt in der zweiten Epoche.", "Mittel: solide Wirtschaft, forscht, besetzt die bedrohte Mauer und schließt Breschen.",
            "Schwer: wächst schnell, baut mehr Türme und wählt Truppen passend zu den Angreifern.", "Meisterlich: wie schwer, dazu schneller und mit 20 % mehr Ertrag beim Sammeln."
        };
        /// <summary>Einstellungen der anderen Spielart, solange jemand im Einzelspiel hin- und herschaltet.</summary>
        GameSetup other;

        /// <summary>Vorgabe für Überfälle: allein gegen die Wellen, mit dem, was zuletzt gewählt war.</summary>
        static GameSetup Beset() { var s = Fresh(false); for (int i = 1; i < GameSetup.MaxPlayers; i++) { s.Slots[i].Type = SlotType.Closed; s.Slots[i].Name = ""; } s.Map = MapType.Flusstal; s.Waves = (byte)Options.Waves; s.Fury = (byte)Options.Fury; return s; }
        /// <summary>Schaltet den Warteraum um. Höchstens fünf halten die Burg: Überzählige freie Plätze schließen sich und öffnen sich beim Zurückschalten wieder.</summary>
        static void Convene(GameSetup s, bool raid)
        {
            if (!raid) { s.Waves = 0; foreach (var p in s.Slots) if (p.Type == SlotType.Closed) p.Type = SlotType.Open; return; }
            s.Waves = (byte)Options.Waves; s.Fury = (byte)Options.Fury; if (s.Maritime) s.Map = MapType.Flusstal; int left = GameSetup.MaxDefenders; foreach (var p in s.Slots) if (p.Type == SlotType.Human) left--;
            foreach (var p in s.Slots) if (p.Type != SlotType.Human && p.Type != SlotType.Closed && left-- <= 0) { p.Type = SlotType.Closed; p.Name = ""; }
        }

        /// <summary>Plätze und Einstellungen für Überfälle. Gibt true zurück, wenn etwas geändert wurde.</summary>
        bool Garrison(Rect r, GameSetup s, int mine, bool host, bool lobby)
        {
            bool changed = false; int line = 0; for (int i = 0; i < GameSetup.MaxPlayers; i++) if (i < GameSetup.MaxDefenders || s.Slots[i].Type != SlotType.Closed) changed |= Row(new Rect(r.x, r.y + line++ * 38, r.width, 38), i, s, mine, host, lobby, false);
            if (line <= GameSetup.MaxDefenders)
            {
                var b = new Rect(r.x, r.y + 196, r.width, 110); Ui.Fill_(b, new Color(0, 0, 0, .28f)); var folk = s.Slots[Mathf.Max(0, mine)].Faction; Ui.Image(new Rect(b.x + 8, b.y + 3, 104, 104), Icons.Get(Kind.Lord, Mathf.Max(0, mine), folk == GameSetup.Lot ? Faction.Boehmen : folk)); Ui.Image(new Rect(b.xMax - 112, b.y + 3, 104, 104), Icons.Get(Kind.Lord, GameSetup.MaxPlayers - 2, Faction.Boehmen, Art.Models.Warlord));
                bool endless = s.Waves == GameSetup.Endless; int best = endless ? Options.Best(s.Fury) : 0; Ui.Label(new Rect(b.x + 124, b.y + 9, b.width - 248, 24), "Haltet die Burg", Ui.Text, Ui.Gold);
                Ui.Label(new Rect(b.x + 124, b.y + 32, b.width - 248, 76), "Welle um Welle zieht von allen Seiten heran, jede stärker als die vorige und jede fünfte unter einem Heerführer. Fällt der Burgherr, ist die Burg verloren. " + (!endless ? $"Nach {s.Waves} abgewehrten Wellen ist sie gerettet." : best > 0 ? $"Bestwert auf dieser Stufe: {best} {(best == 1 ? "Welle" : "Wellen")}." : "Wie viele Wellen haltet ihr aus?"), Ui.Text);
            }
            float yy = r.y + 314; var where = new Rect(r.x + 30, yy, 190, 34); int land = (int)MapType.Binnenmeer, m = Ui.Next(where, Maps[..land], Mathf.Min((int)s.Map, land - 1), host); if (m != (int)s.Map && host) { s.Map = (MapType)m; changed = true; }
            int w = Mathf.Max(0, Array.IndexOf(WaveCounts, s.Waves)), w2 = Ui.Next(new Rect(r.x + 230, yy, 250, 34), WaveNames, w, host); if (w2 != w) { s.Waves = WaveCounts[w2]; Options.Waves = s.Waves; changed = true; }
            if (Ui.Btn(new Rect(r.x + 492, yy, 200, 34), "Karte Nr. " + s.Seed % 100000, host)) { s.Seed = (uint)GD.RandRange(1, int.MaxValue); changed = true; }
            int f = Ui.Next(new Rect(r.x + 30, yy + 42, 250, 34), Array.ConvertAll(World.FuryNames, x => "Angreifer: " + x), s.Fury, host); if (f != s.Fury) { s.Fury = (byte)f; Options.Fury = f; changed = true; } Ui.Label(new Rect(r.x + 292, yy + 41, 510, 40), FuryInfos[s.Fury], Ui.Small);
            changed |= Strengths(new Rect(r.x + 30, yy + 84, 250, 34), s, host, "Alle Mitstreiter: ", "Mitstreiter: gemischt", "Gemischte Stufen: Jeder Mitstreiter spielt mit der Stärke, die in seiner Zeile steht.", MateInfos);
            Tell(where, MapInfos[(int)s.Map]); return changed;
        }
    }
}
