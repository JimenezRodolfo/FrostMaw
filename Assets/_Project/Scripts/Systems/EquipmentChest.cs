using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>One-shot training supply chest with an atomic complete-content backpack grant.</summary>
    public sealed class EquipmentChest : MonoBehaviour
    {
        [Header("Generated contents")]
        [SerializeField, Tooltip("Complete Frostpine set and training materials.")] private InventoryComponent.StarterStack[] contents;
        [SerializeField, Tooltip("Visual lid opened after a successful grant.")] private Transform lid;
        private bool opened;
        /// <summary>Whether this chest can still provide its contents.</summary>
        public bool Available => !opened;
        /// <summary>Wires generated stock and lid geometry.</summary>
        public void Configure(InventoryComponent.StarterStack[] stock, Transform lidTransform) { contents = stock; lid = lidTransform; }
        /// <summary>Restores the one-shot chest flag without granting any items.</summary>
        public void RestoreOpened(bool value) { opened = value; lid.localRotation = Quaternion.Euler(value ? -65f : 0f, 0f, 0f); }
        /// <summary>Grants the entire stock once; a full backpack neither consumes nor duplicates chest contents.</summary>
        public bool TryOpen(InventoryComponent inventory)
        {
            if (opened) return false;
            if (!inventory.TryAddBundle(contents)) { GameBootstrap.Instance?.Events.RaiseNotification("inventory.full"); return false; }
            opened = true; lid.localRotation = Quaternion.Euler(-65f, 0f, 0f); return true;
        }
    }
}

