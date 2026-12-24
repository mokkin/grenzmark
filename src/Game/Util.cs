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
        public static Color Team(int owner) => owner < 0 ? new Color(.72f, .7f, .66f) : C(Models.PlayerColors[owner % 8]);
        public static float Clamp01(float v) => Mathf.Clamp(v, 0f, 1f);

        public static ArrayMesh ToMesh(MeshData d, Material mat)
        {
            int n = d.Pos.Count;
            var v = new Vector3[n]; var nn = new Vector3[n]; var c = new Color[n];
            for (int i = 0; i < n; i++) { v[i] = V(d.Pos[i]); nn[i] = V(d.Nor[i]); c[i] = C(d.Col[i]); }
            var a = new GArray(); a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex] = v; a[(int)Mesh.ArrayType.Normal] = nn; a[(int)Mesh.ArrayType.Color] = c;
            var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
            if (mat != null) m.SurfaceSetMaterial(0, mat);
            return m;
        }

        static Shader lit;
        public static ShaderMaterial Lit(Color? tint = null)
        {
            lit ??= GD.Load<Shader>("res://shaders/lit.gdshader");
            var m = new ShaderMaterial { Shader = lit };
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

    /// <summary>Erzeugt jedes Modell nur einmal je Farbe und Volk.</summary>
    static class ModelCache
    {
        public sealed class Baked { public ArrayMesh[] Meshes; public Model Source; }
        static readonly Dictionary<int, Baked> cache = new Dictionary<int, Baked>();
        public static Baked Get(Kind k, int owner, Faction f, int variant)
        {
            bool varied = k >= Kind.Tree && k != Kind.Marker || k == Kind.Wall;
            int var = varied ? variant % 9 : 0;
            int key = (int)k | (owner + 1) << 8 | (int)f << 12 | var << 16;
            if (cache.TryGetValue(key, out var b)) return b;
            var m = Models.Build(k, owner, f, var);
            b = new Baked { Source = m, Meshes = new ArrayMesh[m.Parts.Count] };
            for (int i = 0; i < b.Meshes.Length; i++) b.Meshes[i] = Util.ToMesh(m.Parts[i].Mesh, null);
            return cache[key] = b;
        }
        public static float Height(Entity e) => Get(e.Kind, e.Owner, Faction.Talweber, 0).Source.Height;
        public static MeshInstance3D[] Spawn(Baked b, Node3D root, Material mat)
        {
            var t = new MeshInstance3D[b.Meshes.Length];
            for (int i = 0; i < t.Length; i++)
            {
                t[i] = new MeshInstance3D { Mesh = b.Meshes[i], MaterialOverride = mat, Position = Util.V(b.Source.Parts[i].Pivot) };
                root.AddChild(t[i]);
            }
            return t;
        }
        public static void Clear() => cache.Clear();
    }

    /// <summary>Symbolbilder der Befehlsleiste: jedes Modell wird einmal in eine eigene kleine Ansicht gezeichnet.</summary>
    static class Icons
    {
        static readonly Dictionary<int, SubViewport> cache = new Dictionary<int, SubViewport>();
        public static Node Host;
        public static Texture2D Get(Kind k, int owner, Faction f)
        {
            int key = (int)k | (owner + 1) << 8 | (int)f << 12;
            if (cache.TryGetValue(key, out var vp)) return vp.GetTexture();
            vp = new SubViewport { Size = new Vector2I(128, 128), TransparentBg = true, OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Msaa3D = Viewport.Msaa.Msaa4X };
            bool unit = (byte)k < 20;
            var baked = ModelCache.Get(k, owner, f, 0);
            var root = new Node3D { Rotation = Util.Yaw(unit ? 205 : 180) }; vp.AddChild(root);
            ModelCache.Spawn(baked, root, Util.Lit());
            Vector3 lo = Vector3.Inf, hi = -Vector3.Inf;
            foreach (var p in baked.Source.Parts) foreach (var v in p.Mesh.Pos) { var q = root.Basis * Util.V(v + p.Pivot); lo = lo.Min(q); hi = hi.Max(q); }
            float yaw = unit ? 20 : 35; var rot = Basis.FromEuler(new Vector3(-Mathf.DegToRad(28), -Mathf.DegToRad(yaw), 0));
            var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = (hi - lo).Length() * .78f, Near = .1f, Far = 60 };
            vp.AddChild(cam); cam.Transform = new Transform3D(rot, (lo + hi) / 2 + rot.Z * 20); cam.Current = true;
            var env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0, 0, 0, 0), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(.75f, .78f, .85f), AmbientLightEnergy = .4f };
            vp.AddChild(new WorldEnvironment { Environment = env });
            vp.AddChild(new DirectionalLight3D { Rotation = new Vector3(-.85f, -1.2f, 0), LightEnergy = .8f });
            Host.AddChild(vp); cache[key] = vp;
            return vp.GetTexture();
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
        public static float Volume { get => Get("vol", .6f); set => Set("vol", value); }
        public static float UiScale { get => Get("ui", 1f); set => Set("ui", value); }
        public static float Scroll { get => Get("scroll", 1f); set => Set("scroll", value); }
        public static bool Edge { get => Get("edge", true); set => Set("edge", value); }
        public static bool Shadows { get => Get("shadow", true); set => Set("shadow", value); }
        public static void Apply()
        {
            AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb(Mathf.Max(.0001f, Volume)));
            if (App.I?.Sun != null) App.I.Sun.ShadowEnabled = Shadows;
        }
    }
}
