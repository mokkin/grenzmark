using System;

namespace Grenzmark.Art
{
    /// <summary>Muskete, Wurfaxt und das Gebrüll der Berserker.</summary>
    public static partial class Tones
    {
        /// <summary>Zündpulver zischt, dann der Schuss: ein harter, trockener Knall, heller und kürzer als beim Geschütz, der von Waldrand und Mauern zurückkommt.</summary>
        static float[] Musket(Track t)
        {
            const float Lag = .034f; t.Hiss(0, .09f, .22f, u => Track.Smooth(u / .006f) * MathF.Exp(-u / .024f), At(1400), At(7800)); float body = t.Between(.9f, 1.12f);
            t.Hiss(Lag, .005f, 2.2f, Fall(.0012f, .0001f), At(500), At(11000)); t.Hiss(Lag, .7f, 2.7f, u => (1 - MathF.Exp(-u / .0004f)) * (MathF.Exp(-u / .019f) + .16f * MathF.Exp(-u / .13f)), At(95), u => 420 + 5600 * MathF.Exp(-u / .02f));
            t.Boom(Lag, 185 * body, 74 * body, .062f, 1, .028f); t.Boom(Lag, 390 * body, 170 * body, .022f, .55f, .012f); t.Drive(1.8f); t.Strike(Lag + .045f, .1f, .8f, .4f, t.Wood(t.Between(300, 380), 7, .06f)); t.Strike(Lag + .05f, .07f, .5f, .3f, t.Iron(t.Between(900, 1200), 8, .08f));
            t.Echo((t.Between(.13f, .19f), .2f, 1900), (t.Between(.3f, .4f), .13f, 1200), (t.Between(.55f, .7f), .08f, 800)); t.Space(1.35f, .36f, 2300); return t.Finish(-15.5f);
        }
        /// <summary>Die Axt dreht sich durch die Luft: Rauschen, das mit jeder Umdrehung an- und abschwillt, davor der Ausfallschritt.</summary>
        static float[] Hurl(Track t)
        {
            float turn = t.Between(8.5f, 11.5f), start = t.Between(0, .4f); t.Hiss(0, .16f, .5f, u => Track.Smooth(u / .05f) * MathF.Exp(-u / .045f), At(300), u => 1100 + 1500 * MathF.Exp(-u / .06f)); t.Hiss(.05f, .62f, 1.1f, u => { float w = .5f + .5f * MathF.Sin(6.2832f * (turn * u + start)); return Track.Smooth(u / .05f) * MathF.Exp(-u / .22f) * (.12f + .88f * w * w); }, u => 380 + 160 * MathF.Sin(6.2832f * turn * u), u => 1500 + 2300 * MathF.Exp(-u / .3f));
            t.Hiss(0, .1f, .35f, Fall(.03f, .005f), At(80), At(600)); t.Dull(6200); t.Space(.45f, .28f, 2900); return t.Finish(-23);
        }
        /// <summary>Kampfschrei aus voller Kehle: setzt tief an, steigt, bricht rau ab; bei jeder zweiten Fassung fallen andere ein.</summary>
        static float[] Roar(Track t, int v)
        {
            int men = v % 2 == 0 ? 1 : 3; for (int i = 0; i < men; i++)
            {
                float at = i * t.Between(.06f, .17f), len = t.Between(.85f, 1.25f), f0 = t.Between(112, 150), size = t.Between(.92f, 1.04f), rasp = t.Between(24, 33), loud = i == 0 ? 1 : .55f; float[] m = new float[4], uh = { 440, 900, 2250, 3200 }, ah = { 780, 1240, 2550, 3450 }; t.Pan = men == 1 ? 0 : (i - 1) * .5f;
                t.Voice(at, len, 1.1f * loud, u => f0 * (.86f + .62f * Track.Smooth(u / (len * .35f)) - .5f * Track.Smooth((u - len * .62f) / (len * .4f))) * (1 + .035f * MathF.Sin(6.2832f * rasp * u)), u => Track.Smooth(u / .07f) * Track.Smooth((len - u) / .3f) * (.72f + .28f * MathF.Sin(6.2832f * rasp * u + .7f)), u => { float q = Track.Smooth(u / .18f) * Track.Smooth((len + .15f - u) / .4f); for (int k = 0; k < 4; k++) m[k] = (uh[k] + (ah[k] - uh[k]) * q) * size; return m; }, .75f, .1f);
                t.Hiss(at + .03f, len, .16f * loud, u => Track.Smooth(u / .1f) * Track.Smooth((len - u) / .3f) * (.6f + .4f * MathF.Sin(6.2832f * rasp * u)), At(700), At(3600));
            }
            t.Pan = 0; t.Drive(1.5f); t.Dull(5200); t.Space(.9f, .34f, 2500); return t.Finish(-18.5f);
        }
    }
}
