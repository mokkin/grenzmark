using System;
using System.Collections.Generic;
using Godot;
using Grenzmark.Art;
using Grenzmark.Net;
using Grenzmark.Sim;

namespace Grenzmark.Game
{
    /// <summary>Bildet die Simulation in der Szene ab. Liest nur, schreibt nie in die Welt.</summary>
    sealed partial class WorldView : Node3D
    {
        sealed class Visual
        {
            public Entity E; public ModelCache.Baked Model; public float Yaw, DeadAt, HurtAt = -9; public int Owner, Hp; public bool Seen, Shown;
            /// <summary>Lage der Figur und ihre Bewegung (Einheiten werden gebündelt gezeichnet).</summary>
            public Transform3D Pose; public Act Act; public Vector3 Last; public MeshInstance3D[] Parts;
            /// <summary>Nur Gebäude und Marksteine haben eigene Knoten.</summary>
            public Node3D Go, Scaffold; public CpuParticles3D Smoke, Fire, Soot;
        }
        /// <summary>Alle gleichen Bäume/Felsen in einem Zeichenaufruf.</summary>
        sealed class Herd { public MultiMesh Mesh; public readonly List<Entity> Items = new List<Entity>(); }

        public World W; public Vision Vision; public Terrain Land; public int Me;
        readonly Dictionary<int, Visual> visuals = new Dictionary<int, Visual>();
        readonly List<Visual> dying = new List<Visual>(); readonly List<int> gone = new List<int>(); readonly HashSet<int> alive = new HashSet<int>();
        readonly List<Herd> herds = new List<Herd>(); int nodeCount;
        readonly Dictionary<int, MeshInstance3D> shots = new Dictionary<int, MeshInstance3D>(); readonly List<MeshInstance3D> rings = new List<MeshInstance3D>();
        readonly Dictionary<Mesh, Batch> batches = new Dictionary<Mesh, Batch>(); Landscape scape; int planted = -1, buildingCount = -1; byte[] worn; ShaderMaterial lit, leaf; StandardMaterial3D ringMat, pingMat; ArrayMesh ring, wide, arrow, stone; MeshInstance3D ping, rally;
        Critters critters; public Vector2 Focus; public float Distance = 24; byte[] lamp; int lampAt = -999; Crowd crowd; ArrayMesh javelin, bolt, ball; Herd stumps; readonly List<(MeshInstance3D go, float at, float dir)> falling = new List<(MeshInstance3D, float, float)>(); int bursts;
        ImageTexture fog; Image fogImg; byte[] fogPx; float[] fogNow; float now, pingAt = -9; int lastVision = -99;

        public void Init(GameClient c)
        {
            W = c.World; Me = c.Slot; Vision = new Vision(W, W.TeamOf(Me)); Land = new Terrain(W);
            lit = Util.Lit(); leaf = Util.Shaded("foliage"); ringMat = Util.Overlay(new Color(1, 1, .85f, .85f)); pingMat = Util.Overlay(Colors.White);
            fogPx = new byte[W.Size * W.Size * 4]; fogNow = new float[W.Size * W.Size]; worn = new byte[W.Size * W.Size]; lamp = new byte[W.Size * W.Size];
            fogImg = Image.CreateFromData(W.Size, W.Size, false, Image.Format.Rgba8, fogPx); fog = ImageTexture.CreateFromImage(fogImg);
            foreach (var m in new[] { lit, leaf }) { m.SetShaderParameter("fog_map", fog); m.SetShaderParameter("fog_scale", 1f / W.Size); }
            scape = new Landscape(W, Land, fog); AddChild(scape);
            ring = Util.Ring(.44f, .5f, 28); wide = Util.Ring(.482f, .5f, 48);
            var a = new MeshData(); a.Limb(new V3(0, 0, -.25f), new V3(0, 0, .22f), .012f, .012f, new Rgb(0x8A6240, Mat.Planks), 5); a.Limb(new V3(0, 0, .22f), new V3(0, 0, .33f), .03f, .001f, new Rgb(0x9AA5AD, Mat.Metal), 4); foreach (int q in new[] { 0, 1, 2 }) a.At(0, 0, -.2f, 0, 0).Beam(new V3(0, 0, -.22f), new V3(0, .03f - .03f * q, -.12f), .03f, .006f, new Rgb(0xF0EBDC)); arrow = Util.ToMesh(a);
            stone = Util.ToMesh(new MeshData().Blob(.15f, .14f, .15f, new Rgb(0xA89F90, Mat.Rock), 4, .18f, 8, true));
            ball = Util.ToMesh(new MeshData().Blob(.075f, .075f, .075f, new Rgb(0x34383C, Mat.Metal), 0, 0, 10));
            var jv = new MeshData(); jv.Limb(new V3(0, 0, -.38f), new V3(0, 0, .3f), .014f, .013f, new Rgb(0x9A7048, Mat.Planks), 6); jv.Limb(new V3(0, 0, .3f), new V3(0, 0, .44f), .024f, .001f, new Rgb(0xA3ADB4, Mat.Metal), 5); javelin = Util.ToMesh(jv);
            var bo = new MeshData(); bo.Limb(new V3(0, 0, -.45f), new V3(0, 0, .4f), .024f, .024f, new Rgb(0xA87C50, Mat.Planks), 7); bo.Limb(new V3(0, 0, .4f), new V3(0, 0, .62f), .05f, .001f, new Rgb(0xA3ADB4, Mat.Metal), 6); foreach (int q in new[] { 0, 1, 2 }) bo.At(0, 0, 0).Beam(new V3(0, 0, -.44f), new V3((q - 1) * .07f, q == 1 ? .07f : -.03f, -.24f), .05f, .012f, new Rgb(0xE8DEC8)); bolt = Util.ToMesh(bo);
            crowd = new Crowd(); AddChild(crowd); crowd.Material.SetShaderParameter("fog_map", fog); crowd.Material.SetShaderParameter("fog_scale", 1f / W.Size);
            var decor = (ShaderMaterial)lit.Duplicate(); decor.SetShaderParameter("decor", 1f); int trees = 1; foreach (var e in W.Nodes) if (e.Kind == Kind.Tree) trees++;
            stumps = new Herd { Mesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Util.ToMesh(Models.Stump()), InstanceCount = trees, VisibleInstanceCount = 0 } }; AddChild(new MultiMeshInstance3D { Multimesh = stumps.Mesh, MaterialOverride = decor, CustomAabb = new Aabb(new Vector3(-10, -10, -400), new Vector3(420, 40, 420)) });
            critters = new Critters(W, Land, Vision, lit); AddChild(critters);
            ping = Flat(pingMat); rally = Flat(Util.Overlay(new Color(.4f, 1, .9f, .8f)));

            var groups = new Dictionary<int, Herd>();
            foreach (var e in W.Nodes)
            {
                int key = (int)e.Kind << 8 | e.Id % 9 | (e.TX / 24 + e.TY / 24 * 16) << 16;
                if (!groups.TryGetValue(key, out var h)) { groups[key] = h = new Herd(); herds.Add(h); }
                h.Items.Add(e);
            }
            foreach (var h in herds)
            {
                var first = h.Items[0];
                h.Mesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = ModelCache.Get(first.Kind, -1, Faction.Talweber, first.Id).Meshes[0], InstanceCount = h.Items.Count };
                for (int i = 0; i < h.Items.Count; i++) h.Mesh.SetInstanceTransform(i, NodePose(h.Items[i]));
                AddChild(new MultiMeshInstance3D { Multimesh = h.Mesh, MaterialOverride = first.Kind == Kind.Tree || first.Kind == Kind.Berries ? leaf : lit });
            }
            nodeCount = W.Nodes.Count;
            Refresh();
        }
        /// <summary>Jeder Baum steht etwas anders gedreht und versetzt.</summary>
        Transform3D NodePose(Entity e) { float r = MeshData.Hash(e.Id, 5), q = MeshData.Hash(e.Id, 6); return new Transform3D(new Basis(Vector3.Up, r * 6.28f).Scaled(Vector3.One * (.92f + .2f * q)), PosOf(e, 1) + new Vector3(r - .5f, 0, q - .5f) * (e.Kind == Kind.Tree ? .45f : .12f)); }
        MeshInstance3D Flat(Material m)
        {
            var g = new MeshInstance3D { Mesh = ring, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false };
            AddChild(g); return g;
        }

        public Vector3 PosOf(Entity e, float alpha)
        {
            float x = Mathf.Lerp((float)e.PX, e.X, alpha) * Util.F, y = Mathf.Lerp((float)e.PY, e.Y, alpha) * Util.F;
            return Util.At(x, Mathf.Max(Land.Height(x, y), -.1f), y);
        }
        public bool Shown(Entity e) => e.IsAnimal ? Vision.RevealAll || Vision.Visible(e.X, e.Y) : e.Owner < 0 || W.TeamOf(e.Owner) == W.TeamOf(Me) || Vision.RevealAll || Vision.Visible(e) || e.Kind == Kind.Marker && Vision.Explored(e.TX, e.TY)
            || e.IsBuilding && visuals.TryGetValue(e.Id, out var v) && v.Seen;
        public void Ping(Vector2 p, bool hostile) { ping.Position = Util.At(p.X, Land.Height(p.X, p.Y) + .06f, p.Y); pingAt = now; pingMat.AlbedoColor = hostile ? new Color(1, .35f, .2f, .9f) : new Color(.5f, 1, .5f, .9f); }

        void Refresh()
        {
            if (W.Nodes.Count != nodeCount)
            {
                nodeCount = W.Nodes.Count;
                foreach (var h in herds)
                    for (int i = h.Items.Count - 1; i >= 0; i--)
                        if (h.Items[i].Dead)
                        {
                            var cut = h.Items[i];
                            if (cut.Kind == Kind.Tree)
                            {
                                // Der Baum kippt um und hinterlässt einen Stumpf
                                var pose = NodePose(cut); stumps.Mesh.SetInstanceTransform(stumps.Items.Count, new Transform3D(new Basis(Vector3.Up, cut.Id), pose.Origin)); stumps.Items.Add(cut); stumps.Mesh.VisibleInstanceCount = stumps.Items.Count;
                                if (Vision.Visible(cut.X, cut.Y) && falling.Count < 12) { var go = new MeshInstance3D { Mesh = h.Mesh.Mesh, MaterialOverride = leaf, Transform = pose }; AddChild(go); falling.Add((go, now, MeshData.Hash(cut.Id, 8) * 6.28f)); }
                            }
                            // Letzten Eintrag in die Lücke ziehen
                            int last = h.Items.Count - 1; h.Items[i] = h.Items[last]; h.Items.RemoveAt(last);
                            if (i < last) h.Mesh.SetInstanceTransform(i, NodePose(h.Items[i]));
                            h.Mesh.VisibleInstanceCount = last;
                        }
            }
            alive.Clear(); Sync(W.Markers); Sync(W.Buildings); Sync(W.Units); Sync(W.Animals);
            gone.Clear(); foreach (var kv in visuals) if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (int id in gone) { var v = visuals[id]; visuals.Remove(id); if (v.E.IsAnimal) continue; if (v.Go != null ? v.Go.Visible : v.Shown) { v.DeadAt = now; dying.Add(v); if (v.Go != null) Dust(v); } else v.Go?.QueueFree(); }
        }
        void Sync(List<Entity> list)
        {
            foreach (var e in list)
            {
                alive.Add(e.Id);
                if (visuals.TryGetValue(e.Id, out var v)) { if (v.Owner == e.Owner) continue; v.Go?.QueueFree(); }
                v = new Visual { E = e, Owner = e.Owner, Yaw = e.IsUnit || e.IsAnimal ? e.Id * 77 % 360 : e.IsBuilding ? 180 : 0, Hp = e.Hp };
                v.Model = ModelCache.Get(e.Kind, e.Owner, e.Owner < 0 ? Faction.Talweber : W.Players[e.Owner].Faction, e.Id);
                visuals[e.Id] = v; if (e.IsUnit || e.IsAnimal) { v.Act = new Act { Kind = e.Kind, Seed = e.Id }; v.Last = PosOf(e, 1); continue; }
                v.Go = new Node3D { Position = PosOf(e, 1), Rotation = Util.Yaw(v.Yaw) }; AddChild(v.Go);
                v.Parts = ModelCache.Spawn(v.Model, v.Go, e.Kind == Kind.Field ? leaf : lit); if (e.IsBuilding && !e.Built) Scaffold(v);
            }
        }

        // ------------------------------------------------------------ Rauch, Feuer, Gerüst
        static StandardMaterial3D puff, flame; static QuadMesh quad, quadFlame;
        static StandardMaterial3D Soft(bool add)
        {
            const int n = 64; var px = new byte[n * n * 4]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = (x + .5f) / n * 2 - 1, dy = (y + .5f) / n * 2 - 1, d = Mathf.Sqrt(dx * dx + dy * dy), q = Mathf.Clamp(1 - d - .3f * MeshData.Hash(x / 8, y / 8) * d, 0, 1); int i = (y * n + x) * 4; px[i] = px[i + 1] = px[i + 2] = 255; px[i + 3] = (byte)(255 * q * q * (3 - 2 * q)); }
            return new StandardMaterial3D { AlbedoTexture = ImageTexture.CreateFromImage(Image.CreateFromData(n, n, false, Image.Format.Rgba8, px)), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, VertexColorUseAsAlbedo = true, BlendMode = add ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix, DisableReceiveShadows = true };
        }
        CpuParticles3D Particles(Node3D parent, Vector3 at, Color a, Color b, int amount, float life, float speed, float size, bool add, bool once = false)
        {
            puff ??= Soft(false); flame ??= Soft(true); quad ??= new QuadMesh { Size = Vector2.One, Material = puff }; quadFlame ??= new QuadMesh { Size = Vector2.One, Material = flame };
            var ramp = new Gradient(); ramp.SetColor(0, a); ramp.SetColor(1, new Color(b, 0)); ramp.AddPoint(.25f, a.Lerp(b, .3f)); var grow = new Curve(); grow.AddPoint(new Vector2(0, add ? 1f : .35f)); grow.AddPoint(new Vector2(1, add ? .2f : 1f));
            var p = new CpuParticles3D { Mesh = add ? quadFlame : quad, Position = at, Amount = amount, Lifetime = life, Direction = Vector3.Up, Spread = add ? 12 : once ? 80 : 9, InitialVelocityMin = speed * .7f, InitialVelocityMax = speed, Gravity = new Vector3(once ? 0 : .12f, once ? -.3f : add ? .4f : .05f, .04f), ScaleAmountMin = size * .7f, ScaleAmountMax = size, ScaleAmountCurve = grow, ColorRamp = ramp, AngleMin = 0, AngleMax = 360, OneShot = once, Explosiveness = once ? .9f : 0, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = once ? .6f : add ? .13f : .04f, Preprocess = once ? 0 : life };
            parent.AddChild(p); return p;
        }
        void Dust(Visual v) { var p = Particles(this, v.Go.Position + Vector3.Up * .3f, new Color(.72f, .66f, .56f, .8f), new Color(.6f, .55f, .48f), 26, 1.7f, 1.1f, v.E.Size * .7f, false, true); GetTree().CreateTimer(3).Timeout += () => { if (IsInstanceValid(p)) p.QueueFree(); }; }
        void Scaffold(Visual v)
        {
            var d = new MeshData(); float r = v.E.Size * .5f - .06f, h = Mathf.Max(.5f, v.Model.Source.Height * .85f); var wood = new Rgb(0xA87C50, Mat.Planks); int n = v.E.Size + 1;
            for (int side = 0; side < 4; side++)
            {
                d.Group(0, 0, 0, side * 90); for (int i = 0; i < n - 1; i++) d.Limb(new V3(-r + 2 * r * i / (n - 1), -.1f, r), new V3(-r + 2 * r * i / (n - 1), h, r), .03f, .025f, wood, 6);
                for (float y = .45f; y < h; y += .55f) { d.Limb(new V3(-r - .08f, y, r), new V3(r + .08f, y + .02f, r), .022f, .022f, wood, 5); if (side % 2 == 0) d.Beam(new V3(-r, y + .03f, r - .1f), new V3(r, y + .03f, r - .1f), .2f, .03f, wood * 1.1f); }
                d.Beam(new V3(-r, .1f, r + .03f), new V3(r * .2f, h * .9f, r + .03f), .03f, .03f, wood);
            }
            d.Group(); for (int i = 0; i < 3; i++) d.At(r * .5f - .18f * i, 0, r * .7f, i * 25).Block(.16f, .1f, .12f, new Rgb(0xB0A898, Mat.Rock), i, .15f);
            v.Scaffold = new Node3D { Position = v.Go.Position }; AddChild(v.Scaffold); v.Scaffold.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(d), MaterialOverride = lit });
        }
        void Building(Visual v, float dt)
        {
            var e = v.E; if (!v.Seen && (W.TeamOf(e.Owner) == W.TeamOf(Me) || Vision.Visible(e))) v.Seen = true;
            if (v.Go.Visible != v.Seen) v.Go.Visible = v.Seen;
            // Im Bau wächst das Gebäude hinter dem Gerüst aus dem Boden
            float grow = e.Built ? 1 : .1f + .85f * e.Progress / e.Def.BuildTicks, y = PosOf(e, 1).Y - (1 - grow) * (v.Model.Source.Height + .1f); if (!Mathf.IsEqualApprox(v.Go.Position.Y, y)) v.Go.Position = v.Go.Position with { Y = y };
            if (v.Scaffold != null) { v.Scaffold.Visible = v.Seen; if (e.Built) { v.Scaffold.QueueFree(); v.Scaffold = null; } }
            bool see = e.Built && v.Seen && Shown(e) && (Vision.RevealAll || Vision.Visible(e)); var src = v.Model.Source;
            if (v.Smoke == null && see && src.Smoke.Count > 0) v.Smoke = Particles(v.Go, Util.V(src.Smoke[0]), new Color(.8f, .79f, .77f, .5f), new Color(.88f, .87f, .86f), 14, 3.6f, .42f, .5f, false);
            bool burn = see && e.Hp * 2 < e.MaxHp;
            if (burn && v.Fire == null && src.Fire.Count > 0) { var at = Util.V(src.Fire[e.Id % src.Fire.Count]); v.Fire = Particles(v.Go, at, new Color(1, .72f, .25f, .9f), new Color(.95f, .2f, .05f), 22, .8f, .75f, .42f, true); v.Soot = Particles(v.Go, at + Vector3.Up * .35f, new Color(.16f, .15f, .14f, .7f), new Color(.3f, .29f, .28f), 18, 3f, .7f, .85f, false); }
            if (v.Smoke != null) v.Smoke.Visible = see; if (v.Fire != null) { v.Fire.Visible = burn; v.Soot.Visible = burn; }
        }
        void Put(Mesh mesh, in Transform3D t) { if (!batches.TryGetValue(mesh, out var b)) batches[mesh] = b = new Batch(this, mesh, lit); b.Add(t); }
        /// <summary>Weit entfernte Figuren nehmen das grobe Netz, was außerhalb des Bildes liegt, wird gar nicht gerechnet.</summary>
        bool InView(Vector3 p) { float x = p.X - Focus.X, y = -p.Z - Focus.Y, r = Distance * 1.35f + 5; return x * x + y * y < r * r; }
        void Draw(Visual v)
        {
            crowd.Draw(v.Model, v.Pose, v.Act, Distance > 21, v.E.Kind == Kind.Settler && v.E.CarryAmount >= 4 && v.E.Carry != Res.None ? (int)v.E.Carry : -1);
        }
        Models.Job JobOf(Entity e)
        {
            if (e.Order == Order.Build) return Models.Job.Hammer; var t = W.Get(e.Target);
            if (e.Order == Order.Gather && t != null) return t.Kind == Kind.Tree ? Models.Job.Axe : t.Kind == Kind.StoneRock || t.Kind == Kind.SilverRock ? Models.Job.Pick : t.IsAnimal ? t.Hp > 0 && t.Kind != Kind.Sheep ? Models.Job.Javelin : Models.Job.Knife : t.Kind == Kind.Berries ? Models.Job.Basket : Models.Job.Hoe;
            return e.Carry == Res.Wood ? Models.Job.Axe : e.Carry == Res.Stone || e.Carry == Res.Silver ? Models.Job.Pick : Models.Job.Hoe;
        }

        // ------------------------------------------------------------ Kurze Effekte
        void Burst(Vector3 at, Color a, Color b, int amount, float life, float speed, float size, bool glow)
        {
            if (bursts > 24) return; bursts++; var p = Particles(this, at, a, b, amount, life, speed, size, glow, true); if (glow) { p.Gravity = new Vector3(0, -3, 0); p.EmissionSphereRadius = .04f; } else p.EmissionSphereRadius = .12f;
            GetTree().CreateTimer(life + .3f).Timeout += () => { bursts--; if (IsInstanceValid(p)) p.QueueFree(); };
        }
        public void Impact(float x, float y, bool shell)
        {
            var at = Util.At(x, Land.Height(x, y) + .15f, y); Burst(at, new Color(.55f, .46f, .34f, .85f), new Color(.62f, .56f, .46f), 22, 1.3f, 1.6f, .7f, false); if (shell) Burst(at, new Color(1, .8f, .4f, 1), new Color(1, .3f, .1f), 16, .35f, 3f, .35f, true);
        }
        public void Muzzle(int fx, int fy)
        {
            Visual gun = null; foreach (var v in visuals.Values) if (v.E.Kind == Kind.Cannon && v.E.X == fx && v.E.Y == fy) gun = v; if (gun == null) return;
            var at = gun.Pose * new Vector3(0, .6f, -.86f); Burst(at, new Color(1, .85f, .5f, 1), new Color(1, .4f, .1f), 14, .22f, 2.4f, .5f, true); Burst(at, new Color(.86f, .85f, .82f, .9f), new Color(.7f, .7f, .7f), 26, 2.4f, 1.1f, .95f, false);
        }
        public void Sparks(float x, float y, Kind k) { if (Distance < 30 && (Defs.Get(k).Tags & (Tag.Infantry | Tag.Mounted)) != 0 && k != Kind.Settler) Burst(Util.At(x, Land.Height(x, y) + .6f, y), new Color(1, .9f, .6f, 1), new Color(1, .5f, .15f), 6, .25f, 1.8f, .07f, true); }
        public void Chips(float x, float y, Kind k) { var c = k == Kind.Tree ? new Color(.85f, .66f, .42f, 1) : k == Kind.StoneRock ? new Color(.75f, .72f, .66f, 1) : k == Kind.SilverRock ? new Color(.85f, .92f, 1, 1) : new Color(0, 0, 0, 0); if (c.A > 0) Burst(Util.At(x, Land.Height(x, y) + .35f, y), c, c, 5, .5f, 1.5f, .075f, false); }

        public void Tick(float dt, float alpha, List<Entity> selection)
        {
            now += dt;
            if (W.Tick - lastVision >= 4 || W.Tick < lastVision) { lastVision = W.Tick; Vision.Update(); }
            UpdateFog(dt); Refresh();
            foreach (var v in visuals.Values)
            {
                var e = v.E;
                if (e.IsUnit || e.IsAnimal) { v.Shown = Shown(e); if (v.Shown) Animate(v, alpha, dt); }
                else if (e.IsBuilding) Building(v, dt);
            }
            for (int i = dying.Count - 1; i >= 0; i--)
            {
                var v = dying[i]; float t = now - v.DeadAt;
                if (t > (v.E.IsUnit ? 11 : 1.6f)) { v.Go?.QueueFree(); v.Scaffold?.QueueFree(); dying.RemoveAt(i); continue; }
                if (v.E.IsUnit) { if (t > 8.5f) v.Pose.Origin += Vector3.Down * (dt * .16f); if (!InView(v.Pose.Origin)) continue; v.Act.Dead = t; v.Act.Time = now; v.Act.Dt = dt; if (t < 2.2f || t < 11) v.Act.Step(v.Model.Source.Rig); Draw(v); }
                else { v.Go.Position += Vector3.Down * (dt * (v.Model.Source.Height + .3f) / 1.5f); v.Go.Rotation = new Vector3(Mathf.Sin(t * 30) * .012f, v.Go.Rotation.Y, t * .05f); }
            }
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                var (go, at, dir) = falling[i]; float t = now - at; if (t > 3.2f) { go.QueueFree(); falling.RemoveAt(i); continue; }
                float a = Mathf.Min(1.5f, 1.5f * t * t * .9f), bounce = t > 1.05f ? .06f * Mathf.Exp(-(t - 1.05f) * 5) * Mathf.Sin((t - 1.05f) * 18) : 0; go.Basis = new Basis(new Vector3(Mathf.Cos(dir), 0, Mathf.Sin(dir)), a - bounce) * new Basis(Vector3.Up, dir) * Basis.FromScale(Vector3.One); if (t > 2) go.Position += Vector3.Down * (dt * .55f);
            }
            critters.Tick(dt, Focus, Distance);
            foreach (var b in batches.Values) b.Flush(); crowd.Flush();
            if (planted != Options.Detail) { planted = Options.Detail; scape.Plant(lit, leaf, planted == 0 ? 0 : planted == 1 ? 5 : 12); }
            Shots(alpha); Rings(alpha, selection);
        }

        /// <summary>Überträgt den Zustand der Simulation auf die Figur; die Bewegung selbst rechnet <see cref="Act"/>.</summary>
        void Animate(Visual v, float alpha, float dt)
        {
            var e = v.E; var a = v.Act; const float Sec = 1f / 20; float dx = e.X - e.PX, dy = e.Y - e.PY, want = v.Yaw, step = Mathf.Sqrt(dx * dx + dy * dy); bool moving = e.Moving && step > (e.IsAnimal ? 3.5f : 7.7f); var target = e.Target != 0 ? W.Get(e.Target) : null;
            if (moving) want = Mathf.RadToDeg(Mathf.Atan2(dx, dy)); else if (target != null && (target.X != e.X || target.Y != e.Y) && !(e.IsAnimal && e.Hp <= 0)) want = Mathf.RadToDeg(Mathf.Atan2(target.X - e.X, target.Y - e.Y));
            bool horse = (e.Def.Tags & Tag.Mounted) != 0, siege = (e.Def.Tags & Tag.Siege) != 0; v.Yaw = Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(v.Yaw), Mathf.DegToRad(want), 1 - Mathf.Exp(-(siege ? 5 : horse ? 7 : e.IsAnimal ? 8 : 12) * dt)));
            var pos = PosOf(e, alpha); float moved = new Vector2(pos.X - v.Last.X, pos.Z - v.Last.Z).Length(); v.Last = pos; if (moved > 1.5f) moved = 0; v.Pose = new Transform3D(Basis.FromEuler(Util.Yaw(v.Yaw)), pos);
            if (e.Hp < v.Hp) v.HurtAt = now; v.Hp = e.Hp; if (!InView(pos)) return;
            a.Time = now; a.Dt = dt; a.Moving = moving; a.Moved = moving ? moved : 0; a.Speed = Mathf.Lerp(a.Speed, moving ? step * Util.F * 20 : 0, 1 - Mathf.Exp(-10 * dt)); a.Hurt = Util.Clamp01(1 - (now - v.HurtAt) * 3.2f); a.Dead = -1;
            if (e.IsAnimal) { a.Fleeing = moving && e.Auto; a.Combat = target != null; a.Since = e.LastAttackTick > 0 ? (W.Tick + alpha - e.LastAttackTick) * Sec : 99; if (e.Hp <= 0) { if (v.DeadAt == 0) v.DeadAt = now - (W.Tick < 5 ? 9 : 0); a.Dead = now - v.DeadAt + .0001f; } a.Step(v.Model.Source.Rig); Draw(v); return; }
            float cool = e.Kind == Kind.Settler && target != null && target.IsAnimal ? 32 : Mathf.Max(8, W.CooldownOf(e)), since = W.Tick + alpha - e.LastAttackTick, until = e.NextAttack - W.Tick - alpha; a.Cool = cool * Sec; a.Since = e.LastAttackTick > 0 ? since * Sec : 99; bool foe = target != null && (target.Owner >= 0 && W.TeamOf(target.Owner) != W.TeamOf(e.Owner) || target.IsAnimal && target.Hp > 0);
            float near = foe ? new Vector2(target.X - e.X, target.Y - e.Y).Length() * Util.F - (target.IsBuilding ? target.Size * .5f : 0) : 99; a.Combat = foe && (near < e.Def.Range * Util.F + 1.6f || since < cool + 6); a.Until = a.Combat && !moving && e.LastAttackTick > 0 && until > -1 ? Mathf.Max(0, until * Sec) : 99;
            a.Working = e.Working && !moving; a.Loaded = e.CarryAmount >= 4 && e.Carry != Res.None; if (e.Kind == Kind.Settler) { a.Job = JobOf(e); int beat = e.Order == Order.Build ? 16 : 20; a.Beat = (((W.Tick + e.Id) % beat + alpha) / beat) % 1; if (a.Job == Models.Job.Knife && target != null && target.Hp > 0) a.Working = !moving && near < 1.6f; } else a.Beat = 0;
            a.Step(v.Model.Source.Rig); Draw(v);
        }

        void Shots(float alpha)
        {
            alive.Clear();
            foreach (var p in W.Projectiles)
            {
                if (!Vision.Visible(p.X1, p.Y1) && !Vision.Visible(p.X0, p.Y0)) continue;
                if (W.Tick < p.Born) continue; alive.Add(p.Id); bool big = p.Source == Kind.Catapult, shell = p.Source == Kind.Cannon; var mesh = big ? stone : shell ? ball : p.Source == Kind.BoltThrower ? bolt : p.Source == Kind.Settler ? javelin : arrow;
                if (!shots.TryGetValue(p.Id, out var t)) { shots[p.Id] = t = new MeshInstance3D { Mesh = mesh, MaterialOverride = lit }; AddChild(t); }
                float k = Util.Clamp01((W.Tick + alpha - p.Born) / Mathf.Max(1, p.Lands - p.Born));
                float d = new Vector2(p.X1 - p.X0, p.Y1 - p.Y0).Length() * Util.F, h0 = p.Source == Kind.Tower ? 2.1f : p.Source == Kind.Hall ? 2.4f : p.Source == Kind.Fortress ? 2.7f : .6f;
                Vector3 At(float q) => Util.At(Mathf.Lerp((float)p.X0, p.X1, q) * Util.F, Mathf.Lerp(h0, .4f, q) + d * (big ? .9f : shell ? .12f : p.Source == Kind.BoltThrower ? .16f : .35f) * q * (1 - q), Mathf.Lerp((float)p.Y0, p.Y1, q) * Util.F);
                var pos = At(k); var dir = At(k + .03f) - pos; t.Position = pos;
                if (dir.LengthSquared() > 1e-6f && Mathf.Abs(dir.Normalized().Y) < .99f) t.Basis = Basis.LookingAt(dir);
            }
            gone.Clear(); foreach (var kv in shots) if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (int id in gone) { shots[id].QueueFree(); shots.Remove(id); }
        }

        void Rings(float alpha, List<Entity> sel)
        {
            for (int i = 0; i < Mathf.Max(rings.Count, sel.Count); i++)
            {
                if (i >= rings.Count) rings.Add(Flat(ringMat));
                rings[i].Visible = i < sel.Count; if (i >= sel.Count) continue;
                var e = sel[i]; rings[i].Position = PosOf(e, alpha) + Vector3.Up * .07f;
                bool small = e.IsUnit || e.IsAnimal; rings[i].Mesh = small ? ring : wide; float s = e.IsAnimal ? .95f : e.IsUnit ? (e.Def.Tags & (Tag.Mounted | Tag.Siege)) != 0 ? 1.25f : .8f : e.Size * 1.35f; rings[i].Scale = new Vector3(s, 1, s);
            }
            rally.Visible = sel.Count == 1 && sel[0].HasRally && sel[0].Owner == Me;
            if (rally.Visible) { float x = sel[0].RallyX * Util.F, y = sel[0].RallyY * Util.F; rally.Position = Util.At(x, Land.Height(x, y) + .08f, y); rally.Scale = Vector3.One * (.7f + .1f * Mathf.Sin(now * 5)); }
            float t = now - pingAt; ping.Visible = t < .45f; if (ping.Visible) ping.Scale = Vector3.One * (1.3f - t * 2.4f);
        }

        void UpdateFog(float dt)
        {
            float k = 1 - Mathf.Exp(-6 * dt); var s = Vision.State;
            if (W.Buildings.Count != buildingCount) { buildingCount = W.Buildings.Count; Array.Clear(worn); foreach (var b in W.Buildings) { bool field = b.Kind == Kind.Field; for (int y = b.TY; y < b.TY + b.Size; y++) for (int x = b.TX; x < b.TX + b.Size; x++) worn[y * W.Size + x] = (byte)(field ? 150 : 255); } }
            if (Sky.Night > 0 && W.Tick - lampAt > 40 || W.Tick < lampAt)
            {
                // Lichtkreise um bewohnte Gebäude
                lampAt = W.Tick; Array.Clear(lamp); int n = W.Size;
                foreach (var b in W.Buildings)
                {
                    if (!b.Built || b.Kind == Kind.Wall || b.Kind == Kind.Gate || b.Kind == Kind.Field || !visuals.TryGetValue(b.Id, out var v) || !v.Seen) continue; float reach = b.Size * .5f + (b.Kind == Kind.Fortress ? 4.5f : b.Kind == Kind.Hall ? 4 : b.Kind == Kind.Tower ? 3.2f : 2.2f), power = b.Kind == Kind.Hut || b.Kind == Kind.Depot ? 170 : 225; int r = (int)reach + 1; float bx = b.TX + b.Size * .5f, by = b.TY + b.Size * .5f;
                    for (int y = Math.Max(0, (int)by - r); y <= Math.Min(n - 1, (int)by + r); y++) for (int x = Math.Max(0, (int)bx - r); x <= Math.Min(n - 1, (int)bx + r); x++) { float d = 1 - new Vector2(x + .5f - bx, y + .5f - by).Length() / reach; if (d > 0) lamp[y * n + x] = (byte)Math.Min(255, lamp[y * n + x] + power * d * d * (3 - 2 * d)); }
                }
            }
            for (int i = 0; i < s.Length; i++) { float want = s[i] == 2 ? 1 : s[i] == 1 ? .62f : 0; fogNow[i] += (want - fogNow[i]) * k; fogPx[i * 4] = (byte)(fogNow[i] * 255); int o = i * 4 + 1; fogPx[o + 1] = (byte)(lamp[i] * fogNow[i]); int w1 = Vision.Explored(i % W.Size, i / W.Size) ? worn[i] : 0; if (fogPx[o] != w1) fogPx[o] = (byte)(fogPx[o] < w1 ? Math.Min(w1, fogPx[o] + 3) : Math.Max(w1, fogPx[o] - 1)); }
            fogImg.SetData(W.Size, W.Size, false, Image.Format.Rgba8, fogPx); fog.Update(fogImg);
        }
    }
}
