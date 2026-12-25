using System;
using System.Collections.Generic;
using System.Linq;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Baut der Computergegner eine Burg, die wirklich schließt, ohne die eigenen Leute einzusperren?</summary>
    static void AiCastleTests(int pick)
    {
        Console.WriteLine("Computergegner baut eine Burg"); int index = 0;
        foreach (var (level, seed, map) in new[] { ((byte)3, 7u, MapType.Heide), ((byte)4, 3u, MapType.Freiland), ((byte)2, 12u, MapType.Flusstal), ((byte)3, 21u, MapType.Hochwald), ((byte)2, 31u, MapType.Hochwald), ((byte)3, 16u, MapType.Flusstal), ((byte)4, 27u, MapType.Heide), ((byte)2, 44u, MapType.Freiland) })
        {
            if (pick >= 0 && index++ != pick) continue;
            var s = Setup(level == 4 ? 3 : 2, seed, map); s.Slots[0].AiLevel = level; for (int i = 1; i < 3; i++) if (s.Slots[i] != null) s.Slots[i].AiLevel = 0; s.PointLimit = 0; s.Glory = false; var w = new World(s); var p = w.Players[0]; int closed = 0, up = 0;
            while (!w.Over && w.Tick < 20 * 60 * 32) { w.Step(null); w.Events.Clear(); if (w.Tick % 1200 == 0) { foreach (var b in w.Buildings) if (b.Owner > 0) b.Hp = b.MaxHp = 60000;     // die Partie soll nicht enden, bevor die Burg steht
                    up = Math.Max(up, w.Units.Count(u => u.Owner == 0 && u.Up)); if (closed == 0 && Shut(w, p)) closed = w.Tick / 1200; } if (closed > 0 && w.Tick / 1200 >= closed + (up > 0 || level < 3 ? 4 : 9)) break; if (w.Tick % 2400 == 0 && Environment.GetEnvironmentVariable("LAUT") != null) Console.WriteLine($"   {w.Tick / 1200} min Ep{p.Era} Siedler {w.Units.Count(u => u.Owner == 0 && u.Kind == Kind.Settler)} Heer {w.Units.Count(u => u.Owner == 0 && u.IsMilitary)} Vorrat {string.Join(",", p.Stock)} Pop {p.Pop}/{p.PopCap} Ring {w.Buildings.Count(b => b.Owner == 0 && (b.Kind == Kind.Palisade || b.Kind == Kind.Wall))} Arbeit {string.Join(" ", w.Units.Where(u => u.Owner == 0 && u.Kind == Kind.Settler).GroupBy(u => u.Order == Order.Gather || u.Order == Order.Return ? u.Carry.ToString() : u.Order.ToString()).OrderBy(g => g.Key).Select(g => g.Key + g.Count()))}"); }
            int Num(Kind k) => w.Buildings.Count(b => b.Owner == 0 && b.Built && b.Kind == k);
            Console.WriteLine($"  Info: {Skill.Names[level]}, {map}: {w.Tick / 1200} min, Mauer {Num(Kind.Wall)}, Palisade {Num(Kind.Palisade)}, Tore {Num(Kind.Gate)}, Treppen {Num(Kind.Stair)}, Bastionen {Num(Kind.Bastion)}, Feuerkörbe {Num(Kind.Brazier)}, Wachen oben {up}, Siedler {w.Units.Count(u => u.Owner == 0 && u.Kind == Kind.Settler)}, Sieger {w.WinnerTeam}");
            Check(closed > 0, $"{Skill.Names[level]} auf {map}: Ring geschlossen nach {closed} min");
            if (level > 2) Check(up > 0, "Schützen halten auf der Mauer Wache");
            var reach = Reach(w, p.StartX, p.StartY + 3, 10 + p.Team); var stuck = w.Units.Where(u => u.Owner == 0 && !u.Up && u.Climb == 0 && !reach.Contains((u.Y >> 10) * w.Size + (u.X >> 10))).ToList();
            Check(stuck.Count == 0, $"niemand ist eingesperrt ({string.Join(", ", stuck.Select(u => $"{u.Def.Name} bei {(u.X >> 10) - p.StartX}|{(u.Y >> 10) - p.StartY}, {u.Order}, Feld {w.Block[(u.Y >> 10) * w.Size + (u.X >> 10)]}"))})");
            if (Environment.GetEnvironmentVariable("LAUT") != null)
                for (int y = p.StartY + 18; y >= p.StartY - 18; y--)
                {
                    string l = ""; for (int x = p.StartX - 18; x <= p.StartX + 18; x++)
                    { if (!w.InMap(x, y)) { l += "  "; continue; } int t = y * w.Size + x; var o = w.Get(w.Occ[t]); l += (o == null ? w.Ground[t] == Ground.Water ? "~" : "." : o.Kind == Kind.Tree ? "t" : !o.IsBuilding ? "o" : o.Kind == Kind.Wall || o.Kind == Kind.Palisade ? "#" : o.Kind == Kind.Gate ? "G" : o.Kind == Kind.Bastion ? "B" : o.Kind == Kind.Stair ? "s" : o.Kind == Kind.Brazier ? "f" : o.Def.Tilled ? "," : o.Kind.ToString()[..1]) + " "; }
                    Console.WriteLine("   " + l);
                }
        }
    }
    static HashSet<int> Reach(World w, int x, int y, int gate)
    {
        var seen = new HashSet<int>(); var todo = new Queue<int>();
        void Go(int a, int b) { if (!w.InMap(a, b)) return; int t = b * w.Size + a; if (w.Block[t] != 0 && w.Block[t] != gate || !seen.Add(t)) return; todo.Enqueue(t); }
        for (int r = 0; r < 6 && todo.Count == 0; r++) for (int b = y - r; b <= y + r; b++) for (int a = x - r; a <= x + r; a++) Go(a, b);
        while (todo.Count > 0) { int t = todo.Dequeue(), a = t % w.Size, b = t / w.Size; Go(a + 1, b); Go(a - 1, b); Go(a, b + 1); Go(a, b - 1); }
        return seen;
    }
    /// <summary>Kommt ein Feind von der Kartenmitte aus nicht mehr zur Markthalle?</summary>
    static bool Shut(World w, Player p) => w.Buildings.Any(b => b.Owner == p.Id && b.Kind == Kind.Gate && b.Built) && !Reach(w, w.Size / 2, w.Size / 2, -1).Overlaps(Reach(w, p.StartX, p.StartY + 3, -1));
}
