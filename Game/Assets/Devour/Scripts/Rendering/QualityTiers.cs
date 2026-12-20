using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Devour
{
    /// <summary>
    /// Performance presets. The ASCII look is cheap by design (one texture lookup per pixel, no
    /// normal maps, no PBR), so even "Potato" keeps the full art style. Higher tiers add density,
    /// shadows and bloom quality. Auto-detected from the GPU on first launch; F1 cycles.
    /// </summary>
    public class QualityTiers
    {
        public string name;
        public float renderScale;
        public int grassPerChunk;
        public float grassDistance;
        public float viewDistance;
        public bool shadows;
        public float shadowDistance;
        public bool bloom;
        public int particleBudget;
        public int maxAdditionalLights;
        public int targetFps;

        public static readonly QualityTiers[] All =
        {
            new QualityTiers { name = "Potato", renderScale = 0.8f, grassPerChunk = 220, grassDistance = 30, viewDistance = 140, shadows = false, shadowDistance = 0, bloom = true, particleBudget = 40, maxAdditionalLights = 2, targetFps = 30 },
            new QualityTiers { name = "Low", renderScale = 1.0f, grassPerChunk = 350, grassDistance = 45, viewDistance = 190, shadows = true, shadowDistance = 30, bloom = true, particleBudget = 80, maxAdditionalLights = 4, targetFps = 60 },
            new QualityTiers { name = "Medium", renderScale = 1.0f, grassPerChunk = 650, grassDistance = 65, viewDistance = 260, shadows = true, shadowDistance = 45, bloom = true, particleBudget = 160, maxAdditionalLights = 6, targetFps = 60 },
            new QualityTiers { name = "High", renderScale = 1.0f, grassPerChunk = 1100, grassDistance = 90, viewDistance = 340, shadows = true, shadowDistance = 70, bloom = true, particleBudget = 300, maxAdditionalLights = 8, targetFps = 0 },
        };

        static int index = -1;
        public static QualityTiers Current { get { if (index < 0) index = Detect(); return All[index]; } }
        public static int Index => index < 0 ? (index = Detect()) : index;
        public static event System.Action Changed;

        static int Detect()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-devourQuality" && int.TryParse(args[i + 1], out int forced)) return Mathf.Clamp(forced, 0, All.Length - 1);
            if (PlayerPrefs.HasKey("devour.quality")) return Mathf.Clamp(PlayerPrefs.GetInt("devour.quality"), 0, All.Length - 1);
            int vram = SystemInfo.graphicsMemorySize;
            string gpu = SystemInfo.graphicsDeviceName.ToLower();
            if ((gpu.Contains("iris") && gpu.Contains("xe")) || gpu.Contains("radeon 680m") || gpu.Contains("radeon 780m") || gpu.Contains("arc")) return 1; // modern iGPUs: Low
            bool integrated = SystemInfo.graphicsDeviceName.ToLower().Contains("intel") || SystemInfo.graphicsDeviceName.ToLower().Contains("uhd")
                              || SystemInfo.graphicsDeviceName.ToLower().Contains("vega") || vram < 1500;
            if (integrated) return vram < 1000 ? 0 : 1;
            return vram >= 6000 ? 3 : 2;
        }

        public static void Cycle()
        {
            index = (Index + 1) % All.Length;
            PlayerPrefs.SetInt("devour.quality", index);
            Apply();
            Changed?.Invoke();
        }

        public static void Apply()
        {
            var q = Current;
            Application.targetFrameRate = q.targetFps;
            QualitySettings.vSyncCount = q.targetFps == 0 ? 1 : 0;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = q.renderScale;
                urp.shadowDistance = q.shadows ? q.shadowDistance : 0f;
                urp.maxAdditionalLightsCount = q.maxAdditionalLights;
                urp.msaaSampleCount = 1;       // glyphs are already crisp; MSAA is wasted fill-rate
                urp.supportsHDR = true;        // needed for glowing glyph bloom
            }
            var cam = Camera.main;
            if (cam != null) cam.farClipPlane = q.viewDistance;
            RenderSettings.fogEndDistance = q.viewDistance * 0.95f;
        }
    }
}
