using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Combat feel - impacts")]
        [SerializeField, Tooltip("Seconds from the swing to the animation contact frame where impact effects fire."), Range(0f, 0.5f)] private float meleeImpactDelay = 0.17f;
        [SerializeField, Tooltip("Unscaled hit-stop length for normal hits (s)."), Range(0f, 0.3f)] private float hitStopSeconds = 0.055f;
        [SerializeField, Tooltip("Unscaled hit-stop length for combo finishers and kills (s)."), Range(0f, 0.3f)] private float hitStopHeavySeconds = 0.11f;
        [SerializeField, Tooltip("Time scale held during hit-stop."), Range(0f, 1f)] private float hitStopScale = 0.04f;
        [SerializeField, Tooltip("Camera trauma for a normal hit (0-1)."), Range(0f, 1f)] private float shakeHit = 0.32f;
        [SerializeField, Tooltip("Camera trauma for finishers and kills (0-1)."), Range(0f, 1f)] private float shakeHeavy = 0.6f;
        [SerializeField, Tooltip("Camera trauma for a crossbow shot (0-1)."), Range(0f, 1f)] private float shakeShot = 0.2f;
        [SerializeField, Tooltip("Camera trauma when the player is hurt (0-1)."), Range(0f, 1f)] private float shakeHurt = 0.45f;
        [SerializeField, Tooltip("Max camera shake rotation at full trauma (deg)."), Range(0f, 10f)] private float shakeMaxAngle = 2.4f;
        [SerializeField, Tooltip("Max camera shake offset at full trauma (m)."), Range(0f, 0.5f)] private float shakeMaxOffset = 0.08f;
        [SerializeField, Tooltip("Shake noise frequency (Hz)."), Range(1f, 60f)] private float shakeFrequency = 24f;
        [SerializeField, Tooltip("Trauma lost per second."), Range(0.1f, 10f)] private float shakeDecay = 2.4f;
        [SerializeField, Tooltip("Forward step speed on normal swings (m/s, decays with impulse drag)."), Range(0f, 10f)] private float lungeSpeed = 2.4f;
        [SerializeField, Tooltip("Forward step speed on the combo finisher (m/s)."), Range(0f, 12f)] private float finisherLungeSpeed = 5f;
        [SerializeField, Tooltip("Spark particles per hit."), Range(1, 64)] private int impactSparks = 16;
        [SerializeField, Tooltip("Spark particles per kill or finisher."), Range(1, 128)] private int impactHeavySparks = 34;
        [SerializeField, Tooltip("Dust particles when a bolt hits terrain."), Range(1, 64)] private int impactDust = 10;
        [SerializeField, Tooltip("Damage number lifetime (unscaled s)."), Range(0.2f, 3f)] private float damagePopupSeconds = 0.9f;
        [SerializeField, Tooltip("Damage number rise in canvas pixels."), Range(0f, 300f)] private float damagePopupRise = 80f;
        [SerializeField, Tooltip("Hit marker lifetime (unscaled s)."), Range(0.05f, 1f)] private float hitMarkerSeconds = 0.22f;
        [SerializeField, Tooltip("Weapon trail emission time after a swing (s)."), Range(0.05f, 1f)] private float trailEmitSeconds = 0.32f;
        [SerializeField, Tooltip("Weapon trail lifetime (s)."), Range(0.02f, 0.6f)] private float trailLifetime = 0.14f;
        [SerializeField, Tooltip("Practice dummy wobble amplitude (deg)."), Range(0f, 45f)] private float targetWobbleDegrees = 14f;
        [SerializeField, Tooltip("Target wobble/flash duration (s)."), Range(0.05f, 2f)] private float targetReactSeconds = 0.45f;
        [Header("Combat feel - crossbow")]
        [SerializeField, Tooltip("Shot spread when fired from the hip without focusing (deg)."), Range(0f, 15f)] private float crossbowHipSpread = 4.5f;
        [SerializeField, Tooltip("Shot spread when fully focused (deg)."), Range(0f, 5f)] private float crossbowAimedSpread = 0.2f;
        [SerializeField, Tooltip("Seconds of holding aim to reach full focus."), Range(0.05f, 3f)] private float crossbowFocusSeconds = 0.55f;
        [SerializeField, Tooltip("Seconds to crank and load a new bolt after each shot."), Range(0.1f, 5f)] private float crossbowReloadSeconds = 1.15f;
        [SerializeField, Tooltip("Seconds a bolt stays stuck in terrain."), Range(0f, 30f)] private float boltStickSeconds = 6f;
        [SerializeField, Tooltip("Camera field of view while aiming (deg)."), Range(15f, 80f)] private float aimFieldOfView = 36f;
        [SerializeField, Tooltip("Camera distance while aiming (m)."), Range(0.5f, 5f)] private float aimCameraDistance = 2f;
        [SerializeField, Tooltip("Over-the-shoulder offset while aiming (m)."), Range(0f, 1.5f)] private float aimShoulderOffset = 0.6f;
        [SerializeField, Tooltip("Aim camera blend sharpness (1/s)."), Range(1f, 40f)] private float aimBlendSharpness = 11f;
        [SerializeField, Tooltip("Movement speed multiplier while aiming."), Range(0.1f, 1f)] private float aimMoveMultiplier = 0.45f;
        [SerializeField, Tooltip("Body turn sharpness toward the aim direction (1/s)."), Range(1f, 60f)] private float aimTurnSharpness = 22f;
        [SerializeField, Tooltip("Camera pitch kick per shot (deg)."), Range(0f, 10f)] private float shotKickDegrees = 1.6f;
        [SerializeField, Tooltip("Camera kick recovery sharpness (1/s)."), Range(1f, 40f)] private float shotKickRecovery = 12f;

        /// <summary>Delay from swing to the contact frame for impact effects.</summary>
        public float MeleeImpactDelay => meleeImpactDelay;
        /// <summary>Normal hit-stop duration.</summary>
        public float HitStopSeconds => hitStopSeconds;
        /// <summary>Heavy (finisher/kill) hit-stop duration.</summary>
        public float HitStopHeavySeconds => hitStopHeavySeconds;
        /// <summary>Time scale during hit-stop.</summary>
        public float HitStopScale => hitStopScale;
        /// <summary>Trauma per normal hit.</summary>
        public float ShakeHit => shakeHit;
        /// <summary>Trauma per heavy hit.</summary>
        public float ShakeHeavy => shakeHeavy;
        /// <summary>Trauma per crossbow shot.</summary>
        public float ShakeShot => shakeShot;
        /// <summary>Trauma when hurt.</summary>
        public float ShakeHurt => shakeHurt;
        /// <summary>Max shake rotation.</summary>
        public float ShakeMaxAngle => shakeMaxAngle;
        /// <summary>Max shake offset.</summary>
        public float ShakeMaxOffset => shakeMaxOffset;
        /// <summary>Shake noise frequency.</summary>
        public float ShakeFrequency => shakeFrequency;
        /// <summary>Trauma decay rate.</summary>
        public float ShakeDecay => shakeDecay;
        /// <summary>Normal swing lunge speed.</summary>
        public float LungeSpeed => lungeSpeed;
        /// <summary>Finisher lunge speed.</summary>
        public float FinisherLungeSpeed => finisherLungeSpeed;
        /// <summary>Sparks per hit.</summary>
        public int ImpactSparks => impactSparks;
        /// <summary>Sparks per heavy hit.</summary>
        public int ImpactHeavySparks => impactHeavySparks;
        /// <summary>Dust per terrain impact.</summary>
        public int ImpactDust => impactDust;
        /// <summary>Damage number lifetime.</summary>
        public float DamagePopupSeconds => damagePopupSeconds;
        /// <summary>Damage number rise.</summary>
        public float DamagePopupRise => damagePopupRise;
        /// <summary>Hit marker lifetime.</summary>
        public float HitMarkerSeconds => hitMarkerSeconds;
        /// <summary>Trail emission window after a swing.</summary>
        public float TrailEmitSeconds => trailEmitSeconds;
        /// <summary>Trail lifetime.</summary>
        public float TrailLifetime => trailLifetime;
        /// <summary>Target wobble amplitude.</summary>
        public float TargetWobbleDegrees => targetWobbleDegrees;
        /// <summary>Target reaction duration.</summary>
        public float TargetReactSeconds => targetReactSeconds;
        /// <summary>Hip-fire spread.</summary>
        public float CrossbowHipSpread => crossbowHipSpread;
        /// <summary>Focused spread.</summary>
        public float CrossbowAimedSpread => crossbowAimedSpread;
        /// <summary>Seconds to full focus.</summary>
        public float CrossbowFocusSeconds => crossbowFocusSeconds;
        /// <summary>Reload duration.</summary>
        public float CrossbowReloadSeconds => crossbowReloadSeconds;
        /// <summary>Stuck bolt lifetime.</summary>
        public float BoltStickSeconds => boltStickSeconds;
        /// <summary>Aim field of view.</summary>
        public float AimFieldOfView => aimFieldOfView;
        /// <summary>Aim camera distance.</summary>
        public float AimCameraDistance => aimCameraDistance;
        /// <summary>Aim shoulder offset.</summary>
        public float AimShoulderOffset => aimShoulderOffset;
        /// <summary>Aim camera blend sharpness.</summary>
        public float AimBlendSharpness => aimBlendSharpness;
        /// <summary>Aim move multiplier.</summary>
        public float AimMoveMultiplier => aimMoveMultiplier;
        /// <summary>Aim body turn sharpness.</summary>
        public float AimTurnSharpness => aimTurnSharpness;
        /// <summary>Shot camera kick.</summary>
        public float ShotKickDegrees => shotKickDegrees;
        /// <summary>Kick recovery sharpness.</summary>
        public float ShotKickRecovery => shotKickRecovery;
    }
}
