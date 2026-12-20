using System.Collections.Generic;
using UnityEngine;

namespace Devour
{
    public enum CreatureShape { Gloomling, Thornboar, AshWraith }

    /// <summary>Non-humanoid monster bodies with procedural motion (hop, trot, float).</summary>
    public class CreatureBody : MonoBehaviour
    {
        public CreatureShape shape;
        [HideInInspector] public float speed01;
        [HideInInspector] public bool dead;
        [HideInInspector] public bool attacking;
        Transform root, partA, partB;
        readonly List<Transform> legs = new List<Transform>();
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly List<Material> mats = new List<Material>();
        readonly List<Color> baseEm = new List<Color>();
        float phase, deathT, flash;
        public float Height { get; private set; } = 1f;

        public static CreatureBody Create(Transform parent, CreatureShape shape, float scale)
        {
            var go = new GameObject("Body_" + shape);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            var c = go.AddComponent<CreatureBody>();
            c.shape = shape;
            c.Build();
            return c;
        }

        void Part(Transform parent, MeshBuilder b, Material m, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh(name);
            var mr = go.AddComponent<MeshRenderer>();
            var inst = AsciiMaterials.Instance(m);
            mr.sharedMaterial = inst;
            mats.Add(inst); baseEm.Add(inst.GetColor("_EmissionColor"));
            renderers.Add(mr);
        }

        void Build()
        {
            root = new GameObject("Root").transform;
            root.SetParent(transform, false);
            switch (shape)
            {
                case CreatureShape.Gloomling:
                {
                    Height = 0.8f;
                    var m = AsciiMaterials.Surface("gloomling", new Color(0.45f, 0.95f, 0.35f), GlyphSet.Digits, 26f, gain: 2.6f, emission: new Color(0.05f, 0.18f, 0.03f));
                    var b = new MeshBuilder(); b.Ellipsoid(new Vector3(0, 0.4f, 0), new Vector3(0.5f, 0.42f, 0.5f), 14, 9);
                    partA = new GameObject("Blob").transform; partA.SetParent(root, false);
                    Part(partA, b, m, "Blob");
                    var eye = AsciiMaterials.Surface("gloom_eye", new Color(1f, 0.95f, 0.4f), GlyphSet.Classic, 50f, gain: 4f, emission: new Color(1.5f, 1.2f, 0.2f));
                    b = new MeshBuilder();
                    b.Ellipsoid(new Vector3(-0.15f, 0.55f, 0.4f), Vector3.one * 0.07f, 6, 4);
                    b.Ellipsoid(new Vector3(0.15f, 0.55f, 0.4f), Vector3.one * 0.07f, 6, 4);
                    Part(partA, b, eye, "Eyes");
                    break;
                }
                case CreatureShape.Thornboar:
                {
                    Height = 1.1f;
                    var hide = AsciiMaterials.Surface("boar_hide", new Color(0.55f, 0.36f, 0.25f), GlyphSet.Strokes, 28f, gain: 2.2f);
                    var horn = AsciiMaterials.Surface("boar_horn", new Color(0.95f, 0.92f, 0.82f), GlyphSet.Classic, 40f, gain: 2.8f);
                    partA = new GameObject("Torso").transform; partA.SetParent(root, false); partA.localPosition = new Vector3(0, 0.75f, 0);
                    var b = new MeshBuilder(); b.Ellipsoid(Vector3.zero, new Vector3(0.42f, 0.42f, 0.8f), 14, 9);
                    Part(partA, b, hide, "Body");
                    partB = new GameObject("Head").transform; partB.SetParent(partA, false); partB.localPosition = new Vector3(0, 0.05f, 0.78f);
                    b = new MeshBuilder(); b.Ellipsoid(new Vector3(0, -0.05f, 0.15f), new Vector3(0.28f, 0.28f, 0.38f), 10, 7);
                    Part(partB, b, hide, "HeadMesh");
                    b = new MeshBuilder();
                    var tusk = new MeshBuilder(); tusk.Tube(0.04f, 0.0f, 0, 0.35f, 6, true, false);
                    b.Append(tusk, Matrix4x4.TRS(new Vector3(-0.14f, -0.15f, 0.42f), Quaternion.Euler(-60f, 0, 20f), Vector3.one));
                    b.Append(tusk, Matrix4x4.TRS(new Vector3(0.14f, -0.15f, 0.42f), Quaternion.Euler(-60f, 0, -20f), Vector3.one));
                    Part(partB, b, horn, "Tusks");
                    // thorn spikes along the back
                    b = new MeshBuilder();
                    for (int i = 0; i < 9; i++)
                    {
                        var sp = new MeshBuilder(); sp.Tube(0.05f, 0f, 0, 0.3f + (i % 3) * 0.08f, 5, true, false);
                        b.Append(sp, Matrix4x4.TRS(new Vector3((i % 2 == 0 ? -0.08f : 0.08f), 0.36f, -0.55f + i * 0.13f), Quaternion.Euler(-25f, 0, (i % 2 == 0 ? 15f : -15f)), Vector3.one));
                    }
                    Part(partA, b, horn, "Thorns");
                    foreach (var p in new[] { new Vector3(-0.25f, -0.2f, 0.45f), new Vector3(0.25f, -0.2f, 0.45f), new Vector3(-0.25f, -0.2f, -0.45f), new Vector3(0.25f, -0.2f, -0.45f) })
                    {
                        var leg = new GameObject("Leg").transform; leg.SetParent(partA, false); leg.localPosition = p;
                        b = new MeshBuilder(); b.Tube(0.06f, 0.1f, -0.55f, 0f, 6, true, false);
                        Part(leg, b, hide, "LegMesh");
                        legs.Add(leg);
                    }
                    break;
                }
                case CreatureShape.AshWraith:
                {
                    Height = 2f;
                    var robe = AsciiMaterials.Surface("wraith_robe", new Color(0.4f, 0.38f, 0.45f), GlyphSet.Strokes, 26f, gain: 2.2f, twoSided: true);
                    var glow = AsciiMaterials.Surface("wraith_glow", AsciiMaterials.Palette.Abyss, GlyphSet.Digits, 40f, gain: 4f, emission: AsciiMaterials.Palette.Abyss * 1.6f);
                    partA = new GameObject("Robe").transform; partA.SetParent(root, false); partA.localPosition = new Vector3(0, 0.4f, 0);
                    var b = new MeshBuilder(); b.Tube(0.55f, 0.18f, 0f, 1.4f, 12, false, false);
                    b.Ellipsoid(new Vector3(0, 1.55f, 0), new Vector3(0.2f, 0.24f, 0.22f), 10, 7);
                    Part(partA, b, robe, "RobeMesh");
                    b = new MeshBuilder();
                    b.Ellipsoid(new Vector3(-0.07f, 1.57f, 0.18f), Vector3.one * 0.04f, 6, 4);
                    b.Ellipsoid(new Vector3(0.07f, 1.57f, 0.18f), Vector3.one * 0.04f, 6, 4);
                    Part(partA, b, glow, "Eyes");
                    // claws
                    partB = new GameObject("Arms").transform; partB.SetParent(partA, false); partB.localPosition = new Vector3(0, 1.15f, 0);
                    b = new MeshBuilder();
                    var arm = new MeshBuilder(); arm.Tube(0.03f, 0.06f, -0.7f, 0, 6, true, false);
                    b.Append(arm, Matrix4x4.TRS(new Vector3(-0.3f, 0, 0.1f), Quaternion.Euler(-40f, 0, 20f), Vector3.one));
                    b.Append(arm, Matrix4x4.TRS(new Vector3(0.3f, 0, 0.1f), Quaternion.Euler(-40f, 0, -20f), Vector3.one));
                    Part(partB, b, robe, "ArmMesh");
                    GlyphParticles.Create("AshTrail", partA, new Vector3(0, 0.1f, 0), new GlyphParticles.Spec
                    {
                        set = GlyphSet.Digits, color = AsciiMaterials.Palette.Abyss, rate = 10, lifetime = 1.4f, speed = 0.3f, size = 0.1f,
                        gravity = -0.1f, loop = true, world = true, shape = ParticleSystemShapeType.Circle, radius = 0.45f, intensity = 2.5f, maxParticles = 30
                    });
                    break;
                }
            }
        }

        public void Flash() { flash = 1f; }

        public void SetDissolve(float v) { foreach (var m in mats) m.SetFloat("_Dissolve", v); }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (flash > 0)
            {
                flash = Mathf.MoveTowards(flash, 0, dt * 5f);
                for (int i = 0; i < mats.Count; i++) mats[i].SetColor("_EmissionColor", baseEm[i] + Color.white * flash * 0.8f);
            }
            if (dead)
            {
                deathT += dt;
                float k = Mathf.Clamp01(deathT * 2.5f);
                if (shape == CreatureShape.Thornboar) root.localRotation = Quaternion.Euler(0, 0, 80f * k);
                else if (shape == CreatureShape.AshWraith) { root.localPosition = new Vector3(0, -0.4f * k, 0); root.localRotation = Quaternion.Euler(-70f * k, 0, 0); }
                else root.localScale = new Vector3(1f + 0.4f * k, 1f - 0.6f * k, 1f + 0.4f * k);
                return;
            }
            phase += dt * Mathf.Lerp(3f, 14f, speed01);
            float s = Mathf.Sin(phase);
            switch (shape)
            {
                case CreatureShape.Gloomling:
                {
                    float hop = Mathf.Abs(s);
                    root.localPosition = new Vector3(0, hop * 0.35f * Mathf.Max(0.2f, speed01), 0);
                    float squash = 1f - (1f - hop) * 0.25f;
                    partA.localScale = new Vector3(1f / Mathf.Sqrt(squash), squash, 1f / Mathf.Sqrt(squash)) * (attacking ? 1.15f : 1f);
                    break;
                }
                case CreatureShape.Thornboar:
                {
                    for (int i = 0; i < legs.Count; i++)
                        legs[i].localRotation = Quaternion.Euler(Mathf.Sin(phase + (i == 0 || i == 3 ? 0 : Mathf.PI)) * 35f * speed01, 0, 0);
                    partA.localPosition = new Vector3(0, 0.75f + Mathf.Abs(s) * 0.05f * speed01, 0);
                    partB.localRotation = Quaternion.Euler(attacking ? 25f : Mathf.Sin(Time.time * 2f) * 4f, 0, 0);
                    break;
                }
                case CreatureShape.AshWraith:
                {
                    root.localPosition = new Vector3(0, 0.3f + Mathf.Sin(Time.time * 1.8f) * 0.15f, 0);
                    partA.localRotation = Quaternion.Euler(10f * speed01 + (attacking ? 25f : 0), 0, Mathf.Sin(Time.time * 1.3f) * 4f);
                    partB.localRotation = Quaternion.Euler(attacking ? -70f : Mathf.Sin(Time.time * 2.4f) * 10f, 0, 0);
                    break;
                }
            }
        }

        void OnDestroy() { foreach (var m in mats) Destroy(m); }
    }
}
