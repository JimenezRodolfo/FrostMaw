using Abyss.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Event-driven biome banner, Wet droplets, heat shimmer and darkness with an effects reduction control.</summary>
    public sealed class EnvironmentFeedback : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Visual tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Layer palette.")] private UIThemeSO theme;
        [SerializeField, Tooltip("Biome transition label and opacity.")] private TMP_Text banner;
        [SerializeField, Tooltip("Noninteractive banner group.")] private CanvasGroup bannerGroup;
        [SerializeField, Tooltip("Fixed rain-on-lens images.")] private Image[] droplets;
        [SerializeField, Tooltip("Fixed heat shimmer image.")] private Image heat;
        [SerializeField, Tooltip("Deepest biome edge overlay.")] private Image darkness;
        [SerializeField, Tooltip("Optional cold feedback shares the effects setting.")] private ColdFeedback cold;
        private GameEvents events;
        private LocalizationService localization;
        private bool menus;
        private LayerSnapshot layer;
        private float bannerUntil, wetness, heatExposure;
        /// <summary>Whether screen effects are reduced.</summary>
        public bool ReducedEffects { get; private set; }
        /// <summary>Current wet-screen target intensity.</summary>
        public float WetIntensity => ReducedEffects || menus ? 0f : wetness * balance.WetOverlayOpacity;
        /// <summary>Current heat-screen target intensity.</summary>
        public float HeatIntensity => ReducedEffects || menus ? 0f : heatExposure * balance.HeatOverlayOpacity;
        /// <summary>Wires prebuilt environmental overlays.</summary>
        public void Configure(GameBalanceSO tuning, UIThemeSO palette, TMP_Text label, CanvasGroup group, Image[] drops, Image shimmer, Image shade, ColdFeedback frost)
        { balance = tuning; theme = palette; banner = label; bannerGroup = group; droplets = drops; heat = shimmer; darkness = shade; cold = frost; }
        private void OnEnable()
        {
            if (GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += OnLanguage;
            events = GameBootstrap.Instance.Events; events.InputModeChanged += OnMenus; events.LayerChanged += OnLayer; events.StatusChanged += OnStatus; events.TemperatureChanged += OnTemperature;
            if (GameBootstrap.Instance.Services.TryGet(out IAbyssWorldState world)) OnLayer(world.State);
        }
        private void OnDisable()
        { if (localization != null) localization.Changed -= OnLanguage; if (events == null) return; events.InputModeChanged -= OnMenus; events.LayerChanged -= OnLayer; events.StatusChanged -= OnStatus; events.TemperatureChanged -= OnTemperature; }
        private void OnMenus(bool value)
        {
            menus = value; if (!value) return;
            bannerGroup.alpha = 0f;
            for (int i = 0; i < droplets.Length; i++) { Color c = droplets[i].color; c.a = 0f; droplets[i].color = c; }
            Color heatColor = heat.color; heatColor.a = 0f; heat.color = heatColor;
            Color shade = darkness.color; shade.a = 0f; darkness.color = shade;
        }
        private void OnLanguage() => banner.text = Loc.Get(layer.NameKey);
        private void OnLayer(LayerSnapshot value)
        {
            layer = value; banner.text = Loc.Get(value.NameKey);
            if (value.LayerId != 0) bannerUntil = Time.unscaledTime + balance.LayerBannerSeconds; // the Hub is announced by DiscoveryDirector on arrival, not by crossing its depth band on the cliff
            else bannerUntil = 0f;
        }
        private void OnStatus(StatusSnapshot value) { if (value.Status == SurvivalStatus.Wet) wetness = value.Remaining > 0f ? value.Severity : 0f; }
        private void OnTemperature(TemperatureSnapshot value) => heatExposure = value.HeatExposure;
        /// <summary>Toggles environmental and existing frost/breath screen effects together.</summary>
        public void ToggleReducedEffects() { ReducedEffects = !ReducedEffects; cold.ToggleReducedEffects(); GameBootstrap.Instance?.Events.RaiseReducedEffectsChanged(ReducedEffects); }
        private void Update()
        {
            float delta = Time.unscaledDeltaTime * theme.FillSpeed;
            bannerGroup.alpha = Mathf.MoveTowards(bannerGroup.alpha, !menus && Time.unscaledTime < bannerUntil ? 1f : 0f, delta);
            for (int i = 0; i < droplets.Length; i++)
            {
                Color c = theme.LayerAccent(1); c.a = Mathf.MoveTowards(droplets[i].color.a, WetIntensity, delta); droplets[i].color = c;
            }
            Color warm = theme.LayerAccent(3); float pulse = 0.8f + 0.2f * Mathf.Sin(Time.unscaledTime * theme.PulseSpeed);
            warm.a = Mathf.MoveTowards(heat.color.a, HeatIntensity * pulse, delta); heat.color = warm;
            Color shade = theme.Outline; shade.a = Mathf.MoveTowards(darkness.color.a, !ReducedEffects && !menus && layer.LayerId == 6 ? balance.DarknessOverlayOpacity : 0f, delta); darkness.color = shade;
        }
    }
}


