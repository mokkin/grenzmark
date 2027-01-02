using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Wie eine Einheit auf Mauern gelangt: gar nicht (Reiter, Geräte), über Treppen und Belagerungstürme, auch mit Sturmleitern; am Seil nur hinunter.</summary>
    [System.Flags] public enum Climb { None = 0, Stairs = 1, Ladders = 2, Rope = 4 }

    /// <summary>
    /// A* auf dem Feldraster. Ausschließlich Ganzzahlen, damit alle Rechner identisch rechnen.
    /// Zwei Ebenen: Boden (Feldnummer) und Wehrgang (Feldnummer + <see cref="Area"/>), verbunden durch Treppen, Sturmleitern und
    /// angelegte Belagerungstürme. Krieger zu Fuß lassen sich notfalls am Seil hinunter.
    /// </summary>
    public sealed class Pathfinder
    {
        readonly int n;
        readonly byte[] block, deck, ramp, queue;
        readonly int[] g, parent, stamp, closed;
        int run;
        long[] heap = new long[1024];
        int count;
        internal static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DY = { 0, 0, 1, -1, 1, -1, 1, -1 };

        /// <summary>Felder je Ebene.</summary>
        public int Area => n * n;
        const int LadderCost = 170, RopeCost = 200, RampCost = 40, LadderWait = 19, RopeWait = 10, RampWait = 5, SpiralCost = 30;
        /// <summary>Ab hier Türme und Festen: je Team neun Werte, die acht Richtungen, in denen unten die Tür liegt, und einer für ein Feld ohne Tür.</summary>
        const int Keep = 10, Sides = 9;
        /// <summary>Wert für ein Feld im Turm dieses Teams; door: Richtung zum Feld vor der Tür, −1 = keine.</summary>
        internal static byte KeepOf(int team, int door) => (byte)(Keep + Sides * team + (door < 0 ? Sides - 1 : door));

        /// <summary>
        /// deck: 0 nichts, 1 Wehrgang, 2..5 Treppe, die nach +x, −x, +y, −y ansteigt, ab 10 das Innere eines Turms oder einer Feste, siehe KeepOf.
        /// ramp: 0 nichts, sonst steht hier ein angelegter Belagerungsturm: 1 + Richtung zur Mauer + 4 · Team.
        /// queue: wie viele am Aufgang auf diesem Bodenfeld anstehen. Je mehr, desto eher lohnt eine Leiter daneben.
        /// </summary>
        public Pathfinder(int size, byte[] block, byte[] deck, byte[] ramp, byte[] queue)
        { n = size; this.block = block; this.deck = deck; this.ramp = ramp; this.queue = queue; int m = n * n * 2; g = new int[m]; parent = new int[m]; stamp = new int[m]; closed = new int[m]; }

        public int Deck(int x, int y) => x < 0 || y < 0 || x >= n || y >= n ? 0 : deck[y * n + x];
        /// <summary>Liegt dieses Feld im Inneren eines Turms oder einer Feste, durch die der Wehrgang führt?</summary>
        public bool Indoors(int x, int y) => Deck(x, y) >= Keep;
        /// <summary>Steht dieses Feld dem Team oben offen? Mauern und Treppen jedem, der hinaufgelangt, Türme und Festen nur den eigenen Leuten.</summary>
        public bool Treads(int x, int y, int team) { int k = Deck(x, y); return k > 0 && (k < Keep || (k - Keep) / Sides == team); }
        /// <summary>Richtung zum Feld vor der Tür, −1 = keine.</summary>
        static int DoorOf(int k) { int d = k < Keep ? -1 : (k - Keep) % Sides; return d == Sides - 1 ? -1 : d; }
        static int Back(int d) => d < 4 ? d ^ 1 : d ^ 3;

        /// <summary>Führt von diesem Bodenfeld ein Belagerungsturm des Teams in Richtung d auf die Mauer?</summary>
        public bool Ramp(int x, int y, int d, int team) => team >= 0 && x >= 0 && y >= 0 && x < n && y < n && ramp[y * n + x] == 1 + d + 4 * team;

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

        /// <summary>Besuchte Felder seit Beginn des Takts. Ohne Weg zum Ziel durchsucht eine einzige Suche die ganze Karte.</summary>
        public int Effort;

        /// <summary>
        /// Weg zum Rechteck (reach = erlaubter Feldabstand). Unerreichbar: Weg zum nächstgelegenen Feld, complete=false.
        /// up: beginnt auf dem Wehrgang; goalUp: 1 Ziel liegt oben, 0 unten, -1 gleichgültig, 2 ein Turm: unten genügt es, davor zu stehen, oben geht es hinein.
        /// </summary>
        /// <param name="shy">Sperriges Gerät: hält ein Feld Abstand zu Mauern, Häusern und Bäumen, wo das ohne großen Umweg geht.</param>
        public List<int> Find(int sx, int sy, int x0, int y0, int x1, int y1, int reach, int team, out bool complete, Climb climb = Climb.None, bool up = false, int goalUp = -1, bool shy = false)
        {
            run++; count = 0; int area = n * n;
            int Rest(int x, int y, int level) => goalUp == 2 ? H(x, y, x0, y0, x1, y1, level == 1 ? 0 : reach) : H(x, y, x0, y0, x1, y1, reach) + (goalUp >= 0 && level != goalUp ? 12 : 0);
            int start = sy * n + sx + (up ? area : 0), best = start, bestH = Rest(sx, sy, up ? 1 : 0), end = -1;
            g[start] = 0; parent[start] = -1; stamp[start] = run;
            Push(((long)bestH << 32) | (uint)start);
            while (count > 0)
            {
                int cur = (int)(Pop() & 0xffffffff);
                if (closed[cur] == run) continue;
                closed[cur] = run; Effort++;
                int level = cur >= area ? 1 : 0, at = cur - level * area, cx = at % n, cy = at / n, h = Rest(cx, cy, level);
                if (h < bestH) { bestH = h; best = cur; }
                if (h == 0) { end = cur; break; }
                void Go(int x, int y, int l, int cost)
                {
                    int t = y * n + x + l * area;
                    if (closed[t] == run) return;
                    int ng = g[cur] + cost;
                    if (stamp[t] == run && g[t] <= ng) return;
                    stamp[t] = run; g[t] = ng; parent[t] = cur;
                    Push(((long)(ng + Rest(x, y, l)) << 32) | (uint)t);
                }
                int here = Deck(cx, cy);
                if (level == 0 && here >= Keep)
                {
                    // Steht gerade unten im Turm: hinaus durch die Tür oder die Treppe hinauf
                    int s = DoorOf(here); if (s >= 0 && Passable(cx + DX[s], cy + DY[s], team)) Go(cx + DX[s], cy + DY[s], 0, 10); if (climb != Climb.None && Treads(cx, cy, team)) Go(cx, cy, 1, SpiralCost);
                    continue;
                }
                if (level == 0)
                {
                    for (int d = 0; d < 8; d++)
                    {
                        int x = cx + DX[d], y = cy + DY[d];
                        if (climb != Climb.None && Deck(x, y) is int keep && keep >= Keep) { if (DoorOf(keep) == Back(d) && Treads(x, y, team)) Go(x, y, 1, SpiralCost); continue; }
                        if (d < 4 && climb != Climb.None)
                        {
                            int k = Deck(x, y);
                            if (k == 2 + d) Go(x, y, 1, 14); else if (k == 1 && Ramp(cx, cy, d, team)) Go(x, y, 1, RampCost + RampWait * queue[at]); else if (k == 1 && (climb & Climb.Ladders) != 0) Go(x, y, 1, LadderCost + LadderWait * queue[at]);
                        }
                        if (!Passable(x, y, team)) continue;
                        if (d > 3 && (!Passable(cx, y, team) || !Passable(x, cy, team))) continue;
                        Go(x, y, 0, (d > 3 ? 14 : 10) + (shy && Tight(x, y, team) ? 8 : 0));
                    }
                    continue;
                }
                if (here >= Keep)
                {
                    // Im Turm: oben zu jeder Seite auf den Wehrgang und in den nächsten Turm, hinunter nur durch die Tür
                    for (int d = 0; d < 4; d++) { int x = cx + DX[d], y = cy + DY[d], k = Deck(x, y); if (k == 1 || k >= Keep && Treads(x, y, team)) Go(x, y, 1, 10); }
                    int s = DoorOf(here); if (s >= 0 && climb != Climb.None && Passable(cx + DX[s], cy + DY[s], team)) Go(cx + DX[s], cy + DY[s], 0, SpiralCost);
                    continue;
                }
                if (here >= 2)
                {
                    int s = here - 2; if (Deck(cx + DX[s], cy + DY[s]) == 1) Go(cx + DX[s], cy + DY[s], 1, 14);
                    s ^= 1; if (Passable(cx + DX[s], cy + DY[s], team)) Go(cx + DX[s], cy + DY[s], 0, 14);
                    continue;
                }
                for (int d = 0; d < 8; d++)
                {
                    int x = cx + DX[d], y = cy + DY[d], k = Deck(x, y);
                    if (k == 1 && (d < 4 || Deck(cx, y) == 1 && Deck(x, cy) == 1)) Go(x, y, 1, d > 3 ? 14 : 10);
                    else if (d < 4 && k >= Keep) { if (Treads(x, y, team)) Go(x, y, 1, 10); }
                    else if (d < 4 && k == 2 + (d ^ 1)) Go(x, y, 1, 14);
                    else if (d < 4 && k == 0 && climb != Climb.None && Passable(x, y, team))
                    {
                        int wait = queue[y * n + x];
                        if (Ramp(x, y, d ^ 1, team)) Go(x, y, 0, RampCost + RampWait * wait); else if ((climb & Climb.Ladders) != 0) Go(x, y, 0, LadderCost + RopeWait * wait); else if ((climb & Climb.Rope) != 0) Go(x, y, 0, RopeCost + RopeWait * wait);
                    }
                }
            }
            complete = end >= 0;
            if (end < 0) end = best;
            var path = new List<int>();
            for (int t = end; t != start && t >= 0; t = parent[t]) path.Add(t);
            path.Reverse();
            return path;
        }

        bool Tight(int x, int y, int team) => !Passable(x + 1, y, team) || !Passable(x - 1, y, team) || !Passable(x, y + 1, team) || !Passable(x, y - 1, team);
        /// <summary>Freie Sichtlinie für eine Einheit mit etwas Körperbreite (half: halbe Breite).</summary>
        public bool Line(int ax, int ay, int bx, int by, int team, int half = 320)
        {
            int dist = FMath.Dist(ax, ay, bx, by), steps = dist / 256 + 1;
            for (int i = 0; i <= steps; i++)
            {
                int x = ax + (int)((long)(bx - ax) * i / steps), y = ay + (int)((long)(by - ay) * i / steps);
                if (!Passable((x - half) >> 10, (y - half) >> 10, team) || !Passable((x + half) >> 10, (y - half) >> 10, team) ||
                    !Passable((x - half) >> 10, (y + half) >> 10, team) || !Passable((x + half) >> 10, (y + half) >> 10, team)) return false;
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
