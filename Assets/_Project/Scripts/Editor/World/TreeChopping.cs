using System;
using System.Collections.Generic;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools.World
{
    /// <summary>Which scattered trees an axe can fell, how many swings they take (by size) and which axe tier they need.</summary>
    public static class TreeChopping
    {
        private static readonly Dictionary<string, ResourceNodeSO> cache = new Dictionary<string, ResourceNodeSO>();

        /// <summary>Node definition id for a tree prototype, or null when the prop is not a choppable tree.</summary>
        public static string NodeFor(string proto)
        {
            if (proto == "pine_sapling") return "tree_sapling";
            if (proto == "pine_frost") return "tree_frost";
            if (proto == "pine_a" || proto == "pine_b" || proto == "pine_c" || proto == "pine_dead") return "tree_pine";
            if (proto.StartsWith("blossom_tree", StringComparison.Ordinal) && !proto.EndsWith("_far", StringComparison.Ordinal)) return "tree_blossom";
            if (proto.StartsWith("jungle_tree", StringComparison.Ordinal) && !proto.EndsWith("_far", StringComparison.Ordinal)) return "tree_giant";
            return null;
        }

        /// <summary>Swings for a tree of this kind and instance scale.</summary>
        public static int Swings(ResourceNodeSO node, float scale) => Mathf.Clamp(Mathf.RoundToInt(node.Charges * scale), 2, 16);

        /// <summary>Clears the definition cache (start of each build).</summary>
        public static void Reset() => cache.Clear();

        /// <summary>Makes a generated tree collider object choppable.</summary>
        public static void Attach(GameObject go, string proto, float scale, MonoBehaviour cell, int batch, int slot)
        {
            string id = NodeFor(proto);
            if (id == null || go == null) return;
            if (!cache.TryGetValue(id, out ResourceNodeSO node) || node == null)
                cache[id] = node = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(SOGenerators.NodesPath + id + ".asset");
            Collider trunk = go.GetComponent<Collider>();
            if (node == null || trunk == null) return;
            go.AddComponent<ChoppableTree>().Configure(node, Swings(node, scale), cell, batch, slot, trunk);
        }
    }
}
