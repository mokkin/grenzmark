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

        /// <summary>
        /// Gibt Speicher zurück, den das Vorbereiten der Modelle und Oberflächen hinterlassen hat. Das hält kurz auf, gehört also dorthin, wo ohnehin geladen wird.
        /// </summary>
        public static void Tidy()
        {
            System.GC.Collect(2, System.GCCollectionMode.Aggressive, true, true); if (System.OperatingSystem.IsLinux()) try { malloc_trim(0); } catch (System.Exception) { }     // nicht jede C-Bibliothek kennt es
        }
        [System.Runtime.InteropServices.DllImport("libc")] static extern int malloc_trim(nuint pad);
        /// <summary>Wandelt ein Modellnetz sofort um; was groß ist, rechnet <see cref="Weld"/> besser im Hintergrund vor.</summary>
        public static ArrayMesh ToMesh(MeshData d, Material mat = null, bool skinned = false) => new Weld(d, skinned).Mesh(mat);

        static readonly Dictionary<string, Shader> programs = new Dictionary<string, Shader>();
        /// <summary>Zeichenprogramm aus dem Ordner „shaders“, jedes nur einmal geladen. through: ohne Tiefenprüfung, es scheint also durch alles hindurch.</summary>
        public static Shader Shade(string name, bool through = false)
        {
            string key = through ? name + "!" : name; if (programs.TryGetValue(key, out var s)) return s; s = GD.Load<Shader>("res://shaders/" + name + ".gdshader");
            if (through) s = new Shader { Code = s.Code.Replace("render_mode unshaded,", "render_mode unshaded, depth_test_disabled,") }; return programs[key] = s;
        }
        public static void Forget() => programs.Clear();
        public static ShaderMaterial Shaded(string name)
        {
            var m = new ShaderMaterial { Shader = Shade(name) }; Fabrics.Give(m); return m;
        }
        /// <summary>Bewuchs eines Feldes: wie weit er sich im Wind neigt.</summary>
        public static ShaderMaterial Grown(Kind k) { var m = Shaded("foliage"); m.SetShaderParameter("sway", k == Kind.Wheat ? 24f : k == Kind.Field ? 7f : k == Kind.Hopyard ? 1.8f : 1f); return m; }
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
            public ArrayMesh[] Meshes; public ArrayMesh Far; public Model Source; public Kind Kind; public int Owner, Variant; public Color Team;
            /// <summary>Figur in ruhiger Haltung als festes, eingefärbtes Netz (Symbole).</summary>
            public MeshData Posed
            {
                get
                {
                    // Schiffe unter vollen Segeln, alles andere in Ruhe
                    bool ship = Defs.Get(Kind).IsShip; var a = new Act { Kind = Kind, Seed = 1, Time = 3.1f, Dt = .05f, Moving = ship, Speed = ship ? 1 : 0, Moved = ship ? .05f : 0, Wind = ship ? -84 : 0 }; for (int i = 0; i < (ship ? 160 : 40); i++) { a.Time += .05f; a.Step(Source.Rig); }
                    var posed = Rig.Pose(Models.Build(Kind, Models.Dyeable, Faction.Boehmen, Variant).Parts[0].Mesh, a.Skin); var by = Models.TeamColor(Owner); for (int i = 0; i < posed.Col.Count; i++) posed.Col[i] = posed.Col[i].Dyed(by); return posed;
                }
            }
        }
        static readonly Dictionary<int, Baked> cache = new Dictionary<int, Baked>();
        static readonly System.Collections.Concurrent.ConcurrentDictionary<int, (Model model, Weld near, Weld far)> ready = new System.Collections.Concurrent.ConcurrentDictionary<int, (Model, Weld, Weld)>(); static System.Threading.Tasks.Task ahead;
        static bool Moves(Kind k) => k.Mobile() || k.Beast();
        /// <summary>Baut alle Figuren im Hintergrund vor, damit im Spiel nichts stockt, wenn eine Truppe zum ersten Mal erscheint.</summary>
        public static void Prepare() => ahead ??= Fabrics.Later(() =>
        {
            System.Threading.Thread.CurrentThread.Priority = System.Threading.ThreadPriority.BelowNormal;
            for (int v = 0; v < 9; v++) for (int k = (int)Kind.Settler; k <= (int)Kind.Boar; k++) if (Moves((Kind)k) && System.Enum.IsDefined(typeof(Kind), (byte)k) && v < Models.Looks((Kind)k)) ready.TryAdd(k | v << 16, Shape((Kind)k, v));
            for (int v = 0; v <= Models.Warlord; v++) ready.TryAdd((int)Kind.Lord | v << 16, Shape(Kind.Lord, v));
            System.Threading.Thread.CurrentThread.Priority = System.Threading.ThreadPriority.Normal;
        });
        /// <summary>Figur in feiner und grober Fassung. Die Bauteile selbst werden danach nicht mehr gebraucht und geben ihren Speicher frei.</summary>
        static (Model, Weld, Weld) Shape(Kind k, int v)
        {
            var m = Models.Build(k, Models.Dyeable, Faction.Boehmen, v); var near = new Weld(m.Parts[0].Mesh, true); m.Parts[0].Mesh = null;
            MeshData.Coarse = true; var far = new Weld(Models.Build(k, Models.Dyeable, Faction.Boehmen, v).Parts[0].Mesh, true); MeshData.Coarse = false; return (m, near, far);
        }
        static (Model, Weld[]) Draft(Kind k, int owner, Faction f, int v) => Cut(Models.Build(k, owner, f, v));
        static (Model, Weld[]) Cut(Model m) { var w = new Weld[m.Parts.Count]; for (int i = 0; i < w.Length; i++) { foreach (var (at, wide, high) in m.Parts[i].Mesh.Fires) m.Flames.Add((at + m.Parts[i].Pivot, wide, high)); w[i] = new Weld(m.Parts[i].Mesh); m.Parts[i].Mesh = null; } return (m, w); }
        static readonly Dictionary<int, System.Threading.Tasks.Task<(Model, Weld[])>> drafts = new Dictionary<int, System.Threading.Tasks.Task<(Model, Weld[])>>();
        static int Key(Kind k, int owner, Faction f, int v) => (int)k | (owner + 1) << 8 | (int)f << 12 | v << 16;
        public static bool Has(Kind k, int owner, Faction f, int v = 0) => cache.ContainsKey(Key(k, owner, f, v));
        /// <summary>Entwirft ein Gebäude im Hintergrund; true, sobald Get ohne langes Warten geht.</summary>
        public static bool Ahead(Kind k, int owner, Faction f, int v = 0)
        {
            int key = Key(k, owner, f, v); if (cache.ContainsKey(key)) return true; if (!drafts.TryGetValue(key, out var t)) drafts[key] = t = System.Threading.Tasks.Task.Run(() => Draft(k, owner, f, v)); return t.IsCompleted;
        }
        static readonly Dictionary<(Kind, Faction, long), Baked> joints = new Dictionary<(Kind, Faction, long), Baked>();
        /// <summary>Übergang von einem Wachturm oder einer Feste zu den Mauern ringsum, siehe <see cref="Models.Ties"/>.</summary>
        public static Baked Joint(Kind k, Faction f, long ties) { if (joints.TryGetValue((k, f, ties), out var b)) return b; var (m, cut) = Cut(Models.Joint(k, ties, f)); return joints[(k, f, ties)] = new Baked { Source = m, Kind = k, Owner = -1, Meshes = System.Array.ConvertAll(cut, w => w.Mesh()) }; }
        /// <summary>Vergisst ein Gebäude wieder; wer es noch zeigt, behält es.</summary>
        public static void Drop(Kind k, int owner, Faction f) { int key = Key(k, owner, f, 0); cache.Remove(key); drafts.Remove(key); }
        /// <summary>Welche Spieler Angreifer sind: Ihr Anführer sieht aus wie ein Heerführer, jeder andere wie der Burgherr seines Volkes.</summary>
        public static readonly bool[] Raiding = new bool[GameSetup.MaxPlayers];
        public static Baked Get(Kind k, int owner, Faction f, int variant)
        {
            bool moves = Moves(k); int var = k == Kind.Lord ? variant == Models.Warlord || owner >= 0 && Raiding[owner] ? Models.Warlord : (int)f : k.Scenery() ? variant % 9 : moves ? variant % Models.Looks(k) : Models.Fits(k) ? variant : k == Kind.Relic ? variant % 6 : k == Kind.Tower ? variant & 1 : k == Kind.Hut || k == Kind.Mill || k.Structure() && Defs.Get(k).Tilled ? variant % 3 : 0; if (k == Kind.Relic || k == Kind.Wall || k == Kind.Palisade || k == Kind.Stair || k == Kind.Moat || k == Kind.Trap || k == Kind.Pitch || k == Kind.Brazier) { owner = -1; f = 0; } if (moves) { f = 0; if (k >= Kind.Sheep) owner = -1; }
            int key = (int)k | (owner + 1) << 8 | (int)f << 12 | var << 16; if (cache.TryGetValue(key, out var b)) return b;
            if (moves)
            {
                // Netze einmal je Art, nur die Spielerfarbe unterscheidet sich
                int shape = (int)k | var << 16 | 1 << 24; if (!cache.TryGetValue(shape, out var s)) { var (model, near, far) = ready.TryRemove((int)k | var << 16, out var r) ? r : Shape(k, var); s = cache[shape] = new Baked { Source = model, Meshes = new[] { near.Mesh() }, Far = far.Mesh() }; }
                return cache[key] = new Baked { Source = s.Source, Meshes = s.Meshes, Far = s.Far, Kind = k, Owner = owner, Variant = var, Team = Util.Dye(owner) };
            }
            var (m, cut) = drafts.Remove(key, out var draft) ? draft.Result : Draft(k, owner, f, var); return cache[key] = new Baked { Source = m, Kind = k, Owner = owner, Variant = var, Team = Util.Dye(owner), Meshes = System.Array.ConvertAll(cut, w => w.Mesh()) };
        }
        /// <summary>Gröbere Fassung eines Gewächses oder Felsens für die Ferne.</summary>
        public static ArrayMesh Rough(Kind k, int variant) { var b = Get(k, -1, Faction.Boehmen, variant); if (b.Far != null) return b.Far; MeshData.Coarse = true; var m = Models.Build(k, -1, Faction.Boehmen, variant); MeshData.Coarse = false; return b.Far = Util.ToMesh(m.Parts[0].Mesh); }
        public static float Height(Entity e, World w) => Get(e.Kind, e.Owner, e.Owner < 0 ? Faction.Boehmen : w.Players[e.Owner].Faction, 0).Source.Height;
        /// <summary>Stellt ein Modell auf; seine Flammen hängen als eigener Knoten <see cref="Blazes.Name"/> daneben.</summary>
        public static MeshInstance3D[] Spawn(Baked b, Node3D root, Material mat, bool lit = true)
        {
            if (lit && b.Source.Flames.Count > 0) { var fire = Blazes.Node(b.Source.Flames, mat); fire.Name = Blazes.Name; root.AddChild(fire); }
            if (b.Source.Rig != null) { var one = new MeshInstance3D { Mesh = Util.ToMesh(b.Posed), MaterialOverride = mat }; root.AddChild(one); return new[] { one }; }
            var t = new MeshInstance3D[b.Meshes.Length];
            for (int i = 0; i < t.Length; i++)
            {
                t[i] = new MeshInstance3D { Mesh = b.Meshes[i], MaterialOverride = mat, Position = Util.V(b.Source.Parts[i].Pivot), CastShadow = b.Source.Airy ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On };
                root.AddChild(t[i]);
            }
            return t;
        }
        public static void Clear() { cache.Clear(); drafts.Clear(); joints.Clear(); }
    }

    /// <summary>Symbolbilder der Befehlsleiste: jedes Modell wird einmal in eine eigene kleine Ansicht gezeichnet.</summary>
    static class Icons
    {
        static readonly Dictionary<int, SubViewport> cache = new Dictionary<int, SubViewport>();
        public static Node Host;
        /// <param name="variant">Spielart, wo das Symbol nicht die übliche zeigen soll, etwa <see cref="Models.Warlord"/>.</param>
        public static Texture2D Get(Kind k, int owner, Faction f, int variant = 0)
        {
            if (k == Kind.Lord && owner >= 0 && ModelCache.Raiding[owner]) variant = Models.Warlord; else if (k == Kind.Relic) variant = 3; else if (k == Kind.Moat || k == Kind.Drawbridge) variant = Models.MoatSample;
            int key = (int)k | (owner + 1) << 8 | (int)f << 12 | variant << 16; if (cache.TryGetValue(key, out var vp)) return vp.GetTexture();
            // Schiffe von der Seite, Leute und Tiere schräg von vorn, Gebäude mit der Vorderseite
            bool ship = k.Mobile() && Defs.Get(k).IsShip, unit = k.Mobile() || k.Beast(), wet = k == Kind.Harbor || k == Kind.Weir, long_ = k.Beast() || (Defs.Get(k).Tags & Tag.Mounted) != 0; var baked = ModelCache.Get(k, owner, f, variant); var root = new Node3D { Rotation = Util.Yaw(ship ? 262 : long_ ? 240 : unit ? 205 : 180) };
            if (wet) { root.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(Afloat(Models.Build(k, owner, f, variant), k)), MaterialOverride = Calm() }); return Shoot(key, root, 28, 35, .5f); }
            if (k == Kind.Pitch) { root.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(Above(Models.Build(k, owner, f, variant), -.015f)), MaterialOverride = Calm() }); return Shoot(key, root, 34, 35, .5f); }
            var skin = Calm(Defs.Get(k).Tilled ? Util.Grown(k) : null); if (Defs.Get(k).Tilled) skin.SetShaderParameter("tint", k == Kind.Wheat ? new Vector3(1.75f, 1.62f, 1.40f) : new Vector3(1.70f, 1.70f, 1.60f)); ModelCache.Spawn(baked, root, skin); return Shoot(key, root, ship ? 16 : k == Kind.Moat ? 42 : 28, unit ? 20 : 35, ship ? .62f : .45f);
        }
        /// <summary>Im Symbol stehen Fahnen still und breit, sonst sähe jedes Bild je nach Wetter anders aus.</summary>
        static ShaderMaterial Calm(ShaderMaterial m = null) { m ??= Util.Lit(); m.SetShaderParameter("calm", 1f); m.SetShaderParameter("studio", 1f); return m; }
        /// <summary>Alles in einem Netz; was tiefer als low im Boden oder Wasser steckt, endet dort.</summary>
        static MeshData Above(Model src, float low) { var m = new MeshData(); foreach (var p in src.Parts) for (int i = 0; i < p.Mesh.Pos.Count; i++) { var v = p.Mesh.Pos[i] + p.Pivot; m.Set(new V3(v.X, Mathf.Max(v.Y, low), v.Z), p.Mesh.Nor[i], p.Mesh.Col[i], p.Mesh.Uv[i], 0, 0, 0); } return m; }
        /// <summary>Bauten im Wasser: Pfähle enden an der Oberfläche, darunter liegt ein Stück See.</summary>
        static MeshData Afloat(Model src, Kind k)
        {
            const float tide = Terrain.WaterLevel; var m = Above(src, tide - .02f);
            var sea = new Rgb(.095f, .172f, .205f, Mat.Plain); if (k == Kind.Weir) m.At(0, tide - .03f, 0).Lathe(40, sea, 1, 1, (0, -.06f), (1.12f, -.06f), (1.16f, .0f), (0, .012f)); else m.At(0, tide - .06f, 1.0f).Box(3.4f, .07f, 1.7f, sea); return m;
        }
        /// <summary>Sinnbild einer Forschung in den Farben des Spielers.</summary>
        public static Texture2D Of(Tech t, int owner)
        {
            int key = 1 << 24 | (int)t | (owner + 1) << 8; if (cache.TryGetValue(key, out var vp)) return vp.GetTexture();
            var m = Models.Emblem(t, Models.TeamColor(owner)); var root = new Node3D(); root.AddChild(new MeshInstance3D { Mesh = Util.ToMesh(m), MaterialOverride = Calm() });
            return Shoot(key, root, 14, 16, .62f);
        }
        /// <summary>Zeichnet das Modell formatfüllend: Der Ausschnitt richtet sich nach dem, was die Kamera davon sieht.</summary>
        static Texture2D Shoot(int key, Node3D root, float pitch, float yaw, float ambient)
        {
            var vp = new SubViewport { Size = new Vector2I(160, 160), TransparentBg = true, OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Msaa3D = Viewport.Msaa.Msaa4X }; vp.AddChild(root);
            var rot = Basis.FromEuler(new Vector3(-Mathf.DegToRad(pitch), -Mathf.DegToRad(yaw), 0)); var see = rot.Inverse() * root.Basis; Vector3 lo = Vector3.Inf, hi = -Vector3.Inf;
            foreach (var c in root.GetChildren()) if (c is MeshInstance3D { Mesh: ArrayMesh m } part && m.GetSurfaceCount() > 0) foreach (var v in m.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array()) { var q = see * (v + part.Position); lo = lo.Min(q); hi = hi.Max(q); }
            var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = Mathf.Max(hi.X - lo.X, hi.Y - lo.Y) * 1.04f, Near = .1f, Far = 60 };
            vp.AddChild(cam); cam.Transform = new Transform3D(rot, rot * ((lo + hi) / 2) + rot.Z * 20); cam.Current = true;
            Studio(vp, ambient); Host.AddChild(vp); cache[key] = vp; return vp.GetTexture();
        }
        /// <summary>Licht für ein Symbolbild.</summary>
        internal static void Studio(SubViewport vp, float ambient)
        {
            vp.AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0, 0, 0, 0), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(.75f, .78f, .85f), AmbientLightEnergy = ambient } });
            vp.AddChild(new DirectionalLight3D { Rotation = new Vector3(-.85f, -1.2f, 0), LightEnergy = 1.05f });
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
        /// <summary>0 = niedrig (ohne Gras), 1 = mittel, 2 = hoch. Ohne eigene Wahl richtet sich die Stufe nach der Grafikkarte.</summary>
        public static int Detail { get => Get("detail", fit < 0 ? fit = Probing ? 2 : Suits(RenderingServer.GetVideoAdapterName()) : fit); set => Set("detail", value); }
        static int fit = -1;
        /// <summary>Läuft gerade die Selbstprüfung?</summary>
        public static readonly bool Probing = System.Array.Exists(OS.GetCmdlineUserArgs(), a => a.StartsWith("--probelauf="));
        /// <summary>Welche Stufe zu einer Grafikkarte passt: ganz ohne Karte „niedrig“, Grafikeinheiten im Prozessor „mittel“, sonst „hoch“.</summary>
        public static int Suits(string card)
        {
            card = card.ToLowerInvariant(); bool Is(string s) => card.Contains(s);
            if (Is("llvmpipe") || Is("softpipe") || Is("swiftshader") || Is("basic render") || Is("swrast")) return 0;
            return Is("intel") && !Is("arc") || Is("radeon") && Is("graphics") && !Is(" rx ") && !Is(" pro ") || System.Text.RegularExpressions.Regex.IsMatch(card, @"vega (3|6|7|8|10|11)\b|radeon \d{3}m\b|vangogh") ? 1 : 2;
        }
        /// <summary>Weiche Schatten in Ecken, unter Traufen und zwischen Halmen.</summary>
        public static bool Nooks => Detail > 1 && OS.GetEnvironment("OHNEAO") == "";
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
            if (App.I?.Sun == null) return; App.I.Shade(Shadows); App.I.Env.GlowEnabled = Detail > 1; App.I.Env.SsaoEnabled = Nooks; RenderingServer.GlobalShaderParameterSet("plain", Detail > 0 ? 0f : 1f);
            // Schwache Rechner sparen auch an Kantenglättung und Schattenschärfe
            App.I.GetViewport().Msaa3D = Detail > 0 ? Viewport.Msaa.Msaa4X : Viewport.Msaa.Msaa2X; RenderingServer.DirectionalShadowAtlasSetSize(Detail > 0 ? 4096 : 2048, true);
        }
    }
}
