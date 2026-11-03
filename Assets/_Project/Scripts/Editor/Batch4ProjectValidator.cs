using Abyss.Core;
using System;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Abyss.EditorTools
{
    /// <summary>Validates biome continuity and every additive streaming reference.</summary>
    public static class Batch4ProjectValidator
    {
        /// <summary>Returns the number of missing or inconsistent Batch 4 streaming contracts.</summary>
        public static int ValidateAssets()
        {
            int errors = 0;
            AbyssLayerSO[] layers = SOGenerators.LoadWorldLayers();
            float expectedTop = 0f;
            for (int i = 0; i < layers.Length; i++)
            {
                AbyssLayerSO layer = layers[i];
                if (layer == null || layer.LayerId != i || layer.UpperY != expectedTop || layer.LowerY >= layer.UpperY || string.IsNullOrEmpty(layer.NameKey))
                { Error("Invalid biome bounds/identity at index " + i, ref errors); continue; }
                expectedTop = layer.LowerY;
            }
            if (expectedTop != -3000f) Error("World must end at -3000 m.", ref errors);
            GameObject rig = AssetDatabase.LoadAssetAtPath<GameObject>(BatchSceneBuilder.Batch4PlayerPath);
            if (rig == null || rig.GetComponentInChildren<TemperatureComponent>(true) == null) Error("Batch 4 player/temperature missing.", ref errors);
            Scene active = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch4ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(BatchSceneBuilder.Batch4ScenePath, OpenSceneMode.Additive);
            try
            {
                AbyssLayerManager manager = null;
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    AbyssLayerManager candidate = roots[i].GetComponentInChildren<AbyssLayerManager>(true);
                    if (candidate == null) continue;
                    if (manager != null) Error("Duplicate world manager.", ref errors);
                    manager = candidate;
                }
                if (manager == null) { Error("World manager missing.", ref errors); return errors; }
                if (manager.GetComponent<WeatherHazardController>() == null || manager.GetComponent<BiomeAtmosphere>() == null)
                    Error("Biome hazard/presentation controller missing.", ref errors);
                ExpeditionController expedition = manager.GetComponent<ExpeditionController>();
                if (expedition == null) Error("Expedition controller missing.", ref errors);
                if (manager.GetComponentInChildren<CampUI>(true) == null) Error("Camp storage screen missing.", ref errors);
                if (manager.GetComponentInChildren<EconomyComponent>(true) == null || manager.GetComponentInChildren<ShopUI>(true) == null) Error("Economy or shop view missing.", ref errors);
                HubEconomyTrader[] traders = manager.GetComponentsInChildren<HubEconomyTrader>(true);
                if (traders.Length != 5) Error("Expected merchant, smith, tailor, cartographer and elder.", ref errors);
                for (int i = 0; i < traders.Length; i++)
                {
                    TraderDefinitionSO data = traders[i].Definition;
                    if (data == null || string.IsNullOrEmpty(data.TraderId)) { Error("Trader definition missing.", ref errors); continue; }
                    for (int j = 0; j < data.OfferCount; j++) { TraderOffer offer = data.GetOffer(j); if (offer.item == null || offer.amount <= 0 || offer.price <= 0) Error("Invalid supply offer.", ref errors); }
                }
                if (manager.GetComponent<GameStateManager>() == null || manager.GetComponentInChildren<GameFlowScreen>(true) == null || manager.GetComponentInChildren<EnvironmentFeedback>(true) == null) Error("Flow or environmental UI missing.", ref errors);
                if (manager.GetComponentsInChildren<DepthResourceVisibility>(true).Length != 8 || manager.GetComponentsInChildren<WorldNpcMarker>(true).Length != 5) Error("Deep harvest or NPC marker bindings missing.", ref errors);
                for (int tier = 2; tier <= 3; tier++) for (int slot = 0; slot < EquipmentComponent.SlotCount; slot++)
                {
                    ArmorItemSO armor = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + (tier == 2 ? "resin_" : "chitin_") + SOGenerators.ArmorSuffix((EquipmentSlot)slot) + ".asset");
                    if (armor == null || armor.Icon == null || armor.IntactMesh == null || armor.WornMesh == null) Error("Advanced armor assets missing.", ref errors);
                }
                CampDefinitionSO[] camps = SOGenerators.LoadCamps();
                for (int i = 0; i < camps.Length; i++)
                    if (camps[i] == null || camps[i].LayerId != i || camps[i].CampId != "camp_" + i) Error("Camp data missing at index " + i, ref errors);
                Component[] bindings = manager.GetComponentsInChildren<Component>(true);
                for (int i = 0; i < bindings.Length; i++)
                {
                    if (!(bindings[i] is WeatherHazardController) && !(bindings[i] is BiomeAtmosphere) && !(bindings[i] is ExpeditionController) && !(bindings[i] is CampUI) && !(bindings[i] is CampStorageCell) && !(bindings[i] is CampSite) && !(bindings[i] is EconomyComponent) && !(bindings[i] is HubEconomyTrader) && !(bindings[i] is HubInteractionController) && !(bindings[i] is ShopUI) && !(bindings[i] is ShopCell) && !(bindings[i] is GameFlowScreen) && !(bindings[i] is EnvironmentFeedback) && !(bindings[i] is PortraitDialogueController) && !(bindings[i] is WorldNpcMarker) && !(bindings[i] is DepthResourceVisibility)) continue;
                    SerializedProperty field = new SerializedObject(bindings[i]).GetIterator();
                    while (field.NextVisible(true))
                        if (field.propertyType == SerializedPropertyType.ObjectReference && field.objectReferenceValue == null
                            && !(bindings[i] is PortraitDialogueController && (field.name == "portraits" || field.name == "portraitImage")))
                            Error("Unwired biome field: " + field.propertyPath, ref errors);
                }
                SerializedObject s = new SerializedObject(manager);
                if (s.FindProperty("explorer").objectReferenceValue == null || s.FindProperty("balance").objectReferenceValue == null) Error("Streaming explorer/tuning missing.", ref errors);
                if (s.FindProperty("layers").arraySize != layers.Length) Error("World manager needs all seven biome assets.", ref errors);
                SerializedProperty segments = s.FindProperty("segments"); expectedTop = 0f;
                for (int i = 0; i < segments.arraySize; i++)
                {
                    SerializedProperty segment = segments.GetArrayElementAtIndex(i);
                    string path = segment.FindPropertyRelative("scenePath").stringValue;
                    float top = segment.FindPropertyRelative("upperY").floatValue, bottom = segment.FindPropertyRelative("lowerY").floatValue;
                    if (top != expectedTop || bottom >= top) Error("Overlapping or missing segment boundary at " + i, ref errors);
                    expectedTop = bottom;
                    if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) Error("Missing scene: " + path, ref errors);
                    int matches = 0;
                    EditorBuildSettingsScene[] builds = EditorBuildSettings.scenes;
                    for (int j = 0; j < builds.Length; j++) if (builds[j].enabled && builds[j].path == path) matches++;
                    if (matches != 1) Error("Additive scene must appear exactly once in build settings: " + path, ref errors);
                }
                if (expectedTop != -3000f) Error("Streaming segments do not cover the entire abyss.", ref errors);
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
                if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
            }
            return errors;
        }
        private static void Error(string message, ref int errors) { errors++; Debug.LogError("Batch 4: " + message); }
    }
}
