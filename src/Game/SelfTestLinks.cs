using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probelauf „anschluss“: Wachturm und Feste in der Mauerlinie, bemannt mit echten Mausklicks von unten und vom Wehrgang aus.</summary>
    sealed partial class SelfTest
    {
        async Task Links()
        {
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; int foe = m.Me == 1 ? 2 : 1; foreach (int p in new[] { m.Me, foe }) w.Players[p].Era = 3; w.Players[foe].IsAi = false; var (ox, oy) = Cleared(w, 30); const float F = 1024;
            Entity B(Kind k, int x, int y, int owner) { var b = w.CanPlace(owner, k, ox + x, oy + y) ? w.AddBuilding(k, owner, ox + x, oy + y, true) : null; if (b == null) GD.Print($"  Info: {k} passt nicht auf {x}|{y}"); return b; }
            Entity U(Kind k, float x, float y, int owner, bool up = false) { var u = w.AddUnit(k, owner, (int)((ox + x) * F), (int)((oy + y) * F)); u.Up = up; return u; }
            async Task Look(string name, float x, float y, float zoom, float yaw = CameraRig.Upright) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(8); await Shot(name); }
            async Task<bool> Run(Func<bool> until, int ticks) { m.Client.Paused = false; m.Client.Speed = 3; int t0 = w.Tick; RenderingServer.RenderLoopEnabled = false; await Until(() => until() || w.Tick >= t0 + ticks, 60); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Speed = 1; m.Client.Paused = true; await Frames(2); return until(); }
            void Pick(IEnumerable<Entity> l) { m.Selection.Clear(); m.Selection.AddRange(l); }

            // Ring aus Mauern: Wachtürme an den Ecken und in der Linie, die Feste in der Ostmauer, eine Treppe im Süden
            foreach (var (x, y) in new[] { (5, 5), (5, 22), (22, 5), (13, 22) }) B(Kind.Tower, x, y, m.Me); var fort = B(Kind.Fortress, 20, 12, m.Me); B(Kind.Stair, 9, 21, m.Me);
            for (int i = 5; i < 23; i++) { if (w.Occ[(oy + 22) * w.Size + ox + i] == 0) B(Kind.Wall, i, 22, m.Me); if (w.Occ[(oy + 5) * w.Size + ox + i] == 0) B(Kind.Wall, i, 5, m.Me); if (w.Occ[(oy + i) * w.Size + ox + 5] == 0) B(Kind.Wall, 5, i, m.Me); if (w.Occ[(oy + i) * w.Size + ox + 22] == 0) B(Kind.Wall, 22, i, m.Me); }
            var tower = w.Get(w.Occ[(oy + 22) * w.Size + ox + 13]);
            foreach (float h in new[] { .3f, 1f, 1.6f, 2.2f, 2.7f })
            {
                var below = Enumerable.Range(0, 3).Select(i => U(Kind.Archer, 12 + i * .8f, 17.5f, m.Me)).ToArray(); var above = Enumerable.Range(0, 2).Select(i => U(Kind.Archer, 9.5f + i, 22.5f, m.Me, true)).ToArray(); await Run(() => false, 3); m.Rig.JumpTo(ox + 13, oy + 20); m.Rig.Zoom(14); m.Rig.Yaw = CameraRig.Upright; await Frames(6);
                Pick(below); await Click(On(tower, h), MouseButton.Right); await Run(() => below.All(u => u.Order != Order.Idle), 30); GD.Print($"  Info: Klick auf Höhe {h}: unten {string.Join(" ", below.Select(u => u.Order))}");
                Pick(above); await Click(On(tower, h), MouseButton.Right); await Run(() => above.All(u => u.Order != Order.Idle), 30); GD.Print($"  Info: Klick auf Höhe {h}: oben {string.Join(" ", above.Select(u => u.Order))}");
                if (h == .3f) await Look("300-klick", 13, 20, 14);
                await Run(() => tower.Crew.Count == 5, 900); GD.Print($"  Info: im Turm {tower.Crew.Count}, unten {string.Join(" ", below.Select(u => u.Order + (u.Up ? "^" : "") + (u.Inside != 0 ? "#" : "")))}, oben {string.Join(" ", above.Select(u => u.Order + (u.Up ? "^" : "") + (u.Inside != 0 ? "#" : "")))}"); if (h == .3f) await Look("301-besetzt", 13, 20, 9);
                foreach (var u in below.Concat(above)) u.Hp = 0; w.Execute(new Command { Type = Cmd.Delete, Player = (byte)m.Me, Ids = below.Concat(above).Select(u => u.Id).ToArray() }); foreach (var u in tower.Crew) u.Dead = true; tower.Crew.Clear(); await Run(() => false, 4);
            }
            foreach (float h in new[] { .3f, 1.2f, 2.2f, 3f })
            {
                var below = Enumerable.Range(0, 3).Select(i => U(Kind.Archer, 16, 12 + i * .8f, m.Me)).ToArray(); var above = Enumerable.Range(0, 2).Select(i => U(Kind.Archer, 22.5f, 9 + i, m.Me, true)).ToArray(); await Run(() => false, 3); m.Rig.JumpTo(ox + 20, oy + 13); m.Rig.Zoom(16); m.Rig.Yaw = CameraRig.Upright; await Frames(6);
                Pick(below); await Click(On(fort, h), MouseButton.Right); await Run(() => below.All(u => u.Order != Order.Idle), 30); GD.Print($"  Info: Feste, Klick auf Höhe {h}: unten {string.Join(" ", below.Select(u => u.Order))}");
                Pick(above); await Click(On(fort, h), MouseButton.Right); await Run(() => above.All(u => u.Order != Order.Idle), 30); GD.Print($"  Info: Feste, Klick auf Höhe {h}: oben {string.Join(" ", above.Select(u => u.Order))}");
                await Run(() => fort.Crew.Count == 5, 1400); GD.Print($"  Info: in der Feste {fort.Crew.Count}, oben {string.Join(" ", above.Select(u => u.Order + (u.Up ? "^" : "") + (u.Inside != 0 ? "#" : "")))}"); if (h == .3f) await Look("302-feste", 20, 13, 12);
                foreach (var u in below.Concat(above)) u.Hp = 0; w.Execute(new Command { Type = Cmd.Delete, Player = (byte)m.Me, Ids = below.Concat(above).Select(u => u.Id).ToArray() }); foreach (var u in fort.Crew) u.Dead = true; fort.Crew.Clear(); await Run(() => false, 4);
            }
            await Look("303-ecke", 7, 7, 8); await Look("304-uebergang", 13, 21, 6, 30); await Look("305-feste-mauer", 21, 11, 7, 60);
        }
    }
}
