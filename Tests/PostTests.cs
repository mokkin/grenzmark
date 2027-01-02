using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Grenzmark.Net;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Besatzung in Wachturm und Feste, wehrhafte Siedler, „Stellung halten“ und „Gebiet bewachen“. Freies Feld von 40 mal 40, Spieler 0 gegen 1, beide von Hand geführt.</summary>
    static void PostTests()
    {
        Console.WriteLine("Besatzung, Siedler, Stellung und Gebiet"); const int F = 1024; World w = null; int ox = 0, oy = 0;
        void Fresh(int rules = GameSetup.Latest)
        {
            var s = Setup(2, 5, MapType.Freiland); s.PointLimit = 0; s.Rules = rules; foreach (var p in s.Slots) if (p.Type == SlotType.Ai) p.Type = SlotType.Human; w = new World(s);
            for (int i = 0; i < 2; i++) { w.Players[i].Era = 3; for (int k = 0; k < 4; k++) w.Players[i].Stock[k] = 9999; } const int n = 40; ox = oy = w.Size / 2 - n / 2;
            foreach (var l in new[] { w.Nodes, w.Markers, w.Animals }) foreach (var e in l) if (e.X >> 10 >= ox && e.X >> 10 < ox + n && e.Y >> 10 >= oy && e.Y >> 10 < oy + n) e.Dead = true; w.Markers.RemoveAll(e => e.Dead);
            for (int b = 0; b < n; b++) for (int a = 0; a < n; a++) { int t = (oy + b) * w.Size + ox + a; w.Occ[t] = 0; w.Block[t] = 0; w.Ground[t] = Ground.Grass; } Step(2);
        }
        Entity B(Kind k, int x, int y, int owner = 0) => w.AddBuilding(k, owner, ox + x, oy + y, true);
        // Gegnerische Heilkundige sind hier nur Köder: Sie bekehren niemanden
        Entity U(Kind k, int x, int y, int owner = 0) { var e = w.AddUnit(k, owner, (ox + x) * F + 512, (oy + y) * F + 512); if (k == Kind.Healer && owner != 0) e.Devout = int.MaxValue; return e; }
        Entity Tough(Entity e, int hp = 99999) { e.MaxHp = e.Hp = hp; return e; }
        void Order(IEnumerable<Entity> who, Cmd c, int x = 0, int y = 0, int target = 0, int arg = 0) { var l = who.ToArray(); w.Execute(new Command { Type = c, Player = (byte)l[0].Owner, Ids = l.Select(e => e.Id).ToArray(), X = (ox + x) * F + 512, Y = (oy + y) * F + 512, Target = target, Arg = (byte)arg }); }
        void Go(Entity e, Cmd c, int x = 0, int y = 0, int target = 0, int arg = 0) => Order(new[] { e }, c, x, y, target, arg);
        bool Step(int ticks, Func<bool> done = null) { for (int i = 0; i < ticks; i++) { w.Step(null); w.Events.Clear(); if (done != null && done()) return true; } return done == null; }
        double Off(Entity e, double x, double y) => Math.Sqrt(Math.Pow(e.X / 1024.0 - ox - x - .5, 2) + Math.Pow(e.Y / 1024.0 - oy - y - .5, 2));
        string Where(IEnumerable<Entity> l) => string.Join(" ", l.Select(e => $"{e.X / 1024.0 - ox:0.0}|{e.Y / 1024.0 - oy:0.0}"));
        Entity[] Row(Kind k, int n, int x, int y, int owner = 0) => Enumerable.Range(0, n).Select(i => U(k, x + i % 8, y + i / 8, owner)).ToArray();

        // ---------------------------------------------------------------- Besatzung
        Fresh(); var tower = B(Kind.Tower, 20, 20); var bows = Row(Kind.Archer, 7, 14, 14); Order(bows, Cmd.Board, target: tower.Id);
        Check(Step(600, () => tower.Crew.Count == 5) && w.Units.Count(u => u.Owner == 0 && u.Kind == Kind.Archer) == 2, $"fünf Schützen beziehen den Turm, zwei bleiben draußen ({tower.Crew.Count})"); Step(40); int pop = w.Players[0].Pop; Step(40); Check(w.Players[0].Pop == pop && bows.All(b => !b.Dead), "wer drinnen ist, zählt weiter zur Bevölkerung");
        int Harm(int inside, Kind k, Kind at = Kind.Tower) { Fresh(); var t = B(at, 20, 20); var l = Row(k, inside, 14, 14); if (inside > 0) { Order(l, Cmd.Board, target: t.Id); Step(900, () => t.Crew.Count == inside); } var foe = Tough(U(Kind.Healer, 26, 20, 1)); int hp = foe.Hp; Step(600); return hp - foe.Hp; }
        int bare = Harm(0, Kind.Archer), five = Harm(5, Kind.Archer), hands = Harm(5, Kind.Settler); Check(bare > 0 && five > bare * 2 && hands > bare * 5 / 4 && hands < five, $"Schaden in 30 s: leerer Turm {bare}, mit fünf Schützen {five}, mit fünf Siedlern {hands}");
        int keep = Harm(0, Kind.Archer, Kind.Fortress), full = Harm(12, Kind.Crossbow, Kind.Fortress); Check(full > keep * 3 / 2, $"Feste leer {keep}, mit zwölf Armbrüsten {full}");
        // Reichweite: höher als zu Fuß
        Fresh(); tower = B(Kind.Tower, 20, 20); var one = U(Kind.Archer, 18, 18); Go(one, Cmd.Board, target: tower.Id); Step(300, () => tower.Crew.Count == 1); tower.NextAttack = int.MaxValue; var mark = Tough(U(Kind.Healer, 26, 20, 1)); int at = w.RangeOf(one); Check(at == Defs.Get(Kind.Archer).Range + 1536, "vom Turm reicht der Bogen anderthalb Felder weiter"); Check(Step(100, () => mark.Hp < mark.MaxHp), "und trifft auf sechs Felder");
        // Feste nimmt auch Reiter, der Turm nicht; Geschütze bleiben draußen; Fremde auch
        Fresh(); tower = B(Kind.Tower, 20, 20); var fort = B(Kind.Fortress, 26, 20); var rider = U(Kind.Rider, 18, 18); var ram = U(Kind.Ram, 17, 18); var alien = U(Kind.Archer, 16, 18, 1); Check(!w.Boards(rider, tower) && w.Boards(rider, fort) && !w.Boards(ram, fort) && !w.Boards(alien, tower) && w.Boards(U(Kind.Settler, 15, 18), tower), "in den Turm nur Fußvolk, in die Feste auch Reiter, Geschütze nirgends");
        alien.Dead = true; Order(new[] { rider, ram }, Cmd.Board, target: fort.Id); Check(Step(500, () => fort.Crew.Contains(rider)) && ram.Order == Grenzmark.Sim.Order.Idle, "der Reiter sitzt in der Feste, der Rammbock steht, wo er stand");
        // Voll: der Rest geht in den nächsten Turm
        Fresh(); tower = B(Kind.Tower, 20, 20); var second = B(Kind.Tower, 24, 20); bows = Row(Kind.Archer, 8, 14, 14); Order(bows, Cmd.Board, target: tower.Id); Check(Step(700, () => tower.Crew.Count == 5 && second.Crew.Count == 3), $"acht Schützen auf zwei Türme: {tower.Crew.Count} und {second.Crew.Count}");
        // Heraus: alle, einzeln, und wieder hinein
        var single = tower.Crew[2]; Go(tower, Cmd.Unload, target: single.Id); Step(1); Check(single.Inside == 0 && tower.Crew.Count == 4 && w.Units.Contains(single), "einer allein kommt heraus"); Go(tower, Cmd.Unload); Check(Step(120, () => tower.Crew.Count == 0) && second.Crew.Count == 3, "alle heraus, der andere Turm bleibt besetzt"); Step(200); var outside = bows.Where(b => b.Inside == 0).ToArray(); Check(outside.Length == 5 && outside.Select(b => (b.X >> 10, b.Y >> 10)).Distinct().Count() == 5 && outside.All(b => Off(b, 20, 18) < 4.5), "sie stehen vor der Tür, jeder auf seinem Feld: " + Where(outside));
        // Erholung, mit Heilkundiger schneller
        int Rest(bool nun) { Fresh(); var t = B(Kind.Tower, 20, 20); var a = U(Kind.Archer, 19, 18); a.Hp = 5; var l = new List<Entity> { a }; if (nun) l.Add(U(Kind.Healer, 18, 18)); Order(l, Cmd.Board, target: t.Id); Step(300, () => t.Crew.Count == l.Count); a.Hp = 5; Step(400); return a.Hp - 5; }
        int alone = Rest(false), nursed = Rest(true); Check(alone >= 9 && nursed >= alone * 2 - 2, $"Verletzte erholen sich drinnen: {alone} in 20 s, mit Heilkundiger {nursed}");
        // Der Turm fällt: Die Besatzung steht verletzt im Freien
        Fresh(); tower = B(Kind.Tower, 20, 20); bows = Row(Kind.Archer, 5, 14, 16); Order(bows, Cmd.Board, target: tower.Id); Step(500, () => tower.Crew.Count == 5); tower.Hp = 1; var stone = U(Kind.Catapult, 20, 28, 1); Go(stone, Cmd.Attack, target: tower.Id); Check(Step(800, () => tower.Dead), "der Turm wird zerstört"); Step(2); Check(bows.All(b => b.Dead || b.Inside == 0 && b.Hp < b.MaxHp && w.Units.Contains(b)) && bows.Any(b => !b.Dead), "die Schützen kommen verletzt heraus: " + string.Join(" ", bows.Select(b => b.Hp)));
        // Abgerissen: unverletzt
        Fresh(); tower = B(Kind.Tower, 20, 20); one = U(Kind.Archer, 18, 18); Go(one, Cmd.Board, target: tower.Id); Step(300, () => tower.Crew.Count == 1); Go(tower, Cmd.Delete); Step(2); Check(one.Inside == 0 && one.Hp == one.MaxHp && !one.Dead, "beim Abriss geschieht ihnen nichts");
        // Sammelpunkt auf dem Turm
        Fresh(); tower = B(Kind.Tower, 20, 20); var range = B(Kind.Range, 12, 12); B(Kind.Hut, 5, 5); B(Kind.Hut, 5, 8); Step(2); Go(range, Cmd.Rally, 20, 20, tower.Id); Go(range, Cmd.Train, arg: (int)Kind.Archer); Go(range, Cmd.Train, arg: (int)Kind.Archer); Check(Step(3000, () => tower.Crew.Count == 2), "Sammelpunkt auf dem Turm: Neue beziehen ihn gleich");
        // Unterwegs wird der Turm zerstört oder umbefohlen
        Fresh(); tower = B(Kind.Tower, 20, 20); one = U(Kind.Archer, 8, 8); Go(one, Cmd.Board, target: tower.Id); Step(60); Go(tower, Cmd.Delete); Step(30); Check(one.Order == Grenzmark.Sim.Order.Idle && one.Inside == 0, "ist der Turm fort, bleibt der Schütze stehen");
        // Ein Turm ringsum verbaut: niemand geht verloren
        Fresh(); tower = B(Kind.Tower, 20, 20); one = U(Kind.Archer, 18, 18); Go(one, Cmd.Board, target: tower.Id); Step(300, () => tower.Crew.Count == 1); for (int x = 14; x <= 26; x++) for (int y = 14; y <= 26; y++) if ((x != 20 || y != 20) && w.Occ[(oy + y) * w.Size + ox + x] == 0) B(Kind.Wall, x, y); Go(tower, Cmd.Unload); Step(100); Check(tower.Crew.Count == 1 || one.Inside == 0 && w.Units.Contains(one), "ist alles zugebaut, bleibt er drinnen oder findet einen Platz");

        // ---------------------------------------------------------------- Siedler
        double Wreck(int men, Kind k) { Fresh(); var e = U(k, 20, 20, 1); if (k != Kind.Ram) e.NextAttack = int.MaxValue; var l = Row(Kind.Settler, men, 17, 18); Order(l, Cmd.Attack, target: e.Id); int t0 = w.Tick; return Step(3000, () => e.Dead) ? (w.Tick - t0) / 20.0 : -1; }
        double solo = Wreck(1, Kind.Catapult), five5 = Wreck(5, Kind.Catapult), ram5 = Wreck(5, Kind.Ram); Check(solo > 15 && solo < 30 && five5 > 0 && five5 < 9 && ram5 > 0 && ram5 < 16, $"Steinwerfer: ein Siedler {solo:0.0} s, fünf {five5:0.0} s; Rammbock mit fünf {ram5:0.0} s");
        double Duel(Kind k) { Fresh(); var e = U(k, 20, 20, 1); var s = U(Kind.Settler, 20, 21); Go(s, Cmd.Attack, target: e.Id); Step(1200, () => e.Dead || s.Dead); return s.Dead ? (double)e.Hp / e.MaxHp : 0; } double sword = Duel(Kind.Swordsman), spear = Duel(Kind.Spearman); Check(sword > .8 && spear > .3, $"gegen Truppen bleiben sie schwach: Schildkämpfer behält {sword:P0}, Speerträger {spear:P0} seines Lebens");
        // Von selbst: Untätige und Arbeitende in der Nähe gehen auf ein unbewachtes Geschütz los, danach zurück an die Arbeit
        Fresh(); var field = B(Kind.Field, 16, 16); var farmer = U(Kind.Settler, 16, 15); Go(farmer, Cmd.Gather, target: field.Id); Step(200); farmer.CarryAmount = 4; var idle = Row(Kind.Settler, 3, 18, 14); var gun = U(Kind.Catapult, 19, 19, 1); gun.NextAttack = int.MaxValue; bool manned = true; Check(Step(700, () => { manned &= w.WorkerOf(field) == farmer; return gun.Dead; }), "Siedler zerlegen einen Steinwerfer, der neben ihrem Acker auffährt"); Step(200); Check(manned && w.WorkerOf(field) == farmer && farmer.Order == Grenzmark.Sim.Order.Gather && farmer.CarryAmount >= 4, "danach steht der Bauer wieder auf seinem Acker, der die ganze Zeit seiner blieb");
        Fresh(); idle = Row(Kind.Settler, 3, 18, 14); gun = U(Kind.Catapult, 19, 19, 1); gun.NextAttack = int.MaxValue; var guard = Row(Kind.Swordsman, 6, 18, 20, 1); foreach (var g in guard) { g.NextAttack = int.MaxValue; g.Def.ToString(); } Step(20); Check(idle.All(s => s.Target != gun.Id), "an ein bewachtes Geschütz wagen sie sich nicht von selbst");
        // Schlägt zurück und arbeitet weiter
        Fresh(); B(Kind.Depot, 10, 10); var wood = w.AddNode(Kind.Tree, ox + 16, oy + 16); var cutter = Tough(U(Kind.Settler, 15, 16), 200); Go(cutter, Cmd.Gather, target: wood.Id); Step(100); var scout = U(Kind.Scout, 15, 18, 1); Go(scout, Cmd.Attack, target: cutter.Id); int s0 = scout.Hp; Check(Step(600, () => scout.Hp < s0 - 5), "ein angegriffener Holzfäller schlägt zurück"); Go(scout, Cmd.Move, 36, 36); Step(300); Check(cutter.Order == Grenzmark.Sim.Order.Gather && cutter.Target == wood.Id, "zieht der Angreifer ab, fällt er weiter Holz: " + cutter.Order);
        Fresh(); var runner = Tough(U(Kind.Settler, 15, 16), 300); scout = U(Kind.Scout, 15, 18, 1); Go(scout, Cmd.Attack, target: runner.Id); Go(runner, Cmd.Move, 32, 32); Step(200); Check(runner.Order == Grenzmark.Sim.Order.Move && Off(runner, 15, 16) > 5, "auf der Flucht dreht er nicht um");

        // ---------------------------------------------------------------- Stellung halten
        Fresh(); var men = Row(Kind.Swordsman, 4, 16, 16).Concat(Row(Kind.Archer, 4, 16, 14)).ToArray(); Order(men, Cmd.Hold, arg: 1); var lure = Tough(U(Kind.Spearman, 18, 23, 1)); lure.NextAttack = int.MaxValue; var from = men.Select(m => (m.X, m.Y)).ToArray(); Step(600);
        Check(men.All(m => m.Watch == Watch.Hold) && men.Where((m, i) => Math.Abs(m.X - from[i].X) + Math.Abs(m.Y - from[i].Y) > 700).Count() == 0, "Stellung halten: Niemand geht auf den Feind los, der sieben Felder entfernt steht"); Fresh(); men = Row(Kind.Swordsman, 4, 16, 16); lure = Tough(U(Kind.Spearman, 18, 21, 1)); lure.NextAttack = int.MaxValue; Step(100); Check(men.Any(m => m.Order == Grenzmark.Sim.Order.Attack), "ohne den Befehl tun sie es");
        Fresh(); bows = Row(Kind.Archer, 4, 16, 16); Order(bows, Cmd.Hold, arg: 1); lure = Tough(U(Kind.Healer, 18, 20, 1)); int h0 = lure.Hp; Step(200); Check(lure.Hp < h0, "wer in Reichweite kommt, wird beschossen"); Go(lure, Cmd.Move, 18, 38); Step(700); Check(bows.All(b => Off(b, 17.5, 16) < 2.6), "flieht er, setzt niemand nach: " + Where(bows));
        // Marsch nimmt die Stellung mit, Angriffsmarsch hebt sie auf, ein Angriffsbefehl ruht sie nur
        Order(bows, Cmd.Move, 24, 24); Step(500); Check(bows.All(b => b.Watch == Watch.Hold && Off(b, 24, 24) < 3 && Math.Abs(b.PostX - b.X) + Math.Abs(b.PostY - b.Y) < 2000), "nach einem Marsch halten sie die neue Stellung"); lure.Dead = true; var prey = Tough(U(Kind.Healer, 24, 34, 1), 30); Go(bows[0], Cmd.Attack, target: prey.Id); Check(Step(900, () => prey.Dead), "auf Befehl greift er auch weiter weg an"); Check(Step(500, () => Off(bows[0], 24, 24) < 3 && bows[0].Order == Grenzmark.Sim.Order.Idle) && bows[0].Watch == Watch.Hold, "und kehrt in die Stellung zurück"); Order(bows, Cmd.AttackMove, 30, 30); Check(bows.All(b => b.Watch == Watch.None), "Angriffsmarsch hebt sie auf"); Order(bows, Cmd.Hold, arg: 1); Order(bows, Cmd.Hold); Check(bows.All(b => b.Watch == Watch.None), "noch einmal gedrückt ebenso");
        // Mitten im Marsch
        Fresh(); one = U(Kind.Spearman, 5, 5); Go(one, Cmd.Move, 35, 35); Step(100); Go(one, Cmd.Hold, arg: 1); int x0 = one.X, y0 = one.Y; Step(300); Check(Math.Abs(one.X - x0) + Math.Abs(one.Y - y0) < 200, "mitten im Marsch bleibt er sofort stehen"); Go(U(Kind.Settler, 8, 8), Cmd.Hold, arg: 1); Check(w.Units.Where(u => u.Kind == Kind.Settler).All(u => u.Watch == Watch.None), "Siedler halten keine Stellung");

        // ---------------------------------------------------------------- Gebiet bewachen
        Fresh(); men = Row(Kind.Swordsman, 6, 4, 4).Concat(Row(Kind.Archer, 6, 4, 6)).ToArray(); Order(men, Cmd.Guard, 20, 20, arg: 7); Check(Step(1200, () => men.All(m => m.Order == Grenzmark.Sim.Order.Idle)), "alle beziehen das Gebiet"); Check(men.All(m => Off(m, 20, 20) < 7) && men.Select(m => (m.X >> 10, m.Y >> 10)).Distinct().Count() == 12, "und verteilen sich darin: " + Where(men)); double inner = men.Where(m => m.Def.Pierce).Average(m => Off(m, 20, 20)), outer = men.Where(m => !m.Def.Pierce).Average(m => Off(m, 20, 20)); Check(inner < outer, $"Schützen stehen in der Mitte ({inner:0.0}), Nahkämpfer außen ({outer:0.0})"); double close = 99; foreach (var a in men) foreach (var b in men) if (a.Id < b.Id) close = Math.Min(close, Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2)) / 1024); Check(close > 1.9 && outer > 3.8, $"mit Abstand ({close:0.0} Felder zum Nächsten)");
        var posts = men.Select(m => (m.X, m.Y)).ToArray(); lure = Tough(U(Kind.Healer, 20, 36, 1)); Step(300); Check(men.All(m => m.Order == Grenzmark.Sim.Order.Idle), "ein Feind außerhalb lässt sie ruhig"); Go(lure, Cmd.Move, 20, 24); Check(Step(400, () => men.Count(m => m.Order == Grenzmark.Sim.Order.Attack) >= 8), "betritt er das Gebiet, greifen sie an"); Step(200); Go(lure, Cmd.Move, 20, 38); double far = 0; for (int i = 0; i < 700; i++) { w.Step(null); far = Math.Max(far, men.Max(m => Off(m, 20, 20))); }
        Check(far < 9.5, $"sie verlassen das Gebiet nicht (höchstens {far:0.0} Felder von der Mitte bei Umkreis 7)"); Step(400); Check(men.Where((m, i) => Math.Abs(m.X - posts[i].X) + Math.Abs(m.Y - posts[i].Y) > 1500).Count() == 0, "und stehen danach wieder auf ihren Plätzen");
        // Angelockt mit Schüssen von außen
        Fresh(); men = Row(Kind.Swordsman, 5, 18, 18); foreach (var m in men) Tough(m); Order(men, Cmd.Guard, 20, 20, arg: 5); Step(300); var tease = Tough(U(Kind.Archer, 20, 29, 1)); far = 0; Go(tease, Cmd.Attack, target: men[0].Id); for (int i = 0; i < 900; i++) { w.Step(null); far = Math.Max(far, men.Max(m => Off(m, 20, 20))); } Check(far < 7.5, $"auch Beschuss lockt sie nicht hinaus ({far:0.0} bei Umkreis 5)");
        // Auf dem Weg dorthin nicht ablenken lassen, im Gebiet sofort kämpfen
        Fresh(); one = Tough(U(Kind.Swordsman, 4, 4)); lure = Tough(U(Kind.Healer, 8, 11, 1)); prey = U(Kind.Healer, 24, 24, 1); Go(one, Cmd.Guard, 24, 22, arg: 5); Check(Step(900, () => prey.Dead) && lure.Hp == lure.MaxHp, "unterwegs geht er am Feind vorbei, im Gebiet schlägt er zu"); Go(one, Cmd.Move, 10, 30); Check(one.Watch == Watch.None, "ein Marschbefehl entlässt ihn"); Go(one, Cmd.Guard, 24, 22, arg: 200); Check(one.WardR == World.GuardMax * F, "der Umkreis ist begrenzt");
        // Feindliche Bauten im Gebiet, Heilkundige, unerreichbare Mitte
        Fresh(); men = Row(Kind.Swordsman, 4, 16, 16); Order(men, Cmd.Guard, 20, 20, arg: 6); var hut = B(Kind.Hut, 21, 21, 1); hut.Hp = 60; Check(Step(900, () => hut.Dead), "feindliche Häuser im Gebiet fallen"); var nun2 = U(Kind.Healer, 18, 18); Go(nun2, Cmd.Guard, 20, 20, arg: 5); Step(200); var hurt = Tough(U(Kind.Spearman, 23, 20), 60); hurt.Hp = 10; var lost = Tough(U(Kind.Spearman, 20, 34), 60); lost.Hp = 10; Check(Step(1500, () => hurt.Hp >= 60) && lost.Hp == 10 && Off(nun2, 20, 20) < 7, "Heilkundige versorgen im Gebiet und laufen niemandem nach");
        Fresh(); B(Kind.Fortress, 19, 19); men = Row(Kind.Spearman, 8, 10, 10); Order(men, Cmd.Guard, 20, 20, arg: 5); Check(Step(900, () => men.All(m => m.Order == Grenzmark.Sim.Order.Idle)) && men.Select(m => (m.X >> 10, m.Y >> 10)).Distinct().Count() >= 7, "ein Haus in der Mitte: Sie stellen sich ringsum auf: " + Where(men));
        // Auf der Mauer
        Fresh(); for (int x = 14; x <= 24; x++) B(Kind.Wall, x, 20); B(Kind.Stair, 18, 19); Step(20); bows = Row(Kind.Archer, 4, 14, 14); Order(bows, Cmd.Guard, 19, 20, arg: 5); Check(Step(1500, () => bows.All(b => b.Up && b.Order == Grenzmark.Sim.Order.Idle)), "auf die Mauer gezeigt, wachen Schützen oben"); lure = Tough(U(Kind.Healer, 19, 25, 1)); Step(400); Check(lure.Hp < lure.MaxHp && bows.All(b => b.Up), "schießen von dort und bleiben oben");
        // Viele Leute kosten nicht mehr Rechenzeit als sonst
        Fresh(); men = Row(Kind.Spearman, 60, 8, 8); Order(men, Cmd.Guard, 20, 20, arg: 10); Step(900); var clock = System.Diagnostics.Stopwatch.StartNew(); Step(600); double ms = clock.Elapsed.TotalMilliseconds / 600; Check(ms < 3, $"60 Wächter kosten {ms:0.00} ms je Takt");

        // ---------------------------------------------------------------- Ältere Spielstände, Prüfsumme, Übertragung
        foreach (int rules in new[] { 1, 2 }) { Fresh(rules); tower = B(Kind.Tower, 20, 20); one = U(Kind.Archer, 18, 18); Go(one, Cmd.Board, target: tower.Id); Go(one, Cmd.Hold, arg: 1); Go(one, Cmd.Guard, 10, 10, arg: 5); Step(200); Check(tower.Crew == null && one.Inside == 0 && one.Watch == Watch.None && Off(one, 18, 18) < 1, $"Regeln {rules}: Die neuen Befehle bewirken nichts"); }
        for (int rules = 1; rules <= GameSetup.Latest; rules++) { var g = new SaveGame { Setup = Setup(2, 3, MapType.Heide) }; g.Setup.Rules = rules; g.Turns.Add(new List<Command> { new Command { Type = Cmd.Guard, Ids = new[] { 7 }, X = 5, Y = 6, Arg = 9 } }); var m = new MemoryStream(); g.Write(m, rules); m.Position = 0; var r = SaveGame.Read(m); Check(r.Setup.Rules == rules && r.Turns[0][0].Type == Cmd.Guard && r.Turns[0][0].Arg == 9, $"Spielstand mit Regeln {rules} bleibt dabei"); }
        Fresh(); one = U(Kind.Archer, 18, 18); uint c0 = w.Checksum(); one.Watch = Watch.Hold; Check(w.Checksum() != c0, "die Prüfsumme sieht den Dauerbefehl");
        // Im Schiff: Kriegsschiffe bewachen Wasser – nur, dass nichts abstürzt und sie dort ankommen
        var sea = Setup(2, 7, MapType.Binnenmeer); sea.PointLimit = 0; w = new World(sea); int sx = -1, sy = -1; for (int i = 0; i < w.Size * w.Size && sx < 0; i++) { int x = i % w.Size, y = i / w.Size; if (x < 12 || y < 12 || x > w.Size - 12 || y > w.Size - 12) continue; bool wet = true; for (int b = -8; b <= 8 && wet; b += 4) for (int a = -8; a <= 8; a += 4) wet &= w.Ground[(y + b) * w.Size + x + a] == Ground.Water; if (wet) { sx = x; sy = y; } }
        if (sx > 0) { ox = sx; oy = sy; var cogs = new[] { U(Kind.Cog, -6, 0), U(Kind.Cog, -6, 3) }; Order(cogs, Cmd.Guard, 2, 2, arg: 6); Step(700); Check(cogs.All(c => !c.Dead && c.Watch == Watch.Guard && Off(c, 2, 2) < 6), "Koggen bewachen eine Stelle auf See: " + Where(cogs)); } else Check(false, "kein offenes Wasser gefunden");
    }
    /// <summary>Computergegner besetzen ihre Türme, wenn ein Feind darauf zukommt, und holen die Schützen danach wieder heraus.</summary>
    static void PostAiTests()
    {
        Console.WriteLine("Computergegner und ihre Türme"); int called = 0, shots = 0, stuck = 0, wrecks = 0; var g = new object();
        System.Threading.Tasks.Parallel.For(0, 3, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 2 }, n =>
        {
            var s = Setup(4, (uint)(31 + n), n == 1 ? MapType.Freiland : MapType.Heide); s.PointLimit = 0; foreach (var p in s.Slots) if (p.Type == SlotType.Human) p.Type = SlotType.Ai; var w = new World(s); var since = new Dictionary<int, int>(); var inside = new HashSet<int>(); int c = 0, f = 0, k = 0, z = 0;
            for (int i = 0; i < 26000 && !w.Over; i++)
            {
                w.Step(null); foreach (var u in w.Units) if (u.Kind == Kind.Settler && u.LastAttackTick == w.Tick - 1 && w.Get(u.Target) is Entity e && (e.Def.Tags & Tag.Siege) != 0) z++; w.Events.Clear(); if (i % 20 != 0) continue;
                foreach (var b in w.Buildings) if (b.Crew != null && World.Manned(b.Kind)) foreach (var u in b.Crew) { if (inside.Add(u.Id)) c++; if (u.LastAttackTick > w.Tick - 20) f++; since[u.Id] = since.TryGetValue(u.Id, out int q) ? q + 20 : 20; if (since[u.Id] == 9000) k++; }
                foreach (int id in since.Keys.ToArray()) if (!(w.Get(id) is Entity e2) || e2.Inside == 0) since.Remove(id);
            }
            lock (g) { called += c; shots += f; stuck += k; wrecks += z; }
        });
        Check(called > 5 && shots > 10, $"{called} Schützen haben Türme und Festen bezogen und dort {shots}-mal geschossen"); Check(stuck == 0, "niemand bleibt darin vergessen: " + stuck); Console.WriteLine($"  Info: {wrecks} Hiebe von Siedlern auf Belagerungsgerät");
        // Ein Steinwerfer ohne Geleit vor der Siedlung eines Computergegners
        int hits = 0, fell = 0; for (uint seed = 5; seed < 8; seed++)
        {
            var s = Setup(2, seed, MapType.Heide); s.PointLimit = 0; s.Slots[0].Type = SlotType.Human; var w = new World(s); for (int i = 0; i < 4000; i++) { w.Step(null); w.Events.Clear(); } var man = w.Units.Find(u => u.Owner == 1 && u.Kind == Kind.Settler && u.Order == Order.Gather && u.Working); if (man == null) continue;
            var gun = w.AddUnit(Kind.Catapult, 0, man.X + 1500, man.Y); gun.NextAttack = int.MaxValue; for (int i = 0; i < 1200 && !gun.Dead; i++) { w.Step(null); w.Events.Clear(); foreach (var u in w.Units) if (u.Owner == 1 && u.Kind == Kind.Settler && u.Target == gun.Id && u.LastAttackTick == w.Tick - 1) hits++; } if (gun.Dead) fell++;
        }
        Check(hits > 0 && fell >= 2, $"ein Geschütz ohne Geleit wird von den Siedlern des Computergegners zerlegt ({fell} von 3, {hits} Hiebe)");
    }
}
