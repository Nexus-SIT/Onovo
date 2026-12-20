using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Devour
{
    /// <summary>
    /// GPU-instanced grass tufts drawn with Graphics.RenderMeshInstanced: no GameObjects, one draw
    /// call per 1023 tufts, only chunks near the camera. This is the main trick that keeps a dense
    /// ASCII meadow cheap on integrated GPUs.
    /// </summary>
    public class GrassField : MonoBehaviour
    {
        class Chunk { public Vector3 centre; public Matrix4x4[] matrices; }
        readonly List<Chunk> chunks = new List<Chunk>();
        Mesh tuft;
        Material mat;
        RenderParams rp;
        const float ChunkSize = 12.5f;

        public static GrassField Create(Transform parent)
        {
            var go = new GameObject("GrassField");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<GrassField>();
            g.Build();
            QualityTiers.Changed += g.Rebuild;
            return g;
        }

        void OnDestroy() { QualityTiers.Changed -= Rebuild; }

        void Build()
        {
            tuft = BuildTuft();
            mat = AsciiMaterials.Surface("grass", Color.white, GlyphSet.Foliage, 34f, gain: 2.5f, vertexColor: true, wind: 1f, twoSided: true, fill: 0.04f, jitter: 2f);
            rp = new RenderParams(mat)
            {
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 1000f)
            };
            Rebuild();
        }

        void Rebuild()
        {
            chunks.Clear();
            int perChunk = QualityTiers.Current.grassPerChunk;
            float half = TerrainBuilder.HalfSize - 5f;
            var rnd = new System.Random(1234);
            for (float cx = -half; cx < half; cx += ChunkSize)
                for (float cz = -half; cz < half; cz += ChunkSize)
                {
                    var list = new List<Matrix4x4>(perChunk);
                    for (int i = 0; i < perChunk; i++)
                    {
                        float x = cx + (float)rnd.NextDouble() * ChunkSize;
                        float z = cz + (float)rnd.NextDouble() * ChunkSize;
                        if (TerrainBuilder.IsWater(x, z)) continue;
                        var n = TerrainBuilder.Normal(x, z);
                        if (n.y < 0.82f) continue;                     // no grass on cliffs
                        float h = TerrainBuilder.Height(x, z);
                        if (h > 30f) continue;                          // nor on peaks
                        // patchy meadows, like the reference
                        float patch = Mathf.PerlinNoise(x * 0.06f + 5f, z * 0.06f + 9f);
                        if (patch < 0.38f && rnd.NextDouble() < 0.75) continue;
                        float s = 0.7f + (float)rnd.NextDouble() * 0.7f + patch * 0.4f;
                        var rot = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, n, 0.5f)) * Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
                        list.Add(Matrix4x4.TRS(new Vector3(x, h - 0.05f, z), rot, new Vector3(s, s * (0.8f + patch * 0.6f), s)));
                    }
                    if (list.Count > 0)
                        chunks.Add(new Chunk { centre = new Vector3(cx + ChunkSize * 0.5f, TerrainBuilder.Height(cx, cz), cz + ChunkSize * 0.5f), matrices = list.ToArray() });
                }
        }

        static Mesh BuildTuft()
        {
            var b = new MeshBuilder();
            var rnd = new System.Random(7);
            for (int i = 0; i < 7; i++)
            {
                var p = new Vector3((float)rnd.NextDouble() - 0.5f, 0, (float)rnd.NextDouble() - 0.5f) * 0.35f;
                float tone = (float)rnd.NextDouble();
                var top = Color.Lerp(new Color(0.45f, 0.8f, 0.4f), new Color(0.85f, 0.8f, 0.45f), tone * tone);
                b.Blade(p, 0.35f + (float)rnd.NextDouble() * 0.35f, 0.05f, 0.12f, (float)rnd.NextDouble() * 360f, new Color(0.08f, 0.16f, 0.08f), top);
            }
            return b.ToMesh("grass_tuft");
        }

        void Update()
        {
            var cam = Camera.main;
            if (cam == null || tuft == null) return;
            float maxD = QualityTiers.Current.grassDistance;
            Vector3 cp = cam.transform.position;
            Vector3 fwd = cam.transform.forward;
            foreach (var c in chunks)
            {
                Vector3 d = c.centre - cp;
                float dist = new Vector2(d.x, d.z).magnitude;
                if (dist > maxD + ChunkSize) continue;
                // cheap frustum reject: skip chunks behind the camera
                if (dist > ChunkSize * 1.5f && Vector3.Dot(d.normalized, fwd) < -0.2f) continue;
                for (int i = 0; i < c.matrices.Length; i += 1023)
                {
                    int count = Mathf.Min(1023, c.matrices.Length - i);
                    Graphics.RenderMeshInstanced(rp, tuft, 0, c.matrices, count, i);
                }
            }
        }
    }
}
