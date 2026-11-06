using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Damage feedback")]
        [SerializeField, Tooltip("Unscaled flash and directional-marker lifetime."), Range(0.05f, 2f)] private float damageFeedbackSeconds = 0.45f;
        [SerializeField, Tooltip("Maximum full-screen damage flash opacity."), Range(0f, 1f)] private float damageFlashOpacity = 0.24f;
        /// <summary>Damage-feedback fade duration.</summary>
        public float DamageFeedbackSeconds => damageFeedbackSeconds;
        /// <summary>Maximum damage-flash intensity.</summary>
        public float DamageFlashOpacity => damageFlashOpacity;
    }
}
