using System;
using UnityEngine;

namespace Abyss.Core
{
    /// <summary>What broke when a finite resource ran out.</summary>
    public enum ResourceBreakKind { Rock, Wood, Plant }

    public sealed partial class GameEvents
    {
        /// <summary>Raised when a resource node or tree is used up and breaks apart.</summary>
        public event Action<Vector3, ResourceBreakKind> ResourceBroken;
        /// <summary>Raised on every successful axe hit on a tree.</summary>
        public event Action<Vector3> TreeChopped;
        /// <summary>Raised when the explorer uses a waystone (index into FastTravelNetwork).</summary>
        public event Action<int> FastTravelRequested;
        /// <summary>Raised when a waystone is discovered (its id).</summary>
        public event Action<string> WaystoneDiscovered;
        /// <summary>Asks the travel menu to open from a waystone.</summary>
        public void RaiseFastTravelRequested(int stone) => FastTravelRequested?.Invoke(stone);
        /// <summary>Publishes a discovered waystone.</summary>
        public void RaiseWaystoneDiscovered(string id) => WaystoneDiscovered?.Invoke(id);
        /// <summary>Publishes a broken resource.</summary>
        public void RaiseResourceBroken(Vector3 position, ResourceBreakKind kind) => ResourceBroken?.Invoke(position, kind);
        /// <summary>Publishes an axe hit.</summary>
        public void RaiseTreeChopped(Vector3 position) => TreeChopped?.Invoke(position);
    }
}
