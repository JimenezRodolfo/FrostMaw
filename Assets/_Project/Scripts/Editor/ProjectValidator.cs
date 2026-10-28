using System;
using System.IO;
using Abyss.Core;
using Abyss.UI;
using UnityEditor;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Abyss.EditorTools
{
    /// <summary>Checks Batch 0 dependencies, assets, layers and generated prefab references.</summary>
    public static class ProjectValidator
    {
        /// <summary>Validates the currently generated project and reports its error count.</summary>
        [MenuItem("Tools/Abyss/Validate Project")]
        public static void ValidateMenu()
        {
            int errors = Validate();
            if (errors == 0) Debug.Log("Abyss validation passed.");
            else Debug.LogError("Abyss validation errors: " + errors);
        }
        /// <summary>Returns the number of invalid project contracts.</summary>
        public static int Validate()
        {
            int errors = 0;
            string[] required = { "com.unity.render-pipelines.universal", "com.unity.inputsystem", "com.unity.cinemachine", "com.unity.ai.navigation", "com.unity.cloud.gltfast", "com.unity.ugui" };
            PackageInfo[] installed = PackageInfo.GetAllRegisteredPackages();
            for (int i = 0; i < required.Length; i++)
            {
                bool found = false;
                for (int j = 0; j < installed.Length; j++) if (installed[j].name == required[i]) { found = true; break; }
                Check(found, "Missing package: " + required[i], ref errors);
            }
            Check(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset, "URP is not configured.", ref errors);
            Check(LayerMask.LayerToName(Constants.ClimbableLayer) == "Climbable", "Climbable layer mismatch.", ref errors);
            Check(LayerMask.LayerToName(Constants.InteractableLayer) == "Interactable", "Interactable layer mismatch.", ref errors);
            Check(LayerMask.LayerToName(Constants.EnemyLayer) == "Enemy", "Enemy layer mismatch.", ref errors);
            Check(LayerMask.LayerToName(Constants.PlayerLayer) == "Player", "Player layer mismatch.", ref errors);
            Check(LayerMask.LayerToName(Constants.GroundLayer) == "Ground", "Ground layer mismatch.", ref errors);
            Check(LayerMask.LayerToName(Constants.RagdollLayer) == "Ragdoll", "Ragdoll layer mismatch.", ref errors);
            Check(LayerMask.LayerToName(Constants.SoftLandingLayer) == "SoftLanding", "SoftLanding layer mismatch.", ref errors);
            Check(Physics.GetIgnoreLayerCollision(Constants.RagdollLayer, Constants.PlayerLayer), "Ragdoll must ignore the player.", ref errors);
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            Check(HasTag(tagManager.FindProperty("tags"), Constants.CampTag), "Camp tag missing.", ref errors);
            Check(HasTag(tagManager.FindProperty("tags"), Constants.InteractableTag), "Interactable tag missing.", ref errors);
            SerializedObject settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            Check(settings.FindProperty("activeInputHandler").intValue == 1, "New Input System must be active.", ref errors);
            Check(AssetDatabase.LoadAssetAtPath<GameBalanceSO>(Constants.BalancePath) != null, "Balance data missing.", ref errors);
            UIThemeSO theme = AssetDatabase.LoadAssetAtPath<UIThemeSO>(UIBuilder.ThemePath);
            Check(theme != null && theme.Font != null, "UI theme or TMP font missing.", ref errors);
            Check(AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath) != null, "Localization missing.", ref errors);
            InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(UIBuilder.ActionsPath);
            Check(actions != null && actions.FindActionMap("Gameplay") != null && actions.FindActionMap("UI") != null, "Input maps missing.", ref errors);
            string[] prefabNames = { "AbyssFoundation", "StatBar", "IconSlot", "TooltipUI", "ToastQueue" };
            for (int i = 0; i < prefabNames.Length; i++)
            {
                string path = Constants.UiPrefabFolder + "/" + prefabNames[i] + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Check(prefab != null, "Missing UI prefab: " + path, ref errors);
                if (prefab != null) ValidateHierarchy(prefab, ref errors);
            }
            GameObject foundation = AssetDatabase.LoadAssetAtPath<GameObject>(Constants.UiPrefabFolder + "/AbyssFoundation.prefab");
            if (foundation != null)
            {
                Check(foundation.GetComponentsInChildren<Canvas>(true).Length == 4, "Foundation must contain four purpose-specific canvases.", ref errors);
                Check(foundation.GetComponentsInChildren<InputSystemUIInputModule>(true).Length == 1, "Foundation needs one Input System UI module.", ref errors);
                Check(foundation.GetComponent<UIManager>() != null && foundation.GetComponent<GameBootstrap>() != null, "Foundation session components missing.", ref errors);
            }
            if (File.Exists(BatchSceneBuilder.Batch1ScenePath)) errors += Batch1ProjectValidator.ValidateAssets();
            if (File.Exists(BatchSceneBuilder.Batch2ScenePath)) errors += Batch2ProjectValidator.ValidateAssets();
            if (File.Exists(BatchSceneBuilder.Batch3ScenePath)) errors += Batch3ProjectValidator.ValidateAssets();
            if (File.Exists(BatchSceneBuilder.Batch4ScenePath)) errors += Batch4ProjectValidator.ValidateAssets();
            if (File.Exists(BatchSceneBuilder.Batch5ScenePath)) errors += Batch5ProjectValidator.ValidateAssets();
            if (File.Exists(BatchSceneBuilder.Batch6ScenePath)) errors += Batch6ProjectValidator.ValidateAssets();
            if (GeneratedIconBindings.HasGeneratedIcons) errors += GeneratedIconBindings.Validate();
            return errors;
        }
        private static bool HasTag(SerializedProperty tags, string name)
        {
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == name) return true;
            return false;
        }
        private static void ValidateHierarchy(GameObject root, ref int errors)
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transforms[i].gameObject) == 0, "Missing script: " + transforms[i].name, ref errors);
                Component[] components = transforms[i].GetComponents<Component>();
                for (int j = 0; j < components.Length; j++)
                {
                    if (components[j] == null) continue;
                    SerializedObject serialized = new SerializedObject(components[j]);
                    ValidateRequiredFields(components[j], serialized, ref errors);
                    SerializedProperty property = serialized.GetIterator();
                    while (property.NextVisible(true))
                    {
                        if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                        Check(property.objectReferenceValue != null || property.objectReferenceInstanceIDValue == 0,
                            "Broken reference: " + transforms[i].name + "." + property.propertyPath, ref errors);
                    }
                }
            }
        }
        private static void ValidateRequiredFields(Component component, SerializedObject serialized, ref int errors)
        {
            string[] fields;
            switch (component)
            {
                case GameBootstrap _: fields = new[] { "balance" }; break;
                case UIManager _: fields = new[] { "actions", "strings", "screens" }; break;
                case DebugCheatConsole _: fields = new[] { "screen", "input", "output", "player", "balance" }; break;
                case StatBar _: fields = new[] { "fill", "trail", "group", "theme" }; break;
                case IconSlot _: fields = new[] { "icon", "count", "durability" }; break;
                case TooltipUI _: fields = new[] { "group", "title", "body" }; break;
                case ToastQueue _: fields = new[] { "labels", "groups", "theme" }; break;
                case UIScreen _: fields = new[] { "group", "defaultSelection" }; break;
                case UIAnimator _: fields = new[] { "target", "group" }; break;
                case UIStyle _: fields = new[] { "theme", "graphic" }; break;
                case UILocalizedLabel _: fields = new[] { "label" }; break;
                default: return;
            }
            for (int i = 0; i < fields.Length; i++)
            {
                SerializedProperty field = serialized.FindProperty(fields[i]);
                if (field.isArray)
                {
                    Check(field.arraySize > 0, "Empty binding: " + component.name + "." + fields[i], ref errors);
                    for (int j = 0; j < field.arraySize; j++)
                        Check(field.GetArrayElementAtIndex(j).objectReferenceValue != null, "Unwired array: " + component.name + "." + fields[i], ref errors);
                }
                else Check(field.objectReferenceValue != null, "Unwired field: " + component.name + "." + fields[i], ref errors);
            }
        }
        private static void Check(bool valid, string message, ref int errors)
        { if (!valid) { errors++; Debug.LogError(message); } }
        /// <summary>CI entry point that rebuilds twice and fails the editor process on invalid assets.</summary>
        public static void RunBatch0() => UIBuilder.PrepareResources(ValidatePrepared, FailBatch);
        private static void ValidatePrepared()
        {
            try
            {
                UIBuilder.RebuildReady();
                string path = Constants.UiPrefabFolder + "/AbyssFoundation.prefab";
                string guid = AssetDatabase.AssetPathToGUID(path);
                int count = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Transform>(true).Length;
                UIBuilder.RebuildReady();
                if (guid != AssetDatabase.AssetPathToGUID(path) || count != AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Transform>(true).Length)
                    throw new InvalidOperationException("UI rebuilding changed identity or duplicated objects.");
                int errors = Validate();
                File.WriteAllText("Batch0Validation.txt", errors == 0 ? "PASS: Batch 0 assets, references and idempotent rebuild." : "FAIL: " + errors);
                EditorApplication.Exit(errors == 0 ? 0 : 1);
            }
            catch (Exception exception)
            {
                FailBatch(exception);
            }
        }
        private static void FailBatch(Exception exception)
        {
            Debug.LogException(exception);
            File.WriteAllText("Batch0Validation.txt", exception.ToString());
            EditorApplication.Exit(1);
        }
    }
}
