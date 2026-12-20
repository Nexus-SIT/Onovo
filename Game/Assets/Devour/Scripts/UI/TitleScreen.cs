using UnityEngine;

namespace Devour
{
    /// <summary>Title card plus the prologue told as typed text over the living ASCII world.</summary>
    public class TitleScreen : MonoBehaviour
    {
        public bool Open { get; private set; } = true;
        int page;
        float pageStart;

        const string Logo =
@"  ____   _____ __     __  ___   _   _  ____
 |  _ \ | ____|\ \   / / / _ \ | | | ||  _ \
 | | | ||  _|   \ \ / / | | | || | | || |_) |
 | |_| || |___   \ V /  | |_| || |_| ||  _ <
 |____/ |_____|   \_/    \___/  \___/ |_| \_\";

        static readonly string[] Prologue =
        {
            "Hollowmere was a village of ninety souls, rice and millet, at the edge of the kingdom of Solgaard.",
            "Three nights ago the royal Sunguard came with an oracle in white.\n\"This village harbors the Cursed. By decree of the King, it shall be cleansed.\"\nNo one was spared. Not even the children.",
            "You watched your father fall. You watched your mother fall.\nA captain's blade went through you, and you were left to bleed into the soil you farmed.",
            "At the brink of death, a man in grey knelt beside you.\n\"Do you want to survive? Do you want revenge?\"\n\"I want to kill those damn royals.\"\nHe smiled. And something cold poured into the wound.",
            "Now there is a voice in your head that never sleeps.\nDevour. Kill it. Eat it.\nEverything you eat, you become.\nOnly the rain, Iune's weeping, makes the hunger falter.",
        };

        public static TitleScreen Create() => new GameObject("TitleScreen").AddComponent<TitleScreen>();

        void Start()
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (PlayerController.Instance != null) PlayerController.Instance.InputLocked = true;
        }

        /// <summary>Used by capture mode: skip the title and prologue.</summary>
        public void ForceClose()
        {
            Open = false;
            if (PlayerController.Instance != null) PlayerController.Instance.InputLocked = false;
        }

        void Next()
        {
            page++;
            pageStart = Time.unscaledTime;
            if (page > Prologue.Length)
            {
                Open = false;
                if (PlayerController.Instance != null) PlayerController.Instance.InputLocked = false;
                if (!PlayerPrefs.HasKey("devour.appearance")) GameBootstrap.Instance.Creator.Show();
                else { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
                Hud.Toast("Hunt the monsters of the valley. Bring them down, then hold E to DEVOUR them.", new Color(0.85f, 0.85f, 0.8f), 7f);
            }
        }

        void Update()
        {
            if (!Open) return;
            if (GameInput.Down(GameInput.Key.Space) || GameInput.Down(GameInput.Key.E)) Next();
            if (GameInput.Pause) { page = Prologue.Length; Next(); }
        }

        void OnGUI()
        {
            if (!Open) return;
            float s = AsciiUI.Scale;
            GUI.color = new Color(1, 1, 1, 1);
            if (page == 0)
            {
                var logo = AsciiUI.Label(22, TextAnchor.MiddleCenter);
                logo.font = AsciiUI.MonoBold;
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 2f);
                AsciiUI.Shadowed(new Rect(0, Screen.height * 0.22f, Screen.width, 200 * s), AsciiUI.C(Logo, new Color(0.65f * pulse, 0.2f * pulse, 1f * pulse)), logo);
                AsciiUI.Shadowed(new Rect(0, Screen.height * 0.22f + 200 * s, Screen.width, 40 * s), AsciiUI.C("everything you eat, you become", new Color(0.7f, 0.7f, 0.75f)), AsciiUI.Label(20, TextAnchor.MiddleCenter));
                if (GUI.Button(new Rect(Screen.width * 0.5f - 160 * s, Screen.height * 0.65f, 320 * s, 50 * s), "[ BEGIN ]", AsciiUI.Button(22))) Next();
                AsciiUI.Shadowed(new Rect(0, Screen.height * 0.65f + 60 * s, Screen.width, 30 * s), AsciiUI.C("space: continue    esc: skip prologue", new Color(0.45f, 0.45f, 0.5f)), AsciiUI.Label(14, TextAnchor.MiddleCenter));
                return;
            }
            string text = Prologue[page - 1];
            int shown = Mathf.Min(text.Length, Mathf.CeilToInt((Time.unscaledTime - pageStart) * 45f));
            var box = new Rect(Screen.width * 0.15f, Screen.height * 0.3f, Screen.width * 0.7f, Screen.height * 0.4f);
            GUI.Box(box, "", AsciiUI.Box);
            var st = AsciiUI.Label(24, TextAnchor.MiddleCenter, true);
            st.font = AsciiUI.Mono;
            GUI.Label(new Rect(box.x + 30 * s, box.y + 20 * s, box.width - 60 * s, box.height - 40 * s), text.Substring(0, shown), st);
            if (GUI.Button(new Rect(box.xMax - 200 * s, box.yMax + 10 * s, 200 * s, 40 * s), "[ NEXT ]", AsciiUI.Button(18))) Next();
        }
    }

    /// <summary>Story beats triggered by progression (see docs/STORY_BIBLE.md).</summary>
    public static class StoryEvents
    {
        public static void GrandmasterVision()
        {
            Hud.Toast("ABYSS ECHO awakens. You can feel things that carry the same darkness as you.", AsciiMaterials.Palette.Abyss, 7f);
            Hud.Toast("A vision: twelve crowned silhouettes kneel before a faceless master. THE TWELVE HOLLOW CROWNS.", new Color(0.9f, 0.85f, 0.95f), 9f);
            InnerVoice.Say("twelve... eat all twelve...", 3f);
            if (AsciiPostFX.Instance != null) AsciiPostFX.Instance.Hunger(1f);
        }
    }
}
