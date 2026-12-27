using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>
    /// Sinnbilder der Forschungen: kleine Stillleben für die Befehlsleiste. Der Betrachter steht vorn bei −Z, X zeigt nach rechts, Y nach oben,
    /// jedes Bild passt etwa in einen Würfel mit Kantenlänge 1.
    /// </summary>
    public static partial class Models
    {
        static readonly Rgb Steel = new Rgb(0xCBD5DB, Mat.Metal), Gilt = new Rgb(0xE6B84C, Mat.Metal), Goose = new Rgb(0xF2EDDF, Mat.Cloth), Ember = new Rgb(0xF0671E, Mat.Glow), Blaze = new Rgb(0xFFC65A, Mat.Glow), Verdure = new Rgb(0x6FA043, Mat.Grass), Hewn = new Rgb(0xD2C7AE, Mat.Rock);

        /// <summary>Legt ein fertiges Stück ins Bild: auf Wunsch aufgerichtet (Länge zeigt nach oben), um die Hochachse und um die Blickachse gedreht und um seine Mitte vergrößert.</summary>
        static void Lay(MeshData b, MeshData a, float x, float y, float z, float roll, float s, bool upright = true, bool mirror = false, float yaw = 0)
        {
            V3 lo = P(99, 99, 99), hi = P(-99, -99, -99); foreach (var p in a.Pos) { lo = P(MathF.Min(lo.X, p.X), MathF.Min(lo.Y, p.Y), MathF.Min(lo.Z, p.Z)); hi = P(MathF.Max(hi.X, p.X), MathF.Max(hi.Y, p.Y), MathF.Max(hi.Z, p.Z)); }
            var mid = (lo + hi) * .5f; const float rad = MathF.PI / 180; float c = MathF.Cos(roll * rad), q = MathF.Sin(roll * rad), cy = MathF.Cos(yaw * rad), sy = MathF.Sin(yaw * rad), k = mirror ? -1 : 1;
            V3 R(V3 p) { if (upright) p = P(p.Y * k, p.Z, p.X * k); p = P(p.X * cy + p.Z * sy, p.Y, p.Z * cy - p.X * sy); return P(p.X * c - p.Y * q, p.X * q + p.Y * c, p.Z); }
            for (int i = 0; i < a.Pos.Count; i++) b.Set(R(a.Pos[i] - mid) * s + P(x, y, z), R(a.Nor[i]), a.Col[i], a.Uv[i], 0, 0, 0);
        }
        static MeshData Made(Action<MeshData> a) { var m = new MeshData(); a(m); m.Group(); return m; }
        static void Sparks(MeshData b, float x, float y, float z, int n, float r, int seed)
        {
            for (int i = 0; i < n; i++) { float a = i * 2.4f + seed, d = r * (.35f + .65f * MeshData.Hash(seed, i)); V3 at = P(x + MathF.Cos(a) * d, y + MathF.Sin(a) * d, z), to = at + P(MathF.Cos(a), MathF.Sin(a), 0) * (.03f + .04f * MeshData.Hash(seed, i + 40)); b.At(0, 0, 0).Limb(at, to, .011f, .004f, i % 3 == 0 ? Ember : Blaze, 5); }
        }
        static float Along(float t, params (float t, float v)[] k) { for (int i = 1; i < k.Length; i++) if (t <= k[i].t) { float u = Math.Clamp((t - k[i - 1].t) / (k[i].t - k[i - 1].t), 0, 1); return k[i - 1].v + (k[i].v - k[i - 1].v) * u; } return k[k.Length - 1].v; }

        // ------------------------------------------------------------ Bausteine
        static float Girth(float y) => Along(y, (-.42f, .31f), (-.18f, .265f), (-.04f, .25f), (.16f, .3f), (.28f, .285f), (.36f, .19f), (.4f, .115f));
        /// <summary>Wams ohne Träger: Rumpf mit Halsloch, Schoß und kurzen Ärmeln.</summary>
        static void Jerkin(MeshData b, Rgb c, Rgb sleeve)
        {
            b.At(0, 0, 0).Lathe(24, c, 1, .62f, (0, -.4f), (.295f, -.42f), (.31f, -.41f), (.265f, -.18f), (.25f, -.04f), (.3f, .16f), (.285f, .28f), (.19f, .36f), (.115f, .4f)); b.At(0, .398f, 0).Blob(.108f, .012f, .066f, Dark, 0, 0, 12);
            foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Tube(sleeve, 14, (P(s * .2f, .27f, 0), .1f, .1f), (P(s * .29f, .235f, 0), .115f, .12f), (P(s * .37f, .11f, 0), .108f, .115f), (P(s * .425f, -.03f, 0), .102f, .108f)); b.Limb(P(s * .418f, -.012f, 0), P(s * .43f, -.044f, 0), .112f, .112f, sleeve * .72f, 14); b.Limb(P(s * .43f, -.044f, 0), P(s * .4335f, -.0535f, 0), .092f, .092f, Dark, 14); }
        }
        static void Belt(MeshData b, float y, Rgb c)
        {
            float r = Girth(y) + .004f; b.At(0, y, 0).Lathe(24, c, 1, .62f, (r - .01f, -.034f), (r + .016f, -.032f), (r + .016f, .032f), (r - .01f, .034f)); float z = -(r + .02f) * .62f; b.At(0, 0, 0); foreach (int s in new[] { -1, 1 }) { b.Limb(P(s * .045f, y - .042f, z), P(s * .045f, y + .042f, z), .011f, .011f, Gilt, 6); b.Limb(P(-.045f, y + s * .042f, z), P(.045f, y + s * .042f, z), .011f, .011f, Gilt, 6); }
            b.Limb(P(-.045f, y, z - .008f), P(.05f, y, z - .008f), .009f, .006f, Gilt, 5); b.Beam(P(.05f, y, z + .004f), P(.12f, y - .16f, z + .002f), .035f, .012f, c);
        }
        /// <summary>Pfeil mit kräftigen Federn, Griffmitte im Ursprung, Spitze bei +Z.</summary>
        static MeshData Fletched(Rgb vane, Rgb band) => Made(a =>
        {
            Haft(a, -.5f, .4f, .019f, Wood * 1.2f); Point(a, .4f, .17f, .05f, Steel); a.At(0, 0, -.5f).Blob(.026f, .026f, .03f, band.As(Mat.Planks), 0, 0, 7);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 6; i++) { float t = i / 6f, u = (i + 1) / 6f; float W(float q) => .012f + .088f * MathF.Sin(MathF.Min(1, .25f + (1 - q) * 1.1f) * 1.5708f) * MathF.Min(1, (1 - q) * 2.2f); a.At(0, 0, 0).Slab(P(0, s * .012f, -.46f + .3f * t), P(0, s * W(t), -.5f + .3f * t), P(0, s * W(u), -.503f + .3f * u), P(0, s * .012f, -.46f + .3f * u), .007f, P(1, 0, -.3f), vane * (i % 2 == 0 ? 1 : .86f), vane * .8f); }
            foreach (float z in new[] { -.475f, -.17f }) for (int i = 0; i < 3; i++) a.At(0, 0, z + i * .014f, 0, 90).Lathe(8, band, 1, 1, (.017f, 0), (.0245f, .003f), (.0245f, .009f), (.017f, .012f));
        });
        /// <summary>Breite Pfeilspitze mit Grat und Widerhaken.</summary>
        static MeshData Broadhead() => Made(a =>
        {
            Haft(a, -.42f, .06f, .032f, Wood * 1.1f); a.At(0, 0, 0).Limb(P(0, 0, -.06f), P(0, 0, .16f), .047f, .034f, Iron * .8f, 9); foreach (float z in new[] { -.05f, .0f }) a.At(0, 0, z, 0, 90).Lathe(9, Iron * .55f, 1, 1, (.04f, 0), (.055f, .004f), (.055f, .018f), (.04f, .022f));
            V3 tip = P(0, 0, .56f), notch = P(0, 0, .09f), core = P(0, 0, .22f); foreach (int s in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { V3 barb = P(0, s * .19f, -.03f), belly = P(0, s * .15f, .16f), ridge = P(f * .04f, 0, .16f); a.At(0, 0, 0).Triangle(tip, belly, ridge, core - P(f * .1f, 0, 0), Steel * 1.05f); a.Triangle(belly, barb, ridge, core - P(f * .1f, 0, 0), Steel * .95f); a.Triangle(barb, notch, ridge, core - P(f * .1f, 0, 0), Steel * .8f); }
            for (int i = 0; i < 6; i++) a.At(0, 0, -.32f + i * .02f, 0, 90).Lathe(9, Rope, 1, 1, (.03f, 0), (.039f, .003f), (.039f, .014f), (.03f, .018f));
        });
        static MeshData Beast(Coat coat, Rgb team, int v) { var m = new Model(); m.Parts.Add(new Part()); Steed(m, coat, new Tack { Team = team, Leather = Leather * .6f, Metal = Brass, Saddle = Leather * .8f, Pommel = Paint(team), Blanket = team, BlanketHem = Linen, War = true }, v); return m.Parts[0].Mesh; }
        static void Sprig(MeshData b, V3 p, V3 q, int n, float size, Rgb c)
        {
            b.At(0, 0, 0).Limb(p, q, .011f, .006f, c * .7f, 5); var d = (q - p).Normalized(); var side = P(-d.Y, d.X, 0);
            for (int i = 0; i <= n; i++) { float t = .25f + .75f * i / n, l = size * (1.15f - .5f * t); V3 o = V3.Mix(p, q, t); if (i == n) { b.Blade(o, o + d * (l * .5f), o + d * l, side, .008f, l * .24f, P(0, .45f, -.9f), c * 1.1f); break; } foreach (int s in new[] { -1, 1 }) { var e = (side * s + d * .75f).Normalized(); b.Blade(o, o + e * (l * .5f) + P(0, 0, -.02f), o + e * l, P(-e.Y, e.X, 0), .008f, l * .25f, P(s * .3f, .4f, -.9f), c * (s > 0 ? 1.05f : .85f)); } }
        }
        static void Daisy(MeshData b, float x, float y, float z, float r) { for (int i = 0; i < 9; i++) { float a = i * .698f; b.At(x + MathF.Cos(a) * r * .68f, y + MathF.Sin(a) * r * .68f, z).Blob(r * .36f, r * .36f, r * .12f, Goose, 0, 0, 7); } b.At(x, y, z - r * .1f).Blob(r * .36f, r * .36f, r * .22f, new Rgb(0xEDB62E), 0, 0, 8); }

        // ------------------------------------------------------------ Bilder
        public static MeshData Emblem(Tech t, Rgb team)
        {
            var b = new MeshData(); switch (t)
            {
                case Tech.Era2: // Wehrturm mit Banner
                    b.At(0, -.52f, 0).Block(.66f, .12f, .56f, Rock, 4, .05f); b.At(0, -.42f, 0).Box(.52f, .62f, .42f, Stone, .94f); b.At(0, .2f, 0).Box(.62f, .08f, .52f, Stone * 1.06f); for (int i = -1; i < 2; i++) foreach (int s in new[] { -1, 1 }) { b.At(i * .235f, .28f, s * .21f).Box(.13f, .14f, .09f, Stone * 1.06f); b.At(s * .265f, .28f, i * .2f).Box(.09f, .14f, .11f, Stone); }
                    b.At(0, -.42f, -.216f).Box(.2f, .24f, .02f, Dark); b.At(0, -.18f, -.216f, 0, 90).Lathe(16, Dark, 1, 1, (0, -.01f), (.1f, -.01f), (.1f, .01f), (0, .01f)); for (int i = 0; i < 9; i++) { float a = i * .3927f, c = MathF.Cos(a), s = MathF.Sin(a); b.At(c * .125f, -.2f + s * .125f, -.222f).Block(.052f, .05f, .03f, Stone * 1.12f, i, .06f); }
                    foreach (int s in new[] { -1, 1 }) b.At(s * .15f, -.02f, -.206f).Box(.032f, .14f, .012f, Dark); b.At(0, 0, 0).Limb(P(-.02f, .2f, 0), P(-.02f, .74f, 0), .02f, .015f, DarkWood, 7); b.At(-.02f, .75f, 0).Blob(.03f, .03f, .03f, Gilt, 0, 0, 8); b.At(0, 0, 0).FlagCloth(P(-.01f, .56f, 0), .46f, .28f, team, Goose); break;
                case Tech.Era3: // Krone
                    b.At(0, -.28f, 0).Lathe(30, Gilt, 1, .8f, (.35f, 0), (.41f, .0f), (.42f, .03f), (.4f, .05f), (.4f, .15f), (.42f, .17f), (.41f, .2f), (.37f, .2f), (.36f, 0)); b.At(0, -.02f, 0).Blob(.35f, .33f, .28f, new Rgb(0x9C2530, Mat.Cloth), 2, .05f, 16);
                    for (int i = 0; i < 8; i++) { float a = i * .7854f + .3927f, c = MathF.Cos(a), s = MathF.Sin(a); V3 o = P(c * .395f, -.1f, s * .316f), e = P(c * .435f, .15f, s * .348f); b.At(0, 0, 0).Limb(o, e, .062f, .022f, Gilt, 7); b.At(e.X, e.Y + .02f, e.Z).Blob(.042f, .042f, .042f, Gilt * 1.08f, 0, 0, 9); }
                    for (int k = 0; k < 2; k++) for (int i = 0; i < 12; i++) { V3 A(float q) { float w = q * MathF.PI / 12, r = MathF.Cos(w) * .4f, h = -.1f + MathF.Sin(w) * .46f; return k == 0 ? P(r, h, 0) : P(0, h, r * .8f); } b.At(0, 0, 0).Beam(A(i), A(i + 1), .055f, .02f, Gilt); }
                    b.At(0, .41f, 0).Blob(.065f, .065f, .065f, Gilt, 0, 0, 12); b.At(0, 0, 0).Beam(P(0, .45f, 0), P(0, .62f, 0), .035f, .03f, Gilt); b.Beam(P(-.062f, .555f, 0), P(.062f, .555f, 0), .03f, .035f, Gilt);
                    for (int i = -3; i < 4; i++) { float a = -1.5708f + i * .42f; b.At(MathF.Cos(a) * .405f, -.18f, MathF.Sin(a) * .324f, 90 - a * 57.3f).Blob(.036f, .042f, .026f, i % 3 == 0 ? new Rgb(0xD2283A) : i % 3 == 1 || i % 3 == -2 ? new Rgb(0x2E74D8) : new Rgb(0x2FAE62), 0, 0, 9); } break;
                case Tech.Blades1: // Klinge am Schleifstein
                    b.At(.16f, -.2f, .09f, 0, 90).Lathe(30, Rock * 1.12f, 1, 1, (0, -.075f), (.27f, -.075f), (.295f, -.055f), (.295f, .055f), (.27f, .075f), (0, .075f)); b.At(.16f, -.2f, .01f, 0, 90).Lathe(12, DarkWood * 1.3f, 1, 1, (0, -.03f), (.06f, -.03f), (.06f, .02f), (0, .02f)); b.At(0, 0, 0).Limb(P(.16f, -.2f, -.03f), P(.29f, -.3f, -.03f), .022f, .022f, Iron * .7f, 7); b.Limb(P(.29f, -.3f, -.03f), P(.29f, -.3f, -.12f), .026f, .026f, Wood, 8);
                    foreach (int s in new[] { -1, 1 }) b.Beam(P(.16f + s * .3f, -.6f, .08f), P(.16f + s * .03f, -.2f, .19f), .055f, .05f, DarkWood * 1.2f); b.Beam(P(-.1f, -.52f, .1f), P(.42f, -.52f, .1f), .045f, .05f, DarkWood); Lay(b, Made(Blade), -.1f, .07f, -.06f, -45, 1.85f); Sparks(b, -.02f, .0f, -.12f, 13, .17f, 3); break;
                case Tech.Blades2: // Glühende Klinge auf dem Amboss
                    b.At(0, -.62f, 0).Lathe(18, new Rgb(0x7E5E42, Mat.Bark), 1, .85f, (0, 0), (.27f, 0), (.25f, .19f), (0, .19f)); b.At(0, -.43f, 0).Box(.4f, .08f, .28f, Iron * .5f, .85f); b.At(0, -.35f, 0).Box(.2f, .13f, .18f, Iron * .5f); b.At(.05f, -.22f, 0).Box(.52f, .15f, .24f, Iron * .7f); b.At(0, 0, 0).Limb(P(-.2f, -.145f, 0), P(-.47f, -.105f, 0), .072f, .012f, Iron * .7f, 10); b.At(.05f, -.075f, 0).Box(.52f, .012f, .24f, Steel);
                    Lay(b, Made(a => { a.At(0, 0, 0).Limb(P(0, 0, -.24f), P(0, 0, .02f), .022f, .03f, Iron * .6f, 7); a.At(0, 0, 0, 0, 90).Lathe(4, Ember, .45f, 1, (.03f, 0), (.052f, .05f), (.052f, .2f)); a.At(0, 0, .2f, 0, 90).Lathe(4, Blaze, .45f, 1, (.052f, 0), (.048f, .26f), (.036f, .35f), (0, .46f)); }), .07f, -.03f, -.04f, -90, 1);
                    Lay(b, ToolOf(Job.Hammer), .1f, .29f, -.03f, 62, 2.5f); Sparks(b, .0f, .02f, -.1f, 15, .22f, 8); break;
                case Tech.Armor1: // Gesteppter Lederwams
                    {
                        var c = new Rgb(0x9A6640, Mat.Leather); Jerkin(b, c, c * .86f); Belt(b, -.1f, new Rgb(0x4A3022, Mat.Leather)); b.At(0, 0, 0).Beam(P(0, .37f, -.1f), P(0, .02f, -.17f), .02f, .02f, Dark); for (int i = 0; i < 5; i++) { float y = .06f + i * .062f, z = -Girth(y) * .62f - .006f; foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Limb(P(-s * .04f, y - .022f, z), P(s * .04f, y + .022f, z), .008f, .008f, Goose, 5); b.At(s * .045f, y + .022f, z).Blob(.011f, .011f, .008f, Brass, 0, 0, 6); } }
                        foreach (int s in new[] { -1, 1 }) for (int k = 1; k < 4; k++) for (int i = 0; i < 12; i++) { float y = -.37f + i * .058f, a = -1.5708f + s * k * .36f, r = Girth(y) + .002f; if (y > -.15f && y < -.05f) continue; float r2 = Girth(y + .032f) + .002f; b.At(0, 0, 0).Limb(P(MathF.Cos(a) * r, y, MathF.Sin(a) * r * .62f), P(MathF.Cos(a) * r2, y + .032f, MathF.Sin(a) * r2 * .62f), .006f, .006f, Goose * .82f, 4); }
                        for (int i = 0; i < 26; i++) { float a = i * .2417f; b.At(MathF.Cos(a) * .311f, -.39f, MathF.Sin(a) * .193f).Blob(.013f, .013f, .013f, Brass, 0, 0, 6); } break;
                    }
                case Tech.Armor2: // Schuppen über dunklem Leder
                    {
                        var c = new Rgb(0x4E3B2E, Mat.Leather); Jerkin(b, c, c); for (int i = 0; i < 10; i++)
                        {
                            float y = .27f - i * .072f, r = Girth(y) + .012f; int n = 24; for (int j = 0; j < n; j++) { float a = (j + (i % 2) * .5f) * MathF.PI * 2 / n, s = MathF.Sin(a), u = MathF.Cos(a); if (s > .3f) continue; float yaw = MathF.Atan2(u, s / .62f) * 57.3f; b.At(u * r, y - .01f, s * r * .62f, yaw, -9).Blob(.043f, .052f, .014f, Steel * (.78f + .24f * MeshData.Hash(i * 31 + j, 7)), 0, 0, 8); b.At(u * (r + .013f), y + .012f, s * (r + .013f) * .62f).Blob(.006f, .006f, .006f, Gilt, 0, 0, 5); }
                        }
                        Belt(b, -.1f, new Rgb(0x6A4630, Mat.Leather)); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float q = i / 3f; b.At(s * (.27f + .12f * q), .235f - .2f * q, 0, 0, 0).Blob(.125f - .012f * q, .075f, .135f - .012f * q, Steel * (1 - .08f * (i % 2)), 0, 0, 12); }
                        b.At(0, .3f, 0).Lathe(20, team, 1, .75f, (.215f, 0), (.2f, .035f), (.135f, .085f), (.118f, .115f), (.1f, .115f)); break;
                    }
                case Tech.Arrows1: Lay(b, Fletched(team, Goose), -.23f, 0, .03f, 180 + 25, 1); Lay(b, Fletched(team, Goose), .23f, 0, .03f, 180 - 25, 1); Lay(b, Fletched(Goose, team), 0, .02f, -.05f, 180, 1.06f); break;
                case Tech.Arrows2: Lay(b, Broadhead(), -.24f, -.05f, .06f, 34, .82f); Lay(b, Broadhead(), .24f, -.05f, .06f, -34, .82f); Lay(b, Broadhead(), 0, .06f, -.05f, 0, 1.02f); break;
                case Tech.Tools1: Lay(b, ToolOf(Job.Axe), -.02f, 0, -.06f, 38, 1.75f); Lay(b, ToolOf(Job.Pick), .02f, 0, .06f, -38, 1.75f, mirror: true); break;
                case Tech.Tools2: // Kraxe mit Holz und Sack
                    foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(s * .24f, -.56f, .06f), P(s * .17f, .54f, .12f), .06f, .05f, DarkWood * 1.25f); b.Beam(P(s * .22f, -.36f, .05f), P(s * .22f, -.36f, -.3f), .05f, .05f, DarkWood * 1.25f); b.Beam(P(s * .22f, -.5f, .04f), P(s * .22f, -.37f, -.26f), .035f, .035f, DarkWood); }
                    foreach (float y in new[] { -.44f, .1f, .46f }) b.At(0, 0, 0).Limb(P(-.26f, y, .08f), P(.26f, y, .08f), .024f, .024f, Wood, 7); for (int i = 0; i < 4; i++) b.Beam(P(-.25f, -.33f, -.03f - i * .08f), P(.25f, -.33f, -.03f - i * .08f), .06f, .022f, Wood);
                    for (int i = 0; i < 7; i++) { float y = i < 4 ? -.24f : -.12f, z = i < 4 ? .02f - i * .105f : -.03f - (i - 4) * .105f, k = .03f * (MeshData.Hash(i, 2) - .5f); b.At(0, 0, 0).Limb(P(-.36f + k, y, z), P(.36f + k, y, z), .062f, .058f, new Rgb(0x86644A, Mat.Bark), 9); foreach (int s in new[] { -1, 1 }) b.At(s * .365f + k, y, z).Blob(.02f, .054f, .054f, new Rgb(0xE3BE88), 0, 0, 9); }
                    Sack(b, 0, -.06f, -.1f, .235f, 5); b.At(0, 0, 0); foreach (int s in new[] { -1, 1 }) { b.Limb(P(s * .2f, -.34f, -.36f), P(s * .2f, -.07f, -.33f), .013f, .013f, Rope, 5); b.Limb(P(s * .2f, -.07f, -.33f), P(s * .18f, .02f, .08f), .013f, .013f, Rope, 5); } break;
                case Tech.Herbs: // Mörser mit frischen Kräutern
                    b.At(.06f, -.52f, 0).Lathe(26, new Rgb(0xD6D0C2, Mat.Plaster), 1, 1, (0, 0), (.2f, 0), (.215f, .03f), (.2f, .05f), (.13f, .08f), (.14f, .11f), (.24f, .2f), (.3f, .33f), (.315f, .41f), (.335f, .43f), (.325f, .455f), (.29f, .455f), (.265f, .39f), (0, .37f)); b.At(.06f, -.115f, 0).Blob(.265f, .06f, .265f, Verdure * .85f, 3, .16f, 14); foreach (float y in new[] { -.24f, -.21f }) b.At(.06f, y, 0).Lathe(26, Gilt, 1, 1, (.265f + (y + .24f) * .5f, 0), (.292f + (y + .24f) * .4f, .003f), (.292f + (y + .24f) * .4f, .011f), (.265f + (y + .24f) * .5f, .014f));
                    b.At(0, 0, 0).Limb(P(.1f, -.14f, -.02f), P(.36f, .4f, .02f), .058f, .034f, Wood * 1.15f, 12); b.At(.372f, .425f, .02f).Blob(.056f, .056f, .056f, Wood * 1.25f, 0, 0, 12); Sprig(b, P(-.02f, -.12f, -.1f), P(-.26f, .5f, -.04f), 4, .25f, Verdure); Sprig(b, P(.05f, -.1f, .05f), P(.03f, .56f, .1f), 4, .23f, Verdure * 1.12f); Sprig(b, P(-.1f, -.12f, -.16f), P(-.44f, .16f, -.16f), 3, .22f, Verdure * .92f);
                    Daisy(b, -.33f, -.36f, -.22f, .12f); Daisy(b, -.17f, -.47f, -.32f, .095f); Daisy(b, .24f, -.04f, -.22f, .085f); break;
                case Tech.Pikes: // Gekreuzte Langspieße mit Wimpeln
                    foreach (int s in new[] { -1, 1 }) Lay(b, Made(a =>
                        {
                            Haft(a, -.62f, .3f, .023f, Wood * 1.1f); a.At(0, 0, .28f, 0, 90).Lathe(4, Steel, .42f, 1, (.03f, 0), (.072f, .12f), (.05f, .26f), (0, .42f)); a.At(0, 0, 0).Limb(P(0, 0, .16f), P(0, 0, .32f), .036f, .03f, Iron * .75f, 8); foreach (int f in new[] { -1, 1 }) a.Limb(P(0, 0, .285f), P(0, f * .1f, .335f), .017f, .006f, Iron, 6);
                            for (int i = 0; i < 10; i++) { float q = i * .6283f; a.Limb(P(MathF.Cos(q) * .026f, MathF.Sin(q) * .026f, .17f), P(MathF.Cos(q) * .062f, MathF.Sin(q) * .062f, .045f), .017f, .004f, team.As(Mat.Fur) * (i % 2 == 0 ? 1 : .8f), 5); }
                            foreach (float z in new[] { -.5f, -.3f }) for (int i = 0; i < 4; i++) a.At(0, 0, z + i * .022f, 0, 90).Lathe(8, Leather, 1, 1, (.02f, 0), (.03f, .003f), (.03f, .016f), (.02f, .02f));
                        }), 0, 0, s * .05f, s * 30, 1, mirror: s > 0); b.At(0, -.02f, -.1f).Blob(.05f, .05f, .02f, Brass, 0, 0, 10); break;
                case Tech.Drill: // Übungspuppe mit Schild und Schwert
                    b.At(0, 0, 0).Limb(P(0, -.6f, .02f), P(0, .32f, .02f), .045f, .04f, DarkWood * 1.2f, 9); foreach (int s in new[] { -1, 1 }) { b.Beam(P(s * .32f, -.58f, .02f), P(0, -.56f, .02f), .06f, .06f, DarkWood); b.Beam(P(s * .24f, -.56f, .02f), P(0, -.3f, .02f), .04f, .04f, DarkWood); }
                    b.Limb(P(-.4f, .12f, .02f), P(.4f, .15f, .02f), .034f, .034f, DarkWood * 1.2f, 8); b.At(0, -.3f, 0).Lathe(18, Straw, 1, .8f, (0, 0), (.15f, .0f), (.19f, .07f), (.165f, .22f), (.215f, .42f), (.15f, .52f), (0, .54f)); foreach (float y in new[] { -.2f, -.06f, .1f }) b.At(0, y, 0).Lathe(18, Rope * .75f, 1, .8f, (.15f, 0), (y > 0 ? .222f : y > -.1f ? .182f : .194f, .004f), (y > 0 ? .222f : y > -.1f ? .182f : .194f, .022f), (.15f, .026f));
                    for (int i = 0; i < 22; i++) { float a = i * 2.4f, c = MathF.Cos(a), s = MathF.Sin(a); b.At(0, 0, 0).Limb(P(c * .13f, -.28f, s * .1f), P(c * .2f, -.4f - .03f * (i % 3), s * .15f), .014f, .004f, Straw * (.85f + .05f * (i % 5)), 4); foreach (int e in new[] { -1, 1 }) if (i < 9) b.Limb(P(e * .37f, .135f, .02f), P(e * (.47f + .02f * (i % 3)), .135f + c * .07f, .02f + s * .07f), .02f, .005f, Straw * (.9f + .05f * (i % 4)), 4); }
                    b.At(0, .37f, 0).Blob(.125f, .145f, .12f, Cloth * 1.1f, 3, .04f, 14); foreach (int s in new[] { -1, 1 }) foreach (int d in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(s * .048f - .022f, .39f - d * .022f, -.121f), P(s * .048f + .022f, .39f + d * .022f, -.121f), .012f, .012f, Dark); b.At(0, .455f, 0).Lathe(18, Iron * .9f, 1, 1, (.125f, -.012f), (.205f, -.02f), (.21f, -.008f), (.135f, .014f), (.12f, .06f), (.06f, .115f), (0, .125f));
                    b.Group(0, 0, 0, 180); Shield(b, .29f, -.03f, .1f, .2f, team); b.Group(); Lay(b, Made(Blade), .32f, .06f, -.16f, 28, 1.55f); break;
                case Tech.Windlass: // Armbrust von oben mit Winde
                    Lay(b, Made(a =>
                    {
                        a.At(0, 0, 0).Beam(P(0, -.52f, 0), P(0, .4f, 0), .085f, .08f, Wood * 1.05f); a.Beam(P(0, -.04f, -.043f), P(0, .4f, -.043f), .03f, .012f, DarkWood * .7f); a.At(0, -.05f, -.045f).Blob(.036f, .036f, .024f, Brass, 0, 0, 9);
                        V3 B(float q) => P(.5f * q, .36f - .17f * q * q, 0); for (int i = 0; i < 14; i++) { float u = i / 7f - 1, w = (i + 1) / 7f - 1; a.At(0, 0, 0).Limb(B(u), B(w), .038f - .02f * MathF.Abs(u), .038f - .02f * MathF.Abs(w), i % 2 == 0 ? new Rgb(0x6E4A30, Mat.Planks) : new Rgb(0x7A5436, Mat.Planks), 8); }
                        for (int i = 0; i < 4; i++) foreach (int s in new[] { -1, 1 }) a.Limb(P(s * (.045f + .022f * i), .3f, -.02f), P(s * (.045f + .022f * i), .415f, -.02f), .013f, .013f, Rope, 5); foreach (int s in new[] { -1, 1 }) a.Limb(B(s), P(0, -.05f, -.05f), .009f, .009f, Goose, 5);
                        a.Limb(P(0, -.03f, -.062f), P(0, .47f, -.062f), .016f, .016f, Wood * 1.3f, 7); a.At(0, .47f, -.062f).Lathe(4, Steel, 1, .5f, (.02f, 0), (.045f, .05f), (0, .15f)); foreach (int s in new[] { -1, 1 }) a.At(0, 0, 0).Slab(P(s * .012f, .02f, -.066f), P(s * .055f, -.01f, -.066f), P(s * .055f, .1f, -.066f), P(s * .012f, .14f, -.066f), .008f, P(0, 0, 1), team, team);
                        for (int i = 0; i < 10; i++) { float q = i * .6283f - .3f, w = q + .6283f; a.Limb(P(MathF.Cos(q) * .075f, .49f + MathF.Sin(q) * .075f, .015f), P(MathF.Cos(w) * .075f, .49f + MathF.Sin(w) * .075f, .015f), .014f, .014f, Iron * .8f, 6); }
                        a.Limb(P(-.24f, -.4f, -.07f), P(.24f, -.4f, -.07f), .026f, .026f, Iron * .8f, 8); a.Limb(P(-.07f, -.4f, -.07f), P(.07f, -.4f, -.07f), .06f, .06f, DarkWood * 1.3f, 12); foreach (int s in new[] { -1, 1 }) { a.Limb(P(s * .24f, -.4f, -.07f), P(s * .24f, -.4f + s * .17f, -.07f), .022f, .022f, Iron * .8f, 7); a.Limb(P(s * .23f, -.4f + s * .17f, -.07f), P(s * .37f, -.4f + s * .17f, -.07f), .032f, .032f, Wood * 1.15f, 9); a.Limb(P(s * .035f, -.36f, -.1f), P(s * .02f, -.07f, -.075f), .01f, .01f, Rope, 5); }
                    }), 0, 0, 0, -32, 1, false); break;
                case Tech.Horseshoes: // Hufeisen mit Nägeln
                    {
                        V3 H(float a, float r) => P(MathF.Cos(a) * r, MathF.Sin(a) * r * 1.14f - .02f, 0); const int n = 26; for (int i = 0; i < n; i++)
                        {
                            float q = (-62 + 304f * i / n) * MathF.PI / 180, w = (-62 + 304f * (i + 1) / n) * MathF.PI / 180; float In(float a) { float g = MathF.Abs(a - MathF.PI / 2) / 2.65f; return .245f + .03f * g * g; } float Ou(float a) { float g = MathF.Abs(a - MathF.PI / 2) / 2.65f; return .47f - .075f * g * g; }
                            b.At(0, 0, 0).Slab(H(q, In(q)), H(q, Ou(q)), H(w, Ou(w)), H(w, In(w)), .085f, P(0, 0, 1), Iron * 1.02f, Iron * .75f); float m = .5f; float M(float a, float d) => In(a) + (Ou(a) - In(a)) * (m + .12f) + d; if (i > 2 && i < n - 3) b.Slab(P(0, 0, -.084f) + H(q, M(q, -.022f)), P(0, 0, -.084f) + H(q, M(q, .022f)), P(0, 0, -.084f) + H(w, M(w, .022f)), P(0, 0, -.084f) + H(w, M(w, -.022f)), .004f, P(0, 0, 1), Iron * .5f, Iron * .5f);
                        }
                        foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float a = MathF.PI / 2 + s * (.55f + i * .5f), g = MathF.Abs(a - MathF.PI / 2) / 2.65f, r = .245f + .03f * g * g + (.225f - .105f * g * g) * .62f; var o = H(a, r); b.At(o.X, o.Y, -.09f).Box(.045f, .045f, .012f, Dark); if (i % 2 == 0) b.At(o.X, o.Y + .0225f, -.1f).Blob(.032f, .032f, .022f, Steel, 0, 0, 7); }
                        for (int i = 0; i < 3; i++) { float x = -.12f + i * .12f; b.At(0, 0, 0).Limb(P(x, -.1f + .03f * (i % 2), -.05f), P(x + .02f * (i - 1), .16f, -.05f), .004f, .017f, Steel, 6); b.At(x + .02f * (i - 1), .165f, -.05f).Box(.055f, .035f, .055f, Steel * .9f, .8f); } break;
                    }
                case Tech.Breeding: // Stute mit Fohlen
                    Lay(b, Beast(Coat.Bay(0), team, 0), .06f, .08f, .12f, 0, .92f, false, yaw: -72); Lay(b, Beast(Coat.Palomino(1), Goose, 1), -.2f, -.17f, -.34f, 0, .5f, false, yaw: -62); b.At(0, -.46f, 0).Lathe(26, new Rgb(0x7FA04C, Mat.Grass), 1, .6f, (0, -.05f), (.56f, -.05f), (.6f, -.01f), (0, .01f)); break;
                case Tech.Ladders: // Leiter an der Zinnenmauer
                    b.At(.16f, -.58f, .16f).Box(.72f, .78f, .26f, Stone); b.At(.16f, .2f, .16f).Box(.8f, .07f, .34f, Stone * 1.08f); for (int i = 0; i < 3; i++) b.At(-.11f + i * .27f, .27f, .16f).Box(.16f, .2f, .3f, Stone * 1.04f); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Limb(P(-.3f + s * .135f, -.62f, -.32f), P(.02f + s * .115f, .66f, -.06f), .031f, .027f, Wood * 1.1f, 8);
                    for (int i = 0; i < 9; i++) { float k = .07f + i * .105f; V3 o = V3.Mix(P(-.3f, -.62f, -.32f), P(.02f, .66f, -.06f), k); b.At(0, 0, 0).Limb(o - P(.165f - .02f * k, 0, 0), o + P(.165f - .02f * k, 0, 0), .023f, .023f, Wood * 1.3f, 7); foreach (int s in new[] { -1, 1 }) b.At(o.X + s * (.135f - .02f * k), o.Y, o.Z - .012f).Blob(.036f, .028f, .03f, Rope, 1, .08f, 7); } b.At(0, 0, 0); foreach (int s in new[] { -1, 1 }) b.Limb(P(.02f + s * .115f, .66f, -.06f), P(.02f + s * .115f, .64f, .12f), .02f, .012f, Iron * .7f, 7); break;
                case Tech.Frames: // Fachwerk mit Eisenbeschlag
                    foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(-.5f, s * .4f, 0), P(.5f, s * .4f, 0), .14f, .14f, Wood); b.Beam(P(s * .4f, -.5f, -.01f), P(s * .4f, .5f, -.01f), .14f, .15f, Wood * .92f); b.Beam(P(-.36f, -.36f * s, .02f * s), P(.36f, .36f * s, .02f * s), .1f, .11f, DarkWood * 1.35f); }
                    foreach (int s in new[] { -1, 1 }) foreach (int q in new[] { -1, 1 }) { b.At(s * .4f, q * .4f - .1f, -.095f).Box(.2f, .2f, .024f, Iron * .75f); b.At(s * .26f, q * .4f - .04f, -.09f).Box(.16f, .08f, .02f, Iron * .7f); b.At(s * .4f, q * .26f - .08f, -.095f).Box(.08f, .16f, .02f, Iron * .7f); foreach (var (x, y) in new[] { (0f, 0f), (-.13f * s, 0f), (0f, -.13f * q) }) b.At(s * .4f + x, q * .4f + y, -.112f).Blob(.03f, .03f, .022f, Steel, 0, 0, 9); }
                    b.At(0, -.1f, -.075f).Box(.2f, .2f, .024f, Iron * .75f); b.At(0, 0, -.095f).Blob(.045f, .045f, .03f, Steel, 0, 0, 10); break;
                case Tech.Powder: // Pulverfass mit Lunte
                    Barrel(b, -.1f, -.52f, .04f, .3f, .7f); b.At(-.1f, .175f, .04f).Lathe(12, DarkWood, 1, 1, (0, 0), (.05f, 0), (.045f, .035f), (0, .035f)); { V3 F(float q) => P(-.1f + .4f * q, .2f + .4f * MathF.Sin(q * 2.2f) - .1f * q, .04f - .08f * q); for (int i = 0; i < 9; i++) b.At(0, 0, 0).Limb(F(i / 9f), F((i + 1) / 9f), .017f, .017f, Rope * .9f, 6); var e = F(1); b.At(e.X, e.Y, e.Z).Blob(.038f, .038f, .038f, Blaze, 0, 0, 9); Sparks(b, e.X, e.Y, e.Z - .03f, 14, .15f, 5); }
                    foreach (var (x, y, z) in new[] { (.27f, -.42f, -.12f), (.47f, -.42f, -.02f), (.36f, -.255f, -.05f) }) { b.At(x, y, z).Blob(.108f, .108f, .108f, Iron * .55f, 1, 0, 16); } b.At(-.26f, -.52f, -.36f).Lathe(16, new Rgb(0x2B2A2C, Mat.Dirt), 1, .8f, (0, 0), (.22f, 0), (.17f, .04f), (.07f, .12f), (0, .14f)); for (int i = 0; i < 12; i++) { float a = i * 2.4f; b.At(-.26f + MathF.Cos(a) * .24f, -.51f, -.36f + MathF.Sin(a) * .18f).Blob(.014f, .012f, .014f, new Rgb(0x2B2A2C), i, .2f, 5); } break;
                case Tech.Nets: // Netz voller Fische
                    {
                        V3 N(float u, float v) => P((u - .5f) * (1.0f - .12f * v), .43f - .11f * MathF.Sin(MathF.PI * u) - v * (.62f + .24f * MathF.Sin(MathF.PI * u)), -.2f * MathF.Sin(MathF.PI * u) * MathF.Sin(MathF.PI * MathF.Min(1, .12f + v * .85f))); foreach (int s in new[] { -1, 1 }) { b.At(0, 0, 0).Limb(P(s * .52f, -.6f, .02f), P(s * .5f, .56f, .02f), .03f, .026f, DarkWood * 1.3f, 8); b.At(s * .5f, .43f, .02f).Lathe(8, Rope, 1, 1, (.026f, -.04f), (.043f, -.036f), (.043f, .036f), (.026f, .04f)); }
                        const int nu = 10, nv = 8; for (int i = 0; i < nu; i++) { b.At(0, 0, 0).Limb(N(i / (float)nu, 0), N((i + 1f) / nu, 0), .014f, .014f, Rope, 6); b.Limb(N(i / (float)nu, 1), N((i + 1f) / nu, 1), .012f, .012f, Rope * .85f, 6); for (int j = 0; j < nv; j++) { b.Limb(N(i / (float)nu, j / (float)nv), N((i + 1f) / nu, (j + 1f) / nv), .0075f, .0075f, Goose * .92f, 4); b.Limb(N((i + 1f) / nu, j / (float)nv), N(i / (float)nu, (j + 1f) / nv), .0075f, .0075f, Goose * .92f, 4); } }
                        for (int i = 1; i < 6; i++) { var o = N(i / 6f, 0); b.At(o.X, o.Y + .012f, o.Z).Blob(.052f, .04f, .04f, new Rgb(i % 2 == 0 ? 0xC4593A : 0xDB9A54, Mat.Planks), 0, 0, 10); } int f = 0; foreach (var (x, y, roll) in new[] { (-.17f, -.04f, 18f), (.19f, .02f, -14f), (.0f, -.24f, 6f) }) { var c = f == 1 ? new Rgb(0x7B7A4E, Mat.Metal) : new Rgb(0x4B7084, Mat.Metal); Lay(b, Made(a => Salmon(a, .44f, new Rgb(0xE6EDEF, Mat.Metal), c)), x, y, -.07f - .015f * f, roll, 1, false, yaw: f == 1 ? 90 : -90); f++; } break;
                    }
                case Tech.Hull: // Bordwand, halb geteert, davor Pechkessel und Quast
                    {
                        V3 S(float u, float v) { float w = 2 * u - 1, e = MathF.Sqrt(MathF.Max(0, 1 - w * w * w * w)); return P(w * (.6f - .1f * v * v), .24f + .2f * w * w - v * (.24f + .2f * w * w + .4f * e), .1f - .3f * e * MathF.Pow(MathF.Max(0, MathF.Cos(v * MathF.PI / 2)), .55f)); }
                        b.At(0, 0, 0).Shell(32, 21, S, (u, v) => { float edge = .42f + .05f * MathF.Sin(u * 23) + .03f * MathF.Sin(u * 51); return v * 7 % 1 < .14f ? DarkWood * .55f : v > edge ? new Rgb(0x2E2622, Mat.Planks) * (.95f + .3f * MeshData.Hash((int)(v * 7), 3)) : Wood * (1.02f + .22f * MeshData.Hash((int)(v * 7), 5)); }); for (int i = 0; i < 32; i++) { float u = i / 32f, w = (i + 1) / 32f; b.Limb(S(u, 0), S(w, 0), .032f, .032f, DarkWood * 1.3f, 7); b.Limb(S(u, .3f) + P(0, 0, -.004f), S(w, .3f) + P(0, 0, -.004f), .016f, .016f, team.As(Mat.Planks), 6); }
                        foreach (int s in new[] { 0, 1 }) for (int i = 0; i < 8; i++) b.Limb(S(s, i / 8f), S(s, (i + 1) / 8f), .034f, .034f, DarkWood * 1.2f, 7); b.Limb(P(-.62f, .5f, .1f), P(-.7f, .62f, .1f), .034f, .02f, DarkWood * 1.2f, 7); b.Limb(P(.62f, .5f, .1f), P(.68f, .58f, .1f), .034f, .024f, DarkWood * 1.2f, 7);
                        b.At(.3f, -.56f, -.42f).Lathe(18, Iron * .5f, 1, 1, (0, 0), (.1f, .01f), (.165f, .08f), (.175f, .17f), (.15f, .24f), (.17f, .26f), (.145f, .262f), (.135f, .235f), (0, .23f)); b.At(.3f, -.325f, -.42f).Blob(.137f, .016f, .137f, new Rgb(0x14110F, Mat.Metal), 0, 0, 14); b.At(0, 0, 0).Limb(P(.27f, -.3f, -.42f), P(-.02f, .12f, -.38f), .021f, .017f, Wood * 1.25f, 7); b.Limb(P(.33f, -.38f, -.42f), P(.265f, -.29f, -.42f), .05f, .036f, new Rgb(0x201A17, Mat.Fur), 9); break;
                    }
                case Tech.Rigging: // Mast mit Rahsegel und Wanten
                    b.At(0, 0, 0).Limb(P(0, -.62f, .06f), P(0, .62f, .06f), .036f, .024f, DarkWood * 1.45f, 9); b.Limb(P(-.46f, .37f, .01f), P(.46f, .37f, .01f), .02f, .02f, Wood * 1.1f, 7); b.Limb(P(-.2f, .37f, .01f), P(.2f, .37f, .01f), .029f, .029f, Wood * 1.1f, 8);
                    { V3 L(float u, float v) => P((u - .5f) * (.84f + .1f * v), .35f - v * .72f + .05f * v * MathF.Sin(MathF.PI * u), -.02f - .2f * MathF.Sin(MathF.PI * (.08f + .84f * u)) * MathF.Sin(MathF.PI * (.1f + .72f * v))); for (int i = 0; i < 6; i++) { int k = i; var c = i % 2 == 0 ? team : Goose; b.At(0, 0, 0).Sheet(3, 12, (u, v) => L((k + u) / 6f, v), c, c * .8f); } for (int i = 0; i < 12; i++) { b.Limb(L(i / 12f, 1), L((i + 1) / 12f, 1), .011f, .011f, Rope, 5); foreach (int e in new[] { 0, 1 }) b.Limb(L(e, i / 12f), L(e, (i + 1) / 12f), .01f, .01f, Rope, 5); b.Limb(L(i / 12f, 0), P((i / 12f - .5f) * .84f, .385f, .01f), .012f, .012f, Rope, 5); } foreach (int s in new[] { 0, 1 }) b.Limb(L(s, 1), P((s - .5f) * 1.12f, -.62f, .04f), .01f, .01f, Rope * .8f, 5); }
                    foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) b.At(0, 0, 0).Limb(P(0, .52f, .07f), P(s * (.36f + .09f * i), -.62f, .14f), .008f, .008f, Rope * .7f, 4); for (int i = 0; i < 6; i++) { float k = .35f + i * .11f; b.At(0, 0, 0).Limb(P(s * .36f * k, .52f - 1.14f * k, .07f + .07f * k), P(s * .54f * k, .52f - 1.14f * k, .07f + .07f * k), .006f, .006f, Rope * .7f, 4); } } b.At(0, 0, 0).FlagCloth(P(.02f, .55f, .06f), .36f, .14f, team, Goose); break;
                case Tech.Masonry: // Quader mit Meißel und Klöpfel
                    b.At(-.25f, -.5f, .02f).Block(.47f, .31f, .36f, Hewn, 3, .025f); b.At(.25f, -.5f, .02f).Block(.47f, .31f, .36f, Hewn * .92f, 5, .025f); b.At(-.02f, -.185f, .02f).Block(.5f, .31f, .36f, Hewn * 1.06f, 8, .025f); b.At(-.02f, -.12f, -.162f).Box(.32f, .19f, .012f, Hewn * .84f); for (int i = 0; i < 6; i++) b.At(0, 0, 0).Beam(P(-.15f + i * .05f, -.11f, -.176f), P(-.11f + i * .05f, .05f, -.176f), .011f, .006f, Hewn * .6f);
                    Lay(b, Made(a => { a.At(0, 0, 0).Limb(P(0, 0, -.2f), P(0, 0, .12f), .024f, .022f, Iron, 8); a.At(0, 0, .1f, 0, 90).Lathe(4, Steel, .4f, 1, (.026f, 0), (.05f, .08f), (.045f, .11f), (0, .112f)); a.At(0, 0, -.205f).Blob(.034f, .034f, .016f, Iron * .8f, 0, 0, 8); }), .12f, .17f, -.2f, 152, 1.15f);
                    Lay(b, Made(a => { Haft(a, -.26f, .14f, .025f, Wood * 1.2f); a.At(0, 0, .1f, 0, 90).Lathe(14, new Rgb(0xA97C50, Mat.Planks), 1, 1, (0, 0), (.105f, 0), (.13f, .04f), (.12f, .2f), (.09f, .23f), (0, .23f)); }), .33f, .42f, -.16f, 58, 1.05f); for (int i = 0; i < 9; i++) { float a = i * 2.4f; b.At(-.1f + MathF.Cos(a) * .42f, -.5f, -.32f + MathF.Sin(a) * .1f, i * 40).Block(.05f, .035f, .045f, Hewn, i, .3f); } break;
                default: if (!Great(b, t, team)) b.At(0, -.4f, 0).Box(.8f, .8f, .1f, Wood); break;
            }
            b.Group(); return b;
        }
    }
}
