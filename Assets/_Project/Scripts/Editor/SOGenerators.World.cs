using Abyss.Systems;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Loads Hub and all six biome definitions in depth order.</summary>
        public static AbyssLayerSO[] LoadWorldLayers()
        {
            string[] ids = { "hub", "gorge", "jungle", "basin", "caverns", "meadow", "heartbeat" };
            AbyssLayerSO[] result = new AbyssLayerSO[ids.Length];
            for (int i = 0; i < ids.Length; i++) result[i] = AssetDatabase.LoadAssetAtPath<AbyssLayerSO>(LayersPath + ids[i] + ".asset");
            return result;
        }
        /// <summary>Creates all GDD biome bounds and insulation requirements without replacing authored values.</summary>
        [MenuItem("Tools/Abyss/Generate World Data")]
        public static void GenerateWorldData()
        {
            GenerateEquipmentData();
            ColdLayer("jungle", 2, -300f, -700f, 50f);
            bool newBasin = AssetDatabase.LoadAssetAtPath<AbyssLayerSO>(LayersPath + "basin.asset") == null;
            ColdLayer("basin", 3, -700f, -1200f, 0f);
            if (newBasin)
            {
                AbyssLayerSO basin = AssetDatabase.LoadAssetAtPath<AbyssLayerSO>(LayersPath + "basin.asset");
                SerializedObject s = new SerializedObject(basin);
                s.FindProperty("cold").FindPropertyRelative("heatRequired").floatValue = 80f;
                s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(basin);
            }
            ColdLayer("caverns", 4, -1200f, -1800f, 40f);
            ColdLayer("meadow", 5, -1800f, -2400f, 30f);
            ColdLayer("heartbeat", 6, -2400f, -3000f, 60f);
            AbyssLayerSO[] worldLayers = LoadWorldLayers();
            BiomeHazards[] hazards = { BiomeHazards.None, BiomeHazards.Ice, BiomeHazards.Rain, BiomeHazards.Heat | BiomeHazards.Sandstorm, BiomeHazards.Crystal, BiomeHazards.None, BiomeHazards.Darkness };
            for (int i = 0; i < worldLayers.Length; i++)
            {
                if (worldLayers[i].HazardDataVersion >= 1) continue;
                SerializedObject data = new SerializedObject(worldLayers[i]);
                data.FindProperty("hazards").intValue = (int)hazards[i]; data.FindProperty("hazardDataVersion").intValue = 1;
                data.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(worldLayers[i]);
            }
            bool newCrystal = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(NodesPath + "crystal.asset") == null;
            Node("crystal", AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "quartz.asset"), ToolKind.Pickaxe, 0, 30, 0f, "survival.mine");
            if (newCrystal)
            {
                ResourceNodeSO node = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(NodesPath + "crystal.asset");
                SerializedObject data = new SerializedObject(node); data.FindProperty("crystal").boolValue = true;
                data.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(node);
            }
            BatchSceneBuilder.AddWorldStrings(); AssetDatabase.SaveAssets();
        }
    }
}


