using Abyss.AI;
using Abyss.Core;
using UnityEditor;
namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Colossus definition directory.</summary>
        public const string TitansPath = Constants.ProjectRoot + "/ScriptableObjects/Titans/";

        /// <summary>Creates the five per-layer colossi (layers 1-5) without overwriting tuned assets.</summary>
        public static void GenerateTitanData()
        {
            string[] ids = { "frost_mammoth", "canopy_serpent", "sand_leviathan", "crystal_spider", "corolla_stag" };
            float[] health = { 900f, 800f, 1000f, 950f, 1100f };
            float[] damage = { 40f, 34f, 45f, 38f, 42f };
            float[] speed = { 2.6f, 0f, 3.2f, 3.6f, 4.5f };          // the serpent is rooted in its coil and strikes
            float[] detect = { 18f, 20f, 22f, 20f, 24f };
            float[] reach = { 5.5f, 9f, 7f, 6f, 6f };
            float[] slam = { 4.5f, 3.5f, 5f, 4f, 4.5f };
            float[] windup = { 1.4f, 1f, 1.5f, 1.2f, 1.1f };
            float[] recover = { 2f, 1.6f, 2.4f, 1.8f, 1.6f };
            bool[] status = { false, true, true, true, true };
            SurvivalStatus[] statuses = { SurvivalStatus.Bleeding, SurvivalStatus.Poison, SurvivalStatus.Bleeding, SurvivalStatus.Poison, SurvivalStatus.Bleeding };
            float[] radius = { 2.4f, 2.2f, 2.2f, 2.6f, 1.8f };
            float[] height = { 5.5f, 6f, 4.6f, 5.4f, 6.5f };
            float[] scale = { 1f, 1f, 0.75f, 1f, 1f };              // a 14 m leviathan would not fit the 24 m shaft
            float[] sink = { 0f, 0f, 1.1f, 0f, 0f };                // swims half-buried in the basin sand
            for (int i = 0; i < ids.Length; i++)
            {
                string path = TitansPath + ids[i] + ".asset";
                if (AssetDatabase.LoadAssetAtPath<TitanDefinitionSO>(path) != null) continue;
                TitanDefinitionSO data = EnsureAsset<TitanDefinitionSO>(path); SerializedObject s = new SerializedObject(data);
                s.FindProperty("modelId").stringValue = ids[i]; s.FindProperty("nameKey").stringValue = "titan." + ids[i]; s.FindProperty("layer").intValue = i + 1;
                s.FindProperty("health").floatValue = health[i]; s.FindProperty("damage").floatValue = damage[i]; s.FindProperty("speed").floatValue = speed[i];
                s.FindProperty("detectRadius").floatValue = detect[i]; s.FindProperty("reach").floatValue = reach[i]; s.FindProperty("slamRadius").floatValue = slam[i];
                s.FindProperty("windup").floatValue = windup[i]; s.FindProperty("recover").floatValue = recover[i];
                s.FindProperty("appliesStatus").boolValue = status[i]; s.FindProperty("status").enumValueIndex = (int)statuses[i]; s.FindProperty("statusSeconds").floatValue = 7f;
                s.FindProperty("capsuleRadius").floatValue = radius[i]; s.FindProperty("capsuleHeight").floatValue = height[i];
                s.FindProperty("modelScale").floatValue = scale[i]; s.FindProperty("modelSink").floatValue = sink[i];
                s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
