using System;
using Grenzmark.Sim;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Zeichen für Formationen, Stationen und Strecken.</summary>
    static partial class Ui
    {
        static readonly Vector2[][] musters =
        {
            new[] { new Vector2(-.78f, -.42f), new Vector2(.02f, -.8f), new Vector2(.8f, -.3f), new Vector2(-.2f, .02f), new Vector2(.42f, .5f), new Vector2(-.7f, .66f) },
            new[] { new Vector2(-1.1f, -.3f), new Vector2(-.55f, -.3f), new Vector2(0, -.3f), new Vector2(.55f, -.3f), new Vector2(1.1f, -.3f), new Vector2(-1.1f, .3f), new Vector2(-.55f, .3f), new Vector2(0, .3f), new Vector2(.55f, .3f), new Vector2(1.1f, .3f) },
            new[] { new Vector2(-.6f, -.6f), new Vector2(0, -.6f), new Vector2(.6f, -.6f), new Vector2(-.6f, 0), new Vector2(0, 0), new Vector2(.6f, 0), new Vector2(-.6f, .6f), new Vector2(0, .6f), new Vector2(.6f, .6f) },
            new[] { new Vector2(0, -.86f), new Vector2(-.32f, -.3f), new Vector2(.32f, -.3f), new Vector2(-.64f, .26f), new Vector2(0, .26f), new Vector2(.64f, .26f), new Vector2(-.96f, .82f), new Vector2(-.32f, .82f), new Vector2(.32f, .82f), new Vector2(.96f, .82f) },
            new[] { new Vector2(-1.1f, -.62f), new Vector2(0, -.62f), new Vector2(1.1f, -.62f), new Vector2(-.55f, .05f), new Vector2(.55f, .05f), new Vector2(-1.1f, .72f), new Vector2(0, .72f), new Vector2(1.1f, .72f) }
        };
        /// <summary>Aufstellung von oben gesehen: jeder Mann ein Punkt.</summary>
        public static void Muster(Vector2 center, float size, Ranks form, Color c)
        {
            var o = center * Scale; float s = size * Scale; cmds.Add(k => { foreach (var p in musters[(int)form]) k.DrawCircle(o + (p + new Vector2(.05f, .08f)) * s, s * .27f, new Color(.05f, .035f, .025f, c.A), true, -1, true); foreach (var p in musters[(int)form]) k.DrawCircle(o + p * s, s * .21f, c, true, -1, true); });
        }
        /// <summary>Runde Marke mit einer kurzen Aufschrift.</summary>
        public static void Token(Vector2 center, float radius, string text, Color face)
        {
            var o = center * Scale; float r = radius * Scale; cmds.Add(k => { k.DrawCircle(o, r * 1.18f, new Color(.06f, .04f, .03f, .92f), true, -1, true); k.DrawCircle(o, r, face, true, -1, true); }); Label(new Rect(center.X - radius * 2, center.Y - radius * 1.5f, radius * 4, radius * 3), text, Badge_, new Color(.1f, .07f, .05f));
        }
        public static void Stroke(Vector2 a, Vector2 b, float width, Color c) { Vector2 p = a * Scale, q = b * Scale; float w = Mathf.Max(1, width * Scale); cmds.Add(k => k.DrawLine(p, q, c, w, true)); }
    }
}
