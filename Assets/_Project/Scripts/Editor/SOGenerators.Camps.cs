using Abyss.Core;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Stable camp data directory.</summary>
        public const string CampsPath = Constants.ProjectRoot + "/ScriptableObjects/Camps/";
        /// <summary>Loads all camp definitions in stable biome order.</summary>
        public static CampDefinitionSO[] LoadCamps()
        {
            CampDefinitionSO[] camps = new CampDefinitionSO[7];
            for (int i = 0; i < camps.Length; i++) camps[i] = AssetDatabase.LoadAssetAtPath<CampDefinitionSO>(CampsPath + "camp_" + i + ".asset");
            return camps;
        }
        /// <summary>Creates safe fixed camp locations without overwriting authored placements.</summary>
        public static void GenerateCampData()
        {
            GameBalanceSO balance = EnsureBalance(); AbyssLayerSO[] layers = LoadWorldLayers();
            for (int i = 0; i < layers.Length; i++)
            {
                string path = CampsPath + "camp_" + i + ".asset"; if (AssetDatabase.LoadAssetAtPath<CampDefinitionSO>(path) != null) continue;
                CampDefinitionSO camp = EnsureAsset<CampDefinitionSO>(path);
                Vector3 position = i == 0 ? new Vector3(5f, 0f, balance.ShaftRadius + 5f) : new Vector3(0f, layers[i].UpperY - balance.ShaftSegmentHeight, balance.ShaftRadius - 0.7f);
                Vector3 bottom = position + Vector3.right * 2f + Vector3.up * 0.1f;
                SerializedObject s = new SerializedObject(camp);
                s.FindProperty("campId").stringValue = "camp_" + i; s.FindProperty("nameKey").stringValue = "camp.name_" + i; s.FindProperty("layerId").intValue = i;
                s.FindProperty("position").vector3Value = position; s.FindProperty("spawnPosition").vector3Value = position + new Vector3(0f, 0.1f, -0.7f);
                s.FindProperty("ropeBottom").vector3Value = bottom; s.FindProperty("ropeTop").vector3Value = bottom + Vector3.up * (i == 0 ? 4f : 15f);
                s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(camp);
            }
            BatchSceneBuilder.AddCampStrings(); AssetDatabase.SaveAssets();
        }
    }
}
