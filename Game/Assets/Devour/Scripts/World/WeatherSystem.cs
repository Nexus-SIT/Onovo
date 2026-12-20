using UnityEngine;

namespace Devour
{
    /// <summary>
    /// Rain = "the Weeping of Iune". While it rains, Devour is weakened (see DevourSystem) and
    /// corruption slowly drains. Rain comes and goes on its own; T forces it for testing.
    /// </summary>
    public class WeatherSystem : MonoBehaviour
    {
        public static WeatherSystem Instance { get; private set; }
        /// <summary>0 = clear, 1 = full rain.</summary>
        public float Rain { get; private set; }
        public bool IsRaining => Rain > 0.35f;
        public event System.Action<bool> RainChanged;

        ParticleSystem drops, splashes;
        Light moon;
        float target, nextChange;
        bool lastRaining;

        public static WeatherSystem Create(Light moon)
        {
            var go = new GameObject("Weather");
            var w = go.AddComponent<WeatherSystem>();
            w.moon = moon;
            Instance = w;
            w.nextChange = Time.time + Random.Range(90f, 150f);
            return w;
        }

        void Start()
        {
            drops = GlyphParticles.Create("RainDrops", transform, Vector3.up * 14f, new GlyphParticles.Spec
            {
                set = GlyphSet.Strokes, color = new Color(0.75f, 0.85f, 1f), rate = 0, lifetime = 1.4f, speed = 16f, size = 0.11f,
                gravity = 1.4f, loop = true, world = true, shape = ParticleSystemShapeType.Box, boxSize = new Vector3(40, 40, 1),
                intensity = 2.2f, maxParticles = 1500
            });
            drops.transform.rotation = Quaternion.Euler(90, 0, 0); // emit downward
            var r = drops.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.03f;
            r.lengthScale = 2.2f;
            splashes = GlyphParticles.Create("RainSplash", transform, Vector3.up * 0.2f, new GlyphParticles.Spec
            {
                set = GlyphSet.Classic, color = new Color(0.6f, 0.75f, 0.95f), rate = 0, lifetime = 0.35f, speed = 1f, size = 0.12f,
                gravity = 0.5f, loop = true, world = true, shape = ParticleSystemShapeType.Box, boxSize = new Vector3(30, 0.1f, 30),
                intensity = 1.2f, maxParticles = 300
            });
        }

        public void ToggleForced()
        {

            target = target > 0.5f ? 0f : 1f;
            nextChange = Time.time + 120f;
        }

        void Update()
        {
            if (Time.time > nextChange)
            {

                target = target > 0.5f ? 0f : (Random.value < 0.6f ? 1f : 0f);
                nextChange = Time.time + (target > 0.5f ? Random.Range(45f, 80f) : Random.Range(100f, 180f));
            }
            Rain = Mathf.MoveTowards(Rain, target, Time.deltaTime * 0.25f);

            var cam = Camera.main;
            if (cam != null) transform.position = cam.transform.position + new Vector3(cam.transform.forward.x, 0, cam.transform.forward.z).normalized * 12f;
            if (cam != null) splashes.transform.position = new Vector3(transform.position.x, TerrainBuilder.Height(transform.position.x, transform.position.z) + 0.1f, transform.position.z);

            float budget = QualityTiers.Current.particleBudget / 300f;
            var e = drops.emission; e.rateOverTime = Rain * 900f * Mathf.Max(0.25f, budget);
            var se = splashes.emission; se.rateOverTime = Rain * 160f * Mathf.Max(0.25f, budget);
            if (moon != null) moon.intensity = Mathf.Lerp(0.85f, 0.6f, Rain);
            RenderSettings.fogColor = Color.Lerp(new Color(0.03f, 0.05f, 0.07f), new Color(0.06f, 0.07f, 0.09f), Rain);
            RenderSettings.fogStartDistance = Mathf.Lerp(25f, 8f, Rain);
            Shader.SetGlobalVector("_DevourWindParams", new Vector4(0, 0, 0, Rain * 1.5f));
            AsciiMaterials.SetWetness(Rain);
            if (AsciiPostFX.Instance != null) AsciiPostFX.Instance.SetRain(Rain);

            bool raining = IsRaining;
            if (raining != lastRaining) { lastRaining = raining; RainChanged?.Invoke(raining); }
        }
    }
}
