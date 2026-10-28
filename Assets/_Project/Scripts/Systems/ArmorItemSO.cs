using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Immutable armor definition; weight, durability and visual variants are inherited from ItemDataSO.</summary>
    [CreateAssetMenu(menuName = "Abyss/Items/Armor", fileName = "Armor")]
    public sealed class ArmorItemSO : ItemDataSO
    {
        [Header("Equipment")]
        [SerializeField, Tooltip("Wearable slot.")] private EquipmentSlot slot;
        [SerializeField, Tooltip("Crafting progression tier."), Range(0, 6)] private int tier;
        [SerializeField, Tooltip("Optional matching-set bonuses; city clothes have no set.")] private ArmorSetSO set;
        [Header("Insulation")]
        [SerializeField, Tooltip("Additive cold insulation."), Min(0f)] private float warmth;
        [SerializeField, Tooltip("Protected percentage of this piece's warmth."), Range(0f, 100f)] private float waterproof;
        [SerializeField, Tooltip("Additive heat protection."), Min(0f)] private float heatResist;
        [Header("Protection and traversal")]
        [SerializeField, Tooltip("Physical damage protection."), Min(0f)] private float defense;
        [SerializeField, Tooltip("Fractional bleeding resistance."), Range(0f, 1f)] private float bleedResist;
        [SerializeField, Tooltip("Additive climbing grip."), Min(0f)] private float grip;
        [SerializeField, Tooltip("Fractional vibration reduction."), Range(0f, 1f)] private float vibrationDampening;
        [SerializeField, Tooltip("Additional carrying capacity in kilograms."), Min(0f)] private float carryBonus;
        [SerializeField, Tooltip("Fraction of sandstorm visibility loss prevented."), Range(0f, 1f)] private float sandProtection;
        [SerializeField, Tooltip("Reduction of pickaxe wear on crystal nodes."), Range(0f, 1f)] private float crystalWearReduction;
        /// <summary>Fractional crystal-tool wear protection from this intact piece.</summary>
        public float CrystalWearReduction => crystalWearReduction;
        /// <summary>Fractional protection against sandstorm visibility loss.</summary>
        public float SandProtection => sandProtection;
        /// <summary>Slot occupied by this armor.</summary>
        public EquipmentSlot Slot => slot;
        /// <summary>Progression tier.</summary>
        public int Tier => tier;
        /// <summary>Optional shared set bonus definition.</summary>
        public ArmorSetSO Set => set;
        /// <summary>Stable matching-set identifier, empty for unassociated clothes.</summary>
        public string SetId => set != null ? set.SetId : string.Empty;
        /// <summary>Base cold insulation.</summary>
        public float Warmth => warmth;
        /// <summary>Waterproof protection percentage.</summary>
        public float Waterproof => waterproof;
        /// <summary>Heat protection.</summary>
        public float HeatResist => heatResist;
        /// <summary>Physical defense.</summary>
        public float Defense => defense;
        /// <summary>Fractional bleeding resistance.</summary>
        public float BleedResist => bleedResist;
        /// <summary>Climbing grip.</summary>
        public float Grip => grip;
        /// <summary>Fractional vibration damping.</summary>
        public float VibrationDampening => vibrationDampening;
        /// <summary>Extra carrying capacity.</summary>
        public float CarryBonus => carryBonus;
    }
}

