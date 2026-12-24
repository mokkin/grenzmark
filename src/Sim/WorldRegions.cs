using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    public sealed partial class World
    {
        // ------------------------------------------------------------ Zusammenhängende Flächen
        int[] region, flood; readonly List<int> regionSize = new List<int>();

        /// <summary>
        /// Nummeriert die zusammenhängenden begehbaren Flächen; Tore gelten als offen. So wählt niemand ein Vorkommen,
        /// das mitten im Dickicht liegt und nie zu erreichen wäre. Läuft fest einmal je Sekunde innerhalb der Simulation,
        /// nie auf Anfrage: sonst hinge der Stand davon ab, wer wann fragt, und die Rechner liefen auseinander.
        /// </summary>
        void MarkRegions()
        {
            int n = Size, m = n * n; region ??= new int[m]; flood ??= new int[m]; Array.Clear(region, 0, m); regionSize.Clear(); regionSize.Add(0);
            for (int s = 0; s < m; s++)
            {
                if (region[s] != 0 || Block[s] == 1) continue;
                int id = regionSize.Count, head = 0, tail = 0; region[s] = id; flood[tail++] = s;
                while (head < tail)
                {
                    int t = flood[head++], x = t % n;
                    if (x > 0 && region[t - 1] == 0 && Block[t - 1] != 1) { region[t - 1] = id; flood[tail++] = t - 1; }
                    if (x < n - 1 && region[t + 1] == 0 && Block[t + 1] != 1) { region[t + 1] = id; flood[tail++] = t + 1; }
                    if (t >= n && region[t - n] == 0 && Block[t - n] != 1) { region[t - n] = id; flood[tail++] = t - n; }
                    if (t < m - n && region[t + n] == 0 && Block[t + n] != 1) { region[t + n] = id; flood[tail++] = t + n; }
                }
                regionSize.Add(tail);
            }
        }
        /// <summary>Fläche, zu der ein Feld gehört; bei gesperrten Feldern die größte in der Nähe.</summary>
        internal int RegionAt(int x, int y)
        {
            if (InMap(x, y) && region[y * Size + x] != 0) return region[y * Size + x];
            for (int r = 1; r < 5; r++)
            {
                int best = 0;
                for (int b = y - r; b <= y + r; b++) for (int a = x - r; a <= x + r; a++) if (InMap(a, b)) { int id = region[b * Size + a]; if (regionSize[id] > regionSize[best]) best = id; }
                if (best != 0) return best;
            }
            return 0;
        }
        /// <summary>Kommt man aus dieser Fläche bis an das Rechteck heran?</summary>
        internal bool Borders(int tx, int ty, int size, int id)
        {
            for (int y = ty - 1; y <= ty + size; y++) for (int x = tx - 1; x <= tx + size; x++) if (InMap(x, y) && region[y * Size + x] == id) return true;
            return false;
        }
        /// <summary>
        /// Fläche, auf der Neue das Gebäude verlassen: die des Sammelpunkts, wenn sie angrenzt, sonst die größte ringsum.
        /// So landet niemand in einer Nische zwischen Wald, Wasser und Mauer. 0: ringsum ist alles zu.
        /// </summary>
        int WayOut(Entity b)
        {
            int best = b.HasRally ? RegionAt(b.RallyX >> 10, b.RallyY >> 10) : 0; if (best != 0 && Borders(b.TX, b.TY, b.Size, best)) return best;
            best = 0; for (int y = b.TY - 1; y <= b.TY + b.Size; y++) for (int x = b.TX - 1; x <= b.TX + b.Size; x++) if (InMap(x, y)) { int id = region[y * Size + x]; if (regionSize[id] > regionSize[best]) best = id; }
            return best;
        }
        bool Reachable(Entity n, int id) => n.Kind == Kind.Field ? RegionAt(n.X >> 10, n.Y >> 10) == id : n.IsAnimal ? Borders(n.X >> 10, n.Y >> 10, 1, id) : Borders(n.TX, n.TY, 1, id);
    }
}
