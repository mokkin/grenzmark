using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;

namespace Grenzmark.Net
{
    enum Msg : byte
    {
        // Client → Server
        Hello = 1, Configure, SetSlot, Ready, StartGame, Turn, Chat, Ping, CaughtUp, SlotDead,
        // Server → Client
        Welcome = 40, Lobby, Reject, Start, Bundle, ChatLine, Desync, Waiting, History, Activate, PlayerName
    }

    public static class Protocol
    {
        public const int Version = 13;
        /// <summary>Älteste Fassung, deren Spielstände sich noch laden lassen (0.9). Sie laufen nach den Regeln von damals weiter: Zu jeder Nummer gehört genau ein Stand der Regeln, siehe GameSetup.Rules.</summary>
        public const int Oldest = 8;
        /// <summary>Regelstand zu der Nummer am Anfang eines Spielstands.</summary>
        internal static int RulesOf(int version) => version >= Oldest && version <= Version ? version - Oldest + 1 : throw new InvalidDataException("Er stammt aus einer anderen Fassung des Spiels.");
        public const int Magic = 0x475A4D4B;
        public const int DefaultPort = 47811;
        public const int DiscoveryPort = 47810;
        public const int TicksPerTurn = 2;
        public const int MaxFrame = 1 << 18;
        public const int TimeoutMs = 20000;

        public static string Clean(string s, int max)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in s ?? "") if (!char.IsControl(c) && c != '<' && c != '>' && sb.Length < max) sb.Append(c);
            return sb.ToString().Trim();
        }
    }

    /// <summary>TCP-Verbindung mit längenpräfigierten Nachrichten (4 Byte Länge, 1 Byte Typ, Nutzdaten).</summary>
    sealed class Link : IDisposable
    {
        readonly TcpClient tcp;
        readonly NetworkStream stream;
        byte[] buf = new byte[8192];
        int have;
        public bool Closed { get; private set; }
        public long LastReceive = Environment.TickCount;
        public string Remote { get; }

        public Link(TcpClient c)
        {
            tcp = c; tcp.NoDelay = true; tcp.SendTimeout = 3000;
            stream = c.GetStream();
            Remote = c.Client.RemoteEndPoint?.ToString() ?? "?";
        }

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
            try { stream.Write(d, 0, d.Length); }
            catch (Exception e) when (e is IOException || e is SocketException || e is ObjectDisposedException) { Dispose(); }
        }

        /// <summary>Liest ohne zu blockieren und übergibt jede vollständige Nachricht.</summary>
        public void Poll(Action<Msg, BinaryReader> handle)
        {
            if (Closed) return;
            bool ended = false;
            try
            {
                while (tcp.Client.Poll(0, SelectMode.SelectRead))
                {
                    if (have == buf.Length) Array.Resize(ref buf, buf.Length * 2);
                    int n = stream.Read(buf, have, buf.Length - have);
                    if (n <= 0) { ended = true; break; }
                    have += n; LastReceive = Environment.TickCount;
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
        public bool TimedOut => unchecked((int)(Environment.TickCount - LastReceive)) > Protocol.TimeoutMs;
        public void Dispose() { Closed = true; try { tcp.Close(); } catch (SocketException) { } }
    }
}
