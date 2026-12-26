using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Grenzmark.Net
{
    /// <summary>
    /// Der Vermittler: ein kleiner Dienst auf einem Rechner, den alle erreichen. Der Gastgeber mietet einen Raum, Gäste betreten ihn mit der Einladung.
    /// Er reicht zuerst die Antwort des Gastes weiter, damit beide direkt zueinanderfinden, und wenn das nicht geht, die ganze Partie. Er versteht nichts davon und merkt sich nichts.
    /// Gesprochen wird WebSocket, damit er auch hinter einem Webserver mit Verschlüsselung stehen kann:
    /// /host mietet einen Raum, /host/RAUM/GEHEIM holt ihn nach einer Unterbrechung zurück, /gast/RAUM klopft an, /dazu/MARKE ist der Weg des Gastgebers zu diesem Gast.
    /// </summary>
    public sealed class Broker : IDisposable
    {
        public const int DefaultPort = 47812; const int MostRooms = 500, MostLinks = 3000, MostEach = 64, Buffer = 16384;
        const string Letters = "23456789ABCDEFGHJKMNPQRSTVWXYZ";
        /// <summary>Ein Gast wartet, dass der Gastgeber ihm entgegenkommt. Dessen Verbindung lebt, bis Over eintritt.</summary>
        sealed class Door { public readonly TaskCompletionSource<WebSocket> Came = new TaskCompletionSource<WebSocket>(TaskCreationOptions.RunContinuationsAsynchronously); public readonly TaskCompletionSource<bool> Over = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously); }
        sealed class Room { public string Code, Secret; public WebSocket Desk; public readonly SemaphoreSlim Pen = new SemaphoreSlim(1); public long Lost; public int Guests; }
        readonly TcpListener listener; readonly string prefix; readonly Action<string> log; readonly CancellationTokenSource stop = new CancellationTokenSource();
        readonly ConcurrentDictionary<string, Room> rooms = new ConcurrentDictionary<string, Room>(); readonly ConcurrentDictionary<string, Door> doors = new ConcurrentDictionary<string, Door>(); readonly Dictionary<IPAddress, int> each = new Dictionary<IPAddress, int>(); int links; long carried;
        public int Port { get; } public int Rooms => rooms.Count; public int Links => Volatile.Read(ref links); public long Carried => Interlocked.Read(ref carried);
        /// <summary>So lange bleibt ein Raum für einen Gastgeber stehen, dessen Verbindung abgerissen ist, in Millisekunden.</summary>
        public int Patience = 180000;

        /// <param name="prefix">Geheimer Teil der Adresse; ohne ihn ist niemandem geöffnet. Leer = für alle.</param>
        public Broker(int port, string prefix = "", Action<string> log = null)
        {
            this.prefix = (prefix ?? "").Trim('/') is string p && p != "" ? "/" + p : ""; this.log = log ?? (_ => { }); listener = new TcpListener(IPAddress.Any, port); if (Socket.OSSupportsIPv6) try { var both = new TcpListener(IPAddress.IPv6Any, port); both.Server.DualMode = true; both.Start(256); listener = both; } catch (Exception e) when (e is SocketException || e is NotSupportedException) { }
            if (!listener.Server.IsBound) listener.Start(256); Port = ((IPEndPoint)listener.LocalEndpoint).Port; _ = Task.Run(Accept); _ = Task.Run(Sweep);
        }
        static string Word(int n) { var s = new StringBuilder(); for (int i = 0; i < n; i++) s.Append(Letters[RandomNumberGenerator.GetInt32(Letters.Length)]); return s.ToString(); }

        async Task Accept()
        {
            while (!stop.IsCancellationRequested)
            {
                TcpClient c; try { c = await listener.AcceptTcpClientAsync(); } catch (Exception e) when (e is SocketException || e is ObjectDisposedException || e is InvalidOperationException) { if (stop.IsCancellationRequested) return; await Task.Delay(50); continue; }
                _ = Task.Run(() => Serve(c));
            }
        }
        async Task Sweep()
        {
            try { while (true) { await Task.Delay(Math.Min(5000, Patience), stop.Token); foreach (var r in rooms.Values) if (r.Lost != 0 && Environment.TickCount64 - r.Lost > Patience && rooms.TryRemove(r.Code, out _)) log($"Raum {r.Code} geschlossen, noch {rooms.Count} offen"); } } catch (OperationCanceledException) { }
        }

        async Task Serve(TcpClient c)
        {
            IPAddress who = null; Interlocked.Increment(ref links);
            try
            {
                using (c)
                {
                    c.NoDelay = true; var a = ((IPEndPoint)c.Client.RemoteEndPoint).Address; if (a.IsIPv4MappedToIPv6) a = a.MapToIPv4(); var stream = c.GetStream(); string head = await Read(stream); if (head == null) return;
                    // Hinter einem Webserver kommen alle von derselben Adresse; dann gilt die Grenze je Rechner nicht
                    if (Invite.Public(a)) { who = a; bool full; lock (each) { each.TryGetValue(a, out int n); each[a] = n + 1; full = n >= MostEach; } if (full) { await Plain(stream, "429 Too Many Requests", "Zu viele Verbindungen."); return; } }
                    var lines = head.Split("\r\n"); var ask = lines[0].Split(' '); string key = null; foreach (string l in lines) if (l.StartsWith("Sec-WebSocket-Key:", StringComparison.OrdinalIgnoreCase)) key = l.Substring(18).Trim(); string path = ask.Length > 1 ? ask[1] : "/";
                    if (ask[0] != "GET" || !path.StartsWith(prefix + "/", StringComparison.Ordinal) && path != prefix) { await Plain(stream, "404 Not Found", "Hier ist nichts."); return; }
                    if (key == null) { await Plain(stream, "200 OK", $"Grenzmark-Vermittler: {rooms.Count} Partien, {Links - 1} Verbindungen."); return; }
                    if (Links > MostLinks) { await Plain(stream, "503 Service Unavailable", "Der Vermittler ist voll."); return; }
                    string proof; using (var sha = SHA1.Create()) proof = Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
                    await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {proof}\r\n\r\n"));
                    using (var ws = WebSocket.CreateFromStream(stream, true, null, TimeSpan.FromSeconds(20)))
                    {
                        var part = path.Substring(prefix.Length).Trim('/').Split('/');
                        if (part[0] == "host") await Host(ws, part.Length == 3 ? part[1] : null, part.Length == 3 ? part[2] : null);
                        else if (part[0] == "gast" && part.Length == 2) await Guest(ws, part[1]);
                        else if (part[0] == "dazu" && part.Length == 2) { if (doors.TryRemove(part[1], out var door) && door.Came.TrySetResult(ws)) await door.Over.Task; }
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is SocketException || e is WebSocketException || e is OperationCanceledException || e is ObjectDisposedException || e is InvalidOperationException) { }
            finally { Interlocked.Decrement(ref links); if (who != null) lock (each) if (--each[who] <= 0) each.Remove(who); }
        }

        static async Task<string> Read(NetworkStream s)
        {
            using (var late = new CancellationTokenSource(8000)) { var one = new byte[1]; var b = new List<byte>(512); while (b.Count < 8192) { if (await s.ReadAsync(one.AsMemory(0, 1), late.Token) == 0) return null; b.Add(one[0]); int n = b.Count; if (n > 3 && b[n - 1] == 10 && b[n - 2] == 13 && b[n - 3] == 10) return Encoding.ASCII.GetString(b.ToArray(), 0, n - 4); } return null; }
        }
        static async Task Plain(NetworkStream s, string code, string text) { var t = Encoding.UTF8.GetBytes(text + "\n"); await s.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {code}\r\nContent-Type: text/plain; charset=utf-8\r\nContent-Length: {t.Length}\r\nConnection: close\r\n\r\n")); await s.WriteAsync(t); }
        static Task Tell(WebSocket ws, string text, CancellationToken t) => ws.SendAsync(new ArraySegment<byte>(Encoding.ASCII.GetBytes(text)), WebSocketMessageType.Text, true, t);

        async Task Host(WebSocket ws, string code, string secret)
        {
            Room r;
            if (code != null) { if (!rooms.TryGetValue(code, out r) || r.Secret != secret) { await Tell(ws, "fort", stop.Token); return; } r.Lost = 0; var old = r.Desk; r.Desk = ws; old?.Abort(); }
            else { if (rooms.Count >= MostRooms) { await Tell(ws, "voll", stop.Token); return; } do r = new Room { Code = Word(8), Secret = Word(16), Desk = ws }; while (!rooms.TryAdd(r.Code, r)); log($"Raum {r.Code} eröffnet, {rooms.Count} offen"); }
            var b = new byte[256];
            try { await r.Pen.WaitAsync(stop.Token); try { await Tell(ws, "raum " + r.Code + " " + r.Secret, stop.Token); } finally { r.Pen.Release(); } while ((await ws.ReceiveAsync(new ArraySegment<byte>(b), stop.Token)).MessageType != WebSocketMessageType.Close) { } if (r.Desk == ws && rooms.TryRemove(r.Code, out _)) log($"Raum {r.Code} geschlossen, noch {rooms.Count} offen"); }
            finally { if (r.Desk == ws) r.Lost = Environment.TickCount64; }
        }

        async Task Guest(WebSocket ws, string code)
        {
            if (!rooms.TryGetValue(code, out var r) || r.Desk == null || r.Guests >= 24) { await ws.CloseAsync(WebSocketCloseStatus.PolicyViolation, "fort", stop.Token); return; }
            Interlocked.Increment(ref r.Guests); string mark = Word(16); var door = new Door(); doors[mark] = door;
            try
            {
                await r.Pen.WaitAsync(stop.Token); try { await Tell(r.Desk, "gast " + mark, stop.Token); } finally { r.Pen.Release(); }
                if (await Task.WhenAny(door.Came.Task, Task.Delay(12000, stop.Token)) != door.Came.Task && door.Came.TrySetCanceled()) { await ws.CloseAsync(WebSocketCloseStatus.EndpointUnavailable, "fort", stop.Token); return; }
                var other = await door.Came.Task; using (var end = CancellationTokenSource.CreateLinkedTokenSource(stop.Token)) { var one = Carry(ws, other, end.Token); var two = Carry(other, ws, end.Token); await Task.WhenAny(one, two); await Task.WhenAny(Task.WhenAll(one, two), Task.Delay(1500)); end.Cancel(); try { await Task.WhenAll(one, two); } catch (Exception e) when (e is IOException || e is WebSocketException || e is OperationCanceledException || e is ObjectDisposedException || e is InvalidOperationException) { } }
            }
            finally { doors.TryRemove(mark, out _); Interlocked.Decrement(ref r.Guests); door.Over.TrySetResult(true); }
        }
        async Task Carry(WebSocket from, WebSocket to, CancellationToken t)
        {
            var b = new byte[Buffer];
            while (true)
            {
                var got = await from.ReceiveAsync(new ArraySegment<byte>(b), t); if (got.MessageType == WebSocketMessageType.Close) { await to.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", t); return; }
                Interlocked.Add(ref carried, got.Count); await to.SendAsync(new ArraySegment<byte>(b, 0, got.Count), got.MessageType, got.EndOfMessage, t);
            }
        }
        public void Dispose() { stop.Cancel(); try { listener.Stop(); } catch (SocketException) { } }
    }
}
