using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    public enum Ground : byte { Grass, Meadow, Dirt, Water }

    /// <summary>Erzeugt eine vierfach drehsymmetrische (und damit faire) Karte.</summary>
    static class MapGen
    {
        public static void Generate(World w, Rng rng)
        {
            int n = w.Size;
            var ground = w.Ground;
            var obj = new Kind[n * n];
            void Rot(ref int x, ref int y) { int t = x; x = n - 1 - y; y = t; }
            void Set4(int x, int y, Action<int> f)
            {
                for (int r = 0; r < 4; r++) { if (x >= 0 && y >= 0 && x < n && y < n) f(y * n + x); Rot(ref x, ref y); }
            }
            void Blob(int cx, int cy, int size, Action<int> f)
            {
                // Zusammenhängender Zufallsfleck
                var open = new List<(int, int)> { (cx, cy) };
                var seen = new HashSet<int> { cy * n + cx };
                for (int i = 0; i < size && open.Count > 0; i++)
                {
                    int k = rng.Range(0, open.Count);
                    if (rng.Range(0, 3) > 0) k = Math.Min(k, rng.Range(0, open.Count));
                    var (x, y) = open[k]; open.RemoveAt(k);
                    Set4(x, y, f);
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                        if (nx < 1 || ny < 1 || nx >= n - 1 || ny >= n - 1 || !seen.Add(ny * n + nx)) continue;
                        open.Add((nx, ny));
                    }
                }
            }

            int sx = 13, sy = 13 + rng.Range(0, 4);
            for (int i = 0; i < n * n / 90; i++) { var gr = rng.Range(0, 3) == 0 ? Sim.Ground.Dirt : Sim.Ground.Meadow; Blob(rng.Range(2, n - 2), rng.Range(2, n / 2), rng.Range(8, 30), t => ground[t] = gr); }

            int ponds = w.Setup.Map == MapType.Freiland ? 3 : w.Setup.Map == MapType.Flusstal ? 5 : w.Setup.Map == MapType.Hochwald ? 2 : 1;
            int woods = w.Setup.Map == MapType.Freiland ? 14 : w.Setup.Map == MapType.Hochwald ? 15 : w.Setup.Map == MapType.Flusstal ? 9 : 6;
            for (int i = 0; i < ponds; i++) Blob(rng.Range(3, n - 3), rng.Range(3, n / 2), rng.Range(25, 70), t => ground[t] = Sim.Ground.Water);
            for (int i = 0; i < woods; i++) Blob(rng.Range(2, n - 2), rng.Range(2, n / 2), rng.Range(18, 60), t => { if (ground[t] != Sim.Ground.Water) obj[t] = Kind.Tree; });
            for (int i = 0; i < n / 3; i++) { int x = rng.Range(1, n - 1), y = rng.Range(1, n / 2); Set4(x, y, t => { if (ground[t] != Sim.Ground.Water) obj[t] = Kind.Tree; }); }

            // Weitere Vorkommen außerhalb der Startgebiete
            void Patch(int cx, int cy, int size, Kind k) => Blob(cx, cy, size, t => { ground[t] = ground[t] == Sim.Ground.Water ? Sim.Ground.Dirt : ground[t]; obj[t] = k; });
            bool ring = w.Setup.ActiveCount > 4;        // zusätzliche Startplätze an den Seitenmitten
            int mid = ring ? n * 3 / 10 : n / 2;
            Patch(mid - rng.Range(5, 9), rng.Range(6, 12), 5, Kind.SilverRock);
            Patch(mid + rng.Range(5, 9), rng.Range(6, 12), 5, Kind.StoneRock);
            if (w.Setup.Map == MapType.Freiland)
            {
                // Freiland: reiche Vorkommen im Landesinneren, um die es sich zu streiten lohnt
                Patch(n * 3 / 10, n * 3 / 10, 9, Kind.SilverRock);
                Patch(n * 4 / 10, n * 3 / 10, 7, Kind.StoneRock);
                Patch(n * 3 / 10, n * 4 / 10, 8, Kind.Berries);
            }
            Patch(n / 2 + rng.Range(-4, 5), n / 2 - rng.Range(9, 13), 4, Kind.SilverRock);

            void Clear(int cx, int cy, int r)
            {
                for (int y = cy - r; y <= cy + r; y++) for (int x = cx - r; x <= cx + r; x++)
                        if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r + 1)
                            Set4(x, y, t => { obj[t] = Kind.None; if (ground[t] == Sim.Ground.Water) ground[t] = Sim.Ground.Grass; });
            }
            void Road(int ax, int ay, int bx, int by)
            {
                int steps = Math.Max(Math.Abs(bx - ax), Math.Abs(by - ay));
                for (int i = 0; i <= steps; i++) Clear(ax + (bx - ax) * i / Math.Max(1, steps), ay + (by - ay) * i / Math.Max(1, steps), 1);
            }

            int mx = n / 2, my = n / 4;     // Markstein zwischen zwei Startgebieten
            Clear(sx, sy, 9);
            if (ring) { Clear(n / 2, sy, 9); Road(sx, sy, n / 2, sy); }
            Clear(mx, my, 3);
            Clear(n / 2, n / 2, 5);
            Road(sx, sy, n / 2, n / 2);
            Road(sx, sy, mx, my);
            Road(mx, my, n / 2, n / 2);

            // Startvorkommen
            void Home(int hx)
            {
                Patch(hx + 6, sy - 3, 6, Kind.Berries);
                Patch(hx - 7, sy + 2, 5, Kind.SilverRock);
                Patch(hx - 3, sy - 7, 4, Kind.StoneRock);
                Blob(hx - 3, sy + 9, 32, t => { if (ground[t] != Sim.Ground.Water && obj[t] == Kind.None) obj[t] = Kind.Tree; });
                Blob(hx + 11, sy - 7, 22, t => { if (ground[t] != Sim.Ground.Water && obj[t] == Kind.None) obj[t] = Kind.Tree; });
            }
            // Tiere: je ein Schwarm Schafe am Start, Wild und Schweine weiter draußen; keins am Ufer, keins im anderen
            var herd = new List<(Kind, int)>(); var spoken = new HashSet<int>();
            bool Pasture(int x, int y)
            {
                for (int b = y - 1; b <= y + 1; b++) for (int a = x - 1; a <= x + 1; a++) if (a >= 0 && b >= 0 && a < n && b < n && (ground[b * n + a] == Sim.Ground.Water || spoken.Contains(b * n + a) && (a == x || b == y))) return false; return true;
            }
            void Herd(Kind k, int cx, int cy, int count)
            {
                for (int r = 0; r < 5 && count > 0; r++)
                    for (int y = cy - r; y <= cy + r && count > 0; y++) for (int x = cx - r; x <= cx + r && count > 0; x++)
                        {
                            if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) != r || x < 1 || y < 1 || x >= n - 1 || y >= n - 1) continue;
                            if (obj[y * n + x] != Kind.None || (x + y) % 2 != 0 || !Pasture(x, y)) continue;
                            Set4(x, y, t => { if (Pasture(t % n, t / n)) { spoken.Add(t); herd.Add((k, t)); } }); count--;
                        }
            }
            Home(sx);
            if (ring) Home(n / 2);
            foreach (int hx in ring ? new[] { sx, n / 2 } : new[] { sx })
            {
                Herd(Kind.Sheep, hx + 3, sy + 6, 4);
                Herd(Kind.Deer, hx + 12, sy + 5 + rng.Range(0, 4), 4);
                Herd(Kind.Boar, hx - 9 + rng.Range(0, 3), sy + 11, 1);
            }
            Herd(Kind.Deer, n * 4 / 10, n * 35 / 100 + rng.Range(0, 5), 3);
            Herd(Kind.Boar, n / 2 - rng.Range(6, 12), n * 3 / 10, 2);

            int Free(int t) { obj[t] = Kind.None; if (ground[t] == Sim.Ground.Water) ground[t] = Sim.Ground.Grass; return t; }
            Free((n / 2) * n + n / 2);
            Set4(mx, my, t => Free(t));

            for (int t = 0; t < n * n; t++)
                if (ground[t] == Sim.Ground.Water) w.Block[t] = 1;

            // Marksteine: Mitte und vier Außenposten
            w.AddNode(Kind.Marker, n / 2, n / 2);
            Set4(mx, my, t => w.AddNode(Kind.Marker, t % n, t / n));
            for (int t = 0; t < n * n; t++) if (obj[t] != Kind.None && w.Occ[t] == 0) w.AddNode(obj[t], t % n, t / n);

            foreach (var (k, t) in herd) if (w.Block[t] == 0 && w.Occ[t] == 0) w.AddAnimal(k, t % n, t / n);

            // Startplätze: bei zwei Spielern gegenüberliegend
            int[] corner = w.Setup.ActiveCount == 2 ? new[] { 0, 2, 1, 3 } : new[] { 0, 1, 2, 3 };
            int used = 0;
            for (int p = 0; p < GameSetup.MaxPlayers; p++)
            {
                if (!w.Players[p].Active) continue;
                int x = sx, y = sy, turns;
                if (ring) { int place = used * 8 / w.Setup.ActiveCount; turns = place / 2; if (place % 2 == 1) x = n / 2; }
                else turns = corner[used];
                for (int r = 0; r < turns; r++) Rot(ref x, ref y);
                used++;
                w.PlaceStart(p, x, y);
            }
        }
    }
}
