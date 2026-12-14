using System;
using UnityEngine;
namespace Abyss.Systems
{
    public sealed partial class InventoryComponent
    {
        /// <summary>Configured upper bound for saved crafted durability caps.</summary>
        public float MaximumSavedDurabilityMultiplier => balance.MaximumSavedDurabilityMultiplier;
        /// <summary>Resolves a stable catalog ID without depending on Unity instance identifiers.</summary>
        public ItemDataSO ResolveItem(string id)
        { for (int i = 0; i < catalog.Length; i++) if (catalog[i] != null && catalog[i].ItemId == id) return catalog[i]; return null; }
        /// <summary>Captures all backpack slots for persistence.</summary>
        public ItemRecord[] CaptureState()
        { ItemRecord[] result = new ItemRecord[SlotCount]; for (int i = 0; i < result.Length; i++) result[i] = ItemRecord.Capture(slots[i]); return result; }
        /// <summary>Index of the selected tool in the current slot order.</summary>
        public int SelectedToolIndex { get { for (int i = 0; i < SlotCount; i++) if (IsToolSelected(i)) return i; return -1; } }
        /// <summary>Validates an entire saved backpack without mutating live state.</summary>
        public bool CanRestoreState(ItemRecord[] records, int selectedIndex)
        {
            if (records == null || records.Length != SlotCount || selectedIndex < -1 || selectedIndex >= SlotCount) return false;
            for (int i = 0; i < records.Length; i++) if (!records[i].Decode(this, scratch[i])) return false;
            return selectedIndex < 0 || (!scratch[selectedIndex].IsEmpty && scratch[selectedIndex].Data is ToolItemSO);
        }
        /// <summary>Describes the first saved backpack slot that fails validation (diagnostics only).</summary>
        public string DescribeInvalid(ItemRecord[] records, int selectedIndex)
        {
            if (records == null || records.Length != SlotCount) return "slot count";
            for (int i = 0; i < records.Length; i++)
            {
                if (records[i].Decode(this, scratch[i])) continue;
                ItemDataSO data = ResolveItem(records[i].itemId);
                return "slot " + i + " '" + records[i].itemId + "' x" + records[i].amount + (data == null ? " not in the catalog" : " (stack " + data.MaxStack + ", durability " + records[i].currentDurability + "/" + records[i].maximumDurability + " of " + data.MaxDurability + ")");
            }
            return "selected tool " + selectedIndex;
        }
        /// <summary>Restores a fully validated backpack; combined player restoration may defer publication.</summary>
        public bool TryRestoreState(ItemRecord[] records, int selectedIndex, bool publish = true)
        {
            if (!CanRestoreState(records, selectedIndex)) return false;
            Commit(false); selectedTool = selectedIndex >= 0 ? slots[selectedIndex] : null;
            if (publish) Publish(); return true;
        }
        /// <summary>Publishes the already committed player inventory after a combined restore.</summary>
        public void PublishRestoredState() => Publish();
        /// <summary>Deposits exact instance units, committing both sides before inventory events.</summary>
        public bool TryDeposit(ItemStorage destination, int index, int amount)
        {
            ItemInstance source = GetSlot(index);
            if (destination == null || source == null || source.IsEmpty || amount <= 0 || amount > source.Amount) return false;
            destination.Prepare(); if (!destination.AddPrepared(source, amount)) return false;
            source.SetAmount(source.Amount - amount); if (source == selectedTool && source.IsEmpty) selectedTool = null; destination.Commit(); Publish(); return true;
        }
        /// <summary>Discards one unit of a stack (never the whole pile at once) into a one-slot bin that can be taken back while
        /// the backpack stays open. Units of the same item pile up in the bin; a different item replaces it for good.</summary>
        public bool TryDiscard(int index, ItemStorage bin)
        {
            ItemInstance item = GetSlot(index);
            if (bin == null || item == null || item.IsEmpty) return false;
            if (TryDeposit(bin, index, 1)) return true;
            bin.Clear(); return TryDeposit(bin, index, 1);
        }
        /// <summary>Destroys what the discard bin still holds (the backpack closed).</summary>
        public void ForgetDiscarded(ItemStorage bin) => bin?.Clear();
        /// <summary>Withdraws exact instance units without partial transfer on a full backpack.</summary>
        public bool TryWithdraw(ItemStorage source, int index, int amount)
        {
            ItemInstance item = source?.GetSlot(index);
            if (item == null || item.IsEmpty || amount <= 0 || amount > item.Amount) return false;
            CopyToScratch(); if (!AddInstanceTo(scratch, item, amount)) return false;
            source.Remove(index, amount); Commit(false); SelectFirstIfEmpty(); Publish(); return true;
        }
        /// <summary>Moves the full backpack into a storage transaction or leaves it unchanged.</summary>
        public bool TryDropAll(ItemStorage destination)
        {
            if (destination == null) return false;
            destination.Prepare();
            for (int i = 0; i < SlotCount; i++) if (!slots[i].IsEmpty && !destination.AddPrepared(slots[i], slots[i].Amount)) return false;
            for (int i = 0; i < SlotCount; i++) slots[i].Clear();
            selectedTool = null; destination.Commit(); Publish(); return true;
        }
        /// <summary>Recovers a complete death bag atomically, preserving every instance cap and origin.</summary>
        public bool TryRecoverAll(ItemStorage source)
        {
            if (source == null || source.IsEmpty) return false;
            CopyToScratch();
            for (int i = 0; i < source.SlotCount; i++)
            { ItemInstance item = source.GetSlot(i); if (!item.IsEmpty && !AddInstanceTo(scratch, item, item.Amount)) return false; }
            source.Clear(); Commit(false); SelectFirstIfEmpty(); Publish(); return true;
        }
        private void SelectFirstIfEmpty()
        { if (SelectedTool != null) return; for (int i = 0; i < SlotCount; i++) if (slots[i].Data is ToolItemSO && !slots[i].IsEmpty) { selectedTool = slots[i]; return; } }
        internal static bool AddInstanceTo(ItemInstance[] target, ItemInstance source, int amount)
        {
            if (source == null || source.IsEmpty || amount <= 0 || amount > source.Amount) return false;
            for (int i = 0; i < target.Length && amount > 0; i++)
            {
                if (target[i].IsEmpty || !StackMatches(target[i], source.Data, source.ExtractionDepth)) continue;
                int added = Mathf.Min(amount, source.Data.MaxStack - target[i].Amount);
                target[i].SetAmount(target[i].Amount + added); amount -= added;
            }
            for (int i = 0; i < target.Length && amount > 0; i++)
            {
                if (!target[i].IsEmpty) continue;
                int added = Mathf.Min(amount, source.Data.MaxStack); target[i].CopyFrom(source); target[i].SetAmount(added); amount -= added;
            }
            return amount == 0;
        }
    }
}

