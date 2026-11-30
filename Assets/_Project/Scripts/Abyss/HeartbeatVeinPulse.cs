using Abyss.Core;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Drives the global vein glow of the Dark Pulse from the heartbeat: the veins flare on every peak and fade
    /// back to a faint rest glow between beats. Zero allocations; one global shader float.</summary>
    public sealed class HeartbeatVeinPulse : MonoBehaviour
    {
        private static readonly int PulseId = Shader.PropertyToID("_AbyssHeartPulse");
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Beat source.")] private HeartbeatPulseManager heartbeat;
        [SerializeField, Tooltip("Glow tuning.")] private GameBalanceSO balance;
        private float glow;

        /// <summary>Wires the beat source and its tuning.</summary>
        public void Configure(HeartbeatPulseManager source, GameBalanceSO tuning) { heartbeat = source; balance = tuning; }

        /// <summary>Current glow (0-1) sent to the shaders.</summary>
        public float Glow => glow;

        private void OnEnable()
        {
            if (heartbeat != null) heartbeat.OnHeartbeatPulse += OnPulse;
            glow = balance != null ? balance.HeartVeinRestGlow : 0f;
            Shader.SetGlobalFloat(PulseId, glow);
        }

        private void OnDisable()
        {
            if (heartbeat != null) heartbeat.OnHeartbeatPulse -= OnPulse;
            Shader.SetGlobalFloat(PulseId, balance != null ? balance.HeartVeinRestGlow : 0f);
        }

        private void OnPulse(bool beating) { if (beating) glow = 1f; }

        private void Update()
        {
            if (balance == null) return;
            float rest = balance.HeartVeinRestGlow;
            glow = rest + (glow - rest) * Mathf.Exp(-balance.HeartVeinFadeRate * Time.deltaTime);
            Shader.SetGlobalFloat(PulseId, glow);
        }
    }
}
