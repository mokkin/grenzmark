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
        cs[1].SetSlot(Faction.Byzantiner, 6); Check(Until(() => cs.TrueForAll(c => c.Setup.Slots[cs[1].Slot].Faction == Faction.Byzantiner && c.Setup.Slots[cs[1].Slot].Team == 6), cs), "Gäste wählen jedes Volk und jede Seite");
        cs[1].SetReady(true); cs[2].SetReady(true);
        Until(() => cs[0].Ready[1] && cs[0].Ready[2], cs);
        // Unsinn eines fremden Programms darf nichts stören
        using (var junk = new TcpClient("127.0.0.1", server.Port)) { var b = new byte[500]; new Random(1).NextBytes(b); junk.GetStream().Write(b, 0, b.Length); Until(() => false, cs, 100); }
        // Auch wer sofort wieder auflegt, mal ordentlich, mal mitten im Verbindungsaufbau
        for (int i = 0; i < 40; i++) using (var brief = new TcpClient("127.0.0.1", server.Port)) if (i % 2 == 0) brief.LingerState = new LingerOption(true, 0);
        Until(() => false, cs, 150); Check(cs.TrueForAll(c => c.State == ClientState.Lobby), "Abgebrochene Verbindungen stören niemanden");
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
                case 3: c.Issue(new Command { Type = Cmd.Build, Ids = new[] { mine[0].Id }, Arg = (byte)Kind.Hut, X = mine[0].X / 1024 + 2, Y = mine[0].Y / 1024 + 2, Target = rnd.Next(-2, 8) }); break;
                case 4: c.Issue(new Command { Type = Cmd.Delete, Ids = new[] { w.Buildings[rnd.Next(w.Buildings.Count)].Id }, Target = -5, X = int.MinValue, Y = int.MaxValue, Arg = 250 }); break;
                // Steuern, Rationen, Versorgung; auch Stufen, die es nicht gibt
                case 5: c.Issue(new Command { Type = rnd.Next(2) == 0 ? Cmd.Tax : Cmd.Ration, Arg = (byte)rnd.Next(6) }); break;
                case 6: c.Issue(new Command { Type = Cmd.Build, Ids = new[] { mine[mine.Count - 1].Id }, Arg = (byte)Defs.Supply[rnd.Next(Defs.Supply.Length)], X = mine[0].X / 1024 + rnd.Next(-6, 7), Y = mine[0].Y / 1024 + rnd.Next(-6, 7), Target = rnd.Next(-2, 8) }); break;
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

    /// <summary>Zwei Menschen und zwei Computer auf Inseln: Zufällige, auch unsinnige Schiffsbefehle dürfen die Welten nicht auseinanderlaufen lassen.</summary>
    static void SeaNetTests()
    {
        Console.WriteLine("Netzwerk auf See: 2 Menschen + 2 KI über TCP"); const int F = 1024; var setup = Setup(4, 21, MapType.Inseln); setup.PointLimit = 0; setup.Slots[0].Type = SlotType.Human; setup.Slots[1].Type = SlotType.Open; setup.Slots[0].Faction = Faction.Normannen; setup.Slots[1].Faction = Faction.Byzantiner;
        var server = new GameServer(setup, "See", false, 0); var cs = new List<GameClient> { new GameClient("127.0.0.1", server.Port, "Gastgeber", server.HostToken) }; Until(() => cs[0].State == ClientState.Lobby, cs); cs.Add(new GameClient("127.0.0.1", server.Port, "Anna")); Until(() => cs[1].State == ClientState.Lobby, cs); cs[1].SetReady(true); Until(() => cs[0].Ready[cs[1].Slot], cs); cs[0].StartGame();
        var sums = new[] { new Dictionary<int, uint>(), new Dictionary<int, uint>() }; int fleet = 0, aboard = 0, landed = 0; var seen = new SortedSet<Kind>();
        for (int i = 0; i < 2; i++)
        {
            // Volle Lager und alle Epochen für jeden, auf allen Rechnern im selben Takt
            int me = i; cs[i].Ticked += () =>
            {
                var w = cs[me].World; if (w.Tick == 10) foreach (var p in w.Players) if (p.Active) { p.Era = 3; for (int k = 0; k < 4; k++) p.Stock[k] += 6000; int huts = 0; for (int q = 0; q < 900 && huts < 5; q++) { int x = p.StartX - 15 + q % 30, y = p.StartY - 15 + q / 30; if (w.CanPlace(p.Id, Kind.Hut, x, y)) { w.AddBuilding(Kind.Hut, p.Id, x, y, true); huts++; } } }
                if (w.Tick % 50 == 0) sums[me][w.Tick] = w.Checksum(); if (me > 0) return; int ships = 0; foreach (var u in w.Units) if (u.Owner == cs[0].Slot || u.Owner == cs[1].Slot) { if (u.IsShip) { ships++; seen.Add(u.Kind); aboard = Math.Max(aboard, u.Crew?.Count ?? 0); } else if (u.Inside == 0 && w.IsleOf(u) is int isle && isle != 0 && isle != w.IsleAt(w.Players[u.Owner].StartX, w.Players[u.Owner].StartY)) landed++; } fleet = Math.Max(fleet, ships);
            };
        }
        var rnd = new Random(9); var hold = new int[2]; void Orders(GameClient c)
        {
            var w = c.World; if (w.Tick < 12) return; var mine = w.Units.FindAll(u => u.Owner == c.Slot && u.Inside == 0); var ships = mine.FindAll(u => u.IsShip); var men = mine.FindAll(u => !u.IsShip); var docks = w.Buildings.FindAll(b => b.Owner == c.Slot && b.Kind == Kind.Harbor); var hall = w.Buildings.Find(b => b.Owner == c.Slot && b.Kind == Kind.Hall); var me = w.Players[c.Slot]; int[] Ids(List<Entity> l) => l.ConvertAll(u => u.Id).ToArray();
            Entity One(List<Entity> l) => l[rnd.Next(l.Count)]; void Send(Cmd t, int[] ids, int target = 0, int x = 0, int y = 0, int arg = 0) => c.Issue(new Command { Type = t, Ids = ids, Target = target, X = x, Y = y, Arg = (byte)arg }); int Any() => rnd.Next(w.Size) * F + 512;
            if (docks.Count < 2 && men.Count > 0) for (int n = 0; n < 400; n++) { int x = me.StartX + rnd.Next(-30, 31), y = me.StartY + rnd.Next(-30, 31); if (w.CanPlace(c.Slot, Kind.Harbor, x, y)) { Send(Cmd.Build, Ids(men.FindAll(u => u.Kind == Kind.Settler)), 0, x, y, (int)Kind.Harbor); break; } }
            // Wer einsteigt oder übersetzt, bekommt Zeit dafür; danach geht es an eine fremde Küste
            int wait = hold[c.Slot]; if (wait > 0 && w.Tick >= wait) { hold[c.Slot] = -(w.Tick + 1200); var goal = w.Players[(c.Slot + rnd.Next(1, 4)) % 4]; bool mid = rnd.Next(2) == 0; Send(Cmd.Unload, Ids(ships), 0, (mid ? w.Size / 2 : goal.StartX) * F, (mid ? w.Size / 2 : goal.StartY) * F, rnd.Next(1, 3)); return; } if (wait < 0 && w.Tick >= -wait) hold[c.Slot] = wait = 0;
            switch (rnd.Next(wait != 0 ? 3 : 13))
            {
                case 0: case 1: case 2: if (docks.Count > 0) { var d = One(docks); Send(Cmd.Train, new[] { d.Id }, arg: (int)d.Def.Trains[rnd.Next(d.Def.Trains.Length)]); } break;
                case 3: if (hall != null) { Send(Cmd.Train, new[] { hall.Id }, arg: (int)Kind.Settler); if (men.Count > 0) Send(Cmd.Build, Ids(men), 0, me.StartX + rnd.Next(-9, 10), me.StartY + rnd.Next(-9, 10), (int)Kind.Hut); } break;
                case 4: if (ships.Count > 0) { var fish = w.Nodes.FindAll(e => e.Kind.Fishy()); Send(Cmd.Gather, Ids(mine), One(rnd.Next(4) == 0 || fish.Count == 0 ? w.Nodes : fish).Id); } break;
                case 5: if (ships.Count > 0) { var s = One(ships); Send(Cmd.Build, Ids(ships), 0, (s.X >> 10) + rnd.Next(-5, 6), (s.Y >> 10) + rnd.Next(-5, 6), (int)Kind.Weir); } break;
                case 6: if (ships.Count > 0 && men.Count > 0) { var s = ships.FindAll(u => u.Crew != null); Send(Cmd.Board, Ids(men), One(s.Count > 0 && rnd.Next(4) > 0 ? s : w.Units).Id); hold[c.Slot] = w.Tick + 500; } break;
                case 7: case 8: if (ships.Count > 0) Send(Cmd.Unload, Ids(ships), 0, Any(), Any(), rnd.Next(256)); break;
                case 9: if (ships.Count > 0) Send(rnd.Next(2) == 0 ? Cmd.Move : Cmd.AttackMove, Ids(ships), 0, Any(), Any()); break;
                case 10: if (ships.Count > 0) Send(Cmd.Attack, Ids(mine), One(rnd.Next(2) == 0 ? w.Buildings : w.Units).Id); break;
                case 11: if (docks.Count > 0) { Send(Cmd.Rally, new[] { One(docks).Id }, rnd.Next(2) == 0 ? One(w.Nodes).Id : 0, Any(), Any()); Send(Cmd.Research, new[] { One(docks).Id }, arg: rnd.Next(30)); Send(Cmd.Assist, Ids(mine), One(docks).Id); } break;
                // Unsinn: fremde Schiffe, unmögliche Orte und Werte
                case 12: var odd = (Cmd)rnd.Next((int)Cmd.Ration + 1); if (odd != Cmd.Resign && odd != Cmd.Delete) Send(odd, Ids(rnd.Next(2) == 0 ? w.Units : w.Buildings), One(w.Units).Id, rnd.Next(3) == 0 ? int.MinValue : Any(), rnd.Next(3) == 0 ? int.MaxValue : -Any(), rnd.Next(256)); break;
            }
        }
        int k = 0; bool ran = Until(() => { if (k++ % 12 == 0) foreach (var c in cs) if (c.State == ClientState.Running) Orders(c); return cs.TrueForAll(c => c.State == ClientState.Running && c.World.Tick >= 9000); }, cs, 100000, .05);
        int compared = 0; bool equal = true; foreach (var kv in sums[0]) if (sums[1].TryGetValue(kv.Key, out uint o)) { compared++; equal &= o == kv.Value; } Console.WriteLine($"  Info: bis zu {fleet} Schiffe ({string.Join(", ", seen)}), {aboard} an Bord, {landed} Takte auf fremdem Land");
        Check(ran, $"9000 Ticks gespielt (erreicht: {string.Join("/", cs.ConvertAll(c => c.World?.Tick ?? 0))})"); Check(equal && compared > 150 && cs.TrueForAll(c => !c.Desync), $"alle Welten identisch ({compared} Vergleiche)"); Check(fleet > 5 && seen.Count > 3 && aboard > 0 && landed > 0, "Schiffe laufen aus, Leute gehen an Bord und landen an fremder Küste"); 
        // Ein Befehl, den es nicht gibt, kostet nur den Absender die Verbindung
        cs[1].Issue(new Command { Type = (Cmd)77 }); int at = cs[0].World.Tick; Check(Until(() => cs[1].State == ClientState.Failed && cs[0].World.Tick > at + 300, cs, 15000, .05) && cs[0].World.Players[cs[1].Slot].IsAi, "ein ungültiger Befehl trennt nur den, der ihn schickt"); foreach (var c in cs) c.Dispose(); server.Dispose();
    }
}
