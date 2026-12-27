using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Grenzmark.Sim;

namespace Grenzmark.Net
{
    /// <summary>Wege zu einem Rechner, wie sie in Nachrichten stehen.</summary>
    static class Ways
    {
        const int Most = 8;
        public static void Write(BinaryWriter w, List<IPEndPoint> l) { int n = Math.Min(Most, l.Count); w.Write((byte)n); for (int i = 0; i < n; i++) { var a = l[i].Address.GetAddressBytes(); w.Write((byte)a.Length); w.Write(a); w.Write((ushort)l[i].Port); } }
        public static List<IPEndPoint> Read(BinaryReader r)
        {
            int n = r.ReadByte(); if (n > Most) throw new InvalidDataException("Zu viele Wege"); var l = new List<IPEndPoint>(n);
            for (int i = 0; i < n; i++) { int len = r.ReadByte(); if (len != 4 && len != 16) throw new InvalidDataException("Keine Adresse"); var a = new IPAddress(r.ReadBytes(len)); int port = r.ReadUInt16(); if (port > 0) l.Add(new IPEndPoint(a, port)); } return l;
        }
    }

    /// <summary>Was ein neuer Gastgeber vom alten übernimmt.</summary>
    sealed class Estate
    {
        public SaveGame Save; public TcpListener Door; public string Name = ""; public Eyes Eyes; public readonly bool[] Dead = new bool[GameSetup.MaxPlayers];
        /// <summary>Platz des alten Gastgebers und ob er sich verabschiedet hat; der wievielte in der Reihe der neue ist; wer die Partie gerade angehalten hatte (−1 = niemand).</summary>
        public int Old = -1, Rank, Held = -1; public bool Parted;
        /// <summary>In Partien mit Einladung: der eigene Anschluss, der Raum beim Vermittler und die Wege zu allen, die hierher finden sollen.</summary>
        public Gate Gate; public Router Router; public string Broker = "", Room = "", Secret = ""; public readonly List<IPEndPoint> Ways = new List<IPEndPoint>();
    }

    /// <summary>
    /// Wie ein Rechner zu seiner Partie findet: am Anfang, wenn die Verbindung abreißt und wenn der Gastgeber ausfällt.
    /// Der Gastgeber sagt allen laufend, wer die Partie nach ihm in welcher Reihenfolge weiterführt und wie man ihn erreicht. Reißt die Verbindung ab, klopft jeder überall zugleich an.
    /// Meldet sich niemand, macht der Erste in der Reihe weiter. Sitzen am Ende zwei auf derselben Partie und warten, gibt der Spätere nach.
    /// </summary>
    public sealed partial class GameClient
    {
        /// <summary>So lange hofft der erste Erbe auf den alten Gastgeber; so viel länger jeder weitere auf seinen Vordermann; danach gibt auf, wer nicht erben kann. Proben verkürzen die Zeiten.</summary>
        internal static int Hope = 4000, Queue = 10000, Despair = 60000;
        /// <summary>Für Proben: Die Rechner erreichen einander nicht über TCP.</summary>
        internal static bool Walled;

        /// <summary>Jemand, der die Partie führt oder führen könnte, und alle Wege zu ihm. Shut: Dort läuft sie gerade nicht. Left: Er hat sich verabschiedet.</summary>
        sealed class Place { public int Slot = -1; public bool Heir, Shut, Left; public string Host = ""; public int Port; public readonly List<IPEndPoint> Tcp = new List<IPEndPoint>(), Udp = new List<IPEndPoint>(); public string Broker = "", Room = ""; }
        /// <summary>Ein Versuch auf einem dieser Wege: erst die Verbindung, dann das erste Wort. Ask: Wir führen die Partie selbst und fragen nur.</summary>
        sealed class Call
        {
            public Place Place; public Func<Task<Pipe>> Dial; public Task<Pipe> Way; public Link Link; public long Next; public bool Ask, Sure; public string Token = "";
            public void Drop() { if (Link != null) Link.Dispose(); else Way?.ContinueWith(t => { if (t.Status == TaskStatus.RanToCompletion) t.Result.Dispose(); else { var _ = t.Exception; } }); Link = null; Way = null; }
        }
        readonly List<Call> calls = new List<Call>(); Place home = new Place(); readonly List<Place> heirs = new List<Place>(); int me = -1, hostSlot = -1, era; long since; bool parted;
        // Was der Gastgeber über Partien mit Einladung verrät, damit ein anderer sie weiterführen kann
        ulong key; string title = "", broker = "", room = "", secret = ""; Gate spare; TcpListener door; long doorAt, gateAt, drained, toldAt; Task<byte[]> telling; byte[] toldDoors = Array.Empty<byte>();

        /// <summary>Führt dieser Rechner die Partie, läuft sie hier. Der Client übernimmt den Server, mit dem er beginnt, und gründet notfalls selbst einen.</summary>
        public GameServer Server { get; set; }
        /// <summary>Die Verbindung ist abgerissen, und das Spiel sucht einen, der die Partie weiterführt.</summary>
        public bool Seeking => link == null && State == ClientState.Running && Tape == null && !Adrift; public int SeekSeconds => (int)((Environment.TickCount64 - since) / 1000);
        /// <summary>Die Partie ist entschieden, und der Gastgeber ist gegangen: Es gibt nichts mehr zu suchen.</summary>
        public bool Adrift { get; private set; }
        /// <summary>Platz dessen, der bisher Gastgeber war, und dessen, der nun an der Reihe wäre; −1 = niemand.</summary>
        public int HostSlot => hostSlot; public int Successor { get { foreach (var h in heirs) if (h.Heir && !h.Shut && !(link != null && h.Slot == hostSlot)) return h.Slot; return -1; } }

        // ------------------------------------------------------------ Verbindungen
        static async Task<Pipe> Dial(string host, int port, int ms)
        {
            var c = new TcpClient();
            try { var t = c.ConnectAsync(host, port); if (await Task.WhenAny(t, Task.Delay(ms)) != t) { var _ = t.ContinueWith(q => q.Exception); throw new TimeoutException(); } await t; return new TcpPipe(c); }
            catch { c.Close(); throw; }
        }
        static async Task<Pipe> Board(string broker, string room) => await Ferry.Guest(broker, room, CancellationToken.None);
        Gate Gate => spare ?? Visit?.Gate; Router Router => spare != null ? null : Visit?.Router;

        /// <summary>Versucht es auf allen Wegen zu jemandem.</summary>
        void Try(Place p, bool ask = false)
        {
            if (p.Host != "") calls.Add(new Call { Place = p, Ask = ask, Sure = true, Dial = () => Dial(p.Host, p.Port, 2000) });
            if (!Walled) foreach (var e in p.Tcp) calls.Add(new Call { Place = p, Ask = ask, Sure = p.Udp.Count == 0 && e == p.Tcp[0], Dial = () => Dial(e.Address.ToString(), e.Port, 2000) });
            if (p.Udp.Count > 0 && Gate is Gate g) { Gate.Errand last = null; calls.Add(new Call { Place = p, Ask = ask, Dial = () => { if (last != null) g.Drop(last); last = g.Seek(p.Udp); return last.Met; } }); }
            // Über den Vermittler erst, wenn es direkt offenbar nicht geht
            if (p.Room != "") calls.Add(new Call { Place = p, Ask = ask, Next = Environment.TickCount64 + 3500, Dial = () => Board(p.Broker, p.Room) });
        }
        void Hush() { era++; foreach (var c in calls) c.Drop(); calls.Clear(); }

        /// <summary>Treibt alle Versuche voran. Der Erste, der uns einlässt, gewinnt.</summary>
        void Meet(long now, bool slept)
        {
            int age = era;
            foreach (var c in calls.ToArray())
            {
                if (c.Link == null)
                {
                    if (c.Way == null) { if (now < c.Next) continue; c.Way = c.Dial(); }
                    if (!c.Way.IsCompleted) continue;
                    if (c.Way.Status != TaskStatus.RanToCompletion)
                    {
                        bool no = c.Way.Exception?.GetBaseException() is SocketException x && x.SocketErrorCode == SocketError.ConnectionRefused; if (State == ClientState.Connecting) { Fail(Visit != null ? "Keine Verbindung zum Gastgeber möglich. Läuft die Partie noch?" : "Keine Verbindung zum Server möglich."); return; }
                        if (no && c.Sure) c.Place.Shut = true; c.Way = null; c.Next = now + (c.Ask ? 2000 : 400); continue;
                    }
                    c.Link = new Link(c.Way.Result) { Patience = State == ClientState.Connecting ? Protocol.TimeoutMs : 8000 }; Introduce(c);
                }
                if (slept) c.Link.LastReceive = now; c.Link.Poll((m, r) => Answered(c, m, r)); if (age != era || State == ClientState.Failed) return;
                if (c.Link.TimedOut) c.Link.Dispose(); if (!c.Link.Closed) continue; if (State == ClientState.Connecting) { Fail("Die Verbindung zum Gastgeber wurde getrennt."); return; }
                c.Link = null; c.Way = null; c.Next = now + (c.Ask ? 2000 : 400);
            }
        }
        void Introduce(Call c) => c.Link.Send(Msg.Hello, w =>
        {
            bool only = State == ClientState.Running ? Slot < 0 : Watch; w.Write(Protocol.Magic); w.Write(Protocol.Version); w.Write(name); w.Write(c.Token); w.Write(Id); w.Write(session); w.Write((byte)(c.Ask ? Wish.Ask : only ? Wish.Watch : Wish.Play)); w.Write(log.Count == 0 ? 0 : Setup.Seed); w.Write(log.Count);
        });
        void Answered(Call c, Msg m, BinaryReader r)
        {
            if (link == c.Link) { Handle(m, r); return; }
            switch (m)
            {
                case Msg.Welcome:
                    if (c.Ask) break; era++; calls.Remove(c); foreach (var o in calls) o.Drop(); calls.Clear(); link = c.Link; parted = false; toldDoors = Array.Empty<byte>(); toldAt = lastPing = 0; asking = -1;
                    if (c.Place != null) { home = c.Place; home.Shut = false; if (State == ClientState.Running && Server != null) Quit(); } Handle(m, r); break;
                // Gastgeber bis 0.14 nennen nur den Grund
                case Msg.Reject: { string why = r.ReadString(); var no = r.BaseStream.Position < r.BaseStream.Length ? (No)r.ReadByte() : No.Never; c.Link.Dispose(); if (c.Ask) break; if (State == ClientState.Connecting || no == No.Never) Fail(why); else if (no == No.Other) c.Place.Shut = true; break; }
                case Msg.Claim:
                    {
                        // Dort sitzt jemand auf derselben Partie. Läuft sie schon, oder stand er weiter vorn in der Reihe, gehen wir zu ihm
                        int rank = r.ReadSByte(); bool runs = r.ReadBoolean(); uint mark = r.ReadUInt32(), own = Slot < 0 ? 0 : marks[Slot]; c.Link.Dispose(); if (!c.Ask || mark == own || Server == null) break; int mine = Server.Rank; if (runs || rank < mine || rank == mine && mark < own) Yield(c.Place); break;
                    }
            }
        }

        // ------------------------------------------------------------ Abriss
        void Lost()
        {
            link = null; active = false; if (State != ClientState.Running) { Fail(parted ? "Der Gastgeber hat den Warteraum geschlossen." : "Die Verbindung zum Gastgeber wurde getrennt."); return; }
            if (World.Over) { Adrift = true; return; } if (solo || Server != null) { Fail("Die Verbindung zum Gastgeber wurde getrennt."); return; }
            if (parted && Halted == Halt.Gather) { Fail("Der Gastgeber hat die Partie geschlossen."); return; } Search();
        }
        /// <summary>Klopft bei allen an: beim alten Gastgeber, wenn er sich nicht verabschiedet hat, und bei allen, die an seine Stelle treten könnten.</summary>
        void Search()
        {
            Hush(); since = Environment.TickCount64; WaitingFor = ""; foreach (var h in heirs) h.Shut = false; home.Shut = home.Left = parted; if (!parted) Try(home); foreach (var h in heirs) if (h != home && heirs.IndexOf(h) != me) Try(h);
            if (room != "") Try(new Place { Broker = broker, Room = room });
        }
        /// <summary>Der eigene Server hat ausgedient, denn ein anderer führt die Partie.</summary>
        void Quit() { var s = Server; Server = null; IsHost = false; s.Dispose(); spare = null; doorAt = gateAt = 0; }
        void Yield(Place to) { Hush(); link?.Dispose(); link = null; active = false; Quit(); parted = false; home = to; if (key != 0) Tend(Environment.TickCount64); Search(); }

        /// <summary>Kann dieser Rechner die Partie weiterführen? Nur, wer mitspielt, erreichbar ist und den ganzen Verlauf kennt.</summary>
        bool Able => me >= 0 && me < heirs.Count && heirs[me].Heir && door != null && Slot >= 0 && Halted != Halt.Gather && log.Count >= goal;
        void Found()
        {
            var save = Save(); save.Turns = log.First(log.Count); int rank = 0; for (int i = 0; i < me; i++) if (heirs[i].Heir) rank++;
            var e = new Estate { Save = save, Door = door, Name = title, Eyes = Eyes, Old = hostSlot, Parted = parted, Rank = rank, Held = Halted == Halt.Asked ? HaltedBy : -1, Broker = broker, Room = room, Secret = secret }; foreach (var p in World.Players) if (p.Id < e.Dead.Length) e.Dead[p.Id] = p.Defeated; door = null;
            if (key != 0 && Gate is Gate g) { e.Gate = g; e.Router = Router; for (int i = 0; i < heirs.Count; i++) if (i != me) e.Ways.AddRange(heirs[i].Udp); if (spare == null) Visit.Cede(); else spare = null; }
            var s = Server = new GameServer(e); calls.Add(new Call { Token = s.HostToken, Dial = () => Dial("127.0.0.1", s.Port, 2000) });
        }

        /// <summary>Hält alles bereit, was es zum Weiterspielen ohne den Gastgeber braucht, und entscheidet, wann es so weit ist.</summary>
        void Tend(long now)
        {
            if (solo || State < ClientState.Lobby || State == ClientState.Failed || Adrift) return;
            if (Server == null)
            {
                if (door == null && Slot >= 0 && now >= doorAt) { doorAt = now + 5000; door = Open(); }
                if (key != 0 && Gate == null && now >= gateAt) { gateAt = now + 5000; Online.Part(900, true); try { spare = new Gate(key, Protocol.DefaultPort, false); } catch (SocketException) { } }
                if (link != null)
                {
                    // Wer hier anklopft, während wir selbst zu Gast sind, soll es gleich merken
                    if (door != null && now - drained > 500) { drained = now; try { while (door.Pending()) door.AcceptTcpClient().Close(); } catch (Exception e) when (e is SocketException || e is InvalidOperationException) { } }
                    if (telling == null && now - toldAt > 2000) { toldAt = now; int port = door == null || Slot < 0 ? 0 : ((IPEndPoint)door.LocalEndpoint).Port; var g = Gate; var r = Router; telling = Task.Run(() => Compose(port, g, r)); }
                    if (telling != null && telling.IsCompleted) { var d = telling.Status == TaskStatus.RanToCompletion ? telling.Result : toldDoors; telling = null; if (!d.AsSpan().SequenceEqual(toldDoors)) { toldDoors = d; link.Send(Msg.Doors, w => w.Write(d)); } }
                }
                else if (State == ClientState.Running)
                {
                    long age = now - since; int ahead = 0; for (int i = 0; i < me && i < heirs.Count; i++) if (heirs[i].Heir && !heirs[i].Shut && heirs[i] != home) ahead++;
                    if (Able) { if (age >= (home.Shut ? 0 : Hope) + ahead * Queue) Found(); } else if (age > Despair) Fail("Die Partie ist nicht mehr zu erreichen.");
                }
            }
            else if (link != null)
            {
                // Warten wir selbst auf die anderen, kann es sein, dass sie woanders beisammen sind. Das gilt auch für den ersten Gastgeber, wenn ihm alle auf einmal abhandenkommen
                bool lone = true; for (int i = 0; i < Seats.Length; i++) lone &= i == Slot || Seats[i] < Seat.Loading; bool ask = IsHost && heirs.Count > 0 && (Halted == Halt.Heir || Halted == Halt.Lost && lone);
                if (!ask) { if (calls.Count > 0) Hush(); } else if (calls.Count == 0) { if (!home.Left && home.Slot != Slot && Halted == Halt.Heir) Try(home, true); for (int i = 0; i < heirs.Count; i++) if (i != me) Try(heirs[i], true); if (room != "") Try(new Place { Broker = broker, Room = room }, true); }
            }
        }
        static TcpListener Open()
        {
            foreach (int port in Protocol.Doors) try { var l = new TcpListener(IPAddress.Any, port); l.Start(); return l; } catch (SocketException) { }
            return null;
        }
        /// <summary>Wie dieser Rechner zu erreichen ist. Das Nachsehen kann dauern, deshalb geschieht es nebenher.</summary>
        static byte[] Compose(int port, Gate g, Router r)
        {
            using (var ms = new MemoryStream()) { var w = new BinaryWriter(ms); w.Write((ushort)port); Ways.Write(w, port == 0 ? new List<IPEndPoint>() : Invite.Homes().ConvertAll(a => new IPEndPoint(a, port))); Ways.Write(w, g == null ? new List<IPEndPoint>() : g.Ways(r?.Outside)); w.Write(g != null && g.Fickle); return ms.ToArray(); }
        }
        void ReadHeirs(BinaryReader r)
        {
            Eyes = (Eyes)r.ReadByte(); title = r.ReadString(); hostSlot = r.ReadSByte(); key = r.ReadUInt64(); broker = r.ReadString(); room = r.ReadString(); secret = r.ReadString(); heirs.Clear(); int n = r.ReadByte();
            for (int i = 0; i < n; i++) { var p = new Place { Slot = r.ReadSByte(), Heir = r.ReadBoolean() }; p.Tcp.AddRange(Ways.Read(r)); p.Udp.AddRange(Ways.Read(r)); heirs.Add(p); } me = r.ReadSByte();
        }
        void Farewell()
        {
            door?.Stop(); door = null; foreach (var c in calls) c.Drop(); calls.Clear(); if (spare != null) { Online.Later(spare.Dispose, true); spare = null; }
        }
    }
}
