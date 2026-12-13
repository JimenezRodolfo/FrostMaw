using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Title-menu button feel: grows and leans out while hovered or selected, dips when pressed. Unscaled time (the
    /// menu animates while the game is paused), no allocations.</summary>
    public sealed class MenuButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler
    {
        [Header("Tuning")]
        [SerializeField, Tooltip("Scale while hovered or selected."), Range(1f, 1.3f)] private float focusScale = 1.06f;
        [SerializeField, Tooltip("Scale while pressed."), Range(0.8f, 1f)] private float pressScale = 0.95f;
        [SerializeField, Tooltip("Sideways slide while focused (px); 0 for centred stacks."), Range(0f, 40f)] private float focusSlide;
        [SerializeField, Tooltip("Blend sharpness (1/s)."), Range(1f, 40f)] private float sharpness = 16f;
        [SerializeField, Tooltip("Label that turns warm while focused.")] private Graphic label;
        [SerializeField, Tooltip("Label colour at rest.")] private Color restColor = Color.white;
        [SerializeField, Tooltip("Label colour while focused.")] private Color focusColor = new Color(1f, 0.9f, 0.6f);
        private bool hovered, selected, pressed;
        private float current = 1f, slide;
        private Vector2 home;
        private bool homeKnown;
        private RectTransform rect;

        /// <summary>Wires the label tint; called by BatchSceneBuilder.</summary>
        public void Configure(Graphic caption, Color rest, Color focus) { label = caption; restColor = rest; focusColor = focus; }

        private void Awake() => rect = (RectTransform)transform;
        private void OnDisable() { hovered = selected = pressed = false; current = 1f; slide = 0f; transform.localScale = Vector3.one; if (label != null) label.color = restColor; }

        /// <inheritdoc/>
        public void OnPointerEnter(PointerEventData eventData) => hovered = true;
        /// <inheritdoc/>
        public void OnPointerExit(PointerEventData eventData) { hovered = false; pressed = false; }
        /// <inheritdoc/>
        public void OnSelect(BaseEventData eventData) => selected = true;
        /// <inheritdoc/>
        public void OnDeselect(BaseEventData eventData) => selected = false;
        /// <inheritdoc/>
        public void OnPointerDown(PointerEventData eventData) => pressed = true;
        /// <inheritdoc/>
        public void OnPointerUp(PointerEventData eventData) => pressed = false;

        private void LateUpdate()
        {
            bool focus = hovered || selected;
            float target = pressed ? pressScale : focus ? focusScale : 1f;
            float k = 1f - Mathf.Exp(-sharpness * Time.unscaledDeltaTime);
            current = Mathf.Lerp(current, target, k);
            slide = Mathf.Lerp(slide, focus ? focusSlide : 0f, k);
            transform.localScale = new Vector3(current, current, 1f);
            // the layout owner may move the button between refreshes: track its resting place, then add the slide
            if (!homeKnown || Mathf.Abs(rect.anchoredPosition.y - home.y) > 0.5f) { home = rect.anchoredPosition - new Vector2(slide, 0f); homeKnown = true; }
            rect.anchoredPosition = new Vector2(home.x + slide, rect.anchoredPosition.y);
            if (label != null) label.color = Color.Lerp(restColor, focusColor, Mathf.Clamp01((current - 1f) / Mathf.Max(0.001f, focusScale - 1f)));
        }
    }
}
