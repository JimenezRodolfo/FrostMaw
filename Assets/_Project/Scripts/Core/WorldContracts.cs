using System;

namespace Abyss.Core
{
    /// <summary>Value-only biome state shared without runtime assembly dependencies.</summary>
    public readonly struct LayerSnapshot
    {
        /// <summary>Stable biome identity, or -1 for Final Descent.</summary>
        public readonly int LayerId;
        /// <summary>Localization key for the selected biome.</summary>
        public readonly string NameKey;
        /// <summary>Positive depth in meters.</summary>
        public readonly float Depth;
        /// <summary>Creates an immutable biome snapshot.</summary>
        public LayerSnapshot(int id, string key, float depth) { LayerId = id; NameKey = key; Depth = depth; }
    }
    /// <summary>Optional streaming service queried by traversal and late HUD subscribers.</summary>
    public interface IAbyssWorldState
    {
        /// <summary>Whether the entire destination preload window has collision loaded.</summary>
        bool IsReady { get; }
        /// <summary>Current biome and depth.</summary>
        LayerSnapshot State { get; }
        /// <summary>Maximum designed descent in meters.</summary>
        float WorldDepth { get; }
    }
    public sealed partial class GameEvents
    {
        /// <summary>Raised once when Y crosses into another biome.</summary>
        public event Action<LayerSnapshot> LayerChanged;
        /// <summary>Raised when destination streaming readiness changes.</summary>
        public event Action<bool> WorldReadyChanged;
        /// <summary>Broadcasts the new biome snapshot.</summary>
        public void RaiseLayerChanged(LayerSnapshot value) => LayerChanged?.Invoke(value);
        /// <summary>Broadcasts destination collision readiness.</summary>
        public void RaiseWorldReadyChanged(bool value) => WorldReadyChanged?.Invoke(value);
    }
}
