using Abyss.Core;
using UnityEditor;

namespace Abyss.EditorTools
{
    /// <summary>Creates required physics layers and tags without replacing existing assignments.</summary>
    public static class ProjectSetup
    {
        /// <summary>Applies the project's reserved layer and tag contract.</summary>
        [MenuItem("Tools/Abyss/Configure Project")]
        public static void Configure()
        {
            SerializedObject tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tags.FindProperty("layers");
            SetLayer(layers, Constants.ClimbableLayer, "Climbable");
            SetLayer(layers, Constants.InteractableLayer, "Interactable");
            SetLayer(layers, Constants.EnemyLayer, "Enemy");
            SetLayer(layers, Constants.PlayerLayer, "Player");
            SetLayer(layers, Constants.GroundLayer, "Ground");
            SetLayer(layers, Constants.RagdollLayer, "Ragdoll");
            SetLayer(layers, Constants.SoftLandingLayer, "SoftLanding");
            SerializedProperty tagList = tags.FindProperty("tags");
            AddTag(tagList, Constants.CampTag);
            AddTag(tagList, Constants.InteractableTag);
            tags.ApplyModifiedPropertiesWithoutUndo();
            RagdollRig.ConfigureLayerCollisions(); // persisted into the physics collision matrix
            for (int i = 0; i < 32; i++) UnityEngine.Physics.IgnoreLayerCollision(Constants.SoftLandingLayer, i, true); // read by overlap queries only
            SerializedObject settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            SerializedProperty input = settings.FindProperty("activeInputHandler");
            if (input != null) { input.intValue = 1; settings.ApplyModifiedPropertiesWithoutUndo(); }
            AssetDatabase.SaveAssets();
        }
        private static void SetLayer(SerializedProperty layers, int index, string name)
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(index);
            if (!string.IsNullOrEmpty(layer.stringValue) && layer.stringValue != name)
                throw new System.InvalidOperationException("Layer slot conflict at " + index + ": " + layer.stringValue);
            layer.stringValue = name;
        }
        private static void AddTag(SerializedProperty tags, string value)
        {
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == value) return;
            int index = tags.arraySize;
            tags.InsertArrayElementAtIndex(index);
            tags.GetArrayElementAtIndex(index).stringValue = value;
        }
    }
}
