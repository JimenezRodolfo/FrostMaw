using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Event-driven hunger, thirst, burden, selected tool and consumable HUD.</summary>
    public sealed class SurvivalHUDController : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Vital display maxima.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Inventory presentation source.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Quickbar item definitions.")] private SurvivalInteractionController interactions;
        [SerializeField, Tooltip("Hunger value label.")] private TMP_Text hunger;
        [SerializeField, Tooltip("Thirst value label.")] private TMP_Text thirst;
        [SerializeField, Tooltip("Backpack load label.")] private TMP_Text weight;
        [SerializeField, Tooltip("Selected tool name.")] private TMP_Text toolName;
        [SerializeField, Tooltip("Selected tool state.")] private TMP_Text condition;
        [SerializeField, Tooltip("Selected tool icon and durability.")] private IconSlot tool;
        [SerializeField, Tooltip("Fixed consumable slots.")] private IconSlot[] quick;
        [SerializeField, Tooltip("Quickbar item names.")] private TMP_Text[] quickNames;
        [SerializeField, Tooltip("Prebuilt shared consumable cooldown indicators.")] private Image[] cooldowns;
        private GameEvents events;
        /// <summary>Wires generated survival HUD views.</summary>
        public void Configure(GameBalanceSO tuning, InventoryComponent backpack, SurvivalInteractionController commands,
            TMP_Text food, TMP_Text water, TMP_Text load, TMP_Text toolLabel, TMP_Text state, IconSlot held, IconSlot[] consumables, TMP_Text[] names, Image[] timers)
        { balance = tuning; inventory = backpack; interactions = commands; hunger = food; thirst = water; weight = load; toolName = toolLabel; condition = state; tool = held; quick = consumables; quickNames = names; cooldowns = timers; }
        private void OnEnable()
        {
            events = GameBootstrap.Instance.Events; events.StatChanged += OnStat; events.InventoryChanged += RefreshInventory;
            events.ToolChanged += RefreshTool; events.EquipmentChanged += RefreshInventory;
        }
        private void OnDisable()
        {
            if (events == null) return;
            events.StatChanged -= OnStat; events.InventoryChanged -= RefreshInventory; events.ToolChanged -= RefreshTool; events.EquipmentChanged -= RefreshInventory;
        }
        private void Start() { RefreshInventory(); RefreshTool(); }
        private void OnStat(string id, float value)
        {
            if (id == "consumableCooldown") { for (int i = 0; i < cooldowns.Length; i++) cooldowns[i].fillAmount = value; }
            else if (id == "hunger") hunger.SetText(Loc.Get("hud.hunger"), value * balance.MaxVital, balance.MaxVital);
            else if (id == "thirst") thirst.SetText(Loc.Get("hud.thirst"), value * balance.MaxVital, balance.MaxVital);
        }
        private void RefreshInventory()
        {
            weight.SetText(Loc.Get("inventory.weight"), inventory.Weight, inventory.Capacity);
            for (int i = 0; i < quick.Length; i++)
            {
                ConsumableItemSO item = interactions.GetQuickItem(i); int amount = inventory.Count(item);
                quick[i].Set(item.Icon, amount, amount > 0 ? 1f : 0f); quickNames[i].text = Loc.Get(item.NameKey);
            }
        }
        private void RefreshTool()
        {
            ItemInstance item = inventory.SelectedTool;
            tool.Set(item == null ? null : item.Data.Icon, item == null ? 0 : 1, item == null ? 0f : item.Condition);
            toolName.text = Loc.Get(item == null ? "inventory.no_tool" : item.Data.NameKey);
            condition.SetText(Loc.Get("inventory.condition"), item == null ? 0f : item.CurrentDurability, item == null ? 0f : item.MaximumDurability);
        }
    }
}
