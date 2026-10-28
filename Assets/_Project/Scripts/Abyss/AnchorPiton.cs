using Abyss.Player;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Placed permanent rest point with a finite controlled descent tether.</summary>
    public sealed class AnchorPiton : MonoBehaviour
    {
        [Header("Anchor")]
        [SerializeField, Tooltip("Safe player feet location when attaching.")] private Vector3 restPosition;
        /// <summary>Initializes the placed anchor rest position.</summary>
        public void Configure(Vector3 position) => restPosition = position;
        /// <summary>Attaches the player to this piton's rest and descent support.</summary>
        public void Use(ThirdPersonClimbController player) { if (player != null) player.RestAt(restPosition); }
    }
}
