using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Grenzmark.Net
{
    /// <summary>Weg über UDP: eine <see cref="Strand"/>, die sich einen Anschluss mit anderen teilt. Zieht die Gegenseite um, etwa vom WLAN ins Kabel, zieht der Weg mit.</summary>
    sealed class UdpPipe : Pipe
    {
        internal readonly uint Guest; internal IPEndPoint Way; internal readonly Strand Strand; internal volatile bool Leaving, Gone; internal long LeftAt;
        internal UdpPipe(uint guest, IPEndPoint way, Action<UdpPipe, byte[], int> send) { Guest = guest; Way = way; Strand = new Strand(Gate.Head, (d, n) => send(this, d, n)); }
        public override string Remote => Way.ToString(); public override IPEndPoint At => Way; public override bool Udp => true; public override bool Ready => Strand.Backlog < 1 << 20;
        public override int Read(byte[] into, int at, int most) { int n = Strand.Read(into, at, most); return n == 0 && Gone ? -1 : n; }
        public override int Rtt => Strand.Rtt;
        public override void Write(byte[] data) { if (Gone || Strand.Backlog > 32 << 20) throw new IOException("Die Gegenseite ist fort."); Strand.Write(data); }
        public override void Dispose() { Strand.End(); Leaving = true; }
    }

    /// <summary>
    /// Der UDP-Anschluss eines Rechners für Partien über das Internet. Er erfragt bei STUN-Servern, unter welcher Adresse ihn die Welt sieht, und klopft an:
    /// Schickt jede Seite der anderen ein Paket, halten beide Router die Antwort für erwünscht und lassen sie durch. Der Gast nimmt den ersten Weg, auf dem ihn jemand hört.
    /// Alles trägt den Schlüssel der Einladung; was ihn nicht hat, bleibt unbeantwortet. Fällt der Gastgeber aus, wird einer der Gäste zum Gastgeber, am selben Anschluss und mit demselben Schlüssel. Läuft in einem eigenen Thread.
    /// </summary>
    sealed class Gate : IDisposable
    {
        internal const int Head = 13; const byte Knock = 0x91, Hail = 0x92, Welcome = 0x93, Data = 0x94, Over = 0x95;
        const uint Cookie = 0x2112A442;
        /// <summary>Wer uns sagt, wie wir von außen aussehen. Die Umgebungsvariable GRENZMARK_STUN ersetzt die Liste, getrennt durch Kommas.</summary>
        internal static string[] Mirrors = (Environment.GetEnvironmentVariable("GRENZMARK_STUN") ?? "stun.cloudflare.com:3478,stun.l.google.com:19302,stun.sipgate.net:3478,stun.nextcloud.com:443").Split(',', StringSplitOptions.RemoveEmptyEntries);
        sealed class Mirror { public Task<IPAddress[]> Name; public int Port, Tries; public IPEndPoint At, Seen; public long Asked = -100000; public readonly byte[] Id = Guid.NewGuid().ToByteArray().AsSpan(0, 12).ToArray(); }
        /// <summary>Jemand sucht einen Gastgeber: wo er anklopft und wer ihn dort hört. Me ist die Kennung, unter der er sich meldet.</summary>
        internal sealed class Errand { public readonly uint Me = (uint)Invite.Dice() | 1; public readonly List<IPEndPoint> Goals = new List<IPEndPoint>(); public long Last = -100000; public readonly long Since = Environment.TickCount64; public readonly TaskCompletionSource<Pipe> Found = new TaskCompletionSource<Pipe>(TaskCreationOptions.RunContinuationsAsynchronously); public Task<Pipe> Met => Found.Task; }
        /// <summary>Ein Gast, dessen Wege bekannt sind: Wir klopfen bei ihm an, damit unser Router seine Pakete einlässt. Guest 0 = wer immer dort sitzt.</summary>
        internal sealed class Call { public uint Guest; public List<IPEndPoint> Ways; public long Since, Last = -100000; public UdpPipe Pipe; }

        volatile bool host; readonly ulong key; readonly byte[] sign = new byte[Head]; readonly Socket four, six; readonly Thread thread; readonly object gate = new object(); volatile bool closing;
        readonly List<Mirror> mirrors = new List<Mirror>(); readonly Dictionary<uint, UdpPipe> pipes = new Dictionary<uint, UdpPipe>(); readonly Dictionary<uint, long> past = new Dictionary<uint, long>();
        readonly Queue<UdpPipe> arrivals = new Queue<UdpPipe>(); readonly List<Call> calls = new List<Call>(); readonly List<Errand> errands = new List<Errand>(); readonly long begun = Environment.TickCount64;
        public int Port { get; } public ulong Key => key;

        /// <param name="host">Wartet auf Gäste. Sonst antwortet er niemandem, bis <see cref="Host"/> ihn dazu macht.</param>
        /// <param name="port">Möglichst dieser Anschluss, sonst irgendeiner.</param>
        public Gate(ulong key, int port, bool host)
        {
            this.key = key; this.host = host; BitConverter.TryWriteBytes(new Span<byte>(sign, 1, 8), key);
            four = Open(AddressFamily.InterNetwork, port) ?? Open(AddressFamily.InterNetwork, 0) ?? throw new SocketException((int)SocketError.AddressAlreadyInUse); Port = ((IPEndPoint)four.LocalEndPoint).Port; six = Open(AddressFamily.InterNetworkV6, Port);
            foreach (string s in Mirrors) { int i = s.LastIndexOf(':'); if (i < 1 || !int.TryParse(s.AsSpan(i + 1), out int p)) continue; string name = s.Substring(0, i).Trim(); mirrors.Add(new Mirror { Port = p, Name = Task.Run(() => Dns.GetHostAddresses(name)) }); }
            thread = new Thread(Run) { IsBackground = true, Name = "Grenzmark-Internet" }; thread.Start();
        }
        static Socket Open(AddressFamily f, int port)
        {
            Socket s = null;
            try
            {
                s = new Socket(f, SocketType.Dgram, ProtocolType.Udp) { ReceiveBufferSize = 1 << 19, SendBufferSize = 1 << 19 }; if (f == AddressFamily.InterNetworkV6) s.DualMode = false; s.Bind(new IPEndPoint(f == AddressFamily.InterNetwork ? IPAddress.Any : IPAddress.IPv6Any, port)); s.Blocking = false;
                // Windows meldet sonst „nicht erreichbar“ beim nächsten Empfang, auch wenn nur einer der Wege ins Leere ging
                if (OperatingSystem.IsWindows()) try { s.IOControl(-1744830452, new byte[4], null); } catch (Exception e) when (e is SocketException || e is NotSupportedException) { }
                return s;
            }
            catch (Exception e) when (e is SocketException || e is NotSupportedException) { s?.Dispose(); return null; }
        }

        /// <summary>Klopft auf allen diesen Wegen an, bis ein Gastgeber hört. Mehrere Suchen laufen nebeneinander.</summary>
        public Errand Seek(IEnumerable<IPEndPoint> ways) { var e = new Errand(); e.Goals.AddRange(ways); lock (gate) { if (closing) e.Found.TrySetException(new IOException("Abgebrochen.")); else errands.Add(e); } return e; }
        /// <summary>Gibt eine Suche auf. Ein Weg, der schon gefunden ist, bleibt.</summary>
        public void Drop(Errand e) { lock (gate) errands.Remove(e); e.Found.TrySetException(new IOException("Abgebrochen.")); }
        /// <summary>Ab jetzt führt dieser Rechner die Partie: Er lässt Gäste ein und klopft bei allen an, die zu ihm finden sollen.</summary>
        public void Host(IEnumerable<IPEndPoint> ways) { lock (gate) { host = true; var c = new Call { Ways = new List<IPEndPoint>(ways), Since = Environment.TickCount64 }; if (calls.Count > 40) calls.RemoveAt(0); if (c.Ways.Count > 0) calls.Add(c); } }

        // ------------------------------------------------------------ Von außen
        /// <summary>Adressen, unter denen uns die STUN-Server sehen; ohne Doppelte.</summary>
        public List<IPEndPoint> Seen { get { lock (gate) { var l = new List<IPEndPoint>(); foreach (var m in mirrors) if (m.Seen != null && !l.Contains(m.Seen)) l.Add(m.Seen); return l; } } }
        /// <summary>Der Router gibt jeder Gegenstelle einen anderen Anschluss: Niemand kann vorher wissen, wo er anklopfen soll.</summary>
        public bool Fickle => Seen.Count > 1;
        /// <summary>Genug gehört, um Einladung oder Antwort zu schreiben: zwei Spiegel stimmen überein, oder mehr ist nicht zu erwarten.</summary>
        public bool Placed { get { lock (gate) { int n = 0; foreach (var m in mirrors) if (m.Seen != null) n++; long t = Environment.TickCount64 - begun; return n >= Math.Min(2, mirrors.Count) || n == 1 && t > 1500 || t > 4000; } } }
        /// <summary>Alle Wege, auf denen man uns erreichen könnte, die aussichtsreichsten zuerst.</summary>
        public List<IPEndPoint> Ways(IPEndPoint opened = null)
        {
            var l = new List<IPEndPoint>(); void Add(IPEndPoint e) { if (e != null && !l.Contains(e)) l.Add(e); } Add(opened); var seen = Seen; if (seen.Count > 0) Add(seen[0]); if (Fickle) foreach (var e in seen) Add(e);
            if (six != null) { var a = Invite.Six(); if (a != null) Add(new IPEndPoint(a, ((IPEndPoint)six.LocalEndPoint).Port)); }
            foreach (var a in Invite.Homes()) Add(new IPEndPoint(a, Port)); if (l.Count > 7) l.RemoveRange(7, l.Count - 7); return l;
        }
        public bool Accept(out UdpPipe p) { lock (gate) return arrivals.TryDequeue(out p); }
        /// <summary>Die Antwort eines Gastes: ab jetzt klopft der Gastgeber zurück.</summary>
        public Call Expect(Invite answer)
        {
            lock (gate) { var c = calls.Find(q => q.Guest == answer.Guest); if (c == null) { if (calls.Count > 40) calls.RemoveAt(0); calls.Add(c = new Call { Guest = answer.Guest }); } c.Ways = new List<IPEndPoint>(answer.Ways); c.Since = Environment.TickCount64; c.Last = -100000; if (pipes.TryGetValue(c.Guest, out var p)) c.Pipe = p; return c; }
        }

        // ------------------------------------------------------------ Thread
        void Run()
        {
            var buf = new byte[2048]; var read = new List<Socket>(); long end = long.MaxValue;
            while (true)
            {
                long now = Environment.TickCount64; if (closing && end == long.MaxValue) { end = now + 700; lock (gate) { foreach (var p in pipes.Values) p.Dispose(); foreach (var e in errands) e.Found.TrySetException(new IOException("Abgebrochen.")); errands.Clear(); } }
                read.Clear(); read.Add(four); if (six != null) read.Add(six);
                try { Socket.Select(read, null, null, 2000); } catch (SocketException) { Thread.Sleep(2); }
                lock (gate)
                {
                    foreach (var s in read)
                        for (int i = 0; i < 200; i++)
                        {
                            EndPoint from = new IPEndPoint(s == four ? IPAddress.Any : IPAddress.IPv6Any, 0); int n;
                            try { if (i > 0 && s.Available == 0) break; n = s.ReceiveFrom(buf, ref from); } catch (SocketException e) { if (e.SocketErrorCode == SocketError.WouldBlock) break; continue; }
                            Handle(buf, n, (IPEndPoint)from, Environment.TickCount64);
                        }
                    now = Environment.TickCount64; if (!closing) { Look(now); if (host) Hailing(now); Knocking(now); }
                    List<UdpPipe> done = null; foreach (var p in pipes.Values) { p.Strand.Step(now); if (p.Leaving) { if (p.LeftAt == 0) p.LeftAt = now; if (p.Strand.Settled || p.Gone || now - p.LeftAt > 3000) (done ??= new List<UdpPipe>()).Add(p); } }
                    if (done != null) foreach (var p in done) { pipes.Remove(p.Guest); past[p.Guest] = now; for (int i = 0; i < 2; i++) Say(Over, p.Guest, p.Way); }
                    if (past.Count > 400) { var old = new List<uint>(); foreach (var (g, t) in past) if (now - t > 60000) old.Add(g); foreach (uint g in old) past.Remove(g); }
                    if (closing && (pipes.Count == 0 || now > end)) break;
                }
            }
            four.Dispose(); six?.Dispose();
        }

        void Handle(byte[] d, int n, IPEndPoint from, long now)
        {
            if (n >= 20 && d[0] < 4) { Reflected(d, n); return; }
            if (n < Head || !d.AsSpan(1, 8).SequenceEqual(sign.AsSpan(1, 8))) return; uint guest = BitConverter.ToUInt32(d, 9); pipes.TryGetValue(guest, out var p);
            switch (d[0])
            {
                case Knock: if (host && !closing) Say(past.ContainsKey(guest) ? Over : Welcome, guest, from); break;
                case Hail:
                    // Hier hat der Gastgeber angeklopft: Dieser Weg führt also zu ihm, auch wenn er nicht in der Einladung stand
                    foreach (var q in errands) if ((guest == 0 || q.Me == guest) && !q.Met.IsCompleted) { if (!q.Goals.Contains(from) && q.Goals.Count < 16) q.Goals.Add(from); Say(Knock, q.Me, from); } break;
                case Welcome:
                    if (p != null || !(errands.Find(q => q.Me == guest) is Errand e) || e.Met.IsCompleted) break; pipes[guest] = p = new UdpPipe(guest, from, Ship); if (!e.Found.TrySetResult(p)) p.Dispose(); break;
                case Data:
                    if (p == null)
                    {
                        if (!host || closing || pipes.Count >= 24 || past.ContainsKey(guest)) { Say(Over, guest, from); break; }
                        pipes[guest] = p = new UdpPipe(guest, from, Ship); arrivals.Enqueue(p); var c = calls.Find(q => q.Guest == guest); if (c != null) c.Pipe = p;
                    }
                    if (!p.Way.Equals(from)) p.Way = from; p.Strand.Receive(d, Head, n - Head, now); break;
                case Over: if (p != null) p.Gone = true; else errands.Find(q => q.Me == guest)?.Found.TrySetException(new IOException("Der Gastgeber hat aufgelegt.")); break;
            }
        }
        void Say(byte what, uint guest, IPEndPoint to) { var d = new byte[Head]; Buffer.BlockCopy(sign, 0, d, 0, Head); d[0] = what; BitConverter.TryWriteBytes(new Span<byte>(d, 9, 4), guest); Throw(d, Head, to); }
        void Ship(UdpPipe p, byte[] d, int n) { Buffer.BlockCopy(sign, 0, d, 0, Head); d[0] = Data; BitConverter.TryWriteBytes(new Span<byte>(d, 9, 4), p.Guest); Throw(d, n, p.Way); }
        void Throw(byte[] d, int n, IPEndPoint to)
        {
            var s = to.AddressFamily == AddressFamily.InterNetwork ? four : six; if (s == null) return;
            // Nicht jeder Weg führt irgendwohin; ein volles Netz holt die Wiederholung nach
            try { s.SendTo(d, 0, n, SocketFlags.None, to); } catch (SocketException) { }
        }

        void Hailing(long now)
        {
            foreach (var c in calls)
            {
                // Erst eifrig, später nur noch so oft, dass der Weg für eine Rückkehr offen bleibt
                long age = now - c.Since; bool here = c.Pipe != null && pipes.ContainsKey(c.Guest); if (here || now - c.Last < (age < 20000 ? 200 : age < 120000 ? 1000 : 15000)) continue; c.Last = now; foreach (var w in c.Ways) Say(Hail, c.Guest, w);
            }
        }
        void Knocking(long now)
        {
            foreach (var e in errands) if (!e.Met.IsCompleted && now - e.Last >= (now - e.Since < 20000 ? 200 : 500)) { e.Last = now; foreach (var w in e.Goals) Say(Knock, e.Me, w); }
        }

        // ------------------------------------------------------------ STUN (RFC 5389)
        void Look(long now)
        {
            foreach (var m in mirrors)
            {
                if (m.At == null) { if (m.Name.Status != TaskStatus.RanToCompletion) { if (m.Name.IsFaulted) { var _ = m.Name.Exception; } continue; } var a = Array.Find(m.Name.Result, q => q.AddressFamily == AddressFamily.InterNetwork); if (a == null) continue; m.At = new IPEndPoint(a, m.Port); }
                // Alle 20 Sekunden erneut: Das hält den Anschluss im Router offen und bemerkt eine neue Adresse
                if (now - m.Asked < (m.Seen == null && m.Tries < 8 ? 400 : 20000)) continue; m.Asked = now; m.Tries++; var d = new byte[20]; d[1] = 1; d[4] = 0x21; d[5] = 0x12; d[6] = 0xA4; d[7] = 0x42; Buffer.BlockCopy(m.Id, 0, d, 8, 12); Throw(d, 20, m.At);
            }
        }
        void Reflected(byte[] d, int n)
        {
            if (d[0] != 1 || d[1] != 1) return; var m = mirrors.Find(q => d.AsSpan(8, 12).SequenceEqual(q.Id)); if (m == null) return; IPEndPoint plain = null, mixed = null;
            for (int at = 20; at + 4 <= n;)
            {
                int type = d[at] << 8 | d[at + 1], len = d[at + 2] << 8 | d[at + 3]; at += 4; if (at + len > n) break;
                if ((type == 1 || type == 0x20) && len >= 8 && d[at + 1] == 1) { int port = d[at + 2] << 8 | d[at + 3]; var a = d.AsSpan(at + 4, 4).ToArray(); if (type == 0x20) { port ^= (int)(Cookie >> 16); for (int i = 0; i < 4; i++) a[i] ^= (byte)(Cookie >> 24 - 8 * i); mixed = new IPEndPoint(new IPAddress(a), port); } else plain = new IPEndPoint(new IPAddress(a), port); }
                at += len + 3 & ~3;
            }
            m.Seen = mixed ?? plain ?? m.Seen; m.Tries = 0;
        }

        /// <summary>Verabschiedet sich von allen und schließt den Anschluss. Was schon geschrieben ist, geht noch hinaus.</summary>
        public void Dispose() { closing = true; if (Thread.CurrentThread != thread) thread.Join(800); }
    }
}
