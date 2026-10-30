using Abyss.Core;
using Abyss.Player;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Applies data-driven biome penalties before temperature on the single survival clock.</summary>
    [DefaultExecutionOrder(-40), DisallowMultipleComponent]
    public sealed class WeatherHazardController : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Layer selection and initial snapshot.")] private AbyssLayerManager world;
        [SerializeField, Tooltip("Central hazard rates.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Player-wide modifier aggregation.")] private PlayerStatsModifier modifiers;
        [SerializeField, Tooltip("Shared survival clock and Wet condition.")] private VitalsComponent vitals;
        private GameEvents events;
        private AbyssLayerSO current;
        /// <summary>Whether rain currently wets the player.</summary>
        public bool IsRaining => current != null && current.HasHazard(BiomeHazards.Rain);
        /// <summary>Wires the generated world and player without inspector work.</summary>
        public void Configure(AbyssLayerManager manager, GameBalanceSO tuning, PlayerStatsModifier stats, VitalsComponent survival)
        { world = manager; balance = tuning; modifiers = stats; vitals = survival; }
        private void Awake()
        {
            if (world == null || balance == null || modifiers == null || vitals == null) { enabled = false; return; }
            if (GameBootstrap.Instance != null) events = GameBootstrap.Instance.Events;
        }
        private void OnEnable()
        {
            if (events == null) return;
            events.LayerChanged += OnLayer; events.SurvivalTickStarting += BeforeSurvival;
            ApplyLayer();
        }
        private void OnDisable()
        {
            if (events != null) { events.LayerChanged -= OnLayer; events.SurvivalTickStarting -= BeforeSurvival; }
            if (modifiers != null) modifiers.SetBiomeEnvironment(1f, 1f, 1f, false);
        }
        private void OnLayer(LayerSnapshot snapshot) => ApplyLayer();
        private void ApplyLayer()
        {
            current = world.CurrentLayer;
            float climb = current != null && current.HasHazard(BiomeHazards.Rain) ? balance.RainClimbMultiplier
                : current != null && current.HasHazard(BiomeHazards.Ice) ? balance.IceDrainMultiplier : 1f;
            float thirst = current != null && current.HasHazard(BiomeHazards.Heat) ? balance.DesertThirstMultiplier : 1f;
            float crystal = current != null && current.HasHazard(BiomeHazards.Crystal) ? balance.CrystalWearMultiplier : 1f;
            modifiers.SetBiomeEnvironment(climb, thirst, crystal, true);
            RefreshWet();
        }
        private void BeforeSurvival(float duration) => RefreshWet();
        private void RefreshWet()
        {
            if (IsRaining) vitals.ApplyStatus(SurvivalStatus.Wet, Mathf.Max(balance.RainWetSeconds, balance.SurvivalTick * 2f));
        }
    }
}
