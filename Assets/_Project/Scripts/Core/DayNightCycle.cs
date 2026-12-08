using UnityEngine;

namespace Abyss.Core
{
    /// <summary>Surface clock: advances the time of day and exposes sun/moon direction, night and dusk amounts.
    /// Only the open surface (Layer 0) uses it; <see cref="SurfaceWeight"/> fades it out below. Zero allocations.</summary>
    public sealed class DayNightCycle : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Day length, surface band and night tuning.")] private GameBalanceSO balance;
        private float timeOfDay;
        private bool registered;

        /// <summary>0 midnight, 0.25 dawn, 0.5 noon, 0.75 dusk.</summary>
        public float TimeOfDay => timeOfDay;
        /// <summary>Sine of the sun elevation (-1 deepest night .. 1 noon).</summary>
        public float SunHeight { get; private set; }
        /// <summary>0 day .. 1 full night.</summary>
        public float Night { get; private set; }
        /// <summary>0 .. 1 around sunrise and sunset (golden hour).</summary>
        public float Dusk { get; private set; }
        /// <summary>Rotation of the light (sun by day, moon by night).</summary>
        public Quaternion LightRotation { get; private set; } = Quaternion.Euler(50f, 210f, 0f);
        /// <summary>Balance asset in use.</summary>
        public GameBalanceSO Balance => balance;

        /// <summary>Wires tuning; called by BatchSceneBuilder.</summary>
        public void Configure(GameBalanceSO tuning) => balance = tuning;

        /// <summary>Sets the time of day (0..1), e.g. from the debug console.</summary>
        public void SetTime(float value) { timeOfDay = Mathf.Repeat(value, 1f); Evaluate(); }

        /// <summary>1 on the surface, fading to 0 within the fade band below it.</summary>
        public float SurfaceWeight(float y)
        {
            if (balance == null) return 0f;
            float bottom = balance.SurfaceBottomY;
            return y >= bottom ? 1f : 1f - Mathf.Clamp01((bottom - y) / balance.SurfaceFadeDepth);
        }

        /// <summary>Night amount felt at a world height (0 below the surface band).</summary>
        public float NightAt(float y) => Night * SurfaceWeight(y);

        private void Awake()
        {
            if (balance == null) { enabled = false; return; }
            timeOfDay = balance.DayStartTime;
            Evaluate();
        }

        private void OnEnable() => TryRegister();
        private void Start() => TryRegister(); // the bootstrap may wake after this component

        private void TryRegister()
        {
            if (registered || GameBootstrap.Instance == null) return;
            GameBootstrap.Instance.Services.Register(this); registered = true;
        }

        private void OnDisable()
        {
            if (registered && GameBootstrap.Instance != null) GameBootstrap.Instance.Services.Unregister(this);
            registered = false;
        }

        private void Update()
        {
            if (balance == null || Time.deltaTime <= 0f) return;
            timeOfDay = Mathf.Repeat(timeOfDay + Time.deltaTime / balance.DayLengthSeconds, 1f);
            Evaluate();
        }

        private void Evaluate()
        {
            float sunAngle = (timeOfDay - 0.25f) * 360f; // 0 sunrise, 90 noon, 180 sunset
            SunHeight = Mathf.Sin(sunAngle * Mathf.Deg2Rad);
            float width = balance != null ? balance.TwilightWidth : 0.2f;
            float day = Mathf.Clamp01((SunHeight + width) / (2f * width));
            Night = 1f - day * day * (3f - 2f * day);
            Dusk = 1f - Mathf.Clamp01(Mathf.Abs(SunHeight) / width);
            float lit = SunHeight >= 0f ? sunAngle : sunAngle - 180f; // the moon takes over below the horizon
            float pitch = Mathf.Clamp(Mathf.Asin(Mathf.Abs(Mathf.Sin(lit * Mathf.Deg2Rad))) * Mathf.Rad2Deg, 7f, 82f);
            LightRotation = Quaternion.Euler(pitch, 270f - lit, 0f);
        }
    }
}
