using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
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
            try { await Run(); } catch (Exception e) { bad++; GD.PrintErr("FEHLER " + e); }
            GD.Print(bad == 0 ? "PROBELAUF BESTANDEN" : "PROBELAUF: " + bad + " FEHLER"); GetTree().Quit(bad == 0 ? 0 : 1);
        }
        void Check(bool ok, string what) { GD.Print((ok ? "  ok      " : "  FEHLER  ") + what); if (!ok) bad++; }
        async Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        async Task<bool> Until(Func<bool> f, float sec) { float t = App.Now; while (!f()) { if (App.Now - t > sec) return false; await Frames(1); } return true; }
        async Task Shot(string name) { await Frames(3); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(Folder + "/" + name + ".png"); }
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
            if (Part != "spaet" && Part != "menue" && Part != "partie") Options.Detail = 0; if (Part == "partie") Options.Detail = 1;     // Rechner ohne Grafikkarte zeichnen das Gras sehr langsam
            await Frames(10); float cx = Ui.W / 2;
            switch (Part)
            {
                case "galerie": await Gallery(); break;
                case "menue": await Menus(cx); break;
                case "partie": await Start(cx); await Play(cx); break;
                case "spaet": await Start(cx); await Late(); break;
                case "gastgeber": case "gast": case "nachzuegler": await Online(cx); break;
                default: Check(false, "unbekannter Abschnitt " + Part); break;
            }
        }
        /// <summary>Alle Modelle aus der Nähe, unabhängig von einer Partie.</summary>
        async Task Gallery()
        {
            var vp = new SubViewport { Size = new Vector2I(1600, 900), OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always }; AddChild(vp);
            var cam = new Camera3D { Fov = 30 }; vp.AddChild(cam); cam.Current = true; App.Light(vp);
            var root = new Node3D(); vp.AddChild(root); var lit = Util.Lit(); var leaf = Util.Shaded("foliage");
            async Task Take(string name, Vector3 look, float dist, float pitch, System.Collections.Generic.List<(Kind k, int owner, Faction f, int v, float x, float z, float yaw)> set)
            {
                foreach (var c in root.GetChildren()) c.QueueFree();
                var ground = new Art.MeshData(); ground.At(0, -.1f, 0).Box(40, .1f, 40, new Art.Rgb(0x86A552, Art.Mat.Grass)); root.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(ground), MaterialOverride = lit });
                foreach (var (k, o, f, v, x, z, yaw) in set) { var n = new Node3D { Position = Util.At(x, 0, z), Rotation = Util.Yaw(yaw) }; root.AddChild(n); ModelCache.Spawn(ModelCache.Get(k, o, f, v), n, k == Kind.Tree || k == Kind.Berries || k == Kind.Field ? leaf : lit); }
                int tris = 0; foreach (var e in set) foreach (var me in ModelCache.Get(e.k, e.owner, e.f, e.v).Meshes) tris += me.SurfaceGetArrayLen(0) / 3; GD.Print($"  Info: {name} {tris / set.Count} Dreiecke je Modell");
                cam.Position = look + new Vector3(0, Mathf.Sin(pitch), Mathf.Cos(pitch)) * dist; cam.LookAt(look); await Frames(4); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); vp.GetTexture().GetImage().SavePng(Folder + "/" + name + ".png");
            }
            var l = new System.Collections.Generic.List<(Kind, int, Faction, int, float, float, float)>(); int i = 0;
            foreach (var k in new[] { Kind.Settler, Kind.Spearman, Kind.Swordsman, Kind.Archer, Kind.Healer, Kind.Thresher, Kind.Hammerer, Kind.Harpooner, Kind.Stalker }) l.Add((k, i % 8, Faction.Talweber, i, -3.2f + .8f * i++, 0, 165 + 8 * (i % 3)));
            await Take("g1-fusstruppen", new Vector3(0, .42f, 0), 6.6f, .22f, l);
            l.Clear(); i = 0; foreach (var k in new[] { Kind.Scout, Kind.Rider, Kind.HorseArcher, Kind.SunRider, Kind.Ram, Kind.Catapult }) l.Add((k, i, Faction.Talweber, i, -3.6f + 1.45f * i++, 0, 140));
            await Take("g2-reiter", new Vector3(0, .6f, 0), 7.6f, .3f, l);
            l.Clear(); for (i = 0; i < 6; i++) { l.Add((Kind.Hall, i, (Faction)i, 0, (i % 3 - 1) * 5f, i < 3 ? 2.6f : -2.4f, 200)); }
            await Take("g3-hallen", new Vector3(0, .6f, .3f), 23, .6f, l);
            l.Clear(); i = 0; foreach (var k in new[] { Kind.Barracks, Kind.Range, Kind.Stable, Kind.Workshop, Kind.Market, Kind.Smithy, Kind.Hut, Kind.Depot }) { l.Add((k, 2, Faction.Talweber, 1, (i % 4 - 1.5f) * 3.7f, i < 4 ? 2.1f : -1.9f, 200)); i++; }
            await Take("g4-gebaeude", new Vector3(0, .5f, 0), 21, .62f, l);
            l.Clear(); for (i = 0; i < 6; i++) l.Add((Kind.Hut, i, (Faction)i, i, (i - 2.5f) * 2.3f, 1.8f, 200)); l.Add((Kind.Tower, 1, Faction.Sonnenhof, 0, -5, -1, 180)); for (i = 0; i < 4; i++) l.Add((i == 2 ? Kind.Gate : Kind.Wall, 1, Faction.Sonnenhof, i, -4 + i, -1, 180)); l.Add((Kind.Field, 0, Faction.Talweber, 0, 1.6f, -1, 180)); l.Add((Kind.Marker, 4, Faction.Talweber, 0, 4, -1, 180));
            await Take("g5-klein", new Vector3(0, .5f, .2f), 17, .5f, l);
            l.Clear(); for (i = 0; i < 6; i++) l.Add((Kind.Tree, -1, Faction.Talweber, i, (i - 2.5f) * 1.5f, .8f, 0)); for (i = 0; i < 2; i++) { l.Add((Kind.Berries, -1, Faction.Talweber, i, -3 + i * 1.1f, -1, 0)); l.Add((Kind.StoneRock, -1, Faction.Talweber, i, -.6f + i * 1.1f, -1, 0)); l.Add((Kind.SilverRock, -1, Faction.Talweber, i, 1.8f + i * 1.1f, -1, 0)); }
            await Take("g6-natur", new Vector3(0, .7f, 0), 11, .35f, l);
        }
        async Task Menus(float cx)
        {
            await Shot("01-hauptmenue");
            await Gui(cx, 253 + 58 * 4); await Shot("02-hilfe"); await Gui(cx, Ui.H / 2 + 360 - 35);
            await Gui(cx, 253 + 58 * 3); await Shot("03-optionen"); await Gui(cx, 195 + 466 - 35);
            await Gui(cx, 253 + 58); await Shot("04-mehrspieler"); await Gui(cx - 430 + 114, 195 + 500 - 40);
            await Gui(cx, 253); await Shot("05-einzelspiel"); await Gui(cx - 430 + 114, 195 + 490 - 40);
            await Gui(cx, 253 + 58 * 2); await Shot("06-laden-leer");
        }
        async Task Start(float cx)
        {
            await Gui(cx, 253); await Gui(cx - 430 + 355, 195 + 490 - 40); await Gui(cx + 430 - 130, 195 + 490 - 40);
            Check(await Until(() => App.I.Match != null, 20), "Einzelspiel mit sieben Computergegnern gestartet");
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
            await Click(On(hall, 1)); Check(m.Selection.Count == 1 && m.Selection[0] == hall, "Klick wählt die Markhalle");
            await Tap(Key.Q); Check(await Until(() => hall.Queue.Count > 0, 5), "Siedler in Ausbildung"); await Shot("08-markhalle");
            Vector2 lo = new Vector2(70, 70), hi = new Vector2(Ui.W - 70, Ui.H - 260) * Ui.Scale;
            Input.ParseInputEvent(new InputEventMouseButton { Position = lo, ButtonIndex = MouseButton.Left, Pressed = true }); await Frames(2);
            Input.ParseInputEvent(new InputEventMouseMotion { Position = hi, GlobalPosition = hi }); await Frames(2);
            Input.ParseInputEvent(new InputEventMouseButton { Position = hi, ButtonIndex = MouseButton.Left, Pressed = false }); await Frames(2);
            Check(m.Selection.Count >= 3 && m.Selection.TrueForAll(e => e.IsUnit && e.Owner == m.Me), "Rahmen wählt mehrere eigene Einheiten: " + m.Selection.Count);
            await Tap(Key.Enter); await Type("Grüße!"); await Tap(Key.Enter);
            Check(await Until(() => m.Client.Chat.Exists(c => c.text == "Grüße!"), 5), "Nachricht mit Umlauten gesendet");
            var f0 = m.Rig.Focus; Input.ParseInputEvent(new InputEventKey { Keycode = Key.Right, PhysicalKeycode = Key.Right, Pressed = true }); await Frames(12);
            Input.ParseInputEvent(new InputEventKey { Keycode = Key.Right, PhysicalKeycode = Key.Right, Pressed = false }); Check((m.Rig.Focus - f0).Length() > .3f, "Pfeiltaste bewegt die Kamera");
            var other = new Vector2(w.Size * .5f, w.Size * .5f); await Gui(Ui.W - 131, Ui.H - 126); Check((m.Rig.Focus - other).Length() < w.Size * .12f, "Klick auf die Übersichtskarte springt zur Mitte");
            await Tap(Key.F5); int saved = w.Tick; await Tap(Key.Escape); Check(m.Hud.Modal, "Esc öffnet das Menü"); await Shot("09-menue"); App.I.Leave(); await Frames(10); Check(App.I.Match == null, "zurück im Hauptmenü");
            await Gui(cx, 253 + 58 * 2); await Shot("10-laden"); await Gui(cx - 60, 195 + 76);
            Check(await Until(() => App.I.Match != null && App.I.Match.W.Tick > saved, 30), "Spielstand geladen und läuft weiter");
        }
        /// <summary>Partie im Schnelldurchlauf ohne Bildausgabe, danach entwickelte Siedlungen ansehen.</summary>
        async Task Late()
        {
            var m = App.I.Match; var w = m.W; m.View.Vision.RevealAll = true; RenderingServer.RenderLoopEnabled = false;
            float t0 = App.Now; int f0 = 0; await Until(() => { m.Client.Speed = 60; f0++; return w.Tick > 13000 || w.Over; }, 60); GD.Print($"  Info: {(App.Now - t0) * 1000 / f0:0.0} ms je Bild ohne Zeichnen, davon Darstellung {App.ViewMs / f0:0.0} ms, Tick {w.Tick}"); m.Client.Speed = 1; RenderingServer.RenderLoopEnabled = true; m.Hud.ShowEnd = false;
            int busy = 1; foreach (var p in w.Players) if (p.Pop > w.Players[busy].Pop) busy = p.Id;
            m.Rig.JumpTo(w.Players[busy].StartX, w.Players[busy].StartY); await Frames(4); await Shot("11-siedlung"); m.Rig.Zoom(12); await Frames(3); await Shot("13-nah"); m.Rig.Zoom(24);
            for (int i = 0; i < w.Size * w.Size; i++) if (w.Ground[i] == Ground.Water && i % w.Size > 12 && i / w.Size > 12 && w.Ground[i + 3] == Ground.Water && w.Ground[i + 3 * w.Size] == Ground.Water) { m.Rig.JumpTo(i % w.Size, i / w.Size); m.Rig.Zoom(17); await Frames(3); await Shot("14-wasser"); m.Rig.Zoom(24); break; }
            var fight = w.Units.Find(u => u.Target != 0 && w.Get(u.Target) is Entity t && t.Owner >= 0 && w.Hostile(u.Owner, t.Owner));
            if (fight != null) { m.Rig.JumpTo(fight.X * Util.F, fight.Y * Util.F); await Frames(3); await Shot("12-kampf"); }
            Check(w.Tick > 6000, "Schnelldurchlauf bis Tick " + w.Tick);
            GD.Print($"  Info: {w.Units.Count} Einheiten, {w.Buildings.Count} Gebäude, {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)} Zeichenaufrufe, Kampf im Bild: {fight != null}");
        }
        /// <summary>Drei Programme spielen dieselbe Partie; Prüfsummen bei Tick 700 müssen übereinstimmen.</summary>
        async Task Online(float cx)
        {
            string F(string n) => Folder + "/" + n; bool host = Part == "gastgeber";
            if (Part == "nachzuegler") Check(await Until(() => System.IO.File.Exists(F("laeuft")), 90), "Partie läuft schon");
            await Gui(cx, 253 + 58);
            if (host) await Gui(cx + 268, 195 + 75);
            else
            {
                if (Part == "gast") await Until(() => System.IO.File.Exists(F("offen")), 60);
                await Gui(cx - 430 + 340, 195 + 390); await Type("127.0.0.1"); await Gui(cx - 430 + 748, 195 + 390);
            }
            if (Part != "nachzuegler")
            {
                Check(await Until(() => App.I.Client?.State == Net.ClientState.Lobby && App.I.Client.Setup != null, 20), "Warteraum erreicht");
                if (host)
                {
                    System.IO.File.WriteAllText(F("offen"), ""); int guest = -1;
                    Check(await Until(() => { for (int i = 1; i < 8; i++) if (App.I.Client.Setup.Slots[i].Type == SlotType.Human && App.I.Client.Ready[i]) guest = i; return guest > 0; }, 60), "Gast beigetreten und bereit");
                    await Gui(cx - 430 + 355, 195 + 645 - 39); Check(await Until(() => System.Array.TrueForAll(App.I.Client.Setup.Slots, s => s.Type != SlotType.Open), 5), "offene Plätze an Computer vergeben"); await Shot("20-warteraum"); await Gui(cx + 430 - 129, 195 + 645 - 39);
                }
                else await Gui(cx + 430 - 129, 195 + 645 - 39);
            }
            Check(await Until(() => App.I.Match != null, 60), "Partie gestartet"); var m = App.I.Match; var w = m.W; uint sum = 0;
            void Tick() { if (w.Tick == 700) sum = w.Checksum(); if (host && w.Tick == 200) System.IO.File.WriteAllText(F("laeuft"), ""); }
            m.Client.Ticked += Tick;
            Check(await Until(() => !m.Client.CatchingUp && w.Players[m.Me].Active && !w.Players[m.Me].IsAi, 40), "aktiv dabei als Platz " + (m.Me + 1) + " ab Tick " + w.Tick);
            await Frames(10); var s = w.Units.Find(u => u.Owner == m.Me && u.Kind == Kind.Settler);
            if (s != null) { m.Rig.JumpTo(s.X * Util.F, s.Y * Util.F); await Frames(3); await Click(On(s)); var g = On(s) + new Vector2(-120, 60); await Click(g, MouseButton.Right); }
            m.Client.Say("Hallo von " + Part);
            RenderingServer.RenderLoopEnabled = false; Check(await Until(() => sum != 0, 70), "Tick 700 erreicht"); RenderingServer.RenderLoopEnabled = true; await Shot("21-" + Part);
            System.IO.File.WriteAllText(F("summe-" + Part), sum.ToString());
            Check(await Until(() => System.IO.Directory.GetFiles(Folder, "summe-*").Length == 3, 60), "alle drei fertig");
            foreach (var f in System.IO.Directory.GetFiles(Folder, "summe-*")) Check(System.IO.File.ReadAllText(f) == sum.ToString(), "gleiche Prüfsumme wie " + System.IO.Path.GetFileName(f).Substring(6));
            Check(!m.Client.Desync, "keine Abweichung gemeldet"); await Frames(60);
        }
    }
}
