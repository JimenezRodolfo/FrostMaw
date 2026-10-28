using System;
using Abyss.Core;
using Abyss.Player;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Y-driven insulation and climate illness advanced by the existing survival clock.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-20)]
    public sealed class TemperatureComponent : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Exposure, illness and penalty tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Equipment waterproofing and set bonuses.")] private EquipmentComponent equipment;
        [SerializeField, Tooltip("Aggregated insulation from equipment and skills.")] private PlayerStatsModifier modifiers;
        [SerializeField, Tooltip("Shared survival clock, statuses and damage.")] private VitalsComponent vitals;
        [SerializeField, Tooltip("Biome definitions shared with the layer streaming manager.")] private AbyssLayerSO[] layers = Array.Empty<AbyssLayerSO>();
        private GameEvents events;
        private AbyssLayerSO layer;
        private DayNightCycle clock;
        private float coldExposure, heatExposure, warmth, hypothermia, heatStroke;
        /// <summary>Current layer definition selected by Y.</summary>
        public AbyssLayerSO CurrentLayer => layer;
        /// <summary>Current value-only climate snapshot for late subscribers.</summary>
        public TemperatureSnapshot State => new TemperatureSnapshot(layer != null ? layer.LayerId : -1, coldExposure, heatExposure, warmth, hypothermia, heatStroke);
        /// <summary>Wires the cold clothing system before Awake.</summary>
        public void Configure(GameBalanceSO tuning, EquipmentComponent armor, PlayerStatsModifier stats, VitalsComponent survival, AbyssLayerSO[] definitions)
        { balance = tuning; equipment = armor; modifiers = stats; vitals = survival; layers = definitions ?? Array.Empty<AbyssLayerSO>(); }
        private void Awake()
        {
            if (balance == null || equipment == null || modifiers == null || vitals == null || layers.Length == 0) { enabled = false; return; }
            if (GameBootstrap.Instance != null) events = GameBootstrap.Instance.Events;
        }
        private void OnEnable()
        {
            if (events == null) return;
            events.SurvivalTickStarting += Tick; events.StatsChanged += Refresh;
            events.StatusChanged += OnStatus; events.PlayerTeleported += OnTeleport; events.LayerChanged += OnLayer;
            Refresh();
        }
        private void OnDisable()
        {
            if (events == null) return;
            events.SurvivalTickStarting -= Tick; events.StatsChanged -= Refresh;
            events.StatusChanged -= OnStatus; events.PlayerTeleported -= OnTeleport; events.LayerChanged -= OnLayer;
            hypothermia = heatStroke = coldExposure = heatExposure = 0f;
            vitals.SetEnvironment(1f, 1f, 1f, 1f);
            vitals.ClearStatus(SurvivalStatus.Hypothermia); vitals.ClearStatus(SurvivalStatus.HeatStroke);
            Publish();
        }
        private void Start() => Refresh();
        private void OnStatus(StatusSnapshot value) { if (value.Status == SurvivalStatus.Wet) Refresh(); }
        private void OnTeleport(Vector3 position) => Refresh();
        private void OnLayer(LayerSnapshot value) => Refresh();
        /// <summary>Immediately resamples exposure after layer, equipment or wetness changes without advancing illness.</summary>
        public void Refresh()
        {
            if (!isActiveAndEnabled || balance == null) return;
            ResolveLayer();
            EquipmentStats stats = equipment.Stats;
            float wet = vitals.GetStatus(SurvivalStatus.Wet).Severity;
            warmth = Mathf.Max(0f, modifiers.Warmth - (stats.Warmth - stats.WaterproofWarmth) * balance.WetWarmthLoss * wet);
            coldExposure = Exposure(ColdRequired(), warmth);
            heatExposure = Exposure(layer != null ? layer.HeatRequired : 0f, modifiers.HeatResist);
            ApplyLimits(); Publish();
        }
        /// <summary>Restores validated illness accumulators after load or clears them on camp respawn.</summary>
        public void RestoreIllness(float coldIllness, float heatIllness)
        {
            if (!float.IsFinite(coldIllness) || !float.IsFinite(heatIllness)) return;
            hypothermia = Mathf.Clamp01(coldIllness); heatStroke = Mathf.Clamp01(heatIllness); Refresh();
        }
        private void ResolveLayer() => layer = AbyssLayerSO.ResolveAtY(layers, transform.position.y);
        /// <summary>Warmth the current layer demands; nights under the open sky (hub rim and Frost Gorge) are colder.</summary>
        public float ColdRequired()
        {
            if (layer == null) return 0f;
            if (layer.LayerId > 1) return layer.ColdRequired; // the caverns below the gorge never see the sky
            if (clock == null && GameBootstrap.Instance != null) GameBootstrap.Instance.Services.TryGet(out clock);
            return layer.ColdRequired + (clock != null ? balance.NightColdBonus * clock.NightAt(transform.position.y) : 0f);
        }
        private static float Exposure(float required, float protection)
            => required > 0f ? Mathf.Clamp01(Mathf.Max(0f, required - protection) / required) : 0f;
        private void Tick(float duration)
        {
            Refresh();
            equipment.WearExposure(Mathf.Max(coldExposure, heatExposure), duration);
            hypothermia = Accumulate(hypothermia, coldExposure, duration, balance.HypothermiaSeconds, balance.HypothermiaRecoverySeconds);
            heatStroke = Accumulate(heatStroke, heatExposure, duration, balance.HeatStrokeSeconds, balance.HeatRecoverySeconds);
            vitals.SetClimateStatus(SurvivalStatus.Hypothermia, hypothermia, duration);
            vitals.SetClimateStatus(SurvivalStatus.HeatStroke, heatStroke, duration);
            ApplyLimits(); Publish();
        }
        private float Accumulate(float value, float exposure, float duration, float accumulationSeconds, float recoverySeconds)
        {
            if (exposure > balance.SevereExposure)
            {
                float rate = Mathf.InverseLerp(balance.SevereExposure, 1f, exposure);
                value = Mathf.MoveTowards(value, 1f, duration * rate / accumulationSeconds);
                return Mathf.Approximately(value, 1f) ? 1f : value;
            }
            return Mathf.MoveTowards(value, 0f, duration / recoverySeconds);
        }
        private void ApplyLimits()
        {
            float coldCost = Mathf.InverseLerp(balance.MildExposure, balance.SevereExposure, coldExposure);
            float food = 1f + (balance.ColdHungerMultiplier - 1f) * coldCost * (1f - equipment.Stats.ColdHungerReduction);
            float heatCost = Mathf.InverseLerp(balance.MildExposure, balance.SevereExposure, heatExposure);
            float water = Mathf.Max(modifiers.EnvironmentThirstMultiplier, 1f + (balance.HeatThirstMultiplier - 1f) * heatCost);
            float coldPenalty = equipment.Stats.FirstHypothermiaImmunity && hypothermia <= balance.FirstHypothermiaLevel ? 0f : hypothermia;
            float illness = Mathf.Max(coldPenalty, heatStroke);
            vitals.SetEnvironment(food, water, 1f - balance.TemperatureCapacityLoss * illness, 1f - balance.TemperatureRegenLoss * illness);
        }
        private void Publish() => events?.RaiseTemperatureChanged(State);
    }
}



