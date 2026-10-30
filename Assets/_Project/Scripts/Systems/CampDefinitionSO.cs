using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Stable camp identity and world-space spawn/rope data survive segment unloading.</summary>
    [CreateAssetMenu(menuName = "Abyss/Camp", fileName = "Camp")]
    public sealed class CampDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField, Tooltip("Stable persistence ID.")] private string campId;
        [SerializeField, Tooltip("Localized display name.")] private string nameKey;
        [SerializeField, Tooltip("Owning biome."), Range(0, 6)] private int layerId;
        [Header("World placement")]
        [SerializeField, Tooltip("Fixed camp interaction origin.")] private Vector3 position;
        [SerializeField, Tooltip("Safe respawn point above loaded ground.")] private Vector3 spawnPosition;
        [SerializeField, Tooltip("Permanent rope top attachment.")] private Vector3 ropeTop;
        [SerializeField, Tooltip("Permanent rope lower attachment.")] private Vector3 ropeBottom;
        /// <summary>Stable save identity.</summary>
        public string CampId => campId;
        /// <summary>Localized name key.</summary>
        public string NameKey => nameKey;
        /// <summary>Owning biome identity.</summary>
        public int LayerId => layerId;
        /// <summary>Fixed camp origin.</summary>
        public Vector3 Position => position;
        /// <summary>Ground-safe respawn point.</summary>
        public Vector3 SpawnPosition => spawnPosition;
        /// <summary>Permanent rope upper endpoint.</summary>
        public Vector3 RopeTop => ropeTop;
        /// <summary>Permanent rope lower endpoint.</summary>
        public Vector3 RopeBottom => ropeBottom;
    }
}
