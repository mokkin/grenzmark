using System;
using System.Linq;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Computergegner auf Seekarten: Häfen, Fischer, Flotten und Landungen, je Stufe; nichts strandet, nichts bleibt liegen.</summary>
    static void AiSeaTests(int pick)
    {
        int index = 0;
        foreach (var (map, level, seed) in new[] { (MapType.Inseln, 3, 2u), (MapType.Inseln, 4, 6u), (MapType.Inseln, 2, 4u), (MapType.Inseln, 1, 9u), (MapType.Inseln, 0, 5u), (MapType.Binnenmeer, 3, 3u), (MapType.Kueste, 2, 8u), (MapType.Kueste, 4, 1u) })
        {
            if (pick >= 0 && index++ != pick) continue; var w = new World(Setup(level == 0 ? 2 : 3, seed, map, (byte)level)); int players = w.Players.Count(p => p.Active); Console.WriteLine($"{map}, {players} Gegner der Stufe {Skill.Names[level]}, Saat {seed}");
            var seen = new System.Collections.Generic.SortedSet<Kind>(); int stray = 0, first = 0, boats = 0, landed = 0, sunk = 0, warships = 0, longest = 0, rows = 0; var home = w.Players.Select(p => p.Active ? w.IsleAt(p.StartX, p.StartY) : 0).ToArray(); var idle = new System.Collections.Generic.Dictionary<int, int>();
            while (!w.Over && w.Tick < 25 * 1200)
            {
                w.Step(null); foreach (var e in w.Events) if (e.Type == Ev.Sink) sunk++; w.Events.Clear(); if (w.Tick % 10 != 0) continue; int fish = 0, war = 0, abroad = 0;
                foreach (var u in w.Units)
                {
                    if (u.Dead) continue; int t = (u.Y >> 10) * w.Size + (u.X >> 10); if (u.IsShip) { seen.Add(u.Kind); if (w.Sea[t] != 0) stray++; if (u.Kind == Kind.FishingBoat) fish++; else if (u.Def.Attack > 0) war++; } else if (w.Ground[t] == Ground.Water && !w.Get(w.Occ[t]).IsBuildingSafe()) stray++; else if (map != MapType.Kueste && u.IsMilitary && w.IsleOf(u) != home[u.Owner]) abroad++;
                    if (u.Kind == Kind.FishingBoat) { idle.TryGetValue(u.Id, out int n); idle[u.Id] = u.Order == Order.Idle && w.Buildings.Any(b => b.Owner == u.Owner && b.Kind == Kind.Harbor && b.Built) ? n + 1 : 0; if (idle[u.Id] > longest) longest = idle[u.Id]; }
                }
                boats = Math.Max(boats, fish); warships = Math.Max(warships, war); landed = Math.Max(landed, abroad); if (first == 0 && w.Buildings.Any(b => b.Kind == Kind.Harbor && b.Built)) first = w.Tick; if (w.Tick % 1200 == 0 && Environment.GetEnvironmentVariable("LAUT") != null) foreach (var p in w.Players) if (p.Active) Console.WriteLine($"   {w.Tick / 1200} min {p.Name} {w.Report(p.Id)}");
            }
            rows = w.Buildings.Count(b => b.Kind == Kind.Harbor); Console.WriteLine($"   Schiffe: {string.Join(", ", seen)}; {sunk} gesunken, {rows} Häfen am Ende, {(w.Over ? $"Sieger Team {w.WinnerTeam} nach {w.Tick / 1200.0:F1} min" : "noch offen")}");
            Check(first > 0 && first < (level < 2 ? 9 : 7) * 1200, $"erster Hafen nach {first / 1200.0:F1} min"); Check(boats >= players * (level < 2 ? 2 : 3), $"bis zu {boats} Fischerkähne zugleich"); Check(longest < 60, $"kein Kahn mit Heimathafen liegt lange müßig ({longest / 2} s)"); Check(stray == 0, "kein Schiff an Land, niemand im Wasser");
            if (level > 1) Check(warships >= 3, $"bis zu {warships} Kriegsschiffe zugleich"); if (map != MapType.Kueste && level > 0) Check(landed >= (level < 3 || map == MapType.Binnenmeer ? 4 : 10), $"bis zu {landed} Krieger auf fremden Inseln"); if (level == 0) Check(landed == 0, "Friedliche bleiben zu Hause");
        }
    }
}
