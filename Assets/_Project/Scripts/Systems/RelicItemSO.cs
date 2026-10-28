using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Depth-scaled relic value; instance depth is preserved through inventory moves.</summary>
    [CreateAssetMenu(menuName = "Abyss/Items/Relic", fileName = "Relic")]
    public sealed class RelicItemSO : ItemDataSO
    {
        [Header("Relic value")]
        [SerializeField, Tooltip("Base sale value."), Min(0f)] private float baseValue = 25f;
        [SerializeField, Tooltip("Additional base-value fraction per meter extracted."), Min(0f)] private float valuePerMeter = 0.002f;
        /// <summary>Returns sale value at extraction depth.</summary>
        public float GetValue(float depth) => baseValue * (1f + Mathf.Max(0f, depth) * valuePerMeter);
    }
}
