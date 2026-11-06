using UnityEngine;
namespace Abyss.AI
{
    /// <summary>Biome-specific wildlife special behavior.</summary>
    public enum WildlifeSpecial { None, PoisonAmbush, BurrowArea, Heavy, Sonic, FloralAmbush }
    /// <summary>Authored species identity and combat statistics.</summary>
    [CreateAssetMenu(menuName = "Abyss/Wildlife", fileName = "Wildlife")]
    public sealed class WildlifeDefinitionSO : ScriptableObject
    {
        [Header("Species")]
        [SerializeField, Tooltip("Localized species name.")] private string nameKey;
        [SerializeField, Tooltip("Source biome."), Range(1, 5)] private int layer = 1;
        [SerializeField, Tooltip("Special attack and concealment behavior.")] private WildlifeSpecial special;
        [SerializeField, Tooltip("Maximum health."), Min(1f)] private float health = 60f;
        [SerializeField, Tooltip("Unmitigated attack damage."), Min(0f)] private float damage = 12f;
        [SerializeField, Tooltip("Chase speed in meters per second."), Min(0.1f)] private float speed = 3f;
        [Header("Batch 9")]
        [SerializeField, Tooltip("Flies: circles above its territory and dives to attack.")] private bool flying;
        [SerializeField, Tooltip("Spawned by the roaming director in its layer.")] private bool roams = true;
        [SerializeField, Tooltip("Relative roaming spawn weight."), Range(0f, 5f)] private float roamWeight = 1f;
        /// <summary>Flying behaviour.</summary>
        public bool Flying => flying;
        /// <summary>Whether the species roams.</summary>
        public bool Roams => roams;
        /// <summary>Roaming weight.</summary>
        public float RoamWeight => roamWeight;
        /// <summary>Localized species name.</summary>
        public string NameKey => nameKey;
        /// <summary>Native layer.</summary>
        public int Layer => layer;
        /// <summary>Special behavior.</summary>
        public WildlifeSpecial Special => special;
        /// <summary>Maximum creature health.</summary>
        public float Health => health;
        /// <summary>Incoming physical hit strength.</summary>
        public float Damage => damage;
        /// <summary>Chase speed.</summary>
        public float Speed => speed;
    }
}
