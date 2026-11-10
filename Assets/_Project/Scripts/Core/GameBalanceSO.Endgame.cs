using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Blind creatures")]
        [SerializeField, Tooltip("Ordinary blind creature health."), Min(1f)] private float blindHealth = 90f;
        [SerializeField, Tooltip("Ordinary blind creature movement speed."), Min(0f)] private float blindSpeed = 3f;
        [SerializeField, Tooltip("Ordinary blind creature damage."), Min(0f)] private float blindDamage = 15f;
        [SerializeField, Tooltip("Seconds retaining the last audible position."), Min(0.1f)] private float vibrationMemory = 5f;
        [SerializeField, Tooltip("Attack windup before impact."), Min(0.1f)] private float blindWindup = 0.8f;
        [SerializeField, Tooltip("Rest after impact."), Min(0.1f)] private float blindRecovery = 1.2f;
        [Header("Guardian")]
        [SerializeField, Tooltip("Guardian maximum health."), Min(1f)] private float guardianHealth = 450f;
        [SerializeField, Tooltip("Health fractions entering phases two and three.")] private Vector2 guardianThresholds = new Vector2(0.66f, 0.33f);
        [SerializeField, Tooltip("Movement speed by phase.")] private Vector3 guardianSpeed = new Vector3(2f, 3f, 4f);
        [SerializeField, Tooltip("Damage by phase.")] private Vector3 guardianDamage = new Vector3(22f, 28f, 35f);
        [SerializeField, Tooltip("Windup seconds by phase.")] private Vector3 guardianWindup = new Vector3(1.2f, 0.9f, 0.65f);
        [SerializeField, Tooltip("Impact radius by phase; third phase is an area slam.")] private Vector3 guardianRange = new Vector3(2.2f, 2.7f, 3.5f);
        [SerializeField, Tooltip("Half width of the permanently open descent shaft."), Min(1f)] private float finalShaftHalfWidth = 2f;
        [SerializeField, Tooltip("Silent set piece durability."), Min(1f)] private float silentArmorDurability = 200f;
        /// <summary>Blind creature maximum health.</summary>
        public float BlindHealth => blindHealth;
        /// <summary>Blind creature movement speed.</summary>
        public float BlindSpeed => blindSpeed;
        /// <summary>Blind creature impact damage.</summary>
        public float BlindDamage => blindDamage;
        /// <summary>Last-heard location lifetime.</summary>
        public float VibrationMemory => vibrationMemory;
        /// <summary>Normal creature telegraph duration.</summary>
        public float BlindWindup => blindWindup;
        /// <summary>Recovery between blind attacks.</summary>
        public float BlindRecovery => blindRecovery;
        /// <summary>Guardian maximum health.</summary>
        public float GuardianHealth => guardianHealth;
        /// <summary>Guardian phase transition health fractions.</summary>
        public Vector2 GuardianThresholds => guardianThresholds;
        /// <summary>Guardian movement speeds by phase.</summary>
        public Vector3 GuardianSpeed => guardianSpeed;
        /// <summary>Guardian impact damages by phase.</summary>
        public Vector3 GuardianDamage => guardianDamage;
        /// <summary>Guardian telegraph duration by phase.</summary>
        public Vector3 GuardianWindup => guardianWindup;
        /// <summary>Guardian slam radii by phase.</summary>
        public Vector3 GuardianRange => guardianRange;
        /// <summary>Permanently open central shaft half width.</summary>
        public float FinalShaftHalfWidth => finalShaftHalfWidth;
        /// <summary>Silent armor piece maximum condition.</summary>
        public float SilentArmorDurability => silentArmorDurability;
    }
}
