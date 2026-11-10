using Abyss.Core;
using UnityEngine;
namespace Abyss.UI
{
    /// <summary>Noninteractive cinematic caption, leaving the world visible until victory credits open.</summary>
    public sealed class EndingCinematicHUD : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Prebuilt caption visibility.")] private CanvasGroup group;
        [SerializeField, Tooltip("Gameplay HUD hidden for the cinematic shot.")] private CanvasGroup gameplayHUD;
        private GameEvents events;
        /// <summary>Wires the cinematic caption group.</summary>
        public void Configure(CanvasGroup visibility, CanvasGroup hud) { group = visibility; gameplayHUD = hud; group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false; }
        private void OnEnable() { events = GameBootstrap.Instance.Events; events.EndingCinematicChanged += OnCinematic; }
        private void OnDisable() { if (events != null) events.EndingCinematicChanged -= OnCinematic; if (gameplayHUD != null) gameplayHUD.alpha = 1f; }
        private void OnCinematic(bool value) { group.alpha = value ? 1f : 0f; gameplayHUD.alpha = value ? 0f : 1f; }
    }
}
