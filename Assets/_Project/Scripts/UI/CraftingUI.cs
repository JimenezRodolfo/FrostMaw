using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;

namespace Abyss.UI
{
    /// <summary>Recipe list refreshed by inventory and crafting events.</summary>
    public sealed class CraftingUI : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Crafting gameplay state.")] private CraftingManager crafting;
        [SerializeField, Tooltip("Inventory ingredient counts.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Prebuilt recipe rows.")] private CraftingRecipeView[] rows;
        [SerializeField, Tooltip("Localized station and busy readout.")] private TMP_Text station;
        private GameEvents events;
        /// <summary>Wires generated recipe rows.</summary>
        public void Configure(CraftingManager jobs, InventoryComponent backpack, CraftingRecipeView[] views, TMP_Text stationLabel)
        { crafting = jobs; inventory = backpack; rows = views; station = stationLabel; }
        private void OnEnable()
        {
            events = GameBootstrap.Instance.Events; events.InventoryChanged += Refresh; events.CraftingChanged += Refresh; events.EquipmentChanged += Refresh; Refresh();
        }
        private void OnDisable() { if (events != null) { events.InventoryChanged -= Refresh; events.CraftingChanged -= Refresh; events.EquipmentChanged -= Refresh; } }
        private void Start() => Refresh();
        /// <summary>Rebuilds recipe eligibility and localized station presentation.</summary>
        public void Refresh()
        {
            for (int i = 0; i < rows.Length; i++) rows[i].Refresh(crafting, inventory);
            station.text = Loc.Get(crafting.IsBusy ? "craft.busy" : crafting.Station == CraftingStation.City ? "station.city" : crafting.Station == CraftingStation.Camp ? "station.camp" : "station.backpack");
        }
    }
}
