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
                        if (o.Dead || owner >= 0 && o.Owner != owner) continue;
                        int d = FMath.Dist(x, y, o.X, o.Y);
                        if (d < bd || d == bd && best != null && o.Id < best.Id) { bd = d; best = o; }
                    }
            return best;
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
            if (e.Kind == Kind.Deer && (Tick + e.Id) % 6 == 0)
            {
                var t = NearestUnit(e.X, e.Y, 2300);
                if (t != null) Flee(e, t.X, t.Y);
            }
            if (e.X != e.DestX || e.Y != e.DestY)
            {
                if (MoveTo(e, e.DestX, e.DestY) || !e.Moving) Rest(e);
                return;
            }
            // Grasen, ab und zu ein paar Schritte
            if ((Tick + e.Id) % 40 == 0 && rng.Range(0, 5) == 0)
            { e.Auto = false; Head(e, e.HomeX + rng.Range(-3 * One, 3 * One), e.HomeY + rng.Range(-3 * One, 3 * One)); }
        }
        static void Rest(Entity e) { e.DestX = e.X; e.DestY = e.Y; e.Auto = false; }
        void Head(Entity e, int x, int y) { int max = Size * One - One; e.DestX = FMath.Clamp(x, One, max); e.DestY = FMath.Clamp(y, One, max); }

        void Flee(Entity e, int fromX, int fromY)
        {
            int dx = e.X - fromX, dy = e.Y - fromY, d = Math.Max(1, FMath.Dist(0, 0, dx, dy));
            e.Auto = true;      // rennt
            // Nicht aus dem eigenen Revier heraus: am Rand wird ein Haken geschlagen
            if (FMath.Dist(e.X, e.Y, e.HomeX, e.HomeY) > Territory) { int t = dx; dx = -dy; dy = t; if ((long)dx * (e.HomeX - e.X) + (long)dy * (e.HomeY - e.Y) < 0) { dx = -dx; dy = -dy; } }
            Head(e, e.X + (int)((long)dx * 6 * One / d) + rng.Range(-One, One), e.Y + (int)((long)dy * 6 * One / d) + rng.Range(-One, One));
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
            e.Auto = true; MoveTo(e, t.X, t.Y);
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
