using Abyss.Core;
using Abyss.Player;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Cardiac Synchrony ring driven by the same heartbeat state that controls enemy hearing.</summary>
    public sealed class HeartbeatHUD : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Skill owner.")] private PlayerStatsModifier modifiers;
        [SerializeField, Tooltip("Shared palette.")] private UIThemeSO theme;
        [SerializeField, Tooltip("Noninteractive ring image.")] private Image ring;
        [SerializeField, Tooltip("Caption and ring visibility.")] private CanvasGroup group;
        [SerializeField, Tooltip("Shared effects preference.")] private EnvironmentFeedback effects;
        private GameEvents events;
        private IHeartbeatState heartbeat;
        private bool menus;
        /// <summary>Whether the skill-owned indicator is currently visible.</summary>
        public bool Visible => heartbeat != null && heartbeat.Active && modifiers.HasCardiacSynchrony && !menus;
        /// <summary>Wires generated heartbeat presentation.</summary>
        public void Configure(PlayerStatsModifier stats, UIThemeSO palette, Image graphic, CanvasGroup visibility, EnvironmentFeedback preference)
        { modifiers = stats; theme = palette; ring = graphic; group = visibility; effects = preference; }
        private void OnEnable() { events = GameBootstrap.Instance.Events; events.InputModeChanged += OnMenus; }
        private void Start() => GameBootstrap.Instance.Services.TryGet(out heartbeat);
        private void OnDisable() { if (events != null) events.InputModeChanged -= OnMenus; }
        private void OnMenus(bool value) { menus = value; if (value) group.alpha = 0f; }
        private void Update()
        {
            group.alpha = Visible ? 1f : 0f;
            if (!Visible) return;
            ring.color = heartbeat.IsBeating ? theme.Warning : theme.LayerAccent(6);
            float expansion = effects.ReducedEffects ? 1f : 1f + 0.15f * (1f - heartbeat.Phase);
            ring.rectTransform.localScale = new Vector3(expansion, expansion, 1f);
        }
    }
}
