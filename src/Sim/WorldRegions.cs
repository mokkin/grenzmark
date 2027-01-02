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
        void MarkRegions() { region ??= new int[Size * Size]; Label(Block, region, regionSize); }
        /// <summary>Nummeriert zusammenhängende Felder, die nicht den Wert 1 tragen, ab 1; sizes: ihre Größe.</summary>
        void Label(byte[] wall, int[] into, List<int> sizes)
        {
            int n = Size, m = n * n; flood ??= new int[m]; Array.Clear(into, 0, m); sizes.Clear(); sizes.Add(0);
            for (int s = 0; s < m; s++)
            {
                if (into[s] != 0 || wall[s] == 1) continue;
                int id = sizes.Count, head = 0, tail = 0; into[s] = id; flood[tail++] = s;
                while (head < tail)
                {
                    int t = flood[head++], x = t % n;
                    if (x > 0 && into[t - 1] == 0 && wall[t - 1] != 1) { into[t - 1] = id; flood[tail++] = t - 1; }
                    if (x < n - 1 && into[t + 1] == 0 && wall[t + 1] != 1) { into[t + 1] = id; flood[tail++] = t + 1; }
                    if (t >= n && into[t - n] == 0 && wall[t - n] != 1) { into[t - n] = id; flood[tail++] = t - n; }
                    if (t < m - n && into[t + n] == 0 && wall[t + n] != 1) { into[t + n] = id; flood[tail++] = t + n; }
                }
                sizes.Add(tail);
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
        internal int RegionSize(int id) => regionSize[id];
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
            // In der Mauer grenzt ein Turm an Hof und Vorfeld: Da zählt nicht, was größer ist, sondern wo die Tür liegt
            if (Tied(b)) return 0;
            int best = b.HasRally ? RegionAt(b.RallyX >> 10, b.RallyY >> 10) : 0; if (best != 0 && Borders(b.TX, b.TY, b.Size, best)) return best;
            best = 0; for (int y = b.TY - 1; y <= b.TY + b.Size; y++) for (int x = b.TX - 1; x <= b.TX + b.Size; x++) if (InMap(x, y)) { int id = region[y * Size + x]; if (regionSize[id] > regionSize[best]) best = id; }
            return best;
        }
        bool Reachable(Entity n, int id, bool afloat = false) => afloat ? Laps(n.TX, n.TY, n.Size, id) : n.Kind == Kind.Shoal || n.Kind == Kind.Weir ? false : n.Def.Tilled ? RegionAt(n.X >> 10, n.Y >> 10) == id : n.IsAnimal ? Borders(n.X >> 10, n.Y >> 10, 1, id) : Borders(n.TX, n.TY, 1, id);
    }
}
