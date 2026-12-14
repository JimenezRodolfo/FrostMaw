using System;
using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>One Elder quest: unlock chain, a single objective and its rewards.</summary>
    [CreateAssetMenu(menuName = "Abyss/Quest", fileName = "Quest")]
    public sealed class QuestSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField, Tooltip("Stable save identifier.")] private string questId;
        [SerializeField, Tooltip("Localized title key.")] private string titleKey;
        [SerializeField, Tooltip("Localized briefing key (the Elder's words).")] private string descriptionKey;
        [SerializeField, Tooltip("Layer this quest belongs to (0 = Hub)."), Range(0, 6)] private int layer;
        [SerializeField, Tooltip("Main story quest (gold marker) or side quest.")] private bool main;
        [SerializeField, Tooltip("Planned play time in minutes (content budget).") , Min(1)] private int estimatedMinutes = 20;
        [Header("Unlock")]
        [SerializeField, Tooltip("Quests that must be completed first.")] private QuestSO[] prerequisites = Array.Empty<QuestSO>();
        [SerializeField, Tooltip("Explorer level required."), Range(1, 99)] private int requiredLevel = 1;
        [Header("Objective")]
        [SerializeField, Tooltip("What must be done.")] private QuestObjective objective;
        [SerializeField, Tooltip("Item id, species asset name or camp id; empty = any.")] private string targetId;
        [SerializeField, Tooltip("Count, coins or meters depending on the objective."), Min(1)] private int amount = 1;
        [Header("Rewards")]
        [SerializeField, Tooltip("Experience reward."), Min(0)] private int rewardExperience = 100;
        [SerializeField, Tooltip("Coin reward."), Min(0)] private int rewardCoins = 50;
        [SerializeField, Tooltip("Item rewards.")] private InventoryComponent.StarterStack[] rewardItems = Array.Empty<InventoryComponent.StarterStack>();
        /// <summary>Stable id.</summary>
        public string QuestId => questId;
        /// <summary>Title key.</summary>
        public string TitleKey => titleKey;
        /// <summary>Briefing key.</summary>
        public string DescriptionKey => descriptionKey;
        /// <summary>Owning layer.</summary>
        public int Layer => layer;
        /// <summary>Main story quest.</summary>
        public bool Main => main;
        /// <summary>Content budget minutes.</summary>
        public int EstimatedMinutes => estimatedMinutes;
        /// <summary>Number of prerequisites.</summary>
        public int PrerequisiteCount => prerequisites.Length;
        /// <summary>Reads one prerequisite.</summary>
        public QuestSO GetPrerequisite(int index) => prerequisites[index];
        /// <summary>Required level.</summary>
        public int RequiredLevel => requiredLevel;
        /// <summary>Objective kind.</summary>
        public QuestObjective Objective => objective;
        /// <summary>Objective target filter.</summary>
        public string TargetId => targetId;
        /// <summary>Objective amount.</summary>
        public int Amount => amount;
        /// <summary>Experience reward.</summary>
        public int RewardExperience => rewardExperience;
        /// <summary>Coin reward.</summary>
        public int RewardCoins => rewardCoins;
        /// <summary>Item rewards.</summary>
        public InventoryComponent.StarterStack[] RewardItems => rewardItems;
        /// <summary>Whether <paramref name="id"/> satisfies the target filter.</summary>
        public bool Matches(string id) => string.IsNullOrEmpty(targetId) || string.Equals(targetId, id, StringComparison.Ordinal);
    }
}
