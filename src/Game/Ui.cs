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
            Tiny = new Style { Size = 11, Align = HorizontalAlignment.Center, Middle = true }, Badge_ = new Style { Size = 13, Align = HorizontalAlignment.Center, Middle = true, Bold = true }, Label16 = new Style { Size = 16, Align = HorizontalAlignment.Center, Middle = true }, Middle = new Style { Size = 14, Align = HorizontalAlignment.Center, Middle = true }, Entry = new Style { Size = 16, Middle = true };

        public sealed partial class Canvas : Control
        {
            public override void _Draw() { foreach (var c in cmds) c(this); }
        }
        static readonly List<Action<Canvas>> cmds = new List<Action<Canvas>>();
        static Font font, bold; static Vector2 screen; static Vector2 press; static string focus, focusBefore; static int blink;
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
            screen = size; Scale = size.Y / 900f * Options.UiScale; cmds.Clear(); Live = true; blink++; Keys?.Clear();
            if (In.Down(MouseButton.Left)) { press = Mouse; focusBefore = focus; focus = null; }
        }
        static Rect2 S(Rect r) => new Rect2(r.x * Scale, r.y * Scale, r.width * Scale, r.height * Scale);

        public static void Fill_(Rect r, Color c) { var q = S(r); cmds.Add(k => k.DrawRect(q, c)); }
        static void Frame(Rect r, Color fill, Color line) { var q = S(r); float w = Mathf.Max(1, Mathf.Round(Scale)); cmds.Add(k => { k.DrawRect(q, fill); k.DrawRect(q, line, false, w); }); }
        /// <summary>Holztafel mit Messingrahmen und Eckbeschlägen.</summary>
        public static void Panel(Rect r)
        {
            var q = S(r); float w = Mathf.Max(1, Mathf.Round(Scale)), e = Mathf.Min(q.Size.X, q.Size.Y) > 60 * Scale ? 13 * Scale : 0; Color brass = new Color(.62f, .49f, .27f), dark = new Color(.07f, .05f, .04f);
            cmds.Add(k =>
            {
                k.DrawRect(q.Grow(w * 2), dark); k.DrawTextureRect(Wood, q, true); k.DrawRect(q.Grow(-w * 3), new Color(.05f, .04f, .03f, .22f));
                k.DrawRect(q.Grow(-w), brass, false, w * 2); k.DrawRect(q.Grow(-w * 4), new Color(0, 0, 0, .45f), false, w);
                if (e == 0) return;
                foreach (var p in new[] { q.Position, new Vector2(q.End.X, q.Position.Y), new Vector2(q.Position.X, q.End.Y), q.End })
                {
                    float sx = p.X == q.Position.X ? 1 : -1, sy = p.Y == q.Position.Y ? 1 : -1; k.DrawColoredPolygon(new[] { p, p + new Vector2(e * 1.6f * sx, 0), p + new Vector2(e * .5f * sx, e * .5f * sy), p + new Vector2(0, e * 1.6f * sy) }, brass); k.DrawCircle(p + new Vector2(e * .36f * sx, e * .36f * sy), e * .17f, new Color(.95f, .82f, .52f));
                }
            });
        }
        static ImageTexture wood;
        static ImageTexture Wood
        {
            get
            {
                if (wood != null) return wood; const int n = Art.Textures.Size; var t = Art.Textures.All()[(int)Art.Mat.Planks]; var px = new byte[n * n * 4];
                for (int i = 0; i < n * n; i++) { float v = t[i * 4] / 255f * .75f + .08f + (t[i * 4 + 2] / 255f - .5f) * .25f; px[i * 4] = (byte)(Mathf.Clamp(v * .47f, 0, 1) * 255); px[i * 4 + 1] = (byte)(Mathf.Clamp(v * .345f, 0, 1) * 255); px[i * 4 + 2] = (byte)(Mathf.Clamp(v * .25f, 0, 1) * 255); px[i * 4 + 3] = 255; }
                return wood = ImageTexture.CreateFromImage(Godot.Image.CreateFromData(n, n, false, Godot.Image.Format.Rgba8, px));
            }
        }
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
        public static float Height(string s, Style st, float width) => font.GetMultilineStringSize(Glue(s), st.Align, width * Scale, Px(st)).Y / Scale;
        /// <summary>Breite einer Zeile.</summary>
        public static float Width(string s, Style st) => (st.Bold ? bold : font).GetStringSize(s, HorizontalAlignment.Left, -1, Px(st)).X / Scale;
        /// <summary>Kürzt eine Zeile mit „…“, bis sie samt tail in die Breite passt. tail bleibt immer ganz.</summary>
        public static string Clip(string s, Style st, float w, string tail = "") { if (Width(s + tail, st) <= w) return s + tail; while (s.Length > 1 && Width(s + "…" + tail, st) > w) s = s[..^1]; return s.TrimEnd() + "…" + tail; }
        /// <summary>Zahl und Prozentzeichen bleiben beim Umbruch zusammen.</summary>
        static string Glue(string s) => s?.Replace(" %", "\u00A0%");
        static int Px(Style st) => Mathf.Max(6, Mathf.RoundToInt(st.Size * Scale));
        public static void Label(Rect r, string s, Style st, Color? color = null)
        {
            if (string.IsNullOrEmpty(s)) return; s = Glue(s);
            var f = st.Bold ? bold : font; int px = Px(st); var q = S(r); var c = color ?? st.Color; if (Spills != null && seen.Add((s, (int)r.width, (int)r.height, px))) Measure(r, s, st, f, px, q.Size);
            float y = q.Position.Y + f.GetAscent(px);
            if (st.Middle) y += Mathf.Max(0, (q.Size.Y - f.GetMultilineStringSize(s, st.Align, q.Size.X, px).Y) / 2);
            var at = new Vector2(q.Position.X, y).Round(); float w = q.Size.X;
            cmds.Add(k => k.DrawMultilineString(f, at, s, st.Align, w, px, -1, c));
        }
        /// <summary>Nur im Probelauf: Texte, die über ihr Feld hinausragen, Zahlen zusammengefasst.</summary>
        internal static SortedSet<string> Spills; static readonly HashSet<(string, int, int, int)> seen = new HashSet<(string, int, int, int)>();
        static void Measure(Rect r, string s, Style st, Font f, int px, Vector2 room)
        {
            var need = f.GetMultilineStringSize(s, st.Align, room.X, px); if (need.Y <= room.Y + .5f * f.GetHeight(px) && need.X <= room.X + 2) return;
            Spills.Add($"„{System.Text.RegularExpressions.Regex.Replace(s.Length > 90 ? s[..90] + "…" : s, "[0-9]+", "#").Replace("\n", " / ")}“ braucht {need.X / Scale:0} × {need.Y / Scale:0}, hat {r.width:0} × {r.height:0}");
        }
        public static void Shadow(Rect r, string s, Style st, Color c) { Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), s, st, new Color(0, 0, 0, .8f * c.A)); Label(r, s, st, c); }

        public static bool Hover(Rect r) => Live && r.Contains(Mouse);
        static bool Clicked(Rect r) => Live && In.Up(MouseButton.Left) && r.Contains(Mouse) && r.Contains(press);
        /// <summary>on: dauerhaft eingerastet, etwa die gewählte Stufe.</summary>
        static bool Face(Rect r, bool enabled, bool on = false)
        {
            bool h = enabled && Hover(r), a = h && In.Hold(MouseButton.Left) && r.Contains(press);
            var c = a || on ? new Color(.16f, .34f, .32f) : h ? new Color(.46f, .36f, .22f) : enabled ? new Color(.33f, .25f, .165f) : new Color(.2f, .17f, .145f); var q = S(r); float w = Mathf.Max(1, Mathf.Round(Scale));
            cmds.Add(k =>
            {
                // Leicht gewölbte Fläche: oben hell, unten dunkel
                k.DrawRect(q.Grow(w), new Color(.05f, .035f, .025f)); Color hi = c.Lightened(a ? 0 : .13f), lo = c.Darkened(.28f); k.DrawPolygon(new[] { q.Position, new Vector2(q.End.X, q.Position.Y), q.End, new Vector2(q.Position.X, q.End.Y) }, new[] { hi, hi, lo, lo });
                k.DrawRect(q.Grow(-w * .5f), h || on ? Gold : new Color(.55f, .43f, .25f, enabled ? 1 : .5f), false, w); k.DrawLine(q.Position + new Vector2(w * 2, w * 1.5f), new Vector2(q.End.X - w * 2, q.Position.Y + w * 1.5f), new Color(1, .92f, .75f, enabled ? .22f : .08f), w);
            });
            return enabled && Clicked(r);
        }
        public static bool Btn(Rect r, string s, bool enabled = true)
        {
            bool hit = Face(r, enabled); Label(r, s, Label16, enabled ? Text.Color : new Color(.55f, .52f, .47f)); if (Keys != null && Live) Keys[s] = (r, enabled);
            if (hit) Sound.I.Play(Sfx.Click);
            return hit;
        }
        /// <summary>Für Probeläufe: wo die Knöpfe dieses Bildes stehen und ob sie sich drücken lassen.</summary>
        internal static Dictionary<string, (Rect At, bool On)> Keys;
        public static bool SlotBtn(Rect r, bool enabled = true, bool on = false) => Face(r, enabled, on);
        /// <summary>Reiter; der offene ist eingerastet.</summary>
        public static bool Tab(Rect r, string s, bool on) { bool hit = Face(r, true, on) && !on; if (hit) Sound.I.Play(Sfx.Click); Label(r, s, Middle, on ? Colors.White : Text.Color); return hit; }
        public static float TabText(string s) => Width(s, Middle);
        /// <summary>Reihe von Knöpfen, von denen immer einer eingerastet ist.</summary>
        public static int Choice(Rect r, string[] options, int v)
        {
            float w = (r.width + 4) / options.Length; for (int i = 0; i < options.Length; i++) { var b = new Rect(r.x + i * w, r.y, w - 4, r.height); if (Face(b, true, i == v) && i != v) { v = i; Sound.I.Play(Sfx.Click); } Label(b, options[i], Middle, i == v ? Colors.White : Text.Color); }
            return v;
        }
        /// <summary>Gesicht, das von bekümmert (0) bis vergnügt (1) schaut.</summary>
        public static void Face_(Vector2 center, float radius, float mood, Color c)
        {
            var o = center * Scale; float r = radius * Scale, smile = (mood - .5f) * 1.5f;
            cmds.Add(k =>
            {
                var ink = new Color(.14f, .09f, .06f); k.DrawCircle(o, r * 1.12f, ink); k.DrawCircle(o, r, c); foreach (int q in new[] { -1, 1 }) k.DrawCircle(o + new Vector2(q * r * .36f, -r * .22f), r * .13f, ink);
                var mouth = new Vector2[9]; for (int i = 0; i < 9; i++) { float u = i / 4f - 1; mouth[i] = o + new Vector2(u * r * .5f, r * (.4f + .32f * smile * (1 - u * u) - .16f * smile)); } k.DrawPolyline(mouth, ink, Mathf.Max(1, r * .15f), true);
            });
        }
        /// <summary>Kopf und Schultern als Zeichen für Leute.</summary>
        public static void Folk(Vector2 center, float size, Color c)
        {
            var o = center * Scale; float s = size * Scale; cmds.Add(k =>
            {
                k.DrawCircle(o + new Vector2(0, -s * .25f), s * .235f, c, true, -1, true); var p = new Vector2[15]; for (int i = 0; i < 13; i++) { float a = Mathf.Pi * i / 12; p[i] = o + new Vector2(-Mathf.Cos(a) * s * .42f, s * .5f - Mathf.Sin(a) * s * .44f); }
                p[13] = o + new Vector2(s * .42f, s * .52f); p[14] = o + new Vector2(-s * .42f, s * .52f); k.DrawColoredPolygon(p, c);
            });
        }
        /// <summary>Kleine Fahne, deren Mast auf diesem Punkt steht.</summary>
        public static void Pennon(Vector2 foot, float size, Color c)
        {
            var o = foot * Scale; float s = size * Scale; cmds.Add(k =>
            {
                var ink = new Color(.08f, .07f, .06f); Vector2 P(float x, float y) => o + new Vector2(x, -y) * s; k.DrawColoredPolygon(new[] { P(-.12f, -.06f), P(.12f, -.06f), P(.12f, .4f), P(.92f, .62f), P(.12f, 1.12f), P(-.12f, 1.12f) }, ink);
                k.DrawLine(P(0, 0), P(0, 1.04f), new Color(.95f, .92f, .84f), Mathf.Max(1, s * .1f)); k.DrawColoredPolygon(new[] { P(.09f, .5f), P(.74f, .67f), P(.09f, 1.02f) }, c);
            });
        }
        /// <summary>Runder Pfeil: im Uhrzeigersinn oder dagegen.</summary>
        public static void Swirl(Vector2 center, float size, bool clockwise, Color c)
        {
            var o = center * Scale; float s = size * Scale; int q = clockwise ? 1 : -1; cmds.Add(k =>
            {
                // Bogen von unten über oben; an seinem Ende die Spitze
                Vector2 P(float deg, float r) { float a = Mathf.DegToRad(deg); return o + new Vector2(q * Mathf.Sin(a), -Mathf.Cos(a)) * r * s; } var arc = new Vector2[19]; for (int i = 0; i < arc.Length; i++) arc[i] = P(-150 + 240f * i / (arc.Length - 1), .78f);
                k.DrawPolyline(arc, c, Mathf.Max(1.5f, s * .24f), true); k.DrawColoredPolygon(new[] { P(86, .32f), P(86, 1.24f), P(136, .84f) }, c);
            });
        }
        /// <summary>Scheibe mit Buchstaben und kleiner Spitze in diese Richtung (Bildschirmgrad, 0 = oben).</summary>
        public static void Badge(Vector2 center, float radius, string letter, float deg, Color face, Color ink)
        {
            var o = center * Scale; float r = radius * Scale, a = Mathf.DegToRad(deg); cmds.Add(k =>
            {
                Vector2 P(float t, float l) => o + new Vector2(Mathf.Sin(a + t), -Mathf.Cos(a + t)) * r * l; var rim = new Color(.05f, .035f, .025f); k.DrawColoredPolygon(new[] { P(-.62f, 1.12f), P(0, 1.95f), P(.62f, 1.12f) }, rim); k.DrawCircle(o, r * 1.16f, rim, true, -1, true); k.DrawColoredPolygon(new[] { P(-.5f, .96f), P(0, 1.68f), P(.5f, .96f) }, face); k.DrawCircle(o, r, face, true, -1, true);
            });
            Label(new Rect(center.X - radius * 2, center.Y - radius * 1.5f, radius * 4, radius * 3), letter, Badge_, ink);
        }
        /// <summary>Schild „Hier fehlt jemand“: helle Scheibe mit Spitze nach unten, darin ein Mensch oder ein Bild, dazu ein rotes Ausrufezeichen.</summary>
        public static void Vacancy(Vector2 center, float radius, Texture2D what, bool lit)
        {
            var o = center * Scale; float r = radius * Scale; if (r < 1) return; cmds.Add(k =>
            {
                Vector2 P(float x, float y) => o + new Vector2(x, y) * r; var ink = new Color(.13f, .07f, .03f); var ring = lit ? new Color(1, .86f, .3f) : new Color(.96f, .47f, .1f);
                k.DrawCircle(P(.06f, .16f), r * 1.2f, new Color(0, 0, 0, .3f), true, -1, true); k.DrawColoredPolygon(new[] { P(-.62f, .98f), P(.62f, .98f), P(0, 1.95f) }, ink); k.DrawCircle(o, r * 1.17f, ink, true, -1, true); k.DrawColoredPolygon(new[] { P(-.44f, .9f), P(.44f, .9f), P(0, 1.66f) }, ring); k.DrawCircle(o, r * 1.05f, ring, true, -1, true); k.DrawCircle(o, r * .84f, new Color(1, .95f, .82f), true, -1, true);
                if (what != null) { k.DrawTextureRect(what, new Rect2(P(-.72f, -.72f), Vector2.One * r * 1.44f), false); return; }
                var c = new Color(.36f, .24f, .14f); k.DrawCircle(P(-.1f, -.26f), r * .27f, c, true, -1, true); var p = new Vector2[13]; for (int i = 0; i < 13; i++) { float a = Mathf.Pi * i / 12; p[i] = P(-.1f - Mathf.Cos(a) * .48f, .52f - Mathf.Sin(a) * .48f); } k.DrawColoredPolygon(p, c);
            });
            cmds.Add(k =>
            {
                var q = o + new Vector2(.72f, -.72f) * r; float s = r * .5f; k.DrawCircle(q, s * 1.2f, new Color(.13f, .07f, .03f), true, -1, true); k.DrawCircle(q, s, new Color(.86f, .16f, .1f), true, -1, true); k.DrawRect(new Rect2(q + new Vector2(-s * .17f, -s * .66f), new Vector2(s * .34f, s * .8f)), Colors.White); k.DrawRect(new Rect2(q + new Vector2(-s * .17f, s * .32f), new Vector2(s * .34f, s * .32f)), Colors.White);
            });
        }
        /// <summary>Kleiner Schild: Diese Einheit hält ihre Stellung.</summary>
        public static void Shield(Vector2 center, float radius, Color c)
        {
            var o = center * Scale; float r = radius * Scale; if (r < 1) return; cmds.Add(k =>
            {
                Vector2[] Form(float q) { var p = new List<Vector2> { o + new Vector2(-.82f, -.86f) * r * q, o + new Vector2(0, -1.02f) * r * q, o + new Vector2(.82f, -.86f) * r * q }; for (int i = 0; i <= 8; i++) { float t = i / 8f; p.Add(o + new Vector2(.82f * Mathf.Cos(t * Mathf.Pi * .5f), .02f + 1.02f * Mathf.Sin(t * Mathf.Pi * .5f)) * r * q); } for (int i = 7; i >= 0; i--) { float t = i / 8f; p.Add(o + new Vector2(-.82f * Mathf.Cos(t * Mathf.Pi * .5f), .02f + 1.02f * Mathf.Sin(t * Mathf.Pi * .5f)) * r * q); } return p.ToArray(); }
                k.DrawColoredPolygon(Form(1.24f), new Color(.08f, .06f, .04f)); k.DrawColoredPolygon(Form(1), c); var line = c.Lerp(new Color(.1f, .06f, .03f), .55f); float w = Mathf.Max(1, r * .2f); k.DrawLine(o + new Vector2(0, -.92f) * r, o + new Vector2(0, .92f) * r, line, w); k.DrawLine(o + new Vector2(-.8f, -.22f) * r, o + new Vector2(.8f, -.22f) * r, line, w);
            });
        }
        /// <summary>Kleines Auge: Diese Einheit bewacht ein Gebiet.</summary>
        public static void Eye(Vector2 center, float radius, Color c)
        {
            var o = center * Scale; float r = radius * Scale; if (r < 1) return; cmds.Add(k =>
            {
                Vector2[] Form(float w, float h) { var p = new Vector2[20]; for (int i = 0; i < 20; i++) { float a = Mathf.Tau * i / 20, x = Mathf.Cos(a); p[i] = o + new Vector2(x * w, Mathf.Sin(a) * h * (.55f + .45f * (1 - x * x))) * r; } return p; }
                var ink = new Color(.08f, .06f, .04f); k.DrawColoredPolygon(Form(1.34f, 1), ink); k.DrawColoredPolygon(Form(1.1f, .74f), c); k.DrawCircle(o, r * .46f, ink, true, -1, true); k.DrawCircle(o + new Vector2(-.14f, -.16f) * r, r * .14f, Colors.White, true, -1, true);
            });
        }
        public static void Circle(Vector2 center, float radius, float width, Color c) { var o = center * Scale; float r = radius * Scale, w = Mathf.Max(1, width * Scale); if (r > 1) cmds.Add(k => k.DrawArc(o, r, 0, Mathf.Tau, 40, c, w, true)); }
        /// <summary>Silbermünze mit Rand und Glanzlicht.</summary>
        public static void Coin(Vector2 center, float radius, float a = 1) { var o = center * Scale; float r = radius * Scale; cmds.Add(k => { k.DrawCircle(o, r * 1.15f, new Color(.1f, .09f, .1f, .8f * a)); k.DrawCircle(o, r, new Color(.74f, .78f, .84f, a)); k.DrawArc(o, r * .72f, 0, Mathf.Tau, 20, new Color(.5f, .54f, .62f, a), Mathf.Max(1, r * .16f), true); k.DrawCircle(o + new Vector2(-r * .3f, -r * .3f), r * .24f, new Color(1, 1, 1, .85f * a)); }); }
        public static void Arrow(Vector2 center, float size, bool up, Color c) { var o = center * Scale; float s = size * Scale * (up ? 1 : -1); cmds.Add(k => k.DrawColoredPolygon(new[] { o + new Vector2(-s, s * .6f), o + new Vector2(0, -s * .8f), o + new Vector2(s, s * .6f) }, c)); }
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
        /// <summary>Auswahlknopf: Linksklick weiter, Rechtsklick zurück.</summary>
        public static int Next(Rect r, string[] options, int v, bool enabled = true)
        {
            int n = options.Length; if (Btn(r, options[Mathf.Clamp(v, 0, n - 1)], enabled)) return (v + 1) % n;
            return enabled && Live && In.Down(MouseButton.Right) && r.Contains(Mouse) ? (v + n - 1) % n : v;
        }

        /// <summary>Langes Wort in einem Rahmen, nur zum Ansehen; was nicht hineinpasst, wird in der Mitte ausgelassen.</summary>
        public static void Shown(Rect r, string s)
        {
            Frame(r, new Color(.07f, .07f, .07f), Line); int n = s.Length; string t = s; while (n > 8 && Width(t, Entry) > r.width - 20) { n--; t = s.Substring(0, n - n / 3) + " … " + s.Substring(s.Length - n / 3); } Label(new Rect(r.x + 8, r.y, r.width, r.height), t, Entry, Colors.White);
        }
        /// <summary>Häkchen.</summary>
        public static void Tick(Vector2 at, float size, Color c) { var p = at * Scale; float s = size * Scale; cmds.Add(k => k.DrawPolyline(new[] { p + new Vector2(-s, 0), p + new Vector2(-s * .25f, s * .8f), p + new Vector2(s, -s * .8f) }, c, Mathf.Max(1.5f, 2.2f * Scale), true)); }

        static bool marked;
        public static void Focus(string id) { focus = id; marked = false; }
        public static void Unfocus() => focus = null;
        /// <summary>Einzeiliges Eingabefeld; Strg+V fügt ein, Strg+A markiert alles. mark: Anklicken markiert den ganzen Inhalt, Tippen ersetzt ihn. enter meldet die Eingabetaste.</summary>
        public static string TextField(Rect r, string id, string s, int max, out bool enter, bool mark = false)
        {
            enter = false;
            if (Live && In.Down(MouseButton.Left) && r.Contains(Mouse)) { focus = id; marked = mark && focusBefore != id; }
            bool on = focus == id && Live;
            if (on)
                foreach (var (key, text) in In.Typed)
                {
                    bool alt = Input.IsKeyPressed(Key.Alt), back = key == Key.Backspace;
                    if (key == Key.Enter || key == Key.KpEnter) { enter = true; continue; }
                    if (key == Key.A && In.Ctrl && !alt) { marked = true; continue; }
                    string add = back ? "" : key == Key.V && In.Ctrl && !alt ? DisplayServer.ClipboardGet().Replace("\n", " ").Replace("\r", "") : !In.Ctrl || alt ? text : "";
                    if (marked && (back || add != "")) s = "";
                    else if (back && s.Length > 0) s = s.Substring(0, s.Length - (s.Length > 1 && char.IsLowSurrogate(s[^1]) ? 2 : 1));
                    if (back || add != "" || key == Key.Left || key == Key.Right || key == Key.Home || key == Key.End) marked = false;
                    s += add;
                }
            if (s.Length > max) s = s.Substring(0, max);
            Frame(r, new Color(.07f, .07f, .07f), on ? Gold : Line);
            string shown = s; while (shown.Length > 1 && font.GetStringSize(shown, HorizontalAlignment.Left, -1, Px(Entry)).X > (r.width - 22) * Scale) shown = shown.Substring(1);
            bool all = on && marked && shown != ""; if (all) Fill_(new Rect(r.x + 6, r.y + 5, font.GetStringSize(shown, HorizontalAlignment.Left, -1, Px(Entry)).X / Scale + 4, r.height - 10), new Color(.55f, .42f, .16f, .75f));
            Label(new Rect(r.x + 8, r.y, r.width, r.height), shown + (on && !all && blink % 60 < 32 ? "|" : ""), Entry, Colors.White);
            return s;
        }
    }
}
