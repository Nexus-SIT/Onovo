using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Devour.EditorTools
{
    /// <summary>
    /// Import rules for the Quaternius CC0 kits:
    ///  - characters and the Universal Animation Library are Humanoid, so every clip retargets onto every body;
    ///  - clips are renamed "Armature|...|Sword_Regular_A" -> "Sword_Regular_A", *_Loop / idles loop,
    ///    root motion is baked into the pose (the in-place versions are used);
    ///  - each character mesh gets its bind-pose position (uv2) and normal (uv3) baked in, so the ASCII
    ///    glyph grid is fixed to the cloth and does not swim while the body animates.
    /// </summary>
    public class CharacterImport : AssetPostprocessor
    {
        static bool IsCharacter(string p) => p.Contains("/Devour/Resources/Characters/") && p.EndsWith(".fbx");
        static bool IsAnimLib(string p) => p.Contains("/Devour/Art/Animations/") && p.EndsWith(".fbx");

        void OnPreprocessModel()
        {
            if (!IsCharacter(assetPath) && !IsAnimLib(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.optimizeGameObjects = false;
            mi.isReadable = false;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            if (IsCharacter(assetPath))
            {
                mi.importAnimation = false;
                mi.meshCompression = ModelImporterMeshCompression.Off;
            }
            else
            {
                mi.importAnimation = true;
                mi.animationCompression = ModelImporterAnimationCompression.Optimal;
            }
        }

        void OnPreprocessAnimation()
        {
            if (!IsAnimLib(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            var outClips = new List<ModelImporterClipAnimation>();
            foreach (var c in clips)
            {
                string n = c.takeName.Split('|').Last();
                if (n == "A_TPose") continue;
                c.name = n;
                bool loop = n.Contains("Loop") || n == "Sword_Idle" || n == "Idle_Loop";
                c.loopTime = loop;
                c.loopPose = loop;
                c.lockRootRotation = true;
                c.lockRootHeightY = !(n.StartsWith("Jump") || n.StartsWith("NinjaJump") || n.StartsWith("Death") || n == "LayToIdle" || n.StartsWith("Roll") || n == "Hit_Knockback");
                c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = true;
                c.keepOriginalPositionY = true;
                c.keepOriginalPositionXZ = true;
                outClips.Add(c);
            }
            mi.clipAnimations = outClips.ToArray();
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!IsCharacter(assetPath)) return;
            var seen = new HashSet<Mesh>();
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                Bake(smr.sharedMesh, seen);
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                Bake(mf.sharedMesh, seen);
        }

        static void Bake(Mesh m, HashSet<Mesh> seen)
        {
            if (m == null || !seen.Add(m)) return;
            var v = m.vertices;
            var n = m.normals;
            m.SetUVs(2, new List<Vector3>(v));
            m.SetUVs(3, new List<Vector3>(n));
        }
    }
}
