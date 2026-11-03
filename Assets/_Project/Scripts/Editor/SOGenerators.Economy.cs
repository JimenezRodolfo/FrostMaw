using Abyss.Core;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Stable city trader data directory.</summary>
        public const string TradersPath = Constants.ProjectRoot + "/ScriptableObjects/Traders/";
        /// <summary>Creates city service catalogs only when missing.</summary>
        public static void GenerateEconomyData()
        {
            string[] ids = { "merchant", "smith", "tailor", "cartographer", "elder" };
            for (int i = 0; i < ids.Length; i++)
            {
                string path = TradersPath + ids[i] + ".asset";
                if (AssetDatabase.LoadAssetAtPath<TraderDefinitionSO>(path) != null) continue;
                TraderDefinitionSO trader = EnsureAsset<TraderDefinitionSO>(path); SerializedObject s = new SerializedObject(trader);
                s.FindProperty("traderId").stringValue = ids[i]; s.FindProperty("kind").enumValueIndex = i;
                s.FindProperty("nameKey").stringValue = "npc." + ids[i]; s.FindProperty("greetingKey").stringValue = "dialogue." + ids[i];
                if (i == 0)
                {
                    string[] items = { "water", "cooked_meat", "bandage", "piton", "pickaxe", "wolf_pelt", "wood", "quartz", "city_head", "city_torso", "city_legs", "city_boots", "city_gloves" };
                    int[] costs = { 5, 8, 10, 4, 40, 12, 3, 4, 10, 20, 15, 12, 8 };
                    SerializedProperty offers = s.FindProperty("offers"); offers.arraySize = items.Length;
                    for (int j = 0; j < items.Length; j++)
                    {
                        SerializedProperty offer = offers.GetArrayElementAtIndex(j);
                        offer.FindPropertyRelative("item").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ItemDataSO>((items[j].StartsWith("city_", System.StringComparison.Ordinal) ? ArmorPath : ItemsPath) + items[j] + ".asset");
                        offer.FindPropertyRelative("amount").intValue = 1; offer.FindPropertyRelative("price").intValue = costs[j];
                    }
                }
                s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(trader);
            }
            BatchSceneBuilder.AddEconomyStrings(); AssetDatabase.SaveAssets();
        }
    }
}

