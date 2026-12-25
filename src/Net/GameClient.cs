using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Grenzmark.Sim;

namespace Grenzmark.Net
{
    public enum ClientState { Connecting, Lobby, Running, Failed }

    /// <summary>Verbindung zum Server plus lokale Simulation. Wird jeden Frame über Update angetrieben.</summary>
    public sealed class GameClient : IDisposable
    {
        public ClientState State { get; private set; } = ClientState.Connecting;
        public string Error { get; private set; } = "";
        public GameSetup Setup { get; private set; }
        public bool[] Ready { get; } = new bool[GameSetup.MaxPlayers];
        public int Slot { get; private set; } = -1;
        public bool IsHost { get; private set; }
        public World World { get; private set; }
        public bool Desync { get; private set; }
        public string WaitingFor { get; private set; } = "";
        /// <summary>Anteil des laufenden Ticks (0..1) für weiche Bewegungen.</summary>
        public float Alpha { get; private set; }
        /// <summary>Nachzügler: rechnet die bisherige Partie nach, bis er mitspielen kann.</summary>
        public bool CatchingUp { get; private set; }
        public int BehindTurns => bundles.Count;
        public bool Paused;
        public float Speed = 1;
        public readonly List<(int slot, string text)> Chat = new List<(int, string)>();
        /// <summary>Wird nach jedem Simulationstick aufgerufen.</summary>
        public event Action Ticked;

        readonly string name, token;
        readonly SaveGame resume;
        readonly Task<TcpClient> connecting;
        Link link;
        readonly List<Command> pending = new List<Command>();
        readonly Dictionary<int, List<Command>> bundles = new Dictionary<int, List<Command>>();
        readonly List<List<Command>> history = new List<List<Command>>();
        int delay;
        double acc;
        long lastPing, lastUpdate = Environment.TickCount;
        bool disposed, asked; int firstTurn = 0;
        readonly bool[] reported = new bool[GameSetup.MaxPlayers];

        public GameClient(string host, int port, string name, string token = "", SaveGame resume = null)
        {
            this.name = name; this.token = token; this.resume = resume;
            connecting = Task.Run(async () =>
            {
                var c = new TcpClient();
                try
                {
                    var t = c.ConnectAsync(host, port);
                    if (await Task.WhenAny(t, Task.Delay(8000)) != t) throw new TimeoutException();
                    await t;
                    return c;
                }
                catch { c.Close(); throw; }
            });
        }

        void Fail(string why) { if (State == ClientState.Failed) return; State = ClientState.Failed; Error = why; link?.Dispose(); }

        public void Update(double dt)
        {
            if (State == ClientState.Failed || disposed) return;
            if (link == null)
            {
                if (!connecting.IsCompleted) return;
                if (connecting.Status != TaskStatus.RanToCompletion) { Fail("Keine Verbindung zum Server möglich."); return; }
                link = new Link(connecting.Result);
                link.Send(Msg.Hello, w => { w.Write(Protocol.Magic); w.Write(Protocol.Version); w.Write(name); w.Write(token); });
            }
            // Nach eigenem Stillstand (Laden, Ruhezustand) nicht den Gastgeber für tot halten
            if (unchecked((int)(Environment.TickCount - lastUpdate)) > 2000) link.LastReceive = Environment.TickCount;
            lastUpdate = Environment.TickCount;
            link.Poll(Handle);
            if (link.TimedOut) link.Dispose();
            if (State == ClientState.Failed) return;
            if (link.Closed) { Fail("Die Verbindung zum Gastgeber wurde getrennt."); return; }
            if (unchecked((int)(Environment.TickCount - lastPing)) > 1000) { lastPing = Environment.TickCount; link.Send(Msg.Ping); }
            if (State == ClientState.Running && !Paused) Simulate(dt);
        }

        void Handle(Msg m, BinaryReader r)
        {
            switch (m)
            {
                case Msg.Welcome: Slot = r.ReadByte(); IsHost = r.ReadBoolean(); State = ClientState.Lobby; break;
                case Msg.Reject: Fail(r.ReadString()); break;
                case Msg.Lobby: Setup = GameSetup.Read(r); for (int i = 0; i < Ready.Length; i++) Ready[i] = r.ReadBoolean(); break;
                case Msg.Start:
                    Setup = GameSetup.Read(r); int start = r.ReadInt32(); delay = r.ReadByte(); CatchingUp = r.ReadBoolean(); if (resume != null) Setup.Rules = resume.Setup.Rules;
                    World = new World(Setup);
                    if (start > 0)
                    {
                        if (resume == null || resume.Turns.Count != start) { Fail("Spielstand passt nicht zum Server."); return; }
                        foreach (var t in resume.Turns) { history.Add(t); World.Step(t); for (int i = 1; i < Protocol.TicksPerTurn; i++) World.Step(null); World.Events.Clear(); }
                    }
                    if (CatchingUp) firstTurn = int.MaxValue;
                    else for (int i = 0; i < delay; i++) bundles[start + i] = new List<Command>();
                    State = ClientState.Running;
                    break;
                case Msg.Bundle: { int t = r.ReadInt32(); bundles[t] = Command.ReadList(r); WaitingFor = ""; break; }
                case Msg.ChatLine: Chat.Add((r.ReadByte(), r.ReadString())); break;
                case Msg.History: { int t = r.ReadInt32(), n = r.ReadInt32(); for (int i = 0; i < n; i++) bundles[t + i] = Command.ReadList(r); break; }
                case Msg.Activate:
                    // Runden, die wir beim Eintreffen schon hinter uns haben, leer nachreichen
                    firstTurn = r.ReadInt32(); CatchingUp = false;
                    for (int t = firstTurn; t < NextLocalTurn + delay; t++) SendTurn(t, false, 0);
                    break;
                case Msg.PlayerName: { int s = r.ReadByte(); string nm = r.ReadString(); if (World != null && s < World.Players.Length) World.Players[s].Name = nm; break; }
                case Msg.Desync: Desync = true; break;
                case Msg.Waiting: WaitingFor = r.ReadString(); break;
            }
        }

        int NextLocalTurn => (World.Tick + Protocol.TicksPerTurn - 1) / Protocol.TicksPerTurn;
        void SendTurn(int turn, bool check, uint sum)
        {
            var mine = pending.ToArray(); pending.Clear();
            link.Send(Msg.Turn, w => { w.Write(turn); Command.WriteList(w, new List<Command>(mine)); w.Write(check ? turn - delay : -1); w.Write(sum); });
        }

        void Simulate(double dt)
        {
            if (CatchingUp)
            {
                // Je Bild höchstens rund 40 ms rechnen, damit das Fenster reagiert
                var clock = System.Diagnostics.Stopwatch.StartNew();
                while (clock.ElapsedMilliseconds < 40 && Advance()) { }
                if (!asked && bundles.Count <= delay + 2 && World.Tick > 0) { asked = true; link.Send(Msg.CaughtUp); }
                acc = 0; Alpha = 1;
                return;
            }
            const double step = 1.0 / Defs.TicksPerSecond;
            // Liegen mehr Runden als geplant bereit, sanft aufholen
            double rate = Speed * (bundles.Count > delay + 2 ? 1.5 : bundles.Count > delay ? 1.05 : 1.0);
            acc += Math.Min(dt, 0.25) * rate;
            int guard = 0;
            while (acc >= step && guard++ < 12)
            {
                if (!Advance()) { acc = Math.Min(acc, step); break; }
                acc -= step;
            }
            if (acc > step * 4) acc = step;
            Alpha = (float)Math.Min(1.0, acc / step);
        }

        bool Advance()
        {
            List<Command> cmds = null;
            if (World.Tick % Protocol.TicksPerTurn == 0)
            {
                int turn = World.Tick / Protocol.TicksPerTurn;
                if (!bundles.TryGetValue(turn, out cmds)) return false;
                bundles.Remove(turn);
                history.Add(cmds);
                if (turn + delay >= firstTurn)
                {
                    bool check = turn % 10 == 0;
                    SendTurn(turn + delay, check, check ? World.Checksum() : 0);
                }
            }
            World.Step(cmds);
            if (IsHost && World.Tick % 20 == 0)
                foreach (var p in World.Players) if (p.Active && p.Defeated && !reported[p.Id]) { reported[p.Id] = true; link.Send(Msg.SlotDead, w => w.Write((byte)p.Id)); }
            Ticked?.Invoke();
            World.Events.Clear();
            return true;
        }

        public void Issue(Command c)
        {
            if (State != ClientState.Running || CatchingUp) return;
            c.Player = (byte)Slot;
            if (c.Ids.Length > 400) Array.Resize(ref c.Ids, 400);
            if (pending.Count < 200) pending.Add(c);
        }
        public void Configure(GameSetup s) => link?.Send(Msg.Configure, w => s.Write(w));
        public void SetSlot(Faction f, int team) => link?.Send(Msg.SetSlot, w => { w.Write((byte)f); w.Write((byte)team); });
        public void SetReady(bool v) => link?.Send(Msg.Ready, w => w.Write(v));
        public void StartGame() => link?.Send(Msg.StartGame);
        public void Say(string text) => link?.Send(Msg.Chat, w => w.Write(text));

        public SaveGame Save()
        {
            // Nur ganze Runden sichern; eine halb gerechnete Runde wird beim Laden vollständig nachgeholt
            return new SaveGame { Setup = Setup, Turns = new List<List<Command>>(history), Slot = Slot };
        }

        public void Dispose()
        {
            disposed = true; link?.Dispose();
            if (link == null) connecting.ContinueWith(t => { if (t.Status == TaskStatus.RanToCompletion) t.Result.Close(); else { var _ = t.Exception; } });
        }
    }

    /// <summary>Spielstand = Startdaten + alle Befehle. Geladen wird durch erneutes Durchrechnen.</summary>
    public sealed class SaveGame
    {
        const int Magic = 0x56535A47;
        public GameSetup Setup; public int Slot; public List<List<Command>> Turns = new List<List<Command>>();
        public void Write(Stream s)
        {
            var w = new BinaryWriter(s);
            w.Write(Magic); w.Write(Protocol.Oldest + Setup.Rules - 1); w.Write((byte)Slot); Setup.Write(w, Setup.Rules > 3); w.Write(Turns.Count);
            foreach (var t in Turns) Command.WriteList(w, t);
            w.Flush();
        }
        public static SaveGame Read(Stream s)
        {
            var r = new BinaryReader(s);
            if (r.ReadInt32() != Magic) throw new InvalidDataException("Kein passender Spielstand."); int version = r.ReadInt32();
            if (version > Protocol.Version || version < Protocol.Oldest) throw new InvalidDataException("Er stammt aus einer anderen Fassung des Spiels.");
            var g = new SaveGame { Slot = r.ReadByte(), Setup = GameSetup.Read(r, version - Protocol.Oldest + 1 > 3) }; g.Setup.Rules = version - Protocol.Oldest + 1;
            int n = r.ReadInt32();
            for (int i = 0; i < n; i++) g.Turns.Add(Command.ReadList(r));
            return g;
        }
    }

    /// <summary>Lauscht auf Partien im lokalen Netz.</summary>
    public sealed class LanBrowser : IDisposable
    {
        public sealed class Entry { public string Name, Host; public int Port, Open; public bool Running; public long Seen; }
        public readonly List<Entry> Games = new List<Entry>();
        readonly UdpClient udp;
        public LanBrowser()
        {
            try
            {
                udp = new UdpClient { ExclusiveAddressUse = false };
                udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udp.Client.Bind(new IPEndPoint(IPAddress.Any, Protocol.DiscoveryPort));
            }
            catch (SocketException) { udp?.Dispose(); udp = null; }
        }
        public void Update()
        {
            if (udp == null) return;
            try
            {
                for (int i = 0; i < 20 && udp.Available > 0; i++)
                {
                    var from = new IPEndPoint(IPAddress.Any, 0);
                    var d = udp.Receive(ref from);
                    try
                    {
                        var r = new BinaryReader(new MemoryStream(d));
                        if (r.ReadInt32() != Protocol.Magic || r.ReadInt32() != Protocol.Version) continue;
                        int port = r.ReadInt32(); string name = Protocol.Clean(r.ReadString(), 40); int open = r.ReadByte(); bool run = r.ReadBoolean();
                        string host = from.Address.ToString();
                        var e = Games.Find(g => g.Host == host && g.Port == port);
                        if (e == null) { if (Games.Count >= 50) continue; Games.Add(e = new Entry { Host = host, Port = port }); }
                        e.Name = name; e.Open = open; e.Running = run; e.Seen = Environment.TickCount;
                    }
                    catch (IOException) { }
                }
            }
            catch (SocketException) { }
            Games.RemoveAll(g => unchecked((int)(Environment.TickCount - g.Seen)) > 4000);
        }
        public void Dispose() => udp?.Dispose();
    }
}
