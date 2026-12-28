using Godot;

namespace Grenzmark.Game
{
    /// <summary>Tageslauf: Sonnenstand, Farben und Nachtanteil. Rein optisch, ohne Einfluss auf Sicht oder Regeln.</summary>
    static class Sky
    {
        /// <summary>Länge eines Tages in Simulationsschritten (14 Minuten).</summary>
        public const int Day = 20 * 60 * 14;
        public const float Noon = .22f, Evening = .615f;
        /// <summary>Belichtung am Tag; nachts ist sie geringer.</summary>
        public const float Bright = 1.55f;
        /// <summary>Für Probeläufe: feste Tageszeit.</summary>
        public static float? Fixed;
        public static float Night { get; private set; }
        struct Key { public float T, Sun, Amb, Height, Side, Night, Sat; public Color SunC, AmbC; }
        static Key K(float t, uint sun, float se, uint amb, float ae, float h, float side, float night, float sat) => new Key { T = t, SunC = C(sun), Sun = se, AmbC = C(amb), Amb = ae, Height = h, Side = side, Night = night, Sat = sat };
        static Color C(uint c) => new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);
        static readonly Key[] keys =
        {
            K(0, 0xFFDDB4, .98f, 0xAAB4C8, .40f, 29, 108, 0, .90f), K(.12f, 0xFFF1DC, 1.08f, 0xA9B8CE, .42f, 43, 86, 0, .90f), K(.40f, 0xFFF1DC, 1.08f, 0xA9B8CE, .42f, 47, 62, 0, .90f),
            K(.58f, 0xFFD8A6, 1.18f, 0xAEB2C8, .40f, 30, 36, 0, .93f), K(.65f, 0xFFA266, 1.02f, 0xA098BC, .35f, 17, 26, .35f, .96f), K(.69f, 0xF0704A, .0f, 0x7480B0, .36f, 13, 22, .8f, .88f),
            K(.6901f, 0x9AB4EC, .0f, 0x7480B0, .36f, 48, 120, .8f, .88f), K(.74f, 0x9AB4EC, .34f, 0x667AB4, .35f, 48, 114, 1, .82f), K(.90f, 0x9AB4EC, .34f, 0x667AB4, .35f, 50, 92, 1, .82f), K(.94f, 0x9AB4EC, 0, 0x848AB8, .36f, 50, 88, .7f, .88f),
            K(.9401f, 0xFFB47C, 0, 0x848AB8, .36f, 16, 116, .7f, .88f), K(1, 0xFFDDB4, .98f, 0xAAB4C8, .40f, 29, 108, 0, .90f),
        };
        public static void Apply(DirectionalLight3D sun, Godot.Environment env, float t)
        {
            if (Fixed is float f) t = f; t -= Mathf.Floor(t); int i = 0; while (i < keys.Length - 2 && keys[i + 1].T <= t) i++;
            Key a = keys[i], b = keys[i + 1]; float k = Mathf.Clamp((t - a.T) / (b.T - a.T), 0, 1); float L(float x, float y) => Mathf.Lerp(x, y, k);
            sun.LightColor = a.SunC.Lerp(b.SunC, k); sun.LightEnergy = L(a.Sun, b.Sun); sun.Rotation = new Vector3(-Mathf.DegToRad(L(a.Height, b.Height)), -Mathf.DegToRad(L(a.Side, b.Side)), 0);
            env.AmbientLightColor = a.AmbC.Lerp(b.AmbC, k); env.AmbientLightEnergy = L(a.Amb, b.Amb); env.AdjustmentSaturation = L(a.Sat, b.Sat); Night = L(a.Night, b.Night); env.TonemapExposure = Mathf.Lerp(Bright, 1.12f, Night);
            // Himmel von oben, Widerschein der besonnten Wiese von unten
            Color sky = env.AmbientLightColor.SrgbToLinear() * env.AmbientLightEnergy, day = sun.LightColor.SrgbToLinear() * (sun.LightEnergy * Mathf.Sin(-sun.Rotation.X)); float open = Mathf.Lerp(1.45f, 1.15f, Night); static Vector3 V(Color c) => new Vector3(c.R, c.G, c.B); float az = sun.Rotation.Y, far = Mathf.Min(1, sun.LightEnergy) * (1 - .5f * Night);
            RenderingServer.GlobalShaderParameterSet("sky_above", V(sky) * open); RenderingServer.GlobalShaderParameterSet("sky_below", V(sky) * .55f + V(day) * new Vector3(.150f, .135f, .085f)); RenderingServer.GlobalShaderParameterSet("sunward", new Vector3(Mathf.Sin(az), 0, Mathf.Cos(az)) * far);
            RenderingServer.GlobalShaderParameterSet("night", Night);
        }
        /// <summary>Wind für alles, was weht: Böe (etwa -1,5 bis 1,5), Kompassrichtung, in die er bläst, und Stärke von 0 bis 1.</summary>
        public static float Gust { get; private set; } public static float WindTo => 134.2f - 25.8f * Gust; public static float Breeze => Mathf.Clamp(.5f + .33f * Gust, 0, 1);
        public static void Blow(float now)
        {
            Gust = Mathf.Sin(now * .23f) + .5f * Mathf.Sin(now * .71f + 1); float a = Mathf.DegToRad(WindTo); RenderingServer.GlobalShaderParameterSet("wind", new Vector3(Mathf.Sin(a), -Mathf.Cos(a), Breeze));
        }
    }
}
