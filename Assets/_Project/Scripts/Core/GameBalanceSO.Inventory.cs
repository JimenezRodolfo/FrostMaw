using UnityEngine;

namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Inventory and extraction")]
        [SerializeField, Tooltip("Backpack slot count."), Range(8, 64)] private int inventorySlots = 24;
        [SerializeField, Tooltip("Weight before encumbrance penalties."), Min(1f)] private float carryCapacity = 20f;
        [SerializeField, Tooltip("Minimum speed at or above double capacity."), Range(0.1f, 1f)] private float loadedSpeed = 0.5f;
        [SerializeField, Tooltip("Extra stamina drain at double capacity."), Min(0f)] private float loadedDrain = 1f;
        [SerializeField, Tooltip("Stamina per extraction action."), Min(0f)] private float miningStamina = 3f;
        [SerializeField, Tooltip("Durability per successful extraction action."), Min(0f)] private float toolWear = 1f;
        [SerializeField, Tooltip("Delay between extraction actions."), Min(0.05f)] private float miningInterval = 0.4f;
        [SerializeField, Tooltip("Length of the pickaxe swing animation (s)."), Range(0.2f, 2f)] private float pickaxeSwingSeconds = 0.55f;
        [SerializeField, Tooltip("Minimum time between consumable uses."), Min(0f)] private float consumableCooldown = 0.5f;
        [SerializeField, Tooltip("Maximum placed pitons prewarmed for one scene."), Range(8, 256)] private int pitonPoolCapacity = 64;
        /// <summary>Inventory slot count.</summary>
        public int InventorySlots => inventorySlots;
        /// <summary>Base carrying capacity in kilograms.</summary>
        public float CarryCapacity => carryCapacity;
        /// <summary>Fully encumbered speed multiplier.</summary>
        public float LoadedSpeed => loadedSpeed;
        /// <summary>Fully encumbered extra drain.</summary>
        public float LoadedDrain => loadedDrain;
        /// <summary>Stamina per extraction hit.</summary>
        public float MiningStamina => miningStamina;
        /// <summary>Tool durability per extraction hit.</summary>
        public float ToolWear => toolWear;
        /// <summary>Mining action cooldown.</summary>
        public float MiningInterval => miningInterval;
        /// <summary>Length of the pickaxe swing animation.</summary>
        public float PickaxeSwingSeconds => pickaxeSwingSeconds;
        /// <summary>Consumable cooldown.</summary>
        public float ConsumableCooldown => consumableCooldown;
        /// <summary>Piton scene pool size.</summary>
        public int PitonPoolCapacity => pitonPoolCapacity;
    }
}
