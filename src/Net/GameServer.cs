using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Grenzmark.Sim;

namespace Grenzmark.Net
{
    /// <summary>
    /// Verwaltet Warteraum und Taktung. Simuliert selbst nichts: sammelt je Runde die Befehle
    /// aller Spieler und verteilt sie in fester Reihenfolge (Lockstep). Läuft im eigenen Thread.
    /// </summary>
    public sealed class GameServer : IDisposable
    {
        sealed class Peer
        {
            public Link Link; public int Slot = -1; public bool Host, Ready, Playing; public int Ping = -1;
            public int NextTurn, FirstTurn;
            /// <summary>Wer eben erst eingestiegen ist, schuldet frühere Runden nicht.</summary>
            public bool NextTurnDue(int turn) => turn >= FirstTurn;
            public readonly Dictionary<int, List<Command>> Turns = new Dictionary<int, List<Command>>();
        }

        readonly TcpListener listener;
        readonly Thread thread;
        readonly List<Peer> peers = new List<Peer>();
        readonly GameSetup setup;
        readonly string gameName;
        readonly bool lan;
        readonly int startTurn, seat;
        readonly Dictionary<int, uint> sums = new Dictionary<int, uint>();
        readonly List<Command> injected = new List<Command>();
        // Für Nachzügler: Startdaten und alle bisherigen Runden
        GameSetup started;
        readonly List<List<Command>> past = new List<List<Command>>();
        readonly bool[] dead = new bool[GameSetup.MaxPlayers];
        int delay;
        /// <summary>So viele Runden im Voraus werden Befehle erteilt.</summary>
        public int Delay => delay;
        volatile bool stop; volatile Online online; long told;
        bool running, desync;
        int nextBundle;
        long bundleAt;
        public string HostToken { get; } = Guid.NewGuid().ToString("N");
        public int Port { get; }

        /// <param name="lan">true: im Netzwerk erreichbar; false: nur dieser Rechner (Einzelspieler).</param>
        /// <param name="seat">Platz des Gastgebers; −1 = der erste, der einem Menschen gehört.</param>
        public GameServer(GameSetup setup, string gameName, bool lan, int port, int startTurn = 0, int seat = -1)
        {
            this.setup = setup; this.gameName = gameName; this.lan = lan; this.startTurn = startTurn; this.seat = seat;
            listener = new TcpListener(lan ? IPAddress.Any : IPAddress.Loopback, port);
            listener.Start();
            Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            thread = new Thread(Run) { IsBackground = true, Name = "Grenzmark-Server" };
            thread.Start();
        }

        /// <summary>Gäste aus dem Internet; null, solange die Partie nur im eigenen Netz offen ist.</summary>
        public Online Online => online;
        /// <summary>Öffnet die Partie für Gäste mit Einladung, auf Wunsch auch über einen Vermittler. Ein zweiter Aufruf tauscht nur den Vermittler aus.</summary>
        public void GoOnline(string broker = "") { if (!lan || stop) return; if (online == null) online = new Online(Protocol.DefaultPort, broker); else online.Use(broker); }

        void Admit(Link l) { if (peers.Count >= 16) { l.Send(Msg.Reject, w => w.Write("Der Server ist voll.")); l.Dispose(); } else peers.Add(new Peer { Link = l }); }

        void Run()
        {
            UdpClient udp = null; long lastBeacon = 0;
            try
            {
                if (lan) { try { udp = new UdpClient { EnableBroadcast = true }; } catch (SocketException) { } }
                while (!stop)
                {
                    while (listener.Pending())
                    {
                        // Wer beim Anklopfen gleich wieder auflegt, darf die laufende Partie nicht stören
                        TcpClient c = null; Link l;
                        try { c = listener.AcceptTcpClient(); l = new Link(new TcpPipe(c)); }
                        catch (Exception e) when (e is SocketException || e is InvalidOperationException || e is IOException) { c?.Close(); break; }
                        Admit(l);
                    }
                    while (online != null && online.Accept(out var far)) Admit(new Link(far));
                    for (int i = 0; i < peers.Count; i++) { var p = peers[i]; p.Link.Poll((m, r) => Handle(p, m, r)); if (lan && p.Link.TimedOut) p.Link.Dispose(); }
                    for (int i = peers.Count - 1; i >= 0; i--) if (peers[i].Link.Closed) { var p = peers[i]; peers.RemoveAt(i); Left(p); }
                    if (running) Bundle();
                    if (udp != null && Environment.TickCount - lastBeacon > 1000) { lastBeacon = Environment.TickCount; Beacon(udp); }
                    if (lan && Environment.TickCount64 - told > 2000) { told = Environment.TickCount64; TellPings(); }
                    Thread.Sleep(2);
                }
            }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
            finally
            {
                foreach (var p in peers) p.Link.Dispose();
                udp?.Dispose(); online?.Dispose();
                try { listener.Stop(); } catch (SocketException) { }
            }
        }

        void Beacon(UdpClient udp)
        {
            using (var ms = new MemoryStream())
            {
                var w = new BinaryWriter(ms);
                int open = 0; for (int i = 0; i < GameSetup.MaxPlayers; i++) if (running ? Joinable(i) : setup.Slots[i].Type == SlotType.Open) open++;
                w.Write(Protocol.Magic); w.Write(Protocol.Version); w.Write(Port); w.Write(gameName); w.Write((byte)open); w.Write(running);
                var d = ms.ToArray();
                try { udp.Send(d, d.Length, new IPEndPoint(IPAddress.Broadcast, Protocol.DiscoveryPort)); } catch (SocketException) { }
            }
        }

        void Broadcast(Msg t, Action<BinaryWriter> body = null) { foreach (var p in peers) if (p.Slot >= 0) p.Link.Send(t, body); }
        void SendLobby()
        {
            Broadcast(Msg.Lobby, w =>
            {
                setup.Write(w);
                for (int i = 0; i < GameSetup.MaxPlayers; i++) { var q = peers.Find(p => p.Slot == i); w.Write(q != null && (q.Ready || q.Host)); }
            });
        }

        /// <summary>Laufzeit zu jedem Platz, für alle sichtbar: 0 = der Gastgeber selbst, 65535 = unbekannt. Das oberste Bit sagt, dass es über den Vermittler geht.</summary>
        void TellPings()
        {
            var ms = new ushort[GameSetup.MaxPlayers]; Array.Fill(ms, ushort.MaxValue); foreach (var p in peers) if (p.Slot >= 0) { int t = p.Host ? 0 : p.Link.Rtt >= 0 ? p.Link.Rtt : p.Ping; if (t >= 0) ms[p.Slot] = (ushort)(Math.Min(t, 9999) | (p.Link.Relayed ? 0x8000 : 0)); }
            Broadcast(Msg.Pings, w => { foreach (ushort t in ms) w.Write(t); });
        }

        void Handle(Peer p, Msg m, BinaryReader r)
        {
            if (p.Slot < 0)
            {
                if (m != Msg.Hello || r.ReadInt32() != Protocol.Magic) { p.Link.Dispose(); return; }
                if (r.ReadInt32() != Protocol.Version) { p.Link.Send(Msg.Reject, w => w.Write("Der Gastgeber hat eine andere Fassung des Spiels. Alle brauchen dieselbe.")); p.Link.Dispose(); return; }
                string name = Protocol.Clean(r.ReadString(), 20), token = r.ReadString();
                p.Host = token == HostToken;
                if (running) { JoinRunning(p, name); return; }
                int slot = p.Host ? seat >= 0 ? seat : Array.FindIndex(setup.Slots, s => s.Type == SlotType.Human) : Array.FindIndex(setup.Slots, s => s.Type == SlotType.Open);
                if (slot < 0) { p.Link.Send(Msg.Reject, w => w.Write("Kein freier Platz.")); p.Link.Dispose(); return; }
                p.Slot = slot;
                setup.Slots[slot].Type = SlotType.Human;
                setup.Slots[slot].Name = name == "" ? "Spieler " + (slot + 1) : name;
                p.Link.Send(Msg.Welcome, w => { w.Write((byte)slot); w.Write(p.Host); });
                SendLobby();
                return;
            }
            switch (m)
            {
                case Msg.Configure:
                    if (!p.Host || running) return;
                    var n = GameSetup.Read(r);
                    setup.Map = n.Map; setup.PointLimit = n.PointLimit; setup.Seed = n.Seed; setup.Glory = n.Glory; setup.Waves = n.Waves; setup.Fury = n.Fury;
                    for (int i = 0; i < GameSetup.MaxPlayers; i++)
                    {
                        var cur = setup.Slots[i]; var want = n.Slots[i];
                        var holder = peers.Find(q => q.Slot == i);
                        if (holder != null)
                        {
                            // Belegte Plätze: Gastgeber darf entfernen oder das Team setzen
                            cur.Team = want.Team;
                            if (holder.Host || want.Type == SlotType.Human) { if (holder.Host) cur.Faction = want.Faction; continue; }
                            holder.Link.Send(Msg.Reject, w => w.Write("Der Gastgeber hat dich entfernt."));
                            holder.Slot = -1; holder.Link.Dispose();
                        }
                        if (want.Type == SlotType.Human) want.Type = SlotType.Open;
                        if (want.Type == SlotType.Ai) want.Name = "Computer " + (i + 1); else want.Name = "";
                        setup.Slots[i] = want;
                    }
                    SendLobby();
                    break;
                case Msg.SetSlot:
                    if (running) return;
                    byte f = r.ReadByte(), t = r.ReadByte();
                    if (f >= Defs.FactionNames.Length && (Faction)f != GameSetup.Lot || t >= GameSetup.MaxPlayers) return;
                    setup.Slots[p.Slot].Faction = (Faction)f; setup.Slots[p.Slot].Team = t;
                    SendLobby();
                    break;
                case Msg.Ready: if (!running) { p.Ready = r.ReadBoolean(); SendLobby(); } break;
                case Msg.StartGame: if (p.Host && !running) TryStart(p); break;
                case Msg.Turn:
                    if (!running || !p.Playing) return;
                    int turn = r.ReadInt32();
                    if (turn != p.NextTurn || p.Turns.Count > 100) { p.Link.Dispose(); return; }
                    var list = Command.ReadList(r);
                    list.RemoveAll(c => c.Type == Cmd.ToAi || c.Type == Cmd.ToHuman);
                    if (list.Count > 200) list.RemoveRange(200, list.Count - 200);
                    foreach (var c in list) c.Player = (byte)p.Slot;     // Absender bestimmt der Server
                    p.Turns[turn] = list; p.NextTurn++;
                    int sumTurn = r.ReadInt32(); uint sum = r.ReadUInt32();
                    if (sumTurn >= 0 && !desync)
                    {
                        if (!sums.TryGetValue(sumTurn, out uint other)) { sums[sumTurn] = sum; sums.Remove(sumTurn - 200); }
                        else if (other != sum) { desync = true; Broadcast(Msg.Desync, w => w.Write(sumTurn)); }
                    }
                    break;
                case Msg.Chat:
                    string text = Protocol.Clean(r.ReadString(), 160);
                    if (text != "") Broadcast(Msg.ChatLine, w => { w.Write((byte)p.Slot); w.Write(text); });
                    break;
                case Msg.CaughtUp:
                    if (!running || p.Playing) return;
                    // Ab hier gehört der Platz dem neuen Mitspieler; seine erste Runde liegt weit genug in der Zukunft
                    p.Playing = true; p.NextTurn = p.FirstTurn = nextBundle + delay;
                    injected.Add(new Command { Type = Cmd.ToHuman, Player = (byte)p.Slot });
                    p.Link.Send(Msg.Activate, w => w.Write(p.NextTurn));
                    break;
                case Msg.SlotDead: { int d = r.ReadByte(); if (p.Host && d < dead.Length) dead[d] = true; break; }
                case Msg.Ping: if (r.BaseStream.Length - r.BaseStream.Position >= 2) p.Ping = Math.Min((int)r.ReadUInt16(), 9999); p.Link.Send(Msg.Ping); break;
            }
        }

        void Left(Peer p)
        {
            if (p.Slot < 0) return;
            if (running) { if (p.Playing) injected.Add(new Command { Type = Cmd.ToAi, Player = (byte)p.Slot }); return; }
            setup.Slots[p.Slot] = new Slot { Type = SlotType.Open, Team = setup.Slots[p.Slot].Team };
            SendLobby();
        }

        void TryStart(Peer host)
        {
            string problem = null;
            foreach (var p in peers) if (p.Slot >= 0 && !p.Host && !p.Ready) problem = setup.Slots[p.Slot].Name + " ist noch nicht bereit.";
            if (setup.ActiveCount < 1) problem = "Es fehlen Spieler."; if (setup.Raid && setup.ActiveCount > GameSetup.MaxDefenders) problem = "Im Überfallmodus halten höchstens fünf die Burg.";
            if (problem != null) { host.Link.Send(Msg.ChatLine, w => { w.Write((byte)255); w.Write(problem); }); return; }
            foreach (var p in peers) if (p.Slot < 0) p.Link.Dispose();
            foreach (var s in setup.Slots) if (s.Type == SlotType.Open) s.Type = SlotType.Closed;
            var dice = new Random(); setup.DrawLots(dice); if (startTurn == 0) setup.Crown(dice); setup.Unite(); running = true;
            // Ein Befehl muss zum Gastgeber und wieder zurück sein, bevor seine Runde beginnt; weite Wege brauchen mehr Vorlauf
            int far = 0; foreach (var p in peers) if (!p.Host) far = Math.Max(far, p.Link.Rtt >= 0 ? p.Link.Rtt : p.Ping); delay = lan ? Math.Clamp(1 + (far + 100) / 100, 3, 8) : 1;
            nextBundle = startTurn + delay; bundleAt = Environment.TickCount;
            foreach (var p in peers) { p.NextTurn = nextBundle; p.Playing = true; }
            started = Clone(setup);
            for (int i = 0; i < delay; i++) past.Add(new List<Command>());
            Broadcast(Msg.Start, w => { setup.Write(w); w.Write(startTurn); w.Write((byte)delay); w.Write(false); });
        }

        static GameSetup Clone(GameSetup s) { var ms = new MemoryStream(); s.Write(new BinaryWriter(ms)); ms.Position = 0; return GameSetup.Read(new BinaryReader(ms)); }

        /// <summary>Frei für Nachzügler ist jeder lebende Platz, den gerade der Computer führt.</summary>
        bool Joinable(int i) => lan && started != null && started.Slots[i].Type >= SlotType.Human && !dead[i] && !peers.Exists(q => q.Slot == i);

        void JoinRunning(Peer p, string name)
        {
            int slot = -1;
            for (int i = 0; i < GameSetup.MaxPlayers && slot < 0; i++) if (Joinable(i)) slot = i;
            if (slot < 0) { p.Link.Send(Msg.Reject, w => w.Write("In dieser Partie ist kein Platz frei. Einsteigen geht nur auf Plätze, die ein Computer führt.")); p.Link.Dispose(); return; }
            p.Slot = slot;
            setup.Slots[slot].Name = name == "" ? "Spieler " + (slot + 1) : name;
            p.Link.Send(Msg.Welcome, w => { w.Write((byte)slot); w.Write(false); });
            p.Link.Send(Msg.Start, w => { started.Write(w); w.Write(0); w.Write((byte)delay); w.Write(true); });
            for (int i = 0; i < GameSetup.MaxPlayers; i++) if (i != slot && setup.Slots[i].Name != started.Slots[i].Name) SendName(p, i);
            for (int at = 0; at < past.Count;)
            {
                // In Blöcken unterhalb der Rahmengröße übertragen
                using (var ms = new MemoryStream())
                {
                    var b = new BinaryWriter(ms); int from = at;
                    while (at < past.Count && ms.Length < 60000) Command.WriteList(b, past[at++]);
                    int n = at - from;
                    p.Link.Send(Msg.History, w => { w.Write(from); w.Write(n); w.Write(ms.ToArray()); });
                }
            }
            foreach (var q in peers) if (q.Slot >= 0) SendName(q, slot);
        }
        void SendName(Peer to, int slot) => to.Link.Send(Msg.PlayerName, w => { w.Write((byte)slot); w.Write(setup.Slots[slot].Name); });

        void Bundle()
        {
            if (!peers.Exists(p => p.Playing)) { stop = true; return; }
            while (true)
            {
                foreach (var p in peers)
                    if (p.Playing && p.NextTurnDue(nextBundle) && !p.Turns.ContainsKey(nextBundle))
                    {
                        if (Environment.TickCount - bundleAt > 1500)
                        {
                            bundleAt = Environment.TickCount;
                            string names = "";
                            foreach (var q in peers) if (q.Playing && q.NextTurnDue(nextBundle) && !q.Turns.ContainsKey(nextBundle)) names += (names == "" ? "" : ", ") + setup.Slots[q.Slot].Name;
                            Broadcast(Msg.Waiting, w => w.Write(names));
                        }
                        return;
                    }
                var all = new List<Command>(injected); injected.Clear();
                peers.Sort((a, b) => a.Slot.CompareTo(b.Slot));
                foreach (var p in peers) if (p.Turns.TryGetValue(nextBundle, out var own)) { all.AddRange(own); p.Turns.Remove(nextBundle); }
                if (lan) past.Add(all);
                int turn = nextBundle++; bundleAt = Environment.TickCount;
                Broadcast(Msg.Bundle, w => { w.Write(turn); Command.WriteList(w, all); });
            }
        }

        public void Dispose() { stop = true; if (thread.IsAlive && Thread.CurrentThread != thread) thread.Join(1000); }
    }
}
