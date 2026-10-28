using Abyss.Core;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Food, drink or medicine effects consumed by survival gameplay.</summary>
    [CreateAssetMenu(menuName = "Abyss/Items/Consumable", fileName = "Consumable")]
    public sealed class ConsumableItemSO : ItemDataSO
    {
        [Header("Restoration")]
        [SerializeField, Tooltip("Health restored."), Min(0f)] private float healing;
        [SerializeField, Tooltip("Hunger restored."), Min(0f)] private float food;
        [SerializeField, Tooltip("Thirst restored."), Min(0f)] private float water;
        [SerializeField, Tooltip("Whether this consumable removes a condition.")] private bool curesStatus;
        [SerializeField, Tooltip("Condition removed by medicine.")] private SurvivalStatus curedStatus;
        /// <summary>Health restored.</summary>
        public float Healing => healing;
        /// <summary>Food restored.</summary>
        public float Food => food;
        /// <summary>Water restored.</summary>
        public float Water => water;
        /// <summary>Whether a condition is cured.</summary>
        public bool CuresStatus => curesStatus;
        /// <summary>Condition cured.</summary>
        public SurvivalStatus CuredStatus => curedStatus;
    }
}
