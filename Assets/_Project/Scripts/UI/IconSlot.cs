using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Reusable icon, count and durability view with pointer and navigation tooltips.</summary>
    public sealed class IconSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [Header("Bindings")]
        [SerializeField, Tooltip("Item icon.")] private Image icon;
        [SerializeField, Tooltip("Stack count.")] private TMP_Text count;
        [SerializeField, Tooltip("Durability fill.")] private Image durability;
        [SerializeField, Tooltip("Optional overlay tooltip view.")] private TooltipUI tooltip;
        [SerializeField, Tooltip("Tooltip heading localization key.")] private string titleKey;
        [SerializeField, Tooltip("Tooltip body localization key.")] private string bodyKey;
        /// <summary>Wires generated slot visuals.</summary>
        public void Configure(Image itemIcon, TMP_Text countLabel, Image durabilityFill)
        { icon = itemIcon; count = countLabel; durability = durabilityFill; }
        /// <summary>Displays an item without taking ownership of gameplay state.</summary>
        public void Set(Sprite sprite, int amount, float condition)
        {
            icon.sprite = sprite; icon.enabled = sprite != null;
            count.SetText("{0}", amount);
            count.enabled = amount > 1;
            durability.fillAmount = Mathf.Clamp01(condition);
        }
        /// <summary>Configures localized hover and selection help.</summary>
        public void SetTooltip(TooltipUI view, string title, string body) { tooltip = view; titleKey = title; bodyKey = body; }
        /// <summary>Shows localized hover help.</summary>
        public void OnPointerEnter(PointerEventData eventData) => ShowTooltip();
        /// <summary>Hides hover help.</summary>
        public void OnPointerExit(PointerEventData eventData) => HideTooltip();
        /// <summary>Shows localized navigation help.</summary>
        public void OnSelect(BaseEventData eventData) => ShowTooltip();
        /// <summary>Hides navigation help.</summary>
        public void OnDeselect(BaseEventData eventData) => HideTooltip();
        private void ShowTooltip() { if (tooltip != null) tooltip.ShowAt(titleKey, bodyKey, (RectTransform)transform); }
        private void HideTooltip() { if (tooltip != null) tooltip.Hide(); }
        private void OnDisable() => HideTooltip();
    }
}

