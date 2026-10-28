using Abyss.Core;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Generated armor definitions.</summary>
        public const string ArmorPath = Constants.ProjectRoot + "/ScriptableObjects/Armor/";
        /// <summary>Generated minimal biome definitions.</summary>
        public const string LayersPath = Constants.ProjectRoot + "/ScriptableObjects/Layers/";
        /// <summary>Stable suffixes in EquipmentSlot order.</summary>
        public static string ArmorSuffix(EquipmentSlot slot)
        {
            switch (slot) { case EquipmentSlot.Head: return "head"; case EquipmentSlot.Torso: return "torso"; case EquipmentSlot.Legs: return "legs"; case EquipmentSlot.Boots: return "boots"; default: return "gloves"; }
        }
        /// <summary>Creates cold clothing, matching sets, layer requirements and atomic crafting/repair recipes.</summary>
        [MenuItem("Tools/Abyss/Generate Equipment Data")]
        public static void GenerateEquipmentData()
        {
            GenerateSurvivalData();
            GameBalanceSO balance = EnsureBalance();
            ArmorSetSO set = AssetDatabase.LoadAssetAtPath<ArmorSetSO>(ArmorPath + "frostpine_set.asset");
            if (set == null)
            {
                set = EnsureAsset<ArmorSetSO>(ArmorPath + "frostpine_set.asset");
                SerializedObject s = new SerializedObject(set); s.FindProperty("setId").stringValue = "frostpine";
                s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(set);
            }
            ItemDataSO pelt = Item<ItemDataSO>("wolf_pelt", 0.35f), kit = Item<ItemDataSO>("repair_kit", 0.2f);
            ItemDataSO wood = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "wood.asset");
            ItemDataSO quartz = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "quartz.asset");
            ItemDataSO herb = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "herb.asset");
            Recipe("repair_kit", kit, 1, CraftingStation.Backpack, new Ingredient { item = wood, amount = 1 }, new Ingredient { item = herb, amount = 2 });
            float[] cityWarmth = { 8f, 18f, 12f, 8f, 6f }, frostWarmth = { 15f, 35f, 25f, 15f, 10f };
            float[] cityWeight = { 0.3f, 2f, 1.2f, 0.8f, 0.2f }, frostWeight = { 0.5f, 3f, 1.8f, 1.2f, 0.3f };
            for (int i = 0; i < EquipmentComponent.SlotCount; i++)
            {
                EquipmentSlot slot = (EquipmentSlot)i;
                ArmorItemSO city = Armor("city_" + ArmorSuffix(slot), slot, 0, cityWarmth[i], cityWeight[i], 75f, null);
                ArmorItemSO frost = Armor("frostpine_" + ArmorSuffix(slot), slot, 1, frostWarmth[i], frostWeight[i], balance.TierOneArmorDurability, set);
                Recipe(city.ItemId, city, 1, CraftingStation.City, new Ingredient { item = pelt, amount = 1 }, new Ingredient { item = wood, amount = 1 });
                Recipe(frost.ItemId, frost, 1, CraftingStation.City, new Ingredient { item = pelt, amount = slot == EquipmentSlot.Torso ? 3 : 2 }, new Ingredient { item = wood, amount = 2 }, new Ingredient { item = quartz, amount = 2 });
                ArmorRepair(city, kit, wood, quartz); ArmorRepair(frost, kit, wood, quartz);
            }
            ColdLayer("hub", 0, 0f, -50f, 30f); ColdLayer("gorge", 1, -50f, -300f, 100f);
            BatchSceneBuilder.AddEquipmentStrings();
            newlyCreated.Clear(); AssetDatabase.SaveAssets();
        }
        private static ArmorItemSO Armor(string id, EquipmentSlot slot, int tier, float warmth, float weight, float durability, ArmorSetSO set)
        {
            string path = ArmorPath + id + ".asset";
            ArmorItemSO existing = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(path); if (existing != null) return existing;
            ArmorItemSO item = EnsureAsset<ArmorItemSO>(path);
            SerializedObject s = new SerializedObject(item);
            s.FindProperty("itemId").stringValue = id; s.FindProperty("nameKey").stringValue = "item." + id; s.FindProperty("descriptionKey").stringValue = "description." + id;
            s.FindProperty("slot").enumValueIndex = (int)slot; s.FindProperty("tier").intValue = tier;
            s.FindProperty("set").objectReferenceValue = set; s.FindProperty("warmth").floatValue = warmth;
            s.FindProperty("weight").floatValue = weight; s.FindProperty("maxDurability").floatValue = durability;
            s.FindProperty("waterproof").floatValue = tier == 0 ? 0f : 20f;
            s.FindProperty("defense").floatValue = tier == 0 ? 1f : slot == EquipmentSlot.Torso ? 6f : 3f;
            s.FindProperty("bleedResist").floatValue = tier == 0 ? 0f : 0.02f;
            s.FindProperty("grip").floatValue = tier == 0 ? 0f : slot == EquipmentSlot.Boots ? 0.2f : slot == EquipmentSlot.Gloves ? 0.15f : 0f;
            s.FindProperty("carryBonus").floatValue = tier > 0 && slot == EquipmentSlot.Torso ? 5f : 0f;
            s.FindProperty("vibrationDampening").floatValue = slot == EquipmentSlot.Boots ? 0.1f : 0f;
            s.FindProperty("icon").objectReferenceValue = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(item); return item;
        }
        private static void ArmorRepair(ArmorItemSO armor, ItemDataSO kit, ItemDataSO wood, ItemDataSO quartz)
        {
            for (int i = 0; i < 2; i++)
            {
                bool city = i == 1;
                CraftingRecipeSO recipe = city
                    ? Recipe("repair_" + armor.ItemId + "_forge", null, 1, CraftingStation.City, new Ingredient { item = wood, amount = 1 }, new Ingredient { item = quartz, amount = 1 })
                    : Recipe("repair_" + armor.ItemId + "_camp", null, 1, CraftingStation.Camp, new Ingredient { item = kit, amount = 1 });
                SetNew(recipe, s =>
                {
                    s.FindProperty("repair").boolValue = true; s.FindProperty("armorRepairTarget").objectReferenceValue = armor;
                    s.FindProperty("armorRepairFraction").floatValue = city ? 1f : 0.5f;
                });
            }
        }
        private static void ColdLayer(string id, int index, float upper, float lower, float required)
        {
            string path = LayersPath + id + ".asset"; if (AssetDatabase.LoadAssetAtPath<AbyssLayerSO>(path) != null) return;
            AbyssLayerSO layer = EnsureAsset<AbyssLayerSO>(path); SerializedObject s = new SerializedObject(layer);
            s.FindProperty("layerId").intValue = index; s.FindProperty("nameKey").stringValue = "layer." + id;
            s.FindProperty("upperY").floatValue = upper; s.FindProperty("lowerY").floatValue = lower;
            s.FindProperty("cold").FindPropertyRelative("coldRequired").floatValue = required;
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(layer);
        }
    }
}
