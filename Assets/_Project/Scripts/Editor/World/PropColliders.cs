using System;
using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;

namespace Abyss.EditorTools.World
{
    /// <summary>Which scattered props block the explorer and the collider each one gets. Grass, ferns, flowers and other
    /// soft plants stay passable; everything with a body (rock, wood, bone, crystal, stone) is solid.</summary>
    public static class PropColliders
    {
        private static readonly HashSet<string> Passable = new HashSet<string>
        {
            "shrub_snow", "broadleaf", "fern", "flowers", "dry_shrub", "glow_moss", "mushroom_glow", "herb_plant", "tall_grass",
            "flower_patch_a", "flower_patch_b", "bell_flower", "icicles", "frozen_root", "vine_hanging", "crystal_hanging", "rock_hanging", "blossom_vine",
            "pale_polyp", "vein_hanging", "frost_grass", "jungle_grass", "winter_heather", "snow_berry_bush", "blossom_shrub", "pebbles", "meadow_grass",
            "flower_field_pink", "flower_field_white", "flower_field_gold", "flower_field_lilac", "flower_field_blue",
        };

        /// <summary>Whether a prop needs a collider or trigger.</summary>
        public static bool IsSolid(string proto) => !Passable.Contains(proto);

        /// <summary>Adds the collision object of one instance under a cell's detail content.</summary>
        public static void Add(Transform content, ScatterInstance inst)
        {
            GameObject go = new GameObject(inst.Proto);
            go.transform.SetParent(content, false);
            go.transform.SetPositionAndRotation(inst.Position, inst.Rotation);
            go.transform.localScale = Vector3.one * inst.Scale;
            string id = inst.Proto;
            if (id == "snow_drift") { AbyssWorldGenerator.AddCushion(go, CushionKind.SnowDrift, Vector3.up * 1.1f, 2.7f); return; } // no solid body: the explorer sinks in
            if (id.StartsWith("jungle_tree", StringComparison.Ordinal)) { Crown(go, 15.5f, 6.4f); Capsule(go, 0.8f, 12f, 0); return; }
            if (id.StartsWith("blossom_tree", StringComparison.Ordinal)) { Crown(go, 6.6f, 4.4f); Capsule(go, 0.5f, 6f, 0); return; }
            if (id.StartsWith("boulder", StringComparison.Ordinal) || id == "sand_boulder" || id == "geode_rock" || id == "white_stone") { Sphere(go, Vector3.up * 0.5f, 1.1f); return; }
            if (id == "moss_mound") { Sphere(go, Vector3.up * 0.5f, 0.7f); return; }
            switch (id)
            {
                case "rib_bones": // the spine, and a wall of ribs on each side: walk in from the ends
                    Box(go, Vector3.up * 0.16f, new Vector3(0.5f, 0.32f, 6.2f), Constants.GroundLayer);
                    Box(go, new Vector3(-2.15f, 1.6f, 0.1f), new Vector3(0.4f, 3.2f, 5.7f), Constants.ClimbableLayer);
                    Box(go, new Vector3(2.15f, 1.6f, 0.1f), new Vector3(0.4f, 3.2f, 5.7f), Constants.ClimbableLayer);
                    return;
                case "log_fallen": Box(go, Vector3.up * 0.36f, new Vector3(5.1f, 0.74f, 0.8f), Constants.GroundLayer); return;
                case "hoodoo": Capsule(go, 0.85f, 5.2f, Constants.ClimbableLayer); return;
                case "ash_cactus": Capsule(go, 0.36f, 3.4f, 0); return;
                case "crystal_large": Capsule(go, 0.8f, 3.2f, Constants.ClimbableLayer); return;
                case "crystal_magenta": Capsule(go, 0.7f, 2.6f, Constants.ClimbableLayer); return;
                case "crystal_small": Capsule(go, 0.3f, 0.9f, 0); return;
                case "ice_cluster": Capsule(go, 0.7f, 2f, 0); return;
                case "obsidian_shard": Capsule(go, 0.48f, 0.95f, 0); return;
                case "trail_marker": Capsule(go, 0.5f, 1.05f, 0); return;
                case "pine_sapling": Capsule(go, 0.22f, 3.2f, 0); return;
                case "lantern_post": Capsule(go, 0.14f, 2.6f, 0); return;
                case "dune_mound": // a low walkable hump of sand: the explorer stands on it, never inside it
                    go.layer = Constants.GroundLayer; go.AddComponent<MeshCollider>().sharedMesh = ProceduralMeshes.Get("dune_mound"); return;
                case "skull_bones": Sphere(go, Vector3.up * 0.26f, 0.4f); return;
                case "heart_pod": Sphere(go, Vector3.up * 1.05f, 1.3f); return;
                case "bone_spire": // a thick base and a slimmer upper shaft, as wide as the mesh with its rings
                    Capsule(go, 1.05f, 4.6f, Constants.ClimbableLayer);
                    GameObject upper = new GameObject("Upper"); upper.transform.SetParent(go.transform, false); upper.layer = Constants.ClimbableLayer;
                    CapsuleCollider shaft = upper.AddComponent<CapsuleCollider>(); shaft.radius = 0.62f; shaft.height = 5.4f; shaft.center = Vector3.up * 6.1f;
                    return;
                case "vein_tendril": Capsule(go, 0.85f, 2.9f, 0); return; // the big tendrils are flesh: walk around them
                case "maw_flower": Capsule(go, 0.42f, 2.2f, 0); return;
                case "ruin_column": Capsule(go, 0.62f, 6.9f, Constants.ClimbableLayer); return;
                case "ruin_column_broken": Capsule(go, 0.62f, 4.4f, Constants.ClimbableLayer); return;
                case "ruin_wall": Box(go, Vector3.up * 2.25f, new Vector3(9f, 4.5f, 1.15f), Constants.ClimbableLayer); return;
                case "ruin_corner":
                    Box(go, new Vector3(-3.4f, 1.9f, 0f), new Vector3(7f, 3.8f, 1.05f), Constants.ClimbableLayer);
                    Box(go, new Vector3(0f, 1.6f, 3.4f), new Vector3(1.05f, 3.2f, 7f), Constants.ClimbableLayer);
                    return;
                case "ruin_arch": // walk through it
                    Box(go, new Vector3(-3.1f, 2.7f, 0f), new Vector3(1.5f, 5.4f, 1.6f), Constants.ClimbableLayer);
                    Box(go, new Vector3(3.1f, 2.7f, 0f), new Vector3(1.5f, 5.4f, 1.6f), Constants.ClimbableLayer);
                    Box(go, new Vector3(0f, 6.2f, 0f), new Vector3(8.4f, 1.6f, 1.9f), Constants.GroundLayer);
                    return;
                case "ruin_block": Box(go, Vector3.up * 0.55f, new Vector3(2.3f, 1.1f, 1.6f), Constants.GroundLayer); return;
                case "ruin_stairs":
                    for (int s = 0; s < 6; s++) Box(go, new Vector3(0f, 0.2f + s * 0.2f, 2f - s * 0.8f), new Vector3(5f, 0.4f + s * 0.4f, 0.86f), Constants.GroundLayer);
                    return;
                case "ruin_obelisk": Box(go, Vector3.up * 5.5f, new Vector3(1.9f, 11f, 1.9f), Constants.ClimbableLayer); return;
                case "ruin_head": Sphere(go, Vector3.up * 2.4f, 2.7f); go.GetComponent<SphereCollider>().gameObject.layer = Constants.ClimbableLayer; return;
                default: Capsule(go, 0.32f, 6f, 0); return; // pines
            }
        }

        private static void Crown(GameObject go, float height, float radius)
        {
            GameObject crown = new GameObject("Canopy"); crown.transform.SetParent(go.transform, false);
            AbyssWorldGenerator.AddCushion(crown, CushionKind.Canopy, Vector3.up * height, radius);
        }

        private static void Capsule(GameObject go, float radius, float height, int layer)
        {
            go.layer = layer;
            CapsuleCollider capsule = go.AddComponent<CapsuleCollider>();
            capsule.radius = radius; capsule.height = Mathf.Max(height, radius * 2f); capsule.center = Vector3.up * capsule.height * 0.5f;
        }

        private static void Sphere(GameObject go, Vector3 centre, float radius)
        {
            go.layer = Constants.GroundLayer;
            SphereCollider sphere = go.AddComponent<SphereCollider>(); sphere.center = centre; sphere.radius = radius;
        }

        private static void Box(GameObject go, Vector3 centre, Vector3 size, int layer)
        {
            GameObject part = go;
            if (go.GetComponent<Collider>() != null || go.layer != layer)
            {
                if (go.GetComponent<Collider>() == null) go.layer = layer;
                else { part = new GameObject("Part"); part.transform.SetParent(go.transform, false); part.layer = layer; }
            }
            BoxCollider box = part.AddComponent<BoxCollider>(); box.center = centre; box.size = size;
        }
    }
}
