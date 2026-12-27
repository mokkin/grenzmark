using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Net;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probelauf „wiederholung“: selbsttätig gesichert und fortgesetzt, Aufzeichnung ansehen, springen, die Partie übernehmen.</summary>
    sealed partial class SelfTest
    {
        static GameSetup Cast(uint seed, params (Faction Folk, int Team, bool Human)[] all)
        {
            var s = new GameSetup { Seed = seed, Map = MapType.Heide, PointLimit = 0 }; for (int i = 0; i < GameSetup.MaxPlayers; i++) s.Slots[i] = i >= all.Length ? new Slot { Type = SlotType.Closed, Team = (byte)i } : new Slot { Type = all[i].Human ? SlotType.Human : SlotType.Ai, Name = all[i].Human ? "Ich" : "Computer " + (i + 1), Team = (byte)all[i].Team, Faction = all[i].Folk, AiLevel = 2 }; return s;
        }
        /// <summary>Rechnet eine ganze Partie im Voraus und legt sie als Aufzeichnung ab; den Menschen vertritt der Computer.</summary>
        static void Produce(string file, GameSetup setup, int ticks)
        {
            var w = new World(setup); using var tape = new Recorder(file, new SaveGame { Setup = setup }, true); while (w.Tick < ticks && !w.Over) { var turn = new List<Command>(); if (w.Tick == 0) turn.Add(new Command { Type = Cmd.ToAi, Arg = 1 }); if (w.Tick == 6000) tape.Chat(w.Tick, 1, "Gleich komme ich euch besuchen."); tape.Turn(turn); w.Step(turn); w.Events.Clear(); w.Step(null); w.Events.Clear(); } if (w.Over) tape.End(w.WinnerTeam, w.WonBy);
        }
        /// <summary>Probelauf „absturz“, zweimal hintereinander gestartet: Der erste bricht mitten in der Partie hart ab, der zweite setzt sie fort.</summary>
        async Task Crash(float cx)
        {
            string note = Path.Combine(Records.Tapes, "vorher.txt"); if (!File.Exists(note))
            {
                App.I.StartSolo(Cast(9, (Faction.Sachsen, 0, true), (Faction.Mongolen, 1, false), (Faction.Schotten, 2, false))); Check(await Until(() => App.I.Match != null, 20), "Partie läuft"); RenderingServer.RenderLoopEnabled = false; await Until(() => { App.I.Match.Client.Speed = 40; return App.I.Match.W.Tick > 2400; }, 60);
                File.WriteAllText(note, App.I.Match.W.Tick.ToString()); GD.Print("  Info: harter Abbruch"); System.Diagnostics.Process.GetCurrentProcess().Kill(); return;
            }
            int before = int.Parse(File.ReadAllText(note)); await Gui(cx, 253 + 58 * 2); await Frames(20); await Shot("330-nach-dem-absturz"); await Press("Weiterspielen"); Check(await Opens(), "nach dem Absturz steht die Partie unter „Spiel laden“ und geht weiter");
            int now = App.I.Match.W.Tick; Check(now > before - 60 && now < before + 60, $"verloren sind höchstens die letzten Augenblicke (Takt {before}, weiter bei {now})");
        }
        /// <summary>„Weiterspielen“ in der obersten Zeile von „Spiel laden“.</summary>
        static Vector2 Newest(float cx) => new Vector2(cx + 61, 195 + 56 + 30) * Ui.Scale;
        async Task Tapes(float cx)
        {
            string[] Files() => Directory.Exists(Records.Tapes) ? Directory.GetFiles(Records.Tapes) : Array.Empty<string>(); Vector2 Row(int i, float right) => new Vector2(cx + 426 - 8 - right, 195 + 56 + i * 66 + 30);
            var making = Task.Run(() => { }); await Gui(cx, 253 + 58 * 3); await Shot("300-keine-wiederholungen"); await Gui(cx - 450 + 114, 195 + 646 - 40);

            // Selbsttätig gesichert: Partie ohne Speichern verlassen und fortsetzen
            App.I.StartSolo(Cast(5, (Faction.Boehmen, 0, true), (Faction.Sachsen, 1, false))); Check(await Until(() => App.I.Match != null, 20), "Partie läuft"); var m = App.I.Match; Check(App.I.Taping && Files().Length == 1, "und wird von Anfang an aufgezeichnet"); RenderingServer.RenderLoopEnabled = false; long start = new FileInfo(Files()[0]).Length;
            var s = m.W.Units.Find(u => u.Owner == m.Me && u.Kind == Kind.Settler); m.Client.Issue(new Command { Type = Cmd.Move, Ids = new[] { s.Id }, X = s.X + 6000, Y = s.Y + 6000 }); await Until(() => { m.Client.Speed = 40; return m.W.Tick > 900; }, 30); RenderingServer.RenderLoopEnabled = true; m.Client.Speed = 1; long size = new FileInfo(Files()[0]).Length; Check(size > start + 400, $"die Datei wächst mit ({start} auf {size} Bytes)");
            await Tap(Key.Escape); await Gui(cx, Ui.H / 2 - 190 + 62 + 5 * 50 + 20); await Shot("301-beenden"); int tick = m.W.Tick; uint sum = m.W.Checksum(); int x = s.X; await Gui(cx + 320 - 17.5f - 95, Ui.H / 2 + 107 - 43); await Frames(5); Check(App.I.Match == null, "ohne zu speichern beendet");
            await Gui(cx, 253 + 58 * 2); await Frames(20); await Shot("302-spiel-laden"); string before = Files()[0]; await Click(Newest(cx)); Check(await Opens(), "„Weiterspielen“ setzt die Partie fort"); m = App.I.Match; s = m.W.Get(s.Id);
            Check(m.W.Tick >= tick && m.W.Tick < tick + 60 && s != null && s.Owner == m.Me, $"genau dort, wo sie stand (Takt {tick}, jetzt {m.W.Tick})"); Check(m.Solo && await Until(() => m.W.Tick > tick + 60, 10), "allein, und sie läuft"); Check(await Until(() => { m.Client.Speed = 40; return Files().Length == 1; }, 30) && Files()[0] != before, "reicht die neue Aufzeichnung weiter, geht die alte darin auf"); m.Client.Speed = 1; await Tap(Key.F5); await Frames(5); App.I.Leave(); await Frames(5);
            await Gui(cx, 253 + 58 * 2); await Frames(20); await Shot("303-von-hand-gespeichert"); await Gui(cx - 450 + 114, 195 + 646 - 40);

            // Eine lange Partie zum Ansehen
            string file = Path.Combine(Records.Tapes, "2026-01-02 03-04-05.gmrec"); float t0 = App.Now; making = Task.Run(() => Produce(file, Cast(21, (Faction.Normannen, 0, true), (Faction.Sachsen, 1, false), (Faction.Boehmen, 0, false), (Faction.Byzantiner, 1, false)), 21000)); await Until(() => making.IsCompleted, 90); if (making.IsFaulted) throw making.Exception; GD.Print($"  Info: Aufzeichnung in {App.Now - t0:0.0} s errechnet, {new FileInfo(file).Length / 1000} kB");
            await Gui(cx, 253 + 58 * 3); await Frames(30); await Shot("304-wiederholungen"); int row = 0; for (int i = 0; i < 3; i++) { await Click(Row(row, 88 + 6 + 58) * Ui.Scale); if (Files().Any(f => f.EndsWith("05+.gmrec"))) break; row++; } Check(Files().Any(f => f.EndsWith("05+.gmrec")), "„Behalten“ schützt eine Aufzeichnung"); await Click(Row(row, 88 + 6 + 116 + 6 + 50) * Ui.Scale); t0 = App.Now; Check(await Until(() => App.I.Match != null, 20) && App.I.Match.Watching, "„Ansehen“ spielt sie vor"); await Replay(cx);
        }
        Match M => App.I.Match;
        /// <summary>Wartet, bis eine Partie da und der bisherige Verlauf nachgerechnet ist.</summary>
        Task<bool> Opens(float sec = 60) => Until(() => App.I.Match != null && App.I.Match.Arrived, sec);
        async Task<bool> Leap(int before, float sec = 30) { var c = M.Client; bool ok = await Until(() => c.Leaps > before && c.Goal < 0 && M.W == c.World, sec); await Frames(2); return ok; }
        async Task Replay(float cx)
        {
            var c = M.Client; float left = cx - 440; Vector2 Bar(float part) => new Vector2(left + 12 + 856 * part, 42 + 46 + 18); await Frames(5); await Shot("305-beginn"); float t0 = App.Now; Check(await Until(() => c.Past.Ready || c.Past.Fault != null, 90) && c.Past.Ready, $"Verlauf nach {App.Now - t0:0.0} s bekannt: {c.Past.Fights.Count} Gefechte, {c.Past.Notes.Count} Wendepunkte {c.Past.Fault}");
            Check(c.Paused == false && c.World.Tick > 0, "läuft"); int n = c.Leaps; ulong u = Time.GetTicksUsec(); await Tap(Key.N); Check(await Leap(n), $"Taste N springt zum nächsten Gefecht, {(Time.GetTicksUsec() - u) / 1000} ms"); var f = c.Past.Fights[0]; Check(Math.Abs(M.W.Tick - (f.From - 120)) < 30 && (M.Rig.Focus - new Vector2(f.X, f.Y)).Length() < .5f, $"kurz davor, an den Ort (Takt {M.W.Tick}, Beginn {f.From})");
            c.Speed = 4; await Until(() => M.W.Tick > f.From + 160, 20); c.Speed = 1; await Shot("306-gefecht"); c.Paused = true; foreach (float part in new[] { .8f, .3f, .55f }) { n = c.Leaps; u = Time.GetTicksUsec(); await Click(Bar(part) * Ui.Scale); bool ok = await Leap(n); GD.Print($"  Info: Sprung zu {part * 100:0} %: {(Time.GetTicksUsec() - u) / 1000} ms"); Check(ok && Math.Abs(M.W.Tick - part * c.Length) < c.Length * .02f, $"Klick in die Zeitleiste ({M.W.Tick} von {c.Length})"); }
            // Viele Sprünge hintereinander: Die alten Darstellungen müssen ganz verschwinden
            async Task<(double Nodes, double Objects, double Tex, double Mem)> Load() { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); await Frames(6); double G(Performance.Monitor w) => Performance.GetMonitor(w); return (G(Performance.Monitor.ObjectNodeCount), G(Performance.Monitor.ObjectCount), G(Performance.Monitor.RenderVideoMemUsed) / 1e6, G(Performance.Monitor.MemoryStatic) / 1e6); }
            RenderingServer.RenderLoopEnabled = false; async Task Hop(float to) { int k = c.Leaps; c.Seek((int)(c.Length * to)); await Leap(k); } await Hop(.5f); var l0 = await Load(); long net = GC.GetTotalMemory(true) / 1000000; float t1 = App.Now; for (int i = 0; i < 16; i++) await Hop(i % 2 == 0 ? .9f : .5f); t1 = App.Now - t1; var l1 = await Load(); RenderingServer.RenderLoopEnabled = true;
            Check(l1.Nodes < l0.Nodes * 1.1 + 200 && l1.Objects < l0.Objects * 1.2 + 500 && l1.Tex < l0.Tex * 1.15 + 20 && l1.Mem < l0.Mem * 1.15 + 20, $"16 Sprünge in {t1:0.0} s, nichts bleibt liegen: Knoten {l0.Nodes:0} → {l1.Nodes:0}, Objekte {l0.Objects:0} → {l1.Objects:0}, Grafikspeicher {l0.Tex:0} → {l1.Tex:0} MB, Speicher {l0.Mem:0} → {l1.Mem:0} MB, .NET {net} → {GC.GetTotalMemory(true) / 1000000} MB");
            var big = c.Past.Fights.OrderByDescending(q => q.Dead).First(); float at = big.From / (float)c.Length; Input.ParseInputEvent(new InputEventMouseMotion { Position = Bar(at) * Ui.Scale, GlobalPosition = Bar(at) * Ui.Scale }); await Frames(3); await Shot("307-zeitleiste"); n = c.Leaps; await Click(Bar(at) * Ui.Scale); await Leap(n); Check(M.W.Tick <= big.From && M.W.Tick > big.From - 200, "Klick auf die Schwerter springt kurz vor das Gefecht");
            c.Paused = false; c.Speed = 8; await Until(() => M.W.Tick > (big.From + big.To) / 2, 40); c.Speed = 1; c.Paused = true; M.Rig.Zoom(19); await Frames(4); await Shot("308-schlacht");

            // Sicht, Spielertabelle, Auswahl
            await Gui(left + 880 - 12 - 138 - 6 - 92, 42 + 24); Check(!M.AllSeeing && !M.View.Vision.RevealAll, "nur die Sicht eines Spielers"); int known = M.View.Vision.State.Count(q => q > 0), lit = M.View.Vision.State.Count(q => q == 2); Check(known > lit && known < M.W.Size * M.W.Size, $"sichtbar {lit}, erkundet {known} von {M.W.Size * M.W.Size} Feldern"); await Frames(20); await Shot("309-sicht");
            await Gui(150, Ui.H - 178 + 6 + 18 + 18.4f * 1.5f); Check(M.Me == 1, "Klick in die Tabelle wechselt den Spieler"); await Frames(20); await Shot("310-anderer"); await Tap(Key.V); Check(M.AllSeeing, "Taste V deckt alles auf"); await Gui(150, Ui.H - 178 + 6 + 18 + 18.4f * 1.5f); var hall = M.W.Buildings.Find(b => b.Owner == 1 && b.Kind == Kind.Hall) ?? M.W.Buildings.Find(b => b.Owner == 1); Check((M.Rig.Focus - new Vector2(hall.X, hall.Y) * Util.F).Length() < .5f, "zweiter Klick springt zu seiner Siedlung");
            await Tap(Key.Key1); Check(M.Me == 0, "Zahlen wählen den Spieler"); await Frames(3); await Click(On(hall, .6f)); Check(M.Selection.Count == 1 && M.Selection[0].Owner == 1 && M.Me == 1, "Klick auf ein fremdes Gebäude zeigt dessen Werte"); await Shot("311-siedlung"); int kept = M.Selection[0].Id; n = c.Leaps; await Tap(Key.Pagedown); await Leap(n); Check(M.Selection.Count == 1 && M.Selection[0].Id == kept && M.Me == 1, "nach einem Sprung bleiben Auswahl, Sicht und Blick");
            int units = M.W.Units.Count(q => q.Moving); await Click(On(hall, .6f) + new Vector2(120, 60), MouseButton.Right); Check(M.Log.Count > 0, "Rechtsklick gibt keinen Befehl, nur einen Hinweis"); await Tap(Key.F1); await Frames(3); Check(M.Hud.Modal, "Hilfe"); await Tap(Key.F1);
            // Ziehen: erst beim Loslassen springt sie
            n = c.Leaps; Vector2 a = Bar(.5f) * Ui.Scale, b2 = Bar(.12f) * Ui.Scale; Input.ParseInputEvent(new InputEventMouseMotion { Position = a, GlobalPosition = a }); await Frames(1); Input.ParseInputEvent(new InputEventMouseButton { Position = a, GlobalPosition = a, ButtonIndex = MouseButton.Left, Pressed = true }); await Frames(2); Input.ParseInputEvent(new InputEventMouseMotion { Position = b2, GlobalPosition = b2 }); await Frames(3); Check(c.Leaps == n && c.Goal < 0, "Ziehen zeigt nur die Zeit"); await Shot("312-ziehen"); Input.ParseInputEvent(new InputEventMouseButton { Position = b2, GlobalPosition = b2, ButtonIndex = MouseButton.Left, Pressed = false }); await Leap(n); Check(Math.Abs(M.W.Tick - .12f * c.Length) < c.Length * .01f, "Loslassen springt");
            n = c.Leaps; await Click(Bar(.9995f) * Ui.Scale); await Leap(n); c.Paused = false; await Until(() => c.Ended, 10); await Frames(4); Check(c.Ended, "am Ende hält sie an"); await Shot("313-ende"); n = c.Leaps; await Tap(Key.Space); await Leap(n); Check(M.W.Tick < 100, "Leertaste beginnt von vorn");

            // Übernehmen
            n = c.Leaps; await Click(Bar(.4f) * Ui.Scale); await Leap(n); await Gui(left + 880 - 12 - 69, 42 + 24); await Frames(3); await Shot("314-uebernehmen"); int from = M.W.Tick; await Gui(cx - 280 + 345, Ui.H / 2 - 126 + 137); await Gui(cx + 280 - 160, Ui.H / 2 + 126 - 43); Check(await Until(() => App.I.Match != null && !M.Watching && M.Arrived, 60), "„Ab hier spielen“ beginnt eine eigene Partie");
            var m = M; var w = m.W; Check(m.Me == 2 && !w.Players[2].IsAi && w.Players[0].IsAi && w.Tick >= from && w.Tick < from + 80, $"an derselben Stelle, als {m.P.Name} (Takt {from}, jetzt {w.Tick})"); await Frames(10); await Shot("315-eigene-partie"); var man = w.Units.Find(q => q.Owner == 2 && q.Kind == Kind.Settler); int mx = man.X, my = man.Y; m.Client.Issue(new Command { Type = Cmd.Hold }); m.Client.Issue(new Command { Type = Cmd.Move, Ids = new[] { man.Id }, X = mx + 8000, Y = my }); Check(await Until(() => man.Order == Order.Move, 5), "die Leute hören auf mich"); await Tap(Key.F5); await Frames(5); int saved = w.Tick; App.I.Leave(); await Frames(5);
            await Gui(cx, 253 + 58 * 2); await Frames(30); await Click(Newest(cx)); Check(await Opens() && M.Me == 2 && M.W.Tick >= saved && !M.W.Players[2].IsAi, "auch gespeichert und geladen bleibt es mein Platz");
            // Niederlage: gleich noch einmal ansehen
            M.Client.Issue(new Command { Type = Cmd.Resign }); Check(await Until(() => M.Hud.ShowEnd, 10), "aufgegeben"); await Frames(5); await Shot("316-niederlage"); await Gui(cx - 380 + 380, Ui.H / 2 + 270 - 40); Check(await Until(() => App.I.Match != null && App.I.Match.Watching, 30), "„Wiederholung ansehen“ nach der Partie"); await Tap(Key.Escape); await Frames(3); await Shot("317-menue"); await Gui(cx, Ui.H / 2 - 140 + 62 + 3 * 50 + 20); await Frames(20); Check(App.I.Match == null, "zurück zur Liste"); await Shot("318-liste");
            int all = Directory.GetFiles(Records.Tapes).Length; var drop = new Vector2(cx + 426 - 8 - 44, 195 + 56 + 66 + 30) * Ui.Scale; await Click(drop); await Frames(3); Check(Directory.GetFiles(Records.Tapes).Length == all, "„Löschen“ fragt erst nach"); await Shot("319-loeschen"); await Click(drop); Check(Directory.GetFiles(Records.Tapes).Length == all - 1, "der zweite Klick löscht");
        }
    }
}
