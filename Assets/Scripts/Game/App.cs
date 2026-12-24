using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Grenzmark.Net;
using Grenzmark.Sim;
using UnityEngine;

namespace Grenzmark.Game
{
    /// <summary>Einstiegspunkt: startet sich in jeder Szene selbst und verwaltet Menüs, Verbindung und Partie.</summary>
    sealed class App : MonoBehaviour
    {
        public static App I;
        enum Page { Main, Solo, Multi, Lobby, Load, Options, Help, Match }
        Page page; string error = "", joinHost, joinPort = Protocol.DefaultPort.ToString(), chat = "";
        GameServer server; GameClient client; LanBrowser browser; Match match; Camera cam; bool solo, starting; Vector2 scroll;
        GameSetup setup = Fresh(false);
        string[] saves = Array.Empty<string>();
        static readonly string[] Maps = { "Flusstal", "Hochwald", "Heide", "Freiland" }, Levels = { "leicht", "mittel", "schwer" }, Teams = { "Team 1", "Team 2", "Team 3", "Team 4", "Team 5", "Team 6", "Team 7", "Team 8" }, Limits = { "nur Eroberung", "600 Punkte", "1000 Punkte", "2000 Punkte" };
        static readonly int[] LimitValues = { 0, 600, 1000, 2000 };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var g = new GameObject("Grenzmark"); DontDestroyOnLoad(g); g.AddComponent<Sound>(); I = g.AddComponent<App>();
        }
        void Awake()
        {
            I = this; Application.runInBackground = true; joinHost = Options.LastHost;
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) Destroy(c.gameObject);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) Destroy(l.gameObject);
            cam = new GameObject("Kamera").AddComponent<Camera>(); cam.gameObject.AddComponent<AudioListener>(); DontDestroyOnLoad(cam.gameObject);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.05f, .06f, .07f); cam.fieldOfView = 35; cam.nearClipPlane = .5f; cam.farClipPlane = 220; cam.cullingMask = ~(1 << 31);
            var sun = new GameObject("Sonne").AddComponent<Light>(); DontDestroyOnLoad(sun.gameObject);
            sun.type = LightType.Directional; sun.color = new Color(1, .95f, .85f); sun.intensity = 1.05f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .65f; sun.transform.rotation = Quaternion.Euler(52, 80, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.46f, .49f, .55f); RenderSettings.fog = false;
            Options.Apply();
        }
        void OnApplicationQuit() => Shutdown();
        void OnDestroy() => Shutdown();

        static GameSetup Fresh(bool lan)
        {
            var s = new GameSetup { Seed = (uint)Environment.TickCount };
            s.Slots[0] = new Slot { Type = SlotType.Human };
            s.Slots[1] = lan ? new Slot { Type = SlotType.Open, Team = 1, Faction = Faction.Eisenklamm } : new Slot { Type = SlotType.Ai, Name = "Computer 2", Team = 1, Faction = Faction.Eisenklamm };
            // Vorgabe: jeder gegen jeden; im Netz bleiben alle Plätze offen
            s.Map = MapType.Freiland;
            for (int i = 2; i < GameSetup.MaxPlayers; i++) s.Slots[i] = new Slot { Type = lan ? SlotType.Open : SlotType.Closed, Team = (byte)i, Faction = (Faction)(i % 6) };
            return s;
        }
        static GameSetup Copy(GameSetup s) { var ms = new MemoryStream(); s.Write(new BinaryWriter(ms)); ms.Position = 0; return GameSetup.Read(new BinaryReader(ms)); }

        void Shutdown() { client?.Dispose(); client = null; server?.Dispose(); server = null; browser?.Dispose(); browser = null; }
        public void Leave()
        {
            if (match != null) Destroy(match.gameObject); match = null;
            Shutdown(); page = Page.Main; starting = false;
        }
        void Go(Page p)
        {
            page = p; error = "";
            if (p == Page.Multi) { if (browser == null) browser = new LanBrowser(); } else { browser?.Dispose(); browser = null; }
            if (p == Page.Load) saves = Directory.Exists(SaveDir) ? Directory.GetFiles(SaveDir, "*.gmsave") : Array.Empty<string>();
            if (p == Page.Load) Array.Sort(saves, (a, b) => File.GetLastWriteTime(b).CompareTo(File.GetLastWriteTime(a)));
        }

        // ------------------------------------------------------------ Spielstart
        void StartSolo(GameSetup s, SaveGame save = null)
        {
            try { server = new GameServer(Copy(s), "", false, 0, save == null ? 0 : save.Turns.Count); }
            catch (SocketException e) { error = "Lokaler Server startet nicht: " + e.Message; return; }
            client = new GameClient("127.0.0.1", server.Port, Options.Name, server.HostToken, save); solo = true; starting = false; page = Page.Lobby;
        }
        void Host()
        {
            try { server = new GameServer(Fresh(true), Options.Name + "s Partie", true, Protocol.DefaultPort); }
            catch (SocketException) { error = $"Port {Protocol.DefaultPort} ist belegt. Läuft bereits eine Partie auf diesem Rechner?"; return; }
            Connect("127.0.0.1", server.Port, server.HostToken);
        }
        void Connect(string host, int port, string token = "")
        {
            browser?.Dispose(); browser = null;
            client = new GameClient(host, port, Options.Name, token); solo = false; page = Page.Lobby; error = "";
        }

        static string SaveDir => Path.Combine(Application.persistentDataPath, "saves");
        public void SaveGame()
        {
            if (match == null || !solo) return;
            try
            {
                Directory.CreateDirectory(SaveDir);
                using (var f = File.Create(Path.Combine(SaveDir, DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".gmsave"))) client.Save().Write(f);
                match.Note("Spiel gespeichert.", Color.white);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { match.Denied("Speichern fehlgeschlagen: " + e.Message); }
        }
        void LoadGame(string file)
        {
            try { SaveGame s; using (var f = File.OpenRead(file)) s = Net.SaveGame.Read(f); StartSolo(s.Setup, s); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { error = "Spielstand nicht lesbar: " + e.Message; }
        }

        void Update()
        {
            browser?.Update();
            if (client == null) return;
            client.Update(Time.unscaledDeltaTime);
            if (client.State == ClientState.Failed)
            {
                string why = client.Error; bool multi = !solo; Leave(); if (multi) Go(Page.Multi); error = why; return;
            }
            if (solo && !starting && client.State == ClientState.Lobby) { starting = true; client.StartGame(); }
            if (client.State == ClientState.Running && match == null)
            {
                match = new GameObject("Partie").AddComponent<Match>(); match.Init(client, solo, cam); page = Page.Match;
            }
        }

        // ------------------------------------------------------------ Menüs
        void OnGUI()
        {
            if (page == Page.Match) { if (match != null && match.Hud != null) match.Hud.Draw(); return; }
            Ui.Begin();
            float cx = Ui.W / 2;
            GUI.Label(new Rect(cx - 400, 50, 800, 80), "GRENZMARK", Ui.Title); GUI.Label(new Rect(cx - 400, 128, 800, 24), "Siedeln · Aufsteigen · Marksteine halten", Ui.Center);
            if (error != "") Ui.Shadow(new Rect(cx - 400, 158, 800, 26), error, Ui.Center, new Color(1, .55f, .45f));
            switch (page)
            {
                case Page.Main: Main(cx); break;
                case Page.Solo: Solo(cx); break;
                case Page.Multi: Multi(cx); break;
                case Page.Lobby: Lobby(cx); break;
                case Page.Load: Load(cx); break;
                case Page.Options: { var r = Box(cx, 560, 420); DrawOptions(new Rect(r.x + 30, r.y + 20, 500, 330)); if (Ui.Btn(new Rect(cx - 100, r.yMax - 54, 200, 38), "Zurück")) Go(Page.Main); break; }
                case Page.Help: Hud.Help(() => Go(Page.Main)); break;
            }
        }
        static Rect Box(float cx, float w, float h) { var r = new Rect(cx - w / 2, 195, w, h); GUI.Box(r, GUIContent.none, Ui.Panel); return r; }
        void Main(float cx)
        {
            float y = 230; bool B(string s) { bool h = Ui.Btn(new Rect(cx - 150, y, 300, 46), s); y += 58; return h; }
            if (B("Einzelspiel")) { setup = Fresh(false); Go(Page.Solo); }
            if (B("Mehrspieler")) Go(Page.Multi);
            if (B("Spiel laden")) Go(Page.Load);
            if (B("Optionen")) Go(Page.Options);
            if (B("Steuerung und Regeln")) Go(Page.Help);
            if (B("Beenden")) Application.Quit();
            GUI.Label(new Rect(cx - 150, y + 10, 300, 20), "Version " + Application.version, Ui.Small);
        }

        /// <summary>Tabelle der vier Plätze. Gibt true zurück, wenn etwas geändert wurde.</summary>
        bool Slots(Rect r, GameSetup s, int mine, bool host, bool lobby)
        {
            bool changed = false;
            for (int i = 0; i < GameSetup.MaxPlayers; i++)
            {
                var p = s.Slots[i]; float y = r.y + i * 38;
                Ui.Rect(new Rect(r.x, y + 8, 18, 18), Util.Team(i));
                bool human = p.Type == SlotType.Human;
                if (i == mine || human && !host) GUI.Label(new Rect(r.x + 30, y + 7, 190, 30), (p.Name == "" ? Options.Name : p.Name) + (lobby && client.Ready[i] ? "  ✓" : ""), Ui.Text);
                else if (human) { GUI.Label(new Rect(r.x + 30, y + 7, 130, 30), p.Name + (client.Ready[i] ? "  ✓" : ""), Ui.Text); if (Ui.Btn(new Rect(r.x + 160, y + 2, 60, 32), "raus")) { p.Type = SlotType.Open; changed = true; } }
                else
                {
                    // Geschlossen, (Offen), Computer in drei Stärken
                    var opts = new List<string> { "geschlossen" }; if (lobby) opts.Add("offen"); foreach (var l in Levels) opts.Add("Computer (" + l + ")");
                    int ai = lobby ? 2 : 1, cur = p.Type == SlotType.Closed ? 0 : p.Type == SlotType.Open ? 1 : ai + p.AiLevel;
                    int n = Ui.Next(new Rect(r.x + 30, y + 2, 190, 32), opts.ToArray(), cur, host);
                    if (n != cur) { changed = true; p.Type = n == 0 ? SlotType.Closed : lobby && n == 1 ? SlotType.Open : SlotType.Ai; p.AiLevel = (byte)Mathf.Clamp(n - ai, 0, 2); p.Name = p.Type == SlotType.Ai ? "Computer " + (i + 1) : ""; }
                }
                if (p.Type == SlotType.Closed) continue;
                bool edit = i == mine || host && !human;
                int f = Ui.Next(new Rect(r.x + 230, y + 2, 150, 32), Defs.FactionNames, (int)p.Faction, edit); if (f != (int)p.Faction) { p.Faction = (Faction)f; changed = true; }
                int t = Ui.Next(new Rect(r.x + 390, y + 2, 90, 32), Teams, p.Team, edit || host); if (t != p.Team) { p.Team = (byte)t; changed = true; }
                GUI.Label(new Rect(r.x + 492, y + 2, 310, 40), Defs.FactionInfo[(int)p.Faction], Ui.Small);
            }
            float yy = r.y + 314;
            int m = Ui.Next(new Rect(r.x + 30, yy, 190, 34), Maps, (int)s.Map, host); if (m != (int)s.Map) { s.Map = (MapType)m; changed = true; }
            int li = Array.IndexOf(LimitValues, s.PointLimit), l2 = Ui.Next(new Rect(r.x + 230, yy, 250, 34), Limits, Mathf.Max(0, li), host); if (l2 != li && host && li >= 0) { s.PointLimit = LimitValues[l2]; changed = true; }
            if (Ui.Btn(new Rect(r.x + 492, yy, 200, 34), "Karte Nr. " + s.Seed % 100000, host)) { s.Seed = (uint)UnityEngine.Random.Range(1, int.MaxValue); changed = true; }
            return changed;
        }
        void Solo(float cx)
        {
            var r = Box(cx, 860, 490); GUI.Label(new Rect(r.x + 24, r.y + 14, 400, 30), "Einzelspiel", Ui.Head);
            Slots(new Rect(r.x + 24, r.y + 60, 810, 250), setup, 0, true, false);
            if (Ui.Btn(new Rect(r.x + 24, r.yMax - 60, 180, 42), "Zurück")) Go(Page.Main);
            if (Ui.Btn(new Rect(r.x + 230, r.yMax - 60, 250, 42), "Alle Plätze: Computer")) for (int i = 1; i < GameSetup.MaxPlayers; i++) if (setup.Slots[i].Type != SlotType.Ai) { setup.Slots[i].Type = SlotType.Ai; setup.Slots[i].Name = "Computer " + (i + 1); }
            if (Ui.Btn(new Rect(r.xMax - 234, r.yMax - 60, 210, 42), "Spiel starten")) StartSolo(setup);
        }
        void Multi(float cx)
        {
            var r = Box(cx, 860, 500); GUI.Label(new Rect(r.x + 24, r.y + 14, 400, 30), "Mehrspieler", Ui.Head);
            GUI.Label(new Rect(r.x + 24, r.y + 64, 120, 26), "Dein Name", Ui.Text); string n = GUI.TextField(new Rect(r.x + 150, r.y + 58, 240, 32), Options.Name, 20, Ui.Field); if (n != Options.Name) Options.Name = n;
            if (Ui.Btn(new Rect(r.x + 560, r.y + 56, 276, 38), "Freie Partie eröffnen")) { Host(); return; }
            GUI.Label(new Rect(r.x + 24, r.y + 112, 400, 26), "Partien im lokalen Netz", Ui.Text); float y = r.y + 142;
            if (browser == null || browser.Games.Count == 0) GUI.Label(new Rect(r.x + 24, y, 600, 26), "Suche läuft …", Ui.Small);
            else foreach (var g in browser.Games.ToArray())
                {
                    if (y > r.y + 330) break; GUI.Label(new Rect(r.x + 24, y + 6, 560, 26), $"{g.Name}  ({g.Host}, {g.Open} frei{(g.Running ? ", läuft – Einstieg möglich" : "")})", Ui.Text);
                    if (Ui.Btn(new Rect(r.x + 660, y, 176, 32), "Beitreten", g.Open > 0)) { Connect(g.Host, g.Port); return; }
                    y += 38;
                }
            GUI.Label(new Rect(r.x + 24, r.y + 380, 170, 26), "Adresse und Port", Ui.Text); joinHost = GUI.TextField(new Rect(r.x + 190, r.y + 374, 300, 32), joinHost, 80, Ui.Field); joinPort = GUI.TextField(new Rect(r.x + 500, r.y + 374, 90, 32), joinPort, 5, Ui.Field);
            if (Ui.Btn(new Rect(r.x + 660, r.y + 372, 176, 36), "Verbinden", joinHost.Trim() != ""))
            {
                if (!int.TryParse(joinPort, out int port) || port < 1 || port > 65535) error = "Ungültiger Port."; else { Options.LastHost = joinHost.Trim(); Connect(joinHost.Trim(), port); return; }
            }
            if (Ui.Btn(new Rect(r.x + 24, r.yMax - 60, 180, 42), "Zurück")) Go(Page.Main);
        }
        string addresses;
        string Addresses()
        {
            if (addresses != null) return addresses;
            var l = new List<string>();
            try { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up) foreach (var a in n.GetIPProperties().UnicastAddresses) if (a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address)) l.Add(a.Address.ToString()); }
            catch (NetworkInformationException) { }
            return addresses = l.Count == 0 ? "unbekannt" : string.Join(", ", l);
        }
        void Lobby(float cx)
        {
            var r = Box(cx, 860, 645);
            if (client == null || client.State == ClientState.Connecting || client.Setup == null || solo) { GUI.Label(new Rect(r.x, r.y + 200, r.width, 40), solo ? "Welt wird erzeugt …" : "Verbinde …", Ui.Center); if (Ui.Btn(new Rect(cx - 90, r.yMax - 60, 180, 42), "Abbrechen")) Leave(); return; }
            GUI.Label(new Rect(r.x + 24, r.y + 14, 500, 30), "Warteraum", Ui.Head);
            if (client.IsHost) GUI.Label(new Rect(r.x + 200, r.y + 20, 636, 24), $"Deine Adresse: {Addresses()}   Port {server.Port}", Ui.Small);
            var s = Copy(client.Setup);
            if (Slots(new Rect(r.x + 24, r.y + 60, 810, 250), s, client.Slot, client.IsHost, true))
            { if (client.IsHost) client.Configure(s); else client.SetSlot(s.Slots[client.Slot].Faction, s.Slots[client.Slot].Team); }
            float y = r.y + 418;
            for (int i = Mathf.Max(0, client.Chat.Count - 4); i < client.Chat.Count; i++) { var (sl, t) = client.Chat[i]; Ui.Shadow(new Rect(r.x + 24, y, 810, 22), (sl < 8 ? client.Setup.Slots[sl].Name + ": " : "") + t, Ui.Text, sl < 8 ? Util.Team(sl) : Ui.Gold); y += 22; }
            var e = Event.current; bool send = e.type == EventType.KeyDown && e.keyCode == KeyCode.Return && GUI.GetNameOfFocusedControl() == "lobbychat";
            GUI.SetNextControlName("lobbychat"); chat = GUI.TextField(new Rect(r.x + 24, r.y + 520, 640, 32), chat, 160, Ui.Field);
            if ((Ui.Btn(new Rect(r.x + 676, r.y + 520, 160, 32), "Senden") || send) && chat.Trim() != "") { client.Say(chat); chat = ""; }
            if (Ui.Btn(new Rect(r.x + 24, r.yMax - 60, 180, 42), "Verlassen")) { Leave(); return; }
            if (client.IsHost) { if (Ui.Btn(new Rect(r.xMax - 234, r.yMax - 60, 210, 42), "Spiel starten")) client.StartGame(); }
            else { bool rd = client.Ready[client.Slot]; if (Ui.Btn(new Rect(r.xMax - 234, r.yMax - 60, 210, 42), rd ? "Bereit ✓" : "Bereit melden")) client.SetReady(!rd); }
        }
        void Load(float cx)
        {
            var r = Box(cx, 620, 480); GUI.Label(new Rect(r.x + 24, r.y + 14, 400, 30), "Spiel laden", Ui.Head);
            if (saves.Length == 0) GUI.Label(new Rect(r.x + 24, r.y + 64, 500, 30), "Noch keine Spielstände vorhanden.", Ui.Text);
            scroll = GUI.BeginScrollView(new Rect(r.x + 24, r.y + 58, 572, 340), scroll, new Rect(0, 0, 545, saves.Length * 42));
            for (int i = 0; i < saves.Length; i++)
            {
                if (Ui.Btn(new Rect(0, i * 42, 420, 36), Path.GetFileNameWithoutExtension(saves[i]))) { LoadGame(saves[i]); break; }
                if (Ui.Btn(new Rect(430, i * 42, 110, 36), "Löschen")) { try { File.Delete(saves[i]); } catch (IOException x) { error = x.Message; } Go(Page.Load); break; }
            }
            GUI.EndScrollView();
            if (Ui.Btn(new Rect(r.x + 24, r.yMax - 60, 180, 42), "Zurück")) Go(Page.Main);
        }
        public static void DrawOptions(Rect r)
        {
            GUI.Label(new Rect(r.x, r.y, 300, 30), "Optionen", Ui.Head); float y = r.y + 48; Rect L() { var q = new Rect(r.x, y, r.width, 32); y += 46; return q; }
            Options.Volume = Ui.Slider(L(), "Lautstärke", Options.Volume, 0, 1); Options.UiScale = Mathf.Round(Ui.Slider(L(), $"Größe der Oberfläche ({Options.UiScale:0.00})", Options.UiScale, .75f, 1.25f) * 20) / 20; Options.Scroll = Ui.Slider(L(), "Kameratempo", Options.Scroll, .4f, 2);
            Options.Edge = Ui.Toggle(L(), "Kamera am Bildrand bewegen", Options.Edge); Options.Shadows = Ui.Toggle(L(), "Schatten", Options.Shadows);
            if (Ui.Btn(L(), Screen.fullScreen ? "Zum Fenstermodus" : "Zum Vollbild")) { if (Screen.fullScreen) Screen.SetResolution(1280, 720, FullScreenMode.Windowed); else { var d = Screen.currentResolution; Screen.SetResolution(d.width, d.height, FullScreenMode.FullScreenWindow); } }
            if (GUI.changed) Options.Apply();
        }
    }
}
