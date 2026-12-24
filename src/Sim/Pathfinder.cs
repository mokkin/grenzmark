using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>A* auf dem Feldraster. Ausschließlich Ganzzahlen, damit alle Rechner identisch rechnen.</summary>
    public sealed class Pathfinder
    {
        readonly int n;
        readonly byte[] block;
        readonly int[] g, parent, stamp, closed;
        int run;
        long[] heap = new long[1024];
        int count;
        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DY = { 0, 0, 1, -1, 1, -1, 1, -1 };

        public Pathfinder(int size, byte[] block)
        { n = size; this.block = block; g = new int[n * n]; parent = new int[n * n]; stamp = new int[n * n]; closed = new int[n * n]; }

        /// <summary>block: 0 frei, 1 gesperrt, 10+Team: Tor dieses Teams.</summary>
        public bool Passable(int x, int y, int team)
        {
            if (x < 0 || y < 0 || x >= n || y >= n) return false;
            int b = block[y * n + x];
            return b == 0 || b == 10 + team;
        }

        static int H(int x, int y, int x0, int y0, int x1, int y1, int reach)
        {
            int dx = Math.Max(0, Math.Max(x0 - x, x - x1) - reach), dy = Math.Max(0, Math.Max(y0 - y, y - y1) - reach);
            return dx > dy ? 10 * dx + 4 * dy : 10 * dy + 4 * dx;
        }

        /// <summary>Weg zum Rechteck (reach = erlaubter Feldabstand). Unerreichbar: Weg zum nächstgelegenen Feld, complete=false.</summary>
        public List<int> Find(int sx, int sy, int x0, int y0, int x1, int y1, int reach, int team, out bool complete)
        {
            run++; count = 0;
            int start = sy * n + sx, best = start, bestH = H(sx, sy, x0, y0, x1, y1, reach), end = -1;
            g[start] = 0; parent[start] = -1; stamp[start] = run;
            Push(((long)bestH << 32) | (uint)start);
            while (count > 0)
            {
                int cur = (int)(Pop() & 0xffffffff);
                if (closed[cur] == run) continue;
                closed[cur] = run;
                int cx = cur % n, cy = cur / n, h = H(cx, cy, x0, y0, x1, y1, reach);
                if (h < bestH) { bestH = h; best = cur; }
                if (h == 0) { end = cur; break; }
                for (int d = 0; d < 8; d++)
                {
                    int x = cx + DX[d], y = cy + DY[d];
                    if (!Passable(x, y, team)) continue;
                    if (d > 3 && (!Passable(cx, y, team) || !Passable(x, cy, team))) continue;
                    int t = y * n + x;
                    if (closed[t] == run) continue;
                    int ng = g[cur] + (d > 3 ? 14 : 10);
                    if (stamp[t] == run && g[t] <= ng) continue;
                    stamp[t] = run; g[t] = ng; parent[t] = cur;
                    Push(((long)(ng + H(x, y, x0, y0, x1, y1, reach)) << 32) | (uint)t);
                }
            }
            complete = end >= 0;
            if (end < 0) end = best;
            var path = new List<int>();
            for (int t = end; t != start && t >= 0; t = parent[t]) path.Add(t);
            path.Reverse();
            return path;
        }

        /// <summary>Freie Sichtlinie für eine Einheit mit etwas Körperbreite.</summary>
        public bool Line(int ax, int ay, int bx, int by, int team)
        {
            int dist = FMath.Dist(ax, ay, bx, by), steps = dist / 256 + 1;
            for (int i = 0; i <= steps; i++)
            {
                int x = ax + (int)((long)(bx - ax) * i / steps), y = ay + (int)((long)(by - ay) * i / steps);
                if (!Passable((x - 320) >> 10, (y - 320) >> 10, team) || !Passable((x + 320) >> 10, (y - 320) >> 10, team) ||
                    !Passable((x - 320) >> 10, (y + 320) >> 10, team) || !Passable((x + 320) >> 10, (y + 320) >> 10, team)) return false;
            }
            return true;
        }

        void Push(long v)
        {
            if (count == heap.Length) Array.Resize(ref heap, count * 2);
            int i = count++;
            while (i > 0) { int p = (i - 1) >> 1; if (heap[p] <= v) break; heap[i] = heap[p]; i = p; }
            heap[i] = v;
        }
        long Pop()
        {
            long top = heap[0], v = heap[--count];
            int i = 0;
            while (true)
            {
                int c = i * 2 + 1;
                if (c >= count) break;
                if (c + 1 < count && heap[c + 1] < heap[c]) c++;
                if (heap[c] >= v) break;
                heap[i] = heap[c]; i = c;
            }
            heap[i] = v;
            return top;
        }
    }
}
