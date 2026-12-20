using System.Collections.Generic;
using UnityEngine;

namespace Devour
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        public CharacterAppearance Look { get; private set; }
        public HumanoidBody Body { get; private set; }
        public Health Health { get; private set; }
        public RankSystem Rank { get; private set; }
        public readonly List<AbilityId> Abilities = new List<AbilityId>();
        readonly Dictionary<AbilityId, float> cooldownUntil = new Dictionary<AbilityId, float>();
        public bool InputLocked;
        public Vector3 Center => transform.position + Vector3.up * 1.1f;

        CharacterController cc;
        Vector3 velocity;
        float yaw;
        float actionLockUntil, dashUntil, nextDash, comboWindowUntil;
        int combo;
        Vector3 dashDir;
        bool strikePending; float strikeAt; float strikeDamage, strikeRange, strikeArc; bool strikeHeavy;
        ParticleSystem bladeTrail;
        // animated sword moves (table in SwordMoves.cs)
        SwordMove move; float moveT0; string bufferedMove; readonly List<int> hitsDone = new List<int>(); bool recPlayed, inHitWindow;

        // jog / sprint speeds are the ones the clips were measured at, so the feet never slide
        const float WalkSpeed = 5.2f, RunSpeed = 8.2f, DashSpeed = 11f, Gravity = -22f, JumpSpeed = 7.5f;

        public static PlayerController Spawn(Transform at)
        {
            var go = new GameObject("Player");
            go.layer = 2; // Ignore Raycast: keeps the camera from colliding with the player
            go.transform.SetPositionAndRotation(at.position, at.rotation);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.45f; cc.slopeLimit = 50f;
            var p = go.AddComponent<PlayerController>();
            p.Init();
            return p;
        }

        void Init()
        {
            Instance = this;
            cc = GetComponent<CharacterController>();
            Look = CharacterAppearance.Load();
            Body = HumanoidBody.Create(transform, Look);
            Health = gameObject.AddComponent<Health>();
            Rank = gameObject.AddComponent<RankSystem>();
            Health.Init(Rank.MaxHealth);
            gameObject.AddComponent<DevourSystem>();
            yaw = transform.eulerAngles.y;
            Rank.RankUp += r =>
            {
                Health.SetMax(Rank.MaxHealth, true);
                GlyphParticles.Burst(Center, AsciiMaterials.Palette.Gold, 120, 6f, 0.15f, GlyphSet.Digits, -0.3f, 1.6f);
                Hud.Toast($"RANK UP  >>  {RankSystem.Names[r].ToUpper()}", AsciiMaterials.Palette.Gold, 4f);
                if (r == 2) StoryEvents.GrandmasterVision();
            };
            Health.Damaged += (a, from) => { Body.Flash(); Body.Play(HumanoidAction.Hurt, 0.3f); CameraRig.Shake(0.25f); };
            Health.Died += () => { Body.dead = true; Hud.Toast("YOU DIED  -  the hunger is not finished with you", AsciiMaterials.Palette.Blood, 4f); Invoke(nameof(Respawn), 4f); };
            AttachBladeTrail();
        }

        void AttachBladeTrail()
        {
            if (Body.WeaponTip == null) return;
            bladeTrail = GlyphParticles.Create("BladeTrail", Body.WeaponTip, Vector3.zero, new GlyphParticles.Spec
            {
                set = GlyphSet.Strokes, color = new Color(0.4f, 0.7f, 1f), rate = 0, lifetime = 0.35f, speed = 0.1f, size = 0.12f,
                loop = true, world = true, shape = ParticleSystemShapeType.Sphere, radius = 0.05f, intensity = 4f, maxParticles = 120
            });
        }

        public void ApplyAppearance(CharacterAppearance look)
        {
            Look = look;
            Body.look = look;
            Body.Rebuild();
            AttachBladeTrail();
        }

        void Respawn()
        {
            Body.dead = false;            // the animated body plays "LayToIdle": he wakes up again
            if (!Body.IsAnimated) { Body.Rebuild(); AttachBladeTrail(); }
            Health.SetMax(Rank.MaxHealth, true);
            cc.enabled = false;
            transform.position = GameBootstrap.Instance.World.PlayerSpawn.position;
            cc.enabled = true;
        }

        public void TakeHit(float dmg, Vector3 from)
        {
            if (Time.time < dashUntil) return; // dash i-frames
            if (Health.Damage(dmg, from))
            {
                GlyphParticles.Burst(Center, AsciiMaterials.Palette.Blood, 30, 3f, 0.1f, GlyphSet.Classic);
                Vector3 push = (transform.position - from); push.y = 0;
                velocity += push.normalized * 4f;
            }
        }

        public void Teleport(Vector3 pos)
        {
            cc.enabled = false; transform.position = pos; cc.enabled = true;
        }

        public bool Learn(AbilityId id)
        {
            if (id == AbilityId.None || Abilities.Contains(id)) return false;
            if (Abilities.Count >= 4) Abilities.RemoveAt(0);
            Abilities.Add(id);
            return true;
        }

        public float CooldownLeft(AbilityId id) => cooldownUntil.TryGetValue(id, out var t) ? Mathf.Max(0, t - Time.time) : 0;

        float PowerScale => (WeatherSystem.Instance != null && WeatherSystem.Instance.IsRaining) ? 0.5f : 1f;

        // ---------------------------------------------------------------- update
        void Update()
        {
            if (Health.IsDead) return;
            var cam = CameraRig.Instance;
            bool canAct = !InputLocked && Time.time >= actionLockUntil;
            Vector2 mv = InputLocked ? Vector2.zero : GameInput.Move;
            if (Body.IsAnimated) UpdateMove();

            // camera-relative move direction
            float camYaw = cam != null ? cam.Yaw : 0;
            Vector3 wish = Quaternion.Euler(0, camYaw, 0) * new Vector3(mv.x, 0, mv.y);
            bool sprint = GameInput.Sprint && mv.sqrMagnitude > 0.1f;
            float speed = (sprint ? RunSpeed : WalkSpeed) * mv.magnitude;
            if (Time.time < actionLockUntil) speed *= 0.15f;
            if (Body.CurrentAction == HumanoidAction.Devour) speed = 0;

            if (wish.sqrMagnitude > 0.01f && Time.time >= actionLockUntil)
                yaw = Mathf.MoveTowardsAngle(yaw, Quaternion.LookRotation(wish).eulerAngles.y, 720f * Time.deltaTime);

            Vector3 horiz = wish.normalized * speed;
            if (Time.time < dashUntil) horiz = dashDir * DashSpeed;
            horiz += LungeVelocity();

            // dash (double-tap Shift is sprint; a tap while moving dashes)
            if (canAct && GameInput.DashPressed && Time.time > nextDash && mv.sqrMagnitude > 0.1f)
            {
                dashDir = wish.normalized;
                dashUntil = Time.time + (Body.IsAnimated ? 0.38f : 0.18f);
                nextDash = Time.time + 0.75f;
                CancelMove();
                Body.Play(HumanoidAction.Dash, Body.IsAnimated ? 0.75f : 0.2f);
                GlyphParticles.Burst(Center, new Color(0.6f, 0.7f, 0.9f), 20, 1.5f, 0.1f, GlyphSet.Strokes, 0f, 0.4f);
            }

            if (cc.isGrounded)
            {
                velocity.y = -2f;
                if (canAct && GameInput.Jump) velocity.y = JumpSpeed;
            }
            velocity.y += Gravity * Time.deltaTime;
            velocity.x = Mathf.MoveTowards(velocity.x, 0, 10f * Time.deltaTime);
            velocity.z = Mathf.MoveTowards(velocity.z, 0, 10f * Time.deltaTime);
            cc.Move((horiz + velocity) * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0, yaw, 0);

            Body.speed01 = Time.time < dashUntil ? 1f : Mathf.Clamp01(new Vector2(horiz.x, horiz.z).magnitude / RunSpeed);
            Body.speedMs = move != null ? 0f : new Vector2(horiz.x, horiz.z).magnitude;
            Body.grounded = cc.isGrounded;
            Body.hunger = Mathf.Clamp01(Rank.Corruption / 100f) * 0.6f;

            // never fall out of the world
            if (transform.position.y < TerrainBuilder.Height(transform.position.x, transform.position.z) - 3f)
                Teleport(TerrainBuilder.Ground(transform.position.x, transform.position.z) + Vector3.up);

            // ---- combat: chaining inside a sword move ignores the action lock
            if (!InputLocked && move != null && (GameInput.LightAttack || GameInput.HeavyAttack))
            {
                bool light = GameInput.LightAttack;
                if (Time.time < MoveTime(move.chainUntil))
                {
                    string next = light ? move.nextLight : move.nextHeavy;
                    if (Time.time >= MoveTime(move.chainFrom)) StartMove(next); else bufferedMove = next;
                }
            }
            else if (canAct)
            {
                if (GameInput.LightAttack) LightAttack();
                else if (GameInput.HeavyAttack) HeavyAttack();
                else if (GameInput.Ability1) Cast(0);
                else if (GameInput.Ability2) Cast(1);
                else if (GameInput.Ability3) Cast(2);
                else if (GameInput.Ability4) Cast(3);
            }
            if (strikePending && Time.time >= strikeAt) { strikePending = false; ResolveStrike(strikeHeavy ? 1.2f : 0.5f, strikeHeavy ? 0.08f : 0.04f); }
            if (bladeTrail != null)
            {
                var em = bladeTrail.emission;
                bool swinging = Body.IsAnimated ? inHitWindow : (Body.CurrentAction == HumanoidAction.LightAttack || Body.CurrentAction == HumanoidAction.HeavyAttack);
                em.rateOverTime = swinging ? 160f : 0f;
            }
        }

        void FaceTarget()
        {
            var t = EnemyAI.Nearest(transform.position, 6f, true);
            if (t != null)
            {
                Vector3 d = t.transform.position - transform.position; d.y = 0;
                if (d.sqrMagnitude > 0.01f) yaw = Quaternion.LookRotation(d).eulerAngles.y;
            }
        }

        // ---------------------------------------------------------------- animated sword moves
        float MoveTime(float clipTime) => moveT0 + clipTime / move.speed;

        void StartMove(string id)
        {
            if (!SwordMove.All.TryGetValue(id, out var m)) return;
            move = m; moveT0 = Time.time; bufferedMove = null; hitsDone.Clear(); recPlayed = false;
            FaceTarget();
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            Body.PlayClip(m.clip, 0.06f, m.start, m.total / m.speed);
            actionLockUntil = MoveTime(m.moveAt);
        }

        void CancelMove() { move = null; bufferedMove = null; inHitWindow = false; }

        void UpdateMove()
        {
            inHitWindow = false;
            if (move == null) return;
            float now = Time.time;
            if (bufferedMove != null && now >= MoveTime(move.chainFrom)) { StartMove(bufferedMove); return; }
            for (int i = 0; i < move.hits.Length; i++)
            {
                var h = move.hits[i];
                if (now >= MoveTime(h[0]) && now <= MoveTime(h[1])) inHitWindow = true;
                if (!hitsDone.Contains(i) && now >= MoveTime(h[0]))
                {
                    hitsDone.Add(i);
                    strikeDamage = move.damage * h[2]; strikeRange = move.Range; strikeArc = move.Arc; strikeHeavy = move.kind != "light";
                    ResolveStrike(move.Knock, move.stop);
                }
            }
            if (!recPlayed && !string.IsNullOrEmpty(move.rec) && now >= MoveTime(move.strike))
            {
                recPlayed = true;
                Body.PlayClip(move.rec, 0.05f, 0f, (move.total - move.strike) / move.speed);
            }
            if (now >= MoveTime(move.total)) CancelMove();
        }

        Vector3 LungeVelocity()
        {
            if (move == null) return Vector3.zero;
            float now = Time.time;
            foreach (var l in move.lunges)
            {
                float a = MoveTime(l[0]), b = MoveTime(l[1]);
                if (now < a || now > b) continue;
                var t = EnemyAI.Nearest(transform.position, 8f, true);
                if (t != null && Vector3.Distance(t.transform.position, transform.position) < 1.25f + t.Radius) return Vector3.zero; // stop short of the target
                return transform.forward * (l[2] / Mathf.Max(0.05f, b - a));
            }
            return Vector3.zero;
        }

        public void DebugAttack(bool heavy) { if (heavy) HeavyAttack(); else LightAttack(); }

        void LightAttack()
        {
            if (Body.IsAnimated)
            {
                bool sprinting = GameInput.Sprint && GameInput.Move.sqrMagnitude > 0.1f;
                StartMove(sprinting || Time.time < dashUntil + 0.25f ? "dash" : "light1");
                return;
            }
            combo = Time.time < comboWindowUntil ? (combo + 1) % 3 : 0;
            float dur = combo == 2 ? 0.55f : 0.42f;
            FaceTarget();
            Body.Play(HumanoidAction.LightAttack, dur);
            actionLockUntil = Time.time + dur * 0.8f;
            comboWindowUntil = Time.time + dur + 0.35f;
            QueueStrike(dur * 0.45f, 14f * (combo == 2 ? 1.5f : 1f), 2.4f, 110f, false);
            velocity += transform.forward * 2.5f;
        }

        void HeavyAttack()
        {
            if (Body.IsAnimated) { StartMove("heavy1"); return; }
            FaceTarget();
            Body.Play(HumanoidAction.HeavyAttack, 0.8f);
            actionLockUntil = Time.time + 0.75f;
            QueueStrike(0.55f, 32f, 2.8f, 150f, true);
        }

        void QueueStrike(float delay, float dmg, float range, float arc, bool heavy)
        {
            strikePending = true; strikeAt = Time.time + delay; strikeDamage = dmg; strikeRange = range; strikeArc = arc; strikeHeavy = heavy;
        }

        void ResolveStrike(float knock, float stop)
        {
            float dmg = strikeDamage * Rank.DamageMultiplier;
            bool any = false;
            foreach (var e in EnemyAI.Active.ToArray())
            {
                if (e.IsDowned) continue;
                Vector3 d = e.transform.position - transform.position; d.y = 0;
                if (d.magnitude > strikeRange + e.Radius) continue;
                if (Vector3.Angle(transform.forward, d) > strikeArc * 0.5f) continue;
                e.TakeHit(dmg, transform.position, knock);
                any = true;
            }
            var tip = Body.WeaponTip != null ? Body.WeaponTip.position : Center + transform.forward;
            GlyphParticles.Burst(tip, new Color(0.45f, 0.75f, 1f), strikeHeavy ? 50 : 20, strikeHeavy ? 5f : 3f, 0.11f, GlyphSet.Strokes, 0.2f, 0.45f);
            if (strikeHeavy) CameraRig.Shake(0.35f);
            if (any) { CameraRig.Shake(0.15f); HitStop.Do(stop); }
        }

        void Cast(int slot)
        {
            if (slot >= Abilities.Count) return;
            var id = Abilities[slot];
            if (CooldownLeft(id) > 0) return;
            var def = AbilityDef.All[id];
            cooldownUntil[id] = Time.time + def.cooldown;
            CancelMove();
            float p = PowerScale * Rank.DamageMultiplier;
            FaceTarget();
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            Vector3 fwd = transform.forward;
            switch (id)
            {
                case AbilityId.AcidSpit:
                    if (Body.IsAnimated) Body.PlayClip("OverhandThrow", 0.05f, 0.25f, 0.6f); else Body.Play(HumanoidAction.Cast, 0.35f);
                    actionLockUntil = Time.time + 0.25f;
                    Projectile.Fire(Center + fwd * 0.6f + Vector3.up * 0.3f, fwd * 16f + Vector3.up * 2.5f, 22f * p, true, def.color);
                    break;
                case AbilityId.BoarCharge:
                    Body.Play(HumanoidAction.Dash, 0.6f);
                    dashDir = fwd; dashUntil = Time.time + 0.55f; actionLockUntil = Time.time + 0.6f;
                    StartCoroutine(ChargeHits(0.55f, 30f * p));
                    break;
                case AbilityId.ShadowStep:
                {
                    var t = EnemyAI.Nearest(transform.position, 15f, true);
                    GlyphParticles.Burst(Center, def.color, 60, 2f, 0.12f, GlyphSet.Digits, -0.2f, 0.8f);
                    if (t != null)
                    {
                        var behind = t.transform.position - t.transform.forward * 1.6f;
                        Teleport(TerrainBuilder.Ground(behind.x, behind.z) + Vector3.up * 0.1f);
                        Vector3 d = t.transform.position - transform.position; d.y = 0;
                        yaw = Quaternion.LookRotation(d).eulerAngles.y;
                        t.TakeHit(18f * p, transform.position, 0.3f);
                    }
                    else Teleport(transform.position + fwd * 8f);
                    GlyphParticles.Burst(Center, def.color, 60, 2f, 0.12f, GlyphSet.Digits, -0.2f, 0.8f);
                    break;
                }
                case AbilityId.SunguardLance:
                {
                    Body.Play(HumanoidAction.Cast, 0.4f);
                    actionLockUntil = Time.time + 0.35f;
                    for (int i = 1; i <= 8; i++)
                        GlyphParticles.Burst(Center + fwd * i * 1.1f, def.color, 12, 1f, 0.13f, GlyphSet.Strokes, 0f, 0.5f);
                    foreach (var e in EnemyAI.Active.ToArray())
                    {
                        if (e.IsDowned) continue;
                        Vector3 d = e.transform.position - transform.position; d.y = 0;
                        float along = Vector3.Dot(d, fwd);
                        if (along > 0 && along < 9f && (d - fwd * along).magnitude < 1.2f + e.Radius) e.TakeHit(38f * p, transform.position, 0.8f);
                    }
                    break;
                }
                case AbilityId.TrollSlam:
                    Body.Play(HumanoidAction.HeavyAttack, 0.7f);
                    actionLockUntil = Time.time + 0.7f;
                    velocity.y = 6f;
                    StartCoroutine(SlamLater(0.55f, 45f * p));
                    break;
            }
            Hud.Flash(def.name.ToUpper(), def.color);
        }

        System.Collections.IEnumerator ChargeHits(float dur, float dmg)
        {
            var hit = new HashSet<EnemyAI>();
            float end = Time.time + dur;
            while (Time.time < end)
            {
                foreach (var e in EnemyAI.Active.ToArray())
                    if (!e.IsDowned && !hit.Contains(e) && Vector3.Distance(e.transform.position, transform.position) < 1.6f + e.Radius)
                    { hit.Add(e); e.TakeHit(dmg, transform.position, 1.5f); CameraRig.Shake(0.2f); }
                GlyphParticles.Burst(transform.position + Vector3.up * 0.3f, new Color(1f, 0.6f, 0.3f), 4, 1f, 0.1f, GlyphSet.Classic, 0.5f, 0.4f);
                yield return null;
            }
        }

        System.Collections.IEnumerator SlamLater(float delay, float dmg)
        {
            yield return new WaitForSeconds(delay);
            GlyphParticles.Burst(transform.position + Vector3.up * 0.2f, new Color(0.6f, 0.9f, 0.4f), 140, 8f, 0.16f, GlyphSet.Classic, 1f, 0.9f);
            CameraRig.Shake(0.6f);
            foreach (var e in EnemyAI.Active.ToArray())
                if (!e.IsDowned && Vector3.Distance(e.transform.position, transform.position) < 5f) e.TakeHit(dmg, transform.position, 2.5f);
        }
    }
}
