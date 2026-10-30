namespace Abyss.Systems
{
    public sealed partial class EquipmentComponent
    {
        /// <summary>Captures worn armor without Unity object references.</summary>
        public ItemRecord[] CaptureState()
        { ItemRecord[] result = new ItemRecord[SlotCount]; for (int i = 0; i < SlotCount; i++) result[i] = ItemRecord.Capture(pieces[i]); return result; }
        /// <summary>Validates matching slots and exact saved instance condition without changing armor.</summary>
        public bool CanRestoreState(ItemRecord[] records)
        {
            if (records == null || records.Length != SlotCount) return false;
            ItemInstance candidate = new ItemInstance();
            for (int i = 0; i < SlotCount; i++)
            {
                if (!records[i].Decode(inventory, candidate)) return false;
                if (!candidate.IsEmpty && (!(candidate.Data is ArmorItemSO armor) || (int)armor.Slot != i)) return false;
            }
            return true;
        }
        /// <summary>Restores exact worn state after complete validation, optionally deferring aggregate events.</summary>
        public bool TryRestoreState(ItemRecord[] records, bool publish = true)
        {
            if (!CanRestoreState(records)) return false;
            ItemInstance candidate = new ItemInstance();
            for (int i = 0; i < SlotCount; i++) { records[i].Decode(inventory, candidate); if (candidate.IsEmpty) pieces[i].Clear(); else pieces[i].CopyFrom(candidate); }
            if (publish) Recalculate(); return true;
        }
        /// <summary>Rebuilds cached armor statistics after an atomic combined restore.</summary>
        public void PublishRestoredState() => Recalculate();
        /// <summary>Applies the configured death penalty while preserving equipped item identity and caps.</summary>
        public void ApplyDeathWear()
        { for (int i = 0; i < SlotCount; i++) if (!pieces[i].IsEmpty) Wear((EquipmentSlot)i, pieces[i].MaximumDurability * balance.DeathArmorWear); }
    }
}
