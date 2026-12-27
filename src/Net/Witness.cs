using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Grenzmark.Sim;

namespace Grenzmark.Net
{
    /// <summary>
    /// Merkt sich im Lauf einer Partie, was jede Seite schon gesehen hat. So lässt sie sich beim Zusehen aus der Sicht eines jeden zeigen,
    /// und wer einen Verlauf nachrechnet, kennt danach die Gegenden, in denen er schon war.
    /// </summary>
    public sealed class Witness
    {
        /// <summary>So viele Takte liegen zwischen zwei Blicken.</summary>
        public const int Glance = 20;
        readonly ushort[][] known = new ushort[GameSetup.MaxPlayers][]; List<(int Team, Vision Vision)> eyes; readonly List<byte> seen = new List<byte>(); readonly ConcurrentDictionary<int, int> spotted = new ConcurrentDictionary<int, int>();

        /// <param name="size">Kantenlänge der Karte.</param>
        /// <param name="only">Nur diese Seite; −1 = alle.</param>
        public Witness(GameSetup setup, int size, int only = -1)
        {
            foreach (var s in setup.Slots) if (s.Type != SlotType.Closed && s.Type != SlotType.Open && (only < 0 || s.Team == only)) known[s.Team] ??= new ushort[size * size];
        }
        /// <summary>Seit welchem Zeitabschnitt eine Seite jedes Feld der Karte kannte; siehe <see cref="Vision.Take"/>.</summary>
        public ushort[] Known(int team) => known[team];
        /// <summary>Hatte diese Seite das Gebäude bis dahin schon gesehen?</summary>
        public bool Spotted(int team, int building, int tick) => spotted.TryGetValue(building * GameSetup.MaxPlayers + team, out int t) && t <= tick;
        /// <summary>Ein Blick in die Runde. Immer in dieselbe Welt.</summary>
        public void Look(World w)
        {
            if (eyes == null) { eyes = new List<(int, Vision)>(); for (int t = 0; t < known.Length; t++) if (known[t] != null) eyes.Add((t, new Vision(w, t))); }
            foreach (var (t, v) in eyes) { v.Update(); v.Note(known[t]); }
            foreach (var b in w.Buildings) { while (seen.Count <= b.Id) seen.Add(0); foreach (var (t, v) in eyes) if ((seen[b.Id] >> t & 1) == 0 && (w.TeamOf(b.Owner) == t || v.Visible(b))) { seen[b.Id] |= (byte)(1 << t); spotted[b.Id * GameSetup.MaxPlayers + t] = w.Tick; } }
        }
    }
}
