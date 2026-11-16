using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Swing trails on the held melee weapons' tips: emitting only for a short window after each swing.</summary>
    public sealed class WeaponTrails : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Feel tunables.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Tip trails of every held melee model (hidden models never render).")] private TrailRenderer[] trails;
        private GameEvents events;
        private float emitUntil;
        private bool emitting;

        /// <summary>Whether the trails are currently emitting.</summary>
        public bool Emitting => emitting;

        /// <summary>Wires the generated trails; called by BatchSceneBuilder.</summary>
        public void Configure(GameBalanceSO tuning, TrailRenderer[] tips) { balance = tuning; trails = tips; }

        private void OnEnable()
        {
            events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (events != null) events.MeleeSwing += OnSwing;
            SetEmitting(false);
        }

        private void OnDisable() { if (events != null) events.MeleeSwing -= OnSwing; SetEmitting(false); }

        private void OnSwing(int step)
        {
            if (balance == null) return;
            emitUntil = Time.time + balance.TrailEmitSeconds * (step == 2 ? 1.4f : 1f);
            for (int i = 0; i < trails.Length; i++) if (trails[i] != null) { trails[i].time = balance.TrailLifetime; trails[i].Clear(); }
            SetEmitting(true);
        }

        private void Update() { if (emitting && Time.time >= emitUntil) SetEmitting(false); }

        private void SetEmitting(bool value)
        {
            emitting = value;
            if (trails == null) return;
            for (int i = 0; i < trails.Length; i++) if (trails[i] != null) trails[i].emitting = value;
        }
    }
}
