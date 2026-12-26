using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using Grenzmark.Net;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>
    /// Ein Ende einer Partie als eigenes Programm, für nachgebaute Heimnetze (heimnetze.py): Einladung und Antwort gehen über Dateien in einem Ordner statt über einen Messenger.
    /// gegenstelle spiegel ADRESSE… | vermittler PORT | gastgeber ORDNER GÄSTE [VERMITTLER] | gast ORDNER NAME [rueck]
    /// </summary>
    static int Remote(string[] args)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew(); void Say(string s) { Console.WriteLine($"{watch.ElapsedMilliseconds / 1000.0,5:0.0} s  {s}"); Console.Out.Flush(); }
        void Put(string file, string text) { File.WriteAllText(file + ".neu", text); File.Move(file + ".neu", file, true); }
        if (args[1] == "spiegel") { foreach (string a in args.Skip(2)) { var _ = new Mirror(0, IPEndPoint.Parse(a)); } Thread.Sleep(Timeout.Infinite); }
        if (args[1] == "vermittler") { var _ = new Broker(int.Parse(args[2]), "", Say); Thread.Sleep(Timeout.Infinite); }
        string dir = args[2]; bool host = args[1] == "gastgeber"; var sums = new List<string>(); GameClient c = null; string me = host ? "Gastgeber" : args[3];
        bool Run(Func<bool> f, int ms, Action also = null) { long t = Environment.TickCount64; while (!f()) { if (Environment.TickCount64 - t > ms) return false; also?.Invoke(); c?.Update(.02); Thread.Sleep(1); } return true; }
        void Watch() { var g = c; g.Ticked += () => { if (g.World.Tick % 20 == 0) sums.Add(g.World.Tick + " " + g.World.Checksum()); }; g.Issue(new Command { Type = Cmd.Move, Ids = g.World.Units.FindAll(u => u.Owner == g.Slot).ConvertAll(u => u.Id).ToArray(), X = 30000, Y = 30000 }); }
        const int Goal = 500;
        if (host)
        {
            int guests = int.Parse(args[3]); var server = new GameServer(Open(guests), "Test", true, Protocol.DefaultPort); c = new GameClient("127.0.0.1", server.Port, me, server.HostToken); server.GoOnline(args.Length > 4 ? args[4] : ""); var on = server.Online; var known = new HashSet<string>();
            if (!Run(() => on.Reach != Grenzmark.Net.Reach.Searching && on.Code != "", 15000)) { Say("keine Einladung"); return 1; } Say("Lage " + on.Reach); Put(dir + "/einladung", on.Code);
            void Post() { foreach (string f in Directory.GetFiles(dir, "antwort-*")) if (!f.EndsWith(".neu") && known.Add(f + File.ReadAllText(f))) { string wrong = on.Answer(File.ReadAllText(f)); Say("Antwort eingetragen" + (wrong == "" ? "" : ": " + wrong)); } }
            if (!Run(() => c.Setup != null && c.Setup.Slots.Count(s => s.Type == SlotType.Human) == guests + 1 && Enumerable.Range(1, 7).All(i => c.Setup.Slots[i].Type != SlotType.Human || c.Ready[i]), 40000, Post)) { Say("niemand gekommen"); return 1; }
            Run(() => Enumerable.Range(1, guests).All(i => c.Pings[i] >= 0), 5000, Post); Say("alle da, " + string.Join(", ", Enumerable.Range(1, guests).Select(i => $"{c.Setup.Slots[i].Name} {c.Pings[i]} ms{(c.Relayed[i] ? " über Vermittler" : "")}"))); c.StartGame();
            if (!Run(() => c.State == ClientState.Running, 20000, Post)) { Say("Start misslungen"); return 1; } Watch(); if (!Run(() => c.World.Tick >= Goal, 40000, Post)) { Say("stehen geblieben bei " + c.World.Tick); return 1; } File.WriteAllLines(dir + "/welt-" + me, sums); Say(c.Desync ? "Welten verschieden" : "gespielt");
            // Weiterlaufen, bis alle fertig sind; wer zurückkehrt, braucht so lange einen Gastgeber
            Run(() => Directory.GetFiles(dir, "fertig-*").Length >= guests, 50000, Post); server.Dispose(); c.Dispose(); Say("Ende"); return 0;
        }
        while (!File.Exists(dir + "/einladung")) Thread.Sleep(50); int port = 0; bool back = args.Length > 4 && args[4] == "rueck";
        for (int round = 0; round < (back ? 2 : 1); round++)
        {
            sums.Clear(); watch.Restart(); c = new GameClient(new Visit(Invite.Find(File.ReadAllText(dir + "/einladung")), port), me); port = c.Visit.Port; bool asked = false;
            bool here = Run(() => c.State != ClientState.Connecting && c.Setup != null, round == 0 ? 32000 : 14000, () => { if (c.Visit.Asking && !asked && round == 0) { asked = true; Say("bittet um Antwort" + (c.Visit.Fickle ? ", Anschluss wechselt" : "")); Put(dir + "/antwort-" + me, "Hier meine Antwort:\n" + c.Visit.Answer); } });
            if (!here || c.State == ClientState.Failed) { Say("kein Weg: " + c.Error); File.WriteAllText(dir + "/fertig-" + me, ""); return 1; } Say(round == 0 ? "verbunden" : "zurückgekehrt"); if (round == 0) c.SetReady(true);
            if (!Run(() => c.State == ClientState.Running && !c.CatchingUp, 40000)) { Say("Start misslungen: " + c.Error); return 1; } Watch(); int goal = round == 0 ? Goal : c.World.Tick + 100; Run(() => c.Pings[c.Slot] >= 0, 5000);
            if (!Run(() => c.World.Tick >= goal, 40000)) { Say("stehen geblieben bei " + c.World.Tick + " " + c.Error); return 1; } if (round == 0) File.WriteAllLines(dir + "/welt-" + me, sums); Say((c.Desync ? "Welten verschieden" : "gespielt") + (c.Relayed[c.Slot] ? " über Vermittler" : " direkt")); c.Dispose(); c = null;
        }
        File.WriteAllText(dir + "/fertig-" + me, ""); return 0;
    }
}
