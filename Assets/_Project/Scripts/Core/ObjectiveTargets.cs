using System.Collections.Generic;
using UnityEngine;

namespace Abyss.Core
{
    /// <summary>Something the objective compass can point at (resource node, creature, NPC, tree).</summary>
    public interface IObjectiveTarget
    {
        /// <summary>Item id, species id or NPC id this target satisfies.</summary>
        string ObjectiveId { get; }
        /// <summary>Whether the target can currently be used (alive, not depleted, loaded).</summary>
        bool ObjectiveOpen { get; }
        /// <summary>World position of the target.</summary>
        Vector3 ObjectivePosition { get; }
    }

    /// <summary>A target that hands out other objective items, e.g. a creature whose corpse yields pelts.</summary>
    public interface IObjectiveYield
    {
        /// <summary>Whether this target yields the item <paramref name="itemId"/>.</summary>
        bool Yields(string itemId);
    }

    /// <summary>Loaded objective targets; components add themselves while enabled (streamed scenes included).
    /// Register/unregister are O(1): streamed cells switch thousands of trees at once.</summary>
    public static class ObjectiveTargets
    {
        private sealed class SameInstance : IEqualityComparer<IObjectiveTarget>
        {
            public bool Equals(IObjectiveTarget a, IObjectiveTarget b) => ReferenceEquals(a, b);
            public int GetHashCode(IObjectiveTarget target) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(target);
        }
        private static readonly List<IObjectiveTarget> targets = new List<IObjectiveTarget>(512);
        private static readonly Dictionary<IObjectiveTarget, int> slots = new Dictionary<IObjectiveTarget, int>(512, new SameInstance());
        /// <summary>Number of registered targets.</summary>
        public static int Count => targets.Count;
        /// <summary>Reads one registered target.</summary>
        public static IObjectiveTarget Get(int index) => targets[index];
        /// <summary>Adds a target once.</summary>
        public static void Register(IObjectiveTarget target)
        {
            if (target == null || slots.ContainsKey(target)) return;
            slots.Add(target, targets.Count); targets.Add(target);
        }
        /// <summary>Removes a target (swap-remove).</summary>
        public static void Unregister(IObjectiveTarget target)
        {
            if (target == null || !slots.TryGetValue(target, out int index)) return;
            int last = targets.Count - 1;
            IObjectiveTarget moved = targets[last];
            targets[index] = moved; slots[moved] = index;
            targets.RemoveAt(last); slots.Remove(target);
        }
        /// <summary>Nearest open target with the given id, or false.</summary>
        public static bool TryNearest(string id, Vector3 from, out Vector3 position)
        {
            position = default; float best = float.PositiveInfinity;
            for (int i = 0; i < targets.Count; i++)
            {
                IObjectiveTarget t = targets[i];
                if (t == null || !t.ObjectiveOpen || !string.Equals(t.ObjectiveId, id, System.StringComparison.Ordinal)) continue;
                float d = (t.ObjectivePosition - from).sqrMagnitude;
                if (d < best) { best = d; position = t.ObjectivePosition; }
            }
            return best < float.PositiveInfinity;
        }
        /// <summary>Nearest open target that yields the item (a creature carrying it), or false.</summary>
        public static bool TryNearestYield(string itemId, Vector3 from, out Vector3 position)
        {
            position = default; float best = float.PositiveInfinity;
            if (string.IsNullOrEmpty(itemId)) return false;
            for (int i = 0; i < targets.Count; i++)
            {
                IObjectiveTarget t = targets[i];
                if (!(t is IObjectiveYield source) || !t.ObjectiveOpen || !source.Yields(itemId)) continue;
                float d = (t.ObjectivePosition - from).sqrMagnitude;
                if (d < best) { best = d; position = t.ObjectivePosition; }
            }
            return best < float.PositiveInfinity;
        }
    }

    /// <summary>Owner of instanced props that can hide a single instance (felled trees).</summary>
    public interface IInstanceHost
    {
        /// <summary>Stops drawing one instance of one batch.</summary>
        void HideInstance(int batch, int index);
    }
}
