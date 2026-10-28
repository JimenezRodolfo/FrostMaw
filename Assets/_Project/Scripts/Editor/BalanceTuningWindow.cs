using Abyss.Core;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools
{
    /// <summary>Edits the live shared balance asset using Unity's serialized inspector.</summary>
    public sealed class BalanceTuningWindow : EditorWindow
    {
        private UnityEditor.Editor assetEditor;
        private Vector2 scroll;
        /// <summary>Opens the balance tuning window.</summary>
        [MenuItem("Tools/Abyss/Balance Tuning")]
        public static void Open() => GetWindow<BalanceTuningWindow>("Abyss Balance");
        private void OnGUI()
        {
            GameBalanceSO balance = SOGenerators.EnsureBalance();
            UnityEditor.Editor.CreateCachedEditor(balance, null, ref assetEditor);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            assetEditor.OnInspectorGUI();
            EditorGUILayout.EndScrollView();
        }
        private void OnDisable()
        {
            if (assetEditor != null) DestroyImmediate(assetEditor);
        }
    }
}
