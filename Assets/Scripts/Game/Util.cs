using System.Collections.Generic;
using Grenzmark.Art;
using Grenzmark.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Grenzmark.Game
{
    static class Util
    {
        public static Mesh ToMesh(MeshData d)
        {
            int n = d.Pos.Count;
            var v = new Vector3[n]; var nn = new Vector3[n]; var c = new Color[n]; var t = new int[n];
            for (int i = 0; i < n; i++)
            {
                v[i] = V(d.Pos[i]); nn[i] = V(d.Nor[i]); c[i] = C(d.Col[i]); t[i] = i;
            }
            var m = new Mesh { indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.vertices = v; m.normals = nn; m.colors = c; m.triangles = t;
            m.RecalculateBounds();
            return m;
        }
        public static Vector3 V(V3 v) => new Vector3(v.X, v.Y, v.Z);
        public static Color C(Rgb c) => new Color(c.R, c.G, c.B, 1);
        public static Color Team(int owner) => owner < 0 ? new Color(.72f, .7f, .66f) : C(Models.PlayerColors[owner % 4]);
        public const float F = 1f / Defs.One;

        public static Material Lit(bool fog = true)
        {
            var m = new Material(Resources.Load<Shader>("Shaders/GrenzmarkLit")) { enableInstancing = true };
            m.SetFloat("_UseFog", fog ? 1 : 0);
            return m;
        }
        public static Material Overlay(Color c)
        {
            var m = new Material(Resources.Load<Shader>("Shaders/GrenzmarkOverlay"));
            m.SetColor("_Tint", c);
            return m;
        }
        public static Mesh Ring(float inner, float outer, int seg)
        {
            var v = new Vector3[seg * 2]; var t = new int[seg * 6];
            for (int i = 0; i < seg; i++)
            {
                float a = Mathf.PI * 2 * i / seg; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v[i * 2] = d * inner; v[i * 2 + 1] = d * outer;
                int n = (i + 1) % seg;
                t[i * 6] = i * 2; t[i * 6 + 1] = n * 2; t[i * 6 + 2] = i * 2 + 1; t[i * 6 + 3] = i * 2 + 1; t[i * 6 + 4] = n * 2; t[i * 6 + 5] = n * 2 + 1;
            }
            var m = new Mesh { vertices = v, triangles = t }; m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>Erzeugt jedes Modell nur einmal je Farbe und Volk.</summary>
    static class ModelCache
    {
        public sealed class Baked { public Mesh[] Meshes; public Model Source; }
        static readonly Dictionary<int, Baked> cache = new Dictionary<int, Baked>();
        public static Baked Get(Kind k, int owner, Faction f, int variant)
        {
            bool varied = k >= Kind.Tree && k != Kind.Marker || k == Kind.Wall;
            int var = varied ? variant % 9 : 0;
            int key = (int)k | (owner + 1) << 8 | (int)f << 12 | var << 16;
            if (cache.TryGetValue(key, out var b) && b.Meshes[0] != null) return b;
            var m = Models.Build(k, owner, f, var);
            b = new Baked { Source = m, Meshes = new Mesh[m.Parts.Count] };
            for (int i = 0; i < b.Meshes.Length; i++) b.Meshes[i] = Util.ToMesh(m.Parts[i].Mesh);
            return cache[key] = b;
        }
        public static Transform[] Spawn(Baked b, Transform root, Material mat)
        {
            var t = new Transform[b.Meshes.Length];
            for (int i = 0; i < t.Length; i++)
            {
                var g = new GameObject("Teil"); g.layer = root.gameObject.layer;
                g.AddComponent<MeshFilter>().sharedMesh = b.Meshes[i];
                g.AddComponent<MeshRenderer>().sharedMaterial = mat;
                g.transform.SetParent(root, false); g.transform.localPosition = Util.V(b.Source.Parts[i].Pivot);
                t[i] = g.transform;
            }
            return t;
        }
    }

    /// <summary>Rendert Symbolbilder für die Befehlsleiste aus den Spielmodellen.</summary>
    static class Icons
    {
        static readonly Dictionary<int, Texture2D> cache = new Dictionary<int, Texture2D>();
        static readonly List<(Kind, int, Faction)> wanted = new List<(Kind, int, Faction)>();
        static Texture2D empty;
        static int Key(Kind k, int owner, Faction f) => (int)k | (owner + 1) << 8 | (int)f << 12;

        /// <summary>Liefert das Symbol oder vormerkt es; gerendert wird in Process, weil Kameras nicht innerhalb von OnGUI laufen sollen.</summary>
        public static Texture2D Get(Kind k, int owner, Faction f)
        {
            if (cache.TryGetValue(Key(k, owner, f), out var tex) && tex != null) return tex;
            if (!wanted.Contains((k, owner, f))) wanted.Add((k, owner, f));
            if (empty == null) { empty = new Texture2D(1, 1, TextureFormat.RGBA32, false); empty.SetPixel(0, 0, Color.clear); empty.Apply(); }
            return empty;
        }
        public static void Process()
        {
            foreach (var (k, o, f) in wanted) Render(k, o, f);
            wanted.Clear();
        }
        static void Render(Kind k, int owner, Faction f)
        {
            const int S = 96;
            var root = new GameObject("Symbol") { layer = 31 };
            root.transform.position = new Vector3(0, -500, 0);
            var baked = ModelCache.Get(k, owner, f, 0);
            var mat = Util.Lit(false);
            foreach (var p in ModelCache.Spawn(baked, root.transform, mat)) p.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            bool unit = (byte)k < 20;
            root.transform.rotation = Quaternion.Euler(0, unit ? 205 : 180, 0);
            var bounds = new Bounds(root.transform.position + Vector3.up * .3f, Vector3.zero);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) bounds.Encapsulate(r.bounds);
            var cam = new GameObject("Symbolkamera").AddComponent<Camera>();
            cam.enabled = false; cam.orthographic = true; cam.cullingMask = 1 << 31; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0, 0, 0, 0); cam.nearClipPlane = .1f; cam.farClipPlane = 40;
            cam.transform.rotation = Quaternion.Euler(28, unit ? 20 : 35, 0);
            cam.transform.position = bounds.center - cam.transform.forward * 15;
            cam.orthographicSize = bounds.extents.magnitude * .78f;
            var rt = RenderTexture.GetTemporary(S, S, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt; cam.Render();
            var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            tex.ReadPixels(new Rect(0, 0, S, S), 0, 0); tex.Apply();
            RenderTexture.active = old; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
            Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(root); Object.DestroyImmediate(mat);
            cache[Key(k, owner, f)] = tex;
        }
    }

    static class Options
    {
        public static string Name { get => PlayerPrefs.GetString("name", "Spieler"); set => PlayerPrefs.SetString("name", value); }
        public static string LastHost { get => PlayerPrefs.GetString("host", ""); set => PlayerPrefs.SetString("host", value); }
        public static float Volume { get => PlayerPrefs.GetFloat("vol", .6f); set => PlayerPrefs.SetFloat("vol", value); }
        public static float UiScale { get => PlayerPrefs.GetFloat("ui", 1f); set => PlayerPrefs.SetFloat("ui", value); }
        public static float Scroll { get => PlayerPrefs.GetFloat("scroll", 1f); set => PlayerPrefs.SetFloat("scroll", value); }
        public static bool Edge { get => PlayerPrefs.GetInt("edge", 1) == 1; set => PlayerPrefs.SetInt("edge", value ? 1 : 0); }
        public static bool Shadows { get => PlayerPrefs.GetInt("shadow", 1) == 1; set => PlayerPrefs.SetInt("shadow", value ? 1 : 0); }
        public static void Apply()
        {
            QualitySettings.shadows = Shadows ? ShadowQuality.All : ShadowQuality.Disable;
            QualitySettings.shadowDistance = 90; QualitySettings.shadowResolution = UnityEngine.ShadowResolution.High; QualitySettings.shadowCascades = 2;
            QualitySettings.antiAliasing = 4; QualitySettings.vSyncCount = 1; QualitySettings.pixelLightCount = 1;
            AudioListener.volume = Volume;
        }
    }
}
