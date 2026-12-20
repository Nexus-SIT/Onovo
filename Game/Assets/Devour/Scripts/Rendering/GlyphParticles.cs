using UnityEngine;

namespace Devour
{
    /// <summary>Factory for glyph particle systems (every particle is a character from the atlas).</summary>
    public static class GlyphParticles
    {
        public struct Spec
        {
            public GlyphSet set;
            public Color color;
            public float rate, lifetime, speed, size, gravity, intensity;
            public bool burst, loop, world;
            public int burstCount;
            public ParticleSystemShapeType shape;
            public float radius;
            public Vector3 boxSize;
            public float noise;
            public int maxParticles;
            public bool flicker;
        }

        public static ParticleSystem Create(string name, Transform parent, Vector3 localPos, Spec s)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = s.loop;
            main.duration = s.loop ? 1f : Mathf.Max(0.1f, s.lifetime);
            main.startLifetime = new ParticleSystem.MinMaxCurve(s.lifetime * 0.6f, s.lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(s.speed * 0.5f, s.speed);
            main.startSize = new ParticleSystem.MinMaxCurve(s.size * 0.7f, s.size);
            main.startColor = s.color;
            main.gravityModifier = s.gravity;
            main.simulationSpace = s.world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.maxParticles = s.maxParticles > 0 ? s.maxParticles : 400;
            main.playOnAwake = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var em = ps.emission;
            em.rateOverTime = s.burst ? 0 : s.rate;
            if (s.burst) em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)s.burstCount) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = s.shape;
            shape.radius = Mathf.Max(0.01f, s.radius);
            if (s.shape == ParticleSystemShapeType.Box) shape.scale = s.boxSize;

            // pick a random glyph of the chosen set (skip the empty first glyphs)
            var tex = ps.textureSheetAnimation;
            tex.enabled = true;
            tex.mode = ParticleSystemAnimationMode.Grid;
            tex.numTilesX = 16;
            tex.numTilesY = 4;
            tex.animation = ParticleSystemAnimationType.WholeSheet;
            int row = (int)s.set;
            tex.startFrame = new ParticleSystem.MinMaxCurve((row * 16 + 6) / 64f, (row * 16 + 15.9f) / 64f); // normalised over the whole sheet
            tex.frameOverTime = new ParticleSystem.MinMaxCurve(0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.1f), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;

            if (s.noise > 0)
            {
                var n = ps.noise;
                n.enabled = true;
                n.strength = s.noise;
                n.frequency = 0.6f;
                n.quality = ParticleSystemNoiseQuality.Low;
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = AsciiMaterials.Particle(s.intensity > 0 ? s.intensity : 2f);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            ps.Play();
            return ps;
        }

        /// <summary>One-shot burst that destroys itself.</summary>
        public static void Burst(Vector3 pos, Color color, int count, float speed, float size = 0.12f, GlyphSet set = GlyphSet.Classic, float gravity = 0.6f, float life = 0.9f)
        {
            if (count <= 0) return;
            var ps = Create("Burst", null, pos, new Spec
            {
                set = set, color = color, burst = true, burstCount = Mathf.Min(count, QualityTiers.Current.particleBudget),
                lifetime = life, speed = speed, size = size, gravity = gravity, world = true,
                shape = ParticleSystemShapeType.Sphere, radius = 0.2f, intensity = 2.5f, flicker = true
            });
            Object.Destroy(ps.gameObject, life + 0.2f);
        }
    }
}
