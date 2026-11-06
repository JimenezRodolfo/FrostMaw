using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Finite-health Hub practice target; resets only when explicitly requested for repeated tests.</summary>
    public sealed class CombatTrainingDummy : MonoBehaviour, IDamageable
    {
        [Header("Training")]
        [SerializeField, Tooltip("Practice health."), Min(1f)] private float maximumHealth = 150f;
        private float health;
        /// <summary>Current practice health.</summary>
        public float Health => health;
        /// <summary>Whether hits can be registered.</summary>
        public bool IsAlive => health > 0f;
        /// <summary>Practice targets are not fauna.</summary>
        public bool IsWildlife => false;
        /// <summary>Body-center aim point.</summary>
        public Vector3 HitPosition => transform.position + Vector3.up;
        /// <summary>Practice target forward facing.</summary>
        public Vector3 Forward => transform.forward;
        /// <summary>Practice dummies do not detect attackers.</summary>
        public bool IsAwareOf(Transform attacker) => false;
        private void Awake() => ResetHealth();
        /// <summary>Restores practice health for repeated attacks.</summary>
        public void ResetHealth() { health = maximumHealth; GameBootstrap.Instance?.Events.RaiseCombatTargetChanged(this); }
        /// <summary>Applies practice damage without loot or progression rewards.</summary>
        public float ReceiveDamage(float amount, Vector3 origin)
        { if (!IsAlive || !float.IsFinite(amount) || amount <= 0f) return 0f; float actual = Mathf.Min(health, amount); health -= actual; GameBootstrap.Instance.Events.RaiseCombatTargetChanged(this); return actual; }
    }
}
