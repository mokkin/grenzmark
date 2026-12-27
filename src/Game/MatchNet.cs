using System;
using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Net;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Zu mehreren im Netz: anhalten und weiterspielen, melden, was mit den anderen geschieht, und den Verbündeten etwas auf der Karte zeigen.</summary>
    sealed partial class Match
    {
        // ------------------------------------------------------------ Anhalten
        /// <summary>Taste P: Allein steht die eigene Uhr, im Netz die Partie für alle.</summary>
        public void Hold()
        {
            if (Solo) { Client.Paused = !Client.Paused; return; } if (Watching || Client.Seeking || Client.Adrift || W.Over) return; if (P.Defeated && !Client.IsHost) { Denied("Wer ausgeschieden ist, hält die Partie nicht mehr an."); return; }
            if (Client.Halted == Halt.None || Client.GoesIn >= 0) Client.Pause(true); else if (Client.Halted < Halt.Gather || Client.IsHost) Client.Pause(false); else Denied("Wann es weitergeht, entscheidet der Gastgeber.");
        }
        /// <summary>Steht die Partie gerade für alle?</summary>
        public bool Standing => !Solo && !Replay && (Client.Halted != Halt.None || Client.Seeking);
        public string NameOf(int slot) => slot >= 0 && slot < W.Players.Length ? W.Players[slot].Name : "jemand";

        bool newsy, sought; Halt halted; int counted = -1, led = -1; string[] seated = Array.Empty<string>();
        /// <summary>Was sich im Netz geändert hat: Abriss, Halt, Countdown, ein neuer Gastgeber, neue Zuschauer.</summary>
        void News()
        {
            if (Solo || Replay) return; var c = Client; bool first = !newsy; newsy = true;
            if (c.Seeking != sought) { sought = c.Seeking; if (sought && !W.Over) { Note($"Die Verbindung zu {(c.HostSlot >= 0 ? NameOf(c.HostSlot) : "dem Gastgeber")} ist abgerissen.", Dire); Sound.I.Play(Sfx.Gloom, .7f); } }
            if (c.Halted != halted)
            {
                var was = halted; halted = c.Halted; counted = -1; if (!first && !W.Over) switch (halted)
                    {
                        case Halt.None: Note("Es geht weiter.", Colors.White); Sound.I.Play(Sfx.Handbell, .8f); break;
                        case Halt.Asked: if (was == Halt.None) { if (c.HaltedBy >= 0 && c.HaltedBy != c.Slot) Note($"{NameOf(c.HaltedBy)} hat die Partie angehalten.", Util.Team(c.HaltedBy)); Sound.I.Play(Sfx.Bell, .6f); } break;
                        case Halt.Lost: { string who = Names(c.Missing); Note($"Die Verbindung zu {(who == "" ? "einem Mitspieler" : who)} ist abgerissen.", Dire); Sound.I.Play(Sfx.Gloom, .7f); break; }
                    }
            }
            if (c.GoesIn >= 0) { int n = (c.GoesIn + 999) / 1000; if (n != counted && n > 0) Sound.I.Play(Sfx.Click, .8f); counted = n; } else counted = -1;
            if (c.HostSlot != led) { if (!first && led >= 0 && c.HostSlot >= 0) Note(c.HostSlot == c.Slot ? "Du bist jetzt der Gastgeber." : $"{NameOf(c.HostSlot)} ist jetzt der Gastgeber.", Golden); led = c.HostSlot; }
            // Jeder Name zählt so oft, wie er in der Liste steht: Zwei Zuschauer dürfen gleich heißen
            if (ReferenceEquals(seated, c.Audience)) return; var left = new List<string>(seated); foreach (string s in c.Audience) if (!left.Remove(s) && !first && !Live) Note(s + " sieht zu.", Colors.White); seated = c.Audience;
        }
        /// <summary>Alle, deren Bit gesetzt ist: „Anna, Bo und Cem“.</summary>
        public string Names(int bits) { var l = new List<string>(); for (int i = 0; i < W.Players.Length; i++) if ((bits >> i & 1) != 0) l.Add(NameOf(i)); return Listed(l); }
        public static string Listed(List<string> l) => l.Count == 0 ? "" : l.Count == 1 ? l[0] : string.Join(", ", l.GetRange(0, l.Count - 1)) + " und " + l[^1];

        // ------------------------------------------------------------ Zeichen auf der Karte
        /// <summary>Die Maus sucht gerade die Stelle für ein Zeichen.</summary>
        public bool Marking; float markedAt = -9;
        /// <summary>Gibt es jemanden, dem ein Zeichen gelten könnte?</summary>
        public bool Allied => !Watching && W.Setup.Rules > 7 && Array.Exists(W.Players, p => p.Active && p.Id != Me && p.Team == P.Team && !p.Raider && !p.Defeated);
        public void BeginMark()
        {
            if (Watching || W.Over) return; if (P.Defeated) { Denied("Wer ausgeschieden ist, gibt keine Zeichen mehr."); return; } if (W.Setup.Rules < 8) { Denied("In dieser älteren Partie gibt es noch keine Zeichen."); return; }
            if (!Allied) { Denied("Du hast keine Verbündeten, denen du etwas zeigen könntest."); return; } Drop(); Marking = true; Sound.I.Play(Sfx.Click);
        }
        void Pointing(bool over)
        {
            if (Rig.Spinning || over) return; if (In.Down(MouseButton.Right)) { Marking = false; return; } if (!In.Down(MouseButton.Left)) return; var t = Pick(In.Mouse); if (Aim(In.Mouse, t, out var g)) Mark(g, t);
        }
        /// <summary>Gibt den Verbündeten ein Zeichen: an dieser Stelle oder auf diesem Ziel.</summary>
        public void Mark(Vector2 g, Entity t)
        {
            Marking = false; if (App.Now - markedAt < World.BeaconPause / (float)Defs.TicksPerSecond) return; markedAt = App.Now;
            Client.Issue(new Command { Type = Cmd.Signal, Target = t?.Id ?? 0, X = Mathf.Clamp(Fix(g.X), 0, W.Size * Defs.One - 1), Y = Mathf.Clamp(Fix(g.Y), 0, W.Size * Defs.One - 1) }); if (Standing) Note("Das Zeichen erscheint, sobald es weitergeht.", Hint);
        }
        /// <summary>Auf der Übersichtskarte trifft niemand genau: Das nächste Bauwerk oder der nächste Markstein daneben ist gemeint.</summary>
        public void MarkNear(Vector2 g)
        {
            Entity best = null; float near = W.Size * .021f; void Try(Entity e) { if (e.Dead || !View.Shown(e)) return; float d = Mathf.Max(0, (new Vector2(e.X, e.Y) * Util.F - g).Length() - e.Size * .5f); if (d < near) { near = d; best = e; } }
            foreach (var b in W.Buildings) if (!b.Def.Line) Try(b); foreach (var b in W.Markers) Try(b); Mark(g, best);
        }

        /// <summary>Zeichen, die noch zu sehen sind: Ort, wer es gab, was es sagt, seit wann, und wie hoch über dem Boden der Name steht.</summary>
        public readonly List<(Vector2 At, int By, Plea What, float Since, float High)> Flares = new List<(Vector2, int, Plea, float, float)>(); public const float FlareTime = 9;
        static readonly Color[] pleaInk = { new Color(1, .95f, .72f), new Color(1, .5f, .32f), new Color(.6f, .85f, 1) };
        /// <summary>Farbe eines Zeichens: hell für „Seht her“, rot für Angriff, blau für Hilfe.</summary>
        public static Color InkOf(Plea p) => pleaInk[(int)p];
        /// <summary>Ein Zeichen oder die Antwort eines Computers darauf. Es gilt nur der eigenen Seite; wer zusieht, sieht alle.</summary>
        void Signalled(SimEvent e, float x, float z, float side)
        {
            bool own = e.Player == Me && !Watching; if (!Watching && W.TeamOf(e.Player) != P.Team || Watching && !AllSeeing && W.TeamOf(e.Player) != P.Team) return; string who = NameOf(e.Player);
            if (e.Type == Ev.Answer) { Note($"{who} (Team): {e.Text}", Util.Team(e.Player)); if (!Watching) Sound.I.Play(Sfx.Chat, .8f); return; }
            var what = (Plea)e.Other; Flares.RemoveAll(f => f.By == e.Player); var house = W.Buildings.Find(b => b.X == e.X && b.Y == e.Y); Flares.Add((new Vector2(x, z), e.Player, what, App.Now, house == null ? 3.1f : Mathf.Max(3.1f, ModelCache.Height(house, W) + .5f))); View.Flare(new Vector2(x, z), InkOf(what)); Sound.I.Play(Sfx.Signal, own ? .55f : .9f, side * .5f);
            string on = e.Text == null ? "." : ": " + e.Text + "."; if (own) { Note((what == Plea.Strike ? "Du rufst zum Angriff" : what == Plea.Aid ? "Du bittest um Hilfe" : "Du zeigst deinen Verbündeten eine Stelle") + on, InkOf(what)); return; }
            Note(who + (what == Plea.Strike ? " will hier angreifen" : what == Plea.Aid ? " bittet hier um Hilfe" : Watching ? " zeigt eine Stelle" : " zeigt dir eine Stelle") + on + " (Leertaste)", InkOf(what)); alarmTime = App.Now; Point(x, z);
        }
    }
}
