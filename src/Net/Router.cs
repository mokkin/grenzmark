using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Xml;
using System.Xml.Linq;

namespace Grenzmark.Net
{
    /// <summary>
    /// Bittet den eigenen Router, einen UDP-Anschluss freizugeben: erst mit NAT-PMP, dann mit UPnP. Viele Router tun das nur, wenn es in ihren Einstellungen erlaubt ist.
    /// Die Freigabe gilt zwei Stunden, wird bei Bedarf erneuert und am Ende zurückgenommen. Läuft in einem eigenen Thread.
    /// </summary>
    sealed class Router : IDisposable
    {
        const int Lease = 7200; readonly int port; readonly Thread thread; readonly ManualResetEventSlim stop = new ManualResetEventSlim(); volatile IPEndPoint outside; volatile bool done; volatile string how = "";
        /// <summary>Adresse, unter der der Anschluss von außen erreichbar ist; null, wenn der Router nicht mitmacht.</summary>
        public IPEndPoint Outside => outside;
        /// <summary>Der Versuch ist abgeschlossen, so oder so.</summary>
        public bool Done => done; public string How => how;

        public Router(int port) { this.port = port; thread = new Thread(Run) { IsBackground = true, Name = "Grenzmark-Router" }; thread.Start(); }

        void Run()
        {
            Func<bool> renew = null; Action undo = null;
            try
            {
                var search = new List<Uri>(); var seeker = new Thread(() => { try { var found = Search(); lock (search) search.AddRange(found); } catch (Exception e) when (Harmless(e)) { } }) { IsBackground = true }; seeker.Start();
                if (Pmp(Lease)) { how = "NAT-PMP"; renew = () => Pmp(Lease); undo = () => Pmp(0); }
                else { seeker.Join(5000); Uri[] all; lock (search) all = search.ToArray(); foreach (var at in all) { var s = Service.Read(at); if (s == null || !Upnp(s)) continue; how = "UPnP"; renew = () => Upnp(s); undo = () => s.Call("DeletePortMapping", ("NewRemoteHost", ""), ("NewExternalPort", outside.Port.ToString()), ("NewProtocol", "UDP")); break; } }
            }
            catch (Exception e) when (Harmless(e)) { }
            done = true; if (renew == null) return;
            while (!stop.Wait(Lease / 2 * 1000)) try { if (!renew()) break; } catch (Exception e) when (Harmless(e)) { }
            try { undo(); } catch (Exception e) when (Harmless(e)) { }
        }
        static bool Harmless(Exception e) => e is SocketException || e is IOException || e is HttpRequestException || e is OperationCanceledException || e is XmlException || e is UriFormatException || e is FormatException || e is ArgumentException || e is InvalidOperationException || e is NetworkInformationException || e is PlatformNotSupportedException || e is OverflowException;

        // ------------------------------------------------------------ NAT-PMP (RFC 6886)
        bool Pmp(int lease)
        {
            foreach (var gate in Gateways())
            {
                var a = Ask(gate, new byte[] { 0, 0 }, 128, 12); if (a == null) continue; var ip = new IPAddress(a.AsSpan(8, 4)); int want = outside?.Port ?? port;
                var m = Ask(gate, new byte[] { 0, 1, 0, 0, (byte)(port >> 8), (byte)port, (byte)(want >> 8), (byte)want, (byte)(lease >> 24), (byte)(lease >> 16), (byte)(lease >> 8), (byte)lease }, 129, 16); if (m == null) continue;
                int given = m[10] << 8 | m[11]; if (lease > 0 && given > 0) outside = new IPEndPoint(ip, given); return true;
            }
            return false;
        }
        static byte[] Ask(IPAddress gate, byte[] q, byte reply, int least)
        {
            using (var u = new UdpClient(AddressFamily.InterNetwork))
            {
                u.Connect(gate, 5351);
                foreach (int wait in new[] { 250, 500, 900 })
                {
                    byte[] d; try { u.Send(q, q.Length); if (!u.Client.Poll(wait * 1000, SelectMode.SelectRead)) continue; var from = new IPEndPoint(IPAddress.Any, 0); d = u.Receive(ref from); } catch (SocketException) { return null; }
                    if (d.Length >= least && d[0] == 0 && d[1] == reply) return d[2] == 0 && d[3] == 0 ? d : null;
                }
            }
            return null;
        }
        static List<IPAddress> Gateways()
        {
            var l = new List<IPAddress>(); foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up) foreach (var g in n.GetIPProperties().GatewayAddresses) if (g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any) && !l.Contains(g.Address)) l.Add(g.Address);
            if (l.Count > 2) l.RemoveRange(2, l.Count - 2); return l;
        }

        // ------------------------------------------------------------ UPnP (Internet Gateway Device 1 und 2)
        static List<Uri> Search()
        {
            var found = new List<Uri>(); var ears = new List<UdpClient>(); var group = new IPEndPoint(IPAddress.Parse("239.255.255.250"), 1900);
            try
            {
                foreach (var home in Invite.Homes()) { UdpClient u = null; try { u = new UdpClient(new IPEndPoint(home, 0)); u.Client.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastInterface, home.GetAddressBytes()); ears.Add(u); } catch (SocketException) { u?.Dispose(); } }
                for (int round = 0; round < 10; round++)
                {
                    if (round < 3) foreach (var u in ears) foreach (string what in new[] { "device:InternetGatewayDevice:1", "device:InternetGatewayDevice:2", "service:WANIPConnection:1" }) { var q = Encoding.ASCII.GetBytes($"M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nMAN: \"ssdp:discover\"\r\nMX: 2\r\nST: urn:schemas-upnp-org:{what}\r\n\r\n"); try { u.Send(q, q.Length, group); } catch (SocketException) { } }
                    Thread.Sleep(300);
                    foreach (var u in ears) while (u.Available > 0)
                        {
                            var from = new IPEndPoint(IPAddress.Any, 0); byte[] d; try { d = u.Receive(ref from); } catch (SocketException) { break; }
                            foreach (string line in Encoding.ASCII.GetString(d).Split('\n')) if (line.StartsWith("location:", StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(line.Substring(9).Trim(), UriKind.Absolute, out var at) && at.Scheme == "http" && at.Host == from.Address.ToString() && !found.Contains(at) && found.Count < 6) found.Add(at);     // Der Router spricht nur für sich selbst
                        }
                    if (found.Count > 0 && round > 1) break;
                }
            }
            finally { foreach (var u in ears) u.Dispose(); }
            return found;
        }
        bool Upnp(Service s)
        {
            var ip = s.Call("GetExternalIPAddress"); if (ip == null || !IPAddress.TryParse(Service.Value(ip, "NewExternalIPAddress"), out var a) || a.Equals(IPAddress.Any)) return false;
            var me = Invite.Facing(IPAddress.Parse(s.Control.Host)); if (me == null) return false; int want = outside?.Port ?? port, lease = Lease; var dice = new Random();
            for (int tries = 0; tries < 5; tries++)
            {
                var r = s.Call("AddPortMapping", ("NewRemoteHost", ""), ("NewExternalPort", want.ToString()), ("NewProtocol", "UDP"), ("NewInternalPort", port.ToString()), ("NewInternalClient", me.ToString()), ("NewEnabled", "1"), ("NewPortMappingDescription", "Grenzmark"), ("NewLeaseDuration", lease.ToString()));
                if (r != null) { outside = new IPEndPoint(a, want); return true; }
                // 725: nur dauerhaft; 718 und Verwandte: der Anschluss ist schon vergeben
                if (s.Fault == 725) lease = 0; else if (s.Fault == 718 || s.Fault == 724 || s.Fault == 501) want = dice.Next(49152, 65000); else return false;
            }
            return false;
        }
        /// <summary>Der Dienst eines Routers, der Anschlüsse freigibt.</summary>
        sealed class Service
        {
            static readonly HttpClient http = new HttpClient(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, ConnectTimeout = TimeSpan.FromSeconds(3) }) { Timeout = TimeSpan.FromSeconds(5), MaxResponseContentBufferSize = 1 << 19 };
            public Uri Control; public string Type; public int Fault;
            public static Service Read(Uri at)
            {
                var x = XDocument.Parse(http.GetStringAsync(at).GetAwaiter().GetResult()); Uri root = at; foreach (var e in x.Descendants()) if (e.Name.LocalName == "URLBase" && Uri.TryCreate(e.Value.Trim(), UriKind.Absolute, out var u) && u.Host == at.Host) root = u;
                foreach (string want in new[] { "WANIPConnection:2", "WANIPConnection:1", "WANPPPConnection:1" }) foreach (var e in x.Descendants()) if (e.Name.LocalName == "service")
                        {
                            string type = null, control = null; foreach (var c in e.Elements()) if (c.Name.LocalName == "serviceType") type = c.Value.Trim(); else if (c.Name.LocalName == "controlURL") control = c.Value.Trim();
                            if (type == "urn:schemas-upnp-org:service:" + want && control != null && Uri.TryCreate(root, control, out var full) && full.Host == at.Host && full.Scheme == "http") return new Service { Control = full, Type = type };
                        }
                return null;
            }
            /// <summary>Antwort des Routers oder null; dann steht der Grund in Fault.</summary>
            public XDocument Call(string what, params (string name, string value)[] args)
            {
                var b = new StringBuilder($"<?xml version=\"1.0\"?>\r\n<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" s:encodingStyle=\"http://schemas.xmlsoap.org/soap/encoding/\"><s:Body><u:{what} xmlns:u=\"{Type}\">"); foreach (var (n, v) in args) b.Append($"<{n}>{v}</{n}>"); b.Append($"</u:{what}></s:Body></s:Envelope>\r\n");
                using (var q = new HttpRequestMessage(HttpMethod.Post, Control) { Content = new StringContent(b.ToString(), Encoding.UTF8, "text/xml") })
                {
                    q.Headers.TryAddWithoutValidation("SOAPAction", $"\"{Type}#{what}\""); using (var r = http.Send(q)) { string t = new StreamReader(r.Content.ReadAsStream()).ReadToEnd(); var x = XDocument.Parse(t); Fault = 0; if (r.IsSuccessStatusCode) return x; int.TryParse(Value(x, "errorCode"), out Fault); return null; }
                }
            }
            public static string Value(XDocument x, string name) { foreach (var e in x.Descendants()) if (e.Name.LocalName == name) return e.Value.Trim(); return ""; }
        }

        /// <summary>Nimmt die Freigabe zurück.</summary>
        public void Dispose() { stop.Set(); thread.Join(900); }
    }
}
