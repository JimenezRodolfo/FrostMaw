using System;
using Abyss.Core;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Directory of fifteen stable skill definitions.</summary>
        public const string SkillsPath = Constants.ProjectRoot + "/ScriptableObjects/Skills/";
        /// <summary>Creates the GDD skills once, preserving authored costs and effects thereafter.</summary>
        [MenuItem("Tools/Abyss/Generate Skill Data")]
        public static void GenerateSkillData()
        {
            float[] magnitude = { 0.2f, 0.5f, 0.35f, 0f, 0.5f, 0.2f, 0.25f, 0.3f, 0.5f, 0.3f, 0.15f, 0.2f, 0.4f, 0f, 3f };
            SkillNodeSO[] nodes = new SkillNodeSO[SkillTreeManager.NodeCount];
            for (int i = 0; i < nodes.Length; i++)
            {
                string id = ((SkillEffect)i).ToString().ToLowerInvariant();
                string path = SkillsPath + id + ".asset";
                nodes[i] = AssetDatabase.LoadAssetAtPath<SkillNodeSO>(path);
                if (nodes[i] != null) continue;
                SkillNodeSO node = EnsureAsset<SkillNodeSO>(path); nodes[i] = node;
                SerializedObject s = new SerializedObject(node);
                s.FindProperty("skillId").stringValue = id; s.FindProperty("nameKey").stringValue = "skill." + id;
                s.FindProperty("descriptionKey").stringValue = "skill.description." + id;
                s.FindProperty("branch").enumValueIndex = i / 5; s.FindProperty("rank").intValue = i % 5;
                s.FindProperty("prerequisite").objectReferenceValue = i % 5 == 0 ? null : nodes[i - 1];
                s.FindProperty("cost").intValue = i % 5 + 1; s.FindProperty("effect").enumValueIndex = i;
                s.FindProperty("magnitude").floatValue = magnitude[i]; s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(node);
            }
            BatchSceneBuilder.AddSkillStrings(); AssetDatabase.SaveAssets();
        }
        /// <summary>Loads skills in branch and rank order without depending on asset enumeration order.</summary>
        public static SkillNodeSO[] LoadSkills()
        {
            SkillNodeSO[] nodes = new SkillNodeSO[SkillTreeManager.NodeCount];
            for (int i = 0; i < nodes.Length; i++) nodes[i] = AssetDatabase.LoadAssetAtPath<SkillNodeSO>(SkillsPath + ((SkillEffect)i).ToString().ToLowerInvariant() + ".asset");
            return nodes;
        }
    }
}
