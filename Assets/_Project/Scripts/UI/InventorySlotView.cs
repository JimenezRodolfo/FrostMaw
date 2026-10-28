using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Event-only inventory cell with drag/drop, selection and stack splitting.</summary>
    public sealed class InventorySlotView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
        IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Slot icon and condition view.")] private IconSlot icon;
        [SerializeField, Tooltip("Localized item label.")] private TMP_Text label;
        [SerializeField, Tooltip("Owning inventory view.")] private InventoryUI owner;
        [SerializeField, Tooltip("Keyboard/gamepad selection target.")] private Button button;
        [SerializeField, Tooltip("Inventory index."), Min(0)] private int index;
        [SerializeField, Tooltip("Prebuilt selected-tool indicator.")] private GameObject selectedMarker;
        /// <summary>Assigns generated grid references.</summary>
        public void Configure(InventoryUI view, int slotIndex, IconSlot slot, TMP_Text caption, Button selection, GameObject marker)
        { owner = view; index = slotIndex; icon = slot; label = caption; button = selection; selectedMarker = marker; }
        private void OnEnable() => button.onClick.AddListener(Activate);
        private void OnDisable() => button.onClick.RemoveListener(Activate);
        private void Activate() => owner.Activate(index);
        /// <summary>Refreshes a single cell from inventory state.</summary>
        public void Refresh(ItemInstance item, bool selected = false)
        {
            bool empty = item == null || item.IsEmpty;
            selectedMarker.SetActive(!empty && selected);
            icon.Set(empty ? null : item.Data.Icon, empty ? 0 : item.Amount, empty || item.MaximumDurability <= 0f ? 0f : item.Condition); // stackables show no wear bar
            label.text = empty ? Loc.Get("inventory.empty") : Loc.Get(item.Data.NameKey);
            label.alpha = empty ? 0f : 1f; // empty cells stay quiet
            icon.SetTooltip(owner.Tooltip, empty ? "inventory.empty" : item.Data.NameKey, empty ? "inventory.help" : item.Data.DescriptionKey);
        }
        /// <summary>Records drag origin without creating temporary objects.</summary>
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            owner.BeginDrag(index); owner.MoveDrag(eventData.position); eventData.eligibleForClick = false;
        }
        /// <summary>Moves the prebuilt dragged-item visual with the pointer.</summary>
        public void OnDrag(PointerEventData eventData) => owner.MoveDrag(eventData.position);
        /// <summary>Clears a completed or cancelled drag.</summary>
        public void OnEndDrag(PointerEventData eventData) => owner.EndDrag();
        /// <summary>Moves or swaps the recorded origin into this cell.</summary>
        public void OnDrop(PointerEventData eventData) => owner.DropTo(index);
        /// <summary>Right click splits half the stack into a free cell.</summary>
        public void OnPointerClick(PointerEventData eventData) { if (eventData.button == PointerEventData.InputButton.Right) owner.Split(index); }
        /// <summary>Shows item help on hover.</summary>
        public void OnPointerEnter(PointerEventData eventData) { icon.OnPointerEnter(eventData); owner.PreviewArmor(index); }
        /// <summary>Hides item help on pointer exit.</summary>
        public void OnPointerExit(PointerEventData eventData) { icon.OnPointerExit(eventData); owner.ClearArmorPreview(); }
        /// <summary>Shows item help when selected by keyboard or gamepad.</summary>
        public void OnSelect(BaseEventData eventData) { icon.OnSelect(eventData); owner.PreviewArmor(index); }
        /// <summary>Hides item help when navigation leaves the cell.</summary>
        public void OnDeselect(BaseEventData eventData) { icon.OnDeselect(eventData); owner.ClearArmorPreview(); }
    }
}
