using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static void BuildSilentEquipment(Transform player, UIThemeSO theme)
        {
            SerializedObject binding = new SerializedObject(player.GetComponent<ArmorVisuals>()); SerializedProperty variants = binding.FindProperty("variants"); int next = variants.arraySize; variants.arraySize += EquipmentComponent.SlotCount;
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath); SerializedObject strings = new SerializedObject(table); SerializedProperty e = strings.FindProperty("entries");
            string[] es = { "Capucha", "Torso", "Pantalón", "Botas", "Guantes" }, en = { "Hood", "Torso", "Trousers", "Boots", "Gloves" };
            for (int i = 0; i < EquipmentComponent.SlotCount; i++)
            {
                string id = "silent_" + SOGenerators.ArmorSuffix((EquipmentSlot)i); ArmorItemSO data = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + id + ".asset");
                GameObject intact = ArmorPlaceholder(data, false, theme), worn = ArmorPlaceholder(data, true, theme); SerializedObject item = new SerializedObject(data);
                if (data.IntactMesh == null || AssetDatabase.GetAssetPath(data.IntactMesh).Contains("/Placeholders/")) item.FindProperty("intactMesh").objectReferenceValue = intact;
                if (data.WornMesh == null || AssetDatabase.GetAssetPath(data.WornMesh).Contains("/Placeholders/")) item.FindProperty("wornMesh").objectReferenceValue = worn;
                item.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(data);
                GameObject full = (GameObject)PrefabUtility.InstantiatePrefab(data.IntactMesh, player), damaged = (GameObject)PrefabUtility.InstantiatePrefab(data.WornMesh, player); full.SetActive(false); damaged.SetActive(false);
                SerializedProperty entry = variants.GetArrayElementAtIndex(next++); entry.FindPropertyRelative("definition").objectReferenceValue = data; entry.FindPropertyRelative("intact").objectReferenceValue = full; entry.FindPropertyRelative("worn").objectReferenceValue = damaged;
                AddEntry(e, "item." + id, es[i] + " del abismo silente", "Silent Abyss " + en[i]); AddEntry(e, "recipe." + id, "Confeccionar: " + es[i] + " silente", "Tailor Silent " + en[i]);
                AddEntry(e, "description." + id, "Aislamiento impermeable. Botas y pantalón amortiguan las vibraciones. Set completo: 60 de calor y 75% de amortiguación.", "Waterproof insulation. Boots and trousers damp vibration. Full set: 60 warmth and 75% damping.");
                AddEntry(e, "recipe.repair_" + id + "_camp", "Reparar en campamento: " + es[i] + " silente", "Camp repair: Silent " + en[i]); AddEntry(e, "recipe.repair_" + id + "_forge", "Reparar en ciudad: " + es[i] + " silente", "City repair: Silent " + en[i]);
            }
            binding.ApplyModifiedPropertiesWithoutUndo(); strings.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
