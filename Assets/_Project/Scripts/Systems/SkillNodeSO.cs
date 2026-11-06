using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Stable branch ordering used by the shrine graph.</summary>
    public enum SkillBranch { Mountaineer, Survivor, SilentHunter }
    /// <summary>Stable effects for the fifteen GDD nodes; ordering is persisted indirectly through IDs.</summary>
    public enum SkillEffect
    {
        FrostLungs, ResinGrip, VerticalImpulse, RapidDescent, SecondWind,
        SlowMetabolism, SmithHands, FieldPharmacology, PreciseStrike, ScrapperMastery,
        CriticalImpact, TannedSkin, MuffledStep, CardiacSynchrony, AbyssExecutor
    }
    /// <summary>Authored cost, prerequisite and magnitude of one permanent skill.</summary>
    [CreateAssetMenu(menuName = "Abyss/Skill Node", fileName = "Skill")]
    public sealed class SkillNodeSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField, Tooltip("Stable save identifier.")] private string skillId;
        [SerializeField, Tooltip("Localized display title.")] private string nameKey;
        [SerializeField, Tooltip("Localized effect description.")] private string descriptionKey;
        [SerializeField, Tooltip("Graph column.")] private SkillBranch branch;
        [SerializeField, Tooltip("Graph row within the branch."), Range(0, 4)] private int rank;
        [Header("Unlock and effect")]
        [SerializeField, Tooltip("Required predecessor; null for a root.")] private SkillNodeSO prerequisite;
        [SerializeField, Tooltip("Resonance spent once on unlock."), Min(1)] private int cost = 1;
        [SerializeField, Tooltip("GDD effect implemented by the aggregate.")] private SkillEffect effect;
        [SerializeField, Tooltip("Fractional bonus or damage multiplier; ignored for pure toggles."), Range(0f, 5f)] private float magnitude;
        /// <summary>Stable persistent identity.</summary>
        public string SkillId => skillId;
        /// <summary>Localized node title.</summary>
        public string NameKey => nameKey;
        /// <summary>Localized node description.</summary>
        public string DescriptionKey => descriptionKey;
        /// <summary>Graph branch.</summary>
        public SkillBranch Branch => branch;
        /// <summary>Zero-based branch row.</summary>
        public int Rank => rank;
        /// <summary>Required earlier node or null.</summary>
        public SkillNodeSO Prerequisite => prerequisite;
        /// <summary>One-time Resonance price.</summary>
        public int Cost => cost;
        /// <summary>Implemented effect.</summary>
        public SkillEffect Effect => effect;
        /// <summary>Authored bonus magnitude.</summary>
        public float Magnitude => magnitude;
    }
}
