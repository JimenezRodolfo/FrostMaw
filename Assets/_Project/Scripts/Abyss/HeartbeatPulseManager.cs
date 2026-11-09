using System;
using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Rhythmic deepest-layer light, audio and vibration timing on scaled expedition time.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class HeartbeatPulseManager : MonoBehaviour, IHeartbeatState
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Shared beat tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Explorer-following pale point light.")] private Light pulseLight;
        [SerializeField, Tooltip("Prebuilt heartbeat sound source.")] private AudioSource audioSource;
        private GameEvents events;
        private IAbyssWorldState world;
        private float elapsed;
        /// <summary>Raised whenever the rhythmic peak starts or ends.</summary>
        public event Action<bool> OnHeartbeatPulse;
        /// <summary>Whether the explorer occupies Layer 6.</summary>
        public bool Active { get; private set; }
        /// <summary>Whether vibration is currently amplified.</summary>
        public bool IsBeating { get; private set; }
        /// <summary>Normalized rhythmic cycle.</summary>
        public float Phase => elapsed / balance.HeartbeatPeriod;
        /// <summary>Wires the generated light and sound.</summary>
        public void Configure(GameBalanceSO tuning, Light light, AudioSource sound) { balance = tuning; pulseLight = light; audioSource = sound; }
        private void Awake() { events = GameBootstrap.Instance.Events; }
        private void OnEnable() { GameBootstrap.Instance.Services.Register<IHeartbeatState>(this); events.LayerChanged += OnLayer; }
        private void Start() { if (GameBootstrap.Instance.Services.TryGet(out world)) OnLayer(world.State); }
        private void OnDisable()
        {
            if (events != null) events.LayerChanged -= OnLayer;
            GameBootstrap.Instance?.Services.Unregister<IHeartbeatState>(this); SetActive(false);
        }
        private void OnLayer(LayerSnapshot layer) => SetActive(layer.LayerId == 6);
        private void SetActive(bool value)
        {
            if (Active == value) return;
            Active = value; elapsed = 0f; pulseLight.enabled = value;
            if (!value) audioSource.Stop();
            SetPeak(value);
        }
        private void SetPeak(bool value)
        {
            if (IsBeating == value) return;
            IsBeating = value;
            if (value && audioSource.clip != null) audioSource.PlayOneShot(audioSource.clip, balance.HeartbeatVolume);
            events?.RaiseHeartbeatPulse(value); OnHeartbeatPulse?.Invoke(value);
        }
        private void Update() => Simulate(Time.deltaTime);
        /// <summary>Advances the beat without allocating or progressing while paused.</summary>
        public void Simulate(float delta)
        {
            if (!Active || delta <= 0f || !float.IsFinite(delta)) return;
            elapsed = Mathf.Repeat(elapsed + delta, balance.HeartbeatPeriod);
            SetPeak(Phase < balance.HeartbeatPeakFraction);
            float fade = IsBeating ? 1f - Phase / balance.HeartbeatPeakFraction : 0f;
            pulseLight.intensity = Mathf.Lerp(balance.HeartbeatIdleLight, balance.HeartbeatPeakLight, fade);
        }
    }
}
