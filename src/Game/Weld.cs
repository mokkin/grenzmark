using System;
using System.Runtime.InteropServices;
using Godot;
using Grenzmark.Art;
using GArray = Godot.Collections.Array;

namespace Grenzmark.Game
{
    /// <summary>
    /// Fertig gerechnetes Netz für die Grafikkarte: Ecken, in denen alles übereinstimmt, stehen nur einmal da, und die Laufrichtung der Oberfläche ist
    /// über die angrenzenden Dreiecke gemittelt. Gerechnet werden darf im Hintergrund, erst <see cref="Mesh"/> gehört in den Hauptfaden.
    /// </summary>
    sealed class Weld
    {
        readonly Vector3[] pos, nor; readonly Color[] col; readonly Vector2[] uv, bones; readonly float[] tan, fold; readonly int[] tri;
        /// <summary>Verschiedene Ecken und Ecken aller Dreiecke zusammen.</summary>
        public int Points => pos.Length; public int Corners => tri.Length;

        public Weld(MeshData d, bool skinned = false)
        {
            var P = CollectionsMarshal.AsSpan(d.Pos); var N = CollectionsMarshal.AsSpan(d.Nor); var C = CollectionsMarshal.AsSpan(d.Col); var U = CollectionsMarshal.AsSpan(d.Uv); var S = CollectionsMarshal.AsSpan(d.Skin);
            int n = P.Length, count = 0, size = 16; while (size < n + n / 2) size <<= 1; int mask = size - 1; bool folds = false;
            var slots = new int[size]; var from = new int[n]; var lay = new Vector2[n]; var along = new Vector3[n]; var left = new bool[n]; tri = new int[n]; Span<Vector2> w = stackalloc Vector2[3];
            for (int i = 0; i + 2 < n; i += 3)
            {
                Vector3 a = Util.V(P[i]), e1 = Util.V(P[i + 1]) - a, e2 = Util.V(P[i + 2]) - a, t, up;
                if (float.IsNaN(U[i].u))
                {
                    // Ohne eigene Texturlage: aus der Fläche ableiten, u waagerecht, v abwärts
                    var f = e2.Cross(e1).Normalized(); t = Mathf.Abs(f.Y) > .97f ? Vector3.Right : Vector3.Up.Cross(f).Normalized(); up = f.Cross(t);
                    for (int k = 0; k < 3; k++) { var v = Util.V(P[i + k]); w[k] = new Vector2(v.Dot(t), -v.Dot(up)); }
                }
                else
                {
                    for (int k = 0; k < 3; k++) w[k] = new Vector2(U[i + k].u, U[i + k].v);
                    Vector2 p = w[1] - w[0], q = w[2] - w[0]; float det = p.X * q.Y - q.X * p.Y;
                    if (Mathf.Abs(det) < 1e-9f) { t = e1.Normalized(); up = Util.V(N[i]).Cross(t); } else { t = (e1 * q.Y - e2 * p.Y) / det; up = -(e2 * p.X - e1 * q.X) / det; }
                }
                for (int k = 0; k < 3; k++)
                {
                    int c = i + k; var m = Util.V(N[c]); var q = t - m * m.Dot(t); q = q.LengthSquared() < 1e-9f ? (Mathf.Abs(m.Y) < .9f ? Vector3.Up.Cross(m) : Vector3.Right).Normalized() : q.Normalized(); bool l = m.Cross(q).Dot(up) < 0;
                    var at = new Vector2(MathF.Round(w[k].X * 4096) / 4096 + 0f, MathF.Round(w[k].Y * 4096) / 4096 + 0f); if (U[c].f > 0) folds = true;
                    uint h = Mix(Mix(Mix(Mix(Mix(Mix(17, P[c].X), P[c].Y), P[c].Z), at.X), at.Y), N[c].X + N[c].Y * 3); h ^= h >> 15; h *= 0x85EBCA6B; h ^= h >> 13;
                    for (int s = (int)h & mask; ; s = s + 1 & mask)
                    {
                        int e = slots[s] - 1;
                        if (e < 0) { slots[s] = ++count; e = count - 1; from[e] = c; lay[e] = at; left[e] = l; along[e] = q; tri[c] = e; break; }
                        int o = from[e]; if (left[e] != l || lay[e] != at || P[o].X != P[c].X || P[o].Y != P[c].Y || P[o].Z != P[c].Z || N[o].X != N[c].X || N[o].Y != N[c].Y || N[o].Z != N[c].Z) continue;
                        ref var x = ref C[o]; ref var y = ref C[c]; if (x.R != y.R || x.G != y.G || x.B != y.B || x.M != y.M || x.Team != y.Team || U[o].f != U[c].f || U[o].g != U[c].g || skinned && S[o] != S[c]) continue;
                        along[e] += q; tri[c] = e; break;
                    }
                }
            }
            pos = new Vector3[count]; nor = new Vector3[count]; col = new Color[count]; uv = new Vector2[count]; tan = new float[count * 4]; if (skinned) bones = new Vector2[count]; if (folds) fold = new float[count * 2];
            for (int e = 0; e < count; e++)
            {
                int c = from[e]; var m = Util.V(N[c]); var q = along[e]; float len = q.Length(); if (len < 1e-4f) q = (Mathf.Abs(m.Y) < .9f ? Vector3.Up.Cross(m) : Vector3.Right).Normalized(); else q /= len;
                pos[e] = Util.V(P[c]); nor[e] = m; uv[e] = lay[e]; ref var x = ref C[c]; col[e] = new Color(x.R, x.G, x.B, ((int)x.M * 4 + (x.Team ? 1 : 0)) / 255f); tan[e * 4] = q.X; tan[e * 4 + 1] = q.Y; tan[e * 4 + 2] = q.Z; tan[e * 4 + 3] = left[e] ? -1 : 1;
                if (skinned) { var (a, b, w2) = S[c]; bones[e] = new Vector2(a + 64 * b, w2); } if (folds) { fold[e * 2] = U[c].f; fold[e * 2 + 1] = U[c].g; }
            }
        }
        static uint Mix(uint h, float v) { h ^= (uint)BitConverter.SingleToInt32Bits(v + 0f); h *= 0x9E3779B1; return h << 13 | h >> 19; }

        public ArrayMesh Mesh(Material mat = null)
        {
            var r = new ArrayMesh(); if (tri.Length == 0) return r; var arr = new GArray(); arr.Resize((int)Godot.Mesh.ArrayType.Max); var kind = (Godot.Mesh.ArrayFormat)0;
            arr[(int)Godot.Mesh.ArrayType.Vertex] = pos; arr[(int)Godot.Mesh.ArrayType.Normal] = nor; arr[(int)Godot.Mesh.ArrayType.Color] = col; arr[(int)Godot.Mesh.ArrayType.TexUV] = uv; arr[(int)Godot.Mesh.ArrayType.Tangent] = tan; arr[(int)Godot.Mesh.ArrayType.Index] = tri;
            if (bones != null) arr[(int)Godot.Mesh.ArrayType.TexUV2] = bones;
            if (fold != null) { arr[(int)Godot.Mesh.ArrayType.Custom0] = fold; kind = (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.RgFloat << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift); }
            r.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arr, null, null, kind); if (mat != null) r.SurfaceSetMaterial(0, mat); return r;
        }
    }
}
