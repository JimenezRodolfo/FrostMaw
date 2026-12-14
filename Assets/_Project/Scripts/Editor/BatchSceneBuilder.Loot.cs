using System;
using Abyss.AI;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        /// <summary>Species with feathers instead of a hide.</summary>
        public static readonly string[] FeatheredSpecies = { "blizzard_harrier", "white_raptor" };

        /// <summary>Birds are plucked for feathers; every other beast keeps a plain hide ("Piel", no species named). Idempotent.</summary>
        private static void SortCreatureLoot(GameObject generated)
        {
            ResourceNodeSO feather = SOGenerators.EnsureFeathers();
            GeneratedIconBindings.BindAvailable();
            ResourceNodeSO pelt = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(SOGenerators.NodesPath + "corpse_pelt.asset");
            if (feather == null || pelt == null) throw new InvalidOperationException("Missing corpse nodes for creature loot.");
            foreach (WildlifeFSM creature in generated.scene.IsValid() ? FindInScene<WildlifeFSM>(generated) : generated.GetComponentsInChildren<WildlifeFSM>(true))
            {
                SerializedObject s = new SerializedObject(creature);
                WildlifeDefinitionSO data = s.FindProperty("definition").objectReferenceValue as WildlifeDefinitionSO;
                if (data == null || Array.IndexOf(FeatheredSpecies, data.name) < 0) continue;
                SerializedProperty loot = s.FindProperty("loot");
                for (int i = 0; i < loot.arraySize; i++)
                {
                    ExtractableNode node = loot.GetArrayElementAtIndex(i).objectReferenceValue as ExtractableNode; if (node == null) continue;
                    SerializedObject n = new SerializedObject(node); SerializedProperty definition = n.FindProperty("definition");
                    if (definition.objectReferenceValue != pelt) continue;
                    definition.objectReferenceValue = feather; n.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(node);
                }
            }
        }

        private static T[] FindInScene<T>(GameObject generated) where T : Component
        {
            System.Collections.Generic.List<T> found = new System.Collections.Generic.List<T>();
            foreach (GameObject root in generated.scene.GetRootGameObjects()) found.AddRange(root.GetComponentsInChildren<T>(true));
            return found.ToArray();
        }

        private static void AddLootStrings(SerializedProperty e)
        {
            SetEntry(e, "item.wolf_pelt", "Piel", "Pelt");
            SetEntry(e, "description.wolf_pelt", "Piel de la fauna del abismo. Material de prendas Frostpine.", "Hide from abyss wildlife. Frostpine clothing material.");
            SetEntry(e, "item.feather", "Pluma", "Feather");
            SetEntry(e, "description.feather", "Pluma de ave del abismo. Ligera; el mercader la compra.", "Feather from an abyss bird. Light; the merchant buys it.");
            SetEntry(e, "fauna.pluck", "[E] Desplumar", "[E] Pluck");
            Quest(e, "q_wolf_pelts", "Pieles", "La sastra necesita pieles para la ropa de abrigo. Consigue seis de cualquier bestia (las aves solo dan plumas).",
                "Pelts", "The tailor needs pelts for warm clothing. Get six from any beast (birds only give feathers).");
        }
    }
}
