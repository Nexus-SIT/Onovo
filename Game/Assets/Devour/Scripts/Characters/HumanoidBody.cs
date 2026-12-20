using UnityEngine;

namespace Devour
{
    /// <summary>
    /// What gameplay needs from a humanoid body. Two implementations:
    ///  - AnimatedHumanoid: Quaternius CC0 character + Universal Animation Library clips (default)
    ///  - ProceduralHumanoid: primitive body with procedural animation (fallback if the models are missing)
    /// </summary>
    public abstract class HumanoidBody : MonoBehaviour
    {
        public CharacterAppearance look;
        [HideInInspector] public float speed01;      // 0 idle .. 1 sprint (procedural body)
        [HideInInspector] public float speedMs;      // actual ground speed in m/s (animated body)
        [HideInInspector] public bool grounded = true;
        [HideInInspector] public bool dead;
        [HideInInspector] public float hunger;       // 0..1 hunched, twitching

        public abstract Transform WeaponTip { get; }
        public abstract Transform Chest { get; }
        public abstract HumanoidAction CurrentAction { get; }
        public abstract float ActionProgress { get; }
        public abstract void Play(HumanoidAction a, float duration);
        /// <summary>Play a named Universal Animation Library clip (animated bodies only).</summary>
        public virtual void PlayClip(string clip, float fade = 0.08f, float startTime = 0f, float duration = 0f) { }
        public virtual bool IsAnimated => false;
        public abstract void Flash();
        public abstract void SetDissolve(float v);
        public abstract void Rebuild();

        public static HumanoidBody Create(Transform parent, CharacterAppearance look)
        {
            if (AnimatedHumanoid.Available)
                return AnimatedHumanoid.Create(parent, look);
            return ProceduralHumanoid.Create(parent, look);
        }
    }
}
