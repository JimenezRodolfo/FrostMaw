using Abyss.Core;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Creates Resin and Chitin sets, harvest materials and camp/city repair recipes while preserving authored values.</summary>
        public static void GenerateAdvancedEquipmentData()
        {
            GenerateEquipmentData(); GameBalanceSO balance = EnsureBalance();
            ItemDataSO resin = Item<ItemDataSO>("resin", 0.2f), chitin = Item<ItemDataSO>("chitin", 0.3f);
            ItemDataSO wood = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "wood.asset"), pelt = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "wolf_pelt.asset");
            ItemDataSO quartz = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "quartz.asset"), kit = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "repair_kit.asset");
            Node("resin", resin, ToolKind.Knife, 0, 12, 60f, "survival.gather"); Node("chitin", chitin, ToolKind.Pickaxe, 1, 16, 0f, "survival.mine");
            float[] warmth = { 10f, 20f, 15f, 10f, 5f }, heat = { 15f, 30f, 20f, 10f, 5f };
            float[] weights = { 0.4f, 2.8f, 1.8f, 1.2f, 0.4f };
            for (int tier = 2; tier <= 3; tier++)
            {
                string prefix = tier == 2 ? "resin" : "chitin"; string path = ArmorPath + prefix + "_set.asset";
                ArmorSetSO set = AssetDatabase.LoadAssetAtPath<ArmorSetSO>(path);
                if (set == null)
                {
                    set = EnsureAsset<ArmorSetSO>(path); SerializedObject bonus = new SerializedObject(set);
                    bonus.FindProperty("setId").stringValue = prefix; bonus.FindProperty("coldHungerReduction").floatValue = 0f; bonus.FindProperty("firstHypothermiaImmunity").boolValue = false;
                    bonus.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(set);
                }
                for (int i = 0; i < EquipmentComponent.SlotCount; i++)
                {
                    EquipmentSlot slot = (EquipmentSlot)i; string id = prefix + "_" + ArmorSuffix(slot);
                    bool fresh = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(ArmorPath + id + ".asset") == null;
                    ArmorItemSO armor = Armor(id, slot, tier, tier == 2 ? warmth[i] : warmth[i] * 0.5f, weights[i] + (tier == 3 ? 0.2f : 0f), tier == 2 ? balance.TierTwoArmorDurability : balance.TierThreeArmorDurability, set);
                    if (fresh)
                    {
                        SerializedObject s = new SerializedObject(armor); s.FindProperty("waterproof").floatValue = tier == 2 ? 100f : 0f;
                        s.FindProperty("heatResist").floatValue = tier == 3 ? heat[i] : 0f;
                        s.FindProperty("sandProtection").floatValue = tier == 3 && slot == EquipmentSlot.Head ? 0.75f : 0f;
                        s.FindProperty("defense").floatValue = tier == 3 ? (slot == EquipmentSlot.Torso ? 9f : 5f) : (slot == EquipmentSlot.Torso ? 6f : 3f);
                        s.FindProperty("grip").floatValue = slot == EquipmentSlot.Gloves || slot == EquipmentSlot.Boots ? (tier == 2 ? 0.25f : 0.05f) : 0f;
                        s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(armor);
                    }
                    Recipe(id, armor, 1, CraftingStation.City, new Ingredient { item = tier == 2 ? resin : chitin, amount = slot == EquipmentSlot.Torso ? 4 : 2 }, new Ingredient { item = tier == 2 ? wood : quartz, amount = 2 }, new Ingredient { item = pelt, amount = 1 });
                    ArmorRepair(armor, kit, wood, quartz);
                }
            }
            BatchSceneBuilder.AddAdvancedEquipmentStrings(); newlyCreated.Clear(); AssetDatabase.SaveAssets();
        }
    }
}

