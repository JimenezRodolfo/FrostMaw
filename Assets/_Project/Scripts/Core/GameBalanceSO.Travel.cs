using UnityEngine;

namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Fast travel and quest places")]
        [SerializeField, Tooltip("Food (hunger points) eaten from the backpack for every layer climbed by fast travel. Going down is free."), Range(0f, 200f)] private float travelFoodPerLayer = 40f;
        [SerializeField, Tooltip("Distance at which a waystone can be used (m)."), Range(1f, 10f)] private float waystoneUseRadius = 3.2f;
        [SerializeField, Tooltip("Distance at which a waystone is discovered on foot (m)."), Range(2f, 40f)] private float waystoneDiscoverRadius = 14f;
        [SerializeField, Tooltip("Distance that counts as reaching a quest place, e.g. the way down to the next layer (m)."), Range(2f, 60f)] private float placeReachRadius = 18f;
        [SerializeField, Tooltip("Fade to and from black while travelling (s)."), Range(0.1f, 3f)] private float travelFadeSeconds = 0.6f;
        [SerializeField, Tooltip("Compass size while the objective diamond is shown (V)."), Range(1f, 2.5f)] private float compassFocusScale = 1.6f;
        [SerializeField, Tooltip("Compass grow and shrink speed (1/s)."), Range(1f, 20f)] private float compassFocusSpeed = 7f;
        [SerializeField, Tooltip("Frames per second of the tutorial cards' action clips."), Range(2f, 24f)] private float tutorialClipFps = 8f;

        /// <summary>Hunger points of food eaten per layer climbed by fast travel.</summary>
        public float TravelFoodPerLayer => travelFoodPerLayer;
        /// <summary>Waystone use distance (m).</summary>
        public float WaystoneUseRadius => waystoneUseRadius;
        /// <summary>Waystone discovery distance (m).</summary>
        public float WaystoneDiscoverRadius => waystoneDiscoverRadius;
        /// <summary>Quest place arrival distance (m).</summary>
        public float PlaceReachRadius => placeReachRadius;
        /// <summary>Travel fade duration (s).</summary>
        public float TravelFadeSeconds => travelFadeSeconds;
        /// <summary>Compass scale while the objective is shown.</summary>
        public float CompassFocusScale => compassFocusScale;
        /// <summary>Compass scale speed (1/s).</summary>
        public float CompassFocusSpeed => compassFocusSpeed;
        /// <summary>Tutorial clip frame rate.</summary>
        public float TutorialClipFps => tutorialClipFps;
    }
}
