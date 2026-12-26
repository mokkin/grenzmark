using System;
using System.Collections.Generic;
using System.Linq;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Kleine gestellte Szenen für die Sonderregeln.</summary>
    static void RuleTests()
    {
        Console.WriteLine("Regeln");
        World New(Faction f)
        {
            var s = new GameSetup { Seed = 3, Map = MapType.Heide };
            for (int i = 0; i < 2; i++) s.Slots[i] = new Slot { Type = SlotType.Human, Name = "S" + i, Faction = i == 0 ? f : Faction.Boehmen, Team = (byte)i };
            var w = new World(s); foreach (var p in w.Players) { p.Era = 3; for (int i = 0; i < 4; i++) p.Stock[i] = 9000; }
            return w;
        }
        void Run(World w, int n) { for (int i = 0; i < n; i++) { w.Step(null); w.Events.Clear(); } }
        Entity Building(World w, Kind k)
        {
            var hall = w.Buildings.Find(b => b.Owner == 0 && b.Kind == Kind.Hall); var ids = w.Units.FindAll(u => u.Owner == 0 && u.Kind == Kind.Settler).ConvertAll(u => u.Id).ToArray();
            for (int r = 4; r < 12; r++) for (int d = -r; d <= r; d++)
                    if (w.CanPlace(0, k, hall.TX + r, hall.TY + d)) { w.Execute(new Command { Type = Cmd.Build, Player = 0, Ids = ids, Arg = (byte)k, X = hall.TX + r, Y = hall.TY + d }); Run(w, 900); return w.Buildings.Find(b => b.Kind == k && b.Owner == 0); }
            return null;
        }
        Entity Train(World w, Entity b, Kind k) { w.Execute(new Command { Type = Cmd.Train, Player = 0, Ids = new[] { b.Id }, Arg = (byte)k }); Run(w, 760); return w.Units.Find(u => u.Owner == 0 && u.Kind == k); }

        var special = new[] { (Faction.Boehmen, Kind.Barracks, Kind.Thresher), (Faction.Sachsen, Kind.Barracks, Kind.Hammerer), (Faction.Mongolen, Kind.Stable, Kind.HorseArcher), (Faction.Normannen, Kind.Range, Kind.Harpooner), (Faction.Byzantiner, Kind.Stable, Kind.Cataphract), (Faction.Schotten, Kind.Range, Kind.Stalker), (Faction.Franken, Kind.Barracks, Kind.Axeman), (Faction.Wikinger, Kind.Barracks, Kind.Berserker), (Faction.Osmanen, Kind.Range, Kind.Janissary) };
        for (int i = 0; i < special.Length; i++)
        {
            var (f, bk, uk) = special[i]; var w = New(f); var b = Building(w, bk);
            Entity own = Train(w, b, uk), other = null;
            foreach (var k in b.Def.Trains) if (Defs.Get(k).Only >= 0 && k != uk) other ??= Train(w, b, k);
            Check(b.Built && own != null && other == null, $"{Defs.FactionNames[(int)f]}: nur {Defs.Get(uk).Name} ausbildbar");
        }
        {
            var w = New(Faction.Byzantiner); var m = Building(w, Kind.Market); int wood = w.Players[0].Stock[1], silver = w.Players[0].Stock[3];
            w.Execute(new Command { Type = Cmd.Trade, Player = 0, Ids = new[] { m.Id }, Arg = 1 * 4 + 3 });
            Check(w.Players[0].Stock[1] == wood - 100 && w.Players[0].Stock[3] == silver + 85, "Handelsplatz tauscht zum richtigen Kurs");
            foreach (byte bad in new byte[] { 1, 5, 15, 250 }) w.Execute(new Command { Type = Cmd.Trade, Player = 0, Ids = new[] { m.Id }, Arg = bad });
            Check(w.Players[0].Stock[1] == wood - 100, "ungültige Tauschbefehle werden ignoriert");
            var h = Train(w, Building(w, Kind.Abbey), Kind.Healer);
            var s = w.Units.Find(u => u.Owner == 0 && u.Kind == Kind.Settler); s.Hp = 5;
            w.Execute(new Command { Type = Cmd.Assist, Player = 0, Ids = new[] { h.Id }, Target = s.Id }); Run(w, 900);
            Check(s.Hp == s.MaxHp, "Heilkundige heilt auf Befehl");
            var ws = Building(w, Kind.Workshop); var ram = Train(w, ws, Kind.Ram); var foe = w.Buildings.Find(b => b.Owner == 1 && b.Kind == Kind.Hall); int before = foe.Hp;
            ram.X = ram.PX = foe.X; ram.Y = ram.PY = (foe.TY + foe.Size) * 1024 + 512; w.Execute(new Command { Type = Cmd.Attack, Player = 0, Ids = new[] { ram.Id }, Target = foe.Id }); foreach (var u in w.Units) if (u.Owner == 1 && u.Kind == Kind.Settler) u.Dead = true; Run(w, 600);     // Siedler würden ihn zerlegen
            Check(foe.Hp < before - 400 && !ram.Dead, $"Rammbock beschädigt Gebäude ({before} → {foe.Hp}) und übersteht Pfeile");
        }
        {
            // Entschiedene Partie: Der Sieger spielt weiter, der Besiegte sieht zu; auf allen Rechnern gleich
            World Duel() { var s = new GameSetup { Seed = 5, Map = MapType.Heide, PointLimit = 0 }; s.Slots[0] = new Slot { Type = SlotType.Human, Name = "S0" }; s.Slots[1] = new Slot { Type = SlotType.Ai, Name = "S1", Team = 1 }; return new World(s); }
            var a = Duel(); var b = Duel(); foreach (var w in new[] { a, b }) { Run(w, 1200); w.Step(new List<Command> { new Command { Type = Cmd.Resign, Player = 0 } }); Run(w, 40); }
            bool over = a.Over && a.WinnerTeam == 1 && a.Players[0].Defeated; int men = a.Units.Count(u => u.Owner == 1), houses = a.Buildings.Count(x => x.Owner == 1), walked = 0; foreach (var w in new[] { a, b }) for (int i = 0; i < 4800; i++) { w.Step(null); w.Events.Clear(); if (w == a) foreach (var u in w.Units) if (u.Moving) walked++; }
            Check(over && a.WinnerTeam == 1 && a.Units.Count(u => u.Owner == 1) > men && a.Buildings.Count(x => x.Owner == 1) > houses && walked > 9000, $"nach der Niederlage geht es weiter: Leute {men} → {a.Units.Count(u => u.Owner == 1)}, Bauwerke {houses} → {a.Buildings.Count(x => x.Owner == 1)}"); Check(a.Checksum() == b.Checksum(), "auch danach rechnen alle gleich");
            var p = New(Faction.Boehmen); p.TeamPoints[1] = p.Setup.PointLimit; Run(p, 40); over = p.Over && p.WinnerTeam == 1 && !p.Players[0].Defeated; var man = p.Units.Find(u => u.Owner == 0 && u.Kind == Kind.Settler); int from = man.X; p.Execute(new Command { Type = Cmd.Move, Player = 0, Ids = new[] { man.Id }, X = man.X + 5000, Y = man.Y }); p.TeamPoints[0] = 5000; Run(p, 200); bool moves = Math.Abs(man.X - from) > 2000;
            p.Step(new List<Command> { new Command { Type = Cmd.Resign, Player = 1 } }); Run(p, 40); Check(over && moves && p.WinnerTeam == 1 && p.Players[1].Defeated, "nach einem Sieg nach Punkten kann jeder weiterspielen, das Ergebnis bleibt");
        }
        {
            // Bauplatz mitten in einer Gruppe: Alle gehen hinaus, niemand springt, und jeder macht danach weiter
            var w = New(Faction.Boehmen); var hall = w.Buildings.Find(b => b.Owner == 0 && b.Kind == Kind.Hall); int s = Defs.Get(Kind.Barracks).Size, tx = 0, ty = 0;
            for (int r = 4; r < 14 && tx == 0; r++) for (int d = -r; d <= r && tx == 0; d++) { bool ok = true; for (int y = -2; y <= s + 1; y++) for (int x = -2; x <= s + 1; x++) if (!w.InMap(hall.TX + r + x, hall.TY + d + y) || w.Occ[(hall.TY + d + y) * w.Size + hall.TX + r + x] != 0) ok = false; if (ok) { tx = hall.TX + r; ty = hall.TY + d; } }
            var crowd = new List<Entity>(); for (int i = 0; i < 9; i++) crowd.Add(w.AddUnit(i % 3 == 0 ? Kind.Spearman : i % 3 == 1 ? Kind.Settler : Kind.Lancer, 0, tx * 1024 + 300 + i % 3 * (s * 1024 - 600) / 2, ty * 1024 + 300 + i / 3 * (s * 1024 - 600) / 2)); w.Step(null);
            var walker = crowd[4]; w.Execute(new Command { Type = Cmd.Move, Player = 0, Ids = new[] { walker.Id }, X = (hall.TX - 3) * 1024 + 512, Y = (hall.TY - 3) * 1024 + 512 }); w.AddBuilding(Kind.Barracks, 0, tx, ty, false); int jump = 0, last = 0;
            for (int i = 0; i < 400; i++) { Run(w, 1); foreach (var u in crowd) { jump = Math.Max(jump, Math.Max(Math.Abs(u.X - u.PX), Math.Abs(u.Y - u.PY))); if (!w.Paths.Passable(u.X >> 10, u.Y >> 10, 0)) last = i + 1; } }
            Check(jump < 220 && last > 0 && last < 80, $"Vom Bauplatz gehen alle zu Fuß hinunter (nach {last / 20f:0.0} s frei, größter Schritt {jump / 1024f:0.00} Felder)"); Check(Math.Abs(walker.X / 1024 - hall.TX + 3) + Math.Abs(walker.Y / 1024 - hall.TY + 3) < 4, "und wer unterwegs war, geht danach weiter");
        }
        {
            // Tiere
            var w = New(Faction.Boehmen); var ids = w.Units.FindAll(u => u.Owner == 0 && u.Kind == Kind.Settler).ConvertAll(u => u.Id).ToArray(); var p = w.Players[0];
            foreach (var k in new[] { Kind.Sheep, Kind.Deer, Kind.Boar }) Check(w.Animals.Exists(a => a.Kind == k), Defs.Get(k).Name + " auf der Karte: " + w.Animals.FindAll(a => a.Kind == k).Count);
            Entity Near(Kind k) { Entity b = null; int bd = int.MaxValue; foreach (var a in w.Animals) if (a.Kind == k) { int d = Math.Abs(a.X - p.StartX * 1024) + Math.Abs(a.Y - p.StartY * 1024); if (d < bd) { bd = d; b = a; } } return b; }
            void Hunt(Entity a, int n) => w.Execute(new Command { Type = Cmd.Gather, Player = 0, Ids = ids[..n], Target = a.Id });
            var sheep = Near(Kind.Sheep); int food = p.Stock[0]; Hunt(sheep, 2); Run(w, 900); Check(sheep.Hp == 0 && p.Stock[0] > food, $"Schaf liefert Nahrung (+{p.Stock[0] - food})");
            var deer = Near(Kind.Deer); int dx = deer.X, dy = deer.Y; Hunt(deer, 3); Run(w, 40); int sprint = 0; for (int i = 0; i < 1500 && deer.Hp > 0; i++) { Run(w, 1); sprint = Math.Max(sprint, Math.Abs(deer.X - dx) + Math.Abs(deer.Y - dy)); } Check(deer.Hp == 0 && sprint > 3000, $"Rotwild flieht und wird erlegt (Flucht {sprint / 1024f:0.0} Felder)");
            var boar = Near(Kind.Boar); foreach (int id in ids) w.Get(id).Hp = 40; Hunt(boar, 4); int low = 40; for (int i = 0; i < 2500 && boar.Hp > 0; i++) { Run(w, 1); foreach (int id in ids) { var u = w.Get(id); low = Math.Min(low, u == null ? 0 : u.Hp); } } Check(boar.Hp == 0 && low < 40, $"Wildschwein wehrt sich und wird erlegt (Siedler bis auf {low} Leben)");
        }
        {
            // Neue Waffen und Forschung
            var w = New(Faction.Boehmen); var p = w.Players[0]; Entity foe = w.Units.Find(u => u.Owner == 1);
            void Learn(Entity b, Tech t) { w.Execute(new Command { Type = Cmd.Research, Player = 0, Ids = new[] { b.Id }, Arg = (byte)t }); Run(w, 1650); }
            var ws = Building(w, Kind.Workshop); Check(Train(w, ws, Kind.Cannon) == null, "Donnerrohr erst nach Schießpulver"); Learn(ws, Tech.Powder); w.Execute(new Command { Type = Cmd.Train, Player = 0, Ids = new[] { ws.Id }, Arg = (byte)Kind.Cannon }); Run(w, 900); var gun = w.Units.Find(u => u.Kind == Kind.Cannon); Check(gun != null, "Donnerrohr nach Schießpulver");
            var hall = w.Buildings.Find(b => b.Owner == 1 && b.Kind == Kind.Hall); int hp = hall.Hp; gun.X = gun.PX = hall.X; gun.Y = gun.PY = hall.Y + (hall.Y > w.Size * 512 ? -9 : 9) * 1024; w.Execute(new Command { Type = Cmd.Attack, Player = 0, Ids = new[] { gun.Id }, Target = hall.Id }); Run(w, 320); Check(hall.Hp < hp - 300, $"Donnerrohr bricht Gebäude ({hp} → {hall.Hp})");
            int max = gun.MaxHp; Learn(ws, Tech.Frames); Check(w.Get(gun.Id) == null || gun.MaxHp > max, "Verstärkte Rahmen wirken auf vorhandenes Gerät");
            Building(w, Kind.Hut); var st = Building(w, Kind.Stable); var ln = Train(w, st, Kind.Lancer); int sp = w.SpeedOf(ln); Learn(st, Tech.Horseshoes); Check(w.SpeedOf(ln) > sp, $"Hufbeschlag macht Panzerreiter schneller ({sp} → {w.SpeedOf(ln)})");
            var f = Building(w, Kind.Fortress); if (!f.Built) Run(w, 2400); Check(f.Built && Train(w, f, Kind.Thresher) != null, "Feste gebaut und bildet Spezialtruppe aus");
        }
    }
}
