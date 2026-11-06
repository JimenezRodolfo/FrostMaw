using System;
using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Prebuilt event-driven intact/worn held weapon variants.</summary>
    public sealed class WeaponVisuals : MonoBehaviour
    {
        /// <summary>One authored weapon and its prewarmed visual states.</summary>
        [Serializable]
        public struct Binding
        {
            /// <summary>Catalog weapon.</summary>
            public WeaponItemSO definition;
            /// <summary>Intact model.</summary>
            public GameObject intact;
            /// <summary>Worn model.</summary>
            public GameObject worn;
        }
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Condition thresholds.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Weapon state source.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Prewarmed models for every weapon.")] private Binding[] bindings;
        private GameEvents events;
        /// <summary>Wires the cached variants.</summary>
        public void Configure(GameBalanceSO tuning, InventoryComponent pack, Binding[] views) { balance = tuning; inventory = pack; bindings = views; }
        private void OnEnable() { events = GameBootstrap.Instance.Events; events.WeaponChanged += Refresh; }
        private void Start() => Refresh();
        private void OnDisable() { if (events != null) events.WeaponChanged -= Refresh; }
        private void Refresh()
        {
            CombatWeapon weapon = inventory.Weapon;
            for (int i = 0; i < bindings.Length; i++)
            {
                bool chosen = weapon.Usable && bindings[i].definition.ItemId == weapon.Id, worn = weapon.Condition < balance.WornThreshold;
                bindings[i].intact.SetActive(chosen && !worn); bindings[i].worn.SetActive(chosen && worn);
            }
        }
    }
}
