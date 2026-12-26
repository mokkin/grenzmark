using Godot;

namespace Grenzmark.Game
{
    /// <summary>Würfel und Himmel für die Völkertafel.</summary>
    static partial class Ui
    {
        /// <summary>Würfel, der auf einer Ecke zum Betrachter zeigt.</summary>
        public static void Die(Vector2 center, float size)
        {
            var o = center * Scale; float s = size * Scale; Vector2 R(float x, float y) => new Vector2(x * .87f, y) * s;
            cmds.Add(k =>
            {
                void Side(Vector2 at, Vector2 u, Vector2 v, Color c, params (float a, float b)[] pips)
                {
                    k.DrawColoredPolygon(new[] { o + at, o + at + u, o + at + u + v, o + at + v }, c); foreach (var (a, b) in pips) { var dot = new Vector2[10]; for (int i = 0; i < 10; i++) { float t = Mathf.Tau * i / 10; dot[i] = o + at + u * (a + .105f * Mathf.Cos(t)) + v * (b + .105f * Mathf.Sin(t)); } k.DrawColoredPolygon(dot, new Color(.32f, .08f, .05f)); }
                }
                k.DrawColoredPolygon(new[] { o + R(0, -1.12f), o + R(1.12f, -.56f), o + R(1.12f, .56f), o + R(0, 1.12f), o + R(-1.12f, .56f), o + R(-1.12f, -.56f) }, new Color(.06f, .04f, .03f));
                Side(R(-1, -.5f), R(1, -.5f), R(1, .5f), new Color(.97f, .92f, .8f), (.25f, .25f), (.75f, .25f), (.5f, .5f), (.25f, .75f), (.75f, .75f)); Side(R(-1, -.5f), R(1, .5f), R(0, 1), new Color(.84f, .77f, .62f), (.25f, .25f), (.5f, .5f), (.75f, .75f)); Side(R(0, 0), R(1, -.5f), R(0, 1), new Color(.68f, .6f, .46f), (.5f, .5f));
            });
        }
        /// <summary>Abendhimmel hinter einem Schaustück, mit schmalem Rahmen.</summary>
        public static void Dusk(Rect r)
        {
            var q = S(r); float w = Mathf.Max(1, Mathf.Round(Scale)); cmds.Add(k =>
            {
                Color top = new Color(.17f, .22f, .3f), low = new Color(.5f, .47f, .41f); k.DrawPolygon(new[] { q.Position, new Vector2(q.End.X, q.Position.Y), q.End, new Vector2(q.Position.X, q.End.Y) }, new[] { top, top, low, low }); k.DrawRect(q.Grow(w), new Color(.05f, .035f, .025f), false, w * 2);
            });
        }
        /// <summary>Dunkles Band mit goldenem Saum, das nach beiden Seiten ausläuft.</summary>
        public static void Band(Rect r, float a)
        {
            var q = S(r); float w = Mathf.Max(1, Mathf.Round(Scale)); cmds.Add(k =>
            {
                void Fade(float y, float h, Color c) { var no = new Color(c, 0); float x0 = q.Position.X, x1 = q.End.X, m0 = Mathf.Lerp(x0, x1, .28f), m1 = Mathf.Lerp(x0, x1, .72f); foreach (var (l, m, cl, cm) in new[] { (x0, m0, no, c), (m0, m1, c, c), (m1, x1, c, no) }) k.DrawPolygon(new[] { new Vector2(l, y), new Vector2(m, y), new Vector2(m, y + h), new Vector2(l, y + h) }, new[] { cl, cm, cm, cl }); }
                Fade(q.Position.Y, q.Size.Y, new Color(.07f, .05f, .035f, .66f * a)); Fade(q.Position.Y, 1.5f * w, new Color(.86f, .69f, .36f, a)); Fade(q.End.Y - 1.5f * w, 1.5f * w, new Color(.86f, .69f, .36f, a));
            });
        }
        /// <summary>Messingrahmen um ein fertiges Bild.</summary>
        public static void Brass(Rect r) { var q = S(r); float w = Mathf.Max(1, Mathf.Round(Scale)); cmds.Add(k => k.DrawRect(q, new Color(.62f, .49f, .27f), false, w * 1.5f)); }
    }
}
