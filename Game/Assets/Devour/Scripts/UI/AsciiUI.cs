using UnityEngine;

namespace Devour
{
    /// <summary>Shared IMGUI styling: monospace glyph text on near-black, scaled to screen height.</summary>
    public static class AsciiUI
    {
        static Font mono, monoBold;
        static GUIStyle label, box, button;
        static float lastScale = -1;

        public static float Scale => Mathf.Max(0.75f, Screen.height / 1080f);

        public static Font Mono => mono != null ? mono : (mono = Resources.Load<Font>("Fonts/NotoSansMono-Regular"));
        public static Font MonoBold => monoBold != null ? monoBold : (monoBold = Resources.Load<Font>("Fonts/NotoSansMono-Bold"));

        static void Ensure()
        {
            if (label != null && Mathf.Approximately(lastScale, Scale)) return;
            lastScale = Scale;
            label = new GUIStyle(GUI.skin.label) { font = MonoBold, fontSize = Mathf.RoundToInt(18 * Scale), richText = true, wordWrap = false };
            label.normal.textColor = new Color(0.85f, 0.88f, 0.9f);
            box = new GUIStyle(GUI.skin.box) { font = Mono, fontSize = Mathf.RoundToInt(16 * Scale), richText = true, alignment = TextAnchor.UpperLeft, wordWrap = true };
            box.normal.background = Tex(new Color(0f, 0.01f, 0.02f, 0.82f));
            box.normal.textColor = label.normal.textColor;
            box.padding = new RectOffset(14, 14, 10, 10);
            button = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            button.hover.textColor = new Color(1f, 0.85f, 0.4f);
            button.normal.background = Tex(new Color(0.05f, 0.06f, 0.08f, 0.85f));
            button.hover.background = Tex(new Color(0.12f, 0.1f, 0.06f, 0.95f));
            button.active.textColor = Color.white;
        }

        static Texture2D Tex(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }

        public static GUIStyle Label(int size = 18, TextAnchor align = TextAnchor.UpperLeft, bool wrap = false)
        {
            Ensure();
            var s = new GUIStyle(label) { fontSize = Mathf.RoundToInt(size * Scale), alignment = align, wordWrap = wrap };
            return s;
        }
        public static GUIStyle Box { get { Ensure(); return box; } }
        public static GUIStyle Button(int size = 18) { Ensure(); return new GUIStyle(button) { fontSize = Mathf.RoundToInt(size * Scale) }; }

        /// <summary>[#########.......] style bar.</summary>
        public static string Bar(float frac, int width, char fill = '#', char empty = '.')
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(frac * width), 0, width);
            return "[" + new string(fill, n) + new string(empty, width - n) + "]";
        }

        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
        public static string C(string text, Color c) => $"<color={Hex(c)}>{text}</color>";

        /// <summary>Text with a dark drop shadow (readable over bright glyphs).</summary>
        public static void Shadowed(Rect r, string text, GUIStyle s)
        {
            var plain = System.Text.RegularExpressions.Regex.Replace(text, "<.*?>", "");
            var old = s.normal.textColor;
            var shadow = new GUIStyle(s) { richText = false };
            shadow.normal.textColor = new Color(0, 0, 0, 0.85f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), plain, shadow);
            GUI.Label(r, text, s);
        }
    }
}
