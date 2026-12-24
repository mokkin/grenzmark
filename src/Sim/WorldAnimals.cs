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
                        if (o.Dead || o.Inside != 0 || owner >= 0 && o.Owner != owner) continue;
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
            if ((Tick + e.Id) % 6 == 0 && (e.Kind == Kind.Deer || !e.Auto))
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
            bool crowded = false; foreach (var b in Animals) if (b != e && !b.Dead && FMath.Dist(e.X, e.Y, b.X, b.Y) < Apart(e, b)) crowded = true;
            if (crowded) Stroll(e, e.X, e.Y, 3 * One / 2); else if (rng.Range(0, 5) == 0) Stroll(e, e.HomeX, e.HomeY, 3 * One);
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
        /// <summary>Ein Schritt in Richtung (dx, dy), in weichem Bogen um andere Tiere herum. false: kein Durchkommen.</summary>
        bool Roam(Entity e, int dx, int dy)
        {
            int d = FMath.Dist(0, 0, dx, dy), speed = Math.Min(d, SpeedOf(e)); if (d == 0) return false; near.Clear();
            long ux = (long)dx * One / d, uy = (long)dy * One / d, sx = ux, sy = uy;
            foreach (var b in Animals)
            {
                int rx = b.X - e.X, ry = b.Y - e.Y; if (b == e || b.Dead || Math.Abs(rx) > 2200 || Math.Abs(ry) > 2200) continue; near.Add(b);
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
