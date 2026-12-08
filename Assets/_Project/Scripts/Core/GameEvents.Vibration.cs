using System;
using UnityEngine;
namespace Abyss.Core
{
    /// <summary>Player actions which generate discrete sound through the ground.</summary>
    public enum VibrationAction { Mining, Combat, Jump, Chop }
    public sealed partial class GameEvents
    {
        /// <summary>Raised after a real player action succeeds, including attacks which miss.</summary>
        public event Action<VibrationAction, Vector3> VibrationActionPerformed;
        /// <summary>Raised with an audible origin and hearing radius in meters.</summary>
        public event Action<Vector3, float> VibrationEmitted;
        /// <summary>Publishes a discrete player action to its noise emitter.</summary>
        public void RaiseVibrationAction(VibrationAction action, Vector3 origin) => VibrationActionPerformed?.Invoke(action, origin);
        /// <summary>Publishes calculated vibration for creatures to investigate.</summary>
        public void RaiseVibrationEmitted(Vector3 origin, float intensity) => VibrationEmitted?.Invoke(origin, intensity);
    }
}
