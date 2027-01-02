using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Besatzung in Wachtürmen, Festen und Markthallen: Schützen schießen von drinnen mit, alle anderen reichen Pfeile zu, Verletzte erholen sich.
    /// Wer drinnen ist, steht nur in der Crew des Gebäudes und kann nicht getroffen werden, solange es steht.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>Prozent, um die jeder Helfer ohne Bogen den Beschuss des Gebäudes beschleunigt; höchstens doppelt so schnell.</summary>
        public const int Loader = 12;
        /// <summary>Gebäude, die sich bemannen lassen.</summary>
        public static bool Manned(Kind k) => k == Kind.Tower || k == Kind.Fortress || k == Kind.Hall;
        /// <summary>In den Turm passt nur Fußvolk, in die Feste auch, wer reitet; Geschütze bleiben draußen.</summary>
        static bool Garrisons(Entity e, Entity b) => b.Built && Suits(e, b);
        static bool Suits(Entity e, Entity b) => e.IsUnit && !e.IsShip && e.Order != Order.Leave && (e.Def.Tags & (Tag.Siege | (b.Kind == Kind.Fortress ? 0 : Tag.Mounted))) == 0;

        /// <summary>Türme, Festen und Hallen stehen auch den Verbündeten offen.</summary>
        public bool Shares(Entity b, int player) => Rules > 6 && Manned(b.Kind) && b.Owner >= 0 && player >= 0 && b.Owner != player && TeamOf(b.Owner) == TeamOf(player);
        /// <summary>Hat dieser Spieler Leute in dem Turm oder der Feste eines Verbündeten?</summary>
        public bool Lodged(int player, Entity b) => Shares(b, player) && b.Crew != null && b.Crew.Exists(c => Commands(player, c));

        /// <summary>Verteilt eine Gruppe auf das gewünschte Bauwerk und, wenn es voll ist, auf weitere eigene in der Nähe.</summary>
        void Garrison(List<Entity> group, Entity into)
        {
            var men = group.FindAll(e => e.Inside == 0); men.Sort((a, b) => { int d = DistTo(a.X, a.Y, into).CompareTo(DistTo(b.X, b.Y, into)); return d != 0 ? d : a.Id.CompareTo(b.Id); });
            var more = Buildings.FindAll(b => b != into && Manned(b.Kind) && !b.Dead && b.Owner == into.Owner && FMath.Dist(b.X, b.Y, into.X, into.Y) < 14 * One); more.Sort((a, b) => { int d = DistTo(into.X, into.Y, a).CompareTo(DistTo(into.X, into.Y, b)); return d != 0 ? d : a.Id.CompareTo(b.Id); }); more.Insert(0, into);
            foreach (var b in more)
            {
                int room = b.Crew == null ? 0 : Room(b); if (room <= 0) continue; bool site = !b.Built; if (site && b != into) continue; foreach (var u in Units) if (u.Order == Order.Board && u.Target == b.Id && !men.Contains(u)) room--;
                for (int i = 0; i < men.Count && room > 0; i++) { var e = men[i]; if (!Boards(e, b) && !(site && Awaits(e, b))) continue; men.RemoveAt(i--); room--; b.Empty = false; if (e.Order != Order.Board || e.Target != b.Id) SetOrder(e, Order.Board, b.Id, b.X, b.Y); }
            }
            // Wer keinen Platz findet, wartet vor der Tür
            men.RemoveAll(e => !Boards(e, into) && !Awaits(e, into)); if (men.Count == 0) return; Doorstep(into, out int rx, out int ry); int team = TeamOf(into.Owner); if (!FindFree(into.TX, into.TY, into.Size, rx, ry, team, out int fx, out int fy)) return;
            var spots = Formation(fx, fy, men.Count, team, men[0].X >> 10, men[0].Y >> 10); for (int i = 0; i < men.Count; i++) SetOrder(men[i], Order.Move, 0, spots[i].Item1 * One + 512, spots[i].Item2 * One + 512);
        }
        /// <summary>Schuss, Erholung und Auszug der Besatzung, einmal je Tick.</summary>
        void StepGarrison(Entity b)
        {
            int healers = 0, helpers = 0; foreach (var c in b.Crew) if (c.Kind == Kind.Healer) healers += Players[c.Owner].Faction == Faction.Byzantiner ? 2 : 1; else if (!c.Def.Pierce) helpers++;
            int haste = Math.Min(100, helpers * Loader); if (b.NextAttack - Tick > 1 && (Tick % 100 + 1) * haste / 100 != Tick % 100 * haste / 100) b.NextAttack--;
            bool rest = (Tick + b.Id) % 40 == 0; int far = (b.Size - 1) * One / 2;
            foreach (var c in b.Crew)
            {
                c.X = c.PX = b.X; c.Y = c.PY = b.Y; if (rest) c.Hp = Math.Min(c.MaxHp, c.Hp + 1 + healers);
                if (!c.Def.Pierce || Tick < c.NextAttack || (Tick + c.Id) % 4 != 0) continue;
                var t = NearestEnemyUnit(b.X, b.Y, b.Owner, RangeOf(c) + far, c.Def.MinRange); c.Target = t == null ? 0 : t.Id; if (t == null) continue;
                c.NextAttack = Tick + CooldownOf(c); c.LastAttackTick = Tick; Strike(c, t, DistTo(b.X, b.Y, t));
            }
            if (b.Empty && Tick >= b.Gang) { b.Gang = Tick + 6; var next = b.Crew.Find(c => (b.EmptyOf < 0 || Commands(b.EmptyOf, c)) && !(b.Above && ClimbOf(c) == Climb.None)); if (next == null || !(b.Above ? StepUp(b, next) : StepOut(b, next))) b.Empty = b.Above = false; }
            if (Rules > 6) Dismiss(b);
        }
        /// <summary>Einer tritt vor die Tür und macht dem Nächsten Platz. false, wenn draußen alles versperrt ist.</summary>
        bool StepOut(Entity b, Entity u)
        {
            Doorstep(b, out int rx, out int ry); int team = TeamOf(b.Owner); if (!FindFree(b.TX, b.TY, b.Size, rx, ry, team, out int fx, out int fy, WayOut(b)) && !FindFree(b.TX, b.TY, b.Size, rx, ry, team, out fx, out fy)) return false;
            b.Crew.Remove(u); Leave(u, fx * One + 512, fy * One + 512, false); Outward(b, out int dx, out int dy); var spots = Formation(fx + dx, fy + dy, b.Crew.Count + 1, team); var (x, y) = spots[b.Crew.Count]; SetOrder(u, Order.Move, 0, x * One + 512, y * One + 512); return true;
        }
    }
}
