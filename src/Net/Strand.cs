using System;
using System.Collections.Generic;

namespace Grenzmark.Net
{
    /// <summary>
    /// Macht aus UDP einen verlässlichen Strom: nummerierte Stücke, Empfang mit Lücken bestätigt, Verlorenes kommt erneut. Kennt weder Anschluss noch Uhr,
    /// beides reicht der Besitzer herein. Zugeschnitten auf viele kleine Nachrichten, die schnell da sein müssen: Was noch nicht bestätigt ist,
    /// fährt in jedem kleinen Paket noch einmal mit. Ein verlorenes Paket kostet so eine Runde statt eine ganze Wartezeit.
    /// </summary>
    sealed class Strand
    {
        /// <summary>Nutzdaten je Stück. Mit allen Köpfen bleibt das Paket unter den 1280 Byte, die jede Leitung am Stück befördert.</summary>
        public const int Most = 1100;
        const int Head = 14, Ahead = 512, Extra = 400, Unread = 8 << 20;
        sealed class Piece { public uint Seq; public byte[] Data; public long Sent; public int Tries; public bool Got, Late; }

        readonly object gate = new object(); readonly Action<byte[], int> send; readonly int room; readonly byte[] packet;
        // Senden
        readonly Queue<byte[]> waiting = new Queue<byte[]>(); int used; readonly List<Piece> flight = new List<Piece>(); uint nextSeq; bool ending, ended;
        double window = 10, calm = 128, rtt = -1, spread; double best = 1e9; long lastLoss = -10000, lastEase, lastSent;
        // Empfangen
        readonly Dictionary<uint, byte[]> early = new Dictionary<uint, byte[]>(); readonly Queue<byte[]> ready = new Queue<byte[]>(); int taken, unread; uint expect; bool over;
        ushort stamp; long stampAt = -1; long ackAt = long.MaxValue; int owed;

        /// <summary>Laufzeit hin und zurück in Millisekunden; −1 = noch unbekannt.</summary>
        public int Rtt { get { lock (gate) return rtt < 0 ? -1 : (int)Math.Round(rtt); } }
        /// <summary>Alles Abgeschickte ist bestätigt, auch das Ende.</summary>
        public bool Settled { get { lock (gate) return waiting.Count == 0 && flight.Count == 0 && (!ending || ended); } }
        /// <summary>Bytes, die noch auf die Leitung warten.</summary>
        public int Backlog { get { lock (gate) { int n = -used; foreach (var d in waiting) n += d.Length; return waiting.Count == 0 ? 0 : n; } } }

        /// <param name="room">So viele Bytes bleiben am Anfang jedes Pakets für den Kopf des Besitzers frei.</param>
        public Strand(int room, Action<byte[], int> send) { this.room = room; this.send = send; packet = new byte[room + Head + 6 + Most]; }

        public void Write(byte[] data) { lock (gate) if (!ending && data.Length > 0) waiting.Enqueue(data); }
        /// <summary>Kein Wort mehr: Die Gegenseite erfährt das Ende, nachdem alles andere angekommen ist.</summary>
        public void End() { lock (gate) ending = true; }

        public int Read(byte[] into, int at, int most)
        {
            lock (gate)
            {
                int n = 0;
                while (n < most && ready.Count > 0)
                {
                    var d = ready.Peek(); if (d.Length == 0) return n > 0 ? n : -1;
                    int k = Math.Min(most - n, d.Length - taken); Buffer.BlockCopy(d, taken, into, at + n, k); n += k; taken += k; unread -= k; if (taken == d.Length) { ready.Dequeue(); taken = 0; }
                }
                return n;
            }
        }

        /// <summary>Ein Paket der Gegenseite, ohne den Kopf des Besitzers. Unsinn wird übergangen.</summary>
        public void Receive(byte[] d, int at, int n, long now)
        {
            lock (gate)
            {
                if (n < Head) return; int end = at + n; uint ack = BitConverter.ToUInt32(d, at), more = BitConverter.ToUInt32(d, at + 4); ushort theirs = BitConverter.ToUInt16(d, at + 8), echo = BitConverter.ToUInt16(d, at + 10), held = BitConverter.ToUInt16(d, at + 12);
                if (stampAt < 0 || (short)(theirs - stamp) > 0) { stamp = theirs; stampAt = now; }
                if (held != ushort.MaxValue) { int took = (ushort)((ushort)now - echo) - held; if (took >= 0 && took < 20000) Clock(took, now); }
                Acked(ack, more, now); at += Head;
                while (at + 6 <= end)
                {
                    uint seq = BitConverter.ToUInt32(d, at); int len = BitConverter.ToUInt16(d, at + 4); at += 6; if (len > Most || at + len > end) return;
                    if (seq == expect) owed++; else owed += 2;     // eine Lücke oder eine Wiederholung sofort melden
                    if (seq - expect < Ahead && !early.ContainsKey(seq) && unread < Unread) { var piece = new byte[len]; Buffer.BlockCopy(d, at, piece, 0, len); early[seq] = piece; unread += len; }
                    at += len; if (ackAt == long.MaxValue) ackAt = now + 12;
                }
                while (!over && early.Remove(expect, out var next)) { expect++; ready.Enqueue(next); if (next.Length == 0) over = true; }
                if (owed > 1) ackAt = now;
            }
        }

        void Clock(int took, long now)
        {
            if (rtt < 0) { rtt = took; spread = took / 2.0; } else { spread += (Math.Abs(took - rtt) - spread) / 8; rtt += (took - rtt) / 8; }
            best = took < best ? took : best + (took - best) / 256;
            // Staut es sich unterwegs, langsamer nachlegen: Wer nachträglich einsteigt, soll die anderen nicht ausbremsen
            if (took > best + 30) calm = Math.Min(calm, window); if (took > best + 60 && now - lastEase > rtt) { lastEase = now; window = Math.Max(8, window * .8); }
        }

        void Acked(uint ack, uint more, long now)
        {
            if (ack > nextSeq) return; int fresh = 0; uint top = ack;
            foreach (var p in flight) if (!p.Got && (p.Seq < ack || p.Seq > ack && p.Seq - ack <= 32 && (more >> (int)(p.Seq - ack - 1) & 1) != 0)) { p.Got = true; fresh++; if (p.Seq > top) top = p.Seq; }
            if (fresh == 0) return; if (window < calm) window += fresh; else window += fresh / window; window = Math.Min(window, 128);
            // Drei spätere sind da, dieses nicht: vermutlich verloren
            foreach (var p in flight) if (!p.Got && top >= p.Seq + 3 && now - p.Sent > Math.Max(8, rtt * .9)) p.Late = true;
            flight.RemoveAll(p => p.Got);
        }

        long Patience(Piece p) => (long)Math.Min(2000, Math.Max(60, rtt < 0 ? 250 : rtt + 4 * spread + 25) * Math.Pow(1.6, p.Tries));

        /// <summary>Schickt, was fällig ist. Alle paar Millisekunden aufrufen.</summary>
        public void Step(long now)
        {
            lock (gate)
            {
                bool lost = false; foreach (var p in flight) if (!p.Late && now - p.Sent > Patience(p)) { p.Late = true; p.Tries++; lost = true; } else lost |= p.Late;
                if (lost && now - lastLoss > Math.Max(50, rtt)) { lastLoss = now; calm = Math.Max(8, window * .7); window = calm; }
                for (int burst = 0; burst < 16; burst++)
                {
                    int at = room + Head; bool anything = false;
                    foreach (var p in flight) if (p.Late && Fits(p, at)) { at = Put(p, at, now); anything = true; }
                    if (flight.Count < (int)window) while (at + 6 < packet.Length)
                        {
                            // Neues nur als ganzes Stück oder als Rest anfangen, damit Großes nicht zerbröselt
                            int left = packet.Length - at - 6; if (waiting.Count > 0 && left < Most && Big(left)) break; var data = Next(left); if (data == null) break;
                            var p = new Piece { Seq = nextSeq++, Data = data }; flight.Add(p); at = Put(p, at, now); anything = true; if (flight.Count >= (int)window) break;
                        }
                    if (anything && at < room + Head + Extra) foreach (var p in flight) if (!p.Late && p.Sent < now - 10 && at + 6 + p.Data.Length <= room + Head + Extra) at = Put(p, at, now);
                    if (!anything) { if (now >= ackAt || now - lastSent > 5000) Ship(room + Head, now); return; }
                    Ship(at, now);
                }
            }
        }
        bool Fits(Piece p, int at) => at + 6 + p.Data.Length <= packet.Length;
        bool Big(int left) { int n = -used; foreach (var d in waiting) { n += d.Length; if (n > left) return true; } return false; }
        byte[] Next(int most)
        {
            if (waiting.Count == 0) { if (!ending || ended) return null; ended = true; return Array.Empty<byte>(); }
            int n = 0, want = Math.Min(most, Most); var piece = new byte[want];
            while (n < want && waiting.Count > 0) { var d = waiting.Peek(); int k = Math.Min(want - n, d.Length - used); Buffer.BlockCopy(d, used, piece, n, k); n += k; used += k; if (used == d.Length) { waiting.Dequeue(); used = 0; } }
            if (n < want) Array.Resize(ref piece, n); return piece;
        }
        int Put(Piece p, int at, long now)
        {
            BitConverter.TryWriteBytes(new Span<byte>(packet, at, 4), p.Seq); BitConverter.TryWriteBytes(new Span<byte>(packet, at + 4, 2), (ushort)p.Data.Length); Buffer.BlockCopy(p.Data, 0, packet, at + 6, p.Data.Length);
            p.Sent = now; p.Late = false; return at + 6 + p.Data.Length;
        }
        void Ship(int len, long now)
        {
            uint more = 0; foreach (uint s in early.Keys) if (s > expect && s - expect <= 32) more |= 1u << (int)(s - expect - 1);
            void Short(int at, ushort v) => BitConverter.TryWriteBytes(new Span<byte>(packet, room + at, 2), v);
            BitConverter.TryWriteBytes(new Span<byte>(packet, room, 4), expect); BitConverter.TryWriteBytes(new Span<byte>(packet, room + 4, 4), more); Short(8, (ushort)now); Short(10, stamp); Short(12, stampAt < 0 ? ushort.MaxValue : (ushort)Math.Min(ushort.MaxValue - 1, now - stampAt));
            ackAt = long.MaxValue; owed = 0; lastSent = now; send(packet, len);
        }
    }
}
