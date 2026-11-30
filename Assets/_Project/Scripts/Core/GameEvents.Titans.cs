using System;
using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameEvents
    {
        /// <summary>A colossus noticed the player and roared (position).</summary>
        public event Action<Vector3> TitanAwakened;
        /// <summary>A colossus slam landed (point, radius), hit or miss.</summary>
        public event Action<Vector3, float> TitanSlammed;
        /// <summary>Publishes a colossus roar.</summary>
        public void RaiseTitanAwakened(Vector3 position) => TitanAwakened?.Invoke(position);
        /// <summary>Publishes a landed slam.</summary>
        public void RaiseTitanSlammed(Vector3 point, float radius) => TitanSlammed?.Invoke(point, radius);
    }
}
