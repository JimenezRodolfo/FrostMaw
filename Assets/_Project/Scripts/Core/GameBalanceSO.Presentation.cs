using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Dialogue and environment feedback")]
        [SerializeField, Tooltip("Dialogue characters revealed per unscaled second."), Min(1f)] private float dialogueCharactersPerSecond = 45f;
        [SerializeField, Tooltip("Seconds for a biome-change banner."), Min(0.1f)] private float layerBannerSeconds = 3f;
        [SerializeField, Tooltip("Maximum Wet overlay opacity."), Range(0f, 1f)] private float wetOverlayOpacity = 0.22f;
        [SerializeField, Tooltip("Maximum heat-haze opacity."), Range(0f, 1f)] private float heatOverlayOpacity = 0.18f;
        [SerializeField, Tooltip("Darkness edge opacity in the deepest biome."), Range(0f, 1f)] private float darknessOverlayOpacity = 0.35f;
        [Header("Advanced armor defaults")]
        [SerializeField, Tooltip("Default condition cap for Resin armor."), Min(1f)] private float tierTwoArmorDurability = 150f;
        [SerializeField, Tooltip("Default condition cap for Chitin armor."), Min(1f)] private float tierThreeArmorDurability = 180f;
        /// <summary>Generated Resin armor durability.</summary>
        public float TierTwoArmorDurability => tierTwoArmorDurability;
        /// <summary>Generated Chitin armor durability.</summary>
        public float TierThreeArmorDurability => tierThreeArmorDurability;
        /// <summary>Unscaled typewriter reveal speed.</summary>
        public float DialogueCharactersPerSecond => dialogueCharactersPerSecond;
        /// <summary>Biome banner lifetime.</summary>
        public float LayerBannerSeconds => layerBannerSeconds;
        /// <summary>Maximum rain-on-lens opacity.</summary>
        public float WetOverlayOpacity => wetOverlayOpacity;
        /// <summary>Maximum heat overlay opacity.</summary>
        public float HeatOverlayOpacity => heatOverlayOpacity;
        /// <summary>Deepest biome vignette opacity.</summary>
        public float DarknessOverlayOpacity => darknessOverlayOpacity;
    }
}

