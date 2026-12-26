using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Computergegner: geschlossener Aufmarsch in Formation und Hilfslieferungen an Verbündete. Erst ab den Regeln 5.</summary>
    sealed partial class Ai
    {
        /// <summary>Ab der mittleren Stufe zieht das Heer in Reih und Glied.</summary>
        bool Drilled => w.Setup.Rules > 4 && S.Learns;
        /// <summary>Schickt diese Leute im Angriffsmarsch los, wenn es sich lohnt, als geschlossene Truppe. close: So viele Felder vor dem Ziel gilt keine Ordnung mehr.</summary>
        void March(List<Entity> troop, int x, int y, int close = 14)
        {
            if (troop.Count == 0) return; if (!Drilled) { foreach (var u in troop) Do(Cmd.AttackMove, u, 0, x, y); return; }
            // Reiter und Fußvolk halten nicht denselben Schritt, Geschütze keinen von beiden: Sie kommen für sich nach
            var horse = troop.FindAll(u => (u.Def.Tags & Tag.Mounted) != 0); if (horse.Count > 0 && horse.Count < troop.Count) { March(horse, x, y, close); March(troop.FindAll(u => (u.Def.Tags & Tag.Mounted) == 0), x, y, close); return; }
            var foot = new List<Entity>(); long sx = 0, sy = 0; foreach (var u in troop) if ((u.Def.Tags & Tag.Siege) != 0 && u.Kind != Kind.Sapper) Do(Cmd.AttackMove, u, 0, x, y); else { foot.Add(u); sx += u.X; sy += u.Y; } troop = foot; if (troop.Count == 0) return;
            if (troop.Count < 6 || FMath.Dist((int)(sx / troop.Count), (int)(sy / troop.Count), x, y) < close * Defs.One) { foreach (var u in troop) Do(Cmd.AttackMove, u, 0, x, y); return; }
            var ids = new int[troop.Count]; for (int i = 0; i < ids.Length; i++) ids[i] = troop[i].Id;
            w.Execute(new Command { Type = Cmd.Form, Player = (byte)P.Id, Ids = ids, Arg = (byte)Drill(troop) }); w.Execute(new Command { Type = Cmd.AttackMove, Player = (byte)P.Id, Ids = ids, X = x, Y = y });
        }
        /// <summary>Reiter stoßen im Keil vor, gegen Geschütze zieht man sich auseinander, gegen Reiter nehmen die Spieße die Schützen in die Mitte; sonst in Linie.</summary>
        Ranks Drill(List<Entity> troop)
        {
            int horse = 0, bows = 0; foreach (var u in troop) { if ((u.Def.Tags & Tag.Mounted) != 0) horse++; else if (u.Def.Pierce) bows++; } int all = 0, guns = 0, riders = 0;
            foreach (var u in w.Units) if (u.IsMilitary && !u.IsShip && u.Kind != Kind.Scout && w.Hostile(P.Id, u.Owner)) { all++; if (u.Def.Splash > 0) guns++; if ((u.Def.Tags & Tag.Mounted) != 0) riders++; }
            if (guns > 2) return Ranks.Loose; if (horse * 3 > troop.Count * 2) return Ranks.Wedge; return riders * 2 > all && bows * 2 > troop.Count ? Ranks.Box : Ranks.Line;
        }

        /// <summary>Nächste Hilfslieferung frühestens zu diesem Tick.</summary>
        int nextAid;
        /// <summary>Wer im Überfluss sitzt, hilft einem Verbündeten aus, dem etwas fehlt.</summary>
        void Aid()
        {
            if (!Drilled || danger || w.Tick < nextAid || First(Kind.Market) == null) return; int most = 0, to = -1, res = 0;
            foreach (var q in w.Players) if (w.CanAid(P.Id, q.Id)) for (int i = 0; i < 4; i++) { int over = P.Stock[i] - keep[i] - 1200, lack = 200 - q.Stock[i]; if (over > 0 && lack > most) { most = lack; to = q.Id; res = i; } }
            if (to < 0) return; nextAid = w.Tick + 2400; w.Execute(new Command { Type = Cmd.Tribute, Player = (byte)P.Id, Ids = new int[0], Target = to, Arg = (byte)res, X = 300 });
        }
    }
}
