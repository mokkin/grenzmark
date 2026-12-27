using System;
using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Net;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Zusehen: eine Aufzeichnung ansehen, darin springen, oder einer laufenden Netzpartie zuschauen; die Seite wechseln. Befehle gibt es hier keine.</summary>
    sealed partial class Match
    {
        /// <summary>Hier läuft eine Aufzeichnung; oder eine Partie, die andere gerade im Netz spielen. Watching: eines von beiden.</summary>
        public bool Replay => Client.Tape != null; public bool Live => Client.Spectating; public bool Watching => Replay || Live;
        /// <summary>Nichts bleibt verborgen. Sonst zeigt sie nur, was die Seite von Me gerade sieht und schon kennt.</summary>
        public bool AllSeeing { get; private set; } = true;
        public static readonly float[] Paces = { .5f, 1, 2, 4, 8 }; float toldAt = -99;

        /// <summary>Aus der Sicht dieses Spielers.</summary>
        public void Regard(int player, bool all)
        {
            Me = player; AllSeeing = all; View.Regard(player, all, Eyes); Selection.RemoveAll(e => e.Owner >= 0 && e.Owner != Me);
        }
        /// <summary>Klick in die Spielertabelle: seine Werte zeigen; wer schon gewählt ist, zu dem springt die Karte.</summary>
        public void Follow(int player)
        {
            if (player != Me) Regard(player, AllSeeing); else { var hall = W.Buildings.Find(b => b.Owner == Me && b.Kind == Kind.Hall) ?? W.Buildings.Find(b => b.Owner == Me); if (hall != null) Rig.JumpTo(hall.X * Util.F, hall.Y * Util.F); else Rig.JumpTo(P.StartX, P.StartY); }
            Sound.I.Play(Sfx.Click);
        }
        /// <summary>Nach einem Sprung in der Zeit steht alles anders da: Blick, Sicht und Auswahl gehen auf die neue Darstellung über.</summary>
        void Inherit(Match old)
        {
            Rig = old.Rig; AllSeeing = old.AllSeeing; foreach (var e in old.Selection) if (W.Get(e.Id) is Entity now && now.Kind == e.Kind && now.Owner == e.Owner && now.Inside == 0) Selection.Add(now); Hud.Inherit(old.Hud);
        }
        /// <summary>Diese Darstellung hat ausgedient.</summary>
        public void Retire() { Client.Ticked -= OnTick; QueueFree(); }

        /// <summary>Springt um so viele Sekunden vor oder zurück.</summary>
        public void Wind(int seconds) => Client.Seek(W.Tick + seconds * Defs.TicksPerSecond);
        /// <summary>Kurz vor das nächste Gefecht (oder das vorige), die Karte gleich an den Ort.</summary>
        public void ToFight(bool back)
        {
            Chronicle.Fight best = null; foreach (var f in Client.Past.Fights) { int at = Before(f); if (back ? at < W.Tick - 100 && (best == null || f.From > best.From) : at > W.Tick + 20 && (best == null || f.From < best.From)) best = f; }
            if (best == null) { Denied(!Client.Past.Ready ? "Der Verlauf wird noch berechnet." : back ? "Davor gab es kein Gefecht." : "Danach gibt es kein Gefecht mehr."); return; } Visit(best);
        }
        static int Before(Chronicle.Fight f) => Math.Max(0, f.From - 6 * Defs.TicksPerSecond);
        public void Visit(Chronicle.Fight f) { Rig.JumpTo(f.X, f.Y); if (!AllSeeing && f.Lost[Me] == 0) Regard(Me, true); Client.Seek(Before(f)); }
        public void Visit(Chronicle.Note n)
        {
            if (n.X >= 0) Rig.JumpTo(n.X, n.Y); else if (W.Players[n.Player].Raider) Rig.JumpTo(W.KeepX, W.KeepY); else { Regard(n.Player, AllSeeing); Rig.JumpTo(P.StartX, P.StartY); } Client.Seek(n.Tick - 2 * Defs.TicksPerSecond);
        }
        public void Pace(int step) { int i = Array.FindIndex(Paces, p => p >= Client.Speed); Client.Speed = Paces[Mathf.Clamp(i + step, 0, Paces.Length - 1)]; }
        public void PlayPause() { if (Client.Ended) { Client.Seek(0); Client.Paused = false; } else Client.Paused = !Client.Paused; Sound.I.Play(Sfx.Click); }

        void WatchKeys()
        {
            if (Live) { if ((In.Pressed(Key.Space) || In.Pressed(Key.N)) && hasAlarm) { Onward(); Rig.JumpTo(alarmAt.X, alarmAt.Y); } }
            else
            {
                if (In.Pressed(Key.Space) || In.Pressed(Key.P) || In.Pressed(Key.Pause)) PlayPause();
                if (In.Pressed(Key.KpAdd) || In.Pressed(Key.Plus)) Pace(1); if (In.Pressed(Key.KpSubtract) || In.Pressed(Key.Minus)) Pace(-1);
                if (In.Pressed(Key.Pagedown)) Wind(30); if (In.Pressed(Key.Pageup)) Wind(-30); if (In.Pressed(Key.N)) ToFight(Shift);
            }
            if (In.Pressed(Key.V)) { Regard(Me, !AllSeeing); Sound.I.Play(Sfx.Click); } if (In.Pressed(Key.L)) { Hud.ShowMood = !Hud.ShowMood; Sound.I.Play(Sfx.Click); }
            if (In.Pressed(Key.H)) if (Shift && W.Lord != null) SeekLord(); else Follow(Me);
            for (int i = 0; i < W.Players.Length; i++) if (In.Pressed(Key.Key1 + i) && W.Players[i].Active && !W.Players[i].Raider) Follow(i);
            if (In.Pressed(Key.Tab) || In.Pressed(Key.Backtab)) for (int i = 1; i <= W.Players.Length; i++) { int p = (Me + (Shift ? W.Players.Length - i : i)) % W.Players.Length; if (W.Players[p].Active && !W.Players[p].Raider && p != Me) { Follow(p); break; } }
        }
        void WatchMouse(bool over)
        {
            if (Rig.Spinning) return; var m = In.Mouse; if (In.Down(MouseButton.Left) && !over) { Dragging = true; DragStart = m; }
            if (Dragging && In.Up(MouseButton.Left)) { Dragging = false; if ((m - DragStart).Length() > 8) Gather(Rect.MinMax(DragStart, m)); else { ClickSelect(m); if (Selection.Count == 1 && Selection[0].Owner >= 0) Swap(Selection[0].Owner); } }
            if (In.Down(MouseButton.Right) && !over && App.Now - toldAt > 12) { toldAt = App.Now; Note(Live ? "Du siehst nur zu. Mit „Mitspielen“ übernimmst du einen Platz, den der Computer führt." : "Hier siehst du nur zu. „Ab hier spielen“ übernimmt die Partie an dieser Stelle.", Hint); }
        }
        /// <summary>Wer eine fremde Einheit anklickt, sieht auch deren Befehle. Aus der Sicht eines Spielers bleibt es bei seinem Wissen.</summary>
        void Swap(int owner) { if (!AllSeeing || owner == Me || W.Players[owner].Raider) return; var keep = new List<Entity>(Selection); Regard(owner, true); Selection.Clear(); Selection.AddRange(keep); }
        /// <summary>Rahmen: alle Einheiten dessen, der darin die meisten hat.</summary>
        void Gather(Rect r)
        {
            var hit = W.Units.FindAll(u => View.Shown(u) && (AllSeeing || u.Owner == Me) && Rig.Project(View.PosOf(u, Client.Alpha) + Vector3.Up * .4f, out var s) && r.Contains(s)); if (hit.Count == 0) { Selection.Clear(); return; }
            var count = new int[W.Players.Length]; foreach (var u in hit) count[u.Owner]++; int most = hit[0].Owner; for (int i = 0; i < count.Length; i++) if (count[i] > count[most]) most = i; Selection.Clear(); Selection.AddRange(hit.FindAll(u => u.Owner == most)); Swap(most);
        }
    }
}
