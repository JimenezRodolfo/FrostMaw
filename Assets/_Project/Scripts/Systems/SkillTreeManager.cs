using System;
using Abyss.Core;
using Abyss.Player;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Presentation state of a permanent skill.</summary>
    public enum SkillNodeState { Locked, Available, Unlocked }
    /// <summary>Owns permanent skill IDs and atomically spends economy Resonance at the shrine.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(20)]
    public sealed partial class SkillTreeManager : MonoBehaviour, IResonanceDebugTarget
    {
        /// <summary>Fixed GDD node count.</summary>
        public const int NodeCount = 15;
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Central interaction and cooldown tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("One stable node per branch and rank.")] private SkillNodeSO[] nodes = Array.Empty<SkillNodeSO>();
        [SerializeField, Tooltip("Event-driven player aggregate.")] private PlayerStatsModifier modifiers;
        [SerializeField, Tooltip("Source of spendable Resonance.")] private EconomyComponent economy;
        [SerializeField, Tooltip("Player backpack and material destination.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Player survival state.")] private VitalsComponent vitals;
        [SerializeField, Tooltip("Busy jobs block permanent progression transactions.")] private CraftingManager jobs;
        [SerializeField, Tooltip("Hub shrine interaction origin.")] private Transform shrine;
        [SerializeField, Tooltip("Known crafting definitions used for Scrapper recovery.")] private CraftingRecipeSO[] recipes = Array.Empty<CraftingRecipeSO>();
        [SerializeField, Tooltip("Stable, unique salvage ingredient catalog.")] private ItemDataSO[] materials = Array.Empty<ItemDataSO>();
        private readonly bool[] unlocked = new bool[NodeCount];
        private GameEvents events;
        private GameServices services;
        private IAbyssWorldState world;
        private bool mutating;
        private bool ready;
        /// <summary>Whether definitions and runtime references have been validated.</summary>
        public bool IsReady => ready;
        /// <summary>Current unspent Resonance, owned by the economy.</summary>
        public int ResonancePoints => economy == null ? 0 : economy.ResonancePoints;
        /// <summary>Hub shrine location for interaction and UI markers.</summary>
        public Transform Shrine => shrine;
        /// <summary>Wires the cumulative scene without manual inspector work.</summary>
        public void Configure(GameBalanceSO tuning, SkillNodeSO[] definitions, PlayerStatsModifier stats, EconomyComponent currency,
            InventoryComponent backpack, VitalsComponent survival, CraftingManager crafting, Transform altar,
            CraftingRecipeSO[] craftingDefinitions, ItemDataSO[] ingredientDefinitions)
        {
            balance = tuning; nodes = definitions; modifiers = stats; economy = currency; inventory = backpack;
            vitals = survival; jobs = crafting; shrine = altar; recipes = craftingDefinitions; materials = ingredientDefinitions;
        }
        private void Awake()
        {
            ready = balance != null && modifiers != null && economy != null && inventory != null && vitals != null && jobs != null && shrine != null && ValidDefinitions();
            if (!ready) { Debug.LogError("Skill tree bindings or definitions are invalid.", this); enabled = false; return; }
            events = GameBootstrap.Instance.Events; services = GameBootstrap.Instance.Services;
            credits = new float[materials.Length]; modifiers.SetSkills(default);
        }
        private void OnEnable()
        {
            if (!ready) return;
            services.Register(this); services.Register<IResonanceDebugTarget>(this); events.ItemBroken += OnItemBroken; events.InventoryChanged += FlushCredits;
        }
        private void Start() { services?.TryGet(out world); events?.RaiseSkillsChanged(); }
        private void OnDisable()
        {
            if (events == null) return;
            services.Unregister(this); services.Unregister<IResonanceDebugTarget>(this); events.ItemBroken -= OnItemBroken; events.InventoryChanged -= FlushCredits;
        }
        /// <summary>Checks all stable node slots and their linear prerequisite chains.</summary>
        public bool ValidDefinitions()
        {
            if (nodes == null || nodes.Length != NodeCount || recipes == null || materials == null) return false;
            for (int i = 0; i < nodes.Length; i++)
            {
                SkillNodeSO node = nodes[i];
                if (node == null || string.IsNullOrWhiteSpace(node.SkillId) || node.Cost <= 0 || (int)node.Effect != i
                    || (int)node.Branch != i / 5 || node.Rank != i % 5 || !float.IsFinite(node.Magnitude) || node.Magnitude < 0f || node.Magnitude > 5f
                    || node.Prerequisite != (i % 5 == 0 ? null : nodes[i - 1])) return false;
                for (int j = 0; j < i; j++) if (nodes[j].SkillId == node.SkillId) return false;
            }
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null || materials[i].MaxDurability > 0f || string.IsNullOrEmpty(materials[i].ItemId)) return false;
                for (int j = 0; j < i; j++) if (materials[j].ItemId == materials[i].ItemId) return false;
            }
            return true;
        }
        /// <summary>Reads a stable graph node or null outside the fifteen slots.</summary>
        public SkillNodeSO GetNode(int index) => (uint)index < nodes.Length ? nodes[index] : null;
        /// <summary>Returns the stable node index for a saved ID, or minus one.</summary>
        public int FindNode(string id)
        { for (int i = 0; i < nodes.Length; i++) if (nodes[i].SkillId == id) return i; return -1; }
        /// <summary>Returns committed ownership by stable graph slot.</summary>
        public bool IsUnlocked(int index) => ready && (uint)index < unlocked.Length && unlocked[index];
        /// <summary>Computes graph state from ownership, predecessor and current affordability.</summary>
        public SkillNodeState GetState(int index)
        {
            if (!ready || (uint)index >= NodeCount) return SkillNodeState.Locked;
            if (unlocked[index]) return SkillNodeState.Unlocked;
            return (index % 5 == 0 || unlocked[index - 1]) && ResonancePoints >= nodes[index].Cost ? SkillNodeState.Available : SkillNodeState.Locked;
        }
        /// <summary>Requires a living, idle player near the active shrine in a ready playing world.</summary>
        public bool CanAccess()
        {
            if (!ready || !isActiveAndEnabled || vitals.IsDead || jobs.IsBusy || Time.timeScale <= 0f || shrine == null || !shrine.gameObject.activeInHierarchy
                || (world != null && !world.IsReady) || (shrine.position - transform.position).sqrMagnitude > balance.InteractionRadius * balance.InteractionRadius) return false;
            return !services.TryGet(out GameStateManager flow) || flow.State == GameState.Playing;
        }
        /// <summary>Requests the skill screen only at a reachable shrine.</summary>
        public bool RequestOpen()
        { if (!CanAccess()) return false; events.RaiseSkillShrineOpened(); return true; }
        /// <summary>Commits ownership, point spending and aggregate before any observer is notified.</summary>
        public bool TryUnlock(int index)
        {
            if (mutating || !CanAccess() || GetState(index) != SkillNodeState.Available || !economy.SpendResonance(nodes[index].Cost)) return false;
            mutating = true;
            unlocked[index] = true; modifiers.SetSkills(BuildContribution(unlocked));
            events.RaiseSkillsChanged(); economy.PublishResonanceSpend();
            mutating = false; return true;
        }
        private PlayerStatsModifier.Contribution BuildContribution(bool[] state)
        {
            PlayerStatsModifier.Contribution result = default;
            for (int i = 0; i < NodeCount; i++)
            {
                if (!state[i]) continue;
                float amount = nodes[i].Magnitude;
                switch (nodes[i].Effect)
                {
                    case SkillEffect.FrostLungs: result.staminaBonus = amount; break;
                    case SkillEffect.ResinGrip: result.environmentalPenaltyReduction = amount; break;
                    case SkillEffect.VerticalImpulse: result.climbJumpReduction = amount; break;
                    case SkillEffect.RapidDescent: result.rapidDescent = true; break;
                    case SkillEffect.SecondWind: result.secondWindRecovery = amount; break;
                    case SkillEffect.SlowMetabolism: result.vitalDrainReduction = amount; break;
                    case SkillEffect.SmithHands: result.craftedDurabilityBonus = amount; break;
                    case SkillEffect.FieldPharmacology: result.healingBonus = amount; result.medicineStopsBleeding = true; break;
                    case SkillEffect.PreciseStrike: result.crystalWearReduction = amount; break;
                    case SkillEffect.ScrapperMastery: result.scrapRecovery = amount; break;
                    case SkillEffect.CriticalImpact: result.faunaMeleeBonus = amount; break;
                    case SkillEffect.TannedSkin: result.meadowDamageReduction = amount; break;
                    case SkillEffect.MuffledStep: result.traversalVibrationReduction = amount; break;
                    case SkillEffect.CardiacSynchrony: result.cardiacSynchrony = true; break;
                    case SkillEffect.AbyssExecutor: result.executionMultiplier = amount; break;
                }
            }
            return result;
        }
    }
}
