using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using Grenzmark.Net;
using Grenzmark.Sim;

static partial class Program
{
    static bool Until(Func<bool> f, List<GameClient> cs, int ms = 8000, double dt = 0.01)
    {
        long t = Environment.TickCount64;
        while (!f()) { if (Environment.TickCount64 - t > ms) return false; foreach (var c in cs) c.Update(dt); Thread.Sleep(1); }
        return true;
    }
    static void NetTests()
    {
        Console.WriteLine("Netzwerk: 3 Menschen + 1 KI über TCP");
        var setup = new GameSetup { Seed = 77, Map = MapType.Heide };
        setup.Slots[0].Type = SlotType.Human; setup.Slots[1].Type = SlotType.Open; setup.Slots[2].Type = SlotType.Open;
        for (int i = 0; i < 4; i++) setup.Slots[i].Team = (byte)i;
        for (int i = 4; i < 8; i++) setup.Slots[i].Team = (byte)i;
        setup.Slots[3] = new Slot { Type = SlotType.Ai, Name = "Computer 4", Team = 3, AiLevel = 2 };
        var server = new GameServer(setup, "Test", true, 0);
        var browser = new LanBrowser();
        var cs = new List<GameClient>();
        cs.Add(new GameClient("127.0.0.1", server.Port, "Gastgeber", server.HostToken));
        Check(Until(() => cs[0].State == ClientState.Lobby && cs[0].IsHost, cs), "Gastgeber im Warteraum");
        cs.Add(new GameClient("127.0.0.1", server.Port, "<b>Anna</b>")); cs.Add(new GameClient("127.0.0.1", server.Port, "Bo"));
        Check(Until(() => cs.TrueForAll(c => c.State == ClientState.Lobby && c.Setup != null && c.Setup.ActiveCount == 4), cs), "alle im Warteraum");
        bool found = Until(() => { browser.Update(); return browser.Games.Count > 0; }, cs, 3000);
        Console.WriteLine("  Info: LAN-Suche " + (found ? "findet die Partie" : "in dieser Umgebung ohne Broadcast"));
        browser.Dispose();
        cs[0].StartGame(); Until(() => cs[0].Chat.Count > 0, cs);
        Check(cs[0].State == ClientState.Lobby && cs[0].Chat.Count > 0, "Start erst, wenn alle bereit sind");
        cs[1].SetReady(true); cs[2].SetReady(true);
        Until(() => cs[0].Ready[1] && cs[0].Ready[2], cs);
        // Unsinn eines fremden Programms darf nichts stören
        using (var junk = new TcpClient("127.0.0.1", server.Port)) { var b = new byte[500]; new Random(1).NextBytes(b); junk.GetStream().Write(b, 0, b.Length); Until(() => false, cs, 100); }
        cs[0].StartGame();
        Check(Until(() => cs.TrueForAll(c => c.State == ClientState.Running), cs), "Partie gestartet");

        var rnd = new Random(5);
        var sums = new Dictionary<int, uint>[3]; bool equal = true; int compared = 0;
        for (int i = 0; i < 3; i++)
        {
            int me = i; sums[i] = new Dictionary<int, uint>();
            cs[i].Ticked += () => { var w = cs[me].World; if (w.Tick % 50 == 0) { sums[me][w.Tick] = w.Checksum(); } };
        }
        void Orders(GameClient c)
        {
            var w = c.World; var mine = w.Units.FindAll(u => u.Owner == c.Slot); if (mine.Count == 0) return;
            var hall = w.Buildings.Find(b => b.Owner == c.Slot && b.Kind == Kind.Hall);
            switch (rnd.Next(8))
            {
                case 0: c.Issue(new Command { Type = Cmd.Move, Ids = new[] { mine[rnd.Next(mine.Count)].Id }, X = rnd.Next(w.Size) * 1024, Y = rnd.Next(w.Size) * 1024 }); break;
                case 1: if (hall != null) c.Issue(new Command { Type = Cmd.Train, Ids = new[] { hall.Id }, Arg = (byte)Kind.Settler }); break;
                case 2: c.Issue(new Command { Type = Cmd.Gather, Ids = mine.ConvertAll(u => u.Id).ToArray(), Target = w.Nodes[rnd.Next(w.Nodes.Count)].Id }); break;
                case 3: c.Issue(new Command { Type = Cmd.Build, Ids = new[] { mine[0].Id }, Arg = (byte)Kind.Hut, X = mine[0].X / 1024 + 2, Y = mine[0].Y / 1024 + 2 }); break;
                case 4: c.Issue(new Command { Type = Cmd.Delete, Ids = new[] { w.Buildings[rnd.Next(w.Buildings.Count)].Id }, Target = -5, X = int.MinValue, Y = int.MaxValue, Arg = 250 }); break;
                // Steuern, Rationen, Versorgung; auch Stufen, die es nicht gibt
                case 5: c.Issue(new Command { Type = rnd.Next(2) == 0 ? Cmd.Tax : Cmd.Ration, Arg = (byte)rnd.Next(6) }); break;
                case 6: c.Issue(new Command { Type = Cmd.Build, Ids = new[] { mine[mine.Count - 1].Id }, Arg = (byte)Defs.Supply[rnd.Next(Defs.Supply.Length)], X = mine[0].X / 1024 + rnd.Next(-6, 7), Y = mine[0].Y / 1024 + rnd.Next(-6, 7) }); break;
                case 7: var shop = w.Buildings.Find(b => b.Owner == c.Slot && b.Built && (b.Def.Tilled || b.Def.Crafts)); if (shop != null) { c.Issue(new Command { Type = Cmd.Gather, Ids = mine.ConvertAll(u => u.Id).ToArray(), Target = shop.Id }); c.Issue(new Command { Type = Cmd.Trade, Ids = new[] { shop.Id }, Arg = (byte)rnd.Next(256) }); } break;
            }
        }
        int k = 0;
        bool ran = Until(() => { if (k++ % 20 == 0) foreach (var c in cs) Orders(c); return cs.TrueForAll(c => c.World.Tick >= 3000); }, cs, 60000, 0.05);
        Check(ran, $"3000 Ticks gespielt (erreicht: {string.Join("/", cs.ConvertAll(c => c.World.Tick))})");
        foreach (var kv in sums[0]) for (int i = 1; i < 3; i++) if (sums[i].TryGetValue(kv.Key, out uint o)) { compared++; equal &= o == kv.Value; }
        Check(equal && compared > 50 && cs.TrueForAll(c => !c.Desync), $"alle Welten identisch ({compared} Vergleiche)");
        Check(cs[0].World.Buildings.Exists(b => b.Owner >= 0 && b.Owner != 3 && Array.IndexOf(Defs.Supply, b.Kind) >= 0) && Array.Exists(cs[0].World.Players, p => p.Active && !p.IsAi && (p.Tax > 0 || p.Ration != 2)), "Steuern, Rationen und Versorgungsbauten kommen bei allen an");

        cs[1].Say("Hallo"); Check(Until(() => cs[2].Chat.Count > 0, cs) && cs[2].Chat[0].text == "Hallo", "Chat kommt an");
        int gone = cs[1].Slot, stays = cs[2].Slot;     // Platzvergabe hängt von der Ankunft ab
        cs[1].Dispose(); var rest = new List<GameClient> { cs[0], cs[2] };
        int at = cs[0].World.Tick;
        Check(Until(() => rest.TrueForAll(c => c.World.Tick > at + 400 && c.World.Players[gone].IsAi && !c.World.Players[stays].IsAi), rest, 20000, 0.05), "nach Verbindungsabbruch übernimmt der Computer, Partie läuft weiter");
        Check(rest.TrueForAll(c => !c.Desync), "weiterhin synchron");

        // Einstieg in die laufende Partie auf den frei gewordenen Platz
        var late = new GameClient("127.0.0.1", server.Port, "Nachzügler"); rest.Add(late);
        Check(Until(() => late.State == ClientState.Running && !late.CatchingUp && rest.TrueForAll(c => !c.World.Players[late.Slot].IsAi), rest, 20000, 0.05), $"Nachzügler steigt bei Tick {cs[0].World.Tick} ein (Platz {late.Slot}, vorher {gone})");
        var hut = late.World.Units.Find(u => u.Owner == late.Slot);
        late.Issue(new Command { Type = Cmd.Move, Ids = new[] { hut.Id }, X = 40000, Y = 40000 });
        Check(Until(() => rest.TrueForAll(c => { var u = c.World.Get(hut.Id); return u == null || u.Order == Order.Move && u.DestX == 40000; }), rest, 8000, 0.05), "seine Befehle kommen bei allen an");
        int from = cs[0].World.Tick;
        Check(Until(() => rest.TrueForAll(c => c.World.Tick > from + 400), rest, 20000, 0.05) && rest.TrueForAll(c => !c.Desync) && rest.TrueForAll(c => c.World.Players[late.Slot].Name == "Nachzügler"), "alle bleiben synchron, Name ist bekannt");

        // Absichtliche Abweichung muss auffallen
        cs[2].World.Players[0].Stock[0] += 1;
        Check(Until(() => cs[0].Desync && cs[2].Desync, rest, 8000, 0.05), "Abweichung wird erkannt");
        server.Dispose();
        Check(Until(() => rest.TrueForAll(c => c.State == ClientState.Failed), rest), "Ende des Gastgebers wird gemeldet");
        foreach (var c in cs) c.Dispose();

        Console.WriteLine("Einzelspieler: Speichern und Laden");
        GameSetup S() { var s = Setup(2, 3, MapType.Flusstal); s.Slots[0].Type = SlotType.Human; return s; }
        var sv = new GameServer(S(), "", false, 0);
        var one = new List<GameClient> { new GameClient("127.0.0.1", sv.Port, "Ich", sv.HostToken) };
        Until(() => one[0].State == ClientState.Lobby, one); one[0].StartGame();
        Until(() => one[0].State == ClientState.Running, one);
        Until(() => { if (k++ % 10 == 0) Orders(one[0]); return one[0].World.Tick >= 2001; }, one, 60000, 0.05);
        var ms = new MemoryStream(); one[0].Save().Write(ms); ms.Position = 0;
        uint want = 0; int tick = (one[0].World.Tick + 1) / 2 * 2;
        if (one[0].World.Tick % 2 == 1) one[0].World.Step(null);
        want = one[0].World.Checksum();
        one[0].Dispose(); sv.Dispose();
        var save = SaveGame.Read(ms);
        var sv2 = new GameServer(save.Setup, "", false, 0, save.Turns.Count);
        var two = new List<GameClient> { new GameClient("127.0.0.1", sv2.Port, "Ich", sv2.HostToken, save) };
        Until(() => two[0].State == ClientState.Lobby, two); two[0].StartGame();
        Until(() => two[0].State != ClientState.Lobby, two, 20000, 0);
        Check(two[0].State == ClientState.Running && two[0].World.Tick == tick && two[0].World.Checksum() == want, "geladener Stand entspricht dem gespeicherten");
        Check(Until(() => two[0].World.Tick > tick + 100, two, 10000, 0.05), "geladene Partie läuft weiter");
        two[0].Dispose(); sv2.Dispose();
    }
}
