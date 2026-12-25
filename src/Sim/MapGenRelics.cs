using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    static partial class MapGen
    {
        /// <summary>
        /// Verteilt die Reliquien: eine nahe der Mitte und eine oder zwei Vierergruppen im Niemandsland, für alle gleich weit entfernt.
        /// Eigener Zufall, damit die übrige Karte bleibt, wie sie wäre. Auf den Inseln liegen sie dort, wo niemand wohnt.
        /// </summary>
        public static void Hallow(World w)
        {
            int n = w.Size; var rng = new Rng(w.Setup.Seed ^ 0x5AC2ED11); var homes = new List<Player>(); foreach (var p in w.Players) if (p.Active) homes.Add(p); if (homes.Count == 0) return;
            bool islands = w.Setup.Map == MapType.Inseln, own = false; var put = new List<(int, int)>();
            bool Open(int x, int y)
            {
                if (x < 3 || y < 3 || x >= n - 3 || y >= n - 3) return false; int free = 0;
                for (int b = y - 1; b <= y + 1; b++) for (int a = x - 1; a <= x + 1; a++) if (w.Block[b * n + a] == 0) free++;
                return w.Block[y * n + x] == 0 && w.Occ[y * n + x] == 0 && free >= 6;
            }
            // Zu Fuß erreichbar: vom ersten Lager aus, auf den Inseln von irgendwo am Strand
            bool Fits(int x, int y, int away)
            {
                if (!Open(x, y)) return false; int land = w.IsleAt(x, y); if (w.RegionSize(w.RegionAt(x, y)) < 60) return false;
                foreach (var h in homes) { if (Far(x, y, h.StartX, h.StartY) < away) return false; bool same = land == w.IsleAt(h.StartX, h.StartY); if (islands ? same && !own : w.RegionAt(x, y) != w.RegionAt(h.StartX, h.StartY)) return false; }
                foreach (var m in w.Markers) if (Far(x, y, m.TX, m.TY) < 2) return false;
                foreach (var (a, b) in put) if (Far(x, y, a, b) < 9) return false; return true;
            }
            int Far(int ax, int ay, int bx, int by) => FMath.Sqrt((long)(ax - bx) * (ax - bx) + (long)(ay - by) * (ay - by));
            void Turn(ref int x, ref int y) { int t = x; x = n - 1 - y; y = t; }
            int groups = homes.Count > 4 ? 2 : 1;
            for (int g = 0; g < groups; g++)
                for (int pass = 0; pass < 12; pass++)
                {
                    // Erst weit draußen suchen, dann immer näher an den Lagern; auf den Inseln zuletzt auch auf bewohnten
                    int away = 26 - 2 * (pass % 6) - (pass >= 6 ? 4 : 0); own = pass >= 6; var all = new List<(int, int)>();
                    for (int y = 3; y < n / 2; y++) for (int x = 3; x < n / 2; x++)
                        { int a = x, b = y; bool ok = true; for (int r = 0; r < 4 && ok; r++) { ok = Fits(a, b, away); Turn(ref a, ref b); } if (ok && Far(x, y, n / 2, n / 2) > 10) all.Add((x, y)); }
                    if (all.Count == 0) continue; var (px, py) = all[rng.Range(0, all.Count)];
                    for (int r = 0; r < 4; r++) { put.Add((px, py)); w.AddRelic(px, py); Turn(ref px, ref py); }
                    break;
                }
            // Die letzte gleich neben dem mittleren Markstein, möglichst für alle gleich weit
            own = true; int least = int.MaxValue, mx = 0, my = 0;
            for (int d = 2; d < 14 && least == int.MaxValue; d++) for (int y = n / 2 - d; y <= n / 2 + d; y++) for (int x = n / 2 - d; x <= n / 2 + d; x++)
                    {
                        if (Math.Max(Math.Abs(x - n / 2), Math.Abs(y - n / 2)) != d || !Fits(x, y, 12)) continue; int lo = int.MaxValue, hi = 0;
                        foreach (var h in homes) { int away = FMath.Dist(x * 16, y * 16, h.StartX * 16, h.StartY * 16); lo = Math.Min(lo, away); hi = Math.Max(hi, away); }
                        if (hi - lo < least) { least = hi - lo; mx = x; my = y; }
                    }
            if (least != int.MaxValue) w.AddRelic(mx, my);
        }
    }
}
