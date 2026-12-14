using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Inventory presentation with prebuilt drag feedback and gameplay commands.</summary>
    public sealed class InventoryUI : UIScreen
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Backpack state.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Consumable commands.")] private SurvivalInteractionController interactions;
        [SerializeField, Tooltip("Screen stack.")] private UIManager manager;
        [SerializeField, Tooltip("Generated input.")] private InputActionAsset actions;
        [SerializeField, Tooltip("Prebuilt grid.")] private InventorySlotView[] slots;
        [SerializeField, Tooltip("Weight readout.")] private TMP_Text weight;
        [SerializeField, Tooltip("Weight fill.")] private Image weightFill;
        [SerializeField, Tooltip("Shared tooltip.")] private TooltipUI tooltip;
        [SerializeField, Tooltip("Sort command.")] private Button sort;
        [Header("Drag feedback")]
        [SerializeField, Tooltip("Prebuilt dragged item.")] private IconSlot dragView;
        [SerializeField, Tooltip("Drag visibility; never blocks raycasts.")] private CanvasGroup dragGroup;
        [SerializeField, Tooltip("Dragged item name.")] private TMP_Text dragLabel;
        private RectTransform dragRect, dragContainer;
        private GameEvents events;
        private InputAction toggle;
        private int dragged = -1;
        private InventoryTabs tabs;
        private InventoryTrashView trash;
        private readonly ItemStorage discarded = new ItemStorage(1);
        /// <summary>Latest discarded stack, recoverable until the next discard or until the backpack closes.</summary>
        public ItemInstance LastDiscarded => discarded.GetSlot(0);
        /// <summary>Shared item tooltip.</summary>
        public TooltipUI Tooltip => tooltip;
        /// <summary>Whether an occupied slot is being dragged.</summary>
        public bool IsDragging => dragged >= 0;
        /// <summary>Wires generated screen content and commands.</summary>
        public void ConfigureInventory(InventoryComponent backpack, SurvivalInteractionController commands, UIManager stack, InputActionAsset input,
            InventorySlotView[] cells, TMP_Text loadText, Image loadFill, TooltipUI help, Button sortButton,
            IconSlot ghost, CanvasGroup ghostGroup, TMP_Text ghostLabel)
        { inventory = backpack; interactions = commands; manager = stack; actions = input; slots = cells; weight = loadText; weightFill = loadFill; tooltip = help; sort = sortButton; dragView = ghost; dragGroup = ghostGroup; dragLabel = ghostLabel; }
        private void Awake()
        {
            tabs = GetComponent<InventoryTabs>(); trash = GetComponentInChildren<InventoryTrashView>(true);
            toggle = actions.FindAction("UI/Inventory", true); events = GameBootstrap.Instance.Events;
            dragRect = (RectTransform)dragView.transform; dragContainer = (RectTransform)dragRect.parent; EndDrag();
        }
        private void OnEnable() { events.InventoryChanged += Refresh; events.ToolChanged += Refresh; events.EquipmentChanged += Refresh; sort.onClick.AddListener(Sort); }
        private void OnDisable() { events.InventoryChanged -= Refresh; events.ToolChanged -= Refresh; events.EquipmentChanged -= Refresh; sort.onClick.RemoveListener(Sort); EndDrag(); tooltip.Hide(); }
        private void Update() { if (manager.CanOpenGameplayMenus && toggle.WasPressedThisFrame()) { if (IsOpen) manager.Pop(); else manager.Push(this); } }
        /// <summary>Refreshes visible inventory and selected-tool indicators after events.</summary>
        public void Refresh()
        {
            if (!IsOpen) return;
            for (int i = 0; i < slots.Length; i++) slots[i].Refresh(inventory.GetSlot(i), inventory.IsToolSelected(i));
            weight.SetText(Loc.Get("inventory.weight"), inventory.Weight, inventory.Capacity); weightFill.fillAmount = Mathf.Clamp01(inventory.Weight / inventory.Capacity);
        }
        /// <summary>Uses a consumable or selects a tool.</summary>
        public void Activate(int index)
        {
            ItemInstance item = inventory.GetSlot(index);
            if (item != null && item.Data is ArmorItemSO && GameBootstrap.Instance.Services.TryGet(out EquipmentComponent gear)) gear.TryEquip(index);
            else if (!inventory.SelectTool(index)) interactions.ConsumeSlot(index);
        }
        /// <summary>Shows the prospective armor delta in the equipment page.</summary>
        public void PreviewArmor(int index)
        { if (GameBootstrap.Instance.Services.TryGet(out EquipmentUI view)) view.Preview(inventory.GetSlot(index)); }
        /// <summary>Clears the prospective armor comparison.</summary>
        public void ClearArmorPreview()
        { if (GameBootstrap.Instance.Services.TryGet(out EquipmentUI view)) view.Preview(null); }
        /// <summary>Equips a dragged matching armor piece and clears drag feedback.</summary>
        public void DropArmor(EquipmentSlot slot)
        {
            ItemInstance item = inventory.GetSlot(dragged);
            if (IsOpen && item != null && item.Data is ArmorItemSO armor && armor.Slot == slot && GameBootstrap.Instance.Services.TryGet(out EquipmentComponent gear)) gear.TryEquip(dragged);
            EndDrag();
        }
        /// <summary>Begins dragging an occupied slot with a prebuilt visual.</summary>
        public void BeginDrag(int index)
        {
            if (!IsOpen) return;
            ItemInstance item = inventory.GetSlot(index); if (item == null || item.IsEmpty) return;
            dragged = index; tooltip.Hide(); dragView.Set(item.Data.Icon, item.Amount, item.Condition); dragLabel.text = Loc.Get(item.Data.NameKey);
            dragGroup.alpha = 1f; dragGroup.blocksRaycasts = false; dragGroup.interactable = false; dragRect.SetAsLastSibling();
        }
        /// <summary>Moves the dragged visual in overlay coordinates without allocating.</summary>
        public void MoveDrag(Vector2 position)
        {
            if (!IsDragging) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(dragContainer, position, null, out Vector2 local)) dragRect.anchoredPosition = local;
        }
        /// <summary>Clears drag state and hides its visual.</summary>
        public void EndDrag() { dragged = -1; if (dragGroup != null) dragGroup.alpha = 0f; }
        /// <summary>Moves a dragged stack into a target cell.</summary>
        public void DropTo(int index) { if (IsOpen && IsDragging) inventory.Move(dragged, index); EndDrag(); }
        /// <summary>Discards one unit of the dragged stack into the trash.</summary>
        public void DropToTrash()
        {
            if (IsOpen && IsDragging && inventory.TryDiscard(dragged, discarded))
            { GameBootstrap.Instance.Events.RaiseNotification("inventory.discarded"); trash?.Refresh(); }
            EndDrag();
        }
        /// <summary>Takes the latest discarded stack back into the backpack.</summary>
        public void RecoverDiscarded()
        {
            ItemInstance item = LastDiscarded; if (!IsOpen || item == null || item.IsEmpty) return;
            if (!inventory.TryWithdraw(discarded, 0, item.Amount)) GameBootstrap.Instance.Events.RaiseNotification("inventory.full");
            trash?.Refresh();
        }
        /// <summary>Splits half a stack into the first empty slot.</summary>
        public void Split(int index)
        {
            ItemInstance item = inventory.GetSlot(index); if (item == null || item.Amount < 2) return;
            for (int i = 0; i < inventory.SlotCount; i++) if (inventory.GetSlot(i).IsEmpty) { inventory.Split(index, i, item.Amount / 2); return; }
        }
        private void Sort() => inventory.Sort();
        /// <summary>Refreshes on open.</summary>
        protected override void OnOpen() { tabs?.ShowGear(); Refresh(); trash?.Refresh(); }
        /// <summary>Cancels dragging and tooltips on close.</summary>
        protected override void OnClose() { tabs?.Close(); EndDrag(); tooltip.Hide(); inventory.ForgetDiscarded(discarded); trash?.Refresh(); }
    }
}

