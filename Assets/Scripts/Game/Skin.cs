using UnityEngine;

namespace Grenzmark.Game
{
    /// <summary>Aussehen der Oberfläche; virtuelle Höhe 900 Punkte, damit alles mit der Auflösung wächst.</summary>
    static class Ui
    {
        public static GUIStyle Text, Small, Center, Title, Head, Button, Slot, Field, Panel, Bar, Right, Slot2, CenterHead, Big;
        static Texture2D panel, button, hover, active, field, bar, white;
        public static float Scale => Screen.height / 900f * Options.UiScale;
        public static float W => Screen.width / Scale;
        public static float H => Screen.height / Scale;
        public static readonly Color Gold = new Color(.95f, .8f, .5f);
        static Texture2D Tex(Color fill, Color border)
        {
            var t = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) t.SetPixel(x, y, x == 0 || y == 0 || x == 7 || y == 7 ? border : fill);
            t.Apply(); return t;
        }
        static GUIStyle Make(int size, TextAnchor a, Color c, Texture2D bg = null)
        {
            var s = new GUIStyle { fontSize = size, alignment = a, wordWrap = true, border = new RectOffset(2, 2, 2, 2), font = GUI.skin.font };
            s.normal.textColor = c; s.normal.background = bg; return s;
        }
        /// <summary>Am Anfang jedes OnGUI aufrufen.</summary>
        public static void Begin()
        {
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            if (Text != null && panel != null) return;
            var ink = new Color(.93f, .9f, .82f); var line = new Color(.45f, .38f, .26f);
            panel = Tex(new Color(.13f, .12f, .11f, .93f), line); button = Tex(new Color(.25f, .22f, .18f), line); hover = Tex(new Color(.36f, .31f, .23f), Gold); active = Tex(new Color(.17f, .35f, .33f), Gold);
            field = Tex(new Color(.07f, .07f, .07f), line); bar = Tex(new Color(.13f, .12f, .11f, .93f), new Color(.13f, .12f, .11f, .93f)); white = Texture2D.whiteTexture;
            Text = Make(15, TextAnchor.UpperLeft, ink); Small = Make(12, TextAnchor.UpperLeft, new Color(.75f, .72f, .65f)); Center = Make(15, TextAnchor.MiddleCenter, ink); Right = Make(15, TextAnchor.MiddleRight, ink);
            Title = Make(64, TextAnchor.MiddleCenter, Gold); Title.fontStyle = FontStyle.Bold; Head = Make(22, TextAnchor.MiddleLeft, Gold); Head.fontStyle = FontStyle.Bold;
            Button = Make(16, TextAnchor.MiddleCenter, ink, button); Button.hover.background = hover; Button.hover.textColor = Color.white; Button.active.background = active; Button.active.textColor = Color.white; Button.padding = new RectOffset(6, 6, 3, 3);
            Slot = new GUIStyle(Button) { fontSize = 11, alignment = TextAnchor.LowerCenter };
            Slot2 = Make(11, TextAnchor.MiddleCenter, ink); CenterHead = new GUIStyle(Head) { alignment = TextAnchor.MiddleCenter }; Big = new GUIStyle(Title) { fontSize = 44 };
            Field = Make(16, TextAnchor.MiddleLeft, Color.white, field); Field.padding = new RectOffset(8, 8, 4, 4); Field.wordWrap = false; Field.focused.background = field; Field.focused.textColor = Color.white;
            Panel = Make(15, TextAnchor.UpperLeft, ink, panel); Bar = Make(15, TextAnchor.MiddleLeft, ink, bar);
        }
        public static void Rect(Rect r, Color c) { var o = GUI.color; GUI.color = c * new Color(1, 1, 1, o.a); GUI.DrawTexture(r, white); GUI.color = o; }
        public static void Shadow(Rect r, string s, GUIStyle st, Color c)
        {
            var o = GUI.color; GUI.color = new Color(0, 0, 0, .8f); GUI.Label(new Rect(r.x + 1, r.y + 1, r.width, r.height), s, st); GUI.color = c; GUI.Label(r, s, st); GUI.color = o;
        }
        public static bool Btn(Rect r, string s, bool enabled = true)
        {
            bool o = GUI.enabled; GUI.enabled = o && enabled; bool hit = GUI.Button(r, s, Button); GUI.enabled = o;
            if (hit) Sound.I.Play(Sfx.Click);
            return hit;
        }
        public static float Slider(Rect r, string label, float v, float min, float max)
        {
            GUI.Label(new Rect(r.x, r.y, 210, r.height), label, Text);
            return GUI.HorizontalSlider(new Rect(r.x + 215, r.y + 5, r.width - 215, r.height), v, min, max);
        }
        public static bool Toggle(Rect r, string label, bool v) => Btn(r, label + ": " + (v ? "an" : "aus")) ? !v : v;
        /// <summary>Knopf, der reihum durch Möglichkeiten schaltet.</summary>
        public static int Next(Rect r, string[] options, int v, bool enabled = true) => Btn(r, options[Mathf.Clamp(v, 0, options.Length - 1)], enabled) ? (v + 1) % options.Length : v;
        public static Vector2 Mouse => new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) / Scale;
    }
}
