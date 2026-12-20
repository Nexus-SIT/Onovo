using System.Collections.Generic;
using UnityEngine;

namespace Devour
{
    public enum GlyphSet { Classic = 0, Strokes = 1, Digits = 2, Foliage = 3 }

    /// <summary>Creates and caches every ASCII material. All colours of the game live here.</summary>
    public static class AsciiMaterials
    {
        static Texture2D atlas;
        static Shader surface, water, particle, sky;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static readonly List<Material> allSurfaces = new List<Material>();

        public static Texture2D Atlas
        {
            get
            {
                if (atlas == null)
                {
                    atlas = Resources.Load<Texture2D>("GlyphAtlas");
                    if (atlas == null) Debug.LogError("[Devour] GlyphAtlas.png missing from Resources.");
                }
                return atlas;
            }
        }

        static Shader Load(ref Shader s, string name)
        {
            if (s == null) s = Shader.Find(name);
            if (s == null) Debug.LogError("[Devour] Shader not found: " + name);
            return s;
        }

        public static Material Surface(string key, Color color, GlyphSet set, float cellsPerMetre,
            float gain = 2.2f, bool triplanar = false, bool vertexColor = false, float wind = 0f,
            Color emission = default, bool twoSided = false, float fill = 0.06f, float jitter = 1.5f, float lumBias = 0.05f, float lumNoise = 0f)
        {
            if (cache.TryGetValue(key, out var m)) return m;
            m = new Material(Load(ref surface, "Devour/AsciiSurface")) { name = key, enableInstancing = true };
            m.SetTexture("_GlyphAtlas", Atlas);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_GlyphSet", (float)set);
            m.SetFloat("_CellsPerUnit", cellsPerMetre);
            m.SetFloat("_GlyphGain", gain);
            m.SetFloat("_Triplanar", triplanar ? 1 : 0);
            m.SetFloat("_UseVertexColor", vertexColor ? 1 : 0);
            m.SetFloat("_Wind", wind);
            m.SetFloat("_FillAmount", fill);
            m.SetFloat("_Jitter", jitter);
            m.SetColor("_EmissionColor", emission);
            m.SetFloat("_Cull", twoSided ? 0 : 2);
            m.SetFloat("_LumBias", lumBias);
            m.SetFloat("_LumNoise", lumNoise);
            cache[key] = m;
            allSurfaces.Add(m);
            return m;
        }

        /// <summary>Skinned character material: optional colour texture, glyph grid in rest-pose space.</summary>
        public static Material Skinned(string key, Color tint, Texture tex, GlyphSet set, float cellsPerMetre, float gain, float lumBias, Color emission)
        {
            string k = key + (tex != null ? "_" + tex.name : "");
            if (cache.TryGetValue(k, out var m)) return m;
            m = Surface(k, tint, set, cellsPerMetre, gain: gain, emission: emission, fill: 0.05f, jitter: 1.2f, lumBias: lumBias);
            m.SetFloat("_Triplanar", 2f);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            return m;
        }

        /// <summary>Instance copy for per-object effects (dissolve, hit flash).</summary>
        public static Material Instance(Material shared) => new Material(shared) { name = shared.name + " (inst)" };

        public static Material Water(string key, Color glyph, float cellsPerMetre, float speed, float width, bool waterfall)
        {
            if (cache.TryGetValue(key, out var m)) return m;
            m = new Material(Load(ref water, "Devour/AsciiWater")) { name = key };
            m.SetTexture("_GlyphAtlas", Atlas);
            m.SetColor("_BaseColor", glyph);
            m.SetFloat("_CellsPerUnit", cellsPerMetre);
            m.SetFloat("_FlowSpeed", speed);
            m.SetFloat("_StreamWidth", width);
            m.SetFloat("_Waterfall", waterfall ? 1 : 0);
            if (waterfall)
            {
                m.SetFloat("_GlyphSet", 0);
                m.SetColor("_DeepColor", new Color(0.04f, 0.06f, 0.08f));
                m.SetFloat("_Sparse", 0.15f);
                m.SetFloat("_Intensity", 2.0f);
            }
            cache[key] = m;
            return m;
        }

        public static Material Particle(float intensity = 2f)
        {
            string key = "particle_" + intensity.ToString("0.0");
            if (cache.TryGetValue(key, out var m)) return m;
            m = new Material(Load(ref particle, "Devour/AsciiParticle")) { name = key };
            m.SetTexture("_GlyphAtlas", Atlas);
            m.SetFloat("_Intensity", intensity);
            cache[key] = m;
            return m;
        }

        public static Material Sky()
        {
            if (cache.TryGetValue("sky", out var m)) return m;
            m = new Material(Load(ref sky, "Devour/AsciiSky")) { name = "sky" };
            m.SetTexture("_GlyphAtlas", Atlas);
            cache["sky"] = m;
            return m;
        }

        /// <summary>Rain makes every surface shimmer and dims it slightly.</summary>
        public static void SetWetness(float wet)
        {
            foreach (var m in allSurfaces) if (m != null) m.SetFloat("_Wet", wet);
            if (cache.TryGetValue("sky", out var s)) s.SetFloat("_Rain", wet);
        }

        // ---------------------------------------------------------------- palette
        public static class Palette
        {
            public static readonly Color Grass = new Color(0.32f, 0.55f, 0.28f);
            public static readonly Color GrassDry = new Color(0.75f, 0.62f, 0.38f);
            public static readonly Color Leaves = new Color(0.36f, 0.62f, 0.38f);
            public static readonly Color Bark = new Color(0.62f, 0.42f, 0.26f);
            public static readonly Color Rock = new Color(0.5f, 0.5f, 0.52f);
            public static readonly Color Earth = new Color(0.45f, 0.36f, 0.27f);
            public static readonly Color Bamboo = new Color(0.62f, 0.78f, 0.35f);
            public static readonly Color Wood = new Color(0.58f, 0.40f, 0.25f);
            public static readonly Color Charred = new Color(0.30f, 0.24f, 0.22f);
            public static readonly Color Straw = new Color(0.86f, 0.80f, 0.66f);
            public static readonly Color Water = new Color(0.25f, 0.95f, 0.88f);
            public static readonly Color Lantern = new Color(1.0f, 0.55f, 0.18f);
            public static readonly Color Blood = new Color(0.95f, 0.12f, 0.08f);
            public static readonly Color Abyss = new Color(0.65f, 0.2f, 1.0f);
            public static readonly Color Gold = new Color(1.0f, 0.78f, 0.3f);
        }
    }
}
