using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Burgbau: Wehrgänge, Treppen, Sturmleitern, Gräben, Fallgruben und Pech.</summary>
    public sealed partial class World
    {
        /// <summary>Dauer eines Aufstiegs über die Sturmleiter und Brenndauer eines Pechfelds in Ticks.</summary>
        public const int ClimbTicks = 50, BurnTicks = 240;
        internal static readonly int[] SX = { 1, -1, 0, 0 }, SY = { 0, 0, 1, -1 };

        public Climb ClimbOf(Entity e)
        {
            if (!e.IsUnit || (e.Def.Tags & (Tag.Mounted | Tag.Siege | Tag.Ship)) != 0) return Climb.None;
            var c = e.IsMilitary ? Climb.Stairs | Climb.Rope : Climb.Stairs; return (e.Def.Tags & Tag.Infantry) != 0 && Players[e.Owner].Has(Tech.Ladders) ? c | Climb.Ladders : c;
        }
        /// <summary>Nahkämpfer erreichen nur Gegner auf ihrer eigenen Ebene.</summary>
        static bool Reaches(Entity e, Entity t) => !t.IsUnit || e.Def.Pierce || e.Def.Lob || e.Up == t.Up;
        static bool CanFill(Entity e) => e.IsUnit && (e.Def.Tags & (Tag.Mounted | Tag.Siege | Tag.Ship)) == 0 && e.Kind != Kind.Healer;
        /// <summary>Reichweite von oben: Mauer +1,5 Felder, Bastion +2,5.</summary>
        int HeightBonus(Entity e) { var b = Get(Occ[(e.Y >> 10) * Size + (e.X >> 10)]); return b != null && b.Kind == Kind.Bastion ? 2560 : 1536; }
        /// <summary>Liegt am Zielpunkt ein Wehrgang, auf den diese Einheit kann? Tore zählen nicht, dort will man meist hindurch.</summary>
        int WantUp(Entity e, int x, int y)
        {
            int t = (y >> 10) * Size + (x >> 10); if (Deck[t] != 1 || ClimbOf(e) == Climb.None) return 0;
            var b = Get(Occ[t]); return b != null && b.Kind == Kind.Gate ? e.Up ? 1 : 0 : 1;
        }
        bool Free(Entity e, int tx, int ty) => e.Up ? Paths.Treads(tx, ty, TeamOf(e.Owner)) : Ways(e).Passable(tx, ty, TeamOf(e.Owner));

        /// <summary>Anstieg der Treppe: zur Mauer hin, vom freien Feld weg; bei mehreren Mauern auf Wunsch zu einer bestimmten. -1, wenn keine Mauer anliegt.</summary>
        public int StairFacing(int player, int tx, int ty, int wish = -1)
        {
            int best = -1, bs = -1;
            for (int d = 0; d < 4; d++)
            {
                int x = tx + SX[d], y = ty + SY[d], bx = tx - SX[d], by = ty - SY[d]; if (!InMap(x, y) || !InMap(bx, by)) continue;
                var b = Get(Occ[y * Size + x]); if (b == null || !b.Def.Deck || TeamOf(b.Owner) != TeamOf(player)) continue;
                int s = (Block[by * Size + bx] == 0 && Ground[by * Size + bx] != Sim.Ground.Water ? d == wish ? 8 : 4 : 0) + (b.Kind == Kind.Gate ? 0 : 1); if (s > bs) { bs = s; best = d; }
            }
            return best;
        }

        // ------------------------------------------------------------ Auf- und Abstieg
        /// <summary>Schritt zwischen den Ebenen: über die Treppe laufend, durch den Belagerungsturm, sonst an der Sturmleiter oder am Seil. true, sobald er getan ist.</summary>
        bool ChangeLevel(Entity e, int wx, int wy, bool up)
        {
            int tx = wx * One + 512, ty = wy * One + 512, cx = e.X >> 10, cy = e.Y >> 10; if (Paths.Indoors(up ? wx : cx, up ? wy : cy)) return Spiral(e, tx, ty, up);
            if (Paths.Deck(up ? wx : cx, up ? wy : cy) >= 2)
            {
                Glide(e, tx, ty, SpeedOf(e) * 7 / 10);
                if ((e.X >> 10) == wx && (e.Y >> 10) == wy) e.Up = up;
                return e.Up == up && e.X == tx && e.Y == ty;
            }
            // Aufgang: unten das Bodenfeld, dahinter in Richtung d die Mauer
            int from = e.PathPos > 0 ? e.Path[e.PathPos - 1] % Paths.Area : cy * Size + cx, dx = wx - from % Size, dy = wy - from / Size;
            if (Math.Abs(dx) + Math.Abs(dy) != 1) { e.Path = null; e.RepathAt = Tick + 3; return false; }
            int d = dx > 0 ? 0 : dx < 0 ? 1 : dy > 0 ? 2 : 3, foot = up ? from : wy * Size + wx; if (!up) d ^= 1;
            var tower = TowerAt(foot, d, e); int ex = (from % Size) * One + 512 + dx * 440, ey = (from / Size) * One + 512 + dy * 440;
            if (up && tower == null && (ClimbOf(e) & Climb.Ladders) == 0) { e.Climb = 0; e.Path = null; e.RepathAt = Tick + 5; return false; }      // der Turm ist fort
            if (e.Climb == 0)
            {
                // Am Turm steht man hinten an, sonst am Fuß der Leiter. Nah heran genügt, dann geht es einer nach dem anderen
                if (tower != null && up && Paths.Passable(from % Size - dx, from / Size - dy, TeamOf(e.Owner))) { ex = tower.X - dx * 700; ey = tower.Y - dy * 700; }
                bool near = FMath.Dist(e.X, e.Y, ex, ey) < 700 && (tower != null && up || cy * Size + cx == from);
                if (!near) { if (tower != null && up) MoveTo(e, ex, ey); else Glide(e, ex, ey, SpeedOf(e)); return false; }
                if (Tick < free[foot]) return false; free[foot] = Tick + (tower != null ? ExitTicks : up ? LadderGap : RopeGap);
            }
            e.Facing = d;
            if (!up)
            {
                // Hinab: erst übersteigen, dann läuft der Zähler rückwärts bis zum Boden
                e.Up = false; e.Climb = tower != null ? TowerTicks : ClimbTicks; e.X = tower != null ? tower.X : ex + dx * 150; e.Y = tower != null ? tower.Y : ey + dy * 150; e.PX = e.X; e.PY = e.Y; return false;
            }
            if (tower != null)
            {
                // Im Turm über Leitern hinauf und über die Fallbrücke hinaus
                Glide(e, tower.X, tower.Y, SpeedOf(e)); if (e.Climb < TowerTicks - 1) { e.Climb++; return false; }
                if (Tick < tower.NextAttack) { e.Climb = TowerTicks - 1; e.Working = true; return false; }
                tower.NextAttack = Tick + ExitTicks; Cross(e, tower); return false;
            }
            Glide(e, ex, ey, SpeedOf(e)); if (++e.Climb < ClimbTicks) return false;
            e.Climb = 0; e.Up = true; e.X = ex + dx * 150; e.Y = ey + dy * 150; return false;
        }
        /// <summary>Abstand zweier Leute an derselben Leiter und am selben Seil in Ticks.</summary>
        const int LadderGap = 34, RopeGap = 18;
        readonly byte[] queue; readonly int[] free;
        /// <summary>Merkt sich, wo dieser Weg über Leiter, Seil oder Turm führt, damit sich viele auf mehrere Aufgänge verteilen.</summary>
        void Queue(Entity e, int add)
        {
            if (e.Path == null || ClimbOf(e) == Climb.None) return;
            int area = Paths.Area, a = e.PathPos > 0 ? e.Path[e.PathPos - 1] : (e.Y >> 10) * Size + (e.X >> 10) + (e.Up ? area : 0);
            for (int i = e.PathPos; i < e.Path.Count; i++)
            {
                int b = e.Path[i]; if (a >= area != b >= area && Deck[(a >= area ? a : b) - area] == 1) { int t = a >= area ? b : a; queue[t] = (byte)FMath.Clamp(queue[t] + add, 0, 200); }
                a = b;
            }
        }
        void CountQueues() { Array.Clear(queue, 0, queue.Length); foreach (var u in Units) Queue(u, 1); }
        /// <summary>Der angelegte eigene Turm auf diesem Feld, dessen Brücke in Richtung d auf der Mauer liegt.</summary>
        Entity TowerAt(int tile, int d, Entity e)
        {
            if (!Paths.Ramp(tile % Size, tile / Size, d, TeamOf(e.Owner))) return null;
            foreach (var u in Units) if (u.RampAt == tile && !u.Dead) return u; return null;
        }
        void Glide(Entity e, int x, int y, int s)
        {
            int dx = x - e.X, dy = y - e.Y, d = FMath.Dist(0, 0, dx, dy); e.Moving = d > 0; if (d > 0) e.Way = Toward(dx, dy);
            if (d <= s) { e.X = x; e.Y = y; } else { e.X += (int)((long)dx * s / d); e.Y += (int)((long)dy * s / d); }
        }
        /// <summary>Das Bauwerk unter den Füßen ist fort: Wer darauf stand, stürzt ab.</summary>
        void Fallen(Entity b)
        {
            if (!b.Def.Deck && b.Kind != Kind.Stair && !(Rules > 8 && Keeps(b.Kind))) return;
            foreach (var u in Units)
            {
                int x = u.X >> 10, y = u.Y >> 10; if (!u.Up || u.Dead || x < b.TX || y < b.TY || x >= b.TX + b.Size || y >= b.TY + b.Size) continue;
                u.Up = false; u.Climb = 0; u.Path = null; Wound(u, 25, -1);
            }
        }
        /// <summary>Schaden, gegen den keine Rüstung hilft: Sturz, Pfähle, Feuer.</summary>
        void Wound(Entity u, int damage, int by)
        {
            if (u.Dead) return; u.Hp -= damage; Raise(Ev.Attacked, u.X, u.Y, u.Owner, u.Kind); if (LordId != 0) Imperil(u); if (u.Hp <= 0) Kill(u, by);
        }

        // ------------------------------------------------------------ Graben, Falle, Pech
        void Fill(Entity moat, Entity by)
        {
            moat.Hp -= by.Kind == Kind.Settler ? 14 : 11; Raise(Ev.Chop, by.X, by.Y, by.Owner, Kind.Moat); if (moat.Hp <= 0) Kill(moat, by.Owner);
        }
        IEnumerable<Entity> Around(int x, int y, int range)
        {
            int cx = x >> 12, cy = y >> 12;
            for (int gy = Math.Max(0, cy - 1); gy <= Math.Min(cellN - 1, cy + 1); gy++) for (int gx = Math.Max(0, cx - 1); gx <= Math.Min(cellN - 1, cx + 1); gx++)
                    foreach (var u in cells[gy * cellN + gx]) if (!u.Dead && !u.Up && !u.IsShip && u.Inside == 0 && FMath.Dist(u.X, u.Y, x, y) <= range) yield return u;
        }
        /// <summary>Kennt dieses Team die Fallgrube? Eigene immer, fremde nur mit einem Späher in der Nähe.</summary>
        public bool Spotted(Entity trap, int team)
        {
            if (TeamOf(trap.Owner) == team) return true;
            foreach (var u in Units) if (u.Kind == Kind.Scout && !u.Dead && TeamOf(u.Owner) == team && FMath.Dist(u.X, u.Y, trap.X, trap.Y) < 5 * One) return true; return false;
        }
        void StepTrap(Entity b)
        {
            if ((Tick + b.Id) % 3 != 0) return; bool sprung = false; foreach (var u in Around(b.X, b.Y, 480)) if (Hostile(b.Owner, u.Owner) && u.Kind != Kind.Scout) { sprung = true; break; }
            if (!sprung) return;
            foreach (var u in new List<Entity>(Around(b.X, b.Y, 900))) if (Hostile(b.Owner, u.Owner)) Wound(u, (u.Def.Tags & (Tag.Siege | Tag.Mounted)) != 0 ? b.Def.Attack * 3 / 2 : b.Def.Attack, b.Owner);
            Raise(Ev.Trapped, b.X, b.Y, b.Owner, b.Kind); Kill(b, -1);
        }
        public void Light(Entity b) { if (b.Kind == Kind.Pitch && b.Built && !b.Dead && b.Burn == 0) { b.Burn = BurnTicks; Raise(Ev.Fire, b.X, b.Y, b.Owner, b.Kind); } }
        void StepPitch(Entity b)
        {
            if (b.Burn == 0)
            {
                // Von selbst nur, wenn es sich lohnt und jemand mit Feuer in der Nähe ist
                if ((Tick + b.Id) % 10 != 0) return; int here = 0, near = 0;
                foreach (var u in Around(b.X, b.Y, 3 * One)) if (Hostile(b.Owner, u.Owner) && u.Kind != Kind.Scout) { near++; if (FMath.Dist(u.X, u.Y, b.X, b.Y) < 700) here++; }
                if (here > 0 && near >= 3 && HasFire(b)) Light(b); return;
            }
            if (--b.Burn == BurnTicks - 7)
                for (int y = b.TY - 1; y <= b.TY + 1; y++) for (int x = b.TX - 1; x <= b.TX + 1; x++) if (InMap(x, y)) { var o = Get(Occ[y * Size + x]); if (o != null && o != b) Light(o); }
            if (b.Burn % 10 == 0) foreach (var u in new List<Entity>(Around(b.X, b.Y, 700))) Wound(u, (u.Def.Tags & Tag.Siege) != 0 ? b.Def.Attack * 2 : b.Def.Attack, Hostile(b.Owner, u.Owner) ? b.Owner : -1);
            if (b.Burn <= 0) Kill(b, -1);
        }
        bool HasFire(Entity b)
        {
            foreach (var u in Units) if (!u.Dead && u.Def.Pierce && TeamOf(u.Owner) == TeamOf(b.Owner) && FMath.Dist(u.X, u.Y, b.X, b.Y) < 9 * One) return true;
            foreach (var o in Buildings) if (o.Built && !o.Dead && o.Def.Attack > 0 && !o.Def.Work && TeamOf(o.Owner) == TeamOf(b.Owner) && FMath.Dist(o.X, o.Y, b.X, b.Y) < 9 * One) return true;
            return false;
        }
        /// <summary>Brandpfeile: Reichweite des Feuerkorbs, Zusatzschaden gegen Belagerungsgerät und gegen Holzbauten.</summary>
        public const int BrazierRange = 4 * One, FireSiege = 4, FireWood = 3;
        /// <summary>Steht ein eigener oder verbündeter Feuerkorb nah genug, um die Pfeile zu entzünden?</summary>
        public bool Lit(Entity e)
        {
            if (!e.Def.Arrows || !e.Built) return false;
            foreach (var b in Buildings) if (b.Kind == Kind.Brazier && b.Built && !b.Dead && TeamOf(b.Owner) == TeamOf(e.Owner) && DistTo(b.X, b.Y, e) <= BrazierRange) return true; return false;
        }
        void Scorch(Projectile p, Entity t)
        {
            // Pech fängt Feuer: fremdes immer, eigenes nur, wenn darauf gezielt wurde
            int x = p.X1 >> 10, y = p.Y1 >> 10; var b = InMap(x, y) ? Get(Occ[y * Size + x]) : null; if (b != null && b.Kind == Kind.Pitch && (b == t || Hostile(p.Owner, b.Owner))) Light(b);
            if (t == null || t.Dead || t.Def.Work || !((t.Def.Tags & Tag.Siege) != 0 || t.Def.Wooden)) return;
            t.Hp -= t.IsUnit ? FireSiege : FireWood; if (t.Hp <= 0) Kill(t, p.Owner);
        }
        void Pour(Entity b, Entity t)
        {
            foreach (var u in new List<Entity>(Around(t.X, t.Y, b.Def.Splash))) if (Hostile(b.Owner, u.Owner)) Wound(u, b.Def.Attack, b.Owner);
            Raise(Ev.Pour, t.X, t.Y, b.Owner, b.Kind);
        }

        bool Portal(int x, int y) { var b = Get(Occ[y * Size + x]); return b != null && b.Kind == Kind.Gate; }
        /// <summary>Freie Plätze auf dem Wehrgang rund um ein Mauerstück, der Mauer folgend, auch durch die Türme dieses Teams hindurch.</summary>
        List<(int, int)> DeckSpots(int tx, int ty, int count, int team)
        {
            var l = new List<(int, int)> { (tx, ty) }; var seen = new HashSet<int> { ty * Size + tx }; int gates = 0;
            for (int i = 0; i < l.Count && l.Count - gates < count; i++)
                for (int d = 0; d < 4; d++) { int x = l[i].Item1 + SX[d], y = l[i].Item2 + SY[d]; bool keep = Paths.Indoors(x, y); if ((keep ? Paths.Treads(x, y, team) : Paths.Deck(x, y) == 1) && seen.Add(y * Size + x)) { l.Add((x, y)); if (keep || Rules > 1 && Portal(x, y)) gates++; } }
            // Auf Toren wartet niemand: Wer dorthin soll, bliebe unten in der Durchfahrt stehen. Auch im Turm nicht, der ist nur Durchgang
            if (gates > 0 && gates < l.Count) l.RemoveAll(s => Portal(s.Item1, s.Item2) || Paths.Indoors(s.Item1, s.Item2)); return l;
        }
    }
}
