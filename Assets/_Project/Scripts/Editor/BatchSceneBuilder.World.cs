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
        /// <summary>Cumulative Batch 4 scene; later steps add weather, camps and merchants.</summary>
        public const string Batch4ScenePath = Constants.ProjectRoot + "/Scenes/Batch4_World.unity";
        /// <summary>Complete Batch 4 rig with all biome definitions.</summary>
        public const string Batch4PlayerPath = Constants.ProjectRoot + "/Prefabs/Player/Batch4PlayerRig.prefab";
        /// <summary>Directory of independently loaded additive world scenes.</summary>
        public const string WorldSegmentsPath = Constants.ProjectRoot + "/Scenes/WorldSegments/";
        private const string WorldRoot = "__Batch4Generated";
        /// <summary>Builds the cumulative Batch 4 implementation available at the saved checkpoint.</summary>
        [MenuItem("Tools/Abyss/Build Batch 4 Playable")]
        public static void BuildBatch4() => UIBuilder.PrepareResources(BuildBatch4Ready, Debug.LogException);
        /// <summary>Builds all previous systems plus the 3000 m additive streamed shaft.</summary>
        public static void BuildBatch4Ready()
        {
            SOGenerators.GenerateWorldRewards(); BuildBatch3Ready(); SOGenerators.GenerateWorldData(); SOGenerators.GenerateCampData(); SOGenerators.GenerateEconomyData(); AddPresentationStrings(); AddCompletionStrings();
            GameBalanceSO balance = SOGenerators.EnsureBalance();
            UIThemeSO theme = AssetDatabase.LoadAssetAtPath<UIThemeSO>(UIBuilder.ThemePath);
            AbyssLayerSO[] layers = SOGenerators.LoadWorldLayers();
            Scene source = SceneManager.GetSceneByPath(Batch3ScenePath);
            Scene scene = SceneManager.GetSceneByPath(Batch4ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                scene = File.Exists(Batch4ScenePath) ? EditorSceneManager.OpenScene(Batch4ScenePath, OpenSceneMode.Additive)
                    : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++) if (roots[i].name == WorldRoot) UnityEngine.Object.DestroyImmediate(roots[i]);
            GameObject generated = UnityEngine.Object.Instantiate(FindRoot(source, EquipmentRoot)); generated.name = WorldRoot;
            SceneManager.MoveGameObjectToScene(generated, scene);
            Transform world = generated.transform.Find("SegmentedWorld");
            for (int i = world.childCount - 1; i >= 0; i--)
            {
                Transform child = world.GetChild(i);
                if (child.name.StartsWith("ShaftSegment_", StringComparison.Ordinal) || child.name == "BottomPlatform")
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
            Transform oldRig = generated.transform.Find("Batch3PlayerRig"); UnityEngine.Object.DestroyImmediate(oldRig.gameObject);
            GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Batch3PlayerPath), scene);
            PrefabUtility.UnpackPrefabInstance(rig, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); rig.name = "Batch4PlayerRig";
            Transform player = rig.GetComponentInChildren<ThirdPersonClimbController>(true).transform;
            player.GetComponent<TemperatureComponent>().Configure(balance, player.GetComponent<EquipmentComponent>(), player.GetComponent<PlayerStatsModifier>(), player.GetComponent<VitalsComponent>(), layers);
            BuildAdvancedArmorVisuals(player, theme);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(rig, Batch4PlayerPath); UnityEngine.Object.DestroyImmediate(rig);
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene); instance.transform.SetParent(generated.transform, true);
            player = instance.GetComponentInChildren<ThirdPersonClimbController>(true).transform;
            EditorSceneManager.SaveScene(scene, Batch4ScenePath);
            AbyssSegmentReference[] segments = GenerateWorldSegments(layers, balance, theme);
            SceneManager.SetActiveScene(scene);
            AbyssLayerManager manager = generated.AddComponent<AbyssLayerManager>(); manager.Configure(player, balance, layers, segments);
            BuildBiomeWeather(generated, player, manager, layers, balance, theme);
            BuildExpedition(generated, instance, player, manager, balance, theme);
            BuildHubEconomy(generated, instance, player, balance, theme);
            BuildBatch4Presentation(generated, instance, balance, theme);
            BuildWorldResources(generated, player, balance, theme);
            RegisterWorldBuildScenes(segments);
            SerializedObject tuning = new SerializedObject(balance); SerializedProperty spawns = tuning.FindProperty("layerSpawns");
            for (int i = 1; i < layers.Length; i++)
                spawns.GetArrayElementAtIndex(i).vector3Value = SOGenerators.LoadCamps()[i].SpawnPosition;
            tuning.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(balance);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, Batch4ScenePath); AssetDatabase.SaveAssets();
            EditorSceneManager.CloseScene(source, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Batch4ScenePath);
            Debug.Log("Abyss: Batch 4 streaming scene built. Complete: streaming, weather, camps, death recovery, save, five NPCs, dialogue, shops, menus and four equipment tiers.");
        }
        private static AbyssSegmentReference[] GenerateWorldSegments(AbyssLayerSO[] layers, GameBalanceSO balance, UIThemeSO theme)
        {
            Directory.CreateDirectory(WorldSegmentsPath); AssetDatabase.Refresh();
            List<AbyssSegmentReference> result = new List<AbyssSegmentReference>();
            CampDefinitionSO[] camps = SOGenerators.LoadCamps();
            for (int layerIndex = 0; layerIndex < layers.Length; layerIndex++)
            {
                AbyssLayerSO layer = layers[layerIndex];
                Material material = EnsureMaterial("WorldLayer_" + layer.LayerId, theme.LayerAccent(layer.LayerId));
                int count = Mathf.CeilToInt((layer.UpperY - layer.LowerY) / balance.WorldSegmentHeight);
                for (int i = 0; i < count; i++)
                {
                    float top = layer.UpperY - i * balance.WorldSegmentHeight;
                    float bottom = Mathf.Max(layer.LowerY, top - balance.WorldSegmentHeight);
                    string path = WorldSegmentsPath + "layer_" + layer.LayerId + "_segment_" + i + ".unity";
                    Scene chunk = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(chunk);
                    Transform root = new GameObject("Layer_" + layer.LayerId + "_Segment_" + i).transform;
                    BuildStreamedGeometry(root, top, bottom, material, balance);
                    for (int c = 1; c < camps.Length; c++) if (camps[c].Position.y <= top && camps[c].Position.y > bottom) BuildCampSite(root, camps[c], theme);
                    if (layer.HasHazard(BiomeHazards.Crystal) && i == 0)
                    {
                        GameObject crystal = Primitive("CrystalNode", PrimitiveType.Cube, root, new Vector3(1.2f, top + 0.6f, balance.ShaftRadius - 1.4f), new Vector3(0.6f, 1.2f, 0.6f), material, Constants.InteractableLayer);
                        crystal.AddComponent<ExtractableNode>().Configure(AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(SOGenerators.NodesPath + "crystal.asset"), crystal.GetComponent<Renderer>());
                    }
                    EditorSceneManager.SaveScene(chunk, path); EditorSceneManager.CloseScene(chunk, true);
                    result.Add(new AbyssSegmentReference(path, top, bottom));
                }
            }
            return result.ToArray();
        }
        private static void BuildStreamedGeometry(Transform root, float top, float bottom, Material material, GameBalanceSO balance)
        {
            const int sides = 24;
            float radius = balance.ShaftRadius;
            float width = 2f * (radius + 2f) * Mathf.Tan(Mathf.PI / sides);
            float wallTop = top == 0f ? -PlaceholderAssets.RimThickness : top;
            for (int side = 0; side < sides; side++)
            {
                Quaternion rotation = Quaternion.Euler(0f, side * 360f / sides, 0f);
                GameObject wall = Primitive("ClimbableWall", PrimitiveType.Cube, root,
                    rotation * (Vector3.forward * (radius + 1f)) + Vector3.up * ((wallTop + bottom) * 0.5f),
                    new Vector3(width, wallTop - bottom, 2f), material, Constants.ClimbableLayer);
                wall.transform.rotation = rotation;
            }
            // Entry ledges and regular rests belong only to the scene below their shared boundary.
            for (float ledgeY = top; ledgeY > bottom; ledgeY -= balance.ShaftSegmentHeight)
                if (ledgeY < 0f)
                    Primitive("RestLedge", PrimitiveType.Cube, root, new Vector3(0f, ledgeY - 0.3f, radius - 0.7f), new Vector3(5f, 0.6f, 3f), material, Constants.GroundLayer);
            if (bottom == -3000f)
                Primitive("FinalPlatform", PrimitiveType.Cube, root, new Vector3(0f, bottom - 0.5f, 0f), new Vector3(radius * 2f, 1f, radius * 2f), material, Constants.GroundLayer);
        }
        private static void RegisterWorldBuildScenes(AbyssSegmentReference[] segments)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            for (int i = 0; i < existing.Length; i++)
                if (existing[i].path != Batch4ScenePath && !existing[i].path.StartsWith(WorldSegmentsPath, StringComparison.Ordinal)) scenes.Add(existing[i]);
            scenes.Add(new EditorBuildSettingsScene(Batch4ScenePath, true));
            for (int i = 0; i < segments.Length; i++) scenes.Add(new EditorBuildSettingsScene(segments[i].ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
        /// <summary>Adds the full biome naming table without replacing existing translations.</summary>
        public static void AddWorldStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            SerializedObject s = new SerializedObject(table); SerializedProperty entries = s.FindProperty("entries");
            AddEntry(entries, "layer.jungle", "Dosel del Deshielo", "Weeping Jungle");
            AddEntry(entries, "layer.basin", "Caldera Árida", "Scorched Basin");
            AddEntry(entries, "layer.caverns", "Cavernas de Resonancia", "Prism Caverns");
            AddEntry(entries, "layer.meadow", "Jardín Engañoso", "Elysian Meadow");
            AddEntry(entries, "layer.heartbeat", "El Pulso Oscuro", "The Heartbeat");
            AddEntry(entries, "layer.final", "Descenso Final", "Final Descent");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
        /// <summary>Builds the streaming checkpoint twice and validates cumulative generation stability.</summary>
        public static void RunBatch4Streaming()
        {
            try
            {
                BuildBatch4Ready(); string guid = AssetDatabase.AssetPathToGUID(Batch4PlayerPath);
                int roots = FindRoot(SceneManager.GetSceneByPath(Batch4ScenePath), WorldRoot).GetComponentsInChildren<Transform>(true).Length;
                int scenes = EditorBuildSettings.scenes.Length;
                BuildBatch4Ready();
                if (roots != FindRoot(SceneManager.GetSceneByPath(Batch4ScenePath), WorldRoot).GetComponentsInChildren<Transform>(true).Length || scenes != EditorBuildSettings.scenes.Length || guid != AssetDatabase.AssetPathToGUID(Batch4PlayerPath))
                    throw new InvalidOperationException("Batch 4 streaming generator is not idempotent.");
                int errors = ProjectValidator.Validate();
                if (errors != 0) throw new InvalidOperationException("Project validation errors: " + errors);
                File.WriteAllText("Batch4StreamingValidation.txt", "PASS: cumulative reference validation; two builds preserve rig GUID, hierarchy and additive build scene count.");
                EditorApplication.Exit(0);
            }
            catch (Exception exception) { Debug.LogException(exception); File.WriteAllText("Batch4StreamingValidation.txt", exception.ToString()); EditorApplication.Exit(1); }
        }
    }
}










