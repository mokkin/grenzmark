using System;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using Grenzmark.Net;

static class Program
{
    const string Usage = """
        Grenzmark-Vermittler: bringt Mitspieler zusammen, deren Router sie nicht direkt zueinanderlassen.

          grenzmark-vermittler [--port 47812] [--pfad GEHEIM] [--still]

          --port    TCP-Anschluss, auf dem er lauscht
          --pfad    geheimer Teil der Adresse; ohne ihn darf jeder den Dienst benutzen
          --still   keine Meldungen über Räume

        Im Spiel auf der Tafel „Übers Internet einladen“ eintragen: RECHNER:PORT/GEHEIM, etwa beispiel.de:47812/geheim
        """;

    static int Main(string[] args)
    {
        int port = Broker.DefaultPort; string path = ""; bool still = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--port" && i + 1 < args.Length && int.TryParse(args[i + 1], out port) && port > 0 && port < 65536) i++;
            else if (args[i] == "--pfad" && i + 1 < args.Length && Plain(args[i + 1].Trim('/'))) path = args[++i].Trim('/');
            else if (args[i] == "--still") still = true;
            else { Console.WriteLine(Usage); return args[i] is "--hilfe" or "--help" or "-h" ? 0 : 2; }
        }
        Broker broker;
        try { broker = new Broker(port, path, still ? null : s => Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {s}")); }
        catch (SocketException e) { Console.Error.WriteLine($"Anschluss {port} lässt sich nicht öffnen: {e.Message}"); return 1; }
        Console.WriteLine($"Grenzmark-Vermittler lauscht auf TCP {port}." + (path == "" ? " Jeder, der die Adresse kennt, darf ihn benutzen; --pfad GEHEIM schränkt das ein." : ""));
        using var end = new ManualResetEventSlim();
        void Stop(PosixSignalContext c) { c.Cancel = true; end.Set(); }
        using var term = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop); using var quit = PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop);
        end.Wait(); broker.Dispose(); Console.WriteLine($"Beendet, {broker.Carried / 1000000} MB durchgereicht."); return 0;
    }
    /// <summary>Nur Zeichen, die in jeder Adresse gelten.</summary>
    static bool Plain(string s) { foreach (char c in s) if (!char.IsAsciiLetterOrDigit(c) && c != '-' && c != '_') return false; return s != "" && s.Length <= 64; }
}
