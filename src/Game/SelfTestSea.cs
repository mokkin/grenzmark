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
            await Take("w6-dromone", new Vector3(0, .7f, 0), 6.2f, .3f, (Kind.Dromon, 2, -1.7f, 0, 125, 1.1f, Sail(1.5f, 50)), (Kind.Dromon, 1, 1.4f, 0, 215, 1.2f, Attack(.8f, -20)));
            await Take("w7-heck", new Vector3(0, .8f, 0), 9.6f, .3f, (Kind.Cog, 1, -3.4f, 0, 320, 1, Sail(1.4f, 20)), (Kind.ThunderCog, 2, -.9f, 0, 320, 1, Sail(1.4f, -30)), (Kind.Longship, 0, 1.6f, 0, 320, 1, Sail(1.4f, 30)), (Kind.Dromon, 3, 4f, 0, 320, 1, Sail(1.4f, -50)));
            await Take("w8-untergang", new Vector3(0, .8f, 0), 9.6f, .3f, (Kind.Cog, 1, -3.4f, 0, 120, .8f, Fall()), (Kind.Longship, 2, -.9f, 0, 120, 1.4f, Fall()), (Kind.Dromon, 0, 1.6f, 0, 120, 1.9f, Fall()), (Kind.Ferry, 3, 4f, 0, 120, 1.2f, Fall()));
        }
        /// <summary>Echte Partie auf einer Seekarte: Hafen, Fischerei, Fahrt, Landung und Gefecht.</summary>
        async Task Sea()
        {
            var s = new GameSetup { Seed = OS.GetEnvironment("SAAT") is { Length: > 0 } seed ? uint.Parse(seed) : 11, Map = MapType.Inseln, PointLimit = 0 }; for (int i = 0; i < GameSetup.MaxPlayers; i++) s.Slots[i] = new Slot { Type = SlotType.Closed, Team = (byte)i };
            s.Slots[0] = new Slot { Type = SlotType.Human, Faction = Faction.Normannen }; for (int i = 1; i < 4; i++) s.Slots[i] = new Slot { Type = SlotType.Ai, Name = "Computer " + (i + 1), Team = (byte)i, Faction = (Faction)(i + 1), AiLevel = 0 }; App.I.StartSolo(s); Check(await Until(() => App.I.Match != null, 20), "Partie auf einer Inselkarte gestartet");
            var m = App.I.Match; var w = m.W; int n = w.Size, me = m.Me; m.View.Vision.RevealAll = true; m.Client.Paused = true; Sky.Fixed = Sky.Noon; App.Clean = true; m.Log.Clear(); foreach (var p in w.Players) p.Era = 3; await Frames(4); var mid = GetViewport().GetVisibleRect().Size / 2; Input.ParseInputEvent(new InputEventMouseMotion { Position = mid, GlobalPosition = mid });
            async Task Look(string name, float x, float y, float zoom, float yaw = 0) { m.Rig.JumpTo(x, y); m.Rig.Zoom(zoom); m.Rig.Yaw = yaw; await Frames(8); await Shot(name); }
            async Task Pass(float sec, Func<bool> until = null) { m.View.Still = false; m.Client.Paused = false; RenderingServer.RenderLoopEnabled = false; float t = App.Now; await Until(() => until != null && until() || App.Now - t > sec, sec + 1); RenderingServer.RenderLoopEnabled = !lazy; m.Client.Paused = true; m.View.Still = true; await Frames(1); }
            Entity Ship(Kind k, float x, float y, int owner, float course = 0) { var e = w.AddUnit(k, owner, (int)(x * 1024), (int)(y * 1024)); e.Course = (int)(course * 1024 / 360) & 1023; return e; }
            void Do(Cmd c, IEnumerable<Entity> who, Entity target = null, float x = 0, float y = 0, byte arg = 0) { foreach (var g in new List<Entity>(who)) w.Execute(new Command { Type = c, Player = (byte)g.Owner, Ids = new[] { g.Id }, Target = target == null ? 0 : target.Id, X = (int)(x * 1024), Y = (int)(y * 1024), Arg = arg }); }
            bool Open(float x, float y, int r) { for (int b = -r; b <= r; b++) for (int a = -r; a <= r; a++) { int q = (int)x + a, z = (int)y + b; if (!w.InMap(q, z) || w.Ground[z * n + q] != Ground.Water) return false; } return true; }

            // Hafen an der eigenen Küste, davor Kähne an den Schwärmen
            var home = w.Players[me]; int hx = -1, hy = -1; float hd = 1e9f; for (int y = 2; y < n - 5; y++) for (int x = 2; x < n - 5; x++) if (w.CanPlace(me, Kind.Harbor, x, y)) { float d = new Vector2(x + 1.5f - home.StartX, y + 1.5f - home.StartY).Length(); if (d < hd) { hd = d; hx = x; hy = y; } }
            Check(hx >= 0, "Platz für einen Hafen gefunden"); if (hx < 0) return; var port = w.AddBuilding(Kind.Harbor, me, hx, hy, true); int dx = World.SX[port.Facing], dy = World.SY[port.Facing]; float px = port.X * Util.F, py = port.Y * Util.F; home.Stock[1] += 5000; home.Stock[0] += 5000; home.Stock[2] += 5000; home.Stock[3] += 5000;
            Entity shoal = null; float sd = 1e9f; foreach (var e in w.Nodes) if (e.Kind == Kind.Shoal) { float d = new Vector2(e.X * Util.F - px, e.Y * Util.F - py).Length(); if (d < sd) { sd = d; shoal = e; } } float fx = shoal.X * Util.F, fy = shoal.Y * Util.F;
            var boats = new List<Entity>(); for (int i = 0; i < 3; i++) boats.Add(Ship(Kind.FishingBoat, fx + 1.3f * (i - 1), fy + (i == 1 ? 1.6f : -.6f), me, 90 * i)); Do(Cmd.Gather, boats, shoal); w.Execute(new Command { Type = Cmd.Train, Player = (byte)me, Ids = new[] { port.Id }, Arg = (byte)Kind.Cog });
            var angler = new List<Entity>(); foreach (var e in w.Nodes) if (e.Kind == Kind.ShoreFish && angler.Count < 2 && new Vector2(e.X * Util.F - home.StartX, e.Y * Util.F - home.StartY).Length() < 30) { var u = w.Units.Find(q => q.Owner == me && q.Kind == Kind.Settler && !angler.Contains(q)); if (u != null) { angler.Add(u); Do(Cmd.Gather, new[] { u }, e); } }
            await Pass(1.5f); await Look("s0-karte", n / 2f, n / 2f, 60); await Look("s1-hafen", px + dx * 1.5f, py + dy * 1.5f, 13, 30); await Look("s2-schwarm", fx, fy, 12, -20); await Pass(9); await Look("s3-fischer", fx, fy, 8, 20);
            await Pass(22, () => angler.Count > 0 && angler.TrueForAll(u => u.Working)); if (angler.Count > 0 && angler[0].Working) { var a = angler[0]; await Look("s4-angler", a.X * Util.F, a.Y * Util.F, 6.5f, 40); } else GD.Print("  Info: kein Uferfisch in der Nähe");

            // Offenes Wasser für Fahrt und Gefecht
            int ox = -1, oy = -1; float od = 1e9f; for (int y = 8; y < n - 8; y++) for (int x = 8; x < n - 8; x++) if (Open(x, y, 6)) { float d = new Vector2(x - px, y - py).Length(); if (d < od) { od = d; ox = x; oy = y; } }
            Check(ox >= 0, $"offenes Wasser bei {ox}|{oy}"); var fleet = new List<Entity>(); var kinds = new[] { Kind.Cog, Kind.Longship, Kind.ThunderCog, Kind.Dromon, Kind.Ferry }; for (int i = 0; i < kinds.Length; i++) fleet.Add(Ship(kinds[i], ox - 5.2f + i % 2 * 1.4f, oy - 4.6f + 2.3f * i, me, 0));
            foreach (var e in fleet) Do(Cmd.Move, new[] { e }, null, ox + 5.5f, e.Y * Util.F); await Pass(4.2f); await Look("s5-flotte", ox, oy, 17, 25); await Pass(.8f); var lead = fleet[0]; await Look("s6-kogge", lead.X * Util.F, lead.Y * Util.F, 7.5f, 60); await Pass(12);
        }
    }
}
