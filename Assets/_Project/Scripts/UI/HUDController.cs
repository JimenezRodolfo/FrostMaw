using Abyss.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Traversal HUD driven exclusively by session events and localized presentation data.</summary>
    public sealed class HUDController : MonoBehaviour
    {
        [Header("Generated Bindings")]
        [SerializeField, Tooltip("Central depth scale.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Depth text.")] private TMP_Text depthLabel;
        [SerializeField, Tooltip("Current layer text.")] private TMP_Text layerLabel;
        [SerializeField, Tooltip("Interaction hint.")] private TMP_Text promptLabel;
        [SerializeField, Tooltip("Remaining piton count.")] private TMP_Text pitonLabel;
        [SerializeField, Tooltip("Vertical depth gauge fill.")] private Image depthFill;
        [SerializeField, Tooltip("Always-visible health readout.")] private TMP_Text healthLabel;
        [SerializeField, Tooltip("Localized zero-health recovery hint.")] private TMP_Text healthHint;
        [SerializeField, Tooltip("Optional pill behind the interaction prompt.")] private CanvasGroup promptPill;
        [SerializeField, Tooltip("Optional marker that travels down the depth gauge.")] private RectTransform depthMarker;
        [SerializeField, Tooltip("Marker travel along the gauge (px)."), Min(0f)] private float markerTravel;
        [SerializeField, Tooltip("Localized format of the depth readout.")] private string depthFormatKey = "hud.depth";
        private float normalizedHealth = 1f;
        private string healthFormat;
        private GameEvents events;
        private IAbyssWorldState streamedWorld;
        private string streamedLayerKey;
        private LocalizationService localization;
        private float depth;
        private int pitons;
        private const string DefaultPrompt = "traversal.grab";
        private string promptKey = DefaultPrompt;
        private string depthFormat, pitonFormat;
        /// <summary>Assigns all generated HUD dependencies.</summary>
        public void Configure(GameBalanceSO tuning, TMP_Text depthText, TMP_Text layerText, TMP_Text promptText, TMP_Text pitonText, Image gauge, TMP_Text healthText, TMP_Text recoveryHint)
        { balance = tuning; depthLabel = depthText; layerLabel = layerText; promptLabel = promptText; pitonLabel = pitonText; depthFill = gauge; healthLabel = healthText; healthHint = recoveryHint; }
        /// <summary>Wires the optional prompt pill and depth marker of the glass HUD.</summary>
        public void ConfigureGlass(CanvasGroup pill, RectTransform marker, float travel, string depthKey) { promptPill = pill; depthMarker = marker; markerTravel = travel; depthFormatKey = depthKey; }
        private void OnEnable()
        {
            if (GameBootstrap.Instance == null) return;
            events = GameBootstrap.Instance.Events;
            events.StatChanged += OnStat; events.LayerChanged += OnLayer;
            events.DepthChanged += OnDepth; events.InteractionChanged += OnPrompt; events.PitonCountChanged += OnPitons;
            if (GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += RefreshLanguage;
            GameBootstrap.Instance.Services.TryGet(out streamedWorld);
            if (streamedWorld != null) { streamedLayerKey = streamedWorld.State.NameKey; depth = streamedWorld.State.Depth; }
            RefreshLanguage();
        }
        private void OnDisable()
        {
            if (events != null) { events.StatChanged -= OnStat; events.LayerChanged -= OnLayer; events.DepthChanged -= OnDepth; events.InteractionChanged -= OnPrompt; events.PitonCountChanged -= OnPitons; }
            if (localization != null) localization.Changed -= RefreshLanguage;
        }
        private void OnStat(string id, float value)
        {
            if (id != "health") return;
            normalizedHealth = value; RefreshHealth();
        }
        private void RefreshHealth()
        {
            if (healthLabel != null) healthLabel.SetText(healthFormat, normalizedHealth * balance.MaxHealth, balance.MaxHealth);
            if (healthHint != null) healthHint.text = normalizedHealth <= 0f ? Loc.Get("hud.health_depleted") : string.Empty;
        }
        private void OnDepth(float value)
        {
            depth = value; depthLabel.SetText(depthFormat, value);
            depthFill.fillAmount = Mathf.Clamp01(value / (streamedWorld != null ? streamedWorld.WorldDepth : balance.GreyboxDepth));
            if (depthMarker != null) { Vector2 at = depthMarker.anchoredPosition; at.y = -depthFill.fillAmount * markerTravel; depthMarker.anchoredPosition = at; }
            layerLabel.text = Loc.Get(streamedLayerKey ?? (value < TraversalConstants.FrostGorgeStartDepth ? "layer.hub" : "layer.gorge"));
        }
        private void OnLayer(LayerSnapshot value) { streamedLayerKey = value.NameKey; OnDepth(value.Depth); }
        private void OnPrompt(string value)
        {
            promptKey = value; promptLabel.text = Loc.Get(value);
            if (promptPill != null) promptPill.alpha = value == DefaultPrompt ? 0f : 1f; // the climbing reminder lives in the controls panel
        }
        private void OnPitons(int value) { pitons = value; pitonLabel.SetText(pitonFormat, value); }
        private void RefreshLanguage()
        { healthFormat = Loc.Get("hud.health"); RefreshHealth(); depthFormat = Loc.Get(depthFormatKey); pitonFormat = Loc.Get("hud.pitons"); OnDepth(depth); OnPrompt(promptKey); OnPitons(pitons); }
    }
}





