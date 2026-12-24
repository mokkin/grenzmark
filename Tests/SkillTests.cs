using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Lässt benachbarte Stufen gegeneinander antreten: jede höhere muss die niedrigere klar schlagen.</summary>
    static void SkillTests(int pick)
    {
        Console.WriteLine("Schwierigkeitsgrade: Zweikämpfe"); const int games = 6;
        for (int lo = 0; lo < Skill.Count - 1; lo++)
        {
            if (pick >= 0 && pick != lo) continue; int hi = lo + 1; bool tame = true; var log = new ConcurrentBag<(int i, bool win, bool draw, int min, string info)>();
            Parallel.For(0, games, new ParallelOptions { MaxDegreeOfParallelism = pick >= 0 ? 1 : 4 }, i =>
            {
                var s = Setup(2, (uint)(31 + i * 17), (MapType)(i % 4)); int strong = i % 2; s.Slots[strong].AiLevel = (byte)hi; s.Slots[1 - strong].AiLevel = (byte)lo; s.Slots[1].Faction = s.Slots[0].Faction = (Faction)(i % 6); var w = new World(s); int first = 0;
                while (!w.Over && w.Tick < 20 * 60 * 45) { w.Step(null); w.Events.Clear(); if (lo == 0) foreach (var m in w.Markers) if (m.Owner == 1 - strong) tame = false; if (first == 0 && w.Tick % 20 == 0) { var foe = w.Players[1 - strong]; if (w.Units.Any(u => u.Owner == strong && u.Kind != Kind.Scout && u.Kind != Kind.Settler && FMath.Dist(u.X >> 10, u.Y >> 10, foe.StartX, foe.StartY) < 14)) first = w.Tick; } }
                int Score(int p) => w.Units.Count(u => u.Owner == p) * 10 + w.Buildings.Count(b => b.Owner == p) * 5 + w.TeamPoints[w.Players[p].Team] / 4; bool win = w.Over ? w.WinnerTeam == strong : Score(strong) > Score(1 - strong) * 5 / 4; log.Add((i, win, !w.Over, w.Tick / 1200, $"{Score(strong)}:{Score(1 - strong)} vor der Siedlung ab {first / 1200} min"));
            });
            foreach (var (i, win, draw, min, info) in log.OrderBy(x => x.i)) Console.WriteLine($"  Info: Partie {i + 1} {(win ? Skill.Names[hi] : Skill.Names[lo])} {(draw ? "führt nach" : "siegt nach")} {min} min, {info}");
            if (lo == 0) Check(tame, "der friedliche Gegner beansprucht keine Marksteine");
            int wins = log.Count(x => x.win); Check(wins >= games - 1, $"{Skill.Names[hi]} schlägt {Skill.Names[lo]} in {wins} von {games} Partien");
        }
    }
}
