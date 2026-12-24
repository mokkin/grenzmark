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

        /// <summary>Wandelt ein Modellnetz um: spiegelt Z, leitet fehlende Texturlagen aus der Fläche ab und berechnet Tangenten.</summary>
        public static ArrayMesh ToMesh(MeshData d, Material mat = null)
        {
            int n = d.Pos.Count; if (n == 0) return new ArrayMesh();
            var v = new Vector3[n]; var nn = new Vector3[n]; var c = new Color[n]; var uv = new Vector2[n]; var tan = new float[n * 4];
            for (int i = 0; i < n; i++) { v[i] = V(d.Pos[i]); nn[i] = V(d.Nor[i]); var q = d.Col[i]; c[i] = new Color(q.R, q.G, q.B, (int)q.M * 8 / 255f); uv[i] = new Vector2(d.Uv[i].u, d.Uv[i].v); }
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
            var r = new ArrayMesh(); r.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
            if (mat != null) r.SurfaceSetMaterial(0, mat);
            return r;
        }

        static Texture2DArray detail;
        /// <summary>Alle Oberflächentexturen als Ebenen eines Bildstapels; einmal beim Start berechnet.</summary>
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
            m.SetShaderParameter("detail", Detail);
            return m;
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

    /// <summary>Erzeugt jedes Modell nur einmal je Farbe und Volk.</summary>
    static class ModelCache
    {
        public sealed class Baked { public ArrayMesh[] Meshes; public Model Source; }
        static readonly Dictionary<int, Baked> cache = new Dictionary<int, Baked>();
        public static Baked Get(Kind k, int owner, Faction f, int variant)
        {
            int var = k >= Kind.Tree && k != Kind.Marker ? variant % 9 : (byte)k < 20 || k == Kind.Wall || k == Kind.Hut || k == Kind.Field ? variant % 3 : 0;
            int key = (int)k | (owner + 1) << 8 | (int)f << 12 | var << 16;
            if (cache.TryGetValue(key, out var b)) return b;
            var m = Models.Build(k, owner, f, var);
            b = new Baked { Source = m, Meshes = new ArrayMesh[m.Parts.Count] };
            for (int i = 0; i < b.Meshes.Length; i++) b.Meshes[i] = Util.ToMesh(m.Parts[i].Mesh);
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
            vp = new SubViewport { Size = new Vector2I(160, 160), TransparentBg = true, OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Msaa3D = Viewport.Msaa.Msaa4X };
            bool unit = (byte)k < 20 || k >= Kind.Sheep;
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
        /// <summary>0 = niedrig (ohne Gras), 1 = mittel, 2 = hoch.</summary>
        public static int Detail { get => Get("detail", 2); set => Set("detail", value); }
        public static bool Daytime { get => Get("day", true); set => Set("day", value); }
        public static bool Shadows { get => Get("shadow", true); set => Set("shadow", value); }
        public static void Apply()
        {
            AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb(Mathf.Max(.0001f, Volume)));
            if (App.I?.Sun != null) { App.I.Sun.ShadowEnabled = Shadows; App.I.Env.GlowEnabled = Detail > 1; }
        }
    }
}
