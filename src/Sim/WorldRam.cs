using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Belagerungsgerät braucht Platz: Rammböcke stellen sich gerade vor die Wand, und kein Gerät parkt in Mauern oder ineinander.</summary>
    public sealed partial class World
    {
        /// <summary>So weit steht die Mitte des Rammbocks vor der Wand: Der Rumpf bleibt frei davor, nur der Kopf des schwingenden Stamms trifft sie (Motion: Batter).</summary>
        public const int RamStand = 1360;
        const int RamSlack = 70, Bulk = 470;
        static bool Engine(Entity e) => (e.Def.Tags & Tag.Siege) != 0 && e.Kind != Kind.Sapper;
        /// <summary>Steht an seinem Platz vor der Wand: Dort lässt er sich von niemandem verschieben.</summary>
        public bool Planted(Entity e) => Berthed(e) && Math.Abs(e.X - e.SpotX) <= RamSlack && Math.Abs(e.Y - e.SpotY) <= RamSlack;

        /// <summary>Rammbock gegen Bauwerk: Platz suchen, gerade davor rollen (wer zu dicht steht, rückwärts), dann zustoßen. false: Hier ist kein Platz, dann zählt wie bei allen die Nähe.</summary>
        bool Batter(Entity e, Entity t)
        {
            if (e.Stand != t.Id || (Tick + e.Id) % 20 == 0 && !Planted(e)) { if (!Berth(e, t)) { e.Stand = 0; return Beside(e, t); } }
            if (Planted(e)) { e.Path = null; if (e.X != e.SpotX || e.Y != e.SpotY) { MoveTo(e, e.SpotX, e.SpotY); e.NextAttack = Math.Max(e.NextAttack, Tick + 24); return true; } if (Tick >= e.NextAttack) { e.NextAttack = Tick + CooldownOf(e); e.LastAttackTick = Tick; Strike(e, t, 0); } return true; }
            int x = e.SpotX, y = e.SpotY, team = TeamOf(e.Owner);
            if (FMath.Dist(e.X, e.Y, x, y) < 5 * One / 2 && Paths.Line(e.X, e.Y, x, y, team)) { e.Path = null; MoveTo(e, x, y); return true; }
            if (Walk(e, x >> 10, y >> 10, x >> 10, y >> 10, 0, x, y, 0) && !e.PathComplete) { e.Stand = 0; return false; }
            // Der Weg endet vor einer Mauer: Die kommt zuerst dran, und zwar bevor der Rammbock daran stößt
            if (Blocked(e) && e.Path.Count - e.PathPos <= 3) BreakThrough(e, true); return true;
        }
        bool Lane(int x, int y, int d, int team) => Paths.Passable(x >> 10, y >> 10, team) && Paths.Passable((x >> 10) - SX[d], (y >> 10) - SY[d], team);
        bool Vacant(Entity e, int x, int y, int d)
        {
            foreach (var u in Units)
            {
                if (u == e || u.Dead) continue; if (Berthed(u) && FMath.Dist(u.SpotX, u.SpotY, x, y) < 1120) return false;
                if (u.Kind == Kind.SiegeTower && (u.Order == Order.Dock || u.RampAt >= 0) && Math.Abs(u.SpotX * One + 512 - x) < 900 + (d < 2 ? One : 0) && Math.Abs(u.SpotY * One + 512 - y) < 900 + (d < 2 ? 0 : One)) return false;
            }
            return true;
        }
        /// <summary>Hat einen Platz vor seinem Ziel belegt, auch wenn er noch dorthin unterwegs ist.</summary>
        static bool Berthed(Entity u) => u.Kind == Kind.Ram && !u.Dead && u.Order == Order.Attack && u.Stand != 0 && u.Stand == u.Target;
        /// <summary>Steht oder kommt auf dieses Feld ein Rammbock, oder schlägt sein Stamm darüber hinweg?</summary>
        bool Rammed(int x, int y)
        {
            foreach (var u in Units) if (Berthed(u)) { int a = u.SpotX >> 10, b = u.SpotY >> 10; if (b == y && a == x || a + SX[u.Facing] == x && b + SY[u.Facing] == y) return true; } return false;
        }
        /// <summary>Sucht den nächsten freien Platz vor einer Seite des Bauwerks. An langen Mauern stehen bis zu drei Schulter an Schulter und schlagen dieselbe Bresche, aber alle auf der Seite, von der sie kommen.</summary>
        bool Berth(Entity e, Entity t)
        {
            int team = TeamOf(e.Owner), s = t.Size, side = -1, bx = 0, by = 0; if (e.Stand == t.Id && Lane(e.SpotX, e.SpotY, e.Facing ^ 1, team) && Vacant(e, e.SpotX, e.SpotY, e.Facing ^ 1)) return true;
            long best = long.MaxValue; bool wall = Rampart(t.Kind) || t.Def.Deck;
            for (int d = 0; d < 4; d++)
            {
                int ahead = d == 0 ? e.X - (t.TX + s) * One : d == 1 ? t.TX * One - e.X : d == 2 ? e.Y - (t.TY + s) * One : t.TY * One - e.Y; if (wall && ahead < 0) continue;
                for (int i = -1; i <= s; i++)
                {
                    int fx = d == 0 ? t.TX + s : d == 1 ? t.TX - 1 : t.TX + i, fy = d < 2 ? t.TY + i : d == 2 ? t.TY + s : t.TY - 1; bool beside = i < 0 || i == s;     // Feld unmittelbar vor der Wand
                    int x = d == 0 ? (t.TX + s) * One + RamStand : d == 1 ? t.TX * One - RamStand : fx * One + 512, y = d == 2 ? (t.TY + s) * One + RamStand : d == 3 ? t.TY * One - RamStand : fy * One + 512;
                    if (!Lane(x, y, d, team)) continue; if (beside) { var n = Get(Occ[(fy - SY[d]) * Size + fx - SX[d]]); if (n == null || !n.IsBuilding || !n.Built || n.Def.Work || !Hostile(e.Owner, n.Owner)) continue; }
                    if (beside) { int off = i < 0 ? -150 : 150; if (d < 2) y += off; else x += off; }      // Dächer nebeneinander, nicht ineinander
                    if (!Vacant(e, x, y, d)) continue; long dx = x - e.X, dy = y - e.Y, dist = dx * dx + dy * dy + (beside ? 30L * One * One : 0) + (ahead < 0 ? 9L * One * One : 0); if (dist < best) { best = dist; side = d; bx = x; by = y; }
                }
            }
            if (side < 0) return false; e.Stand = t.Id; e.SpotX = bx; e.SpotY = by; e.Facing = side ^ 1; return true;
        }
        /// <summary>Vor diesem Mauerstück ist kein Platz mehr: das nächste daneben, danach wieder das befohlene.</summary>
        bool Beside(Entity e, Entity t)
        {
            if (!Rampart(t.Kind) && !t.Def.Deck) return false; Entity best = null; int bd = int.MaxValue;
            foreach (var b in Buildings)
            {
                if (b == t || b.Dead || !b.Built || b.Def.Work || !Rampart(b.Kind) && !b.Def.Deck || !Hostile(e.Owner, b.Owner) || FMath.Dist(b.X, b.Y, t.X, t.Y) > 7 * One) continue;
                int d = DistTo(e.X, e.Y, b); if (d >= bd || !Berth(e, b)) continue; bd = d; best = b;
            }
            e.Stand = 0; if (best == null) return false; bool ordered = !e.Auto; AutoAttack(e, best); if (ordered) { e.ResumeAttackMove = true; e.Aim = t.Id; } return true;
        }

        /// <summary>Hat ein Gerät auf diesem Feld ringsum Luft?</summary>
        bool Roomy(int x, int y, int team)
        {
            for (int b = y - 1; b <= y + 1; b++) for (int a = x - 1; a <= x + 1; a++) if (!Paths.Passable(a, b, team)) return false; return true;
        }
        /// <summary>Stellplatz für ein Gerät nahe dem gewünschten Feld: ringsum ein Feld Luft und zwei Felder Abstand zu den anderen; vor einer Mauer auf der Seite, auf der es steht (nx, ny). Ist nichts frei, bleibt es beim gewünschten.</summary>
        (int, int) Park(int x, int y, int team, List<(int, int)> used, int nx, int ny)
        {
            bool Fits(int a, int b) { if (!Roomy(a, b, team)) return false; foreach (var (c, d) in used) if (Math.Max(Math.Abs(a - c), Math.Abs(b - d)) < 2) return false; return true; }
            if (Block[y * Size + x] < 10 && !Fits(x, y)) { var l = new List<(int, int)>(); if (Muster(x, y, 120, team, l, nx, ny)) foreach (var (a, b) in l) if (Fits(a, b)) { x = a; y = b; break; } }
            used.Add((x, y)); return (x, y);
        }
    }
}
