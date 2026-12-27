using System;
using System.Collections.Generic;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Schilder über Feldern und Werkstätten, in denen niemand arbeitet, und die Rückfrage vor dem Verlassen einer Partie.</summary>
    sealed partial class Hud
    {
        // ------------------------------------------------------------ Unbesetzte Arbeitsplätze
        readonly Dictionary<int, float> since = new Dictionary<int, float>(); readonly List<Entity> vacant = new List<Entity>(); readonly List<(Entity b, Vector2 at, float r)> signs = new List<(Entity, Vector2, float)>(); int nextVacant; float wide; readonly HashSet<int> kept = new HashSet<int>();
        /// <summary>So lange muss ein Arbeitsplatz leer stehen, bis das Schild erscheint: Beim Wechsel des Arbeiters flackert nichts.</summary>
        const float Patience = 1.2f;
        public int VacantCount => vacant.Count;
        static bool Workplace(Entity b) => b.Built && !b.Dead && (b.Def.Tilled || b.Def.Crafts);
        void Vacancies()
        {
            vacant.Clear(); signs.Clear(); if (m.P.Defeated) return; if (m.P.Alarm) { since.Clear(); return; } kept.Clear(); foreach (var u in W.Units) if (u.Fled && u.Owner == m.Me) kept.Add(u.JobAt); foreach (var b in W.Buildings) if (b.Crew != null) foreach (var u in b.Crew) if (u.Fled && u.Owner == m.Me) kept.Add(u.JobAt);     // nach der Entwarnung ist mancher noch auf dem Weg
            foreach (var b in W.Buildings) if (b.Owner == m.Me && Workplace(b)) { if (W.WorkerOf(b) != null || kept.Contains(b.Id)) since.Remove(b.Id); else { since.TryAdd(b.Id, App.Now); if (App.Now - since[b.Id] > Patience) vacant.Add(b); } }
            // Aus der Nähe größer, von weit oben noch gut zu sehen
            float r = 15 * Mathf.Clamp(26 / m.Rig.Distance, .78f, 1.3f); var folk = m.P.Faction;
            foreach (var b in vacant)
            {
                bool front = m.Rig.Project(m.View.PosOf(b, 1) + Vector3.Up * (b.Def.Tilled ? .35f : ModelCache.Height(b, W) + .1f), out var s); s /= Ui.Scale; if (!front || s.X < -40 || s.Y < 0 || s.X > Ui.W + 40 || s.Y > Ui.H) continue;
                float age = App.Now - since[b.Id] - Patience, pop = Util.Clamp01(age * 4); pop = 1 + .35f * Mathf.Sin(pop * Mathf.Pi) - (1 - pop); var at = s - new Vector2(0, r * 1.95f + 2.2f * Mathf.Sin(App.Now * 2.6f + b.Id) + (m.Selection.Contains(b) ? 9 : 0)); signs.Add((b, at, r * pop));
            }
            // Weiter hinten zuerst, damit sich Schilder richtig überdecken
            signs.Sort((a, b) => a.at.Y.CompareTo(b.at.Y)); foreach (var (b, at, q) in signs) Ui.Vacancy(at, q, b.Kind == Kind.Weir ? Icons.Get(Kind.FishingBoat, m.Me, folk) : null, m.Selection.Contains(b) || (Ui.Mouse - at).Length() < q);
        }
        /// <summary>Arbeitsplatz, dessen Schild unter dem Zeiger liegt.</summary>
        public Entity SignAt(Vector2 screen) { var p = screen / Ui.Scale; if (!App.Clean) for (int i = signs.Count - 1; i >= 0; i--) if (!signs[i].b.Dead && (signs[i].at - p).Length() < signs[i].r * 1.1f) return signs[i].b; return null; }
        /// <summary>Springt der Reihe nach zu den unbesetzten Arbeitsplätzen.</summary>
        public void ShowVacant()
        {
            if (vacant.Count == 0) return; var b = vacant[nextVacant++ % vacant.Count]; m.Selection.Clear(); m.Selection.Add(b); m.Rig.JumpTo(b.X * Util.F, b.Y * Util.F);
        }
        Rect VacantBox => new Rect(Ui.W - 192 - wide, 42, wide, 28);
        void VacantButton()
        {
            if (vacant.Count == 0) { wide = 0; return; }
            string s = $"Unbesetzt: {vacant.Count}"; wide = Ui.Width(s, Ui.Text) + 48; var r = VacantBox; if (Ui.Btn(r, "")) ShowVacant(); Ui.Vacancy(new Vector2(r.x + 17, r.y + 13), 9, null, false); Ui.Label(new Rect(r.x + 32, r.y + 4, wide - 34, 22), s, Ui.Text);
            Explain(r, "Felder und Werkstätten, in denen niemand arbeitet\nEin Klick springt zum nächsten. Dann einen Siedler auswählen und mit rechts darauf klicken.");
        }

        // ------------------------------------------------------------ Rückfrage
        enum Question { None, Quit, Resign, Fork }
        Question ask;
        /// <summary>Fragt nach, bevor es zurück ins Hauptmenü geht.</summary>
        void AskToQuit() { ask = Question.Quit; Halt(); }
        /// <summary>Zurück ins Spiel: Rückfrage und Menü schließen, die Partie läuft weiter.</summary>
        void Resume() { before = false; ask = Question.None; menu = false; Halt(); }
        /// <summary>held: Ein Fenster hält die Partie an; before: Sie stand schon vorher, weil der Spieler P gedrückt hatte.</summary>
        bool held, before;
        /// <summary>Solange Menü, Steuerung oder Rückfrage offen sind, steht die eigene Partie. Danach geht es weiter wie zuvor.</summary>
        void Halt()
        {
            bool open = menu || ShowHelp || ask != Question.None; if (!m.Solo || open == held) return; held = open;
            if (open) { before = m.Client.Paused; m.Client.Paused = true; } else m.Client.Paused = before;
        }
        void Ask()
        {
            if (ask == Question.Fork) { AskToFork(); return; } bool quit = ask == Question.Quit, save = quit && !m.Watching && !m.P.Defeated && !W.Over && (m.Solo || !m.Client.CatchingUp && m.Arrived); var r = Window(save ? 640 : 500, 214);
            Ui.Label(new Rect(r.x, r.y + 18, r.width, 34), quit ? m.Solo ? "Spiel wirklich beenden?" : "Partie wirklich verlassen?" : "Wirklich aufgeben?", Ui.CenterHead);
            string why = !quit ? "Deine Siedlung ist dann verloren." : m.Solo ? save ? App.I.Taping ? "Der Stand wird von selbst gesichert und bleibt unter „Spiel laden“, bis zwanzig weitere Partien gespielt sind. Von Hand gespeichert bleibt er auf Dauer." : "Ohne zu speichern geht der Fortschritt verloren." : "Diese Partie ist dann vorbei." : Farewell();
            Ui.Label(new Rect(r.x + 24, r.y + 66, r.width - 48, 60), why, Ui.Center); float w = save ? 190 : 210, gap = (r.width - (save ? 3 : 2) * w) / (save ? 4 : 3), x = r.x + gap;
            bool B(string s) { bool hit = Ui.Btn(new Rect(x, r.yMax - 64, w, 42), s); x += w + gap; return hit; }
            if (B(quit ? m.Live ? "Nein, weiter zusehen" : "Nein, weiterspielen" : "Nein")) { Resume(); return; }
            if (save && B("Speichern, beenden")) { if (App.I.SaveGame()) App.I.Leave(); else Resume(); return; }
            if (B(quit ? m.Solo ? "Ja, beenden" : "Ja, verlassen" : "Ja, aufgeben")) { if (quit) { App.I.Leave(); return; } m.Client.Issue(new Command { Type = Cmd.Resign }); Resume(); }
        }
    }
}
