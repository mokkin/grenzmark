using System;
using System.Collections.Generic;
using Godot;

namespace Grenzmark.Game
{
    struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public float xMax => x + width; public float yMax => y + height;
        public bool Contains(Vector2 p) => p.X >= x && p.Y >= y && p.X < x + width && p.Y < y + height;
        public static Rect MinMax(Vector2 a, Vector2 b) => new Rect(Mathf.Min(a.X, b.X), Mathf.Min(a.Y, b.Y), Mathf.Abs(a.X - b.X), Mathf.Abs(a.Y - b.Y));
    }

    /// <summary>Eingaben des laufenden Bildes. Tasten gelten nach Beschriftung, passen also zur deutschen Belegung.</summary>
    static class In
    {
        static readonly HashSet<Key> pressed = new HashSet<Key>();
        static readonly bool[] down = new bool[4], up = new bool[4], held = new bool[4];
        public static readonly List<(Key key, string text)> Typed = new List<(Key, string)>();
        public static float Wheel; public static Vector2 Mouse;
        public static void Feed(InputEvent e)
        {
            switch (e)
            {
                case InputEventKey k when k.Pressed:
                    if (!k.Echo) pressed.Add(k.Keycode);
                    Typed.Add((k.Keycode, k.Unicode >= 32 && k.Unicode != 127 ? char.ConvertFromUtf32((int)k.Unicode) : ""));
                    break;
                case InputEventMouseButton b:
                    Mouse = b.Position;
                    if (b.ButtonIndex == MouseButton.WheelUp && b.Pressed) Wheel++;
                    else if (b.ButtonIndex == MouseButton.WheelDown && b.Pressed) Wheel--;
                    else if ((int)b.ButtonIndex <= 3) { int i = (int)b.ButtonIndex; if (b.Pressed) down[i] = true; else up[i] = true; held[i] = b.Pressed; }
                    break;
                case InputEventMouseMotion m: Mouse = m.Position; break;
            }
        }
        public static bool Pressed(Key k) => pressed.Contains(k);
        public static bool Held(Key k) => Input.IsKeyPressed(k);
        public static bool Down(MouseButton b) => down[(int)b];
        public static bool Up(MouseButton b) => up[(int)b];
        public static bool Hold(MouseButton b) => held[(int)b];
        public static bool Shift => Held(Key.Shift); public static bool Ctrl => Held(Key.Ctrl);
        public static void EndFrame() { pressed.Clear(); Typed.Clear(); Wheel = 0; Array.Clear(down); Array.Clear(up); }
    }

    sealed class Style
    {
        public int Size = 15; public HorizontalAlignment Align = HorizontalAlignment.Left; public bool Middle, Bold; public Color Color = new Color(.93f, .9f, .82f);
    }

    /// <summary>
    /// Schlanke Sofort-Oberfläche: Menüs und Anzeige werden jedes Bild neu beschrieben.
    /// Virtuelle Höhe 900 Punkte, damit alles mit der Auflösung wächst; Schrift wird in Zielgröße gerastert.
    /// </summary>
    static partial class Ui
    {
        public static readonly Color Gold = new Color(.95f, .8f, .5f);
        static readonly Color Line = new Color(.45f, .38f, .26f), Fill = new Color(.13f, .12f, .11f, .94f);
        public static readonly Style Text = new Style(), Small = new Style { Size = 12, Color = new Color(.78f, .75f, .68f) },
            Center = new Style { Align = HorizontalAlignment.Center, Middle = true }, Right = new Style { Align = HorizontalAlignment.Right, Middle = true },
            Title = new Style { Size = 64, Align = HorizontalAlignment.Center, Middle = true, Color = Gold, Bold = true }, Big = new Style { Size = 44, Align = HorizontalAlignment.Center, Middle = true, Color = Gold, Bold = true },
            Head = new Style { Size = 22, Middle = true, Color = Gold, Bold = true }, CenterHead = new Style { Size = 22, Align = HorizontalAlignment.Center, Middle = true, Color = Gold, Bold = true },
            Tiny = new Style { Size = 11, Align = HorizontalAlignment.Center, Middle = true }, Label16 = new Style { Size = 16, Align = HorizontalAlignment.Center, Middle = true }, Entry = new Style { Size = 16, Middle = true };

        public sealed partial class Canvas : Control
        {
            public override void _Draw() { foreach (var c in cmds) c(this); }
        }
        static readonly List<Action<Canvas>> cmds = new List<Action<Canvas>>();
        static Font font, bold; static Vector2 screen; static Vector2 press; static string focus; static int blink;
        public static float Scale { get; private set; } = 1;
        public static float W => screen.X / Scale;
        public static float H => screen.Y / Scale;
        public static Vector2 Mouse => In.Mouse / Scale;
        /// <summary>false: Bedienelemente werden gezeichnet, reagieren aber nicht (liegen unter einem Fenster).</summary>
        public static bool Live = true;
        public static bool Focused => focus != null;

        public static void Begin(Vector2 size)
        {
            if (font == null)
            {
                font = ThemeDB.FallbackFont;
                bold = new FontVariation { BaseFont = font, VariationEmbolden = .7f };
            }
            screen = size; Scale = size.Y / 900f * Options.UiScale; cmds.Clear(); Live = true; blink++;
            if (In.Down(MouseButton.Left)) { press = Mouse; focus = null; }
        }
        static Rect2 S(Rect r) => new Rect2(r.x * Scale, r.y * Scale, r.width * Scale, r.height * Scale);

        public static void Fill_(Rect r, Color c) { var q = S(r); cmds.Add(k => k.DrawRect(q, c)); }
        static void Frame(Rect r, Color fill, Color line) { var q = S(r); float w = Mathf.Max(1, Mathf.Round(Scale)); cmds.Add(k => { k.DrawRect(q, fill); k.DrawRect(q, line, false, w); }); }
        public static void Panel(Rect r) => Frame(r, Fill, Line);
        public static void Image(Rect r, Texture2D t, Color? tint = null) { var q = S(r); var c = tint ?? Colors.White; cmds.Add(k => k.DrawTextureRect(t, q, false, c)); }
        /// <summary>Bild um seine Mitte gedreht (Übersichtskarte), Winkel in Grad im Uhrzeigersinn.</summary>
        public static void ImageTurned(Vector2 center, float side, float deg, Texture2D t, Color line)
        {
            var c = center * Scale; float s = side * Scale;
            cmds.Add(k =>
            {
                k.DrawSetTransform(c, Mathf.DegToRad(deg));
                k.DrawRect(new Rect2(-s / 2 - 3, -s / 2 - 3, s + 6, s + 6), line); k.DrawTextureRect(t, new Rect2(-s / 2, -s / 2, s, s), false);
                k.DrawSetTransform(Vector2.Zero);
            });
        }
        public static float Height(string s, Style st, float width) => font.GetMultilineStringSize(s, st.Align, width * Scale, Px(st)).Y / Scale;
        static int Px(Style st) => Mathf.Max(6, Mathf.RoundToInt(st.Size * Scale));
        public static void Label(Rect r, string s, Style st, Color? color = null)
        {
            if (string.IsNullOrEmpty(s)) return;
            var f = st.Bold ? bold : font; int px = Px(st); var q = S(r); var c = color ?? st.Color;
            float y = q.Position.Y + f.GetAscent(px);
            if (st.Middle) y += Mathf.Max(0, (q.Size.Y - f.GetMultilineStringSize(s, st.Align, q.Size.X, px).Y) / 2);
            var at = new Vector2(q.Position.X, y).Round(); float w = q.Size.X;
            cmds.Add(k => k.DrawMultilineString(f, at, s, st.Align, w, px, -1, c));
        }
        public static void Shadow(Rect r, string s, Style st, Color c) { Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), s, st, new Color(0, 0, 0, .8f * c.A)); Label(r, s, st, c); }

        public static bool Hover(Rect r) => Live && r.Contains(Mouse);
        static bool Clicked(Rect r) => Live && In.Up(MouseButton.Left) && r.Contains(Mouse) && r.Contains(press);
        static bool Face(Rect r, bool enabled)
        {
            bool h = enabled && Hover(r), a = h && In.Hold(MouseButton.Left) && r.Contains(press);
            Frame(r, a ? new Color(.17f, .35f, .33f) : h ? new Color(.36f, .31f, .23f) : enabled ? new Color(.25f, .22f, .18f) : new Color(.17f, .16f, .15f), h ? Gold : Line);
            return enabled && Clicked(r);
        }
        public static bool Btn(Rect r, string s, bool enabled = true)
        {
            bool hit = Face(r, enabled); Label(r, s, Label16, enabled ? Text.Color : new Color(.55f, .52f, .47f));
            if (hit) Sound.I.Play(Sfx.Click);
            return hit;
        }
        public static bool SlotBtn(Rect r, bool enabled = true) => Face(r, enabled);
        public static float Slider(Rect r, string label, float v, float min, float max)
        {
            Label(new Rect(r.x, r.y, 240, r.height), label, Text);
            var b = new Rect(r.x + 250, r.y + 2, r.width - 250, 20); Fill_(new Rect(b.x, b.y + 7, b.width, 6), new Color(.07f, .07f, .07f));
            if (Live && In.Hold(MouseButton.Left) && b.Contains(press)) v = Mathf.Lerp(min, max, Util.Clamp01((Mouse.X - b.x) / b.width));
            float f = (v - min) / (max - min); Fill_(new Rect(b.x, b.y + 7, b.width * f, 6), Gold); Fill_(new Rect(b.x + b.width * f - 5, b.y, 10, 20), Text.Color);
            return v;
        }
        public static bool Toggle(Rect r, string label, bool v) => Btn(r, label + ": " + (v ? "an" : "aus")) ? !v : v;
        /// <summary>Knopf, der reihum durch Möglichkeiten schaltet.</summary>
        public static int Next(Rect r, string[] options, int v, bool enabled = true) => Btn(r, options[Mathf.Clamp(v, 0, options.Length - 1)], enabled) ? (v + 1) % options.Length : v;

        public static void Focus(string id) => focus = id;
        public static void Unfocus() => focus = null;
        /// <summary>Einzeiliges Eingabefeld; Strg+V fügt ein. enter meldet die Eingabetaste.</summary>
        public static string TextField(Rect r, string id, string s, int max, out bool enter)
        {
            enter = false;
            if (Live && In.Down(MouseButton.Left) && r.Contains(Mouse)) focus = id;
            bool on = focus == id && Live;
            if (on)
                foreach (var (key, text) in In.Typed)
                {
                    if (key == Key.Backspace && s.Length > 0) s = s.Substring(0, s.Length - (s.Length > 1 && char.IsLowSurrogate(s[^1]) ? 2 : 1));
                    else if (key == Key.Enter || key == Key.KpEnter) enter = true;
                    else if (key == Key.V && In.Ctrl) s += DisplayServer.ClipboardGet().Replace("\n", " ").Replace("\r", "");
                    else if (!In.Ctrl || Input.IsKeyPressed(Key.Alt)) s += text;
                }
            if (s.Length > max) s = s.Substring(0, max);
            Frame(r, new Color(.07f, .07f, .07f), on ? Gold : Line);
            string shown = s; while (shown.Length > 1 && font.GetStringSize(shown, HorizontalAlignment.Left, -1, Px(Entry)).X > (r.width - 22) * Scale) shown = shown.Substring(1);
            Label(new Rect(r.x + 8, r.y, r.width, r.height), shown + (on && blink % 60 < 32 ? "|" : ""), Entry, Colors.White);
            return s;
        }
    }
}
