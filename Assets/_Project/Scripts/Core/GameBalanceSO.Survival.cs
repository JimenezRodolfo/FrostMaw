using UnityEngine;

namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Survival damage")]
        [SerializeField, Tooltip("Health lost per second at zero thirst."), Min(0f)] private float dehydrationDamage = 2f;
        [SerializeField, Tooltip("Bleeding damage per second at full severity."), Min(0f)] private float bleedingDamage = 2f;
        [SerializeField, Tooltip("Poison damage per second at full severity."), Min(0f)] private float poisonDamage = 1f;
        [SerializeField, Tooltip("Default duration of an applied bleeding or poison condition."), Min(1f)] private float statusDuration = 30f;
        /// <summary>Health drain at zero thirst.</summary>
        public float DehydrationDamage => dehydrationDamage;
        /// <summary>Bleeding damage per second.</summary>
        public float BleedingDamage => bleedingDamage;
        /// <summary>Poison damage per second.</summary>
        public float PoisonDamage => poisonDamage;
        /// <summary>Default condition duration.</summary>
        public float StatusDuration => statusDuration;
    }
}
