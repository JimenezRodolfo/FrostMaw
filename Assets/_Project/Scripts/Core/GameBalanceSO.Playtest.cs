using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Playtest fixes - quests")]
        [SerializeField, Tooltip("Horizontal distance from the Elder (or the village camp) that counts as being back in the village (m)."), Range(5f, 150f)] private float homeReachRadius = 45f;
        [SerializeField, Tooltip("Height difference from the Elder that still counts as the village (m): the cliffs below it do not."), Range(2f, 60f)] private float homeReachHeight = 14f;
        [Header("Playtest fixes - travel")]
        [SerializeField, Tooltip("Hunger points that fast travel never eats: climbing by waystone pays from the hunger meter above this, then from carried food."), Range(0f, 80f)] private float travelHungerReserve = 15f;

        /// <summary>Horizontal radius of the village for return-home quests.</summary>
        public float HomeReachRadius => homeReachRadius;
        /// <summary>Height band of the village for return-home quests.</summary>
        public float HomeReachHeight => homeReachHeight;
        /// <summary>Hunger kept untouched by waystone travel.</summary>
        public float TravelHungerReserve => travelHungerReserve;
    }
}
