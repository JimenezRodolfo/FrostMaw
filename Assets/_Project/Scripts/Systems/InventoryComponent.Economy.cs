using UnityEngine;
namespace Abyss.Systems
{
    public sealed partial class InventoryComponent
    {
        internal bool RemoveTradeStack(int index, int amount)
        {
            ItemInstance item = GetSlot(index);
            if (item == null || item.IsEmpty || amount <= 0 || amount > item.Amount) return false;
            item.SetAmount(item.Amount - amount); Publish(); return true;
        }
        internal bool RepairForService(int index)
        {
            ItemInstance item = GetSlot(index);
            if (item == null || item.IsEmpty || item.MaximumDurability <= 0f || item.CurrentDurability >= item.MaximumDurability) return false;
            item.SetDurability(item.MaximumDurability); Publish(); return true;
        }
    }
}
