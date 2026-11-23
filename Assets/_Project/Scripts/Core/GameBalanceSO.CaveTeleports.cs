using System;
using UnityEngine;

namespace Abyss.Core
{
    /// <summary>Debug destinations on both sides of the way down from one layer.</summary>
    [Serializable]
    public struct CaveTeleport
    {
        [SerializeField, Tooltip("Standing point in front of the way down, on this layer.")] private Vector3 entrance;
        [SerializeField, Tooltip("Yaw that faces the way down (deg).")] private float entranceYaw;
        [SerializeField, Tooltip("Standing point where the way down arrives, on the next layer.")] private Vector3 exit;
        [SerializeField, Tooltip("Yaw that faces the next layer (deg).")] private float exitYaw;

        /// <summary>Creates the destinations of one way down.</summary>
        public CaveTeleport(Vector3 entrancePoint, float entranceFacing, Vector3 exitPoint, float exitFacing)
        { entrance = entrancePoint; entranceYaw = entranceFacing; exit = exitPoint; exitYaw = exitFacing; }

        /// <summary>Standing point in front of the way down.</summary>
        public Vector3 Entrance => entrance;
        /// <summary>Yaw that faces the way down.</summary>
        public float EntranceYaw => entranceYaw;
        /// <summary>Standing point on the next layer.</summary>
        public Vector3 Exit => exit;
        /// <summary>Yaw that faces the next layer.</summary>
        public float ExitYaw => exitYaw;
    }

    public sealed partial class GameBalanceSO
    {
        [Header("Debug - cave teleports")]
        [SerializeField, Tooltip("Generated from the world: the way down of layers 1 to 4, in order.")] private CaveTeleport[] caveTeleports = Array.Empty<CaveTeleport>();
        [SerializeField, Tooltip("Camera pitch after a cave teleport (deg)."), Range(-20f, 45f)] private float caveViewPitch = 8f;

        [SerializeField, Tooltip("Lowest speed multiplier of the console speed command."), Range(0.05f, 1f)] private float debugSpeedMin = 0.1f;
        [SerializeField, Tooltip("Highest speed multiplier of the console speed command."), Range(1f, 30f)] private float debugSpeedMax = 10f;

        [Header("World - sinkhole ropes")]
        [SerializeField, Tooltip("Speed of the pioneers' hauling ropes in the sinkholes (m/s)."), Range(2f, 40f)] private float haulingRopeSpeed = 14f;

        /// <summary>Speed of the hauling ropes in the sinkholes.</summary>
        public float HaulingRopeSpeed => haulingRopeSpeed;
        /// <summary>Lowest console speed multiplier.</summary>
        public float DebugSpeedMin => debugSpeedMin;
        /// <summary>Highest console speed multiplier.</summary>
        public float DebugSpeedMax => debugSpeedMax;
        /// <summary>Camera pitch after a cave teleport.</summary>
        public float CaveViewPitch => caveViewPitch;

        /// <summary>Stores the generated cave destinations; called by BatchSceneBuilder.</summary>
        public void SetCaveTeleports(CaveTeleport[] points) => caveTeleports = points ?? Array.Empty<CaveTeleport>();

        /// <summary>Returns the destination of a layer's way down (layer 1 is the first entry).</summary>
        public bool TryGetCaveTeleport(int layer, bool toExit, out Vector3 position, out float yaw)
        {
            int index = layer - 1;
            if (index < 0 || index >= caveTeleports.Length) { position = default; yaw = 0f; return false; }
            CaveTeleport point = caveTeleports[index];
            position = toExit ? point.Exit : point.Entrance;
            yaw = toExit ? point.ExitYaw : point.EntranceYaw;
            return true;
        }
    }
}
