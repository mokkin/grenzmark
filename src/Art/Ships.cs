using System;
using System.Collections.Generic;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Knochen der Schiffe, danach folgen bis zu zwei Mann. Riemen und Ruderer hängen an Scherungen: So bewegen drei Knochen beliebig viele davon.</summary>
    public static class Spars { public const int Hull = 0, Yard = 1, Cloth = 2, Belly = 3, Rudder = 4, OarR = 5, OarL = 6, Row = 7, Gun = 8, Flag = 9, Gear = 10, Load = 11, Count = 12; }

    /// <summary>
    /// Schiffe: Rümpfe aus einzelnen Plankengängen, Segel aus Bahnen, Takelage, Ladung und Mannschaft. Der Bug zeigt nach +Z, die Wasserlinie liegt bei y = 0.
    /// </summary>
    public static partial class Models
    {
        // ------------------------------------------------------------ Rumpf
        /// <summary>Linienriss: u läuft vom Heck (0) zum Bug (1), t vom Kiel (0) zum Dollbord (1).</summary>
        sealed class Lines
        {
            /// <summary>Tiefgang, Freibord mittschiffs und wie viel höher Bug und Heck liegen; Rake: Überhang der Steven.</summary>
            public float Length, Beam, Draft, Free, Bow, Stern, RakeBow, RakeStern, Curve = 2.6f;
            /// <summary>Völligkeit vorn und achtern (groß = stumpf), Zuspitzung, Rundung des Spants (klein = flacher Boden).</summary>
            public float Fore = 2.4f, Aft = 2.4f, Taper = .8f, Round = .6f;
            public float Sheer(float u) { float q = u * 2 - 1; return Free + (q > 0 ? Bow : Stern) * MathF.Pow(MathF.Abs(q), Curve); }
            public float Keel(float u) => -Draft * (1 - .6f * MathF.Pow(MathF.Abs(u * 2 - 1), 6));
            public float Half(float u) { float q = u * 2 - 1; return Beam / 2 * MathF.Pow(MathF.Max(0, 1 - MathF.Pow(MathF.Abs(q), q > 0 ? Fore : Aft)), Taper); }
            public V3 At(float u, float t, int s)
            {
                float q = u * 2 - 1, a = MathF.Abs(q), k = Keel(u), form = MathF.Pow(MathF.Sin(t * MathF.PI / 2), Round + (1.35f - Round) * MathF.Pow(a, 5));
                return P(s * Half(u) * form, k + (Sheer(u) - k) * t, q * Length / 2 + (q > 0 ? RakeBow : -RakeStern) * a * a * a * a * (t - .3f));
            }
            public float T(float u, float y) => Math.Clamp((y - Keel(u)) / (Sheer(u) - Keel(u)), 0, 1);
            /// <summary>Punkt der Bordwand in der Höhe y.</summary>
            public V3 Side(float u, float y, int s) => At(u, T(u, y), s);
            public float U(float z) => Math.Clamp((z / (Length / 2) + 1) / 2, 0, 1);
        }
        static readonly Rgb Tar = new Rgb(0x4A3A2C, Mat.Cloth), Hemp = new Rgb(0xA08A60, Mat.Cloth), Oak = new Rgb(0x8A6038, Mat.Timber), Pine = new Rgb(0xB08A58, Mat.Timber), Pitch = new Rgb(0x3A2C22, Mat.Timber), SailWhite = new Rgb(0xE6DCC4, Mat.Cloth), Spar = new Rgb(.385f, .282f, .168f, Mat.Timber), Shaft = new Rgb(0xA47C4C);
        static readonly int[] Sides = { -1, 1 };

        static void Vessel(Model m, V3 yard, V3 rudder, V3 oar, float seat, V3 gun, V3 flag, V3 gear, V3 load, float crew)
        {
            var g = m.Rig = new Rig { Ship = true, Engine = 0, Crew = crew }; foreach (var p in new[] { P(0, 0, 0), yard, yard, yard, rudder, oar, Flip(oar), P(0, seat, 0), gun, flag, gear, load }) g.Add(p.X, p.Y, p.Z);
        }
        /// <summary>Flacher Abschluss des Rumpfes an der Stelle u bis zur Höhe y, für stumpfe Büge.</summary>
        static void Transom(MeshData b, Lines l, float u, float y, Rgb wood) { float top = l.T(u, y); b.At(0, 0, 0).Shell(4, 6, (a, t) => V3.Mix(l.At(u, t * top, -1), l.At(u, t * top, 1), a), (a, t) => Rgb.Mix(Pitch, wood * (.8f + .2f * t), Step(-.01f, .05f, l.At(u, t * top, 1).Y))); }
        /// <summary>Steven: folgt der Kante des Rumpfes vom Kiel bis über das Dollbord hinaus.</summary>
        static V3 Stem(MeshData b, Lines l, bool bow, float w, float d, float over, Rgb c)
        {
            // Ein durchgehendes Krummholz mit vier Flächen, oben gerade abgesägt
            int n = MeshData.Coarse ? 4 : 9; float u = bow ? 1 : 0; b.At(0, 0, 0); c = c.M == Mat.Timber ? c.As(Mat.Timber) : c; var path = new List<V3>(); for (int i = 0; i <= n; i++) { var q = l.At(u, i / (float)n, 1); q.X = 0; path.Add(q); } var dir = (path[n] - path[n - 1]).Normalized(); var top = path[n] + dir * over; if (over > 0) path.Add(top); int m = path.Count; path[0] -= (path[1] - path[0]).Normalized() * .012f;
            V3 Out(int i) { var d = (path[Math.Min(m - 1, i + 1)] - path[Math.Max(0, i - 1)]).Normalized(); var o = P(0, -d.Z, d.Y); return (bow ? o.Z : -o.Z) < 0 ? o * -1 : o; } V3 At(int i, int x, int y) { float k = i == m - 1 && over > 0 ? .90f : 1; return path[i] + P(x * w * .5f * k, 0, 0) + Out(i) * (y * d * .5f * k); }
            foreach (var (x0, y0, x1, y1) in new[] { (-1, 1, 1, 1), (1, -1, 1, 1), (-1, -1, -1, 1), (-1, -1, 1, -1) }) { var g = new V3[m, 2]; for (int i = 0; i < m; i++) { g[i, 0] = At(i, x0, y0); g[i, 1] = At(i, x1, y1); } int side = x0 == x1 ? x0 : 0; var face = side != 0 ? P(side, 0, 0) : Out(m / 2) * y0; b.Mantle(g, (i, k) => c * (side == 0 && y0 > 0 ? .92f : 1), face, Grain(g, x0 + y1 * .7f + (bow ? 3 : 0)), .4f); }
            { var a = At(m - 1, -1, -1); var e = At(m - 1, 1, -1); var f = At(m - 1, 1, 1); var h = At(m - 1, -1, 1); b.Shake(new[] { a, e, f, h }, new[] { (0f, 0f), (w, 0f), (w, d), (0f, d) }, dir, c * 1.15f, .5f); }
            return top;
        }

        // ------------------------------------------------------------ Takelage
        /// <summary>Wanten von der Bordwand zum Topp mit Jungfern und Webeleinen.</summary>
        static void Shrouds(MeshData b, Lines l, V3 top, float z, float gap, int n, bool rungs, float r = .0065f)
        {
            b.At(0, 0, 0); if (MeshData.Coarse) { n = Math.Min(n, 2); gap *= 2; rungs = false; }
            foreach (int s in Sides)
            {
                var foot = new V3[n]; for (int i = 0; i < n; i++) { foot[i] = l.At(l.U(z - gap * i), 1, s) + P(s * .014f, 0, 0); b.Limb(foot[i], top + P(s * .012f, 0, 0), r, r * .8f, Tar, 5); if (MeshData.Coarse) continue; var d = (top - foot[i]).Normalized(); foreach (float k in new[] { .025f, .085f }) b.At(foot[i].X + d.X * k, foot[i].Y + d.Y * k, foot[i].Z + d.Z * k).Blob(.012f, .013f, .015f, DarkWood * .8f, 0, 0, 7); b.At(0, 0, 0); }
                if (!rungs) continue; int steps = (int)((top.Y - foot[0].Y) / .085f); for (int i = 2; i < steps * 4 / 5; i++) { float t = i / (float)steps; b.Limb(V3.Mix(foot[0], top, t), V3.Mix(foot[n - 1], top, t), .0042f, .0042f, Hemp * .7f, 3); }
            }
        }
        static void Line(MeshData b, V3 p, V3 q, float slack = 0, float r = .005f, Rgb? c = null)
        {
            int n = slack > 0 && !MeshData.Coarse ? 5 : 1; b.At(0, 0, 0); for (int i = 0; i < n; i++) { V3 A(float t) => V3.Mix(p, q, t) + P(0, -4 * slack * t * (1 - t), 0); b.Limb(A(i / (float)n), A((i + 1f) / n), r, r, c ?? Hemp * .8f, 4); }
        }
        /// <summary>Schmale Naht am Rand jeder Bahn; dort liegt das Tuch doppelt und wirkt dunkler. Dazu Wasserflecken und Schmutz an Rah und Saum.</summary>
        static float Seam(float u) => u < .2f ? u * .36f : u < .5f ? .09f + (u - .25f) * 1.64f : u < .8f ? .5f + (u - .5f) * 1.64f : 1 - (1 - u) * .36f;
        static float Worn(float x, float y, float u) => (u < .01f || u > .99f ? .74f : 1) * (.94f + .07f * MathF.Sin(x * 9.3f + y * 4.1f) * MathF.Sin(y * 7.7f - x * 5.3f) - .10f * Step(.80f, 1, y) - .12f * (1 - Step(0, .14f, y)));
        /// <summary>Rahsegel aus senkrechten Bahnen. Es hängt an Cloth (wird zum Bergen an die Rah gezogen) und bläht sich an Belly; at liefert die Lage für aufgesetzte Zeichen.</summary>
        static Func<float, float, V3> Square(MeshData b, V3 yard, float top, float foot, float drop, float belly, int panels, Func<int, Rgb> dye, float r = .022f, float rm = .024f)
        {
            float W(float v) => top + (foot - top) * v; bool fine = !MeshData.Coarse;
            V3 F(float u, float v) { float hump = MathF.Pow(MathF.Max(0, MathF.Sin(MathF.PI * u)), .7f), crease = .006f * MathF.Sin(u * 41 + v * 5) * (1 - v) + .005f * MathF.Sin(u * 17 - v * 9); return P((u - .5f) * W(v) * (1 - .05f * MathF.Sin(MathF.PI * v)), yard.Y - .024f - drop * v + .15f * drop * hump * v * v * v, yard.Z + .03f + 1.45f * belly * hump * MathF.Sin(MathF.PI * Math.Clamp(.05f + .78f * v, 0, 1)) + crease * hump); }
            b.Weigh = p => { float v = (yard.Y - p.Y) / drop, u = 2 * p.X / W(v); return (Spars.Cloth, Spars.Belly, MathF.Max(0, 1 - u * u) * Math.Clamp(4 * v * (1.1f - v), 0, 1)); }; b.At(0, 0, 0);
            for (int i = 0; i < panels; i++) { float a = i / (float)panels, w = 1f / panels; var c = dye(i); if (fine) foreach (bool front in new[] { true, false }) b.Shell(4, 12, (u, v) => F(a + w * Seam(u), v), (u, v) => c * (Worn(a + w * u, v, u) * (front ? 1 : .90f)), front); else b.Sheet(2, 6, (u, v) => F(a + w * u, v), c * .95f, c * .86f); }
            if (fine)
            {
                // Liektaue rundum, Nähte zwischen den Bahnen, zwei Reihen Reffbändsel
                for (int i = 0; i < 10; i++) foreach (float u in new[] { 0f, 1f }) b.Limb(F(u, i / 10f), F(u, (i + 1) / 10f), .008f, .008f, Hemp, 4); for (int i = 0; i < 14; i++) b.Limb(F(i / 14f, 1), F((i + 1) / 14f, 1), .008f, .008f, Hemp, 4);
                foreach (float v in new[] { .2f, .36f }) for (int i = 1; i < 2 * panels; i++) { var p = F(i / (2f * panels), v); foreach (int q in Sides) b.Limb(p + P(0, 0, q * .006f), p + P(.004f, -.055f, q * .014f), .0035f, .0025f, Hemp * 1.1f, 3); }
            }
            b.Weigh = null; b.Bone = Spars.Yard; float half = top * .5f + .06f; Pole(b, yard - P(half, 0, 0), yard + P(half, 0, 0), .5f, r, .50f, Spar * .92f); if (fine) for (int i = 0; i <= panels; i++) { float x = top * (i / (float)panels - .5f) * .985f; if (MathF.Abs(x) > rm * 2.6f) Woold(b, yard + P(x, 0, 0), P(1, 0, 0), r * (1 - .50f * MathF.Pow(MathF.Abs(x) / half, 1.7f)), 2, r * .26f); }
            Truss(b, yard, yard.Z - r - rm, r, rm); b.At(0, 0, 0); return F;
        }
        /// <summary>Aufgesetztes Tuch auf beiden Seiten des Segels: Rechteck in Segelkoordinaten, narrow verjüngt es nach oben.</summary>
        static void Mark(MeshData b, Func<float, float, V3> at, Func<V3, (int, int, float)> weigh, float u0, float v0, float u1, float v1, Rgb c, float narrow = 1, float off = .008f)
        {
            b.Weigh = weigh; float mid = (u0 + u1) / 2; int n = Math.Max(1, (int)((u1 - u0) * 14)), k = Math.Max(1, (int)((v1 - v0) * 12)); foreach (bool front in new[] { true, false }) b.At(0, 0, 0).Shell(n, k, (u, v) => at(mid + (u0 + (u1 - u0) * u - mid) * (narrow + (1 - narrow) * v), v0 + (v1 - v0) * v) + P(0, 0, front ? off : -off), (u, v) => c, front); b.Weigh = null;
        }
        /// <summary>Brassen und Schoten: vom Tuch oder von der Rah zum Deck.</summary>
        static void Sheets(Model m, MeshData b, V3 yard, float top, float foot, float drop, float clew, float aft, float deckX, float deckY)
        {
            if (MeshData.Coarse) return; foreach (int s in Sides)
            {
                V3 arm = yard + P(s * (top * .5f + .04f), 0, 0), home = P(s * deckX, deckY, aft), corner = P(s * foot * .5f, yard.Y - .024f - drop, yard.Z + .03f + clew); b.Weigh = p => (Spars.Hull, Spars.Yard, p.Y > (arm.Y + home.Y) * .5f ? 1 : 0); b.At(0, 0, 0).Limb(home, arm, .0042f, .0042f, Hemp * .75f, 4); b.Weigh = p => (Spars.Hull, Spars.Cloth, p.Y > (corner.Y + deckY) * .5f ? 1 : 0); b.Limb(P(s * deckX, deckY, yard.Z - .22f), corner, .0045f, .0045f, Hemp * .75f, 4);
                var head = P(0, m.Rig.Joint[Spars.Flag].Y - .07f, yard.Z - .02f); b.Weigh = p => (Spars.Hull, Spars.Yard, MathF.Abs(p.X) > MathF.Abs(arm.X) * .5f ? 1 : 0); b.Limb(head, arm, .0042f, .0042f, Hemp * .75f, 4);
            }
            b.Weigh = null; b.Bone = Spars.Hull;
        }
        /// <summary>Wimpel am Topp; der Knochen Flag dreht ihn in den Wind (Tuch weht nach −Z).</summary>
        static void Streamer(Model m, MeshData b, V3 at, float len, float h, Rgb team, bool forked = true)
        {
            m.Rig.Joint[Spars.Flag] = at; b.Weigh = null; b.Bone = Spars.Flag; b.At(0, 0, 0); var c = team.As(Mat.Flag); var w = SailWhite.As(Mat.Flag); int n = MeshData.Coarse ? 4 : 9; for (int i = 0; i < n; i++)
            {
                float a = i / (float)n, e = (i + 1f) / n; float H(float t) => h * (1 - .55f * t) * .5f; V3 Q(float t, float k) => at + P(0, k * H(t), -t * len); if (forked && a > .6f) { float ga = (a - .6f) / .4f * .8f, ge = (e - .6f) / .4f * .8f; b.Ribbon(Q(a, ga), Q(a, 1), Q(e, 1), Q(e, ge), a, e, c); b.Ribbon(Q(a, -1), Q(a, -ga), Q(e, -ge), Q(e, -1), a, e, c); continue; }
                b.Ribbon(Q(a, .3f), Q(a, 1), Q(e, 1), Q(e, .3f), a, e, c); b.Ribbon(Q(a, -.3f), Q(a, .3f), Q(e, .3f), Q(e, -.3f), a, e, w); b.Ribbon(Q(a, -1), Q(a, -.3f), Q(e, -.3f), Q(e, -1), a, e, c);
            }
            b.Bone = Spars.Hull;
        }
        /// <summary>Mastkorb.</summary>
        static void Nest(MeshData b, float y, float z, float r, Rgb wood, Rgb trim)
        {
            b.At(0, y, z).Lathe(14, wood, 1, 1, (0, 0), (r * .72f, 0), (r, .13f), (r * .9f, .13f), (r * .64f, .02f), (0, .02f)); foreach (float h in new[] { .02f, .115f }) b.At(0, y + h, z).Lathe(14, h > .1f ? trim : Iron * .6f, 1, 1, (r * .7f + h * 1.9f * r, 0), (r * .8f + h * 2f * r, .004f), (r * .8f + h * 2f * r, .02f), (r * .7f + h * 1.9f * r, .022f)); if (!MeshData.Coarse) for (int i = 0; i < 8; i++) { float a = i * .7854f; b.At(0, 0, 0).Beam(P(MathF.Cos(a) * r * .74f, y, z + MathF.Sin(a) * r * .74f), P(MathF.Cos(a) * r * 1.01f, y + .13f, z + MathF.Sin(a) * r * 1.01f), .018f, .008f, wood * .75f); }
            foreach (int s in Sides) b.At(0, 0, 0).Limb(P(0, y - .1f, z), P(s * r * .6f, y, z), .01f, .01f, DarkWood, 5);
        }
        /// <summary>Aufgeschossenes Tau: eine einzige Spirale, die Lage auf Lage nach innen und oben läuft, das Ende hängt heraus.</summary>
        static void Ring(MeshData b, V3 c, float r, float thick, Rgb col, int turns, bool flat = true)
        {
            if (MeshData.Coarse) return; thick *= .82f; int n = turns * 15; var p = new (V3 p, float a, float b)[n + 3]; for (int i = 0; i < p.Length; i++) { float a = Math.Min(i, n) / 15f, q = a * MathF.Tau, k = r * (1 - .035f * MathF.Sin(q * 2.3f)) - thick * 1.55f * a, y = thick * (.35f + .75f * a); p[i] = (flat ? P(c.X + MathF.Cos(q) * k, c.Y + y, c.Z + MathF.Sin(q) * k) : P(c.X + y * .5f, c.Y + MathF.Cos(q) * k, c.Z + MathF.Sin(q) * k), thick, thick); } if (flat) for (int i = 0; i < 3; i++) { p[n + i].p += P(-.55f, 0, .8f) * (r * .42f * i) + P(0, thick * (i == 1 ? .5f : -1.6f), 0); }
            b.At(0, 0, 0).Tube(col * .92f, 5, p); if (flat) foreach (float a in new[] { .9f, 3.6f }) { V3 o = P(MathF.Cos(a), 0, MathF.Sin(a)); float k = r - thick * 1.4f; Noose(b, c + o * k + P(0, thick * 1.35f, 0), o * (thick * 2.9f), P(0, thick * 2.2f, 0), thick * .42f, col * .7f); }
        }
        static void Anchor(MeshData b, V3 at, float s, float yaw)
        {
            b.Group(at.X, at.Y, at.Z, yaw); b.At(0, 0, 0).Limb(P(0, .16f * s, 0), P(0, -.12f * s, 0), .012f * s, .015f * s, Iron * .5f, 6); foreach (int q in Sides) { b.Limb(P(0, -.12f * s, 0), P(0, -.09f * s, q * .08f * s), .015f * s, .011f * s, Iron * .5f, 6); b.Limb(P(0, -.09f * s, q * .08f * s), P(0, -.02f * s, q * .105f * s), .012f * s, .004f * s, Iron * .5f, 5); } b.Limb(P(-.085f * s, .12f * s, 0), P(.085f * s, .12f * s, 0), .012f * s, .012f * s, DarkWood, 6); b.At(0, .175f * s, 0, 0, 0).Blob(.02f * s, .02f * s, .008f * s, Iron * .5f, 0, 0, 7); b.Group();
        }

        // ------------------------------------------------------------ Leute an Bord
        /// <summary>Ein Mann in fester Haltung als Teil des Schiffs; weigh ordnet seine Ecken nach Körperteil den Knochen zu. In der Ferne nur angedeutet.</summary>
        static void Hand(MeshData b, V3 at, float yaw, float size, Rgb tunic, Rgb trim, int v, bool plain, Stance pose, Func<int, (int, int, float)> weigh = null)
        {
            var root = Xf.Move(at) * Xf.Rot(0, yaw).Scaled(size); if (MeshData.Coarse)
            {
                float low = pose.Hip.Y; b.Weigh = null; b.Bone = weigh == null ? Spars.Hull : weigh(Bones.Chest).Item1; V3 h = root.At(P(0, .42f + low, 0)), n = root.At(P(0, .66f + low, .02f)); b.At(0, 0, 0).Limb(h, n, .13f * size, .1f * size, tunic, 6); var k = root.At(P(0, .82f + low, .03f)); b.At(k.X, k.Y, k.Z).Blob(.066f * size, .08f * size, .066f * size, plain ? Tresses[v % 6] : trim, 0, 0, 7); b.At(0, 0, 0); b.Bone = Spars.Hull; return;
            }
            MeshData.Coarse = true; var m = new Model(); m.Parts.Add(new Part()); Rower(m, v, tunic, trim, plain); Natural(m); MeshData.Coarse = false; var skin = Act.Hold(m.Rig, pose); var d = m.Parts[0].Mesh;
            for (int i = 0; i < d.Pos.Count; i++)
            {
                var (x, y, w) = d.Skin[i]; var p = V3.Mix(skin[x].At(d.Pos[i]), skin[y].At(d.Pos[i]), w); var n = V3.Mix(skin[x].Dir(d.Nor[i]), skin[y].Dir(d.Nor[i]), w); var (a, c, q) = weigh == null ? (Spars.Hull, Spars.Hull, 0f) : weigh(w > .5f ? y : x); b.Set(root.At(p), root.Dir(n).Normalized(), d.Col[i], d.Uv[i], a, c, q);
            }
        }
        /// <summary>Seitenruder am Heck oder Heckruder mit Pinne.</summary>
        static void SternRudder(MeshData b, V3 hinge, float down, float wide, float tiller, Rgb wood)
        {
            b.Weigh = null; b.Bone = Spars.Rudder; b.At(0, 0, 0).Beam(P(0, hinge.Y + .06f, hinge.Z - .015f), P(0, -down, hinge.Z - .015f - .02f), .034f, .05f, wood * .9f); Helm(b, hinge.Y, down, hinge.Z - .02f, wide, wood);
            b.At(0, 0, 0).Limb(P(0, hinge.Y + .05f, hinge.Z), P(0, hinge.Y + .09f, hinge.Z + tiller), .014f, .011f, Pine, 6); b.Bone = Spars.Hull;
        }
        static void Fish(MeshData b, V3 at, float len, float yaw, float lay, Rgb c)
        {
            b.Group(at.X, at.Y, at.Z, yaw); if (MeshData.Coarse) { b.At(0, 0, 0, 0, lay).Blob(len * .13f, len * .1f, len * .42f, c, 0, 0, 7); b.Group(); return; }
            // Körper oben dunkel, am Bauch silbern; Schwanz gegabelt, Rückenflosse, Auge
            b.At(0, 0, 0, 0, lay); int from = b.Col.Count; b.Tube(c, 8, (P(0, 0, -len * .36f), len * .022f, len * .030f), (P(0, 0, -len * .20f), len * .062f, len * .070f), (P(0, 0, .02f * len), len * .115f, len * .100f), (P(0, 0, len * .22f), len * .105f, len * .090f), (P(0, 0, len * .36f), len * .060f, len * .056f), (P(0, 0, len * .43f), len * .018f, len * .022f)); for (int k = from; k < b.Col.Count; k++) b.Col[k] = b.Col[k] * (b.Nor[k].Y > .25f ? .52f : 1.12f);
            foreach (int s in Sides) b.Triangle(P(0, 0, -len * .33f), P(s * len * .115f, .002f, -len * .55f), P(s * len * .015f, .002f, -len * .45f), P(0, -1, 0), c * .55f); b.Triangle(P(0, len * .095f, len * .10f), P(0, len * .150f, -len * .04f), P(0, len * .070f, -len * .14f), P(-1, 0, 0), c * .5f); foreach (int s in Sides) b.At(s * len * .052f, len * .022f, len * .33f).Blob(len * .014f, len * .020f, len * .020f, Dark, 0, 0, 5); b.Group();
        }
        /// <summary>Netz als Gitter aus Schnüren über einer Fläche f(u, v).</summary>
        static void Netting(MeshData b, Func<float, float, V3> f, int nu, int nv, float r, Rgb c)
        {
            if (MeshData.Coarse) { b.At(0, 0, 0).Sheet(3, 3, f, c * .8f, c * .8f); return; }
            b.At(0, 0, 0); for (int i = 0; i <= nu; i++) for (int j = 0; j < nv; j++) { float w = j % 2 == 0 ? .5f : 0; foreach (int s in Sides) { float u = (i + w) / nu, q = (i + w + s * .5f) / nu; if (u < 0 || u > 1 || q < 0 || q > 1) continue; b.Limb(f(u, j / (float)nv), f(q, (j + 1f) / nv), r, r, c, 3); } } for (int i = 0; i < nu; i++) foreach (float v in new[] { 0f, 1f }) b.Limb(f(i / (float)nu, v), f((i + 1f) / nu, v), r * 2, r * 2, c * .85f, 4);
        }

        static void Ship(Model m, Kind k, Rgb team, int v)
        {
            var b = m.Parts[0].Mesh; switch (k)
            {
                case Kind.FishingBoat: Smack(m, b, team, v); break; case Kind.Ferry: Barge(m, b, team, v); break; case Kind.Cog: WarCog(m, b, team, v); break; case Kind.FireShip: Brander(m, b, team, v); break;
                case Kind.ThunderCog: GreatCog(m, b, team, v); break; case Kind.Longship: DragonBoat(m, b, team, v); break; case Kind.Dromon: Galley(m, b, team, v); break; case Kind.Drekkar: GreatDragon(m, b, team, v); break;
            }
            b.Weigh = null; b.Group();
        }

        // ------------------------------------------------------------ Fischerkahn
        static void Smack(Model m, MeshData b, Rgb team, int v)
        {
            var l = new Lines { Length = 1.42f, Beam = .62f, Draft = .1f, Free = .17f, Bow = .15f, Stern = .08f, RakeBow = .16f, RakeStern = .05f, Fore = 2.1f, Aft = 2.9f, Taper = .82f, Round = .55f }; bool fine = !MeshData.Coarse; const float floor = .06f, mast = .26f; var yard = P(0, 1.0f, mast + .029f);
            Vessel(m, yard, P(0, .24f, -.74f), P(.3f, .2f, 0), .1f, P(0, 0, 0), P(0, 1.16f, mast), P(.33f, .2f, -.02f), P(0, floor, -.1f), .7f); var paint = Painted(team);
            Strakes(b, l, 7, Oak * 1.05f, j => j == 6 ? paint : j == 5 ? Chalk * .92f : null); Inside(b, l, floor, Oak, 9); Deck(b, l, floor, .012f, .988f, Pine * .8f); Rail(b, l, .034f, .024f, Oak * .8f); Stem(b, l, true, .036f, .05f, .06f, DarkWood); Stem(b, l, false, .036f, .05f, .02f, DarkWood);
            // Ruderbänke, Vorpiek mit Tauwerk, Anker
            foreach (float z in new[] { -.42f, .05f, .42f }) Thwart(b, .135f, z, l.Side(l.U(z), .145f, 1).X * .97f, .1f, Pine * (.72f + .1f * z)); Ring(b, P(.05f, floor + .02f, .52f), .07f, .011f, Hemp, 3); if (fine) Anchor(b, P(-.02f, .22f, .54f), .55f, 60);
            Mast(b, mast, floor, 1.12f, .021f); Shrouds(b, l, P(0, 1.04f, mast), mast - .08f, .1f, 1, false); Line(b, P(0, 1.05f, mast), l.At(.985f, 1, 1) + P(0, .05f, 0), 0, .0055f, Tar);
            var at = Square(b, yard, .56f, .66f, .6f, .11f, 5, i => i % 2 == 0 ? team : SailWhite, .014f, .015f); Sheets(m, b, yard, .56f, .66f, .6f, .02f, -.42f, .25f, .2f); Streamer(m, b, P(0, 1.13f, mast), .3f, .075f, team);
            SternRudder(b, P(0, .24f, -.74f), .1f, .15f, .26f, Oak);
            // Riemen liegen längs im Boot, Netzhaufen am Heck mit Korkschwimmern
            foreach (int s in Sides) { b.At(0, 0, 0).Limb(P(s * .17f, .168f, -.5f), P(s * .13f, .170f, .44f), .0105f, .0090f, Pine * .82f, 7); Palm(b, P(s * .131f, .170f, .42f), P(s * .115f, .172f, .63f), P(1, 0, 0), .024f, .007f, Pine * .82f, Pine * .76f); }
            var mesh = new Rgb(.245f, .200f, .128f, Mat.Cloth); foreach (var (x, z, r, h) in new[] { (-.10f, -.50f, .115f, .075f), (.035f, -.53f, .095f, .060f) }) { b.At(x, floor - .008f, z).Blob(r, h, r * .85f, mesh * .42f, 3, .16f, 10); b.At(0, 0, 0); if (fine) Netting(b, (u, w) => { float a = u * MathF.Tau, e = .12f + 1.25f * w, k = 1.03f + .05f * MathF.Sin(a * 5 + w * 6); return P(x + MathF.Cos(a) * MathF.Cos(e) * r * k, floor - .006f + MathF.Sin(e) * h * k, z + MathF.Sin(a) * MathF.Cos(e) * r * .85f * k); }, 13, 6, .0024f, mesh); } if (fine) for (int i = 0; i < 6; i++) { b.At(-.15f + .05f * i, floor + .062f + .012f * (i % 2), -.5f + .03f * (i % 3 - 1), i * 40, 90).Lathe(9, new Rgb(.330f, .205f, .110f, Mat.Bark), 1, 1, (0, 0), (.0165f, .001f), (.0185f, .006f), (.0185f, .014f), (.0165f, .019f), (0, .020f)); b.At(0, 0, 0); }
            // Fangkorb und Eimer
            { var osier = new Rgb(.520f, .390f, .230f, Mat.Wicker); b.At(.12f, floor, .16f).Lathe(14, osier, 1, 1, (.058f, 0), (.072f, .030f), (.079f, .062f), (.078f, .088f)); b.Lathe(14, osier * .5f, 1, 1, (.072f, .088f), (.066f, .030f), (0, .018f)); b.At(0, 0, 0); Woold(b, P(.12f, floor + .088f, .16f), P(0, 1, 0), .072f, 1, .0105f, osier.As(Mat.Straw) * .62f); if (fine) { var bow = new (V3, float, float)[7]; for (int i = 0; i < 7; i++) { float a = i * MathF.PI / 6; bow[i] = (P(.12f - .074f * MathF.Cos(a), floor + .086f + .070f * MathF.Sin(a), .16f), .0052f, .0052f); } b.Tube(osier.As(Mat.Straw) * .56f, 5, bow); } }
            b.At(-.14f, floor, .17f).Lathe(12, Pine * .62f, 1, 1, (.040f, 0), (.052f, .080f), (.046f, .080f), (.037f, .012f), (0, .012f)); foreach (float h in new[] { .014f, .060f }) b.At(-.14f, floor + h, .17f).Lathe(12, Iron * .42f, 1, 1, (.0415f + h * .15f, 0), (.0428f + h * .15f, .0006f), (.0440f + h * .15f, .0094f), (.0425f + h * .15f, .010f)); b.At(0, 0, 0);
            // Außenbords gehängte Bojen, Fang (Load) und das Netz, das eingeholt wird (Gear)
            if (fine) foreach (float z in new[] { -.3f, .24f }) { var p = l.At(l.U(z), 1, -1); b.At(0, 0, 0).Limb(p, p + P(-.022f, -.07f, 0), .004f, .004f, Hemp, 4); b.At(p.X - .03f, p.Y - .11f, p.Z).Lathe(10, paint, 1, 1, (0, -.045f), (.026f, -.03f), (.034f, 0), (.024f, .032f), (0, .042f)); }
            b.Bone = Spars.Load; for (int i = 0; i < (fine ? 22 : 7); i++) { float q = MeshData.Hash(i, 61), w = MeshData.Hash(i, 62); int ring = i / 8; Fish(b, P((q - .5f) * (.34f - .07f * ring), floor + .018f + .024f * ring, -.13f + (w - .5f) * (.32f - .07f * ring)), .115f + .03f * w, 360 * MeshData.Hash(i, 63), 14 * (q - .5f), new Rgb(i % 3 == 0 ? 0x8FA0A8 : i % 3 == 1 ? 0xB8C0C0 : 0x9A9684, Mat.Metal)); }
            b.Bone = Spars.Gear; Netting(b, (u, w) => P(.31f + .09f * MathF.Sin(w * 2.6f) + .03f * MathF.Sin(u * 7 + w * 3), .2f - .42f * w, -.2f + .4f * u + .03f * MathF.Sin(w * 5)), 9, 8, .0032f, mesh * 1.1f); if (fine) for (int i = 0; i < 7; i++) b.At(.335f, .2f, -.19f + .063f * i).Blob(.017f, .015f, .017f, new Rgb(.330f, .205f, .110f, Mat.Bark), 0, 0, 6);
            for (int i = 0; i < 5; i++) Fish(b, P(.4f + .012f * (i % 2), .08f - .055f * i, -.12f + .07f * i), .1f, 80 + 30 * i, 20, new Rgb(0xC0C8C8, Mat.Metal)); b.Bone = Spars.Hull;
            Fisher(m, team, v); m.Rig.Berth[0] = Xf.Move(.0f, floor, -.42f); m.Rig.Berth[1] = Xf.Move(.05f, floor, -.03f) * Xf.Rot(0, 90); m.Height = 1.0f;
        }

        // ------------------------------------------------------------ Lastkahn
        /// <summary>Stehplätze der Fracht an Deck: x, z; Lastkahn zehn, Langschiff sechs.</summary>
        public static readonly V3[] BargeRoom = { P(-.29f, .1f, .74f), P(.29f, .1f, .74f), P(0, .1f, .52f), P(-.3f, .1f, .34f), P(.3f, .1f, .34f), P(0, .1f, .12f), P(-.3f, .1f, -.06f), P(.3f, .1f, -.06f), P(-.17f, .1f, -.4f), P(.2f, .1f, -.42f) };
        public static readonly V3[] DragonRoom = { P(0, .11f, .56f), P(0, .11f, .3f), P(0, .11f, -.18f), P(0, .11f, -.42f), P(0, .11f, -.66f), P(0, .11f, .78f) };
        public static float Aboard => .54f;
        static void Barge(Model m, MeshData b, Rgb team, int v)
        {
            var l = new Lines { Length = 2.3f, Beam = 1.04f, Draft = .12f, Free = .25f, Bow = -.13f, Stern = .13f, RakeBow = .22f, RakeStern = .12f, Fore = 7, Aft = 4.2f, Taper = .6f, Round = .3f, Curve = 5 }; bool fine = !MeshData.Coarse; const float deck = .1f, mast = -.68f; var yard = P(0, 1.42f, mast + .046f); var paint = Painted(team);
            Vessel(m, yard, P(.28f, .36f, -1.08f), P(.5f, .25f, 0), .1f, P(0, 0, 0), P(0, 1.62f, mast), P(0, deck, 1.1f), P(0, 0, 0), .54f);
            Strakes(b, l, 6, Pine * .84f, j => j == 5 ? paint : null, .952f); Transom(b, l, .952f, deck, Pine * .8f); Inside(b, l, deck, Pine * .9f, 13, .006f, .952f); Deck(b, l, deck, .012f, .955f, Pine * .92f); Rail(b, l, .05f, .034f, Oak * .75f, 1, 0, 0, .945f); Rail(b, l, .03f, .05f, Pitch * 1.3f, .62f, .014f, .02f, .952f); Stem(b, l, false, .06f, .06f, .05f, DarkWood);
            // Reling aus Pfosten und Tau, Poller, Scheuerleisten aus Tauwerk
            foreach (int s in Sides) for (int i = 0; i < 6; i++) { float u = .16f + .14f * i; V3 p = l.At(u, 1, s), q = l.At(u + .14f, 1, s); b.At(0, 0, 0).Limb(p, p + P(0, .17f, 0), .016f, .013f, Oak * .8f, 6); if (i < 5) Line(b, p + P(0, .155f, 0), q + P(0, .155f, 0), .022f, .007f); if (fine) b.At(p.X, p.Y + .175f, p.Z).Blob(.02f, .016f, .02f, Oak * .7f, 0, 0, 7); }
            if (fine) foreach (int s in Sides) foreach (float z in new[] { -.55f, 0, .55f }) { var p = l.Side(l.U(z), .14f, s); b.At(0, 0, 0).Limb(p + P(s * .035f, .075f, 0), p + P(s * .04f, -.065f, 0), .034f, .034f, Hemp * .7f, 8); b.Limb(p + P(s * .035f, .075f, 0), l.At(l.U(z), 1, s), .006f, .006f, Hemp, 4); }
            // Bugklappe (Gear), aufrecht gezeichnet; liegt sie am Ufer, geht man über sie an Land
            b.Bone = Spars.Gear; for (int i = 0; i < 5; i++) b.At(0, 0, 0).Beam(P(-.24f + .12f * i, deck + .005f, 1.1f), P(-.24f + .12f * i, deck + .425f + .012f * (i % 2), 1.1f), .115f, .026f, Pine * (.82f + .12f * (i % 2))); foreach (float y in new[] { .05f, .2f, .36f }) b.Beam(P(-.3f, deck + y + .0175f, 1.12f), P(.3f, deck + y + .0175f, 1.12f), .022f, .035f, Oak * .75f); if (fine) foreach (float y in new[] { .067f, .217f, .377f }) for (int i = 0; i < 5; i++) b.At(-.24f + .12f * i, deck + y, 1.134f).Blob(.009f, .009f, .006f, Iron, 0, 0, 5); foreach (int s in Sides) b.At(s * .29f, deck, 1.105f).Box(.035f, .03f, .06f, Iron * .55f); b.Bone = Spars.Hull;
            foreach (int s in Sides) { b.At(0, 0, 0).Beam(P(s * .345f, deck, 1.06f), P(s * .345f, deck + .34f, 1.06f), .055f, .055f, Oak * .8f); b.At(s * .345f, deck + .34f, 1.06f).Cone(.036f, .02f, .03f, 6, Iron * .6f); b.Weigh = p => (Spars.Hull, Spars.Gear, p.Z > 1.075f ? 1 : 0); b.At(0, 0, 0).Limb(P(s * .345f, deck + .32f, 1.06f), P(s * .27f, deck + .4f, 1.115f), .006f, .006f, Hemp, 4); b.Weigh = null; b.Bone = Spars.Hull; }
            // Mast mit kleinem Rahsegel, Fracht achtern
            Mast(b, mast, deck, 1.6f, .034f); Shrouds(b, l, P(0, 1.46f, mast), mast + .14f, .16f, 3, false); Line(b, P(0, 1.5f, mast), P(0, l.Sheer(.02f) + .02f, -1.2f), 0, .006f, Tar);
            Square(b, yard, .86f, .96f, .72f, .15f, 6, i => i == 2 || i == 3 ? SailWhite : team); Sheets(m, b, yard, .86f, .96f, .72f, .03f, -1.02f, .4f, .3f); Streamer(m, b, P(0, 1.6f, mast), .42f, .1f, team);
            Barrel(b, -.33f, deck, -.86f, .075f, .17f); Barrel(b, -.17f, deck, -.95f, .065f, .15f); Crate(b, .33f, deck, -.72f, .16f, 14); Sack(b, .3f, deck + .16f, -.72f, .06f, 2); Ring(b, P(-.33f, deck + .012f, -.62f), .08f, .012f, Hemp, 3); Ring(b, P(.36f, deck + .012f, .93f), .06f, .01f, Hemp, 3);
            // Langes Steuerruder über das Heck
            b.Bone = Spars.Rudder; b.At(0, 0, 0).Limb(P(.24f, .54f, -.86f), P(.32f, .02f, -1.46f), .015f, .014f, Pine, 6); Palm(b, P(.312f, .07f, -1.40f), P(.345f, -.11f, -1.70f), P(0, .86f, -.51f), .062f, .010f, Pine.As(Mat.Timber), Pine.As(Mat.Timber) * .92f); b.Bone = Spars.Hull; b.At(0, 0, 0).Beam(P(.28f, .2f, -1.08f), P(.28f, .37f, -1.08f), .04f, .04f, Oak * .8f);
            // Laterne am Heck
            b.At(0, 0, 0).Limb(P(-.3f, .28f, -1.05f), P(-.3f, .56f, -1.09f), .009f, .008f, Iron * .5f, 5); b.At(-.3f, .56f, -1.09f).Cone(.02f, .026f, .055f, 7, new Rgb(0xFFC86A, Mat.Glow)); b.At(-.3f, .615f, -1.09f).Cone(.034f, .006f, .026f, 7, Iron * .5f);
            Ferrymen(m, team, v);
            m.Rig.Berth[0] = Xf.Move(.12f, deck, -.98f); m.Rig.Berth[1] = Xf.Move(-.4f, deck, .5f) * Xf.Rot(0, -20); m.Height = 1.45f;
        }

        // ------------------------------------------------------------ Kriegskogge
        /// <summary>Kastell: Plattform auf Stützen mit Zinnenwehr aus Bohlen. Die Grundfläche ist vorn w1, hinten w0 breit.</summary>
        static void Castle(MeshData b, float z0, float z1, float w0, float w1, float y, float wall, Rgb wood, Rgb paint, int teeth, float foot, Lines l)
        {
            bool fine = !MeshData.Coarse; float W(float z) => w0 + (w1 - w0) * (z - z0) / (z1 - z0); b.Weigh = null; b.Bone = Spars.Hull; b.At(0, 0, 0); int boards = fine ? 7 : 3; for (int i = 0; i < boards; i++) { float a = z0 + (z1 - z0) * i / boards, e = z0 + (z1 - z0) * (i + 1) / boards, x = W((a + e) / 2) / 2; b.Beam(P(-x, y - .012f, (a + e) / 2), P(x, y - .012f, (a + e) / 2), (e - a) * .95f, .024f, wood * (.84f + .2f * MeshData.Hash(i, 71))); }
            void Side(V3 p, V3 q, int n)
            {
                var d = (q - p).Normalized(); float len = (q - p).Length(), yaw = MathF.Atan2(d.X, d.Z) * 180 / MathF.PI + 90; int from = b.Pos.Count; for (int i = 0; i < 2; i++) b.Beam(p + P(0, wall * (.165f + .312f * i), 0), q + P(0, wall * (.165f + .312f * i), 0), .024f, wall * .300f, wood * (.86f + .24f * MeshData.Hash(from, i + 72)));
                b.Beam(p, q, .04f, .045f, wood * .72f); b.Beam(p + P(0, wall * .645f, 0), q + P(0, wall * .645f, 0), .04f, .02f, wood * .72f); if (fine) foreach (var e in new[] { p, q }) b.Beam(e - P(0, .03f, 0), e + P(0, wall * .72f, 0), .040f, .040f, wood * .66f);
                for (int i = 0; i < n; i++)
                {
                    var c = V3.Mix(p, q, (i + .5f) / n); float w = len / n; b.At(c.X, y + wall * .65f, c.Z, yaw).Beam(P(0, 0, 0), P(0, wall * .42f, 0), w * .6f, .026f, i % 2 == 0 ? paint : wood * 1.08f); if (!fine) continue; b.Beam(P(-w * .33f, wall * .43f, 0), P(w * .33f, wall * .43f, 0), .038f, .014f, wood * .7f);
                    var o = P(d.Z, 0, -d.X) * .0155f; foreach (int s in Sides) foreach (float k in new[] { .13f, .46f }) b.At(c.X + o.X * s, y + wall * k, c.Z + o.Z * s).Blob(.0058f, .0058f, .0058f, Iron * .45f, 0, 0, 5);
                }
                b.At(0, 0, 0);
            }
            V3 A = P(-w0 / 2, y, z0), B = P(w0 / 2, y, z0), C = P(w1 / 2, y, z1), D = P(-w1 / 2, y, z1); Side(A, B, teeth); Side(B, C, teeth); Side(C, D, Math.Max(2, teeth - 1)); Side(D, A, teeth);
            foreach (int s in Sides) foreach (float k in new[] { .08f, .5f, .92f }) { float z = z0 + (z1 - z0) * k; var p = l.Side(l.U(z), foot, s); b.Beam(p * 1f, P(s * W(z) * .47f, y - .02f, z), .042f, .042f, wood * .72f); if (fine && k > .1f && k < .9f) b.Beam(P(s * W(z) * .47f, y - .03f, z - .12f), V3.Mix(p, P(s * W(z) * .47f, y, z), .45f), .026f, .026f, wood * .72f); }
        }
        static void WarCog(Model m, MeshData b, Rgb team, int v)
        {
            var l = new Lines { Length = 2.1f, Beam = .94f, Draft = .2f, Free = .4f, Bow = .16f, Stern = .14f, RakeBow = .3f, RakeStern = .12f, Fore = 2.5f, Aft = 3f, Taper = .72f, Round = .42f }; bool fine = !MeshData.Coarse; const float deck = .22f, mast = .02f; var yard = P(0, 1.86f, mast + .058f); var paint = Painted(team);
            Vessel(m, yard, P(0, .46f, -1.12f), P(.4f, .3f, 0), .1f, P(0, 0, 0), P(0, 2.4f, mast), P(0, 0, 0), P(0, 0, 0), .52f);
            Strakes(b, l, 9, Oak, j => j == 8 ? paint : j == 7 ? Oak * 1.25f : null); Inside(b, l, deck, Oak, 12); Deck(b, l, deck, .012f, .988f, Pine * .86f); Rail(b, l, .046f, .036f, Oak * .72f); foreach (float t in new[] { .56f, .76f }) Rail(b, l, .03f, .04f, Oak * .62f, t, .016f); Stem(b, l, true, .055f, .07f, .1f, DarkWood); Stem(b, l, false, .055f, .07f, .03f, DarkWood);
            // Durchgesteckte Querbalken, Luke, Ladung, Ankerspill
            if (fine) foreach (float z in new[] { -.42f, -.14f, .2f, .5f }) foreach (int s in Sides) { var p = l.Side(l.U(z), .27f, s); b.At(0, 0, 0).Beam(P(p.X - s * .015f, p.Y + .0275f, z), P(p.X + s * .052f, p.Y + .0275f, z), .055f, .055f, DarkWood); }
            Grating(b, P(0, deck + .010f, .36f), .32f, .26f, Oak); Barrel(b, .27f, deck, .16f, .06f, .14f); Barrel(b, .3f, deck, .3f, .055f, .13f); Crate(b, -.28f, deck, .22f, .14f, 10); Ring(b, P(-.26f, deck + .012f, -.22f), .07f, .011f, Hemp, 3);
            Castle(b, -1.24f, -.5f, .66f, .84f, .68f, .22f, Oak * 1.08f, paint, 4, l.Free - .02f, l); Castle(b, .72f, 1.2f, .7f, .36f, .72f, .2f, Oak * 1.08f, paint, 3, l.Free + .02f, l);
            // Leiter zum Achterkastell, Wappenschilde an der Seite, Heckfahne, Laterne
            foreach (int s in Sides) b.At(0, 0, 0).Limb(P(-.16f + s * .06f, deck, -.36f), P(-.16f + s * .06f, .72f, -.5f), .012f, .012f, Pine, 5); if (fine) for (int i = 0; i < 6; i++) b.Limb(P(-.22f, deck + .07f + .075f * i, -.375f - .021f * i), P(-.1f, deck + .07f + .075f * i, -.375f - .021f * i), .008f, .008f, Pine * 1.1f, 4);
            foreach (int s in Sides) for (int i = 0; i < 4; i++) { var p = l.At(l.U(-.3f + .24f * i), .97f, s); b.Group(p.X + s * .035f, p.Y - .02f, p.Z, s * 90); if (fine) Targe(b, .085f, i % 2 == 0 ? paint * 1.15f : Chalk * 1.12f, i % 2 == 0 ? Chalk : paint, -1, false); else b.At(0, 0, 0, 0, 90).Cone(.085f, .07f, .03f, 6, i % 2 == 0 ? paint * 1.15f : Chalk * 1.12f); b.Group(); }
            b.At(0, 0, 0).Limb(P(0, .68f, -1.22f), P(0, 1.28f, -1.32f), .013f, .01f, DarkWood, 6); b.FlagCloth(P(.0f, 1.16f, -1.31f), .3f, .2f, team, SailWhite); b.At(.2f, .9f, -1.25f).Cone(.024f, .03f, .06f, 7, new Rgb(0xFFC86A, Mat.Glow)); b.At(.2f, .96f, -1.25f).Cone(.038f, .006f, .03f, 7, Iron * .5f); b.At(.2f, .885f, -1.25f).Cone(.03f, .03f, .014f, 7, Iron * .5f);
            // Bugspriet, Anker am Kranbalken
            b.At(0, 0, 0).Limb(P(0, .62f, 1.05f), P(0, .92f, 1.6f), .026f, .016f, Pine * .9f, 8); Line(b, P(0, .9f, 1.57f), P(0, 2.2f, mast), 0, .0065f, Tar); foreach (int s in Sides) Anchor(b, l.At(.9f, .82f, s) + P(s * .06f, -.02f, 0), .95f, s * 24);
            Mast(b, mast, deck, 2.36f, .042f); Shrouds(b, l, P(0, 2.02f, mast), mast - .02f, .1f, 5, true); Line(b, P(0, 2.05f, mast), P(0, .9f, -1.2f), 0, .0065f, Tar); Nest(b, 2.0f, mast, .12f, Oak, paint);
            var f = Square(b, yard, 1.2f, 1.34f, 1.02f, .24f, 8, i => i == 0 || i == 7 ? SailWhite : team, .028f, .030f); var hold = Weight(yard, 1.2f, 1.34f, 1.02f); Mark(b, f, hold, .45f, .16f, .55f, .86f, SailWhite); Mark(b, f, hold, .27f, .38f, .73f, .52f, SailWhite); foreach (float u in new[] { .27f, .69f }) Mark(b, f, hold, u, .335f, u + .04f, .565f, SailWhite); foreach (float w in new[] { .13f, .84f }) Mark(b, f, hold, .41f, w, .59f, w + .05f, SailWhite); Sheets(m, b, yard, 1.2f, 1.34f, 1.02f, .04f, -.98f, .36f, .72f);
            Streamer(m, b, P(0, 2.4f, mast), .85f, .13f, team); SternRudder(b, P(0, .46f, -1.12f), .2f, .2f, .3f, Oak * .9f);
            Marksmen(m, team, v);
            m.Rig.Berth[0] = Xf.Move(0, .68f, -.8f); m.Rig.Berth[1] = Xf.Move(0, .72f, .9f); m.Height = 2.2f;
        }
        static Func<V3, (int, int, float)> Weight(V3 yard, float top, float foot, float drop) => p => { float v = (yard.Y - p.Y) / drop, u = 2 * p.X / (top + (foot - top) * v); return (Spars.Cloth, Spars.Belly, MathF.Max(0, 1 - u * u) * Math.Clamp(4 * v * (1.1f - v), 0, 1)); };
    }
}
