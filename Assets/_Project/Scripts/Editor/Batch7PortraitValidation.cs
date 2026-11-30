using System;
using System.IO;
using Abyss.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Abyss.EditorTools
{
    /// <summary>Headless integration checks for authorized Batch7 portrait work only.</summary>
    public static class Batch7PortraitValidation
    {
        /// <summary>Builds inherited playable content, binds portraits twice and validates stable identities.</summary>
        public static void Run()
        {
            try
            {
                AssetDatabase.Refresh(); BindGeneratedAssets.BindPortraits();
                string guid = AssetDatabase.AssetPathToGUID(BindGeneratedAssets.LibraryPath);
                BatchSceneBuilder.BuildBatch6Ready(); BindGeneratedAssets.BindPortraits();
                int children = CheckScene();
                BindGeneratedAssets.BindPortraits();
                if (children != CheckScene() || guid != AssetDatabase.AssetPathToGUID(BindGeneratedAssets.LibraryPath)) throw new InvalidOperationException("Portrait binding is not idempotent.");
                int errors = ProjectValidator.Validate() + BindGeneratedAssets.ValidatePortraits();
                if (errors != 0) throw new InvalidOperationException("Validation errors: " + errors);
                File.WriteAllText("Batch7PortraitValidation.txt", "PASS: twelve expression sprites; cumulative builder wires art; repeated binding preserves hierarchy and library GUID; inherited validation passes.");
                EditorApplication.Exit(0);
            }
            catch (Exception exception) { Debug.LogException(exception); File.WriteAllText("Batch7PortraitValidation.txt", exception.ToString()); EditorApplication.Exit(1); }
        }
        private static int CheckScene()
        {
            Scene scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch6ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) scene = EditorSceneManager.OpenScene(BatchSceneBuilder.Batch6ScenePath, OpenSceneMode.Additive);
            int controllers = 0, count = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                count += root.GetComponentsInChildren<Transform>(true).Length;
                foreach (PortraitDialogueController controller in root.GetComponentsInChildren<PortraitDialogueController>(true))
                {
                    controllers++;
                    if (controller.CurrentPortrait == null) throw new InvalidOperationException("Portrait surface is unwired.");
                    int surfaces = 0;
                    foreach (Transform child in controller.transform) if (child.name == "GeneratedPortrait") surfaces++;
                    if (surfaces != 1) throw new InvalidOperationException("Duplicate portrait surfaces.");
                    SerializedObject data = new SerializedObject(controller);
                    if (data.FindProperty("portraits").objectReferenceValue == null || data.FindProperty("portraitImage").objectReferenceValue == null) throw new InvalidOperationException("Missing portrait references.");
                }
            }
            if (controllers != 1) throw new InvalidOperationException("Expected one shared NPC dialogue controller.");
            return count;
        }
    }
}
