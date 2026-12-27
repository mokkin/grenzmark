using System;
using System.Collections.Generic;
using System.Linq;
using Grenzmark.Sim;

/// <summary>Zeichen auf der Karte: was sie bedeuten, wie Computer auf sie hören und wann sie selbst eines geben.</summary>
static partial class Program
{
    static void Point(World w, int player, double x, double y, int target = 0) => w.Execute(new Command { Type = Cmd.Signal, Player = (byte)player, X = (int)(x * 1024), Y = (int)(y * 1024), Target = target });
    static double Away(Entity e, double x, double y) => Math.Sqrt(Math.Pow(e.X / 1024.0 - x, 2) + Math.Pow(e.Y / 1024.0 - y, 2));

    static void SignalTests()
    {
        Console.WriteLine("Zeichen auf der Karte"); var m = new Meadow(players: 3, with: s => s.Slots[1].Team = s.Slots[0].Team); var w = m.W; var seen = new List<SimEvent>(); void Take() { seen.AddRange(w.Events.FindAll(e => e.Type == Ev.Signal)); w.Events.Clear(); }
        SimEvent Give(int by, double x, double y, int target = 0) { m.Step(World.BeaconPause); seen.Clear(); Point(w, by, m.X + x, m.Y + y, target); Take(); return seen.Count == 1 ? seen[0] : default; }
        var fort = m.B(Kind.Fortress, 10, 10, 2); var hut = m.B(Kind.Hut, 20, 10, 1); var foe = m.U(Kind.Lancer, 25, 25, 2); var stone = m.Node(Kind.StoneRock, 30, 30);
        var e0 = Give(0, 5, 7); Check(e0.Type == Ev.Signal && e0.Player == 0 && e0.Other == (int)Plea.Look && e0.X == (m.X + 5) * 1024 && e0.Y == (m.Y + 7) * 1024 && e0.Text == null, "ins Freie: seht her");
        var e1 = Give(0, 0, 0, fort.Id); Check(e1.Other == (int)Plea.Strike && e1.X == fort.X && e1.Y == fort.Y && e1.Kind == Kind.Fortress && e1.Text == "Feste von KI 3", "auf ein gegnerisches Bauwerk: angreifen, " + e1.Text); Check(Give(0, 0, 0, foe.Id).Other == (int)Plea.Strike, "auf einen gegnerischen Krieger ebenso");
        Check(Give(0, 0, 0, hut.Id) is { Other: (int)Plea.Aid, Text: "Hütte" } && Give(1, 0, 0, hut.Id).Other == (int)Plea.Aid, "auf das eigene Haus oder das eines Verbündeten: helfen"); var e2 = Give(0, 0, 0, stone.Id); Check(e2.Other == (int)Plea.Look && e2.Text == stone.Def.Name && e2.X == stone.X, "auf ein Vorkommen: seht her, " + e2.Text);
        var post = w.Markers[0]; Check(Give(0, 0, 0, post.Id).Other == (int)Plea.Strike, "auf einen freien Markstein: einnehmen"); post.Owner = 1; Check(Give(0, 0, 0, post.Id).Other == (int)Plea.Aid, "auf den eigenen: halten"); post.Owner = -1;
        Point(w, 0, 100, 100); Point(w, 1, 100, 100); Take(); Check(seen.Count == 2 && seen[1].Player == 1, "gleich noch einmal zählt nicht, das eines anderen schon"); w.Events.Clear(); m.Step(World.BeaconPause); w.Execute(new Command { Type = Cmd.Signal, Player = 0, X = int.MaxValue, Y = int.MinValue, Target = -77 }); seen.Clear(); Take(); Check(seen.Count == 1 && seen[0].X == w.Size * 1024 - 1 && seen[0].Y == 0 && seen[0].Other == 0, "Unsinn bleibt auf der Karte");
        var old = new Meadow(7); old.Step(30); old.W.Events.Clear(); Point(old.W, 0, 50, 50); Check(old.W.Events.Count == 0 && old.W.Beacons.Count == 0, "vor den Regeln 8 gibt es sie nicht");

        Console.WriteLine("Zeichen: der Computer als Verbündeter");
        // Platz 1 ein Mensch, Platz 2 sein Verbündeter, Platz 3 ein Gegner, der nichts tut
        World Trio(int men, byte level = 3) { var s = Setup(3, 5, MapType.Freiland, level); s.PointLimit = 0; s.Slots[1].Team = s.Slots[0].Team; s.Slots[0].Type = s.Slots[2].Type = SlotType.Human; var t = new World(s); Muster(t, men); return t; }
        void Muster(World t, int men) { var p = t.Players[1]; for (int i = 0; i < men; i++) t.AddUnit(i % 3 == 0 ? Kind.Archer : Kind.Spearman, 1, (p.StartX + 6) * 1024 + i % 5 * 700, (p.StartY + 6) * 1024 + i / 5 * 700); }
        string Run(World t, int ticks, Action each = null) { string said = ""; for (int i = 0; i < ticks; i++) { t.Events.Clear(); t.Step(null); foreach (var e in t.Events) if (e.Type == Ev.Answer && e.Player == 1) said += (said == "" ? "" : " | ") + e.Text; each?.Invoke(); } return said; }
        int Near(World t, double x, double y, double r = 11) => t.Units.Count(u => u.Owner == 1 && u.IsMilitary && u.Kind != Kind.Scout && Away(u, x, y) < r);
        w = Trio(14); Run(w, 200); var me = w.Players[0]; var mate = w.Players[1]; var enemy = w.Players[2]; var home = w.Buildings.Find(b => b.Owner == 0 && b.Kind == Kind.Hall); int least = Near(w, me.StartX, me.StartY); Point(w, 0, 0, 0, home.Id); string says = Run(w, 100); Check(says == "Ich komme!" && least == 0, "er antwortet: " + says);
        int most = 0; Run(w, 1500, () => most = Math.Max(most, Near(w, me.StartX, me.StartY))); Check(most >= 12, $"und steht mit {most} Leuten vor der Markthalle, die Hilfe braucht"); Run(w, 2600); Check(Near(w, me.StartX, me.StartY) < 4 && Near(w, mate.StartX, mate.StartY, 22) > 10, $"danach geht er heim ({Near(w, me.StartX, me.StartY)} noch hier, {Near(w, mate.StartX, mate.StartY, 22)} zu Hause)");
        int mx = (me.StartX + enemy.StartX) / 2, my = (me.StartY + enemy.StartY) / 2; Point(w, 0, mx, my); says = Run(w, 100); most = 0; Run(w, 1200, () => most = Math.Max(most, Near(w, mx, my))); Check(says == "Ich bringe mein Heer dorthin." && most >= 12, $"ein Zeichen ins Freie sammelt sein Heer dort ({most} Leute): {says}");
        var goal = Trio(14); Run(goal, 200); var keep = goal.Buildings.Find(b => b.Owner == 2 && b.Kind == Kind.Hall); Point(goal, 0, 0, 0, keep.Id); says = Run(goal, 100); int left = 0; Run(goal, 3400, () => { var t = goal.Get(keep.Id); left = t == null || t.Dead ? 0 : t.Hp; }); var calm = Trio(14); Run(calm, 3700); Check(says == "Ich greife mit an!" && left < keep.MaxHp && calm.Buildings.Find(b => b.Owner == 2 && b.Kind == Kind.Hall) is { } safe && safe.Hp == safe.MaxHp, $"auf Zuruf greift er an, lange bevor er es von selbst täte (Halle {left} von {keep.MaxHp}): {says}");
        w = Trio(2); Run(w, 200); keep = w.Buildings.Find(b => b.Owner == 2 && b.Kind == Kind.Hall); Point(w, 0, 0, 0, keep.Id); says = Run(w, 600); bool stays = Near(w, enemy.StartX, enemy.StartY, 25) == 0; Muster(w, 14); most = 0; Run(w, 2600, () => most = Math.Max(most, Near(w, enemy.StartX, enemy.StartY, 14))); Check(says.StartsWith("Mein Heer ist noch zu klein") && stays && most >= 8, $"mit zwei Mann wartet er, bis er mehr hat ({most} Leute): {says}");
        w = Trio(10, 0); Run(w, 200); Point(w, 0, 0, 0, w.Buildings.Find(b => b.Owner == 2).Id); string no = Run(w, 200); Point(w, 0, 0, 0, w.Buildings.Find(b => b.Owner == 0).Id); says = Run(w, 200); Check(no == "Ich ziehe nicht in den Krieg." && says == "Ich komme!", $"ein friedlicher hilft nur: {no} {says}");
        w = Trio(3); Run(w, 200); for (int i = 0; i < 16; i++) { var k = w.AddUnit(Kind.Lancer, 2, (mate.StartX - 7) * 1024 + i % 4 * 900, (mate.StartY - 5) * 1024 + i / 4 * 900); w.Execute(new Command { Type = Cmd.AttackMove, Player = 2, Ids = new[] { k.Id }, X = mate.StartX * 1024, Y = mate.StartY * 1024 }); }
        var cries = new List<SimEvent>(); Run(w, 900, () => cries.AddRange(w.Events.FindAll(e => e.Type == Ev.Signal))); Check(cries.Count == 1 && cries[0].Player == 1 && cries[0].Other == (int)Plea.Aid && Math.Abs(cries[0].X / 1024 - mate.StartX) < 16, $"wird er überrannt, ruft er einmal um Hilfe ({cries.Count}: {(cries.Count > 0 ? cries[0].Text : "")})");
        w = Trio(14); Run(w, 200); Point(w, 2, 0, 0, w.Buildings.Find(b => b.Owner == 2).Id); Check(Run(w, 200) == "", "auf Zeichen des Gegners hört er nicht");

        Console.WriteLine("Zeichen: Überfälle"); w = new World(Raided(2, 9)); mate = w.Players[1]; for (int i = 0; i < 20; i++) w.AddUnit(i % 2 == 0 ? Kind.Archer : Kind.Spearman, 1, (mate.StartX + 2) * 1024 + i % 5 * 700, (mate.StartY + 2) * 1024 + i / 5 * 700); Run(w, 700);
        int Side(int x, int y) { int dx = 2 * (x - w.KeepX) + 1, dy = 2 * (y - w.KeepY) + 1; return Math.Abs(dx) > Math.Abs(dy) ? dx > 0 ? 1 : 3 : dy < 0 ? 0 : 2; } int Count(int side) => w.Units.Count(u => u.Owner == 1 && u.IsMilitary && u.Kind != Kind.Scout && Side(u.X >> 10, u.Y >> 10) == side);
        int far = mate.StartX < w.KeepX ? 1 : 3, before = Count(far); Point(w, 0, w.KeepX + (far == 1 ? 1 : -1) * (w.KeepR + 5), w.KeepY); says = Run(w, 60); most = 0; Run(w, 900, () => most = Math.Max(most, Count(far))); Check(says == $"Ich verstärke den {World.SideNames[far]}." && before < 4 && most >= 10, $"seine Leute gehen auf die Seite, auf die man zeigt ({before} vorher, {most} danach): {says}");
        Run(w, 1500); Check(w.Bands.Count > 0 || Count(far) < most / 2, $"und danach zurück ({Count(far)})"); Run(w, 40); Point(w, 0, w.KeepX, w.KeepY); says = Run(w, 60); Check(says.StartsWith("Im Hof") || says.StartsWith("Meine Leute"), "in den Hof gezeigt: " + says);
    }
}
