using Abyss.Core;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Creates all ten deep-layer armor pieces, matching bonuses and crafting/repair recipes without resetting authored values.</summary>
        public static void GenerateLateEquipmentData()
        {
            GenerateAdvancedEquipmentData(); GameBalanceSO balance = EnsureBalance();
            ItemDataSO shard = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "crystal_shard.asset"), apex = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "apex_pelt.asset");
            ItemDataSO wood = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "wood.asset"), quartz = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "quartz.asset"), kit = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "repair_kit.asset");
            ItemDataSO resin = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "resin.asset"), chitin = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "chitin.asset");
            float[] crystalWarmth = { 8f, 15f, 10f, 8f, 4f }, hunterWarmth = { 6f, 14f, 10f, 6f, 4f };
            float[] crystalWeight = { 0.7f, 3f, 2f, 1.5f, 0.5f }, hunterWeight = { 0.2f, 0.65f, 0.4f, 0.35f, 0.2f }, defense = { 10f, 20f, 15f, 10f, 10f };
            for (int tier = 4; tier <= 5; tier++)
            {
                string prefix = tier == 4 ? "crystal" : "hunter", path = ArmorPath + prefix + "_set.asset";
                ArmorSetSO set = AssetDatabase.LoadAssetAtPath<ArmorSetSO>(path);
                if (set == null)
                {
                    set = EnsureAsset<ArmorSetSO>(path); SerializedObject s = new SerializedObject(set);
                    s.FindProperty("setId").stringValue = prefix; s.FindProperty("coldHungerReduction").floatValue = 0f; s.FindProperty("firstHypothermiaImmunity").boolValue = false;
                    s.FindProperty("minorDefense").floatValue = tier == 4 ? 8f : 0f; s.FindProperty("majorDefense").floatValue = tier == 4 ? 12f : 0f;
                    s.FindProperty("minorBleedResist").floatValue = tier == 5 ? 0.1f : 0f; s.FindProperty("majorBleedResist").floatValue = tier == 5 ? 0.1f : 0f;
                    s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(set);
                }
                for (int i = 0; i < EquipmentComponent.SlotCount; i++)
                {
                    EquipmentSlot slot = (EquipmentSlot)i; string id = prefix + "_" + ArmorSuffix(slot); bool fresh = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(ArmorPath + id + ".asset") == null;
                    ArmorItemSO armor = Armor(id, slot, tier, tier == 4 ? crystalWarmth[i] : hunterWarmth[i], tier == 4 ? crystalWeight[i] : hunterWeight[i], tier == 4 ? balance.CrystalArmorDurability : balance.HunterArmorDurability, set);
                    if (fresh)
                    {
                        SerializedObject s = new SerializedObject(armor); s.FindProperty("defense").floatValue = tier == 4 ? defense[i] : (slot == EquipmentSlot.Torso ? 8f : 4f);
                        s.FindProperty("bleedResist").floatValue = tier == 5 ? 0.13f : 0.02f; s.FindProperty("waterproof").floatValue = 0f;
                        s.FindProperty("crystalWearReduction").floatValue = tier == 4 ? (slot == EquipmentSlot.Torso ? 0.25f : slot == EquipmentSlot.Gloves ? 0.15f : 0f) : 0f;
                        s.FindProperty("grip").floatValue = slot == EquipmentSlot.Boots || slot == EquipmentSlot.Gloves ? 0.1f : 0f;
                        s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(armor);
                    }
                    Recipe(id, armor, 1, CraftingStation.Camp, new Ingredient { item = tier == 4 ? shard : apex, amount = slot == EquipmentSlot.Torso ? 4 : 2 }, new Ingredient { item = tier == 4 ? chitin : resin, amount = 2 });
                    ArmorRepair(armor, kit, wood, quartz);
                }
            }
            newlyCreated.Clear(); AssetDatabase.SaveAssets();
        }
    }
}
