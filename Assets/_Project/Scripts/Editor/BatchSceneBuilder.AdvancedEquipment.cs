using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static void BuildAdvancedArmorVisuals(Transform player, UIThemeSO theme)
        {
            ArmorVisuals visual = player.GetComponent<ArmorVisuals>(); SerializedObject binding = new SerializedObject(visual); SerializedProperty views = binding.FindProperty("variants");
            int offset = views.arraySize; views.arraySize += 10;
            for (int tier = 2; tier <= 3; tier++) for (int i = 0; i < EquipmentComponent.SlotCount; i++)
            {
                ArmorItemSO data = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + (tier == 2 ? "resin_" : "chitin_") + SOGenerators.ArmorSuffix((EquipmentSlot)i) + ".asset");
                GameObject intact = ArmorPlaceholder(data, false, theme), worn = ArmorPlaceholder(data, true, theme); SerializedObject armor = new SerializedObject(data);
                if (data.IntactMesh == null || AssetDatabase.GetAssetPath(data.IntactMesh).Contains("/Placeholders/")) armor.FindProperty("intactMesh").objectReferenceValue = intact;
                if (data.WornMesh == null || AssetDatabase.GetAssetPath(data.WornMesh).Contains("/Placeholders/")) armor.FindProperty("wornMesh").objectReferenceValue = worn;
                armor.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(data);
                GameObject full = (GameObject)PrefabUtility.InstantiatePrefab(data.IntactMesh, player), damaged = (GameObject)PrefabUtility.InstantiatePrefab(data.WornMesh, player); full.SetActive(false); damaged.SetActive(false);
                SerializedProperty entry = views.GetArrayElementAtIndex(offset++); entry.FindPropertyRelative("definition").objectReferenceValue = data; entry.FindPropertyRelative("intact").objectReferenceValue = full; entry.FindPropertyRelative("worn").objectReferenceValue = damaged;
            }
            binding.ApplyModifiedPropertiesWithoutUndo();
        }
        /// <summary>Adds localized advanced armor, materials and all matching crafting/repair names.</summary>
        public static void AddAdvancedEquipmentStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath); SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            AddEntry(e, "item.resin", "Resina de la selva", "Jungle resin"); AddEntry(e, "description.resin", "Material impermeable cosechado con cuchillo en la selva.", "Waterproof material harvested with a knife in the jungle.");
            AddEntry(e, "item.chitin", "Quitina fósil", "Fossil chitin"); AddEntry(e, "description.chitin", "Placas de caparazón extraídas con un pico en la caldera.", "Shell plates extracted with a pickaxe in the basin.");
            string[] parts = { "Capucha", "Chaqueta", "Pantalón", "Botas", "Guantes" }, english = { "Hood", "Jacket", "Trousers", "Boots", "Gloves" };
            for (int tier = 2; tier <= 3; tier++) for (int i = 0; i < EquipmentComponent.SlotCount; i++)
            {
                string id = (tier == 2 ? "resin_" : "chitin_") + SOGenerators.ArmorSuffix((EquipmentSlot)i);
                string es = parts[i] + (tier == 2 ? " de resina" : " de quitina"), en = (tier == 2 ? "Resin " : "Chitin ") + english[i];
                AddEntry(e, "item." + id, es, en); AddEntry(e, "description." + id, tier == 2 ? "Impermeable. Conserva su aislamiento incluso con Mojado." : "Resiste el calor. La capucha protege de la arena mientras está intacta.", tier == 2 ? "Waterproof. Retains insulation even while Wet." : "Resists heat. An unbroken hood protects against blowing sand.");
                AddEntry(e, "recipe." + id, "Confeccionar " + es, "Tailor " + en); AddEntry(e, "recipe.repair_" + id + "_camp", "Reparación de campamento: " + es, "Camp repair: " + en); AddEntry(e, "recipe.repair_" + id + "_forge", "Reparación de ciudad: " + es, "City repair: " + en);
            }
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
