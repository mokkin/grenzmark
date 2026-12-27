using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Grenzmark.Net;
using Grenzmark.Sim;

/// <summary>Überfallmodus über das Netz, als Spielstand, als Zwischenstand und als Aufzeichnung.</summary>
static partial class Program
{
    static List<Entity> Raiders(World w) => w.Units.FindAll(u => u.Owner >= 0 && w.Players[u.Owner].Raider && u.Inside == 0);
    /// <summary>Wirre Befehle eines Verteidigers: Glocke, nächste Welle, Besatzungen, Bekehren, Ausfälle, dazu Unsinn, den ein fremdes Programm schicken könnte. Der Burgherr bleibt in der Feste.</summary>
    static void KeepOrders(World w, int slot, Random rnd, Action<Command> issue)
    {
        const int F = 1024; var mine = w.Units.FindAll(u => u.Owner == slot && u.Inside == 0 && u.Kind != Kind.Lord); var homes = w.Buildings.FindAll(b => b.Owner == slot && b.Built); if (homes.Count == 0) return; var foes = Raiders(w); var me = w.Players[slot];
        T One<T>(List<T> l) => l[rnd.Next(l.Count)]; int[] Some(List<Entity> l, int most) => l.OrderBy(_ => rnd.Next()).Take(1 + rnd.Next(most)).Select(u => u.Id).ToArray(); int Near(int home) => Math.Clamp((home + rnd.Next(-22, 23)) * F + 512, 0, w.Size * F - 1);
        void Send(Cmd t, int[] ids = null, int target = 0, int x = 0, int y = 0, int arg = 0) => issue(new Command { Type = t, Ids = ids ?? Array.Empty<int>(), Target = target, X = x, Y = y, Arg = (byte)arg }); var men = mine.FindAll(u => u.IsMilitary);
        switch (rnd.Next(16))
        {
            case 0: Send(Cmd.Bell, arg: rnd.Next(3)); break;
            case 1: case 2: case 3: Send(Cmd.Summon, arg: rnd.Next(6) == 0 ? rnd.Next(256) : 1); break;
            case 4: { var keep = w.Buildings.Find(b => b.Kind == Kind.Fortress && !b.Dead); if (keep != null && w.Lord != null) Send(Cmd.Board, new[] { w.LordId }, keep.Id); break; }
            case 5: { var posts = w.Buildings.FindAll(b => b.Crew != null && !w.Players[b.Owner].Raider); if (posts.Count > 0 && mine.Count > 0) Send(Cmd.Board, Some(mine, 8), One(posts).Id); break; }
            // Aussteigen lassen, auch bei Verbündeten; die Feste mit dem Burgherrn nicht
            case 6: { var posts = w.Buildings.FindAll(b => b.Crew != null && b.Crew.Count > 0 && b.Crew.TrueForAll(c => c.Kind != Kind.Lord)); if (posts.Count > 0) { var b = One(posts); Send(Cmd.Unload, new[] { b.Id }, rnd.Next(2) == 0 ? One(b.Crew).Id : 0); } break; }
            case 7: { var shops = homes.FindAll(b => b.Def.Trains.Length > 0); if (shops.Count > 0) { var b = One(shops); Send(Cmd.Train, new[] { b.Id }, arg: (int)b.Def.Trains[rnd.Next(b.Def.Trains.Length)]); } break; }
            case 8: { var abbey = homes.Find(b => b.Kind == Kind.Abbey); if (abbey != null) { Send(Cmd.Train, new[] { abbey.Id }, arg: (int)Kind.Healer); Send(Cmd.Research, new[] { abbey.Id }, arg: (int)(rnd.Next(2) == 0 ? Tech.Fervor : Tech.Resolve)); } break; }
            case 9: case 10: { var priests = mine.FindAll(u => u.Kind == Kind.Healer); if (foes.Count > 0 && priests.Count > 0) Send(Cmd.Attack, priests.ConvertAll(u => u.Id).ToArray(), One(foes).Id); break; }
            case 11: if (men.Count > 0) { if (foes.Count > 0 && rnd.Next(2) == 0) Send(Cmd.Attack, Some(men, 12), One(foes).Id); else Send(Cmd.AttackMove, Some(men, 12), 0, Near(me.StartX), Near(me.StartY)); } break;
            case 12: if (mine.Count > 0) Send(Cmd.Gather, Some(mine, 10), One(w.Nodes).Id); break;
            case 13: if (mine.Count > 0) Send(Cmd.Build, Some(mine, 4), 0, me.StartX + rnd.Next(-14, 15), me.StartY + rnd.Next(-14, 15), (int)(rnd.Next(3) == 0 ? Kind.Abbey : rnd.Next(2) == 0 ? Kind.Hut : Kind.Barracks)); break;
            // Unsinn: die Leute der Angreifer führen, unmögliche Werte und Orte
            case 14: if (foes.Count > 0) { Send(rnd.Next(2) == 0 ? Cmd.Move : Cmd.Stop, Some(foes, 30), One(foes).Id, int.MaxValue, int.MinValue, 255); Send(Cmd.Delete, Some(foes, 5)); } break;
            case 15: { var odd = (Cmd)rnd.Next((int)Cmd.Summon + 1); if (odd != Cmd.Resign && odd != Cmd.Delete && odd != Cmd.Unload && mine.Count > 0) Send(odd, Some(mine, 6), One(w.Units).Id, rnd.Next(3) == 0 ? int.MinValue : Near(me.StartX), rnd.Next(3) == 0 ? int.MaxValue : Near(me.StartY), rnd.Next(256)); break; }
        }
    }
    /// <summary>Volle Lager, dritte Epoche und ein Kloster für jeden Verteidiger, damit gleich alles vorkommt.</summary>
    static void Equip(World w)
    {
        foreach (var p in w.Players) if (p.Active && !p.Raider) { p.Era = 3; for (int k = 0; k < 4; k++) p.Stock[k] += 5000; bool done = false; for (int q = 0; q < 900 && !done; q++) { int x = p.StartX - 15 + q % 30, y = p.StartY - 15 + q / 30; if (!w.CanPlace(p.Id, Kind.Abbey, x, y)) continue; var b = w.AddBuilding(Kind.Abbey, p.Id, x, y, true); for (int i = 0; i < 3; i++) w.AddUnit(Kind.Healer, p.Id, b.X + (i + 2) * 1024, b.Y + 2 * 1024); done = true; } }
    }

    /// <summary>Drei Menschen und zwei Computer halten gemeinsam die Burg; einer geht, einer kommt nach, einer gibt auf.</summary>
    static void RaidNetTests()
    {
        Console.WriteLine("Netzwerk im Überfallmodus: 3 Menschen + 2 Computer über TCP"); var setup = Setup(6, 12, MapType.Inseln, 2); setup.PointLimit = 700; setup.Slots[0].Type = SlotType.Human; setup.Slots[1].Type = setup.Slots[2].Type = SlotType.Open; setup.Slots[5].Faction = GameSetup.Lot;
        var server = new GameServer(setup, "Burg", true, 0); var cs = new List<GameClient> { new GameClient("127.0.0.1", server.Port, "Gastgeber", server.HostToken) }; Until(() => cs[0].State == ClientState.Lobby, cs); foreach (string n in new[] { "Anna", "Bo" }) cs.Add(new GameClient("127.0.0.1", server.Port, n)); Until(() => cs.TrueForAll(c => c.State == ClientState.Lobby && c.Setup != null && c.Setup.ActiveCount == 6), cs);
        // Der Gastgeber stellt um; Gäste dürfen das nicht
        GameSetup Copy(GameSetup s) { var ms = new MemoryStream(); s.Write(new BinaryWriter(ms)); ms.Position = 0; return GameSetup.Read(new BinaryReader(ms)); }
        var want = Copy(cs[0].Setup); want.Waves = 20; want.Fury = 0; want.Glory = false; cs[0].Configure(want); Check(Until(() => cs.TrueForAll(c => c.Setup.Waves == 20 && c.Setup.Fury == 0 && !c.Setup.Glory), cs), "alle sehen Spielart, Wellenzahl und Stärke der Angreifer");
        var rogue = Copy(want); rogue.Waves = 0; rogue.Fury = 3; cs[1].Configure(rogue); Until(() => false, cs, 150); Check(cs.TrueForAll(c => c.Setup.Waves == 20 && c.Setup.Fury == 0), "ein Gast kann daran nichts ändern"); cs[1].SetReady(true); cs[2].SetReady(true); Until(() => cs[0].Ready[cs[1].Slot] && cs[0].Ready[cs[2].Slot], cs);
        cs[0].Chat.Clear(); cs[0].StartGame(); Check(Until(() => cs[0].Chat.Count > 0, cs) && cs[0].State == ClientState.Lobby && cs[0].Chat[0].text.Contains("höchstens fünf"), "mit sechs Verteidigern geht es nicht los");
        want = Copy(cs[0].Setup); want.Slots[5].Type = SlotType.Closed; cs[0].Configure(want); Until(() => cs.TrueForAll(c => c.Setup.ActiveCount == 5), cs); cs[0].StartGame(); Check(Until(() => cs.TrueForAll(c => c.State == ClientState.Running), cs), "zu fünft beginnt die Partie");
        Check(cs.TrueForAll(c => c.World.Setup.Raid && c.World.Setup.Map == MapType.Flusstal && !c.World.Setup.Glory && c.World.Setup.PointLimit == 0 && c.World.Lord != null && c.World.Players.Count(p => p.Active && !p.Raider && p.Team == 0) == 5 && c.World.Players.Any(p => p.Raider)), "alle auf derselben Seite, zu Land, ohne andere Wege zum Sieg");

        var sums = new Dictionary<int, uint>[5]; var turned = new HashSet<int>(); int bells = 0, called = 0; void Watch(GameClient c, int i) { sums[i] = new Dictionary<int, uint>(); c.Ticked += () => { var w = c.World; if (w.Tick == 10) Equip(w); if (w.Tick % 50 == 0) sums[i][w.Tick] = w.Checksum(); if (i > 0) return; foreach (var e in w.Events) { if (e.Type == Ev.Convert) turned.Add(e.Player); if (e.Type == Ev.Bell) bells++; if (e.Text != null && e.Text.StartsWith("Die nächste Welle ist gerufen")) called++; } }; }
        for (int i = 0; i < 3; i++) Watch(cs[i], i); var rnd = new Random(4); int k = 0; var live = new List<GameClient>(cs); bool Play(int to, int ms) => Until(() => { if (k++ % 8 == 0) foreach (var c in live) if (c.State == ClientState.Running && !c.CatchingUp && c.World.Tick > 12 && !c.World.Players[c.Slot].Defeated) KeepOrders(c.World, c.Slot, rnd, c.Issue); return live.TrueForAll(c => c.State == ClientState.Running && (c.World.Tick >= to || c.World.Over)); }, live, ms, .05);
        // Der Burgherr gehört dem ersten Platz, folgt aber jedem
        var guest = cs.First(c => c.World.Lord.Owner != c.Slot); int gx = guest.World.KeepX * 1024 + 512, gy = (guest.World.KeepY + 5) * 1024 + 512; guest.Issue(new Command { Type = Cmd.Unload, Ids = guest.World.Buildings.Where(b => b.Kind == Kind.Fortress).Select(b => b.Id).ToArray(), Target = guest.World.LordId }); guest.Issue(new Command { Type = Cmd.Move, Ids = new[] { guest.World.LordId }, X = gx, Y = gy });
        Check(Until(() => cs.TrueForAll(c => c.World.Lord.Inside == 0 && c.World.Lord.Order == Order.Move), cs, 8000, .05), "der Burgherr folgt auch einem, dem er nicht gehört");
        // Gerufen wird erst, wenn alle Menschen wollen
        Until(() => cs.TrueForAll(c => c.World.Tick > 60), cs, 8000, .05); int due = cs[0].World.WaveAt; cs[0].Issue(new Command { Type = Cmd.Summon, Arg = 1 }); cs[1].Issue(new Command { Type = Cmd.Summon, Arg = 1 }); int at = cs[0].World.Tick; Until(() => cs.TrueForAll(c => c.World.Tick > at + 40), cs, 8000, .05); bool held = cs.TrueForAll(c => c.World.WaveAt == due && c.World.Players[cs[0].Slot].Eager && c.World.Players[cs[1].Slot].Eager);
        cs[2].Issue(new Command { Type = Cmd.Summon, Arg = 1 }); Check(held && Until(() => cs.TrueForAll(c => c.World.WaveAt < due), cs, 8000, .05), "die nächste Welle kommt früher, sobald alle drei bereit sind, und keinen Augenblick eher");

        bool ran = Play(7000, 80000); Check(ran, $"gespielt bis Takt {string.Join("/", cs.ConvertAll(c => c.World.Tick))}, Welle {cs[0].World.Wave}"); bool Equal(out int compared) { compared = 0; bool same = true; foreach (var kv in sums[0]) for (int i = 1; i < 5; i++) if (sums[i] != null && sums[i].TryGetValue(kv.Key, out uint o)) { compared++; same &= o == kv.Value; } return same && live.TrueForAll(c => !c.Desync); }
        Check(Equal(out int n1) && n1 > 100 && cs[0].World.Wave > 1 && !cs[0].World.Over, $"alle drei Welten identisch ({n1} Vergleiche)");
        // Einer verliert die Verbindung: Der Computer hält dessen Teil der Burg weiter
        int gone = cs[1].Slot; cs[1].Dispose(); live.RemoveAt(1); at = cs[0].World.Tick; Check(Play(at + 1200, 30000) && live.TrueForAll(c => c.World.Players[gone].IsAi), "nach einem Abbruch übernimmt der Computer");
        var late = new GameClient("127.0.0.1", server.Port, "Nachzügler"); Watch(late, 3); live.Add(late); Check(Until(() => late.State == ClientState.Running && !late.CatchingUp && live.TrueForAll(c => !c.World.Players[late.Slot].IsAi), live, 40000, .05), $"ein Nachzügler steigt bei Welle {cs[0].World.Wave} ein (Platz {late.Slot}, frei war {gone}) " + late.Error); at = cs[0].World.Tick; Play(at + 800, 30000);
        // Einer gibt auf: Seine Leute und Vorräte gehören einem Mitstreiter, und gerufen wird ohne ihn
        var quits = live[1]; quits.Issue(new Command { Type = Cmd.Resign }); Check(Until(() => live.TrueForAll(c => c.World.Players[quits.Slot].Defeated && !c.World.Units.Exists(u => u.Owner == quits.Slot) && !c.World.Over), live, 8000, .05), "wer aufgibt, hinterlässt alles einem Mitstreiter, die Burg steht weiter"); at = cs[0].World.Tick; Play(at + 1500, 40000);
        Check(Equal(out int n2) && n2 > n1 + 60, $"alle bleiben gleich bis Takt {cs[0].World.Tick}, Welle {cs[0].World.Wave} ({n2} Vergleiche)"); Console.WriteLine($"  Info: {bells}-mal die Glocke, {turned.Count} Seiten haben jemanden bekehrt, {called}-mal die nächste Welle gerufen");
        // Der Platz dessen, der aufgegeben hat, wird nicht noch einmal vergeben; auf einen, den der Computer führt, kann noch jemand
        var last = new GameClient("127.0.0.1", server.Port, "Dritter"); Watch(last, 4); live.Add(last); Check(Until(() => last.State == ClientState.Running && !last.CatchingUp && live.TrueForAll(c => !c.World.Players[last.Slot].IsAi), live, 40000, .05) && last.Slot != quits.Slot, $"der Nächste löst einen Computer ab (Platz {last.Slot}) " + last.Error); at = cs[0].World.Tick; Play(at + 600, 30000); Check(Equal(out int n3) && n3 > n2 + 200, $"auch bei ihm stimmt alles überein ({n3} Vergleiche)");
        foreach (var c in cs) c.Dispose(); late.Dispose(); last.Dispose(); server.Dispose();
    }

    /// <summary>Zwischenstände, Spielstand, Aufzeichnung und Wiedergabe einer Überfallpartie.</summary>
    static void RaidTapeTests()
    {
        Console.WriteLine("Überfälle: Zwischenstände"); const int Length = 26000; World Fresh() => new World(Raided(2, 9, MapType.Heide, GameSetup.Endless, 1)); var w = Fresh(); var turns = new List<List<Command>>(); var sums = new List<uint>(); var d = new Random(8); var shots = new List<Snapshot>(); int broken = -1;
        void Run(int until)
        {
            while (w.Tick < until)
            {
                int turn = w.Tick / 2; if (turn == turns.Count) { var l = Whims(w, 0, d); if (d.Next(10) == 0) KeepOrders(w, 0, d, c => { c.Player = 0; l.Add(c); }); turns.Add(l); }
                if (w.Tick % 200 == 0) { uint c = w.Checksum(); if (sums.Count == w.Tick / 200) sums.Add(c); else if (sums[w.Tick / 200] != c && broken < 0) broken = w.Tick; } w.Step(turns[turn]); w.Events.Clear(); w.Step(null); w.Events.Clear();
            }
        }
        for (int t = 0; t < Length; t += Length / 8) { Run(t); shots.Add(new Snapshot(w)); } Run(Length); uint end = w.Checksum(); int wave = w.Wave; foreach (int i in new[] { 7, 2, 5, 0, 6, 1, 4, 3 }) { shots[i].Restore(); if (w.Tick != shots[i].Tick) broken = shots[i].Tick; Run(Math.Min(Length, shots[i].Tick + Length / 5)); }
        shots[4].Restore(); Run(Length); Check(broken < 0 && w.Checksum() == end && w.Wave == wave && wave > 3, $"acht Zwischenstände in wilder Reihenfolge über {wave} Wellen, danach jedes Mal derselbe Verlauf" + (broken < 0 ? "" : $" (weicht ab bei Takt {broken})"));

        Console.WriteLine("Überfälle: Spielstand"); var save = new SaveGame { Setup = Raided(2, 9, MapType.Heide, GameSetup.Endless, 1), Slot = 0 }; save.Turns.AddRange(turns.Take(7000)); var ms = new MemoryStream(); save.Write(ms); ms.Position = 0; var back = SaveGame.Read(ms); Check(back.Setup.Raid && back.Setup.Waves == GameSetup.Endless && back.Setup.Fury == 1 && back.Setup.Rules == GameSetup.Latest, "Spielart, Wellenzahl und Stärke stehen im Spielstand");
        using (var server = new GameServer(back.Setup, "", false, 0, back.Turns.Count)) using (var me = new GameClient("127.0.0.1", server.Port, "Ich", server.HostToken, back))
        {
            var one = new List<GameClient> { me }; Until(() => me.State == ClientState.Lobby, one); me.StartGame(); Until(() => me.State != ClientState.Lobby, one, 40000, 0); Check(me.State == ClientState.Running && me.World.Tick == 14000 && me.World.Checksum() == sums[70], $"geladen: derselbe Stand in Welle {me.World?.Wave} " + me.Error); Check(Until(() => me.World.Tick > 14200, one, 10000, .05), "und die Partie läuft weiter");
        }
        Console.WriteLine("Überfälle: Aufzeichnung"); string dir = Path.Combine(Path.GetTempPath(), "grenzmark-burg-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); string file = Path.Combine(dir, "a.gmrec"); using (var rec = new Recorder(file, new SaveGame { Setup = Raided(2, 9, MapType.Heide, GameSetup.Endless, 1), Slot = 0 }, true)) { foreach (var t in turns) rec.Turn(t); rec.End(-1, Triumph.Conquest); }
        SaveGame tape; using (var s = File.OpenRead(file)) tape = SaveGame.Read(s); using (var c = new GameClient(tape))
        {
            var wait = Stopwatch.StartNew(); while (!c.Past.Ready && c.Past.Fault == null && wait.Elapsed.TotalSeconds < 120) Thread.Sleep(20); Check(c.Past.Ready && c.Past.Fault == null, $"der ganze Verlauf ist bekannt nach {wait.Elapsed.TotalSeconds:0.0} s {c.Past.Fault}"); var waves = c.Past.Notes.Where(n => n.What == Chronicle.What.Wave).ToList(); Check(waves.Count >= wave, $"jede Welle hat ein Zeichen auf der Zeitleiste ({waves.Count})");
            bool all = true; foreach (int t in new[] { 24000, 5000, 20000, 8000, 26000, 0, 14000 }) { c.Seek(t); int guard = 0; while (c.Goal >= 0 && guard++ < 20000) c.Update(.05); all &= c.World.Tick == t && c.World.Checksum() == (t == Length ? end : sums[t / 200]); } Check(all, "Sprünge vor und zurück treffen denselben Stand"); var g = c.Branch(1); Check(g.Setup.Raid && g.Slot == 1 && g.Turns.Count >= 7000, "auch der Mitstreiter lässt sich ab hier übernehmen");
        }
        Directory.Delete(dir, true);
    }
}
