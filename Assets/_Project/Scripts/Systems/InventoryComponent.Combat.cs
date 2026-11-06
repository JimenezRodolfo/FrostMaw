using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    public sealed partial class InventoryComponent : ICombatLoadout
    {
        private ItemInstance selectedWeapon;
        /// <summary>Selected weapon index for lossless save restoration.</summary>
        public int SelectedWeaponIndex { get { for (int i = 0; i < SlotCount; i++) if (slots[i] == selectedWeapon && slots[i].Data is WeaponItemSO) return i; return -1; } }
        /// <summary>Current weapon value snapshot.</summary>
        public CombatWeapon Weapon => selectedWeapon != null && !selectedWeapon.IsEmpty && selectedWeapon.Data is WeaponItemSO data
            ? new CombatWeapon(data.ItemId, selectedWeapon, data.Damage, data.IsRanged, !selectedWeapon.IsBroken, selectedWeapon.Condition, data.Stance) : default;
        /// <summary>Selects a real weapon without changing the mining tool.</summary>
        public bool SelectWeapon(int index)
        { ItemInstance item = GetSlot(index); if (item == null || item.IsEmpty || !(item.Data is WeaponItemSO)) return false; selectedWeapon = item; bootstrap?.Events.RaiseWeaponChanged(); return true; }
        /// <summary>Cycles available and broken weapons for use or repair.</summary>
        public bool CycleWeapon()
        {
            int origin = SelectedWeaponIndex;
            for (int i = 1; i <= SlotCount; i++) { int index = (origin + i) % SlotCount; if (slots[index].Data is WeaponItemSO && SelectWeapon(index)) return true; }
            return false;
        }
        /// <summary>Spends condition only on the exact captured instance still owned by this backpack.</summary>
        public bool WearWeapon(CombatWeapon weapon, float amount)
        {
            if (!float.IsFinite(amount) || amount < 0f) return false;
            for (int i = 0; i < SlotCount; i++)
            {
                ItemInstance item = slots[i];
                if (!ReferenceEquals(item, weapon.Token) || item.IsEmpty || item.IsBroken || item.Data.ItemId != weapon.Id) continue;
                float previous = item.Condition; item.SetDurability(item.CurrentDurability - amount * modifiers.DurabilityMultiplier);
                if (item.IsBroken) { bootstrap?.Events.RaiseNotification("inventory.broken"); bootstrap?.Events.RaiseItemBroken(item.Data.ItemId); }
                else if (previous >= balance.WornThreshold && item.Condition < balance.WornThreshold) bootstrap?.Events.RaiseNotification("inventory.worn");
                Publish(); return true;
            }
            return false;
        }
        private void RefreshWeapon()
        {
            if (selectedWeapon != null && (selectedWeapon.IsEmpty || !(selectedWeapon.Data is WeaponItemSO))) selectedWeapon = null;
            if (selectedWeapon == null) for (int i = 0; i < SlotCount; i++) if (!slots[i].IsEmpty && slots[i].Data is WeaponItemSO) { selectedWeapon = slots[i]; break; }
            bootstrap?.Events.RaiseWeaponChanged();
        }
        /// <summary>Stages an already validated weapon index before combined restoration publication.</summary>
        public void RestoreWeaponSelection(int index) => selectedWeapon = index >= 0 ? GetSlot(index) : null;
        /// <summary>Validates optional weapon selection in compatible version-one saves.</summary>
        public bool CanRestoreWeapon(ItemRecord[] records, int index) => index == -1 || ((uint)index < records.Length && records[index].amount == 1 && ResolveItem(records[index].itemId) is WeaponItemSO);
    }
}
