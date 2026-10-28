using System.Collections.Generic;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>World-space station permission for nearby crafting.</summary>
    public sealed class CraftingStationPoint : MonoBehaviour
    {
        [Header("Station")]
        [SerializeField, Tooltip("Station recipes permitted here.")] private CraftingStation station = CraftingStation.City;
        /// <summary>Station type granted within interaction range.</summary>
        public CraftingStation Station => station;
        /// <summary>Sets the generated station type.</summary>
        public void Configure(CraftingStation value) => station = value;

        // streamed camps load after the explorer: enabled stations register themselves instead of being found once at start
        private static readonly List<CraftingStationPoint> active = new List<CraftingStationPoint>(32);
        /// <summary>Number of enabled stations (camps only once founded).</summary>
        public static int ActiveCount => active.Count;
        /// <summary>Reads one enabled station.</summary>
        public static CraftingStationPoint GetActive(int index) => active[index];
        private void OnEnable() { if (!active.Contains(this)) active.Add(this); }
        private void OnDisable() => active.Remove(this);
    }
}
