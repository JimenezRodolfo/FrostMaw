using System;
using Abyss.Core;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Batch 2 item data folder.</summary>
        public const string ItemsPath = Constants.ProjectRoot + "/ScriptableObjects/Items/";
        /// <summary>Batch 2 recipe data folder.</summary>
        public const string RecipesPath = Constants.ProjectRoot + "/ScriptableObjects/Recipes/";
        /// <summary>Batch 2 extraction data folder.</summary>
        public const string NodesPath = Constants.ProjectRoot + "/ScriptableObjects/Nodes/";
        /// <summary>Creates default survival definitions only when missing, preserving authored balance.</summary>
        [MenuItem("Tools/Abyss/Generate Survival Data")]
        public static void GenerateSurvivalData()
        {
            GameBalanceSO balance = EnsureBalance();
            ItemDataSO wood = Item<ItemDataSO>("wood", 0.3f), herb = Item<ItemDataSO>("herb", 0.05f), quartz = Item<ItemDataSO>("quartz", 0.4f);
            ItemDataSO meat = Item<ItemDataSO>("raw_meat", 0.25f), torch = Item<ItemDataSO>("torch", 0.2f), piton = Item<ItemDataSO>("piton", 0.15f);
            ToolItemSO pickaxe = Item<ToolItemSO>("pickaxe", 2f, balance.BasicPickaxeDurability);
            SetNew(pickaxe, s => { s.FindProperty("toolKind").enumValueIndex = (int)ToolKind.Pickaxe; s.FindProperty("tier").intValue = 1; });
            ToolItemSO improvised = Item<ToolItemSO>("improvised_pickaxe", 1.5f, balance.BasicPickaxeDurability / 2f);
            SetNew(improvised, s => s.FindProperty("toolKind").enumValueIndex = (int)ToolKind.Pickaxe);
            ToolItemSO knife = Item<ToolItemSO>("knife", 0.5f, 40f);
            SetNew(knife, s => s.FindProperty("toolKind").enumValueIndex = (int)ToolKind.Knife);
            WeaponItemSO spear = Item<WeaponItemSO>("spear", 1.5f, 50f);
            SetStance(spear, WeaponStance.TwoHandedThrust);
            RelicItemSO bronze = Item<RelicItemSO>("bronze_relic", 1f);
            ConsumableItemSO cooked = Item<ConsumableItemSO>("cooked_meat", 0.2f);
            SetNew(cooked, s => { s.FindProperty("food").floatValue = 30f; s.FindProperty("healing").floatValue = 5f; });
            ConsumableItemSO water = Item<ConsumableItemSO>("water", 0.3f);
            SetNew(water, s => s.FindProperty("water").floatValue = 35f);
            ConsumableItemSO bandage = Item<ConsumableItemSO>("bandage", 0.05f);
            SetNew(bandage, s => { s.FindProperty("healing").floatValue = 10f; s.FindProperty("curesStatus").boolValue = true; s.FindProperty("curedStatus").enumValueIndex = (int)SurvivalStatus.Bleeding; });
            ConsumableItemSO antidote = Item<ConsumableItemSO>("antidote", 0.05f);
            SetNew(antidote, s => { s.FindProperty("curesStatus").boolValue = true; s.FindProperty("curedStatus").enumValueIndex = (int)SurvivalStatus.Poison; });
            Recipe("bandage", bandage, 1, CraftingStation.Backpack, new Ingredient { item = herb, amount = 2 });
            Recipe("antidote", antidote, 1, CraftingStation.Backpack, new Ingredient { item = herb, amount = 3 }, new Ingredient { item = quartz, amount = 1 });
            Recipe("torch", torch, 1, CraftingStation.Backpack, new Ingredient { item = wood, amount = 1 }, new Ingredient { item = herb, amount = 1 });
            Recipe("improvised_pickaxe", improvised, 1, CraftingStation.Backpack, new Ingredient { item = wood, amount = 2 }, new Ingredient { item = quartz, amount = 2 });
            Recipe("piton", piton, 2, CraftingStation.Backpack, new Ingredient { item = wood, amount = 1 }, new Ingredient { item = quartz, amount = 1 });
            Recipe("cooked_meat", cooked, 1, CraftingStation.Camp, new Ingredient { item = meat, amount = 2 });
            Recipe("spear", spear, 1, CraftingStation.City, new Ingredient { item = wood, amount = 3 }, new Ingredient { item = quartz, amount = 2 });
            CraftingRecipeSO repair = Recipe("repair", null, 1, CraftingStation.Backpack, new Ingredient { item = wood, amount = 1 }, new Ingredient { item = quartz, amount = 2 });
            SetNew(repair, s => { s.FindProperty("repair").boolValue = true; s.FindProperty("repairAmount").floatValue = 30f; });
            Node("quartz", quartz, ToolKind.Pickaxe, 0, 120, 0f, "survival.mine");
            Node("relic", bronze, ToolKind.Pickaxe, 1, 3, 0f, "survival.mine");
            Node("herb", herb, ToolKind.None, 0, 20, 60f, "survival.gather");
            Node("wood", wood, ToolKind.None, 0, 40, 0f, "survival.gather");
            Node("meat", meat, ToolKind.Knife, 0, 12, 0f, "survival.gather");
            Node("water", water, ToolKind.None, 0, 20, 30f, "survival.gather");
            newlyCreated.Clear(); EditorUtility.SetDirty(balance); AssetDatabase.SaveAssets();
        }
        private static readonly System.Collections.Generic.HashSet<UnityEngine.Object> newlyCreated = new System.Collections.Generic.HashSet<UnityEngine.Object>();
        /// <summary>Idempotently applies a weapon stance (also upgrades assets generated before stances existed).</summary>
        private static void SetStance(WeaponItemSO weapon, WeaponStance stance)
        {
            SerializedObject s = new SerializedObject(weapon);
            SerializedProperty p = s.FindProperty("stance");
            if (p.enumValueIndex == (int)stance) return;
            p.enumValueIndex = (int)stance; s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(weapon);
        }

        private static T Item<T>(string id, float weight, float durability = 0f) where T : ItemDataSO
        {
            string path = ItemsPath + id + ".asset";
            T existing = AssetDatabase.LoadAssetAtPath<T>(path); if (existing != null) return existing;
            T asset = EnsureAsset<T>(path); newlyCreated.Add(asset);
            SerializedObject s = new SerializedObject(asset);
            s.FindProperty("itemId").stringValue = id; s.FindProperty("nameKey").stringValue = "item." + id;
            s.FindProperty("descriptionKey").stringValue = "description." + id;
            s.FindProperty("weight").floatValue = weight; s.FindProperty("maxStack").intValue = 99;
            s.FindProperty("maxDurability").floatValue = durability;
            s.FindProperty("icon").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset); return asset;
        }
        private static void SetNew(UnityEngine.Object asset, Action<SerializedObject> initialize)
        {
            if (!newlyCreated.Contains(asset)) return;
            SerializedObject s = new SerializedObject(asset); initialize(s); s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset);
        }
        private static CraftingRecipeSO Recipe(string id, ItemDataSO result, int amount, CraftingStation station, params Ingredient[] ingredients)
        {
            string path = RecipesPath + id + ".asset";
            CraftingRecipeSO existing = AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>(path); if (existing != null) return existing;
            CraftingRecipeSO recipe = EnsureAsset<CraftingRecipeSO>(path); newlyCreated.Add(recipe);
            SerializedObject s = new SerializedObject(recipe);
            s.FindProperty("nameKey").stringValue = "recipe." + id; s.FindProperty("station").enumValueIndex = (int)station;
            s.FindProperty("result").objectReferenceValue = result; s.FindProperty("resultAmount").intValue = amount;
            SerializedProperty needs = s.FindProperty("ingredients"); needs.arraySize = ingredients.Length;
            for (int i = 0; i < ingredients.Length; i++)
            {
                needs.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue = ingredients[i].item;
                needs.GetArrayElementAtIndex(i).FindPropertyRelative("amount").intValue = ingredients[i].amount;
            }
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(recipe); return recipe;
        }
        private static void Node(string id, ItemDataSO drop, ToolKind tool, int tier, int charges, float respawn, string prompt)
        {
            string path = NodesPath + id + ".asset";
            if (AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(path) != null) return;
            ResourceNodeSO node = EnsureAsset<ResourceNodeSO>(path); SerializedObject s = new SerializedObject(node);
            s.FindProperty("drop").objectReferenceValue = drop; s.FindProperty("requiredTool").enumValueIndex = (int)tool;
            s.FindProperty("minimumTier").intValue = tier; s.FindProperty("charges").intValue = charges;
            s.FindProperty("respawnSeconds").floatValue = respawn; s.FindProperty("promptKey").stringValue = prompt;
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(node);
        }
    }
}

