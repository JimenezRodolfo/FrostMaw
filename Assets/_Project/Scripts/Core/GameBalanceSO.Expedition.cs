using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Camps and recovery")]
        [SerializeField, Tooltip("Slots in each camp stash."), Range(1, 48)] private int campStashSlots = 12;
        [SerializeField, Tooltip("Seconds before provisional automatic camp respawn."), Min(0f)] private float respawnDelay = 2f;
        [SerializeField, Tooltip("Fraction of maximum armor condition lost on death before durability skills."), Range(0f, 1f)] private float deathArmorWear = 0.1f;
        [SerializeField, Tooltip("Warmth supplied while resting beside a founded fire."), Min(0f)] private float campWarmth = 100f;
        [SerializeField, Tooltip("Radius of a camp warming area."), Min(0.1f)] private float campWarmthRadius = 3f;
        [Header("Persistence bounds")]
        [SerializeField, Tooltip("Maximum UTF-8 save file size in bytes."), Min(1024)] private int maximumSaveBytes = 2097152;
        [SerializeField, Tooltip("Maximum accepted crafted durability cap relative to item data."), Min(1f)] private float maximumSavedDurabilityMultiplier = 100f;
        [SerializeField, Tooltip("Largest |x| or |z| (m) a saved position may have; the whole crater (village, terraces, deep bowls) fits inside."), Min(50f)] private float saveHorizontalLimit = 4000f;
        [SerializeField, Tooltip("Highest altitude (m) a saved position may have (village hills and rim)."), Min(25f)] private float saveAltitudeLimit = 300f;
        /// <summary>Number of stash slots per camp.</summary>
        public int CampStashSlots => campStashSlots;
        /// <summary>Provisional automatic respawn delay.</summary>
        public float RespawnDelay => respawnDelay;
        /// <summary>Maximum-durability fraction worn on death.</summary>
        public float DeathArmorWear => deathArmorWear;
        /// <summary>Warmth added near a founded fire.</summary>
        public float CampWarmth => campWarmth;
        /// <summary>Founded camp heating radius.</summary>
        public float CampWarmthRadius => campWarmthRadius;
        /// <summary>Maximum accepted JSON byte length.</summary>
        public int MaximumSaveBytes => maximumSaveBytes;
        /// <summary>Maximum accepted instance durability multiplier.</summary>
        public float MaximumSavedDurabilityMultiplier => maximumSavedDurabilityMultiplier;
        /// <summary>Largest horizontal coordinate accepted in a save.</summary>
        public float SaveHorizontalLimit => saveHorizontalLimit;
        /// <summary>Highest altitude accepted in a save.</summary>
        public float SaveAltitudeLimit => saveAltitudeLimit;
    }
}
