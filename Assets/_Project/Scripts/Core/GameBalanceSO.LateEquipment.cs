using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Deep expedition armor")]
        [SerializeField, Tooltip("Default Crystal armor condition cap."), Min(1f)] private float crystalArmorDurability = 220f;
        [SerializeField, Tooltip("Default Light Hunter armor condition cap."), Min(1f)] private float hunterArmorDurability = 160f;
        /// <summary>Initial Tier 4 maximum durability.</summary>
        public float CrystalArmorDurability => crystalArmorDurability;
        /// <summary>Initial Tier 5 maximum durability.</summary>
        public float HunterArmorDurability => hunterArmorDurability;
    }
}
