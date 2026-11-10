using Abyss.Core;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Creates tier-six insulation and vibration-damped armor with crafting and repair recipes.</summary>
        public static void GenerateSilentEquipmentData()
        {
            GenerateLateEquipmentData(); GameBalanceSO balance = EnsureBalance();
            string path = ArmorPath + "silent_set.asset"; ArmorSetSO set = AssetDatabase.LoadAssetAtPath<ArmorSetSO>(path);
            if (set == null)
            {
                set = EnsureAsset<ArmorSetSO>(path); SerializedObject s = new SerializedObject(set); s.FindProperty("setId").stringValue = "silent";
                s.FindProperty("coldHungerReduction").floatValue = 0f; s.FindProperty("firstHypothermiaImmunity").boolValue = false; s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(set);
            }
            ItemDataSO pelt = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "apex_pelt.asset"), shard = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "crystal_shard.asset");
            ItemDataSO kit = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "repair_kit.asset"), wood = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "wood.asset"), quartz = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "quartz.asset");
            float[] warmth = { 10f, 20f, 14f, 10f, 6f }, weight = { 0.3f, 0.8f, 0.6f, 0.5f, 0.3f }, damping = { 0.05f, 0.05f, 0.25f, 0.35f, 0.05f };
            for (int i = 0; i < EquipmentComponent.SlotCount; i++)
            {
                EquipmentSlot slot = (EquipmentSlot)i; string id = "silent_" + ArmorSuffix(slot); bool fresh = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(ArmorPath + id + ".asset") == null;
                ArmorItemSO armor = Armor(id, slot, 6, warmth[i], weight[i], balance.SilentArmorDurability, set);
                if (fresh)
                {
                    SerializedObject s = new SerializedObject(armor); s.FindProperty("defense").floatValue = slot == EquipmentSlot.Torso ? 10f : 5f;
                    s.FindProperty("vibrationDampening").floatValue = damping[i]; s.FindProperty("waterproof").floatValue = 100f; s.FindProperty("grip").floatValue = slot == EquipmentSlot.Boots || slot == EquipmentSlot.Gloves ? 0.15f : 0f;
                    s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(armor);
                }
                Recipe(id, armor, 1, CraftingStation.Camp, new Ingredient { item = pelt, amount = slot == EquipmentSlot.Torso ? 4 : 2 }, new Ingredient { item = shard, amount = 2 });
                ArmorRepair(armor, kit, wood, quartz);
            }
            newlyCreated.Clear(); AssetDatabase.SaveAssets();
        }
    }
}
