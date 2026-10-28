using Abyss.Core;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Resource extraction requirements, yield and respawn policy.</summary>
    [CreateAssetMenu(menuName = "Abyss/Resource Node", fileName = "Node")]
    public sealed class ResourceNodeSO : ScriptableObject
    {
        [Header("Extraction")]
        [SerializeField, Tooltip("Localized interaction key.")] private string promptKey = "survival.mine";
        [SerializeField, Tooltip("Required capability, or None for gathering.")] private ToolKind requiredTool;
        [SerializeField, Tooltip("Minimum tool tier."), Range(0, 6)] private int minimumTier;
        [SerializeField, Tooltip("Item awarded per successful action.")] private ItemDataSO drop;
        [SerializeField, Tooltip("Quantity per successful action."), Min(1)] private int dropAmount = 1;
        [SerializeField, Tooltip("Successful actions before depletion."), Min(1)] private int charges = 10;
        [SerializeField, Tooltip("Seconds to replenish; zero means once per expedition."), Min(0f)] private float respawnSeconds;
        [SerializeField, Tooltip("Tool wear multiplier, including fragile crystal nodes."), Min(0f)] private float durabilityMultiplier = 1f;
        [SerializeField, Tooltip("Crystal node affected by cavern pickaxe wear.")] private bool crystal;
        [Header("Presentation")]
        [SerializeField, Tooltip("Floating walk-over pickup (creature drops) instead of an E interaction.")] private bool floatingDrop;
        [SerializeField, Tooltip("Drop rarity 0 common, 1 uncommon, 2 rare, 3 epic, 4 legendary (glow colour)."), Range(0, 4)] private int rarity;
        [SerializeField, Tooltip("How the node breaks when used up.")] private ResourceBreakKind breakKind;
        /// <summary>Whether cavern crystal wear applies to this node.</summary>
        public bool IsCrystal => crystal;
        /// <summary>Localized interaction prompt.</summary>
        public string PromptKey => promptKey;
        /// <summary>Required tool capability.</summary>
        public ToolKind RequiredTool => requiredTool;
        /// <summary>Minimum tier.</summary>
        public int MinimumTier => minimumTier;
        /// <summary>Yield item.</summary>
        public ItemDataSO Drop => drop;
        /// <summary>Yield amount.</summary>
        public int DropAmount => dropAmount;
        /// <summary>Initial extraction charges.</summary>
        public int Charges => charges;
        /// <summary>Respawn delay.</summary>
        public float RespawnSeconds => respawnSeconds;
        /// <summary>Tool wear multiplier.</summary>
        public float DurabilityMultiplier => durabilityMultiplier;
        /// <summary>Whether this node is a floating walk-over drop.</summary>
        public bool FloatingDrop => floatingDrop;
        /// <summary>Drop rarity tier (0..4).</summary>
        public int Rarity => rarity;
        /// <summary>Break effect kind.</summary>
        public ResourceBreakKind BreakKind => breakKind;
    }
}

