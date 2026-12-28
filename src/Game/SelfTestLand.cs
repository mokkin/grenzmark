using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probelauf „ufer“: Uferlinie aus der Nähe, Leute direkt am Wasser und eine Schafherde beim Weiden. „land“: Ansichten der Landschaft einer kleinen Karte.</summary>
    sealed partial class SelfTest
    {
        async Task Views()
        {
            lazy = true; RenderingServer.RenderLoopEnabled = false; Options.Detail = OS.GetEnvironment("DETAIL") is string de && de != "" ? de.ToInt() : 2; void Clock(string what) => GD.Print($"  Zeit: {what} nach {Time.GetTicksMsec() / 1000f:0.0} s"); Clock("Start");
            int kind = OS.GetEnvironment("KARTE") is string k && k != "" ? k.ToInt() : 0; var s = new GameSetup { Seed = 11, Map = (MapType)kind, PointLimit = 0 }; for (int i = 0; i < GameSetup.MaxPlayers; i++) s.Slots[i] = new Slot { Type = SlotType.Closed, Team = (byte)i };
            s.Slots[0] = new Slot { Type = SlotType.Human }; s.Slots[1] = new Slot { Type = SlotType.Ai, Name = "Computer 2", Team = 1, Faction = Faction.Normannen, AiLevel = 0 }; App.I.StartSolo(s); await Until(() => App.I.Match != null, 20); Clock("Partie");
            var m = App.I.Match; var w = m.W; int n = w.Size; m.View.Vision.RevealAll = true; Sky.Fixed = OS.GetEnvironment("STUNDE") is string h && h != "" ? h.ToFloat() : Sky.Noon; App.Clean = true; m.Log.Clear(); int t0 = w.Tick; await Until(() => w.Tick > t0 + 30, 10); m.Client.Paused = true; Clock("Takte");
            int sx = w.Players[m.Me].StartX, sy = w.Players[m.Me].StartY;
            // Je Ansicht die Stelle, um die herum am meisten von dem steht, was sie zeigen soll
            (float, float) Find(System.Func<int, int, int> score, int reach) { int best = -1, bx = sx, by = sy; for (int y = 8; y < n - 8; y += 2) for (int x = 8; x < n - 8; x += 2) { int c = 0; for (int b = -reach; b <= reach; b++) for (int a = -reach; a <= reach; a++) if (w.InMap(x + a, y + b)) c += score(x + a, y + b); if (c > best) { best = c; bx = x; by = y; } } return (bx, by); }
            bool Tree(int x, int y) => w.Get(w.Occ[y * n + x])?.Kind == Kind.Tree; bool Wet(int x, int y) => w.Ground[y * n + x] == Ground.Water; int Edge(int x, int y) => Tree(x, y) ? x % 2 * 2 : w.Occ[y * n + x] == 0 && !Wet(x, y) ? y % 2 * 2 : 0;
            var wood = Find((x, y) => Tree(x, y) ? 1 : 0, 6); var rim = Find((x, y) => { int trees = 0; for (int i = 0; i < 4; i++) { int a = x + (i & 1) * 2, b = y + (i >> 1) * 2; if (w.InMap(a, b) && Tree(a, b)) trees++; } return trees is 1 or 2 ? 1 : 0; }, 5); var bank = Find((x, y) => Wet(x, y) && w.InMap(x + 2, y + 2) && !Wet(x + 2, y + 2) ? 1 : 0, 6);
            async Task Look(string name, (float x, float y) at, float zoom, float yaw = 0) { if (!Wants(name)) return; m.Rig.JumpTo(at.x, at.y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(2); await Shot(name, 2); Clock(name); }
            if (Film > 0)
            {
                // Drei Reiter traben an der Schafherde vorbei auf das Rotwild zu, das vor ihnen flieht
                var game = new Vector2(); int count = 0; foreach (var a in w.Animals) if (a.Kind == Kind.Deer && new Vector2(a.X * Util.F - sx, a.Y * Util.F - sy).Length() < 18) { game += new Vector2(a.X, a.Y) * Util.F; count++; } game = count > 0 ? game / count : new(sx + 12, sy + 6);
                int nr = 0; foreach (var kind2 in new[] { Kind.Scout, Kind.Rider, Kind.Lancer }) { var u = w.AddUnit(kind2, m.Me, (int)((sx + 2.6f - nr * 1.3f) * 1024), (int)((sy + 5 + nr % 2 * .9f) * 1024)); u.Course = 0; w.Execute(new Command { Type = Cmd.Move, Player = (byte)m.Me, Ids = new[] { u.Id }, X = (int)((game.X + 3.5f - nr * 1.2f) * 1024), Y = (int)((game.Y + nr % 2 * 1.2f) * 1024) }); nr++; }
                await Reel("weide", 7.6f, new(sx + 3.6f, sy + 5.6f, 10.5f, -12), new(game.X + 1.8f, game.Y + .2f, 9, 10)); return;
            }
            await Look("l1-dorf", (sx, sy), 24); await Look("l2-waldrand", rim, 24); await Look("l3-waldrand-nah", rim, 11); await Look("l4-wald", wood, 24, 40); await Look("l5-ufer", bank, 18); await Look("l6-weit", (sx + 6, sy + 6), 42); await Look("l7-boden", (sx + 5, sy + 5), 9); App.Clean = false;
        }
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
            // Landspitzen sind abgerundet: Wer ganz außen steht, bekommt nasse Schuhe, mehr nicht
            float low = 9, feet = 9; foreach (var u in line) { low = Mathf.Min(low, m.View.Land.Height(u.X * Util.F, u.Y * Util.F)); feet = Mathf.Min(feet, m.View.PosOf(u, 1).Y); }
            Check(line.Count > 2 && feet > Terrain.WaterLevel - .05f && low > Terrain.WaterLevel - .2f, $"{line.Count} Leute dicht am Wasser stehen höchstens knöcheltief: Füße bei {feet:0.00}, Boden bei {low:0.00} (Wasser {Terrain.WaterLevel:0.00})");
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
