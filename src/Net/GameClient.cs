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
    public sealed partial class GameClient : IDisposable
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
        /// <summary>Wird mit den Befehlen jeder Runde aufgerufen, die gerade beginnt; Named, wenn ein Platz einen anderen Namen bekommt. Davon lebt die Aufzeichnung.</summary>
        public event Action<List<Command>> Turned; public event Action<int, string> Named;

        readonly string name, token;
        readonly SaveGame resume;
        readonly Task<Pipe> connecting;
        Link link;
        readonly List<Command> pending = new List<Command>();
        readonly Dictionary<int, List<Command>> bundles = new Dictionary<int, List<Command>>();
        readonly List<List<Command>> history = new List<List<Command>>();
        int delay;
        double acc;
        long lastPing, lastUpdate = Environment.TickCount;
        bool disposed, asked; int firstTurn = 0;
        readonly bool[] reported = new bool[GameSetup.MaxPlayers]; readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(); long asking = -1; int took = -1;

        public GameClient(string host, int port, string name, string token = "", SaveGame resume = null)
        {
            this.name = name; this.token = token; this.resume = resume;
            connecting = Task.Run<Pipe>(async () =>
            {
                var c = new TcpClient();
                try
                {
                    var t = c.ConnectAsync(host, port);
                    if (await Task.WhenAny(t, Task.Delay(8000)) != t) throw new TimeoutException();
                    await t;
                    return new TcpPipe(c);
                }
                catch { c.Close(); throw; }
            });
        }

        /// <summary>Mit einer Einladung über das Internet. Der Weg kann dauern, bis der Gastgeber die Antwort eingetragen hat.</summary>
        public GameClient(Visit visit, string name) { this.name = name; token = ""; Visit = visit; connecting = visit.Way; }
        /// <summary>Wie der Gast zum Gastgeber findet; null ohne Einladung.</summary>
        public Visit Visit { get; }
        /// <summary>Laufzeit zu jedem Platz in Millisekunden, −1 = unbekannt; und ob sie über den Vermittler führt.</summary>
        public int[] Pings { get; } = { -1, -1, -1, -1, -1, -1, -1, -1 }; public bool[] Relayed { get; } = new bool[GameSetup.MaxPlayers];

        void Fail(string why) { if (State == ClientState.Failed) return; State = ClientState.Failed; Error = why; link?.Dispose(); }

        public void Update(double dt)
        {
            if (State == ClientState.Failed || disposed) return; if (Tape != null) { Play(dt); return; }
            if (link == null)
            {
                if (!connecting.IsCompleted) return;
                if (connecting.Status != TaskStatus.RanToCompletion) { Fail(Visit != null ? "Keine Verbindung zum Gastgeber möglich. Läuft die Partie noch?" : "Keine Verbindung zum Server möglich."); return; }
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
            if (unchecked((int)(Environment.TickCount - lastPing)) > 1000) { lastPing = Environment.TickCount; if (asking < 0) asking = clock.ElapsedMilliseconds; link.Send(Msg.Ping, w => { if (took >= 0) w.Write((ushort)Math.Min(took, 9999)); }); }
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
                    Setup = GameSetup.Begun(r); int start = r.ReadInt32(); delay = r.ReadByte(); CatchingUp = r.ReadBoolean(); if (resume != null) Setup = resume.Setup;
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
                case Msg.PlayerName: { int s = r.ReadByte(); string nm = r.ReadString(); if (World != null && s < World.Players.Length) World.Players[s].Name = nm; Named?.Invoke(s, nm); break; }
                case Msg.Pings: for (int i = 0; i < Pings.Length; i++) { int v = r.ReadUInt16(); Pings[i] = v == ushort.MaxValue ? -1 : v & 0x7FFF; Relayed[i] = v != ushort.MaxValue && v >= 0x8000; } break;
                case Msg.Ping: if (asking >= 0) { int t = (int)(clock.ElapsedMilliseconds - asking); took = took < 0 ? t : (took * 3 + t) / 4; asking = -1; } break;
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
            double rate = Tape != null ? Speed : Speed * (bundles.Count > delay + 2 ? 1.5 : bundles.Count > delay ? 1.05 : 1.0);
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

        /// <summary>Nur beim Ansehen einer Aufzeichnung: So weit ist der Verlauf schon bekannt, 0 bis 1.</summary>
        public float Known => Tape == null || Length == 0 ? 1 : (float)Past.Tick / Length;
        /// <summary>Eine Runde beginnt: merken, weitersagen und die eigenen Befehle für eine der nächsten abschicken.</summary>
        void Begin(int turn, List<Command> cmds)
        {
            bundles.Remove(turn); history.Add(cmds); Turned?.Invoke(cmds); if (turn + delay < firstTurn) return;
            bool check = turn % 10 == 0; SendTurn(turn + delay, check, check ? World.Checksum() : 0);
        }
        bool Advance()
        {
            List<Command> cmds = null;
            if (World.Tick % Protocol.TicksPerTurn == 0)
            {
                int turn = World.Tick / Protocol.TicksPerTurn;
                if (Tape != null ? turn >= Tape.Turns.Count : !bundles.TryGetValue(turn, out cmds)) return false;
                if (Tape != null) cmds = Tape.Turns[turn]; else Begin(turn, cmds);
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
            if (State != ClientState.Running || CatchingUp || Tape != null) return;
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
            disposed = true; link?.Dispose(); Past?.Dispose();
            if (link == null && connecting != null) connecting.ContinueWith(t => { if (t.Status == TaskStatus.RanToCompletion) t.Result.Dispose(); else { var _ = t.Exception; } });
            Visit?.Dispose();
        }
    }

    /// <summary>Wiedergabe: Statt vom Server kommen die Befehle aus einer Aufzeichnung.</summary>
    public sealed partial class GameClient
    {
        /// <summary>Die Aufzeichnung, die gerade läuft; null in einer echten Partie.</summary>
        public SaveGame Tape { get; } public Chronicle Past { get; }
        public int Length => Tape.Turns.Count * Protocol.TicksPerTurn;
        /// <summary>Zeitpunkt, zu dem gerade gesprungen wird; −1 = keiner.</summary>
        public int Goal { get; private set; } = -1;
        /// <summary>Zählt die Sprünge: Danach ist nichts mehr, wo es war, und die Darstellung muss neu beginnen.</summary>
        public int Leaps { get; private set; }
        public bool Ended => Tape != null && Goal < 0 && World.Tick >= Length;
        int line;

        public GameClient(SaveGame tape) { name = token = ""; Tape = tape; Slot = tape.Slot; Setup = tape.Setup; World = new World(Setup); Past = new Chronicle(tape, World.Size); State = ClientState.Running; }

        void Play(double dt)
        {
            if (Goal < 0) { if (!Paused) Simulate(dt); while (line < Tape.Lines.Count && Tape.Lines[line].Tick <= World.Tick) { var l = Tape.Lines[line++]; Chat.Add((l.Slot, l.Text)); } return; }
            var clock = System.Diagnostics.Stopwatch.StartNew(); while (World.Tick < Goal && clock.ElapsedMilliseconds < 60 && Advance()) { }
            if (World.Tick < Goal && World.Tick < Length) return; Goal = -1; CatchingUp = false; acc = 0; Alpha = 1; Leaps++; Chat.Clear(); line = 0; while (line < Tape.Lines.Count && Tape.Lines[line].Tick <= World.Tick) line++;
        }
        /// <summary>Springt zu einem Zeitpunkt, vor oder zurück.</summary>
        public void Seek(int tick)
        {
            if (Tape == null) return; tick = Math.Clamp(tick, 0, Length); tick -= tick % Protocol.TicksPerTurn; if (tick == World.Tick) return;
            World = Past.Enter(tick, World); Goal = tick; CatchingUp = true;
        }
        /// <summary>
        /// Ein Spielstand, mit dem es von hier an weitergeht, auf Wunsch auf einem anderen Platz als damals. Plätze, die Menschen führten, übernimmt der Computer.
        /// </summary>
        public SaveGame Branch(int slot)
        {
            int turns = Math.Min(Tape.Turns.Count, NextLocalTurn); var g = new SaveGame { Setup = Setup, Slot = slot, Turns = Tape.Turns.GetRange(0, turns) }; var hand = new List<Command>();
            foreach (var p in World.Players) if (p.Active && !p.Defeated) { if (p.Id == slot && p.IsAi) hand.Add(new Command { Type = Cmd.ToHuman, Player = (byte)p.Id, Arg = 1 }); else if (p.Id != slot && !p.IsAi) hand.Add(new Command { Type = Cmd.ToAi, Player = (byte)p.Id, Arg = 1 }); }
            // Der eigene Name zieht mit um; auf den Verlauf hat er keinen Einfluss
            if (slot != Slot) (Setup.Slots[slot].Name, Setup.Slots[Slot].Name) = (Setup.Slots[Slot].Name, Setup.Slots[slot].Name);
            if (hand.Count > 0) g.Turns.Add(hand); return g;
        }
    }

    /// <summary>Spielstand = Startdaten + alle Befehle. Geladen wird durch erneutes Durchrechnen.</summary>
    public sealed class SaveGame
    {
        const int Magic = 0x56535A47;
        public GameSetup Setup; public int Slot; public List<List<Command>> Turns = new List<List<Command>>();
        /// <summary>Nur in Aufzeichnungen: wann es losging, allein gespielt, Nachrichten (Takt, Absender, Text), Ausgang (−1 = offen) und bis zu welcher Runde der Spieler selbst gespeichert hat.</summary>
        public bool Recorded, Solo; public DateTime Began; public readonly List<(int Tick, int Slot, string Text)> Lines = new List<(int, int, string)>(); public int Winner = -1, Kept; public Triumph How;
        /// <summary>Spielzeit in Sekunden.</summary>
        public int Seconds => Turns.Count * Protocol.TicksPerTurn / Defs.TicksPerSecond;
        public void Write(Stream s)
        {
            var w = new BinaryWriter(s);
            w.Write(Magic); w.Write(Protocol.Oldest + Setup.Rules - 1); w.Write((byte)Slot); Setup.Write(w, Setup.Rules > 3); w.Write(Turns.Count);
            foreach (var t in Turns) Command.WriteList(w, t);
            w.Flush();
        }
        public static SaveGame Read(Stream s)
        {
            var r = new BinaryReader(s); int magic = r.ReadInt32(); if (magic == Recorder.Magic) return Recorder.Read(r);
            if (magic != Magic) throw new InvalidDataException("Kein passender Spielstand."); int rules = Protocol.RulesOf(r.ReadInt32());
            var g = new SaveGame { Slot = r.ReadByte(), Setup = GameSetup.Begun(r, rules > 3) }; g.Setup.Rules = rules;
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
