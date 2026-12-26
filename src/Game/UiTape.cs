using System;
using Godot;

namespace Grenzmark.Game
{
    /// <summary>Zeichen für die Wiedergabe.</summary>
    static partial class Ui
    {
        public enum Reel { Play, Pause, Back, Forward }
        /// <summary>Wird dieses Feld gerade mit der Maus festgehalten? Gilt auch, wenn der Zeiger dabei hinausrutscht.</summary>
        public static bool Grip(Rect r) => Live && In.Hold(MouseButton.Left) && r.Contains(press);
        /// <summary>Losgelassen, nachdem dieses Feld festgehalten war.</summary>
        public static bool Release(Rect r) => Live && In.Up(MouseButton.Left) && r.Contains(press);
        /// <summary>Waagerechte Strecke seit dem Niederdrücken der Maustaste.</summary>
        public static float Dragged => Mathf.Abs(Mouse.X - press.X);

        public static void Sign(Vector2 center, float size, Reel what, Color c)
        {
            var o = center * Scale; float s = size * Scale; cmds.Add(k =>
            {
                void Tri(float x, float w, int dir) => k.DrawColoredPolygon(new[] { o + new Vector2(x - w * dir, -.8f) * s, o + new Vector2(x + w * dir, 0) * s, o + new Vector2(x - w * dir, .8f) * s }, c);
                if (what == Reel.Pause) foreach (int q in new[] { -1, 1 }) k.DrawRect(new Rect2(o + new Vector2(q * .42f - .2f, -.8f) * s, new Vector2(.4f, 1.6f) * s), c);
                else if (what == Reel.Play) Tri(.08f, .68f, 1); else { int d = what == Reel.Forward ? 1 : -1; Tri(-.5f, .45f, d); Tri(.5f, .45f, d); }
            });
        }
        /// <summary>Gekreuzte Schwerter: Hier wurde gekämpft.</summary>
        public static void Swords(Vector2 center, float size, Color c)
        {
            var o = center * Scale; float s = size * Scale; if (s < 1) return; cmds.Add(k =>
            {
                foreach (bool back in new[] { true, false }) foreach (int q in new[] { -1, 1 })
                    {
                        // Klinge von unten außen nach oben, Parierstange und Griff
                        var tip = new Vector2(q * .86f, -.92f); var hilt = new Vector2(-q * .5f, .5f); var end = new Vector2(-q * .92f, .9f); var along = (tip - hilt).Normalized(); var across = new Vector2(-along.Y, along.X); float w = back ? .52f : .24f; var paint = back ? new Color(.07f, .05f, .04f, c.A) : c;
                        k.DrawLine(o + (hilt - along * (back ? .1f : 0)) * s, o + tip * s, paint, Mathf.Max(1, w * s), true); k.DrawLine(o + (hilt - across * (back ? .5f : .38f)) * s, o + (hilt + across * (back ? .5f : .38f)) * s, back ? paint : c.Darkened(.18f), Mathf.Max(1, w * s), true); k.DrawLine(o + hilt * s, o + end * s, back ? paint : c.Darkened(.35f), Mathf.Max(1, w * s), true);
                    }
            });
        }
        /// <summary>Kreuz in einer Farbe: Dieser Spieler ist ausgeschieden.</summary>
        public static void Fallen(Vector2 center, float size, Color c)
        {
            var o = center * Scale; float s = size * Scale; cmds.Add(k => { foreach (bool back in new[] { true, false }) foreach (int q in new[] { -1, 1 }) { float e = back ? 1.12f : 1; k.DrawLine(o + new Vector2(-q, -1) * s * e, o + new Vector2(q, 1) * s * e, back ? new Color(.07f, .05f, .04f) : c, Mathf.Max(1, (back ? .85f : .42f) * s), true); } });
        }
        /// <summary>Krone: Sieg.</summary>
        public static void Crown(Vector2 center, float size, Color c)
        {
            var o = center * Scale; float s = size * Scale; Vector2[] Form(float g) => new[] { o + new Vector2(-1.02f - g, .72f + g) * s, o + new Vector2(-1.1f - g, -.5f - g) * s, o + new Vector2(-.5f, .06f - g * .6f) * s, o + new Vector2(0, -.92f - g * 1.4f) * s, o + new Vector2(.5f, .06f - g * .6f) * s, o + new Vector2(1.1f + g, -.5f - g) * s, o + new Vector2(1.02f + g, .72f + g) * s };
            cmds.Add(k => { k.DrawColoredPolygon(Form(.26f), new Color(.07f, .05f, .04f)); k.DrawColoredPolygon(Form(0), c); });
        }
        /// <summary>Säulen nebeneinander in einem Zug; h je Säule 0 bis 1, von unten.</summary>
        public static void Hills(Rect r, float[] h, float played, Color before, Color after)
        {
            var q = S(r); var copy = h; cmds.Add(k => { float w = q.Size.X / copy.Length; for (int i = 0; i < copy.Length; i++) if (copy[i] > 0) { float t = Mathf.Max(copy[i] * q.Size.Y, 1); k.DrawRect(new Rect2(q.Position.X + i * w, q.End.Y - t, Mathf.Max(1, w - .5f), t), (i + .5f) / copy.Length < played ? before : after); } });
        }
    }
}
