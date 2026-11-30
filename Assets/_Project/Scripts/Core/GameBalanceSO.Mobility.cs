using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Mobility - dodge roll")]
        [SerializeField, Tooltip("Stamina per roll."), Min(0f)] private float dodgeCost = 18f;
        [SerializeField, Tooltip("Ground distance covered by a roll (m)."), Range(0.5f, 8f)] private float dodgeDistance = 3.4f;
        [SerializeField, Tooltip("Roll duration (s)."), Range(0.2f, 1.5f)] private float dodgeSeconds = 0.6f;
        [SerializeField, Tooltip("Invulnerability window start (s into the roll)."), Range(0f, 1f)] private float dodgeInvulnerableFrom = 0.05f;
        [SerializeField, Tooltip("Invulnerability window end (s into the roll)."), Range(0f, 1.5f)] private float dodgeInvulnerableTo = 0.36f;
        [SerializeField, Tooltip("Lockout after a roll before the next one (s)."), Range(0f, 1f)] private float dodgeCooldown = 0.15f;
        [SerializeField, Tooltip("Time scale of the perfect-dodge slow motion."), Range(0.05f, 1f)] private float evadeSlowScale = 0.3f;
        [SerializeField, Tooltip("Unscaled perfect-dodge slow-motion length (s)."), Range(0f, 1f)] private float evadeSlowSeconds = 0.22f;
        [Header("Mobility - climb dash")]
        [SerializeField, Tooltip("Stamina per climb dash (scaled by climb-jump skills)."), Min(0f)] private float climbDashCost = 22f;
        [SerializeField, Tooltip("Climb dash distance straight up or down (m)."), Range(0.3f, 4f)] private float climbDashDistance = 1.8f;
        [SerializeField, Tooltip("Climb dash distance sideways (m)."), Range(0.3f, 4f)] private float climbDashSideDistance = 1.4f;
        [SerializeField, Tooltip("Climb dash travel time (s)."), Range(0.1f, 1f)] private float climbDashSeconds = 0.36f;
        [SerializeField, Tooltip("Re-grip time after a dash before the next (s)."), Range(0f, 1f)] private float climbDashCooldown = 0.18f;
        [SerializeField, Tooltip("Camera trauma per climb dash."), Range(0f, 1f)] private float climbDashShake = 0.14f;
        [Header("Mobility - ground feel")]
        [SerializeField, Tooltip("Ground acceleration toward the stick speed (m/s^2)."), Range(1f, 200f)] private float groundAcceleration = 32f;
        [SerializeField, Tooltip("Ground braking when releasing or reversing (m/s^2)."), Range(1f, 200f)] private float groundDeceleration = 44f;
        [SerializeField, Tooltip("Air steering acceleration (m/s^2); keeps jump momentum."), Range(0f, 100f)] private float airAcceleration = 8f;
        [SerializeField, Tooltip("Grace time to still jump after walking off a ledge (s)."), Range(0f, 0.4f)] private float coyoteSeconds = 0.12f;
        [SerializeField, Tooltip("A jump pressed this long before landing still fires (s)."), Range(0f, 0.4f)] private float jumpBufferSeconds = 0.13f;
        [SerializeField, Tooltip("Exhausted (stamina hit zero on foot): locked catching breath until this fraction regenerates."), Range(0.05f, 1f)] private float exhaustRecoverFraction = 0.35f;
        [SerializeField, Tooltip("Interval between exhausted panting breaths (s)."), Range(0.2f, 3f)] private float pantInterval = 0.75f;
        [SerializeField, Tooltip("Camera trauma per metre of landing height."), Range(0f, 0.5f)] private float landShakePerMeter = 0.06f;
        [SerializeField, Tooltip("Minimum landing height for dust and thud (m)."), Range(0f, 5f)] private float landEffectMinHeight = 0.7f;
        [SerializeField, Tooltip("Footstep volume at full sprint."), Range(0f, 1f)] private float footstepVolume = 0.45f;

        /// <summary>Stamina per roll.</summary>
        public float DodgeCost => dodgeCost;
        /// <summary>Roll distance.</summary>
        public float DodgeDistance => dodgeDistance;
        /// <summary>Roll duration.</summary>
        public float DodgeSeconds => dodgeSeconds;
        /// <summary>I-frame start.</summary>
        public float DodgeInvulnerableFrom => dodgeInvulnerableFrom;
        /// <summary>I-frame end.</summary>
        public float DodgeInvulnerableTo => dodgeInvulnerableTo;
        /// <summary>Roll lockout.</summary>
        public float DodgeCooldown => dodgeCooldown;
        /// <summary>Perfect-dodge time scale.</summary>
        public float EvadeSlowScale => evadeSlowScale;
        /// <summary>Perfect-dodge slow-motion length.</summary>
        public float EvadeSlowSeconds => evadeSlowSeconds;
        /// <summary>Stamina per climb dash.</summary>
        public float ClimbDashCost => climbDashCost;
        /// <summary>Vertical climb dash distance.</summary>
        public float ClimbDashDistance => climbDashDistance;
        /// <summary>Sideways climb dash distance.</summary>
        public float ClimbDashSideDistance => climbDashSideDistance;
        /// <summary>Climb dash travel time.</summary>
        public float ClimbDashSeconds => climbDashSeconds;
        /// <summary>Climb dash lockout.</summary>
        public float ClimbDashCooldown => climbDashCooldown;
        /// <summary>Climb dash camera trauma.</summary>
        public float ClimbDashShake => climbDashShake;
        /// <summary>Ground acceleration.</summary>
        public float GroundAcceleration => groundAcceleration;
        /// <summary>Ground braking.</summary>
        public float GroundDeceleration => groundDeceleration;
        /// <summary>Air steering.</summary>
        public float AirAcceleration => airAcceleration;
        /// <summary>Coyote time.</summary>
        public float CoyoteSeconds => coyoteSeconds;
        /// <summary>Jump buffer.</summary>
        public float JumpBufferSeconds => jumpBufferSeconds;
        /// <summary>Stamina fraction that ends exhaustion.</summary>
        public float ExhaustRecoverFraction => exhaustRecoverFraction;
        /// <summary>Panting interval.</summary>
        public float PantInterval => pantInterval;
        /// <summary>Landing shake per metre.</summary>
        public float LandShakePerMeter => landShakePerMeter;
        /// <summary>Landing effects threshold.</summary>
        public float LandEffectMinHeight => landEffectMinHeight;
        /// <summary>Footstep volume.</summary>
        public float FootstepVolume => footstepVolume;
    }
}
