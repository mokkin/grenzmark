using System;
using System.Collections.Generic;
using System.Linq;
using Grenzmark.Net;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Belagerungsgerät ausbessern: Siedler von Hand, der Werkhof in seiner Nähe, zum halben Preis und nur mit Material.</summary>
    static void RepairTests()
    {
        Console.WriteLine("Geräte ausbessern"); const int F = 1024; World w = null; int ox = 0, oy = 0;
        void Fresh(int rules = GameSetup.Latest, bool allies = false)
        {
            var s = Setup(2, 5, MapType.Freiland); s.PointLimit = 0; s.Rules = rules; foreach (var p in s.Slots) { if (p.Type == SlotType.Ai) p.Type = SlotType.Human; if (allies) p.Team = 0; } w = new World(s);
            for (int i = 0; i < 2; i++) { w.Players[i].Era = 3; for (int k = 0; k < 4; k++) w.Players[i].Stock[k] = 1000; } const int n = 40; ox = oy = w.Size / 2 - n / 2;
            foreach (var l in new[] { w.Nodes, w.Markers, w.Animals }) foreach (var e in l) if (e.X >> 10 >= ox && e.X >> 10 < ox + n && e.Y >> 10 >= oy && e.Y >> 10 < oy + n) e.Dead = true; w.Markers.RemoveAll(e => e.Dead);
            for (int b = 0; b < n; b++) for (int a = 0; a < n; a++) { int t = (oy + b) * w.Size + ox + a; w.Occ[t] = 0; w.Block[t] = 0; w.Ground[t] = Ground.Grass; } Step(2);
        }
        Entity B(Kind k, int x, int y, int owner = 0) => w.AddBuilding(k, owner, ox + x, oy + y, true);
        Entity U(Kind k, int x, int y, int owner = 0) => w.AddUnit(k, owner, (ox + x) * F + 512, (oy + y) * F + 512);
        void Order(IEnumerable<Entity> who, Cmd c, int x = 0, int y = 0, int target = 0, int arg = 0, bool append = false) { var l = who.ToArray(); w.Execute(new Command { Type = c, Player = (byte)l[0].Owner, Ids = l.Select(e => e.Id).ToArray(), X = (ox + x) * F + 512, Y = (oy + y) * F + 512, Target = target, Arg = (byte)arg, Append = append }); }
        int Until(int ticks, Func<bool> done) { for (int i = 1; i <= ticks; i++) { Step(1); if (done()) return i; } return -1; }
        void Step(int ticks) { for (int i = 0; i < ticks; i++) { w.Step(null); w.Events.Clear(); } }
        int[] Stock(int p = 0) => (int[])w.Players[p].Stock.Clone(); string Off(int[] a, int p = 0) => string.Join("/", Enumerable.Range(1, 3).Select(i => a[i] - w.Players[p].Stock[i]));

        foreach (var k in new[] { Kind.Ram, Kind.SiegeTower, Kind.BoltThrower, Kind.Catapult, Kind.Cannon })
        {
            Fresh(); var t = U(k, 20, 20); var man = U(Kind.Settler, 14, 20); t.Hp = 1; var had = Stock(); var c = w.CostOf(0, k); var quote = w.Mending(t); Order(new[] { man }, Cmd.Assist, target: t.Id); bool near = false; int n = Until(2400, () => { near |= man.Working; return t.Hp >= t.MaxHp; });
            int wood = had[1] - w.Players[0].Stock[1], silver = had[3] - w.Players[0].Stock[3]; Check(n > 0 && near && wood == quote.Wood && silver == quote.Silver && Math.Abs(wood - c.Wood / 2) <= 1 && Math.Abs(silver - c.Silver / 2) <= 1 && had[2] == w.Players[0].Stock[2], $"{t.Def.Name}: ein Siedler richtet ihn in {n / 20} s her, kostet {wood} Holz und {silver} Silber");
            Step(3); Check(man.Order == Grenzmark.Sim.Order.Idle, "danach hat er frei");
        }
        // Mehrere zusammen sind schneller, und danach geht es beim nächsten weiter
        Fresh(); var one = U(Kind.Catapult, 20, 20); var two = U(Kind.Cannon, 24, 20); var crew = Enumerable.Range(0, 4).Select(i => U(Kind.Settler, 16, 18 + i)).ToArray(); one.Hp = two.Hp = 5; Order(crew, Cmd.Assist, target: one.Id); int first = Until(900, () => one.Hp == one.MaxHp); int second = Until(900, () => two.Hp == two.MaxHp); Check(first is > 0 and < 250 && second > 0, $"vier Siedler brauchen {first / 20} s, das zweite Geschütz richten sie gleich mit her ({second / 20} s)");
        // Ohne Silber geht es nicht weiter, mit Silber schon
        Fresh(); one = U(Kind.Cannon, 20, 20); var smith = U(Kind.Settler, 18, 20); one.Hp = 5; w.Players[0].Stock[3] = 10; Order(new[] { smith }, Cmd.Assist, target: one.Id); Step(900); int stuck = one.Hp; Check(stuck < one.MaxHp && stuck > 5 && w.Lacking(one, 0) == 3 && !smith.Working && smith.Order == Grenzmark.Sim.Order.Repair, $"geht das Silber aus, ruht die Arbeit bei {stuck} von {one.MaxHp}"); w.Players[0].Stock[3] = 500; Check(Until(900, () => one.Hp == one.MaxHp) > 0, "mit neuem Silber geht sie weiter");
        // Er folgt dem Gerät, wenn es wegrollt
        Fresh(); one = U(Kind.Ram, 20, 20); smith = U(Kind.Settler, 18, 20); one.Hp = 20; Order(new[] { smith }, Cmd.Assist, target: one.Id); Step(60); Order(new[] { one }, Cmd.Move, 32, 24); Check(Until(2400, () => one.Hp == one.MaxHp) > 0 && FMath.Dist(smith.X, smith.Y, one.X, one.Y) < 2 * F, "rollt das Gerät weiter, geht er mit");
        // Angestellt: erst das Gerät, dann Holz
        Fresh(); one = U(Kind.Ram, 20, 20); smith = U(Kind.Settler, 18, 20); one.Hp = 150; Order(new[] { smith }, Cmd.Assist, target: one.Id); Order(new[] { smith }, Cmd.Move, 30, 30, append: true); Check(smith.Order == Grenzmark.Sim.Order.Repair && Until(1500, () => smith.Order == Grenzmark.Sim.Order.Idle && (smith.X >> 10) - ox == 30) > 0 && one.Hp == one.MaxHp, "ein angestellter Befehl kommt danach an die Reihe");
        // Der Werkhof bessert aus, was neben ihm steht, und nur das
        Fresh(); var yard = B(Kind.Workshop, 18, 18); one = U(Kind.Catapult, 23, 19); two = U(Kind.Catapult, 32, 30); var foe = U(Kind.Catapult, 16, 17, 1); foreach (var u in new[] { foe }) u.NextAttack = int.MaxValue; one.NextAttack = two.NextAttack = int.MaxValue; one.Hp = two.Hp = foe.Hp = 30; var before = Stock(); int done = Until(900, () => one.Hp == one.MaxHp); Check(done > 0 && two.Hp == 30 && foe.Hp <= 30, $"der Werkhof richtet her, was in seiner Nähe steht ({done / 20} s, {Off(before)}), Fernes und Fremdes nicht");
        // Verbündete helfen einander; gegnerisches Gerät rührt niemand an
        Fresh(allies: true); one = U(Kind.Catapult, 20, 20, 1); smith = U(Kind.Settler, 18, 20); one.Hp = 10; before = Stock(1); var mine = Stock(); Order(new[] { smith }, Cmd.Assist, target: one.Id); Check(Until(900, () => one.Hp == one.MaxHp) > 0 && Off(before, 1) == "0/0/0" && Off(mine) != "0/0/0", $"Siedler helfen auch Verbündeten, auf eigene Kosten ({Off(mine)})");
        Fresh(); one = U(Kind.Ram, 20, 20, 1); smith = U(Kind.Settler, 18, 20); one.Hp = 10; Order(new[] { smith }, Cmd.Assist, target: one.Id); Check(smith.Order != Grenzmark.Sim.Order.Repair, "gegnerisches Gerät nicht");
        // Läutet die Glocke, geht es nach der Entwarnung weiter
        Fresh(); B(Kind.Tower, 12, 20); one = U(Kind.Ram, 20, 20); smith = U(Kind.Settler, 18, 20); one.Hp = 10; Order(new[] { smith }, Cmd.Assist, target: one.Id); Step(40); w.Execute(new Command { Type = Cmd.Bell, Player = 0, Arg = 1 }); Step(300); bool safe = smith.Inside != 0; w.Execute(new Command { Type = Cmd.Bell, Player = 0, Arg = 0 }); Check(safe && Until(2000, () => one.Hp == one.MaxHp) > 0, "nach der Entwarnung macht er am Gerät weiter");
        // Nach alten Regeln bleibt alles beim Alten
        Fresh(8); yard = B(Kind.Workshop, 18, 18); one = U(Kind.Catapult, 23, 19); smith = U(Kind.Settler, 24, 22); one.Hp = 30; Order(new[] { smith }, Cmd.Assist, target: one.Id); Step(400); Check(one.Hp == 30, "nach den Regeln 8 bessert niemand Geräte aus");
        // Der Computer richtet sein Gerät zu Hause her
        var ai = Setup(2, 9, MapType.Freiland); ai.PointLimit = 0; w = new World(ai); var bot = w.Players.First(p => p.IsAi); bot.Era = 3; for (int k = 0; k < 4; k++) bot.Stock[k] = 3000; for (int i = 0; i < 6; i++) w.AddUnit(Kind.Settler, bot.Id, bot.StartX * F + 512 + i * 300, (bot.StartY + 5) * F); var gun = w.AddUnit(Kind.Catapult, bot.Id, (bot.StartX + 5) * F, (bot.StartY + 5) * F); gun.Hp = 20; bool sent = false; Check(Until(3000, () => { sent |= w.Units.Exists(u => u.Order == Grenzmark.Sim.Order.Repair && u.Target == gun.Id); return gun.Hp == gun.MaxHp; }) > 0 && sent, "der Computer schickt einen Siedler zu seinem beschädigten Geschütz");
    }
}
