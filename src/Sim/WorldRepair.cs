using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Ausbessern von Belagerungsgerät und Geschützen, ab den Regeln 9: Siedler tun es überall von Hand, ein Werkhof bei allem, was in seiner Nähe steht.
    /// Ein ganz zerschossenes Gerät kostet dabei höchstens die Hälfte seines Preises.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>Ticks je Lebenspunkt und Siedler; so nah muss das Gerät am Werkhof stehen.</summary>
        const int PatchTicks = 5; public const int YardRange = 4 * One;
        /// <summary>Abstand, aus dem der Hammer ein Gerät erreicht, und wie weit sich ein Siedler danach nach weiterem umsieht.</summary>
        const int HammerRange = 620, NextEngineRange = 9 * One;

        /// <summary>Gerät, das sich ausbessern lässt: alles auf Rädern, was zur Belagerung dient.</summary>
        public static bool Mendable(Entity t) => t != null && t.IsUnit && Engine(t);
        /// <summary>Kann dieser Siedler das Gerät ausbessern? Auch Verbündeten hilft er.</summary>
        public bool Mends(Entity e, Entity t) => Rules > 8 && e.Kind == Kind.Settler && e.Inside == 0 && Mendable(t) && !t.Dead && t.Inside == 0 && t.Owner >= 0 && TeamOf(t.Owner) == TeamOf(e.Owner) && t.Hp < t.MaxHp;
        /// <summary>Was der nächste Lebenspunkt dieses Geräts von einem Rohstoff kostet: meist nichts, alle paar Punkte eins.</summary>
        int PatchCost(Entity t, in Cost c, int res) => c[res] * (t.Hp + 1) / (2 * t.MaxHp) - c[res] * t.Hp / (2 * t.MaxHp);
        /// <summary>Was es noch kostet, dieses Gerät ganz herzurichten.</summary>
        public Cost Mending(Entity t) { var c = CostOf(t.Owner, t.Kind); int Due(int r) => c[r] / 2 - c[r] * t.Hp / (2 * t.MaxHp); return new Cost(Due(0), Due(1), Due(2), Due(3)); }
        /// <summary>Was diesem Spieler fehlt, um das Gerät weiter auszubessern; -1 = nichts.</summary>
        public int Lacking(Entity t, int player) { var c = CostOf(t.Owner, t.Kind); for (int r = 0; r < 4; r++) if (PatchCost(t, c, r) > Players[player].Stock[r]) return r; return -1; }

        /// <summary>Ein Lebenspunkt mehr auf Kosten dieses Spielers. false: Ihm fehlt das Material.</summary>
        bool Patch(Entity t, int payer)
        {
            if (Lacking(t, payer) >= 0) return false; var c = CostOf(t.Owner, t.Kind); for (int r = 0; r < 4; r++) Players[payer].Stock[r] -= PatchCost(t, c, r); t.Hp++; return true;
        }
        void StepRepair(Entity e)
        {
            var t = Get(e.Target); if (!Mends(e, t)) { NextEngine(e); return; }
            if (DistTo(e.X, e.Y, t) > HammerRange || e.Up || e.Climb > 0) { if (Approach(e, t) && !e.PathComplete && ++e.Fails > 60 && !Onward(e)) SetOrder(e, Order.Idle, 0, e.X, e.Y); return; }
            e.Path = null; e.Working = true; if (++e.WorkAcc < PatchTicks) return; e.WorkAcc = 0;
            if (!Patch(t, e.Owner)) { e.Working = false; e.WorkAcc = PatchTicks; return; }
            if ((Tick / PatchTicks + e.Id) % 4 == 0) Raise(Ev.Chop, t.X, t.Y, e.Owner, Kind.Workshop);
        }
        /// <summary>Fertig: gleich zum nächsten beschädigten Gerät in der Nähe.</summary>
        void NextEngine(Entity e)
        {
            int last = e.Target; if (Onward(e)) return; Entity best = null; int bd = NextEngineRange;
            foreach (var t in Units) { if (t.Id == last || t.Owner != e.Owner || !Mends(e, t) || Nautical && IsleOf(t) != IsleOf(e)) continue; int d = FMath.Dist(e.X, e.Y, t.X, t.Y); if (d < bd) { bd = d; best = t; } }
            if (best != null) SetOrder(e, Order.Repair, best.Id, best.X, best.Y); else SetOrder(e, Order.Idle, 0, e.X, e.Y);
        }
        /// <summary>Der Werkhof bessert aus, was in seiner Nähe steht, das am schwersten beschädigte zuerst, so schnell wie ein Siedler.</summary>
        void Service(Entity b)
        {
            Entity worst = null; int low = 100;
            foreach (var t in Units)
            {
                if (t.Owner != b.Owner || t.Hp >= t.MaxHp || t.Dead || t.Inside != 0 || t.Moving || !Mendable(t) || Tick - t.LastAttackTick < 120 || DistTo(t.X, t.Y, b) > YardRange) continue;
                int share = t.Hp * 100 / t.MaxHp; if (share < low || worst == null) { low = share; worst = t; }
            }
            if (worst == null || !Patch(worst, b.Owner)) return; if (Tick % 40 < PatchTicks) Raise(Ev.Chop, worst.X, worst.Y, worst.Owner, Kind.Workshop);
        }
    }
}
