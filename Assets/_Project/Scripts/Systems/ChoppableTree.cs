using System.Collections.Generic;
using Abyss.Core;
using Abyss.Player;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>One scattered tree that an axe can fell: each swing yields wood, bigger trees take more swings and some
    /// need a better axe. Felling hides its instanced mesh and its collider (until the area is reloaded).</summary>
    public sealed class ChoppableTree : MonoBehaviour, IObjectiveTarget
    {
        private static readonly List<ChoppableTree> active = new List<ChoppableTree>(256);
        private static float nextFailAt; // holding E must not spam the same warning every frame
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Tool gate, wood yield and wear.")] private ResourceNodeSO definition;
        [SerializeField, Tooltip("Swings to fell this tree (scaled by its size)."), Min(1)] private int hits = 4;
        [SerializeField, Tooltip("Cell drawing the tree (IInstanceHost).")] private MonoBehaviour host;
        [SerializeField, Tooltip("Instanced batch index in the cell.")] private int batch;
        [SerializeField, Tooltip("Instance index in the batch.")] private int slot;
        [SerializeField, Tooltip("Trunk collider (also the interaction shape).")] private Collider trunk;
        private int remaining = -1;
        private float nextUse;
        private bool felled;
        private float reach; // horizontal trunk half-size, for a cheap distance reject
        private int activeIndex = -1;

        /// <summary>Trees currently loaded near the explorer.</summary>
        public static int ActiveCount => active.Count;
        /// <summary>Reads one loaded tree.</summary>
        public static ChoppableTree GetActive(int index) => active[index];
        /// <summary>Whether the tree still stands.</summary>
        public bool Standing => !felled;
        /// <summary>Swings left before it falls.</summary>
        public int Remaining => remaining < 0 ? hits : remaining;
        /// <summary>Axe tier needed.</summary>
        public int RequiredTier => definition != null ? definition.MinimumTier : 0;
        /// <summary>Localized prompt key.</summary>
        public string PromptKey => definition != null ? definition.PromptKey : "survival.chop";
        /// <inheritdoc/>
        public string ObjectiveId => definition != null && definition.Drop != null ? definition.Drop.ItemId : string.Empty;
        /// <inheritdoc/>
        public bool ObjectiveOpen => !felled && isActiveAndEnabled;
        /// <inheritdoc/>
        public Vector3 ObjectivePosition => transform.position;

        /// <summary>Wires one generated tree; called by the world builder.</summary>
        public void Configure(ResourceNodeSO data, int swings, MonoBehaviour cell, int batchIndex, int instance, Collider shape)
        { definition = data; hits = Mathf.Max(1, swings); host = cell; batch = batchIndex; slot = instance; trunk = shape; }

        private void OnEnable()
        {
            if (felled || definition == null) return;
            if (trunk != null) { Vector3 e = trunk.bounds.extents; reach = Mathf.Max(e.x, e.z); }
            if (activeIndex < 0) { activeIndex = active.Count; active.Add(this); }
            ObjectiveTargets.Register(this);
        }
        private void OnDisable()
        {
            ObjectiveTargets.Unregister(this);
            if (activeIndex < 0) return;
            int last = active.Count - 1;
            ChoppableTree moved = active[last];
            active[activeIndex] = moved; moved.activeIndex = activeIndex;
            active.RemoveAt(last); activeIndex = -1;
        }

        /// <summary>Squared distance from a point to the trunk, or infinity when it is certainly beyond <paramref name="limitSquared"/>.</summary>
        public float DistanceSquared(Vector3 position, float limitSquared)
        {
            if (trunk == null || !trunk.enabled) return float.PositiveInfinity;
            float dx = transform.position.x - position.x, dz = transform.position.z - position.z;
            float gap = Mathf.Sqrt(dx * dx + dz * dz) - reach;
            if (gap > 0f && gap * gap > limitSquared) return float.PositiveInfinity;
            return DistanceSquared(position);
        }

        /// <summary>Squared distance from a point to the trunk.</summary>
        public float DistanceSquared(Vector3 position)
        {
            if (trunk == null || !trunk.enabled) return float.PositiveInfinity;
            Vector3 p = trunk.ClosestPoint(position); p.y = position.y; // the trunk is tall: compare at the explorer's height
            return (p - position).sqrMagnitude;
        }

        /// <summary>One axe swing: checks the axe and tier, spends stamina and wear, yields wood, fells the tree when done.</summary>
        public bool TryChop(InventoryComponent inventory, StaminaComponent stamina, EquipmentDegradationHandler degradation, VitalsComponent vitals, GameBalanceSO balance)
        {
            if (felled || definition == null || vitals.IsDead || Time.time < nextUse) return false;
            if (DistanceSquared(inventory.transform.position) > balance.InteractionRadius * balance.InteractionRadius) return false;
            ItemInstance selected = inventory.SelectedTool;
            if (selected == null || selected.IsBroken || !(selected.Data is ToolItemSO tool) || tool.Kind != ToolKind.Axe || tool.Tier < definition.MinimumTier)
                return Fail(ExtractableNode.ToolFailure(ToolKind.Axe, selected), balance);
            float depth = Mathf.Max(0f, -transform.position.y);
            if (!inventory.CanAdd(definition.Drop, definition.DropAmount, depth)) return Fail("inventory.full", balance);
            if (!stamina.TrySpend(balance.ChopStamina)) return Fail("survival.no_stamina", balance);
            GameEvents events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            events?.RaiseVibrationAction(VibrationAction.Chop, inventory.transform.position);
            Vector3 face = trunk.ClosestPoint(inventory.transform.position + Vector3.up * 1.2f);
            events?.RaiseTreeChopped(face);
            degradation.UseTool(definition.DurabilityMultiplier, false);
            inventory.TryAdd(definition.Drop, definition.DropAmount, depth);
            events?.RaiseItemGathered(definition.Drop.ItemId, definition.DropAmount);
            nextUse = Time.time + balance.ChopInterval;
            if (remaining < 0) remaining = hits;
            if (--remaining <= 0) Fell(events);
            return true;
        }

        private void Fell(GameEvents events)
        {
            felled = true;
            if (host is IInstanceHost cell) cell.HideInstance(batch, slot);
            foreach (Collider c in GetComponentsInChildren<Collider>(true)) c.enabled = false; // trunk and canopy cushion
            events?.RaiseResourceBroken(transform.position + Vector3.up * 1.5f, ResourceBreakKind.Wood);
            OnDisable();
        }

        private static bool Fail(string key, GameBalanceSO balance)
        {
            if (Time.time < nextFailAt) return false;
            nextFailAt = Time.time + balance.ChopWarningRepeat;
            GameBootstrap.Instance?.Events.RaiseNotification(key);
            return false;
        }
    }
}
