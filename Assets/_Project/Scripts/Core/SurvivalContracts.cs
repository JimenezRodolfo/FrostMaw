using System;

namespace Abyss.Core
{
    /// <summary>Supported persistent survival conditions.</summary>
    public enum SurvivalStatus { Bleeding, Poison, Hypothermia, Wet, HeatStroke }

    /// <summary>Decouples traversal damage from the survival assembly.</summary>
    public interface IPlayerVitals
    {
        /// <summary>Current absolute health.</summary>
        float Health { get; }
        /// <summary>Applies damage and returns the actual health loss.</summary>
        float ApplyDamage(float amount);
    }

    /// <summary>Physical damage entry point distinct from raw survival and fall damage.</summary>
    public interface IPhysicalDamageReceiver
    {
        /// <summary>Applies armor mitigation and returns actual health loss.</summary>
        float ApplyPhysicalDamage(float amount);
    }

    /// <summary>Allows the console to grant items without referencing inventory types.</summary>
    public interface IItemGiver
    {
        /// <summary>Adds an entire catalog grant or leaves inventory unchanged.</summary>
        bool GiveItem(string itemId, int amount);
    }

    /// <summary>Value-only status update, with remaining seconds and severity.</summary>
    public readonly struct StatusSnapshot
    {
        /// <summary>Condition identifier.</summary>
        public readonly SurvivalStatus Status;
        /// <summary>Remaining duration in scaled seconds.</summary>
        public readonly float Remaining;
        /// <summary>Normalized intensity, zero when inactive.</summary>
        public readonly float Severity;
        /// <summary>Creates an immutable status notification.</summary>
        public StatusSnapshot(SurvivalStatus status, float remaining, float severity)
        { Status = status; Remaining = remaining; Severity = severity; }
    }

    public sealed partial class GameEvents
    {
        /// <summary>Raised after a survival condition changes or ticks.</summary>
        public event Action<StatusSnapshot> StatusChanged;
        /// <summary>Raised once when player health crosses zero.</summary>
        public event Action PlayerDied;
        /// <summary>Raised on restoration from zero health.</summary>
        public event Action PlayerRevived;
        /// <summary>Broadcasts a survival condition snapshot.</summary>
        public void RaiseStatusChanged(StatusSnapshot snapshot) => StatusChanged?.Invoke(snapshot);
        /// <summary>Broadcasts a lethal health transition.</summary>
        public void RaisePlayerDied() => PlayerDied?.Invoke();
        /// <summary>Broadcasts a positive health transition after death.</summary>
        public void RaisePlayerRevived() => PlayerRevived?.Invoke();
    }
}
