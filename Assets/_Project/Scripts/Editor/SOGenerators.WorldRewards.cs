using Abyss.Systems;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Creates one stable relic identity and harvest definition per deep biome.</summary>
        public static void GenerateWorldRewards()
        {
            GenerateAdvancedEquipmentData();
            for (int i = 1; i <= 6; i++)
            {
                string id = i == 4 ? "memory_prism" : "layer_" + i + "_relic";
                RelicItemSO relic = Item<RelicItemSO>(id, 1f);
                Node("layer_" + i + "_relic", relic, ToolKind.Pickaxe, 1, 3, 0f, "survival.mine");
            }
            newlyCreated.Clear(); AssetDatabase.SaveAssets();
        }
    }
}
