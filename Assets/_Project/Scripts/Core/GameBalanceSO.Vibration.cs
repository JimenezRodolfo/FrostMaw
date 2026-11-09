using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Vibration")]
        [SerializeField, Tooltip("Seconds between movement noises."), Min(0.01f)] private float vibrationInterval = 0.35f;
        [SerializeField, Tooltip("Hearing radius per meter/second of actual movement."), Min(0f)] private float movementVibration = 2f;
        [SerializeField, Tooltip("Mining hearing radius in meters."), Min(0f)] private float miningVibration = 18f;
        [SerializeField, Tooltip("Combat hearing radius in meters."), Min(0f)] private float combatVibration = 22f;
        [SerializeField, Tooltip("Jump hearing radius in meters."), Min(0f)] private float jumpVibration = 14f;
        [SerializeField, Tooltip("Crouched vibration multiplier."), Range(0f, 1f)] private float crouchVibration = 0.25f;
        [SerializeField, Tooltip("Heartbeat peak amplification."), Min(1f)] private float peakVibrationMultiplier = 3f;
        /// <summary>Movement sampling interval.</summary>
        public float VibrationInterval => vibrationInterval;
        /// <summary>Movement speed to audible radius conversion.</summary>
        public float MovementVibration => movementVibration;
        /// <summary>Mining action hearing radius.</summary>
        public float MiningVibration => miningVibration;
        /// <summary>Attack hearing radius.</summary>
        public float CombatVibration => combatVibration;
        /// <summary>Jump hearing radius.</summary>
        public float JumpVibration => jumpVibration;
        /// <summary>Multiplier applied while crouched.</summary>
        public float CrouchVibration => crouchVibration;
        /// <summary>Peak vibration amplification, default three.</summary>
        public float PeakVibrationMultiplier => peakVibrationMultiplier;
    }
}
