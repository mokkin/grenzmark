using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Burgbau des Computergegners: ein Ring um die Siedlung, der Kartenrand, Wasser und Wald als Hindernis mitnutzt.
    /// Zuerst die Tore, dann Mauer oder Palisade, danach Bastion an der Ecke, Treppen, Schützen auf dem Wehrgang und Feuerkörbe.
    /// </summary>
    sealed partial class Ai
    {
        /// <summary>Abstand des Rings von der Markthalle; Seiten, die näher als <see cref="Edge"/> am Kartenrand lägen, entfallen.</summary>
        const int RingR = 14, Edge = 5;
        bool planned; int ringStone;
        readonly List<(int x, int y, int dx, int dy)> ring = new List<(int, int, int, int)>();     // Mauerfelder mit Richtung nach innen, in Laufrichtung
        readonly List<(int x, int y)> gates = new List<(int, int)>(), corners = new List<(int, int)>(), posterns = new List<(int, int)>();
        readonly HashSet<int> reserved = new HashSet<int>();
        readonly List<int> posted = new List<int>();     // Schützen, die auf der Mauer Wache halten
        readonly List<Entity> guards = new List<Entity>();

        static bool Ringwork(Kind k) => k == Kind.Wall || k == Kind.Palisade || k == Kind.Gate || k == Kind.Stair || k == Kind.Bastion || k == Kind.Brazier;
        bool OnRing(int x, int y) => reserved.Contains(y * w.Size + x);

        void Plan()
        {
            planned = true; if (S.Castle == 0) return; int n = w.Size;
            int x0 = P.StartX - RingR, x1 = P.StartX + RingR, y0 = P.StartY - RingR, y1 = P.StartY + RingR;
            bool west = x0 >= Edge && Inland(x0, y0, x0, y1, -1, 0), east = x1 < n - Edge && Inland(x1, y0, x1, y1, 1, 0), south = y0 >= Edge && Inland(x0, y0, x1, y0, 0, -1), north = y1 < n - Edge && Inland(x0, y1, x1, y1, 0, 1);
            if (!west) x0 = 0; if (!east) x1 = n - 1; if (!south) y0 = 0; if (!north) y1 = n - 1;
            var cells = new List<(int x, int y, int dx, int dy)>();
            if (south) for (int x = x0; x <= x1; x++) cells.Add((x, y0, 0, 1));
            if (east) for (int y = y0 + (south ? 1 : 0); y <= y1; y++) cells.Add((x1, y, -1, 0));
            if (north) for (int x = x1 - (east ? 1 : 0); x >= x0; x--) cells.Add((x, y1, 0, -1));
            if (west) for (int y = y1 - (north ? 1 : 0); y >= y0 + (south ? 1 : 0); y--) cells.Add((x0, y, 1, 0));
            var line = new HashSet<int>(); foreach (var c in cells) line.Add(c.y * n + c.x);

            // Von der Kartenmitte aus erreichbar, ohne den Ring zu queren? Und von der Halle aus? Nur dort nützt ein Tor.
            int ox = n / 2, oy = n / 2; if (Naval) { ox = -1; foreach (var p in w.Players) if (p.Active && p != P && w.IsleAt(p.StartX, p.StartY) == isle) { ox = p.StartX; oy = p.StartY + 3; } if (ox < 0) return; }
            var outside = Flood(ox, oy, line); var inside = Flood(P.StartX, P.StartY + 3, line); if (outside.Contains((P.StartY + 3) * n + P.StartX)) return;
            bool Fits(int i) { var c = cells[i]; for (int s = 1; s <= 2; s++) if (!inside.Contains((c.y + c.dy * s) * n + c.x + c.dx * s) || !outside.Contains((c.y - c.dy * s) * n + c.x - c.dx * s)) return false; int o = w.Occ[c.y * n + c.x]; return o == 0 && w.Ground[c.y * n + c.x] != Ground.Water; }
            foreach (var (dx, dy) in new[] { (0, 1), (-1, 0), (0, -1), (1, 0) })
                foreach (int want in S.Castle > 1 ? new[] { -6, 5 } : new[] { 2 })
                {
                    int best = -1, bd = int.MaxValue;
                    for (int i = 0; i + 1 < cells.Count; i++)
                    {
                        var c = cells[i]; var e = cells[i + 1]; if (c.dx != dx || c.dy != dy || e.dx != dx || e.dy != dy || !Fits(i) || !Fits(i + 1)) continue;
                        // Zur Kartenmitte hin versetzt, aber mit Abstand zur Ecke
                        int along = dx == 0 ? c.x - P.StartX : c.y - P.StartY, mid = dx == 0 ? n / 2 - P.StartX : n / 2 - P.StartY, d = Math.Abs(along - (mid < 0 ? -want : want));
                        if (Math.Abs(along) > RingR - 4 || gates.Contains((c.x, c.y)) || gates.Contains((e.x, e.y))) continue; if (d < bd) { bd = d; best = i; }
                    }
                    if (best >= 0) { gates.Add((cells[best].x, cells[best].y)); gates.Add((cells[best + 1].x, cells[best + 1].y)); }
                }
            if (gates.Count == 0) return;
            // Vor und hinter den Toren bleibt der Weg frei
            foreach (var c in cells) if (gates.Contains((c.x, c.y))) for (int s = -3; s <= 3; s++) { int x = c.x + c.dx * s, y = c.y + c.dy * s; if (w.InMap(x, y)) reserved.Add(y * n + x); }
            if (S.Castle > 1)
                foreach (var (cx, cy, on) in new[] { (x0, y0, west && south), (x1 - 1, y0, east && south), (x1 - 1, y1 - 1, east && north), (x0, y1 - 1, west && north) })
                    if (on) corners.Add((cx, cy));
            ring.AddRange(cells); foreach (int t in line) reserved.Add(t); foreach (var (x, y) in corners) for (int i = 0; i < 4; i++) reserved.Add((y + i / 2) * n + x + i % 2);
        }
        /// <summary>Seekarten: Liegt jenseits dieser Seite des Rings noch genug Land? Wenn nicht, übernimmt das Meer den Schutz.</summary>
        bool Inland(int x0, int y0, int x1, int y1, int ox, int oy)
        {
            if (!Naval) return true; int dry = 0, all = 0;
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { all++; bool land = true; for (int s = 0; s <= 6 && land; s += 2) land = w.IsleAt(x + ox * s, y + oy * s) != 0; if (land) dry++; }
            return dry * 2 > all;
        }
        HashSet<int> Flood(int x, int y, HashSet<int> wall)
        {
            int n = w.Size; var seen = new HashSet<int>(); var todo = new Queue<int>(); void Go(int a, int b) { int t = b * n + a; if (a < 0 || b < 0 || a >= n || b >= n || wall.Contains(t) || w.Block[t] == 1 || !seen.Add(t)) return; todo.Enqueue(t); }
            for (int r = 0; r < 6 && todo.Count == 0; r++) for (int b = y - r; b <= y + r; b++) for (int a = x - r; a <= x + r; a++) Go(a, b);
            while (todo.Count > 0) { int t = todo.Dequeue(), a = t % n, b = t / n; Go(a + 1, b); Go(a - 1, b); Go(a, b + 1); Go(a, b - 1); }
            return seen;
        }
        Entity At(int x, int y) => w.InMap(x, y) ? w.Get(w.Occ[y * w.Size + x]) : null;
        bool Holds(int x, int y, Kind k) { var b = At(x, y); return b != null && b.Kind == k && b.Owner == P.Id && b.Built; }

        /// <summary>Fehlt am Ring noch Stein? Dann schickt die Wirtschaft mehr Leute in den Bruch.</summary>
        bool WantsStone => ringStone > 0;

        /// <summary>
        /// Hat der Ring zusammen mit Wald, Wasser oder Gebäuden jemanden eingeschlossen? Dann weicht das nächste Mauerstück,
        /// das ins Freie führt, einer Schlupfpforte.
        /// </summary>
        void Rescue()
        {
            int n = w.Size; HashSet<int> Area(int x, int y, int near)
            {
                var seen = new HashSet<int>(); var todo = new Queue<int>(); void Go(int a, int b) { int t = b * n + a; if (a < 0 || b < 0 || a >= n || b >= n || w.Block[t] != 0 && w.Block[t] != 10 + P.Team || !seen.Add(t)) return; todo.Enqueue(t); }
                for (int r = 0; r <= near && todo.Count == 0; r++) for (int b = y - r; b <= y + r; b++) for (int a = x - r; a <= x + r; a++) Go(a, b);
                while (todo.Count > 0) { int t = todo.Dequeue(), a = t % n, b = t / n; Go(a + 1, b); Go(a - 1, b); Go(a, b + 1); Go(a, b - 1); } return seen;
            }
            // Frei ist, wer zur Markthalle kommt; durch die eigenen Tore geht es auch nach draußen
            var free = Area(P.StartX, P.StartY + 3, 6); if (free.Count < 50) return;
            foreach (var list in new[] { workers, army })
                foreach (var u in list)
                {
                    if (u.Up || u.Climb != 0 || free.Contains((u.Y >> 10) * n + (u.X >> 10))) continue; var cell = Area(u.X >> 10, u.Y >> 10, 0); Entity best = null; int bd = int.MaxValue;
                    foreach (var c in ring)
                    {
                        var b = At(c.x, c.y); if (b == null || b.Owner != P.Id || b.Kind != Kind.Wall && b.Kind != Kind.Palisade || Corner(c.x, c.y)) continue; int a = (c.y + c.dy) * n + c.x + c.dx, o = (c.y - c.dy) * n + c.x - c.dx;
                        if (!(cell.Contains(a) && free.Contains(o)) && !(cell.Contains(o) && free.Contains(a))) continue; int d = FMath.Dist(u.X, u.Y, b.X, b.Y); if (d < bd) { bd = d; best = b; }
                    }
                    if (best == null) continue; posterns.Add((best.TX, best.TY)); Do(Cmd.Delete, best); return;
                }
        }

        /// <summary>Baut am Ring weiter, mit wenigen Siedlern zugleich und nur aus Überschüssen.</summary>
        void Castle()
        {
            if (!planned) Plan(); if (ring.Count == 0) return; if (w.Tick / S.Interval % (240 / S.Interval) == 0) Rescue();
            bool stone = S.Castle > 1; ringStone = 0; if (P.Era < 2 || danger || workers.Count < (stone ? 26 : 18) || army.Count < 8 || S.Clever && army.Count < foes) return;
            var sites = new List<Entity>(); foreach (var b in mine) if (!b.Built && Ringwork(b.Kind)) sites.Add(b);
            var crew = new List<Entity>(); foreach (var u in workers) if (u.Order == Order.Build) { var b = w.Get(u.Target); if (b != null && Ringwork(b.Kind)) crew.Add(u); }
            int hands = Math.Max(1, S.Sites - (stone ? 1 : 2));
            foreach (var b in sites) { if (crew.Count >= hands) break; bool manned = false; foreach (var u in crew) if (u.Target == b.Id) manned = true; if (manned) continue; var h = Builder(b.X, b.Y); if (h == null) break; Do(Cmd.Assist, h, b.Id); crew.Add(h); }
            int room = 3 * hands - sites.Count, home = w.RegionAt(P.StartX, P.StartY);

            bool Put(Kind k, int x, int y)
            {
                if (room <= 0 || !w.Borders(x, y, Defs.Get(k).Size, home)) return false; var cost = w.CostOf(P.Id, k); if (!w.CanPay(P.Id, cost) || !Spare(cost) || P.Stock[2] - cost[2] < (Modern && S.Learns && P.Era >= 2 && !Islands && Count(Kind.Tower) == 0 ? 120 : 30) && cost[2] > 0 || P.Stock[1] - cost[1] < (stone ? 15 : 8) && cost[1] > 0) { room = 0; return false; }
                Entity h = null; int bd = int.MaxValue; if (crew.Count >= hands) { foreach (var u in crew) { int d = FMath.Dist(u.X, u.Y, x * One, y * One); if (d < bd) { bd = d; h = u; } } } else h = Builder(x * One, y * One);
                if (h == null) { room = 0; return false; }
                w.Execute(new Command { Type = Cmd.Build, Player = (byte)P.Id, Ids = new[] { h.Id }, X = x, Y = y, Arg = (byte)k, Append = true }); if (!crew.Contains(h)) crew.Add(h); room--; return true;
            }
            foreach (var list in new[] { posterns, gates }) foreach (var (x, y) in list) if (w.CanPlace(P.Id, Kind.Gate, x, y)) { ringStone += 25; Put(Kind.Gate, x, y); }
            if (ringStone > 0) return;
            foreach (var c in ring)
            {
                if (gates.Contains((c.x, c.y)) || posterns.Contains((c.x, c.y)) || Corner(c.x, c.y) || !w.CanPlace(P.Id, Kind.Wall, c.x, c.y)) continue;
                // Eine Lücke im Dickicht, in die niemand hineinkommt, braucht keine Mauer; fällt ein Baum, wird sie nachgeholt
                if (w.RegionAt(c.x, c.y) != home) continue;
                if (stone) ringStone += 6; Put(stone ? Kind.Wall : Kind.Palisade, c.x, c.y);
            }
            foreach (var (x, y) in corners) if (w.CanPlace(P.Id, Kind.Bastion, x, y)) { ringStone += 170; if (ringStone == 170) Put(Kind.Bastion, x, y); }
            if (!stone || ringStone > 170) return;
            // Aufgänge neben den Toren, dann Licht für die Schützen
            for (int i = 0; i + 1 < gates.Count; i += 2) Stairs(gates[i].x, gates[i].y, Put);
            foreach (var (x, y) in corners) if (Holds(x, y, Kind.Bastion)) Basket(x, y, 2, Put);
            foreach (var b in mine) if (b.Kind == Kind.Tower && b.Built) { Basket(b.TX, b.TY, 1, Put); }
        }
        bool Corner(int x, int y) { foreach (var (cx, cy) in corners) if (x >= cx && y >= cy && x < cx + 2 && y < cy + 2) return true; return false; }
        void Stairs(int gx, int gy, Func<Kind, int, int, bool> put)
        {
            int best = -1, bd = 7;
            for (int i = 0; i < ring.Count; i++)
            {
                var c = ring[i]; int d = Math.Abs(c.x - gx) + Math.Abs(c.y - gy); if (d < 2 || d >= 7) continue;
                if (Holds(c.x + c.dx, c.y + c.dy, Kind.Stair) || At(c.x + c.dx, c.y + c.dy)?.Kind == Kind.Stair) return;
                if (d >= bd || !Holds(c.x, c.y, Kind.Wall) || At(c.x + 2 * c.dx, c.y + 2 * c.dy) != null || !w.CanPlace(P.Id, Kind.Stair, c.x + c.dx, c.y + c.dy)) continue; bd = d; best = i;
            }
            if (best >= 0) put(Kind.Stair, ring[best].x + ring[best].dx, ring[best].y + ring[best].dy);
        }
        void Basket(int tx, int ty, int size, Func<Kind, int, int, bool> put)
        {
            int bx = -1, by = -1, bd = int.MaxValue;
            for (int y = ty - 3; y < ty + size + 3; y++) for (int x = tx - 3; x < tx + size + 3; x++)
                {
                    var o = At(x, y); if (o != null && o.Kind == Kind.Brazier) return; if (OnRing(x, y) || !w.CanPlace(P.Id, Kind.Brazier, x, y)) continue;
                    // Nicht in Durchgänge stellen: ringsum muss Platz bleiben
                    bool tight = false; for (int i = 0; i < 9 && !tight; i++) { var q = At(x + i % 3 - 1, y + i / 3 - 1); tight = q != null && (q.Kind == Kind.Gate || q.Kind == Kind.Stair || !Ringwork(q.Kind) && q.Kind != Kind.Tower && q.IsBuilding); } if (tight) continue;
                    int d = FMath.Dist(x, y, P.StartX, P.StartY); if (d < bd) { bd = d; bx = x; by = y; }
                }
            if (bx >= 0) put(Kind.Brazier, bx, by);
        }

        /// <summary>Teilt Schützen als Wache auf dem Wehrgang ein. Sie gehören danach nicht mehr zum Feldheer.</summary>
        void Watch()
        {
            guards.Clear(); for (int i = posted.Count - 1; i >= 0; i--) { var u = w.Get(posted[i]); if (u == null || u.Dead) posted.RemoveAt(i); else guards.Add(u); }
            army.RemoveAll(u => posted.Contains(u.Id)); if (S.Castle < 2 || ring.Count == 0 || w.Tick / S.Interval % 8 != 0) return;
            var spots = new List<(int x, int y)>();
            foreach (var c in ring)
            {
                if (!Holds(c.x + c.dx, c.y + c.dy, Kind.Stair) || !Holds(c.x, c.y, Kind.Wall)) continue;
                foreach (int s in new[] { -1, 1, -2, 2 }) { int x = c.x + c.dy * s, y = c.y + c.dx * s; if (Holds(x, y, Kind.Wall) || Holds(x, y, Kind.Bastion)) spots.Add((x, y)); }
            }
            foreach (var u in guards) for (int i = 0; i < spots.Count; i++) if ((u.X >> 10) == spots[i].x && (u.Y >> 10) == spots[i].y || u.Order == Order.Move && (u.DestX >> 10) == spots[i].x && (u.DestY >> 10) == spots[i].y) { spots.RemoveAt(i); break; }
            foreach (var u in guards) if (u.Order == Order.Idle && !u.Up && spots.Count > 0) Send(u, spots);
            if (danger || spots.Count == 0 || guards.Count >= S.Guards || army.Count < 12) return;
            foreach (var u in army)
                if ((u.Order != Order.Attack || Modern && army.Count > 30) && (u.Kind == Kind.Archer || u.Kind == Kind.Crossbow) && (FMath.Dist(u.X >> 10, u.Y >> 10, P.StartX, P.StartY) < 24 || Modern && army.Count > 30)) { posted.Add(u.Id); Send(u, spots); army.Remove(u); return; }
            // Keiner da: eigens einen ausbilden. Ein großes Heer hat vorher schon welche nach Hause geschickt
            var range = First(Kind.Range); if (range != null && range.Queue.Count == 0 && Spare(w.CostOf(P.Id, Kind.Archer))) Do(Cmd.Train, range, 0, 0, 0, (byte)Kind.Archer);
        }
        void Send(Entity u, List<(int x, int y)> spots)
        {
            int best = 0, bd = int.MaxValue; for (int i = 0; i < spots.Count; i++) { int d = FMath.Dist(u.X, u.Y, spots[i].x * One, spots[i].y * One); if (d < bd) { bd = d; best = i; } }
            Do(Cmd.Move, u, 0, spots[best].x * One + 512, spots[best].y * One + 512); spots.RemoveAt(best);
        }
        /// <summary>Hat ein Gegner Mauern gebaut? Dann lohnen sich Sturmleitern.</summary>
        bool FoeWalled() { int c = 0; foreach (var b in w.Buildings) if (b.Built && b.Kind == Kind.Wall && w.Hostile(P.Id, b.Owner) && ++c > 7) return true; return false; }
    }
}
