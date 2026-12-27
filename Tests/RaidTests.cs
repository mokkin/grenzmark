using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Grenzmark.Sim;

/// <summary>Überfallmodus: Karte, Wellen, Burgherr, Sieg und Niederlage.</summary>
static partial class Program
{
    /// <summary>So viele Verteidiger; der erste ist ein Mensch, die übrigen führt der Computer.</summary>
    static GameSetup Raided(int players, uint seed, MapType map = MapType.Flusstal, byte waves = 10, byte fury = 1)
    {
        var s = Setup(players, seed, map); s.Waves = waves; s.Fury = fury; s.Slots[0].Type = SlotType.Human; s.Slots[0].Name = "Mensch"; return s;
    }
    /// <summary>Verlauf einer Partie zum Nachlesen: alle step Sekunden eine Zeile, dazu jede Meldung. Alle Verteidiger führt der Computer der Stufe level; -1 = niemand tut etwas.</summary>
    static void RaidLog(int players, uint seed, MapType map, byte fury, int level, int step)
    {
        var s = Raided(players, seed, map, 20, fury); foreach (var x in s.Slots) if (x.Type != SlotType.Open && x.Type != SlotType.Closed) { x.Type = level < 0 ? SlotType.Human : SlotType.Ai; x.AiLevel = (byte)Math.Max(0, level); }
        var w = new World(s); var sw = System.Diagnostics.Stopwatch.StartNew(); long worst = 0; int walls = w.Buildings.Count(b => World.Rampart(b.Kind));
        while (!w.Over && w.Tick < 100 * 1200)
        {
            w.Events.Clear(); long t0 = sw.ElapsedTicks; w.Step(null); worst = Math.Max(worst, sw.ElapsedTicks - t0); string at = $"{w.Tick / 1200,3}:{w.Tick / 20 % 60:00}";
            foreach (var e in w.Events) if (e.Text != null) Console.WriteLine($"{at}   >>> {e.Text}"); if (w.Tick % (20 * step) != 0) continue;
            if (w.Tick % (20 * step * 4) == 0) foreach (var p in w.Players.Where(p => p.Active && !p.Raider)) Console.WriteLine($"{at}   Heer: " + string.Join(" ", w.Units.Concat(w.Buildings.Where(b => b.Crew != null).SelectMany(b => b.Crew)).Where(u => u.Owner == p.Id && u.IsMilitary).GroupBy(u => u.Kind).Select(g => g.Count() + "x" + g.Key + (g.Any(u => u.Up) ? "^" + g.Count(u => u.Up) : ""))) + " | Bauten: " + string.Join(" ", w.Buildings.Where(b => b.Owner == p.Id && !World.Rampart(b.Kind)).GroupBy(b => b.Kind).Select(g => g.Count() + "x" + g.Key)) + " | " + string.Join(" ", Enumerable.Range(1, 42).Where(t => p.Techs[t]).Select(t => (Tech)t)));
            string Troops(IEnumerable<(Kind Kind, int Count)> l) => string.Join(" ", l.Select(t => t.Count + "x" + t.Kind)); var lord = w.Lord;
            Console.WriteLine($"{at} W{w.Wave} in {(w.WaveAt - w.Tick) / 20}s | Herr {(lord == null ? "tot" : lord.Hp + (lord.Inside != 0 ? " drin" : ""))} | Wehr {w.Buildings.Count(b => World.Rampart(b.Kind))}/{walls} | " + string.Join(" ", w.Players.Where(p => p.Active && !p.Raider).Select(p => $"[{p.Era} S{w.Units.Count(u => u.Owner == p.Id && u.Kind == Kind.Settler)} H{w.Units.Count(u => u.Owner == p.Id && u.IsMilitary) + w.Buildings.Where(b => b.Crew != null).Sum(b => b.Crew.Count(c => c.Owner == p.Id && c.IsMilitary))} {string.Join("/", p.Stock.Take(4))}{(p.Defeated ? " aus" : "")}]"))
                + " | " + string.Join("  ", w.Bands.Select(b => $"{b.Id}:{b.Ruse}/{b.Phase} {b.Men.Count}/{b.Heads}{(b.Open ? " offen" : "")} ({Troops(b.Men.GroupBy(m => m.Kind).Select(g => (g.Key, g.Count())))})")) + (w.Threats.Count > 0 && w.WaveAt - w.Tick < 20 * step ? " || kommt: " + string.Join("  ", w.Threats.Select(t => $"{t.Ruse} von {t.Spot} für {t.Worth}: {Troops(t.Troops)}")) : ""));
        }
        Console.WriteLine($"Ende bei {w.Tick / 1200}:{w.Tick / 20 % 60:00}: {w.WonBy}, Welle {w.Wave}, längster Takt {worst * 1000.0 / System.Diagnostics.Stopwatch.Frequency:0.0} ms, Rechenzeit {sw.Elapsed.TotalSeconds:0.0} s");
    }
    /// <summary>Wie weit kommen lauter Computer dieser Stufe? Viele Partien ohne Ende, je Partie die letzte Welle, dazu der Mittelwert (nur zum Nachsehen: "wellen SPIELER STÄRKE STUFE PARTIEN").</summary>
    static void RaidBench(int players, byte fury, int level, int games)
    {
        var got = new (int Wave, int Tick, string By, double Ms)[games];
        System.Threading.Tasks.Parallel.For(0, games, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = int.Parse(Environment.GetEnvironmentVariable("KERNE") ?? "3") }, i =>
        {
            var s = Raided(players, (uint)i * 7 + 3, (MapType)(i % 4), GameSetup.Endless, fury); for (int k = 0; k < players; k++) { s.Slots[k].Type = SlotType.Ai; s.Slots[k].AiLevel = (byte)level; s.Slots[k].Faction = (Faction)((i * 2 + k * 4) % Defs.FactionNames.Length); }
            var w = new World(s); double worst = 0; var watch = new System.Diagnostics.Stopwatch(); while (!w.Over && w.Tick < 130 * 1200) { w.Events.Clear(); watch.Restart(); w.Step(null); worst = Math.Max(worst, watch.Elapsed.TotalMilliseconds); } got[i] = (w.Survived, w.Tick, s.Map + "/" + s.Slots[0].Faction + "/" + string.Join("+", w.Bands.Select(b => b.Ruse)), worst);
        });
        foreach (var g in got) Console.WriteLine($"  {g.Wave,3} abgewehrt, gefallen nach {g.Tick / 1200,3} min  {g.By}, längster Takt {g.Ms:0} ms"); var o = got.Select(g => g.Wave).OrderBy(x => x).ToArray();
        Console.WriteLine($"{players} Verteidiger, Stufe {level}, {World.FuryNames[fury]}: abgewehrt im Mittel {o.Average():0.0}, Hälfte bis {o[games / 2]}, von {o[0]} bis {o[games - 1]}");
    }
    /// <summary>Der Sammelplatz von oben, die Burg liegt oben: R Rammbock, T Turm, K Heerführer, M Mineur, G Geschütz, H Heilkundiger, r und l Reiter, sonst Anfangsbuchstaben.</summary>
    static string Encamped(World w, Warband b)
    {
        int side = b.Side, dx = side == 1 ? -1 : side == 3 ? 1 : 0, dy = side == 0 ? 1 : side == 2 ? -1 : 0; var (cx, cy) = w.Camps[b.Spot]; var s = new System.Text.StringBuilder();
        for (int ahead = 13; ahead >= -10; ahead--)
        {
            s.Append("   "); for (int right = -14; right <= 14; right++)
            {
                int x = cx + dx * ahead - dy * right, y = cy + dy * ahead + dx * right; var u = b.Men.Find(m => m.Inside == 0 && m.X >> 10 == x && m.Y >> 10 == y); int n = b.Men.Count(m => m.Inside == 0 && m.X >> 10 == x && m.Y >> 10 == y);
                s.Append(u == null ? ahead == 0 && right == 0 ? '+' : w.Paths.Passable(x, y, World.Foe) ? '.' : '#' : n > 1 && u.Kind != Kind.Ram && u.Kind != Kind.SiegeTower ? (char)('0' + n) : u.Kind == Kind.Ram ? 'R' : u.Kind == Kind.SiegeTower ? 'T' : u.Kind == Kind.Lord ? 'K' : u.Kind == Kind.Sapper ? 'M' : u.Kind == Kind.Healer ? 'H' : u.Kind == Kind.Rider ? 'r' : u.Kind == Kind.Lancer ? 'l' : (u.Def.Tags & Tag.Siege) != 0 ? 'G' : u.Def.Pierce ? 'b' : u.Kind == Kind.Spearman ? 's' : 'S'); s.Append(' ');
            }
            s.Append('\n');
        }
        return s.ToString();
    }
    /// <summary>Ein einzelner Angriff mit einem bestimmten Mittel gegen die unveränderte Burg; guard: so viele Bogenschützen und Speerträger stehen zusätzlich im Hof.</summary>
    static void StormLog(Ruse ruse, int worth, int wave, int step, int guard)
    {
        var w = new World(Raided(1, 3, MapType.Flusstal, 20)); w.Step(null); w.Wave = wave - 1; w.Threats.Clear(); var t = new Threat { Player = w.Players.First(p => p.Raider).Id, Spot = 0, Ruse = ruse }; w.Compose(t, worth, wave); w.Threats.Add(t); w.WaveAt = w.Tick + 20;
        for (int i = 0; i < guard; i++) w.AddUnit(i % 2 == 0 ? Kind.Archer : Kind.Spearman, 0, (w.KeepX - 8 + i % 16) * 1024 + 512, (w.KeepY - 9 - i / 16) * 1024 + 512); Console.WriteLine(string.Join(" ", t.Troops.Select(q => q.Count + "x" + q.Kind)));
        int.TryParse(Environment.GetEnvironmentVariable("SPUR"), out int trace); string was = "";
        var gone = new HashSet<int>(); var all = w.Buildings.ToDictionary(b => b.Id, b => b); Phase phase = Phase.March;
        while (!w.Over && w.Tick < 9000 && (w.Tick < 100 || w.Bands.Count > 0))
        {
            w.Events.Clear(); w.Step(null); string at = $"{w.Tick / 1200,3}:{w.Tick / 20 % 60:00}"; foreach (var e in w.Events) if (e.Text != null) Console.WriteLine($"{at}   >>> {e.Text}");
            if (w.Bands.Count > 0 && w.Bands[0].Phase != phase) { phase = w.Bands[0].Phase; Console.WriteLine($"{at}   {phase}, in den Türmen {string.Join(", ", w.Bands[0].Men.Where(m => m.Kind == Kind.SiegeTower).Select(m => m.Crew.Count))}\n{Encamped(w, w.Bands[0])}"); }
            foreach (var b in all.Values) if (b.Dead && gone.Add(b.Id)) Console.WriteLine($"{at}   --- {b.Kind} bei {b.TX - w.KeepX},{b.TY - w.KeepY} gefallen"); 
            if (trace > 0 && w.Bands.Count > 0 && w.Bands[0].Men.Count >= trace) { var m = w.Bands[0].Men[trace - 1]; string now = $"#{m.Id} {m.Kind} ({(m.X >> 10) - w.KeepX},{(m.Y >> 10) - w.KeepY}){(m.Up ? "^" : "")} {m.Order}{(m.Auto ? "*" : "")}→{w.Get(m.Target)?.Kind}#{m.Target} Leiter {(m.Climb > 0 ? "ja" : "nein")} Weg {(m.Path == null ? "-" : m.PathComplete ? "ganz" : "Stück")} {m.Hp}"; if (now != was) Console.WriteLine($"{at}.{w.Tick % 20:00} {now}"); was = now; }
            if (w.Tick % (20 * step) != 0) continue;
            foreach (var b in w.Bands) Console.WriteLine($"{at} {b.Phase} {b.Men.Count}/{b.Heads}{(b.Open ? " offen" : "")}: " + string.Join("  ", b.Men.GroupBy(m => (m.Kind, m.Inside != 0 ? Order.Board : m.Order)).Select(g => $"{g.Count()}x{g.Key.Kind}/{(g.First().Inside != 0 ? "drin" : g.Key.Item2.ToString())}{(g.Any(m => m.Up) ? "^" : "")} ({(g.First().X >> 10) - w.KeepX},{(g.First().Y >> 10) - w.KeepY}){(w.Get(g.First().Target) is Entity q ? "→" + q.Kind : "")}")));
            Console.WriteLine($"         Herr {(w.Lord == null ? 0 : w.Lord.Hp)}, Verteidiger {w.Units.Count(u => u.Owner == 0 && u.IsMilitary)}");
        }
        Console.WriteLine($"Ende bei {w.Tick / 1200}:{w.Tick / 20 % 60:00}, {(w.Over ? w.WonBy.ToString() : "abgewehrt")}");
    }
    static string Chart(World w)
    {
        var sb = new StringBuilder(); var at = new Dictionary<int, char>();
        foreach (var u in w.Units) at[(u.Y >> 10) * w.Size + (u.X >> 10)] = u.Kind == Kind.Lord ? 'L' : u.Kind == Kind.Settler ? 's' : 'u'; foreach (var u in w.Animals) at[(u.Y >> 10) * w.Size + (u.X >> 10)] = u.Kind == Kind.Sheep ? 'q' : u.Kind == Kind.Boar ? 'e' : 'h';
        for (int i = 0; i < 8; i++) { at[w.Spots[i].Y * w.Size + w.Spots[i].X] = (char)('0' + i); at[w.Camps[i].Y * w.Size + w.Camps[i].X] = 'X'; } foreach (var r in w.Relics) at[r.TY * w.Size + r.TX] = 'R';
        for (int y = w.Size - 1; y >= 0; y--)
        {
            for (int x = 0; x < w.Size; x++)
            {
                int t = y * w.Size + x; if (at.TryGetValue(t, out char c)) { sb.Append(c); continue; } var e = w.Get(w.Occ[t]);
                sb.Append(e == null ? w.Ground[t] == Ground.Water ? '~' : w.Ground[t] == Ground.Dirt ? ',' : '.' : e.Kind switch { Kind.Tree => 'T', Kind.Berries => 'b', Kind.StoneRock => 'S', Kind.SilverRock => '$', Kind.Marker => 'M', Kind.Wall => '#', Kind.Gate => '=', Kind.Bastion => 'B', Kind.Stair => '/', Kind.Fortress => 'F', Kind.Hall => 'H', Kind.Brazier => '*', Kind.ShoreFish => 'f', _ => '?' });
            }
            sb.Append('\n');
        }
        return sb.ToString();
    }
}
