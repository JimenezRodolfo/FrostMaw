using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Combat")]
        [SerializeField, Tooltip("Stamina per attack."), Min(0f)] private float attackStamina = 12f;
        [SerializeField, Tooltip("Scaled seconds between attacks."), Min(0.05f)] private float attackCooldown = 0.55f;
        [SerializeField, Tooltip("Melee reach from the player."), Min(0.1f)] private float meleeReach = 2.6f;
        [SerializeField, Tooltip("Melee hit capsule radius."), Min(0.1f)] private float meleeRadius = 0.65f;
        [SerializeField, Tooltip("Weapon condition spent per successful attack."), Min(0f)] private float weaponWear = 1f;
        [SerializeField, Tooltip("Execution rear cone dot threshold."), Range(-1f, 0f)] private float rearAttackDot = -0.5f;
        [Header("Pooled arrows")]
        [SerializeField, Tooltip("Concurrent arrows prewarmed per player."), Range(1, 64)] private int arrowPoolSize = 16;
        [SerializeField, Tooltip("Arrow launch speed."), Min(1f)] private float arrowSpeed = 35f;
        [SerializeField, Tooltip("Arrow lifetime in expedition seconds."), Min(0.1f)] private float arrowLifetime = 3f;
        [SerializeField, Tooltip("Downward arrow acceleration."), Min(0f)] private float arrowGravity = 4f;
        [SerializeField, Tooltip("Height of attack origins."), Min(0.1f)] private float attackHeight = 1f;
        /// <summary>Unmodified stamina cost per attack.</summary>
        public float AttackStamina => attackStamina;
        /// <summary>Attack interval.</summary>
        public float AttackCooldown => attackCooldown;
        /// <summary>Melee hit reach.</summary>
        public float MeleeReach => meleeReach;
        /// <summary>Melee volume radius.</summary>
        public float MeleeRadius => meleeRadius;
        /// <summary>Durability cost of a successful hit.</summary>
        public float WeaponWear => weaponWear;
        /// <summary>Rear-cone threshold.</summary>
        public float RearAttackDot => rearAttackDot;
        /// <summary>Preallocated arrow count.</summary>
        public int ArrowPoolSize => arrowPoolSize;
        /// <summary>Initial arrow speed.</summary>
        public float ArrowSpeed => arrowSpeed;
        /// <summary>Maximum arrow flight time.</summary>
        public float ArrowLifetime => arrowLifetime;
        /// <summary>Arrow gravity magnitude.</summary>
        public float ArrowGravity => arrowGravity;
        /// <summary>Attack origin height.</summary>
        public float AttackHeight => attackHeight;
    }
}
