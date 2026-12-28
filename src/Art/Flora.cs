using System;
using System.Collections.Generic;

namespace Grenzmark.Art
{
    /// <summary>
    /// Bäume, Sträucher und Kräuter: Stämme und Äste aus Röhren, das Laub aus Karten, auf denen ganze Zweige abgebildet sind (Lagen ab „eiche“, siehe Werkstatt/pflanzen.py).
    /// Das Licht folgt der Form der Krone, nicht der einzelnen Karte; nach innen und unten wird es dunkler.
    /// </summary>
    public static class Flora
    {
        /// <summary>Mittlere Farben der Lagen, linear.</summary>
        public static readonly Rgb Oak = new Rgb(.205f, .245f, .080f, Mat.Oak), Beech = new Rgb(.190f, .250f, .085f, Mat.Beech), Birch = new Rgb(.300f, .325f, .120f, Mat.BirchLeaf), Maple = new Rgb(.215f, .255f, .075f, Mat.Maple), Spruce = new Rgb(.155f, .205f, .105f, Mat.Spruce), Pine = new Rgb(.205f, .240f, .140f, Mat.PineLeaf), Crop = new Rgb(.210f, .232f, .077f, Mat.Crop), Currant = new Rgb(.170f, .225f, .070f, Mat.Shrub), Hazel = new Rgb(.170f, .225f, .080f, Mat.Shrub), Herb = new Rgb(.215f, .255f, .095f, Mat.Herb);
        static V3 P(float x, float y, float z) => new V3(x, y, z);
        const float Pad = .003f;
        public static (float u, float v, float w, float h) Quarter(int i) { i &= 3; return (i % 2 * .5f + Pad, i / 2 * .5f + Pad, .5f - 2 * Pad, .5f - 2 * Pad); }
        static (float, float, float, float) Half(int i) => ((i & 1) * .5f + Pad, Pad, .5f - 2 * Pad, 1 - 2 * Pad);
        /// <summary>Kachel der Kräuterlage: Spalte und Zeile in Vierteln, dazu Breite und Höhe.</summary>
        public static (float, float, float, float) Plot(float x, float y, float w = 1, float h = 1) => (x / 4 + Pad, y / 4 + Pad, w / 4 - 2 * Pad, h / 4 - 2 * Pad);

        /// <summary>Gebogener Ast von a nach b, dessen Dicke von r0 auf r1 abnimmt.</summary>
        static V3[] Bough(MeshData b, V3 a, V3 q, float r0, float r1, float lift, Rgb bark, int parts, int sides)
        {
            var w = new V3[parts + 1]; for (int i = 0; i <= parts; i++) { float t = i / (float)parts; w[i] = V3.Mix(a, q, t) + P(0, lift * MathF.Sin(t * MathF.PI), 0); }
            var r = new (V3, float, float)[parts + 1]; for (int i = 0; i <= parts; i++) { float k = r0 + (r1 - r0) * MathF.Pow(i / (float)parts, .8f); r[i] = (w[i], k, k); } b.Tube(bark, sides, r); return w;
        }
        static V3 Along(V3[] w, float t) { float x = Math.Clamp(t, 0, .9999f) * (w.Length - 1); int i = (int)x; return V3.Mix(w[i], w[i + 1], x - i); }

        /// <summary>Baut den Baum der Spielart v und gibt seine Höhe zurück.</summary>
        public static float Tree(MeshData b, int v)
        {
            float R(int i) => MeshData.Hash(v * 13 + 5, i);
            switch (v)
            {
                case 0: return Fir(b, 2.75f, .78f, v); case 1: return Fir(b, 2.25f, .72f, v); case 4: return Fir(b, 3.05f, .74f, v); case 3: return Scots(b, 2.65f, v);
                case 6: return Silver(b, 2.55f, v, Birch); case 7: return Silver(b, 2.25f, v, new Rgb(.390f, .310f, .080f, Mat.BirchLeaf));
                case 5: return Broad(b, 2.45f, .74f, .92f, .50f, v, Beech, .30f); case 8: return Broad(b, 2.3f, .78f, .74f, .46f, v, new Rgb(.265f, .245f, .070f, Mat.Maple), .36f); default: return Broad(b, 2.35f, .92f, .70f, .52f, v, Oak, .34f);
            }
        }
        /// <summary>Laubbaum: Stamm, Hauptäste, Nebenäste und Zweige; high und wide sind Höhe und Halbmesser, flat staucht die Krone, fork ist die Höhe der Gabel.</summary>
        static float Broad(MeshData b, float high, float wide, float flat, float card, int v, Rgb leaf, float fork)
        {
            float R(int i) => MeshData.Hash(v * 31 + 7, i); var bark = new Rgb(.215f, .175f, .125f, Mat.Bark); float crown = high * (1 + fork) * .5f, tall = high * (1 - fork) * .5f; var mid = P((R(1) - .5f) * .12f, crown, (R(2) - .5f) * .12f);
            Roots(b, .085f, bark, v); var foot = P(0, -.04f, 0); var split = P((R(3) - .5f) * .1f, high * fork, (R(4) - .5f) * .1f); b.Tube(bark, 9, (foot, .125f, .125f), (P(0, .08f, 0), .088f, .088f), (V3.Mix(foot, split, .6f), .074f, .072f), (split, .070f, .068f));
            // Licht wie auf einer Kugel; innen und unten dunkler
            V3 Light(V3 p) => ((p - mid) * (1 / wide) + P(0, .55f, 0)).Normalized(); float Shade(V3 p) { var d = p - mid; float q = MathF.Sqrt(d.X * d.X + d.Z * d.Z) / wide, h = d.Y / tall; float far = MathF.Min(1, MathF.Sqrt(q * q + h * h)); return Math.Clamp(.46f + .52f * far * far + .18f * h, .36f, 1.16f); }
            int limbs = 6; var ends = new List<(V3 p, V3 d)>();
            for (int i = 0; i < limbs; i++)
            {
                float a = i * 6.2832f / (limbs - 1) + R(10 + i) * .8f, up = i == limbs - 1 ? 1 : .10f + .52f * R(20 + i), q = i == limbs - 1 ? .12f : MathF.Sqrt(1 - up * up) * (.70f + .22f * R(30 + i)); var end = mid + P(MathF.Cos(a) * wide * q, tall * (up - .12f) * .85f, MathF.Sin(a) * wide * q); var w = Bough(b, split - P(0, .04f * i % .09f, 0), end, .052f, .014f, .07f, bark, 4, 6);
                for (int j = 0; j < 4; j++) { float t = .42f + .19f * j, e = a + (j % 2 == 0 ? 1 : -1) * (.6f + .7f * R(40 + i * 5 + j)); var o = Along(w, t); var d = P(MathF.Cos(e), .25f + .6f * R(60 + i * 5 + j), MathF.Sin(e)).Normalized(); var tip = o + d * (wide * (.26f + .20f * R(80 + i * 5 + j))); if (!MeshData.Coarse) b.Limb(o, tip, .018f, .006f, bark, 4); ends.Add((tip, d)); }
                ends.Add((end, (end - split).Normalized()));
            }
            // Zweige: an jedem Ende ein Fächer, dazu eine lockere Hülle über die ganze Krone
            int n = 0; void Twig(V3 at, V3 dir, float size) { var c = Light(at + dir * (size * .5f)); var side = V3.Cross(dir, c); if (side.Length() < .2f) side = V3.Cross(dir, P(1, .2f, .3f)); side = side.Normalized(); float tw = (R(300 + n) - .5f) * 1.5f; var up = V3.Cross(side, dir).Normalized(); side = side * MathF.Cos(tw) + up * MathF.Sin(tw); float h = .76f + .46f * R(500 + n); b.Spray(at - dir * (size * .18f), dir, side, size, size * 1.04f, Quarter(n++), Light, p => leaf * (Shade(p) * h), .20f + .25f * R(700 + n), .10f); }
            foreach (var (p, d) in ends) for (int k = 0; k < (MeshData.Coarse ? 1 : 2); k++) { float a = k * 2.4f + n; Twig(p, (d + P(MathF.Cos(a) * .7f, .22f - .35f * k, MathF.Sin(a) * .7f)).Normalized(), card * (MeshData.Coarse ? 1.3f : .82f + .3f * R(900 + n))); }
            int hull = MeshData.Coarse ? 20 : 64; for (int i = 0; i < hull; i++)
            {
                float y = 1 - 1.62f * (i + .5f) / hull, q = MathF.Sqrt(MathF.Max(0, 1 - y * y)), a = i * 2.39996f + v; var o = P(MathF.Cos(a) * q, y, MathF.Sin(a) * q); float lump = .70f + .22f * MathF.Sin(a * 2 + v) * q + .20f * (R(1100 + i) - .5f); var p = mid + P(o.X * wide * lump, o.Y * tall * lump, o.Z * wide * lump); var t = P(-o.Z, 0, o.X); if (t.Length() < .1f) t = P(1, 0, 0); float g = R(1200 + i) * 6.283f; var tan = (t.Normalized() * MathF.Cos(g) + V3.Cross(o, t).Normalized() * MathF.Sin(g)); Twig(p - tan * (card * .35f), (tan + o * (.35f + .5f * R(1300 + i)) + P(0, y > .3f ? .1f : -.25f, 0)).Normalized(), card * (MeshData.Coarse ? 1.45f : .85f + .3f * R(1400 + i)));
            }
            Fringe(b, v); return high;
        }
        /// <summary>Birke: heller, leicht geschwungener Stamm, aufstrebende Äste, hängende Zweige.</summary>
        static float Silver(MeshData b, float high, int v, Rgb leaf)
        {
            float R(int i) => MeshData.Hash(v * 37 + 3, i); var white = new Rgb(.60f, .575f, .53f, Mat.Birch); var dark = new Rgb(.20f, .165f, .135f, Mat.Bark); V3 S(float t) => P(.09f * MathF.Sin(t * 2.6f + v), high * .97f * t - .04f, .07f * MathF.Sin(t * 3.3f + v)); int parts = 9; var ring = new (V3, float, float)[parts + 1]; for (int i = 0; i <= parts; i++) { float t = i / (float)parts, r = .062f * MathF.Pow(1 - t, .85f) + .006f + (i == 0 ? .03f : 0); ring[i] = (S(t), r, r); } b.Tube(white, 8, ring); Roots(b, .055f, dark, v);
            V3 Light(V3 p) { var c = S(Math.Clamp(p.Y / high, .3f, .95f)); return ((p - c) * 2.0f + P(0, .5f, 0)).Normalized(); } float Shade(V3 p) { var c = S(Math.Clamp(p.Y / high, .1f, .97f)); float q = P(p.X - c.X, 0, p.Z - c.Z).Length() / .5f; return Math.Clamp(.50f + .42f * q + .22f * (p.Y / high - .5f), .40f, 1.15f); }
            int n = 0, boughs = MeshData.Coarse ? 13 : 24; for (int i = 0; i < boughs; i++)
            {
                float t = .30f + .66f * i / (boughs - 1f), a = i * 2.39996f + v, len = (.56f * MathF.Pow(1 - t, .55f) + .10f) * (.82f + .36f * R(i)); var o = S(t); var d = P(MathF.Cos(a), .85f + .5f * t, MathF.Sin(a)).Normalized(); var end = o + d * len; b.Limb(o, end, .017f * (1.2f - t), .004f, V3Mix(dark, white, .35f), 4);
                for (int k = 0; k < (MeshData.Coarse ? 2 : 4); k++) { float at = 1 - k * (MeshData.Coarse ? .5f : .25f), g = a + (k - 1.5f) * .8f + (R(i * 4 + k + 50) - .5f), size = (.36f + .12f * R(i * 4 + k + 90)) * (1.05f - .35f * t) * (MeshData.Coarse ? 1.35f : 1); var p = V3.Mix(o, end, at); var dir = P(MathF.Cos(g) * .75f, -.62f + .95f * t * t - .15f * k, MathF.Sin(g) * .75f).Normalized(); var side = P(-MathF.Sin(g), .25f * (R(n + 130) - .5f), MathF.Cos(g)).Normalized(); float h = .85f + .32f * R(n + 170); b.Spray(p, dir, side, size, size * .92f, Quarter(n++), Light, q => leaf * (Shade(q) * h), .42f, .12f); }
            }
            for (int k = 0; k < 3; k++) { float a = k * 2.09f; b.Spray(S(.93f), P(MathF.Cos(a) * .35f, 1, MathF.Sin(a) * .35f).Normalized(), P(-MathF.Sin(a), 0, MathF.Cos(a)), .30f, .28f, Quarter(n++), Light, q => leaf * 1.1f, .3f, .1f); }
            Fringe(b, v); return high;
        }
        /// <summary>Fichte: Quirle aus ganzen Ästen, unten hängend, oben aufstrebend.</summary>
        static float Fir(MeshData b, float high, float wide, int v)
        {
            float R(int i) => MeshData.Hash(v * 41 + 9, i); var bark = new Rgb(.150f, .112f, .082f, Mat.Pine); b.Tube(bark, 7, (P(0, -.04f, 0), .098f, .098f), (P(0, .1f, 0), .070f, .070f), (P(0, high * .5f, 0), .042f, .042f), (P(0, high * .97f, 0), .007f, .007f)); Roots(b, .06f, bark, v);
            int levels = MeshData.Coarse ? 9 : 17, n = 0; for (int i = 0; i < levels; i++)
            {
                float t = i / (levels - 1f), y = high * (.11f + .82f * MathF.Pow(t, .94f)), len = wide * (.94f * MathF.Pow(1 - t, .80f) + .13f); int count = MeshData.Coarse ? 5 : i < 4 ? 7 : i < 12 ? 6 : 5;
                for (int j = 0; j < count; j++)
                {
                    float a = (j + .5f * (i % 2) + .42f * R(i * 11 + j)) * 6.2832f / count, l = len * (.82f + .32f * R(i * 7 + j + 200)), rise = -.34f + 1.02f * t * t + .12f * (R(i * 5 + j + 400) - .5f); var o = P(MathF.Cos(a), 0, MathF.Sin(a)); var dir = (o + P(0, rise, 0)).Normalized(); var side = P(-o.Z, .16f * (R(i * 3 + j + 600) - .5f), o.X).Normalized(); float tone = (.80f + .34f * R(i * 9 + j + 800)) * (.74f + .34f * t);
                    b.Spray(P(0, y, 0) + o * .01f, dir, side, l, l * (MeshData.Coarse ? .74f : .60f), Half(n++), p => (P(p.X, 0, p.Z) * (.9f / MathF.Max(.2f, len)) + P(0, .85f, 0)).Normalized(), p => Spruce * (tone * (.50f + .62f * MathF.Min(1, P(p.X, 0, p.Z).Length() / l))), t < .65f ? .22f : .02f, t < .75f ? .20f : .08f, i < levels / 2 && !MeshData.Coarse ? 2 : 1);
                }
            }
            for (int k = 0; k < 3; k++) { float a = k * 1.047f + v; b.Spray(P(0, high * .90f, 0), P(0, 1, 0), P(MathF.Cos(a), 0, MathF.Sin(a)), high * .11f, .11f, Half(k), p => P(MathF.Sin(a) * .3f, .9f, -MathF.Cos(a) * .3f).Normalized(), p => Spruce * 1.2f); }
            Fringe(b, v); return high;
        }
        /// <summary>Kiefer: hoher, oben rötlicher Stamm, die Krone aus flachen Wolken von Nadelbüscheln.</summary>
        static float Scots(MeshData b, float high, int v)
        {
            float R(int i) => MeshData.Hash(v * 43 + 11, i); var low = new Rgb(.165f, .125f, .092f, Mat.Pine); var red = new Rgb(.36f, .205f, .115f, Mat.Pine); V3 S(float t) => P(.10f * MathF.Sin(t * 2.2f + v), high * .93f * t - .04f, .08f * MathF.Sin(t * 2.9f + 1)); b.Tube(low, 8, (S(0), .110f, .110f), (S(.06f), .078f, .078f), (S(.45f), .058f, .058f)); b.Tube(red, 8, (S(.45f), .058f, .058f), (S(.7f), .044f, .044f), (S(1), .014f, .014f)); Roots(b, .065f, low, v); for (int i = 0; i < 4; i++) { float a = i * 2.2f, t = .30f + .07f * i; var o = S(t); b.Limb(o, o + P(MathF.Cos(a) * .14f, .02f, MathF.Sin(a) * .14f), .012f, .004f, low, 4); }
            int n = 0, clouds = 11; for (int i = 0; i < clouds; i++)
            {
                float t = .52f + .46f * i / (clouds - 1f), a = i * 2.39996f + v, q = i == clouds - 1 ? .02f : (.60f - .36f * MathF.Pow((t - .52f) / .46f, 1.4f)) * (.72f + .4f * R(i)); var o = S(t); var c = o + P(MathF.Cos(a) * q, .10f + .16f * R(i + 20), MathF.Sin(a) * q); if (q > .1f) Bough(b, o, c - P(0, .05f, 0), .026f, .010f, -.03f, red, 3, 5); float r = .26f + .08f * R(i + 40);
                int cards = MeshData.Coarse ? 3 : 8; for (int k = 0; k < cards; k++) { float g = k * 6.2832f / cards + R(i * 9 + k + 60), lean = k % 2 == 0 ? .22f : .75f; var d = P(MathF.Cos(g), lean, MathF.Sin(g)).Normalized(); var side = P(-MathF.Sin(g), .3f * (R(n + 200) - .5f), MathF.Cos(g)).Normalized(); float size = r * (MeshData.Coarse ? 2.1f : 1.45f), h = .80f + .36f * R(n + 300); b.Spray(c - d * (size * .22f) - P(0, .04f, 0), d, side, size, size * .95f, Quarter(n++), p => ((p - c) * (1.2f / r) + P(0, .95f, 0)).Normalized(), p => Pine * (h * Math.Clamp(.62f + 1.5f * (p.Y - c.Y) + .35f * (p - c).Length() / r, .42f, 1.2f)), .12f, .10f); }
            }
            Fringe(b, v); return high;
        }
        /// <summary>Wurzelanlauf.</summary>
        static void Roots(MeshData b, float r, Rgb bark, int v) { int n = MeshData.Coarse ? 3 : 5; for (int i = 0; i < n; i++) { float a = i * 6.2832f / n + v; b.Limb(P(MathF.Cos(a) * r * .4f, r * 1.7f, MathF.Sin(a) * r * .4f), P(MathF.Cos(a) * r * 2.5f, -.05f, MathF.Sin(a) * r * 2.5f), r * .55f, r * .12f, bark, 5); } }
        /// <summary>Farn, Jungwuchs und Nesseln am Stammfuß.</summary>
        static void Fringe(MeshData b, int v) { float R(int i) => MeshData.Hash(v * 17 + 1, i); if (MeshData.Coarse) return; for (int i = 0; i < 2; i++) { float a = i * 2.6f + v * 1.3f, q = .26f + .12f * R(i); var at = P(MathF.Cos(a) * q, 0, MathF.Sin(a) * q); if ((i + v) % 3 == 2) Nettle(b, at, .26f + .08f * R(i + 5), i + v); else Fern(b, at, .30f + .10f * R(i + 9), i + v); } }
        static V3 Sky(V3 p) => new V3(0, 1, 0);
        static Rgb V3Mix(Rgb a, Rgb b, float t) => Rgb.Mix(a, b, t);

        /// <summary>Farn: Wedel im Kranz, die Spitzen hängen über.</summary>
        public static void Fern(MeshData b, V3 at, float len, int v)
        {
            float R(int i) => MeshData.Hash(v * 19 + 2, i); int n = 8; for (int i = 0; i < n; i++) { float a = i * 6.2832f / n + R(i) * .6f, l = len * (.78f + .4f * R(i + 10)); var o = P(MathF.Cos(a), 0, MathF.Sin(a)); b.Spray(at + P(0, -.01f, 0), (o + P(0, .95f + .4f * R(i + 20), 0)).Normalized(), P(-o.Z, 0, o.X), l, l * .46f, Plot(i % 4, 0, 1, 2), Sky, p => Herb * ((.62f + 1.5f * (p.Y - at.Y)) * (.85f + .3f * R(i + 30))), .62f, .12f, 3); }
        }
        public static void Nettle(MeshData b, V3 at, float high, int v)
        {
            float R(int i) => MeshData.Hash(v * 23 + 2, i); for (int i = 0; i < 6; i++) { float a = i * 2.4f + v, q = .02f + .055f * MathF.Sqrt(i); var o = P(MathF.Cos(a), 0, MathF.Sin(a)); float h = high * (.7f + .45f * R(i)); b.Spray(at + o * q, (P(0, 1, 0) + o * (.18f + .3f * R(i + 7))).Normalized(), P(MathF.Cos(a * 2.3f), 0, MathF.Sin(a * 2.3f)), h, h * .5f, Plot(i % 2, 2, 1, 2), Sky, p => Herb * ((.5f + 1.9f * (p.Y - at.Y)) * (.7f + .3f * R(i + 20))), .06f); }
        }
        /// <summary>Junge Fichte, kniehoch bis hüfthoch.</summary>
        public static void Sapling(MeshData b, int v)
        {
            float R(int i) => MeshData.Hash(v * 47 + 5, i); b.Limb(P(0, -.03f, 0), P(0, .5f, 0), .014f, .003f, new Rgb(.15f, .112f, .082f, Mat.Pine), 4); int n = 0;
            for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) { float a = (j + .5f * (i % 2) + .4f * R(i * 7 + j)) * 1.2566f, l = (.24f - .037f * i) * (.85f + .3f * R(i * 5 + j + 60)); var o = P(MathF.Cos(a), 0, MathF.Sin(a)); b.Spray(P(0, .07f + .092f * i, 0), (o + P(0, .05f + .16f * i, 0)).Normalized(), P(-o.Z, 0, o.X), l, l * .62f, Half(n++), p => (p * 2 + P(0, .5f, 0)).Normalized(), p => Spruce * (1.0f + .1f * i), .1f, .15f); }
            b.Spray(P(0, .44f, 0), P(0, 1, 0), P(1, 0, 0), .15f, .07f, Half(0), Sky, p => Spruce * 1.2f);
        }
        /// <summary>Haselbusch am Waldrand.</summary>
        public static void Coppice(MeshData b, int v)
        {
            float R(int i) => MeshData.Hash(v * 53 + 6, i); var wood = new Rgb(.19f, .15f, .11f, Mat.Bark); var mid = P(0, .30f, 0); int n = 0;
            for (int i = 0; i < 8; i++)
            {
                float a = i * 2.4f + v, q = .10f + .22f * R(i); var end = P(MathF.Cos(a) * q, .42f + .22f * R(i + 10), MathF.Sin(a) * q); b.Limb(P(MathF.Cos(a) * .03f, -.03f, MathF.Sin(a) * .03f), end, .012f, .004f, wood, 4);
                for (int k = 0; k < 3; k++) { float g = a + (k - 1) * 1.1f, s = .34f + .10f * R(i * 3 + k + 30), h = .8f + .35f * R(i * 3 + k + 60); var d = P(MathF.Cos(g), .55f - .45f * k, MathF.Sin(g)).Normalized(); b.Spray(end - d * (s * .3f) - P(0, .09f * k, 0), d, P(-MathF.Sin(g), .2f, MathF.Cos(g)).Normalized(), s, s, Quarter(2 + n++ % 2), p => ((p - mid) * 2.2f + P(0, .7f, 0)).Normalized(), p => Hazel * (h * Math.Clamp(.45f + 1.1f * p.Y, .4f, 1.2f)), .35f, .1f); }
            }
        }
        /// <summary>Beerenstrauch: ein Kranz überhängender Ruten voller Laub, darin rote Trauben.</summary>
        public static float Bush(MeshData b, int v)
        {
            float R(int i) => MeshData.Hash(v * 29 + 4, i); var wood = new Rgb(.17f, .13f, .10f, Mat.Bark); var mid = P(0, .24f, 0); V3 Light(V3 p) => ((p - mid) * 2.4f + P(0, .7f, 0)).Normalized(); int n = 0;
            for (int i = 0; i < 9; i++) { float a = i * 2.4f + v, q = i == 0 ? .04f : .20f + .14f * R(i); var end = P(MathF.Cos(a) * q, .34f + .14f * R(i + 9) - .4f * q * q, MathF.Sin(a) * q); b.Limb(P(MathF.Cos(a) * .04f, -.03f, MathF.Sin(a) * .04f), end, .012f, .005f, wood, 4); }
            // Das Laub deckt wie Schindeln vom Scheitel nach außen, einzelne Triebe stehen heraus
            int many = MeshData.Coarse ? 15 : 30, all = MeshData.Coarse ? 20 : 42; for (int i = 0; i < all; i++)
            {
                bool shoot = i >= many; float y = shoot ? .85f - .9f * (i - many + .5f) / (all - many) : 1 - 1.22f * (i + .35f) / many, q = MathF.Sqrt(MathF.Max(0, 1 - y * y)), a = i * 2.39996f + v, l = .80f + .32f * R(i + 30), s = (.26f + .08f * R(i + 120)) * (MeshData.Coarse ? 1.45f : 1), h = .80f + .40f * R(i + 90);
                var o = P(MathF.Cos(a) * q, y, MathF.Sin(a) * q); var down = P(MathF.Cos(a) * y, -q, MathF.Sin(a) * y); var d = (shoot ? o + P(-o.Z, .25f, o.X) * (R(i + 60) - .3f) : down + o * (.25f + .45f * R(i + 60))).Normalized(); var side = V3.Cross(d, shoot ? P(0, 1, 0) : o); side = side.Length() < .2f ? P(1, 0, 0) : side.Normalized();
                var p = mid + P(o.X * .31f * l, o.Y * .23f * l, o.Z * .31f * l); b.Spray(p - d * (s * (shoot ? .35f : .5f)), d, side, s, s, Quarter(n++ % 2), Light, w => Currant * (h * Math.Clamp(.45f + 1.7f * w.Y, .4f, 1.2f)), shoot ? .30f : .12f, .1f);
            }
            // Johannisbeeren: Trauben hängen unter dem Laub hervor, jede aus zwei gekreuzten Karten
            int bunches = MeshData.Coarse ? 26 : 58; for (int i = 0; i < bunches; i++)
            {
                float a = i * 2.39996f + .7f, y = .72f - 1.16f * (i + .5f) / bunches, q = MathF.Sqrt(MathF.Max(0, 1 - y * y)), l = .97f + .13f * R(i + 200), s = (.100f + .035f * R(i + 240)) * (MeshData.Coarse ? 1.3f : 1); int k = (int)(R(i + 260) * 5.99f);
                V3 o = P(MathF.Cos(a), 0, MathF.Sin(a)), across = P(-o.Z, 0, o.X), p = mid + P(o.X * q * .340f * l, y * .25f * l, o.Z * q * .340f * l); var tone = new Rgb(.225f, .235f, .078f, Mat.Crop) * (.82f + .40f * R(i + 280)); var tile = k < 4 ? Plot(3.5f + k % 2 * .25f, 2 + k / 2 * .5f, .25f, .5f) : Plot(3 + k % 2 * .25f, 2.5f, .25f, .5f);
                for (int e = 0; e < 2; e++) { var w = e == 0 ? across : (o + across * .4f).Normalized(); b.Spray(p + o * .012f - P(0, s, 0), P(0, 1, 0), w, s, s * .5f, tile, _ => (o * .9f + P(0, .55f, 0)).Normalized(), _ => tone); }
            }
            b.At(0, 0, 0); return .6f;
        }
    }
}
