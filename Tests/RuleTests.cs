using System;
using System.Collections.Generic;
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
            for (int i = 0; i < 2; i++) s.Slots[i] = new Slot { Type = SlotType.Human, Name = "S" + i, Faction = i == 0 ? f : Faction.Talweber, Team = (byte)i };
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

        var special = new[] { (Faction.Talweber, Kind.Barracks, Kind.Thresher), (Faction.Eisenklamm, Kind.Barracks, Kind.Hammerer), (Faction.Steppenwacht, Kind.Stable, Kind.HorseArcher), (Faction.Nebelkueste, Kind.Range, Kind.Harpooner), (Faction.Sonnenhof, Kind.Stable, Kind.SunRider), (Faction.Waldsassen, Kind.Range, Kind.Stalker) };
        for (int i = 0; i < special.Length; i++)
        {
            var (f, bk, uk) = special[i]; var w = New(f); var b = Building(w, bk);
            Entity own = Train(w, b, uk), other = null;
            foreach (var k in b.Def.Trains) if (Defs.Get(k).Only >= 0 && k != uk) other ??= Train(w, b, k);
            Check(b.Built && own != null && other == null, $"{Defs.FactionNames[(int)f]}: nur {Defs.Get(uk).Name} ausbildbar");
        }
        {
            var w = New(Faction.Sonnenhof); var m = Building(w, Kind.Market); int wood = w.Players[0].Stock[1], silver = w.Players[0].Stock[3];
            w.Execute(new Command { Type = Cmd.Trade, Player = 0, Ids = new[] { m.Id }, Arg = 1 * 4 + 3 });
            Check(w.Players[0].Stock[1] == wood - 100 && w.Players[0].Stock[3] == silver + 85, "Handelsplatz tauscht zum richtigen Kurs");
            foreach (byte bad in new byte[] { 1, 5, 15, 250 }) w.Execute(new Command { Type = Cmd.Trade, Player = 0, Ids = new[] { m.Id }, Arg = bad });
            Check(w.Players[0].Stock[1] == wood - 100, "ungültige Tauschbefehle werden ignoriert");
            var hall = w.Buildings.Find(b => b.Owner == 0 && b.Kind == Kind.Hall); var h = Train(w, hall, Kind.Healer);
            var s = w.Units.Find(u => u.Owner == 0 && u.Kind == Kind.Settler); s.Hp = 5;
            w.Execute(new Command { Type = Cmd.Assist, Player = 0, Ids = new[] { h.Id }, Target = s.Id }); Run(w, 900);
            Check(s.Hp == s.MaxHp, "Heilkundige heilt auf Befehl");
            var ws = Building(w, Kind.Workshop); var ram = Train(w, ws, Kind.Ram); var foe = w.Buildings.Find(b => b.Owner == 1 && b.Kind == Kind.Hall); int before = foe.Hp;
            ram.X = ram.PX = foe.X; ram.Y = ram.PY = (foe.TY + foe.Size) * 1024 + 512; w.Execute(new Command { Type = Cmd.Attack, Player = 0, Ids = new[] { ram.Id }, Target = foe.Id }); Run(w, 600);
            Check(foe.Hp < before - 400 && !ram.Dead, $"Rammbock beschädigt Gebäude ({before} → {foe.Hp}) und übersteht Pfeile");
        }
    }
}
