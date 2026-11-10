using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Heartbeat")]
        [SerializeField, Tooltip("Seconds per heartbeat."), Min(0.1f)] private float heartbeatPeriod = 2.4f;
        [SerializeField, Tooltip("Fraction of each beat amplifying vibration."), Range(0.01f, 0.9f)] private float heartbeatPeakFraction = 0.25f;
        [SerializeField, Tooltip("Pale local light between pulses."), Min(0f)] private float heartbeatIdleLight = 0.3f;
        [SerializeField, Tooltip("Pale local light at peak."), Min(0f)] private float heartbeatPeakLight = 3f;
        [SerializeField, Tooltip("Heartbeat audio volume."), Range(0f, 1f)] private float heartbeatVolume = 0.45f;
        [SerializeField, Tooltip("Ending camera sequence duration."), Min(0.1f)] private float endingSeconds = 6f;
        /// <summary>Seconds per rhythmic pulse.</summary>
        public float HeartbeatPeriod => Mathf.Max(0.1f, heartbeatPeriod);
        /// <summary>Normalized audible and amplified part of a beat.</summary>
        public float HeartbeatPeakFraction => heartbeatPeakFraction;
        /// <summary>Resting local light intensity.</summary>
        public float HeartbeatIdleLight => heartbeatIdleLight;
        /// <summary>Maximum local light intensity.</summary>
        public float HeartbeatPeakLight => heartbeatPeakLight;
        /// <summary>Audible pulse volume.</summary>
        public float HeartbeatVolume => heartbeatVolume;
        /// <summary>Unscaled duration of the ending shot.</summary>
        public float EndingSeconds => endingSeconds;
    }
}
