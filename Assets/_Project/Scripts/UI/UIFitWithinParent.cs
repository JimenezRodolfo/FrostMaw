using UnityEngine;

namespace Abyss.UI
{
    /// <summary>Fits a fixed design rectangle inside its parent across aspect ratios without changing canvas scaling.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class UIFitWithinParent : MonoBehaviour
    {
        [Header("Layout")]
        [SerializeField, Tooltip("Generated containing safe area.")] private RectTransform container;
        [SerializeField, Tooltip("Authored UI dimensions.")] private Vector2 designSize = new Vector2(1805f, 972f);
        [SerializeField, Tooltip("Available parent fraction on each axis.")] private Vector2 availableFraction = new Vector2(0.94f, 0.9f);
        [SerializeField, Tooltip("Keeps its own anchor and position, only scaling to fit.")] private bool keepPlacement;
        private RectTransform rect;
        private Vector2 previousSize = new Vector2(-1f, -1f);
        /// <summary>Assigns the containing safe area and authored dimensions.</summary>
        public void Configure(RectTransform parent, Vector2 referenceSize)
        { container = parent; designSize = referenceSize; rect = (RectTransform)transform; Fit(); }
        /// <summary>Same as Configure, but the panel keeps its anchors and position (for side-docked menus).</summary>
        public void ConfigureAnchored(RectTransform parent, Vector2 referenceSize) { keepPlacement = true; container = parent; designSize = referenceSize; rect = (RectTransform)transform; }
        private void Awake() => rect = (RectTransform)transform;
        private void LateUpdate() { if (container != null && container.rect.size != previousSize) Fit(); }
        /// <summary>Centers and scales the design to remain inside the current safe area.</summary>
        public void Fit()
        {
            if (rect == null) rect = (RectTransform)transform;
            if (container == null || designSize.x <= 0f || designSize.y <= 0f) return;
            previousSize = container.rect.size;
            if (previousSize.x <= 0f || previousSize.y <= 0f) return;
            float scale = Mathf.Min(previousSize.x * availableFraction.x / designSize.x, previousSize.y * availableFraction.y / designSize.y);
            if (keepPlacement) { rect.sizeDelta = designSize; rect.localScale = Vector3.one * Mathf.Min(1f, scale); return; }
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = designSize; rect.localScale = Vector3.one * scale;
        }
    }
}
