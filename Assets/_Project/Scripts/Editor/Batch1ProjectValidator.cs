using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss.EditorTools
{
    /// <summary>Validates the complete generated traversal prefab and its mandatory serialized bindings.</summary>
    public static class Batch1ProjectValidator
    {
        /// <summary>Returns the number of invalid Batch 1 prefab contracts.</summary>
        public static int ValidateAssets()
        {
            int errors = 0;
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BatchSceneBuilder.PlayerPrefabPath);
            if (prefab == null) { Debug.LogError("Batch 1 player rig is missing."); return 1; }
            Check(prefab.GetComponentsInChildren<CharacterController>(true).Length == 1, "Expected one player capsule.", ref errors);
            Check(prefab.GetComponentInChildren<StaminaComponent>(true) != null, "Stamina component missing.", ref errors);
            Check(prefab.GetComponentInChildren<ThirdPersonClimbController>(true) != null, "Locomotion component missing.", ref errors);
            Check(prefab.GetComponentInChildren<FallDamageHandler>(true) != null, "Fall handler missing.", ref errors);
            Check(prefab.GetComponentInChildren<PitonPlacer>(true) != null, "Piton placer missing.", ref errors);
            Check(prefab.GetComponentInChildren<CameraRig>(true) != null, "Camera rig missing.", ref errors);
            Check(prefab.GetComponentInChildren<HUDController>(true) != null, "Traversal HUD missing.", ref errors);
            Component[] components = prefab.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i];
                if (component == null) { Check(false, "Missing script in Batch 1 prefab.", ref errors); continue; }
                bool required = component is StaminaComponent || component is ThirdPersonClimbController || component is FallDamageHandler ||
                    component is PitonPlacer || component is CameraRig || component is HUDController;
                SerializedProperty field = new SerializedObject(component).GetIterator();
                while (field.NextVisible(true))
                {
                    if (field.propertyType != SerializedPropertyType.ObjectReference) continue;
                    Check(field.objectReferenceValue != null || field.objectReferenceInstanceIDValue == 0, "Broken Batch 1 reference: " + component.name + "." + field.propertyPath, ref errors);
                    if (required) Check(field.objectReferenceValue != null, "Unwired Batch 1 dependency: " + component.name + "." + field.propertyPath, ref errors);
                }
            }
            InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(UIBuilder.ActionsPath);
            string[] names = { "Move", "Look", "Jump", "Sprint", "Crouch", "Grab", "Release", "Interact", "PlacePiton" };
            for (int i = 0; i < names.Length; i++) Check(actions != null && actions.FindAction("Gameplay/" + names[i]) != null, "Missing traversal action: " + names[i], ref errors);
            return errors;
        }
        private static void Check(bool valid, string message, ref int errors)
        { if (!valid) { errors++; Debug.LogError(message); } }
    }
}
