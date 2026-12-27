using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Grenzmark.Net
{
    /// <summary>Weg über einen Vermittler (<see cref="Broker"/>). Das erste Wort des Gastes ist seine Antwort, alles Weitere gehört der Partie.</summary>
    sealed class Ferry : Pipe
    {
        readonly ClientWebSocket ws; readonly CancellationTokenSource stop = new CancellationTokenSource(); readonly Channel<(byte[] d, bool word)> outgoing = Channel.CreateUnbounded<(byte[], bool)>(); readonly Queue<byte[]> ready = new Queue<byte[]>(); int taken; long backlog; volatile bool ended;
        /// <summary>Die Antwort des Gastes, sobald sie da ist, und ob schon etwas zur Partie kam.</summary>
        public volatile string Hello; public volatile bool Begun;
        public override string Remote { get; } public override bool Relayed => true; public override bool Ready => Interlocked.Read(ref backlog) < 1 << 20;
        Ferry(ClientWebSocket ws, string remote) { this.ws = ws; Remote = remote; _ = Task.Run(Send); _ = Task.Run(Receive); }

        /// <summary>„spiel.example.org“, „example.org:47812“ und „ws://192.168.1.5:47812/geheim“ führen alle zum Ziel. Ohne Angabe gilt die verschlüsselte Verbindung, mit Port die einfache.</summary>
        internal static Uri Address(string broker, string path)
        {
            string s = (broker ?? "").Trim().TrimEnd('/'); if (s.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) s = "wss://" + s.Substring(8); else if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) s = "ws://" + s.Substring(7);
            if (!s.Contains("://")) s = (s.Split('/')[0].Contains(':') ? "ws://" : "wss://") + s; return Uri.TryCreate(s + path, UriKind.Absolute, out var u) && (u.Scheme == "ws" || u.Scheme == "wss") ? u : null;
        }
        internal static bool Harmless(Exception e) => e is WebSocketException || e is IOException || e is SocketException || e is OperationCanceledException || e is ObjectDisposedException || e is InvalidOperationException || e is HttpRequestException || e is ArgumentException;
        internal static async Task<ClientWebSocket> Dial(string broker, string path, CancellationToken t)
        {
            var at = Address(broker, path) ?? throw new IOException("Die Adresse des Vermittlers ist ungültig."); var ws = new ClientWebSocket(); ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(15);
            using (var late = CancellationTokenSource.CreateLinkedTokenSource(t)) { late.CancelAfter(8000); try { await ws.ConnectAsync(at, late.Token); return ws; } catch { ws.Dispose(); throw; } }
        }
        /// <summary>Betritt den Raum als Gast.</summary>
        public static async Task<Ferry> Guest(string broker, string room, CancellationToken t) => new Ferry(await Dial(broker, "/gast/" + room, t), "Vermittler");
        /// <summary>Nennt dem Gastgeber die eigene Antwort. Weiß der Gast später mehr, darf er sie wiederholen.</summary>
        public void Say(string answer) => outgoing.Writer.TryWrite((Encoding.ASCII.GetBytes(answer), true));
        /// <summary>Kommt als Gastgeber einem Gast entgegen.</summary>
        public static async Task<Ferry> Meet(string broker, string mark, CancellationToken t) => new Ferry(await Dial(broker, "/dazu/" + mark, t), "Vermittler");

        async Task Send()
        {
            try { while (await outgoing.Reader.WaitToReadAsync(stop.Token)) while (outgoing.Reader.TryRead(out var o)) { await ws.SendAsync(new ArraySegment<byte>(o.d), o.word ? WebSocketMessageType.Text : WebSocketMessageType.Binary, true, stop.Token); if (!o.word) Interlocked.Add(ref backlog, -o.d.Length); } await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", stop.Token); }
            catch (Exception e) when (Harmless(e)) { ended = true; }
        }
        async Task Receive()
        {
            var b = new byte[16384]; var words = new StringBuilder();
            try
            {
                while (true)
                {
                    var got = await ws.ReceiveAsync(new ArraySegment<byte>(b), stop.Token); if (got.MessageType == WebSocketMessageType.Close) break;
                    if (got.MessageType == WebSocketMessageType.Text) { if (words.Length < 2000) words.Append(Encoding.ASCII.GetString(b, 0, got.Count)); if (got.EndOfMessage) { Hello = words.ToString(); words.Clear(); } continue; }
                    lock (ready) { ready.Enqueue(b.AsSpan(0, got.Count).ToArray()); Begun = true; }
                }
            }
            catch (Exception e) when (Harmless(e)) { }
            ended = true;
        }
        public override int Read(byte[] into, int at, int most)
        {
            lock (ready) { bool last = ended; int n = 0; while (n < most && ready.Count > 0) { var d = ready.Peek(); int k = Math.Min(most - n, d.Length - taken); Buffer.BlockCopy(d, taken, into, at + n, k); n += k; taken += k; if (taken == d.Length) { ready.Dequeue(); taken = 0; } } return n == 0 && last ? -1 : n; }
        }
        public override void Write(byte[] data) { if (ended || Interlocked.Add(ref backlog, data.Length) > 32 << 20) throw new IOException("Der Vermittler ist fort."); outgoing.Writer.TryWrite((data, false)); }
        public bool Ended => ended;
        public override void Dispose() { if (!outgoing.Writer.TryComplete()) return; Task.Delay(2500).ContinueWith(_ => { stop.Cancel(); ws.Dispose(); }); }
    }

    /// <summary>Raum des Gastgebers bei einem Vermittler. Reißt die Verbindung ab, holt er denselben Raum zurück, damit die Einladung gültig bleibt.</summary>
    sealed class Room : IDisposable
    {
        readonly string broker; readonly CancellationTokenSource stop = new CancellationTokenSource(); readonly Queue<Ferry> came = new Queue<Ferry>(); volatile string code = "", secret, trouble = ""; volatile bool here; volatile ClientWebSocket desk;
        public string Broker => broker; public string Code => code; /// <summary>Die Verbindung zum Vermittler steht.</summary>
        public bool Here => here; /// <summary>Warum es nicht geht; leer, solange alles gut ist.</summary>
        public string Trouble => trouble;
        /// <param name="code">Ein Raum, den schon ein anderer gemietet hat, samt dem Geheimnis dazu: So geht er auf einen neuen Gastgeber über.</param>
        public Room(string broker, string code = "", string secret = "") { this.broker = broker.Trim(); this.code = code; this.secret = secret; _ = Task.Run(Run); }
        public string Secret => secret ?? "";
        public bool Accept(out Ferry f) { lock (came) return came.TryDequeue(out f); }

        async Task Run()
        {
            int pause = 1000;
            while (!stop.IsCancellationRequested)
            {
                long since = Environment.TickCount64; try
                {
                    using (var ws = await Ferry.Dial(broker, code == "" ? "/host" : $"/host/{code}/{secret}", stop.Token))
                    {
                        var b = new byte[256]; desk = ws;
                        while (true)
                        {
                            var got = await ws.ReceiveAsync(new ArraySegment<byte>(b), stop.Token); if (got.MessageType == WebSocketMessageType.Close) break; var w = Encoding.ASCII.GetString(b, 0, got.Count).Split(' ');
                            if (w[0] == "raum" && w.Length == 3) { secret = w[2]; code = w[1]; here = true; trouble = ""; }
                            else if (w[0] == "gast" && w.Length == 2) _ = Task.Run(async () => { try { var f = await Ferry.Meet(broker, w[1], stop.Token); lock (came) came.Enqueue(f); } catch (Exception e) when (Ferry.Harmless(e)) { } });
                            else if (w[0] == "fort") { code = ""; break; } else if (w[0] == "voll") { trouble = "Der Vermittler hat keinen Raum mehr frei."; break; }
                        }
                    }
                }
                catch (Exception e) when (Ferry.Harmless(e)) { if (!stop.IsCancellationRequested) trouble = Ferry.Address(broker, "") == null ? "Die Adresse des Vermittlers ist ungültig." : "Der Vermittler ist nicht erreichbar."; }
                // Streiten sich zwei Gastgeber um denselben Raum, werden beide nach und nach geduldiger
                here = false; if (Environment.TickCount64 - since > 30000) pause = 1000; try { await Task.Delay(pause, stop.Token); } catch (OperationCanceledException) { } pause = Math.Min(15000, pause * 2);
            }
        }
        /// <summary>Gibt den Raum zurück. Ohne diesen Abschied hält ihn der Vermittler noch eine Weile frei: Geht nur der Gastgeber, holt ihn sich der nächste.</summary>
        public void Dispose() => Leave(false);
        public void Leave(bool keep)
        {
            var ws = desk; if (here && ws != null && !keep) try { ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", stop.Token).Wait(400); } catch (Exception e) when (e is AggregateException || Ferry.Harmless(e)) { }
            stop.Cancel(); lock (came) while (came.TryDequeue(out var f)) f.Dispose();
        }
    }
}
