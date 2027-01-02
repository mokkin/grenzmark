using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    public sealed partial class World
    {
        const int TouchRange = 870;     // Reichweite zu Gebäuden/Vorkommen, deckt auch Diagonalfelder ab

        // ------------------------------------------------------------ Bewegung
        const int MaxSearches = 24, MaxEffort = 30000;     // Wegsuchen und dabei besuchte Felder je Tick; der Rest wartet einen Tick
        int searches;
        /// <summary>Folgt dem Weg zum Rechteck. true, sobald er abgelaufen ist.</summary>
        bool Walk(Entity e, int x0, int y0, int x1, int y1, int reach, int finalX, int finalY, int goalUp = -1)
        {
            var ways = Ways(e); int area = Paths.Area, goal = y0 * Size + x0 + (goalUp + 1) * area, team = TeamOf(e.Owner);
            if (e.Path == null || e.PathGoal != goal && Tick >= e.RepathAt)
            {
                if (e.Path == null && Tick < e.RepathAt) return false;
                if (searches >= MaxSearches || Paths.Effort + Seaways.Effort > MaxEffort) { if (e.Path == null) return false; }
                else
                {
                searches++; Queue(e, -1); bool cut = Nautical && Offshore(e, ref x0, ref y0, ref x1, ref y1, reach);
                // Von der eigenen Mauer über die Treppe; Seil und Leiter außen hinab nur, wenn es anders nicht geht
                var climb = ClimbOf(e); bool calm = (climb & ~Climb.Stairs) != 0 && OnWatch(e), shy = Rules > 1 && Engine(e);
                e.Path = ways.Find(e.X >> 10, e.Y >> 10, x0, y0, x1, y1, cut ? 0 : reach, team, out e.PathComplete, calm ? Climb.Stairs : climb, e.Up, cut ? -1 : goalUp, shy);
                if (calm && !e.PathComplete) e.Path = ways.Find(e.X >> 10, e.Y >> 10, x0, y0, x1, y1, cut ? 0 : reach, team, out e.PathComplete, climb, e.Up, cut ? -1 : goalUp);
                if (cut) e.PathComplete = false;
                e.PathPos = 0; e.PathGoal = goal; Queue(e, 1);
                e.RepathAt = Tick + (e.PathComplete ? 14 : 45);
                }
            }
            if (e.PathPos >= e.Path.Count)
            {
                // Letztes Stück zum genauen Zielpunkt
                if (finalX >= 0 && e.PathComplete && (finalX >> 10) == (e.X >> 10) && (finalY >> 10) == (e.Y >> 10)) return MoveTo(e, finalX, finalY);
                // Auf dem richtigen Feld, aber an dessen Rand gedrängt: zur Mitte rücken, sonst fehlt übereck die Reichweite
                if (finalX < 0 && e.PathComplete && !e.Up) return MoveTo(e, (e.X >> 10) * One + 512, (e.Y >> 10) * One + 512);
                return true;
            }
            // Wegpunkte überspringen, solange freie Sicht besteht
            if (e.Climb > 0 && !(e.Path[e.PathPos] >= area && !e.Up)) return false;      // erst die Leiter hinunter
            if ((Tick + e.Id) % 4 == 0 && !e.Up && e.Climb == 0)
                for (int look = Math.Min(e.PathPos + 8, e.Path.Count - 1); look > e.PathPos; look--)
                {
                    int t = e.Path[look]; if (t >= area) continue;
                    bool level = true; for (int k = e.PathPos; k < look; k++) if (e.Path[k] >= area) level = false; if (!level) continue;
                    if (ways.Line(e.X, e.Y, t % Size * One + 512, t / Size * One + 512, team, Rules > 1 && Engine(e) ? Bulk : 320)) { e.PathPos = look; break; }
                }
            int wp = e.Path[e.PathPos], wx = wp % area % Size, wy = wp % area / Size; bool high = wp >= area;
            if (high ? !Paths.Treads(wx, wy, team) : !ways.Passable(wx, wy, team)) { e.Path = null; e.RepathAt = Tick + 3; return false; }
            if (high != e.Up) { if (ChangeLevel(e, wx, wy, high)) e.PathPos++; return false; }
            // Vor Leiter, Seil und Turm herrscht Gedränge: Dort genügt es, auf dem Feld zu stehen, am Turm daneben
            if (e.PathPos + 1 < e.Path.Count && e.Path[e.PathPos + 1] >= area != high && Gateway(high ? wx : e.Path[e.PathPos + 1] % area % Size, high ? wy : e.Path[e.PathPos + 1] % area / Size)
                && ((e.X >> 10) == wx && (e.Y >> 10) == wy || !high && Ramp[wp] != 0 && FMath.Dist(e.X, e.Y, wx * One + 512, wy * One + 512) < 1500)) { e.PathPos++; return false; }
            // Auf dem Wehrgang weicht man zur Seite aus: Dort muss niemand die Feldmitte genau treffen
            if (MoveTo(e, wx * One + 512, wy * One + 512) || high && e.PathPos + 1 < e.Path.Count && FMath.Dist(e.X, e.Y, wx * One + 512, wy * One + 512) < 240) e.PathPos++;
            return false;
        }
        bool Gateway(int x, int y) => Paths.Deck(x, y) == 1 || Paths.Indoors(x, y);
        bool MoveTo(Entity e, int x, int y, int speed = 0)
        {
            if (e.IsShip) return Sail(e, x, y);
            int dx = x - e.X, dy = y - e.Y, d = FMath.Dist(0, 0, dx, dy), s = speed > 0 ? speed : SpeedOf(e);
            if (d <= s) { e.X = x; e.Y = y; return true; }
            int nx = e.X + (int)((long)dx * s / d), ny = e.Y + (int)((long)dy * s / d);
            if (!Free(e, nx >> 10, ny >> 10) && Free(e, e.X >> 10, e.Y >> 10))
            {
                // An Kanten entlanggleiten, sonst neu planen
                if (dx != 0 && Free(e, nx >> 10, e.Y >> 10)) ny = e.Y;
                else if (dy != 0 && Free(e, e.X >> 10, ny >> 10)) nx = e.X;
                else { e.Path = null; e.RepathAt = Tick + 5; return false; }
            }
            e.X = nx; e.Y = ny; e.Moving = true; e.Way = Toward(dx, dy);
            if (e.Kind == Kind.SiegeTower) e.Facing = Math.Abs(dx) > Math.Abs(dy) ? dx > 0 ? 0 : 1 : dy > 0 ? 2 : 3;
            return false;
        }
        /// <summary>Hauptrichtung einer Strecke: +x, −x, +y, −y.</summary>
        static int Toward(int dx, int dy) => Math.Abs(dx) > Math.Abs(dy) ? dx > 0 ? 0 : 1 : dy > 0 ? 2 : 3;
        bool Approach(Entity e, Entity t)
        {
            // Über die Uferlinie hinweg nur so weit, dass die Waffe trägt
            if (e.IsShip || t.IsShip)
            {
                int reach = e.Order == Order.Attack ? Math.Max(t.IsUnit ? 0 : 1, (RangeOf(e) * 6 / 10) >> 10) : 1; if (t.IsUnit) return Walk(e, t.X >> 10, t.Y >> 10, t.X >> 10, t.Y >> 10, reach, -1, -1);
                return Walk(e, t.TX, t.TY, t.TX + t.Size - 1, t.TY + t.Size - 1, reach, -1, -1);
            }
            if (t.IsUnit || t.IsAnimal) return Walk(e, t.X >> 10, t.Y >> 10, t.X >> 10, t.Y >> 10, 0, t.X, t.Y, t.Up ? 1 : 0);
            if (t.Def.Tilled) return Walk(e, t.X >> 10, t.Y >> 10, t.X >> 10, t.Y >> 10, 0, t.X, t.Y, 0);
            return Walk(e, t.TX, t.TY, t.TX + t.Size - 1, t.TY + t.Size - 1, 1, -1, -1, 0);
        }

        void Separate()
        {
            foreach (var a in Units)
            {
                if (a.IsShip) { if (!a.Dead) Drift(a); continue; }
                if (a.Dead || a.Working || a.Climb > 0 || Paths.Indoors(a.X >> 10, a.Y >> 10)) continue; bool bulky = Rules > 1 && Engine(a); if (bulky && Planted(a)) continue;
                int cx = a.X >> 12, cy = a.Y >> 12, px = 0, py = 0, tx = a.X >> 10, ty = a.Y >> 10;
                // Auf dem Wehrgang: zu welchen Seiten geht es weiter? Überall sonst stehen Zinnen
                bool west = !a.Up || Paths.Deck(tx - 1, ty) == 1, east = !a.Up || Paths.Deck(tx + 1, ty) == 1, south = !a.Up || Paths.Deck(tx, ty - 1) == 1, north = !a.Up || Paths.Deck(tx, ty + 1) == 1, wide = west || east || Paths.Indoors(tx - 1, ty) || Paths.Indoors(tx + 1, ty), deep = south || north || Paths.Indoors(tx, ty - 1) || Paths.Indoors(tx, ty + 1);
                for (int gy = Math.Max(0, cy - 1); gy <= Math.Min(cellN - 1, cy + 1); gy++)
                    for (int gx = Math.Max(0, cx - 1); gx <= Math.Min(cellN - 1, cx + 1); gx++)
                        foreach (var b in cells[gy * cellN + gx])
                        {
                            if (b == a || b.Dead || b.Working || b.Up != a.Up || b.Climb > 0 || b.IsShip) continue;
                            int dx = a.X - b.X, dy = a.Y - b.Y, min = bulky && Engine(b) && Rests(a) && Rests(b) || a.Kind == Kind.TradeCart && b.Kind == Kind.TradeCart && a.Way == b.Way ? 1000 : bulky && Rules > 6 && Engine(b) ? 880 : 600;
                            if (a.Front >= 0 && b.Front >= 0 && a.Owner == b.Owner && min == 600 && (Seeks(a) || Seeks(b))) min = 340;      // Beim Antreten tritt man zwischen die anderen
                            if (dx > min || dx < -min || dy > min || dy < -min) continue;
                            // Gleichgerichtete Marschkolonnen nicht ausbremsen
                            if (a.Kind == Kind.Settler && b.Kind == Kind.Settler && (a.Moving || b.Moving)) continue;
                            int d = FMath.Dist(0, 0, dx, dy);
                            if (d >= min) continue;
                            if (d == 0) { dx = a.Id > b.Id ? 1 : -1; dy = (a.Id + b.Id) % 2 == 0 ? 1 : -1; d = 1; }
                            int f = Math.Min((min - d) / 5, 60);
                            // Ein Rammbock an der Wand weicht nicht: Wer vorbei will oder vor seinem Stamm steht, wird zur Seite gedrängt
                            if (Rules > 1 && Planted(b)) { int s = b.Facing < 2 ? dy : dx; s = s != 0 ? Math.Sign(s) : a.Id % 2 == 0 ? 1 : -1; if (b.Facing < 2) py += s * Math.Max(f, 24); else px += s * Math.Max(f, 24); continue; }
                            // Auf gerader Mauer: Wer geht, hält sich rechts, wer steht, macht Platz. So kommen Freunde aneinander vorbei
                            if (wide != deep && (a.Moving || b.Moving) && !(a.Moving && b.Moving && a.Way == b.Way) && TeamOf(a.Owner) == TeamOf(b.Owner))
                            { int way = a.Moving ? a.Way : b.Way ^ 1, s = (way == 0 || way == 3 ? -1 : 1) * 30; if (way < 2) py += s; else px += s; continue; }
                            // Sonst nur längs ausweichen
                            if (wide != deep) { int s = wide ? dx : dy; s = s != 0 ? Math.Sign(s) : a.Id > b.Id ? 1 : -1; if (wide) px += s * f; else py += s * f; continue; }
                            px += dx * f / d; py += dy * f / d;
                        }
                if (px == 0 && py == 0) continue;
                int nx = a.X + FMath.Clamp(px, -60, 60), ny = a.Y + FMath.Clamp(py, -60, 60);
                if (a.Up) { nx = Within(nx, a.X, tx, west, east); ny = Within(ny, a.Y, ty, south, north); }
                else if (bulky) { int team = TeamOf(a.Owner); nx = Within(nx, a.X, tx, Paths.Passable(tx - 1, ty, team), Paths.Passable(tx + 1, ty, team), Bulk); ny = Within(ny, a.Y, ty, Paths.Passable(tx, ty - 1, team), Paths.Passable(tx, ty + 1, team), Bulk); }
                if (Slides(a, nx >> 10, a.Y >> 10)) a.X = nx;
                if (Slides(a, a.X >> 10, ny >> 10)) a.Y = ny;
            }
        }

        /// <summary>Hält beim Ausweichen Abstand zu den Zinnen; wer schon dort steht, rückt wenigstens nicht weiter hinaus.</summary>
        static int Within(int to, int now, int tile, bool low, bool high, int rim = 350)
        {
            int a = tile * One + rim, b = tile * One + One - rim;
            if (!low && to < a) return Math.Max(to, Math.Min(now, a));
            return !high && to > b ? Math.Min(to, Math.Max(now, b)) : to;
        }

        /// <summary>Darf eine Einheit durch Gedränge auf dieses Feld geraten? Auf Treppen und von ihnen herunter nicht.</summary>
        bool Slides(Entity e, int tx, int ty)
        {
            bool same = tx == e.X >> 10 && ty == e.Y >> 10;
            return e.Up ? same || Paths.Deck(tx, ty) == 1 && Paths.Deck(e.X >> 10, e.Y >> 10) == 1 : Paths.Passable(tx, ty, TeamOf(e.Owner));
        }

        // ------------------------------------------------------------ Befehle abarbeiten
        void StepUnit(Entity e)
        {
            int climb = e.Climb;
            if (e.Crew != null && e.Crew.Count > 0) StepCrew(e);
            if (e.Bridge == 0 || e.Order == Order.Dock || !Raising(e)) StepOrder(e);
            if (climb > 0 && e.Climb == climb && !e.Up) e.Climb = Math.Max(0, climb - 2);       // Leiter hinunter
            if (e.IsShip && !e.Moving) e.Pace = Math.Max(0, e.Pace - 8);
        }
        /// <summary>Hier wird gerade gebaut: Wer im Weg steht, geht geradewegs zum nächsten freien Feld und macht dann weiter.</summary>
        bool Aside(Entity e)
        {
            int tx = e.X >> 10, ty = e.Y >> 10, team = TeamOf(e.Owner);
            if (e.IsShip) { if (Seaways.Passable(tx, ty, team) || !Mooring(tx, ty, 1, e.X, e.Y, 0, out int sx, out int sy, e)) return false; e.Path = null; MoveTo(e, sx * One + One / 2, sy * One + One / 2); return true; }
            if (!e.Up && e.Climb == 0 && Paths.Indoors(tx, ty)) return Doorway(e, tx, ty);
            if (e.Up || e.Climb > 0 || e.Bridge > 0 || Paths.Passable(tx, ty, team) || !(Rules > 1 && WayOff(e, team, out int x, out int y)) && !FindFree(tx, ty, 1, e.X, e.Y, team, out x, out y)) return false;
            e.Path = null; MoveTo(e, x * One + One / 2, y * One + One / 2); return true;
        }
        /// <summary>Nächstes freies Feld, das vom Bauplatz aus geradewegs zu erreichen ist, ohne eine Ecke Wasser, einen Graben oder eine Mauer zu streifen.</summary>
        bool WayOff(Entity e, int team, out int fx, out int fy)
        {
            int tx = e.X >> 10, ty = e.Y >> 10, site = Occ[ty * Size + tx]; fx = tx; fy = ty; if (site == 0) return false;
            for (int r = 1; r < 7; r++)
            {
                long best = long.MaxValue;
                for (int y = ty - r; y <= ty + r; y++) for (int x = tx - r; x <= tx + r; x++)
                    {
                        if (Math.Max(Math.Abs(x - tx), Math.Abs(y - ty)) != r || !Paths.Passable(x, y, team)) continue; long dx = x * One + 512 - e.X, dy = y * One + 512 - e.Y, d = dx * dx + dy * dy; if (d >= best) continue;
                        int n = 16 * r; bool clear = true; for (int i = 1; clear && i < n; i++) { int a = (int)(e.X + dx * i / n) >> 10, b = (int)(e.Y + dy * i / n) >> 10; clear = Occ[b * Size + a] == site || Paths.Passable(a, b, team); }
                        if (clear) { best = d; fx = x; fy = y; }
                    }
                if (best != long.MaxValue) return true;
            }
            return false;
        }
        void StepOrder(Entity e)
        {
            if (Aside(e)) return;
            if (e.Kind == Kind.Settler && Rules > 2 && (Tick + e.Id) % 16 == 0) Rouse(e);
            switch (e.Order)
            {
                case Order.Idle:
                    if (e.Up && Paths.Indoors(e.X >> 10, e.Y >> 10)) { Linger(e); break; }
                    if (e.Plan != null && !e.Fled && Proceed(e)) break;
                    if (e.IsMilitary && e.Kind != Kind.Scout && (Tick + e.Id) % 8 == 0 && !Engage(e, false) && e.Watch != Watch.None && FMath.Dist(e.X, e.Y, e.PostX, e.PostY) > One) ToPost(e);
                    if (e.Order == Order.Idle && e.Front >= 0) StepBack(e);
                    break;
                case Order.Move:
                    if (e.Watch != Watch.None && (e.Auto || e.Watch == Watch.Guard && InWard(e)) && (Tick + e.Id) % 8 == 0) { bool auto = e.Auto; e.Auto = true; if (Engage(e, false)) break; e.Auto = auto; }
                    if (InStep(e)) break;
                    if (Walk(e, e.DestX >> 10, e.DestY >> 10, e.DestX >> 10, e.DestY >> 10, 0, e.DestX, e.DestY, WantUp(e, e.DestX, e.DestY))) { e.Order = Order.Idle; e.HomeX = e.X; e.HomeY = e.Y; if (e.Watch != Watch.None && !e.PathComplete) { e.PostX = e.X; e.PostY = e.Y; } }
                    break;
                case Order.AttackMove:
                    if ((Tick + e.Id) % 8 == 0 && (Engage(e, true) || Join(e))) break;
                    if (InStep(e)) break;
                    if (Walk(e, e.DestX >> 10, e.DestY >> 10, e.DestX >> 10, e.DestY >> 10, 0, e.DestX, e.DestY, WantUp(e, e.DestX, e.DestY)))
                    {
                        if (e.Kind == Kind.SiegeTower) { Arrive(e); break; }
                        if (!e.PathComplete && BreakThrough(e, true)) break;
                        e.Order = Order.Idle; e.HomeX = e.X; e.HomeY = e.Y;
                    }
                    break;
                case Order.Attack: StepAttack(e); break;
                case Order.Gather: StepGather(e); break;
                case Order.Return: StepReturn(e); break;
                case Order.Build: StepBuild(e); break;
                case Order.Heal: StepHeal(e); break; case Order.Repair: StepRepair(e); break;
                case Order.Board: StepBoard(e); break;
                case Order.Dock: StepDock(e); break;
                case Order.Unload: StepUnload(e); break;
                case Order.Mine: StepMine(e); break;
                case Order.Work: StepWork(e); break;
                case Order.Leave: StepLeave(e); break;
                case Order.Fetch: StepFetch(e); break;
                case Order.Enshrine: StepEnshrine(e); break;
                case Order.Haul: StepHaul(e); break;
                case Order.Convert: StepConvert(e); break;
            }
        }

        // ------------------------------------------------------------ Kampf
        Entity NearestEnemyUnit(int x, int y, int player, int range, int minRange = 0, int level = -1, Entity self = null)
        {
            Entity best = null; int bd = int.MaxValue, r = (range >> 12) + 1, cx = x >> 12, cy = y >> 12;
            for (int gy = Math.Max(0, cy - r); gy <= Math.Min(cellN - 1, cy + r); gy++)
                for (int gx = Math.Max(0, cx - r); gx <= Math.Min(cellN - 1, cx + r); gx++)
                    foreach (var o in cells[gy * cellN + gx])
                    {
                        if (o.Dead || o.Inside != 0 || !Hostile(player, o.Owner) || level >= 0 && o.Up != (level == 1)) continue;
                        int d = DistTo(x, y, o);
                        if (d > range || d < minRange || self != null && !(InReach(self, o, d) && Allowed(self, o, d))) continue;
                        if (!o.IsMilitary) d += 2 * One;      // Krieger zuerst
                        if (d < bd || d == bd && o.Id < best.Id) { bd = d; best = o; }
                    }
            return best;
        }
        Entity NearestEnemyBuilding(int x, int y, int player, int range, bool walls, bool fill = false, Entity self = null)
        {
            Entity best = null; int bd = int.MaxValue;
            foreach (var b in Buildings)
            {
                if (b.Dead || !Hostile(player, b.Owner) || !walls && Rampart(b.Kind) || b.Def.Work && !(fill && b.Kind == Kind.Moat && b.Built)) continue;
                int d = DistTo(x, y, b);
                if (d <= range && d < bd && (self == null || InReach(self, b, d) && Allowed(self, b, d))) { bd = d; best = b; }
            }
            return best;
        }
        /// <summary>Teile der Befestigung, die nur angegriffen werden, wenn sie im Weg stehen.</summary>
        internal static bool Rampart(Kind k) => k == Kind.Wall || k == Kind.Gate || k == Kind.Palisade || k == Kind.Stair || k == Kind.Drawbridge || k == Kind.Moat || k == Kind.Trap || k == Kind.Pitch;
        bool Engage(Entity e, bool buildings)
        {
            if (e.Climb > 0 || e.IsShip && e.Def.Attack == 0 || e.Up && Paths.Indoors(e.X >> 10, e.Y >> 10)) return false;
            int sight = e.Watch == Watch.Hold ? Grip(e) : Math.Max(Math.Max(e.Def.Sight * One, RangeOf(e)), e.Watch == Watch.Guard ? 2 * e.WardR : 0), level = -1; if (e.Watch == Watch.Guard) buildings = true; bool melee = !e.Def.Pierce && !e.Def.Lob;
            // Von der Mauer herab nur schießen, nicht hinunterlaufen; von unten nur hinauf, wenn es Leitern gibt
            if (e.Up) { buildings = false; if (melee) level = 1; else sight = RangeOf(e); }
            else if (melee && (ClimbOf(e) & Climb.Ladders) == 0 && !RampNear(e)) level = 0;
            if (e.Kind == Kind.Healer)
            {
                if (e.Relic != 0) return false;      // beide Hände voll
                var hurt = NearestWounded(e, sight);
                if (hurt == null) return Exhort(e);
                AutoAttack(e, hurt); e.Order = Order.Heal;
                return true;
            }
            if (e.Kind == Kind.SiegeTower)
            {
                // Im Angriffsmarsch an die nächste Mauer, wenn sonst kein Weg zum Ziel führt
                if (!buildings || !Blocked(e) || (Tick + e.Id) % 40 != 0) return false;
                var near = NearestWork(e, 9 * One, b => b.Def.Deck); return near != null && Dock(e, near, true);
            }
            if (e.Kind == Kind.Sapper)
            {
                // Kämpft nur in Notwehr; versperrt eine Mauer den Weg, gräbt er
                sight = 3 * One; if (e.Watch != Watch.None) buildings = false; if (buildings && Blocked(e) && (Tick + e.Id) % 40 == 0 && NearestEnemyUnit(e.X, e.Y, e.Owner, sight, 0, level, e) == null && MineNearby(e)) return true;
            }
            if (e.Kind == Kind.Ram)
            {
                // Auf dem Marsch bricht er Mauern nur, wenn sie im Weg stehen
                var wall = NearestEnemyBuilding(e.X, e.Y, e.Owner, buildings ? sight : 4 * One, Rules < 2 || !buildings || Blocked(e), false, e);
                if (wall != null) AutoAttack(e, wall);
                return wall != null;
            }
            Entity t = null;
            if ((e.Def.Tags & Tag.Siege) != 0 && (e.Def.BonusVs & Tag.Building) != 0 && buildings) t = NearestEnemyBuilding(e.X, e.Y, e.Owner, sight, true, false, e);
            if (t == null) t = NearestEnemyUnit(e.X, e.Y, e.Owner, sight, e.Def.MinRange, level, e);
            if (t == null && buildings) t = NearestEnemyBuilding(e.X, e.Y, e.Owner, sight, false, false, e);
            if (t == null) return false;
            AutoAttack(e, t);
            return true;
        }
        Entity NearestWounded(Entity e, int range)
        {
            Entity best = null; int bd = range; bool watch = OnWatch(e);
            foreach (var u in Units)
            {
                if (u == e || u.Dead || u.Hp >= u.MaxHp || TeamOf(u.Owner) != TeamOf(e.Owner) || (u.Def.Tags & (Tag.Siege | Tag.Ship)) != 0) continue;
                int d = FMath.Dist(e.X, e.Y, u.X, u.Y); if (!Allowed(e, u, d)) continue; if (watch && !u.Up && d > e.Def.Range) continue;      // von der Mauer nicht hinunter
                if (d < bd) { bd = d; best = u; }
            }
            return best;
        }
        void StepHeal(Entity e)
        {
            var t = Get(e.Target);
            if (t == null || t.Dead || t.Inside != 0 || t.Hp >= t.MaxHp || (t.Def.Tags & (Tag.Siege | Tag.Ship)) != 0) { EndAttack(e); return; }
            if (DistTo(e.X, e.Y, t) > e.Def.Range) { if (e.Auto && !Allowed(e, t, DistTo(e.X, e.Y, t))) { EndAttack(e); return; } if (e.Auto && !t.Up && OnWatch(e)) { EndAttack(e); return; } if (Approach(e, t) && !e.PathComplete && ++e.Fails > 40) EndAttack(e); return; }
            e.Path = null; e.Working = true;
            if (Tick < e.NextAttack) return;
            e.NextAttack = Tick + e.Def.Cooldown;
            t.Hp = Math.Min(t.MaxHp, t.Hp + (Players[e.Owner].Faction == Faction.Byzantiner ? 2 : 1));
        }
        bool BreakThrough(Entity e, bool resume)
        {
            if (e.Up || e.Climb > 0) return false;
            bool ordered = e.Order == Order.Attack && !e.Auto;      // nach der Bresche weiter zum befohlenen Ziel
            if (e.Kind == Kind.Sapper && MineNearby(e)) { if (ordered) e.ResumeAttackMove = true; return true; }
            var t = NearestEnemyBuilding(e.X, e.Y, e.Owner, Math.Max(3 * One, RangeOf(e)), true, CanFill(e), e);
            if (t == null || t.Id == e.Target || e.Def.Attack == 0) return false;
            int aim = e.Target; AutoAttack(e, t);
            if (ordered) { e.ResumeAttackMove = true; if (Rules > 1) e.Aim = aim; }
            return true;
        }
        void AutoAttack(Entity e, Entity t)
        {
            bool resume = e.Order == Order.AttackMove || e.ResumeAttackMove;
            int dx = e.DestX, dy = e.DestY;
            SetOrder(e, Order.Attack, t.Id, dx, dy, true);
            e.ResumeAttackMove = resume; e.Seen = gaps;
        }
        /// <param name="onward">Der Weg ist frei: weiter zum befohlenen Ziel, das hinter der Mauer lag.</param>
        void EndAttack(Entity e, bool onward = false)
        {
            if (e.Duty != Order.Idle) { BackToWork(e); return; }
            var aim = e.Aim != 0 ? Get(e.Aim) : null; e.Aim = 0;
            if (onward && aim != null && !aim.Dead && aim.Inside == 0) { int hx = e.HomeX, hy = e.HomeY; SetOrder(e, Order.Attack, aim.Id, aim.X, aim.Y); e.HomeX = hx; e.HomeY = hy; return; }
            e.Target = 0; e.Path = null; e.PathGoal = -1;
            if (e.ResumeAttackMove) { e.Order = Order.AttackMove; e.ResumeAttackMove = false; }
            else if (e.Plan != null) { e.Order = Order.Idle; e.HomeX = e.X; e.HomeY = e.Y; return; }
            else if (e.Watch != Watch.None) { ToPost(e); return; }
            else if (Relieve(e)) return;
            else if (e.Auto && FMath.Dist(e.X, e.Y, e.HomeX, e.HomeY) > 2 * One) { e.Order = Order.Move; e.DestX = e.HomeX; e.DestY = e.HomeY; }
            else { e.Order = Order.Idle; e.HomeX = e.X; e.HomeY = e.Y; }
            if (e.IsMilitary && e.Kind != Kind.Scout) { if (e.Order == Order.AttackMove) Engage(e, true); else if (e.Order == Order.Idle) Engage(e, false); }
        }
        void StepAttack(Entity e)
        {
            var t = Get(e.Target);
            if (t != null && t.Inside != 0) { t = Get(t.Inside); e.Target = t == null ? 0 : t.Id; }      // eingestiegen: dann den Turm oder Stollen
            if (t == null || t.Dead || Rules > 6 && t.Owner >= 0 && t.Kind != Kind.Pitch && !Hostile(e.Owner, t.Owner)) { EndAttack(e, true); return; }
            // Anderswo ist ein Durchlass entstanden: nicht länger auf die Mauer einschlagen, sondern den Weg neu suchen
            if (e.Auto && e.ResumeAttackMove && e.Seen != gaps && t.IsBuilding && (t.Def.Deck || Rampart(t.Kind)) && (e.Def.Tags & Tag.Siege) == 0) { EndAttack(e, true); return; }
            if (e.Auto && !e.ResumeAttackMove && e.Watch != Watch.Guard && FMath.Dist(e.X, e.Y, e.HomeX, e.HomeY) > (e.Duty != Order.Idle ? 6 : 11) * One) { EndAttack(e); return; }
            int d = DistTo(e.X, e.Y, t), range = RangeOf(e); if (e.Auto && !e.ResumeAttackMove && !Allowed(e, t, d)) { EndAttack(e); return; } bool across = Across(e, t); if (across && !Hits(e, t)) { EndAttack(e); return; }
            if (t.IsBuilding && (range < TouchRange || t.Kind == Kind.Moat)) range = TouchRange;
            if (t.Def.Work && !(t.Kind == Kind.Moat && CanFill(e)) && !(t.Kind == Kind.Pitch && t.Built && t.Burn == 0 && Lit(e))) { EndAttack(e); return; }
            if (e.Climb > 0) { Approach(e, t); return; }
            if (Rules > 1 && e.Kind == Kind.Ram && t.IsBuilding && !across && Batter(e, t)) return;
            bool watch = e.Def.Pierce && OnWatch(e); if (watch && (!e.Auto && Crowded(e) || Paths.Indoors(e.X >> 10, e.Y >> 10))) { Overlook(e, t); return; }
            if (d < e.Def.MinRange)
            {
                if (e.Auto) { var o = NearestEnemyUnit(e.X, e.Y, e.Owner, range, e.Def.MinRange, -1, e); if (o != null) e.Target = o.Id; }
                return;
            }
            if (d <= range && Reaches(e, t) && !(e.Up && t.Kind == Kind.Moat))
            {
                e.Path = null;
                if (Tick >= e.NextAttack) { e.NextAttack = Tick + CooldownOf(e); e.LastAttackTick = Tick; Strike(e, t, d); }
                return;
            }
            if (e.Up && e.Auto && !(t.IsUnit && t.Up && !e.Def.Pierce)) { EndAttack(e); return; }
            if (watch) { Overlook(e, t); return; }
            if (e.Auto && t.IsBuilding && (Tick + e.Id) % 12 == 0)
            {
                var u = NearestEnemyUnit(e.X, e.Y, e.Owner, 5 * One, e.Def.MinRange, e.Def.Pierce || e.Def.Lob ? -1 : 0, e);
                if (u != null) { AutoAttack(e, u); return; }
            }
            if (Approach(e, t) && !e.PathComplete)
            {
                if (!across && BreakThrough(e, true)) return;
                if ((e.Auto || across) && ++e.Fails > 40) EndAttack(e);
            }
        }
        void Strike(Entity e, Entity t, int dist)
        {
            if (t.Kind == Kind.Moat) { Fill(t, e); return; }
            if (e.Kind == Kind.Cauldron) { Pour(e, t); return; }
            if (e.Kind == Kind.FireShip) { Blast(e); return; }
            if (e.Def.Pierce || e.Def.Lob)
            {
                int speed = e.Kind == Kind.Janissary ? 1500 : e.Kind == Kind.Cannon || e.Kind == Kind.ThunderCog ? 1100 : e.Kind == Kind.Catapult ? 300 : e.Kind == Kind.Axeman ? 330 : e.Def.Skewer ? 760 : 520;
                bool fire = Lit(e);
                for (int i = 0; i < e.Def.Volley; i++)
                    Projectiles.Add(new Projectile { Id = nextId++, X0 = e.X, Y0 = e.Y, X1 = t.X, Y1 = t.Y, Target = t.Id, Owner = e.Owner, Born = Tick + i * 3, Lands = Tick + i * 3 + 2 + dist / speed, Damage = AttackOf(e), Splash = e.Def.Splash, Source = e.Kind, Fire = fire, High = e.Inside != 0 });
                Raise(Ev.Shot, e.X, e.Y, e.Owner, e.Kind);
            }
            else
            {
                Hurt(t, AttackOf(e), false, e.Def, e.Owner, e);
                // Rundumschlag trifft auch Umstehende
                if (e.Def.Splash > 0)
                    foreach (var u in Units) if (u != t && u.Up == t.Up && Hostile(e.Owner, u.Owner) && DistTo(t.X, t.Y, u) <= e.Def.Splash) Hurt(u, AttackOf(e) * 2 / 3, false, e.Def, e.Owner, null);
                if (e.Kind == Kind.Dromon) Raise(Ev.Flame, t.X, t.Y, e.Owner, e.Kind); else Raise(Ev.Hit, e.X, e.Y, e.Owner, e.Kind);
            }
        }
        void Hurt(Entity t, int attack, bool pierce, Def source, int by, Entity attacker)
        {
            if (t.Dead) return;
            if (t.IsAnimal) { HurtAnimal(t, attack, by, attacker); return; }
            int dmg = attack - ArmorOf(t, pierce) / source.Penetrate;
            if ((t.Def.Tags & source.BonusVs) != 0)
            {
                dmg += source.Bonus;
                if (source.Kind == Kind.Spearman && by >= 0 && Players[by].Has(Tech.Pikes)) dmg += 8;
            }
            if (Rules > 2 && source.Kind == Kind.Settler && (t.Def.Tags & Tag.Siege) != 0) dmg += Wrecking;
            t.Hp -= Math.Max(1, dmg);
            if (t.Owner >= 0) Raise(Ev.Attacked, t.X, t.Y, t.Owner, t.Kind);
            if (LordId != 0) Imperil(t);
            if (t.Hp <= 0) { Kill(t, by); return; }
            if (attacker != null && t.IsMilitary && t.Order == Order.Idle && t.Kind != Kind.Scout && t.Def.Attack > 0 && !(Across(t, attacker) && !Hits(t, attacker)) && Allowed(t, attacker, DistTo(t.X, t.Y, attacker))) AutoAttack(t, attacker);
            // Siedler schlagen zurück, wenn der Angreifer vor ihnen steht, außer sie laufen gerade auf Befehl davon
            if (Rules > 2 && attacker != null && t.Kind == Kind.Settler && attacker.IsUnit && !attacker.IsShip && t.Order != Order.Move && t.Order != Order.Leave && t.Order != Order.Board && t.Order != Order.Attack && t.Up == attacker.Up && t.Climb == 0 && DistTo(t.X, t.Y, attacker) < 2 * One) Defend(t, attacker);
        }
        void StepProjectiles()
        {
            for (int i = 0; i < Projectiles.Count; i++)
            {
                var p = Projectiles[i];
                var t = Get(p.Target); if (t != null && t.Inside != 0) t = Get(t.Inside);
                if (p.Splash == 0 && t != null && !t.Dead) { p.X1 = t.X; p.Y1 = t.Y; }
                if (Tick < p.Lands) continue;
                var def = Defs.Get(p.Source);
                if (def.Skewer)
                {
                    // Alles auf der Bahn, das eigentliche Ziel mit vollem Schaden
                    foreach (var u in Units)
                        if (u != t && (t == null || u.Up == t.Up) && Hostile(p.Owner, u.Owner) && NearPath(p, u)) Hurt(u, p.Damage * 2 / 3, true, def, p.Owner, null);
                    if (t != null && !t.Def.Work) Hurt(t, p.Damage, true, def, p.Owner, null);
                    Raise(Ev.Hit, p.X1, p.Y1, p.Owner, p.Source);
                }
                else if (p.Splash == 0) { if (t != null && !t.Def.Work) Hurt(t, p.Damage, !def.Cleaves, def, p.Owner, NearestShooter(p, t)); }
                else
                {
                    foreach (var u in Units) if (Hostile(p.Owner, u.Owner) && DistTo(p.X1, p.Y1, u) <= p.Splash) Hurt(u, p.Damage, true, def, p.Owner, null);
                    Entity hit = null; int hd = p.Splash;
                    foreach (var b in Buildings) if (Hostile(p.Owner, b.Owner) && !b.Def.Work) { int d = DistTo(p.X1, p.Y1, b); if (d < hd) { hd = d; hit = b; } }
                    if (hit != null) Hurt(hit, p.Damage, true, def, p.Owner, null);
                    Raise(Ev.Hit, p.X1, p.Y1, p.Owner, p.Source);
                }
                if (p.Fire) Scorch(p, t);
            }
            Projectiles.RemoveAll(p => Tick >= p.Lands);
        }
        /// <summary>Liegt die Einheit höchstens ein halbes Feld neben der Flugbahn (samt einem Feld dahinter)?</summary>
        static bool NearPath(Projectile p, Entity u)
        {
            long dx = p.X1 - p.X0, dy = p.Y1 - p.Y0, ux = u.X - p.X0, uy = u.Y - p.Y0; int len = FMath.Dist(p.X0, p.Y0, p.X1, p.Y1);
            if (len == 0) return false;
            long along = (ux * dx + uy * dy) / len, off = Math.Abs(ux * dy - uy * dx) / len;
            return along > 0 && along < len + One && off < 560;
        }
        Entity NearestShooter(Projectile p, Entity t) => t.IsUnit && t.Order == Order.Idle ? NearestEnemyUnit(t.X, t.Y, t.Owner, 9 * One, 0, -1, t) : null;

        // ------------------------------------------------------------ Arbeit
        static int GatherTicks(Kind k) => k == Kind.Field || k == Kind.Wheat ? 38 : k == Kind.Hopyard ? 40 : k == Kind.Berries ? 28 : k == Kind.Tree ? 34 : k == Kind.StoneRock ? 38 : k == Kind.SilverRock ? 36 : k == Kind.ShoreFish ? 30 : k == Kind.Weir ? 34 : 22;

        void StepGather(Entity e)
        {
            var n = Get(e.Target);
            if (n == null || n.Dead) { NextNode(e); return; }
            if (n.Def.Tilled)
            {
                var w = WorkerOf(n); if (w != null && w != e) { NextNode(e); return; }
                n.FieldWorker = e.Id;
            }
            if (e.CarryAmount >= CarryCap(e)) { GoReturn(e); return; }
            if (n.IsAnimal && n.Hp > 0) { StepHunt(e, n); return; }
            bool near = n.Def.Tilled && !e.IsShip ? FMath.Dist(e.X, e.Y, n.X, n.Y) < 700 : DistTo(e.X, e.Y, n) <= TouchRange;
            if (!near)
            {
                if (Approach(e, n)) { if (++e.Fails > 3) { e.Order = Order.Idle; e.Target = 0; } else NextNode(e); }
                return;
            }
            e.Working = true;
            e.WorkAcc += GatherPercent(e.Owner, n.Yields, e.IsShip);
            int need = GatherTicks(n.Kind) * 100;
            if (n.Kind.Fishy() || n.Kind == Kind.Weir) { if ((Tick + e.Id) % 100 == 0) Raise(Ev.Catch, e.X, e.Y, e.Owner, e.Kind); }
            else if ((Tick + e.Id) % 20 == 0) Raise(Ev.Chop, e.X, e.Y, e.Owner, n.Kind);
            if (e.WorkAcc < need) return;
            e.WorkAcc -= need; e.Carry = n.Yields; e.CarryAmount++; e.Fails = 0;
            if (!n.Def.Tilled && --n.Amount <= 0)
            {
                n.Dead = true; if (n.IsAnimal) return;
                Occ[n.TY * Size + n.TX] = 0; if (!n.Kind.Fishy()) Block[n.TY * Size + n.TX] = 0;
            }
        }
        void NextNode(Entity e)
        {
            // In einer Kette ist hier Schluss; was er noch trägt, bringt er vorher weg, wenn er danach etwas anderes holt
            if (Pending(e)) { if (e.CarryAmount > 0 && !(e.Plan[0].Type == Cmd.Gather && Get(e.Plan[0].Target) is Entity next && next.Yields == e.Carry)) { e.LastNode = 0; GoReturn(e); } else Onward(e); return; }
            if (e.IsShip) { NextShoal(e); return; }
            var n = FindNode(e.Owner, e.LastNodeKind, e.NodeX, e.NodeY, 11 * One, e.X, e.Y, e.Target);
            if (n == null && Defs.Get(e.LastNodeKind == Kind.None ? Kind.Tree : e.LastNodeKind).IsAnimal)
                n = FindNode(e.Owner, Kind.Sheep, e.NodeX, e.NodeY, 11 * One, e.X, e.Y, e.Target) ?? FindNode(e.Owner, Kind.Berries, e.NodeX, e.NodeY, 14 * One, e.X, e.Y, 0);
            if (n == null && (e.LastNodeKind == Kind.Berries || e.LastNodeKind == Kind.ShoreFish || Defs.Get(e.LastNodeKind == Kind.None ? Kind.Tree : e.LastNodeKind).IsAnimal)) n = FindNode(e.Owner, Kind.Field, e.NodeX, e.NodeY, 14 * One, e.X, e.Y, 0);
            if (n == null) { if (e.CarryAmount > 0) { e.LastNode = 0; GoReturn(e); } else { e.Order = Order.Idle; e.Target = 0; } return; }
            int fails = e.Fails;
            StartGather(e, n);
            e.Fails = fails;
        }
        /// <summary>Ist ein Schwarm leer, geht es zum nächsten, dann zu den Uferfischen, zuletzt an eine freie eigene Reuse.</summary>
        void NextShoal(Entity e)
        {
            Entity n = null; foreach (var k in new[] { e.LastNodeKind == Kind.Weir ? Kind.Weir : Kind.Shoal, Kind.Shoal, Kind.ShoreFish, Kind.Weir }) n ??= FindNode(e.Owner, k, e.NodeX, e.NodeY, 24 * One, e.X, e.Y, e.Target, true);
            if (n != null) { int fails = e.Fails; if (n.Kind == Kind.Weir) Employ(e, n); else StartGather(e, n); e.Fails = fails; }
            else if (e.CarryAmount > 0) { e.LastNode = 0; GoReturn(e); } else { e.Order = Order.Idle; e.Target = 0; }
        }
        internal Entity FindNode(int player, Kind k, int cx, int cy, int range, int ux, int uy, int exclude, bool afloat = false)
        {
            Entity best = null; int bd = int.MaxValue, from = afloat ? BasinAt(ux >> 10, uy >> 10) : RegionAt(ux >> 10, uy >> 10);
            bool tilled = k != Kind.None && Defs.Get(k).Tilled;
            foreach (var n in tilled ? Buildings : k.Beast() ? Animals : Nodes)
            {
                if (n.Kind != k || n.Dead || n.Id == exclude) continue;
                if (Math.Abs(n.X - cx) > range || Math.Abs(n.Y - cy) > range) continue;
                if (tilled && (n.Owner != player || !n.Built || WorkerOf(n) != null)) continue;
                int d = FMath.Dist(n.X, n.Y, cx, cy) + FMath.Dist(n.X, n.Y, ux, uy) / 2;
                if (n.IsAnimal && n.Hp > 0) d += 3 * One;      // erst aufbrauchen, was schon liegt
                if (d >= bd) continue;
                if (!Reachable(n, from, afloat)) continue;
                if (k.Fishy()) { foreach (var u in Units) if (u.Target == n.Id && u.Order == Order.Gather && !u.Dead) d += 5 * One / 2; if (d >= bd) continue; }      // nicht alle an denselben Schwarm
                bd = d; best = n;
            }
            return best;
        }
        /// <summary>Nächste Abgabestelle. who: nur, was diese Einheit auch erreicht, Schiffe also nur Häfen an ihrem Gewässer.</summary>
        internal Entity NearestDropOff(int player, int x, int y, Entity who = null)
        {
            Entity best = null; int bd = int.MaxValue, own = who != null && who.IsShip ? BasinAt(who.X >> 10, who.Y >> 10) : 0;
            foreach (var b in Buildings)
                if (b.Owner == player && b.Built && b.Def.IsDropOff && !b.Dead)
                {
                    if (who != null && (who.IsShip ? b.Kind != Kind.Harbor || !Laps(b.TX, b.TY, b.Size, own) : Nautical && b.Isle != IsleOf(who))) continue;
                    int d = DistTo(x, y, b); if (d < bd) { bd = d; best = b; }
                }
            return best;
        }
        void GoReturn(Entity e)
        {
            var d = NearestDropOff(e.Owner, e.X, e.Y, e);
            if (d == null) { e.Order = Order.Idle; return; }
            int f = e.Fails;
            SetOrder(e, Order.Return, d.Id, d.X, d.Y);
            e.Fails = f;
        }
        void StepReturn(Entity e)
        {
            var d = Get(e.Target);
            if (d == null || d.Dead) { GoReturn(e); return; }
            if (DistTo(e.X, e.Y, d) > TouchRange)
            {
                if (Approach(e, d) && ++e.Fails > 3) e.Order = Order.Idle;
                return;
            }
            Store(e);
            if (e.LastNode == 0 || e.Plan != null && e.Stage != null && e.Stage.Type == Cmd.Assist && Onward(e)) { e.Order = Order.Idle; e.Target = 0; return; }
            var n = Get(e.LastNode);
            if (n != null && !n.Dead) { int f = e.Fails; StartGather(e, n); e.Fails = f; } else { e.Target = 0; NextNode(e); }
        }
        void StepBuild(Entity e)
        {
            var b = Get(e.Target);
            if (b == null || b.Dead) { NextSite(e); return; }
            bool near = b.Def.Tilled && !e.IsShip ? FMath.Dist(e.X, e.Y, b.X, b.Y) < 1100 : DistTo(e.X, e.Y, b) <= TouchRange;
            if (!near) { if (Approach(e, b) && !e.PathComplete && ++e.Fails > 60) e.Order = Order.Idle; return; }
            if (b.Built)
            {
                if (b.Hp >= b.MaxHp) { AfterBuild(e, b); return; }
                e.Working = true;
                e.WorkAcc++;
                if (e.WorkAcc >= 40) { e.WorkAcc = 0; if (Players[e.Owner].Stock[1] < 1) return; Players[e.Owner].Stock[1]--; }
                b.Hp = Math.Min(b.MaxHp, b.Hp + 1);
                return;
            }
            e.Working = true;
            int before = b.Progress;
            b.Progress = Math.Min(b.Def.BuildTicks, b.Progress + 1);
            int part = b.MaxHp * 9 / 10;
            b.Hp = Math.Min(b.MaxHp, b.Hp + (int)((long)part * b.Progress / b.Def.BuildTicks - (long)part * before / b.Def.BuildTicks));
            if ((Tick + e.Id) % 16 == 0) Raise(Ev.Chop, e.X, e.Y, e.Owner, b.Kind);
            if (b.Progress >= b.Def.BuildTicks)
            {
                b.Built = true; SetBlock(b); if (Rules > 8 && Keeps(b.Kind)) Hang(b); if (b.Kind == Kind.Moat) Evict(); if (b.Kind == Kind.Wonder) Crown(b);
                Raise(Ev.Built, b.X, b.Y, b.Owner, b.Kind);
                AfterBuild(e, b);
            }
        }
        void AfterBuild(Entity e, Entity b)
        {
            // Wer ein Feld oder eine Werkstatt baut, fängt dort gleich an
            var w = WorkerOf(b); if (Pending(e)) { if (w == null && Backed(e) && Employ(e, b)) e.Plan = null; else Onward(e); return; }
            if (w != null && w != e || !Employ(e, b)) NextSite(e, b);
        }
        void NextSite(Entity e, Entity done = null)
        {
            if (Onward(e)) return; Entity best = null; int bd = 9 * One;
            foreach (var b in Buildings)
                if (b.Owner == e.Owner && !b.Built && !b.Dead && b.Kind == Kind.Weir == e.IsShip && (e.IsShip || !Nautical || b.Isle == IsleOf(e))) { int d = DistTo(e.X, e.Y, b); if (d < bd) { bd = d; best = b; } }
            if (best != null) { SetOrder(e, Order.Build, best.Id, best.X, best.Y); return; }
            e.Order = Order.Idle; e.Target = 0;
            // Nach Lagerhaus oder Halle gleich das nächste Vorkommen bearbeiten
            if (done != null && done.Def.IsDropOff)
            {
                Entity n = null; int nd = int.MaxValue, from = RegionAt(e.X >> 10, e.Y >> 10);
                foreach (var o in Nodes) { int d = FMath.Dist(o.X, o.Y, done.X, done.Y); if (d < 8 * One && d < nd && (done.Kind == Kind.Harbor || !o.Kind.Fishy()) && Reachable(o, from)) { nd = d; n = o; } }
                if (n != null) StartGather(e, n);
            }
        }

        // ------------------------------------------------------------ Gebäude
        void StepBuilding(Entity b)
        {
            if (!b.Built) return;
            if (b.Kind == Kind.Trap) { StepTrap(b); return; }
            if (b.Kind == Kind.Pitch) { StepPitch(b); return; }
            if (b.Kind == Kind.Tunnel) { StepTunnel(b); return; }
            if (b.Kind == Kind.Harbor && (Tick + b.Id) % 10 == 0) Mend(b); if (Rules > 8) { if (Keeps(b.Kind) && (Tick + b.Id) % 20 == 0) Hang(b); if (b.Kind == Kind.Workshop && Tick % PatchTicks == 0) Service(b); }
            if (b.Crew != null && b.Crew.Count > 0) StepGarrison(b);
            if (b.Def.Attack > 0 && Tick >= b.NextAttack && (Tick + b.Id) % 4 == 0)
            {
                var t = NearestEnemyUnit(b.X, b.Y, b.Owner, RangeOf(b), 0, b.Kind == Kind.Cauldron ? 0 : -1);
                if (t != null) { b.NextAttack = Tick + b.Def.Cooldown; Strike(b, t, DistTo(b.X, b.Y, t)); }
            }
            if (b.Queue == null || b.Queue.Count == 0) return;
            var q = b.Queue[0]; var p = Players[b.Owner];
            if (q.Tech != Tech.None)
            {
                if (--q.Left > 0) return;
                b.Queue.RemoveAt(0);
                p.Techs[(int)q.Tech] = true;
                if (q.Tech == Tech.Era2) p.Era = 2;
                if (q.Tech == Tech.Era3) p.Era = 3;
                if (q.Tech == Tech.Era4) p.Era = 4;
                void Adapt(Entity o) { if (o.Owner != p.Id || o.Dead) return; int old = o.MaxHp, now = MaxHpOf(p.Id, o.Def); if (now != old) { o.MaxHp = now; o.Hp += (now - old) * o.Hp / old; } if (o.Crew != null) foreach (var c in o.Crew) Adapt(c); }
                foreach (var l in new[] { Buildings, Units }) foreach (var o in l) Adapt(o);
                Raise(Ev.Researched, b.X, b.Y, p.Id, b.Kind, Defs.Get(q.Tech).Name + " abgeschlossen.");
                return;
            }
            // Drill und Stimmung bestimmen das Tempo; der letzte Tick wartet auf Wohnraum
            if (q.Left > 1) { b.WorkAcc += Vigor(p.Id) * (b.Kind == Kind.Hall || b.Kind == Kind.Harbor ? 100 : (p.Has(Tech.Drill) ? p.Has(Tech.Levy) ? 160 : 125 : 100) + (p.Faction == Faction.Osmanen && b.Kind != Kind.Market && b.Kind != Kind.Abbey ? 15 : 0)) / 100; while (b.WorkAcc >= 100) { b.WorkAcc -= 100; if (q.Left > 1) q.Left--; } return; }
            var d = Defs.Get(q.Kind);
            if (p.Pop + d.Pop > p.PopCap) return;     // wartet auf Wohnraum
            Doorstep(b, out int rx, out int ry); if (b.HasRally) { rx = b.RallyX; ry = b.RallyY; } int fx, fy;
            if (d.IsShip) { if (!Mooring(b.TX, b.TY, b.Size, rx, ry, BasinOf(b), out fx, out fy)) return; }
            else if (!FindFree(b.TX, b.TY, b.Size, rx, ry, p.Team, out fx, out fy, WayOut(b)) && !FindFree(b.TX, b.TY, b.Size, rx, ry, p.Team, out fx, out fy)) return;
            b.Queue.RemoveAt(0);
            p.Pop += d.Pop;
            var u = AddUnit(q.Kind, p.Id, fx * One + 512, fy * One + 512); if (u.IsShip) u.Course = b.Facing == 0 ? 0 : b.Facing == 1 ? 512 : b.Facing == 2 ? 256 : 768;
            Raise(Ev.Trained, u.X, u.Y, p.Id, u.Kind); Muster(b, u);
            // Läutet die Sturmglocke, bleibt ein neuer Siedler gleich in Deckung und geht erst nach der Entwarnung zum Sammelpunkt
            if (p.Alarm && u.Kind == Kind.Settler && u.Order != Order.Board) { Recall(u); Shelter(new List<Entity> { u }); }
        }
        /// <summary>Schickt jemanden, der gerade ausgebildet wurde, zum Sammelpunkt.</summary>
        void Muster(Entity b, Entity u)
        {
            if (u.Kind == Kind.TradeCart) { var m = b.HasRally ? Get(b.RallyTarget) : null; Dispatch(new List<Entity> { u }, Trades(m) && m != b ? m : null); if (u.Order == Order.Haul) return; }
            if (!b.HasRally) return;
            var rt = Get(b.RallyTarget); if (rt != null && Manned(rt.Kind) && (Boards(u, rt) || Awaits(u, rt))) { Garrison(new List<Entity> { u }, rt); if (u.Order == Order.Board) return; }
            if (u.IsShip) { if (u.Kind == Kind.FishingBoat && rt != null && (rt.Kind.Fishy() || Employ(u, rt))) { if (rt.Kind.Fishy()) StartGather(u, rt); } else Voyage(new List<Entity> { u }, b.RallyX, b.RallyY, true); return; }
            if (u.Kind == Kind.Settler && rt != null && (rt.Owner < 0 && rt.Yields != Res.None || Employ(u, rt))) { if (rt.Owner < 0) StartGather(u, rt); }
            else SetOrder(u, u.IsMilitary ? Order.AttackMove : Order.Move, 0, b.RallyX, b.RallyY);
        }
    }
}
