using UnityEngine;
namespace Abyss.UI
{
    /// <summary>Slow idle bob and breathe for a title element (the logo). Unscaled time, no allocations.</summary>
    public sealed class UIIdleFloat : MonoBehaviour
    {
        [Header("Tuning")]
        [SerializeField, Tooltip("Vertical bob (px)."), Range(0f, 30f)] private float bob = 7f;
        [SerializeField, Tooltip("Scale breathe (fraction)."), Range(0f, 0.1f)] private float breathe = 0.012f;
        [SerializeField, Tooltip("Cycle length (s)."), Range(0.5f, 12f)] private float period = 4.5f;
        [SerializeField, Tooltip("Pop-in time when shown (s)."), Range(0f, 2f)] private float popIn = 0.55f;
        private RectTransform rect;
        private Vector2 home;
        private float shownAt;
        private void Awake() { rect = (RectTransform)transform; home = rect.anchoredPosition; }
        private void OnEnable() { shownAt = Time.unscaledTime; }
        private void OnDisable() { if (rect != null) { rect.anchoredPosition = home; rect.localScale = Vector3.one; } }
        private void LateUpdate()
        {
            float t = Time.unscaledTime, phase = t * Mathf.PI * 2f / period;
            float age = popIn > 0f ? Mathf.Clamp01((t - shownAt) / popIn) : 1f;
            float ease = 1f - Mathf.Pow(1f - age, 3f), overshoot = 1f + 0.08f * Mathf.Sin(age * Mathf.PI) ;
            rect.anchoredPosition = home + new Vector2(0f, Mathf.Sin(phase) * bob + (1f - ease) * 40f);
            float s = (1f + Mathf.Sin(phase * 0.5f) * breathe) * Mathf.Lerp(0.85f, 1f, ease) * (age < 1f ? overshoot : 1f);
            rect.localScale = new Vector3(s, s, 1f);
        }
    }
}
