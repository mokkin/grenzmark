using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Wachen auf der eigenen Mauer: Sie bleiben oben, schießen von dort und kehren nach einem Ausfall auf ihren Posten zurück. Dazu die Plätze einer Gruppe rund um ihr Ziel.</summary>
    public sealed partial class World
    {
        bool Ours(Entity e, int tile) { var b = Get(Occ[tile]); return b != null && TeamOf(b.Owner) == TeamOf(e.Owner); }
        /// <summary>Steht auf Wehrgang oder Treppe der eigenen Burg. Von dort geht es nur auf Befehl hinab, und ans Seil nur, wenn keine Treppe hinführt.</summary>
        bool OnWatch(Entity e) => Rules > 1 && e.Up && e.Inside == 0 && Ours(e, (e.Y >> 10) * Size + (e.X >> 10));
        /// <summary>Hat seinen Posten auf der eigenen Mauer: dorthin kehrt er zurück, wenn nichts mehr zu tun ist.</summary>
        bool Posted(Entity e) { if (Rules < 2 || !e.IsUnit || ClimbOf(e) == Climb.None) return false; int t = (e.HomeY >> 10) * Size + (e.HomeX >> 10); return Deck[t] == 1 && Ours(e, t); }
        static bool Rests(Entity u) => u.Path == null || u.PathPos >= u.Path.Count;
        /// <summary>Reichweite eines Schützen, der gerade oben steht, von einem anderen Feld des Wehrgangs aus.</summary>
        int RangeAt(Entity e, int tile) { var b = Get(Occ[tile]); return RangeOf(e) - HeightBonus(e) + (b != null && b.Kind == Kind.Bastion ? 2560 : 1536); }

        /// <summary>
        /// Angriffsbefehl, aber das Ziel liegt außer Reichweite: Der Schütze sucht sich auf dem Wehrgang einen freien Platz, von dem aus er trifft. Gibt es keinen, wartet er so nah wie möglich,
        /// nimmt sich andere Angreifer vor und geht nach einer Weile zurück auf seinen Posten. Hinab steigt er dafür nicht.
        /// </summary>
        void Overlook(Entity e, Entity t)
        {
            if (e.Path == null || (Tick + e.Id) % 20 == 0) Perch(e, t);
            int x = e.SpotX, y = e.SpotY; if (!Walk(e, x, y, x, y, 0, x * One + 512, y * One + 512, 1)) return;
            if (++e.Fails % 8 != 0) return;
            var near = NearestEnemyUnit(e.X, e.Y, e.Owner, RangeOf(e), e.Def.MinRange, -1, e); if (near != null) AutoAttack(e, near); else if (e.Fails > 160) EndAttack(e);
        }
        void Perch(Entity e, Entity t)
        {
            int cx = e.X >> 10, cy = e.Y >> 10, k = Paths.Deck(cx, cy), team = TeamOf(e.Owner); if (k >= 2 && !Paths.Indoors(cx, cy)) { cx += SX[k - 2]; cy += SY[k - 2]; }
            var taken = new HashSet<int>(); foreach (var u in Units) if (u != e && u.Up && !u.Dead) taken.Add(Rests(u) || u.Order != Order.Attack || !u.Def.Pierce ? (u.Y >> 10) * Size + (u.X >> 10) : u.SpotY * Size + u.SpotX);
            bool Fits(int tile) => DistTo(tile % Size * One + 512, tile / Size * One + 512, t) <= RangeAt(e, tile) - 200;
            int now = e.SpotY * Size + e.SpotX; if (e.Path != null && Deck[now] == 1 && !taken.Contains(now) && Fits(now)) return;
            int start = cy * Size + cx, best = start, bd = int.MaxValue, full = -1; var l = new List<int> { start }; var seen = new HashSet<int> { start };
            for (int i = 0; i < l.Count && i < 700; i++)
            {
                int at = l[i], x = at % Size, y = at / Size, d = DistTo(x * One + 512, y * One + 512, t); bool keep = Paths.Indoors(x, y), free = !keep && !taken.Contains(at);
                if (!keep && Fits(at)) { if (free) { e.SpotX = x; e.SpotY = y; return; } if (full < 0) full = at; }
                if (free && d < bd) { bd = d; best = at; }
                for (int s = 0; s < 4; s++) { int nx = x + SX[s], ny = y + SY[s]; if ((Paths.Deck(nx, ny) == 1 || Paths.Indoors(nx, ny) && Paths.Treads(nx, ny, team)) && seen.Add(ny * Size + nx)) l.Add(ny * Size + nx); }
            }
            int to = full >= 0 ? full : best; e.SpotX = to % Size; e.SpotY = to / Size;
        }
        /// <summary>Auf dem Weg zu seinem Platz: Hier steht schon einer, also weitergehen statt sich dazuzustellen.</summary>
        bool Crowded(Entity e)
        {
            int x = e.X >> 10, y = e.Y >> 10; if (Rests(e) || x == e.SpotX && y == e.SpotY) return false;
            foreach (var u in cells[(e.Y >> 12) * cellN + (e.X >> 12)]) if (u != e && u.Up && !u.Dead && Rests(u) && u.X >> 10 == x && u.Y >> 10 == y) return true; return false;
        }
        /// <summary>Der Kampf ist aus: erst die übrigen Angreifer in der Nähe, dann zurück auf die Mauer. false, wenn dort niemand erwartet wird.</summary>
        bool Relieve(Entity e)
        {
            if (!Posted(e) || e.Up && FMath.Dist(e.X, e.Y, e.HomeX, e.HomeY) <= 2 * One) return false;
            e.Order = Order.Idle; e.Auto = true; if (e.IsMilitary && FMath.Dist(e.X, e.Y, e.HomeX, e.HomeY) <= 9 * One && Engage(e, false)) return true;
            e.Order = Order.Move; e.DestX = e.HomeX; e.DestY = e.HomeY; return true;
        }

        // ------------------------------------------------------------ Aufstellung
        /// <summary>
        /// Plätze rund um ein Feld, von innen nach außen, alle auf derselben Seite von Mauern, Häusern und Wasser: Wer hinter die Mauer geschickt wird, landet nicht davor.
        /// Ist das Feld selbst belegt, geht es vom nächsten freien aus, und zwar auf der Seite, auf der die Gruppe steht (nx, ny).
        /// </summary>
        bool Muster(int tx, int ty, int count, int team, List<(int, int)> l, int nx, int ny)
        {
            const int R = 14, W = 2 * R + 1; int sx = -1, sy = -1; long near = long.MaxValue;
            for (int r = 0; r < 5 && sx < 0; r++) for (int y = ty - r; y <= ty + r; y++) for (int x = tx - r; x <= tx + r; x++)
                    {
                        if (Math.Max(Math.Abs(x - tx), Math.Abs(y - ty)) != r || !Paths.Passable(x, y, team)) continue;
                        long d = nx < 0 ? 0 : (long)(x - nx) * (x - nx) + (long)(y - ny) * (y - ny); if (d < near) { near = d; sx = x; sy = y; }
                    }
            if (sx < 0) return false; bool gate = Block[sy * Size + sx] >= 10; var steps = new int[W * W]; var q = new List<int> { R * W + R }; steps[R * W + R] = 1;
            bool Open(int x, int y) => Paths.Passable(x, y, team) && (gate || Block[y * Size + x] < 10);
            for (int i = 0; i < q.Count; i++)
            {
                int a = q[i] % W, b = q[i] / W, x = sx + a - R, y = sy + b - R;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    {
                        int c = a + dx, d = b + dy; if (dx == 0 && dy == 0 || c < 0 || d < 0 || c >= W || d >= W || steps[d * W + c] != 0 || !Open(x + dx, y + dy) || dx != 0 && dy != 0 && (!Open(x + dx, y) || !Open(x, y + dy))) continue;
                        steps[d * W + c] = steps[b * W + a] + 1; q.Add(d * W + c);
                    }
            }
            for (int r = 0; r <= R && l.Count < count; r++) for (int b = R - r; b <= R + r; b++) for (int a = R - r; a <= R + r; a++)
                    { if (Math.Max(Math.Abs(a - R), Math.Abs(b - R)) != r || l.Count >= count || steps[b * W + a] == 0 || steps[b * W + a] > r + 3) continue; l.Add((sx + a - R, sy + b - R)); steps[b * W + a] = 0; }
            // Kein Platz mehr in der Nähe: der Reihe nach, wie man hinkommt
            foreach (int i in q) { if (l.Count >= count) break; if (steps[i] == 0) continue; l.Add((sx + i % W - R, sy + i / W - R)); }
            while (l.Count < count) l.Add((sx, sy)); return true;
        }
    }
}
