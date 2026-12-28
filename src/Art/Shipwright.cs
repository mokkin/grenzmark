using System;
using System.Collections.Generic;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Handwerk der Schiffbauer: Plankengänge mit Nieten, Decks aus geraden Dielen, Rundhölzer mit Tauwicklungen, Riemenblätter, Gräting und Baldachin.</summary>
    public static partial class Models
    {
        /// <summary>Kreidegrund und Ockeranstrich auf Holz: matt, die Maserung scheint nur noch schwach durch.</summary>
        static readonly Rgb Chalk = new Rgb(.540f, .500f, .405f, Mat.Leather), Ochre = new Rgb(.440f, .285f, .085f, Mat.Leather);
        /// <summary>Anstrich in Spielerfarbe, stumpfer als gefärbtes Tuch.</summary>
        static Rgb Painted(Rgb team) => team.As(Mat.Leather) * .80f;

        /// <summary>Lage der Maserung längs der ersten Zählung des Gitters; lay wählt einen anderen Ausschnitt.</summary>
        static Func<int, int, (float, float)> Grain(V3[,] p, float lay)
        {
            int a = p.GetLength(0), c = p.GetLength(1); var u = new float[a, c]; var v = new float[a, c];
            for (int i = 0; i < a; i++) for (int k = 0; k < c; k++) { u[i, k] = i > 0 ? u[i - 1, k] + (p[i, k] - p[i - 1, k]).Length() : lay; v[i, k] = k > 0 ? v[i, k - 1] + (p[i, k] - p[i, k - 1]).Length() : lay * 2.7f; }
            return (i, k) => (u[i, k], v[i, k]);
        }
        /// <summary>
        /// Ein Gang aus mehreren Planken: at(u, v) läuft mit v von der Unterkante (0) zur Oberkante (1). lap: Die Oberkante verschwindet unter dem nächsten Gang und liegt im Schatten.
        /// </summary>
        static void Planking(MeshData b, Func<float, float, V3> at, Func<V3, Rgb> dye, V3 facing, int seed, int pieces, bool lap)
        {
            float R(int i) => MeshData.Hash(seed, i + 900); float Cut(int i) => i <= 0 ? 0 : i >= pieces ? 1 : (i + (R(0) - .5f) * .9f) / pieces; var v = lap ? new[] { 0, .80f, 1 } : new[] { 0, 1f };
            for (int k = 0; k < pieces; k++)
            {
                float a = Cut(k), e = Cut(k + 1), tone = .84f + .30f * R(k + 10); int n = Math.Max(2, (int)MathF.Round((e - a) * 22)); var p = new V3[n + 1, v.Length]; for (int i = 0; i <= n; i++) for (int j = 0; j < v.Length; j++) p[i, j] = at(a + (e - a) * i / n, v[j]);
                b.Mantle(p, (i, j) => dye(p[i, j]) * (tone * (lap ? j == 2 ? .46f : j == 0 ? 1.08f : 1 : j == 0 ? .70f : 1.04f)), facing, Grain(p, R(k + 20) * 3));
            }
        }
        /// <summary>Nietköpfe entlang einer Linie, side zeigt nach außen.</summary>
        static void Rivets(MeshData b, Func<float, V3> at, V3 side, int n, float r, Rgb c)
        {
            for (int i = 0; i < n; i++) { var p = at((i + .5f) / n) + side * .0025f; V3 x = P(0, 0, r), y = P(0, r, 0); b.Shake(new[] { p - x, p - y, p + x, p + y }, new[] { (0f, 0f), (.01f, 0f), (.01f, .01f), (0f, .01f) }, side, c, 0); }
        }

        /// <summary>Außenhaut in Klinkerbauweise: Jeder Gang liegt mit der Unterkante über dem nächsttieferen und ist dort vernietet, unter Wasser ist sie geteert.</summary>
        static void Strakes(MeshData b, Lines l, int rows, Rgb wood, Func<int, Rgb?> paint = null, float end = 1)
        {
            bool fine = !MeshData.Coarse; if (!fine) rows = Math.Min(rows, 5); b.Weigh = null; b.Bone = Spars.Hull; b.At(0, 0, 0); wood = wood.As(Mat.Timber);
            foreach (int s in Sides) for (int j = 0; j < rows; j++)
                {
                    float t0 = j / (float)rows, t1 = (j + 1f) / rows; var c = paint?.Invoke(j) ?? wood * (.92f + .14f * MeshData.Hash(j * 5 + s, rows)); if (c.M == Mat.Planks) c = c.As(Mat.Timber); var tar = Pitch.As(c.M);
                    V3 At(float u, float v) => l.At(u * end, t0 + (t1 - t0) * v, s) + P(s * .014f * (1 - v), -.004f * (1 - v), 0); Rgb Dye(V3 p) { float dry = Step(-.01f, .05f, p.Y); return c.Team ? dry < .5f ? tar : c : Rgb.Mix(tar, c, dry); }
                    if (!fine) { b.Shell(20, 1, At, (u, v) => Dye(At(u, v)) * (1.06f - .26f * v), s > 0); continue; }
                    Planking(b, At, Dye, P(s, -.15f, 0), j * 7 + s + rows * 31, 4, true); if (At(.5f, 0).Y > -.02f) Rivets(b, u => At(.03f + .94f * u, .10f), P(s, 0, 0), (int)(l.Length / .085f), .0050f, new Rgb(.075f, .062f, .052f));
                }
        }
        /// <summary>Innenseite der Bordwand vom Deck bis zum Dollbord, dazu Spanten.</summary>
        static void Inside(MeshData b, Lines l, float deck, Rgb wood, int ribs, float u0 = .006f, float u1 = .994f)
        {
            b.At(0, 0, 0); wood = wood.As(Mat.Timber); int rows = Math.Max(2, (int)MathF.Round((l.Free - deck) / .075f)); foreach (int s in Sides)
            {
                V3 At(float u, float v) { float q = u0 + (u1 - u0) * u, t = l.T(q, deck); var p = l.At(q, t + (1 - t) * v, s); return P(p.X - s * MathF.Min(.018f, MathF.Abs(p.X) * .5f), p.Y, p.Z); }
                if (MeshData.Coarse) { b.Shell(18, 2, At, (u, v) => wood * (.55f + .3f * v), s < 0); continue; }
                for (int j = 0; j < rows; j++) { float v0 = j / (float)rows, dv = 1f / rows; Planking(b, (u, v) => At(u, v0 + dv * v), p => wood * (.58f + .24f * v0), P(-s, .1f, 0), j * 11 + s + rows * 17, 3, false); }
                for (int i = 0; i < ribs; i++) { float q = u0 + .04f + (u1 - u0 - .08f) * (i + .5f) / ribs; V3 p = l.Side(q, deck, s), h = l.At(q, .985f, s); if (MathF.Abs(p.X) > .06f) b.Beam(p - P(s * .024f, 0, 0), h - P(s * .022f, 0, 0), .03f, .022f, wood * (.70f + .16f * MeshData.Hash(i, 77 + s))); }
            }
        }
        /// <summary>Schneidet eine gewölbte Fläche quer zur Schiffslänge: übrig bleibt das Stück zwischen lo und hi.</summary>
        static List<V3> Between(List<V3> p, float lo, float hi)
        {
            foreach (int side in Sides)
            {
                float at = side < 0 ? lo : hi; var o = new List<V3>(); bool In(V3 q) => side < 0 ? q.Z >= at : q.Z <= at;
                for (int i = 0; i < p.Count; i++) { V3 a = p[i], c = p[(i + 1) % p.Count]; if (In(a)) o.Add(a); if (In(a) != In(c)) o.Add(V3.Mix(a, c, (at - a.Z) / (c.Z - a.Z))); }
                p = o;
            }
            return p;
        }
        /// <summary>Deck aus geraden Dielen, an der Bordwand zugeschnitten, mit versetzten Stößen, Nägeln und Fugen.</summary>
        static void Deck(MeshData b, Lines l, float y, float u0, float u1, Rgb wood, float inset = .985f)
        {
            bool fine = !MeshData.Coarse; const int n = 40; const float gap = .0038f; wood = wood.As(Mat.Timber); var z = new float[n + 1]; var h = new float[n + 1]; float most = .01f; for (int i = 0; i <= n; i++) { var p = l.Side(u0 + (u1 - u0) * i / n, y, 1); z[i] = p.Z; h[i] = p.X * inset; most = MathF.Max(most, h[i]); }
            float High(float x) => y + .012f * (1 - x * x / (most * most)); b.At(0, 0, 0).Shell(12, fine ? 2 : 6, (u, v) => { float x = 2 * v - 1; var p = l.Side(u0 + (u1 - u0) * u, y, 1); return P(p.X * inset * x, (fine ? y - .012f : y) + .012f * (1 - x * x), p.Z); }, (u, v) => fine ? new Rgb(.070f, .053f, .038f, Mat.Timber) : wood * (.84f + .16f * MeshData.Hash((int)(v * 6 + .5f), (int)(u * 3) + 7))); if (!fine) return;
            int m = Math.Max(3, (int)MathF.Round(most / .066f)); float wide = most / m; for (int j = 0; j < m; j++)
            {
                float x0 = j * wide + gap / 2, x1 = (j + 1) * wide - gap / 2; var shape = new List<V3>(); void Mark(float x, float q) => shape.Add(P(x, 0, q));
                if (h[0] > x0) Mark(x0, z[0]); for (int i = 0; i <= n; i++)
                {
                    if (i > 0) foreach (float x in h[i] > h[i - 1] ? new[] { x0, x1 } : new[] { x1, x0 }) if ((h[i - 1] - x) * (h[i] - x) < 0) Mark(x, z[i - 1] + (z[i] - z[i - 1]) * (x - h[i - 1]) / (h[i] - h[i - 1]));
                    if (h[i] > x0 && h[i] < x1) Mark(h[i], z[i]); else if (h[i] >= x1 && (i == 0 || i == n)) Mark(x1, z[i]);
                }
                if (h[n] > x0) Mark(x0, z[n]);
                foreach (int s in Sides)
                {
                    float R(int i) => MeshData.Hash(j * 13 + (s > 0 ? 7 : 0), i + 940); const int parts = 3; float Joint(int i) => i <= 0 ? z[0] - 1 : i >= parts ? z[n] + 1 : z[0] + (z[n] - z[0]) * (i + (R(0) - .5f) * .8f) / parts; for (int k = 0; k < parts; k++)
                    {
                        float lo = Joint(k), hi = Joint(k + 1) - .004f; var q = Between(shape, lo, hi); if (q.Count < 3) continue; var at = new V3[q.Count]; var uv = new (float, float)[q.Count]; float tone = .80f + .36f * R(k + 1), mid = (x0 + x1) / 2; for (int i = 0; i < at.Length; i++) { at[i] = P(s * q[i].X, High(q[i].X), q[i].Z); uv[i] = (q[i].Z, q[i].X); }
                        int from = b.Pos.Count; b.Shake(at, uv, P(s * .024f * mid / (most * most), 1, 0).Normalized(), wood * tone, R(k + 5) * 4); for (int i = from; i < b.Pos.Count; i++) { float x = MathF.Abs(b.Pos[i].X), w = 0; for (int a = 1; a <= n; a++) if (b.Pos[i].Z <= z[a] + 1e-4f) { w = h[a - 1] + (h[a] - h[a - 1]) * Math.Clamp((b.Pos[i].Z - z[a - 1]) / MathF.Max(1e-5f, z[a] - z[a - 1]), 0, 1); break; } if (w - x < .008f) b.Col[i] = b.Col[i] * .66f; }
                        foreach (float e in new[] { lo + .022f, hi - .022f }) if (e > z[0] + .12f && e < z[n] - .12f) foreach (float d in new[] { .28f, .72f }) { float x = x0 + (x1 - x0) * d; var c = P(s * x, High(x) + .0016f, e); const float r = .0042f; b.Shake(new[] { c + P(-r, 0, 0), c + P(0, 0, r), c + P(r, 0, 0), c + P(0, 0, -r) }, new[] { (0f, 0f), (.01f, 0f), (.01f, .01f), (0f, .01f) }, P(0, 1, 0), new Rgb(.055f, .048f, .042f), 0); }
                    }
                }
            }
        }
        /// <summary>Leiste entlang der Bordwand: Dollbord (t = 1, liegt obenauf), Barghölzer und Scheuerleiste (stehen nach außen vor).</summary>
        static void Rail(MeshData b, Lines l, float w, float h, Rgb c, float t = 1, float off = 0, float u0 = 0, float u1 = 1)
        {
            int n = MeshData.Coarse ? 7 : 20; bool top = t > .99f; b.At(0, 0, 0); c = c.M == Mat.Planks ? c.As(Mat.Timber) : c; foreach (int s in Sides)
            {
                var p = new V3[n + 1]; var up = new V3[n + 1]; for (int i = 0; i <= n; i++) { p[i] = l.At(u0 + (u1 - u0) * i / n, t, s) + (top ? P(s * off, -h / 2, 0) : P(s * (off - w / 2), 0, 0)); up[i] = top ? P(0, 1, 0) : P(s, 0, 0); }
                b.Band(p, up, top ? w : h, top ? h : w, c);
            }
        }

        /// <summary>Ruderbank aus zwei Bohlen quer durchs Schiff, in der Mitte von einem Pfosten gestützt. y ist die Unterkante.</summary>
        static void Thwart(MeshData b, float y, float z, float half, float w, Rgb c)
        {
            if (MeshData.Coarse) { b.At(0, y, z).Box(half * 2, .02f, w, c); b.At(0, 0, 0); return; }
            b.At(0, 0, 0); foreach (int s in Sides) b.Beam(P(-half, y + .010f, z + s * w * .255f), P(half, y + .010f, z + s * w * .255f), w * .48f, .020f, c * (s > 0 ? 1.05f : .92f)); b.Beam(P(0, y - .072f, z), P(0, y, z), .030f, .030f, c * .66f);
        }

        // ------------------------------------------------------------ Schnitzwerk
        /// <summary>Rundet einen Schlauch aus wenigen Stützringen: sub Zwischenringe je Abschnitt auf einer glatten Kurve.</summary>
        static (V3 p, float a, float b)[] Rounded((V3 p, float a, float b)[] r, int sub)
        {
            int m = r.Length; if (MeshData.Coarse || sub < 2 || m < 3) return r; var o = new (V3 p, float a, float b)[(m - 1) * sub + 1]; for (int i = 0; i < o.Length; i++)
            {
                int k = Math.Min(i / sub, m - 2); float t = i / (float)sub - k, u = t * t, w = u * t, w0 = -.5f * t + u - .5f * w, w1 = 1 - 2.5f * u + 1.5f * w, w2 = .5f * t + 2 * u - 1.5f * w, w3 = -.5f * u + .5f * w; var q0 = r[Math.Max(0, k - 1)]; var q1 = r[k]; var q2 = r[k + 1]; var q3 = r[Math.Min(m - 1, k + 2)];
                o[i] = (q0.p * w0 + q1.p * w1 + q2.p * w2 + q3.p * w3, MathF.Max(.0005f, q0.a * w0 + q1.a * w1 + q2.a * w2 + q3.a * w3), MathF.Max(.0005f, q0.b * w0 + q1.b * w1 + q2.b * w2 + q3.b * w3));
            }
            return o;
        }
        static void Carved(MeshData b, Rgb c, int n, int sub, params (V3 p, float a, float b)[] r) => b.At(0, 0, 0).Tube(c, n, Rounded(r, sub));
        /// <summary>Schnitt durch einen Schlauch an der Stelle t (0 bis 1): Mitte, Halbmesser, Richtung längs, quer und hoch.</summary>
        static (V3 p, float a, float b, V3 along, V3 side, V3 up) Slice((V3 p, float a, float b)[] r, float t)
        {
            float x = Math.Clamp(t, 0, 1) * (r.Length - 1); int i = Math.Min((int)x, r.Length - 2); float f = x - i; var q = r[i]; var e = r[i + 1]; V3 Way(int k) => ((k + 1 < r.Length ? r[k + 1].p : r[k].p) - (k > 0 ? r[k - 1].p : r[k].p)).Normalized(); var al = V3.Mix(Way(i), Way(i + 1), f).Normalized(); var s = (P(1, 0, 0) - al * al.X).Normalized(); return (V3.Mix(q.p, e.p, f), q.a + (e.a - q.a) * f, q.b + (e.b - q.b) * f, al, s, V3.Cross(al, s));
        }
        /// <summary>Dreieck mit eigener Normale und Farbe je Ecke; der Umlaufsinn folgt den Normalen. Lage ohne Umrechnung.</summary>
        static void Facet(MeshData b, (V3 p, V3 n, Rgb c) x, (V3 p, V3 n, Rgb c) y, (V3 p, V3 n, Rgb c) z)
        {
            if (V3.Dot(V3.Cross(y.p - x.p, z.p - x.p), x.n + y.n + z.n) < 0) { var q = y; y = z; z = q; } foreach (var q in new[] { x, y, z }) b.Set(q.p, q.n, q.c, (q.p.Z, q.p.Y), b.Bone, b.Bone, 0);
        }
        /// <summary>Überlappende Schuppen auf einem Schlauch: Reihe für Reihe, jede zweite versetzt, die Spitzen zeigen zu seinem Anfang.</summary>
        static void Scaly(MeshData b, (V3 p, float a, float b)[] r, float t0, float t1, int rows, int around, Func<int, int, Rgb> dye)
        {
            if (MeshData.Coarse) return; float len = 0; for (int i = 1; i < r.Length; i++) len += (r[i].p - r[i - 1].p).Length(); float pitch = len * (t1 - t0) / rows, hw = MathF.PI / around * 1.05f; for (int j = 0; j < rows; j++)
            {
                var q = Slice(r, t0 + (t1 - t0) * (j + .5f) / rows); for (int k = 0; k < around; k++)
                {
                    float w = MathF.PI * 2 * (k + .5f * (j % 2)) / around; var c = dye(j, k); (V3, V3, Rgb) At(float a, float d, float lift, float lean, float tone) { V3 n = (q.side * (MathF.Cos(w + a) * q.b) + q.up * (MathF.Sin(w + a) * q.a)).Normalized(); return (q.p + q.along * (d * pitch) + q.side * (MathF.Cos(w + a) * q.a) + q.up * (MathF.Sin(w + a) * q.b) + n * lift, (n - q.along * lean + (q.side * -MathF.Sin(w) + q.up * MathF.Cos(w)) * (a / hw * .5f)).Normalized(), c * tone); }
                    var mid = At(0, .05f, .0062f, 0, 1.10f); var rim = new[] { At(hw, .66f, .0004f, -.3f, .40f), At(-hw, .66f, .0004f, -.3f, .40f), At(-hw, -.12f, .0026f, .2f, .80f), At(-hw * .55f, -.58f, .0040f, .5f, .92f), At(0, -.78f, .0046f, .6f, 1), At(hw * .55f, -.58f, .0040f, .5f, .92f), At(hw, -.12f, .0026f, .2f, .80f) }; for (int i = 0; i < rim.Length; i++) Facet(b, mid, rim[i], rim[(i + 1) % rim.Length]);
                }
            }
        }
        /// <summary>Geschnitzte Locke: wächst von root nach back, rollt sich zu up hin ein und wird zur Spitze dünner. flat: Breite quer im Verhältnis zur Höhe.</summary>
        static void Curl(MeshData b, V3 root, V3 back, V3 up, float len, float r, float flat, float turn, Rgb c, float first = -.35f)
        {
            int n = MeshData.Coarse ? 4 : 10; var p = new (V3 p, float a, float b)[n + 1]; var at = root; float phi = first; for (int i = 0; i <= n; i++) { float t = i / (float)n, k = r * (1 - .80f * MathF.Pow(t, 1.3f)); p[i] = (at, k * flat, k); at += (back * MathF.Cos(phi) + up * MathF.Sin(phi)) * (len / n * (1.45f - .95f * t)); phi += turn / n * (.30f + 1.4f * t); } b.At(0, 0, 0).Tube(c, 7, p);
        }
        /// <summary>Eingerollter Steven: setzt die Richtung dir fort und rollt sich über turn Bogenmaß nach vorn ein, von Halbmesser r0 auf r1, gegen Ende immer dünner.</summary>
        static (V3 p, float a, float b)[] Volute(V3 from, V3 dir, float r0, float r1, float bend, float turn, float thick, float thin, int n)
        {
            float a0 = MathF.Atan2(dir.Z, dir.Y); var c = from + P(0, -MathF.Sin(a0) * r0, MathF.Cos(a0) * r0); var p = new (V3 p, float a, float b)[n + 2]; p[0] = (from - dir * .035f, thick * 1.12f, thick * 1.42f); for (int i = 0; i <= n; i++) { float t = i / (float)n, a = a0 + turn * t, r = r1 + (r0 - r1) * MathF.Pow(1 - t, bend), k = thick + (thin - thick) * t; p[i + 1] = (c + P(0, MathF.Sin(a) * r, -MathF.Cos(a) * r), k, k * (1.12f + .24f * MathF.Max(0, 1 - t * 9))); } return p;
        }
        /// <summary>Geschnitztes Auge mit Ringen und vergoldeter Mitte; side zeigt nach außen.</summary>
        static void Orb(MeshData b, V3 at, V3 side, float r, Rgb rim, Rgb pupil) => b.At(0, 0, 0).Spun(at, side, 14, (-r * .3f, r * 1.05f, rim * .5f), (r * .10f, r * 1.05f, rim), (r * .22f, r * .84f, rim), (r * .12f, r * .74f, rim * .3f), (r * .20f, r * .62f, pupil), (r * .46f, r * .44f, pupil), (r * .60f, r * .18f, pupil * 1.1f), (r * .62f, 0, pupil));
        /// <summary>Geschnitztes Flechtband aus zwei Strängen auf beiden Flanken eines Schlauchs.</summary>
        static void Knotwork(MeshData b, (V3 p, float a, float b)[] r, float t0, float t1, int loops, float thick, float wide, Rgb c)
        {
            if (MeshData.Coarse) return; int n = loops * 6; foreach (int s in Sides) foreach (int k in Sides) { var p = new (V3 p, float a, float b)[n + 1]; for (int i = 0; i <= n; i++) { float q = i / (float)n, a = q * loops * MathF.PI, w = k * wide * MathF.Sin(a); var e = Slice(r, t0 + (t1 - t0) * q); p[i] = (e.p + e.up * (w * e.b) + e.side * (s * (e.a * MathF.Sqrt(1 - w * w) + thick * (.25f + .55f * k * MathF.Cos(a)))), thick, thick); } b.At(0, 0, 0).Tube(c * (k > 0 ? 1 : .84f), 5, p); }
        }
        /// <summary>Reif um einen Schlauch an der Stelle t.</summary>
        static void Collar(MeshData b, (V3 p, float a, float b)[] r, float t, float half, float grow, Rgb c) { var q = Slice(r, t); b.At(0, 0, 0).Tube(c, 12, (q.p - q.along * half, q.a * .98f, q.b * .98f), (q.p - q.along * half * .8f, q.a * grow, q.b * grow), (q.p + q.along * half * .8f, q.a * grow, q.b * grow), (q.p + q.along * half, q.a * .98f, q.b * .98f)); }

        // ------------------------------------------------------------ Rundhölzer und Tauwerk
        /// <summary>Tauwicklung um ein Rundholz: turns Windungen dicht an dicht; dir zeigt längs.</summary>
        static void Woold(MeshData b, V3 at, V3 dir, float r, int turns, float rope = .0062f, Rgb? c = null)
        {
            if (MeshData.Coarse) return; var light = c ?? Hemp; var p = new (float, float, Rgb)[turns * 2 + 1]; for (int i = 0; i <= turns * 2; i++) p[i] = ((i - turns) * rope * .8f, r + rope * (i % 2 == 0 ? .20f : 1.30f), light * (i % 2 == 0 ? .46f : 1.05f)); b.At(0, 0, 0).Spun(at, dir, 9, p);
        }
        /// <summary>Tauschlinge: Ellipse um c mit den Halbachsen x und y.</summary>
        static void Noose(MeshData b, V3 c, V3 x, V3 y, float rope, Rgb col)
        {
            int n = MeshData.Coarse ? 6 : 14; var p = new (V3, float, float)[n + 1]; for (int i = 0; i <= n; i++) { float a = i * MathF.PI * 2 / n; p[i] = (c + x * MathF.Cos(a) + y * MathF.Sin(a), rope, rope); } b.At(0, 0, 0).Tube(col, 5, p);
        }
        /// <summary>Glattes, in der Mitte dickstes Rundholz von a nach e; m ist die Stelle des größten Umfangs.</summary>
        static void Pole(MeshData b, V3 a, V3 e, float m, float r, float thin, Rgb c, int sides = 10)
        {
            int n = MeshData.Coarse ? 4 : 8; var p = new (V3, float, float)[n + 1]; for (int i = 0; i <= n; i++) { float t = i / (float)n, d = t < m ? (m - t) / m : (t - m) / (1 - m), k = r * (1 - (1 - thin) * MathF.Pow(d, 1.7f)); p[i] = (V3.Mix(a, e, t), k, k); } b.At(0, 0, 0).Tube(c, sides, p);
        }
        /// <summary>Mast aus einem geraden Stamm mit Wicklungen, zwei Eisenringen, Kragen am Deck und Knopf am Topp.</summary>
        static void Mast(MeshData b, float z, float foot, float top, float r)
        {
            float R(float t) => r * (1 - .42f * MathF.Pow(t, 1.7f)); Pole(b, P(0, foot, z), P(0, top, z), 0.001f, r, .58f, Spar, 12); b.At(0, foot, z).Cone(r * 1.9f, r * 1.55f, .022f, 10, DarkWood); b.At(0, foot + .022f, z).Cone(r * 1.5f, r * 1.12f, .030f, 10, Tar);
            foreach (float t in new[] { .20f, .36f, .54f }) Woold(b, P(0, foot + (top - foot) * t, z), P(0, 1, 0), R(t), 4, r * .17f); if (!MeshData.Coarse) foreach (float t in new[] { .11f, .45f }) { float y = foot + (top - foot) * t, k = R(t); b.At(0, y, z).Lathe(12, Iron * .42f, 1, 1, (k, -.010f), (k * 1.09f, -.009f), (k * 1.09f, .009f), (k, .010f)); }
            float cap = r * .62f; b.At(0, top - .004f, z).Lathe(10, Spar * .8f, 1, 1, (cap, 0), (cap * 1.45f, r * .12f), (cap * 1.5f, r * .42f), (cap * .9f, r * .66f), (0, r * .72f)); b.At(0, 0, 0);
        }
        /// <summary>Rack: Tauschlingen, die Rah und Mast zusammenhalten, dazu das Fall nach oben. Die Rah liegt vor dem Mast.</summary>
        static void Truss(MeshData b, V3 yard, float mast, float r, float rm)
        {
            var c = Hemp * .82f; float rope = r * .24f; if (!MeshData.Coarse) foreach (int i in new[] { -1, 0, 1 }) Noose(b, P(0, yard.Y + i * rope * 1.9f, (yard.Z + mast) / 2), P(rm + rope * (1.2f - .2f * i * i), 0, 0), P(0, 0, MathF.Abs(yard.Z - mast) / 2 + MathF.Max(r, rm) + rope * .6f), rope, c * (.88f + .09f * i));
            foreach (int s in Sides) { Woold(b, yard + P(s * rm * 1.5f, 0, 0), P(1, 0, 0), r * .97f, 3, rope * 1.1f, c); b.At(0, 0, 0).Limb(yard + P(s * rm * 1.5f, r * .8f, 0), P(s * .004f, yard.Y + r * 7.5f, mast + rm * .7f), rope * .8f, rope * .8f, c, 5); }
        }

        /// <summary>Weidenstrick, der das Seitenruder an der Bordwand hält: Wicklung um den Schaft und zwei Schlingen nach innen.</summary>
        static void Lashing(MeshData b, V3 at, V3 along, float r) { Woold(b, at, along, r * .95f, 5, r * .36f, Hemp * .85f); foreach (int s in Sides) Noose(b, at + along * (s * r * .8f) - P(r * 1.3f * MathF.Sign(at.X), 0, 0), P(r * 2.5f, 0, 0), P(0, r * .3f * s, r * 1.45f), r * .26f, Hemp * .75f); }
        /// <summary>Riemenblatt von a nach q, wide zeigt quer: flach, zur Schulter hin verjüngt, vorn gerundet und bemalt.</summary>
        static void Palm(MeshData b, V3 a, V3 q, V3 wide, float w, float t, Rgb wood, Rgb tip)
        {
            var row = MeshData.Coarse ? new[] { (0f, .24f, 1f, false), (.3f, 1, 1, false), (.3f, 1, 1, true), (1, .8f, .6f, true) } : new[] { (0f, .24f, 1.5f, false), (.14f, .62f, 1.2f, false), (.30f, .92f, 1, false), (.42f, 1, .9f, false), (.42f, 1, .9f, true), (.74f, 1, .7f, true), (.93f, .84f, .55f, true), (1, .46f, .4f, true) }; var up = V3.Cross(wide, q - a).Normalized(); if (up.Y < 0) up *= -1;
            foreach (int s in Sides) { var p = new V3[row.Length, 3]; for (int i = 0; i < row.Length; i++) for (int k = 0; k < 3; k++) p[i, k] = V3.Mix(a, q, row[i].Item1) + wide * ((k - 1) * w * row[i].Item2) + up * (k == 1 ? s * t * row[i].Item3 : 0); b.Mantle(p, (i, k) => (row[i].Item4 ? tip : wood) * (k == 1 ? 1 : .86f), up * s, Grain(p, w * 9), .5f); }
        }
        /// <summary>Riemen an beiden Seiten; die Dolle liegt bei (oar.X, oar.Y). In Ruhe schwebt das Blatt knapp über dem Wasser.</summary>
        static void Oars(MeshData b, V3 oar, float z0, float step, int n, float inner, float reach, float dip, Rgb wood, Rgb? tip = null)
        {
            b.Weigh = null; b.At(0, 0, 0); foreach (int s in Sides) for (int i = 0; i < n; i++)
                {
                    b.Bone = s > 0 ? Spars.OarR : Spars.OarL; float z = z0 + step * i, slope = dip / reach; var c = wood * (.88f + .22f * MeshData.Hash(i, 51 + s)); V3 A(float x) => P(s * x, oar.Y - (x - oar.X) * slope, z); b.At(0, 0, 0).Limb(A(inner), A(inner + .1f), .0085f, .0108f, c * 1.1f, 6); b.Limb(A(inner + .1f), A(oar.X + reach * .62f), .0112f, .0088f, c, 6);
                    Palm(b, A(oar.X + reach * .60f), A(oar.X + reach), P(0, 0, 1), .0265f, .0075f, c, tip ?? c * 1.08f); if (!MeshData.Coarse) b.At(0, 0, 0).Limb(A(oar.X - .016f), A(oar.X + .020f), .0142f, .0142f, Leather * .8f, 7);
                }
            b.Bone = Spars.Hull;
        }

        /// <summary>Heckruder aus senkrechten Bohlen mit eisernen Bändern; vorn steht der Pfosten, nach achtern wird es breiter.</summary>
        static void Helm(MeshData b, float top, float down, float z, float wide, Rgb wood)
        {
            wood = wood.As(Mat.Timber); b.At(0, 0, 0); for (int i = 0; i < 3; i++) { float a = z - .028f - (wide - .028f) * (i + .5f) / 3, w = (wide - .028f) / 3; b.Beam(P(0, -down, a - .012f * i), P(0, top * (.80f - .10f * i), a + .010f * i), .026f, w * .96f, wood * (.84f + .24f * MeshData.Hash(i, 57))); }
            foreach (float y in new[] { top * .52f, .02f }) { b.Beam(P(0, y, z + .012f), P(0, y, z - wide * .86f), .036f, .020f, Iron * .40f); if (!MeshData.Coarse) for (int i = 0; i < 3; i++) foreach (int s in Sides) b.At(s * .019f, y, z - wide * (.18f + .27f * i)).Blob(.0055f, .0055f, .0055f, Iron * .55f, 0, 0, 5); b.At(0, 0, 0); }
        }

        // ------------------------------------------------------------ Aufbauten
        /// <summary>Gräting: Holzgitter über der Ladeluke, darunter ist es dunkel.</summary>
        static void Grating(MeshData b, V3 at, float w, float d, Rgb wood)
        {
            wood = wood.As(Mat.Timber); const float high = .045f, edge = .034f; b.At(at.X, at.Y, at.Z).Box(w - edge, high * .45f, d - edge, new Rgb(.022f, .018f, .014f)); b.At(0, 0, 0); foreach (int s in Sides) { b.Beam(at + P(-w / 2, high / 2, s * (d - edge) / 2), at + P(w / 2, high / 2, s * (d - edge) / 2), edge, high, wood * .82f); b.Beam(at + P(s * (w - edge) / 2, high / 2, -d / 2 + edge), at + P(s * (w - edge) / 2, high / 2, d / 2 - edge), edge, high * .98f, wood * .76f); } if (MeshData.Coarse) return;
            int a = Math.Max(2, (int)(w / .052f)), c = Math.Max(2, (int)(d / .052f)); for (int i = 1; i < a; i++) { float x = -w / 2 + w * i / a; b.Beam(at + P(x, high * .74f, -d / 2 + edge), at + P(x, high * .74f, d / 2 - edge), .017f, .014f, wood * (.86f + .2f * MeshData.Hash(i, 53))); } for (int i = 1; i < c; i++) { float z = -d / 2 + d * i / c; b.Beam(at + P(-w / 2 + edge, high * .86f, z), at + P(w / 2 - edge, high * .86f, z), .017f, .012f, wood * (.94f + .2f * MeshData.Hash(i, 54))); }
        }
        /// <summary>Baldachin über drei Bügeln: Das Tuch hängt zwischen ihnen leicht durch, trägt eine Borte und rundum einen ausgebogten Behang.</summary>
        static void Baldachin(MeshData b, float y, float z0, float z1, float wide, float high, Rgb cloth, Rgb trim, Rgb wood)
        {
            bool fine = !MeshData.Coarse; float len = z1 - z0; V3 F(float a, float w, float o = 0) { float t = MathF.PI * a, sag = .016f * MathF.Pow(MathF.Sin(MathF.PI * 2 * w), 2) + .004f * MathF.Sin(a * 19 + w * 7); return P(-MathF.Cos(t) * (wide - sag + o), y + MathF.Sin(t) * (high - sag + o), z0 + len * w); }
            float[] rows = { 0, .05f, .05f, .2f, .36f, .5f, .64f, .8f, .95f, .95f, 1 }; int n = fine ? 14 : 6; var p = new V3[rows.Length, n + 1]; for (int i = 0; i < rows.Length; i++) for (int k = 0; k <= n; k++) p[i, k] = F(k / (float)n, rows[i]); bool Hem(int i) => i < 2 || i > 8; Rgb Dye(int i, int k) => Hem(i) ? trim : cloth * (.94f + .10f * MeshData.Hash(i, k));
            b.At(0, 0, 0).Mantle(p, Dye, P(0, 1, 0), Grain(p, 0), .2f); b.Mantle(p, (i, k) => Dye(i, k) * .5f, P(0, -1, 0), Grain(p, 0), .2f);
            foreach (float w in new[] { .02f, .5f, .98f }) { var hoop = new (V3, float, float)[9]; for (int i = 0; i < 9; i++) hoop[i] = (F(i / 8f, w, -.0145f), .0085f, .0085f); b.Tube(wood, 6, hoop); } if (!fine) return;
            // Behang an den Längsseiten und über den Öffnungen, in Bögen geschnitten
            void Hang(int m, Func<int, (V3 at, V3 down)> top, int bows, float full, V3 way)
            {
                var q = new V3[4, m + 1]; for (int i = 0; i <= m; i++) { var (at, down) = top(i); float bow = MathF.Abs(MathF.Sin(MathF.PI * bows * i / m)); q[0, i] = at - down * .004f; q[1, i] = at + down * (full * .42f + full * .36f * bow) + way * .003f; q[2, i] = q[1, i]; q[3, i] = at + down * (full * .56f + full * .44f * bow) + way * .003f; } foreach (int f in Sides) b.Mantle(q, (i, k) => (i > 1 ? trim : cloth) * (f > 0 ? .95f : .5f), way * f, Kit.Along(q), .2f);
            }
            foreach (int s in Sides) Hang(36, i => (F(s < 0 ? 0 : 1, i / 36f) + P(s * .002f, 0, 0), P(0, -1, 0)), 6, .064f, P(s, 0, 0)); foreach (int e in Sides) Hang(42, i => { float a = i / 42f; var o = F(a, e < 0 ? 0 : 1); return (o + P(0, 0, e * .002f), (P(0, y - high * .35f, o.Z) - o).Normalized()); }, 7, .054f, P(0, 0, e));
        }
        /// <summary>Gedrechselter Pfosten mit vergoldetem Knauf.</summary>
        static void Post(MeshData b, V3 foot, float high, float r, Rgb wood, Rgb gold)
        {
            b.At(0, 0, 0).Spun(foot, P(0, 1, 0), 9, (0, r * 1.6f, wood * .8f), (high * .06f, r * 1.6f, wood), (high * .09f, r, wood), (high * .30f, r * 1.12f, wood), (high * .33f, r * 1.5f, gold), (high * .36f, r * 1.5f, gold), (high * .39f, r * 1.05f, wood), (high * .90f, r * .9f, wood), (high * .93f, r * 1.4f, gold), (high, r * 1.4f, gold), (high * 1.02f, r * .5f, gold), (high * 1.06f, r * 1.5f, gold), (high * 1.10f, r * 1.1f, gold), (high * 1.13f, 0, gold));
        }
    }
}
