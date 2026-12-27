using System;
using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Truppenführung: Formation wählen, die Front mit gehaltener Maustaste ausrichten, Patrouille gehen, Befehle mit Umschalt anstellen.</summary>
    sealed partial class Match
    {
        public bool PatrolMode;
        /// <summary>Im Angriffsmarsch oder auf Patrouille wurde schon mit Umschalt geklickt: Loslassen der Taste beendet die Wahl.</summary>
        bool chained;
        /// <summary>Beendet jede begonnene Wahl: Bauplatz, Angriffsziel, Patrouille, Gebiet, Aufstellung, Zeichen.</summary>
        void Drop() { Placing = Kind.None; AttackMode = GuardMode = PatrolMode = Marking = Warding = wallDrag = holding = chained = aligning = false; }
        /// <summary>Wartet die Maus gerade auf ein Ziel oder einen Bauplatz?</summary>
        bool Choosing => Placing != Kind.None || AttackMode || PatrolMode;
        public void BeginAttack() { Drop(); AttackMode = true; Sound.I.Play(Sfx.Click); }
        public void BeginPatrol() { Drop(); PatrolMode = true; Sound.I.Play(Sfx.Click); }
        /// <summary>Befehl per Mausklick; mit gehaltener Umschalttaste wird er hinten angestellt.</summary>
        void Bid(Cmd t, int target = 0, int x = 0, int y = 0, byte arg = 0, Predicate<Entity> who = null) => Issue(t, target, x, y, arg, Shift, who);

        /// <summary>Ziel für Angriffsmarsch oder Patrouille gewählt; auch von der Übersichtskarte aufgerufen.</summary>
        public void Strike(Vector2 g, Entity t)
        {
            if (PatrolMode) Bid(Cmd.Patrol, 0, Fix(g.X), Fix(g.Y), who: World.Roams);
            else if (t != null && W.Hostile(Me, t.Owner) && t.Kind != Kind.Pitch) { Bid(Cmd.Attack, t.Id); Preach(t); } else Bid(Cmd.AttackMove, 0, Fix(g.X), Fix(g.Y));
            View.Ping(g, AttackMode); Sound.I.Play(Sfx.Order, .5f); Struck();
        }
        void Struck() { if (Shift) chained = true; else AttackMode = PatrolMode = chained = false; }

        // ------------------------------------------------------------ Formation
        public Ranks Form => World.FormOf(Selection);
        /// <summary>Wer aus der Auswahl in Reih und Glied stehen kann.</summary>
        public int Rankers { get { int n = 0; foreach (var e in Selection) if (W.Commands(Me, e) && World.Ranked(e)) n++; return n; } }
        public void FallIn(Ranks form) { Issue(Cmd.Form, arg: (byte)form, who: World.Ranked); Sound.I.Play(Sfx.Order, .5f); }

        // ------------------------------------------------------------ Front ausrichten
        /// <summary>Die Maustaste ist auf dem Ziel gedrückt: Wohin der Zeiger gezogen wird, dorthin schaut die Truppe. charge: im Angriffsmarsch.</summary>
        bool aligning, charge; MouseButton grip; Vector2 alignAt, alignFrom; int front = -1; Entity alignOn;
        /// <summary>Plätze der Vorschau und wofür sie gerechnet wurden.</summary>
        List<(Entity Who, int X, int Y)> berths = new List<(Entity, int, int)>(); int berthFront = -1; float berthAt;
        public bool Aligning => aligning && front >= 0;
        /// <summary>Beginnt hier ein Marsch in Formation, bei dem sich die Blickrichtung wählen lässt?</summary>
        bool Aligns(Entity t) => W.Setup.Rules > 4 && Rankers > 1 && Form != Ranks.None && (t == null || t.Owner < 0 && t.Yields != Res.None && !Selection.Exists(e => e.Kind == Kind.Settler));
        void Align(Vector2 at, Vector2 m, Entity t, bool attack, MouseButton with) { aligning = true; charge = attack; grip = with; alignAt = at; alignFrom = m; alignOn = t; front = berthFront = -1; berths.Clear(); }
        /// <summary>true: Die Maus ist mit dem Ausrichten beschäftigt.</summary>
        bool Aligned(Vector2 m)
        {
            if (!aligning) return false; bool up = In.Up(grip); if (!up && !In.Hold(grip) || In.Down(grip == MouseButton.Right ? MouseButton.Left : MouseButton.Right) || Form == Ranks.None) { aligning = AttackMode = chained = false; return true; }
            // Erst ab einem deutlichen Zug, sonst dreht schon ein Zittern beim Klicken die Front
            front = (m - alignFrom).Length() > 18 * Ui.Scale && Rig.Ground(m, out var q) && (q - alignAt).Length() > .5f ? Mathf.PosMod(Mathf.RoundToInt(Mathf.Atan2(q.Y - alignAt.Y, q.X - alignAt.X) / Mathf.Tau * 128), 128) * 8 : -1; if (!up) return true;
            aligning = false; if (front < 0) { if (charge) Strike(alignAt, alignOn); else Context(alignAt, alignOn); return true; }
            Bid(charge ? Cmd.AttackMove : Cmd.Move, front + 1, Fix(alignAt.X), Fix(alignAt.Y), who: e => e.IsUnit); if (!charge) Stranded(W.IsleAt(Mathf.FloorToInt(alignAt.X), Mathf.FloorToInt(alignAt.Y)));
            View.Ping(alignAt, charge); Sound.I.Play(Sfx.Order, .5f); if (charge) Struck(); return true;
        }
        /// <summary>Zeigt, wo jeder stünde. Neu gerechnet wird nur, wenn sich die Richtung geändert hat, und nicht öfter als nötig.</summary>
        void Foreshow()
        {
            if (!Aligning) { View.Parade = null; return; }
            if (front != berthFront && App.Now - berthAt > .05f) { berthFront = front; berthAt = App.Now; berths = W.Foresee(Selection.FindAll(e => W.Commands(Me, e) && e.IsUnit), Fix(alignAt.X), Fix(alignAt.Y), front); }
            View.Parade = berths; View.ParadeAt = alignAt; View.ParadeYaw = 90 - front * 360f / 1024; View.ParadeHostile = charge;
        }
    }
}
