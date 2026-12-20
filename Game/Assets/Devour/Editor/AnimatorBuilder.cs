using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Devour.EditorTools
{
    /// <summary>
    /// Builds Resources/Characters/HeroAnimator.controller from the Universal Animation Library:
    /// one state per clip (code drives them with CrossFade), plus speed-driven locomotion blend trees.
    /// Gait speeds (m/s at which each clip's feet do not slide) were measured in the Godot prototype.
    /// </summary>
    public static class AnimatorBuilder
    {
        public const string ControllerPath = "Assets/Devour/Resources/Characters/HeroAnimator.controller";
        static readonly string[] Libs = { "Assets/Devour/Art/Animations/UAL1_Standard.fbx", "Assets/Devour/Art/Animations/UAL2_Standard.fbx" };

        // per-clip playback speed (from the Godot move table)
        static readonly Dictionary<string, float> Speeds = new Dictionary<string, float>
        {
            { "Sword_Regular_A", 1.15f }, { "Sword_Regular_B", 1.15f }, { "Sword_Regular_C", 1.2f },
            { "Sword_Dash", 1.1f }, { "Sword_Heavy_Combo", 1.0f }, { "Roll", 1.25f }, { "Consume", 1.4f },
        };

        [MenuItem("Devour/Rebuild Animator Controller")]
        public static void Build()
        {
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var lib in Libs)
                foreach (var c in AssetDatabase.LoadAllAssetsAtPath(lib).OfType<AnimationClip>())
                    if (!c.name.StartsWith("__preview")) clips[c.name] = c;
            if (clips.Count == 0) { Debug.LogError("[Devour] no animation clips found"); return; }

            AssetDatabase.DeleteAsset(ControllerPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var sm = ctrl.layers[0].stateMachine;

            AnimationClip C(string n) => clips.TryGetValue(n, out var c) ? c : null;

            void Loco(string name, (string clip, float speed)[] gait)
            {
                var tree = new BlendTree { name = name, blendType = BlendTreeType.Simple1D, blendParameter = "Speed", useAutomaticThresholds = false };
                AssetDatabase.AddObjectToAsset(tree, ctrl);
                foreach (var (clip, speed) in gait)
                    if (C(clip) != null) tree.AddChild(C(clip), speed);
                var st = sm.AddState(name);
                st.motion = tree;
            }

            Loco("Locomotion", new[] { ("Idle_Loop", 0f), ("Walk_Loop", 1.25f), ("Jog_Fwd_Loop", 5.2f), ("Sprint_Loop", 8.2f) });
            Loco("LocomotionArmed", new[] { ("Sword_Idle", 0f), ("Walk_Loop", 1.25f), ("Jog_Fwd_Loop", 5.2f), ("Sprint_Loop", 8.2f) });
            Loco("LocomotionZombie", new[] { ("Zombie_Idle_Loop", 0f), ("Zombie_Walk_Fwd_Loop", 1.4f) });
            sm.defaultState = sm.states.First(s => s.state.name == "LocomotionArmed").state;

            foreach (var kv in clips)
            {
                var st = sm.AddState(kv.Key);
                st.motion = kv.Value;
                st.speed = Speeds.TryGetValue(kv.Key, out var sp) ? sp : 1f;
                st.writeDefaultValues = true;
            }
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Devour] Animator built with {clips.Count} clips: " + string.Join(", ", clips.Keys.OrderBy(k => k)));
        }
    }
}
