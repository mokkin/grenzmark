using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Grenzmark.Net
{
    /// <summary>
    /// Was zwei Rechner voneinander wissen müssen, um sich über das Internet zu finden, als ein Wort zum Weiterschicken.
    /// Die Einladung (GME…) nennt die Wege zum Gastgeber und einen Schlüssel, ohne den er niemanden einlässt; die Antwort (GMA…) nennt die Wege zum Gast.
    /// </summary>
    public sealed class Invite
    {
        const string Letters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"; const int MostWays = 8;
        /// <summary>true: Antwort eines Gastes, false: Einladung.</summary>
        public bool Answer; public ulong Key; public uint Guest; public ushort Mark;
        public readonly List<IPEndPoint> Ways = new List<IPEndPoint>();
        /// <summary>Raum bei einem Vermittler; leer, wenn es keinen gibt.</summary>
        public string Broker = "", Room = "";

        /// <summary>64 zufällige Bits. Ein Guid braucht dafür keine Verschlüsselungsbibliothek auf dem Rechner.</summary>
        public static ulong Dice() { var b = Guid.NewGuid().ToByteArray(); b[7] = b[9]; return BitConverter.ToUInt64(b, 0); }
        /// <summary>Woran der Gastgeber erkennt, dass eine Antwort zu seiner Einladung gehört, ohne den Schlüssel selbst zu nennen.</summary>
        public static ushort MarkOf(ulong key) { key *= 0x9E3779B97F4A7C15; return (ushort)(key >> 48); }

        public override string ToString()
        {
            var b = new List<byte>(); if (Answer) { b.AddRange(BitConverter.GetBytes(Guest)); b.AddRange(BitConverter.GetBytes(Mark)); } else b.AddRange(BitConverter.GetBytes(Key));
            int n = Math.Min(MostWays, Ways.Count); b.Add((byte)n); for (int i = 0; i < n; i++) { var a = Ways[i].Address.GetAddressBytes(); b.Add((byte)a.Length); b.AddRange(a); b.AddRange(BitConverter.GetBytes((ushort)Ways[i].Port)); }
            if (!Answer) foreach (string s in new[] { Broker, Room }) { var t = Encoding.ASCII.GetBytes(s); b.Add((byte)t.Length); b.AddRange(t); }
            b.AddRange(BitConverter.GetBytes(Sum(b, b.Count)));
            var text = new StringBuilder(Answer ? "GMA" : "GME"); int bits = 0, hold = 0; foreach (byte v in b) { hold = hold << 8 | v; bits += 8; while (bits >= 5) { bits -= 5; text.Append(Letters[hold >> bits & 31]); } hold &= (1 << bits) - 1; }
            if (bits > 0) text.Append(Letters[hold << 5 - bits & 31]); return text.ToString();
        }
        static ushort Sum(List<byte> b, int n) { uint h = 0x811C9DC5; for (int i = 0; i < n; i++) h = (h ^ b[i]) * 16777619; return (ushort)(h ^ h >> 16); }

        /// <summary>Sucht in einem eingefügten Text nach einer Einladung oder Antwort; drumherum darf alles Mögliche stehen.</summary>
        public static Invite Find(string text)
        {
            foreach (Match m in Regex.Matches((text ?? "").ToUpperInvariant(), "GM[EA][0-9A-Z]{20,600}")) if (Read(m.Value) is Invite found) return found; return null;
        }
        static Invite Read(string s)
        {
            var b = new List<byte>(); int bits = 0, hold = 0;
            for (int i = 3; i < s.Length; i++) { char c = s[i] == 'O' ? '0' : s[i] == 'I' || s[i] == 'L' ? '1' : s[i]; int v = Letters.IndexOf(c); if (v < 0) return null; hold = hold << 5 | v; bits += 5; if (bits >= 8) { bits -= 8; b.Add((byte)(hold >> bits)); hold &= (1 << bits) - 1; } }
            if (hold != 0 || b.Count < 5 || Sum(b, b.Count - 2) != BitConverter.ToUInt16(b.ToArray(), b.Count - 2)) return null; var d = b.ToArray(); int at = 0, end = d.Length - 2; var g = new Invite { Answer = s[2] == 'A' };
            try
            {
                if (g.Answer) { g.Guest = BitConverter.ToUInt32(d, 0); g.Mark = BitConverter.ToUInt16(d, 4); at = 6; } else { g.Key = BitConverter.ToUInt64(d, 0); g.Mark = MarkOf(g.Key); at = 8; }
                int n = d[at++]; if (n > MostWays) return null; for (int i = 0; i < n; i++) { int len = d[at++]; if (len != 4 && len != 16) return null; var a = new IPAddress(d.AsSpan(at, len)); at += len; int port = BitConverter.ToUInt16(d, at); at += 2; if (port > 0) g.Ways.Add(new IPEndPoint(a, port)); }
                if (!g.Answer) { int len = d[at++]; g.Broker = Encoding.ASCII.GetString(d, at, len); at += len; len = d[at++]; g.Room = Encoding.ASCII.GetString(d, at, len); at += len; }
                return at == end ? g : null;
            }
            catch (Exception e) when (e is ArgumentException || e is IndexOutOfRangeException) { return null; }
        }

        // ------------------------------------------------------------ Adressen
        /// <summary>Von überall erreichbar, also weder Heimnetz noch das gemeinsame Netz eines Anbieters.</summary>
        public static bool Public(IPAddress a)
        {
            var b = a.GetAddressBytes(); if (b.Length == 16) return (b[0] & 0xE0) == 0x20 && !(b[0] == 0x20 && b[1] == 1 && b[2] == 0 && b[3] == 0) && !(b[0] == 0x20 && b[1] == 2);
            return !(b[0] == 0 || b[0] == 10 || b[0] == 127 || b[0] >= 224 || b[0] == 100 && b[1] >= 64 && b[1] < 128 || b[0] == 169 && b[1] == 254 || b[0] == 172 && b[1] >= 16 && b[1] < 32 || b[0] == 192 && b[1] == 168);
        }
        /// <summary>Unter welcher eigenen Adresse der Rechner ein Ziel erreicht. Dabei verlässt noch kein Paket den Rechner.</summary>
        internal static IPAddress Facing(IPAddress goal)
        {
            try { using (var s = new Socket(goal.AddressFamily, SocketType.Dgram, ProtocolType.Udp)) { s.Connect(goal, 9); return ((IPEndPoint)s.LocalEndPoint).Address; } } catch (SocketException) { return null; }
        }
        /// <summary>Die öffentliche IPv6-Adresse dieses Rechners oder null.</summary>
        internal static IPAddress Six() { var a = Facing(IPAddress.Parse("2620:fe::fe")); return a != null && Public(a) ? a : null; }
        /// <summary>Adressen im eigenen Netz, die wichtigste zuerst; so finden sich auch zwei Rechner im selben Haus oder in einem VPN.</summary>
        internal static List<IPAddress> Homes()
        {
            // Unter Windows dauert das Aufzählen spürbar, und die Tafel fragt jede Sekunde nach
            lock (known) { long now = Environment.TickCount64; if (known.Count == 0 || now - knownAt > 15000) { knownAt = now; known.Clear(); known.AddRange(Look()); } return new List<IPAddress>(known); }
        }
        static readonly List<IPAddress> known = new List<IPAddress>(); static long knownAt;
        static List<IPAddress> Look()
        {
            var l = new List<IPAddress>(); var main = Facing(IPAddress.Parse("9.9.9.9")); if (main != null && !IPAddress.IsLoopback(main)) l.Add(main);
            try
            {
                foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
                {
                    string name = n.Name.ToLowerInvariant(); if (n.OperationalStatus != OperationalStatus.Up || name.StartsWith("docker") || name.StartsWith("br-") || name.StartsWith("veth") || name.StartsWith("virbr")) continue;
                    foreach (var a in n.GetIPProperties().UnicastAddresses) { var b = a.Address.GetAddressBytes(); if (b.Length == 4 && b[0] != 127 && !(b[0] == 169 && b[1] == 254) && !l.Contains(a.Address)) l.Add(a.Address); }
                }
            }
            catch (NetworkInformationException) { }
            if (l.Count > 3) l.RemoveRange(3, l.Count - 3); return l;
        }
    }
}
