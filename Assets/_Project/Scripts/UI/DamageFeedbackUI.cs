using Abyss.Core;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Allocation-free damage flash and camera-relative incoming-hit marker.</summary>
    public sealed class DamageFeedbackUI : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Feedback timing and opacity.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Shared warning palette.")] private UIThemeSO theme;
        [SerializeField, Tooltip("Full-screen nonblocking damage flash.")] private Image flash;
        [SerializeField, Tooltip("Rotating marker parent.")] private RectTransform direction;
        [SerializeField, Tooltip("Marker fade group.")] private CanvasGroup marker;
        [SerializeField, Tooltip("World-space player reference.")] private Transform player;
        [SerializeField, Tooltip("Camera yaw reference for source bearing.")] private Transform cameraTransform;
        [SerializeField, Tooltip("Existing reduced-effects setting owner.")] private EnvironmentFeedback environment;
        private GameEvents events;
        private float flashRemaining, markerRemaining;
        private bool menus;
        /// <summary>Current visible damage flash intensity.</summary>
        public float FlashIntensity => flash.color.a;
        /// <summary>Current visible incoming direction opacity.</summary>
        public float DirectionIntensity => marker.alpha;
        /// <summary>Wires the generated overlay without assigning gameplay ownership to UI.</summary>
        public void Configure(GameBalanceSO tuning, UIThemeSO palette, Image overlay, RectTransform bearing, CanvasGroup visibility,
            Transform receiver, Transform view, EnvironmentFeedback settings)
        { balance = tuning; theme = palette; flash = overlay; direction = bearing; marker = visibility; player = receiver; cameraTransform = view; environment = settings; }
        private void Awake() { events = GameBootstrap.Instance.Events; Clear(); }
        private void OnEnable() { events.DamageReceived += OnDamage; events.InputModeChanged += OnMenus; }
        private void OnDisable() { if (events != null) { events.DamageReceived -= OnDamage; events.InputModeChanged -= OnMenus; } Clear(); }
        private void OnMenus(bool value) { menus = value; if (value) Clear(); }
        private void Clear() { flashRemaining = markerRemaining = 0f; if (flash != null) { Color color = flash.color; color.a = 0f; flash.color = color; } if (marker != null) marker.alpha = 0f; }
        private void OnDamage(DamageFeedback hit)
        {
            if (menus || hit.Amount <= 0f || environment.ReducedEffects) return;
            flashRemaining = balance.DamageFeedbackSeconds;
            if (!hit.HasOrigin) return;
            Vector3 toward = hit.Origin - player.position; toward.y = 0f;
            Vector3 forward = cameraTransform.forward; forward.y = 0f;
            if (toward.sqrMagnitude <= Mathf.Epsilon) return;
            if (forward.sqrMagnitude <= Mathf.Epsilon) { forward = cameraTransform.up; forward.y = 0f; }
            forward.Normalize(); Vector3 right = Vector3.Cross(Vector3.up, forward);
            float angle = Mathf.Atan2(Vector3.Dot(toward, right), Vector3.Dot(toward, forward)) * Mathf.Rad2Deg;
            direction.localRotation = Quaternion.Euler(0f, 0f, -angle); markerRemaining = balance.DamageFeedbackSeconds;
        }
        private void Update()
        {
            if (menus || environment.ReducedEffects) { Clear(); return; }
            flashRemaining = Mathf.Max(0f, flashRemaining - Time.unscaledDeltaTime); markerRemaining = Mathf.Max(0f, markerRemaining - Time.unscaledDeltaTime);
            float duration = Mathf.Max(Mathf.Epsilon, balance.DamageFeedbackSeconds);
            Color color = theme.Warning; color.a = balance.DamageFlashOpacity * flashRemaining / duration; flash.color = color;
            marker.alpha = markerRemaining / duration;
        }
    }
}
