using System.Collections.Generic;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;
using GArray = Godot.Collections.Array;

namespace Grenzmark.Game
{
    /// <summary>
    /// Brücke zwischen Karte und Szene. Karte: x nach rechts, y nach „Norden“.
    /// Godot blickt entlang −Z, daher liegt Kartenkoordinate y auf −Z.
    /// </summary>
    static class Util
    {
        public const float F = 1f / Defs.One;
        public static Vector3 V(V3 v) => new Vector3(v.X, v.Y, -v.Z);
        public static Vector3 At(float x, float h, float y) => new Vector3(x, h, -y);
        public static Color C(Rgb c) => new Color(c.R, c.G, c.B);
        /// <summary>Spielerfarbe für Schrift: dunkle werden so weit aufgehellt, dass sie auf dem Holz der Tafeln zu lesen sind.</summary>
        public static Color Ink(int owner) { var c = Team(owner); float l = c.Luminance; return l < .66f ? c.Lerp(Colors.White, (.66f - l) / (1 - l)) : c; }
        public static Color Team(int owner) => C(Models.SignalColor(owner)); public static Color Dye(int owner) => C(Models.TeamColor(owner));
        public static float Clamp01(float v) => Mathf.Clamp(v, 0f, 1f);

        /// <summary>Wandelt ein Modellnetz um: spiegelt Z, leitet fehlende Texturlagen aus der Fläche ab und berechnet Tangenten.</summary>
        public static ArrayMesh ToMesh(MeshData d, Material mat = null, bool skinned = false)
        {
            int n = d.Pos.Count; if (n == 0) return new ArrayMesh();
            var v = new Vector3[n]; var nn = new Vector3[n]; var c = new Color[n]; var uv = new Vector2[n]; var tan = new float[n * 4];
            for (int i = 0; i < n; i++) { v[i] = V(d.Pos[i]); nn[i] = V(d.Nor[i]); var q = d.Col[i]; c[i] = new Color(q.R, q.G, q.B, ((int)q.M * 4 + (q.Team ? 1 : 0)) / 255f); uv[i] = new Vector2(d.Uv[i].u, d.Uv[i].v); }
            for (int i = 0; i < n; i += 3)
            {
                Vector3 e1 = v[i + 1] - v[i], e2 = v[i + 2] - v[i], t, up;
                if (float.IsNaN(uv[i].X))
                {
                    var f = e2.Cross(e1).Normalized(); t = Mathf.Abs(f.Y) > .97f ? Vector3.Right : Vector3.Up.Cross(f).Normalized(); up = f.Cross(t);
                    for (int k = 0; k < 3; k++) uv[i + k] = new Vector2(v[i + k].Dot(t), -v[i + k].Dot(up));
                }
                else
                {
                    Vector2 a = uv[i + 1] - uv[i], b = uv[i + 2] - uv[i]; float det = a.X * b.Y - b.X * a.Y;
                    if (Mathf.Abs(det) < 1e-9f) { t = e1.Normalized(); up = nn[i].Cross(t); } else { t = (e1 * b.Y - e2 * a.Y) / det; up = -(e2 * a.X - e1 * b.X) / det; }
                }
                for (int k = 0; k < 3; k++)
                {
                    var m = nn[i + k]; var q = (t - m * m.Dot(t)); q = q.LengthSquared() < 1e-9f ? (Mathf.Abs(m.Y) < .9f ? Vector3.Up.Cross(m) : Vector3.Right).Normalized() : q.Normalized(); int o = (i + k) * 4;
                    tan[o] = q.X; tan[o + 1] = q.Y; tan[o + 2] = q.Z; tan[o + 3] = m.Cross(q).Dot(up) < 0 ? -1 : 1;
                }
            }
            var arr = new GArray(); arr.Resize((int)Mesh.ArrayType.Max);
            arr[(int)Mesh.ArrayType.Vertex] = v; arr[(int)Mesh.ArrayType.Normal] = nn; arr[(int)Mesh.ArrayType.Color] = c; arr[(int)Mesh.ArrayType.TexUV] = uv; arr[(int)Mesh.ArrayType.Tangent] = tan;
            if (skinned) { var sk = new Vector2[n]; for (int i = 0; i < n; i++) { var (a, b, w) = d.Skin[i]; sk[i] = new Vector2(a + 64 * b, w); } arr[(int)Mesh.ArrayType.TexUV2] = sk; }
            var kind = (Mesh.ArrayFormat)0; if (d.Uv.Exists(q => q.f > 0)) { var fold = new float[n * 2]; for (int i = 0; i < n; i++) { fold[i * 2] = d.Uv[i].f; fold[i * 2 + 1] = d.Uv[i].g; } arr[(int)Mesh.ArrayType.Custom0] = fold; kind = (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift); }
            var r = new ArrayMesh(); r.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, kind);
            if (mat != null) r.SurfaceSetMaterial(0, mat);
            return r;
        }

        static Texture2DArray detail;
        /// <summary>Rauschen, Wasser und Laub als Ebenen eines Bildstapels; einmal beim Start berechnet.</summary>
        public static Texture2DArray Detail
        {
            get
            {
                if (detail != null) return detail;
                var imgs = new Godot.Collections.Array<Image>();
                foreach (var px in Textures.All()) { var im = Image.CreateFromData(Textures.Size, Textures.Size, false, Image.Format.Rgba8, px); im.GenerateMipmaps(); imgs.Add(im); }
                detail = new Texture2DArray(); detail.CreateFromImages(imgs);
                return detail;
            }
        }
        public static ShaderMaterial Shaded(string name)
        {
            var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/" + name + ".gdshader") };
            m.SetShaderParameter("detail", Detail); Fabrics.Give(m);
            return m;
        }
        /// <summary>Bewuchs: wie weit er sich im Wind neigt und in welcher Höhe er ganz im Licht steht.</summary>
        public static ShaderMaterial Grown(Kind k)
        {
            var (sway, crown) = k == Kind.Wheat ? (24f, .32f) : k == Kind.Field ? (7f, .3f) : k == Kind.Hopyard ? (1.8f, 1.1f) : (1f, 1.1f);
            var m = Shaded("foliage"); m.SetShaderParameter("sway", sway); m.SetShaderParameter("crown", crown); return m;
        }
        public static ShaderMaterial Lit(Color? tint = null)
        {
            var m = Shaded("lit");
            if (tint is Color t) m.SetShaderParameter("tint", new Vector3(t.R, t.G, t.B));
            return m;
        }
        public static StandardMaterial3D Overlay(Color c) => new StandardMaterial3D
        {
            AlbedoColor = c, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableReceiveShadows = true
        };
        public static ArrayMesh Ring(float inner, float outer, int seg)
        {
            var v = new List<Vector3>();
            Vector3 P(int i, float r) { float a = Mathf.Tau * i / seg; return new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); }
            for (int i = 0; i < seg; i++) { v.Add(P(i, inner)); v.Add(P(i, outer)); v.Add(P(i + 1, outer)); v.Add(P(i, inner)); v.Add(P(i + 1, outer)); v.Add(P(i + 1, inner)); }
            var arr = new GArray(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray();
            var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
            return m;
        }
        /// <summary>Drehung um die Hochachse aus einer Kartenrichtung (0 = +y, 90° = +x), in Grad.</summary>
        public static Vector3 Yaw(float deg) => new Vector3(0, -Mathf.DegToRad(deg), 0);
    }

    /// <summary>Erzeugt jedes Modell nur einmal je Farbe und Volk. Figuren haben ein Skelett: Meshes für die Nähe, Far für die Ferne, Still als Standbild.</summary>
    static class ModelCache
    {
        public sealed class Baked
        {
            public ArrayMesh[] Meshes; public ArrayMesh Far; public Model Source; public Kind Kind; public int Owner, Variant; public Color Team; MeshData posed;
            /// <summary>Figur in ruhiger Haltung als festes, eingefärbtes Netz (Symbole).</summary>
            public MeshData Posed
            {
                get
                {
                    // Schiffe unter vollen Segeln, alles andere in Ruhe
                    if (posed != null) return posed; bool ship = Defs.Get(Kind).IsShip; var a = new Act { Kind = Kind, Seed = 1, Time = 3.1f, Dt = .05f, Moving = ship, Speed = ship ? 1 : 0, Moved = ship ? .05f : 0, Wind = ship ? -84 : 0 }; for (int i = 0; i < (ship ? 160 : 40); i++) { a.Time += .05f; a.Step(Source.Rig); }
                    posed = Rig.Pose(Models.Build(Kind, Models.Dyeable, Faction.Boehmen, Variant).Parts[0].Mesh, a.Skin); var by = Models.TeamColor(Owner); for (int i = 0; i < posed.Col.Count; i++) posed.Col[i] = posed.Col[i].Dyed(by); return posed;
                }
            }
        }
        static readonly Dictionary<int, Baked> cache = new Dictionary<int, Baked>();
        static readonly System.Collections.Concurrent.ConcurrentDictionary<int, (Model near, MeshData far)> ready = new System.Collections.Concurrent.ConcurrentDictionary<int, (Model, MeshData)>(); static System.Threading.Tasks.Task ahead;
        static bool Moves(Kind k) => k.Mobile() || k.Beast();
        /// <summary>Baut alle Figuren im Hintergrund vor, damit im Spiel nichts stockt, wenn eine Truppe zum ersten Mal erscheint.</summary>
        public static void Prepare() => ahead ??= System.Threading.Tasks.Task.Run(() =>
        {
            System.Threading.Thread.CurrentThread.Priority = System.Threading.ThreadPriority.BelowNormal;
            for (int v = 0; v < 9; v++) for (int k = (int)Kind.Settler; k <= (int)Kind.Boar; k++) if (Moves((Kind)k) && System.Enum.IsDefined(typeof(Kind), (byte)k) && v < Models.Looks((Kind)k)) ready.TryAdd(k | v << 16, Shape((Kind)k, v));
            for (int v = 0; v <= Models.Warlord; v++) ready.TryAdd((int)Kind.Lord | v << 16, Shape(Kind.Lord, v));
            System.Threading.Thread.CurrentThread.Priority = System.Threading.ThreadPriority.Normal;
        });
        static (Model, MeshData) Shape(Kind k, int v) { var near = Models.Build(k, Models.Dyeable, Faction.Boehmen, v); MeshData.Coarse = true; var far = Models.Build(k, Models.Dyeable, Faction.Boehmen, v).Parts[0].Mesh; MeshData.Coarse = false; return (near, far); }
        static readonly Dictionary<int, System.Threading.Tasks.Task<Model>> drafts = new Dictionary<int, System.Threading.Tasks.Task<Model>>();
        static int Key(Kind k, int owner, Faction f, int v) => (int)k | (owner + 1) << 8 | (int)f << 12 | v << 16;
        public static bool Has(Kind k, int owner, Faction f, int v = 0) => cache.ContainsKey(Key(k, owner, f, v));
        /// <summary>Entwirft ein Gebäude im Hintergrund; true, sobald Get ohne langes Warten geht.</summary>
        public static bool Ahead(Kind k, int owner, Faction f, int v = 0)
        {
            int key = Key(k, owner, f, v); if (cache.ContainsKey(key)) return true; if (!drafts.TryGetValue(key, out var t)) drafts[key] = t = System.Threading.Tasks.Task.Run(() => Models.Build(k, owner, f, v)); return t.IsCompleted;
        }
        /// <summary>Vergisst ein Gebäude wieder; wer es noch zeigt, behält es.</summary>
        public static void Drop(Kind k, int owner, Faction f) { int key = Key(k, owner, f, 0); cache.Remove(key); drafts.Remove(key); }
        /// <summary>Welche Spieler Angreifer sind: Ihr Anführer sieht aus wie ein Heerführer, jeder andere wie der Burgherr seines Volkes.</summary>
        public static readonly bool[] Raiding = new bool[GameSetup.MaxPlayers];
        public static Baked Get(Kind k, int owner, Faction f, int variant)
        {
            bool moves = Moves(k); int var = k == Kind.Lord ? variant == Models.Warlord || owner >= 0 && Raiding[owner] ? Models.Warlord : (int)f : k.Scenery() ? variant % 9 : moves ? variant % Models.Looks(k) : Models.Fits(k) ? variant : k == Kind.Relic ? variant % 6 : k == Kind.Hut || k == Kind.Mill || k.Structure() && Defs.Get(k).Tilled ? variant % 3 : 0; if (k == Kind.Relic || k == Kind.Wall || k == Kind.Palisade || k == Kind.Stair || k == Kind.Moat || k == Kind.Trap || k == Kind.Pitch || k == Kind.Brazier) { owner = -1; f = 0; } if (moves) { f = 0; if (k >= Kind.Sheep) owner = -1; }
            int key = (int)k | (owner + 1) << 8 | (int)f << 12 | var << 16; if (cache.TryGetValue(key, out var b)) return b;
            if (moves)
            {
                // Netze einmal je Art, nur die Spielerfarbe unterscheidet sich
                int shape = (int)k | var << 16 | 1 << 24; if (!cache.TryGetValue(shape, out var s)) { var (near, far) = ready.TryRemove((int)k | var << 16, out var r) ? r : Shape(k, var); s = cache[shape] = new Baked { Source = near, Meshes = new[] { Util.ToMesh(near.Parts[0].Mesh, null, true) }, Far = Util.ToMesh(far, null, true) }; near.Parts[0].Mesh = null; }
                return cache[key] = new Baked { Source = s.Source, Meshes = s.Meshes, Far = s.Far, Kind = k, Owner = owner, Variant = var, Team = Util.Dye(owner) };
            }
            var m = drafts.Remove(key, out var draft) ? draft.Result : Models.Build(k, owner, f, var); b = new Baked { Source = m, Kind = k, Owner = owner, Variant = var, Team = Util.Dye(owner), Meshes = new ArrayMesh[m.Parts.Count] }; for (int i = 0; i < b.Meshes.Length; i++) b.Meshes[i] = Util.ToMesh(m.Parts[i].Mesh);
            return cache[key] = b;
        }
        public static float Height(Entity e, World w) => Get(e.Kind, e.Owner, e.Owner < 0 ? Faction.Boehmen : w.Players[e.Owner].Faction, 0).Source.Height;
        public static MeshInstance3D[] Spawn(Baked b, Node3D root, Material mat)
        {
            if (b.Source.Rig != null) { var one = new MeshInstance3D { Mesh = Util.ToMesh(b.Posed), MaterialOverride = mat }; root.AddChild(one); return new[] { one }; }
            var t = new MeshInstance3D[b.Meshes.Length];
            for (int i = 0; i < t.Length; i++)
            {
                t[i] = new MeshInstance3D { Mesh = b.Meshes[i], MaterialOverride = mat, Position = Util.V(b.Source.Parts[i].Pivot), CastShadow = b.Source.Airy ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On };
                root.AddChild(t[i]);
            }
            return t;
        }
        public static void Clear() { cache.Clear(); drafts.Clear(); }
    }

    /// <summary>Symbolbilder der Befehlsleiste: jedes Modell wird einmal in eine eigene kleine Ansicht gezeichnet.</summary>
    static class Icons
    {
        static readonly Dictionary<int, SubViewport> cache = new Dictionary<int, SubViewport>();
        public static Node Host;
        /// <param name="variant">Spielart, wo das Symbol nicht die übliche zeigen soll, etwa <see cref="Models.Warlord"/>.</param>
        public static Texture2D Get(Kind k, int owner, Faction f, int variant = 0)
        {
            if (k == Kind.Lord && owner >= 0 && ModelCache.Raiding[owner]) variant = Models.Warlord; else if (k == Kind.Relic) variant = 3;
            int key = (int)k | (owner + 1) << 8 | (int)f << 12 | variant << 16; if (cache.TryGetValue(key, out var vp)) return vp.GetTexture();
            // Schiffe von der Seite, Leute und Tiere schräg von vorn, Gebäude mit der Vorderseite
            bool ship = k.Mobile() && Defs.Get(k).IsShip, unit = k.Mobile() || k.Beast(), wet = k == Kind.Harbor || k == Kind.Weir, long_ = k.Beast() || (Defs.Get(k).Tags & Tag.Mounted) != 0; var baked = ModelCache.Get(k, owner, f, variant); var root = new Node3D { Rotation = Util.Yaw(ship ? 262 : long_ ? 240 : unit ? 205 : 180) };
            if (wet) { var m = Afloat(baked.Source, k); root.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(m), MaterialOverride = Calm() }); return Shoot(key, root, new List<Part> { new Part { Mesh = m } }, 28, 35, .5f); }
            ModelCache.Spawn(baked, root, Calm()); var parts = baked.Source.Rig != null ? new List<Part> { new Part { Mesh = baked.Posed } } : baked.Source.Parts;
            return Shoot(key, root, parts, ship ? 16 : 28, unit ? 20 : 35, ship ? .62f : .45f);
        }
        /// <summary>Im Symbol stehen Fahnen still und breit, sonst sähe jedes Bild je nach Wetter anders aus.</summary>
        static ShaderMaterial Calm() { var m = Util.Lit(); m.SetShaderParameter("calm", 1f); m.SetShaderParameter("studio", 1f); return m; }
        /// <summary>Bauten im Wasser: Pfähle enden an der Oberfläche, darunter liegt ein Stück See.</summary>
        static MeshData Afloat(Model src, Kind k)
        {
            const float tide = Terrain.WaterLevel; var m = new MeshData(); foreach (var p in src.Parts) for (int i = 0; i < p.Mesh.Pos.Count; i++) { var v = p.Mesh.Pos[i] + p.Pivot; m.Set(new V3(v.X, Mathf.Max(v.Y, tide - .02f), v.Z), p.Mesh.Nor[i], p.Mesh.Col[i], p.Mesh.Uv[i], 0, 0, 0); }
            var sea = new Rgb(0x3E7E96, Mat.Plain); if (k == Kind.Weir) m.At(0, tide - .03f, 0).Lathe(40, sea, 1, 1, (0, -.06f), (1.12f, -.06f), (1.16f, .0f), (0, .012f)); else m.At(0, tide - .06f, 1.0f).Box(3.4f, .07f, 1.7f, sea); return m;
        }
        /// <summary>Sinnbild einer Forschung in den Farben des Spielers.</summary>
        public static Texture2D Of(Tech t, int owner)
        {
            int key = 1 << 24 | (int)t | (owner + 1) << 8; if (cache.TryGetValue(key, out var vp)) return vp.GetTexture();
            var m = Models.Emblem(t, Models.TeamColor(owner)); var root = new Node3D(); root.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(m), MaterialOverride = Calm() });
            return Shoot(key, root, new List<Part> { new Part { Mesh = m } }, 14, 16, .62f);
        }
        /// <summary>Zeichnet das Modell formatfüllend: Der Ausschnitt richtet sich nach dem, was die Kamera davon sieht.</summary>
        static Texture2D Shoot(int key, Node3D root, List<Part> parts, float pitch, float yaw, float ambient)
        {
            var vp = new SubViewport { Size = new Vector2I(160, 160), TransparentBg = true, OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Msaa3D = Viewport.Msaa.Msaa4X }; vp.AddChild(root);
            var rot = Basis.FromEuler(new Vector3(-Mathf.DegToRad(pitch), -Mathf.DegToRad(yaw), 0)); var see = rot.Inverse() * root.Basis; Vector3 lo = Vector3.Inf, hi = -Vector3.Inf;
            foreach (var p in parts) foreach (var v in p.Mesh.Pos) { var q = see * Util.V(v + p.Pivot); lo = lo.Min(q); hi = hi.Max(q); }
            var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = Mathf.Max(hi.X - lo.X, hi.Y - lo.Y) * 1.04f, Near = .1f, Far = 60 };
            vp.AddChild(cam); cam.Transform = new Transform3D(rot, rot * ((lo + hi) / 2) + rot.Z * 20); cam.Current = true;
            var env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0, 0, 0, 0), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(.75f, .78f, .85f), AmbientLightEnergy = ambient };
            vp.AddChild(new WorldEnvironment { Environment = env });
            vp.AddChild(new DirectionalLight3D { Rotation = new Vector3(-.85f, -1.2f, 0), LightEnergy = 1.05f });
            Host.AddChild(vp); cache[key] = vp; return vp.GetTexture();
        }
        public static void Clear() => cache.Clear();
    }

    static class Options
    {
        const string File = "user://optionen.cfg";
        static readonly ConfigFile cfg = new ConfigFile();
        static Options() { cfg.Load(File); }
        static T Get<[MustBeVariant] T>(string k, T d) => cfg.GetValue("optionen", k, Variant.From(d)).As<T>();
        static void Set<[MustBeVariant] T>(string k, T v) { if (cfg.HasSectionKey("optionen", k) && cfg.GetValue("optionen", k).Obj.Equals(Variant.From(v).Obj)) return; cfg.SetValue("optionen", k, Variant.From(v)); cfg.Save(File); }
        public static string Name { get => Get("name", "Spieler"); set => Set("name", value); }
        public static string LastHost { get => Get("host", ""); set => Set("host", value); }
        /// <summary>Adresse des eigenen Vermittlers für Partien über das Internet; leer = keiner.</summary>
        public static string Broker { get => Get("vermittler", ""); set => Set("vermittler", value); }
        /// <summary>Der UDP-Anschluss, mit dem dieser Rechner zuletzt zu Gast war. Mit demselben findet er nach einem Abbruch leichter zurück.</summary>
        public static int Door { get => Get("anschluss", 0); set => Set("anschluss", value); }
        /// <summary>Zufällige Kennung dieses Rechners. Daran erkennt eine Partie im Netz, wer nach einem Abbruch auf seinen Platz zurückkommt.</summary>
        public static ulong Id { get { if (ulong.TryParse(Get("kennung", ""), out ulong id) && id != 0) return id; id = Net.Invite.Dice(); Set("kennung", id.ToString()); return id; } }
        /// <summary>Wen der Gastgeber zuletzt zusehen ließ.</summary>
        public static Net.Eyes Eyes { get => (Net.Eyes)Mathf.Clamp(Get("zuschauer", (int)Net.Eyes.Later), 0, 2); set => Set("zuschauer", (int)value); }
        public static float Volume { get => Get("vol", .6f); set => Set("vol", value); }
        public static float Music { get => Get("music", .55f); set => Set("music", value); }
        public static float UiScale { get => Get("ui", 1f); set => Set("ui", value); }
        public static float Scroll { get => Get("scroll", 1f); set => Set("scroll", value); }
        public static bool Edge { get => Get("edge", true); set => Set("edge", value); }
        /// <summary>0 = niedrig (ohne Gras), 1 = mittel, 2 = hoch.</summary>
        public static int Detail { get => Get("detail", 2); set => Set("detail", value); }
        /// <summary>Zuletzt gewählte Stärke für alle Computergegner.</summary>
        public static int AiLevel { get => Mathf.Clamp(Get("ailevel", Skill.Normal), 0, Skill.Count - 1); set => Set("ailevel", value); }
        /// <summary>Zuletzt gewähltes Volk, −1 = noch keins.</summary>
        public static int Folk { get => Get("folk", -1); set => Set("folk", value); }
        /// <summary>Einzelspiel: zuletzt gewählte Spielart, im Überfallmodus dazu Zahl der Wellen und Stärke der Angreifer.</summary>
        public static bool Raid { get => Get("ueberfall", false); set => Set("ueberfall", value); }
        public static int Waves { get => Get("wellen", 15) is 10 or 15 or 20 or GameSetup.Endless ? Get("wellen", 15) : 15; set => Set("wellen", value); }
        public static int Fury { get => Mathf.Clamp(Get("angreifer", 1), 0, GameSetup.Furies - 1); set => Set("angreifer", value); }
        /// <summary>Meiste Wellen, die auf dieser Stufe ohne Ende abgewehrt wurden.</summary>
        public static int Best(int fury) => Get("bestwert" + fury, 0);
        public static void Beat(int fury, int waves) { if (waves > Best(fury)) Set("bestwert" + fury, waves); }
        public static bool Daytime { get => Get("day", true); set => Set("day", value); }
        public static bool Shadows { get => Get("shadow", true); set => Set("shadow", value); }
        public static void Apply()
        {
            AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb(Mathf.Max(.0001f, Volume)));
            int music = AudioServer.GetBusIndex("Musik"); if (music > 0) AudioServer.SetBusVolumeDb(music, Mathf.LinearToDb(Mathf.Max(.0001f, Music)));
            if (App.I?.Sun != null) { App.I.Sun.ShadowEnabled = Shadows; App.I.Env.GlowEnabled = Detail > 1; }
        }
    }
}
