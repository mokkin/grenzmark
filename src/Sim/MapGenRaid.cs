using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Karte des Überfallmodus: in der Mitte eine fertige Ringmauer mit Feste und Markthallen, davor freies Schussfeld, weiter draußen Wald, Wasser, Vorkommen und Marksteine.
    /// Am Rand liegen acht Stellen, von denen die Angreifer kommen, je mit einem Sammelplatz und freier Bahn zum nächsten Tor.
    /// </summary>
    static partial class MapGen
    {
        /// <summary>Kantenlänge der Karte und halbe Kantenlänge der Ringmauer je nach Zahl der Verteidiger.</summary>
        internal static int CastleSize(int defenders) => defenders < 2 ? 96 : defenders == 2 ? 100 : defenders == 3 ? 108 : 120;
        static int CastleHalf(int defenders) => defenders < 2 ? 18 : defenders == 2 ? 20 : defenders == 3 ? 22 : 24;
        /// <summary>Freies Schussfeld vor der Mauer in Feldern.</summary>
        const int Glacis = 6;

        static void Stronghold(World w, Rng rng)
        {
            int n = w.Size, c = n / 2; var homes = new List<Player>(); foreach (var p in w.Players) if (p.Active && !p.Raider) homes.Add(p);
            int half = CastleHalf(homes.Count), lo = c - half, hi = c + half - 1; w.KeepX = w.KeepY = c; w.KeepR = half; var ground = w.Ground; var obj = new Kind[n * n]; var map = w.Setup.Map;
            int Off(int x, int y) => Math.Max(Math.Max(lo - x, x - hi), Math.Max(lo - y, y - hi));      // Felder vor der Mauer: 0 auf ihr, darunter drinnen
            bool In(int x, int y) => x >= 0 && y >= 0 && x < n && y < n;
            void Blob(int cx, int cy, int size, Action<int, int> f)
            {
                if (!In(cx, cy)) return; var open = new List<(int, int)> { (cx, cy) }; var seen = new HashSet<int> { cy * n + cx };
                for (int i = 0; i < size && open.Count > 0; i++)
                {
                    int k = rng.Range(0, open.Count); if (rng.Range(0, 3) > 0) k = Math.Min(k, rng.Range(0, open.Count)); var (x, y) = open[k]; open.RemoveAt(k); f(x, y);
                    for (int d = 0; d < 4; d++) { int a = x + World.SX[d], b = y + World.SY[d]; if (a >= 1 && b >= 1 && a < n - 1 && b < n - 1 && seen.Add(b * n + a)) open.Add((a, b)); }
                }
            }
            void Disc(int cx, int cy, int r) { for (int y = cy - r; y <= cy + r; y++) for (int x = cx - r; x <= cx + r; x++) if (In(x, y) && (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r + 1) { int t = y * n + x; obj[t] = Kind.None; if (ground[t] == Sim.Ground.Water) ground[t] = Sim.Ground.Dirt; } }
            void Lane(int ax, int ay, int bx, int by, int r) { int steps = Math.Max(1, Math.Max(Math.Abs(bx - ax), Math.Abs(by - ay))); for (int i = 0; i <= steps; i++) Disc(ax + (bx - ax) * i / steps, ay + (by - ay) * i / steps, r); }

            // ---- Boden, Wasser, Wald ----
            for (int i = 0; i < n * n / 60; i++) { var gr = rng.Range(0, 3) == 0 ? Sim.Ground.Dirt : Sim.Ground.Meadow; Blob(rng.Range(2, n - 2), rng.Range(2, n - 2), rng.Range(8, 34), (x, y) => ground[y * n + x] = gr); }
            void Wet(int x, int y) { if (Off(x, y) > Glacis + 1) ground[y * n + x] = Sim.Ground.Water; }
            for (int i = map == MapType.Flusstal ? 4 : map == MapType.Heide ? 2 : 3; i > 0; i--) Blob(rng.Range(4, n - 4), rng.Range(4, n - 4), rng.Range(25, 70), Wet);
            if (map == MapType.Flusstal)
            {
                // Ein Fluss zieht in Schleifen an einer Seite der Burg vorbei; wo die Heerstraßen ihn kreuzen, liegt eine Furt
                int side = rng.Range(0, 4), way = lo * 45 / 100, bend = 0;
                for (int i = 0; i < n; i++) { if (i % 3 == 0) bend = FMath.Clamp(bend + rng.Range(-1, 2), -4, 4); for (int k = -1; k <= 1; k++) { int d = way + bend + k, x = side == 0 ? i : side == 1 ? n - 1 - d : side == 2 ? i : d, y = side == 0 ? d : side == 2 ? n - 1 - d : i; if (In(x, y)) Wet(x, y); } }
            }
            void Wood(int x, int y) { if (Off(x, y) > Glacis - 1 && ground[y * n + x] != Sim.Ground.Water) obj[y * n + x] = Kind.Tree; }
            int woods = (map == MapType.Hochwald ? 46 : map == MapType.Freiland ? 26 : map == MapType.Flusstal ? 28 : 18) * n / 88;
            for (int i = 0; i < woods; i++) Blob(rng.Range(2, n - 2), rng.Range(2, n - 2), rng.Range(16, 48), Wood);
            for (int i = 0; i < n * 3 / 2; i++) Wood(rng.Range(1, n - 1), rng.Range(1, n - 1));

            // ---- Heerstraßen: je zwei Stellen am Rand jeder Seite, dann vor das Tor ----
            w.Spots = new (int, int)[8]; w.Camps = new (int, int)[8]; int before = Glacis + 4;
            for (int i = 0; i < 8; i++)
            {
                int along = (i % 2 == 0 ? n * 27 / 100 : n * 73 / 100) + rng.Range(-3, 4), sx, sy, gx = c, gy = c;
                switch (i / 2) { case 0: (sx, sy) = (along, 2); gy = lo - before; break; case 1: (sx, sy) = (n - 3, along); gx = hi + before; break; case 2: (sx, sy) = (along, n - 3); gy = hi + before; break; default: (sx, sy) = (2, along); gx = lo - before; break; }
                int mx = sx + (gx - sx) * 42 / 100, my = sy + (gy - sy) * 42 / 100; w.Spots[i] = (sx, sy); w.Camps[i] = (mx, my);
                Disc(sx, sy, 4); Lane(sx, sy, mx, my, 2); Disc(mx, my, 8); Lane(mx, my, gx, gy, 2); Lane(gx, gy, i / 2 == 0 || i / 2 == 2 ? c : gx < c ? lo - 1 : hi + 1, i / 2 == 0 ? lo - 1 : i / 2 == 2 ? hi + 1 : c, 2);
            }

            // ---- Vorkommen vor der Mauer: nah genug für einen Ausflug, zu weit für die Bogenschützen auf der Mauer ----
            var kept = new List<(int X, int Y)>(w.Spots);
            void Patch(int cx, int cy, int size, Kind k)
            {
                // Nicht auf der Heerstraße und nicht am Sammelplatz: notfalls ein Stück daneben
                for (int r = 0; r < 12; r++) for (int y = cy - r; y <= cy + r; y++) for (int x = cx - r; x <= cx + r; x++)
                        {
                            if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) != r || !In(x - 3, y - 3) || !In(x + 3, y + 3) || Off(x, y) < Glacis + 2 || Math.Abs(x - c) < 5 || Math.Abs(y - c) < 5 || kept.Exists(q => Math.Abs(q.X - x) < 7 && Math.Abs(q.Y - y) < 7) || Array.Exists(w.Camps, q => Math.Abs(q.X - x) < 10 && Math.Abs(q.Y - y) < 10)) continue;
                            int left = size; Blob(x, y, size * 3, (a, b) => { int t = b * n + a; if (left <= 0 || Off(a, b) < Glacis + 1 || obj[t] != Kind.None && obj[t] != Kind.Tree) return; if (ground[t] == Sim.Ground.Water) ground[t] = Sim.Ground.Dirt; obj[t] = k; left--; }); kept.Add((x, y)); return;
                        }
            }
            int near = half + Glacis + 4, far = half + (n / 2 - half) * 7 / 10; bool rich = map == MapType.Freiland;
            foreach (var (sx, sy) in new[] { (-1, -1), (1, 1), (-1, 1), (1, -1) })
            {
                bool even = sx == sy; int J() => rng.Range(-3, 4);
                Patch(c + sx * near + J(), c + sy * (half - 4) + J(), rich ? 7 : 5, even ? Kind.SilverRock : Kind.StoneRock); Patch(c + sx * (half - 4) + J(), c + sy * near + J(), rich ? 7 : 5, even ? Kind.StoneRock : Kind.SilverRock);
                Patch(c + sx * near + J(), c + sy * near + J(), 6, Kind.Berries); if (rich) Patch(c + sx * far + J(), c + sy * (far - 8) + J(), 8, Kind.SilverRock);
            }

            // ---- Marksteine an den Diagonalen ----
            int mark = half + (n / 2 - half) * 6 / 10; var stones = new List<(int, int)>();
            foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) { int x = c + sx * mark, y = c + sy * mark; Disc(x, y, 3); Lane(x, y, c + sx * (half + 3), c + sy * (half + 3), 1); stones.Add((x, y)); }
            for (int y = lo - Glacis; y <= hi + Glacis; y++) for (int x = lo - Glacis; x <= hi + Glacis; x++) if (Off(x, y) < Glacis) { int t = y * n + x; obj[t] = Kind.None; if (ground[t] == Sim.Ground.Water) ground[t] = Sim.Ground.Grass; if (Off(x, y) < 0 && (Math.Abs(2 * (x - c) + 1) <= 3 || Math.Abs(2 * (y - c) + 1) <= 3 || Math.Max(Math.Abs(2 * (x - c) + 1), Math.Abs(2 * (y - c) + 1)) <= 9)) ground[t] = Sim.Ground.Dirt; }

            // ---- Innenhof: je Viertel eine Markthalle, dazu ein Hain und etwas Fels für den Anfang ----
            int q = half / 2 + 1; var halls = new List<(int X, int Y)>(); foreach (var (sx, sy) in new[] { (-1, -1), (1, 1), (-1, 1), (1, -1) }) halls.Add((sx < 0 ? c - q : c + q - 1, sy < 0 ? c - q : c + q - 1));
            if (homes.Count > 4) { halls.Add((halls[0].X + 4, halls[0].Y - 4)); halls[0] = (halls[0].X - 4, halls[0].Y + 3); }
            var taken = new bool[n * n]; foreach (var (hx, hy) in homes.Count > 4 ? halls : halls.GetRange(0, homes.Count)) for (int y = hy - 3; y <= hy + 4; y++) for (int x = hx - 3; x <= hx + 3; x++) taken[y * n + x] = true;
            bool Yard(int x, int y) => Off(x, y) <= -3 && Math.Abs(2 * (x - c) + 1) > 5 && Math.Abs(2 * (y - c) + 1) > 5 && Math.Max(Math.Abs(2 * (x - c) + 1), Math.Abs(2 * (y - c) + 1)) > 11 && !taken[y * n + x] && obj[y * n + x] == Kind.None;
            void Inner(int cx, int cy, int count, Kind k)
            {
                var at = new List<(int D, int X, int Y)>(); for (int y = lo; y <= hi; y++) for (int x = lo; x <= hi; x++) if (Yard(x, y)) at.Add(((x - cx) * (x - cx) + (y - cy) * (y - cy) + (k == Kind.Tree ? rng.Range(0, 7) : 0), x, y));
                at.Sort(); for (int i = 0; i < count && i < at.Count; i++) obj[at[i].Y * n + at[i].X] = k;
            }
            for (int i = 0; i < 4; i++)
            {
                int sx = i == 0 || i == 2 ? -1 : 1, sy = i == 0 || i == 3 ? -1 : 1; bool lived = i < homes.Count; int At(int s, int d) => s < 0 ? c - 1 - d : c + d;
                Inner(At(sx, half - 4), At(sy, half - 4), half - (lived ? 1 : 4), Kind.Tree);
                if (lived || i == 1) Inner(At(sx, half - 4), At(sy, 3), 3, Kind.SilverRock); if (lived || i == 2) Inner(At(sx, 3), At(sy, half - 4), 3, Kind.StoneRock); if (lived || i == 3) Inner(At(sx, 4), At(sy, 4), 5, Kind.Berries);
            }

            // ---- Setzen ----
            for (int t = 0; t < n * n; t++) if (ground[t] == Sim.Ground.Water) w.Block[t] = 1;
            foreach (var (x, y) in stones) { obj[y * n + x] = Kind.None; w.AddNode(Kind.Marker, x, y); }
            for (int t = 0; t < n * n; t++) if (obj[t] != Kind.None && w.Occ[t] == 0) w.AddNode(obj[t], t % n, t / n);
            for (int i = 0; i < homes.Count; i++) { homes[i].StartX = halls[i].X; homes[i].StartY = halls[i].Y; }
            int Keeper(int x, int y) { Player best = null; int bd = int.MaxValue; foreach (var p in homes) { int d = (p.StartX - x) * (p.StartX - x) + (p.StartY - y) * (p.StartY - y); if (d < bd) { bd = d; best = p; } } return best.Id; }
            void Raise(Kind k, int x, int y, int wish = -1) => w.AddBuilding(k, Keeper(x, y), x, y, true, wish);
            foreach (var (x, y) in new[] { (lo, lo), (hi - 1, lo), (hi - 1, hi - 1), (lo, hi - 1) }) Raise(Kind.Bastion, x, y);
            for (int i = lo; i <= hi; i++) foreach (var (x, y) in new[] { (i, lo), (hi, i), (i, hi), (lo, i) }) if (w.Occ[y * n + x] == 0) Raise(i == c - 1 || i == c ? Kind.Gate : Kind.Wall, x, y, y == lo || y == hi ? 3 : 0);
            // Treppen und Feuerkörbe rechts und links der Tore
            for (int s = -1; s <= 1; s += 2)
            {
                int a = s < 0 ? c - 4 : c + 3; foreach (var (x, y, d) in new[] { (a, lo + 1, 3), (hi - 1, a, 0), (a, hi - 1, 2), (lo + 1, a, 1) }) Raise(Kind.Stair, x, y, d);
                int f = s < 0 ? c - 2 : c + 1; foreach (var (x, y) in new[] { (f, lo + 1), (hi - 1, f), (f, hi - 1), (lo + 1, f) }) Raise(Kind.Brazier, x, y);
            }
            var lord = homes.Find(p => !p.IsAi) ?? homes[0]; w.AddBuilding(Kind.Fortress, lord.Id, c - 2, c - 2, true);
            foreach (var p in homes)
            {
                int hx = p.StartX, hy = p.StartY; w.AddBuilding(Kind.Hall, p.Id, hx - 2, hy - 2, true); int M(int t) => t * Defs.One + Defs.One / 2;
                for (int i = 0; i < 6; i++) w.AddUnit(Kind.Settler, p.Id, M(hx - 3 + i), M(hy + 3)); w.AddUnit(Kind.Scout, p.Id, M(hx + 3), M(hy + 3));
                // Die erste Wache steht im Hof, zur Feste hin
                int gx = hx + (hx < c ? 4 : -5), gy = hy - 1; for (int i = 0; i < 6; i++) w.AddUnit(i < 3 ? Kind.Spearman : Kind.Archer, p.Id, M(gx + (hx < c ? -1 : 1) * (i / 3)), M(gy + i % 3));
            }
            w.LordId = w.AddUnit(Kind.Lord, lord.Id, c * Defs.One, (c - 3) * Defs.One).Id;

            // ---- Tiere: Schafe im Hof, Wild und Schweine draußen ----
            var spoken = new HashSet<int>();
            void Herd(Kind k, int cx, int cy, int count, bool yard)
            {
                for (int r = 0; r < 9 && count > 0; r++) for (int y = cy - r; y <= cy + r; y++) for (int x = cx - r; x <= cx + r; x++)
                        {
                            if (count <= 0 || Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) != r || (x + y) % 2 != 0 || !In(x - 2, y - 2) || !In(x + 2, y + 2) || Off(x, y) < 0 != yard || Off(x, y) == 0) continue; bool free = true;
                            for (int b = y - 1; b <= y + 1 && free; b++) for (int a = x - 1; a <= x + 1 && free; a++) free = ground[b * n + a] != Sim.Ground.Water && w.Block[b * n + a] == 0 && !(spoken.Contains(b * n + a) && (a == x || b == y)); if (!free) continue;
                            foreach (var u in w.Units) if (u.X >> 10 == x && u.Y >> 10 == y) free = false; if (!free) continue; spoken.Add(y * n + x); w.AddAnimal(k, x, y); count--;
                        }
            }
            foreach (var p in homes) Herd(Kind.Sheep, p.StartX + (p.StartX < c ? 3 : -3), p.StartY + (p.StartY < c ? -5 : 5), 4, true);
            for (int i = 0; i < 4 + homes.Count; i++) { int a = c + (i % 4 == 0 || i % 4 == 3 ? -1 : 1) * (half + rng.Range(8, 16)), b = c + (i % 4 < 2 ? -1 : 1) * rng.Range(6, half + 10); Herd(i % 3 == 2 ? Kind.Boar : Kind.Deer, i % 2 == 0 ? a : b, i % 2 == 0 ? b : a, i % 3 == 2 ? 1 : 4, false); }
        }

        /// <summary>Uferfische und vier Reliquien weit draußen, wenn feststeht, was zu Fuß zu erreichen ist.</summary>
        internal static void Hoard(World w)
        {
            int n = w.Size, c = w.KeepX; var rng = new Rng(w.Setup.Seed ^ 0x5AC2ED11); var put = new List<(int X, int Y)>(); int land = w.RegionAt(w.Camps[0].X, w.Camps[0].Y); bool Far(int x, int y, int gap) => !put.Exists(q => Math.Abs(q.X - x) < gap && Math.Abs(q.Y - y) < gap);
            for (int i = 0, tries = 0; i < 4 && tries < 2000; tries++)
            {
                // In jeder Ecke eine, nicht gleich neben einem Markstein und nicht dort, wo die Angreifer herkommen
                int x = i % 2 == 0 ? rng.Range(3, c) : rng.Range(c, n - 3), y = i < 2 ? rng.Range(3, c) : rng.Range(c, n - 3), away = Math.Max(Math.Abs(x - c), Math.Abs(y - c)) - w.KeepR, least = tries < 1200 ? 9 : 5; if (away < 10 || w.Block[y * n + x] != 0 || w.Occ[y * n + x] != 0 || w.RegionAt(x, y) != land || !Far(x, y, 14)) continue;
                bool ok = true; foreach (var m in w.Markers) ok &= Math.Abs(m.TX - x) >= 4 || Math.Abs(m.TY - y) >= 4; foreach (var l in new[] { w.Spots, w.Camps }) foreach (var (a, b) in l) ok &= Math.Abs(a - x) >= least || Math.Abs(b - y) >= least; if (!ok) continue; w.AddRelic(x, y); put.Add((x, y)); i++;
            }
            put.Clear();
            for (int i = 0, tries = 0; i < 6 && tries < 1500; tries++)
            {
                int x = rng.Range(2, n - 2), y = rng.Range(2, n - 2); if (w.Ground[y * n + x] != Sim.Ground.Water || w.Occ[y * n + x] != 0 || !Far(x, y, 3)) continue; bool dry = false; int wet = 0;
                for (int b = y - 1; b <= y + 1; b++) for (int a = x - 1; a <= x + 1; a++) if (w.Ground[b * n + a] == Sim.Ground.Water) wet++; else if (w.Block[b * n + a] == 0 && w.RegionAt(a, b) == land) dry = true;
                if (dry && wet >= 4) { w.AddNode(Kind.ShoreFish, x, y); put.Add((x, y)); i++; }
            }
        }
    }
}
