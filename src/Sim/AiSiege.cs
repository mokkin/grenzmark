using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Belagerung durch den Computergegner: Steht ein Feind hinter Steinmauern, baut er Türme und bildet Mineure aus.
    /// Vor dem Auszug steigt Fußvolk ein, das Heer wartet vor der Burg, bis der Turm heran ist, dann stürmen alle zugleich.
    /// </summary>
    sealed partial class Ai
    {
        bool walled, held, shut; int judged, judgedAt;
        int boarding, waiting, begun, stageX, stageY;

        static bool Train(Entity u) => u.Kind == Kind.SiegeTower || u.Kind == Kind.Sapper;

        /// <summary>Bildet Turm und Mineure aus, sobald es sich lohnt. true: Der Werkhof ist damit belegt und baut vorerst nichts anderes.</summary>
        bool Besiege()
        {
            if (S.Storm == 0 || P.Era < 2) return false; if (w.Tick / S.Interval % (600 / S.Interval) == 0) walled = FoeWalled();
            var shop = First(Kind.Workshop); if (!walled || danger || army.Count < 10 || shop == null) return false;
            int towers = 0, sappers = 0; foreach (var u in army) if (u.Kind == Kind.SiegeTower) towers++; else if (u.Kind == Kind.Sapper) sappers++;
            foreach (var q in shop.Queue) if (q.Kind == Kind.SiegeTower) towers++; else if (q.Kind == Kind.Sapper) sappers++;
            var k = towers < S.Storm && towers * 2 <= sappers ? Kind.SiegeTower : sappers < S.Storm + 1 ? Kind.Sapper : towers < S.Storm ? Kind.SiegeTower : Kind.None;
            if (k == Kind.None) return false; if (shop.Queue.Count < 2 && (waiting > 0 || Spare(w.CostOf(P.Id, k)))) Do(Cmd.Train, shop, 0, 0, 0, (byte)k); return true;
        }
        /// <summary>Liegt dieses Ziel hinter einer geschlossenen Mauer? Gilt für einige Sekunden, denn die Suche ist teuer, wenn es keinen Weg gibt.</summary>
        bool Enclosed(Entity goal)
        {
            if (S.Storm == 0 || !walled || goal == null || goal.Kind == Kind.Marker) return false; if (goal.Id == judged && w.Tick - judgedAt < 400) return shut;
            var from = army.Find(u => u.Inside == 0 && !u.Up && u.Climb == 0); if (from == null) return false; judged = goal.Id; judgedAt = w.Tick;
            w.Paths.Find(from.X >> 10, from.Y >> 10, goal.X >> 10, goal.Y >> 10, goal.X >> 10, goal.Y >> 10, goal.Size, P.Team, out bool free); shut = !free; return shut;
        }
        /// <summary>Gegen eine Burg zieht er erst los, wenn Turm oder Mineure bereitstehen, wartet darauf aber nicht ewig.</summary>
        bool Equipped()
        {
            int towers = 0, sappers = 0; foreach (var u in army) if (u.Kind == Kind.SiegeTower) towers++; else if (u.Kind == Kind.Sapper) sappers++;
            if (towers > 0 || sappers > 1) { waiting = 0; return true; } if (waiting == 0) waiting = w.Tick; return w.Tick - waiting > 4800;
        }

        /// <summary>Schickt Fußvolk aus der Umgebung in einen Turm: bis zu drei Schützen für die Plattform, sonst Nahkämpfer. Liefert, wie viele noch unterwegs sind.</summary>
        int Man(Entity t, int range)
        {
            int bows = 0, blades = 0, coming = 0; foreach (var c in t.Crew) if (c.Def.Pierce) bows++; else blades++;
            foreach (var u in army) if (u.Order == Order.Board && u.Target == t.Id) { coming++; if (u.Def.Pierce) bows++; else blades++; }
            if (bows + blades > 5) return coming;
            var men = army.FindAll(u => u.Order != Order.Board && u.Order != Order.Attack && u.Kind != Kind.Healer && u.Kind != Kind.Sapper && w.Boards(u, t) && FMath.Dist(u.X, u.Y, t.X, t.Y) < range * One);
            men.Sort((a, b) => { int d = FMath.Dist(a.X, a.Y, t.X, t.Y).CompareTo(FMath.Dist(b.X, b.Y, t.X, t.Y)); return d != 0 ? d : a.Id.CompareTo(b.Id); });
            foreach (var u in men)
            {
                if (u.Def.Pierce ? bows >= World.Platform : blades >= t.Def.Crew - World.Platform) continue; if (u.Def.Pierce) bows++; else blades++;
                Do(Cmd.Board, u, t.Id, t.X, t.Y); coming++;
            }
            return coming;
        }
        /// <summary>Alle Türme vor dem Sturm besetzen. true: Es kann losgehen, alle sind an Bord oder haben lange genug gebraucht.</summary>
        bool Aboard()
        {
            int coming = 0; foreach (var t in army.ToArray()) if (t.Kind == Kind.SiegeTower) coming += Man(t, 30);
            if (coming == 0) { boarding = 0; return true; }
            if (boarding == 0) boarding = w.Tick; return w.Tick - boarding > 900;
        }
        /// <summary>Türme, die erst während des Angriffs fertig werden, warten auf neue Leute aus den Kasernen und kommen dann nach.</summary>
        bool Recruiting(Entity t) => t.Kind == Kind.SiegeTower && t.Bridge == 0 && t.Crew.Count < 5 && w.Tick - begun < 6000 && First(Kind.Workshop) is Entity shop && w.DistTo(t.X, t.Y, shop) < 8 * One && (Man(t, 14) > 0 || t.Crew.Count == 0);

        /// <summary>Türme sind langsam: Solange noch einer unterwegs ist, sammelt sich das Heer vor der Burg außer Schussweite.</summary>
        bool Holding(Entity goal)
        {
            if (goal.Kind == Kind.Marker || w.Tick - begun > 4200) return false; bool slow = false;
            foreach (var u in army) if (u.Kind == Kind.SiegeTower && u.Crew.Count > 0 && u.Order == Order.AttackMove && FMath.Dist(u.X, u.Y, goal.X, goal.Y) > 19 * One) slow = true; if (!slow) return false;
            int hx = P.StartX * One, hy = P.StartY * One, d = Math.Max(1, FMath.Dist(goal.X, goal.Y, hx, hy)), away = Math.Min(d, 18 * One); stageX = goal.X + (int)((long)(hx - goal.X) * away / d); stageY = goal.Y + (int)((long)(hy - goal.Y) * away / d); return true;
        }

        /// <summary>Nach dem Angriff kehren die Türme um, samt den Schützen auf der Plattform.</summary>
        void Withdraw(int x, int y)
        {
            foreach (var u in army)
            {
                if (u.Kind != Kind.SiegeTower || u.Order == Order.Unload || FMath.Dist(u.X, u.Y, x, y) < 9 * One || u.Order == Order.Move) continue;
                // Wer gerade Leute hinüberlässt, bringt das erst zu Ende
                if (u.Order == Order.Dock && u.Crew.Exists(c => !c.Def.Pierce)) continue; Do(Cmd.Move, u, 0, x, y);
            }
        }

        /// <summary>Fremde Stolleneingänge in der Nähe eigener Bauwerke.</summary>
        Entity Burrow()
        {
            if (!S.Learns) return null; Entity best = null; int bd = 11 * One;
            foreach (var t in w.Buildings) if (t.Kind == Kind.Tunnel && !t.Dead && w.Hostile(P.Id, t.Owner)) foreach (var b in mine) { int d = w.DistTo(t.X, t.Y, b); if (d < bd) { bd = d; best = t; } }
            return best;
        }
    }
}
