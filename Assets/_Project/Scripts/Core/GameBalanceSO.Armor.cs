using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Armor protection and wear")]
        [SerializeField, Tooltip("Defense denominator: reduction equals defense / (scale + defense)."), Min(1f)] private float defenseScale = 100f;
        [SerializeField, Tooltip("Per-piece durability per incoming point of physical damage."), Min(0f)] private float armorHitWear = 0.1f;
        [SerializeField, Tooltip("Per-piece durability per second at full severe climate exposure."), Min(0f)] private float armorExposureWear = 0.1f;
        [Header("Cold feedback")]
        [SerializeField, Tooltip("Maximum frost overlay opacity."), Range(0f, 1f)] private float frostOpacity = 0.4f;
        [SerializeField, Tooltip("Breath particles per second in a cold biome."), Range(0f, 10f)] private float breathRate = 1.2f;
        /// <summary>Scale for diminishing physical damage mitigation.</summary>
        public float DefenseScale => defenseScale;
        /// <summary>Durability per incoming physical damage point.</summary>
        public float ArmorHitWear => armorHitWear;
        /// <summary>Durability per second of full harsh exposure.</summary>
        public float ArmorExposureWear => armorExposureWear;
        /// <summary>Maximum full-exposure frost alpha.</summary>
        public float FrostOpacity => frostOpacity;
        /// <summary>Breath emissions per second.</summary>
        public float BreathRate => breathRate;
    }
}
