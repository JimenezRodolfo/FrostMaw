using System;
using UnityEngine;

namespace Abyss.Core
{
    /// <summary>Session event hub shared by gameplay and presentation.</summary>
    public sealed partial class GameEvents
    {
        /// <summary>Raised after cached player modifiers change.</summary>
        public event Action StatsChanged;
        /// <summary>Raised when UI input mode changes.</summary>
        public event Action<bool> InputModeChanged;
        /// <summary>Raised when a normalized stat changes.</summary>
        public event Action<string, float> StatChanged;
        /// <summary>Raised for localized notifications.</summary>
        public event Action<string> Notification;
        /// <summary>Raised after debug teleportation.</summary>
        public event Action<Vector3> PlayerTeleported;
        /// <summary>Broadcasts a modifier change.</summary>
        public void RaiseStatsChanged() => StatsChanged?.Invoke();
        /// <summary>Broadcasts whether menus own input.</summary>
        public void RaiseInputModeChanged(bool uiMode) => InputModeChanged?.Invoke(uiMode);
        /// <summary>Broadcasts a stat value in the zero-to-one range.</summary>
        public void RaiseStatChanged(string id, float value) => StatChanged?.Invoke(id, Mathf.Clamp01(value));
        /// <summary>Broadcasts a localization key.</summary>
        public void RaiseNotification(string key) => Notification?.Invoke(key);
        /// <summary>Broadcasts a teleport destination.</summary>
        public void RaisePlayerTeleported(Vector3 position) => PlayerTeleported?.Invoke(position);
    }
}

