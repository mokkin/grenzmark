using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Der Computergegner auf Seekarten: Er baut Häfen, fischt, hält eine Flotte und setzt mit Lastkähnen auf andere Inseln über.
    /// Eine Überfahrt nach der anderen: sammeln, an Bord gehen, landen; wer drüben ist, kämpft dort selbständig weiter.
    /// </summary>
    sealed partial class Ai
    {
        readonly List<Entity> boats = new List<Entity>(), ferries = new List<Entity>(), fleet = new List<Entity>(), away = new List<Entity>();
        /// <summary>Heimatinsel und Leute, die gerade an Bord sind.</summary>
        int isle, aboard;
        bool Naval => w.Setup.Maritime;
        bool Islands => w.Setup.Map == MapType.Inseln;
        /// <summary>Krieger, die nicht zu Hause sind.</summary>
        int Abroad => away.Count + aboard;

        int[] spread;
        /// <summary>Kurzer Lagebericht für die Prüfläufe.</summary>
        internal string Report => $"Leute an [{(spread == null ? "" : string.Join(",", spread))}] Heer daheim {army.Count} drüben {away.Count} an Bord {aboard} Fahrten {trips} Stufe {trip} Kähne {ferries.Count}/{wantFerries} Beute {hunt} Ausfahrt {raid} Gefahr {danger} Fronten {fronts.Count}";
        void Afloat(Entity u)
        {
            if (u.Kind == Kind.FishingBoat) boats.Add(u); else if (u.Kind == Kind.Ferry) ferries.Add(u); else fleet.Add(u);
            if (u.Crew != null) aboard += u.Crew.Count;
        }
        void Send(Cmd c, List<Entity> who, int x, int y, int target = 0, byte arg = 0)
        {
            if (who.Count == 0) return; var ids = new int[who.Count]; for (int i = 0; i < ids.Length; i++) ids[i] = who[i].Id;
            w.Execute(new Command { Type = c, Player = (byte)P.Id, Ids = ids, Target = target, X = x, Y = y, Arg = arg });
        }
        static (int x, int y) Middle(List<Entity> l) { long x = 0, y = 0; foreach (var e in l) { x += e.X; y += e.Y; } return ((int)(x / l.Count), (int)(y / l.Count)); }

        // ------------------------------------------------------------ Hafen und Fischerei
        int nextHarbor;
        /// <summary>Baut den ersten Hafen früh, einen zweiten bei Überfluss. true: Dafür wird gerade gespart.</summary>
        bool Dock()
        {
            int have = Count(Kind.Harbor), n = workers.Count; if (n < (S.Clever ? 8 : 10) || danger || Pending(Kind.Harbor) || w.Tick < nextHarbor) return false;
            if (have >= (S.Camps > 1 && P.Era > 1 && P.Stock[1] > 420 && Islands ? 2 : 1)) return false; if (!w.CanPay(P.Id, w.CostOf(P.Id, Kind.Harbor))) return have == 0;
            int home = w.RegionAt(P.StartX, P.StartY), bx = 0, by = 0, best = int.MaxValue;
            for (int y = P.StartY - 34; y <= P.StartY + 34; y++) for (int x = P.StartX - 34; x <= P.StartX + 34; x++)
                {
                    int far = FMath.Dist(x * 8, y * 8, P.StartX * 8, P.StartY * 8); if (!w.InMap(x, y) || far > 34 * 8 || far * 2 >= best || !w.Quay(x, y, out _) || !w.Borders(x, y, 3, home)) continue;
                    bool blocked = false; for (int i = 0; i < 9 && !blocked; i++) blocked = OnRing(x + i % 3, y + i / 3); if (blocked) continue;
                    int fish = 40 * 8; foreach (var s in w.Nodes) if (s.Kind == Kind.Shoal) fish = Math.Min(fish, FMath.Dist(x * 8, y * 8, s.TX * 8, s.TY * 8));
                    int score = far * 2 + fish; foreach (var b in mine) if (b.Kind == Kind.Harbor && FMath.Dist(b.TX, b.TY, x, y) < 9) score += 400;
                    foreach (var u in w.Units) if (u.IsShip && u.Def.Attack > 0 && w.Hostile(P.Id, u.Owner) && FMath.Dist(u.X >> 10, u.Y >> 10, x, y) < 14) { score += 300; break; }
                    if (score < best) { best = score; bx = x; by = y; }
                }
            var who = best == int.MaxValue ? null : Builder(bx * One, by * One); if (who == null) { nextHarbor = w.Tick + 1200; return false; }
            Do(Cmd.Build, who, 0, bx, by, (byte)Kind.Harbor); return true;
        }
        int Ordered(Kind k) { int n = 0; foreach (var b in mine) if (b.Kind == Kind.Harbor && b.Queue != null) foreach (var q in b.Queue) if (q.Kind == k) n++; return n; }
        /// <summary>Hafen mit der kürzesten Warteschlange.</summary>
        Entity Slip() { Entity best = null; foreach (var b in mine) if (b.Kind == Kind.Harbor && b.Built && b.Queue.Count < 2 && (best == null || b.Queue.Count < best.Queue.Count)) best = b; return best; }

        /// <summary>Alles, was schwimmt. Läuft nach dem Bauen, damit Hafen und Häuser zuerst an ihr Holz kommen.</summary>
        void Seafaring()
        {
            if (!Naval) return; if (P.Has(Tech.Era2) && S.Learns) { var yard = First(Kind.Harbor); if (boats.Count > 3) Research(yard, Tech.Nets); if (fleet.Count > 3) { Research(yard, Tech.Hull); Research(yard, Tech.Rigging); } } else if (S.Learns && boats.Count > 4 && P.Stock[1] > 260) Research(First(Kind.Harbor), Tech.Nets);
            Fish(); Navy(); if (S.Ferries > 0) { Overseas(); Expedition(); }
        }
        void Fish()
        {
            var port = First(Kind.Harbor); if (port == null) return; int shoals = 0, weirs = 0; foreach (var s in w.Nodes) if (s.Kind == Kind.Shoal && FMath.Dist(s.X, s.Y, port.X, port.Y) < 40 * One) shoals++; foreach (var b in mine) if (b.Kind == Kind.Weir) weirs++;
            int want = Math.Min(S.Boats, shoals * 3 / 2 + weirs + 1), have = boats.Count + Ordered(Kind.FishingBoat); if (P.Stock[0] > 700) want = Math.Min(want, 3);
            var slip = Slip(); if (slip != null && have < want && !danger && P.Stock[1] >= 70 + keep[1] / 3) Do(Cmd.Train, slip, 0, 0, 0, (byte)Kind.FishingBoat);
            foreach (var b in boats)
            {
                if (b.Order != Order.Idle) continue; var n = w.FindNode(P.Id, Kind.Shoal, b.X, b.Y, 45 * One, b.X, b.Y, 0, true) ?? w.FindNode(P.Id, Kind.Weir, b.X, b.Y, 45 * One, b.X, b.Y, 0, true) ?? w.FindNode(P.Id, Kind.ShoreFish, b.X, b.Y, 45 * One, b.X, b.Y, 0, true);
                if (n != null) { Do(Cmd.Gather, b, n.Id); continue; }
                if (!w.CanPay(P.Id, w.CostOf(P.Id, Kind.Weir))) continue; bool set = false;
                for (int r = 5; r < 14 && !set; r++) for (int y = port.TY - r; y <= port.TY + r && !set; y++) for (int x = port.TX - r; x <= port.TX + r && !set; x++) if ((Math.Abs(x - port.TX) == r || Math.Abs(y - port.TY) == r) && w.CanPlace(P.Id, Kind.Weir, x, y)) { Do(Cmd.Build, b, 0, x, y, (byte)Kind.Weir); set = true; }
            }
        }

        // ------------------------------------------------------------ Flotte
        int berthTurn, hunt, wantFerries; bool raid; int nextRaid, convoyX, convoyY;
        void Navy()
        {
            var port = First(Kind.Harbor); if (port == null) return; var slip = Slip();
            // Kähne gehen vor: Ohne sie kommt niemand von der Insel
            if (slip != null && ferries.Count + Ordered(Kind.Ferry) < wantFerries) { if (w.CanPay(P.Id, w.CostOf(P.Id, Kind.Ferry))) Do(Cmd.Train, slip, 0, 0, 0, (byte)Kind.Ferry); return; }
            int limit = Islands ? S.Fleet : (S.Fleet + 1) / 2, have = fleet.Count; foreach (var b in mine) if (b.Kind == Kind.Harbor && b.Queue != null) foreach (var q in b.Queue) if (q.Kind != Kind.FishingBoat && q.Kind != Kind.Ferry) have++;
            int hostile = 0; Entity prowler = null; int pd = 13 * One; var guarded = new List<Entity>(mine); guarded.AddRange(boats); guarded.AddRange(ferries);
            foreach (var u in w.Units)
            {
                if (!u.IsShip || u.Dead || !w.Hostile(P.Id, u.Owner)) continue; if (u.Def.Attack > 0) hostile++;
                foreach (var b in guarded) { int d = w.DistTo(u.X, u.Y, b); if (d < pd) { pd = d; prowler = u; } }
            }
            if (S.Learns) limit = Math.Min(limit + 4, Math.Max(limit, hostile * 5 / 4));
            if (P.Era >= 2 && slip != null && have < limit)
            {
                var own = P.Faction == Faction.Normannen ? Kind.Longship : P.Faction == Faction.Byzantiner ? Kind.Dromon : P.Faction == Faction.Wikinger ? Kind.Drekkar : Kind.Cog; int guns = 0; foreach (var u in fleet) if (u.Kind == Kind.ThunderCog) guns++;
                var k = (berthTurn % 5) switch { 1 => own, 3 => own, 2 => hostile > 1 ? Kind.FireShip : Kind.Cog, 4 => P.Has(Tech.Powder) && P.Era >= 3 && guns < 1 + fleet.Count / 4 ? Kind.ThunderCog : own, _ => Kind.Cog };
                var cost = w.CostOf(P.Id, k); if (w.CanPay(P.Id, cost) && Spare(cost)) { Do(Cmd.Train, slip, 0, 0, 0, (byte)k); berthTurn++; }
            }
            if (fleet.Count == 0) { raid = false; return; }

            // Angeschlagene Schiffe in den Hafen, bis sie wieder etwas aushalten
            var fit = new List<Entity>(); foreach (var u in fleet)
            {
                bool docked = w.DistTo(u.X, u.Y, port) < World.MendRange; if (S.Learns && (u.Hp < u.MaxHp * 35 / 100 || docked && u.Hp < u.MaxHp * 85 / 100 && P.Stock[1] > 5) && u.Kind != Kind.FireShip) { if (!docked && u.Order != Order.Move) Do(Cmd.Assist, u, port.Id); continue; }
                fit.Add(u);
            }
            if (fit.Count == 0) return; var (mx, my) = Middle(fit);
            if (prowler != null)
            {
                foreach (var u in fit) if (u.Order == Order.Idle || u.Order == Order.Move || u.Order == Order.AttackMove && FMath.Dist(u.X, u.Y, prowler.X, prowler.Y) > 9 * One && FMath.Dist(u.DestX, u.DestY, prowler.X, prowler.Y) > 6 * One) Do(Cmd.AttackMove, u, 0, prowler.X, prowler.Y);
                // Die eigenen Schützen helfen vom Ufer aus
                if (S.Learns && !danger) foreach (var u in army) if (u.Def.Pierce && !u.Up && u.Inside == 0 && u.Order == Order.Idle && FMath.Dist(u.X, u.Y, prowler.X, prowler.Y) > w.RangeOf(u)) Do(Cmd.AttackMove, u, 0, prowler.X, prowler.Y);
                raid = false; return;
            }
            if (S.Peaceful) { Moor(fit, port); return; }
            if (trip == 2) { foreach (var u in fit) if (u.Order == Order.Idle && FMath.Dist(u.X, u.Y, convoyX, convoyY) > 6 * One) Do(Cmd.AttackMove, u, 0, convoyX, convoyY); return; }
            // Ausfahrt gegen fremde Häfen und Schiffe, sobald genug beisammen sind
            if (!raid && w.Tick >= S.Calm * 1200 && w.Tick >= nextRaid && fit.Count >= Math.Max(2, limit * 2 / 3) && (!S.Clever || fit.Count * 5 >= hostile * 4)) { raid = true; hunt = 0; }
            if (raid && fit.Count < Math.Max(2, limit / 4)) { raid = false; nextRaid = w.Tick + 1200; }
            if (!raid) { Moor(fit, port); return; }
            var prey = w.Get(hunt); bool fresh = prey == null || prey.Dead;
            if (fresh)
            {
                prey = null; int bd = int.MaxValue; int own = w.BasinAt(mx >> 10, my >> 10);
                foreach (var b in w.Buildings) if (!b.Dead && w.Hostile(P.Id, b.Owner) && (b.Kind == Kind.Harbor || b.Kind == Kind.Weir) && w.Laps(b.TX, b.TY, b.Size, own)) { int d = FMath.Dist(mx, my, b.X, b.Y) + (b.Kind == Kind.Weir ? 10 * One : 0); if (d < bd) { bd = d; prey = b; } }
                foreach (var u in w.Units) if (u.IsShip && !u.Dead && w.Hostile(P.Id, u.Owner)) { int d = FMath.Dist(mx, my, u.X, u.Y) + 6 * One; if (d < bd) { bd = d; prey = u; } }
                hunt = prey == null ? 0 : prey.Id; if (prey == null) { raid = false; nextRaid = w.Tick + 600; Bombard(fit); return; }
            }
            var idle = fit.FindAll(u => u.Order == Order.Idle && FMath.Dist(u.X, u.Y, prey.X, prey.Y) > 4 * One || fresh && u.Order != Order.Attack); if (idle.Count > 0) Send(Cmd.AttackMove, idle, prey.X, prey.Y);
        }
        /// <summary>Ist auf See nichts mehr zu tun, nehmen Donnerkoggen und Koggen Häuser an der Küste aufs Korn.</summary>
        void Bombard(List<Entity> ships)
        {
            foreach (var u in ships)
            {
                if (u.Order != Order.Idle || u.Kind == Kind.FireShip) continue; Entity best = null; int bd = 60 * One, own = w.BasinAt(u.X >> 10, u.Y >> 10);
                foreach (var b in w.Buildings) if (!b.Dead && !b.Def.Work && !b.Def.Tilled && w.Hostile(P.Id, b.Owner)) { int d = FMath.Dist(u.X, u.Y, b.X, b.Y); if (d < bd && w.Ashore(own, b, w.RangeOf(u) - One)) { bd = d; best = b; } }
                if (best != null) Do(Cmd.Attack, u, best.Id);
            }
        }
        void Moor(List<Entity> ships, Entity port)
        {
            var late = ships.FindAll(u => u.Order == Order.Idle && w.DistTo(u.X, u.Y, port) > 9 * One); if (late.Count > 0) Send(Cmd.Move, late, port.X + World.SX[port.Facing] * 5 * One, port.Y + World.SY[port.Facing] * 5 * One);
        }

        // ------------------------------------------------------------ Überfahrten
        /// <summary>0 sammeln, 1 an Bord gehen, 2 unterwegs und anlanden.</summary>
        int trip, tripAt, tripGoal, tripIsle, tripX, tripY, trips, nextTrip, wanting; readonly List<int> party = new List<int>(), hulls = new List<int>();
        List<Entity> Alive(List<int> ids) { var l = new List<Entity>(); foreach (int id in ids) { var e = w.Get(id); if (e != null && !e.Dead) l.Add(e); } return l; }

        void Expedition()
        {
            if (trip == 0) { Muster(); return; }
            var ships = Alive(hulls); var men = Alive(party); if (ships.Count == 0) { trip = 0; nextTrip = w.Tick + 900; return; }
            if (trip == 1)
            {
                int inside = 0; foreach (var u in men) if (u.Inside != 0) inside++; else if (u.Order == Order.Idle && w.Tick - tripAt < 1000) { Entity to = null; foreach (var s in ships) if (World.Room(s) > 0) { to = s; break; } if (to != null) Do(Cmd.Board, u, to.Id); }
                bool late = w.Tick - tripAt > 1700; if (inside < men.Count && !late) return;
                var goal = w.Get(tripGoal); bool gone = goal == null || goal.Dead || goal.Kind == Kind.Marker && w.TeamOf(goal.Owner) == P.Team;
                if (gone) { goal = PickShore(ships, tripIsle, out _); if (goal != null) tripGoal = goal.Id; }
                if (inside < Math.Max(3, men.Count / 2) || goal == null || !w.LandingPlace(ships[0], goal, P.Id, out tripX, out tripY, out convoyX, out convoyY)) { foreach (var s in ships) if (s.Crew.Count > 0) Do(Cmd.Unload, s); trip = 0; nextTrip = w.Tick + 900; return; }
                foreach (var u in men) if (u.Inside == 0 && u.Order == Order.Board) Do(Cmd.Stop, u);
                tripIsle = w.IsleOf(goal); trip = 2; tripAt = w.Tick; Send(Cmd.AttackMove, ships.FindAll(s => s.Crew.Count > 0), tripX, tripY); return;
            }
            bool full = false; foreach (var s in ships) if (s.Crew.Count > 0) { full = true; if (s.Order == Order.Idle) { if (w.Tick - tripAt < 3600) Do(Cmd.AttackMove, s, 0, tripX, tripY); else Do(Cmd.Unload, s); } }
            if (full) return; trip = 0; trips++; nextTrip = w.Tick + (S.Clever ? 300 : 900);
        }
        /// <summary>
        /// Sucht Leute und ein Ziel jenseits des Wassers. Zuerst kommen die an die Reihe, die auf einer Insel nichts mehr zu tun haben,
        /// danach das Heer daheim; ein Viertel davon bleibt zur Verteidigung.
        /// </summary>
        void Muster()
        {
            wantFerries = 0; if (S.Peaceful || w.Tick < S.Calm * 1200 - 1200 || !Islands && !S.Learns) return;
            var men = Stranded(out int from); bool home = men == null;
            if (home)
            {
                men = army.FindAll(u => u.Inside == 0 && !u.Up && !Train(u) && (u.Order == Order.Idle || u.Order == Order.AttackMove || u.Order == Order.Move)); from = isle; if (danger || attacking) return;
                int need = Islands ? Math.Min(S.Wave + trips * S.Growth, S.Ferries * 10) : 7; if (men.Count - (Islands ? army.Count / 4 : need) < need * 3 / 4 || army.Count < need) return;
                if (Islands) men.RemoveRange(men.Count - army.Count / 4, army.Count / 4); else men.RemoveRange(need, men.Count - need);
            }
            var goal = PickShore(men, from, out bool small); if (goal == null) return;
            wantFerries = small || !Islands ? 1 : Math.Min(S.Ferries, (men.Count + 9) / 10); if (w.Tick < S.Calm * 1200 || w.Tick < nextTrip) return;
            var ready = ferries.FindAll(f => f.Crew.Count == 0 && f.Hp * 3 > f.MaxHp); if (ready.Count < wantFerries) { if (wanting == 0) wanting = w.Tick; if (ready.Count == 0 || w.Tick - wanting < 1600) return; }
            wanting = 0; var (mx, my) = Middle(men); int Far(Entity e) => FMath.Dist(e.X, e.Y, mx, my); int By(Entity a, Entity b) { int d = Far(a).CompareTo(Far(b)); return d != 0 ? d : a.Id.CompareTo(b.Id); }
            ready.Sort(By); if (ready.Count > wantFerries) ready.RemoveRange(wantFerries, ready.Count - wantFerries); men.Sort(By); party.Clear(); hulls.Clear();
            foreach (var s in ready) { var load = men.GetRange(0, Math.Min(men.Count, s.Def.Crew)); if (load.Count == 0) break; men.RemoveRange(0, load.Count); hulls.Add(s.Id); foreach (var u in load) party.Add(u.Id); Send(Cmd.Board, load, s.X, s.Y, s.Id); }
            trip = 1; tripAt = w.Tick; tripGoal = goal.Id; tripIsle = from;
        }
        /// <summary>Lohnendes Ziel auf einer anderen Insel: freie Marksteine, bis drei gehalten werden, sonst Siedlungen der Gegner. small: Ein Kahn genügt.</summary>
        Entity PickShore(List<Entity> men, int from, out bool small)
        {
            small = false; var (mx, my) = Middle(men); int held = 0; foreach (var m in w.Markers) if (w.TeamOf(m.Owner) == P.Team) held++; var goals = new List<(int cost, Entity e)>();
            // Wo schon eigene Leute kämpfen, geht auch der Nachschub hin
            int Bonus(Entity e) { int land = w.IsleOf(e), n = 0; foreach (var u in away) if (w.IsleOf(u) == land) n++; return n > 3 ? -30 * One : 0; }
            if (held < 3 || !Islands) foreach (var m in w.Markers) { int land = w.IsleOf(m); if (land != 0 && land != from && land != isle && w.TeamOf(m.Owner) != P.Team && !(Islands == false && trips > 0 && m.Owner >= 0 && !S.Clever)) goals.Add((FMath.Dist(mx, my, m.X, m.Y), m)); }
            bool rocks = goals.Count > 0; if (!rocks && Islands) foreach (var b in w.Buildings) { int land = w.IsleOf(b); if (!b.Dead && w.Hostile(P.Id, b.Owner) && land != 0 && land != from && !World.Rampart(b.Kind) && !b.Def.Tilled && b.Kind != Kind.Tunnel) goals.Add((FMath.Dist(mx, my, b.X, b.Y) + (b.Kind == Kind.Hall ? -4 * One : 0) + Bonus(b), b)); }
            if (goals.Count == 0 && Islands) foreach (var u in w.Units) { int land = w.IsleOf(u); if (!u.Dead && w.Hostile(P.Id, u.Owner) && land != 0 && land != from) goals.Add((FMath.Dist(mx, my, u.X, u.Y), u)); }
            if (menace != null && urgent) { int land = w.IsleOf(menace); if (land != 0 && land != from && land != isle) goals.Add((-1000 * One, menace)); }
            goals.Sort((a, b) => a.cost != b.cost ? a.cost.CompareTo(b.cost) : a.e.Id.CompareTo(b.e.Id)); int own = 0; if (First(Kind.Harbor) is Entity port) own = w.BasinOf(port); if (own == 0) return null;
            for (int i = 0; i < goals.Count && i < 4; i++) if (w.Beach(own, w.IsleOf(goals[i].e), goals[i].e.X >> 10, goals[i].e.Y >> 10, out _, out _)) { small = rocks; return goals[i].e; }
            return null;
        }
        /// <summary>Gruppe auf einer fremden Insel, für die es dort nichts mehr zu holen gibt. Zwei Mann bleiben als Wache am Markstein.</summary>
        List<Entity> Stranded(out int from)
        {
            from = 0; foreach (var (land, goal) in fronts)
            {
                if (goal != 0) continue; var men = away.FindAll(u => w.IsleOf(u) == land && (u.Order == Order.Idle || u.Order == Order.AttackMove)); bool watch = false; foreach (var m in w.Markers) watch |= w.IsleOf(m) == land;
                if (watch && men.Count > 2) men.RemoveRange(0, 2); if (men.Count < 4) continue; from = land; return men;
            }
            return null;
        }

        /// <summary>Ziele der Gruppen in Übersee: Landmasse und Kennung, 0 = nichts mehr zu tun.</summary>
        List<(int land, int goal)> fronts = new List<(int, int)>();
        void Overseas()
        {
            var next = new List<(int, int)>();
            foreach (var first in away)
            {
                int land = w.IsleOf(first); if (land == 0 || next.Exists(f => f.Item1 == land)) continue; var men = away.FindAll(u => w.IsleOf(u) == land); int old = 0; foreach (var f in fronts) if (f.land == land) old = f.goal;
                // Erst wenn alle von Bord sind, geht es los; bis dahin sichern sie den Strand
                if (trip == 2 && land == tripIsle && w.Tick - tripAt < 3600) { next.Add((land, -1)); continue; }
                var goal = old > 0 ? w.Get(old) : null; bool done = goal == null || goal.Dead || goal.Kind == Kind.Marker && w.TeamOf(goal.Owner) == P.Team || w.IsleOf(goal) != land;
                if (done)
                {
                    goal = null; var (mx, my) = Middle(men); int bd = int.MaxValue;
                    foreach (var m in w.Markers) if (w.IsleOf(m) == land && w.TeamOf(m.Owner) != P.Team) { int d = FMath.Dist(mx, my, m.X, m.Y); if (d < bd) { bd = d; goal = m; } }
                    foreach (var b in w.Buildings) if (!b.Dead && w.IsleOf(b) == land && w.Hostile(P.Id, b.Owner) && !World.Rampart(b.Kind) && !b.Def.Tilled && b.Kind != Kind.Tunnel) { int d = FMath.Dist(mx, my, b.X, b.Y); if (d < bd) { bd = d; goal = b; } }
                    if (menace != null && w.IsleOf(menace) == land) goal = menace;
                    if (goal == null) foreach (var u in w.Units) if (!u.Dead && w.IsleOf(u) == land && w.Hostile(P.Id, u.Owner)) { int d = FMath.Dist(mx, my, u.X, u.Y); if (d < bd) { bd = d; goal = u; } }
                }
                next.Add((land, goal == null ? 0 : goal.Id)); if (goal == null) continue;
                var go = men.FindAll(u => u.Order != Order.Board && u.Inside == 0 && (u.Order == Order.Idle && FMath.Dist(u.X, u.Y, goal.X, goal.Y) > 3 * One || done && u.Order != Order.Attack)); if (go.Count > 0) Send(Cmd.AttackMove, go, goal.X, goal.Y);
            }
            fronts = next;
            // Leere Kähne kehren heim, statt am fremden Strand zu warten
            var port = First(Kind.Harbor); if (port == null || trip != 0) return;
            var back = ferries.FindAll(f => f.Crew.Count == 0 && f.Order == Order.Idle && w.DistTo(f.X, f.Y, port) > 9 * One); if (back.Count > 0) Moor(back, port);
        }
    }
}
