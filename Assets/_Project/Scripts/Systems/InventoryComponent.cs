using System;
using Abyss.Core;
using Abyss.Player;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Fixed-slot backpack with preallocated atomic transaction scratch space.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-40)]
    public sealed partial class InventoryComponent : MonoBehaviour, IItemGiver, IPitonStock
    {
        /// <summary>Generated initial inventory entry.</summary>
        [Serializable]
        public struct StarterStack
        {
            /// <summary>Starting catalog item.</summary>
            public ItemDataSO item;
            /// <summary>Starting quantity.</summary>
            [Min(1)] public int amount;
        }
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Inventory and burden tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Player burden modifiers.")] private PlayerStatsModifier modifiers;
        [SerializeField, Tooltip("Available item definitions.")] private ItemDataSO[] catalog = Array.Empty<ItemDataSO>();
        [SerializeField, Tooltip("Starting backpack contents.")] private StarterStack[] starterItems = Array.Empty<StarterStack>();
        [SerializeField, Tooltip("Consumable piton definition.")] private ItemDataSO pitonItem;
        private ItemInstance[] slots, scratch;
        private ItemInstance selectedTool;
        private EquipmentComponent preparedArmor;
        private EquipmentSlot preparedSlot;
        private float preparedRepair;
        private GameBootstrap bootstrap;
        /// <summary>Fixed inventory capacity.</summary>
        public int SlotCount => slots == null ? 0 : slots.Length;
        /// <summary>Current backpack weight.</summary>
        public float Weight { get; private set; }
        /// <summary>Weight before penalties, including equipment bonuses.</summary>
        public float Capacity => balance.CarryCapacity + modifiers.CarryBonus;
        /// <summary>Currently selected tool, including a broken tool.</summary>
        public ItemInstance SelectedTool => selectedTool != null && !selectedTool.IsEmpty && selectedTool.Data is ToolItemSO ? selectedTool : null;
        /// <summary>Remaining consumable pitons.</summary>
        public int PitonCount => Count(pitonItem);
        /// <summary>Wires catalog, starter inventory and burden dependencies.</summary>
        public void Configure(GameBalanceSO tuning, PlayerStatsModifier stats, ItemDataSO[] definitions, StarterStack[] initial, ItemDataSO pitons)
        { balance = tuning; modifiers = stats; catalog = definitions; starterItems = initial; pitonItem = pitons; }
        private void Awake()
        {
            if (balance == null || modifiers == null || pitonItem == null) { enabled = false; return; }
            bootstrap = GameBootstrap.Instance;
            slots = new ItemInstance[balance.InventorySlots]; scratch = new ItemInstance[slots.Length];
            for (int i = 0; i < slots.Length; i++) { slots[i] = new ItemInstance(); scratch[i] = new ItemInstance(); }
            for (int i = 0; i < starterItems.Length; i++)
                if (!AddTo(slots, starterItems[i].item, starterItems[i].amount, 0f)) Debug.LogError("Starter inventory exceeds available slots.", this);
            for (int i = 0; i < slots.Length; i++) if (slots[i].Data is ToolItemSO) { selectedTool = slots[i]; break; }
        }
        private void OnEnable()
        {
            if (bootstrap == null) return;
            bootstrap.Services.Register(this); bootstrap.Services.Register<IItemGiver>(this); bootstrap.Services.Register<IPitonStock>(this);
            bootstrap.Events.StatsChanged += RefreshLoad;
        }
        private void OnDisable()
        {
            if (bootstrap != null)
            {
                bootstrap.Services.Unregister(this); bootstrap.Services.Unregister<IItemGiver>(this); bootstrap.Services.Unregister<IPitonStock>(this);
                bootstrap.Events.StatsChanged -= RefreshLoad;
            }
            modifiers?.SetLoad(1f, 1f);
        }
        private void Start() => Publish();
        /// <summary>Returns the item at a validated slot, or null outside the backpack.</summary>
        public ItemInstance GetSlot(int index) => slots != null && (uint)index < slots.Length ? slots[index] : null;
        /// <summary>Returns total units of a catalog definition.</summary>
        public int Count(ItemDataSO definition)
        {
            int total = 0; if (definition == null || slots == null) return total;
            for (int i = 0; i < slots.Length; i++) if (slots[i].Data == definition) total += slots[i].Amount;
            return total;
        }
        /// <summary>Returns the first occupied matching slot.</summary>
        public int Find(ItemDataSO definition)
        {
            if (definition == null || slots == null) return -1;
            for (int i = 0; i < slots.Length; i++) if (slots[i].Data == definition && !slots[i].IsEmpty) return i;
            return -1;
        }
        /// <summary>Tests whether the complete grant fits without changing inventory.</summary>
        public bool CanAdd(ItemDataSO definition, int amount, float depth = 0f)
        { if (slots == null) return false; CopyToScratch(); return AddTo(scratch, definition, amount, depth); }
        /// <summary>Adds a complete stack or makes no changes.</summary>
        public bool TryAdd(ItemDataSO definition, int amount, float depth = 0f)
        {
            if (!CanAdd(definition, amount, depth)) return false;
            Commit(); bootstrap?.Events.RaiseItemPickedUp(new ItemPickup(definition.NameKey, definition.Icon, amount)); return true;
        }
        /// <summary>Grants all chest entries atomically or leaves the entire backpack unchanged.</summary>
        public bool TryAddBundle(StarterStack[] bundle)
        {
            if (slots == null || bundle == null || bundle.Length == 0) return false;
            CopyToScratch();
            for (int i = 0; i < bundle.Length; i++) if (!AddTo(scratch, bundle[i].item, bundle[i].amount, 0f)) return false;
            Commit();
            for (int i = 0; i < bundle.Length; i++) bootstrap?.Events.RaiseItemPickedUp(new ItemPickup(bundle[i].item.NameKey, bundle[i].item.Icon, bundle[i].amount));
            return true;
        }
        /// <summary>Consumes a complete item requirement or makes no changes.</summary>
        public bool TryRemove(ItemDataSO definition, int amount)
        {
            if (definition == null || amount <= 0 || Count(definition) < amount) return false;
            RemoveFrom(slots, definition, amount); Publish(); return true;
        }
        /// <summary>Consumes a single stack unit after successful gameplay use.</summary>
        public bool ConsumeSlot(int index)
        {
            ItemInstance item = GetSlot(index); if (item == null || item.IsEmpty) return false;
            item.SetAmount(item.Amount - 1); Publish(); return true;
        }
        /// <summary>Consumes one piton, preserving inventory stock as the source of truth.</summary>
        public bool ConsumePiton() => TryRemove(pitonItem, 1);
        /// <summary>Finds a catalog item by stable identifier and grants it atomically.</summary>
        public bool GiveItem(string itemId, int amount)
        {
            for (int i = 0; i < catalog.Length; i++) if (catalog[i] != null && catalog[i].ItemId == itemId) return TryAdd(catalog[i], amount);
            return false;
        }
        /// <summary>Selects a tool slot, including broken tools for repair.</summary>
        public bool SelectTool(int index)
        {
            ItemInstance item = GetSlot(index); if (item == null || item.IsEmpty || !(item.Data is ToolItemSO)) return false;
            selectedTool = item; bootstrap?.Events.RaiseToolChanged(); return true;
        }
        /// <summary>Reports whether the slot contains the selected tool instance.</summary>
        public bool IsToolSelected(int index) => SelectedTool != null && GetSlot(index) == selectedTool;
        /// <summary>Cycles tools in backpack order, wrapping once and preserving broken tools for repair.</summary>
        public bool CycleTool(int direction)
        {
            if (direction == 0 || slots == null) return false;
            int step = direction > 0 ? 1 : -1;
            int origin = step > 0 ? -1 : 0;
            for (int i = 0; i < slots.Length; i++) if (slots[i] == SelectedTool) { origin = i; break; }
            for (int offset = 1; offset <= slots.Length; offset++)
            {
                int candidate = (origin + offset * step + slots.Length) % slots.Length;
                if (slots[candidate].Data is ToolItemSO && !slots[candidate].IsEmpty) return SelectTool(candidate);
            }
            return false;
        }
        /// <summary>Moves, merges or swaps slots without losing depth or durability.</summary>
        public bool Move(int from, int to)
        {
            ItemInstance source = GetSlot(from), target = GetSlot(to);
            if (source == null || target == null || source.IsEmpty || from == to) return false;
            if (!target.IsEmpty && StackMatches(target, source.Data, source.ExtractionDepth))
            {
                int moved = Mathf.Min(source.Amount, target.Data.MaxStack - target.Amount); if (moved <= 0) return false;
                target.SetAmount(target.Amount + moved); source.SetAmount(source.Amount - moved);
            }
            else { slots[from] = target; slots[to] = source; }
            Publish(); return true;
        }
        /// <summary>Splits a stack into an empty target slot.</summary>
        public bool Split(int from, int to, int amount)
        {
            ItemInstance source = GetSlot(from), target = GetSlot(to);
            if (source == null || target == null || !target.IsEmpty || source.IsEmpty || amount <= 0 || amount >= source.Amount) return false;
            target.CopyFrom(source); target.SetAmount(amount); source.SetAmount(source.Amount - amount); Publish(); return true;
        }
        /// <summary>Sorts occupied slots by stable item ID without allocating.</summary>
        public void Sort()
        {
            for (int i = 1; i < slots.Length; i++)
            {
                ItemInstance value = slots[i]; int j = i - 1;
                while (j >= 0 && Compare(slots[j], value) > 0) { slots[j + 1] = slots[j]; j--; }
                slots[j + 1] = value;
            }
            Publish();
        }
        private static int Compare(ItemInstance a, ItemInstance b)
            => a.IsEmpty ? (b.IsEmpty ? 0 : 1) : b.IsEmpty ? -1 : string.CompareOrdinal(a.Data.ItemId, b.Data.ItemId);
        /// <summary>Tests all recipe ingredients, output room and repair eligibility together.</summary>
        public bool CanCraft(CraftingRecipeSO recipe) => PrepareRecipe(recipe);
        /// <summary>Commits an entire recipe atomically at completion time.</summary>
        public bool TryCraft(CraftingRecipeSO recipe)
        {
            if (!PrepareRecipe(recipe)) return false;
            if (preparedArmor != null)
            {
                Commit(false);
                preparedArmor.Repair(preparedSlot, preparedRepair);
                Publish();
            }
            else Commit();
            if (!recipe.IsRepair) { bootstrap?.Events.RaiseItemPickedUp(new ItemPickup(recipe.Result.NameKey, recipe.Result.Icon, recipe.ResultAmount)); bootstrap?.Events.RaiseItemCrafted(recipe.Result.ItemId); }
            return true;
        }
        private bool PrepareRecipe(CraftingRecipeSO recipe)
        {
            preparedArmor = null; preparedRepair = 0f;
            if (recipe == null || slots == null) return false;
            int repairIndex = -1;
            if (recipe.IsRepair && recipe.ArmorRepairTarget != null)
            {
                ArmorItemSO target = recipe.ArmorRepairTarget;
                if (recipe.ArmorRepairFraction <= 0f) return false;
                if (bootstrap != null && bootstrap.Services.TryGet(out EquipmentComponent armor) && armor.isActiveAndEnabled)
                {
                    ArmorInstance piece = armor.GetPiece(target.Slot);
                    if (piece != null && piece.Data == target && piece.CurrentDurability < piece.MaximumDurability)
                    { preparedArmor = armor; preparedSlot = target.Slot; preparedRepair = piece.MaximumDurability * recipe.ArmorRepairFraction; }
                }
                if (preparedArmor == null)
                {
                    for (int i = 0; i < slots.Length; i++)
                        if (slots[i].Data == target && !slots[i].IsEmpty && slots[i].CurrentDurability < slots[i].MaximumDurability) { repairIndex = i; break; }
                    if (repairIndex < 0) return false;
                }
            }
            else if (recipe.IsRepair)
            {
                if (SelectedTool == null || selectedTool.MaximumDurability <= 0f || selectedTool.CurrentDurability >= selectedTool.MaximumDurability) return false;
                for (int i = 0; i < slots.Length; i++) if (slots[i] == selectedTool) { repairIndex = i; break; }
            }
            CopyToScratch();
            for (int i = 0; i < recipe.IngredientCount; i++)
            {
                Ingredient ingredient = recipe.GetIngredient(i);
                if (ingredient.item == null || ingredient.amount <= 0 || !RemoveFrom(scratch, ingredient.item, ingredient.amount)) return false;
            }
            if (recipe.IsRepair)
            {
                if (preparedArmor != null) return true;
                ItemDataSO target = recipe.ArmorRepairTarget != null ? recipe.ArmorRepairTarget : selectedTool.Data;
                if (repairIndex < 0 || scratch[repairIndex].Data != target || scratch[repairIndex].IsEmpty) return false;
                float restored = recipe.ArmorRepairTarget != null ? scratch[repairIndex].MaximumDurability * recipe.ArmorRepairFraction : recipe.RepairAmount;
                scratch[repairIndex].SetDurability(scratch[repairIndex].CurrentDurability + restored); return true;
            }
            return AddTo(scratch, recipe.Result, recipe.ResultAmount, 0f, modifiers.CraftedDurabilityMultiplier);
        }
        /// <summary>Spends modified durability, broadcasting state only when the item changes.</summary>
        public bool WearSelectedTool(float amount)
        {
            ItemInstance item = SelectedTool;
            if (item == null || item.IsBroken || !float.IsFinite(amount) || amount < 0f) return false;
            float previous = item.Condition; item.SetDurability(item.CurrentDurability - amount * modifiers.DurabilityMultiplier);
            if (item.IsBroken) { bootstrap?.Events.RaiseNotification("inventory.broken"); bootstrap?.Events.RaiseItemBroken(item.Data.ItemId); }
            else if (previous >= balance.WornThreshold && item.Condition < balance.WornThreshold) bootstrap?.Events.RaiseNotification("inventory.worn");
            Publish(); return true;
        }
        private void CopyToScratch() { for (int i = 0; i < slots.Length; i++) scratch[i].CopyFrom(slots[i]); }
        internal bool ExchangeArmor(int index, ArmorInstance outgoing, ArmorInstance incoming)
        {
            if (!isActiveAndEnabled || slots == null) return false;
            if (index < 0)
            {
                if (outgoing.IsEmpty) return false;
                for (int i = 0; i < slots.Length; i++) if (slots[i].IsEmpty) { index = i; break; }
                if (index < 0) return false;
                incoming.Clear();
            }
            else
            {
                ItemInstance source = GetSlot(index);
                if (source == null || source.IsEmpty || !(source.Data is ArmorItemSO) || source.MaximumDurability <= 0f) return false;
                incoming.CopyFrom(source);
            }
            outgoing.WriteTo(slots[index]);
            return true;
        }
        internal void PublishEquipmentExchange() => Publish();
        private void Commit(bool publish = true) { for (int i = 0; i < slots.Length; i++) slots[i].CopyFrom(scratch[i]); if (publish) Publish(); }
        private static bool StackMatches(ItemInstance slot, ItemDataSO definition, float depth)
            => slot.Data == definition && definition.MaxDurability <= 0f && (!(definition is RelicItemSO) || slot.ExtractionDepth == depth);
        private static bool AddTo(ItemInstance[] target, ItemDataSO definition, int amount, float depth, float durabilityMultiplier = 1f)
        {
            if (definition == null || amount <= 0 || !float.IsFinite(depth)) return false;
            for (int i = 0; i < target.Length && amount > 0; i++)
            {
                if (target[i].IsEmpty || !StackMatches(target[i], definition, depth)) continue;
                int added = Mathf.Min(amount, definition.MaxStack - target[i].Amount);
                target[i].SetAmount(target[i].Amount + added); amount -= added;
            }
            for (int i = 0; i < target.Length && amount > 0; i++)
            {
                if (!target[i].IsEmpty) continue;
                int added = Mathf.Min(amount, definition.MaxStack); target[i].Initialize(definition, added, depth, durabilityMultiplier); amount -= added;
            }
            return amount == 0;
        }
        private static bool RemoveFrom(ItemInstance[] target, ItemDataSO definition, int amount)
        {
            for (int i = 0; i < target.Length && amount > 0; i++)
            {
                if (target[i].Data != definition) continue;
                int removed = Mathf.Min(amount, target[i].Amount); target[i].SetAmount(target[i].Amount - removed); amount -= removed;
            }
            return amount == 0;
        }
        private void RefreshLoad()
        {
            if (slots == null) return;
            Weight = modifiers.EquipmentWeight;
            for (int i = 0; i < slots.Length; i++) if (!slots[i].IsEmpty) Weight += slots[i].Data.Weight * slots[i].Amount;
            float load = Mathf.Clamp01(Weight / Mathf.Max(1f, Capacity) - 1f);
            modifiers.SetLoad(Mathf.Lerp(1f, balance.LoadedSpeed, load), 1f + balance.LoadedDrain * load);
        }
        private void Publish()
        {
            if (selectedTool != null && (selectedTool.IsEmpty || !(selectedTool.Data is ToolItemSO))) selectedTool = null;
            RefreshWeapon(); RefreshLoad(); bootstrap?.Events.RaiseInventoryChanged(); bootstrap?.Events.RaiseToolChanged();
            bootstrap?.Events.RaisePitonCountChanged(PitonCount);
        }
    }
}


