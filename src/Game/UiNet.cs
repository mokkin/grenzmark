using Godot;

namespace Grenzmark.Game
{
    /// <summary>Zeichen fürs gemeinsame Spiel.</summary>
    static partial class Ui
    {
        /// <summary>Punkt, von dem Wellen ausgehen: Seht her!</summary>
        public static void Beacon(Vector2 center, float size, Color c)
        {
            var o = center * Scale; float s = size * Scale; if (s < 1) return; cmds.Add(k =>
            {
                var ink = new Color(.07f, .05f, .04f, c.A); foreach (bool back in new[] { true, false })
                {
                    k.DrawCircle(o, s * (back ? .4f : .28f), back ? ink : c, true, -1, true);
                    foreach (var (r, a) in new[] { (.62f, 1f), (.98f, .6f) }) foreach (float turn in new[] { 0f, Mathf.Pi }) k.DrawArc(o, s * r, turn - .85f, turn + .85f, 16, back ? ink : c with { A = c.A * a }, Mathf.Max(1, s * (back ? .3f : .15f)), true);
                }
            });
        }
    }
}
