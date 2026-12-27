using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Aufstellung einer Truppe: ungeordnet, Linie, Karree, Keil, lockere Linie.</summary>
    public enum Ranks : byte { None, Line, Box, Wedge, Loose }

    /// <summary>Eine Truppe, die in Formation marschiert. Der Anker zieht im Tempo des Langsamsten den Weg entlang, jeder hält seinen Platz dazu.</summary>
    public sealed class Squad
    {
        public readonly List<Entity> Men = new List<Entity>();
        public Ranks Form; public int Team;
        /// <summary>Anker: Mitte der Truppe und Blickrichtung (0 = +x, 256 = +y).</summary>
        public int X, Y, Face;
        public int GoalX, GoalY, GoalFace; public bool Attack;
        /// <summary>Free: Die Truppe schaut am Ziel dorthin, wohin sie marschiert ist. Storm: Zum eigentlichen Ziel (AimX, AimY) führt kein Weg; hier endet die Formation, und jeder bricht sich den Rest selbst frei.</summary>
        internal bool Free, Storm; internal int AimX, AimY;
        internal List<int> Path; internal int PathPos, Held, Strength, Wide, Lead; internal bool Bulky;
        /// <summary>Schneller zieht die Truppe nicht, auch wenn sie könnte: Sie bleibt hinter ihrem Gerät.</summary>
        internal int Drag = int.MaxValue;
        internal readonly List<(int X, int Y)> Trail = new List<(int, int)>();
    }

    /// <summary>Formationen: Wer mit welcher Waffe wo steht, der gemeinsame Marsch und die Aufstellung am Ziel.</summary>
    public sealed partial class World
    {
        public readonly List<Squad> Squads = new List<Squad>();
        /// <summary>Kann diese Einheit in Reih und Glied marschieren?</summary>
        public static bool Ranked(Entity e) => e.IsMilitary && !e.IsShip && e.Kind != Kind.SiegeTower;
        /// <summary>Ab dieser Entfernung vom Platz gilt jemand als Nachzügler; so lange wartet die Truppe höchstens auf ihn.</summary>
        const int Behind = 5 * One / 2, Patience = 200;
        /// <summary>Wer weiter weg steht, geht allein zum Ziel, statt erst zur Truppe zu stoßen; kürzere Wege geht jeder für sich.</summary>
        const int Astray = 14 * One, Near = 5 * One;

        // ------------------------------------------------------------ Aufstellung
        /// <summary>Reihenfolge von vorn nach hinten: Fußvolk, Reiter, Schützen, berittene Schützen, Heilkundige, Geschütze.</summary>
        static int Rank(Entity e) => (e.Def.Tags & Tag.Siege) != 0 && e.Kind != Kind.Sapper ? 5 : e.Kind == Kind.Healer ? 4 : (e.Def.Tags & Tag.Mounted) != 0 ? e.Def.Pierce ? 3 : 1 : e.Def.Pierce ? 2 : 0;
        static int Breadth(int rank) => rank == 5 ? 1800 : rank == 1 || rank == 3 ? 1080 : 800;
        static int Depth(int rank) => rank == 5 ? 2000 : rank == 1 || rank == 3 ? 1500 : 920;
        static int RootUp(int n) { int r = FMath.Sqrt(n); return r * r < n ? r + 1 : r; }

        /// <summary>
        /// Weist jedem einen Platz zu, gemessen von der Mitte der Truppe nach rechts und nach vorn. Wer schon vorn oder links steht, bleibt es möglichst auch,
        /// damit sich beim Antreten niemand über den Weg läuft.
        /// </summary>
        static (int Right, int Ahead)[] Arrange(Ranks form, List<Entity> men, int face)
        {
            int n = men.Count, fx = FMath.Cos(face), fy = FMath.Sin(face); var slots = new (int Right, int Ahead)[n]; if (n < 2) return slots; long cx = 0, cy = 0; foreach (var e in men) { cx += e.X; cy += e.Y; } cx /= n; cy /= n;
            var side = new int[n]; var fore = new int[n]; for (int i = 0; i < n; i++) { long dx = men[i].X - cx, dy = men[i].Y - cy; side[i] = (int)((dx * fy - dy * fx) >> 10); fore[i] = (int)((dx * fx + dy * fy) >> 10); }
            var by = new List<int>[6]; for (int r = 0; r < 6; r++) by[r] = new List<int>(); for (int i = 0; i < n; i++) by[Rank(men[i])].Add(i);
            if (form == Ranks.Box || form == Ranks.Wedge)
            {
                // Zellen der Reihe nach: im Karree von außen nach innen, im Keil von der Spitze nach hinten
                int across = 0, deep = 0; for (int r = 0; r < 6; r++) if (by[r].Count > 0) { across = Math.Max(across, r == 5 ? 1500 : Breadth(r)); deep = Math.Max(deep, r == 5 ? 1500 : form == Ranks.Box ? Breadth(r) + 60 : Depth(r)); }
                var cells = new List<(int Key, int Right, int Ahead)>();
                if (form == Ranks.Box)
                {
                    int cols = RootUp(n), rows = (n + cols - 1) / cols, left = n;
                    for (int y = 0; y < rows; y++) { int w = Math.Min(cols, left); left -= w; for (int x = 0; x < w; x++) { int ring = Math.Min(Math.Min(x, w - 1 - x), Math.Min(y, rows - 1 - y)); cells.Add((ring * 1000000 + y * 1000 + Math.Abs(2 * x - w + 1), (2 * x - w + 1) * across / 2, -y * deep)); } }
                }
                else for (int y = 0, left = n; left > 0; y++) { int w = Math.Min(y + 1, left); left -= w; for (int x = 0; x < w; x++) cells.Add((y * 1000 + Math.Abs(2 * x - w + 1), (2 * x - w + 1) * across / 2, -y * deep * 3 / 4)); }
                cells.Sort((a, b) => { int d = a.Key.CompareTo(b.Key); return d != 0 ? d : a.Right.CompareTo(b.Right); });
                int mid = (cells[0].Ahead + Low(cells)) / 2, at = 0;
                foreach (int r in form == Ranks.Box ? new[] { 0, 1, 2, 3, 4, 5 } : new[] { 1, 0, 3, 2, 4, 5 })
                {
                    // Jede Waffengattung füllt ihre Zellen: zu jeder Zelle der Nächste
                    var free = by[r]; int end = at + free.Count; for (; at < end; at++) { var c = cells[at]; int best = 0; long bd = long.MaxValue; for (int k = 0; k < free.Count; k++) { long a = side[free[k]] - c.Right, b = fore[free[k]] - (c.Ahead - mid), d = a * a + b * b; if (d < bd) { bd = d; best = k; } } slots[free[best]] = (c.Right, c.Ahead); free.RemoveAt(best); }
                }
            }
            else
            {
                bool loose = form == Ranks.Loose; int foot = by[0].Count + by[2].Count, horse = by[1].Count + by[3].Count, front = 0, half = 0, row = 0;
                void Block(List<int> who, int rank, int cols, int centre, ref int ahead)
                {
                    if (who.Count == 0) return; int w = Breadth(rank) * (loose ? 2 : 1), d = Depth(rank) * (loose ? 17 : 10) / 10; who.Sort((a, b) => { int c = fore[b].CompareTo(fore[a]); return c != 0 ? c : men[a].Id.CompareTo(men[b].Id); });
                    for (int i = 0; i < who.Count; i += cols)
                    {
                        var line = who.GetRange(i, Math.Min(cols, who.Count - i)); line.Sort((a, b) => { int c = side[a].CompareTo(side[b]); return c != 0 ? c : men[a].Id.CompareTo(men[b].Id); });
                        for (int x = 0; x < line.Count; x++) slots[line[x]] = (centre + (2 * x - line.Count + 1) * w / 2 + (loose && row % 2 == 1 && line.Count == cols ? w / 2 : 0), ahead - d / 2); half = Math.Max(half, Math.Abs(centre) + line.Count * w / 2); ahead -= d; row++;
                    }
                }
                int Columns(int count) => Math.Min(20, Math.Max(Math.Min(count, 5), RootUp(count * (loose ? 3 : 4))));
                int back = front; if (foot == 0) { Block(by[1], 1, Columns(horse), 0, ref back); Block(by[3], 3, Columns(horse), 0, ref back); }
                else { Block(by[0], 0, Columns(foot), 0, ref back); Block(by[2], 2, Columns(foot), 0, ref back); }
                if (foot > 0 && horse > 0)
                {
                    // Reiter auf beide Flügel, berittene Schützen hinter ihnen
                    var all = new List<int>(by[1]); all.AddRange(by[3]); all.Sort((a, b) => { int c = side[a].CompareTo(side[b]); return c != 0 ? c : men[a].Id.CompareTo(men[b].Id); }); int core = half, w = Breadth(1) * (loose ? 2 : 1);
                    for (int s = 0; s < 2; s++)
                    {
                        var wing = s == 0 ? all.GetRange(0, all.Count / 2) : all.GetRange(all.Count / 2, all.Count - all.Count / 2); if (wing.Count == 0) continue; int cols = wing.Count < 4 ? wing.Count : Math.Min(6, (wing.Count + 1) / 2), centre = (core + cols * w / 2 + 200) * (s == 0 ? -1 : 1), a = front; row = 0;
                        Block(wing.FindAll(i => Rank(men[i]) == 1), 1, cols, centre, ref a); Block(wing.FindAll(i => Rank(men[i]) == 3), 3, cols, centre, ref a); back = Math.Min(back, a);
                    }
                }
                Block(by[4], 4, Math.Max(3, Columns(foot + horse)), 0, ref back); Block(by[5], 5, Math.Max(3, Columns(foot + horse) / 2), 0, ref back);
            }
            // Die Mitte der Tiefe ist die Mitte der Truppe
            int hi = int.MinValue, lo = int.MaxValue; foreach (var s in slots) { hi = Math.Max(hi, s.Ahead); lo = Math.Min(lo, s.Ahead); } for (int i = 0; i < n; i++) slots[i].Ahead -= (hi + lo) / 2; return slots;
            static int Low(List<(int Key, int Right, int Ahead)> cells) { int l = 0; foreach (var c in cells) l = Math.Min(l, c.Ahead); return l; }
        }

        /// <summary>Wo jeder am Ziel steht, wenn die Truppe dort antritt. Was im Wald, im Wasser oder hinter einer Mauer läge, rückt auf den nächsten freien Platz. Ändert nichts, auch für die Vorschau.</summary>
        public List<(Entity Who, int X, int Y)> Lineup(List<Entity> men, Ranks form, int gx, int gy, int face, (int Right, int Ahead)[] slots = null)
        {
            const int R = 20, W = 2 * R + 1; slots ??= Arrange(form, men, face); var all = new List<(Entity, int, int)>(); if (men.Count == 0) return all; int team = TeamOf(men[0].Owner), tx = gx >> 10, ty = gy >> 10, fx = FMath.Cos(face), fy = FMath.Sin(face);
            // Von der Mitte aus auf kurzem Weg erreichbar
            var steps = new int[W * W]; var q = new List<int> { R * W + R }; steps[R * W + R] = 1;
            for (int i = 0; i < q.Count; i++)
            {
                int a = q[i] % W, b = q[i] / W, x = tx + a - R, y = ty + b - R;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    { int c = a + dx, d = b + dy; if (dx == 0 && dy == 0 || c < 0 || d < 0 || c >= W || d >= W || steps[d * W + c] != 0 || !Paths.Passable(x + dx, y + dy, team) || dx != 0 && dy != 0 && (!Paths.Passable(x + dx, y, team) || !Paths.Passable(x, y + dy, team))) continue; steps[d * W + c] = steps[b * W + a] + 1; q.Add(d * W + c); }
            }
            bool Open(int x, int y) { int a = x - tx + R, b = y - ty + R; return a >= 0 && b >= 0 && a < W && b < W && steps[b * W + a] > 0 && steps[b * W + a] <= Math.Max(Math.Abs(a - R), Math.Abs(b - R)) + 4; }
            bool Fits(Entity e, int x, int y) { if (!Open(x >> 10, y >> 10)) return false; int h = Engine(e) ? Bulk : 200; return Paths.Passable((x - h) >> 10, (y - h) >> 10, team) && Paths.Passable((x + h) >> 10, (y - h) >> 10, team) && Paths.Passable((x - h) >> 10, (y + h) >> 10, team) && Paths.Passable((x + h) >> 10, (y + h) >> 10, team); }
            var homeless = new List<int>();
            for (int i = 0; i < men.Count; i++) { var (x, y) = Post(gx, gy, fx, fy, slots[i].Right, slots[i].Ahead); all.Add((men[i], x, y)); if (!Fits(men[i], x, y)) homeless.Add(i); }
            var unset = new HashSet<int>(homeless);
            foreach (int i in homeless)
            {
                var (who, wx, wy) = all[i]; long best = long.MaxValue; int bx = gx, by = gy;
                foreach (int s in q)
                {
                    int x = (tx + s % W - R) * One + 512, y = (ty + s / W - R) * One + 512; long dx = x - wx, dy = y - wy, d = dx * dx + dy * dy; if (d >= best || !Fits(who, x, y)) continue; bool clear = true;
                    for (int k = 0; clear && k < all.Count; k++) if (!unset.Contains(k)) { long ex = all[k].Item2 - x, ey = all[k].Item3 - y; clear = ex * ex + ey * ey >= 640 * 640; } if (clear) { best = d; bx = x; by = y; }
                }
                all[i] = (who, bx, by); if (best != long.MaxValue) unset.Remove(i);
            }
            return all;
        }
        /// <summary>Wie Lineup, sucht aber erst den besten Fleck: Ragte die Aufstellung in Wald, Wasser oder Mauern, tritt sie bis zu drei Felder zurück oder zur Seite, bis möglichst alle Platz haben.</summary>
        List<(Entity Who, int X, int Y)> Settle(List<Entity> men, Ranks form, ref int x, ref int y, int face)
        {
            var slots = Arrange(form, men, face); int team = TeamOf(men[0].Owner), fx = FMath.Cos(face), fy = FMath.Sin(face), gx = x, gy = y, best = int.MaxValue;
            for (int back = 0; back <= 6 && best > 0; back++) for (int k = 0; k < 13 && best > 0; k++)
            {
                int side = k % 2 == 0 ? k / 2 : -(k + 1) / 2, cost = 2 * (back + Math.Abs(side)); if (cost >= best) continue; var (cx, cy) = Post(gx, gy, fx, fy, side * 512, -back * 512); if (cost > 0 && !(Paths.Passable(cx >> 10, cy >> 10, team) && Paths.Line(gx, gy, cx, cy, team))) continue;
                for (int i = 0; i < slots.Length && cost < best; i++) { var (px, py) = Post(cx, cy, fx, fy, slots[i].Right, slots[i].Ahead); if (!Paths.Passable(px >> 10, py >> 10, team) || !Paths.Line(cx, cy, px, py, team)) cost += 5; } if (cost < best) { best = cost; x = cx; y = cy; }
            }
            return Lineup(men, form, x, y, face, slots);
        }
        static (int, int) Post(int x, int y, int fx, int fy, int right, int ahead) => (x + (int)(((long)ahead * fx + (long)right * fy) >> 10), y + (int)(((long)ahead * fy - (long)right * fx) >> 10));

        // ------------------------------------------------------------ Antreten und Marsch
        /// <summary>Formation, die für diese Gruppe gilt: die häufigste unter ihren Kriegern.</summary>
        public static Ranks FormOf(List<Entity> group)
        {
            var n = new int[5]; foreach (var e in group) if (Ranked(e)) n[(int)e.Ranks]++; n[0] = 0; int best = 0; for (int i = 1; i < 5; i++) if (n[i] > n[best]) best = i; return (Ranks)best;
        }
        /// <summary>Wer aus dieser Gruppe in Formation zieht, wenn überhaupt.</summary>
        static List<Entity> Rankers(List<Entity> group, out Ranks form) { form = FormOf(group); return form == Ranks.None ? new List<Entity>() : group.FindAll(e => Ranked(e) && !e.Up && e.Climb == 0); }
        /// <summary>Liegt das Ziel im Wald oder in einem Haus, tritt die Truppe auf dem nächsten freien Feld an.</summary>
        bool Footfall(ref int x, ref int y, int team) { var (a, b) = Formation(x >> 10, y >> 10, 1, team)[0]; if (a != x >> 10 || b != y >> 10) { x = a * One + 512; y = b * One + 512; } return Paths.Passable(x >> 10, y >> 10, team); }
        /// <summary>Vorschau: wo jeder stünde, wenn diese Gruppe in Formation hierher zöge und dorthin schaute. Leer, wenn sie keine Formation hat. Ändert nichts.</summary>
        public List<(Entity Who, int X, int Y)> Foresee(List<Entity> group, int x, int y, int face)
        {
            var men = Rankers(group, out var form); if (men.Count < 2 || !Footfall(ref x, ref y, TeamOf(men[0].Owner))) return new List<(Entity, int, int)>(); return Settle(men, form, ref x, ref y, face);
        }
        /// <summary>Schickt die Krieger der Gruppe in Formation los und nimmt sie aus der Liste. face: gewünschte Blickrichtung am Ziel, -1 = Richtung des Marsches. rear, front: wie weit hinter dem Ziel die Übrigen Platz finden.</summary>
        bool MarchOff(List<Entity> units, int x, int y, bool attack, int face, out int rear, out int front)
        {
            rear = front = 0; var men = Rankers(units, out var form); if (men.Count < 2) return false; int team = TeamOf(men[0].Owner); bool bulky = men.Exists(Engine);
            if (!Footfall(ref x, ref y, team)) return false;
            var (cx, cy) = Middle(men, team); if (men.FindAll(e => FMath.Dist(e.X, e.Y, cx, cy) < Astray).Count * 2 < men.Count) (cx, cy) = Crowd(men); int far = FMath.Dist(cx, cy, x, y); var old = men[0].Squad; if (old != null && men.TrueForAll(e => e.Squad == old)) { cx = old.X; cy = old.Y; } else old = null;
            var path = Paths.Find(cx >> 10, cy >> 10, x >> 10, y >> 10, x >> 10, y >> 10, 0, team, out bool complete, Climb.None, false, -1, bulky); int aimX = x, aimY = y; bool storm = false;
            if (!complete)
            {
                // Es führt kein Weg hin: in Formation so weit, wie es geht
                if (path.Count == 0) return false; int t = path[^1] % Paths.Area; x = t % Size * One + 512; y = t / Size * One + 512; far = FMath.Dist(cx, cy, x, y); if (far < Near) return false; storm = attack; face = -1;
            }
            int start = far > One ? Bearing(path, cx, cy, x, y, team, false) : Heading(men); bool free = face < 0; if (free) face = far > 2 * One ? Bearing(path, cx, cy, x, y, team, true) : Heading(men);
            units.RemoveAll(men.Contains); foreach (var e in men) e.Ranks = form;
            var near = men.FindAll(e => FMath.Dist(e.X, e.Y, cx, cy) < Astray); bool march = far >= Near && near.Count > 1; var ends = Settle(men, form, ref x, ref y, face); front = face; foreach (var (_, ex, ey) in ends) rear = Math.Max(rear, (int)(((long)(x - ex) * FMath.Cos(face) + (long)(y - ey) * FMath.Sin(face)) >> 10)); rear += 2 * One;
            foreach (var (e, ex, ey) in ends) { SetOrder(e, attack ? Order.AttackMove : Order.Move, 0, storm ? aimX : ex, storm ? aimY : ey); e.Front = face; e.Adrift = true; } if (!march) return true;
            var s = new Squad { Form = form, Team = team, X = cx, Y = cy, Face = old != null ? old.Face : start, GoalX = x, GoalY = y, GoalFace = face, Free = free, Storm = storm, AimX = aimX, AimY = aimY, Attack = attack, Path = path, Bulky = bulky }; if (old != null) s.Trail.AddRange(old.Trail);
            s.Men.AddRange(men); foreach (var e in men) { e.Squad = s; e.Late = 0; e.Stray = !near.Contains(e); } if (Math.Abs(FMath.Turn(s.Face, start)) > 300 || old == null || old.Form != form || old.Strength != near.Count) { s.Face = start; Dress(s); } else Measure(s); Squads.Add(s); return true;
        }
        /// <summary>Weit verstreute Leute sammeln sich dort, wo die meisten beieinander stehen.</summary>
        static (int, int) Crowd(List<Entity> men)
        {
            Entity best = men[0]; int most = -1; foreach (var a in men) { int n = 0; foreach (var b in men) if (FMath.Dist(a.X, a.Y, b.X, b.Y) < Astray / 2) n++; if (n > most) { most = n; best = a; } } return (best.X, best.Y);
        }
        /// <summary>Mitte der Truppe; liegt sie im Wald oder im Wasser, der Standort dessen, der ihr am nächsten ist.</summary>
        (int, int) Middle(List<Entity> men, int team)
        {
            long x = 0, y = 0; foreach (var e in men) { x += e.X; y += e.Y; } int cx = (int)(x / men.Count), cy = (int)(y / men.Count); Entity near = null; int bd = int.MaxValue; foreach (var e in men) { int d = FMath.Dist(e.X, e.Y, cx, cy); if (d < bd) { bd = d; near = e; } }
            return Paths.Passable(cx >> 10, cy >> 10, team) && Paths.Line(cx, cy, near.X, near.Y, team) ? (cx, cy) : (near.X, near.Y);
        }
        /// <summary>Richtung, in der ein Weg beginnt oder, mit end, ankommt: soweit man von dort aus geradeaus sieht.</summary>
        int Bearing(List<int> path, int x, int y, int gx, int gy, int team, bool end)
        {
            (int, int) At(int i) => (path[i] % Paths.Area % Size * One + 512, path[i] % Paths.Area / Size * One + 512); int far = Math.Min(path.Count, 30);
            if (end) { for (int i = 1; i <= far; i++) { var (a, b) = At(path.Count - i); if (i > 2 && !Paths.Line(a, b, gx, gy, team)) return FMath.Angle(gx - x, gy - y); x = a; y = b; } return FMath.Angle(gx - x, gy - y); }
            int tx = gx, ty = gy; for (int i = 0; i < far; i++) { var (a, b) = At(i); if (i > 2 && !Paths.Line(x, y, a, b, team)) break; tx = a; ty = b; } return FMath.Angle(tx - x, ty - y);
        }
        /// <summary>Wohin die Leute gerade schauen: die Front, die sie zuletzt hatten, sonst ihre letzte Laufrichtung.</summary>
        static int Heading(List<Entity> men)
        {
            long x = 0, y = 0; foreach (var e in men) { int a = e.Front >= 0 ? e.Front : e.Way == 0 ? 0 : e.Way == 1 ? 512 : e.Way == 2 ? 256 : 768; x += FMath.Cos(a); y += FMath.Sin(a); } return x == 0 && y == 0 ? 768 : FMath.Angle((int)x, (int)y);
        }
        /// <summary>Verteilt die Plätze neu: beim Antreten, nach Verlusten und beim Kehrtmachen.</summary>
        void Dress(Squad s) { var men = s.Men.FindAll(e => !e.Stray); var slots = Arrange(s.Form, men, s.Face); for (int i = 0; i < men.Count; i++) { men[i].SlotX = slots[i].Right; men[i].SlotY = slots[i].Ahead; } Measure(s); }
        static void Measure(Squad s) { s.Strength = 0; s.Wide = One; s.Lead = 0; foreach (var e in s.Men) if (!e.Stray) { s.Strength++; s.Wide = Math.Max(s.Wide, Math.Abs(e.SlotX)); s.Lead = Math.Max(s.Lead, e.SlotY); } }

        void StepSquads()
        {
            for (int i = 0; i < Squads.Count; i++) if (!StepSquad(Squads[i])) { foreach (var e in Squads[i].Men) if (e.Squad == Squads[i]) e.Squad = null; Squads.RemoveAt(i--); }
        }
        static bool Marching(Entity e, Squad s) => !e.Dead && e.Inside == 0 && e.Squad == s && (e.Order == Order.Move || e.Order == Order.AttackMove || e.ResumeAttackMove && (e.Order == Order.Attack || e.Order == Order.Heal || e.Order == Order.Convert));
        /// <summary>Rückt den Anker weiter. false: Die Truppe ist am Ziel oder hat sich aufgelöst.</summary>
        bool StepSquad(Squad s)
        {
            // Wer auf die Leiter steigt, geht ab da für sich, sonst holte ihn die Truppe außen wieder herunter
            s.Men.RemoveAll(e => { if (Marching(e, s) && !(Setup.Rules > 6 && (e.Up || e.Climb > 0))) return false; if (e.Squad == s) e.Squad = null; return true; });
            int fights = 0, late = 0, there = 0, pace = s.Drag; long gap = 0; bool joined = false;
            foreach (var e in s.Men)
            {
                if (e.Stray)
                {
                    // Wer den Anschluss verloren hat, tritt wieder ein, sobald er die Truppe einholt
                    if (e.Late < 0) { e.Late++; continue; } if ((Tick + e.Id) % 8 != 0 || e.Order == Order.Attack || FMath.Dist(e.X, e.Y, s.X, s.Y) > s.Wide + 4 * One) continue; e.Stray = false; joined = true;
                }
                there++; pace = Math.Min(pace, SpeedOf(e)); if (e.Order == Order.Attack || e.Order == Order.Heal || e.Order == Order.Convert) { if (FMath.Dist(e.X, e.Y, s.X, s.Y) < Astray + s.Wide) fights++; else { e.Stray = true; there--; } e.Late = 0; continue; } if (joined) continue;
                var (x, y) = Berth(s, e); int d = FMath.Dist(e.X, e.Y, x, y); gap += Math.Min(d, 20 * One); if (d <= Behind) { e.Late = 0; continue; } late++; if (++e.Late > Patience) { e.Stray = true; e.Late = -Patience; }
            }
            if (there < 2) return false;
            // Im Gefecht hält die Truppe an; danach sammelt sie sich und schließt die Lücken
            if (fights > 0 && (++s.Held < 900 || fights * 4 >= there)) return true;
            if (s.Held > 0 || joined || s.Strength - there > s.Strength / 6)
            {
                s.Held = 0; if (!joined && gap / there > 2 * One)
                {
                    (s.X, s.Y) = Middle(s.Men.FindAll(e => !e.Stray), s.Team); s.Trail.Clear(); if (!Plot(s)) return false;
                }
                Dress(s); return true;
            }
            pace = pace * 92 / 100; if (late * 3 > there) return true; if (late > 0) pace = pace * 2 / 3;
            // Weiter zum nächsten Wegpunkt, den man geradewegs erreicht
            int area = Paths.Area; if (Tick % 4 == 0) for (int look = Math.Min(s.PathPos + 8, s.Path.Count - 1); look > s.PathPos; look--) { int t = s.Path[look] % area; if (Paths.Line(s.X, s.Y, t % Size * One + 512, t / Size * One + 512, s.Team, s.Bulky ? Bulk : 320)) { s.PathPos = look; break; } }
            bool last = s.PathPos >= s.Path.Count - 1; int wx = s.GoalX, wy = s.GoalY; if (!last) { int t = s.Path[s.PathPos] % area; wx = t % Size * One + 512; wy = t / Size * One + 512; if (!Paths.Passable(t % Size, t / Size, s.Team)) return Plot(s); }
            int dist = FMath.Dist(s.X, s.Y, wx, wy);
            if (dist > 64)
            {
                int turn = FMath.Turn(s.Face, FMath.Angle(wx - s.X, wy - s.Y)), swing = FMath.Clamp(pace * 480 / s.Wide, 5, 40), off = Math.Abs(turn);
                if (off > 330) { s.Face = (s.Face + turn) & 1023; Dress(s); return true; }
                s.Face = (s.Face + FMath.Clamp(turn, -swing, swing)) & 1023; if (off > 190) return true; if (off > 90) pace /= 2;
            }
            if (dist <= pace) { s.X = wx; s.Y = wy; if (last) { Arrive(s); return false; } s.PathPos++; }
            else { s.X += (int)((long)(wx - s.X) * pace / dist); s.Y += (int)((long)(wy - s.Y) * pace / dist); }
            if (s.Trail.Count == 0 || FMath.Dist(s.X, s.Y, s.Trail[^1].X, s.Trail[^1].Y) >= 512) { s.Trail.Add((s.X, s.Y)); if (s.Trail.Count > 64) s.Trail.RemoveAt(0); }
            return true;
        }
        /// <summary>Sucht den Weg vom Anker zum Ziel neu. false: Es gibt keinen mehr.</summary>
        bool Plot(Squad s) { s.Path = Paths.Find(s.X >> 10, s.Y >> 10, s.GoalX >> 10, s.GoalY >> 10, s.GoalX >> 10, s.GoalY >> 10, 0, s.Team, out bool ok, Climb.None, false, -1, s.Bulky); s.PathPos = 0; return ok; }
        /// <summary>Platz, an dem jemand jetzt sein sollte. Wo es eng wird, rückt er zur Mitte; passt auch das nicht, geht es in Kolonne hintereinander durch.</summary>
        (int X, int Y) Berth(Squad s, Entity e)
        {
            int fx = FMath.Cos(s.Face), fy = FMath.Sin(s.Face);
            if ((Tick + e.Id) % 4 == 0 || e.Squeeze < 0)
            {
                e.Squeeze = 0; foreach (int k in new[] { 4, 2, 1 }) { var (x, y) = Post(s.X, s.Y, fx, fy, e.SlotX * k / 4, e.SlotY); if (Paths.Passable(x >> 10, y >> 10, s.Team) && Paths.Line(s.X, s.Y, x, y, s.Team, 200)) { e.Squeeze = k; break; } }
            }
            if (e.Squeeze > 0) { var (x, y) = Post(s.X, s.Y, fx, fy, e.SlotX * e.Squeeze / 4, e.SlotY); if (Paths.Passable(x >> 10, y >> 10, s.Team)) return (x, y); }
            int back = (s.Lead - e.SlotY + Math.Abs(e.SlotX) / 2) / 512; if (s.Trail.Count == 0 || back <= 0) return (s.X, s.Y); return s.Trail[Math.Max(0, s.Trail.Count - back)];
        }
        /// <summary>Hält den Platz in der marschierenden Truppe. false: Er geht für sich.</summary>
        bool InStep(Entity e)
        {
            var s = e.Squad; if (s == null || e.Stray) return false; var (x, y) = Berth(s, e); int d = FMath.Dist(e.X, e.Y, x, y); e.Adrift = d > 700;
            if (Paths.Line(e.X, e.Y, x, y, s.Team, Engine(e) ? Bulk : 300)) { e.Path = null; e.RepathAt = 0; if (d > 12) { int speed = SpeedOf(e); if (d > 700) speed = speed * 118 / 100; if (d <= speed) { e.Way = Toward(x - e.X, y - e.Y); e.X = x; e.Y = y; e.Moving = true; } else MoveTo(e, x, y, speed); } return true; }
            Walk(e, x >> 10, y >> 10, x >> 10, y >> 10, 0, x, y, 0); return true;
        }
        /// <summary>Kämpfen andere aus der Truppe, geht er mit auf deren Gegner los, auch wenn er selbst noch keinen sieht.</summary>
        bool Join(Entity e)
        {
            var s = e.Squad; if (s == null || s.Held == 0 || e.Def.Attack == 0 || e.Kind == Kind.Scout || e.Kind == Kind.Ram || e.Kind == Kind.Sapper) return false; Entity best = null; int bd = Astray;
            foreach (var m in s.Men) { var t = m.Order == Order.Attack ? Get(m.Target) : null; if (t == null || t.Dead || t.Inside != 0 || t.IsBuilding && !m.Auto || Across(e, t)) continue; int d = DistTo(e.X, e.Y, t); if (d < bd && d >= e.Def.MinRange) { bd = d; best = t; } }
            if (best == null) return false; AutoAttack(e, best); return true;
        }
        /// <summary>Am Ziel: Jeder tritt auf seinen Platz und schaut nach vorn. Ist noch etwas zu tun, geht es gleich weiter.</summary>
        void Arrive(Squad s)
        {
            var men = new List<Entity>(s.Men); if (s.Storm) { Deploy(men, s.AimX, s.AimY, true, -1, (e, o, x, y) => SetOrder(e, o, 0, x, y)); return; }
            if (Relay(men)) return; (int, int)[] slots = null; if (s.Free) s.GoalFace = s.Face;
            // Schaut die Truppe schon ungefähr richtig, behält jeder seinen Platz; sonst tritt sie in neuer Richtung an
            if (Math.Abs(FMath.Turn(s.Face, s.GoalFace)) < 110 && !men.Exists(e => e.Stray)) { slots = new (int, int)[men.Count]; for (int i = 0; i < men.Count; i++) slots[i] = (men[i].SlotX, men[i].SlotY); }
            var ends = Lineup(men, s.Form, s.GoalX, s.GoalY, s.GoalFace, slots);
            foreach (var (e, x, y) in ends) { e.Squad = null; e.Stray = false; e.Adrift = true; e.Late = 0; e.Front = s.GoalFace; e.DestX = e.HomeX = x; e.DestY = e.HomeY = y; if (e.Watch == Watch.Hold) { e.PostX = x; e.PostY = y; } e.Path = null; e.PathGoal = -1; e.RepathAt = 0; }
        }
        /// <summary>Sucht in einer Truppe noch seinen Platz. Solange lassen ihn die anderen zwischen sich hindurch.</summary>
        static bool Seeks(Entity e) => (e.Order == Order.Move || e.Order == Order.AttackMove) && (e.Adrift || e.Stray);
        /// <summary>Steht in Reih und Glied, wurde aber beiseite gedrängt: zurück auf seinen Platz.</summary>
        bool StepBack(Entity e)
        {
            if (e.Up || e.Climb > 0) return false; int d = FMath.Dist(e.X, e.Y, e.DestX, e.DestY); if (d < (e.Adrift ? 16 : 160) || d > 3 * One || !Paths.Line(e.X, e.Y, e.DestX, e.DestY, TeamOf(e.Owner), 200)) { e.Adrift = false; e.Late = 0; return false; }
            // Lässt man ihn nicht zurück, bleibt er, wo er ist
            if (++e.Late > 60) { e.DestX = e.X; e.DestY = e.Y; e.Late = 0; e.Adrift = false; return false; } e.Adrift = true; MoveTo(e, e.DestX, e.DestY); e.HomeX = e.X; e.HomeY = e.Y; return true;
        }
        /// <summary>Ändert die Formation: unterwegs im Gehen, sonst tritt die Truppe an Ort und Stelle an.</summary>
        void FallIn(List<Entity> group, Ranks form)
        {
            var men = group.FindAll(Ranked); foreach (var e in men) e.Ranks = form; if (men.Count == 0) return;
            foreach (var s in Squads) if (s.Men.Exists(men.Contains)) { if (form == Ranks.None) { foreach (var e in men) if (e.Squad == s) e.Squad = null; } else if (s.Men.TrueForAll(men.Contains)) { s.Form = form; Dress(s); foreach (var (e, x, y) in Lineup(s.Men, form, s.GoalX, s.GoalY, s.GoalFace)) { e.DestX = e.HomeX = x; e.DestY = e.HomeY = y; } } }
            if (form == Ranks.None) return; var idle = men.FindAll(e => e.Order == Order.Idle && !e.Up && e.Climb == 0 && e.Watch != Watch.Guard); if (idle.Count < 2) return;
            int team = TeamOf(idle[0].Owner); int face = Heading(idle); var (x0, y0) = Middle(idle, team); foreach (var (e, x, y) in Settle(idle, form, ref x0, ref y0, face)) { SetOrder(e, Order.Move, 0, x, y); e.Front = face; e.Adrift = true; }
        }
    }
}
