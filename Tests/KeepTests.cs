using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Grenzmark.Net;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Wachturm und Feste als Teil der Mauer: Der Wehrgang führt hindurch, drinnen liegt eine Treppe, die Besatzung kommt von oben wie von unten hinein und hinaus. Ring von 16 mal 16 Feldern um ein Dorf, kein Tor.</summary>
    static void KeepTests()
    {
        Console.WriteLine("Türme und Festen in der Mauer"); const int F = 1024; World w = null; int ox = 0, oy = 0; var line = new List<Entity>();
        void Fresh(int rules = GameSetup.Latest)
        {
            var s = Setup(2, 5, MapType.Freiland); s.PointLimit = 0; s.Rules = rules; foreach (var p in s.Slots) if (p.Type == SlotType.Ai) p.Type = SlotType.Human; w = new World(s);
            for (int i = 0; i < 2; i++) { w.Players[i].Era = 3; for (int k = 0; k < 4; k++) w.Players[i].Stock[k] = 9999; } const int n = 40; ox = oy = w.Size / 2 - n / 2;
            foreach (var l in new[] { w.Nodes, w.Markers, w.Animals }) foreach (var e in l) if (e.X >> 10 >= ox && e.X >> 10 < ox + n && e.Y >> 10 >= oy && e.Y >> 10 < oy + n) e.Dead = true; w.Markers.RemoveAll(e => e.Dead);
            for (int b = 0; b < n; b++) for (int a = 0; a < n; a++) { int t = (oy + b) * w.Size + ox + a; w.Occ[t] = 0; w.Block[t] = 0; w.Ground[t] = Ground.Grass; } Step(2);
        }
        Entity B(Kind k, int x, int y, int owner = 0) => w.AddBuilding(k, owner, ox + x, oy + y, true);
        Entity U(Kind k, int x, int y, int owner = 0, bool up = false) { var e = w.AddUnit(k, owner, (ox + x) * F + 512, (oy + y) * F + 512); e.Up = up; return e; }
        Entity[] Row(Kind k, int n, int x, int y) => Enumerable.Range(0, n).Select(i => U(k, x + i % 4, y + i / 4)).ToArray();
        Entity On(int x, int y) => w.Get(w.Occ[(oy + y) * w.Size + ox + x]);
        void Order(IEnumerable<Entity> who, Cmd c, int x = 0, int y = 0, int target = 0, int arg = 0) { var l = who.ToArray(); w.Execute(new Command { Type = c, Player = (byte)l[0].Owner, Ids = l.Select(e => e.Id).ToArray(), X = (ox + x) * F + 512, Y = (oy + y) * F + 512, Target = target, Arg = (byte)arg }); }
        void Go(Entity e, Cmd c, int x = 0, int y = 0, int target = 0, int arg = 0) => Order(new[] { e }, c, x, y, target, arg);
        bool Step(int ticks, Func<bool> done = null) { for (int i = 0; i < ticks; i++) { w.Step(null); w.Events.Clear(); if (done != null && done()) return true; } return done == null; }
        bool Within(Entity e) { int x = (e.X >> 10) - ox, y = (e.Y >> 10) - oy; return x > 10 && x < 26 && y > 10 && y < 26; }
        string Where(IEnumerable<Entity> l) => string.Join(" ", l.Select(e => $"{e.X / 1024.0 - ox:0.0}|{e.Y / 1024.0 - oy:0.0}{(e.Up ? "^" : "")}{(e.Inside != 0 ? "i" : "")}"));
        // Mauerring von 10 bis 26, im Inneren ein Dorf; was schon steht, bleibt stehen
        void Ring() { B(Kind.Hut, 17, 15); B(Kind.Hut, 19, 21); B(Kind.Hut, 15, 20); for (int i = 10; i <= 26; i++) foreach (var (x, y) in new[] { (i, 10), (i, 26), (10, i), (26, i) }) if (On(x, y) == null) line.Add(B(Kind.Wall, x, y)); Step(45); }

        // ---------------------------------------------------------------- Die Tür zeigt zum Hof
        Fresh(); var north = B(Kind.Tower, 18, 26); var west = B(Kind.Tower, 10, 18); var corner = B(Kind.Tower, 26, 26); var alone = B(Kind.Tower, 33, 33); var keep = B(Kind.Fortress, 16, 9); Ring();
        Check(north.Door == 3 && west.Door == 0 && corner.Door == 7 && alone.Door == -2 && keep.Door == 2, $"die Tür liegt zum Hof hin: Nordseite {north.Door}, Westseite {west.Door}, Ecke {corner.Door}, freistehend {alone.Door}, Feste {keep.Door}");
        // Ohne eine einzige Treppe auf die Mauer: durch den Turm hinauf, und draußen kommt niemand heraus
        var bows = Row(Kind.Archer, 4, 16, 18); bool left = false; Order(bows, Cmd.Move, 14, 26); Check(Step(900, () => { left |= bows.Any(b => !b.Up && !Within(b) && w.Paths.Deck(b.X >> 10, b.Y >> 10) == 0); return bows.All(b => b.Up && b.Order == Grenzmark.Sim.Order.Idle); }) && !left, $"ohne Treppe geht es durch den Turm auf die Mauer ({Where(bows)})");
        // Über die Mauer durch den Turm hindurch und wieder zurück, ohne den Boden zu berühren
        bool down = false, through = false; Order(bows, Cmd.Move, 23, 26); Check(Step(900, () => { down |= bows.Any(b => !b.Up); through |= bows.Any(b => b.X >> 10 == ox + 18 && b.Y >> 10 == oy + 26); return bows.All(b => b.Order == Grenzmark.Sim.Order.Idle); }) && !down && through && bows.All(b => (b.X >> 10) - ox > 18 && (b.Y >> 10) - oy == 26), $"der Wehrgang führt durch den Turm hindurch ({Where(bows)})");
        // Von der Mauer geradewegs hinein
        down = false; Order(bows, Cmd.Board, target: north.Id); Check(Step(600, () => { down |= bows.Any(b => b.Inside == 0 && !b.Up); return north.Crew.Count == 4; }) && !down, $"von der Mauer geht es geradewegs in den Turm ({Where(bows)})");
        // Auf die Mauer hinaus: gleich nebenan, an eine bestimmte Stelle, und unten zum Hof hinaus
        Go(north, Cmd.Unload, arg: 3); down = false; Check(Step(400, () => { down |= bows.Any(b => b.Inside == 0 && !b.Up); return north.Crew.Count == 0 && bows.All(b => b.Order == Grenzmark.Sim.Order.Idle); }) && !down && bows.All(b => (b.Y >> 10) - oy == 26 && Math.Abs((b.X >> 10) - ox - 18) is > 0 and < 4) && bows.Select(b => b.X >> 10).Distinct().Count() == 4, $"„Auf die Mauer“: Sie verteilen sich zu beiden Seiten des Turms ({Where(bows)})");
        Order(bows, Cmd.Board, target: north.Id); Step(600, () => north.Crew.Count == 4); Go(north, Cmd.Unload, 26, 21, arg: 3); Check(Step(900, () => bows.All(b => b.Inside == 0 && b.Order == Grenzmark.Sim.Order.Idle)) && bows.All(b => b.Up && (b.X >> 10) - ox == 26 && Math.Abs((b.Y >> 10) - oy - 21) < 4), $"und gehen auf Wunsch weiter, auch durch den Eckturm ({Where(bows)})");
        Order(bows, Cmd.Board, target: north.Id); Step(900, () => north.Crew.Count == 4); Go(north, Cmd.Unload); Check(Step(300, () => north.Crew.Count == 0) && Step(60) && bows.All(Within), $"„Alle heraus“ führt in den Hof, nicht vor die Mauer ({Where(bows)})");
        // Der Eckturm ist ebenfalls Aufgang, und die Feste
        Order(bows, Cmd.Move, 26, 23); through = false; Check(Step(900, () => { through |= bows.Any(b => b.X >> 10 == ox + 26 && b.Y >> 10 == oy + 26); return bows.All(b => b.Up && b.Order == Grenzmark.Sim.Order.Idle); }) && through, $"auch der Eckturm hat eine Treppe ({Where(bows)})");
        Order(bows, Cmd.Move, 18, 15); Step(900, () => bows.All(b => !b.Up && b.Order == Grenzmark.Sim.Order.Idle)); Check(bows.All(Within), $"zurück in den Hof ({Where(bows)})"); Order(bows, Cmd.Move, 14, 10); through = false; Check(Step(900, () => { through |= bows.Any(b => w.Occ[(b.Y >> 10) * w.Size + (b.X >> 10)] == keep.Id); return bows.All(b => b.Up && b.Order == Grenzmark.Sim.Order.Idle); }) && through, $"und die Feste auch ({Where(bows)})");
        down = false; Order(bows, Cmd.Move, 23, 10); Check(Step(900, () => { down |= bows.Any(b => !b.Up); return bows.All(b => b.Order == Grenzmark.Sim.Order.Idle); }) && !down && bows.All(b => (b.X >> 10) - ox > 19), $"oben quer durch die Feste ({Where(bows)})");
        // Kein Schleichweg: Im Ring ohne Tor kommt weder jemand hinaus noch hinein
        var scout = U(Kind.Archer, 18, 30); var maid = U(Kind.Settler, 17, 18); Go(scout, Cmd.Move, 18, 18); Go(maid, Cmd.Move, 18, 32); Step(900); Check(!Within(scout) && Within(maid) || maid.Up, $"durch den Turm kommt niemand von draußen herein oder hinaus ({Where(new[] { scout, maid })})");

        // ---------------------------------------------------------------- Gegner auf der Mauer
        Fresh(); north = B(Kind.Tower, 18, 26); Ring(); north.NextAttack = int.MaxValue; var thief = U(Kind.Swordsman, 13, 26, 1, true); Go(thief, Cmd.Move, 23, 26); bool entered = false; Step(900, () => { entered |= thief.X >> 10 == ox + 18 && thief.Y >> 10 == oy + 26; return false; }); Check(!entered && thief.Up, $"Gegner kommen auf der Mauer bis an den Turm, aber nicht hinein ({Where(new[] { thief })})");
        // Der Turm fällt, während jemand hindurchgeht
        Fresh(); north = B(Kind.Tower, 18, 26); Ring(); var guard = U(Kind.Archer, 15, 26, 0, true); Go(guard, Cmd.Move, 22, 26); Check(Step(300, () => guard.X >> 10 == ox + 18), "unterwegs im Turm"); int hp = guard.Hp; w.Kill(north, 1); Step(2); Check(!guard.Dead && !guard.Up && guard.Hp == hp - 25, "fällt der Turm, stürzt ab, wer gerade darin ist");
        // Halt im Durchgang: Er gehört nun zur Besatzung; ist voll, geht er weiter hinaus
        Fresh(); north = B(Kind.Tower, 18, 26); Ring(); guard = U(Kind.Archer, 15, 26, 0, true); Go(guard, Cmd.Move, 22, 26); Step(300, () => guard.X >> 10 == ox + 18); Go(guard, Cmd.Stop); Step(3); Check(north.Crew.Contains(guard), "wer im Turm haltmacht, gehört zur Besatzung");
        bows = Row(Kind.Archer, 4, 16, 18); Order(bows, Cmd.Board, target: north.Id); Step(600, () => north.Crew.Count == 5); guard = U(Kind.Archer, 15, 26, 0, true); Go(guard, Cmd.Move, 22, 26); Step(300, () => guard.X >> 10 == ox + 18); Go(guard, Cmd.Stop); Step(80); Check(guard.Inside == 0 && guard.Up && !w.Paths.Indoors(guard.X >> 10, guard.Y >> 10), $"ist kein Platz mehr, tritt er auf den Wehrgang hinaus ({Where(new[] { guard })})");
        // Reiter bleiben in der Feste, wenn die anderen auf die Mauer gehen
        Fresh(); keep = B(Kind.Fortress, 16, 9); Ring(); var rider = U(Kind.Rider, 18, 18); bows = Row(Kind.Archer, 6, 14, 17); Order(bows.Append(rider), Cmd.Board, target: keep.Id); Check(Step(900, () => keep.Crew.Count == 7), "sechs Schützen und ein Reiter in der Feste"); Go(keep, Cmd.Unload, arg: 3); Check(Step(600, () => keep.Crew.Count == 1) && Step(300) && keep.Crew[0] == rider && !keep.Empty && bows.All(b => b.Up), $"auf die Mauer gehen nur die Schützen ({Where(bows)})");
        // Ein Turm im Bau: Sie warten davor und gehen hinein, sobald er steht
        Fresh(); var site = w.AddBuilding(Kind.Tower, 0, ox + 20, oy + 20, false); bows = Row(Kind.Archer, 3, 14, 14); Check(w.Awaits(bows[0], site) && !w.Boards(bows[0], site), "in den unfertigen Turm kann man jemanden schicken, der dann wartet"); Order(bows, Cmd.Board, target: site.Id); Step(400); Check(bows.All(b => b.Inside == 0 && b.Order == Grenzmark.Sim.Order.Board && w.DistTo(b.X, b.Y, site) < 2 * F), $"sie warten davor ({Where(bows)})");
        var mason = U(Kind.Settler, 21, 18); Go(mason, Cmd.Assist, target: site.Id); Check(Step(3000, () => site.Crew.Count == 3), "und beziehen ihn, sobald er fertig ist");
        // Alles vom Hof verbaut: keine Tür, aber von der Mauer aus geht es
        Fresh(); north = B(Kind.Tower, 18, 26); B(Kind.Hut, 17, 24); Ring(); B(Kind.Stair, 13, 25); for (int x = 16; x <= 20; x++) if (On(x, 25) == null) B(Kind.Palisade, x, 25); Step(40); bows = Row(Kind.Archer, 2, 14, 18); Order(bows, Cmd.Board, target: north.Id); Check(Step(900, () => north.Crew.Count == 2) && north.Door < 0, $"steht ein Haus vor der Tür, geht es über Treppe und Wehrgang hinein (Tür {north.Door}, {Where(bows)})");

        // ---------------------------------------------------------------- Türme, Tore und Bastionen in eine Mauer setzen, die schon steht
        void Place(IEnumerable<Entity> who, Kind k, int x, int y, int face = 0) => w.Execute(new Command { Type = Cmd.Build, Player = (byte)who.First().Owner, Ids = who.Select(e => e.Id).ToArray(), X = ox + x, Y = oy + y, Arg = (byte)k, Target = face }); bool Can(Kind k, int x, int y, int player = 0) => w.Recasts(player, k, ox + x, oy + y);
        Fresh(); Ring(); B(Kind.Stair, 13, 25); var hands = Row(Kind.Settler, 4, 17, 23); var watch = new[] { U(Kind.Archer, 17, 26, 0, true), U(Kind.Archer, 18, 26, 0, true), U(Kind.Archer, 19, 26, 0, true) }; var thieves = Enumerable.Range(0, 4).Select(i => U(Kind.Swordsman, 16 + i, 29, 1)).ToArray(); Step(3); int stone = w.Players[0].Stock[2], full = w.CostOf(0, Kind.Tower)[2];
        Check(!w.CanPlace(0, Kind.Tower, ox + 18, oy + 26) && Can(Kind.Tower, 18, 26) && Can(Kind.Gate, 18, 26) && Can(Kind.Cauldron, 18, 26) && Can(Kind.Bastion, 18, 25) && Can(Kind.Bastion, 25, 25) && Can(Kind.Fortress, 16, 25), "Turm, Tor, Kessel, Bastion und Feste passen auf die eigene Mauer");
        Check(!Can(Kind.Hut, 17, 25) && !Can(Kind.Wall, 18, 26) && !Can(Kind.Stair, 18, 26) && !Can(Kind.Tower, 18, 20) && !Can(Kind.Tower, 18, 26, 1) && !Can(Kind.Tower, 17, 15), "ein Haus nicht, eine zweite Mauer nicht, und fremde Mauern bleiben fremd"); Check(!Can(Kind.Tower, 13, 26) && Can(Kind.Gate, 13, 26) && Can(Kind.Bastion, 13, 26), "wo eine Treppe anlehnt, geht ein Tor, aber kein Turm");
        Place(hands, Kind.Tower, 18, 26); var fresh = On(18, 26); Check(fresh != null && fresh.Kind == Kind.Tower && !fresh.Built && fresh.Hp == fresh.MaxHp && w.Players[0].Stock[2] == stone - full && w.Paths.Deck(ox + 18, oy + 26) == 1, $"der Neubau ist so fest wie die Mauer, in der er steht ({fresh?.Hp})"); Step(5); Check(w.Buildings.Count(b => b.TX == ox + 18 && b.TY == oy + 26) == 1, "das alte Mauerstück ist fort");
        Order(hands, Cmd.Stop); Order(thieves, Cmd.Move, 18, 20); Step(700); Check(!fresh.Dead && !fresh.Built && thieves.All(t => t.Dead || !t.Up && !Within(t)), $"an der Baustelle kommt niemand durch ({Where(thieves)})"); foreach (var t in thieves) if (!t.Dead) w.Kill(t, 0); Step(20); Go(watch[1], Cmd.Move, 18, 26); Step(200, () => watch[1].X >> 10 == ox + 18 && watch[1].Order == Grenzmark.Sim.Order.Idle); Order(hands, Cmd.Assist, target: fresh.Id);
        down = false; Go(watch[0], Cmd.Move, 23, 26); Check(Step(300, () => { down |= watch.Any(b => !b.Up); return watch[0].X >> 10 == ox + 23; }) && !down && !fresh.Built && watch[1].X >> 10 == ox + 18, $"solange gebaut wird, trägt die Mauer den Wehrgang weiter ({Where(watch)})");
        Check(Step(3000, () => { down |= watch.Any(b => b.Inside == 0 && !b.Up); return fresh.Built; }) && Step(40) && !down && fresh.Door == 3 && w.Paths.Indoors(ox + 18, oy + 26) && fresh.Crew.Contains(watch[1]) && watch.All(b => b.Hp == b.MaxHp), $"fertig: Tür zum Hof, und wer dort oben stand, ist nun die Besatzung ({Where(watch)})");
        // Aufgegeben: Die Mauer darunter steht noch, das Geld kommt zurück
        Fresh(); Ring(); hands = Row(Kind.Settler, 2, 17, 20); guard = U(Kind.Archer, 18, 26, 0, true); Step(3); stone = w.Players[0].Stock[2]; Place(hands, Kind.Tower, 18, 26); Step(2); Go(On(18, 26), Cmd.Delete); Check(On(18, 26) is { Kind: Kind.Wall, Built: true } && w.Players[0].Stock[2] == stone && guard.Up && guard.Hp == guard.MaxHp, "aufgegeben, bevor er fertig ist: Die Mauer steht noch, und niemand stürzt");
        // Vom Gegner eingerissen, solange er wächst: wie bei jeder Mauer
        Step(3); Place(hands, Kind.Tower, 18, 26); Step(2); hp = guard.Hp; w.Kill(On(18, 26), 1); Step(1); Check(On(18, 26) == null && !guard.Up && guard.Hp == hp - 25 && w.Paths.Deck(ox + 18, oy + 26) == 0, "reißt ihn der Gegner ein, ist dort eine Lücke");
        // Tor und Bastion: Oben geht es weiter, und durchs Tor hinaus
        Fresh(); Ring(); hands = Row(Kind.Settler, 6, 21, 23); guard = U(Kind.Archer, 20, 26, 0, true); var edge = U(Kind.Archer, 26, 26, 0, true); Step(3); Place(hands, Kind.Gate, 20, 26); Step(1500, () => On(20, 26).Built); Place(hands, Kind.Bastion, 25, 25); Step(3000, () => On(26, 26).Built); Step(40); Check(On(20, 26) is { Kind: Kind.Gate, Built: true } && On(25, 25) is { Kind: Kind.Bastion, Built: true } && On(26, 26) == On(25, 25) && guard.Up && edge.Up && guard.Inside == 0, $"Tor und Eckbastion in der Mauer, alle stehen noch oben ({Where(new[] { guard, edge })})"); down = false; Order(new[] { guard, edge }, Cmd.Move, 26, 20); Check(Step(600, () => { down |= !guard.Up || !edge.Up; return guard.Order == Grenzmark.Sim.Order.Idle && edge.Order == Grenzmark.Sim.Order.Idle; }) && !down && guard.X >> 10 == ox + 26, $"oben führt der Weg darüber hinweg ({Where(new[] { guard, edge })})"); Go(hands[0], Cmd.Move, 20, 30); Check(Step(600, () => (hands[0].Y >> 10) - oy == 30), "und unten durch das Tor hinaus");
        // Eine Feste quer über die Mauer
        Fresh(); Ring(); hands = Row(Kind.Settler, 8, 17, 21); watch = new[] { U(Kind.Archer, 16, 26, 0, true), U(Kind.Archer, 18, 26, 0, true), U(Kind.Archer, 21, 26, 0, true) }; Step(3); Place(hands, Kind.Fortress, 16, 25); keep = On(17, 25); Check(keep.Kind == Kind.Fortress && w.Paths.Deck(ox + 17, oy + 26) == 1 && w.Paths.Deck(ox + 17, oy + 25) == 0, "eine Feste quer über die Mauer"); Check(Step(6000, () => keep.Built) && Step(60) && keep.Crew.Count == 2 && keep.Door == 3 && watch[2].Up, $"fertig mit Tür zum Hof, zwei gehören zur Besatzung (Tür {keep.Door}, {Where(watch)})");
        // Halbfertige Mauer und Palisade: Der Rest kommt zurück, Stein ersetzt Holz
        Fresh(); hands = Row(Kind.Settler, 2, 17, 20); var half = w.AddBuilding(Kind.Wall, 0, ox + 18, oy + 26, false); for (int x = 20; x < 24; x++) B(Kind.Palisade, x, 26); Step(2); stone = w.Players[0].Stock[2]; Check(Can(Kind.Gate, 18, 26) && Can(Kind.Wall, 21, 26) && Can(Kind.Gate, 22, 26) && Can(Kind.Bastion, 22, 26), "auch in Palisaden und halbfertige Mauern"); Place(hands, Kind.Gate, 18, 26); Check(half.Dead && w.Players[0].Stock[2] == stone - w.CostOf(0, Kind.Gate)[2] + w.CostOf(0, Kind.Wall)[2] && On(18, 26).Hp == On(18, 26).MaxHp / 10 && w.Paths.Deck(ox + 18, oy + 26) == 0, $"was an der Mauer noch fehlte, wird erstattet ({stone - w.Players[0].Stock[2]} Stein)");
        for (int x = 20; x < 24; x++) Place(hands, Kind.Wall, x, 26); Check(Enumerable.Range(20, 4).All(x => On(x, 26).Kind == Kind.Wall), "eine Steinmauer ersetzt die Palisade"); Go(On(21, 26), Cmd.Delete); Check(On(21, 26) == null, "aufgegeben bleibt dort nichts stehen");
        Fresh(8); Ring(); hands = Row(Kind.Settler, 2, 17, 20); Place(hands, Kind.Tower, 18, 26); Check(!Can(Kind.Tower, 18, 26) && On(18, 26).Kind == Kind.Wall, "nach den alten Regeln nicht");

        // ---------------------------------------------------------------- Gewimmel: Befehle kreuz und quer, niemand bleibt stecken
        int stuck = 0, lost = 0, orders = 0, odd = 0, built = 0, undone = 0; string first = "";
        for (int seed = 1; seed <= 4; seed++)
        {
            Fresh(); north = B(Kind.Tower, 18, 26); west = B(Kind.Tower, 10, 18); corner = B(Kind.Tower, 26, 26); var pair = B(Kind.Tower, 19, 26); keep = B(Kind.Fortress, 16, 9); Ring(); B(Kind.Stair, 25, 17); var d = new Random(seed); var all = Row(Kind.Archer, 16, 13, 12).Concat(Row(Kind.Spearman, 8, 20, 17)).ToArray(); hands = Row(Kind.Settler, 6, 14, 22); var since = new Dictionary<int, (int X, int Y, int T)>(); var houses = new[] { north, west, corner, pair, keep };
            for (int t = 0; t < 6000; t++)
            {
                if (t % 25 == 0 && t < 5000)
                {
                    orders++; var some = all.Where(e => d.Next(3) == 0).ToArray(); if (some.Length > 0) switch (d.Next(8))
                        {
                            case 0: Order(some, Cmd.Board, target: houses[d.Next(5)].Id); break;
                            case 1: Order(some, Cmd.Move, 11 + d.Next(15), 11 + d.Next(15)); break;
                            case 2: { int i = 10 + d.Next(17); var (x, y) = d.Next(4) switch { 0 => (i, 10), 1 => (i, 26), 2 => (10, i), _ => (26, i) }; Order(some, d.Next(2) == 0 ? Cmd.Move : Cmd.AttackMove, x, y); break; }
                            case 3: Order(some, Cmd.Stop); break;
                            case 4: Go(houses[d.Next(5)], Cmd.Unload, 10 + d.Next(17), d.Next(2) == 0 ? 10 : 26, arg: d.Next(2) == 0 ? 3 : 0); break;
                            case 5: Order(some, Cmd.Hold, arg: d.Next(2)); break;
                            case 6: { int i = 10 + d.Next(17); var (x, y) = d.Next(4) switch { 0 => (i, 10), 1 => (i, 26), 2 => (10, i), _ => (26, i) }; var k = new[] { Kind.Tower, Kind.Bastion, Kind.Cauldron, Kind.Tower }[d.Next(4)]; if (Can(k, x, y) && (k != Kind.Bastion || !w.Buildings.Exists(b => !b.Dead && b.Kind == Kind.Bastion))) { Place(hands, k, x, y); built++; } break; }
                            case 7: { var open = w.Buildings.Find(b => !b.Dead && !b.Built); if (open != null && d.Next(3) == 0) { Go(open, Cmd.Delete); undone++; } break; }
                        }
                }
                w.Step(null); w.Events.Clear();
                foreach (var e in all)
                {
                    if (e.Inside != 0 || e.Dead) { since.Remove(e.Id); continue; } int x = e.X >> 10, y = e.Y >> 10; bool inTower = w.Paths.Indoors(x, y), free = e.Up ? w.Paths.Deck(x, y) != 0 : inTower || w.Block[y * w.Size + x] == 0;
                    if (!free) { odd++; if (first == "") first = $"Takt {t}: {e.Kind} {e.Order} bei {Where(new[] { e })}"; }
                    if (!since.TryGetValue(e.Id, out var s) || s.X != e.X || s.Y != e.Y || !inTower) since[e.Id] = (e.X, e.Y, t); else if (t - s.T == 120) { stuck++; if (first == "") first = $"Takt {t}: {e.Kind} {e.Order} steckt bei {Where(new[] { e })}"; }
                    if (!e.Up && !inTower && !Within(e)) { lost++; if (first == "") first = $"Takt {t}: {e.Kind} {e.Order} draußen bei {Where(new[] { e })}"; }
                }
            }
            Check(all.All(e => e.Dead || e.Inside != 0 || e.Order == Grenzmark.Sim.Order.Idle), $"Lauf {seed}: am Ende sind alle zur Ruhe gekommen ({string.Join(" ", all.Where(e => e.Inside == 0 && e.Order != Grenzmark.Sim.Order.Idle).Select(e => e.Kind + " " + e.Order + " " + Where(new[] { e })))})");
        }
        Check(stuck == 0 && lost == 0 && odd == 0, $"{orders} Befehle kreuz und quer, {built} Neubauten in der Mauer, {undone} aufgegeben: {stuck} steckten fest, {lost} standen draußen, {odd} in der Wand {first}");

        // ---------------------------------------------------------------- Alte Partien steigen auf die neuen Regeln um
        Fresh(8); north = B(Kind.Tower, 18, 26); Ring(); bows = Row(Kind.Archer, 3, 16, 18); Check(!w.Paths.Indoors(ox + 18, oy + 26) && north.Door == -2, "nach den alten Regeln ist der Turm kein Durchgang"); w.Execute(new Command { Type = Cmd.Renew, Player = 0, Arg = GameSetup.Latest }); Step(25); Order(bows, Cmd.Move, 14, 26); Check(w.Rules == GameSetup.Latest && w.Setup.Rules == 8 && Step(900, () => bows.All(b => b.Up && b.Order == Grenzmark.Sim.Order.Idle)), $"nach dem Umstieg schon ({Where(bows)})");
        for (int rules = 1; rules < GameSetup.Latest; rules++)
        {
            Fresh(rules); var hall = w.Buildings.First(b => b.Owner == 0 && b.Kind == Kind.Hall); north = B(Kind.Tower, 18, 26); keep = B(Kind.Fortress, 30, 30); var market = B(Kind.Market, 30, 20); Ring(); bool bare = north.Crew == null; w.Execute(new Command { Type = Cmd.Renew, Arg = GameSetup.Latest }); bows = Row(Kind.Archer, 2, 16, 18); Order(bows, Cmd.Board, target: north.Id); Go(market, Cmd.Train, arg: (int)Kind.TradeCart);
            Check(bare == rules < 3 && Step(600, () => north.Crew.Count == 2) && hall.Crew != null && keep.Crew != null && market.Queue != null, $"Stand {rules}: Turm, Feste und Halle lassen sich danach besetzen"); Step(200);
        }
        w.Execute(new Command { Type = Cmd.Renew, Arg = 3 }); w.Execute(new Command { Type = Cmd.Renew, Arg = 200 }); Check(w.Rules == GameSetup.Latest, "zurück geht es nicht, und unbekannte Regeln gelten nicht");
        // Dateien: alter Aufbau, neuer Aufbau mit altem Anfang, Umstieg im Verlauf
        var save = new SaveGame { Slot = 0, Setup = Setup(2, 3, MapType.Heide) }; save.Setup.Rules = 3; byte[] Bytes(int layout) { var ms = new MemoryStream(); save.Write(ms, layout); return ms.ToArray(); } var old = SaveGame.Read(new MemoryStream(Bytes(3))); var now = SaveGame.Read(new MemoryStream(Bytes(GameSetup.Latest)));
        Check(old.Setup.Rules == 3 && now.Setup.Rules == 3 && now.Rules == 3, "der Spielstand weiß, nach welchen Regeln die Partie begann"); save.Turns.Add(new List<Command> { new Command { Type = Cmd.Renew, Arg = GameSetup.Latest } }); now = SaveGame.Read(new MemoryStream(Bytes(GameSetup.Latest))); Check(now.Setup.Rules == 3 && now.Rules == GameSetup.Latest, "und dass sie danach umgestiegen ist");
    }
}
