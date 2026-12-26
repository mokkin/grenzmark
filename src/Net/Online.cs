using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Grenzmark.Net
{
    /// <summary>Wie der Gastgeber zu erreichen ist. Asking: Der Gast muss eine Antwort zurückschicken. Fickle: auch das wird vermutlich nicht reichen. Alone: Dieser Rechner hat keine Verbindung ins Internet.</summary>
    public enum Reach { Searching, Open, Broker, Asking, Fickle, Alone }

    /// <summary>
    /// Öffnet eine Partie für Gäste aus dem Internet: der eigene Anschluss (<see cref="Gate"/>), der Router, der ihn vielleicht freigibt, und der Raum beim Vermittler, falls einer eingetragen ist.
    /// </summary>
    public sealed class Online : IDisposable
    {
        /// <summary>Ein Gast, der eine Antwort geschickt hat, auf Papier oder über den Vermittler.</summary>
        public sealed class Visitor { internal Gate.Call Call; internal bool Known; public bool Here => Call.Pipe != null && !Call.Pipe.Leaving && !Call.Pipe.Gone; public bool Tried => Call.Pipe != null; public int Seconds => (int)((Environment.TickCount64 - Call.Since) / 1000); public int Rtt => Here ? Call.Pipe.Rtt : -1; }

        readonly Gate gate; readonly Router router; volatile Room room; readonly ulong key = Invite.Dice(); readonly List<Ferry> waiting = new List<Ferry>(); readonly List<Visitor> visitors = new List<Visitor>(); readonly long begun = Environment.TickCount64; string code = ""; long written = -10000;
        public string BrokerName => room?.Broker ?? ""; public string BrokerTrouble => room?.Trouble ?? ""; public int Port => gate.Port;

        public Online(int port, string broker) { gate = new Gate(key, port); router = new Router(gate.Port); Use(broker); }
        /// <summary>Nimmt einen anderen Vermittler oder keinen; wer über den alten spielt, bleibt mit ihm verbunden.</summary>
        public void Use(string broker) { broker = (broker ?? "").Trim(); if (broker == BrokerName) return; var old = room; room = broker == "" ? null : new Room(broker); old?.Dispose(); written = -10000; }

        /// <summary>Offen ist der Weg nur, wenn der Router selbst im Internet steht und nicht hinter einem weiteren: Seine Adresse ist öffentlich, oder die STUN-Server sehen genau sie.</summary>
        public Reach Reach
        {
            get
            {
                var room = this.room; var seen = gate.Seen; long age = Environment.TickCount64 - begun; if (room != null && room.Here && (gate.Placed && router.Done || age > 3500)) return Reach.Broker;
                if (router.Outside is IPEndPoint o && (Invite.Public(o.Address) || seen.Exists(s => s.Address.Equals(o.Address)))) return Reach.Open;
                if (!gate.Placed || !router.Done && age < 7000 || room != null && room.Trouble == "" && age < 9000) return Reach.Searching; if (seen.Count == 0) return Reach.Alone; return gate.Fickle ? Reach.Fickle : Reach.Asking;
            }
        }
        /// <summary>Die Einladung zum Weiterschicken; leer, solange noch gesucht wird.</summary>
        public string Code
        {
            get
            {
                var room = this.room; if (Reach == Reach.Searching) return code; if (Environment.TickCount64 - written < 1000) return code; written = Environment.TickCount64;
                var g = new Invite { Key = key }; g.Ways.AddRange(gate.Ways(router.Outside)); if (room != null && room.Code != "") { g.Broker = room.Broker; g.Room = room.Code; } return code = g.ToString();
            }
        }
        /// <summary>Die Antworten der letzten Gäste.</summary>
        public Visitor[] Visitors { get { lock (visitors) return visitors.ToArray(); } }
        /// <summary>Trägt die Antwort eines Gastes ein. Liefert, was daran nicht stimmt, sonst eine leere Zeichenkette.</summary>
        public string Answer(string text)
        {
            var a = Invite.Find(text); if (a == null) return "Darin steht keine Antwort. Sie beginnt mit GMA."; if (!a.Answer) return a.Key == key ? "Das ist deine eigene Einladung. Hier gehört die Antwort hinein, die dein Mitspieler zurückschickt." : "Das ist eine Einladung. Trag sie unter „Mehrspieler“ ein, um dort mitzuspielen.";
            if (a.Mark != Invite.MarkOf(key)) return "Diese Antwort gehört zu einer anderen Einladung. Schick deinem Mitspieler die aktuelle."; Expect(a, true); return "";
        }
        void Expect(Invite a, bool known) { var c = gate.Expect(a); lock (visitors) { var v = visitors.Find(q => q.Call == c); if (v == null) { visitors.Add(v = new Visitor { Call = c }); if (visitors.Count > 12) visitors.RemoveAt(0); } v.Known |= known; } }

        /// <summary>Holt den nächsten Gast ab.</summary>
        internal bool Accept(out Pipe p)
        {
            p = null; if (gate.Accept(out var u)) { p = u; return true; }
            var room = this.room; while (room != null && room.Accept(out var f)) { waiting.Add(f); if (waiting.Count > 24) { waiting[0].Dispose(); waiting.RemoveAt(0); } }
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                // Erst die Antwort, damit beide es direkt versuchen; kommt trotzdem etwas zur Partie, bleibt es beim Umweg
                var f = waiting[i]; if (f.Hello is string h) { f.Hello = null; var a = Invite.Find(h); if (a != null && a.Answer && a.Mark == Invite.MarkOf(key)) Expect(a, false); }
                if (f.Begun) { waiting.RemoveAt(i); p = f; return true; } if (f.Ended) { waiting.RemoveAt(i); f.Dispose(); }
            }
            return false;
        }
        public void Dispose() { room?.Dispose(); router.Dispose(); gate.Dispose(); foreach (var f in waiting) f.Dispose(); }
    }

    /// <summary>
    /// Der Weg eines Gastes zum Gastgeber: Er klopft auf allen Wegen der Einladung an. Kennt sie einen Vermittler, bringt der die Antwort hinüber und trägt notfalls die ganze Partie;
    /// sonst muss der Gast dem Gastgeber die Antwort selbst schicken, wenn dessen Router niemanden einlässt.
    /// </summary>
    public sealed class Visit : IDisposable
    {
        const int Direct = 4000; readonly Gate gate; readonly Invite invite; readonly CancellationTokenSource stop = new CancellationTokenSource(); readonly long begun = Environment.TickCount64; string answer = ""; volatile bool lone; bool over;
        internal Task<Pipe> Way { get; }
        /// <param name="port">Bevorzugter eigener Anschluss. Immer derselbe erleichtert die Rückkehr nach einem Neustart.</param>
        public Visit(Invite invite, int port) { this.invite = invite; lone = invite.Broker == "" || invite.Room == ""; gate = new Gate(invite, port); Way = Task.Run(Run); }

        /// <summary>Die Antwort für den Gastgeber; leer, solange die eigene Adresse noch gesucht wird.</summary>
        public string Answer { get { lock (stop) { if (answer == "" && gate.Placed) { var a = new Invite { Answer = true, Guest = gate.Me, Mark = invite.Mark }; a.Ways.AddRange(gate.Ways()); answer = a.ToString(); } return answer; } } }
        /// <summary>Von allein klappt es offenbar nicht: Der Gast soll seine Antwort schicken.</summary>
        public bool Asking => lone && !Way.IsCompleted && Seconds >= 3 && Answer != "";
        /// <summary>Der eigene Router wechselt den Anschluss; ohne Vermittler stehen die Aussichten schlecht.</summary>
        public bool Fickle => gate.Fickle;
        public int Seconds => (int)((Environment.TickCount64 - begun) / 1000);

        async Task<Pipe> Run()
        {
            Ferry ferry = null;
            try
            {
                if (!lone)
                {
                    try { for (int i = 0; i < 50 && !gate.Met.IsCompleted && Answer == ""; i++) await Task.Delay(50, stop.Token); if (!gate.Met.IsCompleted) { string a = Answer; ferry = await Ferry.Guest(invite.Broker, invite.Room, a == "" ? "?" : a, stop.Token); await Task.WhenAny(gate.Met, Task.Delay(Direct, stop.Token)); } }
                    catch (Exception e) when (Ferry.Harmless(e)) { stop.Token.ThrowIfCancellationRequested(); }
                    if (gate.Met.Status != TaskStatus.RanToCompletion && ferry != null && !ferry.Ended) { var f = ferry; ferry = null; _ = Task.Run(gate.Dispose); return f; }
                    lone = true;
                }
                var pipe = await gate.Met; if (stop.IsCancellationRequested) { pipe.Dispose(); throw new IOException("Abgebrochen."); } return pipe;
            }
            finally { ferry?.Dispose(); }
        }
        public void Dispose() { if (over) return; over = true; stop.Cancel(); gate.Dispose(); }
    }
}
