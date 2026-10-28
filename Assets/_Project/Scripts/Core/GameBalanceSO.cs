using UnityEngine;

namespace Abyss.Core
{
    /// <summary>Central tuning values initialized from GDD section 20.</summary>
    [CreateAssetMenu(menuName = "Abyss/Game Balance", fileName = "GameBalance")]
    public sealed partial class GameBalanceSO : ScriptableObject
    {
        [Header("Stamina")]
        [SerializeField, Tooltip("Maximum base stamina."), Min(1f)] private float maxStamina = 100f;
        [SerializeField, Tooltip("Stamina recovered per second."), Min(0f)] private float staminaRegen = 15f;
        [SerializeField, Tooltip("Recovery delay after spending stamina."), Min(0f)] private float regenDelay = 1.5f;
        [SerializeField, Tooltip("Idle climbing drain per second."), Min(0f)] private float idleClimbDrain = 1f;
        [SerializeField, Tooltip("Moving climbing drain per second."), Min(0f)] private float movingClimbDrain = 4f;
        [SerializeField, Tooltip("Stamina cost of a wall jump."), Min(0f)] private float wallJumpCost = 12f;
        [Header("Vitals")]
        [SerializeField, Tooltip("Maximum health."), Min(1f)] private float maxHealth = 100f;
        [SerializeField, Tooltip("Maximum hunger and thirst."), Min(1f)] private float maxVital = 100f;
        [SerializeField, Tooltip("Hunger loss per minute."), Min(0f)] private float hungerPerMinute = 1f;
        [SerializeField, Tooltip("Thirst loss per minute."), Min(0f)] private float thirstPerMinute = 1.4f;
        [SerializeField, Tooltip("Survival tick interval in seconds."), Min(0.01f)] private float survivalTick = 1f;
        [SerializeField, Tooltip("Maximum stamina fraction when starving."), Range(0f, 1f)] private float starvingStaminaFraction = 0.4f;
        [Header("Falls and Durability")]
        [SerializeField, Tooltip("Minimum damaging fall height in meters."), Min(0f)] private float safeFallHeight = 6f;
        [SerializeField, Tooltip("Lethal fall height in meters."), Min(0.01f)] private float lethalFallHeight = 30f;
        [SerializeField, Tooltip("Basic pickaxe uses."), Min(1)] private int basicPickaxeDurability = 60;
        [SerializeField, Tooltip("Durability of each tier one armor piece."), Min(1)] private int tierOneArmorDurability = 150;
        [SerializeField, Tooltip("Worn visual threshold."), Range(0f, 1f)] private float wornThreshold = 0.25f;
        [Header("Temperature")]
        [SerializeField, Tooltip("Exposure above which hunger increases."), Range(0f, 1f)] private float mildExposure = 0.25f;
        [SerializeField, Tooltip("Exposure above which hypothermia accumulates."), Range(0f, 1f)] private float severeExposure = 0.5f;
        [SerializeField, Tooltip("Maximum cold hunger multiplier."), Min(1f)] private float coldHungerMultiplier = 1.5f;
        [SerializeField, Tooltip("Warmth lost by non-waterproof clothing when wet."), Range(0f, 1f)] private float wetWarmthLoss = 0.3f;
        [Header("Depth")]
        [SerializeField, Tooltip("Safe debug teleport points, one per layer.")] private Vector3[] layerSpawns =
        {
            new Vector3(0f, 0f, 0f), new Vector3(0f, -50f, 0f),
            new Vector3(0f, -300f, 0f), new Vector3(0f, -700f, 0f),
            new Vector3(0f, -1200f, 0f), new Vector3(0f, -1800f, 0f),
            new Vector3(0f, -2400f, 0f)
        };
        /// <summary>Maximum base stamina.</summary>
        public float MaxStamina => maxStamina;
        /// <summary>Recovery rate per second.</summary>
        public float StaminaRegen => staminaRegen;
        /// <summary>Recovery delay in seconds.</summary>
        public float RegenDelay => regenDelay;
        /// <summary>Idle climb drain per second.</summary>
        public float IdleClimbDrain => idleClimbDrain;
        /// <summary>Moving climb drain per second.</summary>
        public float MovingClimbDrain => movingClimbDrain;
        /// <summary>Wall jump stamina cost.</summary>
        public float WallJumpCost => wallJumpCost;
        /// <summary>Maximum base health.</summary>
        public float MaxHealth => maxHealth;
        /// <summary>Maximum hunger and thirst.</summary>
        public float MaxVital => maxVital;
        /// <summary>Hunger loss per minute.</summary>
        public float HungerPerMinute => hungerPerMinute;
        /// <summary>Thirst loss per minute.</summary>
        public float ThirstPerMinute => thirstPerMinute;
        /// <summary>Survival tick duration.</summary>
        public float SurvivalTick => survivalTick;
        /// <summary>Starvation stamina multiplier.</summary>
        public float StarvingStaminaFraction => starvingStaminaFraction;
        /// <summary>Safe fall distance.</summary>
        public float SafeFallHeight => safeFallHeight;
        /// <summary>Lethal fall distance.</summary>
        public float LethalFallHeight => lethalFallHeight;
        /// <summary>Basic pickaxe durability.</summary>
        public int BasicPickaxeDurability => basicPickaxeDurability;
        /// <summary>Tier one armor durability.</summary>
        public int TierOneArmorDurability => tierOneArmorDurability;
        /// <summary>Worn durability fraction.</summary>
        public float WornThreshold => wornThreshold;
        /// <summary>Mild exposure threshold.</summary>
        public float MildExposure => mildExposure;
        /// <summary>Severe exposure threshold.</summary>
        public float SevereExposure => severeExposure;
        /// <summary>Maximum cold hunger multiplier.</summary>
        public float ColdHungerMultiplier => coldHungerMultiplier;
        /// <summary>Wet warmth loss fraction.</summary>
        public float WetWarmthLoss => wetWarmthLoss;
        /// <summary>Number of debug destinations.</summary>
        public int LayerCount => layerSpawns.Length;
        /// <summary>Returns a configured layer destination without exposing the array.</summary>
        public bool TryGetLayerSpawn(int layer, out Vector3 position)
        {
            if (layer < 0 || layer >= layerSpawns.Length) { position = default; return false; }
            position = layerSpawns[layer];
            return true;
        }
    }
}

