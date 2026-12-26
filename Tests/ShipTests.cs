using System;
using System.Collections.Generic;
using System.Linq;
using Grenzmark.Sim;

static partial class Program
{
    static int Around(World w, Func<Entity, bool> which, int x, int y, int range) => w.Nodes.Count(e => which(e) && FMath.Dist(e.TX, e.TY, x, y) <= range);

    /// <summary>Seekarten: gleich für alle Startplätze, alles Nötige in der Nähe, Häfen möglich, Inseln wirklich getrennt.</summary>
    static void SeaMapTests()
    {
        Console.WriteLine("Seekarten"); bool turned = true, dry = true, berth = true, stock = true, apart = true, linked = true, fish = true, one = true, marks = true, clear = true; string first = "";
        void Note(ref bool all, bool ok, string where) { if (ok) return; all = false; if (first.Length < 300) first += where + "; "; }
        foreach (var map in new[] { MapType.Binnenmeer, MapType.Kueste, MapType.Inseln }) foreach (int players in new[] { 1, 2, 3, 4, 5, 6, 8 }) foreach (uint seed in new uint[] { 1, 2, 3, 77, 4711 })
                {
                    var w = new World(Setup(players, seed, map)); int n = w.Size; string at = $"{map} {players} Spieler Saat {seed}"; var starts = w.Players.Where(p => p.Active).ToArray();
                    for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (w.Ground[y * n + x] == Ground.Water != (w.Ground[x * n + n - 1 - y] == Ground.Water)) { Note(ref turned, false, at + $" Drehung {x},{y}"); y = n; break; }
                    var isles = starts.Select(p => w.IsleAt(p.StartX, p.StartY)).ToArray(); Note(ref dry, isles.All(i => i != 0), at + " Start im Wasser");
                    if (map == MapType.Inseln) Note(ref apart, isles.Distinct().Count() == players && !isles.Contains(w.IsleAt(n / 2, n / 2)), at + " Inseln hängen zusammen"); else Note(ref linked, isles.Distinct().Count() == 1, at + " Starts getrennt");
                    foreach (var p in starts)
                    {
                        int near = 0; bool swim = false; for (int y = p.StartY - 32; y <= p.StartY + 32; y++) for (int x = p.StartX - 32; x <= p.StartX + 32; x++) if (w.InMap(x, y) && w.Quay(x, y, out _) && FMath.Dist(x, y, p.StartX, p.StartY) <= 32) near++;
                        Note(ref berth, near >= 3, at + $" Spieler {p.Id}: nur {near} Hafenplätze"); foreach (var s in w.Nodes) if (s.Kind == Kind.Shoal && FMath.Dist(s.TX, s.TY, p.StartX, p.StartY) <= 42) swim = true; Note(ref fish, swim, at + $" Spieler {p.Id}: kein Schwarm in der Nähe");
                        int Reach(Kind k, int range) => w.Nodes.Count(e => e.Kind == k && FMath.Dist(e.TX, e.TY, p.StartX, p.StartY) <= range && w.Borders(e.TX, e.TY, 1, w.RegionAt(p.StartX, p.StartY + 3)));
                        int berries = Reach(Kind.Berries, 14), silver = Reach(Kind.SilverRock, 14), stone = Reach(Kind.StoneRock, 14), wood = Reach(Kind.Tree, 18); Note(ref stock, berries >= 4 && silver >= 4 && stone >= 3 && wood >= 14, at + $" Spieler {p.Id}: Beeren {berries} Silber {silver} Stein {stone} Bäume {wood}");
                    }
                    int seas = 0; for (int i = 1; ; i++) { bool any = false; foreach (int t in Enumerable.Range(0, n * n)) if (w.BasinId(t) == i) { any = true; break; } if (!any) break; if (w.BasinSize(i) >= World.OpenWater) seas++; }
                    Note(ref one, seas == 1, at + $" {seas} Gewässer"); foreach (var m in w.Markers) Note(ref marks, w.IsleOf(m) != 0 && w.RegionAt(m.TX, m.TY) != 0, at + " Markstein unerreichbar");
                    foreach (var e in w.Nodes) if (!e.Kind.Fishy() && w.Ground[e.TY * n + e.TX] == Ground.Water || e.Kind.Fishy() && w.Ground[e.TY * n + e.TX] != Ground.Water) Note(ref clear, false, at + $" {e.Kind} falsch");
                }
        Check(turned, "Land und Wasser liegen nach jeder Vierteldrehung gleich"); Check(dry && linked, "Alle Startplätze liegen an Land, bei Küste und Binnenmeer auf demselben"); Check(apart, "Auf der Inselkarte hat jeder seine eigene Insel, auch die Mitte ist eine");
        Check(berth, "Jeder findet Platz für einen Hafen"); Check(fish, "und einen Fischschwarm davor"); Check(stock, "Beeren, Silber, Stein und Holz liegen in Reichweite der Halle"); Check(one, "Es gibt genau ein offenes Gewässer, das alle verbindet"); Check(marks && clear, "Marksteine und Vorkommen stehen an Land, Fische im Wasser"); if (first != "") Console.WriteLine("   " + first);
        var old = new World(Setup(2, 1, MapType.Flusstal)); Check(!old.Setup.Maritime && old.Nodes.Any(e => e.Kind == Kind.ShoreFish), "An den Ufern der alten Karten stehen jetzt Uferfische");
    }

    /// <summary>
    /// Häfen, Fischerei, Überfahrten und Seekampf auf einer gestellten Karte: Land links bis x = 40 und rechts ab x = 60, dazwischen ein Sund.
    /// </summary>
    static void ShipTests()
    {
        const int F = 1024, L = 40, R = 60; World w = null;
        void Fresh(Faction a = Faction.Sachsen, Faction b = Faction.Sachsen)
        {
            var s = Setup(2, 5, MapType.Inseln); s.PointLimit = 0; for (int i = 0; i < 2; i++) { s.Slots[i].Type = SlotType.Human; s.Slots[i].Faction = i == 0 ? a : b; } w = new World(s); int n = w.Size;
            foreach (var l in new[] { w.Nodes, w.Markers, w.Animals }) foreach (var e in l) { e.Dead = true; if (!e.IsAnimal) { w.Occ[e.TY * n + e.TX] = 0; } } w.Nodes.Clear(); w.Markers.RemoveAll(m => m.TX != n / 2 || m.TY != n / 2); w.Animals.Clear();
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { bool land = y > 3 && y < n - 4 && (x > 3 && x <= L || x >= R && x < n - 4) && !(x >= 10 && x < 15 && y >= 60 && y < 65); int t = y * n + x; w.Ground[t] = land ? Ground.Grass : Ground.Water; if (w.Occ[t] == 0) w.Block[t] = land ? (byte)0 : (byte)1; }
            for (int i = 0; i < 2; i++) { w.Players[i].Era = 3; for (int k = 0; k < 4; k++) w.Players[i].Stock[k] = 9000; } w.Survey(); for (int i = 0; i < 2; i++) for (int k = 0; k < 8; k++) w.AddBuilding(Kind.Hut, i, (i == 0 ? 6 : 78) + k % 4 * 4, (i == 0 ? 84 : 10) + k / 4 * 4, true); w.Step(null);
        }
        Entity B(Kind k, int x, int y, int owner = 0) => w.AddBuilding(k, owner, x, y, true);
        Entity U(Kind k, int x, int y, int owner = 0) => w.AddUnit(k, owner, x * F + 512, y * F + 512);
        Entity[] Men(Kind k, int count, int x, int y, int owner = 0) => Enumerable.Range(0, count).Select(i => U(k, x + i % 6, y + i / 6, owner)).ToArray();
        void Order(IEnumerable<Entity> who, Cmd c, int x, int y, Entity target = null, int arg = 0) { var l = who.ToArray(); bool build = c == Cmd.Build; w.Execute(new Command { Type = c, Player = (byte)l[0].Owner, Ids = l.Select(e => e.Id).ToArray(), X = build ? x : x * F + 512, Y = build ? y : y * F + 512, Target = target == null ? 0 : target.Id, Arg = (byte)arg }); }
        void Go(Entity e, Cmd c, int x, int y, Entity target = null, int arg = 0) => Order(new[] { e }, c, x, y, target, arg);
        // Bei jedem Takt gilt: Schiffe im Fahrwasser, Leute an Land
        int stray = 0; void Watch() { foreach (var u in w.Units) if (!u.Dead && u.Inside == 0) { int t = (u.Y >> 10) * w.Size + (u.X >> 10); if (u.IsShip ? w.Sea[t] != 0 : w.Ground[t] == Ground.Water && !w.Get(w.Occ[t]).IsBuildingSafe()) { if (stray++ == 0) Console.WriteLine($"   verirrt: {u.Kind} von {u.Owner} auf {u.X >> 10},{u.Y >> 10}, Auftrag {u.Order}, Takt {w.Tick}"); } } }
        bool Step(int ticks, Func<bool> done = null) { for (int i = 0; i < ticks; i++) { w.Step(null); Watch(); if (done != null && done()) return true; w.Events.Clear(); } return done == null; }
        bool Near(Entity e, int x, int y, int fields = 2) => FMath.Dist(e.X, e.Y, x * F + 512, y * F + 512) <= fields * F;
        Entity At(int x, int y) => w.Get(w.Occ[y * w.Size + x]); int Food() => w.Players[0].Stock[0];

        Console.WriteLine("Fahren");
        {
            bool good = true; for (int i = 0; i < 1024; i += 16) { double r = i * Math.PI / 512; int a = FMath.Angle((int)(Math.Cos(r) * 5000), (int)(Math.Sin(r) * 5000)); if (Math.Abs(FMath.Turn(a, i)) > 3) good = false; } Check(good, "Winkel in 1024 Schritten, ohne Gleitkommazahlen"); Check(FMath.Turn(1000, 20) == 44 && FMath.Turn(20, 1000) == -44, "Drehung nimmt immer den kürzeren Weg");
            Fresh(); var boat = U(Kind.Cog, 50, 20); boat.Course = 256; int most = 0, last = boat.Course; bool still = false; Go(boat, Cmd.Move, 50, 70);
            Step(40); int early = boat.Pace; Check(Step(1800, () => { most = Math.Max(most, boat.Pace); return Near(boat, 50, 70, 1) && boat.Order == Grenzmark.Sim.Order.Idle; }), "Kogge fährt den Sund entlang"); Check(most <= w.SpeedOf(boat) && most > w.SpeedOf(boat) * 9 / 10 && early > 20, $"und nimmt dabei Fahrt auf ({early}, dann {most} von {w.SpeedOf(boat)})");
            Go(boat, Cmd.Move, 50, 40); int sharp = 0; Step(600, () => { int d = Math.Abs(FMath.Turn(last, boat.Course)); sharp = Math.Max(sharp, d); last = boat.Course; still |= boat.Pace < 20; return Near(boat, 50, 40, 1); }); Check(sharp <= boat.Def.Turn && still, $"Wende nur Stück für Stück ({sharp} von {boat.Def.Turn} je Takt), dabei fast ohne Fahrt");
            Go(boat, Cmd.Move, 30, 40); Step(900, () => boat.Order == Grenzmark.Sim.Order.Idle); Check(boat.X >> 10 <= L + 3 && boat.Order == Grenzmark.Sim.Order.Idle, "Klick aufs Land: das Schiff fährt nur bis ans Ufer"); var man = U(Kind.Spearman, 30, 40); int before = w.Paths.Effort; Go(man, Cmd.Move, 70, 40); w.Step(null); int cost = w.Paths.Effort; Step(500, () => man.Order == Grenzmark.Sim.Order.Idle); Check(man.X >> 10 >= L - 2 && man.X >> 10 <= L && cost < 3000, $"Ein Speerträger geht zum Ufer, statt die ganze Insel abzusuchen ({cost} Felder)");
            var fleet = Enumerable.Range(0, 12).Select(i => U(Kind.Cog, 46 + i % 4 * 2, 60 + i / 4 * 2)).ToArray(); Order(fleet, Cmd.Move, 50, 25); Step(1500, () => fleet.All(s => s.Order == Grenzmark.Sim.Order.Idle)); int tight = 0; Step(60); foreach (var a in fleet) foreach (var b in fleet) if (a.Id < b.Id) { int dx = a.X - b.X, dy = a.Y - b.Y, d = Math.Max(1, FMath.Dist(0, 0, dx, dy)); if (d < (World.Girth(a, dx, dy, d) + World.Girth(b, dx, dy, d)) * 4 / 5) tight++; }
            Check(fleet.All(s => Near(s, 50, 25, 10)) && tight == 0, $"Zwölf Koggen kommen an und liegen nicht ineinander ({tight} zu eng)"); Check(stray == 0, "Kein Schiff an Land, niemand im Wasser");
        }

        Console.WriteLine("Häfen");
        {
            Fresh(); Check(w.CanPlace(0, Kind.Harbor, L - 1, 30) && w.CanPlace(0, Kind.Harbor, L + 1, 30) && !w.CanPlace(0, Kind.Harbor, L - 2, 30) && !w.CanPlace(0, Kind.Harbor, L + 2, 30) && !w.CanPlace(0, Kind.Harbor, 20, 40), "Ein Hafen steht am Ufer, nicht im Land und nicht draußen im Wasser"); Check(!w.CanPlace(0, Kind.Harbor, 13, 61) && !w.CanPlace(0, Kind.Harbor, 9, 61), "Ein Teich ist zu klein dafür"); Check(!w.CanPlace(0, Kind.Hut, L, 30) && !w.CanPlace(0, Kind.Weir, L + 1, 30) && w.CanPlace(0, Kind.Weir, 49, 30), "Häuser nur an Land, Reusen nur im Wasser");
            var men = Men(Kind.Settler, 4, 36, 30); int wood = w.Players[0].Stock[1]; Order(men, Cmd.Build, L, 30, null, (int)Kind.Harbor); var harbor = At(L, 30); Check(harbor != null && harbor.Kind == Kind.Harbor && harbor.Facing == 0 && w.Players[0].Stock[1] == wood - 150, "Siedler legen einen Hafen an, die Front zum Wasser"); Check(w.Sea[31 * w.Size + L + 3] != 0 || w.Sea[31 * w.Size + L + 3] == 0 && w.Sea[31 * w.Size + L + 2] != 0, "Unter dem Steg fährt kein Schiff"); Check(Step(1500, () => harbor.Built), "und bauen ihn vom Land aus fertig");
            Go(harbor, Cmd.Train, 0, 0, null, (int)Kind.FishingBoat); Go(harbor, Cmd.Train, 0, 0, null, (int)Kind.ThunderCog); Go(harbor, Cmd.Train, 0, 0, null, (int)Kind.Longship); Check(harbor.Queue.Count == 1, "Donnerkogge erst mit Schießpulver, Langschiff nur bei den Normannen"); w.Players[0].Techs[(int)Tech.Powder] = true; Go(harbor, Cmd.Train, 0, 0, null, (int)Kind.ThunderCog); Check(harbor.Queue.Count == 2, "mit Schießpulver geht es"); Step(1400); Check(w.Units.Count(u => u.IsShip && !u.Dead) == 2 && w.Units.Where(u => u.IsShip).All(u => w.Sea[(u.Y >> 10) * w.Size + (u.X >> 10)] == 0), "Fertige Schiffe liegen vor dem Hafen im Wasser");
            Fresh(Faction.Normannen, Faction.Byzantiner); harbor = B(Kind.Harbor, L, 30); var other = B(Kind.Harbor, R - 3, 30, 1); Go(harbor, Cmd.Train, 0, 0, null, (int)Kind.Longship); Go(harbor, Cmd.Train, 0, 0, null, (int)Kind.Dromon); Go(other, Cmd.Train, 0, 0, null, (int)Kind.Dromon); Go(other, Cmd.Train, 0, 0, null, (int)Kind.Longship); Check(harbor.Queue.Count == 1 && other.Queue.Count == 1 && other.Facing == 1, "Normannen bauen Langschiffe, Byzantiner Dromonen");
            Go(harbor, Cmd.Rally, 50, 60); Step(1500, () => w.Units.Any(u => u.Kind == Kind.Longship && Near(u, 50, 60))); Check(w.Units.Any(u => u.Kind == Kind.Longship && Near(u, 50, 60)), "Neue Schiffe fahren zum Sammelpunkt"); w.Execute(new Command { Type = Cmd.Delete, Player = 0, Ids = new[] { harbor.Id } }); Step(40); Check(w.Sea[31 * w.Size + L + 2] == 0 && w.Block[31 * w.Size + L + 1] == 1 && w.Block[31 * w.Size + L] == 0, "Nach dem Abriss ist das Wasser wieder frei, und das Land auch");
            // Ausbessern
            Fresh(); harbor = B(Kind.Harbor, L, 30); var cog = U(Kind.Cog, 50, 50); cog.Hp = 40; w.Players[0].Stock[1] = 500; Go(cog, Cmd.Assist, 0, 0, harbor); Check(Step(3000, () => cog.Hp == cog.MaxHp), "Der Hafen bessert ein Schiff aus, das zu ihm fährt"); Check(w.Players[0].Stock[1] <= 496 && w.Players[0].Stock[1] >= 493, $"für {500 - w.Players[0].Stock[1]} Holz"); Check(stray == 0, "Kein Schiff an Land, niemand im Wasser");
        }

        Console.WriteLine("Fischerei");
        {
            Fresh(); var harbor = B(Kind.Harbor, L, 30); var shoal = w.AddNode(Kind.Shoal, 50, 33); w.AddNode(Kind.Shoal, 52, 37); var bank = w.AddNode(Kind.ShoreFish, L + 1, 38); Step(21); var boat = U(Kind.FishingBoat, 46, 31); Go(boat, Cmd.Gather, 0, 0, shoal); int food = Food(), got = 0, had = 0; Step(2400, () => { if (boat.CarryAmount < had) got += had; had = boat.CarryAmount; return false; }); Check(got >= 40 && got <= 100, $"Ein Kahn bringt in zwei Minuten {got} Nahrung heim");
            shoal.Amount = 3; Step(1500); Check(shoal.Dead && boat.Order != Grenzmark.Sim.Order.Idle && w.Sea[33 * w.Size + 50] == 0 && w.Block[33 * w.Size + 50] == 1, "Ist der Schwarm leer, sucht er den nächsten; das Wasser bleibt Wasser");
            var man = U(Kind.Settler, 36, 36); Go(man, Cmd.Gather, 0, 0, w.Nodes.Find(n => n.Kind == Kind.Shoal)); Check(man.Order == Grenzmark.Sim.Order.Idle, "Siedler kommen an Schwärme draußen nicht heran"); Go(man, Cmd.Gather, 0, 0, bank); Check(Step(900, () => man.CarryAmount > 3 && man.X >> 10 <= L), "Uferfische fangen sie vom Strand aus"); food = Food(); boat.Dead = true; Check(Step(900, () => Food() > food + 5), "und bringen sie zum Hafen");
            // Reuse
            boat = U(Kind.FishingBoat, 47, 40); Go(man, Cmd.Build, 49, 42, null, (int)Kind.Weir); Check(At(49, 42) == null, "Siedler bauen keine Reusen"); Go(boat, Cmd.Build, 49, 42, null, (int)Kind.Weir); var weir = At(49, 42); Check(weir != null && Step(900, () => weir.Built), "Ein Fischerkahn baut eine Reuse"); food = Food(); Step(3000); Check(boat.Order != Grenzmark.Sim.Order.Idle && w.WorkerOf(weir) == boat && Food() > food + 60, $"und leert sie immer wieder ({Food() - food} Nahrung in zweieinhalb Minuten)");
            var second = U(Kind.FishingBoat, 47, 46); Go(second, Cmd.Gather, 0, 0, weir); Step(300); Check(w.WorkerOf(weir) == boat && second.Target != weir.Id, "Eine Reuse ernährt nur einen Kahn, der zweite sucht sich einen Schwarm"); int cap = w.CarryCap(boat); w.Players[0].Techs[(int)Tech.Nets] = true; Check(w.CarryCap(boat) == cap * 3 / 2, "Schleppnetze: der Kahn fasst die Hälfte mehr");
            w.Execute(new Command { Type = Cmd.Delete, Player = 0, Ids = new[] { harbor.Id } }); Step(900); Check(!boat.Dead && Food() >= food, "Ohne Hafen wartet der Kahn, ohne abzustürzen"); Check(stray == 0, "Kein Schiff an Land, niemand im Wasser");
        }

        Console.WriteLine("Überfahrt");
        {
            Fresh(); var ferry = U(Kind.Ferry, 46, 40); bool loud = Environment.GetEnvironmentVariable("LAUT") != null; var men = Men(Kind.Swordsman, 5, 30, 38).Concat(Men(Kind.Settler, 2, 30, 42)).Concat(Men(Kind.Rider, 2, 33, 42)).Concat(Men(Kind.Catapult, 1, 28, 40)).ToArray(); int pop = w.Players[0].Pop; w.Step(null); pop = w.Players[0].Pop; Order(men, Cmd.Board, 0, 0, ferry); bool full = Step(1500, () => { if (loud && w.Tick % 100 == 0) Console.WriteLine($"   {w.Tick}: Kahn {ferry.X / 1024.0:F1},{ferry.Y / 1024.0:F1} {ferry.Order} Fahrt {ferry.Pace}, an Bord {ferry.Crew.Count}; " + string.Join(" ", men.Where(m => m.Inside == 0).Select(m => $"{m.Kind} {m.X / 1024.0:F1},{m.Y / 1024.0:F1} {m.Order} Ziel {m.SpotX},{m.SpotY} F{m.Fails}"))); return ferry.Crew.Count == 10; }); Check(full, $"Der Kahn kommt ans Ufer und nimmt Fußvolk, Siedler, Reiter und Gerät an Bord ({ferry.Crew.Count})"); Step(2); Check(w.Players[0].Pop == pop, "Wer an Bord ist, zählt weiter mit");
            Go(ferry, Cmd.Move, 75, 45); Check(Step(1500, () => { if (loud && w.Tick % 50 == 0) Console.WriteLine($"   {w.Tick}: Kahn {ferry.X / 1024.0:F1},{ferry.Y / 1024.0:F1} {ferry.Order} nach {ferry.SpotX},{ferry.SpotY} Fahrt {ferry.Pace}, an Bord {ferry.Crew.Count} F{ferry.Fails}"); return ferry.Crew.Count == 0; }), "Klick aufs andere Ufer: übersetzen und alle an Land"); Step(500); Check(men.All(m => !m.Dead && m.Inside == 0 && m.X >> 10 >= R && Near(m, 75, 45, 7)), "Sie sammeln sich am Zielpunkt"); Check(ferry.Order == Grenzmark.Sim.Order.Idle && w.Sea[(ferry.Y >> 10) * w.Size + (ferry.X >> 10)] == 0, "Der leere Kahn bleibt am Strand liegen");
            Go(ferry, Cmd.Move, 30, 40); Step(900); Check(ferry.X >> 10 < 50, "Leer fährt er nur an die Küste, die man anklickt"); var many = Men(Kind.Spearman, 14, 28, 50); var second = U(Kind.Ferry, 47, 52); Order(many, Cmd.Board, 0, 0, second); Step(1800, () => ferry.Crew.Count + second.Crew.Count == 14); Check(second.Crew.Count == 10 && ferry.Crew.Count == 4, $"Vierzehn Mann verteilen sich auf zwei Kähne ({second.Crew.Count} und {ferry.Crew.Count})");
            Go(second, Cmd.Unload, 0, 0); Step(900, () => second.Crew.Count == 0); Check(second.Crew.Count == 0 && many.Count(m => m.Inside == 0 && m.X >> 10 <= L) == 10, "Aussteigen ohne Ziel: gleich an der nächsten Küste"); Go(ferry, Cmd.Move, 50, 80); Step(900); var lost = ferry.Crew.ToArray(); int down = w.Players[0].Pop; ferry.Hp = 1; var foe = U(Kind.Cog, 50, 76, 1); Step(600, () => ferry.Dead); Step(3); Check(ferry.Dead && lost.Length == 4 && lost.All(m => m.Dead) && w.Players[0].Pop <= down - 4, "Sinkt ein Kahn draußen, ertrinken alle an Bord");
            foe.Dead = true; ferry = U(Kind.Ferry, 43, 60); men = Men(Kind.Spearman, 6, 34, 60); Order(men, Cmd.Board, 0, 0, ferry); Step(1200, () => ferry.Crew.Count == 6); ferry.Hp = 1; foe = U(Kind.Cog, 48, 60, 1); Step(400, () => ferry.Dead); foe.Dead = true; Step(3); Check(ferry.Dead && men.All(m => !m.Dead && m.Inside == 0 && m.Hp < m.MaxHp && m.X >> 10 <= L), "Dicht am Ufer retten sie sich verletzt an Land");
            // Mitten auf See aussteigen geht nicht, das Schiff sucht sich eine Küste; und im Angriff landen
            Fresh(Faction.Normannen); var dragon = U(Kind.Longship, 44, 40); men = Men(Kind.Swordsman, 6, 34, 40); Order(men, Cmd.Board, 0, 0, dragon); Step(900, () => dragon.Crew.Count == 6); Check(dragon.Crew.Count == 6, "Ein Langschiff trägt sechs Mann"); var hut = B(Kind.Hut, 66, 40, 1); Go(dragon, Cmd.AttackMove, 67, 44); Check(Step(3000, () => hut.Dead), "und landet sie im Angriff: das Haus am Ufer fällt"); Check(stray == 0, "Kein Schiff an Land, niemand im Wasser");
            var archer = U(Kind.Archer, 30, 20); Go(archer, Cmd.Board, 0, 0, U(Kind.Cog, 45, 20)); Check(archer.Order != Grenzmark.Sim.Order.Board, "Kriegskoggen nehmen niemanden mit");
            // Das Drachenschiff der Wikinger trägt zehn, wirft drei Speere je Salve und kostet sie ein Fünftel weniger
            Fresh(Faction.Wikinger, Faction.Sachsen); var great = U(Kind.Drekkar, 44, 40); men = Men(Kind.Berserker, 12, 34, 40); Order(men, Cmd.Board, 0, 0, great); Step(1500, () => great.Crew.Count == 10); Step(60); Check(great.Crew.Count == 10 && men.Count(m => m.Inside == 0) == 2, $"Ein Drachenschiff trägt zehn Mann, zwei bleiben am Ufer (an Bord {great.Crew.Count})");
            hut = B(Kind.Hut, 66, 40, 1); Go(great, Cmd.AttackMove, 67, 44); Check(Step(3000, () => hut.Dead), "und landet sie im Angriff: das Haus am Ufer fällt"); Check(stray == 0, "Kein Schiff an Land, niemand im Wasser");
            Fresh(Faction.Wikinger, Faction.Sachsen); great = U(Kind.Drekkar, 47, 40); var aim = U(Kind.Cog, 50, 40, 1); aim.MaxHp = aim.Hp = 9999; Go(great, Cmd.Attack, 0, 0, aim); int spears = 0; Step(600, () => { spears = Math.Max(spears, w.Projectiles.Count(p => p.Owner == 0)); return aim.Hp < 9999; }); Check(spears == 3, $"Eine Salve sind drei Speere ({spears})");
            var berth = B(Kind.Harbor, L, 30); var theirs = B(Kind.Harbor, R - 3, 30, 1); int logs = w.Players[0].Stock[1], coins = w.Players[0].Stock[3]; Go(berth, Cmd.Train, 0, 0, null, (int)Kind.Drekkar); Go(berth, Cmd.Train, 0, 0, null, (int)Kind.Longship); Go(theirs, Cmd.Train, 0, 0, null, (int)Kind.Drekkar); Check(berth.Queue.Count == 1 && (theirs.Queue == null || theirs.Queue.Count == 0), "Nur Wikinger bauen es"); Check(logs - w.Players[0].Stock[1] == 108 && coins - w.Players[0].Stock[3] == 52, $"für {logs - w.Players[0].Stock[1]} Holz und {coins - w.Players[0].Stock[3]} Silber statt 135 und 65");
        }

        Console.WriteLine("Seekampf");
        {
            Fresh(); var a = U(Kind.Cog, 47, 40); var b = U(Kind.Cog, 53, 40, 1); Check(Step(3000, () => a.Dead || b.Dead), "Zwei Koggen beschießen sich, bis eine sinkt"); Step(1); Check(!w.Units.Contains(a) || !w.Units.Contains(b), "und verschwindet");
            Fresh(); var fire = U(Kind.FireShip, 45, 40); var prey = Enumerable.Range(0, 3).Select(i => U(Kind.Cog, 54 + i % 2, 38 + i * 2, 1)).ToArray(); var mine = U(Kind.Cog, 54, 45); foreach (var p in prey) p.Hp = p.MaxHp; Go(fire, Cmd.Attack, 0, 0, prey[1]); Step(900, () => fire.Dead); Check(fire.Dead && prey[1].Hp < prey[1].MaxHp / 2 && prey[0].Hp < prey[0].MaxHp, $"Ein Brander fährt hin, geht in Flammen auf und trifft auch die Nachbarn ({prey[0].Hp}, {prey[1].Hp}, {prey[2].Hp} von {prey[0].MaxHp})");
            Fresh(Faction.Byzantiner); var dromon = U(Kind.Dromon, 47, 40); prey = new[] { U(Kind.Cog, 52, 40, 1), U(Kind.Ferry, 53, 41, 1) }; int hp = 0; Check(Step(2500, () => { hp = Math.Max(hp, prey.Count(p => p.Hp < p.MaxHp)); return prey.All(p => p.Dead); }), "Die Dromone verbrennt eine Kogge und den Kahn daneben"); Check(!dromon.Dead && hp == 2, $"und lebt noch ({dromon.Hp} von {dromon.MaxHp})");
            Fresh(); w.Players[0].Techs[(int)Tech.Powder] = true; var gun = U(Kind.ThunderCog, 52, 40); var tower = B(Kind.Hut, 68, 40, 1); Go(gun, Cmd.Attack, 0, 0, tower); Check(Step(6000, () => tower.Dead), "Die Donnerkogge zerschießt ein Haus im Hinterland"); Check(gun.X >> 10 < R, "vom Wasser aus");
            Fresh(); var ship = U(Kind.Cog, 44, 40, 1); var men = Men(Kind.Swordsman, 4, 35, 39); Step(300); Check(ship.Hp == ship.MaxHp && men.All(m => !m.Moving), "Schwertkämpfer laufen keinem Schiff hinterher"); foreach (var m in men) m.Dead = true; var bows = Men(Kind.Archer, 6, 34, 39); Check(Step(900, () => ship.Hp < ship.MaxHp), "Bogenschützen beschießen es vom Ufer aus"); Go(U(Kind.Swordsman, 36, 44), Cmd.Attack, 0, 0, ship); Check(w.Units.Last().Order != Grenzmark.Sim.Order.Attack, "Angriffsbefehl auf ein Schiff nimmt kein Nahkämpfer an");
            Fresh(); var keep = B(Kind.Tower, 37, 40); keep.HasRally = false; ship = U(Kind.Cog, 43, 40, 1); Step(600); int hurt = ship.MaxHp - ship.Hp; Check(hurt > 0 || ship.Dead, $"Türme treffen Schiffe hart ({hurt} Schaden in 30 s)");
            // Marksteine und Sieg
            Fresh(); w.AddNode(Kind.Marker, L, 50); var watch = U(Kind.Cog, 43, 50); Step(900); var stone = w.Markers.Last(); Check(stone.Owner < 0 || stone.Owner == GameSetup.MaxPlayers || stone.Owner != 0, "Ein Schiff erobert keinen Markstein"); foreach (var u in w.Units) if (u.Owner == 1) u.Dead = true; foreach (var h in w.Buildings.ToArray()) if (h.Owner == 1) w.Execute(new Command { Type = Cmd.Delete, Player = 1, Ids = new[] { h.Id } }); U(Kind.FishingBoat, 50, 70, 1); U(Kind.Ferry, 52, 70, 1); Step(60); Check(w.Players[1].Defeated && w.Over, "Fischerkähne und leere Lastkähne halten niemanden im Spiel"); Check(stray == 0, "Kein Schiff an Land, niemand im Wasser");
        }

        Console.WriteLine("Seegang");
        {
            // Zwei gleiche Welten, zwei Minuten lang wilde Befehle an alle: nichts strandet, nichts läuft auseinander
            var twins = new World[2]; for (int i = 0; i < 2; i++) { Fresh(Faction.Normannen, Faction.Byzantiner); twins[i] = w; w.Players[0].Techs[(int)Tech.Powder] = w.Players[1].Techs[(int)Tech.Powder] = true; for (int p = 0; p < 2; p++) { int hx = p == 0 ? L : R - 3; B(Kind.Harbor, hx, 30, p); B(Kind.Harbor, hx, 60, p); int sx = p == 0 ? 45 : 54; foreach (var (k, m) in new[] { (Kind.FishingBoat, 4), (Kind.Ferry, 4), (Kind.Cog, 5), (Kind.FireShip, 2), (Kind.ThunderCog, 2), (p == 0 ? Kind.Longship : Kind.Dromon, 3) }) for (int j = 0; j < m; j++) U(k, sx - j % 2 * 2 * (p == 0 ? 1 : -1), 10 + 4 * (int)(k - Kind.FishingBoat) + j * 2, p); Men(Kind.Archer, 8, p == 0 ? 30 : 64, 40, p); Men(Kind.Rider, 6, p == 0 ? 30 : 64, 50, p); } for (int j = 0; j < 8; j++) w.AddNode(j % 2 == 0 ? Kind.Shoal : Kind.ShoreFish, j % 2 == 0 ? 50 : L + 1, 12 + j * 9); w.Step(null); }
            var dice = new Random(12); bool same = true; int orders = 0; stray = 0;
            for (int t = 0; t < 4800 && same; t++)
            {
                var list = new List<Command>();
                if (t % 9 == 0)
                {
                    w = twins[0]; int p = dice.Next(2); var own = w.Units.Where(u => u.Owner == p && !u.Dead).Select(u => u.Id).Concat(w.Buildings.Where(x => x.Owner == p && x.Kind == Kind.Harbor).Select(x => x.Id)).ToArray(); var all = w.Units.Concat(w.Buildings).Concat(w.Nodes).Where(e => !e.Dead).ToArray();
                    if (own.Length > 0) { var c = new[] { Cmd.Move, Cmd.Move, Cmd.AttackMove, Cmd.Attack, Cmd.Gather, Cmd.Build, Cmd.Assist, Cmd.Board, Cmd.Board, Cmd.Unload, Cmd.Stop, Cmd.Train, Cmd.Rally }[dice.Next(13)]; bool build = c == Cmd.Build; list.Add(new Command { Type = c, Player = (byte)p, Ids = Enumerable.Range(0, 1 + dice.Next(9)).Select(_ => own[dice.Next(own.Length)]).ToArray(), X = build ? dice.Next(w.Size) : dice.Next(w.Size * F), Y = build ? dice.Next(w.Size) : dice.Next(w.Size * F), Target = all[dice.Next(all.Length)].Id, Arg = (byte)(build ? (dice.Next(2) == 0 ? (int)Kind.Weir : (int)Kind.Harbor) : c == Cmd.Train ? (int)Kind.FishingBoat + dice.Next(7) : dice.Next(3)) }); orders++; }
                }
                foreach (var x in twins) { w = x; w.Step(list); Watch(); w.Events.Clear(); } if (t % 50 == 0 && twins[0].Checksum() != twins[1].Checksum()) same = false;
            }
            Check(same, $"{orders} zufällige Befehle, beide Welten bleiben gleich"); Check(stray == 0, $"Kein Schiff an Land, niemand im Wasser ({stray})");
        }
    }
    static bool IsBuildingSafe(this Entity e) => e != null && e.IsBuilding;
}
