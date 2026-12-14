using Abyss.Core;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private const string PropModelRoot = Constants.ProjectRoot + "/Models/Props";
        private const float PitonEmbed = 0.14f, PitonTrigger = 0.18f;

        /// <summary>Meshy models for the dropped backpack and the placed piton replace their greybox primitives in the
        /// prefabs (the scene keeps the same prefab references). Idempotent.</summary>
        private static void BuildPropModels()
        {
            foreach (string id in new[] { "prop_loot_backpack", "prop_piton" })
            {
                ModelImporter importer = AssetImporter.GetAtPath(PropModelRoot + "/" + id + ".fbx") as ModelImporter;
                if (importer == null || importer.userData == "abyss-prop-v1") continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None; importer.importAnimation = false; importer.animationType = ModelImporterAnimationType.None;
                importer.importNormals = ModelImporterNormals.Import; importer.userData = "abyss-prop-v1";
                importer.SaveAndReimport();
            }
            DressPrefab(Constants.ProjectRoot + "/Prefabs/LootBag.prefab", "prop_loot_backpack", "DroppedPack", Vector3.zero, Quaternion.identity);
            // the anchor faces out of the wall (LookRotation(wallNormal)): the spike goes in along -Z, the ring stays outside
            DressPrefab(Constants.ProjectRoot + "/Prefabs/Traversal/AnchorPiton.prefab", "prop_piton", null, new Vector3(0f, 0f, -PitonEmbed), Quaternion.Euler(90f, 0f, 0f));
        }

        private static void DressPrefab(string prefabPath, string id, string greybox, Vector3 offset, Quaternion turn)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(PropModelRoot + "/" + id + ".fbx");
            if (asset == null || AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) return;
            Material material = EnsureLitTexturedMaterial(PropModelRoot + "/" + id + ".mat", PropModelRoot + "/" + id + "_base_color.png");
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Transform old = root.transform.Find(id); if (old != null) Object.DestroyImmediate(old.gameObject);
                if (greybox != null) { Transform box = root.transform.Find(greybox); if (box != null) Object.DestroyImmediate(box.gameObject); }
                else
                {
                    // the piton prefab is itself the greybox sphere: keep its trigger, drop the mesh and the 0.25 scale
                    MeshRenderer sphere = root.GetComponent<MeshRenderer>(); if (sphere != null) Object.DestroyImmediate(sphere);
                    MeshFilter filter = root.GetComponent<MeshFilter>(); if (filter != null) Object.DestroyImmediate(filter);
                    root.transform.localScale = Vector3.one;
                    SphereCollider trigger = root.GetComponent<SphereCollider>(); if (trigger != null) { trigger.radius = PitonTrigger; trigger.center = Vector3.zero; trigger.isTrigger = true; }
                }
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                model.name = id; model.transform.localPosition = offset; model.transform.localRotation = turn * model.transform.localRotation; // keep the FBX axis fix
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterial = material; r.gameObject.layer = root.layer; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
                foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                model.layer = root.layer;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
