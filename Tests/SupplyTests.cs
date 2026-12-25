using System;
using System.Linq;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Warenkette Weizen, Mehl, Brot und Hopfen, Bier, Schenke; danach Stimmung mit Steuern, Rationen, Zuzug und Weggang.</summary>
    static void SupplyTests()
    {
        const int Bread = (int)Res.Bread, Beer = (int)Res.Beer, Grain = (int)Res.Grain, Flour = (int)Res.Flour, Hops = (int)Res.Hops;
        World New(Faction f = Faction.Sachsen, bool rich = true)
        {
            var s = new GameSetup { Seed = 3, Map = MapType.Heide, PointLimit = 0 }; for (int i = 0; i < 2; i++) s.Slots[i] = new Slot { Type = SlotType.Human, Name = "S" + i, Faction = i == 0 ? f : Faction.Sachsen, Team = (byte)i };
            var w = new World(s); if (rich) foreach (var p in w.Players) { p.Era = 3; for (int i = 0; i < 4; i++) p.Stock[i] = 9000; } return w;
        }
        void Run(World w, int n) { for (int i = 0; i < n; i++) { w.Step(null); w.Events.Clear(); } }
        Entity Hall(World w) => w.Buildings.Find(b => b.Owner == 0 && b.Kind == Kind.Hall);
        Entity Settler(World w) { var h = Hall(w); return w.AddUnit(Kind.Settler, 0, h.X - 512, h.Y - 3 * 1024); }
        // Fertiges Haus so nah wie möglich an der Halle, mit freiem Feld ringsum
        Entity Put(World w, Kind k)
        {
            var h = Hall(w); int s = Defs.Get(k).Size;
            for (int r = 4; r < 20; r++) for (int y = h.TY - r; y <= h.TY + r; y++) for (int x = h.TX - r; x <= h.TX + r; x++)
                    {
                        bool ok = w.CanPlace(0, k, x, y); for (int b = -1; ok && b <= s; b++) for (int a = -1; a <= s; a++) if (!w.InMap(x + a, y + b) || w.Occ[(y + b) * w.Size + x + a] != 0) { ok = false; break; }
                        if (ok) return w.AddBuilding(k, 0, x, y, true);
                    }
            return null;
        }
        void Do(World w, Cmd c, Entity e, Entity target = null, int arg = 0) => w.Execute(new Command { Type = c, Player = 0, Ids = e == null ? new int[0] : new[] { e.Id }, Target = target == null ? 0 : target.Id, X = target == null ? 0 : target.TX, Y = target == null ? 0 : target.TY, Arg = (byte)arg });

        Console.WriteLine("Warenkette");
        {
            var w = New(); var p = w.Players[0]; Settler(w); w.Step(null); var h = Hall(w); int silver = p.Stock[1];
            var mason = Settler(w); Entity site = null; for (int r = 4; r < 14 && site == null; r++) for (int x = h.TX - r; x <= h.TX + r && site == null; x++) if (w.CanPlace(0, Kind.Wheat, x, h.TY - r)) { w.Execute(new Command { Type = Cmd.Build, Player = 0, Ids = new[] { mason.Id }, Arg = (byte)Kind.Wheat, X = x, Y = h.TY - r }); site = w.Buildings.Find(b => b.Kind == Kind.Wheat); }
            Run(w, 900); Check(site != null && site.Built && w.WorkerOf(site) == mason && mason.Order != Order.Idle, "Wer ein Weizenfeld baut, bestellt es danach"); Check(p.Stock[1] == silver - 50, "Weizenfeld kostet 50 Holz");
            Run(w, 1200); Check(p.Stock[Grain] > 10, $"Weizen kommt ins Lager ({p.Stock[Grain]})");
            var mill = Put(w, Kind.Mill); var bakery = Put(w, Kind.Bakery); w.Step(null); var miller = Settler(w); var baker = Settler(w); Do(w, Cmd.Gather, miller, mill); Do(w, Cmd.Gather, baker, bakery);
            Check(w.WorkerOf(mill) == miller && w.WorkerOf(bakery) == baker, "Rechtsklick stellt Müller und Bäcker an");
            var third = Settler(w); Do(w, Cmd.Gather, third, mill); Check(w.WorkerOf(mill) == miller && third.Order == Order.Idle, "Eine besetzte Mühle nimmt keinen zweiten Müller");
            p.Stock[Grain] += 300; p.Ration = 0; int flour = 0, waited = 0, t0 = w.Tick; bool idle = false;
            for (int i = 0; i < 2400; i++) { Run(w, 1); flour = Math.Max(flour, p.Stock[Flour]); if (baker.Order == Order.Work && !baker.Working && !baker.Moving) waited++; idle |= miller.Order != Order.Work || baker.Order != Order.Work; }
            Check(!idle, "Müller und Bäcker bleiben bei ihrer Arbeit"); Check(p.Stock[Bread] > 40, $"Zwei Minuten Mühle und Bäckerei: {p.Stock[Bread]} Brot, noch {p.Stock[Flour]} Mehl, Bäcker wartete {waited / 20} s"); int per = p.Stock[Bread] / 2; Check(per >= 25 && per <= 60, $"rund {per} Brot je Minute");
            // Weizen, der irgendwo in der Kette steckt, geht nicht verloren: alles ablaufen lassen
            foreach (var u in w.Units.ToArray()) if (u.Owner == 0 && u != miller && u != baker) u.Dead = true; p.Stock[Grain] = 100; p.Stock[Flour] = 0; p.Stock[Bread] = 0; mill.Amount = bakery.Amount = 0; miller.CarryAmount = baker.CarryAmount = 0; Run(w, 5000);
            int left = p.Stock[Grain] + p.Stock[Flour] + p.Stock[Bread] + mill.Amount + bakery.Amount + miller.CarryAmount + baker.CarryAmount; Check(left == 100 && p.Stock[Bread] >= 90, $"aus 100 Weizen werden 100 Brote, nichts geht verloren ({p.Stock[Bread]} Brot, {left} gesamt)");
            int food = p.Stock[0]; p.Ration = 2; p.Stock[Bread] = 400; for (int i = 0; i < 40; i++) w.AddUnit(Kind.Spearman, 0, h.X - 5000 + i * 200, h.Y - 5 * 1024); int bread = p.Stock[Bread]; Run(w, 2400); int ate = bread + 0 - p.Stock[Bread]; Check(p.Stock[0] == food && ate >= 25 && ate <= 31, $"Brot kommt zuerst auf den Tisch: 42 Leute essen in zwei Minuten {ate} Brote statt 84 Nahrung"); Check(p.Loaf == 100 && w.SwayOf(p).Bread == World.BreadMood, "Wer nur Brot isst, hebt die Stimmung um 15");
            // Mühle fällt: der Müller bringt weg, was er hat, und ist dann frei
            miller.CarryAmount = 0; p.Stock[Grain] = 50; Run(w, 260); w.Execute(new Command { Type = Cmd.Delete, Player = 0, Ids = new[] { mill.Id } }); Run(w, 400); Check(miller.Order == Order.Idle && miller.CarryAmount == 0 && w.Get(mill.Id) == null, "Ohne Mühle wird der Müller frei");
        }
        {
            var w = New(Faction.Byzantiner); var p = w.Players[0]; Settler(w); w.Step(null); var garden = Put(w, Kind.Hopyard); var brew = Put(w, Kind.Brewery); var inn = Put(w, Kind.Tavern); w.Step(null); var men = new[] { Settler(w), Settler(w) }; Do(w, Cmd.Gather, men[0], garden); Do(w, Cmd.Gather, men[1], brew);
            Check(w.GuestsOf(0) == p.Pop && p.Merry == 0, $"Schenke steht, alle {p.Pop} Leute wären dabei"); Run(w, 3600); int beer = p.Stock[Beer]; Check(beer > 5, $"Hopfen wird zu Bier ({beer} im Lager nach drei Minuten, {p.Stock[Hops]} Hopfen)"); Check(p.Merry == 100 && w.SwayOf(p).Beer == World.BeerMood, "Bier für alle hebt die Stimmung um 20");
            for (int i = 0; i < 70; i++) w.AddUnit(Kind.Spearman, 0, garden.X + i * 50, garden.Y - 5 * 1024); p.Stock[Beer] = 500; Run(w, 2400); Check(p.Merry > 40 && p.Merry < 60, $"Eine Schenke reicht für 40 von {p.Pop} Leuten ({p.Merry} %)"); int drunk = 500 + 0 - p.Stock[Beer]; Check(drunk <= 20, $"und braucht dafür zehn Bier je Minute");
            var market = Put(w, Kind.Market); p.Stock[Beer] = 250; int s = p.Stock[3]; Do(w, Cmd.Trade, market, null, 16 + Beer); Check(p.Stock[Beer] == 150 && p.Stock[3] == s + 170, "Handelsplatz kauft 100 Bier für 170 Silber (Byzantiner)");
            Do(w, Cmd.Trade, market, null, 16 + Hops); Do(w, Cmd.Trade, market, null, 16 + Bread); Do(w, Cmd.Trade, market, null, 99); Do(w, Cmd.Trade, market, null, 255); Check(p.Stock[3] == s + 170, "Hopfen, fehlendes Brot und Unsinn werden nicht gehandelt");
        }
        {
            // Bauern, Müller und Bäcker mit Umwegen: Befehle mitten in der Arbeit
            var w = New(); var p = w.Players[0]; Settler(w); w.Step(null); var mill = Put(w, Kind.Mill); var mill2 = Put(w, Kind.Mill); w.Step(null); p.Stock[Grain] = 200; var a = Settler(w); var b = Settler(w); var c = Settler(w);
            w.Execute(new Command { Type = Cmd.Gather, Player = 0, Ids = new[] { a.Id, b.Id, c.Id }, Target = mill.Id }); int busy = new[] { a, b, c }.Count(u => u.Order == Order.Work); Check(busy == 2 && w.WorkerOf(mill) != null && w.WorkerOf(mill2) != null, "Drei Leute auf zwei Mühlen: zwei fangen an, einer bleibt frei");
            Run(w, 300); var m = w.WorkerOf(mill); w.Execute(new Command { Type = Cmd.Move, Player = 0, Ids = new[] { m.Id }, X = m.X + 3000, Y = m.Y }); Run(w, 60); Check(w.WorkerOf(mill) == null, "Weggeschickter Müller gibt die Stelle frei"); Do(w, Cmd.Assist, m, mill); Run(w, 200); Check(w.WorkerOf(mill) == m, "Rechtsklick auf die unbesetzte Mühle stellt ihn wieder ein");
            var hall = Hall(w); w.Execute(new Command { Type = Cmd.Delete, Player = 0, Ids = new[] { mill2.Id } }); var bakery = Put(w, Kind.Bakery); w.Execute(new Command { Type = Cmd.Rally, Player = 0, Ids = new[] { hall.Id }, Target = bakery.Id, X = bakery.X, Y = bakery.Y }); w.Execute(new Command { Type = Cmd.Train, Player = 0, Ids = new[] { hall.Id }, Arg = (byte)Kind.Settler }); Run(w, 420); Check(w.WorkerOf(bakery) != null, "Sammelpunkt auf der Bäckerei: der neue Siedler wird Bäcker");
        }

        Console.WriteLine("Stimmung");
        {
            var w = New(); var p = w.Players[0]; for (int i = 0; i < 16; i++) Settler(w); w.AddUnit(Kind.Scout, 0, 40000, 40000); Put(w, Kind.Hut); Put(w, Kind.Hut); w.Step(null); int n = w.SettlersOf(0); p.Stock[3] = 0; int food = p.Stock[0]; Run(w, 1200);
            Check(p.Mood == 50 && p.Stock[3] == 0 && w.Vigor(0) == 100, $"Ohne Steuern, mit vollen Rationen bleibt die Stimmung bei 50"); Check(Math.Abs(food - p.Stock[0] - p.Pop) <= 1, $"{p.Pop} Leute essen in der Minute {food - p.Stock[0]} Nahrung");
            foreach (var (tax, per, mood) in new[] { (1, n / 2, 43), (2, n, 35), (3, 2 * n, 20) }) { p.Mood = mood; w.Execute(new Command { Type = Cmd.Tax, Player = 0, Arg = (byte)tax }); int s = p.Stock[3], first = w.SettlersOf(0); Run(w, 1200); Check(Math.Abs(p.Stock[3] - s - per) <= 2 + 2 * (first - w.SettlersOf(0)), $"Steuern {World.TaxNames[tax]}: {p.Stock[3] - s} Silber von {n} Siedlern je Minute, Ziel {w.SwayOf(p).Goal}"); }
            w.Execute(new Command { Type = Cmd.Tax, Player = 0, Arg = 9 }); w.Execute(new Command { Type = Cmd.Ration, Player = 0, Arg = 200 }); Check(p.Tax == 3 && p.Ration == 2, "unmögliche Stufen werden ignoriert");
        }
        {
            // Kurz leeres Lager schadet nicht, langes schon
            var w = New(); var p = w.Players[0]; for (int i = 0; i < 16; i++) Settler(w); Put(w, Kind.Hut); Put(w, Kind.Hut); w.Step(null); Run(w, 100); p.Stock[0] = 0; Run(w, 800); Check(p.Fed == 100 && p.Mood == 50, "40 Sekunden ohne Nahrung nehmen die Leute hin"); p.Stock[0] = 200; Run(w, 40); int eaten = 200 - p.Stock[0]; Check(eaten >= 10 && eaten <= 20 && p.Fed == 100, $"und holen {eaten} Rationen nach");
            p.Stock[0] = 0; int n = w.SettlersOf(0); int hunger = 0, leave = 0; for (int i = 0; i < 6000; i++) { w.Step(null); foreach (var e in w.Events) { if (e.Type == Ev.Hunger && e.Player == 0) hunger++; if (e.Type == Ev.Leave) leave++; } w.Events.Clear(); if (i == 2400) Check(p.Fed < 20 && p.Mood < 30, $"nach zwei Minuten Hunger: versorgt {p.Fed} %, Stimmung {p.Mood}"); }
            Check(hunger > 10 && leave > 3 && w.SettlersOf(0) == n - leave, $"Hungernde Siedler gehen fort ({leave} von {n}), {w.Units.Count(u => u.Order == Order.Leave)} noch unterwegs"); Check(p.Losses == 0, "Wer geht, zählt nicht als gefallen"); Check(w.Vigor(0) == 80, "Arbeitstempo sinkt auf 80 %"); Run(w, 9000); Check(w.SettlersOf(0) == World.Core, $"ein Kern von {World.Core} Siedlern bleibt");
        }
        {
            // Zuzug, Tempo
            var w = New(); var p = w.Players[0]; for (int i = 0; i < 12; i++) Settler(w); for (int i = 0; i < 4; i++) Put(w, Kind.Hut); Put(w, Kind.Tavern); w.Step(null); p.Stock[Bread] = p.Stock[Beer] = 4000; int n = w.SettlersOf(0), come = 0; Run(w, 1800); Check(p.Mood >= 80, $"Brot und Bier: Stimmung {p.Mood}"); for (int i = 0; i < 3300; i++) { w.Step(null); foreach (var e in w.Events) if (e.Type == Ev.Arrive) come++; w.Events.Clear(); }
            Check(come >= 3 && come <= 5 && w.SettlersOf(0) == n + come, $"Leute ziehen zu: {come} in knapp drei Minuten"); var fresh = w.Units.FindAll(u => u.Fresh); Check(fresh.Count == come && fresh.Any(u => u.Order == Order.Idle && FMath.Dist(u.X, u.Y, Hall(w).X, Hall(w).Y) < 7 * 1024), "und melden sich an der Halle"); Check(w.Vigor(0) >= 112, $"Arbeitstempo {w.Vigor(0)} %");
            var yard = Put(w, Kind.Stable); int Time(int mood) { p.Mood = mood; var h = yard; int left = w.Units.Count; w.Execute(new Command { Type = Cmd.Train, Player = 0, Ids = new[] { h.Id }, Arg = (byte)Kind.Scout }); int t = 0; while (h.Queue.Count > 0 && t < 2000) { p.Mood = mood; w.Step(null); w.Events.Clear(); t++; } return t; }
            int bad = Time(0), mid = Time(50), good = Time(100); Check(mid >= 358 && mid <= 364 && bad >= 445 && good <= 305, $"Späher braucht je nach Stimmung {bad / 20.0:0.0}, {mid / 20.0:0.0} oder {good / 20.0:0.0} s");
            // Trauer um Erschlagene
            p.Grief = 0; var victim = w.Units.Find(u => u.Owner == 0 && u.Kind == Kind.Settler); victim.Hp = 1; var foe = w.AddUnit(Kind.Swordsman, 1, victim.X + 700, victim.Y); w.Execute(new Command { Type = Cmd.Attack, Player = 1, Ids = new[] { foe.Id }, Target = victim.Id }); for (int i = 0; i < 200 && !victim.Dead; i++) Run(w, 1); Check(victim.Dead && p.Grief >= 2, "Ein erschlagener Siedler drückt die Stimmung"); foe.Dead = true; Run(w, 1000); Check(p.Grief == 0, "das klingt wieder ab");
            var k = w.Markers[0]; k.Owner = 0; w.Markers[1].Owner = 0; Check(w.SwayOf(p).Marks == 4, "Marksteine heben die Stimmung");
        }
        {
            // Wenig Volk in der ersten Epoche: ohne Eingriff darf niemand hungern
            var w = New(rich: false); var p = w.Players[0]; int low = 100; for (int i = 0; i < 20 * 60 * 5; i++) { w.Step(null); w.Events.Clear(); low = Math.Min(low, p.Mood); } Check(low >= 42 && p.Stock[0] >= 220, $"Fünf Minuten Nichtstun kosten nur {250 - p.Stock[0]} Nahrung, Stimmung nie unter {low}");
        }
    }
}
