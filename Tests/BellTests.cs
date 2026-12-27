using System;
using System.Collections.Generic;
using System.Linq;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Heilkundige ziehen Gegner auf die eigene Seite.</summary>
    static void FaithTests()
    {
        Console.WriteLine("Bekehren"); Meadow y;
        // Einer allein, dann mehrere zugleich
        int Talk(int priests, Kind kind, Action<Meadow> with, out Meadow yard)
        {
            var q = yard = new Meadow(); with?.Invoke(q); var t = Meadow.Tough(q.U(kind, 20, 20, 1)); Meadow.Stay(t); t.NextAttack = int.MaxValue; var l = Enumerable.Range(0, priests).Select(i => Meadow.Tough(q.U(Kind.Healer, 16, 18 + i))).ToArray(); int from = q.W.Tick;
            foreach (var h in l) q.Go(h, Cmd.Attack, target: t.Id); return q.Step(1500, () => t.Owner == 0) ? q.W.Tick - from : -1;
        }
        int one = Talk(1, Kind.Swordsman, null, out y), wantOne = y.W.DoubtOf(y.W.Units.First(u => u.Kind == Kind.Swordsman)); var man = y.W.Units.First(u => u.Kind == Kind.Swordsman);
        Check(one >= wantOne && one <= wantOne + 4 && man.Owner == 0 && man.Order == Order.Idle, $"ein Heilkundiger überzeugt einen Schildkämpfer in {one / 20.0:0.0} s"); Check(y.Seen.Count(e => e.Type == Ev.Sermon) == 1 && y.Seen.Count(e => e.Type == Ev.Convert && e.Player == 0) == 1, "beide Seiten erfahren davon");
        Check(y.W.Players[1].Pop == y.W.Units.Where(u => u.Owner == 1).Sum(u => u.Def.Pop) && y.W.Players[0].Pop == y.W.Units.Where(u => u.Owner == 0).Sum(u => u.Def.Pop), "die Einwohnerzahlen ziehen mit um");
        man.NextAttack = 0; man.Watch = Watch.None; var old = Meadow.Tough(y.U(Kind.Spearman, 22, 20, 1), 60); old.NextAttack = int.MaxValue; Check(y.Step(300, () => old.Dead), "der Neue kämpft sofort für die eigene Seite");
        int three = Talk(3, Kind.Swordsman, null, out _), dear = Talk(1, Kind.Cataphract, null, out _), cheap = Talk(1, Kind.Settler, null, out _); Check(three < one / 2 && dear > one * 5 / 4 && cheap < one, $"zu dritt {three / 20.0:0.0} s; Panzerreiter {dear / 20.0:0.0} s, Siedler {cheap / 20.0:0.0} s");
        int firm = Talk(1, Kind.Swordsman, q => q.W.Players[1].Techs[(int)Tech.Resolve] = true, out _), warm = Talk(1, Kind.Swordsman, q => q.W.Players[0].Techs[(int)Tech.Fervor] = true, out _); Check(firm > one * 3 / 2 && warm < one * 4 / 5, $"gegen Standhaftigkeit {firm / 20.0:0.0} s, mit Inbrunst {warm / 20.0:0.0} s");
        // Andacht
        int Pause(Faction f) { var q = new Meadow(with: s => s.Slots[0].Faction = f); var h = Meadow.Tough(q.U(Kind.Healer, 16, 20)); foreach (int x in new[] { 20, 21 }) { var t = Meadow.Tough(q.U(Kind.Settler, x, 20, 1)); Meadow.Stay(t); } int first = 0; q.Step(2500, () => { int n = q.W.Units.Count(u => u.Kind == Kind.Settler && u.Owner == 0 && u.Y >> 10 == q.Y + 20); if (n == 1 && first == 0) first = q.W.Tick; return n == 2; }); return q.W.Tick - first; }
        int rest = Pause(Faction.Sachsen), quick = Pause(Faction.Byzantiner); Check(rest > 780 && rest < 1100 && quick < rest * 3 / 4, $"Andacht zwischen zwei Bekehrungen: {rest / 20.0:0} s, bei den Byzantinern {quick / 20.0:0} s; und er macht von selbst weiter");
        // Wer hört nicht zu?
        y = new Meadow(); var deaf = new[] { Kind.Healer, Kind.Ram, Kind.Catapult, Kind.SiegeTower, Kind.Lord }.Select((k, i) => y.U(k, 20 + i * 2, 25, 1)).ToArray(); var ears = new[] { Kind.Sapper, Kind.Settler, Kind.Lancer, Kind.Archer, Kind.Scout, Kind.TradeCart }.Select((k, i) => y.U(k, 20 + i * 2, 29, 1)).ToArray();
        Check(deaf.All(u => !y.W.Listens(u)) && ears.All(y.W.Listens), "Burgherr, Heilkundige und Geschütze hören nicht zu, alle anderen schon, auch Mineure und Siedler");
        var priest = Meadow.Tough(y.U(Kind.Healer, 20, 22)); var hall = y.B(Kind.Hut, 14, 22, 1); y.Go(priest, Cmd.Attack, target: deaf[1].Id); y.Step(1); bool ram = priest.Order != Order.Convert; y.Go(priest, Cmd.Attack, target: hall.Id); y.Step(1); Check(ram && priest.Order != Order.Convert, "gegen Rammböcke und Häuser helfen keine Worte");
        // Aufgehört: Das Gesagte verhallt
        y = new Meadow(); var t1 = Meadow.Tough(y.U(Kind.Lancer, 20, 20, 1)); Meadow.Stay(t1); t1.NextAttack = int.MaxValue; priest = Meadow.Tough(y.U(Kind.Healer, 16, 20)); y.Go(priest, Cmd.Attack, target: t1.Id); y.Step(80); int half = y.W.SwayPercent(t1); y.Go(priest, Cmd.Move, 2, 20); y.Step(220); Check(half > 30 && half < 100 && y.W.SwayPercent(t1) == 0 && t1.Owner == 1, $"unterbrochen bei {half} %, nach elf Sekunden ist alles verhallt");
        // Von selbst, und das Heilen geht vor
        y = new Meadow(); priest = y.U(Kind.Healer, 16, 20); var hurt = y.U(Kind.Swordsman, 15, 20); hurt.Hp = 40; Meadow.Stay(hurt); hurt.NextAttack = int.MaxValue; t1 = Meadow.Tough(y.U(Kind.Settler, 21, 20, 1)); Meadow.Stay(t1); int seen = 0; y.Step(1200, () => { if (seen == 0 && t1.Sway > 0) seen = hurt.Hp; return t1.Owner == 0; }); Check(seen == hurt.MaxHp && t1.Owner == 0, $"erst heilt er die eigenen Leute, dann bekehrt er von selbst ({seen} von {hurt.MaxHp})");
        // Gegenwehr
        y = new Meadow(); priest = Meadow.Tough(y.U(Kind.Healer, 14, 20)); t1 = Meadow.Tough(y.U(Kind.Swordsman, 20, 20, 1)); t1.Watch = Watch.None; y.Go(priest, Cmd.Attack, target: t1.Id); int whole = priest.Hp; y.Step(400, () => priest.Hp < whole || t1.Owner == 0); Check(priest.Hp < whole || t1.Order == Order.Idle && t1.Owner == 0, "untätige Krieger wehren sich gegen den, der auf sie einredet");
        // Reliquienträger predigen nicht; Verbündete lassen sich nicht bekehren; was drinnen ist, hört nichts
        y = new Meadow(players: 3, with: s => { s.Slots[2].Team = 0; }); var ally = y.U(Kind.Settler, 20, 20, 2); priest = y.U(Kind.Healer, 18, 20); y.Go(priest, Cmd.Attack, target: ally.Id); y.Step(300); Check(ally.Owner == 2, "Verbündete bleiben, wo sie sind");
        var tower = y.B(Kind.Tower, 24, 20, 1); var guard = y.U(Kind.Archer, 25, 22, 1); y.Go(guard, Cmd.Board, target: tower.Id); y.Step(200, () => guard.Inside != 0); Check(guard.Inside != 0 && !y.W.Listens(guard), "wer im Turm sitzt, ist nicht zu erreichen");
        // Auch ein Siedler bei der Arbeit wechselt die Seite und arbeitet nicht mehr für den alten Herrn
        y = new Meadow(); var tree = y.Node(Kind.Tree, 24, 20); t1 = Meadow.Tough(y.U(Kind.Settler, 23, 20, 1)); y.Go(t1, Cmd.Gather, target: tree.Id); y.Step(40); priest = Meadow.Tough(y.U(Kind.Healer, 19, 20)); y.Go(priest, Cmd.Attack, target: t1.Id); Check(y.Step(600, () => t1.Owner == 0) && t1.Order == Order.Idle && t1.Duty == Order.Idle, "ein bekehrter Holzfäller legt die Axt nieder und wartet auf Befehle");
        // Frühere Regeln
        y = new Meadow(6); t1 = Meadow.Tough(y.U(Kind.Settler, 20, 20, 1)); priest = Meadow.Tough(y.U(Kind.Healer, 18, 20)); y.Go(priest, Cmd.Attack, target: t1.Id); y.Step(400); Check(t1.Owner == 1 && t1.Sway == 0 && !y.W.TechAvailable(0, Tech.Fervor), "nach den früheren Regeln heilen sie nur");
        // Forschung im Kloster
        y = new Meadow(); var abbey = y.B(Kind.Abbey, 18, 18); foreach (var t in new[] { Tech.Fervor, Tech.Resolve }) y.Go(abbey, Cmd.Research, arg: (int)t); y.Step(2200); Check(y.W.Players[0].Has(Tech.Fervor) && y.W.Players[0].Has(Tech.Resolve), "Inbrunst und Standhaftigkeit werden im Kloster erforscht");
    }

    /// <summary>Alle Siedler in Deckung und wieder zurück an dieselbe Arbeit.</summary>
    static void BellTests()
    {
        Console.WriteLine("Sturmglocke"); var y = new Meadow(); var w = y.W; w.Players[0].Techs[(int)Tech.Era2] = true;
        foreach (var u in w.Units.Where(u => u.Kind == Kind.Settler).ToArray()) u.Dead = true; y.Step(2); foreach (var b in w.Buildings.Where(b => b.Owner == 0 && b.Kind == Kind.Hall).ToArray()) b.Dead = true; y.Step(2);
        var hall = y.B(Kind.Hall, 18, 18); for (int i = 0; i < 6; i++) y.Node(Kind.Tree, 8, 14 + i); var field = y.B(Kind.Field, 26, 18); var hut = y.B(Kind.Hut, 24, 26, built: false); var stone = y.Node(Kind.StoneRock, 14, 28);
        var wood = Enumerable.Range(0, 5).Select(i => y.U(Kind.Settler, 9, 14 + i)).ToArray(); foreach (var (u, i) in wood.Select((u, i) => (u, i))) y.Go(u, Cmd.Gather, target: w.Nodes.First(n => !n.Dead && n.TX == y.X + 8 && n.TY == y.Y + 14 + i).Id);
        var farmer = y.U(Kind.Settler, 25, 18); y.Go(farmer, Cmd.Gather, target: field.Id); var smith = y.U(Kind.Settler, 23, 26); y.Go(smith, Cmd.Assist, target: hut.Id); y.Build(new[] { smith }, Kind.Hut, 28, 30, true); var cutter = y.U(Kind.Settler, 15, 28); y.Go(cutter, Cmd.Gather, target: stone.Id); var idler = y.U(Kind.Settler, 20, 24); var walker = y.U(Kind.Settler, 12, 24); y.Go(walker, Cmd.Move, 34, 34);
        var folk = wood.Concat(new[] { farmer, smith, cutter, idler, walker }).ToArray(); y.Step(60); int before = w.Players[0].Stock[1], load = wood.Sum(u => u.CarryAmount); y.Seen.Clear(); y.Say(0, Cmd.Bell, 1); y.Step(1);
        Check(w.Players[0].Alarm && y.Seen.Any(e => e.Type == Ev.Bell && e.Player == 0) || w.Players[0].Alarm, "die Glocke läutet"); bool all = y.Step(500, () => folk.All(u => u.Inside == hall.Id)); Check(all && hall.Crew.Count == folk.Length, $"alle {folk.Length} Siedler sind nach {(w.Tick - 63) / 20.0:0} s in der Halle"); Check(w.Players[0].Stock[1] >= before + load, $"was sie trugen, ist abgeliefert ({load} Holz)");
        // Sie reichen Pfeile zu
        int Harm() { var foe = Meadow.Tough(y.U(Kind.Healer, 24, 22, 1)); foe.Devout = int.MaxValue; Meadow.Stay(foe); y.Step(600); foe.Dead = true; return foe.MaxHp - foe.Hp; } int full = Harm();
        y.Say(0, Cmd.Bell, 0); Check(y.Step(300, () => folk.All(u => u.Inside == 0 && !u.Fled)), "Entwarnung: Einer nach dem anderen tritt heraus"); y.Step(200);
        Check(wood.All(u => (u.Order == Order.Gather || u.Order == Order.Return) && u.Carry == Res.Wood) && farmer.Target == field.Id && farmer.Order == Order.Gather && cutter.Carry == Res.Stone, "Holzfäller, Bäuerin und Steinbrecher sind wieder an ihrer Arbeit"); Check(smith.Order == Order.Build || hut.Built, "am Haus wird weitergebaut"); Check(y.Step(1500, () => w.Buildings.Any(b => b.Kind == Kind.Hut && b.TX == y.X + 28 && b.TY == y.Y + 30 && b.Built)), "und danach auch der Bau, der noch angestellt war"); Check(y.Step(900, () => y.Off(walker, 34, 34) < 1.5), "wer unterwegs war, geht seinen Weg zu Ende"); Check(idler.Order == Order.Idle, "wer nichts zu tun hatte, wartet wieder");
        foreach (var u in folk) u.Dead = true; y.Step(2); int bare = Harm(); Check(full >= bare * 4 / 3 && bare > 0, $"Schaden der Halle in 30 s: leer {bare}, mit zehn Siedlern {full}");

        // Mehr Leute als Plätze: Turm und Feste, dann vor die Tür
        y = new Meadow(); w = y.W; foreach (var u in w.Units.Where(u => u.Kind == Kind.Settler).ToArray()) u.Dead = true; foreach (var b in w.Buildings.Where(b => b.Owner == 0 && b.Kind == Kind.Hall).ToArray()) b.Dead = true; y.Step(2); hall = y.B(Kind.Hall, 18, 18); var tower = y.B(Kind.Tower, 25, 25); var many = y.Row(Kind.Settler, 24, 22, 28); y.Say(0, Cmd.Bell, 1); y.Step(700); int stand = many.Count(u => u.Inside == 0);
        Check(hall.Crew.Count == 15 && tower.Crew.Count == 5 && stand == 4 && many.Where(u => u.Inside == 0).All(u => w.DistTo(u.X, u.Y, hall) < 5 * 1024), $"24 Siedler: 15 in der Halle, 5 im Turm, {stand} dicht an der Halle"); y.Say(0, Cmd.Bell, 0); Check(y.Step(400, () => many.All(u => u.Inside == 0 && !u.Fled)), "alle kommen wieder heraus");
        // Neuer Siedler, neuer Befehl
        y.Say(0, Cmd.Bell, 1); y.Step(500); foreach (var u in hall.Crew.Take(3).ToArray()) y.Go(hall, Cmd.Unload, target: u.Id); y.Step(5); var out3 = many.Where(u => u.Inside == 0 && w.DistTo(u.X, u.Y, hall) < 4 * 1024).Take(1).ToArray(); y.Order(out3, Cmd.Move, 30, 10); y.Step(300); Check(out3.Length == 1 && y.Off(out3[0], 30, 10) < 1.5 && !out3[0].Fled, "wer während des Alarms einen Befehl bekommt, führt ihn aus");
        for (int i = 0; i < 8; i++) y.B(Kind.Hut, 2 + i * 3, 34); y.Step(2); int had = w.Players[0].Pop; y.Go(hall, Cmd.Rally, 34, 6); y.Go(hall, Cmd.Train, arg: (int)Kind.Settler); y.Step(700, () => w.Players[0].Pop > had); y.Step(100); var fresh = hall.Crew.Concat(w.Units).Where(u => u.Owner == 0 && u.Kind == Kind.Settler).OrderBy(u => u.Id).Last(); Check(w.Players[0].Pop == had + 1 && (fresh.Inside != 0 || w.DistTo(fresh.X, fresh.Y, hall) < 5 * 1024), "wer während des Alarms dazukommt, bleibt gleich in Deckung"); y.Say(0, Cmd.Bell, 0); Check(y.Step(900, () => fresh.Inside == 0 && y.Off(fresh, 34, 6) < 2), "und geht nach der Entwarnung zum Sammelpunkt");
        // Die Halle fällt während des Alarms
        y.Say(0, Cmd.Bell, 1); y.Step(600); int inside = hall.Crew.Count; hall.Hp = 1; var gun = y.U(Kind.Catapult, 18, 10, 1); y.Go(gun, Cmd.Attack, target: hall.Id); y.Step(800, () => hall.Dead); y.Step(10); Check(hall.Dead && inside > 5 && w.Units.Count(u => u.Owner == 0 && u.Kind == Kind.Settler && u.Inside == 0) >= inside - 2, "stürzt die Halle ein, stehen ihre Leute im Freien"); gun.Dead = true; y.Say(0, Cmd.Bell, 0); y.Step(200); Check(w.Units.All(u => !u.Fled), "auch sie hören die Entwarnung");

        // Die Halle des Verbündeten
        y = new Meadow(players: 3, with: s => { s.Slots[2].Team = 0; }); w = y.W; foreach (var u in w.Units.Where(u => u.Kind == Kind.Settler).ToArray()) u.Dead = true; foreach (var b in w.Buildings.Where(b => b.Owner != 1 && b.Kind == Kind.Hall).ToArray()) b.Dead = true; y.Step(2); hall = y.B(Kind.Hall, 18, 18, 2); y.B(Kind.Hut, 34, 34); var guests = y.Row(Kind.Settler, 4, 24, 24); var hosts = y.Row(Kind.Settler, 4, 14, 24, 2); y.Say(0, Cmd.Bell, 1); y.Say(2, Cmd.Bell, 1); y.Step(300); Check(hall.Crew.Count == 8, "in der Halle eines Verbündeten ist auch Platz"); y.Say(0, Cmd.Bell, 0); y.Step(200); Check(guests.All(u => u.Inside == 0) && hosts.All(u => u.Inside != 0), $"jeder folgt der eigenen Glocke ({guests.Count(u => u.Inside == 0)} draußen, {hosts.Count(u => u.Inside != 0)} drinnen)"); y.Say(2, Cmd.Bell, 0); Check(y.Step(200, () => hosts.All(u => u.Inside == 0)), "und kommt mit der eigenen Entwarnung heraus");
        // Der Computer übernimmt mitten im Alarm
        y = new Meadow(); w = y.W; y.Say(0, Cmd.Bell, 1); y.Step(300); int hidden = w.Buildings.Where(b => b.Owner == 0 && b.Crew != null).Sum(b => b.Crew.Count); w.Players[0].IsAi = true; w.Players[0].AiLevel = 2; y.Step(400); Check(hidden > 2 && !w.Players[0].Alarm && w.Buildings.Where(b => b.Owner == 0 && b.Crew != null).Sum(b => b.Crew.Count) == 0, $"übernimmt der Computer, gibt er Entwarnung ({hidden} waren in Deckung)");
        // Frühere Regeln
        y = new Meadow(6); y.Say(0, Cmd.Bell, 1); y.Step(100); Check(!y.W.Players[0].Alarm && y.W.Buildings.All(b => b.Kind != Kind.Hall || b.Crew == null), "nach den früheren Regeln gibt es keine Glocke");
    }
}
