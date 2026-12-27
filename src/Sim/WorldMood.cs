using System;

namespace Grenzmark.Sim
{
    /// <summary>Was auf die Stimmung wirkt, in Punkten; die Leute nähern sich Schritt für Schritt dem Ziel.</summary>
    public struct Sway
    {
        public int Tax, Food, Bread, Beer, Marks, Grief, Crowd, Faith;
        public int Goal => FMath.Clamp(50 + Tax + Food + Bread + Beer + Marks + Grief + Crowd + Faith, 0, 100);
    }

    /// <summary>
    /// Leben in der Siedlung: Rationen, Steuern, Bier und die Stimmung, die daraus entsteht. Sie bestimmt das Arbeitstempo;
    /// aus einer elenden Siedlung gehen Leute fort, in eine blühende ziehen welche zu. Rechnet einmal je Sekunde.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>Je Stufe: Silber je Siedler und Rationen je Kopf in Hälften je Minute, dazu die Wirkung auf die Stimmung.</summary>
        public static readonly int[] TaxHalves = { 0, 1, 2, 4 }, TaxMood = { 0, -7, -15, -30 }, RationHalves = { 0, 1, 2, 4 }, RationMood = { -50, -20, 0, 15 };
        public static readonly string[] TaxNames = { "keine", "niedrig", "mittel", "hoch" }, RationNames = { "keine", "halbe", "volle", "doppelte" };
        public const int BreadMood = 15, BeerMood = 20, CrowdMood = -8, BreadRations = 3, HeadsPerBeer = 4;
        /// <summary>Unter dieser Stimmung gehen Leute fort, ab jener ziehen welche zu, solange die Siedlung nicht zu groß ist.</summary>
        public const int Leaving = 25, Joining = 80, JoinLimit = 45, Core = 4;

        /// <summary>Arbeitstempo in Prozent beim Sammeln, im Handwerk und bei der Ausbildung: 80 bis 120.</summary>
        public int Vigor(int player) => 100 + (Players[player].Mood - 50) * 2 / 5;
        public int SettlersOf(int player)
        {
            int n = 0; foreach (var u in Units) if (u.Owner == player && u.Kind == Kind.Settler && !u.Dead && u.Order != Order.Leave) n++;
            if (Setup.Rules > 6) foreach (var b in Buildings) if (b.Crew != null) foreach (var c in b.Crew) if (c.Owner == player && c.Kind == Kind.Settler) n++; return n;      // auch wer drinnen Schutz sucht
        }
        /// <summary>So viele Leute finden in den Schenken Platz.</summary>
        public int GuestsOf(int player) { int n = 0; foreach (var b in Buildings) if (b.Owner == player && b.Built && !b.Dead) n += b.Def.Guests; return Math.Min(n, Players[player].Pop); }

        public Sway SwayOf(Player p)
        {
            var s = new Sway { Tax = TaxMood[p.Tax], Food = p.Ration == 0 ? RationMood[0] : (RationMood[p.Ration] * p.Fed + RationMood[0] * (100 - p.Fed)) / 100, Beer = BeerMood * p.Merry / 100, Grief = -p.Grief };
            s.Bread = p.Ration == 0 ? 0 : BreadMood * p.Loaf * Math.Min(2, RationHalves[p.Ration]) / 200;
            foreach (var m in Markers) if (m.Owner >= 0 && TeamOf(m.Owner) == p.Team && s.Marks < 6) s.Marks += 2;
            if (p.Pop >= p.PopCap && p.PopCap < Defs.MaxPop) s.Crowd = CrowdMood;
            s.Faith = FaithOf(p.Id);
            return s;
        }
        static void Mourn(Player p) => p.Grief = Math.Min(15, p.Grief + 3);
        /// <summary>Gleitender Mittelwert auf ganzen Zahlen, der sein Ziel auch erreicht.</summary>
        static int Ease(int a, int b) => Math.Abs(b - a) < 4 ? b : a + (b - a) / 3;

        void StepMood()
        {
            foreach (var p in Players)
            {
                if (!p.Active || p.Defeated || p.Raider) continue;
                Dine(p); Drink(p); p.Purse += SettlersOf(p.Id) * TaxHalves[p.Tax] + AlmsOf(p); p.Stock[3] += p.Purse / 120; p.Purse %= 120;
                if (Tick % 40 == 10) p.Mood += Math.Sign(SwayOf(p).Goal - p.Mood);
                if (Tick % 200 == 10) Reckon(p);
            }
        }
        /// <summary>
        /// Jeder Kopf hat Anspruch auf seine Ration. Ist das Lager gerade leer, warten die Leute bis zu einer Minute auf ihr Essen und holen es dann nach;
        /// erst danach fällt eine Ration aus. Brot kommt zuerst auf den Tisch.
        /// </summary>
        void Dine(Player p)
        {
            int share = p.Pop * RationHalves[p.Ration]; p.Appetite += share;     // 120 = eine Ration
            while (p.Appetite >= 120)
            {
                if (p.Crumbs == 0 && p.Stock[(int)Res.Bread] > 0) { p.Stock[(int)Res.Bread]--; p.Crumbs = BreadRations; }
                if (p.Crumbs > 0) { p.Crumbs--; p.Loaves++; } else if (p.Stock[0] > 0) p.Stock[0]--; else break;
                p.Appetite -= 120; p.Meals++;
            }
            while (p.Appetite >= 120 + share * 60) { p.Appetite -= 120; p.Meals++; p.Missed++; }
        }
        void Drink(Player p)
        {
            int guests = GuestsOf(p.Id); if (guests == 0) { p.Thirst = 0; return; }
            p.Thirst += guests;     // 60 * HeadsPerBeer = ein Bier
            while (p.Thirst >= 60 * HeadsPerBeer && p.Stock[(int)Res.Beer] > 0) { p.Stock[(int)Res.Beer]--; p.Thirst -= 60 * HeadsPerBeer; p.Rounds++; }
            while (p.Thirst >= (60 + guests) * HeadsPerBeer) { p.Thirst -= 60 * HeadsPerBeer; p.Rounds++; p.Dry++; }
        }
        /// <summary>Alle zehn Sekunden: Wie gut waren die Leute versorgt? Will jemand fort oder herziehen?</summary>
        void Reckon(Player p)
        {
            // In kleinen Siedlungen vergeht mehr Zeit, als bis zur nächsten Ration oder Runde: Dann zählt, ob etwas da ist
            if (p.Meals > 0) p.Fed = Ease(p.Fed, 100 - 100 * p.Missed / p.Meals); if (p.Meals > 0 || p.Crumbs > 0) p.Loaf = Ease(p.Loaf, p.Meals > 0 ? 100 * p.Loaves / p.Meals : 100);
            if (p.Missed > 0) Raise(Ev.Hunger, 0, 0, p.Id);
            int guests = GuestsOf(p.Id); if (guests == 0) p.Merry = Ease(p.Merry, 0); else if (p.Rounds > 0 || p.Stock[(int)Res.Beer] > 0) p.Merry = Ease(p.Merry, (p.Rounds > 0 ? 100 * (p.Rounds - p.Dry) / p.Rounds : 100) * guests / Math.Max(1, p.Pop));
            p.Meals = p.Loaves = p.Missed = p.Rounds = p.Dry = 0; if (p.Grief > 0) p.Grief--;
            if (p.Mood < Leaving) { p.Drift = Math.Min(p.Drift, 0) - 1; if (p.Drift <= -2) { p.Drift = 0; Depart(p); } }
            else if (p.Mood >= Joining && p.Pop < p.PopCap && SettlersOf(p.Id) < JoinLimit) { p.Drift = Math.Max(p.Drift, 0) + 1; if (p.Drift >= 4 && !p.Alarm && Bands.Count == 0) { p.Drift = 0; Welcome(p); } }
            else p.Drift = 0;
        }
        /// <summary>Ein Siedler packt sein Bündel und geht zum Kartenrand; ein kleiner Kern bleibt immer.</summary>
        void Depart(Player p)
        {
            if (SettlersOf(p.Id) <= Core) return; Entity who = null;
            foreach (var u in Units) if (u.Owner == p.Id && u.Kind == Kind.Settler && !u.Dead && u.Order != Order.Leave && (who == null || u.Order == Order.Idle && who.Order != Order.Idle)) who = u;
            if (who == null) return; who.Fled = false;
            Verge(who.X, who.Y, RegionAt(who.X >> 10, who.Y >> 10), out int x, out int y); SetOrder(who, Order.Leave, 0, x * One + 512, y * One + 512); who.Carry = Res.None; who.CarryAmount = who.WorkAcc = 0;
            Raise(Ev.Leave, who.X, who.Y, p.Id, Kind.Settler);
        }
        void StepLeave(Entity e)
        {
            // Wer keinen Weg hinaus findet, ist nach einer halben Minute trotzdem fort
            if (Walk(e, e.DestX >> 10, e.DestY >> 10, e.DestX >> 10, e.DestY >> 10, 0, e.DestX, e.DestY, 0) || ++e.WorkAcc > 600) e.Dead = e.Left = true;
        }
        /// <summary>Ein Zugezogener kommt vom Kartenrand und meldet sich an der Halle, beim Sammelpunkt oder gleich zur Arbeit.</summary>
        void Welcome(Player p)
        {
            Entity hall = null; foreach (var b in Buildings) if (b.Owner == p.Id && b.Kind == Kind.Hall && b.Built && !b.Dead) { hall = b; break; }
            if (hall == null) return; int home = WayOut(hall); Doorstep(hall, out int dx, out int dy); if (!FindFree(hall.TX, hall.TY, hall.Size, dx, dy, p.Team, out int fx, out int fy, home) && !FindFree(hall.TX, hall.TY, hall.Size, dx, dy, p.Team, out fx, out fy)) return;
            if (!Verge(hall.X, hall.Y, home, out int x, out int y) || FMath.Dist(x, y, hall.TX, hall.TY) > 40) { x = fx; y = fy; }
            var u = AddUnit(Kind.Settler, p.Id, x * One + 512, y * One + 512); p.Pop++; Raise(Ev.Arrive, u.X, u.Y, p.Id, Kind.Settler);
            if (hall.HasRally) { var t = Get(hall.RallyTarget); if (t != null && t.Owner < 0 && t.Yields != Res.None) { StartGather(u, t); return; } if (t != null && Employ(u, t)) return; fx = hall.RallyX >> 10; fy = hall.RallyY >> 10; }
            SetOrder(u, Order.Move, 0, fx * One + 512, fy * One + 512); u.Fresh = true;
        }
        /// <summary>Nächstes begehbares Feld am Kartenrand, das von hier aus zu Fuß erreichbar ist.</summary>
        bool Verge(int px, int py, int home, out int bx, out int by)
        {
            bx = px >> 10; by = py >> 10; long best = long.MaxValue;
            for (int i = 1; i < Size - 1; i++)
                for (int side = 0; side < 4; side++)
                {
                    int x = side == 0 ? 1 : side == 1 ? Size - 2 : i, y = side == 2 ? 1 : side == 3 ? Size - 2 : i; if (region[y * Size + x] != home) continue;
                    long dx = x * One + 512 - px, dy = y * One + 512 - py, d = dx * dx + dy * dy; if (d < best) { best = d; bx = x; by = y; }
                }
            return best != long.MaxValue;
        }
    }
}
