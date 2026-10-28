using Abyss.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Event-driven smoothed stat bar with delayed damage trail and low-value pulse.</summary>
    public sealed class StatBar : MonoBehaviour
    {
        [Header("Bindings")]
        [SerializeField, Tooltip("GameEvents stat identifier.")] private string statId = "stamina";
        [SerializeField, Tooltip("Primary filled image.")] private Image fill;
        [SerializeField, Tooltip("Delayed filled image.")] private Image trail;
        [SerializeField, Tooltip("Optional fade group.")] private CanvasGroup group;
        [SerializeField, Tooltip("Shared timing and colors.")] private UIThemeSO theme;
        [SerializeField, Tooltip("Hide when the stat is full.")] private bool fadeWhenFull;
        [SerializeField, Tooltip("Own fill colour (alpha 0 uses the theme accent).")] private Color tint = Color.clear;
        private GameEvents events;
        private float target = 1f;
        private float hold;
        /// <summary>Wires generated bar visuals and optional stat binding.</summary>
        public void Configure(Image primary, Image delayed, CanvasGroup opacity, UIThemeSO source, string id, bool hideFull = false)
        { fill = primary; trail = delayed; group = opacity; theme = source; statId = id; fadeWhenFull = hideFull; }
        /// <summary>Gives this bar its own colour, so each vital reads at a glance.</summary>
        public void SetTint(Color color) => tint = color;
        private void OnEnable()
        {
            if (GameBootstrap.Instance != null) { events = GameBootstrap.Instance.Events; events.StatChanged += OnStatChanged; }
        }
        private void OnDisable() { if (events != null) events.StatChanged -= OnStatChanged; }
        private void OnStatChanged(string id, float value) { if (id == statId) SetValue(value); }
        /// <summary>Sets a normalized displayed value without allocating.</summary>
        public void SetValue(float value)
        {
            value = Mathf.Clamp01(value);
            if (value < target && theme != null) hold = theme.TrailDelay;
            target = value;
        }
        private void Update()
        {
            if (fill == null || trail == null || theme == null) return;
            float dt = Time.unscaledDeltaTime;
            float factor = 1f - Mathf.Exp(-theme.FillSpeed * dt);
            fill.fillAmount = Mathf.Lerp(fill.fillAmount, target, factor);
            if (target >= trail.fillAmount) trail.fillAmount = target;
            else if (hold > 0f) hold -= dt;
            else trail.fillAmount = Mathf.Lerp(trail.fillAmount, target, factor);
            Color color = target <= theme.LowThreshold ? theme.Warning : tint.a > 0f ? tint : theme.Accent;
            if (target <= theme.LowThreshold)
                color.a *= Mathf.Lerp(theme.PulseMinimum, 1f, (Mathf.Sin(Time.unscaledTime * theme.PulseSpeed) + 1f) * 0.5f);
            fill.color = color;
            if (group != null) group.alpha = Mathf.MoveTowards(group.alpha, fadeWhenFull && target >= 1f ? 0f : 1f, dt / theme.Transition);
        }
    }
}
