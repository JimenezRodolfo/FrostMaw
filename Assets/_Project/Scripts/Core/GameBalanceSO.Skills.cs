using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Skill traversal")]
        [SerializeField, Tooltip("Scaled seconds between Second Wind activations."), Min(1f)] private float secondWindCooldown = 300f;
        [SerializeField, Tooltip("Wall descent speed while holding sprint and down."), Min(0.1f)] private float rapidDescentSpeed = 6.5f;
        /// <summary>Second Wind cooldown in expedition seconds.</summary>
        public float SecondWindCooldown => secondWindCooldown;
        /// <summary>Controlled rapid wall-slide speed.</summary>
        public float RapidDescentSpeed => rapidDescentSpeed;
    }
}
