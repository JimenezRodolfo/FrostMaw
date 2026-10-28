using Abyss.Core;
using UnityEngine;

namespace Abyss.Player
{
    /// <summary>Tracks airborne peak height and emits linear fall damage on grounded landings.</summary>
    [DisallowMultipleComponent]
    public sealed class FallDamageHandler : MonoBehaviour, IDebugCheatTarget
    {
        [Header("Bindings")]
        [SerializeField, Tooltip("Fall height thresholds and base health.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Cached traversal state.")] private ThirdPersonClimbController locomotion;
        [SerializeField, Tooltip("Cached stamina for development restoration.")] private StaminaComponent stamina;
        private GameBootstrap bootstrap;
        private float health;
        /// <summary>Current vitals health, or the Batch 1 compatibility counter when survival is absent.</summary>
        public float Health => TryGetVitals(out IPlayerVitals vitals) ? vitals.Health : health;
        /// <summary>Assigns generated damage dependencies.</summary>
        public void Configure(GameBalanceSO tuning, ThirdPersonClimbController movement, StaminaComponent resource)
        { balance = tuning; locomotion = movement; stamina = resource; }
        private void Awake()
        {
            bootstrap = GameBootstrap.Instance;
            if (balance == null || locomotion == null) { enabled = false; return; }
            health = balance.MaxHealth;
            if (bootstrap != null && !TryGetVitals(out _)) bootstrap.Services.Register<IDebugCheatTarget>(this);
        }
        private void OnEnable() { if (bootstrap != null) bootstrap.Events.PlayerLanded += ApplyFall; }
        private void OnDisable() { if (bootstrap != null) bootstrap.Events.PlayerLanded -= ApplyFall; }
        private void OnDestroy() { if (bootstrap != null) bootstrap.Services.Unregister<IDebugCheatTarget>(this); }
        private void Start() { if (!TryGetVitals(out _)) Publish(); }
        /// <summary>Calculates linear damage between safe and lethal fall heights.</summary>
        public float CalculateDamage(float height)
        {
            float range = Mathf.Max(Mathf.Epsilon, balance.LethalFallHeight - balance.SafeFallHeight);
            return Mathf.Clamp01((height - balance.SafeFallHeight) / range) * balance.MaxHealth;
        }
        /// <summary>Applies fall damage unless development god mode is active.</summary>
        public void ApplyFall(float height)
        {
            if (bootstrap != null && bootstrap.Services.TryGet(out DebugCheatState cheats) && cheats.GodMode) return;
            float damage = CalculateDamage(height);
            if (damage <= 0f) return;
            if (TryGetVitals(out IPlayerVitals vitals))
            {
                float applied = vitals.ApplyDamage(damage);
                if (applied > 0f) bootstrap?.Events.RaiseFallDamage(applied);
                return;
            }
            health = Mathf.Max(0f, health - damage);
            bootstrap?.Events.RaiseFallDamage(damage); Publish();
        }
        private bool TryGetVitals(out IPlayerVitals vitals)
        { vitals = null; return bootstrap != null && bootstrap.Services.TryGet(out vitals); }
        private void Publish()
        {
            locomotion.SetIncapacitated(health <= 0f);
            bootstrap?.Events.RaiseStatChanged("health", health / balance.MaxHealth);
        }
        /// <summary>Delegates development grants to the optional inventory service.</summary>
        public bool GiveItem(string itemId, int amount)
            => bootstrap != null && bootstrap.Services.TryGet(out IItemGiver inventory) && inventory.GiveItem(itemId, amount);
        /// <summary>Delegates survival commands or restores the Batch 1 compatibility resources.</summary>
        public bool SetStat(string statId, float value)
        {
            if (!float.IsFinite(value)) return false;
            if (TryGetVitals(out IPlayerVitals vitals) && vitals is IDebugCheatTarget target) return target.SetStat(statId, value);
            if (statId == "health") { health = Mathf.Clamp(value, 0f, balance.MaxHealth); Publish(); return true; }
            if (statId == "stamina" && stamina != null)
            {
                stamina.SetCurrent(value); return true;
            }
            return false;
        }
    }
}



