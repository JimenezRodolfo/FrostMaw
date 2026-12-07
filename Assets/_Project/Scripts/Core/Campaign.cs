using System;
using UnityEngine;
namespace Abyss.Core
{
    /// <summary>Difficulty chosen once when a new expedition starts.</summary>
    public enum Difficulty { Easy, Normal, Hard }

    /// <summary>Multipliers applied by gameplay systems for the chosen difficulty.</summary>
    [Serializable]
    public struct DifficultyProfile
    {
        /// <summary>Incoming damage multiplier for the explorer.</summary>
        [Tooltip("Incoming damage multiplier."), Range(0.2f, 3f)] public float damageTaken;
        /// <summary>Hunger and thirst drain multiplier.</summary>
        [Tooltip("Hunger and thirst drain multiplier."), Range(0.2f, 3f)] public float survivalDrain;
        /// <summary>Wildlife health multiplier.</summary>
        [Tooltip("Wildlife health multiplier."), Range(0.2f, 3f)] public float enemyHealth;
        /// <summary>Wildlife damage multiplier.</summary>
        [Tooltip("Wildlife damage multiplier."), Range(0.2f, 3f)] public float enemyDamage;
        /// <summary>Experience reward multiplier.</summary>
        [Tooltip("Experience reward multiplier."), Range(0.2f, 3f)] public float experience;
        /// <summary>Neutral profile.</summary>
        public static DifficultyProfile Neutral => new DifficultyProfile { damageTaken = 1f, survivalDrain = 1f, enemyHealth = 1f, enemyDamage = 1f, experience = 1f };
    }

    /// <summary>Read-only difficulty contract consumed by combat and survival systems through GameServices.</summary>
    public interface IDifficultySource
    {
        /// <summary>Chosen difficulty.</summary>
        Difficulty Difficulty { get; }
        /// <summary>Single-life mode: death ends the expedition and deletes its save.</summary>
        bool Extreme { get; }
        /// <summary>Active multipliers.</summary>
        DifficultyProfile Profile { get; }
    }

    /// <summary>Player look sensitivity option, read by the camera.</summary>
    /// <summary>Player volume settings (0..1) for systems outside the UI assembly.</summary>
    public interface IAudioVolumes
    {
        /// <summary>Effects volume.</summary>
        float EffectsVolume { get; }
        /// <summary>Ambience volume.</summary>
        float AmbienceVolume { get; }
    }
    public interface ILookSettings
    {
        /// <summary>Camera sensitivity multiplier.</summary>
        float Sensitivity { get; }
    }

    /// <summary>Plain data carried across one scene reload when the player starts a new expedition from a live session.</summary>
    public static class SessionLaunch
    {
        /// <summary>Whether a new expedition must begin when the scene boots.</summary>
        public static bool NewGamePending;
        /// <summary>Requested difficulty.</summary>
        public static Difficulty PendingDifficulty = Difficulty.Normal;
        /// <summary>Requested single-life mode.</summary>
        public static bool PendingExtreme;
        /// <summary>Whether the scene should open on the title screen after an Extreme run ended.</summary>
        public static bool ReturnToTitle;
        /// <summary>Whether the live scene has been played since it loaded (a new expedition must reload it first).</summary>
        public static bool SessionDirty;
    }

    /// <summary>Quest objective kinds tracked by the campaign.</summary>
    public enum QuestObjective { ReachDepth, ExtractRelic, SellRelics, GatherItem, KillCreature, FoundCamp, EarnCoins, CraftItem, DeliverItem, ReturnToHub, ReachPlace }

    /// <summary>Quest lifecycle as seen by the player.</summary>
    public enum QuestStatus { Locked, Available, Active, ReadyToTurnIn, Completed }

    public sealed partial class GameEvents
    {
        /// <summary>Raised when experience, level or points change.</summary>
        public event Action ProgressionChanged;
        /// <summary>Raised with the new level after a level-up.</summary>
        public event Action<int> LevelGained;
        /// <summary>Raised after any quest state change.</summary>
        public event Action QuestsChanged;
        /// <summary>Raised when a relic stack is sold: item id, units and coins.</summary>
        public event Action<string, int, int> RelicSold;
        /// <summary>Raised when a non-relic resource stack is sold: item id, units and coins.</summary>
        public event Action<string, int, int> ResourceSold;
        /// <summary>Raised when a creature dies: species asset name.</summary>
        public event Action<string> CreatureKilled;
        /// <summary>Raised when a camp is founded for the first time.</summary>
        public event Action<string> CampFounded;
        /// <summary>Raised when an item is gathered into the backpack: item id and amount.</summary>
        public event Action<string, int> ItemGathered;
        /// <summary>Raised when a crafted item is produced: item id.</summary>
        public event Action<string> ItemCrafted;
        /// <summary>Requests a tutorial pop-up by localization key (title key; body uses the same key + ".body").</summary>
        public event Action<string> TutorialRequested;
        /// <summary>Raised when a quest giver dialogue opens (Elder).</summary>
        public event Action QuestBoardRequested;
        /// <summary>Publishes a progression change.</summary>
        public void RaiseProgressionChanged() => ProgressionChanged?.Invoke();
        /// <summary>Publishes a level-up.</summary>
        public void RaiseLevelGained(int level) => LevelGained?.Invoke(level);
        /// <summary>Publishes a quest change.</summary>
        public void RaiseQuestsChanged() => QuestsChanged?.Invoke();
        /// <summary>Publishes a relic sale.</summary>
        public void RaiseRelicSold(string id, int units, int coins) => RelicSold?.Invoke(id, units, coins);
        /// <summary>Publishes a resource sale.</summary>
        public void RaiseResourceSold(string id, int units, int coins) => ResourceSold?.Invoke(id, units, coins);
        /// <summary>Publishes a creature death.</summary>
        public void RaiseCreatureKilled(string species) => CreatureKilled?.Invoke(species);
        /// <summary>Publishes a first camp foundation.</summary>
        public void RaiseCampFounded(string campId) => CampFounded?.Invoke(campId);
        /// <summary>Publishes a gathered stack.</summary>
        public void RaiseItemGathered(string id, int amount) => ItemGathered?.Invoke(id, amount);
        /// <summary>Publishes a crafted item.</summary>
        public void RaiseItemCrafted(string id) => ItemCrafted?.Invoke(id);
        /// <summary>Requests one tutorial pop-up.</summary>
        public void RaiseTutorialRequested(string key) => TutorialRequested?.Invoke(key);
        /// <summary>Requests the Elder quest board.</summary>
        public void RaiseQuestBoardRequested() => QuestBoardRequested?.Invoke();
    }
}
