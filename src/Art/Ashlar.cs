using System;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>
    /// Bauteile der großen Steinbauten: Bögen, Fenster mit farbigem Glas, Kuppeln, Strebewerk, Türme und Zinnen.
    /// Flache Teile liegen in der Ebene Z = 0 der laufenden Gruppe und blicken nach +Z.
    /// </summary>
    static class Ashlar
    {
        static V3 P(float x, float y, float z) => new V3(x, y, z);
        public static readonly Rgb Gold = new Rgb(0xE6B948, Mat.Metal), Lead = new Rgb(0x94A0A6, Mat.Plaster), Patina = new Rgb(0x74AD98, Mat.Plaster), Slate = new Rgb(0x5B6674, Mat.Shingle), Marble = new Rgb(0xE9E2D2, Mat.Plaster), Bronze = new Rgb(0x7A6A48, Mat.Metal), Pool = new Rgb(0x3E6B78, Mat.Water);
        static readonly Rgb[] glass = { new Rgb(0x3A5F92, Mat.Glow), new Rgb(0x8E3A34, Mat.Glow), new Rgb(0xB08A44, Mat.Glow), new Rgb(0x43704E, Mat.Glow), new Rgb(0x5A4A82, Mat.Glow), new Rgb(0x4C7F92, Mat.Glow) };

        // ------------------------------------------------------------ Bögen
        /// <summary>Bogenlinie von links nach rechts über der Kämpferlinie: rund oder spitz.</summary>
        public static V3[] Arc(float w, bool pointed, int n = 4)
        {
            var o = new V3[n * 2 + 1]; for (int i = 0; i < o.Length; i++)
            {
                if (!pointed) { float a = MathF.PI * (1 - i / (n * 2f)); o[i] = P(MathF.Cos(a) * w / 2, MathF.Sin(a) * w / 2, 0); }
                else if (i <= n) { float a = MathF.PI - MathF.PI / 3 * i / n; o[i] = P(w / 2 + MathF.Cos(a) * w, MathF.Sin(a) * w, 0); }
                else { float a = MathF.PI / 3 * (n * 2 - i) / n; o[i] = P(-w / 2 + MathF.Cos(a) * w, MathF.Sin(a) * w, 0); }
            }
            return o;
        }
        public static float Rise(float w, bool pointed) => pointed ? w * .866f : w / 2;
        /// <summary>Fensteröffnung mit Gewände; lights Bahnen, stained = farbiges Glas.</summary>
        public static void Light(MeshData b, float x, float y, float z, float w, float h, bool pointed, Rgb trim, int lights = 2, bool stained = true, int seed = 0)
        {
            seed = (seed % 90 + 90) % 90; b.At(0, 0, 0); float s = MathF.Max(.02f, h - Rise(w, pointed)), t = MathF.Min(.05f, w * .16f); var arc = Arc(w, pointed, w < .16f ? 2 : 4); var o = P(x, y + s, z); var ins = P(x, y, z - 1); var plain = stained ? glass[0] : Dark; int rows = stained ? Math.Max(2, (int)(s / .16f)) : 1;
            void Pane(V3 a, V3 c, V3 d, V3 e, Rgb k) { b.Triangle(a, c, d, ins, k); b.Triangle(a, d, e, ins, k); }
            for (int i = 0; i < lights; i++) for (int j = 0; j < rows; j++) { float x0 = x - w / 2 + w * i / lights, x1 = x0 + w / lights, y0 = y + s * j / rows, y1 = y + s * (j + 1) / rows; Pane(P(x0, y0, z + .008f), P(x1, y0, z + .008f), P(x1, y1, z + .008f), P(x0, y1, z + .008f), stained ? glass[(i * 2 + j * 5 + seed + (int)(MeshData.Hash(seed + i, j) * 3)) % glass.Length] * (.62f + .3f * MeshData.Hash(i + seed, j + 9)) : Dark); }
            for (int i = 0; i + 1 < arc.Length; i++) b.Triangle(o + P(0, 0, .008f), o + arc[i] + P(0, 0, .008f), o + arc[i + 1] + P(0, 0, .008f), ins, stained ? glass[(i + seed) % glass.Length] * .75f : plain);
            foreach (int q in new[] { -1, 1 }) b.Beam(P(x + q * w / 2, y - t * .4f, z + t * .3f), P(x + q * w / 2, y + s, z + t * .3f), t, t * 1.5f, trim); for (int i = 0; i + 1 < arc.Length; i++) b.Beam(o + arc[i] + P(0, 0, t * .3f), o + arc[i + 1] + P(0, 0, t * .3f), t * 1.5f, t, trim); b.Beam(P(x - w / 2 - t * .6f, y - t * .3f, z + t * .5f), P(x + w / 2 + t * .6f, y - t * .3f, z + t * .5f), t * 2f, t * .8f, trim);
            if (!stained && lights < 2) return; for (int i = 1; i < lights; i++) b.Beam(P(x - w / 2 + w * i / lights, y, z + .012f), P(x - w / 2 + w * i / lights, y + s + Rise(w, pointed) * (1 - MathF.Abs(2f * i / lights - 1)) * .55f, z + .012f), t * .55f, t * .7f, trim);
            for (int j = 1; j < rows; j++) if (j % 2 == 0) b.Beam(P(x - w / 2, y + s * j / rows, z + .012f), P(x + w / 2, y + s * j / rows, z + .012f), t * .4f, t * .3f, Dark * 1.4f); if (w > .2f) Hoop(b, x, y + s + Rise(w, pointed) * .36f, z + .016f, w * .17f, t * .45f, trim, 8);
        }
        /// <summary>Stehender Ring in der Ebene der Wand.</summary>
        public static void Hoop(MeshData b, float x, float y, float z, float r, float t, Rgb c, int n = 12) { b.At(0, 0, 0); for (int i = 0; i < n; i++) { float a = i * MathF.PI * 2 / n, e = (i + 1) * MathF.PI * 2 / n; b.Beam(P(x + MathF.Cos(a) * r, y + MathF.Sin(a) * r, z), P(x + MathF.Cos(e) * r, y + MathF.Sin(e) * r, z), t * 1.4f, t, c); } }
        /// <summary>Fensterrose.</summary>
        public static void Rose(MeshData b, float x, float y, float z, float r, Rgb trim, int n = 12)
        {
            b.At(0, 0, 0); var ins = P(x, y, z - 1); V3 On(float a, float q) => P(x + MathF.Cos(a) * q, y + MathF.Sin(a) * q, z + .01f); for (int i = 0; i < n; i++)
            {
                float a = i * MathF.PI * 2 / n, e = (i + 1) * MathF.PI * 2 / n; b.Triangle(On(a, 0), On(a, r * .45f), On(e, r * .45f), ins, glass[(i * 2 + 1) % glass.Length] * .85f); b.Triangle(On(a, r * .45f), On(a, r), On(e, r), ins, glass[i % glass.Length] * .8f); b.Triangle(On(a, r * .45f), On(e, r), On(e, r * .45f), ins, glass[(i + 3) % glass.Length] * .8f);
                b.Beam(On(a, r * .2f), On(a, r), r * .055f, r * .055f, trim); if (r > .2f) Hoop(b, x + MathF.Cos((a + e) / 2) * r * .78f, y + MathF.Sin((a + e) / 2) * r * .78f, z + .012f, r * .15f, r * .035f, trim, 6);
            }
            Hoop(b, x, y, z + .02f, r, r * .11f, trim, 20); Hoop(b, x, y, z + .016f, r * .45f, r * .06f, trim, 12); Hoop(b, x, y, z + .016f, r * .18f, r * .06f, trim, 8);
        }
        /// <summary>Platte mit vier Ecken und der halben Dicke half nach beiden Seiten.</summary>
        public static void Panel(MeshData b, V3 p, V3 q, V3 r, V3 s, V3 half, Rgb c) => b.Slab(p - half, q - half, r - half, s - half, half.Length() * 2, (p + r) * .5f - half * 30, c, c);
        /// <summary>Offene Bogenreihe von x0 bis x1: Säulen, Bögen und das Mauerwerk darüber bis zur Höhe top.</summary>
        public static void Arcade(MeshData b, float x0, float x1, float y, float top, float z, int n, float deep, Rgb stone, Rgb shaft, bool pointed = false, float r = .035f, bool back = false)
        {
            float w = (x1 - x0) / n, open = w - r * 2.2f, rise = Rise(open, pointed), spring = MathF.Min(top - rise - .05f, y + (top - y) * .72f); var arc = Arc(open, pointed, 3); var half = P(0, 0, deep / 2); b.At(0, 0, 0);
            for (int i = 0; i <= n; i++) { float x = x0 + i * w; b.At(x, y, z).Lathe(8, shaft, 1, 1, (r * 1.5f, 0), (r * 1.5f, r * .7f), (r, r * 1.4f), (r * .92f, spring - y - r * 2.2f), (r * 1.6f, spring - y - r * .4f), (r * 1.6f, spring - y)); b.At(x, spring - .001f, z).Box(r * 2.4f, top - spring, deep * .98f, stone); }
            b.At(0, 0, 0); for (int i = 0; i < n; i++) { var o = P(x0 + (i + .5f) * w, spring, z); for (int k = 0; k + 1 < arc.Length; k++) { V3 p = o + arc[k], q = o + arc[k + 1]; Panel(b, p, q, P(q.X, top, z), P(p.X, top, z), half, stone); } if (back) b.At(o.X, y, z - deep * .4f).Box(open, top - y - .02f, .01f, Dark); b.At(0, 0, 0); }
        }

        // ------------------------------------------------------------ Körper
        /// <summary>Kantiger Turm- oder Dachkörper über einem Vieleck; r ist der Abstand der Seitenmitte von der Achse. Der Knick rot dreht ihn.</summary>
        public static void Prism(MeshData b, float x, float y, float z, int n, float rot, Rgb c, params (float r, float y)[] prof)
        {
            b.At(x, y, z, rot); float k = 1 / MathF.Cos(MathF.PI / n); for (int i = 0; i < n; i++)
            {
                float a = (i - .5f) * MathF.PI * 2 / n, e = (i + .5f) * MathF.PI * 2 / n, m = i * MathF.PI * 2 / n; V3 On(float q, float r, float h) => P(MathF.Sin(q) * r * k, h, MathF.Cos(q) * r * k);
                for (int j = 0; j + 1 < prof.Length; j++)
                {
                    var (r0, y0) = prof[j]; var (r1, y1) = prof[j + 1]; if (MathF.Abs(r1 - r0) + MathF.Abs(y1 - y0) < 1e-5f) continue; float dy = y1 - y0, dr = r1 - r0, mid = (r0 + r1) / 2; var ins = P(MathF.Sin(m) * (mid - dy), (y0 + y1) / 2 + dr, MathF.Cos(m) * (mid - dy));
                    var col = c * (.97f + .06f * MeshData.Hash(i, j + 3)); if (r0 > 1e-4f) b.Triangle(On(a, r0, y0), On(e, r0, y0), On(e, r1, y1), ins, col); if (r1 > 1e-4f) b.Triangle(On(a, r0, y0), On(e, r1, y1), On(a, r1, y1), ins, col);
                }
            }
            b.At(0, 0, 0);
        }
        /// <summary>Fiale: schlanker Pfeiler mit Giebelchen, Helm und Kreuzblume.</summary>
        public static void Pinnacle(MeshData b, float x, float y, float z, float w, float h, Rgb c, Rgb? tip = null)
        {
            Prism(b, x, y, z, 4, 0, c, (w / 2, 0), (w / 2, h * .42f), (w * .64f, h * .45f), (w * .64f, h * .49f), (w * .4f, h * .52f), (.004f, h)); if (h > .3f) for (int i = 0; i < 4; i++) foreach (float t in new[] { .2f, .5f }) { float a = (i + .5f) * MathF.PI / 2, r = w * .56f * (1 - t); b.At(x + MathF.Sin(a) * r, y + h * (.52f + .48f * t), z + MathF.Cos(a) * r).Blob(w * .09f, w * .09f, w * .09f, c * 1.05f, i, 0, 5); }
            b.At(x, y + h, z).Blob(w * .15f, w * .17f, w * .15f, tip ?? c, 0, 0, 6); b.At(0, 0, 0);
        }
        /// <summary>Helm mit Graten und Krabben, darauf ein Knauf mit Kreuz.</summary>
        public static void Spire(MeshData b, float x, float y, float z, int n, float r, float h, Rgb c, Rgb rib, float cross = .22f)
        {
            Prism(b, x, y, z, n, 0, c, (r * 1.08f, -.02f), (r * 1.08f, .02f), (r * .62f, h * .36f), (r * .3f, h * .68f), (.004f, h)); float k = 1 / MathF.Cos(MathF.PI / n); (float, float)[] line = { (r * 1.08f, .02f), (r * .62f, h * .36f), (r * .3f, h * .68f), (.004f, h) };
            for (int i = 0; i < n; i++) { float a = (i + .5f) * MathF.PI * 2 / n; V3 On((float r, float y) q) => P(x + MathF.Sin(a) * q.r * k, y + q.y, z + MathF.Cos(a) * q.r * k); for (int j = 0; j < 3; j++) { b.At(0, 0, 0).Limb(On(line[j]), On(line[j + 1]), .014f, .012f, rib, 4); if (r > .12f) for (int q = 0; q < 2; q++) { var p = V3.Mix(On(line[j]), On(line[j + 1]), .3f + .45f * q); b.At(p.X, p.Y, p.Z).Blob(.022f, .022f, .022f, rib, 0, 0, 5); } } }
            b.At(x, y + h, z).Blob(.035f, .035f, .035f, Gold, 0, 0, 8); if (cross > 0) Cross(b, x, y + h + .02f, z, cross); b.At(0, 0, 0);
        }
        public static void Cross(MeshData b, float x, float y, float z, float h, bool alongX = true) { b.At(0, 0, 0).Beam(P(x, y, z), P(x, y + h, z), h * .09f, h * .09f, Gold); var s = alongX ? P(h * .27f, 0, 0) : P(0, 0, h * .27f); b.Beam(P(x, y + h * .68f, z) - s, P(x, y + h * .68f, z) + s, h * .09f, h * .09f, Gold); }
        /// <summary>Kuppel über einem Kreis mit Rippen; h ist ihre Höhe.</summary>
        public static void Dome(MeshData b, float x, float y, float z, float r, float h, Rgb c, int ribs = 0, bool finial = true)
        {
            var prof = new (float, float)[9]; for (int i = 0; i < 9; i++) { float a = i * MathF.PI / 16; prof[i] = (MathF.Cos(a) * r, MathF.Sin(a) * h); } prof[8].Item1 = 0; b.At(x, y, z).Lathe(r > .6f ? 32 : r > .25f ? 20 : 12, c, 1, 1, prof);
            for (int i = 0; i < ribs; i++) { float q = i * MathF.PI * 2 / ribs; for (int j = 0; j < 7; j++) { V3 On(int k) { float a = k * MathF.PI / 16; return P(x + MathF.Cos(q) * MathF.Cos(a) * r, y + MathF.Sin(a) * h, z + MathF.Sin(q) * MathF.Cos(a) * r); } b.At(0, 0, 0).Beam(On(j), On(j + 1), .022f * (1 - j * .09f), .02f, c * .82f); } }
            if (finial) { b.At(x, y + h - .01f, z).Lathe(8, Gold, 1, 1, (r * .07f, 0), (r * .05f, r * .04f), (r * .02f, r * .06f), (r * .05f, r * .11f), (r * .02f, r * .16f), (0, r * .17f)); } b.At(0, 0, 0);
        }
        /// <summary>Strebebogen von der Pfeilerspitze p zur Wand q: oben gerade, unten im Viertelkreis.</summary>
        public static void Flyer(MeshData b, V3 p, V3 q, float w, Rgb c)
        {
            b.At(0, 0, 0); var side = V3.Cross(q - p, P(0, 1, 0)).Normalized() * (w / 2); float drop = .3f; V3 Low(float t) { float u = 1 - t; var o = V3.Mix(p, q, t); o.Y = p.Y - drop + (q.Y - p.Y + drop - .07f) * MathF.Sqrt(MathF.Max(0, 1 - u * u)); return o; } V3 Up(float t) => V3.Mix(p, q, t);
            for (int i = 0; i < 5; i++) { float t = i / 5f, u = (i + 1) / 5f; Panel(b, Low(t), Low(u), Up(u), Up(t), side, c); } b.Beam(p + P(0, .015f, 0), q + P(0, .015f, 0), w * 1.35f, .035f, c * 1.06f);
        }
        /// <summary>Steildach in Lagen mit Muster aus farbigen Ziegeln; First entlang Z wie Kit.Roof.</summary>
        public static void Patterned(MeshData b, float w, float d, float y, float h, float over, int rows, int cols, Func<int, int, Rgb> tint, Rgb edge)
        {
            float slope = h / (w / 2), ex = w / 2 + over, ey = y - over * slope, z = d / 2 + over * .6f; var ins = P(0, y - 2, 0); b.At(0, 0, 0);
            foreach (int s in new[] { -1, 1 })
            {
                b.Slab(P(s * ex, ey, -z), P(0, y + h, -z), P(0, y + h, z), P(s * ex, ey, z), .02f, ins, edge, edge); for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++)
                    {
                        float a = i / (float)rows, c = MathF.Min(1, (i + 1.1f) / rows), z0 = -z + 2 * z * j / cols, z1 = -z + 2 * z * (j + 1) / cols; V3 On(float t, float q, float up) => P(s * ex * (1 - t), ey + (y + h - ey) * t + up, q);
                        b.Slab(On(a, z0, .035f), On(c, z0, .018f), On(c, z1, .018f), On(a, z1, .035f), .016f, ins, tint(i, j), tint(i, j) * .7f);
                    }
                foreach (int q in new[] { -1, 1 }) b.Beam(P(s * ex, ey + .03f, q * z), P(0, y + h + .05f, q * z), .05f, .07f, edge);
            }
            b.Limb(P(0, y + h + .055f, -z), P(0, y + h + .055f, z), .035f, .035f, edge, 6);
        }

        // ------------------------------------------------------------ Wehrbau und Hof
        /// <summary>Zinnenkranz entlang einer Strecke.</summary>
        public static void Crenel(MeshData b, V3 p, V3 q, Rgb c, float w = .13f, float h = .16f, float t = .1f)
        {
            var d = q - p; float len = d.Length(), yaw = MathF.Atan2(d.X, d.Z) * 57.2958f + 90; int n = Math.Max(1, (int)MathF.Round(len / (w * 1.75f))); b.At(0, 0, 0).Beam(p + P(0, h * .18f, 0), q + P(0, h * .18f, 0), t, h * .4f, c); for (int i = 0; i < n; i++) { var o = V3.Mix(p, q, (i + .5f) / n); b.At(o.X, o.Y + h * .3f, o.Z, yaw).Box(len / n * .58f, h * .7f, t, c * (1 + .06f * (i % 2))); b.At(o.X, o.Y + h, o.Z, yaw).Box(len / n * .64f, h * .1f, t * 1.2f, c * 1.1f); } b.At(0, 0, 0);
        }
        public static void CrenelRing(MeshData b, float x, float y, float z, float r, int n, Rgb c, float h = .15f, float t = .09f)
        {
            b.At(x, y, z).Lathe(Math.Max(12, n * 2), c, 1, 1, (r - t, 0), (r, 0), (r, h * .4f), (r - t, h * .4f), (r - t, 0)); for (int i = 0; i < n; i++) { float a = i * MathF.PI * 2 / n; b.At(x + MathF.Sin(a) * (r - t / 2), y + h * .3f, z + MathF.Cos(a) * (r - t / 2), a * 57.2958f).Box(MathF.PI * 2 * r / n * .56f, h * .75f, t, c * (1 + .06f * (i % 2))); } b.At(0, 0, 0);
        }
        /// <summary>Kragsteine unter einem Wehrgang.</summary>
        public static void Corbels(MeshData b, float x, float y, float z, float r, int n, Rgb c, float s = .07f) { for (int i = 0; i < n; i++) { float a = i * MathF.PI * 2 / n; b.At(x + MathF.Sin(a) * r, y, z + MathF.Cos(a) * r, a * 57.2958f).Box(s * .6f, s * 1.5f, s, c); } b.At(0, 0, 0); }
        /// <summary>Laubbaum für Höfe und Gärten.</summary>
        public static void Tree(MeshData b, float x, float y, float z, float s, int seed, Rgb? leaf = null)
        {
            var g = leaf ?? new Rgb(0x5F8A3E, Mat.Grass); b.At(0, 0, 0).Limb(P(x, y - .03f, z), P(x + .02f * s, y + .42f * s, z), .05f * s, .035f * s, new Rgb(0x6A5038, Mat.Bark), 6); for (int i = 0; i < 6; i++) { float a = i * 1.26f + seed, r = i == 5 ? 0 : .19f * s; b.At(x + MathF.Cos(a) * r, y + (i == 5 ? .82f : .58f + .1f * MeshData.Hash(seed, i)) * s, z + MathF.Sin(a) * r).Blob(.2f * s, .18f * s, .2f * s, g * (.86f + .22f * MeshData.Hash(seed, i + 8)), seed + i, .2f, 9); } b.At(0, 0, 0);
        }
        /// <summary>Schlanke Zypresse.</summary>
        public static void Cypress(MeshData b, float x, float z, float h, int seed) { b.At(x, 0, z).Cone(.025f, .02f, h * .2f, 5, new Rgb(0x6A5038, Mat.Bark)); b.At(x, h * .55f, z, seed * 40).Blob(h * .13f, h * .47f, h * .13f, new Rgb(0x3F6438, Mat.Grass), seed, .1f, 9); b.At(0, 0, 0); }
        public static void Well(MeshData b, float x, float z, float r, Rgb stone, Rgb wood, Rgb roof)
        {
            for (int i = 0; i < 10; i++) { float a = i * .628f; b.At(x + MathF.Sin(a) * r, 0, z + MathF.Cos(a) * r, a * 57.3f).Block(r * .62f, r * 1.1f, r * .4f, stone, i, .1f); } b.At(x, r * .55f, z).Cone(r * .8f, r * .8f, .004f, 12, Pool); foreach (int q in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(x + q * r * 1.05f, 0, z), P(x + q * r * 1.05f, r * 3.4f, z), .035f, .035f, wood); b.Limb(P(x - r * 1.05f, r * 2.6f, z), P(x + r * 1.05f, r * 2.6f, z), .022f, .022f, wood, 6);
            Prism(b, x, r * 3.3f, z, 4, 0, roof, (r * 1.5f, 0), (r * 1.5f, .02f), (.01f, r * 1.4f));
        }
        /// <summary>Kleines Steinhaus mit Satteldach; Ursprung Mitte Boden, Tür nach +Z.</summary>
        public static void Cottage(MeshData b, float x, float y, float z, float yaw, float s, Rgb wall, Rgb roof, int seed)
        {
            b.Group(x, y, z, yaw); float w = .3f * s, d = .36f * s, h = (.24f + .08f * MeshData.Hash(seed, 1)) * s, rh = .2f * s; b.At(0, -.15f, 0).Box(w, h + .15f, d, wall); var ins = P(0, h - 1, 0); b.At(0, 0, 0); foreach (int q in new[] { -1, 1 }) { b.Triangle(P(-w / 2, h, q * d / 2), P(w / 2, h, q * d / 2), P(0, h + rh, q * d / 2), P(0, h, 0), wall * .96f); b.Slab(P(q * w * .62f, h - rh * .24f, -d * .56f), P(0, h + rh, -d * .56f), P(0, h + rh, d * .56f), P(q * w * .62f, h - rh * .24f, d * .56f), .025f * s, ins, roof * (.94f + .12f * MeshData.Hash(seed, 2)), roof * .7f); }
            b.At(0, 0, d / 2).Box(w * .28f, h * .62f, .02f, DarkWood); foreach (int q in new[] { -1, 1 }) { b.At(q * w / 2, h * .42f, d * .12f).Box(.015f, h * .3f, d * .2f, Glow); b.At(q * w * .28f, h * .55f, d / 2).Box(w * .16f, h * .24f, .012f, Glow); } b.At(w * .2f, h + rh * .3f, -d * .25f).Box(.06f * s, rh * 1.1f, .06f * s, Rock * .8f); b.Group();
        }
    }
}
