using Abyss.Core;
using Abyss.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Abyss.Systems
{
    /// <summary>Cached extraction, station proximity and quick consumable input.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class SurvivalInteractionController : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Interaction, mining and consumable balance.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Player backpack.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Survival resources.")] private VitalsComponent vitals;
        [SerializeField, Tooltip("Action stamina.")] private StaminaComponent stamina;
        [SerializeField, Tooltip("Durability action handler.")] private EquipmentDegradationHandler degradation;
        [SerializeField, Tooltip("Station and job state.")] private CraftingManager crafting;
        [SerializeField, Tooltip("Generated input actions.")] private InputActionAsset actions;
        [SerializeField, Tooltip("Consumables bound to quick keys 1 through 4.")] private ConsumableItemSO[] quickItems;
        private ThirdPersonClimbController movement;
        private float previousCooldown = -1f;
        private EquipmentChest[] chests;
        private readonly InputAction[] quick = new InputAction[4];
        private InputAction interact, cycleTool;
        private GameEvents events;
        private bool menus;
        private float nextConsume;
        private ExtractableNode targeted;
        private string previousPrompt;
        /// <summary>Wires the generated survival action dependencies.</summary>
        public void Configure(GameBalanceSO tuning, InventoryComponent backpack, VitalsComponent survival, StaminaComponent resource,
            EquipmentDegradationHandler wear, CraftingManager jobs, InputActionAsset input, ConsumableItemSO[] consumables)
        { balance = tuning; inventory = backpack; vitals = survival; stamina = resource; degradation = wear; crafting = jobs; actions = input; quickItems = consumables; }
        private PlayerStatsModifier modifiers;
        private void Awake()
        {
            modifiers = GetComponent<PlayerStatsModifier>();
            movement = GetComponent<ThirdPersonClimbController>();
            interact = actions.FindAction("Gameplay/Interact", true);
            cycleTool = actions.FindAction("Gameplay/CycleTool", true);
            quick[0] = actions.FindAction("Gameplay/Quick1", true); quick[1] = actions.FindAction("Gameplay/Quick2", true);
            quick[2] = actions.FindAction("Gameplay/Quick3", true); quick[3] = actions.FindAction("Gameplay/Quick4", true);
            if (GameBootstrap.Instance != null) events = GameBootstrap.Instance.Events;
        }
        private void OnEnable() { if (events != null) events.InputModeChanged += SetMenus; SceneManager.sceneLoaded += OnSceneLoaded; SceneManager.sceneUnloaded += OnSceneUnloaded; }
        private void OnDisable() { if (events != null) events.InputModeChanged -= SetMenus; SceneManager.sceneLoaded -= OnSceneLoaded; SceneManager.sceneUnloaded -= OnSceneUnloaded; }
        private void SetMenus(bool value) => menus = value;
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => RefreshSceneTargets();
        private void OnSceneUnloaded(Scene scene) => RefreshSceneTargets();
        private void RefreshSceneTargets()
        {
            chests = FindObjectsByType<EquipmentChest>(FindObjectsSortMode.None);
        }
        private void Start()
        {
            chests = FindObjectsByType<EquipmentChest>(FindObjectsSortMode.None);
            GameBootstrap.Instance?.Services.Register(this);
        }
        private void OnDestroy() => GameBootstrap.Instance?.Services.Unregister(this);
        private void Update()
        {
            float cooldown = balance.ConsumableCooldown > 0f ? Mathf.Clamp01((nextConsume - Time.time) / balance.ConsumableCooldown) : 0f;
            if (cooldown != previousCooldown) { previousCooldown = cooldown; events?.RaiseStatChanged("consumableCooldown", cooldown); }
            CraftingStation station = CraftingStation.Backpack;
            float radiusSquared = balance.InteractionRadius * balance.InteractionRadius;
            float stationRange = Mathf.Max(balance.InteractionRadius, balance.CampWarmthRadius); stationRange *= stationRange; // anywhere by the fire cooks
            for (int i = 0; i < CraftingStationPoint.ActiveCount; i++) // registry: camps streamed in or activated later count too
            {
                CraftingStationPoint point = CraftingStationPoint.GetActive(i);
                if (point != null && point.isActiveAndEnabled && (point.transform.position - transform.position).sqrMagnitude <= stationRange && point.Station > station) station = point.Station;
            }
            crafting.SetStation(station);
            if (menus || vitals.IsDead || Time.timeScale <= 0f) return;
            float scroll = cycleTool.ReadValue<float>();
            if (scroll != 0f) inventory.CycleTool(scroll > 0f ? 1 : -1);
            for (int i = 0; i < quick.Length; i++) if (quick[i].WasPressedThisFrame()) ConsumeQuick(i);
            if (movement.Mode != TraversalMode.Grounded) { previousPrompt = null; return; }
            targeted = null; float nearest = radiusSquared;
            float pickup = balance.DropPickupRadius * balance.DropPickupRadius;
            // the registry also holds the loot of roaming creatures, which are parked (inactive) whenever scenes reload
            for (int i = 0; i < ExtractableNode.ActiveCount; i++)
            {
                ExtractableNode node = ExtractableNode.GetActive(i);
                if (node == null || !node.isActiveAndEnabled || !node.Available) continue;
                if (node.IsFloatingDrop && (node.transform.position - transform.position).sqrMagnitude <= pickup) { node.TryCollect(inventory); continue; } // standing right on it
                float distance = node.DistanceSquared(transform.position);
                if (distance <= nearest) { nearest = distance; targeted = node; }
            }
            ChoppableTree tree = null;
            if (HoldsAxe())
                for (int i = 0; i < ChoppableTree.ActiveCount; i++)
                {
                    ChoppableTree candidate = ChoppableTree.GetActive(i);
                    if (candidate == null || !candidate.Standing) continue;
                    float distance = candidate.DistanceSquared(transform.position, nearest);
                    if (distance <= nearest) { nearest = distance; tree = candidate; targeted = null; }
                }
            EquipmentChest chest = null;
            for (int i = 0; i < chests.Length; i++)
            {
                if (chests[i] == null || !chests[i].isActiveAndEnabled || !chests[i].Available) continue;
                float distance = (chests[i].transform.position - transform.position).sqrMagnitude;
                if (distance <= nearest) { nearest = distance; chest = chests[i]; }
            }
            if (chest != null)
            {
                previousPrompt = "equipment.chest"; events?.RaiseInteractionChanged(previousPrompt);
                if (interact.WasPressedThisFrame()) chest.TryOpen(inventory);
            }
            else if (tree != null)
            {
                previousPrompt = tree.PromptKey; events?.RaiseInteractionChanged(previousPrompt);
                if (interact.IsPressed()) tree.TryChop(inventory, stamina, degradation, vitals, balance); // hold E to keep chopping
            }
            else if (targeted != null && targeted.IsFloatingDrop)
            {
                previousPrompt = LootPrompt; events?.RaiseInteractionChanged(previousPrompt);
                if (interact.WasPressedThisFrame()) CollectDropsInReach(radiusSquared); // E gathers every drop of the corpse at once
            }
            else if (targeted != null)
            {
                if (previousPrompt != targeted.PromptKey) previousPrompt = targeted.PromptKey;
                events?.RaiseInteractionChanged(previousPrompt);
                if (interact.WasPressedThisFrame()) targeted.TryExtract(inventory, stamina, degradation, vitals, balance);
            }
            else if (previousPrompt != null) { previousPrompt = null; events?.RaiseInteractionChanged("traversal.grab"); }
        }
        /// <summary>Localized prompt shown over creature loot.</summary>
        public const string LootPrompt = "loot.pickup";
        private void CollectDropsInReach(float radiusSquared)
        {
            for (int i = ExtractableNode.ActiveCount - 1; i >= 0; i--) // collecting never unregisters, but walk backwards anyway
            {
                ExtractableNode node = ExtractableNode.GetActive(i);
                if (node != null && node.IsFloatingDrop && node.isActiveAndEnabled && node.Available && node.DistanceSquared(transform.position) <= radiusSquared)
                    node.TryCollect(inventory);
            }
        }
        private bool HoldsAxe()
        {
            ItemInstance tool = inventory.SelectedTool;
            return tool != null && !tool.IsBroken && tool.Data is ToolItemSO kind && kind.Kind == ToolKind.Axe;
        }
        /// <summary>Consumes a quickbar item if present and off cooldown.</summary>
        public bool ConsumeQuick(int index)
        {
            if ((uint)index >= quickItems.Length) return false;
            return ConsumeSlot(inventory.Find(quickItems[index]));
        }
        /// <summary>Applies food, water and medicine before consuming exactly one unit.</summary>
        public bool ConsumeSlot(int index)
        {
            if (vitals.IsDead || Time.time < nextConsume) return false;
            ItemInstance item = inventory.GetSlot(index);
            if (item == null || item.IsEmpty || !(item.Data is ConsumableItemSO consumable)) return false;
            bool medicinal = consumable.Healing > 0f || consumable.Food > 0f || consumable.CuresStatus;
            float healing = consumable.Healing * (medicinal && modifiers != null ? modifiers.HealingMultiplier : 1f);
            vitals.Restore(healing, consumable.Food, consumable.Water);
            if (medicinal && modifiers != null && modifiers.MedicineStopsBleeding) vitals.ClearStatus(SurvivalStatus.Bleeding);
            if (consumable.CuresStatus) vitals.ClearStatus(consumable.CuredStatus);
            inventory.ConsumeSlot(index); nextConsume = Time.time + balance.ConsumableCooldown;
            events?.RaiseItemConsumed(consumable.ItemId); return true;
        }
        /// <summary>Reads one configured quickbar definition.</summary>
        public ConsumableItemSO GetQuickItem(int index) => (uint)index < quickItems.Length ? quickItems[index] : null;
    }
}

