using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Keeps a small resource ledger alive while disabling distant visuals and collision with the streaming window.</summary>
    public sealed class DepthResourceVisibility : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Persistent extraction charges and respawn clock.")] private ExtractableNode node;
        [SerializeField, Tooltip("Current explorer position.")] private Transform explorer;
        [SerializeField, Tooltip("Shared vertical streaming window.")] private GameBalanceSO balance;
        /// <summary>Wires the depth gate without per-frame component lookups.</summary>
        public void Configure(ExtractableNode resource, Transform player, GameBalanceSO tuning) { node = resource; explorer = player; balance = tuning; }
        private void Update() => node.SetWorldVisible(Mathf.Abs(explorer.position.y - transform.position.y) <= balance.StreamPreloadDistance + balance.StreamRetentionDistance);
    }
}
