using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Trash can of the backpack: each drop of a dragged stack discards one unit; click it to take the discarded units
    /// back while the backpack is still open.</summary>
    public sealed class InventoryTrashView : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Owning inventory view.")] private InventoryUI owner;
        [SerializeField, Tooltip("Click to recover the latest discard.")] private Button button;
        [SerializeField, Tooltip("Trash can or discarded item icon.")] private Image icon;
        [SerializeField, Tooltip("Instruction or recover caption.")] private TMP_Text label;
        [SerializeField, Tooltip("Trash can pixel icon.")] private Sprite trashSprite;
        [SerializeField, Tooltip("Highlight shown while a dragged stack hovers the can.")] private Graphic hover;
        /// <summary>Wires generated references.</summary>
        public void Configure(InventoryUI view, Button command, Image picture, TMP_Text caption, Sprite can, Graphic highlight)
        { owner = view; button = command; icon = picture; label = caption; trashSprite = can; hover = highlight; }
        private void OnEnable() { button.onClick.AddListener(Recover); Refresh(); }
        private void OnDisable() { button.onClick.RemoveListener(Recover); if (hover != null) hover.enabled = false; }
        private void Recover() => owner.RecoverDiscarded();
        /// <summary>Discards the stack dropped on the can.</summary>
        public void OnDrop(PointerEventData eventData) { owner.DropToTrash(); if (hover != null) hover.enabled = false; }
        /// <summary>Lights the can while a stack is dragged over it.</summary>
        public void OnPointerEnter(PointerEventData eventData) { if (hover != null) hover.enabled = owner.IsDragging; }
        /// <summary>Clears the drag highlight.</summary>
        public void OnPointerExit(PointerEventData eventData) { if (hover != null) hover.enabled = false; }
        /// <summary>Shows the can, or the discarded item with a recover hint (event-driven, never per frame).</summary>
        public void Refresh()
        {
            if (owner == null || label == null) return;
            ItemInstance item = owner.LastDiscarded;
            bool holding = item != null && !item.IsEmpty;
            icon.sprite = holding && item.Data.Icon != null ? item.Data.Icon : trashSprite; icon.enabled = icon.sprite != null;
            label.text = holding ? string.Format(Loc.Get("inventory.trash_undo"), Loc.Get(item.Data.NameKey), item.Amount) : Loc.Get("inventory.trash");
        }
    }
}
