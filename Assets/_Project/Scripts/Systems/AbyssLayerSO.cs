using System;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Independent environment rules selected by biome data.</summary>
    [Flags]
    public enum BiomeHazards
    {
        /// <summary>No special environment rule.</summary>
        None = 0,
        /// <summary>Icy climbing surfaces and snow.</summary>
        Ice = 1,
        /// <summary>Persistent rain and wet climbing surfaces.</summary>
        Rain = 2,
        /// <summary>Desert baseline thirst.</summary>
        Heat = 4,
        /// <summary>Reduced visibility with blowing sand.</summary>
        Sandstorm = 8,
        /// <summary>Crystal extraction wear and bloom.</summary>
        Crystal = 16,
        /// <summary>Dark atmosphere; heartbeat logic remains a later batch.</summary>
        Darkness = 32
    }
    /// <summary>Data-only cold and heat requirements, extended by biome hazards in Batch 4.</summary>
    [Serializable]
    public struct LayerColdConfig
    {
        [SerializeField, Tooltip("Warmth needed for zero cold exposure."), Min(0f)] private float coldRequired;
        [SerializeField, Tooltip("Heat resistance needed for zero heat exposure; zero disables heat."), Min(0f)] private float heatRequired;
        /// <summary>Required cold insulation.</summary>
        public float ColdRequired => coldRequired;
        /// <summary>Required heat resistance.</summary>
        public float HeatRequired => heatRequired;
    }
    /// <summary>Biome identity, vertical bounds and climate requirements for the segmented abyss.</summary>
    [CreateAssetMenu(menuName = "Abyss/Layer", fileName = "Layer")]
    public sealed class AbyssLayerSO : ScriptableObject
    {
        [Header("Identity and bounds")]
        [SerializeField, Tooltip("Stable layer index."), Range(0, 6)] private int layerId;
        [SerializeField, Tooltip("Localized biome name.")] private string nameKey;
        [SerializeField, Tooltip("Inclusive upper boundary in world meters.")] private float upperY;
        [SerializeField, Tooltip("Exclusive lower boundary in world meters.")] private float lowerY = -50f;
        [Header("Temperature")]
        [SerializeField, Tooltip("Insulation requirements for this biome.")] private LayerColdConfig cold;
        [Header("Biome rules")]
        [SerializeField, Tooltip("Independent weather and extraction hazards.")] private BiomeHazards hazards;
        [SerializeField, HideInInspector] private int hazardDataVersion;
        /// <summary>Data migration version for generated hazard defaults.</summary>
        public int HazardDataVersion => hazardDataVersion;
        /// <summary>Active weather and extraction rules.</summary>
        public BiomeHazards Hazards => hazards;
        /// <summary>Whether a weather or extraction rule is present.</summary>
        public bool HasHazard(BiomeHazards value) => (hazards & value) != 0;
        /// <summary>Stable layer identity.</summary>
        public int LayerId => layerId;
        /// <summary>Localized name key.</summary>
        public string NameKey => nameKey;
        /// <summary>Inclusive upper Y boundary.</summary>
        public float UpperY => upperY;
        /// <summary>Exclusive lower Y boundary.</summary>
        public float LowerY => lowerY;
        /// <summary>Cold insulation required by the biome.</summary>
        public float ColdRequired => cold.ColdRequired;
        /// <summary>Heat protection required by the biome.</summary>
        public float HeatRequired => cold.HeatRequired;
        /// <summary>Whether world Y lies inside this segment's layer.</summary>
        public bool Contains(float y) => y <= upperY && y > lowerY;
        /// <summary>Resolves shared boundaries downward, clamps air to Hub and leaves Final Descent unassigned.</summary>
        public static AbyssLayerSO ResolveAtY(AbyssLayerSO[] definitions, float y)
        {
            if (definitions == null || !float.IsFinite(y)) return null;
            AbyssLayerSO highest = null, deepest = null;
            for (int i = 0; i < definitions.Length; i++)
            {
                AbyssLayerSO candidate = definitions[i];
                if (candidate == null) continue;
                if (candidate.Contains(y)) return candidate;
                if (highest == null || candidate.UpperY > highest.UpperY) highest = candidate;
                if (deepest == null || candidate.LowerY < deepest.LowerY) deepest = candidate;
            }
            if (highest != null && y > highest.UpperY) return highest;
            return deepest != null && y == deepest.LowerY ? deepest : null;
        }
    }
}

