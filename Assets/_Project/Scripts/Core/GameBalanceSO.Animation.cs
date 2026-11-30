using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Character Animation")]
        [SerializeField, Tooltip("Measured ground speed of the walk cycle at 1x (stance-foot speed, m/s)."), Min(0.05f)] private float walkCycleSpeed = 1.5f;
        [SerializeField, Tooltip("Measured ground speed of the jog cycle at 1x; used around the 4 m/s walk (m/s)."), Min(0.05f)] private float jogCycleSpeed = 4.23f;
        [SerializeField, Tooltip("Measured ground speed of the sprint cycle at 1x; used around the 7 m/s sprint (m/s)."), Min(0.05f)] private float sprintCycleSpeed = 6.75f;
        [SerializeField, Tooltip("Measured ground speed of the crouch-walk cycle at 1x (m/s)."), Min(0.05f)] private float crouchCycleSpeed = 1.58f;
        [SerializeField, Tooltip("Horizontal speed below which the character is considered idle (m/s)."), Min(0f)] private float animationIdleSpeed = 0.15f;
        [SerializeField, Tooltip("Smoothing time for animator speed and climb direction parameters (s)."), Range(0f, 0.5f)] private float animationSpeedDamping = 0.08f;
        [SerializeField, Tooltip("Lowest locomotion playback rate when speed is below the slowest cycle."), Range(0.3f, 1f)] private float locomotionTempoMin = 0.7f;
        [SerializeField, Tooltip("Highest locomotion playback rate when speed exceeds the fastest cycle (keeps cadence natural)."), Range(1f, 2f)] private float locomotionTempoMax = 1.4f;
        [SerializeField, Tooltip("Cross-fade duration between animation states (s)."), Range(0f, 0.5f)] private float animationCrossFade = 0.15f;
        [SerializeField, Tooltip("Seconds standing still before an idle fidget plays (BotW-style look-around)."), Min(1f)] private float idleFidgetDelay = 12f;
        [SerializeField, Tooltip("Fall height that plays the hard-landing knockdown instead of the normal landing (m)."), Min(0f)] private float hardLandHeight = 6f;
        [SerializeField, Tooltip("Damage as a fraction of max health that plays the knockdown instead of the light hit reaction."), Range(0.01f, 1f)] private float heavyHitFraction = 0.25f;
        [SerializeField, Tooltip("Seconds after an attack during which the next attack continues the 3-hit combo."), Min(0.1f)] private float comboWindow = 0.9f;
        [SerializeField, Tooltip("Seconds the tool stays in the hand after a mining swing before it is stowed on the back."), Min(0.1f)] private float toolInHandSeconds = 2f;
        [SerializeField, Tooltip("Seconds the weapon stays drawn after the last attack before it is sheathed on the back."), Min(0.1f)] private float weaponDrawSeconds = 6f;
        [SerializeField, Tooltip("Tint applied to skinned armor materials for the worn (<25%) visual.")] private Color armorWornTint = new Color(0.62f, 0.58f, 0.55f, 1f);
        /// <summary>Measured 1x ground speed of the walk cycle.</summary>
        public float WalkCycleSpeed => walkCycleSpeed;
        /// <summary>Measured 1x ground speed of the jog cycle.</summary>
        public float JogCycleSpeed => jogCycleSpeed;
        /// <summary>Measured 1x ground speed of the sprint cycle.</summary>
        public float SprintCycleSpeed => sprintCycleSpeed;
        /// <summary>Measured 1x ground speed of the crouch-walk cycle.</summary>
        public float CrouchCycleSpeed => crouchCycleSpeed;
        /// <summary>Speed below which the character counts as idle.</summary>
        public float AnimationIdleSpeed => animationIdleSpeed;
        /// <summary>Damping time for animator parameters.</summary>
        public float AnimationSpeedDamping => animationSpeedDamping;
        /// <summary>Minimum locomotion playback rate.</summary>
        public float LocomotionTempoMin => locomotionTempoMin;
        /// <summary>Maximum locomotion playback rate.</summary>
        public float LocomotionTempoMax => locomotionTempoMax;
        /// <summary>Cross-fade duration between states.</summary>
        public float AnimationCrossFade => animationCrossFade;
        /// <summary>Idle time before a fidget plays.</summary>
        public float IdleFidgetDelay => idleFidgetDelay;
        /// <summary>Fall height that triggers the hard landing.</summary>
        public float HardLandHeight => hardLandHeight;
        /// <summary>Damage fraction that triggers the knockdown.</summary>
        public float HeavyHitFraction => heavyHitFraction;
        /// <summary>Combo continuation window.</summary>
        public float ComboWindow => comboWindow;
        /// <summary>Seconds the weapon stays drawn after attacking.</summary>
        public float WeaponDrawSeconds => weaponDrawSeconds;
        /// <summary>Seconds the tool stays in hand after mining.</summary>
        public float ToolInHandSeconds => toolInHandSeconds;
        /// <summary>Tint for worn skinned armor materials.</summary>
        public Color ArmorWornTint => armorWornTint;
    }
}
