using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;

namespace Grenzmark.Net
{
    enum Msg : byte
    {
        // Client → Server
        Hello = 1, Configure, SetSlot, Ready, StartGame, Turn, Chat, Ping, CaughtUp, SlotDead,
        /// <summary>Ab welcher Runde der Verlauf noch fehlt; Runden, die ein neuer Gastgeber nicht mehr bekommen hat.</summary>
        Follow, Lend,
        /// <summary>Anhalten oder fortsetzen; zusehen statt mitspielen oder umgekehrt; den Platz wechseln, solange sich alle sammeln; Abschied; die Partie ist entschieden.</summary>
        Halt, Watch, Sit, Bye, Decided,
        /// <summary>Wege zu diesem Rechner, falls er die Partie weiterführen muss.</summary>
        Doors,
        // Server → Client
        Welcome = 40, Lobby, Reject, Start, Bundle, ChatLine, Desync, Waiting, History, Activate, PlayerName, Pings,
        /// <summary>Die Partie steht oder geht gleich weiter; wer da ist; wer sie in welcher Reihenfolge übernähme; anderer Vorlauf; der Gastgeber geht; wer hier Gastgeber ist, für einen, der nur fragt.</summary>
        Halted, Seats, Heirs, Pace, Farewell, Claim
    }
    /// <summary>Was einer möchte, der sich meldet: mitspielen, zusehen oder nur wissen, wer hier die Partie führt.</summary>
    enum Wish : byte { Play, Watch, Ask }
    /// <summary>Wie eine Absage gemeint ist: endgültig; hier läuft eine andere Partie; gleich noch einmal versuchen.</summary>
    enum No : byte { Never, Other, Later }
    /// <summary>Warum eine Netzpartie steht: Jemand hat angehalten; die Verbindung zu jemandem ist abgerissen; ein Spielstand wartet auf seine Leute; ein neuer Gastgeber wartet auf die anderen.</summary>
    public enum Halt : byte { None, Asked, Lost, Gather, Heir }
    /// <summary>Ob eine Partie Zuschauer einlässt: niemanden, mit zwei Minuten Rückstand, sofort.</summary>
    public enum Eyes : byte { None, Later, Live }
    /// <summary>Wie es um einen Platz steht: Kein Mensch führt ihn; sein Mensch fehlt; er holt die Partie noch nach; er ist da.</summary>
    public enum Seat : byte { Nobody, Away, Loading, Here }

    public static class Protocol
    {
        public const int Version = 15;
        /// <summary>Älteste Fassung, deren Spielstände sich noch laden lassen (0.9). Sie laufen nach den Regeln von damals weiter: Zu jeder Nummer gehört genau ein Stand der Regeln, siehe GameSetup.Rules.</summary>
        public const int Oldest = 8;
        /// <summary>Regelstand zu der Nummer am Anfang eines Spielstands.</summary>
        internal static int RulesOf(int version) => version >= Oldest && version <= Version ? version - Oldest + 1 : throw new InvalidDataException("Er stammt aus einer anderen Fassung des Spiels.");
        public const int Magic = 0x475A4D4B;
        public const int DefaultPort = 47811;
        /// <summary>Anschlüsse, an denen eine Partie zu finden ist: der übliche, sonst einer der nächsten, notfalls irgendeiner.</summary>
        public static readonly int[] Doors = { DefaultPort, 47813, 47814, 47815, 47816, 0 };
        public const int DiscoveryPort = 47810;
        public const int TicksPerTurn = 2;
        public const int MaxFrame = 1 << 18;
        /// <summary>So lange darf eine Gegenstelle schweigen. In der laufenden Partie weniger: Wer zu Unrecht für verloren galt, ist im Nu zurück.</summary>
        public const int TimeoutMs = 20000, BriskMs = 10000;

        public static string Clean(string s, int max)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in s ?? "") if (!char.IsControl(c) && c != '<' && c != '>' && sb.Length < max) sb.Append(c);
            return sb.ToString().Trim();
        }
    }

    /// <summary>
    /// Ein Weg zur Gegenstelle: ein Strom von Bytes, der vollständig und in der richtigen Reihenfolge ankommt oder endet. Lesen und Schreiben warten nie.
    /// Drei gibt es: TCP im lokalen Netz und zu einer Adresse, UDP mit einer Einladung (<see cref="Gate"/>) und über einen Vermittler (<see cref="Ferry"/>).
    /// </summary>
    abstract class Pipe : IDisposable
    {
        public abstract string Remote { get; }
        /// <summary>Laufzeit hin und zurück in Millisekunden, wenn der Weg sie selbst misst; sonst −1.</summary>
        public virtual int Rtt => -1;
        /// <summary>Alles läuft über einen Dritten.</summary>
        public virtual bool Relayed => false;
        /// <summary>Wo die Gegenstelle gerade zu erreichen ist; null über einen Vermittler. Udp: Der Weg gehört zu einer Einladung.</summary>
        public virtual IPEndPoint At => null; public virtual bool Udp => false;
        /// <summary>Es ist noch Platz für mehr. Wer langsam liest, soll niemanden aufhalten.</summary>
        public virtual bool Ready => true;
        /// <summary>Liest, was schon da ist: Zahl der Bytes, 0 = gerade nichts, −1 = zu Ende.</summary>
        public abstract int Read(byte[] into, int at, int most);
        public abstract void Write(byte[] data);
        public abstract void Dispose();
    }

    sealed class TcpPipe : Pipe
    {
        readonly TcpClient tcp; readonly NetworkStream stream;
        public override string Remote { get; } public override IPEndPoint At { get; }
        public TcpPipe(TcpClient c) { tcp = c; tcp.NoDelay = true; tcp.SendTimeout = 3000; tcp.SendBufferSize = 1 << 18; stream = c.GetStream(); At = c.Client.RemoteEndPoint as IPEndPoint; Remote = At?.ToString() ?? "?"; }
        public override bool Ready { get { try { return tcp.Client.Poll(0, SelectMode.SelectWrite); } catch (Exception e) when (e is SocketException || e is ObjectDisposedException) { return true; } } }
        public override int Read(byte[] into, int at, int most) { if (!tcp.Client.Poll(0, SelectMode.SelectRead)) return 0; int n = stream.Read(into, at, most); return n <= 0 ? -1 : n; }
        public override void Write(byte[] data) => stream.Write(data, 0, data.Length);
        /// <summary>Schließt erst die eigene Seite und hört der anderen noch zu, bis auch sie schließt. Ein hartes Ende risse mit, was noch unterwegs ist: den Abschied, die letzten Runden.</summary>
        public override void Dispose()
        {
            try { tcp.Client.Shutdown(SocketShutdown.Send); } catch (Exception e) when (e is SocketException || e is ObjectDisposedException) { }
            Online.Later(() => { try { var b = new byte[4096]; long end = Environment.TickCount64 + 700; while (Environment.TickCount64 < end) if (tcp.Client.Poll(20000, SelectMode.SelectRead) && stream.Read(b, 0, b.Length) <= 0) break; } catch (Exception e) when (e is IOException || e is SocketException || e is ObjectDisposedException) { } finally { tcp.Close(); } });
        }
    }

    /// <summary>Längenpräfigierte Nachrichten (4 Byte Länge, 1 Byte Typ, Nutzdaten) auf einem beliebigen Weg.</summary>
    sealed class Link : IDisposable
    {
        readonly Pipe pipe;
        byte[] buf = new byte[8192];
        int have;
        public bool Closed { get; private set; }
        public long LastReceive = Environment.TickCount64; public int Patience = Protocol.TimeoutMs;
        public string Remote => pipe.Remote; public int Rtt => pipe.Rtt; public bool Relayed => pipe.Relayed; public IPEndPoint At => pipe.At; public bool Udp => pipe.Udp; public bool Ready => pipe.Ready;
        /// <summary>Seit so vielen Millisekunden kam nichts mehr.</summary>
        public long Silence => Environment.TickCount64 - LastReceive;

        public Link(Pipe p) { pipe = p; }

        public void Send(Msg type, Action<BinaryWriter> body = null)
        {
            using (var ms = new MemoryStream())
            {
                var w = new BinaryWriter(ms);
                w.Write(0); w.Write((byte)type); body?.Invoke(w); w.Flush();
                int len = (int)ms.Length - 4;
                ms.Position = 0; w.Write(len); w.Flush();
                SendRaw(ms.ToArray());
            }
        }
        void SendRaw(byte[] d)
        {
            if (Closed) return;
            try { pipe.Write(d); }
            catch (Exception e) when (e is IOException || e is SocketException || e is ObjectDisposedException) { Dispose(); }
        }

        /// <summary>Liest ohne zu blockieren und übergibt jede vollständige Nachricht.</summary>
        public void Poll(Action<Msg, BinaryReader> handle)
        {
            if (Closed) return;
            bool ended = false;
            try
            {
                while (true)
                {
                    if (have == buf.Length) Array.Resize(ref buf, buf.Length * 2);
                    int n = pipe.Read(buf, have, buf.Length - have); if (n == 0) break;
                    if (n < 0) { ended = true; break; }
                    have += n; LastReceive = Environment.TickCount64;
                    if (have > Protocol.MaxFrame * 2) break;
                }
                int pos = 0;
                while (!Closed && have - pos >= 5)
                {
                    int len = BitConverter.ToInt32(buf, pos);
                    if (len < 1 || len > Protocol.MaxFrame) { Dispose(); return; }
                    if (have - pos - 4 < len) break;
                    using (var r = new BinaryReader(new MemoryStream(buf, pos + 5, len - 1, false))) handle((Msg)buf[pos + 4], r);
                    pos += 4 + len;
                }
                if (pos > 0) { Buffer.BlockCopy(buf, pos, buf, 0, have - pos); have -= pos; }
                if (ended) Dispose();
            }
            // Fehlerhafte Daten einer Gegenstelle beenden nur deren Verbindung
            catch (Exception e) when (e is IOException || e is InvalidDataException || e is SocketException || e is ObjectDisposedException || e is ArgumentException || e is FormatException) { Dispose(); }
        }
        public bool TimedOut => Silence > Patience;
        public void Dispose() { if (Closed) return; Closed = true; pipe.Dispose(); }
    }
}
