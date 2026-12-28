using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>
    /// Probeläufe zum Überfallmodus: „ueberfallmenue“ (Einstellungen im Einzelspiel und im Warteraum), „ueberfall“ (Bedienung bis zur ersten Welle), „grossangriff“ (Welle 15 mit allem Gerät),
    /// „ausgang“ (Sieg, Niederlage, Wiederholung); dazu „bekehren“ und „glocke“ in einer freien Partie.
    /// </summary>
    sealed partial class SelfTest
    {
        static GameSetup Castle(int mates = 0, byte waves = 15, byte fury = 1, uint seed = 11, MapType map = MapType.Flusstal)
        {
            var s = new GameSetup { Seed = seed, Map = map, PointLimit = 0, Waves = waves, Fury = fury }; for (int i = 0; i < GameSetup.MaxPlayers; i++) s.Slots[i] = new Slot { Type = SlotType.Closed, Team = (byte)i };
            s.Slots[0] = new Slot { Type = SlotType.Human, Name = "Spieler" }; for (int i = 1; i <= mates; i++) s.Slots[i] = new Slot { Type = SlotType.Ai, Name = "Computer " + (i + 1), AiLevel = 3, Faction = (Faction)i, Team = (byte)i }; return s;
        }
        /// <summary>Lässt die gewünschte Welle als nächste antreten, in so vielen Sekunden.</summary>
        static void Leap(World w, int wave, int seconds) { w.Wave = wave - 1; typeof(World).GetMethod("Plan", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(w, null); w.WaveAt = w.Tick + seconds * 20; }
        async Task Garrison(GameSetup s) { App.I.StartSolo(s); Check(await Until(() => App.I.Match != null, 30), "Überfallpartie gestartet"); await Settle(); await Frames(12); }
        /// <summary>Zeiger in die Mitte: Am Bildrand schöbe er die Karte fort.</summary>
        async Task Settle() { var p = new Vector2(Ui.W, Ui.H) * Ui.Scale * .5f; Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p }); await Frames(2); }
        async Task<bool> March(Func<bool> until, int ticks, int speed = 3) { var m = App.I.Match; var w = m.W; m.Client.Paused = false; m.Client.Speed = speed; int t0 = w.Tick; RenderingServer.RenderLoopEnabled = false; await Until(() => until() || w.Tick >= t0 + ticks || w.Over, 80); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Speed = 1; m.Client.Paused = true; await Frames(3); return until(); }
        async Task Look(string name, float x, float y, float zoom, float yaw = CameraRig.Upright) { var m = App.I.Match; m.Rig.JumpTo(x, y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(8); await Until(() => Mathf.Abs(m.Rig.Distance - zoom) < .4f && (m.Rig.Focus - new Vector2(x, y)).Length() < .3f, 4); await Shot(name); }
        Rect Board => new Rect(Mathf.Min((Ui.W - 660) / 2, Ui.W - 340 - 660), 42, 660, 96);

        async Task RaidMenu(float cx)
        {
            await Gui(cx, 253); await Frames(3); await Gui(cx + 328, 195 + 30); await Frames(6); await Shot("200-menue"); Check(Options.Raid, "die Spielart „Überfälle“ ist gewählt");
            await Gui(cx - 430 + 355, 195 + 572 - 40); await Gui(cx - 406 + 155, 195 + 60 + 314 + 42 + 17); await Gui(cx - 406 + 155, 195 + 60 + 314 + 42 + 17); await Gui(cx - 406 + 355, 195 + 60 + 314 + 17); await Gui(cx - 406 + 355, 195 + 60 + 314 + 17); await Frames(4); await Shot("201-menue-ohne-ende"); Check(Options.Fury == 3 && Options.Waves == GameSetup.Endless, $"Stärke und Wellenzahl lassen sich einstellen ({Options.Fury}, {Options.Waves})");
            await Gui(cx + 328 - 155, 195 + 30); await Frames(4); Check(!Options.Raid, "und zurück zur freien Partie"); await Gui(cx + 328, 195 + 30); await Frames(4); await Shot("202-menue-zurueck"); await Gui(cx - 430 + 114, 195 + 572 - 40);
            await Gui(cx, 253 + 58); await Frames(4); await Gui(cx - 430 + 560 + 138, 195 + 75); Check(await Until(() => App.I.Hosting, 10), "Warteraum eröffnet"); await Frames(20); await Shot("203-warteraum-frei"); await Gui(cx - 430 + 200 + 232, 195 + 31); await Frames(20); await Shot("204-warteraum-ueberfall");
            await Tap(Key.Escape); await Frames(6); Hud.ShowTab(Hud.RaidTab);
        }

        async Task Onslaught()
        {
            await Garrison(Castle()); var m = App.I.Match; var w = m.W; Sky.Fixed = Sky.Noon; var lord = w.Lord; m.Client.Paused = true; await Frames(3); Check(m.Log.Exists(l => l.Item1.StartsWith("Haltet die Burg!")), "die Begrüßung nennt das Ziel: " + m.Log[^1].Item1); await Shot("210-beginn");
            App.Clean = true; await Look("211-burg", w.KeepX, w.KeepY - 1.5f, 30); await Look("212-hof", w.KeepX, w.KeepY - 5, 13); App.Clean = false;

            // Der Burgherr: Umschalt+H wählt ihn, ein Rahmen um andere nimmt ihn nicht mit, entlassen lässt er sich nicht
            m.Selection.Clear(); m.Rig.JumpTo(m.P.StartX, m.P.StartY); async Task Held(Key mod, Key k) { Input.ParseInputEvent(new InputEventKey { Keycode = mod, PhysicalKeycode = mod, Pressed = true }); await Frames(2); await Tap(k); Input.ParseInputEvent(new InputEventKey { Keycode = mod, PhysicalKeycode = mod, Pressed = false }); await Frames(2); }
            await Held(Key.Shift, Key.H); Check(m.Selection.Count == 1 && m.Selection[0] == lord, "Umschalt+H wählt den Burgherrn"); await Frames(4); await Shot("213-burgherr"); await Tap(Key.Delete); await Held(Key.Shift, Key.Delete); await March(() => false, 6); Check(!lord.Dead && w.Lord == lord, "Entf entlässt ihn nicht");
            async Task Box(Vector2 a, Vector2 b) { Input.ParseInputEvent(new InputEventMouseMotion { Position = a, GlobalPosition = a }); await Frames(1); Input.ParseInputEvent(new InputEventMouseButton { Position = a, ButtonIndex = MouseButton.Left, Pressed = true }); await Frames(2); Input.ParseInputEvent(new InputEventMouseMotion { Position = b, GlobalPosition = b }); await Frames(2); Input.ParseInputEvent(new InputEventMouseButton { Position = b, ButtonIndex = MouseButton.Left, Pressed = false }); await Frames(2); }
            var guard = w.AddUnit(Kind.Spearman, m.Me, lord.X + 1300, lord.Y); await March(() => false, 4); m.Rig.JumpTo(lord.X * Util.F, lord.Y * Util.F); m.Rig.Zoom(12); await Frames(6); var p = On(lord); await Box(p + new Vector2(-58, -75) * Ui.Scale, p + new Vector2(188, 50) * Ui.Scale); Check(m.Selection.Contains(guard) && !m.Selection.Contains(lord), "ein Rahmen um beide nimmt nur den Speerträger");
            var fort = w.Buildings.Find(b => b.Kind == Kind.Fortress); m.Selection.Clear(); m.Selection.Add(lord); m.Rig.JumpTo(w.KeepX, w.KeepY); m.Rig.Zoom(14); await Frames(6); await Click(On(fort, 1.5f), MouseButton.Right); Check(await March(() => lord.Inside == fort.Id, 400), "Rechtsklick schickt ihn in die Feste"); m.Selection.Clear(); m.Selection.Add(fort); await Frames(4); await Shot("214-in-der-feste");

            // Ansage, vorzeitig rufen, Horn, Pfeile auf der Karte
            await Gui(Board.xMax - 89, Board.y + 23); m.Client.Paused = false; Check(await Until(() => w.WaveAt - w.Tick <= 240, 5), "„Jetzt rufen“ holt die Welle heran"); await Until(() => m.Log.Exists(l => l.Item1.StartsWith("Die nächste Welle ist gerufen")), 3); m.Client.Paused = true; await Frames(3); await Shot("215-gerufen"); int silver = m.P.Stock[3];
            Check(await March(() => w.Wave == 1, 300), "sie rückt an"); await Frames(4); Check(m.Log.Exists(l => l.Item1.StartsWith("Welle 1 rückt an")), "Meldung: " + m.Log[^1].Item1); await Shot("216-welle-1"); await Tap(Key.Space); await Frames(6); var b0 = w.Bands[0]; var at = new Vector2(b0.Men.Average(u => u.X * Util.F), b0.Men.Average(u => u.Y * Util.F)); Check((m.Rig.Focus - at).Length() < 8, "die Leertaste springt zu ihnen"); await Shot("217-angreifer");
            await March(() => b0.Phase != Phase.March, 1500); m.Rig.JumpTo(w.KeepX, w.KeepY); await Gui(Board.x + 200, Board.y + 43 + 12); await Frames(6); Check((m.Rig.Focus - new Vector2(w.Camps[b0.Spot].X, w.Camps[b0.Spot].Y)).Length() < 8, "ein Klick auf die Zeile springt zum Sammelplatz"); await Shot("218-antreten");
            foreach (var u in b0.Men.ToArray()) w.Execute(new Command { Type = Cmd.Delete, Player = (byte)u.Owner, Ids = new[] { u.Id } }); Check(await March(() => w.Survived == 1, 60) && m.Log.Exists(l => l.Item1.StartsWith("Welle 1 ist abgewehrt")), "abgewehrt: " + m.Log[^1].Item1); await Shot("219-abgewehrt");
        }

        async Task GreatAssault()
        {
            await Garrison(Castle(2, 20, 2)); var m = App.I.Match; var w = m.W; Sky.Fixed = Sky.Noon; m.View.Vision.RevealAll = true; m.Client.Paused = true; for (int i = 0; i < 3; i++) { w.Players[i].Era = 4; foreach (var t in new[] { Tech.Era2, Tech.Era3, Tech.Era4, Tech.Arrows1, Tech.Arrows2, Tech.Armor1, Tech.Armor2, Tech.Blades1, Tech.Blades2 }) w.Players[i].Techs[(int)t] = true; }
            // Eine Besatzung auf allen vier Mauern, Verstärkung im Hof
            int lo = w.KeepX - w.KeepR, hi = w.KeepX + w.KeepR - 1, c = w.KeepX; for (int i = lo + 3; i < hi - 2; i += 2) for (int s = 0; s < 4; s++) { if (Math.Abs(i - c) < 3) continue; var (x, y) = s == 0 ? (i, lo) : s == 1 ? (hi, i) : s == 2 ? (i, hi) : (lo, i); var u = w.AddUnit(i % 3 == 0 ? Kind.Crossbow : Kind.Archer, (i + s) % 3, x * 1024 + 512, y * 1024 + 512); u.Up = true; }
            for (int i = 0; i < 24; i++) w.AddUnit(i % 2 == 0 ? Kind.Swordsman : Kind.Spearman, i % 3, (c - 6 + i % 12) * 1024 + 512, (lo + 6 + i / 12) * 1024 + 512); m.Selection.Clear(); Leap(w, 15, 55); await March(() => false, 20); await Shot("220-ansage"); int all = w.Threats.Sum(t => t.Count);
            Check(await March(() => w.Wave == 15, 1200), "der Großangriff rückt an"); await Frames(3); await Shot("221-anmarsch"); var host = w.Bands.Find(b => b.Ruse == Ruse.Host); Check(host != null && w.Get(host.Chief)?.Kind == Kind.Lord, $"unter einem Heerführer, {w.Bands.Sum(b => b.Men.Count)} Köpfe in {w.Bands.Count} Haufen (angesagt {all})");
            await March(() => host.Phase == Phase.Array && w.Tick - host.Since > 200 || host.Phase == Phase.Storm, 2600); var chief = w.Get(host.Chief); if (chief != null) { App.Clean = true; await Look("222-heerhaufen", chief.X * Util.F, chief.Y * Util.F, 13); await Look("223-heerfuehrer", chief.X * Util.F, chief.Y * Util.F, 5.5f, 20); App.Clean = false; m.Selection.Clear(); m.Selection.Add(chief); await Look("224-heerfuehrer-tafel", chief.X * Util.F, chief.Y * Util.F, 11); m.Selection.Clear(); }
            int seen = 0; var stops = new List<Vector2>(); for (int i = 0; i < 6 && !w.Over; i++)
            {
                await March(() => false, 260);
                // Gekämpft wird an mehreren Seiten: Dieselbe Meldung steht nicht zweimal untereinander, und die Leertaste geht reihum
                Check(Enumerable.Range(1, Math.Max(0, m.Log.Count - 1)).All(k => m.Log[k].Item1 != m.Log[k - 1].Item1), "keine Meldung steht zweimal hintereinander"); if (stops.Count < 2 && !w.Over) { stops.Clear(); for (int k = 0; k < 5; k++) { await Tap(Key.Space); await Frames(2); if (!stops.Exists(p => (p - m.Rig.Focus).Length() < 6)) stops.Add(m.Rig.Focus); } }
                var storm = w.Bands.Where(b => b.Phase == Phase.Storm && b.Men.Count > 3).OrderByDescending(b => b.Men.Count).FirstOrDefault(); if (storm == null) continue; seen++; float x = storm.Men.Average(u => u.X * Util.F), y = storm.Men.Average(u => u.Y * Util.F); var way = new Vector2(w.KeepX - x, w.KeepY - y).Normalized() * 3;
                App.Clean = i % 2 == 0; await Look($"225-sturm-{i}", x + way.X, y + way.Y, i % 2 == 0 ? 13 : 19); App.Clean = false;
            }
            Check(seen > 1, $"der Sturm ist zu sehen ({seen} Bilder); übrig: {w.Bands.Sum(b => b.Men.Count)} Angreifer, Burgherr {w.Lord?.Hp}"); GD.Print($"  Info: {w.Units.Count} Einheiten, {m.Log.Count} Meldungen: " + string.Join(" | ", m.Log.TakeLast(8).Select(l => l.Item1))); Check(stops.Count > 1, $"die Leertaste springt reihum zu den Kämpfen ({stops.Count} Stellen)");
        }

        /// <summary>
        /// Überfallpartie mit drei Programmen (Umgebungsvariable SPIELART=ueberfall): Die Welle kommt erst früher, wenn alle drei es wollen, der Gast bringt den gemeinsamen Burgherrn in Sicherheit, und seine Sturmglocke hören die anderen.
        /// </summary>
        async Task Allied(bool host, bool late)
        {
            var m = App.I.Match; var w = m.W; bool guest = !host && !late; var lord = w.Lord; List<Player> People() => w.Players.Where(p => p.Active && !p.Raider && !p.IsAi).ToList(); async Task Ring() { await Gui(Board.xMax - 89, Board.y + 23); }
            Check(w.Setup.Raid && lord != null && w.Players.Count(p => p.Active && !p.Raider) == GameSetup.MaxDefenders && w.Players.Where(p => p.Active && !p.Raider).All(p => p.Team == m.P.Team), "fünf Verteidiger halten zusammen eine Burg"); int due = w.WaveAt;
            if (guest) { await Ring(); Check(await Until(() => m.P.Eager, 5), "der Gast will die erste Welle gleich haben"); }
            else Check(await Until(() => w.Players.Any(p => p.Eager && p.Id != m.Me), 60), "zu sehen ist, dass der Gast schon rufen will");
            Check(await Until(() => People().Count == 3, 60), "alle drei sind da"); await Frames(20); if (!late) { Check(w.WaveAt == due && w.Wave == 0, "einer allein ruft sie noch nicht herbei"); await Shot("25-ruf-" + Part); }
            if (host) { Check(m.Log.Exists(l => l.Item1.EndsWith("will die nächste Welle rufen.")), "der Gastgeber bekommt es gesagt"); await Ring(); }
            if (late) { Check(await Until(() => People().Count(p => p.Eager) == 2 && w.WaveAt == due, 30), "zwei von dreien genügen nicht"); await Frames(20); await Ring(); }
            Check(await Until(() => w.WaveAt < due, 40), "alle drei wollen: Sie kommt früher"); Check(await Until(() => w.Wave == 1 && w.Bands.Count > 0, 30), $"Welle 1 rückt an, {w.Bands.Sum(b => b.Men.Count)} Köpfe"); await Frames(6); await Shot("25-welle-" + Part);

            // Den Burgherrn darf jeder führen, nicht nur der, dem er gehört
            var fort = w.Buildings.Find(b => b.Kind == Kind.Fortress); if (guest) { m.SeekLord(); await Frames(3); Check(m.Selection.Contains(lord) && lord.Owner != m.Me, "der Gast wählt den Burgherrn des Gastgebers"); m.Rig.JumpTo(w.KeepX, w.KeepY); m.Rig.Zoom(14); await Frames(10); await Click(On(fort, 1.5f), MouseButton.Right); }
            Check(await Until(() => lord.Inside == fort.Id, 40), "der Burgherr sitzt in der Feste");
            if (guest) { await Tap(Key.O); Check(await Until(() => m.P.Alarm, 5), "die Sturmglocke läutet"); await Until(() => w.Units.Exists(u => u.Owner == m.Me && u.Kind == Kind.Settler && u.Inside != 0), 20); await Shot("25-glocke-" + Part); await Tap(Key.O); Check(await Until(() => !m.P.Alarm, 5), "und gibt Entwarnung"); }
            else Check(await Until(() => m.Log.Exists(l => l.Item1.Contains("läutet die Sturmglocke")), 40), "die anderen hören die Sturmglocke des Gastes");
        }

        async Task Outcome()
        {
            // Sieg: Die letzte Welle fällt
            await Garrison(Castle(1, 10)); var m = App.I.Match; var w = m.W; Sky.Fixed = Sky.Noon; m.Client.Paused = true; w.Survived = 9; Leap(w, 10, 2); Check(await March(() => w.Wave == 10 && w.WaveAt == 0, 80), "die letzte Welle kommt"); await Frames(3); await Shot("230-letzte-welle"); await March(() => false, 200);
            // Aus einem gefallenen Belagerungsturm steigen seine Insassen aus, deshalb in mehreren Runden
            async Task Sweep() { for (int i = 0; i < 6 && w.Bands.Count > 0; i++) { foreach (var b in w.Bands) foreach (var u in b.Men.ToArray()) w.Execute(new Command { Type = Cmd.Delete, Player = (byte)u.Owner, Ids = new[] { u.Id } }); await March(() => w.Bands.Count == 0, 12); } }
            await Sweep(); Check(await March(() => w.Over, 60) && w.WonBy == Triumph.Held && w.WinnerTeam == m.P.Team, "alle abgewehrt: gewonnen"); await Until(() => m.Hud.ShowEnd, 6); await Frames(4); await Shot("231-gewonnen"); App.I.Leave(); await Frames(8);

            // Niederlage: Der Burgherr fällt, ohne Ende gespielt und mit neuem Bestwert
            Options.Beat(1, 3); await Garrison(Castle(1, GameSetup.Endless)); m = App.I.Match; w = m.W; m.Client.Paused = true; Leap(w, 7, 2); await March(() => w.Wave == 7, 80); await March(() => false, 100); await Sweep(); await March(() => w.Survived == 7, 60); Check(m.Record && Options.Best(1) == 7, $"neuer Bestwert: {Options.Best(1)}"); await Frames(3); await Shot("232-ohne-ende");
            Leap(w, 8, 2); await March(() => w.Wave == 8, 80); await March(() => false, 400); var lord = w.Lord; if (lord.Inside != 0) w.Execute(new Command { Type = Cmd.Unload, Player = (byte)m.Me, Ids = new[] { lord.Inside }, Target = lord.Id }); await March(() => lord.Inside == 0, 100); lord.Hp = 1; var foe = w.Bands[0].Men[0]; var killer = w.AddUnit(Kind.Swordsman, foe.Owner, lord.X + 900, lord.Y); w.Execute(new Command { Type = Cmd.Attack, Player = (byte)foe.Owner, Ids = new[] { killer.Id }, Target = lord.Id });
            Check(await March(() => w.Over, 600) && w.WonBy == Triumph.Slain && w.WinnerTeam == World.Foe, "der Burgherr fällt: verloren"); await Until(() => m.Hud.ShowEnd, 6); await Frames(4); await Shot("233-verloren");

            // Wiederholung: Zeitleiste mit den Wellen, die Angreifer haben keine eigene Sicht
            await Gui(Ui.W / 2 - 380 + 270 + 110, Ui.H / 2 + 270 - 40); Check(await Until(() => App.I.Match != null && App.I.Match.Watching, 60), "Wiederholung geöffnet"); m = App.I.Match; await Frames(10); await Shot("234-wiederholung"); int me = m.Me; await Tap(Key.Key6); await Tap(Key.Key8); Check(!m.P.Raider && m.Me == me, "die Ziffern wechseln nie zu den Angreifern");
        }

        async Task Conversion()
        {
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; int foe = m.Me == 1 ? 2 : 1; foreach (int p in new[] { m.Me, foe }) w.Players[p].Era = 3; w.Players[foe].IsAi = false; var (ox, oy) = Cleared(w, 26); const float F = 1024; m.Selection.Clear(); m.Log.Clear();
            Entity U(Kind k, float x, float y, int owner, int hp = 0) { var u = w.AddUnit(k, owner, (int)((ox + x) * F), (int)((oy + y) * F)); if (hp > 0) u.MaxHp = u.Hp = hp; return u; }
            var priests = new[] { U(Kind.Healer, 9, 10, m.Me, 900), U(Kind.Healer, 10.2f, 9.4f, m.Me, 900), U(Kind.Healer, 11.4f, 10, m.Me, 900) }; var knight = U(Kind.Swordsman, 14.5f, 11.5f, foe, 900); knight.NextAttack = 1 << 30; var ram = U(Kind.Ram, 9.5f, 14, foe); ram.NextAttack = 1 << 30; await March(() => false, 3);
            async Task View(float x, float y, float zoom) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = CameraRig.Upright; await Frames(6); }
            m.Selection.AddRange(priests); await View(11, 11, 12); await Shot("240-karte-bekehren"); await Tap(m.Hud.KeyOf("Be-\nkehren")); Check(m.AttackMode, "die Karte „Bekehren“ fragt nach dem Ziel"); await Frames(3); await Shot("241-wen"); await Tap(Key.Escape); Check(!m.AttackMode, "Esc bricht ab");
            await Click(On(ram, .5f), MouseButton.Right); Check(m.Log.Count > 0 && m.Log[^1].Item1.Contains("nicht bekehren"), "Geräte hören nicht zu: " + (m.Log.Count > 0 ? m.Log[^1].Item1 : "-"));
            await Click(On(knight), MouseButton.Right); m.Client.Paused = false; Check(await Until(() => w.SwayPercent(knight) > 45, 12), "Rechtsklick: Sie reden auf ihn ein"); m.Client.Paused = true; await Frames(3); await Shot("242-predigt"); App.Clean = true; await View(11.7f, 10.6f, 6); await Shot("243-predigt-nah"); App.Clean = false; await View(11, 11, 12);
            m.Client.Paused = false; Check(await Until(() => knight.Owner == m.Me, 12), "er wechselt die Seite"); await Frames(6); m.Client.Paused = true; await Frames(2); await Shot("244-bekehrt"); Check(m.Log.Exists(l => l.Item1.Contains("läuft zu dir über")), "Meldung: " + m.Log[^1].Item1); Check(priests.All(p => p.Devout > w.Tick), "danach sind alle drei in Andacht");
            var second = U(Kind.Archer, 15, 9, foe, 900); second.NextAttack = 1 << 30; await March(() => false, 3); await Click(On(second), MouseButton.Right); Check(m.Log[^1].Item1.Contains("Andacht"), "der Hinweis nennt die Wartezeit: " + m.Log[^1].Item1); await Frames(3); await Shot("245-andacht"); App.Clean = true; await View(10.5f, 10, 5.5f); await Shot("246-andacht-nah"); App.Clean = false;
            // Umgekehrt: Fremde Heilkundige holen sich unsere Leute
            var sly = U(Kind.Healer, 18, 14, foe, 900); var mine = U(Kind.Archer, 14, 14, m.Me, 900); mine.NextAttack = 1 << 30; w.Execute(new Command { Type = Cmd.Attack, Player = (byte)foe, Ids = new[] { sly.Id }, Target = mine.Id }); m.Selection.Clear(); m.Selection.Add(mine); await View(15, 13, 11); m.Client.Paused = false; Check(await Until(() => m.Log.Exists(l => l.Item1.StartsWith("Ein fremder Heilkundiger")), 8), "Warnung beim ersten Wort"); await Until(() => w.SwayPercent(mine) > 30, 8); m.Client.Paused = true; await Frames(3); await Shot("247-gegenseite");
            m.Client.Paused = false; Check(await Until(() => mine.Owner == foe, 20), "und einer geht verloren"); await Frames(4); m.Client.Paused = true; await Frames(2); Check(!m.Selection.Contains(mine) || m.Log.Exists(l => l.Item1.Contains("übergelaufen")), "Meldung: " + m.Log[^1].Item1); await Shot("248-verloren");
        }

        async Task Tocsin()
        {
            var m = App.I.Match; var w = m.W; Sky.Fixed = Sky.Noon; m.Client.Paused = true; var hall = w.Buildings.Find(b => b.Owner == m.Me && b.Kind == Kind.Hall); var folk = w.Units.FindAll(u => u.Owner == m.Me && u.Kind == Kind.Settler); var tree = w.Nodes.Where(n => n.Kind == Kind.Tree).OrderBy(n => FMath.Dist(n.X, n.Y, hall.X, hall.Y)).First();
            for (int i = 0; i < 12; i++) folk.Add(w.AddUnit(Kind.Settler, m.Me, hall.X + (i % 6 - 3) * 1024, hall.Y + (3 + i / 6) * 1024)); await March(() => false, 3); w.Execute(new Command { Type = Cmd.Gather, Player = (byte)m.Me, Ids = folk.Select(u => u.Id).ToArray(), Target = tree.Id }); await March(() => folk.Count(f => f.Working) > 5, 500);
            m.Rig.JumpTo((hall.X + tree.X) * .5f * Util.F, (hall.Y + tree.Y) * .5f * Util.F); m.Rig.Zoom(17); await Frames(6); await Shot("250-bei-der-arbeit"); await Gui(Ui.W - 23, 56); m.Client.Paused = false; Check(await Until(() => m.P.Alarm, 4), "ein Klick auf die Glocke läutet Sturm"); await Until(() => false, 1.2f); m.Client.Paused = true; await Frames(2); await Shot("251-flucht"); Check(m.Log.Exists(l => l.Item1.StartsWith("Die Sturmglocke läutet")), "Meldung: " + m.Log[^1].Item1);
            Check(await March(() => hall.Crew.Count == hall.Def.Crew, 900), $"die Halle ist voll: {hall.Crew.Count} von {hall.Def.Crew}"); m.Rig.JumpTo(hall.X * Util.F, hall.Y * Util.F); m.Rig.Zoom(13); await Frames(6); await Shot("252-in-deckung"); m.Selection.Clear(); m.Selection.Add(hall); await Frames(4); await Shot("253-halle-tafel"); int safe = hall.Crew.Count;
            await Tap(Key.O); m.Client.Paused = false; Check(await Until(() => !m.P.Alarm, 4), "Taste O gibt Entwarnung"); await Until(() => hall.Crew.Count < safe - 3, 6); m.Client.Paused = true; await Frames(2); await Shot("254-entwarnung"); Check(await March(() => folk.Count(f => f.Order == Order.Gather || f.Order == Order.Return) >= folk.Count - 1, 600), "alle gehen wieder ans Holz: " + folk.Count(f => f.Order == Order.Gather || f.Order == Order.Return) + " von " + folk.Count);
            await Tap(Key.F1); Hud.ShowTab(4); await Frames(4); await Shot("255-hilfe-wachen"); Hud.ShowTab(Hud.RaidTab); await Frames(4); await Shot("256-hilfe-ueberfaelle"); Hud.ShowTab(0); await Frames(4); await Shot("257-hilfe-steuerung"); Hud.ShowTab(1); await Frames(4); await Shot("258-hilfe-regeln"); Hud.ShowTab(8); await Frames(4); await Shot("259-hilfe-wunder"); Hud.ShowTab(0); await Tap(Key.F1);
        }
    }
}
