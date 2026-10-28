using UnityEngine;

namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Temperature accumulation")]
        [SerializeField, Tooltip("Seconds to full hypothermia at full cold exposure."), Min(1f)] private float hypothermiaSeconds = 60f;
        [SerializeField, Tooltip("Seconds to recover full hypothermia without severe cold."), Min(1f)] private float hypothermiaRecoverySeconds = 30f;
        [SerializeField, Tooltip("Seconds to full heat stroke at full heat exposure."), Min(1f)] private float heatStrokeSeconds = 60f;
        [SerializeField, Tooltip("Seconds to recover full heat stroke without severe heat."), Min(1f)] private float heatRecoverySeconds = 30f;
        [SerializeField, Tooltip("First hypothermia level protected by a complete Frostpine set."), Range(0f, 1f)] private float firstHypothermiaLevel = 0.5f;
        [Header("Temperature penalties")]
        [SerializeField, Tooltip("Maximum stamina capacity lost to full climate illness."), Range(0f, 1f)] private float temperatureCapacityLoss = 0.5f;
        [SerializeField, Tooltip("Maximum stamina recovery lost to full climate illness."), Range(0f, 1f)] private float temperatureRegenLoss = 0.75f;
        [SerializeField, Tooltip("Health per second lost at full hypothermia."), Min(0f)] private float hypothermiaDamage = 2f;
        [SerializeField, Tooltip("Health per second lost at full heat stroke."), Min(0f)] private float heatStrokeDamage = 2f;
        [SerializeField, Tooltip("Maximum heat exposure thirst multiplier."), Min(1f)] private float heatThirstMultiplier = 2f;
        /// <summary>Full cold illness accumulation duration.</summary>
        public float HypothermiaSeconds => hypothermiaSeconds;
        /// <summary>Full cold illness recovery duration.</summary>
        public float HypothermiaRecoverySeconds => hypothermiaRecoverySeconds;
        /// <summary>Full heat illness accumulation duration.</summary>
        public float HeatStrokeSeconds => heatStrokeSeconds;
        /// <summary>Full heat illness recovery duration.</summary>
        public float HeatRecoverySeconds => heatRecoverySeconds;
        /// <summary>Severity of the protected first hypothermia level.</summary>
        public float FirstHypothermiaLevel => firstHypothermiaLevel;
        /// <summary>Maximum proportional stamina capacity penalty.</summary>
        public float TemperatureCapacityLoss => temperatureCapacityLoss;
        /// <summary>Maximum proportional stamina regeneration penalty.</summary>
        public float TemperatureRegenLoss => temperatureRegenLoss;
        /// <summary>Severe hypothermia health drain per second.</summary>
        public float HypothermiaDamage => hypothermiaDamage;
        /// <summary>Severe heat stroke health drain per second.</summary>
        public float HeatStrokeDamage => heatStrokeDamage;
        /// <summary>Maximum thirst cost from heat exposure.</summary>
        public float HeatThirstMultiplier => heatThirstMultiplier;
    }
}
