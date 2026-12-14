using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Difficulty")]
        [SerializeField, Tooltip("Easy multipliers.")] private DifficultyProfile easy = new DifficultyProfile { damageTaken = 0.6f, survivalDrain = 0.7f, enemyHealth = 0.75f, enemyDamage = 0.7f, experience = 1f };
        [SerializeField, Tooltip("Normal multipliers.")] private DifficultyProfile normal = DifficultyProfile.Neutral;
        [SerializeField, Tooltip("Hard multipliers.")] private DifficultyProfile hard = new DifficultyProfile { damageTaken = 1.4f, survivalDrain = 1.3f, enemyHealth = 1.35f, enemyDamage = 1.35f, experience = 1.15f };

        [Header("Experience and levels")]
        [SerializeField, Tooltip("Experience to reach level 2."), Min(1)] private int experienceBase = 120;
        [SerializeField, Tooltip("Each level needs this much more experience than the previous one."), Min(1f)] private float experienceGrowth = 1.18f;
        [SerializeField, Tooltip("Maximum explorer level."), Range(2, 99)] private int maxLevel = 40;
        [SerializeField, Tooltip("Resonance points granted per level gained."), Min(0)] private int resonancePerLevel = 1;
        [SerializeField, Tooltip("Extra Resonance every N levels (0 = never)."), Min(0)] private int bonusResonanceEvery = 5;
        [SerializeField, Tooltip("Experience for the first extraction of each relic type, per relic layer."), Min(0)] private int firstRelicExperience = 60;
        [SerializeField, Tooltip("Experience per relic extracted (any time), per relic layer."), Min(0)] private int relicExtractExperience = 10;
        [SerializeField, Tooltip("Experience per coin of relic sales."), Min(0f)] private float saleExperiencePerCoin = 0.4f;

        [Header("Resource trade")]
        [SerializeField, Tooltip("Fraction of a resource's buy price paid when selling."), Range(0f, 1f)] private float resourceSellFraction = 0.5f;
        [SerializeField, Tooltip("Sale price per unit for common gathered resources without a trader price."), Min(0)] private int defaultResourcePrice = 2;

        [Header("New expedition")]
        [SerializeField, Tooltip("Camp index where the tutorial expedition begins (shallow Layer 1)."), Min(0)] private int tutorialStartCamp = 1;
        [SerializeField, Tooltip("Seconds each intro line stays fully visible."), Min(0.5f)] private float introLineSeconds = 5.5f;
        [SerializeField, Tooltip("Intro fade seconds."), Min(0.1f)] private float introFadeSeconds = 1.6f;
        [SerializeField, Tooltip("Seconds a tutorial pop-up stays on screen."), Min(1f)] private float tutorialSeconds = 9f;
        [SerializeField, Tooltip("Seconds between two queued tutorial pop-ups."), Min(0f)] private float tutorialGap = 1.2f;

        [Header("Roaming wildlife")]
        [SerializeField, Tooltip("Maximum simultaneously active roaming creatures around the explorer."), Range(0, 16)] private int roamingMaxActive = 5;
        [SerializeField, Tooltip("Minimum spawn distance from the explorer (m)."), Min(5f)] private float roamingMinDistance = 32f;
        [SerializeField, Tooltip("Maximum spawn distance from the explorer (m)."), Min(10f)] private float roamingMaxDistance = 70f;
        [SerializeField, Tooltip("Minimum distance between two roaming creatures (m)."), Min(2f)] private float roamingSpacing = 22f;
        [SerializeField, Tooltip("Distance at which an unseen roaming creature is recycled (m)."), Min(20f)] private float roamingDespawnDistance = 110f;
        [SerializeField, Tooltip("Seconds between spawn attempts."), Min(0.2f)] private float roamingSpawnInterval = 4f;
        [SerializeField, Tooltip("Seconds before a killed roamer's slot may respawn."), Min(1f)] private float roamingRespawnSeconds = 150f;
        [SerializeField, Tooltip("Steepest ground accepted for a spawn (deg)."), Range(5f, 60f)] private float roamingMaxSlope = 35f;
        [SerializeField, Tooltip("Roaming patrol half-size around the spawn point (m)."), Min(3f)] private float roamingTerritory = 14f;

        [Header("Flight")]
        [SerializeField, Tooltip("Cruise height above the territory floor (m)."), Min(1f)] private float flightCruiseHeight = 9f;
        [SerializeField, Tooltip("Circling radius while patrolling (m)."), Min(1f)] private float flightCircleRadius = 10f;
        [SerializeField, Tooltip("Dive speed multiplier."), Min(1f)] private float flightDiveMultiplier = 1.8f;
        [SerializeField, Tooltip("Seconds climbing back after an attack."), Min(0.2f)] private float flightRecoverSeconds = 1.6f;

        /// <summary>Multipliers for a difficulty.</summary>
        public DifficultyProfile GetDifficulty(Difficulty value) => value == Difficulty.Easy ? easy : value == Difficulty.Hard ? hard : normal;
        /// <summary>Experience needed to go from <paramref name="level"/> to the next.</summary>
        public int ExperienceForLevel(int level) => Mathf.Max(1, Mathf.RoundToInt(experienceBase * Mathf.Pow(experienceGrowth, Mathf.Max(0, level - 1))));
        /// <summary>Maximum explorer level.</summary>
        public int MaxLevel => maxLevel;
        /// <summary>Resonance granted for reaching <paramref name="level"/>.</summary>
        public int ResonanceForLevel(int level) => resonancePerLevel + (bonusResonanceEvery > 0 && level % bonusResonanceEvery == 0 ? 1 : 0);
        /// <summary>First-extraction experience per relic layer.</summary>
        public int FirstRelicExperience => firstRelicExperience;
        /// <summary>Repeat extraction experience per relic layer.</summary>
        public int RelicExtractExperience => relicExtractExperience;
        /// <summary>Sale experience per coin.</summary>
        public float SaleExperiencePerCoin => saleExperiencePerCoin;
        /// <summary>Resource sale fraction of trader price.</summary>
        public float ResourceSellFraction => resourceSellFraction;
        /// <summary>Fallback resource unit price.</summary>
        public int DefaultResourcePrice => defaultResourcePrice;
        /// <summary>Camp index where a new expedition begins.</summary>
        public int TutorialStartCamp => tutorialStartCamp;
        /// <summary>Intro hold per line.</summary>
        public float IntroLineSeconds => introLineSeconds;
        /// <summary>Intro fade duration.</summary>
        public float IntroFadeSeconds => introFadeSeconds;
        /// <summary>Tutorial pop-up duration.</summary>
        public float TutorialSeconds => tutorialSeconds;
        /// <summary>Gap between pop-ups.</summary>
        public float TutorialGap => tutorialGap;
        /// <summary>Maximum active roamers.</summary>
        public int RoamingMaxActive => roamingMaxActive;
        /// <summary>Minimum spawn distance.</summary>
        public float RoamingMinDistance => roamingMinDistance;
        /// <summary>Maximum spawn distance.</summary>
        public float RoamingMaxDistance => Mathf.Max(roamingMaxDistance, roamingMinDistance + 5f);
        /// <summary>Minimum spacing between roamers.</summary>
        public float RoamingSpacing => roamingSpacing;
        /// <summary>Recycle distance.</summary>
        public float RoamingDespawnDistance => roamingDespawnDistance;
        /// <summary>Spawn attempt interval.</summary>
        public float RoamingSpawnInterval => roamingSpawnInterval;
        /// <summary>Respawn delay after a kill.</summary>
        public float RoamingRespawnSeconds => roamingRespawnSeconds;
        /// <summary>Maximum accepted spawn slope.</summary>
        public float RoamingMaxSlope => roamingMaxSlope;
        /// <summary>Roaming territory half-size.</summary>
        public float RoamingTerritory => roamingTerritory;
        /// <summary>Flight cruise height.</summary>
        public float FlightCruiseHeight => flightCruiseHeight;
        /// <summary>Flight circle radius.</summary>
        public float FlightCircleRadius => flightCircleRadius;
        /// <summary>Dive speed multiplier.</summary>
        public float FlightDiveMultiplier => flightDiveMultiplier;
        /// <summary>Recovery climb seconds.</summary>
        public float FlightRecoverSeconds => flightRecoverSeconds;
    }
}
