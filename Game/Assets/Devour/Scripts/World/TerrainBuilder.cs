using System.Collections.Generic;
using UnityEngine;

namespace Devour
{
    /// <summary>
    /// Hollowmere Valley: a bowl ringed by mountains, a northern cliff with a waterfall falling into
    /// a pond, a river winding south, and the flattened ruins of the village. Everything derives
    /// from Height(x,z) so other systems can place things on the ground.
    /// </summary>
    public static class TerrainBuilder
    {
        public const float HalfSize = 125f;
        public const float ChunkSize = 25f;
        public const int ChunkRes = 25; // quads per chunk side (1 m)
        public static readonly Vector2 VillageCentre = new Vector2(28f, -12f);
        public static readonly Vector2 PondCentre = new Vector2(RiverX(74f), 71f);
        public const float CliffZ = 81f;

        static float S(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        static float P(float x, float z) => Mathf.PerlinNoise(x + 1000f, z + 1000f);

        public static float RiverX(float z) => -10f + Mathf.Sin(z * 0.035f) * 14f + Mathf.Sin(z * 0.011f + 1f) * 8f;

        public static float Cliff(float z) => S(CliffZ - 3f, CliffZ + 3f, z);

        public static float Height(float x, float z)
        {
            float h = (P(x * 0.02f, z * 0.02f) - 0.5f) * 6f + (P(x * 0.07f + 31f, z * 0.07f + 17f) - 0.5f) * 1.4f;

            // mountain rim
            float r = new Vector2(x, z * 0.9f).magnitude;
            float rim = S(68f, 120f, r);
            float ridge = 1f - Mathf.Abs(P(x * 0.018f + 7f, z * 0.018f + 3f) * 2f - 1f);
            h += rim * rim * (26f + ridge * 34f);

            // northern plateau with a steep cliff face
            float cliff = Cliff(z);
            h += cliff * 16f;

            // river channel (also on the plateau, feeding the waterfall)
            float dx = Mathf.Abs(x - RiverX(z));
            float carve = 1f - S(2.4f, 7f, dx);
            h -= carve * 2.2f;

            // pond at the waterfall's foot
            float pd = Vector2.Distance(new Vector2(x, z), PondCentre);
            float pond = (1f - S(5.5f, 11f, pd)) * (1f - cliff);
            h = Mathf.Lerp(h, -2.2f, pond);

            // flatten the village
            float vd = Vector2.Distance(new Vector2(x, z), VillageCentre);
            h = Mathf.Lerp(h, 0.5f + (P(x * 0.1f, z * 0.1f) - 0.5f) * 0.4f, 1f - S(11f, 21f, vd));
            return h;
        }

        public static float WaterLevel(float z) => Height(RiverX(z), z) + 0.4f; // knee-deep: you can wade across
        public const float PondLevel = -1.35f;

        public static Vector3 Normal(float x, float z)
        {
            float e = 0.5f;
            return new Vector3(Height(x - e, z) - Height(x + e, z), 2f * e, Height(x, z - e) - Height(x, z + e)).normalized;
        }

        public static Vector3 Ground(float x, float z) => new Vector3(x, Height(x, z), z);

        public static bool IsWater(float x, float z)
        {
            return Mathf.Abs(x - RiverX(z)) < 3.2f || Vector2.Distance(new Vector2(x, z), PondCentre) < 9f;
        }

        /// <summary>Colour of the ground: grass, dry grass, earth paths, rock on slopes, ash in the village.</summary>
        static Color GroundColor(float x, float z, float h, Vector3 n)
        {
            float dry = P(x * 0.05f + 50f, z * 0.05f);
            Color c = Color.Lerp(AsciiMaterials.Palette.Grass, AsciiMaterials.Palette.GrassDry, S(0.5f, 0.75f, dry));
            float slope = 1f - n.y;
            c = Color.Lerp(c, AsciiMaterials.Palette.Rock, S(0.25f, 0.45f, slope));
            c = Color.Lerp(c, new Color(0.7f, 0.72f, 0.78f), S(40f, 55f, h)); // pale peaks
            float vd = Vector2.Distance(new Vector2(x, z), VillageCentre);
            c = Color.Lerp(c, AsciiMaterials.Palette.Charred, (1f - S(8f, 18f, vd)) * 0.8f);
            float bank = 1f - S(3f, 6f, Mathf.Abs(x - RiverX(z)));
            c = Color.Lerp(c, AsciiMaterials.Palette.Earth, bank * 0.7f);
            return c * (0.85f + 0.3f * P(x * 0.3f, z * 0.3f));
        }

        public static List<GameObject> Build(Transform parent)
        {
            var mat = AsciiMaterials.Surface("terrain", Color.white, GlyphSet.Classic, 7f, gain: 1.5f, triplanar: true, vertexColor: true, fill: 0.035f, jitter: 3.5f, lumBias: -0.12f, lumNoise: 0.9f);
            var cliffMat = AsciiMaterials.Surface("terrain_rock", Color.white, GlyphSet.Strokes, 6f, gain: 1.8f, triplanar: true, vertexColor: true, fill: 0.04f, jitter: 3f, lumNoise: 0.7f);
            var chunks = new List<GameObject>();
            int n = Mathf.RoundToInt(HalfSize * 2f / ChunkSize);
            for (int cx = 0; cx < n; cx++)
                for (int cz = 0; cz < n; cz++)
                {
                    float ox = -HalfSize + cx * ChunkSize;
                    float oz = -HalfSize + cz * ChunkSize;
                    var mesh = BuildChunk(ox, oz, out float avgSlope);
                    var go = new GameObject($"Terrain_{cx}_{cz}");
                    go.transform.SetParent(parent, false);
                    go.isStatic = true;
                    go.layer = Layers.Ground;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = avgSlope > 0.3f ? cliffMat : mat;
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                    chunks.Add(go);
                }
            return chunks;
        }

        static Mesh BuildChunk(float ox, float oz, out float avgSlope)
        {
            var b = new MeshBuilder();
            float step = ChunkSize / ChunkRes;
            float slopeSum = 0;
            for (int z = 0; z <= ChunkRes; z++)
                for (int x = 0; x <= ChunkRes; x++)
                {
                    float wx = ox + x * step, wz = oz + z * step;
                    float h = Height(wx, wz);
                    var nrm = Normal(wx, wz);
                    slopeSum += 1f - nrm.y;
                    b.color = GroundColor(wx, wz, h, nrm);
                    b.Vert(new Vector3(wx, h, wz), nrm, new Vector2(wx, wz));
                }
            for (int z = 0; z < ChunkRes; z++)
                for (int x = 0; x < ChunkRes; x++)
                {
                    int a = z * (ChunkRes + 1) + x;
                    b.Quad(a, a + ChunkRes + 1, a + ChunkRes + 2, a + 1);
                }
            avgSlope = slopeSum / ((ChunkRes + 1) * (ChunkRes + 1));
            return b.ToMesh($"terrain_{ox}_{oz}");
        }
    }

    public static class Layers
    {
        public const int Default = 0;
        public const int Ground = 0; // keep default so physics "just works"
    }
}
