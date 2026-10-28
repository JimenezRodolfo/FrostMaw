using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Durable extraction tool definition.</summary>
    [CreateAssetMenu(menuName = "Abyss/Items/Tool", fileName = "Tool")]
    public sealed class ToolItemSO : ItemDataSO
    {
        [Header("Tool")]
        [SerializeField, Tooltip("Extraction capability.")] private ToolKind toolKind = ToolKind.Pickaxe;
        [SerializeField, Tooltip("Minimum resource tier supported."), Range(0, 6)] private int tier;
        /// <summary>Supported extraction capability.</summary>
        public ToolKind Kind => toolKind;
        /// <summary>Supported resource tier.</summary>
        public int Tier => tier;
    }
}
