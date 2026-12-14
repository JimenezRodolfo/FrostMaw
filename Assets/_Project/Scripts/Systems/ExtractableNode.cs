using Abyss.Core;
using Abyss.Player;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Finite resource node with tool gates and atomic full-yield checks; breaks apart when used up.
    /// Floating drops (creature loot) are picked up with E (or by walking right over them) instead.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ExtractableNode : MonoBehaviour, IObjectiveTarget
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Extraction definition.")] private ResourceNodeSO definition;
        [SerializeField, Tooltip("Visible resource model.")] private Renderer visual;
        private bool worldVisible = true;
        private Collider shape;
        private int charges;
        private float respawnAt, nextUse;
        /// <summary>Remaining extraction actions.</summary>
        public int Charges => charges;
        /// <summary>Whether yield is currently available.</summary>
        public bool Available => worldVisible && charges > 0;
        /// <summary>Localized interaction prompt.</summary>
        public string PromptKey => definition.PromptKey;
        /// <summary>Whether this node is a walk-over floating drop.</summary>
        public bool IsFloatingDrop => definition != null && definition.FloatingDrop;
        /// <summary>Extraction definition (read-only).</summary>
        public ResourceNodeSO Definition => definition;
        /// <inheritdoc/>
        public string ObjectiveId => definition != null && definition.Drop != null ? definition.Drop.ItemId : string.Empty;
        /// <summary>Open for the objective compass while it has yield, even beyond the streaming window: deep relics far below
        /// must still be found, or the compass fell back to the camp where an already mined relic stood.</summary>
        public bool ObjectiveOpen => enabled && isActiveAndEnabled && charges > 0;
        /// <inheritdoc/>
        public Vector3 ObjectivePosition => transform.position;
        /// <summary>Wires resource data and visual.</summary>
        public void Configure(ResourceNodeSO data, Renderer model) { definition = data; visual = model; }
        private void Awake()
        {
            shape = GetComponent<Collider>();
            if (definition == null || visual == null) { enabled = false; return; }
            charges = definition.Charges;
        }
        private static readonly System.Collections.Generic.List<ExtractableNode> active = new System.Collections.Generic.List<ExtractableNode>(512);
        private int activeIndex = -1;
        /// <summary>Enabled nodes, including corpse loot of creatures recycled at runtime (O(1) register/unregister).</summary>
        public static int ActiveCount => active.Count;
        /// <summary>Reads one enabled node.</summary>
        public static ExtractableNode GetActive(int index) => active[index];
        private void OnEnable()
        {
            if (definition != null && visual != null) ObjectiveTargets.Register(this);
            if (activeIndex < 0) { activeIndex = active.Count; active.Add(this); }
        }
        private void OnDisable()
        {
            ObjectiveTargets.Unregister(this);
            if (activeIndex < 0) return;
            int last = active.Count - 1; ExtractableNode moved = active[last];
            active[activeIndex] = moved; moved.activeIndex = activeIndex; active.RemoveAt(last); activeIndex = -1;
        }
        private void Update()
        {
            if (charges > 0 || respawnAt <= 0f || Time.time < respawnAt) return;
            charges = definition.Charges; respawnAt = 0f; Present();
        }
        /// <summary>Restores full charges (recycled roaming corpses).</summary>
        public void Refill() { if (definition == null || visual == null) return; charges = definition.Charges; respawnAt = 0f; Present(); }
        /// <summary>Gates distant world collision and visuals without resetting extraction charges.</summary>
        public void SetWorldVisible(bool visible)
        { if (worldVisible == visible) return; worldVisible = visible; Present(); }
        // a used-up node is gone: no model and no invisible block left where it stood
        private void Present() { bool on = worldVisible && charges > 0; visual.enabled = on; if (shape != null) shape.enabled = on; }
        /// <summary>Returns distance squared to the cached node collider.</summary>
        public float DistanceSquared(Vector3 position) => (shape.ClosestPoint(position) - position).sqrMagnitude;
        /// <summary>Extracts one full yield, spending stamina and wear only on success.</summary>
        public bool TryExtract(InventoryComponent inventory, StaminaComponent stamina, EquipmentDegradationHandler degradation,
            VitalsComponent vitals, GameBalanceSO balance)
        {
            if (!worldVisible || !enabled || !Available || vitals.IsDead || Time.time < nextUse || IsFloatingDrop) return false;
            if (DistanceSquared(inventory.transform.position) > balance.InteractionRadius * balance.InteractionRadius) return false;
            bool needsTool = definition.RequiredTool != ToolKind.None;
            ItemInstance selected = inventory.SelectedTool;
            if (needsTool && (selected == null || selected.IsBroken || !(selected.Data is ToolItemSO tool) ||
                tool.Kind != definition.RequiredTool || tool.Tier < definition.MinimumTier)) return Fail(ToolFailure(definition.RequiredTool, selected));
            float depth = Mathf.Max(0f, -transform.position.y);
            if (!inventory.CanAdd(definition.Drop, definition.DropAmount, depth)) return Fail("inventory.full");
            if (!stamina.TrySpend(balance.MiningStamina)) return Fail("survival.no_stamina");
            if (definition.RequiredTool == ToolKind.Pickaxe) GameBootstrap.Instance?.Events.RaiseVibrationAction(VibrationAction.Mining, inventory.transform.position);
            if (needsTool) degradation.UseTool(definition.DurabilityMultiplier, definition.IsCrystal);
            inventory.TryAdd(definition.Drop, definition.DropAmount, depth); GameBootstrap.Instance?.Events.RaiseItemGathered(definition.Drop.ItemId, definition.DropAmount);
            if (definition.Drop is RelicItemSO) GameBootstrap.Instance?.Events.RaiseRelicExtracted(definition.Drop.ItemId);
            nextUse = Time.time + balance.MiningInterval;
            charges--;
            if (charges <= 0) Deplete();
            return true;
        }
        /// <summary>Collects a floating drop on contact: every remaining yield that fits, no tool or stamina.</summary>
        public bool TryCollect(InventoryComponent inventory)
        {
            if (!IsFloatingDrop || !enabled || !Available || inventory == null) return false;
            float depth = Mathf.Max(0f, -transform.position.y);
            int collected = 0;
            while (charges > 0 && inventory.CanAdd(definition.Drop, definition.DropAmount, depth))
            {
                inventory.TryAdd(definition.Drop, definition.DropAmount, depth); charges--; collected += definition.DropAmount;
            }
            if (collected == 0) { if (Time.time >= nextUse) { nextUse = Time.time + 2f; Fail("inventory.full"); } return false; }
            GameBootstrap.Instance?.Events.RaiseItemGathered(definition.Drop.ItemId, collected);
            if (definition.Drop is RelicItemSO) GameBootstrap.Instance?.Events.RaiseRelicExtracted(definition.Drop.ItemId);
            if (charges <= 0) { Present(); if (definition.RespawnSeconds > 0f) respawnAt = Time.time + definition.RespawnSeconds; }
            return true;
        }
        private void Deplete()
        {
            Bounds broken = visual.bounds; Present();
            if (definition.RespawnSeconds > 0f) respawnAt = Time.time + definition.RespawnSeconds;
            else GameBootstrap.Instance?.Events.RaiseResourceBroken(broken.center, definition.BreakKind); // finite: the rock or ore breaks apart
        }
        /// <summary>Notification key for a missing or too weak tool.</summary>
        public static string ToolFailure(ToolKind required, ItemInstance selected)
        {
            bool rightKind = selected != null && !selected.IsBroken && selected.Data is ToolItemSO tool && tool.Kind == required;
            if (rightKind) return "survival.tool_weak";
            switch (required)
            {
                case ToolKind.Pickaxe: return "survival.need_pickaxe";
                case ToolKind.Knife: return "survival.need_knife";
                case ToolKind.Axe: return "survival.need_axe";
                default: return "survival.tool_required";
            }
        }
        private static bool Fail(string key) { GameBootstrap.Instance?.Events.RaiseNotification(key); return false; }
    }
}
