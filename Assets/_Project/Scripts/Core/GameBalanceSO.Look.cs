using UnityEngine;

namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Look: foliage")]
        [SerializeField, Tooltip("Radius around the explorer inside which grass and plants bend away (m)."), Range(0.5f, 4f)] private float foliagePushRadius = 1.7f;

        /// <summary>Radius around the explorer inside which grass and plants bend away (m).</summary>
        public float FoliagePushRadius => foliagePushRadius;

        [Header("Look: procedural animation")]
        [SerializeField, Tooltip("Below this speed the feet plant fully on the ground (m/s)."), Range(0f, 2f)] private float footPlantSpeedFull = 0.4f;
        [SerializeField, Tooltip("Above this speed foot planting is off and the clips play untouched (m/s)."), Range(0.5f, 6f)] private float footPlantSpeedNone = 2.2f;
        [SerializeField, Tooltip("How fast foot planting and head look fade in and out (1/s)."), Range(1f, 30f)] private float footPlantSharpness = 10f;
        [SerializeField, Tooltip("How far above and below the root the feet search for ground (m)."), Range(0.1f, 1.2f)] private float footPlantReach = 0.55f;
        [SerializeField, Tooltip("Height of the ankle above the ground it stands on (m)."), Range(0f, 0.3f)] private float footPlantHeight = 0.08f;
        [SerializeField, Tooltip("How strongly the head turns toward where the camera looks (0-1)."), Range(0f, 1f)] private float headLookWeight = 0.55f;
        [SerializeField, Tooltip("Lean into turns: degrees per (deg/s of turning x m/s of speed)."), Range(0f, 0.05f)] private float animationBankStrength = 0.011f;
        [SerializeField, Tooltip("Largest lean into a turn (deg)."), Range(0f, 20f)] private float animationMaxBank = 9f;
        [SerializeField, Tooltip("Forward lean per m/s2 of acceleration (deg)."), Range(0f, 2f)] private float animationAccelLean = 0.45f;
        [SerializeField, Tooltip("Largest forward or backward lean from speeding up or braking (deg)."), Range(0f, 15f)] private float animationMaxLean = 6f;
        [SerializeField, Tooltip("How fast the body settles into its lean (1/s)."), Range(1f, 20f)] private float animationLeanSharpness = 6f;

        /// <summary>Speed below which the feet plant fully (m/s).</summary>
        public float FootPlantSpeedFull => footPlantSpeedFull;
        /// <summary>Speed above which foot planting is off (m/s).</summary>
        public float FootPlantSpeedNone => footPlantSpeedNone;
        /// <summary>Fade rate of foot planting and head look (1/s).</summary>
        public float FootPlantSharpness => footPlantSharpness;
        /// <summary>Ground search reach around the root (m).</summary>
        public float FootPlantReach => footPlantReach;
        /// <summary>Ankle height above the ground (m).</summary>
        public float FootPlantHeight => footPlantHeight;
        /// <summary>Head look strength (0-1).</summary>
        public float HeadLookWeight => headLookWeight;
        /// <summary>Lean into turns per deg/s x m/s.</summary>
        public float AnimationBankStrength => animationBankStrength;
        /// <summary>Largest turn lean (deg).</summary>
        public float AnimationMaxBank => animationMaxBank;
        /// <summary>Forward lean per m/s2 (deg).</summary>
        public float AnimationAccelLean => animationAccelLean;
        /// <summary>Largest acceleration lean (deg).</summary>
        public float AnimationMaxLean => animationMaxLean;
        /// <summary>Lean settle rate (1/s).</summary>
        public float AnimationLeanSharpness => animationLeanSharpness;
    }
}
