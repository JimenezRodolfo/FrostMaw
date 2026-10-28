using Abyss.Core;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Durable weapon definition for crafting and future combat.</summary>
    [CreateAssetMenu(menuName = "Abyss/Items/Weapon", fileName = "Weapon")]
    public sealed class WeaponItemSO : ItemDataSO
    {
        [Header("Weapon")]
        [SerializeField, Tooltip("Base hit damage."), Min(0f)] private float damage = 15f;
        [SerializeField, Tooltip("Whether the weapon fires projectiles.")] private bool ranged;
        [SerializeField, Tooltip("Grip and attack animation set (spears thrust with both hands).")] private WeaponStance stance = WeaponStance.OneHanded;
        /// <summary>Unmodified hit damage.</summary>
        public float Damage => damage;
        /// <summary>Whether this weapon is ranged.</summary>
        public bool IsRanged => ranged;
        /// <summary>Grip and attack animation set.</summary>
        public WeaponStance Stance => stance;
    }
}
