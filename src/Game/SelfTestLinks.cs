using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probeläufe „anschluss“ und „bemannen“: Wachtürme und Feste in der Mauer, erst ihr Aussehen je Volk (VOLK=0…8), dann der Weg hindurch und die Besatzung mit echten Mausklicks.</summary>
    sealed partial class SelfTest
    {
        async Task Links()
        {
            int folk = int.TryParse(OS.GetEnvironment("VOLK"), out int v) ? v : 0; var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; w.Players[m.Me].Era = 3; w.Players[m.Me].Faction = (Faction)folk; var (ox, oy) = Cleared(w, 30);
            Entity B(Kind k, int x, int y) { var b = w.CanPlace(m.Me, k, ox + x, oy + y) ? w.AddBuilding(k, m.Me, ox + x, oy + y, true) : null; if (b == null) GD.Print($"  Info: {k} passt nicht auf {x}|{y}"); return b; }
            async Task Look(string name, float x, float y, float zoom, float yaw = CameraRig.Upright, float h = .5f) { if (!Wants(name)) return; m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; RenderingServer.RenderLoopEnabled = false; await Frames(13); RenderingServer.RenderLoopEnabled = true; await Frames(3); await Shot(name + (folk > 0 ? "-" + folk : "")); }
            // Mauerring mit Türmen in der Linie, in den Ecken, beiderseits des Tors und an einer Bastion, dazu die Feste und ein Mauerrest mit Turm am Ende
            foreach (var (x, y) in new[] { (8, 22), (5, 22), (22, 22), (5, 5), (22, 5), (12, 22), (14, 22), (19, 22), (5, 13), (28, 11) }) B(Kind.Tower, x, y); B(Kind.Gate, 13, 22); B(Kind.Bastion, 17, 22); B(Kind.Fortress, 12, 4); B(Kind.Fortress, 21, 12); B(Kind.Hut, 11, 13); B(Kind.Hut, 14, 15); B(Kind.Hut, 9, 16); B(Kind.Tower, 17, 11); foreach (int y in new[] { 8, 9, 10 }) B(Kind.Wall, 28, y);
            for (int i = 5; i < 23; i++) foreach (var (x, y) in new[] { (i, 22), (i, 5), (5, i), (22, i) }) if (w.Occ[(oy + y) * w.Size + ox + x] == 0) B(Kind.Wall, x, y); for (int i = 0; i < 24; i++) { w.Step(null); w.Events.Clear(); } await Frames(20);
            await Look("300-ring", 13.5f, 13, 32); await Look("301-linie", 8.5f, 21, 7); await Look("302-linie-hof", 8.5f, 22, 7, CameraRig.Upright + 180); await Look("303-ecke", 6, 21, 7, CameraRig.Upright + 130); await Look("304-ecke-aussen", 5.5f, 22, 7, CameraRig.Upright - 35); await Look("305-tor", 13.5f, 21.5f, 9);
            await Look("306-bastion", 18.5f, 22, 8, CameraRig.Upright + 20); await Look("307-feste", 14, 6, 12); await Look("308-feste-aussen", 14, 5, 12, CameraRig.Upright + 180); await Look("309-feste-seite", 21, 14, 12, CameraRig.Upright + 70); await Look("310-ende", 28.5f, 10, 7, CameraRig.Upright + 30); await Look("311-frei", 17.5f, 11, 7);
        }

        /// <summary>Mit echten Klicks: Turm und Feste von unten und von der Mauer aus besetzen, auf den Wehrgang schicken (TEIL=1 und 3), Turm in die Mauer bauen und Geräte ausbessern (TEIL=2).</summary>
        async Task Manning()
        {
            string part = OS.GetEnvironment("TEIL"); var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; int foe = m.Me == 1 ? 2 : 1; foreach (int p in new[] { m.Me, foe }) w.Players[p].Era = 3; w.Players[foe].IsAi = false; if (int.TryParse(OS.GetEnvironment("VOLK"), out int folk)) w.Players[m.Me].Faction = (Faction)folk; var (ox, oy) = Cleared(w, 30); const float F = 1024;
            Entity B(Kind k, int x, int y, int owner) { var b = w.CanPlace(owner, k, ox + x, oy + y) ? w.AddBuilding(k, owner, ox + x, oy + y, true) : null; if (b == null) GD.Print($"  Info: {k} passt nicht auf {x}|{y}"); return b; }
            Entity U(Kind k, float x, float y, int owner, bool up = false) { var u = w.AddUnit(k, owner, (int)((ox + x) * F), (int)((oy + y) * F)); u.Up = up; return u; }
            Entity At(int x, int y) => w.Get(w.Occ[(oy + y) * w.Size + ox + x]);
            async Task View(float x, float y, float zoom, float yaw = CameraRig.Upright) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(4); }
            async Task Look(string name, float x, float y, float zoom, float yaw = CameraRig.Upright) { if (!Wants(name)) return; await View(x, y, zoom, yaw); await Shot(name); }
            async Task<bool> Run(Func<bool> until, int ticks) { m.Client.Paused = false; m.Client.Speed = 3; int t0 = w.Tick; RenderingServer.RenderLoopEnabled = false; await Until(() => until() || w.Tick >= t0 + ticks, 60); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Speed = 1; m.Client.Paused = true; await Frames(2); return until(); }
            void Pick(params Entity[] l) { m.Selection.Clear(); m.Selection.AddRange(l); }
            async Task<string> Ask(Vector2 px) { await Hover(px / Ui.Scale); await Until(() => false, .15f); await Frames(2); return m.Prompt; }
            Vector2 Wall(float x, float y) { m.Rig.Project(m.View.Over(ox + x, oy + y, .03f), out var p); return p; }
            string Where(IEnumerable<Entity> l) => string.Join(" ", l.Select(e => $"{e.X / F - ox:0.0}|{e.Y / F - oy:0.0}{(e.Up ? "^" : "")}{(e.Inside != 0 ? "#" : "")}"));

            // Mauerring ohne eine einzige Treppe: Wachtürme in der Linie und an den Ecken, die Feste in der Ostmauer, innen ein Dorf
            foreach (var (x, y) in new[] { (5, 5), (5, 22), (22, 5), (13, 22) }) B(Kind.Tower, x, y, m.Me); var fort = B(Kind.Fortress, 20, 12, m.Me); B(Kind.Hut, 10, 11, m.Me); B(Kind.Hut, 14, 9, m.Me); B(Kind.Hut, 9, 15, m.Me);
            for (int i = 5; i < 23; i++) foreach (var (x, y) in new[] { (i, 22), (i, 5), (5, i), (22, i) }) if (At(x, y) == null && !(part == "2" && y == 22 && x == 9)) B(Kind.Wall, x, y, m.Me); var tower = At(13, 22); await Run(() => false, 24);
            if (part is null or "" or "1")
            {
                var below = new[] { U(Kind.Archer, 12, 17.5f, m.Me), U(Kind.Archer, 13, 17.2f, m.Me), U(Kind.Crossbow, 14, 17.5f, m.Me) }; var above = new[] { U(Kind.Archer, 9.5f, 22.5f, m.Me, true), U(Kind.Archer, 10.5f, 22.5f, m.Me, true) }; var idle = U(Kind.Swordsman, 13.5f, 21.3f, m.Me); await Run(() => false, 3);
                await View(13, 20, 14); Pick(below); string said = await Ask(On(tower, 1.2f)); Check(said == "Besetzen  0/5", $"Hinweis am Zeiger: „{said}“"); await Shot("320-hinweis");
                await Click(On(tower, .9f), MouseButton.Right); Check(await Run(() => below.All(u => u.Order == Order.Board && u.Target == tower.Id), 30), $"Rechtsklick auf den Turm trifft ihn, auch wenn jemand davorsteht ({string.Join(" ", below.Select(u => u.Order))})"); idle.Hp = 0; w.Kill(idle, -1);
                await Run(() => below.Any(u => FMath.Dist(u.X, u.Y, tower.X, tower.Y) < 1500), 600); await Look("321-hinein", 13.5f, 21, 6); Check(await Run(() => tower.Crew.Count == 3, 900), $"durch die Pforte im Hof hinein ({Where(below)})");
                await View(12, 21, 12); Pick(above); said = await Ask(On(tower, 2.55f)); Check(said == "Besetzen  3/5", $"auch am Dach des Turms: „{said}“"); await Click(On(tower, 2.55f), MouseButton.Right); await Run(() => above.Any(u => u.X / F - ox > 12.1f), 300); await Look("322-von-der-mauer", 12.5f, 22, 6, CameraRig.Upright + 30); bool low = false; Check(await Run(() => { low |= above.Any(u => u.Inside == 0 && !u.Up); return tower.Crew.Count == 5; }, 600) && !low, $"vom Wehrgang geradewegs hinein ({Where(above)})");
                await Look("323-besetzt", 13.5f, 21.5f, 7); await View(13, 20, 14); var late = U(Kind.Archer, 15, 18, m.Me); await Run(() => false, 2); Pick(late); said = await Ask(On(tower, 1.2f)); Check(said == "Voll besetzt  5/5", $"ist kein Platz mehr, sagt er es: „{said}“"); w.Kill(late, -1); await Run(() => false, 2);
                // Karten: auf die Mauer, wieder in den Turm
                await Click(On(tower, 1.6f)); Check(m.Selection.Count == 1 && m.Selection[0] == tower, "der Turm ist gewählt"); var all = below.Concat(above).ToArray(); await Shot("324-karten"); await Tap(m.Hud.KeyOf("Auf die\nMauer")); await Run(() => all.Count(u => u.Inside == 0) == 2, 200); await Look("325-hinaus", 13.5f, 22, 6, CameraRig.Upright + 25); low = false;
                Check(await Run(() => { low |= all.Any(u => u.Inside == 0 && !u.Up); return tower.Crew.Count == 0 && all.All(u => u.Order == Order.Idle); }, 600) && !low, $"„Auf die Mauer“: alle oben auf dem Wehrgang ({Where(all)})"); await Look("326-auf-der-mauer", 13.5f, 22, 9, CameraRig.Upright + 20);
                await View(13, 20, 14); Pick(all); await Frames(2); await Shot("327-truppe"); await Tap(m.Hud.KeyOf("Turm\nbesetzen")); Check(await Run(() => tower.Crew.Count == 5, 900), "„Turm besetzen“ schickt die Truppe in den nächsten Turm");
            }
            if (part is null or "" or "3")
            {
                var all = Enumerable.Range(0, 5).Select(i => U(i == 2 ? Kind.Crossbow : Kind.Archer, 11.5f + i, 20.6f, m.Me)).ToArray(); await Run(() => false, 2); m.Client.Issue(new Command { Type = Cmd.Board, Ids = all.Select(u => u.Id).ToArray(), Target = tower.Id }); Check(await Run(() => tower.Crew.Count == 5, 900), "fünf Schützen im Turm"); string said; await View(13, 20, 14);
                // Rechtsklick vom Turm auf ein Mauerstück
                await View(11, 21.5f, 14); await Click(On(tower, 1.6f)); Check(m.Selection.Count == 1 && m.Selection[0] == tower, "der Turm ist wieder gewählt"); said = await Ask(Wall(8.5f, 22.5f)); Check(said == "Besatzung hierher", $"Turm gewählt, Zeiger auf der Mauer: „{said}“"); await Click(Wall(8.5f, 22.5f), MouseButton.Right); Check(await Run(() => tower.Crew.Count == 0 && all.All(u => u.Order == Order.Idle), 900) && all.All(u => u.Up && u.X / F - ox < 12), $"die Besatzung geht dorthin ({Where(all)})");
                // Die Feste: von der Mauer hinein, unten wieder hinaus
                await View(20, 14, 16); Pick(all); said = await Ask(On(fort, 1.2f)); Check(said == "Besetzen  0/12", $"Feste: „{said}“"); await Click(On(fort, 1.2f), MouseButton.Right); Check(await Run(() => fort.Crew.Count == 5, 2400), $"quer über die Mauer in die Feste ({Where(all)})"); await Look("328-feste", 20, 13, 12); await View(20, 14, 16); await Click(On(fort, 1.2f)); await Tap(m.Hud.KeyOf("Alle\nheraus")); await Run(() => fort.Crew.Count == 2, 300); await Look("329-tor", 20, 14, 8, CameraRig.Upright + 90); Check(await Run(() => fort.Crew.Count == 0 && all.All(u => u.Order == Order.Idle), 600) && all.All(u => !u.Up && u.X / F - ox < 20 && u.Y / F - oy > 6), $"unten in den Hof hinaus ({Where(all)})");
                await View(8, 14, 14); Pick(all); said = await Ask(Wall(5.5f, 14.5f)); Check(said == "Auf den Wehrgang", $"Zeiger auf einer Mauer mit Aufgang: „{said}“"); var lone = B(Kind.Wall, 12, 14, m.Me); await Run(() => false, 2); await View(12, 15, 14); said = await Ask(Wall(12.5f, 14.5f)); Check(said != null && said.StartsWith("Kein Aufgang"), $"Mauer ohne Aufgang: „{said}“");
            }
            if (part is null or "" or "2")
            {
                // Ein Turm in der Lücke: Die Vorschau zeigt schon, wie der Wehrgang anschließt
                var men = new[] { U(Kind.Settler, 10, 19, m.Me), U(Kind.Settler, 11, 19, m.Me), U(Kind.Settler, 12, 19, m.Me), U(Kind.Settler, 9, 19, m.Me) }; w.Players[m.Me].Stock[1] = w.Players[m.Me].Stock[2] = w.Players[m.Me].Stock[3] = 2000; await Run(() => false, 3); if (part != "2") { w.Kill(At(9, 22), -1); await Run(() => false, 3); }
                await View(10, 20.5f, 11); Pick(men); m.BeginPlace(Kind.Tower); m.Rig.Ground(Vector2.Zero, out _); m.Rig.Project(m.View.Over(ox + 9.5f, oy + 22.5f, 0), out var gap); await Hover(gap / Ui.Scale); await Until(() => false, .5f); Check(m.Placing == Kind.Tower && m.TurnHint != null && m.TurnHint.Contains("Wehrgang"), $"Vorschau: „{m.TurnHint}“"); await Shot("330-vorschau");
                await Click(gap); await Run(() => At(9, 22) != null, 20); var fresh = At(9, 22); Check(fresh != null && fresh.Kind == Kind.Tower, "der Turm steht in der Lücke"); if (fresh != null) { Check(await Run(() => fresh.Built, 2400) && await Run(() => fresh.Door >= 0, 60) && fresh.Door == 3, $"fertig, die Tür liegt zum Hof ({fresh.Door})"); await Look("331-fertig", 9.5f, 21.5f, 9, CameraRig.Upright + 20); }
                // Geräte ausbessern
                var gear = new[] { U(Kind.Catapult, 12.9f, 12.6f, m.Me), U(Kind.Ram, 12, 17, m.Me), U(Kind.Cannon, 15, 17, m.Me), U(Kind.SiegeTower, 17.5f, 15, m.Me), U(Kind.BoltThrower, 16, 12.5f, m.Me) }; foreach (var g in gear) g.Hp = g.MaxHp / 3; for (int i = 0; i < 4; i++) { men[i].X = (int)((ox + 11 + i) * F); men[i].Y = (int)((oy + 14.8f) * F); } var more = Enumerable.Range(0, 5).Select(i => U(Kind.Settler, 10 + i * 1.6f, 15.2f, m.Me)).ToArray(); var hands = men.Concat(more).ToArray(); await Run(() => false, 3); await View(13, 15, 14);
                Pick(hands[4], hands[5]); string said = await Ask(On(gear[1], .6f)); Check(said == "Ausbessern: 47 Holz, 17 Silber", $"Hinweis am beschädigten Rammbock: „{said}“"); await Shot("332-hinweis-geraet"); await Click(On(gear[1], .6f), MouseButton.Right);
                Pick(hands[0], hands[6]); await Click(On(gear[2], .5f), MouseButton.Right); Pick(hands[1], hands[7], hands[8]); await Click(On(gear[3], 1f), MouseButton.Right); Pick(hands[2]); await Click(On(gear[4], .4f), MouseButton.Right); Pick(hands[3]); await Click(On(gear[0], .5f), MouseButton.Right); Pick();
                var busy = new HashSet<int>(); Check(await Run(() => { foreach (var u in hands) if (u.Order == Order.Repair && u.Working) busy.Add(u.Id); return busy.Count == hands.Length; }, 300), $"alle sind am Werk ({string.Join(" ", hands.Select(u => u.Order + (busy.Contains(u.Id) ? "*" : "")))})"); m.Client.Paused = false; await Until(() => false, 1.2f); m.Client.Paused = true; await Look("333-ausbessern", 13.5f, 15, 9); await Look("334-turm", 17, 15, 6, CameraRig.Upright + 40); await Look("335-ramme", 13, 17, 6, CameraRig.Upright - 40); await Look("336-steinwerfer", 13, 12.8f, 5); int[] hp = gear.Select(g => g.Hp).ToArray(); Check(await Run(() => gear.All(g => g.Hp == g.MaxHp), 1800), $"alles wieder heil (vorher {string.Join(" ", hp)})");
            }
        }
    }
}
