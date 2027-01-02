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
        /// <summary>Der eigene Platz; −1 ohne einen, also als Zuschauer.</summary>
        public int Slot { get; private set; } = -1;
        public bool IsHost { get; private set; }
        /// <summary>Sieht einer Netzpartie nur zu.</summary>
        public bool Spectating => Tape == null && Slot < 0 && State >= ClientState.Lobby;
        public World World { get; private set; }
        public bool Desync { get; private set; }
        public string WaitingFor { get; private set; } = "";
        /// <summary>Anteil des laufenden Ticks (0..1) für weiche Bewegungen.</summary>
        public float Alpha { get; private set; }
        /// <summary>Rechnet die bisherige Partie nach, bis er mitspielen kann: Nachzügler, Rückkehrer und jeder, der einen Spielstand fortsetzt.</summary>
        public bool CatchingUp { get; private set; }
        public int BehindTurns => Math.Max(goal, log.Count) - Begun;
        /// <summary>Hält nur die eigene Uhr an; gemeinsam geht es über <see cref="Pause"/>.</summary>
        public bool Paused;
        public float Speed = 1;
        /// <summary>Nachrichten: Absender (254 = ein Zuschauer, dann mit name; 255 = vom Spiel selbst), an wen (0 alle, 1 die eigene Seite, 2 die Zuschauer).</summary>
        public readonly List<(int slot, string text, int to, string name)> Chat = new List<(int, string, int, string)>();
        /// <summary>Wird nach jedem Simulationstick aufgerufen.</summary>
        public event Action Ticked;
        /// <summary>Wird mit den Befehlen jeder Runde aufgerufen, die gerade beginnt; Named, wenn ein Platz einen anderen Namen bekommt; Manned, wenn jemand anderes ihn führt. Davon lebt die Aufzeichnung.</summary>
        public event Action<List<Command>> Turned; public event Action<int, string> Named; public event Action Manned;

        /// <summary>Kennung dieses Rechners, an der eine Partie ihn wiedererkennt; 0 = keine. Und ob er nur zusehen will.</summary>
        public ulong Id; public bool Watch;

        readonly string name; readonly ulong session = Invite.Dice();
        Link link; bool solo;
        readonly List<Command> pending = new List<Command>();
        /// <summary>Der Verlauf, soweit er bekannt ist; die Welt ist mit den ersten Begun Runden schon durch.</summary>
        readonly Annals log = new Annals();
        /// <summary>Verschickte Befehle, deren Runde noch nicht zurück ist. Reißt vorher die Verbindung ab, gehen sie noch einmal auf die Reise.</summary>
        readonly SortedDictionary<int, List<Command>> sent = new SortedDictionary<int, List<Command>>();
        int delay, goal, lastSent, sumTurn = -1; uint sum; bool active;
        double acc;
        long lastPing, lastUpdate = Environment.TickCount64, askedAt;
        bool disposed, told;
        readonly bool[] reported = new bool[GameSetup.MaxPlayers]; readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew(); long asking = -1; int took = -1;

        /// <param name="resume">Ein Verlauf, den dieser Rechner schon kennt; dann braucht ihm der Server nur zu schicken, was darüber hinausgeht.</param>
        public GameClient(string host, int port, string name, string token = "", SaveGame resume = null)
        {
            this.name = name; if (resume != null) { Setup = resume.Setup; foreach (var t in resume.Turns) log.Add(t); } home.Host = host; home.Port = port; calls.Add(new Call { Place = home, Token = token, Way = Dial(host, port, 8000) });
        }
        /// <summary>Mit einer Einladung über das Internet. Der Weg kann dauern, bis der Gastgeber die Antwort eingetragen hat.</summary>
        public GameClient(Visit visit, string name) { this.name = name; Visit = visit; home.Udp.AddRange(visit.Invite.Ways); home.Broker = visit.Invite.Broker; home.Room = visit.Invite.Room; calls.Add(new Call { Place = home, Way = visit.Way }); }
        /// <summary>Wie der Gast zum Gastgeber findet; null ohne Einladung.</summary>
        public Visit Visit { get; private set; }
        /// <summary>Laufzeit zu jedem Platz in Millisekunden, −1 = unbekannt; und ob sie über den Vermittler führt.</summary>
        public int[] Pings { get; } = { -1, -1, -1, -1, -1, -1, -1, -1 }; public bool[] Relayed { get; } = new bool[GameSetup.MaxPlayers];

        // ------------------------------------------------------------ Lage der Partie
        /// <summary>Ob und warum die Partie für alle steht, wer sie angehalten hat (−1 = niemand) und welche Plätze gerade ihren Menschen vermissen (ein Bit je Platz).</summary>
        public Halt Halted { get; private set; } public int HaltedBy { get; private set; } = -1; public int Missing { get; private set; }
        long haltAt; int goIn = -1, waitIn = -1;
        /// <summary>Millisekunden, bis es weitergeht, und bis die Partie nicht länger auf die Fehlenden wartet; −1 = offen.</summary>
        public int GoesIn => goIn < 0 ? -1 : (int)Math.Max(0, goIn - (Environment.TickCount64 - haltAt)); public int WaitsFor => waitIn < 0 ? -1 : (int)Math.Max(0, waitIn - (Environment.TickCount64 - haltAt));
        /// <summary>Wie es um jeden Platz steht, wie weit sein Mensch schon geladen hat (in Prozent), und wer zusieht.</summary>
        public Seat[] Seats { get; } = new Seat[GameSetup.MaxPlayers]; public int[] Loads { get; } = new int[GameSetup.MaxPlayers]; public string[] Audience { get; private set; } = Array.Empty<string>(); readonly uint[] marks = new uint[GameSetup.MaxPlayers];
        /// <summary>Ob die Partie Zuschauer einlässt; zu sehen im Warteraum.</summary>
        public Eyes Eyes { get; private set; }

        void Fail(string why) { if (State == ClientState.Failed) return; State = ClientState.Failed; Error = why; link?.Dispose(); }

        public void Update(double dt)
        {
            if (State == ClientState.Failed || disposed) return; if (Tape != null) { Play(dt); return; }
            // Nach eigenem Stillstand (Laden, Ruhezustand) nicht den Gastgeber für tot halten
            long now = Environment.TickCount64; bool slept = now - lastUpdate > 2000; lastUpdate = now;
            if (link != null)
            {
                if (slept) link.LastReceive = now; link.Patience = State == ClientState.Running && !CatchingUp ? Protocol.BriskMs : Protocol.TimeoutMs; link.Poll(Handle); if (link.TimedOut) link.Dispose(); if (State == ClientState.Failed) return;
                if (link.Closed) Lost();
            }
            if (calls.Count > 0) Meet(now, slept); if (State == ClientState.Failed) return; Tend(now); if (State == ClientState.Failed) return;
            if (link != null && now - lastPing > 1000) { lastPing = now; if (asking < 0) asking = clock.ElapsedMilliseconds; link.Send(Msg.Ping, w => { w.Write((ushort)(took < 0 ? ushort.MaxValue : Math.Min(took, 9999))); w.Write(World == null ? 0 : Begun); }); }
            if (State == ClientState.Running && !Paused) Simulate(dt);
        }

        void Handle(Msg m, BinaryReader r)
        {
            switch (m)
            {
                case Msg.Welcome:
                    {
                        int s = r.ReadByte(); if (s >= GameSetup.MaxPlayers) s = -1; IsHost = r.ReadBoolean(); solo = !r.ReadBoolean(); Array.Clear(reported, 0, reported.Length); told = false; bool moved = s != Slot; Slot = s; active = false;
                        if (State == ClientState.Connecting) State = ClientState.Lobby; else if (State == ClientState.Running) { CatchingUp = true; if (moved) Leaps++; }
                        break;
                    }
                case Msg.Reject: Fail(r.ReadString()); break;
                case Msg.Lobby: Setup = GameSetup.Read(r); for (int i = 0; i < Ready.Length; i++) Ready[i] = r.ReadBoolean(); Eyes = (Eyes)r.ReadByte(); ReadAudience(r); break;
                case Msg.Start: Start(r); break;
                case Msg.Bundle: { int t = r.ReadInt32(); if (t != log.Count) throw new InvalidDataException("Falsche Runde"); Learn(Command.ReadList(r)); WaitingFor = ""; break; }
                case Msg.History: { int t = r.ReadInt32(), n = r.ReadInt32(); if (t != log.Count) throw new InvalidDataException("Falsche Runde"); for (int i = 0; i < n; i++) Learn(Command.ReadList(r)); break; }
                case Msg.ChatLine: { int s = r.ReadByte(), to = r.ReadByte(); string who = r.ReadString(); Chat.Add((s, r.ReadString(), to, who)); break; }
                case Msg.Activate: { int first = r.ReadInt32(); delay = r.ReadByte(); active = true; CatchingUp = false; lastSent = first - 1; Again(); Owe(Begun); break; }
                case Msg.Pace: delay = r.ReadByte(); Owe(Begun); break;
                case Msg.PlayerName: { int s = r.ReadByte(); string nm = r.ReadString(); if (World != null && s < World.Players.Length) World.Players[s].Name = Setup.Slots[s].Name = nm; Named?.Invoke(s, nm); break; }
                case Msg.Halted: Halted = (Halt)r.ReadByte(); HaltedBy = r.ReadSByte(); Missing = r.ReadByte(); goIn = r.ReadInt32(); waitIn = r.ReadInt32(); haltAt = Environment.TickCount64; break;
                case Msg.Seats: { bool news = false; for (int i = 0; i < Seats.Length; i++) { Seats[i] = (Seat)r.ReadByte(); Loads[i] = r.ReadByte(); uint k = r.ReadUInt32(); news |= k != marks[i]; marks[i] = k; } ReadAudience(r); if (news) Manned?.Invoke(); break; }
                case Msg.Pings: for (int i = 0; i < Pings.Length; i++) { int v = r.ReadUInt16(); Pings[i] = v == ushort.MaxValue ? -1 : v & 0x7FFF; Relayed[i] = v != ushort.MaxValue && v >= 0x8000; } break;
                case Msg.Ping: if (asking >= 0) { int t = (int)(clock.ElapsedMilliseconds - asking); took = took < 0 ? t : (took * 3 + t) / 4; asking = -1; } break;
                case Msg.Desync: Desync = true; break;
                case Msg.Waiting: WaitingFor = r.ReadString(); break;
                case Msg.Heirs: ReadHeirs(r); break;
                case Msg.Farewell: if (Server != null) break; parted = true; link.Dispose(); break;
            }
        }
        void ReadAudience(BinaryReader r) { var l = new string[r.ReadByte()]; for (int i = 0; i < l.Length; i++) l[i] = r.ReadString(); Audience = l; }

        /// <summary>
        /// Eine Partie beginnt, oder wir finden wieder zu ihr. Kennen wir denselben Verlauf schon ein Stück weit, bleibt die Welt, wie sie ist, und wir lassen uns nur den Rest schicken.
        /// </summary>
        void Start(BinaryReader r)
        {
            int rules = r.ReadByte(); if (rules < 1 || rules > GameSetup.Latest) throw new InvalidDataException("Unbekannte Regeln"); var setup = GameSetup.Begun(r, rules); int count = r.ReadInt32(); uint theirs = r.ReadUInt32(); delay = r.ReadByte(); bool playing = r.ReadBoolean(), open = r.ReadBoolean();
            bool same = log.Count > 0 && Setup.Seed == setup.Seed && Setup.Rules == setup.Rules && log.Sum(Math.Min(count, log.Count)) == theirs;
            // Hat der andere weniger gehört, nimmt er die fehlenden Runden von uns, solange er auf alle wartet; sonst gilt, was er weiß
            if (same && log.Count > count) { if (open) Lend(count); else if (World == null || Begun <= count) log.Cut(count); else same = false; }
            if (!same) { log.Cut(0); if (World != null) Leaps++; World = null; }
            if (World == null) { Setup = setup; World = new World(setup); acc = 0; }
            int known = log.Count; uint mine = log.Sum(known); link.Send(Msg.Follow, w => { w.Write(known); w.Write(mine); });
            goal = count; active = playing; lastSent = count - 1; CatchingUp = !playing; State = ClientState.Running; WaitingFor = "";
        }
        void Lend(int from)
        {
            while (from < log.Count) { int at = from; from = log.Pack(at, log.Count, out var block); int n = from - at; link.Send(Msg.Lend, w => { w.Write(at); w.Write(n); w.Write(block); }); }
        }
        /// <summary>Was vor einem Abriss noch in keine Runde kam, geht noch einmal auf die Reise.</summary>
        void Again() { int at = 0; foreach (var l in sent.Values) { pending.InsertRange(at, l); at += l.Count; } sent.Clear(); }
        /// <summary>Eine Runde ist da. Fehlen darin die eigenen Befehle, weil der Server uns inzwischen für verloren hielt, gehen sie noch einmal hinaus.</summary>
        void Learn(List<Command> turn) { if (sent.Remove(log.Count, out var l) && l.Count > 0 && !turn.Exists(c => c.Player == Slot)) pending.InsertRange(0, l); log.Add(turn); }

        /// <summary>So viele Runden haben schon begonnen.</summary>
        int Begun => (World.Tick + Protocol.TicksPerTurn - 1) / Protocol.TicksPerTurn;
        /// <summary>Verschickt die eigenen Befehle für alle Runden, die beim jetzigen Vorlauf fällig sind.</summary>
        void Owe(int begun)
        {
            while (active && lastSent < begun + delay - 1)
            {
                int turn = ++lastSent; var mine = new List<Command>(pending); pending.Clear(); sent[turn] = mine; int st = sumTurn; uint s = sum; sumTurn = -1;
                link.Send(Msg.Turn, w => { w.Write(turn); Command.WriteList(w, mine); w.Write(st); w.Write(s); });
            }
        }

        void Simulate(double dt)
        {
            if (CatchingUp)
            {
                // Je Bild höchstens rund 40 ms rechnen, damit das Fenster reagiert
                var clock = System.Diagnostics.Stopwatch.StartNew(); while (clock.ElapsedMilliseconds < 40 && Advance()) { }
                acc = 0; Alpha = 1; if (Tape != null || Begun < goal || log.Count - Begun > delay + 2) return;
                long now = Environment.TickCount64; if (Slot < 0) CatchingUp = false; else if (link != null && now - askedAt > 100) { askedAt = now; int at = Begun; link.Send(Msg.CaughtUp, w => w.Write(at)); }
                return;
            }
            const double step = 1.0 / Defs.TicksPerSecond; int spare = Tape != null ? 0 : log.Count - Begun;
            // Liegen mehr Runden als geplant bereit, sanft aufholen. Ist die Partie entschieden, bekommt ein Zuschauer den Rest auf einmal; er sieht ihn trotzdem in Ruhe
            double rate = Tape != null || Slot < 0 && spare > 100 ? Speed : Speed * (spare > delay + 2 ? 1.5 : spare > delay ? 1.05 : 1.0);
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
        bool Advance()
        {
            List<Command> cmds = null;
            if (World.Tick % Protocol.TicksPerTurn == 0)
            {
                int turn = World.Tick / Protocol.TicksPerTurn;
                if (Tape != null) { if (turn >= Tape.Turns.Count) return false; cmds = Tape.Turns[turn]; }
                else
                {
                    // Eine Runde beginnt: weitersagen und die eigenen Befehle für eine der nächsten abschicken
                    if (turn >= log.Count) return false; cmds = log[turn]; Turned?.Invoke(cmds); if (active) { if (turn % 10 == 0) { sumTurn = turn; sum = World.Checksum(); } Owe(turn + 1); }
                }
            }
            World.Step(cmds);
            if (IsHost && World.Tick % 20 == 0)
            {
                foreach (var p in World.Players) if (p.Active && !p.Raider && p.Defeated && !reported[p.Id]) { reported[p.Id] = true; link?.Send(Msg.SlotDead, w => w.Write((byte)p.Id)); }
                if (World.Over && !told) { told = true; link?.Send(Msg.Decided); }
            }
            Ticked?.Invoke();
            World.Events.Clear();
            return true;
        }

        public void Issue(Command c)
        {
            if (State != ClientState.Running || CatchingUp || Tape != null || Slot < 0) return;
            c.Player = (byte)Slot;
            if (c.Ids.Length > 400) Array.Resize(ref c.Ids, 400);
            if (pending.Count < 200) pending.Add(c);
        }
        public void Configure(GameSetup s) => Configure(s, Eyes);
        public void Configure(GameSetup s, Eyes eyes) => link?.Send(Msg.Configure, w => { s.Write(w); w.Write((byte)eyes); });
        public void SetSlot(Faction f, int team) => link?.Send(Msg.SetSlot, w => { w.Write((byte)f); w.Write((byte)team); });
        public void SetReady(bool v) => link?.Send(Msg.Ready, w => w.Write(v));
        public void StartGame() => link?.Send(Msg.StartGame);
        /// <param name="team">Nur an die eigene Seite.</param>
        public void Say(string text, bool team = false) => link?.Send(Msg.Chat, w => { w.Write((byte)(team ? 1 : 0)); w.Write(text); });
        /// <summary>Hält die Partie für alle an oder lässt sie weitergehen.</summary>
        public void Pause(bool on) => link?.Send(Msg.Halt, w => w.Write(on));
        /// <summary>Zusehen statt mitspielen oder umgekehrt.</summary>
        public void Switch(bool watch) => link?.Send(Msg.Watch, w => w.Write(watch));
        /// <summary>Auf einen anderen Platz, solange sich alle sammeln.</summary>
        public void Sit(int slot) => link?.Send(Msg.Sit, w => w.Write((byte)slot));

        public SaveGame Save()
        {
            // Nur ganze Runden sichern; eine halb gerechnete Runde wird beim Laden vollständig nachgeholt
            var g = new SaveGame { Setup = Setup, Turns = log.First(Begun), Slot = Math.Max(0, Slot), Net = !solo, Guest = Slot < 0 }; Array.Copy(marks, g.Marks, marks.Length); return g;
        }

        public void Dispose()
        {
            if (disposed) return; disposed = true; if (link != null) { link.Send(Msg.Bye); link.Dispose(); } Farewell(); Server?.Dispose(); Past?.Dispose(); Visit?.Dispose();
        }
        /// <summary>Für Proben: Die Verbindung reißt ab, ohne dass sich jemand verabschiedet. crash: Mit ihr ist das ganze Programm fort.</summary>
        internal void Cut(bool crash = true) { link?.Dispose(); if (!crash) return; disposed = true; Farewell(); Server?.Kill(); Visit?.Dispose(); }
    }

    /// <summary>Wiedergabe: Statt vom Server kommen die Befehle aus einer Aufzeichnung.</summary>
    public sealed partial class GameClient
    {
        /// <summary>Die Aufzeichnung, die gerade läuft; null in einer echten Partie.</summary>
        public SaveGame Tape { get; } public Chronicle Past { get; }
        public int Length => Tape.Turns.Count * Protocol.TicksPerTurn;
        /// <summary>Zeitpunkt, zu dem gerade gesprungen wird; −1 = keiner.</summary>
        public int Goal { get; private set; } = -1;
        /// <summary>Zählt die Sprünge: Danach ist nichts mehr, wo es war, und die Darstellung muss neu beginnen. In Netzpartien auch, wenn die Welt neu aufgebaut wird oder der eigene Platz wechselt.</summary>
        public int Leaps { get; private set; }
        public bool Ended => Tape != null && Goal < 0 && World.Tick >= Length;
        int line;

        public GameClient(SaveGame tape) { name = ""; Tape = tape; Slot = tape.Slot; Setup = tape.Setup; World = new World(Setup); Past = new Chronicle(tape, World.Size); State = ClientState.Running; }

        void Play(double dt)
        {
            if (Goal < 0) { if (!Paused) Simulate(dt); while (line < Tape.Lines.Count && Tape.Lines[line].Tick <= World.Tick) { var l = Tape.Lines[line++]; Chat.Add((l.Slot, l.Text, 0, "")); } return; }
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
            int turns = Math.Min(Tape.Turns.Count, Begun); var g = new SaveGame { Setup = Setup, Slot = slot, Turns = Tape.Turns.GetRange(0, turns) }; var hand = new List<Command>();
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
        /// <summary>Aus einer Netzpartie, und woran sie die Rechner wiedererkennt, die auf den Plätzen saßen (0 = unbekannt). Steht am Ende der Datei, wo ältere Fassungen nicht hinsehen.
        /// Guest: aufgezeichnet von jemandem, der nur zusah.</summary>
        public bool Net, Guest; public readonly uint[] Marks = new uint[GameSetup.MaxPlayers];
        /// <summary>Nur in Aufzeichnungen: wann es losging, allein gespielt, Nachrichten (Takt, Absender, Text), Ausgang (−1 = offen) und bis zu welcher Runde der Spieler selbst gespeichert hat.</summary>
        public bool Recorded, Solo; public DateTime Began; public readonly List<(int Tick, int Slot, string Text)> Lines = new List<(int, int, string)>(); public int Winner = -1, Kept; public Triumph How;
        /// <summary>Spielzeit in Sekunden.</summary>
        public int Seconds => Turns.Count * Protocol.TicksPerTurn / Defs.TicksPerSecond;
        /// <summary>Stand der Regeln am Ende des Verlaufs: Wer eine alte Partie einmal fortgesetzt hat, spielte ab da nach neueren.</summary>
        public int Rules { get { int n = Setup.Rules; foreach (var t in Turns) foreach (var c in t) if (c.Type == Cmd.Renew && c.Arg > n) n = c.Arg; return n; } }
        /// <summary>Führt diesen Platz am Ende des Verlaufs ein Mensch?</summary>
        public bool Human(int slot) { bool h = Setup.Slots[slot].Type == SlotType.Human; foreach (var t in Turns) foreach (var c in t) if (c.Player == slot && (c.Type == Cmd.ToAi || c.Type == Cmd.ToHuman)) h = c.Type == Cmd.ToHuman; return h; }
        /// <param name="layout">Aufbau der Datei: der heutige; nur Prüfungen schreiben Dateien, wie sie ältere Fassungen hinterließen.</param>
        public void Write(Stream s, int layout = GameSetup.Latest)
        {
            var w = new BinaryWriter(s);
            w.Write(Magic); w.Write(Protocol.Oldest + layout - 1); w.Write((byte)Slot); Setup.Write(w, layout); w.Write(Turns.Count);
            foreach (var t in Turns) Command.WriteList(w, t);
            if (Net) { w.Write((byte)1); foreach (uint m in Marks) w.Write(m); }
            w.Flush();
        }
        public static SaveGame Read(Stream s)
        {
            var r = new BinaryReader(s); int magic = r.ReadInt32(); if (magic == Recorder.Magic) return Recorder.Read(r);
            if (magic != Magic) throw new InvalidDataException("Kein passender Spielstand."); int rules = Protocol.RulesOf(r.ReadInt32());
            var g = new SaveGame { Slot = r.ReadByte(), Setup = GameSetup.Begun(r, rules) }; if (g.Slot >= GameSetup.MaxPlayers) throw new InvalidDataException("Ungültiger Spielstand");
            int n = r.ReadInt32();
            for (int i = 0; i < n; i++) g.Turns.Add(Command.ReadList(r));
            if (s.ReadByte() == 1) { g.Net = true; for (int i = 0; i < g.Marks.Length; i++) g.Marks[i] = r.ReadUInt32(); }
            return g;
        }
    }

    /// <summary>Lauscht auf Partien im lokalen Netz.</summary>
    public sealed class LanBrowser : IDisposable
    {
        /// <summary>Open: freie Plätze. Running: läuft schon. Waiting: wird fortgesetzt und wartet auf ihre Leute. Eyes: Zuschauer willkommen?</summary>
        public sealed class Entry { public string Name, Host; public int Port, Open; public bool Running, Waiting; public Eyes Eyes; public long Seen; }
        public readonly List<Entry> Games = new List<Entry>();
        /// <summary>Name einer Partie im Netz, die mit einer anderen Fassung läuft; null, wenn es keine gibt.</summary>
        public string Stranger { get; private set; } long strange;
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
                        if (r.ReadInt32() != Protocol.Magic) continue; bool same = r.ReadInt32() == Protocol.Version;
                        int port = r.ReadInt32(); string name = Protocol.Clean(r.ReadString(), 40); if (!same) { Stranger = name; strange = Environment.TickCount64; continue; } int open = r.ReadByte(), state = r.ReadByte(); var eyes = (Eyes)r.ReadByte();
                        string host = from.Address.ToString();
                        var e = Games.Find(g => g.Host == host && g.Port == port);
                        if (e == null) { if (Games.Count >= 50) continue; Games.Add(e = new Entry { Host = host, Port = port }); }
                        e.Name = name; e.Open = open; e.Running = state > 0; e.Waiting = state == 2; e.Eyes = eyes; e.Seen = Environment.TickCount64;
                    }
                    catch (Exception e) when (e is IOException || e is FormatException || e is ArgumentException) { }
                }
            }
            catch (SocketException) { }
            Games.RemoveAll(g => Environment.TickCount64 - g.Seen > 4000); if (Environment.TickCount64 - strange > 4000) Stranger = null;
        }
        public void Dispose() => udp?.Dispose();
    }
}
