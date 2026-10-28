using System;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Serializable per-piece condition retained across backpack and equipped-slot transfers.</summary>
    [Serializable]
    public sealed class ArmorInstance
    {
        [SerializeField, Tooltip("Armor catalog definition.")] private ArmorItemSO data;
        [SerializeField, Tooltip("Remaining durability."), Min(0f)] private float currentDurability;
        [SerializeField, Tooltip("Instance maximum including crafting bonuses."), Min(0f)] private float maximumDurability;
        /// <summary>Armor definition or null for an empty slot.</summary>
        public ArmorItemSO Data => data;
        /// <summary>Current durability points.</summary>
        public float CurrentDurability => currentDurability;
        /// <summary>Instance durability cap.</summary>
        public float MaximumDurability => maximumDurability;
        /// <summary>Whether no piece occupies this slot.</summary>
        public bool IsEmpty => data == null;
        /// <summary>Whether the equipped piece has no remaining durability.</summary>
        public bool IsBroken => !IsEmpty && currentDurability <= 0f;
        /// <summary>Normalized durability, zero for an empty slot.</summary>
        public float Condition => maximumDurability > 0f ? currentDurability / maximumDurability : 0f;
        internal void Initialize(ArmorItemSO definition)
        { data = definition; currentDurability = maximumDurability = definition != null ? definition.MaxDurability : 0f; }
        internal void CopyFrom(ItemInstance source)
        { data = source.Data as ArmorItemSO; currentDurability = source.CurrentDurability; maximumDurability = source.MaximumDurability; }
        internal void CopyFrom(ArmorInstance source)
        { data = source.data; currentDurability = source.currentDurability; maximumDurability = source.maximumDurability; }
        internal void WriteTo(ItemInstance target)
        {
            if (IsEmpty) { target.Clear(); return; }
            target.Initialize(data, 1, 0f, maximumDurability / data.MaxDurability);
            target.SetDurability(currentDurability);
        }
        internal void SetDurability(float value) => currentDurability = Mathf.Clamp(value, 0f, maximumDurability);
        internal void Clear() { data = null; currentDurability = maximumDurability = 0f; }
    }
}
