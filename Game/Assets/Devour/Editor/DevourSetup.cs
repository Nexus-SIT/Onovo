using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Devour.EditorTools
{
    /// <summary>
    /// One-click (or batch-mode) project setup:
    ///   Unity -batchmode -projectPath Game -executeMethod Devour.EditorTools.DevourSetup.Run -quit
    /// </summary>
    public static class DevourSetup
    {
        public const string ScenePath = "Assets/Devour/Scenes/Main.unity";

        [MenuItem("Devour/Setup Project (atlas, URP, scene)")]
        public static void Run()
        {
            ConfigureAtlas();
            ConfigureFonts();
            ConfigureUrp();
            ConfigurePlayer();
            AnimatorBuilder.Build();
            CreateScene();
            KeepRuntimeVariants();
            AssetDatabase.SaveAssets();
            Debug.Log("[Devour] Setup complete.");
        }

        static void ConfigureAtlas()
        {
            const string path = "Assets/Devour/Resources/GlyphAtlas.png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogError("[Devour] atlas missing at " + path); return; }
            ti.textureType = TextureImporterType.SingleChannel;
            var tis = new TextureImporterSettings();
            ti.ReadTextureSettings(tis);
            tis.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
            ti.SetTextureSettings(tis);
            ti.sRGBTexture = false;
            ti.mipmapEnabled = true;            // mips average glyphs to their coverage in the distance
            ti.mipmapFilter = TextureImporterMipFilter.BoxFilter;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 4;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 1024;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.SaveAndReimport();
        }

        static void ConfigureFonts()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Font", new[] { "Assets/Devour/Resources/Fonts" }))
            {
                var fi = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TrueTypeFontImporter;
                if (fi == null) continue;
                fi.fontTextureCase = FontTextureCase.Dynamic;
                fi.SaveAndReimport();
            }
        }

        static void ConfigureUrp()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (urp == null) continue;
                urp.supportsHDR = true;
                urp.msaaSampleCount = 1;
                urp.renderScale = 1f;
                urp.shadowCascadeCount = 1;
                urp.shadowDistance = 45f;
                urp.supportsCameraDepthTexture = false;
                urp.supportsCameraOpaqueTexture = false;
                urp.maxAdditionalLightsCount = 4;
                EditorUtility.SetDirty(urp);
                var so = new SerializedObject(urp);
                SetProp(so, "m_SoftShadowsSupported", false);
                SetProp(so, "m_MainLightShadowmapResolution", 1024);
                SetProp(so, "m_AdditionalLightShadowsSupported", false);
                SetProp(so, "m_AdditionalLightsRenderingMode", 1); // per pixel, few lights
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData"))
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null) continue;
                data.renderingMode = RenderingMode.Forward;  // cheapest path for a handful of lights
                data.depthPrimingMode = DepthPrimingMode.Disabled;
                // SSAO and similar screen-space features are wasted on glyphs: remove them
                foreach (var f in data.rendererFeatures.ToArray())
                {
                    if (f == null) continue;
                    string n = f.GetType().Name;
                    if (n.Contains("AmbientOcclusion") || n.Contains("Decal") || n.Contains("ScreenSpaceShadows"))
                    {
                        data.rendererFeatures.Remove(f);
                        Object.DestroyImmediate(f, true);
                    }
                }
                EditorUtility.SetDirty(data);
            }
        }

        /// <summary>All materials are made at runtime, so tell the build not to strip instancing or fog variants.</summary>
        static void KeepRuntimeVariants()
        {
            var gs = new SerializedObject(UnityEngine.Rendering.GraphicsSettings.GetGraphicsSettings());
            SetProp(gs, "m_InstancingStripping", 2); // keep all
            SetProp(gs, "m_FogStripping", 1);        // custom
            SetProp(gs, "m_FogKeepLinear", true);
            SetProp(gs, "m_FogKeepExp", true);
            SetProp(gs, "m_FogKeepExp2", true);
            gs.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetProp(SerializedObject so, string name, bool v) { var p = so.FindProperty(name); if (p != null) p.boolValue = v; }
        static void SetProp(SerializedObject so, string name, int v) { var p = so.FindProperty(name); if (p != null) p.intValue = v; }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Onovo";
            PlayerSettings.productName = "Devour";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = true;
        }

        static void CreateScene()
        {
            System.IO.Directory.CreateDirectory("Assets/Devour/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var boot = new GameObject("GameBootstrap");
            boot.AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        [MenuItem("Devour/Build Windows Player")]
        public static void BuildWindows()
        {
            BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "../Builds/Windows/Devour.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
        }

        [MenuItem("Devour/Build Linux Player")]
        public static void BuildLinux()
        {
            BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "../Builds/Linux/Devour.x86_64",
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None
            });
        }
    }
}
