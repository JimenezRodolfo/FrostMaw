using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Climb Slip (wet / icy walls)")]
        [SerializeField, Tooltip("Seconds of upward climbing on a slippery wall between grip checks."), Min(0.1f)] private float climbSlipInterval = 1.5f;
        [SerializeField, Tooltip("Slip probability per check, scaled by (weather multiplier - 1) and reduced by Grip."), Range(0f, 1f)] private float climbSlipChance = 0.35f;
        [SerializeField, Tooltip("Duration of the slide after losing grip (s)."), Min(0.05f)] private float climbSlipDuration = 0.6f;
        [SerializeField, Tooltip("Downward slide speed while slipping (m/s)."), Min(0f)] private float climbSlipSpeed = 2.5f;
        /// <summary>Seconds between grip checks on slippery walls.</summary>
        public float ClimbSlipInterval => climbSlipInterval;
        /// <summary>Base slip probability per check.</summary>
        public float ClimbSlipChance => climbSlipChance;
        /// <summary>Slide duration after a slip.</summary>
        public float ClimbSlipDuration => climbSlipDuration;
        /// <summary>Slide speed while slipping.</summary>
        public float ClimbSlipSpeed => climbSlipSpeed;
    }
}
