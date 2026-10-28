using System;

namespace Abyss.Core
{
    /// <summary>Allocation-free climate state consumed by the thermometer and cold feedback.</summary>
    public readonly struct TemperatureSnapshot
    {
        /// <summary>Current layer id, or minus one without a definition.</summary>
        public readonly int LayerId;
        /// <summary>Normalized cold exposure.</summary>
        public readonly float ColdExposure;
        /// <summary>Normalized heat exposure.</summary>
        public readonly float HeatExposure;
        /// <summary>Insulation after wetness.</summary>
        public readonly float EffectiveWarmth;
        /// <summary>Accumulated cold illness.</summary>
        public readonly float Hypothermia;
        /// <summary>Accumulated heat illness.</summary>
        public readonly float HeatStroke;
        /// <summary>Creates an immutable climate state notification.</summary>
        public TemperatureSnapshot(int layerId, float cold, float heat, float warmth, float hypothermia, float heatStroke)
        { LayerId = layerId; ColdExposure = cold; HeatExposure = heat; EffectiveWarmth = warmth; Hypothermia = hypothermia; HeatStroke = heatStroke; }
    }
    public sealed partial class GameEvents
    {
        /// <summary>Raised before each living player's survival tick to update environmental inputs deterministically.</summary>
        public event Action<float> SurvivalTickStarting;
        /// <summary>Raised when exposure or accumulated climate illness changes.</summary>
        public event Action<TemperatureSnapshot> TemperatureChanged;
        /// <summary>Advances environment before hunger, damage and timed condition expiry.</summary>
        public void RaiseSurvivalTickStarting(float duration) => SurvivalTickStarting?.Invoke(duration);
        /// <summary>Broadcasts current climate state without references to gameplay components.</summary>
        public void RaiseTemperatureChanged(TemperatureSnapshot snapshot) => TemperatureChanged?.Invoke(snapshot);
    }
}
