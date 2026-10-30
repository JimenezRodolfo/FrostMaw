using System;
using Abyss.Core;
using Abyss.Player;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Catalog-ID item state independent of Unity object instance IDs.</summary>
    [Serializable]
    public struct ItemRecord
    {
        /// <summary>Stable item definition ID, empty for an unused slot.</summary>
        public string itemId;
        /// <summary>Number of units in this stack.</summary>
        public int amount;
        /// <summary>Remaining durability points.</summary>
        public float currentDurability;
        /// <summary>Instance cap including crafting bonuses.</summary>
        public float maximumDurability;
        /// <summary>Extraction origin for relic pricing.</summary>
        public float extractionDepth;
        /// <summary>Captures exact instance state.</summary>
        public static ItemRecord Capture(ItemInstance item) => item == null || item.IsEmpty ? default : new ItemRecord
        { itemId = item.Data.ItemId, amount = item.Amount, currentDurability = item.CurrentDurability, maximumDurability = item.MaximumDurability, extractionDepth = item.ExtractionDepth };
        /// <summary>Captures an occupied worn slot.</summary>
        public static ItemRecord Capture(ArmorInstance item) => item == null || item.IsEmpty ? default : new ItemRecord
        { itemId = item.Data.ItemId, amount = 1, currentDurability = item.CurrentDurability, maximumDurability = item.MaximumDurability };
        internal bool Decode(InventoryComponent catalog, ItemInstance target)
        {
            if (!float.IsFinite(currentDurability) || !float.IsFinite(maximumDurability) || !float.IsFinite(extractionDepth) || extractionDepth < 0f) return false;
            if (amount == 0 && string.IsNullOrEmpty(itemId) && currentDurability == 0f && maximumDurability == 0f && extractionDepth == 0f) { target.Clear(); return true; }
            ItemDataSO data = catalog.ResolveItem(itemId);
            if (data == null || amount <= 0 || amount > data.MaxStack || currentDurability < 0f || maximumDurability < currentDurability) return false;
            if (data.MaxDurability > 0f)
            {
                if (amount != 1 || maximumDurability <= 0f || maximumDurability > data.MaxDurability * catalog.MaximumSavedDurabilityMultiplier) return false;
            }
            else if (maximumDurability != 0f || currentDurability != 0f) return false;
            target.Initialize(data, amount, extractionDepth, data.MaxDurability > 0f ? maximumDurability / data.MaxDurability : 1f);
            target.SetDurability(currentDurability); return true;
        }
    }
    /// <summary>Plain timed survival condition, indexed by SurvivalStatus in the versioned schema.</summary>
    [Serializable]
    public struct StatusRecord
    {
        /// <summary>Remaining scaled seconds.</summary>
        public float seconds;
        /// <summary>Normalized condition severity.</summary>
        public float severity;
    }
    /// <summary>Persistent founded flag and lossless camp stash.</summary>
    [Serializable]
    public sealed class CampRecord
    {
        /// <summary>Stable camp definition ID.</summary>
        public string campId;
        /// <summary>Whether the camp and its permanent rope are unlocked.</summary>
        public bool founded;
        /// <summary>Fixed-size stash contents.</summary>
        public ItemRecord[] stash;
    }
    /// <summary>Recoverable backpack preserved outside streamed scene lifetimes.</summary>
    [Serializable]
    public sealed class LootBagRecord
    {
        /// <summary>World position at death.</summary>
        public Vector3 position;
        /// <summary>Exact dropped inventory slot states.</summary>
        public ItemRecord[] items;
    }
    /// <summary>One quest's persistent state.</summary>
    [Serializable]
    public sealed class QuestRecord
    {
        /// <summary>Stable quest id.</summary>
        public string questId;
        /// <summary>QuestStatus as int.</summary>
        public int status;
        /// <summary>Objective progress.</summary>
        public int progress;
    }
    /// <summary>Batch 9 campaign: difficulty, experience, quests and onboarding flags. Absent in older saves (defaults apply).</summary>
    [Serializable]
    public sealed class CampaignRecord
    {
        /// <summary>Difficulty as int (Easy, Normal, Hard).</summary>
        public int difficulty = 1;
        /// <summary>Single-life mode.</summary>
        public bool extreme;
        /// <summary>Explorer level.</summary>
        public int level = 1;
        /// <summary>Experience inside the current level.</summary>
        public int experience;
        /// <summary>Quest states.</summary>
        public QuestRecord[] quests = Array.Empty<QuestRecord>();
        /// <summary>Tutorial pop-ups already shown.</summary>
        public string[] tutorials = Array.Empty<string>();
        /// <summary>Relic types that already granted first-extraction experience.</summary>
        public string[] rewardedRelics = Array.Empty<string>();
        /// <summary>Whether the narrative intro and tutorial start already ran.</summary>
        public bool introDone;
        /// <summary>Whether the Hub tour has been completed.</summary>
        public bool hubTourDone;
        /// <summary>Quest the explorer chose to follow in the quest log (empty: the default main quest).</summary>
        public string trackedQuestId = string.Empty;
    }
    /// <summary>Versioned plain JSON payload; future progression fields are retained without gameplay ownership.</summary>
    [Serializable]
    public sealed class ExpeditionSaveData
    {
        /// <summary>Schema version; zero is the initial compatible migration input.</summary>
        public int saveVersion = 1;
        /// <summary>Backpack slot states.</summary>
        public ItemRecord[] backpack;
        /// <summary>Selected backpack tool index, or -1.</summary>
        public int selectedTool = -1;
        /// <summary>Selected weapon slot, independent of the mining tool.</summary>
        public int selectedWeapon = -1;
        /// <summary>Optional combat selection revision; zero identifies pre-combat version-one saves.</summary>
        public int combatDataVersion;
        /// <summary>Worn states in EquipmentSlot order.</summary>
        public ItemRecord[] equipment;
        /// <summary>All fixed camps and their stash states.</summary>
        public CampRecord[] camps;
        /// <summary>Unrecovered death backpacks.</summary>
        public LootBagRecord[] bags;
        /// <summary>Last founded respawn camp.</summary>
        public string lastCampId;
        /// <summary>Deepest reached depth.</summary>
        public float deepestDepth;
        /// <summary>Actual current player position.</summary>
        public Vector3 position;
        /// <summary>Saved health points.</summary>
        public float health;
        /// <summary>Saved hunger reserve.</summary>
        public float hunger;
        /// <summary>Saved hydration reserve.</summary>
        public float thirst;
        /// <summary>Saved stamina reserve.</summary>
        public float stamina;
        /// <summary>Timed survival conditions.</summary>
        public StatusRecord[] statuses;
        /// <summary>Discovered fast travel waystone ids (null in older saves: only the village stone).</summary>
        public string[] waystones;
        /// <summary>Accumulated cold illness.</summary>
        public float hypothermia;
        /// <summary>Accumulated heat illness.</summary>
        public float heatStroke;
        /// <summary>Existing runtime skill modifiers until the skill tree supplies stable node IDs.</summary>
        public PlayerStatsModifier.Contribution skillModifiers;
        /// <summary>Reserved persistent skill node IDs.</summary>
        public string[] unlockedSkillIds = Array.Empty<string>();
        /// <summary>Spendable city currency.</summary>
        public int coins;
        /// <summary>Unspent resonance points.</summary>
        public int resonancePoints;
        /// <summary>Persistent sold-relic identity ledger.</summary>
        public string[] soldRelicIds = Array.Empty<string>();
        /// <summary>Relic definitions that already awarded their first-extraction resonance.</summary>
        public string[] extractedRelicIds = Array.Empty<string>();
        /// <summary>Training supply chest is one-shot across reloads.</summary>
        public bool trainingChestOpened;
        /// <summary>Remaining expedition-time Second Wind cooldown; absent older fields default to zero.</summary>
        public float secondWindRemaining;
        /// <summary>Fractional or undelivered material recovery credits.</summary>
        public SkillMaterialCredit[] scrapCredits = Array.Empty<SkillMaterialCredit>();
        /// <summary>Batch 9 campaign state; null in older saves.</summary>
        public CampaignRecord campaign;
    }
}


