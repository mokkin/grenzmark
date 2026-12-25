using System;

namespace Grenzmark.Art
{
    /// <summary>Glocken, Mönchsgesang, Münzen und der Handelskarren.</summary>
    public static partial class Tones
    {
        /// <summary>
        /// Gegossene Glocke: Unterton eine Oktave tiefer, Prime, kleine Terz, Quinte und Oktave, darüber die hellen Teiltöne. Jeder Ton ist leicht gespalten,
        /// weil keine Glocke ganz rund ist; daher schwebt der Nachklang. Tiefe Teile klingen am längsten.
        /// </summary>
        static Mode[] Bell(Track t, float strike, float t60, float bright)
        {
            float[] ratio = { .5f, 1, 1.196f, 1.503f, 2, 2.51f, 2.67f, 3.01f, 4.17f, 5.43f, 6.8f }, loud = { .62f, .5f, .74f, .22f, 1, .28f, .26f, .46f, .3f, .2f, .12f }, last = { 1, .62f, .5f, .32f, .3f, .18f, .16f, .14f, .09f, .06f, .045f }; var m = new Mode[ratio.Length * 2];
            for (int i = 0; i < ratio.Length; i++) { float f = strike * ratio[i] * t.Between(.997f, 1.003f), a = loud[i] * (i > 4 ? bright : 1); m[i * 2] = new Mode(f, t60 * last[i], a * .6f); m[i * 2 + 1] = new Mode(f * t.Between(1.0012f, 1.0035f), t60 * last[i] * .9f, a * .45f); }
            return m;
        }
        /// <summary>Kirchengeläut: Drei Glocken schwingen, jede in ihrem eigenen Takt; die kleinste beginnt.</summary>
        static float[] Peal(Track t, int v)
        {
            float[] note = v == 0 ? new[] { 329.6f, 261.6f, 196f } : new[] { 293.7f, 246.9f, 174.6f }, swing = { .93f, 1.13f, 1.52f }; for (int b = 0; b < 3; b++)
            {
                t.Pan = (b - 1) * .4f; var bell = Bell(t, note[b], 5.2f + 1.3f * b, .8f); bool back = false;
                for (float at = .02f + b * .62f; at < 6.2f; at += swing[b] * t.Between(.985f, 1.015f)) { float g = (.62f + .16f * b) * (back ? .8f : 1) * MathF.Min(1, .55f + at * .3f) * MathF.Min(1, (7.2f - at) / 2.4f); t.Strike(at, g, 1.5f + .5f * b, .15f, bell); t.Strike(at, g * .1f, .5f, .4f, t.Iron(900, 8, .05f)); back = !back; }
            }
            t.Pan = 0; t.Dull(5200); t.Space(2.6f, .5f, 2600); return t.Finish(-19);
        }
        /// <summary>Altarschelle: eine Handvoll kleiner Glocken, kurz geschüttelt.</summary>
        static float[] Handbell(Track t, int v)
        {
            float f = new[] { 1174.7f, 1318.5f, 1046.5f }[v]; var small = Bell(t, f, 1.5f, .5f); var high = Bell(t, f * 1.26f, 1.2f, .45f); float at = 0; int n = 5 + v; for (int i = 0; i < n; i++) { t.Pan = i % 2 == 0 ? -.2f : .2f; t.Strike(at, (.5f + .5f * MathF.Sin(MathF.PI * (i + 1) / (n + 1f))) * t.Between(.7f, 1), .5f, .2f, i % 2 == 0 ? small : high); at += t.Between(.1f, .15f); }
            t.Pan = 0; t.Dull(7000); t.Space(1.7f, .5f, 3600); return t.Finish(-25);
        }
        /// <summary>
        /// Einstimmiger Gesang von fünf Mönchen in einem steinernen Chor: eine kurze Wendung im ersten Kirchenton, ohne festen Takt, jeder ein wenig anders gestimmt.
        /// </summary>
        static float[] Chant(Track t, int v)
        {
            const float C3 = 130.81f, F3 = 174.61f; var line = v switch
            {
                0 => new (float f, float len, int mouth)[] { (D3, .75f, 0), (E3, .5f, 0), (F3, .85f, 1), (E3, .45f, 1), (D3, .5f, 2), (C3, .5f, 2), (D3, 1.7f, 3) },
                1 => new (float f, float len, int mouth)[] { (A2, .55f, 0), (D3, .7f, 1), (D3, .4f, 1), (E3, .45f, 2), (F3, .9f, 0), (E3, .45f, 0), (D3, 1.9f, 3) },
                _ => new (float f, float len, int mouth)[] { (F3, .8f, 2), (G3, .5f, 2), (F3, .45f, 1), (E3, .5f, 1), (D3, .45f, 0), (E3, .6f, 0), (D3, 1.8f, 2) },
            };
            // a, e, o, u: Lage der vier Resonanzen im Mundraum eines Mannes
            float[][] vowel = { new[] { 640f, 1080, 2450, 3200 }, new[] { 440f, 1720, 2500, 3300 }, new[] { 420f, 820, 2400, 3200 }, new[] { 330f, 700, 2300, 3100 } }; float total = 0; foreach (var n in line) total += n.len;
            for (int who = 0; who < 5; who++)
            {
                t.Pan = (who - 2) * .32f; float off = MathF.Pow(2, t.N() * 7 / 1200), size = t.Between(.93f, 1.07f), late = who * .013f + t.U() * .03f, beat = t.Between(4.6f, 5.6f), phase = t.U() * 6, deep = who == 4 ? .5f : 1; var m = new float[4];
                (int i, float u) Spot(float x) { int i = 0; while (i < line.Length - 1 && x > line[i].len) { x -= line[i].len; i++; } return (i, x); }
                t.Voice(late, total + .25f, (who == 4 ? .34f : .42f) * t.Between(.85f, 1), x =>
                {
                    var (i, u) = Spot(x); float f = line[i].f; if (i > 0 && u < .09f) { float q = Track.Smooth(u / .09f); f = line[i - 1].f + (f - line[i - 1].f) * q; } return f * off * deep * (1 + .0045f * MathF.Sin(6.2832f * beat * x + phase) * Track.Smooth((u - .3f) / .4f));
                }, x => { var (i, u) = Spot(x); float swell = .82f + .18f * MathF.Sin(MathF.PI * Math.Clamp(u / line[i].len, 0, 1)); return Track.Smooth(x / .14f) * Track.Smooth((total + .25f - x) / .5f) * swell; }, x =>
                {
                    var (i, u) = Spot(x); var to = vowel[line[i].mouth]; var from = vowel[line[Math.Max(0, i - 1)].mouth]; float q = Track.Smooth(u / .16f); for (int k = 0; k < 4; k++) m[k] = (from[k] + (to[k] - from[k]) * q) * size; return m;
                }, .12f, .006f);
            }
            t.Pan = 0; t.Dull(2900); t.Space(3.4f, 1.05f, 2300); return t.Finish(-25);
        }
        /// <summary>Eine Handvoll Silber fällt in den Beutel.</summary>
        static float[] Coins(Track t)
        {
            int n = 6 + (int)(t.U() * 4); float at = .01f; for (int i = 0; i < n; i++)
            {
                // Dünne Scheiben klingen hell und kurz, weil sie gleich wieder aufeinander liegen
                t.Pan = t.N() * .3f; float f = t.Between(2600, 4300), d = t.Between(.05f, .16f); t.Strike(at, t.Between(.45f, 1) * (1 - .05f * i), .18f, .2f, new[] { new Mode(f, d, 1), new Mode(f * 1.006f, d * .8f, .7f), new Mode(f * 1.73f, d * .7f, .6f), new Mode(f * 2.33f, d * .5f, .45f), new Mode(f * 2.95f, d * .35f, .25f) });
                t.Strike(at + .001f, .16f, .9f, .6f, t.Stone(700, 2400, 6, .02f)); at += t.Between(.025f, .085f);
            }
            t.Pan = 0; t.Hiss(0, .4f, .12f, u => Track.Smooth(u / .03f) * MathF.Exp(-u / .12f), At(300), At(1500)); t.Dull(8500); t.Space(.45f, .28f, 3600); return t.Finish(-24);
        }
        /// <summary>Zugpferd im Schritt vor dem beladenen Karren: vier Hufe, Räder auf Kies, eine trockene Achse, Geschirr.</summary>
        static float[] Cart(Track t, int v)
        {
            float gap = t.Between(.27f, .31f); for (int i = 0; i < 9; i++) { t.Pan = i % 2 == 0 ? -.12f : .12f; float at = .02f + i * gap * t.Between(.97f, 1.03f), g = i % 2 == 0 ? .8f : .62f; t.Strike(at, g, 1.6f, .5f, t.Wood(t.Between(240, 330), 8, .05f)); t.Boom(at, 130, 82, .025f, .3f * g); t.Hiss(at + .004f, .09f, .35f * g, Fall(.022f, .002f), At(600), At(3200)); }
            t.Pan = 0; t.Hiss(0, 2.7f, .16f, u => Track.Smooth(u / .3f) * Track.Smooth((2.7f - u) / .5f) * (.75f + .25f * MathF.Sin(u * 11)), At(90), At(620)); t.Grains(0, 2.5f, 34, 1, (a, g) => t.Strike(a, g * .12f, 1.2f, .7f, t.Stone(t.Between(260, 700), 2600, 6, .03f)));
            var axle = t.Wood(t.Between(420, 620), 12, .05f); for (int i = 0; i < 2 + v % 2; i++) t.Groan(.3f + i * t.Between(.75f, .95f), t.Between(.22f, .36f), .11f, t.Between(48, 62), t.Between(80, 110), axle, .7f);
            t.Grains(.1f, 2.4f, 9, 1, (a, g) => t.Strike(a, g * .05f, .3f, .2f, t.Iron(t.Between(1900, 2800), 6, .07f))); t.Dull(4600); t.Space(.6f, .3f, 2600); return t.Finish(-23);
        }
    }
}
