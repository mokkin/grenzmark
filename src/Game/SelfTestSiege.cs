using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probeläufe „turm“ und „mineure“: Belagerungstürme vom Einsteigen bis zum Umsturz, Stollen vom Eingang bis zur Bresche, dazu die Bedienung.</summary>
    sealed partial class SelfTest
    {
        /// <summary>Räumt ein freies Stück Land von N × N Feldern und liefert seine linke untere Ecke.</summary>
        static (int, int) Cleared(World w, int N)
        {
            int ox = -1, oy = -1, least = 9999; for (int y = 4; y < w.Size - N - 4; y += 2) for (int x = 4; x < w.Size - N - 4; x += 2) { int bad = 0; for (int b = 0; b < N; b++) for (int a = 0; a < N; a++) { int t = (y + b) * w.Size + x + a; var o = w.Get(w.Occ[t]); if (w.Ground[t] == Ground.Water) bad += 9; else if (o != null) bad += o.Owner >= 0 || o.Kind == Kind.Marker ? 99 : 1; } if (bad < least) { least = bad; ox = x; oy = y; } }
            foreach (var n in w.Nodes) if (n.TX >= ox && n.TX < ox + N && n.TY >= oy && n.TY < oy + N) { n.Dead = true; w.Occ[n.TY * w.Size + n.TX] = 0; w.Block[n.TY * w.Size + n.TX] = 0; }
            w.Nodes.RemoveAll(n => n.Dead); w.Animals.RemoveAll(a => a.X >> 10 >= ox && a.X >> 10 < ox + N && a.Y >> 10 >= oy && a.Y >> 10 < oy + N);
            // Schreine stünden dem Bau im Weg: an den linken Rand außerhalb des Feldes damit
            int row = oy; foreach (var r in w.Relics) if (r.Inside == 0 && r.TX >= ox && r.TX < ox + N && r.TY >= oy && r.TY < oy + N) { while (row < w.Size - 3 && (w.Occ[row * w.Size + ox - 2] != 0 || w.Ground[row * w.Size + ox - 2] == Ground.Water)) row++; r.TX = ox - 2; r.TY = row; r.X = r.PX = r.TX * 1024 + 512; r.Y = r.PY = r.TY * 1024 + 512; row += 2; }
            return (ox, oy);
        }
        async Task SiegeScene(bool mines)
        {
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; int foe = m.Me == 1 ? 2 : 1; foreach (int p in new[] { m.Me, foe }) w.Players[p].Era = 3;
            var (ox, oy) = Cleared(w, 30);
            Entity B(Kind k, int x, int y, int owner) { var b = w.CanPlace(owner, k, ox + x, oy + y) ? w.AddBuilding(k, owner, ox + x, oy + y, true) : null; if (b == null) GD.Print($"  Info: {k} passt nicht auf {x}|{y}"); return b; }
            Entity U(Kind k, float x, float y, int owner) => w.AddUnit(k, owner, (int)((ox + x) * 1024), (int)((oy + y) * 1024));
            void Do(Cmd c, IEnumerable<Entity> who, Entity target = null, float x = 0, float y = 0) { foreach (var g in new List<Entity>(who)) w.Execute(new Command { Type = c, Player = (byte)g.Owner, Ids = new[] { g.Id }, Target = target == null ? 0 : target.Id, X = (int)((ox + x) * 1024), Y = (int)((oy + y) * 1024) }); }
            async Task Look(string name, float x, float y, float zoom, float yaw = 0) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(10); await Shot(name); }
            async Task<bool> Run(Func<bool> until, int ticks) { m.Client.Paused = false; m.Client.Speed = 3; int t0 = w.Tick; RenderingServer.RenderLoopEnabled = false; await Until(() => until() || w.Tick >= t0 + ticks, 90); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Speed = 1; m.Client.Paused = true; await Frames(2); return until(); }

            // Feindliche Mauer quer übers Feld: Tor in der Mitte, Bastionen an den Enden, dahinter Treppen und Häuser
            B(Kind.Bastion, 3, 15, foe); B(Kind.Bastion, 25, 15, foe); B(Kind.Gate, 15, 15, foe); for (int x = 5; x < 25; x++) if (x != 15) B(Kind.Wall, x, 15, foe); foreach (int x in new[] { 12, 18 }) B(Kind.Stair, x, 16, foe); B(Kind.Barracks, 7, 20, foe); B(Kind.Fortress, 14, 20, foe); B(Kind.Hut, 21, 19, foe); B(Kind.Hut, 24, 21, foe);
            var guard = new List<Entity>(); for (int i = 0; i < 8; i++) { var u = U(i % 3 == 0 ? Kind.Spearman : Kind.Archer, 6.5f + i * 2.4f, 17.5f, foe); u.MaxHp = u.Hp = 160; guard.Add(u); w.Execute(new Command { Type = Cmd.Move, Player = (byte)foe, Ids = new[] { u.Id }, X = (int)((ox + 6.5f + i * 2.4f) * 1024), Y = (oy + 15) * 1024 + 512 }); }
            // Bei den Mineuren bleiben die Wachen auf der Mauer: Ein Ausfall würde den Stollen zerstören, bevor er einstürzt
            if (mines)
            {
                foreach (var q in w.Players) q.IsAi = false; foreach (var u in guard) { u.Y = u.PY = (oy + 15) * 1024 + 512; u.Up = true; } var ids = guard.ConvertAll(u => u.Id).ToArray(); foreach (var c in new[] { Cmd.Stop, Cmd.Hold }) w.Execute(new Command { Type = c, Player = (byte)foe, Ids = ids, Arg = 1 });
                App.Clean = true; await Run(() => false, 40); m.Log.Clear(); m.Selection.Clear(); await Mines(); return;
            }
            // Zwei Türme mit Mannschaft, dahinter Reserve
            var towers = new[] { U(Kind.SiegeTower, 9.5f, 6.5f, m.Me), U(Kind.SiegeTower, 20.5f, 7.5f, m.Me) }; var men = new List<Entity>[] { new List<Entity>(), new List<Entity>() }; foreach (var t in towers) t.Facing = 2; towers[1].MaxHp = towers[1].Hp = 3000;
            for (int q = 0; q < 2; q++) for (int i = 0; i < 8; i++) { var u = U(i < 3 ? Kind.Archer : i % 2 == 0 ? Kind.Swordsman : Kind.Spearman, towers[q].X / 1024f - ox - 1.4f + i % 4 * .9f, 4.4f - i / 4 * .9f, m.Me); u.MaxHp = u.Hp = 260; men[q].Add(u); }
            await Run(() => false, 90); m.Log.Clear(); m.Selection.Clear();

            // Bedienung: „Bemannen“ füllt den ersten Turm, Rechtsklick auf den Turm schickt die anderen hinein
            m.Rig.Yaw = 0; m.Rig.JumpTo(ox + 14, oy + 6); m.Rig.Zoom(17); await Frames(4); m.Selection.Add(towers[0]); await Tap(Key.R); m.Client.Paused = false; await Until(() => men[0].Exists(u => u.Order == Order.Board), 4); m.Client.Paused = true;
            Check(men[0].FindAll(u => u.Order == Order.Board).Count >= 6, "„Bemannen“ ruft Fußvolk in den Turm: " + men[0].FindAll(u => u.Order == Order.Board).Count);
            m.Selection.Clear(); m.Selection.AddRange(men[1]); await Click(On(towers[1], 1.6f), MouseButton.Right); m.Client.Paused = false; await Until(() => men[1].Exists(u => u.Order == Order.Board), 4); m.Client.Paused = true; Check(men[1].FindAll(u => u.Order == Order.Board).Count == 8, "Rechtsklick auf den Turm: einsteigen");
            Check(await Run(() => towers[0].Crew.Count >= 4, 200), "die ersten steigen ein"); App.Clean = true; m.Selection.Clear(); m.Log.Clear(); await Look("90-einsteigen", 9.5f, 5.6f, 7.5f, 15);
            Check(await Run(() => towers[0].Crew.Count == 8 && towers[1].Crew.Count == 8, 400), $"beide Türme voll besetzt: {towers[0].Crew.Count} und {towers[1].Crew.Count}");

            // Oberfläche mit ausgewähltem Turm und Rechtsklick auf die Mauer
            App.Clean = false; m.Selection.Add(towers[0]); await Look("91-turm-bedienung", 10, 10, 15); var wall = w.Get(w.Occ[(oy + 15) * w.Size + ox + 9]); m.Rig.Project(Util.At(ox + 9.5f, 1.3f, oy + 15.4f), out var click); await Click(click, MouseButton.Right); m.Client.Paused = false; await Until(() => towers[0].Order == Order.Dock, 4); m.Client.Paused = true; Check(towers[0].Order == Order.Dock, "Rechtsklick auf die Mauer: anlegen"); App.Clean = true; m.Selection.Clear();
            Do(Cmd.Attack, new[] { towers[1] }, w.Get(w.Occ[(oy + 15) * w.Size + ox + 20])); await Run(() => false, 90); await Look("92-anmarsch", 14, 11.5f, 13, 35);
            // Am Seil hinunter, solange noch kein Turm als Abstieg dient
            var rope = new List<Entity>(); for (int i = 0; i < 3; i++) { var u = U(i == 1 ? Kind.Archer : Kind.Spearman, 22.6f + i * .8f, 15.5f, m.Me); u.Up = true; u.MaxHp = u.Hp = 300; rope.Add(u); } Do(Cmd.Move, rope, null, 23.5f, 10.5f); Check(await Run(() => rope.Exists(u => u.Climb > 14 && u.Climb < 34 && !u.Up), 100), "Krieger lassen sich am Seil herab"); await Look("97-seil", 23.3f, 14.4f, 6, 8);
            Check(await Run(() => towers[0].Bridge > 16, 500), "die Brücke senkt sich"); await Look("93-bruecke", towers[0].X / 1024f - ox + .3f, 14, 6.5f, 62);
            Check(await Run(() => towers[0].RampAt >= 0 && men[0].FindAll(u => u.Up && u.Inside == 0).Count >= 2, 200), "die ersten stürmen über die Brücke"); await Look("94-sturm", towers[0].X / 1024f - ox + .2f, 14.4f, 6.5f, 78);

            // Der angelegte Turm als Aufgang für die Reserve
            var more = new List<Entity>(); for (int i = 0; i < 6; i++) { var u = U(Kind.Swordsman, 7.4f + i * .7f, 11.4f, m.Me); u.MaxHp = u.Hp = 300; more.Add(u); } Do(Cmd.Move, more, null, 8.5f, 15.5f); Check(await Run(() => more.FindAll(u => u.Climb > 8 && u.Climb < 28).Count >= 2, 400), "Reserve klettert im Turm"); await Look("95-aufgang", towers[0].X / 1024f - ox, 13.4f, 6, -20);
            await Run(() => false, 130); await Look("96-mauerkampf", 13, 15, 13, 28); Check(more.Exists(u => u.Up), "Reserve steht auf der Mauer: " + more.FindAll(u => u.Up).Count);

            // Ein Turm stürzt um
            var last = towers[1]; Do(Cmd.Delete, new[] { last }); m.Client.Paused = false; await Until(() => last.Dead, 5); float fell = App.Now; m.Rig.JumpTo(last.X * Util.F, last.Y * Util.F); m.Rig.Zoom(8); m.Rig.Yaw = 20; await Until(() => App.Now - fell > .85f, 5); await Shot("104-turmsturz"); await Until(() => App.Now - fell > 3, 8); await Shot("105-wrack"); m.Client.Paused = true;

            async Task Mines()
            {
                // Mineure: Rechtsklick auf die Bastion
                var dig = new List<Entity>(); for (int i = 0; i < 4; i++) { var u = U(Kind.Sapper, 26.2f + i * .6f, 7.5f, m.Me); u.MaxHp = u.Hp = 200; dig.Add(u); } var keep = w.Get(w.Occ[(oy + 15) * w.Size + ox + 26]); m.Rig.JumpTo(ox + 25, oy + 13); m.Rig.Zoom(15); m.Rig.Yaw = 0; m.Selection.AddRange(dig); await Frames(4); m.Rig.Project(Util.At(ox + 26, 1.2f, oy + 15.6f), out var click); await Click(click, MouseButton.Right); m.Client.Paused = false; await Until(() => dig.Exists(u => u.Order == Order.Mine), 4); m.Client.Paused = true; Check(dig.FindAll(u => u.Order == Order.Mine).Count == 4, "Rechtsklick auf die Bastion: Stollen graben"); m.Selection.Clear();
                Entity Tunnel() => w.Buildings.Find(b => b.Kind == Kind.Tunnel && !b.Dead); Check(await Run(() => Tunnel() != null && Tunnel().Crew.Count >= 2 && Tunnel().WorkAcc > 5200, 500), "der Eingang wird ausgehoben"); float tx = Tunnel().X / 1024f - ox, ty = Tunnel().Y / 1024f - oy; await Look("98-stollen", tx, ty + .2f, 5, 62);
                m.Client.Paused = false; await Until(() => Tunnel() == null || Tunnel().WorkAcc > 100 * World.MineStart + 900, 12); m.Client.Paused = true; await Look("99-mundloch", tx, ty + .3f, 5, -28); await Run(() => false, 120); App.Clean = false; if (Tunnel() != null) m.Selection.Add(Tunnel()); await Look("100-stollen-bedienung", tx, ty + 1.2f, 12); App.Clean = true; m.Selection.Clear();
                await Run(() => Tunnel() == null || Tunnel().WorkAcc > Tunnel().Amount - 2500, 900); m.Rig.JumpTo(ox + 24.5f, oy + 14.5f); m.Rig.Zoom(11); m.Rig.Yaw = -15; m.Client.Paused = false; bool caved = await Until(() => Tunnel() == null, 30); float since = App.Now; await Until(() => App.Now - since > .45f, 3); await Shot("101-einsturz"); m.Client.Paused = true; Check(caved && (keep.Dead || keep.Hp < keep.MaxHp - 1000), $"Stollen eingestürzt, Schaden an der Bastion: {keep.MaxHp - keep.Hp} von {keep.MaxHp}");
                // Unter einer Mauer: das Stück und seine Nachbarn fallen
                var low = w.AddBuilding(Kind.Tunnel, m.Me, ox + 22, oy + 10, true); var piece = w.Get(w.Occ[(oy + 15) * w.Size + ox + 22]); int Wall() => w.Buildings.FindAll(b => b.Owner == foe && !b.Dead && Math.Abs(b.TX - ox - 22) < 5 && Math.Abs(b.TY - oy - 15) < 2).Count; int before = Wall(); low.Target = piece.Id; low.Facing = 2; low.Amount = 52000; low.WorkAcc = 50500; Do(Cmd.Board, new[] { U(Kind.Sapper, 22.5f, 9.6f, m.Me) }, low); m.Rig.JumpTo(ox + 22, oy + 14.8f); m.Rig.Zoom(9); m.Rig.Yaw = 25; m.Client.Paused = false; caved = await Until(() => piece.Dead, 30); since = App.Now; await Until(() => App.Now - since > .5f, 3); await Shot("102-bresche"); await Until(() => App.Now - since > 4, 6); await Shot("103-danach"); m.Client.Paused = true; Check(caved, $"Mauer untergraben: {before - Wall()} Stücke gefallen");
                // Wasser bricht in einen Stollen
                for (int x = 4; x < 9; x++) B(Kind.Moat, x, 13, foe); var wet = U(Kind.Sapper, 6.5f, 9.5f, m.Me); var pit = w.AddBuilding(Kind.Tunnel, m.Me, ox + 6, oy + 10, true); pit.Target = w.Occ[(oy + 15) * w.Size + ox + 6]; pit.Facing = 2; pit.Amount = 90000; pit.WorkAcc = 38000; Do(Cmd.Board, new[] { wet }, pit);
                m.Rig.JumpTo(ox + 6.5f, oy + 11); m.Rig.Zoom(8); m.Rig.Yaw = 0; m.Client.Paused = false; bool flood = await Until(() => pit.Dead, 12); float burst = App.Now; await Until(() => App.Now - burst > .7f, 3); await Shot("106-flut"); await Until(() => App.Now - burst > 3.4f, 6); await Shot("107-lache"); m.Client.Paused = true; Check(flood, "Graben über dem Stollen flutet ihn");
            }
        }
    }
}
