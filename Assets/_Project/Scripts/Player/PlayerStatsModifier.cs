using System;
using Abyss.Core;
using UnityEngine;

namespace Abyss.Player
{
    /// <summary>Cached skill and equipment contributions without dependencies on future systems.</summary>
    [DisallowMultipleComponent]
    public sealed partial class PlayerStatsModifier : MonoBehaviour
    {
        /// <summary>Multipliers and additive bonuses supplied by equipment or skills.</summary>
        [Serializable]
        public partial struct Contribution
        {
            /// <summary>Additional maximum stamina fraction.</summary>
            public float staminaBonus;
            /// <summary>Additional regeneration fraction.</summary>
            public float regenBonus;
            /// <summary>Stamina drain reduction fraction.</summary>
            public float drainReduction;
            /// <summary>Hunger and thirst reduction fraction.</summary>
            public float vitalDrainReduction;
            /// <summary>Durability spending reduction fraction.</summary>
            public float durabilityReduction;
            /// <summary>Additional combat damage fraction.</summary>
            public float damageBonus;
            /// <summary>Vibration reduction fraction.</summary>
            public float vibrationReduction;
            /// <summary>Additive warmth.</summary>
            public float warmth;
            /// <summary>Additive heat resistance.</summary>
            public float heatResist;
            /// <summary>Additive defense.</summary>
            public float defense;
            /// <summary>Fractional bleeding resistance.</summary>
            public float bleedResist;
            /// <summary>Additive climbing grip.</summary>
            public float grip;
            /// <summary>Additive carrying capacity.</summary>
            public float carryBonus;
            /// <summary>Reduction of extra climbing cost caused by ice or rain.</summary>
            public float environmentalPenaltyReduction;
            /// <summary>Fraction of sandstorm visibility loss prevented.</summary>
            public float sandProtection;
        }
        private float environmentClimb = 1f;
        /// <summary>Climb cost after biome and weather-resistance skills.</summary>
        public float ClimbEnvironmentMultiplier => 1f + (environmentClimb - 1f) * (1f - Mathf.Clamp01(skills.environmentalPenaltyReduction + equipment.environmentalPenaltyReduction));
        /// <summary>Minimum thirst cost imposed by the biome.</summary>
        public float EnvironmentThirstMultiplier { get; private set; } = 1f;
        /// <summary>Crystal-node wear before general durability skills.</summary>
        public float CrystalWearMultiplier { get; private set; } = 1f;
        /// <summary>Whether biome-specific climbing has replaced the legacy depth fallback.</summary>
        public bool HasBiomeEnvironment { get; private set; }
        /// <summary>Replaces independent biome costs without overwriting skills, armor or backpack load.</summary>
        public void SetBiomeEnvironment(float climb, float thirst, float crystal, bool active)
        {
            environmentClimb = Mathf.Max(1f, climb); EnvironmentThirstMultiplier = Mathf.Max(1f, thirst);
            CrystalWearMultiplier = Mathf.Max(1f, crystal); HasBiomeEnvironment = active;
            events?.RaiseStatsChanged();
        }
        private float loadDrain = 1f;
        /// <summary>Movement speed after backpack encumbrance.</summary>
        private float loadMovement = 1f;
        private float disorientedUntil, disorientedMultiplier = 1f;
        /// <summary>Sets a temporary sonic movement penalty without modifying equipment or skills.</summary>
        public void ApplyDisorientation(float duration, float multiplier) { if (float.IsFinite(duration) && duration > 0f && float.IsFinite(multiplier)) { disorientedUntil = Time.time + duration; disorientedMultiplier = Mathf.Clamp01(multiplier); } }
        /// <summary>Movement after load and any active sonic disorientation.</summary>
        public float MovementMultiplier => loadMovement * debugSpeed * (Time.time < disorientedUntil ? disorientedMultiplier : 1f);
        private float debugSpeed = 1f;
        /// <summary>Development speed multiplier set by the console (1 = normal).</summary>
        public float DebugSpeed => debugSpeed;
        /// <summary>Sets the development speed multiplier for walking, sprinting and climbing.</summary>
        public void SetDebugSpeed(float multiplier) { if (float.IsFinite(multiplier) && multiplier > 0f) debugSpeed = multiplier; }
        /// <summary>Sets backpack speed and stamina costs without recursively publishing equipment changes.</summary>
        public void SetLoad(float speed, float drain)
        { loadMovement = Mathf.Clamp01(speed); loadDrain = Mathf.Max(1f, drain); Recalculate(false); }
        /// <summary>Combined sandstorm visibility-loss protection.</summary>
        public float SandProtection { get; private set; }
        private float campWarmth;
        /// <summary>Current implemented skill contribution for versioned persistence.</summary>
        public Contribution SkillState => skills;
        /// <summary>Sets temporary fire insulation without changing worn gear or skill state.</summary>
        public void SetCampWarmth(float value)
        { if (!float.IsFinite(value) || campWarmth == value) return; campWarmth = Mathf.Max(0f, value); Recalculate(); }
        /// <summary>Stages validated skills for a combined restore; equipment publication recomputes both sources together.</summary>
        public void StageSkillRestore(Contribution value) => skills = value;
        private Contribution skills;
        private Contribution equipment;
        private GameEvents events;
        /// <summary>Maximum stamina multiplier.</summary>
        public float MaxStaminaMultiplier { get; private set; } = 1f;
        /// <summary>Stamina recovery multiplier.</summary>
        public float RegenMultiplier { get; private set; } = 1f;
        /// <summary>Action drain multiplier.</summary>
        public float DrainMultiplier { get; private set; } = 1f;
        /// <summary>Vital decay multiplier.</summary>
        public float VitalDrainMultiplier { get; private set; } = 1f;
        /// <summary>Durability spending multiplier.</summary>
        public float DurabilityMultiplier { get; private set; } = 1f;
        /// <summary>Combat damage multiplier.</summary>
        public float DamageMultiplier { get; private set; } = 1f;
        /// <summary>Vibration intensity multiplier.</summary>
        public float VibrationMultiplier { get; private set; } = 1f;
        /// <summary>Total warmth.</summary>
        public float Warmth { get; private set; }
        /// <summary>Total heat resistance.</summary>
        public float HeatResist { get; private set; }
        /// <summary>Total physical defense.</summary>
        public float Defense { get; private set; }
        /// <summary>Combined fractional bleeding resistance.</summary>
        public float BleedResist { get; private set; }
        /// <summary>Total grip.</summary>
        public float Grip { get; private set; }
        /// <summary>Additional carry capacity.</summary>
        public float CarryBonus { get; private set; }
        /// <summary>Mass of all worn pieces, including broken pieces.</summary>
        public float EquipmentWeight { get; private set; }
        /// <summary>Replaces armor mass and modifiers in one stats notification.</summary>
        public void SetEquipment(Contribution value, float weight)
        { EquipmentWeight = Mathf.Max(0f, weight); equipment = value; Recalculate(); }
        private void Awake()
        {
            if (GameBootstrap.Instance != null) events = GameBootstrap.Instance.Events;
            Recalculate();
        }
        /// <summary>Replaces skill contributions and refreshes cached results.</summary>
        public void SetSkills(Contribution value) { skills = value; Recalculate(); }
        /// <summary>Replaces equipment contributions and refreshes cached results.</summary>
        public void SetEquipment(Contribution value) { equipment = value; Recalculate(); }
        private void Recalculate(bool publish = true)
        {
            MaxStaminaMultiplier = Mathf.Max(0f, 1f + skills.staminaBonus + equipment.staminaBonus);
            RegenMultiplier = Mathf.Max(0f, 1f + skills.regenBonus + equipment.regenBonus);
            DrainMultiplier = Mathf.Max(0f, 1f - skills.drainReduction - equipment.drainReduction) * loadDrain;
            VitalDrainMultiplier = Mathf.Max(0f, 1f - skills.vitalDrainReduction - equipment.vitalDrainReduction);
            DurabilityMultiplier = Mathf.Max(0f, 1f - skills.durabilityReduction - equipment.durabilityReduction);
            DamageMultiplier = Mathf.Max(0f, 1f + skills.damageBonus + equipment.damageBonus);
            VibrationMultiplier = Mathf.Max(0f, 1f - skills.vibrationReduction - equipment.vibrationReduction);
            Warmth = Mathf.Max(0f, skills.warmth + equipment.warmth + campWarmth);
            HeatResist = Mathf.Max(0f, skills.heatResist + equipment.heatResist);
            SandProtection = Mathf.Clamp01(skills.sandProtection + equipment.sandProtection);
            Defense = Mathf.Max(0f, skills.defense + equipment.defense);
            BleedResist = Mathf.Clamp01(skills.bleedResist + equipment.bleedResist);
            Grip = Mathf.Max(0f, skills.grip + equipment.grip);
            CarryBonus = Mathf.Max(0f, skills.carryBonus + equipment.carryBonus);
            if (publish) events?.RaiseStatsChanged();
        }
    }
}




