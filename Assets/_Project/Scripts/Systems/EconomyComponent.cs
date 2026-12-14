using System;
using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Owns city currency and persistent first-extraction and sold-relic ledgers.</summary>
    [DefaultExecutionOrder(-15)]
    public sealed class EconomyComponent : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Currency and reward tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Stable item catalog and transactional backpack.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Batch 5 review points; applied once to fresh expeditions only."), Min(0)] private int startingResonance;
        /// <summary>Sets the generated review allocation before Awake.</summary>
        public void ConfigureStartingResonance(int points) => startingResonance = Math.Max(0, points);
        internal bool TopUpResonance(int target) { if (target < 0) return false; ResonancePoints = Math.Max(ResonancePoints, target); Publish(); return true; }
        private readonly HashSet<string> extracted = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> sold = new HashSet<string>(StringComparer.Ordinal);
        private GameEvents events;
        /// <summary>Spendable city currency.</summary>
        public int Coins { get; private set; }
        /// <summary>Unspent progression points.</summary>
        public int ResonancePoints { get; private set; }
        /// <summary>Wires tuning and stable item catalog before Awake.</summary>
        public void Configure(GameBalanceSO tuning, InventoryComponent backpack) { balance = tuning; inventory = backpack; }
        private void Awake()
        { if (balance == null || inventory == null) { enabled = false; return; } Coins = balance.StartingCoins; ResonancePoints = startingResonance; events = GameBootstrap.Instance.Events; }
        private void OnEnable()
        { if (events == null) return; GameBootstrap.Instance.Services.Register(this); events.RelicExtracted += OnExtracted; }
        private void OnDisable()
        { if (events == null) return; GameBootstrap.Instance.Services.Unregister(this); events.RelicExtracted -= OnExtracted; }
        private void OnExtracted(string id)
        {
            if (!(inventory.ResolveItem(id) is RelicItemSO) || !extracted.Add(id)) return;
            Publish(); // Batch 9: relics grant experience (CampaignController); Resonance comes from levels
        }
        /// <summary>Reports whether the first-extraction reward was already earned.</summary>
        public bool HasExtracted(string id) => extracted.Contains(id);
        /// <summary>Reports whether a relic definition has been sold.</summary>
        public bool HasSold(string id) => sold.Contains(id);
        /// <summary>Returns the rounded full-stack value at its original extraction depth, or zero when invalid.</summary>
        public int QuoteSale(int index) { ItemInstance item = inventory.GetSlot(index); return item == null || item.IsEmpty ? 0 : QuoteSale(index, item.Amount); }
        /// <summary>Quotes <paramref name="units"/> relics of one stack at their original extraction depth.</summary>
        public int QuoteSale(int index, int units)
        {
            ItemInstance item = inventory.GetSlot(index);
            if (item == null || item.IsEmpty || units <= 0 || units > item.Amount || !(item.Data is RelicItemSO relic) || !float.IsFinite(item.ExtractionDepth)) return 0;
            double value = Math.Floor((double)relic.GetValue(item.ExtractionDepth) * units);
            return double.IsFinite(value) && value >= 1d && value <= int.MaxValue ? (int)value : 0;
        }
        internal bool Buy(TraderOffer offer)
        {
            if (offer.item == null || offer.price <= 0 || offer.amount <= 0 || Coins < offer.price || !inventory.CanAdd(offer.item, offer.amount)) return false;
            Coins -= offer.price;
            if (!inventory.TryAdd(offer.item, offer.amount)) { Coins += offer.price; return false; }
            Publish(); return true;
        }
        internal bool Sell(int index) { ItemInstance item = inventory.GetSlot(index); return item != null && !item.IsEmpty && Sell(index, item.Amount); }
        internal bool Sell(int index, int units)
        {
            ItemInstance item = inventory.GetSlot(index); int value = QuoteSale(index, units);
            if (value <= 0 || (long)Coins + value > int.MaxValue) return false;
            string id = item.Data.ItemId; int amount = units;
            Coins += value; sold.Add(id);
            inventory.RemoveTradeStack(index, amount); Publish(); events?.RaiseRelicSold(id, amount, value); return true;
        }
        /// <summary>Quotes a whole non-relic resource stack at <paramref name="unitPrice"/> coins per unit; tools, weapons and armor are not bought.</summary>
        public int QuoteResourceSale(int index, int unitPrice) { ItemInstance item = inventory.GetSlot(index); return item == null || item.IsEmpty ? 0 : QuoteResourceSale(index, unitPrice, item.Amount); }
        /// <summary>Quotes <paramref name="units"/> of a non-relic resource stack at <paramref name="unitPrice"/> coins each.</summary>
        public int QuoteResourceSale(int index, int unitPrice, int units)
        {
            ItemInstance item = inventory.GetSlot(index);
            if (item == null || item.IsEmpty || units <= 0 || units > item.Amount || item.Data is RelicItemSO || item.Data.MaxDurability > 0f || unitPrice <= 0) return 0;
            long value = (long)unitPrice * units; return value <= int.MaxValue ? (int)value : 0;
        }
        internal bool SellResource(int index, int unitPrice) { ItemInstance item = inventory.GetSlot(index); return item != null && !item.IsEmpty && SellResource(index, unitPrice, item.Amount); }
        internal bool SellResource(int index, int unitPrice, int units)
        {
            ItemInstance item = inventory.GetSlot(index); int value = QuoteResourceSale(index, unitPrice, units);
            if (value <= 0 || (long)Coins + value > int.MaxValue) return false;
            string id = item.Data.ItemId; int amount = units;
            Coins += value; inventory.RemoveTradeStack(index, amount); Publish(); events?.RaiseResourceSold(id, amount, value); return true;
        }
        /// <summary>Adds level-up or quest Resonance points.</summary>
        public void GrantResonance(int points) { if (points <= 0) return; ResonancePoints = (int)Math.Min(int.MaxValue, (long)ResonancePoints + points); Publish(); }
        /// <summary>Adds quest reward coins.</summary>
        public void GrantCoins(int coins) { if (coins <= 0) return; Coins = (int)Math.Min(int.MaxValue, (long)Coins + coins); Publish(); }
        /// <summary>Removes coins for a quest delivery; false leaves the wallet unchanged.</summary>
        public bool TrySpendCoins(int coins) { if (coins <= 0 || Coins < coins) return false; Coins -= coins; Publish(); return true; }
        internal int QuoteRepair(float current, float maximum)
        {
            double price = Math.Ceiling((double)(maximum - current) * balance.RepairCoinPerPoint);
            return float.IsFinite(current) && float.IsFinite(maximum) && current >= 0f && maximum > current && price <= int.MaxValue ? Math.Max(1, (int)price) : 0;
        }
        internal bool RepairBackpack(int index)
        {
            ItemInstance item = inventory.GetSlot(index);
            int cost = item == null || item.IsEmpty ? 0 : QuoteRepair(item.CurrentDurability, item.MaximumDurability);
            if (cost <= 0 || Coins < cost) return false;
            Coins -= cost; inventory.RepairForService(index); Publish(); return true;
        }
        internal bool RepairWorn(EquipmentComponent equipment, EquipmentSlot slot)
        {
            ArmorInstance item = equipment.GetPiece(slot);
            int cost = item == null || item.IsEmpty ? 0 : QuoteRepair(item.CurrentDurability, item.MaximumDurability);
            if (cost <= 0 || Coins < cost) return false;
            Coins -= cost; equipment.Repair(slot, item.MaximumDurability); Publish(); return true;
        }
        /// <summary>Copies economy state to an ID-only save payload.</summary>
        public void Capture(ExpeditionSaveData data)
        {
            data.coins = Coins; data.resonancePoints = ResonancePoints;
            data.extractedRelicIds = new string[extracted.Count]; extracted.CopyTo(data.extractedRelicIds); Array.Sort(data.extractedRelicIds, StringComparer.Ordinal);
            data.soldRelicIds = new string[sold.Count]; sold.CopyTo(data.soldRelicIds); Array.Sort(data.soldRelicIds, StringComparer.Ordinal);
        }
        /// <summary>Rejects invalid currencies, unknown relic IDs and duplicate ledger entries before restoring.</summary>
        public bool CanRestore(ExpeditionSaveData data) => data != null && data.coins >= 0 && data.resonancePoints >= 0 && ValidLedger(data.extractedRelicIds) && ValidLedger(data.soldRelicIds);
        private bool ValidLedger(string[] ids)
        {
            if (ids == null) return false;
            for (int i = 0; i < ids.Length; i++)
            { if (!(inventory.ResolveItem(ids[i]) is RelicItemSO)) return false; for (int j = 0; j < i; j++) if (ids[j] == ids[i]) return false; }
            return true;
        }
        /// <summary>Commits validated ledger state before combined expedition publication.</summary>
        public bool TryRestore(ExpeditionSaveData data, bool publish = true)
        {
            if (!CanRestore(data)) return false;
            Coins = data.coins; ResonancePoints = data.resonancePoints; extracted.Clear(); sold.Clear();
            for (int i = 0; i < data.extractedRelicIds.Length; i++) extracted.Add(data.extractedRelicIds[i]);
            for (int i = 0; i < data.soldRelicIds.Length; i++) sold.Add(data.soldRelicIds[i]);
            if (publish) Publish(); return true;
        }
        internal bool SpendResonance(int cost)
        { if (cost <= 0 || ResonancePoints < cost) return false; ResonancePoints -= cost; return true; }
        internal void PublishResonanceSpend() => Publish();
        private void Publish() { events?.RaiseEconomyChanged(); events?.RaiseExpeditionChanged(); }
    }
}
