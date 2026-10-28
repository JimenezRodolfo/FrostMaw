using System.Collections.Generic;
using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace Abyss.EditorTools
{
    /// <summary>Validates the cumulative survival prefab and its data contracts.</summary>
    public static class Batch2ProjectValidator
    {
        /// <summary>Returns the number of missing or invalid Batch 2 bindings.</summary>
        public static int ValidateAssets()
        {
            int errors = 0;
            GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(BatchSceneBuilder.Batch2PlayerPath);
            if (root == null) { Debug.LogError("Batch 2 player prefab missing."); return 1; }
            Check(root.GetComponentInChildren<VitalsComponent>() != null, "Missing vitals.", ref errors);
            Check(root.GetComponentInChildren<InventoryComponent>() != null, "Missing inventory.", ref errors);
            Check(root.GetComponentInChildren<CraftingManager>() != null, "Missing crafting.", ref errors);
            Check(root.GetComponentInChildren<InventoryUI>() != null, "Missing inventory screen.", ref errors);
            Component[] components = root.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i]; if (component == null) { Check(false, "Missing script in Batch 2 rig.", ref errors); continue; }
                bool required = component is VitalsComponent || component is InventoryComponent || component is CraftingManager ||
                    component is EquipmentDegradationHandler || component is SurvivalInteractionController || component is InventoryUI ||
                    component is InventorySlotView || component is SurvivalHUDController || component is StatusIconBar || component is PickupToastQueue ||
                    component is CraftingUI || component is CraftingRecipeView;
                SerializedProperty p = new SerializedObject(component).GetIterator();
                while (p.NextVisible(true))
                {
                    if (p.propertyType != SerializedPropertyType.ObjectReference) continue;
                    Check(p.objectReferenceValue != null || p.objectReferenceInstanceIDValue == 0, "Broken Batch 2 reference: " + component.name + "." + p.propertyPath, ref errors);
                    if (required) Check(p.objectReferenceValue != null, "Unwired Batch 2 field: " + component.name + "." + p.propertyPath, ref errors);
                }
            }
            InputSystemUIInputModule inputModule = root.GetComponentInChildren<InputSystemUIInputModule>();
            Check(inputModule != null, "Missing UI input module.", ref errors);
            if (inputModule != null)
            {
                InputActionReference[] requiredActions = { inputModule.point, inputModule.leftClick, inputModule.rightClick, inputModule.scrollWheel, inputModule.move, inputModule.submit, inputModule.cancel };
                for (int i = 0; i < requiredActions.Length; i++) Check(requiredActions[i] != null && requiredActions[i].action != null, "Unwired UI input reference.", ref errors);
            }
            HashSet<string> ids = new HashSet<string>();
            string[] items = AssetDatabase.FindAssets("t:ItemDataSO", new[] { SOGenerators.ItemsPath.TrimEnd('/') });
            for (int i = 0; i < items.Length; i++)
            {
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(items[i]));
                Check(!string.IsNullOrEmpty(item.ItemId) && ids.Add(item.ItemId), "Missing or duplicate item ID.", ref errors);
                Check(item.Icon != null && !string.IsNullOrEmpty(item.NameKey) && !string.IsNullOrEmpty(item.DescriptionKey), "Item presentation missing: " + item.name, ref errors);
            }
            string[] recipes = AssetDatabase.FindAssets("t:CraftingRecipeSO", new[] { SOGenerators.RecipesPath.TrimEnd('/') });
            for (int i = 0; i < recipes.Length; i++)
            {
                CraftingRecipeSO recipe = AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>(AssetDatabase.GUIDToAssetPath(recipes[i]));
                Check(recipe.IsRepair || recipe.Result != null, "Recipe output missing.", ref errors);
                Check(recipe.IngredientCount > 0 && recipe.ResultAmount > 0, "Invalid recipe quantities.", ref errors);
                for (int j = 0; j < recipe.IngredientCount; j++)
                { Ingredient need = recipe.GetIngredient(j); Check(need.item != null && need.amount > 0, "Invalid recipe ingredient.", ref errors); }
            }
            InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(UIBuilder.ActionsPath);
            Check(actions != null && actions.FindAction("Gameplay/CycleTool") != null, "Tool cycling action missing.", ref errors);
            Check(actions != null && actions.FindAction("UI/Inventory") != null, "Inventory toggle missing.", ref errors);
            for (int i = 1; i <= 4; i++) Check(actions != null && actions.FindAction("Gameplay/Quick" + i) != null, "Quick action missing.", ref errors);
            return errors;
        }
        private static void Check(bool valid, string message, ref int errors) { if (!valid) { errors++; Debug.LogError(message); } }
    }
}

