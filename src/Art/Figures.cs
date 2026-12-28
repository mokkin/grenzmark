using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Knochen, gezählt ab dem ersten Knochen des jeweiligen Körpers.</summary>
    public static class Bones
    {
        public const int Hips = 0, Chest = 1, Head = 2, ArmR = 3, ForeR = 4, HandR = 5, ArmL = 6, ForeL = 7, HandL = 8, LegR = 9, ShinR = 10, FootR = 11, LegL = 12, ShinL = 13, FootL = 14, Cape = 15, Cape2 = 16, Extra = 17, Man = 18;
        /// <summary>Vierbeiner: danach je Bein vier Knochen (vorn links, vorn rechts, hinten links, hinten rechts): Schulter oder Oberschenkel, Unterarm oder Unterschenkel, Röhre, Huf. Seat ist kein Knochen, sondern der Sitzpunkt des Reiters.</summary>
        public const int Body = 0, Rump = 1, Neck = 2, Neck2 = 3, Skull = 4, EarL = 5, EarR = 6, Tail = 7, Tail2 = 8, Tail3 = 9, Mane = 10, Mane2 = 11, Legs = 12, Leg = 4, Quad = 28;
        public const int Frame = 0, Mover = 1, Winch = 2, Wheel = 3;
        /// <summary>Griffmitte der rechten Hand in Ruhelage; links gespiegelt.</summary>
        public static readonly V3 Grip = Models.NewGrip();
    }

    /// <summary>Einheiten mit Skelett und weicher Haut. Ruhelage: aufrecht, Arme hängen; Waffen zeigen in der Hand nach +Z.</summary>
    public static partial class Models
    {
        static V3 GripR => new V3(.18f, .255f, .012f); static V3 GripL => new V3(-.18f, .255f, .012f);     // Schnittmaß vor dem Umformen
        static float Step(float a, float b, float x) { x = (x - a) / (b - a); x = x < 0 ? 0 : x > 1 ? 1 : x; return x * x * (3 - 2 * x); }

        static int AddMan(Rig r)
        {
            int o = r.Count; foreach (var j in Human) r.Add(j.X, j.Y, j.Z); return o;
        }
        // ------------------------------------------------------------ Körper
        static void On(MeshData b, int bone) { b.Weigh = null; b.Bone = bone; b.Group(); }


        static void InHand(MeshData b, int o, bool right, Action<MeshData> a) { On(b, o + (right ? Bones.HandR : Bones.HandL)); var g = right ? GripR : GripL; b.Group(g.X, g.Y, g.Z); a(b); b.Group(); }

        // ------------------------------------------------------------ Kleidung und Rüstung
        /// <summary>Kurzer Rosshaarbusch auf der Helmspitze.</summary>
        static void Crest(MeshData b, float y, Rgb c) { b.At(0, y - .014f, -.004f).Lathe(8, Brass * .8f, 1, 1, (.012f, 0), (.014f, .01f), (.006f, .026f), (0, .03f)); for (int i = 0; i < 11; i++) { float a = i * .571f, q = MeshData.Hash(i, 5), r = .012f + .012f * q; V3 k = P(MathF.Cos(a) * r, y + .03f + .012f * q, -.03f + MathF.Sin(a) * r); b.At(0, 0, 0).Limb(P(0, y + .01f, -.004f), k, .006f, .008f, c.As(Mat.Fur) * (.62f + .25f * q), 5); b.Limb(k, k + P(MathF.Cos(a) * .01f, -.055f - .03f * q, -.05f), .008f, .002f, c.As(Mat.Fur) * (.55f + .25f * q), 5); } b.At(0, 0, 0); }
        /// <summary>
        /// Drachenschild am Unterarm: in Ruhe quer, denn der Arm liegt beim Tragen waagerecht hinter dem aufrechten Schild.
        /// Bemaltes Leinen auf gebogenen Brettern, Rand aus Rohhaut; charge: 0 Kreuz, 1 Balken mit Sparren, 2 Schrägbalken, 3 gespalten mit Kreuz im Haupt.
        /// </summary>
        static void KiteShield(MeshData b, Rgb c, int charge = 0, Rgb? second = null)
        {
            const float Low = -.262f, Wide = .080f, Top = .232f, Half = .150f; bool fine = !MeshData.Coarse; c = c.As(Mat.Leather) * 1.04f; var ink = (second ?? Linen).As(Mat.Leather) * .94f;
            float W(float y) => y > Wide ? Half * MathF.Pow(MathF.Max(0, 1 - MathF.Pow((y - Wide) / (Top - Wide), 2.7f)), .52f) : Half * (1 - MathF.Pow((Wide - y) / (Wide - Low), 1.62f)); float Y(float t) => t < .62f ? Low + (Wide - Low) * MathF.Pow(MathF.Sin(t / .62f * MathF.PI / 2), 1.12f) : Wide + (Top - Wide) * MathF.Sin((t - .62f) / .38f * MathF.PI / 2);
            V3 At(float x, float y, float off = 0) { float q = x / .155f, k = y / .30f; return P(y, .055f - x, .035f + .046f * (1 - q * q) - .012f * k * k + off); } V3 Nor(float x, float y) => V3.Cross(At(x, y + .004f) - At(x, y - .004f), At(x - .004f, y) - At(x + .004f, y)).Normalized();
            b.At(0, 0, 0).Shell(16, 8, (u, v) => { float y = Y(u); return At((1 - 2 * v) * W(y), y); }, (u, v) => c * (1 - .22f * MathF.Pow(MathF.Abs(1 - 2 * v), 6)));
            // Rückseite: Bretter der Länge nach, jedes mit eigener Farbe und Maserung
            int rows = fine ? 12 : 6, boards = fine ? 6 : 1; for (int j = 0; j < boards; j++)
            {
                var g = new V3[rows + 1, 3]; float x0 = Half - 2 * Half * j / boards + .003f, x1 = Half - 2 * Half * (j + 1) / boards - .003f, deep = -.0100f - .0011f * (j * 7 % 3), tone = .84f + .30f * MeshData.Hash(j, 611); for (int i = 0; i <= rows; i++) { float y = Y(i / (float)rows), w = W(y); for (int k = 0; k < 3; k++) g[i, k] = At(Math.Clamp(x0 + (x1 - x0) * k / 2, -w, w), y, deep); }
                b.Mantle(g, (i, k) => new Rgb(.250f, .176f, .112f, Mat.Timber) * tone, P(0, 0, -1), (i, k) => (Y(i / (float)rows) + j * .31f, k * .025f + j * .17f), .6f);
            }
            void Stroke(float x0, float y0, float x1, float y1, float w, Rgb k) { int n = fine ? 9 : 3; var p = new V3[n + 1]; var q = new V3[n + 1]; for (int i = 0; i <= n; i++) { float t = i / (float)n, x = Lerp(x0, x1, t), y = Lerp(y0, y1, t); p[i] = At(x, y, .0004f); q[i] = Nor(x, y); } b.Band(p, q, w, .0011f, k); }
            switch (charge)
            {
                case 1: Stroke(-.143f, .115f, .143f, .115f, .034f, ink); foreach (int s in new[] { -1, 1 }) Stroke(s * .112f, -.030f, 0, .055f, .030f, ink); break;
                case 2: Stroke(-.112f, .185f, .088f, -.115f, .046f, ink); break;
                case 3: Stroke(0, -.235f, 0, .222f, .008f, ink); foreach (int s in new[] { -1, 1 }) { Stroke(s * .072f, .075f, s * .072f, .165f, .017f, ink); Stroke(s * .072f - .033f, .125f, s * .072f + .033f, .125f, .017f, ink); } break;
                default: Stroke(0, -.236f, 0, .226f, .030f, ink); Stroke(-.146f, .085f, .146f, .085f, .030f, ink); break;
            }
            // Rand, Nägel und Buckel; hinten Armriemen und Polster
            int rim = fine ? 44 : 12; var edge = new Rgb(0x7E6547, Mat.Leather); V3 Rim(int i) { float t = (i % rim) / (float)rim * 2; bool right = t < 1; float y = Y(right ? t : 2 - t); return At((right ? -1 : 1) * W(y), y, -.004f); } b.At(0, 0, 0); for (int i = 0; i < rim; i++) b.Limb(Rim(i), Rim(i + 1), .0062f, .0062f, edge, 5);
            var h = At(0, .085f); b.At(h.X, h.Y, h.Z + .0005f, 0, 90).Lathe(14, Iron * .95f, 1, 1, (.036f, 0), (.036f, .0030f), (.026f, .0050f), (.024f, .014f), (.013f, .024f), (0, .027f)); if (!fine) { b.At(0, 0, 0); return; }
            for (int i = 0; i < 14; i++) { float y = Y((i % 7 + .7f) / 7.4f), x = (i < 7 ? 1 : -1) * MathF.Max(0, W(y) - .013f); var n = At(x, y, .001f); b.At(n.X, n.Y, n.Z).Blob(.0034f, .0034f, .0026f, Iron * .72f, 0, 0, 5); }
            // Polster, ein Riemen für die Faust, einer für den Unterarm und der Tragegurt, der hinten lose durchhängt
            var strap = Leather * .62f; void Loop(float x, float w, params (float y, float z)[] q) { var p = new V3[q.Length]; var n = new V3[q.Length]; for (int i = 0; i < q.Length; i++) p[i] = P(q[i].y, .055f - x, q[i].z); for (int i = 0; i < q.Length; i++) { var d = (p[Math.Min(i + 1, q.Length - 1)] - p[Math.Max(i - 1, 0)]).Normalized(); n[i] = V3.Cross(P(0, 1, 0), d); } b.At(0, 0, 0).Band(p, n, w, .0032f, strap); foreach (int e in new[] { 0, q.Length - 1 }) b.At(p[e].X, p[e].Y, p[e].Z - .003f).Blob(.0055f, .0055f, .0030f, Iron * .75f, 0, 0, 6); b.At(0, 0, 0); }
            float back = At(-.010f, 0, -.0125f).Z; b.At(0, .070f, back - .003f).Blob(.052f, .070f, .0065f, Leather * .92f, 0, 0, 12); Loop(.055f, .017f, (-.052f, back - .004f), (-.034f, .030f), (-.016f, .008f), (0, .003f), (.016f, .008f), (.034f, .030f), (.052f, back - .004f)); Loop(-.036f, .024f, (-.056f, back - .004f), (-.047f, .022f), (-.040f, -.012f), (-.020f, -.034f), (0, -.040f), (.020f, -.034f), (.040f, -.012f), (.047f, .022f), (.056f, back - .004f));
            var g0 = At(.082f, .150f, -.013f); var g1 = At(-.082f, .150f, -.013f); var gp = new V3[9]; var gn = new V3[9]; for (int i = 0; i < 9; i++) { float s = i / 8f; gp[i] = V3.Mix(g0, g1, s) + P(-.105f * MathF.Sin(s * MathF.PI), 0, -.022f * MathF.Sin(s * MathF.PI)); gn[i] = P(0, 0, -1); } b.Band(gp, gn, .013f, .0028f, strap * .9f); b.At(gp[6].X, gp[6].Y, gp[6].Z - .003f).Box(.010f, .016f, .003f, Brass * .8f); foreach (var e in new[] { g0, g1 }) b.At(e.X, e.Y, e.Z - .002f).Blob(.0055f, .0055f, .0030f, Iron * .75f, 0, 0, 6); b.At(0, 0, 0);
        }
        // ------------------------------------------------------------ Waffen, Griff im Ursprung, Schaft entlang +Z, Schneide nach unten
        static void Haft(MeshData b, float z0, float z1, float r, Rgb c) { r *= .76f; var mid = P(r * .22f, r * .12f, z0 + (z1 - z0) * .52f); b.At(0, 0, 0).Limb(P(0, 0, z0), mid, r, r * 1.03f, c, 8); b.Limb(mid, P(0, 0, z1), r * 1.03f, r * .90f, c, 8); }
        static void Wrap(MeshData b, float z0, float z1, float r, Rgb c, int n = 5) { r *= .78f; for (int i = 0; i < n; i++) { float t = (i + .5f) / n, h = (z1 - z0) / n; b.At(0, 0, z0 + (z1 - z0) * t - h * .45f, 0, 90).Lathe(8, c * (i % 2 == 0 ? 1 : .85f), 1, 1, (r * .9f, 0), (r * 1.12f, h * .2f), (r * 1.12f, h * .7f), (r * .9f, h * .9f)); } b.At(0, 0, 0); }
        static void Pike(MeshData b, float z0, float z1, Rgb team, bool pennon) { Haft(b, z0, z1, .0155f, Wood); Wrap(b, -.06f, .07f, .0165f, Leather, 6); Point(b, z1, .19f, .029f, Iron * 1.12f); b.At(0, 0, z0).Blob(.02f, .02f, .024f, Iron * .7f, 0, 0, 7); foreach (int s in new[] { -1, 1 }) b.At(0, 0, 0).Limb(P(0, 0, z1 + .015f), P(0, s * .052f, z1 + .045f), .009f, .003f, Iron, 5); if (pennon) { for (int i = 0; i < 6; i++) { float a = i * 1.047f; b.At(0, 0, 0).Limb(P(MathF.Cos(a) * .014f, MathF.Sin(a) * .014f, z1 - .05f), P(MathF.Cos(a) * .034f, MathF.Sin(a) * .034f, z1 - .13f), .012f, .003f, team.As(Mat.Fur), 5); } } b.At(0, 0, 0); }

        /// <summary>
        /// Bogen in der linken Hand. Arm in Ruhe hängend: Wurfarme entlang Z, Schussrichtung -Y (Verlängerung des Unterarms).
        /// Sehnenmitte und Pfeil hängen am Knochen Extra; sein Gelenk liegt auf der Sehne.
        /// </summary>
        static void LongBow(Model m, int o, float r, Rgb wood)
        {
            var b = m.Parts[0].Mesh; const int n = 14; On(b, o + Bones.HandL); b.Group(GripL.X, GripL.Y, GripL.Z); V3 Q(int i) { float t = (i / (float)n * 2 - 1) * 1.25f; return P(0, (1 - MathF.Cos(t)) * r * .62f - (i == 0 || i == n ? .02f : 0), MathF.Sin(t) * r); }
            for (int i = 0; i < n; i++) { float k = 1 - MathF.Abs(i + .5f - n / 2f) / n; b.At(0, 0, 0).Limb(Q(i), Q(i + 1), .0052f + .0072f * k, .0052f + .0072f * k, wood, 7); } b.Limb(P(0, 0, -.030f), P(0, 0, .030f), .0142f, .0142f, Leather, 8); foreach (int i in new[] { 0, n }) b.At(Q(i).X, Q(i).Y, Q(i).Z).Blob(.0068f, .0068f, .0085f, Bone, 0, 0, 6);
            var hook = P(0, Q(0).Y, 0); m.Rig.Joint[o + Bones.Extra] = GripL + hook; b.Weigh = p => (o + Bones.HandL, o + Bones.Extra, MathF.Abs(p.Z - GripL.Z) < .02f ? 1 : 0);
            b.At(0, 0, 0).Beam(Q(0), hook + P(0, 0, -.003f), .0030f, .0030f, new Rgb(0xD8CFB8)); b.Beam(Q(n), hook + P(0, 0, .003f), .0030f, .0030f, new Rgb(0xD8CFB8)); b.Group();
        }
        /// <summary>Pfeil auf der Sehne; wird zum Verstecken am Gelenk auf null geschrumpft.</summary>
        static void Nocked(Model m, int o, float len) { var b = m.Parts[0].Mesh; On(b, o + Bones.Extra); var h = m.Rig.Joint[o + Bones.Extra]; b.Group(h.X, h.Y, h.Z); Arrow(b, P(.013f, 0, 0), P(.013f, -len, 0)); b.Group(); }
        // ------------------------------------------------------------ Pferd
        static V3 Flip(V3 p) => P(-p.X, p.Y, p.Z);


        // ------------------------------------------------------------ Einheiten
        static void Unit(Model m, Kind k, Rgb team, int v)
        {
            var b = m.Parts[0].Mesh; Folk.Astride = k == Kind.Scout || k == Kind.Rider || k == Kind.HorseArcher || k == Kind.Cataphract || k == Kind.Lancer;
            switch (k)
            {
                case Kind.Settler: Settler(m, team, v); break;
                case Kind.Spearman: Spearman(m, team, v); break;
                case Kind.Swordsman: Swordsman(m, team, v); break;
                case Kind.Archer: Archer(m, team, v); break;
                case Kind.Healer: Monk(m, team, v); break;
                case Kind.Thresher: Thresher(m, team, v); break;
                case Kind.Hammerer: Hammerer(m, team, v); break;
                case Kind.Harpooner: Harpooner(m, team, v); break;
                case Kind.Stalker: Stalker(m, team, v); break;
                case Kind.Crossbow: Crossbowman(m, team, v); break;

                case Kind.Sapper: Miner(m, team, v); break;
                case Kind.Axeman: AxeThrower(m, team, v); break;
                case Kind.Berserker: Berserk(m, team, v); break;
                case Kind.Janissary: Janissary(m, team, v); break;
                case Kind.Lord: Lord(m, team, v); break;
                case Kind.FishingBoat: case Kind.Ferry: case Kind.Cog: case Kind.FireShip: case Kind.ThunderCog: case Kind.Longship: case Kind.Dromon: case Kind.Drekkar: Ship(m, k, team, v); return;

                // ---------------------------------------------------- Berittene
                case Kind.Scout: Outrider(m, team, v); m.Height = 1.62f; return;
                case Kind.Rider: Knight(m, team, v); m.Height = 1.62f; return;
                case Kind.HorseArcher: SteppeArcher(m, team, v); m.Height = 1.6f; return;
                case Kind.Cataphract: Cataphract(m, team, v); m.Height = 1.7f; return;
                case Kind.Lancer: Lancer(m, team, v); m.Height = 1.7f; return;

                case Kind.Catapult: Catapult(m, b, team, v); return;
                case Kind.Ram: Ram(m, b, team, v); return;
                case Kind.SiegeTower: Belfry(m, b, team, v); return;
                case Kind.TradeCart: TradeCart(m, b, team, v); return;
                case Kind.BoltThrower: BoltThrower(m, b, team, v); return;
                case Kind.Cannon: Cannon(m, b, team, v); return;
            }
            m.Height = 1.0f;
        }
        /// <summary>Fahne am Schaft: weht entlang der Hochachse der Hand.</summary>
        static void FlagOn(MeshData a, float z, float len, float h, Rgb team)
        {
            var c = team.As(Mat.Flag); var w = Linen.As(Mat.Flag); const int n = 7; a.At(0, 0, 0);
            for (int i = 0; i < n; i++) { float t = i / (float)n, t2 = (i + 1) / (float)n; for (int k = 0; k < 3; k++) { float lo = k == 0 ? 0 : k == 1 ? .38f : .62f, hi = k == 0 ? .38f : k == 1 ? .62f : 1; a.Ribbon(P(0, .012f + t * len, z + (lo - .5f) * h * (1 - .45f * t)), P(0, .012f + t * len, z + (hi - .5f) * h * (1 - .45f * t)), P(0, .012f + t2 * len, z + (hi - .5f) * h * (1 - .45f * t2)), P(0, .012f + t2 * len, z + (lo - .5f) * h * (1 - .45f * t2)), t, t2, k == 1 ? w : c); } }
        }
    }
}
