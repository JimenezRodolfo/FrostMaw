using UnityEngine;
namespace Abyss.Core
{
    /// <summary>Registers an authored collider once so attacks never search components per frame.</summary>
    public sealed class CombatHitbox : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Damage receiver implementing IDamageable.")] private MonoBehaviour receiver;
        [SerializeField, Tooltip("Cached hit collider.")] private Collider hitCollider;
        private CombatTargetRegistry registry;
        /// <summary>Wires one hit collider and receiver.</summary>
        public void Configure(MonoBehaviour target, Collider shape) { receiver = target; hitCollider = shape; }
        private void OnEnable()
        {
            if (GameBootstrap.Instance == null || hitCollider == null || !(receiver is IDamageable target)) return;
            if (!GameBootstrap.Instance.Services.TryGet(out registry)) { registry = new CombatTargetRegistry(); GameBootstrap.Instance.Services.Register(registry); }
            registry.Register(hitCollider, target);
        }
        private void OnDisable() { if (registry != null && hitCollider != null) registry.Unregister(hitCollider); }
    }
}
