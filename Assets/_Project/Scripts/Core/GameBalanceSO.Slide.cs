using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Traversal - ground contact")]
        [SerializeField, Tooltip("Longest drop the feet snap down to while walking downhill (m)."), Range(0.1f, 1.5f)] private float groundStickDistance = 0.65f;
        [SerializeField, Tooltip("Air time before the fall animation replaces the current pose (s)."), Range(0f, 0.6f)] private float fallAnimationDelay = 0.2f;
        [SerializeField, Tooltip("Motionless time wedged against steep rock before it counts as standing (s)."), Range(0.05f, 1f)] private float wedgeSeconds = 0.25f;
        [SerializeField, Tooltip("Ground probe length below the feet (m)."), Range(0.1f, 2f)] private float slopeProbeDistance = 0.8f;

        [Header("Traversal - slope slide")]
        [SerializeField, Tooltip("Ground steeper than this starts a slide (deg; never below the capsule slope limit + 1)."), Range(20f, 80f)] private float slopeStartAngle = 46f;
        [SerializeField, Tooltip("Below this angle a slide brakes as a run-out (deg)."), Range(5f, 60f)] private float slopeRunoutAngle = 34f;
        [SerializeField, Tooltip("Surfaces steeper than this are walls: the explorer falls or climbs (deg)."), Range(50f, 89f)] private float slopeWallAngle = 70f;
        [SerializeField, Tooltip("Steep ground must hold this long before the slide starts (filters bumps, s)."), Range(0f, 0.5f)] private float slopeEnterSeconds = 0.05f;
        [SerializeField, Tooltip("Held up by a wall face with no ground under the feet this long (s), the explorer lets go and slides off it."), Range(0.05f, 1f)] private float rockStandSeconds = 0.2f;
        [SerializeField, Tooltip("Time without ground contact before a slide becomes a jump off the lip (s)."), Range(0f, 1f)] private float slopeAirGrace = 0.16f;
        [SerializeField, Tooltip("Max gap between the feet and the slope that still counts as contact (m)."), Range(0.05f, 1f)] private float slopeContactGap = 0.4f;
        [SerializeField, Tooltip("Snow friction coefficient (fraction of the normal force)."), Range(0f, 1f)] private float slopeFriction = 0.3f;
        [SerializeField, Tooltip("Quadratic drag: sets the natural top speed of each slope."), Range(0f, 0.5f)] private float slopeDrag = 0.085f;
        [SerializeField, Tooltip("Hard slide speed cap (m/s)."), Range(1f, 40f)] private float slopeMaxSpeed = 15f;
        [SerializeField, Tooltip("A slide on steep ground never crawls below this speed (m/s)."), Range(0f, 10f)] private float slopeMinSpeed = 3f;
        [SerializeField, Tooltip("A run-out hands control back to walking at this speed (m/s)."), Range(0f, 12f)] private float slopeExitSpeed = 5.5f;
        [SerializeField, Tooltip("Braking on the flat run-out (m/s^2)."), Range(0f, 60f)] private float slopeRunoutBrake = 11f;
        [SerializeField, Tooltip("Steering acceleration across the slope (m/s^2)."), Range(0f, 60f)] private float slopeSteer = 20f;
        [SerializeField, Tooltip("How fast sideways drift dies without steering (1/s)."), Range(0f, 20f)] private float slopeSideDamping = 3.5f;
        [SerializeField, Tooltip("Deceleration while pulling back uphill (m/s^2)."), Range(0f, 40f)] private float slopeBrake = 10f;
        [SerializeField, Tooltip("Push into the slope that keeps the capsule on it (m/s)."), Range(0f, 10f)] private float slopeStick = 3f;
        [SerializeField, Tooltip("How fast the slide follows changes of the surface (1/s)."), Range(1f, 40f)] private float slopeNormalSharpness = 14f;
        [SerializeField, Tooltip("Horizontal push away from the slope when jumping out (m/s)."), Range(0f, 10f)] private float slopeJumpPush = 3f;
        [SerializeField, Tooltip("Below this real speed the slide counts as blocked (m/s)."), Range(0.05f, 3f)] private float slopeStuckSpeed = 0.6f;
        [SerializeField, Tooltip("Blocked time before the slide gives control back (s)."), Range(0.05f, 1.5f)] private float slopeStuckSeconds = 0.25f;
        [SerializeField, Tooltip("Distance to move away from a blocked spot before it can slide again (m)."), Range(0.2f, 5f)] private float slopeRearmDistance = 1.2f;
        [SerializeField, Tooltip("Interval between snow spray bursts (s)."), Range(0.02f, 0.5f)] private float slopeSprayInterval = 0.05f;
        [Header("Traversal - slide presentation")]
        [SerializeField, Tooltip("How much the body leans into the slope (0 upright, 1 perpendicular)."), Range(0f, 1f)] private float slopeTilt = 0.72f;
        [SerializeField, Tooltip("Body lean response (1/s)."), Range(1f, 30f)] private float slopeTiltSharpness = 11f;
        [SerializeField, Tooltip("Extra camera distance at full slide (m)."), Range(0f, 5f)] private float slopeCameraDistance = 1.5f;
        [SerializeField, Tooltip("Extra field of view at top slide speed (deg)."), Range(0f, 25f)] private float slopeFovBoost = 9f;
        [SerializeField, Tooltip("Camera recentre speed behind the slide (1/s)."), Range(0.2f, 12f)] private float slopeCameraSharpness = 3.2f;
        [SerializeField, Tooltip("Seconds without look input before the camera recentres."), Range(0f, 3f)] private float slopeCameraIdle = 0.5f;

        [Header("Traversal - soft landings")]
        [SerializeField, Tooltip("Fall speed needed for a drift or canopy to react (m/s)."), Range(1f, 30f)] private float cushionMinSpeed = 6f;
        [SerializeField, Tooltip("Fall speed that counts as a full-strength impact (m/s)."), Range(5f, 60f)] private float cushionFullSpeed = 26f;
        [SerializeField, Tooltip("Fraction of the fall height a snow drift keeps (lower = less damage)."), Range(0f, 1f)] private float driftFallScale = 0.3f;
        [SerializeField, Tooltip("Fraction of the fall speed left after hitting a drift."), Range(0f, 1f)] private float driftSpeedKeep = 0.22f;
        [SerializeField, Tooltip("Fraction of the fall height left after crashing through a canopy."), Range(0f, 1f)] private float canopyFallScale = 0.6f;
        [SerializeField, Tooltip("Fraction of the fall speed left after a canopy (the explorer keeps falling)."), Range(0f, 1f)] private float canopySpeedKeep = 0.55f;
        [SerializeField, Tooltip("Walking speed multiplier while wading through a drift."), Range(0.1f, 1f)] private float driftWalkMultiplier = 0.62f;
        [SerializeField, Tooltip("Fraction of the fall speed left after landing in a bed of flowers."), Range(0f, 1f)] private float flowerSpeedKeep = 0.12f;
        [SerializeField, Tooltip("Fastest sink through a bed of flowers (m/s)."), Range(1f, 20f)] private float flowerSinkSpeed = 6f;

        /// <summary>Fall speed that triggers a cushion.</summary>
        public float CushionMinSpeed => cushionMinSpeed;
        /// <summary>Fall speed of a full-strength impact.</summary>
        public float CushionFullSpeed => cushionFullSpeed;
        /// <summary>Fall height kept by a snow drift.</summary>
        public float DriftFallScale => driftFallScale;
        /// <summary>Fall speed kept by a snow drift.</summary>
        public float DriftSpeedKeep => driftSpeedKeep;
        /// <summary>Fall height kept by a canopy.</summary>
        public float CanopyFallScale => canopyFallScale;
        /// <summary>Fall speed kept by a canopy.</summary>
        public float CanopySpeedKeep => canopySpeedKeep;
        /// <summary>Fall speed kept by a bed of flowers.</summary>
        public float FlowerSpeedKeep => flowerSpeedKeep;
        /// <summary>Fastest sink through a bed of flowers.</summary>
        public float FlowerSinkSpeed => flowerSinkSpeed;
        /// <summary>Walking speed inside a drift.</summary>
        public float DriftWalkMultiplier => driftWalkMultiplier;
        /// <summary>Longest walking snap-down.</summary>
        public float GroundStickDistance => groundStickDistance;
        /// <summary>Air time before the fall animation shows.</summary>
        public float FallAnimationDelay => fallAnimationDelay;
        /// <summary>Time wedged on steep rock before counting as standing.</summary>
        public float WedgeSeconds => wedgeSeconds;
        /// <summary>Ground probe length.</summary>
        public float SlopeProbeDistance => slopeProbeDistance;
        /// <summary>Slope angle that starts a slide.</summary>
        public float SlopeStartAngle => slopeStartAngle;
        /// <summary>Slope angle under which a slide brakes as a run-out.</summary>
        public float SlopeRunoutAngle => slopeRunoutAngle;
        /// <summary>Steeper surfaces are walls.</summary>
        public float SlopeWallAngle => slopeWallAngle;
        /// <summary>Steep-ground time before sliding.</summary>
        public float SlopeEnterSeconds => slopeEnterSeconds;
        /// <summary>Seconds the explorer may rest on a wall face (no ground under the feet) before sliding off it.</summary>
        public float RockStandSeconds => rockStandSeconds;
        /// <summary>Airborne grace while sliding.</summary>
        public float SlopeAirGrace => slopeAirGrace;
        /// <summary>Max contact gap.</summary>
        public float SlopeContactGap => slopeContactGap;
        /// <summary>Snow friction coefficient.</summary>
        public float SlopeFriction => slopeFriction;
        /// <summary>Quadratic slide drag.</summary>
        public float SlopeDrag => slopeDrag;
        /// <summary>Slide speed cap.</summary>
        public float SlopeMaxSpeed => slopeMaxSpeed;
        /// <summary>Slide speed floor on steep ground.</summary>
        public float SlopeMinSpeed => slopeMinSpeed;
        /// <summary>Run-out exit speed.</summary>
        public float SlopeExitSpeed => slopeExitSpeed;
        /// <summary>Run-out braking.</summary>
        public float SlopeRunoutBrake => slopeRunoutBrake;
        /// <summary>Steering acceleration.</summary>
        public float SlopeSteer => slopeSteer;
        /// <summary>Sideways drift damping.</summary>
        public float SlopeSideDamping => slopeSideDamping;
        /// <summary>Uphill braking.</summary>
        public float SlopeBrake => slopeBrake;
        /// <summary>Push into the slope.</summary>
        public float SlopeStick => slopeStick;
        /// <summary>Surface-following sharpness.</summary>
        public float SlopeNormalSharpness => slopeNormalSharpness;
        /// <summary>Slide jump push.</summary>
        public float SlopeJumpPush => slopeJumpPush;
        /// <summary>Real speed under which the slide is blocked.</summary>
        public float SlopeStuckSpeed => slopeStuckSpeed;
        /// <summary>Blocked time before giving control back.</summary>
        public float SlopeStuckSeconds => slopeStuckSeconds;
        /// <summary>Distance from a blocked spot before sliding re-arms.</summary>
        public float SlopeRearmDistance => slopeRearmDistance;
        /// <summary>Snow spray interval.</summary>
        public float SlopeSprayInterval => slopeSprayInterval;
        /// <summary>Body lean into the slope.</summary>
        public float SlopeTilt => slopeTilt;
        /// <summary>Body lean response.</summary>
        public float SlopeTiltSharpness => slopeTiltSharpness;
        /// <summary>Extra camera distance while sliding.</summary>
        public float SlopeCameraDistance => slopeCameraDistance;
        /// <summary>Extra FOV at top slide speed.</summary>
        public float SlopeFovBoost => slopeFovBoost;
        /// <summary>Camera recentre sharpness.</summary>
        public float SlopeCameraSharpness => slopeCameraSharpness;
        /// <summary>Look-idle time before the camera recentres.</summary>
        public float SlopeCameraIdle => slopeCameraIdle;
    }
}
