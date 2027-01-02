using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using Grenzmark.Sim;

namespace Grenzmark.Net
{
    /// <summary>
    /// Die laufende Partie: der Verlauf aller Runden, wer welchen Platz führt und wann es weitergeht.
    /// Jeder bekommt den Verlauf ab der Stelle, die ihm fehlt. Nachzügler, Rückkehrer, Zuschauer und alle, die einen Spielstand fortsetzen, gehen deshalb denselben Weg.
    /// </summary>
    public sealed partial class GameServer
    {
        /// <summary>Wartezeiten in Millisekunden: Vorwarnung, bevor es weitergeht; auf jemanden, dessen Verbindung abgerissen ist. Proben verkürzen sie.</summary>
        internal static int Count = 3000, Patient = 30000;
        /// <summary>So oft darf jeder eine freie Partie anhalten.</summary>
        public const int MostHalts = 5;
        /// <summary>Um so viele Runden hinkt ein Zuschauer hinterher, damit er niemandem etwas verraten kann.</summary>
        internal static int Lag = 120 * Defs.TicksPerSecond / Protocol.TicksPerTurn;

        bool running, desync, decided;
        /// <summary>Womit die Partie begann, und was seither geschah.</summary>
        GameSetup started; Annals past = new Annals();
        /// <summary>Je Platz: Führt ihn nach dem Verlauf ein Mensch? Ist er besiegt? Wer saß zuletzt dort (und bei einem Spielstand: wer damals)? Wie sagen wir es, wenn der Computer übernimmt? Wie oft hat er angehalten?</summary>
        readonly bool[] human = new bool[GameSetup.MaxPlayers], dead = new bool[GameSetup.MaxPlayers]; readonly uint[] marks = new uint[GameSetup.MaxPlayers], owners = new uint[GameSetup.MaxPlayers]; readonly byte[] farewell = new byte[GameSetup.MaxPlayers]; readonly int[] halts = new int[GameSetup.MaxPlayers];
        readonly Dictionary<int, uint> sums = new Dictionary<int, uint>(); int delay = 1, near, wide; long bundleAt;
        /// <summary>Warum die Partie steht; wer angehalten hat; welche Plätze ihren Menschen verloren haben; wann es weitergeht und wie lange noch gewartet wird, 0 = offen.</summary>
        Halt why; int by = -1, missing; long goAt, waitUntil; byte[] seats = Array.Empty<byte>();
        /// <summary>So viele Runden im Voraus werden Befehle erteilt.</summary>
        public int Delay => delay;

        /// <summary>Woran eine Partie einen Rechner wiedererkennt, ohne dass daraus seine Kennung hervorgeht. 0 = niemand.</summary>
        internal static uint MarkOf(ulong id, uint seed) { if (id == 0) return 0; unchecked { ulong h = (id ^ seed * 0x9E3779B97F4A7C15UL) * 0xBF58476D1CE4E5B9UL; h ^= h >> 31; h *= 0x94D049BB133111EBUL; h ^= h >> 32; return Math.Max(1, (uint)h); } }

        // ------------------------------------------------------------ Beginn
        /// <summary>Die Plätze stehen fest, es geht los.</summary>
        void Begin()
        {
            running = true; started = Clone(setup); delay = lan ? Span() : 1;
            for (int i = 0; i < human.Length; i++) human[i] = started.Slots[i].Type == SlotType.Human;
            // Ein Befehl muss zum Gastgeber und wieder zurück sein, bevor seine Runde beginnt: Die ersten bleiben leer
            for (int i = 0; i < delay; i++) Add(new List<Command>()); bundleAt = Environment.TickCount64;
            foreach (var p in peers) if (p.In) { p.Mark = MarkOf(p.Id, started.Seed); if (p.Slot >= 0) { marks[p.Slot] = owners[p.Slot] = p.Mark; p.NextTurn = p.FirstTurn = delay; p.Playing = true; } Brief(p, 0); }
            home = peers.Find(p => p.Host)?.Slot ?? -1; TellSeats(); TellHeirs();
        }
        /// <summary>Übernimmt einen Verlauf, der schon ein Stück weit reicht.</summary>
        void Resume(SaveGame save)
        {
            running = true; started = Clone(save.Setup); if (lan) delay = 3; for (int i = 0; i < human.Length; i++) { human[i] = started.Slots[i].Type == SlotType.Human; marks[i] = owners[i] = save.Marks[i]; farewell[i] = 1; }
            foreach (var t in save.Turns) Add(t); home = save.Slot;
            // Eine Partie aus einer älteren Fassung bekommt ab hier alles, was seither dazukam
            if (save.Rules < GameSetup.Latest) Add(new List<Command> { new Command { Type = Cmd.Renew, Player = (byte)Math.Max(0, save.Slot), Arg = GameSetup.Latest } });
        }
        /// <summary>Platz des Gastgebers; in einem Spielstand der, von dem er stammt.</summary>
        int home = -1;
        void Add(List<Command> turn) { past.Add(turn); foreach (var c in turn) if (c.Player < human.Length && (c.Type == Cmd.ToAi || c.Type == Cmd.ToHuman)) human[c.Player] = c.Type == Cmd.ToHuman; }

        // ------------------------------------------------------------ Plätze
        bool Active(int i) => started.Slots[i].Type >= SlotType.Human;
        bool Vacant(int i) => Active(i) && !peers.Exists(q => q.In && q.Slot == i);
        /// <summary>Hier könnte jemand Neues einsteigen.</summary>
        bool Joinable(int i) => lan && Vacant(i) && !dead[i];
        /// <summary>
        /// Wohin einer gehört: auf den Platz, den er von diesem Rechner aus schon hatte, sonst auf den unter seinem Namen, auch wenn der besiegt ist.
        /// Fremde bekommen einen, den nie ein Mensch führte, und erst zuletzt einen verlassenen. −1 = nichts frei.
        /// </summary>
        int SeatFor(Peer p)
        {
            int best = -1, rank = 9; if (!lan) return Math.Max(0, home >= 0 ? home : Array.FindIndex(started.Slots, s => s.Type == SlotType.Human));
            for (int i = 0; i < GameSetup.MaxPlayers; i++)
            {
                if (!Vacant(i)) continue; bool same = marks[i] != 0 && marks[i] == p.Mark, alike = marks[i] != 0 && setup.Slots[i].Name == p.Name;
                int v = same ? alike ? 0 : 1 : p.Host && i == home ? 2 : alike ? 3 : dead[i] ? 9 : marks[i] == 0 ? 4 : 5; if (v < rank) { rank = v; best = i; }
            }
            return best;
        }
        /// <summary>Lässt jemanden in die laufende Partie. Er rechnet erst nach, was geschah, und führt seinen Platz, sobald er sich meldet.</summary>
        /// <param name="known">So viele Runden kennt er schon; −1 = er ist als Zuschauer schon dabei.</param>
        void Enter(Peer p, int known, int seat)
        {
            int slot = seat >= 0 ? seat : SeatFor(p); if (slot < 0) { Refuse(p, Admits == Eyes.None ? "In dieser Partie ist kein Platz frei. Einsteigen geht nur auf Plätze, die ein Computer führt." : "In dieser Partie ist kein Platz frei. Du kannst aber zusehen."); return; }
            Seated(p, slot); if (known >= 0) Brief(p, known);
        }
        void Seated(Peer p, int slot)
        {
            p.Slot = slot; p.In = begun = true; p.Watching = p.Playing = false; p.Turns.Clear(); marks[slot] = p.Mark; Welcome(p); Rename(slot, p.Name != "" ? p.Name : lan ? "Spieler " + (slot + 1) : started.Slots[slot].Name);
        }
        void Rename(int slot, string name) { if (setup.Slots[slot].Name == name) return; setup.Slots[slot].Name = name; foreach (var q in peers) if (q.In) SendName(q, slot); }
        void SendName(Peer to, int slot) => to.Link.Send(Msg.PlayerName, w => { w.Write((byte)slot); w.Write(setup.Slots[slot].Name); });
        /// <summary>Alles, was einer über die laufende Partie wissen muss. Ab welcher Runde ihm der Verlauf fehlt, sagt er dann selbst.</summary>
        void Brief(Peer p, int known)
        {
            p.Sent = -1; Outline(p, known); for (int i = 0; i < GameSetup.MaxPlayers; i++) if (setup.Slots[i].Name != started.Slots[i].Name) SendName(p, i);
            SendHalt(p); if (seats.Length > 0) p.Link.Send(Msg.Seats, w => w.Write(seats)); if (past.Count > 0 && started != null) { TellSeats(); TellHeirs(); }
        }
        /// <summary>Startdaten, Länge des Verlaufs und die Prüfsumme an der Stelle, bis zu der ihn beide kennen könnten.</summary>
        void Outline(Peer p, int known) => p.Link.Send(Msg.Start, w => { w.Write((byte)started.Rules); started.Write(w, started.Rules); int n = Math.Max(Horizon(p), Math.Min(known, past.Count)); w.Write(n); w.Write(past.Sum(Math.Min(n, known))); w.Write((byte)delay); w.Write(p.Playing); w.Write(why >= Halt.Gather); });

        // ------------------------------------------------------------ Nachrichten
        void Course(Peer p, Msg m, BinaryReader r)
        {
            switch (m)
            {
                case Msg.Follow: { int from = r.ReadInt32(); uint sum = r.ReadUInt32(); if (from < 0 || from > past.Count || past.Sum(from) != sum) Outline(p, Math.Max(0, from)); else p.Sent = from; break; }
                case Msg.Lend:
                    // Der alte Gastgeber ist mitten im Verteilen verschwunden, und dieser hier hat noch mehr von ihm gehört als wir
                    if (why < Halt.Gather) return; for (int from = r.ReadInt32(), n = r.ReadInt32(), i = 0; i < n; i++) { var t = Command.ReadList(r); if (from + i == past.Count) Add(t); }
                    break;
                case Msg.Turn:
                    if (!p.Playing) return;
                    int turn = r.ReadInt32();
                    if (turn != p.NextTurn || p.Turns.Count > 100) { p.Link.Dispose(); return; }
                    var list = Command.ReadList(r);
                    list.RemoveAll(c => c.Type == Cmd.ToAi || c.Type == Cmd.ToHuman);
                    if (list.Count > 200) list.RemoveRange(200, list.Count - 200);
                    foreach (var c in list) c.Player = (byte)p.Slot;     // Absender bestimmt der Server
                    p.Turns[turn] = list; p.NextTurn++; if (lan && turn > p.FirstTurn + 30) p.Link.Patience = Protocol.BriskMs;
                    int sumTurn = r.ReadInt32(); uint own = r.ReadUInt32();
                    if (sumTurn >= 0 && !desync)
                    {
                        if (!sums.TryGetValue(sumTurn, out uint other)) { sums[sumTurn] = own; sums.Remove(sumTurn - 200); }
                        else if (other != own) { desync = true; Broadcast(Msg.Desync, w => w.Write(sumTurn)); }
                    }
                    break;
                case Msg.CaughtUp:
                    // Ab hier gehört der Platz ihm; seine erste Runde liegt weit genug in der Zukunft. Fehlt ihm noch zu viel, fragt er wieder
                    if (p.Playing || p.Slot < 0 || past.Count - r.ReadInt32() > delay + 4) return;
                    p.Playing = true; p.NextTurn = p.FirstTurn = past.Count + delay; p.Link.Send(Msg.Activate, w => { w.Write(p.NextTurn); w.Write((byte)delay); });
                    if ((missing >> p.Slot & 1) != 0) { missing &= ~(1 << p.Slot); TellHalt(); } TellSeats();
                    break;
                case Msg.Halt: Ask(p, r.ReadBoolean()); break;
                case Msg.Sit: { int to = r.ReadByte(); if (why != Halt.Gather || p.Slot < 0 || to >= GameSetup.MaxPlayers || !Vacant(to)) return; int from = p.Slot; Vacate(from); Seated(p, to); TellSeats(); break; }
                case Msg.SlotDead: { int d = r.ReadByte(); if (p.Host && d < dead.Length) dead[d] = true; break; }
                case Msg.Decided: if (p.Host) decided = true; break;
            }
        }
        /// <summary>Beim Sammeln verlässt jemand einen Platz: Er gehört wieder dem, der ihn damals hatte.</summary>
        void Vacate(int slot) { if (why != Halt.Gather) return; marks[slot] = owners[slot]; Rename(slot, started.Slots[slot].Name); }

        void Gone(Peer p)
        {
            if (p.Slot >= 0) { farewell[p.Slot] = (byte)(p.Bye ? 2 : 0); if (why == Halt.Gather) { farewell[p.Slot] = 1; Vacate(p.Slot); } else if (p.Playing && !p.Bye) Miss(p.Slot); }
            TellSeats(); if (!p.Bye && p.Link.Udp) online?.Summon(p.Link.At, p.Ways);
        }

        // ------------------------------------------------------------ Anhalten
        /// <summary>Ein Mitspieler ist plötzlich fort: Die Partie wartet eine Weile auf ihn.</summary>
        void Miss(int slot)
        {
            if (!lan || decided || dead[slot]) return; missing |= 1 << slot; if (why == Halt.None) { why = Halt.Lost; by = -1; } if (why == Halt.Lost) { goAt = 0; waitUntil = Environment.TickCount64 + Patient; } TellHalt();
        }
        void Ask(Peer p, bool on)
        {
            if (!lan || p.Slot < 0 || !p.Playing || dead[p.Slot] && !p.Host || decided) return;
            if (on)
            {
                if (why == Halt.None)
                {
                    if (!started.Raid && halts[p.Slot] >= MostHalts) { Tell(p, $"Du hast die Partie schon {MostHalts}-mal angehalten. Öfter geht es nicht."); return; }
                    halts[p.Slot]++; why = Halt.Asked; by = p.Slot;
                }
                // Bei einem Abriss heißt das: länger warten, bis jemand anders entscheidet; während des Countdowns: doch noch nicht
                else if (goAt == 0 && why != Halt.Lost) return; else if (why != Halt.Gather) { why = Halt.Asked; by = p.Slot; waitUntil = 0; }
                goAt = 0;
            }
            // Wo sich erst alle sammeln, entscheidet der Gastgeber
            else { if (why == Halt.None || goAt > 0 || why >= Halt.Gather && !p.Host) return; goAt = Environment.TickCount64 + Count; }
            TellHalt();
        }
        void TellHalt() { foreach (var p in peers) if (p.In) SendHalt(p); }
        void SendHalt(Peer p)
        {
            long now = Environment.TickCount64; p.Link.Send(Msg.Halted, w => { w.Write((byte)why); w.Write((sbyte)by); w.Write((byte)missing); w.Write(goAt == 0 ? -1 : (int)Math.Max(0, goAt - now)); w.Write(waitUntil == 0 || goAt > 0 ? -1 : (int)Math.Max(0, waitUntil - now)); });
        }
        /// <summary>Darf es weitergehen?</summary>
        bool Moving(long now)
        {
            if (why == Halt.None) return true;
            if (goAt == 0 && (why == Halt.Lost && (missing == 0 || now >= waitUntil) || why == Halt.Heir && Met(now)))
            {
                // Hatte jemand angehalten, bevor der Gastgeber ausfiel, bleibt es dabei
                if (why == Halt.Heir && held >= 0) { why = Halt.Asked; by = held; held = -1; waitUntil = 0; TellHalt(); return false; } goAt = now + Count; TellHalt();
            }
            if (goAt == 0 || now < goAt) return false;
            why = Halt.None; by = -1; missing = 0; goAt = waitUntil = 0; if (lan) { delay = Span(); Broadcast(Msg.Pace, w => w.Write((byte)delay)); } TellHalt(); return true;
        }

        // ------------------------------------------------------------ Runden
        void Bundle()
        {
            long now = Environment.TickCount64; if (!Moving(now) || !peers.Exists(p => p.Playing)) { bundleAt = now; return; }
            while (true)
            {
                int turn = past.Count; bool Owes(Peer p) => p.Playing && turn >= p.FirstTurn && !p.Turns.ContainsKey(turn);
                if (peers.Exists(Owes))
                {
                    if (now - bundleAt <= 1500) return; bundleAt = now; string names = ""; foreach (var q in peers) if (Owes(q)) names += (names == "" ? "" : ", ") + setup.Slots[q.Slot].Name;
                    Broadcast(Msg.Waiting, w => w.Write(names)); return;
                }
                var all = new List<Command>(); for (int i = 0; i < human.Length; i++)
                {
                    // Wer einen Platz führt, steht im Verlauf: Dort übernimmt der Computer, dort wieder ein Mensch
                    if (!Active(i) || dead[i]) continue; bool here = peers.Exists(p => p.Slot == i && p.Playing); if (here == human[i]) continue;
                    all.Add(new Command { Type = here ? Cmd.ToHuman : Cmd.ToAi, Player = (byte)i, Arg = here ? (byte)(marks[i] != 0 && marks[i] == owners[i] ? 2 : 0) : farewell[i] }); if (here) owners[i] = marks[i]; farewell[i] = 0;
                }
                peers.Sort((a, b) => a.Slot.CompareTo(b.Slot)); foreach (var p in peers) if (p.Turns.Remove(turn, out var own)) all.AddRange(own);
                Add(all); bundleAt = now;
            }
        }
        /// <summary>So weit reicht der Verlauf, den dieser hier sehen darf.</summary>
        int Horizon(Peer p) => !p.Watching || Admits == Eyes.Live || decided ? past.Count : Math.Max(0, past.Count - Lag);
        /// <summary>Schickt jemandem, was ihm vom Verlauf noch fehlt. Wer viel nachzuholen hat, liest langsam; der Rest folgt, sobald wieder Platz ist, und niemand wartet auf ihn.</summary>
        void Flush(Peer p)
        {
            if (p.Sent < 0) return; int to = Horizon(p);
            while (p.Sent < to && !p.Link.Closed)
            {
                if (to - p.Sent == 1) { int turn = p.Sent++; p.Link.Send(Msg.Bundle, w => { w.Write(turn); Command.WriteList(w, past[turn]); }); return; }
                if (!p.Link.Ready) return; int from = p.Sent; p.Sent = past.Pack(from, to, out var block); p.Link.Send(Msg.History, w => { w.Write(from); w.Write(p.Sent - from); w.Write(block); });
            }
        }

        // ------------------------------------------------------------ Vorlauf und Anwesenheit
        /// <summary>Weite Wege brauchen mehr Vorlauf.</summary>
        int Span() { int far = 0; foreach (var p in peers) if (p.Slot >= 0 && !p.Host && (p.Playing || past.Count == 0)) far = Math.Max(far, Far(p)); return Math.Clamp(1 + (far + 100) / 100, 3, 8); }
        /// <summary>Alle zwei Sekunden: Wird der Weg zu jemandem länger, wächst der Vorlauf bald, wird er kürzer, schrumpft er erst nach einer Weile.</summary>
        void Tune()
        {
            if (why != Halt.None) return; int want = Span(); wide = want > delay ? wide + 1 : 0; near = want < delay ? near + 1 : 0; if (wide < 2 && near < 15) return;
            delay = wide > 0 ? want : delay - 1; wide = near = 0; Broadcast(Msg.Pace, w => w.Write((byte)delay));
        }
        Seat SeatOf(int i, out int load)
        {
            load = 0; if (!Active(i)) return Seat.Nobody; var p = peers.Find(q => q.In && q.Slot == i); if (p == null) return human[i] && !dead[i] ? Seat.Away : Seat.Nobody;
            if (p.Playing) return Seat.Here; load = past.Count == 0 ? 99 : (int)Math.Min(99, 100L * p.At / past.Count); return Seat.Loading;
        }
        /// <summary>Wer da ist, wer fehlt, wer noch lädt und wer zusieht. Geschickt wird nur, was sich geändert hat.</summary>
        void TellSeats()
        {
            if (!lan) return; byte[] now; using (var ms = new MemoryStream()) { var w = new BinaryWriter(ms); for (int i = 0; i < GameSetup.MaxPlayers; i++) { w.Write((byte)SeatOf(i, out int load)); w.Write((byte)load); w.Write(marks[i]); } Audience(w); now = ms.ToArray(); }
            if (now.AsSpan().SequenceEqual(seats)) return; seats = now; Broadcast(Msg.Seats, w => w.Write(now));
        }

        // ------------------------------------------------------------ Nachfolge
        /// <summary>Der Wievielte in der Reihe diese Partie führt; −1 = der erste Gastgeber.</summary>
        internal int Rank { get; private set; } = -1; int old = -1, held = -1; bool parted;
        /// <summary>Übernimmt die Partie. Sie steht, bis sich alle wieder eingefunden haben.</summary>
        void Inherit(Estate e)
        {
            why = Halt.Heir; by = home; old = e.Old; parted = e.Parted; held = e.Held; Rank = e.Rank; waitUntil = Environment.TickCount64 + Gathering; Array.Copy(e.Dead, dead, dead.Length); Array.Clear(farewell, 0, farewell.Length); if (old >= 0 && parted) farewell[old] = 2;
            for (int i = 0; i < human.Length; i++) if (human[i] && !dead[i] && i != home && !(i == old && parted)) missing |= 1 << i; if (e.Gate != null) online = new Online(e.Gate, e.Router, e);
        }
        /// <summary>So lange wartet ein neuer Gastgeber auf alle; danach genügt ihm einer. Ganz allein macht er nur weiter, wenn es der Spieler so will oder ohnehin niemand mehr fehlt. Kommt später doch noch jemand, läuft die Frist für die Übrigen von vorn.</summary>
        internal static int Gathering = 15000;
        bool Met(long now)
        {
            if (!peers.Exists(p => p.Host && p.Playing)) return false; bool some = peers.Exists(p => p.Playing && !p.Host); int left = missing; if (old >= 0) left &= ~(1 << old); if (left == 0 && (some || parted)) return true;
            if (waitUntil == 0) { if (some) { waitUntil = now + Gathering; TellHalt(); } return false; } if (now < waitUntil) return false; if (some) return true; waitUntil = 0; TellHalt(); return false;
        }
        /// <summary>Sagt jedem, wer die Partie weiterführt, falls dieser Gastgeber ausfällt, und wie er alle anderen erreicht. Vorn stehen die, zu denen die Wege kurz und sicher sind.</summary>
        void TellHeirs()
        {
            if (!lan || why == Halt.Heir) return; var l = peers.FindAll(p => p.In && !p.Host); int Class(Peer p) => p.Slot < 0 ? 30 : !p.Playing ? 20 : (dead[p.Slot] ? 10 : 0) + (p.Link.Relayed ? 2 : p.Fickle ? 1 : 0); l.Sort((a, b) => Class(a) != Class(b) ? Class(a).CompareTo(Class(b)) : a.Order.CompareTo(b.Order));
            var on = online; ulong key = on?.Key ?? 0; var (broker, code, secret) = on?.Lease ?? ("", "", "");
            foreach (var q in peers)
            {
                // Der Gastgeber bekommt sie auch: Kommen ihm alle auf einmal abhanden, kann er sie dort suchen. Dafür muss er die letzte vollständige behalten
                if (!q.In || q.Host && why == Halt.Lost) continue; bool near = q.Link.At != null && IPAddress.IsLoopback(q.Link.At.Address); byte[] d;
                using (var ms = new MemoryStream())
                {
                    var w = new BinaryWriter(ms); w.Write((byte)Admits); w.Write(gameName); w.Write((sbyte)home); w.Write(key); w.Write(broker); w.Write(code); w.Write(q.Slot < 0 ? "" : secret); w.Write((byte)l.Count);
                    foreach (var p in l)
                    {
                        var tcp = new List<IPEndPoint>(); var udp = new List<IPEndPoint>(); var at = p.Link.At; void Add(List<IPEndPoint> to, IPEndPoint e) { if (!to.Contains(e)) to.Add(e); }
                        if (p.Door > 0) { if (at != null && !p.Link.Udp && (near || !IPAddress.IsLoopback(at.Address))) Add(tcp, new IPEndPoint(at.Address.IsIPv4MappedToIPv6 ? at.Address.MapToIPv4() : at.Address, p.Door)); foreach (var e in p.Homes) Add(tcp, e); }
                        if (key != 0) { if (p.Link.Udp && at != null) Add(udp, at); foreach (var e in p.Ways) Add(udp, e); } w.Write((sbyte)p.Slot); w.Write(p.Slot >= 0 && p.Playing && p.Door > 0); Ways.Write(w, tcp); Ways.Write(w, udp);
                    }
                    w.Write((sbyte)l.IndexOf(q)); d = ms.ToArray();
                }
                if (d.AsSpan().SequenceEqual(q.Heirs)) continue; q.Heirs = d; q.Link.Send(Msg.Heirs, w => w.Write(d));
            }
        }
    }
}
