using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Lossless death backpack retained outside additive terrain scene lifetimes.</summary>
    public sealed class LootBag : MonoBehaviour
    {
        [Header("Generated binding")]
        [SerializeField, Tooltip("Backpack capacity and interaction distance.")] private GameBalanceSO balance;
        /// <summary>Exact dropped runtime instances.</summary>
        public ItemStorage Items { get; private set; }
        /// <summary>Whether this bag still holds recoverable items.</summary>
        public bool HasLoot => Items != null && !Items.IsEmpty;
        /// <summary>Wires central capacity before Awake.</summary>
        public void Configure(GameBalanceSO tuning) => balance = tuning;
        private void Awake() { if (balance != null) Items = new ItemStorage(balance.InventorySlots); }
        internal void ReplaceContents(ItemStorage contents) => Items = contents;
        /// <summary>Recovers the entire bag within reach or changes neither backpack nor bag.</summary>
        public bool TryRecover(InventoryComponent inventory)
        {
            if (!isActiveAndEnabled || inventory == null || !HasLoot || (inventory.transform.position - transform.position).sqrMagnitude > balance.InteractionRadius * balance.InteractionRadius) return false;
            if (GameBootstrap.Instance != null && GameBootstrap.Instance.Services.TryGet(out IPlayerVitals vitals) && vitals.Health <= 0f) return false;
            if (!inventory.TryRecoverAll(Items)) return false;
            gameObject.SetActive(false); GameBootstrap.Instance?.Events.RaiseExpeditionChanged(); return true;
        }
        /// <summary>Captures the death position and exact dropped instances.</summary>
        public LootBagRecord Capture() => new LootBagRecord { position = transform.position, items = Items.Capture() };
    }
}
