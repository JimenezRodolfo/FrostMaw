using System;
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
        /// <summary>Cumulative Batch 3 equipment and temperature scene.</summary>
        public const string Batch3ScenePath = Constants.ProjectRoot + "/Scenes/Batch3_Equipment.unity";
        /// <summary>Fully wired clothing, temperature, survival and traversal rig.</summary>
        public const string Batch3PlayerPath = Constants.ProjectRoot + "/Prefabs/Player/Batch3PlayerRig.prefab";
        private const string EquipmentRoot = "__Batch3Generated";
        /// <summary>Rebuilds the complete Batch 3 playable slice without duplicating its generated hierarchy.</summary>
        [MenuItem("Tools/Abyss/Build Batch 3 Playable")]
        public static void BuildBatch3() => UIBuilder.PrepareResources(BuildBatch3Ready, Debug.LogException);
        /// <summary>Synchronously creates data, corrected geometry, distinguishable training assets and the two-tab equipment UI.</summary>
        public static void BuildBatch3Ready()
        {
            UIBuilder.RebuildReady(); BuildReady(); BuildBatch2Ready(); SOGenerators.GenerateEquipmentData();
            GameBalanceSO balance = SOGenerators.EnsureBalance(); UIThemeSO theme = AssetDatabase.LoadAssetAtPath<UIThemeSO>(UIBuilder.ThemePath);
            PlaceholderAssets.BindIcons(theme);
            Scene source = SceneManager.GetSceneByPath(Batch2ScenePath);
            Scene scene = SceneManager.GetSceneByPath(Batch3ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                scene = File.Exists(Batch3ScenePath) ? EditorSceneManager.OpenScene(Batch3ScenePath, OpenSceneMode.Additive) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            GameObject[] roots = scene.GetRootGameObjects(); for (int i = 0; i < roots.Length; i++) if (roots[i].name == EquipmentRoot) UnityEngine.Object.DestroyImmediate(roots[i]);
            GameObject generated = UnityEngine.Object.Instantiate(FindRoot(source, SurvivalRoot)); generated.name = EquipmentRoot; SceneManager.MoveGameObjectToScene(generated, scene);
            Transform old = generated.transform.Find("Batch2PlayerRig"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Batch2PlayerPath), scene);
            PrefabUtility.UnpackPrefabInstance(rig, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); rig.name = "Batch3PlayerRig";
            Transform player = rig.GetComponentInChildren<ThirdPersonClimbController>(true).transform;
            PlayerStatsModifier stats = player.GetComponent<PlayerStatsModifier>(); InventoryComponent inventory = player.GetComponent<InventoryComponent>();
            VitalsComponent vitals = player.GetComponent<VitalsComponent>(); CraftingManager crafting = player.GetComponent<CraftingManager>();
            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDataSO", new[] { SOGenerators.ItemsPath.TrimEnd('/'), SOGenerators.ArmorPath.TrimEnd('/') });
            ItemDataSO[] catalog = new ItemDataSO[itemGuids.Length]; for (int i = 0; i < catalog.Length; i++) catalog[i] = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(itemGuids[i]));
            Array.Sort(catalog, (a, b) => string.CompareOrdinal(a.ItemId, b.ItemId));
            SerializedObject backpack = new SerializedObject(inventory); SerializedProperty items = backpack.FindProperty("catalog"); items.arraySize = catalog.Length;
            for (int i = 0; i < catalog.Length; i++) items.GetArrayElementAtIndex(i).objectReferenceValue = catalog[i]; backpack.ApplyModifiedPropertiesWithoutUndo();
            ArmorItemSO[] starter = new ArmorItemSO[EquipmentComponent.SlotCount]; for (int i = 0; i < starter.Length; i++) starter[i] = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + "city_" + SOGenerators.ArmorSuffix((EquipmentSlot)i) + ".asset");
            EquipmentComponent equipment = player.gameObject.AddComponent<EquipmentComponent>(); equipment.Configure(balance, inventory, stats, starter);
            AbyssLayerSO[] layers = { AssetDatabase.LoadAssetAtPath<AbyssLayerSO>(SOGenerators.LayersPath + "hub.asset"), AssetDatabase.LoadAssetAtPath<AbyssLayerSO>(SOGenerators.LayersPath + "gorge.asset") };
            player.gameObject.AddComponent<TemperatureComponent>().Configure(balance, equipment, stats, vitals, layers);
            string[] recipeGuids = AssetDatabase.FindAssets("t:CraftingRecipeSO", new[] { SOGenerators.RecipesPath.TrimEnd('/') });
            CraftingRecipeSO[] recipes = new CraftingRecipeSO[recipeGuids.Length]; for (int i = 0; i < recipes.Length; i++) recipes[i] = AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>(AssetDatabase.GUIDToAssetPath(recipeGuids[i]));
            Array.Sort(recipes, (a, b) => string.CompareOrdinal(a.NameKey, b.NameKey)); crafting.Configure(inventory, vitals, recipes);
            BuildArmorVisuals(player, equipment, balance, theme); BuildEquipmentUI(rig, theme, balance, equipment, inventory, crafting);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(rig, Batch3PlayerPath); UnityEngine.Object.DestroyImmediate(rig);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene); instance.transform.SetParent(generated.transform, true);
            ImproveWorldPlaceholders(generated.transform, theme, balance);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = theme.LayerAccent(0) * 0.65f;
            RenderSettings.fog = true; RenderSettings.fogColor = theme.LayerAccent(1); RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = balance.ShaftRadius * 2f; RenderSettings.fogEndDistance = balance.ShaftRadius * 12f;
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, Batch3ScenePath); AssetDatabase.SaveAssets();
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Batch3ScenePath);
            // Keep a single rendered playable scene, preserving the saved previous batches.
            Scene first = SceneManager.GetSceneByPath(Batch1ScenePath); if (first.IsValid() && first.isLoaded) EditorSceneManager.CloseScene(first, true);
            if (source.IsValid() && source.isLoaded) EditorSceneManager.CloseScene(source, true);
            Debug.Log("Abyss: Batch 3 equipment scene built.");
        }
        /// <summary>Builds twice and exits with a failing status for non-idempotent output or incomplete contracts.</summary>
        public static void RunBatch3()
        {
            try
            {
                BuildBatch3Ready(); string guid = AssetDatabase.AssetPathToGUID(Batch3PlayerPath);
                int before = FindRoot(SceneManager.GetSceneByPath(Batch3ScenePath), EquipmentRoot).GetComponentsInChildren<Transform>(true).Length;
                BuildBatch3Ready(); int after = FindRoot(SceneManager.GetSceneByPath(Batch3ScenePath), EquipmentRoot).GetComponentsInChildren<Transform>(true).Length;
                if (before != after || guid != AssetDatabase.AssetPathToGUID(Batch3PlayerPath)) throw new InvalidOperationException("Batch 3 generation changed prefab identity or duplicated objects.");
                int errors = ProjectValidator.Validate(); if (errors != 0) throw new InvalidOperationException("Project validation errors: " + errors);
                Batch3ProjectValidator.ValidateGeometry(SceneManager.GetSceneByPath(Batch3ScenePath));
                File.WriteAllText("Batch3Validation.txt", "PASS: full project references, cold gear, two tabs, atomic repair, stable GUID/hierarchy and nonoverlapping ground geometry."); EditorApplication.Exit(0);
            }
            catch (Exception exception) { Debug.LogException(exception); File.WriteAllText("Batch3Validation.txt", exception.ToString()); EditorApplication.Exit(1); }
        }
    }
}
