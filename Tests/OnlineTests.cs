using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Grenzmark.Net;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Zwei Enden mit einer schlechten Leitung dazwischen; die Uhr läuft mit, ohne dass jemand wartet.</summary>
    sealed class Wires
    {
        public readonly Strand A, B; public long Now; public int Packets, Bytes, Biggest; public double Loss; public int Delay, Jitter; public double Double; public int Rate;
        readonly Random dice; readonly List<(long due, bool toA, byte[] d)> air = new List<(long, bool, byte[])>(); readonly long[] free = new long[2]; public bool Cut;
        public Wires(int seed) { dice = new Random(seed); A = new Strand(3, (d, n) => Fly(false, d, n)); B = new Strand(3, (d, n) => Fly(true, d, n)); }
        void Fly(bool toA, byte[] d, int n)
        {
            Packets++; Bytes += n; Biggest = Math.Max(Biggest, n); if (Cut || dice.NextDouble() < Loss) return; int k = toA ? 1 : 0; long start = Now;
            if (Rate > 0) { free[k] = Math.Max(free[k], Now * 1000) + n * 1000000L / Rate; start = free[k] / 1000; if (start - Now > 400) return; }      // voller Puffer im Router
            for (int i = dice.NextDouble() < Double ? 2 : 1; i > 0; i--) air.Add((start + Delay + dice.Next(Jitter + 1), toA, d.AsSpan(0, n).ToArray()));
        }
        public void Step() { Now++; foreach (var p in air.FindAll(p => p.due <= Now)) (p.toA ? A : B).Receive(p.d, 3, p.d.Length - 3, Now); air.RemoveAll(p => p.due <= Now); if (Now % 2 == 0) { A.Step(Now); B.Step(Now); } }
    }
    static void StrandTests()
    {
        Console.WriteLine("Verlässliche Strecke über UDP");
        // Große Mengen in beide Richtungen über Leitungen, die verlieren, vertauschen und verdoppeln
        foreach (var (what, loss, delay, jitter, twice) in new[] { ("gute Leitung", 0.0, 15, 3, 0.0), ("3 % Verlust", .03, 25, 15, .01), ("20 % Verlust, viel Durcheinander", .2, 60, 80, .1) })
        {
            var w = new Wires(5) { Loss = loss, Delay = delay, Jitter = jitter, Double = twice }; var dice = new Random(9); var up = new byte[600000]; var down = new byte[90000]; dice.NextBytes(up); dice.NextBytes(down);
            for (int at = 0; at < up.Length;) { int n = Math.Min(up.Length - at, dice.Next(4) == 0 ? dice.Next(1, 60000) : dice.Next(1, 90)); w.A.Write(up.AsSpan(at, n).ToArray()); at += n; } w.A.End();
            int sent = 0; var gotUp = new List<byte>(); var gotDown = new List<byte>(); var buf = new byte[7777]; bool endUp = false, endDown = false;
            while (w.Now < 120000 && !(endUp && endDown && w.A.Settled && w.B.Settled))
            {
                w.Step(); if (w.Now % 20 == 0 && sent < down.Length) { int n = Math.Min(down.Length - sent, 300); w.B.Write(down.AsSpan(sent, n).ToArray()); sent += n; if (sent == down.Length) w.B.End(); }
                int k = w.B.Read(buf, 0, buf.Length); if (k < 0) endUp = true; else gotUp.AddRange(buf.AsSpan(0, k).ToArray()); k = w.A.Read(buf, 5, 1000); if (k < 0) endDown = true; else gotDown.AddRange(buf.AsSpan(5, k).ToArray());
            }
            Check(endUp && endDown && gotUp.SequenceEqual(up) && gotDown.SequenceEqual(down), $"{what}: 690 kB unversehrt in {w.Now / 1000.0:0.0} s, {w.Bytes / 1000} kB in {w.Packets} Paketen (größtes {w.Biggest}), Laufzeit {w.A.Rtt} ms");
        }
        // So läuft eine Partie: alle 100 ms eine kleine Nachricht. Gemessen wird, wie lange sie unterwegs ist
        foreach (var (what, loss, limit) in new[] { ("ohne Verlust", 0.0, 60), ("2 % Verlust", .02, 220), ("10 % Verlust", .1, 260) })
        {
            var w = new Wires(3) { Loss = loss, Delay = 25, Jitter = 10 }; var late = new List<int>(); var buf = new byte[4000]; int have = 0; var got = new byte[4 * 3000];
            for (int turn = 0; turn < 3000;) { if (w.Now % 100 == 0) { var d = new byte[4]; BitConverter.TryWriteBytes(d, (int)w.Now); w.A.Write(d); turn++; } w.Step(); int n = w.B.Read(got, have, got.Length - have); for (int i = have / 4; i < (have + n) / 4; i++) late.Add((int)w.Now - BitConverter.ToInt32(got, i * 4)); have += n; }
            late.Sort(); int p99 = late[late.Count * 99 / 100]; Check(late.Count > 2990 && p99 <= limit && late[^1] < 700, $"Runden, {what}: Hälfte in {late[late.Count / 2]} ms, 99 von 100 in {p99} ms, längste {late[^1]} ms, {w.Bytes / 300} Byte je Sekunde");
        }
        // Ein Nachzügler holt den Verlauf über eine schmale Leitung; die Runden der anderen teilen sie sich
        {
            var w = new Wires(8) { Rate = 250000, Delay = 20, Jitter = 5 }; w.A.Write(new byte[1500000]); var buf = new byte[100000]; int got = 0, worst = 0; while (got < 1500000 && w.Now < 60000) { w.Step(); int n = w.B.Read(buf, 0, buf.Length); got += Math.Max(0, n); if (w.Now > 1500) worst = Math.Max(worst, w.A.Rtt); }
            Check(got == 1500000 && w.Now < 12000 && worst < 260, $"1,5 MB über eine Leitung mit 2 Mbit/s in {w.Now / 1000.0:0.0} s, dabei staut es sich höchstens {worst} ms");
        }
        // Kurzer Ausfall: danach geht es weiter, als wäre nichts gewesen
        {
            var w = new Wires(4) { Delay = 20, Jitter = 5 }; var buf = new byte[1000]; int got = 0; for (int i = 0; i < 14000; i++) { w.Cut = i > 3000 && i < 9000; if (i % 100 == 0 && i < 10000) w.A.Write(new byte[10]); w.Step(); got += w.B.Read(buf, 0, 1000); if (got == 1000) { Check(w.Now < 11500, $"sechs Sekunden Ausfall überstanden, alles da nach {w.Now / 1000.0:0.0} s"); break; } }
            if (got != 1000) Check(false, $"nach dem Ausfall fehlen {1000 - got} Byte");
        }
        // Zufällige Pakete dürfen weder stören noch abstürzen
        { var w = new Wires(6) { Delay = 5 }; var dice = new Random(2); var buf = new byte[3000]; w.A.Write(new byte[2000]); int got = 0; for (int i = 0; i < 4000; i++) { var junk = new byte[dice.Next(0, 1300)]; dice.NextBytes(junk); if (i % 2 == 0 && junk.Length > 8) Array.Clear(junk, 0, 8); if (i < 3000 && i % 3 == 0) w.B.Receive(junk, 0, junk.Length, w.Now); w.Step(); got += Math.Max(0, w.B.Read(buf, 0, buf.Length)); } Check(got >= 2000, "Unsinn auf der Leitung bringt nichts zum Absturz"); }
    }

    /// <summary>Sagt jedem, unter welcher Adresse er zu sehen ist, wie es ein STUN-Server tut. Mit shift lügt er über den Anschluss: So sieht ein Router aus, der ihn ständig wechselt.</summary>
    sealed class Mirror : IDisposable
    {
        readonly UdpClient udp; public int Asked; public string At => udp.Client.LocalEndPoint.ToString();
        public Mirror(int shift = 0, IPEndPoint at = null)
        {
            udp = new UdpClient(at ?? new IPEndPoint(IPAddress.Loopback, 0));
            new Thread(() => { try { while (true) { var from = new IPEndPoint(IPAddress.Any, 0); var q = udp.Receive(ref from); if (q.Length < 20) continue; Asked++; var a = new byte[32]; Buffer.BlockCopy(q, 0, a, 0, 20); a[0] = 1; a[1] = 1; a[3] = 12; a[21] = 0x20; a[23] = 8; a[25] = 1; int port = from.Port + shift ^ 0x2112; a[26] = (byte)(port >> 8); a[27] = (byte)port; var ip = from.Address.GetAddressBytes(); var c = new byte[] { 0x21, 0x12, 0xA4, 0x42 }; for (int i = 0; i < 4; i++) a[28 + i] = (byte)(ip[i] ^ c[i]); udp.Send(a, a.Length, from); } } catch (Exception e) when (e is SocketException || e is ObjectDisposedException) { } }) { IsBackground = true }.Start();
        }
        public void Dispose() => udp.Dispose();
    }
    /// <summary>Weite, schlechte Leitung vor einem Anschluss: verzögert, vertauscht und verliert Pakete in beide Richtungen.</summary>
    sealed class Swamp : IDisposable
    {
        readonly UdpClient front = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)); readonly Dictionary<IPEndPoint, UdpClient> backs = new Dictionary<IPEndPoint, UdpClient>(); readonly List<(long due, UdpClient by, IPEndPoint to, byte[] d)> air = new List<(long, UdpClient, IPEndPoint, byte[])>(); readonly Random dice = new Random(7); volatile bool stop; public int Lost, Passed; public IPEndPoint At => (IPEndPoint)front.Client.LocalEndPoint;
        public Swamp(int port, int delay, int jitter, double loss)
        {
            var goal = new IPEndPoint(IPAddress.Loopback, port); void Fly(UdpClient by, IPEndPoint to, byte[] d) { if (dice.NextDouble() < loss) Lost++; else { Passed++; air.Add((Environment.TickCount64 + delay + dice.Next(jitter + 1), by, to, d)); } }
            new Thread(() =>
            {
                while (!stop)
                {
                    try
                    {
                        var from = new IPEndPoint(IPAddress.Any, 0); while (front.Available > 0) { var d = front.Receive(ref from); if (!backs.TryGetValue(from, out var b)) backs[from] = b = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)); Fly(b, goal, d); }
                        foreach (var (who, b) in backs) while (b.Available > 0) Fly(front, who, b.Receive(ref from)); long now = Environment.TickCount64; foreach (var p in air) if (p.due <= now) p.by.Send(p.d, p.d.Length, p.to); air.RemoveAll(p => p.due <= now);
                    }
                    catch (SocketException) { }
                    Thread.Sleep(1);
                }
                front.Dispose(); foreach (var b in backs.Values) b.Dispose();
            }) { IsBackground = true }.Start();
        }
        public void Dispose() => stop = true;
    }
    static GameSetup Open(int guests) { var s = new GameSetup { Seed = 31, Map = MapType.Heide }; s.Slots[0].Type = SlotType.Human; for (int i = 0; i < 8; i++) { s.Slots[i].Team = (byte)i; if (i > 0) s.Slots[i].Type = i <= guests ? SlotType.Open : SlotType.Closed; } return s; }
    /// <summary>Startet die Partie und spielt sie eine Weile; alle müssen dieselbe Welt sehen.</summary>
    static bool Play(List<GameClient> cs, int ticks)
    {
        foreach (var c in cs) if (!c.IsHost) c.SetReady(true); if (!Until(() => cs.TrueForAll(c => c.IsHost || cs[0].Ready[c.Slot]), cs)) return false; cs[0].StartGame(); var sums = new Dictionary<int, uint>(); bool same = true; int compared = 0; if (!Until(() => cs.TrueForAll(c => c.State == ClientState.Running), cs)) return false;
        foreach (var c in cs) { var g = c; g.Ticked += () => { if (g.World.Tick % 40 != 0) return; uint s = g.World.Checksum(); if (sums.TryGetValue(g.World.Tick, out uint o)) { compared++; same &= o == s; } else sums[g.World.Tick] = s; }; g.Issue(new Command { Type = Cmd.Move, Ids = g.World.Units.FindAll(u => u.Owner == g.Slot).ConvertAll(u => u.Id).ToArray(), X = 30000, Y = 30000 }); }
        return Until(() => cs.TrueForAll(c => c.World.Tick >= ticks), cs, 25000, .05) && same && compared > ticks / 60 && cs.TrueForAll(c => !c.Desync);
    }
    static void InviteTests()
    {
        Console.WriteLine("Partien über das Internet: Einladung und Antwort");
        var g = new Invite { Key = 0xFEDCBA9876543210, Broker = "wss://spiel.example.org/geheim", Room = "K7QM2X4P" }; foreach (string w in new[] { "93.184.216.34:47811", "[2a02:810d:1:2::17]:47811", "192.168.178.20:47811" }) g.Ways.Add(IPEndPoint.Parse(w)); string code = g.ToString();
        bool Same(Invite a) => a != null && !a.Answer && a.Key == g.Key && a.Ways.SequenceEqual(g.Ways) && a.Broker == g.Broker && a.Room == g.Room;
        Check(Same(Invite.Find(code)) && Same(Invite.Find($"Hallo Bo,\n komm mit! Code: {code.ToLowerInvariant()} – bis gleich (GMEINSAM)")), $"Einladung kommt heil an, auch mitten im Text und in Kleinbuchstaben ({code.Length} Zeichen)");
        var back = new Invite { Answer = true, Guest = 0x81234567, Mark = Invite.MarkOf(g.Key) }; back.Ways.AddRange(g.Ways); var r = Invite.Find(back.ToString()); Check(r != null && r.Answer && r.Guest == back.Guest && r.Mark == back.Mark && r.Ways.SequenceEqual(back.Ways), $"Antwort ebenso ({back.ToString().Length} Zeichen)");
        int slipped = 0; var dice = new Random(4); for (int i = 0; i < 3000; i++) { var c = code.ToCharArray(); int at = dice.Next(3, c.Length); char put = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"[dice.Next(32)]; if (put == c[at]) continue; c[at] = put; if (Invite.Find(new string(c)) != null) slipped++; } for (int i = 0; i < 3000; i++) { var c = new char[dice.Next(20, 200)]; for (int k = 0; k < c.Length; k++) c[k] = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"[dice.Next(32)]; Invite.Find("GME" + new string(c)); Invite.Find("GMA" + new string(c)); }
        Check(slipped <= 2 && Invite.Find("") == null && Invite.Find(null) == null && Invite.Find(code.Substring(0, code.Length - 4)) == null, $"verschrieben oder abgeschnitten wird sie erkannt ({slipped} von 3000 übersehen)");
        Check(new[] { "192.168.1.5", "10.0.0.1", "100.72.1.1", "172.20.0.1", "169.254.3.3", "127.0.0.1", "fe80::1", "fd00::5", "2001::1", "2002::1" }.All(a => !Invite.Public(IPAddress.Parse(a))) && new[] { "93.184.216.34", "100.128.0.1", "172.32.0.1", "2a02:810d::1" }.All(a => Invite.Public(IPAddress.Parse(a))), "Heimnetz und Anbieternetz gelten nicht als öffentlich");
        Check(Ferry.Address("spiel.example.org", "/host").ToString() == "wss://spiel.example.org/host" && Ferry.Address("10.1.2.3:47812/x/", "/host").ToString() == "ws://10.1.2.3:47812/x/host" && Ferry.Address("https://a.de", "/gast/1").ToString() == "wss://a.de/gast/1" && Ferry.Address("", "/host") == null && Ferry.Address("ftp://a", "/host") == null, "Adressen des Vermittlers in jeder Schreibweise");

        using (var one = new Mirror()) using (var two = new Mirror())
        {
            Gate.Mirrors = new[] { one.At, two.At }; var server = new GameServer(Open(3), "Test", true, 0); var cs = new List<GameClient> { new GameClient("127.0.0.1", server.Port, "Gastgeber", server.HostToken) }; server.GoOnline(); var on = server.Online;
            Check(Until(() => cs[0].State == ClientState.Lobby && on.Reach != Grenzmark.Net.Reach.Searching && on.Code != "", cs, 12000), $"Einladung steht ({on.Reach}, zweimal gespiegelt)"); var inv = Invite.Find(on.Code); Check(inv != null && inv.Ways.Exists(w => w.Port == on.Port && IPAddress.IsLoopback(w.Address)), "sie nennt die Adresse, die von außen zu sehen ist");
            cs.Add(new GameClient(new Visit(inv, 0), "Anna")); cs.Add(new GameClient(new Visit(inv, 0), "Bo")); Check(Until(() => cs.TrueForAll(c => c.State == ClientState.Lobby && c.Setup != null && c.Setup.ActiveCount == 3), cs), "zwei Gäste treten mit derselben Einladung bei");
            var wrong = new Invite { Key = inv.Key ^ 1 }; wrong.Ways.AddRange(inv.Ways); using (var stranger = new GameClient(new Visit(wrong, 0), "Fremd")) { cs.Add(stranger); Until(() => stranger.Visit.Answer != "", cs, 9000); Check(stranger.State == ClientState.Connecting && stranger.Visit.Answer != "" && cs[0].Setup.ActiveCount == 3, "mit falschem Schlüssel öffnet niemand"); Check(on.Answer(stranger.Visit.Answer).Contains("anderen Einladung") && on.Answer("Hallo") != "" && on.Answer(on.Code).Contains("eigene"), "falsche Antworten werden erklärt"); cs.Remove(stranger); }
            using (var junk = new UdpClient()) for (int i = 0; i < 400; i++) { var d = new byte[i % 5 == 0 ? 0 : dice.Next(1, 1400)]; dice.NextBytes(d); if (d.Length > 0 && i % 3 == 0) d[0] = (byte)(0x91 + i % 5); junk.Send(d, d.Length, new IPEndPoint(IPAddress.Loopback, on.Port)); }
            Until(() => cs[0].Pings[1] >= 0 && cs[1].Pings[2] >= 0, cs, 6000); Check(cs[0].Pings[0] == 0 && cs[0].Pings[1] >= 0 && cs[0].Pings[1] < 80 && cs[1].Pings[2] >= 0 && cs[0].Pings[5] < 0 && !cs[0].Relayed[1], $"alle sehen, wie weit es zu jedem ist ({string.Join("/", cs[0].Pings.Take(3))} ms)");
            Check(Play(cs, 700), $"700 Takte gespielt, alle Welten gleich ({string.Join("/", cs.ConvertAll(c => c.World?.Tick ?? 0))})");
            cs[1].Dispose(); var rest = new List<GameClient> { cs[0], cs[2] }; int at = cs[0].World.Tick, slot = cs[1].Slot; Check(Until(() => rest.TrueForAll(c => c.World.Tick > at + 60 && c.World.Players[slot].IsAi), rest, 5000, .05), "wer geht, wird gleich durch den Computer ersetzt");
            int door = cs[1].Visit.Port; var late = new GameClient(new Visit(Invite.Find(on.Code), door), "Anna"); rest.Add(late); Check(Until(() => late.State == ClientState.Running && !late.CatchingUp && rest.TrueForAll(c => !c.World.Players[slot].IsAi), rest, 15000, .05) && late.Slot == slot, "und kommt mit derselben Einladung zurück auf seinen Platz"); Check(late.Visit.Port == door, "auf demselben Anschluss");
            server.Dispose(); rest.RemoveAt(0); Check(Until(() => rest.TrueForAll(c => c.State == ClientState.Running && c.Halted == Halt.None && !c.Seeking) && rest.Exists(c => c.Server != null), rest, 9000, .05), "geht der Gastgeber, führt gleich ein anderer die Partie weiter"); foreach (var c in cs) c.Dispose(); late.Dispose();
        }
        // Ein Gastgeber, zu dem kein Weg der Einladung führt: Erst die Antwort des Gastes bringt beide zusammen
        using (var one = new Mirror()) using (var two = new Mirror())
        {
            Gate.Mirrors = new[] { one.At, two.At }; var server = new GameServer(Open(1), "Test", true, 0); var cs = new List<GameClient> { new GameClient("127.0.0.1", server.Port, "Gastgeber", server.HostToken) }; server.GoOnline(); var on = server.Online; Until(() => on.Code != "", cs, 12000); var inv = Invite.Find(on.Code); inv.Ways.Clear();
            var guest = new GameClient(new Visit(inv, 0), "Cleo"); cs.Add(guest); Check(Until(() => guest.Visit.Asking, cs, 6000) && guest.State == ClientState.Connecting, "ohne offenen Weg bittet das Spiel um eine Antwort"); Check(on.Answer("Bitte sehr: " + guest.Visit.Answer) == "" && on.Visitors.Length == 1 && !on.Visitors[0].Here, "der Gastgeber trägt sie ein"); Check(Until(() => guest.State == ClientState.Lobby && on.Visitors[0].Here, cs, 5000), "und beide finden sich"); Check(Play(cs, 300), "die Partie läuft"); server.Dispose(); guest.Dispose(); cs[0].Dispose();
        }
        using (var one = new Mirror()) using (var two = new Mirror(7)) { Gate.Mirrors = new[] { one.At, two.At }; using (var on = new Online(0, "")) { long t = Environment.TickCount64; while (on.Reach == Grenzmark.Net.Reach.Searching && Environment.TickCount64 - t < 10000) Thread.Sleep(20); Check(on.Reach == Grenzmark.Net.Reach.Fickle, "ein Router, der den Anschluss ständig wechselt, wird erkannt"); } }
        Gate.Mirrors = Array.Empty<string>(); using (var on = new Online(0, "")) { long t = Environment.TickCount64; while (on.Reach == Grenzmark.Net.Reach.Searching && Environment.TickCount64 - t < 10000) Thread.Sleep(20); Check(on.Reach == Grenzmark.Net.Reach.Alone && on.Code != "", "ohne Internet gilt die Einladung wenigstens im eigenen Netz"); }
    }
    static void FarTests()
    {
        Console.WriteLine("Partien über weite, schlechte Leitungen");
        // Weite Wege mit Verlust: Die Partie passt ihren Vorlauf an und läuft im richtigen Tempo weiter
        foreach (var (far, loss) in new[] { (40, .03), (110, .05) })
        {
            Gate.Mirrors = Array.Empty<string>(); var server = new GameServer(Open(1), "Test", true, 0); var cs = new List<GameClient> { new GameClient("127.0.0.1", server.Port, "Gastgeber", server.HostToken) }; server.GoOnline(); var on = server.Online; Until(() => on.Code != "", cs, 12000); var inv = Invite.Find(on.Code);
            using (var swamp = new Swamp(on.Port, far / 2, 12, loss))
            {
                inv.Ways.Clear(); inv.Ways.Add(swamp.At); cs.Add(new GameClient(new Visit(inv, 0), "Fern")); Until(() => cs[1].State == ClientState.Lobby && cs[0].Pings[1] > 0, cs, 9000); Until(() => false, cs, 2500); int ms = cs[0].Pings[1]; cs[1].SetReady(true); Until(() => cs[0].Ready[1], cs); cs[0].StartGame(); Until(() => cs.TrueForAll(c => c.State == ClientState.Running), cs, 15000);
                // In echter Zeit und bei jedem Bild gemessen: Wie oft steht das Spiel beim Gast, weil eine Runde fehlt?
                var clock = System.Diagnostics.Stopwatch.StartNew(); double last = 0; long moved = 0; int tick = cs[1].World.Tick, start = tick, worst = 0; while (clock.ElapsedMilliseconds < 9000) { double now = clock.Elapsed.TotalSeconds; foreach (var c in cs) c.Update(now - last); last = now; if (cs[1].World.Tick != tick) { tick = cs[1].World.Tick; moved = clock.ElapsedMilliseconds; } else if (clock.ElapsedMilliseconds > 1500) worst = Math.Max(worst, (int)(clock.ElapsedMilliseconds - moved)); Thread.Sleep(4); }
                Check(ms > far - 15 && ms < far + 60 && tick - start > 165 && worst < 700 && !cs[1].Desync, $"{ms} ms entfernt, {100.0 * swamp.Lost / (swamp.Lost + swamp.Passed):0.0} % verloren: {tick - start} von 180 Takten in neun Sekunden, längster Halt {worst} ms, Vorlauf {server.Delay} Runden");
            }
            server.Dispose(); foreach (var c in cs) c.Dispose();
        }
    }
    static void BrokerTests()
    {
        Console.WriteLine("Partien über einen Vermittler");
        Gate.Mirrors = Array.Empty<string>();
        using (var broker = new Broker(0, "geheim"))
        {
            string where = $"127.0.0.1:{broker.Port}/geheim"; var server = new GameServer(Open(2), "Test", true, 0); var cs = new List<GameClient> { new GameClient("127.0.0.1", server.Port, "Gastgeber", server.HostToken) }; server.GoOnline(where); var on = server.Online;
            Check(Until(() => on.Reach == Grenzmark.Net.Reach.Broker && on.Code != "", cs, 12000) && broker.Rooms == 1, "Raum gemietet"); var inv = Invite.Find(on.Code); Check(inv.Broker == where && inv.Room.Length == 8, "die Einladung nennt den Vermittler und den Raum");
            inv.Ways.Clear(); var far = new Invite { Key = inv.Key ^ 9, Broker = inv.Broker, Room = inv.Room }; far.Ways.Add(IPEndPoint.Parse("127.0.0.1:9"));
            var near = new GameClient(new Visit(inv, 0), "Dora"); cs.Add(near); Check(Until(() => near.State == ClientState.Lobby, cs, 8000) && on.Visitors.Length == 1 && on.Visitors[0].Here, "er bringt beide zusammen, danach läuft es direkt");
            // Dessen Schlüssel passt nicht zum Anschluss des Gastgebers: Direkt geht es nie, also trägt der Vermittler die Partie
            var other = new GameClient(new Visit(far, 0), "Emil"); cs.Add(other); Check(Until(() => other.State == ClientState.Lobby, cs, 15000), "wo es direkt nicht geht, trägt er die ganze Partie"); Until(() => cs[0].Relayed[other.Slot] && near.Relayed[other.Slot] && cs[0].Pings[other.Slot] >= 0, cs, 6000); Check(cs[0].Relayed[other.Slot] && !cs[0].Relayed[near.Slot] && near.Relayed[other.Slot], $"das ist für alle zu sehen ({cs[0].Pings[other.Slot]} ms)");
            Check(Play(cs, 700) && broker.Carried > 2000, $"700 Takte gespielt, alle Welten gleich, {broker.Carried / 1000} kB durchgereicht"); other.Dispose(); int at = cs[0].World.Tick; var rest = new List<GameClient> { cs[0], near }; Check(Until(() => rest.TrueForAll(c => c.World.Tick > at + 60 && c.World.Players[other.Slot].IsAi), rest, 6000, .05), "auch hier fällt gleich auf, wer geht");
            server.Dispose(); rest.RemoveAt(0); Check(Until(() => near.Server != null && near.Halted == Halt.None && near.Server.Online?.Reach == Grenzmark.Net.Reach.Broker, rest, 9000, .05) && broker.Rooms == 1, "geht der Gastgeber, übernimmt der nächste auch den Raum"); foreach (var c in cs) c.Dispose(); Check(Until(() => broker.Rooms == 0, new List<GameClient>(), 4000), "am Ende ist er wieder frei");
            using (var web = new System.Net.Http.HttpClient(new System.Net.Http.SocketsHttpHandler { UseProxy = false })) { Check(web.GetStringAsync($"http://127.0.0.1:{broker.Port}/geheim").Result.Contains("0 Partien") && (int)web.GetAsync($"http://127.0.0.1:{broker.Port}/host").Result.StatusCode == 404, "im Browser zeigt er seinen Zustand, ohne den geheimen Teil der Adresse nichts"); }
            using (var room = new Room($"127.0.0.1:{broker.Port}")) { long t = Environment.TickCount64; while (room.Trouble == "" && Environment.TickCount64 - t < 5000) Thread.Sleep(20); Check(!room.Here && room.Trouble != "", "ein Vermittler, der nicht antwortet, wird gemeldet"); }
        }
        // Der Vermittler fällt aus und kommt wieder: Der Gastgeber holt sich einen Raum zurück
        { int port; var b = new Broker(0); port = b.Port; using (var room = new Room($"127.0.0.1:{port}")) { bool Wait(Func<bool> f, int ms) { long t = Environment.TickCount64; while (!f()) { if (Environment.TickCount64 - t > ms) return false; Thread.Sleep(10); } return true; } bool first = Wait(() => room.Here, 4000); b.Dispose(); bool gone = Wait(() => !room.Here, 4000); b = new Broker(port); Check(first && gone && Wait(() => room.Here && room.Code != "", 9000), "nach einem Ausfall des Vermittlers mietet der Gastgeber von selbst neu"); } b.Dispose(); }
    }
}
