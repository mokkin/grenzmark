using System;
using System.Collections.Generic;
using Godot;
using Grenzmark.Art;
using GArray = Godot.Collections.Array;

namespace Grenzmark.Game
{
    /// <summary>Flammen von Fackeln, Feuerkörben, Essen und Bränden: je Flamme eine Karte, die sich zur Kamera dreht. Gezeichnet werden sie von „flame.gdshader“.</summary>
    static class Blazes
    {
        /// <summary>Unter diesem Namen hängen die Flammen eines Modells an seinem Knoten.</summary>
        public const string Name = "Flammen";
        static ShaderMaterial plain, foggy; static GodotObject map;
        /// <summary>Flammen sehen denselben Nebel wie das Haus, an dem sie brennen.</summary>
        static ShaderMaterial Skin(Material like)
        {
            var fog = like is ShaderMaterial s ? s.GetShaderParameter("fog_map").AsGodotObject() : null; if (fog == null) return plain ??= Util.Shaded("flame");
            if (fog != map || foggy == null) { map = fog; foggy = Util.Shaded("flame"); foggy.SetShaderParameter("fog_map", (Texture2D)fog); foggy.SetShaderParameter("fog_scale", ((ShaderMaterial)like).GetShaderParameter("fog_scale")); }
            return foggy;
        }
        /// <summary>Karten aller Flammen in einem Netz. Rot trägt die Kennzahl; Grün heißt Flammenschweif, Blau brennende Fläche am Boden, deren Deckung in Alpha steht.</summary>
        static ArrayMesh Cards(IReadOnlyList<(V3 At, float W, float H)> fires, bool tail, Func<float, float, float> pool, out Aabb box)
        {
            const int Cells = 12; int n = fires.Count, grid = pool != null ? Cells + 1 : 0, all = n * 4 + grid * grid; var at = new Vector3[all]; var uv = new Vector2[all]; var size = new Vector2[all]; var tone = new Color[all]; var tri = new List<int>(n * 6 + grid * grid * 6); box = new Aabb(n > 0 ? Util.V(fires[0].At) : Vector3.Zero, Vector3.Zero);
            for (int i = 0; i < grid * grid; i++)
            {
                int e = n * 4 + i, q = i % grid, r = i / grid; float x = q / (float)Cells - .5f, z = r / (float)Cells - .5f; at[e] = Util.V(new V3(x, 0, z)); uv[e] = new Vector2(x + .5f, z + .5f); size[e] = Vector2.One; tone[e] = new Color(0, 0, 1, Util.Clamp01(pool(x, z) / .12f));
                if (q < Cells && r < Cells) foreach (int k in new[] { 0, 1, grid + 1, 0, grid + 1, grid }) tri.Add(e + k);
            }
            if (pool != null) box = box.Merge(new Aabb(new Vector3(-.5f, -.05f, -.5f), new Vector3(1, .1f, 1)));
            for (int i = 0; i < n; i++)
            {
                var (o, w, h) = fires[i]; var p = Util.V(o); box = box.Merge(tail ? new Aabb(p - Vector3.One * h, Vector3.One * 2 * h) : new Aabb(p - new Vector3(w, .1f, w), new Vector3(2 * w, h * 1.1f + .1f, 2 * w))); var c = new Color(MeshData.Hash(i + (int)(o.X * 97), (int)(o.Z * 89) + 610), tail ? 1 : 0, 0, pool != null ? 0 : 1);
                for (int k = 0; k < 4; k++) { int e = i * 4 + k; uv[e] = new Vector2(k == 1 || k == 2 ? 1 : 0, k < 2 ? 1 : 0); at[e] = p; size[e] = new Vector2(w, h); tone[e] = c; }
                foreach (int k in new[] { 0, 1, 2, 0, 2, 3 }) tri.Add(i * 4 + k);
            }
            var arr = new GArray(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = at; arr[(int)Mesh.ArrayType.TexUV] = uv; arr[(int)Mesh.ArrayType.TexUV2] = size; arr[(int)Mesh.ArrayType.Color] = tone; arr[(int)Mesh.ArrayType.Index] = tri.ToArray();
            var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
        }
        static MeshInstance3D Show(Mesh m, Aabb box, Material like) => new MeshInstance3D { Mesh = m, MaterialOverride = Skin(like), CustomAabb = box, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        public static MeshInstance3D Node(IReadOnlyList<(V3 At, float W, float H)> fires, Material like, Func<float, float, float> pool = null) => Show(Cards(fires, false, pool, out var box), box, like);
        static readonly Dictionary<int, (Mesh, Aabb)> tails = new Dictionary<int, (Mesh, Aabb)>();
        /// <summary>Flammenschweif eines Brandgeschosses: Fuß an der Spitze (z voraus), die Zungen wehen entgegen der Flugrichtung.</summary>
        public static MeshInstance3D Tail(float z, float w, float h, Material like)
        {
            int key = (int)(h * 1000); if (!tails.TryGetValue(key, out var t)) { var m = Cards(new[] { (new V3(0, 0, z), w, h), (new V3(0, 0, z - .02f), w * .7f, h * .62f) }, true, null, out var box); tails[key] = t = (m, box); }
            return Show(t.Item1, t.Item2, like);
        }
        /// <summary>Brand rund um eine Stelle: in der Mitte die größte Flamme, nach außen werden sie kleiner.</summary>
        public static MeshInstance3D Pyre(Vector3 at, float r, float size, int n, int seed, Material like)
        {
            // Die meisten sind breite Feuerwände, die ineinander übergehen; dazwischen schlagen einzelne Zungen hoch
            var l = new List<(V3, float, float)>(); for (int i = 0; i < n; i++)
            {
                float q = Mathf.Sqrt((i + .3f) / n), a = i * 2.39996f + seed, k = size * (1.12f - .45f * q) * (.8f + .4f * MeshData.Hash(seed, i + 620)); var o = new V3(Mathf.Cos(a) * r * q, .02f * MeshData.Hash(i, seed), Mathf.Sin(a) * r * q);
                l.Add(i % 3 != 1 ? (o, k * 1.45f, k * 1.05f) : (o, k * .66f, k * 1.40f));
            }
            var node = Node(l, like); node.Position = at; return node;
        }
        /// <summary>
        /// Brennendes Pech: Über die Lache läuft ein dünner Feuerschleier, darüber stehen breite Feuerwände, die ineinander übergehen, und einzelne hohe Zungen.
        /// Zum Rand hin wird das Feuer schmaler und niedriger, damit keine Flamme neben der Lache steht.
        /// </summary>
        public static MeshInstance3D Pool(int form, int seed, Material like)
        {
            float Deep(float x, float z) => Models.PitchCover(form, x, z); float R(int i, int j) => MeshData.Hash(seed * 7 + i, j + 620);
            var l = new List<(V3 At, float, float)>(); for (int i = 0; i < 40 && l.Count < 15; i++)
            {
                bool tongue = i % 5 == 3 || i % 7 == 5; float x = tongue ? R(i, 2) - .5f : (i * .7549f + seed * .37f) % 1 - .5f, z = tongue ? R(i, 3) - .5f : (i * .5698f + seed * .61f) % 1 - .5f, deep = Mathf.Min(.36f, Deep(x, z)), k = R(i, 0), q = R(i, 1); if (deep < .03f) continue;
                if (tongue) { float tall = (.20f + 1.45f * deep) * (.60f + .95f * k * k); l.Add((new V3(x, 0, z), tall * (.46f + .34f * q), tall)); continue; }
                float high = (.17f + 1.55f * deep) * (.62f + .62f * k * k); l.Add((new V3(x, 0, z), high * (1.08f + .34f * q), high));
            }
            l.Sort((a, b) => b.At.Z.CompareTo(a.At.Z));     // hinten zuerst, von der üblichen Blickrichtung aus gesehen
            var node = Node(l, like, Deep); node.Position = Vector3.Up * .034f; return node;
        }
    }
}
