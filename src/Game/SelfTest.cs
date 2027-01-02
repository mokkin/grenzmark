using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Probelauf mit echten Eingabeereignissen: Grenzmark -- --probelauf=ORDNER --abschnitt=menue|partie|spaet|gastgeber|gast|nachzuegler.</summary>
    sealed partial class SelfTest : Node
    {
        public string Folder, Part = "menue"; int bad;
        public override void _Ready() => _ = Guard();
        async Task Guard()
        {
            // Godot schreibt eine Ausnahme nur ins Protokoll und macht mit dem nächsten Bild weiter. Welche nie vorkommen dürfen, zählen hier als Fehler
            var slips = new System.Collections.Concurrent.ConcurrentDictionary<string, int>(); AppDomain.CurrentDomain.FirstChanceException += (_, e) =>
            {
                if (e.Exception is not (NullReferenceException or IndexOutOfRangeException or ArgumentOutOfRangeException or InvalidCastException or DivideByZeroException or System.Collections.Generic.KeyNotFoundException)) return;
                string at = "?"; foreach (var f in new System.Diagnostics.StackTrace(1).GetFrames()) if (f.GetMethod() is { DeclaringType: { FullName: string type } } q && type.StartsWith("Grenzmark")) { at = type + "." + q.Name; break; }
                slips.AddOrUpdate(e.Exception.GetType().Name + " in " + at, 1, (_, n) => n + 1);
            };
            try { await Run(); } catch (Exception e) { bad++; GD.PrintErr("FEHLER " + e); }
            if (Ui.Spills != null) foreach (string s in Ui.Spills) GD.Print("  Text ragt hinaus: " + s);
            foreach (var s in slips) { bad++; GD.Print($"  FEHLER  Ausnahme, {s.Value}-mal: {s.Key}"); }
            GD.Print(bad == 0 ? "PROBELAUF BESTANDEN" : "PROBELAUF: " + bad + " FEHLER"); GetTree().Quit(bad == 0 ? 0 : 1);
        }
        void Check(bool ok, string what) { GD.Print((ok ? "  ok      " : "  FEHLER  ") + what + $"  [{Time.GetTicksMsec() / 1000.0:0.0} s]"); if (!ok) bad++; }
        async Task Frames(int n) { for (int i = 0; i < n; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (Long && App.I.Match is { } m) foreach (var p in m.W.Players) if (p.Active && p.Name.Length < 20) p.Name = Called(p.Name); } }
        /// <summary>LANGE_NAMEN=1: Alle heißen so lang, wie es erlaubt ist. Passt dann noch alles in seine Felder?</summary>
        static bool Long = OS.GetEnvironment("LANGE_NAMEN") != ""; static string Called(string name) => Long ? (name + " Wommelsdorf-Hammerschmidt")[..20] : name;
        async Task<bool> Until(Func<bool> f, float sec) { float t = App.Now; while (!f()) { if (App.Now - t > sec) return false; await Frames(1); } return true; }
        /// <summary>Zeichnet nur für die Bilder; ohne Grafikkarte dauert jedes Bild sonst zu lange.</summary>
        bool lazy, early;
        /// <summary>NUR=a|b zeichnet nur Bilder, deren Name a oder b enthält; geprüft wird trotzdem alles.</summary>
        static readonly string[] wanted = OS.GetEnvironment("NUR") is { Length: > 0 } nur ? nur.Split('|', ',') : null;
        /// <summary>Soll dieses Bild entstehen? Ohne NUR alle.</summary>
        static bool Wants(string name) => wanted == null || Array.Exists(wanted, name.Contains);
        async Task Shot(string name, int settle = 3) { if (!Wants(name)) return; RenderingServer.RenderLoopEnabled = true; await Frames(settle); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(Folder + "/" + name + ".png"); GD.Print($"  Info: {name}: {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame) / 1000:0} Tsd. Dreiecke"); RenderingServer.RenderLoopEnabled = !lazy; }
        async Task Click(Vector2 p, MouseButton b = MouseButton.Left)
        {
            Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p }); await Frames(1);
            Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = true }); await Frames(2);
            Input.ParseInputEvent(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = false }); await Frames(2);
        }
        Task Gui(float x, float y) => Click(new Vector2(x, y) * Ui.Scale);
        async Task Tap(Key k, string text = "")
        {
            Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true, Unicode = text == "" ? 0 : text[0] }); await Frames(1);
            Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = false }); await Frames(1);
        }

        async Task Type(string s) { foreach (char c in s) await Tap(Key.None, c.ToString()); }
        Vector2 On(Entity e, float h = .45f) { var m = App.I.Match; m.Rig.Project(m.View.PosOf(e, m.Client.Alpha) + Vector3.Up * h, out var p); return p; }

        async Task Run()
        {
            if (Part != "spaet" && Part != "seefahrt" && Part != "schau" && Part != "nacht" && Part != "burg" && Part != "kiburg" && Part != "menue" && Part != "ufer" && Part != "turm" && Part != "mineure" && Part != "siedlung" && Part != "see" && Part != "wache" && Part != "posten" && Part != "gebiet") Options.Detail = 0; if (Part == "partie") Options.Shadows = false;     // Rechner ohne Grafikkarte zeichnen das Gras sehr langsam
            if (OS.GetEnvironment("DETAIL") is string de && de != "") { Options.Detail = de.ToInt(); Options.Shadows = true; }     // DETAIL=2 zeigt die Bilder so, wie sie voreingestellt sind
            if (Part != "tempo") Ui.Spills = new SortedSet<string>(); App.Bare = OS.GetEnvironment("KULISSE") == "" && (Film > 0 || Part.StartsWith("netz") || Part == "bemannen" || Part == "anschluss" || Part == "hilfeseiten" || Part == "anlauf" || Part == "ueberfallmenue" || Part == "ueberfall" || Part == "grossangriff" || Part == "ausgang" || Part == "bekehren" || Part == "glocke" || Part == "einladen" || Part == "eingeladen" || Part == "spaetgast" || Part == "absturz" || Part == "voelker" || Part == "voelkerwahl" || Part == "namen" || Part == "wiederholung" || Part == "formation" || Part == "kette" || Part == "hilfe" || Part == "bewegung" || Part == "seefahrt" || Part == "werft" || Part == "see" || Part == "seeschlacht" || Part == "ende" || Part == "gastgeber" || Part == "gast" || Part == "nachzuegler" || Part == "galerie" || Part == "symbole" || Part == "partie" || Part == "klang" || Part == "musik" || Part == "kampfklang" || Part == "burg" || Part == "kiburg" || Part == "sturm" || Part == "leitern" || Part == "land" || Part == "ufer" || Part == "turm" || Part == "mineure" || Part == "siedlung" || Part == "bau" || Part == "drehen" || Part == "wache" || Part == "posten" || Part == "gebiet" || Part == "seiten" || Part == "reliquien" || Part == "handel" || Part == "wunder"); lazy = Part == "menue" || Part == "partie" || Part == "nacht" || Part == "schau" || Part == "tempo" || App.Bare && Part != "galerie" && Part != "symbole" && Part != "bewegung" && Part != "werft";
            while (!App.I.Staged) { await Frames(1); if (Part == "anlauf" && App.I.Prelude is { Share: > .5f } && !early) { early = true; await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(Folder + "/00-vorspiel.png"); } }
            if (Film > 0) { Dark(true); await Frames(2); } var staged = Stored(); if (lazy) RenderingServer.RenderLoopEnabled = false; float begun = App.Now; await Until(() => !App.I.Veiled, 30); if (!App.Bare) GD.Print($"  Info: Titellandschaft steht nach {Time.GetTicksMsec() / 1000f:0.0} s, davon {App.Now - begun:0.0} s seit dem Vorspiel"); await Frames(10); float cx = Ui.W / 2;
            switch (Part)
            {
                case "galerie": await Gallery(); break;
                case "symbole": await Symbols(); break;
                case "bewegung": await Moves(); break;
                case "werft": await Shipyard(); break;
                case "see": await Sea(); break;
                case "seeschlacht": await Battle(); break;
                case "seefahrt": await Seamanship(); break;
                case "ende": await Aftermath(); break;
                case "menue": await Menus(cx); break;
                case "hilfeseiten": await Gui(cx, 253 + 58 * 5); for (int i = 0; i < 14; i++) { Hud.ShowTab(i); await Frames(4); if (i != Hud.FolkTab) await Shot($"hilfeseite-{i + 1}"); } break;
                case "anlauf": await Compiling(cx); break;
                case "tempo": await Start(cx); lazy = false; RenderingServer.RenderLoopEnabled = true; await Speed(); break;
                case "partie": await Start(cx); await Play(cx); break;
                case "spaet": await Start(cx); await Late(); break;
                case "klang": await Sounds(); break;
                case "musik": await MusicCheck(cx); break;
                case "kampfklang": await Start(cx); await BattleSound(); break;
                case "schau": case "nacht": await Start(cx); await Scene(Part == "nacht"); break;
                case "burg": case "sturm": case "leitern": await Start(cx); await CastleScene(); break;
                case "ufer": await Start(cx); await Shore(); break;
                case "gefecht": await Start(cx); await Clash(); break;
                case "land": await Views(); break;
                case "turm": await Start(cx); await SiegeScene(false); break;
                case "mineure": await Start(cx); await SiegeScene(true); break;
                case "siedlung": await Start(cx); await Town(); break;
                case "bau": await Start(cx); await Sites(); break;
                case "drehen": await Start(cx); await Turning(); break;
                case "wache": await Start(cx); await Watchmen(); break;
                case "posten": case "gebiet": await Start(cx); await Posts(Part == "gebiet"); break;
                case "anschluss": await Start(cx); await Links(); break;
                case "bemannen": await Start(cx); await Manning(); break;
                case "formation": case "kette": await Start(cx); await Drilling(); break;
                case "hilfe": await Allies(); await Drilling(); break;
                case "voelker": await Folks(); break;
                case "voelkerwahl": await Choosing(cx); break;
                case "wiederholung": await Tapes(cx); break;
                case "absturz": await Crash(cx); break;
                case "reliquien": case "handel": case "wunder": await Start(cx); await GloryScene(); break;
                case "seiten": await Start(cx); await Sides(); break;
                case "kiburg": await AiCastle(); break;
                case "ueberfallmenue": await RaidMenu(cx); break;
                case "ueberfall": await Onslaught(); break;
                case "grossangriff": await GreatAssault(); break;
                case "ausgang": await Outcome(); break;
                case "bekehren": await Start(cx); await Conversion(); break;
                case "glocke": await Start(cx); await Tocsin(); break;
                case "netzspiel": await Together(cx); break;
                case "netzabriss": await Reunion(cx); break;
                case "netzgast": await Guest(); break;
                case "netzzuschauer": await Onlooker(cx); break;
                case "namen": await LongNames(); break;
                case "gastgeber": case "gast": case "nachzuegler": case "einladen": case "eingeladen": case "spaetgast": await Online(cx); break;
                default: Check(false, "unbekannter Abschnitt " + Part); break;
            }
            // Was das Vorspiel vergessen hat, lässt später das Bild stocken
            var late = Stored(); late.ExceptWith(staged); if (late.Count > 0 && staged.Count > 0) GD.Print("  Info: Grafik erst im Lauf übersetzt: " + string.Join(", ", late));
        }
        /// <summary>Aufgeben, „Weiter zusehen“ anklicken: Die Partie muss sichtbar weiterlaufen.</summary>
        async Task Aftermath()
        {
            var s = new GameSetup { Seed = 5, Map = MapType.Heide, PointLimit = 0, Glory = true }; for (int i = 0; i < GameSetup.MaxPlayers; i++) s.Slots[i] = new Slot { Type = SlotType.Closed, Team = (byte)i }; s.Slots[0] = new Slot { Type = SlotType.Human }; s.Slots[1] = new Slot { Type = SlotType.Ai, Name = "Computer 2", Team = 1 };
            App.I.StartSolo(s); Check(await Until(() => App.I.Match != null, 20), "Partie gegen einen Computergegner gestartet"); var m = App.I.Match; var w = m.W; await Frames(10); await Until(() => w.Tick > 100, 20);
            // Rückfrage: aus dem Menü, mit Nein, mit Esc, beim Aufgeben
            float mx = Ui.W / 2, my = Ui.H / 2; Vector2 Row(int i) => new Vector2(mx, my - 190 + 62 + 20 + 50 * i); async Task Hit(Vector2 p) { await Gui(p.X, p.Y); await Frames(3); }
            // Pause: Sie gilt weiter, solange Menü oder Steuerung offen sind, und danach so, wie sie war
            async Task Still(string what) { await Frames(4); int at = w.Tick; await Frames(40); Check(m.Client.Paused && w.Tick == at, what); }
            await Tap(Key.Escape); await Hit(Row(3)); Check(m.Hud.ShowHelp, "Menü, dann Steuerung"); await Still("die Partie steht, solange die Steuerung offen ist"); await Shot("e0-steuerung"); await Tap(Key.Escape); Check(!m.Hud.ShowHelp && m.Hud.Modal, "Schließen führt zurück ins Pausenmenü"); await Still("und sie steht weiter"); await Hit(Row(0)); int on = w.Tick; Check(!m.Hud.Modal && await Until(() => w.Tick > on + 10, 10), "„Weiterspielen“ setzt sie fort");
            await Tap(Key.P); await Tap(Key.Escape); await Hit(Row(3)); await Still("mit P angehalten: steht auch in der Steuerung"); await Tap(Key.Escape); await Tap(Key.Escape); Check(!m.Hud.Modal, "zweimal Esc schließt alles"); await Still("und die Pause gilt noch"); await Tap(Key.P); on = w.Tick; Check(await Until(() => w.Tick > on + 10, 10), "P hebt sie wieder auf");
            await Tap(Key.F1); await Still("F1 hält ebenfalls an"); await Tap(Key.F1); on = w.Tick; Check(!m.Hud.Modal && await Until(() => w.Tick > on + 10, 10), "und gibt die Partie wieder frei");
            await Tap(Key.Escape); await Hit(Row(5)); Check(App.I.Match == m && m.Hud.Modal && m.Client.Paused, "„Zum Hauptmenü“ fragt erst nach"); await Shot("e0-rueckfrage"); await Hit(new Vector2(mx - 205, my + 64)); Check(App.I.Match == m && !m.Hud.Modal && !m.Client.Paused, "„Nein“: Die Partie läuft weiter");
            await Tap(Key.Escape); await Hit(Row(5)); await Tap(Key.Escape); await Frames(3); Check(App.I.Match == m && !m.Hud.Modal && !m.Client.Paused, "Esc in der Rückfrage: ebenso"); await Tap(Key.Escape); await Hit(Row(4)); await Shot("e0-aufgeben"); await Hit(new Vector2(mx - 112, my + 64)); await Frames(10); Check(!m.Hud.Modal && !m.P.Defeated, "auch „Aufgeben“ fragt nach");
            await Tap(Key.Escape); Check(m.Hud.Modal && m.Client.Paused, "Esc öffnet das Menü und hält die Partie an"); m.Client.Issue(new Command { Type = Cmd.Resign }); await Tap(Key.Escape); Check(await Until(() => m.Hud.ShowEnd && w.Over, 10), "Aufgeben führt zur Niederlage"); await Frames(5); await Shot("e1-niederlage");
            float cx = Ui.W / 2, cy = Ui.H / 2; await Gui(cx - 380 + 130 + 115, cy + 270 - 40); Check(await Until(() => !m.Hud.ShowEnd && !m.Hud.Modal, 3), "„Weiter zusehen“ schließt das Fenster");
            int t0 = w.Tick, walked = 0; void Count() { foreach (var u in w.Units) if (u.Moving) walked++; } m.Client.Ticked += Count; m.Client.Speed = 3; await Until(() => w.Tick > t0 + 200, 20); m.Client.Ticked -= Count; m.Client.Speed = 1; var hall = w.Buildings.Find(b => b.Owner == 1 && b.Kind == Kind.Hall);
            Check(w.Tick > t0 + 200 && walked > 200 && m.View.Shown(hall), $"die Partie läuft weiter: {w.Tick - t0} Takte, {walked} Schritte des Gegners, seine Siedlung ist zu sehen"); m.Rig.JumpTo(hall.X * Util.F, hall.Y * Util.F); await Frames(6); await Shot("e2-zusehen");
            await Tap(Key.F5); await Frames(5); Check(m.Log.Exists(l => l.Item1.Contains("gespeichert")), "auch danach lässt sich speichern"); await Tap(Key.Escape); await Hit(Row(5)); await Shot("e3-nach-der-niederlage"); await Hit(new Vector2(mx + 112, my + 64)); await Frames(5); Check(App.I.Match == null, "„Ja, beenden“ führt ins Hauptmenü");
        }
        /// <summary>Vier gegen vier, alle mit dem längsten erlaubten Namen: Ansage, Liste der Seiten, Hilfe für Verbündete, Endtafel. Nichts darf über sein Feld ragen.</summary>
        async Task LongNames()
        {
            Long = true; var s = new GameSetup { Seed = 5, Map = MapType.Heide, PointLimit = 0 }; for (int i = 0; i < GameSetup.MaxPlayers; i++) s.Slots[i] = new Slot { Type = i == 0 ? SlotType.Human : SlotType.Ai, Name = "Computer " + (i + 1), Team = (byte)(i / 4), AiLevel = 0, Faction = (Faction)i };
            async Task Move(float x, float y) { var at = new Vector2(x, y) * Ui.Scale; Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at }); await Frames(4); }
            await Move(Ui.W / 2, Ui.H / 2); App.I.StartSolo(s); Check(await Until(() => App.I.Match != null, 30), "vier gegen vier gestartet"); var m = App.I.Match; var w = m.W; await Until(() => w.Tick > 40, 20); await Shot("i0-ansage");
            await Move(60, 56); await Shot("i1-seiten"); await Move(Ui.W / 2, Ui.H / 2);
            var hall = w.Buildings.Find(b => b.Owner == m.Me && b.Kind == Kind.Hall); m.P.Era = 3; Entity market = null; for (int d = 5; d < 16 && market == null; d++) for (int k = -d; k <= d && market == null; k++) if (w.CanPlace(m.Me, Kind.Market, hall.TX + k, hall.TY + d)) market = w.AddBuilding(Kind.Market, m.Me, hall.TX + k, hall.TY + d, true);
            m.Selection.Clear(); m.Selection.Add(market); await Frames(4); await Tap(Key.B); Check(m.Hud.ShowAid, "Hilfe für drei Verbündete"); await Frames(3); await Shot("i2-hilfe"); await Tap(Key.Escape);
            for (int i = 4; i < GameSetup.MaxPlayers; i++) w.Execute(new Command { Type = Cmd.Resign, Player = (byte)i }); Check(await Until(() => w.Over && m.Hud.ShowEnd, 20), "gewonnen, vier Namen in einem Satz"); await Frames(4); await Shot("i3-sieg"); Check(Ui.Spills.Count == 0, "kein Text ragt über sein Feld");
        }
        /// <summary>Misst die Zeit je Bild mit verschiedenen Einstellungen.</summary>
        async Task Speed()
        {
            await Frames(3); var env = App.I.Env;
            // NUR=hoch|mittel misst nur diese Stufen
            async Task M(string name, Action set) { set(); if (!Wants(name)) return; await Frames(2); ulong t = Time.GetTicksUsec(); await Frames(3); GD.Print($"  Info: {name,-34} {(Time.GetTicksUsec() - t) / 3000.0,8:0.0} ms je Bild, {Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)} Dreiecke, {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} Zeichenaufrufe"); }
            static string Ram() => $"Arbeitsspeicher {System.Environment.WorkingSet / 1e6:0} MB, davon {GC.GetTotalMemory(false) / 1e6:0} MB verwaltet ({GC.GetGCMemoryInfo().TotalCommittedBytes / 1e6:0} MB belegt)";
            GD.Print($"  Info: Grafikspeicher {Performance.GetMonitor(Performance.Monitor.RenderBufferMemUsed) / 1e6:0} MB Netze, {Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed) / 1e6:0} MB Bilder; {Ram()}, Engine {OS.GetStaticMemoryUsage() / 1e6:0} MB");
            void Fine(int d) { Options.Detail = d; Options.Apply(); }
            await M("hoch", () => Fine(2)); await M("hoch, ohne weiche Eckschatten", () => env.SsaoEnabled = false); await M("hoch, auch ohne Überstrahlung", () => env.GlowEnabled = false); await M("mittel", () => Fine(1)); await M("niedrig", () => Fine(0)); await M("niedrig, ohne Schatten", () => App.I.Sun.ShadowEnabled = false);
            await M("nur Oberfläche", () => App.I.Match.View.Visible = false); App.I.Match.View.Visible = true;
            // ANTEILE=1: wie viele Dreiecke auf welche Gruppe entfallen (samt Schatten und Tiefe)
            if (OS.GetEnvironment("ANTEILE") != "")
            {
                Options.Detail = 2; App.I.Sun.ShadowEnabled = true; Options.Apply(); var groups = new System.Collections.Generic.SortedDictionary<string, System.Collections.Generic.List<GeometryInstance3D>>();
                void Walk(Node n, string g) { if (n is Crowd) g = "Figuren"; else if (n is Landscape) g = "Landschaft"; else if (n is Critters) g = "Kleintiere"; if (n is GeometryInstance3D q && q.Visible) { string k = n is MultiMeshInstance3D { Multimesh: { } mm } && g == "Welt" ? "Bäume und Fundstellen" : g == "Welt" ? "Häuser" : g; if (!groups.TryGetValue(k, out var l)) groups[k] = l = new(); l.Add(q); } foreach (var c in n.GetChildren()) Walk(c, g); }
                foreach (float far in new[] { 12f, 24f, 40f })
                {
                    App.I.Match.Rig.Zoom(far); await Frames(3); groups.Clear(); Walk(App.I.Match.View, "Welt"); double all = Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame); string s = "";
                    foreach (var g in groups) { g.Value.RemoveAll(q => !IsInstanceValid(q)); foreach (var q in g.Value) q.Visible = false; await Frames(2); s += $", {g.Key} {(all - Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame)) / 1000:0}"; foreach (var q in g.Value) if (IsInstanceValid(q)) q.Visible = true; }
                    GD.Print($"  Info: Abstand {far}: {all / 1000:0} Tausend Dreiecke{s}");
                }
            }
            Check(true, "Messung beendet");
        }
        /// <summary>Alle Modelle aus der Nähe, unabhängig von einer Partie.</summary>
        /// <summary>Alle Symbole der Befehlsleiste auf zwei Tafeln; jedes muss sein Feld ordentlich füllen.</summary>
        async Task Symbols()
        {
            async Task Sheet(string name, int cols, System.Collections.Generic.List<(string name, Func<Texture2D> get)> set)
            {
                const int S = 160, G = 12; int rows = (set.Count + cols - 1) / cols, thin = 0; string bad = ""; var sheet = Image.CreateEmpty(G + cols * (S + G), G + rows * (S + G), false, Image.Format.Rgba8); sheet.Fill(new Color(.13f, .1f, .08f)); var all = new System.Collections.Generic.List<Texture2D>(); foreach (var e in set) all.Add(e.get());
                await Frames(6); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                for (int i = 0; i < set.Count; i++)
                {
                    var im = all[i].GetImage(); im.Convert(Image.Format.Rgba8); var px = im.GetData(); int on = 0, left = S, right = 0, top = S, low = 0; for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) if (px[(y * S + x) * 4 + 3] > 40) { on++; left = Math.Min(left, x); right = Math.Max(right, x); top = Math.Min(top, y); low = Math.Max(low, y); }
                    if (on < S * S * .07f || Math.Max(right - left, low - top) < S * .85f) { thin++; bad += " " + set[i].name; }
                    var at = new Vector2I(G + i % cols * (S + G), G + i / cols * (S + G)); sheet.FillRect(new Rect2I(at, new Vector2I(S, S)), new Color(.33f, .25f, .18f)); sheet.BlendRect(im, new Rect2I(0, 0, S, S), at);
                }
                sheet.SavePng(Folder + "/" + name + ".png"); Check(thin == 0, $"{name}: {set.Count} Symbole füllen ihr Feld{bad}");
            }
            var l = new System.Collections.Generic.List<(string, Func<Texture2D>)>(); foreach (Tech t in Enum.GetValues(typeof(Tech))) if (t != Tech.None) l.Add((t.ToString(), () => Icons.Of(t, (int)t % 8))); await Sheet("y1-forschungen", 8, l);
            l.Clear(); foreach (Kind k in Enum.GetValues(typeof(Kind))) if (k != Kind.None && k != Kind.Marker && !k.Scenery()) l.Add((k.ToString(), () => Icons.Get(k, k.Beast() ? -1 : (int)k % 8, Faction.Boehmen))); await Sheet("y2-arten", 12, l);
        }
        /// <summary>Licht einer Prüftafel: wie im Spiel zur Stunde STUNDE (sonst Mittag), davor heller Dunst als Hintergrund.</summary>
        static void Daylight(Node vp) { var sun = App.Light(vp, out var env); Sky.Apply(sun, env, OS.GetEnvironment("STUNDE") is string h && h != "" ? h.ToFloat() : Sky.Noon); env.BackgroundColor = new Color(.42f, .47f, .52f); }
        async Task Gallery()
        {
            var vp = new SubViewport { Size = new Vector2I(1600, 900), OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always }; AddChild(vp);
            var cam = new Camera3D { Fov = 30 }; vp.AddChild(cam); cam.Current = true; Daylight(vp);
            var crowd = new Crowd(); vp.AddChild(crowd); var root = new Node3D(); vp.AddChild(root); var lit = Util.Lit(); var leaf = Util.Shaded("foliage");
            async Task Take(string name, Vector3 look, float dist, float pitch, System.Collections.Generic.List<(Kind k, int owner, Faction f, int v, float x, float z, float yaw)> set, Action more = null)
            {
                if (name != "tafel" && !Wants(name)) return; foreach (var c in root.GetChildren()) c.QueueFree();
                var ground = new Art.MeshData(); ground.At(0, -.1f, 0).Box(40, .1f, 40, new Art.Rgb(0x86A552, Art.Mat.Grass)); root.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(ground), MaterialOverride = lit });
                foreach (var (k, o, f, v, x, z, yaw) in set) if (ModelCache.Get(k, o, f, v).Source.Rig != null) crowd.Draw(ModelCache.Get(k, o, f, v), new Transform3D(Basis.FromEuler(Util.Yaw(yaw)), Util.At(x, 0, z)), Until(k, k == Kind.Lord ? v : v + 3, 1 + v, (a, t) => { a.Job = (Art.Models.Job)(v % 4); a.Bridge = v == 1 ? 1 : 0; })); else { var n = new Node3D { Position = Util.At(x, 0, z), Rotation = Util.Yaw(yaw) }; root.AddChild(n); ModelCache.Spawn(ModelCache.Get(k, o, f, v), n, k == Kind.Tree || k == Kind.Berries ? leaf : Defs.Get(k).Tilled ? Util.Grown(k) : lit); if (k == Kind.Pitch && OS.GetEnvironment("BRAND") != "") n.AddChild(Blazes.Pool(v, (int)(x * 7) + 50, lit)); }
                // VOEGEL=1: Möwen und Gänse in verschiedenen Lagen des Flügelschlags, davor Hühner, Enten und Falter
                if (OS.GetEnvironment("VOEGEL") != "")
                {
                    void Part(Art.MeshData d, Transform3D at) => root.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(d), MaterialOverride = lit, Transform = at });
                    for (int g = 0; g < 8; g++)
                    {
                        bool gull = g < 4; float beat = new[] { .20f, .55f, -.35f, .12f }[g % 4], tip = new[] { -.30f, .15f, -.60f, -.25f }[g % 4], root_ = gull ? .016f : .030f, arm_ = gull ? .115f : .157f; var body = new Transform3D(Basis.FromEuler(Util.Yaw(new[] { 180, 150, 90, 20 }[g % 4])), Util.At((g - 3.5f) * .8f, .75f, 0));
                        Part(gull ? Art.Models.GullBody() : Art.Models.GooseBody(), body); foreach (int side in new[] { 1, -1 }) { var arm = body * new Transform3D(new Basis(Vector3.Back, beat * side), new Vector3(root_ * side, gull ? .012f : .020f, 0)); Part(gull ? Art.Models.GullWing(0, side) : Art.Models.GooseWing(0, side), arm); Part(gull ? Art.Models.GullWing(1, side) : Art.Models.GooseWing(1, side), arm * new Transform3D(new Basis(Vector3.Back, tip * side), new Vector3(arm_ * side, 0, 0))); }
                    }
                    for (int g = 0; g < 5; g++) foreach (int k in new[] { 0, 1 }) Part(g < 3 ? Art.Models.Hen(g) : Art.Models.Duck(g - 3), new Transform3D(Basis.FromEuler(Util.Yaw(k == 0 ? 110 : 215)), Util.At((g - 2) * .55f + k * .27f, .01f, -.9f)));
                    foreach (int side in new[] { 1, -1 }) Part(Art.Models.Moth(), new Transform3D(side > 0 ? new Basis(Vector3.Back, .5f) : new Basis(Vector3.Up, Mathf.Pi) * new Basis(Vector3.Back, .5f), Util.At(1.6f, .1f, -.9f)));
                }
                int tris = 0; foreach (var e in set) foreach (var me in ModelCache.Get(e.k, e.owner, e.f, e.v).Meshes) tris += me.SurfaceGetArrayIndexLen(0) / 3; GD.Print($"  Info: {name} {tris / set.Count} Dreiecke je Modell"); crowd.Flush(); more?.Invoke();
                // NAH=x,y,z,Abstand[,Neigung[,Drehung]] holt einen Punkt des Aufbaus heran, mehrere durch Strichpunkt getrennt
                float turn = 0; int shot = 0; var views = OS.GetEnvironment("NAH") is string near && near != "" ? near.Split(';') : new[] { "" };
                foreach (var one in views)
                {
                    if (one.Split(',') is { Length: >= 4 } q) { look = new Vector3(q[0].ToFloat(), q[1].ToFloat(), q[2].ToFloat()); dist = q[3].ToFloat(); if (q.Length > 4) pitch = Mathf.DegToRad(q[4].ToFloat()); if (q.Length > 5) turn = Mathf.DegToRad(q[5].ToFloat()); }
                    cam.Position = look + new Vector3(Mathf.Cos(pitch) * Mathf.Sin(turn), Mathf.Sin(pitch), Mathf.Cos(pitch) * Mathf.Cos(turn)) * dist; cam.LookAt(look); await Frames(shot == 0 ? 4 : 2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); vp.GetTexture().GetImage().SavePng(Folder + "/" + name + (shot++ > 0 ? "-" + shot : "") + ".png");
                }
            }
            var l = new System.Collections.Generic.List<(Kind, int, Faction, int, float, float, float)>(); int i = 0;
            // TAFEL=Art:Spielart:Besitzer:Drehung;… stellt beliebige Modelle im Abstand WEITE nebeneinander
            if (OS.GetEnvironment("TAFEL") is string wish && wish != "")
            {
                var list = wish.Split(';'); float step = OS.GetEnvironment("WEITE") is string wide && wide != "" ? wide.ToFloat() : .8f; foreach (var one in list) { var q = one.Split(':'); int v = q.Length > 1 ? q[1].ToInt() : 0; var k = Enum.Parse<Kind>(q[0]); l.Add((k, q.Length > 2 ? q[2].ToInt() : i % 8, k == Kind.Lord ? (Faction)Math.Min(v, 8) : q.Length > 4 ? (Faction)q[4].ToInt() : Faction.Boehmen, v, (i++ - (list.Length - 1) * .5f) * step, 0, q.Length > 3 ? q[3].ToFloat() : 172)); }
                await Take("tafel", new Vector3(0, .42f, 0), step * list.Length * .92f + 1, .2f, l); return;
            }
            foreach (var k in new[] { Kind.Settler, Kind.Spearman, Kind.Swordsman, Kind.Archer, Kind.Healer, Kind.Thresher, Kind.Hammerer, Kind.Harpooner, Kind.Stalker, Kind.Axeman, Kind.Berserker, Kind.Janissary }) l.Add((k, i % 8, Faction.Boehmen, i, -4.4f + .8f * i++, 0, 165 + 8 * (i % 3)));
            await Take("g1-fusstruppen", new Vector3(0, .42f, 0), 8.8f, .22f, l);
            l.Clear(); for (i = 0; i < 10; i++) l.Add((Kind.Lord, i % 8, (Faction)Math.Min(i, 8), i, -3.6f + .8f * i, 0, 172 + 6 * (i % 3))); await Take("g45-burgherren", new Vector3(0, .5f, 0), 7.6f, .2f, l); foreach (var one in l.ToArray()) { l.Remove(one); l.Add((one.Item1, one.Item2, one.Item3, one.Item4, one.Item5, one.Item6, one.Item7 + 180)); } await Take("g46-burgherren-hinten", new Vector3(0, .5f, 0), 7.6f, .35f, l);
            l.Clear(); i = 0; foreach (var k in new[] { Kind.Scout, Kind.Rider, Kind.HorseArcher, Kind.Cataphract, Kind.Ram, Kind.Catapult }) l.Add((k, i, Faction.Boehmen, i, -3.6f + 1.45f * i++, 0, 140));
            await Take("g2-reiter", new Vector3(0, .6f, 0), 7.6f, .3f, l);
            l.Clear(); for (i = 0; i < 9; i++) { l.Add((Kind.Hall, i % 8, (Faction)i, 0, (i % 3 - 1) * 5f, 4.6f - 4.8f * (i / 3), 200)); }
            await Take("g3-hallen", new Vector3(0, .6f, .3f), 28, .66f, l);
            // Wachtürme und Festen aller Völker in der Mauer: in der Linie, in der Ecke, an Tor und Bastion
            void Bond(Kind k, int f, float x, float z, long ties) { var n = new Node3D { Position = Util.At(x, 0, z) }; root.AddChild(n); ModelCache.Spawn(ModelCache.Joint(k, (Faction)f, ties), n, lit); } const long InLine = 1 | 1 << 2 | 4 << 8, Nook = 1 | 1 << 6 | 6 << 8, Flank = 2 | 3 << 2 | 4 << 8, Ward = 1 << 4 | 1 << 12, Brace = 1 | 1 << 14;
            l.Clear(); for (i = 0; i < 9; i++) { float x = (i % 3 - 1) * 4.2f, z = 3.6f - 3.6f * (i / 3); l.Add((Kind.Tower, i % 8, (Faction)i, 1, x, z, 180)); l.Add((Kind.Wall, -1, 0, 3, x - 1, z, 0)); l.Add((Kind.Wall, -1, 0, 259, x + 1, z, 0)); } await Take("g60-tuerme", new Vector3(0, .9f, 0), 24, .62f, l, () => { for (int q = 0; q < 9; q++) Bond(Kind.Tower, q, (q % 3 - 1) * 4.2f, 3.6f - 3.6f * (q / 3), InLine); });
            l.Clear(); for (i = 0; i < 9; i++) { float x = (i % 3 - 1) * 4.2f, z = 3.6f - 3.6f * (i / 3); l.Add((Kind.Tower, i % 8, (Faction)i, 1, x, z, 135)); l.Add((Kind.Wall, -1, 0, 3, x + 1, z, 0)); l.Add((Kind.Wall, -1, 0, 268, x, z - 1, 0)); } await Take("g61-ecken", new Vector3(0, .9f, 0), 24, .62f, l, () => { for (int q = 0; q < 9; q++) Bond(Kind.Tower, q, (q % 3 - 1) * 4.2f, 3.6f - 3.6f * (q / 3), Nook); });
            l.Clear(); for (i = 0; i < 3; i++) { float x = (i - 1) * 5.2f; l.Add((Kind.Tower, i * 3, (Faction)(i * 4), 1, x, 0, 180)); l.Add((Kind.Bastion, i * 3, (Faction)(i * 4), 3, x - 1.5f, -.5f, 0)); l.Add((Kind.Gate, i * 3, (Faction)(i * 4), 3, x + 1, 0, 0)); } await Take("g62-tor-bastion", new Vector3(0, .9f, 0), 15, .55f, l, () => { for (int q = 0; q < 3; q++) Bond(Kind.Tower, q * 4, (q - 1) * 5.2f, 0, Flank); });
            for (int page = 0; page < 3; page++) { int p0 = page * 3; l.Clear(); for (i = 0; i < 3; i++) { float x = (i - 1) * 6.4f; l.Add((Kind.Fortress, i * 2, (Faction)(p0 + i), 0, x, 0, 180)); l.Add((Kind.Wall, -1, 0, 3, x - 2.5f, i == 1 ? 1.5f : .5f, 0)); l.Add((Kind.Wall, -1, 0, 259, x + 2.5f, i == 1 ? -1.5f : .5f, 0)); } await Take("g63-festen-" + page, new Vector3(0, 1.1f, 0), 19, .6f, l, () => { for (int q = 0; q < 3; q++) Bond(Kind.Fortress, p0 + q, (q - 1) * 6.4f, 0, q == 1 ? Brace : Ward); }); }
            // Alle Gebäude eines der drei jüngsten Völker
            for (int folk = 6; folk < 9; folk++)
            {
                l.Clear(); i = 0; foreach (var k in new[] { Kind.Hall, Kind.Barracks, Kind.Stable, Kind.Workshop, Kind.Range, Kind.Market, Kind.Tavern, Kind.Fortress, Kind.Hut, Kind.Depot, Kind.Mill, Kind.Bakery, Kind.Brewery, Kind.Smithy, Kind.Tower, Kind.Hut }) { l.Add((k, folk - 6, (Faction)folk, i, i < 8 ? (i % 4 - 1.5f) * 4.1f : (i - 11.5f) * 2.1f, i < 4 ? -3.6f : i < 8 ? .4f : 3.6f, i < 8 ? 200 : 190)); i++; }
                await Take("g3" + (folk - 5) + "-" + new[] { "franken", "wikinger", "osmanen" }[folk - 6], new Vector3(0, .7f, 0), 27, .62f, l);
            }
            l.Clear(); i = 0; foreach (var k in new[] { Kind.Barracks, Kind.Range, Kind.Stable, Kind.Workshop, Kind.Market, Kind.Smithy, Kind.Hut, Kind.Depot }) { l.Add((k, 2, Faction.Boehmen, 1, (i % 4 - 1.5f) * 3.7f, i < 4 ? 2.1f : -1.9f, 200)); i++; }
            await Take("g4-gebaeude", new Vector3(0, .5f, 0), 21, .62f, l);
            l.Clear(); for (i = 0; i < 9; i++) l.Add((Kind.Hut, i % 8, (Faction)i, i, (i - 4) * 2.15f, 1.8f, 200)); l.Add((Kind.Tower, 1, Faction.Byzantiner, 0, -5, -1, 180)); l.Add((Kind.Field, 0, Faction.Boehmen, 0, 1.6f, -1, 180)); l.Add((Kind.Marker, 4, Faction.Boehmen, 0, 4, -1, 180));
            await Take("g5-klein", new Vector3(0, .5f, .2f), 21, .5f, l);
            l.Clear(); for (i = 0; i < 9; i++) l.Add((Kind.Tree, -1, Faction.Boehmen, i, (i - 4) * 1.15f, .8f, 0)); for (i = 0; i < 2; i++) { l.Add((Kind.Berries, -1, Faction.Boehmen, i, -3 + i * 1.1f, -1, 0)); l.Add((Kind.StoneRock, -1, Faction.Boehmen, i, -.6f + i * 1.1f, -1, 0)); l.Add((Kind.SilverRock, -1, Faction.Boehmen, i, 1.8f + i * 1.1f, -1, 0)); }
            await Take("g6-natur", new Vector3(0, .7f, 0), 11, .35f, l);
            l.Clear(); for (i = 0; i < 4; i++) l.Add((Kind.SilverRock, -1, Faction.Boehmen, i, (i - 1.5f) * 1.15f, 0, 0)); for (i = 0; i < 4; i++) l.Add((Kind.StoneRock, -1, Faction.Boehmen, i, (i - 1.5f) * 1.15f, 1.2f, 0)); await Take("g7-silber", new Vector3(0, .15f, .4f), 5.2f, .55f, l);
            l.Clear(); i = 0; foreach (var (k, v) in new[] { (Kind.Sheep, 0), (Kind.Sheep, 1), (Kind.Sheep, 4), (Kind.Deer, 0), (Kind.Deer, 1), (Kind.Deer, 2), (Kind.Boar, 0), (Kind.Boar, 1) }) l.Add((k, -1, Faction.Boehmen, v, -2.5f + .72f * i++, 0, 115)); await Take("g8-tiere", new Vector3(0, .35f, 0), 5.4f, .22f, l);
            l.Clear(); i = 0; foreach (var k in new[] { Kind.Crossbow, Kind.Lancer, Kind.BoltThrower, Kind.Cannon, Kind.Rider, Kind.Catapult }) l.Add((k, i % 2, Faction.Boehmen, i, -3.4f + new[] { 0, 1.15f, 2.6f, 4.15f, 5.6f, 6.9f }[i++], 0, 140)); await Take("g9-neue-truppen", new Vector3(0, .6f, 0), 7f, .3f, l);
            l.Clear(); l.Add((Kind.Fortress, 1, Faction.Boehmen, 0, -4.4f, 0, 200)); l.Add((Kind.Fortress, 0, Faction.Sachsen, 0, .4f, 0, 200)); l.Add((Kind.Fortress, 3, Faction.Byzantiner, 0, 5.2f, 0, 200)); await Take("g10-feste", new Vector3(.4f, 1.3f, 0), 17, .5f, l);
            l.Clear(); for (i = 0; i < 6; i++) l.Add((Kind.Abbey, i, (Faction)i, 0, (i % 3 - 1) * 3.6f, (i / 3) * -4.0f + 1.4f, i == 1 ? 215 : 180)); await Take("g26-kloster", new Vector3(0, .8f, -.4f), 17, .62f, l);
            l.Clear(); for (i = 0; i < 3; i++) { l.Add((Kind.Abbey, i, (Faction)(i + 6), 0, (i - 1) * 3.7f, 1.6f, 180)); l.Add((Kind.Abbey, i, (Faction)(i + 6), 0, (i - 1) * 3.7f, -2.4f, 20)); } await Take("g34-kloster", new Vector3(0, .8f, -.4f), 17, .62f, l);
            // Hafen von vorn, dazu Werkstatt, Schießplatz und Kaserne von hinten
            l.Clear(); for (i = 0; i < 3; i++) { l.Add((Kind.Harbor, i, (Faction)(i + 6), 0, (i - 1) * 4.6f, 2.2f, 180)); l.Add((Kind.Workshop, i, (Faction)(i + 6), 0, (i - 1) * 4.6f - 1.1f, -1.6f, 20)); l.Add((Kind.Range, i, (Faction)(i + 6), 0, (i - 1) * 4.6f + 1.2f, -1.6f, 20)); } await Take("g35-hafen", new Vector3(0, .6f, -.4f), 17, .62f, l);
            l.Clear(); l.Add((Kind.Relic, -1, 0, 0, -.8f, 0, 180)); l.Add((Kind.Relic, -1, 0, 4, .6f, 0, 210)); await Take("g27-schrein", new Vector3(0, .4f, 0), 3.6f, .4f, l);
            l.Clear(); l.Add((Kind.TradeCart, 0, 0, 0, -1.3f, 0, 250)); l.Add((Kind.TradeCart, 1, 0, 1, 1.4f, .3f, 60)); l.Add((Kind.TradeCart, 2, 0, 2, .2f, -2.2f, 180)); await Take("g28-karren", new Vector3(0, .5f, -.4f), 6.2f, .42f, l);
            for (i = 0; i < 9; i++) { l.Clear(); l.Add((Kind.Wonder, i % 8, (Faction)i, 0, -3.2f, 0, 180)); l.Add((Kind.Wonder, i % 8, (Faction)i, 0, 3.4f, 0, 38)); await Take((i < 6 ? "g2" + i : "g4" + i) + "-wunder", new Vector3(0, 1.75f, .3f), 17, .46f, l); }
            l.Clear(); i = 0; foreach (var k in new[] { Kind.Smithy, Kind.Workshop, Kind.Depot }) l.Add((k, i, (Faction)i, 0, (i++ - 1) * 3.2f, 0, 180)); await Take("g12-handwerk", new Vector3(0, .6f, 0), 9.5f, .5f, l);
            l.Clear(); i = 0; foreach (var k in new[] { Kind.Barracks, Kind.Market, Kind.Stable }) l.Add((k, i + 3, (Faction)i, 0, (i++ - 1) * 3.3f, 0, 180)); await Take("g13-hof", new Vector3(0, .6f, 0), 9.5f, .5f, l);
            l.Clear(); for (i = 0; i < 3; i++) l.Add((Kind.Hut, i, (Faction)i, i, (i - 1) * 2.4f, 0, 20)); await Take("g14-huetten", new Vector3(0, .5f, 0), 6.6f, .5f, l);
            l.Clear(); foreach (var (k, o, v, x, yaw) in new[] { (Kind.SiegeTower, 1, 0, -2.6f, 150f), (Kind.SiegeTower, 0, 1, -.6f, 110f), (Kind.SiegeTower, 4, 2, 1.3f, -25f), (Kind.Tunnel, 1, 0, 2.7f, 15f), (Kind.Sapper, 1, 0, 3.5f, 160f), (Kind.Sapper, 0, 1, 4.1f, 200f), (Kind.Swordsman, 1, 1, -3.6f, 170f) }) l.Add((k, o, Faction.Boehmen, v, x, 0, yaw)); await Take("g15-belagerung", new Vector3(.3f, 1.2f, 0), 10.2f, .3f, l);
            l.Clear(); for (i = 0; i < 3; i++) l.Add((Kind.Sapper, i, Faction.Boehmen, i, -1.4f + .75f * i, 0, new[] { 160f, 100, 10 }[i])); l.Add((Kind.Tunnel, 1, Faction.Boehmen, 0, 1f, 0, 20)); l.Add((Kind.Tunnel, 0, Faction.Boehmen, 0, 2.1f, 0, 200)); await Take("g16-mineure", new Vector3(.3f, .4f, 0), 4.2f, .35f, l);
            l.Clear(); i = 0; foreach (var k in new[] { Kind.Field, Kind.Wheat, Kind.Hopyard }) l.Add((k, i, Faction.Boehmen, i, (i++ - 1) * 2.3f, 0, 180)); await Take("g17-felder", new Vector3(0, .3f, 0), 7.4f, .62f, l);
            l.Clear(); i = 0; foreach (var k in new[] { Kind.Mill, Kind.Bakery, Kind.Brewery }) l.Add((k, i, new[] { Faction.Boehmen, Faction.Sachsen, Faction.Normannen }[i], 0, (i++ - 1) * 2.6f, 0, 180)); await Take("g18-werkstaetten", new Vector3(0, .8f, 0), 8.4f, .45f, l);
            l.Clear(); l.Add((Kind.Tavern, 0, Faction.Boehmen, 0, -1.9f, 0, 180)); l.Add((Kind.Tavern, 3, Faction.Byzantiner, 0, 1.9f, 0, 180)); await Take("g19-schenke", new Vector3(0, .7f, 0), 8.2f, .5f, l);
            if (!Wants("g11")) return; var many = new Node3D(); vp.AddChild(many); foreach (var c in root.GetChildren()) c.QueueFree(); var gd = new Art.MeshData(); gd.At(0, -.1f, 0).Box(40, .1f, 40, new Art.Rgb(0x86A552, Art.Mat.Grass)); many.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(gd), MaterialOverride = lit }); int ix = 0; crowd.Flush();
            void One(Art.MeshData d, float x, float yaw = 60) { many.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(d), MaterialOverride = lit, Position = new Vector3(x, 0, 0), Rotation = Util.Yaw(yaw) }); ix++; }
            for (i = 0; i < 3; i++) One(Art.Models.Hen(i), -1.35f + .22f * i, 100 + 30 * i); for (i = 0; i < 2; i++) One(Art.Models.Duck(i), -.6f + .28f * i); One(Art.Models.Stump(), .15f); for (i = 0; i < 4; i++) crowd.Draw(ModelCache.Get(Kind.Settler, i, Faction.Boehmen, i), new Transform3D(Basis.FromEuler(Util.Yaw(200)), new Vector3(.7f + .5f * i, 0, 0)), Until(Kind.Settler, i, 1, (a, t) => { a.Loaded = true; a.Job = (Art.Models.Job)(i + 3); }), false, i); crowd.Flush();
            One(Art.Models.Pebbles(), .3f); for (i = 0; i < 3; i++) One(Art.Models.Skerry(i), -3 + 1.3f * i);
            foreach (var (name, eye, at) in new[] { ("g11-kleines", new Vector3(.2f, .75f, 2.6f), new Vector3(.2f, .2f, 0)), ("g11-stumpf", new Vector3(.2f, .75f, .75f), new Vector3(.2f, .05f, 0)), ("g11-brandung", new Vector3(-1.7f, 1.3f, 2.4f), new Vector3(-1.7f, .1f, 0)) }) { cam.Position = eye; cam.LookAt(at); await Frames(4); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); vp.GetTexture().GetImage().SavePng(Folder + $"/{name}.png"); }
        }
        async Task Menus(float cx)
        {
            await Shot("01-hauptmenue");
            Check(Options.Suits("llvmpipe (LLVM 20.1.2, 256 bits)") == 0 && Options.Suits("Intel(R) UHD Graphics 620") == 1 && Options.Suits("ANGLE (AMD, AMD Radeon(TM) Graphics Direct3D11 vs_5_0 ps_5_0, D3D11)") == 1 && Options.Suits("AMD Radeon Vega 8 Graphics (raven, LLVM 15.0.7)") == 1 && Options.Suits("NVIDIA GeForce GTX 1060/PCIe/SSE2") == 2 && Options.Suits("AMD Radeon RX 6600 (navi23, LLVM 17.0.6)") == 2 && Options.Suits("Intel(R) Arc(TM) A750 Graphics") == 2 && Options.Suits("Radeon RX Vega 64") == 2 && Options.Suits("AMD Radeon(TM) RX Vega 11 Graphics") == 1 && Options.Suits("AMD Custom GPU 0405 (radeonsi, vangogh, LLVM 17.0.6)") == 1, "Grafikstufe richtet sich nach der Karte");
            await Gui(cx, 253 + 58 * 5); await Shot("02-hilfe"); for (int i = 1; i < 14; i++) { if (!Wants("02-hilfe" + (i + 1))) continue; await Gui(cx + Hud.TabAt(i), Ui.H / 2 - 295); await Frames(4); if (i == Hud.FolkTab) await Until(() => Showpiece.Show(Faction.Boehmen, 0) >= 1, 15); await Shot("02-hilfe" + (i + 1)); } await Gui(cx, Ui.H / 2 + 370 - 33);
            await Gui(cx, 253 + 58 * 4); await Shot("03-optionen"); await Gui(cx, 195 + 558 - 35);
            await Gui(cx, 253 + 58); await Shot("04-mehrspieler"); await Gui(cx - 430 + 114, 195 + 554 - 40);
            await Gui(cx, 253); await Shot("05-einzelspiel"); await Gui(cx - 430 + 24 + 300, 195 + 60 + 18); await Frames(3); await Until(() => Showpiece.Show(Faction.Boehmen, 0) >= 1, 15); await Shot("05-voelkerwahl"); var tile = Tile(7); await Gui(tile.X, tile.Y); Check(await Until(() => Options.Folk == 7 && App.I.Town == Faction.Wikinger, 60), "Wikinger gewählt: Im Hintergrund steht nun ihr Dorf"); async Task Flip(int n) { for (int i = 0; i < n; i++) await Gui(cx - 430 + 150, 195 + 60 + 314 + 17); } await Flip(3); await Shot("05-seekarte"); await Flip(4); await Gui(cx - 430 + 150, 195 + 60 + 314 + 84 + 17); await Shot("05-ohne-wunder"); await Gui(cx - 430 + 114, 195 + 572 - 40);
            await Gui(cx, 253 + 58 * 2); await Shot("06-laden-leer"); await Gui(cx - 450 + 114, 195 + 646 - 40); await Gui(cx, 253 + 58 * 3); await Shot("06-wiederholungen-leer"); await Tap(Key.Escape); await Frames(3); await Shot("07-wikingerdorf");
        }
        async Task Start(float cx)
        {
            // Eine Partie mit Siegpunkten; sonst gilt die Vorgabe. SAAT=n nimmt immer dieselbe Karte, „bau“ tut das von selbst: Sonst kann ein Computer nebenan auf den Bauplatz pflügen
            await Gui(cx, 253); if (OS.GetEnvironment("SAAT") is { Length: > 0 } seed) App.I.Planned.Seed = uint.Parse(seed); else if (Part == "bau") App.I.Planned.Seed = 5; await Gui(cx - 430 + 355, 195 + 572 - 40); if (Part == "partie") { await Press("nur Eroberung"); await Press("600 Punkte"); } await Gui(cx + 430 - 130, 195 + 572 - 40);
            Check(await Until(() => App.I.Match != null, 20) && App.I.Match.W.Setup.PointLimit == (Part == "partie" ? 1000 : 0), "Einzelspiel mit sieben Computergegnern gestartet");
        }
        async Task Play(float cx)
        {
            var m = App.I.Match; var w = m.W; await Frames(20);
            var s = w.Units.Find(u => u.Owner == m.Me && u.Kind == Kind.Settler);
            await Click(On(s)); Check(m.Selection.Count == 1 && m.Selection[0] == s, "Klick wählt den Siedler");
            Entity node = null; float nd = 1e9f;
            foreach (var n in w.Nodes) if (n.Kind == Kind.Berries) { float d = new Vector2(n.X - s.X, n.Y - s.Y).Length(); if (d < nd) { nd = d; node = n; } }
            await Click(On(node, .25f), MouseButton.Right); Check(await Until(() => s.Order == Order.Gather && s.Carry == Res.Food, 5), "Rechtsklick auf Beeren: Siedler sammelt");
            await Tap(Key.Q); Check(m.Placing == Kind.Hut, "Taste Q wählt die Hütte");
            var hall = w.Buildings.Find(b => b.Owner == m.Me); bool placed = false;
            for (int r = 4; r < 9 && !placed; r++) for (int d = -r; d <= r && !placed; d++)
                {
                    if (!w.CanPlace(m.Me, Kind.Hut, hall.TX + d, hall.TY + 1 - r)) continue;
                    m.Rig.Project(Util.At(hall.TX + d + 1, 0, hall.TY + 1 - r + 1), out var p); if (p.Y > (Ui.H - 260) * Ui.Scale || p.Y < 60 || p.X < 60) continue;
                    Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p }); await Shot("07-bauplatz"); await Click(p); placed = true;
                }
            Check(await Until(() => w.Buildings.Exists(b => b.Owner == m.Me && b.Kind == Kind.Hut), 5), "Hütte wird gebaut");
            await Click(On(hall, 1)); Check(m.Selection.Count == 1 && m.Selection[0] == hall, "Klick wählt die Markthalle");
            await Tap(Key.Q); Check(await Until(() => hall.Queue.Count > 0, 5), "Siedler in Ausbildung"); await Shot("08-markthalle");
            Vector2 lo = new Vector2(70, 70), hi = new Vector2(Ui.W - 70, Ui.H - 260) * Ui.Scale;
            Input.ParseInputEvent(new InputEventMouseButton { Position = lo, ButtonIndex = MouseButton.Left, Pressed = true }); await Frames(2);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = hi, GlobalPosition = hi }); await Frames(2);
            Input.ParseInputEvent(new InputEventMouseButton { Position = hi, ButtonIndex = MouseButton.Left, Pressed = false }); await Frames(2);
            Check(m.Selection.Count >= 3 && m.Selection.TrueForAll(e => e.IsUnit && e.Owner == m.Me), "Rahmen wählt mehrere eigene Einheiten: " + m.Selection.Count);
            await Tap(Key.Enter); await Type("Grüße!"); await Tap(Key.Enter);
            Check(await Until(() => m.Client.Chat.Exists(c => c.text == "Grüße!"), 5), "Nachricht mit Umlauten gesendet");
            var f0 = m.Rig.Focus; Input.ParseInputEvent(new InputEventKey { Keycode = Key.Right, PhysicalKeycode = Key.Right, Pressed = true }); await Frames(12);
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.Right, PhysicalKeycode = Key.Right, Pressed = false }); Check((m.Rig.Focus - f0).Length() > .3f, "Pfeiltaste bewegt die Kamera");
            m.Rig.Yaw = 0; await Frames(30); foreach (var (key, arrow) in new[] { (Key.W, Key.Up), (Key.A, Key.Left), (Key.S, Key.Down), (Key.D, Key.Right) })
            {
                m.Rig.JumpTo(w.Size * .5f, w.Size * .5f); await Frames(3); async Task<Vector2> Push(Key k) { var at = m.Rig.Focus; Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true }); await Frames(12); Input.ParseInputEvent(new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = false }); await Frames(2); return m.Rig.Focus - at; }
                int picked = m.Selection.Count; var a = await Push(key); var b = await Push(arrow); Check(a.Length() > .3f && a.Normalized().Dot(b.Normalized()) > .99f && m.Placing == Kind.None && !m.GuardMode && m.Selection.Count == picked, $"{key} bewegt die Karte wie die Pfeiltaste und löst sonst nichts aus");
            }
            var other = new Vector2(w.Size * .5f, w.Size * .5f); await Gui(Ui.W - 131, Ui.H - 126); Check((m.Rig.Focus - other).Length() < w.Size * .12f, "Klick auf die Übersichtskarte springt zur Mitte");
            await Tap(Key.F5); int saved = w.Tick; await Tap(Key.Escape); Check(m.Hud.Modal, "Esc öffnet das Menü"); await Shot("09-menue"); App.I.Leave(); await Frames(10); Check(App.I.Match == null, "zurück im Hauptmenü");
            await Gui(cx, 253 + 58 * 2); await Frames(20); await Shot("10-laden"); await Press("Weiterspielen");
            Check(await Until(() => App.I.Match != null && App.I.Match.Solo && App.I.Match.W.Tick > saved + 20, 30), "Spielstand geladen und läuft weiter");
        }
        /// <summary>Partie im Schnelldurchlauf ohne Bildausgabe, danach entwickelte Siedlungen ansehen.</summary>
        async Task Late()
        {
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; RenderingServer.RenderLoopEnabled = false;
            float t0 = App.Now; int f0 = 0; await Until(() => { m.Client.Speed = 60; f0++; return w.Tick > 11000 || w.Over; }, 50); GD.Print($"  Info: {(App.Now - t0) * 1000 / f0:0.0} ms je Bild ohne Zeichnen, davon Darstellung {App.ViewMs / f0:0.0} ms, Tick {w.Tick}"); m.Client.Speed = 1; RenderingServer.RenderLoopEnabled = true; m.Hud.ShowEnd = false;
            int busy = 1; foreach (var p in w.Players) if (p.Pop > w.Players[busy].Pop) busy = p.Id;
            m.Rig.JumpTo(w.Players[busy].StartX, w.Players[busy].StartY); await Frames(4); Sky.Fixed = Sky.Noon; await Shot("11-siedlung"); m.Rig.Zoom(12); await Frames(3); await Shot("13-nah"); m.Rig.Zoom(24);
            for (int i = 0; i < w.Size * w.Size; i++) if (w.Ground[i] == Ground.Water && i % w.Size > 12 && i / w.Size > 12 && w.Ground[i + 3] == Ground.Water && w.Ground[i + 3 * w.Size] == Ground.Water) { m.Rig.JumpTo(i % w.Size, i / w.Size); m.Rig.Zoom(17); await Frames(3); await Shot("14-wasser"); m.Rig.Zoom(24); break; }
            var fight = w.Units.Find(u => u.Target != 0 && w.Get(u.Target) is Entity t && t.Owner >= 0 && w.Hostile(u.Owner, t.Owner));
            if (fight != null) { m.Rig.JumpTo(fight.X * Util.F, fight.Y * Util.F); await Frames(3); await Shot("12-kampf"); }
            Check(w.Tick > 6000, "Schnelldurchlauf bis Tick " + w.Tick);
            GD.Print($"  Info: {w.Units.Count} Einheiten, {w.Buildings.Count} Gebäude, {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} Zeichenaufrufe, Kampf im Bild: {fight != null}");
        }
        /// <summary>Die Burg, die ein schwerer Computergegner nach gut zwanzig Minuten von sich aus gebaut hat.</summary>
        async Task AiCastle()
        {
            var s = new GameSetup { Seed = 7, Map = MapType.Heide, PointLimit = 0 }; for (int i = 0; i < GameSetup.MaxPlayers; i++) s.Slots[i] = new Slot { Type = SlotType.Closed, Team = (byte)i };
            s.Slots[0] = new Slot { Type = SlotType.Human }; s.Slots[1] = new Slot { Type = SlotType.Ai, Name = "Computer 2", Team = 1, Faction = Faction.Normannen, AiLevel = 3 }; App.I.StartSolo(s); await Until(() => App.I.Match != null, 20);
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; RenderingServer.RenderLoopEnabled = false; Sky.Fixed = Sky.Noon;
            await Until(() => { m.Client.Speed = 60; foreach (var b in w.Buildings) if (b.Owner == m.Me) b.Hp = b.MaxHp = 60000; return w.Tick > 20 * 60 * 22 || w.Over; }, 100); m.Client.Speed = 1; m.Client.Paused = true; RenderingServer.RenderLoopEnabled = true; m.Hud.ShowEnd = false; m.Log.Clear();
            int Num(Kind k) => w.Buildings.FindAll(b => b.Owner == 1 && b.Built && b.Kind == k).Count; Check(Num(Kind.Gate) > 0 && Num(Kind.Wall) > 10, $"Computergegner hat eine Burg: Mauer {Num(Kind.Wall)}, Tore {Num(Kind.Gate)}, Bastionen {Num(Kind.Bastion)}, Treppen {Num(Kind.Stair)}, Tick {w.Tick}");
            var q = w.Players[1]; async Task Look(string name, float x, float y, float zoom, float yaw) { m.Rig.JumpTo(x, y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(8); await Shot(name); }
            // Blick von außen über die Mauer auf die Markthalle; der Mauszeiger darf nicht am Rand stehen, sonst rollt die Ansicht weg
            var mid = GetViewport().GetVisibleRect().Size / 2; Input.ParseInputEvent(new InputEventMouseMotion { Position = mid, GlobalPosition = mid }); float sx = 0, sy = 0; int sn = 0; foreach (var b in w.Buildings) if (b.Owner == 1 && (b.Kind == Kind.Wall || b.Kind == Kind.Gate)) { sx += b.X * Util.F; sy += b.Y * Util.F; sn++; }
            if (sn == 0) return; sx /= sn; sy /= sn; App.Clean = true; float turn = Mathf.RadToDeg(Mathf.Atan2(q.StartX - sx, q.StartY - sy));
            await Look("70-kiburg", (sx + q.StartX) / 2, (sy + q.StartY) / 2, 34, turn); await Look("70b-kiburg-nah", sx, sy, 20, turn); var g = w.Buildings.Find(b => b.Owner == 1 && b.Kind == Kind.Gate); if (g != null) await Look("71-kiburg-tor", g.X * Util.F, g.Y * Util.F, 13, 45); var t = w.Buildings.Find(b => b.Owner == 1 && b.Kind == Kind.Bastion); if (t != null) await Look("72-kiburg-bastion", t.X * Util.F, t.Y * Util.F, 14, 45);
        }
        /// <summary>Gestellte Szene für Bilder: Feste, Heere, Tiere, Abend und Nacht.</summary>
        /// <summary>Nimmt auf, was die Tonausgabe wirklich verlässt, und schreibt es als WAV (Gleitkomma, damit Übersteuerung sichtbar bleibt).</summary>
        async Task Record(string name, Func<Task> run)
        {
            var cap = new AudioEffectCapture { BufferLength = 8 }; AudioServer.AddBusEffect(0, cap); var all = new System.Collections.Generic.List<Vector2>(); bool on = true;
            async Task Drain() { while (on) { int n = cap.GetFramesAvailable(); if (n > 0) all.AddRange(cap.GetBuffer(n)); await Frames(1); } }
            var drain = Drain(); await run(); on = false; await drain;
            float peak = 0, gain = Mathf.DbToLinear(AudioServer.GetBusVolumeDb(0)); int over = 0, rate = (int)AudioServer.GetMixRate();
            using (var f = new System.IO.BinaryWriter(System.IO.File.Create(Folder + "/" + name + ".wav")))
            {
                f.Write("RIFF".ToCharArray()); f.Write(36 + all.Count * 8); f.Write("WAVEfmt ".ToCharArray()); f.Write(16); f.Write((short)3); f.Write((short)2); f.Write(rate); f.Write(rate * 8); f.Write((short)8); f.Write((short)32); f.Write("data".ToCharArray()); f.Write(all.Count * 8);
                foreach (var v in all) { float a = v.X * gain, b = v.Y * gain, p = Mathf.Max(Mathf.Abs(a), Mathf.Abs(b)); peak = Mathf.Max(peak, p); if (p > 1) over++; f.Write(a); f.Write(b); }
            }
            GD.Print($"  Info: {name}: {all.Count / (float)rate:0.0} s, Spitze {peak:0.00}, übersteuerte Abtastwerte {over}");
            Check(all.Count > rate && peak > .02f, "Ton aufgenommen: " + name); Check(over == 0, "keine Übersteuerung");
        }
        async Task MusicCheck(float cx)
        {
            async Task Hear(Songs.Mood mood, string what) { bool ok = await Until(() => Music.I.Playing >= 0 && Songs.List[Music.I.Playing].mood == mood, 75); Check(ok, $"{what}: {Music.I.Title}"); }
            for (int i = 0; i < Songs.List.Length; i++) { double len = GD.Load<AudioStream>(Songs.Path(i))?.GetLength() ?? 0; bool signal = Songs.List[i].mood is Songs.Mood.Win or Songs.Mood.Lose; if (len < (signal ? 6 : 75)) Check(false, $"{Songs.List[i].name}: {len:0.0} s"); }
            Check(true, $"alle {Songs.List.Length} Musikstücke liegen im Spiel");
            Options.Music = .55f; Options.Apply(); await Hear(Songs.Mood.Title, "Musik im Menü"); await Gui(cx, 253 + 58 * 4); await Shot("270-optionen-musik"); await Gui(cx, 195 + 558 - 35); await Record("musik-menue", () => Wait(4)); await Start(cx); await Hear(Songs.Mood.Day, "Musik am Tag"); int folk = (int)App.I.Match.P.Faction; Check(Music.I.Playing == Songs.Anthems[folk], $"die Partie der {Defs.FactionNames[folk]} beginnt mit ihrem Stück"); float t0 = App.Now;
            while (App.Now - t0 < 6) { Music.I.Fight(.3f); await Frames(2); } var fight = Hear(Songs.Mood.Battle, "Musik im Kampf"); while (!fight.IsCompleted) { Music.I.Fight(.05f); await Frames(2); } await fight; await Record("musik-kampf", () => Wait(6));
            await Hear(Songs.Mood.Day, "danach wieder ruhige Musik"); Check(Music.I.Finale(true) && Songs.List[Music.I.Playing].mood == Songs.Mood.Win, "zum Sieg: " + Music.I.Title); Check(Music.I.Finale(false) && Songs.List[Music.I.Playing].mood == Songs.Mood.Lose, "zur Niederlage: " + Music.I.Title); await Wait(1); Options.Music = 0; await Frames(5); Check(Music.I.Playing < 0, "Regler auf null schaltet die Musik ab"); Options.Music = .55f;
            foreach (int f in new[] { 6, 7, 8 })
            {
                App.I.Leave(); await Until(() => App.I.Match == null, 10); await Frames(10); var s = new GameSetup { Seed = 5, Map = MapType.Heide, PointLimit = 0 }; for (int i = 0; i < GameSetup.MaxPlayers; i++) s.Slots[i] = new Slot { Type = i == 0 ? SlotType.Human : i == 1 ? SlotType.Ai : SlotType.Closed, Name = i == 0 ? "Probe" : "Gegner", Team = (byte)i, Faction = i == 0 ? (Faction)f : Faction.Sachsen };
                App.I.StartSolo(s); int want = Songs.Anthems[f]; Check(await Until(() => App.I.Match != null && Music.I.Playing == want, 75), $"{Defs.FactionNames[f]} beginnen mit „{Songs.List[want].name}“"); await Record("musik-" + Songs.List[want].file, () => Wait(5));
            }
        }
        async Task Wait(float s) { float t = App.Now; await Until(() => App.Now - t > s, s + 5); }
        async Task Sounds() { Options.Music = 0; Check(await Until(() => Sound.I.Complete, 90), "alle Geräusche errechnet"); await Record("klang", async () =>
        {
            foreach (Sfx s in Enum.GetValues(typeof(Sfx))) { GD.Print($"  Info: {s}"); Sound.I.Play(s, .7f); float t = App.Now; await Until(() => App.Now - t > (s == Sfx.Win || s == Sfx.Lose || s == Sfx.Cannon || s == Sfx.Collapse ? 3.2f : 1.5f), 5); }
        }); }
        async Task BattleSound()
        {
            var m = App.I.Match; var w = m.W; Check(await Until(() => Sound.I.Complete, 60), "alle Geräusche errechnet"); Stage(out int bx, out int by); m.Client.Paused = false; m.Rig.JumpTo(bx, by); m.Rig.Zoom(17); int t0 = w.Tick;
            await Record("kampfklang", () => Until(() => w.Tick > t0 + 20 * 22, 40)); Check(w.Units.Exists(u => u.Order == Order.Attack) || w.Tick > t0 + 200, "Schlacht lief");
        }
        /// <summary>Stellt eine Siedlung mit Feste und davor zwei Heere auf; das Spiel ist danach angehalten.</summary>
        void Stage(out int cx, out int cy)
        {
            var m = App.I.Match; var w = m.W; var me = w.Players[m.Me]; m.View.Vision.RevealAll = true; me.Era = 3; me.Techs[(int)Tech.Powder] = true; m.Client.Paused = true; int sx = me.StartX, sy = me.StartY;
            void Build(Kind k, int dx, int dy) { for (int r = 0; r < 7; r++) for (int b = -r; b <= r; b++) for (int a = -r; a <= r; a++) if (w.CanPlace(m.Me, k, sx + dx + a, sy + dy + b)) { w.AddBuilding(k, m.Me, sx + dx + a, sy + dy + b, true); return; } }
            Build(Kind.Fortress, -9, 1); foreach (var (k, x, y) in new[] { (Kind.Hut, 4, 3), (Kind.Hut, 4, 0), (Kind.Hut, 4, -4), (Kind.Barracks, -4, 5), (Kind.Stable, 1, 6), (Kind.Workshop, 0, -7), (Kind.Tower, -4, -6), (Kind.Field, 7, 1), (Kind.Field, 7, -2), (Kind.Smithy, 6, 6), (Kind.Market, -5, -10) }) Build(k, x, y);
            int foe = m.Me == 1 ? 2 : 1, bx = sx < w.Size / 2 ? sx + 13 : sx - 13, by = sy < w.Size / 2 ? sy + 12 : sy - 12; int dx = bx > sx ? 1 : -1;
            void Troop(int owner, Kind k, int count, float side, int row) { for (int i = 0; i < count; i++) w.AddUnit(k, owner, (int)((bx + side * dx * (3 + row * 1.4f)) * 1024), (by + i - count / 2) * 1024 + 512); }
            foreach (var (o, s, set) in new[] { (m.Me, -1f, new[] { (Kind.Swordsman, 7), (Kind.Spearman, 6), (Kind.Crossbow, 7), (Kind.BoltThrower, 2), (Kind.Cannon, 3) }), (foe, 1f, new[] { (Kind.Lancer, 6), (Kind.Swordsman, 6), (Kind.Hammerer, 5), (Kind.Archer, 7), (Kind.Catapult, 2) }) }) { int row = 0; foreach (var (k, c) in set) Troop(o, k, c, s, row++); }
            foreach (var u in w.Units.ToArray()) if (u.IsMilitary && u.Kind != Kind.Scout && (u.Owner == foe || u.Owner == m.Me)) w.Execute(new Command { Type = Cmd.AttackMove, Player = (byte)u.Owner, Ids = new[] { u.Id }, X = bx * 1024, Y = by * 1024 });
            cx = bx; cy = by;
        }
        /// <summary>
        /// Aufnahmen für das Bild, das beim Start steht (stoffe/titel.farbe): TITELBILD="x,y,z,Abstand,Neigung,Drehung,Stunde;…", gerechnet ab der Ecke des Burgplatzes, ohne alles, was zur Bedienung gehört.
        /// </summary>
        async Task Portraits(string views, int ox, int oy)
        {
            App.Clean = true; var cam = new Camera3D { Fov = 35, Near = .3f, Far = 200 }; AddChild(cam); cam.Current = true; int i = 0;
            foreach (string v in views.Split(';')) { var q = System.Array.ConvertAll(v.Split(','), s => s.ToFloat()); float pitch = Mathf.DegToRad(q[4]), yaw = Mathf.DegToRad(q[5]); var look = Util.At(ox + q[0], q[2], oy + q[1]); Sky.Fixed = q[6]; cam.Position = look + new Vector3(Mathf.Cos(pitch) * Mathf.Sin(yaw), Mathf.Sin(pitch), Mathf.Cos(pitch) * Mathf.Cos(yaw)) * q[3]; cam.LookAt(look); await Frames(4); await Shot("titel" + i++); }
        }
        /// <summary>Eine Burg mit Graben, Zugbrücke und Besatzung, die gestürmt wird.</summary>
        async Task CastleScene()
        {
            var m = App.I.Match; var w = m.W; var me = w.Players[m.Me]; m.View.Vision.RevealAll = true; me.Era = 3; m.Client.Paused = true; Sky.Fixed = Sky.Noon; int foe = m.Me == 1 ? 2 : 1; w.Players[foe].Techs[(int)Tech.Ladders] = true; w.Players[foe].Era = 3;
            const int N = 30; int ox = -1, oy = -1, least = 9999; for (int y = 4; y < w.Size - N - 4; y += 2) for (int x = 4; x < w.Size - N - 4; x += 2) { int bad = 0; for (int b = 0; b < N; b++) for (int a = 0; a < N; a++) { int t = (y + b) * w.Size + x + a; var o = w.Get(w.Occ[t]); if (w.Ground[t] == Ground.Water) bad += 9; else if (o != null) bad += o.Owner >= 0 || o.Kind == Kind.Marker ? 99 : 1; } if (bad < least) { least = bad; ox = x; oy = y; } }
            foreach (var n in w.Nodes) if (n.TX >= ox && n.TX < ox + N && n.TY >= oy && n.TY < oy + N) { n.Dead = true; w.Occ[n.TY * w.Size + n.TX] = 0; w.Block[n.TY * w.Size + n.TX] = 0; } w.Nodes.RemoveAll(n => n.Dead); w.Animals.RemoveAll(a => a.X >> 10 >= ox && a.X >> 10 < ox + N && a.Y >> 10 >= oy && a.Y >> 10 < oy + N);
            Entity B(Kind k, int x, int y) => w.CanPlace(m.Me, k, ox + x, oy + y) ? w.AddBuilding(k, m.Me, ox + x, oy + y, true) : null; Entity U(Kind k, float x, float y, int owner) => w.AddUnit(k, owner, (int)((ox + x) * 1024), (int)((oy + y) * 1024));
            void Move(Entity u, Cmd c, float x, float y) => w.Execute(new Command { Type = c, Player = (byte)u.Owner, Ids = new[] { u.Id }, X = (int)((ox + x) * 1024), Y = (int)((oy + y) * 1024) });
            // Ringmauer 8..22 mit Bastionen an den Ecken, Tor im Süden, davor Graben und Zugbrücke
            foreach (int x in new[] { 7, 22 }) foreach (int y in new[] { 9, 22 }) B(Kind.Bastion, x, y); B(Kind.Gate, 15, 9); B(Kind.Cauldron, 14, 9); B(Kind.Cauldron, 16, 9);
            for (int i = 9; i < 22; i++) { B(Kind.Wall, i, 9); B(Kind.Wall, i, 23); } for (int i = 11; i < 22; i++) { B(Kind.Wall, 7, i); B(Kind.Wall, 23, i); }
            foreach (var (x, y) in new[] { (12, 10), (18, 10), (8, 15), (22, 15), (15, 22) }) B(Kind.Stair, x, y); for (int i = 5; i < 27; i++) B(Kind.Moat, i, 7); for (int i = 8; i < 25; i++) { B(Kind.Moat, 5, i); B(Kind.Moat, 26, i); } w.Get(w.Occ[(oy + 7) * w.Size + ox + 15]).Dead = true; w.Occ[(oy + 7) * w.Size + ox + 15] = 0; w.AddBuilding(Kind.Drawbridge, m.Me, ox + 15, oy + 7, true); w.Buildings.RemoveAll(b => b.Dead);
            B(Kind.Fortress, 13, 15); B(Kind.Barracks, 18, 16); B(Kind.Hut, 9, 18); B(Kind.Hut, 9, 12); B(Kind.Smithy, 18, 12); if (OS.GetEnvironment("TITELBILD") == "" && (Film == 0 || Part == "sturm")) for (int i = 11; i < 20; i++) for (int k = 0; k < 2; k++) B(Kind.Pitch, i, 4 - k); foreach (var (x, y) in new[] { (9, 5), (21, 5), (13, 5), (17, 5) }) B(Kind.Trap, x, y); for (int i = 0; i < 9; i++) if (i != 4) B(Kind.Palisade, 25 + (i > 6 ? 6 - i + 4 : 3), 6 - i + (i > 6 ? 2 : 0));
            foreach (var (x, y) in new[] { (11, 11), (19, 11), (10, 21) }) B(Kind.Brazier, x, y);
            var crew = new System.Collections.Generic.List<Entity>(); for (int i = 0; i < 12; i++) crew.Add(U(i % 3 == 2 ? Kind.Crossbow : Kind.Archer, 11 + i * .8f, 12, m.Me)); for (int i = 0; i < 4; i++) crew.Add(U(Kind.Swordsman, 13 + i, 11, m.Me)); int at = 0; foreach (var u in crew) { Move(u, Cmd.Move, 9.5f + at * .82f, u.Kind == Kind.Swordsman ? 11.5f : 9.5f); at++; } var knight = U(Kind.Rider, 15.5f, 12.5f, m.Me);
            async Task Look(string name, float x, float y, float zoom, float yaw = 0) { m.Rig.JumpTo(ox + x, oy + y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(12); await Shot(name); }
            async Task Run(int ticks) { m.Client.Paused = false; m.Client.Speed = 4; int t0 = w.Tick; RenderingServer.RenderLoopEnabled = false; await Until(() => w.Tick >= t0 + ticks, 60); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Speed = 1; m.Client.Paused = true; await Frames(3); }
            await Run(420); Check(crew.FindAll(u => u.Up).Count >= 9, "Besatzung steht auf der Mauer: " + crew.FindAll(u => u.Up).Count); m.Selection.Clear(); m.Log.Clear();
            if (Part == "burg")
            {
                App.Clean = true;
                if (Film > 0)
                {
                    var band = new System.Collections.Generic.List<Entity> { knight }; foreach (var (x, y) in new[] { (14.6f, 13.6f), (16.4f, 13.9f), (13.2f, 13.2f), (17.6f, 13.4f) }) band.Add(U(band.Count % 2 == 0 ? Kind.Rider : Kind.Lancer, x, y, m.Me)); await Reel("burg", 4.4f, new(ox + 17, oy + 9, 25, -34), new(ox + 15.3f, oy + 12, 17, 4));
                    for (int i = 0; i < band.Count; i++) Move(band[i], Cmd.Move, 17.5f - i * 1.3f, .6f + i % 2 * 1.3f); await Run(40); await Reel("ausfall", 4.8f, new(ox + 14.4f, oy + 9.4f, 12, 24), new(ox + 14.7f, oy + 5.4f, 9, 50)); return;
                }
                await Look("50-burg", 15, 14, 27); if (OS.GetEnvironment("TITELBILD") is { Length: > 0 } views) { await Portraits(views, ox, oy); return; } await Look("51-burg-tor", 15.5f, 8, 11); await Look("52-burg-ecke", 21.5f, 9.5f, 12, -35); await Look("53-burg-hof", 15, 13, 14, 180); await Look("54-graben", 9, 6.5f, 9, 25);
                Move(knight, Cmd.Move, 15.5f, 5.5f); await Run(90); await Look("55-ausfall", 15.5f, 7.5f, 8.5f, 40); Move(knight, Cmd.Move, 15.5f, 12.5f); await Run(100);
                B(Kind.Drawbridge, 5, 7); await Look("55b-zugbruecke", 15.5f, 7.3f, 5, 60);
                foreach (var (x, y) in new[] { (9, -3), (10, -3), (11, -3), (12, -3), (13, -3), (11, -5), (11, -4), (11, -2), (13, -2), (15, -3), (17, -4), (18, -4), (17, -3), (18, -3), (18, -2) }) B(Kind.Moat, x, y); await Look("55c-grabenformen", 14, -2.8f, 8.5f, 20); return;
            }
            if (Part == "leitern") { await Ladders(); return; }
            var storm = new System.Collections.Generic.List<Entity>(); for (int i = 0; i < 16; i++) storm.Add(U(i % 3 == 0 ? Kind.Spearman : Kind.Swordsman, 8 + i, 1.5f + i % 2, foe)); for (int i = 0; i < 3; i++) storm.Add(U(Kind.Archer, 12 + i * 2, .6f, foe)); foreach (var u in storm) Move(u, Cmd.AttackMove, u.X / 1024f - ox, 9.5f); for (int i = 0; i < 2; i++) Move(U(Kind.Lancer, i * 12 + 9.5f, 2.5f, foe), Cmd.Move, i * 12 + 9.5f, 6.4f); int traps = w.Buildings.FindAll(b => b.Kind == Kind.Trap).Count;
            if (Film > 0) { await Run(12); await Reel("sturm", 6, new(ox + 12, oy + 4.2f, 16, -22), new(ox + 15.6f, oy + 6, 11, 8)); Sky.Fixed = .8f; await Run(6); await Reel("brand", 3.4f, new(ox + 17.5f, oy + 6, 12, 26), new(ox + 15, oy + 7, 15, 6)); return; }
            await Run(110); await Look("56-pech", 15, 5.5f, 13); await Run(60); await Look("57-pech", 15, 5.5f, 13); Check(!w.Buildings.Exists(b => b.Kind == Kind.Pitch && b.Burn == 0) || w.Buildings.Exists(b => b.Burn > 0), "Pech brennt"); Check(w.Buildings.FindAll(b => b.Kind == Kind.Trap).Count < traps, "Fallgrube ausgelöst"); Sky.Fixed = .8f; await Run(42); await Look("58-pech-nacht", 15, 7, 17); { var ram = U(Kind.Ram, 13, 3, foe); ram.MaxHp = ram.Hp = 900; Move(ram, Cmd.AttackMove, 13, 9.5f); await Run(70); m.Client.Paused = false; m.Rig.JumpTo(ox + 13, oy + 8); m.Rig.Zoom(11); await Until(() => w.Projectiles.FindAll(p => p.Fire && w.Tick > p.Born + 2 && w.Tick < p.Lands - 2).Count >= 2, 30); m.Client.Paused = true; await Shot("58b-brandpfeile"); Check(w.Projectiles.Exists(p => p.Fire), "Brandpfeile fliegen"); } Sky.Fixed = Sky.Noon;
            async Task Ladders()
            {
            // Der Sturm auf die Nordmauer, wo kein Graben liegt
            for (int i = 0; i < 10; i++) { var u = U(Kind.Swordsman, 10.5f + i, 27.5f, foe); u.MaxHp = u.Hp = 400; Move(u, Cmd.Move, 10.5f + i, 23.5f); } int most = 0; m.Client.Paused = false; float t1 = App.Now; RenderingServer.RenderLoopEnabled = false; await Until(() => (most = w.Units.FindAll(u => u.Climb > 18 && u.Climb < 40).Count) >= 5 || App.Now - t1 > 30, 40); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Paused = true; await Look("59-leitern", 15, 24.5f, 9.5f, 180); Check(most >= 5, "Sturmleitern angelegt: " + most);
            // Gleich nach dem Aufstieg nachsehen: Bald danach schickt der Computergegner sie weiter
            await Run(60); Check(w.Units.FindAll(u => u.Owner == foe && u.Up).Count >= 5, "Angreifer auf der Mauer"); await Look("60-mauerkampf", 15, 23, 10, 150); m.Client.Paused = false;
            // Bedienung: Baumenü und Linienzug
            var s = U(Kind.Settler, 28.5f, 26.5f, m.Me); m.Rig.Yaw = 0; m.Rig.JumpTo(ox + 27, oy + 26); m.Rig.Zoom(14); await Frames(4); m.Selection.Clear(); m.Selection.Add(s); await Tap(Key.B); await Frames(2); await Tap(Key.B); await Frames(2); await Tap(Key.E); Check(m.Placing == Kind.Wall, "Burgmenü: Taste E wählt die Mauer"); Vector2 Px(float x, float y) { m.Rig.Project(Util.At(ox + x, 0, oy + y), out var p); return p; }
            async Task Drag(Vector2 a, Vector2 b, string shot) { Input.ParseInputEvent(new InputEventMouseMotion { Position = a, GlobalPosition = a }); await Frames(2); Input.ParseInputEvent(new InputEventMouseButton { Position = a, GlobalPosition = a, ButtonIndex = MouseButton.Left, Pressed = true }); await Frames(2); Input.ParseInputEvent(new InputEventMouseMotion { Position = b, GlobalPosition = b }); await Frames(3); await Shot(shot); Input.ParseInputEvent(new InputEventMouseButton { Position = b, GlobalPosition = b, ButtonIndex = MouseButton.Left, Pressed = false }); await Frames(2); }
            int walls = w.Buildings.FindAll(b => b.Kind == Kind.Wall).Count; await Drag(Px(25.5f, 25.5f), Px(29.5f, 28.5f), "61-mauer-ziehen"); Check(await Until(() => w.Buildings.FindAll(b => b.Kind == Kind.Wall).Count >= walls + 6, 5), "Mauerlinie gezogen"); m.Client.Paused = true;
            // Rechtsklick auf die Mauer schickt Schützen hinauf
            var top = U(Kind.Archer, 15.5f, 20.5f, m.Me); m.Rig.JumpTo(ox + 11, oy + 19); await Frames(4);
            // Die Nordmauer ist gerade umkämpft, dort gälte der Klick einem Gegner: also auf die ruhige Westmauer
            foreach (var (x, y) in new[] { (12, 23), (7, 18) })
            {
                var there = w.Units.Find(u => u.Owner == foe && u.Up && u.X >> 10 == ox + x && u.Y >> 10 == oy + y); if (x == 12 && there == null) continue; top.Order = Order.Idle; top.Target = 0; m.Client.Paused = true;
                m.Selection.Clear(); m.Selection.Add(top); m.Rig.Project(Util.At(ox + x + .5f, Art.Models.WallTop, oy + y + .5f), out var click); await Click(click, MouseButton.Right); m.Client.Paused = false;
                // Von selbst schießt der Schütze auch; hier zählt nur der erteilte Befehl
                bool hit = await Until(() => x == 12 ? top.Order == Order.Attack && !top.Auto && w.Get(top.Target)?.Owner == foe : top.Order == Order.Move && top.DestX >> 10 == ox + x && top.DestY >> 10 == oy + y, 6); m.Client.Paused = true;
                string got = $"{top.Order} nach {(top.DestX >> 10) - ox}|{(top.DestY >> 10) - oy}, Ziel {w.Get(top.Target)?.Def.Name ?? "keins"}";
                Check(hit, (x == 12 ? "Rechtsklick auf einen Gegner auf der Mauer greift ihn an: " : "Rechtsklick auf den Wehrgang trifft das Mauerfeld: ") + got);
            }
            }
        }
        async Task Scene(bool late)
        {
            var m = App.I.Match; var w = m.W; int sx = w.Players[m.Me].StartX, sy = w.Players[m.Me].StartY; Stage(out int bx, out int by);
            if (!late) { m.Client.Paused = false; m.Log.Clear(); m.Rig.JumpTo(sx - 5, sy + 1); m.Rig.Zoom(25); Sky.Fixed = Sky.Noon; await Shot("22-feste"); int t0 = w.Tick; m.Rig.JumpTo(bx, by); m.Rig.Zoom(17); RenderingServer.RenderLoopEnabled = false; await Until(() => w.Tick > t0 + 55, 20); await Shot("23-schlacht"); await Until(() => w.Tick > t0 + 85, 20); await Shot("24-schlacht"); Check(w.Units.Exists(u => u.Order == Order.Attack), "Schlacht läuft"); return; }
            Sky.Fixed = .635f; m.Rig.JumpTo(sx - 3, sy); m.Rig.Zoom(24); await Shot("25-abend"); Sky.Fixed = .8f; m.Client.Paused = false; await Frames(3); await Until(() => w.Tick % 41 == 0, 5); m.Client.Paused = true; await Frames(14); await Shot("26-nacht"); m.Rig.Zoom(13); await Shot("27-nacht-nah"); Sky.Fixed = Sky.Noon;
            foreach (var (k, name) in new[] { (Kind.Deer, "28-rotwild"), (Kind.Sheep, "29-schafe"), (Kind.Boar, "30-schwein") }) { Entity a = null; float d = 1e9f; foreach (var o in w.Animals) if (o.Kind == k && o.Hp > 0) { float q = new Vector2(o.X * Util.F - sx, o.Y * Util.F - sy).Length(); if (q < d) { d = q; a = o; } } if (a == null) continue; m.Rig.JumpTo(a.X * Util.F, a.Y * Util.F); m.Rig.Zoom(9.5f); await Shot(name); }
            Entity ore = null; float od = 1e9f; foreach (var o in w.Nodes) if (o.Kind == Kind.SilverRock) { float q = new Vector2(o.TX - sx, o.TY - sy).Length(); if (q < od) { od = q; ore = o; } } if (ore != null) { m.Rig.JumpTo(ore.TX + .5f, ore.TY + .5f); m.Rig.Zoom(9); await Shot("31-silber"); }
            Check(w.Buildings.Exists(b => b.Kind == Kind.Fortress), "Schauszene mit Feste und Schlacht gezeichnet");
        }
        /// <summary>Drei Programme spielen dieselbe Partie; Prüfsummen bei Tick 700 müssen übereinstimmen.</summary>
        async Task Online(float cx)
        {
            string F(string n) => Folder + "/" + n; bool far = Part == "einladen" || Part == "eingeladen" || Part == "spaetgast", host = Part == "gastgeber" || Part == "einladen", late = Part == "nachzuegler" || Part == "spaetgast"; string broker = OS.GetEnvironment("VERMITTLER"); float bx = cx - 430, by = Ui.H / 2 - 298;
            bool raid = OS.GetEnvironment("SPIELART") == "ueberfall"; int mark = raid ? 1500 : 700;     // Bei Überfällen wird erst verglichen, wenn die erste Welle unterwegs ist
            // Dateien eines früheren Laufs zählen nicht: Alle drei Programme starten zusammen
            var begun = System.DateTime.UtcNow.AddMilliseconds(-(double)Time.GetTicksMsec() - 20000); bool Fresh(string path) => System.IO.File.Exists(path) && System.IO.File.GetLastWriteTimeUtc(path) > begun; string[] Sums() => System.Array.FindAll(System.IO.Directory.GetFiles(Folder, "summe-*"), Fresh);
            if (late) Check(await Until(() => Fresh(F("laeuft")), 200), "Partie läuft schon");
            await Gui(cx, 253 + 58);
            if (host) await Gui(cx + 268, 195 + 75);
            else if (far)
            {
                // Zuerst eine leere Zwischenablage, dann die Einladung mit ihrem ganzen Satz
                Check(await Until(() => late ? System.IO.File.Exists(F("einladung")) : Fresh(F("einladung")), 60), "Einladung ist da"); DisplayServer.ClipboardSet("Nichts davon"); await Gui(bx + 748, 195 + 126); await Frames(3); Check(App.I.Visit == null, "ohne Einladung passiert nichts"); await Shot("23-keine-einladung-" + Part); await Gui(bx + 300, 195 + 126); await Tap(Key.Backspace);
                string code = System.IO.File.ReadAllText(F("einladung")); if (!late && broker == "") { var g = Net.Invite.Find(code); g.Ways.Clear(); code = "Komm mit!\n" + g; }     // Diesem Gast bleibt der Weg versperrt, bis der Gastgeber seine Antwort hat
                DisplayServer.ClipboardSet(code); await Gui(bx + 748, 195 + 126);
                if (!late && broker == "")
                {
                    await Until(() => App.I.Visit != null, 5); await Shot("23-anklopfen"); Check(await Until(() => App.I.Visit?.Asking == true, 15), "Gast soll seine Antwort schicken"); await Frames(3); await Gui(cx + 430 - 128, 195 + 301); await Frames(3); await Shot("23-antwort"); string answer = DisplayServer.ClipboardGet(); Check(Net.Invite.Find(answer)?.Answer == true, "Antwort in der Zwischenablage"); System.IO.File.WriteAllText(F("antwort.neu"), answer); System.IO.File.Move(F("antwort.neu"), F("antwort"), true);
                }
            }
            else
            {
                if (Part == "gast") await Until(() => Fresh(F("offen")), 60);
                // Erst etwas Falsches eintippen: Beim zweiten Anklicken ist das Feld markiert, und die richtige Adresse ersetzt es
                await Gui(cx - 430 + 340, 195 + 444); await Type("10.9.8.7"); await Gui(cx, 60); await Gui(cx - 430 + 340, 195 + 444); if (Part == "gast") await Shot("19-adresse"); await Type("127.0.0.1"); await Gui(cx - 430 + 748, 195 + 444);
            }
            if (!late)
            {
                bool lobby = await Until(() => App.I.Client?.State == Net.ClientState.Lobby && App.I.Client.Setup != null, 20); if (!lobby) { GD.Print("  Info: Zustand " + (App.I.Client == null ? "ohne Verbindung" : App.I.Client.State.ToString())); await Shot("fehler-" + Part); }
                Check(lobby, "Warteraum erreicht"); if (!lobby) return;
                if (host)
                {
                    if (raid) { await Gui(bx + 200 + 232, 195 + 31); Check(await Until(() => App.I.Client.Setup.Raid, 5), "Spielart „Überfälle“ gewählt"); }
                    System.IO.File.WriteAllText(F("offen"), ""); int guest = -1; if (far) await Invite();
                    Check(await Until(() => { for (int i = 1; i < 8; i++) if (App.I.Client.Setup.Slots[i].Type == SlotType.Human && App.I.Client.Ready[i]) guest = i; return guest > 0; }, 60), "Gast beigetreten und bereit");
                    await Gui(cx - 430 + 355, 195 + 692 - 39); Check(await Until(() => System.Array.TrueForAll(App.I.Client.Setup.Slots, s => s.Type != SlotType.Open), 5), "offene Plätze an Computer vergeben"); await Until(() => App.I.Client.Pings.Any(v => v > 0), 5); await Frames(4); await Shot(far ? "20-warteraum-internet" : "20-warteraum"); await Gui(cx + 430 - 129, 195 + 692 - 39);
                }
                else
                {
                    // Der Gast wählt sein Volk auf der Tafel, bevor er sich bereit meldet
                    int own = App.I.Client.Slot; if (raid) Check(await Until(() => App.I.Client.Setup.Raid, 10), "der Gast sieht, dass es Überfälle werden"); await Gui(cx - 430 + 24 + 300, 195 + 60 + 38 * own + 18); await Frames(3); await Until(() => Showpiece.Show(Faction.Franken, own) >= 1, 20); var tile = Tile(6); await Hover(tile); await Frames(3); await Shot("19-gast-waehlt"); await Gui(tile.X, tile.Y);
                    Check(await Until(() => App.I.Client.Setup.Slots[own].Faction == Faction.Franken, 10), "Gast hat die Franken gewählt"); await Gui(cx + 430 - 129, 195 + 692 - 39);
                }
            }
            Check(await Until(() => App.I.Match != null, 60), "Partie gestartet"); var m = App.I.Match; var w = m.W; uint sum = 0;
            { var folk = m.Client.Setup.Slots.Where(q => q.Type >= SlotType.Human).Select(q => q.Faction).ToArray(); Check(m.Client.Setup.Settled && folk.Contains(Faction.Franken) && folk.Distinct().Count() >= folk.Length - 1, "Völker ausgelost: " + string.Join(", ", folk.Select(q => Defs.FactionNames[(int)q]))); }
            var trail = new Dictionary<int, uint>(); void Tick() { var now = m.Client.World; if (now.Tick == mark) sum = now.Checksum(); else if (now.Tick > mark && now.Tick % 100 == 0) trail[now.Tick] = now.Checksum(); if (host && now.Tick == 200) System.IO.File.WriteAllText(F("laeuft"), ""); }
            m.Client.Ticked += Tick;
            Check(await Until(() => !m.Client.CatchingUp && w.Players[m.Me].Active && !w.Players[m.Me].IsAi, 40), "aktiv dabei als Platz " + (m.Me + 1) + " ab Tick " + w.Tick);
            await Frames(10); var s = w.Units.Find(u => u.Owner == m.Me && u.Kind == Kind.Settler);
            if (s != null) { m.Rig.JumpTo(s.X * Util.F, s.Y * Util.F); await Frames(3); await Click(On(s)); var g = On(s) + new Vector2(-120, 60); await Click(g, MouseButton.Right); }
            m.Client.Say("Hallo von " + Part); if (far) Check(m.Client.Setup.Slots.Where((_, i) => m.Client.Pings[i] >= 0).Count() > 1 && !m.Client.Relayed.Any(v => v), "Laufzeiten bekannt, alle direkt verbunden: " + string.Join("/", m.Client.Pings.Where(v => v >= 0)) + " ms");
            // Einladen geht auch aus der laufenden Partie, ohne sie anzuhalten
            if (far && host) { await Tap(Key.Escape); await Press("Übers Internet einladen"); await Frames(3); Check(App.I.Inviting && m.Hud.Modal, "Tafel aus dem Menü der Partie"); int on = w.Tick; Check(await Until(() => w.Tick > on + 20, 10), "die Partie läuft dabei weiter"); await Shot("24-einladen-im-spiel"); await Tap(Key.Escape); await Frames(3); Check(!App.I.Inviting && m.Hud.Modal, "Esc schließt nur die Tafel"); await Tap(Key.Escape); await Frames(3); Check(!m.Hud.Modal, "noch einmal Esc: zurück im Spiel"); }
            m.Client.Issue(new Command { Type = Cmd.Tax, Arg = 2 }); m.Client.Issue(new Command { Type = Cmd.Ration, Arg = 3 }); Check(await Until(() => w.Players[m.Me].Tax == 2 && w.Players[m.Me].Ration == 3, 20), "Steuern und Rationen eingestellt"); if (raid) await Allied(host, late);
            Check(await Until(() => sum != 0, 90), $"Tick {mark} erreicht"); await Shot("21-" + Part);
            // Erst fertig schreiben, dann umbenennen: Sonst liest ein anderer die Datei, während sie noch leer ist
            System.IO.File.WriteAllText(F("summe.neu-" + Part), sum.ToString()); System.IO.File.Move(F("summe.neu-" + Part), F("summe-" + Part), true);
            Check(await Until(() => Sums().Length == 3, 60), "alle drei fertig");
            foreach (var f in Sums()) Check(System.IO.File.ReadAllText(f) == sum.ToString(), "gleiche Prüfsumme wie " + System.IO.Path.GetFileName(f).Substring(6));
            Check(!m.Client.Desync, "keine Abweichung gemeldet"); var c = m.Client; bool second = !host && !late; await Leading(c, F, Fresh, host, second, raid, trail);
        }
        /// <summary>Weiter zu dritt: Einer hält an, ein anderer lässt weiterspielen. Dann geht der Gastgeber, und die übrigen beiden spielen ohne ihn weiter.</summary>
        async Task Leading(Net.GameClient c, Func<string, string> F, Func<string, bool> Fresh, bool host, bool second, bool raid, Dictionary<int, uint> trail)
        {
            async Task<bool> Meet(string what, int n = 3) { System.IO.File.WriteAllText(F(what + "-" + Part), ""); return await Until(() => System.IO.Directory.GetFiles(Folder, what + "-*").Count(Fresh) >= n, 90); }
            Check(await Meet("bereit"), "alle drei bereit"); int first = c.HostSlot; if (second) await Tap(Key.P); Check(await Until(() => c.Halted == Net.Halt.Asked, 60) && c.HaltedBy >= 0 && c.HaltedBy != first && (c.HaltedBy == c.Slot) == second, "der Gast hält an, alle sehen, wer: " + M.NameOf(c.HaltedBy)); int at = -1; float since = 0; await Until(() => { if (M.W.Tick != at) { at = M.W.Tick; since = App.Now; } return App.Now - since > 2.5f; }, 40); await Shot("22-angehalten-" + Part); Check(await Meet("steht") && M.W.Tick == at, "die Partie steht bei allen"); if (host) await Tap(Key.P); Check(await Until(() => c.Halted == Net.Halt.None && M.W.Tick > at + 20, 60), "der Gastgeber lässt weiterspielen");
            if (raid)
            {
                // Bei Überfällen sind alle verbündet: Der Gastgeber bittet um Hilfe, die anderen sehen sein Zeichen und antworten nur dem Team
                await Meet("weiter"); if (host) { var hall = M.W.Buildings.Find(b => b.Owner == M.Me && b.Kind == Kind.Hall); M.Rig.JumpTo(hall.X * Util.F, hall.Y * Util.F); await Frames(3); await Tap(Key.M); await Click(On(hall)); } Check(await Until(() => M.Flares.Exists(f => f.What == Plea.Aid && f.By == first), 60), "das Zeichen des Gastgebers ist zu sehen"); await Shot("22-zeichen-" + Part); if (second) c.Say("Ich komme!", true); Check(await Until(() => c.Chat.Exists(q => q.text == "Ich komme!" && q.to == 1), 30), "die Antwort ans Team kommt an");
            }
            await Meet("genug"); if (host)
            {
                await Tap(Key.Escape); await Press("Zum Hauptmenü"); int on = M.W.Tick; Check(App.I.Match != null && M.Hud.Modal && App.I.Hosting && await Until(() => c.Successor >= 0, 10), "„Zum Hauptmenü“ fragt nach, und ein Nachfolger steht fest"); await Shot("22-rueckfrage-" + Part); Check(await Until(() => M.W.Tick > on + 20, 20), "die Partie läuft dabei für alle weiter"); await Press("Nein, weiterspielen"); Check(App.I.Match != null && !M.Hud.Modal, "„Nein“: weiter im Spiel"); await Tap(Key.Escape); await Press("Zum Hauptmenü"); await Press("Ja, verlassen"); Check(App.I.Match == null, "„Ja, verlassen“ führt ins Hauptmenü"); await Until(() => false, 3); return;
            }
            Check(await Until(() => c.HostSlot >= 0 && c.HostSlot != first && c.Halted == Net.Halt.None && !c.Seeking && !c.CatchingUp, 90), $"der Gastgeber ist fort, {M.NameOf(c.HostSlot)} führt weiter{(c.IsHost ? " (hier)" : "")}"); at = M.W.Tick; Check(M.W.Players[first].IsAi && await Until(() => M.W.Tick > at + 420, 90), $"die Partie geht weiter (Takt {at}, jetzt {M.W.Tick})"); await Shot("23-ohne-gastgeber-" + Part);
            System.IO.File.WriteAllLines(F("spur.neu-" + Part), trail.Select(p => p.Key + ":" + p.Value)); System.IO.File.Move(F("spur.neu-" + Part), F("spur-" + Part), true); Check(await Until(() => System.IO.Directory.GetFiles(Folder, "spur-*").Count(Fresh) >= 2, 90), "beide sind so weit");
            foreach (string f in System.IO.Directory.GetFiles(Folder, "spur-*").Where(Fresh)) { int same = 0, odd = 0; foreach (string l in System.IO.File.ReadAllLines(f)) { var q = l.Split(':'); if (int.Parse(q[0]) > at && trail.TryGetValue(int.Parse(q[0]), out uint own)) if (own.ToString() == q[1]) same++; else odd++; } Check(same >= 2 && odd == 0, $"gleiche Welt wie {System.IO.Path.GetFileName(f)[5..]} an {same} Stellen nach dem Wechsel"); }
            Check(!c.Desync, "auch danach keine Abweichung"); await Until(() => false, 4);
        }
        /// <summary>Der Gastgeber öffnet die Tafel, kopiert die Einladung und trägt die Antwort ein.</summary>
        async Task Invite()
        {
            string F(string n) => Folder + "/" + n; string broker = OS.GetEnvironment("VERMITTLER"); float bx = Ui.W / 2 - 430, by = Ui.H / 2 - 298; var begun = System.DateTime.UtcNow; await Gui(Ui.W / 2 + 430 - 144, 195 + 31); await Frames(3); Check(App.I.Inviting, "Tafel offen"); await Shot("22-einladen-sucht");
            if (broker != "") { await Gui(bx + 400, by + 596 - 121); await Type(broker); await Shot("22-einladen-tippt"); await Gui(bx + 746, by + 596 - 121); Check(await Until(() => App.I.Guests.Reach == Net.Reach.Broker, 15), "Vermittler gefunden"); }
            Check(await Until(() => App.I.Guests.Reach != Net.Reach.Searching && App.I.Guests.Code != "", 15), "Einladung steht: " + App.I.Guests.Reach); await Frames(70); await Gui(bx + 746, by + 75); await Frames(3); string text = DisplayServer.ClipboardGet(); Check(Net.Invite.Find(text)?.Answer == false, "Einladung in der Zwischenablage"); await Shot(broker == "" ? "22-einladen" : "22-einladen-vermittler");
            // Aus Versehen die eigene Einladung eingefügt
            await Gui(bx + 746, by + 201); await Frames(3); Check(App.I.Guests.Visitors.Length == 0, "die eigene Einladung ist keine Antwort"); await Shot("22-einladen-verwechselt"); System.IO.File.WriteAllText(F("einladung.neu"), text); System.IO.File.Move(F("einladung.neu"), F("einladung"), true);
            if (broker == "") { Check(await Until(() => System.IO.File.Exists(F("antwort")) && System.IO.File.GetLastWriteTimeUtc(F("antwort")) > begun, 60), "Antwort des Gastes ist da"); DisplayServer.ClipboardSet(System.IO.File.ReadAllText(F("antwort"))); await Gui(bx + 400, by + 201); await Tap(Key.Backspace); await Gui(bx + 746, by + 201); }
            Check(await Until(() => broker == "" ? App.I.Guests.Visitors.Length == 1 && App.I.Guests.Visitors[0].Here : App.I.Client.Setup.Slots.Count(q => q.Type == SlotType.Human) > 1, 30), "Gast und Gastgeber haben sich gefunden"); await Until(() => App.I.Client.Pings.Any(v => v > 0), 4); await Frames(6); await Shot("22-einladen-gast"); await Gui(bx + 746, by + 596 - 33); await Frames(3); Check(!App.I.Inviting, "Tafel zu");
        }
    }
}
