using Abyss.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Event-driven thermometer, frost vignette and cold breath; only visual easing runs per frame.</summary>
    public sealed class ColdFeedback : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Exposure feedback tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Cold/neutral/hot palette and transition speed.")] private UIThemeSO theme;
        [SerializeField, Tooltip("Thermometer fill.")] private Image gauge;
        [SerializeField, Tooltip("Exposure readout.")] private TMP_Text readout;
        [SerializeField, Tooltip("Transparent-center frost image.")] private Image frost;
        [SerializeField, Tooltip("Prewarmed breath particle system.")] private ParticleSystem breath;
        [SerializeField, Tooltip("Reduces screen effects and disables breath.")] private bool reducedEffects;
        private GameEvents events;
        private bool menus;
        private float targetFrost;
        private TemperatureSnapshot state;
        /// <summary>Wires generated environmental feedback.</summary>
        public void Configure(GameBalanceSO tuning, UIThemeSO palette, Image thermometer, TMP_Text label, Image edge, ParticleSystem vapor)
        { balance = tuning; theme = palette; gauge = thermometer; readout = label; frost = edge; breath = vapor; }
        private void OnEnable()
        { if (GameBootstrap.Instance != null) { events = GameBootstrap.Instance.Events; events.TemperatureChanged += OnTemperature; events.InputModeChanged += OnMenus; } }
        private void OnDisable() { if (events != null) { events.TemperatureChanged -= OnTemperature; events.InputModeChanged -= OnMenus; } }
        private void OnMenus(bool value) { menus = value; OnTemperature(state); if (value) { Color c = frost.color; c.a = 0f; frost.color = c; } }
        private void OnTemperature(TemperatureSnapshot snapshot)
        {
            state = snapshot; bool heat = snapshot.HeatExposure > snapshot.ColdExposure;
            float exposure = Mathf.Max(snapshot.ColdExposure, snapshot.HeatExposure);
            gauge.fillAmount = exposure; gauge.color = Color.Lerp(theme.Text, heat ? theme.LayerAccent(3) : theme.LayerAccent(1), exposure);
            readout.SetText(Loc.Get(heat ? "temperature.heat" : "temperature.readout"), exposure * 100f, snapshot.EffectiveWarmth);
            targetFrost = reducedEffects || menus ? 0f : snapshot.ColdExposure * balance.FrostOpacity;
            ParticleSystem.EmissionModule emission = breath.emission; emission.enabled = !reducedEffects && !heat;
            emission.rateOverTime = balance.BreathRate;
        }
        /// <summary>Toggles reduced screen effects for this playable slice.</summary>
        public void ToggleReducedEffects() { reducedEffects = !reducedEffects; OnTemperature(state); }
        private void Update()
        {
            Color c = theme.LayerAccent(1); c.a = Mathf.MoveTowards(frost.color.a, targetFrost, Time.unscaledDeltaTime * theme.FillSpeed);
            frost.color = c;
        }
    }
}

