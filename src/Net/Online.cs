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

        public Online(int port, string broker) { Part(900); gate = new Gate(key, port); router = new Router(gate.Port); Use(broker); }
        /// <summary>Nimmt einen anderen Vermittler oder keinen; wer über den alten spielt, bleibt mit ihm verbunden.</summary>
        public void Use(string broker) { broker = (broker ?? "").Trim(); if (broker == BrokerName) return; var old = room; room = broker == "" ? null : new Room(broker); if (old != null) Later(old.Dispose); written = -10000; }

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
        public void Dispose() { foreach (var f in waiting) f.Dispose(); var r = room; if (r != null) Later(r.Dispose); Later(router.Dispose); Later(gate.Dispose); }

        // ------------------------------------------------------------ Abschied
        static readonly List<Task> leaving = new List<Task>();
        /// <summary>Sich verabschieden und Freigaben zurücknehmen dauert einen Moment; das Spiel wartet nicht darauf.</summary>
        internal static void Later(Action a) { var t = Task.Run(a); lock (leaving) { leaving.RemoveAll(q => q.IsCompleted); leaving.Add(t); } }
        /// <summary>Lässt laufenden Abschieden noch etwas Zeit: beim Beenden des Programms, und wenn gleich darauf derselbe Anschluss wieder gebraucht wird. Nur mit ihm lässt der Router der Gegenseite einen Rückkehrer ein.</summary>
        public static void Part(int ms) { Task[] all; lock (leaving) all = leaving.ToArray(); try { Task.WaitAll(all, ms); } catch (AggregateException) { } }
    }

    /// <summary>
    /// Der Weg eines Gastes zum Gastgeber: Er klopft auf allen Wegen der Einladung an. Hört ihn niemand, bittet er seinen eigenen Router um eine Freigabe, damit wenigstens der Gastgeber zu ihm durchkommt.
    /// Kennt die Einladung einen Vermittler, bringt der die Antwort hinüber und trägt notfalls die ganze Partie; sonst muss der Gast sie dem Gastgeber selbst schicken.
    /// </summary>
    public sealed class Visit : IDisposable
    {
        const int Alone = 800, Direct = 4000, Patient = 7000; readonly Gate gate; readonly Invite invite; readonly CancellationTokenSource stop = new CancellationTokenSource(); readonly long begun = Environment.TickCount64; volatile Router router; volatile bool lone; string answer = ""; bool over;
        internal Task<Pipe> Way { get; }
        /// <param name="port">Bevorzugter eigener Anschluss. Immer derselbe erleichtert die Rückkehr nach einem Neustart.</param>
        public Visit(Invite invite, int port) { this.invite = invite; lone = invite.Broker == "" || invite.Room == ""; Online.Part(900); gate = new Gate(invite, port); Way = Task.Run(Run); }

        long Age => Environment.TickCount64 - begun; public int Seconds => (int)(Age / 1000); public int Port => gate.Port;
        /// <summary>Mehr ist über die eigenen Wege nicht zu erfahren.</summary>
        bool Sure => gate.Placed && (router != null && router.Done || Age > Patient);
        string Compose() { var a = new Invite { Answer = true, Guest = gate.Me, Mark = invite.Mark }; a.Ways.AddRange(gate.Ways(router?.Outside)); return a.ToString(); }
        /// <summary>Die Antwort für den Gastgeber; leer, solange die eigene Adresse noch gesucht wird.</summary>
        public string Answer { get { lock (stop) { if (answer == "" && Sure) answer = Compose(); return answer; } } }
        /// <summary>Von allein klappt es offenbar nicht: Der Gast soll seine Antwort schicken.</summary>
        public bool Asking => lone && !Way.IsCompleted && Seconds >= 3 && Answer != "";
        /// <summary>Der eigene Router wechselt den Anschluss und gibt auch keinen frei; ohne Vermittler stehen die Aussichten schlecht.</summary>
        public bool Fickle => gate.Fickle && router?.Outside == null;

        async Task<Pipe> Run()
        {
            Ferry ferry = null; bool Met() => gate.Met.IsCompleted;
            try
            {
                if (!lone)
                {
                    try
                    {
                        while (!Met() && !gate.Placed && Age < 2500) await Task.Delay(30, stop.Token); if (!Met()) ferry = await Ferry.Guest(invite.Broker, invite.Room, stop.Token); long since = Environment.TickCount64, until = since + Direct; string said = "";
                        while (!Met() && ferry != null && !ferry.Ended && Environment.TickCount64 < until)
                        {
                            Help(); string now = Compose(); if (now != said) { bool more = said != ""; ferry.Say(said = now); if (more) until = Math.Max(until, Environment.TickCount64 + 1500); }
                            if (router != null && !router.Done) until = Math.Max(until, Math.Min(since + Patient, Environment.TickCount64 + 300)); await Task.WhenAny(gate.Met, Task.Delay(100, stop.Token));
                        }
                    }
                    catch (Exception e) when (Ferry.Harmless(e)) { }
                    stop.Token.ThrowIfCancellationRequested(); if (gate.Met.Status != TaskStatus.RanToCompletion && ferry != null && !ferry.Ended) { var f = ferry; ferry = null; Online.Later(gate.Dispose); if (router != null) Online.Later(router.Dispose); return f; }
                    lone = true;
                }
                while (!Met()) { Help(); await Task.WhenAny(gate.Met, Task.Delay(100, stop.Token)); stop.Token.ThrowIfCancellationRequested(); }
                var pipe = await gate.Met; if (stop.IsCancellationRequested) { pipe.Dispose(); throw new IOException("Abgebrochen."); } return pipe;
            }
            finally { ferry?.Dispose(); }
        }
        void Help() { if (router == null && Age > Alone && !stop.IsCancellationRequested) router = new Router(gate.Port); }
        public void Dispose() { if (over) return; over = true; stop.Cancel(); Online.Later(gate.Dispose); if (router != null) Online.Later(router.Dispose); }
    }
}
