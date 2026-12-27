using System;

namespace Grenzmark.Art
{
    /// <summary>Sturmglocke, das Zeichen eines Verbündeten und die Stimme des Heilkundigen, der jemanden bekehren will.</summary>
    public static partial class Tones
    {
        /// <summary>Sturmläuten: eine einzige Glocke, hart und hastig geschlagen, Schlag und Gegenschlag nicht ganz gleich lang.</summary>
        static float[] Tocsin(Track t, int v)
        {
            var bell = Bell(t, v == 0 ? 370f : 415.3f, 3.4f, 1.15f); float at = .01f; for (int i = 0; at < 4.9f; i++)
            {
                float g = (i % 2 == 0 ? 1 : .76f) * MathF.Min(1, .72f + at) * MathF.Min(1, (5.8f - at) / 1.5f) * t.Between(.86f, 1); t.Pan = i % 2 == 0 ? -.08f : .08f; t.Strike(at, g, .95f, .25f, bell); t.Strike(at, g * .15f, .4f, .4f, t.Iron(1050, 8, .06f)); t.Boom(at, 210, 150, .03f, .12f * g); at += (i % 2 == 0 ? .29f : .36f) * t.Between(.96f, 1.05f);
            }
            t.Pan = 0; t.Dull(6000); t.Space(1.9f, .42f, 3000); return t.Finish(-18);
        }
        /// <summary>Ein Verbündeter gibt ein Zeichen: zwei kurze Trommelschläge, dann hell zwei kleine Glocken, die zweite eine Quinte höher.</summary>
        static float[] Signal(Track t)
        {
            foreach (var (at, g) in new[] { (.005f, .75f), (.135f, 1f) }) { t.Boom(at, 200, 122, .07f, .62f * g, .03f); t.Hiss(at, .12f, .45f * g, Fall(.028f, .0006f), At(260), At(3600)); }
            var low = Bell(t, 784, 1.3f, .45f); var high = Bell(t, 1174.7f, 1.6f, .45f); t.Pan = -.15f; t.Strike(.275f, .7f, .5f, .2f, low); t.Pan = .15f; t.Strike(.41f, .95f, .5f, .2f, high); t.Pan = 0; t.Dull(6500); t.Space(1.4f, .4f, 3400); return t.Finish(-21);
        }
        /// <summary>Entwarnung: dieselbe Glocke, drei ruhige Schläge.</summary>
        static float[] Knell(Track t)
        {
            var bell = Bell(t, 370f, 4.4f, .7f); for (int i = 0; i < 3; i++) t.Strike(.01f + 1.05f * i, new[] { .9f, .8f, 1f }[i], 1.7f, .15f, bell); t.Dull(4600); t.Space(2.4f, .5f, 2600); return t.Finish(-22);
        }
        /// <summary>Ein einzelner Mann hebt an zu predigen: drei, vier Silben auf fast einem Ton, am Ende fällt die Stimme.</summary>
        static float[] Sermon(Track t, int v)
        {
            float[][] vowel = { new[] { 640f, 1080, 2450, 3200 }, new[] { 440f, 1720, 2500, 3300 }, new[] { 420f, 820, 2400, 3200 }, new[] { 330f, 700, 2300, 3100 } };
            var line = v switch { 0 => new (float f, float len, int mouth)[] { (D3, .34f, 2), (E3, .3f, 1), (D3, .72f, 3) }, 1 => new (float f, float len, int mouth)[] { (D3, .26f, 0), (D3, .24f, 1), (G3 * .891f, .36f, 0), (D3, .66f, 2) }, _ => new (float f, float len, int mouth)[] { (E3, .3f, 1), (D3, .28f, 0), (A2 * 1.189f, .74f, 2) } };
            float total = 0; foreach (var n in line) total += n.len; float beat = t.Between(4.8f, 5.6f), size = t.Between(.96f, 1.04f); var m = new float[4]; (int i, float u) Spot(float x) { int i = 0; while (i < line.Length - 1 && x > line[i].len) { x -= line[i].len; i++; } return (i, x); }
            t.Voice(0, total + .12f, .7f, x => { var (i, u) = Spot(x); float f = line[i].f; if (i > 0 && u < .07f) f = line[i - 1].f + (f - line[i - 1].f) * Track.Smooth(u / .07f); return f * (1 + .006f * MathF.Sin(6.2832f * beat * x) * Track.Smooth((u - .2f) / .3f) - .03f * Track.Smooth((x - total + .25f) / .35f)); },
                x => { var (i, u) = Spot(x); float gap = i > 0 ? .35f + .65f * Track.Smooth(u / .06f) : 1; return Track.Smooth(x / .05f) * Track.Smooth((total + .12f - x) / .3f) * gap * (.84f + .16f * MathF.Sin(MathF.PI * Math.Clamp(u / line[i].len, 0, 1))); },
                x => { var (i, u) = Spot(x); var to = vowel[line[i].mouth]; var from = vowel[line[Math.Max(0, i - 1)].mouth]; float q = Track.Smooth(u / .08f); for (int k = 0; k < 4; k++) m[k] = (from[k] + (to[k] - from[k]) * q) * size; return m; }, .16f, .009f);
            t.Dull(3400); t.Space(1.5f, .5f, 2500); return t.Finish(-24);
        }
    }
}
