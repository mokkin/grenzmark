using System;
using Grenzmark.Sim;
using static Grenzmark.Art.Kit;

namespace Grenzmark.Art
{
    /// <summary>Wassergraben und Fallgrube: in den Boden gegrabene Formen, die an ihren Rändern ins Gelände übergehen.</summary>
    public static partial class Models
    {
        /// <summary>Spielart des Wassergrabens für das Feld unter einer Zugbrücke.</summary>
        public const int MoatSpanned = 1 << 11 | 3 << 8 | 3;
        /// <summary>Spielart von Wassergraben und Zugbrücke für ihr Symbol: ein gerades Stück Graben, wie ein Block aus dem Boden geschnitten.</summary>
        public const int MoatSample = 1 << 10 | 3;
        /// <summary>Höhe des Wasserspiegels im Burggraben.</summary>
        const float MoatLevel = -.30f;
        static readonly Rgb Clay = new Rgb(.400f, .302f, .205f, Mat.Dirt), Silt = new Rgb(.165f, .132f, .090f, Mat.Dirt), Sward = new Rgb(.330f, .345f, .150f, Mat.Dirt), Fieldstone = new Rgb(.45f, .42f, .365f, Mat.Boulder);
        /// <summary>Kleinerer von zwei Abständen, wo sie sich nahe kommen, weich ineinander gerundet.</summary>
        static float Nearer(float a, float b) { const float K = .15f; float h = MathF.Max(K - MathF.Abs(a - b), 0) / K; return MathF.Min(a, b) - h * h * K * .25f; }

        /// <summary>
        /// Graben eines Feldes: geschwungenes Ufer, unten nass, darin trübes Wasser, am Rand Grassoden, Feldsteine und schräge Pfähle.
        /// joined nennt die Seiten, an denen er weitergeht, corners die Ecken, an denen Land hereinragt. Dort muss alles nahtlos passen, deshalb klingt jede Unregelmäßigkeit zu ihnen hin aus.
        /// An freien Seiten reicht die Erde ein Stück über das Feld hinaus und läuft im Gelände aus. spanned: Darüber liegt eine Brücke, dort bleibt der Rand flach und kahl, damit nichts durch die Bohlen ragt. block: wie ein Block aus dem Boden geschnitten, für das Symbol.
        /// </summary>
        static void Moat(MeshData b, int joined, int corners, int v, bool spanned = false, bool block = false)
        {
            float R(int i, int j) => MeshData.Hash(v * 57 + i * 13 + joined, j + 1300); bool rough = MeshData.Coarse; const float Lip = .13f, Rim = .062f, Bed = -.50f, Slope = .30f;
            // So weit springt das Ufer der Seite d an der Stelle t (0 bis 1) vor oder zurück
            float Sway(int d, float t) { if (t <= 0 || t >= 1) return 0; float s = 0; for (int k = 1; k <= 5; k++) s += (R(d, k) - .5f) * MathF.Sin(k * MathF.PI * t) / (.7f + .3f * k); return .085f * s; }
            // Abstand vom Rand des Grabens, zur Mitte hin wachsend, draußen im Gelände negativ
            float Deep(float x, float z)
            {
                float d = 9; for (int i = 0; i < 4; i++) if ((joined >> i & 1) == 0) d = Nearer(d, .5f - (i == 0 ? x : i == 1 ? -x : i == 2 ? z : -z) + Sway(i, (i < 2 ? z : x) + .5f));
                for (int c = 0; c < 4; c++) if ((corners >> c & 1) != 0) { float cx = DX[c % 2] * .5f - x, cz = DY[2 + c / 2] * .5f - z; d = Nearer(d, MathF.Sqrt(cx * cx + cz * cz)); }
                return d;
            }
            float Quiet(float x, float z) { float q = 1; for (int i = 0; i < 4; i++) if ((joined >> i & 1) != 0) q *= Math.Clamp((.5f - (i == 0 ? x : i == 1 ? -x : i == 2 ? z : -z)) * 7, 0, 1); return q; }
            float Lump(float x, float z) => MathF.Sin(x * 23 + z * 15 + v * 2) + MathF.Sin(z * 29 - x * 13 + v) + .7f * MathF.Sin(x * 41 + z * 37);
            float High(float x, float z)
            {
                float d = Deep(x, z), t = Math.Clamp((d - .035f) / Slope, 0, 1), o = 0, w = Math.Clamp((d + .09f) / .12f, 0, 1); t = t * t * (3 - 2 * t); w = w * w * (3 - 2 * w);
                for (int i = 0; i < 4; i++) if ((joined >> i & 1) == 0) o = MathF.Max(o, (i == 0 ? x : i == 1 ? -x : i == 2 ? z : -z) - .5f); float top = .012f + (spanned ? 0 : (Rim - .012f) * w) - o * .62f;     // An der Feldgrenze steht die Erde immer über dem Gelände, sonst klafft dort ein Spalt
                return top - (top - Bed) * t + .0085f * Lump(x, z) * Quiet(x, z) * MathF.Min(1, .5f + 3 * t * (1 - t));
            }
            Rgb Tone(float x, float z)
            {
                float y = High(x, z), n = .5f + .16f * Lump(x + 3, z); var c = Clay * (.80f + .34f * n); c = Rgb.Mix(c, Sward, Math.Clamp((y - .005f) / .035f, 0, 1) * (.35f + .5f * n));     // oben hängt die Grasnarbe über
                return Rgb.Mix(c, Silt, 1 - Math.Clamp((y - MoatLevel - .006f) / .060f, 0, 1));     // am Wasser nass und dunkel
            }
            float seam = block ? .5f : .512f, x0 = (joined & 2) != 0 ? -seam : -.5f - Lip, x1 = (joined & 1) != 0 ? seam : .5f + Lip, z0 = (joined & 8) != 0 ? -seam : -.5f - Lip, z1 = (joined & 4) != 0 ? seam : .5f + Lip;     // Nachbarn überlappen sich um Haaresbreite, denn jeder neigt sich für sich mit dem Land
            float X(float u) => x0 + (x1 - x0) * u; float Z(float w) => z0 + (z1 - z0) * w;
            b.At(0, 0, 0).Relief((int)MathF.Round((x1 - x0) * 14), (int)MathF.Round((z1 - z0) * 14), (u, w) => P(X(u), High(X(u), Z(w)), Z(w)), (u, w) => Tone(X(u), Z(w)));
            // Wasser: am Ufer trüb von Lehm, zur Mitte hin tief und dunkel
            var shoal = new Rgb(.150f, .122f, .072f, Mat.Water); var deep = new Rgb(.060f, .072f, .046f, Mat.Water); if (block) { shoal = new Rgb(.175f, .195f, .175f); deep = new Rgb(.105f, .165f, .185f); }     // Das Symbol hat keinen Himmel, der sich spiegeln könnte
            b.Relief(8, 8, (u, w) => P((2 * u - 1) * seam, MoatLevel, (2 * w - 1) * seam), (u, w) => { float k = Math.Clamp((Deep((2 * u - 1) * seam, (2 * w - 1) * seam) - .17f) / .20f, 0, 1); return Rgb.Mix(shoal, deep, k * (2 - k)); });
            if (block)
            {
                const float Foot = -.56f; var cut = new Rgb(.360f, .262f, .172f, Mat.Dirt); var wet = new Rgb(.095f, .135f, .145f);
                void Wall(V3 a, V3 c, V3 n, float low, Rgb k) { V3 a0 = P(a.X, low, a.Z), c0 = P(c.X, low, c.Z), inside = a - n; b.Triangle(a, c, c0, inside, k); b.Triangle(a, c0, a0, inside, k); }
                for (int d = 0; d < 4; d++) for (int i = 0; i < 20; i++)
                {
                    V3 Brink(float u) { float x = d == 0 ? x1 : d == 1 ? x0 : X(u), z = d == 2 ? z1 : d == 3 ? z0 : Z(u); return P(x, High(x, z), z); }
                    V3 a = Brink(i / 20f), c = Brink((i + 1) / 20f), n = Turn(d, 0, 0, 1); Wall(a, c, n, Foot, cut); if (a.Y < MoatLevel && c.Y < MoatLevel) Wall(P(a.X, MoatLevel, a.Z) + n * .003f, P(c.X, MoatLevel, c.Z) + n * .003f, n, MathF.Max(a.Y, c.Y), wet);
                }
            }
            var set = Shapes.All("felsen"); void Stone(V3 p, float w, int k, Rgb c) => b.At(p.X, p.Y - .13f * w, p.Z, 360 * R(k, 21), 14 * (R(k, 22) - .5f)).Shape(set["fels" + (k * 5 + v) % 7 + "g"], c * (.82f + .30f * R(k, 23)), w, .80f + .25f * R(k, 24));
            // Punkt am Ufer der Seite d: t entlang der Kante, o Abstand vom Rand nach innen
            V3 Bank(int d, float t, float o) { var p = Turn(d, t - .5f, 0, .5f + Sway(d, t) - o); return P(p.X, High(p.X, p.Z), p.Z); }
            for (int d = 0; d < 4; d++)
            {
                if ((joined >> d & 1) != 0) continue; int k = d * 40;
                for (int i = 0; i < (spanned ? 0 : rough ? 1 : 3); i++) Stone(Bank(d, .06f + .88f * R(k + i, 1), -.05f + .13f * R(k + i, 2)), .060f + .095f * R(k + i, 3) * R(k + i, 4), k + i, Fieldstone); if (rough) { if (!spanned) Pile(1, .5f); continue; }
                if (R(k, 5) > .25f) { var p = Bank(d, .10f + .80f * R(k, 6), .20f + .05f * R(k, 7)); Stone(P(p.X, MathF.Max(p.Y, MoatLevel), p.Z), .07f + .07f * R(k, 8), k + 9, Rgb.Mix(Fieldstone, new Rgb(.105f, .100f, .070f, Mat.Boulder), .75f)); }
                if (!spanned) for (int i = 0; i < 8; i++) Tuft(b, Bank(d, .03f + .94f * (i + R(k + i, 9)) / 8, -.07f + .13f * R(k + i, 10)), .070f + .060f * R(k + i, 11), 8, k + i + v * 7);
                if (!spanned) for (int i = 0; i < 3; i++) if (R(k + i, 12) > .16f) Pile(i, (i + .25f + .5f * R(k + i, 13)) / 3);
                if (!spanned && R(k, 14) > .62f) Sedges(b, Bank(d, .2f + .6f * R(k, 15), .215f), k + v);
                // Pfahl aus einem entasteten Stamm, schräg nach außen gesetzt, die Spitze frisch zugehauen
                void Pile(int i, float t)
                {
                    var foot = Bank(d, t, .17f); foot.Y -= .08f; var lean = Turn(d, .16f * (R(k + i, 16) - .5f), 0, .40f + .16f * R(k + i, 17)); var dir = P(lean.X, 1, lean.Z).Normalized(); float l = .37f + .13f * R(k + i, 18), r = .0165f + .005f * R(k + i, 19); var bark = new Rgb(.330f, .262f, .185f, Mat.Bark) * (.78f + .4f * R(k + i, 20)); var tip = foot + dir * l;
                    b.At(0, 0, 0).Tube(bark, rough ? 5 : 8, (foot, r * 1.10f, r * 1.10f), (foot + dir * (l * .5f) + Turn(d, .006f * (i - 1), 0, .004f), r, r), (tip, r * .92f, r * .92f)); b.Limb(tip - dir * .002f, tip + dir * .075f, r * .90f, .0012f, new Rgb(.52f, .39f, .235f, Mat.Planks), rough ? 5 : 8);
                }
            }
            b.At(0, 0, 0);
        }
        /// <summary>Seggen am Grabenrand: steife, schmale Blätter, dazwischen ein paar Rohrkolben.</summary>
        static void Sedges(MeshData b, V3 at, int seed)
        {
            float R(int i, int j) => MeshData.Hash(seed * 31 + i, j + 1360); at.Y = MoatLevel - .04f; b.At(0, 0, 0);
            for (int i = 0; i < 11; i++)
            {
                float a = 6.283f * R(i, 1), q = .055f * MathF.Sqrt(R(i, 2)), l = .22f + .15f * R(i, 3), out_ = .10f + .28f * R(i, 4); var o = at + P(MathF.Cos(a) * q, 0, MathF.Sin(a) * q); var dir = P(MathF.Cos(a) * out_, 1, MathF.Sin(a) * out_).Normalized(); var tip = o + dir * l;
                if (i % 5 == 4) { b.Limb(o, tip, .0040f, .0030f, new Rgb(.225f, .235f, .100f), 4); b.Limb(V3.Mix(o, tip, .80f), V3.Mix(o, tip, .97f), .0095f, .0090f, new Rgb(.115f, .066f, .036f, Mat.Fur), 6); continue; }
                b.Blade(o, o + dir * (l * .6f), tip + P(MathF.Cos(a) * l * .20f, -l * .08f, MathF.Sin(a) * l * .20f), V3.Cross(dir, P(MathF.Cos(a), 0, MathF.Sin(a))).Normalized(), .0065f, .0055f, (P(0, 1, 0) + dir * .4f).Normalized(), Rgb.Mix(new Rgb(.155f, .215f, .072f), new Rgb(.300f, .285f, .120f), R(i, 5) * R(i, 6)) * (.8f + .4f * R(i, 7)));
            }
        }
        /// <summary>Offene Fallgrube: steiles Loch mit angespitzten Pfählen am Grund, am Rand hängen die Reste der Abdeckung.</summary>
        static void Pit(MeshData b)
        {
            const float Lip = .11f, Half = .5f + Lip; float R(int i, int j) => MeshData.Hash(i, j + 1390); float Edge(float a) => .405f + .020f * MathF.Sin(a * 3 + 1) + .014f * MathF.Sin(a * 5) + .007f * MathF.Sin(a * 11 + 2);
            float High(float x, float z)
            {
                float t = Math.Clamp((Edge(MathF.Atan2(z, x)) - MathF.Sqrt(x * x + z * z) + .02f) / .13f, 0, 1), o = MathF.Max(MathF.Abs(x), MathF.Abs(z)) - .5f; t = t * t * (3 - 2 * t);
                return (.045f - MathF.Max(0, o) * 1.05f) * (1 - t) - PitDepth * .95f * t + .009f * (MathF.Sin(x * 27 + z * 13) + MathF.Sin(z * 31 - x * 17 + 2));
            }
            b.At(0, 0, 0).Relief(22, 22, (u, w) => P((u * 2 - 1) * Half, High((u * 2 - 1) * Half, (w * 2 - 1) * Half), (w * 2 - 1) * Half), (u, w) => { float y = High((u * 2 - 1) * Half, (w * 2 - 1) * Half); return y > .02f ? Rgb.Mix(Clay, Sward, .35f + .3f * MathF.Sin(u * 19 + w * 23)) : Clay * Math.Clamp(1.02f + y * 1.15f, .30f, 1); });
            var bark = new Rgb(.225f, .175f, .120f, Mat.Bark); var cut = new Rgb(.50f, .375f, .225f, Mat.Planks);
            for (int i = 0; i < 9; i++)
            {
                float x = -.20f + .20f * (i % 3) + .07f * (R(i, 1) - .5f), z = -.20f + .20f * (i / 3) + .07f * (R(i, 2) - .5f), h = -.24f + .07f * R(i, 3); V3 foot = P(x, -PitDepth, z), neck = P(x + .03f * (R(i, 4) - .5f), h, z + .03f * (R(i, 5) - .5f)); b.At(0, 0, 0).Limb(foot, neck, .030f, .025f, bark * (.8f + .3f * R(i, 6)), 7); b.Limb(neck, neck + P(.006f, .15f, 0), .0245f, .0015f, cut, 7);
            }
            for (int i = 0; i < 12; i++) { float a = i * .5236f + .3f * R(i, 7), l = .13f + .10f * R(i, 8); V3 o = P(MathF.Cos(a) * .47f, .055f, MathF.Sin(a) * .47f); b.Limb(o, P(MathF.Cos(a + .3f * (R(i, 9) - .5f)) * (.47f - l), .03f - .16f * R(i, 10), MathF.Sin(a + .3f * (R(i, 9) - .5f)) * (.47f - l)), .0115f, .0060f, bark * (.7f + .5f * R(i, 11)), 5); }
            for (int i = 0; i < 9; i++) { float a = i * .698f + .4f * R(i, 12); Tuft(b, P(MathF.Cos(a) * (.46f + .07f * R(i, 13)), .035f, MathF.Sin(a) * (.46f + .07f * R(i, 13))), .07f + .05f * R(i, 14), 7, i + 900); }
            b.At(0, 0, 0);
        }
    }
}
