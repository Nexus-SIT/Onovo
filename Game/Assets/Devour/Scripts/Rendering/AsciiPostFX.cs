using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Devour
{
    /// <summary>
    /// Global post stack built at runtime: soft bloom makes every glyph glow, ACES tonemapping,
    /// a gentle vignette and a cool night grade. Also drives the "hunger" distortion when the
    /// inner voice speaks, and the rain grade.
    /// </summary>
    public class AsciiPostFX : MonoBehaviour
    {
        public static AsciiPostFX Instance { get; private set; }
        Volume volume;
        Bloom bloom;
        Vignette vignette;
        ColorAdjustments color;
        ChromaticAberration chroma;
        float hunger, hungerTarget, rain;

        public static AsciiPostFX Create()
        {
            var go = new GameObject("PostFX");
            var fx = go.AddComponent<AsciiPostFX>();
            fx.Build();
            return fx;
        }

        void Build()
        {
            Instance = this;
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;

            bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.55f);
            bloom.intensity.Override(1.35f);
            bloom.scatter.Override(0.72f);
            bloom.highQualityFiltering.Override(false);
            bloom.downscale.Override(BloomDownscaleMode.Quarter);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.32f);
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(Color.black);

            color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.35f);
            color.contrast.Override(18f);
            color.saturation.Override(12f);

            chroma = profile.Add<ChromaticAberration>(true);
            chroma.intensity.Override(0f);
            ApplyQuality();
            QualityTiers.Changed += ApplyQuality;
        }

        void OnDestroy() { QualityTiers.Changed -= ApplyQuality; }

        void ApplyQuality()
        {
            bloom.active = QualityTiers.Current.bloom;
        }

        /// <summary>0..1 spike of the inner voice's hunger (red vignette pulse + aberration).</summary>
        public void Hunger(float amount) { hungerTarget = Mathf.Max(hungerTarget, amount); }
        public void SetRain(float r) { rain = r; }

        void Update()
        {
            hunger = Mathf.MoveTowards(hunger, hungerTarget, Time.unscaledDeltaTime * 3f);
            hungerTarget = Mathf.MoveTowards(hungerTarget, 0, Time.unscaledDeltaTime * 0.8f);
            vignette.color.Override(Color.Lerp(Color.black, new Color(0.5f, 0.0f, 0.05f), hunger));
            vignette.intensity.Override(0.32f + hunger * 0.25f + rain * 0.06f);
            chroma.intensity.Override(hunger * 0.8f);
            color.saturation.Override(12f - rain * 30f);
            color.colorFilter.Override(Color.Lerp(Color.white, new Color(0.75f, 0.85f, 1f), rain));
        }
    }
}
