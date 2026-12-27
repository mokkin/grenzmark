using System;
using System.Collections.Generic;
using System.Threading;
using Grenzmark.Sim;

namespace Grenzmark.Net
{
    /// <summary>
    /// Rechnet eine Aufzeichnung nebenher einmal ganz durch, während sie schon läuft. Danach kennt die Zeitleiste alle Gefechte und Wendepunkte,
    /// und jeder Zeitpunkt ist über einen Zwischenstand in einem Augenblick erreicht, auch rückwärts.
    /// </summary>
    public sealed class Chronicle : IDisposable
    {
        public enum What : byte { Era, Fallen, Wonder, Lost, Victory, Wave }
        /// <summary>Wendepunkt einer Partie. X, Y in Feldern, −1 = ohne Ort.</summary>
        public sealed class Note { public int Tick, Player; public What What; public float X = -1, Y = -1; public string Text; }
        /// <summary>Ein Gefecht: von wann bis wann, wo es am heftigsten war und wen es getroffen hat.</summary>
        public sealed class Fight { public int From, To, Dead; public float X, Y; public readonly int[] Lost = new int[GameSetup.MaxPlayers]; internal long SX, SY; internal int Last; }

        /// <summary>Takte je Säule der Zeitleiste.</summary>
        public const int Span = 100; const int Most = 24, Near = 22, Lull = 500, Least = 6;
        public readonly int Length;
        /// <summary>Verluste je Säule; Gebäude zählen dreifach.</summary>
        public readonly int[] Heat;
        /// <summary>Bis zu welchem Takt der Verlauf schon bekannt ist.</summary>
        public int Tick => tick;
        /// <summary>Alles durchgerechnet: Enter führt jetzt an jede Stelle.</summary>
        public bool Ready => ready;
        public IReadOnlyList<Note> Notes => notes; public IReadOnlyList<Fight> Fights => fights;
        /// <summary>Sie passt nicht zu diesen Regeln oder ist beschädigt.</summary>
        public string Fault { get; private set; }

        /// <summary>Was jede Seite bis zu welchem Takt gesehen hatte.</summary>
        public readonly Witness Eyes;

        readonly SaveGame tape; readonly Thread thread; readonly List<Snapshot> stops = new List<Snapshot>(); World world;
        volatile int tick; volatile bool stop, ready; volatile Note[] notes = Array.Empty<Note>(); volatile Fight[] fights = Array.Empty<Fight>();

        /// <param name="size">Kantenlänge der Karte.</param>
        public Chronicle(SaveGame tape, int size)
        {
            this.tape = tape; Length = tape.Turns.Count * Protocol.TicksPerTurn; Heat = new int[Length / Span + 1]; Eyes = new Witness(tape.Setup, size);
            thread = new Thread(Run) { IsBackground = true, Name = "Grenzmark-Chronik", Priority = ThreadPriority.BelowNormal }; thread.Start();
        }
        void Run()
        {
            try
            {
                var w = new World(tape.Setup); var log = new List<Note>(); var open = new List<Fight>(); var all = new List<Fight>(); int every = 1200, next = 0; var era = new int[GameSetup.MaxPlayers]; var out_ = new bool[GameSetup.MaxPlayers]; bool over = false;
                foreach (var p in w.Players) { era[p.Id] = p.Era; out_[p.Id] = p.Defeated; }
                foreach (var turn in tape.Turns)
                {
                    if (stop) return; if (w.Tick % Witness.Glance == 0) Eyes.Look(w);
                    if (w.Tick >= next) { stops.Add(new Snapshot(w)); if (stops.Count > Most) { every *= 2; for (int i = stops.Count - 1; i > 0; i--) if (stops[i].Tick % every != 0) stops.RemoveAt(i); } next = w.Tick - w.Tick % every + every; }
                    for (int i = 0; i < Protocol.TicksPerTurn; i++) { w.Step(i == 0 ? turn : null); foreach (var e in w.Events) See(e); w.Events.Clear(); }
                    foreach (var p in w.Players)
                    {
                        if (!p.Active || p.Raider) continue; if (p.Era != era[p.Id]) { era[p.Id] = p.Era; Add(What.Era, p.Id, $"{p.Name} erreicht die Epoche {Defs.EraNames[p.Era]}."); }
                        if (p.Defeated && !out_[p.Id]) { out_[p.Id] = true; Add(What.Fallen, p.Id, p.Name + " ist besiegt."); }
                    }
                    if (w.Over && !over) { over = true; int by = 0; string who = ""; foreach (var p in w.Players) if (p.Active && p.Team == w.WinnerTeam) { if (who == "") by = p.Id; who += (who == "" ? "" : " und ") + p.Name; } Add(What.Victory, by, !w.Setup.Raid ? "Sieg: " + who + "." : w.WinnerTeam == World.Foe ? "Die Burg ist gefallen." : "Die Burg hat gehalten."); }
                    if (w.Tick % Span < Protocol.TicksPerTurn) for (int i = open.Count - 1; i >= 0; i--) if (w.Tick - open[i].Last > Lull) { Close(open[i]); open.RemoveAt(i); }
                    tick = w.Tick;
                }
                foreach (var f in open) Close(f); Eyes.Look(w); world = w; ready = !stop;

                void Add(What what, int player, string text, int x = -1, int y = -1) { log.Add(new Note { Tick = w.Tick, Player = player, What = what, Text = text, X = x < 0 ? -1 : x / (float)Defs.One, Y = y < 0 ? -1 : y / (float)Defs.One }); notes = log.ToArray(); }
                void See(SimEvent e)
                {
                    if (e.Type == Ev.Onset && e.Text != null) Add(What.Wave, e.Player, e.Text, e.X, e.Y); else if (e.Type == Ev.WonderBegun || e.Type == Ev.WonderDone) Add(What.Wonder, e.Player, e.Text, e.X, e.Y); else if (e.Type == Ev.WonderLost) Add(What.Lost, e.Player, e.Text, e.X, e.Y);
                    int toll = e.Player < 0 ? 0 : e.Type == Ev.Death || e.Type == Ev.Sink ? 1 : e.Type == Ev.Collapse ? 3 : 0; if (toll == 0) return;
                    // Mit der Niederlage fällt alles, was noch steht, auf einen Schlag: Das war kein Gefecht
                    if (w.Players[e.Player].Defeated) return; int at = Math.Min(w.Tick / Span, Heat.Length - 1); Heat[at] += toll; if (e.Type == Ev.Collapse) return;
                    Fight f = null; foreach (var o in open) if (Math.Abs(o.SX / o.Dead - e.X) < Near * Defs.One && Math.Abs(o.SY / o.Dead - e.Y) < Near * Defs.One) { f = o; break; }
                    if (f == null) open.Add(f = new Fight { From = w.Tick }); f.Dead++; f.Lost[e.Player]++; f.SX += e.X; f.SY += e.Y; f.Last = f.To = w.Tick;
                }
                void Close(Fight f) { if (f.Dead < Least) return; f.X = f.SX / f.Dead / (float)Defs.One; f.Y = f.SY / f.Dead / (float)Defs.One; all.Add(f); all.Sort((a, b) => a.From.CompareTo(b.From)); fights = all.ToArray(); }
            }
            catch (Exception e) when (!(e is ThreadInterruptedException)) { Fault = e.Message; }
        }
        /// <summary>
        /// Die Welt, von der aus der gewünschte Takt am schnellsten erreicht ist: die jetzige, wenn sie davor steht und kein Zwischenstand näher liegt, sonst die eigene, zurückgestellt auf den letzten Zwischenstand davor.
        /// </summary>
        public World Enter(int goal, World now)
        {
            if (!ready) return now.Tick <= goal ? now : new World(tape.Setup); var best = stops[0]; foreach (var s in stops) if (s.Tick <= goal) best = s;
            if (now.Tick <= goal && now.Tick >= best.Tick) return now; best.Restore(); world.Events.Clear(); return world;
        }
        public void Dispose() { stop = true; if (thread.IsAlive) thread.Join(2000); stops.Clear(); }
    }
}
