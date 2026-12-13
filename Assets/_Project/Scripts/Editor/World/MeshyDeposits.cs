using Abyss.Core;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools.World
{
    /// <summary>Meshy-modelled resource deposits (flat per-face vertex colours + emissive alpha for the Abyss/Prop shader,
    /// Tools/AssetWork/Batch10/deposits_vc.py) that replace the procedural rocks of the same mesh id.</summary>
    public static class MeshyDeposits
    {
        /// <summary>Folder of the deposit_&lt;meshId&gt;.fbx models.</summary>
        public const string Folder = Constants.ProjectRoot + "/Models/Deposits/";

        private static readonly string[] Ids = { "ore_quartz", "ore_crystal", "ore_shard", "ore_chitin", "relic_geode" };

        /// <summary>Mesh drawn for a deposit id: the Meshy model when imported, else the procedural one; scale fits the Meshy
        /// model to the procedural footprint so colliders, spacing and pick-up reach stay as tuned.</summary>
        public static Mesh Resolve(string meshId, out float scale)
        {
            scale = 1f;
            Mesh procedural = ProceduralMeshes.Get(meshId);
            Mesh deposit = Get(meshId);
            if (deposit == null || procedural == null) return procedural;
            float target = Mathf.Max(procedural.bounds.size.x, procedural.bounds.size.z);
            float source = Mathf.Max(deposit.bounds.size.x, deposit.bounds.size.z);
            if (source > 0.01f && target > 0.01f) scale = target / source;
            return deposit;
        }

        /// <summary>Imported Meshy deposit mesh for this id, or null when the id keeps its procedural model.</summary>
        public static Mesh Get(string meshId)
        {
            if (System.Array.IndexOf(Ids, meshId) < 0) return null;
            string path = Folder + "deposit_" + meshId + ".fbx";
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) return null;
            // only the Mesh sub-asset is used: the FBX carries Y-up mesh data (bake_space_transform), so no root rotation is lost
            if (importer.bakeAxisConversion || importer.materialImportMode != ModelImporterMaterialImportMode.None || importer.importAnimation || importer.importCameras || importer.importLights)
            {
                importer.bakeAxisConversion = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = false; importer.animationType = ModelImporterAnimationType.None;
                importer.importCameras = false; importer.importLights = false;
                importer.SaveAndReimport();
            }
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Mesh mesh) return mesh;
            return null;
        }
    }
}
