using Abyss.Core;
using UnityEngine;
namespace Abyss.AI
{
    /// <summary>Colossus species: one giant per layer (1-5) with a telegraphed area slam.</summary>
    [CreateAssetMenu(menuName = "Abyss/Titan", fileName = "Titan")]
    public sealed class TitanDefinitionSO : ScriptableObject
    {
        [Header("Species")]
        [SerializeField, Tooltip("Generated model id (Models/Creatures/<id>.fbx).")] private string modelId;
        [SerializeField, Tooltip("Localized name.")] private string nameKey;
        [SerializeField, Tooltip("Native layer."), Range(1, 5)] private int layer = 1;
        [Header("Combat")]
        [SerializeField, Tooltip("Maximum health."), Min(1f)] private float health = 900f;
        [SerializeField, Tooltip("Unmitigated slam damage."), Min(0f)] private float damage = 40f;
        [SerializeField, Tooltip("Chase speed (m/s); 0 = rooted, only turns."), Min(0f)] private float speed = 2.6f;
        [SerializeField, Tooltip("Sight radius inside its arena (m)."), Min(1f)] private float detectRadius = 20f;
        [SerializeField, Tooltip("Distance at which it commits to a slam (m)."), Min(0.5f)] private float reach = 6f;
        [SerializeField, Tooltip("Slam area radius around the committed point (m)."), Min(0.5f)] private float slamRadius = 4.5f;
        [SerializeField, Tooltip("Telegraph time before the slam lands (s)."), Min(0.1f)] private float windup = 1.3f;
        [SerializeField, Tooltip("Vulnerable recovery after a slam (s)."), Min(0f)] private float recover = 1.8f;
        [SerializeField, Tooltip("Whether the slam applies a status.")] private bool appliesStatus;
        [SerializeField, Tooltip("Status applied by a landed slam.")] private SurvivalStatus status = SurvivalStatus.Bleeding;
        [SerializeField, Tooltip("Status duration (s)."), Min(0f)] private float statusSeconds = 6f;
        [Header("Body")]
        [SerializeField, Tooltip("Collision capsule radius (m)."), Min(0.2f)] private float capsuleRadius = 2f;
        [SerializeField, Tooltip("Collision capsule height (m)."), Min(0.5f)] private float capsuleHeight = 5f;
        [SerializeField, Tooltip("Uniform model scale (fits the 24 m shaft)."), Range(0.2f, 2f)] private float modelScale = 1f;
        [SerializeField, Tooltip("Model sunk below the floor (burrowers) (m)."), Min(0f)] private float modelSink;

        /// <summary>Generated model id.</summary>
        public string ModelId => modelId;
        /// <summary>Localized name key.</summary>
        public string NameKey => nameKey;
        /// <summary>Native layer.</summary>
        public int Layer => layer;
        /// <summary>Maximum health.</summary>
        public float Health => health;
        /// <summary>Slam damage.</summary>
        public float Damage => damage;
        /// <summary>Chase speed; 0 means rooted.</summary>
        public float Speed => speed;
        /// <summary>Sight radius.</summary>
        public float DetectRadius => detectRadius;
        /// <summary>Slam commit distance.</summary>
        public float Reach => reach;
        /// <summary>Slam area radius.</summary>
        public float SlamRadius => slamRadius;
        /// <summary>Telegraph duration.</summary>
        public float Windup => windup;
        /// <summary>Recovery duration.</summary>
        public float Recover => recover;
        /// <summary>Whether a landed slam applies <see cref="Status"/>.</summary>
        public bool AppliesStatus => appliesStatus;
        /// <summary>Status applied by a landed slam.</summary>
        public SurvivalStatus Status => status;
        /// <summary>Status duration.</summary>
        public float StatusSeconds => statusSeconds;
        /// <summary>Capsule radius.</summary>
        public float CapsuleRadius => capsuleRadius;
        /// <summary>Capsule height.</summary>
        public float CapsuleHeight => capsuleHeight;
        /// <summary>Uniform model scale.</summary>
        public float ModelScale => modelScale;
        /// <summary>Model sink depth.</summary>
        public float ModelSink => modelSink;
    }
}
