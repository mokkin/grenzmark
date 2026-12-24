using System;

namespace Grenzmark.Sim
{
    /// <summary>Wie der Computergegner seine Leute versorgt: Brot, Bier, Steuern.</summary>
    sealed partial class Ai
    {
        /// <summary>Verlassene Werkstätten und Felder der Warenkette wieder besetzen.</summary>
        void Staff()
        {
            if (S.Larder == 0 || danger) return;
            foreach (var b in mine)
            {
                bool shop = b.Def.Crafts, crop = b.Def.Tilled && b.Def.Grows > Res.Silver; if (!b.Built || !shop && !crop || w.WorkerOf(b) != null) continue;
                // Ein volles Lager braucht keinen weiteren Bauern, eine leere Werkstatt keinen Meister
                if (crop ? P.Stock[(int)b.Def.Grows] > 150 : P.Stock[(int)b.Def.In] < World.Batch && b.Amount == 0) continue;
                var u = Builder(b.X, b.Y); if (u != null && !Hiding(u)) Do(Cmd.Gather, u, b.Id);
            }
        }
        /// <summary>
        /// Baut die Warenkette der Reihe nach aus. true: Dafür wird gerade gebaut oder gespart.
        /// </summary>
        bool Provide(int cx, int cy)
        {
            if (S.Larder == 0 || P.Era < 2 || danger) return false; int n = workers.Count;
            bool Next(Kind k, int count, int r)
            {
                if (Count(k) >= count) return false; if (Pending(k)) return true;
                return !w.CanPay(P.Id, w.CostOf(P.Id, k)) || Place(k, cx, cy, r);
            }
            if (n >= 20 && (Next(Kind.Wheat, 1, 4) || Next(Kind.Mill, 1, 5) || Next(Kind.Bakery, 1, 5) || P.Pop > 50 && Next(Kind.Wheat, 2, 4))) return true;
            return S.Larder > 1 && n >= 26 && (Next(Kind.Hopyard, 1, 4) || Next(Kind.Brewery, 1, 5) || Next(Kind.Tavern, 1 + (P.Pop - 1) / 40, 6) || P.Pop > 80 && Next(Kind.Hopyard, 2, 4));
        }
        /// <summary>So viel Steuern, wie die Stimmung verträgt; fehlen noch Leute, bleibt sie lieber so gut, dass welche zuziehen.</summary>
        void Govern()
        {
            if (!S.Learns) return; var s = w.SwayOf(P); int free = 50 + s.Food + s.Bread + s.Beer + s.Marks + s.Grief + s.Crowd, tax = World.TaxMood.Length - 1;
            int floor = free >= World.Joining && workers.Count < Math.Min(S.Workers, World.JoinLimit) && P.Pop < P.PopCap ? World.Joining : 50;
            while (tax > 0 && free + World.TaxMood[tax] < floor) tax--;
            if (tax != P.Tax) w.Execute(new Command { Type = Cmd.Tax, Player = (byte)P.Id, Arg = (byte)tax });
        }
    }
}
