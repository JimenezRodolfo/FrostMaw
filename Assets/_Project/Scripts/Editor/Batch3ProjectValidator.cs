using System;
using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Abyss.EditorTools
{
    /// <summary>Validates the cumulative equipment scene's data, presentation bindings and ground-surface seams.</summary>
    public static class Batch3ProjectValidator
    {
        /// <summary>Returns missing or invalid Batch 3 contract count.</summary>
        public static int ValidateAssets()
        {
            int errors = 0; GameObject root = AssetDatabase.LoadAssetAtPath<GameObject>(BatchSceneBuilder.Batch3PlayerPath);
            if (root == null) { Debug.LogError("Batch 3 player prefab is missing."); return 1; }
            Component[] components = root.GetComponentsInChildren<Component>(true);
            for (int i = 0; i < components.Length; i++)
            {
                Component c = components[i]; if (c == null) { Error("Missing Batch 3 script.", ref errors); continue; }
                bool required = c is EquipmentComponent || c is TemperatureComponent || c is ArmorVisuals || c is EquipmentUI || c is EquipmentSlotView || c is InventoryTabs || c is ColdFeedback;
                SerializedProperty p = new SerializedObject(c).GetIterator();
                while (p.NextVisible(true)) if (p.propertyType == SerializedPropertyType.ObjectReference)
                {
                    if (p.objectReferenceValue == null && p.objectReferenceInstanceIDValue != 0) Error("Broken Batch 3 reference: " + c.name + "." + p.propertyPath, ref errors);
                    if (required && p.objectReferenceValue == null) Error("Unwired Batch 3 field: " + c.name + "." + p.propertyPath, ref errors);
                }
            }
            float city = 0f, frost = 0f;
            for (int i = 0; i < EquipmentComponent.SlotCount; i++)
            {
                for (int tier = 0; tier < 2; tier++)
                {
                    string id = (tier == 0 ? "city_" : "frostpine_") + SOGenerators.ArmorSuffix((EquipmentSlot)i);
                    ArmorItemSO a = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + id + ".asset");
                    if (a == null || a.Slot != (EquipmentSlot)i || a.MaxDurability <= 0f || a.Icon == null || a.IntactMesh == null || a.WornMesh == null) { Error("Incomplete armor: " + id, ref errors); continue; }
                    if (tier == 0) city += a.Warmth; else frost += a.Warmth;
                    if (a.Icon.texture.width != 64 || a.Icon.texture.height != 64 || a.Icon.texture.filterMode != FilterMode.Point) Error("Invalid armor placeholder icon: " + id, ref errors);
                }
            }
            if (!Mathf.Approximately(city, 52f) || !Mathf.Approximately(frost, 100f)) Error("Default cold gear totals differ from GDD.", ref errors);
            if (root.GetComponentsInChildren<EquipmentSlotView>(true).Length != 5 || root.GetComponentInChildren<InventoryTabs>(true) == null) Error("Missing anatomical equipment or tabs.", ref errors);
            return errors;
        }
        private static void Error(string message, ref int errors) { errors++; Debug.LogError(message); }
        /// <summary>Checks single-hit walk surfaces between rim sectors and at the final ledge/floor junction.</summary>
        public static void ValidateGeometry(Scene scene)
        {
            if (!scene.IsValid()) throw new InvalidOperationException("Batch 3 scene missing.");
            GameBalanceSO balance = SOGenerators.EnsureBalance(); Physics.SyncTransforms();
            const int sides = 24;
            for (int side = 0; side < sides; side++) for (int sample = -2; sample <= 2; sample++)
            {
                float angle = (side * 360f / sides + sample * 2.3f) * Mathf.Deg2Rad;
                Vector3 point = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * (balance.ShaftRadius + 5f);
                RaycastHit[] hits = Physics.RaycastAll(point + Vector3.up * 0.1f, Vector3.down, 0.2f, (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer), QueryTriggerInteraction.Ignore);
                if (hits.Length != 1) throw new InvalidOperationException("Hub rim has overlapping or missing walk surfaces at sector " + side);
            }
            Vector3 bottom = new Vector3(0f, -balance.GreyboxDepth + 0.1f, balance.ShaftRadius - 0.7f);
            if (Physics.RaycastAll(bottom, Vector3.down, 0.2f, 1 << Constants.GroundLayer).Length != 1) throw new InvalidOperationException("Bottom ledge duplicates or misses the floor.");
        }
    }
}
