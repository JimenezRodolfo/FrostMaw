using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;
namespace Abyss.UI
{
    /// <summary>Event-driven paper-doll presenter; equipment gameplay stays in EquipmentComponent.</summary>
    public sealed class EquipmentUI : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Five-slot equipment model.")] private EquipmentComponent equipment;
        [SerializeField, Tooltip("Backpack screen and drag state.")] private InventoryUI inventory;
        [SerializeField, Tooltip("Shared tooltips.")] private TooltipUI tooltip;
        [SerializeField, Tooltip("Tuning for worn state.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Slot views in EquipmentSlot order.")] private EquipmentSlotView[] slots;
        [SerializeField, Tooltip("Aggregate statistics.")] private TMP_Text summary;
        [SerializeField, Tooltip("Candidate deltas.")] private TMP_Text comparison;
        [SerializeField, Tooltip("Active set bonuses.")] private TMP_Text setBonus;
        private GameEvents events;
        /// <summary>Shared tooltip used by anatomical slot views.</summary>
        public TooltipUI Tooltip => tooltip;
        /// <summary>Wires the generated paper-doll content.</summary>
        public void Configure(EquipmentComponent armor, InventoryUI backpack, TooltipUI help, GameBalanceSO tuning, EquipmentSlotView[] views, TMP_Text totals, TMP_Text delta, TMP_Text bonuses)
        { equipment = armor; inventory = backpack; tooltip = help; balance = tuning; slots = views; summary = totals; comparison = delta; setBonus = bonuses; }
        private void OnEnable()
        {
            GameBootstrap.Instance.Services.Register(this); events = GameBootstrap.Instance.Events;
            events.EquipmentChanged += Refresh; Refresh();
        }
        private void OnDisable()
        { if (events != null) events.EquipmentChanged -= Refresh; GameBootstrap.Instance?.Services.Unregister(this); tooltip.Hide(); }
        /// <summary>Refreshes body slots and totals after equipment or durability changes.</summary>
        public void Refresh()
        {
            for (int i = 0; i < slots.Length; i++) slots[i].Refresh(equipment.GetPiece((EquipmentSlot)i), balance.WornThreshold);
            EquipmentStats s = equipment.Stats;
            summary.SetText(Loc.Get("equipment.summary"), s.Warmth, s.Warmth > 0f ? 100f * s.WaterproofWarmth / s.Warmth : 0f, s.Defense, s.Grip * 100f, s.VibrationDampening * 100f, s.CarryBonus);
            setBonus.text = Loc.Get(s.FirstHypothermiaImmunity ? "equipment.set5" : s.ColdHungerReduction > 0f ? "equipment.set3" : "equipment.help");
            comparison.text = string.Empty;
        }
        /// <summary>Displays per-slot warmth, defense, grip and capacity changes on candidate hover.</summary>
        public void Preview(ItemInstance candidate)
        {
            if (candidate == null || candidate.IsEmpty || !(candidate.Data is ArmorItemSO armor)) { comparison.text = string.Empty; return; }
            ArmorInstance worn = equipment.GetPiece(armor.Slot); ArmorItemSO old = worn != null && !worn.IsBroken ? worn.Data : null;
            bool broken = candidate.IsBroken;
            comparison.SetText(Loc.Get("equipment.compare"), (broken ? 0f : armor.Warmth) - (old != null ? old.Warmth : 0f),
                (broken ? 0f : armor.Defense) - (old != null ? old.Defense : 0f),
                ((broken ? 0f : armor.Grip) - (old != null ? old.Grip : 0f)) * 100f,
                (broken ? 0f : armor.CarryBonus) - (old != null ? old.CarryBonus : 0f));
        }
        /// <summary>Requests unequip, displaying a full-backpack notification on failure.</summary>
        public void Unequip(EquipmentSlot slot)
        { if (!equipment.TryUnequip(slot) && !equipment.GetPiece(slot).IsEmpty) events?.RaiseNotification("inventory.full"); }
        /// <summary>Routes a drag from backpack into a matching body slot.</summary>
        public void Drop(EquipmentSlot slot) => inventory.DropArmor(slot);
    }
}
