using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probeläufe „posten“: Wachturm und Feste besetzen; „gebiet“: Stellung halten, Gebiet bewachen, Siedler gegen Geschütze.</summary>
    sealed partial class SelfTest
    {
        async Task Posts(bool wards)
        {
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; int foe = m.Me == 1 ? 2 : 1; foreach (int p in new[] { m.Me, foe }) w.Players[p].Era = 3; w.Players[foe].IsAi = false; var (ox, oy) = Cleared(w, 30); const float F = 1024;
            Entity B(Kind k, int x, int y, int owner) { var b = w.CanPlace(owner, k, ox + x, oy + y) ? w.AddBuilding(k, owner, ox + x, oy + y, true) : null; if (b == null) GD.Print($"  Info: {k} passt nicht auf {x}|{y}"); return b; }
            Entity U(Kind k, float x, float y, int owner, int hp = 0) { var u = w.AddUnit(k, owner, (int)((ox + x) * F), (int)((oy + y) * F)); if (hp > 0) u.MaxHp = u.Hp = hp; if (k == Kind.Healer && owner != m.Me) u.Devout = int.MaxValue; return u; }
            async Task Look(string name, float x, float y, float zoom, float yaw = CameraRig.Upright) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(8); await Shot(name); }
            async Task View(float x, float y, float zoom, float yaw = CameraRig.Upright) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(6); }
            async Task<bool> Run(Func<bool> until, int ticks) { m.Client.Paused = false; m.Client.Speed = 3; int t0 = w.Tick; RenderingServer.RenderLoopEnabled = false; await Until(() => until() || w.Tick >= t0 + ticks, 60); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Speed = 1; m.Client.Paused = true; await Frames(2); return until(); }
            Vector2 Px(float x, float y) { m.Rig.Project(Util.At(ox + x, m.View.Land.Height(ox + x, oy + y), oy + y), out var p); return p; }
            async Task Move(Vector2 p) { Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p }); await Frames(3); }
            async Task Press(Vector2 p, bool down) { Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = MouseButton.Left, Pressed = down }); await Frames(3); }
            void Pick(IEnumerable<Entity> l) { m.Selection.Clear(); m.Selection.AddRange(l); }
            Entity[] Row(Kind k, int n, float x, float y, int owner) => Enumerable.Range(0, n).Select(i => U(k, x + i % 6 * .9f, y + i / 6 * .9f, owner)).ToArray();

            if (wards) { await Wards(); return; }
            // ---------------------------------------------------------------- Besatzung
            var tower = B(Kind.Tower, 8, 14, m.Me); var second = B(Kind.Tower, 20, 14, m.Me); for (int x = 9; x < 20; x++) if (x < 12 || x > 15) B(Kind.Wall, x, 14, m.Me); var fort = B(Kind.Fortress, 12, 13, m.Me); foreach (var b in new[] { tower, second, fort }) { b.MaxHp = b.Hp = 60000; b.NextAttack = 1 << 30; }
            var bows = Row(Kind.Archer, 6, 6.5f, 11.5f, m.Me); var hands = Row(Kind.Settler, 2, 6, 10, m.Me); var shield = Row(Kind.Crossbow, 9, 11, 9.5f, m.Me); var rider = U(Kind.HorseArcher, 17, 10.5f, m.Me); m.Log.Clear(); await Run(() => false, 4);
            await View(8.5f, 13, 11); Pick(bows); await Click(On(tower, 1.2f), MouseButton.Right); m.Client.Paused = false; Check(await Until(() => tower.Crew.Count >= 2, 12), "Rechtsklick mit Schützen auf den Wachturm schickt sie hinein"); m.Client.Paused = true; m.Selection.Clear(); await Look("170-einzug", 8.5f, 13.2f, 7);
            Check(await Run(() => tower.Crew.Count == 5, 400), "fünf beziehen den Turm"); Check(await Run(() => second.Crew.Count + fort.Crew.Count == 1, 500), "der sechste geht in das nächste Bauwerk"); m.Client.Paused = false; await Frames(6); await Until(() => false, 2.2f); m.Client.Paused = true;
            await Look("171-turm-besetzt", 8.5f, 15.7f, 7, 30); await Look("172-turm-fern", 8.5f, 14, 13);
            Pick(shield.Append(rider)); await Click(On(fort, 1.5f), MouseButton.Right); Check(await Run(() => fort.Crew.Count >= 11 - second.Crew.Count, 900), $"neun Armbrüste und ein berittener Schütze in der Feste ({fort.Crew.Count})"); m.Selection.Clear(); m.Client.Paused = false; await Until(() => false, 3); m.Client.Paused = true;
            await Look("173-feste-besetzt", 14, 15, 10, 20); await Look("174-feste-hinten", 14, 15, 10, 200); Pick(new[] { fort }); await Look("175-feste-tafel", 14, 13, 15); Pick(new[] { tower }); await Look("176-turm-tafel", 8.5f, 13, 12);

            // Beschuss von oben
            var prey = Row(Kind.Spearman, 6, 7, 20.5f, foe); foreach (var p in prey) p.MaxHp = p.Hp = 9000; m.Selection.Clear(); int hp = prey.Sum(p => p.Hp); await View(8.5f, 15.5f, 10.5f, 200); m.Client.Paused = false; await Until(() => w.Projectiles.Count(p => p.High && w.Tick - p.Born > 2) >= 3, 8); m.Client.Paused = true; await Look("177-von-oben", 8.5f, 15.5f, 10.5f, 200); await Run(() => false, 200); Check(prey.Sum(p => p.Hp) < hp, "die Besatzung schießt mit"); foreach (var p in prey) p.Hp = 0; w.Execute(new Command { Type = Cmd.Delete, Player = (byte)foe, Ids = prey.Select(p => p.Id).ToArray() }); await Run(() => false, 4);
            // Einzeln und alle heraus
            Pick(new[] { tower }); await View(8.5f, 13, 12); var third = tower.Crew[2]; await Gui(312 + 2 * 46 + 22, Ui.H - BottomOf() + 10 + 116 + 22); Check(await Run(() => third.Inside == 0, 40) && tower.Crew.Count == 4, "Klick auf ein Bild holt genau diesen heraus"); await Tap(Key.G); Check(await Run(() => tower.Crew.Count == 0, 200), "„Alle heraus“ leert den Turm"); m.Client.Paused = false; await Until(() => false, 1.2f); m.Client.Paused = true; await Look("178-heraus", 8.5f, 13, 8);
            await Tap(Key.F); Check(await Run(() => tower.Crew.Count == 5, 500), $"„Besetzen“ ruft sie zurück ({tower.Crew.Count} von 5)"); await Tap(Key.G); await Run(() => tower.Crew.Count == 0, 200); await Tap(Key.F1); Hud.ShowTab(4); await Frames(4); await Shot("179-hilfe"); await Tap(Key.F1);

            async Task Wards()
            {
                // ---------------------------------------------------------------- Stellung und Gebiet
                B(Kind.Tower, 10, 9, m.Me).NextAttack = 1 << 30; var men = Row(Kind.Swordsman, 6, 5, 5, m.Me).Concat(Row(Kind.Archer, 6, 5, 3.2f, m.Me)).ToArray(); await Run(() => false, 3); Pick(men); await View(8, 5, 12); await Tap(Key.F); Check(await Run(() => men.All(u => u.Watch == Watch.Hold), 20), "Taste F: Stellung halten"); await Look("180-stellung", 7.5f, 4.5f, 10);
                var bait = U(Kind.Healer, 8, 10.5f, foe, 9000); await Run(() => false, 200); Check(men.Where(u => u.Kind == Kind.Swordsman).All(u => u.Order != Order.Attack), "niemand setzt dem Feind nach"); bait.Hp = 0; w.Execute(new Command { Type = Cmd.Delete, Player = (byte)foe, Ids = new[] { bait.Id } }); await Run(() => false, 3);
                await View(15, 6, 19); await Tap(Key.G); Check(m.GuardMode, "Taste G: Gebiet wählen"); await Move(Px(18, 6)); await Shot("181-gebiet-suchen"); await Press(Px(18, 6), true); await Move(Px(21, 6)); await Move(Px(23, 6)); Check(m.Warding && m.WardSize == 5, $"Ziehen bestimmt den Umkreis: {m.WardSize}"); await Shot("182-gebiet-ziehen"); await Press(Px(23, 6), false); Check(!m.GuardMode && await Run(() => men.All(u => u.Watch == Watch.Guard && u.WardR == 5 * 1024), 30), "Loslassen weist das Gebiet zu");
                Check(await Run(() => men.All(u => u.Order == Order.Idle), 700), "alle beziehen ihre Plätze"); await Look("183-gebiet", 17, 6, 15); bait = U(Kind.Swordsman, 21, 8.5f, foe, 9000); await Run(() => false, 90); Check(men.Count(u => u.Target == bait.Id) > 6, "ein Eindringling wird bekämpft"); await Look("184-eindringling", 18, 6.5f, 11); bait.Hp = 0; w.Execute(new Command { Type = Cmd.Delete, Player = (byte)foe, Ids = new[] { bait.Id } });
                await Run(() => false, 200); Pick(men.Take(1)); await Tap(Key.G); await Tap(Key.Escape); Check(!m.GuardMode && !m.Hud.Modal, "Esc bricht die Wahl ab"); await Tap(Key.G); await Click(Px(15, 5), MouseButton.Right); Check(!m.GuardMode && men[0].Watch == Watch.Guard, "Rechtsklick ebenso, ohne Marschbefehl"); await Shot("185-einzelner");
    
                // ---------------------------------------------------------------- Siedler gegen ein Geschütz
                m.Selection.Clear(); B(Kind.Field, 24, 22, m.Me); var folk = Row(Kind.Settler, 4, 23, 24.5f, m.Me); var gun = U(Kind.Catapult, 26, 25.5f, foe, 700); gun.NextAttack = 1 << 30; m.Client.Paused = false; Check(await Until(() => folk.Count(f => f.LastAttackTick > w.Tick - 30 && f.LastAttackTick > 0) >= 3, 12), "Siedler gehen von selbst auf ein unbewachtes Geschütz los"); m.Client.Paused = true; await Look("186-siedler", 25.5f, 25, 6.5f, 20);
                // Für das Bild hielt es künstlich lange durch; mit so viel Leben fährt der Computergegner es sonst manchmal weg
                gun.Hp = Math.Min(gun.Hp, 90); Check(await Run(() => gun.Dead, 400), "und zerlegen es");
            }
        }
        static float BottomOf() => 178;
    }
}
