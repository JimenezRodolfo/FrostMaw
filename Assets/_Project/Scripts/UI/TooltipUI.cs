using Abyss.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Reusable localized tooltip rendered in the overlay canvas.</summary>
    public sealed class TooltipUI : MonoBehaviour
    {
        [Header("Bindings")]
        [SerializeField, Tooltip("Tooltip visibility group.")] private CanvasGroup group;
        [SerializeField, Tooltip("Localized title.")] private TMP_Text title;
        [SerializeField, Tooltip("Localized description.")] private TMP_Text body;
        private LocalizationService localization;
        private string headingKey;
        private string descriptionKey;
        private void OnEnable()
        {
            if (GameBootstrap.Instance != null && GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += Refresh;
        }
        private void OnDisable() { if (localization != null) localization.Changed -= Refresh; }
        private void Refresh()
        {
            if (group == null || group.alpha <= 0f) return;
            title.text = Loc.Get(headingKey); body.text = Loc.Get(descriptionKey);
        }
        /// <summary>Wires generated labels and visibility.</summary>
        public void Configure(CanvasGroup visibility, TMP_Text heading, TMP_Text description)
        { group = visibility; title = heading; body = description; Hide(); }
        /// <summary>Shows translated tooltip content.</summary>
        public void Show(string titleKey, string bodyKey)
        {
            headingKey = titleKey; descriptionKey = bodyKey;
            title.text = Loc.Get(titleKey); body.text = Loc.Get(bodyKey);
            group.alpha = 1f; group.blocksRaycasts = false; group.interactable = false;
        }
        private readonly Vector3[] corners = new Vector3[4];
        /// <summary>Shows translated content beside a slot (right of it, or left near the screen edge), kept inside the canvas.</summary>
        public void ShowAt(string titleKey, string bodyKey, RectTransform anchor)
        {
            Show(titleKey, bodyKey);
            RectTransform self = (RectTransform)transform, area = transform.parent as RectTransform;
            if (anchor == null || area == null) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(self); // fit the new text first
            Canvas from = anchor.GetComponentInParent<Canvas>(), to = area.GetComponentInParent<Canvas>();
            Camera fromCamera = from != null && from.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? from.rootCanvas.worldCamera : null;
            Camera toCamera = to != null && to.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? to.rootCanvas.worldCamera : null;
            anchor.GetWorldCorners(corners); // 0 bottom-left, 1 top-left, 2 top-right
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, RectTransformUtility.WorldToScreenPoint(fromCamera, corners[1]), toCamera, out Vector2 topLeft);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, RectTransformUtility.WorldToScreenPoint(fromCamera, corners[2]), toCamera, out Vector2 topRight);
            Rect bounds = area.rect; Vector2 size = self.rect.size;
            self.pivot = new Vector2(0f, 1f);
            float x = topRight.x + Gap;
            if (x + size.x > bounds.xMax - Margin) x = topLeft.x - Gap - size.x; // no room on the right: open to the left
            x = Mathf.Clamp(x, bounds.xMin + Margin, Mathf.Max(bounds.xMin + Margin, bounds.xMax - Margin - size.x));
            float y = Mathf.Clamp(topRight.y, bounds.yMin + Margin + size.y, bounds.yMax - Margin);
            self.localPosition = new Vector3(x, y, 0f);
        }
        private const float Gap = 14f, Margin = 24f;
        /// <summary>Hides the tooltip.</summary>
        public void Hide() { if (group != null) group.alpha = 0f; }
    }
}

