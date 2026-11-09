using System;
using UnityEngine;
namespace Abyss.Core
{
    /// <summary>Cached heartbeat state shared across runtime assemblies.</summary>
    public interface IHeartbeatState
    {
        /// <summary>Whether the deepest biome currently pulses.</summary>
        bool Active { get; }
        /// <summary>Whether the current cycle is at its amplified peak.</summary>
        bool IsBeating { get; }
        /// <summary>Normalized position within the current beat.</summary>
        float Phase { get; }
    }
    public sealed partial class GameEvents
    {
        /// <summary>Raised on heartbeat peak entry and exit.</summary>
        public event Action<bool> HeartbeatPulse;
        /// <summary>Broadcasts a heartbeat peak transition.</summary>
        public void RaiseHeartbeatPulse(bool beating) => HeartbeatPulse?.Invoke(beating);
    }
}
