using System;
namespace Abyss.Core
{
    public sealed partial class GameEvents
    {
        /// <summary>Raised after selected weapon or its durability changes.</summary>
        public event Action WeaponChanged;
        /// <summary>Raised after target health or finite state changes.</summary>
        public event Action<IDamageable> CombatTargetChanged;
        /// <summary>Publishes an event-driven target marker refresh.</summary>
        public void RaiseCombatTargetChanged(IDamageable target) => CombatTargetChanged?.Invoke(target);
        /// <summary>Raised when a successful player attack hits a target.</summary>
        public event Action<float> CombatHit;
        /// <summary>Publishes a weapon/loadout change.</summary>
        public void RaiseWeaponChanged() => WeaponChanged?.Invoke();
        /// <summary>Publishes actual outgoing hit damage.</summary>
        public void RaiseCombatHit(float amount) => CombatHit?.Invoke(amount);
    }
    /// <summary>Development-only progression grant contract for the cheat console.</summary>
    public interface IResonanceDebugTarget
    {
        /// <summary>Tops up points to afford every still-locked node.</summary>
        bool FillTreeResonance();
    }
}
