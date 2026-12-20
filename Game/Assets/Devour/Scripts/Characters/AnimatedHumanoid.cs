using System.Collections.Generic;
using UnityEngine;

namespace Devour
{
    /// <summary>
    /// Real character: Quaternius "Universal Base Characters" + "Modular Outfits" (CC0) on one skeleton,
    /// animated with the Universal Animation Library 1 & 2 (CC0) through a Humanoid avatar.
    /// Every part is drawn with the ASCII shader in rest-pose space, so glyphs stick to the cloth.
    /// </summary>
    public class AnimatedHumanoid : HumanoidBody
    {
        // ------------------------------------------------------------------ shared resources
        static bool loaded, ok;
        static GameObject modelM, modelF;
        static RuntimeAnimatorController controller;
        static readonly Dictionary<string, Texture2D> texByMaterial = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, float> clipLength = new Dictionary<string, float>();

        [System.Serializable] class MapEntry { public string material; public string texture; }
        [System.Serializable] class Map { public MapEntry[] entries; }

        public static bool Available
        {
            get
            {
                if (loaded) return ok;
                loaded = true;
                modelM = Resources.Load<GameObject>("Characters/Devour_Character_M");
                modelF = Resources.Load<GameObject>("Characters/Devour_Character_F");
                controller = Resources.Load<RuntimeAnimatorController>("Characters/HeroAnimator");
                var json = Resources.Load<TextAsset>("Characters/Textures/material_textures");
                if (json != null)
                    foreach (var e in JsonUtility.FromJson<Map>(json.text).entries)
                    {
                        var t = Resources.Load<Texture2D>("Characters/Textures/" + e.texture);
                        if (t != null) texByMaterial[e.material] = t;
                    }
                if (controller != null)
                    foreach (var c in controller.animationClips) clipLength[c.name] = c.length;
                ok = modelM != null && controller != null;
                if (!ok) Debug.LogWarning("[Devour] animated characters missing, using procedural bodies");
                return ok;
            }
        }

        // ------------------------------------------------------------------ instance
        Animator anim;
        GameObject model;
        Transform head, handR, chest, spine;
        Transform weaponTip, hat;
        Vector3 hatOffset;
        Quaternion bindHeadRot = Quaternion.identity;
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly List<Material> instanced = new List<Material>();
        readonly List<Color> baseEmission = new List<Color>();
        HumanoidAction action;
        float actionStart, actionEnd, flash, airTime;
        string actionClip;
        bool deathPlayed, wasGrounded = true;

        public override bool IsAnimated => true;
        public override Transform WeaponTip => weaponTip != null ? weaponTip : handR;
        public override Transform Chest => chest != null ? chest : transform;
        public override HumanoidAction CurrentAction => Time.time < actionEnd ? action : HumanoidAction.None;
        public override float ActionProgress => actionEnd > actionStart ? Mathf.Clamp01((Time.time - actionStart) / (actionEnd - actionStart)) : 1f;
        public Animator Animator => anim;

        public static new AnimatedHumanoid Create(Transform parent, CharacterAppearance look)
        {
            var go = new GameObject("Body_" + look.name);
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<AnimatedHumanoid>();
            h.look = look;
            h.Rebuild();
            return h;
        }

        public override void Rebuild()
        {
            if (model != null) Destroy(model);
            foreach (var m in instanced) Destroy(m);
            instanced.Clear(); baseEmission.Clear(); renderers.Clear();
            deathPlayed = false;

            var src = look.sex == Sex.Female && modelF != null ? modelF : modelM;
            model = Instantiate(src, transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // the exported FBX faces -Z
            model.transform.localScale = new Vector3(look.build, 1f, look.build) * look.height;

            anim = model.GetComponent<Animator>();
            if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            head = anim.GetBoneTransform(HumanBodyBones.Head);
            handR = anim.GetBoneTransform(HumanBodyBones.RightHand);
            chest = anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? anim.GetBoneTransform(HumanBodyBones.Chest);
            spine = anim.GetBoneTransform(HumanBodyBones.Spine);

            ConfigureParts();
            if (head != null) bindHeadRot = head.rotation;
            AttachHeadwear();
            AttachWeapon();
            anim.Play(LocoState, 0, Random.value);
        }

        string LocoState => look.zombieGait ? "LocomotionZombie" : (look.weapon == Weapon.None ? "Locomotion" : "LocomotionArmed");

        // ------------------------------------------------------------------ parts & materials
        string HairMesh()
        {
            if (look.headwear == Headwear.Hood || look.headwear == Headwear.Helmet) return null;
            if (look.sex == Sex.Female)
                switch (look.hair) { case Hair.Long: return "Hair_Long"; case Hair.Buzzed: return "Hair_BuzzedFemale"; default: return "Hair_Buns"; }
            switch (look.hair) { case Hair.Long: return "Hair_Long"; case Hair.Buzzed: return "Hair_Buzzed"; case Hair.SimpleParted: return "Hair_SimpleParted"; default: return null; }
        }

        void ConfigureParts()
        {
            string hair = HairMesh();
            bool bare = look.outfit == Outfit.BareBody;
            string outfitPrefix = "Outfit_" + (look.outfit == Outfit.Ranger ? "Ranger" : "Peasant") + "_";
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string n = smr.gameObject.name;
                bool on;
                if (n.StartsWith("Outfit_")) on = !bare && n.StartsWith(outfitPrefix) && (!n.Contains("Head_Hood") || look.headwear == Headwear.Hood);
                else if (n == "Body_Full") on = bare;
                else if (n == "Part_Head" || n == "Part_Eyes") on = !bare;
                else if (n.StartsWith("Eyebrows")) on = true;
                else if (n == "Hair_Beard") on = look.beard && look.sex == Sex.Male;
                else if (n.StartsWith("Hair_")) on = n == hair;
                else on = true;
                smr.gameObject.SetActive(on);
                if (!on) continue;
                smr.updateWhenOffscreen = false;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var mats = smr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = AsciiFor(mats[i] != null ? mats[i].name : "", n);
                smr.sharedMaterials = mats;
                renderers.Add(smr);
            }
        }

        Material AsciiFor(string srcName, string meshName)
        {
            string mat = srcName.Replace(" (Instance)", "").Split('.')[0];
            texByMaterial.TryGetValue(mat, out var tex);
            Color tint; GlyphSet set; float gain = 3.4f, density = 58f, lumBias = 0.2f;
            Color emission = Color.black;
            if (mat.StartsWith("MI_Regular") || mat.StartsWith("MI_Superhero"))
            {
                // skin: the creator's skin tone (or the monster's hide colour for bare bodies)
                tint = (look.outfit == Outfit.BareBody ? look.cloth : look.Skin) * 1.3f;
                tex = null; set = look.outfit == Outfit.BareBody ? look.clothGlyphs : GlyphSet.Strokes; density = 70f;
            }
            else if (mat.StartsWith("MI_Hair"))
            {
                tint = Color.Lerp(Color.white, look.hatColor, 0.3f) * 1.3f; set = GlyphSet.Strokes; gain = 3.4f;
            }
            else if (mat.StartsWith("MI_Eyes"))
            {
                tint = Color.white; set = GlyphSet.Classic; emission = new Color(0.4f, 0.35f, 0.3f);
            }
            else
            {
                // clothing: texture colours pushed toward the creator's robe colour, accent emission
                tint = Color.Lerp(Color.white, look.cloth, 0.6f) * 2.4f; set = look.clothGlyphs;
            }
            string key = $"anim_{mat}_{ColorUtility.ToHtmlStringRGB(tint)}_{(int)set}";
            var m = AsciiMaterials.Skinned(key, tint, tex, set, density, gain, lumBias, emission);
            m.SetFloat("_LumMax", 0.72f);                          // stay below the blocky glyphs (# @ M)
            m.SetFloat("_LumScale", 0.9f);
            m.SetColor("_RimColor", new Color(0.55f, 0.6f, 0.7f));  // bright silhouette edge, like the reference
            m.SetFloat("_FillAmount", 0.015f);                     // near-black base between glyphs
            return m;
        }

        void AttachHeadwear()
        {
            if (head == null) return;
            var b = new MeshBuilder();
            Material mat;
            float scale = look.height;
            if (look.headwear == Headwear.StrawKasa)
            {
                b.Hat(0.42f, 0.17f, 28);
                mat = AsciiMaterials.Surface($"hat_{ColorUtility.ToHtmlStringRGB(look.hatColor)}", look.hatColor, GlyphSet.Strokes, 36f, gain: 3.5f, lumBias: 0.25f);
            }
            else if (look.headwear == Headwear.Helmet)
            {
                b.Ellipsoid(new Vector3(0, -0.02f, 0), new Vector3(0.14f, 0.12f, 0.15f), 10, 6);
                b.Tube(0.012f, 0.002f, 0.06f, 0.24f, 6, false, false);
                mat = AsciiMaterials.Surface($"helmet_{ColorUtility.ToHtmlStringRGB(look.accent)}", look.accent, GlyphSet.Classic, 44f, gain: 3.2f, emission: look.accent * 0.2f, lumBias: 0.2f);
            }
            else return;
            var go = new GameObject("Headwear");
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh("headwear");
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            renderers.Add(mr);
            // follows the head every frame (LateUpdate) but keeps mostly upright, like a real kasa
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * scale;
            hat = go.transform;
            hatOffset = head.InverseTransformVector(transform.up * (look.headwear == Headwear.StrawKasa ? 0.2f : 0.13f) * scale);
        }

        void AttachWeapon()
        {
            weaponTip = null;
            if (handR == null || look.weapon == Weapon.None) return;
            var b = new MeshBuilder();
            var gripB = new MeshBuilder();
            float len;
            Material bladeMat = AsciiMaterials.Surface("blade", new Color(0.8f, 0.9f, 1f), GlyphSet.Strokes, 60f, gain: 3f, emission: new Color(0.1f, 0.25f, 0.6f));
            switch (look.weapon)
            {
                case Weapon.Club:
                    len = 1.1f; b.Tube(0.05f, 0.14f, -0.1f, len, 8, true, true); bladeMat = Props.BarkMat; break;
                case Weapon.Spear:
                    len = 1.7f; b.Tube(0.02f, 0.02f, -0.5f, len - 0.3f, 6, true, true); b.Tube(0.04f, 0f, len - 0.3f, len, 6, true, false); break;
                default:
                    len = 1.0f;
                    b.Box(new Vector3(0, len * 0.5f + 0.1f, 0), new Vector3(0.045f, len, 0.012f));
                    gripB.Tube(0.018f, 0.018f, -0.12f, 0.09f, 6, true, true);
                    gripB.Box(new Vector3(0, 0.1f, 0), new Vector3(0.12f, 0.02f, 0.05f));
                    break;
            }
            var w = new GameObject("Weapon");
            w.AddComponent<MeshFilter>().sharedMesh = b.ToMesh("weapon");
            var mr = w.AddComponent<MeshRenderer>(); mr.sharedMaterial = bladeMat; renderers.Add(mr);
            if (gripB.V.Count > 0)
            {
                var g = new GameObject("Grip"); g.transform.SetParent(w.transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = gripB.ToMesh("grip");
                var gmr = g.AddComponent<MeshRenderer>();
                gmr.sharedMaterial = AsciiMaterials.Surface($"grip_{ColorUtility.ToHtmlStringRGB(look.accent)}", look.accent, GlyphSet.Classic, 50f, gain: 3f, emission: look.accent * 0.25f);
                renderers.Add(gmr);
            }
            // Grip from the hand's own bones: fingers wrap the hilt, blade leaves the fist on the thumb side.
            var mid = anim.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            var thumb = anim.GetBoneTransform(HumanBodyBones.RightThumbProximal);
            Vector3 finger = mid != null ? (mid.position - handR.position).normalized : -transform.up;
            Vector3 toThumb = thumb != null ? (thumb.position - handR.position) : transform.forward;
            Vector3 palmN = Vector3.Cross(finger, toThumb).normalized;
            Vector3 blade = Vector3.Cross(palmN, finger).normalized;
            if (Vector3.Dot(blade, toThumb) < 0) blade = -blade;
            w.transform.rotation = Quaternion.LookRotation(palmN, blade);          // local +Y = blade, +Z = flat of the blade
            w.transform.position = handR.position + finger * 0.075f * look.height; // in the middle of the fist
            w.transform.SetParent(handR, true);
            weaponTip = new GameObject("Tip").transform;
            weaponTip.SetParent(w.transform, false);
            weaponTip.localPosition = new Vector3(0, len, 0);
        }

        // ------------------------------------------------------------------ actions
        float ClipLen(string clip) => clipLength.TryGetValue(clip, out var l) ? l : 1f;

        public override void PlayClip(string clip, float fade = 0.08f, float startTime = 0f, float duration = 0f)
        {
            if (anim == null || dead) return;
            anim.CrossFadeInFixedTime(clip, fade, 0, startTime);
            actionClip = clip;
            actionStart = Time.time;
            actionEnd = Time.time + (duration > 0 ? duration : Mathf.Max(0.1f, ClipLen(clip) - startTime));
            if (action == HumanoidAction.None || action == HumanoidAction.Devour) action = HumanoidAction.LightAttack;
        }

        public override void Play(HumanoidAction a, float duration)
        {
            if (anim == null || dead) return;
            if (a == HumanoidAction.None)
            {
                action = HumanoidAction.None; actionEnd = 0;
                anim.CrossFadeInFixedTime(LocoState, 0.15f);
                return;
            }
            string clip;
            float start = 0f;
            switch (a)
            {
                case HumanoidAction.LightAttack: clip = look.zombieGait ? "Zombie_Scratch" : "Sword_Regular_A"; break;
                case HumanoidAction.HeavyAttack: clip = look.zombieGait ? "Melee_Hook" : "Sword_Heavy_Combo"; start = look.zombieGait ? 0 : 2.2f; break;
                case HumanoidAction.Hurt: clip = Random.value < 0.5f ? "Hit_Chest" : "Hit_Head"; break;
                case HumanoidAction.Cast: clip = "Spell_Simple_Shoot"; break;
                case HumanoidAction.Dash: clip = "Roll"; break;
                case HumanoidAction.Devour: clip = "Consume"; break;
                default: return;
            }
            // a hurt flinch never interrupts an attack in progress
            if (a == HumanoidAction.Hurt && CurrentAction != HumanoidAction.None && CurrentAction != HumanoidAction.Hurt) return;
            PlayClip(clip, 0.08f, start, a == HumanoidAction.Devour ? 999f : duration);
            action = a;
        }

        public override void Flash() { flash = 1f; }

        public override void SetDissolve(float v)
        {
            EnsureInstanced();
            foreach (var m in instanced) m.SetFloat("_Dissolve", v);
        }

        void EnsureInstanced()
        {
            if (instanced.Count > 0) return;
            foreach (var r in renderers)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = AsciiMaterials.Instance(mats[i]);
                    mats[i] = m; instanced.Add(m); baseEmission.Add(m.GetColor("_EmissionColor"));
                }
                r.sharedMaterials = mats;
            }
        }

        void Update()
        {
            if (anim == null) return;
            anim.SetFloat("Speed", speedMs, 0.08f, Time.deltaTime);

            if (dead)
            {
                if (!deathPlayed) { deathPlayed = true; anim.CrossFadeInFixedTime("Death01", 0.1f); }
                return;
            }
            if (deathPlayed) { deathPlayed = false; anim.Play("LayToIdle", 0, 0); actionStart = Time.time; actionEnd = Time.time + ClipLen("LayToIdle"); action = HumanoidAction.Cast; }

            // airborne / landing
            airTime = grounded ? 0 : airTime + Time.deltaTime;
            bool acting = Time.time < actionEnd;
            if (!acting)
            {
                if (airTime > 0.12f && wasGrounded) { anim.CrossFadeInFixedTime("Jump_Loop", 0.12f); wasGrounded = false; }
                else if (grounded && !wasGrounded) { anim.CrossFadeInFixedTime("Jump_Land", 0.05f); actionStart = Time.time; actionEnd = Time.time + 0.3f; action = HumanoidAction.Hurt; wasGrounded = true; }
            }
            else wasGrounded = grounded || wasGrounded;

            // action finished -> back to locomotion
            if (action != HumanoidAction.None && Time.time >= actionEnd && action != HumanoidAction.Devour)
            {
                action = HumanoidAction.None;
                if (grounded) anim.CrossFadeInFixedTime(LocoState, 0.18f);
            }

            if (flash > 0)
            {
                EnsureInstanced();
                flash = Mathf.MoveTowards(flash, 0, Time.deltaTime * 5f);
                for (int i = 0; i < instanced.Count; i++) instanced[i].SetColor("_EmissionColor", baseEmission[i] + Color.white * flash * 0.8f);
            }
        }

        void LateUpdate()
        {
            if (hat != null && head != null)
            {
                hat.position = head.position + head.TransformVector(hatOffset);
                var tilt = Quaternion.FromToRotation(transform.up, head.rotation * Quaternion.Inverse(bindHeadRot) * transform.up);
                hat.rotation = Quaternion.Slerp(Quaternion.identity, tilt, 0.35f) * transform.rotation;
            }
            // the hunger hunches him and makes his head twitch, layered on top of any clip
            if (hunger > 0.01f && !dead && spine != null && head != null)
            {
                spine.localRotation *= Quaternion.Euler(hunger * 14f, 0, 0);
                head.localRotation *= Quaternion.Euler(hunger * Mathf.Sin(Time.time * 37f) * 5f, hunger * Mathf.Sin(Time.time * 23f) * 7f, 0);
            }
        }

        void OnDestroy() { foreach (var m in instanced) Destroy(m); }
    }
}
