using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Grenzmark.Art;
using Grenzmark.Sim;
using GArray = Godot.Collections.Array;

namespace Grenzmark.Game
{
    /// <summary>Gelände, Wasser und Bewuchs in Stücken von 12 × 12 Feldern, damit nur Sichtbares gezeichnet wird.</summary>
    sealed partial class Landscape : Node3D
    {
        const int Chunk = 12, Fine = 4;
        readonly World w; readonly Terrain land; readonly int n; readonly List<GeometryInstance3D> plants = new List<GeometryInstance3D>();
        public readonly ShaderMaterial Ground, Water, Grass;

        public Landscape(World world, Terrain terrain, Texture2D fog)
        {
            w = world; land = terrain; n = w.Size;
            var splat = ImageTexture.CreateFromImage(Image.CreateFromData(n, n, false, Image.Format.Rgba8, land.Splat()));
            Ground = Util.Shaded("terrain"); Water = Util.Shaded("water"); Grass = Util.Shaded("grass");
            foreach (var m in new[] { Ground, Water, Grass }) { m.SetShaderParameter("fog_map", fog); m.SetShaderParameter("fog_scale", 1f / n); if (m != Water) { m.SetShaderParameter("splat", splat); m.SetShaderParameter("map_size", (float)n); } }
            Water.SetShaderParameter("salt", w.Setup.Maritime ? 1f : 0f);

            // Höhen und Neigungen einmal im feinen Raster
            int f = n * Fine + 1; var h = new float[f * f]; var nor = new Vector3[f * f];
            Parallel.For(0, f, y => { for (int x = 0; x < f; x++) { float px = x / (float)Fine, py = y / (float)Fine; h[y * f + x] = land.Height(px, py); nor[y * f + x] = Util.V(land.Normal(px, py)); } });
            for (int cy = 0; cy < n; cy += Chunk) for (int cx = 0; cx < n; cx += Chunk)
                {
                    int sx = Math.Min(Chunk, n - cx) * Fine, sy = Math.Min(Chunk, n - cy) * Fine; int row = sx + 1, count = row * (sy + 1);
                    var v = new Vector3[count]; var nn = new Vector3[count]; var tan = new float[count * 4]; var idx = new List<int>(); bool wet = false;
                    var wv = new Vector3[count]; var wn = new Vector3[count]; var wu = new Vector2[count]; var wi = new List<int>();
                    for (int y = 0; y <= sy; y++) for (int x = 0; x <= sx; x++)
                        {
                            int gx = cx * Fine + x, gy = cy * Fine + y, i = y * row + x; float hh = h[gy * f + gx], px = gx / (float)Fine, py = gy / (float)Fine;
                            v[i] = Util.At(px, hh, py); nn[i] = nor[gy * f + gx]; tan[i * 4] = 1; tan[i * 4 + 3] = 1;
                            wv[i] = Util.At(px, Terrain.WaterLevel, py); wn[i] = Vector3.Up; wu[i] = new Vector2(Terrain.WaterLevel - hh, 0);
                            if (x == sx || y == sy) continue;
                            int a = i, b = i + row, c = b + 1, d = i + 1; idx.Add(a); idx.Add(b); idx.Add(c); idx.Add(a); idx.Add(c); idx.Add(d);
                            float low = Mathf.Min(Mathf.Min(hh, h[(gy + 1) * f + gx]), Mathf.Min(h[(gy + 1) * f + gx + 1], h[gy * f + gx + 1]));
                            if (low < Terrain.WaterLevel) { wet = true; wi.Add(a); wi.Add(b); wi.Add(c); wi.Add(a); wi.Add(c); wi.Add(d); }
                        }
                    AddChild(new MeshInstance3D { Mesh = Build(v, nn, tan, null, idx), MaterialOverride = Ground });
                    if (wet) AddChild(new MeshInstance3D { Mesh = Build(wv, wn, tan, wu, wi), MaterialOverride = Water, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                }
            Skirt(); if (OpenSea()) Ocean(h, f);
        }
        /// <summary>Reicht das Meer bis an den Kartenrand?</summary>
        bool OpenSea() { if (!w.Setup.Maritime) return false; for (int i = 0; i < n; i++) if (land.Water(i, 0) || land.Water(i, n - 1) || land.Water(0, i) || land.Water(n - 1, i)) return true; return false; }
        /// <summary>Die See geht jenseits der Karte weiter; die Ecken am Rand decken sich mit denen des Wassers innen.</summary>
        void Ocean(float[] h, int f)
        {
            var far = new[] { 0f, .5f, 1.1f, 2, 3.2f, 5, 7.5f, 11, 16, 23, 33, 46, 62 }; int m = n * Fine;
            Vector2 Flat(float x, float y)
            {
                float cx = Mathf.Clamp(x, 0, n), cy = Mathf.Clamp(y, 0, n), d0 = Terrain.WaterLevel - h[Mathf.RoundToInt(cy * Fine) * f + Mathf.RoundToInt(cx * Fine)], away = Mathf.Max(Mathf.Abs(x - cx), Mathf.Abs(y - cy)); return new Vector2(Mathf.Lerp(Mathf.Max(.03f, d0), 1.6f, Mathf.SmoothStep(0, 1, Util.Clamp01(away / 4))), 0);
            }
            void Strip(List<float> along, Func<float, float, Vector2> at)
            {
                for (int from = 0; from < along.Count - 1; from += 48)
                {
                    int len = Math.Min(48, along.Count - 1 - from), row = len + 1; var v = new Vector3[row * far.Length]; var nn = new Vector3[v.Length]; var tan = new float[v.Length * 4]; var uv = new Vector2[v.Length]; var idx = new List<int>();
                    for (int j = 0; j < far.Length; j++) for (int i = 0; i <= len; i++)
                        {
                            int k = j * row + i; var p = at(along[from + i], far[j]); v[k] = Util.At(p.X, Terrain.WaterLevel, p.Y); nn[k] = Vector3.Up; tan[k * 4] = 1; tan[k * 4 + 3] = 1; uv[k] = Flat(p.X, p.Y); if (i == len || j == far.Length - 1) continue;
                            int a = k, b = k + row, c = b + 1, d = k + 1; var q = at(along[from + i], far[j + 1]); var r = at(along[from + i + 1], far[j]); if ((q - p).Cross(r - p) < 0) { idx.Add(a); idx.Add(b); idx.Add(c); idx.Add(a); idx.Add(c); idx.Add(d); } else { idx.Add(a); idx.Add(c); idx.Add(b); idx.Add(a); idx.Add(d); idx.Add(c); }
                        }
                    AddChild(new MeshInstance3D { Mesh = Build(v, nn, tan, uv, idx), MaterialOverride = Water, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
                }
            }
            var inner = new List<float>(); for (int i = 0; i <= m; i++) inner.Add(i / (float)Fine); var full = new List<float>(); for (int j = far.Length - 1; j > 0; j--) full.Add(-far[j]); full.AddRange(inner); for (int j = 1; j < far.Length; j++) full.Add(n + far[j]);
            Strip(full, (t, d) => new Vector2(t, -d)); Strip(full, (t, d) => new Vector2(t, n + d)); Strip(inner, (t, d) => new Vector2(-d, t)); Strip(inner, (t, d) => new Vector2(n + d, t));
        }
        /// <summary>Lache um eine Stelle: Am Rand läuft sie flach aus, Hügel ragen heraus.</summary>
        public ArrayMesh Puddle(float x, float y, float radius, float deep)
        {
            const int Rings = 9, Parts = 30; var v = new Vector3[1 + Rings * Parts]; var nn = new Vector3[v.Length]; var tan = new float[v.Length * 4]; var uv = new Vector2[v.Length]; var idx = new List<int>(); float mid = land.Height(x, y);
            for (int i = 0; i < v.Length; i++)
            {
                int ring = i == 0 ? 0 : 1 + (i - 1) / Parts, part = i == 0 ? 0 : (i - 1) % Parts; float a = part * Mathf.Tau / Parts, wide = radius * (1 + .13f * Mathf.Sin(a * 2 + x) + .1f * Mathf.Sin(a * 3 + y) + .05f * Mathf.Sin(a * 7 + x * 3)), r = ring / (float)Rings, dx = Mathf.Cos(a) * wide * r, dy = Mathf.Sin(a) * wide * r;
                v[i] = new Vector3(dx, 0, -dy); nn[i] = Vector3.Up; tan[i * 4] = 1; tan[i * 4 + 3] = 1; uv[i] = new Vector2(Mathf.Min(mid + deep - land.Height(x + dx, y + dy), deep * 1.6f * (1 - r)), 1);
                if (ring == 0) continue; int next = i - part + (part + 1) % Parts; if (ring == 1) { idx.Add(0); idx.Add(next); idx.Add(i); } else { idx.Add(i - Parts); idx.Add(next - Parts); idx.Add(next); idx.Add(i - Parts); idx.Add(next); idx.Add(i); }
            }
            return Build(v, nn, tan, uv, idx);
        }
        static ArrayMesh Build(Vector3[] v, Vector3[] nn, float[] tan, Vector2[] uv, List<int> idx)
        {
            var a = new GArray(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = v; a[(int)Mesh.ArrayType.Normal] = nn; a[(int)Mesh.ArrayType.Tangent] = tan;
            if (uv != null) a[(int)Mesh.ArrayType.TexUV] = uv;
            a[(int)Mesh.ArrayType.Index] = idx.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m;
        }
        /// <summary>Abbruchkante am Kartenrand.</summary>
        void Skirt()
        {
            var v = new List<Vector3>(); var nn = new List<Vector3>(); var idx = new List<int>();
            void Side(Func<float, Vector2> at, Vector3 normal, bool flip)
            {
                int m = n * 2; for (int i = 0; i <= m; i++) { var p = at(i / 2f); float h = land.Height(p.X, p.Y); v.Add(Util.At(p.X, h, p.Y)); v.Add(Util.At(p.X, -2.6f - .5f * MeshData.Hash(i, 3), p.Y)); nn.Add(normal); nn.Add(normal); if (i == 0) continue; int a = v.Count - 4; if (flip) { idx.Add(a); idx.Add(a + 1); idx.Add(a + 2); idx.Add(a + 2); idx.Add(a + 1); idx.Add(a + 3); } else { idx.Add(a); idx.Add(a + 2); idx.Add(a + 1); idx.Add(a + 2); idx.Add(a + 3); idx.Add(a + 1); } }
            }
            Side(t => new Vector2(t, 0), Vector3.Back, false); Side(t => new Vector2(t, n), Vector3.Forward, true); Side(t => new Vector2(0, t), Vector3.Left, true); Side(t => new Vector2(n, t), Vector3.Right, false);
            var tan = new float[v.Count * 4]; for (int i = 0; i < v.Count; i++) { tan[i * 4 + 1] = 1; tan[i * 4 + 3] = 1; }
            AddChild(new MeshInstance3D { Mesh = Build(v.ToArray(), nn.ToArray(), tan, null, idx), MaterialOverride = Ground });
        }

        // ------------------------------------------------------------ Bewuchs
        static ArrayMesh tuft, flower, pebble, reed, lily, fern, log, marram, drift, shell; static readonly ArrayMesh[] reef = new ArrayMesh[3];
        /// <summary>Felsen in der Brandung, für den Schaum rundherum.</summary>
        public readonly List<Vector3> Skerries = new List<Vector3>();
        static ArrayMesh Blades(int blades, float height, float spread, float width)
        {
            var v = new List<Vector3>(); var u = new List<Vector2>(); var nn = new List<Vector3>();
            for (int i = 0; i < blades; i++)
            {
                float a = i * 2.4f, r = spread * Mathf.Sqrt(MeshData.Hash(i, 71)), lean = .35f + .5f * MeshData.Hash(i, 72), h = height * (.6f + .5f * MeshData.Hash(i, 73)); var root = new Vector3(Mathf.Cos(a) * r, -.02f, Mathf.Sin(a) * r); var o = new Vector3(Mathf.Cos(a + .8f), 0, Mathf.Sin(a + .8f)); var s = new Vector3(-o.Z, 0, o.X) * width;
                Vector3 mid = root + o * (lean * h * .25f) + Vector3.Up * h * .6f, tip = root + o * (lean * h * .8f) + Vector3.Up * h;
                void P(Vector3 p, float k) { v.Add(p); u.Add(new Vector2(k, 0)); nn.Add(Vector3.Up); }
                P(root - s, 0); P(mid - s * .7f, .6f); P(root + s, 0); P(root + s, 0); P(mid - s * .7f, .6f); P(mid + s * .7f, .6f); P(mid - s * .7f, .6f); P(tip, 1); P(mid + s * .7f, .6f);
            }
            var arr = new GArray(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.TexUV] = u.ToArray(); arr[(int)Mesh.ArrayType.Normal] = nn.ToArray();
            var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
        }
        /// <summary>Verteilt Gras, Blumen, Steinchen und Schilf. density: Büschel je Feld.</summary>
        public void Plant(ShaderMaterial lit, ShaderMaterial leaf, int density)
        {
            foreach (var p in plants) p.QueueFree(); plants.Clear(); Skerries.Clear(); if (density <= 0 && !w.Setup.Maritime) return;
            tuft ??= Blades(7, .14f, .14f, .013f);
            if (flower == null)
            {
                var f = new MeshData(); var white = new Rgb(1, 1, 1); for (int i = 0; i < 3; i++) { float x = -.05f + .05f * i, z = .04f * (i % 2), h = .1f + .035f * i; f.At(0, 0, 0).Limb(new V3(x, -.02f, z), new V3(x, h, z), .005f, .004f, new Rgb(0x5E8A3C), 3); for (int j = 0; j < 5; j++) { float a = j * 1.257f; f.At(x + MathF.Cos(a) * .017f, h + .004f, z + MathF.Sin(a) * .017f).Blob(.014f, .006f, .014f, white, 0, 0, 5); } f.At(x, h + .008f, z).Blob(.009f, .008f, .009f, new Rgb(0xF2C840), 0, 0, 5); }
                flower = Util.ToMesh(f); var st = new MeshData(); st.At(0, -.012f, 0).Block(.09f, .055f, .07f, new Rgb(0xB0A998, Mat.Rock), 4, .25f); st.At(.08f, -.01f, .03f, 40).Block(.05f, .035f, .045f, new Rgb(0xA39C8C, Mat.Rock), 7, .25f); pebble = Util.ToMesh(st);
                var rd = new MeshData(); for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .13f * MathF.Sqrt(MeshData.Hash(i, 81)), h = .34f + .22f * MeshData.Hash(i, 82); V3 p = new V3(MathF.Cos(a) * r, -.1f, MathF.Sin(a) * r), q = new V3(p.X * 1.5f, h, p.Z * 1.5f); rd.At(0, 0, 0).Limb(p, q, .009f, .005f, new Rgb(0x8EA34E), 4); if (i % 3 == 0) rd.Limb(V3.Mix(p, q, .82f), V3.Mix(p, q, .98f), .016f, .014f, new Rgb(0x6E4A30), 5); }
                reed = Util.ToMesh(rd);
                var ly = new MeshData(); var pad = new Rgb(0x4F8A44, Mat.Plaster); for (int i = 0; i < 5; i++) { float a = i * 2.4f, r = .06f + .055f * i, q = .055f + .03f * MeshData.Hash(i, 91); V3 c = new V3(MathF.Cos(a) * r, .004f + .001f * i, MathF.Sin(a) * r); for (int j = 0; j < 11; j++) { float b0 = a + .35f + j * .507f, b1 = b0 + .507f; ly.At(0, 0, 0).Triangle(c, c + new V3(MathF.Cos(b0) * q, .004f, MathF.Sin(b0) * q), c + new V3(MathF.Cos(b1) * q, .004f, MathF.Sin(b1) * q), c + new V3(0, -1, 0), pad * (.9f + .2f * MeshData.Hash(i, 92))); } }
                for (int j = 0; j < 12; j++) { float a = j * .5236f, up = j % 2 * .5f + .35f; ly.At(0, 0, 0).Limb(new V3(.08f, .01f, .03f), new V3(.08f + MathF.Cos(a) * .042f, .01f + .05f * up, .03f + MathF.Sin(a) * .042f), .012f, .002f, new Rgb(j % 2 == 0 ? 0xF6D3E2 : 0xFFF2F6), 5); } ly.At(.08f, .022f, .03f).Blob(.011f, .012f, .011f, new Rgb(0xF2C43A), 0, 0, 6); lily = Util.ToMesh(ly);
                var fe = new MeshData(); for (int i = 0; i < 8; i++) { float a = i * .7854f; V3 o = new V3(MathF.Cos(a), 0, MathF.Sin(a)), side = new V3(-o.Z, 0, o.X), dir = (o + new V3(0, .7f + .3f * (i % 2), 0)).Normalized(); fe.Card(dir * .13f, dir * .14f, side * .07f, new V3(0, 1, 0), new Rgb(0x5E9044, Mat.Needle) * (.85f + .3f * MeshData.Hash(i, 95))); } fern = Util.ToMesh(fe);
                var lo = new MeshData(); var bk = new Rgb(0x6A503A, Mat.Bark); lo.Limb(new V3(-.42f, .055f, 0), new V3(.4f, .05f, .08f), .07f, .055f, bk, 10); lo.At(-.425f, .055f, 0, 0, 0).Blob(.006f, .064f, .064f, new Rgb(0xD2A872), 0, 0, 10); lo.At(0, 0, 0).Limb(new V3(.05f, .08f, .03f), new V3(.12f, .2f, -.06f), .02f, .008f, bk, 6); for (int i = 0; i < 6; i++) lo.At(-.3f + .11f * i, .105f, .01f * i).Blob(.06f, .018f, .04f, new Rgb(0x7F9E48, Mat.Grass), i, .3f, 7); for (int i = 0; i < 3; i++) lo.At(-.12f + .07f * i, .07f + .012f * i, .075f, 0, 0).Blob(.035f, .009f, .028f, new Rgb(0xD9A860), 0, 0, 8); log = Util.ToMesh(lo);
            }
            bool sea = w.Setup.Maritime; if (sea && marram == null) { marram = Blades(18, .3f, .1f, .0075f); drift = Util.ToMesh(Models.Driftwood()); shell = Util.ToMesh(Models.Shells()); for (int i = 0; i < reef.Length; i++) reef[i] = Util.ToMesh(Models.Skerry(i)); }
            if (sea && Dune == null) { Dune = (ShaderMaterial)Grass.Duplicate(); Dune.SetShaderParameter("dune", 1f); }
            var rng = new Random(7); float Rnd() => (float)rng.NextDouble();
            for (int cy = 0; cy < n; cy += Chunk) for (int cx = 0; cx < n; cx += Chunk)
                {
                    var g = new List<Transform3D>(); var fl = new[] { new List<Transform3D>(), new List<Transform3D>(), new List<Transform3D>() }; var pb = new List<Transform3D>(); var rs = new List<Transform3D>(); var li = new List<Transform3D>(); var fe = new List<Transform3D>(); var lg = new List<Transform3D>(); var ma = new List<Transform3D>(); var dr = new List<Transform3D>(); var sh = new List<Transform3D>(); var re = new[] { new List<Transform3D>(), new List<Transform3D>(), new List<Transform3D>() };
                    var origin = Util.At(cx, 0, cy);
                    for (int y = cy; y < Math.Min(n, cy + Chunk); y++) for (int x = cx; x < Math.Min(n, cx + Chunk); x++)
                        {
                            var kind = w.Ground[y * n + x];
                            Transform3D At(float s) { float px = x + Rnd(), py = y + Rnd(), h = land.Height(px, py); return new Transform3D(new Basis(Vector3.Up, Rnd() * 6.28f).Scaled(new Vector3(s, s * (.8f + .5f * Rnd()), s)), Util.At(px, h, py)); }
                            if (kind == Sim.Ground.Water)
                            {
                                bool shore = !land.Water(x - 1, y) || !land.Water(x + 1, y) || !land.Water(x, y - 1) || !land.Water(x, y + 1);
                                if (sea)
                                {
                                    // Felsen, wo ohnehin kein Schiff hinkommt
                                    if (shore && w.Occ[y * n + x] == 0 && MeshData.Hash(x / 5 + 7, y / 5) > .72f && Rnd() < .3f) { float px = x + .25f + .5f * Rnd(), py = y + .25f + .5f * Rnd(), s = .7f + .7f * Rnd(); if (land.Height(px, py) < -.2f) { re[(int)(Rnd() * 2.99f)].Add(new Transform3D(new Basis(Vector3.Up, Rnd() * 6.28f).Scaled(Vector3.One * s), Util.At(px, Terrain.WaterLevel, py))); Skerries.Add(new Vector3(px, py, .42f * s)); } }
                                    continue;
                                }
                                if (shore && MeshData.Hash(x / 2, y / 2) > .5f) for (int i = 0; i < 3; i++) { var t = At(.8f + .5f * Rnd()); if (t.Origin.Y > -.27f && t.Origin.Y < -.08f) rs.Add(t); }
                                if (MeshData.Hash(x / 3 + 40, y / 3) > .62f) for (int i = 0; i < 2; i++) { var t = At(.9f + .7f * Rnd()); if (t.Origin.Y < Terrain.WaterLevel - .05f && t.Origin.Y > -.75f) { t.Origin.Y = Terrain.WaterLevel + .004f; li.Add(t); } }
                                continue;
                            }
                            int num = kind == Sim.Ground.Dirt ? density / 3 : density;
                            for (int i = 0; i < num; i++) { var t = At(.75f + .6f * Rnd()); if (t.Origin.Y > -.06f) g.Add(t); }
                            int wood = 0; for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { if (!w.InMap(x + a, y + b)) continue; var o = w.Get(w.Occ[(y + b) * n + x + a]); if (o != null && o.Kind == Kind.Tree) wood++; }
                            if (wood > 0 && kind != Sim.Ground.Dirt) { for (int i = 0; i < 1 + wood / 3; i++) if (Rnd() < .7f) { var t = At(.7f + .7f * Rnd()); if (t.Origin.Y > -.05f) fe.Add(t); } if (wood < 7 && w.Occ[y * n + x] == 0 && Rnd() < .06f) lg.Add(At(.8f + .4f * Rnd())); }
                            // Blumen wachsen in Gruppen
                            float patch = MeshData.Hash(x / 3 + 90, y / 3); if (kind != Sim.Ground.Dirt && patch > .72f && Rnd() < .75f) { for (int i = 0; i < 2; i++) { var t = At(.6f + .4f * Rnd()); if (t.Origin.Y > -.05f && w.Occ[y * n + x] == 0) fl[(int)(patch * 97) % 3].Add(t); } }
                            bool strand = sea && kind == Sim.Ground.Dirt && w.Occ[y * n + x] == 0 && Strand(x, y);
                            if (strand)
                            {
                                if (MeshData.Hash(x / 3 + 17, y / 3 + 5) > .45f) for (int i = 0; i < 3; i++) { var t = At(.7f + .6f * Rnd()); if (t.Origin.Y > -.045f) ma.Add(t); } if (Rnd() < .045f) { var t = At(.8f + .5f * Rnd()); if (t.Origin.Y > -.1f) dr.Add(t); }
                                if (Rnd() < .5f) { var t = At(.8f + .5f * Rnd()); if (t.Origin.Y > -.15f) sh.Add(t); } if (Rnd() < .1f) pb.Add(At(.7f + .9f * Rnd())); continue;
                            }
                            if (Rnd() < (kind == Sim.Ground.Dirt ? .6f : .07f)) { var t = At(.6f + 1.1f * Rnd()); pb.Add(t); }
                        }
                    void Emit(List<Transform3D> l, ArrayMesh mesh, Material mat, float range)
                    {
                        if (l.Count == 0) return; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = l.Count }; var buf = new float[l.Count * 12];
                        for (int i = 0; i < l.Count; i++) Batch.Write(buf, i * 12, new Transform3D(l[i].Basis, l[i].Origin - origin)); mm.Buffer = buf;
                        var node = new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, Position = origin, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityRangeEnd = range, VisibilityRangeEndMargin = 4 }; AddChild(node); plants.Add(node);
                    }
                    Emit(g, tuft, Grass, 52); for (int i = 0; i < 3; i++) Emit(fl[i], flower, petals[i] ??= Petal(leaf, i), 48); Emit(pb, pebble, litDecor ??= Decor(lit), 48); Emit(rs, reed, leaf, 70); Emit(li, lily, lit, 70); Emit(fe, fern, leafDecor ??= Decor(leaf), 60); Emit(lg, log, litDecor, 70);
                    if (sea) { if (density > 0) Emit(ma, marram, Dune, 60); Emit(dr, drift, litDecor, 80); Emit(sh, shell, litDecor, 26); for (int i = 0; i < re.Length; i++) Emit(re[i], reef[i], litDecor, 200); }
                }
        }
        /// <summary>Liegt das Feld höchstens drei Felder vom Meer?</summary>
        bool Strand(int x, int y) { for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) if (w.InMap(x + a, y + b) && land.Water(x + a, y + b)) return true; return false; }
        public ShaderMaterial Dune; ShaderMaterial litDecor, leafDecor;
        static ShaderMaterial Decor(ShaderMaterial m) { m = (ShaderMaterial)m.Duplicate(); m.SetShaderParameter("decor", 1f); return m; }
        readonly ShaderMaterial[] petals = new ShaderMaterial[3];
        static ShaderMaterial Petal(ShaderMaterial leaf, int i) { var m = Decor(leaf); m.SetShaderParameter("tint", i == 0 ? new Vector3(.86f, .84f, .78f) : i == 1 ? new Vector3(.78f, .58f, .22f) : new Vector3(.50f, .42f, .66f)); return m; }
    }

    /// <summary>Zeichnet viele gleiche Netze in einem Aufruf; Lagen werden jedes Bild neu gesammelt.</summary>
    sealed class Batch
    {
        readonly MultiMesh mm; readonly int wide; float[] buf; int count;
        /// <param name="rows">Mit Zusatzangaben je Stück: Zeile der Knochentextur und Spielerfarbe.</param>
        public Batch(Node3D parent, Mesh mesh, Material mat, bool rows = false)
        {
            wide = rows ? 20 : 12; buf = new float[wide * 8]; mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = rows, UseCustomData = rows, Mesh = mesh, InstanceCount = 8, VisibleInstanceCount = 0 };
            parent.AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, CustomAabb = new Aabb(new Vector3(-10, -10, -400), new Vector3(420, 40, 420)) });
        }
        public static void Write(float[] b, int o, in Transform3D t)
        {
            b[o] = t.Basis.X.X; b[o + 1] = t.Basis.Y.X; b[o + 2] = t.Basis.Z.X; b[o + 3] = t.Origin.X; b[o + 4] = t.Basis.X.Y; b[o + 5] = t.Basis.Y.Y; b[o + 6] = t.Basis.Z.Y; b[o + 7] = t.Origin.Y;
            b[o + 8] = t.Basis.X.Z; b[o + 9] = t.Basis.Y.Z; b[o + 10] = t.Basis.Z.Z; b[o + 11] = t.Origin.Z;
        }
        public void Add(in Transform3D t, int row = 0, Color team = default) { if ((count + 1) * wide > buf.Length) Array.Resize(ref buf, buf.Length * 2); int o = count++ * wide; Write(buf, o, t); if (wide > 12) { buf[o + 12] = buf[o + 13] = buf[o + 14] = buf[o + 15] = 1; buf[o + 16] = row; buf[o + 17] = team.R; buf[o + 18] = team.G; buf[o + 19] = team.B; } }
        public void Flush()
        {
            if (count == 0 && mm.VisibleInstanceCount == 0) return;
            if (mm.InstanceCount * wide != buf.Length) mm.InstanceCount = buf.Length / wide;
            mm.Buffer = buf; mm.VisibleInstanceCount = count; count = 0;
        }
    }
}
