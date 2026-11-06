using System.Collections.Generic;
using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static void BuildWeaponVisuals(Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            List<WeaponVisuals.Binding> views = new List<WeaponVisuals.Binding>();
            string[] ids = { "spear", "bow", "crystal_sword" };
            foreach (string id in ids)
            {
                WeaponItemSO data = (WeaponItemSO)LoadItem(id); SerializedObject s = new SerializedObject(data);
                for (int worn = 0; worn < 2; worn++)
                {
                    string property = worn == 0 ? "intactMesh" : "wornMesh";
                    if (s.FindProperty(property).objectReferenceValue == null) s.FindProperty(property).objectReferenceValue = MakeWeaponPlaceholder(data, worn != 0, theme);
                }
                s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(data);
                GameObject intact = (GameObject)PrefabUtility.InstantiatePrefab(data.IntactMesh, player), wornModel = (GameObject)PrefabUtility.InstantiatePrefab(data.WornMesh, player);
                intact.transform.localPosition = wornModel.transform.localPosition = new Vector3(0.48f, 0.95f, 0.25f); intact.SetActive(false); wornModel.SetActive(false);
                views.Add(new WeaponVisuals.Binding { definition = data, intact = intact, worn = wornModel });
            }
            player.gameObject.AddComponent<WeaponVisuals>().Configure(balance, player.GetComponent<InventoryComponent>(), views.ToArray());
            foreach (string name in new[] { "IntactTool", "WornTool" })
            { Transform tool = player.Find(name); if (tool != null) { Vector3 pos = tool.localPosition; pos.x = -0.45f; tool.localPosition = pos; } }
        }
        private static GameObject MakeWeaponPlaceholder(WeaponItemSO data, bool worn, UIThemeSO theme)
        {
            string path = Constants.ProjectRoot + "/Models/Placeholders/weapon_" + data.ItemId + (worn ? "_worn" : "_intact") + ".prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (existing != null) return existing;
            GameObject root = new GameObject(data.ItemId + (worn ? "_worn" : "_intact")); Material wood = EnsureMaterial("WeaponWood", theme.Trail), blade = EnsureMaterial("WeaponBlade", data.ItemId == "crystal_sword" ? theme.LayerAccent(4) : theme.Text);
            if (data.IsRanged)
            {
                int segments = worn ? 3 : 7;
                for (int i = 0; i < segments; i++)
                {
                    float a = -70f + i * 20f; Vector3 position = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 0.4f - 0.35f, Mathf.Sin(a * Mathf.Deg2Rad) * 0.65f, 0f);
                    GameObject part = Primitive("BowLimb", PrimitiveType.Cube, root.transform, position, new Vector3(0.09f, 0.23f, 0.09f), wood, Constants.PlayerLayer); part.transform.localRotation = Quaternion.Euler(0f, 0f, -a); Object.DestroyImmediate(part.GetComponent<Collider>());
                }
                if (!worn) { GameObject cord = Primitive("BowString", PrimitiveType.Cube, root.transform, Vector3.left * 0.21f, new Vector3(0.02f, 1.2f, 0.02f), blade, Constants.PlayerLayer); Object.DestroyImmediate(cord.GetComponent<Collider>()); }
            }
            else
            {
                bool spear = data.ItemId == "spear";
                GameObject grip = Primitive("Grip", PrimitiveType.Cylinder, root.transform, Vector3.zero, new Vector3(0.08f, spear ? 0.7f : 0.2f, 0.08f), wood, Constants.PlayerLayer); Object.DestroyImmediate(grip.GetComponent<Collider>());
                GameObject tip = Primitive("Blade", PrimitiveType.Cube, root.transform, Vector3.up * (spear ? 0.8f : 0.5f), new Vector3(0.16f, worn ? 0.2f : spear ? 0.4f : 0.8f, 0.06f), blade, Constants.PlayerLayer); Object.DestroyImmediate(tip.GetComponent<Collider>());
            }
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path); Object.DestroyImmediate(root); return prefab;
        }
    }
}
