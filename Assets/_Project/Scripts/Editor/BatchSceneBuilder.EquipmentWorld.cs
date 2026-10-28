using System.Collections.Generic;
using System.IO;
using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static GameObject VisualPart(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject part = Primitive(name, type, parent, position, scale, material, Constants.PlayerLayer);
            Object.DestroyImmediate(part.GetComponent<Collider>()); return part;
        }
        private static void BuildArmorVisuals(Transform player, EquipmentComponent equipment, GameBalanceSO balance, UIThemeSO theme)
        {
            Renderer grey = player.Find("ExplorerGreybox").GetComponent<Renderer>(); grey.enabled = false;
            Material skin = EnsureMaterial("PlaceholderSkin", theme.Trail), dark = EnsureMaterial("PlaceholderUnderclothes", theme.Panel);
            Transform mannequin = new GameObject("ExplorerMannequin").transform; mannequin.SetParent(player, false);
            VisualPart("Face", PrimitiveType.Sphere, mannequin, new Vector3(0f, 1.64f, 0.05f), Vector3.one * 0.39f, skin);
            VisualPart("Body", PrimitiveType.Cube, mannequin, new Vector3(0f, 1.04f, 0f), new Vector3(0.5f, 0.66f, 0.32f), dark);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                VisualPart("Arm", PrimitiveType.Cube, mannequin, new Vector3(sign * 0.4f, 1f, 0f), new Vector3(0.17f, 0.7f, 0.2f), skin);
                VisualPart("Leg", PrimitiveType.Cube, mannequin, new Vector3(sign * 0.16f, 0.43f, 0f), new Vector3(0.2f, 0.7f, 0.2f), dark);
            }
            VisualPart("Backpack", PrimitiveType.Cube, mannequin, new Vector3(0f, 1.15f, -0.31f), new Vector3(0.48f, 0.55f, 0.28f), EnsureMaterial("PlaceholderPack", theme.LayerAccent(2)));
            List<ArmorVisuals.Binding> bindings = new List<ArmorVisuals.Binding>();
            for (int tier = 0; tier < 2; tier++) for (int i = 0; i < EquipmentComponent.SlotCount; i++)
            {
                string id = (tier == 0 ? "city_" : "frostpine_") + SOGenerators.ArmorSuffix((EquipmentSlot)i);
                ArmorItemSO data = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + id + ".asset");
                GameObject intactAsset = ArmorPlaceholder(data, false, theme), wornAsset = ArmorPlaceholder(data, true, theme);
                SerializedObject s = new SerializedObject(data);
                if (data.IntactMesh == null || AssetDatabase.GetAssetPath(data.IntactMesh).Contains("/Placeholders/")) s.FindProperty("intactMesh").objectReferenceValue = intactAsset;
                if (data.WornMesh == null || AssetDatabase.GetAssetPath(data.WornMesh).Contains("/Placeholders/")) s.FindProperty("wornMesh").objectReferenceValue = wornAsset;
                s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(data);
                GameObject intact = (GameObject)PrefabUtility.InstantiatePrefab(data.IntactMesh, player);
                GameObject worn = (GameObject)PrefabUtility.InstantiatePrefab(data.WornMesh, player);
                bindings.Add(new ArmorVisuals.Binding { definition = data, intact = intact, worn = worn }); intact.SetActive(false); worn.SetActive(false);
            }
            player.gameObject.AddComponent<ArmorVisuals>().Configure(equipment, balance, bindings.ToArray());
        }
        private static GameObject ArmorPlaceholder(ArmorItemSO data, bool worn, UIThemeSO theme)
        {
            string folder = Constants.ProjectRoot + "/Prefabs/Placeholders/"; Directory.CreateDirectory(folder); AssetDatabase.Refresh();
            string path = folder + data.ItemId + (worn ? "_worn.prefab" : "_intact.prefab");
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (existing != null) return existing;
            Material cloth = EnsureMaterial(data.Tier == 0 ? "CityCloth" : data.Tier == 1 ? "FrostpineCloth" : "ArmorTier_" + data.Tier, data.Tier == 0 ? Color.Lerp(theme.Trail, theme.Panel, 0.35f) : theme.LayerAccent(data.Tier));
            Material trim = EnsureMaterial(worn ? "WornClothTrim" : "ArmorTrim", worn ? theme.Panel : theme.Text);
            GameObject root = new GameObject(data.ItemId + (worn ? "_worn" : "_intact")); Transform t = root.transform;
            switch (data.Slot)
            {
                case EquipmentSlot.Head:
                    VisualPart("Hood", PrimitiveType.Cube, t, new Vector3(0f, 1.84f, -0.01f), new Vector3(0.49f, worn ? 0.15f : 0.26f, 0.48f), cloth);
                    VisualPart("Brow", PrimitiveType.Cube, t, new Vector3(0f, 1.73f, 0.23f), new Vector3(0.5f, 0.07f, 0.08f), trim); break;
                case EquipmentSlot.Torso:
                    VisualPart("Coat", PrimitiveType.Cube, t, new Vector3(0f, 1.05f, 0f), new Vector3(0.61f, worn ? 0.52f : 0.72f, 0.4f), cloth);
                    VisualPart("Belt", PrimitiveType.Cube, t, new Vector3(0f, 0.81f, 0.21f), new Vector3(0.63f, 0.08f, 0.04f), trim);
                    for (int sign = -1; sign <= 1; sign += 2) VisualPart("Sleeve", PrimitiveType.Cube, t, new Vector3(sign * 0.4f, 1.07f, 0f), new Vector3(0.23f, worn && sign < 0 ? 0.2f : 0.5f, 0.25f), cloth); break;
                case EquipmentSlot.Legs:
                    for (int sign = -1; sign <= 1; sign += 2) VisualPart("TrouserLeg", PrimitiveType.Cube, t, new Vector3(sign * 0.16f, 0.49f, 0f), new Vector3(0.25f, worn ? 0.45f : 0.67f, 0.27f), cloth); break;
                case EquipmentSlot.Boots:
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        VisualPart("Boot", PrimitiveType.Cube, t, new Vector3(sign * 0.16f, 0.16f, 0.07f), new Vector3(0.28f, worn ? 0.18f : 0.29f, 0.44f), cloth);
                        VisualPart("Sole", PrimitiveType.Cube, t, new Vector3(sign * 0.16f, 0.05f, 0.07f), new Vector3(0.3f, 0.06f, 0.47f), trim);
                    } break;
                default:
                    for (int sign = -1; sign <= 1; sign += 2) VisualPart("Glove", PrimitiveType.Cube, t, new Vector3(sign * 0.4f, 0.68f, 0.02f), new Vector3(0.24f, worn ? 0.14f : 0.25f, 0.26f), cloth); break;
            }
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path); Object.DestroyImmediate(root); return prefab;
        }
        private static void ImproveWorldPlaceholders(Transform root, UIThemeSO theme, GameBalanceSO balance)
        {
            ExtractableNode[] nodes = root.GetComponentsInChildren<ExtractableNode>(true);
            for (int i = 0; i < nodes.Length; i++)
            {
                string id = nodes[i].name.Replace("Resource_", string.Empty);
                Mesh mesh = ResourceMesh(id); nodes[i].GetComponent<MeshFilter>().sharedMesh = mesh;
                nodes[i].transform.localScale = Vector3.one;
                Color c = id == "herb" ? theme.LayerAccent(2) : id == "quartz" ? theme.LayerAccent(4) : id == "water" ? theme.Accent : id == "meat" ? theme.Warning : theme.Trail;
                nodes[i].GetComponent<Renderer>().sharedMaterial = EnsureMaterial("Resource_" + id, c);
            }
            Transform forge = root.Find("SurvivalResources/HubForge");
            if (forge != null)
            {
                forge.GetComponent<Renderer>().sharedMaterial = EnsureMaterial("ForgeIron", theme.Panel);
                VisualPart("Anvil", PrimitiveType.Cube, forge, new Vector3(0f, 0.7f, 0f), new Vector3(1.4f, 0.4f, 0.7f), EnsureMaterial("ForgeMetal", theme.Text));
                VisualPart("Fire", PrimitiveType.Sphere, forge, new Vector3(0f, 0.2f, 0.6f), Vector3.one * 0.3f, EnsureMaterial("ForgeFire", theme.Warning));
            }
            GameObject chest = new GameObject("FrostpineSupplyChest"); chest.layer = Constants.InteractableLayer; chest.transform.SetParent(root, false); chest.transform.position = new Vector3(-5f, 0.45f, balance.ShaftRadius + 6f);
            BoxCollider trigger = chest.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.size = new Vector3(1.6f, 1f, 1f);
            Material blue = EnsureMaterial("ChestBlue", theme.Accent), trim = EnsureMaterial("ChestTrim", theme.Trail);
            VisualPart("Body", PrimitiveType.Cube, chest.transform, Vector3.zero, new Vector3(1.5f, 0.7f, 0.9f), blue);
            Transform lid = new GameObject("LidPivot").transform; lid.SetParent(chest.transform, false); lid.localPosition = new Vector3(0f, 0.35f, -0.45f);
            VisualPart("Lid", PrimitiveType.Cube, lid, new Vector3(0f, 0f, 0.45f), new Vector3(1.6f, 0.2f, 1f), trim);
            VisualPart("Lock", PrimitiveType.Cube, chest.transform, new Vector3(0f, 0.15f, 0.48f), new Vector3(0.2f, 0.25f, 0.1f), trim);
            InventoryComponent.StarterStack[] stock = new InventoryComponent.StarterStack[7];
            for (int i = 0; i < 5; i++) stock[i] = new InventoryComponent.StarterStack { item = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + "frostpine_" + SOGenerators.ArmorSuffix((EquipmentSlot)i) + ".asset"), amount = 1 };
            stock[5] = Starter("wolf_pelt", 12); stock[6] = Starter("repair_kit", 3); chest.AddComponent<EquipmentChest>().Configure(stock, lid);
        }
        private static Mesh ResourceMesh(string id)
        {
            string folder = Constants.ProjectRoot + "/Models/Placeholders/"; Directory.CreateDirectory(folder); AssetDatabase.Refresh();
            string path = folder + "resource_" + id + ".asset"; Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (existing != null) return existing;
            GameObject prototype = new GameObject("ResourcePrototype"); List<CombineInstance> combines = new List<CombineInstance>();
            System.Action<PrimitiveType, Vector3, Vector3, Vector3> part = (type, pos, scale, rotation) =>
            {
                GameObject p = GameObject.CreatePrimitive(type); p.transform.SetParent(prototype.transform, false); p.transform.localPosition = pos; p.transform.localScale = scale; p.transform.localEulerAngles = rotation;
                combines.Add(new CombineInstance { mesh = p.GetComponent<MeshFilter>().sharedMesh, transform = p.transform.localToWorldMatrix });
            };
            if (id == "wood") { part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.3f, 0.65f, 0.3f), new Vector3(0f, 0f, 90f)); part(PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0.15f), new Vector3(0.25f, 0.55f, 0.25f), new Vector3(0f, 25f, 90f)); }
            else if (id == "herb") { part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.07f, 0.45f, 0.07f), Vector3.zero); for (int i = -1; i <= 1; i++) part(PrimitiveType.Cube, new Vector3(i * 0.18f, 0.12f + i * 0.14f, 0f), new Vector3(0.45f, 0.1f, 0.2f), new Vector3(0f, 0f, i * 35f)); }
            else if (id == "water") { part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.45f, 0.35f, 0.45f), Vector3.zero); part(PrimitiveType.Cylinder, Vector3.up * 0.43f, new Vector3(0.2f, 0.12f, 0.2f), Vector3.zero); }
            else if (id == "quartz") { for (int i = -1; i <= 1; i++) part(PrimitiveType.Cube, new Vector3(i * 0.3f, 0f, 0f), new Vector3(0.28f, 0.9f - Mathf.Abs(i) * 0.25f, 0.28f), new Vector3(0f, 45f, i * 20f)); }
            else if (id == "relic") { part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.6f, 0.1f, 0.6f), new Vector3(90f, 0f, 0f)); part(PrimitiveType.Cube, Vector3.zero, new Vector3(0.14f, 0.38f, 0.25f), Vector3.zero); }
            else { part(PrimitiveType.Capsule, Vector3.zero, new Vector3(0.6f, 0.35f, 0.6f), new Vector3(0f, 0f, 65f)); part(PrimitiveType.Cylinder, Vector3.right * 0.45f, new Vector3(0.12f, 0.3f, 0.12f), new Vector3(0f, 0f, 80f)); }
            Mesh mesh = new Mesh { name = "Resource_" + id }; mesh.CombineMeshes(combines.ToArray()); mesh.RecalculateBounds(); AssetDatabase.CreateAsset(mesh, path); Object.DestroyImmediate(prototype); return mesh;
        }
    }
}

