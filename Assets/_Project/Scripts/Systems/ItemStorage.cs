using System;
namespace Abyss.Systems
{
    /// <summary>Fixed-capacity instance storage shared by camp stashes and recoverable backpacks.</summary>
    public sealed class ItemStorage
    {
        private readonly ItemInstance[] slots, scratch;
        /// <summary>Number of fixed slots.</summary>
        public int SlotCount => slots.Length;
        /// <summary>Whether this storage contains no items.</summary>
        public bool IsEmpty { get { for (int i = 0; i < slots.Length; i++) if (!slots[i].IsEmpty) return false; return true; } }
        /// <summary>Allocates transaction scratch once, outside gameplay updates.</summary>
        public ItemStorage(int capacity)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            slots = new ItemInstance[capacity]; scratch = new ItemInstance[capacity];
            for (int i = 0; i < capacity; i++) { slots[i] = new ItemInstance(); scratch[i] = new ItemInstance(); }
        }
        /// <summary>Reads a slot without permitting external mutation.</summary>
        public ItemInstance GetSlot(int index) => (uint)index < slots.Length ? slots[index] : null;
        /// <summary>Captures stable catalog IDs and exact condition for JSON.</summary>
        public ItemRecord[] Capture()
        { ItemRecord[] result = new ItemRecord[slots.Length]; for (int i = 0; i < result.Length; i++) result[i] = ItemRecord.Capture(slots[i]); return result; }
        /// <summary>Validates every record before changing any slot.</summary>
        public bool TryRestore(ItemRecord[] records, InventoryComponent catalog)
        {
            if (records == null || records.Length != slots.Length) return false;
            for (int i = 0; i < records.Length; i++) if (!records[i].Decode(catalog, scratch[i])) return false;
            Commit(); return true;
        }
        internal void Prepare() { for (int i = 0; i < slots.Length; i++) scratch[i].CopyFrom(slots[i]); }
        internal bool AddPrepared(ItemInstance item, int amount) => InventoryComponent.AddInstanceTo(scratch, item, amount);
        internal void Commit() { for (int i = 0; i < slots.Length; i++) slots[i].CopyFrom(scratch[i]); }
        internal void Remove(int index, int amount) => slots[index].SetAmount(slots[index].Amount - amount);
        internal void Clear() { for (int i = 0; i < slots.Length; i++) slots[i].Clear(); }
    }
}
