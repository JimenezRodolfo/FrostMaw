using System;
using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Owns difficulty, explorer experience and levels (Resonance source), Elder quests and onboarding flags.</summary>
    [DefaultExecutionOrder(-10), DisallowMultipleComponent]
    public sealed class CampaignController : MonoBehaviour, IDifficultySource
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Experience, difficulty and trade tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Wallet and Resonance.")] private EconomyComponent economy;
        [SerializeField, Tooltip("Backpack for deliveries and item rewards.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Camps and depth.")] private ExpeditionController expedition;
        [SerializeField, Tooltip("All Elder quests in board order.")] private QuestSO[] quests = Array.Empty<QuestSO>();
        [Header("Tuning")]
        [SerializeField, Tooltip("Hub top (m): above this depth the explorer counts as home."), Min(0f)] private float hubDepth = 50f;
        [SerializeField, Tooltip("Seconds between depth objective checks."), Range(0.1f, 2f)] private float pollInterval = 0.5f;

        private readonly HashSet<string> tutorials = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> rewardedRelics = new HashSet<string>(StringComparer.Ordinal);
        private QuestStatus[] status;
        private int[] progress;
        private GameEvents events;
        private GameServices services;
        private float nextPoll;
        private string trackedId = string.Empty;
        /// <summary>Objective anchor id of the Elder, the heart of the village.</summary>
        public const string HomeAnchorId = "npc_elder";

        /// <summary>Chosen difficulty.</summary>
        public Difficulty Difficulty { get; private set; } = Difficulty.Normal;
        /// <summary>Single-life mode.</summary>
        public bool Extreme { get; private set; }
        /// <summary>Active multipliers.</summary>
        public DifficultyProfile Profile => balance != null ? balance.GetDifficulty(Difficulty) : DifficultyProfile.Neutral;
        /// <summary>Explorer level.</summary>
        public int Level { get; private set; } = 1;
        /// <summary>Experience inside the current level.</summary>
        public int Experience { get; private set; }
        /// <summary>Experience needed for the next level (0 at max level).</summary>
        public int ExperienceToNext => Level >= balance.MaxLevel ? 0 : balance.ExperienceForLevel(Level);
        /// <summary>Whether the narrative intro already ran for this expedition.</summary>
        public bool IntroDone { get; set; }
        /// <summary>Whether the Hub tour was completed.</summary>
        public bool HubTourDone { get; set; }
        /// <summary>Number of quests.</summary>
        public int QuestCount => quests.Length;
        /// <summary>Reads a quest definition.</summary>
        public QuestSO GetQuest(int index) => quests[index];
        /// <summary>Reads a quest state.</summary>
        public QuestStatus GetStatus(int index) => status[index];
        /// <summary>Reads objective progress.</summary>
        public int GetProgress(int index)
        {
            QuestSO quest = quests[index];
            if (quest.Objective == QuestObjective.DeliverItem) return Mathf.Min(DeliverCount(quest), quest.Amount);
            if (quest.Objective == QuestObjective.GatherItem) return Mathf.Max(progress[index], Mathf.Min(DeliverCount(quest), quest.Amount)); // what is already in the pack counts
            return progress[index];
        }

        /// <summary>Wires the generated campaign before Awake.</summary>
        public void Configure(GameBalanceSO tuning, EconomyComponent wallet, InventoryComponent backpack, ExpeditionController session, QuestSO[] board)
        { balance = tuning; economy = wallet; inventory = backpack; expedition = session; quests = board ?? Array.Empty<QuestSO>(); }

        private void Awake()
        {
            if (balance == null || economy == null || inventory == null || expedition == null) { enabled = false; return; }
            events = GameBootstrap.Instance.Events; services = GameBootstrap.Instance.Services;
            status = new QuestStatus[quests.Length]; progress = new int[quests.Length];
            services.Register(this); services.Register<IDifficultySource>(this);
            RefreshAvailability(false);
        }
        private void OnDestroy() { services?.Unregister(this); services?.Unregister<IDifficultySource>(this); }
        private void OnEnable()
        {
            if (events == null) return;
            events.RelicExtracted += OnRelicExtracted; events.RelicSold += OnRelicSold; events.ResourceSold += OnResourceSold;
            events.CreatureKilled += OnKilled; events.CampFounded += OnCamp; events.ItemGathered += OnGathered; events.ItemCrafted += OnCrafted;
            events.InventoryChanged += OnInventory; events.PlayerDied += OnDeath;
        }
        private void OnDisable()
        {
            if (events == null) return;
            events.RelicExtracted -= OnRelicExtracted; events.RelicSold -= OnRelicSold; events.ResourceSold -= OnResourceSold;
            events.CreatureKilled -= OnKilled; events.CampFounded -= OnCamp; events.ItemGathered -= OnGathered; events.ItemCrafted -= OnCrafted;
            events.InventoryChanged -= OnInventory; events.PlayerDied -= OnDeath;
        }
        private void OnDeath() { if (Extreme) expedition.DeleteSave(); } // single life: the expedition is gone at once

        // ------------------------------------------------------------------ new expedition
        /// <summary>Resets the campaign for a new expedition with a fixed difficulty.</summary>
        public void BeginNew(Difficulty difficulty, bool extreme)
        {
            Difficulty = difficulty; Extreme = extreme; Level = 1; Experience = 0; IntroDone = false; HubTourDone = false; trackedId = string.Empty;
            tutorials.Clear(); rewardedRelics.Clear();
            for (int i = 0; i < quests.Length; i++) { status[i] = QuestStatus.Locked; progress[i] = 0; }
            RefreshAvailability(false);
            for (int i = 0; i < quests.Length; i++) if (quests[i].Layer == 0 && quests[i].Main && status[i] == QuestStatus.Available) { Accept(i); break; } // the way home is the first task
            events.RaiseProgressionChanged(); events.RaiseQuestsChanged();
        }

        // ------------------------------------------------------------------ experience
        /// <summary>Adds experience (difficulty-scaled) and grants Resonance for every level gained.</summary>
        public void AddExperience(int amount)
        {
            if (amount <= 0 || Level >= balance.MaxLevel) return;
            long total = (long)Experience + Mathf.Max(1, Mathf.RoundToInt(amount * Profile.experience));
            while (Level < balance.MaxLevel && total >= balance.ExperienceForLevel(Level))
            {
                total -= balance.ExperienceForLevel(Level); Level++;
                economy.GrantResonance(balance.ResonanceForLevel(Level));
                events.RaiseLevelGained(Level); events.RaiseNotification("progress.level_up");
                RefreshAvailability(true);
            }
            Experience = Level >= balance.MaxLevel ? 0 : (int)total;
            events.RaiseProgressionChanged();
        }
        private int RelicWeight(string id) => inventory.ResolveItem(id) is RelicItemSO relic ? Mathf.Max(1, Mathf.RoundToInt(relic.GetValue(0f) / 25f)) : 0;
        private void OnRelicExtracted(string id)
        {
            int weight = RelicWeight(id); if (weight <= 0) return;
            AddExperience((rewardedRelics.Add(id) ? balance.FirstRelicExperience : balance.RelicExtractExperience) * weight);
            Advance(QuestObjective.ExtractRelic, id, 1);
        }
        private void OnRelicSold(string id, int units, int coins)
        { AddExperience(Mathf.RoundToInt(coins * balance.SaleExperiencePerCoin)); Advance(QuestObjective.SellRelics, id, units); Advance(QuestObjective.EarnCoins, id, coins); }
        private void OnResourceSold(string id, int units, int coins) => Advance(QuestObjective.EarnCoins, id, coins);
        private void OnKilled(string species) => Advance(QuestObjective.KillCreature, species, 1);
        private void OnCamp(string camp) => Advance(QuestObjective.FoundCamp, camp, 1);
        private void OnGathered(string id, int amount) => Advance(QuestObjective.GatherItem, id, amount);
        private void OnCrafted(string id) => Advance(QuestObjective.CraftItem, id, 1);
        private void OnInventory()
        {
            bool changed = false;
            for (int i = 0; i < quests.Length; i++)
            {
                if (quests[i].Objective == QuestObjective.GatherItem && status[i] == QuestStatus.Active && DeliverCount(quests[i]) >= quests[i].Amount)
                { progress[i] = quests[i].Amount; status[i] = QuestStatus.ReadyToTurnIn; changed = true; events.RaiseNotification("quest.ready"); continue; }
                if (quests[i].Objective != QuestObjective.DeliverItem || (status[i] != QuestStatus.Active && status[i] != QuestStatus.ReadyToTurnIn)) continue;
                QuestStatus next = DeliverCount(quests[i]) >= quests[i].Amount ? QuestStatus.ReadyToTurnIn : QuestStatus.Active;
                if (next != status[i]) { status[i] = next; changed = true; if (next == QuestStatus.ReadyToTurnIn) events.RaiseNotification("quest.ready"); }
            }
            if (changed) events.RaiseQuestsChanged();
        }
        private int DeliverCount(QuestSO quest) { ItemDataSO item = inventory.ResolveItem(quest.TargetId); return item != null ? inventory.Count(item) : 0; }

        // ------------------------------------------------------------------ quests
        private void Update()
        {
            if (Time.time < nextPoll) return; nextPoll = Time.time + pollInterval;
            Vector3 at = inventory.transform.position; float depth = -at.y; bool changed = false;
            for (int i = 0; i < quests.Length; i++)
            {
                if (status[i] != QuestStatus.Active) continue;
                QuestObjective kind = quests[i].Objective;
                if (kind == QuestObjective.ReachDepth && depth >= quests[i].Amount) { progress[i] = quests[i].Amount; status[i] = QuestStatus.ReadyToTurnIn; changed = true; }
                else if (kind == QuestObjective.ReturnToHub && depth <= hubDepth && AtHome(at)) { progress[i] = 1; status[i] = QuestStatus.ReadyToTurnIn; changed = true; }
                else if (kind == QuestObjective.ReachPlace && Reached(quests[i].TargetId)) { progress[i] = 1; status[i] = QuestStatus.ReadyToTurnIn; changed = true; }
            }
            if (changed) { events.RaiseNotification("quest.ready"); events.RaiseQuestsChanged(); }
        }
        // home is the village around the Elder (the village camp while the Elder is not streamed in), not just any spot above the hub depth
        private bool AtHome(Vector3 at)
        {
            Vector3 home;
            if (!ObjectiveTargets.TryNearest(HomeAnchorId, at, out home))
            {
                CampDefinitionSO village = expedition.CampCount > 0 ? expedition.GetCamp(0) : null;
                if (village == null) return false;
                home = village.Position;
            }
            float dx = at.x - home.x, dz = at.z - home.z, radius = balance.HomeReachRadius;
            return dx * dx + dz * dz <= radius * radius && Mathf.Abs(at.y - home.y) <= balance.HomeReachHeight;
        }
        // quest places are ObjectiveAnchors (the ways down between layers, waystones): reaching one is enough
        private bool Reached(string place)
        {
            Vector3 at = inventory.transform.position;
            if (!ObjectiveTargets.TryNearest(place, at, out Vector3 target)) return false;
            float radius = balance.PlaceReachRadius; return (target - at).sqrMagnitude <= radius * radius;
        }
        private void Advance(QuestObjective kind, string id, int amount)
        {
            bool changed = false;
            for (int i = 0; i < quests.Length; i++)
            {
                if (status[i] != QuestStatus.Active || quests[i].Objective != kind || !quests[i].Matches(id)) continue;
                progress[i] = Mathf.Min(quests[i].Amount, progress[i] + amount); changed = true;
                if (progress[i] >= quests[i].Amount) { status[i] = QuestStatus.ReadyToTurnIn; events.RaiseNotification("quest.ready"); }
            }
            if (changed) events.RaiseQuestsChanged();
        }
        /// <summary>Accepts an available quest; already-met camp objectives become ready at once.</summary>
        public bool Accept(int index)
        {
            if ((uint)index >= quests.Length || status[index] != QuestStatus.Available) return false;
            status[index] = QuestStatus.Active; progress[index] = 0; QuestSO quest = quests[index];
            if (quest.Objective == QuestObjective.FoundCamp && !string.IsNullOrEmpty(quest.TargetId) && expedition.IsCampFounded(quest.TargetId)) { progress[index] = 1; status[index] = QuestStatus.ReadyToTurnIn; }
            if (quest.Objective == QuestObjective.DeliverItem && DeliverCount(quest) >= quest.Amount) status[index] = QuestStatus.ReadyToTurnIn;
            if (quest.Objective == QuestObjective.GatherItem)
            { progress[index] = Mathf.Min(quest.Amount, DeliverCount(quest)); if (progress[index] >= quest.Amount) status[index] = QuestStatus.ReadyToTurnIn; }
            events.RaiseNotification("quest.accepted"); events.RaiseQuestsChanged(); return true;
        }
        /// <summary>Hands in a ready quest: removes delivered items, grants rewards and unlocks follow-ups.</summary>
        public bool TurnIn(int index)
        {
            if ((uint)index >= quests.Length || status[index] != QuestStatus.ReadyToTurnIn) return false;
            QuestSO quest = quests[index];
            if (quest.Objective == QuestObjective.DeliverItem)
            {
                ItemDataSO item = inventory.ResolveItem(quest.TargetId);
                if (item == null || !inventory.TryRemove(item, quest.Amount)) { status[index] = QuestStatus.Active; events.RaiseQuestsChanged(); return false; }
            }
            if (quest.RewardItems.Length > 0 && !inventory.TryAddBundle(quest.RewardItems)) { events.RaiseNotification("inventory.full"); return false; }
            status[index] = QuestStatus.Completed;
            economy.GrantCoins(quest.RewardCoins); AddExperience(quest.RewardExperience);
            RefreshAvailability(true); events.RaiseNotification("quest.completed"); events.RaiseQuestsChanged(); return true;
        }
        private void RefreshAvailability(bool notify)
        {
            bool unlocked = false;
            for (int i = 0; i < quests.Length; i++)
            {
                if (status[i] != QuestStatus.Locked || Level < quests[i].RequiredLevel) continue;
                bool ready = true;
                for (int p = 0; p < quests[i].PrerequisiteCount && ready; p++) { int pre = IndexOf(quests[i].GetPrerequisite(p)); ready = pre >= 0 && status[pre] == QuestStatus.Completed; }
                if (ready) { status[i] = QuestStatus.Available; unlocked = true; }
            }
            if (unlocked && notify) events.RaiseNotification("quest.new_available");
        }
        private int IndexOf(QuestSO quest) { for (int i = 0; i < quests.Length; i++) if (quests[i] == quest) return i; return -1; }
        /// <summary>Follows a quest chosen in the quest log (active or ready); false when it cannot be followed.</summary>
        public bool Track(int index)
        {
            if ((uint)index >= quests.Length || (status[index] != QuestStatus.Active && status[index] != QuestStatus.ReadyToTurnIn)) return false;
            trackedId = quests[index].QuestId; events.RaiseQuestsChanged(); return true;
        }
        /// <summary>Whether the quest is the one chosen in the quest log.</summary>
        public bool IsTracked(int index) => (uint)index < quests.Length && !string.IsNullOrEmpty(trackedId) && quests[index].QuestId == trackedId;
        /// <summary>The quest chosen in the quest log while it is open, else the first active main quest, else the first active quest, else -1.</summary>
        public int TrackedQuest()
        {
            if (!string.IsNullOrEmpty(trackedId))
                for (int i = 0; i < quests.Length; i++)
                    if (quests[i].QuestId == trackedId && (status[i] == QuestStatus.Active || status[i] == QuestStatus.ReadyToTurnIn)) return i;
            int fallback = -1;
            for (int i = 0; i < quests.Length; i++)
            {
                if (status[i] != QuestStatus.Active && status[i] != QuestStatus.ReadyToTurnIn) continue;
                if (quests[i].Main) return i; if (fallback < 0) fallback = i;
            }
            return fallback;
        }
        /// <summary>Whether any quest can be accepted or handed in (Elder marker).</summary>
        public bool HasElderBusiness { get { for (int i = 0; i < quests.Length; i++) if (status[i] == QuestStatus.Available || status[i] == QuestStatus.ReadyToTurnIn) return true; return false; } }

        // ------------------------------------------------------------------ onboarding flags
        /// <summary>Whether a tutorial pop-up was already shown.</summary>
        public bool HasSeenTutorial(string key) => tutorials.Contains(key);
        /// <summary>Records a shown tutorial pop-up.</summary>
        public bool MarkTutorial(string key) => tutorials.Add(key);

        // ------------------------------------------------------------------ persistence
        /// <summary>Copies campaign state into a plain record.</summary>
        public CampaignRecord Capture()
        {
            CampaignRecord record = new CampaignRecord { difficulty = (int)Difficulty, extreme = Extreme, level = Level, experience = Experience, introDone = IntroDone, hubTourDone = HubTourDone, trackedQuestId = trackedId };
            record.quests = new QuestRecord[quests.Length];
            for (int i = 0; i < quests.Length; i++) record.quests[i] = new QuestRecord { questId = quests[i].QuestId, status = (int)status[i], progress = progress[i] };
            record.tutorials = new string[tutorials.Count]; tutorials.CopyTo(record.tutorials);
            record.rewardedRelics = new string[rewardedRelics.Count]; rewardedRelics.CopyTo(record.rewardedRelics);
            return record;
        }
        /// <summary>Restores a record; null (pre-Batch 9 saves) keeps a Normal campaign with the intro already done.</summary>
        public void Restore(CampaignRecord record)
        {
            if (record == null) record = new CampaignRecord { introDone = true, hubTourDone = true };
            Difficulty = (Difficulty)Mathf.Clamp(record.difficulty, 0, 2); Extreme = record.extreme;
            Level = Mathf.Clamp(record.level, 1, balance.MaxLevel); Experience = Mathf.Max(0, record.experience);
            IntroDone = record.introDone; HubTourDone = record.hubTourDone; trackedId = record.trackedQuestId ?? string.Empty;
            tutorials.Clear(); if (record.tutorials != null) for (int i = 0; i < record.tutorials.Length; i++) if (!string.IsNullOrEmpty(record.tutorials[i])) tutorials.Add(record.tutorials[i]);
            rewardedRelics.Clear(); if (record.rewardedRelics != null) for (int i = 0; i < record.rewardedRelics.Length; i++) if (!string.IsNullOrEmpty(record.rewardedRelics[i])) rewardedRelics.Add(record.rewardedRelics[i]);
            for (int i = 0; i < quests.Length; i++) { status[i] = QuestStatus.Locked; progress[i] = 0; }
            if (record.quests != null)
                for (int r = 0; r < record.quests.Length; r++)
                {
                    QuestRecord q = record.quests[r]; if (q == null) continue;
                    for (int i = 0; i < quests.Length; i++)
                        if (quests[i].QuestId == q.questId) { status[i] = (QuestStatus)Mathf.Clamp(q.status, 0, 4); progress[i] = Mathf.Clamp(q.progress, 0, quests[i].Amount); }
                }
            RefreshAvailability(false); events.RaiseProgressionChanged(); events.RaiseQuestsChanged();
        }
    }
}
