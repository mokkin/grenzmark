using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Grenzmark.Net;
using Grenzmark.Sim;

static partial class Program
{
    /// <summary>Verschiedene Fassungen: Wer deshalb nicht hineinkommt, erfährt den Grund, gleich auf welcher Seite die ältere läuft.</summary>
    static void VersionTests()
    {
        Console.WriteLine("Verschiedene Fassungen"); const string why = "Der Gastgeber hat eine andere Fassung des Spiels. Alle brauchen dieselbe.";
        // Ein Gastgeber bis 0.14 nennt nur den Grund; was seit 0.15 dahinter steht, fehlt
        var door = new TcpListener(IPAddress.Loopback, 0); door.Start(); Link host = null; var guest = new GameClient("127.0.0.1", ((IPEndPoint)door.LocalEndpoint).Port, "Neu"); int asked = 0;
        Until(() => { if (host == null && door.Pending()) host = new Link(new TcpPipe(door.AcceptTcpClient())); host?.Poll((m, r) => { if (m != Msg.Hello || r.ReadInt32() != Protocol.Magic) return; asked = r.ReadInt32(); host.Send(Msg.Reject, w => w.Write(why)); host.Dispose(); }); return guest.State == ClientState.Failed; }, new List<GameClient> { guest });
        Check(asked == Protocol.Version && guest.Error == why, $"beim älteren Gastgeber: „{guest.Error}“"); guest.Dispose(); door.Stop();
        // Ein Gast bis 0.14 stellt sich kürzer vor
        using var server = new GameServer(Setup(2, 3, MapType.Heide), "Test", false, 0); var tcp = new TcpClient(); tcp.Connect(IPAddress.Loopback, server.Port); var old = new Link(new TcpPipe(tcp)); string heard = null;
        old.Send(Msg.Hello, w => { w.Write(Protocol.Magic); w.Write(Protocol.Version - 1); w.Write("Alt"); w.Write(""); }); for (int i = 0; i < 3000 && heard == null; i++) { old.Poll((m, r) => { if (m == Msg.Reject) heard = r.ReadString(); }); Thread.Sleep(1); }
        Check(heard == why, $"der ältere Gast: „{heard}“"); old.Dispose();
        // Im eigenen Netz: Eine Partie anderer Fassung steht nicht in der Liste, aber sie wird genannt, solange sie sich meldet
        using var browser = new LanBrowser(); using var radio = new UdpClient { EnableBroadcast = true }; void Shout(int version, string name, bool whole) { var ms = new MemoryStream(); var w = new BinaryWriter(ms); w.Write(Protocol.Magic); w.Write(version); w.Write(47999); if (whole) w.Write(name); else w.Write(uint.MaxValue); var d = ms.ToArray(); radio.Send(d, d.Length, new IPEndPoint(IPAddress.Broadcast, Protocol.DiscoveryPort)); }
        bool Sees(Func<bool> f, int ms) { for (int i = 0; i < ms / 5; i++) { browser.Update(); if (f()) return true; Thread.Sleep(5); } return false; }
        Shout(Protocol.Version + 1, "", false); Shout(Protocol.Version - 1, "Annas Partie", true); Check(Sees(() => browser.Stranger == "Annas Partie", 2000) && !browser.Games.Exists(g => g.Port == 47999), "Partie mit anderer Fassung im selben Netz bemerkt"); Check(Sees(() => browser.Stranger == null, 6000), "und vergessen, wenn sie schweigt");
    }
}
