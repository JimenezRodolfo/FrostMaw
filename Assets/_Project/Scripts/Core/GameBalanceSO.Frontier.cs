using UnityEngine;

namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Surface Day and Night")]
        [SerializeField, Tooltip("Real seconds for one full day on the surface."), Min(30f)] private float dayLengthSeconds = 1200f;
        [SerializeField, Tooltip("Time of day at session start (0 midnight, 0.25 dawn, 0.5 noon, 0.75 dusk)."), Range(0f, 1f)] private float dayStartTime = 0.32f;
        [SerializeField, Tooltip("World height where the open sky ends: the hub rim and the Frost Gorge bowl (Layers 0-1) (m)."), Range(-400f, 0f)] private float surfaceBottomY = -300f;
        [SerializeField, Tooltip("Metres below the surface over which the day/night look fades out."), Min(1f)] private float surfaceFadeDepth = 40f;
        [SerializeField, Tooltip("Extra Warmth required under the open sky at full night."), Min(0f)] private float nightColdBonus = 35f;
        [SerializeField, Tooltip("Sun intensity multiplier at full night (moonlight)."), Range(0f, 1f)] private float nightSunScale = 0.16f;
        [SerializeField, Tooltip("Ambient light multiplier at full night."), Range(0f, 1f)] private float nightAmbientScale = 0.3f;
        [SerializeField, Tooltip("Post exposure change at full night (EV)."), Range(-3f, 0f)] private float nightExposure = -0.7f;
        [SerializeField, Tooltip("Sun elevation (sine) band over which dusk turns to night."), Range(0.02f, 0.6f)] private float twilightWidth = 0.22f;
        [Header("Objective Compass")]
        [SerializeField, Tooltip("Seconds between objective position refreshes while the marker is shown."), Range(0.05f, 2f)] private float compassRefreshSeconds = 0.3f;
        [SerializeField, Tooltip("Distance under which the objective counts as reached (m)."), Min(0f)] private float compassArriveDistance = 6f;
        [Header("Floating Drops")]
        [SerializeField, Tooltip("Walk-over pickup radius of floating drops (m)."), Range(0.3f, 5f)] private float dropPickupRadius = 1.6f;
        [SerializeField, Tooltip("Floating drop spin speed (deg/s)."), Range(0f, 720f)] private float dropSpinSpeed = 110f;
        [SerializeField, Tooltip("Floating drop hover height above its anchor (m)."), Range(0f, 2f)] private float dropHoverHeight = 0.55f;
        [SerializeField, Tooltip("Floating drop bob amplitude (m)."), Range(0f, 1f)] private float dropBobHeight = 0.12f;
        [SerializeField, Tooltip("Floating drop bob frequency (Hz)."), Range(0f, 5f)] private float dropBobSpeed = 0.8f;
        [SerializeField, Tooltip("Glow pulse frequency (Hz)."), Range(0f, 5f)] private float dropGlowPulse = 1.1f;
        [Header("Aimed Melee")]
        [SerializeField, Tooltip("Highest melee strike pitch above the horizon (deg)."), Range(0f, 89f)] private float meleeMaxPitchUp = 65f;
        [SerializeField, Tooltip("Lowest melee strike pitch below the horizon (deg)."), Range(0f, 89f)] private float meleeMaxPitchDown = 35f;
        [SerializeField, Tooltip("Seconds the body keeps facing the camera after an attack."), Range(0f, 3f)] private float attackFacingSeconds = 0.6f;
        [SerializeField, Tooltip("Fraction of the strike pitch shown by bending the upper spine."), Range(0f, 1f)] private float attackSpineBend = 0.7f;
        [SerializeField, Tooltip("Spine bend blend speed (1/s)."), Range(1f, 40f)] private float attackSpineSharpness = 14f;
        [Header("Woodcutting")]
        [SerializeField, Tooltip("Stamina per axe swing."), Min(0f)] private float chopStamina = 4f;
        [SerializeField, Tooltip("Seconds between axe swings."), Min(0.05f)] private float chopInterval = 0.45f;
        [SerializeField, Tooltip("Axe chop animation duration (s)."), Range(0.1f, 2f)] private float axeChopSeconds = 0.42f;
        [SerializeField, Tooltip("Basic axe durability."), Min(1f)] private float axeDurability = 90f;
        [SerializeField, Tooltip("Seconds before a failed swing repeats its warning while E is held."), Range(0.2f, 10f)] private float chopWarningRepeat = 2f;

        /// <summary>Real seconds per surface day.</summary>
        public float DayLengthSeconds => dayLengthSeconds;
        /// <summary>Time of day at session start.</summary>
        public float DayStartTime => dayStartTime;
        /// <summary>Lowest Y of the open surface.</summary>
        public float SurfaceBottomY => surfaceBottomY;
        /// <summary>Fade band of the day/night look below the surface.</summary>
        public float SurfaceFadeDepth => surfaceFadeDepth;
        /// <summary>Extra surface Warmth required at full night.</summary>
        public float NightColdBonus => nightColdBonus;
        /// <summary>Sun multiplier at full night.</summary>
        public float NightSunScale => nightSunScale;
        /// <summary>Ambient multiplier at full night.</summary>
        public float NightAmbientScale => nightAmbientScale;
        /// <summary>Exposure offset at full night.</summary>
        public float NightExposure => nightExposure;
        /// <summary>Twilight width in sun-elevation sine.</summary>
        public float TwilightWidth => twilightWidth;
        /// <summary>Compass objective refresh period.</summary>
        public float CompassRefreshSeconds => compassRefreshSeconds;
        /// <summary>Objective arrival distance.</summary>
        public float CompassArriveDistance => compassArriveDistance;
        /// <summary>Floating drop pickup radius.</summary>
        public float DropPickupRadius => dropPickupRadius;
        /// <summary>Floating drop spin speed.</summary>
        public float DropSpinSpeed => dropSpinSpeed;
        /// <summary>Floating drop hover height.</summary>
        public float DropHoverHeight => dropHoverHeight;
        /// <summary>Floating drop bob amplitude.</summary>
        public float DropBobHeight => dropBobHeight;
        /// <summary>Floating drop bob frequency.</summary>
        public float DropBobSpeed => dropBobSpeed;
        /// <summary>Floating drop glow pulse frequency.</summary>
        public float DropGlowPulse => dropGlowPulse;
        /// <summary>Highest melee pitch.</summary>
        public float MeleeMaxPitchUp => meleeMaxPitchUp;
        /// <summary>Lowest melee pitch.</summary>
        public float MeleeMaxPitchDown => meleeMaxPitchDown;
        /// <summary>Attack facing hold time.</summary>
        public float AttackFacingSeconds => attackFacingSeconds;
        /// <summary>Spine share of the strike pitch.</summary>
        public float AttackSpineBend => attackSpineBend;
        /// <summary>Spine bend blend speed.</summary>
        public float AttackSpineSharpness => attackSpineSharpness;
        /// <summary>Stamina per axe swing.</summary>
        public float ChopStamina => chopStamina;
        /// <summary>Seconds between axe swings.</summary>
        public float ChopInterval => chopInterval;
        /// <summary>Axe chop animation duration.</summary>
        public float AxeChopSeconds => axeChopSeconds;
        /// <summary>Basic axe durability.</summary>
        public float AxeDurability => axeDurability;
        /// <summary>Seconds before a failed swing repeats its warning while E is held.</summary>
        public float ChopWarningRepeat => chopWarningRepeat;
    }
}
