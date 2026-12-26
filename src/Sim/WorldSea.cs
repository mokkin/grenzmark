using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Seefahrt: schiffbares Wasser, Häfen und Reusen, Fischer, Lastkähne und Kriegsschiffe. Schiffe suchen ihren Weg auf einem
    /// eigenen Raster (<see cref="Sea"/>); Befehle, Kampf und Sammeln laufen über dieselben Wege wie an Land.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>So viele schiffbare Felder braucht ein Gewässer, damit dort ein Hafen stehen darf.</summary>
        public const int OpenWater = 60;
        /// <summary>Aus dieser Entfernung kommt man an Bord; Ticks, bis der Nächste folgt.</summary>
        public const int GangRange = 2900, GangTicks = 7;

        /// <summary>0 schiffbar, 1 gesperrt. Schiffbar ist Wasser, das ringsum an Wasser grenzt: So hängt kein Rumpf über dem Ufer.</summary>
        public readonly byte[] Sea;
        public readonly Pathfinder Seaways;
        /// <summary>Landmasse je Feld (0 Wasser; ändert sich nie) und zusammenhängendes Gewässer je Feld (0 nicht schiffbar).</summary>
        int[] isle, basin; bool[] coast; readonly List<int> basinSize = new List<int>();
        /// <summary>Gibt es auf dieser Karte ein Gewässer, auf dem Schiffe fahren können?</summary>
        public bool Nautical { get; private set; }

        bool Watery(int x, int y) => InMap(x, y) && Ground[y * Size + x] == Sim.Ground.Water;
        static bool Wharf(Kind k) => k == Kind.Harbor || k == Kind.Weir;
        Pathfinder Ways(Entity e) => e.IsShip ? Seaways : Paths;

        /// <summary>Nimmt Land, Gewässer, Ufer und Wege auf; einmal, sobald der Boden feststeht.</summary>
        internal void Survey() { MarkIsles(); MarkSea(); MarkShore(); MarkRegions(); }
        void MarkIsles()
        {
            var wet = new byte[Size * Size]; for (int t = 0; t < wet.Length; t++) wet[t] = Ground[t] == Sim.Ground.Water ? (byte)1 : (byte)0;
            isle = new int[Size * Size]; Label(wet, isle, new List<int>()); foreach (var b in Buildings) b.Isle = Footing(b.TX, b.TY, b.Size);
        }
        /// <summary>Läuft am Anfang und immer, wenn am Wasser gebaut oder etwas zerstört wird.</summary>
        void MarkSea()
        {
            if (isle == null) return; int n = Size; coast ??= new bool[n * n]; basin ??= new int[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    int t = y * n + x; bool free = x > 0 && y > 0 && x < n - 1 && y < n - 1;
                    for (int b = y - 1; b <= y + 1 && free; b++) for (int a = x - 1; a <= x + 1; a++) if (Ground[b * n + a] != Sim.Ground.Water) free = false;
                    if (free && Occ[t] != 0) { var o = Get(Occ[t]); if (o != null && o.IsBuilding) free = false; }
                    Sea[t] = free ? (byte)0 : (byte)1; coast[t] = false;
                    if (free) for (int b = Math.Max(0, y - 2); b <= Math.Min(n - 1, y + 2); b++) for (int a = Math.Max(0, x - 2); a <= Math.Min(n - 1, x + 2); a++) if (Ground[b * n + a] != Sim.Ground.Water) coast[t] = true;
                }
            Label(Sea, basin, basinSize); Nautical = false; foreach (int s in basinSize) if (s >= OpenWater) Nautical = true;
        }
        /// <summary>Gewässer an dieser Stelle, sonst das größte in der Nähe; 0: keins.</summary>
        internal int BasinAt(int x, int y, int range = 5)
        {
            if (InMap(x, y) && basin[y * Size + x] != 0) return basin[y * Size + x]; int best = 0;
            for (int r = 1; r < range; r++) { for (int b = y - r; b <= y + r; b++) for (int a = x - r; a <= x + r; a++) if (InMap(a, b)) { int id = basin[b * Size + a]; if (basinSize[id] > basinSize[best]) best = id; } if (best != 0) return best; }
            return 0;
        }
        internal int BasinSize(int id) => basinSize[id];
        internal int BasinId(int tile) => basin[tile];
        /// <summary>Kommt ein Schiff von diesem Gewässer aus an das Rechteck heran?</summary>
        internal bool Laps(int tx, int ty, int size, int id)
        {
            for (int y = ty - 1; y <= ty + size; y++) for (int x = tx - 1; x <= tx + size; x++) if (InMap(x, y) && id != 0 && basin[y * Size + x] == id) return true;
            return false;
        }
        /// <summary>Landmasse, auf der jemand steht oder von der aus ein Gebäude zu erreichen ist; 0 für Schiffe und alles mitten im Wasser.</summary>
        public int IsleOf(Entity e) => e.IsShip ? 0 : e.IsBuilding ? e.Isle : isle[(e.Y >> 10) * Size + (e.X >> 10)];
        public int IsleAt(int tx, int ty) => InMap(tx, ty) ? isle[ty * Size + tx] : 0;
        int Footing(int tx, int ty, int size)
        {
            if (isle == null) return 0; for (int r = 0; r < 2; r++) for (int y = ty - r; y < ty + size + r; y++) for (int x = tx - r; x < tx + size + r; x++) if (IsleAt(x, y) != 0) return isle[y * Size + x]; return 0;
        }

        // ------------------------------------------------------------ Häfen und Reusen
        /// <summary>Kann hier ein Hafen stehen? Vorn braucht er offenes Wasser, hinten Land, über das man ihn zu Fuß erreicht. facing: die Seite zum Wasser, auf Wunsch eine bestimmte, wenn sie taugt.</summary>
        public bool Quay(int tx, int ty, out int facing, int wish = -1)
        {
            const int s = 3; facing = 0; int best = 0;
            for (int d = 0; d < 4; d++)
            {
                int front = 0, dry = 0, land = 0, wide = 0; bool open = false;
                for (int i = 0; i < s; i++)
                {
                    // Hinterste Reihe des Grundrisses; von dort aus in Richtung Wasser gezählt
                    int x = d == 0 ? tx : d == 1 ? tx + s - 1 : tx + i, y = d == 2 ? ty : d == 3 ? ty + s - 1 : ty + i, bx = x - SX[d], by = y - SY[d];
                    if (Watery(x + 2 * SX[d], y + 2 * SY[d])) front++;
                    if (InMap(x, y) && !Watery(x, y)) land++;
                    if (InMap(bx, by) && !Watery(bx, by) && Block[by * Size + bx] == 0) dry++;
                    for (int k = 3; k < 7; k++) { int a = x + k * SX[d], b = y + k * SY[d]; if (!Watery(a, b)) break; wide++; if (k < 6 && basinSize[basin[b * Size + a]] >= OpenWater) open = true; }
                }
                if (front < s || dry == 0 || land + dry < s || !open) continue;
                int score = d == wish ? 999 : wide * 2 + land + dry; if (score > best) { best = score; facing = d; }
            }
            return best > 0 && Vacant(tx, ty, s);
        }
        bool Vacant(int tx, int ty, int s) { for (int y = ty; y < ty + s; y++) for (int x = tx; x < tx + s; x++) if (!InMap(x, y) || Occ[y * Size + x] != 0) return false; return true; }
        /// <summary>Reusen stehen frei im schiffbaren Wasser, mit Platz ringsum.</summary>
        bool Stakes(int tx, int ty)
        {
            for (int y = ty - 1; y <= ty + 2; y++) for (int x = tx - 1; x <= tx + 2; x++)
                {
                    if (!InMap(x, y)) return false; int t = y * Size + x; bool inside = x >= tx && y >= ty && x < tx + 2 && y < ty + 2;
                    if (inside && (Sea[t] != 0 || Occ[t] != 0 || basinSize[basin[t]] < OpenWater)) return false;
                    if (!inside && Occ[t] != 0 && Get(Occ[t]) is Entity o && o.IsBuilding) return false;
                }
            return true;
        }
        /// <summary>Gewässer, in das ein Hafen seine Schiffe entlässt.</summary>
        internal int BasinOf(Entity harbor)
        {
            int best = 0; for (int r = 1; r < 4 && best == 0; r++) for (int y = harbor.TY - r; y < harbor.TY + harbor.Size + r; y++) for (int x = harbor.TX - r; x < harbor.TX + harbor.Size + r; x++) if (InMap(x, y)) { int id = basin[y * Size + x]; if (basinSize[id] > basinSize[best]) best = id; }
            return best;
        }
        /// <summary>Freier Liegeplatz um ein Rechteck, möglichst zum Punkt (px, py) hin und nicht gleich an der Kante.</summary>
        bool Mooring(int tx, int ty, int size, int px, int py, int home, out int fx, out int fy, Entity self = null)
        {
            fx = tx; fy = ty;
            foreach (int r in self == null ? new[] { 2, 3, 1, 4, 5, 6, 7, 8 } : new[] { 1, 2, 3, 4, 5, 6 })
            {
                long best = long.MaxValue;
                for (int y = ty - r; y < ty + size + r; y++) for (int x = tx - r; x < tx + size + r; x++)
                    {
                        if (x != tx - r && x != tx + size + r - 1 && y != ty - r && y != ty + size + r - 1 || !Seaways.Passable(x, y, -1) || home != 0 && basin[y * Size + x] != home) continue;
                        long dx = x * One + 512 - px, dy = y * One + 512 - py, d = dx * dx + dy * dy; if (d >= best) continue;
                        bool taken = false; foreach (var u in Units) if (u.IsShip && u != self && !u.Dead && FMath.Dist(u.X, u.Y, x * One + 512, y * One + 512) < 1500) { taken = true; break; }
                        if (!taken) { best = d; fx = x; fy = y; }
                    }
                if (best != long.MaxValue) return true;
            }
            return false;
        }
        /// <summary>Nächstes Feld im selben Gewässer; für Ziele, die an Land oder in einem anderen Gewässer liegen.</summary>
        bool Closest(int[] zone, int id, int tx, int ty, out int fx, out int fy, int from = 0)
        {
            fx = tx; fy = ty; long best = long.MaxValue;
            for (int r = from; r < Size && (long)r * r <= best; r++)
                for (int y = ty - r; y <= ty + r; y++)
                    for (int x = tx - r; x <= tx + r; x += y == ty - r || y == ty + r || r == 0 ? 1 : 2 * r)
                    { if (!InMap(x, y) || zone[y * Size + x] != id) continue; long d = (long)(x - tx) * (x - tx) + (long)(y - ty) * (y - ty); if (d < best) { best = d; fx = x; fy = y; } }
            return best != long.MaxValue;
        }
        /// <summary>
        /// Liegt das Ziel jenseits des Wassers (für Schiffe: an Land), führt der Weg nur bis ans eigene Ufer. true: Es bleibt unerreichbar.
        /// Ohne das durchsuchte die Wegsuche jedes Mal die ganze Insel.
        /// </summary>
        bool Offshore(Entity e, ref int x0, ref int y0, ref int x1, ref int y1, int reach)
        {
            var zone = e.IsShip ? basin : isle; int own = zone[(e.Y >> 10) * Size + (e.X >> 10)]; if (own == 0) return false;
            for (int y = y0 - reach; y <= y1 + reach; y++) for (int x = x0 - reach; x <= x1 + reach; x++) if (InMap(x, y) && zone[y * Size + x] == own) return false;
            if (!Closest(zone, own, (x0 + x1) / 2, (y0 + y1) / 2, out int fx, out int fy, reach)) return false;
            x0 = x1 = fx; y0 = y1 = fy; return true;
        }

        // ------------------------------------------------------------ Fahren
        int TurnOf(Entity e) => Players[e.Owner].Has(Tech.Rigging) ? e.Def.Turn * 13 / 10 : e.Def.Turn;
        /// <summary>
        /// Ein Stück Fahrt auf den Punkt zu. Der Bug dreht sich nur allmählich: Quer zum Kurs macht ein Schiff kaum Fahrt, es nimmt langsam
        /// Fahrt auf und läuft am Ende aus. Es bleibt aber stets auf der Linie des Wegs. true: angekommen.
        /// </summary>
        bool Sail(Entity e, int x, int y)
        {
            int dx = x - e.X, dy = y - e.Y, d = FMath.Dist(0, 0, dx, dy); if (d < 6) { e.X = x; e.Y = y; return true; }
            int off = FMath.Turn(e.Course, FMath.Angle(dx, dy)), turn = TurnOf(e), slant = Math.Abs(off); e.Course = (e.Course + FMath.Clamp(off, -turn, turn)) & 1023;
            bool last = e.Path == null || e.PathPos >= e.Path.Count - 1; int full = SpeedOf(e) * (slant <= 40 ? 100 : slant >= 280 ? 10 : 100 - (slant - 40) * 90 / 240) / 100; if (last) full = Math.Min(full, 8 + d / 10);
            e.Pace = e.Pace < full ? Math.Min(full, e.Pace + 3) : Math.Max(full, e.Pace - 5); int s = Math.Max(4, e.Pace); e.Moving = true; e.Way = Toward(dx, dy);
            if (d <= s) { e.X = x; e.Y = y; return true; }
            int nx = e.X + (int)((long)dx * s / d), ny = e.Y + (int)((long)dy * s / d);
            if (!Free(e, nx >> 10, ny >> 10) && Free(e, e.X >> 10, e.Y >> 10))
            {
                if (dx != 0 && Free(e, nx >> 10, e.Y >> 10)) ny = e.Y; else if (dy != 0 && Free(e, e.X >> 10, ny >> 10)) nx = e.X; else { e.Path = null; e.RepathAt = Tick + 5; return false; }
            }
            e.X = nx; e.Y = ny; return false;
        }
        /// <summary>So weit reicht ein Rumpf in Richtung (dx, dy): längs seine halbe Länge, quer seine halbe Breite.</summary>
        internal static int Girth(Entity e, int dx, int dy, int d)
        {
            int c = FMath.Cos(e.Course), s = FMath.Sin(e.Course), along = (int)(((long)dx * c + (long)dy * s) / d), across = (int)(((long)dx * s - (long)dy * c) / d); long l = e.Def.Length / 2, w = e.Def.Length / 5; return FMath.Sqrt(l * l * along * along + w * w * across * across) >> 10;
        }
        /// <summary>Schiffe halten Abstand voneinander, auch beim Fischen; sanft, denn sie sind träge. Längsseits liegen sie enger als hintereinander.</summary>
        void Drift(Entity a)
        {
            int cx = a.X >> 12, cy = a.Y >> 12, px = 0, py = 0;
            for (int gy = Math.Max(0, cy - 1); gy <= Math.Min(cellN - 1, cy + 1); gy++) for (int gx = Math.Max(0, cx - 1); gx <= Math.Min(cellN - 1, cx + 1); gx++)
                    foreach (var b in cells[gy * cellN + gx])
                    {
                        if (b == a || b.Dead || !b.IsShip) continue; int min = (a.Def.Length + b.Def.Length) / 2, dx = a.X - b.X, dy = a.Y - b.Y; if (Math.Abs(dx) >= min || Math.Abs(dy) >= min) continue;
                        // Ein Brander und sein Opfer müssen zusammenkommen
                        if (Hostile(a.Owner, b.Owner) && (a.Target == b.Id || b.Target == a.Id)) continue;
                        int d = FMath.Dist(0, 0, dx, dy); if (d >= min) continue; if (d == 0) { dx = a.Id > b.Id ? 1 : -1; dy = (a.Id + b.Id) % 2 == 0 ? 1 : -1; d = 1; } min = Girth(a, dx, dy, d) + Girth(b, dx, dy, d); if (d >= min) continue;
                        int f = Math.Min((min - d) / 9, 26); px += dx * f / d; py += dy * f / d;
                    }
            if (px == 0 && py == 0) return; int nx = a.X + FMath.Clamp(px, -26, 26), ny = a.Y + FMath.Clamp(py, -26, 26);
            if (Seaways.Passable(nx >> 10, a.Y >> 10, -1)) a.X = nx; if (Seaways.Passable(a.X >> 10, ny >> 10, -1)) a.Y = ny;
        }
        /// <summary>Schickt Schiffe zu einem Punkt, jedes in seinem Gewässer und mit Platz dazwischen. Beladene Kähne, die an Land sollen, setzen dort ihre Leute ab.</summary>
        void Voyage(List<Entity> ships, int x, int y, bool attack, List<(int, int)> used = null)
        {
            int tx = x >> 10, ty = y >> 10; used ??= new List<(int, int)>();
            foreach (var e in ships)
            {
                if (IsleAt(tx, ty) != 0 && e.Crew != null && e.Crew.Count > 0 && Land(e, x, y, attack, used)) continue;
                int own = basin[(e.Y >> 10) * Size + (e.X >> 10)]; if (own == 0) own = BasinAt(e.X >> 10, e.Y >> 10); if (own == 0 || !Closest(basin, own, tx, ty, out int sx, out int sy)) continue;
                int px = sx * One + 512, py = sy * One + 512; if (sx == tx && sy == ty && ships.Count == 1) { px = x; py = y; }
                if (used.Exists(u => Math.Abs(u.Item1 - sx) < 2 && Math.Abs(u.Item2 - sy) < 2))
                    for (int r = 2, go = 1; r < 16 && go > 0; r += 2)
                        for (int b = sy - r; b <= sy + r && go > 0; b += 2) for (int a = sx - r; a <= sx + r; a += 2)
                            {
                                if (Math.Max(Math.Abs(a - sx), Math.Abs(b - sy)) != r || !InMap(a, b) || basin[b * Size + a] != own || used.Contains((a, b))) continue;
                                px = a * One + 512; py = b * One + 512; used.Add((a, b)); go = 0; break;
                            }
                else used.Add((sx, sy));
                SetOrder(e, attack && e.IsMilitary && e.Def.Attack > 0 ? Order.AttackMove : Order.Move, 0, px, py);
            }
        }

        // ------------------------------------------------------------ Kampf
        /// <summary>
        /// Lohnt es, von selbst auf dieses Ziel loszugehen? Über die Uferlinie hinweg nur, was schon in Schussweite ist: Nahkämpfer
        /// laufen keinem Schiff nach, und Schiffe keinem Reiter.
        /// </summary>
        bool InReach(Entity e, Entity t, int d)
        {
            if (!Nautical) return true;
            if (e.IsShip && (t.IsShip ? basin[(e.Y >> 10) * Size + (e.X >> 10)] == basin[(t.Y >> 10) * Size + (t.X >> 10)] : Wharf(t.Kind) && Laps(t.TX, t.TY, t.Size, basin[(e.Y >> 10) * Size + (e.X >> 10)]))) return true;
            if (!e.IsShip && !t.IsShip && IsleOf(e) == IsleOf(t)) return true;
            return Hits(e, t) && d <= RangeOf(e);
        }
        /// <summary>Kann diese Waffe über die Uferlinie hinweg überhaupt treffen? Brander nur, was am Wasser steht.</summary>
        public static bool Hits(Entity e, Entity t) => e.Def.Attack > 0 && (e.Def.Pierce || e.Def.Lob || e.Kind == Kind.Dromon || e.Kind == Kind.FireShip && !(t.IsUnit && !t.IsShip) || !e.IsShip && !t.IsShip);
        /// <summary>Liegt das Ziel für diese Einheit jenseits des Wassers?</summary>
        bool Across(Entity e, Entity t) => Nautical && (e.IsShip ? !t.IsShip : t.IsShip || IsleOf(e) != IsleOf(t));

        /// <summary>Der Brander geht in Flammen auf und reißt mit, was nah genug ist: längsseits voll, weiter weg gut halb so stark.</summary>
        void Blast(Entity e)
        {
            Raise(Ev.Blast, e.X, e.Y, e.Owner, e.Kind); int far = e.Def.Splash, close = e.Def.Range + One / 10;
            foreach (var u in Units) if (!u.Dead && Hostile(e.Owner, u.Owner)) { int d = DistTo(e.X, e.Y, u); if (d <= far) Hurt(u, AttackOf(e) * (d <= close ? 100 : 55) / 100, false, e.Def, e.Owner, null); }
            foreach (var b in Buildings) if (!b.Dead && !b.Def.Work && Hostile(e.Owner, b.Owner)) { int d = DistTo(e.X, e.Y, b); if (d <= far) Hurt(b, AttackOf(e) * (d <= close ? 100 : 55) / 100, false, e.Def, e.Owner, null); }
            Kill(e, -1);
        }
        /// <summary>Der Hafen bessert Schiffe aus, die in der Nähe liegen: ein Holz je zwanzig Leben.</summary>
        void Mend(Entity b)
        {
            Entity worst = null; int low = 100;
            foreach (var u in Units)
            {
                if (!u.IsShip || u.Dead || u.Owner != b.Owner || u.Hp >= u.MaxHp || Tick - u.LastAttackTick < 120 || DistTo(u.X, u.Y, b) > MendRange) continue;
                int share = u.Hp * 100 / u.MaxHp; if (share < low || worst == null) { low = share; worst = u; }
            }
            if (worst == null || Players[b.Owner].Stock[1] < 1) return;
            worst.Hp = Math.Min(worst.MaxHp, worst.Hp + 2); if (++b.Amount >= 10) { b.Amount = 0; Players[b.Owner].Stock[1]--; }
            if (Tick % 40 < 10) Raise(Ev.Chop, worst.X, worst.Y, worst.Owner, Kind.Harbor);
        }
        public const int MendRange = 4 * One;

        // ------------------------------------------------------------ An Bord und an Land
        /// <summary>Begehbares Uferfeld neben einem Schiff auf Feld (nx, ny), möglichst zum Punkt (gx, gy) hin. land: nur auf dieser Landmasse, 0 egal.</summary>
        bool Shore(int nx, int ny, int land, int gx, int gy, out int lx, out int ly)
        {
            lx = ly = 0; long best = long.MaxValue;
            for (int y = ny - 2; y <= ny + 2; y++) for (int x = nx - 2; x <= nx + 2; x++)
                {
                    if (!InMap(x, y) || Math.Abs(x - nx) == 2 && Math.Abs(y - ny) == 2) continue; int t = y * Size + x; if (isle[t] == 0 || land != 0 && isle[t] != land || Block[t] != 0 || regionSize[region[t]] < 6) continue;
                    long d = (long)(x - gx) * (x - gx) + (long)(y - gy) * (y - gy); if (d < best) { best = d; lx = x; ly = y; }
                }
            return best != long.MaxValue;
        }
        /// <summary>Beste Stelle zum Anlanden: schiffbares Feld, neben dem Leute an Land gehen können, möglichst nah am Ziel.</summary>
        internal bool Beach(int own, int land, int gx, int gy, out int nx, out int ny, List<(int, int)> used = null)
        {
            nx = ny = 0; long best = long.MaxValue;
            for (int t = 0; t < coast.Length; t++)
            {
                if (!coast[t] || basin[t] != own) continue; int x = t % Size, y = t / Size; long rough = Math.Max(0, Math.Max(Math.Abs(x - gx), Math.Abs(y - gy)) - 2); if (rough * rough >= best) continue;
                if (used != null && used.Exists(u => Math.Abs(u.Item1 - x) < 2 && Math.Abs(u.Item2 - y) < 2) || !Shore(x, y, land, gx, gy, out int lx, out int ly)) continue;
                long d = (long)(lx - gx) * (lx - gx) + (long)(ly - gy) * (ly - gy); if (d < best) { best = d; nx = x; ny = y; }
            }
            return best != long.MaxValue;
        }
        /// <summary>
        /// Lässt ein Schiff so nah wie möglich an diesem Punkt anlegen und alle aussteigen; sie ziehen dann dorthin weiter.
        /// x &lt; 0: gleich hier, sonst an der nächsten Küste.
        /// </summary>
        bool Land(Entity e, int x, int y, bool attack, List<(int, int)> used = null)
        {
            int cx = e.X >> 10, cy = e.Y >> 10, own = BasinAt(cx, cy); if (own == 0 || e.Crew.Count == 0) return false; int nx = cx, ny = cy;
            if (x < 0) { if (basin[cy * Size + cx] == own && Shore(cx, cy, 0, cx, cy, out int lx, out int ly) || Beach(own, 0, cx, cy, out nx, out ny, used) && Shore(nx, ny, 0, cx, cy, out lx, out ly)) { x = lx * One + 512; y = ly * One + 512; } else return false; }
            else if (!Beach(own, IsleAt(x >> 10, y >> 10), x >> 10, y >> 10, out nx, out ny, used)) return false;
            used?.Add((nx, ny)); SetOrder(e, Order.Unload, 0, x, y, attack); e.SpotX = nx; e.SpotY = ny; return true;
        }
        /// <summary>
        /// Küstenstelle, an der eine Landung bei diesem Ziel am günstigsten ist: nah daran, aber möglichst außer Reichweite von Türmen und Hallen.
        /// (x, y) liegt an Land, (sx, sy) davor im Wasser; Festkomma.
        /// </summary>
        internal bool LandingPlace(Entity ship, Entity goal, int player, out int x, out int y, out int sx, out int sy)
        {
            x = y = sx = sy = 0; int own = BasinAt(ship.X >> 10, ship.Y >> 10), land = IsleOf(goal), gx = goal.X >> 10, gy = goal.Y >> 10, best = int.MaxValue; var forts = Buildings.FindAll(b => !b.Dead && b.Built && b.Def.Attack > 0 && Hostile(player, b.Owner) && b.Isle == land);
            for (int t = 0; t < coast.Length; t++)
            {
                if (!coast[t] || basin[t] != own) continue; int cx = t % Size, cy = t / Size, score = FMath.Dist(cx * 8, cy * 8, gx * 8, gy * 8) * 2 + FMath.Dist(cx * 8, cy * 8, ship.X >> 7, ship.Y >> 7); if (score >= best) continue;
                foreach (var f in forts) if (FMath.Dist(cx * One, cy * One, f.X, f.Y) < RangeOf(f) + 2 * One) score += 200; if (score >= best || !Shore(cx, cy, land, gx, gy, out int lx, out int ly)) continue;
                best = score; x = lx * One + 512; y = ly * One + 512; sx = cx * One + 512; sy = cy * One + 512;
            }
            return best != int.MaxValue;
        }
        /// <summary>Kommt ein Schiff aus diesem Gewässer auf so viel Abstand an das Gebäude heran?</summary>
        internal bool Ashore(int own, Entity b, int range)
        {
            int r = Math.Max(1, range >> 10); for (int y = Math.Max(0, b.TY - r); y < Math.Min(Size, b.TY + b.Size + r); y++) for (int x = Math.Max(0, b.TX - r); x < Math.Min(Size, b.TX + b.Size + r); x++) if (basin[y * Size + x] == own) return true; return false;
        }
        void StepLand(Entity e)
        {
            int cx = e.SpotX * One + 512, cy = e.SpotY * One + 512; if (e.Crew.Count == 0) { SetOrder(e, Order.Idle, 0, e.X, e.Y); return; }
            if (FMath.Dist(e.X, e.Y, cx, cy) > 500)
            {
                if (Walk(e, e.SpotX, e.SpotY, e.SpotX, e.SpotY, 0, cx, cy, -1) && ++e.Fails > 40) SetOrder(e, Order.Idle, 0, e.X, e.Y);
                return;
            }
            e.Working = true; if (Tick < e.Gang) return;
            int nx = e.SpotX, ny = e.SpotY, gx = e.DestX >> 10, gy = e.DestY >> 10, land = IsleAt(gx, gy);
            if (!Shore(nx, ny, land, gx, gy, out int lx, out int ly) && !Shore(nx, ny, 0, gx, gy, out lx, out ly)) { if (++e.Fails > 60) SetOrder(e, Order.Idle, 0, e.X, e.Y); return; }
            var u = e.Crew[0]; e.Crew.RemoveAt(0); e.Gang = Tick + GangTicks; Leave(u, lx * One + 512 + SX[e.Crew.Count % 4] * 200, ly * One + 512 + SY[e.Crew.Count % 4] * 200, false); Raise(Ev.Embark, u.X, u.Y, u.Owner, u.Kind);
            // Auf dem Trockenen verteilen; im Angriff geht es gleich weiter
            bool inland = land != 0 && isle[ly * Size + lx] == land; var spots = Formation(inland ? gx : lx, inland ? gy : ly, e.Def.Crew + 1, TeamOf(e.Owner)); var (x, y) = spots[e.Crew.Count % spots.Count];
            SetOrder(u, e.Auto && u.IsMilitary ? Order.AttackMove : Order.Move, 0, x * One + 512, y * One + 512);
        }
        /// <summary>
        /// Treffpunkt: Liegt das Schiff schon an der Küste dieser Leute, kommen sie zu ihm; sonst fährt es ihnen entgegen. Jeder merkt sich sein Uferfeld.
        /// </summary>
        void Rendezvous(Entity ship, List<Entity> men)
        {
            int land = IsleOf(men[0]), cx = ship.X >> 10, cy = ship.Y >> 10, mx = 0, my = 0; foreach (var e in men) { mx += e.X >> 10; my += e.Y >> 10; } mx /= men.Count; my /= men.Count;
            int nx = cx, ny = cy; bool here = coast[cy * Size + cx] && Shore(cx, cy, land, mx, my, out _, out _) && ship.Order != Order.Unload;
            if (!here) { if (!Beach(BasinAt(cx, cy), land, mx, my, out nx, out ny)) return; SetOrder(ship, Order.Move, 0, nx * One + 512, ny * One + 512); }
            if (!Shore(nx, ny, land, mx, my, out int lx, out int ly)) return; foreach (var e in men) { e.SpotX = lx; e.SpotY = ly; }
        }
        /// <summary>Zum Ufer gehen, auf das Schiff warten und einer nach dem anderen an Bord.</summary>
        void StepEmbark(Entity e, Entity ship)
        {
            bool down = !e.Up && e.Climb == 0;
            if (down && ship.Pace < 26 && DistTo(e.X, e.Y, ship) <= GangRange) { e.Path = null; if (Tick < ship.Gang) return; ship.Gang = Tick + GangTicks; Raise(Ev.Embark, e.X, e.Y, e.Owner, e.Kind); Enter(e, ship); return; }
            bool there = e.SpotX <= 0 && e.SpotY <= 0 || Walk(e, e.SpotX, e.SpotY, e.SpotX, e.SpotY, 0, -1, -1, 0);
            if ((Tick + e.Id) % 20 != 0 || ship.Moving) return;
            // Das Schiff liegt still: nachsehen, wo es jetzt an Land zu erreichen ist
            int nx = ship.X >> 10, ny = ship.Y >> 10; if (Shore(nx, ny, IsleOf(e), e.X >> 10, e.Y >> 10, out int lx, out int ly)) { if (lx != e.SpotX || ly != e.SpotY) { e.SpotX = lx; e.SpotY = ly; e.Path = null; e.RepathAt = 0; } if (!there) return; }
            if (++e.Fails > 40) SetOrder(e, Order.Idle, 0, e.X, e.Y);
        }
        /// <summary>Ein Schiff ist gesunken: Dicht am Ufer rettet sich die Mannschaft verletzt an Land, sonst ertrinkt sie.</summary>
        void Founder(Entity b, int by)
        {
            int i = 0; foreach (var u in b.Crew)
            {
                u.X = u.PX = b.X; u.Y = u.PY = b.Y;
                if (!Players[u.Owner].Defeated && !u.Dead && Shore(b.X >> 10, b.Y >> 10, 0, b.X >> 10, b.Y >> 10, out int x, out int y)) { Leave(u, x * One + 512 + SX[i % 4] * 220, y * One + 512 + SY[i++ % 4] * 220, false); Wound(u, u.MaxHp / 3, by); continue; }
                Kill(u, by); byId.Remove(u.Id);
            }
            b.Crew.Clear();
        }
    }
}
