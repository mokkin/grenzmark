using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Seekarten und Fische. Auch hier ist alles vierfach drehsymmetrisch, also für jeden Startplatz gleich.</summary>
    static partial class MapGen
    {
        /// <summary>Maß in Sechzehntelfeldern, wie weit ein Punkt an Land liegt; negativ: im Wasser.</summary>
        const int Unit = 16;

        static void Maritime(World w, Rng rng)
        {
            int n = w.Size, c = n / 2; var ground = w.Ground; var obj = new Kind[n * n]; var type = w.Setup.Map; bool ring = w.Setup.ActiveCount > 4, small = w.Setup.ActiveCount <= 2;
            void Rot(ref int x, ref int y) { int t = x; x = n - 1 - y; y = t; }
            void Set4(int x, int y, Action<int> f) { for (int r = 0; r < 4; r++) { if (x >= 0 && y >= 0 && x < n && y < n) f(y * n + x); Rot(ref x, ref y); } }
            bool Wet(int t) => ground[t] == Sim.Ground.Water;

            // ---- Lage: Startplatz, Außenposten, Umriss
            int sx, sy, mx = c, my; int sea = n * 29 / 100;       // halbe Breite des Binnenmeers
            if (type == MapType.Binnenmeer) { sx = 14; sy = 14 + rng.Range(0, 4); my = c - sea - 3; }
            else if (type == MapType.Kueste) { sx = 28; sy = 28 + rng.Range(0, 4); my = small ? 30 : n * 28 / 100; }
            else { sx = 25; sy = 24 + rng.Range(0, 3); my = small ? 9 : ring ? n * 36 / 100 : n / 4; }
            int home = type == MapType.Inseln ? (small || ring ? 17 : 19) : 12, islet = type == MapType.Inseln ? 5 : 3, middle = 8 + n / 60;
            var starts = ring ? new[] { (sx, sy), (c, sy) } : new[] { (sx, sy) };

            // ---- Küstenlinie aus Entfernungen und zwei Lagen Rauschen, in alle vier Richtungen gemittelt
            const int Coarse = 13, Fine = 6; int[] Field(int cell) { int m = n / cell + 3; var g = new int[m * m]; for (int i = 0; i < g.Length; i++) g[i] = rng.Range(-1000, 1001); return g; }
            int[] rough = Field(Coarse), fine = Field(Fine);
            int At(int[] g, int cell, int x, int y)
            {
                int m = n / cell + 3, i = x / cell, j = y / cell, fx = (x % cell) * 256 / cell, fy = (y % cell) * 256 / cell; fx = fx * fx * (768 - 2 * fx) >> 16; fy = fy * fy * (768 - 2 * fy) >> 16;
                int a = g[j * m + i] * (256 - fx) + g[j * m + i + 1] * fx, b = g[(j + 1) * m + i] * (256 - fx) + g[(j + 1) * m + i + 1] * fx; return (int)(((long)a * (256 - fy) + (long)b * fy) >> 16);
            }
            int swell = type == MapType.Inseln ? 60 : 78; long[] lie = new long[n * n];
            for (int pass = 0; pass < 6; pass++, swell = swell * 7 / 10)
            {
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                    {
                        int best = int.MinValue; void Disc(int px, int py, int radius) { for (int r = 0; r < 4; r++) { best = Math.Max(best, (radius << 4) - FMath.Sqrt(256L * ((long)(x - px) * (x - px) + (long)(y - py) * (y - py)))); Rot(ref px, ref py); } }
                        int noise = 0, ax = x, ay = y; for (int r = 0; r < 4; r++) { noise += At(rough, Coarse, ax, ay) * swell + At(fine, Fine, ax, ay) * swell * 2 / 5; Rot(ref ax, ref ay); }
                        noise /= 1000; int far = FMath.Sqrt(256L * ((long)(2 * x - n + 1) * (2 * x - n + 1) + (long)(2 * y - n + 1) * (2 * y - n + 1)) / 4), wide = Math.Max(Math.Abs(2 * x - n + 1), Math.Abs(2 * y - n + 1)) * 8;
                        if (type == MapType.Binnenmeer) best = Math.Max((wide * 8 + far * 2) / 10 - sea * Unit, middle * Unit - far);
                        else if (type == MapType.Kueste) best = (c - 14) * Unit - (wide * 6 + far * 4) / 10;
                        else { foreach (var (px, py) in starts) Disc(px, py, home); best = Math.Max(best, middle * Unit - far); }
                        if (type != MapType.Kueste) Disc(mx, my, islet);
                        lie[y * n + x] = best + noise;
                        if (type == MapType.Binnenmeer)
                        {
                            // Zu jeder Ecke hin reicht eine Bucht, damit niemand zu weit vom Wasser wohnt
                            int bx = sx + 20, by = sy + 20; for (int r = 0; r < 4; r++) { int run = Math.Max(0, c - sea * 6 / 10 - (sx + 20)), ux = Math.Sign(c - bx), uy = Math.Sign(c - by), k = Math.Max(0, Math.Min(run, ((x - bx) * ux + (y - by) * uy) / 2)); long qx2 = x - bx - k * ux, qy2 = y - by - k * uy; lie[y * n + x] = Math.Min(lie[y * n + x], FMath.Sqrt(256L * (qx2 * qx2 + qy2 * qy2)) - 8 * Unit + noise / 3); Rot(ref bx, ref by); }
                        }
                        // Rund um die Startplätze ist sicher Land, am Kartenrand der Seekarten sicher Wasser
                        best = int.MinValue; foreach (var (px, py) in starts) Disc(px, py, type == MapType.Inseln ? 13 : 12); Disc(mx, my, islet - 1); if (type != MapType.Kueste) Disc(c, c, 6); lie[y * n + x] = Math.Max(lie[y * n + x], best);
                        if (type != MapType.Binnenmeer) { int rim = Math.Min(Math.Min(x, y), Math.Min(n - 1 - x, n - 1 - y)); lie[y * n + x] = rim < 3 ? -16 : Math.Min(lie[y * n + x], (rim - 7) * Unit + noise / 2); }
                    }
                var land = new bool[n * n]; for (int t = 0; t < land.Length; t++) land[t] = lie[t] > 0;
                for (int k = 0; k < 3; k++)
                {
                    // Glätten: keine Zacken, keine einzelnen Felder
                    var next = new bool[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int sum = 0; for (int b = y - 1; b <= y + 1; b++) for (int a = x - 1; a <= x + 1; a++) if (land[Math.Max(0, Math.Min(n - 1, b)) * n + Math.Max(0, Math.Min(n - 1, a))]) sum++; next[y * n + x] = sum >= 5; }
                    land = next;
                }
                for (int t = 0; t < land.Length; t++) ground[t] = land[t] ? Sim.Ground.Grass : Sim.Ground.Water;
                if (type == MapType.Kueste || Apart()) break;
            }
            // Getrennt bleiben muss: jede Insel von jeder anderen, im Binnenmeer die Mitte vom Umland. Dazwischen passt ein Schiff hindurch
            bool Apart()
            {
                var seen = new int[n * n]; var todo = new Queue<int>(); int id = 0; var from = new List<(int, int)> { (c, c) }; int hx = sx, hy = sy, ox = mx, oy = my, qx = c, qy = sy;
                for (int r = 0; r < 4; r++) { from.Add((hx, hy)); Rot(ref hx, ref hy); if (type == MapType.Inseln) { from.Add((ox, oy)); Rot(ref ox, ref oy); if (ring) { from.Add((qx, qy)); Rot(ref qx, ref qy); } } }
                foreach (var (x, y) in from)
                {
                    int s = y * n + x; if (Wet(s)) return false; id++; if (seen[s] != 0) { if (type == MapType.Binnenmeer && id > 2) continue; return false; }
                    seen[s] = id; todo.Enqueue(s);
                    // Fünf Felder weit greifen: So nah dürfen sich zwei Küsten nicht kommen, sonst wird die Fahrrinne zu eng
                    while (todo.Count > 0) { int t = todo.Dequeue(), px = t % n, py = t / n; for (int b = py - 5; b <= py + 5; b++) for (int a = px - 5; a <= px + 5; a++) if (a >= 0 && b >= 0 && a < n && b < n && seen[b * n + a] == 0 && !Wet(b * n + a)) { seen[b * n + a] = id; todo.Enqueue(b * n + a); } }
                }
                return true;
            }

            // ---- Boden, Wald und Vorkommen
            int Shoreline(int x, int y, int far) { for (int r = 1; r <= far; r++) for (int b = y - r; b <= y + r; b++) for (int a = x - r; a <= x + r; a++) if (a >= 0 && b >= 0 && a < n && b < n && Wet(b * n + a)) return r; return far + 1; }
            void Blob(int cx, int cy, int size, Action<int> f)
            {
                var open = new List<(int, int)> { (cx, cy) }; var seen = new HashSet<int> { cy * n + cx };
                for (int i = 0; i < size && open.Count > 0; i++)
                {
                    int k = rng.Range(0, open.Count); if (rng.Range(0, 3) > 0) k = Math.Min(k, rng.Range(0, open.Count)); var (x, y) = open[k]; open.RemoveAt(k); Set4(x, y, f);
                    for (int d = 0; d < 4; d++) { int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0); if (nx < 1 || ny < 1 || nx >= n - 1 || ny >= n - 1 || !seen.Add(ny * n + nx)) continue; open.Add((nx, ny)); }
                }
            }
            bool Dry(int t) => !Wet(t); (int, int) Inland(int tries) { int x = c, y = c; for (int i = 0; i < tries; i++) { x = rng.Range(3, n - 3); y = rng.Range(3, c); if (Dry(y * n + x) && Shoreline(x, y, 3) > 3) break; } return (x, y); }
            for (int i = 0; i < n * n / 110; i++) { var gr = rng.Range(0, 3) == 0 ? Sim.Ground.Dirt : Sim.Ground.Meadow; Blob(rng.Range(2, n - 2), rng.Range(2, c), rng.Range(8, 30), t => { if (Dry(t)) ground[t] = gr; }); }
            // Strand: Der Uferstreifen ist stellenweise sandig und bleibt frei von Wald, damit man überall anlegen und entlanggehen kann
            void Tree(int t) { if (Dry(t) && obj[t] == Kind.None && Shoreline(t % n, t / n, 1) > 1) obj[t] = Kind.Tree; }
            int woods = type == MapType.Binnenmeer ? 10 : type == MapType.Kueste ? 11 : 9;
            for (int i = 0; i < woods; i++) { var (x, y) = Inland(40); Blob(x, y, rng.Range(18, 56), Tree); }
            for (int i = 0; i < n / 3; i++) { var (x, y) = Inland(6); Set4(x, y, Tree); }
            // Vorkommen, die ins Wasser fielen, rücken zur Kartenmitte hin an Land
            void Patch(int cx, int cy, int size, Kind k) { for (int i = 0; i < 12 && type == MapType.Kueste && Shoreline(cx, cy, 2) < 3; i++) { cx += Math.Sign(c - cx); cy += Math.Sign(c - cy); } Blob(cx, cy, size, t => { if (Wet(t)) ground[t] = Sim.Ground.Dirt; obj[t] = k; }); }
            void Clear(int cx, int cy, int r) { for (int y = cy - r; y <= cy + r; y++) for (int x = cx - r; x <= cx + r; x++) if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r + 1) Set4(x, y, t => { obj[t] = Kind.None; if (Wet(t)) ground[t] = Sim.Ground.Grass; }); }
            void Road(int ax, int ay, int bx, int by) { int steps = Math.Max(Math.Abs(bx - ax), Math.Abs(by - ay)); for (int i = 0; i <= steps; i++) Clear(ax + (bx - ax) * i / Math.Max(1, steps), ay + (by - ay) * i / Math.Max(1, steps), 1); }

            if (type != MapType.Inseln)
            {
                int side = type == MapType.Kueste ? (ring ? n * 3 / 10 + 4 : c) : ring ? n * 3 / 10 : c, low = type == MapType.Kueste ? 20 : 7;
                Patch(side - rng.Range(5, 9), low + rng.Range(0, 5), 5, Kind.SilverRock); Patch(side + rng.Range(5, 9), low + rng.Range(0, 5), 5, Kind.StoneRock);
            }
            if (type == MapType.Kueste) { Patch(n * 36 / 100, n * 36 / 100, 8, Kind.SilverRock); Patch(n * 44 / 100, n * 36 / 100, 6, Kind.StoneRock); Patch(n * 36 / 100, n * 44 / 100, 7, Kind.Berries); }
            Clear(sx, sy, 9); if (ring) Clear(c, sy, 9); Clear(mx, my, type == MapType.Inseln ? 2 : 3); Clear(c, c, type == MapType.Kueste ? 5 : 3);
            if (type == MapType.Kueste) { Road(sx, sy, c, c); Road(sx, sy, mx, my); Road(mx, my, c, c); if (ring) Road(sx, sy, c, sy); }
            if (type == MapType.Binnenmeer) { int ex = sx, ey = sy; Rot(ref ex, ref ey); if (ring) { Road(sx, sy, c, sy); Road(c, sy, mx, my); Road(c, sy, ex, ey); } else { Road(sx, sy, mx, my); Road(mx, my, ex, ey); } }
            // Auf den Inseln draußen liegt, worum es sich zu segeln lohnt
            if (type != MapType.Kueste) { Patch(c - 4, c + 2, 4, Kind.SilverRock); Patch(c + 1, c + 5, 2, Kind.StoneRock); }
            if (type == MapType.Inseln) { Patch(mx - 2, my + 2, 4, Kind.SilverRock); Patch(mx + 2, my - 2, 3, Kind.StoneRock); }

            void Home(int hx)
            {
                Patch(hx + 6, sy - 3, 6, Kind.Berries); Patch(hx - 7, sy + 2, 5, Kind.SilverRock); Patch(hx - 3, sy - 7, 4, Kind.StoneRock);
                Blob(hx - 3, sy + 9, 32, Tree); Blob(hx + 11, sy - 7, 22, Tree);
                if (type == MapType.Inseln) { Patch(hx + 9, sy + 6, 5, Kind.SilverRock); Patch(hx - 9, sy + 7, 4, Kind.StoneRock); Blob(hx + 5, sy + 11, 24, Tree); Blob(hx - 11, sy - 3, 16, Tree); }
            }
            var herd = new List<(Kind, int)>(); var spoken = new HashSet<int>();
            bool Pasture(int x, int y) { for (int b = y - 1; b <= y + 1; b++) for (int a = x - 1; a <= x + 1; a++) if (a >= 0 && b >= 0 && a < n && b < n && (Wet(b * n + a) || spoken.Contains(b * n + a) && (a == x || b == y))) return false; return true; }
            void Herd(Kind k, int cx, int cy, int count)
            {
                for (int r = 0; r < 5 && count > 0; r++) for (int y = cy - r; y <= cy + r && count > 0; y++) for (int x = cx - r; x <= cx + r && count > 0; x++)
                        {
                            if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) != r || x < 1 || y < 1 || x >= n - 1 || y >= n - 1 || obj[y * n + x] != Kind.None || (x + y) % 2 != 0 || !Pasture(x, y)) continue;
                            Set4(x, y, t => { if (Pasture(t % n, t / n)) { spoken.Add(t); herd.Add((k, t)); } }); count--;
                        }
            }
            foreach (var (hx, _) in starts) Home(hx);
            foreach (var (hx, _) in starts) { Herd(Kind.Sheep, hx + 3, sy + 6, 4); Herd(Kind.Deer, hx + (type == MapType.Inseln ? 9 : 12), sy + (type == MapType.Inseln ? 1 : 5) + rng.Range(0, 4), type == MapType.Inseln ? 3 : 4); Herd(Kind.Boar, hx - (type == MapType.Inseln ? 6 : 9) + rng.Range(0, 3), sy + 11, 1); }
            if (type == MapType.Kueste) { Herd(Kind.Deer, n * 42 / 100, n * 38 / 100 + rng.Range(0, 5), 3); Herd(Kind.Boar, c - rng.Range(6, 12), n * 36 / 100, 2); }

            int Free(int t) { obj[t] = Kind.None; if (Wet(t)) ground[t] = Sim.Ground.Grass; return t; }
            Free(c * n + c); Set4(mx, my, t => Free(t));
            // Neues Land in Ufernähe kann den Strand verschoben haben: Wald dort noch einmal lichten
            for (int t = 0; t < n * n; t++) { if (obj[t] == Kind.Tree && Shoreline(t % n, t / n, 1) == 1) obj[t] = Kind.None; if (Wet(t)) { w.Block[t] = 1; obj[t] = Kind.None; } }
            for (int t = 0; t < n * n; t++) if (Dry(t) && Shoreline(t % n, t / n, 2) <= 2 && At(fine, Fine, t % n, t / n) + At(rough, Coarse, t % n, t / n) > -200) ground[t] = Sim.Ground.Dirt;

            w.AddNode(Kind.Marker, c, c); Set4(mx, my, t => w.AddNode(Kind.Marker, t % n, t / n));
            for (int t = 0; t < n * n; t++) if (obj[t] != Kind.None && w.Occ[t] == 0) w.AddNode(obj[t], t % n, t / n);
            foreach (var (k, t) in herd) if (w.Block[t] == 0 && w.Occ[t] == 0) w.AddAnimal(k, t % n, t / n);
            Settle(w, n, sx, sy, ring);
        }

        /// <summary>
        /// Setzt die Fische, nachdem feststeht, wo Schiffe fahren können: Schwärme draußen, Uferfische in Reichweite der Siedler.
        /// Eigener Zufall und eigene Nummern, damit alles andere auf den Karten bleibt, wie es war.
        /// </summary>
        public static void Stock(World w)
        {
            int n = w.Size; var rng = new Rng(w.Setup.Seed ^ 0x51EA5EED); bool open = w.Setup.Maritime; var taken = new List<(int, int)>();
            bool Water(int x, int y) => x >= 0 && y >= 0 && x < n && y < n && w.Ground[y * n + x] == Sim.Ground.Water;
            bool Clear(int x, int y, int gap) => !taken.Exists(t => Math.Abs(t.Item1 - x) < gap && Math.Abs(t.Item2 - y) < gap);
            void Put(Kind k, int x, int y) { for (int r = 0; r < 4; r++) { int t = y * n + x; if (w.Occ[t] == 0) { w.AddNode(k, x, y); taken.Add((x, y)); } int s = x; x = n - 1 - y; y = s; } }
            // Schwärme: im Umkreis des ersten Startplatzes dichter, sonst übers Meer verstreut; immer zu mehreren beieinander
            if (w.Nautical)
            {
                var homes = new List<Player>(); foreach (var p in w.Players) if (p.Active && homes.Count < (w.Setup.ActiveCount > 4 ? 2 : 1)) homes.Add(p);
                int close = open ? 3 * homes.Count : 0, schools = open ? close + n / 40 : 1;
                for (int i = 0; i < schools; i++)
                    for (int tries = 0; tries < 160; tries++)
                    {
                        bool near = i < close; var home = homes[i % homes.Count]; int x = near ? home.StartX + rng.Range(-27, 28) : rng.Range(4, n - 4), y = near ? home.StartY + rng.Range(-27, 28) : rng.Range(4, n - 4); if (!Deep(x, y) || !Clear(x, y, 6)) continue;
                        int count = 0; for (int k = 0; k < 14 && count < 3; k++) { int a = x + rng.Range(-3, 4), b = y + rng.Range(-3, 4); if (Deep(a, b) && Clear(a, b, 2)) { Put(Kind.Shoal, a, b); count++; } }
                        break;
                    }
            }
            bool Deep(int x, int y) { for (int b = y - 2; b <= y + 2; b++) for (int a = x - 2; a <= x + 2; a++) if (!Water(a, b) || w.Sea[b * n + a] != 0) return false; return w.BasinSize(w.BasinAt(x, y)) >= World.OpenWater; }
            // Uferfische: Wasserfeld, neben dem ein begehbares Ufer liegt
            int wanted = open ? n / 9 : 4;
            for (int i = 0, tries = 0; i < wanted && tries < 900; tries++)
            {
                int x = rng.Range(2, n - 2), y = rng.Range(2, n - 2); if (!Water(x, y) || !Clear(x, y, open ? 5 : 3)) continue; bool dry = false; int wet = 0;
                for (int b = y - 1; b <= y + 1; b++) for (int a = x - 1; a <= x + 1; a++) if (Water(a, b)) wet++; else if (w.Block[b * n + a] == 0) dry = true;
                if (dry && wet >= 4) { Put(Kind.ShoreFish, x, y); i++; }
            }
        }

        /// <summary>Verteilt die Spieler auf die Startplätze; zwei Spieler liegen einander gegenüber.</summary>
        static void Settle(World w, int n, int sx, int sy, bool ring)
        {
            int[] corner = w.Setup.ActiveCount == 2 ? new[] { 0, 2, 1, 3 } : new[] { 0, 1, 2, 3 }; int used = 0;
            for (int p = 0; p < GameSetup.MaxPlayers; p++)
            {
                if (!w.Players[p].Active) continue;
                int x = sx, y = sy, turns; if (ring) { int place = used * 8 / w.Setup.ActiveCount; turns = place / 2; if (place % 2 == 1) x = n / 2; } else turns = corner[used];
                for (int r = 0; r < turns; r++) { int t = x; x = n - 1 - y; y = t; }
                used++; w.PlaceStart(p, x, y);
            }
        }
    }
}
