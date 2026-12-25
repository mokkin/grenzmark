using System;

namespace Grenzmark.Art
{
    /// <summary>Zeichen für den Sammelpunkt.</summary>
    static partial class Models
    {
        /// <summary>
        /// Lanze in den Farben des Spielers mit zweizipfligem Wimpel, unten mit Steinen verkeilt. afloat: Auf dem Wasser steckt sie in einem verankerten Fass.
        /// </summary>
        public static MeshData RallyMark(Rgb team, bool afloat)
        {
            var b = new MeshData(); var paint = team.As(Mat.Planks); var pale = new Rgb(0xEFE6D2, Mat.Planks); var linen = new Rgb(0xF4ECDA, Mat.Flag); float foot = afloat ? .1f : -.08f, top = afloat ? 1.34f : 1.56f, r = .03f;
            // Bemalter Schaft: Das Farbband läuft in Windungen hinauf
            b.At(0, 0, 0).Shell(12, 30, (a, t) => { float w = a * MathF.PI * 2, q = r * (1 - .35f * t); return new V3(MathF.Cos(w) * q, foot + (top - foot) * t, MathF.Sin(w) * q); }, (a, t) => { float s = a + t * 5.5f; return s - MathF.Floor(s) < .5f ? paint : pale; });
            // Eisernes Blatt, darunter Hülse und vergoldeter Knauf
            b.At(0, top - .02f, 0).Lathe(10, Kit.Brass, 1, 1, (0, 0), (.03f, 0), (.046f, .03f), (.03f, .062f), (.022f, .085f), (0, .085f)); b.At(0, top + .05f, 0, 35).Lathe(6, Kit.Iron * 1.15f, 1, .38f, (.018f, 0), (.026f, .03f), (.062f, .1f), (.045f, .19f), (0, .31f));
            // Wimpel: zwei Hälften, die sich zum Ende hin in zwei Zipfel teilen; innen ein heller Streifen, außen ein goldener Saum
            b.At(0, 0, 0); const int n = 12; float len = .82f, half = .2f, at = top - .1f - half; var gold = new Rgb(0xD8B050, Mat.Flag); var dye = team.As(Mat.Flag);
            float Inner(float u) => u < .55f ? 0 : (u - .55f) / .45f * .74f; float Out(float u) => half * (1 - .3f * u);
            for (int i = 0; i < n; i++) foreach (int s in new[] { -1, 1 })
                {
                    float u0 = i / (float)n, u1 = (i + 1) / (float)n; foreach (var (lo, hi, c) in new[] { (0f, .3f, linen), (.3f, .88f, dye), (.88f, 1f, gold) })
                    {
                        V3 Q(float u, float k) => new V3(u * len, at + s * Out(u) * (Inner(u) + (1 - Inner(u)) * k), 0); float V(float u, float k) => .5f + .5f * s * (Inner(u) + (1 - Inner(u)) * k);
                        b.Cloth(Q(u0, lo), Q(u0, hi), Q(u1, hi), Q(u1, lo), (u0, V(u0, lo)), (u0, V(u0, hi)), (u1, V(u1, hi)), (u1, V(u1, lo)), len, c);
                    }
                }
            // Zwei Bänder unter der Spitze
            foreach (int s in new[] { 0, 1 }) for (int i = 0; i < 6; i++) { float u0 = i / 6f, u1 = (i + 1) / 6f, l = .34f + .08f * s, y = top - .03f - .02f * s; V3 Q(float u, float k) => new V3(u * l, y - .16f * u * u + (k - .5f) * .035f, 0); b.Cloth(Q(u0, 0), Q(u0, 1), Q(u1, 1), Q(u1, 0), (u0, .1f + .6f * s), (u0, .3f + .6f * s), (u1, .3f + .6f * s), (u1, .1f + .6f * s), l, s == 0 ? linen : dye); }
            for (int i = 0; i < 3; i++) b.At(0, at + half * (.92f - .92f * i), 0).Lathe(8, Kit.Leather, 1, 1, (.0f, -.022f), (r * 1.15f, -.022f), (r * 1.2f, .022f), (0, .022f));
            if (afloat)
            {
                b.At(0, -.2f, 0).Lathe(16, Kit.Wood * .9f, 1, 1, (0, 0), (.13f, 0), (.175f, .1f), (.19f, .2f), (.175f, .3f), (.14f, .38f), (0, .385f)); foreach (float y in new[] { .055f, .15f, .25f, .335f }) { float q = y < .1f || y > .3f ? .158f : .188f; b.At(0, -.2f + y, 0).Lathe(16, Kit.Iron * .6f, 1, 1, (q - .02f, -.014f), (q, -.014f), (q, .014f), (q - .02f, .014f)); }
                for (int i = 0; i < 9; i++) { float a = i * .698f, c = a + .698f; V3 K(float w) => new V3(MathF.Cos(w) * .2f, -.02f + .02f * MathF.Sin(w * 3), MathF.Sin(w) * .2f); b.At(0, 0, 0).Limb(K(a), K(c), .014f, .014f, Kit.Rope, 5); }
            }
            else for (int i = 0; i < 7; i++) { float a = i * .898f, d = .085f + .03f * MeshData.Hash(i, 91); b.At(MathF.Cos(a) * d, -.03f, MathF.Sin(a) * d, i * 47).Block(.1f + .05f * MeshData.Hash(i, 92), .09f + .05f * MeshData.Hash(i, 93), .1f, Kit.Rock * (.9f + .2f * MeshData.Hash(i, 94)), i + 71, .22f); }
            return b;
        }
    }
}
