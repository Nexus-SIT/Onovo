using System.Collections.Generic;
using UnityEngine;

namespace Devour
{
    public enum AbilityId { None, AcidSpit, BoarCharge, ShadowStep, SunguardLance, TrollSlam }

    public class AbilityDef
    {
        public AbilityId id;
        public string name;
        public string description;
        public float cooldown;
        public Color color;

        public static readonly Dictionary<AbilityId, AbilityDef> All = new Dictionary<AbilityId, AbilityDef>
        {
            { AbilityId.AcidSpit, new AbilityDef { id = AbilityId.AcidSpit, name = "Acid Spit", cooldown = 2.5f, color = new Color(0.5f, 1f, 0.3f),
                description = "Spit a glob of Gloomling acid that burns whatever it hits." } },
            { AbilityId.BoarCharge, new AbilityDef { id = AbilityId.BoarCharge, name = "Thorn Charge", cooldown = 6f, color = new Color(1f, 0.6f, 0.3f),
                description = "Charge forward like a Thornboar, goring everything in the way." } },
            { AbilityId.ShadowStep, new AbilityDef { id = AbilityId.ShadowStep, name = "Shadow Step", cooldown = 5f, color = AsciiMaterials.Palette.Abyss,
                description = "Dissolve into ash glyphs and reappear behind the nearest enemy." } },
            { AbilityId.SunguardLance, new AbilityDef { id = AbilityId.SunguardLance, name = "Sunguard Lance", cooldown = 4f, color = AsciiMaterials.Palette.Gold,
                description = "The royal lance art: a piercing thrust of golden light. Stolen from those who burned your home." } },
            { AbilityId.TrollSlam, new AbilityDef { id = AbilityId.TrollSlam, name = "Grove Slam", cooldown = 9f, color = new Color(0.6f, 0.9f, 0.4f),
                description = "Leap and slam the earth, hurling every enemy nearby." } },
        };
    }

    /// <summary>Simple glyph projectile (acid globs, enemy spit).</summary>
    public class Projectile : MonoBehaviour
    {
        public Vector3 velocity;
        public float damage;
        public bool fromPlayer;
        public float life = 3f;
        public Color color;

        public static Projectile Fire(Vector3 pos, Vector3 vel, float damage, bool fromPlayer, Color color)
        {
            var go = new GameObject("Projectile");
            go.transform.position = pos;
            var p = go.AddComponent<Projectile>();
            p.velocity = vel; p.damage = damage; p.fromPlayer = fromPlayer; p.color = color;
            var b = new MeshBuilder(); b.Ellipsoid(Vector3.zero, Vector3.one * 0.18f, 8, 6);
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh("glob");
            go.AddComponent<MeshRenderer>().sharedMaterial = AsciiMaterials.Surface("proj_" + ColorUtility.ToHtmlStringRGB(color), color, GlyphSet.Digits, 60f, gain: 4f, emission: color * 1.5f);
            GlyphParticles.Create("Trail", go.transform, Vector3.zero, new GlyphParticles.Spec
            {
                set = GlyphSet.Digits, color = color, rate = 30, lifetime = 0.5f, speed = 0.2f, size = 0.1f, loop = true, world = true,
                shape = ParticleSystemShapeType.Sphere, radius = 0.1f, intensity = 2.5f, maxParticles = 30
            });
            return p;
        }

        void Update()
        {
            velocity += Physics.gravity * 0.25f * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            life -= Time.deltaTime;
            Vector3 p = transform.position;
            bool hit = false;
            if (fromPlayer)
            {
                foreach (var e in EnemyAI.Active)
                    if (!e.IsDowned && Vector3.Distance(e.Center, p) < e.Radius + 0.3f) { e.TakeHit(damage, p, 0.6f); hit = true; break; }
            }
            else if (PlayerController.Instance != null && Vector3.Distance(PlayerController.Instance.Center, p) < 0.7f)
            {
                PlayerController.Instance.TakeHit(damage, p); hit = true;
            }
            if (p.y < TerrainBuilder.Height(p.x, p.z)) hit = true;
            if (hit || life <= 0)
            {
                GlyphParticles.Burst(p, color, 25, 3f, 0.12f, GlyphSet.Digits);
                Destroy(gameObject);
            }
        }
    }
}
