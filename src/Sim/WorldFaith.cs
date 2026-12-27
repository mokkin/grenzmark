using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Bekehren: Heilkundige reden auf feindliche Leute ein, bis diese die Seite wechseln. Mehrere zugleich sind schneller; wer aufhört, dessen Worte verhallen.
    /// Danach braucht jeder, der daran mitgewirkt hat, eine Zeit der Andacht. Ab den Regeln 7.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>Reichweite der Predigt, mit Inbrunst weiter; Andacht danach in Ticks. Nach Lapse Ticks Stille verhallt, was schon gesagt ist.</summary>
        const int Voice = 6 * One, Farther = 3 * One / 2, Devotion = 800, Lapse = 30;
        public int VoiceOf(int player) => Voice + (Players[player].Has(Tech.Fervor) ? Farther : 0);
        public int DevotionOf(int player) => Players[player].Faction == Faction.Byzantiner ? Devotion * 5 / 8 : Devotion;
        /// <summary>Hört diese Einheit überhaupt zu? Burgherr und Heerführer, Heilkundige, Geschütze, Schiffe und Gebäude nicht.</summary>
        public bool Listens(Entity t) => Setup.Rules > 6 && t != null && t.IsUnit && !t.IsShip && !t.Dead && t.Inside == 0 && t.Owner >= 0 && t.Order != Order.Leave && t.Kind != Kind.Lord && t.Kind != Kind.Healer && ((t.Def.Tags & Tag.Siege) == 0 || t.Kind == Kind.Sapper);
        /// <summary>So viele Ticks muss ein Einzelner ohne Inbrunst auf ihn einreden: Teure Krieger sind schwerer zu überzeugen, mit Standhaftigkeit alle.</summary>
        public int DoubtOf(Entity t) { int d = 70 + Worth(t.Kind) * 11 / 20; return Players[t.Owner].Has(Tech.Resolve) ? d * 8 / 5 : d; }
        /// <summary>Wie weit ist er überzeugt, in Hundertstel Ticks? Verhallt so schnell, wie es kam.</summary>
        int SwayNow(Entity t) => t.Sway == 0 ? 0 : Math.Max(0, t.Sway - Math.Max(0, Tick - t.SwayAt - Lapse) * 100);
        /// <summary>Dasselbe in Prozent, für die Anzeige.</summary>
        public int SwayPercent(Entity t) => t.Sway == 0 || !Listens(t) ? 0 : FMath.Clamp(SwayNow(t) / Math.Max(1, DoubtOf(t)), 0, 100);

        void StepConvert(Entity e)
        {
            var t = Get(e.Target); if (!Listens(t) || !Hostile(e.Owner, t.Owner) || e.Relic != 0) { EndAttack(e); return; }
            int d = DistTo(e.X, e.Y, t), reach = VoiceOf(e.Owner);
            if (d > reach)
            {
                if (e.Auto && (!Allowed(e, t, d) || OnWatch(e)) || Across(e, t)) { EndAttack(e); return; }
                if (Approach(e, t) && !e.PathComplete && ++e.Fails > 40) EndAttack(e); return;
            }
            e.Path = null; if (Tick < e.Devout) { if (e.Auto) EndAttack(e); return; }
            e.Working = true; if (t.Sway == 0 || TeamOf(t.SwayBy) != TeamOf(e.Owner)) { t.Sway = 0; Raise(Ev.Sermon, t.X, t.Y, t.Owner, t.Kind); } else t.Sway = SwayNow(t);
            t.Sway += Players[e.Owner].Has(Tech.Fervor) ? 135 : 100; t.SwayBy = e.Owner; t.SwayAt = Tick; if ((Tick + e.Id) % 16 == 0) Provoke(t, e);
            if (t.Sway >= DoubtOf(t) * 100) Persuade(t, e);
        }
        /// <summary>Wer nichts zu tun hat, wehrt sich gegen den, der auf ihn einredet.</summary>
        void Provoke(Entity t, Entity by)
        {
            if (t.IsMilitary && t.Order == Order.Idle && t.Kind != Kind.Scout && t.Def.Attack > 0 && !(Across(t, by) && !Hits(t, by)) && Allowed(t, by, DistTo(t.X, t.Y, by)) && !(t.Up && !t.Def.Pierce)) AutoAttack(t, by);
        }
        void Persuade(Entity t, Entity by)
        {
            foreach (var u in Units) if (u.Order == Order.Convert && u.Target == t.Id && TeamOf(u.Owner) == TeamOf(by.Owner)) u.Devout = Tick + DevotionOf(u.Owner);
            Players[t.Owner].Losses++; Forget(t); t.Squad = null; t.Watch = Watch.None; t.Ranks = Ranks.None; t.Fled = false; t.Job = Order.Idle; t.Sway = 0; t.Home = t.Partner = 0; if (t.Kind == Kind.TradeCart) t.CarryAmount = 0;
            int old = t.Owner; Own(t, by.Owner); SetOrder(t, Order.Idle, 0, t.X, t.Y); Raise(Ev.Convert, t.X, t.Y, by.Owner, t.Kind, null, old);
        }
        /// <summary>Sucht sich in Rufweite jemanden zum Bekehren, möglichst einen, auf den noch niemand einredet.</summary>
        bool Exhort(Entity e)
        {
            if (Setup.Rules < 7 || Tick < e.Devout || e.Relic != 0) return false; int reach = VoiceOf(e.Owner), far = e.Watch == Watch.Hold || OnWatch(e) ? reach : reach + 2 * One, r = (far >> 12) + 1, cx = e.X >> 12, cy = e.Y >> 12; Entity best = null; int bs = int.MinValue;
            for (int gy = Math.Max(0, cy - r); gy <= Math.Min(cellN - 1, cy + r); gy++) for (int gx = Math.Max(0, cx - r); gx <= Math.Min(cellN - 1, cx + r); gx++)
                    foreach (var u in cells[gy * cellN + gx])
                    {
                        if (!Hostile(e.Owner, u.Owner) || !Listens(u)) continue; int d = DistTo(e.X, e.Y, u); if (d > far || d > reach && (Across(e, u) || !Allowed(e, u, d))) continue;
                        int s = Worth(u.Kind) - Math.Max(0, d - reach) / 16 - d / 64; foreach (var o in Units) if (o != e && o.Order == Order.Convert && o.Target == u.Id && TeamOf(o.Owner) == TeamOf(e.Owner)) s -= 400; if (s > bs || s == bs && u.Id < best.Id) { bs = s; best = u; }
                    }
            if (best == null) return false; AutoAttack(e, best); e.Order = Order.Convert; return true;
        }
    }
}
