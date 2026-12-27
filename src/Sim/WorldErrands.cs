using System;
using System.Collections.Generic;

namespace Grenzmark.Sim
{
    /// <summary>Eine Station in einer Kette von Befehlen. Alle, denen sie zusammen befohlen wurde, teilen sie sich.</summary>
    public sealed class Errand
    {
        public Cmd Type; public int X, Y, Target; public byte Arg;
        /// <summary>Patrouille: Nach dieser Station kommt sie hinten wieder an die Reihe. Start: Von hier ging die Patrouille aus.</summary>
        public bool Round, Start;
        /// <summary>Hinten angestellt. Baustelle, die beim Anstellen schon angelegt wurde: erledigt, sobald sie steht, gleich wer sie gebaut hat.</summary>
        public bool Linked, Site;
        internal List<Entity> Men; internal Dictionary<int, (Order What, int X, int Y)> Spots; internal List<(int, int)> Moorings;
    }

    /// <summary>Befehle, die nacheinander abgearbeitet werden, und Patrouillen: eine Kette, die von vorn beginnt.</summary>
    public sealed partial class World
    {
        /// <summary>So viele Stationen merkt sich jeder; so lange wartet eine Truppe an einer Station auf ihre Nachzügler, und so lange verschnauft sie dort mindestens.</summary>
        public const int MaxErrands = 24; const int Tarry = 240, Breather = 24;
        /// <summary>Befehle, die sich hinten anstellen lassen.</summary>
        public static bool Links(Cmd c) => c == Cmd.Move || c == Cmd.AttackMove || c == Cmd.Attack || c == Cmd.Gather || c == Cmd.Assist || c == Cmd.Board || c == Cmd.Unload || c == Cmd.Hold || c == Cmd.Guard || c == Cmd.Patrol;
        /// <summary>Kann diese Einheit auf Patrouille gehen?</summary>
        public static bool Roams(Entity e) => e.IsMilitary && e.Kind != Kind.SiegeTower && e.Kind != Kind.TradeCart && (!e.IsShip || e.Def.Attack > 0 && e.Kind != Kind.FireShip);
        /// <summary>Geht diese Einheit gerade Patrouille?</summary>
        public static bool Patrols(Entity e) => e.Plan != null && e.Plan.Exists(n => n.Round);

        /// <summary>Hat er einen Auftrag, der von selbst zu Ende geht? Sammeln, Feldarbeit, Handel und Wachen enden nie: Dort beginnt eine Kette sofort.</summary>
        bool Occupied(Entity e)
        {
            if (e.Plan != null) return !e.Plan[0].Round; if (e.Watch == Watch.Guard) return false; bool linked = e.Stage != null && e.Stage.Linked;
            switch (e.Duty != Order.Idle ? e.Duty : e.Order)
            {
                case Order.Idle: case Order.Work: case Order.Haul: case Order.Leave: return false;
                case Order.Gather: return linked && !Tilling(e);
                case Order.Return: return e.Stage != null && e.Stage.Type == Cmd.Assist || linked && !Tilling(e);
                case Order.Move: return !e.Auto; case Order.Attack: case Order.Heal: case Order.Convert: return !e.Auto || e.ResumeAttackMove;
                default: return true;
            }
        }
        /// <summary>Arbeitet an etwas, das nie leer wird.</summary>
        static bool Tilling(Entity e) => e.LastNodeKind != Kind.None && Defs.Get(e.LastNodeKind).Tilled;

        /// <summary>Ein neuer Befehl ohne Anstellen: Was noch aussteht, ist hinfällig.</summary>
        static void Forget(Entity e) { e.Plan = null; e.Stage = null; e.Waited = 0; }
        static void Append(Entity e, Errand n) { e.Plan ??= new List<Errand>(); if (e.Plan.Count < MaxErrands) e.Plan.Add(n); }

        /// <summary>Stellt einen Befehl hinten an. Wer nichts zu Ende zu bringen hat, fängt gleich damit an.</summary>
        void Link(Command c, List<Entity> group)
        {
            var men = group.FindAll(e => e.IsUnit && (c.Type != Cmd.Patrol || Roams(e)));
            if (c.Type == Cmd.Patrol)
            {
                // Wer schon Patrouille geht, nimmt den Punkt in seine Runde auf, vor der Rückkehr zum Ausgangspunkt
                var added = new List<(Errand Start, Errand Point)>();
                foreach (var e in men.FindAll(Patrols))
                {
                    men.Remove(e); int at = e.Plan.FindIndex(m => m.Start); if (at < 0 || e.Plan.Count >= MaxErrands) continue; var start = e.Plan[at]; var point = added.Find(a => a.Start == start).Point;
                    if (point == null) added.Add((start, point = new Errand { Type = Cmd.AttackMove, X = c.X, Y = c.Y, Round = true, Linked = true, Men = start.Men })); e.Plan.Insert(at, point);
                }
            }
            if (men.Count == 0) return; var n = new Errand { Type = c.Type, X = c.X, Y = c.Y, Target = c.Target, Arg = c.Arg, Linked = true, Men = men };
            foreach (var e in men) { if (!Occupied(e)) { Forget(e); if (e.Watch == Watch.Guard) e.Watch = Watch.None; if (e.Order != Order.Idle) SetOrder(e, Order.Idle, 0, e.X, e.Y); } Append(e, n); }
        }

        /// <summary>Schickt eine Gruppe auf Patrouille: zum Punkt, zurück zum Ausgangspunkt und wieder von vorn, unterwegs kampfbereit.</summary>
        void Rounds(List<Entity> group, int x, int y)
        {
            foreach (bool afloat in new[] { false, true })
            {
                var men = group.FindAll(e => Roams(e) && e.IsShip == afloat); if (men.Count == 0) continue; long sx = 0, sy = 0; foreach (var e in men) { sx += e.X; sy += e.Y; }
                int hx = (int)(sx / men.Count), hy = (int)(sy / men.Count); if (!afloat) (hx, hy) = Middle(men, TeamOf(men[0].Owner));
                Errand Point(int px, int py, bool start) => new Errand { Type = Cmd.AttackMove, X = px, Y = py, Round = true, Start = start, Linked = true, Men = men }; var there = Point(x, y, false); var back = Point(hx, hy, true); var more = new Dictionary<Errand, Errand>();
                foreach (var e in men)
                {
                    // Wurden schon vor dem Aufbruch weitere Punkte angestellt, gehören sie gleich zur Runde
                    var round = new List<Errand> { there }; if (e.Plan != null) foreach (var n in e.Plan) { if (n.Type != Cmd.Patrol || round.Count > MaxErrands - 2) break; if (!more.TryGetValue(n, out var p)) more[n] = p = Point(n.X, n.Y, false); round.Add(p); }
                    round.Add(back); Forget(e); e.Watch = Watch.None; SetOrder(e, Order.Idle, 0, e.X, e.Y); e.Waited = Breather; e.Plan = round;
                }
            }
        }

        /// <summary>Untätig, aber es steht noch etwas an: Die nächste Station ist dran. false: Er wartet dort noch auf die anderen und bleibt solange wachsam.</summary>
        bool Proceed(Entity e)
        {
            if (!Pending(e)) return false; var n = e.Plan[0]; bool march = n.Type == Cmd.Move || n.Type == Cmd.AttackMove;
            if (n.Round || n.Type == Cmd.Guard || n.Type == Cmd.Patrol || march && n.Men.Count > 1 && Ranked(e) && FormOf(n.Men) != Ranks.None)
            {
                // Hier geht es gemeinsam weiter: auf die warten, die noch unterwegs sind
                e.Waited++; if (n.Round && e.Waited < Breather || (Tick + e.Id) % 4 != 0) return false; var here = new List<Entity>(); int late = 0;
                foreach (var m in n.Men) { if (m.Dead || m.Inside != 0 || m.Plan == null) continue; if (m.Plan[0] == n) { if (m.Order == Order.Idle) here.Add(m); else late++; } else if (!n.Round && m.Plan.Contains(n)) late++; }
                if (late > 0 && e.Waited < Tarry) return false; Begin(n, here); return true;
            }
            Pull(e); if (e.Watch == Watch.Guard || n.Type != Cmd.Move && n.Type != Cmd.Attack && n.Type != Cmd.Hold) e.Watch = Watch.None;
            if (march && e.IsShip) Voyage(new List<Entity> { e }, n.X, n.Y, n.Type == Cmd.AttackMove, n.Moorings ??= new List<(int, int)>());
            else if (march)
            {
                // Beim Ersten, der so weit ist, bekommen alle ihren Platz
                if (n.Spots == null) { n.Spots = new Dictionary<int, (Order, int, int)>(); Deploy(n.Men.FindAll(m => !m.Dead && !m.IsShip && (m == e || m.Plan != null && m.Plan.Contains(n))), n.X, n.Y, n.Type == Cmd.AttackMove, -1, (m, o, x, y) => n.Spots[m.Id] = (o, x, y)); }
                if (n.Spots.TryGetValue(e.Id, out var to)) SetOrder(e, to.What, 0, to.X, to.Y);
            }
            else Obey(Charge(n, e.Owner), new List<Entity> { e });
            return true;
        }
        static Command Charge(Errand n, int player) => new Command { Type = n.Type, Player = (byte)player, X = n.X, Y = n.Y, Target = n.Target, Arg = n.Arg };
        /// <summary>Alle, die da sind, nehmen die Station gemeinsam in Angriff.</summary>
        void Begin(Errand n, List<Entity> men)
        {
            foreach (var e in men) { Pull(e); if (n.Round) Append(e, n); if (e.Watch == Watch.Guard || n.Type != Cmd.Move) e.Watch = Watch.None; } if (men.Count > 0) Obey(Charge(n, men[0].Owner), men);
        }
        /// <summary>Hat sich diese Station von selbst erledigt?</summary>
        bool Settled(Errand n)
        {
            if (n.Target == 0) return false; bool gone = Get(n.Target) is not Entity t || t.Dead; if (n.Site) return gone || Get(n.Target).Built; return gone && (n.Type == Cmd.Attack || n.Type == Cmd.Gather || n.Type == Cmd.Assist || n.Type == Cmd.Board);
        }
        /// <summary>Steht noch etwas an? Streicht, was sich inzwischen erledigt hat. Plan ist nie leer, sondern dann null.</summary>
        bool Pending(Entity e) { if (e.Plan == null) return false; while (e.Plan.Count > 0 && Settled(e.Plan[0])) e.Plan.RemoveAt(0); if (e.Plan.Count > 0) return true; e.Plan = null; return false; }
        static void Pull(Entity e) { e.Stage = e.Plan[0]; e.Waited = 0; e.Plan.RemoveAt(0); if (e.Plan.Count == 0) e.Plan = null; }
        /// <summary>Nach getaner Arbeit gleich weiter zur nächsten Station, statt sich selbst etwas zu suchen.</summary>
        bool Onward(Entity e)
        {
            if (!Pending(e)) return false; e.Order = Order.Idle; e.Target = 0; e.Path = null; return true;
        }
        /// <summary>Marschiert noch jemand anders aus dieser Kette zur nächsten Baustelle? Dann darf einer hier zurückbleiben.</summary>
        bool Backed(Entity e) { var n = e.Plan[0]; return n.Men.Exists(m => m != e && !m.Dead && m.Inside == 0 && m.Plan != null && m.Plan.Contains(n)); }
        /// <summary>Eine Truppe in Formation ist an der Station: Haben alle dasselbe vor sich, zieht sie ohne Halt weiter.</summary>
        bool Relay(List<Entity> men)
        {
            var n = men[0].Plan?[0]; if (n == null || n.Round || n.Type != Cmd.Move && n.Type != Cmd.AttackMove || !men.TrueForAll(e => e.Plan != null && e.Plan[0] == n)) return false;
            Begin(n, men); return true;
        }
    }
}
