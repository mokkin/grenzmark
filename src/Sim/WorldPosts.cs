using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Dauerbefehle: Wer die Stellung hält, setzt niemandem nach; wer ein Gebiet bewacht, kämpft nur darin und kehrt danach auf seinen Platz zurück.</summary>
    public enum Watch : byte { None, Hold, Guard }

    /// <summary>„Stellung halten“ und „Gebiet bewachen“, dazu Siedler, die sich ihrer Haut wehren.</summary>
    public sealed partial class World
    {
        /// <summary>Umkreis eines bewachten Gebiets in Feldern.</summary>
        public const int GuardMin = 3, GuardMax = 14, GuardUsual = 6;
        /// <summary>Kann diese Einheit Stellung halten oder ein Gebiet bewachen?</summary>
        public static bool Watches(Entity e) => e.IsMilitary && e.Kind != Kind.Scout && e.Kind != Kind.SiegeTower && (e.Def.Attack > 0 || e.Kind == Kind.Healer) && e.Kind != Kind.FireShip;

        void Hold(Entity e)
        {
            if (!Watches(e) || e.Climb > 0) return;
            SetOrder(e, Order.Idle, 0, e.X, e.Y); Station(e, Watch.Hold, e.X, e.Y);
        }
        static void Station(Entity e, Watch what, int x, int y) { e.Watch = what; e.PostX = x; e.PostY = y; }

        /// <summary>Verteilt eine Gruppe über das Gebiet: Schützen und Gerät zur Mitte, Nahkämpfer nach außen, dazwischen Abstand.</summary>
        void Patrol(List<Entity> group, int cx, int cy, int tiles, int team)
        {
            var men = group.FindAll(e => Watches(e)); if (men.Count == 0) return; tiles = FMath.Clamp(tiles, GuardMin, GuardMax); int radius = tiles * One; var ships = men.FindAll(e => e.IsShip); men.RemoveAll(e => e.IsShip);
            if (ships.Count > 0) { Voyage(ships, cx, cy, false); foreach (var e in ships) Ward(e, e.DestX, e.DestY); }
            var deck = men.FindAll(e => WantUp(e, cx, cy) == 1); if (deck.Count > 0) { men.RemoveAll(e => deck.Contains(e)); var up = DeckSpots(cx >> 10, cy >> 10, deck.Count, TeamOf(deck[0].Owner)); for (int i = 0; i < deck.Count; i++) { var (x, y) = up[i % up.Count]; Go(deck[i], x, y); } }
            if (men.Count == 0) return;
            int mx = 0, my = 0; foreach (var e in men) { mx += e.X >> 10; my += e.Y >> 10; }
            // Nicht weiter auseinander, als dass einer dem anderen helfen kann: Wenige bleiben näher an der Mitte
            int spread = Math.Min(radius * 4 / 5, One + 9 * FMath.Sqrt(men.Count * One * One) / 5); var room = Formation(cx >> 10, cy >> 10, (2 * tiles + 1) * (2 * tiles + 1), team, mx / men.Count, my / men.Count); var all = new List<(int, int)>(); var seen = new HashSet<(int, int)>();
            foreach (var (x, y) in room) if (seen.Add((x, y)) && FMath.Dist(x * One + 512, y * One + 512, cx, cy) <= spread) all.Add((x, y)); if (all.Count == 0) all.Add(room[0]);
            // Jeder Nächste dorthin, wo er von allen anderen am weitesten weg steht; zuletzt die Mitte zuerst
            var spots = new List<(int, int)>(); var near = new int[all.Count]; Array.Fill(near, int.MaxValue); int pick = 0; for (int i = 1; i < all.Count; i++) if (Off(all[i]) < Off(all[pick])) pick = i;
            while (spots.Count < men.Count) { var (px, py) = all[pick]; spots.Add((px, py)); pick = 0; for (int i = 0; i < all.Count; i++) { int dx = all[i].Item1 - px, dy = all[i].Item2 - py; near[i] = Math.Min(near[i], dx * dx + dy * dy); if (near[i] > near[pick]) pick = i; } }
            spots.Sort((a, b) => { int d = Off(a).CompareTo(Off(b)); return d != 0 ? d : a.CompareTo(b); }); int Off((int, int) t) => FMath.Dist(t.Item1 * One + 512, t.Item2 * One + 512, cx, cy);
            men.Sort((a, b) => { int d = Rear(b).CompareTo(Rear(a)); return d != 0 ? d : a.Id.CompareTo(b.Id); }); int at = 0;
            foreach (bool rear in new[] { true, false })
            {
                int n = men.FindAll(e => Rear(e) == (rear ? 1 : 0)).Count; var mine = men.FindAll(e => Rear(e) == (rear ? 1 : 0));
                for (int i = 0; i < n; i++) { var (x, y) = spots[at++]; Entity best = null; int bd = int.MaxValue; foreach (var e in mine) { int d = FMath.Dist(e.X, e.Y, x * One + 512, y * One + 512); if (d < bd) { bd = d; best = e; } } mine.Remove(best); Go(best, x, y); }
            }
            int Rear(Entity e) => e.Def.Pierce || e.Def.Lob || e.Kind == Kind.Healer ? 1 : 0;
            void Go(Entity e, int x, int y) { int px = x * One + 512, py = y * One + 512; SetOrder(e, Order.Move, 0, px, py); Ward(e, px, py); }
            void Ward(Entity e, int x, int y) { Station(e, Watch.Guard, x, y); e.WardX = cx; e.WardY = cy; e.WardR = radius; }
        }
        /// <summary>Darf er von selbst auf dieses Ziel losgehen? d: Abstand dorthin. Auf ausdrücklichen Befehl darf er alles.</summary>
        bool Allowed(Entity e, Entity t, int d)
        {
            if (e.Watch == Watch.None || e.Order == Order.Attack && !e.Auto) return true;
            if (d <= Grip(e)) return true;
            return e.Watch == Watch.Guard && FMath.Dist(e.WardX, e.WardY, t.X, t.Y) <= e.WardR + t.Size * One / 2;
        }
        /// <summary>So weit reicht er, ohne sich vom Fleck zu rühren.</summary>
        int Grip(Entity e) => e.Kind == Kind.Healer ? e.Def.Range : Math.Max(RangeOf(e), 700);
        bool InWard(Entity e) => FMath.Dist(e.X, e.Y, e.WardX, e.WardY) <= e.WardR + One;
        /// <summary>Zurück auf den Platz, wenn dort niemand mehr zu bekämpfen ist. Unterwegs bleibt er wachsam.</summary>
        void ToPost(Entity e)
        {
            e.Target = 0; e.Path = null; e.PathGoal = -1; e.Order = Order.Idle; e.Auto = true; if (Engage(e, false)) return;
            if (FMath.Dist(e.X, e.Y, e.PostX, e.PostY) <= One) { if (e.Watch == Watch.Hold && !e.IsShip) return; e.HomeX = e.X; e.HomeY = e.Y; return; }
            e.Order = Order.Move; e.DestX = e.HomeX = e.PostX; e.DestY = e.HomeY = e.PostY; e.Fails = 0; e.RepathAt = 0;
        }

        // ------------------------------------------------------------ Wehrhafte Siedler
        /// <summary>Zusätzlicher Schaden, den Siedler mit Axt und Hacke an Belagerungsgerät anrichten.</summary>
        public const int Wrecking = 4;
        /// <summary>So nah muss ein Geschütz heran sein, damit untätige und arbeitende Siedler von selbst darauf losgehen.</summary>
        const int Alarm = 6 * One, Toil = 4 * One;
        /// <summary>Geht auf ein Geschütz in der Nähe los, wenn es nicht bewacht wird.</summary>
        void Rouse(Entity e)
        {
            if (e.Fled) return; bool idle = e.Order == Order.Idle; if (!idle && e.Order != Order.Gather && e.Order != Order.Return && e.Order != Order.Build && e.Order != Order.Work && e.Order != Order.Repair || e.Up || e.Climb > 0 || e.Hp * 3 < e.MaxHp) return;
            Entity engine = null; int bd = (idle ? Alarm : Toil) + 1; Around(e.X, e.Y, bd, u => { if ((u.Def.Tags & Tag.Siege) == 0 || u.Up || !Hostile(e.Owner, u.Owner)) return; int d = DistTo(e.X, e.Y, u); if (d < bd && InReach(e, u, d)) { bd = d; engine = u; } }); if (engine == null) return;
            int foes = 0, own = 0; Around(engine.X, engine.Y, 5 * One, u => { bool siege = (u.Def.Tags & Tag.Siege) != 0; if (Hostile(e.Owner, u.Owner)) { if (u.IsMilitary && !siege && u.Kind != Kind.Healer && u.Kind != Kind.Scout) foes++; } else if (TeamOf(u.Owner) == TeamOf(e.Owner) && !siege) own += u.IsMilitary ? 3 : 1; });
            if (own > foes * 3) Defend(e, engine);
        }
        /// <summary>Lässt die Arbeit liegen und schlägt zu; danach geht es dort weiter, wo er aufgehört hat.</summary>
        void Defend(Entity e, Entity t)
        {
            if (e.Order != Order.Attack) { e.Duty = e.Order; e.DutyAt = e.Target; e.HomeX = e.X; e.HomeY = e.Y; }
            AutoAttack(e, t);
        }
        void Around(int x, int y, int range, Action<Entity> each)
        {
            int r = (range >> 12) + 1, cx = x >> 12, cy = y >> 12;
            for (int gy = Math.Max(0, cy - r); gy <= Math.Min(cellN - 1, cy + r); gy++) for (int gx = Math.Max(0, cx - r); gx <= Math.Min(cellN - 1, cx + r); gx++)
                    foreach (var u in cells[gy * cellN + gx]) if (!u.Dead && u.Inside == 0 && FMath.Dist(x, y, u.X, u.Y) <= range + 360) each(u);
        }
        /// <summary>Zurück an die Arbeit, die beim Angriff liegen blieb.</summary>
        void BackToWork(Entity e)
        {
            var o = e.Duty; var t = Get(e.DutyAt); e.Duty = Order.Idle; e.DutyAt = 0; bool there = t != null && !t.Dead;
            if (there && t.IsBuilding && (o == Order.Gather || o == Order.Work) && Employ(e, t)) return;
            if (o == Order.Gather) { if (there && !t.IsBuilding) StartGather(e, t); else NextNode(e); return; }
            if (o == Order.Return) { GoReturn(e); return; }
            if (o == Order.Build && there || o == Order.Repair && Mends(e, t)) { SetOrder(e, o, t.Id, t.X, t.Y); return; }
            if (FMath.Dist(e.X, e.Y, e.HomeX, e.HomeY) > One) SetOrder(e, Order.Move, 0, e.HomeX, e.HomeY); else SetOrder(e, Order.Idle, 0, e.X, e.Y);
        }
    }
}
