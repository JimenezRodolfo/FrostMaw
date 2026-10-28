using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Value-only aggregate rebuilt only after equipment or durability changes.</summary>
    public struct EquipmentStats
    {
        /// <summary>Total insulation from unbroken pieces.</summary>
        public float Warmth { get; private set; }
        /// <summary>Warmth protected against wetness.</summary>
        public float WaterproofWarmth { get; private set; }
        /// <summary>Heat protection from unbroken pieces.</summary>
        public float HeatResist { get; private set; }
        /// <summary>Total physical defense.</summary>
        public float Defense { get; private set; }
        /// <summary>Clamped fractional bleeding resistance.</summary>
        public float BleedResist { get; private set; }
        /// <summary>Total climbing grip.</summary>
        public float Grip { get; private set; }
        /// <summary>Clamped fractional vibration reduction.</summary>
        public float VibrationDampening { get; private set; }
        /// <summary>Extra carrying capacity from intact pieces.</summary>
        public float CarryBonus { get; private set; }
        /// <summary>Weight of all pieces, including broken armor.</summary>
        public float Weight { get; private set; }
        /// <summary>Reduction of the additional cold hunger cost from active minor sets.</summary>
        public float ColdHungerReduction { get; private set; }
        /// <summary>Whether a complete matching set grants first-level hypothermia immunity.</summary>
        public bool FirstHypothermiaImmunity { get; private set; }
        /// <summary>Visibility-loss protection from unbroken equipment.</summary>
        public float SandProtection { get; private set; }
        /// <summary>Crystal-node tool-wear reduction from intact pieces.</summary>
        public float CrystalWearReduction { get; private set; }
        internal void Add(ArmorInstance piece)
        {
            if (piece.IsEmpty) return;
            ArmorItemSO item = piece.Data; Weight += item.Weight;
            if (piece.IsBroken) return;
            Warmth += item.Warmth; WaterproofWarmth += item.Warmth * item.Waterproof / 100f;
            SandProtection = Mathf.Clamp01(SandProtection + item.SandProtection);
            CrystalWearReduction = Mathf.Clamp01(CrystalWearReduction + item.CrystalWearReduction);
            HeatResist += item.HeatResist; Defense += item.Defense;
            BleedResist = Mathf.Clamp01(BleedResist + item.BleedResist); Grip += item.Grip;
            VibrationDampening = Mathf.Clamp01(VibrationDampening + item.VibrationDampening); CarryBonus += item.CarryBonus;
        }
        internal void ApplySet(ArmorSetSO set, int count)
        {
            if (count >= set.MinorPieces) { Defense += set.MinorDefense; BleedResist = Mathf.Clamp01(BleedResist + set.MinorBleedResist); }
            if (count >= set.MajorPieces) { Defense += set.MajorDefense; BleedResist = Mathf.Clamp01(BleedResist + set.MajorBleedResist); }
            if (count >= set.MinorPieces) ColdHungerReduction = Mathf.Clamp01(ColdHungerReduction + set.ColdHungerReduction);
            if (count >= set.MajorPieces) FirstHypothermiaImmunity |= set.FirstHypothermiaImmunity;
        }
    }
}

