using System;
using System.Collections.Generic;
using System.IO;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        /// <summary>Cumulative Batch 5 combat, wildlife and progression scene.</summary>
        public const string Batch5ScenePath = Constants.ProjectRoot + "/Scenes/Batch5_Wildlife.unity";
        private const string SkillsRoot = "__Batch5Generated";
        /// <summary>Builds the complete Batch 5 playable, including all earlier batches.</summary>
        [MenuItem("Tools/Abyss/Build Batch 5 Playable")]
        public static void BuildBatch5() => UIBuilder.PrepareResources(BuildBatch5Ready, Debug.LogException);
        /// <summary>Rebuilds the cumulative scene with automatic skill bindings.</summary>
        public static void BuildBatch5Ready()
        {
            GenerateCombatData(); SOGenerators.GenerateWildlifeData(); SOGenerators.GenerateLateEquipmentData(); BuildBatch4Ready(); SOGenerators.GenerateSkillData(); AddCombatStrings(); AddWildlifeStrings(); AddLateEquipmentStrings();
            Scene source = SceneManager.GetSceneByPath(Batch4ScenePath), scene = SceneManager.GetSceneByPath(Batch5ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) scene = File.Exists(Batch5ScenePath) ? EditorSceneManager.OpenScene(Batch5ScenePath, OpenSceneMode.Additive) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            foreach (GameObject root in scene.GetRootGameObjects()) if (root.name == SkillsRoot) UnityEngine.Object.DestroyImmediate(root);
            GameObject generated = UnityEngine.Object.Instantiate(FindRoot(source, WorldRoot)); generated.name = SkillsRoot;
            SceneManager.MoveGameObjectToScene(generated, scene);
            Transform player = generated.GetComponentInChildren<ThirdPersonClimbController>(true).transform;
            GameBalanceSO balance = SOGenerators.EnsureBalance(); UIThemeSO theme = AssetDatabase.LoadAssetAtPath<UIThemeSO>(UIBuilder.ThemePath);
            GameObject shrine = Primitive("ResonanceShrine", PrimitiveType.Cylinder, generated.transform,
                new Vector3(-6f, 0.6f, balance.ShaftRadius + 4f), new Vector3(1.2f, 0.6f, 1.2f), EnsureMaterial("ResonanceShrine", theme.Accent), Constants.InteractableLayer);
            BuildLateEquipment(generated, player, balance, theme);
            BuildCombat(generated, player, balance, theme);
            BuildWildlife(generated, player, balance, theme);
            CraftingManager crafting = player.GetComponent<CraftingManager>(); CraftingRecipeSO[] recipes = new CraftingRecipeSO[crafting.RecipeCount];
            List<ItemDataSO> materials = new List<ItemDataSO>();
            for (int i = 0; i < recipes.Length; i++)
            {
                recipes[i] = crafting.GetRecipe(i);
                for (int j = 0; j < recipes[i].IngredientCount; j++)
                {
                    ItemDataSO material = recipes[i].GetIngredient(j).item;
                    if (material != null && material.MaxDurability <= 0f && !materials.Contains(material)) materials.Add(material);
                }
            }
            materials.Sort((a, b) => string.CompareOrdinal(a.ItemId, b.ItemId));
            SkillTreeManager skills = player.gameObject.AddComponent<SkillTreeManager>();
            skills.Configure(balance, SOGenerators.LoadSkills(), player.GetComponent<PlayerStatsModifier>(), player.GetComponent<EconomyComponent>(),
                player.GetComponent<InventoryComponent>(), player.GetComponent<VitalsComponent>(), crafting, shrine.transform, recipes, materials.ToArray());
            BuildSkillPresentation(generated, player, skills, balance, theme);
            if (!skills.ValidDefinitions()) throw new InvalidOperationException("Invalid skill data.");
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, Batch5ScenePath);
            List<EditorBuildSettingsScene> builds = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!builds.Exists(entry => entry.path == Batch5ScenePath)) { builds.Add(new EditorBuildSettingsScene(Batch5ScenePath, true)); EditorBuildSettings.scenes = builds.ToArray(); }
            EditorSceneManager.CloseScene(source, true); EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Batch5ScenePath); AssetDatabase.SaveAssets();
        }
        /// <summary>Validates two cumulative builds and all inherited project contracts in an isolated editor.</summary>
        public static void RunBatch5Validation()
        {
            try
            {
                BuildBatch5Ready();
                int count = FindRoot(SceneManager.GetSceneByPath(Batch5ScenePath), SkillsRoot).GetComponentsInChildren<Transform>(true).Length;
                string guid = AssetDatabase.AssetPathToGUID(Batch5ScenePath); int scenes = EditorBuildSettings.scenes.Length;
                BuildBatch5Ready();
                if (count != FindRoot(SceneManager.GetSceneByPath(Batch5ScenePath), SkillsRoot).GetComponentsInChildren<Transform>(true).Length
                    || guid != AssetDatabase.AssetPathToGUID(Batch5ScenePath) || scenes != EditorBuildSettings.scenes.Length) throw new InvalidOperationException("Batch 5 generation is not idempotent.");
                int errors = ProjectValidator.Validate(); if (errors != 0) throw new InvalidOperationException("Project validation errors: " + errors);
                File.WriteAllText("Batch5Validation.txt", "PASS: two cumulative builds preserve scene GUID, hierarchy and build scene count; inherited project validation passes."); EditorApplication.Exit(0);
            }
            catch (Exception exception) { Debug.LogException(exception); File.WriteAllText("Batch5Validation.txt", exception.ToString()); EditorApplication.Exit(1); }
        }
    }
}
