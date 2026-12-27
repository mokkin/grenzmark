using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probelauf „wache“: Rammböcke vor der eigenen Mauer, Schützen darauf, Ausfall und Rückkehr.</summary>
    sealed partial class SelfTest
    {
        async Task Watchmen()
        {
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; int foe = m.Me == 1 ? 2 : 1; foreach (int p in new[] { m.Me, foe }) w.Players[p].Era = 3; w.Players[foe].IsAi = false; var (ox, oy) = Cleared(w, 30); const float F = 1024;
            Entity B(Kind k, int x, int y, int owner) { var b = w.CanPlace(owner, k, ox + x, oy + y) ? w.AddBuilding(k, owner, ox + x, oy + y, true) : null; if (b == null) GD.Print($"  Info: {k} passt nicht auf {x}|{y}"); return b; }
            Entity U(Kind k, float x, float y, int owner, int hp = 4000) { var u = w.AddUnit(k, owner, (int)((ox + x) * F), (int)((oy + y) * F)); u.MaxHp = u.Hp = hp; if (k == Kind.Healer && owner != m.Me) u.Devout = int.MaxValue; return u; }
            async Task Look(string name, float x, float y, float zoom, float yaw = CameraRig.Upright) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(8); await Shot(name); }
            async Task<bool> Run(Func<bool> until, int ticks) { m.Client.Paused = false; m.Client.Speed = 3; int t0 = w.Tick; RenderingServer.RenderLoopEnabled = false; await Until(() => until() || w.Tick >= t0 + ticks, 60); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Speed = 1; m.Client.Paused = true; await Frames(2); return until(); }
            double Gap(Entity r) => (r.Y - (oy + 15) * F) / F;

            // Eigene Mauer in Reihe 14, dahinter der Hof mit Treppen und Tor, davor der Feind
            B(Kind.Bastion, 4, 13, m.Me); for (int x = 6; x < 25; x++) if (x != 20) B(Kind.Wall, x, 14, m.Me); B(Kind.Gate, 20, 14, m.Me); foreach (int x in new[] { 9, 16 }) B(Kind.Stair, x, 13, m.Me); foreach (int x in new[] { 11, 18 }) B(Kind.Brazier, x, 12, m.Me); B(Kind.Tower, 13, 12, m.Me); B(Kind.Hut, 6, 8, m.Me); B(Kind.Barracks, 16, 7, m.Me);
            foreach (var b in w.Buildings) if (b.TX >= ox && b.TX < ox + 30 && b.TY >= oy && b.TY < oy + 30) { b.MaxHp = b.Hp = 60000; if (b.Kind == Kind.Tower) b.NextAttack = 1 << 30; }
            var bows = new List<Entity>(); for (int i = 0; i < 11; i++) { var u = U(i % 3 == 2 ? Kind.Crossbow : Kind.Archer, 7.5f + i * 1.1f, 14.5f, m.Me); u.Up = true; bows.Add(u); } m.Selection.Clear(); m.Log.Clear();

            // Drei Rammböcke gemeinsam auf ein Mauerstück: Schulter an Schulter, Rumpf frei vor der Wand
            var rams = new List<Entity>(); for (int i = 0; i < 3; i++) rams.Add(U(Kind.Ram, 10.5f + 2 * i, 20.5f, foe, 9000)); var piece = w.Get(w.Occ[(oy + 14) * w.Size + ox + 12]); foreach (var r in rams) w.Execute(new Command { Type = Cmd.Attack, Player = (byte)foe, Ids = new[] { r.Id }, Target = piece.Id });
            Check(await Run(() => rams.TrueForAll(r => w.Planted(r) && r.LastAttackTick > 0), 900), "drei Rammböcke stehen vor der Mauer und stoßen: " + string.Join(" ", rams.ConvertAll(r => $"{Gap(r):0.00}"))); App.Clean = true; bows.ForEach(b => b.NextAttack = 0);
            await Look("160-rammen", 12.5f, 14.8f, 11); var ram = rams.Find(r => r.X >> 10 == ox + 12) ?? rams[0]; m.Rig.JumpTo(ox + 12.5f, oy + 15.5f); m.Rig.Zoom(5.5f); m.Rig.Yaw = 78;
            m.Client.Paused = false; await Until(() => ram.NextAttack - w.Tick == 7, 6); m.Client.Paused = true; await Frames(3); await Shot("161-ausholen"); m.Client.Paused = false; await Until(() => w.Tick - ram.LastAttackTick <= 1, 6); m.Client.Paused = true; await Frames(1); await Shot("162-stoss");
            // Wie im Bild des Spielers: Blick von der Hofseite über die Mauer
            await Look("163-ueber-die-mauer", 12.5f, 14.6f, 6);

            // Zu dicht: rollt rückwärts, Blick zur Wand
            rams.ForEach(r => r.Hp = 0); foreach (var r in rams) w.Execute(new Command { Type = Cmd.Delete, Player = (byte)foe, Ids = new[] { r.Id } }); await Run(() => false, 4); var late = U(Kind.Ram, 15.5f, 15.35f, foe, 9000); w.Execute(new Command { Type = Cmd.Attack, Player = (byte)foe, Ids = new[] { late.Id }, Target = w.Occ[(oy + 14) * w.Size + ox + 15] });
            m.Rig.JumpTo(ox + 15.5f, oy + 15.5f); m.Rig.Zoom(6); m.Rig.Yaw = 60; m.Client.Paused = false; await Until(() => w.Planted(late), 12); await Frames(20); m.Client.Paused = true; await Shot("164-zurueckgerollt"); Check(Gap(late) > 1.25, $"der zu dichte Rammbock ist zurückgerollt: {Gap(late):0.00}");

            // Bedienung: Schützen auswählen, Rechtsklick auf den Rammbock. Alle bleiben oben, wer zu weit weg steht, rückt auf der Mauer nach
            App.Clean = false; m.Selection.Clear(); m.Selection.AddRange(bows); m.Rig.JumpTo(ox + 13, oy + 14); m.Rig.Zoom(15); m.Rig.Yaw = CameraRig.Upright; await Frames(6); await Click(On(late, .8f), MouseButton.Right); m.Client.Paused = false; await Until(() => bows.TrueForAll(b => b.Order == Order.Attack && b.Target == late.Id), 5); m.Client.Paused = true;
            Check(bows.TrueForAll(b => b.Target == late.Id), "Rechtsklick greift den Rammbock an"); bool top = true; await Run(() => { top &= bows.TrueForAll(b => b.Up); return false; }, 260); Check(top, "alle Schützen bleiben auf der Mauer"); await Look("165-wachen-schiessen", 13, 14.5f, 13);
            var prey = U(Kind.Rider, 8.5f, 19.5f, foe, 9000); foreach (var b in bows) w.Execute(new Command { Type = Cmd.Attack, Player = (byte)m.Me, Ids = new[] { b.Id }, Target = prey.Id }); w.Execute(new Command { Type = Cmd.Move, Player = (byte)foe, Ids = new[] { prey.Id }, X = (int)((ox + 8.5f) * F), Y = (int)((oy + 28.5f) * F) });
            await Run(() => { top &= bows.TrueForAll(b => b.Up); return false; }, 500); Check(top, "auch wenn das Ziel davonreitet"); Check(bows.TrueForAll(b => b.Up && !b.Dead), "und keiner ist hinuntergestiegen: " + string.Join(" ", bows.ConvertAll(b => $"{b.X / F - ox:0.0}|{b.Y / F - oy:0.0}"))); await Look("166-wachen-bleiben", 12, 15, 17);

            // Ausfall eines Schwertkämpfers von der Mauer und Rückkehr auf den Posten; das Ziel steht außerhalb der Reichweite der Schützen
            // Es hält still, sonst schickt der Computergegner es quer über die Karte; sonst ist kein Feind mehr da, der ihn draußen aufhält
            foreach (var e in new[] { late, prey }) w.Execute(new Command { Type = Cmd.Delete, Player = (byte)foe, Ids = new[] { e.Id } });
            bows.ForEach(b => { b.Hp = 0; }); w.Execute(new Command { Type = Cmd.Delete, Player = (byte)m.Me, Ids = bows.ConvertAll(b => b.Id).ToArray() }); var sword = U(Kind.Swordsman, 18.5f, 14.5f, m.Me); sword.Up = true; var sly = U(Kind.Healer, 16.5f, 20.5f, foe, 40); await Run(() => false, 3); w.Execute(new Command { Type = Cmd.Attack, Player = (byte)m.Me, Ids = new[] { sword.Id }, Target = sly.Id });
            Check(await Run(() => { if (sly.Order != Order.Idle) { sly.Order = Order.Idle; sly.Path = null; } return sly.Dead; }, 1500), "der Ausfall durch das Tor gelingt"); Check(await Run(() => sword.Up && sword.X >> 10 == ox + 18, 1500), "danach steht er wieder auf seinem Posten");
        }
    }
}
