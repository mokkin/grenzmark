using System;
using System.Diagnostics;
using Grenzmark.Sim;

static partial class Program
{
    static int failed;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "  ok      " : "  FEHLER  ") + what + (ok || Hint == null ? "" : Hint())); if (!ok) failed++; }
    /// <summary>Was bei einem Fehler zusätzlich gemeldet wird.</summary>
    static Func<string> Hint;

    public static GameSetup Setup(int players, uint seed, MapType map, byte level = 3)
    {
        var s = new GameSetup { Seed = seed, Map = map, Glory = true }; if (int.TryParse(Environment.GetEnvironmentVariable("REGELN"), out int rules)) s.Rules = rules; // zum Vergleich mit früheren Fassungen
        for (int i = 0; i < players; i++) s.Slots[i] = new Slot { Type = SlotType.Ai, Name = "KI " + (i + 1), Faction = (Faction)((i + seed) % 6), Team = (byte)i, AiLevel = level };
        return s;
    }

    static int Main(string[] args)
    {
        string only = args.Length > 0 ? args[0] : "";
        if (only == "" || only == "net") NetTests();
        if (only == "" || only == "netzsee") SeaNetTests();
        if (only == "" || only == "netzburg") RaidNetTests();
        if (only == "" || only == "fassungen") VersionTests();
        if (only == "" || only == "anhalten") HaltTests();
        if (only == "" || only == "fortsetzen") ResumeTests();
        if (only == "" || only == "zuschauer") WatchTests();
        if (only == "" || only == "nachfolge") HeirTests();
        if (only == "" || only == "ausfall") LossTests();
        if (only == "" || only == "ferne nachfolge") FarHeirTests();
        if (only == "" || only == "strecke") StrandTests();
        if (only == "" || only == "einladung") InviteTests();
        if (only == "" || only == "ferne") FarTests();
        if (only == "" || only == "vermittler") BrokerTests();
        if (only == "" || only == "landung") LandingTests();
        if (only == "" || only == "regeln") RuleTests();
        if (only == "" || only == "voelker") FolkTests();
        if (only == "" || only == "richtung") FacingTests();
        if (only == "" || only == "versorgung") SupplyTests();
        if (only == "" || only == "karten") SeaMapTests();
        if (only == "" || only == "schiffe") ShipTests();
        if (only == "" || only == "tiere") AnimalTests();
        if (only == "" || only == "figuren") FigureTests();
        if (only == "" || only == "haltung") PostureTests();
        if (only == "" || only == "bauten") BuildingTests();
        if (only == "" || only == "toene") ToneTests(args.Length > 1 ? args[1] : null);
        if (only == "" || only == "musik") SongTests();
        if (only == "" || only == "burg") CastleTests();
        if (only == "" || only == "belagerung") SiegeTests();
        if (only == "" || only == "wache") GuardTests();
        if (only == "" || only == "posten") PostTests();
        if (only == "" || only == "turmgang") KeepTests();
        if (only == "" || only == "ausguck") LookoutTests();
        if (only == "" || only == "ausbessern") RepairTests();
        if (only == "" || only == "kiposten") PostAiTests();
        if (only == "" || only == "glanz") GloryTests();
        if (only == "" || only == "burgkarten") KeepMapTests();
        if (only == "" || only == "ueberfaelle") RaidTests();
        if (only == "" || only == "kiueberfall") RaidAiTests();
        if (only == "" || only == "burgband") RaidTapeTests();
        if (only == "" || only == "bekehren") FaithTests();
        if (only == "" || only == "glocke") BellTests();
        if (only == "" || only == "zeichen") SignalTests();
        if (only == "" || only == "formation") SquadTests();
        if (only == "" || only == "kette") ErrandTests();
        if (only == "" || only == "band") SnapshotTests();
        if (only == "" || only == "wiedergabe") TapeTests();
        if (only == "" || only.StartsWith("kiglanz")) AiGloryTests(only.Length > 7 ? int.Parse(only[7..]) - 1 : -1);
        if (only == "" || only == "kisturm") AiSiegeTests();
        if (only == "" || only.StartsWith("kivolk")) AiFolkTests(only.Length > 6 ? only[6] - '1' : -1);
        if (only == "" || only.StartsWith("kiburg")) AiCastleTests(only.Length > 6 ? only[6] - '1' : -1);
        if (only == "" || only.StartsWith("kisee")) AiSeaTests(only.Length > 5 ? only[5] - '1' : -1);
        if (only == "" || only.StartsWith("stufen")) SkillTests(only.Length > 6 ? only[6] - '1' : -1);
        if (only == "burgkarte") { Console.Write(Chart(new World(Raided(int.Parse(args[1]), uint.Parse(args[2]), (MapType)int.Parse(args[3]))))); return 0; }
        if (only == "ueberfall") { RaidLog(int.Parse(args[1]), uint.Parse(args[2]), (MapType)int.Parse(args[3]), byte.Parse(args[4]), int.Parse(args[5]), args.Length > 6 ? int.Parse(args[6]) : 10); return 0; }
        if (only == "wellen") { RaidBench(int.Parse(args[1]), byte.Parse(args[2]), int.Parse(args[3]), int.Parse(args[4])); return 0; }
        if (only == "sturm") { StormLog((Ruse)int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3]), args.Length > 4 ? int.Parse(args[4]) : 10, args.Length > 5 ? int.Parse(args[5]) : 0); return 0; }
        if (only == "voelkerkampf") { Contest(args.Length > 1 ? int.Parse(args[1]) : 2, args.Length > 2 ? int.Parse(args[2]) : -1); return 0; }
        if (only == "gegenstelle") return Remote(args);
        if (only == "messen") { Measure(args.Length > 1 ? int.Parse(args[1]) : 1200); return 0; }
        if (only == "duell") { DuelLog(int.Parse(args[1]), int.Parse(args[2]), int.Parse(args[3])); return 0; }
        if (only == "" || only.StartsWith("sim")) SimTests(only.Length > 3 ? int.Parse(only.Substring(3)) - 1 : -1);
        Console.WriteLine(failed == 0 ? "ALLE TESTS BESTANDEN" : failed + " TEST(S) FEHLGESCHLAGEN");
        return failed == 0 ? 0 : 1;
    }

    static void SimTests(int pick)
    {
        int index = 0;
        foreach (var (n, seed, map) in new[] { (2, 1u, MapType.Flusstal), (2, 7u, MapType.Heide), (3, 5u, MapType.Hochwald), (4, 9u, MapType.Flusstal), (4, 23u, MapType.Hochwald), (6, 4u, MapType.Freiland), (8, 11u, MapType.Freiland), (2, 3u, MapType.Inseln), (4, 6u, MapType.Kueste), (4, 8u, MapType.Binnenmeer), (3, 2u, MapType.Inseln) })
        {
            if (pick >= 0 && index++ != pick) continue;
            var a = new World(Setup(n, seed, map)); var b = new World(Setup(n, seed, map));
            var sw = Stopwatch.StartNew(); long worst = 0; int effort = 0;
            bool same = true; var seen = new System.Collections.Generic.SortedSet<Kind>();
            Console.WriteLine($"Partie: {n} KI, Karte {map}, Seed {seed}, {a.Nodes.Count} Vorkommen");
            while (!a.Over && a.Tick < 20 * 60 * 60)
            {
                // Der kürzere von zwei gleichen Takten zählt, sonst mäße man vor allem Pausen des Rechners
                long t0 = sw.ElapsedTicks; a.Step(null); long t1 = sw.ElapsedTicks; b.Step(null); worst = Math.Max(worst, Math.Min(t1 - t0, sw.ElapsedTicks - t1)); a.Events.Clear(); b.Events.Clear(); effort = Math.Max(effort, a.Paths.Effort + a.Seaways.Effort);
                if (a.Tick % 100 == 0 && a.Checksum() != b.Checksum()) { same = false; break; }
                foreach (var u in a.Units) seen.Add(u.Kind);
                if (a.Tick % 6000 == 0 && Environment.GetEnvironmentVariable("LAUT") != null)
                {
                    foreach (var p in a.Players) if (p.Active)
                        {
                            int wk = 0, idle = 0, ar = 0, fish = 0, ferry = 0, ships = 0; foreach (var u in a.Units) if (u.Owner == p.Id) { if (u.Kind == Kind.Settler) { wk++; if (u.Order == Order.Idle) idle++; } else if (u.IsShip) { if (u.Kind == Kind.FishingBoat) fish++; else if (u.Kind == Kind.Ferry) ferry++; else ships++; ar += u.Crew == null ? 0 : u.Crew.Count; } else ar++; }
                            int bl = 0; foreach (var x in a.Buildings) if (x.Owner == p.Id) bl++;
                            int wl = 0, gt = 0, st = 0, ba = 0, br = 0, up = 0; foreach (var x in a.Buildings) if (x.Owner == p.Id && x.Built) { if (x.Kind == Kind.Wall || x.Kind == Kind.Palisade) wl++; else if (x.Kind == Kind.Gate) gt++; else if (x.Kind == Kind.Stair) st++; else if (x.Kind == Kind.Bastion) ba++; else if (x.Kind == Kind.Brazier) br++; } foreach (var u in a.Units) if (u.Owner == p.Id && u.Up) up++;
                            if (a.Setup.Maritime) Console.WriteLine($"   {a.Tick / 1200,2} min {p.Name} {a.Report(p.Id)}"); Console.WriteLine($"   {a.Tick / 1200,2} min {p.Name} Ep{p.Era} Siedler {wk} (untätig {idle}) Armee {ar} Kähne {fish}/{ferry} Flotte {ships} Geb {bl} Pop {p.Pop}/{p.PopCap} [{string.Join(",", p.Stock)}] Stimmung {p.Mood} Steuern {p.Tax} Brot {p.Loaf} Bier {p.Merry} K{p.Kills} P{a.TeamPoints[p.Team]} Mauer {wl} Tore {gt} Treppen {st} Bastionen {ba} Körbe {br} oben {up}");
                        }
                }
            }
            Check(same, $"deterministisch über {a.Tick} Ticks");
            Console.WriteLine("   Einheiten: " + string.Join(", ", seen));
            int e3 = 0, forts = 0, powder = 0; foreach (var p in a.Players) if (p.Active) { if (p.Era == 3) e3++; if (p.Has(Tech.Powder)) powder++; } foreach (var x in a.Buildings) if (x.Kind == Kind.Fortress) forts++;
            Console.WriteLine($"   Epoche Reich: {e3}, Schießpulver: {powder}, Festen am Ende: {forts}, Tiere übrig: {a.Animals.Count}");
            Check(a.Over, $"Sieger Team {a.WinnerTeam} nach {a.Tick / 1200.0:F1} min");
            Console.WriteLine($"   {sw.Elapsed.TotalMilliseconds / a.Tick / 2:F3} ms/Tick, längster {worst * 1000.0 / Stopwatch.Frequency:F1} ms, größter Aufwand der Wegsuche {effort} Felder");
            Check(effort < 30000 + 5 * a.Size * a.Size, "Wegsuche hält ihr Maß je Takt ein");
        }
    }
}
