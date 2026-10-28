using Abyss.Core;
using UnityEngine;

namespace Abyss.Player
{
    /// <summary>Action spending and continuous drain with delayed recovery and cached stat modifiers.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-100)]
    public sealed class StaminaComponent : MonoBehaviour
    {
        [Header("Bindings")]
        [SerializeField, Tooltip("Central stamina tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Cached skill and equipment modifiers.")] private PlayerStatsModifier modifiers;
        private GameEvents events;
        private float current;
        private float maximum;
        private float recoveryDelay;
        private float continuousDrain;
        private bool recoveryAllowed = true;
        private float limitMultiplier = 1f;
        private float recoveryMultiplier = 1f;
        /// <summary>Current available stamina.</summary>
        public float Current => current;
        /// <summary>Modified stamina capacity.</summary>
        public float Maximum => maximum;
        /// <summary>Normalized stamina, including a zero-capacity guard.</summary>
        public float Normalized => maximum > 0f ? current / maximum : 0f;
        /// <summary>Whether no stamina remains.</summary>
        public bool IsDepleted => current <= 0f;
        /// <summary>Sets generated bindings before the component awakens.</summary>
        public void Configure(GameBalanceSO tuning, PlayerStatsModifier stats) { balance = tuning; modifiers = stats; }
        private void Awake()
        {
            if (balance == null || modifiers == null) { enabled = false; return; }
            if (GameBootstrap.Instance != null) events = GameBootstrap.Instance.Events;
            maximum = balance.MaxStamina * modifiers.MaxStaminaMultiplier;
            current = maximum;
        }
        private void OnEnable() { if (events != null) events.StatsChanged += Recalculate; }
        private void OnDisable() { if (events != null) events.StatsChanged -= Recalculate; }
        private void Start() => Publish();
        private void LateUpdate() => Simulate(Time.deltaTime);
        /// <summary>Sets per-second base drain and whether recovery is permitted this frame.</summary>
        public void SetContinuousDrain(float rate, bool allowRecovery)
        { continuousDrain = Mathf.Max(0f, rate); recoveryAllowed = allowRecovery; }
        /// <summary>Attempts to spend a complete modified action cost atomically.</summary>
        public bool TrySpend(float baseCost)
        {
            if (balance == null || modifiers == null || !float.IsFinite(baseCost) || baseCost < 0f) return false;
            float cost = baseCost * modifiers.DrainMultiplier;
            if (cost > current || (IsDepleted && baseCost > 0f)) return false;
            if (cost <= 0f) return true;
            Apply(current - cost);
            recoveryDelay = balance.RegenDelay;
            return true;
        }
        /// <summary>Advances continuous drain and recovery using a supplied scaled delta.</summary>
        public void Simulate(float delta)
        {
            if (balance == null || modifiers == null || delta <= 0f || !float.IsFinite(delta)) return;
            if (continuousDrain > 0f)
            {
                Apply(current - continuousDrain * modifiers.DrainMultiplier * delta);
                recoveryDelay = balance.RegenDelay;
                return;
            }
            float recoveringDelta = Mathf.Max(0f, delta - recoveryDelay);
            recoveryDelay = Mathf.Max(0f, recoveryDelay - delta);
            if (recoveryAllowed && recoveringDelta > 0f)
                Apply(current + balance.StaminaRegen * modifiers.RegenMultiplier * recoveryMultiplier * recoveringDelta);
        }
        /// <summary>Applies hunger or temperature capacity/recovery limits without changing base data.</summary>
        public void SetSurvivalLimits(float capacity, float regeneration)
        {
            limitMultiplier = Mathf.Clamp01(capacity); recoveryMultiplier = Mathf.Max(0f, regeneration);
            Recalculate();
        }
        /// <summary>Restores stamina for camps, consumables or development commands.</summary>
        public void Restore(float amount) { if (amount > 0f && float.IsFinite(amount)) Apply(current + amount); }
        /// <summary>Sets an absolute stamina value for restoration and development tools.</summary>
        public void SetCurrent(float value) { if (float.IsFinite(value)) Apply(value); }
        private void Recalculate()
        {
            maximum = balance.MaxStamina * modifiers.MaxStaminaMultiplier * limitMultiplier;
            Apply(current); Publish();
        }
        private void Apply(float value)
        {
            float previous = current;
            current = Mathf.Clamp(value, 0f, maximum);
            if (current == previous) return;
            Publish();
            if (previous > 0f && current <= 0f) events?.RaiseStaminaDepleted();
        }
        private void Publish() => events?.RaiseStatChanged("stamina", Normalized);
    }
}

