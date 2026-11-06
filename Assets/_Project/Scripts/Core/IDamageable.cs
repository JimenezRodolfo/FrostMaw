using System.Collections.Generic;
using UnityEngine;
namespace Abyss.Core
{
    /// <summary>Damageable target contract shared by traversal-independent combat and AI.</summary>
    public interface IDamageable
    {
        /// <summary>Whether the target can receive a hit.</summary>
        bool IsAlive { get; }
        /// <summary>Current remaining target health.</summary>
        float Health { get; }
        /// <summary>Whether wildlife-only melee bonuses apply.</summary>
        bool IsWildlife { get; }
        /// <summary>World-space impact/aim location.</summary>
        Vector3 HitPosition { get; }
        /// <summary>World-space facing used by rear attacks.</summary>
        Vector3 Forward { get; }
        /// <summary>Whether the target has detected this attacker.</summary>
        bool IsAwareOf(Transform attacker);
        /// <summary>Applies a finite positive hit and returns actual damage.</summary>
        float ReceiveDamage(float amount, Vector3 origin);
    }
    /// <summary>How a melee weapon is held and swung; picks the attack animation set.</summary>
    public enum WeaponStance
    {
        /// <summary>One-handed swings (sword, club, knife).</summary>
        OneHanded,
        /// <summary>Two-handed thrusts (spear).</summary>
        TwoHandedThrust
    }
    /// <summary>Allocation-free weapon value snapshot with a stable instance token for deferred projectile wear.</summary>
    public readonly struct CombatWeapon
    {
        /// <summary>Stable catalog identity.</summary>
        public readonly string Id;
        /// <summary>Exact inventory instance token.</summary>
        public readonly object Token;
        /// <summary>Base weapon damage.</summary>
        public readonly float Damage;
        /// <summary>Whether the weapon launches arrows.</summary>
        public readonly bool Ranged;
        /// <summary>Whether the selected instance remains usable.</summary>
        public readonly bool Usable;
        /// <summary>Current normalized condition.</summary>
        public readonly float Condition;
        /// <summary>Grip and attack animation set.</summary>
        public readonly WeaponStance Stance;
        /// <summary>Creates a one-handed value snapshot without allocating.</summary>
        public CombatWeapon(string id, object token, float damage, bool ranged, bool usable, float condition)
            : this(id, token, damage, ranged, usable, condition, WeaponStance.OneHanded) { }
        /// <summary>Creates a value snapshot with an explicit stance without allocating.</summary>
        public CombatWeapon(string id, object token, float damage, bool ranged, bool usable, float condition, WeaponStance stance)
        { Id = id; Token = token; Damage = damage; Ranged = ranged; Usable = usable; Condition = condition; Stance = stance; }
    }
    /// <summary>Decouples the Player assembly from concrete inventory definitions.</summary>
    public interface ICombatLoadout
    {
        /// <summary>Current selected weapon, or an empty snapshot.</summary>
        CombatWeapon Weapon { get; }
        /// <summary>Cycles weapons independently of the mining tool.</summary>
        bool CycleWeapon();
        /// <summary>Spends durability on an exact captured weapon instance.</summary>
        bool WearWeapon(CombatWeapon weapon, float amount);
    }
    /// <summary>Session-owned mapping from cached hit colliders to damageable targets.</summary>
    public sealed class CombatTargetRegistry
    {
        private readonly Dictionary<Collider, IDamageable> targets = new Dictionary<Collider, IDamageable>(64);
        /// <summary>Registers one generated hitbox.</summary>
        public void Register(Collider collider, IDamageable target) => targets[collider] = target;
        /// <summary>Removes an unloaded or disabled hitbox.</summary>
        public void Unregister(Collider collider) => targets.Remove(collider);
        /// <summary>Looks up a cached target without GetComponent during combat.</summary>
        public bool TryGet(Collider collider, out IDamageable target) => targets.TryGetValue(collider, out target);
    }
}
