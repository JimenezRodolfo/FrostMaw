using System.IO;
using Abyss.Core;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools
{
    /// <summary>Idempotent asset creation that preserves existing tuning.</summary>
    public static partial class SOGenerators
    {
        /// <summary>Returns the project's balance asset, creating it when absent.</summary>
        [MenuItem("Tools/Abyss/Generate Base Data")]
        public static void GenerateBaseData() => EnsureBalance();
        /// <summary>Loads or creates central balance data.</summary>
        public static GameBalanceSO EnsureBalance() => EnsureAsset<GameBalanceSO>(Constants.BalancePath);
        /// <summary>Loads or creates a ScriptableObject without overwriting user edits.</summary>
        public static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.Refresh();
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}

