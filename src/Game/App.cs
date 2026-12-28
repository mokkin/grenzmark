using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Grenzmark.Net;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Einstiegspunkt (Wurzel von Main.tscn): verwaltet Menüs, Verbindung und Partie.</summary>
    sealed partial class App : Node3D
    {
        public static App I; public DirectionalLight3D Sun; public Godot.Environment Env;
        /// <summary>Probeläufe im Netz lassen die Menükulisse weg.</summary>
        public static bool Bare;
        /// <summary>Nur für Bilder: Partie ohne Bedienleiste.</summary>
        public static bool Clean;
        /// <summary>Aufsummierte Rechenzeit der Darstellung in Millisekunden, für den Probelauf.</summary>
        public static double ViewMs;
        public static float Now { get; private set; }
        public static Vector2 Size { get; private set; } = new Vector2(1280, 720);
        public static bool MouseInside { get; private set; }
        enum Page { Main, Solo, Multi, Lobby, Load, Options, Help, Match, Tapes }
        Page page; string error = "", joinHost, joinPort = Protocol.DefaultPort.ToString(), chat = "";
        GameClient client; public GameClient Client => client; public Match Match => match; LanBrowser browser; Match match; Camera3D cam; Ui.Canvas canvas; Backdrop scene; Prelude prelude; ImageTexture still; float veil = 1; bool solo, starting; float scroll;
        /// <summary>Ist das Vorspiel des Starts vorbei?</summary>
        public bool Staged { get; private set; }
        public Prelude Prelude => prelude;
        /// <summary>Geht das Startbild noch in die Landschaft über?</summary>
        public bool Veiled => still != null;
        /// <summary>Völkertafel: für welchen Platz sie offen ist (−1 = zu) und was darauf angeklickt wurde.</summary>
        int choosing = -1; (int slot, Faction folk)? picked; bool greeted;
        internal GameSetup Planned => setup; GameSetup setup = Fresh(false);
        static readonly string[] Maps = { "Flusstal", "Hochwald", "Heide", "Freiland", "Binnenmeer", "Küste", "Inseln" }, Teams = { "Team 1", "Team 2", "Team 3", "Team 4", "Team 5", "Team 6", "Team 7", "Team 8" }, Limits = { "nur Eroberung", "600 Punkte", "1000 Punkte", "2000 Punkte" };
        static readonly string[] MapInfos =
        {
            "Viele Gewässer gliedern das Land.", "Dichter Wald ringsum, Holz ist reichlich da.", "Offenes Land mit wenig Wald.", "Weites, offenes Land. Die reichsten Vorkommen liegen in der Mitte.",
            "Ein Meer in der Mitte, darin eine Insel. Der Gegner ist zu Lande und zu Wasser zu erreichen.", "Ein großes Festland, ringsum die See mit ihren Fischgründen.", "Jeder lebt auf seiner eigenen Insel. Ohne Schiffe erreicht man niemanden."
        };
        static readonly int[] LimitValues = { 0, 600, 1000, 2000 };

        public override void _Ready()
        {
            var german = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone(); german.NumberFormat.NumberDecimalSeparator = ","; System.Globalization.CultureInfo.CurrentCulture = german;     // „4,2 Felder“, auf jedem Rechner
            I = this; joinHost = Options.LastHost; Icons.Host = this; Icons.Clear();
            Fabrics.Prepare(); still = ImageTexture.CreateFromImage(Fabrics.Title()); AddChild(new Sound()); AddChild(new Music()); ModelCache.Prepare();
            cam = new Camera3D { Fov = 35, Near = .5f, Far = 260 }; AddChild(cam); cam.Current = true;
            Sun = Light(this, out Env);
            var layer = new CanvasLayer(); AddChild(layer);
            canvas = new Ui.Canvas { MouseFilter = Control.MouseFilterEnum.Ignore }; canvas.SetAnchorsPreset(Control.LayoutPreset.FullRect); layer.AddChild(canvas);
            GetWindow().MinSize = new Vector2I(960, 600); Sun.ShadowEnabled = Options.Shadows; Options.Apply(); GetViewport().Disable3D = true; AddChild(prelude = new Prelude(Options.Shadows));
            var args = OS.GetCmdlineUserArgs();
            string folder = null, part = "menue";
            foreach (var a in args) { if (a.StartsWith("--probelauf=")) folder = a.Substring(12); if (a.StartsWith("--abschnitt=")) part = a.Substring(12); }
            if (folder != null) AddChild(new SelfTest { Folder = folder, Part = part });
        }
        /// <summary>Warme Sonne und kühles Himmelslicht; gibt die Sonne zurück.</summary>
        public static DirectionalLight3D Light(Node parent) => Light(parent, out _);
        internal static DirectionalLight3D Light(Node parent, out Godot.Environment env)
        {
            var sun = new DirectionalLight3D { LightColor = new Color(1, .94f, .82f), LightEnergy = .7f, ShadowEnabled = true, ShadowOpacity = .92f, DirectionalShadowMaxDistance = 46, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal, ShadowBias = .04f, ShadowNormalBias = 1.2f, ShadowBlur = 1.3f, Rotation = new Vector3(-Mathf.DegToRad(47), -Mathf.DegToRad(80), 0) };
            parent.AddChild(sun);
            env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(.010f, .012f, .016f), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(.66f, .76f, .95f), AmbientLightEnergy = .37f, AdjustmentEnabled = true, AdjustmentContrast = 1f, AdjustmentSaturation = .9f, TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapExposure = Sky.Bright, TonemapWhite = 3.2f, GlowEnabled = Options.Detail > 1, GlowIntensity = .55f, GlowBloom = .03f, GlowHdrThreshold = .92f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Screen };
            // Schatten in Ecken, unter Dachtraufen, zwischen Halmen und Beinen
            env.SsaoEnabled = Options.Nooks; env.SsaoRadius = .45f; env.SsaoIntensity = 1.0f;
            // Unsichtbarer Himmel, der sich nur in Metall und Wasser spiegelt
            env.Sky = new Godot.Sky { RadianceSize = Godot.Sky.RadianceSizeEnum.Size64, SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new Color(.34f, .44f, .58f), SkyHorizonColor = new Color(.80f, .82f, .82f), GroundHorizonColor = new Color(.42f, .38f, .31f), GroundBottomColor = new Color(.14f, .13f, .10f), SunAngleMax = 24, SkyEnergyMultiplier = 1.1f } }; env.ReflectedLightSource = Godot.Environment.ReflectionSource.Sky;
            parent.AddChild(new WorldEnvironment { Environment = env });
            return sun;
        }
        public override void _Input(InputEvent e) => In.Feed(e);
        public override void _Notification(int what)
        {
            if (what == NotificationWMMouseEnter) MouseInside = true; else if (what == NotificationWMMouseExit) MouseInside = false;
        }
        public override void _ExitTree() { Shutdown(); Online.Part(1500); Showpiece.Clear(); ModelCache.Clear(); Icons.Clear(); Crowd.Clear(); Prelude.Clear(); }

        static GameSetup Fresh(bool lan)
        {
            var s = new GameSetup { Seed = (uint)System.Environment.TickCount, PointLimit = 0 };
            s.Slots[0] = new Slot { Type = SlotType.Human, Faction = Liked(Faction.Boehmen) };
            s.Slots[1] = lan ? new Slot { Type = SlotType.Open, Team = 1, Faction = Faction.Sachsen } : new Slot { Type = SlotType.Ai, Name = "Computer 2", Team = 1, Faction = GameSetup.Lot, AiLevel = (byte)Options.AiLevel };
            // Vorgabe: jeder gegen jeden, nur Eroberung; im Netz bleiben alle Plätze offen
            s.Map = MapType.Freiland;
            for (int i = 2; i < GameSetup.MaxPlayers; i++) s.Slots[i] = new Slot { Type = lan ? SlotType.Open : SlotType.Closed, Team = (byte)i, Faction = lan ? (Faction)(i % Defs.FactionNames.Length) : GameSetup.Lot };
            return s;
        }
        /// <summary>Im Hintergrund der Menüs liegt ein Dorf des eigenen Volkes; wer noch keins gewählt hat, sieht jedes Mal ein anderes.</summary>
        static Faction Village => Options.Folk is int f && f >= 0 && f < Defs.FactionNames.Length ? (Faction)f : (Faction)(chance % (uint)Defs.FactionNames.Length);
        static readonly uint chance = GD.Randi();
        /// <summary>Wessen Dorf gerade hinter dem Menü liegt.</summary>
        public Faction? Town => scene?.Folk;
        /// <summary>Das Volk, das zuletzt gewählt wurde.</summary>
        static Faction Liked(Faction other) { int f = Options.Folk; return f >= 0 && f < Defs.FactionNames.Length || f == (int)GameSetup.Lot ? (Faction)f : other; }
        static GameSetup Copy(GameSetup s) { var ms = new MemoryStream(); s.Write(new BinaryWriter(ms)); ms.Position = 0; return GameSetup.Read(new BinaryReader(ms)); }

        void Shutdown() { Inviting = false; StopTape(); client?.Dispose(); client = null; browser?.Dispose(); browser = null; }
        public void Leave()
        {
            match?.QueueFree(); match = null; Array.Clear(ModelCache.Raiding);
            Shutdown(); page = Page.Main; starting = false;
        }
        void Go(Page p)
        {
            page = p; error = ""; choosing = -1; picked = null;
            if (p == Page.Multi) { if (browser == null) browser = new LanBrowser(); } else { browser?.Dispose(); browser = null; }
            if (p == Page.Load || p == Page.Tapes) { shelf = Records.List(p == Page.Load); scroll = 0; }
        }

        // ------------------------------------------------------------ Spielstart
        internal void StartSolo(GameSetup s, SaveGame save = null)
        {
            GameServer own; try { own = save == null ? new GameServer(Copy(s), "", false, 0) : new GameServer(save, "", false, 0); }
            catch (SocketException e) { error = "Lokaler Server startet nicht: " + e.Message; return; }
            Join(new GameClient("127.0.0.1", own.Port, Options.Name, own.HostToken, save) { Server = own }, true, save);
        }
        /// <summary>Eröffnet eine Partie im Netz oder setzt dort eine gesicherte fort.</summary>
        internal void Host(SaveGame save = null)
        {
            GameServer own = null; string title = Options.Name + "s Partie"; foreach (int port in Protocol.Doors) try { own = save == null ? new GameServer(Fresh(true), title, true, port) : new GameServer(save, title, true, port); break; } catch (SocketException) { }
            if (own == null) { error = "Auf diesem Rechner ist kein Anschluss frei."; return; } Join(new GameClient("127.0.0.1", own.Port, Options.Name, own.HostToken, save) { Server = own }, false, save);
        }
        /// <param name="look">Nur zusehen.</param>
        internal void Connect(string host, int port, bool look = false) => Join(new GameClient(host, port, Options.Name) { Watch = look }, false);
        /// <summary>Von hier an läuft alles über diese Verbindung: Warteraum, Laden und Partie.</summary>
        void Join(GameClient c, bool alone, SaveGame save = null)
        {
            browser?.Dispose(); browser = null; client = c; c.Id = Options.Id; solo = alone; starting = false; page = Page.Lobby; error = copied = ""; choosing = -1; picked = null; greeted = false; loaded = save?.Turns.Count ?? 0; spoken.Clear(); if (save != null) spoken.AddRange(save.Lines);
        }

        /// <summary>Läuft die Partie auf diesem Rechner, und spielen andere mit?</summary>
        public bool Hosting => Server != null && !solo; GameServer Server => client?.Server;
        /// <summary>Sichert die laufende Partie. false, wenn das nicht geklappt hat.</summary>
        public bool SaveGame()
        {
            if (match == null || match.Watching || client.CatchingUp) return false;
            try
            {
                // Erst ganz schreiben, dann umbenennen: Ein halber Spielstand kommt so nie in die Liste
                string file = Records.Fresh(Records.Saves, ".gmsave"), draft = file + ".neu"; using (var f = File.Create(draft)) client.Save().Write(f); File.Move(draft, file); tape?.Saved();
                match.Note(solo ? "Spiel gespeichert." : "Partie gespeichert. Unter „Spiel laden“ geht sie weiter, auch wieder gemeinsam.", Colors.White); return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { match.Denied("Speichern fehlgeschlagen: " + e.Message); return false; }
        }

        public override void _Process(double delta)
        {
            Now += (float)delta; Size = GetViewport().GetVisibleRect().Size;
            Ui.Begin(Size);
            if (prelude != null && prelude.Step()) { Sun.ShadowEnabled = prelude.Shadows; prelude.QueueFree(); prelude = null; if (!Staged) { Staged = true; GetViewport().Disable3D = false; } Shade(Options.Shadows); }
            if (!Staged) { Overture(); canvas.QueueRedraw(); In.EndFrame(); return; }
            Network(delta);
            if (match != null) match.Frame((float)delta);
            // Eine Schattenstufe genau über dem sichtbaren Bereich: scharf und sparsam
            Sun.DirectionalShadowMaxDistance = match?.Rig == null ? 40 : match.Rig.Distance * 1.75f + 5;
            Sky.Apply(Sun, Env, match == null ? Sky.Evening : Options.Daytime && match.W != null ? .08f + match.W.Tick / (float)Sky.Day : Sky.Noon);
            Showpiece.Rest(); if (match == null && !Bare) { if (scene == null) { scene = new Backdrop { Cam = cam, Folk = Village }; AddChild(scene); } scene.Welcome(Village); scene.Turn((float)delta); } else if (match != null && scene != null) { scene.QueueFree(); scene = null; }
            if (veil > 0 && still != null) { if (Bare) veil = 0; else if (scene?.Standing == true) veil -= (float)Math.Min(delta, .15) / .9f; if (match != null || veil <= 0) { veil = 0; still = null; } else Still(Mathf.SmoothStep(0, 1, veil)); }
            Draw(); if (prelude != null) Ui.Shadow(new Rect(Ui.W / 2 - 300, Ui.H - 34, 600, 24), $"Grafik wird vorbereitet … {(int)(prelude.Share * 100)} %", Ui.Center, Ui.Gold);
            canvas.QueueRedraw(); In.EndFrame();
        }
        /// <summary>Schaltet die Schatten um. Beim ersten Mal übersetzt die Grafikkarte dafür andere Zeichenprogramme; bis das Vorspiel sie bereit hat, bleibt alles, wie es ist.</summary>
        public void Shade(bool on)
        {
            if (Sun.ShadowEnabled == on || prelude != null || !Staged) return; if (Prelude.Played(on)) Sun.ShadowEnabled = on; else AddChild(prelude = new Prelude(on));
        }
        /// <summary>Was beim Start zu sehen ist, bis das Titelbild steht.</summary>
        void Overture()
        {
            Still(1); float cx = Ui.W / 2, y = Ui.H - 118; Masthead(cx); var bar = new Rect(cx - 210, y, 420, 8); Ui.Fill_(new Rect(bar.x - 1, bar.y - 1, bar.width + 2, bar.height + 2), new Color(.45f, .36f, .20f)); Ui.Fill_(bar, new Color(.07f, .06f, .05f)); Ui.Fill_(new Rect(bar.x, bar.y, bar.width * prelude.Share, bar.height), Ui.Gold);
            Ui.Label(new Rect(cx - 300, y + 18, 600, 26), "Grafik wird vorbereitet …", Ui.Center); if (prelude.Slow) Ui.Label(new Rect(cx - 300, y + 42, 600, 24), "Das dauert nur beim ersten Start so lange.", Ui.Center, new Color(.80f, .76f, .68f));
        }
        /// <summary>Bild einer Burg, das beim Start steht und dann in die Landschaft dahinter übergeht; es füllt das Fenster, was übersteht, fällt weg.</summary>
        void Still(float show)
        {
            if (still == null) return; Vector2 size = still.GetSize(); float k = Mathf.Max(Ui.W / size.X, Ui.H / size.Y); size *= k; Ui.Image(new Rect((Ui.W - size.X) / 2, (Ui.H - size.Y) / 2, size.X, size.Y), still, new Color(1, 1, 1, show));
            Color none = new Color(.03f, .02f, .01f, 0); Ui.Fade(new Rect(0, 0, Ui.W, 230), none with { A = .62f * show }, none); Ui.Fade(new Rect(0, Ui.H - 260, Ui.W, 260), none, none with { A = .85f * show });
        }
        static void Masthead(float cx)
        {
            for (int i = 3; i >= 1; i--) Ui.Label(new Rect(cx - 400, 50 + i * 2, 800, 80), "GRENZMARK", Ui.Title, new Color(.12f, .07f, .03f, .75f)); Ui.Label(new Rect(cx - 400, 50, 800, 80), "GRENZMARK", Ui.Title); Ui.Shadow(new Rect(cx - 400, 130, 800, 24), "Siedeln · Aufsteigen · Marksteine halten", Ui.Center, new Color(1, .95f, .85f));
        }
        void Network(double delta)
        {
            browser?.Update();
            if (client == null) return;
            client.Update(delta);
            if (client.State == ClientState.Failed)
            {
                string why = client.Error; bool multi = !solo; if (match != null && !match.Watching && Worth && !client.World.Over && !match.P.Defeated) why += " Der Stand ist unter „Spiel laden“ gesichert."; Leave(); if (multi) Go(Page.Multi); error = why; return;
            }
            if (solo && !starting && client.State == ClientState.Lobby) { starting = true; client.StartGame(); }
            if (client.State == ClientState.Running && match == null)
            {
                Util.Tidy(); match = new Match(); AddChild(match); leaps = client.Leaps; match.Init(client, solo, cam); page = Page.Match; Inviting = false; if (client.Tape == null) Tape();
            }
            else if (match != null && client.Leaps != leaps) { leaps = client.Leaps; var old = match; match = new Match(); AddChild(match); match.Init(client, solo, cam, old); old.Retire(); if (client.Tape == null) Retape(); }
            Follow();
        }

        // ------------------------------------------------------------ Menüs
        void Draw()
        {
            if (page == Page.Match) { choosing = -1; if (match != null && match.Hud != null) match.Hud.Draw(); return; }
            float cx = Ui.W / 2; if (page != Page.Main) Ui.Fill_(new Rect(0, 0, Ui.W, Ui.H), new Color(.04f, .04f, .05f, .45f));
            Masthead(cx);
            if (error != "") Ui.Shadow(new Rect(cx - 400, 158, 800, 26), error, Ui.Center, new Color(1, .55f, .45f));
            Ui.Live = choosing < 0 && !Inviting; if (Ui.Live && page != Page.Main && page != Page.Lobby && In.Pressed(Key.Escape)) Go(Page.Main);
            switch (page)
            {
                case Page.Main: Main(cx); break;
                case Page.Solo: Solo(cx); break;
                case Page.Multi: Multi(cx); break;
                case Page.Lobby: Lobby(cx); break;
                case Page.Load: Load(cx); break;
                case Page.Tapes: Tapes(cx); break;
                case Page.Options: { var r = Box(cx, 560, 558); DrawOptions(new Rect(r.x + 30, r.y + 20, 500, 468)); if (Ui.Btn(new Rect(cx - 100, r.yMax - 54, 200, 38), "Zurück")) Go(Page.Main); break; }
                case Page.Help: Hud.Help(() => Go(Page.Main)); break;
            }
            if (choosing >= 0) Choose(); if (Inviting) { Ui.Live = true; InviteBoard(); }
        }
        /// <summary>Tafel zur Wahl eines Volkes über Einzelspiel und Warteraum.</summary>
        void Choose()
        {
            Ui.Live = true; var s = page == Page.Solo ? setup : page == Page.Lobby ? client?.Setup : null; if (s == null || In.Pressed(Key.Escape)) { choosing = -1; return; }
            Ui.Fill_(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, .6f)); float w = Mathf.Min(1180, Ui.W - 24); const float h = 716; var r = new Rect((Ui.W - w) / 2, (Ui.H - h) / 2, w, h); Ui.Panel(r); Ui.Label(new Rect(r.x + 26, r.y + 14, 700, 30), choosing == (solo || page == Page.Solo ? 0 : client.Slot) ? "Dein Volk" : "Volk für " + (s.Slots[choosing].Name == "" ? "Platz " + (choosing + 1) : s.Slots[choosing].Name), Ui.Head);
            var hit = Folks.Table(new Rect(r.x + 24, r.y + 56, w - 48, h - 56 - 68), choosing, s.Slots[choosing].Faction, true); if (hit is Faction f) { picked = (choosing, f); choosing = -1; } else if (Ui.Btn(new Rect(r.x + w / 2 - 90, r.yMax - 54, 180, 40), "Zurück")) choosing = -1;
        }
        static Rect Box(float cx, float w, float h) { var r = new Rect(cx - w / 2, 195, w, h); Ui.Panel(r); return r; }
        void Main(float cx)
        {
            float y = 230; Ui.Panel(new Rect(cx - 180, 205, 360, 440)); bool B(string s) { bool h = Ui.Btn(new Rect(cx - 150, y, 300, 46), s); y += 58; return h; }
            if (B("Einzelspiel")) { setup = Options.Raid ? Beset() : Fresh(false); other = null; Go(Page.Solo); }
            if (B("Mehrspieler")) Go(Page.Multi);
            if (B("Spiel laden")) Go(Page.Load);
            if (B("Wiederholungen")) Go(Page.Tapes);
            if (B("Optionen")) Go(Page.Options);
            if (B("Steuerung und Regeln")) Go(Page.Help);
            if (B("Beenden")) GetTree().Quit();
            Ui.Shadow(new Rect(cx - 150, y + 14, 300, 20), "Version " + ProjectSettings.GetSetting("application/config/version").AsString(), Ui.Small, Ui.Small.Color);
        }

        /// <summary>Tabelle der vier Plätze. Gibt true zurück, wenn etwas geändert wurde.</summary>
        bool Slots(Rect r, GameSetup s, int mine, bool host, bool lobby)
        {
            if (s.Raid) return Garrison(r, s, mine, host, lobby);
            bool changed = false; for (int i = 0; i < GameSetup.MaxPlayers; i++) changed |= Row(new Rect(r.x, r.y + i * 38, r.width, 38), i, s, mine, host, lobby, true);
            float yy = r.y + 314;
            var where = new Rect(r.x + 30, yy, 190, 34); int m = Ui.Next(where, Maps, (int)s.Map, host); if (m != (int)s.Map) { s.Map = (MapType)m; changed = true; }
            int li = Array.IndexOf(LimitValues, s.PointLimit), l2 = Ui.Next(new Rect(r.x + 230, yy, 250, 34), Limits, Mathf.Max(0, li), host); if (l2 != li && host && li >= 0) { s.PointLimit = LimitValues[l2]; changed = true; }
            if (Ui.Btn(new Rect(r.x + 492, yy, 200, 34), "Karte Nr. " + s.Seed % 100000, host)) { s.Seed = (uint)GD.RandRange(1, int.MaxValue); changed = true; }
            changed |= Strengths(new Rect(r.x + 30, yy + 42, 250, 34), s, host, "Alle Gegner: ", "Gegner: gemischt", "Gemischte Stufen: Jeder Gegner spielt mit der Stärke, die in seiner Zeile steht.", Skill.Infos);
            if (Ui.Btn(new Rect(r.x + 30, yy + 84, 250, 34), "Wunder und Reliquien: " + (s.Glory ? "an" : "aus"), host)) { s.Glory = !s.Glory; changed = true; }
            string glory = s.Glory ? "Auch wer ein Wunder sechs Minuten lang hält oder alle Reliquien acht Minuten lang hütet, gewinnt die Partie." : "Reliquien bringen nur Silber und gute Stimmung, Wunder lassen sich nicht bauen."; if (!lobby) Ui.Label(new Rect(r.x + 292, yy + 83, 510, 40), glory, Ui.Small);
            else
            {
                int e = Ui.Next(new Rect(r.x + 292, yy + 84, 250, 34), EyeNames, (int)eyes, host); if (e != (int)eyes) { eyes = Options.Eyes = (Eyes)e; changed = true; }
                Ui.Label(new Rect(r.x + 554, yy + 82, 256, 48), EyeInfos[(int)eyes], Ui.Small); Tell(new Rect(r.x + 30, yy + 84, 250, 34), glory);
            }
            Tell(where, MapInfos[(int)s.Map]); return changed;
        }
        /// <summary>Freie Partien im Netz: ob jemand zusehen darf und wie bald er alles sieht.</summary>
        Eyes eyes; static readonly string[] EyeNames = { "Zuschauer: keine", "Zuschauer: 2 Minuten später", "Zuschauer: sofort" }, EyeInfos = { "Niemand darf zusehen.", "Wer zusieht, sieht alles, aber erst zwei Minuten später.", "Wer zusieht, sieht alles sofort und könnte davon erzählen." };
        /// <summary>Erklärung über einem Feld, solange der Mauszeiger darauf steht.</summary>
        static void Tell(Rect where, string t) { if (!Ui.Hover(where)) return; float h = Ui.Height(t, Ui.Text, 340) + 18; var q = new Rect(where.x, where.y - h - 6, 360, h); Ui.Panel(q); Ui.Label(new Rect(q.x + 10, q.y + 8, 340, h), t, Ui.Text); }
        /// <summary>Stärke aller Computer auf einmal; einzeln geht es oben in der Zeile.</summary>
        static bool Strengths(Rect b, GameSetup s, bool host, string every, string mixed, string about, string[] infos)
        {
            bool changed = false; int all = -1, count = 0; foreach (var p in s.Slots) if (p.Type == SlotType.Ai) { all = count++ == 0 ? p.AiLevel : all == p.AiLevel ? all : -2; }
            int show = all >= 0 ? all : Options.AiLevel, pick = Ui.Next(b, Array.ConvertAll(Skill.Names, x => all == -2 ? mixed : every + x), show, host);
            if (pick != show) { Options.AiLevel = pick; foreach (var p in s.Slots) if (p.Type == SlotType.Ai) { p.AiLevel = (byte)pick; changed = true; } }
            Ui.Label(new Rect(b.x + 262, b.y - 1, 510, 40), all == -2 ? about : infos[show], Ui.Small); return changed;
        }
        /// <summary>Zeile eines Platzes: Farbe, Name oder Belegung, Volk und Team; im Überfallmodus gehören alle zusammen.</summary>
        bool Row(Rect r, int i, GameSetup s, int mine, bool host, bool lobby, bool teams)
        {
            bool changed = false; var p = s.Slots[i]; float y = r.y; Ui.Fill_(new Rect(r.x, y + 8, 18, 18), Util.Team(i));
            bool human = p.Type == SlotType.Human;
            // Im Warteraum unter dem Namen: wer bereit ist und wie weit weg er sitzt
            void Named(float w) { string far = !lobby ? "" : client.Pings[i] > 0 ? Distance(i) : "", state = !lobby ? "" : client.Ready[i] ? far == "" ? "bereit" : "bereit, " + far : far; Ui.Label(new Rect(r.x + 30, y + (state == "" ? 7 : 0), w, 22), Ui.Clip(p.Name == "" ? Options.Name : p.Name, Ui.Text, w - 6), Ui.Text); if (state != "") Ui.Label(new Rect(r.x + 30, y + 19, w + 60, 18), state, Ui.Small, client.Ready[i] ? Good : null); }
            if (i == mine || human && !host) Named(190);
            else if (human) { Named(130); if (Ui.Btn(new Rect(r.x + 160, y + 2, 60, 32), "raus")) { p.Type = SlotType.Open; changed = true; } }
            else
            {
                // Geschlossen, (Offen), Computer; daneben seine Stärke
                var opts = lobby ? new[] { "geschlossen", "offen", "Computer" } : new[] { "geschlossen", "Computer" }; bool ai = p.Type == SlotType.Ai; int cur = ai ? opts.Length - 1 : p.Type == SlotType.Open && lobby ? 1 : 0;
                int n = Ui.Next(new Rect(r.x + 30, y + 2, ai ? 94 : 190, 32), opts, cur, host); if (n != cur) { changed = true; if (n == opts.Length - 1) Computer(p, i); else { p.Type = n == 0 ? SlotType.Closed : SlotType.Open; p.Name = ""; } }
                else if (ai) { int l = Ui.Next(new Rect(r.x + 126, y + 2, 94, 32), Skill.Names, p.AiLevel, host); if (l != p.AiLevel) { p.AiLevel = (byte)l; changed = true; } }
            }
            if (p.Type == SlotType.Closed) return changed;
            bool edit = i == mine || host && !human;
            if (Folks.Button(new Rect(r.x + 230, y + 2, 150, 32), i, p.Faction, edit)) { choosing = i; Folks.Show(p.Faction); }
            if (edit && picked is (int at, Faction folk) && at == i) { picked = null; if (i == mine) Options.Folk = (int)folk; if (p.Faction != folk) { p.Faction = folk; changed = true; } }
            if (teams) { int t = Ui.Next(new Rect(r.x + 390, y + 2, 90, 32), Teams, p.Team, edit || host); if (t != p.Team) { p.Team = (byte)t; changed = true; } }
            Ui.Label(teams ? new Rect(r.x + 492, y + 2, 310, 40) : new Rect(r.x + 392, y + 2, 410, 40), Folks.Info(p.Faction), Ui.Small); return changed;
        }
        static void Computer(Slot p, int i) { p.Type = SlotType.Ai; p.AiLevel = (byte)Options.AiLevel; p.Name = "Computer " + (i + 1); p.Faction = GameSetup.Lot; }
        void Solo(float cx)
        {
            var r = Box(cx, 860, 572); Ui.Label(new Rect(r.x + 24, r.y + 14, 400, 30), "Einzelspiel", Ui.Head);
            int mode = setup.Raid ? 1 : 0, now = Ui.Choice(new Rect(r.xMax - 334, r.y + 13, 310, 34), Modes, mode); if (now != mode) { (setup, other) = (other ?? (now == 1 ? Beset() : Fresh(false)), setup); Options.Raid = now == 1; }
            Slots(new Rect(r.x + 24, r.y + 60, 810, 250), setup, 0, true, false);
            if (Ui.Btn(new Rect(r.x + 24, r.yMax - 60, 180, 42), "Zurück")) Go(Page.Main);
            if (Ui.Btn(new Rect(r.x + 230, r.yMax - 60, 250, 42), "Alle Plätze: Computer")) for (int i = 1; i < (setup.Raid ? GameSetup.MaxDefenders : GameSetup.MaxPlayers); i++) if (setup.Slots[i].Type != SlotType.Ai) Computer(setup.Slots[i], i);
            if (Ui.Btn(new Rect(r.xMax - 234, r.yMax - 60, 210, 42), "Spiel starten")) StartSolo(setup);
        }
        void Multi(float cx)
        {
            var r = Box(cx, 860, 554); Ui.Label(new Rect(r.x + 24, r.y + 14, 400, 30), "Mehrspieler", Ui.Head);
            Ui.Label(new Rect(r.x + 24, r.y + 64, 120, 26), "Dein Name", Ui.Text); string n = Ui.TextField(new Rect(r.x + 150, r.y + 58, 240, 32), "Options.Name", Options.Name, 20, out _, true); if (n != Options.Name) Options.Name = n;
            var peek = new Rect(r.x + 404, r.y + 57, 160, 34); onlooker = Ui.Toggle(peek, "Nur zusehen", onlooker); if (Ui.Btn(new Rect(r.x + 578, r.y + 56, 258, 36), "Partie eröffnen")) { Host(); return; }
            // Einladung aus dem Internet: Ein Klick holt sie aus der Zwischenablage, wer lieber tippt oder Strg+V drückt, kann auch das
            Ui.Label(new Rect(r.x + 24, r.y + 116, 120, 26), "Einladung", Ui.Text); invitation = Ui.TextField(new Rect(r.x + 150, r.y + 110, 490, 32), "invitation", invitation, 1500, out bool enter, true); bool some = invitation.Trim() != "";
            if (Ui.Btn(new Rect(r.x + 660, r.y + 108, 176, 36), some ? "Beitreten" : "Einfügen") || enter && some) { string s = some ? invitation : DisplayServer.ClipboardGet(); if (Accept(s)) { invitation = Net.Invite.Find(s).ToString(); return; } }
            Ui.Label(new Rect(r.x + 24, r.y + 166, 400, 26), "Partien im lokalen Netz", Ui.Text); float y = r.y + 196;
            if (browser?.Stranger is string odd) Ui.Label(new Rect(r.x + 226, r.y + 170, 610, 18), Ui.Clip("„" + odd, Ui.Small, 606, "“ läuft mit einer anderen Fassung des Spiels. Alle brauchen dieselbe."), Ui.Small, new Color(1, .75f, .5f));
            if (browser == null || browser.Games.Count == 0) Ui.Label(new Rect(r.x + 24, y, 600, 26), "Suche läuft …", Ui.Small);
            else foreach (var g in browser.Games.ToArray())
                {
                    if (y > r.y + 384) break; bool look = onlooker || g.Open == 0; Ui.Label(new Rect(r.x + 24, y + 6, 620, 26), Ui.Clip(g.Name, Ui.Text, 616, $"  ({g.Host}{(g.Waiting ? ", wird fortgesetzt" : g.Running ? ", läuft schon" : "")}, {(g.Open == 0 ? "kein Platz" : g.Open == 1 ? "ein Platz" : g.Open + " Plätze")} frei)"), Ui.Text);
                    if (Ui.Btn(new Rect(r.x + 660, y, 176, 32), look ? "Zusehen" : "Beitreten", !look || g.Eyes != Eyes.None)) { Connect(g.Host, g.Port, look); return; }
                    y += 38;
                }
            Ui.Label(new Rect(r.x + 24, r.y + 434, 170, 26), "Adresse und Port", Ui.Text); joinHost = Ui.TextField(new Rect(r.x + 190, r.y + 428, 300, 32), "joinHost", joinHost, 80, out _, true); joinPort = Ui.TextField(new Rect(r.x + 500, r.y + 428, 90, 32), "joinPort", joinPort, 5, out _, true);
            if (Ui.Btn(new Rect(r.x + 660, r.y + 426, 176, 36), "Verbinden", joinHost.Trim() != ""))
            {
                if (!int.TryParse(joinPort, out int port) || port < 1 || port > 65535) error = "Ungültiger Port."; else { Options.LastHost = joinHost.Trim(); Connect(joinHost.Trim(), port, onlooker); return; }
            }
            if (Ui.Btn(new Rect(r.x + 24, r.yMax - 60, 180, 42), "Zurück")) Go(Page.Main);
            Tell(peek, "Zusehen statt mitspielen: in den Partien der Liste, mit einer Einladung und über eine Adresse. Ob und wie bald Zuschauer etwas sehen, bestimmt der Gastgeber.");
        }
        /// <summary>Die wievielte Partie der Liste läuft unter diesem Port? -1: keine. Nur für Probeläufe.</summary>
        internal int Listed(int port) => browser?.Games.FindIndex(g => g.Port == port) ?? -1; internal string Odd => browser?.Stranger;
        bool onlooker; string addresses;
        /// <summary>Wo Gäste im eigenen Netz diese Partie finden.</summary>
        public string Whereabouts => Server == null ? "" : $"Im eigenen Netz: {Addresses()}   Port {Server.Port}";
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
            var r = Box(cx, 860, 692);
            if (client == null || client.State == ClientState.Connecting || client.Setup == null || solo) { if (Visit != null) Knocking(r); else Ui.Label(new Rect(r.x, r.y + 200, r.width, 40), solo ? "Welt wird erzeugt …" : "Verbinde …", Ui.Center); if (Ui.Btn(new Rect(cx - 90, r.yMax - 60, 180, 42), "Abbrechen")) Leave(); return; }
            Ui.Label(new Rect(r.x + 24, r.y + 14, 500, 30), "Warteraum", Ui.Head);
            bool guest = !client.IsHost, looks = client.Slot < 0; string foot = Whereabouts; if (client.Audience.Length > 0) foot += (foot == "" ? "" : "   ·   ") + "Es sehen zu: " + string.Join(", ", client.Audience); Ui.Label(new Rect(r.x + 24, r.y + 609, 810, 20), foot, Ui.Small);
            if (!guest) { if (Ui.Btn(new Rect(r.xMax - 264, r.y + 14, 240, 34), "Übers Internet einladen")) Invite(); } else if (!looks && (client.Setup.Raid || client.Eyes != Eyes.None) && Ui.Btn(new Rect(r.xMax - 204, r.y + 14, 180, 34), "Nur zusehen")) client.Switch(true);
            var s = Copy(client.Setup); eyes = client.Eyes; int mode = s.Raid ? 1 : 0; if (!client.IsHost) Ui.Label(new Rect(r.x + 200, r.y + 20, 390, 24), Modes[mode], Ui.Text, Ui.Gold); else if (Ui.Choice(new Rect(r.x + 200, r.y + 14, 310, 34), Modes, mode) is int now && now != mode) { Convene(s, now == 1); client.Configure(s); } if (!greeted && !looks) { greeted = true; var like = Liked(s.Slots[client.Slot].Faction); if (!client.IsHost && like != s.Slots[client.Slot].Faction) client.SetSlot(like, s.Slots[client.Slot].Team); }
            if (Slots(new Rect(r.x + 24, r.y + 60, 810, 250), s, client.Slot, client.IsHost, true))
            { if (client.IsHost) client.Configure(s, eyes); else client.SetSlot(s.Slots[client.Slot].Faction, s.Slots[client.Slot].Team); }
            float y = r.y + 500;
            for (int i = Mathf.Max(0, client.Chat.Count - 3); i < client.Chat.Count; i++) { Ui.Shadow(new Rect(r.x + 24, y, 810, 22), Spoken(client.Chat[i], q => client.Setup.Slots[q].Name, out var ink), Ui.Text, ink); y += 22; }
            chat = Ui.TextField(new Rect(r.x + 24, r.y + 574, 640, 32), "lobbychat", chat, 160, out bool send);
            if ((Ui.Btn(new Rect(r.x + 676, r.y + 574, 160, 32), "Senden") || send) && chat.Trim() != "") { client.Say(chat); chat = ""; }
            if (Ui.Btn(new Rect(r.x + 24, r.yMax - 60, 180, 42), "Verlassen")) { Leave(); return; }
            if (client.IsHost && Ui.Btn(new Rect(r.x + 230, r.yMax - 60, 250, 42), "Offene Plätze: Computer"))
            {
                // Computerplätze können Nachzügler später in der laufenden Partie übernehmen
                for (int i = 0; i < s.Slots.Length; i++) if (s.Slots[i].Type == SlotType.Open) Computer(s.Slots[i], i);
                client.Configure(s);
            }
            if (client.IsHost) { if (Ui.Btn(new Rect(r.xMax - 234, r.yMax - 60, 210, 42), "Spiel starten")) client.StartGame(); }
            else if (looks) { bool room = Array.Exists(client.Setup.Slots, p => p.Type == SlotType.Open); if (Ui.Btn(new Rect(r.xMax - 234, r.yMax - 60, 210, 42), "Mitspielen", room)) client.Switch(false); Ui.Label(new Rect(r.x + 230, r.yMax - 52, 380, 26), room ? "Du siehst nur zu." : "Du siehst zu. Zurzeit ist kein Platz frei.", Ui.Text); }
            else { bool rd = client.Ready[client.Slot]; if (Ui.Btn(new Rect(r.xMax - 234, r.yMax - 60, 210, 42), rd ? "Bereit – zurücknehmen" : "Bereit melden")) client.SetReady(!rd); }
        }
        /// <summary>Eine Nachricht, wie sie dasteht, mit Absender und Farbe.</summary>
        public static string Spoken((int slot, string text, int to, string name) c, Func<int, string> name, out Color ink)
        {
            if (c.slot < GameSetup.MaxPlayers) { ink = Util.Ink(c.slot); return name(c.slot) + (c.to == 1 ? " (Team): " : ": ") + c.text; }
            ink = c.slot == GameServer.Watcher ? new Color(.86f, .84f, .78f) : Ui.Gold; return c.name == "" ? c.text : c.name + " (Zuschauer): " + c.text;
        }
        public static void DrawOptions(Rect r)
        {
            Ui.Label(new Rect(r.x, r.y, 300, 30), "Optionen", Ui.Head); float y = r.y + 48; Rect L() { var q = new Rect(r.x, y, r.width, 32); y += 46; return q; }
            Options.Volume = Ui.Slider(L(), "Lautstärke", Options.Volume, 0, 1); var tune = L(); Options.Music = Ui.Slider(tune, Options.Music <= .001f ? "Musik (aus)" : "Musik", Options.Music, 0, 1); if (Music.I.Playing >= 0) Ui.Label(new Rect(tune.x + 250, tune.y + 23, tune.width - 250, 20), "Es spielt: " + Music.I.Title, Ui.Small); Options.UiScale = Mathf.Round(Ui.Slider(L(), $"Größe der Oberfläche ({Options.UiScale:0.00})", Options.UiScale, .75f, 1.25f) * 20) / 20; Options.Scroll = Ui.Slider(L(), "Kameratempo", Options.Scroll, .4f, 2);
            Options.Edge = Ui.Toggle(L(), "Kamera am Bildrand bewegen", Options.Edge); Options.Shadows = Ui.Toggle(L(), "Schatten", Options.Shadows); Options.Daytime = Ui.Toggle(L(), "Tag und Nacht", Options.Daytime);
            Options.Detail = Ui.Next(L(), new[] { "Grafik: niedrig (ohne Gras)", "Grafik: mittel", "Grafik: hoch" }, Options.Detail);
            bool full = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
            if (Ui.Btn(L(), full ? "Zum Fenstermodus" : "Zum Vollbild")) DisplayServer.WindowSetMode(full ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen);
            Options.Apply();
        }
    }
}
