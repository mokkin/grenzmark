using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Computergegner unter sich: Holen sie Reliquien, treiben sie Handel, bauen sie Wunder und wehren sie sich gegen fremde? pick: nur eine der zehn Partien.</summary>
    static void AiGloryTests(int pick)
    {
        Console.WriteLine("Computergegner: Reliquien, Handel, Wunder");
        var games = new[] { (2, 11u, MapType.Heide, 3), (4, 12u, MapType.Flusstal, 3), (4, 13u, MapType.Heide, 4), (4, 14u, MapType.Freiland, 2), (2, 15u, MapType.Freiland, 4), (4, 16u, MapType.Hochwald, 3), (6, 17u, MapType.Freiland, 3), (4, 18u, MapType.Kueste, 4), (2, 19u, MapType.Inseln, 3), (4, 20u, MapType.Inseln, 4) }; var log = new string[games.Length];
        int housed = 0, traded = 0, begun = 0, done = 0, razed = 0, glory = 0, ran = 0, over = 0; var gate = new object();
        Parallel.For(0, games.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
        {
            if (pick >= 0 && i != pick) return; var (n, seed, map, level) = games[i]; var s = Setup(n, seed, map, (byte)level); s.PointLimit = 0; for (int k = 0; k < n; k++) s.Slots[k].Team = (byte)(k % 2); var w = new World(s);
            int most = 0, coins = 0, carts = 0; string news = "";
            while (!w.Over && w.Tick < 55 * 1200)
            {
                w.Step(null);
                foreach (var e in w.Events)
                {
                    if (e.Type == Ev.Coins) coins += int.Parse(e.Text); if (e.Type == Ev.WonderBegun || e.Type == Ev.WonderDone || e.Type == Ev.WonderLost || e.Type == Ev.Glory) news += $"\n        {w.Tick / 1200.0:0.0} min: {e.Text}";
                    lock (gate) { if (e.Type == Ev.WonderBegun) begun++; if (e.Type == Ev.WonderDone) done++; if (e.Type == Ev.WonderLost) razed++; }
                }
                w.Events.Clear(); if (pick >= 0 && w.Tick % 6000 == 0) foreach (var q in w.Players) if (q.Active) news += $"\n        {w.Tick / 1200} min {q.Name}: Epoche {q.Era}, {w.Units.Count(u => u.Owner == q.Id && u.Kind == Kind.Settler)} Siedler, {w.Units.Count(u => u.Owner == q.Id && u.IsMilitary && !u.IsShip)} Krieger, Vorrat {string.Join("/", q.Stock.Take(4))}, Festen {w.Buildings.Count(b => b.Owner == q.Id && b.Kind == Kind.Fortress)}, Klöster {w.Buildings.Count(b => b.Owner == q.Id && b.Kind == Kind.Abbey)}, Forschungen {q.Techs.Count(t => t)}";
                if (w.Tick % 200 != 0) continue; most = Math.Max(most, w.Relics.Count(r => r.Inside != 0 && w.Get(r.Inside).IsBuilding)); carts = Math.Max(carts, w.Units.Count(u => u.Kind == Kind.TradeCart));
            }
            lock (gate) { ran++; if (most >= 3) housed++; if (coins > 300) traded++; if (w.Over) over++; if (w.WonBy == Triumph.Wonder || w.WonBy == Triumph.Relics) glory++; }
            log[i] = $"  Info: {n} Spieler {Skill.Names[level]}, {map}: {w.Tick / 1200.0:0} min, {(w.Over ? "Sieger Seite " + w.WinnerTeam + " durch " + w.WonBy : "offen")}; {most} von {w.Relics.Count} Reliquien im Kloster, bis {carts} Karren, {coins} Handelssilber{news}";
        });
        foreach (var l in log) if (l != null) Console.WriteLine(l); if (pick >= 0) return;
        Check(housed >= ran * 3 / 4, $"in {housed} von {ran} Partien ruhen mindestens drei Reliquien in Klöstern"); Check(traded >= 3, $"in {traded} treiben Verbündete Handel"); Check(begun >= 2 && done >= 1, $"{begun} Wunder begonnen, {done} vollendet, {razed} zerstört"); Console.WriteLine($"  Info: {over} entschieden, davon {glory} durch Wunder oder Reliquien");
    }
}
