using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Sturm auf Burgen: Belagerungstürme, die Fußvolk an die Mauer bringen, und Mineure, die sie untergraben.
    /// Wer in einem Turm oder Stollen steckt, steht nur in dessen Crew und nicht in <see cref="Units"/>.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>Ticks, bis die Fallbrücke aufliegt, für den Aufstieg im Turm und zwischen zwei Leuten, die hinaustreten.</summary>
        public const int BridgeTicks = 30, TowerTicks = 34, ExitTicks = 8;
        /// <summary>So viele Schützen feuern von der Plattform und bleiben dort, wenn die anderen stürmen.</summary>
        public const int Platform = 3;
        /// <summary>So viele Felder vor dem Bauwerk darf ein Stollen beginnen.</summary>
        public const int MineMin = 3, MineMax = 8;
        /// <summary>Ticks für den Eingang und je Feld Stollen, wenn ein einzelner Mineur gräbt; Schaden am Ziel und an Mauerstücken daneben.</summary>
        public const int MineStart = 100, MineField = 160, CaveIn = 1400, CaveNear = 1000;
        static readonly int[] MineSpeed = { 0, 100, 160, 210, 250, 280 };

        /// <summary>Angelegte Türme: 1 + Richtung zur Mauer + 4 · Team auf dem Feld, auf dem der Turm steht.</summary>
        public readonly byte[] Ramp;
        readonly int[] ramps = new int[GameSetup.MaxPlayers];
        /// <summary>Zählt neue Durchlässe: gefallene Mauerstücke, zugeschüttete Gräben, angelegte Türme. Wer gerade eine Mauer einreißt, sucht dann einen neuen Weg.</summary>
        int gaps;
        readonly List<(Entity, int)> wrecked = new List<(Entity, int)>();     // zerstörte Türme und Stollen, deren Leute noch hinausmüssen
        bool boarded;

        // ------------------------------------------------------------ Ein- und Aussteigen
        /// <summary>Darf diese Einheit in den Turm oder Stollen? Ob noch Platz ist, prüft <see cref="Room"/>.</summary>
        public bool Boards(Entity e, Entity into) => into != null && !into.Dead && (into.Owner == e.Owner || Shares(into, e.Owner)) && e.Inside == 0 && into.Crew != null && (Manned(into.Kind) ? Garrisons(e, into) : (into.IsShip ? !e.IsShip && e.IsUnit && (e.Crew == null || e.Crew.Count == 0) : e.IsMilitary)
            && (into.IsShip || into.Kind == Kind.Tunnel ? into.IsShip || e.Kind == Kind.Sapper : ClimbOf(e) != Climb.None));
        public static int Room(Entity b) => b.Def.Crew - b.Crew.Count;

        void Enter(Entity e, Entity b)
        {
            e.Inside = b.Id; if (!e.Fled) Forget(e); if (b.Kind == Kind.Hall && e.CarryAmount > 0 && b.Owner == e.Owner && e.Kind == Kind.Settler) Store(e); e.Squad = null; e.Up = !b.IsShip; e.Climb = 0; e.Working = true; e.Order = Order.Idle; e.Target = 0; e.Path = null; e.ResumeAttackMove = false; e.X = b.X; e.Y = b.Y; b.Crew.Add(e); boarded = true;
        }
        void Leave(Entity u, int x, int y, bool up)
        {
            u.Inside = 0; u.Up = up; u.Climb = 0; u.X = u.PX = u.HomeX = x; u.Y = u.PY = u.HomeY = y; u.NextAttack = Math.Max(u.NextAttack, Tick + 8); SetOrder(u, Order.Idle, 0, x, y); Units.Add(u);
        }
        /// <summary>Über die Fallbrücke auf den Wehrgang.</summary>
        void Cross(Entity u, Entity tower) { u.Climb = 0; u.Up = true; u.X = u.PX = tower.X + SX[tower.Facing] * 590; u.Y = u.PY = tower.Y + SY[tower.Facing] * 590; }

        void StepBoard(Entity e)
        {
            var b = Get(e.Target); if (Awaits(e, b)) { StepIn(e, b); return; } if (b != null && Room(b) <= 0) { b = Vacant(e, 10 * One); if (b != null) { e.Target = b.Id; e.Path = null; } }
            if (b == null || !Boards(e, b)) { SetOrder(e, Order.Idle, 0, e.X, e.Y); return; }
            if (b.IsShip) { StepEmbark(e, b); return; } if (Rules > 8 && Manned(b.Kind)) { StepIn(e, b); return; }
            if (e.Up || e.Climb > 0 || DistTo(e.X, e.Y, b) > (b.IsUnit ? 420 : TouchRange)) { if (Approach(e, b) && !e.PathComplete && ++e.Fails > 60) SetOrder(e, Order.Idle, 0, e.X, e.Y); return; }
            Enter(e, b);
        }
        /// <summary>Nächster eigener Turm mit freiem Platz.</summary>
        Entity Vacant(Entity e, int range)
        {
            Entity best = null; int bd = range; bool ship = Get(e.Target) is Entity old && old.IsShip;
            if (Get(e.Target) is Entity full && Manned(full.Kind)) { foreach (var b in Buildings) if (Boards(e, b) && b.Kind != Kind.Tunnel && Room(b) > 0) { int d = DistTo(e.X, e.Y, b); if (d < bd) { bd = d; best = b; } } return best; }
            foreach (var b in Units) if (b.Def.Crew > 0 && b.IsShip == ship && Boards(e, b) && Room(b) > 0) { int d = DistTo(e.X, e.Y, b); if (d < bd) { bd = d; best = b; } }
            return best;
        }
        /// <summary>Verteilt eine Gruppe: zuerst in das gewünschte Ziel, wer nicht mehr hineinpasst, in weitere eigene Türme in der Nähe.</summary>
        void Board(List<Entity> group, Entity into)
        {
            if (Manned(into.Kind)) { Garrison(group, into); return; }
            var men = group.FindAll(e => Boards(e, into)); if (men.Count == 0) return;
            men.Sort((a, b) => { int d = DistTo(a.X, a.Y, into).CompareTo(DistTo(b.X, b.Y, into)); return d != 0 ? d : a.Id.CompareTo(b.Id); });
            var vessels = new List<Entity> { into };
            if (into.IsUnit) { var more = Units.FindAll(u => u != into && (u.Kind == into.Kind || u.IsShip && into.IsShip && u.Def.Crew > 0) && !u.Dead && u.Owner == into.Owner && FMath.Dist(u.X, u.Y, into.X, into.Y) < (into.IsShip ? 18 : 12) * One); more.Sort((a, b) => { int d = DistTo(into.X, into.Y, a).CompareTo(DistTo(into.X, into.Y, b)); return d != 0 ? d : a.Id.CompareTo(b.Id); }); vessels.AddRange(more); }
            int next = 0;
            foreach (var v in vessels)
            {
                int room = Room(v), first = next; foreach (var u in Units) if (u.Order == Order.Board && u.Target == v.Id && !men.Contains(u)) room--;
                for (; room > 0 && next < men.Count; room--) { var e = men[next++]; if (e.Order == Order.Board && e.Target == v.Id) continue; SetOrder(e, Order.Board, v.Id, v.X, v.Y); }
                if (v.IsShip && next > first) Rendezvous(v, men.GetRange(first, next - first));
            }
        }

        /// <summary>Insassen zerstörter oder abgerissener Türme und Stollen stehen wieder im Freien; by &gt;= 0: verletzt.</summary>
        void Spill()
        {
            foreach (var (b, by) in wrecked)
            {
                if (b.IsShip) { Founder(b, by); continue; }
                for (int i = 0; i < b.Crew.Count; i++)
                {
                    var u = b.Crew[i]; if (u.Dead || Players[u.Owner].Defeated) { u.Dead = true; byId.Remove(u.Id); continue; }
                    int wide = Manned(b.Kind) ? 180 * b.Size : 180, x = b.X + SX[i % 4] * wide, y = b.Y + SY[i % 4] * wide;
                    if (!Paths.Passable(x >> 10, y >> 10, TeamOf(u.Owner)) && FindFree(b.X >> 10, b.Y >> 10, 1, b.X, b.Y, TeamOf(u.Owner), out int fx, out int fy)) { x = fx * One + 512; y = fy * One + 512; }
                    Leave(u, x, y, false); if (by >= 0) Wound(u, 20, by);
                }
                b.Crew.Clear();
            }
            wrecked.Clear();
        }

        // ------------------------------------------------------------ Belagerungsturm
        /// <summary>Schützen auf der Plattform schießen auch während der Fahrt.</summary>
        void StepCrew(Entity e)
        {
            int up = 0;
            foreach (var c in e.Crew)
            {
                c.X = c.PX = e.X; c.Y = c.PY = e.Y; if (!c.Def.Pierce || up++ >= Platform || Tick < c.NextAttack || (Tick + c.Id) % 4 != 0) continue;
                var t = NearestEnemyUnit(e.X, e.Y, e.Owner, RangeOf(c)); c.Target = t == null ? 0 : t.Id; if (t == null) continue;
                c.NextAttack = Tick + CooldownOf(c); c.LastAttackTick = Tick; Strike(c, t, DistTo(e.X, e.Y, t));
            }
        }
        void OpenRamp(Entity e)
        {
            e.RampAt = (e.Y >> 10) * Size + (e.X >> 10); Ramp[e.RampAt] = (byte)(1 + e.Facing + 4 * TeamOf(e.Owner)); ramps[TeamOf(e.Owner)]++; gaps++; Raise(Ev.Bridge, e.X, e.Y, e.Owner, e.Kind);
        }
        void CloseRamp(Entity e) { if (e.RampAt < 0) return; Ramp[e.RampAt] = 0; e.RampAt = -1; ramps[TeamOf(e.Owner)]--; }

        /// <summary>Hebt die Fallbrücke, bevor der Turm etwas anderes tut. true, solange sie noch nicht oben ist.</summary>
        bool Raising(Entity e) { if (e.Bridge == 0) return false; CloseRamp(e); e.Bridge--; e.Working = true; return true; }

        /// <summary>
        /// Wo kann dieser Turm anlegen? Am gewünschten Mauerstück oder dem nächsten daneben, auf einem freien Feld gerade davor, das er erreicht.
        /// Bei Gräben davor: nirgends.
        /// </summary>
        public bool DockSpot(Entity tower, Entity target, out int sx, out int sy, out Entity wall)
        {
            sx = sy = 0; wall = null; if (target == null || target.Dead || !target.Built || !target.Def.Deck || !Hostile(tower.Owner, target.Owner)) return false;
            int team = TeamOf(tower.Owner), from = RegionAt(tower.X >> 10, tower.Y >> 10), tries = 0;
            foreach (var (wx, wy) in DeckSpots(target.TX, target.TY, 14, TeamOf(target.Owner)))
            {
                var b = Get(Occ[wy * Size + wx]); if (b == null || b.Dead || !Hostile(tower.Owner, b.Owner)) continue;
                var sides = new List<(int, int)>();
                for (int d = 0; d < 4; d++) { int x = wx - SX[d], y = wy - SY[d]; if (InMap(x, y) && Block[y * Size + x] == 0 && region[y * Size + x] == from && !Taken(x, y, tower)) sides.Add((FMath.Dist(tower.X, tower.Y, x * One + 512, y * One + 512), d)); }
                sides.Sort();
                foreach (var (_, d) in sides)
                {
                    int x = wx - SX[d], y = wy - SY[d]; if (++tries > 6) return false;
                    Paths.Find(tower.X >> 10, tower.Y >> 10, x, y, x, y, 0, team, out bool there); if (!there) continue;
                    sx = x; sy = y; wall = b; return true;
                }
            }
            return false;
        }
        bool Taken(int x, int y, Entity self) { foreach (var u in Units) if (u != self && !u.Dead && u.Kind == Kind.SiegeTower && (u.Order == Order.Dock && u.SpotX == x && u.SpotY == y || u.RampAt == y * Size + x)) return true; return Rules > 1 && Rammed(x, y); }

        /// <summary>Schickt den Turm an diese Mauer. auto: im Angriffsmarsch, die Insassen ziehen danach zum Ziel des Marsches weiter.</summary>
        bool Dock(Entity e, Entity target, bool auto)
        {
            if (!DockSpot(e, target, out int x, out int y, out var wall)) return false;
            int dx = e.DestX, dy = e.DestY; if (auto) SetOrder(e, Order.Dock, wall.Id, dx, dy, true); else SetOrder(e, Order.Dock, wall.Id, wall.X, wall.Y);
            e.ResumeAttackMove = auto; e.SpotX = x; e.SpotY = y; return true;
        }
        void StepDock(Entity e)
        {
            var b = Get(e.Target); int cx = e.SpotX * One + 512, cy = e.SpotY * One + 512, side = -1;
            if (b != null && !b.Dead) for (int d = 0; d < 4; d++) { int x = e.SpotX + SX[d], y = e.SpotY + SY[d]; if (x >= b.TX && y >= b.TY && x < b.TX + b.Size && y < b.TY + b.Size) side = d; }
            if (side < 0) { e.Order = e.ResumeAttackMove ? Order.AttackMove : Order.Idle; e.ResumeAttackMove = false; e.Target = 0; e.Path = null; e.HomeX = e.X; e.HomeY = e.Y; return; }      // die Mauer ist gefallen
            if (e.X != cx || e.Y != cy)
            {
                if (Raising(e)) return;
                if (!Walk(e, e.SpotX, e.SpotY, e.SpotX, e.SpotY, 0, cx, cy, 0)) return;
                if (e.PathComplete) { e.Working = true; return; }
                // Unterwegs hat sich etwas in den Weg gestellt
                bool march = e.ResumeAttackMove; if (++e.Fails < 4 && Dock(e, b, march)) return; e.Order = march ? Order.AttackMove : Order.Idle; e.ResumeAttackMove = false; e.Path = null; e.RepathAt = Tick + 40; return;
            }
            e.Working = true; if (e.Bridge > 0 && e.Facing != side) { Raising(e); return; }
            e.Facing = side; if (e.Bridge < BridgeTicks) { if (++e.Bridge == BridgeTicks) OpenRamp(e); return; }
            if (e.Crew.Count == 0) { e.Empty = false; return; }
            if (Tick < e.NextAttack) return;
            // Nahkämpfer zuerst, dann überzählige Schützen; drei bleiben oben und geben Deckung
            var u = e.Crew.Find(c => !c.Def.Pierce && c.Kind != Kind.Healer) ?? (e.Empty || e.Crew.FindAll(c => c.Def.Pierce).Count > Platform ? e.Crew.FindLast(c => c.Def.Pierce) : null) ?? e.Crew.Find(c => !c.Def.Pierce); if (u == null) return;
            e.NextAttack = Tick + ExitTicks; e.Crew.Remove(u); Leave(u, e.X, e.Y, true); Cross(u, e);
            if (e.ResumeAttackMove) { SetOrder(u, Order.AttackMove, 0, e.DestX, e.DestY); return; }
            var spots = DeckSpots(e.SpotX + SX[side], e.SpotY + SY[side], 12, TeamOf(e.Owner)); var (tx, ty) = spots[(1 + Tick / ExitTicks) % spots.Count]; SetOrder(u, Order.AttackMove, 0, tx * One + 512, ty * One + 512);
        }
        /// <summary>Alle hinaus, hinten herunter und rund um den Turm verteilt.</summary>
        void StepUnload(Entity e)
        {
            if (e.IsShip) { StepLand(e); return; }
            e.Working = true; if (Tick < e.NextAttack) return; if (e.Crew.Count == 0) { e.Order = Order.Idle; return; }
            var u = e.Crew[0]; e.Crew.RemoveAt(0); e.NextAttack = Tick + 5; int bx = (e.X >> 10) - SX[e.Facing], by = (e.Y >> 10) - SY[e.Facing]; if (!Paths.Passable(bx, by, TeamOf(e.Owner))) { bx = e.X >> 10; by = e.Y >> 10; }
            var spots = Formation(bx, by, e.Def.Crew + 1, TeamOf(e.Owner)); var (x, y) = spots[e.Crew.Count]; Leave(u, e.X, e.Y, false);
            // Nach einem Angriffsmarsch kämpfen sie dort weiter, sonst stellen sie sich nur auf
            SetOrder(u, e.Auto ? Order.AttackMove : Order.Move, 0, x * One + 512, y * One + 512);
        }
        /// <summary>Ein Turm im Angriffsmarsch ist am Ende seines Wegs: aussteigen lassen, anlegen oder warten, bis der Weg frei wird.</summary>
        void Arrive(Entity e)
        {
            if (e.PathComplete) { if (e.Crew.Count > 0) SetOrder(e, Order.Unload, 0, e.X, e.Y, true); else SetOrder(e, Order.Idle, 0, e.X, e.Y); return; }
            var near = NearestWork(e, 9 * One, b => b.Def.Deck); if (near != null && Dock(e, near, true)) return;
            if (++e.Fails > 30) SetOrder(e, Order.Idle, 0, e.X, e.Y); else { e.Path = null; e.RepathAt = Tick + 40; }
        }
        bool RampNear(Entity e)
        {
            int team = TeamOf(e.Owner); if (ramps[team] == 0) return false;
            foreach (var u in Units) if (u.RampAt >= 0 && TeamOf(u.Owner) == team && FMath.Dist(u.X, u.Y, e.X, e.Y) < 9 * One) return true; return false;
        }
        /// <summary>Kommt diese Einheit auf ihrem Marsch nicht weiter, weil etwas den Weg versperrt?</summary>
        static bool Blocked(Entity e) => e.Path != null && !e.PathComplete;
        Entity NearestWork(Entity e, int range, Predicate<Entity> fits)
        {
            Entity best = null; int bd = range;
            foreach (var b in Buildings) if (!b.Dead && b.Built && Hostile(e.Owner, b.Owner) && fits(b)) { int d = DistTo(e.X, e.Y, b); if (d < bd) { bd = d; best = b; } }
            return best;
        }

        // ------------------------------------------------------------ Mineure
        /// <summary>Was sich untergraben lässt: gemauerte Befestigungen.</summary>
        public static bool Undermines(Kind k) => k == Kind.Wall || k == Kind.Gate || k == Kind.Cauldron || k == Kind.Bastion || k == Kind.Tower || k == Kind.Fortress;
        bool Wet(int x, int y) { if (Ground[y * Size + x] == Sim.Ground.Water) return true; var b = Get(Occ[y * Size + x]); return b != null && (b.Kind == Kind.Moat && b.Built || b.Kind == Kind.Drawbridge); }

        /// <summary>
        /// Wo ein Stollen zu diesem Bauwerk beginnen kann: gerade davor, 3 bis 8 Felder entfernt, ohne Wasser oder Graben dazwischen.
        /// Gewählt wird das Feld, das dem Mineur am nächsten liegt: Wer weiter weg steht, gräbt länger, aber außer Reichweite.
        /// </summary>
        public bool MineSpot(Entity e, Entity target, out int sx, out int sy)
        {
            sx = sy = 0; if (target == null || target.Dead || !target.Built || !Undermines(target.Kind) || !Hostile(e.Owner, target.Owner)) return false;
            int from = RegionAt(e.X >> 10, e.Y >> 10), bad = 0;
            for (int tries = 0; tries < 4; tries++)
            {
                int best = int.MaxValue, side = -1;
                for (int d = 0; d < 4; d++) for (int i = 0; i < target.Size && (bad >> d & 1) == 0; i++)
                    {
                        int x = d == 0 ? target.TX + target.Size : d == 1 ? target.TX - 1 : target.TX + i, y = d == 2 ? target.TY + target.Size : d == 3 ? target.TY - 1 : target.TY + i;
                        for (int n = 1; n <= MineMax && InMap(x, y) && !Wet(x, y); n++, x += SX[d], y += SY[d])
                        {
                            int t = y * Size + x; if (n < MineMin || Occ[t] != 0 || Block[t] != 0 || region[t] != from) continue;
                            int dist = FMath.Dist(e.X, e.Y, x * One + 512, y * One + 512) + n * 40; if (dist < best) { best = dist; side = d; sx = x; sy = y; }
                        }
                    }
                if (side < 0) return false;
                Paths.Find(e.X >> 10, e.Y >> 10, sx, sy, sx, sy, 0, TeamOf(e.Owner), out bool there); if (there) return true; bad |= 1 << side;
            }
            return false;
        }
        /// <summary>Lässt eine Gruppe Mineure dieses Bauwerk untergraben, möglichst im selben Stollen. false: geht hier nicht.</summary>
        bool Undermine(List<Entity> men, Entity target, bool auto)
        {
            if (men.Count == 0) return false; int x = 0, y = 0; var dig = Buildings.Find(b => b.Kind == Kind.Tunnel && !b.Dead && b.Owner == men[0].Owner && b.Target == target.Id && Room(b) > 0 && DistTo(men[0].X, men[0].Y, b) < 14 * One);
            if (dig != null) { x = dig.TX; y = dig.TY; } else if (!MineSpot(men[0], target, out x, out y)) return false;
            foreach (var e in men) { int dx = e.DestX, dy = e.DestY; bool march = auto && (e.Order == Order.AttackMove || e.ResumeAttackMove); SetOrder(e, Order.Mine, target.Id, auto ? dx : target.X, auto ? dy : target.Y, auto); e.ResumeAttackMove = march; e.SpotX = x; e.SpotY = y; }
            return true;
        }
        bool MineNearby(Entity e) { var wall = NearestWork(e, 8 * One, b => Undermines(b.Kind)); return wall != null && Undermine(new List<Entity> { e }, wall, true); }
        void StepMine(Entity e)
        {
            var t = Get(e.Target); if (t == null || t.Dead) { EndAttack(e); return; }
            var b = Get(Occ[e.SpotY * Size + e.SpotX]);
            if (b != null && b.Kind == Kind.Tunnel && b.Owner == e.Owner && b.Target == t.Id && Room(b) > 0)
            {
                if (!e.Up && e.Climb == 0 && DistTo(e.X, e.Y, b) <= TouchRange) { bool march = e.ResumeAttackMove; Enter(e, b); e.ResumeAttackMove = march; }
                else if (Approach(e, b) && !e.PathComplete && ++e.Fails > 40) EndAttack(e);
                return;
            }
            int cx = e.SpotX * One + 512, cy = e.SpotY * One + 512; bool free = b == null && Block[e.SpotY * Size + e.SpotX] == 0;
            if (free && !Walk(e, e.SpotX, e.SpotY, e.SpotX, e.SpotY, 0, cx, cy, 0)) return;
            if (free && e.PathComplete)
            {
                var dig = AddBuilding(Kind.Tunnel, e.Owner, e.SpotX, e.SpotY, true); dig.Target = t.Id; int gx = FMath.Clamp(dig.TX, t.TX, t.TX + t.Size - 1) - dig.TX, gy = FMath.Clamp(dig.TY, t.TY, t.TY + t.Size - 1) - dig.TY;
                dig.Facing = gx > 0 ? 0 : gx < 0 ? 1 : gy > 0 ? 2 : 3; dig.Amount = 100 * (MineStart + MineField * (Math.Abs(gx) + Math.Abs(gy))); bool march = e.ResumeAttackMove; Enter(e, dig); e.ResumeAttackMove = march; return;
            }
            // Platz belegt oder nicht zu erreichen: anderer Ansatz, sonst mit der Hacke an die Mauer
            if (++e.Fails < 4 && MineSpot(e, t, out int x, out int y)) { e.SpotX = x; e.SpotY = y; e.Path = null; return; }
            bool resume = e.ResumeAttackMove, auto = e.Auto; SetOrder(e, Order.Attack, t.Id, e.DestX, e.DestY, auto); e.ResumeAttackMove = resume;
        }

        /// <summary>Wie weit der Stollen schon reicht, in 1/1024 Feld ab dem Eingang.</summary>
        public int Reach(Entity dig) { int start = 100 * MineStart; return dig.WorkAcc <= start ? 0 : (int)((long)(dig.WorkAcc - start) * One / (100 * MineField)); }
        /// <summary>Ticks bis zum Einsturz, wenn die Mannschaft so bleibt.</summary>
        public static int Remaining(Entity dig) => dig.Crew.Count == 0 ? 0 : Math.Max(0, dig.Amount - dig.WorkAcc) / MineSpeed[Math.Min(dig.Crew.Count, MineSpeed.Length - 1)];
        void StepTunnel(Entity b)
        {
            var t = Get(b.Target); if (t == null || t.Dead || b.Crew.Count == 0) { Vanish(b); return; }
            b.WorkAcc += MineSpeed[Math.Min(b.Crew.Count, MineSpeed.Length - 1)]; int reach = Reach(b), hx = b.X + SX[b.Facing] * reach, hy = b.Y + SY[b.Facing] * reach;
            if ((Tick + b.Id) % 10 == 0)
                for (int i = 1, x = b.TX, y = b.TY; i <= MineMax; i++)
                {
                    x += SX[b.Facing]; y += SY[b.Facing]; if (!InMap(x, y) || x >= t.TX && y >= t.TY && x < t.TX + t.Size && y < t.TY + t.Size) break; if (!Wet(x, y) || i * One > reach + One) continue;
                    Raise(Ev.Flood, b.X, b.Y, b.Owner, b.Kind); wrecked.Add((b, t.Owner)); Vanish(b, false); return;      // Wasser im Stollen
                }
            if ((Tick + b.Id) % 30 == 0 && reach > 0) Raise(Ev.Rumble, hx, hy, t.Owner, t.Kind);
            if (b.WorkAcc < b.Amount) return;
            // Die Stützen brennen, der Boden gibt nach
            Raise(Ev.CaveIn, t.X, t.Y, t.Owner, t.Kind); int team = TeamOf(b.Owner), x0 = b.Facing > 1 ? b.TX : b.Facing == 0 ? t.TX : t.TX + t.Size - 1, y0 = b.Facing < 2 ? b.TY : b.Facing == 2 ? t.TY : t.TY + t.Size - 1;
            foreach (var o in Buildings.ToArray())
            {
                if (o.Dead || !o.Built || TeamOf(o.Owner) == team || o.Def.Work || !(Undermines(o.Kind) || o.Kind == Kind.Stair || o.Kind == Kind.Palisade)) continue;
                if (o != t && (o.TX > x0 + 1 || o.TY > y0 + 1 || o.TX + o.Size < x0 || o.TY + o.Size < y0)) continue;
                o.Hp -= o == t ? CaveIn : CaveNear; if (o.Hp <= 0) Kill(o, b.Owner); else Raise(Ev.Attacked, o.X, o.Y, o.Owner, o.Kind);
            }
            Vanish(b);
        }
        /// <summary>Der Eingang verschwindet ohne Trümmer; crew: die Leute kommen unverletzt heraus und ziehen weiter, falls sie im Angriffsmarsch waren.</summary>
        void Vanish(Entity b, bool crew = true)
        {
            b.Dead = true; Clear(b); if (!crew) return; int i = 0;
            foreach (var u in b.Crew)
            {
                bool march = u.ResumeAttackMove; int gx = u.DestX, gy = u.DestY; Leave(u, b.X + SX[i % 4] * 180, b.Y + SY[i++ % 4] * 180, false); if (march) SetOrder(u, Order.AttackMove, 0, gx, gy);
            }
            b.Crew.Clear();
        }
    }
}
