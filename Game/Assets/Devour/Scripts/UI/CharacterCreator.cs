using System;
using UnityEngine;

namespace Devour
{
    /// <summary>
    /// TAB: live character creator. Every change rebuilds the procedural body instantly while the
    /// camera orbits in front of it. Saved to PlayerPrefs.
    /// </summary>
    public class CharacterCreator : MonoBehaviour
    {
        public bool Open { get; private set; }
        CharacterAppearance edit;
        Vector2 scroll;

        public static CharacterCreator Create() => new GameObject("CharacterCreator").AddComponent<CharacterCreator>();

        public void Show()
        {
            var p = PlayerController.Instance;
            if (p == null) return;
            edit = p.Look.Clone();
            Open = true;
            p.InputLocked = true;
            CameraRig.Instance.CreatorMode = true;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        public void Hide(bool save)
        {
            var p = PlayerController.Instance;
            if (save) { edit.Save(); }
            else p.ApplyAppearance(CharacterAppearance.Load());
            Open = false;
            p.InputLocked = false;
            CameraRig.Instance.CreatorMode = false;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }

        void Apply() { PlayerController.Instance.ApplyAppearance(edit.Clone()); }

        void OnGUI()
        {
            if (!Open) return;
            float s = AsciiUI.Scale;
            var panel = new Rect(30 * s, 30 * s, 560 * s, Screen.height - 60 * s);
            GUI.Box(panel, "", AsciiUI.Box);
            GUILayout.BeginArea(new Rect(panel.x + 20 * s, panel.y + 16 * s, panel.width - 40 * s, panel.height - 32 * s));
            GUILayout.Label(AsciiUI.C("+--------------------------------+\n|   F O R G E   Y O U R S E L F  |\n+--------------------------------+", AsciiMaterials.Palette.Gold), AsciiUI.Label(18));
            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Label("NAME", AsciiUI.Label(15));
            string nn = GUILayout.TextField(edit.name, 16, new GUIStyle(GUI.skin.textField) { font = AsciiUI.MonoBold, fontSize = Mathf.RoundToInt(20 * s) });
            if (nn != edit.name) { edit.name = nn; }

            bool changed = false;
            changed |= Cycle("BODY", ref edit.sex);
            changed |= Cycle("OUTFIT", ref edit.outfit);
            changed |= Cycle("HAIR", ref edit.hair);
            changed |= Toggle("BEARD", ref edit.beard);
            changed |= Cycle("HEADWEAR", ref edit.headwear);
            changed |= Swatch("HAT / HOOD", ref edit.hatColor);
            changed |= Index("SKIN", ref edit.skinTone, CharacterAppearance.SkinTones.Length, CharacterAppearance.SkinTones);
            changed |= Swatch("ROBE", ref edit.cloth);
            changed |= Swatch("ACCENT (sash, scarf)", ref edit.accent);
            changed |= Swatch("HAKAMA", ref edit.pants);
            changed |= Cycle("CLOTH GLYPHS", ref edit.clothGlyphs);
            changed |= Cycle("WEAPON", ref edit.weapon);
            changed |= Toggle("SCARF", ref edit.scarf);
            changed |= Toggle("ARMOR", ref edit.armor);
            changed |= Slider("HEIGHT", ref edit.height, 0.85f, 1.15f);
            changed |= Slider("BUILD", ref edit.build, 0.8f, 1.25f);
            GUILayout.EndScrollView();

            GUILayout.Space(10 * s);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("[ RANDOM ]", AsciiUI.Button(17), GUILayout.Height(40 * s))) { Randomize(); changed = true; }
            if (GUILayout.Button("[ CANCEL ]", AsciiUI.Button(17), GUILayout.Height(40 * s))) { Hide(false); }
            if (GUILayout.Button(AsciiUI.C("[ BEGIN ]", AsciiMaterials.Palette.Gold), AsciiUI.Button(17), GUILayout.Height(40 * s))) { Hide(true); }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            if (changed) Apply();
        }

        bool Row(string label, string value, out int dir)
        {
            dir = 0;
            float s = AsciiUI.Scale;
            GUILayout.Label(label, AsciiUI.Label(15));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", AsciiUI.Button(20), GUILayout.Width(46 * s), GUILayout.Height(34 * s))) dir = -1;
            GUILayout.Label(value, AsciiUI.Label(19, TextAnchor.MiddleCenter), GUILayout.Height(34 * s));
            if (GUILayout.Button(">", AsciiUI.Button(20), GUILayout.Width(46 * s), GUILayout.Height(34 * s))) dir = 1;
            GUILayout.EndHorizontal();
            return dir != 0;
        }

        bool Cycle<T>(string label, ref T value) where T : Enum
        {
            var vals = (T[])Enum.GetValues(typeof(T));
            int i = Array.IndexOf(vals, value);
            if (Row(label, value.ToString().ToUpper(), out int d)) { value = vals[(i + d + vals.Length) % vals.Length]; return true; }
            return false;
        }

        bool Index(string label, ref int value, int count, Color[] colors)
        {
            if (Row(label, AsciiUI.C("########", colors[value]) + $"  {value + 1}/{count}", out int d)) { value = (value + d + count) % count; return true; }
            return false;
        }

        bool Swatch(string label, ref Color c)
        {
            var sw = CharacterAppearance.Swatches;
            int i = 0; float best = 99;
            for (int k = 0; k < sw.Length; k++) { float dd = Vector4.Distance(sw[k], c); if (dd < best) { best = dd; i = k; } }
            if (Row(label, AsciiUI.C("########", c), out int d)) { c = sw[(i + d + sw.Length) % sw.Length]; return true; }
            return false;
        }

        bool Toggle(string label, ref bool v)
        {
            if (Row(label, v ? "YES" : "NO", out _)) { v = !v; return true; }
            return false;
        }

        bool Slider(string label, ref float v, float min, float max)
        {
            GUILayout.Label($"{label}  {v:0.00}", AsciiUI.Label(15));
            float nv = GUILayout.HorizontalSlider(v, min, max);
            if (Mathf.Abs(nv - v) > 0.004f) { v = nv; return true; }
            return false;
        }

        void Randomize()
        {
            var sw = CharacterAppearance.Swatches;
            edit.headwear = (Headwear)UnityEngine.Random.Range(0, 4);
            edit.sex = (Sex)UnityEngine.Random.Range(0, 2);
            edit.outfit = (Outfit)UnityEngine.Random.Range(0, 2);
            edit.hair = (Hair)UnityEngine.Random.Range(0, 4);
            edit.beard = UnityEngine.Random.value < 0.3f;
            edit.skinTone = UnityEngine.Random.Range(0, CharacterAppearance.SkinTones.Length);
            edit.cloth = sw[UnityEngine.Random.Range(0, sw.Length)];
            edit.accent = sw[UnityEngine.Random.Range(0, 7)];
            edit.pants = sw[UnityEngine.Random.Range(7, sw.Length)];
            edit.hatColor = sw[UnityEngine.Random.Range(0, sw.Length)];
            edit.clothGlyphs = (GlyphSet)UnityEngine.Random.Range(0, 4);
            edit.scarf = UnityEngine.Random.value < 0.6f;
            edit.armor = UnityEngine.Random.value < 0.6f;
            edit.height = UnityEngine.Random.Range(0.9f, 1.1f);
            edit.build = UnityEngine.Random.Range(0.85f, 1.15f);
        }
    }
}
