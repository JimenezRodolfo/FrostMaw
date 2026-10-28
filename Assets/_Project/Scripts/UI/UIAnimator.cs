using UnityEngine;

namespace Abyss.UI
{
    /// <summary>Allocation-free fade, slide and scale tween using unscaled time.</summary>
    public sealed class UIAnimator : MonoBehaviour
    {
        [Header("Bindings")]
        [SerializeField, Tooltip("RectTransform to animate.")] private RectTransform target;
        [SerializeField, Tooltip("Opacity group.")] private CanvasGroup group;
        private Vector2 fromPosition;
        private Vector2 toPosition;
        private Vector3 fromScale;
        private Vector3 toScale;
        private float fromAlpha;
        private float toAlpha;
        private float elapsed;
        private float duration;
        private float delay;
        private bool running;
        /// <summary>Sets generated animation targets.</summary>
        public void Configure(RectTransform rect, CanvasGroup canvasGroup) { target = rect; group = canvasGroup; }
        /// <summary>Tweens opacity, anchored position and scale, optionally staggered.</summary>
        public void Play(float alpha, Vector2 position, Vector3 scale, float seconds, float startDelay = 0f)
        {
            if (target == null || group == null) return;
            fromPosition = target.anchoredPosition; toPosition = position;
            fromScale = target.localScale; toScale = scale;
            fromAlpha = group.alpha; toAlpha = Mathf.Clamp01(alpha);
            duration = Mathf.Max(0f, seconds); delay = Mathf.Max(0f, startDelay); elapsed = 0f; running = true;
        }
        /// <summary>Starts a scale punch that returns to the original size.</summary>
        public void Punch(float amount, float seconds)
        {
            if (target == null || group == null) return;
            Vector3 original = target.localScale;
            target.localScale = original * (1f + amount);
            Play(group.alpha, target.anchoredPosition, original, seconds);
        }
        private void Update()
        {
            if (!running) return;
            elapsed += Time.unscaledDeltaTime;
            if (elapsed < delay) return;
            float t = duration <= 0f ? 1f : Mathf.Clamp01((elapsed - delay) / duration);
            float eased = 1f - (1f - t) * (1f - t);
            target.anchoredPosition = Vector2.LerpUnclamped(fromPosition, toPosition, eased);
            target.localScale = Vector3.LerpUnclamped(fromScale, toScale, eased);
            group.alpha = Mathf.LerpUnclamped(fromAlpha, toAlpha, eased);
            if (t >= 1f) running = false;
        }
    }
}
