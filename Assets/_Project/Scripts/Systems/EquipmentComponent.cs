using System;
using Abyss.Core;
using Abyss.Player;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Owns five armor instances, atomic backpack transfers and event-driven cached armor statistics.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-30)]
    public sealed partial class EquipmentComponent : MonoBehaviour
    {
        /// <summary>Number of stable armor slots.</summary>
        public const int SlotCount = 5;
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Durability warning thresholds.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Backpack for armor transfers.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Cached aggregate consumed by player systems.")] private PlayerStatsModifier modifiers;
        [SerializeField, Tooltip("Initial armor definitions; at most one per slot.")] private ArmorItemSO[] starterArmor = Array.Empty<ArmorItemSO>();
        private readonly ArmorInstance[] pieces = new ArmorInstance[SlotCount];
        private readonly ArmorInstance transfer = new ArmorInstance();
        private GameBootstrap bootstrap;
        /// <summary>Cached value-only equipment aggregate.</summary>
        public EquipmentStats Stats { get; private set; }
        /// <summary>Wires armor and backpack dependencies before Awake.</summary>
        public void Configure(GameBalanceSO tuning, InventoryComponent backpack, PlayerStatsModifier stats, ArmorItemSO[] initial)
        { balance = tuning; inventory = backpack; modifiers = stats; starterArmor = initial ?? Array.Empty<ArmorItemSO>(); }
        private void Awake()
        {
            if (balance == null || inventory == null || modifiers == null) { enabled = false; return; }
            bootstrap = GameBootstrap.Instance;
            for (int i = 0; i < pieces.Length; i++) pieces[i] = new ArmorInstance();
            for (int i = 0; i < starterArmor.Length; i++)
            {
                ArmorItemSO item = starterArmor[i];
                if (item == null || (uint)item.Slot >= SlotCount || item.MaxDurability <= 0f) continue;
                pieces[(int)item.Slot].Initialize(item);
            }
        }
        private void OnEnable()
        {
            if (pieces[0] == null) return;
            bootstrap?.Services.Register(this);
            if (bootstrap != null) bootstrap.Events.PhysicalDamageApplied += OnPhysicalDamage;
            Recalculate();
        }
        private void OnDisable()
        {
            bootstrap?.Services.Unregister(this);
            if (bootstrap != null) bootstrap.Events.PhysicalDamageApplied -= OnPhysicalDamage;
            modifiers?.SetEquipment(default, 0f); Stats = default;
            bootstrap?.Events.RaiseEquipmentChanged();
        }
        /// <summary>Returns a stable read-only instance view, or null for an invalid slot.</summary>
        public ArmorInstance GetPiece(EquipmentSlot slot) => (uint)slot < SlotCount ? pieces[(int)slot] : null;
        /// <summary>Equips one backpack piece, returning the previous piece to the same backpack slot atomically.</summary>
        public bool TryEquip(int backpackIndex)
        {
            if (!isActiveAndEnabled) return false;
            ItemInstance source = inventory.GetSlot(backpackIndex);
            if (source == null || source.IsEmpty || !(source.Data is ArmorItemSO item) || (uint)item.Slot >= SlotCount) return false;
            ArmorInstance target = pieces[(int)item.Slot];
            if (!inventory.ExchangeArmor(backpackIndex, target, transfer)) return false;
            target.CopyFrom(transfer); Recalculate(); inventory.PublishEquipmentExchange(); return true;
        }
        /// <summary>Returns a worn piece to an empty backpack slot, leaving both unchanged when full.</summary>
        public bool TryUnequip(EquipmentSlot slot)
        {
            ArmorInstance target = GetPiece(slot);
            if (!isActiveAndEnabled || target == null || target.IsEmpty || !inventory.ExchangeArmor(-1, target, transfer)) return false;
            target.Clear(); Recalculate(); inventory.PublishEquipmentExchange(); return true;
        }
        /// <summary>Spends modified durability on one piece and refreshes stats and condition warnings.</summary>
        public bool Wear(EquipmentSlot slot, float amount)
        {
            ArmorInstance piece = GetPiece(slot);
            if (!isActiveAndEnabled || piece == null || piece.IsEmpty || piece.IsBroken || !float.IsFinite(amount) || amount <= 0f) return false;
            float previous = piece.Condition;
            piece.SetDurability(piece.CurrentDurability - amount * modifiers.DurabilityMultiplier);
            if (previous == piece.Condition) return false;
            if (piece.IsBroken) bootstrap?.Events.RaiseNotification("equipment.broken");
            else if (previous >= balance.WornThreshold && piece.Condition < balance.WornThreshold) bootstrap?.Events.RaiseNotification("equipment.worn");
            Recalculate(); if (piece.IsBroken) bootstrap?.Events.RaiseItemBroken(piece.Data.ItemId); return true;
        }
        /// <summary>Restores durability on one equipped piece; recipe costs are handled by the crafting transaction.</summary>
        public bool Repair(EquipmentSlot slot, float amount)
        {
            ArmorInstance piece = GetPiece(slot);
            if (!isActiveAndEnabled || piece == null || piece.IsEmpty || !float.IsFinite(amount) || amount <= 0f || piece.CurrentDurability >= piece.MaximumDurability) return false;
            piece.SetDurability(piece.CurrentDurability + amount); Recalculate(); return true;
        }
        private void OnPhysicalDamage(float amount) => WearAll(amount * balance.ArmorHitWear);
        private void WearAll(float amount)
        { for (int i = 0; i < SlotCount; i++) Wear((EquipmentSlot)i, amount); }
        /// <summary>Spends durability on clothing under severe cold or heat, respecting development invulnerability.</summary>
        public void WearExposure(float exposure, float duration)
        {
            if (bootstrap != null && bootstrap.Services.TryGet(out DebugCheatState cheats) && cheats.GodMode) return;
            if (exposure > balance.SevereExposure) WearAll(exposure * balance.ArmorExposureWear * duration);
        }
        /// <summary>Sets all occupied pieces to a normalized condition for development verification.</summary>
        public void SetCondition(float condition)
        {
            if (!isActiveAndEnabled || !float.IsFinite(condition)) return;
            for (int i = 0; i < pieces.Length; i++) if (!pieces[i].IsEmpty) pieces[i].SetDurability(pieces[i].MaximumDurability * Mathf.Clamp01(condition));
            Recalculate();
        }
        private void Recalculate()
        {
            EquipmentStats result = default;
            for (int i = 0; i < pieces.Length; i++) result.Add(pieces[i]);
            for (int i = 0; i < pieces.Length; i++)
            {
                ArmorInstance piece = pieces[i];
                if (piece.IsEmpty || piece.IsBroken || piece.Data.Set == null) continue;
                ArmorSetSO set = piece.Data.Set; bool counted = false;
                for (int j = 0; j < i; j++)
                    if (!pieces[j].IsEmpty && !pieces[j].IsBroken && pieces[j].Data.Set == set) { counted = true; break; }
                if (counted) continue;
                int count = 0;
                for (int j = i; j < pieces.Length; j++) if (!pieces[j].IsEmpty && !pieces[j].IsBroken && pieces[j].Data.Set == set) count++;
                result.ApplySet(set, count);
            }
            Stats = result;
            modifiers.SetEquipment(new PlayerStatsModifier.Contribution
            {
                crystalGearReduction = result.CrystalWearReduction, sandProtection = result.SandProtection, warmth = result.Warmth, heatResist = result.HeatResist, defense = result.Defense,
                bleedResist = result.BleedResist, grip = result.Grip, carryBonus = result.CarryBonus, vibrationReduction = result.VibrationDampening
            }, result.Weight);
            bootstrap?.Events.RaiseEquipmentChanged();
        }
    }
}


