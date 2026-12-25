using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probeläufe „reliquien“, „handel“ und „wunder“: Bedienung, Bild und Ausgang der Partie.</summary>
    sealed partial class SelfTest
    {
        async Task GloryScene()
        {
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; int foe = m.Me == 1 ? 2 : 1, ally = m.Me == 3 ? 4 : 3; foreach (int p in new[] { m.Me, foe, ally }) { w.Players[p].Era = 4; for (int i = 0; i < 4; i++) w.Players[p].Stock[i] = 5000; }
            var (ox, oy) = Cleared(w, 30); const float F = 1024; m.Rig.Yaw = CameraRig.Upright;
            Entity B(Kind k, int x, int y, int owner, int side = 0) { var b = w.CanPlace(owner, k, ox + x, oy + y) ? w.AddBuilding(k, owner, ox + x, oy + y, true, side) : null; if (b == null) GD.Print($"  Info: {k} passt nicht auf {x}|{y}"); return b; }
            Entity U(Kind k, float x, float y, int owner) => w.AddUnit(k, owner, (int)((ox + x) * F), (int)((oy + y) * F));
            async Task View(float x, float y, float zoom, float yaw = CameraRig.Upright) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(8); }
            async Task Look(string name, float x, float y, float zoom, float yaw = CameraRig.Upright) { await View(x, y, zoom, yaw); await Shot(name); }
            async Task<bool> Run(Func<bool> until, int ticks) { m.Client.Paused = false; m.Client.Speed = 3; int t0 = w.Tick; RenderingServer.RenderLoopEnabled = false; await Until(() => until() || w.Tick >= t0 + ticks, 80); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Speed = 1; m.Client.Paused = true; await Frames(2); return until(); }
            async Task<bool> Soon(Func<bool> until) { m.Client.Paused = false; bool ok = await Until(until, 6); m.Client.Paused = true; await Frames(2); return ok; }
            async Task Play(float seconds) { m.Client.Paused = false; await Until(() => false, seconds); m.Client.Paused = true; }
            Vector2 Px(float x, float y) { m.Rig.Project(Util.At(ox + x, m.View.Land.Height(ox + x, oy + y), oy + y), out var p); return p; }
            async Task Move(Vector2 p) { Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p }); await Frames(3); }
            void Pick(params Entity[] l) { m.Selection.Clear(); m.Selection.AddRange(l); }
            bool Said(string s) => m.Log.Exists(l => l.Item1.Contains(s)); foreach (var u in w.Units) if (u.Owner != m.Me) u.NextAttack = 1 << 30;

            if (Part == "reliquien")
            {
                // Schreine aufs Feld holen: einer frei, einer im Wald der Gegner
                var one = w.Relics[0]; void Set(Entity r, int x, int y) { r.Inside = 0; r.TX = ox + x; r.TY = oy + y; r.X = r.PX = (ox + x) * 1024 + 512; r.Y = r.PY = (oy + y) * 1024 + 512; } Set(one, 9, 9); int all = w.Relics.Count; GD.Print($"  Info: {all} Reliquien auf der Karte");
                var abbey = B(Kind.Abbey, 16, 10, m.Me, 3); var monk = U(Kind.Healer, 5, 8, m.Me); var guard = Enumerable.Range(0, 3).Select(i => U(Kind.Spearman, 4 + i, 6.5f, m.Me)).ToArray(); var man = U(Kind.Settler, 6, 11, m.Me); await Run(() => false, 6); m.Log.Clear();
                await Look("200-schrein", 9.5f, 9.5f, 6); await Look("201-schrein-fern", 11, 9, 17); Sky.Fixed = .8f; await Frames(6); await Look("202-schrein-nacht", 9.5f, 9.5f, 9); Sky.Fixed = Sky.Noon; await View(10, 9, 15);
                await Click(On(one, .5f)); Check(m.Selection.Count == 1 && m.Selection[0] == one, "Klick wählt die Reliquie"); await Frames(3); await Shot("203-schrein-tafel");
                Pick(man); await Click(On(one, .5f), MouseButton.Right); Check(Said("nur Heilkundige"), "Siedler: Hinweis auf Heilkundige");
                m.Selection.Clear(); m.Selection.Add(monk); m.Selection.AddRange(guard); await Click(On(one, .5f), MouseButton.Right); Check(await Soon(() => monk.Order == Order.Fetch && guard.All(g => g.Order == Order.Move)), "Rechtsklick: Heilkundige holt sie, die Wache geht mit");
                Check(await Run(() => monk.Relic == one.Id, 600), "sie nimmt die Reliquie auf"); await Play(1.6f); m.Selection.Clear(); await Look("204-traegerin", monk.X / F - ox, monk.Y / F - oy, 5.5f, 40); Pick(monk); await Look("205-traegerin-tafel", monk.X / F - ox, monk.Y / F - oy, 12); Check(monk.Order == Order.Enshrine && monk.Target == abbey.Id, "und geht von selbst zum Kloster");
                // Ablegen und wieder holen
                await Tap(m.Hud.KeyOf("Ab-\nlegen")); Check(await Soon(() => monk.Relic == 0 && one.Inside == 0), "„Ablegen“ stellt sie auf den Boden"); await Frames(4); await Shot("206-abgelegt"); await Click(On(one, .5f), MouseButton.Right); Check(await Run(() => monk.Relic == one.Id, 300), "wieder aufgenommen");
                int before = w.Players[m.Me].Stock[3]; Check(await Run(() => w.RelicsIn(abbey) == 1, 900), "die Reliquie ruht im Kloster"); int had = w.Players[m.Me].Stock[3]; await Run(() => false, 1200); int came = w.Players[m.Me].Stock[3] - had; Check(came >= World.RelicSilver, $"{came} Silber in der Minute danach (davon {World.RelicSilver} Spenden)");
                Pick(abbey); await Look("207-kloster", 17, 10, 12); m.Selection.Clear(); await Look("208-kloster-nah", 17.5f, 11.5f, 8, 30);
                Pick(abbey); await Frames(3); await Tap(m.Hud.KeyOf("Heraus-\ngeben")); Check(await Soon(() => w.RelicsIn(abbey) == 0 && one.Inside == 0), "„Herausgeben“ stellt sie vor die Tür"); await Look("209-herausgegeben", 17, 9, 9);
                // Alle in einer Hand: Frist, Bruch, neue Frist, Sieg
                foreach (var r in w.Relics) r.Inside = abbey.Id; m.Log.Clear(); Check(await Run(() => w.RelicTeam == m.P.Team, 60) && Said("alle Reliquien"), "alle Reliquien gehütet: Die Frist läuft"); await Run(() => false, 800); await Look("210-frist", 17, 10, 14);
                var last = w.Relics[all - 1]; Set(last, 22, 12); Check(await Run(() => w.RelicTeam < 0, 60) && Said("gebrochen"), "eine fehlt: Die Frist ist gebrochen"); last.Inside = abbey.Id; await Run(() => w.RelicTeam >= 0, 60); w.RelicTerm = w.Tick + 300; await Run(() => w.RelicTerm - w.Tick < 90, 300); await Look("211-gleich", 17, 10, 14);
                Check(await Run(() => w.Over, 200) && w.WonBy == Triumph.Relics && w.WinnerTeam == m.P.Team, "Sieg durch Reliquien"); await Until(() => m.Hud.ShowEnd, 5); await Frames(6); await Shot("212-sieg"); return;
            }
            if (Part == "handel")
            {
                // Eigener Handelsplatz im Westen, der eines Verbündeten im Osten, ein zweiter eigener im Norden
                w.Players[ally].Team = w.Players[m.Me].Team; var home = B(Kind.Market, 2, 5, m.Me, 1); var far = B(Kind.Market, 24, 9, ally, 3); var second = B(Kind.Market, 8, 23, m.Me); await Run(() => false, 6); m.Log.Clear();
                await View(4, 6, 14); Pick(home); await Frames(4); await Shot("220-handelsplatz"); await Tap(Key.Q); int n = w.Units.Count(u => u.Owner == m.Me && u.Kind == Kind.TradeCart); Entity cart = null; Check(await Run(() => (cart = w.Units.Find(u => u.Owner == m.Me && u.Kind == Kind.TradeCart)) != null, 900) && n == 0, "Taste Q baut einen Handelskarren");
                await Play(.5f); Check(cart != null && cart.Order == Order.Haul && cart.Partner == far.Id, "er fährt von selbst zum Verbündeten"); int gain = w.TradeGain(home, far), own = w.TradeGain(home, second); GD.Print($"  Info: Fahrt zum Verbündeten {gain}, zum eigenen {own} Silber"); await Play(2.5f); m.Selection.Clear();
                await Look("221-karren", cart.X / F - ox, cart.Y / F - oy, 5.5f, 60); await Look("222-karren-seite", cart.X / F - ox, cart.Y / F - oy, 5.5f, 0); Pick(cart); await Look("223-strecke", 14, 9, 24); await View(cart.X / F - ox, cart.Y / F - oy, 11); await Shot("224-karren-tafel");
                Check(await Run(() => cart.CarryAmount > 0, 2400) && cart.CarryAmount == gain, $"lädt beim Verbündeten {cart.CarryAmount} Silber"); m.Selection.Clear(); int had = w.Players[m.Me].Stock[3], floats = 0; void Paid() { if (cart.CarryAmount == 0) floats++; } m.Client.Ticked += Paid; await View(4.5f, 6.5f, 11); m.Client.Speed = 1;
                await Run(() => Math.Abs(cart.X / F - ox - 6) < 2.2f, 2400); m.Client.Paused = false; Check(await Until(() => cart.CarryAmount == 0, 15), "bringt es heim"); await Frames(6); m.Client.Paused = true; await Shot("225-einnahme"); m.Client.Ticked -= Paid; Check(w.Players[m.Me].Stock[3] >= had + gain, $"Silber im Lager: {had} → {w.Players[m.Me].Stock[3]}");
                // Andere Strecke mit Rechtsklick, danach Überfall
                Pick(cart); await View(9.5f, 23, 14); await Click(On(second, .8f), MouseButton.Right); Check(await Soon(() => cart.Partner == second.Id && cart.Home == home.Id), "Rechtsklick auf den zweiten eigenen legt die Strecke um"); await Look("226-eigene-strecke", 8, 14, 24);
                var carts = Enumerable.Range(0, 4).Select(i => U(Kind.TradeCart, 10 + i * 2.6f, 12, m.Me)).ToArray(); m.Selection.Clear(); m.Selection.AddRange(carts); await View(24, 10, 16); await Click(On(far, .8f), MouseButton.Right); Check(await Soon(() => carts.All(c => c.Order == Order.Haul && c.Partner == far.Id)), "vier Karren auf einmal losgeschickt"); await Play(3); m.Selection.Clear(); await Look("227-kolonne", 17, 11, 13, 20);
                Check(await Run(() => carts.All(c => c.CarryAmount > 0), 2400), "alle vier laden"); var robber = U(Kind.Rider, carts[0].X / F - ox + 1.5f, carts[0].Y / F - oy, foe); w.Players[foe].Stock[3] = 0; carts[0].Hp = 1; w.Execute(new Command { Type = Cmd.Attack, Player = (byte)foe, Ids = new[] { robber.Id }, Target = carts[0].Id });
                Check(await Run(() => carts[0].Dead, 600), "ein Reiter überfällt einen Karren"); int loot = w.Players[foe].Stock[3]; Check(loot >= gain, $"und erbeutet die Ladung ({loot})"); await Play(1.2f); await Look("228-ueberfall", carts[0].X / F - ox, carts[0].Y / F - oy, 8);
                m.Selection.Clear(); foreach (var u in w.Units) if (u.Owner == m.Me && (u.Def.Tags & Tag.Worker) != 0) w.Execute(new Command { Type = Cmd.Stop, Player = (byte)m.Me, Ids = new[] { u.Id } }); await Frames(2); int idle = m.IdleCount; await Tap(Key.Tab); Check(idle > 0 && m.Selection.Count == 1, $"Tab findet Untätige, auch Karren ({idle})"); return;
            }
            // ---------------------------------------------------------------- Wunder
            var hands = Enumerable.Range(0, 10).Select(i => U(Kind.Settler, 5 + i % 5, 5 + i / 5, m.Me)).ToArray(); await Run(() => false, 6); m.Log.Clear(); m.Selection.Clear(); m.Selection.AddRange(hands); await View(12, 10, 20); await Frames(4); await Shot("230-baumenue"); await Tap(Key.B); await Frames(4); await Tap(Key.B); await Frames(4); await Tap(Key.B); await Frames(2); m.BeginPlace(Kind.Wonder); await Move(Px(13, 13)); await Frames(6); await Shot("231-bauplatz"); await Click(Px(13, 13));
            Entity site = null; Check(await Soon(() => (site = w.WonderOf(m.Me)) != null) && Said("Wunder"), "Wunder begonnen, alle erfahren davon"); if (site == null) return; float sx = site.X / F - ox, sy = site.Y / F - oy; Check(await Run(() => site.Progress > 0, 900), "zehn Siedler bauen");
            m.Log.Clear(); m.BeginPlace(Kind.Wonder); await Move(Px(24, 24)); await Click(Px(24, 24)); await Play(.4f); Check(w.Buildings.Count(b => b.Kind == Kind.Wonder && b.Owner == m.Me) == 1, "ein zweites zugleich gibt es nicht"); await Tap(Key.Escape); m.Selection.Clear(); await Move(App.Size / 2);
            int total = site.Def.BuildTicks; foreach (int part in new[] { 8, 35, 70 }) { site.Progress = total * part / 100; site.Hp = Math.Max(1, site.MaxHp * part / 100); await Run(() => false, 30); await Look("232-bau-" + part, sx, sy, 13, 25); }
            Pick(site); await View(sx, sy, 16); await Shot("233-bau-tafel"); site.Progress = total - 40; Check(await Run(() => site.Built, 200) && site.Term > w.Tick, "vollendet, die Frist läuft"); await Play(1.5f); await Look("234-vollendet", sx, sy, 14, 25); m.Selection.Clear(); await Look("235-wunder", sx, sy, 10, 30); await Look("236-wunder-fern", sx, sy, 24); Sky.Fixed = .8f; await Look("237-wunder-nacht", sx, sy, 13, 30); Sky.Fixed = Sky.Noon;
            // Der Gegner vollendet seins, verliert es wieder
            var other = B(Kind.Wonder, 22, 3, foe); other.Built = false; other.Progress = total - 30; var help = U(Kind.Settler, 21, 5, foe); w.Execute(new Command { Type = Cmd.Assist, Player = (byte)foe, Ids = new[] { help.Id }, Target = other.Id }); m.Log.Clear(); Check(await Run(() => other.Built, 400) && Said("vollendet"), "auch der Gegner vollendet eins"); await Look("238-zwei-fristen", 17, 9, 22);
            var box = new Vector2(Ui.W / 2, 42 + 17); var from = m.Rig.Focus; await Gui(box.X, box.Y + 38); await Frames(20); Check(m.Rig.Focus.DistanceTo(from) > 1.5f, "Klick auf die Frist springt hin"); await Move(App.Size / 2); other.Hp = 1; var arm = U(Kind.Cannon, 17, 5, m.Me); w.Execute(new Command { Type = Cmd.Attack, Player = (byte)m.Me, Ids = new[] { arm.Id }, Target = other.Id }); m.Log.Clear();
            Check(await Run(() => other.Dead, 900) && Said("Wunder"), "sein Wunder fällt, alle erfahren davon"); await Play(.6f); await Look("239-gefallen", 24, 5, 14); await Run(() => false, 160); await Look("239-truemmer", 24, 5, 14); site.Term = w.Tick + 80; Check(await Run(() => w.Over, 200) && w.WonBy == Triumph.Wonder && w.WinnerTeam == m.P.Team, "Sieg durch das Wunder"); await Until(() => m.Hud.ShowEnd, 5); await Frames(6); await Shot("240-sieg");
        }
    }
}
