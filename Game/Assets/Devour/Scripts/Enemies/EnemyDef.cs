using UnityEngine;

namespace Devour
{
    public enum CreatureTier { Low, Mid, High, Mythical, Divine, HumanMaster, HumanGrandmaster }
    public enum EnemyBehaviour { Hopper, Charger, Blinker, Soldier, Brute }

    public class EnemyDef
    {
        public string displayName;
        public CreatureTier tier;
        public EnemyBehaviour behaviour;
        public bool humanoid;
        public CreatureShape shape;
        public System.Func<CharacterAppearance> appearance;
        public float scale = 1f;
        public float hp, damage, moveSpeed, attackRange, attackCooldown, aggroRange = 16f, radius = 0.6f;
        public float essence, corruption;
        public AbilityId grants;
        public string knowledge;

        public static readonly EnemyDef Gloomling = new EnemyDef
        {
            displayName = "Gloomling", tier = CreatureTier.Low, behaviour = EnemyBehaviour.Hopper, shape = CreatureShape.Gloomling,
            hp = 40, damage = 8, moveSpeed = 2.6f, attackRange = 1.5f, attackCooldown = 1.6f, essence = 25, corruption = 2, radius = 0.55f,
            grants = AbilityId.AcidSpit,
            knowledge = "Gloomlings are born where grief soaks into soil. They hunt in threes and spit acid when cornered."
        };
        public static readonly EnemyDef Thornboar = new EnemyDef
        {
            displayName = "Thornboar", tier = CreatureTier.Low, behaviour = EnemyBehaviour.Charger, shape = CreatureShape.Thornboar,
            hp = 90, damage = 16, moveSpeed = 3.4f, attackRange = 1.8f, attackCooldown = 2.2f, essence = 45, corruption = 4, radius = 0.8f,
            grants = AbilityId.BoarCharge,
            knowledge = "Thornboars charge whatever moves. After a charge they stand dazed for a heartbeat: strike then."
        };
        public static readonly EnemyDef AshWraith = new EnemyDef
        {
            displayName = "Ash Wraith", tier = CreatureTier.Mid, behaviour = EnemyBehaviour.Blinker, shape = CreatureShape.AshWraith,
            hp = 120, damage = 18, moveSpeed = 2.8f, attackRange = 2.0f, attackCooldown = 1.8f, essence = 80, corruption = 8, radius = 0.6f,
            grants = AbilityId.ShadowStep,
            knowledge = "Ash Wraiths are what is left when a village burns with its people inside. This one remembers Hollowmere's smoke."
        };
        public static readonly EnemyDef SunguardSoldier = new EnemyDef
        {
            displayName = "Sunguard Soldier", tier = CreatureTier.HumanMaster, behaviour = EnemyBehaviour.Soldier, humanoid = true,
            appearance = CharacterAppearance.Sunguard,
            hp = 160, damage = 20, moveSpeed = 3.2f, attackRange = 2.4f, attackCooldown = 1.5f, essence = 120, corruption = 12, radius = 0.5f,
            grants = AbilityId.SunguardLance,
            knowledge = "MEMORY: an oracle in white, Vesper, reading the decree aloud. 'The Cursed hide in Hollowmere.' The King's seal... was never on it."
        };
        public static readonly EnemyDef GroveTroll = new EnemyDef
        {
            displayName = "Grove Troll", tier = CreatureTier.High, behaviour = EnemyBehaviour.Brute, humanoid = true,
            appearance = CharacterAppearance.Troll, scale = 1f,
            hp = 450, damage = 34, moveSpeed = 2.4f, attackRange = 3.2f, attackCooldown = 2.6f, essence = 300, corruption = 15, radius = 1.0f,
            aggroRange = 20f, grants = AbilityId.TrollSlam,
            knowledge = "Grove Trolls guard the old Green Accord stones. The Verdant Wyrms once paid them in honey and iron."
        };
    }
}
