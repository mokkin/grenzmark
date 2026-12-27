using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Der Computer als Mitverteidiger im Überfallmodus: Schützen auf die Mauer der bedrohten Seite, der Rest hinter das Tor, Siedler herein, wenn Feinde nahen,
    /// der Burgherr in die Feste; ist der Angriff abgewehrt, schließt er die Breschen und wirtschaftet weiter.
    /// </summary>
    sealed partial class Ai
    {
        bool Raid => w.Setup.Raid;
        /// <summary>Kampfwert der Angreifer je Himmelsrichtung, auch der angekündigten; wer draußen im Feld steht und wer schon im Hof ist.</summary>
        readonly int[] press = new int[4]; readonly List<Entity> raiders = new List<Entity>(), intruders = new List<Entity>();
        /// <summary>Haufen, gegen den gerade ein Ausfall läuft.</summary>
        int sally;
        static readonly int[] OutX = { 0, 1, 0, -1 }, OutY = { -1, 0, 1, 0 };

        bool Within(int x, int y) => x > w.KeepX - w.KeepR && x < w.KeepX + w.KeepR - 1 && y > w.KeepY - w.KeepR && y < w.KeepY + w.KeepR - 1;
        bool Within(Entity e) => Within(e.X >> 10, e.Y >> 10);
        /// <summary>Himmelsrichtung eines Feldes von der Burgmitte aus.</summary>
        int SideOf(int x, int y) { int dx = 2 * (x - w.KeepX) + 1, dy = 2 * (y - w.KeepY) + 1; return Math.Abs(dx) > Math.Abs(dy) ? dx > 0 ? 1 : 3 : dy < 0 ? 0 : 2; }
        /// <summary>Punkt auf der Achse durch das Tor dieser Seite, so viele Felder hinter der Mauer.</summary>
        (int X, int Y) Behind(int side, int depth) => ((w.KeepX + OutX[side] * (w.KeepR - depth)) * One, (w.KeepY + OutY[side] * (w.KeepR - depth)) * One);
        /// <summary>Die beiden Seiten, an die das eigene Viertel grenzt.</summary>
        int HomeX => P.StartX < w.KeepX ? 3 : 1; int HomeY => P.StartY < w.KeepY ? 0 : 2;

        void Defend()
        {
            if (!planned) Inherit(); Alert(); Flock(); Economy(); Govern(); Save(); if (P.Era > 1 && !danger && w.Tick / S.Interval % 4 == 0) Study(First(Kind.Hall)); Construct(); Mend(); Recruit(P.Era == 1 && S.Learns && workers.Count >= 14 && army.Count >= 10, false);
            Shield(); ManWalls(); Devotion(); Aid(); Scout();
        }

        /// <summary>Übernimmt die fertige Ringmauer in den eigenen Plan; auf ihr, dahinter und auf den Straßen zu den Toren wird nicht gebaut.</summary>
        void Inherit()
        {
            planned = true; int n = w.Size, c = w.KeepX, lo = c - w.KeepR, hi = c + w.KeepR - 1;
            for (int y = lo - 4; y <= hi + 4; y++) for (int x = lo - 4; x <= hi + 4; x++)
                {
                    int off = Math.Max(Math.Max(lo - x, x - hi), Math.Max(lo - y, y - hi)), ax = Math.Abs(2 * (x - c) + 1), ay = Math.Abs(2 * (y - c) + 1);
                    if (off == 0 || off == -1 || ax <= 3 || ay <= 3 || Math.Max(ax, ay) <= 7) reserved.Add(y * n + x);
                }
        }

        /// <summary>Verschafft sich einen Überblick: Wer kommt woher, wer ist schon drinnen?</summary>
        void Alert()
        {
            Array.Clear(press, 0, 4); raiders.Clear(); intruders.Clear();
            foreach (var b in w.Bands) foreach (var u in b.Men) { press[b.Side] += World.Worth(u.Kind); if (u.Inside != 0) continue; raiders.Add(u); if (Within(u) || u.Up) intruders.Add(u); }
            if (w.Threats.Count > 0 && w.WaveAt > 0 && w.WaveAt - w.Tick < World.Notice * 20) foreach (var t in w.Threats) press[t.Side] += w.Bands.Count > 0 ? t.Worth / 3 : t.Worth;
            danger = intruders.Count > 0; if (danger) alarm = w.Tick; foes = 0; foreach (int v in press) foes += v / 60; Lean();
        }
        /// <summary>Ist dort in nächster Zeit mit Feinden zu rechnen? Wer auf der Seite des Angriffs steht, bekommt sie eher zu Gesicht.</summary>
        bool Perilous(int x, int y)
        {
            if (raiders.Count == 0) return false; int side = SideOf(x, y), px = x * One + 512, py = y * One + 512; foreach (var r in raiders) if (FMath.Dist(r.X, r.Y, px, py) < (press[side] > 0 && !Within(x, y) ? 24 : 13) * One) return true; return false;
        }

        /// <summary>Siedler draußen laufen hinter die Mauer, sobald ein Haufen näher kommt; ist der Feind im Hof, suchen sie Schutz in der Halle.</summary>
        void Flock()
        {
            var hall = First(Kind.Hall); if (hall == null) return;
            foreach (var u in workers)
            {
                if (u.Order == Order.Board || Hiding(u)) continue; bool home = Within(u);
                if (!home) { if (!Perilous(u.X >> 10, u.Y >> 10)) continue; hiding[u.Id] = w.Tick + 160; Do(Cmd.Move, u, 0, hall.X + (hall.X < w.KeepX * One ? 3 : -3) * One, hall.Y - 3 * One + u.Id % 7 * One); continue; }
                Entity near = null; foreach (var r in intruders) if (!r.Up && (r.Def.Tags & Tag.Siege) == 0 && FMath.Dist(u.X, u.Y, r.X, r.Y) < 7 * One) { near = r; break; } if (near == null) continue;
                hiding[u.Id] = w.Tick + 120; if (hall.Crew != null) Do(Cmd.Board, u, hall.Id); else Do(Cmd.Move, u, 0, hall.X, hall.Y);
            }
            // Ist die Luft rein, geht es zurück an die Arbeit
            if (danger || w.Tick - alarm < 100) return;
            foreach (var b in w.Buildings) if (b.Crew != null && World.Manned(b.Kind) && w.TeamOf(b.Owner) == P.Team) { var c = b.Crew.Find(o => o.Owner == P.Id && o.Kind == Kind.Settler); if (c != null) Do(Cmd.Unload, b, c.Id); }
        }

        /// <summary>
        /// Platz für ein Haus in der Burg, so nah wie möglich an der gewünschten Stelle; Felder, Lager und notfalls Hütten kommen auch vor die Mauer, wo gerade kein Feind steht.
        /// </summary>
        bool Lodge(Kind k, int cx, int cy, int minR, int maxR)
        {
            var d = Defs.Get(k); int s = d.Size, home = w.RegionAt(P.StartX, P.StartY); bool open = d.Tilled || d.IsDropOff && k != Kind.Hall || k == Kind.Hut;
            for (int pass = 0; pass < (open ? 2 : 1); pass++) for (int r = pass == 0 ? minR : 1; r < 34 && r <= Math.Max(maxR, pass == 0 && !d.IsDropOff ? 34 : 0); r++)
                    for (int y = cy - r; y <= cy + r; y++) for (int x = cx - r; x <= cx + r; x++)
                        {
                            if (Math.Abs(x - cx) != r && Math.Abs(y - cy) != r || !w.InMap(x, y) || !w.InMap(x + s, y + s)) continue; bool inner = Within(x, y) && Within(x + s - 1, y + s - 1); if (inner != (pass == 0)) continue;
                            if (!w.CanPlace(P.Id, k, x, y) || !w.Borders(x, y, s, home) || !Clearance(x, y, s) || !d.Tilled && Severs(x, y, s) || !inner && Perilous(x, y)) continue;
                            var u = Builder(x * One, y * One); if (u == null) return false; Do(Cmd.Build, u, Front(x, y, s), x, y, (byte)k); return true;
                        }
            return false;
        }
        /// <summary>Ein Wachturm hinter der Mauer, ein Stück neben einem der beiden eigenen Tore.</summary>
        bool Turret()
        {
            if (!w.CanPay(P.Id, w.CostOf(P.Id, Kind.Tower))) return false; int home = w.RegionAt(P.StartX, P.StartY);
            foreach (int side in new[] { HomeX, HomeY }) foreach (int off in new[] { 6, 10 })
                {
                    var (gx, gy) = Behind(side, 3); int at = side % 2 == 0 ? P.StartX < w.KeepX ? -off - 1 : off : P.StartY < w.KeepY ? -off - 1 : off, x = (gx >> 10) + (side % 2 == 0 ? at : side == 1 ? -1 : 0), y = (gy >> 10) + (side % 2 == 1 ? at : side == 2 ? -1 : 0);
                    for (int slip = 0; slip < 3; slip++) { int a = x + (side % 2 == 0 ? slip : 0), b = y + (side % 2 == 1 ? slip : 0); if (!w.CanPlace(P.Id, Kind.Tower, a, b) || OnRing(a, b) || !w.Borders(a, b, 1, home) || Severs(a, b, 1)) continue; var u = Builder(a * One, b * One); if (u == null) return false; Do(Cmd.Build, u, 0, a, b, (byte)Kind.Tower); return true; }
                }
            return false;
        }

        /// <summary>Schließt Breschen und bessert aus, was gelitten hat; wer als Computer am nächsten wohnt, kümmert sich.</summary>
        void Mend()
        {
            ringStone = 0; int sent = 0; foreach (var b in w.Breaches) ringStone += w.CostOf(P.Id, b.Kind)[2]; if (danger || workers.Count < 4) return;
            foreach (var u in workers) if (u.Order == Order.Build && w.Get(u.Target) is Entity site && (Ringwork(site.Kind) || site.Built)) sent++; int hands = Math.Min(2 + S.Sites, workers.Count / 3); if (sent >= hands) return;
            foreach (var b in w.Breaches)
            {
                if (sent >= hands || !Mine(b.X, b.Y) || Perilous(b.X, b.Y) || !w.CanPlace(P.Id, b.Kind, b.X, b.Y)) continue; var cost = w.CostOf(P.Id, b.Kind); if (!w.CanPay(P.Id, cost)) break; var u = Builder(b.X * One, b.Y * One); if (u == null) return;
                Do(Cmd.Build, u, b.Wish + 1, b.X, b.Y, (byte)b.Kind); sent++; return;
            }
            foreach (var b in w.Buildings)
            {
                if (sent >= hands) return; if (b.Dead || w.TeamOf(b.Owner) != P.Team || !(Ringwork(b.Kind) || b.Kind == Kind.Fortress || b.Owner == P.Id) || !Mine(b.TX, b.TY)) continue; bool rough = b.Built ? b.Hp * 100 < b.MaxHp * 88 : Ringwork(b.Kind) && w.Players[b.Owner].IsAi; if (!rough || P.Stock[1] < 20 || Perilous(b.TX, b.TY)) continue;
                int on = 0; foreach (var u in w.Units) if (u.Order == Order.Build && u.Target == b.Id) on++; if (on >= (b.Built && b.MaxHp > 1500 ? 2 : 1)) continue; var h = Builder(b.X, b.Y); if (h == null) return; Do(Cmd.Assist, h, b.Id); sent++;
            }
        }
        /// <summary>Wohnt kein anderer Computer näher an diesem Stück der Burg?</summary>
        bool Mine(int x, int y)
        {
            int D(Player p) => FMath.Dist(p.StartX, p.StartY, x, y) * 16 + p.Id; foreach (var p in w.Players) if (p != P && p.Active && p.IsAi && !p.Raider && !p.Defeated && D(p) < D(P)) return false; return true;
        }

        /// <summary>Verteilt so viele Leute auf die vier Seiten, wie dort Feinde zu erwarten sind; ist alles ruhig, stehen sie an den eigenen Toren.</summary>
        int[] Quota(int men)
        {
            var q = new int[4]; long all = 0; foreach (int v in press) all += v; if (all == 0) { q[HomeX] = men / 2; q[HomeY] = men - men / 2; return q; }
            int left = men, top = 0; for (int s = 0; s < 4; s++) { q[s] = (int)(men * (long)press[s] / all); left -= q[s]; if (press[s] > press[top]) top = s; } q[top] += left; return q;
        }
        /// <summary>Welche Seite bewacht er gerade? -1: keine.</summary>
        int Ward(Entity u) => u.Watch == Sim.Watch.Guard ? SideOf(u.WardX >> 10, u.WardY >> 10) : -1;
        /// <summary>Teilt eine Schar neu ein: Wer an einer ruhigen Seite steht oder dort überzählig ist, geht dorthin, wo jemand fehlt. to: neue Seite und die Leute dafür.</summary>
        void Assign(List<Entity> men, Action<int, List<Entity>, int> to)
        {
            var want = Quota(men.Count); var have = new int[4]; var free = new List<Entity>(); bool calm = press[0] + press[1] + press[2] + press[3] == 0;
            foreach (var u in men) { int s = Ward(u); if (s < 0) free.Add(u); else have[s]++; }
            // Nicht wegen eines einzelnen Mannes hin und her laufen
            foreach (var u in men) { int s = Ward(u); if (s < 0 || have[s] <= want[s] + (calm ? 3 : press[s] == 0 ? 0 : 2) || u.LastAttackTick > w.Tick - 60) continue; have[s]--; free.Add(u); }
            while (free.Count > 0)
            {
                int side = 0; for (int s = 1; s < 4; s++) if (want[s] - have[s] > want[side] - have[side]) side = s; int n = Math.Max(1, Math.Min(free.Count, want[side] - have[side])); var (gx, gy) = Behind(side, 2);
                free.Sort((a, b) => { int d = FMath.Dist(a.X, a.Y, gx, gy).CompareTo(FMath.Dist(b.X, b.Y, gx, gy)); return d != 0 ? d : a.Id.CompareTo(b.Id); }); to(side, free.GetRange(0, n), have[side]); free.RemoveRange(0, n); have[side] += n;
            }
        }
        void Post(List<Entity> men, int x, int y, int radius) { var ids = new int[men.Count]; for (int i = 0; i < ids.Length; i++) ids[i] = men[i].Id; w.Execute(new Command { Type = Cmd.Guard, Player = (byte)P.Id, Ids = ids, X = x, Y = y, Arg = (byte)radius }); }

        /// <summary>Schützen zu Fuß stehen auf dem Wehrgang rechts und links des Tors. Ist der Feind im Hof und keiner mehr davor, kommen sie herunter.</summary>
        void ManWalls()
        {
            var bows = army.FindAll(u => Shoots(u) && u.Inside == 0 && u.Climb == 0); if (bows.Count == 0) return;
            if (intruders.Count > 0) foreach (var u in bows) if (u.Order != Order.Attack && u.Order != Order.AttackMove && u.LastAttackTick < w.Tick - 80) { var foe = Closest(u, intruders); if (foe != null && !(foe.Up && !u.Up)) Do(Cmd.AttackMove, u, 0, foe.X, foe.Y); }
            if (danger) bows.RemoveAll(u => u.Order == Order.Attack || u.Order == Order.AttackMove);
            Assign(bows, (side, men, there) =>
            {
                // Neue stellen sich neben die, die schon dort sind, abwechselnd rechts und links vom Tor
                int c = w.KeepX, off = 2 + there / 2 + men.Count / 4; for (; off > 1; off--) { int a = there % 2 == 0 ? c + off : c - 1 - off, lo = c - w.KeepR, hi = c + w.KeepR - 1, x = side == 1 ? hi : side == 3 ? lo : a, y = side == 0 ? lo : side == 2 ? hi : a; if (off >= w.KeepR - 2 || At(x, y) is not Entity b || !b.Built || !b.Def.Deck) continue; Post(men, x * One + 512, y * One + 512, 9); return; }
                var (px, py) = Behind(side, 4); Post(men, px, py, 6);
            });
        }
        bool Shoots(Entity u) => u.Def.Pierce && !u.Def.Cleaves && (w.ClimbOf(u) & Climb.Stairs) != 0;
        static Entity Closest(Entity u, List<Entity> l) { Entity best = null; int bd = int.MaxValue; foreach (var o in l) { int d = FMath.Dist(u.X, u.Y, o.X, o.Y); if (d < bd) { bd = d; best = o; } } return best; }
        static int Power(Entity u) => World.Worth(u.Kind) * u.Hp / Math.Max(1, u.MaxHp);

        /// <summary>Nahkämpfer, Reiter, Geschütze und Heilkundige warten hinter dem bedrohten Tor, werfen Eindringlinge hinaus und machen einen Ausfall, wenn es sich lohnt.</summary>
        void Shield()
        {
            Escort(); var men = army.FindAll(u => !Shoots(u) && u.Inside == 0 && u.Climb == 0 && World.Watches(u)); if (men.Count == 0) return;
            if (danger) foreach (var u in men) if (u.Order != Order.Attack && u.Order != Order.AttackMove && u.Order != Order.Convert && u.Order != Order.Heal) { var foe = Closest(u, intruders); if (foe.Up && (w.ClimbOf(u) == Climb.None)) continue; Do(Cmd.AttackMove, u, 0, foe.X, foe.Y); }
            Warband goal = null; if (!danger) foreach (var b in w.Bands)
                {
                    if (b.Phase != Phase.Storm || goal != null && b.Id != sally) continue; int them = 0, us = 0, x = 0, y = 0, k = 0; foreach (var u in b.Men) { if (u.Inside != 0) { them += Power(u); continue; } x += (u.X - w.KeepX * One) / 16; y += (u.Y - w.KeepY * One) / 16; k++; them += (u.Def.Tags & Tag.Siege) != 0 && u.Kind != Kind.Sapper ? Power(u) / 5 : Power(u); }
                    if (k == 0) continue; int cx = w.KeepX * One + x / k * 16, cy = w.KeepY * One + y / k * 16; foreach (var u in men) if (u.Kind != Kind.Healer && FMath.Dist(u.X, u.Y, cx, cy) < 20 * One) us += Power(u);
                    if (us * 10 > them * (b.Id == sally ? 9 : b.Id == dare ? 11 : 17)) { goal = b; sx = cx; sy = cy; }
                }
            sally = goal == null ? 0 : goal.Id;
            if (goal != null) { foreach (var u in men) if (u.Order != Order.Attack && FMath.Dist(u.X, u.Y, sx, sy) < 24 * One && !(u.Order == Order.AttackMove && FMath.Dist(u.DestX, u.DestY, sx, sy) < 5 * One) && !(FMath.Dist(u.X, u.Y, sx, sy) < 3 * One)) Do(Cmd.AttackMove, u, 0, sx, sy); men.RemoveAll(u => u.Watch == Sim.Watch.None); }
            else if (danger) men.RemoveAll(u => u.Order == Order.Attack || u.Order == Order.AttackMove || u.Order == Order.Convert || u.Order == Order.Heal);
            Assign(men, (side, group, there) => { var (x, y) = Behind(side, 6); Post(group, x, y, 8); });
        }
        int sx, sy;
        /// <summary>Führt kein Mensch den Burgherrn, bringt der Computer ihn vor jedem Angriff in die Feste und lässt ihn danach wieder heraus.</summary>
        void Escort()
        {
            var lord = w.Lord; if (lord == null || lord.Dead || lord.Owner != P.Id) return; foreach (var p in w.Players) if (p.Active && !p.IsAi && !p.Defeated) return;
            bool storm = raiders.Count > 0 || press[0] + press[1] + press[2] + press[3] > 0; if (!storm) { if (lord.Inside != 0 && w.Get(lord.Inside) is Entity keep && w.Tick - alarm > 200) Do(Cmd.Unload, keep, lord.Id); return; }
            if (lord.Inside != 0 || lord.Order == Order.Board) return; Entity best = null; int bd = int.MaxValue; foreach (var b in w.Buildings) if (b.Kind == Kind.Fortress && w.Boards(lord, b) && World.Room(b) > 0) { int d = FMath.Dist(b.X, b.Y, lord.X, lord.Y); if (d < bd) { bd = d; best = b; } } if (best != null) Do(Cmd.Board, lord, best.Id);
        }
    }
}
