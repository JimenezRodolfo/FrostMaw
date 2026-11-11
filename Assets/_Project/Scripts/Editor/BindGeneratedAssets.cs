using System;
using System.IO;
using Abyss.Core;
using Abyss.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace Abyss.EditorTools
{
    /// <summary>Idempotent generated portrait and inventory icon binding; later steps extend model binding.</summary>
    public static class BindGeneratedAssets
    {
        /// <summary>Generated portrait library path.</summary>
        public const string LibraryPath = Constants.ProjectRoot + "/ScriptableObjects/PortraitLibrary.asset";
        private static readonly string[] Ids = { "explorer", "merchant", "smith", "tailor", "cartographer", "elder" };
        /// <summary>Binds generated portraits and inventory icons to existing playable data, scenes and prefabs.</summary>
        [MenuItem("Tools/Abyss/Bind Generated Assets")]
        public static void BindPortraits()
        {
            PortraitLibrarySO library = GenerateLibrary();
            Scene previous = SceneManager.GetActiveScene();
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { Constants.ProjectRoot + "/Scenes" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!Path.GetFileName(path).StartsWith("Batch", StringComparison.Ordinal)) continue;
                Scene scene = SceneManager.GetSceneByPath(path); bool opened = !scene.IsValid() || !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                bool changed = false;
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (PortraitDialogueController controller in root.GetComponentsInChildren<PortraitDialogueController>(true))
                    { Wire(controller, library); changed = true; }
                if (changed) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Constants.ProjectRoot + "/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset.GetComponentInChildren<PortraitDialogueController>(true) == null) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    foreach (PortraitDialogueController controller in root.GetComponentsInChildren<PortraitDialogueController>(true)) Wire(controller, library);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            GeneratedIconBindings.BindAvailable();
            AssetDatabase.SaveAssets();
        }
        private static PortraitLibrarySO GenerateLibrary()
        {
            PortraitLibrarySO library = AssetDatabase.LoadAssetAtPath<PortraitLibrarySO>(LibraryPath);
            if (library == null) { library = ScriptableObject.CreateInstance<PortraitLibrarySO>(); AssetDatabase.CreateAsset(library, LibraryPath); }
            SerializedObject data = new SerializedObject(library);
            for (int expression = 0; expression < 2; expression++)
            {
                SerializedProperty array = data.FindProperty(expression == 0 ? "neutral" : "speaking"); array.arraySize = Ids.Length;
                for (int i = 0; i < Ids.Length; i++)
                {
                    string path = Constants.ProjectRoot + "/Sprites/Portraits/portrait_" + Ids[i] + (expression == 0 ? "_neutral.png" : "_speaking.png");
                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (sprite == null) throw new InvalidOperationException("Missing generated portrait: " + path);
                    array.GetArrayElementAtIndex(i).objectReferenceValue = sprite;
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(library); return library;
        }
        /// <summary>Wires a generated portrait surface without duplicating children on repeated builds.</summary>
        public static void Wire(PortraitDialogueController controller, PortraitLibrarySO library)
        {
            Transform child = controller.transform.Find("GeneratedPortrait");
            Image image = child != null ? child.GetComponent<Image>() : new GameObject("GeneratedPortrait", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(controller.transform, false); image.transform.SetAsLastSibling();
            RectTransform rect = image.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one; image.preserveAspect = true; image.raycastTarget = false;
            controller.ConfigurePortraits(library, image); EditorUtility.SetDirty(controller);
        }
        /// <summary>Checks expression completeness, identity uniqueness and deterministic sprite import settings.</summary>
        public static int ValidatePortraits()
        {
            PortraitLibrarySO library = AssetDatabase.LoadAssetAtPath<PortraitLibrarySO>(LibraryPath);
            if (library == null || library.Count != Ids.Length) return 1;
            int errors = 0;
            for (int i = 0; i < Ids.Length; i++)
            {
                Sprite neutral = library.Get(i, 0), speaking = library.Get(i, 1);
                if (neutral == null || speaking == null || neutral == speaking) { errors++; continue; }
                if (neutral.rect.size != speaking.rect.size) errors++;
                for (int e = 0; e < 2; e++)
                {
                    Sprite sprite = library.Get(i, e); TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                    if (importer == null || importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled || !importer.alphaIsTransparency || importer.filterMode != FilterMode.Bilinear || importer.textureCompression != TextureImporterCompression.Uncompressed) errors++;
                }
            }
            return errors;
        }
    }
}
