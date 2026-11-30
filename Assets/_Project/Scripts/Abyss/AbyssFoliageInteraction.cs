using Abyss.Core;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Publishes the explorer's position so grass, ferns, flowers and other plants bend away as they pass
    /// (the Abyss/Prop shader reads it). One global vector per frame, zero allocations.</summary>
    public sealed class AbyssFoliageInteraction : MonoBehaviour
    {
        private static readonly int PlayerId = Shader.PropertyToID("_AbyssPlayer");
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Explorer whose body parts the plants.")] private Transform explorer;
        [SerializeField, Tooltip("Push radius tuning.")] private GameBalanceSO balance;

        /// <summary>Wires the explorer and the tuning.</summary>
        public void Configure(Transform target, GameBalanceSO tuning) { explorer = target; balance = tuning; }

        private void LateUpdate()
        {
            if (explorer == null || balance == null) return;
            Vector3 p = explorer.position;
            Shader.SetGlobalVector(PlayerId, new Vector4(p.x, p.y, p.z, balance.FoliagePushRadius));
        }

        private void OnDisable() => Shader.SetGlobalVector(PlayerId, Vector4.zero);
    }
}
