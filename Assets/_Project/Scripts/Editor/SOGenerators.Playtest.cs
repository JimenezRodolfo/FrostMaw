using Abyss.Systems;
using UnityEditor;

namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Feathers for birds (item plus the carcass node that yields two); idempotent.</summary>
        public static ResourceNodeSO EnsureFeathers()
        {
            ItemDataSO feather = Item<ItemDataSO>("feather", 0.05f);
            Node("corpse_feather", feather, ToolKind.Knife, 0, 1, 0f, "fauna.pluck");
            ResourceNodeSO node = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(NodesPath + "corpse_feather.asset");
            SerializedObject s = new SerializedObject(node); SerializedProperty amount = s.FindProperty("dropAmount");
            if (amount.intValue != 2) { amount.intValue = 2; s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(node); }
            newlyCreated.Clear(); AssetDatabase.SaveAssets();
            return node;
        }
    }
}
