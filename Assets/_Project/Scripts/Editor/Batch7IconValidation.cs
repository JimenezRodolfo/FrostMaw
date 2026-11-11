using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    /// <summary>Validates generated icon coverage, rebuild persistence and unchanged gameplay catalog data.</summary>
    public static class Batch7IconValidation
    {
        private static Dictionary<string, string> Snapshot(bool includeIcons)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDataSO", new[] { SOGenerators.ItemsPath.TrimEnd('/'), SOGenerators.ArmorPath.TrimEnd('/') }))
            {
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(guid));
                string data = JsonUtility.ToJson(item);
                if (!includeIcons) data = Regex.Replace(data, "\"icon\":\\{[^}]*\\}", "\"icon\":{}");
                else data = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(item.Icon));
                result.Add(item.ItemId, guid + ":" + data);
            }
            return result;
        }
        private static void Equal(Dictionary<string, string> before, Dictionary<string, string> after)
        {
            if (before.Count != after.Count) throw new InvalidOperationException("Catalog count changed.");
            foreach (KeyValuePair<string, string> pair in before)
                if (!after.TryGetValue(pair.Key, out string value) || value != pair.Value) throw new InvalidOperationException("Unexpected catalog change: " + pair.Key);
        }
        /// <summary>Checks all64 definitions, repeated binding and the actual cumulative scene-builder path.</summary>
        public static void Run()
        {
            try
            {
                AssetDatabase.Refresh(); Dictionary<string, string> gameplay = Snapshot(false);
                if (gameplay.Count != 64 || GeneratedIconBindings.BindAvailable() != 64) throw new InvalidOperationException("Expected64 catalog bindings.");
                AssetDatabase.SaveAssets(); Equal(gameplay, Snapshot(false));
                Dictionary<string, string> identities = Snapshot(true);
                BatchSceneBuilder.BuildBatch6Ready();
                if (GeneratedIconBindings.Validate() != 0) throw new InvalidOperationException("Scene builder did not preserve generated icons.");
                BindGeneratedAssets.BindPortraits(); BindGeneratedAssets.BindPortraits();
                Equal(gameplay, Snapshot(false)); Equal(identities, Snapshot(true));
                int errors = ProjectValidator.Validate() + GeneratedIconBindings.Validate() + BindGeneratedAssets.ValidatePortraits();
                if (errors != 0) throw new InvalidOperationException("Project/icon validation errors: " + errors);
                File.WriteAllText("Batch7IconValidation.txt", "PASS:64 distinct64x64 point-filtered/uncompressed sprites bound; catalog GUIDs and non-icon data unchanged; repeated binding and cumulative rebuild preserve all icons; inherited and portrait validation pass.");
                EditorApplication.Exit(0);
            }
            catch (Exception exception) { Debug.LogException(exception); File.WriteAllText("Batch7IconValidation.txt", exception.ToString()); EditorApplication.Exit(1); }
        }
    }
}
