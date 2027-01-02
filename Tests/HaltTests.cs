using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Grenzmark.Net;
using Grenzmark.Sim;

/// <summary>Anhalten, Abriss und Rückkehr, Fortsetzen eines Spielstands und Zuschauer.</summary>
static partial class Program
{
    /// <summary>Eine Netzpartie mit mehreren Rechnern in einem Programm. Vergleicht nebenher alle Welten.</summary>
    sealed class Table : IDisposable
    {
        public GameServer Server; public readonly List<GameClient> All = new List<GameClient>(); readonly Dictionary<int, uint> sums = new Dictionary<int, uint>(); public int Compared; public string Odd = ""; public readonly List<string> News = new List<string>(); readonly Random dice = new Random(3);
        /// <summary>Alle spielen wild drauflos.</summary>
        public bool Wild;
        public Table(GameSetup s, params string[] guests) : this(new GameServer(s, "Test", true, 0), 1, null) { foreach (string g in guests) Join(g, (ulong)All.Count + 1); Until(() => All.TrueForAll(c => c.State == ClientState.Lobby && c.Setup != null)); }
        public Table(GameServer server, ulong host, SaveGame save, string name = "Gastgeber") { Server = server; Hint = Report; Watch(new GameClient("127.0.0.1", server.Port, name, server.HostToken, save) { Id = host, Server = server }); Until(() => Host.State != ClientState.Connecting); }
        /// <summary>Jemand, der gerade allein dasteht.</summary>
        public Table(GameClient lone) { Server = lone.Server; All.Add(lone); }
        public GameClient Host => All[0]; public GameClient this[string name] => All.Last(c => c.Slot >= 0 && c.Setup.Slots[c.Slot].Name == name);
        public GameClient Join(string name, ulong id = 0, bool watch = false, SaveGame known = null) { var c = Watch(new GameClient("127.0.0.1", Server.Port, name, "", known) { Id = id, Watch = watch }); Until(() => c.State != ClientState.Connecting); return c; }
        public GameClient Watch(GameClient c)
        {
            All.Add(c); c.Ticked += () => { var w = c.World; if (c == All[0] || All[0].State != ClientState.Running) foreach (var e in w.Events) if (e.Type == Ev.Info && e.Text != null) News.Add(e.Text); if (w.Tick % 20 != 0) return; uint s = w.Checksum(); lock (sums) { if (!sums.TryGetValue(w.Tick, out uint o)) sums[w.Tick] = s; else { Compared++; if (o != s && Odd == "") Odd = $"Takt {w.Tick} bei {(c.Slot < 0 ? "Zuschauer" : c.Setup.Slots[c.Slot].Name)}"; } } }; return c;
        }
        public bool Until(Func<bool> f, int ms = 8000, double dt = .05)
        {
            long t = Environment.TickCount64; int k = 0; while (!f()) { if (Environment.TickCount64 - t > ms) return false; if (Wild && k++ % 9 == 0) foreach (var c in All) if (c.State == ClientState.Running && !c.CatchingUp && c.Slot >= 0 && !c.World.Players[c.Slot].Defeated) foreach (var o in Whims(c.World, c.Slot, dice)) c.Issue(o); foreach (var c in All.ToArray()) { long u = Environment.TickCount64; c.Update(dt); u = Environment.TickCount64 - u; if (u > 200) Console.WriteLine($"  Bild von {u} ms auf Platz {c.Slot}"); } Thread.Sleep(1); } return true;
        }
        /// <summary>Lässt die Partie so viele Takte weiterlaufen.</summary>
        public bool Run(int ticks, int ms = 15000) { int to = All.Max(c => c.World?.Tick ?? 0) + ticks; return Until(() => All.TrueForAll(c => c.State == ClientState.Running && c.World.Tick >= to), ms); }
        public bool Start() { foreach (var c in All) if (!c.IsHost && c.Slot >= 0) c.SetReady(true); Until(() => All.TrueForAll(c => c.IsHost || c.Slot < 0 || Host.Ready[c.Slot])); Host.StartGame(); return Until(() => All.TrueForAll(c => c.State == ClientState.Running)); }
        public bool Ai(int slot) => All.TrueForAll(c => c.World.Players[slot].IsAi); public bool Equal => Odd == "" && Compared > 0 && All.TrueForAll(c => !c.Desync);
        /// <summary>Steht die Partie eine Weile lang?</summary>
        public bool Still(int ms = 400) { Until(() => false, 250); var at = All.ConvertAll(c => c.World.Tick); Until(() => false, ms); return All.Select(c => c.World.Tick).SequenceEqual(at) && at.Distinct().Count() == 1; }
        /// <summary>Lagebericht für Fehlermeldungen.</summary>
        public string Report() => string.Concat(All.Select(c => $"\n    Platz {c.Slot}: {c.State} {c.Error}{(c.IsHost ? " Gastgeber" : "")}{(c.Server != null ? $" führt Rang {c.Server.Rank}" : "")}{(c.Seeking ? $" sucht seit {c.SeekSeconds} s" : "")}{(c.CatchingUp ? " holt nach" : "")} {c.Halted} fehlt {c.Missing} Takt {c.World?.Tick} Vorrat {c.BehindTurns} Plätze {string.Join("", c.Seats.Select(s => (int)s))}"));
        /// <summary>Jemand verschwindet ohne Abschied; oder mit einem.</summary>
        public void Crash(GameClient c) { All.Remove(c); c.Cut(); } public void Leave(GameClient c) { All.Remove(c); c.Dispose(); }
        public void Dispose() { foreach (var c in All) c.Dispose(); Server?.Dispose(); Hint = null; }
    }
    static GameSetup Circle(int humans, int computers, uint seed = 41, bool raid = false)
    {
        var s = Setup(humans + computers, seed, MapType.Heide); s.PointLimit = 0; for (int i = 0; i < humans; i++) s.Slots[i].Type = i == 0 ? SlotType.Human : SlotType.Open; if (raid) { s.Waves = 20; s.Fury = 0; } return s;
    }

    static void HaltTests()
    {
        Console.WriteLine("Netzpartien anhalten"); GameServer.Count = 700; GameServer.Patient = 2500;
        using (var t = new Table(Circle(3, 1), "Anna", "Bo"))
        {
            t.Wild = true; Check(t.Start() && t.Run(200), "Partie zu dritt läuft"); var anna = t["Anna"]; var bo = t["Bo"]; anna.Pause(true); Check(t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.Asked && c.HaltedBy == anna.Slot && c.GoesIn < 0), 1000), "eine hält an, alle sehen, wer"); Check(t.Still(), $"die Partie steht bei allen im selben Takt ({string.Join("/", t.All.ConvertAll(c => c.World.Tick))})");
            t.Wild = false; var man = bo.World.Units.Find(u => u.Owner == bo.Slot && u.Kind == Kind.Settler); bo.Issue(new Command { Type = Cmd.Move, Ids = new[] { man.Id }, X = 41000, Y = 42000 }); t.Until(() => false, 200); bo.Pause(false); Check(t.Until(() => t.All.TrueForAll(c => c.GoesIn > 0), 1000) && t.Still(250), "ein anderer lässt weiterspielen: erst zählt es herunter"); anna.Pause(true); Check(t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.Asked && c.GoesIn < 0), 1000) && t.Still(700), "wer noch nicht so weit ist, hält dabei wieder an"); t.Host.Pause(false); t.Until(() => bo.GoesIn > 0, 1000); bo.Pause(true); Check(t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.Asked && c.GoesIn < 0 && c.HaltedBy == bo.Slot), 1000), "und alle sehen, wer noch warten will");
            anna.Pause(false); Check(t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.None), 2000) && t.Until(() => t.All.TrueForAll(c => c.World.Get(man.Id) is var u && (u == null || u.DestX == 41000 && u.DestY == 42000)), 3000), "danach gilt auch, was in der Pause befohlen wurde"); t.Wild = true; Check(t.Run(300) && t.Equal, $"und alle bleiben gleich ({t.Compared} Vergleiche)" + t.Odd);
            t.Wild = false; for (int i = 1; i < GameServer.MostHalts; i++) { anna.Pause(true); t.Until(() => anna.Halted == Halt.Asked, 1000); anna.Pause(false); t.Until(() => anna.Halted == Halt.None, 2000); } anna.Chat.Clear(); anna.Pause(true); Check(t.Until(() => anna.Chat.Count > 0, 1000) && anna.Halted == Halt.None && anna.Chat[0].slot == 255, "in einer freien Partie höchstens fünfmal"); bo.Pause(true); Check(t.Until(() => bo.Halted == Halt.Asked, 1000), "die anderen dürfen noch"); bo.Pause(false); t.Until(() => bo.Halted == Halt.None, 2000);

            Console.WriteLine("Netzpartien: Verbindung abgerissen"); t.Wild = true; t.Run(100); int slot = bo.Slot; t.News.Clear(); t.Crash(bo); Check(t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.Lost && c.Missing == 1 << slot && c.WaitsFor > 0 && c.Seats[slot] == Seat.Away), 2000) && t.Still(300), "reißt eine Verbindung ab, wartet die Partie"); Check(!t.Host.World.Players[slot].IsAi, "der Computer übernimmt noch nicht");
            bo = t.Join("Bo", 3); Check(t.Until(() => t.All.TrueForAll(c => c.State == ClientState.Running && !c.CatchingUp && c.Halted == Halt.None && c.Seats[slot] == Seat.Here), 6000) && bo.Slot == slot, "kommt er zurück, sitzt er auf seinem Platz, und es geht von selbst weiter"); Check(t.Run(300) && !t.News.Any() && !t.Host.World.Players[slot].IsAi && t.Equal, $"ohne dass der Computer dazwischenkam ({t.Compared} Vergleiche)" + t.Odd);
            t.Crash(bo); t.Until(() => anna.Halted == Halt.Lost, 2000); anna.Pause(false); Check(t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.None), 1500) && t.Run(100) && t.Ai(slot) && t.News.Contains("Bo hat die Verbindung verloren. Der Computer übernimmt."), "die anderen können auch ohne ihn weiterspielen"); t.News.Clear();
            var stranger = t.Join("Cleo", 9); Check(t.Until(() => stranger.State == ClientState.Running && !stranger.CatchingUp, 6000) && stranger.Slot == 3 && t.Run(60) && t.News.Contains("Cleo steigt in die Partie ein."), "eine Fremde bekommt den Platz, den immer der Computer führte"); t.News.Clear(); var again = t.Join("Bo", 3); Check(t.Until(() => again.State == ClientState.Running && !again.CatchingUp, 6000) && again.Slot == slot && t.Run(60) && t.News.Contains("Bo ist zurück.") && !t.Host.World.Players[slot].IsAi, "seiner ist noch für ihn frei"); t.News.Clear();
            t.Crash(again); int wait = Environment.TickCount; Check(t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.Lost), 2000) && t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.None), 6000) && Environment.TickCount - wait > 2500 && t.Run(60) && t.Ai(slot), "kommt er nicht, geht es nach einer Weile ohne ihn weiter"); t.News.Clear();
            again = t.Join("Bo", 3); t.Until(() => again.State == ClientState.Running && !again.CatchingUp && t.Host.Seats[slot] == Seat.Here, 6000); t.Crash(again); t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.Lost), 2000); anna.Pause(true);
            Check(t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.Asked && c.HaltedBy == anna.Slot && c.WaitsFor < 0 && c.Missing == 1 << slot), 1000) && t.Still(3000), "wer länger warten will, hält die Partie an, bis jemand weiterspielen lässt"); again = t.Join("Bo", 3); Check(t.Until(() => t.All.TrueForAll(c => c.State == ClientState.Running && !c.CatchingUp && c.Missing == 0), 6000) && again.Slot == slot && t.Still() && anna.Halted == Halt.Asked, "auch wenn der Fehlende inzwischen wieder da ist");
            anna.Pause(false); Check(t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.None), 2000) && t.Run(60) && !t.Ai(slot), "dann spielt er weiter mit"); t.Leave(again); t.Run(60); t.News.Clear();
            int gone = stranger.Slot; t.Leave(stranger); Check(!t.Until(() => anna.Halted != Halt.None, 500) && t.Run(60) && t.Ai(gone) && t.News.Contains("Cleo ist gegangen. Der Computer übernimmt."), "wer sich verabschiedet, auf den wartet niemand"); Check(t.Run(200) && t.Equal, $"alle Welten gleich ({t.Compared} Vergleiche)" + t.Odd);

            Console.WriteLine("Netzpartien: kurzer Abriss, das Programm läuft weiter"); int leaps = anna.Leaps, turns = 0; anna.Turned += _ => turns++; anna.Cut(false); Check(t.Until(() => t.Host.Halted == Halt.Lost, 2000) && t.Until(() => anna.State == ClientState.Running && !anna.CatchingUp && t.All.TrueForAll(c => c.Halted == Halt.None), 6000), "sie findet von selbst zurück " + anna.Error); int at = anna.World.Tick; Check(anna.Leaps == leaps && t.Run(200) && t.Equal && !anna.World.Players[anna.Slot].IsAi, $"mit derselben Welt, ohne neu zu laden ({t.Compared} Vergleiche)" + t.Odd);
            Console.WriteLine("Netzpartien: ein Rechner schweigt"); t.All.Remove(anna); wait = Environment.TickCount; Check(t.Until(() => t.Host.Halted == Halt.Lost, 15000) && Environment.TickCount - wait > 7000 && Environment.TickCount - wait < 13000, $"nach {(Environment.TickCount - wait) / 1000.0:0.0} s gilt er als verloren"); t.All.Add(anna); Check(t.Until(() => anna.State == ClientState.Running && !anna.CatchingUp && t.All.TrueForAll(c => c.Halted == Halt.None), 8000) && t.Run(100) && t.Equal, "wacht er auf, ist er gleich wieder dabei " + anna.Error + t.Odd);
        }
        using (var t = new Table(Circle(2, 1, 12, true), "Anna")) { Check(t.Start() && t.Run(60), "Überfälle zu zweit"); var anna = t["Anna"]; bool all = true; for (int i = 0; i < 7; i++) { anna.Pause(true); all &= t.Until(() => t.Host.Halted == Halt.Asked, 1000); t.Host.Pause(false); all &= t.Until(() => anna.Halted == Halt.None, 2000); } Check(all && t.Run(60) && t.Equal, "im Überfallmodus so oft man will"); }
        GameServer.Count = 3000; GameServer.Patient = 30000;
    }

    static void ResumeTests()
    {
        Console.WriteLine("Netzpartien fortsetzen"); GameServer.Count = 500; byte[] file, theirs; int cut; uint want; var seats = new Dictionary<string, int>();
        using (var t = new Table(Circle(3, 2), "Anna", "Bo"))
        {
            t.Wild = true; t.Start(); t.Run(1200); var bo = t["Bo"]; foreach (var c in t.All) seats[c.Setup.Slots[c.Slot].Name] = c.Slot; t.Host.Pause(true); t.Until(() => bo.Halted == Halt.Asked, 1000); t.Still(); var ms = new MemoryStream(); t.Host.Save().Write(ms); file = ms.ToArray(); ms = new MemoryStream(); bo.Save().Write(ms); theirs = ms.ToArray(); cut = t.Host.World.Tick; want = t.Host.World.Checksum();
        }
        SaveGame Read(byte[] d) => SaveGame.Read(new MemoryStream(d)); var save = Read(file); var other = Read(theirs); Check(save.Net && save.Marks.Count(m => m != 0) == 3 && save.Marks.Distinct().Count() == 4 && other.Marks.SequenceEqual(save.Marks) && other.Slot == seats["Bo"] && other.Turns.Count == save.Turns.Count, "jeder kann speichern, und im Spielstand steht, wer wo saß");
        // Die Gäste kommen in anderer Reihenfolge und unter anderem Namen
        using (var t = new Table(new GameServer(save, "Test", true, 0), 1, save))
        {
            Check(t.Until(() => t.Host.State == ClientState.Running && !t.Host.CatchingUp && t.Host.Halted == Halt.Gather, 15000) && t.Host.Slot == seats["Gastgeber"] && t.Host.World.Tick == cut && t.Host.World.Checksum() == want, "der Gastgeber hat denselben Stand und wartet"); Check(t.Host.Seats[seats["Anna"]] == Seat.Away && t.Host.Seats[seats["Bo"]] == Seat.Away && t.Host.Seats[3] == Seat.Nobody, "er sieht, wer noch fehlt");
            var bo = t.Join("Bo der Große", 3); var stranger = t.Join("Dora", 77); var anna = t.Join("Anna", 2); Check(t.Until(() => t.All.TrueForAll(c => c.State == ClientState.Running && !c.CatchingUp && c.Seats[bo.Slot] == Seat.Here && c.Seats[anna.Slot] == Seat.Here), 15000) && bo.Slot == seats["Bo"] && anna.Slot == seats["Anna"] && stranger.Slot >= 3, "jeder sitzt wieder auf seinem Platz, eine Neue auf dem eines Computers");
            Check(t.All.TrueForAll(c => c.World.Players[bo.Slot].Name == "Bo der Große" && c.World.Checksum() == want) && t.Still(), "alle haben denselben Stand"); anna.Pause(false); Check(!t.Until(() => t.Host.GoesIn >= 0, 400), "weiter geht es erst, wenn der Gastgeber will"); t.Wild = true; t.News.Clear(); t.Host.Pause(false); Check(t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.None), 2000) && t.Run(400) && t.Equal, $"und dann für alle gleich ({t.Compared} Vergleiche)" + t.Odd); Check(t.News.Count == 1 && t.News[0] == "Dora steigt in die Partie ein.", "ohne dass ein Platz zwischendurch den Besitzer wechselte: " + string.Join(" ", t.News));
        }
        // Einer fehlt, der Rechner eines anderen ist neu, und zwei tauschen die Plätze
        save = Read(theirs); using (var t = new Table(new GameServer(save, "Test", true, 0), 3, save, "Bo"))
        {
            t.Until(() => t.Host.State == ClientState.Running && !t.Host.CatchingUp, 15000); Check(t.Host.Slot == seats["Bo"], "auch ein früherer Gast kann sie als Gastgeber fortsetzen"); var anna = t.Join("Anna", 55); Check(t.Until(() => anna.State == ClientState.Running && !anna.CatchingUp, 15000) && anna.Slot == seats["Anna"], "auf einem neuen Rechner hilft der Name"); int to = seats["Gastgeber"]; anna.Sit(to); Check(t.Until(() => anna.Slot == to && !anna.CatchingUp && t.Host.Seats[to] == Seat.Here && t.Host.Seats[seats["Anna"]] == Seat.Away, 3000) && t.Host.World.Players[to].Name == "Anna" && t.Host.World.Players[seats["Anna"]].Name == "Anna", "beim Sammeln lassen sich Plätze tauschen");
            t.News.Clear(); t.Host.Pause(false); t.Wild = true; Check(t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.None), 2000) && t.Run(300) && t.Equal && t.Ai(seats["Anna"]) && !anna.World.Players[to].IsAi && t.News.Contains("Ab hier führt der Computer die Leute von Anna."), $"wer fehlt, den vertritt der Computer ({t.Compared} Vergleiche) " + string.Join(" ", t.News) + t.Odd);
            // Auch wer erst später kommt, findet seinen Platz
            var late = t.Join("Gastgeber", 1); Check(t.Until(() => late.State == ClientState.Running && !late.CatchingUp, 15000) && t.Run(100) && t.Equal, "später kommt noch jemand dazu " + late.Error + t.Odd);
        }
        // Stand nach alten Regeln
        { var g = new SaveGame { Setup = Setup(3, 8, MapType.Heide) }; g.Setup.Rules = 5; g.Setup.Slots[0].Type = SlotType.Human; var w = new World(g.Setup); var d = new Random(6); while (w.Tick < 3000) { var turn = Whims(w, 0, d); g.Turns.Add(turn); w.Step(turn); w.Step(null); w.Events.Clear(); } var ms = new MemoryStream(); g.Write(ms); var back = Read(ms.ToArray()); w.Step(new List<Command> { new Command { Type = Cmd.Renew, Arg = GameSetup.Latest } }); w.Step(null); using (var t = new Table(new GameServer(back, "Alt", true, 0), 1, back)) { var guest = t.Join("Anna", 2); Check(t.Until(() => t.All.TrueForAll(c => c.State == ClientState.Running && !c.CatchingUp), 15000) && guest.World.Setup.Rules == 5 && guest.World.Rules == GameSetup.Latest && guest.World.Checksum() == w.Checksum() && !back.Net, "ein alter Spielstand von allein wird zur Netzpartie und geht nach den heutigen Regeln weiter"); t.Host.Pause(false); t.Wild = true; Check(t.Until(() => guest.Halted == Halt.None, 2000) && t.Run(300) && t.Equal && !guest.World.Players[guest.Slot].IsAi, $"und läuft zu zweit weiter ({t.Compared} Vergleiche)" + t.Odd); } }
        GameServer.Count = 3000;
    }

    static void WatchTests()
    {
        Console.WriteLine("Zuschauer"); GameServer.Count = 300; var setup = Circle(3, 2); setup.Slots[1].Team = 0;
        using (var t = new Table(setup, "Anna", "Bo"))
        {
            var anna = t["Anna"]; var bo = t["Bo"]; var eva = t.Join("Eva", 20, true); Check(eva.State == ClientState.Lobby && eva.Slot < 0 && eva.Spectating && t.Until(() => t.All.TrueForAll(c => c.Audience.SequenceEqual(new[] { "Eva" })), 2000), "sitzt mit im Warteraum, und alle wissen es"); t.Host.Configure(t.Host.Setup, Eyes.None); t.Until(() => eva.Eyes == Eyes.None, 1000); var no = t.Join("Fritz", 21, true); Check(t.Until(() => no.State == ClientState.Failed, 2000) && no.Error.Contains("keine Zuschauer"), "der Gastgeber kann es verbieten"); t.All.Remove(no); t.Host.Configure(t.Host.Setup, Eyes.Live); t.Until(() => eva.Eyes == Eyes.Live, 1000);
            int seat = bo.Slot; bo.Switch(true); Check(t.Until(() => bo.Spectating && t.Host.Audience.Length == 2 && t.Host.Setup.Slots[seat].Type == SlotType.Open, 2000), "ein Mitspieler setzt sich auf die Bank"); eva.Switch(false); Check(t.Until(() => eva.Slot == seat && t.Host.Setup.Slots[seat].Name == "Eva", 2000), "dafür spielt eine andere mit"); eva.Switch(true); t.Until(() => eva.Spectating, 1000); bo.Switch(false); t.Until(() => bo.Slot == seat && t.Host.Setup.Slots[seat].Name == "Bo", 1000);
            t.Wild = true; Check(t.Start() && t.Run(400) && eva.World != null && eva.Slot < 0 && t.Equal, $"die Zuschauerin sieht dieselbe Welt ({t.Compared} Vergleiche) {t.Odd}"); foreach (var c in t.All) c.Chat.Clear(); eva.Issue(new Command { Type = Cmd.Resign }); eva.Say("Achtung!"); var kai = t.Join("Kai", 22, true); Check(t.Until(() => kai.State == ClientState.Running && !kai.CatchingUp, 6000) && t.Run(100) && t.Equal, "ein zweiter kommt mitten in der Partie dazu " + kai.Error + t.Odd);
            kai.Say("Pst"); Check(t.Until(() => eva.Chat.Exists(c => c.text == "Pst" && c.slot == 254 && c.name == "Kai"), 1000) && !anna.Chat.Exists(c => c.slot == 254) && eva.Chat.Exists(c => c.text == "Achtung!"), "in einer freien Partie hören sich Zuschauer nur untereinander"); anna.Say("Hallo"); anna.Say("Geheim", true); Check(t.Until(() => t.All.TrueForAll(c => c.Chat.Exists(x => x.text == "Hallo" && x.to == 0)) && t.Host.Chat.Exists(c => c.text == "Geheim" && c.to == 1), 1000) && !t.Until(() => bo.Chat.Exists(c => c.text == "Geheim") || eva.Chat.Exists(c => c.text == "Geheim"), 200), "was nur für die eigene Seite ist, bleibt dort");
            eva.Pause(true); Check(!t.Until(() => t.Host.Halted != Halt.None, 300), "anhalten dürfen nur Mitspieler"); kai.Switch(false); Check(t.Until(() => kai.Slot >= 3 && !kai.CatchingUp && !t.Host.World.Players[kai.Slot].IsAi, 6000) && t.Run(100) && t.Equal, "ein Zuschauer löst einen Computer ab " + t.Odd); t.Leave(eva); Check(t.Until(() => t.Host.Audience.Length == 0, 2000) && t.Host.Halted == Halt.None && t.Run(60), "geht eine Zuschauerin, läuft alles weiter");
        }
        // Mit Rückstand: aus einem Stand, der schon weit genug ist
        var g = new SaveGame { Setup = Setup(3, 8, MapType.Heide) }; g.Setup.Slots[0].Type = SlotType.Human; for (int i = 0; i < GameServer.Lag + 300; i++) g.Turns.Add(new List<Command>());
        using (var t = new Table(new GameServer(g, "Test", true, 0), 1, g))
        {
            t.Until(() => t.Host.State == ClientState.Running && !t.Host.CatchingUp, 20000); t.Host.Pause(false); t.Until(() => t.Host.Halted == Halt.None, 1000); var kai = t.Join("Kai", 22, true); int Behind() => t.Host.World.Tick / 2 - kai.World.Tick / 2; Check(t.Until(() => kai.State == ClientState.Running && !kai.CatchingUp, 20000) && t.Until(() => t.Host.World.Tick > 3400, 9000) && Behind() >= GameServer.Lag - 5 && Behind() < GameServer.Lag + 40 && kai.World.Tick > 700, $"mit zwei Minuten Rückstand: Takt {kai.World.Tick} gegen {t.Host.World.Tick}, noch {kai.BehindTurns} Runden Vorrat"); Check(t.Equal, "ansonsten dieselbe Partie " + t.Odd);
            var foe = t.Host.World; for (int i = 1; i < 3; i++) t.Host.World.Players[i].Defeated = false; t.Host.Issue(new Command { Type = Cmd.Resign }); int left = kai.World.Tick; Check(t.Until(() => t.Host.World.Players[0].Defeated, 3000) && !kai.World.Players[0].Defeated, "das Ende sieht er erst später");
        }
        GameServer.Count = 3000;
    }
}
