using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Ein Zweikampf zweier Stufen; i bestimmt Karte, Volk und Seite.</summary>
    static (bool win, bool draw, int min, bool tame, string info) Duel(int lo, int hi, int i, Action<World, int> watch = null)
    {
        var s = Setup(2, (uint)(31 + i * 17), (MapType)(i % 4)); int strong = i % 2; s.Slots[strong].AiLevel = (byte)hi; s.Slots[1 - strong].AiLevel = (byte)lo; s.Slots[1].Faction = s.Slots[0].Faction = (Faction)(i % 6); var w = new World(s); int first = 0; bool tame = true;
        while (!w.Over && w.Tick < 20 * 60 * 45)
        {
            w.Step(null); w.Events.Clear(); watch?.Invoke(w, strong); if (lo == 0) foreach (var m in w.Markers) if (m.Owner == 1 - strong) tame = false;
            if (first == 0 && w.Tick % 20 == 0) { var foe = w.Players[1 - strong]; if (w.Units.Any(u => u.Owner == strong && u.Kind != Kind.Scout && u.Kind != Kind.Settler && FMath.Dist(u.X >> 10, u.Y >> 10, foe.StartX, foe.StartY) < 14)) first = w.Tick; }
        }
        int Score(int p) => w.Units.Count(u => u.Owner == p) * 10 + w.Buildings.Count(b => b.Owner == p) * 5 + w.TeamPoints[w.Players[p].Team] / 4; bool win = w.Over ? w.WinnerTeam == strong : Score(strong) > Score(1 - strong) * 5 / 4;
        return (win, !w.Over, w.Tick / 1200, tame, $"{Score(strong)}:{Score(1 - strong)} vor der Siedlung ab {first / 1200} min");
    }
    /// <summary>Lässt benachbarte Stufen gegeneinander antreten: jede höhere muss die niedrigere klar schlagen.</summary>
    static void SkillTests(int pick)
    {
        Console.WriteLine("Schwierigkeitsgrade: Zweikämpfe"); const int games = 12;
        for (int lo = 0; lo < Skill.Count - 1; lo++)
        {
            if (pick >= 0 && pick != lo) continue; int hi = lo + 1; var log = new ConcurrentBag<(int i, (bool win, bool draw, int min, bool tame, string info) r)>(); int low = lo;
            Parallel.For(0, games, new ParallelOptions { MaxDegreeOfParallelism = pick >= 0 ? 2 : 4 }, i => log.Add((i, Duel(low, hi, i))));
            foreach (var (i, r) in log.OrderBy(x => x.i)) Console.WriteLine($"  Info: Partie {i + 1} {(r.win ? Skill.Names[hi] : Skill.Names[lo])} {(r.draw ? "führt nach" : "siegt nach")} {r.min} min, {r.info}");
            if (lo == 0) Check(log.All(x => x.r.tame), "der friedliche Gegner beansprucht keine Marksteine");
            // Neun von zwölf: bei gleicher Stärke käme das nur in 7 von 100 Fällen vor
            int wins = log.Count(x => x.r.win); Check(wins >= games * 3 / 4, $"{Skill.Names[hi]} schlägt {Skill.Names[lo]} in {wins} von {games} Partien");
        }
    }
    /// <summary>Verlauf eines einzelnen Zweikampfs, Minute für Minute (nur zum Nachsehen: "duell 2 3 4").</summary>
    static void DuelLog(int lo, int hi, int i)
    {
        var last = new int[2];
        var r = Duel(lo, hi, i, (w, strong) =>
        {
            if (w.Tick % 1200 != 0) return; string l = $"{w.Tick / 1200,3} min";
            foreach (int p in new[] { strong, 1 - strong })
            {
                var q = w.Players[p]; int wk = w.Units.Count(u => u.Owner == p && u.Kind == Kind.Settler), ar = w.Units.Count(u => u.Owner == p && u.IsMilitary && u.Kind != Kind.Scout), siege = w.Units.Count(u => u.Owner == p && (u.Def.Tags & Tag.Siege) != 0); var foe = w.Players[1 - p];
                int away = w.Units.Count(u => u.Owner == p && u.IsMilitary && u.Kind != Kind.Scout && FMath.Dist(u.X >> 10, u.Y >> 10, foe.StartX, foe.StartY) < 20), def = w.Buildings.Count(b => b.Owner == p && b.Built && (b.Kind == Kind.Tower || b.Kind == Kind.Bastion)), wall = w.Buildings.Count(b => b.Owner == p && b.Built && (b.Kind == Kind.Wall || b.Kind == Kind.Palisade));
                l += $" | {Skill.Names[q.AiLevel][..2]} E{q.Era} S{wk,2} H{ar,2}({siege}) vorn{away,2} T{def} M{wall,2} [{string.Join(",", q.Stock)}] Stimmung {q.Mood} St{q.Tax} B{q.Loaf} J{q.Merry} K{q.Kills} V{q.Losses} P{w.TeamPoints[q.Team]}";
            }
            if (Environment.GetEnvironmentVariable("LAUT") != null)
            {
                int p = strong; var wk = w.Units.Where(u => u.Owner == p && u.Kind == Kind.Settler).ToList();
                l += "\n        " + string.Join(", ", wk.GroupBy(u => u.Order + (u.Order == Order.Gather || u.Order == Order.Return ? " " + u.Carry : "")).OrderByDescending(g => g.Count()).Select(g => g.Count() + "x " + g.Key)) + " | " + string.Join(", ", w.Buildings.Where(b => b.Owner == p).GroupBy(b => (b.Def.Name, b.Built)).Select(g => (g.Key.Built ? "" : "offen ") + g.Count() + "x " + g.Key.Name));
            }
            if (Environment.GetEnvironmentVariable("LAUT") == w.Tick / 1200 + "")
            {
                var q = w.Players[strong]; for (int y = q.StartY + 20; y >= q.StartY - 20; y--)
                {
                    l += "\n   "; for (int x = q.StartX - 24; x <= q.StartX + 24; x++)
                    {
                        if (!w.InMap(x, y)) { l += "  "; continue; } int t = y * w.Size + x; var o = w.Get(w.Occ[t]); int idle = w.Units.Count(u => u.Owner == strong && u.X >> 10 == x && u.Y >> 10 == y && u.Order == Order.Idle), busy = w.Units.Count(u => u.Owner == strong && u.X >> 10 == x && u.Y >> 10 == y && u.Order != Order.Idle);
                        l += (idle > 0 ? "!" : busy > 0 ? "u" : o == null ? w.Ground[t] == Ground.Water ? "~" : w.Block[t] != 0 ? "x" : "." : o.Kind == Kind.Tree ? "t" : !o.IsBuilding ? "o" : o.Def.Tilled ? "," : o.Built ? o.Kind.ToString()[..1] : "?") + " ";
                    }
                }
            }
            Console.WriteLine(l);
        });
        Console.WriteLine($"  Info: {(r.win ? Skill.Names[hi] : Skill.Names[lo])} nach {r.min} min, {r.info}");
    }
}
