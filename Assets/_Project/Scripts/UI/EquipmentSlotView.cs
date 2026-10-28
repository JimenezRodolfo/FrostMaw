using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>One anatomical armor slot with condition display, navigation and drag acceptance.</summary>
    public sealed class EquipmentSlotView : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Equipment presenter.")] private EquipmentUI owner;
        [SerializeField, Tooltip("Stable slot.")] private EquipmentSlot slot;
        [SerializeField, Tooltip("Piece icon and condition bar.")] private IconSlot icon;
        [SerializeField, Tooltip("Piece name.")] private TMP_Text title;
        [SerializeField, Tooltip("Condition and durability readout.")] private TMP_Text condition;
        [SerializeField, Tooltip("Unequip command.")] private Button button;
        [SerializeField, Tooltip("Shared palette.")] private UIThemeSO theme;
        /// <summary>Wires generated anatomical cell content.</summary>
        public void Configure(EquipmentUI view, EquipmentSlot id, IconSlot visual, TMP_Text name, TMP_Text durability, Button command, UIThemeSO palette)
        { owner = view; slot = id; icon = visual; title = name; condition = durability; button = command; theme = palette; }
        private void OnEnable() => button.onClick.AddListener(Unequip);
        private void OnDisable() => button.onClick.RemoveListener(Unequip);
        private void Unequip() => owner.Unequip(slot);
        /// <summary>Refreshes name, exact durability and broken/worn warning color.</summary>
        public void Refresh(ArmorInstance piece, float wornThreshold)
        {
            bool empty = piece == null || piece.IsEmpty;
            icon.Set(empty ? null : piece.Data.Icon, empty ? 0 : 1, empty ? 0f : piece.Condition);
            title.text = Loc.Get(empty ? "equipment.empty" : piece.Data.NameKey);
            condition.SetText(Loc.Get("inventory.condition"), empty ? 0f : piece.CurrentDurability, empty ? 0f : piece.MaximumDurability);
            condition.color = !empty && (piece.IsBroken || piece.Condition < wornThreshold) ? theme.Warning : theme.Text;
            icon.SetTooltip(owner.Tooltip, empty ? "equipment.empty" : piece.Data.NameKey, empty ? "equipment.help" : piece.IsBroken ? "equipment.broken" : piece.Condition < wornThreshold ? "equipment.worn" : "equipment.intact");
        }
        /// <summary>Accepts a matching backpack piece dropped onto this body slot.</summary>
        public void OnDrop(PointerEventData eventData) => owner.Drop(slot);
        /// <summary>Shows localized piece condition on pointer hover.</summary>
        public void OnPointerEnter(PointerEventData eventData) => icon.OnPointerEnter(eventData);
        /// <summary>Hides piece help.</summary>
        public void OnPointerExit(PointerEventData eventData) => icon.OnPointerExit(eventData);
        /// <summary>Shows piece help for keyboard or gamepad focus.</summary>
        public void OnSelect(BaseEventData eventData) => icon.OnSelect(eventData);
        /// <summary>Hides help on navigation.</summary>
        public void OnDeselect(BaseEventData eventData) => icon.OnDeselect(eventData);
    }
}
