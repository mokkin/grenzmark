using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>
    /// Was Wachturm und Feste mit der Mauer verbindet. Ein Wachturm in der Mauer steht auf einem runden Sockel, um den der Wehrgang herumführt; wo einer anschließt, öffnet sich im Turm eine Tür,
    /// und unten liegt eine zum Hof. An der Feste läuft die Mauer bis an den Ring oder den Eckturm und endet dort an einer Pforte.
    /// </summary>
    public static partial class Models
    {
        const float Socket = .64f, Deg = 57.29578f;
        /// <summary>Läuft der Wehrgang durch diese Bauten hindurch? Nach den Regeln vor 0.17 noch nicht.</summary>
        static bool Joins(World w, Kind k) => w.Rules > 8 && World.Keeps(k);
        /// <summary>Was auf einem Feld neben dem Turm anschließt: 0 nichts, 1 Mauer, 2 Tor, 3 Bastion.</summary>
        static int Tie(World w, int x, int y) { var o = At(w, x, y); return o == null || !o.IsBuilding ? 0 : o.Def.Deck ? o.Kind == Kind.Gate ? 2 : o.Kind == Kind.Bastion ? 3 : 1 : World.Keeps(o.Kind) ? 1 : 0; }
        static float TieTop(int k) => k == 2 ? GateTop : k == 3 ? BastionTop : WallTop;
        /// <summary>Anschlüsse ringsum: je Feld am Rand zwei Bits, beim Wachturm dahinter die Seite der unteren Tür (0 = keine). 0 = steht für sich.</summary>
        public static long Ties(World w, Entity e)
        {
            if (!Joins(w, e.Kind)) return 0; long f = 0; int n = e.Size;
            for (int d = 0; d < 4; d++) for (int i = 0; i < n; i++) f |= (long)Tie(w, d == 0 ? e.TX + n : d == 1 ? e.TX - 1 : e.TX + i, d == 2 ? e.TY + n : d == 3 ? e.TY - 1 : e.TY + i) << 2 * (d * n + i);
            return f == 0 || n > 1 ? f : f | (long)Math.Max(0, e.Door + 1) << 8 | (long)(e.Id % 3) << 12;
        }
        /// <summary>Wohin Wachturm und Feste schauen: mit der Tür zum Hof; ohne Mauer daneben, wohin der Spieler sie gestellt hat.</summary>
        public static float Front(World w, Entity e)
        {
            if (e.Door >= 0 && Joins(w, e.Kind)) return MathF.Atan2(Pathfinder.DX[e.Door], Pathfinder.DY[e.Door]) * Deg;
            // Ohne Tür unten hängt das Wappentuch wenigstens an einer freien Seite, nicht vor einer der Türen zum Wehrgang
            if (e.Door == -1 && e.Kind == Kind.Tower && Joins(w, e.Kind)) for (int i = 0; i < 4; i++) { int d = (e.Facing + i) % 4; if (Tie(w, e.TX + Pathfinder.DX[d], e.TY + Pathfinder.DY[d]) == 0) return FaceYaw[d]; }
            return FaceYaw[e.Facing];
        }
        /// <summary>Höhe des Fußbodens im Turm: an jeder Seite so hoch wie der Wehrgang davor.</summary>
        static float Sill(World w, Entity b, float x, float y)
        {
            if (b.Door < -1) return 0; float dx = x - b.TX - b.Size * .5f, dy = y - b.TY - b.Size * .5f; int d = MathF.Abs(dx) > MathF.Abs(dy) ? dx > 0 ? 0 : 1 : dy > 0 ? 2 : 3, i = Math.Clamp((int)MathF.Floor(d < 2 ? y - b.TY : x - b.TX), 0, b.Size - 1);
            int k = Tie(w, d == 0 ? b.TX + b.Size : d == 1 ? b.TX - 1 : b.TX + i, d == 2 ? b.TY + b.Size : d == 3 ? b.TY - 1 : b.TY + i); return TieTop(k);
        }
        /// <summary>Ist jemand an dieser Stelle hinter einer Tür des Turms oder der Feste verschwunden?</summary>
        public static bool Hidden(World w, float x, float y, bool up)
        {
            int tx = (int)MathF.Floor(x), ty = (int)MathF.Floor(y); Entity b = null; if (w.Paths.Indoors(tx, ty)) b = w.Get(w.Occ[ty * w.Size + tx]);
            else if (!up)
            {
                // In der Mauerecke steht die Pforte schon im Feld davor
                int cx = x - tx < .5f ? -1 : 1, cy = y - ty < .5f ? -1 : 1; if (w.Paths.Indoors(tx + cx, ty + cy)) { var o = w.Get(w.Occ[(ty + cy) * w.Size + tx + cx]); if (o != null && o.Door > 3 && Pathfinder.DX[o.Door] == -cx && Pathfinder.DY[o.Door] == -cy) b = o; }
            }
            if (b == null) return false; float dx = x - b.TX - b.Size * .5f, dy = y - b.TY - b.Size * .5f; if (b.Kind == Kind.Fortress) return MathF.Max(MathF.Abs(dx), MathF.Abs(dy)) < 1.80f;
            return MathF.Sqrt(dx * dx + dy * dy) < (up ? .45f : b.Door > 3 ? .94f : .68f);
        }

        /// <summary>Modell zu <see cref="Ties"/>, in den Himmelsrichtungen der Karte, nicht in denen des Turms.</summary>
        public static Model Joint(Kind k, long ties, Faction faction)
        {
            var m = new Model(); m.Parts.Add(new Part()); var b = m.Parts[0].Mesh; var s = Of((int)faction); float skin = s.Manner == Manner.Plain ? 0 : .042f; int At(int d, int i, int n) => (int)(ties >> 2 * (d * n + i) & 3);
            if (k == Kind.Tower)
            {
                int door = (int)(ties >> 8 & 15) - 1, seed = (int)(ties >> 12 & 3); bool Open(float a, float half) { for (int d = 0; d < 4; d++) if (At(d, 0, 1) != 0 && MathF.Abs(Around(a - MathF.Atan2(DY[d], DX[d]))) < half) return true; return false; }
                Plinth(b, Open, seed);
                for (int d = 0; d < 4; d++) { int q = At(d, 0, 1); if (q == 0) { if (d != door) CrossSlit(b, d, 0, .46f, Socket + .01f, d * 13 + seed); continue; } Stub(b, d, 0, .28f, .5f, TieTop(q), true, true, seed + d * 5); Archway(b, s, d, 0, TieTop(q), .385f + skin, MathF.Min(.72f, TowerTop - .16f - TieTop(q)), seed + d); }
                // Scharten schräg zu den Mauern; in der Ecke hängt zum Hof hin das Wappentuch
                float gate = door >= 0 ? MathF.Atan2(Pathfinder.DY[door], Pathfinder.DX[door]) : 9; for (int i = 0; i < 4; i++) { float a = (i + .5f) * MathF.PI / 2; if (door < 4 || MathF.Abs(Around(a - gate)) > .5f) Loop(b, s, a, .376f, 1.52f, .30f, i * 9 + 60); }
                if (door >= 0) Postern(b, m, s, gate, door > 3);
            }
            else for (int d = 0; d < 4; d++) for (int i = 0; i < 4; i++)
                    {
                        int q = At(d, i, 4); if (q == 0) continue; float along = i - 1.5f, top = TieTop(q); bool tower = i == 0 || i == 3; Stub(b, d, along, 1.42f, 2, top, i == 0 || At(d, i - 1, 4) == 0, i == 3 || At(d, i + 1, 4) == 0, d * 7 + i);
                        if (tower) Archway(b, s, d, MathF.Sign(along) * 1.44f, top, 1.825f + skin, MathF.Min(.72f, 2.10f - top), d + i); else Porch(b, s, d, along, top, 1.78f, d * 3 + i);
                    }
            b.At(0, 0, 0); return m;
        }
        static float Around(float a) { while (a > MathF.PI) a -= 2 * MathF.PI; while (a < -MathF.PI) a += 2 * MathF.PI; return a; }
        static Rgb Trim(Style s) => s.Manner == Manner.Stave ? s.Timber : Rgb.Mix(Rock, s.Tower.As(Mat.Rock), .55f) * 1.04f;

        /// <summary>Runder Sockel in den Steinen und der Höhe der Mauer, mit Brustwehr, wo kein Wehrgang anschließt.</summary>
        static void Plinth(MeshData b, Func<float, float, bool> open, int seed)
        {
            b.At(0, -.25f, 0).Lathe(28, Stone * .78f, 1, 1, (Socket - .01f, 0), (Socket - .035f, WallTop + .2f), (0, WallTop + .2f)); const float Foot = -.12f; const int Rows = 5, N = 12; float h = (WallTop - .04f - Foot) / Rows, u = MathF.PI * 2 / N;
            void Ring(float a, float r, float y, float w, float high, float deep, Rgb c, int k, float rough = .05f) => b.At(MathF.Cos(a) * r, y, MathF.Sin(a) * r, 90 - a * Deg).Block(w, high, deep, c, k, rough);
            for (int r = 0; r < Rows; r++) { float o = r == 0 ? .055f : r == 1 ? .025f : 0; for (int i = 0; i < N; i++) { float a = (i + r % 2 * .5f) * u; if (open(a, .74f)) continue; int k = seed * 131 + r * 17 + i; Ring(a, Socket - .05f + o + .018f * MeshData.Hash(k, 3), Foot + r * h, u * (Socket + o) * .99f, h * .97f, .12f, Rock * (.93f + .16f * MeshData.Hash(k, 1)), k); } }
            // Umgang aus Platten, Kragsteine, Brustwehr mit Zinnen
            b.At(0, WallTop - .09f, 0).Lathe(28, Rock * .8f, 1, 1, (0, 0), (Socket, 0), (Socket, .08f), (0, .08f)); for (int i = 0; i < N; i++) Ring((i + .5f) * u, .505f, WallTop - .05f, .255f, .05f + .012f * MeshData.Hash(seed, i), .24f, Rock * (.86f + .14f * MeshData.Hash(seed + 9, i)), seed + i);
            for (int i = 0; i < N; i++) { float a = i * u; if (!open(a, .80f)) Ring(a, Socket + .01f, WallTop - .13f, .11f, .12f, .13f, Rock * .9f, seed + i + 30, .06f); a = (i + .5f) * u; if (!open(a, .88f)) Ring(a, Socket - .02f, WallTop, u * Socket * 1.03f, .15f, .15f, Rock * (.90f + .14f * MeshData.Hash(seed + 9, i + 40)), seed + i + 50); }
            for (int i = 0; i < 8; i++) { float a = (i + .5f) * MathF.PI / 4; if (open(a, .95f)) continue; Ring(a, Socket - .015f, WallTop + .13f, .29f, .24f, .17f, Rock * 1.04f, seed + i); Ring(a, Socket - .015f, WallTop + .355f, .33f, .05f, .21f, Rock * 1.12f, seed + i + 50); }
        }
        /// <summary>Kurzes Stück Mauer vom Rand des Felds bis an den Turm: from, to = Abstand von der Mitte, along = Mitte quer dazu, left und right = Flanken mit Quadern und Brustwehr.</summary>
        static void Stub(MeshData b, int d, float along, float from, float to, float top, bool left, bool right, int seed)
        {
            MeshData L(float a, float y, float o) { var p = Turn(d, along + a, y, o); return b.At(p.X, p.Y, p.Z, FaceYaw[d]); } float len = to - from, mid = (from + to) / 2; int deep = Math.Max(1, (int)MathF.Round(len / .33f)); float w = len / deep; L(0, -.25f, mid).Box(1, top + .2f, len, Stone * .78f);
            for (int i = 0; i < 3; i++) for (int j = 0; j < deep; j++) L((i - 1) / 3f, top - .055f, from + (j + .5f) * w).Block(.323f, .055f + .012f * MeshData.Hash(seed, i * 7 + j), w * .97f, Rock * (.86f + .14f * MeshData.Hash(seed + 9, i * 5 + j)), seed + i * 13 + j, .05f);
            const float Foot = -.12f; int rows = Math.Max(3, (int)MathF.Round((top - .04f - Foot) / .265f)); float h = (top - .04f - Foot) / rows;
            foreach (int q in new[] { -1, 1 })
            {
                if (!(q < 0 ? left : right)) continue;
                for (int r = 0; r < rows; r++) for (int j = 0; j < deep; j++) { int k = seed * 131 + r * 11 + j + q * 5; L(q * (.455f + (r == 0 ? .055f : r == 1 ? .025f : 0) + .018f * MeshData.Hash(k, 3)), Foot + r * h, from + (j + .5f) * w).Block(.12f, h * .97f, w * .985f, Rock * (.93f + .16f * MeshData.Hash(k, 1)), k, .05f); }
                for (int j = 0; j < deep; j++) { L(q * .475f, top, from + (j + .5f) * w).Block(.15f, .15f, w * .985f, Rock * (.90f + .14f * MeshData.Hash(seed + q, j + 40)), seed + j + q * 3, .05f); if (w < .25f) continue; L(q * .48f, top + .13f, from + (j + .5f) * w).Block(.17f, .24f, w * .62f, Rock * 1.04f, seed + j + q, .05f); L(q * .48f, top + .355f, from + (j + .5f) * w).Block(.21f, .05f, w * .72f, Rock * 1.12f, seed + j + q + 50, .05f); }
            }
        }
        /// <summary>Türöffnung zum Wehrgang: Durchgang, der sich nach hinten im Dunkeln verliert, zwischen Gewändesteinen unter einem Rundbogen, daneben der aufgestoßene Türflügel.</summary>
        static void Archway(MeshData b, Style s, int d, float along, float y, float face, float high, int seed, bool leaf = true)
        {
            V3 T(float a, float up, float o) => Turn(d, along + a, y + up, face + o); MeshData L(float a, float up, float o) { var p = T(a, up, o); return b.At(p.X, p.Y, p.Z, FaceYaw[d]); } var c = Trim(s); const float Half = .15f; float spring = high - Half;
            // Unten fällt noch Tageslicht auf die Schwelle, darüber wird es schwarz
            {
                const int Steps = 6; var rim = new System.Collections.Generic.List<V3> { new V3(Half, 0, 0), new V3(Half, .14f, 0) }; for (int i = 0; i <= Steps; i++) { float t = MathF.PI * i / Steps; rim.Add(new V3(MathF.Cos(t) * Half, spring + MathF.Sin(t) * Half, 0)); } rim.Add(new V3(-Half, .14f, 0)); rim.Add(new V3(-Half, 0, 0));
                Rgb Shade(float up) => Dark * (.16f + .95f * MathF.Max(0, 1 - up / .30f)); var mid = T(0, .26f, 0); var n = Turn(d, 0, 0, 1); b.At(0, 0, 0);
                for (int i = 0; i < rim.Count; i++) { var p = rim[i]; var q = rim[(i + 1) % rim.Count]; V3 P0 = T(p.X, p.Y, 0), P1 = T(q.X, q.Y, 0); if (V3.Dot(V3.Cross(P0 - mid, P1 - mid), n) > 0) b.Raw(mid, P0, P1, n, Shade(.26f), Shade(p.Y), Shade(q.Y)); else b.Raw(mid, P1, P0, n, Shade(.26f), Shade(q.Y), Shade(p.Y)); }
            }
            int rows = Math.Max(2, (int)MathF.Round(spring / .17f)); foreach (int q in new[] { -1, 1 }) for (int i = 0; i < rows; i++) L(q * (Half + .035f + .012f * (i % 2)), i * spring / rows, -.015f).Block(.085f + .025f * (i % 2), spring / rows * .97f, .17f, c * (.94f + .12f * MeshData.Hash(seed + q, i)), seed + i + q * 7, .05f);
            for (int i = 0; i < 7; i++) { float t = MathF.PI * (i + .5f) / 7; L(MathF.Cos(t) * (Half + .04f), spring + MathF.Sin(t) * (Half + .04f) - .045f, -.015f).Block(.088f, .088f, .175f, c * (i == 3 ? 1.14f : 1 + .08f * MeshData.Hash(seed, i + 9)), seed + i + 20, .05f); }
            L(0, -.012f, .06f).Block(.38f, .035f, .16f, Rock * 1.06f, seed + 3, .05f);
            b.At(0, 0, 0); if (!leaf) return;
            // Der Flügel lehnt neben der Öffnung an der Wand
            int side = seed % 2 == 0 ? 1 : -1; var hinge = new V3(side * (Half + .035f), .012f, .082f); const float Wide = .215f, Swing = .36f; V3 Out(float u, float up, float o) => T(hinge.X + side * (MathF.Cos(Swing) * u - MathF.Sin(Swing) * o), hinge.Y + up, hinge.Z + MathF.Sin(Swing) * u + MathF.Cos(Swing) * o); V3 dir = Out(1, 0, 0) - Out(0, 0, 0); float yaw = MathF.Atan2(-dir.Z, dir.X) * Deg, tall = spring + .05f;
            MeshData F(float u, float up, float o) { var p = Out(u, up, o); return b.At(p.X, p.Y, p.Z, yaw); } var plank = s.Manner == Manner.Stave ? s.Timber * 1.5f : Wood * .92f; for (int i = 0; i < 3; i++) F((i + .5f) * Wide / 3, 0, 0).Box(Wide / 3 * .95f, tall - .018f * (i % 2), .024f, plank * (.90f + .2f * MeshData.Hash(seed + 31, i))); foreach (float v in new[] { .18f, .78f }) F(Wide * .47f, tall * v, 0).Box(Wide * .92f, .030f, .036f, Iron * .55f); F(Wide * .82f, tall * .47f, .018f).Blob(.016f, .016f, .014f, Iron * .8f, 1, 0, 6); b.At(0, 0, 0);
        }
        /// <summary>Schießscharte in einem runden Turm, in Stein oder bei den Wikingern in Holz gefasst. a = Richtung, r = Halbmesser der Wand.</summary>
        static void Loop(MeshData b, Style s, float a, float r, float y, float h, int seed)
        {
            r += s.Manner == Manner.Stave ? .030f : s.Manner == Manner.Frankish ? .016f : s.Manner == Manner.Ottoman ? .008f : 0; float yaw = 90 - a * Deg, c = MathF.Cos(a), q = MathF.Sin(a); MeshData L(float side, float up, float o) => b.At(c * (r + o) - q * side, y + up, q * (r + o) + c * side, yaw); var t = Trim(s);
            L(0, 0, -.005f).Box(.044f, h, .03f, Dark * .3f); foreach (int j in new[] { -1, 1 }) for (int i = 0; i < 3; i++) L(j * (.050f + .006f * ((i + j + 1) % 2)), i * h / 3, -.004f).Block(.056f + .012f * ((i + j + 1) % 2), h / 3 * .97f, .058f, t * (.95f + .12f * MeshData.Hash(seed + j, i)), seed + i + j * 5, .05f);
            L(0, h, -.002f).Block(.175f, .055f, .064f, t * 1.05f, seed + 11, .05f); L(0, -.045f, .002f).Block(.19f, .045f, .072f, t * .98f, seed + 13, .05f); b.At(0, 0, 0);
        }
        /// <summary>Vorbau an der Ringmauer der Feste, in dem der Wehrgang endet.</summary>
        static void Porch(MeshData b, Style s, int d, float along, float y, float face, int seed)
        {
            MeshData L(float a, float up, float o) { var p = Turn(d, along + a, y + up, face + o); return b.At(p.X, p.Y, p.Z, FaceYaw[d]); } var wall = s.Manner == Manner.Stave ? new Rgb(0x9A958A, Mat.Masonry) : s.Tower * 1.02f; const float High = .90f, Deep = .46f;
            L(0, -.04f, -Deep / 2 - .02f).Box(.60f, High, Deep, wall); foreach (int q in new[] { -1, 1 }) for (int i = 0; i < 5; i++) L(q * .285f, -.02f + i * .18f, -.03f).Block(.10f + .04f * (i % 2), .172f, .12f, Trim(s) * (.95f + .1f * MeshData.Hash(seed, i + q)), seed + i + q * 9, .05f);
            L(0, High - .05f, -Deep / 2 + .01f).Block(.70f, .07f, Deep + .10f, Rock * .96f, seed, .04f); for (int i = 0; i < 3; i++) L((i - 1) * .255f, High + .015f, .0f).Block(.155f, .17f, .13f, Rock * 1.05f, seed + i + 4, .05f); foreach (int q in new[] { -1, 1 }) L(q * .285f, High + .015f, -.26f).Block(.13f, .17f, .17f, Rock * 1.05f, seed + q + 8, .05f);
            Archway(b, s, d, along, y, face, .74f, seed);
        }
        /// <summary>Pforte unten im Sockel; in der Mauerecke sitzt sie schräg in einem kleinen Vorbau.</summary>
        static void Postern(MeshData b, Model m, Style s, float a, bool corner)
        {
            float yaw = 90 - a * Deg, c = MathF.Cos(a), q = MathF.Sin(a), face = corner ? .92f : Socket + .02f; V3 T(float side, float y, float o) => P(c * (face + o) - q * side, y, q * (face + o) + c * side); MeshData L(float side, float y, float o) { var p = T(side, y, o); return b.At(p.X, p.Y, p.Z, yaw); }
            if (corner) { L(0, -.2f, -.26f).Box(.47f, 1.08f, .52f, Stone * .8f); foreach (int j in new[] { -1, 1 }) for (int i = 0; i < 4; i++) L(j * (.185f - .012f * (i % 2)), -.06f + i * .225f, -.03f).Block(.085f + .03f * (i % 2), .218f, .11f, Rock * (.96f + .12f * MeshData.Hash(i, j + 7)), i + j * 7 + 40, .05f); L(0, .87f, -.22f).Block(.52f, .07f, .58f, Rock * 1.04f, 5, .04f); L(0, .935f, -.30f).Block(.40f, .06f, .42f, Rock * .98f, 6, .05f); }
            var at = T(0, 0, corner ? .005f : -.01f); Door(b, s, at.X, .02f, at.Z, yaw, .28f, .58f); b.At(0, 0, 0); if (!corner) { foreach (int j in new[] { -1, 1 }) { var t = T(j * .33f, .10f, .07f); Torch(b, t.X, t.Y, t.Z); } return; } var one = T(.30f, .05f, -.03f); Torch(b, one.X, one.Y, one.Z);
        }
    }
}
