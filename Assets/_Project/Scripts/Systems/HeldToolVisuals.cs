using System;
using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Shows the fitted model of the selected tool (pickaxe, knife...) in the explorer's hand, intact or worn.</summary>
    public sealed class HeldToolVisuals : MonoBehaviour
    {
        /// <summary>One tool definition and its prebuilt intact/worn hand models.</summary>
        [Serializable]
        public struct Binding
        {
            /// <summary>Tool definition.</summary>
            public ItemDataSO definition;
            /// <summary>Model shown above the worn threshold.</summary>
            public GameObject intact;
            /// <summary>Model shown at or below the worn threshold.</summary>
            public GameObject worn;
        }
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Selected tool source.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Worn threshold.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Prebuilt models per tool.")] private Binding[] bindings;
        private GameEvents events;

        /// <summary>Wires generated tool models; called by BatchSceneBuilder.</summary>
        public void Configure(InventoryComponent pack, GameBalanceSO tuning, Binding[] views) { inventory = pack; balance = tuning; bindings = views; }

        private void OnEnable()
        {
            events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (events != null) events.ToolChanged += Refresh;
        }
        private void OnDisable() { if (events != null) events.ToolChanged -= Refresh; }
        private void Start() => Refresh();

        private void Refresh()
        {
            if (inventory == null || balance == null || bindings == null) return;
            ItemInstance tool = inventory.SelectedTool;
            bool usable = tool != null && !tool.IsEmpty && !tool.IsBroken;
            bool worn = usable && tool.Condition < balance.WornThreshold;
            for (int i = 0; i < bindings.Length; i++)
            {
                bool chosen = usable && bindings[i].definition == tool.Data;
                if (bindings[i].intact != null) bindings[i].intact.SetActive(chosen && !worn);
                if (bindings[i].worn != null) bindings[i].worn.SetActive(chosen && worn);
            }
        }
    }
}
