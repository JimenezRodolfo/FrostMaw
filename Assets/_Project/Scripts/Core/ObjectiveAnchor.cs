using UnityEngine;

namespace Abyss.Core
{
    /// <summary>Fixed named place for the objective compass (Elder, merchant, tailor...).</summary>
    public sealed class ObjectiveAnchor : MonoBehaviour, IObjectiveTarget
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Anchor id, e.g. npc_elder.")] private string anchorId;
        /// <summary>Wires the anchor id; called by BatchSceneBuilder.</summary>
        public void Configure(string id) => anchorId = id;
        /// <inheritdoc/>
        public string ObjectiveId => anchorId;
        /// <inheritdoc/>
        public bool ObjectiveOpen => isActiveAndEnabled;
        /// <inheritdoc/>
        public Vector3 ObjectivePosition => transform.position;
        private void OnEnable() => ObjectiveTargets.Register(this);
        private void OnDisable() => ObjectiveTargets.Unregister(this);
    }
}
