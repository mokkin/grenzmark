using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probeläufe „formation“: Aufstellungen, Ausrichten mit gezogener Maus; „kette“: Befehle mit Umschalt, Patrouille; „hilfe“: Rohstoffe an Verbündete.</summary>
    sealed partial class SelfTest
    {
        async Task Shifted(bool down) { Input.ParseInputEvent(new InputEventKey { Keycode = Key.Shift, PhysicalKeycode = Key.Shift, Pressed = down, ShiftPressed = down }); await Frames(2); }
        /// <summary>Eine Partie mit zwei Verbündeten und einem Gegner.</summary>
        async Task Allies()
        {
            var s = new GameSetup { Seed = 5, Map = MapType.Heide, PointLimit = 0 }; for (int i = 0; i < GameSetup.MaxPlayers; i++) s.Slots[i] = new Slot { Type = SlotType.Closed, Team = (byte)i }; s.Slots[0] = new Slot { Type = SlotType.Human }; for (int i = 1; i < 4; i++) s.Slots[i] = new Slot { Type = SlotType.Ai, Name = "Computer " + (i + 1), Team = (byte)(i < 3 ? 0 : 1), Faction = (Faction)i };
            App.I.StartSolo(s); Check(await Until(() => App.I.Match != null, 20), "Partie mit zwei Verbündeten gestartet"); await Frames(10);
        }
        async Task Drilling()
        {
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; int foe = m.Me == 1 ? 2 : 1; foreach (int p in new[] { m.Me, foe }) w.Players[p].Era = 3; var (ox, oy) = Cleared(w, 34); const float F = 1024;
            Entity B(Kind k, int x, int y, int owner) { var b = w.CanPlace(owner, k, ox + x, oy + y) ? w.AddBuilding(k, owner, ox + x, oy + y, true) : null; if (b == null) GD.Print($"  Info: {k} passt nicht auf {x}|{y}"); return b; }
            Entity U(Kind k, float x, float y, int owner, int hp = 0) { var u = w.AddUnit(k, owner, (int)((ox + x) * F), (int)((oy + y) * F)); if (hp > 0) u.MaxHp = u.Hp = hp; if (k == Kind.Healer && owner != m.Me) u.Devout = int.MaxValue; return u; }
            async Task View(float x, float y, float zoom, float yaw = CameraRig.Upright) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(6); }
            async Task Look(string name, float x, float y, float zoom, float yaw = CameraRig.Upright) { await View(x, y, zoom, yaw); await Frames(2); await Shot(name); }
            async Task<bool> Run(Func<bool> until, int ticks) { m.Client.Paused = false; m.Client.Speed = 3; int t0 = w.Tick; RenderingServer.RenderLoopEnabled = false; await Until(() => until() || w.Tick >= t0 + ticks, 60); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Speed = 1; m.Client.Paused = true; await Frames(2); return until(); }
            Vector2 Px(float x, float y) { m.Rig.Project(Util.At(ox + x, m.View.Land.Height(ox + x, oy + y), oy + y), out var p); return p; }
            async Task Move(Vector2 p) { Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p }); await Frames(3); }
            async Task Press(Vector2 p, bool down, MouseButton b) { Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = down }); await Frames(3); }
            void Pick(IEnumerable<Entity> l) { m.Selection.Clear(); m.Selection.AddRange(l); }
            Entity[] Row(Kind k, int n, float x, float y, int owner) => Enumerable.Range(0, n).Select(i => U(k, x + i % 6 * .9f, y + i / 6 * .9f, owner)).ToArray();
            bool Still(IEnumerable<Entity> l) => l.All(e => e.Order == Order.Idle && !e.Moving && e.Plan == null);
            float Off(IEnumerable<Entity> l, float x, float y) => l.Average(e => new Vector2(e.X / F - ox - x, e.Y / F - oy - y).Length()); Vector2 Mid(IReadOnlyCollection<Entity> l) => new Vector2(l.Average(e => e.X / F) - ox, l.Average(e => e.Y / F) - oy);
            // Ohne fremde Späher und mit Gegnern, die stillhalten: Je nach Karte liegt eine Siedlung nebenan, deren Reiter sonst dazwischenfahren
            if (Part != "hilfe") foreach (var q in w.Players) q.IsAi = false;
            foreach (var e in w.Units) if (e.Owner != m.Me && e.Kind != Kind.Settler) e.Hp = 0; foreach (var q in w.Players) if (q.Id != m.Me && q.Active) w.Execute(new Command { Type = Cmd.Delete, Player = (byte)q.Id, Ids = w.Units.Where(e => e.Owner == q.Id && e.Kind != Kind.Settler).Select(e => e.Id).ToArray() });
            string Busy(IEnumerable<Entity> l) => string.Join(" ", l.Where(e => e.Order != Order.Idle || e.Moving || e.Plan != null).Take(4).Select(e => $"{e.Kind} {e.Order} {e.X / F - ox:0.0}|{e.Y / F - oy:0.0}")); m.Log.Clear();

            if (Part == "formation")
            {
                var men = Row(Kind.Swordsman, 10, 5, 6, m.Me).Concat(Row(Kind.Archer, 8, 5, 8.2f, m.Me)).Concat(Row(Kind.Rider, 6, 5, 10.4f, m.Me)).ToArray(); await Run(() => false, 3); Pick(men); await View(8, 8, 13); await Shot("200-ungeordnet");
                await Tap(Key.X); Check(await Run(() => men.All(e => e.Ranks == Ranks.Line), 20), "Taste X: Linie"); Check(await Run(() => Still(men), 300), "die Truppe tritt an " + Busy(men)); await Frames(20); await Shot("201-linie");
                foreach (var (key, form, name) in new[] { (Key.C, Ranks.Box, "202-karree"), (Key.V, Ranks.Wedge, "203-keil"), (Key.B, Ranks.Loose, "204-locker") }) { await Tap(key); Check(await Run(() => men.All(e => e.Ranks == form) && Still(men), 400), $"Taste {key}: {form} {Busy(men)}"); m.Client.Paused = false; await Frames(20); m.Client.Paused = true; await Shot(name); }
                await Tap(Key.X); await Run(() => men.All(e => e.Ranks == Ranks.Line) && Still(men), 400);
                // Ausrichten: rechte Taste auf dem Ziel halten, nach Osten ziehen
                await View(16, 12, 24, 0); await Move(Px(22, 14)); await Press(Px(22, 14), true, MouseButton.Right); Check(!m.Aligning, "erst der Zug richtet aus"); await Move(Px(24, 14)); await Move(Px(26.5f, 14)); await Frames(10); Check(m.Aligning && m.View.Parade.Count == men.Length, $"die Vorschau zeigt {m.View.Parade?.Count} Plätze"); await Shot("205-ausrichten");
                var plan = m.View.Parade.ToDictionary(b => b.Who.Id, b => new Vector2(b.X, b.Y) / F); await Press(Px(26.5f, 14), false, MouseButton.Right); Check(!m.Aligning && await Run(() => men.All(e => e.Order == Order.Move), 20), "Loslassen schickt sie los"); await Run(() => false, 110); m.Client.Paused = false; await Frames(10); m.Client.Paused = true; await Look("206-marsch", Mid(men).X, Mid(men).Y, 13, 0);
                Check(await Run(() => Still(men), 900), "sie kommen an"); Check(men.All(e => Math.Abs(FMath.Turn(e.Front, 0)) < 12), "und schauen nach Osten"); float miss = men.Average(e => (new Vector2(e.X, e.Y) / F - plan[e.Id]).Length()), far = men.Min(e => plan.Values.Min(q => (new Vector2(e.X, e.Y) / F - q).Length())); Check(men.All(e => plan.Values.Min(q => (new Vector2(e.X, e.Y) / F - q).Length()) < .6f), $"auf den Plätzen der Vorschau (im Mittel {miss:0.00} Felder vom eigenen)"); m.Client.Paused = false; await Frames(40); m.Client.Paused = true; await Look("207-angetreten", 22, 14, 12, 0);
                // Ohne Zug: ein gewöhnlicher Marsch
                await View(16, 14, 24, 0); await Click(Px(10, 20), MouseButton.Right); Check(await Run(() => men.All(e => e.Order == Order.Move), 20), "ein bloßer Rechtsklick marschiert wie gewohnt"); await Run(() => Still(men), 1200); Check(Off(men, 10, 20) < 5.5f, $"zum Ziel ({Off(men, 10, 20):0.0})");
                // Angriffsmarsch mit gezogener linker Taste, Abbruch mit Esc
                await Tap(Key.Q); Check(m.AttackMode, "Taste Q: Angriffsmarsch"); await Move(Px(20, 22)); await Press(Px(20, 22), true, MouseButton.Left); await Move(Px(20, 25)); await Move(Px(20, 26)); Check(m.Aligning && m.View.ParadeHostile, "auch der Angriffsmarsch lässt sich ausrichten"); await Shot("208-angriff-ausrichten"); await Press(Px(20, 26), false, MouseButton.Left); Check(!m.AttackMode && await Run(() => men.All(e => e.Order == Order.AttackMove), 20), "und beginnt beim Loslassen"); await Run(() => Still(men), 1200); Check(men.All(e => Math.Abs(FMath.Turn(e.Front, 256)) < 12), "am Ziel nach Norden gewandt");
                await Move(Px(12, 14)); await Press(Px(12, 14), true, MouseButton.Right); await Move(Px(15, 14)); await Move(Px(16, 14)); await Tap(Key.Escape); await Press(Px(16, 14), false, MouseButton.Right); Check(!m.Hud.Modal && Still(men) && m.View.Parade == null, "Esc bricht das Ausrichten ab"); await Tap(Key.Y); Check(await Run(() => men.All(e => e.Ranks == Ranks.None), 20), "Taste Y: ohne Formation");
                return;
            }
            if (Part == "kette")
            {
                var men = Row(Kind.Spearman, 6, 6, 6, m.Me).Concat(Row(Kind.Archer, 6, 6, 7.2f, m.Me)).ToArray(); await Run(() => false, 3); Pick(men); await View(16, 14, 25, 0);
                await Click(Px(24, 11), MouseButton.Right); await Shifted(true); await Click(Px(26, 18), MouseButton.Right); await Click(Px(12, 20), MouseButton.Right); Check(await Run(() => men.All(e => e.Plan != null && e.Plan.Count == 2), 20), "mit Umschalt stehen zwei weitere Punkte an"); await Shot("210-wegpunkte"); await Shifted(false); await Frames(3); Check(m.View.Stops.Count == 3 && m.View.Legs.Count == 3, $"drei Stationen, drei Strecken ({m.View.Stops.Count}, {m.View.Legs.Count})");
                await Run(() => men.All(e => e.Plan == null || e.Plan.Count < 2), 900); await Frames(3); await Shot("211-unterwegs"); Check(await Run(() => Still(men), 2000) && Off(men, 12, 20) < 3, "am Ende stehen sie am letzten Punkt");
                // Patrouille mit drei Punkten
                await Tap(Key.J); Check(m.PatrolMode, "Taste J: Patrouille"); await Shifted(true); await Move(Px(24, 20)); await Shot("212-patrouille-waehlen"); await Click(Px(24, 20)); Check(m.PatrolMode, "mit Umschalt geht die Wahl weiter"); await Click(Px(24, 11)); await Shifted(false); await Frames(3); Check(!m.PatrolMode, "loslassen beendet sie"); Check(await Run(() => men.All(World.Patrols) && men[0].Plan.Count == 3, 60), "alle gehen ihre Runde: zwei Punkte und der Ausgangspunkt"); await Run(() => false, 160); await Shot("213-patrouille");
                await View(16, 14, 40, CameraRig.Upright); await Shot("214-patrouille-fern"); await View(16, 14, 25, 0); await Tap(Key.E); Check(await Run(() => Still(men), 40), "Halt beendet die Patrouille");
                // Angreifen der Reihe nach, dann Stellung halten
                var a = U(Kind.Healer, 20, 10, foe, 60); var b = U(Kind.Healer, 26, 14, foe, 60); foreach (var e in new[] { a, b }) w.Execute(new Command { Type = Cmd.Hold, Player = (byte)foe, Ids = new[] { e.Id }, Arg = 1 }); await Run(() => false, 3); await Click(On(b), MouseButton.Right); await Shifted(true); await Click(On(a), MouseButton.Right); await Click(Px(14, 12), MouseButton.Right); await Tap(Key.F); await Run(() => false, 12); await Shot("215-ziele"); await Shifted(false); Check(await Run(() => b.Dead, 1500) && !a.Dead, "erst das eine Ziel"); Check(await Run(() => a.Dead, 1500), "dann das andere"); Check(await Run(() => men.All(e => e.Order == Order.Idle && e.Watch == Watch.Hold), 1500) && Off(men, 14, 12) < 3, "zuletzt halten sie am Sammelplatz die Stellung " + Busy(men));
                // Siedler: bauen, dann Holz holen
                var man = U(Kind.Settler, 6, 24, m.Me); w.Players[m.Me].Stock[0] = w.Players[m.Me].Stock[1] = w.Players[m.Me].Stock[2] = 2000; await Run(() => false, 3); Pick(new[] { man }); await View(12, 24, 18, 0); await Tap(Key.Q); await Shifted(true); await Click(Px(9.5f, 24.5f)); await Click(Px(13.5f, 24.5f)); await Click(Px(17.5f, 24.5f)); await Shifted(false); await Tap(Key.Escape); Check(await Run(() => man.Order == Order.Build && man.Plan != null && man.Plan.Count == 2, 20), "drei Hütten hintereinander"); await Frames(3); await Shot("216-baufolge"); return;
            }
            // ---------------------------------------------------------------- Hilfe für Verbündete
            var ally = w.Players.First(q => q.Active && q.Id != m.Me && q.Team == m.P.Team); var market = B(Kind.Market, 10, 10, m.Me); for (int i = 0; i < 4; i++) { m.P.Stock[i] = 700; ally.Stock[i] = i == 3 ? 40 : 300; } await Run(() => false, 3); Pick(new[] { market }); await View(11, 11, 16); await Tap(Key.B); Check(m.Hud.ShowAid, "Handelsplatz, Taste B: Hilfe schicken"); await Frames(3); await Shot("220-hilfe"); int n = w.Players.Count(q => q.Active && q.Id != m.Me && q.Team == m.P.Team); float top = Ui.H - 178 - 10 - (80 + 52 * n), left = (Ui.W - 640) / 2 + 18 + 152;
            int had = m.P.Stock[1], got = ally.Stock[1]; await Gui(left + 113 + 54, top + 72 + 4 + 13); Check(await Run(() => ally.Stock[1] != got, 20) && m.P.Stock[1] == had - 100 && ally.Stock[1] == got + 80, $"100 Holz gehen hinaus, 80 kommen an ({had}>{m.P.Stock[1]}, {got}>{ally.Stock[1]})"); await Shifted(true); await Frames(2); await Shot("221-hilfe-500"); await Gui(left + 3 * 113 + 54, top + 72 + 4 + 13); await Shifted(false); Check(await Run(() => m.P.Stock[3] == 200, 20), "mit Umschalt 500 Silber"); await Tap(Key.Escape); Check(!m.Hud.ShowAid && !m.Hud.Modal, "Esc schließt das Fenster"); w.Execute(new Command { Type = Cmd.Tribute, Player = (byte)ally.Id, Target = m.Me, Arg = 1, X = 100 }); await Frames(3);
            // ---------------------------------------------------------------- Zu Gast im Turm eines Verbündeten
            var post = B(Kind.Tower, 6, 17, ally.Id); B(Kind.Wall, 7, 17, ally.Id); B(Kind.Wall, 8, 17, ally.Id); var guest = U(Kind.Archer, 6.5f, 15.5f, m.Me); await Run(() => false, 3); m.Client.Issue(new Command { Type = Cmd.Board, Ids = new[] { guest.Id }, Target = post.Id }); Check(await Run(() => guest.Inside == post.Id, 900), "eigener Schütze im Turm des Verbündeten");
            Pick(new[] { post }); await View(7, 17, 10); await Frames(3); await Shot("222-gast"); await Tap(m.Hud.KeyOf("Auf die\nMauer")); Check(await Run(() => guest.Inside == 0 && guest.Up, 300), $"„Auf die Mauer“ gilt auch für Gäste ({guest.Order}, oben: {guest.Up})"); await Frames(3); await Shot("223-gast-oben");
        }
    }
}
