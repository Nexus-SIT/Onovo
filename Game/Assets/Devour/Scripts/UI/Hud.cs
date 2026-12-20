using System.Collections.Generic;
using UnityEngine;

namespace Devour
{
    public class Hud : MonoBehaviour
    {
        static Hud inst;
        class Msg { public string text; public Color color; public float until, born; }
        readonly List<Msg> toasts = new List<Msg>();
        string flashText; Color flashColor; float flashUntil;
        float fps, fpsTimer; int frames;
        public bool ShowCodex;

        public static Hud Create() { inst = new GameObject("HUD").AddComponent<Hud>(); return inst; }

        public static void Toast(string text, Color color, float seconds)
        {
            if (inst == null) return;
            inst.toasts.Add(new Msg { text = text, color = color, until = Time.unscaledTime + seconds, born = Time.unscaledTime });
            if (inst.toasts.Count > 5) inst.toasts.RemoveAt(0);
        }

        public static void Flash(string text, Color color) { if (inst == null) return; inst.flashText = text; inst.flashColor = color; inst.flashUntil = Time.unscaledTime + 0.8f; }

        void Update()
        {
            frames++; fpsTimer += Time.unscaledDeltaTime;
            if (fpsTimer >= 0.5f) { fps = frames / fpsTimer; frames = 0; fpsTimer = 0; }
            toasts.RemoveAll(t => Time.unscaledTime > t.until);
        }

        void OnGUI()
        {
            if (GameBootstrap.Instance == null || GameBootstrap.Instance.Creator.Open || GameBootstrap.Instance.Title.Open) return;
            var p = PlayerController.Instance;
            if (p == null) return;
            float s = AsciiUI.Scale;
            var L = AsciiUI.Label(18);
            var small = AsciiUI.Label(15);

            // ---- top-left: name, rank, bars
            var rank = p.Rank;
            float x = 24 * s, y = 16 * s, lh = 30 * s;
            AsciiUI.Shadowed(new Rect(x, y, 900 * s, lh), AsciiUI.C(p.Look.name.ToUpper(), Color.white) + "  ::  " + AsciiUI.C(rank.RankName.ToUpper(), AsciiMaterials.Palette.Gold), L); y += lh * 1.2f;
            AsciiUI.Shadowed(new Rect(x, y, 900 * s, lh), "HP  " + AsciiUI.C(AsciiUI.Bar(p.Health.Fraction, 24), AsciiMaterials.Palette.Blood) + $" {p.Health.current:0}/{p.Health.max:0}", L); y += lh;
            string next = rank.Rank + 1 < RankSystem.Names.Length ? $" {rank.Essence:0}/{rank.NextThreshold:0} > {RankSystem.Names[rank.Rank + 1].ToUpper()}" : " MAX";
            AsciiUI.Shadowed(new Rect(x, y, 900 * s, lh), "ESS " + AsciiUI.C(AsciiUI.Bar(rank.RankProgress, 24, '='), AsciiMaterials.Palette.Gold) + next, L); y += lh;
            AsciiUI.Shadowed(new Rect(x, y, 900 * s, lh), "COR " + AsciiUI.C(AsciiUI.Bar(rank.Corruption / 100f, 24, '!'), AsciiMaterials.Palette.Abyss) + $" {rank.Corruption:0}%", L);

            // ---- top-right: weather, quality, fps
            var weather = WeatherSystem.Instance;
            var right = AsciiUI.Label(16, TextAnchor.UpperRight);
            string w = weather != null && weather.IsRaining
                ? AsciiUI.C("|/|/ IUNE WEEPS : DEVOUR WEAKENED /|/|", new Color(0.55f, 0.7f, 1f))
                : AsciiUI.C("night . clear", new Color(0.6f, 0.65f, 0.7f));
            AsciiUI.Shadowed(new Rect(Screen.width - 724 * s, 20 * s, 700 * s, lh), w, right);
            AsciiUI.Shadowed(new Rect(Screen.width - 724 * s, 20 * s + lh, 700 * s, lh), $"{fps:0} fps  [{QualityTiers.Current.name}]  F1", right);

            // ---- bottom-centre: ability slots (Q R F C)
            string[] keys = { "Q", "R", "F", "C" };
            float slotW = 250 * s, total = slotW * 4;
            float bx = (Screen.width - total) * 0.5f, by = Screen.height - 70 * s;
            for (int i = 0; i < 4; i++)
            {
                string txt;
                if (i < p.Abilities.Count)
                {
                    var a = AbilityDef.All[p.Abilities[i]];
                    float cd = p.CooldownLeft(a.id);
                    txt = $"[{keys[i]}] " + AsciiUI.C(a.name.ToUpper(), cd > 0 ? a.color * 0.45f : a.color) + (cd > 0 ? $" {cd:0.0}" : "");
                }
                else txt = AsciiUI.C($"[{keys[i]}] - - -", new Color(0.35f, 0.35f, 0.4f));
                AsciiUI.Shadowed(new Rect(bx + i * slotW, by, slotW, lh), txt, AsciiUI.Label(16, TextAnchor.MiddleCenter));
            }
            AsciiUI.Shadowed(new Rect(0, by + lh * 1.2f, Screen.width, lh),
                AsciiUI.C("LMB slash   RMB heavy   SHIFT dash/run   SPACE jump   E devour   TAB creator   J codex   T rain", new Color(0.5f, 0.55f, 0.6f)),
                AsciiUI.Label(13, TextAnchor.MiddleCenter));

            // ---- devour prompt
            var dv = DevourSystem.Instance;
            if (dv != null && dv.Target != null)
            {
                var sp = Camera.main.WorldToScreenPoint(dv.Target.Center + Vector3.up * 1.2f);
                if (sp.z > 0)
                {
                    var r = new Rect(sp.x - 300 * s, Screen.height - sp.y - 30 * s, 600 * s, lh * 2);
                    string bar = dv.Progress > 0 ? "\n" + AsciiUI.C(AsciiUI.Bar(dv.Progress, 20, '@', ' '), AsciiMaterials.Palette.Abyss) : "";
                    AsciiUI.Shadowed(r, AsciiUI.C("[E] DEVOUR ", AsciiMaterials.Palette.Abyss) + dv.Target.Def.displayName.ToUpper() + bar, AsciiUI.Label(18, TextAnchor.UpperCenter));
                }
            }

            // ---- ability flash
            if (Time.unscaledTime < flashUntil)
                AsciiUI.Shadowed(new Rect(0, Screen.height * 0.62f, Screen.width, 40 * s), AsciiUI.C(">> " + flashText + " <<", flashColor), AsciiUI.Label(26, TextAnchor.MiddleCenter));

            // ---- toasts (centre-top)
            float ty = Screen.height * 0.16f;
            foreach (var t in toasts)
            {
                float age = Time.unscaledTime - t.born;
                string shown = t.text.Substring(0, Mathf.Min(t.text.Length, Mathf.CeilToInt(age * 90f))); // typewriter
                var st = AsciiUI.Label(18, TextAnchor.UpperCenter, true);
                float hgt = st.CalcHeight(new GUIContent(shown), 1100 * s);
                AsciiUI.Shadowed(new Rect((Screen.width - 1100 * s) * 0.5f, ty, 1100 * s, hgt), AsciiUI.C(shown, t.color), st);
                ty += hgt + 6 * s;
            }

            // ---- codex
            if (ShowCodex)
            {
                var r = new Rect(Screen.width * 0.18f, Screen.height * 0.15f, Screen.width * 0.64f, Screen.height * 0.6f);
                string body = "== CODEX :: what you have devoured ==\n\n" + (Codex.Entries.Count == 0 ? "(nothing yet... the hunger waits)" : string.Join("\n\n", Codex.Entries));
                GUI.Box(r, body, AsciiUI.Box);
            }
        }
    }

    /// <summary>Floating glyph damage numbers.</summary>
    public class DamageNumbers : MonoBehaviour
    {
        static DamageNumbers inst;
        struct N { public Vector3 p; public string t; public float born; }
        readonly List<N> list = new List<N>();
        public static void Show(Vector3 p, float dmg)
        {
            if (inst == null) inst = new GameObject("DamageNumbers").AddComponent<DamageNumbers>();
            inst.list.Add(new N { p = p + Random.insideUnitSphere * 0.3f, t = Mathf.RoundToInt(dmg).ToString(), born = Time.unscaledTime });
            if (inst.list.Count > 30) inst.list.RemoveAt(0);
        }
        void OnGUI()
        {
            var cam = Camera.main; if (cam == null) return;
            var st = AsciiUI.Label(20, TextAnchor.MiddleCenter);
            list.RemoveAll(n => Time.unscaledTime - n.born > 0.9f);
            foreach (var n in list)
            {
                float age = Time.unscaledTime - n.born;
                var sp = cam.WorldToScreenPoint(n.p + Vector3.up * age * 1.2f);
                if (sp.z < 0) continue;
                AsciiUI.Shadowed(new Rect(sp.x - 50, Screen.height - sp.y - 15, 100, 30), AsciiUI.C(n.t, Color.Lerp(Color.white, AsciiMaterials.Palette.Blood, age)), st);
            }
        }
    }

    /// <summary>The voice in his head. Louder and more frequent with corruption and hunger.</summary>
    public class InnerVoice : MonoBehaviour
    {
        static InnerVoice inst;
        static readonly string[] Lines = { "devour...", "kill it", "eat it", "EAT IT", "more...", "you are so hungry", "they burned your mother", "devour everything", "kill them all" };
        string line; float until, nextIdle;
        Vector2 pos;

        public static InnerVoice Create() { inst = new GameObject("InnerVoice").AddComponent<InnerVoice>(); inst.nextIdle = Time.time + 30f; return inst; }
        public static void Say(string text, float seconds)
        {
            if (inst == null) return;
            inst.line = text; inst.until = Time.unscaledTime + seconds;
            inst.pos = new Vector2(Random.Range(0.25f, 0.75f), Random.Range(0.3f, 0.55f));
            if (AsciiPostFX.Instance != null) AsciiPostFX.Instance.Hunger(0.35f);
        }

        void Update()
        {
            var p = PlayerController.Instance;
            if (p == null) return;
            if (Time.time > nextIdle)
            {
                float c = p.Rank.Corruption / 100f;
                Say(Lines[Random.Range(0, Lines.Length)], 1.6f);
                nextIdle = Time.time + Mathf.Lerp(55f, 14f, c) * Random.Range(0.7f, 1.3f);
            }
        }

        void OnGUI()
        {
            if (Time.unscaledTime > until || string.IsNullOrEmpty(line)) return;
            float jitter = 3f * AsciiUI.Scale;
            var st = AsciiUI.Label(28, TextAnchor.MiddleCenter);
            st.font = AsciiUI.Mono;
            float a = Mathf.Clamp01((until - Time.unscaledTime) * 2f);
            var r = new Rect(pos.x * Screen.width - 400 + Random.Range(-jitter, jitter), pos.y * Screen.height + Random.Range(-jitter, jitter), 800, 60);
            GUI.Label(r, AsciiUI.C(line, new Color(0.85f, 0.1f, 0.15f, a)), st);
        }
    }
}
