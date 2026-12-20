using UnityEngine;

namespace Devour
{
    /// <summary>
    /// The only object in the scene. Builds the whole game at runtime from code: world, player,
    /// camera, post-processing, weather, enemies and UI. No hand-placed assets needed.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance { get; private set; }
        public static bool Paused { get; private set; }
        public WorldBuilder World { get; private set; }
        public CharacterCreator Creator { get; private set; }
        public TitleScreen Title { get; private set; }
        Hud hud;

        void Awake()
        {
            Instance = this;
            QualityTiers.Apply();
            World = WorldBuilder.Build();
            AsciiPostFX.Create();
            WeatherSystem.Create(World.Moon);
            var player = PlayerController.Spawn(World.PlayerSpawn);
            CameraRig.Create(player.transform);
            EnemySpawner.Create(World);
            hud = Hud.Create();
            InnerVoice.Create();
            Creator = CharacterCreator.Create();
            Title = TitleScreen.Create();
            QualityTiers.Apply();
            CaptureMode.TryStart(this);
        }

        void Update()
        {
            if (Title.Open || CaptureMode.Active) return;

            if (GameInput.ToggleCreator)
            {
                if (Creator.Open) Creator.Hide(true); else Creator.Show();
            }
            if (Creator.Open) return;

            if (GameInput.ToggleRain && WeatherSystem.Instance != null)
            {
                WeatherSystem.Instance.ToggleForced();
                Hud.Toast(WeatherSystem.Instance.Rain > 0.5f ? "The rain eases." : "Iune begins to weep...", new Color(0.55f, 0.7f, 1f), 3f);
            }
            if (GameInput.CycleQuality)
            {
                QualityTiers.Cycle();
                Hud.Toast("Quality: " + QualityTiers.Current.name, Color.white, 2f);
            }
            if (GameInput.ToggleCodex) hud.ShowCodex = !hud.ShowCodex;

            if (GameInput.Pause)
            {
                Paused = !Paused;
                Time.timeScale = Paused ? 0f : 1f;
                Cursor.lockState = Paused ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = Paused;
            }
            else if (!Paused && Cursor.lockState != CursorLockMode.Locked && GameInput.AnyClick)
            {
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            }
        }

        void OnGUI()
        {
            if (!Paused) return;
            float s = AsciiUI.Scale;
            AsciiUI.Shadowed(new Rect(0, Screen.height * 0.4f, Screen.width, 60 * s), AsciiUI.C("- - -  P A U S E D  - - -", Color.white), AsciiUI.Label(32, TextAnchor.MiddleCenter));
            if (GUI.Button(new Rect(Screen.width * 0.5f - 140 * s, Screen.height * 0.52f, 280 * s, 44 * s), "[ RESUME ]", AsciiUI.Button(20)))
            {
                Paused = false; Time.timeScale = 1f; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            }
            if (GUI.Button(new Rect(Screen.width * 0.5f - 140 * s, Screen.height * 0.52f + 54 * s, 280 * s, 44 * s), "[ QUIT ]", AsciiUI.Button(20)))
                Application.Quit();
        }
    }
}
