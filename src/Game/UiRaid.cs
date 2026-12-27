using Godot;

namespace Grenzmark.Game
{
    /// <summary>Zeichen für Überfälle, Sturmglocke und Bekehrung.</summary>
    static partial class Ui
    {
        /// <summary>Glocke am Joch; swing neigt sie, der Klöppel hängt nach.</summary>
        public static void Bell(Vector2 center, float size, float swing, Color c)
        {
            var o = center * Scale; float s = size * Scale; if (s < 1) return; cmds.Add(k =>
            {
                // Halber Umriss von der Haube bis zum Wulst, gedreht um den Aufhänger
                var half = new[] { new Vector2(.16f, -.8f), new Vector2(.42f, -.66f), new Vector2(.52f, -.36f), new Vector2(.57f, .02f), new Vector2(.7f, .36f), new Vector2(.94f, .56f), new Vector2(.94f, .72f) }; float a = swing * .55f, cos = Mathf.Cos(a), sin = Mathf.Sin(a); var pivot = new Vector2(0, -1);
                Vector2 P(float x, float y) { float v = y - pivot.Y; return o + new Vector2(x * cos - v * sin, pivot.Y + x * sin + v * cos) * s; }
                Vector2[] Form(float g) { var p = new Vector2[half.Length * 2]; for (int i = 0; i < half.Length; i++) { p[i] = P(half[i].X + g, half[i].Y + (i == 0 ? -g : i == half.Length - 1 ? g : 0)); p[p.Length - 1 - i] = P(-half[i].X - g, half[i].Y + (i == 0 ? -g : i == half.Length - 1 ? g : 0)); } return p; }
                var ink = new Color(.07f, .05f, .04f, c.A); float late = -swing * .34f; k.DrawCircle(P(late, .92f), s * .3f, ink, true, -1, true); k.DrawColoredPolygon(Form(.15f), ink); k.DrawCircle(P(0, -.95f), s * .24f, ink, true, -1, true);
                k.DrawCircle(P(late, .92f), s * .17f, c.Darkened(.25f), true, -1, true); k.DrawColoredPolygon(Form(0), c); k.DrawCircle(P(0, -.95f), s * .12f, c, true, -1, true); float w = Mathf.Max(1, s * .11f); k.DrawLine(P(-.7f, .36f), P(.7f, .36f), c.Darkened(.35f), w, true); k.DrawLine(P(-.28f, -.5f), P(-.36f, .12f), c.Lightened(.45f), w, true);
            });
        }
        /// <summary>Von hier kommen sie: ein Mauerring und davor ein Pfeil darauf zu. deg = Richtung auf dem Bildschirm, 0 = oben, im Uhrzeigersinn.</summary>
        public static void Quarter(Vector2 center, float size, float deg, Color c)
        {
            var o = center * Scale; float s = size * Scale, a = Mathf.DegToRad(deg); cmds.Add(k =>
            {
                Vector2 P(float side, float far) => o + new Vector2(Mathf.Sin(a) * far + Mathf.Cos(a) * side, -Mathf.Cos(a) * far + Mathf.Sin(a) * side) * s; var ink = new Color(.07f, .05f, .04f, c.A); var heart = P(0, -.38f);
                k.DrawColoredPolygon(new[] { P(-.72f, 1.2f), P(.72f, 1.2f), P(0, .02f) }, ink); k.DrawCircle(heart, s * .6f, ink, true, -1, true); k.DrawArc(heart, s * .4f, 0, Mathf.Tau, 24, new Color(.9f, .85f, .72f, c.A), Mathf.Max(1, s * .2f), true); k.DrawColoredPolygon(new[] { P(-.47f, 1.06f), P(.47f, 1.06f), P(0, .28f) }, c);
            });
        }
        /// <summary>Breiter Pfeil mit Schaft auf der Übersichtskarte; die Spitze liegt auf at.</summary>
        public static void Invader(Vector2 at, float size, float deg, Color c)
        {
            var o = at * Scale; float s = size * Scale, a = Mathf.DegToRad(deg); cmds.Add(k =>
            {
                Vector2 P(float side, float back) => o + new Vector2(Mathf.Cos(a) * side - Mathf.Sin(a) * back, Mathf.Sin(a) * side + Mathf.Cos(a) * back) * s;
                Vector2[] Form(float g) => new[] { P(0, -g * 1.5f), P(.72f + g * 1.4f, .86f + g * .6f), P(.27f + g, .86f + g * .6f), P(.27f + g, 1.7f + g), P(-.27f - g, 1.7f + g), P(-.27f - g, .86f + g * .6f), P(-.72f - g * 1.4f, .86f + g * .6f) };
                k.DrawColoredPolygon(Form(.3f), new Color(1, .93f, .8f, c.A * .85f)); k.DrawColoredPolygon(Form(.15f), new Color(.05f, .03f, .03f, c.A)); k.DrawColoredPolygon(Form(0), c);
            });
        }
        /// <summary>Kleines Zifferblatt: so viel ist noch übrig (1 = ganz, 0 = nichts).</summary>
        public static void Dial(Vector2 center, float radius, float left, Color c)
        {
            var o = center * Scale; float r = radius * Scale; if (r < 1) return; cmds.Add(k =>
            {
                k.DrawCircle(o, r * 1.22f, new Color(.07f, .05f, .04f, .85f * c.A), true, -1, true); int n = Mathf.Max(3, Mathf.CeilToInt(28 * left)); if (left <= .01f) return; var p = new Vector2[n + 2]; p[0] = o; for (int i = 0; i <= n; i++) { float a = -Mathf.Pi / 2 - Mathf.Tau * .999f * left * i / n; p[i + 1] = o + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; } k.DrawColoredPolygon(p, c);
            });
        }
        /// <summary>Flammendes Herz: Auf den hier redet jemand ein. full füllt es von unten.</summary>
        public static void Heart(Vector2 center, float size, float full, Color c)
        {
            var o = center * Scale; float s = size * Scale; if (s < 1) return; cmds.Add(k =>
            {
                Vector2[] Form(float q) { var p = new Vector2[28]; for (int i = 0; i < p.Length; i++) { float a = Mathf.Tau * i / p.Length, x = Mathf.Sin(a); p[i] = o + new Vector2(x * x * x, -(.8125f * Mathf.Cos(a) - .3125f * Mathf.Cos(2 * a) - .125f * Mathf.Cos(3 * a) - .0625f * Mathf.Cos(4 * a))) * s * q; } return p; }
                k.DrawColoredPolygon(Form(1.24f), new Color(.07f, .05f, .04f, c.A)); k.DrawColoredPolygon(Form(1), new Color(.62f, .57f, .5f, c.A)); if (full <= .02f) return;
                // Nur der Teil unter dem Füllstand
                float top = o.Y + s * (1.06f - 1.81f * full); foreach (var part in Geometry2D.IntersectPolygons(Form(1), new[] { new Vector2(o.X - 2 * s, top), new Vector2(o.X + 2 * s, top), new Vector2(o.X + 2 * s, o.Y + 2 * s), new Vector2(o.X - 2 * s, o.Y + 2 * s) })) if (part.Length > 2) k.DrawColoredPolygon(part, c);
            });
        }
    }
}
