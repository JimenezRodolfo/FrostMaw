using UnityEngine;

namespace Abyss.UI
{
    /// <summary>Fits generated screen-space content to device safe areas and aspect changes.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class UISafeArea : MonoBehaviour
    {
        private RectTransform rect;
        private Rect previous;
        private Vector2Int resolution;
        private void Awake() => rect = (RectTransform)transform;
        private void Update()
        {
            Rect safe = Screen.safeArea;
            if (safe == previous && resolution.x == Screen.width && resolution.y == Screen.height) return;
            previous = safe; resolution = new Vector2Int(Screen.width, Screen.height);
            if (resolution.x <= 0 || resolution.y <= 0) return;
            rect.anchorMin = new Vector2(safe.xMin / resolution.x, safe.yMin / resolution.y);
            rect.anchorMax = new Vector2(safe.xMax / resolution.x, safe.yMax / resolution.y);
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        }
    }
}
