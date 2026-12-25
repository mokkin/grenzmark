using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Wildtiere und Schafe. Sie gehören niemandem; Siedler erlegen sie und sammeln danach die Nahrung ein.
    /// Hp > 0: lebt und läuft umher. Hp = 0: liegt als Vorrat (Amount) am Boden.
    /// </summary>
    public sealed partial class World
    {
        public readonly List<Entity> Animals = new List<Entity>();
        const int HuntRange = 3300, HuntDamage = 8, HuntCooldown = 32, Territory = 13 * One;

        internal void AddAnimal(Kind k, int tx, int ty)
        {
            var e = NewEntity(k, -1, tx * One + One / 2, ty * One + One / 2);
            e.TX = tx; e.TY = ty; e.Amount = e.Def.Food;
            Animals.Add(e);
        }

        /// <summary>Nächste Einheit im Umkreis, wahlweise nur von einem Spieler.</summary>
        Entity NearestUnit(int x, int y, int range, int owner = -1)
        {
            Entity best = null; int bd = range, r = (range >> 12) + 1, cx = x >> 12, cy = y >> 12;
            for (int gy = Math.Max(0, cy - r); gy <= Math.Min(cellN - 1, cy + r); gy++)
                for (int gx = Math.Max(0, cx - r); gx <= Math.Min(cellN - 1, cx + r); gx++)
                    foreach (var o in cells[gy * cellN + gx])
                    {
                        if (o.Dead || o.IsShip || o.Inside != 0 || owner >= 0 && o.Owner != owner) continue;
                        int d = FMath.Dist(x, y, o.X, o.Y);
                        if (d < bd || d == bd && best != null && o.Id < best.Id) { bd = d; best = o; }
                    }
            return best;
        }

        /// <summary>Uferstreifen: Wasserfelder samt den angrenzenden. Tiere halten sich davon fern.</summary>
        bool[] shore;
        void MarkShore()
        {
            shore = new bool[Size * Size]; for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) if (Ground[y * Size + x] == Sim.Ground.Water) for (int b = y - 1; b <= y + 1; b++) for (int a = x - 1; a <= x + 1; a++) if (InMap(a, b)) shore[b * Size + a] = true;
        }
        /// <summary>Körperlänge eines Tiers. Zwei Tiere kommen sich nie näher als die halbe Summe.</summary>
        public static int Girth(Kind k) => k == Kind.Deer ? 860 : k == Kind.Boar ? 900 : 640;
        static int Apart(Entity a, Entity b) => (Girth(a.Kind) + Girth(b.Kind)) / 2;
        /// <summary>Wie ungünstig ein Punkt für ein Tier ist: 0 freies Gelände, mehr dicht an Wänden und Bäumen, am Ufer, auf gesperrten Feldern. Niemand geht dorthin, wo es schlechter ist.</summary>
        int Tight(int x, int y)
        {
            int Bad(int a, int b) => Paths.Passable(a >> 10, b >> 10, -1) ? 0 : 1; const int body = 280;
            return Bad(x, y) * 100 + (InMap(x >> 10, y >> 10) && shore[(y >> 10) * Size + (x >> 10)] ? 10 : 0) + Bad(x - body, y - body) + Bad(x + body, y - body) + Bad(x - body, y + body) + Bad(x + body, y + body);
        }
        /// <summary>Führt der gerade Weg dorthin nur über brauchbares Gelände?</summary>
        bool Open(Entity e, int x, int y)
        {
            int now = Tight(e.X, e.Y), steps = FMath.Dist(e.X, e.Y, x, y) / 300 + 1; for (int i = 1; i <= steps; i++) if (Tight(e.X + (int)((long)(x - e.X) * i / steps), e.Y + (int)((long)(y - e.Y) * i / steps)) > now) return false; return true;
        }

        void StepAnimal(Entity e)
        {
            if (e.Hp <= 0)
            {
                // Liegengebliebenes verdirbt langsam
                if ((Tick + e.Id) % 80 == 0 && --e.Amount <= 0) e.Dead = true;
                return;
            }
            if (e.Target != 0) { Charge(e); return; }
            if (!GiveWay(e) && (Tick + e.Id) % 6 == 0 && (e.Kind == Kind.Deer || !e.Auto))
            {
                // Wild flieht vor jedem, Schafe und Schweine machen Platz, wenn ihnen jemand zu nahe kommt
                var t = NearestUnit(e.X, e.Y, e.Kind == Kind.Deer ? 2300 : 700);
                if (t != null && !t.Up) Flee(e, t.X, t.Y, e.Kind == Kind.Deer ? 6 * One : 3 * One / 2);
            }
            if (e.X != e.DestX || e.Y != e.DestY)
            {
                int dx = e.DestX - e.X, dy = e.DestY - e.Y; if (FMath.Dist(0, 0, dx, dy) <= SpeedOf(e) || Tick > e.RepathAt || !Roam(e, dx, dy) && ++e.Fails > 12) Rest(e);
                return;
            }
            // Grasen, ab und zu ein paar Schritte; wer einem anderen zu dicht steht, geht beiseite
            if ((Tick + e.Id) % 40 != 0) return;
            if (!Paths.Passable(e.X >> 10, e.Y >> 10, -1)) { Vacate(e); return; }
            bool crowded = false; foreach (var b in Animals) if (b != e && !b.Dead && FMath.Dist(e.X, e.Y, b.X, b.Y) < Apart(e, b)) crowded = true;
            if (crowded) Stroll(e, e.X, e.Y, 3 * One / 2); else if (rng.Range(0, 5) == 0) Stroll(e, e.HomeX, e.HomeY, 3 * One);
        }
        /// <summary>So weit seitlich von der Körpermitte müssen Vorbeikommende bleiben.</summary>
        static int Berth(Entity e) => 300 + Girth(e.Kind) / 3;
        /// <summary>Seitlicher Abstand des Punkts von der Bahn, auf der u gerade geht; links davon positiv.</summary>
        static int Aside(Entity u, int x, int y) { int vx = u.X - u.PX, vy = u.Y - u.PY; return (int)(((long)vx * (y - u.Y) - (long)vy * (x - u.X)) / Math.Max(1, FMath.Dist(0, 0, vx, vy))); }
        const int Foresight = 20;       // so viele Takte im Voraus achtet ein Tier auf Herankommende
        readonly List<Entity> walkers = new List<Entity>();
        /// <summary>
        /// Niemand läuft durch ein Tier hindurch: Kommt jemand geradewegs darauf zu, geht es rechtzeitig zur Seite (geradeaus würde ein Pferd es einholen),
        /// und wer trotzdem zu dicht vorbeikommt, zögert, macht einen kleinen Bogen und schiebt es beiseite. Wer dieses Tier jagt, ist ausgenommen. true: jemand ist fast heran.
        /// </summary>
        bool GiveWay(Entity e)
        {
            int berth = Berth(e), cx = e.X >> 12, cy = e.Y >> 12, soon = Foresight, sx = 0, sy = 0; Entity first = null; walkers.Clear();
            for (int gy = Math.Max(0, cy - 1); gy <= Math.Min(cellN - 1, cy + 1); gy++)
                for (int gx = Math.Max(0, cx - 1); gx <= Math.Min(cellN - 1, cx + 1); gx++)
                    foreach (var u in cells[gy * cellN + gx])
                    {
                        if (u.Dead || u.IsShip || u.Inside != 0 || u.Up || u.Climb > 0 || u.Target == e.Id) continue;
                        int rx = e.X - u.X, ry = e.Y - u.Y, d = FMath.Dist(0, 0, rx, ry), body = berth - 80; if (d > 0 && d < body) { sx += rx * (body - d) / d; sy += ry * (body - d) / d; }
                        int vx = u.X - u.PX, vy = u.Y - u.PY, v = FMath.Dist(0, 0, vx, vy); if (v < 12) continue;
                        int ahead = (int)(((long)rx * vx + (long)ry * vy) / v); if (ahead < -300 || ahead > Foresight * v) continue;
                        walkers.Add(u); int side = Aside(u, e.X, e.Y); if (Math.Abs(side) >= berth) continue;
                        if (d < berth + 100 && (u.Def.Tags & Tag.Siege) == 0)
                        {
                            // Es steht direkt davor, vielleicht zwischen anderen eingeklemmt: nur noch Schritt gehen, bis es beiseite ist
                            if (d < body && ahead > 0) { int hx = u.X - vx * 3 / 4, hy = u.Y - vy * 3 / 4; if (Slides(u, hx >> 10, hy >> 10)) { u.X = hx; u.Y = hy; } }
                            int f = Math.Min((berth - Math.Abs(side)) / 5, 45) * (side >= 0 ? 1 : -1), x = u.X + vy * f / v, y = u.Y - vx * f / v;
                            if (Slides(u, x >> 10, u.Y >> 10)) u.X = x; if (Slides(u, u.X >> 10, y >> 10)) u.Y = y;
                        }
                        int t = Math.Max(0, ahead / v); if (t < soon || t == soon && first != null && u.Id < first.Id) { soon = t; first = u; }
                    }
            if (sx != 0 || sy != 0) { int far = FMath.Dist(0, 0, sx, sy); if (far > 60) { sx = sx * 60 / far; sy = sy * 60 / far; } Neighbours(e); if (!Tread(e, sx, sy) && !Tread(e, sx, 0)) Tread(e, 0, sy); }
            if (first == null) return false; bool close = soon < Foresight / 2; if ((Tick + e.Id) % 3 != 0) return close;
            int Room(int x, int y) { int r = berth + 60; foreach (var u in walkers) r = Math.Min(r, Math.Abs(Aside(u, x, y))); return r; }
            if (e.Auto && Room(e.DestX, e.DestY) >= berth - 60) return close;
            // Quer zur Bahn die nächste Stelle suchen, an der alle vorbeikommen
            int wx = first.X - first.PX, wy = first.Y - first.PY, w = Math.Max(1, FMath.Dist(0, 0, wx, wy)), best = Room(e.X, e.Y), bx = 0, by = 0, lean = Aside(first, e.X, e.Y) >= 0 ? 1 : -1; bool found = false;
            for (int k = 1; k <= 5; k++)
                foreach (int s in new[] { lean, -lean })
                {
                    int x = e.X - wy * s * k * berth / (2 * w), y = e.Y + wx * s * k * berth / (2 * w), r = Room(x, y) - k * 40; if (r <= best || !Open(e, x, y)) continue;
                    best = r; bx = x; by = y; found = true;
                }
            if (found) { e.Auto = true; Head(e, bx, by); }
            return close;
        }
        static void Rest(Entity e) { e.DestX = e.X; e.DestY = e.Y; e.Auto = false; }
        void Head(Entity e, int x, int y)
        {
            int max = Size * One - One; e.DestX = FMath.Clamp(x, One, max); e.DestY = FMath.Clamp(y, One, max); e.Fails = 0; e.RepathAt = Tick + 40 + FMath.Dist(e.X, e.Y, e.DestX, e.DestY) * 3 / (2 * Math.Max(1, SpeedOf(e)));
        }
        /// <summary>Gemächlich zu einem freien Fleck in der Nähe, zu dem niemand sonst unterwegs ist.</summary>
        void Stroll(Entity e, int cx, int cy, int range)
        {
            for (int i = 0; i < 4; i++)
            {
                int x = FMath.Clamp(cx + rng.Range(-range, range), One, Size * One - One), y = FMath.Clamp(cy + rng.Range(-range, range), One, Size * One - One); bool free = FMath.Dist(e.X, e.Y, x, y) > One / 2;
                foreach (var b in Animals) if (free && b != e && !b.Dead) { int min = Apart(e, b) + 60; if (FMath.Dist(x, y, b.X, b.Y) < min || b.Hp > 0 && FMath.Dist(x, y, b.DestX, b.DestY) < min) free = false; }
                if (free && Tight(x, y) == 0 && Open(e, x, y)) { e.Auto = false; Head(e, x, y); return; }
            }
        }
        /// <summary>Hier wird gebaut: Das Tier läuft zum nächsten freien Feld, an dem kein anderes steht oder hinwill.</summary>
        void Vacate(Entity e)
        {
            int tx = e.X >> 10, ty = e.Y >> 10;
            for (int r = 1; r < 9; r++)
            {
                int best = int.MaxValue, bx = 0, by = 0;
                for (int b = ty - r; b <= ty + r; b++) for (int a = tx - r; a <= tx + r; a++)
                    {
                        if (Math.Max(Math.Abs(a - tx), Math.Abs(b - ty)) != r || !Paths.Passable(a, b, -1) || shore[b * Size + a]) continue;
                        int x = a * One + One / 2, y = b * One + One / 2, d = FMath.Dist(e.X, e.Y, x, y); if (d >= best) continue; bool free = true;
                        foreach (var o in Animals) if (o != e && !o.Dead && (FMath.Dist(x, y, o.X, o.Y) < Apart(e, o) || o.Hp > 0 && FMath.Dist(x, y, o.DestX, o.DestY) < Apart(e, o))) { free = false; break; }
                        if (free) { best = d; bx = x; by = y; }
                    }
                if (best == int.MaxValue) continue; e.HomeX = bx; e.HomeY = by; e.Auto = true; Head(e, bx, by); return;
            }
        }
        /// <summary>Weg von (fromX, fromY), möglichst geradewegs, sonst schräg daran vorbei: nicht ins Wasser und nicht gegen Bäume.</summary>
        void Flee(Entity e, int fromX, int fromY, int far = 6 * One)
        {
            int dx = e.X - fromX, dy = e.Y - fromY, d = Math.Max(1, FMath.Dist(0, 0, dx, dy)); if (d == 1) dx = 1;
            // Nicht aus dem eigenen Revier heraus: am Rand wird ein Haken geschlagen
            if (FMath.Dist(e.X, e.Y, e.HomeX, e.HomeY) > Territory) { int t = dx; dx = -dy; dy = t; if ((long)dx * (e.HomeX - e.X) + (long)dy * (e.HomeY - e.Y) < 0) { dx = -dx; dy = -dy; } }
            int gx = dx, gy = dy, probe = Math.Min(far, 5 * One / 2);
            foreach (int turn in new[] { 0, 1, 7, 2, 6, 3, 5 })
            {
                // Achteldrehungen
                long rx = dx, ry = dy; for (int i = 0; i < turn; i++) { long q = (rx - ry) * 724 / 1024; ry = (rx + ry) * 724 / 1024; rx = q; }
                if (!Open(e, e.X + (int)(rx * probe / d), e.Y + (int)(ry * probe / d))) continue; gx = (int)rx; gy = (int)ry; break;
            }
            e.Auto = true;      // rennt
            Head(e, e.X + (int)((long)gx * far / d) + rng.Range(-far / 6, far / 6), e.Y + (int)((long)gy * far / d) + rng.Range(-far / 6, far / 6));
        }

        readonly List<Entity> near = new List<Entity>();
        void Neighbours(Entity e) { near.Clear(); foreach (var b in Animals) if (b != e && !b.Dead && Math.Abs(b.X - e.X) <= 2200 && Math.Abs(b.Y - e.Y) <= 2200) near.Add(b); }
        /// <summary>Ein Schritt in Richtung (dx, dy), in weichem Bogen um andere Tiere herum. false: kein Durchkommen.</summary>
        bool Roam(Entity e, int dx, int dy)
        {
            int d = FMath.Dist(0, 0, dx, dy), speed = Math.Min(d, SpeedOf(e)); if (d == 0) return false; Neighbours(e);
            long ux = (long)dx * One / d, uy = (long)dy * One / d, sx = ux, sy = uy;
            foreach (var b in near)
            {
                int rx = b.X - e.X, ry = b.Y - e.Y;
                int r = FMath.Dist(0, 0, rx, ry), min = Apart(e, b), look = min + (e.Auto ? 1200 : 600); if (r == 0 || r >= look) continue;
                long ahead = (ux * rx + uy * ry) / r; if (ahead <= 0) continue;
                // Je näher, desto stärker zur Seite; beide weichen nach rechts aus, wenn sie einander entgegenkommen
                long push = Math.Min(12 * One, (long)(look - r) * 160 / Math.Max(20, r - min)) * ahead / One, side = ux * ry - uy * rx >= 0 ? -1 : 1; sx -= uy * side * push / One; sy += ux * side * push / One;
            }
            int len = FMath.Dist(0, 0, (int)sx, (int)sy); if (len == 0) return false; int mx = (int)(sx * speed / len), my = (int)(sy * speed / len);
            return Tread(e, mx, my) || Tread(e, mx, 0) || Tread(e, 0, my);
        }
        bool Tread(Entity e, int mx, int my)
        {
            if (mx == 0 && my == 0) return false; int x = e.X + mx, y = e.Y + my;
            foreach (var b in near) { int then = FMath.Dist(x, y, b.X, b.Y); if (then < Apart(e, b) - 30 && then < FMath.Dist(e.X, e.Y, b.X, b.Y)) return false; }
            if (Tight(x, y) > Tight(e.X, e.Y)) return false;
            e.X = x; e.Y = y; e.Moving = true; return true;
        }

        /// <summary>Gereiztes Wildschwein.</summary>
        void Charge(Entity e)
        {
            var t = Get(e.Target);
            if (t == null || t.Dead || FMath.Dist(e.X, e.Y, e.HomeX, e.HomeY) > Territory || ++e.Fails > 400) { e.Target = 0; e.Fails = 0; e.Auto = false; Head(e, e.HomeX, e.HomeY); return; }
            if (DistTo(e.X, e.Y, t) <= e.Def.Range)
            {
                if (Tick < e.NextAttack) return;
                e.NextAttack = Tick + e.Def.Cooldown; e.LastAttackTick = Tick;
                Hurt(t, e.Def.Attack, false, e.Def, -1, null); Raise(Ev.Hit, e.X, e.Y, -1, e.Kind);
                return;
            }
            e.Auto = true; Roam(e, t.X - e.X, t.Y - e.Y);
        }

        void HurtAnimal(Entity e, int damage, int by, Entity hunter)
        {
            if (e.Hp <= 0 || e.Dead) return;
            e.Hp = Math.Max(0, e.Hp - damage);
            if (e.Hp == 0) { e.Target = 0; Rest(e); Raise(Ev.Death, e.X, e.Y, -1, e.Kind); return; }
            hunter ??= NearestUnit(e.X, e.Y, 7 * One, by);
            if (hunter == null) return;
            if (e.Kind == Kind.Boar) { if (e.Target == 0) { e.Target = hunter.Id; e.Fails = 0; } }
            else
                foreach (var o in Animals)
                    if (o.Kind == e.Kind && o.Hp > 0 && FMath.Dist(o.X, o.Y, e.X, e.Y) < 5 * One) Flee(o, hunter.X, hunter.Y);
        }

        /// <summary>Siedler jagt ein lebendes Tier. Schafe werden aus der Nähe geschlachtet, Wild mit Wurfspießen erlegt.</summary>
        void StepHunt(Entity e, Entity prey)
        {
            bool tame = prey.Kind == Kind.Sheep; int reach = tame ? TouchRange : HuntRange;
            if (DistTo(e.X, e.Y, prey) > reach)
            {
                if (Approach(e, prey) && !e.PathComplete && ++e.Fails > 30) NextNode(e);
                return;
            }
            e.Path = null;
            if (Tick < e.NextAttack) return;
            e.NextAttack = Tick + HuntCooldown; e.LastAttackTick = Tick; e.Fails = 0;
            if (tame) { HurtAnimal(prey, HuntDamage, e.Owner, e); return; }
            Projectiles.Add(new Projectile { Id = nextId++, X0 = e.X, Y0 = e.Y, X1 = prey.X, Y1 = prey.Y, Target = prey.Id, Owner = e.Owner, Born = Tick, Lands = Tick + 2 + DistTo(e.X, e.Y, prey) / 480, Damage = HuntDamage, Source = Kind.Settler });
            Raise(Ev.Shot, e.X, e.Y, e.Owner, e.Kind);
        }
    }
}
