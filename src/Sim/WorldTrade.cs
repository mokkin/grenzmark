using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Handelskarren: Sie laden am fremden Handelsplatz, was der Weg wert ist, und bringen das Silber heim. Ab den Regeln 4.</summary>
    public sealed partial class World
    {
        /// <summary>So lange steht ein Karren an jedem Handelsplatz.</summary>
        const int Loading = 30;
        bool Trades(Entity m) => m != null && !m.Dead && m.Built && m.Kind == Kind.Market;
        /// <summary>
        /// Silber, das eine Fahrt zwischen diesen beiden Handelsplätzen einbringt. Weite Wege lohnen etwas mehr als nur im Verhältnis zur Strecke;
        /// zwischen zwei eigenen gibt es die Hälfte.
        /// </summary>
        public int TradeGain(Entity home, Entity partner)
        {
            int d = FMath.Dist(home.X, home.Y, partner.X, partner.Y) / One, v = d * (d + 160) / 220; if (partner.Owner == home.Owner) v /= 2;
            return Players[home.Owner].Faction == Faction.Byzantiner ? v * 120 / 100 : v;
        }
        /// <summary>Einträglichste Strecke, die der Karren befahren kann. home oder partner können schon feststehen.</summary>
        bool Route(Entity e, ref Entity home, ref Entity partner)
        {
            int land = RegionAt(e.X >> 10, e.Y >> 10); long best = 0; Entity bh = null, bp = null;
            foreach (var h in Buildings)
            {
                if (!Trades(h) || h.Owner != e.Owner || home != null && h != home || !Borders(h.TX, h.TY, h.Size, land)) continue;
                foreach (var p in Buildings)
                {
                    if (!Trades(p) || p == h || TeamOf(p.Owner) != TeamOf(e.Owner) || partner != null && p != partner || !Borders(p.TX, p.TY, p.Size, land)) continue;
                    // Ertrag je Zeit: Weg hin und zurück samt Ladezeit
                    long rate = TradeGain(h, p) * 100000L / (2 * FMath.Dist(h.X, h.Y, p.X, p.Y) / One + 6); if (rate > best) { best = rate; bh = h; bp = p; }
                }
            }
            if (bh == null) return false; home = bh; partner = bp; return true;
        }
        /// <summary>Schickt Karren auf die Strecke zu diesem Handelsplatz, ohne Ziel auf die einträglichste.</summary>
        void Dispatch(List<Entity> group, Entity to)
        {
            foreach (var e in group)
            {
                if (e.Kind != Kind.TradeCart) continue; Entity home = null, partner = to;
                if (!Route(e, ref home, ref partner)) { home = to != null && to.Owner == e.Owner ? to : null; partner = null; if (home == null || !Route(e, ref home, ref partner)) continue; }
                e.Home = home.Id; e.Partner = partner.Id; var first = e.CarryAmount > 0 ? home : partner; SetOrder(e, Order.Haul, first.Id, first.X, first.Y); e.WorkAcc = 0;
            }
        }
        void StepHaul(Entity e)
        {
            var home = Get(e.Home); var far = Get(e.Partner);
            if (!Trades(home) || !Trades(far))
            {
                // Ein Handelsplatz ist gefallen: neue Strecke suchen, eine Ladung wenigstens noch heimbringen
                Entity h = Trades(home) ? home : null, a = h, b = Trades(far) ? far : null;
                if (!Route(e, ref a, ref b)) { a = b = null; if (!Route(e, ref a, ref b)) { a = h; b = null; } }
                if (a == null || b == null && e.CarryAmount == 0) { Strand(e); return; }
                home = a; far = b; e.Home = a.Id; e.Partner = b == null ? 0 : b.Id;
            }
            var to = e.CarryAmount > 0 || far == null ? home : far; if (e.Target != to.Id) { e.Target = to.Id; e.DestX = to.X; e.DestY = to.Y; e.Path = null; e.RepathAt = 0; }
            if (DistTo(e.X, e.Y, to) > TouchRange) { e.WorkAcc = 0; if (Approach(e, to) && !e.PathComplete && ++e.Fails > 60) Strand(e); return; }
            e.Path = null; if (++e.WorkAcc < Loading) return; e.WorkAcc = 0; e.Fails = 0;
            if (to != home) { e.Carry = Res.Silver; e.CarryAmount = Math.Max(1, TradeGain(home, far)); return; }
            if (e.CarryAmount > 0) { Players[e.Owner].Stock[(int)Res.Silver] += e.CarryAmount; Raise(Ev.Coins, e.X, e.Y, e.Owner, Kind.TradeCart, "+" + e.CarryAmount); e.CarryAmount = 0; }
            if (far == null) Strand(e);
        }
        void Strand(Entity e) { SetOrder(e, Order.Idle, 0, e.X, e.Y); e.WorkAcc = 0; Raise(Ev.Info, e.X, e.Y, e.Owner, Kind.TradeCart, "Ein Handelskarren findet keinen Weg zu einem Handelsplatz."); }
        /// <summary>Wer einen Karren überfällt, nimmt die Ladung mit.</summary>
        void Plunder(Entity e, int by) { if (e.Kind == Kind.TradeCart && e.CarryAmount > 0 && Hostile(e.Owner, by)) { Players[by].Stock[(int)Res.Silver] += e.CarryAmount; Raise(Ev.Coins, e.X, e.Y, by, Kind.TradeCart, "+" + e.CarryAmount); } }

        // ------------------------------------------------------------ Hilfslieferungen
        /// <summary>Was von einer Lieferung an Verbündete unterwegs verloren geht, in Prozent.</summary>
        public int AidLoss(int player) => Players[player].Has(Tech.Caravan) ? 10 : 20;
        /// <summary>Kann dieser Spieler jenem etwas schicken? Beide im selben Team, und der Absender braucht einen Handelsplatz.</summary>
        public bool CanAid(int from, int to) => from != to && to >= 0 && to < Players.Length && Players[to].Active && !Players[to].Defeated && TeamOf(from) == TeamOf(to) && Buildings.Exists(b => b.Owner == from && Trades(b));
        /// <summary>Schickt Rohstoffe an einen Verbündeten, höchstens so viel, wie da ist.</summary>
        void Tribute(Player p, int to, int res, int amount)
        {
            if (res > (int)Res.Silver || !CanAid(p.Id, to)) return; amount = Math.Min(amount, p.Stock[res]); if (amount <= 0) return;
            int got = Math.Max(1, amount * (100 - AidLoss(p.Id)) / 100); p.Stock[res] -= amount; Players[to].Stock[res] += got; var q = Players[to]; Raise(Ev.Aid, q.StartX * One, q.StartY * One, to, Kind.None, $"{p.Name} schickt dir {got} {Defs.ResNames[res]}.");
        }
    }
}
