using System;

namespace Grenzmark.Art
{
    /// <summary>Weiche Dachdeckung und Hausrat, der sonst nach Pappe aussähe: Reet, Säcke, Blumenkästen.</summary>
    static partial class Kit
    {
        /// <summary>
        /// Reetdach: dicke, leicht durchhängende Decke aus gebundenem Rohr. Die Lagen zeichnen sich nur als dünne, unregelmäßige Schattenkanten ab,
        /// die Traufe ist schräg geschnitten, auf dem First liegt eine Kappe, die Haselruten halten.
        /// </summary>
        static void Reed(MeshData b, Style s, float w, float d, float y, float h, float over)
        {
            float slope = h / (w / 2), ex = w / 2 + over, ey = y - over * slope, z = d / 2 + over * .9f + .035f, rise = y + h - ey, len = MathF.Sqrt(ex * ex + rise * rise), thick = s.Thick * .75f + .045f, ny = ex / len, nx = rise / len; int seed = (int)(w * 97 + d * 31 + y * 13);
            int K = Math.Max(2, s.Courses), n = Math.Max(3, (int)MathF.Round(2 * z / .19f)), cols = n + 4; float N(int i, int k) => MeshData.Hash(seed + i * 7, k + 11) - .5f; float cap = MathF.Min(.17f, len * .26f);
            // Spalten: außen der Schnitt am Giebel, dann eine gerundete Kante, dazwischen die Fläche
            float Q(int c) => c <= 1 ? -z : c >= cols - 1 ? z : c == 2 ? -z + .035f : c == cols - 2 ? z - .035f : -z + .035f + (2 * z - .07f) * (c - 2) / n; float F(int c) => c == 0 || c == cols ? 0 : c == 1 || c == cols - 1 ? .78f : 1; int Side(int c) => Math.Clamp(c, 2, cols - 2);
            V3 On(int sx, float t, float off, int c) { float q = Q(c); return P(sx * (ex * (1 - t) + nx * off), ey + .035f + rise * t + ny * off - .035f * h * t * (1 - q * q / (z * z)), q); }
            foreach (int sx in new[] { -1, 1 })
            {
                int kind = sx + 40; b.Slab(P(sx * ex, ey, -z + .05f), P(0, y + h, -z + .05f), P(0, y + h, z - .05f), P(sx * ex, ey, z - .05f), .035f, P(0, y - 1, 0), s.Timber * .8f, s.Timber * .8f);
                var rows = new System.Collections.Generic.List<(float t, float off, float tone, int course)> { (.035f, 0, .42f, -1), (-.004f, thick * .10f, .50f, -1), (-.012f, thick * .62f, .66f, -1), (.004f, thick * .96f, .88f, -1) }; const float lip = .024f;
                for (int k = 0; k < K; k++) { float a = k / (float)K, c = (k + 1f) / K; rows.Add((a + .02f / len, thick + lip * .85f, k == 0 ? .98f : .90f, k)); rows.Add((a + .10f / len, thick + lip, 1.04f, k)); rows.Add((a + (c - a) * .60f, thick + lip * .45f, 1, k)); rows.Add((c, thick, .86f, k + 1)); }
                var p = new V3[rows.Count, cols + 1]; for (int i = 0; i < rows.Count; i++) for (int c = 0; c <= cols; c++)
                    {
                        var (t, off, _, course) = rows[i]; int e = Side(c); bool seam = course > 0 && course < K && (i - 4) % 4 != 2; if (seam) t += .075f / len * N(e + course * 31, kind); if (i > 3) off += .016f * N(e + i * 17, kind + 2); else t += .022f / len * N(e, kind + 3); p[i, c] = On(sx, t, off * F(c), c);
                    }
                b.Mantle(p, (i, c) => s.Roof * (rows[i].tone * (.93f + .14f * (N(Side(c) + i * 3, kind + 5) + .5f)) * (F(c) < 1 ? .74f : 1)), P(sx * nx, ny, 0), Along(p));
                foreach (int sz in new[] { -1, 1 }) b.Beam(P(sx * (ex + .005f), ey - .045f, sz * (z - .045f)), P(-sx * .05f, y + h + .015f, sz * (z - .045f)), .05f, .11f, s.Timber);
                for (float q = -d / 2; q <= d / 2 + .01f; q += d / MathF.Max(3, MathF.Round(d / .42f))) b.Beam(P(sx * (w / 2 - .02f), y - .02f, q), P(sx * (ex + .015f), ey - .035f, q), .05f, .06f, s.Timber * .9f);
            }
            // Firstkappe: über beide Seiten gelegt, unten gerade abgestochen
            var over1 = new[] { (-1f, thick - .01f, .60f), (-1f, thick + .030f, .84f), (-.80f, thick + .042f, .96f), (-.40f, thick + .046f, 1f), (-.20f, thick + .046f, 1.03f), (0f, thick + .046f, 1.05f), (.20f, thick + .046f, 1.03f), (.40f, thick + .046f, 1f), (.80f, thick + .042f, .96f), (1f, thick + .030f, .84f), (1f, thick - .01f, .60f) };
            V3 Top(float u, float off, int c)
            {
                if (MathF.Abs(u) > .39f) return On(u < 0 ? -1 : 1, 1 - MathF.Abs(u) * cap / len, off, c);
                float q = Q(c), k = u / .8f + .5f, m = 1 - k; return On(-1, 1 - .4f * cap / len, off, c) * (m * m) + P(0, ey + .035f + rise + off / ny - .035f * h * (1 - q * q / (z * z)), q) * (2 * k * m) + On(1, 1 - .4f * cap / len, off, c) * (k * k);
            }
            var r = new V3[over1.Length, cols + 1]; for (int i = 0; i < over1.Length; i++) for (int c = 0; c <= cols; c++) { var (u, off, _) = over1[i]; float a = MathF.Abs(u); r[i, c] = Top(a == 1 ? u * (1 + .07f * N(Side(c), 60 + i / 6)) : u, (off + .008f * N(Side(c) + i * 5, 63)) * F(c), c); }
            b.Mantle(r, (i, c) => s.Roof * (.84f * over1[i].Item3 * (.92f + .16f * (N(Side(c) + i * 3, 66) + .5f)) * (F(c) < 1 ? .78f : 1)), P(0, 1, 0), Along(r), .55f);
            // Haselruten: zwei Reihen je Seite, dazwischen im Zickzack
            var hazel = new Rgb(.120f, .078f, .046f, Mat.Bark); int m = Math.Max(3, (int)MathF.Round(2 * z / .24f)); b.At(0, 0, 0);
            foreach (int sx in new[] { -1, 1 })
            {
                V3 Rod(float u, float q) { float t = 1 - u * cap / len; return P(sx * (ex * (1 - t) + nx * (thick + .052f)), ey + .035f + rise * t + ny * (thick + .052f) - .035f * h * t * (1 - q * q / (z * z)), q); }
                foreach (float u in new[] { .30f, .84f }) for (int i = 0; i < m; i++) { float q0 = -z + .03f + (2 * z - .06f) * i / m, q1 = -z + .03f + (2 * z - .06f) * (i + 1) / m; b.Limb(Rod(u, q0), Rod(u, q1), .0075f, .0075f, hazel, 4); }
                for (int i = 0; i < m; i++) { float q0 = -z + .03f + (2 * z - .06f) * i / m, q1 = -z + .03f + (2 * z - .06f) * (i + 1) / m; b.Limb(Rod(i % 2 == 0 ? .30f : .84f, q0), Rod(i % 2 == 0 ? .84f : .30f, q1), .0065f, .0065f, hazel * 1.15f, 3); }
            }
        }

        /// <summary>Lage der Oberfläche entlang der Fläche gemessen, damit Halme an Kanten und Stufen nicht verzerrt werden: u quer von der Mitte aus, v abwärts.</summary>
        public static Func<int, int, (float, float)> Along(V3[,] p)
        {
            int a = p.GetLength(0), b = p.GetLength(1), mid = b / 2; var u = new float[a, b]; var v = new float[a, b];
            for (int i = 0; i < a; i++) { u[i, mid] = p[i, mid].Z; for (int c = mid + 1; c < b; c++) u[i, c] = u[i, c - 1] + (p[i, c] - p[i, c - 1]).Length(); for (int c = mid - 1; c >= 0; c--) u[i, c] = u[i, c + 1] - (p[i, c] - p[i, c + 1]).Length(); }
            for (int i = 1; i < a; i++) { float step = 0; for (int c = 2; c < b - 2; c++) step += (p[i, c] - p[i - 1, c]).Length(); step /= b - 4; for (int c = 0; c < b; c++) v[i, c] = v[i - 1, c] - step; }
            return (i, c) => (u[i, c], v[i, c]);
        }

        /// <summary>Blatt aus zwei Hälften, in der Mitte leicht gefaltet; dir zeigt zur Spitze, face nach außen.</summary>
        public static void Leaflet(MeshData b, V3 foot, V3 dir, V3 face, float size, Rgb c)
        {
            if (c.M == Mat.Grass) c = c.As(Mat.Plain); var wing = V3.Cross(dir, face).Normalized(); V3 tip = foot + dir * size + face * (size * -.10f), l = foot + dir * (size * .42f) + wing * (size * .40f) + face * (size * .10f), r = foot + dir * (size * .42f) - wing * (size * .40f) + face * (size * .10f);
            void Half(V3 u, V3 w, float lean) { if (V3.Dot(V3.Cross(u - foot, w - foot), face) < 0) (u, w) = (w, u); b.Raw(foot, u, w, (face + wing * lean + P(0, .35f, 0)).Normalized(), c * .74f, c, c * 1.12f); } Half(l, tip, -.32f); Half(tip, r, .32f);
        }
        /// <summary>Efeu, der sich um eine Säule nach oben windet: unten dicht, oben nur noch einzelne Triebe.</summary>
        public static void Climber(MeshData b, float x, float z, float r, float h, int seed)
        {
            float R(int i, int j) => MeshData.Hash(seed * 43 + i, j + 650); int stems = 3, n = MeshData.Coarse ? 7 : 24; b.At(0, 0, 0);
            for (int s = 0; s < stems; s++)
            {
                float top = h * (.55f + .42f * R(s, 1)), turn = s * 2.1f + seed; V3 Way(float t) { float a = turn + t * (1.6f + R(s, 2)) * (s % 2 == 0 ? 1 : -1); return P(x + MathF.Cos(a) * (r + .005f), top * t - .02f, z + MathF.Sin(a) * (r + .005f)); }
                for (int k = 0; k < n; k++)
                {
                    float t = (k + R(s * 40 + k, 3)) / n; var p = Way(t); var o = P(p.X - x, 0, p.Z - z).Normalized(); var side = P(-o.Z, 0, o.X); if (k > 0 && !MeshData.Coarse) b.Limb(Way((k - 1f) / n), Way(k / (float)n), .0055f * (1.2f - t), .0050f * (1.2f - t), new Rgb(.120f, .090f, .062f, Mat.Bark), 4);
                    for (int j = 0; j < 3; j++) { int q = s * 400 + k * 5 + j; float size = (.032f + .022f * R(q, 4)) * (1.1f - .45f * t) * (MeshData.Coarse ? 1.8f : 1); var dir = (P(0, -.8f, 0) + side * ((R(q, 5) - .5f) * 2.2f) + o * .30f).Normalized(); Leaflet(b, p + side * ((R(q, 6) - .5f) * .050f) + P(0, (R(q, 7) - .4f) * .045f, 0) + o * (.004f + .014f * R(q, 8)), dir, (o + P(0, .35f, 0)).Normalized(), size, (R(q, 9) > .93f ? new Rgb(.300f, .190f, .075f) : new Rgb(.158f, .238f, .082f)) * (.65f + .75f * R(q, 10))); }
                }
            }
        }
        /// <summary>Eine Feldblume vom Fuß bis zum Kopf: Klatschmohn (0), Kornblume (1) oder Flockenblume (2). Stiel und Blätter sind grün, nur die Blüte trägt Farbe. dim gleicht aus, was der Stoff später aufhellt.</summary>
        public static void Wildflower(MeshData b, V3 foot, V3 head, float wide, int which, int seed, float dim = 1)
        {
            float R(int i) => MeshData.Hash(seed * 31 + which, i + 690); b.At(0, 0, 0); var up = P(0, 1, 0); float turn = R(0) * 6.283f, high = (head - foot).Length(); var green = (which == 0 ? new Rgb(.170f, .235f, .072f) : new Rgb(.200f, .250f, .125f)) * dim;
            // Der Stiel biegt sich unter der Last der Blüte und nimmt das Licht von oben wie das Gras; schmale Blätter stehen nach oben ab
            var knee = V3.Mix(foot, head, .6f) + P(R(1) - .5f, .10f, R(2) - .5f) * (high * .10f); void Stem(V3 p, V3 q, float w0, float w1, Rgb c, Rgb e) { for (int k = 0; k < 2; k++) { var s = P(MathF.Cos(turn + k * 1.57f), 0, MathF.Sin(turn + k * 1.57f)); b.Raw(p - s * w0, q - s * w1, q + s * w1, up, c, e, e); b.Raw(p - s * w0, q + s * w1, p + s * w0, up, c, e, c); } } Stem(foot, knee, .0050f, .0042f, green * .6f, green * .95f); Stem(knee, head, .0042f, .0034f, green * .95f, green * 1.15f);
            for (int k = 0; !MeshData.Coarse && k < 4; k++)
            {
                float a = turn + k * 2.2f, len = high * (.40f - .06f * k) * (.8f + .4f * R(k + 3)); V3 o = P(MathF.Cos(a), 0, MathF.Sin(a)), at = V3.Mix(foot, knee, .10f + .26f * k), way = (o + up * (.55f + .25f * k)).Normalized(), wing = P(-o.Z, 0, o.X) * (len * (which == 0 ? .13f : .065f)), mid = at + way * (len * .5f), tip = at + way * len - up * (len * .16f), n = (up + o * .3f).Normalized(); var c = green * (.75f + .3f * R(k + 8));
                b.Raw(at, mid - wing, tip, n, c * .7f, c, c * 1.15f); b.Raw(at, tip, mid + wing, n, c * .7f, c * 1.15f, c);
            }
            V3 Rim(float a, float q, float h) => head + P(MathF.Cos(a) * q, h, MathF.Sin(a) * q); float r = wide * .5f; if (which == 0)
            {
                // Vier breite, knittrige Blütenblätter, zwei außen und zwei innen, um eine dunkle Mitte
                var red = new Rgb(.600f, .034f, .016f) * dim; for (int k = 0; k < 4; k++)
                {
                    float a = turn + k * 1.5708f, l = k % 2 == 0 ? 1 : .88f, h = r * (k % 2 == 0 ? .34f : .62f); var n = (up - P(MathF.Cos(a), 0, MathF.Sin(a)) * .45f).Normalized(); V3 Edge(int j) => Rim(a + (j - 1.5f) * .62f, r * l * (j % 3 == 0 ? .84f : 1.04f), h * (.85f + .3f * R(k * 4 + j + 20)));
                    for (int j = 0; j < 3; j++) b.Raw(head, Edge(j), Edge(j + 1), n, red * .42f, red * (.86f + .28f * R(k * 4 + j + 40)), red * (.86f + .28f * R(k * 4 + j + 41)));
                }
            }
            else
            {
                var d = P(MathF.Cos(turn), 0, MathF.Sin(turn)); var hue = (which == 1 ? new Rgb(.074f, .094f, .310f, Mat.Herb) : new Rgb(.165f, .052f, .132f, Mat.Herb)) * dim; b.Spray(head - d * r, (d + up * .3f).Normalized(), P(-d.Z, 0, d.X), wide, wide, Flora.Plot(2 + (seed & 3) * .5f, 3.5f, .5f, .5f), _ => up, _ => hue);
            }
            // Blütenboden
            var eye = (which == 0 ? new Rgb(.030f, .026f, .024f) : which == 1 ? new Rgb(.080f, .034f, .200f) : new Rgb(.230f, .050f, .170f)) * dim; float e = r * (which == 0 ? .26f : .34f), y = r * (which == 0 ? .30f : .36f); for (int k = 0; k < 5; k++) b.Raw(head + up * (y + e * .5f), Rim(k * 1.2566f, e, y - e * .3f), Rim((k + 1) * 1.2566f, e, y - e * .3f), (up + P(MathF.Cos(k * 1.2566f + .63f), 0, MathF.Sin(k * 1.2566f + .63f)) * .5f).Normalized(), eye * 1.3f, eye * .8f, eye * .8f);
        }
        /// <summary>Feldblumen derselben Art in einem lockeren Grüppchen.</summary>
        public static MeshData Wildflowers(int which)
        {
            var b = new MeshData(); for (int i = 0; i < 5; i++) { float a = i * 2.4f + which, r = .03f + .025f * i, h = .15f + .10f * MeshData.Hash(i, 61 + which); var o = P(MathF.Cos(a), 0, MathF.Sin(a)); Wildflower(b, o * r - P(0, .02f, 0), o * (r * 1.3f) + P(0, h, 0), .040f + .010f * MeshData.Hash(i, 71 + which), which, i); } return b;
        }
        /// <summary>Wiesenblume am Boden: fünf Blütenblätter um ein gelbes Auge, darunter zwei Laubblätter.</summary>
        public static void Bloom(MeshData b, V3 at, float size, Rgb petal, int seed)
        {
            float R(int i) => MeshData.Hash(seed, i + 660); b.At(0, 0, 0); var head = at + P((R(1) - .5f) * size, size * (1.6f + R(2)), (R(3) - .5f) * size); b.Limb(at - P(0, .01f, 0), head, size * .10f, size * .07f, new Rgb(.150f, .205f, .075f), 3);
            for (int i = 0; i < 5; i++) { float a = i * 1.2566f + 6 * R(4); Leaflet(b, head, P(MathF.Cos(a), .22f, MathF.Sin(a)).Normalized(), P(0, 1, 0), size, petal * (.86f + .20f * R(5 + i))); } b.At(head.X, head.Y + size * .10f, head.Z).Blob(size * .24f, size * .16f, size * .24f, new Rgb(.62f, .42f, .06f), 0, 0, 6); b.At(0, 0, 0);
            for (int i = 0; i < 2; i++) { float a = i * 3.1f + 6 * R(9); Leaflet(b, at, P(MathF.Cos(a), .55f, MathF.Sin(a)).Normalized(), P(0, 1, 0), size * 1.5f, new Rgb(.150f, .215f, .078f) * (.8f + .4f * R(10 + i))); }
        }
        /// <summary>Grasbüschel: ein paar Halme, die nach allen Seiten überhängen.</summary>
        public static void Tuft(MeshData b, V3 at, float high, int n, int seed)
        {
            b.At(0, 0, 0); for (int i = 0; i < n; i++) { float R(int j) => MeshData.Hash(seed * 29 + i, j + 670); float a = R(1) * 6.283f, l = high * (.65f + .7f * R(2)); var dir = P(MathF.Cos(a) * (.25f + .5f * R(3)), 1, MathF.Sin(a) * (.25f + .5f * R(3))).Normalized(); var o = at + P(MathF.Cos(a) * high * .22f * R(4), -.01f, MathF.Sin(a) * high * .22f * R(4)); b.Blade(o, o + dir * (l * .55f), o + dir * l + P(MathF.Cos(a) * l * .22f, -l * .10f, MathF.Sin(a) * l * .22f), V3.Cross(dir, P(MathF.Cos(a), 0, MathF.Sin(a))).Normalized(), high * .055f, high * .045f, (P(0, 1, 0) + dir * .4f).Normalized(), Rgb.Mix(new Rgb(.170f, .235f, .078f), new Rgb(.330f, .310f, .125f), R(5) * R(5)) * (.8f + .4f * R(6))); }
        }
        /// <summary>Niedriger Rosenstock: Laub liegt wie Schindeln über einem dunklen Kern, dazwischen sitzen einzelne Blüten.</summary>
        public static void Bush(MeshData b, float x, float z, float r, int seed)
        {
            float R(int i, int j) => MeshData.Hash(seed * 37 + i, j + 120); bool rough = MeshData.Coarse; b.At(x, r * .40f, z, seed * 40).Blob(r * .80f, r * .62f, r * .78f, new Rgb(.040f, .060f, .024f), seed, .16f, 9); b.At(0, 0, 0); int n = rough ? 36 : 170;
            for (int i = 0; i < n; i++)
            {
                float h = 1 - (i + .5f) / n * 1.30f, a = i * 2.39996f, q = MathF.Sqrt(MathF.Max(0, 1 - h * h)), lump = .84f + .24f * R(i, 0) + .09f * MathF.Sin(a * 3 + seed) + .06f * MathF.Sin(h * 9 + a); var o = P(MathF.Cos(a) * q, h, MathF.Sin(a) * q); var at = P(x + o.X * r * lump, r * (.40f + o.Y * .74f * lump), z + o.Z * r * .95f * lump); if (at.Y < .004f) continue;
                var dir = (P(0, -.8f, 0) + o * (.55f + .8f * R(i, 1)) + P(R(i, 2) - .5f, .3f * R(i, 5), R(i, 3) - .5f) * 1.3f).Normalized(); var c = Rgb.Mix(new Rgb(.110f, .175f, .054f, Mat.Grass), new Rgb(.240f, .310f, .105f, Mat.Grass), R(i, 4) * (.45f + .55f * MathF.Max(0, h))); Leaflet(b, at, dir, o, (.036f + .020f * R(i, 6)) * (rough ? 1.9f : 1), c * (.80f + .45f * R(i, 7)));
            }
            for (int i = 0; i < 8; i++) { float a = i * 2.39996f + seed, h = .15f + .75f * R(i, 8), q = MathF.Sqrt(1 - h * h); var c = i % 3 == 0 ? new Rgb(.66f, .58f, .47f) : new Rgb(.58f, .17f, .20f); b.At(x + MathF.Cos(a) * q * r * .98f, r * (.42f + h * .74f), z + MathF.Sin(a) * q * r * .94f, 40 * i, 34 * MathF.Sin(a) * q).Lathe(6, c * (.85f + .3f * R(i, 9)), 1, 1, (0, 0), (.0155f, .005f), (.0150f, .013f), (.0070f, .011f), (0, .0155f)); }
            b.At(0, 0, 0);
        }
        /// <summary>Gestreifte Markise von der hohen Rückkante zur niedrigen Vorderkante: hängt zwischen den Pfosten durch, vorn fällt ein ausgebogter Rand herab.</summary>
        public static void Awning(MeshData b, float w, float yb, float zb, float yf, float zf, Rgb one, Rgb two, int stripes, int seed)
        {
            int per = 4; float[] rows = { 0, .2f, .4f, .6f, .8f, 1, 1.02f, 1.10f, 1.18f }; var p = new V3[rows.Length, stripes * (per + 1)]; float R(int i) => MeshData.Hash(seed, i);
            for (int k = 0; k < stripes * (per + 1); k++)
            {
                float f = k % (per + 1) / (float)per, u = (k / (per + 1) + f) / stripes, x = -w / 2 + w * u, belly = MathF.Sin(MathF.PI * u);
                for (int i = 0; i < rows.Length; i++)
                {
                    float v = MathF.Min(1, rows[i]), fall = rows[i] - 1, sag = .055f * belly * MathF.Sin(MathF.PI * MathF.Min(1, v * .92f)) + .030f * belly * v + .006f * MathF.Sin(u * 23 + v * 5 + seed) * v; var o = P(x, yb + (yf - yb) * v - sag, zb + (zf - zb) * v);
                    if (fall > 0) o += P(0, -(fall * .55f + (rows[i] > 1.15f ? .045f * MathF.Sin(MathF.PI * f) : 0)), .012f + .010f * MathF.Sin(u * 31 + seed) * fall * 6); p[i, k] = o;
                }
            }
            Rgb Dye(int i, int k) => (k / (per + 1) % 2 == 0 ? one : two) * ((i > 5 ? .86f : 1) * (.93f + .10f * R(k * 3 + i))); var up = P(0, zf - zb, yb - yf); b.At(0, 0, 0); var q = b.Pos.Count; b.Mantle(p, Dye, up, Along(p), .2f); b.Mantle(p, (i, k) => Dye(i, k) * .55f, up * -1, Along(p), .2f);
            foreach (var (y, z) in new[] { (yb, zb), (yf, zf) }) for (int i = 0; i < 6; i++) { float u0 = i / 6f, u1 = (i + 1) / 6f, d0 = z == zf ? .030f * MathF.Sin(MathF.PI * u0) : 0, d1 = z == zf ? .030f * MathF.Sin(MathF.PI * u1) : 0; b.Limb(P(-w / 2 + w * u0, y - d0 + .004f, z), P(-w / 2 + w * u1, y - d1 + .004f, z), .0085f, .0085f, Rope * .7f, 4); }
        }
        /// <summary>Gebundenes Heu: lockerer, runder Ballen mit zwei Stricken, aus dem Halme stehen.</summary>
        public static void Hay(MeshData b, float x, float y, float z, float yaw, float w = .42f)
        {
            int seed = (int)(x * 31 + y * 17 + z * 13 + yaw); float R(int i, int j) => MeshData.Hash(seed * 7 + i, j + 301); var hay = new Rgb(.450f, .385f, .250f, Mat.Straw); float h = w * .30f, a = yaw * MathF.PI / 180, ca = MathF.Cos(a), sa = MathF.Sin(a); V3 At(float lx, float ly, float lz) => P(x + lx * ca + lz * sa, y + ly, z - lx * sa + lz * ca);
            V3 Skin2(float u, float v) { float q = u * 6.28318f, e = v * 2 - 1, r = MathF.Pow(1 - MathF.Pow(MathF.Abs(e), 3.4f), 1 / 3.4f), tie = 1 - .10f * (MathF.Exp(-MathF.Pow((e - .42f) * 11, 2)) + MathF.Exp(-MathF.Pow((e + .42f) * 11, 2))), n = 1 + .07f * MathF.Sin(q * 3 + e * 5 + seed) + .05f * MathF.Sin(q * 7 - e * 9 + seed * 2); float c = MathF.Cos(q), s = MathF.Sin(q); return At(e * w * .52f, h + MathF.Sign(s) * MathF.Pow(MathF.Abs(s), .8f) * h * r * tie * n * (s < 0 ? .98f : 1.08f), -MathF.Sign(c) * MathF.Pow(MathF.Abs(c), .8f) * w * .37f * r * tie * n); }
            b.At(0, 0, 0); b.Hull(MeshData.Coarse ? 9 : 18, MeshData.Coarse ? 5 : 13, Skin2, (u, v) => hay * (.80f + .30f * R((int)(u * 18), (int)(v * 13))));
            foreach (float e in new[] { -.42f, .42f }) for (int i = 0; i < 10; i++) { float q0 = i / 10f, q1 = (i + 1) / 10f; V3 O(float q) { var o = Skin2(q, (e + 1) / 2); var m = At(e * w * .52f, h, 0); return m + (o - m) * 1.03f; } b.Limb(O(q0), O(q1), .0062f, .0062f, Rope * .62f, 4); }
            if (!MeshData.Coarse) for (int i = 0; i < 54; i++) { float u = R(i, 1), v = .03f + .94f * R(i, 2); var o = Skin2(u, v); var m = At((v * 2 - 1) * w * .40f, h, 0); var d = ((o - m).Normalized() + At(R(i, 3) - .5f, R(i, 4) - .5f, R(i, 5) - .5f) * 1.4f - At(0, 0, 0) * 1.4f).Normalized(); float l = .035f + .055f * R(i, 6); b.Blade(o - d * .012f, o + d * (l * .5f), o + d * l + P(0, -.012f, 0), V3.Cross(d, P(.3f, 1, .2f)).Normalized(), .0028f, .0026f, (d + P(0, 1, 0)).Normalized(), hay * (.9f + .6f * R(i, 7))); }
            b.At(0, 0, 0);
        }
        /// <summary>Viehtränke aus Bohlen auf zwei Lagern, mit dunklem Wasser gefüllt; x und z sind die Mitte, Länge entlang X.</summary>
        public static void Trough(MeshData b, float x, float z, float w, float h, float d, Rgb wood)
        {
            b.At(0, 0, 0); foreach (int q in new[] { -1, 1 }) { b.Beam(P(x - w / 2, h * .58f, z + q * (d / 2 - .012f)), P(x + w / 2, h * .58f, z + q * (d / 2 - .012f)), .030f, h * .78f, wood); b.Beam(P(x + q * (w / 2 - .06f), h * .58f, z - d / 2 + .02f), P(x + q * (w / 2 - .06f), h * .58f, z + d / 2 - .02f), .030f, h * .72f, wood * .9f); b.At(x + q * w * .34f, 0, z).Box(.06f, h * .26f, d * 1.12f, DarkWood); b.At(0, 0, 0); b.Beam(P(x + q * w * .34f, h * .30f, z - d / 2 - .015f), P(x + q * w * .34f, h * .30f, z + d / 2 + .015f), .05f, .035f, DarkWood); foreach (int e in new[] { -1, 1 }) b.Beam(P(x + q * w * .34f, h * .1f, z + e * (d / 2 + .014f)), P(x + q * w * .34f, h * 1.02f, z + e * (d / 2 + .014f)), .045f, .028f, DarkWood); }
            b.At(x, h * .24f, z).Box(w - .1f, h * .06f, d - .03f, wood * .5f); b.At(x, h * .80f, z).Box(w - .12f, .006f, d - .045f, new Rgb(.040f, .066f, .058f, Mat.Water)); b.At(0, 0, 0);
        }
        /// <summary>Senkrechte Bretter nebeneinander, etwa für Türblatt und Fensterladen: Maserung läuft der Länge nach, jedes Brett hat seinen eigenen Ton. L setzt den Ursprung in Wandkoordinaten, mid ist die Mitte.</summary>
        static void Boards(MeshData b, Func<float, float, float, MeshData> L, float mid, float foot, float z, float w, float h, float t, int n, Rgb c, int seed, Func<float, float> arch = null)
        {
            for (int i = 0; i < n; i++) { float u = mid - w / 2 + (i + .5f) * w / n, e = MeshData.Hash(seed + i, 91), high = arch == null ? h : h + arch(u); L(u, foot + .004f * e, z + .004f * (MeshData.Hash(seed + i, 92) - .5f)).Beam(P(0, 0, 0), P(0, high - .008f * MeshData.Hash(seed + i, 93), 0), w / n * .95f, t, c * (.82f + .30f * e)); }
        }
        /// <summary>Geranien im Blumenkasten: lockeres Laub, darüber kleine Blütenbälle. L setzt den Ursprung in Wandkoordinaten.</summary>
        static void Posy(MeshData b, Func<float, float, float, MeshData> L, float w, int seed)
        {
            float R(int i, int j) => MeshData.Hash(seed * 31 + i, j + 70);
            for (int i = 0; i < 15; i++)
            {
                float a = i * 2.39996f, q = .3f + .7f * R(i, 1); L((R(i, 0) - .5f) * w * .95f, -.012f, .098f + .03f * (R(i, 2) - .5f)); var o = P(MathF.Cos(a) * .042f * q, .022f + .030f * R(i, 3), .012f + MathF.Abs(MathF.Sin(a)) * .046f * q); var side = P(-MathF.Sin(a), .2f, MathF.Cos(a)).Normalized();
                b.Blade(P(0, 0, 0), o * .62f + P(0, .016f, 0), o + P(0, -.010f, .006f), side, .003f, .013f + .007f * R(i, 4), P(MathF.Cos(a) * .4f, 1, .5f).Normalized(), Rgb.Mix(new Rgb(.130f, .215f, .060f), new Rgb(.235f, .315f, .100f), R(i, 5)));
            }
            for (int i = 0; i < 9; i++) { var c = Rgb.Mix(new Rgb(.52f, .040f, .035f), new Rgb(.62f, .11f, .10f), R(i, 6)); L((R(i, 7) - .5f) * w * .90f, .018f + .030f * R(i, 8), .108f + .040f * (R(i, 9) - .4f)).Lathe(5, c * (.85f + .3f * R(i, 10)), 1, 1, (0, 0), (.0125f, .006f), (.0105f, .015f), (0, .019f)); }
        }
    }
}
