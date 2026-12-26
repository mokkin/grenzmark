using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Grenzmark.Net;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Freies Feld von 60 mal 60 in der Mitte einer großen Karte, Spieler 0 (mit 2 verbündet) gegen 1, alle von Hand geführt.</summary>
    sealed class Yard
    {
        public const int F = 1024, N = 60; public World W; public int OX, OY;
        public Yard(int rules = GameSetup.Latest, MapType map = MapType.Freiland, int players = 3)
        {
            var s = Setup(players, 5, map); s.PointLimit = 0; s.Rules = rules; foreach (var p in s.Slots) if (p.Type == SlotType.Ai) p.Type = SlotType.Human; if (players > 2) s.Slots[2].Team = 0; W = new World(s);
            for (int i = 0; i < players; i++) { W.Players[i].Era = 3; for (int k = 0; k < 4; k++) W.Players[i].Stock[k] = 9999; } OX = OY = W.Size / 2 - N / 2;
            foreach (var l in new[] { W.Nodes, W.Markers, W.Animals }) foreach (var e in l) if (e.X >> 10 >= OX && e.X >> 10 < OX + N && e.Y >> 10 >= OY && e.Y >> 10 < OY + N) e.Dead = true; W.Markers.RemoveAll(e => e.Dead);
            for (int b = 0; b < N; b++) for (int a = 0; a < N; a++) { int t = (OY + b) * W.Size + OX + a; W.Occ[t] = 0; W.Block[t] = 0; W.Ground[t] = Ground.Grass; } Step(2);
        }
        public Entity B(Kind k, int x, int y, int owner = 0, bool built = true) => W.AddBuilding(k, owner, OX + x, OY + y, built);
        public Entity U(Kind k, double x, double y, int owner = 0) => W.AddUnit(k, owner, (int)((OX + x) * F) + 512, (int)((OY + y) * F) + 512);
        public List<Entity> Mob(int x, int y, double r, params (Kind k, int n)[] what) { var d = new Random(3); var l = new List<Entity>(); foreach (var (k, n) in what) for (int i = 0; i < n; i++) l.Add(U(k, x + d.NextDouble() * r * 2 - r, y + d.NextDouble() * r * 2 - r)); return l; }
        public void Do(IEnumerable<Entity> who, Cmd c, double x = 0, double y = 0, int target = 0, int arg = 0, bool append = false) { var l = who.ToArray(); W.Execute(new Command { Type = c, Player = (byte)l[0].Owner, Ids = l.Select(e => e.Id).ToArray(), X = c == Cmd.Build ? OX + (int)x : (int)((OX + x) * F) + 512, Y = c == Cmd.Build ? OY + (int)y : (int)((OY + y) * F) + 512, Target = target, Arg = (byte)arg, Append = append }); }
        public void Do(Entity e, Cmd c, double x = 0, double y = 0, int target = 0, int arg = 0, bool append = false) => Do(new[] { e }, c, x, y, target, arg, append);
        public bool Step(int ticks, Func<bool> done = null) { for (int i = 0; i < ticks; i++) { W.Step(null); W.Events.Clear(); if (done != null && done()) return true; } return done == null; }
        public double PX(Entity e) => e.X / 1024.0 - OX - .5; public double PY(Entity e) => e.Y / 1024.0 - OY - .5;
        public double Off(Entity e, double x, double y) => Math.Sqrt(Math.Pow(PX(e) - x, 2) + Math.Pow(PY(e) - y, 2));
        public double Far(IEnumerable<Entity> l, double x, double y) => l.Max(e => Off(e, x, y));
        /// <summary>Lage in der Truppe: nach rechts und nach vorn, von der Mitte aus, in Feldern.</summary>
        public (double Right, double Ahead) In(Entity e, IEnumerable<Entity> men, int face) { double cx = men.Average(m => PX(m)), cy = men.Average(m => PY(m)), a = face / 1024.0 * 2 * Math.PI, dx = PX(e) - cx, dy = PY(e) - cy; return (dx * Math.Sin(a) - dy * Math.Cos(a), dx * Math.Cos(a) + dy * Math.Sin(a)); }
        public double Closest(IReadOnlyList<Entity> l) { double m = 99; for (int i = 0; i < l.Count; i++) for (int j = 0; j < i; j++) m = Math.Min(m, Math.Sqrt(Math.Pow(PX(l[i]) - PX(l[j]), 2) + Math.Pow(PY(l[i]) - PY(l[j]), 2))); return m; }
        public string Where(IEnumerable<Entity> l) => string.Join(" ", l.Select(e => $"{PX(e):0.0}|{PY(e):0.0}"));
    }
    static bool Still(IEnumerable<Entity> l) => l.All(e => e.Order == Grenzmark.Sim.Order.Idle && !e.Moving);

    /// <summary>Formationen: Aufstellung, gemeinsamer Marsch, Engstellen, Gefecht, Ausrichtung.</summary>
    static void SquadTests()
    {
        Console.WriteLine("Formationen"); const int East = 0, North = 256; var all = new[] { Ranks.Line, Ranks.Box, Ranks.Wedge, Ranks.Loose };
        double Mean(Yard y, List<Entity> men, Func<Entity, bool> who, int face, bool ahead = true) => men.Where(who).Average(e => ahead ? y.In(e, men, face).Ahead : Math.Abs(y.In(e, men, face).Right));
        (Yard, List<Entity>) Drawn(Ranks form, params (Kind, int)[] what) { var y = new Yard(); var men = y.Mob(30, 30, 6, what); y.Do(men, Cmd.Form, arg: (int)form); y.Step(400, () => Still(men)); return (y, men); }

        // ---------------------------------------------------------------- Aufstellung
        var army = new[] { (Kind.Swordsman, 14), (Kind.Archer, 10), (Kind.Rider, 6), (Kind.Healer, 2), (Kind.Catapult, 2) };
        var (y, men) = Drawn(Ranks.Line, army); int face = men[0].Front; bool Is(Entity e, Kind k) => e.Kind == k;
        double sword = Mean(y, men, e => Is(e, Kind.Swordsman), face), bow = Mean(y, men, e => Is(e, Kind.Archer), face), nun = Mean(y, men, e => Is(e, Kind.Healer), face), gun = Mean(y, men, e => Is(e, Kind.Catapult), face), wing = Mean(y, men, e => Is(e, Kind.Rider), face, false), core = Mean(y, men, e => Is(e, Kind.Swordsman), face, false);
        Check(Still(men) && men.All(e => e.Front == face), "Linie: alle stehen und schauen in dieselbe Richtung"); Check(sword > bow + .7 && bow > nun + .5 && nun > gun + .5, $"von vorn nach hinten: Schwerter {sword:0.0}, Bogen {bow:0.0}, Heilkundige {nun:0.0}, Geschütze {gun:0.0}"); Check(wing > core + 2 && men.Count(e => e.Kind == Kind.Rider && y.In(e, men, face).Right > 0) == 3, $"Reiter auf beiden Flügeln ({wing:0.0} gegen {core:0.0})");
        (y, men) = Drawn(Ranks.Box, (Kind.Swordsman, 16), (Kind.Archer, 9)); face = men[0].Front; double rim = men.Where(e => e.Kind == Kind.Swordsman).Min(e => Math.Max(Math.Abs(y.In(e, men, face).Right), Math.Abs(y.In(e, men, face).Ahead))), heart = men.Where(e => e.Kind == Kind.Archer).Max(e => Math.Max(Math.Abs(y.In(e, men, face).Right), Math.Abs(y.In(e, men, face).Ahead)));
        Check(rim > heart + .4, $"Karree: Schwerter außen (ab {rim:0.0}), Schützen innen (bis {heart:0.0})");
        (y, men) = Drawn(Ranks.Wedge, (Kind.Swordsman, 15)); face = men[0].Front; var rows = men.GroupBy(e => Math.Round(y.In(e, men, face).Ahead / .69)).OrderByDescending(g => g.Key).Select(g => g.Count()).ToArray(); Check(rows.SequenceEqual(new[] { 1, 2, 3, 4, 5 }), "Keil: Reihen von der Spitze her " + string.Join(", ", rows));
        (y, men) = Drawn(Ranks.Loose, (Kind.Archer, 20)); double loose = y.Closest(men); (y, men) = Drawn(Ranks.Line, (Kind.Archer, 20)); double tight = y.Closest(men); Check(loose > 1.3 && tight > .6 && tight < 1, $"kleinster Abstand locker {loose:0.00}, in der Linie {tight:0.00} Felder");
        foreach (var f in all) { (y, men) = Drawn(f, army); Check(Still(men) && y.Closest(men) > .55 && y.Far(men, 30, 30) < (f == Ranks.Loose ? 16 : 10), $"{f}: niemand steht im anderen (Abstand {y.Closest(men):0.00}, größte Entfernung {y.Far(men, 30, 30):0.0})"); }

        // ---------------------------------------------------------------- Marsch
        double Spread(Ranks form, out int first, out int last)
        {
            var g = new Yard(); var l = g.Mob(8, 10, 3, (Kind.Swordsman, 10), (Kind.Archer, 6), (Kind.Rider, 6)); if (form != Ranks.None) g.Do(l, Cmd.Form, arg: (int)form); g.Do(l, Cmd.Move, 50, 12); int a = 0, b = 0; double wide = 0;
            for (int t = 1; t < 2000 && b == 0; t++) { g.Step(1); if (t == 300) wide = l.Max(e => g.PX(e)) - l.Min(e => g.PX(e)); int there = l.Count(e => g.PX(e) > 40); if (there > 0 && a == 0) a = t; if (there == l.Count) b = t; } first = a; last = b; return wide;
        }
        double free = Spread(Ranks.None, out int f0, out int l0), line = Spread(Ranks.Line, out int f1, out int l1); Check(line < 5 && free > 8 && l1 - f1 < 100 && l0 - f0 > 150, $"unterwegs {line:0.0} statt {free:0.0} Felder auseinander, Ankunft binnen {(l1 - f1) / 20.0:0.0} statt {(l0 - f0) / 20.0:0.0} s"); Check(l1 < l0 * 13 / 10, $"und nicht viel später: nach {l1 / 20} statt {l0 / 20} s");
        foreach (var f in all) { y = new Yard(); men = y.Mob(10, 10, 4, army); y.Do(men, Cmd.Form, arg: (int)f); y.Do(men, Cmd.Move, 40, 42, target: North + 1); bool there = y.Step(2400, () => Still(men)); double off = Math.Max(Math.Abs(men.Max(e => y.PX(e)) + men.Min(e => y.PX(e)) - 80), Math.Abs(men.Max(e => y.PY(e)) + men.Min(e => y.PY(e)) - 84)) / 2; Check(there && off < 1 && men.All(e => e.Front == North) && y.Closest(men) > .55, $"{f}: kommt an (Mitte {off:0.0} daneben) und schaut nach Norden"); if (f == Ranks.Line) Check(Mean(y, men, e => Is(e, Kind.Swordsman), North) > Mean(y, men, e => Is(e, Kind.Archer), North) + .5, "die Schwerter stehen dabei im Norden"); }
        // Vorschau und Ergebnis stimmen überein
        y = new Yard(); men = y.Mob(10, 10, 4, army); y.Do(men, Cmd.Form, arg: (int)Ranks.Line); y.Step(5); uint sum = y.W.Checksum(); var plan = y.W.Foresee(men, (y.OX + 40) * 1024 + 512, (y.OY + 30) * 1024 + 512, East); Check(y.W.Checksum() == sum && plan.Count == men.Count, "die Vorschau ändert nichts an der Welt"); y.Do(men, Cmd.Move, 40, 30, target: East + 1); y.Step(2400, () => Still(men));
        double miss = plan.Max(p => men.Where(e => e.Kind == p.Who.Kind).Min(e => Math.Sqrt(Math.Pow(e.X - p.X, 2) + Math.Pow(e.Y - p.Y, 2)) / 1024)); Check(miss < .5, $"wo die Vorschau jemanden zeigt, steht am Ende einer ({miss:0.00})");
        // Einzelne und Gruppen ohne Formation
        y = new Yard(); var lone = y.U(Kind.Swordsman, 10, 10); y.Do(lone, Cmd.Form, arg: (int)Ranks.Line); y.Do(lone, Cmd.Move, 30, 30); Check(y.Step(1200, () => y.Off(lone, 30, 30) < .1) && y.W.Squads.Count == 0, "ein Einzelner geht genau auf den Punkt");
        y = new Yard(); men = y.Mob(10, 10, 3, (Kind.Swordsman, 6), (Kind.Settler, 4), (Kind.SiegeTower, 1)); y.Do(men, Cmd.Form, arg: (int)Ranks.Line); y.Do(men, Cmd.Move, 40, 30); Check(y.Step(3000, () => Still(men)) && y.Far(men, 40, 30) < 9 && y.W.Squads.Count == 0, $"Siedler und Turm gehen nebenher mit (größte Entfernung {y.Far(men, 40, 30):0.0})");
        // Neue ohne Formation schließen sich an
        y = new Yard(); men = y.Mob(10, 10, 3, (Kind.Swordsman, 8)); y.Do(men, Cmd.Form, arg: (int)Ranks.Wedge); men.AddRange(y.Mob(12, 12, 2, (Kind.Spearman, 3))); y.Do(men, Cmd.Move, 40, 30); y.Step(20); Check(men.All(e => e.Ranks == Ranks.Wedge && e.Squad != null), "wer dazukommt, übernimmt die Formation der Mehrheit"); y.Do(men, Cmd.Form, arg: 0); y.Do(men, Cmd.Move, 20, 30); y.Step(20); Check(men.All(e => e.Ranks == Ranks.None && e.Squad == null), "„frei“ löst sie wieder auf");

        // ---------------------------------------------------------------- Gelände
        foreach (var f in all)
        {
            y = new Yard(); men = y.Mob(10, 30, 5, (Kind.Swordsman, 14), (Kind.Archer, 10), (Kind.Rider, 6)); for (int i = 0; i < Yard.N; i++) if (i != 30 && i != 31) y.B(Kind.Wall, 28, i); y.Do(men, Cmd.Form, arg: (int)f); y.Do(men, Cmd.Move, 46, 30); bool there = y.Step(1600, () => men.All(e => y.PX(e) > 30) && Still(men));
            Check(there && y.Far(men, 46, 30) < (f == Ranks.Loose ? 14 : 9), $"{f}: durch eine zwei Felder breite Lücke ({y.W.Tick / 20} s, größte Entfernung {y.Far(men, 46, 30):0.0})");
        }
        y = new Yard(); men = y.Mob(10, 30, 5, (Kind.Swordsman, 14), (Kind.Archer, 10), (Kind.Catapult, 3)); for (int x = 34; x < 60; x++) for (int i = 20; i < 40; i++) if ((x + i) % 3 != 0) { int t = (y.OY + i) * y.W.Size + y.OX + x; y.W.Block[t] = 1; } y.Do(men, Cmd.Form, arg: (int)Ranks.Line); y.Do(men, Cmd.Move, 33, 30, target: East + 1); y.Step(2000, () => Still(men)); Check(Still(men) && men.All(e => y.W.Paths.Passable(e.X >> 10, e.Y >> 10, 0)) && y.Closest(men) > .55 && men.All(e => e.Front == East) && men.Max(e => y.PX(e)) - men.Min(e => y.PX(e)) < 5, $"Ziel am Waldrand: Die Truppe tritt geordnet davor an (Abstand {y.Closest(men):0.00}, Tiefe {men.Max(e => y.PX(e)) - men.Min(e => y.PX(e)):0.0})");
        // Ringsum zugemauertes Ziel
        foreach (bool storm in new[] { false, true })
        {
            y = new Yard(); men = y.Mob(6, 30, 3, (Kind.Swordsman, 12), (Kind.Ram, storm ? 2 : 0)); foreach (var e in men) e.Hp = e.MaxHp = 9999; for (int i = 0; i < 16; i++) { y.B(Kind.Wall, 30 + i, 22, 1); y.B(Kind.Wall, 30 + i, 38, 1); y.B(Kind.Wall, 30, 22 + i, 1); y.B(Kind.Wall, 46, 23 + i, 1); } y.Do(men, Cmd.Form, arg: (int)Ranks.Line); y.Do(men, storm ? Cmd.AttackMove : Cmd.Move, 38, 30);
            if (!storm) Check(y.Step(1200, () => Still(men)) && y.Closest(men) > .55 && men.All(e => e.Front == men[0].Front) && men.Max(e => y.PX(e)) < 30, "kein Weg zum Ziel: Die Truppe tritt vor der Mauer an"); else Check(y.Step(5000, () => men.Count(e => y.PX(e) > 31) > 10), $"im Angriffsmarsch bricht sie durch ({y.W.Tick / 20} s)");
        }

        // ---------------------------------------------------------------- Gefecht
        y = new Yard(); men = y.Mob(10, 30, 4, (Kind.Swordsman, 14), (Kind.Archer, 10), (Kind.Rider, 6)); var foes = Enumerable.Range(0, 8).Select(i => y.U(Kind.Swordsman, 28, 26 + i, 1)).ToArray(); y.Do(men, Cmd.Form, arg: (int)Ranks.Line); y.Do(men, Cmd.AttackMove, 48, 30); bool met = y.Step(600, () => men.Any(e => e.Order == Grenzmark.Sim.Order.Attack)); y.Step(60); int busy = men.Count(e => e.Order == Grenzmark.Sim.Order.Attack);
        Check(met && busy > 24, $"im Angriffsmarsch kämpft die ganze Truppe mit ({busy} von 30)"); Check(y.Step(3000, () => foes.All(e => e.Dead) && Still(men.Where(e => !e.Dead))) && y.Far(men.Where(e => !e.Dead), 48, 30) < 10, "danach sammelt sie sich und zieht weiter zum Ziel"); Check(y.Closest(men.Where(e => !e.Dead).ToList()) > .55, "und steht dort wieder geordnet");
        y = new Yard(); men = y.Mob(10, 30, 4, (Kind.Swordsman, 12)); foreach (var e in men) e.Hp = e.MaxHp = 9999; foes = Enumerable.Range(0, 3).Select(i => y.U(Kind.Archer, 28, 32 + i, 1)).ToArray(); y.Do(men, Cmd.Form, arg: (int)Ranks.Line); y.Do(men, Cmd.Move, 48, 30); y.Step(500); Check(foes.All(e => !e.Dead) && men.All(e => y.PX(e) > 28), "ein einfacher Marsch lässt sich nicht aufhalten");
        // Verluste: Lücken schließen sich
        y = new Yard(); men = y.Mob(10, 30, 3, (Kind.Swordsman, 20)); y.Do(men, Cmd.Form, arg: (int)Ranks.Line); y.Do(men, Cmd.Move, 50, 30); y.Step(200); for (int i = 0; i < 8; i++) men[i * 2].Dead = true; men.RemoveAll(e => e.Dead); y.Step(1600, () => Still(men)); double width = men.Max(e => y.In(e, men, men[0].Front).Right) - men.Min(e => y.In(e, men, men[0].Front).Right); Check(Still(men) && width < 7.6, $"nach Verlusten schließen sich die Lücken (zwölf Mann auf {width:0.0} Feldern)");
        // Unterwegs umstellen, kehrtmachen, Stellung halten
        y = new Yard(); men = y.Mob(10, 30, 3, (Kind.Swordsman, 15)); y.Do(men, Cmd.Form, arg: (int)Ranks.Line); y.Do(men, Cmd.Move, 50, 30); y.Step(200); double before = men.Average(e => y.PX(e)); y.Do(men, Cmd.Form, arg: (int)Ranks.Wedge); y.Step(200); Check(men.Average(e => y.PX(e)) > before + 5, "die Formation lässt sich im Marsch wechseln"); y.Step(1600, () => Still(men)); face = men[0].Front; rows = men.GroupBy(e => Math.Round(y.In(e, men, face).Ahead / .69)).OrderByDescending(g => g.Key).Select(g => g.Count()).ToArray(); Check(rows.SequenceEqual(new[] { 1, 2, 3, 4, 5 }), "und steht am Ziel als Keil: " + string.Join(", ", rows));
        y = new Yard(); men = y.Mob(30, 30, 3, (Kind.Swordsman, 10), (Kind.Archer, 10)); y.Do(men, Cmd.Form, arg: (int)Ranks.Line); y.Do(men, Cmd.Move, 45, 30); y.Step(1500, () => Still(men)); y.Do(men, Cmd.Move, 20, 30); Check(y.Step(1200, () => Still(men)) && Mean(y, men, e => Is(e, Kind.Swordsman), 512) > Mean(y, men, e => Is(e, Kind.Archer), 512) + .5, "nach einer Kehrtwende sind die Schwerter wieder vorn");
        y = new Yard(); men = y.Mob(10, 30, 3, (Kind.Archer, 12)); y.Do(men, Cmd.Form, arg: (int)Ranks.Line); y.Do(men, Cmd.Hold, arg: 1); y.Do(men, Cmd.Move, 40, 30); y.Step(1500, () => Still(men)); var bait = y.U(Kind.Rider, 40, 41, 1); bait.Hp = bait.MaxHp = 9999; var post = men.Select(e => (e.X, e.Y)).ToArray(); y.Step(300); Check(men.All(e => e.Watch == Watch.Hold) && men.Select((e, i) => Math.Abs(e.X - post[i].X) + Math.Abs(e.Y - post[i].Y)).Max() < 400, "„Stellung halten“ gilt auch in Formation weiter");
        // Beiseite gedrängt: zurück ins Glied
        y = new Yard(); men = y.Mob(30, 30, 3, (Kind.Spearman, 12)); y.Do(men, Cmd.Form, arg: (int)Ranks.Line); y.Step(400, () => Still(men)); var mine = men[4]; int px = mine.X, py = mine.Y; mine.X += 900; mine.Y += 700; Check(y.Step(100, () => Math.Abs(mine.X - px) + Math.Abs(mine.Y - py) < 200), "wer aus der Reihe gedrängt wird, tritt zurück");
        // Alte Regeln kennen das nicht
        y = new Yard(4); men = y.Mob(10, 10, 3, (Kind.Swordsman, 8)); y.Do(men, Cmd.Form, arg: (int)Ranks.Line); y.Do(men, Cmd.Patrol, 30, 30); y.Step(5); Check(men.All(e => e.Ranks == Ranks.None && e.Order == Grenzmark.Sim.Order.Idle && e.Plan == null), "nach den Regeln von 0.10 bewirken Formation und Patrouille nichts");
        // Tempo der Rechnung
        y = new Yard(); men = new List<Entity>(); for (int k = 0; k < 6; k++) men.AddRange(y.Mob(10 + 8 * k, 12, 4, (Kind.Swordsman, 16), (Kind.Archer, 16), (Kind.Rider, 8))); for (int k = 0; k < 6; k++) { var g = men.GetRange(k * 40, 40); y.Do(g, Cmd.Form, arg: 1 + k % 4); y.Do(g, Cmd.Move, 10 + 8 * k, 48); } var sw = System.Diagnostics.Stopwatch.StartNew(); y.Step(400); double ms = sw.Elapsed.TotalMilliseconds / 400; Check(ms < 8, $"240 Mann in sechs Truppen: {ms:0.00} ms je Takt");
    }
}
