using System;
using Grenzmark.Art;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Reliquien, Handelskarren und Wunder: Rechtsklick, Meldungen, Geräusche.</summary>
    sealed partial class Match
    {
        static readonly Color Golden = new Color(1, .87f, .5f);
        /// <summary>Rechtsklick auf Reliquie, Kloster oder Handelsplatz. rest = wer danach nur mitgeht. false: Hier gibt es nichts Besonderes zu tun.</summary>
        bool Pious(Entity t, ref Predicate<Entity> rest)
        {
            if (t == null) return false; bool ours = t.Owner >= 0 && W.TeamOf(t.Owner) == P.Team && t.Built;
            if (t.Kind == Kind.Relic)
            {
                if (!Selection.Exists(e => e.Kind == Kind.Healer)) { Note("Reliquien tragen nur Heilkundige. Das Kloster bildet sie aus.", Hint); return false; }
                if (!Selection.Exists(e => e.Kind == Kind.Healer && e.Relic == 0)) { Note("Mehr als eine Reliquie trägt niemand. Bringe die erste ins Kloster.", Hint); return false; }
                if (!W.Buildings.Exists(b => b.Kind == Kind.Abbey && b.Built && W.TeamOf(b.Owner) == P.Team)) Note("Baue ein Kloster, damit die Reliquie einen Platz hat.", Hint);
                // Einer trägt, der Rest der Truppe geleitet ihn
                Bid(Cmd.Assist, t.Id, who: e => e.Kind == Kind.Healer); rest = e => e.IsUnit && e.Kind != Kind.Healer; return true;
            }
            if (ours && t.Kind == Kind.Abbey && Selection.Exists(e => e.Relic != 0)) { Bid(Cmd.Assist, t.Id, who: e => e.Relic != 0); rest = e => e.IsUnit && e.Relic == 0; return true; }
            if (ours && t.Kind == Kind.Market && Selection.Exists(e => e.Kind == Kind.TradeCart))
            {
                if (!W.Buildings.Exists(b => b != t && b.Kind == Kind.Market && b.Built && W.TeamOf(b.Owner) == P.Team)) Note("Zum Handeln braucht es zwei Handelsplätze: deinen und den eines Verbündeten, notfalls einen zweiten eigenen.", Hint);
                Bid(Cmd.Assist, t.Id, who: e => e.Kind == Kind.TradeCart); rest = e => e.IsUnit && e.Kind != Kind.TradeCart; return true;
            }
            return false;
        }

        /// <summary>Handelskarren rumpeln vorbei, im Kloster wird gesungen.</summary>
        void Bustle()
        {
            foreach (var u in W.Units) if (u.Kind == Kind.TradeCart && u.Moving && (W.Tick + u.Id * 23) % 52 == 0 && View.Vision.Visible(u.X, u.Y)) From(u.X, u.Y, Sfx.Cart, .5f);
            if (W.Relics.Count > 0) foreach (var b in W.Buildings) if (b.Kind == Kind.Abbey && b.Built && (W.Tick + b.Id * 41) % 620 == 0 && View.Vision.Visible(b.X, b.Y)) From(b.X, b.Y, W.RelicsIn(b) > 0 ? Sfx.Chant : Sfx.Handbell, .45f);
        }
        void Point(float x, float z) { alarmAt = new Vector2(x, z); hasAlarm = true; }
        /// <summary>Was sich um Reliquien, Wunder und Handel tut.</summary>
        void Tidings(SimEvent e, float x, float z, bool seen, bool mine, float vol, float side)
        {
            void Hear(Sfx s, float v) => Sound.I.Play(s, v, side, true); bool ally = e.Player >= 0 && W.TeamOf(e.Player) == P.Team;
            switch (e.Type)
            {
                case Ev.Relic:
                    if (!seen && !ally) break; Note(e.Text, Util.Team(e.Player).Lerp(Colors.White, .4f)); bool kept = e.Kind == Kind.Abbey;
                    if (kept) { Sound.I.Play(Sfx.Chant, ally ? .7f : vol * .6f, side); if (seen) View.Glory(x, z, 2.2f, 26); } else if (e.Kind == Kind.Healer) { if (ally) Sound.I.Play(Sfx.Handbell, .6f, side); else Hear(Sfx.Handbell, vol); if (seen) View.Glory(x, z, .7f, 12); } else { if (ally) Sound.I.Play(Sfx.Gloom, .5f); if (seen) View.Billow(x, z, .3f); }
                    break;
                case Ev.Glory:
                    bool place = e.X != 0; Note(e.Text + (place ? " (Leertaste)" : ""), Golden); if (place) Point(x, z); Sound.I.Play(place ? Sfx.Peal : Sfx.Bell, place ? .7f : .5f); break;
                case Ev.WonderBegun: Note(e.Text + " (Leertaste)", Golden); Point(x, z); Sound.I.Play(Sfx.Capture, .7f); break;
                case Ev.WonderDone: Note(e.Text + " (Leertaste)", Golden); Point(x, z); Sound.I.Play(Sfx.Peal, .9f); View.Glory(x, z, 4.5f, 60); View.Glory(x, z, 2.5f, 40); break;
                case Ev.WonderLost: Note(e.Text + " (Leertaste)", Golden); Point(x, z); Sound.I.Play(ally ? Sfx.Gloom : Sfx.Capture, .9f); if (vol > 0) { Hear(Sfx.Collapse, vol); Hear(Sfx.CaveIn, vol); Rig.Shake(vol); } View.Billow(x, z, 3.2f); View.Billow(x + 1.4f, z - .9f, 2.4f); View.Billow(x - 1.3f, z + .8f, 2.4f); break;
                case Ev.Herald: case Ev.Onset: case Ev.Repelled: case Ev.Lord: case Ev.Convert: case Ev.Sermon: case Ev.Bell: Alarum(e, x, z, seen, mine, vol, side); break;
                case Ev.Signal: case Ev.Answer: Signalled(e, x, z, side); break;
                case Ev.Aid: if (!mine) break; Note(e.Text, Golden); Sound.I.Play(Sfx.Coins, .8f); break;
                case Ev.Coins: if (!mine) break; Hud.Float(View.Over(x, z, 1.5f), e.Text, new Color(.93f, .95f, 1)); if (vol > 0) Hear(Sfx.Coins, vol * .8f); break;
            }
        }
    }
}
