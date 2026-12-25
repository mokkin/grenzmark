using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probelauf „ufer“: Uferlinie aus der Nähe, Leute direkt am Wasser und eine Schafherde beim Weiden.</summary>
    sealed partial class SelfTest
    {
        async Task Shore()
        {
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; App.Clean = true; m.Log.Clear(); int n = w.Size;
            bool Wet(int x, int y) => w.InMap(x, y) && w.Ground[y * n + x] == Ground.Water;
            // Ein Uferstück mit viel Wasser und freiem Land davor, möglichst mitten auf der Karte
            int bx = -1, by = -1, best = -9999; for (int y = 10; y < n - 10; y++) for (int x = 10; x < n - 10; x++)
                {
                    if (Wet(x, y)) continue; int wet = 0, busy = 0; for (int b = -4; b <= 4; b++) for (int a = -4; a <= 4; a++) { if (Wet(x + a, y + b)) wet++; if (w.Occ[(y + b) * n + x + a] != 0) busy++; }
                    int score = -System.Math.Abs(wet - 34) * 3 - busy * 2 - (System.Math.Abs(x - n / 2) + System.Math.Abs(y - n / 2)) / 12; if (score > best) { best = score; bx = x; by = y; }
                }
            var line = new List<Entity>(); for (int y = by - 7; y <= by + 7; y++) for (int x = bx - 7; x <= bx + 7; x++)
                {
                    if (Wet(x, y) || !w.Paths.Passable(x, y, -1) || !(Wet(x + 1, y) || Wet(x - 1, y) || Wet(x, y + 1) || Wet(x, y - 1)) || (x + y) % 2 != 0) continue;
                    // so dicht ans Wasser gestellt, wie das Feld es zulässt
                    float px = Wet(x + 1, y) ? .95f : Wet(x - 1, y) ? .05f : .5f, py = Wet(x, y + 1) ? .95f : Wet(x, y - 1) ? .05f : .5f; line.Add(w.AddUnit(line.Count % 3 == 0 ? Kind.Swordsman : Kind.Settler, m.Me, (int)((x + px) * 1024), (int)((y + py) * 1024)));
                }
            // Der Nebel lichtet sich erst mit dem nächsten Takt
            m.Client.Paused = false; int begun = w.Tick; await Until(() => w.Tick > begun + 2, 10); m.Client.Paused = true;
            m.Selection.Clear(); m.Rig.JumpTo(bx, by); m.Rig.Zoom(24); await Frames(10); await Shot("80-ufer"); m.Rig.Zoom(12); await Frames(4); await Shot("81-ufer-nah"); m.Rig.Zoom(7); await Frames(4); await Shot("82-ufer-leute");
            float low = 9; foreach (var u in line) low = Mathf.Min(low, m.View.Land.Height(u.X * Util.F, u.Y * Util.F)); Check(line.Count > 2 && low > Terrain.WaterLevel, $"{line.Count} Leute dicht am Wasser stehen trocken: tiefster Punkt {low:0.00} (Wasser {Terrain.WaterLevel:0.00})");
            // Herde: mehrere Bilder nacheinander, dazwischen läuft die Partie
            Entity sheep = null; float d = 1e9f; foreach (var a in w.Animals) if (a.Kind == Kind.Sheep) { float q = new Vector2(a.X * Util.F - w.Players[m.Me].StartX, a.Y * Util.F - w.Players[m.Me].StartY).Length(); if (q < d) { d = q; sheep = a; } }
            var c = new Vector2(); int k = 0; foreach (var a in w.Animals) if (a.Kind == Kind.Sheep && FMath.Dist(a.X, a.Y, sheep.X, sheep.Y) < 6000) { c += new Vector2(a.X, a.Y) * Util.F; k++; } c /= k;
            foreach (var u in w.Units.ToArray()) if (u.Owner == m.Me && u.Kind == Kind.Settler && !line.Contains(u) && k-- > 1) w.Execute(new Command { Type = Cmd.Move, Player = (byte)m.Me, Ids = new[] { u.Id }, X = (int)(c.X * 1024), Y = (int)(c.Y * 1024) });
            for (int i = 0; i < 2; i++) { m.Rig.JumpTo(c.X, c.Y); m.Rig.Zoom(11); await Frames(4); await Shot("83-herde-" + i); m.Client.Paused = false; m.Client.Speed = 3; int t0 = w.Tick; RenderingServer.RenderLoopEnabled = false; await Until(() => w.Tick >= t0 + 60, 30); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Speed = 1; m.Client.Paused = true; }
            // Ein Trupp zieht mitten hindurch: Die Herde macht Platz. Er kommt von der Seite, auf der am meisten frei ist
            Vector2 Spot(Vector2 dir, int i, float ahead) => c + dir * ahead + new Vector2(-dir.Y, dir.X) * (i % 3 * 1.1f - 1.1f); bool Free(Vector2 p) => p.X > 0 && p.Y > 0 && w.Paths.Passable((int)p.X, (int)p.Y, -1);
            var way = Vector2.Right; int room = -1; foreach (var dir in new[] { Vector2.Right, Vector2.Left, Vector2.Up, Vector2.Down }) { int free = 0; for (int i = 0; i < 8; i++) { bool ok = true; for (float a = -5.5f - i / 3 * 1.1f; ok && a <= 7; a += .5f) ok = Free(Spot(dir, i, a)); if (ok) free++; } if (free > room) { room = free; way = dir; } }
            var troop = new List<Entity>(); for (int i = 0; i < 8; i++) { var p = Spot(way, i, -5.5f - i / 3 * 1.1f); if (Free(p)) troop.Add(w.AddUnit(i < 6 ? Kind.Swordsman : Kind.Rider, m.Me, (int)(p.X * 1024), (int)(p.Y * 1024))); }
            foreach (var u in troop) w.Execute(new Command { Type = Cmd.Move, Player = (byte)m.Me, Ids = new[] { u.Id }, X = u.X + (int)(way.X * 12.5f * 1024), Y = u.Y + (int)(way.Y * 12.5f * 1024) });
            int least = int.MaxValue, shot = 0; void Gap() { foreach (var u in troop) foreach (var a in w.Animals) if (a.Hp > 0) least = Mathf.Min(least, FMath.Dist(u.X, u.Y, a.X, a.Y)); }
            m.Client.Ticked += Gap; foreach (int ticks in new[] { 70, 35, 35, 35, 60 }) { m.Client.Paused = false; int t0 = w.Tick; RenderingServer.RenderLoopEnabled = false; await Until(() => w.Tick >= t0 + ticks, 30); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Paused = true; await Frames(3); await Shot("84-durchzug-" + shot++); }
            m.Client.Ticked -= Gap; Check(troop.Count > 4 && least > 300, $"{troop.Count} Leute ziehen durch die Herde, kleinster Abstand {least / 1024f:0.00} Felder");
            App.Clean = false;
        }
    }
}
