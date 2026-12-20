using System.Collections.Generic;
using UnityEngine;

namespace Devour
{
    /// <summary>Procedural props. Each kind is built once per variant and shared (SRP-batcher friendly).</summary>
    public static class Props
    {
        static readonly Dictionary<string, (Mesh a, Mesh b)> meshCache = new Dictionary<string, (Mesh, Mesh)>();

        public static Material BarkMat => AsciiMaterials.Surface("bark", new Color(0.85f, 0.55f, 0.3f), GlyphSet.Strokes, 16f, gain: 2.8f, lumBias: 0.18f, fill: 0.03f);
        public static Material LeafMat => AsciiMaterials.Surface("leaves", Color.white, GlyphSet.Foliage, 26f, gain: 3.2f, vertexColor: true, wind: 0.5f, twoSided: true, fill: 0.02f, lumBias: 0.22f);
        public static Material BambooMat => AsciiMaterials.Surface("bamboo", AsciiMaterials.Palette.Bamboo, GlyphSet.Strokes, 18f, gain: 3f, lumBias: 0.2f);
        public static Material RockMat => AsciiMaterials.Surface("rock", AsciiMaterials.Palette.Rock, GlyphSet.Classic, 10f, gain: 1.8f);
        public static Material WoodMat => AsciiMaterials.Surface("wood", AsciiMaterials.Palette.Wood, GlyphSet.Strokes, 14f, gain: 2f);
        public static Material CharMat => AsciiMaterials.Surface("charred", new Color(0.55f, 0.42f, 0.36f), GlyphSet.Strokes, 16f, gain: 2.2f, fill: 0.03f, jitter: 3f, emission: new Color(0.02f, 0.004f, 0f));
        public static Material ThatchMat => AsciiMaterials.Surface("thatch", AsciiMaterials.Palette.Straw * 0.7f, GlyphSet.Strokes, 16f, gain: 1.8f, twoSided: true);
        public static Material StoneMat => AsciiMaterials.Surface("stone", new Color(0.6f, 0.6f, 0.58f), GlyphSet.Classic, 16f, gain: 1.9f);
        public static Material LanternGlow => AsciiMaterials.Surface("lantern_glow", AsciiMaterials.Palette.Lantern, GlyphSet.Classic, 20f, gain: 3f, emission: AsciiMaterials.Palette.Lantern * 2.2f);
        public static Material TallGrassMat => AsciiMaterials.Surface("tallgrass", Color.white, GlyphSet.Foliage, 30f, gain: 3.2f, vertexColor: true, wind: 0.9f, twoSided: true, fill: 0.03f, lumBias: 0.2f);

        static GameObject Spawn(string name, Transform parent, Vector3 pos, Quaternion rot, float scale, Mesh mesh, Material mat, bool collider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        // ----------------------------------------------------------- gnarled tree (like the reference)
        public static GameObject Tree(Transform parent, Vector3 pos, int variant, float scale = 1f)
        {
            string key = "tree" + variant;
            if (!meshCache.TryGetValue(key, out var m))
            {
                var bark = new MeshBuilder();
                var leaves = new MeshBuilder();
                var rnd = new System.Random(variant * 7919 + 3);
                Branch(bark, leaves, rnd, Matrix4x4.identity, 0.42f, 3.2f, 0, variant);
                var barkMesh = bark.ToMesh(key + "_bark");
                var leafMesh = leaves.ToMesh(key + "_leaves");
                m = (barkMesh, leafMesh);
                meshCache[key] = m;
            }
            var rot = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            var root = Spawn("Tree", parent, pos, rot, scale, m.a, BarkMat, false);
            var col = root.AddComponent<CapsuleCollider>();
            col.radius = 0.45f; col.height = 6f; col.center = new Vector3(0, 3f, 0);
            var leaves2 = Spawn("Leaves", root.transform, pos, rot, scale, m.b, LeafMat, false);
            leaves2.transform.localPosition = Vector3.zero; leaves2.transform.localRotation = Quaternion.identity; leaves2.transform.localScale = Vector3.one;
            leaves2.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
        }

        static void Branch(MeshBuilder bark, MeshBuilder leaves, System.Random rnd, Matrix4x4 m, float radius, float length, int depth, int variant)
        {
            int segs = 3;
            float segLen = length / segs;
            for (int i = 0; i < segs; i++)
            {
                float r0 = radius * (1f - i / (float)segs * 0.45f);
                float r1 = radius * (1f - (i + 1) / (float)segs * 0.45f);
                var seg = new MeshBuilder();
                seg.Tube(r0, r1, 0, segLen * 1.05f, depth == 0 ? 9 : 6, false, false);
                bark.Append(seg, m);
                // gnarl: bend a little each segment
                float bx = (float)(rnd.NextDouble() - 0.5) * 22f, bz = (float)(rnd.NextDouble() - 0.5) * 22f;
                m = m * Matrix4x4.TRS(new Vector3(0, segLen, 0), Quaternion.Euler(bx, 0, bz), Vector3.one);
                radius = r1 / (1f - (i + 1) / (float)segs * 0.45f);
            }
            float endR = radius * 0.55f;
            if (depth >= 3 || endR < 0.03f)
            {
                LeafClump(leaves, rnd, m, depth);
                return;
            }
            int kids = depth == 0 ? 3 : 2 + rnd.Next(2);
            for (int k = 0; k < kids; k++)
            {
                float yaw = k * (360f / kids) + (float)rnd.NextDouble() * 50f;
                float pitch = 28f + (float)rnd.NextDouble() * 30f;
                var km = m * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(pitch, 0, 0), Vector3.one);
                Branch(bark, leaves, rnd, km, endR, length * (0.6f + (float)rnd.NextDouble() * 0.2f), depth + 1, variant);
            }
            if (depth >= 1) LeafClump(leaves, rnd, m, depth);
        }

        static void LeafClump(MeshBuilder leaves, System.Random rnd, Matrix4x4 m, int depth)
        {
            int count = 44;
            for (int i = 0; i < count; i++)
            {
                var dir = new Vector3((float)rnd.NextDouble() * 2 - 1, (float)rnd.NextDouble() * 1.2f - 0.4f, (float)rnd.NextDouble() * 2 - 1).normalized;
                var p = dir * (0.4f + (float)rnd.NextDouble() * 1.1f);
                var tint = Color.Lerp(AsciiMaterials.Palette.Leaves, new Color(0.55f, 0.75f, 0.35f), (float)rnd.NextDouble());
                var card = new MeshBuilder();
                card.Blade(Vector3.zero, 0.3f + (float)rnd.NextDouble() * 0.25f, 0.2f, 0.12f, (float)rnd.NextDouble() * 360f, tint * 0.6f, tint);
                var rot = Quaternion.Euler((float)rnd.NextDouble() * 140f - 70f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 60f - 30f);
                leaves.Append(card, m * Matrix4x4.TRS(p, rot, Vector3.one));
            }
        }

        // ----------------------------------------------------------- bamboo
        public static GameObject BambooCluster(Transform parent, Vector3 pos, int seed)
        {
            string key = "bamboo" + (seed % 3);
            if (!meshCache.TryGetValue(key, out var m))
            {
                var stalks = new MeshBuilder();
                var leaves = new MeshBuilder();
                var rnd = new System.Random(seed % 3 + 11);
                int count = 6 + rnd.Next(4);
                for (int s = 0; s < count; s++)
                {
                    var off = new Vector3((float)rnd.NextDouble() * 1.6f - 0.8f, 0, (float)rnd.NextDouble() * 1.6f - 0.8f);
                    float h = 4f + (float)rnd.NextDouble() * 3.5f;
                    float r = 0.06f + (float)rnd.NextDouble() * 0.04f;
                    var lean = Quaternion.Euler((float)rnd.NextDouble() * 8f - 4f, 0, (float)rnd.NextDouble() * 8f - 4f);
                    float y = 0;
                    while (y < h)
                    {
                        float segH = 0.45f + (float)rnd.NextDouble() * 0.2f;
                        var seg = new MeshBuilder();
                        seg.Tube(r, r * 0.97f, 0, segH - 0.03f, 6, false, false);
                        seg.Tube(r * 1.18f, r * 1.18f, segH - 0.03f, segH, 6, false, false); // node ring
                        stalks.Append(seg, Matrix4x4.TRS(off + lean * new Vector3(0, y, 0), lean, Vector3.one));
                        y += segH;
                    }
                    for (int l = 0; l < 10; l++)
                    {
                        var card = new MeshBuilder();
                        var tint = new Color(0.45f, 0.75f, 0.35f);
                        card.Blade(Vector3.zero, 0.55f, 0.12f, 0.25f, 0, tint * 0.6f, tint);
                        var p = off + lean * new Vector3(0, h * (0.55f + l * 0.045f), 0);
                        leaves.Append(card, Matrix4x4.TRS(p, Quaternion.Euler(60f + (float)rnd.NextDouble() * 40f, (float)rnd.NextDouble() * 360f, 0), Vector3.one));
                    }
                }
                m = (stalks.ToMesh(key + "_stalks"), leaves.ToMesh(key + "_leaves"));
                meshCache[key] = m;
            }
            var root = Spawn("Bamboo", parent, pos, Quaternion.Euler(0, seed * 47f, 0), 1f, m.a, BambooMat, false);
            var col = root.AddComponent<CapsuleCollider>(); col.radius = 0.8f; col.height = 5f; col.center = new Vector3(0, 2.5f, 0);
            var lv = Spawn("BambooLeaves", root.transform, pos, Quaternion.identity, 1f, m.b, LeafMat, false);
            lv.transform.localPosition = Vector3.zero; lv.transform.localRotation = Quaternion.identity;
            return root;
        }

        // ----------------------------------------------------------- rocks
        public static GameObject Rock(Transform parent, Vector3 pos, float size, int seed)
        {
            string key = "rock" + (seed % 5);
            if (!meshCache.TryGetValue(key, out var m))
            {
                var b = new MeshBuilder();
                b.Rock(Vector3.zero, new Vector3(1f, 0.7f, 0.85f), seed % 5);
                var mesh = b.ToMesh(key, true);
                m = (mesh, null);
                meshCache[key] = m;
            }
            return Spawn("Rock", parent, pos, Quaternion.Euler(0, seed * 61f, 0), size, m.a, RockMat, true);
        }

        // ----------------------------------------------------------- tall grass clump (reeds / pampas like the reference)
        public static GameObject Reeds(Transform parent, Vector3 pos, int seed, bool dry)
        {
            string key = (dry ? "reedsdry" : "reeds") + (seed % 3);
            if (!meshCache.TryGetValue(key, out var m))
            {
                var b = new MeshBuilder();
                var rnd = new System.Random(seed % 3 + (dry ? 100 : 0));
                Color top = dry ? new Color(0.95f, 0.8f, 0.55f) : new Color(0.5f, 0.85f, 0.45f);
                Color bottom = dry ? new Color(0.45f, 0.35f, 0.2f) : new Color(0.15f, 0.3f, 0.15f);
                for (int i = 0; i < 28; i++)
                {
                    var p = new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f) * 0.9f;
                    b.Blade(p, 1.1f + (float)rnd.NextDouble() * 1.3f, 0.06f, 0.35f + (float)rnd.NextDouble() * 0.4f, (float)rnd.NextDouble() * 360f, bottom, top);
                }
                m = (b.ToMesh(key), null);
                meshCache[key] = m;
            }
            var go = Spawn("Reeds", parent, pos, Quaternion.Euler(0, seed * 37f, 0), 1f, m.a, TallGrassMat, false);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        // ----------------------------------------------------------- burned hut
        public static GameObject Hut(Transform parent, Vector3 pos, float yaw, int seed, bool burned)
        {
            var root = new GameObject(burned ? "BurnedHut" : "Hut");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var rnd = new System.Random(seed);
            float w = 4.5f + (float)rnd.NextDouble() * 1.5f, d = 3.5f + (float)rnd.NextDouble(), h = 2.4f;

            var walls = new MeshBuilder();
            // posts
            foreach (var c in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
                walls.Box(new Vector3(c.x * w * 0.5f, h * 0.5f, c.y * d * 0.5f), new Vector3(0.22f, h, 0.22f));
            // plank walls (broken when burned)
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side % 2 == 0;
                float len = alongX ? w : d;
                int planks = 6;
                for (int p = 0; p < planks; p++)
                {
                    float ph = h * (burned ? (0.25f + (float)rnd.NextDouble() * 0.75f) : 1f);
                    if (burned && rnd.NextDouble() < 0.25) continue;
                    float t = (p + 0.5f) / planks - 0.5f;
                    var c = alongX ? new Vector3(t * len, ph * 0.5f, (side == 0 ? -1 : 1) * d * 0.5f)
                                   : new Vector3((side == 1 ? 1 : -1) * w * 0.5f, ph * 0.5f, t * len);
                    var size = alongX ? new Vector3(len / planks * 0.95f, ph, 0.1f) : new Vector3(0.1f, ph, len / planks * 0.95f);
                    walls.Box(c, size);
                }
            }
            var wallMesh = walls.ToMesh("hut_walls");
            var wallsGo = new GameObject("Walls");
            wallsGo.transform.SetParent(root.transform, false);
            wallsGo.AddComponent<MeshFilter>().sharedMesh = wallMesh;
            wallsGo.AddComponent<MeshRenderer>().sharedMaterial = burned ? CharMat : WoodMat;
            var bc = root.AddComponent<BoxCollider>(); bc.size = new Vector3(w, h, d); bc.center = new Vector3(0, h * 0.5f, 0);

            var roof = new MeshBuilder();
            if (!burned) roof.Roof(new Vector3(0, h, 0), w, d, 1.6f, 0.5f);
            else
            {
                // collapsed roof: a few slanted beams
                for (int i = 0; i < 5; i++)
                {
                    var c = new Vector3(((float)rnd.NextDouble() - 0.5f) * w, 0.6f + (float)rnd.NextDouble(), ((float)rnd.NextDouble() - 0.5f) * d);
                    var beam = new MeshBuilder(); beam.Box(Vector3.zero, new Vector3(0.18f, 0.18f, d * 0.9f));
                    roof.Append(beam, Matrix4x4.TRS(c, Quaternion.Euler((float)rnd.NextDouble() * 40f - 20f, (float)rnd.NextDouble() * 50f, (float)rnd.NextDouble() * 30f), Vector3.one));
                }
            }
            var roofGo = new GameObject("Roof");
            roofGo.transform.SetParent(root.transform, false);
            roofGo.AddComponent<MeshFilter>().sharedMesh = roof.ToMesh("hut_roof");
            roofGo.AddComponent<MeshRenderer>().sharedMaterial = burned ? CharMat : ThatchMat;

            if (burned)
            {
                GlyphParticles.Create("Smoke", root.transform, new Vector3(0, 1f, 0), new GlyphParticles.Spec
                {
                    set = GlyphSet.Classic, color = new Color(0.35f, 0.33f, 0.32f), rate = 3, lifetime = 6, speed = 0.6f, size = 0.35f,
                    gravity = -0.03f, loop = true, world = true, shape = ParticleSystemShapeType.Box, boxSize = new Vector3(w * 0.6f, 0.3f, d * 0.6f),
                    noise = 0.4f, intensity = 0.9f, maxParticles = 30
                });
                GlyphParticles.Create("Embers", root.transform, new Vector3(0, 0.3f, 0), new GlyphParticles.Spec
                {
                    set = GlyphSet.Digits, color = new Color(1f, 0.45f, 0.1f), rate = 4, lifetime = 2.5f, speed = 0.8f, size = 0.09f,
                    gravity = -0.08f, loop = true, world = true, shape = ParticleSystemShapeType.Box, boxSize = new Vector3(w * 0.7f, 0.2f, d * 0.7f),
                    noise = 0.6f, intensity = 3f, maxParticles = 25
                });
            }
            return root;
        }

        // ----------------------------------------------------------- stone lantern with real light
        public static GameObject Lantern(Transform parent, Vector3 pos, bool withLight)
        {
            var root = new GameObject("StoneLantern");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var stone = new MeshBuilder();
            stone.Box(new Vector3(0, 0.15f, 0), new Vector3(0.6f, 0.3f, 0.6f));
            stone.Tube(0.12f, 0.12f, 0.3f, 1.0f, 8, false, false);
            stone.Box(new Vector3(0, 1.05f, 0), new Vector3(0.55f, 0.1f, 0.55f));
            stone.Roof(new Vector3(0, 1.45f, 0), 0.6f, 0.6f, 0.35f, 0.15f);
            stone.Box(new Vector3(0, 1.85f, 0), new Vector3(0.12f, 0.12f, 0.12f));
            var sgo = new GameObject("Stone"); sgo.transform.SetParent(root.transform, false);
            sgo.AddComponent<MeshFilter>().sharedMesh = stone.ToMesh("lantern_stone");
            sgo.AddComponent<MeshRenderer>().sharedMaterial = StoneMat;
            var glow = new MeshBuilder(); glow.Box(new Vector3(0, 1.27f, 0), new Vector3(0.38f, 0.36f, 0.38f));
            var ggo = new GameObject("Glow"); ggo.transform.SetParent(root.transform, false);
            ggo.AddComponent<MeshFilter>().sharedMesh = glow.ToMesh("lantern_glow");
            var gmr = ggo.AddComponent<MeshRenderer>(); gmr.sharedMaterial = LanternGlow; gmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var cap = root.AddComponent<CapsuleCollider>(); cap.radius = 0.3f; cap.height = 1.9f; cap.center = new Vector3(0, 0.95f, 0);
            if (withLight)
            {
                var lgo = new GameObject("Light"); lgo.transform.SetParent(root.transform, false); lgo.transform.localPosition = new Vector3(0, 1.3f, 0);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point; l.color = AsciiMaterials.Palette.Lantern; l.range = 9f; l.intensity = 2.2f; l.shadows = LightShadows.None;
                lgo.AddComponent<LightFlicker>();
            }
            return root;
        }

        // ----------------------------------------------------------- the father's charm carvings (grave marker)
        public static GameObject CharmGrave(Transform parent, Vector3 pos)
        {
            var root = new GameObject("FamilyCharms");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var b = new MeshBuilder();
            b.Box(new Vector3(0, 0.6f, 0), new Vector3(0.14f, 1.2f, 0.14f));
            b.Box(new Vector3(0, 0.95f, 0), new Vector3(0.7f, 0.1f, 0.1f));
            // three carved charms: father, mother, son
            for (int i = 0; i < 3; i++)
            {
                var charm = new MeshBuilder();
                charm.Ellipsoid(Vector3.zero, new Vector3(0.07f, 0.1f, 0.025f), 8, 5);
                b.Append(charm, Matrix4x4.TRS(new Vector3(-0.25f + i * 0.25f, 0.78f, 0.06f), Quaternion.identity, Vector3.one));
            }
            var go = new GameObject("Marker"); go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh("charms");
            go.AddComponent<MeshRenderer>().sharedMaterial = AsciiMaterials.Surface("charm_wood", new Color(0.85f, 0.65f, 0.4f), GlyphSet.Strokes, 40f, gain: 2.6f, emission: new Color(0.12f, 0.06f, 0.02f));
            GlyphParticles.Create("Fireflies", root.transform, new Vector3(0, 1f, 0), new GlyphParticles.Spec
            {
                set = GlyphSet.Classic, color = new Color(1f, 0.85f, 0.4f), rate = 2, lifetime = 5, speed = 0.15f, size = 0.07f,
                loop = true, world = true, shape = ParticleSystemShapeType.Sphere, radius = 1.5f, noise = 0.3f, intensity = 3.5f, maxParticles = 12
            });
            return root;
        }
    }

    /// <summary>Cheap candle flicker for lantern lights.</summary>
    public class LightFlicker : MonoBehaviour
    {
        Light l; float baseI; float seed;
        void Awake() { l = GetComponent<Light>(); baseI = l.intensity; seed = Random.value * 10f; }
        void Update() { l.intensity = baseI * (0.85f + 0.15f * Mathf.PerlinNoise(seed, Time.time * 3f)); }
    }
}
