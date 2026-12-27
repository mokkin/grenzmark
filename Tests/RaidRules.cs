using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Grenzmark.Net;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Rückt die nächste Welle auf jetzt vor und bestimmt, womit sie kommt.</summary>
    static void Hasten(World w, Ruse ruse, int worth, int wave = 0, int spot = 0)
    {
        if (wave > 0) w.Wave = wave - 1; w.Threats.Clear(); var t = new Threat { Player = w.Players.First(p => p.Raider).Id, Spot = spot, Ruse = ruse }; w.Compose(t, worth, w.Wave + 1); w.Threats.Add(t); w.WaveAt = w.Tick + 20;
    }
    static void Run(World w, int ticks, Func<bool> until = null, List<SimEvent> seen = null) { for (int i = 0; i < ticks && !(until != null && until()); i++) { w.Events.Clear(); w.Step(null); seen?.AddRange(w.Events); } }

    /// <summary>Burgkarte über alle Größen und Landschaften: Ring geschlossen, Straßen frei, alles Nötige drinnen und draußen vorhanden.</summary>
    static void KeepMapTests()
    {
        Console.WriteLine("Burgkarten"); var bad = new List<string>(); int maps = 0; var lord = new Dictionary<int, int>();
        foreach (var map in new[] { MapType.Flusstal, MapType.Hochwald, MapType.Heide, MapType.Freiland }) for (int n = 1; n <= 5; n++) for (uint seed = 1; seed <= 6; seed++)
                {
                    var w = new World(Raided(n, seed * 13 + (uint)n, map)); maps++; string at = $"{map}/{n}/{seed * 13 + n}"; void Need(bool ok, string what) { if (!ok) bad.Add(at + ": " + what); } w.Step(null);
                    Need(w.Lord != null && w.Buildings.Count(b => b.Kind == Kind.Fortress) == 1, "Burgherr oder Feste fehlt"); Need(w.Buildings.Count(b => b.Kind == Kind.Hall) == n, "Hallen"); Need(w.Units.Count(u => u.Kind == Kind.Settler) == 6 * n, "Siedler"); Need(w.Players.All(p => !p.Active || p.Raider || p.PopCap - p.Pop >= 8), "am Anfang fehlt Wohnraum"); Need(w.Relics.Count == 4 || !w.Setup.Glory && w.Relics.Count == 0, "Reliquien " + w.Relics.Count);
                    // Flutung mit geschlossenen Toren: Angreifer kommen bis vor jedes Tor, aber nicht hinein
                    int S = w.Size; var sea = new bool[S * S]; var q = new Queue<int>(); foreach (var (x, y) in w.Spots) { int t = y * S + x; if (!sea[t]) { sea[t] = true; q.Enqueue(t); } }
                    while (q.Count > 0) { int t = q.Dequeue(), x = t % S, y = t / S; void Go(int a, int b) { if (a < 0 || b < 0 || a >= S || b >= S) return; int k = b * S + a; if (sea[k] || w.Block[k] != 0) return; sea[k] = true; q.Enqueue(k); } Go(x + 1, y); Go(x - 1, y); Go(x, y + 1); Go(x, y - 1); }
                    Need(!sea[(w.KeepY - 4) * S + w.KeepX - 4], "die Mauer hat ein Loch"); foreach (var (x, y) in w.Camps) Need(sea[y * S + x], "Lagerplatz nicht erreichbar"); int gates = 0; foreach (var g in w.Buildings.Where(b => b.Kind == Kind.Gate)) { bool near = false; for (int d = 0; d < 4; d++) { int gx = g.TX + (d == 0 ? 1 : d == 1 ? -1 : 0), gy = g.TY + (d == 2 ? 1 : d == 3 ? -1 : 0); near |= sea[gy * S + gx]; } if (near) gates++; } Need(gates == 8, "Tore von außen erreichbar: " + gates);
                    // Jeder Verteidiger hat, was er zum Leben braucht, in Reichweite
                    foreach (var h in w.Buildings.Where(b => b.Kind == Kind.Hall)) foreach (var (k, far, min) in new[] { (Kind.Tree, 34, 12), (Kind.StoneRock, 36, 2), (Kind.SilverRock, 36, 2), (Kind.Berries, 20, 3) }) { int c = w.Nodes.Count(o => o.Kind == k && !o.Dead && Math.Abs(o.TX - h.TX) <= far && Math.Abs(o.TY - h.TY) <= far); Need(c >= min, $"{k} bei der Halle: {c}"); }
                    // Alles, was drinnen steht, ist zu Fuß zu erreichen
                    int home = w.RegionAt(w.KeepX, w.KeepY - 4); foreach (var b in w.Buildings) if (b.Kind == Kind.Hall || b.Kind == Kind.Stair || b.Kind == Kind.Fortress) Need(w.Borders(b.TX, b.TY, b.Size, home), b.Kind + " eingeschlossen"); foreach (var u in w.Units) Need(w.RegionAt(u.X >> 10, u.Y >> 10) == home, u.Kind + " abgeschnitten"); foreach (var (x, y) in w.Spots) Need(w.RegionAt(x, y) == home, "Angriffsstelle abgeschnitten"); foreach (var r in w.Relics) Need(w.RegionAt(r.TX, r.TY) == home, "Reliquie abgeschnitten");
                }
        foreach (var b in bad.Take(12)) Console.WriteLine("          " + b); Check(bad.Count == 0, $"{maps} Burgkarten: Ring geschlossen, acht Tore frei, Hallen, Feste, Vorkommen und Reliquien da, niemand abgeschnitten ({bad.Count} Mängel)");
        var a1 = new World(Raided(3, 77)); var a2 = new World(Raided(3, 77)); Check(a1.Checksum() == a2.Checksum() && Chart(a1) == Chart(a2), "gleiche Kartennummer, gleiche Karte"); Check(Chart(new World(Raided(3, 78))) != Chart(a1), "andere Kartennummer, andere Karte");
    }

    /// <summary>Wellen, Burgherr, Sieg und Niederlage, Mitspieler.</summary>
    static void RaidTests()
    {
        Console.WriteLine("Überfälle: Regeln"); var seen = new List<SimEvent>();
        // Einstellungen
        var s = Setup(4, 3, MapType.Inseln); s.Glory = true; s.PointLimit = 500; s.Waves = 15; s.Fury = 2; s.Unite(); var ms = new MemoryStream(); s.Write(new BinaryWriter(ms)); ms.Position = 0; var r = GameSetup.Read(new BinaryReader(ms));
        Check(r.Waves == 15 && r.Fury == 2 && r.Raid && !r.Glory && r.PointLimit == 0 && r.Map == MapType.Flusstal && r.Slots.All(x => x.Team == 0), "Einstellungen: alle in einem Team, ohne Marksteinpunkte und Wunder, zu Land");
        // Wellen kommen zur angesagten Zeit und werden stärker
        var w = new World(Raided(1, 3)); w.Step(null); int first = w.WaveAt; Check(first == 300 * 20 && w.Threats.Count == 1 && w.Threats[0].Troops.Sum(t => t.Count) >= 3, "die erste Welle steht nach fünf Minuten an und ist bekannt"); Check(Enumerable.Range(1, 30).All(k => w.Strength(k + 1) > w.Strength(k)), "jede Welle ist stärker als die vorige");
        var two = new World(Raided(2, 3)); two.Step(null); Check(two.Strength(5) > w.Strength(5) * 5 / 4 && two.Strength(5) < w.Strength(5) * 2, "zu zweit kommen mehr, aber nicht doppelt so viele"); Run(w, first - w.Tick - 45 * 20 + 40, null, seen); Check(seen.Any(e => e.Type == Ev.Herald), "45 Sekunden vorher wird sie angesagt"); Check(w.Bands.Count == 0, "vorher steht niemand auf dem Feld"); Run(w, 45 * 20 + 40, null, seen); Check(seen.Any(e => e.Type == Ev.Onset) && w.Wave == 1 && w.Bands.Count == 1 && w.Players[w.Bands[0].Player].Raider, "dann rückt sie an");
        // Untätig verliert man irgendwann
        w = new World(Raided(1, 3, waves: 20)); seen.Clear(); Run(w, 80 * 1200, () => w.Over, seen); Check(w.Over && w.WonBy == Triumph.Slain && w.WinnerTeam != 0 && seen.Any(e => e.Type == Ev.Lord), $"wer nichts tut, verliert den Burgherrn in Welle {w.Wave}"); Check(w.Wave >= 4, "aber nicht in den ersten Wellen, die Burg hält etwas aus");
        // Sieg nach der letzten Welle
        w = new World(Raided(1, 3, waves: 5)); w.Step(null); w.Wave = 4; Hasten(w, Ruse.Foot, 200); foreach (int x in new[] { -4, 0, 4 }) for (int i = 0; i < 6; i++) Meadow.Tough(w.AddUnit(Kind.Swordsman, 0, (w.KeepX + x + i % 3) * 1024, (w.KeepY - w.KeepR + 3 + i / 3) * 1024), 900); seen.Clear(); int silver = w.Players[0].Stock[3]; Run(w, 9000, () => w.Over, seen); Check(w.Over && w.WinnerTeam == 0 && w.WonBy == Triumph.Held && w.Survived == 5, "ist die letzte Welle abgewehrt, ist die Partie gewonnen"); Check(w.Players[0].Stock[3] > silver + 60, "für jede abgewehrte Welle gibt es Beute"); Check(w.WaveAt == 0 && w.Threats.Count == 0, "danach kommt niemand mehr");
        // Endlos
        w = new World(Raided(1, 3, waves: GameSetup.Endless)); w.Step(null); w.Wave = 24; Hasten(w, Ruse.Foot, 200); for (int i = 0; i < 20; i++) Meadow.Tough(w.AddUnit(Kind.Swordsman, 0, (w.KeepX - 5 + i % 10) * 1024, (w.KeepY - w.KeepR + 3 + i / 10) * 1024), 5000); Run(w, 9000, () => w.Survived == 25); Check(!w.Over && w.Survived == 25 && w.WaveAt > w.Tick && w.Threats.Count > 0, "ohne Ende geht es auch nach Welle 25 weiter");
        // Heerführer fällt: Die Seinen fliehen
        w = new World(Raided(1, 3, waves: 20)); w.Step(null); Hasten(w, Ruse.Host, 2600, 10); Run(w, 400, () => w.Bands.Count > 0); Run(w, 30); var band = w.Bands[0]; var chief = band.Men.First(u => u.Kind == Kind.Lord); int heads = band.Men.Count; chief.Hp = 0; w.Kill(chief, 0); seen.Clear(); Run(w, 60, null, seen); Check(seen.Any(e => e.Text != null && e.Text.Contains("Heerführer")) && heads > 10, "fällt der Heerführer, erfahren es alle"); Run(w, 2400); Check(band.Men.Count < heads / 2 && w.Survived == 10, $"und seine Leute laufen davon ({heads} waren es)");

        // Am Sammelplatz: Das Gerät steht vorn, und in den Türmen bleibt die Mannschaft, bis sie anlegen
        w = new World(Raided(1, 3, waves: 20)); w.Step(null); Hasten(w, Ruse.Host, 7000, 15); Run(w, 400, () => w.Bands.Count > 0); band = w.Bands[0]; var towers = band.Men.Where(u => u.Kind == Kind.SiegeTower).ToArray(); int aboard = towers.Sum(u => u.Crew.Count), rubbed = 0, checkedOn = 0;
        Run(w, 2500, () => { if (w.Tick % 10 == 0) foreach (var g in band.Men) if (g.Kind == Kind.Ram || g.Kind == Kind.SiegeTower) { checkedOn++; if (band.Men.Exists(u => u.Inside == 0 && (u.Def.Tags & Tag.Siege) == 0 && u.Kind != Kind.Lord && FMath.Dist(u.X, u.Y, g.X, g.Y) < 800)) rubbed++; } return band.Phase == Phase.Storm; });
        int Ahead(Entity u) => u.Y - w.Camps[band.Spot].Y * 1024; var line = band.Men.Where(u => u.Inside == 0 && u.IsMilitary && (u.Def.Tags & (Tag.Siege | Tag.Mounted)) == 0 && u.Kind != Kind.Lord).ToArray(); var gear = band.Men.Where(u => u.Kind == Kind.Ram || u.Kind == Kind.SiegeTower).ToArray();
        Check(band.Phase == Phase.Storm && towers.Length > 0 && aboard == towers.Length * 8 && towers.Sum(u => u.Crew.Count) == aboard, $"am Sammelplatz bleibt die Mannschaft in den Türmen ({aboard})"); Check(band.Side == 0 && gear.Length > 2 && gear.Min(Ahead) > line.Max(Ahead), "vorn stehen Rammböcke und Türme, dahinter das Fußvolk"); Check(gear.All(a => gear.All(b => a == b || FMath.Dist(a.X, a.Y, b.X, b.Y) > 2000)), "und kein Gerät steckt im anderen"); Check(rubbed * 20 < checkedOn, $"unterwegs fährt es nicht durchs eigene Fußvolk ({rubbed} von {checkedOn} Blicken)");
        int apart = 0; foreach (var map in new[] { MapType.Flusstal, MapType.Heide, MapType.Hochwald, MapType.Freiland }) for (int at = 0; at < 8; at++) { w = new World(Raided(1, 3, map)); w.Step(null); Hasten(w, Ruse.Foot, 250, 0, at); Run(w, 400, () => w.Bands.Count > 0); band = w.Bands[0]; Run(w, 2500, () => band.Phase != Phase.March); apart = Math.Max(apart, FMath.Dist((int)band.Men.Average(u => u.X), (int)band.Men.Average(u => u.Y), w.Camps[at].X * 1024 + 512, w.Camps[at].Y * 1024 + 512)); }
        Check(apart < 7 * 1024, $"auch ein kleiner Haufen tritt erst an, wenn er da ist (höchstens {apart / 1024.0:0.0} Felder daneben)");

        // Der Burgherr gehört allen
        w = new World(Raided(3, 5)); foreach (var p in w.Players.Where(p => p.Active && !p.Raider)) p.IsAi = false; w.Step(null); var lord = w.Lord; void Say(int p, Cmd c, int x, int y, int target = 0, int arg = 0, params int[] ids) => w.Execute(new Command { Type = c, Player = (byte)p, Ids = ids, X = x, Y = y, Target = target, Arg = (byte)arg });
        int bx = lord.X, by = lord.Y; Say(2, Cmd.Move, bx + 5 * 1024, by, 0, 0, lord.Id); Run(w, 200); Check(lord.X > bx + 4 * 1024, "jeder Mitspieler kann den Burgherrn führen"); Say(1, Cmd.Delete, 0, 0, 0, 0, lord.Id); Run(w, 10); Check(!lord.Dead, "aber niemand kann ihn entlassen"); var keep = w.Buildings.First(b => b.Kind == Kind.Fortress); Say(1, Cmd.Board, 0, 0, keep.Id, 0, lord.Id); Run(w, 400, () => lord.Inside != 0); Check(lord.Inside == keep.Id, "und jeder ihn in die Feste schicken"); lord.Hp = 100; Run(w, 1200); Check(lord.Hp > 125, $"drinnen erholt er sich ({lord.Hp} nach einer Minute)"); Say(2, Cmd.Unload, 0, 0, lord.Id, 0, keep.Id); Run(w, 40); Check(lord.Inside == 0, "heraus kann ihn auch jeder holen");
        // Türme und Festen der Verbündeten
        var bow = w.Units.First(u => u.Owner == 2 && u.Kind == Kind.Archer); if (keep.Owner == 2) bow = w.Units.First(u => u.Owner == 1 && u.Kind == Kind.Archer); Say(bow.Owner, Cmd.Board, 0, 0, keep.Id, 0, bow.Id); Run(w, 600, () => bow.Inside != 0); Check(bow.Inside == keep.Id && bow.Owner != keep.Owner, "Verbündete teilen sich die Feste"); int stranger = Enumerable.Range(0, 3).First(i => i != bow.Owner && i != keep.Owner); Say(stranger, Cmd.Unload, 0, 0, 0, 0, keep.Id); Run(w, 60); Check(bow.Inside != 0, "fremde Leute lassen sich nicht hinausschicken"); Say(bow.Owner, Cmd.Unload, 0, 0, 0, 0, keep.Id); Run(w, 60); Check(bow.Inside == 0, "die eigenen schon");

        // Nächste Welle rufen
        w = new World(Raided(2, 3)); w.Players[1].IsAi = false; w.Step(null); int due = w.WaveAt; Say(0, Cmd.Summon, 0, 0, 0, 1); Run(w, 60); Check(w.WaveAt == due && w.Players[0].Eager, "einer allein kann die nächste Welle nicht rufen, wenn der andere noch baut"); Say(0, Cmd.Summon, 0, 0, 0, 0); Run(w, 5); Check(!w.Players[0].Eager, "man kann es sich anders überlegen"); Say(0, Cmd.Summon, 0, 0, 0, 1); Say(1, Cmd.Summon, 0, 0, 0, 1); int was = w.Players[0].Stock[3]; Run(w, 40); Check(w.WaveAt < w.Tick + 13 * 20 && w.Players[0].Stock[3] > was + 200, $"wollen es beide, kommt sie sofort und bringt {w.Players[0].Stock[3] - was} Silber"); Run(w, 400); Check(w.Wave == 1 && !w.Players[0].Eager, "danach beginnt die Abstimmung von vorn"); int then = w.WaveAt; Say(0, Cmd.Summon, 0, 0, 0, 1); Say(1, Cmd.Summon, 0, 0, 0, 1); Run(w, 60); Check(w.Embattled && w.WaveAt == then && !w.Players[0].Eager, "solange noch Angreifer da sind, lässt sich keine weitere rufen"); foreach (var u in w.Units) if (u.Owner >= 0 && w.Players[u.Owner].Raider) u.Dead = true; Run(w, 60); then = w.WaveAt; Say(0, Cmd.Summon, 0, 0, 0, 1); Say(1, Cmd.Summon, 0, 0, 0, 1); Run(w, 40); Check(!w.Embattled && w.Survived == 1 && w.WaveAt < then, "ist sie abgewehrt, geht es wieder");
        w = new World(Raided(2, 3)); w.Step(null); Say(0, Cmd.Summon, 0, 0, 0, 1); Run(w, 40); Check(w.WaveAt < w.Tick + 13 * 20, "Computer als Mitspieler richten sich nach dem Menschen");

        // Einer gibt auf: Sein Besitz geht an die anderen
        w = new World(Raided(3, 5)); foreach (var p in w.Players.Where(p => p.Active && !p.Raider)) p.IsAi = false; w.Step(null); int walls = w.Buildings.Count, folk = w.Units.Count; var mine = w.Buildings.Where(b => b.Owner == 0).ToArray(); Say(0, Cmd.Resign, 0, 0); Run(w, 20); Check(w.Players[0].Defeated && !w.Over && w.Buildings.Count == walls && w.Units.Count == folk && mine.All(b => b.Owner == 1 || b.Owner == 2) && w.Lord != null && w.Lord.Owner != 0, "gibt einer auf, führen die anderen seine Leute und Bauten weiter"); Check(w.Players.Where(p => p.Active).All(p => p.Pop == w.Units.Where(u => u.Owner == p.Id).Sum(u => u.Def.Pop)), "die Einwohner sind richtig gezählt"); Say(1, Cmd.Resign, 0, 0); Say(2, Cmd.Resign, 0, 0); Run(w, 40); Check(w.Over && w.WinnerTeam != 0, "geben alle auf, ist die Burg verloren");

        // Beutezüge bekehren: Der Überläufer verlässt seinen Haufen
        w = new World(Raided(1, 3)); w.Step(null); Hasten(w, Ruse.Foot, 700); Run(w, 60); band = w.Bands[0]; heads = band.Men.Count; var turn = band.Men.First(u => u.Kind != Kind.Archer); var monk = Meadow.Tough(w.AddUnit(Kind.Healer, 0, turn.X + 3000, turn.Y + 3000)); Say(0, Cmd.Attack, 0, 0, turn.Id, 0, monk.Id); Run(w, 700, () => turn.Owner == 0); Check(turn.Owner == 0 && !turn.Dead, "auch Angreifer lassen sich bekehren"); Run(w, 20); Check(!band.Men.Contains(turn), "und gehören dann nicht mehr zu ihrem Haufen");

        // Zwei Rechner, dieselbe Partie
        var g1 = new World(Raided(3, 11, MapType.Hochwald, 20, 2)); var g2 = new World(Raided(3, 11, MapType.Hochwald, 20, 2)); foreach (var g in new[] { g1, g2 }) g.Players[0].IsAi = true; bool same = true; long worst = 0; var sw = System.Diagnostics.Stopwatch.StartNew(); while (g1.Tick < 27 * 1200 && !g1.Over && same) { g1.Events.Clear(); g2.Events.Clear(); long t0 = sw.ElapsedTicks; g1.Step(null); worst = Math.Max(worst, sw.ElapsedTicks - t0); g2.Step(null); if (g1.Tick % 20 == 0) same = g1.Checksum() == g2.Checksum(); }
        Check(same && g1.Wave >= 6, $"zwei Rechner bleiben über {g1.Tick / 1200} Minuten und {g1.Wave} Wellen gleich (längster Takt {worst * 1000.0 / System.Diagnostics.Stopwatch.Frequency:0} ms)");
    }

    /// <summary>Der Computer als Verteidiger: Allein hält er eine ordentliche Zahl von Wellen, schließt Breschen und bringt den Burgherrn in Sicherheit.</summary>
    static void RaidAiTests()
    {
        Console.WriteLine("Überfälle: Computer als Verteidiger"); var jobs = new (int Players, byte Fury, int Level, uint Seed, MapType Map, int Goal)[] { (1, 1, 2, 3, MapType.Flusstal, 10), (1, 1, 3, 10, MapType.Hochwald, 10), (1, 0, 1, 17, MapType.Heide, 8), (1, 2, 3, 24, MapType.Freiland, 6), (3, 1, 2, 5, MapType.Flusstal, 10), (5, 1, 2, 8, MapType.Heide, 8) }; var note = new string[jobs.Length]; var fine = new bool[jobs.Length];
        System.Threading.Tasks.Parallel.For(0, jobs.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
        {
            var j = jobs[i]; var s = Raided(j.Players, j.Seed, j.Map, (byte)j.Goal, j.Fury); for (int k = 0; k < j.Players; k++) { s.Slots[k].Type = SlotType.Ai; s.Slots[k].AiLevel = (byte)j.Level; } var w = new World(s); int walls = w.Buildings.Count(b => World.Rampart(b.Kind)), fell = 0, late = 0, safe = 0, hot = 0; double worst = 0; var watch = new System.Diagnostics.Stopwatch();
            while (!w.Over && w.Tick < 80 * 1200) { w.Events.Clear(); watch.Restart(); w.Step(null); worst = Math.Max(worst, watch.Elapsed.TotalMilliseconds); foreach (var e in w.Events) if (e.Type == Ev.Collapse) fell++; if (w.Bands.Count > 0 && w.Lord != null) { hot++; if (w.Lord.Inside != 0) safe++; } if (w.Bands.Count == 0 && w.WaveAt - w.Tick < 60 * 20 && w.Wave > 0) late = Math.Max(late, w.Breaches.Count); }
            fine[i] = w.Over && w.WonBy == Triumph.Held && safe * 10 > hot * 9; note[i] = $"{j.Players}× {Skill.Names[j.Level]} gegen {World.FuryNames[j.Fury]}, {j.Goal} Wellen: {(w.Over ? w.WonBy.ToString() : "offen")} in Welle {w.Wave} nach {w.Tick / 1200} min, Burgherr {safe * 100 / Math.Max(1, hot)} % der Kämpfe drinnen, höchstens {late} offene Stellen kurz vor der nächsten Welle, längster Takt {worst:0} ms";
        });
        for (int i = 0; i < jobs.Length; i++) Check(fine[i], note[i]);
    }
}
