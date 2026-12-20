using System.Collections.Generic;
using UnityEngine;

namespace Devour
{
    /// <summary>
    /// Lightweight enemy brain: wander -> chase -> telegraphed attack. At 0 HP the enemy is DOWNED
    /// (not dead) for a few seconds, glowing purple, so the player can devour it.
    /// Movement is kinematic and snapped to the terrain height: no physics cost per enemy.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        public static readonly List<EnemyAI> Active = new List<EnemyAI>();

        public EnemyDef Def { get; private set; }
        public Health Health { get; private set; }
        public bool IsDowned { get; private set; }
        public float Radius => Def.radius;
        public Vector3 Center => transform.position + Vector3.up * (bodyHeight * 0.5f);
        public System.Action<EnemyAI> OnGone;

        enum State { Wander, Chase, Windup, Recover, Charging, Downed }
        State state;
        float stateUntil, nextAttack, downedUntil, bodyHeight = 1.6f;
        Vector3 home, wanderTarget, knock, chargeDir;
        HumanoidBody human;
        CreatureBody creature;
        ParticleSystem downedAura;
        bool consumed;

        public static EnemyAI Spawn(EnemyDef def, Vector3 pos)
        {
            var go = new GameObject(def.displayName);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            var e = go.AddComponent<EnemyAI>();
            e.Setup(def);
            return e;
        }

        void Setup(EnemyDef def)
        {
            Def = def;
            home = transform.position;
            wanderTarget = home;
            Health = gameObject.AddComponent<Health>();
            Health.Init(def.hp);
            if (def.humanoid)
            {
                var look = def.appearance();
                human = HumanoidBody.Create(transform, look);
                bodyHeight = 1.8f * look.height;
            }
            else
            {
                creature = CreatureBody.Create(transform, def.shape, def.scale);
                bodyHeight = creature.Height * def.scale;
            }
            Health.Damaged += (a, from) =>
            {
                if (human != null) { human.Flash(); human.Play(HumanoidAction.Hurt, 0.25f); }
                if (creature != null) creature.Flash();
                if (state == State.Wander) state = State.Chase;
            };
            Health.Died += GoDown;
            Active.Add(this);
        }

        void OnDestroy() { Active.Remove(this); }

        public void TakeHit(float dmg, Vector3 from, float knockback)
        {
            if (IsDowned) return;
            Vector3 d = transform.position - from; d.y = 0;
            knock += d.normalized * knockback * (Def.behaviour == EnemyBehaviour.Brute ? 2f : 6f);
            Health.Damage(dmg, from);
            GlyphParticles.Burst(Center, Def.humanoid ? AsciiMaterials.Palette.Blood : Color.Lerp(AsciiMaterials.Palette.Blood, Color.white, 0.2f), 18, 3f, 0.1f, GlyphSet.Classic, 0.8f, 0.6f);
            DamageNumbers.Show(Center + Vector3.up * 0.6f, dmg);
        }

        void GoDown()
        {
            IsDowned = true;
            state = State.Downed;
            downedUntil = Time.time + 9f;
            if (human != null) human.dead = true;
            if (creature != null) creature.dead = true;
            downedAura = GlyphParticles.Create("DownedAura", transform, Vector3.up * 0.3f, new GlyphParticles.Spec
            {
                set = GlyphSet.Digits, color = AsciiMaterials.Palette.Abyss, rate = 14, lifetime = 1.2f, speed = 0.6f, size = 0.1f,
                gravity = -0.3f, loop = true, world = true, shape = ParticleSystemShapeType.Circle, radius = 0.8f, intensity = 3f, maxParticles = 40
            });
            downedAura.transform.rotation = Quaternion.Euler(-90, 0, 0);
            InnerVoice.Say("it's still breathing... devour it", 1.2f);
        }

        public void SetDevourProgress(float p)
        {
            if (human != null) human.SetDissolve(p * 0.85f);
            if (creature != null) creature.SetDissolve(p * 0.85f);
            if (p > 0) downedUntil = Mathf.Max(downedUntil, Time.time + 2f);
        }

        /// <summary>Called when devoured (or when the body fades away unclaimed).</summary>
        public void Consume(bool devoured)
        {
            if (consumed) return;
            consumed = true;
            GlyphParticles.Burst(Center, devoured ? AsciiMaterials.Palette.Abyss : new Color(0.6f, 0.6f, 0.65f), devoured ? 70 : 40, 2.5f, 0.12f, GlyphSet.Digits, -0.4f, 1f);
            OnGone?.Invoke(this);
            Destroy(gameObject);
        }

        public static EnemyAI Nearest(Vector3 p, float maxDist, bool aliveOnly)
        {
            EnemyAI best = null; float bd = maxDist;
            foreach (var e in Active)
            {
                if (aliveOnly && e.IsDowned) continue;
                float d = Vector3.Distance(p, e.transform.position);
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        public static EnemyAI NearestDowned(Vector3 p, float maxDist)
        {
            EnemyAI best = null; float bd = maxDist;
            foreach (var e in Active)
            {
                if (!e.IsDowned || e.consumed) continue;
                float d = Vector3.Distance(p, e.transform.position);
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        // ---------------------------------------------------------------- brain
        void Update()
        {
            float dt = Time.deltaTime;
            if (state == State.Downed)
            {
                if (Time.time > downedUntil)
                {
                    // fades away unclaimed
                    float k = Mathf.Clamp01((Time.time - downedUntil) / 1.5f);
                    if (human != null) human.SetDissolve(k);
                    if (creature != null) creature.SetDissolve(k);
                    if (k >= 1f) Consume(false);
                }
                return;
            }

            var player = PlayerController.Instance;
            Vector3 toPlayer = Vector3.zero; float dist = 999f;
            bool playerAlive = player != null && !player.Health.IsDead;
            if (playerAlive) { toPlayer = player.transform.position - transform.position; toPlayer.y = 0; dist = toPlayer.magnitude; }

            Vector3 move = Vector3.zero;
            float spd = 0;
            switch (state)
            {
                case State.Wander:
                    if ((wanderTarget - transform.position).sqrMagnitude < 1f || Random.value < 0.002f)
                    {
                        var r = Random.insideUnitCircle * 9f;
                        wanderTarget = home + new Vector3(r.x, 0, r.y);
                    }
                    move = wanderTarget - transform.position; move.y = 0;
                    spd = Def.moveSpeed * 0.35f;
                    if (playerAlive && dist < Def.aggroRange) state = State.Chase;
                    break;

                case State.Chase:
                    if (!playerAlive || dist > Def.aggroRange * 1.8f) { state = State.Wander; break; }
                    move = toPlayer; spd = Def.moveSpeed;
                    // Gloomlings spit from range sometimes
                    if (Def.behaviour == EnemyBehaviour.Hopper && dist > 4f && dist < 9f && Time.time > nextAttack && Random.value < 0.01f)
                    {
                        Projectile.Fire(Center + transform.forward * 0.5f, toPlayer.normalized * 9f + Vector3.up * 3.5f, Def.damage, false, new Color(0.5f, 1f, 0.3f));
                        nextAttack = Time.time + Def.attackCooldown * 1.5f;
                    }
                    // Wraiths blink behind the player
                    if (Def.behaviour == EnemyBehaviour.Blinker && dist > 3f && dist < 12f && Time.time > nextAttack && Random.value < 0.006f)
                    {
                        GlyphParticles.Burst(Center, AsciiMaterials.Palette.Abyss, 40, 2f, 0.1f, GlyphSet.Digits, -0.2f, 0.7f);
                        var behind = player.transform.position - player.transform.forward * 2f;
                        transform.position = TerrainBuilder.Ground(behind.x, behind.z);
                        GlyphParticles.Burst(Center, AsciiMaterials.Palette.Abyss, 40, 2f, 0.1f, GlyphSet.Digits, -0.2f, 0.7f);
                        nextAttack = Time.time + 0.6f;
                    }
                    // Boars start a charge from mid range
                    if (Def.behaviour == EnemyBehaviour.Charger && dist > 4f && dist < 11f && Time.time > nextAttack)
                    {
                        state = State.Windup; stateUntil = Time.time + 0.7f; chargeDir = toPlayer.normalized;
                        if (creature != null) creature.attacking = true;
                        break;
                    }
                    if (dist < Def.attackRange && Time.time > nextAttack)
                    {
                        state = State.Windup;
                        stateUntil = Time.time + (Def.behaviour == EnemyBehaviour.Brute ? 0.8f : 0.45f);
                        chargeDir = Vector3.zero;
                        if (creature != null) creature.attacking = true;
                        if (human != null) human.Play(Def.behaviour == EnemyBehaviour.Brute ? HumanoidAction.HeavyAttack : HumanoidAction.LightAttack, Def.behaviour == EnemyBehaviour.Brute ? 1.1f : 0.7f);
                    }
                    break;

                case State.Windup:
                    if (playerAlive) move = toPlayer * 0.001f; // keep facing
                    if (Time.time >= stateUntil)
                    {
                        if (chargeDir != Vector3.zero) { state = State.Charging; stateUntil = Time.time + 0.9f; }
                        else { Strike(player, dist); state = State.Recover; stateUntil = Time.time + 0.5f; }
                    }
                    break;

                case State.Charging:
                    move = chargeDir; spd = Def.moveSpeed * 3.2f;
                    if (playerAlive && dist < 1.6f + Def.radius) { player.TakeHit(Def.damage * 1.3f, transform.position); state = State.Recover; stateUntil = Time.time + 1.2f; }
                    if (Time.time >= stateUntil) { state = State.Recover; stateUntil = Time.time + 1.0f; } // dazed
                    if (state == State.Recover) { nextAttack = Time.time + Def.attackCooldown; if (creature != null) creature.attacking = false; }
                    break;

                case State.Recover:
                    if (Time.time >= stateUntil) state = State.Chase;
                    break;
            }

            // integrate
            if (move.sqrMagnitude > 0.0001f)
            {
                var look = Quaternion.LookRotation(new Vector3(move.x, 0, move.z));
                transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 360f * dt);
            }
            Vector3 vel = (move.sqrMagnitude > 0.0001f ? move.normalized * spd : Vector3.zero) + knock;
            knock = Vector3.MoveTowards(knock, Vector3.zero, 18f * dt);
            Vector3 p = transform.position + vel * dt;
            if (TerrainBuilder.IsWater(p.x, p.z) && Def.behaviour != EnemyBehaviour.Blinker) p = transform.position; // most monsters avoid water
            // keep a little space from the player
            if (playerAlive)
            {
                Vector3 d = p - player.transform.position; d.y = 0;
                float min = Def.radius + 0.4f;
                if (d.magnitude < min) p = player.transform.position + d.normalized * min;
            }
            p.y = TerrainBuilder.Height(p.x, p.z);
            transform.position = p;

            float sp01 = Mathf.Clamp01(vel.magnitude / Mathf.Max(0.1f, Def.moveSpeed * 1.5f));
            if (human != null) { human.speed01 = sp01; human.speedMs = vel.magnitude; }
            if (creature != null) creature.speed01 = sp01;
        }

        void Strike(PlayerController player, float dist)
        {
            nextAttack = Time.time + Def.attackCooldown;
            if (creature != null) creature.attacking = false;
            if (player == null) return;
            if (Def.behaviour == EnemyBehaviour.Brute)
            {
                GlyphParticles.Burst(transform.position + transform.forward * 2f, new Color(0.6f, 0.9f, 0.4f), 60, 5f, 0.14f, GlyphSet.Classic, 1f, 0.8f);
                CameraRig.Shake(0.4f);
                if (dist < Def.attackRange + 1.2f) player.TakeHit(Def.damage, transform.position);
                return;
            }
            Vector3 d = player.transform.position - transform.position; d.y = 0;
            if (dist < Def.attackRange * 1.25f && Vector3.Angle(transform.forward, d) < 70f)
                player.TakeHit(Def.damage, transform.position);
        }
    }
}
