using UnityEngine;

namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Dark Pulse veins (layer 6)")]
        [SerializeField, Tooltip("Vein glow while the heart rests, 0-1 of the full beat."), Range(0f, 1f)] private float heartVeinRestGlow = 0.22f;
        [SerializeField, Tooltip("How fast the vein glow falls back after each beat (1/s)."), Range(0.5f, 12f)] private float heartVeinFadeRate = 2.6f;
        [SerializeField, Tooltip("Half width of the open pit under the Guardian's altar (m)."), Min(1f)] private float heartPitHalfWidth = 13.5f;

        /// <summary>Vein glow while the heart rests (0-1).</summary>
        public float HeartVeinRestGlow => heartVeinRestGlow;
        /// <summary>Decay rate of the vein glow after a beat (1/s).</summary>
        public float HeartVeinFadeRate => heartVeinFadeRate;
        /// <summary>Half width of the final pit in the generated world (m).</summary>
        public float HeartPitHalfWidth => heartPitHalfWidth;
    }
}
