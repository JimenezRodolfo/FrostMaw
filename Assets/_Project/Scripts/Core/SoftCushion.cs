using System.Collections.Generic;
using UnityEngine;

namespace Abyss.Core
{
    /// <summary>What a soft landing is made of.</summary>
    public enum CushionKind { SnowDrift, Canopy, FlowerBed, SandPile }

    /// <summary>A soft volume that absorbs part of a fall (deep snow drifts, tree canopies). Lives on a trigger collider in
    /// the SoftLanding physics layer and registers itself while active, so the traversal can resolve it without GetComponent.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class SoftCushion : MonoBehaviour
    {
        private static readonly Dictionary<Collider, SoftCushion> Active = new Dictionary<Collider, SoftCushion>(256);
        [SerializeField, Tooltip("What the explorer falls into.")] private CushionKind kind;
        [SerializeField, Tooltip("Trigger volume.")] private Collider volume;

        /// <summary>What the explorer falls into.</summary>
        public CushionKind Kind => kind;

        /// <summary>Wires the generated cushion; called by BatchSceneBuilder.</summary>
        public void Configure(CushionKind value, Collider trigger) { kind = value; volume = trigger; }

        /// <summary>Resolves an overlapped collider to its active cushion (allocation-free).</summary>
        public static bool TryGet(Collider collider, out SoftCushion cushion) => Active.TryGetValue(collider, out cushion);

        private void OnEnable() { if (volume != null) Active[volume] = this; }
        private void OnDisable() { if (volume != null) Active.Remove(volume); }
    }
}
