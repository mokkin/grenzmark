using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Grenzmark.Net;
using Grenzmark.Sim;

/// <summary>Weiterspielen ohne den Gastgeber: Er geht, stürzt ab, verschwindet oder ist nur eine Weile fort.</summary>
static partial class Program
{
    /// <summary>Ein Kabel zwischen zwei Rechnern, das sich ziehen und wieder einstecken lässt. Hung: Es kommt nichts mehr an, aber niemand merkt es gleich.</summary>
    sealed class Cable : IDisposable
    {
        TcpListener front; readonly int goal; readonly List<(TcpClient A, TcpClient B)> lines = new List<(TcpClient, TcpClient)>(); volatile bool stop; public volatile bool Hung; public int Port { get; private set; }
        public Cable(int goal) { this.goal = goal; Plug(); new Thread(Run) { IsBackground = true }.Start(); }
        public void Plug() { var l = new TcpListener(IPAddress.Loopback, Port); l.Start(); Port = ((IPEndPoint)l.LocalEndpoint).Port; front = l; }
        public void Pull() { var f = front; front = null; f?.Stop(); lock (lines) { foreach (var (a, b) in lines) { a.Client.LingerState = b.Client.LingerState = new LingerOption(true, 0); a.Close(); b.Close(); } lines.Clear(); } }
        void Run()
        {
            var buf = new byte[65536];
            while (!stop)
            {
                try { var f = front; if (f != null && !Hung && f.Pending()) { var a = f.AcceptTcpClient(); var b = new TcpClient(); b.Connect(IPAddress.Loopback, goal); a.NoDelay = b.NoDelay = true; lock (lines) lines.Add((a, b)); } } catch (Exception e) when (e is SocketException || e is InvalidOperationException || e is ObjectDisposedException) { }
                lock (lines) if (!Hung) for (int i = lines.Count - 1; i >= 0; i--) { var (a, b) = lines[i]; try { if (!Pass(a, b) || !Pass(b, a)) { a.Close(); b.Close(); lines.RemoveAt(i); } } catch (Exception e) when (e is SocketException || e is IOException || e is ObjectDisposedException || e is InvalidOperationException) { a.Close(); b.Close(); lines.RemoveAt(i); } }
                Thread.Sleep(1);
            }
            bool Pass(TcpClient from, TcpClient to) { while (from.Client.Poll(0, SelectMode.SelectRead)) { int n = from.GetStream().Read(buf, 0, buf.Length); if (n <= 0) return false; to.GetStream().Write(buf, 0, n); } return true; }
        }
        public void Dispose() { stop = true; Pull(); }
    }
    /// <summary>Alle spielen, und niemand sucht oder wartet.</summary>
    static bool Together(Table t) => t.All.TrueForAll(c => c.State == ClientState.Running && !c.Seeking && !c.CatchingUp && c.Halted == Halt.None);
    static void Brisk(bool on) { GameServer.Count = on ? 400 : 3000; GameServer.Patient = on ? 4000 : 30000; GameServer.Gathering = on ? 3000 : 15000; GameClient.Hope = on ? 700 : 4000; GameClient.Queue = on ? 2500 : 10000; GameClient.Walled = false; }

    static void HeirTests()
    {
        Console.WriteLine("Weiterspielen, wenn der Gastgeber geht"); Brisk(true); Gate.Mirrors = Array.Empty<string>();
        using (var t = new Table(Circle(4, 1), "Anna", "Bo", "Cleo"))
        {
            t.Wild = true; Check(t.Start() && t.Run(300) && t.Until(() => t.All.TrueForAll(c => c.HostSlot == 0), 3000), "Partie zu viert läuft"); var host = t.Host; var anna = t["Anna"]; var bo = t["Bo"]; var cleo = t["Cleo"]; Check(new[] { anna, bo, cleo }.All(c => c.Successor == anna.Slot), "alle wissen, wer die Nächste wäre"); int leaps = bo.Leaps, slot = host.Slot; t.News.Clear();
            int at = Environment.TickCount; t.Leave(host); t.Server.Dispose(); Check(t.Until(() => anna.Server != null && t.All.TrueForAll(c => c.Halted == Halt.Heir && c.HaltedBy == anna.Slot || c.Halted == Halt.None && !c.Seeking), 3000), "Anna übernimmt sofort"); Check(t.Until(() => Together(t), 5000), $"nach {Environment.TickCount - at} ms geht es zu dritt weiter " + string.Join(" ", t.All.Select(c => c.Error)));
            Check(t.Run(300) && t.Equal && t.Ai(slot) && t.News.Contains("Gastgeber ist gegangen. Der Computer übernimmt.") && bo.Leaps == leaps && t.All.TrueForAll(c => !c.World.Players[c.Slot].IsAi) && anna.IsHost && !bo.IsHost, $"mit derselben Welt, nur den Gastgeber vertritt der Computer ({t.Compared} Vergleiche) " + string.Join(" ", t.News) + t.Odd);
            // Der Alte kommt als Gast zurück
            t.Server = anna.Server; t.News.Clear(); var back = t.Join("Gastgeber", 1); Check(t.Until(() => Together(t), 6000) && back.Slot == slot && !back.IsHost && t.Run(100) && t.News.Contains("Gastgeber ist zurück.") && t.Equal, "der frühere Gastgeber kommt als Gast auf seinen Platz zurück " + back.Error + t.Odd);
            // Und noch einmal, mitten in einer Pause: Sie bleibt bestehen
            Check(t.Until(() => bo.Successor == bo.Slot && bo.HostSlot == anna.Slot, 3000), "nun ist Bo der Nächste"); cleo.Pause(true); t.Until(() => bo.Halted == Halt.Asked, 1000); t.Leave(anna); Check(t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.Asked && c.HaltedBy == cleo.Slot && !c.Seeking && !c.CatchingUp), 6000) && t.Still() && bo.Server != null, "hatte jemand angehalten, steht die Partie auch beim Nächsten"); back.Pause(false); Check(t.Until(() => Together(t), 3000) && t.Run(200) && t.Equal && t.Ai(anna.Slot), $"bis jemand weiterspielen lässt ({t.Compared} Vergleiche)" + t.Odd);
            // Bis nur noch einer da ist
            t.Leave(bo); Check(t.Until(() => Together(t), 6000) && t.Run(100) && t.Equal, "auch Bo geht"); var last = t.All.Find(c => c.Server == null); t.Leave(t.All.Find(c => c.Server != null)); Check(t.Until(() => Together(t) && t.All.Count == 1 && last.Server != null, 5000) && t.Run(100) && last.World.Players.Count(p => p.Active && !p.IsAi) == 1, "die Letzte spielt allein mit den Computern zu Ende");
        }
        // Überfallmodus, mit einer Zuschauerin
        using (var t = new Table(Circle(2, 1, 12, true), "Anna"))
        {
            var eva = t.Join("Eva", 20, true); t.Wild = true; Check(t.Start() && t.Run(300) && eva.Spectating && t.Until(() => eva.Successor == 1, 3000), "Überfälle zu zweit, eine sieht zu"); t.Leave(t.Host); t.Server.Dispose(); Check(t.Until(() => Together(t), 6000) && t.Run(300) && t.Equal && eva.Slot < 0 && eva.Server == null, $"Anna hält die Burg allein mit dem Computer, die Zuschauerin ist weiter dabei ({t.Compared} Vergleiche) " + eva.Error + t.Odd);
            t.Leave(t["Anna"]); Check(t.Until(() => eva.Seeking, 2000) && eva.Server == null, "geht auch Anna, kann eine Zuschauerin nicht weiterspielen");
        }
        // Der Warteraum endet mit dem Gastgeber, ebenso das Sammeln vor dem Fortsetzen
        using (var t = new Table(Circle(2, 0), "Anna")) { var anna = t["Anna"]; t.Leave(t.Host); t.Server.Dispose(); Check(t.Until(() => anna.State == ClientState.Failed, 3000) && anna.Error == "Der Gastgeber hat den Warteraum geschlossen.", "Warteraum: " + anna.Error); }
        {
            var g = new SaveGame { Setup = Setup(2, 8, MapType.Heide) }; g.Setup.Slots[0].Type = g.Setup.Slots[1].Type = SlotType.Human; for (int i = 0; i < 200; i++) g.Turns.Add(new List<Command>());
            using (var t = new Table(new GameServer(g, "Test", true, 0), 1, g)) { var anna = t.Join("Anna", 2); t.Until(() => anna.State == ClientState.Running && !anna.CatchingUp && anna.Halted == Halt.Gather, 9000); t.Leave(t.Host); t.Server.Dispose(); Check(t.Until(() => anna.State == ClientState.Failed, 3000) && anna.Error == "Der Gastgeber hat die Partie geschlossen.", "beim Sammeln: " + anna.Error); }
        }
        // Entschieden ist entschieden: Dann sucht niemand mehr
        using (var t = new Table(Circle(2, 0), "Anna")) { t.Start(); t.Run(40); var anna = t["Anna"]; t.Host.Issue(new Command { Type = Cmd.Resign }); Check(t.Until(() => t.All.TrueForAll(c => c.World.Over), 5000), "die Partie ist entschieden"); t.Leave(t.Host); t.Server.Dispose(); Check(t.Until(() => anna.Adrift, 3000) && anna.State == ClientState.Running && !anna.Seeking && anna.Server == null, "danach bleibt das Ergebnis stehen, auch wenn der Gastgeber geht"); }
        Brisk(false);
    }

    static void LossTests()
    {
        Console.WriteLine("Weiterspielen, wenn der Gastgeber ausfällt"); Brisk(true); Gate.Mirrors = Array.Empty<string>();
        using (var t = new Table(Circle(4, 0), "Anna", "Bo", "Cleo"))
        {
            t.Wild = true; t.Start(); t.Run(200); t.Until(() => t.All.TrueForAll(c => c.HostSlot == 0), 3000); var anna = t["Anna"]; var bo = t["Bo"]; var cleo = t["Cleo"]; int slot = t.Host.Slot; t.News.Clear(); int at = Environment.TickCount; t.Server.Kill(); t.Crash(t.Host); Check(t.Until(() => t.All.TrueForAll(c => c.Halted == Halt.Heir && c.HaltedBy == anna.Slot) || Together(t), 4000), "stürzt sein Rechner ab, übernimmt Anna"); Check(t.Until(() => Together(t), 6000) && t.Run(200) && t.Equal && t.News.Contains("Gastgeber hat die Verbindung verloren. Der Computer übernimmt."), $"und es geht nach {Environment.TickCount - at} ms weiter ({t.Compared} Vergleiche) " + string.Join(" ", t.News) + t.Odd);
            // Zwei auf einmal: Der Nächste merkt, dass auch die Zweite fort ist
            t.Until(() => bo.Successor == bo.Slot && bo.HostSlot == anna.Slot && cleo.Successor == bo.Slot, 3000); var dora = t.Watch(new GameClient("127.0.0.1", anna.Server.Port, "Dora") { Id = 9 }); Check(t.Until(() => Together(t) && dora.Slot == slot, 6000) && t.Until(() => dora.Successor == bo.Slot, 3000), "eine Neue kommt dazu"); at = Environment.TickCount; t.Crash(bo); t.Crash(anna); Check(t.Until(() => cleo.Server != null && Together(t), 9000) && t.Run(100) && t.Equal && cleo.Server != null && dora.Server == null, $"fallen zwei zugleich aus, ist die Dritte dran, nach {Environment.TickCount - at} ms " + cleo.Error + dora.Error + t.Odd);
        }
        using (var t = new Table(Circle(4, 0), "Anna", "Bo", "Cleo"))
        {
            // Niemand findet rechtzeitig zur Nachfolgerin, dann doch noch einer
            t.Start(); t.Run(100); t.Until(() => t.All.TrueForAll(c => c.HostSlot == 0), 3000); var anna = t["Anna"]; var bo = t["Bo"]; int cleo = t["Cleo"].Slot; t.All.Remove(bo); t.All.Remove(t["Cleo"]); t.Server.Kill(); t.Crash(t.Host); Check(t.Until(() => anna.Halted == Halt.Heir && anna.WaitsFor < 0 && anna.Server != null, 9000) && t.Still(), "kommt niemand, wartet Anna ohne Frist");
            t.All.Add(bo); Check(t.Until(() => anna.Seats[bo.Slot] == Seat.Here && anna.WaitsFor > 0 && bo.WaitsFor > 0, 9000), "findet Bo doch noch hin, läuft für die Übrigen eine neue Frist"); Check(t.Until(() => Together(t), 9000) && t.Run(100) && t.Equal && t.Ai(cleo) && !t.Ai(bo.Slot), $"danach geht es von selbst weiter ({t.Compared} Vergleiche)" + t.Odd);
        }
        // Das Kabel des Gastgebers: Er merkt selbst nichts und steckt es später wieder ein
        using (var t = new Table(Circle(3, 0), "Anna", "Bo"))
        {
            t.Start(); t.Run(200); t.Until(() => t.All.TrueForAll(c => c.HostSlot == 0), 3000); var anna = t["Anna"]; var bo = t["Bo"]; var host = t.Host; int at = Environment.TickCount; t.Server.Frozen = true; t.All.Remove(host); Check(t.Until(() => Together(t) && anna.Server != null, 20000), $"schweigt er nur, dauert es länger: {(Environment.TickCount - at) / 1000.0:0.0} s"); t.Run(60);
            t.Server.Frozen = false; t.All.Add(host); Check(t.Until(() => Together(t) && host.Server == null && host.Slot == 0, 9000), "steckt er das Kabel wieder ein, schließt er sich der weitergeführten Partie an "); Check(t.Run(200) && t.Equal && !host.World.Players[0].IsAi, $"und spielt dort seinen Platz weiter ({t.Compared} Vergleiche)" + t.Odd);
        }
        // Nur eine ist abgeschnitten. Sie gründet vorsorglich, wartet aber und kehrt zurück
        using (var t = new Table(new GameServer(Circle(3, 0), "Test", true, 0), 1, null))
        using (var cable = new Cable(t.Server.Port))
        {
            var anna = t.Watch(new GameClient("127.0.0.1", cable.Port, "Anna") { Id = 2 }); t.Until(() => anna.State == ClientState.Lobby, 3000); var bo = t.Join("Bo", 3); t.Until(() => bo.Setup != null && anna.Setup != null, 1000); t.Start(); t.Run(200); t.Until(() => t.All.TrueForAll(c => c.HostSlot == 0), 3000);
            cable.Pull(); t.All.Remove(anna); GameServer.Patient = 1500; var alone = new Table(anna); Check(alone.Until(() => anna.Server != null && anna.Halted == Halt.Heir, 5000), "abgeschnitten und an der Reihe: Anna hält die Partie bereit"); alone.Until(() => false, 1000); Check(anna.Halted == Halt.Heir && bo.HostSlot == 0, "macht aber nicht von selbst allein weiter"); cable.Plug(); t.All.Add(anna); Check(t.Until(() => Together(t) && anna.Server == null, 9000) && t.Run(200) && t.Equal && t.Host.Server != null && !t.Host.World.Players[anna.Slot].IsAi, $"kommt das Netz zurück, spielt sie wieder beim Gastgeber ({t.Compared} Vergleiche) " + t.Odd);
            // Dasselbe, aber sie will nicht warten
            cable.Pull(); t.All.Remove(anna); alone.Until(() => anna.Server != null && anna.Halted == Halt.Heir, 5000); int tick = anna.World.Tick; anna.Pause(false); Check(alone.Until(() => anna.Halted == Halt.None && anna.World.Tick > tick + 40 && anna.World.Players[0].IsAi, 6000), "auf Wunsch spielt sie allein weiter"); anna.Dispose();
        }
        // Wer mehr gehört hat, gibt es weiter
        {
            var w = new World(Circle(3, 0)); w.Setup.Slots[1].Type = w.Setup.Slots[2].Type = SlotType.Human; w = new World(w.Setup); var turns = new List<List<Command>>(); var dice = new Random(5); while (turns.Count < 400) { var turn = new List<Command>(); for (int i = 0; i < 3; i++) turn.AddRange(Whims(w, i, dice)); turns.Add(turn); w.Step(turn); w.Step(null); w.Events.Clear(); }
            SaveGame Until_(int n, int slot) { var g = new SaveGame { Setup = w.Setup, Slot = slot, Net = true }; g.Turns.AddRange(turns.Take(n)); for (uint i = 0; i < 3; i++) g.Marks[i] = GameServer.MarkOf(i + 1, w.Setup.Seed); return g; }
            var door = new TcpListener(IPAddress.Loopback, 0); door.Start(); var less = Until_(380, 1); using (var t = new Table(new GameServer(new Estate { Save = less, Door = door, Name = "Test", Eyes = Eyes.Live, Old = 0, Parted = true }), 2, less, "Anna")) { t.Until(() => t.Host.State == ClientState.Running && !t.Host.CatchingUp, 9000); int before = t.Host.World.Tick; var bo = t.Join("Bo", 3, false, Until_(400, 2)); Check(t.Until(() => Together(t), 9000) && before == 760 && t.Run(20) && t.Equal && bo.Leaps == 0, "Runden, die nur noch einer gehört hat, gehen nicht verloren " + t.Odd); var save = t.Host.Save(); Check(save.Turns.Take(400).Zip(turns, (a, b) => a.Count == b.Count && a.Zip(b, (x, y) => x.Type == y.Type && x.Player == y.Player && x.X == y.X && x.Target == y.Target).All(q => q)).All(q => q), "sie stehen beim neuen Gastgeber im Verlauf"); }
        }
        Brisk(false);
    }

    static void FarHeirTests()
    {
        Console.WriteLine("Weiterspielen ohne den Gastgeber: über das Internet"); Brisk(true);
        using (var one = new Mirror()) using (var two = new Mirror())
        {
            Gate.Mirrors = new[] { one.At, two.At }; GameClient.Walled = true; using (var t = new Table(new GameServer(Open(3), "Test", true, 0), 1, null))
            {
                t.Server.GoOnline(); var on = t.Server.Online; t.Until(() => on.Code != "", 12000); var inv = Invite.Find(on.Code); GameClient Far(string name, ulong id) { var c = t.Watch(new GameClient(new Visit(Invite.Find(inv.ToString()), 0), name) { Id = id }); t.Until(() => c.State == ClientState.Lobby && c.Setup != null, 8000); return c; }
                var anna = Far("Anna", 2); var bo = Far("Bo", 3); var cleo = t.Join("Cleo", 4); t.Wild = true; Check(t.Start() && t.Run(200) && t.Until(() => t.All.TrueForAll(c => c.HostSlot == 0), 4000), "zwei mit Einladung, eine im eigenen Netz"); t.Until(() => false, 5000); int at = Environment.TickCount; t.Server.Kill(); t.Crash(t.Host); Check(t.Until(() => anna.Server != null && Together(t), 20000) && t.Run(200) && t.Equal, $"fällt der Gastgeber aus, finden sie sich ohne ihn, nach {Environment.TickCount - at} ms ({t.Compared} Vergleiche) " + t.Odd);
                Check(anna.Server.Online != null && t.Until(() => anna.Server.Online.Code != "", 9000), "die neue Gastgeberin kann weiter einladen"); var back = t.Watch(new GameClient(new Visit(Invite.Find(anna.Server.Online.Code), 0), "Gastgeber") { Id = 1 }); Check(t.Until(() => Together(t), 12000) && back.Slot == 0 && t.Run(100) && t.Equal, "auch den alten Gastgeber " + back.Error + t.Odd);
                // Geht sie ordentlich, ist der Übergang kaum zu merken
                t.Until(() => bo.HostSlot == anna.Slot, 4000); t.Until(() => false, 3000); at = Environment.TickCount; t.Leave(anna); Check(t.Until(() => t.All.Exists(c => c.Server != null) && Together(t), 15000) && t.Run(100) && t.Equal, $"und weiter zum Nächsten, nach {Environment.TickCount - at} ms " + t.Odd);
            }
        }
        // Nur über den Vermittler: Der Raum geht auf die neue Gastgeberin über
        Gate.Mirrors = Array.Empty<string>(); using (var broker = new Broker(0, "geheim")) using (var t = new Table(new GameServer(Open(2), "Test", true, 0), 1, null))
        {
            t.Server.GoOnline($"127.0.0.1:{broker.Port}/geheim"); var on = t.Server.Online; t.Until(() => on.Reach == Grenzmark.Net.Reach.Broker && on.Code != "", 12000); var inv = Invite.Find(on.Code); GameClient Far(string name, ulong id) { var g = new Invite { Key = inv.Key ^ 9, Broker = inv.Broker, Room = inv.Room }; g.Ways.Add(IPEndPoint.Parse("127.0.0.1:9")); var c = t.Watch(new GameClient(new Visit(g, 0), name) { Id = id }); t.Until(() => c.State == ClientState.Lobby && c.Setup != null, 15000); return c; }
            var anna = Far("Anna", 2); var bo = Far("Bo", 3); t.Wild = true; Check(t.Start() && t.Run(100) && t.Until(() => t.All.TrueForAll(c => c.HostSlot == 0 && (c == t.Host || c.Relayed[c.Slot])), 4000), "beide spielen über den Vermittler"); int at = Environment.TickCount; t.Leave(t.Host); Check(t.Until(() => anna.Server != null && Together(t), 25000) && t.Run(100) && t.Equal && broker.Rooms == 1 && anna.Server.Online.Code.Length > 20 && Invite.Find(anna.Server.Online.Code).Room == inv.Room, $"die Partie bleibt im selben Raum, nach {Environment.TickCount - at} ms " + t.Odd);
        }
        Brisk(false);
    }
}
