using System;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Serializable mutable item state stored in a preallocated inventory slot.</summary>
    [Serializable]
    public sealed class ItemInstance
    {
        [SerializeField, Tooltip("Catalog definition.")] private ItemDataSO data;
        [SerializeField, Tooltip("Current quantity."), Min(0)] private int amount;
        [SerializeField, Tooltip("Remaining tool or weapon durability."), Min(0f)] private float currentDurability;
        [SerializeField, Tooltip("Instance durability cap, including crafting bonuses."), Min(0f)] private float maximumDurability;
        [SerializeField, Tooltip("Origin depth for relic pricing."), Min(0f)] private float extractionDepth;
        /// <summary>Catalog definition or null for an empty slot.</summary>
        public ItemDataSO Data => data;
        /// <summary>Current quantity.</summary>
        public int Amount => amount;
        /// <summary>Remaining durability.</summary>
        public float CurrentDurability => currentDurability;
        /// <summary>Instance maximum durability.</summary>
        public float MaximumDurability => maximumDurability;
        /// <summary>Extraction depth in meters.</summary>
        public float ExtractionDepth => extractionDepth;
        /// <summary>Whether this slot is empty.</summary>
        public bool IsEmpty => data == null || amount <= 0;
        /// <summary>Whether a durable item has broken.</summary>
        public bool IsBroken => !IsEmpty && maximumDurability > 0f && currentDurability <= 0f;
        /// <summary>Normalized condition, one for nondurable resources.</summary>
        public float Condition => maximumDurability > 0f ? currentDurability / maximumDurability : 1f;
        internal void Initialize(ItemDataSO definition, int quantity, float depth, float durabilityBonus = 1f)
        {
            data = definition; amount = quantity; extractionDepth = Mathf.Max(0f, depth);
            maximumDurability = definition.MaxDurability * durabilityBonus; currentDurability = maximumDurability;
        }
        internal void CopyFrom(ItemInstance source)
        {
            data = source.data; amount = source.amount; currentDurability = source.currentDurability;
            maximumDurability = source.maximumDurability; extractionDepth = source.extractionDepth;
        }
        internal void SetAmount(int value) { amount = value; if (amount <= 0) Clear(); }
        internal void SetDurability(float value) => currentDurability = Mathf.Clamp(value, 0f, maximumDurability);
        internal void Clear() { data = null; amount = 0; currentDurability = maximumDurability = extractionDepth = 0f; }
    }
}
