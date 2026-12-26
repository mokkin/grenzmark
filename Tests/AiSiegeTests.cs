using System;
using System.Linq;
using System.Threading.Tasks;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Ein starker Computergegner vor einer fertigen Mauer: Nutzt er Turm und Mineure, und kommt er hinein? Einzelne Partien schwanken stark (gemessen über 32: je Partie etwa eineinhalb Türme an der Mauer und vier Stollen), erst zwei Dutzend ergeben ein Bild.</summary>
    static void AiSiegeTests()
    {
        Console.WriteLine("Computergegner belagert eine Burg"); int bridges = 0, caves = 0, inside = 0, games = int.TryParse(Environment.GetEnvironmentVariable("PARTIEN"), out int many) ? many : 24, won = 0; var log = new string[games];
        Parallel.For(0, games, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
        {
            var s = Setup(2, (uint)(51 + i * 7), (MapType)(i % 4), (byte)(3 + i % 2)); s.Slots[1].Type = SlotType.Human; s.PointLimit = 0; var w = new World(s); var foe = w.Players[1]; int r = 9, br = 0, ca = 0, first = 0, board = 0, most = 0; bool loud = Environment.GetEnvironmentVariable("LAUT") == i + "";
            // Der Verteidiger: Steinring mit zwei Toren, Aufgängen und Schützen
            for (int k = 0; k < 4; k++) { foe.Stock[k] = 4000; w.Players[0].Stock[k] += 600; } foe.Era = 3; w.Step(null); int n = 0;
            for (int y = foe.StartY - r; y <= foe.StartY + r; y++) for (int x = foe.StartX - r; x <= foe.StartX + r; x++)
                {
                    if (Math.Max(Math.Abs(x - foe.StartX), Math.Abs(y - foe.StartY)) != r || !w.InMap(x, y)) continue; var o = w.Get(w.Occ[y * w.Size + x]); if (o != null && !o.IsBuilding) { o.Dead = true; w.Occ[y * w.Size + x] = 0; w.Block[y * w.Size + x] = 0; }
                    if (w.Ground[y * w.Size + x] == Ground.Water) continue; w.AddBuilding(x == foe.StartX ? Kind.Gate : Kind.Wall, 1, x, y, true);
                }
            for (int k = -4; k <= 4; k++) for (int side = -1; side <= 1; side += 2) { var a = w.AddUnit(Kind.Archer, 1, (foe.StartX + k) * 1024 + 512, (foe.StartY + side * r) * 1024 + 512); a.Up = true; a.HomeX = a.X; a.HomeY = a.Y; n++; }
            while (!w.Over && w.Tick < 20 * 60 * 34)
            {
                w.Step(null); foreach (var e in w.Events) { if (e.Type == Ev.Bridge) br++; if (e.Type == Ev.CaveIn) ca++; } if (loud) foreach (var e in w.Events) if (e.Type == Ev.Bridge || e.Type == Ev.CaveIn || e.Type == Ev.Flood || e.Kind == Kind.SiegeTower || e.Kind == Kind.Sapper) Console.WriteLine($"   {w.Tick / 1200.0:0.0} min {e.Type} {e.Kind} Spieler {e.Player} bei {(e.X >> 10) - foe.StartX}|{(e.Y >> 10) - foe.StartY}"); w.Events.Clear();
                if (w.Tick % 20 == 0) { most = Math.Max(most, w.Units.Count(u => u.Owner == 0 && u.Kind == Kind.SiegeTower)); foreach (var t in w.Units) if (t.Kind == Kind.SiegeTower) board = Math.Max(board, t.Crew.Count); if (first == 0 && w.Units.Any(u => u.Owner == 0 && u.IsMilitary && !u.Up && Math.Max(Math.Abs((u.X >> 10) - foe.StartX), Math.Abs((u.Y >> 10) - foe.StartY)) < r - 1)) first = w.Tick; }
                if (loud && w.Tick % 1200 == 0) { var army = w.Units.Where(u => u.Owner == 0 && u.IsMilitary && u.Kind != Kind.Scout).ToList(); Console.WriteLine($"   {w.Tick / 1200} min Heer {army.Count}, davon {string.Join(", ", army.GroupBy(u => u.Def.Name).Select(g => g.Count() + "x " + g.Key))}; Befehle {string.Join(", ", army.GroupBy(u => u.Order).Select(g => g.Count() + "x " + g.Key))}; Türme {string.Join(" ", army.Where(u => u.Kind == Kind.SiegeTower).Select(u => $"{(u.X >> 10) - foe.StartX}|{(u.Y >> 10) - foe.StartY} {u.Order} {u.Crew.Count}"))}; Vorrat {string.Join(",", w.Players[0].Stock)} Ep {w.Players[0].Era} Pop {w.Players[0].Pop}/{w.Players[0].PopCap}, Bauten {string.Join(" ", w.Buildings.Where(b => b.Owner == 0 && b.Kind != Kind.Wall && b.Kind != Kind.Field).GroupBy(b => (b.Kind, b.Built)).Select(g => (g.Key.Built ? "" : "?") + g.Count() + g.Key.Kind))}, Schlangen {string.Join(" ", w.Buildings.Where(b => b.Owner == 0 && b.Queue != null && b.Queue.Count > 0).Select(b => b.Kind + ":" + string.Join("+", b.Queue.Select(q => q.Kind != Kind.None ? q.Kind + "" : q.Tech + ""))))}; Feind: {w.Units.Count(u => u.Owner == 1)} Einheiten, {string.Join(" ", w.Buildings.Where(b => b.Owner == 1).GroupBy(b => b.Kind).Select(g => g.Count() + "" + g.Key))}"); }
            }
            lock (log) { log[i] = $"  Info: {Skill.Names[3 + i % 2]}, {(MapType)(i % 4)}: {w.Tick / 1200.0:0.0} min, Türme zugleich {most}, Besatzung bis {board}, angelegt {br}, Stollen eingestürzt {ca}, in der Burg nach {first / 1200.0:0.0} min, Sieger {(w.Over ? w.WinnerTeam + "" : "offen")}"; bridges += br; caves += ca; if (first > 0) inside++; if (w.Over && w.WinnerTeam == 0) won++; }
        });
        foreach (var l in log) Console.WriteLine(l); Check(bridges >= games / 2, $"Belagerungstürme legen an ({bridges}-mal)"); Check(caves >= games, $"Stollen bringen Mauern zum Einsturz ({caves}-mal)"); Check(inside >= games * 7 / 8 && won >= games - 1, $"in {inside} von {games} Partien dringt er ein, {won} gewinnt er");
    }
}
