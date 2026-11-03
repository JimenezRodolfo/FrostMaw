using UnityEngine;

namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("World streaming")]
        [SerializeField, Tooltip("Vertical collision preload distance ahead and behind the explorer."), Min(25f)] private float streamPreloadDistance = 100f;
        [SerializeField, Tooltip("Extra retained distance to prevent repeated boundary loading."), Min(0f)] private float streamRetentionDistance = 50f;
        [SerializeField, Tooltip("Only segments this close (m) must be loaded before the explorer may move; farther preloads finish in the background."), Min(5f)] private float streamReadyDistance = 25f;
        [SerializeField, Tooltip("Height of each independently loaded world scene."), Min(25f)] private float worldSegmentHeight = 100f;
        [Header("Stream destination camera")]
        [SerializeField, Tooltip("Minimum usable orbit clearance before trying the opposite side after teleport."), Min(0.5f)] private float destinationCameraClearance = 1.2f;
        /// <summary>Minimum usable camera clearance at a streamed destination.</summary>
        public float DestinationCameraClearance => destinationCameraClearance;
        /// <summary>Vertical preload distance in meters.</summary>
        public float StreamPreloadDistance => streamPreloadDistance;
        /// <summary>Distance (m) within which segments must be loaded for the world to count as ready (never past the preload).</summary>
        public float StreamReadyDistance => Mathf.Min(streamReadyDistance, streamPreloadDistance);
        /// <summary>Additional unload hysteresis in meters.</summary>
        public float StreamRetentionDistance => streamRetentionDistance;
        /// <summary>Generated additive segment height in meters.</summary>
        public float WorldSegmentHeight => worldSegmentHeight;
    }
}

