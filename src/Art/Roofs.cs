using System;
using System.Collections.Generic;

namespace Grenzmark.Art
{
    /// <summary>Dächer aus einzeln gelegten Schindeln, Schiefern und Hohlziegeln, Filzbahnen der Steppe, dazu Turmhelme in allen Deckungen.</summary>
    static partial class Kit
    {
        /// <summary>Punkt auf einer Dachfläche: t von der Traufe (0) zum First (1), u quer (0 bis 1), off senkrecht darüber.</summary>
        delegate V3 Slope(float t, float u, float off);

        // ------------------------------------------------------------ Deckungen
        /// <summary>Schindeln, Schiefer oder Biberschwänze im Verband; jedes Stück liegt etwas anders. round = die Fläche läuft ringsum. cut = Zuschnitt unten: 0 gerade, 1 gerundet, 2 spitz. dye färbt nach Reihe und Stelle, in halben Stücken von der Mitte aus.</summary>
        static void Shakes(MeshData b, Rgb c, float len, Func<float, float> wide, Slope at, bool round, int cut, int seed, float step, float size, Func<float, float, V3> outward, Func<int, int, Rgb> dye = null)
        {
            float fine = 1; if (MeshData.Coarse) { step *= 1.6f; size *= 1.7f; fine = 1.6f; cut = 0; }
            int R = Math.Max(2, (int)MathF.Round(len / step)); float H(int i, int j) => MeshData.Hash(seed * 13 + i, j + 401);
            for (int k = 0; k < R; k++)
            {
                float t0 = k / (float)R, t1 = MathF.Min(1, (k + 1.24f) / R), w = wide(t0); int n = Math.Max(round ? 5 : 1, (int)MathF.Round(w / size)); float shift = round ? (dye == null ? H(k, 1) : k % 2 * .5f) : k % 2 == 0 ? 0 : -.5f, gap = .0026f / w;
                float Edge(int j) { float u = (j + shift + .26f * (H(k * 71 + (round ? j % n : j), 2) - .5f)) / n; return round ? u : j == 0 && shift == 0 ? 0 : Math.Clamp(u, 0, 1); }
                for (int j = 0; j < (round || shift == 0 ? n : n + 1); j++)
                {
                    float u0 = Edge(j) + gap, u1 = (!round && j == (shift == 0 ? n : n + 1) - 1 ? 1 : Edge(j + 1)) - gap; if (u1 - u0 < gap * 2) continue; int q = k * 131 + j; float low = t0 - .020f / len * H(q, 3), lift = .032f + .009f * H(q, 4), tip = .005f * (H(q, 5) - .5f);
                    float tone = .74f + .46f * H(q, 6); if (H(q, 7) > .94f) tone *= 1.3f; else if (H(q, 7) < .07f) tone *= .62f; var raw = dye == null ? c : dye((int)((k + .5f) * fine), (int)MathF.Floor((2 * j + 1 + 2 * shift - n) * fine)); if (dye != null) tone = .84f + .28f * H(q, 6); var col = Rgb.Mix(raw, new Rgb(raw.R * 1.10f, raw.G * .96f, raw.B * .80f, raw.M), H(q, 8)) * tone;
                    var n0 = (outward(t0, (u0 + u1) / 2) + (at(t0, u1, 0) - at(t0, u0, 0)).Normalized() * (.11f * (H(q, 9) - .5f)) + (at(t1, u0, 0) - at(t0, u0, 0)).Normalized() * (.10f * (H(q, 10) - .5f))).Normalized();
                    V3 A = at(low, u0, lift + tip), B = at(low, u1, lift - tip), C = at(t1, u1, .010f), D = at(t1, u0, .010f); float lay = H(q, 11) * 3, long_ = (D - A).Length(), across = (B - A).Length();
                    if (cut == 1) { float cr = .24f, up = (t1 - t0) * .16f; b.Shake(new[] { at(low + up, u0, lift + tip - .002f), at(low, u0 + (u1 - u0) * cr, lift), at(low, u1 - (u1 - u0) * cr, lift), at(low + up, u1, lift - tip - .002f), C, D }, new[] { (long_ * .13f, 0f), (0f, across * cr), (0f, across * (1 - cr)), (long_ * .13f, across), (long_, across), (long_, 0f) }, n0, col, lay); b.Shake(new[] { at(low, u0 + (u1 - u0) * cr, lift - .014f), at(low, u1 - (u1 - u0) * cr, lift - .014f), at(low, u1 - (u1 - u0) * cr, lift), at(low, u0 + (u1 - u0) * cr, lift) }, new[] { (0f, 0f), (0f, across), (.014f, across), (.014f, 0f) }, (at(0, u0, 0) - at(.1f, u0, 0)).Normalized(), col * .55f, lay); }
                    else if (cut == 2)
                    {
                        float up = (t1 - t0) * .34f, um = (u0 + u1) / 2, cl = up * len; V3 L = at(low + up, u0, lift + tip - .004f), Tip = at(low, um, lift + .004f), M = at(low + up, u1, lift - tip - .004f), down = (at(0, u0, 0) - at(.1f, u0, 0)).Normalized(), side = (B - A).Normalized(), drop = n0 * -.017f;
                        b.Shake(new[] { L, Tip, M, C, D }, new[] { (cl, 0f), (0f, across / 2), (cl, across), (long_, across), (long_, 0f) }, n0, col, lay);
                        b.Shake(new[] { L + drop, Tip + drop, Tip, L }, new[] { (0f, 0f), (0f, cl), (.017f, cl), (.017f, 0f) }, (down - side * .6f).Normalized(), col * .55f, lay); b.Shake(new[] { Tip + drop, M + drop, M, Tip }, new[] { (0f, 0f), (0f, cl), (.017f, cl), (.017f, 0f) }, (down + side * .6f).Normalized(), col * .55f, lay);
                    }
                    else { b.Shake(new[] { A, B, C, D }, new[] { (0f, 0f), (0f, across), (long_, across), (long_, 0f) }, n0, col, lay); b.Shake(new[] { at(low, u0, lift + tip - .016f), at(low, u1, lift - tip - .016f), B, A }, new[] { (0f, 0f), (0f, across), (.016f, across), (.016f, 0f) }, (at(0, u0, 0) - at(.1f, u0, 0)).Normalized(), col * .55f, lay); }
                }
            }
        }
        /// <summary>Hohlziegel, Mönch und Nonne: halbrunde Deckziegel über dunkleren Rinnen.</summary>
        static void Barrels(MeshData b, Rgb c, float len, float wide, Slope at, int seed, V3 normal, V3 across, Func<float, float> stop = null)
        {
            int R = Math.Max(2, (int)MathF.Round(len / (MeshData.Coarse ? .30f : .185f))), n = Math.Max(2, (int)MathF.Round(wide / (MeshData.Coarse ? .17f : .112f))), m = MeshData.Coarse ? 2 : 4; float H(int i, int j) => MeshData.Hash(seed * 17 + i, j + 433);
            for (int j = 0; j <= n; j++) for (int k = 0; k < R; k++)
                {
                    int q = k * 131 + j; float t0 = (k - .06f * H(q, 1)) / R, t1 = MathF.Min(1, (k + 1.08f) / R), u = Math.Clamp((j + .10f * (H(q, 2) - .5f)) / n, .018f / wide, 1 - .018f / wide), r = wide / n * .40f; if (stop != null) { float end = stop(u); if (t0 > end - .03f) continue; t1 = MathF.Min(t1, end); } var col = Rgb.Mix(c, new Rgb(c.R * .92f, c.G * 1.32f, c.B * 1.5f, c.M), H(q, 3) * H(q, 3)) * (.72f + .5f * H(q, 4)); float lay = H(q, 5) * 3, run = (at(t1, u, 0) - at(t0, u, 0)).Length();
                    V3 On(float t, float a, float s) => at(t, u, .012f + s * (.75f + .25f * MathF.Sin(a)) * MathF.Sin(a) * 1.05f) + across * (MathF.Cos(a) * s); float s0 = r * 1.06f, s1 = r * .86f;
                    for (int i = 0; i < m; i++) { float a0 = MathF.PI * i / m, a1 = MathF.PI * (i + 1) / m; V3 N(float a) => (normal * MathF.Sin(a) + across * MathF.Cos(a)).Normalized(); b.Shake(On(t0, a0, s0), On(t0, a1, s0), On(t1, a1, s1), On(t1, a0, s1), N(a0), N(a1), col * (i == 0 || i == m - 1 ? .86f : 1), (0, a0 * r), (0, a1 * r), (run, a1 * r), (run, a0 * r), lay); }
                    var down = (at(0, u, 0) - at(.1f, u, 0)).Normalized(); b.Shake(k == 0 ? new[] { On(t0, 0, s0), On(t0, MathF.PI * .5f, s0), On(t0, MathF.PI, s0) } : new[] { On(t0, .5f, s0), On(t0, MathF.PI * .5f, s0), On(t0, MathF.PI - .5f, s0) }, new[] { (0f, 0f), (.05f, .05f), (0f, .1f) }, down, c * (k == 0 ? .16f : .42f), lay);
                }
        }

        public static readonly Rgb Batten = new Rgb(.060f, .048f, .036f);
        static (Rgb c, int cut, float step, float size) Kind(Rgb c) { bool tiles = c.M == Mat.Tile || c.M == Mat.Clay, slate = c.B > c.R * 1.05f; return (c.As(tiles || slate ? Mat.Clay : Mat.Shake), tiles || slate ? 1 : 0, tiles || slate ? .112f : .140f, tiles || slate ? .098f : .096f); }
        /// <summary>Deckt eine ebene Dachfläche: a und e sind die Enden der Traufe, d und f liegen darüber. Der Stoff bestimmt, ob Ziegel, Schiefer oder Schindeln darauf kommen.</summary>
        public static void Cover(MeshData b, V3 a, V3 e, V3 f, V3 d, V3 inside, Rgb c, int seed, Func<int, int, Rgb> dye = null)
        {
            V3 m0 = (a + e) * .5f, m1 = (d + f) * .5f, n = V3.Cross(e - a, m1 - m0).Normalized(); if (V3.Dot(n, m0 - inside) < 0) n = n * -1; var (k, cut, step, size) = Kind(c); float w0 = (e - a).Length(), w1 = (f - d).Length(); step = MathF.Min(step, (m1 - m0).Length() / 3.6f); size = MathF.Min(size, w0 / 3.6f);
            b.Triangle(a, e, f, inside, Batten); b.Triangle(a, f, d, inside, Batten); Shakes(b, k, (m1 - m0).Length(), t => w0 + (w1 - w0) * t, (t, u, off) => V3.Mix(V3.Mix(a, e, u), V3.Mix(d, f, u), t) + n * off, false, cut, seed, step, size, (t, u) => n, dye);
        }
        /// <summary>Deckt eine Kuppel vom Halbmesser r und der Höhe h.</summary>
        public static void CoverDome(MeshData b, float r, float h, Rgb c, int seed)
        {
            var (k, cut, step, size) = Kind(c); const float Q = MathF.PI / 2, Tau = MathF.PI * 2; V3 N(float t, float u) { float a = t * Q; return P(MathF.Cos(u * Tau) * MathF.Cos(a) * h, MathF.Sin(a) * r, MathF.Sin(u * Tau) * MathF.Cos(a) * h).Normalized(); }
            Shakes(b, k, Q * (r + h) / 2, t => Tau * r * MathF.Cos(t * Q), (t, u, off) => P(MathF.Cos(u * Tau) * MathF.Cos(t * Q) * r, MathF.Sin(t * Q) * h, MathF.Sin(u * Tau) * MathF.Cos(t * Q) * r) + N(t, u) * off, true, cut, seed, step, size, N);
        }
        /// <summary>First- oder Gratziegel: eine Reihe halber Röhren, jede greift über die nächste.</summary>
        static void Caps(MeshData b, V3 from, V3 to, float r, Rgb c, int seed, Rgb? other = null)
        {
            int n = Math.Max(1, (int)MathF.Round((to - from).Length() / (MeshData.Coarse ? .5f : .185f))); b.At(0, 0, 0);
            for (int i = 0; i < n; i++) b.Limb(V3.Mix(from, to, (i - .05f) / n), V3.Mix(from, to, MathF.Min(1.01f, (i + 1.05f) / n)), r * 1.10f, r * .90f, (other != null && i % 2 == 1 ? other.Value : c) * (.76f + .42f * MeshData.Hash(seed + i, 455)), 8);
        }

        // ------------------------------------------------------------ Satteldach
        /// <summary>Satteldach aus Schindeln, Schiefer oder Hohlziegeln, First leicht eingesunken wie bei alten Häusern.</summary>
        static void Laid(MeshData b, Style s, float w, float d, float y, float h, float over)
        {
            float slope = h / (w / 2), ex = w / 2 + over, ey = y - over * slope, z = d / 2 + over * .9f, rise = y + h - ey, len = MathF.Sqrt(ex * ex + rise * rise), ny = ex / len, nx = rise / len; int seed = (int)(w * 97 + d * 31 + y * 13); bool tiles = s.Roof.M == Mat.Tile, slate = s.Roof.B > s.Roof.R * 1.05f; var c = s.Roof.As(tiles || slate ? Mat.Clay : Mat.Shake);
            float bed = .058f + .062f * slope;   // so hoch liegt die Deckung über Mauerlatte und Eckquadern
            float Sag(float t, float q) => .030f * h * t * (1 - q * q / (z * z)); var inside = P(0, y - 1, 0);
            foreach (int sx in new[] { -1, 1 })
            {
                V3 On(float t, float u, float off) { float q = -z + 2 * z * u; return P(sx * (ex * (1 - t) + nx * off), ey + bed + rise * t + ny * off - Sag(t, q), q); }
                b.Slab(P(sx * ex, ey + bed - .040f, -z), P(0, y + h + bed - .040f, -z), P(0, y + h + bed - .040f, z), P(sx * ex, ey + bed - .040f, z), .030f, inside, tiles ? c.As(Mat.Plain) * .32f : Batten, s.Timber * .8f); var n = P(sx * nx, ny, 0);
                if (tiles) Barrels(b, c, len, 2 * z, On, seed + sx, n, P(0, 0, 1)); else Shakes(b, c, len, t => 2 * z, On, false, slate ? 1 : 0, seed + sx, slate ? .118f : .150f, slate ? .118f : .098f, (t, u) => n);
                foreach (int sz in new[] { -1, 1 }) b.Beam(P(sx * (ex + .012f), ey + bed * .5f - .006f, sz * (z + .018f)), P(-sx * .05f, y + h + bed * .5f + .055f, sz * (z + .018f)), .045f, .070f + bed * ny, s.Timber);
                for (float q = -d / 2; q <= d / 2 + .01f; q += d / MathF.Max(3, MathF.Round(d / .42f))) b.Beam(P(sx * (w / 2 - .02f), y + bed - .085f, q), P(sx * (ex + .02f), ey + bed - .085f, q), .05f, .06f, s.Timber * .9f);
            }
            // First: Hohlziegel im Mörtel oder zwei Bretter
            int m = Math.Max(3, (int)MathF.Round(2 * z / (tiles ? .19f : .34f))); V3 Top(float q, float up) => P(0, y + h + bed + up - Sag(1, q), q);
            for (int i = 0; i < m; i++)
            {
                float q0 = -z + 2 * z * i / m, q1 = -z + 2 * z * (i + (i < m - 1 ? 1.08f : 1)) / m, e = MeshData.Hash(seed + i, 451);
                if (tiles) for (int k = 0; k < 4; k++) { float a0 = MathF.PI * k / 4, a1 = MathF.PI * (k + 1) / 4, r0 = .066f, r1 = .056f; V3 O(float q, float a, float r) => Top(q, -.016f + r * 1.15f * MathF.Sin(a)) + P(MathF.Cos(a) * r, 0, 0); b.Shake(O(q0, a0, r0), O(q0, a1, r0), O(q1, a1, r1), O(q1, a0, r1), P(MathF.Cos(a0), MathF.Sin(a0) + .1f, 0).Normalized(), P(MathF.Cos(a1), MathF.Sin(a1) + .1f, 0).Normalized(), c * (.74f + .45f * e), (0, a0 * .06f), (0, a1 * .06f), (.2f, a1 * .06f), (.2f, a0 * .06f), e * 3); }
                else foreach (int sx in new[] { -1, 1 }) { float up = .034f + (sx > 0 ? .010f : 0) + .006f * e, r = .105f; V3 N0(float q, float o, float off) => Top(q, off / ny) + P(sx * ex, -rise, 0) * (o / len); var n = P(sx * nx, ny, 0); var col = c * (slate ? .8f : .88f) * (.80f + .36f * MeshData.Hash(seed + i, 452 + sx)); b.Shake(new[] { N0(q0, r, up), N0(q1, r, up - .005f), N0(q1, -.008f, up - .005f), N0(q0, -.008f, up) }, new[] { (0f, 0f), (q1 - q0, 0f), (q1 - q0, r), (0f, r) }, n, col, e * 3); b.Shake(new[] { N0(q0, r, up - .020f), N0(q1, r, up - .025f), N0(q1, r, up - .005f), N0(q0, r, up) }, new[] { (0f, 0f), (q1 - q0, 0f), (q1 - q0, .02f), (0f, .02f) }, (P(sx * ex, -rise, 0) * (1 / len)).Normalized(), col * .6f, e); }
            }
        }

        /// <summary>Pultdach über Vorbau oder Vordach: fällt von der Wand (xh, yh) zur Traufe (xl, yl), gedeckt wie das Haus.</summary>
        public static void Lean(MeshData b, Style s, float xl, float yl, float xh, float yh, float z0, float z1)
        {
            float w = z1 - z0, dx = xh - xl, dy = yh - yl, len = MathF.Sqrt(dx * dx + dy * dy); int seed = (int)(xl * 91 + z0 * 37 + 200); var n = P(-dy / len * MathF.Sign(dx), MathF.Abs(dx) / len, 0); if (n.Y < 0) n = n * -1;
            V3 On(float t, float u, float off) => P(xl + dx * t, yl + dy * t, z0 + w * u) + n * off; var under = P((xl + xh) / 2, MathF.Min(yl, yh) - 2, (z0 + z1) / 2); b.At(0, 0, 0);
            if (s.Roof.M == Mat.Cloth)
            {
                int R = 6, C = Math.Max(6, (int)(w / .11f)); var p = new V3[R + 3, C + 1]; for (int i = 0; i <= R + 2; i++) for (int k = 0; k <= C; k++) { float t = Math.Clamp((i - 2) / (float)R, 0, 1), u = k / (float)C, sag = .045f * MathF.Sin(MathF.PI * u) * MathF.Sin(MathF.PI * (.15f + t * .8f)); p[i, k] = On(t, u, .012f - sag) + P(0, i < 2 ? -.05f * (2 - i) - .012f * MathF.Abs(MathF.Sin(u * 11 + seed)) * (1 - i) : 0, 0); }
                Rgb Dye(int i, int k) => (i < 3 ? Hem : s.Roof.As(Mat.Felt)) * (.9f + .16f * MeshData.Hash(seed + i, k)); b.Mantle(p, Dye, n, Along(p), .3f); b.Mantle(p, (i, k) => Dye(i, k) * .5f, n * -1, Along(p), .3f); return;
            }
            b.Slab(On(0, 0, 0), On(1, 0, 0), On(1, 1, 0), On(0, 1, 0), .028f, under, Batten, s.Timber * .8f);
            foreach (float u in new[] { 0f, 1f }) b.Beam(On(-.02f, u, .012f), On(1, u, .012f), .040f, .085f, s.Timber); for (int i = 1, k = Math.Max(3, (int)(w / .26f)); i < k; i++) b.Beam(On(-.04f, i / (float)k, -.045f), On(1, i / (float)k, -.045f), .040f, .050f, s.Timber * .9f);
            if (s.Roof.M == Mat.Thatch)
            {
                int R = 7, C = Math.Max(6, (int)(w / .10f)); var off = new[] { -.01f, .05f, .080f, .094f, .098f, .090f, .098f, .092f, .088f, .085f }; var at = new[] { .02f, -.03f, -.015f, .06f, .22f, .48f, .52f, .76f, .92f, 1f }; var p = new V3[off.Length, C + 3]; float N(int i, int k) => MeshData.Hash(seed + i * 7, k) - .5f; R = off.Length;
                for (int i = 0; i < R; i++) for (int k = 0; k < C + 3; k++) { int e = Math.Clamp(k, 1, C + 1); float u = (e - 1) / (float)C; p[i, k] = On(at[i] + (i < 3 ? .03f : .02f) * N(e, i), u, off[i] * (k == 0 || k == C + 2 ? 0 : k == 1 || k == C + 1 ? .8f : 1) + (i > 2 ? .012f * N(e + 9, i) : 0)); }
                b.Mantle(p, (i, k) => s.Roof * ((i < 2 ? .5f : i == 5 ? .86f : 1) * (.92f + .16f * (N(k, i + 50) + .5f)) * (k == 0 || k == C + 2 ? .72f : 1)), n, Along(p)); return;
            }
            bool tiles = s.Roof.M == Mat.Tile, slate = s.Roof.B > s.Roof.R * 1.05f; var c = s.Roof.As(tiles || slate ? Mat.Clay : Mat.Shake); if (tiles) Barrels(b, c, len, w, On, seed, n, P(0, 0, 1)); else Shakes(b, c, len, t => w, On, false, slate ? 1 : 0, seed, slate ? .118f : .150f, slate ? .118f : .098f, (t, u) => n);
        }

        // ------------------------------------------------------------ Filz
        static readonly Rgb Hem = new Rgb(.172f, .060f, .042f, Mat.Felt), Cord = new Rgb(.30f, .235f, .150f, Mat.Cloth);
        /// <summary>Filzdach der Steppe: Bahnen hängen zwischen den Sparren durch, dunkle Borten an Traufe und First, darüber Seile mit Steinen als Gewicht.</summary>
        static void Felted(MeshData b, Style s, float w, float d, float y, float h, float over)
        {
            float slope = h / (w / 2), ex = w / 2 + over, ey = y - over * slope, z = d / 2 + over * .9f, rise = y + h - ey, len = MathF.Sqrt(ex * ex + rise * rise), ny = ex / len, nx = rise / len; int seed = (int)(w * 97 + d * 31 + y * 13), M = Math.Max(2, (int)MathF.Round(2 * z / .46f)), per = MeshData.Coarse ? 2 : 5; var c = s.Roof.As(Mat.Felt); float bed = .075f + .062f * slope; float N(int i, int k) => MeshData.Hash(seed * 7 + i, k + 471) - .5f;
            foreach (int sx in new[] { -1, 1 })
            {
                float Dip(float t, float u) { float q = MathF.Abs(MathF.Sin(MathF.PI * u * M)); return .046f - .042f * q * (.45f + .55f * MathF.Sin(MathF.PI * Math.Clamp(t, 0, 1))) + .007f * MathF.Sin(u * 37 + t * 9 + seed) * q; }
                V3 On(float t, float u, float off) { float q = -z + 2 * z * u; return P(sx * (ex * (1 - t) + nx * off), ey + bed + rise * t + ny * off, q); }
                b.Slab(P(sx * ex, ey + bed - .080f, -z + .02f), P(0, y + h + bed - .080f, -z + .02f), P(0, y + h + bed - .080f, z - .02f), P(sx * ex, ey + bed - .080f, z - .02f), .03f, P(0, y - 1, 0), s.Timber * .5f, s.Timber * .7f);
                float[] rows = MeshData.Coarse ? new[] { -.05f, 0, .5f, 1 } : new[] { -.085f, -.060f, -.004f, .062f, .070f, .24f, .44f, .64f, .84f, 1 }; int cols = M * (per + 1); var p = new V3[rows.Length, cols]; var tone = new float[cols];
                for (int k = 0; k < cols; k++)
                {
                    int bay = k / (per + 1); float f = k % (per + 1) / (float)per, u = (bay + f) / M, lap = f < .5f ? .016f * (1 - 2 * f) : 0; tone[k] = .82f + .30f * MeshData.Hash(seed + bay * 5 + sx, 474);
                    for (int i = 0; i < rows.Length; i++) { float t = rows[i], swag = t < 0 ? .030f * MathF.Abs(MathF.Sin(MathF.PI * u * M * 2)) : 0; var o = On(MathF.Max(t, 0), u, Dip(t, u) + lap + .006f * N(k * 3 + i, 1)); if (t < 0) o += P(sx * .010f, t * len - swag * (t < -.07f ? 1.4f : 1) + .02f, 0); p[i, k] = o; }
                }
                b.Mantle(p, (i, k) => (MeshData.Coarse ? c : i < 4 ? Hem : i > rows.Length - 2 ? Hem * 1.2f : c) * tone[k] * (1 + .16f * N(k + i * 9, 3)), P(sx * nx, ny, 0), Along(p), .35f);
                foreach (int sz in new[] { -1, 1 }) b.Beam(P(sx * (ex + .012f), ey + bed * .5f - .020f, sz * (z + .010f)), P(-sx * .05f, y + h + bed * .5f + .035f, sz * (z + .010f)), .042f, .040f + bed * ny, s.Timber);
                for (int i = 0; i <= M; i++) b.Beam(P(sx * (w / 2 - .02f), y + bed - .095f, -z + .03f + (2 * z - .06f) * i / M), P(sx * (ex + .03f), ey + bed - .095f, -z + .03f + (2 * z - .06f) * i / M), .045f, .05f, s.Timber * .9f); if (MeshData.Coarse) continue;
                // Seile längs und über den First, unten hängen Steine daran
                foreach (float t in new[] { .30f, .66f }) for (int i = 0; i < M * 4; i++) { float u0 = i / (M * 4f), u1 = (i + 1) / (M * 4f); b.Limb(On(t, u0, Dip(t, u0) + .010f), On(t, u1, Dip(t, u1) + .010f), .0068f, .0068f, Cord, 4); }
                for (int i = 0; i <= M; i++) { float u = Math.Clamp(i / (float)M, .03f, .97f); for (int k = 0; k < 4; k++) b.Limb(On(k / 4f, u, .060f), On((k + 1) / 4f, u, .060f), .0085f, .0085f, Cord * .9f, 4); if (i % 2 == 1) { var o = On(0, u, .058f); float drop = .10f + .05f * N(i, 5); b.Limb(o, o + P(sx * .012f, -drop, 0), .0070f, .0070f, Cord * .9f, 4); b.At(o.X + sx * .014f, o.Y - drop - .055f, o.Z, i * 50).Block(.070f, .062f, .060f, Rock * .8f, seed + i, .25f); b.At(0, 0, 0); } }
            }
            // First: aufgerollte Bahn, mit Riemen gebunden
            b.Limb(P(0, y + h + bed + .046f, -z - .02f), P(0, y + h + bed + .046f, z + .02f), .052f, .052f, c * .86f, 9); if (!MeshData.Coarse) for (int i = 0; i <= M; i++) { float q = (-z + .05f) + (2 * z - .10f) * i / M; b.Limb(P(0, y + h + bed + .046f, q - .012f), P(0, y + h + bed + .046f, q + .012f), .0580f, .0580f, Hem.As(Mat.Leather) * .9f, 9); }
        }

        // ------------------------------------------------------------ Turmhelme
        /// <summary>Rundes oder vierseitiges Turmdach in der Deckung des Hauses. r ist der Halbmesser an der Traufe, beim vierseitigen die halbe Seite; top > 0 lässt oben eine Öffnung dieses Halbmessers.</summary>
        public static void Spire(MeshData b, Style s, float x, float y, float z, float r, float h, bool square = false, float top = 0, bool knob = true, Func<int, int, Rgb> dye = null)
        {
            float run = r - top, len = MathF.Sqrt(run * run + h * h), ny = run / len, nx = h / len; int seed = (int)(r * 131 + y * 17 + x * 7 + z * 3); const float Tau = MathF.PI * 2; b.At(0, 0, 0); float N(int i, int k) => MeshData.Hash(seed * 5 + i, k + 491) - .5f;
            // Grundriss: beim vierseitigen Dach ein Quadrat mit etwas gerundeten Ecken
            float Plan(float a) { if (!square) return 1; float c = MathF.Abs(MathF.Cos(a)), q = MathF.Abs(MathF.Sin(a)); return MathF.Pow(MathF.Pow(c, 14) + MathF.Pow(q, 14), -1 / 14f); }
            V3 At(float t, float a, float off) { float g = (top + run * (1 - t)) * Plan(a) + nx * off; return P(x + MathF.Cos(a) * g, y + h * t + ny * off, z + MathF.Sin(a) * g); }
            // Schalung darunter, von unten zu sehen
            b.At(x, y, z, square ? 45 : 0).Lathe(square ? 4 : 16, s.Timber * .55f, 1, 1, (0, h * .6f), (r * (square ? 1.28f : .96f), .004f), (r * (square ? 1.30f : .975f), .012f), (top * .9f, h * .98f)); b.At(0, 0, 0);
            var kind = s.Roof.M;
            if (kind == Mat.Thatch)
            {
                float thick = .070f + .035f * MathF.Min(1, r); int K = Math.Max(2, (int)MathF.Round(len / .36f)), cols = square ? 32 : Math.Max(14, (int)(r * 34)); if (MeshData.Coarse) cols = square ? 16 : 12; const float lip = .022f; var rows = new List<(float t, float off, float tone)> { (.06f, 0, .40f), (-.010f, thick * .10f, .48f), (-.022f, thick * .62f, .66f), (-.004f, thick * .96f, .88f) };
                for (int k = 0; k < K; k++) { float a = k / (float)K, e = (k + 1f) / K; rows.Add((a + .02f / len, thick + lip * .85f, k == 0 ? .98f : .88f)); rows.Add((a + .09f / len, thick + lip, 1.04f)); rows.Add((a + (e - a) * .6f, thick + lip * .4f, 1)); rows.Add((e, thick, .86f)); }
                var p = new V3[rows.Count, cols + 1]; for (int i = 0; i < rows.Count; i++) for (int c = 0; c <= cols; c++) { int e = c % cols; var (t, off, _) = rows[i]; if (i > 3 && (i - 4) % 4 != 2 && i < rows.Count - 1) t += .055f / len * N(e + (i - 3) / 4 * 41, 1); if (i > 3) off += .014f * N(e + i * 13, 2); float a = Tau * c / cols + (square ? Tau / 8 : 0); p[i, c] = At(MathF.Min(t, 1), a, off * (t >= .999f && top == 0 ? .75f : 1)); }
                b.Mantle(p, (i, c) => s.Roof * (rows[i].tone * (.93f + .14f * (N(c % cols + i * 3, 3) + .5f))), P(0, 1, 0), (i, c) => (Tau * c / cols * r * .72f, -rows[i].t * len), .5f, true);
                if (top == 0 && knob) { var o = P(x, y + h, z); b.At(o.X, o.Y - .02f, o.Z).Lathe(12, s.Roof * .92f, 1, 1, (.125f, .010f), (.110f, .050f), (.060f, .105f), (.040f, .135f), (.062f, .205f), (.045f, .220f), (0, .205f)); b.At(o.X, o.Y + .100f, o.Z).Lathe(10, Cord * .8f, 1, 1, (.040f, 0), (.055f, .006f), (.055f, .026f), (.040f, .032f)); b.At(0, 0, 0); }
                return;
            }
            if (kind == Mat.Cloth)
            {
                int M = square ? 8 : Math.Max(8, (int)MathF.Round(r * 15)), per = MeshData.Coarse ? 1 : 4, cols = M * per; var c0 = s.Roof.As(Mat.Felt); float[] rows = { -.13f, -.10f, -.01f, .075f, .085f, .32f, .58f, .84f, 1 }; float Dip(float t, float a) { float q = MathF.Abs(MathF.Sin(a * M / 2)); return .040f - .040f * r / .8f * q * (.35f + .65f * MathF.Sin(MathF.PI * Math.Clamp(t, 0, 1))); }
                var p = new V3[rows.Length, cols + 1]; for (int i = 0; i < rows.Length; i++) for (int c = 0; c <= cols; c++) { float t = rows[i], a = Tau * c / cols, swag = .035f * MathF.Abs(MathF.Sin(a * M)) * (i == 0 ? 1 : i == 1 ? .8f : 0); var o = At(MathF.Max(t, 0), a, Dip(t, a) + .005f * N(c % cols + i * 11, 4)); if (t < 0) o += P(MathF.Cos(a) * .008f, t * .75f + swag, MathF.Sin(a) * .008f); p[i, c] = o; }
                b.Mantle(p, (i, c) => (i < 4 ? Hem : i > rows.Length - 3 ? Hem * 1.2f : c0) * (.84f + .26f * MeshData.Hash(seed + c % cols / per * 3, 5)), P(0, 1, 0), (i, c) => (Tau * c / cols * r * .8f, -rows[i] * len), .3f, true); if (MeshData.Coarse) return;
                foreach (float t in new[] { .30f, .64f }) for (int i = 0; i < M * 2; i++) { float a0 = Tau * i / (M * 2), a1 = Tau * (i + 1) / (M * 2); b.Limb(At(t, a0, Dip(t, a0) + .010f), At(t, a1, Dip(t, a1) + .010f), .0068f, .0068f, Cord, 4); }
                for (int i = 0; i < M; i += 2) { float a = Tau * i / M; for (int k = 0; k < 3; k++) b.Limb(At(k / 3f, a, .052f), At((k + 1) / 3f, a, .052f), .0085f, .0085f, Cord * .9f, 4); }
                if (top == 0 && knob) b.At(x, y + h - .02f, z).Lathe(12, s.Timber * 1.1f, 1, 1, (.105f, 0), (.120f, .030f), (.100f, .060f), (.050f, .075f), (.030f, .110f), (0, .115f)); b.At(0, 0, 0); return;
            }
            // Schindeln, Schiefer oder Biberschwänze in Ringen
            bool tiles = kind == Mat.Tile, slate = s.Roof.B > s.Roof.R * 1.05f; var cover = s.Roof.As(tiles || slate ? Mat.Clay : Mat.Shake); float step = tiles || slate ? .118f : .145f, size = tiles ? .100f : slate ? .112f : .095f; int cut = s.Manner == Manner.Stave ? 2 : tiles || slate ? 1 : 0;
            b.At(x, y + .012f, z, square ? 45 : 0).Lathe(square ? 4 : 18, tiles ? cover.As(Mat.Plain) * .32f : Batten, 1, 1, (r * (square ? 1.40f : .985f), 0), (top, h)); b.At(0, 0, 0);
            if (square)
            {
                for (int side = 0; side < 4; side++) { float a = side * MathF.PI / 2, ca = MathF.Cos(a), sa = MathF.Sin(a); V3 On(float t, float u, float off) { float e = (top + run * (1 - t)) * (2 * u - 1), g = top + run * (1 - t) + nx * off; return P(x + ca * g - sa * e, y + .012f + h * t + ny * off, z + sa * g + ca * e); } var n = P(ca * nx, ny, sa * nx); Shakes(b, cover, len, t => 2 * (top + run * (1 - t)), On, false, cut, seed + side, step, size, (t, u) => n, dye); }
                for (int side = 0; side < 4; side++) for (int i = 0; i < 6; i++) { float a = side * MathF.PI / 2 + MathF.PI / 4; V3 Hip(float t, float up) { float g = (top + run * (1 - t)) * 1.4142f + .012f; return P(x + MathF.Cos(a) * g, y + h * t + up, z + MathF.Sin(a) * g); } b.Limb(Hip(i / 6f, .040f), Hip((i + 1.12f) / 6, .030f), .036f, .029f, cover * (.70f + .30f * MeshData.Hash(seed + i, side + 499)), 6); }
            }
            else Shakes(b, cover, len, t => Tau * (top + run * (1 - t)), (t, u, off) => At(t, u * Tau, off + .012f), true, cut, seed, step, size, (t, u) => P(MathF.Cos(u * Tau) * nx, ny, MathF.Sin(u * Tau) * nx), dye);
            if (top == 0 && knob) b.At(x, y + h - .055f, z).Lathe(12, slate ? new Rgb(.16f, .17f, .185f, Mat.Metal) : cover * .8f, 1, 1, (.095f, 0), (.080f, .045f), (.045f, .085f), (.030f, .120f), (0, .125f)); b.At(0, 0, 0);
        }
    }
}
