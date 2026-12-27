using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Grenzmark.Net;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Franken, Wikinger und Osmanen: Stärken, Sondertruppen und Drachenschiff. Freies Feld von 40 mal 40, von Hand geführt.</summary>
    static void FolkTests()
    {
        Console.WriteLine("Franken, Wikinger und Osmanen"); const int F = 1024; World w = null; int ox = 0, oy = 0;
        void Fresh(Faction a, Faction b = Faction.Boehmen)
        {
            var s = Setup(2, 5, MapType.Freiland); s.PointLimit = 0; for (int i = 0; i < 2; i++) { s.Slots[i].Type = SlotType.Human; s.Slots[i].Faction = i == 0 ? a : b; } w = new World(s);
            for (int i = 0; i < 2; i++) { w.Players[i].Era = 3; for (int k = 0; k < 4; k++) w.Players[i].Stock[k] = 9999; } const int n = 40; ox = oy = w.Size / 2 - n / 2;
            foreach (var l in new[] { w.Nodes, w.Markers, w.Animals }) foreach (var e in l) if (e.X >> 10 >= ox && e.X >> 10 < ox + n && e.Y >> 10 >= oy && e.Y >> 10 < oy + n) e.Dead = true; w.Markers.RemoveAll(e => e.Dead);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int t = (oy + y) * w.Size + ox + x; w.Occ[t] = 0; w.Block[t] = 0; w.Ground[t] = Ground.Grass; } Step(2);
        }
        Entity B(Kind k, int x, int y, int owner = 0) => w.AddBuilding(k, owner, ox + x, oy + y, true);
        Entity U(Kind k, int x, int y, int owner = 0) => w.AddUnit(k, owner, (ox + x) * F + 512, (oy + y) * F + 512);
        void Go(Entity e, Cmd c, int x = 0, int y = 0, int target = 0, int arg = 0) => w.Execute(new Command { Type = c, Player = (byte)e.Owner, Ids = new[] { e.Id }, X = (ox + x) * F + 512, Y = (oy + y) * F + 512, Target = target, Arg = (byte)arg });
        bool Step(int ticks, Func<bool> done = null) { for (int i = 0; i < ticks; i++) { w.Step(null); w.Events.Clear(); if (done != null && done()) return true; } return done == null; }
        void Learn(params Tech[] l) { foreach (var t in l) w.Players[0].Techs[(int)t] = true; }
        // Schaden eines einzelnen Treffers gegen ein stillhaltendes Ziel
        int Blow(Kind k, Kind on, int gap, params Tech[] l) { Learn(l); var a = U(k, 10, 10); var t = U(on, 10 + gap, 10, 1); t.MaxHp = t.Hp = 9999; t.Def = Defs.Get(on); Go(a, Cmd.Attack, target: t.Id); Step(400, () => t.Hp < 9999); int d = 9999 - t.Hp; a.Dead = t.Dead = true; Step(2); foreach (var x in l) w.Players[0].Techs[(int)x] = false; return d; }

        Check(Defs.FactionNames.Length == 9 && Defs.FactionInfo.Length == 9 && Defs.WonderNames.Length == 9 && Enum.GetValues(typeof(Faction)).Length == 9, "neun Völker, jedes mit Namen, Beschreibung und Wunder");
        for (int f = 0; f < 9; f++) { var own = Defs.All.Where(d => d.Only == f).ToArray(); bool told = own.All(d => Defs.FactionInfo[f].Contains(d.Name)); Check(own.Count(d => !d.IsShip) == 1 && told && own.All(d => Defs.All.Any(b => b.Trains.Contains(d.Kind))), $"{Defs.FactionNames[f]}: {string.Join(", ", own.Select(d => d.Name))}"); }
        {
            var g = new SaveGame { Setup = Setup(3, 4, MapType.Heide) }; g.Setup.Slots[0].Faction = Faction.Franken; g.Setup.Slots[1].Faction = Faction.Wikinger; g.Setup.Slots[2].Faction = Faction.Osmanen; var m = new MemoryStream(); g.Write(m); m.Position = 0; var back = SaveGame.Read(m); Check(back.Setup.Slots[2].Faction == Faction.Osmanen && back.Setup.Slots[0].Faction == Faction.Franken, "Spielstände merken sich die neuen Völker");
            var b = m.ToArray(); bool refused = false; g.Setup.Slots[2].Faction = (Faction)9; m = new MemoryStream(); g.Write(m); m.Position = 0; try { SaveGame.Read(m); } catch (InvalidDataException) { refused = true; } Check(refused, "ein zehntes gibt es nicht");
            refused = false; g.Setup.Slots[2].Faction = GameSetup.Lot; m = new MemoryStream(); g.Write(m); m.Position = 0; try { SaveGame.Read(m); } catch (InvalidDataException) { refused = true; } Check(refused, "und keiner beginnt, bevor das Los gefallen ist");
        }

        Console.WriteLine("Auslosung");
        {
            bool fair = true, kept = true; var drawn = new int[9]; const int rounds = 2000;
            for (int i = 0; i < rounds; i++)
            {
                // Zwei haben gewählt, sechs lassen losen; in jeder zweiten Runde bleiben zwei Plätze leer
                var g = Setup(8, 1, MapType.Heide); for (int p = 0; p < 8; p++) g.Slots[p].Faction = GameSetup.Lot; g.Slots[0].Faction = Faction.Wikinger; g.Slots[5].Faction = Faction.Sachsen; if (i % 2 == 0) { g.Slots[6].Type = SlotType.Closed; g.Slots[7].Type = SlotType.Closed; }
                bool open = !g.Settled; g.DrawLots(new Random(i)); var l = g.Slots.Where(s => s.Type >= SlotType.Human).Select(s => (int)s.Faction).ToArray();
                fair &= open && g.Settled && l.All(f => f < 9) && l.Distinct().Count() == l.Length; kept &= g.Slots[0].Faction == Faction.Wikinger && g.Slots[5].Faction == Faction.Sachsen; drawn[(int)g.Slots[1].Faction]++;
            }
            Check(fair, "das Los gibt jedem ein anderes Volk"); Check(kept, "und lässt jedem das, was er gewählt hat");
            Check(drawn[(int)Faction.Wikinger] == 0 && drawn[(int)Faction.Sachsen] == 0 && drawn.Where((n, f) => f != (int)Faction.Wikinger && f != (int)Faction.Sachsen).All(n => Math.Abs(n - rounds / 7) < rounds / 7 / 4), "alle übrigen kommen gleich oft dran");
            var same = Setup(8, 1, MapType.Heide); foreach (var s in same.Slots) s.Faction = Faction.Franken; same.Slots[7].Faction = GameSetup.Lot; same.DrawLots(new Random(3)); Check(same.Settled && same.Slots[7].Faction != Faction.Franken && same.Slots.Take(7).All(s => s.Faction == Faction.Franken), "wer dasselbe Volk wählt wie andere, darf es behalten");
            // Computergegner heißen nach Herrschern ihres Volkes; bei fünf gleichen gehen die Namen aus
            bool fits = Defs.Rulers.Length == 9 && Defs.Rulers.All(l => l.Length == 4) && Defs.Rulers.SelectMany(l => l).All(n => n.Length <= 20 && Protocol.Clean(n, 20) == n) && Defs.Rulers.SelectMany(l => l).Distinct().Count() == 36, crowned = true;
            for (int i = 0; i < 200; i++) { var g = Setup(8, 1, MapType.Heide); for (int p = 0; p < 8; p++) { g.Slots[p].Name = "Computer " + (p + 1); g.Slots[p].Faction = p < 5 ? Faction.Franken : GameSetup.Lot; } g.Slots[0].Type = SlotType.Human; g.Slots[0].Name = "Kaiser Karl"; g.Slots[7].Name = "Tante Emma"; g.DrawLots(new Random(i)); g.Crown(new Random(i)); var own = g.Slots.Skip(1).Take(6).Where(s => !s.Name.StartsWith("Computer")).ToArray(); crowned &= g.Slots[0].Name == "Kaiser Karl" && g.Slots[7].Name == "Tante Emma" && own.Length == 5 && own.All(s => Defs.Rulers[(int)s.Faction].Contains(s.Name)) && g.Slots.Select(s => s.Name).Distinct().Count() == 8; }
            Check(fits, "36 Herrscher, vier je Volk"); Check(crowned, "Computergegner heißen nach Herrschern ihres Volkes, keine zwei gleich");
        }

        Console.WriteLine("Franken");
        Fresh(Faction.Franken); Check(w.MaxHpOf(0, Defs.Get(Kind.Rider)) == 126 && w.MaxHpOf(0, Defs.Get(Kind.Lancer)) == 201 && w.MaxHpOf(0, Defs.Get(Kind.Swordsman)) == 80 && w.MaxHpOf(1, Defs.Get(Kind.Rider)) == 110, "Reiter halten 15 % mehr aus, Fußvolk nicht"); var c = w.CostOf(0, Kind.Fortress); Check(c.Wood == 187 && c.Stone == 337 && w.CostOf(1, Kind.Fortress).Stone == 450, $"eine Feste kostet {c.Wood} Holz und {c.Stone} Stein statt 250 und 450");
        int plain = Blow(Kind.Axeman, Kind.Stalker, 2), arrow = Blow(Kind.Harpooner, Kind.Stalker, 2), iron = Blow(Kind.Axeman, Kind.Lancer, 2), sharp = Blow(Kind.Axeman, Kind.Lancer, 2, Tech.Blades1, Tech.Blades2), fletched = Blow(Kind.Axeman, Kind.Lancer, 2, Tech.Arrows1, Tech.Arrows2);
        Check(plain == 8 && arrow == 5, $"die Wurfaxt fragt nicht nach Pfeilrüstung: {plain} gegen Dickichtjäger, der Wurfspieß {arrow}"); Check(iron == 4 && sharp == 9 && fletched == 4, $"gegen Panzerreiter {iron}, mit geschärften Klingen {sharp}, bessere Pfeile helfen nicht ({fletched})");
        var axe = U(Kind.Axeman, 10, 10); Learn(Tech.Arrows1, Tech.Arrows2, Tech.Windlass); Check(w.RangeOf(axe) == 3 * F && w.CooldownOf(axe) == axe.Def.Cooldown, "und machen den Wurf weder weiter noch schneller"); axe.Up = true; Check(w.RangeOf(axe) > 3 * F, "von der Mauer fliegt sie weiter"); axe.Up = false;
        {
            var foe = U(Kind.Healer, 16, 10, 1); foe.MaxHp = foe.Hp = 900; Go(axe, Cmd.Attack, target: foe.Id); Step(300, () => foe.Hp < 900); int far = w.DistTo(axe.X, axe.Y, foe); Check(foe.Hp < 900 && far > 2 * F && far <= 3 * F, $"er wirft aus {far / 1024f:0.0} Feldern Entfernung"); var tower = B(Kind.Tower, 6, 6); Go(axe, Cmd.Board, target: tower.Id); Check(Step(400, () => tower.Crew.Count == 1), "und besetzt Türme");
        }

        Console.WriteLine("Wikinger");
        Fresh(Faction.Wikinger); { var a = U(Kind.Swordsman, 4, 4); var b = U(Kind.Swordsman, 4, 6, 1); Check(w.SpeedOf(a) == b.Def.Speed * 110 / 100 && w.SpeedOf(b) == b.Def.Speed && w.SpeedOf(U(Kind.Archer, 4, 8)) == Defs.Get(Kind.Archer).Speed, "Fußtruppen ein Zehntel schneller, Schützen nicht"); c = w.CostOf(0, Kind.Cog); Check(c.Wood == 80 && c.Silver == 36 && w.CostOf(0, Kind.Ferry).Wood == 88 && w.CostOf(1, Kind.Cog).Wood == 100, "Schiffe ein Fünftel günstiger"); }
        {
            var raw = U(Kind.Berserker, 10, 10); raw.Hp = 20; Step(300); Check(raw.Hp >= 29 && raw.Hp <= 31, $"Wunden schließen sich von selbst (20 → {raw.Hp} in 15 s)"); var soft = U(Kind.Swordsman, 12, 10); soft.Hp = 20; Step(200); Check(soft.Hp == 20, "bei anderen nicht"); raw.Hp = raw.MaxHp; int calm = w.AttackOf(raw); raw.Hp = raw.MaxHp / 2 - 1; Check(calm == 10 && w.AttackOf(raw) == 15 && World.Raging(raw), $"unter halbem Leben Raserei: Angriff {calm} → {w.AttackOf(raw)}");
            var dummy = U(Kind.Healer, 11, 10, 1); dummy.MaxHp = dummy.Hp = 5000; Go(raw, Cmd.Attack, target: dummy.Id); int before = raw.Hp; Step(200); Check(raw.Order == Order.Attack && raw.Hp > before && dummy.Hp < 5000, "auch mitten im Kampf"); var tower = B(Kind.Tower, 20, 20); var guest = U(Kind.Berserker, 19, 18); Go(guest, Cmd.Board, target: tower.Id); Step(200, () => tower.Crew.Count == 1); guest.Hp = 20; Step(60); Check(guest.Hp > 21, "und hinter Mauern");
        }
        {
            // Einer gegen einen, gleiches Material: der Berserker gewinnt knapp gegen den Schildkämpfer, der teurere Hammerträger hält stand
            int Duel(Kind x, Kind y, Faction b) { int won = 0; for (int i = 0; i < 5; i++) { Fresh(Defs.Get(x).Only >= 0 ? (Faction)Defs.Get(x).Only : Faction.Boehmen, b); var p = U(x, 10, 10 + i); var q = U(y, 13 + i % 2, 10 + i, 1); Go(p, Cmd.Attack, target: q.Id); Go(q, Cmd.Attack, target: p.Id); Step(2400, () => p.Dead || q.Dead); if (!p.Dead) won++; } return won; }
            int sword = Duel(Kind.Berserker, Kind.Swordsman, Faction.Boehmen), hammer = Duel(Kind.Berserker, Kind.Hammerer, Faction.Sachsen); Check(sword == 5, $"Berserker gegen Schildkämpfer {sword}:{5 - sword}"); Console.WriteLine($"   Info: gegen Hammerträger {hammer}:{5 - hammer}");
        }

        Console.WriteLine("Osmanen");
        Fresh(Faction.Osmanen); { w.Players[0].Era = 2; bool early = w.Players[0].Has(Tech.Powder); w.Players[0].Era = 3; Check(!early && w.Players[0].Has(Tech.Powder) && !w.Players[1].Has(Tech.Powder) && !w.TechAvailable(0, Tech.Powder) && w.TechAvailable(1, Tech.Powder), "Schießpulver kennen sie ab der Epoche Reich ohne Forschung"); c = w.CostOf(0, Kind.Cannon); Check(c.Wood == 104 && c.Silver == 176 && w.CostOf(0, Kind.ThunderCog).Silver == 168 && w.CostOf(0, Kind.Catapult).Wood == 150, "Donnerrohr und Donnerkogge ein Fünftel günstiger"); }
        {
            foreach (int p in new[] { 0, 1 }) { B(Kind.Hut, 2 + 4 * p, 2, p); B(Kind.Hut, 2 + 4 * p, 5, p); } var ours = B(Kind.Workshop, 10, 10); var theirs = B(Kind.Workshop, 20, 10, 1); Learn(); w.Players[1].Techs[(int)Tech.Powder] = true; w.Players[0].Mood = w.Players[1].Mood = 50; Go(ours, Cmd.Train, arg: (int)Kind.Cannon); Go(theirs, Cmd.Train, arg: (int)Kind.Cannon); int from = w.Tick, mine = 0, other = 0; Step(1400, () => { if (mine == 0 && w.Units.Any(u => u.Owner == 0 && u.Kind == Kind.Cannon)) mine = w.Tick - from; if (other == 0 && w.Units.Any(u => u.Owner == 1 && u.Kind == Kind.Cannon)) other = w.Tick - from; return mine > 0 && other > 0; });
            Check(mine > 0 && other > 0 && Math.Abs(other * 100 / mine - 115) < 5, $"das Donnerrohr steht nach {mine / 20f:0.0} statt {other / 20f:0.0} s bereit");
        }
        Fresh(Faction.Osmanen); int ball = Blow(Kind.Janissary, Kind.Lancer, 4), bolt = Blow(Kind.Crossbow, Kind.Lancer, 4), feather = Blow(Kind.Archer, Kind.Lancer, 4); Check(ball == 23 && bolt == 9 && feather == 1, $"ein Schuss gegen Panzerreiter: Janitschar {ball}, Armbrust {bolt}, Bogen {feather}");
    }
    /// <summary>Computergegner führen Franken, Wikinger und Osmanen: Jeder stellt seine Sondertruppe auf, und zwei gleiche Partien laufen gleich.</summary>
    static void AiFolkTests(int pick)
    {
        int index = 0; const Faction F = Faction.Franken, K = Faction.Wikinger, O = Faction.Osmanen;
        foreach (var (map, level, seed, folk) in new[] { (MapType.Heide, 3, 4u, new[] { F, K, O }), (MapType.Inseln, 3, 3u, new[] { K, O, K }), (MapType.Freiland, 4, 7u, new[] { O, F, K, F }) })
        {
            if (pick >= 0 && index++ != pick) continue; Console.WriteLine($"{map}, Stufe {Skill.Names[level]}: {string.Join(", ", folk.Select(f => Defs.FactionNames[(int)f]))}");
            // Andere Partien zum Vergleich: SAAT verschiebt die Kartennummer, REGELN nimmt frühere Regeln
            int Given(string name, int usual) => int.TryParse(Environment.GetEnvironmentVariable(name), out int v) ? v : usual;
            GameSetup Alike() { var s = Setup(folk.Length, seed + (uint)Given("SAAT", 0), map, (byte)level); s.Rules = Given("REGELN", s.Rules); for (int i = 0; i < folk.Length; i++) s.Slots[i].Faction = folk[i]; return s; }
            World a = new World(Alike()), b = new World(Alike()); bool same = true; var seen = folk.Select(_ => new SortedDictionary<Kind, int>()).ToArray(); var ids = new HashSet<int>(); int stray = 0;
            while (!a.Over && a.Tick < 35 * 1200 && same)
            {
                a.Step(null); b.Step(null); a.Events.Clear(); b.Events.Clear(); if (a.Tick % 20 != 0) continue; same = a.Checksum() == b.Checksum();
                foreach (var u in a.Units) { if (u.IsShip && !u.Dead && a.Sea[(u.Y >> 10) * a.Size + (u.X >> 10)] != 0) stray++; if (u.Def.Only >= 0 && ids.Add(u.Id)) { seen[u.Owner].TryGetValue(u.Kind, out int n); seen[u.Owner][u.Kind] = n + 1; } }
            }
            Check(same, $"zwei gleiche Partien laufen über {a.Tick / 1200.0:F1} Minuten gleich"); Check(stray == 0, "kein Schiff an Land");
            for (int i = 0; i < folk.Length; i++) { var own = Defs.All.Where(d => d.Only == (int)folk[i] && (!d.IsShip || a.Setup.Maritime)).ToArray(); int Count(Def d) => seen[i].TryGetValue(d.Kind, out int n) ? n : 0; Check(own.All(d => Count(d) >= (d.IsShip ? 2 : 4)), $"{Defs.FactionNames[(int)folk[i]]}: " + string.Join(", ", own.Select(d => $"{Count(d)} × {d.Name}"))); }
        }
    }
    /// <summary>Jedes Volk gegen jedes, Computergegner derselben Stufe auf vier Karten mit vertauschten Seiten (nur zum Nachsehen: "voelkerkampf RUNDEN [nur dieses Volk]").</summary>
    static void Contest(int rounds, int only)
    {
        int n = Defs.FactionNames.Length; var jobs = new List<(int a, int b, int r)>(); for (int r = 0; r < rounds; r++) for (int a = 0; a < n; a++) for (int b = a + 1; b < n; b++) if (only < 0 || a == only || b == only) jobs.Add((a, b, r)); var won = new double[n, n]; var played = new int[n, n]; object gate = new object(); int done = 0;
        System.Threading.Tasks.Parallel.ForEach(jobs, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = int.Parse(Environment.GetEnvironmentVariable("KERNE") ?? "3") }, j =>
        {
            var maps = Environment.GetEnvironmentVariable("SEE") != null ? new[] { MapType.Inseln, MapType.Binnenmeer, MapType.Kueste } : new[] { MapType.Flusstal, MapType.Hochwald, MapType.Heide, MapType.Freiland }; var s = Setup(2, (uint)(1000 + j.r / 2 * 131 + j.a * 17 + j.b * 5), maps[(j.r / 2 + j.a + j.b) % maps.Length], 3); bool swap = j.r % 2 == 1; s.Slots[0].Faction = (Faction)(swap ? j.b : j.a); s.Slots[1].Faction = (Faction)(swap ? j.a : j.b); var w = new World(s);
            while (!w.Over && w.Tick < 20 * 60 * 50) { w.Step(null); w.Events.Clear(); } double A; if (w.Over) A = w.WinnerTeam == (swap ? 1 : 0) ? 1 : 0; else { int V(int p) => w.Units.Where(u => u.Owner == p).Sum(u => u.Def.Pop) * 3 + w.Buildings.Count(b => b.Owner == p) * 2 + w.TeamPoints[p] / 5; double x = V(swap ? 1 : 0), y = V(swap ? 0 : 1); A = x > y * 1.15 ? 1 : y > x * 1.15 ? 0 : .5; }
            lock (gate) { won[j.a, j.b] += A; won[j.b, j.a] += 1 - A; played[j.a, j.b]++; played[j.b, j.a]++; if (++done % 20 == 0) { Console.WriteLine($"{done} von {jobs.Count}"); } }
        });
        Console.WriteLine("            " + string.Join(" ", Defs.FactionNames.Select(x => x.PadRight(6)[..6]))); for (int a = 0; a < n; a++) { double sum = 0; int all = 0; for (int b = 0; b < n; b++) { sum += won[a, b]; all += played[a, b]; } Console.WriteLine(Defs.FactionNames[a].PadRight(12) + string.Join(" ", Enumerable.Range(0, n).Select(b => played[a, b] == 0 ? "     –" : $"{won[a, b],4:0.0}/{played[a, b]}")) + $"   {100 * sum / Math.Max(1, all):0} % von {all}"); }
    }
    /// <summary>
    /// Gleicher Einsatz an Rohstoffen, freies Feld, beide im Angriffsmarsch: wie viel Prozent des Einsatzes dem Sieger bleiben, für jede Paarung (nur zum Nachsehen: "messen").
    /// Zeile gegen Spalte; positiv heißt, die Zeile gewinnt.
    /// </summary>
    static void Measure(int budget)
    {
        // Andere Werte ausprobieren: WERTE="Berserker.Hp=75;Janissary.Attack=24;Janissary.Food=55"
        foreach (var part in (Environment.GetEnvironmentVariable("WERTE") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)) { var a = part.Split('.', '='); var d = Defs.Get(Enum.Parse<Kind>(a[0])); int v = int.Parse(a[2]); if (a[1] == "Food") d.Cost.Food = v; else if (a[1] == "Wood") d.Cost.Wood = v; else if (a[1] == "Silver") d.Cost.Silver = v; else typeof(Def).GetField(a[1]).SetValue(d, v); }
        var all = new[] { Kind.Spearman, Kind.Swordsman, Kind.Archer, Kind.Crossbow, Kind.Rider, Kind.Lancer, Kind.Thresher, Kind.Hammerer, Kind.Harpooner, Kind.Stalker, Kind.HorseArcher, Kind.Cataphract, Kind.Axeman, Kind.Berserker, Kind.Janissary }; int n = all.Length; var res = new int[n, n];
        int Worth(Kind k) { var c = Defs.Get(k).Cost; return c.Food + c.Wood + c.Stone + c.Silver; } Faction Of(Kind k) => Defs.Get(k).Only >= 0 ? (Faction)Defs.Get(k).Only : Faction.Boehmen;
        int Clash(Kind x, Kind y, int seed)
        {
            const int F = 1024; var s = Setup(2, (uint)seed, MapType.Freiland); s.PointLimit = 0; for (int i = 0; i < 2; i++) { s.Slots[i].Type = SlotType.Human; s.Slots[i].Faction = i == 0 ? Of(x) : Of(y); } var w = new World(s); foreach (var l in new[] { w.Nodes, w.Markers, w.Animals }) foreach (var e in l) e.Dead = true; w.Markers.Clear(); foreach (var u in w.Units) u.Dead = true; for (int t = 0; t < w.Occ.Length; t++) if (w.Get(w.Occ[t]) is Entity o && !o.IsBuilding || w.Occ[t] == 0) { w.Occ[t] = 0; w.Block[t] = 0; w.Ground[t] = Ground.Grass; } int m = w.Size / 2;
            foreach (int p in new[] { 0, 1 }) if (Environment.GetEnvironmentVariable("STUFE") is string v) foreach (var t in int.Parse(v) switch { 1 => new[] { Tech.Blades1, Tech.Armor1, Tech.Arrows1 }, _ => new[] { Tech.Blades1, Tech.Armor1, Tech.Arrows1, Tech.Blades2, Tech.Armor2, Tech.Arrows2, Tech.Windlass, Tech.Breeding, Tech.Horseshoes, Tech.Pikes } }) w.Players[p].Techs[(int)t] = true;
            Entity[] Line(Kind k, int owner) { int c = Math.Max(1, (budget + Worth(k) / 2) / Worth(k)), side = owner == 0 ? -1 : 1; return Enumerable.Range(0, c).Select(i => w.AddUnit(k, owner, (m + side * (7 + i / 8)) * F + 512, (m - 4 + i % 8) * F + 512)).ToArray(); }
            var a = Line(x, 0); var b = Line(y, 1); foreach (var (l, side) in new[] { (a, 1), (b, -1) }) w.Execute(new Command { Type = Cmd.AttackMove, Player = (byte)l[0].Owner, Ids = l.Select(e => e.Id).ToArray(), X = (m + side * 10) * F, Y = m * F }); for (int i = 0; i < 3600 && a.Any(e => !e.Dead) && b.Any(e => !e.Dead); i++) { w.Step(null); w.Events.Clear(); }
            int Left(Entity[] l) => l.Sum(e => e.Dead ? 0 : 100 * e.Hp / e.MaxHp) / l.Length; return Left(a) - Left(b);
        }
        System.Threading.Tasks.Parallel.For(0, n * n, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 3 }, i => { int x = i / n, y = i % n; if (x <= y) { int v = 0; for (int s = 0; s < 3; s++) v += Clash(all[x], all[y], 5 + s) - Clash(all[y], all[x], 5 + s); res[x, y] = v / 6; res[y, x] = -v / 6; } });
        string Short(Kind k) => Defs.Get(k).Name.PadRight(6)[..6]; Console.WriteLine("            " + string.Join(" ", all.Select(k => Short(k)))); for (int x = 0; x < n; x++) Console.WriteLine($"{Defs.Get(all[x]).Name.PadRight(12)[..12]}" + string.Join(" ", Enumerable.Range(0, n).Select(y => $"{res[x, y],6}")) + $"   Mittel {Enumerable.Range(0, n).Where(y => y != x).Average(y => res[x, y]):0}");
    }
}
