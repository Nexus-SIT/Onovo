using UnityEngine;

namespace Devour
{
    /// <summary>
    /// Hold E over a downed enemy to devour it: glyphs pour out of the body into Kaen; he gains
    /// essence (rank), the creature's power and its knowledge. Rain ("Iune's weeping") triples the
    /// channel time and gives a 30% chance that the hunger recoils and the devour fails.
    /// </summary>
    public class DevourSystem : MonoBehaviour
    {
        public static DevourSystem Instance { get; private set; }
        public EnemyAI Target { get; private set; }
        public float Progress { get; private set; }
        public float ChannelTime => 1.3f * (Raining ? 3f : 1f);
        static bool Raining => WeatherSystem.Instance != null && WeatherSystem.Instance.IsRaining;

        PlayerController player;
        ParticleSystem stream;
        bool channeling;

        void Awake()
        {
            Instance = this;
            player = GetComponent<PlayerController>();
        }

        void Update()
        {
            if (player.Health.IsDead) return;
            Target = EnemyAI.NearestDowned(transform.position, 2.6f);

            bool holding = GameInput.DevourHeld && Target != null && !player.InputLocked;
            if (holding)
            {
                if (!channeling) Begin();
                Progress += Time.deltaTime / ChannelTime;
                Vector3 d = Target.transform.position - transform.position; d.y = 0;
                if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 10f * Time.deltaTime);
                if (stream != null)
                {
                    stream.transform.position = Target.Center;
                    stream.transform.rotation = Quaternion.LookRotation(player.Center - Target.Center);
                    var main = stream.main;
                    main.startSpeed = Vector3.Distance(player.Center, Target.Center) / 0.45f;
                }
                Target.SetDevourProgress(Progress);
                if (AsciiPostFX.Instance != null) AsciiPostFX.Instance.Hunger(0.35f + Progress * 0.4f);
                if (Progress >= 1f) Complete();
            }
            else if (channeling) Cancel();
        }

        void Begin()
        {
            channeling = true;
            Progress = 0;
            player.Body.Play(HumanoidAction.Devour, 999f);
            var color = Raining ? new Color(0.5f, 0.6f, 0.9f) : AsciiMaterials.Palette.Abyss;
            stream = GlyphParticles.Create("DevourStream", null, Target.Center, new GlyphParticles.Spec
            {
                set = GlyphSet.Digits, color = color, rate = Raining ? 25 : 90, lifetime = 0.45f, speed = 6f, size = 0.12f,
                loop = true, world = true, shape = ParticleSystemShapeType.Cone, radius = 0.4f, intensity = 3.5f, maxParticles = 200
            });
            var sh = stream.shape; sh.angle = 8f;
            InnerVoice.Say(Raining ? "the rain... it burns..." : "yes... EAT IT", 1.5f);
        }

        void Cancel()
        {
            channeling = false;
            Progress = 0;
            if (Target != null) Target.SetDevourProgress(0);
            player.Body.Play(HumanoidAction.None, 0);
            if (stream != null) Destroy(stream.gameObject);
        }

        void Complete()
        {
            var t = Target;
            channeling = false;
            Progress = 0;
            player.Body.Play(HumanoidAction.None, 0);
            if (stream != null) Destroy(stream.gameObject);

            if (Raining && Random.value < 0.3f)
            {
                Hud.Toast("Iune's tears burn the hunger away... the devour FAILED", new Color(0.55f, 0.7f, 1f), 3.5f);
                GlyphParticles.Burst(t.Center, new Color(0.55f, 0.7f, 1f), 80, 4f, 0.12f, GlyphSet.Strokes);
                t.Consume(false);
                return;
            }

            var def = t.Def;
            player.Rank.AddEssence(def.essence);
            player.Rank.AddCorruption(def.corruption);
            player.Health.Heal(player.Health.max * 0.25f);
            bool learned = player.Learn(def.grants);
            t.Consume(true);

            GlyphParticles.Burst(player.Center, AsciiMaterials.Palette.Abyss, 90, 3f, 0.12f, GlyphSet.Digits, -0.4f, 1.2f);
            CameraRig.Shake(0.3f);
            Hud.Toast($"DEVOURED: {def.displayName.ToUpper()}   +{def.essence:0} essence   +{def.corruption:0}% corruption", AsciiMaterials.Palette.Abyss, 3.5f);
            if (learned)
            {
                var a = AbilityDef.All[def.grants];
                Hud.Toast($"POWER GAINED  [{a.name.ToUpper()}]  -  {a.description}", a.color, 6f);
            }
            if (!string.IsNullOrEmpty(def.knowledge) && Codex.Learn(def.displayName, def.knowledge))
                Hud.Toast("KNOWLEDGE:  " + def.knowledge, new Color(0.85f, 0.85f, 0.75f), 7f);
            if (Raining) Hud.Toast("(rain: devoured power works at half strength)", new Color(0.55f, 0.7f, 1f), 3f);
        }
    }

    /// <summary>Everything Kaen has learned from what he ate.</summary>
    public static class Codex
    {
        public static readonly System.Collections.Generic.List<string> Entries = new System.Collections.Generic.List<string>();
        static readonly System.Collections.Generic.HashSet<string> known = new System.Collections.Generic.HashSet<string>();
        public static bool Learn(string key, string text)
        {
            if (!known.Add(key)) return false;
            Entries.Add(key.ToUpper() + ": " + text);
            return true;
        }
    }
}
