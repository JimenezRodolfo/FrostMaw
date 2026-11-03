using UnityEngine;

namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Biome hazards")]
        [SerializeField, Tooltip("Wet-rock climb cost before weather resistance."), Min(1f)] private float rainClimbMultiplier = 1.3f;
        [SerializeField, Tooltip("Baseline desert thirst cost, composed with exposure by maximum."), Min(1f)] private float desertThirstMultiplier = 2f;
        [SerializeField, Tooltip("Crystal pickaxe wear before durability skills."), Min(1f)] private float crystalWearMultiplier = 2f;
        [SerializeField, Tooltip("Seconds of residual Wet after leaving rain."), Min(2f)] private float rainWetSeconds = 8f;
        [Header("Biome presentation")]
        [SerializeField, Tooltip("Clear-air fog visibility in shaft radii."), Min(1f)] private float biomeVisibilityRadii = 10f;
        [SerializeField, Tooltip("Sandstorm visibility fraction."), Range(0.05f, 1f)] private float sandstormVisibility = 0.35f;
        [SerializeField, Tooltip("Directional brightness in Hub and the six layers.")] private float[] biomeBrightness = { 1.5f, 1f, 0.65f, 1.3f, 0.45f, 1.2f, 0.06f };
        [SerializeField, Tooltip("Ambient fraction of the biome light level."), Range(0f, 1f)] private float biomeAmbientFraction = 0.4f;
        [SerializeField, Tooltip("Snow particles per second."), Min(0f)] private float snowEmission = 35f;
        [SerializeField, Tooltip("Rain particles per second."), Min(0f)] private float rainEmission = 160f;
        [SerializeField, Tooltip("Sand particles per second."), Min(0f)] private float sandEmission = 60f;
        [SerializeField, Tooltip("Atmosphere particle lifetime."), Min(0.1f)] private float weatherParticleLifetime = 3f;
        [SerializeField, Tooltip("Maximum preallocated particles per weather system."), Min(1)] private int weatherMaxParticles = 600;
        [SerializeField, Tooltip("Cavern bloom intensity."), Min(0f)] private float biomeBloomIntensity = 0.8f;
        /// <summary>Wet-rock climbing cost.</summary>
        public float RainClimbMultiplier => rainClimbMultiplier;
        /// <summary>Desert baseline thirst multiplier.</summary>
        public float DesertThirstMultiplier => desertThirstMultiplier;
        /// <summary>Crystal pickaxe wear multiplier.</summary>
        public float CrystalWearMultiplier => crystalWearMultiplier;
        /// <summary>Rain wetness linger duration.</summary>
        public float RainWetSeconds => rainWetSeconds;
        /// <summary>Clear-air visibility in shaft radii.</summary>
        public float BiomeVisibilityRadii => biomeVisibilityRadii;
        /// <summary>Sandstorm visibility fraction.</summary>
        public float SandstormVisibility => sandstormVisibility;
        /// <summary>Returns the configured biome directional brightness.</summary>
        public float BiomeBrightness(int id) => id >= 0 && id < biomeBrightness.Length ? biomeBrightness[id] : 0f;
        /// <summary>Ambient brightness fraction.</summary>
        public float BiomeAmbientFraction => biomeAmbientFraction;
        /// <summary>Snow emission rate.</summary>
        public float SnowEmission => snowEmission;
        /// <summary>Rain emission rate.</summary>
        public float RainEmission => rainEmission;
        /// <summary>Sand emission rate.</summary>
        public float SandEmission => sandEmission;
        /// <summary>Weather particle lifetime.</summary>
        public float WeatherParticleLifetime => weatherParticleLifetime;
        /// <summary>Preallocated weather particle capacity.</summary>
        public int WeatherMaxParticles => weatherMaxParticles;
        /// <summary>Bloom intensity for luminous biomes.</summary>
        public float BiomeBloomIntensity => biomeBloomIntensity;
    }
}
