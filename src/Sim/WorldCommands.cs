using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    public sealed partial class World
    {
        /// <summary>Führt einen Befehl aus. Alles wird geprüft – Befehle können von fremden Rechnern stammen.</summary>
        public void Execute(Command c)
        {
            if (c.Player >= Players.Length) return;
            var p = Players[c.Player];
            if (!p.Active || p.Defeated) return;
            int max = Size * One - 1;
            switch (c.Type)
            {
                case Cmd.Resign: Defeat(p); return;
                case Cmd.ToAi:
                    p.IsAi = true;
                    Raise(Ev.Info, 0, 0, p.Id, Kind.None, p.Name + " hat die Verbindung verloren. Der Computer übernimmt.");
                    return;
                case Cmd.ToHuman:
                    p.IsAi = false;
                    Raise(Ev.Info, 0, 0, p.Id, Kind.None, p.Name + " steigt in die Partie ein.");
                    return;
                case Cmd.Build: DoBuild(c, p); return;
                case Cmd.Tax: if (c.Arg < TaxHalves.Length) p.Tax = c.Arg; return;
                case Cmd.Ration: if (c.Arg < RationHalves.Length) p.Ration = c.Arg; return;
            }
            if (c.Type != Cmd.Build) { c.X = FMath.Clamp(c.X, 0, max); c.Y = FMath.Clamp(c.Y, 0, max); }
            var target = Get(c.Target);
            var group = new List<Entity>();
            foreach (int id in c.Ids) { var e = Get(id); if (e != null && !e.Dead && e.Inside == 0 && e.Order != Order.Leave && e.Owner == p.Id && !group.Contains(e)) group.Add(e); }
            if (group.Count == 0) return;
            // Dauerbefehle: Marsch und Halt nimmt „Stellung halten“ mit, ein Angriffsbefehl ruht nur; alles andere hebt sie auf
            if (c.Type != Cmd.Attack && c.Type != Cmd.Hold && c.Type != Cmd.Guard) foreach (var e in group) if (e.Watch == Watch.Guard || c.Type != Cmd.Move && c.Type != Cmd.Stop) e.Watch = Watch.None;

            switch (c.Type)
            {
                case Cmd.Move:
                case Cmd.AttackMove:
                    var units = group.FindAll(e => e.IsUnit);
                    if (units.Exists(e => e.IsShip)) { Voyage(units.FindAll(e => e.IsShip), c.X, c.Y, c.Type == Cmd.AttackMove); units.RemoveAll(e => e.IsShip); }
                    // Auf die Mauer: Schützen und Fußvolk verteilen sich auf dem Wehrgang, alle anderen bleiben davor
                    if (units.Exists(e => WantUp(e, c.X, c.Y) == 1))
                    {
                        var climbers = units.FindAll(e => ClimbOf(e) != Climb.None); units.RemoveAll(e => ClimbOf(e) != Climb.None); var deck = DeckSpots(c.X >> 10, c.Y >> 10, climbers.Count);
                        for (int i = 0; i < climbers.Count; i++) { var (x, y) = deck[i % deck.Count]; SetOrder(climbers[i], c.Type == Cmd.Move || !climbers[i].IsMilitary ? Order.Move : Order.AttackMove, 0, x * One + 512, y * One + 512); }
                    }
                    int mx = 0, my = 0; foreach (var e in units) { mx += e.X >> 10; my += e.Y >> 10; }
                    var spots = Formation(c.X >> 10, c.Y >> 10, units.Count, p.Team, units.Count == 0 ? -1 : mx / units.Count, units.Count == 0 ? -1 : my / units.Count); var yard = new List<(int, int)>();
                    for (int i = 0; i < units.Count; i++)
                    {
                        int x = units.Count == 1 ? c.X : spots[i].Item1 * One + 512, y = units.Count == 1 ? c.Y : spots[i].Item2 * One + 512;
                        // Ein Marsch auf ein Gebäude behält sein Ziel, sonst zieht das Gerät um die halbe Burg herum
                        if (Setup.Rules > 1 && Engine(units[i]) && (c.Type == Cmd.Move || Paths.Passable(x >> 10, y >> 10, p.Team))) { var (a, b) = Park(x >> 10, y >> 10, p.Team, yard, units[i].X >> 10, units[i].Y >> 10); if (a != x >> 10 || b != y >> 10) { x = a * One + 512; y = b * One + 512; } }
                        SetOrder(units[i], c.Type == Cmd.Move || !units[i].IsMilitary ? Order.Move : Order.AttackMove, 0, x, y);
                    }
                    break;
                case Cmd.Hold:
                    if (Setup.Rules < 3) return;
                    foreach (var e in group) if (e.IsUnit) { if (c.Arg == 0) e.Watch = Watch.None; else Hold(e); }
                    break;
                case Cmd.Guard:
                    if (Setup.Rules < 3) return; Patrol(group.FindAll(e => e.IsUnit), c.X, c.Y, c.Arg, p.Team);
                    break;
                case Cmd.Attack:
                    // Pech in Brand schießen: eigenes wie fremdes, nur mit Brandpfeilen
                    if (target != null && target.Kind == Kind.Pitch) { foreach (var e in group) if (e.IsUnit && Lit(e)) SetOrder(e, Order.Attack, target.Id, target.X, target.Y); return; }
                    if (target == null || !Hostile(p.Id, target.Owner) || target.Kind == Kind.Marker || target.Kind == Kind.Trap) return;
                    if (target.Inside != 0) return;
                    if (!Undermine(group.FindAll(e => e.Kind == Kind.Sapper), target, false)) foreach (var e in group) if (e.Kind == Kind.Sapper) SetOrder(e, Order.Attack, target.Id, target.X, target.Y);
                    // Türme legen an der Mauer an oder suchen sich im Angriffsmarsch den Weg
                    foreach (var e in group) if (e.Kind == Kind.SiegeTower && !(target.Def.Deck && Dock(e, target, false))) SetOrder(e, Order.AttackMove, 0, target.X, target.Y);
                    foreach (var e in group) if (e.IsUnit && e.Def.Attack > 0 && e.Kind != Kind.Sapper && (!Across(e, target) || Hits(e, target))) SetOrder(e, Order.Attack, target.Id, target.X, target.Y);
                    break;
                case Cmd.Board:
                    if (target == null || target.Owner != p.Id || target.Crew == null) return;
                    if (target.Kind == Kind.Tunnel) { var goal = Get(target.Target); if (goal != null) Undermine(group.FindAll(e => e.Kind == Kind.Sapper), goal, false); return; }
                    Board(group, target);
                    break;
                case Cmd.Unload:
                    foreach (var e in group) if (e.Relic != 0 || e.Kind == Kind.Abbey) { Yield(e); if (e.IsUnit) SetOrder(e, Order.Idle, 0, e.X, e.Y); }
                    foreach (var e in group) if (Manned(e.Kind) && e.Crew != null) { if (target != null && target.Inside == e.Id) StepOut(e, target); else e.Empty = e.Crew.Count > 0; }
                    // Schiffe: Arg 1 = an dieser Küste an Land gehen, 2 = dort im Angriff weiter, 0 = gleich hier
                    var used = new List<(int, int)>(); foreach (var e in group) if (e.IsShip && e.Crew != null && e.Crew.Count > 0) Land(e, c.Arg == 0 ? -1 : c.X, c.Y, c.Arg == 2, used);
                    foreach (var e in group)
                        if (e.Kind == Kind.SiegeTower && e.Crew.Count > 0) { if (e.RampAt >= 0 && e.Order == Order.Dock) e.Empty = true; else SetOrder(e, Order.Unload, 0, e.X, e.Y); }
                    break;
                case Cmd.Gather:
                    if (target == null || target.Dead) return;
                    if (target.IsBuilding) { Hire(group, target); return; }
                    if (target.Yields == Res.None) return;
                    foreach (var e in group) if (e.Kind == Kind.Settler && target.Kind != Kind.Shoal || e.Kind == Kind.FishingBoat && target.Kind.Fishy()) StartGather(e, target);
                    break;
                case Cmd.Assist:
                    if (target != null && target.Kind == Kind.Relic) { SendFor(group, target); return; }
                    if (target != null && target.Kind == Kind.Abbey && target.Built && TeamOf(target.Owner) == p.Team) foreach (var e in group) if (e.Relic != 0) SetOrder(e, Order.Enshrine, target.Id, target.X, target.Y);
                    if (Trades(target) && TeamOf(target.Owner) == p.Team) Dispatch(group, target);
                    if (target != null && target.IsUnit && TeamOf(target.Owner) == p.Team)
                    { foreach (var e in group) if (e.Kind == Kind.Healer && e != target && e.Relic == 0) SetOrder(e, Order.Heal, target.Id, target.X, target.Y); return; }
                    if (target == null || !target.IsBuilding || TeamOf(target.Owner) != p.Team) return;
                    if (target.Kind == Kind.Harbor || target.Kind == Kind.Weir)
                    {
                        // Schiffe: Fang abliefern, an der Reuse bauen oder zum Ausbessern an den Hafen
                        var ships = group.FindAll(e => e.IsShip); group.RemoveAll(e => e.IsShip); var idle = new List<Entity>();
                        foreach (var e in ships) if (e.Kind == Kind.FishingBoat && target.Owner == p.Id && (target.Kind == Kind.Weir || e.CarryAmount > 0 && target.Built)) SetOrder(e, target.Kind == Kind.Weir ? Order.Build : Order.Return, target.Id, target.X, target.Y); else idle.Add(e);
                        foreach (var e in idle) if (Mooring(target.TX, target.TY, target.Size, e.X, e.Y, BasinAt(e.X >> 10, e.Y >> 10), out int fx, out int fy, e)) SetOrder(e, Order.Move, 0, fx * One + 512, fy * One + 512);
                        if (target.Kind == Kind.Weir) return;
                    }
                    foreach (var e in group)
                    {
                        if (e.Kind != Kind.Settler) continue;
                        if (target.Built && target.Def.IsDropOff && e.CarryAmount > 0 && target.Owner == p.Id) { SetOrder(e, Order.Return, target.Id, target.X, target.Y); }
                        else SetOrder(e, Order.Build, target.Id, target.X, target.Y);
                    }
                    break;
                case Cmd.Stop:
                    foreach (var e in group) if (e.IsUnit) SetOrder(e, Order.Idle, 0, e.X, e.Y);
                    break;
                case Cmd.Delete:
                    foreach (var e in group)
                    {
                        if (e.IsBuilding && !e.Built) Pay(p.Id, CostOf(p.Id, e.Kind).Percent(100 - 100 * e.Progress / Math.Max(1, e.Def.BuildTicks)), 1);
                        Kill(e, -1);
                    }
                    break;
                case Cmd.Ignite:
                    foreach (var e in group) Light(e);
                    break;
                case Cmd.Rally:
                    // Auf eines der ausgewählten Gebäude selbst gezeigt: Sammelpunkt aufheben, Neue bleiben wieder vor der Tür stehen
                    bool home = Setup.Rules > 1 && group.Contains(target);
                    foreach (var e in group)
                        if (e.IsBuilding && TrainsOf(e.Kind).Length > 0) { e.HasRally = !home; e.RallyX = c.X; e.RallyY = c.Y; e.RallyTarget = target != null && !home ? target.Id : 0; }
                    break;
                case Cmd.Train:
                    {
                        // Auf das Gebäude mit der kürzesten Warteschlange verteilen
                        Entity b = null; var k = (Kind)c.Arg;
                        foreach (var e in group)
                            if (e.IsBuilding && e.Built && Array.IndexOf(TrainsOf(e.Kind), k) >= 0 && e.Queue.Count < 10 && (b == null || e.Queue.Count < b.Queue.Count)) b = e;
                        if (b == null || Defs.Get(k).Era > p.Era || !Knows(p.Id, k) || !Learned(p.Id, k)) return;
                        var cost = CostOf(p.Id, k);
                        if (!CanPay(p.Id, cost)) return;
                        Pay(p.Id, cost);
                        int t = Defs.Get(k).BuildTicks;
                        b.Queue.Add(new QueueItem { Kind = k, Left = t, Total = t, Paid = cost });
                        break;
                    }
                case Cmd.Research:
                    {
                        var b = group[0]; var t = (Tech)c.Arg;
                        if (!b.IsBuilding || !b.Built || Array.IndexOf(TechsOf(b.Kind), t) < 0 || b.Queue.Count >= 10 || !TechAvailable(p.Id, t)) return;
                        var d = Defs.Get(t);
                        if (!CanPay(p.Id, d.Cost)) return;
                        Pay(p.Id, d.Cost);
                        b.Queue.Add(new QueueItem { Tech = t, Left = d.Ticks, Total = d.Ticks, Paid = d.Cost });
                        break;
                    }
                case Cmd.Trade:
                    {
                        if (group[0].Kind != Kind.Market || !group[0].Built) return;
                        // Ab 16: Brot oder Bier verkaufen
                        if (c.Arg >= 16) { var r = (Res)(c.Arg - 16); if (!Sellable(r) || p.Stock[(int)r] < TradeLot) return; p.Stock[(int)r] -= TradeLot; p.Stock[3] += GoodsYield(p.Id); break; }
                        int from = c.Arg / 4, to = c.Arg % 4;
                        if (from > 3 || from == to || (from != 3 && to != 3) || p.Stock[from] < TradeLot) return;
                        p.Stock[from] -= TradeLot; p.Stock[to] += TradeYield(p.Id);
                        break;
                    }
                case Cmd.CancelQueue:
                    {
                        var b = group[0];
                        if (b.Queue == null || c.Arg >= b.Queue.Count) return;
                        Pay(p.Id, b.Queue[c.Arg].Paid, 1);
                        b.Queue.RemoveAt(c.Arg);
                        break;
                    }
            }
        }

        void DoBuild(Command c, Player p)
        {
            var k = (Kind)c.Arg; bool afloat = Array.IndexOf(Defs.Afloat, k) >= 0;
            if (!afloat && Array.IndexOf(Defs.Buildable, k) < 0 && Array.IndexOf(Defs.Supply, k) < 0 && Array.IndexOf(Defs.Castle, k) < 0 || Defs.Get(k).Era > p.Era || !CanPlace(p.Id, k, c.X, c.Y)) return;
            if (k == Kind.Wonder && WonderOf(p.Id) != null) return;
            var cost = CostOf(p.Id, k);
            if (!CanPay(p.Id, cost)) return;
            var builders = new List<Entity>();
            foreach (int id in c.Ids) { var e = Get(id); if (e != null && !e.Dead && e.Owner == p.Id && e.Inside == 0 && e.Kind == (afloat ? Kind.FishingBoat : Kind.Settler) && e.Order != Order.Leave && !builders.Contains(e)) builders.Add(e); }
            if (builders.Count == 0) return;
            Pay(p.Id, cost);
            if (k == Kind.Drawbridge) { var moat = Get(Occ[c.Y * Size + c.X]); moat.Dead = true; Occ[c.Y * Size + c.X] = 0; }
            var b = AddBuilding(k, p.Id, c.X, c.Y, false, c.Target >= 1 && c.Target <= 4 ? c.Target - 1 : -1); if (k == Kind.Wonder) Raise(Ev.WonderBegun, b.X, b.Y, p.Id, Kind.Wonder, $"{p.Name} beginnt mit dem Bau eines Wunders: {Defs.WonderNames[(int)p.Faction]}.");
            foreach (var e in builders)
            {
                var cur = Get(e.Target);
                if (c.Append && e.Order == Order.Build && cur != null && !cur.Built) continue;
                SetOrder(e, Order.Build, b.Id, b.X, b.Y);
            }
        }

        /// <summary>So viele Plätze rund um ein Feld; nx, ny: wo die Gruppe gerade steht, wenn das für die Seite von Belang ist.</summary>
        List<(int, int)> Formation(int tx, int ty, int count, int team, int nx = -1, int ny = -1)
        {
            var l = new List<(int, int)>(); if (Setup.Rules > 1 && Muster(tx, ty, count, team, l, nx, ny)) return l;
            for (int r = 0; r < 14 && l.Count < count; r++)
                for (int y = ty - r; y <= ty + r; y++) for (int x = tx - r; x <= tx + r; x++)
                        if ((Math.Abs(x - tx) == r || Math.Abs(y - ty) == r) && l.Count < count && Paths.Passable(x, y, team)) l.Add((x, y));
            while (l.Count < count) l.Add((tx, ty));
            return l;
        }

        void SetOrder(Entity e, Order o, int target, int x, int y, bool auto = false)
        {
            if (!auto) { e.ResumeAttackMove = false; e.HomeX = o == Order.Attack ? e.X : x; e.HomeY = o == Order.Attack ? e.Y : y; }
            if (!auto) { e.Duty = Order.Idle; if (e.Watch == Watch.Hold && (o == Order.Move || o == Order.Idle)) { e.PostX = x; e.PostY = y; } }
            e.Order = o; e.Target = target; e.DestX = x; e.DestY = y; e.Auto = auto; if (o != Order.Move) e.Fresh = false;
            e.Path = null; e.PathGoal = -1; e.RepathAt = 0; e.Fails = 0; e.Empty = false; e.Stand = 0; e.Aim = 0;
        }
        void StartGather(Entity e, Entity node)
        {
            SetOrder(e, Order.Gather, node.Id, node.X, node.Y);
            if (e.Carry != node.Yields && e.CarryAmount > 0) { e.CarryAmount = 0; }
            e.Carry = node.Yields; e.WorkAcc = 0;
            e.LastNode = node.Id; e.LastNodeKind = node.Kind; e.NodeX = node.X; e.NodeY = node.Y;
        }
    }
}
