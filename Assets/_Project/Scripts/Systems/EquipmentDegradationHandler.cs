using Abyss.Core;
using Abyss.Player;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Tool wear API and event-driven intact/worn placeholder presentation.</summary>
    public sealed class EquipmentDegradationHandler : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Durability thresholds.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Owned tool instances.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Prebuilt intact tool model.")] private GameObject intactVisual;
        [SerializeField, Tooltip("Prebuilt worn tool model.")] private GameObject wornVisual;
        private GameEvents events;
        private PlayerStatsModifier modifiers;
        private void Awake() { if (inventory != null) modifiers = inventory.GetComponent<PlayerStatsModifier>(); }
        /// <summary>Wires inventory and prebuilt visual variants.</summary>
        public void Configure(GameBalanceSO tuning, InventoryComponent backpack, GameObject intact, GameObject worn)
        { balance = tuning; inventory = backpack; intactVisual = intact; wornVisual = worn; }
        private void OnEnable()
        {
            if (GameBootstrap.Instance != null) { events = GameBootstrap.Instance.Events; events.ToolChanged += Refresh; }
        }
        private void OnDisable() { if (events != null) events.ToolChanged -= Refresh; }
        private void Start() => Refresh();
        /// <summary>Spends tool durability after a successful extraction or future combat action.</summary>
        public bool UseTool(float multiplier = 1f, bool crystal = false)
        {
            if (!float.IsFinite(multiplier) || multiplier < 0f) return false;
            if (crystal && modifiers != null && inventory.SelectedTool != null && inventory.SelectedTool.Data is ToolItemSO tool && tool.Kind == ToolKind.Pickaxe)
                multiplier = Mathf.Max(multiplier, modifiers.CrystalWearMultiplier) * modifiers.CrystalSkillWearMultiplier * modifiers.CrystalGearWearMultiplier;
            return inventory.WearSelectedTool(balance.ToolWear * multiplier);
        }
        private void Refresh()
        {
            ItemInstance tool = inventory.SelectedTool;
            bool available = tool != null && !tool.IsBroken;
            bool worn = available && tool.Condition < balance.WornThreshold;
            intactVisual.SetActive(available && !worn); wornVisual.SetActive(worn);
        }
    }
}

