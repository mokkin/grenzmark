using System;
using System.Collections.Generic;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Fristen von Wundern und Reliquien, aufsteigende Beträge, Angaben zu Kloster, Karren und Schrein.</summary>
    sealed partial class Hud
    {
        // ------------------------------------------------------------ Fristen
        const float TermW = 452, TermH = 34; int terms;
        Rect TermBox(int i) => new Rect((Ui.W - TermW) / 2, 42 + Below + i * (TermH + 4), TermW, TermH);
        bool OverTerms { get { if (raidH > 0 && RaidBox.Contains(Ui.Mouse)) return true; for (int i = 0; i < terms; i++) if (TermBox(i).Contains(Ui.Mouse)) return true; return false; } }
        static string Clock(int ticks) { int s = Math.Max(0, (ticks + 19) / 20); return $"{s / 60}:{s % 60:00}"; }
        /// <summary>Oben in der Mitte: welche Entscheidung gerade läuft und wie lange noch. Ein Klick springt hin.</summary>
        void Terms()
        {
            terms = 0; if (Raid) { Onslaught(); return; } if (W.Over) return;
            foreach (var b in W.Buildings)
            {
                if (b.Kind != Kind.Wonder || b.Dead || terms > 3) continue; bool own = W.TeamOf(b.Owner) == m.P.Team; string who = b.Owner == m.Me ? "Dein Wunder" : "Wunder von " + W.Players[b.Owner].Name;
                if (b.Built) { if (W.Setup.Glory) Term(b, who, b.Term - W.Tick, World.WonderTicks, Kind.Wonder, own); }
                else if (own) Term(b, who + " im Bau", -1, 1, Kind.Wonder, true); else Term(b, who + " im Bau", -2, 1, Kind.Wonder, false);
            }
            if (W.RelicTeam >= 0 && W.Setup.Glory)
            {
                Entity seat = null; foreach (var r in W.Relics) if (W.Get(r.Inside) is { IsBuilding: true } b) seat = b; if (seat == null) return;
                bool own = W.RelicTeam == m.P.Team; Term(seat, own ? "Alle Reliquien in deiner Hand" : "Alle Reliquien bei " + W.Players[seat.Owner].Name, W.RelicTerm - W.Tick, World.RelicTicks, Kind.Relic, own);
            }
        }
        void Term(Entity at, string text, int left, int all, Kind icon, bool own)
        {
            var r = TermBox(terms++); var team = Util.Team(at.Owner); bool hurry = left >= 0 && left < 1200, hover = Ui.Hover(r); Ui.Panel(r);
            float done = left == -1 ? at.Progress / (float)at.Def.BuildTicks : left < 0 ? 0 : 1 - left / (float)all;
            Ui.Fill_(new Rect(r.x + 3, r.yMax - 6, (r.width - 6), 3), new Color(0, 0, 0, .5f)); Ui.Fill_(new Rect(r.x + 3, r.yMax - 6, (r.width - 6) * done, 3), team.Lerp(Colors.White, .15f));
            Ui.Image(new Rect(r.x + 5, r.y + 1, 30, 30), Icons.Get(icon, icon == Kind.Relic ? -1 : at.Owner, icon == Kind.Relic ? Faction.Boehmen : W.Players[at.Owner].Faction));
            Ui.Label(new Rect(r.x + 42, r.y + 6, 330, 22), text, Ui.Text, hover ? Colors.White : team.Lerp(Colors.White, .55f));
            var tone = !hurry ? Ui.Gold : (own ? Good : Bad).Lerp(Colors.White, .35f + .35f * Mathf.Sin(App.Now * 6));
            if (left != -2) Ui.Label(new Rect(r.xMax - 90, r.y + 6, 80, 22), left == -1 ? $"{100L * at.Progress / at.Def.BuildTicks} %" : Clock(left), Ui.Right, tone);
            if (hover && In.Up(MouseButton.Left)) { m.Rig.JumpTo(at.X * Util.F, at.Y * Util.F); Sound.I.Play(Art.Sfx.Click); }
        }

        // ------------------------------------------------------------ Aufsteigende Beträge
        readonly List<(Vector3 at, string text, Color tint, float since)> floats = new List<(Vector3, string, Color, float)>();
        public void Float(Vector3 at, string text, Color tint) { if (floats.Count > 24) floats.RemoveAt(0); floats.Add((at, text, tint, App.Now)); }
        void Floats()
        {
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                var (at, text, tint, since) = floats[i]; float t = (App.Now - since) / 1.9f; if (t > 1) { floats.RemoveAt(i); continue; }
                if (!m.Rig.Project(at + Vector3.Up * (.7f + t * .8f), out var s)) continue; s /= Ui.Scale; tint.A = Util.Clamp01((1 - t) * 2.5f); float w = Ui.Width(text, Ui.Head);
                Ui.Coin(s + new Vector2(-w / 2 - 8, 1), 8, tint.A); Ui.Shadow(new Rect(s.X - w / 2 + 4, s.Y - 15, w + 12, 30), text, Ui.Head, tint);
            }
        }

        // ------------------------------------------------------------ Auswahl
        string Title(Entity s) => s.Kind == Kind.Lord && W.Players[s.Owner].Raider ? "Heerführer" : s.Kind == Kind.Wonder ? Defs.WonderNames[(int)W.Players[s.Owner].Faction] : s.Def.Name;
        /// <summary>Was Kloster, Wunder, Karren und Träger zu berichten haben.</summary>
        string Tale(Entity s)
        {
            string t = ""; bool own = s.Owner == m.Me;
            if (s.Relic != 0) t += own ? "\nTrägt eine Reliquie. Rechtsklick auf ein Kloster bringt sie dorthin." : "\nTrägt eine Reliquie.";
            if (s.Kind == Kind.Wonder && s.Built && W.Setup.Glory && !W.Over) t += "\nEntscheidet die Partie in " + Clock(s.Term - W.Tick) + (own ? ". Verteidige es!" : ".");
            if (!own) return t;
            if (s.Kind == Kind.Abbey && s.Built)
            {
                int n = W.RelicsIn(s), all = W.Relics.Count, each = World.RelicSilver * (m.P.Has(Tech.Pilgrims) ? 150 : 100) / 100;
                if (all > 0) t += n == 0 ? $"\nHütet noch keine Reliquie. Auf der Karte gibt es {all}." : $"\nHütet {n} von {all} Reliquien: +{n * each} Silber je Minute.";
            }
            if (s.Kind == Kind.Market && s.Built)
            {
                int carts = 0; foreach (var u in W.Units) if (u.Kind == Kind.TradeCart && u.Owner == m.Me && u.Order == Order.Haul && (u.Home == s.Id || u.Partner == s.Id)) carts++;
                Entity best = null; int gain = 0; foreach (var b in W.Buildings) if (b != s && b.Kind == Kind.Market && b.Built && !b.Dead && W.TeamOf(b.Owner) == m.P.Team) { int g = W.TradeGain(s, b); if (g > gain) { gain = g; best = b; } }
                t += best == null ? "\nHandelskarren brauchen einen zweiten Handelsplatz, etwa bei Verbündeten." : $"\nBeste Fahrt: {(best.Owner == m.Me ? "eigener Handelsplatz" : W.Players[best.Owner].Name)}, {gain} Silber." + (carts > 0 ? $"   Karren unterwegs: {carts}" : "");
            }
            if (s.Kind == Kind.TradeCart)
            {
                var home = W.Get(s.Home); var far = W.Get(s.Partner);
                t += s.Order != Order.Haul || home == null || far == null ? "\nSteht still. Rechtsklick auf einen Handelsplatz schickt ihn los." : $"\nFährt {(far.Owner == m.Me ? "zum eigenen Handelsplatz" : "zu " + W.Players[far.Owner].Name)} und zurück: {W.TradeGain(home, far)} Silber je Fahrt.";
            }
            return t;
        }
        /// <summary>Turm, Feste oder Halle eines Verbündeten, in der eigene Leute sitzen: nur diese lassen sich herausholen.</summary>
        void Lodgers(Entity b)
        {
            if (!W.Lodged(m.Me, b)) return; while (cards.Count < 6) cards.Add(null); cards.Add(new Card { Label = "Alle\nheraus", Info = "Deine Leute verlassen das Bauwerk deines Verbündeten. Ein Klick auf ein einzelnes Bild rechts daneben holt nur diesen heraus.", Do = () => { m.Vacate(b); Sound.I.Play(Art.Sfx.Order, .5f); } });
            if (W.Rules > 8 && World.Keeps(b.Kind)) cards.Add(new Card
            {
                Label = "Auf die\nMauer", Enabled = W.Sallies(b) && b.Crew.Exists(c => W.Commands(m.Me, c) && W.ClimbOf(c) != Climb.None), Do = () => { m.Vacate(b, 0, true); Sound.I.Play(Art.Sfx.Order, .5f); },
                Info = W.Sallies(b) ? "Deine Leute treten oben hinaus und verteilen sich auf dem Wehrgang. Zurück geht es mit Rechtsklick auf das Bauwerk, auch von der Mauer aus." : "An dieses Bauwerk schließt keine Mauer an."
            });
        }
        /// <summary>Befehle für Träger und Kloster.</summary>
        void Keeping(List<Entity> sel)
        {
            if (sel.Exists(e => e.Relic != 0)) cards.Add(new Card { Label = "Ab-\nlegen", Info = "Die Reliquie hier auf den Boden stellen.", Do = () => m.Issue(Cmd.Unload, who: e => e.Relic != 0) });
            if (sel[0].Kind == Kind.Abbey && sel.Exists(e => e.Kind == Kind.Abbey && W.RelicsIn(e) > 0)) cards.Add(new Card { Label = "Heraus-\ngeben", Info = "Alle Reliquien aus dem Kloster vor die Tür stellen, damit Heilkundige sie forttragen können. Die Spenden der Pilger enden damit.", Do = () => m.Issue(Cmd.Unload, who: e => e.Kind == Kind.Abbey) });
        }

        /// <summary>Warum die Partie entschieden ist.</summary>
        string Verdict()
        {
            if (!W.Over) return ""; if (Raid) return RaidVerdict(); var all = new List<string>(); foreach (var p in W.Players) if (p.Active && p.Team == W.WinnerTeam) all.Add(p.Name); string who = Match.Listed(all); bool more = all.Count > 1;
            if (W.WonBy == Triumph.Wonder) return $"{who} {(more ? "haben" : "hat")} ein Wunder errichtet und sechs Minuten lang behauptet.";
            if (W.WonBy == Triumph.Relics) return $"{who} {(more ? "haben" : "hat")} alle Reliquien acht Minuten lang gehütet.";
            return W.WonBy == Triumph.Points ? $"{who} {(more ? "haben" : "hat")} die nötigen Siegpunkte erreicht." : who == "" ? "" : $"{who} {(more ? "haben" : "hat")} alle Gegner besiegt.";
        }
        /// <summary>Schreine und Wunder auf der Übersichtskarte.</summary>
        void PaintGlory(Action<int, int, int, Color> dot)
        {
            foreach (var r in W.Relics) if (m.View.Shown(r)) { dot(r.TX, r.TY, 1, new Color(.16f, .1f, .03f)); dot(r.TX, r.TY, 0, new Color(1, .86f, .36f)); }
            bool beat = App.Now % 1.2f < .6f; foreach (var b in W.Buildings) if (b.Kind == Kind.Wonder && !b.Dead) for (int k = -2; k <= b.Size + 1; k++) foreach (var (x, y) in new[] { (k, -2), (k, b.Size + 1), (-2, k), (b.Size + 1, k) }) dot(b.TX + x, b.TY + y, 0, beat || !b.Built ? new Color(1, .84f, .36f) : new Color(1, .97f, .82f));
        }
    }
}
