using System;
using System.Collections.Generic;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>
    /// Burgteile, die sich an ihre Nachbarn anpassen: Mauern schließen aneinander an und lassen die Brustwehr weg, wo es weitergeht.
    /// Shape liest die Umgebung und liefert Bauform und Drehung, Raise baut das Netz dazu.
    /// </summary>
    public static partial class Models
    {
        // Himmelsrichtungen wie in der Simulation: +x, -x, +y, -y (im Modell +z, -z)
        static readonly int[] DX = { 1, -1, 0, 0 }, DY = { 0, 0, 1, -1 };
        public const float WallTop = 1.22f, GateTop = 1.62f, BastionTop = 1.78f, PitDepth = .62f;
        /// <summary>Boden der Plattform auf dem Wachturm.</summary>
        public const float TowerTop = 1.84f;
        static readonly (float X, float Y, float Z, float W)[] onTower = Round(5, .43f), onFortress =
        {
            (0, 1.84f, 1.49f, 0), (-.47f, 1.84f, 1.47f, -14), (.47f, 1.84f, 1.47f, 14), (1.38f, 1.37f, .05f, 90), (-1.38f, 1.37f, .05f, -90), (0, 1.37f, -1.38f, 180),
            (1.38f, 1.37f, .62f, 80), (-1.38f, 1.37f, .62f, -80), (1.38f, 1.37f, -.55f, 100), (-1.38f, 1.37f, -.55f, -100), (.56f, 1.37f, -1.38f, 170), (-.56f, 1.37f, -1.38f, -170)
        };
        static (float, float, float, float)[] Round(int n, float r) { var l = new (float, float, float, float)[n]; for (int i = 0; i < n; i++) { float a = (i % 2 == 0 ? i / 2 : -(i + 1) / 2) * MathF.PI * 2 / n; l[i] = (MathF.Sin(a) * r, TowerTop, MathF.Cos(a) * r, a * 57.296f); } return l; }
        /// <summary>Plätze der Besatzung auf Wachturm und Feste in der Reihenfolge, in der sie besetzt werden: rechts, Höhe, vorn, Blickrichtung zur Vorderseite. Unter dem Dach der Markthalle sieht man niemanden.</summary>
        public static (float X, float Y, float Z, float W)[] Lookouts(Kind k) => k == Kind.Tower ? onTower : k == Kind.Fortress ? onFortress : Array.Empty<(float, float, float, float)>();

        public static bool Fits(Kind k) => k == Kind.Wall || k == Kind.Gate || k >= Kind.Palisade && k <= Kind.Tunnel;
        /// <summary>Höhe des Wehrgangs.</summary>
        public static float DeckOf(Kind k) => k == Kind.Gate ? GateTop : k == Kind.Bastion ? BastionTop : WallTop;

        /// <summary>Höhe über dem Boden, auf der jemand an dieser Stelle steht (Wehrgang oder Treppe).</summary>
        public static float Standing(World w, float x, float y)
        {
            int tx = (int)MathF.Floor(x), ty = (int)MathF.Floor(y); if (!w.InMap(tx, ty)) return 0; var b = w.Get(w.Occ[ty * w.Size + tx]); if (b == null) return 0;
            if (b.Kind != Kind.Stair) return b.Def.Deck ? DeckOf(b.Kind) : 0;
            float t = b.Facing == 0 ? x - tx : b.Facing == 1 ? 1 - x + tx : b.Facing == 2 ? y - ty : 1 - y + ty; return Rise(w, b) * MathF.Min(1, MathF.Max(0, t * 1.08f));
        }
        static float Rise(World w, Entity stair) { var b = At(w, stair.TX + DX[stair.Facing], stair.TY + DY[stair.Facing]); return b != null && b.Def.Deck ? DeckOf(b.Kind) : WallTop; }
        /// <summary>Beim Ziehen einer Linie: noch nicht gebaute Stücke, die sich schon aneinander anpassen sollen.</summary>
        public static readonly Dictionary<(int, int), Entity> Planned = new Dictionary<(int, int), Entity>();
        static Entity At(World w, int x, int y) => Planned.Count > 0 && Planned.TryGetValue((x, y), out var plan) ? plan : w.InMap(x, y) ? w.Get(w.Occ[y * w.Size + x]) : null;

        /// <summary>
        /// Wo ist innen? Die Mitte der eigenen Häuser im Umkreis, ohne Häuser der Startplatz. Danach richten sich Pechkessel, Zugbrücke und Wachen,
        /// auch bei einer Burg fern der eigenen Siedlung.
        /// </summary>
        public static (float x, float y) Inside(World w, int owner, int x, int y)
        {
            float sx = 0, sy = 0; int n = 0;
            foreach (var b in w.Buildings)
                if (b.Owner == owner && !b.Def.Deck && !b.Def.Work && b.Kind != Kind.Palisade && b.Kind != Kind.Drawbridge && !b.Def.Tilled && Math.Abs(b.TX - x) < 15 && Math.Abs(b.TY - y) < 15) { sx += b.TX + b.Size * .5f; sy += b.TY + b.Size * .5f; n++; }
            if (n > 0) return (sx / n, sy / n); var p = w.Players[Math.Max(0, owner)]; return (p.StartX + .5f, p.StartY + .5f);
        }
        /// <summary>Bauform (Bitfeld) und Drehung in Grad aus den Nachbarfeldern.</summary>
        public static (int form, float yaw) Shape(World w, Entity e)
        {
            int x = e.TX, y = e.TY, f = 0;
            bool Deck(int a, int b) { var o = At(w, a, b); return o != null && o.IsBuilding && o.Def.Deck; }
            bool Stairs(int d) { var o = At(w, x + DX[d], y + DY[d]); return o != null && o.Kind == Kind.Stair && o.Facing == (d ^ 1); }
            bool Pit(int a, int b) { var o = At(w, a, b); return o != null && (o.Kind == Kind.Moat || o.Kind == Kind.Drawbridge); }
            // Ecken in der Reihenfolge ++, -+, +-, --
            int Corners(Func<int, int, bool> joined) { int c = 0; for (int i = 0; i < 4; i++) { int a = i % 2, b = 2 + i / 2; if (joined(x + DX[a], y) && joined(x, y + DY[b]) && !joined(x + DX[a], y + DY[b])) c |= 16 << i; } return c; }
            switch (e.Kind)
            {
                case Kind.Wall:
                    for (int d = 0; d < 4; d++) if (Deck(x + DX[d], y + DY[d]) || Stairs(d)) f |= 1 << d; f |= Corners(Deck); return (f | e.Id % 3 << 8, 0);
                case Kind.Cauldron:
                    {
                        for (int d = 0; d < 4; d++) if (Deck(x + DX[d], y + DY[d]) || Stairs(d)) f |= 1 << d; f |= Corners(Deck);
                        // Der Kessel hängt nach außen: weg von der Treppe und von der eigenen Siedlung, oder dorthin, wohin ihn der Spieler dreht
                        int best = 0; float bs = -1e9f; var (hx, hy) = Inside(w, e.Owner, x, y); for (int d = 0; d < 4; d++) { float s = ((x + .5f - hx) * DX[d] + (y + .5f - hy) * DY[d]) * .1f - ((f >> d & 1) != 0 ? 1000 : 0) - (At(w, x + DX[d], y + DY[d]) != null ? 5 : 0) + (d == e.Wish ? 500 : 0); if (s > bs) { bs = s; best = d; } }
                        return (f | best << 10, 0);
                    }
                case Kind.Gate:
                    {
                        bool Side(int d) { var o = At(w, x + DX[d], y + DY[d]); return o != null && o.IsBuilding && (o.Def.Deck || o.Kind == Kind.Palisade || o.Kind == Kind.Tower); }
                        // Die Mauer gibt die Richtung vor; steht das Tor frei oder an einer Ecke, entscheidet der Spieler
                        int ns = (Side(2) ? 1 : 0) + (Side(3) ? 1 : 0), ew = (Side(0) ? 1 : 0) + (Side(1) ? 1 : 0); bool turn = ns != ew ? ns > ew : e.Wish == 0 || e.Wish == 1;
                        // Gedreht liegt die rechte Seite des Modells im Süden, die linke im Norden
                        int r = turn ? 3 : 0, l = turn ? 2 : 1, front = turn ? 0 : 2, back = turn ? 1 : 3; foreach (var (d, bit) in new[] { (r, 1), (l, 2), (front, 4), (back, 8) }) if (Deck(x + DX[d], y + DY[d]) || Stairs(d)) f |= bit; return (f, turn ? 90 : 0);
                    }
                case Kind.Bastion:
                    for (int d = 0; d < 4; d++) for (int i = 0; i < 2; i++)
                        {
                            int a = d == 0 ? x + 2 : d == 1 ? x - 1 : x + i, b = d == 2 ? y + 2 : d == 3 ? y - 1 : y + i; var o = At(w, a, b); if (Deck(a, b) || o != null && o.Kind == Kind.Stair && o.Facing == (d ^ 1)) f |= 1 << (d * 2 + i);
                        }
                    return (f, 0);
                case Kind.Stair: { var o = At(w, x + DX[e.Facing], y + DY[e.Facing]); return (o == null || !o.Def.Deck || DeckOf(o.Kind) == WallTop ? 0 : o.Kind == Kind.Gate ? 1 : 2, new[] { 90f, 270, 0, 180 }[e.Facing]); }
                case Kind.Palisade:
                    for (int d = 0; d < 4; d++) { var o = At(w, x + DX[d], y + DY[d]); if (o != null && o.IsBuilding && !o.Def.Work && !o.Def.Tilled) f |= 1 << d; } return (f | e.Id % 4 << 4, 0);
                case Kind.Moat:
                    for (int d = 0; d < 4; d++) if (Pit(x + DX[d], y + DY[d])) f |= 1 << d; return (f | Corners(Pit), 0);
                case Kind.Drawbridge:
                    {
                        // Quer zum Graben; das Gelenk liegt auf der Seite des nächsten eigenen Tors oder der Mauer, sonst auf der Seite der eigenen Häuser, wenn der Spieler nichts anderes will
                        bool ns = Pit(x + 1, y) || Pit(x - 1, y) || !(Pit(x, y + 1) || Pit(x, y - 1)); int a = ns ? 2 : 0, b = a + 1; var (hx, hy) = Inside(w, e.Owner, x, y);
                        float Home(int d)
                        {
                            for (int i = 1; i < 8; i++) { var o = At(w, x + DX[d] * i, y + DY[d] * i); if (o != null && o.Owner == e.Owner && o.IsBuilding && (o.Def.Deck || o.Kind == Kind.Palisade)) return 1000 - i; }
                            return -MathF.Abs(x + .5f + DX[d] - hx) - MathF.Abs(y + .5f + DY[d] - hy);
                        }
                        int outward = e.Wish == a || e.Wish == b ? e.Wish : Home(a) > Home(b) ? b : a; return (0, new[] { 90f, 270, 0, 180 }[outward]);
                    }
                case Kind.Pitch:
                    {
                        // Wo vier Pechfelder zusammenstoßen, füllt jedes seine Ecke; Reihenfolge wie bei Corners
                        bool Tar(int p, int q) => At(w, p, q) is { Kind: Kind.Pitch }; for (int d = 0; d < 4; d++) if (Tar(x + DX[d], y + DY[d])) f |= 1 << d;
                        for (int i = 0; i < 4; i++) { int a = i % 2, b = 2 + i / 2; if ((f >> a & f >> b & 1) != 0 && Tar(x + DX[a], y + DY[b])) f |= 64 << i; } return (f | e.Id % 3 << 4, 0);
                    }
                case Kind.Tunnel: return (0, FaceYaw[e.Facing]);
                default: return (0, 0);
            }
        }

        static V3 Turn(int side, float along, float y, float outw)
        {
            // Seite 0..3 wie DX/DY; along läuft quer dazu
            return side == 0 ? P(outw, y, along) : side == 1 ? P(-outw, y, along) : side == 2 ? P(along, y, outw) : P(along, y, -outw);
        }
        static readonly float[] FaceYaw = { 90, 270, 0, 180 };

        /// <summary>Sichtseite aus einzelnen Quadern, unten ausgestellt.</summary>
        static void Ashlar(MeshData b, int side, float from, float to, float top, float face, int seed, float y0 = -.12f)
        {
            int rows = Math.Max(3, (int)MathF.Round((top - y0) / .265f)); float h = (top - y0) / rows; int n = Math.Max(2, (int)MathF.Round((to - from) / .33f));
            for (int r = 0; r < rows; r++)
            {
                float shift = r % 2 == 0 ? 0 : .5f, w = (to - from) / n, o = r == 0 ? .055f : r == 1 ? .025f : 0;
                for (int i = 0; i < n + (r % 2); i++)
                {
                    float a = MathF.Max(from, from + (i - shift) * w), c = MathF.Min(to, from + (i + 1 - shift) * w); if (c - a < .04f) continue; int k = seed * 131 + side * 37 + r * 11 + i; var p = Turn(side, (a + c) / 2, y0 + r * h, face - .045f + o + .018f * MeshData.Hash(k, 3));
                    b.At(p.X, p.Y, p.Z, FaceYaw[side]).Block((c - a) * .985f, h * .97f, .12f, Rock * (.93f + .16f * MeshData.Hash(k, 1)), k, .05f);
                }
            }
        }
        /// <summary>Brustwehr mit Zinnen entlang einer Kante.</summary>
        static void Parapet(MeshData b, int side, float from, float to, float y, float face, int seed)
        {
            int q = Math.Max(1, (int)MathF.Round((to - from) / .33f)); float u = (to - from) / q; for (int i = 0; i < q; i++) { var m = Turn(side, from + (i + .5f) * u, y, face - .075f); b.At(m.X, m.Y, m.Z, FaceYaw[side]).Block(u * .985f, .15f, .15f, Rock * (.90f + .14f * MeshData.Hash(seed + side * 9, i + 40)), seed + i + side * 11, .05f); }
            int n = Math.Max(1, (int)MathF.Round((to - from) / .5f)); float w = (to - from) / n;
            for (int i = 0; i < n; i++) { var p = Turn(side, from + (i + .5f) * w, y + .13f, face - .07f); b.At(p.X, p.Y, p.Z, FaceYaw[side]).Block(MathF.Min(.29f, w * .6f), .24f, .17f, Rock * 1.04f, seed + i + side * 5, .05f); p.Y += .225f; b.At(p.X, p.Y, p.Z, FaceYaw[side]).Block(MathF.Min(.33f, w * .68f), .05f, .21f, Rock * 1.12f, seed + i + side * 5 + 50, .05f); }
        }
        static void Slabs(MeshData b, float x0, float z0, float x1, float z1, float y, int seed, float size = .33f)
        {
            int nx = Math.Max(1, (int)MathF.Round((x1 - x0) / size)), nz = Math.Max(1, (int)MathF.Round((z1 - z0) / size)); float dx = (x1 - x0) / nx, dz = (z1 - z0) / nz;
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) b.At(x0 + (i + .5f) * dx, y - .055f, z0 + (j + .5f) * dz).Block(dx * .97f, .055f + .012f * MeshData.Hash(seed, i * 7 + j), dz * .97f, Rock * (.86f + .14f * MeshData.Hash(seed + 9, i * 5 + j)), seed + i * 13 + j, .05f);
        }

        /// <summary>Gemeinsamer Mauerkörper für Mauer und Pechkessel.</summary>
        static void WallBody(MeshData b, int f, int seed, int skip = -1)
        {
            b.At(0, -.25f, 0).Box(1, WallTop + .2f, 1, Stone * .78f); Slabs(b, -.5f, -.5f, .5f, .5f, WallTop, seed);
            for (int d = 0; d < 4; d++)
            {
                if ((f >> d & 1) != 0) continue; Ashlar(b, d, -.5f, .5f, WallTop - .04f, .5f, seed);
                // Kragsteine tragen die Brustwehr
                for (int i = 0; i < 3; i++) { var p = Turn(d, -.33f + i * .33f, WallTop - .13f, .52f); b.At(p.X, p.Y, p.Z, FaceYaw[d]).Block(.12f, .12f, .12f, Rock * .9f, seed + i + d * 3, .06f); }
                if (d == skip) { foreach (int q in new[] { -1, 1 }) Parapet(b, d, q < 0 ? -.5f : .3f, q < 0 ? -.3f : .5f, WallTop, .55f, seed + q); } else Parapet(b, d, -.5f, .5f, WallTop, .55f, seed);
                if (d != skip && MeshData.Hash(seed, d + 70) > .45f)
                {
                    // Schießscharte: schmaler Schlitz zwischen hellen Gewändesteinen, darüber ein Sturz, darunter die schräge Bank
                    void Stone1(float a, float y, float w, float h, int i) { var q = Turn(d, a, y, .525f); b.At(q.X, q.Y, q.Z, FaceYaw[d]).Block(w, h, .05f, Rock * (1.06f + .1f * MeshData.Hash(seed, i + d * 7)), seed + i, .04f); }
                    var p = Turn(d, 0, .52f, .512f); b.At(p.X, p.Y, p.Z, FaceYaw[d]).Box(.045f, .34f, .03f, Dark); for (int i = 0; i < 3; i++) foreach (int q in new[] { -1, 1 }) Stone1(q * (i % 2 == 0 ? .062f : .070f), .52f + i * .114f, i % 2 == 0 ? .072f : .090f, .110f, i * 2 + q + 5); Stone1(0, .864f, .22f, .075f, 11); Stone1(0, .472f, .20f, .050f, 12);
                }
            }
            for (int i = 0; i < 4; i++) if ((f >> (4 + i) & 1) != 0) { float x = DX[i % 2] * .42f, z = DY[2 + i / 2] * .42f; b.At(x, WallTop, z).Block(.17f, .37f, .17f, Rock * 1.04f, seed + i, .05f); }
            // Efeu an manchen Stücken
            if (seed % 3 == 1) for (int d = 0; d < 4; d++) if ((f >> d & 1) == 0 && MeshData.Hash(seed, d + 20) > .3f) Ivy(b, d, .515f, seed);
            b.At(0, 0, 0);
        }

        /// <summary>Kreuzförmige Schießscharte: der Schlitz liegt hinter hellen Gewändesteinen, darüber ein Sturz, darunter die Bank.</summary>
        static void CrossSlit(MeshData b, int side, float a, float y, float face, int seed)
        {
            void Stone1(float x, float up, float w, float h, int i) { var q = Turn(side, a + x, y + up, face); b.At(q.X, q.Y, q.Z, FaceYaw[side]).Block(w, h, .055f, Rock * (1.03f + .12f * MeshData.Hash(seed, i)), seed + i, .04f); }
            void Gap(float up, float w, float h) { var q = Turn(side, a, y + up, face - .013f); b.At(q.X, q.Y, q.Z, FaceYaw[side]).Box(w, h, .03f, Dark); }
            Gap(0, .046f, .41f); Gap(.205f, .170f, .050f); foreach (int q in new[] { -1, 1 }) { Stone1(q * .072f, 0, .098f, .100f, 3 + q); Stone1(q * .063f, .103f, .080f, .099f, 7 + q); Stone1(q * .117f, .198f, .064f, .064f, 11 + q); Stone1(q * .066f, .258f, .086f, .074f, 15 + q); Stone1(q * .074f, .335f, .102f, .072f, 19 + q); }
            Stone1(0, .410f, .260f, .078f, 23); Stone1(0, -.052f, .230f, .050f, 27);
        }

        /// <summary>Efeu: ein paar Ranken klettern aus dem Boden die Mauer hoch, dicht besetzt mit einzelnen Blättern.</summary>
        static void Ivy(MeshData b, int side, float face, int seed)
        {
            float R(int i) => MeshData.Hash(seed * 61 + side * 17, i); var outward = Turn(side, 0, 0, 1); var along = Turn(side, 1, 0, 0); var wood = new Rgb(.15f, .115f, .08f, Mat.Bark); int stems = MeshData.Coarse ? 2 : 3, n = 0; float left = -.38f + .22f * R(1); b.At(0, 0, 0);
            for (int s = 0; s < stems; s++)
            {
                float x = left + s * (MeshData.Coarse ? .34f : .22f) * (.8f + .5f * R(s + 2)), high = .45f + .62f * R(s + 5), lean = .28f * (R(s + 8) - .5f); int steps = MeshData.Coarse ? 4 : 9; V3 At(float t) => Turn(side, x + lean * t + .05f * MathF.Sin(t * 6 + s * 2), high * t - .06f, face + .012f);
                for (int k = 0; k <= steps; k++)
                {
                    float t = k / (float)steps; if (k > 0 && !MeshData.Coarse) b.Limb(At(t - 1f / steps), At(t), .010f * (1.1f - t), .010f * (1.1f - t - .1f), wood, 4);
                    for (int j = 0; j < (MeshData.Coarse ? 3 : 8); j++)
                    {
                        int q = n++ * 5 + 40; float spread = .15f * (1.05f - .55f * t), size = (.050f + .032f * R(q)) * (MeshData.Coarse ? 1.9f : 1); var foot = At(t) + along * ((R(q + 1) - .5f) * 2 * spread) + P(0, (R(q + 2) - .35f) * .12f, 0) + outward * (.012f + .03f * R(q + 3)); if (foot.Y < -.03f) continue;
                        var dir = (P(0, -.9f, 0) + along * ((R(q + 4) - .5f) * 1.7f) + outward * .22f).Normalized(); var wing = V3.Cross(dir, outward).Normalized(); V3 tip = foot + dir * size, l = foot + dir * (size * .36f) + wing * (size * .56f) + outward * (.01f * (R(q + 1) - .3f)), r = foot + dir * (size * .36f) - wing * (size * .56f) + outward * (.01f * (R(q + 2) - .3f));
                        float tone = .62f + .75f * R(q + 3); var leaf = (R(q + 4) > .93f ? new Rgb(.330f, .200f, .080f) : new Rgb(.168f, .250f, .088f)) * tone; void Half(V3 u, V3 w) { var m = V3.Cross(u - foot, w - foot); if (m.X * outward.X + m.Y * outward.Y + m.Z * outward.Z < 0) (u, w) = (w, u); b.Raw(foot, u, w, (outward + P(0, .45f, 0) + (l - r) * (u.Y + w.Y > l.Y + tip.Y ? 4 : -4)).Normalized(), leaf * .8f, leaf, leaf * 1.1f); }
                        Half(l, tip); Half(tip, r);
                    }
                }
            }
        }
        static void Raise(Model m, Kind k, Rgb team, Style s, int v)
        {
            var b = m.Parts[0].Mesh; var paint = team.As(Mat.Planks); void Fire(float x, float y, float z) => m.Fire.Add(P(x, y, z));
            switch (k)
            {
                case Kind.Wall: WallBody(b, v & 255, v >> 8 & 3); Fire(0, WallTop, 0); m.Height = WallTop + .4f; break;
                case Kind.Cauldron:
                    {
                        int side = v >> 10 & 3; WallBody(b, v & 255, 2, side); var iron = Iron * .42f; V3 T(float a, float y, float o) => Turn(side, a, y, o);
                        // Dreibein, Kessel mit siedendem Pech, Gussrinne nach außen
                        foreach (int q in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(T(q * .3f, WallTop, .14f), T(q * .3f, WallTop + .62f, .3f), .055f, .055f, s.Timber); b.Beam(T(q * .3f, WallTop, .44f), T(q * .3f, WallTop + .62f, .3f), .055f, .055f, s.Timber); }
                        b.Limb(T(-.36f, WallTop + .6f, .3f), T(.36f, WallTop + .6f, .3f), .028f, .028f, iron, 8); var c = T(0, WallTop + .2f, .3f);
                        b.At(c.X, c.Y, c.Z).Lathe(22, iron, 1, 1, (.05f, -.02f), (.15f, .01f), (.215f, .1f), (.22f, .2f), (.2f, .27f), (.235f, .29f), (.235f, .315f), (.19f, .315f)); var tar = new Rgb(.020f, .016f, .013f, Mat.Water); b.At(c.X, c.Y + .27f, c.Z).Cone(.195f, .19f, .02f, 22, tar); for (int i = 0; i < 9; i++) { float q = .150f * MathF.Sqrt((i + .4f) / 9), size = .010f + .020f * MeshData.Hash(i, 645); b.At(c.X + q * MathF.Cos(i * 2.4f), c.Y + .289f, c.Z + q * MathF.Sin(i * 2.4f)).Blob(size, size * .55f, size, tar, i, 0, 9); }
                        foreach (int q in new[] { -1, 1 }) b.At(0, 0, 0).Limb(T(q * .21f, WallTop + .47f, .3f), T(q * .27f, WallTop + .6f, .3f), .014f, .014f, iron, 5);
                        Coals(b, c.X, WallTop + .012f, c.Z, .15f, .12f, 16, 5); for (int i = 0; i < 3; i++) { var g = T(-.10f + .10f * i, WallTop + .02f, .3f + .05f * (i % 2)); var e = T(-.02f + .05f * i, WallTop + .11f, .28f + .04f * (i % 2)); b.Limb(g, e, .022f, .018f, new Rgb(.060f, .046f, .036f, Mat.Bark), 6); b.Flame(g.X, WallTop + .03f, g.Z, i == 1 ? .26f : .19f, i == 1 ? .34f : .24f); }
                        b.At(0, 0, 0).Beam(T(0, WallTop + .3f, .5f), T(0, WallTop + .2f, .72f), .2f, .03f, DarkWood); foreach (int q in new[] { -1, 1 }) b.Beam(T(q * .1f, WallTop + .33f, .5f), T(q * .1f, WallTop + .23f, .72f), .025f, .08f, DarkWood);
                        var o = T(-.36f, 0, -.28f); Barrel(b, o.X, WallTop, o.Z, .1f, .24f); o = T(.34f, 0, -.32f); Logs(b, o.X, WallTop, o.Z, 2, .26f, .04f); m.Smoke.Add(P(c.X, c.Y + .4f, c.Z)); Fire(c.X, WallTop + .1f, c.Z); m.Height = WallTop + .7f; break;
                    }
                case Kind.Gate:
                    {
                        // Torhaus: zwei Wangen, Bogen, Fallgitter und Torflügel; Durchfahrt entlang z
                        foreach (int x in new[] { -1, 1 })
                        {
                            b.At(x * .43f, -.25f, 0).Box(.14f, GateTop + .2f, 1, Stone * .78f); int side = x > 0 ? 0 : 1; if ((v >> side & 1) == 0) Ashlar(b, side, -.5f, .5f, GateTop - .04f, .5f, 4 + x);
                            foreach (int z in new[] { -1, 1 }) { for (int i = 0; i < 7; i++) b.At(x * (.44f - .02f * (i % 2)), -.08f + i * .235f, z * .46f).Block(.2f + .05f * (i % 2), .23f, .15f, Rock * (.96f + .1f * MeshData.Hash(i, x + z * 3 + 9)), i + x * 9 + z * 17 + 60, .05f); Torch(b, x * .43f, .66f, z * .57f); b.At(x * .43f, .7f, z * .53f).Box(.05f, .05f, .12f, Iron * .5f); }
                        }
                        b.At(0, GateTop - .24f, 0).Box(1, .2f, 1, Stone * .8f); foreach (int z in new[] { -1, 1 }) for (int i = 0; i < 7; i++) { float a = MathF.PI * (i + .5f) / 7; b.At(MathF.Cos(a) * .37f, 1.12f + MathF.Sin(a) * .27f, z * .49f).Block(.17f, .13f, .11f, Rock * 1.1f, i + 120 + z, .05f); }
                        Slabs(b, -.5f, -.5f, .5f, .5f, GateTop, 8);
                        for (int d = 0; d < 4; d++) { if ((v >> d & 1) != 0) { if (d < 2) foreach (int z in new[] { -1, 1 }) b.At(DX[d] * .44f, GateTop, z * .44f).Block(.17f, .4f, .17f, Rock * 1.04f, d + z + 9, .05f); continue; } for (int i = 0; i < 3; i++) { var p = Turn(d, -.33f + i * .33f, GateTop - .13f, .52f); b.At(p.X, p.Y, p.Z, FaceYaw[d]).Block(.12f, .12f, .12f, Rock * .9f, i + d * 3 + 40, .06f); } Parapet(b, d, -.5f, .5f, GateTop, .55f, 6); }
                        foreach (int z in new[] { -1, 1 }) { b.Group(0, 0, 0, z > 0 ? 0 : 180); Shield(b, 0, GateTop - .1f, .56f, .11f, paint); b.Group(); } Banner(b, .4f, GateTop, .4f, team, .75f); foreach (int x in new[] { -1, 1 }) b.At(0, 0, 0).Beam(P(x * .345f, .0f, .3f), P(x * .345f, 1.2f, .3f), .05f, .05f, Iron * .5f);
                        // Torflügel stehen offen an den Wangen
                        foreach (int x in new[] { -1, 1 }) { b.At(x * .335f, .03f, -.2f).Box(.035f, 1.15f, .36f, Wood * .8f); for (int i = 0; i < 3; i++) b.At(x * .315f, .2f + i * .36f, -.2f).Box(.012f, .04f, .34f, Iron * .5f); }
                        var g = new Part { Pivot = P(0, 0, .3f), Motion = Motion.Grate }; for (int i = 0; i < 6; i++) { float x = -.275f + i * .11f; g.Mesh.Beam(P(x, .1f, 0), P(x, 1.3f, 0), .028f, .028f, Iron * .55f); g.Mesh.Limb(P(x, .1f, 0), P(x, .01f, 0), .02f, .002f, Iron * .55f, 4); } for (int i = 0; i < 5; i++) g.Mesh.Beam(P(-.33f, .24f + i * .24f, .012f), P(.33f, .24f + i * .24f, .012f), .024f, .03f, Iron * .5f); m.Parts.Add(g);
                        Fire(.3f, GateTop, -.2f); m.Height = GateTop + .5f; break;
                    }
                case Kind.Bastion:
                    {
                        b.At(0, -.25f, 0).Box(1.92f, BastionTop + .2f, 1.92f, Stone * .78f); Slabs(b, -1, -1, 1, 1, BastionTop, 3, .4f);
                        for (int d = 0; d < 4; d++) for (int i = 0; i < 2; i++)
                            {
                                float lo = i - 1, hi = i; bool open = (v >> (d * 2 + i) & 1) != 0; Ashlar(b, d, lo, hi, BastionTop - .04f, .99f, 11 + i * 3); for (int q = 0; q < 3; q++) { var p = Turn(d, lo + .17f + q * .33f, BastionTop - .16f, 1.02f); b.At(p.X, p.Y, p.Z, FaceYaw[d]).Block(.13f, .15f, .14f, Rock * .9f, q + d * 3 + i * 50, .06f); }
                                if (open) { foreach (float a in new[] { lo + .08f, hi - .08f }) { var p = Turn(d, a, BastionTop, .97f); b.At(p.X, p.Y, p.Z, FaceYaw[d]).Block(.16f, .42f, .17f, Rock * 1.04f, d + i, .05f); } } else { Parapet(b, d, lo, hi, BastionTop, 1.06f, 21 + i * 7); CrossSlit(b, d, lo + .5f, .70f, 1.028f, d * 20 + i * 9); }
                            }
                        foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                            {
                                for (int i = 0; i < 8; i++) b.At(x * .95f, -.1f + i * .235f, z * .95f, i % 2 * 90).Block(.3f, .23f, .2f, Rock * 1.08f, i + x * 5 + z * 11 + 80, .05f);
                                b.At(x * .96f, BastionTop - .3f, z * .96f).Lathe(10, Stone, 1, 1, (.06f, -.12f), (.2f, .12f), (.24f, .3f), (.24f, .62f)); for (int i = 0; i < 5; i++) { float a = i * 1.257f; b.At(x * .96f + MathF.Cos(a) * .19f, BastionTop + .3f, z * .96f + MathF.Sin(a) * .19f, 90 - a * 57.296f).Block(.13f, .16f, .09f, Rock * 1.05f, i, .05f); }
                            }
                        for (int d = 0; d < 4; d++) { b.Group(0, 0, 0, FaceYaw[d]); Drape(b, 0, BastionTop - .2f, 1.045f, team, .8f); b.Group(); }
                        Banner(b, .72f, BastionTop, .72f, team, 1.15f); Barrel(b, -.72f, BastionTop, .7f, .11f, .26f); Crate(b, -.72f, BastionTop, -.72f, .24f, 15); foreach (var (x, z) in new[] { (.74f, -.74f), (-.45f, .76f) }) { b.At(x, BastionTop, z).Cone(.13f, .16f, .2f, 9, Iron * .5f); Coals(b, x, BastionTop + .178f, z, .115f, .115f, 14, 7); b.Flame(x, BastionTop + .19f, z, .27f, .42f); b.Flame(x + .05f, BastionTop + .19f, z + .04f, .17f, .26f); }
                        Fire(0, BastionTop, 0); m.Height = BastionTop + .6f; break;
                    }
                case Kind.Stair:
                    {
                        float top = v == 0 ? WallTop : v == 1 ? GateTop : BastionTop; int n = 6 + v; for (int i = 0; i < n; i++) { float z = -.5f + (i + .5f) / n, h = top * (i + 1) / n; b.At(0, -.2f, z).Box(.72f, h + .17f, 1f / n, Stone * .82f); b.At(0, h - .05f, z).Block(.76f, .055f, 1f / n + .03f, Rock * (.95f + .1f * MeshData.Hash(i, 4)), i + 3, .05f); }
                        foreach (int q in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { float z = -.4f + i * .2f, h = top * (i + 1) / 5f; for (int j = 0; j * .26f < h + .1f; j++) { float y = -.12f + j * .26f, hh = MathF.Min(.25f, h + .12f - y); if (hh > .05f) b.At(q * .43f, y, z).Block(.14f, hh, .195f, Rock * (.92f + .14f * MeshData.Hash(i, j + q)), i * 7 + j + q * 40 + 50, .05f); } }
                        b.At(0, 0, 0); if (v < 2) { b.Limb(P(.43f, .3f, -.42f), P(.43f, .55f, -.42f), .02f, .02f, DarkWood, 6); b.Limb(P(.43f, top + .12f, .38f), P(.43f, top + .4f, .38f), .02f, .02f, DarkWood, 6); b.Limb(P(.43f, .52f, -.42f), P(.43f, top + .38f, .38f), .016f, .016f, Rope, 6); }
                        Fire(0, .6f, 0); m.Height = top + .2f; break;
                    }
                case Kind.Palisade:
                    {
                        int seed = v >> 4 & 3; var log = new Rgb(0x8A6642, Mat.Bark); int f = v & 15; if (f == 0) f = 3; void Post(float x, float z, float h, float r, int i) { b.At(0, 0, 0).Limb(P(x, -.2f, z), P(x + .012f * (i % 3 - 1), h, z), r, r * .92f, log * (.9f + .24f * MeshData.Hash(seed, i)), 7); b.Limb(P(x + .012f * (i % 3 - 1), h, z), P(x + .01f * (i % 3 - 1), h + .17f, z), r * .9f, .006f, new Rgb(0xC79C66, Mat.Planks), 7); }
                        for (int d = 0; d < 4; d++) { if ((f >> d & 1) == 0) continue; for (int i = 0; i < 4; i++) { var p = Turn(d, .012f * (i % 2 * 2 - 1), 0, .065f + i * .125f); Post(p.X, p.Z, .92f + .16f * MeshData.Hash(seed * 7 + d, i), .066f, i + d * 5); } foreach (float y in new[] { .34f, .78f }) foreach (int q in new[] { -1, 1 }) b.At(0, 0, 0).Beam(Turn(d, q * .085f, y, 0), Turn(d, q * .085f, y, .5f), .035f, .06f, Wood * .85f); for (int i = 0; i < 2; i++) { var p = Turn(d, 0, .34f + i * .44f, .25f); b.At(p.X, p.Y - .03f, p.Z, FaceYaw[d]).Box(.04f, .07f, .22f, Rope * .9f); } }
                        // An Enden und Ecken ein stärkerer Pfosten, dahinter eine Strebe
                        if (f != 3 && f != 12 || seed == 0) Post(0, 0, 1.12f, .085f, 21); if (seed == 1 && f == 3) { b.At(0, 0, 0).Limb(P(0, -.05f, -.42f), P(0, .7f, -.07f), .035f, .03f, log, 6); b.Limb(P(0, -.05f, .42f), P(0, .7f, .07f), .035f, .03f, log, 6); } if (seed == 1 && f == 12) { b.At(0, 0, 0).Limb(P(-.42f, -.05f, 0), P(-.07f, .7f, 0), .035f, .03f, log, 6); b.Limb(P(.42f, -.05f, 0), P(.07f, .7f, 0), .035f, .03f, log, 6); }
                        for (int i = 0; i < 5; i++) { int d = i % 4; if ((f >> d & 1) == 0) continue; var p = Turn(d, (i % 2 * 2 - 1) * .13f, -.03f, .1f + .08f * i); b.At(p.X, p.Y, p.Z, i * 50).Blob(.09f, .05f, .08f, new Rgb(0x7D5E40, Mat.Dirt), i + seed, .2f, 7); }
                        b.At(0, 0, 0); Fire(0, .5f, 0); m.Height = 1.25f; break;
                    }
                case Kind.Moat: Pit(b, v & 15, v >> 4 & 15, false); m.Height = .3f; break;
                case Kind.Tunnel: Adit(m, b, team); break;
                case Kind.Drawbridge:
                    {
                        Pit(b, 3, 0, false); foreach (int z in new[] { -1, 1 }) for (int i = 0; i < 4; i++) b.At(-.36f + i * .24f, -.12f, z * .5f).Block(.235f, .19f, .16f, Rock, i + z * 5 + 9, .07f);
                        foreach (int x in new[] { -1, 1 }) { b.At(0, 0, 0).Beam(P(x * .47f, -.1f, -.47f), P(x * .47f, 1.52f, -.47f), .1f, .1f, s.Timber); b.Beam(P(x * .47f, 1.1f, -.47f), P(x * .28f, 1.42f, -.47f), .05f, .05f, s.Timber); b.At(x * .47f, 1.52f, -.47f).Box(.14f, .05f, .14f, Iron * .5f); } b.At(0, 0, 0).Beam(P(-.58f, 1.47f, -.47f), P(.58f, 1.47f, -.47f), .1f, .1f, s.Timber); foreach (int x in new[] { -1, 1 }) { b.At(x * .3f, 1.47f, -.47f, 90).Lathe(9, Iron * .55f, 1, 1, (.0f, -.02f), (.06f, -.02f), (.06f, .02f), (0, .02f)); }
                        Drape(b, 0, 1.38f, -.43f, team, .3f); var g = new Part { Pivot = P(0, .07f, -.44f), Motion = Motion.Bridge }; for (int i = 0; i < 7; i++) g.Mesh.At(0, 0, 0).Beam(P(-.41f, .03f, .07f + i * .148f), P(.41f, .03f, .07f + i * .148f), .14f, .05f, Wood * (.86f + .16f * MeshData.Hash(i, 2))); foreach (int x in new[] { -1, 1 }) { g.Mesh.At(0, 0, 0).Beam(P(x * .36f, -.02f, 0), P(x * .36f, -.02f, 1.04f), .08f, .07f, s.Timber); g.Mesh.Beam(P(x * .3f, .062f, .02f), P(x * .3f, .062f, 1.02f), .035f, .012f, Iron * .5f); g.Mesh.At(x * .4f, .06f, .92f).Box(.05f, .06f, .05f, Iron * .5f); } m.Parts.Add(g);
                        Fire(0, .3f, 0); m.Height = 1.6f; break;
                    }
                case Kind.Trap:
                    if ((v & 1) == 0)
                    {
                        // Abgedeckt: Reisig, Laub und Grassoden über dem Loch
                        b.At(0, -.03f, 0).Lathe(12, new Rgb(0x6E5236, Mat.Dirt), 1, .95f, (.47f, 0), (.4f, .05f), (0, .055f)); for (int i = 0; i < 9; i++) { float a = -.36f + i * .09f, r = MathF.Sqrt(MathF.Max(0, .17f - a * a)); b.At(0, 0, 0).Limb(P(a, .03f, -r), P(a + .05f, .035f, r), .013f, .009f, Wood * (.7f + .3f * MeshData.Hash(i, 1)), 4); if (i % 2 == 0) b.Limb(P(-r, .045f, a), P(r, .04f, a - .04f), .012f, .009f, Wood * .8f, 4); }
                        for (int i = 0; i < 26; i++) { float a = i * 2.4f, r = .07f * MathF.Sqrt(i) + .02f; b.At(MathF.Cos(a) * r, .035f, MathF.Sin(a) * r, i * 70, 12).Box(.09f, .008f, .06f, Rgb.Mix(new Rgb(0x7E8E3E, Mat.Leaf), new Rgb(0xB07A38, Mat.Leaf), MeshData.Hash(i, 5)), .5f); } m.Height = .3f; break;
                    }
                    Pit(b, 0, 0, true); m.Height = .3f; break;
                case Kind.Brazier:
                    {
                        // Eiserner Korb auf drei Beinen, daneben Pfeile und ein Pechtopf
                        var iron = Iron * .45f; for (int i = 0; i < 9; i++) { float a = i * .698f; b.At(MathF.Cos(a) * .3f, -.05f, MathF.Sin(a) * .3f, 90 - i * 40).Block(.2f, .1f, .13f, Rock * .9f, i + 30, .15f); } b.At(0, -.04f, 0).Cone(.28f, .25f, .07f, 12, new Rgb(0x4A3A2A, Mat.Dirt));
                        for (int i = 0; i < 3; i++) { float a = i * 2.094f + .4f; V3 o = P(MathF.Cos(a), 0, MathF.Sin(a)); b.At(0, 0, 0).Limb(P(o.X * .25f, 0, o.Z * .25f), P(o.X * .09f, .42f, o.Z * .09f), .02f, .018f, iron, 6); b.Limb(P(o.X * .09f, .42f, o.Z * .09f), P(o.X * .2f, .6f, o.Z * .2f), .018f, .016f, iron, 6); }
                        foreach (var (r, y) in new[] { (.13f, .46f), (.18f, .58f), (.21f, .72f) }) b.At(0, y, 0).Lathe(22, iron, 1, 1, (r - .012f, -.012f), (r + .012f, -.012f), (r + .012f, .012f), (r - .012f, .012f), (r - .012f, -.012f)); for (int i = 0; i < 12; i++) { float a = i * .5236f; b.At(0, 0, 0).Limb(P(MathF.Cos(a) * .1f, .43f, MathF.Sin(a) * .1f), P(MathF.Cos(a) * .22f, .78f, MathF.Sin(a) * .22f), .009f, .008f, iron, 4); }
                        foreach (var (y, r) in new[] { (.47f, .085f), (.53f, .115f), (.60f, .135f) }) Coals(b, 0, y, 0, r, r, 13, (int)(y * 100)); b.Flame(0, .58f, 0, .44f, .66f); b.Flame(.07f, .60f, .05f, .27f, .42f); b.Flame(-.08f, .59f, .03f, .25f, .36f); for (int i = 0; i < 3; i++) { float a = i * 2.1f; b.At(0, 0, 0).Limb(P(MathF.Cos(a) * .15f, .6f, MathF.Sin(a) * .15f), P(-MathF.Cos(a) * .06f, .84f, -MathF.Sin(a) * .06f), .026f, .022f, new Rgb(0x3A2A20, Mat.Bark), 6); }
                        b.At(.34f, 0, .2f).Lathe(9, Leather, 1, 1, (0, 0), (.055f, 0), (.065f, .24f), (.055f, .24f)); for (int i = 0; i < 6; i++) { float a = i * 1.05f; Arrow(b.At(0, 0, 0), P(.34f + MathF.Cos(a) * .035f, .44f, .2f + MathF.Sin(a) * .035f), P(.34f + MathF.Cos(a) * .02f, .16f, .2f + MathF.Sin(a) * .02f)); } b.At(-.32f, 0, .22f).Lathe(10, iron, 1, 1, (.05f, 0), (.085f, .03f), (.08f, .11f), (.07f, .12f)); b.At(-.32f, .1f, .22f).Cone(.07f, .068f, .012f, 10, new Rgb(0x1B1613, Mat.Metal)); b.At(0, 0, 0); m.Height = .95f; break;
                    }
                case Kind.Pitch:
                    {
                        // Zähe Lache mit gewulstetem Rand; an den Kanten zum Nachbarfeld ist sie überall gleich breit
                        int seed = v >> 4 & 3, f = v & 15; var tar = new Rgb(.020f, .016f, .013f, Mat.Water); var damp = new Rgb(.115f, .088f, .060f, Mat.Dirt); const int N = 22; const float High = .026f;
                        float Fill(float x, float z) => PitchCover(v, x, z);
                        // Träge Wellen: Der eine Teil läuft über die Feldgrenzen weiter, der andere gehört diesem Feld und glättet sich zum Rand hin
                        float Ooze(float x, float z) { float u = MathF.Max(0, (1 - 4 * x * x) * (1 - 4 * z * z)); return .0010f * (MathF.Sin(6.2832f * (x + 2 * z) + .4f) + .8f * MathF.Sin(6.2832f * (2 * x - z) + 2.1f) + .5f * MathF.Sin(6.2832f * (3 * x + z) + 4)) + .0024f * u * u * (MathF.Sin(8.2f * x + 4.4f * z + seed * 2.4f) + MathF.Sin(10.7f * z - 3.8f * x + seed * 1.3f + 1)); }
                        float Top(float x, float z) { float k = Math.Clamp(Fill(x, z) / .075f, -.6f, 1); return k < 0 ? k * .05f : High * MathF.Sqrt(k * (2 - k)) + Ooze(x, z) * k; }
                        void Sheet(Func<float, float, float> h, Rgb c, float x0, float z0, float x1, float z1, int nx)
                        {
                            float sx = (x1 - x0) / nx, sz = (z1 - z0) / nx; V3 At3(int i, int j) => P(x0 + i * sx, h(x0 + i * sx, z0 + j * sz), z0 + j * sz); V3 Nm(int i, int j) { float x = x0 + i * sx, z = z0 + j * sz; const float e = .012f; return P(h(x - e, z) - h(x + e, z), 2 * e, h(x, z - e) - h(x, z + e)).Normalized(); }
                            for (int i = 0; i < nx; i++) for (int j = 0; j < nx; j++) { V3 p = At3(i, j), q = At3(i + 1, j), r = At3(i + 1, j + 1), s = At3(i, j + 1); if (MathF.Max(MathF.Max(p.Y, q.Y), MathF.Max(r.Y, s.Y)) <= 0) continue; b.Raw(p, s, r, Nm(i, j), c, c, c); int m = b.Nor.Count; b.Nor[m - 2] = Nm(i, j + 1); b.Nor[m - 1] = Nm(i + 1, j + 1); b.Raw(p, r, q, Nm(i, j), c, c, c); m = b.Nor.Count; b.Nor[m - 2] = Nm(i + 1, j + 1); b.Nor[m - 1] = Nm(i + 1, j); }
                        }
                        b.At(0, 0, 0); int cells = MeshData.Coarse ? 10 : N; Sheet((x, z) => { float k = Math.Clamp((Fill(x, z) + .050f + .016f * MathF.Sin(x * 12.566f + z * 18.85f) + .013f * MathF.Sin(x * 31.416f - z * 25.133f + 1)) / .035f, -2, 1); return k * (k < 0 ? .060f : .010f); }, damp, -.5f, -.5f, .5f, .5f, MeshData.Coarse ? 10 : 24); Sheet(Top, tar, -.5f, -.5f, .5f, .5f, cells);
                        for (int i = 0; i < 9; i++)
                        {
                            // Zweige und Halme kleben in der Lache, dazwischen steigen Blasen auf
                            float a = i * 2.4f + seed, r = .08f + .26f * MeshData.Hash(seed + 3, i), l = .04f + .07f * MeshData.Hash(seed + 5, i), w = a * 3; b.At(0, 0, 0); if (i % 3 == 0) b.Limb(P(MathF.Cos(a) * r, .027f, MathF.Sin(a) * r), P(MathF.Cos(a) * r + l * MathF.Cos(w), .036f, MathF.Sin(a) * r + l * MathF.Sin(w)), .0055f, .0028f, new Rgb(.070f, .052f, .038f, Mat.Bark), 5);
                            else if (i % 3 == 1) b.Limb(P(MathF.Cos(a) * r, .028f, MathF.Sin(a) * r), P(MathF.Cos(a) * r + l * MathF.Cos(w), .031f, MathF.Sin(a) * r + l * MathF.Sin(w)), .0026f, .0022f, new Rgb(.190f, .150f, .082f) * (.7f + .5f * MeshData.Hash(seed, i + 9)), 4); else b.At(MathF.Cos(a) * r, High, MathF.Sin(a) * r).Blob(.012f + .1f * l, .006f + .05f * l, .012f + .1f * l, tar, i, 0, 9);
                        } if (seed == 0) Barrel(b, .3f, 0, .32f, .08f, .19f); m.Height = .3f; break;
                    }
            }
        }

        /// <summary>Wie weit eine Stelle vom Rand der Pechlache entfernt ist; außerhalb negativ. An den Kanten zum Nachbarfeld ist die Lache überall gleich breit.</summary>
        public static float PitchCover(int v, float x, float z)
        {
            int seed = v >> 4 & 3, f = v & 15; float a = MathF.Atan2(z, x), r = MathF.Sqrt(x * x + z * z), k = .37f + .030f * MathF.Sin(a * 3 + seed * 2.1f) + .020f * MathF.Sin(a * 5 + seed) + .010f * MathF.Sin(a * 9 + seed * 4) - r;
            for (int d = 0; d < 4; d++) if ((f >> d & 1) != 0)
                {
                    float o = d == 0 ? x : d == 1 ? -x : d == 2 ? z : -z, c = d < 2 ? z : x; if (o <= -.1f) continue; int e = d * 2 + (c > 0 ? 1 : 0);
                    k = MathF.Max(k, .335f + .03f * Math.Clamp(o * 2, 0, 1) + (MeshData.Hash(seed * 9 + e, 71) - .5f) * .10f * MathF.Sin(MathF.Max(0, o) * 6.283f) + (MeshData.Hash(seed * 9 + e, 72) - .5f) * .06f * MathF.Sin(MathF.Max(0, o) * 12.566f) - MathF.Abs(c));
                }
            for (int i = 0; i < 4; i++) if ((v >> 6 + i & 1) != 0 && (i % 2 == 0 ? x : -x) >= 0 && (i < 2 ? z : -z) >= 0) k = MathF.Max(k, .30f); return k;
        }
        /// <summary>
        /// In den Boden eingelassene Grube als Höhenfeld: closed = Seiten mit Ufer, Ecken mit Erdkeil. Am Rand ein kleiner Wall, der die Kante zum Gelände verdeckt.
        /// </summary>
        static void Pit(MeshData b, int joined, int corners, bool stakes)
        {
            const int N = 12; var soil = new Rgb(0x7A5C3E, Mat.Dirt); var mud = new Rgb(0x4E3E2C, Mat.Dirt); var turf = new Rgb(0x7C9A4C, Mat.Grass);
            float H(int i, int j)
            {
                float x = i / (float)N - .5f, z = j / (float)N - .5f, d = 9; if ((joined & 1) == 0) d = MathF.Min(d, .5f - x); if ((joined & 2) == 0) d = MathF.Min(d, .5f + x); if ((joined & 4) == 0) d = MathF.Min(d, .5f - z); if ((joined & 8) == 0) d = MathF.Min(d, .5f + z);
                for (int c = 0; c < 4; c++) if ((corners >> c & 1) != 0) { float cx = DX[c % 2] * .5f - x, cz = DY[2 + c / 2] * .5f - z; d = MathF.Min(d, MathF.Sqrt(cx * cx + cz * cz)); }
                float wide = stakes ? .16f : .3f, t = Math.Clamp((d - .05f) / wide, 0, 1); t = t * t * (3 - 2 * t); float edge = d < .001f ? .03f : .07f; return edge * (1 - t) - (stakes ? PitDepth * .95f : PitDepth) * t + (d < 1 ? .035f * (MeshData.Hash(i * 3 + j, j * 5 + i) - .5f) * (i % N == 0 || j % N == 0 ? 0 : 1) : 0);
            }
            V3 At2(int i, int j) => P(i / (float)N - .5f, H(i, j), j / (float)N - .5f); V3 Nm(int i, int j) { V3 a = P(-1f / N, H(i - 1, j), 0) - P(1f / N, H(i + 1, j), 0), c = P(0, H(i, j - 1), -1f / N) - P(0, H(i, j + 1), 1f / N); var q = V3.Cross(c, a).Normalized(); return q.Y < 0 ? q * -1 : q; }
            for (int i = 0; i < N; i++) for (int j = 0; j < N; j++)
                {
                    V3 p = At2(i, j), q = At2(i + 1, j), r = At2(i + 1, j + 1), s = At2(i, j + 1); float y = (p.Y + r.Y) / 2; var c = y > .035f ? Rgb.Mix(soil, turf, .35f).As(Mat.Dirt) : y > -.25f ? soil * (.85f + .3f * MeshData.Hash(i, j)) : mud; var n = (Nm(i, j) + Nm(i + 1, j + 1)).Normalized(); b.Raw(p, s, r, n, c, c, c); b.Raw(p, r, q, n, c, c, c);
                }
            for (int d = 0; d < 4; d++)
            {
                if ((joined >> d & 1) != 0) continue; b.At(0, 0, 0); var m = Turn(d, 0, -.3f, .5f); b.At(m.X, m.Y, m.Z, FaceYaw[d]).Box(1, .33f, .012f, soil * .9f);
                for (int i = 0; i < 7; i++) { int k = d * 11 + i; float a = -.45f + i * .15f; var p = Turn(d, a, .02f, .46f + .05f * MeshData.Hash(k, 1)); if (MeshData.Hash(k, 2) > .55f) b.At(p.X, p.Y, p.Z, k * 31).Block(.09f, .07f, .08f, Rock * .9f, k, .25f); else b.At(p.X, p.Y, p.Z, k * 31).Blob(.08f, .045f, .06f, MeshData.Hash(k, 3) > .5f ? turf : soil, k, .25f, 7); }
                if (!stakes) for (int i = 0; i < 4; i++) { var p = Turn(d, -.36f + i * .24f, -.12f, .33f); var q = Turn(d, -.36f + i * .24f + .02f, .2f, .5f); if (MeshData.Hash(d, i + 40) > .25f) { b.At(0, 0, 0).Limb(p, q, .02f, .017f, Wood * .75f, 5); b.Limb(q, q + (q - p).Normalized() * .07f, .016f, .001f, Wood * 1.15f, 5); } }
            }
            b.At(0, 0, 0); if (!stakes) { var w = new Rgb(.042f, .088f, .074f, Mat.Water); float y = -.34f; b.Raw(P(-.5f, y, -.5f), P(-.5f, y, .5f), P(.5f, y, .5f), P(0, 1, 0), w, w, w); b.Raw(P(-.5f, y, -.5f), P(.5f, y, .5f), P(.5f, y, -.5f), P(0, 1, 0), w, w, w); return; }
            for (int i = 0; i < 9; i++) { float x = -.24f + .24f * (i % 3) + .05f * (MeshData.Hash(i, 1) - .5f), z = -.24f + .24f * (i / 3) + .05f * (MeshData.Hash(i, 2) - .5f); b.Limb(P(x, -PitDepth, z), P(x + .02f, -.22f, z), .032f, .026f, Wood * .8f, 6); b.Limb(P(x + .02f, -.22f, z), P(x + .025f, -.06f, z), .025f, .002f, Wood * 1.2f, 6); }
            for (int i = 0; i < 10; i++) { float a = i * .628f; b.Limb(P(MathF.Cos(a) * .47f, .05f, MathF.Sin(a) * .47f), P(MathF.Cos(a) * .3f, -.05f - .1f * MeshData.Hash(i, 7), MathF.Sin(a) * .3f), .013f, .008f, Wood * .75f, 4); }
        }
        /// <summary>Sturmleiter, vom Boden bis über die Brustwehr, an der Mauer in Richtung +z lehnend.</summary>
        public static MeshData Ladder(float top)
        {
            var b = new MeshData(); foreach (int q in new[] { -1, 1 }) b.Limb(P(q * .13f, -.05f, -.28f), P(q * .12f, top + .3f, .1f), .026f, .022f, Wood, 6); int n = (int)((top + .25f) / .17f); for (int i = 0; i < n; i++) { float t = (i + .7f) / n; b.Limb(P(-.14f, -.05f + (top + .35f) * t, -.28f + .38f * t), P(.14f, -.05f + (top + .35f) * t, -.28f + .38f * t), .015f, .015f, Wood * 1.12f, 5); } return b;
        }
    }
}
