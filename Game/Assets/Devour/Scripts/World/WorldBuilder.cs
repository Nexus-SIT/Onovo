using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Devour
{
    /// <summary>Assembles Hollowmere Valley: terrain, water, waterfall, vegetation, ruins, lights, sky.</summary>
    public class WorldBuilder : MonoBehaviour
    {
        public Light Moon { get; private set; }
        public Transform PlayerSpawn { get; private set; }
        public readonly List<Vector3> EnemyZones = new List<Vector3>();

        public static WorldBuilder Build()
        {
            var go = new GameObject("World");
            var w = go.AddComponent<WorldBuilder>();
            w.BuildAll();
            return w;
        }

        void BuildAll()
        {
            Random.InitState(20261220);
            SetupLighting();
            TerrainBuilder.Build(transform);
            BuildWater();
            BuildMountainsFar();
            BuildVegetation();
            BuildVillage();
            BuildAmbientParticles();
            GrassField.Create(transform);

            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.SetParent(transform);
            spawn.transform.position = TerrainBuilder.Ground(14f, 14f) + Vector3.up * 0.2f;
            spawn.transform.rotation = Quaternion.Euler(0, -25f, 0); // facing the waterfall, village behind-right
            PlayerSpawn = spawn.transform;

            EnemyZones.Add(TerrainBuilder.Ground(5f, -45f));    // southern meadow
            EnemyZones.Add(TerrainBuilder.Ground(-35f, 10f));   // western woods
            EnemyZones.Add(TerrainBuilder.Ground(10f, 45f));    // near the pond
            EnemyZones.Add(TerrainBuilder.Ground(-40f, -60f));  // river bend
        }

        // ------------------------------------------------------------------ lighting & sky
        void SetupLighting()
        {
            var moonGo = new GameObject("Moonlight");
            moonGo.transform.SetParent(transform);
            moonGo.transform.rotation = Quaternion.Euler(38f, -150f, 0);
            Moon = moonGo.AddComponent<Light>();
            Moon.type = LightType.Directional;
            Moon.color = new Color(0.72f, 0.8f, 1f);
            Moon.intensity = 0.85f;
            Moon.shadows = LightShadows.Hard;      // hard shadows are cheaper and read better as glyph edges
            Moon.shadowStrength = 0.85f;
            RenderSettings.sun = Moon;

            RenderSettings.skybox = AsciiMaterials.Sky();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.10f, 0.12f, 0.18f);
            RenderSettings.ambientEquatorColor = new Color(0.07f, 0.07f, 0.09f);
            RenderSettings.ambientGroundColor = new Color(0.03f, 0.03f, 0.03f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.03f, 0.05f, 0.07f);
            RenderSettings.fogStartDistance = 25f;
            RenderSettings.fogEndDistance = QualityTiers.Current.viewDistance * 0.95f;
        }

        // ------------------------------------------------------------------ river, pond, waterfall
        void BuildWater()
        {
            // river from the plateau down to the southern edge
            var path = new List<Vector3>();
            var widths = new List<float>();
            for (float z = 118f; z >= -122f; z -= 1.5f)
            {
                if (z < TerrainBuilder.CliffZ + 3.5f && z > TerrainBuilder.CliffZ - 9f) continue; // the waterfall handles the drop
                float x = TerrainBuilder.RiverX(z);
                float y = TerrainBuilder.WaterLevel(z);
                if (z < TerrainBuilder.CliffZ && z > TerrainBuilder.PondCentre.y - 14f) y = Mathf.Max(y, TerrainBuilder.PondLevel); // only where the river leaves the pond
                path.Add(new Vector3(x, y, z));
                widths.Add(5.5f + Mathf.Sin(z * 0.1f) * 0.8f);
            }
            // split into upper (plateau) and lower parts
            int split = path.FindIndex(p => p.z < TerrainBuilder.CliffZ);
            MakeRibbon("RiverUpper", path.GetRange(0, split), widths.GetRange(0, split), 1.4f);
            MakeRibbon("RiverLower", path.GetRange(split, path.Count - split), widths.GetRange(split, path.Count - split), 1.1f);

            // pond: a disc of slow water
            var pond = new MeshBuilder();
            pond.Disc(11.5f, 0, 40, true);
            for (int i = 0; i < pond.UV.Count; i++) pond.UV[i] = new Vector2(pond.V[i].x + 11.5f, pond.V[i].z + 11.5f);
            var pgo = new GameObject("Pond");
            pgo.transform.SetParent(transform);
            pgo.transform.position = new Vector3(TerrainBuilder.PondCentre.x, TerrainBuilder.PondLevel, TerrainBuilder.PondCentre.y);
            pgo.AddComponent<MeshFilter>().sharedMesh = pond.ToMesh("pond");
            var pm = AsciiMaterials.Water("pond", AsciiMaterials.Palette.Water * 0.8f, 9f, 0.25f, 23f, false);
            pm.SetFloat("_Sparse", 0.55f);
            pgo.AddComponent<MeshRenderer>().sharedMaterial = pm;

            // waterfall down the cliff face
            float wx = TerrainBuilder.RiverX(TerrainBuilder.CliffZ + 3.5f);
            float top = TerrainBuilder.WaterLevel(TerrainBuilder.CliffZ + 3.5f);
            var fall = new List<Vector3>();
            var fw = new List<float>();
            for (int i = 0; i <= 16; i++)
            {
                float t = i / 16f;
                float z = Mathf.Lerp(TerrainBuilder.CliffZ + 3.5f, TerrainBuilder.CliffZ - 6.5f, Mathf.Sqrt(t));
                float y = Mathf.Lerp(top, TerrainBuilder.PondLevel, t * t * 0.4f + t * 0.6f);
                fall.Add(new Vector3(Mathf.Lerp(wx, TerrainBuilder.PondCentre.x, t), y, z));
                fw.Add(Mathf.Lerp(5.5f, 7.5f, t));
            }
            var fb = new MeshBuilder();
            fb.Ribbon(fall, fw, Vector3.back);
            var fgo = new GameObject("Waterfall");
            fgo.transform.SetParent(transform);
            fgo.AddComponent<MeshFilter>().sharedMesh = fb.ToMesh("waterfall");
            fgo.AddComponent<MeshRenderer>().sharedMaterial = AsciiMaterials.Water("waterfall", new Color(0.65f, 0.85f, 1f), 7f, 2.2f, 6.5f, true);

            // mist and falling glyph spray at the foot of the fall
            var foot = new Vector3(TerrainBuilder.PondCentre.x, TerrainBuilder.PondLevel + 0.5f, TerrainBuilder.CliffZ - 6f);
            GlyphParticles.Create("FallMist", transform, foot, new GlyphParticles.Spec
            {
                set = GlyphSet.Classic, color = new Color(0.6f, 0.8f, 0.9f), rate = 18, lifetime = 3.5f, speed = 1.2f, size = 0.25f,
                gravity = -0.05f, loop = true, world = true, shape = ParticleSystemShapeType.Box, boxSize = new Vector3(7, 0.5f, 2),
                noise = 0.8f, intensity = 1.2f, maxParticles = 80
            });
            GlyphParticles.Create("FallSpray", transform, new Vector3(wx, top + 0.5f, TerrainBuilder.CliffZ + 3f), new GlyphParticles.Spec
            {
                set = GlyphSet.Digits, color = new Color(0.85f, 0.95f, 1f), rate = 26, lifetime = 2.2f, speed = 0.5f, size = 0.16f,
                gravity = 0.9f, loop = true, world = true, shape = ParticleSystemShapeType.Box, boxSize = new Vector3(6, 0.2f, 0.5f),
                intensity = 2f, maxParticles = 90
            });
        }

        void MakeRibbon(string name, List<Vector3> path, List<float> widths, float speed)
        {
            if (path.Count < 2) return;
            var b = new MeshBuilder();
            b.Ribbon(path, widths, Vector3.up);
            var go = new GameObject(name);
            go.transform.SetParent(transform);
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh(name);
            go.AddComponent<MeshRenderer>().sharedMaterial = AsciiMaterials.Water("river", AsciiMaterials.Palette.Water, 7f, speed, 5.5f, false);
        }

        // ------------------------------------------------------------------ distant mountain ring
        void BuildMountainsFar()
        {
            var b = new MeshBuilder();
            int seg = 160; int rings = 6;
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2f;
                    float t = r / (float)rings;
                    float rad = Mathf.Lerp(150f, 320f, t);
                    float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(Mathf.Cos(a) * 3f + 10f, Mathf.Sin(a) * 3f + 10f) * 2f - 1f);
                    float h = Mathf.Sin(t * Mathf.PI) * (60f + ridge * 90f) + Mathf.PerlinNoise(a * 9f, t * 4f) * 25f;
                    var p = new Vector3(Mathf.Cos(a) * rad, h - 10f, Mathf.Sin(a) * rad);
                    b.color = Color.Lerp(new Color(0.35f, 0.42f, 0.55f), new Color(0.75f, 0.8f, 0.9f), Mathf.Clamp01(h / 140f));
                    b.Vert(p, Vector3.up, new Vector2(a * rad, rad));
                }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    int i0 = r * (seg + 1) + s;
                    b.Quad(i0, i0 + 1, i0 + seg + 2, i0 + seg + 1);
                }
            var go = new GameObject("FarMountains");
            go.transform.SetParent(transform);
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh("far_mountains", true);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = AsciiMaterials.Surface("far_mountains", Color.white, GlyphSet.Strokes, 1.2f, gain: 1.4f, triplanar: true, vertexColor: true, fill: 0.03f, twoSided: true);
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ vegetation
        void BuildVegetation()
        {
            var veg = new GameObject("Vegetation").transform;
            veg.SetParent(transform);

            // hero tree arching over the pond, like the reference shot
            Props.Tree(veg, TerrainBuilder.Ground(TerrainBuilder.PondCentre.x + 12f, TerrainBuilder.PondCentre.y - 4f), 0, 1.6f);

            // scattered trees, denser in the western woods
            for (int i = 0; i < 140; i++)
            {
                float x = Random.Range(-105f, 105f), z = Random.Range(-105f, 78f);
                bool west = x < -20f;
                if (!west && Random.value < 0.6f) continue;
                if (!PlaceOk(x, z, 4f)) continue;
                Props.Tree(veg, TerrainBuilder.Ground(x, z) - Vector3.up * 0.2f, Random.Range(0, 4), Random.Range(0.8f, 1.35f));
            }
            // bamboo grove north-east of the village
            for (int i = 0; i < 22; i++)
            {
                float x = Random.Range(35f, 60f), z = Random.Range(20f, 50f);
                if (!PlaceOk(x, z, 2f)) continue;
                Props.BambooCluster(veg, TerrainBuilder.Ground(x, z), i);
            }
            // reeds along the river and pond, dry pampas in the meadows
            for (int i = 0; i < 160; i++)
            {
                float z = Random.Range(-115f, 76f);
                float side = Random.value < 0.5f ? -1f : 1f;
                float x = TerrainBuilder.RiverX(z) + side * Random.Range(3.4f, 6f);
                Props.Reeds(veg, TerrainBuilder.Ground(x, z), i, Random.value < 0.4f);
            }
            for (int i = 0; i < 90; i++)
            {
                float x = Random.Range(-100f, 100f), z = Random.Range(-100f, 75f);
                if (!PlaceOk(x, z, 2f)) continue;
                Props.Reeds(veg, TerrainBuilder.Ground(x, z), i + 7, true);
            }
            // rocks: river stones and boulders
            for (int i = 0; i < 70; i++)
            {
                float x = Random.Range(-110f, 110f), z = Random.Range(-110f, 100f);
                if (TerrainBuilder.IsWater(x, z) && Random.value < 0.5f) continue;
                Props.Rock(veg, TerrainBuilder.Ground(x, z) - Vector3.up * 0.3f, Random.Range(0.6f, 2.8f), i);
            }
            for (int i = 0; i < 14; i++)
            {
                var p = new Vector3(TerrainBuilder.PondCentre.x, 0, TerrainBuilder.PondCentre.y) + Quaternion.Euler(0, i * 26f, 0) * Vector3.forward * Random.Range(9.5f, 12f);
                Props.Rock(veg, TerrainBuilder.Ground(p.x, p.z) - Vector3.up * 0.2f, Random.Range(0.8f, 2f), 100 + i);
            }
        }

        static bool PlaceOk(float x, float z, float clearance)
        {
            if (TerrainBuilder.IsWater(x, z)) return false;
            if (Mathf.Abs(x - TerrainBuilder.RiverX(z)) < 3f + clearance) return false;
            if (Vector2.Distance(new Vector2(x, z), TerrainBuilder.VillageCentre) < 18f) return false;
            if (TerrainBuilder.Normal(x, z).y < 0.8f) return false;
            return TerrainBuilder.Height(x, z) < 25f;
        }

        // ------------------------------------------------------------------ the ruins of Hollowmere
        void BuildVillage()
        {
            var v = new GameObject("Hollowmere").transform;
            v.SetParent(transform);
            var c = TerrainBuilder.VillageCentre;
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f + 0.3f;
                float r = 8f + (i % 3) * 2.5f;
                var p = TerrainBuilder.Ground(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r);
                Props.Hut(v, p, -a * Mathf.Rad2Deg + 90f, i * 13 + 1, burned: i != 4);
            }
            Props.CharmGrave(v, TerrainBuilder.Ground(c.x, c.y));
            // lanterns: a few lit (real lights), the rest only glowing
            int lights = Mathf.Min(QualityTiers.Current.maxAdditionalLights, 4);
            var lanternSpots = new[] { new Vector2(-4, 3), new Vector2(4, -3), new Vector2(-14, -2), new Vector2(15, 4) };
            for (int i = 0; i < lanternSpots.Length; i++)
                Props.Lantern(v, TerrainBuilder.Ground(c.x + lanternSpots[i].x, c.y + lanternSpots[i].y), i < lights);
            // shrine lantern by the pond, like the reference
            Props.Lantern(v, TerrainBuilder.Ground(TerrainBuilder.PondCentre.x + 10f, TerrainBuilder.PondCentre.y - 9f), lights > 2);

            // broken fences and abandoned bamboo bundles
            for (int i = 0; i < 18; i++)
            {
                float a = i / 18f * Mathf.PI * 2f;
                if (i % 5 == 0) continue;
                var p = TerrainBuilder.Ground(c.x + Mathf.Cos(a) * 19f, c.y + Mathf.Sin(a) * 19f);
                var post = new MeshBuilder();
                post.Box(new Vector3(0, 0.55f, 0), new Vector3(0.12f, 1.1f, 0.12f));
                post.Box(new Vector3(0, 0.8f, 1.1f), new Vector3(0.08f, 0.08f, 2.2f));
                var go = new GameObject("Fence");
                go.transform.SetParent(v);
                go.transform.SetPositionAndRotation(p, Quaternion.Euler(Random.Range(-8f, 8f), -a * Mathf.Rad2Deg, Random.Range(-8f, 8f)));
                go.AddComponent<MeshFilter>().sharedMesh = post.ToMesh("fence");
                go.AddComponent<MeshRenderer>().sharedMaterial = Props.CharMat;
            }
        }

        // ------------------------------------------------------------------ ambience
        void BuildAmbientParticles()
        {
            GlyphParticles.Create("Fireflies", transform, TerrainBuilder.Ground(TerrainBuilder.PondCentre.x, TerrainBuilder.PondCentre.y - 15f) + Vector3.up, new GlyphParticles.Spec
            {
                set = GlyphSet.Classic, color = new Color(1f, 0.85f, 0.35f), rate = 6, lifetime = 6, speed = 0.2f, size = 0.08f,
                loop = true, world = true, shape = ParticleSystemShapeType.Box, boxSize = new Vector3(40, 3, 30), noise = 0.5f, intensity = 4f, maxParticles = 40
            });
            GlyphParticles.Create("FallingLeaves", transform, TerrainBuilder.Ground(-40f, 10f) + Vector3.up * 8f, new GlyphParticles.Spec
            {
                set = GlyphSet.Foliage, color = new Color(1f, 0.55f, 0.15f), rate = 3, lifetime = 9, speed = 0.3f, size = 0.18f,
                gravity = 0.03f, loop = true, world = true, shape = ParticleSystemShapeType.Box, boxSize = new Vector3(60, 2, 60), noise = 0.7f, intensity = 2f, maxParticles = 30
            });
        }
    }
}
