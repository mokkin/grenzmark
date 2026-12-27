using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Grenzmark.Net;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Wirre, aber gültige Befehle eines Menschen: alles, was sich in einer Partie anklicken lässt.</summary>
    static List<Command> Whims(World w, int player, Random d)
    {
        var l = new List<Command>(); if (d.Next(4) != 0) return l; var mine = w.Units.Where(u => u.Owner == player).ToArray(); var homes = w.Buildings.Where(b => b.Owner == player).ToArray(); if (mine.Length == 0) return l;
        for (int n = d.Next(3); n >= 0; n--)
        {
            var who = mine.OrderBy(_ => d.Next()).Take(1 + d.Next(12)).Select(u => u.Id).ToArray(); int x = d.Next(w.Size * 1024), y = d.Next(w.Size * 1024); if (d.Next(3) > 0) { x = Math.Clamp(mine[0].X + d.Next(-20480, 20480), 0, w.Size * 1024 - 1); y = Math.Clamp(mine[0].Y + d.Next(-20480, 20480), 0, w.Size * 1024 - 1); }
            var c = new Command { Player = (byte)player, Ids = who, X = x, Y = y, Append = d.Next(3) == 0 }; var near = w.Nodes.OrderBy(e => Math.Abs(e.X - x) + (long)Math.Abs(e.Y - y)).First();
            switch (d.Next(13))
            {
                case 0: case 1: c.Type = Cmd.Gather; c.Target = near.Id; break;
                case 2: c.Type = Cmd.AttackMove; if (d.Next(2) == 0) c.Target = 1 + d.Next(1024); break;
                case 3: c.Type = Cmd.Form; c.Arg = (byte)d.Next(5); break;
                case 4: c.Type = Cmd.Patrol; break;
                case 5: case 6: c.Type = Cmd.Build; c.Arg = (byte)(d.Next(2) == 0 ? Kind.Hut : Kind.Barracks); c.X = x >> 10; c.Y = y >> 10; break;
                case 7: case 8: c.Type = Cmd.Train; c.Arg = (byte)(d.Next(2) == 0 ? Kind.Settler : Kind.Spearman); c.Ids = homes.Select(b => b.Id).ToArray(); break;
                case 9: c.Type = Cmd.Hold; c.Arg = (byte)d.Next(2); break;
                case 10: c.Type = Cmd.Stop; break;
                case 11: c.Type = Cmd.Signal; c.Ids = new int[0]; if (d.Next(2) == 0) c.Target = w.Buildings[d.Next(w.Buildings.Count)].Id; break;
                default: c.Type = Cmd.Move; break;
            }
            l.Add(c);
        }
        return l;
    }
    static GameSetup Mixed(int players, uint seed, MapType map) { var s = Setup(players, seed, map); s.Slots[0].Type = SlotType.Human; s.Slots[0].Name = "Mensch"; return s; }

    /// <summary>Zwischenstände: festhalten, weiterrechnen, zurückstellen, erneut rechnen.</summary>
    static void SnapshotTests()
    {
        Console.WriteLine("Zwischenstände");
        foreach (var (n, seed, map, length) in new[] { (3, 5u, MapType.Freiland, 24000), (2, 3u, MapType.Inseln, 16000), (8, 11u, MapType.Freiland, 9000) })
        {
            var w = new World(Mixed(n, seed, map)); var turns = new List<List<Command>>(); var sums = new List<uint>(); var d = new Random(7); var shots = new List<Snapshot>(); var sw = new Stopwatch(); long before = GC.GetTotalMemory(true); int broken = -1;
            void Run(int until) { while (w.Tick < until) { int turn = w.Tick / 2; if (turn == turns.Count) turns.Add(Whims(w, 0, d)); if (w.Tick % 200 == 0) { uint c = w.Checksum(); if (sums.Count == w.Tick / 200) sums.Add(c); else if (sums[w.Tick / 200] != c && broken < 0) broken = w.Tick; } w.Step(turns[turn]); w.Events.Clear(); w.Step(null); w.Events.Clear(); } }
            for (int t = 0; t < length; t += length / 6) { Run(t); sw.Start(); shots.Add(new Snapshot(w)); sw.Stop(); } long size = (GC.GetTotalMemory(true) - before) / shots.Count; Run(length); uint end = w.Checksum(); double take = sw.Elapsed.TotalMilliseconds / shots.Count; sw.Reset();
            foreach (int i in new[] { 5, 2, 4, 0, 3, 1 }) { sw.Start(); shots[i].Restore(); sw.Stop(); if (w.Tick != shots[i].Tick) broken = shots[i].Tick; Run(Math.Min(length, shots[i].Tick + length / 4)); }
            shots[3].Restore(); Run(length); Check(broken < 0 && w.Checksum() == end, $"{map}, {n} Spieler: sechs Zwischenstände in wilder Reihenfolge, danach jedes Mal derselbe Verlauf" + (broken < 0 ? "" : $" (weicht ab bei Takt {broken})")); Console.WriteLine($"   Aufnehmen {take:0} ms, Herstellen {sw.Elapsed.TotalMilliseconds / 6:0} ms, je {size / 1e6:0.0} MB");
        }
    }
    /// <summary>Aufzeichnung, Wiedergabe mit Sprüngen, Weiterspielen ab einer Stelle.</summary>
    static void TapeTests()
    {
        string dir = Path.Combine(Path.GetTempPath(), "grenzmark-band-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        Console.WriteLine("Aufzeichnung");
        var world = new World(Mixed(3, 21, MapType.Heide)); world.Setup.Slots[2].Team = 0; world = new World(world.Setup); var dice = new Random(3); var save = new SaveGame { Setup = world.Setup, Slot = 0 }; string file = Path.Combine(dir, "a.gmrec"); var all = new List<List<Command>>(); var mark = new Dictionary<int, uint>(); const int Ticks = 30000;
        using (var rec = new Recorder(file, save, true))
        {
            while (world.Tick < Ticks) { if (world.Tick % 1000 == 0) mark[world.Tick] = world.Checksum(); var t = Whims(world, 0, dice); if (world.Tick == 12000) { rec.Name(1, "Neuer"); rec.Chat(12000, 1, "Hallo zusammen"); } if (world.Tick == 16000) rec.Saved(); all.Add(t); rec.Turn(t); world.Step(t); world.Events.Clear(); world.Step(null); world.Events.Clear(); }
            using (var peek = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) Check(SaveGame.Read(peek).Turns.Count >= all.Count - 20, "während der Partie fehlen höchstens zwei Sekunden auf der Platte"); rec.End(1, Triumph.Conquest);
        }
        mark[Ticks] = world.Checksum(); SaveGame Load(string f) { using (var s = File.OpenRead(f)) return SaveGame.Read(s); } var tape = Load(file); bool Same(List<List<Command>> a, int n) { using (var x = new MemoryStream()) using (var y = new MemoryStream()) { foreach (var t in a.Take(n)) Command.WriteList(new BinaryWriter(x), t); foreach (var t in all.Take(n)) Command.WriteList(new BinaryWriter(y), t); return x.ToArray().AsSpan().SequenceEqual(y.ToArray()); } }
        Check(tape.Turns.Count == all.Count && Same(tape.Turns, all.Count) && tape.Recorded && tape.Solo && tape.Winner == 1 && tape.How == Triumph.Conquest && tape.Kept == 8000 && tape.Seconds == Ticks / 20, $"alles wieder da: {tape.Turns.Count} Runden, {new FileInfo(file).Length / 1000} kB für {tape.Seconds / 60} Minuten"); Check(tape.Setup.Slots[1].Name == "Neuer" && tape.Lines.Count == 1 && tape.Lines[0] == (12000, 1, "Hallo zusammen"), "auch Namen und Nachrichten"); Check((DateTime.Now - tape.Began).TotalMinutes < 5, "und der Zeitpunkt");
        // Fortsetzen: Die neue Aufzeichnung enthält sofort alles, was die alte wusste, auch wenn gleich danach Schluss ist
        string next = Path.Combine(dir, "b.gmrec"); int had; using (var rec = new Recorder(next, tape, true)) had = rec.Turns; var again = Load(next); Check(had == all.Count && again.Turns.Count == all.Count && Same(again.Turns, all.Count) && again.Lines.Count == 1 && again.Setup.Slots[1].Name == "Neuer" && again.Winner == -1, "eine Fortsetzung nimmt alles Bisherige gleich mit");
        var raw = File.ReadAllBytes(file); bool torn = true; var cut = new Random(1); for (int i = 0; i < 40; i++) { int n = 400 + cut.Next(raw.Length - 400); using (var s = new MemoryStream(raw, 0, n)) { var g = SaveGame.Read(s); torn &= g.Turns.Count <= all.Count && Same(g.Turns, g.Turns.Count) && g.Winner == -1; } } Check(torn, "abgerissen an vierzig Stellen: Alles davor bleibt lesbar");
        using (var old = new MemoryStream()) { save.Turns.AddRange(all.Take(50)); save.Write(old); old.Position = 0; var g = SaveGame.Read(old); Check(!g.Recorded && g.Turns.Count == 50, "gewöhnliche Spielstände wie bisher"); }

        Console.WriteLine("Wiedergabe");
        using (var c = new GameClient(tape))
        {
            bool To(int tick, string what) { c.Seek(tick); int turns = 0; while (c.Goal >= 0 && turns++ < 20000) c.Update(.05); bool ok = c.World.Tick == tick && c.World.Checksum() == mark[tick]; Check(ok, what + $" ({c.World.Tick} von {tick})"); return ok; }
            Check(c.State == ClientState.Running && c.Tape != null && !c.Past.Ready, "läuft sofort, während der Verlauf noch berechnet wird"); c.Speed = 4; for (int i = 0; i < 100; i++) c.Update(.05); Check(c.World.Tick == 400, $"vierfaches Tempo ({c.World.Tick})"); To(2000, "Sprung nach vorn"); To(1000, "zurück, noch ohne Zwischenstände"); c.Issue(new Command { Type = Cmd.Resign });
            var wait = Stopwatch.StartNew(); while (!c.Past.Ready && c.Past.Fault == null && wait.Elapsed.TotalSeconds < 90) Thread.Sleep(20); Check(c.Past.Ready && c.Past.Tick == Ticks, $"der ganze Verlauf ist bekannt nach {wait.Elapsed.TotalSeconds:0.0} s {c.Past.Fault}");
            var sw = Stopwatch.StartNew(); foreach (int t in new[] { 29000, 5000, 28000, 12000, 13000, 1000, 30000, 0 }) To(t, "Sprung"); Console.WriteLine($"   {sw.Elapsed.TotalMilliseconds / 8:0} ms je Sprung"); To(12000, "vor die Nachricht"); c.Chat.Clear(); To(11000, "davor"); for (int i = 0; i < 300; i++) c.Update(.05); Check(c.Chat.Count == 1 && c.Chat[0].Item2 == "Hallo zusammen", "Nachrichten erscheinen, wann sie geschrieben wurden");
            Check(c.Past.Notes.Any(n => n.What == Chronicle.What.Era) && c.Past.Heat.Sum() > 0, $"Zeitleiste: {c.Past.Notes.Count} Wendepunkte, {c.Past.Fights.Count} Gefechte, {c.Past.Heat.Sum()} Verluste"); foreach (var f in c.Past.Fights.Take(4)) Console.WriteLine($"   Gefecht {f.From / 1200}:{f.From / 20 % 60:00} bis {f.To / 1200}:{f.To / 20 % 60:00} bei {f.X:0}|{f.Y:0}, {f.Dead} Verluste ({string.Join("/", f.Lost.Take(3))})");
            To(30000, "zum Schluss"); c.Update(.05); Check(c.Ended && c.World.Tick == Ticks, "am Ende hält sie an"); To(20000, "wieder in die Mitte");

            // Ab hier selbst weiterspielen, erst als der alte Spieler, dann als ein anderer
            foreach (int slot in new[] { 0, 1 })
            {
                To(20000, "zur Abzweigung"); var g = c.Branch(slot); Check(g.Turns.Count >= 10000 && g.Slot == slot && tape.Turns.Count == all.Count, $"Abzweigung als {g.Setup.Slots[slot].Name}"); using (var server = new GameServer(g, "", false, 0)) using (var me = new GameClient("127.0.0.1", server.Port, "Ich", server.HostToken, g))
                {
                    var limit = Stopwatch.StartNew(); while ((me.State != ClientState.Running || me.CatchingUp) && me.State != ClientState.Failed && limit.Elapsed.TotalSeconds < 60) { me.Update(0); Thread.Sleep(1); }
                    Check(me.State == ClientState.Running && me.Slot == slot && !me.World.Players[slot].IsAi && me.World.Players[1 - slot].IsAi && me.World.Tick == g.Turns.Count * 2, "die Partie geht von dort weiter " + me.Error); int from = me.World.Tick; while (me.World.Tick < from + 40 && limit.Elapsed.TotalSeconds < 30) { me.Update(.05); Thread.Sleep(1); } Check(me.World.Tick >= from + 40, "und läuft");
                }
            }
        }
        Directory.Delete(dir, true);
    }
}
