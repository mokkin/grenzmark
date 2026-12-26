using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Schiffe, Häfen und Seegefechte im Bild.</summary>
    sealed partial class SelfTest
    {
        /// <summary>Alle Schiffe aus der Nähe, mit gesetzten und geborgenen Segeln; NUR wählt ein Bild, NAH holt eine Stelle heran.</summary>
        async Task Shipyard()
        {
            var vp = new SubViewport { Size = new Vector2I(1600, 900), OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always }; AddChild(vp); var cam = new Camera3D { Fov = 30 }; vp.AddChild(cam); cam.Current = true; App.Light(vp); var crowd = new Crowd(); vp.AddChild(crowd);
            var sea = new MeshData(); sea.At(0, -.1f, 0).Box(60, .1f, 60, new Rgb(0x24485A)); vp.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(sea), MaterialOverride = Util.Lit() });
            async Task Take(string name, Vector3 look, float dist, float pitch, params (Kind k, int owner, float x, float z, float yaw, float t, Action<Act, float> set)[] ships)
            {
                if (OS.GetEnvironment("NUR") is string only && only != "" && !name.Contains(only)) return; void Fill() { foreach (var (k, o, x, z, yaw, t, set) in ships) crowd.Draw(ModelCache.Get(k, o, Faction.Boehmen, 0), new Transform3D(Basis.FromEuler(Util.Yaw(yaw)), Util.At(x, 0, z)), Until(k, 3, t, set), OS.GetEnvironment("GROB") != ""); crowd.Flush(); }
                if (OS.GetEnvironment("NAH") is string near && near.Split(',') is { Length: >= 4 } q) { look = new Vector3(q[0].ToFloat(), q[1].ToFloat(), q[2].ToFloat()); dist = q[3].ToFloat(); if (q.Length > 4) pitch = Mathf.DegToRad(q[4].ToFloat()); }
                cam.Position = look + new Vector3(0, Mathf.Sin(pitch), Mathf.Cos(pitch)) * dist; cam.LookAt(look); Fill(); await Frames(2); Fill(); await Frames(2); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); vp.GetTexture().GetImage().SavePng(Folder + "/" + name + ".png"); Check(true, name);
            }
            async Task Port(string name, Vector3 look, float dist, float pitch, params (Kind k, int owner, Faction f, int v, float x, float z, float yaw)[] houses)
            {
                if (OS.GetEnvironment("NUR") is string only && only != "" && !name.Contains(only)) return; var all = new Node3D { Position = Vector3.Up * -Terrain.WaterLevel }; vp.AddChild(all);
                foreach (var (k, o, f, v, x, z, yaw) in houses) { var go = new Node3D { Position = Util.At(x, 0, z), Rotation = Util.Yaw(yaw) }; all.AddChild(go); ModelCache.Spawn(ModelCache.Get(k, o, f, v), go, Util.Lit()); }
                if (OS.GetEnvironment("NAH") is string near && near.Split(',') is { Length: >= 4 } q) { look = new Vector3(q[0].ToFloat(), q[1].ToFloat(), q[2].ToFloat()); dist = q[3].ToFloat(); if (q.Length > 4) pitch = Mathf.DegToRad(q[4].ToFloat()); }
                cam.Position = look + new Vector3(0, Mathf.Sin(pitch), Mathf.Cos(pitch)) * dist; cam.LookAt(look); await Frames(3); await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); vp.GetTexture().GetImage().SavePng(Folder + "/" + name + ".png"); Check(true, name); all.QueueFree(); await Frames(1);
            }
            Action<Act, float> Sail(float speed, float wind) => (a, t) => { a.Moving = true; a.Speed = speed; a.Wind = wind; }; Action<Act, float> Calm = (a, t) => { a.Wind = 40; };
            Action<Act, float> Fishing = (a, t) => { a.Wind = 40; a.Working = true; a.Cargo = .8f; a.Beat = ((t / 2.4f) % 1 + 1) % 1; }; Action<Act, float> Attack(float cool, float aim) => (a, t) => { Hit(cool, 0)(a, t); a.Aim = aim; a.Wind = 30; };
            await Port("w0-hafen", new Vector3(0, .5f, 0), 8.6f, .62f, (Kind.Harbor, 1, Faction.Boehmen, 0, -1.9f, 0, 205), (Kind.Harbor, 4, (Faction)3, 1, 2.1f, 0, 160));
            await Port("w0-reuse", new Vector3(0, .1f, 0), 4.6f, .62f, (Kind.Weir, 1, Faction.Boehmen, 0, -1.2f, 0, 200), (Kind.Weir, 4, (Faction)3, 1, 1.2f, 0, 20));
            await Take("w1-kahn", new Vector3(0, .45f, 0), 4.6f, .3f, (Kind.FishingBoat, 1, -1.15f, 0, 130, 1, Sail(1.2f, 30)), (Kind.FishingBoat, 4, .35f, 0, 215, 1.7f, Fishing), (Kind.FireShip, 0, 1.75f, 0, 130, 1, Sail(1.7f, -30)));
            await Take("w2-last", new Vector3(0, .5f, 0), 5.6f, .32f, (Kind.Ferry, 0, -1.5f, 0, 125, 1, Sail(1.4f, 30)), (Kind.Ferry, 3, 1.3f, 0, 215, 1.7f, (a, t) => { a.Wind = 40; a.Bridge = 1; }));
            await Take("w3-kogge", new Vector3(0, .95f, 0), 6.6f, .25f, (Kind.Cog, 1, -1.7f, 0, 125, 1, Sail(1.4f, 30)), (Kind.Cog, 4, 1.4f, 0, 50, 1.7f, Calm));
            await Take("w4-donner", new Vector3(0, 1.1f, 0), 7.6f, .25f, (Kind.ThunderCog, 1, -1.9f, 0, 125, 1, Sail(1.1f, 30)), (Kind.ThunderCog, 0, 1.7f, 0, 215, 2.2f, Attack(7, 40)));
            await Take("w5-lang", new Vector3(0, .6f, 0), 6.0f, .32f, (Kind.Longship, 1, -1.6f, 0, 125, 1.1f, Sail(1.8f, 30)), (Kind.Longship, 4, 1.4f, 0, 215, 1.2f, Attack(2, -30)));
            await Take("w9-drachenschiff", new Vector3(0, .8f, 0), 7.4f, .3f, (Kind.Drekkar, 0, -1.8f, 0, 125, 1.1f, Sail(1.8f, 30)), (Kind.Drekkar, 3, 1.6f, 0, 215, 1.2f, Attack(2, -30)));
            await Take("w10-drachen", new Vector3(0, .75f, 0), 8.4f, .3f, (Kind.Longship, 1, -2.6f, .2f, 60, 1.1f, Sail(1.8f, 30)), (Kind.Drekkar, 0, .2f, 0, 60, 1.3f, Sail(1.8f, 30)), (Kind.Drekkar, 4, 3.1f, 0, 320, 1.7f, Calm));
            await Take("w6-dromone", new Vector3(0, .7f, 0), 6.2f, .3f, (Kind.Dromon, 2, -1.7f, 0, 125, 1.1f, Sail(1.5f, 50)), (Kind.Dromon, 1, 1.4f, 0, 215, 1.2f, Attack(.8f, -20)));
            await Take("w7-heck", new Vector3(0, .8f, 0), 9.6f, .3f, (Kind.Cog, 1, -3.4f, 0, 320, 1, Sail(1.4f, 20)), (Kind.ThunderCog, 2, -.9f, 0, 320, 1, Sail(1.4f, -30)), (Kind.Longship, 0, 1.6f, 0, 320, 1, Sail(1.4f, 30)), (Kind.Dromon, 3, 4f, 0, 320, 1, Sail(1.4f, -50)));
            await Take("w8-untergang", new Vector3(0, .8f, 0), 9.6f, .3f, (Kind.Cog, 1, -3.4f, 0, 120, .8f, Fall()), (Kind.Longship, 2, -.9f, 0, 120, 1.4f, Fall()), (Kind.Dromon, 0, 1.6f, 0, 120, 1.9f, Fall()), (Kind.Drekkar, 3, 4.3f, 0, 120, 1.3f, Fall()));
        }
        // ------------------------------------------------------------ Echte Partien auf See
        Match sea; Entity port;
        async Task View(string name, float x, float y, float zoom, float yaw = 0) { if (OS.GetEnvironment("NUR") is { Length: > 0 } only && !name.Contains(only)) return; sea.Rig.JumpTo(x, y); sea.Rig.Zoom(zoom); sea.Rig.Yaw = yaw; Engine.TimeScale = .02; await Frames(6); await Shot(name); Engine.TimeScale = 1; }
        /// <summary>Lässt die Partie eine Weile laufen, ohne zu zeichnen; dazwischen steht sie still.</summary>
        async Task Sail(float sec, Func<bool> until = null, float speed = 1)
        {
            sea.View.Still = false; sea.Client.Paused = false; sea.Client.Speed = speed; RenderingServer.RenderLoopEnabled = false; int end = sea.W.Tick + (int)(sec * Defs.TicksPerSecond); await Until(() => until != null && until() || sea.W.Tick >= end, sec / speed * 3 + 5);
            RenderingServer.RenderLoopEnabled = !lazy; sea.Client.Speed = 1; sea.Client.Paused = true; sea.View.Still = true; await Frames(1);
        }
        Entity Launch(Kind k, float x, float y, int owner, float course = 0) { var e = sea.W.AddUnit(k, owner, (int)(x * 1024), (int)(y * 1024)); e.Course = (int)(course * 1024 / 360) & 1023; return e; }
        void Send(Cmd c, IEnumerable<Entity> who, Entity target = null, float x = 0, float y = 0, byte arg = 0) { foreach (var g in new List<Entity>(who)) sea.W.Execute(new Command { Type = c, Player = (byte)g.Owner, Ids = new[] { g.Id }, Target = target == null ? 0 : target.Id, X = (int)(x * 1024), Y = (int)(y * 1024), Arg = arg }); }
        /// <summary>Nächstes offenes Wasser mit r Feldern Platz nach allen Seiten.</summary>
        Vector2 Roads(float px, float py, int r)
        {
            var w = sea.W; int n = w.Size; var best = new Vector2(-1, -1); float bd = 1e9f; bool Open(int x, int y) { for (int b = -r; b <= r; b++) for (int a = -r; a <= r; a++) if (!w.InMap(x + a, y + b) || w.Ground[(y + b) * n + x + a] != Ground.Water) return false; return true; }
            for (int y = r + 2; y < n - r - 2; y++) for (int x = r + 2; x < n - r - 2; x++) { float d = new Vector2(x - px, y - py).Length(); if (d < bd && Open(x, y)) { bd = d; best = new Vector2(x, y); } } return best;
        }
        /// <summary>Inselkarte mit vier Spielern, alles aufgedeckt, und ein eigener Hafen.</summary>
        async Task<bool> Isles()
        {
            var mid = GetViewport().GetVisibleRect().Size / 2; Input.ParseInputEvent(new InputEventMouseMotion { Position = mid, GlobalPosition = mid }); // Sonst schiebt der Zeiger in der Ecke die Karte weg
            var s = new GameSetup { Seed = OS.GetEnvironment("SAAT") is { Length: > 0 } seed ? uint.Parse(seed) : 11, Map = MapType.Inseln, PointLimit = 0 }; for (int i = 0; i < GameSetup.MaxPlayers; i++) s.Slots[i] = new Slot { Type = SlotType.Closed, Team = (byte)i };
            s.Slots[0] = new Slot { Type = SlotType.Human, Faction = Faction.Normannen }; for (int i = 1; i < 4; i++) s.Slots[i] = new Slot { Type = SlotType.Ai, Name = "Computer " + (i + 1), Team = (byte)i, Faction = (Faction)(i + 1), AiLevel = 0 }; App.I.StartSolo(s); Check(await Until(() => App.I.Match != null, 20), "Partie auf einer Inselkarte gestartet");
            sea = App.I.Match; var w = sea.W; int n = w.Size, me = sea.Me; Check(sea.Log.Exists(l => l.text.Contains("Ein Hafen am Ufer")), "Hinweis auf den Hafen zum Spielbeginn"); if (Part == "seefahrt") { await Frames(6); await Shot("h0-beginn"); } sea.View.Vision.RevealAll = true; sea.Client.Paused = true; Sky.Fixed = Sky.Noon; App.Clean = true; sea.Log.Clear(); foreach (var p in w.Players) p.Era = 3; await Frames(4);
            var home = w.Players[me]; int hx = -1, hy = -1; float hd = 1e9f; for (int y = 2; y < n - 5; y++) for (int x = 2; x < n - 5; x++) if (w.CanPlace(me, Kind.Harbor, x, y)) { float d = new Vector2(x + 1.5f - home.StartX, y + 1.5f - home.StartY).Length(); if (d < hd) { hd = d; hx = x; hy = y; } }
            Check(hx >= 0, "Platz für einen Hafen gefunden"); if (hx < 0) return false; port = w.AddBuilding(Kind.Harbor, me, hx, hy, true); for (int i = 0; i < 4; i++) home.Stock[i] += 5000; return true;
        }
        /// <summary>Hafen, Fischerei und eine Flotte unter Segeln.</summary>
        async Task Sea()
        {
            if (!await Isles()) return; var w = sea.W; int n = w.Size, me = sea.Me; var home = w.Players[me]; int dx = World.SX[port.Facing], dy = World.SY[port.Facing]; float px = port.X * Util.F, py = port.Y * Util.F;
            Entity shoal = null; float sd = 1e9f; foreach (var e in w.Nodes) if (e.Kind == Kind.Shoal) { float d = new Vector2(e.X * Util.F - px, e.Y * Util.F - py).Length(); if (d < sd) { sd = d; shoal = e; } } float fx = shoal.X * Util.F, fy = shoal.Y * Util.F;
            var boats = new List<Entity>(); for (int i = 0; i < 3; i++) boats.Add(Launch(Kind.FishingBoat, fx + 1.3f * (i - 1), fy + (i == 1 ? 1.6f : -.6f), me, 90 * i)); Send(Cmd.Gather, boats, shoal); w.Execute(new Command { Type = Cmd.Train, Player = (byte)me, Ids = new[] { port.Id }, Arg = (byte)Kind.Cog });
            var angler = new List<Entity>(); foreach (var e in w.Nodes) if (e.Kind == Kind.ShoreFish && angler.Count < 2 && new Vector2(e.X * Util.F - home.StartX, e.Y * Util.F - home.StartY).Length() < 30) { var u = w.Units.Find(q => q.Owner == me && q.Kind == Kind.Settler && !angler.Contains(q)); if (u != null) { angler.Add(u); Send(Cmd.Gather, new[] { u }, e); } }
            await Sail(1.5f); await View("s0-karte", n / 2f, n / 2f, 60); await View("s1-hafen", px + dx * 1.5f, py + dy * 1.5f, 13, 30); await View("s2-schwarm", fx, fy, 12, -20); await Sail(9); await View("s3-fischer", fx, fy, 8, 20); await View("s3-helling", px + dx * .5f, py + dy * .5f, 6.5f, 200);
            await Sail(22, () => angler.Count > 0 && angler.TrueForAll(u => u.Working), 2); if (angler.Count > 0 && angler[0].Working) { var a = angler[0]; await Sail(2.6f); await View("s4-angler", a.X * Util.F, a.Y * Util.F, 6.5f, 40); } else GD.Print("  Info: kein Uferfisch in der Nähe");
            var o = Roads(px, py, 6); Check(o.X >= 0, $"offenes Wasser bei {o.X}|{o.Y}"); var fleet = new List<Entity>(); var kinds = new[] { Kind.Cog, Kind.Longship, Kind.ThunderCog, Kind.Dromon, Kind.Ferry }; for (int i = 0; i < kinds.Length; i++) fleet.Add(Launch(kinds[i], o.X - 5.2f + i % 2 * 1.6f, o.Y - 5.6f + 2.8f * i, me, 0));
            foreach (var e in fleet) Send(Cmd.Move, new[] { e }, null, o.X + 5.5f, e.Y * Util.F); await Sail(4.2f); await View("s5-flotte", o.X, o.Y, 17, 25); await Sail(.8f); var lead = fleet[0]; await View("s6-kogge", lead.X * Util.F, lead.Y * Util.F, 7.5f, 60);
        }
        /// <summary>Bedienung der Seefahrt mit Maus und Tasten: Hafen setzen, Schiffe bauen, fischen, eine Reuse setzen, einschiffen und landen.</summary>
        async Task Seamanship()
        {
            if (!await Isles()) return; App.Clean = false; await Sail(1); var w = sea.W; int n = w.Size, me = sea.Me, team = w.TeamOf(me); int dx = World.SX[port.Facing], dy = World.SY[port.Facing]; Vector2 At(Entity e) => new Vector2(e.X, e.Y) * Util.F; var quay = At(port); bool Told(string s) => sea.Log.Exists(l => l.text.Contains(s));
            async Task Look(Vector2 p, float zoom, float yaw = 0) { sea.Rig.JumpTo(p.X, p.Y); sea.Rig.Zoom(zoom); sea.Rig.Yaw = yaw; await Frames(3); }
            Vector2 Over(float x, float y) { sea.Rig.Project(new Vector3(x, 0, -y), out var p); return p; } void Point(Vector2 p) => Input.ParseInputEvent(new InputEventMouseMotion { Position = p, GlobalPosition = p });

            // Hafen: Der Zeiger steht zwei Felder landeinwärts, der Umriss rastet am Ufer ein
            var hand = w.Units.Find(u => u.Owner == me && u.Kind == Kind.Settler); await Look(At(hand), 16); await Click(On(hand)); Check(sea.Selection.Contains(hand), "Klick wählt den Siedler"); await Tap(Key.U); Check(sea.Placing == Kind.Harbor, "Taste U wählt den Hafen");
            int hx = -1, hy = -1; float hd = 1e9f; for (int y = 2; y < n - 5; y++) for (int x = 2; x < n - 5; x++) if (w.CanPlace(me, Kind.Harbor, x, y)) { float d = (new Vector2(x + 1.5f, y + 1.5f) - quay).Length(); if (d > 6 && d < hd) { hd = d; hx = x; hy = y; } }
            w.Quay(hx, hy, out int side); await Look(new Vector2(hx + 1.5f, hy + 1.5f), 14); Point(Over(hx + 1.5f - World.SX[side] * 2, hy + 1.5f - World.SY[side] * 2)); await Frames(3); await Shot("h1-hafen-setzen"); await Click(Over(hx + 1.5f - World.SX[side] * 2, hy + 1.5f - World.SY[side] * 2)); await Sail(1);
            var second = w.Buildings.Find(b => b.Kind == Kind.Harbor && b != port); Check(second != null && w.Quay(hx, hy, out _) == false, second == null ? "kein Hafen gesetzt" : $"Hafen eingerastet bei {second.TX}|{second.TY}, gesucht bei {hx}|{hy}, Seeseite {second.Facing}"); Check(hand.Order == Order.Build, "der Siedler geht ihn bauen");
            if (second != null) { int was = second.Progress; for (int i = 0; i < 3; i++) { second.Progress = second.Def.BuildTicks * i * 35 / 100; await Look(At(second), 9, 25); await Shot("h1-baustelle-" + i); } second.Progress = was; }

            // Fischerkahn mit Sammelpunkt auf einem Schwarm
            await Look(quay, 14); await Click(On(port, 1.2f)); Check(sea.Selection.Count == 1 && sea.Selection[0] == port, "Klick wählt den Hafen"); await Tap(Key.Q); await Tap(Key.E); await Sail(.6f); Check(port.Queue.Count == 2 && port.Queue[0].Kind == Kind.FishingBoat && port.Queue[1].Kind == Kind.Ferry, "Q und E geben Fischerkahn und Lastkahn in Auftrag"); await Shot("h2-hafen");
            Entity shoal = null; float sd = 1e9f; foreach (var e in w.Nodes) if (e.Kind == Kind.Shoal && (At(e) - quay).Length() < sd) { sd = (At(e) - quay).Length(); shoal = e; } await Look(At(shoal), 14); await Click(On(shoal, 0), MouseButton.Right); await Sail(.6f); Check(port.HasRally && port.RallyTarget == shoal.Id, "Rechtsklick setzt den Sammelpunkt auf den Schwarm");
            Entity boat = null, barge = null; await Sail(20, () => (boat = w.Units.Find(u => u.Owner == me && u.Kind == Kind.FishingBoat)) != null, 2); Check(boat != null && (boat.Order == Order.Gather), "der neue Kahn fährt von selbst zum Fischen"); if (boat == null) return; await Sail(30, () => boat.Working, 3); Check(boat.Working, "er holt das Netz ein");

            // Klick auf den Bug, nicht in die Mitte
            await Look(At(boat), 9, 30); float c = boat.Course * Mathf.Tau / 1024, half = boat.Def.Length * Util.F * .36f; var bow = sea.View.PosOf(boat, 1) + new Vector3(Mathf.Cos(c), .3f, -Mathf.Sin(c)) * new Vector3(half, 1, half); sea.Rig.Project(bow, out var at); await Click(at); Check(sea.Selection.Count == 1 && sea.Selection[0] == boat, "Klick auf den Bug wählt den Kahn"); await Shot("h3-kahn");
            await Tap(Key.Q); Check(sea.Placing == Kind.Weir, "Taste Q wählt die Reuse"); int wx = -1, wy = -1; float wd = 1e9f; for (int y = 2; y < n - 4; y++) for (int x = 2; x < n - 4; x++) if (w.CanPlace(me, Kind.Weir, x, y)) { float d = (new Vector2(x + 1, y + 1) - At(boat)).Length(); if (d > 2.5f && d < wd) { wd = d; wx = x; wy = y; } }
            await Look(new Vector2(wx + 1, wy + 1), 11); Point(Over(wx + 1, wy + 1)); await Frames(3); await Shot("h4-reuse-setzen"); await Click(Over(wx + 1, wy + 1)); await Sail(60, () => w.Buildings.Exists(b => b.Kind == Kind.Weir && b.Built) && boat.Working, 4); var weir = w.Buildings.Find(b => b.Kind == Kind.Weir); Check(weir != null && weir.Built, "Reuse gesetzt"); Check(weir != null && w.WorkerOf(weir) == boat, "der Kahn leert sie gleich selbst");
            if (weir != null) { await Look(At(weir), 9, 30); await Click(On(weir, .2f)); await Shot("h5-reuse"); }

            // Einschiffen auf Knopfdruck, Landung mit Rechtsklick
            await Sail(30, () => (barge = w.Units.Find(u => u.Owner == me && u.Kind == Kind.Ferry)) != null, 3); Check(barge != null, "Lastkahn fertig"); if (barge == null) return; var men = new List<Entity>(); foreach (var k in new[] { Kind.Swordsman, Kind.Swordsman, Kind.Archer, Kind.Archer, Kind.Spearman, Kind.Rider }) men.Add(w.AddUnit(k, me, (int)((quay.X - dx * 3 + dy * (men.Count % 3 - 1)) * 1024), (int)((quay.Y - dy * 3 + dx * (men.Count % 3 - 1) - dy * (men.Count / 3)) * 1024)));
            var rider = men[5]; var foe = w.Players[1]; int isle = w.IsleAt(foe.StartX, foe.StartY); await Look(At(rider), 10); await Click(On(rider, .6f)); sea.Context(new Vector2(foe.StartX + .5f, foe.StartY + .5f), null); await Sail(.4f); Check(Told("Lastkahn"), "Hinweis: Dorthin führt kein Landweg"); Send(Cmd.Stop, men);
            Send(Cmd.Move, new[] { barge }, null, quay.X + dx * 3.5f, quay.Y + dy * 3.5f); await Sail(30, () => barge.Order == Order.Idle, 3); await Look(At(barge), 11, 20); await Click(On(barge, .3f)); Check(sea.Selection.Count == 1 && sea.Selection[0] == barge, "Klick wählt den Lastkahn"); await Tap(Key.R); await Sail(60, () => men.TrueForAll(u => u.Inside == barge.Id), 3); Check(men.TrueForAll(u => u.Inside == barge.Id), $"Taste R ruft alle an Bord ({barge.Crew.Count})"); await Look(At(barge), 11, 20); await Shot("h6-an-bord");
            sea.Context(new Vector2(foe.StartX + .5f, foe.StartY + .5f), null); await Sail(4); await Look(At(barge), 14, 20); await Shot("h7-ueberfahrt"); await Sail(200, () => men.TrueForAll(u => u.Inside == 0), 4); Check(men.TrueForAll(u => u.Inside == 0 && w.IsleOf(u) == isle), "Rechtsklick auf die fremde Insel: Alle landen dort"); await Look(At(men[0]), 14); await Shot("h8-gelandet");

            // Wer nicht hinkommt, bekommt einen Hinweis; untätige Kähne zählen mit
            var knight = men[0]; var enemy = Launch(Kind.Cog, At(barge).X, At(barge).Y, 1); sea.Selection.Clear(); sea.Selection.Add(knight); sea.Log.Clear(); sea.Context(At(enemy), enemy); Check(Told("Schiffe treffen nur"), "Hinweis: Nahkämpfer erreichen kein Schiff"); sea.Selection.Clear(); sea.Selection.Add(barge); sea.Log.Clear(); sea.Context(At(enemy), enemy); Check(Told("keine Waffen"), "Hinweis: Der Lastkahn trägt keine Waffen");
            Send(Cmd.Stop, new[] { boat }); await Sail(.2f); int idle = sea.IdleCount; sea.SelectIdle(); Check(idle > 0 && w.Units.Exists(u => u == boat && u.Order == Order.Idle), $"untätige Siedler und Kähne: {idle}"); await Look(new Vector2(n / 2f, n / 2f), 60); await Shot("h9-karte"); // Erklärung in der Kopfleiste
            Input.ParseInputEvent(new InputEventMouseMotion { Position = new Vector2(60, 17) * Ui.Scale, GlobalPosition = new Vector2(60, 17) * Ui.Scale }); await Shot("h10-kopfleiste");
        }
        /// <summary>Einschiffen, Überfahrt, Landung; danach ein Seegefecht mit Brander, Untergang und Treibgut, zuletzt Reuse, Nacht und Hafenruine.</summary>
        async Task Battle()
        {
            if (!await Isles()) return; var w = sea.W; int n = w.Size, me = sea.Me; int dx = World.SX[port.Facing], dy = World.SY[port.Facing]; float px = port.X * Util.F, py = port.Y * Util.F; bool all = OS.GetEnvironment("NUR") is not { Length: > 0 } only || only.StartsWith("l");
            if (all)
            {
                var barge = Launch(Kind.Ferry, px + dx * 3.4f, py + dy * 3.4f, me, 90 * port.Facing); var men = new List<Entity>(); var band = new[] { Kind.Swordsman, Kind.Swordsman, Kind.Archer, Kind.Archer, Kind.Spearman, Kind.Spearman, Kind.Rider, Kind.Settler }; for (int i = 0; i < band.Length; i++) men.Add(w.AddUnit(band[i], me, (int)((px - dx * 2.4f + dy * (i % 4 - 1.5f) - dx * (i / 4)) * 1024), (int)((py - dy * 2.4f + dx * (i % 4 - 1.5f) - dy * (i / 4)) * 1024)));
                Send(Cmd.Board, men, barge); await Sail(40, () => men.FindAll(u => u.Inside != 0).Count >= 4, 2); await View("l1-einschiffen", barge.X * Util.F, barge.Y * Util.F, 8, 30); await Sail(40, () => men.TrueForAll(u => u.Inside != 0), 2); Check(men.TrueForAll(u => u.Inside != 0), $"alle {men.Count} an Bord");
                var foe = w.Players[1]; var to = new Vector2(foe.StartX, foe.StartY); Send(Cmd.Move, new[] { barge }, null, to.X, to.Y); await Sail(5); await View("l2-ueberfahrt", barge.X * Util.F, barge.Y * Util.F, 6.5f, 50); await Sail(150, () => men.FindAll(u => u.Inside == 0).Count >= 3, 4); await View("l3-landung", barge.X * Util.F, barge.Y * Util.F, 7.5f, -40); await Sail(30, () => men.TrueForAll(u => u.Inside == 0), 2); Check(men.TrueForAll(u => u.Inside == 0), "alle wieder an Land");
            }
            var o = Roads(px, py, 8); if (o.X < 0) o = Roads(px, py, 6); Check(o.X >= 0, $"offenes Wasser bei {o.X}|{o.Y}"); foreach (var p in w.Players) p.Techs[(int)Tech.Powder] = true;
            var ours = new List<Entity>(); var theirs = new List<Entity>(); (Kind, float, float)[] a = { (Kind.Cog, -5.5f, 3.6f), (Kind.Cog, -7f, .4f), (Kind.Longship, -4.5f, -2.4f), (Kind.ThunderCog, -7.6f, -5.2f), (Kind.Dromon, -4.4f, 6.4f) }, b = { (Kind.Cog, 5.2f, 4.4f), (Kind.Cog, 5.6f, 1.2f), (Kind.Cog, 4.8f, -2f), (Kind.Dromon, 4.2f, 7f), (Kind.ThunderCog, 7.2f, -5f), (Kind.FishingBoat, 7.4f, 2.8f) };
            foreach (var (k, x, y) in a) ours.Add(Launch(k, o.X + x, o.Y + y, me, 0)); foreach (var (k, x, y) in b) theirs.Add(Launch(k, o.X + x, o.Y + y, 1, 180)); Send(Cmd.AttackMove, ours, null, o.X + 3, o.Y); Send(Cmd.AttackMove, theirs, null, o.X - 3, o.Y);
            await Sail(4.5f); await View("g1-gefecht", o.X, o.Y, 15, 20); await Sail(20, () => ours.Exists(e => e.Kind == Kind.Dromon && w.Tick - e.LastAttackTick < 4)); var dr = ours[4]; await Sail(.35f); await View("g2-feuer", dr.X * Util.F, dr.Y * Util.F, 7, 40);
            var gun = ours[3]; await Sail(12, () => w.Tick - gun.LastAttackTick is >= 1 and < 4); await View("g3-breitseite", gun.X * Util.F, gun.Y * Util.F, 7.5f, 60); Entity lost = null; await Sail(70, () => (lost = ours.Concat(theirs).FirstOrDefault(e => e.Dead)) != null); if (lost != null) { await Sail(1.1f); await View("g4-untergang", lost.X * Util.F, lost.Y * Util.F, 7.5f, 30); await Sail(2.2f); await View("g5-treibgut", lost.X * Util.F, lost.Y * Util.F, 7.5f, 30); }
            var burner = Launch(Kind.FireShip, o.X - 1, o.Y + 2, me, 0); var mark = theirs.Find(e => !e.Dead) ?? Launch(Kind.Cog, o.X + 3, o.Y + 2, 1, 180); float bx = 0, by = 0; Send(Cmd.Attack, new[] { burner }, mark); await Sail(20, () => { if (burner.Dead) return true; bx = burner.X * Util.F; by = burner.Y * Util.F; return false; }); await Sail(.2f); await View("g6-brander", bx, by, 9, 30); await Sail(1.4f); await View("g7-brand", bx, by, 9, 30);
            foreach (var e in theirs) if (!e.Dead) Send(Cmd.Delete, new[] { e }); int wx = -1, wy = -1; float wd = 1e9f; for (int y = 2; y < n - 4; y++) for (int x = 2; x < n - 4; x++) if (w.CanPlace(me, Kind.Weir, x, y)) { float d = new Vector2(x - px, y - py).Length(); if (d > 3 && d < wd) { wd = d; wx = x; wy = y; } }
            if (wx >= 0) { var weir = w.AddBuilding(Kind.Weir, me, wx, wy, true); var kahn = Launch(Kind.FishingBoat, wx + 1 + dx * 2, wy + 1 + dy * 2, me, 0); Send(Cmd.Gather, new[] { kahn }, weir); await Sail(12, () => kahn.Working); await Sail(2); await View("r1-reuse", wx + 1, wy + 1, 6.5f, 30); }
            Sky.Fixed = .8f; await Sail(1); await View("n1-nacht", px + dx * 2, py + dy * 2, 11, 30); Sky.Fixed = Sky.Noon; Send(Cmd.Delete, new[] { port }); await Sail(3.5f); await View("z1-ruine", px + dx, py + dy, 9, 30);
        }
    }
}
