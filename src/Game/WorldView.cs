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
            public Transform3D Pose; public Act Act; public Vector3 Last; public MeshInstance3D[] Parts; public float Gaze, GazeAt = -9;
            /// <summary>Nur Gebäude und Marksteine haben eigene Knoten.</summary>
            public Node3D Go, Scaffold, Fire, Blaze, Joint; public CpuParticles3D Smoke, Soot;
            /// <summary>Im Bau: Haus und Gerüst werden nur bis zu der Höhe gezeichnet, die schon steht; Fill = Füllung zwischen den Schalen einer Mauer.</summary>
            public ShaderMaterial Site, Poles; public float Reach = -99; public Node3D Fill;
            /// <summary>Burgteile: Bauform nach den Nachbarn, Öffnung von Fallgitter und Brücke; Ties = Anschlüsse eines Turms an die Mauer. Einheiten: Höhe auf Mauer, Treppe oder Leiter; Covered = geht gerade durch einen Turm.</summary>
            public int Form = -1; public float Open, Lift; public bool Wide = true, Covered; public long Ties;
            /// <summary>Bewegte Gebäudeteile: wie emsig gearbeitet wird und wie weit das Getriebe gelaufen ist.</summary>
            public float Busy, Beat;
            /// <summary>Belagerung: in welchem Turm oder Stollen jemand steckt, sein Ort beim Einsteigen, abklingender Versatz beim Aussteigen; Exits = ab wann aus der Luke oder den Ecktürmen der Nächste treten darf; Rung = steigt gerade an Leiter oder Seil.</summary>
            public int Host; public float Wait; public float[] Exits; public Vector3 At; public Vector2 Shift; public bool Rung, Clung;
            /// <summary>Werkstatt: Versatz vom Feld davor an den Arbeitsplatz, dessen Bodenhöhe und wie weit sie schon gilt; Shuffle = geht gerade hin oder zurück, Within = ist im Haus.</summary>
            public Vector2 Nook; public float Floor, Step; public bool Shuffle, Within; public Guest[] Party;
            /// <summary>
            /// Schiff: schwimmt schon; Calls = Leute steigen ein oder aus, dann Richtung zum Ufer und Abstand dorthin; Swing = Drehung in Grad je Sekunde, Churn = Fahrt, Tilt = Stampfen, Rollen und Höhe,
            /// Deck trägt Rauch und Feuer, Rest = Lage beim Sinken. Fahrgast: Platz an Deck und Größe dort; Adrift = ist zuletzt mitgefahren. Angler tragen Fisch heim.
            /// </summary>
            public bool Afloat, Calls, Adrift, Angler; public float Bearing, Gap, Swing, Churn, Size = 1; public Vector3 Tilt, Berth; public List<Track> Wake; public Node3D Deck; public Transform3D Rest;
        }
        /// <summary>Alle gleichen Bäume/Felsen in einem Zeichenaufruf.</summary>
        sealed class Herd { public MultiMesh Mesh; public readonly List<Entity> Items = new List<Entity>(); }

        /// <summary>Hält alle Bewegung an (Probeläufe: Bilder im Augenblick).</summary>
        public bool Still;
        public World W; public Vision Vision; public Terrain Land; public int Me;
        readonly Dictionary<int, Visual> visuals = new Dictionary<int, Visual>();
        readonly List<Visual> dying = new List<Visual>(); readonly List<int> gone = new List<int>(); readonly HashSet<int> alive = new HashSet<int>();
        Grove grove; int nodeCount;
        readonly Dictionary<int, MeshInstance3D> shots = new Dictionary<int, MeshInstance3D>(); readonly List<MeshInstance3D> rings = new List<MeshInstance3D>();
        readonly Dictionary<Mesh, Batch> batches = new Dictionary<Mesh, Batch>(); Landscape scape; int planted = -1, buildingCount = -1; byte[] worn; ShaderMaterial lit, leaf; StandardMaterial3D ringMat, pingMat; ArrayMesh ring, wide, arrow, stone; MeshInstance3D ping;
        Critters critters; public Vector2 Focus; public float Distance = 24; byte[] lamp; int lampAt = -999; Crowd crowd; ArrayMesh javelin, bolt, ball, fireArrow, fireBolt, hatchet, bullet; Herd stumps; readonly List<(MeshInstance3D go, float at, float dir)> falling = new List<(MeshInstance3D, float, float)>(); int bursts;
        ImageTexture fog; Image fogImg; byte[] fogPx; float[] fogNow; float now, pingAt = -9; int lastVision = -99;

        public void Init(GameClient c, int me)
        {
            W = c.World; Me = me; Vision = new Vision(W, W.TeamOf(Me)); Land = new Terrain(W);
            lit = Util.Lit(); leaf = Util.Shaded("foliage"); Sow(); ringMat = Util.Overlay(new Color(1, 1, .85f, .85f)); pingMat = Util.Overlay(Colors.White);
            fogPx = new byte[W.Size * W.Size * 4]; fogNow = new float[W.Size * W.Size]; worn = new byte[W.Size * W.Size]; lamp = new byte[W.Size * W.Size];
            fogImg = Image.CreateFromData(W.Size, W.Size, false, Image.Format.Rgba8, fogPx); fog = ImageTexture.CreateFromImage(fogImg);
            foreach (var m in new[] { lit, leaf, corn, greens, vines }) { m.SetShaderParameter("fog_map", fog); m.SetShaderParameter("fog_scale", 1f / W.Size); }
            scape = new Landscape(W, Land, fog); AddChild(scape);
            ring = Util.Ring(.44f, .5f, 28); wide = Util.Ring(.482f, .5f, 48);
            var a = new MeshData(); a.Limb(new V3(0, 0, -.25f), new V3(0, 0, .22f), .012f, .012f, new Rgb(0x8A6240, Mat.Planks), 5); a.Limb(new V3(0, 0, .22f), new V3(0, 0, .33f), .03f, .001f, new Rgb(0x9AA5AD, Mat.Metal), 4); foreach (int q in new[] { 0, 1, 2 }) a.At(0, 0, -.2f, 0, 0).Beam(new V3(0, 0, -.22f), new V3(0, .03f - .03f * q, -.12f), .03f, .006f, new Rgb(0xF0EBDC)); arrow = Util.ToMesh(a);
            stone = Util.ToMesh(new MeshData().Blob(.15f, .14f, .15f, new Rgb(0xA89F90, Mat.Rock), 4, .18f, 8, true));
            ball = Util.ToMesh(new MeshData().Blob(.075f, .075f, .075f, new Rgb(0x34383C, Mat.Metal), 0, 0, 10));
            var jv = new MeshData(); jv.Limb(new V3(0, 0, -.38f), new V3(0, 0, .3f), .014f, .013f, new Rgb(0x9A7048, Mat.Planks), 6); jv.Limb(new V3(0, 0, .3f), new V3(0, 0, .44f), .024f, .001f, new Rgb(0xA3ADB4, Mat.Metal), 5); javelin = Util.ToMesh(jv);
            var ax = new MeshData(); ax.Group(0, 0, -.15f); Models.Francisca(ax); hatchet = Util.ToMesh(ax); bullet = Util.ToMesh(new MeshData().Limb(new V3(0, 0, -.34f), new V3(0, 0, 0), .002f, .011f, new Rgb(0xD8D4CC, Mat.Glow), 5).Blob(.017f, .017f, .017f, new Rgb(0x5A5E62, Mat.Metal), 0, 0, 7));
            var bo = new MeshData(); bo.Limb(new V3(0, 0, -.45f), new V3(0, 0, .4f), .024f, .024f, new Rgb(0xA87C50, Mat.Planks), 7); bo.Limb(new V3(0, 0, .4f), new V3(0, 0, .62f), .05f, .001f, new Rgb(0xA3ADB4, Mat.Metal), 6); foreach (int q in new[] { 0, 1, 2 }) bo.At(0, 0, 0).Beam(new V3(0, 0, -.44f), new V3((q - 1) * .07f, q == 1 ? .07f : -.03f, -.24f), .05f, .012f, new Rgb(0xE8DEC8)); bolt = Util.ToMesh(bo);
// Brandgeschosse tragen getränktes Werg hinter der Spitze; der Flammenschweif hängt als eigene Karte daran
            void Tow(MeshData d, float z, float s) => d.At(0, 0, z).Blob(.026f * s, .026f * s, .050f * s, new Rgb(.75f, .19f, .024f, Mat.Glow), 1, .18f, 9); Tow(a, .20f, 1); fireArrow = Util.ToMesh(a); Tow(bo, .36f, 1.8f); fireBolt = Util.ToMesh(bo);
            crowd = new Crowd(); AddChild(crowd); crowd.Material.SetShaderParameter("fog_map", fog); crowd.Material.SetShaderParameter("fog_scale", 1f / W.Size);
            var decor = (ShaderMaterial)lit.Duplicate(); decor.SetShaderParameter("decor", .5f); int trees = 1; foreach (var e in W.Nodes) if (e.Kind == Kind.Tree) trees++;
            stumps = new Herd { Mesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Util.ToMesh(Models.Stump()), InstanceCount = trees, VisibleInstanceCount = 0 } }; AddChild(new MultiMeshInstance3D { Multimesh = stumps.Mesh, MaterialOverride = decor, CustomAabb = new Aabb(new Vector3(-10, -10, -400), new Vector3(420, 40, 420)) });
            critters = new Critters(W, Land, Vision, lit); AddChild(critters);
            ping = Flat(pingMat); Muster(); Kindle();

            grove = new Grove(); AddChild(grove); foreach (var e in W.Nodes) if (!e.Kind.Fishy()) grove.Add(e, NodePose(e), e.Kind == Kind.Tree || e.Kind == Kind.Berries ? leaf : lit);
            nodeCount = W.Nodes.Count; Launch();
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
            float x = Mathf.Lerp((float)e.PX, e.X, alpha) * Util.F, y = Mathf.Lerp((float)e.PY, e.Y, alpha) * Util.F; if (e.IsUnit && visuals.TryGetValue(e.Id, out var n) && n.Nook != Vector2.Zero) { x += n.Nook.X; y += n.Nook.Y; }
            if (e.IsShip) return Util.At(x, visuals.TryGetValue(e.Id, out var s) && s.Afloat ? s.Tilt.Z : Terrain.WaterLevel, y); if (e.Kind == Kind.Harbor || e.Kind == Kind.Weir) return Util.At(x, 0, y); if (e.Kind.Fishy()) return Util.At(x, Terrain.WaterLevel, y);
            if (e.IsBuilding && Models.Fits(e.Kind))
            {
                if (e.Kind == Kind.Pitch) return Util.At(x, Slab(x, y, out _, out _), y); if (e.Kind == Kind.Moat) return Util.At(x, Slab(x, y, out _, out _) - Sunk, y); if (e.Kind != Kind.Trap) return Util.At(x, Base, y);
                float top = -.1f; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) top = Mathf.Max(top, Land.Height(x + i * .42f, y + j * .42f)); return Util.At(x, top + .012f, y);     // liegen auf dem Boden auf
            }
            float h = Mathf.Max(Land.Height(x, y), Terrain.Wade); if (e.IsUnit && visuals.TryGetValue(e.Id, out var v)) { if (v.Lift > .001f) h = Mathf.Lerp(h, Base, Mathf.Min(1, v.Lift * 2)) + v.Lift; else if (v.Step > 0) h = Mathf.Lerp(h, v.Floor, v.Step); }
            return Util.At(x, h, y);
        }
        /// <summary>So weit liegt der Rand von Gräben und Gruben unter der glatten Fläche: immer noch über dem Gelände, damit kein Spalt klafft, und außen darunter.</summary>
        const float Sunk = .015f;
        /// <summary>Lage eines Grabens oder einer Grube auf dem Feld um x, y: neigt sich mit dem Land. turn dreht sie, k ist die Tiefe während des Aushubs.</summary>
        static Transform3D Dug(float x, float y, float turn = 0, float k = 1) { float h = Slab(x, y, out float east, out float north); return new Transform3D(new Basis(new Vector3(1, east, 0), Vector3.Up * k, new Vector3(0, -north, 1)) * Basis.FromEuler(Util.Yaw(turn)), Util.At(x, h - Sunk, y)); }
        /// <summary>Pechfelder liegen alle auf derselben glatten Fläche und neigen sich mit ihr. So geht eine Lache ohne Stufen durch.</summary>
        static float Slab(float x, float y, out float east, out float north)
        {
            float a = Terrain.Smooth(x - .5f, y - .5f), b = Terrain.Smooth(x + .5f, y - .5f), c = Terrain.Smooth(x - .5f, y + .5f), d = Terrain.Smooth(x + .5f, y + .5f); east = (b + d - a - c) / 2; north = (c + d - a - b) / 2; return (a + b + c + d) / 4;
        }
        /// <summary>Burgteile stehen alle auf gleicher Höhe, damit Mauern ohne Stufen durchlaufen.</summary>
        const float Base = .03f;
        public bool Shown(Entity e) => e.Inside == 0 && (e.Kind == Kind.Relic ? Vision.RevealAll || Vision.Explored(e.TX, e.TY) : e.Kind == Kind.Trap ? Vision.RevealAll || W.Spotted(e, W.TeamOf(Me)) : e.IsAnimal ? Vision.RevealAll || Vision.Visible(e.X, e.Y) : e.Owner < 0 || W.TeamOf(e.Owner) == W.TeamOf(Me) || Vision.RevealAll || Vision.Visible(e) || e.Kind == Kind.Marker && Vision.Explored(e.TX, e.TY)
            || e.IsBuilding && visuals.TryGetValue(e.Id, out var v) && v.Seen);
        public void Ping(Vector2 p, bool hostile) { ping.Position = Util.At(p.X, Top(p.X, p.Y) + .06f, p.Y); pingAt = now; pingMat.AlbedoColor = hostile ? new Color(1, .35f, .2f, .9f) : new Color(.5f, 1, .5f, .9f); }

        /// <summary>Das Nachrechnen ist fertig: Alles steht gleich dort, wo es hingehört, und die eigene Seite kennt, was sie bis dahin gesehen hat.</summary>
        public void Caught(Witness past)
        {
            swift = true; Refresh(); swift = false; lastVision = W.Tick; Vision.Update(); if (past == null) return; int team = W.TeamOf(Me);
            Vision.Learn(past.Known(team)); foreach (var v in visuals.Values) if (v.E.IsBuilding && (W.TeamOf(v.E.Owner) == team || past.Spotted(team, v.E.Id, W.Tick))) v.Seen = true;
        }
        /// <summary>Was inzwischen verschwunden ist, verschwindet ohne Aufhebens.</summary>
        bool swift;
        void Refresh()
        {
            if (W.Nodes.Count != nodeCount)
            {
                nodeCount = W.Nodes.Count;
                grove.Thin((cut, mesh, pose) =>
                {
                    // Der Baum kippt um und hinterlässt einen Stumpf
                    if (cut.Kind != Kind.Tree) return; stumps.Mesh.SetInstanceTransform(stumps.Items.Count, new Transform3D(new Basis(Vector3.Up, cut.Id), pose.Origin)); stumps.Items.Add(cut); stumps.Mesh.VisibleInstanceCount = stumps.Items.Count;
                    if (!swift && Vision.Visible(cut.X, cut.Y) && falling.Count < 12) { var go = new MeshInstance3D { Mesh = mesh, MaterialOverride = leaf, Transform = pose }; AddChild(go); falling.Add((go, now, MeshData.Hash(cut.Id, 8) * 6.28f)); }
                });
            }
            alive.Clear(); Sync(W.Markers); Sync(W.Buildings); Sync(W.Units); Sync(W.Animals); Shrines(); foreach (var u in W.Units) if (u.Crew != null && u.Crew.Count > 0) Sync(u.Crew); foreach (var b in W.Buildings) if (b.Crew != null && b.Crew.Count > 0) Sync(b.Crew);
            gone.Clear(); foreach (var kv in visuals) if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (int id in gone) { var v = visuals[id]; visuals.Remove(id); if (v.E.Kind == Kind.Relic || swift) { v.Go?.QueueFree(); v.Scaffold?.QueueFree(); v.Deck?.QueueFree(); continue; } if (v.E.IsAnimal || v.E.Left) continue; if (v.Go != null ? v.Go.Visible : v.Shown) { v.DeadAt = now; v.Beat = v.E.IsUnit ? 0 : v.Beat; dying.Add(v); if (v.Go != null) { if (v.E.Kind != Kind.Weir) Dust(v); Strew(v.E); if (v.E.Kind == Kind.Harbor || v.E.Kind == Kind.Weir) Wreck(v.E.X * Util.F, v.E.Y * Util.F, v.E.Size * .55f, v.Yaw, v.E.Size * 6, v.E.Id, true); } } else { v.Go?.QueueFree(); v.Deck?.QueueFree(); } }
        }
        ModelCache.Baked Attire(Entity e) => ModelCache.Get(e.Kind, e.Owner, e.Owner < 0 ? Faction.Boehmen : W.Players[e.Owner].Faction, e.Kind == Kind.Lord ? 0 : e.Kind == Kind.Relic ? e.Id % 3 + 3 * e.Term : e.Id);
        void Sync(List<Entity> list)
        {
            foreach (var e in list)
            {
                alive.Add(e.Id);
                if (visuals.TryGetValue(e.Id, out var v)) { if (v.Owner == e.Owner && (e.Kind != Kind.Relic || v.Form == e.Term)) continue; if (e.IsUnit) { v.Owner = e.Owner; v.Model = Attire(e); continue; } v.Go?.QueueFree(); }     // wer übergelaufen ist, zieht nur einen anderen Rock an
                v = new Visual { E = e, Owner = e.Owner, Yaw = e.IsUnit || e.IsAnimal ? e.Id * 77 % 360 : e.IsBuilding ? Sides[e.Facing] : e.Kind == Kind.Relic ? 160 + e.Id * 77 % 40 : 0, Hp = e.Hp };
                v.Model = Attire(e); if (e.Kind == Kind.Relic) v.Form = e.Term;
                visuals[e.Id] = v; if (e.IsUnit || e.IsAnimal) { v.Act = new Act { Kind = e.Kind, Seed = e.Id }; v.Last = PosOf(e, 1); if (e.Inside != 0) { v.Host = e.Inside; v.Open = 1; } continue; }
                if (Models.Fits(e.Kind)) { (v.Form, v.Yaw) = Models.Shape(W, e); v.Model = ModelCache.Get(e.Kind, e.Owner, W.Players[e.Owner].Faction, v.Form); }
                if (World.Keeps(e.Kind)) v.Yaw = Models.Front(W, e); v.Go = new Node3D { Position = PosOf(e, 1), Rotation = Util.Yaw(v.Yaw) }; AddChild(v.Go);
                if (e.IsBuilding && !e.Built && !e.Def.Work && e.Kind != Kind.Weir && e.Kind != Kind.Palisade && e.Kind != Kind.Drawbridge) if (e.Def.Tilled) v.Site = Foggy(Util.Grown(e.Kind)); else { v.Site = Foggy(Util.Shaded("site")); v.Site.SetShaderParameter("massive", Models.Fits(e.Kind) || e.Kind == Kind.Tower ? 1f : 0f); v.Poles = Foggy(Util.Shaded("site")); Scaffold(v); }
                v.Parts = ModelCache.Spawn(v.Model, v.Go, v.Site ?? Coat(e.Kind)); if (v.Go.GetNodeOrNull<Node3D>(Blazes.Name) is Node3D glim) glim.Visible = v.Site == null; for (int i = 1; i < v.Parts.Length; i++) if (v.Site != null || v.Model.Source.Parts[i].Motion == Motion.Stage) v.Parts[i].Visible = false;
            }
        }

        // ------------------------------------------------------------ Rauch, Feuer, Gerüst
        static StandardMaterial3D puff, flame; static QuadMesh quad, quadFlame;
        static StandardMaterial3D Soft(bool add)
        {
            // Rauch quillt in Ballen, Flammen sind zerrissen: Wolkenrauschen statt eines glatten Flecks
            const int n = 128; float Cloud(float x, float y, int cells, int seed) { x *= cells; y *= cells; int a = (int)x, b = (int)y; float u = x - a, v = y - b; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return Mathf.Lerp(Mathf.Lerp(MeshData.Hash(a + seed, b), MeshData.Hash(a + 1 + seed, b), u), Mathf.Lerp(MeshData.Hash(a + seed, b + 1), MeshData.Hash(a + 1 + seed, b + 1), u), v); }
            var px = new byte[n * n * 4]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float u = (x + .5f) / n, v = (y + .5f) / n, dx = u * 2 - 1, dy = v * 2 - 1, d = Mathf.Sqrt(dx * dx + dy * dy), f = .52f * Cloud(u, v, 4, add ? 40 : 7) + .28f * Cloud(u, v, 9, 90) + .2f * Cloud(u, v, 19, 150), q = Mathf.Clamp(add ? (1 - d * 1.04f) * 1.5f + (f - .62f) * 2.1f : (1 - d * 1.02f) * 1.35f + (f - .55f) * 1.35f, 0, 1) * Mathf.Clamp((1 - d) * 5, 0, 1);
                    int i = (y * n + x) * 4; byte tone = (byte)(add ? 255 : 255 * Mathf.Clamp(.74f + .5f * (f - .3f), 0, 1)); px[i] = px[i + 1] = px[i + 2] = tone; px[i + 3] = (byte)(255 * q * q * (3 - 2 * q));
                }
            return new StandardMaterial3D { AlbedoTexture = ImageTexture.CreateFromImage(Image.CreateFromData(n, n, false, Image.Format.Rgba8, px)), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, VertexColorUseAsAlbedo = true, BlendMode = add ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix, DisableReceiveShadows = true };
        }
        /// <summary>Stoff für Rauch oder Funken.</summary>
        internal static StandardMaterial3D Puff(bool glow) => glow ? flame ??= Soft(true) : puff ??= Soft(false);
        static CpuParticles3D Particles(Node3D parent, Vector3 at, Color a, Color b, int amount, float life, float speed, float size, bool add, bool once = false)
        {
            quad ??= new QuadMesh { Size = Vector2.One, Material = Puff(false) }; quadFlame ??= new QuadMesh { Size = Vector2.One, Material = Puff(true) };
            var ramp = new Gradient(); ramp.SetColor(0, a); ramp.SetColor(1, new Color(b, 0)); ramp.AddPoint(.25f, a.Lerp(b, .3f)); var grow = new Curve(); grow.AddPoint(new Vector2(0, add ? 1f : .35f)); grow.AddPoint(new Vector2(1, add ? .2f : 1f));
            var p = new CpuParticles3D { Mesh = add ? quadFlame : quad, Position = at, Amount = amount, Lifetime = life, Direction = Vector3.Up, Spread = add ? 12 : once ? 80 : 9, InitialVelocityMin = speed * .7f, InitialVelocityMax = speed, Gravity = new Vector3(once ? 0 : .12f, once ? -.3f : add ? .4f : .05f, .04f), ScaleAmountMin = size * .7f, ScaleAmountMax = size, ScaleAmountCurve = grow, ColorRamp = ramp, AngleMin = 0, AngleMax = 360, OneShot = once, Explosiveness = once ? .9f : 0, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = once ? .6f : add ? .13f : .04f, Preprocess = once ? 0 : life };
            parent.AddChild(p); return p;
        }
        /// <summary>Rauch über einem Schornstein.</summary>
        internal static CpuParticles3D Chimney(Node3D house, V3 at) => Particles(house, Util.V(at), new Color(.8f, .79f, .77f, .5f), new Color(.88f, .87f, .86f), 14, 3.6f, .42f, .5f, false);
        void Dust(Visual v) { var p = Particles(this, v.Go.Position + Vector3.Up * .3f, new Color(.72f, .66f, .56f, .8f), new Color(.6f, .55f, .48f), 26, 1.7f, 1.1f, v.E.Size * .7f, false, true); GetTree().CreateTimer(3).Timeout += () => { if (IsInstanceValid(p)) p.QueueFree(); }; }
        void Scaffold(Visual v)
        {
            var d = new MeshData(); float r = v.E.Size * .5f - .06f, h = Mathf.Max(.5f, v.Model.Source.Height * .85f), foot = v.E.Kind == Kind.Harbor ? -1 : -.1f; var wood = new Rgb(0xA87C50, Mat.Planks); int n = v.E.Size + 1;
            for (int side = 0; side < 4; side++)
            {
                d.Group(0, 0, 0, side * 90); for (int i = 0; i < n - 1; i++) d.Limb(new V3(-r + 2 * r * i / (n - 1), foot, r), new V3(-r + 2 * r * i / (n - 1), h, r), .03f, .025f, wood, 6);
                for (float y = .45f; y < h; y += .55f) { d.Limb(new V3(-r - .08f, y, r), new V3(r + .08f, y + .02f, r), .022f, .022f, wood, 5); if (side % 2 == 0) d.Beam(new V3(-r, y + .03f, r - .1f), new V3(r, y + .03f, r - .1f), .2f, .03f, wood * 1.1f); }
                d.Beam(new V3(-r, .1f, r + .03f), new V3(r * .2f, h * .9f, r + .03f), .03f, .03f, wood);
            }
            d.Group(); for (int i = 0; i < 3; i++) d.At(r * .5f - .18f * i, 0, r * .7f, i * 25).Block(.16f, .1f, .12f, new Rgb(0xB0A898, Mat.Rock), i, .15f);
            v.Scaffold = new Node3D { Position = v.Go.Position }; AddChild(v.Scaffold); v.Scaffold.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(d), MaterialOverride = v.Poles });
            if (v.E.Kind != Kind.Wall) return; if (infill == null) { var f = new MeshData(); for (int i = 0; i < 25; i++) f.At((i % 5 - 2) * .19f, -.11f - .05f * MeshData.Hash(i, 4), (i / 5 - 2) * .19f, i * 37).Block(.23f, .1f, .21f, new Rgb(0x9A9184, Mat.Rock) * (.8f + .3f * MeshData.Hash(i, 2)), i, .3f); infill = Util.ToMesh(f); }
            v.Scaffold.AddChild(v.Fill = new MeshInstance3D { Mesh = infill, MaterialOverride = lit });
        }
        ArrayMesh infill; ShaderMaterial Foggy(ShaderMaterial m) { m.SetShaderParameter("fog_map", fog); m.SetShaderParameter("fog_scale", 1f / W.Size); return m; }
        /// <summary>
        /// Gebäude wachsen vom Fundament aufwärts, das Gerüst ist ihnen ein Stockwerk voraus. Bewegte Teile kommen erst zum Schluss dazu.
        /// Auf Feldern geht der Bewuchs auf, Pfähle werden aus dem Boden gesetzt.
        /// </summary>
        void Raise(Visual v)
        {
            var e = v.E; float done = e.Built ? 1 : e.Progress / (float)e.Def.BuildTicks, sunk = e.Built || e.Kind != Kind.Palisade && e.Kind != Kind.Weir ? 0 : (.9f - .85f * done) * (v.Model.Source.Height + .1f), y = PosOf(e, 1).Y - sunk;
            if (!Mathf.IsEqualApprox(v.Go.Position.Y, y)) v.Go.Position = v.Go.Position with { Y = y };
            if (v.Site == null) return;
            if (e.Built) { for (int i = 0; i < v.Parts.Length; i++) { v.Parts[i].MaterialOverride = Coat(e.Kind); v.Parts[i].Visible = v.Model.Source.Parts[i].Motion != Motion.Stage; } v.Site = v.Poles = null; v.Fill = null; if (v.Go.GetNodeOrNull<Node3D>(Blazes.Name) is Node3D glim) glim.Visible = true; return; }
            float reach = e.Def.Tilled ? v.Model.Source.Height * .95f * (1 - done) : y + Mathf.Lerp(e.Size == 1 && Walled(e, e.TX, e.TY) ? .95f : .07f, v.Model.Source.Height + .05f, done); if (Mathf.IsEqualApprox(reach, v.Reach)) return; v.Reach = reach;
            if (e.Def.Tilled) { v.Site.SetShaderParameter("sunk", reach); return; }
            v.Site.SetShaderParameter("reach", reach); v.Poles.SetShaderParameter("reach", reach + .4f); if (v.Fill != null) v.Fill.Position = Vector3.Up * Mathf.Min(reach - y, v.Model.Source.Height - .5f);
        }
        void Building(Visual v, float dt)
        {
            var e = v.E; if (e.Kind == Kind.Trap) v.Seen = Shown(e); else if (!v.Seen && (W.TeamOf(e.Owner) == W.TeamOf(Me) || Vision.Visible(e))) v.Seen = true;
            if (v.Go.Visible != v.Seen) v.Go.Visible = v.Seen;
            Raise(v); if (!e.Built && v.Seen && World.Inserts(e.Kind) && InView(v.Go.Position)) Beneath(e);
            if (World.Keeps(e.Kind)) Attach(v, false); if (Models.Fits(e.Kind)) Castle(v, dt); else if (e.Built && v.Seen && v.Parts.Length > 1 && Distance < 40 && InView(v.Go.Position)) Turn(v, dt);
            if (v.Scaffold != null) { v.Scaffold.Visible = v.Seen; if (e.Built) { v.Scaffold.QueueFree(); v.Scaffold = null; } }
            bool see = e.Built && v.Seen && Shown(e) && (Vision.RevealAll || Vision.Visible(e)); var src = v.Model.Source;
            if (v.Smoke == null && see && src.Smoke.Count > 0) v.Smoke = Chimney(v.Go, src.Smoke[0]);
            bool burn = see && e.Hp * 2 < e.MaxHp;
            if (burn && v.Fire == null && src.Fire.Count > 0) { var at = Util.V(src.Fire[e.Id % src.Fire.Count]); v.Go.AddChild(v.Fire = Blazes.Pyre(at - Vector3.Up * .06f, .24f, .62f, 7, e.Id, lit)); v.Soot = Particles(v.Go, at + Vector3.Up * .35f, new Color(.16f, .15f, .14f, .7f), new Color(.3f, .29f, .28f), 18, 3f, .7f, .85f, false); }
            if (v.Smoke != null) v.Smoke.Visible = see; if (v.Smoke != null && e.Def.Crafts) v.Smoke.Emitting = v.Busy > .4f; if (e.Def.Guests > 0) Party(v, see, dt); if (v.Fire != null) { v.Fire.Visible = burn; v.Soot.Visible = burn; }
        }
        /// <summary>Bewegte Teile: Wind und Pendel laufen immer, Blasebalg, Kräne und Drehpuppe legen los, sobald im Gebäude gearbeitet wird.</summary>
        void Turn(Visual v, float dt)
        {
            var e = v.E; var parts = v.Model.Source.Parts; bool work = e.Queue != null && e.Queue.Count > 0 || e.Def.Crafts && W.WorkerOf(e) is { Working: true }; v.Busy = Mathf.MoveToward(v.Busy, work ? 1 : 0, dt * .6f); v.Beat += dt * (.22f + .78f * v.Busy);
            float t = now + e.Id * 1.37f, beat = v.Beat + e.Id * 2.1f, gust = Sky.Gust, lift = .5f - .5f * Mathf.Cos(beat * .55f);
            float ship = e.Kind == Kind.Harbor ? Yard(v, dt) : 0; for (int i = 1; i < parts.Count; i++)
            {
                var p = parts[i]; var node = v.Parts[i];
                switch (p.Motion)
                {
                    // Alle Fahnen stehen im selben Wind, unabhängig von der Ausrichtung des Hauses
                    case Motion.Turn: node.Rotation = new Vector3(0, -v.Go.Rotation.Y + .8f + .45f * gust + .12f * Mathf.Sin(t * 2.3f) * (1 + .5f * gust), 0); break;
                    case Motion.Spin: node.Rotation = new Vector3(beat * p.Speed, 0, 0); break;
                    case Motion.Sway: { float w = (.045f + .03f * Mathf.Abs(gust)) * p.Speed; node.Rotation = new Vector3(w * Mathf.Sin(t * 2.1f), 0, w * 1.3f * Mathf.Sin(t * 1.7f + i)); break; }
                    case Motion.Pump: { float q = beat * 2.6f % 6.283f; node.Rotation = new Vector3(.17f * (q < 4 ? Mathf.SmoothStep(0, 1, q / 4) : 1 - Mathf.SmoothStep(0, 1, (q - 4) / 2.283f)) * (.15f + .85f * v.Busy), 0, 0); break; }
                    case Motion.Quintain: { float q = beat / 3.4f, k = Mathf.Floor(q), u = (q - k) * 3.4f; node.Rotation = new Vector3(0, (k + 1 - Mathf.Exp(-1.5f * u) * Mathf.Cos(u * 1.4f)) * 5.3f + .06f * Mathf.Sin(t), 0); break; }
                    case Motion.Nod: { float look = Mathf.Sin(t * .31f), nod = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * .53f)), 6) * Mathf.Sin(t * 5.5f); node.Rotation = new Vector3(.1f * Mathf.Sin(t * .8f) - .2f * nod, .5f * look * look * look, .04f * Mathf.Sin(t * 1.1f)); break; }
                    case Motion.Rope: { float len = .12f + p.Speed * lift; node.Rotation = Hang(t); node.Scale = new Vector3(1, len, 1); break; }
                    case Motion.Hoist: { var hang = Hang(t); node.Rotation = hang; node.Position = Util.V(p.Pivot) + Basis.FromEuler(hang) * new Vector3(0, -(.12f + p.Speed * lift), 0); break; }
                    case Motion.Sails: node.Rotation = new Vector3(0, 0, beat * 1.3f); break;
                    case Motion.Stage: node.Visible = ship >= p.Speed; break;
                    case Motion.Wind: node.Rotation = new Vector3(-p.Speed * lift * 14, 0, 0); break;
                }
            }
            // Esse, Backofen und Sudkessel: Flammen und Funken, solange gearbeitet wird
            if (!Hearth(e.Kind, out var hearth, out float glow)) return; bool hot = v.Busy > .5f && Shown(e);
            if (hot && v.Blaze == null) { v.Go.AddChild(v.Blaze = Blazes.Pyre(Util.V(hearth) - Vector3.Up * glow * .55f, glow * .42f, glow * 1.35f, 4, e.Id, lit)); }
            if (v.Blaze != null) v.Blaze.Visible = hot; if (hot && e.Kind == Kind.Smithy && Distance < 26 && (frame + e.Id) % 70 == 0) Burst(v.Go.Transform * Util.V(new V3(.56f, .4f, .3f)), new Color(1, .85f, .45f, 1), new Color(1, .4f, .08f), 9, .45f, 1.7f, .05f, true);
        }
        static Vector3 Hang(float t) => new Vector3(.05f * Mathf.Sin(t * 1.9f), 0, .07f * Mathf.Sin(t * 1.5f));

        // ------------------------------------------------------------ Burgteile
        MeshInstance3D[] Reshape(Visual v) { if (v.Parts != null) foreach (var p in v.Parts) p.QueueFree(); if (v.Go.GetNodeOrNull(Blazes.Name) is Node old) { v.Go.RemoveChild(old); old.QueueFree(); } if (v.E.Kind == Kind.Pitch && v.Blaze != null) { v.Blaze.QueueFree(); v.Blaze = null; } v.Go.Rotation = Util.Yaw(v.Yaw); v.Wide = true; return v.Parts = ModelCache.Spawn(v.Model, v.Go, v.Site ?? lit); }
        ArrayMesh chain, wallLadder, gateLadder, towerLadder; int frame;
        /// <summary>Wachturm und Feste in der Mauer: Der Wehrgang schließt an, und unten zeigt die Tür zum Hof.</summary>
        void Attach(Visual v, bool now)
        {
            var e = v.E; if (!now && (!v.Seen || (frame + e.Id) % 12 != 0)) return; float yaw = Models.Front(W, e); long ties = e.Built ? Models.Ties(W, e) : 0; if (yaw == v.Yaw && ties == v.Ties) return;
            v.Yaw = yaw; v.Go.Rotation = Util.Yaw(yaw); v.Joint?.QueueFree(); v.Joint = null; v.Ties = ties; int form = e.Kind == Kind.Tower && ties != 0 ? 1 : 0; if (form != v.Form) { v.Form = form; v.Model = ModelCache.Get(e.Kind, e.Owner, W.Players[e.Owner].Faction, form); Reshape(v); } if (ties == 0) return;
            v.Joint = new Node3D { Rotation = -v.Go.Rotation, Position = Vector3.Up * (Base - v.Go.Position.Y) }; v.Go.AddChild(v.Joint); ModelCache.Spawn(ModelCache.Joint(e.Kind, W.Players[e.Owner].Faction, ties), v.Joint, lit);
        }
        /// <summary>Mauerstücke, an deren Stelle die Bauvorschau gerade steht.</summary>
        public readonly HashSet<int> Veiled = new HashSet<int>(); readonly Entity stump = new Entity { Kind = Kind.Wall, Def = Defs.Get(Kind.Wall) };
        /// <summary>Steht unter diesem Neubau hier noch die alte Mauer?</summary>
        bool Walled(Entity site, int x, int y) => W.Rules > 8 && !site.Built && W.Paths.Deck(x, y) == 1;
        /// <summary>Zeichnet die Mauerstücke, in die der Neubau gesetzt wird. Sie stehen, bis er fertig ist.</summary>
        void Beneath(Entity site)
        {
            for (int y = site.TY; y < site.TY + site.Size; y++) for (int x = site.TX; x < site.TX + site.Size; x++)
                {
                    if (!Walled(site, x, y)) continue; stump.TX = x; stump.TY = y; stump.Id = site.Id + x + y; var (form, yaw) = Models.Shape(W, stump); Put(ModelCache.Get(Kind.Wall, site.Owner, W.Players[site.Owner].Faction, form).Meshes[0], new Transform3D(Basis.FromEuler(Util.Yaw(yaw)), Util.At(x + .5f, Base, y + .5f)));
                }
        }
        void Castle(Visual v, float dt)
        {
            var e = v.E; if (!v.Seen) return;
            if ((frame + e.Id) % 12 == 0) { var (form, yaw) = Models.Shape(W, e); if (form != v.Form || yaw != v.Yaw) { v.Form = form; v.Yaw = yaw; v.Model = ModelCache.Get(e.Kind, e.Owner, W.Players[e.Owner].Faction, form); Reshape(v); } }
            // Gleiche fertige Stücke werden gebündelt gezeichnet
            bool single = v.Parts.Length == 1, pack = single && e.Built; if (pack == v.Wide && single) { v.Wide = !pack; v.Parts[0].Visible = v.Wide; } if (pack && !Veiled.Contains(e.Id) && InView(v.Go.Position)) Put(v.Model.Meshes[0], v.Go.Transform);
            if (e.Kind == Kind.Tunnel) { float k = Util.Clamp01(e.WorkAcc / (100f * World.MineStart)); v.Go.Scale = new Vector3(.7f + .3f * k, .12f + .88f * k, .7f + .3f * k); return; }     // wird erst ausgehoben
            if (e.Kind == Kind.Moat || e.Kind == Kind.Pitch)
            {
                float k = e.Built ? 1 : Mathf.Max(.04f, e.Progress / (float)e.Def.BuildTicks); if (e.Kind == Kind.Moat) { var lie = Dug(e.X * Util.F, e.Y * Util.F, v.Yaw, k); if (!v.Go.Transform.IsEqualApprox(lie)) v.Go.Transform = lie; }
                else { Slab(e.X * Util.F, e.Y * Util.F, out float east, out float north); var lie = new Basis(new Vector3(1, east, 0), Vector3.Up, new Vector3(0, -north, 1)) * Basis.FromEuler(Util.Yaw(v.Yaw)).Scaled(Vector3.One * (.3f + .7f * k)); if (!v.Go.Basis.IsEqualApprox(lie)) v.Go.Basis = lie; }
            }
            if (e.Kind == Kind.Pitch)
            {
                if (e.Burn > 0 && v.Blaze == null) { v.Go.AddChild(v.Blaze = Blazes.Pool(v.Form, e.Id, lit)); if (v.Soot == null && MeshData.Hash(e.Id, 641) > .45f) { v.Soot = Particles(v.Go, new Vector3(.7f * MeshData.Hash(e.Id, 642) - .35f, .66f, .7f * MeshData.Hash(e.Id, 643) - .35f), new Color(.105f, .095f, .09f, .50f), new Color(.27f, .26f, .25f), 18, 3.4f, .95f, 1.75f, false); v.Soot.EmissionSphereRadius = .40f; v.Soot.ColorRamp.SetColor(0, new Color(.20f, .12f, .08f, 0)); } }
                if (v.Blaze != null) v.Blaze.Visible = Vision.RevealAll || Vision.Visible(e); return;
            }
            if (e.Kind == Kind.Brazier)
            {
                if (v.Blaze == null && e.Built) { var sparks = Particles(v.Go, Vector3.Up * .85f, new Color(1, .72f, .30f, 1), new Color(1, .30f, .05f), 7, 1.7f, .75f, .030f, true); sparks.EmissionSphereRadius = .10f; sparks.Spread = 22; v.Blaze = sparks; v.Soot = Particles(v.Go, Vector3.Up * 1.15f, new Color(.3f, .28f, .27f, .35f), new Color(.5f, .49f, .48f), 8, 2.4f, .6f, .4f, false); }
                if (v.Blaze != null) v.Blaze.Visible = v.Soot.Visible = Vision.RevealAll || Vision.Visible(e); return;
            }
            if (e.Kind == Kind.Drawbridge && InView(v.Go.Position)) Put(ModelCache.Get(Kind.Moat, e.Owner, W.Players[e.Owner].Faction, Models.MoatSpanned).Meshes[0], Dug(e.X * Util.F, e.Y * Util.F, v.Yaw));     // Die Brücke steht fest auf der Höhe der Burg, der Graben darunter folgt dem Land
            if (single || !e.Built) { if (!single) v.Parts[1].Visible = false; return; }
            // Fallgitter hebt sich für eigene Leute, die Zugbrücke geht hoch, sobald Feinde nahen
            var part = v.Model.Source.Parts[1]; var node = v.Parts[1]; node.Visible = true; bool grate = part.Motion == Motion.Grate;
            if ((frame + e.Id) % 10 == 0)
            {
                bool friend = false, foe = false; foreach (var u in W.Units) { if (u.Dead || u.Up) continue; float d = new Vector2(u.X - e.X, u.Y - e.Y).Length() * Util.F; if (W.TeamOf(u.Owner) == W.TeamOf(e.Owner)) friend |= d < (grate ? 1.9f : 1.5f); else foe |= d < 5.5f && Shown(u); }
                v.Shown = grate ? friend : friend || !foe;
            }
            v.Open = Mathf.MoveToward(v.Open, v.Shown ? 1 : 0, dt * (grate ? 1.6f : .8f)); float s = v.Open * v.Open * (3 - 2 * v.Open);
            if (grate) { float left = 1 - .84f * s; node.Position = Util.V(part.Pivot) + Vector3.Up * (1.3f * (1 - left)); node.Scale = new Vector3(1, left, 1); return; }     // verschwindet nach oben im Mauerwerk
            node.Rotation = new Vector3(Mathf.DegToRad(78 * (1 - s)), 0, 0); if (!InView(v.Go.Position)) return;
            if (chain == null) { var c = new MeshData(); for (int i = 0; i < 12; i++) c.At(0, 0, i / 12f + .04f, 0, 0).Box(i % 2 == 0 ? .035f : .014f, i % 2 == 0 ? .014f : .035f, .075f, new Rgb(0x5A6066, Mat.Metal)); chain = Util.ToMesh(c); }
            foreach (int q in new[] { -1, 1 }) { var a = v.Go.Transform * Util.V(new V3(q * .3f, 1.47f, -.47f)); var b = v.Go.Transform * (Util.V(part.Pivot) + node.Basis * Util.V(new V3(q * .4f, .1f, .92f))); var dir = b - a; float len = dir.Length(); Put(chain, new Transform3D(Basis.LookingAt(dir / len, Mathf.Abs(dir.Y / len) > .98f ? Vector3.Right : Vector3.Up).ScaledLocal(new Vector3(1, 1, len)), a)); }
        }
        /// <summary>Höhe einer Einheit auf Wehrgang und Treppe, dazu die Sturmleiter beim Klettern. Liefert den Versatz auf der Karte.</summary>
        Vector2 Lift(Visual v, float alpha, float dt)
        {
            var e = v.E; float x = Mathf.Lerp((float)e.PX, e.X, alpha) * Util.F, y = Mathf.Lerp((float)e.PY, e.Y, alpha) * Util.F;
            v.Covered = (e.Up || W.Rules > 8) && Models.Hidden(W, x, y, e.Up); if (v.Covered || W.Paths.Indoors(e.X >> 10, e.Y >> 10)) { v.Open = 0; v.Lift = e.Up ? Models.Standing(W, x, y) : 0; return Vector2.Zero; }
            if (ramps.Count > 0 && !e.Up && ramps.TryGetValue((e.Y >> 10) * W.Size + (e.X >> 10), out var tower) && W.TeamOf(e.Owner) == W.TeamOf(tower.E.Owner) && W.ClimbOf(e) != Climb.None) return InTower(v, tower, x, y, dt); v.Open = e.Kind == Kind.SiegeTower ? v.Open : 0;
            if (e.Climb == 0 || e.Up) { float want = e.Up ? Models.Standing(W, x, y) : ruins.Count > 0 ? Debris(x, y) : 0; if (e.Up && ramps.Count > 0) want = OnBridge(x, y, want); v.Lift = Mathf.Abs(want - v.Lift) < .002f ? want : Mathf.Lerp(v.Lift, want, 1 - Mathf.Exp(-(want < v.Lift - .4f ? 9 : 16) * dt)); return Vector2.Zero; }
            int tx = e.X >> 10, ty = e.Y >> 10, dx = DX[e.Facing], dy = DY[e.Facing];
            var b = W.InMap(tx + dx, ty + dy) ? W.Get(W.Occ[(ty + dy) * W.Size + tx + dx]) : null; float top = Models.DeckOf(b == null ? Kind.Wall : b.Kind), t = e.Climb / (float)World.ClimbTicks; v.Lift = Mathf.Lerp(v.Lift, top * t, 1 - Mathf.Exp(-14 * dt));
            v.Rung = true; bool rope = (W.ClimbOf(e) & Climb.Ladders) == 0; var edge = new Vector2(tx + .5f + dx * .5f, ty + .5f + dy * .5f); var mesh = rope ? Rope(top) : top == Models.GateTop ? gateLadder ??= Util.ToMesh(Models.Ladder(top)) : top == Models.BastionTop ? towerLadder ??= Util.ToMesh(Models.Ladder(top)) : wallLadder ??= Util.ToMesh(Models.Ladder(top));
            Put(mesh, new Transform3D(Basis.FromEuler(Util.Yaw(Mathf.RadToDeg(Mathf.Atan2(dx, dy)))), Util.At(edge.X, Base, edge.Y))); v.Yaw = Mathf.RadToDeg(Mathf.Atan2(dx, dy)); return edge + new Vector2(dx, dy) * (rope ? -.17f : -.4f + .36f * t) - new Vector2(x, y);
        }
        /// <summary>Aufgebrochene Fallgruben bleiben noch eine Weile offen liegen.</summary>
        readonly List<(MeshInstance3D go, float at, int tile)> pits = new List<(MeshInstance3D, float, int)>();
        public void Sprung(int x, int y)
        {
            int tx = x >> 10, ty = y >> 10; var go = new MeshInstance3D { Mesh = ModelCache.Get(Kind.Trap, -1, Faction.Boehmen, 1).Meshes[0], MaterialOverride = lit, Transform = Dug(tx + .5f, ty + .5f) }; AddChild(go); pits.Add((go, now, ty * W.Size + tx));
            var at = go.Position + Vector3.Up * .2f; Burst(at, new Color(.5f, .4f, .28f, .9f), new Color(.6f, .52f, .4f), 26, 1.4f, 1.7f, .7f, false); Burst(at, new Color(.55f, .62f, .25f, 1), new Color(.6f, .45f, .2f), 14, .9f, 2.4f, .1f, true);
        }
        public void Poured(float x, float y) { var at = Util.At(x, .7f, y); Burst(at, new Color(.12f, .08f, .05f, 1), new Color(.2f, .12f, .06f), 34, .7f, 1.5f, .34f, false); Burst(at, new Color(1, .55f, .16f, 1), new Color(.8f, .2f, .05f), 14, .5f, 2f, .16f, true); Burst(at + Vector3.Up * .3f, new Color(.9f, .88f, .84f, .7f), new Color(.8f, .8f, .8f), 16, 2.2f, 1f, .9f, false); }

        void Put(Mesh mesh, in Transform3D t) { if (!batches.TryGetValue(mesh, out var b)) batches[mesh] = b = new Batch(this, mesh, lit); b.Add(t); }
        /// <summary>Weit entfernte Figuren nehmen das grobe Netz, was außerhalb des Bildes liegt, wird gar nicht gerechnet.</summary>
        bool InView(Vector3 p) { float x = p.X - Focus.X, y = -p.Z - Focus.Y, r = Distance * 1.35f + 5; return x * x + y * y < r * r; }
        void Draw(Visual v)
        {
            if (v.Within || v.Covered) return; int load = Pack(v.E); if (v.E.Kind == Kind.Settler) { if (v.Act.Job == Models.Job.Rod) v.Angler = true; else if (v.E.Order == Order.Gather) v.Angler = false; if (load == 0 && v.Angler) load = 10; }
            crowd.Draw(v.Model, v.Pose, v.Act, Distance > (v.E.IsShip ? 25 : 21), load);
        }
        Models.Job JobOf(Entity e)
        {
            if (e.Order == Order.Build || e.Order == Order.Repair) return Models.Job.Hammer; if (Travels(e)) return Models.Job.Stick; var t = W.Get(e.Target);
            if (e.Order == Order.Work) return t != null && t.Kind == Kind.Bakery ? Models.Job.Peel : Models.Job.Paddle; if (e.Order == Order.Gather && t != null && t.Def.Tilled) return t.Kind == Kind.Wheat ? Models.Job.Scythe : t.Kind == Kind.Hopyard ? Models.Job.Hops : Models.Job.Hoe;
            if (e.Order == Order.Gather && t != null) return t.Kind == Kind.Tree ? Models.Job.Axe : t.Kind == Kind.StoneRock || t.Kind == Kind.SilverRock ? Models.Job.Pick : t.IsAnimal ? t.Hp > 0 && t.Kind != Kind.Sheep ? Models.Job.Javelin : Models.Job.Knife : t.Kind == Kind.Berries ? Models.Job.Basket : t.Kind == Kind.ShoreFish ? Models.Job.Rod : Models.Job.Hoe;
            return e.Carry == Res.Grain ? Models.Job.Scythe : e.Carry == Res.Wood ? Models.Job.Axe : e.Carry == Res.Stone || e.Carry == Res.Silver ? Models.Job.Pick : Models.Job.Hoe;
        }

        // ------------------------------------------------------------ Kurze Effekte
        void Burst(Vector3 at, Color a, Color b, int amount, float life, float speed, float size, bool glow)
        {
            if (bursts > 24) return; bursts++; var p = Particles(this, at, a, b, amount, life, speed, size, glow, true); if (glow) { p.Gravity = new Vector3(0, -3, 0); p.EmissionSphereRadius = .04f; } else p.EmissionSphereRadius = .12f;
            GetTree().CreateTimer(life + .3f).Timeout += () => { bursts--; if (IsInstanceValid(p)) p.QueueFree(); };
        }
        public void Impact(float x, float y, bool shell)
        {
            if (foam != null && Wet(x, y)) { Splash(x, y, shell ? 1.1f : .9f); return; } var at = Util.At(x, Land.Height(x, y) + .15f, y); Burst(at, new Color(.55f, .46f, .34f, .85f), new Color(.62f, .56f, .46f), 22, 1.3f, 1.6f, .7f, false); if (shell) Burst(at, new Color(1, .8f, .4f, 1), new Color(1, .3f, .1f), 16, .35f, 3f, .35f, true);
        }
        public void Muzzle(int fx, int fy)
        {
            Visual gun = null; foreach (var v in visuals.Values) if ((v.E.Kind == Kind.Cannon || v.E.Kind == Kind.ThunderCog) && v.E.X == fx && v.E.Y == fy) gun = v; if (gun == null) return;
            var at = gun.Pose * (gun.E.IsShip ? Util.V(gun.Act.Skin[Spars.Gun].At(new V3(0, 1.1f, 1.62f))) : new Vector3(0, .6f, -.86f)); Burst(at, new Color(1, .85f, .5f, 1), new Color(1, .4f, .1f), 14, .22f, 2.4f, .5f, true); Burst(at, new Color(.86f, .85f, .82f, .9f), new Color(.7f, .7f, .7f), 26, 2.4f, 1.1f, .95f, false);
        }
        /// <summary>Schuss einer Muskete: Feuer an Mündung und Pfanne, dann eine helle Pulverwolke, die langsam wegzieht.</summary>
        public void Volley(int fx, int fy)
        {
            if (Distance > 44) return; Visual gun = null; foreach (var v in visuals.Values) if (v.E.Kind == Kind.Janissary && v.E.X == fx && v.E.Y == fy) gun = v; if (gun == null) return; var hold = gun.Act.Skin[Bones.Extra]; var J = new V3(0, .255f, 0);
            var at = gun.Pose * Util.V(hold.At(J + new V3(0, .021f, Models.GunMuzzle))); var pan = gun.Pose * Util.V(hold.At(J + new V3(.02f, .03f, .02f))); if (Distance < 26 && bursts < 10) Burst(pan, new Color(1, .9f, .6f, 1), new Color(1, .5f, .15f), 4, .14f, .7f, .1f, true);
            Burst(at, new Color(1, .88f, .55f, 1), new Color(1, .42f, .1f), 9, .13f, 2.6f, .2f, true); Burst(at, new Color(.95f, .94f, .92f, .9f), new Color(.8f, .8f, .82f), 17, 1.9f, .7f, .46f, false);
        }
        public void Sparks(float x, float y, Kind k) { if (Distance < 30 && (Defs.Get(k).Tags & (Tag.Infantry | Tag.Mounted)) != 0 && k != Kind.Settler) Burst(Util.At(x, Land.Height(x, y) + .6f, y), new Color(1, .9f, .6f, 1), new Color(1, .5f, .15f), 6, .25f, 1.8f, .07f, true); }
        public void Chips(float x, float y, Kind k) { var c = k == Kind.Tree ? new Color(.85f, .66f, .42f, 1) : k == Kind.StoneRock ? new Color(.75f, .72f, .66f, 1) : k == Kind.SilverRock ? new Color(.85f, .92f, 1, 1) : k == Kind.Workshop ? new Color(.74f, .56f, .36f, 1) : new Color(0, 0, 0, 0); if (c.A > 0) Burst(Util.At(x, Land.Height(x, y) + .35f, y), c, c, 5, .5f, 1.5f, .075f, false); }

        public void Tick(float dt, float alpha, List<Entity> selection)
        {
            if (Still) dt = 0; now += dt; frame++; Sky.Blow(now); if (puff != null) puff.AlbedoColor = Colors.White.Lerp(new Color(.34f, .37f, .48f), Sky.Night);      // Rauch leuchtet nachts nicht
            if (W.Tick - lastVision >= 4 || W.Tick < lastVision) { lastVision = W.Tick; Vision.Update(); }
            UpdateFog(dt); Refresh(); ramps.Clear(); foreach (var u in W.Units) if (u.RampAt >= 0 && visuals.TryGetValue(u.Id, out var t)) ramps[u.RampAt] = t;
            foreach (var v in visuals.Values)
            {
                var e = v.E; if (e.Inside != 0) { aboard.Add(v); continue; }
                if (e.IsUnit || e.IsAnimal) { v.Shown = Shown(e); if (v.Shown) { if (e.IsShip) Sailing(v, alpha, dt); else Animate(v, alpha, dt); } else if (v.Deck != null) v.Deck.Visible = false; }
                else if (e.IsBuilding) Building(v, dt); else if (e.Kind == Kind.Relic) Shrine(v);
            }
            foreach (var v in aboard) Aboard(v, alpha, dt); aboard.Clear();
            for (int i = dying.Count - 1; i >= 0; i--)
            {
                var v = dying[i]; float t = now - v.DeadAt;
                if (t > (v.E.IsUnit ? 11 : 1.6f)) { v.Go?.QueueFree(); v.Scaffold?.QueueFree(); v.Deck?.QueueFree(); dying.RemoveAt(i); continue; }
                if (v.E.IsShip) { Sinking(v, t, dt); continue; } if (v.Adrift) { if (Drown(v, t, dt)) dying.RemoveAt(i); continue; }
                if (v.E.IsUnit)
                {
                    bool tower = v.E.Kind == Kind.SiegeTower; if (t > 8.5f) v.Pose.Origin += Vector3.Down * (dt * (tower ? .4f : .16f));
                    if (tower && t > 1.22f && v.Busy == 0) { v.Busy = 1; float to = v.E.Id % 2 == 0 ? 1 : -1; for (int k = 0; k < 4; k++) Burst(Local(v.Pose, to * (.7f + .75f * k), .15f, 0), Earth, Haze, 22, 2.1f, 1.5f, 1.1f, false); }
                    if (!InView(v.Pose.Origin)) continue; v.Act.Dead = t; v.Act.Time = now; v.Act.Dt = dt; if (t < 2.2f || t < 11) v.Act.Step(v.Model.Source.Rig); Draw(v); }
                else { if (!v.Wide) { v.Wide = true; v.Parts[0].Visible = true; } if (v.E.Def.Work) { v.Go.Visible = false; continue; } v.Go.Position += Vector3.Down * (dt * (v.Model.Source.Height + .3f) / 1.5f); v.Go.Rotation = new Vector3(Mathf.Sin(t * 30) * .012f, v.Go.Rotation.Y, t * .05f); }
            }
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                var (go, at, dir) = falling[i]; float t = now - at; if (t > 3.2f) { go.QueueFree(); falling.RemoveAt(i); continue; }
                float a = Mathf.Min(1.5f, 1.5f * t * t * .9f), bounce = t > 1.05f ? .06f * Mathf.Exp(-(t - 1.05f) * 5) * Mathf.Sin((t - 1.05f) * 18) : 0; go.Basis = new Basis(new Vector3(Mathf.Cos(dir), 0, Mathf.Sin(dir)), a - bounce) * new Basis(Vector3.Up, dir) * Basis.FromScale(Vector3.One); if (t > 2) go.Position += Vector3.Down * (dt * .55f);
            }
            Seep(); Ruins(); critters.Tick(dt, Focus, Distance); AtSea();
            foreach (var b in batches.Values) b.Flush(); crowd.Flush(); if (GetViewport().GetCamera3D() is { } cam) grove.Show(cam, App.I.Sun.GlobalBasis.Z, Grove.Rough);
            if (planted != Options.Detail) { planted = Options.Detail; scape.Plant(lit, leaf, planted == 0 ? 0 : planted == 1 ? 8 : 18); }
            Shots(alpha); Rings(alpha, selection); Routes(selection); Marches(selection, alpha); Rallies(dt, selection); Zones(selection); Lineup(); Flares();
        }

        /// <summary>Wachen auf dem Wehrgang blicken ins Vorfeld: zu den Seiten ohne Anschluss, die von den eigenen Häusern wegführen.</summary>
        float Gaze(Visual v)
        {
            if (now - v.GazeAt < 2) return v.Gaze; var e = v.E; v.GazeAt = now; v.Gaze = v.Yaw; int x = e.X >> 10, y = e.Y >> 10; var dir = Vector2.Zero;
            var (hx, hy) = Models.Inside(W, e.Owner, x, y); var away = new Vector2(e.X * Util.F - hx, e.Y * Util.F - hy);
            foreach (var (sx, sy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) if (W.Paths.Deck(x + sx, y + sy) == 0 && sx * away.X + sy * away.Y > 0) dir += new Vector2(sx, sy);
            if (dir != Vector2.Zero) v.Gaze = Mathf.RadToDeg(Mathf.Atan2(dir.X, dir.Y)) + (MeshData.Hash(e.Id, 9) - .5f) * 44; return v.Gaze;
        }

        /// <summary>Überträgt den Zustand der Simulation auf die Figur; die Bewegung selbst rechnet <see cref="Act"/>.</summary>
        void Animate(Visual v, float alpha, float dt)
        {
            var e = v.E; var a = v.Act; const float Sec = 1f / 20; float dx = e.X - e.PX, dy = e.Y - e.PY, want = v.Yaw, step = Mathf.Sqrt(dx * dx + dy * dy); bool moving = e.Moving && step > (e.IsAnimal ? 3.5f : 7.7f); var target = e.Target != 0 ? W.Get(e.Target) : null;
            if (moving) want = Mathf.RadToDeg(Mathf.Atan2(dx, dy)); else if (target != null && (target.X != e.X || target.Y != e.Y) && !(e.IsAnimal && e.Hp <= 0)) want = Mathf.RadToDeg(Mathf.Atan2(target.X - e.X, target.Y - e.Y)); else if (e.Up && e.Order == Order.Idle) want = Gaze(v); else if (e.Front >= 0 && e.Order == Order.Idle) want = 90 - e.Front * 360f / 1024; if (moving) v.GazeAt = -9;
            bool horse = (e.Def.Tags & Tag.Mounted) != 0, siege = (e.Def.Tags & Tag.Siege) != 0, tall = e.Kind == Kind.SiegeTower; if (v.Host != 0) Emerge(v); if (e.Kind == Kind.Settler && (e.Order == Order.Work || e.Order == Order.Repair || v.Nook != Vector2.Zero)) want = AtBench(v, want, moving, dt); else v.Within = false; if (tall) want = Steer(v, want, dt); else if (e.Kind == Kind.Ram && e.Stand != 0 && e.Order == Order.Attack && Mathf.Abs(e.X - e.SpotX) + Mathf.Abs(e.Y - e.SpotY) < 1.4f * Defs.One) want = Sides[e.Facing];      // vor der Wand: zu ihr hin, notfalls rückwärts rollend
            if (siege) a.Back = moving && dx * Mathf.Sin(Mathf.DegToRad(v.Yaw)) + dy * Mathf.Cos(Mathf.DegToRad(v.Yaw)) < -.3f * step; v.Yaw = Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(v.Yaw), Mathf.DegToRad(want), 1 - Mathf.Exp(-(tall ? 2.1f : siege ? 5 : horse ? 7 : e.IsAnimal ? 8 : 12) * dt)));
            v.Rung = false; float low = v.Lift; var side = Lift(v, alpha, dt); bool ladder = v.Rung, cling = e.Climb > 0 && !e.Up && !W.Paths.Indoors(e.X >> 10, e.Y >> 10);
            // Wer an Leiter, Seil oder Turm greift oder oben heraustritt, tut das von dort, wo er eben stand
            if (cling != v.Clung) { v.Clung = cling; var here = PosOf(e, alpha); var gap = new Vector2(v.Last.X - here.X, here.Z - v.Last.Z) - side; if (gap.LengthSquared() < 2.6f) v.Shift = gap; }
            if (v.Shift != Vector2.Zero) { side += v.Shift; v.Shift *= Mathf.Exp((cling ? -7 : v.Size < .99f ? -1.7f : -4) * dt); if (v.Shift.LengthSquared() < 1e-5f) v.Shift = Vector2.Zero; }
            var pos = PosOf(e, alpha) + new Vector3(side.X, 0, -side.Y); float moved = new Vector2(pos.X - v.Last.X, pos.Z - v.Last.Z).Length(); v.Last = pos; if (moved > 1.5f) moved = 0; if (e.Climb > 0 && !e.Up) moving = !ladder && moved > dt * .3f; else if (v.Shuffle) { moving = true; step = Mathf.Max(step, moved / Mathf.Max(dt, .001f) / 20 / Util.F); } v.Pose = new Transform3D(Basis.FromEuler(Util.Yaw(v.Yaw)), pos); v.Adrift = false; if (v.Size < 1) { v.Size = Mathf.MoveToward(v.Size, 1, dt * .6f); v.Pose.Basis = v.Pose.Basis.ScaledLocal(Vector3.One * v.Size); }
            if (e.Hp < v.Hp) v.HurtAt = now; v.Hp = e.Hp; if (!InView(pos)) return;
            if (e.IsAnimal)
            {
                a.Time = now; a.Dt = dt; a.Moving = moving; a.Moved = moving ? moved : 0; a.Speed = Mathf.Lerp(a.Speed, moving ? step * Util.F * 20 : 0, 1 - Mathf.Exp(-10 * dt)); a.Hurt = Util.Clamp01(1 - (now - v.HurtAt) * 3.2f); a.Dead = -1;
                a.Fleeing = moving && e.Auto; a.Combat = target != null; a.Since = e.LastAttackTick > 0 ? (W.Tick + alpha - e.LastAttackTick) * Sec : 99; if (e.Hp <= 0) { if (v.DeadAt == 0) v.DeadAt = now - (W.Tick < 5 ? 9 : 0); a.Dead = now - v.DeadAt + .0001f; } a.Step(v.Model.Source.Rig); Draw(v); return;
            }
            Perform(v, alpha, dt, moving, ladder ? Mathf.Abs(v.Lift - low) : moved, step * Util.F * 20, ladder);
        }
        /// <summary>Was eine Einheit an ihrem Ort gerade tut: gehen, steigen, kämpfen, arbeiten.</summary>
        void Perform(Visual v, float alpha, float dt, bool moving, float moved, float speed, bool ladder)
        {
            var e = v.E; var a = v.Act; const float Sec = 1f / 20; var target = e.Target != 0 ? W.Get(e.Target) : null; a.Time = now; a.Dt = dt; a.Moving = moving; a.Climbing = ladder; a.Moved = moving || ladder ? moved : 0; a.Speed = Mathf.Lerp(a.Speed, moving ? speed : 0, 1 - Mathf.Exp(-10 * dt)); a.Hurt = Util.Clamp01(1 - (now - v.HurtAt) * 3.2f); a.Dead = -1;
            float cool = e.Kind == Kind.Settler && target != null && target.IsAnimal ? 32 : Mathf.Max(8, W.CooldownOf(e)), since = W.Tick + alpha - e.LastAttackTick, until = e.NextAttack - W.Tick - alpha; a.Cool = cool * Sec; a.Since = e.LastAttackTick > 0 ? since * Sec : 99; bool foe = target != null && (target.Owner >= 0 && W.TeamOf(target.Owner) != W.TeamOf(e.Owner) || target.IsAnimal && target.Hp > 0);
            float near = foe ? new Vector2(target.X - e.X, target.Y - e.Y).Length() * Util.F - (target.IsBuilding ? target.Size * .5f : 0) : 99; a.Combat = foe && (near < e.Def.Range * Util.F + 1.6f || since < cool + 6); a.Until = a.Combat && !moving && (e.LastAttackTick > 0 || W.Planted(e)) && until > -1 ? Mathf.Max(0, until * Sec) : 99;
            a.Working = e.Working && !moving; a.Rage = World.Raging(e) ? 1 : 0; a.Loaded = Pack(e) >= 0; if (e.Kind == Kind.Settler) { a.Job = JobOf(e); a.Bare = e.Order == Order.Work ? !a.Working : e.Carry >= Res.Flour && e.Carry != Res.None && a.Loaded && !e.Working; int mood = W.Players[e.Owner].Mood; a.Mood = mood >= World.Joining ? 1 : mood < World.Leaving ? -1 : 0; int beat = e.Order == Order.Build || e.Order == Order.Repair ? 16 : a.Job == Models.Job.Rod ? 100 : 20; a.Beat = (((W.Tick + e.Id) % beat + alpha) / beat) % 1; if (a.Job == Models.Job.Knife && target != null && target.Hp > 0) a.Working = !moving && near < 1.6f; } else a.Beat = e.Kind == Kind.FishingBoat ? ((W.Tick + e.Id) % 100 + alpha) / 100 : 0;
            a.Step(v.Model.Source.Rig); Draw(v); if (a.Working && a.Job == Models.Job.Rod && e.Kind == Kind.Settler && foam != null) Angling(v);
        }

        void Shots(float alpha)
        {
            alive.Clear();
            foreach (var p in W.Projectiles)
            {
                if (!Vision.Visible(p.X1, p.Y1) && !Vision.Visible(p.X0, p.Y0)) continue;
                if (W.Tick < p.Born) continue; alive.Add(p.Id); bool big = p.Source == Kind.Catapult, shell = p.Source == Kind.Cannon || p.Source == Kind.ThunderCog; bool axe = p.Source == Kind.Axeman; var mesh = big ? stone : shell ? ball : p.Source == Kind.BoltThrower ? bolt : p.Source == Kind.Settler || p.Source == Kind.Longship || p.Source == Kind.Drekkar ? javelin : axe ? hatchet : p.Source == Kind.Janissary ? bullet : p.Fire ? fireArrow : arrow; if (p.Fire && mesh == bolt) mesh = fireBolt;
                if (!shots.TryGetValue(p.Id, out var t)) { shots[p.Id] = t = new MeshInstance3D { Mesh = mesh, MaterialOverride = lit }; AddChild(t); if (mesh == fireArrow) t.AddChild(Blazes.Tail(.25f, .13f, .40f, lit)); else if (mesh == fireBolt) t.AddChild(Blazes.Tail(.44f, .24f, .72f, lit)); if (Aloft(p, out var deckAt)) decks[p.Id] = deckAt; }
                float k = Util.Clamp01((W.Tick + alpha - p.Born) / Mathf.Max(1, p.Lands - p.Born));
                float d = new Vector2(p.X1 - p.X0, p.Y1 - p.Y0).Length() * Util.F, h0 = p.Source == Kind.Tower ? Models.TowerTop + .46f : p.Source == Kind.Hall ? 2.4f : p.Source == Kind.Fortress ? 2.7f : axe ? .88f : p.Source == Kind.Janissary ? .74f : .6f, h1 = axe ? .52f : .4f; if (p.High) h0 = Models.PlatformAt + .55f; else if (p.Source == Kind.Bastion) h0 = Models.BastionTop + .5f; else if (p.Source.Mobile() && W.Paths.Deck(p.X0 >> 10, p.Y0 >> 10) == 1) h0 += Models.Standing(W, p.X0 * Util.F, p.Y0 * Util.F); var aim = W.Get(p.Target); if (aim != null && aim.Up) h1 += Models.Standing(W, p.X1 * Util.F, p.Y1 * Util.F);
                bool deck = decks.TryGetValue(p.Id, out var from); if (aim != null && aim.IsShip) h1 = Terrain.WaterLevel + .3f; else if (Wet(p.X1 * Util.F, p.Y1 * Util.F)) h1 = Terrain.WaterLevel;
                Vector3 At(float q) => (deck ? from.Lerp(Util.At(p.X1 * Util.F, h1, p.Y1 * Util.F), q) : Util.At(Mathf.Lerp((float)p.X0, p.X1, q) * Util.F, Mathf.Lerp(h0, h1, q), Mathf.Lerp((float)p.Y0, p.Y1, q) * Util.F)) + Vector3.Up * (d * (big ? .9f : shell ? .12f : p.Source == Kind.BoltThrower ? .16f : axe ? .2f : p.Source == Kind.Janissary ? .02f : .35f) * q * (1 - q));
                var pos = At(k); var dir = At(k + .03f) - pos; t.Position = pos;
                if (dir.LengthSquared() > 1e-6f && Mathf.Abs(dir.Normalized().Y) < .99f) t.Basis = Basis.LookingAt(dir); if (axe) t.Basis = (Basis.LookingAt(new Vector3(dir.X, dir.LengthSquared() > 1e-6f ? 0 : -1, dir.Z) + new Vector3(1e-4f, 0, 1e-4f)) * new Basis(Vector3.Right, -(k * Mathf.Max(1, Mathf.Round(d * .75f + MeshData.Hash(p.Id, 3) * .6f)) + .04f + .16f * MeshData.Hash(p.Id, 5)) * Mathf.Tau)).Scaled(Vector3.One * 1.2f);
            }
            gone.Clear(); foreach (var kv in shots) if (!alive.Contains(kv.Key)) gone.Add(kv.Key);
            foreach (int id in gone) { var s = shots[id]; if ((s.Mesh == fireArrow || s.Mesh == fireBolt) && bursts < 14 && InView(s.Position)) Burst(s.Position, new Color(1, .75f, .3f, 1), new Color(1, .25f, .05f), 7, .4f, .9f, .17f, true); s.QueueFree(); shots.Remove(id); decks.Remove(id); }
        }

        void Rings(float alpha, List<Entity> sel)
        {
            for (int i = 0; i < Mathf.Max(rings.Count, sel.Count); i++)
            {
                if (i >= rings.Count) rings.Add(Flat(ringMat));
                rings[i].Visible = i < sel.Count; if (i >= sel.Count) continue;
                var e = sel[i]; if (e.IsUnit && visuals.TryGetValue(e.Id, out var who) && who.Covered) { rings[i].Visible = false; continue; } rings[i].Position = PosOf(e, alpha) + Vector3.Up * .07f; rings[i].Rotation = Vector3.Zero; if (e.IsShip && visuals.TryGetValue(e.Id, out var hull)) { float l = e.Def.Length * Util.F; rings[i].Mesh = wide; rings[i].Position = hull.Pose.Origin with { Y = hull.Tilt.Z + .05f }; rings[i].Rotation = Util.Yaw(hull.Yaw); rings[i].Scale = new Vector3(l * .66f, 1, l * 1.22f); continue; }
                bool small = e.IsUnit || e.IsAnimal; rings[i].Mesh = small ? ring : wide; float s = e.IsAnimal ? .95f : e.IsUnit ? e.Kind == Kind.SiegeTower ? 1.6f : e.Kind == Kind.TradeCart ? 1.9f : (e.Def.Tags & (Tag.Mounted | Tag.Siege)) != 0 ? 1.25f : .8f : e.Size * 1.35f; rings[i].Scale = new Vector3(s, 1, s);
            }
            float t = now - pingAt; ping.Visible = t < .45f; if (ping.Visible) ping.Scale = Vector3.One * (1.3f - t * 2.4f);
        }

        readonly List<int> dug = new List<int>();
        void UpdateFog(float dt)
        {
            float k = 1 - Mathf.Exp(-6 * dt); var s = Vision.State;
            if (W.Buildings.Count != buildingCount || frame % 40 == 0)
            {
                buildingCount = W.Buildings.Count; Array.Clear(worn);
                foreach (var b in W.Buildings) { if (b.Kind == Kind.Trap || !visuals.TryGetValue(b.Id, out var v) || !v.Seen) continue; byte q = (byte)(b.Def.Tilled ? 150 : 255); for (int y = b.TY; y < b.TY + b.Size; y++) for (int x = b.TX; x < b.TX + b.Size; x++) worn[y * W.Size + x] = q; }
            }
            // Löcher im Gelände
            foreach (int i in dug) fogPx[i * 4 + 3] = 0; dug.Clear();
            foreach (var b in W.Buildings) if ((b.Kind == Kind.Moat || b.Kind == Kind.Drawbridge) && (b.Built || b.Progress > 0 || b.Kind == Kind.Drawbridge) && visuals.TryGetValue(b.Id, out var v) && v.Seen) dug.Add(b.TY * W.Size + b.TX);
            for (int i = pits.Count - 1; i >= 0; i--) { var (go, at, tile) = pits[i]; if (now - at > 14 || W.Occ[tile] != 0) { go.QueueFree(); pits.RemoveAt(i); } else dug.Add(tile); }
            foreach (int i in dug) fogPx[i * 4 + 3] = 255;
            if (Sky.Night > 0 && W.Tick - lampAt > 20 || W.Tick < lampAt)
            {
                // Lichtkreise um bewohnte Gebäude
                lampAt = W.Tick; Array.Clear(lamp); int n = W.Size;
                foreach (var b in W.Buildings)
                {
                    if (!b.Built || b.Kind == Kind.Wall || b.Kind == Kind.Palisade || b.Kind == Kind.Stair || b.Kind == Kind.Drawbridge || b.Def.Work && b.Burn == 0 || b.Def.Tilled || !visuals.TryGetValue(b.Id, out var v) || !v.Seen) continue; float reach = b.Size * .5f + (b.Burn > 0 || b.Kind == Kind.Brazier ? 3.4f : b.Kind == Kind.Fortress ? 4.5f : b.Kind == Kind.Hall ? 4 : b.Kind == Kind.Tower ? 3.2f : 2.2f), power = b.Kind == Kind.Hut || b.Kind == Kind.Depot ? 170 : 225; int r = (int)reach + 1; float bx = b.TX + b.Size * .5f, by = b.TY + b.Size * .5f;
                    for (int y = Math.Max(0, (int)by - r); y <= Math.Min(n - 1, (int)by + r); y++) for (int x = Math.Max(0, (int)bx - r); x <= Math.Min(n - 1, (int)bx + r); x++) { float d = 1 - new Vector2(x + .5f - bx, y + .5f - by).Length() / reach; if (d > 0) lamp[y * n + x] = (byte)Math.Min(255, lamp[y * n + x] + power * d * d * (3 - 2 * d)); }
                }
            }
            for (int i = 0; i < s.Length; i++) { float want = s[i] == 2 ? 1 : s[i] == 1 ? .62f : 0; fogNow[i] += (want - fogNow[i]) * k; fogPx[i * 4] = (byte)(fogNow[i] * 255); int o = i * 4 + 1; fogPx[o + 1] = (byte)(lamp[i] * fogNow[i]); int w1 = Vision.Explored(i % W.Size, i / W.Size) ? worn[i] : 0; if (fogPx[o] != w1) fogPx[o] = (byte)(fogPx[o] < w1 ? Math.Min(w1, fogPx[o] + 3) : Math.Max(w1, fogPx[o] - 1)); }
            fogImg.SetData(W.Size, W.Size, false, Image.Format.Rgba8, fogPx); fog.Update(fogImg);
        }
    }
}
