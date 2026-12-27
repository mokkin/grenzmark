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
    public sealed partial class GameServer : IDisposable
    {
        sealed class Peer
        {
            public Link Link; public int Slot = -1, Ping = -1; public string Name = "";
            /// <summary>Id kennt der Rechner von Partie zu Partie, Session nur dieser eine Programmlauf; Mark macht daraus ein Zeichen, das nur in dieser Partie gilt.</summary>
            public ulong Id, Session; public uint Mark;
            /// <summary>In: begrüßt. Watching: sieht nur zu. Playing: führt seinen Platz. Bye: hat sich verabschiedet.</summary>
            public bool In, Host, Watching, Ready, Playing, Bye;
            /// <summary>So viele Runden sind schon unterwegs zu ihm, −1 = er hat noch nicht gesagt, was ihm fehlt; und so weit hat er sie nachgerechnet.</summary>
            public int Sent = -1, At;
            /// <summary>Die nächste Runde, zu der er Befehle schickt. Wer eben erst eingestiegen ist, schuldet frühere als FirstTurn nicht.</summary>
            public int NextTurn, FirstTurn; public readonly Dictionary<int, List<Command>> Turns = new Dictionary<int, List<Command>>();
            /// <summary>Wann er begrüßt wurde und als Wievielter er kam; wie er selbst zu erreichen wäre, falls er die Partie weiterführen muss; und was er zuletzt über die Nachfolge erfahren hat.</summary>
            public long Since; public int Order, Door; public List<IPEndPoint> Homes = new List<IPEndPoint>(), Ways = new List<IPEndPoint>(); public bool Fickle; public byte[] Heirs = Array.Empty<byte>();
        }

        /// <summary>So viele dürfen mitspielen und zusehen; wer gerade erst anklopft, zählt extra.</summary>
        const int MostPeers = 16, MostLinks = 60;
        readonly TcpListener listener;
        readonly Thread thread;
        readonly List<Peer> peers = new List<Peer>();
        readonly GameSetup setup;
        readonly string gameName;
        readonly bool lan;
        volatile bool stop, killed; volatile Online online; bool begun; Eyes eyes = Eyes.Later; int arrivals;
        /// <summary>Für Proben: Der Rechner des Gastgebers antwortet nicht mehr, als hinge sein Kabel in der Luft.</summary>
        internal volatile bool Frozen;
        public string HostToken { get; } = Guid.NewGuid().ToString("N");
        public int Port { get; }

        /// <summary>Eine neue Partie, zuerst als Warteraum.</summary>
        /// <param name="lan">true: im Netzwerk erreichbar; false: nur dieser Rechner (Einzelspieler).</param>
        public GameServer(GameSetup setup, string gameName, bool lan, int port) : this(setup, gameName, lan, Door(lan, port)) { thread.Start(); }
        /// <summary>Setzt eine Partie fort. Allein geht es gleich weiter; im Netz wartet sie, bis der Gastgeber alle beisammen hat.</summary>
        public GameServer(SaveGame save, string gameName, bool lan, int port) : this(save.Setup, gameName, lan, Door(lan, port)) { Resume(save); if (lan) why = Halt.Gather; thread.Start(); }
        /// <summary>Führt eine laufende Partie weiter, deren Gastgeber ausgefallen oder gegangen ist.</summary>
        internal GameServer(Estate e) : this(e.Save.Setup, e.Name, true, e.Door) { eyes = e.Eyes; Resume(e.Save); Inherit(e); thread.Start(); }
        GameServer(GameSetup setup, string gameName, bool lan, TcpListener door)
        {
            this.setup = Clone(setup); this.gameName = gameName; this.lan = lan; listener = door; Port = ((IPEndPoint)door.LocalEndpoint).Port;
            thread = new Thread(Run) { IsBackground = true, Name = "Grenzmark-Server" };
        }
        static TcpListener Door(bool lan, int port) { var l = new TcpListener(lan ? IPAddress.Any : IPAddress.Loopback, port); l.Start(); return l; }
        static GameSetup Clone(GameSetup s) { var ms = new MemoryStream(); s.Write(new BinaryWriter(ms)); ms.Position = 0; var c = GameSetup.Read(new BinaryReader(ms)); c.Rules = s.Rules; return c; }

        /// <summary>Gäste aus dem Internet; null, solange die Partie nur im eigenen Netz offen ist.</summary>
        public Online Online => online;
        /// <summary>Öffnet die Partie für Gäste mit Einladung, auf Wunsch auch über einen Vermittler. Ein zweiter Aufruf tauscht nur den Vermittler aus.</summary>
        public void GoOnline(string broker = "") { if (!lan || stop) return; if (online == null) online = new Online(Protocol.DefaultPort, broker); else online.Use(broker); }

        void Admit(Link l) { var p = new Peer { Link = l, Order = ++arrivals }; if (peers.Count >= MostLinks) Refuse(p, "Der Server ist voll.", No.Later); else peers.Add(p); }

        void Run()
        {
            UdpClient udp = null; long beacon = 0, told = 0, last = Environment.TickCount64;
            try
            {
                if (lan) { try { udp = new UdpClient { EnableBroadcast = true }; } catch (SocketException) { } }
                while (!stop)
                {
                    if (Frozen) { Thread.Sleep(5); continue; }
                    // War der Rechner selbst weggetreten, etwa im Ruhezustand, dann hat nicht die Gegenseite geschwiegen
                    long now = Environment.TickCount64; if (now - last > 2000) foreach (var p in peers) p.Link.LastReceive = now; last = now;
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
                    if (running) { Bundle(); foreach (var p in peers) Flush(p); }
                    if (udp != null && now - beacon > 1000) { beacon = now; Beacon(udp); }
                    if (lan && now - told > 500) { bool slow = now / 2000 != told / 2000; told = now; if (slow) TellPings(); if (running) { if (slow) Tune(); TellSeats(); TellHeirs(); } }
                    // Ist niemand mehr da, hat auch der Server ausgedient
                    if (begun && peers.Count == 0) stop = true; else Thread.Sleep(2);
                }
            }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
            finally
            {
                bool others = running && !decided && peers.Exists(p => p.In && !p.Host); foreach (var p in peers) { if (p.In && !killed) p.Link.Send(Msg.Farewell); p.Link.Dispose(); }
                udp?.Dispose(); online?.Leave(others || killed);
                try { listener.Stop(); } catch (SocketException) { }
            }
        }

        void Beacon(UdpClient udp)
        {
            using (var ms = new MemoryStream())
            {
                var w = new BinaryWriter(ms); int open = 0; for (int i = 0; i < GameSetup.MaxPlayers; i++) if (running ? Joinable(i) : setup.Slots[i].Type == SlotType.Open) open++;
                w.Write(Protocol.Magic); w.Write(Protocol.Version); w.Write(Port); w.Write(gameName); w.Write((byte)open); w.Write((byte)(!running ? 0 : why == Halt.Gather ? 2 : 1)); w.Write((byte)Admits);
                var d = ms.ToArray(); try { udp.Send(d, d.Length, new IPEndPoint(IPAddress.Broadcast, Protocol.DiscoveryPort)); } catch (SocketException) { }
            }
        }

        void Broadcast(Msg t, Action<BinaryWriter> body = null) { foreach (var p in peers) if (p.In) p.Link.Send(t, body); }
        void Refuse(Peer p, string why, No no = No.Never) { p.Link.Send(Msg.Reject, w => { w.Write(why); w.Write((byte)no); }); p.Link.Dispose(); }
        /// <summary>Ein Hinweis vom Server selbst, nur für einen.</summary>
        void Tell(Peer p, string text) => p.Link.Send(Msg.ChatLine, w => { w.Write(Voice); w.Write((byte)0); w.Write(""); w.Write(text); });
        /// <summary>Absender, die keinen Platz haben: der Server selbst, ein Zuschauer.</summary>
        internal const byte Voice = 255, Watcher = 254;
        /// <summary>Im Überfallmodus gibt es nichts zu verraten.</summary>
        Eyes Admits => !lan ? Eyes.None : setup.Raid ? Eyes.Live : eyes;

        void SendLobby()
        {
            Broadcast(Msg.Lobby, w =>
            {
                setup.Write(w); for (int i = 0; i < GameSetup.MaxPlayers; i++) { var q = peers.Find(p => p.Slot == i); w.Write(q != null && (q.Ready || q.Host)); }
                w.Write((byte)eyes); Audience(w);
            });
        }
        void Audience(BinaryWriter w) { var l = peers.FindAll(p => p.In && p.Watching); w.Write((byte)l.Count); foreach (var p in l) w.Write(Called(p)); }
        static string Called(Peer p) => p.Name == "" ? "Zuschauer" : p.Name;

        /// <summary>Laufzeit zu jedem Platz, für alle sichtbar: 0 = der Gastgeber selbst, 65535 = unbekannt. Das oberste Bit sagt, dass es über den Vermittler geht.</summary>
        void TellPings()
        {
            var ms = new ushort[GameSetup.MaxPlayers]; Array.Fill(ms, ushort.MaxValue); foreach (var p in peers) if (p.Slot >= 0) { int t = Far(p); if (t >= 0) ms[p.Slot] = (ushort)(Math.Min(t, 9999) | (p.Link.Relayed ? 0x8000 : 0)); }
            Broadcast(Msg.Pings, w => { foreach (ushort t in ms) w.Write(t); });
        }
        static int Far(Peer p) => p.Host ? 0 : p.Link.Rtt >= 0 ? p.Link.Rtt : p.Ping;

        /// <summary>Ein Rechner stellt sich vor.</summary>
        void Greet(Peer p, BinaryReader r)
        {
            if (r.ReadInt32() != Protocol.Magic) { p.Link.Dispose(); return; }
            if (r.ReadInt32() != Protocol.Version) { Refuse(p, "Der Gastgeber hat eine andere Fassung des Spiels. Alle brauchen dieselbe."); return; }
            p.Name = Protocol.Clean(r.ReadString(), 20); p.Host = r.ReadString() == HostToken; p.Id = r.ReadUInt64(); p.Session = r.ReadUInt64(); var wish = (Wish)r.ReadByte(); uint game = r.ReadUInt32(); int known = r.ReadInt32();
            if (game != 0 && (!running || started.Seed != game)) { Refuse(p, "Hier läuft inzwischen eine andere Partie.", No.Other); return; }
            if (wish == Wish.Ask) { if (running) p.Link.Send(Msg.Claim, w => { w.Write((sbyte)Rank); w.Write(why != Halt.Heir); w.Write(home < 0 ? 0 : marks[home]); }); p.Link.Dispose(); return; }
            if (p.Id == 0) p.Id = p.Session; if (running) p.Mark = MarkOf(p.Id, started.Seed);
            // Dasselbe Programm meldet sich neu, oder derselbe Rechner, und seine alte Verbindung schweigt schon länger: Die hat dann ausgedient
            var twin = peers.Find(q => q != p && q.In && (q.Session == p.Session || running && q.Mark == p.Mark && q.Name == p.Name && q.Link.Silence > 2500)); int seat = -1;
            // Wer sucht, klopft auf mehreren Wegen zugleich an. Der erste gilt
            if (twin != null && !twin.Link.Closed && Environment.TickCount64 - twin.Since < 3000) { Refuse(p, "Du bist schon verbunden.", No.Later); return; }
            if (peers.FindAll(q => q.In).Count >= MostPeers) { Refuse(p, "Der Server ist voll.", No.Later); return; } p.Since = Environment.TickCount64;
            if (twin != null) { p.Order = twin.Order; seat = twin.Slot; if (running && twin.Playing) Miss(seat); twin.In = twin.Playing = false; twin.Slot = -1; twin.Link.Dispose(); }
            if (wish == Wish.Watch && !p.Host)
            {
                if (Admits == Eyes.None) { Refuse(p, "Diese Partie lässt keine Zuschauer ein."); return; }
                p.In = p.Watching = begun = true; Welcome(p); if (running) Brief(p, known); else SendLobby(); return;
            }
            if (running) { Enter(p, known, seat); return; }
            int slot = seat >= 0 ? seat : Array.FindIndex(setup.Slots, s => s.Type == (p.Host ? SlotType.Human : SlotType.Open));
            if (slot < 0) { Refuse(p, "Kein freier Platz."); return; }
            Settle(p, slot);
        }
        /// <summary>Setzt jemanden im Warteraum auf einen Platz.</summary>
        void Settle(Peer p, int slot) { p.Slot = slot; p.In = begun = true; p.Watching = p.Ready = false; setup.Slots[slot].Type = SlotType.Human; setup.Slots[slot].Name = p.Name == "" ? "Spieler " + (slot + 1) : p.Name; Welcome(p); SendLobby(); }
        void Welcome(Peer p) => p.Link.Send(Msg.Welcome, w => { w.Write((byte)(p.Slot < 0 ? 255 : p.Slot)); w.Write(p.Host); w.Write(lan); });

        void Handle(Peer p, Msg m, BinaryReader r)
        {
            if (!p.In) { if (m == Msg.Hello) Greet(p, r); else if (m != Msg.Ping && m != Msg.Bye) p.Link.Dispose(); return; }
            switch (m)
            {
                case Msg.Configure:
                    if (!p.Host || running) return;
                    var n = GameSetup.Read(r); eyes = (Eyes)Math.Min((byte)Eyes.Live, r.ReadByte());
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
                            holder.Slot = -1; Refuse(holder, "Der Gastgeber hat dich entfernt.");
                        }
                        if (want.Type == SlotType.Human) want.Type = SlotType.Open;
                        if (want.Type == SlotType.Ai) want.Name = "Computer " + (i + 1); else want.Name = "";
                        setup.Slots[i] = want;
                    }
                    SendLobby();
                    break;
                case Msg.SetSlot:
                    if (running || p.Slot < 0) return;
                    byte f = r.ReadByte(), t = r.ReadByte();
                    if (f >= Defs.FactionNames.Length && (Faction)f != GameSetup.Lot || t >= GameSetup.MaxPlayers) return;
                    setup.Slots[p.Slot].Faction = (Faction)f; setup.Slots[p.Slot].Team = t;
                    SendLobby();
                    break;
                case Msg.Ready: if (!running && p.Slot >= 0) { p.Ready = r.ReadBoolean(); SendLobby(); } break;
                case Msg.StartGame: if (p.Host && !running) TryStart(p); break;
                case Msg.Watch: Swap(p, r.ReadBoolean()); break;
                case Msg.Chat: Chat(p, r.ReadByte(), Protocol.Clean(r.ReadString(), 160)); break;
                case Msg.Ping: { int ms = r.ReadUInt16(); if (ms != ushort.MaxValue) p.Ping = Math.Min(ms, 9999); p.At = r.ReadInt32(); p.Link.Send(Msg.Ping); break; }
                case Msg.Doors: p.Door = r.ReadUInt16(); p.Homes = Ways.Read(r); p.Ways = Ways.Read(r); p.Fickle = r.ReadBoolean(); break;
                case Msg.Bye: p.Bye = true; p.Link.Dispose(); break;
                default: if (running) Course(p, m, r); break;
            }
        }

        /// <summary>Im Warteraum zusehen statt mitspielen oder umgekehrt; in der laufenden Partie nur vom Zuschauer zum Mitspieler.</summary>
        void Swap(Peer p, bool watch)
        {
            if (watch == p.Watching || p.Host) return;
            if (watch)
            {
                if (running) return; if (Admits == Eyes.None) { Tell(p, "Der Gastgeber lässt keine Zuschauer zu."); return; }
                setup.Slots[p.Slot] = new Slot { Type = SlotType.Open, Team = setup.Slots[p.Slot].Team }; p.Slot = -1; p.Watching = true; p.Ready = false; Welcome(p); SendLobby(); return;
            }
            if (running) { if (SeatFor(p) < 0) Tell(p, "Es ist kein Platz frei. Einsteigen geht nur, wo ein Computer führt."); else Enter(p, -1, -1); return; }
            int slot = Array.FindIndex(setup.Slots, s => s.Type == SlotType.Open); if (slot < 0) Tell(p, "Es ist kein Platz frei."); else Settle(p, slot);
        }

        /// <param name="to">0 = an alle, 1 = nur an die eigene Seite.</param>
        void Chat(Peer p, byte to, string text)
        {
            if (text == "") return; bool hush = p.Watching && running && !setup.Raid && !decided; if (p.Watching || !running) to = 0; if (hush) to = 2;
            foreach (var q in peers)
            {
                // Zuschauer sehen alles; was sie wissen, darf in einer freien Partie nur hören, wer nicht mehr mitspielt
                if (!q.In || hush && !q.Watching && !(q.Slot >= 0 && dead[q.Slot]) || to == 1 && (q.Slot < 0 || setup.Slots[q.Slot].Team != setup.Slots[p.Slot].Team)) continue;
                q.Link.Send(Msg.ChatLine, w => { w.Write(p.Watching ? Watcher : (byte)p.Slot); w.Write(to); w.Write(p.Watching ? Called(p) : ""); w.Write(text); });
            }
        }

        void Left(Peer p)
        {
            if (!p.In) return; if (running) { Gone(p); return; }
            if (p.Slot >= 0) setup.Slots[p.Slot] = new Slot { Type = SlotType.Open, Team = setup.Slots[p.Slot].Team };
            SendLobby();
        }

        void TryStart(Peer host)
        {
            string problem = null;
            foreach (var p in peers) if (p.Slot >= 0 && !p.Host && !p.Ready) problem = setup.Slots[p.Slot].Name + " ist noch nicht bereit.";
            if (setup.ActiveCount < 1) problem = "Es fehlen Spieler."; if (setup.Raid && setup.ActiveCount > GameSetup.MaxDefenders) problem = "Im Überfallmodus halten höchstens fünf die Burg.";
            if (problem != null) { Tell(host, problem); return; }
            foreach (var p in peers) if (!p.In) p.Link.Dispose();
            foreach (var s in setup.Slots) if (s.Type == SlotType.Open) s.Type = SlotType.Closed;
            var dice = new Random(); setup.DrawLots(dice); setup.Crown(dice); setup.Unite(); Begin();
        }

        /// <summary>Für Proben: Der Rechner fällt aus, ohne dass sich jemand verabschiedet.</summary>
        internal void Kill() { killed = true; Dispose(); }
        public void Dispose() { stop = true; Frozen = false; if (thread.IsAlive && Thread.CurrentThread != thread) thread.Join(1000); }
    }
}
