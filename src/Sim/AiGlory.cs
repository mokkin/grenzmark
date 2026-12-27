using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Computergegner: Kloster und Reliquien, Handel mit Verbündeten, eigene und fremde Wunder. Erst ab den Regeln 4.</summary>
    sealed partial class Ai
    {
        bool Modern => w.Setup.Rules > 3;
        /// <summary>Heilkundige, die gerade eine Reliquie holen oder tragen, und Handelskarren: Beide gehen das Heer nichts an.</summary>
        readonly List<Entity> bearers = new List<Entity>(), carts = new List<Entity>();
        /// <summary>Was fallen muss, damit nicht ein anderer die Partie gewinnt; was selbst zu hüten ist.</summary>
        Entity menace, treasure;
        /// <summary>Nach vergeblicher Platzsuche ruht der Plan vom eigenen Wunder bis zu diesem Tick.</summary>
        int noRoom;

        /// <summary>Sortiert aus, wer nicht mit dem Heer zieht.</summary>
        bool Aloof(Entity u)
        {
            if (u.Kind == Kind.TradeCart) { carts.Add(u); return true; }
            if (u.Kind == Kind.Healer && (u.Relic != 0 || u.Order == Order.Fetch)) { bearers.Add(u); return true; }
            return false;
        }
        void Omens()
        {
            menace = treasure = null; if (!Modern) return; int bd = int.MaxValue; bool grave = false;
            foreach (var b in w.Buildings)
            {
                if (b.Dead || b.Kind != Kind.Wonder && b.Kind != Kind.Abbey) continue; bool holds = b.Kind == Kind.Abbey && w.RelicTeam >= 0 && w.RelicTeam == w.TeamOf(b.Owner) && w.RelicsIn(b) > 0;
                if (w.TeamOf(b.Owner) == P.Team) { if (b.Kind == Kind.Wonder && b.Built || holds && treasure == null) treasure = b; continue; }
                if (!holds && b.Kind != Kind.Wonder) continue; bool now = holds || b.Built; int d = FMath.Dist(b.X, b.Y, P.StartX * One, P.StartY * One);
                if (now && !grave || now == grave && d < bd) { grave = now; bd = d; menace = b; }
            }
            urgent = grave;
        }
        /// <summary>Die Frist eines Gegners läuft: Jetzt zählt nur noch, sein Wunder oder Kloster einzureißen.</summary>
        bool urgent;

        // ---------------------------------------------------- Reliquien
        int Unclaimed() { int n = 0; foreach (var r in w.Relics) if (r.Inside == 0 && Fetchable(r)) n++; return n; }
        bool Fetchable(Entity r) => (!Naval || w.IsleOf(r) == isle) && w.RegionAt(r.TX, r.TY) == w.RegionAt(P.StartX, P.StartY);
        bool Perilous(Entity r)
        {
            foreach (var b in w.Buildings) if (b.Built && !b.Dead && b.Def.Attack > 0 && !b.Def.Work && w.Hostile(P.Id, b.Owner) && w.DistTo(r.X, r.Y, b) < b.Def.Range + One) return true;
            foreach (var u in w.Units) if (u.IsMilitary && u.Def.Attack > 0 && !u.IsShip && u.Kind != Kind.Scout && w.Hostile(P.Id, u.Owner) && FMath.Dist(u.X, u.Y, r.X, r.Y) < 9 * One) return true;
            return false;
        }
        void Devotion()
        {
            if (!Modern || S.Peaceful || w.Tick / S.Interval % 4 != 0) return; var abbey = First(Kind.Abbey); if (abbey == null) return;
            foreach (var u in bearers) if (u.Relic != 0 && u.Order == Order.Idle) Do(Cmd.Assist, u, abbey.Id);
            if (danger) return;
            foreach (var r in w.Relics)
            {
                if (r.Inside != 0 || !Fetchable(r)) continue; bool sent = false;
                foreach (var u in w.Units) if (u.Order == Order.Fetch && u.Target == r.Id && w.TeamOf(u.Owner) == P.Team) { sent = true; break; }
                if (sent || Perilous(r)) continue; Entity best = null; int bd = int.MaxValue;
                foreach (var u in army) if (u.Kind == Kind.Healer && u.Relic == 0 && u.Inside == 0 && u.Order != Order.Fetch && !u.Up) { int d = FMath.Dist(u.X, u.Y, r.X, r.Y); if (d < bd) { bd = d; best = u; } }
                if (best == null) return; Do(Cmd.Assist, best, r.Id);
            }
        }
        /// <summary>Heilkundige für das Heer, dazu ein paar, solange noch Reliquien herumliegen.</summary>
        void Clergy()
        {
            var abbey = First(Kind.Abbey); if (abbey == null || abbey.Queue.Count > 0) return; int free = Unclaimed(); if (army.Count < (free > 0 ? 5 : 10)) return;
            int c = bearers.Count; foreach (var u in army) if (u.Kind == Kind.Healer) c++; if (c < 2 + Math.Min(2, free) && Spare(w.CostOf(P.Id, Kind.Healer))) Do(Cmd.Train, abbey, 0, 0, 0, (byte)Kind.Healer);
            if (!S.Learns || army.Count <= 9) return; Research(abbey, Tech.Herbs); if (w.RelicsOf(P.Id) > 1) Research(abbey, Tech.Pilgrims); if (w.Setup.Rules > 6 && P.Era > 2 && c > 1 && army.Count > 14) { Research(abbey, Tech.Fervor); if (S.Clever) Research(abbey, Tech.Resolve); }
        }

        // ---------------------------------------------------- Handel
        /// <summary>Gibt es jemanden, mit dem sich zu Land handeln ließe?</summary>
        bool Allied { get { foreach (var q in w.Players) if (q.Active && !q.Defeated && q != P && q.Team == P.Team && (!Naval || w.IsleAt(q.StartX, q.StartY) == isle)) return true; return false; } }
        void Trade()
        {
            if (!Modern || !S.Learns || P.Era < 2 || danger) return; var market = First(Kind.Market); if (market == null) return;
            Entity partner = null; int best = 0, land = w.RegionAt(P.StartX, P.StartY);
            foreach (var m in w.Buildings) if (m.Kind == Kind.Market && m.Built && !m.Dead && m.Owner != P.Id && w.TeamOf(m.Owner) == P.Team && w.Borders(m.TX, m.TY, m.Size, land)) { int g = w.TradeGain(market, m); if (g > best) { best = g; partner = m; } }
            if (partner == null) return;
            foreach (var c in carts) if (c.Order == Order.Idle) Do(Cmd.Assist, c, partner.Id);
            if (carts.Count >= 4) Research(market, Tech.Caravan);
            if (workers.Count >= 20 && carts.Count + market.Queue.Count < (S.Clever ? 10 : 5) && market.Queue.Count == 0 && P.Pop < Defs.MaxPop - 12 && (carts.Count < 4 || Spare(w.CostOf(P.Id, Kind.TradeCart)))) Do(Cmd.Train, market, 0, 0, 0, (byte)Kind.TradeCart);
        }

        /// <summary>Dritte Stufen und Meisterstufen: zuerst, was den meisten Leuten im Heer nützt.</summary>
        void Mastery()
        {
            if (workers.Count > 14) Research(First(Kind.Depot), Tech.Tools3); if (army.Count <= 9) return; int foot = 0, bows = 0, horse = 0, own = 0, siege = 0;
            foreach (var u in army) { var t = World.MasteryOf(u.Def); if (t == Tech.Champions) foot++; else if (t == Tech.Arbalest) bows++; else if (t == Tech.Paladins) horse++; else if (t == Tech.Elite) own++; else if (t == Tech.SiegeCraft) siege++; }
            if (horse + own > 4) Research(First(Kind.Stable), Tech.Barding); if (P.Era < 4) return;
            foreach (var t in new[] { Tech.Blades3, Tech.Armor3, Tech.Arrows3 }) Research(First(Kind.Smithy), t);
            if (foot > 5) Research(First(Kind.Barracks), Tech.Champions); if (bows > 5) Research(First(Kind.Range), Tech.Arbalest); if (horse > 4) Research(First(Kind.Stable), Tech.Paladins); if (own > 5) Research(First(Kind.Fortress), Tech.Elite); if (siege > 2) Research(First(Kind.Workshop), Tech.SiegeCraft);
            if (fleet.Count > 4) Research(First(Kind.Harbor), Tech.Fleet); Research(First(Kind.Barracks), Tech.Levy); if (P.Stock[2] > 500) { Research(First(Kind.Smithy), Tech.Masonry); Research(First(Kind.Smithy), Tech.Masonry2); Research(First(Kind.Fortress), Tech.Keeps); }
        }

        /// <summary>Steht die Feste, oder ist nach einer halben Stunde trotz voller Lager kein Platz dafür?</summary>
        bool Rooted => Raid || Count(Kind.Fortress, true) > 0 || w.Tick > 30 * 1200 && Count(Kind.Fortress) == 0 && P.Stock[0] > 1200 && P.Stock[2] > 600;
        /// <summary>Fehlt für das nächste große Vorhaben eine Sorte, während eine andere überquillt? Dann wird getauscht.</summary>
        bool Barter(out int hi, out int lo)
        {
            hi = lo = 0; for (int i = 1; i < 4; i++) { if (P.Stock[i] - keep[i] > P.Stock[hi] - keep[hi]) hi = i; if (P.Stock[i] - keep[i] < P.Stock[lo] - keep[lo]) lo = i; }
            int over = P.Stock[hi] - keep[hi], under = P.Stock[lo] - keep[lo]; return hi != lo && (over > 600 && under < 0 || over > 1500 && P.Stock[lo] < 600);
        }

        // ---------------------------------------------------- Das eigene Wunder
        /// <summary>
        /// Lohnt es sich, auf ein Wunder zu sparen? Erst wenn die Siedlung steht, das Heer mithält und die Partie lange genug dauert.
        /// </summary>
        bool Aspires => Modern && w.Setup.Glory && S.Learns && !S.Peaceful && P.Era == 4 && !danger && menace == null && w.Tick >= noRoom && w.Tick >= (S.Clever ? 24 : 36) * 1200 && workers.Count >= (S.Clever ? 30 : 22)
            && army.Count >= (S.Clever ? 24 : 16) && army.Count * 10 >= foes * 7 && Rooted && w.WonderOf(P.Id) == null;
        /// <summary>true: Es wird gerade begonnen oder daran gebaut, mehr soll jetzt nicht dazukommen.</summary>
        bool Monument(int cx, int cy)
        {
            var site = w.WonderOf(P.Id); if (site != null && Modern && !site.Built && !danger)
            {
                int on = 0; foreach (var u in workers) if (u.Order == Order.Build && u.Target == site.Id) on++;
                for (int i = 0; i < 3 && on < 14; i++, on++) { var u = Builder(site.X, site.Y); if (u == null) break; Do(Cmd.Assist, u, site.Id); }
            }
            if (!Aspires || !w.CanPay(P.Id, w.CostOf(P.Id, Kind.Wonder))) return false;
            if (Place(Kind.Wonder, cx, cy, 7, 24)) return true; noRoom = w.Tick + 3600; return false;
        }
        /// <summary>Stein und Silber für das Wunder kommen nicht von allein zusammen.</summary>
        /// <summary>Spart auf die nächste Epoche: Dann warten auch neue Siedler.</summary>
        bool Rising => Modern && S.Learns && (P.Era == 2 && S.Era >= 3 || P.Era == 3 && S.Era >= 4 && Rooted) && !danger && army.Count >= 6 && !Storming;
        /// <summary>Der Feind sitzt hinter Mauern, und es fehlt noch an Turm oder Mineuren: Die gehen vor.</summary>
        bool Storming { get { if (S.Storm == 0 || !walled || danger || army.Count < 10) return false; int kit = 0; foreach (var u in army) if (Train(u)) kit++; return kit < 2; } }
        /// <summary>Holz ist das, woran es beim Bauen zuerst fehlt: Liegt anderes auf Halde, gehen die Leute in den Wald. Und ohne Steine kein Turm.</summary>
        void Steer(int[] want)
        {
            if (P.Stock[1] < 150) { want[1] += 8; if (P.Stock[3] > 250) want[3] /= 2; if (P.Stock[0] > 450) want[0] = want[0] * 3 / 4; }
            if (Rising && P.Stock[0] < 700) want[0] += 8;
            if (Count(Kind.Tower) == 0 && P.Stock[2] < 130) want[2] = Math.Max(want[2], 14);
        }
        void Hoard(int[] want)
        {
            if (!Aspires) return; var c = w.CostOf(P.Id, Kind.Wonder); for (int i = 1; i < 4; i++) if (P.Stock[i] < c[i]) want[i] = Math.Max(want[i], i == 2 ? 26 : 24);
        }
    }
}
