using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static void BuildLateEquipment(GameObject generated, Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            ArmorVisuals visual = player.GetComponent<ArmorVisuals>(); SerializedObject binding = new SerializedObject(visual); SerializedProperty variants = binding.FindProperty("variants"); int next = variants.arraySize; variants.arraySize += 10;
            for (int tier = 4; tier <= 5; tier++) for (int i = 0; i < EquipmentComponent.SlotCount; i++)
            {
                ArmorItemSO data = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + (tier == 4 ? "crystal_" : "hunter_") + SOGenerators.ArmorSuffix((EquipmentSlot)i) + ".asset");
                GameObject intact = ArmorPlaceholder(data, false, theme), worn = ArmorPlaceholder(data, true, theme); SerializedObject item = new SerializedObject(data);
                if (data.IntactMesh == null || AssetDatabase.GetAssetPath(data.IntactMesh).Contains("/Placeholders/")) item.FindProperty("intactMesh").objectReferenceValue = intact;
                if (data.WornMesh == null || AssetDatabase.GetAssetPath(data.WornMesh).Contains("/Placeholders/")) item.FindProperty("wornMesh").objectReferenceValue = worn;
                item.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(data);
                GameObject full = (GameObject)PrefabUtility.InstantiatePrefab(data.IntactMesh, player), damaged = (GameObject)PrefabUtility.InstantiatePrefab(data.WornMesh, player); full.SetActive(false); damaged.SetActive(false);
                SerializedProperty entry = variants.GetArrayElementAtIndex(next++); entry.FindPropertyRelative("definition").objectReferenceValue = data; entry.FindPropertyRelative("intact").objectReferenceValue = full; entry.FindPropertyRelative("worn").objectReferenceValue = damaged;
            }
            binding.ApplyModifiedPropertiesWithoutUndo();
            DepthNode("CrystalShardDeposit", "crystal_shard", generated.transform, SOGenerators.LoadCamps()[4].Position + new Vector3(2.05f, 0.55f, 0f), player, balance, theme, theme.LayerAccent(4));
        }
        private static void AddLateEquipmentStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath); SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            string[] es = { "Capucha", "Coraza", "Pantalón", "Botas", "Guantes" }, en = { "Hood", "Torso", "Trousers", "Boots", "Gloves" };
            for (int tier = 4; tier <= 5; tier++) for (int i = 0; i < EquipmentComponent.SlotCount; i++)
            {
                string id = (tier == 4 ? "crystal_" : "hunter_") + SOGenerators.ArmorSuffix((EquipmentSlot)i), title = es[i] + (tier == 4 ? " cristalinos" : " de cazador ligero"), english = (tier == 4 ? "Crystal " : "Light Hunter ") + en[i];
                AddEntry(e, "item." + id, title, english); AddEntry(e, "recipe." + id, "Confeccionar " + title, "Tailor " + english);
                AddEntry(e, "description." + id, tier == 4 ? "Defensa alta. Torso y guantes reducen desgaste al minar cristal. Set 3/5: defensa adicional." : "Poco peso y alta resistencia a hemorragias. Set 3/5: resistencia adicional.", tier == 4 ? "High defense. Torso and gloves reduce crystal mining wear. 3/5-piece set: extra defense." : "Low weight and high bleeding resistance. 3/5-piece set: extra resistance.");
                AddEntry(e, "recipe.repair_" + id + "_camp", "Reparación de campamento: " + title, "Camp repair: " + english); AddEntry(e, "recipe.repair_" + id + "_forge", "Reparación de ciudad: " + title, "City repair: " + english);
            }
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
