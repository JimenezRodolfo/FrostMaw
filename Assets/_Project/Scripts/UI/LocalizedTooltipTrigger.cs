using UnityEngine;
using UnityEngine.EventSystems;

namespace Abyss.UI
{
    /// <summary>Localized pointer and navigation tooltip for a generated indicator.</summary>
    public sealed class LocalizedTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Shared overlay tooltip.")] private TooltipUI tooltip;
        [SerializeField, Tooltip("Localized heading key.")] private string titleKey;
        [SerializeField, Tooltip("Localized description key.")] private string bodyKey;
        /// <summary>Assigns localized help to a prebuilt indicator.</summary>
        public void Configure(TooltipUI view, string heading, string body) { tooltip = view; titleKey = heading; bodyKey = body; }
        /// <summary>Shows pointer help.</summary>
        public void OnPointerEnter(PointerEventData eventData) => tooltip.Show(titleKey, bodyKey);
        /// <summary>Hides pointer help.</summary>
        public void OnPointerExit(PointerEventData eventData) => tooltip.Hide();
        /// <summary>Shows navigation help.</summary>
        public void OnSelect(BaseEventData eventData) => tooltip.Show(titleKey, bodyKey);
        /// <summary>Hides navigation help.</summary>
        public void OnDeselect(BaseEventData eventData) => tooltip.Hide();
        private void OnDisable() { if (tooltip != null) tooltip.Hide(); }
    }
}
