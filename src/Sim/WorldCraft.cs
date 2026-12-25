using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>
    /// Werkstätten der Warenkette. Ein Siedler je Haus holt die Zutat aus der nächsten Abgabestelle, verarbeitet sie
    /// und trägt die Ware zurück; auf demselben Gang nimmt er gleich neue Zutaten mit.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>Ab so viel Vorrat lohnt sich der Gang zum Lager.</summary>
        public const int Batch = 5;
        /// <summary>So weit sehen sich Überzählige nach einer zweiten Werkstatt gleicher Art um.</summary>
        public const int Nearby = 14 * One;

        /// <summary>Wer auf diesem Feld oder in dieser Werkstatt arbeitet, solange er wirklich dabei ist.</summary>
        public Entity WorkerOf(Entity b)
        {
            var w = Get(b.FieldWorker);
            return w != null && !w.Dead && w.LastNode == b.Id && (w.Order == Order.Gather || w.Order == Order.Return || w.Order == Order.Work || w.Order == Order.Attack && w.Duty != Order.Idle) ? w : null;
        }
        /// <summary>Stellt einen Siedler an einem fertigen Feld oder in einer Werkstatt an. false: kein Arbeitsplatz oder schon besetzt.</summary>
        bool Employ(Entity e, Entity b)
        {
            if (!b.Built || b.Dead || b.Owner != e.Owner || !b.Def.Tilled && !b.Def.Crafts || b.Kind == Kind.Weir != e.IsShip) return false;
            if (b.Def.Tilled) { StartGather(e, b); if (WorkerOf(b) == null) b.FieldWorker = e.Id; return true; }
            var w = WorkerOf(b); if (w != null && w != e) return false;
            SetOrder(e, Order.Work, b.Id, b.X, b.Y); if (e.Carry != b.Def.In && e.Carry != b.Def.Out) e.CarryAmount = 0; if (e.CarryAmount == 0) e.Carry = Res.None;
            e.WorkAcc = 0; e.LastNode = b.Id; e.LastNodeKind = b.Kind; e.NodeX = b.X; e.NodeY = b.Y; b.FieldWorker = e.Id; return true;
        }
        /// <summary>Verteilt eine Gruppe auf den angeklickten Arbeitsplatz und freie gleicher Art in der Nähe; wer keinen findet, bleibt bei dem, was er tut.</summary>
        void Hire(List<Entity> group, Entity b)
        {
            if (!b.Def.Tilled && !b.Def.Crafts || b.Owner != group[0].Owner || !b.Built) return;
            var hands = group.FindAll(e => e.Kind == (b.Kind == Kind.Weir ? Kind.FishingBoat : Kind.Settler)); if (hands.Count == 0) return;
            // Auf dem Feld suchen sich Überzählige selbst das nächste
            if (b.Def.Tilled) { foreach (var e in hands) Employ(e, b); return; }
            var there = WorkerOf(b); if (hands.Contains(there)) hands.Remove(there); else if (there == null) { var best = Closest(hands, b); Employ(best, b); hands.Remove(best); }
            foreach (var o in Buildings) if (hands.Count > 0 && o != b && o.Kind == b.Kind && o.Owner == b.Owner && o.Built && !o.Dead && WorkerOf(o) == null && FMath.Dist(o.X, o.Y, b.X, b.Y) < Nearby) { var e = Closest(hands, o); Employ(e, o); hands.Remove(e); }
        }
        static Entity Closest(List<Entity> l, Entity b) { Entity best = null; int bd = int.MaxValue; foreach (var e in l) { int d = FMath.Dist(e.X, e.Y, b.X, b.Y); if (d < bd) { bd = d; best = e; } } return best; }

        /// <summary>Arbeitsplatz vor der Werkstatt: an der Schauseite, sonst das erste freie Feld ringsum.</summary>
        bool Bench(Entity e, Entity b, out int x, out int y)
        {
            int s = b.Size, team = TeamOf(b.Owner), home = RegionAt(e.X >> 10, e.Y >> 10); x = y = 0;
            for (int i = 0; i < 4 * s; i++)
            {
                // Erst wie bei einem Haus, das nach Süden schaut, dann mit ihm gedreht
                if (i < s) { x = i; y = -1; } else if (i < 2 * s) { x = s; y = i - s; } else if (i < 3 * s) { x = -1; y = i - 2 * s; } else { x = i - 3 * s; y = s; }
                for (int q = Quarters[b.Facing]; q > 0; q--) (x, y) = (s - 1 - y, x); x += b.TX; y += b.TY;
                if (Paths.Passable(x, y, team) && region[y * Size + x] == home) return true;
            }
            return false;
        }
        void StepWork(Entity e)
        {
            var b = Get(e.Target); var w = b == null ? null : WorkerOf(b);
            if (b == null || b.Dead || !b.Built || w != null && w != e) { e.Target = e.LastNode = 0; if (e.CarryAmount > 0) GoReturn(e); else e.Order = Order.Idle; return; }
            b.FieldWorker = e.Id; var d = b.Def; var p = Players[e.Owner]; int cap = CarryCap(e);
            if (e.CarryAmount > 0 && e.Carry == d.Out && (b.Amount == 0 || e.CarryAmount >= cap) || e.CarryAmount == 0 && b.Amount == 0 && p.Stock[(int)d.In] >= Batch)
            {
                var store = NearestDropOff(e.Owner, b.X, b.Y, e); if (store == null) return;
                if (DistTo(e.X, e.Y, store) > TouchRange) { if (Approach(e, store) && ++e.Fails > 3) e.Order = Order.Idle; return; }
                if (e.CarryAmount > 0) Store(e); e.Fails = 0; e.Path = null; e.RepathAt = 0;
                if (b.Amount > 0 || p.Stock[(int)d.In] < Batch) return;
                e.Carry = d.In; e.CarryAmount = Math.Min(cap, p.Stock[(int)d.In]); p.Stock[(int)d.In] -= e.CarryAmount; return;
            }
            // Zurück an den Arbeitsplatz; dort warten, bis genug Zutaten im Lager sind
            if (Bench(e, b, out int x, out int y))
            {
                if (FMath.Dist(e.X, e.Y, x * One + 512, y * One + 512) > 300) { if (Walk(e, x, y, x, y, 0, x * One + 512, y * One + 512, 0) && FMath.Dist(e.X, e.Y, x * One + 512, y * One + 512) > 300 && ++e.Fails > 3) e.Order = Order.Idle; return; }
            }
            else if (DistTo(e.X, e.Y, b) > TouchRange) { if (Approach(e, b) && ++e.Fails > 3) e.Order = Order.Idle; return; }
            e.Fails = 0; if (e.CarryAmount > 0 && e.Carry == d.In) { b.Amount += e.CarryAmount; e.CarryAmount = 0; e.Carry = Res.None; }
            if (b.Amount == 0) return;
            e.Working = true; e.WorkAcc += Vigor(e.Owner);
            if ((Tick + e.Id) % 40 == 0) Raise(Ev.Craft, b.X, b.Y, b.Owner, b.Kind);
            if (e.WorkAcc < d.Craft * 100) return;
            e.WorkAcc -= d.Craft * 100; b.Amount--; e.Carry = d.Out; e.CarryAmount++;
        }
        /// <summary>Legt die Last ins Lager; Computergegner der höchsten Stufe bekommen ihren Zuschlag.</summary>
        void Store(Entity e)
        {
            var p = Players[e.Owner]; if (e.Carry != Res.None) p.Stock[(int)e.Carry] += p.IsAi ? e.CarryAmount * (100 + Skill.Of(p.AiLevel).Bonus) / 100 : e.CarryAmount;
            e.CarryAmount = 0;
        }
    }
}
