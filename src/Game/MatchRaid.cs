using System;
using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Überfälle, Sturmglocke und Bekehrung: Tasten, Meldungen, Geräusche.</summary>
    sealed partial class Match
    {
        static readonly Color Dire = new Color(1, .42f, .3f), Glad = new Color(.75f, 1, .7f);
        /// <summary>Bestwert ohne Ende auf dieser Stufe, bevor diese Partie begann.</summary>
        int before; float sermonAt = -99, tollAt = -99;
        /// <summary>Hat diese Partie ohne Ende mehr Wellen abgewehrt als jede zuvor?</summary>
        public bool Record => W.Setup.Raid && W.Setup.Waves == GameSetup.Endless && !Watching && W.Survived > before;

        static readonly string[] Numerals = { "null", "einer", "zwei", "drei", "vier", "fünf", "sechs", "sieben", "acht" };
        void Briefing()
        {
            int s = World.FirstWave(W.Setup.Fury); string when = s == 270 ? "viereinhalb" : Numerals[s / 60];
            Note("Haltet die Burg! Fällt der Burgherr, ist sie verloren." + (W.Tick < 200 ? $" Die erste Welle kommt in {when} Minuten." : ""), Golden);
        }
        /// <summary>Läutet die Sturmglocke oder gibt Entwarnung.</summary>
        public void Toll()
        {
            if (W.Rules < 7 || P.Defeated || Watching) return; bool on = !P.Alarm; if (on && !W.Buildings.Exists(b => b.Built && b.Crew != null && World.Manned(b.Kind) && (b.Owner == Me || W.Shares(b, Me)))) { Denied("Es gibt kein Bauwerk, in dem jemand Schutz fände."); return; }
            Client.Issue(new Command { Type = Cmd.Bell, Arg = (byte)(on ? 1 : 0) });
        }
        /// <summary>Wählt den Burgherrn oder das Haus, in dem er sitzt, und springt hin.</summary>
        public void SeekLord()
        {
            var l = W.Lord; if (l == null || l.Dead) return; var e = l.Inside != 0 ? W.Get(l.Inside) ?? l : l; Selection.Clear(); Selection.Add(e); Rig.JumpTo(e.X * Util.F, e.Y * Util.F); Sound.I.Play(Sfx.Click);
        }
        /// <summary>Holt die Insassen aus diesem Bauwerk, alle eigenen oder nur diesen einen; auch aus dem eines Verbündeten.</summary>
        public void Vacate(Entity b, int who = 0, bool up = false) => Client.Issue(up ? new Command { Type = Cmd.Unload, Ids = new[] { b.Id }, Target = who, Arg = 3, X = b.X, Y = b.Y } : new Command { Type = Cmd.Unload, Ids = new[] { b.Id }, Target = who });

        /// <summary>Sagt, warum ein Heilkundiger hier nichts ausrichtet. true: Außer ihnen ist niemand angesprochen.</summary>
        bool Preach(Entity t)
        {
            var priests = Selection.FindAll(e => e.Kind == Kind.Healer && W.Commands(Me, e)); if (priests.Count == 0 || W.Rules < 7) return false; bool alone = priests.Count == Selection.Count;
            if (!W.Listens(t)) { if (alone) Note(t.IsBuilding ? "Mauern lassen sich nicht bekehren. Heilkundige reden nur auf Leute ein." : t.Kind == Kind.Lord ? "Ein Heerführer lässt sich nicht bekehren." : t.Kind == Kind.Healer ? "Heilkundige lassen sich nicht bekehren." : "Geräte und Schiffe lassen sich nicht bekehren.", Hint); return alone; }
            int wait = int.MaxValue; foreach (var e in priests) wait = Math.Min(wait, (e.Devout - W.Tick + 19) / 20); if (wait > 0) Note(priests.Count == 1 ? $"Der Heilkundige ist noch {wait} Sekunden in Andacht. Dann fängt er an." : $"Die Heilkundigen sind in Andacht. In {wait} Sekunden fängt der erste an.", Hint); return alone;
        }

        /// <summary>Aus welcher Himmelsrichtung, von der Burg aus gesehen.</summary>
        string Whence(float x, float y) { float dx = x - W.KeepX, dy = y - W.KeepY; return World.SideNames[Mathf.Abs(dx) > Mathf.Abs(dy) ? dx > 0 ? 1 : 3 : dy > 0 ? 2 : 0]; }
        void Alarum(SimEvent e, float x, float z, bool seen, bool mine, float vol, float side)
        {
            bool place = e.X != 0 || e.Y != 0; void Hear(Sfx s, float v) => Sound.I.Play(s, v, side, true);
            switch (e.Type)
            {
                case Ev.Herald:
                    if (e.Kind == Kind.Lord) { Note(e.Text, Glad); Sound.I.Play(Sfx.Fanfare, .7f); break; }
                    if (!place) { Note(e.Text, Golden); Sound.I.Play(Sfx.Coins, .8f); break; }
                    Note(e.Text + " (Leertaste)", Hint); Point(x, z); Sound.I.Play(Sfx.Horn, .5f); break;
                case Ev.Onset:
                    Point(x, z); if (e.Text != null) { Note(e.Text + " (Leertaste)", Dire); Sound.I.Play(Sfx.Horn, .95f); Music.I.Fight(.2f); break; }
                    Note($"Sturm auf die Burg aus dem {Whence(x, z)}! (Leertaste)", Dire); Sound.I.Play(Sfx.Horn, .7f); Music.I.Fight(.6f); break;
                case Ev.Repelled: Note(e.Text, Glad); Sound.I.Play(Sfx.Fanfare, .9f); if (W.Setup.Waves == GameSetup.Endless && !Watching) Options.Beat(W.Setup.Fury, W.Survived); break;
                case Ev.Lord:
                    if (!place) { Note(e.Text, Dire); break; }
                    Note(e.Text + " (Leertaste)", Dire); Point(x, z); alarmTime = App.Now; Sound.I.Play(Sfx.Alarm, .9f); break;
                case Ev.Convert:
                    if (seen) { View.Glory(x, z, .7f, 14); Hear(Sfx.Handbell, vol); } string who = Defs.Get(e.Kind).Name; if (mine) { Note($"{who} läuft zu dir über.", Golden); break; }
                    if (e.Other != Me || Watching) break; Note($"{who} ist zu {W.Players[e.Player].Name} übergelaufen! (Leertaste)", Dire); Point(x, z); Sound.I.Play(Sfx.Gloom, .6f); break;
                case Ev.Sermon:
                    if (seen) Hear(Sfx.Sermon, vol * .9f); if (!mine || App.Now - sermonAt < 25) break;
                    sermonAt = App.Now; Note("Ein fremder Heilkundiger redet auf deine Leute ein! (Leertaste)", Dire); Point(x, z); break;
                case Ev.Bell:
                    bool on = e.Kind == Kind.Settler; var tone = on ? Sfx.Tocsin : Sfx.Knell; if (mine) { Sound.I.Play(tone, on ? .8f : .7f); Note(on ? "Die Sturmglocke läutet: Deine Siedler suchen Schutz." : "Entwarnung: Alle gehen wieder an die Arbeit.", on ? Dire : Glad); break; }
                    if (seen) Hear(tone, vol * .7f); if (!on || Watching || W.TeamOf(e.Player) != P.Team || W.Players[e.Player].IsAi || App.Now - tollAt < 20) break; tollAt = App.Now; Note($"{W.Players[e.Player].Name} läutet die Sturmglocke. (Leertaste)", Util.Ink(e.Player)); Point(x, z); break;
            }
        }
    }
}
