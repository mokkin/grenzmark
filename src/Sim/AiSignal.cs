using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Der Computer als Verbündeter: Er folgt den Zeichen auf der Karte, sagt, ob er kommt, und ruft selbst um Hilfe. Ab den Regeln 8.</summary>
    sealed partial class Ai
    {
        /// <summary>Dem folgt er gerade, und bis wann; das letzte Zeichen, das er kennt, und das letzte, nach dem er sein Heer schon losgeschickt hat; wann er selbst zuletzt um Hilfe rief.</summary>
        Beacon call; int until, heard, sent, pleaded;
        /// <summary>Haufen, gegen den ein Verbündeter zum Ausfall ruft.</summary>
        int dare;

        /// <summary>Hat ihm ein Verbündeter etwas gezeigt?</summary>
        void Heed()
        {
            if (w.Setup.Rules < 8) return; Beacon last = null; foreach (var b in w.Beacons) if (b.Id > heard) { heard = b.Id; if (b.By != P.Id && w.TeamOf(b.By) == P.Team && w.Tick - b.At <= World.BeaconLife) last = b; }
            if (last != null) w.Answer(P, last, Raid ? Brace(last) : Reply(last)); if (call != null && w.Tick >= until) call = null; if (call == null) { dare = 0; return; }
            if (Raid || call.What != Plea.Strike) return;
            // Bis das Ziel gefallen ist, gilt es wie ein gegnerisches Wunder: Alles andere wartet
            var t = w.Get(call.Target); if (t == null || t.Dead || w.TeamOf(t.Owner) == P.Team) call = null; else if (!urgent && Walkable(t)) { menace = t; urgent = true; }
        }
        /// <summary>So viele Leute braucht der nächste Feldzug; ist es eilig, genügen weniger.</summary>
        int Strength(bool hurry) { int n = Math.Min(S.Wave + wave * S.Growth, Math.Min(40, S.Army - 2)); return hurry ? Math.Min(n, Math.Max(6, n / 2)) : n; }

        /// <summary>Freie Partie: Folgt er dem Zeichen?</summary>
        string Reply(Beacon b)
        {
            if (S.Peaceful && b.What != Plea.Aid) return b.What == Plea.Strike ? "Ich ziehe nicht in den Krieg." : "Meine Leute bleiben daheim."; if (Naval && w.IsleAt(b.X >> 10, b.Y >> 10) != isle) return "Zu Fuß kommen meine Leute dort nicht hin.";
            if (danger) return "Ich werde gerade selbst angegriffen."; if (army.Count == 0) return "Ich habe keine Krieger.";
            if (b.What == Plea.Strike) { call = b; until = w.Tick + 6000; return attacking || army.Count >= Strength(true) ? "Ich greife mit an!" : "Mein Heer ist noch zu klein. Ich komme nach, sobald es reicht."; }
            if (treasure != null && FMath.Dist(treasure.X, treasure.Y, b.X, b.Y) > 20 * One) return "Ich muss hüten, was uns den Sieg bringt."; if (attacking && b.What == Plea.Look) return "Mein Heer steht im Feld.";
            call = b; until = w.Tick + (b.What == Plea.Aid ? 1600 : 1200); return b.What == Plea.Aid ? "Ich komme!" : "Ich bringe mein Heer dorthin.";
        }
        /// <summary>Freie Partie: Das Heer zieht dorthin, wo ein Verbündeter es braucht, und bleibt eine Weile; solange dort Feinde stehen, auch länger. true: Das Heer ist vergeben.</summary>
        bool Follow()
        {
            if (call == null || call.What == Plea.Strike) return false; int x = call.X, y = call.Y; bool foe = false; foreach (var u in w.Units) if (!u.Dead && w.Hostile(P.Id, u.Owner) && u.Kind != Kind.Scout && !u.IsShip && FMath.Dist(u.X, u.Y, x, y) < 12 * One) { foe = true; break; }
            if (foe) until = Math.Max(until, Math.Min(w.Tick + 400, call.At + 6000)); bool fresh = sent != call.Id; sent = call.Id; attacking = false; var troop = new List<Entity>();
            foreach (var u in army)
            {
                if (u.Inside != 0 || u.Order == Order.Dock || u.Order == Order.Unload || u.Order == Order.Mine || u.Order == Order.Board || Train(u) || FMath.Dist(u.X, u.Y, x, y) < 7 * One) continue; if (u.Order == Order.Idle || fresh && u.Order != Order.Attack) troop.Add(u);
            }
            March(troop, x, y); return true;
        }

        /// <summary>Überfälle: Er verstärkt die Seite der Burg, auf die jemand zeigt.</summary>
        string Brace(Beacon b)
        {
            int x = b.X >> 10, y = b.Y >> 10; if (army.Count == 0) return "Ich habe keine Krieger."; if (Math.Max(Math.Abs(x - w.KeepX), Math.Abs(y - w.KeepY)) < 7) return danger ? "Meine Leute sind schon da." : "Im Hof ist kein Feind.";
            call = b; until = w.Tick + 1200; dare = 0; if (b.What == Plea.Strike) foreach (var g in w.Bands) if (g.Men.Exists(u => u.Id == b.Target)) dare = g.Id; string side = World.SideNames[SideOf(x, y)];
            return danger ? "Erst werfen wir die Eindringlinge hinaus, dann komme ich." : dare != 0 ? $"Ich verstärke den {side} und halte mich zum Ausfall bereit." : $"Ich verstärke den {side}.";
        }
        /// <summary>Überfälle: Wohin ein Verbündeter ruft, dort erwartet er mehr Feinde als anderswo.</summary>
        void Lean() { if (call == null) return; int all = 0; foreach (int v in press) all += v; press[SideOf(call.X >> 10, call.Y >> 10)] += all + 600; }

        /// <summary>Freie Partie: Ist der Angriff auf die eigene Siedlung zu stark, ruft er die Menschen seiner Seite.</summary>
        void Plead(Entity threat)
        {
            if (w.Setup.Rules < 8 || pleaded != 0 && w.Tick - pleaded < 4800 || !Array.Exists(w.Players, p => p.Active && !p.IsAi && !p.Defeated && p.Team == P.Team)) return; int us = 0, them = 0; foreach (var u in army) us += Power(u);
            foreach (var u in w.Units) if (!u.Dead && u.IsMilitary && u.Owner != P.Id && FMath.Dist(u.X, u.Y, threat.X, threat.Y) < 14 * One) if (w.Hostile(P.Id, u.Owner)) them += Power(u); else if (w.TeamOf(u.Owner) == P.Team) us += Power(u);
            if (them < 700 || them * 4 < us * 5) return; Entity at = null; int bd = int.MaxValue; foreach (var b in mine) { if (Ringwork(b.Kind) || b.Def.Tilled) continue; int d = w.DistTo(threat.X, threat.Y, b); if (d < bd) { bd = d; at = b; } } if (at == null) return; pleaded = w.Tick; w.Plead(P, at);
        }
    }
}
