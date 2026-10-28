using System;
using UnityEngine;

namespace Abyss.Core
{
    /// <summary>Allocation-free pickup presentation payload.</summary>
    public readonly struct ItemPickup
    {
        /// <summary>Localized item name key.</summary>
        public readonly string NameKey;
        /// <summary>Item sprite.</summary>
        public readonly Sprite Icon;
        /// <summary>Granted quantity.</summary>
        public readonly int Amount;
        /// <summary>Creates a pickup payload.</summary>
        public ItemPickup(string nameKey, Sprite icon, int amount) { NameKey = nameKey; Icon = icon; Amount = amount; }
    }
    /// <summary>Decouples consumable piton stock from traversal.</summary>
    public interface IPitonStock
    {
        /// <summary>Remaining pitons.</summary>
        int PitonCount { get; }
        /// <summary>Consumes one piton if available.</summary>
        bool ConsumePiton();
    }
    public sealed partial class GameEvents
    {
        /// <summary>Raised after an inventory transaction commits.</summary>
        public event Action InventoryChanged;
        /// <summary>Raised after a tool selection changes.</summary>
        public event Action ToolChanged;
        /// <summary>Raised for an acquired item stack.</summary>
        public event Action<ItemPickup> ItemPickedUp;
        /// <summary>Raised after a crafting job changes.</summary>
        public event Action CraftingChanged;
        /// <summary>Broadcasts a committed inventory change.</summary>
        public void RaiseInventoryChanged() => InventoryChanged?.Invoke();
        /// <summary>Broadcasts current tool selection.</summary>
        public void RaiseToolChanged() => ToolChanged?.Invoke();
        /// <summary>Broadcasts a pickup.</summary>
        public void RaiseItemPickedUp(ItemPickup pickup) => ItemPickedUp?.Invoke(pickup);
        /// <summary>Broadcasts crafting job state.</summary>
        public void RaiseCraftingChanged() => CraftingChanged?.Invoke();
    }
}
