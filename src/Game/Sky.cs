using Godot;

namespace Grenzmark.Game
{
    /// <summary>Tageslauf: Sonnenstand, Farben und Nachtanteil. Rein optisch, ohne Einfluss auf Sicht oder Regeln.</summary>
    static class Sky
    {
        /// <summary>Länge eines Tages in Simulationsschritten (14 Minuten).</summary>
        public const int Day = 20 * 60 * 14;
        public const float Noon = .22f, Evening = .615f;
        /// <summary>Für Probeläufe: feste Tageszeit.</summary>
        public static float? Fixed;
        public static float Night { get; private set; }
        struct Key { public float T, Sun, Amb, Height, Side, Night, Sat; public Color SunC, AmbC; }
        static Key K(float t, uint sun, float se, uint amb, float ae, float h, float side, float night, float sat) => new Key { T = t, SunC = C(sun), Sun = se, AmbC = C(amb), Amb = ae, Height = h, Side = side, Night = night, Sat = sat };
        static Color C(uint c) => new Color((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);
        static readonly Key[] keys =
        {
            K(0, 0xFFDCAE, .66f, 0xAEC0F0, .36f, 31, 108, 0, 1.08f), K(.12f, 0xFFF0D2, .72f, 0xA8C2F2, .37f, 45, 86, 0, 1.08f), K(.40f, 0xFFF0D2, .72f, 0xA8C2F2, .37f, 49, 62, 0, 1.08f),
            K(.58f, 0xFFD69C, .74f, 0xB4B8EA, .34f, 32, 36, 0, 1.12f), K(.65f, 0xFF9C5A, .68f, 0xA898DC, .33f, 19, 26, .35f, 1.14f), K(.69f, 0xF0704A, .0f, 0x7C86D0, .34f, 13, 22, .8f, 1.05f),
            K(.6901f, 0x8FB0FF, .0f, 0x7C86D0, .34f, 48, 120, .8f, 1.05f), K(.74f, 0x8FB0FF, .24f, 0x6A84D8, .33f, 48, 114, 1, 1f), K(.90f, 0x8FB0FF, .24f, 0x6A84D8, .33f, 50, 92, 1, 1f), K(.94f, 0x8FB0FF, 0, 0x8C90D8, .34f, 50, 88, .7f, 1.05f),
            K(.9401f, 0xFFB47C, 0, 0x8C90D8, .34f, 16, 116, .7f, 1.05f), K(1, 0xFFDCAE, .66f, 0xAEC0F0, .36f, 31, 108, 0, 1.08f),
        };
        public static void Apply(DirectionalLight3D sun, Godot.Environment env, float t)
        {
            if (Fixed is float f) t = f; t -= Mathf.Floor(t); int i = 0; while (i < keys.Length - 2 && keys[i + 1].T <= t) i++;
            Key a = keys[i], b = keys[i + 1]; float k = Mathf.Clamp((t - a.T) / (b.T - a.T), 0, 1); float L(float x, float y) => Mathf.Lerp(x, y, k);
            sun.LightColor = a.SunC.Lerp(b.SunC, k); sun.LightEnergy = L(a.Sun, b.Sun); sun.Rotation = new Vector3(-Mathf.DegToRad(L(a.Height, b.Height)), -Mathf.DegToRad(L(a.Side, b.Side)), 0);
            env.AmbientLightColor = a.AmbC.Lerp(b.AmbC, k); env.AmbientLightEnergy = L(a.Amb, b.Amb); env.AdjustmentSaturation = L(a.Sat, b.Sat); Night = L(a.Night, b.Night);
            RenderingServer.GlobalShaderParameterSet("night", Night);
        }
    }
}
