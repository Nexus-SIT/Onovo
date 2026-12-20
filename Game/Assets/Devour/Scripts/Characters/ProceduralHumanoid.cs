using System.Collections.Generic;
using UnityEngine;

namespace Devour
{
    public enum HumanoidAction { None, LightAttack, HeavyAttack, Devour, Hurt, Cast, Dash }

    /// <summary>
    /// A humanoid built from glyph-textured primitives, with a joint hierarchy and fully procedural
    /// animation (walk/run cycle, attacks, devour hunch, hurt, death). No Animator, no clips:
    /// cheap on CPU and lets the creator rebuild the body instantly.
    /// </summary>
    public class ProceduralHumanoid : HumanoidBody
    {

        Transform body, hips, spine, chest, neck, head, hatPivot;
        Transform shL, shR, elL, elR, handL, handR, hipL, hipR, knL, knR;
        Transform weaponTf, scarfTail;
        Transform weaponTip;
        public override Transform WeaponTip => weaponTip;
        public override Transform Chest => chest;
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly List<Material> instancedMats = new List<Material>();
        readonly List<Color> baseEmission = new List<Color>();

        float phase, actionT, actionDur, deathT, flash;
        HumanoidAction action;
        float h; // height scale

        public override HumanoidAction CurrentAction => action;
        public override float ActionProgress => actionDur > 0 ? Mathf.Clamp01(actionT / actionDur) : 1f;

        public static new ProceduralHumanoid Create(Transform parent, CharacterAppearance look)
        {
            var go = new GameObject("Body_" + look.name);
            go.transform.SetParent(parent, false);
            var hm = go.AddComponent<ProceduralHumanoid>();
            hm.look = look;
            hm.Rebuild();
            return hm;
        }

        public override void Rebuild()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
            renderers.Clear();
            foreach (var m in instancedMats) Destroy(m);
            instancedMats.Clear();
            baseEmission.Clear();
            BuildBody();
        }

        // ---------------------------------------------------------------- construction
        Material Mat(string part, Color c, GlyphSet set, float density, float gain = 2.3f, Color emission = default)
        {
            string key = $"hum_{part}_{ColorUtility.ToHtmlStringRGB(c)}_{(int)set}_{density}";
            return AsciiMaterials.Surface(key, c, set, density, gain: gain * 1.35f, emission: emission, fill: 0.05f, jitter: 1.2f, lumBias: 0.22f);
        }

        Transform Joint(string name, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        void Part(Transform parent, MeshBuilder b, Material mat, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            renderers.Add(mr);
        }

        void BuildBody()
        {
            var L = look;
            h = L.height;
            float w = L.build;
            const float D = 44f; // glyphs per metre on characters: small, dense, like the reference

            var skin = Mat("skin", L.Skin, GlyphSet.Classic, D, 2.0f);
            var cloth = Mat("cloth", L.cloth, L.clothGlyphs, D);
            var accent = Mat("accent", L.accent, GlyphSet.Classic, D, 2.6f, L.accent * 0.25f);
            var pants = Mat("pants", L.pants, L.clothGlyphs, D);
            var dark = Mat("dark", new Color(0.25f, 0.25f, 0.28f), GlyphSet.Strokes, D, 1.8f);
            var hatM = Mat("hat", L.hatColor, GlyphSet.Strokes, 36f, 2.6f);

            body = Joint("Body", transform, Vector3.zero);
            hips = Joint("Hips", body, new Vector3(0, 0.95f * h, 0));
            spine = Joint("Spine", hips, new Vector3(0, 0.08f * h, 0));
            chest = Joint("Chest", spine, new Vector3(0, 0.22f * h, 0));
            neck = Joint("Neck", chest, new Vector3(0, 0.26f * h, 0));
            head = Joint("Head", neck, new Vector3(0, 0.08f * h, 0));

            // torso
            var b = new MeshBuilder();
            b.Tube(0.15f * w, 0.17f * w, -0.06f * h, 0.22f * h, 10, true, false, new Vector2(1f, 0.7f));
            Part(spine, b, cloth, "Abdomen");
            b = new MeshBuilder();
            b.Tube(0.17f * w, 0.2f * w, 0f, 0.26f * h, 10, false, true, new Vector2(1f, 0.68f));
            Part(chest, b, cloth, "Torso");
            // sash / belt (red accent like the reference)
            b = new MeshBuilder();
            b.Tube(0.165f * w, 0.165f * w, 0.0f, 0.07f * h, 12, false, false, new Vector2(1.02f, 0.72f));
            Part(spine, b, accent, "Sash");
            // skirt / hakama flare (wide at the bottom)
            var outer = new MeshBuilder();
            outer.Tube(0.29f * w, 0.17f * w, -0.44f * h, 0f, 12, false, false, new Vector2(1f, 0.8f));
            Part(hips, outer, pants, "Hakama");

            if (L.armor)
            {
                b = new MeshBuilder();
                b.Ellipsoid(new Vector3(0, 0.05f, 0), new Vector3(0.12f, 0.06f, 0.11f), 8, 4);
                var shoulderPad = b;
                var padL = new MeshBuilder(); padL.Append(shoulderPad, Matrix4x4.TRS(new Vector3(-0.21f * w, 0.24f * h, 0), Quaternion.Euler(0, 0, 25f), Vector3.one));
                padL.Append(shoulderPad, Matrix4x4.TRS(new Vector3(0.21f * w, 0.24f * h, 0), Quaternion.Euler(0, 0, -25f), Vector3.one));
                Part(chest, padL, dark, "ShoulderPads");
                // chest lacing in accent colour
                b = new MeshBuilder();
                b.Tube(0.205f * w, 0.205f * w, 0.12f * h, 0.15f * h, 12, false, false, new Vector2(1f, 0.69f));
                Part(chest, b, accent, "ChestCord");
            }

            // head
            b = new MeshBuilder();
            b.Ellipsoid(new Vector3(0, 0.12f * h, 0.01f), new Vector3(0.1f, 0.125f, 0.11f) * Mathf.Lerp(1f, h, 0.4f), 10, 7);
            b.Tube(0.05f, 0.05f, -0.06f, 0.04f, 8, false, false);
            Part(head, b, skin, "Head");

            // headwear
            hatPivot = Joint("Headwear", head, new Vector3(0, 0.2f * h, 0));
            switch (L.headwear)
            {
                case Headwear.StrawKasa:
                    b = new MeshBuilder(); b.Hat(0.42f, 0.17f, 28);
                    hatPivot.localPosition = new Vector3(0, 0.17f * h, 0);
                    Part(hatPivot, b, hatM, "Kasa");
                    break;
                case Headwear.Hood:
                    b = new MeshBuilder(); b.Ellipsoid(new Vector3(0, -0.04f, -0.02f), new Vector3(0.14f, 0.15f, 0.15f), 10, 7);
                    Part(hatPivot, b, Mat("hood", L.hatColor, GlyphSet.Strokes, D), "Hood");
                    break;
                case Headwear.Topknot:
                    b = new MeshBuilder(); b.Ellipsoid(new Vector3(0, -0.05f, -0.01f), new Vector3(0.105f, 0.07f, 0.115f), 10, 5);
                    b.Ellipsoid(new Vector3(0, 0.04f, -0.06f), new Vector3(0.035f, 0.05f, 0.035f), 6, 4);
                    Part(hatPivot, b, Mat("hair", new Color(0.12f, 0.1f, 0.1f), GlyphSet.Strokes, D, 2.8f), "Hair");
                    break;
                case Headwear.Helmet:
                    b = new MeshBuilder(); b.Ellipsoid(new Vector3(0, -0.04f, 0), new Vector3(0.13f, 0.11f, 0.13f), 10, 6);
                    b.Tube(0.012f, 0.002f, 0.05f, 0.22f, 6, false, false);
                    Part(hatPivot, b, Mat("helmet", L.accent, GlyphSet.Classic, D, 2.8f, L.accent * 0.2f), "Helmet");
                    break;
            }

            // scarf trailing behind (animated)
            if (L.scarf)
            {
                b = new MeshBuilder(); b.Tube(0.075f, 0.08f, -0.05f, 0.03f, 10, false, false);
                Part(neck, b, accent, "ScarfWrap");
                scarfTail = Joint("ScarfTail", neck, new Vector3(0.06f, 0f, -0.07f));
                b = new MeshBuilder(); b.Box(new Vector3(0, -0.28f, 0), new Vector3(0.08f, 0.56f, 0.012f));
                Part(scarfTail, b, accent, "ScarfTailMesh");
            }

            // arms
            shL = Joint("ShoulderL", chest, new Vector3(-0.22f * w, 0.22f * h, 0));
            shR = Joint("ShoulderR", chest, new Vector3(0.22f * w, 0.22f * h, 0));
            elL = Joint("ElbowL", shL, new Vector3(0, -0.29f * h, 0));
            elR = Joint("ElbowR", shR, new Vector3(0, -0.29f * h, 0));
            handL = Joint("HandL", elL, new Vector3(0, -0.27f * h, 0));
            handR = Joint("HandR", elR, new Vector3(0, -0.27f * h, 0));
            foreach (var (sh, el, hand) in new[] { (shL, elL, handL), (shR, elR, handR) })
            {
                b = new MeshBuilder(); b.Tube(0.065f * w, 0.075f * w, -0.3f * h, 0.02f, 8, true, true);
                Part(sh, b, cloth, "UpperArm");
                b = new MeshBuilder(); b.Tube(0.045f * w, 0.062f * w, -0.27f * h, 0f, 8, true, true);
                Part(el, b, L.armor ? dark : cloth, "Forearm");
                b = new MeshBuilder(); b.Ellipsoid(new Vector3(0, -0.04f, 0), new Vector3(0.04f, 0.06f, 0.03f), 6, 4);
                Part(hand, b, skin, "Hand");
            }

            // legs
            hipL = Joint("HipL", hips, new Vector3(-0.1f * w, -0.02f, 0));
            hipR = Joint("HipR", hips, new Vector3(0.1f * w, -0.02f, 0));
            knL = Joint("KneeL", hipL, new Vector3(0, -0.45f * h, 0));
            knR = Joint("KneeR", hipR, new Vector3(0, -0.45f * h, 0));
            foreach (var (hip, kn) in new[] { (hipL, knL), (hipR, knR) })
            {
                b = new MeshBuilder(); b.Tube(0.07f * w, 0.09f * w, -0.45f * h, 0f, 8, false, false);
                Part(hip, b, pants, "Thigh");
                b = new MeshBuilder(); b.Tube(0.05f * w, 0.068f * w, -0.44f * h, 0f, 8, false, false);
                b.Box(new Vector3(0, -0.47f * h, 0.05f), new Vector3(0.09f, 0.06f, 0.22f)); // foot
                Part(kn, b, dark, "Shin");
            }

            // weapon
            if (L.weapon != Weapon.None)
            {
                weaponTf = Joint("Weapon", handR, new Vector3(0, -0.06f, 0));
                weaponTf.localRotation = Quaternion.Euler(90f, 0, 0);
                b = new MeshBuilder();
                float len = 0.95f;
                Material bladeMat = AsciiMaterials.Surface("blade", new Color(0.8f, 0.9f, 1f), GlyphSet.Strokes, 60f, gain: 3f, emission: new Color(0.1f, 0.25f, 0.6f));
                switch (L.weapon)
                {
                    case Weapon.Sword:
                        b.Box(new Vector3(0, len * 0.5f + 0.12f, 0), new Vector3(0.045f, len, 0.012f));
                        var grip = new MeshBuilder(); grip.Tube(0.018f, 0.018f, -0.14f, 0.1f, 6, true, true);
                        grip.Box(new Vector3(0, 0.11f, 0), new Vector3(0.12f, 0.02f, 0.05f));
                        Part(weaponTf, grip, accent, "Grip");
                        break;
                    case Weapon.Spear:
                        len = 1.9f;
                        b.Tube(0.02f, 0.02f, -0.6f, len - 0.6f, 6, true, true);
                        b.Tube(0.04f, 0.0f, len - 0.6f, len - 0.3f, 6, true, false);
                        break;
                    case Weapon.Club:
                        len = 1.2f;
                        b.Tube(0.05f, 0.14f, -0.1f, len, 8, true, true);
                        bladeMat = Props.BarkMat;
                        break;
                }
                Part(weaponTf, b, bladeMat, "Blade");
                weaponTip = Joint("Tip", weaponTf, new Vector3(0, len, 0));
            }
            else weaponTip = handR;
        }

        // ---------------------------------------------------------------- actions
        public override void Play(HumanoidAction a, float duration)
        {
            action = a; actionT = 0; actionDur = duration;
        }

        public override void Flash() { flash = 1f; }

        public override void SetDissolve(float v)
        {
            if (instancedMats.Count == 0)
                foreach (var r in renderers) { var m = AsciiMaterials.Instance(r.sharedMaterial); r.sharedMaterial = m; instancedMats.Add(m); baseEmission.Add(m.GetColor("_EmissionColor")); }
            foreach (var m in instancedMats) m.SetFloat("_Dissolve", v);
        }

        // ---------------------------------------------------------------- animation
        static Quaternion E(float x, float y, float z) => Quaternion.Euler(x, y, z);

        void LateUpdate()
        {
            if (hips == null) return;
            float dt = Time.deltaTime;
            actionT += dt;
            if (action != HumanoidAction.None && actionT >= actionDur && action != HumanoidAction.Devour) action = HumanoidAction.None;

            if (dead)
            {
                deathT += dt;
                float k = Mathf.Clamp01(deathT * 2.2f);
                body.localRotation = Quaternion.Slerp(Quaternion.identity, E(-85f, 0, 10f), k * k);
                body.localPosition = new Vector3(0, 0.15f * k, -0.2f * k);
                return;
            }

            float spd = speed01;
            phase += dt * Mathf.Lerp(5.5f, 11f, spd) * (spd > 0.05f ? 1f : 0f);
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float amp = Mathf.Lerp(0f, 1f, Mathf.Clamp01(spd * 2f));
            float runK = Mathf.Clamp01((spd - 0.5f) * 2f);
            float breathe = Mathf.Sin(Time.time * 2f) * 0.02f;

            // locomotion base pose
            float legSwing = Mathf.Lerp(28f, 50f, runK) * amp;
            hipL.localRotation = E(-s * legSwing, 0, 0);
            hipR.localRotation = E(s * legSwing, 0, 0);
            knL.localRotation = E(Mathf.Max(0, c) * Mathf.Lerp(35f, 80f, runK) * amp, 0, 0);
            knR.localRotation = E(Mathf.Max(0, -c) * Mathf.Lerp(35f, 80f, runK) * amp, 0, 0);
            float armSwing = Mathf.Lerp(25f, 45f, runK) * amp;
            shL.localRotation = E(s * armSwing, 0, 8f);
            shR.localRotation = E(-s * armSwing, 0, -8f);
            elL.localRotation = E(-20f - runK * 50f, 0, 0);
            elR.localRotation = E(-20f - runK * 50f, 0, 0);
            float lean = Mathf.Lerp(0, 16f, runK) + hunger * 25f;
            spine.localRotation = E(lean * 0.5f, s * 4f * amp, 0);
            chest.localRotation = E(lean * 0.5f + breathe * 20f, -s * 6f * amp, 0);
            neck.localRotation = E(-lean * 0.6f, 0, 0);
            head.localRotation = E(hunger * Mathf.Sin(Time.time * 37f) * 6f, hunger * Mathf.Sin(Time.time * 23f) * 8f, 0);
            hips.localPosition = new Vector3(0, 0.95f * h - Mathf.Abs(c) * 0.05f * amp - runK * 0.05f - hunger * 0.08f + breathe * 0.2f, 0);
            if (!grounded)
            {
                hipL.localRotation = E(-40f, 0, 0); knL.localRotation = E(70f, 0, 0);
                hipR.localRotation = E(10f, 0, 0); knR.localRotation = E(30f, 0, 0);
            }

            // sword held ready (idle guard)
            if (weaponTf != null && look.weapon == Weapon.Sword && action == HumanoidAction.None)
            {
                shR.localRotation = Quaternion.Slerp(shR.localRotation, E(-25f, 0, -15f), 0.6f);
                elR.localRotation = E(-55f, 0, 0);
            }

            // actions override
            float t = ActionProgress;
            switch (action)
            {
                case HumanoidAction.LightAttack:
                {
                    // wind-up (0-0.3), slash (0.3-0.55), recover
                    float wind = Mathf.SmoothStep(0, 1, t / 0.3f);
                    float slash = Mathf.SmoothStep(0, 1, (t - 0.3f) / 0.25f);
                    var up = E(-150f, -30f, -40f); var down = E(40f, 40f, 20f);
                    shR.localRotation = Quaternion.Slerp(Quaternion.Slerp(shR.localRotation, up, wind), down, slash);
                    elR.localRotation = E(-30f + slash * 25f, 0, 0);
                    chest.localRotation *= E(0, Mathf.Lerp(-25f, 35f, slash) * wind, 0);
                    break;
                }
                case HumanoidAction.HeavyAttack:
                {
                    float wind = Mathf.SmoothStep(0, 1, t / 0.45f);
                    float slam = Mathf.SmoothStep(0, 1, (t - 0.45f) / 0.18f);
                    var up = E(-175f, 0, -10f); var down = E(-20f, 0, -5f);
                    shR.localRotation = Quaternion.Slerp(Quaternion.Slerp(shR.localRotation, up, wind), down, slam);
                    shL.localRotation = Quaternion.Slerp(Quaternion.Slerp(shL.localRotation, E(-170f, 0, 15f), wind), E(-25f, 0, 10f), slam);
                    elR.localRotation = elL.localRotation = E(-15f, 0, 0);
                    spine.localRotation *= E(Mathf.Lerp(-12f, 28f, slam) * wind, 0, 0);
                    hips.localPosition -= new Vector3(0, slam * 0.12f, 0);
                    break;
                }
                case HumanoidAction.Devour:
                {
                    // hunched forward, both arms tearing, head jerking: feral
                    float k = Mathf.Clamp01(actionT * 4f);
                    spine.localRotation *= E(35f * k, 0, 0);
                    chest.localRotation *= E(20f * k, 0, 0);
                    neck.localRotation *= E(-30f * k, Mathf.Sin(Time.time * 30f) * 10f * k, 0);
                    shL.localRotation = Quaternion.Slerp(shL.localRotation, E(-70f + Mathf.Sin(Time.time * 18f) * 20f, 0, 20f), k);
                    shR.localRotation = Quaternion.Slerp(shR.localRotation, E(-70f + Mathf.Cos(Time.time * 18f) * 20f, 0, -20f), k);
                    hipL.localRotation = E(-70f * k, 0, 0); knL.localRotation = E(110f * k, 0, 0);
                    hipR.localRotation = E(-20f * k, 0, 0); knR.localRotation = E(100f * k, 0, 0);
                    hips.localPosition -= new Vector3(0, 0.4f * k * h, 0);
                    break;
                }
                case HumanoidAction.Hurt:
                {
                    float k = Mathf.Sin(t * Mathf.PI);
                    spine.localRotation *= E(-18f * k, 0, 6f * k);
                    head.localRotation *= E(-15f * k, 0, 0);
                    break;
                }
                case HumanoidAction.Cast:
                {
                    float k = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                    shR.localRotation = Quaternion.Slerp(shR.localRotation, E(-90f, 0, 0), k);
                    shL.localRotation = Quaternion.Slerp(shL.localRotation, E(-80f, 0, 20f), k * 0.6f);
                    elR.localRotation = E(-5f, 0, 0);
                    break;
                }
                case HumanoidAction.Dash:
                {
                    spine.localRotation *= E(30f, 0, 0);
                    shL.localRotation = E(50f, 0, 10f); shR.localRotation = E(50f, 0, -10f);
                    break;
                }
            }

            // scarf trails behind and flutters
            if (scarfTail != null)
                scarfTail.localRotation = E(-30f - spd * 50f + Mathf.Sin(Time.time * 7f) * 8f, Mathf.Sin(Time.time * 3f) * 12f, 0);

            // hit flash: brief bright glyphs
            if (flash > 0)
            {
                flash = Mathf.MoveTowards(flash, 0, dt * 5f);
                if (instancedMats.Count == 0) SetDissolve(0);
                for (int i = 0; i < instancedMats.Count; i++) instancedMats[i].SetColor("_EmissionColor", baseEmission[i] + Color.white * flash * 0.8f);
            }
        }

        void OnDestroy() { foreach (var m in instancedMats) Destroy(m); }
    }
}
