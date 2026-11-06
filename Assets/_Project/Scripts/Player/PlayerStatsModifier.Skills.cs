using Abyss.Core;
using UnityEngine;
namespace Abyss.Player
{
    public sealed partial class PlayerStatsModifier
    {
        public partial struct Contribution
        {
            /// <summary>Climbing jump cost reduction.</summary>
            public float climbJumpReduction;
            /// <summary>Extra durability cap of newly crafted items.</summary>
            public float craftedDurabilityBonus;
            /// <summary>Extra healing from food and medicine.</summary>
            public float healingBonus;
            /// <summary>Pickaxe wear reduction on crystal extraction only.</summary>
            public float crystalWearReduction;
            /// <summary>Independent crystal-tool protection contributed by armor.</summary>
            public float crystalGearReduction;
            /// <summary>Crafting material fraction recovered on a real break.</summary>
            public float scrapRecovery;
            /// <summary>Melee damage bonus against wildlife only.</summary>
            public float faunaMeleeBonus;
            /// <summary>Incoming damage reduction from Meadow creatures.</summary>
            public float meadowDamageReduction;
            /// <summary>Walking and climbing vibration reduction.</summary>
            public float traversalVibrationReduction;
            /// <summary>Maximum stamina fraction restored by Second Wind.</summary>
            public float secondWindRecovery;
            /// <summary>Damage multiplier for undetected or rear execution attacks.</summary>
            public float executionMultiplier;
            /// <summary>Enables controlled rapid wall sliding.</summary>
            public bool rapidDescent;
            /// <summary>Food and medicine also clear bleeding.</summary>
            public bool medicineStopsBleeding;
            /// <summary>Shows the synchronized Layer 6 heartbeat.</summary>
            public bool cardiacSynchrony;
        }
        private float nextSecondWind;
        /// <summary>Climbing jump action multiplier, independent of general drain.</summary>
        public float ClimbJumpMultiplier => 1f - Mathf.Clamp01(skills.climbJumpReduction);
        /// <summary>Cap multiplier used only when creating crafted output instances.</summary>
        public float CraftedDurabilityMultiplier => 1f + Mathf.Max(0f, skills.craftedDurabilityBonus);
        /// <summary>Healing multiplier for meals and medicine.</summary>
        public float HealingMultiplier => 1f + Mathf.Max(0f, skills.healingBonus);
        /// <summary>Crystal-only pickaxe wear multiplier.</summary>
        public float CrystalGearWearMultiplier => 1f - Mathf.Clamp01(equipment.crystalGearReduction);
        /// <summary>Crystal-only skill wear multiplier.</summary>
        public float CrystalSkillWearMultiplier => 1f - Mathf.Clamp01(skills.crystalWearReduction);
        /// <summary>Material recovery fraction at each actual break.</summary>
        public float ScrapRecovery => Mathf.Clamp01(skills.scrapRecovery);
        /// <summary>Melee multiplier applied to fauna targets.</summary>
        public float FaunaMeleeMultiplier => 1f + Mathf.Max(0f, skills.faunaMeleeBonus);
        /// <summary>Damage multiplier for attacks originating from Layer 5 wildlife.</summary>
        public float MeadowDamageMultiplier => 1f - Mathf.Clamp01(skills.meadowDamageReduction);
        /// <summary>Walking and climbing vibration multiplier, before armor and general modifiers.</summary>
        public float TraversalVibrationMultiplier => 1f - Mathf.Clamp01(skills.traversalVibrationReduction);
        /// <summary>Conditional execution multiplier, one when locked.</summary>
        public float ExecutionMultiplier => Mathf.Max(1f, skills.executionMultiplier);
        /// <summary>Whether rapid wall sliding is unlocked.</summary>
        public bool HasRapidDescent => skills.rapidDescent;
        /// <summary>Whether meals and medicine cure bleeding.</summary>
        public bool MedicineStopsBleeding => skills.medicineStopsBleeding;
        /// <summary>Whether the Layer 6 heartbeat HUD is unlocked.</summary>
        public bool HasCardiacSynchrony => skills.cardiacSynchrony;
        /// <summary>Remaining scaled expedition seconds before Second Wind can trigger.</summary>
        public float SecondWindRemaining
        {
            get
            {
                // (t + cooldown) - t can round above the cooldown late in a session, which the save validator rejects
                float remaining = Mathf.Max(0f, nextSecondWind - Time.time);
                GameBootstrap session = GameBootstrap.Instance;
                return session != null ? Mathf.Min(remaining, session.Balance.SecondWindCooldown) : remaining;
            }
        }
        /// <summary>Restores an already validated cooldown without clearing it on death.</summary>
        public void RestoreSecondWind(float remaining) => nextSecondWind = Time.time + Mathf.Max(0f, remaining);
        /// <summary>Recovers once on climbing depletion; callers retain wall support only on success.</summary>
        public bool TryRecoverClimbing(StaminaComponent stamina)
        {
            GameBootstrap session = GameBootstrap.Instance;
            if (skills.secondWindRecovery <= 0f || stamina == null || !stamina.IsDepleted || SecondWindRemaining > 0f || session == null) return false;
            nextSecondWind = Time.time + session.Balance.SecondWindCooldown;
            stamina.Restore(stamina.Maximum * Mathf.Clamp01(skills.secondWindRecovery));
            return !stamina.IsDepleted;
        }
        /// <summary>Rejects invalid optional Batch 5 fields when validating older scenes without the skill service.</summary>
        public static bool ValidSkillFields(Contribution value)
        {
            return Fraction(value.crystalGearReduction) && Fraction(value.climbJumpReduction) && Fraction(value.crystalWearReduction) && Fraction(value.scrapRecovery)
                && Fraction(value.meadowDamageReduction) && Fraction(value.traversalVibrationReduction) && Fraction(value.secondWindRecovery)
                && Bonus(value.craftedDurabilityBonus) && Bonus(value.healingBonus) && Bonus(value.faunaMeleeBonus) && Bonus(value.executionMultiplier);
        }
        private static bool Fraction(float value) => float.IsFinite(value) && value >= 0f && value <= 1f;
        private static bool Bonus(float value) => float.IsFinite(value) && value >= 0f && value <= 5f;
    }
}
