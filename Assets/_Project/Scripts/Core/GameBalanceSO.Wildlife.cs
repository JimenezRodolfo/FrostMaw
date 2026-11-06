using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Wildlife behavior")]
        [SerializeField, Tooltip("Distance at which ready encounters simulate."), Min(5f)] private float encounterVerticalWindow = 30f;
        [SerializeField, Tooltip("Wildlife sight distance."), Min(1f)] private float wildlifeSight = 8f;
        [SerializeField, Tooltip("Time to telegraph before a pursuit."), Min(0f)] private float wildlifeAlertSeconds = 0.8f;
        [SerializeField, Tooltip("Minimum delay between creature hits."), Min(0.1f)] private float wildlifeAttackCooldown = 1.6f;
        [SerializeField, Tooltip("Low-health fraction that triggers flee."), Range(0f, 1f)] private float wildlifeFleeFraction = 0.2f;
        [SerializeField, Tooltip("Patrol waypoint radius."), Min(0.1f)] private float wildlifePatrolRadius = 3f;
        [SerializeField, Tooltip("Melee bite/sting range."), Min(0.1f)] private float wildlifeAttackRange = 1.8f;
        [SerializeField, Tooltip("Status duration from creature attacks."), Min(0.1f)] private float wildlifeStatusSeconds = 12f;
        [SerializeField, Tooltip("Sonic bat disorientation duration."), Min(0.1f)] private float sonicSlowSeconds = 2f;
        [SerializeField, Tooltip("Movement multiplier while disoriented."), Range(0.1f, 1f)] private float sonicSlowMultiplier = 0.55f;
        /// <summary>Encounter simulation depth window.</summary>
        public float EncounterVerticalWindow => encounterVerticalWindow;
        /// <summary>Wildlife detection distance.</summary>
        public float WildlifeSight => wildlifeSight;
        /// <summary>Alert telegraph duration.</summary>
        public float WildlifeAlertSeconds => wildlifeAlertSeconds;
        /// <summary>Creature attack cooldown.</summary>
        public float WildlifeAttackCooldown => wildlifeAttackCooldown;
        /// <summary>Health fraction that causes fleeing.</summary>
        public float WildlifeFleeFraction => wildlifeFleeFraction;
        /// <summary>Radius of patrol points around spawn.</summary>
        public float WildlifePatrolRadius => wildlifePatrolRadius;
        /// <summary>Ordinary bite range.</summary>
        public float WildlifeAttackRange => wildlifeAttackRange;
        /// <summary>Bleeding and poison duration.</summary>
        public float WildlifeStatusSeconds => wildlifeStatusSeconds;
        /// <summary>Sonic disorientation duration.</summary>
        public float SonicSlowSeconds => sonicSlowSeconds;
        /// <summary>Sonic disorientation movement multiplier.</summary>
        public float SonicSlowMultiplier => sonicSlowMultiplier;
    }
}
