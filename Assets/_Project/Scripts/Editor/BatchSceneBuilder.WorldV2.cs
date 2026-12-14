using System;
using System.Collections.Generic;
using System.IO;
using Abyss.AI;
using Abyss.Core;
using Abyss.EditorTools.World;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        /// <summary>Cumulative Batch 7 scene: the Batch 6 game in the real Frostpine crater (hub village, layers 1-2).</summary>
        public const string Batch7ScenePath = Constants.ProjectRoot + "/Scenes/Batch7_World.unity";
        /// <summary>Streamed 100 m bands of the generated crater (layers 0-2).</summary>
        public const string WorldSegmentsV2Path = Constants.ProjectRoot + "/Scenes/WorldSegmentsV2/";
        private const string WorldV2Root = "__Batch7World";
        private const string VillageModelRoot = Constants.ProjectRoot + "/Models/Village";
        private const string VillageSourceFolder = "Tools/AssetWork/Batch7/village/work";
        private const string WorldMaterialFolder = Constants.ProjectRoot + "/Materials/WorldV2/";
        /// <summary>Meshy village buildings (models in Models/Village).</summary>
        public static readonly string[] VillageBuildingIds = { "bld_merchant_post", "bld_forge", "bld_tailor", "bld_cartographer_tower", "bld_elder_lodge", "bld_resonance_shrine", "bld_cabin_small", "bld_house_two_story", "bld_tent_explorer", "bld_tent_expedition", "bld_relic_lift" };

        private struct BuildingPlacement { public string Id; public Vector3 Position; public float Yaw; public float Radius; }

        private static readonly BuildingPlacement[] VillageLayout =
        {
            new BuildingPlacement { Id = "bld_merchant_post", Position = new Vector3(-8.5f, 0f, 30f), Yaw = 180f, Radius = 4.2f },
            new BuildingPlacement { Id = "bld_forge", Position = new Vector3(1f, 0f, 32f), Yaw = 180f, Radius = 4.4f },
            new BuildingPlacement { Id = "bld_tailor", Position = new Vector3(10.5f, 0f, 30f), Yaw = 180f, Radius = 3.8f },
            new BuildingPlacement { Id = "bld_cartographer_tower", Position = new Vector3(-24f, 0f, 16f), Yaw = 150f, Radius = 3.2f },
            new BuildingPlacement { Id = "bld_relic_lift", Position = new Vector3(30f, 0f, 11f), Yaw = 180f, Radius = 3.5f },
            new BuildingPlacement { Id = "bld_elder_lodge", Position = new Vector3(26f, 0f, 33f), Yaw = 205f, Radius = 8f },
            new BuildingPlacement { Id = "bld_resonance_shrine", Position = new Vector3(-31f, 0f, 34f), Yaw = 135f, Radius = 4.8f },
            new BuildingPlacement { Id = "bld_tent_expedition", Position = new Vector3(37f, 0f, 48f), Yaw = 230f, Radius = 4.2f },
            new BuildingPlacement { Id = "bld_tent_explorer", Position = new Vector3(-38f, 0f, 48f), Yaw = 160f, Radius = 2.4f },
            new BuildingPlacement { Id = "bld_tent_explorer", Position = new Vector3(-31f, 0f, 56f), Yaw = 205f, Radius = 2.4f },
            new BuildingPlacement { Id = "bld_tent_explorer", Position = new Vector3(42f, 0f, 63f), Yaw = 250f, Radius = 2.4f },
            new BuildingPlacement { Id = "bld_tent_explorer", Position = new Vector3(48f, 0f, 54f), Yaw = 220f, Radius = 2.4f },
            new BuildingPlacement { Id = "bld_tent_explorer", Position = new Vector3(-15f, 0f, 42f), Yaw = 175f, Radius = 2.4f },
            new BuildingPlacement { Id = "bld_cabin_small", Position = new Vector3(-48f, 0f, 73f), Yaw = 150f, Radius = 4.4f },
            new BuildingPlacement { Id = "bld_cabin_small", Position = new Vector3(53f, 0f, 81f), Yaw = 220f, Radius = 4.4f },
            new BuildingPlacement { Id = "bld_cabin_small", Position = new Vector3(-21f, 0f, 93f), Yaw = 180f, Radius = 4.4f },
            new BuildingPlacement { Id = "bld_cabin_small", Position = new Vector3(29f, 0f, 106f), Yaw = 200f, Radius = 4.4f },
            new BuildingPlacement { Id = "bld_cabin_small", Position = new Vector3(-57f, 0f, 101f), Yaw = 120f, Radius = 4.4f },
            new BuildingPlacement { Id = "bld_house_two_story", Position = new Vector3(-30f, 0f, 71f), Yaw = 170f, Radius = 4.6f },
            new BuildingPlacement { Id = "bld_house_two_story", Position = new Vector3(18f, 0f, 75f), Yaw = 190f, Radius = 4.6f },
            new BuildingPlacement { Id = "bld_house_two_story", Position = new Vector3(1f, 0f, 119f), Yaw = 180f, Radius = 4.6f },
            new BuildingPlacement { Id = "bld_house_two_story", Position = new Vector3(45f, 0f, 97f), Yaw = 225f, Radius = 4.6f },
        };

        private static readonly Vector2[][] VillagePaths =
        {
            new[] { new Vector2(0f, 16f), new Vector2(0f, 26f), new Vector2(-1f, 46f), new Vector2(-5f, 70f), new Vector2(-1f, 95f), new Vector2(1f, 116f) },
            new[] { new Vector2(-1f, 46f), new Vector2(-20f, 47f), new Vector2(-35f, 53f), new Vector2(-47f, 70f), new Vector2(-56f, 98f) },
            new[] { new Vector2(-1f, 46f), new Vector2(20f, 46f), new Vector2(36f, 52f), new Vector2(49f, 78f) },
            new[] { new Vector2(-5f, 70f), new Vector2(-28f, 72f) },
            new[] { new Vector2(-1f, 95f), new Vector2(15f, 99f), new Vector2(28f, 104f), new Vector2(44f, 96f) },
            new[] { new Vector2(-1f, 95f), new Vector2(-20f, 93f) },
            new[] { new Vector2(8f, 20f), new Vector2(20f, 22f), new Vector2(29f, 17f) },
            new[] { new Vector2(-8f, 20f), new Vector2(-20f, 26f), new Vector2(-30f, 33f) },
            new[] { new Vector2(0f, 26f), new Vector2(18f, 29f), new Vector2(24f, 31f) },
        };

        /// <summary>Opens the Batch 7 scene with every streamed crater band loaded, so the Scene view shows the real world
        /// (in play mode the bands stream in by depth behind the fog).</summary>
        [MenuItem("Tools/Abyss/Open Batch 7 World (all bands)")]
        public static void OpenBatch7AllBands()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(Batch7ScenePath, OpenSceneMode.Single);
            for (int band = 0; band < AbyssWorldGenerator.BandCount; band++)
            {
                string path = WorldSegmentsV2Path + "crater_band_" + band + ".unity";
                if (File.Exists(path)) EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }
            SceneManager.SetActiveScene(SceneManager.GetSceneByPath(Batch7ScenePath));
        }

        /// <summary>Builds the whole chain (Batches 1-6) and then the Batch 7 world.</summary>
        [MenuItem("Tools/Abyss/Build Batch 7 World")]
        public static void BuildBatch7World() => UIBuilder.PrepareResources(BuildBatch7WorldReady, Debug.LogException);

        /// <summary>Rebuilds Batch 6 and then the Batch 7 world on top of it.</summary>
        public static void BuildBatch7WorldReady() { BuildBatch6Ready(); BuildBatch7WorldFromBatch6(); }

        /// <summary>Builds the Batch 7 world from the saved Batch 6 scene (idempotent; Batch 6 is left untouched).</summary>
        public static void BuildBatch7WorldFromBatch6()
        {
            ProceduralMeshes.ResetCache();
            GameBalanceSO balance = SOGenerators.EnsureBalance();
            SOGenerators.GenerateFrontierData(); // axes, choppable trees, finite nodes and floating drops before any band is built
            TreeChopping.Reset();
            UIThemeSO theme = AssetDatabase.LoadAssetAtPath<UIThemeSO>(UIBuilder.ThemePath);
            AbyssLayerSO[] layers = SOGenerators.LoadWorldLayers();
            Scene source = SceneManager.GetSceneByPath(Batch6ScenePath);
            bool openedSource = false;
            if (!source.IsValid() || !source.isLoaded)
            {
                bool untitled = false;
                for (int i = 0; i < SceneManager.sceneCount; i++) if (string.IsNullOrEmpty(SceneManager.GetSceneAt(i).path)) untitled = true;
                // an unsaved untitled scene (batchmode start) blocks additive scene creation: replace it
                source = EditorSceneManager.OpenScene(Batch6ScenePath, untitled ? OpenSceneMode.Single : OpenSceneMode.Additive); openedSource = true;
            }
            Scene scene = SceneManager.GetSceneByPath(Batch7ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                scene = File.Exists(Batch7ScenePath) ? EditorSceneManager.OpenScene(Batch7ScenePath, OpenSceneMode.Additive) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            if (string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene, Batch7ScenePath); // titled before any additive band scene is created
            SceneManager.SetActiveScene(scene);
            foreach (GameObject old in scene.GetRootGameObjects()) Object.DestroyImmediate(old);
            GameObject generated = Object.Instantiate(FindRoot(source, HeartbeatRoot)); generated.name = WorldV2Root;
            SceneManager.MoveGameObjectToScene(generated, scene);
            Transform player = generated.GetComponentInChildren<ThirdPersonClimbController>(true).transform;
            Camera view = player.parent.GetComponentInChildren<Camera>(true);
            view.farClipPlane = 1500f;
            RemoveShaftGreybox(generated);

            Materials materials = EnsureWorldMaterials();
            RegisterWorldFlats(); // camps, encounters, pyramids and ruins flatten their ground before the terrain is sampled
            ShiftHub(generated); // the whole hub moves north onto the rim of the round bowl
            CampDefinitionSO[] camps = RelocateGameplay(generated); // camps, encounters and colossi move onto the terraces
            RelocateFinale(generated, balance); // the Guardian, the heart and the ending move to the altar over the pit
            List<WorldSite> sites = CollectSites();
            HideSitePlaceholders(generated);
            AbyssWorldGenerator.Prepare();
            WriteCaveTeleports(balance);
            WriteLayerDestinations(generated, camps);
            RelocateShaftColumn(generated); // nodes that sat on the old shaft's ledges move onto terraces at the same depth
            AbyssSegmentReference[] crater = BuildCraterSegments(sites, camps, materials, balance, theme, out List<ScatterInstance> scatter);
            SceneManager.SetActiveScene(scene);

            AbyssLayerManager manager = generated.GetComponent<AbyssLayerManager>();
            SerializedProperty oldSegments = new SerializedObject(manager).FindProperty("segments");
            List<AbyssSegmentReference> all = new List<AbyssSegmentReference>(crater);
            for (int i = 0; i < oldSegments.arraySize; i++)
            {
                SerializedProperty s = oldSegments.GetArrayElementAtIndex(i);
                float upper = s.FindPropertyRelative("upperY").floatValue;
                if (upper <= AbyssCrater.BottomY + 0.01f) all.Add(new AbyssSegmentReference(s.FindPropertyRelative("scenePath").stringValue, upper, s.FindPropertyRelative("lowerY").floatValue));
            }
            manager.Configure(player, balance, layers, all.ToArray());
            EditorUtility.SetDirty(manager);

            BuildDropRopes(generated.transform, balance, theme);
            BuildProxySilhouette(generated.transform, materials, crater);
            BuildWorldV2Resources(generated.transform, player, balance, scatter);
            AdoptVillageInteractables(generated);
            DressTrainingWall(generated, materials);
            BuildAtmosphereV2(generated, player, view, layers, balance, theme);
            WireVeinPulse(generated, balance);
            WireFoliage(generated, player, balance);
            BuildAnimationFeel(player, view, balance);
            AddHeartWorldStrings();
            ProximityStreamer streamer = generated.AddComponent<ProximityStreamer>(); streamer.Configure(player, view);
            BuildGlassInterface(generated, theme, balance, layers);
            BuildBatch9(generated, theme, balance); // Batch 9: campaign, title flow, onboarding, clean start, roaming wildlife

            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, Batch7ScenePath);
            RegisterBatch7Scenes(crater);
            if (openedSource) EditorSceneManager.CloseScene(source, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Batch7ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Abyss: Batch 7 world built (" + crater.Length + " crater bands, " + scatter.Count + " props, flipped tris " + AbyssWorldGenerator.FlippedTriangles + " [" + string.Join(",", AbyssWorldGenerator.FlippedByBowl) + "]).");
        }

        // ------------------------------------------------------------------------------------------- materials
        private struct Materials { public Material Hub, Gorge, Canopy, Basin, Prism, PrismCave, Garden, Heart, Plateau, Cave, Prop, Foliage, HeartProp, HeartFoliage, Water, Pool, SandFall, Ice, Building; }

        private static Material EnsureShaderMaterial(string name, string shaderName)
        {
            Directory.CreateDirectory(WorldMaterialFolder);
            string path = WorldMaterialFolder + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Missing shader " + shaderName);
            if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
            else material.shader = shader;
            material.enableInstancing = true;
            return material;
        }

        private static Materials EnsureWorldMaterials()
        {
            Materials m;
            // dark, slightly warm rock against pale fog: walls must read at distance
            m.Hub = Terrain("Terrain_Hub", new Color(0.4f, 0.39f, 0.41f), new Color(0.2f, 0.2f, 0.23f), new Color(0.52f, 0.5f, 0.52f), new Color(0.92f, 0.95f, 1f), 0.6f, 0f, Color.black);
            m.Gorge = Terrain("Terrain_Gorge", new Color(0.33f, 0.34f, 0.38f), new Color(0.15f, 0.16f, 0.2f), new Color(0.46f, 0.52f, 0.6f), new Color(0.9f, 0.94f, 1f), 0.58f, 0f, new Color(0.1f, 0.2f, 0.28f));
            m.Canopy = Terrain("Terrain_Canopy", new Color(0.34f, 0.3f, 0.24f), new Color(0.15f, 0.14f, 0.11f), new Color(0.4f, 0.38f, 0.28f), new Color(0.27f, 0.5f, 0.19f), 0.5f, 1f, Color.black);
            m.Basin = Terrain("Terrain_Basin", new Color(0.48f, 0.32f, 0.2f), new Color(0.23f, 0.14f, 0.09f), new Color(0.68f, 0.47f, 0.28f), new Color(0.88f, 0.69f, 0.42f), 0.55f, 0f, new Color(0.22f, 0.1f, 0.04f));
            m.Prism = Terrain("Terrain_Prism", new Color(0.17f, 0.16f, 0.28f), new Color(0.07f, 0.06f, 0.15f), new Color(0.32f, 0.27f, 0.56f), new Color(0.13f, 0.17f, 0.34f), 0.72f, 0.2f, new Color(0.2f, 0.36f, 0.7f));
            m.Garden = Terrain("Terrain_Garden", new Color(0.52f, 0.45f, 0.52f), new Color(0.3f, 0.24f, 0.34f), new Color(0.72f, 0.62f, 0.72f), new Color(0.38f, 0.68f, 0.28f), 0.42f, 0f, new Color(0.62f, 0.4f, 0.55f));
            m.Garden.SetColor("_TopColor2", new Color(0.64f, 0.78f, 0.3f)); // sunlit golden-green drifts across a lush meadow
            // the Dark Pulse: black, faintly bruised rock, glistening; its painted veins glow pale and swell with each beat
            m.Heart = Terrain("Terrain_Heart", new Color(0.15f, 0.11f, 0.15f), new Color(0.05f, 0.035f, 0.06f), new Color(0.23f, 0.17f, 0.24f), new Color(0.2f, 0.12f, 0.17f), 0.66f, 0.65f, new Color(0.12f, 0.15f, 0.28f));
            m.Heart.SetColor("_VeinGlow", new Color(0.6f, 0.74f, 1.2f) * 1.7f); m.Heart.SetFloat("_VeinScale", 0.075f); m.Heart.SetFloat("_VeinWidth", 0.028f);
            // the Prism cave systems: their painted crystal veins glow, and so does the rim of every mouth
            m.PrismCave = Terrain("Terrain_PrismCave", new Color(0.17f, 0.16f, 0.28f), new Color(0.07f, 0.06f, 0.15f), new Color(0.32f, 0.27f, 0.56f), new Color(0.13f, 0.17f, 0.34f), 0.72f, 0.2f, new Color(0.2f, 0.36f, 0.7f));
            m.PrismCave.SetColor("_VeinGlow", new Color(0.45f, 0.72f, 1.3f) * 1.5f);
            m.PrismCave.SetFloat("_Cull", 0f); // tunnel and hall walls render from both sides: no paper walls when the camera slips behind one
            m.Plateau = Terrain("Terrain_Plateau", new Color(0.42f, 0.41f, 0.43f), new Color(0.24f, 0.24f, 0.27f), new Color(0.52f, 0.5f, 0.52f), new Color(0.9f, 0.93f, 0.98f), 0.45f, 0f, Color.black);
            m.Cave = Terrain("Terrain_Cave", new Color(0.3f, 0.31f, 0.33f), new Color(0.12f, 0.12f, 0.14f), new Color(0.4f, 0.42f, 0.44f), new Color(0.3f, 0.31f, 0.33f), 1f, 0.4f, Color.black);
            m.Prop = EnsureShaderMaterial("Prop_LowPoly", "Abyss/Prop");
            m.Prop.SetFloat("_WindStrength", 0.35f); m.Prop.SetColor("_EmissionColor", new Color(1.6f, 1.6f, 1.6f)); m.Prop.SetFloat("_WetResponse", 1f); m.Prop.SetFloat("_Cull", 2f);
            m.Foliage = EnsureShaderMaterial("Prop_Foliage", "Abyss/Prop");
            m.Foliage.SetFloat("_WindStrength", 0.45f); m.Foliage.SetColor("_EmissionColor", new Color(1.6f, 1.6f, 1.6f)); m.Foliage.SetFloat("_WetResponse", 1f); m.Foliage.SetFloat("_Cull", 0f);
            m.Foliage.SetFloat("_Translucency", 0.75f); // leaves, petals and grass glow when the sun is behind them
            m.HeartProp = EnsureShaderMaterial("Prop_Heart", "Abyss/Prop"); // glowing parts swell with the heartbeat
            m.HeartProp.SetFloat("_WindStrength", 0.12f); m.HeartProp.SetColor("_EmissionColor", new Color(2.2f, 2.35f, 2.8f)); m.HeartProp.SetFloat("_WetResponse", 1f); m.HeartProp.SetFloat("_Cull", 2f); m.HeartProp.SetFloat("_PulseResponse", 1f);
            m.HeartFoliage = EnsureShaderMaterial("Prop_HeartFoliage", "Abyss/Prop");
            m.HeartFoliage.SetFloat("_WindStrength", 0.2f); m.HeartFoliage.SetColor("_EmissionColor", new Color(2.2f, 2.35f, 2.8f)); m.HeartFoliage.SetFloat("_WetResponse", 1f); m.HeartFoliage.SetFloat("_Cull", 0f); m.HeartFoliage.SetFloat("_PulseResponse", 1f);
            m.Water = EnsureShaderMaterial("Water_Fall", "Abyss/Water");
            m.Water.SetColor("_DeepColor", new Color(0.2f, 0.42f, 0.45f, 0.72f)); m.Water.SetColor("_ShallowColor", new Color(0.55f, 0.8f, 0.82f, 0.62f)); m.Water.SetFloat("_FlowSpeed", 1.6f); m.Water.SetFloat("_FoamAmount", 0.42f); m.Water.SetFloat("_BandScale", 0.9f); m.Water.SetFloat("_FresnelPower", 5f);
            m.Pool = EnsureShaderMaterial("Water_Pool", "Abyss/Water"); // lakes and oases lie still: no falling streaks
            m.Pool.SetColor("_DeepColor", new Color(0.1f, 0.34f, 0.39f, 0.84f)); m.Pool.SetColor("_ShallowColor", new Color(0.3f, 0.68f, 0.7f, 0.72f)); m.Pool.SetFloat("_FlowSpeed", 0.1f); m.Pool.SetFloat("_FoamAmount", 0.02f); m.Pool.SetFloat("_BandScale", 0.2f); m.Pool.SetFloat("_FresnelPower", 4f);
            EditorUtility.SetDirty(m.Pool);
            m.SandFall = EnsureShaderMaterial("Sand_Fall", "Abyss/Water"); // dry cascades of sand down the basin's benches
            m.SandFall.SetColor("_DeepColor", new Color(0.55f, 0.35f, 0.17f, 0.96f)); m.SandFall.SetColor("_ShallowColor", new Color(0.76f, 0.54f, 0.3f, 0.94f)); m.SandFall.SetFloat("_FlowSpeed", 0.95f); m.SandFall.SetFloat("_FoamAmount", 0.05f); m.SandFall.SetFloat("_BandScale", 1.7f); m.SandFall.SetFloat("_FresnelPower", 2.5f);
            EditorUtility.SetDirty(m.SandFall);
            // frozen falls are faceted ice sheets, not water
            m.Ice = Terrain("Ice_Fall", new Color(0.62f, 0.8f, 0.92f), new Color(0.42f, 0.6f, 0.76f), new Color(0.9f, 0.96f, 1f), new Color(0.93f, 0.97f, 1f), 0.7f, 0f, new Color(0.25f, 0.4f, 0.5f));
            m.Ice.SetFloat("_StrataScale", 0.9f); m.Ice.SetFloat("_StrataStrength", 0.35f); m.Ice.SetFloat("_Smoothness", 0.45f);
            m.Building = null;
            foreach (Material terrain in new[] { m.Hub, m.Gorge, m.Canopy, m.Basin, m.Prism, m.PrismCave, m.Garden, m.Heart, m.Plateau, m.Cave }) terrain.SetFloat("_StrataStrength", 0.08f);
            foreach (Material snowy in new[] { m.Hub, m.Gorge, m.Plateau }) snowy.SetFloat("_Sparkle", 1.6f); // snow glitters in the sun
            m.Basin.SetFloat("_Sparkle", 0.45f);
            // grass, snow and sand roll softly over the ground (smooth normals on the cover); bare rock keeps its facets
            m.Hub.SetFloat("_SoftCover", 0.6f); m.Gorge.SetFloat("_SoftCover", 0.6f); m.Plateau.SetFloat("_SoftCover", 0.6f); m.Canopy.SetFloat("_SoftCover", 0.7f);
            m.Basin.SetFloat("_SoftCover", 0.75f); m.Garden.SetFloat("_SoftCover", 0.92f); m.Heart.SetFloat("_SoftCover", 0.3f);
            foreach (Material material in new[] { m.Hub, m.Gorge, m.Canopy, m.Basin, m.Prism, m.PrismCave, m.Garden, m.Heart, m.Plateau, m.Cave, m.Prop, m.Foliage, m.HeartProp, m.HeartFoliage, m.Water, m.Ice }) EditorUtility.SetDirty(material);
            return m;
        }

        private static Material Terrain(string name, Color rock, Color dark, Color strata, Color top, float threshold, float wet, Color fresnel)
        {
            Material material = EnsureShaderMaterial(name, "Abyss/Terrain");
            material.SetColor("_RockColor", rock); material.SetColor("_RockDark", dark); material.SetColor("_StrataColor", strata);
            material.SetColor("_TopColor", top); material.SetColor("_TopColor2", CoverVariation(top)); material.SetFloat("_TopThreshold", threshold); material.SetFloat("_WetResponse", wet);
            material.SetColor("_FresnelColor", fresnel);
            return material;
        }

        private static Material BandMaterial(Materials m, int band) => band == 0 ? m.Hub : band <= 2 ? m.Gorge : band <= 6 ? m.Canopy : band <= 11 ? m.Basin : band <= 17 ? m.Prism : band <= HeartFirstBand - 1 ? m.Garden : m.Heart;
        /// <summary>First streamed band of the Dark Pulse (layer 6).</summary>
        private const int HeartFirstBand = 24;

        // ------------------------------------------------------------------------------------------- old greybox
        private static void RemoveShaftGreybox(GameObject generated)
        {
            foreach (Transform t in generated.GetComponentsInChildren<Transform>(true))
                if (t != null && (t.name == "HubRim" || t.name.StartsWith("ShaftSegment_", StringComparison.Ordinal))) Object.DestroyImmediate(t.gameObject);
            BiomeAtmosphere legacy = generated.GetComponent<BiomeAtmosphere>();
            if (legacy != null) Object.DestroyImmediate(legacy);
            Transform weatherRig = generated.GetComponentInChildren<ThirdPersonClimbController>(true).transform.Find("WeatherRig");
            if (weatherRig != null) Object.DestroyImmediate(weatherRig.gameObject);
        }

        /// <summary>Pioneer rest ledges every 25 m down the north cliff (the direct, climbing-only route).</summary>
        private static List<WorldSite> CollectSites()
        {
            return new List<WorldSite>(); // v4: no pioneer cliff, the old shaft column is open air above the bowl
        }

        private struct GameplayPad { public string Root; public int Terrace; public float ThetaDeg, Fraction, Radius; }
        private static float AfterExit(int passage, float degrees) => AbyssCrater.Passages[passage].ExitDeg + degrees;
        private static readonly GameplayPad[] Pads =
        {
            new GameplayPad { Root = "WildlifeEncounter_1", Terrace = 1, ThetaDeg = 82f, Fraction = 0.5f, Radius = 12f },
            new GameplayPad { Root = "WildlifeEncounter_2", Terrace = 9, ThetaDeg = AfterExit(0, 75f), Fraction = 0.5f, Radius = 12f },
            new GameplayPad { Root = "WildlifeEncounter_3", Terrace = 14, ThetaDeg = AfterExit(1, 70f), Fraction = 0.5f, Radius = 12f },
            new GameplayPad { Root = "WildlifeEncounter_4", Terrace = 19, ThetaDeg = AfterExit(2, 70f), Fraction = 0.5f, Radius = 12f },
            new GameplayPad { Root = "WildlifeEncounter_5", Terrace = 23, ThetaDeg = AfterExit(3, 80f), Fraction = 0.5f, Radius = 14f },
            new GameplayPad { Root = "TitanEncounter_1", Terrace = 3, ThetaDeg = 150f, Fraction = 0.5f, Radius = 19f },
            new GameplayPad { Root = "TitanEncounter_2", Terrace = 10, ThetaDeg = AfterExit(0, -110f), Fraction = 0.5f, Radius = 19f },
            new GameplayPad { Root = "TitanEncounter_3", Terrace = 14, ThetaDeg = AfterExit(1, 150f), Fraction = 0.5f, Radius = 19f },
            new GameplayPad { Root = "TitanEncounter_4", Terrace = 21, ThetaDeg = AfterExit(2, -120f), Fraction = 0.5f, Radius = 19f },
            new GameplayPad { Root = "TitanEncounter_5", Terrace = 23, ThetaDeg = AfterExit(3, -130f), Fraction = 0.5f, Radius = 19f },
            new GameplayPad { Root = "BlindEncounter", Terrace = 27, ThetaDeg = AfterExit(4, 95f), Fraction = 0.5f, Radius = 14f },
        };
        // each camp is the first rest past the cave that leads into its layer
        private static readonly (int camp, int terrace, float thetaDeg, float fraction)[] CampPads =
            { (1, 1, 40f, 0.55f), (2, 7, AfterExit(0, 16f), 0.55f), (3, 14, AfterExit(1, 7f), 0.86f), (4, 15, AfterExit(2, 16f), 0.55f), (5, 23, AfterExit(3, 5f), -1f), (6, 24, AfterExit(4, 16f), 0.55f) }; // tutorial camp at the foot of the first gorge ramp, a short walk below the village; on the plains: by the pass, and beside the flower bed; layer 6 beside the fungus bed

        private static Vector3 CampTarget(int terrace, float thetaDeg, float fraction)
        {
            float theta = AbyssCrater.WidePadTheta(terrace, thetaDeg, 24f, 34f);
            int bowl = AbyssCrater.BowlOfTerrace(terrace);
            if (!AbyssCrater.IsPlain(bowl)) return AbyssCrater.TerracePoint(terrace, theta, 0.5f);
            float along = fraction >= 0f ? fraction : AbyssCrater.FloorFractionAt(bowl, theta, AbyssCrater.RadiusIn(bowl, AbyssCrater.DropLanding));
            return AbyssCrater.TerracePoint(terrace, theta, along);
        }

        private static Bounds HubBounds => new Bounds(new Vector3(0f, 8f, 60f), new Vector3(220f, 44f, 220f));

        private static bool SubtreeInHub(Transform t)
        {
            foreach (Transform c in t.GetComponentsInChildren<Transform>(true))
                if (!(c is RectTransform) && !HubBounds.Contains(c.position)) return false;
            return true;
        }

        private static void ShiftSubtree(Transform t, Vector3 delta, List<Transform> moved)
        {
            if (t.GetComponent<RectTransform>() != null && t.GetComponentInParent<Canvas>() != null && t.GetComponentInParent<Canvas>().renderMode != RenderMode.WorldSpace) return; // screen-space UI
            if (HubBounds.Contains(t.position) && SubtreeInHub(t)) { t.position += delta; moved.Add(t); return; }
            for (int i = 0; i < t.childCount; i++) ShiftSubtree(t.GetChild(i), delta, moved);
        }

        /// <summary>Moves every hub object (plaza, NPCs, shops, camp 0, explorer, training props) north by
        /// <see cref="AbyssCrater.HubOffsetZ"/> so the plaza edge sits on the bowl rim, and rewrites serialized world
        /// positions that pointed into the old hub (fixed ropes, ending spawn, cameras...).</summary>
        private static void ShiftHub(GameObject generated)
        {
            Vector3 delta = Vector3.forward * AbyssCrater.HubOffsetZ;
            List<Transform> moved = new List<Transform>();
            for (int i = 0; i < generated.transform.childCount; i++) ShiftSubtree(generated.transform.GetChild(i), delta, moved);
            foreach (MonoBehaviour behaviour in generated.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null) continue;
                SerializedObject so = new SerializedObject(behaviour);
                SerializedProperty it = so.GetIterator();
                bool changed = false;
                while (it.NextVisible(true))
                {
                    if (it.propertyType != SerializedPropertyType.Vector3) continue;
                    Vector3 v = it.vector3Value;
                    if (v.z > 8f && v.magnitude > 8f && HubBounds.Contains(v)) { it.vector3Value = v + delta; changed = true; } // hub world positions only (offsets and directions stay)
                }
                if (changed) so.ApplyModifiedPropertiesWithoutUndo();
            }
            Debug.Log("Abyss: moved " + moved.Count + " hub objects to the rim.");
        }

        /// <summary>Survival nodes and stations that sat on the old shaft's rest ledges now float above the bowl: move each
        /// onto a terrace at the same depth, spread around the descent.</summary>
        private static void RelocateShaftColumn(GameObject generated)
        {
            int n = 0;
            foreach (Transform t in generated.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t.position.y > -5f || t.position.y < AbyssCrater.BottomY + 1f || AbyssCrater.RadiusOf(t.position) > 30f) continue;
                if (t.parent != null && t.parent.position.y < -5f && AbyssCrater.RadiusOf(t.parent.position) <= 30f) continue; // its parent moves it
                int k = 0;
                for (int i = 1; i < AbyssCrater.TerraceY.Length; i++) if (Mathf.Abs(AbyssCrater.TerraceY[i] - t.position.y) < Mathf.Abs(AbyssCrater.TerraceY[k] - t.position.y)) k = i;
                float lift = t.position.y - Mathf.Round(t.position.y / 25f) * 25f; // keep the original height above its ledge
                float theta = AbyssCrater.WidePadTheta(k, 30f + n * 23f, 10f);
                t.position = AbyssWorldGenerator.TerraceVertex(k, theta, 0.85f) + Vector3.up * Mathf.Max(0.05f, lift);
                n++;
            }
        }

        /// <summary>Registers every flattened pad of the world (camps, encounters, pyramids, ruins). Depends on no scene, so any
        /// tool that samples the terrain grid gets exactly the built world.</summary>
        public static void RegisterWorldFlats()
        {
            AbyssCrater.Flats.Clear();
            foreach (var pad in CampPads)
                AbyssCrater.Flats.Add(new FlatZone { Centre = CampTarget(pad.terrace, pad.thetaDeg, pad.fraction), Radius = 9f, Name = "camp_" + pad.camp });
            foreach (GameplayPad pad in Pads)
                AbyssCrater.Flats.Add(new FlatZone { Centre = AbyssCrater.TerracePoint(pad.Terrace, AbyssCrater.WidePadTheta(pad.Terrace, pad.ThetaDeg, pad.Radius * 2f + 8f, pad.Radius + 30f), 0.5f), Radius = pad.Radius, Name = pad.Root });
            AbyssCrater.Flats.Add(new FlatZone { Centre = AltarCentre, Radius = ArenaFlatRadius, Name = "guardian_arena" });
            PlanBiomeSites();
        }

        /// <summary>Moves the layer 1-2 camps (new Batch 7 camp assets), wildlife encounters and colossi from the old shaft
        /// onto flattened pads on the terraces, keeping their AI arena centres consistent; returns the camp list.</summary>
        private static CampDefinitionSO[] RelocateGameplay(GameObject generated)
        {
            CampDefinitionSO[] original = SOGenerators.LoadCamps();
            CampDefinitionSO[] camps = (CampDefinitionSO[])original.Clone();
            string folder = Constants.ProjectRoot + "/ScriptableObjects/Camps/Batch7/";
            Directory.CreateDirectory(folder);
            {
                CampDefinitionSO hub = SOGenerators.EnsureAsset<CampDefinitionSO>(folder + "camp_0.asset");
                EditorUtility.CopySerialized(original[0], hub);
                SerializedObject so = new SerializedObject(hub);
                so.FindProperty("position").vector3Value = original[0].Position + Vector3.forward * AbyssCrater.HubOffsetZ;
                so.FindProperty("spawnPosition").vector3Value = original[0].SpawnPosition + Vector3.forward * AbyssCrater.HubOffsetZ;
                so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(hub);
                camps[0] = hub;
            }
            foreach (var pad in CampPads)
            {
                Vector3 target = CampTarget(pad.terrace, pad.thetaDeg, pad.fraction);
                CampDefinitionSO copy = SOGenerators.EnsureAsset<CampDefinitionSO>(folder + "camp_" + pad.camp + ".asset");
                EditorUtility.CopySerialized(original[pad.camp], copy);
                SerializedObject so = new SerializedObject(copy);
                Vector3 offset = original[pad.camp].SpawnPosition - original[pad.camp].Position;
                so.FindProperty("position").vector3Value = target; so.FindProperty("spawnPosition").vector3Value = target + offset;
                Vector3 ropeFoot = target + Vector3.right * 2f + Vector3.up * 0.1f; // the camp's rope stays with the camp
                so.FindProperty("ropeBottom").vector3Value = ropeFoot; so.FindProperty("ropeTop").vector3Value = ropeFoot + Vector3.up * 4f;
                so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(copy);
                camps[pad.camp] = copy;
                Vector3 delta = target - original[pad.camp].Position;
                foreach (Transform t in generated.GetComponentsInChildren<Transform>(true))
                    if (t.parent != null && t.parent.name == "PersistentDepthResources" && Mathf.Abs(t.position.y - original[pad.camp].Position.y) < 3f) t.position += delta;
            }
            ExpeditionController expedition = generated.GetComponentInChildren<ExpeditionController>(true);
            SerializedObject session = new SerializedObject(expedition);
            SerializedProperty definitions = session.FindProperty("definitions");
            for (int i = 0; i < definitions.arraySize && i < camps.Length; i++) definitions.GetArrayElementAtIndex(i).objectReferenceValue = camps[i];
            session.ApplyModifiedPropertiesWithoutUndo();
            foreach (GameplayPad pad in Pads)
            {
                Transform root = null;
                foreach (Transform t in generated.GetComponentsInChildren<Transform>(true)) if (t.name == pad.Root) root = t;
                if (root == null) continue;
                Vector3 target = AbyssCrater.TerracePoint(pad.Terrace, AbyssCrater.WidePadTheta(pad.Terrace, pad.ThetaDeg, pad.Radius * 2f + 8f, pad.Radius + 30f), 0.5f);
                Vector3 delta = target - root.position;
                root.position = target;
                foreach (MonoBehaviour brain in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (!(brain is WildlifeFSM) && !(brain is TitanAI) && !(brain is BlindVibrationAI)) continue;
                    SerializedObject so = new SerializedObject(brain);
                    SerializedProperty centre = so.FindProperty("arenaCenter");
                    centre.vector3Value += delta; so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            return camps;
        }

        private static void HideSitePlaceholders(GameObject generated)
        {
            foreach (Transform t in generated.GetComponentsInChildren<Transform>(true))
                if (t.name == "EncounterGround" || t.name == "TitanArenaGround" || t.name == "BlindEncounterGround")
                {
                    if (t.position.y < AbyssCrater.BottomY) continue;
                    Renderer r = t.GetComponent<Renderer>(); if (r != null) r.enabled = false; // the generated shelf is the visual; the collider stays as a safety floor
                }
        }

        // ------------------------------------------------------------------------------------------- crater bands
        private static float PathMask(Vector3 p)
        {
            float best = 99f;
            Vector2 q = new Vector2(p.x, p.z - AbyssCrater.HubOffsetZ); // village coordinates are authored around the old hub
            foreach (Vector2[] path in VillagePaths)
                for (int i = 0; i < path.Length - 1; i++)
                {
                    Vector2 a = path[i], b = path[i + 1], ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
                    best = Mathf.Min(best, (a + ab * t - q).magnitude);
                }
            float plaza = (q - new Vector2(0f, 20f)).magnitude - 11f;
            best = Mathf.Min(best, plaza);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.2f, 1.2f, best));
        }

        private static readonly List<Vector4> landmarkFootprints = new List<Vector4>(); // xyz centre, w radius

        private static bool ScatterBlocked(Vector3 p, List<WorldSite> sites)
        {
            if (MawPassage.NearMouth(p, 18f) || CaveNetwork.NearMouth(p, 9f) || OnTrail(p, 0f)) return true; // keep the cave doorways and the walking route clear
            foreach (FlatZone f in AbyssCrater.Flats)
                if (Mathf.Abs(p.y - f.Centre.y) < 10f && (new Vector2(p.x - f.Centre.x, p.z - f.Centre.z)).magnitude < f.Radius + 3f) return true;
            foreach (Vector4 l in landmarkFootprints)
                if (Mathf.Abs(p.y - l.y) < 14f && (new Vector2(p.x - l.x, p.z - l.z)).magnitude < l.w) return true;
            foreach (Lake lake in AbyssCrater.Lakes)
            {
                Vector3 c = AbyssCrater.LakeCentre(lake);
                if (Mathf.Abs(p.y - c.y) < 6f && (new Vector2(p.x - c.x, p.z - c.z)).magnitude < lake.Radius * 0.95f) return true;
            }
            foreach (WorldSite s in sites)
            {
                Vector3 d = p - s.Top;
                if (Mathf.Abs(d.y) < 12f && Mathf.Abs(d.x) < s.Size.x * 0.5f + 2.5f && Mathf.Abs(d.z) < s.Size.y * 0.5f + 2.5f) return true;
            }
            if (p.y > -3f)
            {
                if (PathMask(p) > 0.05f) return true;
                foreach (BuildingPlacement b in VillageLayout) if ((new Vector2(p.x, p.z - AbyssCrater.HubOffsetZ) - new Vector2(b.Position.x, b.Position.z)).magnitude < b.Radius + 2.5f) return true;
                if (Mathf.Abs(p.x) < 40f && p.z - AbyssCrater.HubOffsetZ < 40f && p.z > AbyssCrater.HubOffsetZ - 20f) return true; // plaza, NPCs, shrine, lift
            }
            return false;
        }

        /// <summary>Whether a point lies on the walking route (the centre of each guaranteed ramp and its landings).</summary>
        private static bool OnTrail(Vector3 p, float margin)
        {
            int bowl = AbyssCrater.BowlAt(p);
            float r = AbyssCrater.RadiusIn(bowl, p), theta = AbyssCrater.ThetaIn(bowl, p);
            for (int k = AbyssCrater.Bowls[bowl].First; k <= AbyssCrater.Bowls[bowl].Floor; k++)
            {
                if (AbyssCrater.IsFirstUnderRoof(k) || p.y > AbyssCrater.CliffTop(k) + 18f || p.y < AbyssCrater.CliffBottom(k) - 18f) continue;
                if (k == 0 && r > AbyssCrater.RimRadius(theta) + 4f) continue; // the village keeps its own layout
                if (Mathf.Abs(AbyssCrater.Wrap(theta - AbyssCrater.SpiralRampDeg(k) * Mathf.Deg2Rad)) * r < 9f + margin) return true;
            }
            return false;
        }

        /// <summary>A pioneers' cairn at the top and the foot of every ramp, so the way down reads through the fog.</summary>
        private static void AddTrailMarkers(List<ScatterInstance> extra)
        {
            for (int k = 0; k < AbyssCrater.TerraceY.Length; k++)
            {
                if (AbyssCrater.IsFirstUnderRoof(k)) continue;
                float theta = AbyssCrater.SpiralRampDeg(k) * Mathf.Deg2Rad;
                int col = AbyssWorldGenerator.ColumnOf(theta);
                int[] ends = { AbyssWorldGenerator.SegmentStart(AbyssCrater.CliffSegment(k)) + 1, AbyssWorldGenerator.SegmentStart(AbyssCrater.TerraceSegment(k)) + 1 };
                for (int e = 0; e < ends.Length; e++)
                {
                    Vector3 at = AbyssWorldGenerator.Grid(ends[e], col);
                    int side = Mathf.Max(1, Mathf.RoundToInt(7f / Mathf.Max(1f, AbyssCrater.RadiusIn(AbyssCrater.BowlOfTerrace(k), at) * Mathf.PI * 2f / AbyssCrater.Columns)));
                    Vector3 p = AbyssWorldGenerator.Grid(ends[e], col + (e == 0 ? side : -side));
                    extra.Add(new ScatterInstance { Proto = "trail_marker", Position = p + Vector3.down * 0.06f, Rotation = Quaternion.Euler(0f, k * 67f + e * 40f, 0f), Scale = 1.15f, Class = 1 });
                }
            }
        }

        private static AbyssSegmentReference[] BuildCraterSegments(List<WorldSite> sites, CampDefinitionSO[] camps, Materials materials, GameBalanceSO balance, UIThemeSO theme, out List<ScatterInstance> scatter)
        {
            Directory.CreateDirectory(WorldSegmentsV2Path); AssetDatabase.Refresh();
            Transform holding = new GameObject("__CraterBuild").transform;
            Transform[] roots = new Transform[AbyssWorldGenerator.BandCount];
            Material[] bandMaterials = new Material[AbyssWorldGenerator.BandCount];
            for (int band = 0; band < roots.Length; band++)
            {
                roots[band] = new GameObject("CraterBand_" + band).transform; roots[band].SetParent(holding, false);
                bandMaterials[band] = BandMaterial(materials, band);
            }
            AbyssWorldGenerator.BuildTerrain(roots, bandMaterials);
            List<ScatterInstance> extra = new List<ScatterInstance>();
            MawPassage.BuildAll(roots, materials.Cave, materials.Prop, extra); // the defined ways from each layer into the next
            CaveNetwork.BuildAll(roots, materials.PrismCave, extra); // the cave systems of the Prism Caverns (their veins glow)
            Transform plateau = new GameObject("Plateau").transform; plateau.SetParent(roots[0], false);
            AbyssWorldGenerator.BuildPlateau(plateau, materials.Plateau, PathMask);
            int seed = 1;
            foreach (WorldSite site in sites)
            {
                int band = AbyssWorldGenerator.BandOf(site.Top.y - 0.5f);
                AbyssWorldGenerator.BuildOutcrop(site, roots[band], bandMaterials[band], seed++);
            }
            AddTrailMarkers(extra);
            BuildLandmarks(roots, materials, extra);
            BuildBiomes(roots, materials, extra, theme);
            scatter = AbyssWorldGenerator.Scatter(p => ScatterBlocked(p, sites));
            scatter.AddRange(extra);
            scatter.RemoveAll(i => (i.Proto == "skull_bones" || i.Proto == "rib_bones" || i.Proto == "maw_flower") && (new Vector2(i.Position.x - AbyssCrater.DropLanding.x, i.Position.z - AbyssCrater.DropLanding.z).magnitude < 110f) && i.Position.y > AbyssCrater.HeartRoofY && i.Position.y < AbyssCrater.HeartRoofY + 560f); // the Garden welcomes you: nothing grim where you land
            BuildLightShafts(holding, theme);
            BuildWater(holding, materials, theme);
            BuildVillage(roots[0], materials);

            List<AbyssSegmentReference> refs = new List<AbyssSegmentReference>();
            for (int band = 0; band < AbyssWorldGenerator.BandCount; band++)
            {
                float top = -band * AbyssWorldGenerator.BandHeight, bottom = top - AbyssWorldGenerator.BandHeight;
                string path = WorldSegmentsV2Path + "crater_band_" + band + ".unity";
                Scene chunk = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(chunk);
                Transform root = roots[band];
                root.SetParent(null, true);
                SceneManager.MoveGameObjectToScene(root.gameObject, chunk);
                Transform cells = new GameObject("Cells").transform; cells.SetParent(root, false);
                AbyssWorldGenerator.BuildCells(band, scatter, cells, band >= HeartFirstBand ? materials.HeartProp : materials.Prop, band >= HeartFirstBand ? materials.HeartFoliage : materials.Foliage);
                for (int c = 1; c < camps.Length; c++)
                    if (camps[c].Position.y <= top && camps[c].Position.y > bottom) BuildCampSite(root, camps[c], theme);
                EditorSceneManager.SaveScene(chunk, path); EditorSceneManager.CloseScene(chunk, true);
                refs.Add(new AbyssSegmentReference(path, band == 0 ? 0f : top, Mathf.Max(bottom, AbyssCrater.BottomY)));
            }
            Object.DestroyImmediate(holding.gameObject);
            return refs.ToArray();
        }

        /// <summary>Pillars (snowy in the gorge, mossy with trees in the canopy), rain goblets and colossal trees.</summary>
        private static void BuildLandmarks(Transform[] roots, Materials materials, List<ScatterInstance> extra)
        {
            landmarkFootprints.Clear();
            System.Random random = new System.Random(2024);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            float Theta() => Mathf.Deg2Rad * R(-180f, 180f);
            bool Clear(Vector3 p, float radius)
            {
                if (MawPassage.NearMouth(p, radius + 14f) || CaveNetwork.NearMouth(p, radius + 10f) || OnTrail(p, radius)) return false;
                foreach (FlatZone f in AbyssCrater.Flats) if (Mathf.Abs(p.y - f.Centre.y) < 12f && (new Vector2(p.x - f.Centre.x, p.z - f.Centre.z)).magnitude < f.Radius + radius + 6f) return false;
                foreach (Vector4 l in landmarkFootprints) if (Mathf.Abs(p.y - l.y) < 15f && (new Vector2(p.x - l.x, p.z - l.z)).magnitude < l.w + radius + 4f) return false;
                foreach (Lake lake in AbyssCrater.Lakes) { Vector3 c = AbyssCrater.LakeCentre(lake); if (Mathf.Abs(p.y - c.y) < 8f && (new Vector2(p.x - c.x, p.z - c.z)).magnitude < lake.Radius + radius + 3f) return false; }
                return true;
            }
            int id = 0;
            // pillars and mesas, in the rock of each layer
            int[] quota = { 9, 13, 8, 13, 5 }; // the basin and the garden stay open
            for (int bowlIndex = 0; bowlIndex < quota.Length; bowlIndex++)
            {
                BowlSpec bowl = AbyssCrater.Bowls[bowlIndex];
                int placed = 0;
                for (int attempt = 0; attempt < 120 && placed < quota[bowlIndex]; attempt++)
                {
                    int k = bowl.First + (bowlIndex == 0 ? 1 : 0) + random.Next(bowl.Floor - bowl.First - (bowlIndex == 0 ? 0 : -1));
                    float theta = Theta();
                    Vector3 foot = AbyssWorldGenerator.TerraceVertex(k, theta, R(0.35f, 0.65f));
                    int layer = AbyssCrater.LayerAt(foot.y);
                    bool deep = layer >= 2;
                    float radius = deep ? R(8f, 15f) : R(6f, 12f), height = deep ? R(30f, 85f) : R(22f, 55f);
                    if (bowlIndex > 0) { height = Mathf.Min(height, bowl.CeilingY - 28f - foot.y); if (height < 18f) continue; } // what stands on top stays under the roof
                    if (!Clear(foot, radius)) continue;
                    int band = AbyssWorldGenerator.BandOf(foot.y);
                    Material rock = layer == 5 ? materials.Garden : layer == 4 ? materials.Prism : layer == 3 ? materials.Basin : layer == 2 ? materials.Canopy : materials.Gorge;
                    Vector3 top = LandmarkMeshes.Pillar("p" + id, foot, height, radius, roots[band], rock, 300 + id, out _);
                    landmarkFootprints.Add(new Vector4(foot.x, foot.y, foot.z, radius + 2f));
                    string[] crown = layer == 5 ? new[] { "blossom_tree", "blossom_tree_b" } : layer == 4 ? new[] { "crystal_large", "crystal_magenta" } : layer == 3 ? new[] { "ash_cactus", "hoodoo" } : layer == 2 ? new[] { "jungle_tree", "jungle_tree_b" } : new[] { "pine_frost", "pine_frost" };
                    string small = layer == 5 ? "flower_patch_a" : layer == 4 ? "crystal_small" : layer == 3 ? "dry_shrub" : layer == 2 ? "fern" : "shrub_snow";
                    int trees = deep ? 2 + random.Next(3) : 1 + random.Next(3);
                    for (int t = 0; t < trees; t++)
                    {
                        Vector3 at = top + new Vector3(R(-0.5f, 0.5f) * radius, -0.1f, R(-0.5f, 0.5f) * radius);
                        extra.Add(new ScatterInstance { Proto = crown[t % 2], Position = at, Rotation = Quaternion.Euler(0f, R(0f, 360f), 0f), Scale = R(0.7f, 1.2f), Class = 0 });
                        extra.Add(new ScatterInstance { Proto = small, Position = at + new Vector3(2f, 0f, 1f), Rotation = Quaternion.Euler(0f, R(0f, 360f), 0f), Scale = R(0.8f, 1.3f), Class = 1 });
                    }
                    id++; placed++;
                }
            }
            // rain goblets: clusters of stepping platforms between canopy terraces
            int goblets = 0;
            for (int attempt = 0; attempt < 120 && goblets < 26; attempt++)
            {
                int k = 7 + random.Next(5);
                float theta = Theta();
                for (int c = 0; c < 4 && goblets < 26; c++)
                {
                    Vector3 foot = AbyssWorldGenerator.TerraceVertex(k, theta + R(-0.05f, 0.05f), R(0.15f, 0.7f));
                    float disc = R(8f, 18f);
                    if (!Clear(foot, disc * 0.5f)) continue;
                    int band = AbyssWorldGenerator.BandOf(foot.y);
                    float cup = Mathf.Min(R(8f, 42f), AbyssCrater.Bowls[1].CeilingY - 14f - foot.y);
                    if (cup < 6f) continue;
                    LandmarkMeshes.Goblet("g" + goblets, foot, cup, disc, roots[band], materials.Canopy, materials.Water, 700 + goblets, out _);
                    landmarkFootprints.Add(new Vector4(foot.x, foot.y, foot.z, disc * 0.45f));
                    goblets++;
                }
            }
            // colossal trees near the back of canopy terraces: limbs reach over the terrace above
            int giants = 0;
            for (int attempt = 0; attempt < 60 && giants < 6; attempt++)
            {
                int k = 8 + random.Next(4);
                float theta = Theta();
                Vector3 foot = AbyssWorldGenerator.TerraceVertex(k, theta, 0.78f);
                if (!Clear(foot, 18f)) continue;
                int band = AbyssWorldGenerator.BandOf(foot.y);
                float tall = Mathf.Min(R(90f, 130f), AbyssCrater.Bowls[1].CeilingY - 30f - foot.y);
                if (tall < 55f) continue;
                LandmarkMeshes.GiantTree("t" + giants, foot, tall, roots[band], materials.Prop, materials.Foliage, 900 + giants, out _);
                landmarkFootprints.Add(new Vector4(foot.x, foot.y, foot.z, 16f));
                giants++;
            }
        }

        /// <summary>Boulders and snow-capped rocks along the back and sides of every big shelf (the front stays clear).</summary>
        private static void AddShelfRocks(List<WorldSite> sites, List<ScatterInstance> scatter)
        {
            int n = 0;
            foreach (WorldSite site in sites)
            {
                if (site.Size.x < 10f) continue;
                float hx = site.Size.x * 0.5f, back = site.Top.z + site.Size.y * 0.5f;
                for (int i = 0; i < 9; i++, n++)
                {
                    float u = AbyssNoise.Hash(n, 11), v = AbyssNoise.Hash(n, 12);
                    Vector3 p = i < 5
                        ? new Vector3(site.Top.x + Mathf.Lerp(-hx + 1.5f, hx - 1.5f, i / 4f) + (u - 0.5f) * 2f, site.Top.y - 0.15f, back - 2.8f - v * 1.5f)
                        : new Vector3(site.Top.x + (i % 2 == 0 ? -1f : 1f) * (hx - 1.2f - u), site.Top.y - 0.15f, back - 4f - v * site.Size.y * 0.35f);
                    scatter.Add(new ScatterInstance { Proto = i % 3 == 0 ? "boulder_b" : "boulder_a", Position = p, Rotation = Quaternion.Euler(0f, u * 360f, 0f), Scale = Mathf.Lerp(0.6f, 1.5f, v), Class = 0 });
                }
            }
        }

        /// <summary>God rays falling into the crater along the sun (gorge) and through the canopy overhang.</summary>
        private static void BuildLightShafts(Transform holding, UIThemeSO theme)
        {
            Material warm = EnsureShaftMaterial("LightShaft_Sky", new Color(1f, 0.96f, 0.88f, 0.09f));
            Material green = EnsureShaftMaterial("LightShaft_Canopy", new Color(0.75f, 1f, 0.7f, 0.07f));
            Material dust = EnsureShaftMaterial("LightShaft_Basin", new Color(1f, 0.72f, 0.42f, 0.08f));
            Material prism = EnsureShaftMaterial("LightShaft_Prism", new Color(0.5f, 0.8f, 1f, 0.08f));
            Vector3 sun = (Quaternion.Euler(34f, 18f, 0f) * Vector3.forward).normalized;
            System.Random random = new System.Random(91);
            Material petal = EnsureShaftMaterial("LightShaft_Garden", new Color(1f, 0.84f, 0.92f, 0.1f));
            int[] counts = { 8, 5, 9, 6, 26 }; // the garden is threaded with light
            int index = 0;
            for (int b = 0; b < counts.Length; b++)
            {
                BowlSpec bowl = AbyssCrater.Bowls[b];
                Material material = b == 0 ? warm : b == 1 ? green : b == 2 ? dust : b == 3 ? prism : petal;
                for (int i = 0; i < counts[b]; i++, index++)
                {
                    float spread = b == 0 ? 380f : bowl.TopRadius * 0.48f;
                    Vector3 start = bowl.Center + new Vector3(((float)random.NextDouble() - 0.5f) * 2f * spread, 0f, ((float)random.NextDouble() - 0.5f) * 2f * spread) - sun * 30f;
                    start.y = b == 0 ? 30f : bowl.CeilingY - 4f; // cavern shafts leak from cracks in the roof
                    float length = b == 0 ? 200f : b == 2 ? 260f : 140f;
                    Vector3 mid = start + sun * length * 0.5f;
                    Transform band = holding.Find("CraterBand_" + AbyssWorldGenerator.BandOf(Mathf.Min(mid.y, -1f)));
                    AbyssWorldGenerator.BuildLightShaft("shaft_" + index, start, sun, length, Mathf.Lerp(8f, 18f, (float)random.NextDouble()), band, material);
                }
            }
        }

        private static Material EnsureShaftMaterial(string name, Color color)
        {
            Material material = EnsureShaderMaterial(name, "Universal Render Pipeline/Particles/Unlit");
            material.SetFloat("_Surface", 1f); material.SetFloat("_Blend", 2f); material.SetFloat("_ZWrite", 0f); material.SetFloat("_Cull", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = (int)RenderQueue.Transparent;
            material.SetTexture("_BaseMap", ShaftTexture()); material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D ShaftTexture()
        {
            string path = Constants.ProjectRoot + "/Textures/FX/light_shaft.png";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                const int w = 64, h = 256;
                Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float across = Mathf.Sin(x / (w - 1f) * Mathf.PI); across *= across;
                        float along = y / (h - 1f); // 1 at the top of the shaft, 0 at the bottom
                        float a = across * Mathf.SmoothStep(0f, 1f, along) * Mathf.SmoothStep(1f, 0.85f, along) * (0.85f + 0.15f * Mathf.PerlinNoise(x * 0.15f, y * 0.04f));
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                t.Apply(); File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path);
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.alphaIsTransparency = true; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = true; importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------------------------------- falls
        private static readonly List<Vector3> poolCentres = new List<Vector3>();

        /// <summary>Terrace lakes (frozen in the gorge) and the falls that pour from their lips onto the terrace below.</summary>
        private static void BuildWater(Transform holding, Materials materials, UIThemeSO theme)
        {
            poolCentres.Clear();
            AudioClip roar = AmbienceClip("waterfall_loop", 2);
            int i = 0;
            foreach (Lake lake in AbyssCrater.Lakes)
            {
                Vector3 centre = AbyssCrater.LakeCentre(lake);
                bool frozen = AbyssCrater.LayerAt(centre.y) < 2;
                Transform root = holding.Find("CraterBand_" + AbyssWorldGenerator.BandOf(centre.y));
                Vector3 surface = centre + Vector3.down * 0.35f; // the basin is levelled to the lake centre height
                AbyssWorldGenerator.BuildPool("lake_" + i, surface, lake.Radius * 0.95f, root, frozen ? materials.Ice : materials.Pool);
                if (AbyssCrater.LayerAt(centre.y) == 3 || AbyssCrater.LayerAt(centre.y) == 5) // a spring on the shore, on an exact terrain vertex
                {
                    int oasisBowl = AbyssCrater.BowlOfTerrace(lake.Terrace);
                    float shoreRadius = Mathf.Max(1f, AbyssCrater.RadiusIn(oasisBowl, centre)), shore = lake.Radius * 1.2f;
                    Vector3 spring = lake.Fraction <= 0f
                        ? AbyssWorldGenerator.TerraceVertex(lake.Terrace, 1.1f, shore / AbyssCrater.Bowls[oasisBowl].FloorRadius)
                        : AbyssWorldGenerator.TerraceVertex(lake.Terrace, lake.Theta + shore / shoreRadius, lake.Fraction);
                    poolCentres.Add(spring + Vector3.up * 0.12f);
                }
                if (AbyssCrater.LayerAt(centre.y) <= 2 && !AbyssCrater.IsFloor(lake.Terrace)) // only the gorge and the jungle spill over their cliffs
                {
                    string id = (frozen ? "icefall_" : "waterfall_") + i;
                    Vector3 lip = AbyssWorldGenerator.TerraceVertex(lake.Terrace, lake.Theta, 0f);
                    Transform fallRoot = holding.Find("CraterBand_" + AbyssWorldGenerator.BandOf(lip.y - 5f));
                    Vector3 foot = AbyssWorldGenerator.BuildFall(id, lake.Terrace, lake.Theta, Mathf.Min(10f, lake.Radius * 0.6f), fallRoot, frozen ? materials.Ice : materials.Water);
                    if (!frozen)
                    {
                        Transform landing = holding.Find("CraterBand_" + AbyssWorldGenerator.BandOf(foot.y));
                        Vector3 poolCentre = foot + Vector3.up * 0.1f;
                        AbyssWorldGenerator.BuildPool(id + "_pool", poolCentre, 3.5f, landing, materials.Pool);
                        poolCentres.Add(poolCentre);
                        GameObject cell = new GameObject(id + "_cell"); cell.transform.SetParent(landing, false);
                        GameObject detail = new GameObject("Detail"); detail.transform.SetParent(cell.transform, false);
                        GameObject mist = new GameObject("Mist", typeof(ParticleSystem)); mist.transform.SetParent(detail.transform, false); mist.transform.position = poolCentre + Vector3.up;
                        ConfigureMist(mist.GetComponent<ParticleSystem>(), theme, 14f, 4f);
                        AudioSource audio = detail.AddComponent<AudioSource>(); audio.transform.position = poolCentre;
                        audio.clip = roar; audio.loop = true; audio.playOnAwake = true; audio.spatialBlend = 1f; audio.rolloffMode = AudioRolloffMode.Linear; audio.minDistance = 6f; audio.maxDistance = 70f; audio.volume = 0.8f;
                        detail.SetActive(false);
                        cell.AddComponent<ProximityCell>().Configure(new Bounds(poolCentre, Vector3.one * 20f), detail, Array.Empty<InstanceBatch>(), 10f, 10f, 80f);
                    }
                }
                i++;
            }
        }

        private static void ConfigureMist(ParticleSystem mist, UIThemeSO theme, float rate, float radius)
        {
            ParticleSystem.MainModule main = mist.main; main.loop = true; main.prewarm = true; main.startLifetime = 4.5f; main.startSpeed = 1.2f;
            main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 6f); main.startColor = new Color(0.9f, 0.96f, 1f, 0.22f); main.maxParticles = 120; main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.ShapeModule shape = mist.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = radius;
            ParticleSystem.EmissionModule emission = mist.emission; emission.rateOverTime = rate;
            ParticleSystem.ColorOverLifetimeModule fade = mist.colorOverLifetime; fade.enabled = true;
            Gradient g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            mist.GetComponent<ParticleSystemRenderer>().sharedMaterial = EnsureBreathMaterial(theme);
        }

        // ------------------------------------------------------------------------------------------- village
        private static void BuildVillage(Transform band0, Materials materials)
        {
            Transform village = new GameObject("FrostpineVillage").transform; village.SetParent(band0, false);
            ImportVillageModels();
            Material shared = null;
            foreach (BuildingPlacement b in VillageLayout)
            {
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(VillageModelRoot + "/" + b.Id + ".fbx");
                if (asset == null) continue;
                // wrapper keeps the FBX root axis-conversion rotation intact
                GameObject building = new GameObject(b.Id); building.transform.SetParent(village, false);
                building.transform.SetPositionAndRotation(b.Position + Vector3.forward * AbyssCrater.HubOffsetZ + Vector3.down * 0.08f, Quaternion.Euler(0f, b.Yaw, 0f));
                building.isStatic = true;
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, building.transform);
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                model.transform.localPosition = Vector3.zero;
                Material material = EnsureLitTexturedMaterial(VillageModelRoot + "/" + b.Id + ".mat", VillageModelRoot + "/" + b.Id + "_base_color.png");
                foreach (MeshRenderer r in building.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.sharedMaterial = material;
                    MeshCollider collider = r.gameObject.AddComponent<MeshCollider>(); collider.sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                    r.gameObject.isStatic = true;
                }
                shared = material;
            }
            // rim buildings follow the real cliff edge
            foreach ((string id, _, _, _) in RimBuildings)
            {
                Transform building = village.Find(id);
                if (building != null && VillagePose(id, out Vector3 p, out Quaternion r)) building.SetPositionAndRotation(p, r);
            }
            // lanterns along the roads and a rim fence with a gap for the pioneers' route
            Mesh lantern = ProceduralMeshes.Get("lantern_post"), fence = ProceduralMeshes.Get("fence");
            int index = 0;
            foreach (Vector2[] path in VillagePaths)
                for (int i = 0; i < path.Length - 1; i++)
                {
                    float len = (path[i + 1] - path[i]).magnitude;
                    for (float d = 4f; d < len; d += 15f, index++)
                    {
                        Vector2 at = Vector2.Lerp(path[i], path[i + 1], d / len);
                        Vector2 side = new Vector2(-(path[i + 1] - path[i]).y, (path[i + 1] - path[i]).x).normalized * (index % 2 == 0 ? 2.6f : -2.6f);
                        Vector3 p = new Vector3(at.x + side.x, 0f, at.y + side.y + AbyssCrater.HubOffsetZ);
                        GameObject post = PropObject("Lantern_" + index, lantern, materials.Prop, village, p, Quaternion.LookRotation(new Vector3(-side.x, 0f, -side.y)));
                        post.AddComponent<CapsuleCollider>().height = 2.6f;
                        GameObject glow = new GameObject("Glow"); glow.transform.SetParent(post.transform, false); glow.transform.localPosition = new Vector3(0.55f, 2.25f, 0f);
                        Light light = glow.AddComponent<Light>(); light.type = LightType.Point; light.range = 9f; light.intensity = 2.2f; light.color = new Color(1f, 0.72f, 0.42f); light.shadows = LightShadows.None;
                    }
                }
            for (float deg = -2.6f; deg <= 2.6f; deg += 0.27f)
            {
                if (Mathf.Abs(deg - 2.64f) < 0.4f || Mathf.Abs(deg) < 0.62f) continue; // relic lift gap and the gate onto the main descent
                float theta = deg * Mathf.Deg2Rad;
                Vector3 edge = AbyssCrater.RimPoint(theta) + AbyssCrater.Direction(theta) * 1.4f;
                edge.y = 0f;
                Vector3 tangent = Vector3.Cross(Vector3.up, AbyssCrater.Direction(theta));
                GameObject segment = PropObject("RimFence", fence, materials.Prop, village, edge, Quaternion.LookRotation(Vector3.Cross(tangent, Vector3.up)) * Quaternion.Euler(0f, 90f, 0f));
                BoxCollider box = segment.AddComponent<BoxCollider>(); box.center = Vector3.up * 0.6f; box.size = new Vector3(3.3f, 1.2f, 0.2f);
            }
        }

        // buildings that stand on the real cliff edge: (id, rim angle in radians, metres inland, yaw offset)
        private static readonly (string id, float theta, float inland, float yawOffset)[] RimBuildings =
        { ("bld_cartographer_tower", -0.042f, 6f, 25f), ("bld_relic_lift", 0.046f, 2.2f, 0f) };

        /// <summary>World pose of a village building as BuildVillage places it (plaza layout or rim).</summary>
        private static bool VillagePose(string id, out Vector3 position, out Quaternion rotation)
        {
            BuildingPlacement b = Array.Find(VillageLayout, x => x.Id == id);
            position = default; rotation = Quaternion.identity;
            if (string.IsNullOrEmpty(b.Id)) return false;
            position = b.Position + Vector3.forward * AbyssCrater.HubOffsetZ + Vector3.down * 0.08f; rotation = Quaternion.Euler(0f, b.Yaw, 0f);
            foreach ((string rimId, float theta, float inland, float yawOffset) in RimBuildings)
            {
                if (rimId != id) continue;
                Vector3 dir = AbyssCrater.Direction(theta);
                position = AbyssCrater.RimPoint(theta) + dir * inland; position.y = -0.08f;
                rotation = Quaternion.LookRotation(-dir) * Quaternion.Euler(0f, yawOffset, 0f);
            }
            return true;
        }

        private static GameObject PropObject(string name, Mesh mesh, Material material, Transform parent, Vector3 position, Quaternion rotation)
        {
            GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(position, rotation); go.isStatic = true;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        private static void ImportVillageModels()
        {
            Directory.CreateDirectory(VillageModelRoot);
            foreach (string id in VillageBuildingIds)
                foreach (string file in new[] { id + ".fbx", id + "_base_color.png" })
                {
                    string from = Path.Combine(VillageSourceFolder, file), to = VillageModelRoot + "/" + file;
                    if (!File.Exists(from)) continue;
                    if (!File.Exists(to) || File.GetLastWriteTimeUtc(from) > File.GetLastWriteTimeUtc(to)) { File.Copy(from, to, true); AssetDatabase.ImportAsset(to); }
                }
            foreach (string id in VillageBuildingIds)
            {
                ModelImporter importer = AssetImporter.GetAtPath(VillageModelRoot + "/" + id + ".fbx") as ModelImporter;
                if (importer == null || importer.userData == "abyss-village-v1") continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None; importer.importAnimation = false; importer.animationType = ModelImporterAnimationType.None;
                importer.importNormals = ModelImporterNormals.Import; importer.isReadable = true; importer.userData = "abyss-village-v1";
                importer.SaveAndReimport();
            }
        }

        private static Material EnsureLitTexturedMaterial(string materialPath, string texturePath)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, materialPath); }
            ConfigurePixelTexture(texturePath);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetColor("_BaseColor", Color.white); material.SetFloat("_Smoothness", 0.05f); material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Moves the functional resonance shrine into the shrine model and hides its primitive.</summary>
        private static void AdoptVillageInteractables(GameObject generated)
        {
            Transform shrine = null;
            foreach (Transform t in generated.GetComponentsInChildren<Transform>(true)) if (t.name == "ResonanceShrine") shrine = t;
            BuildingPlacement placement = Array.Find(VillageLayout, b => b.Id == "bld_resonance_shrine");
            if (shrine == null) return;
            shrine.position = placement.Position + Vector3.forward * AbyssCrater.HubOffsetZ + Vector3.up * 0.9f;
            Renderer r = shrine.GetComponent<Renderer>(); if (r != null) r.enabled = false;
        }

        /// <summary>The Batch 1 greybox training wall now stands in the plaza: keep its climbable collider, show a snowy boulder.</summary>
        private static void DressTrainingWall(GameObject generated, Materials materials)
        {
            Transform wall = null;
            foreach (Transform t in generated.GetComponentsInChildren<Transform>(true)) if (t.name == "TrainingWall") wall = t;
            if (wall == null) return;
            Renderer r = wall.GetComponent<Renderer>(); if (r != null) r.enabled = false;
            GameObject boulder = new GameObject("TrainingBoulder", typeof(MeshFilter), typeof(MeshRenderer));
            boulder.transform.SetParent(wall.parent, false);
            boulder.transform.SetPositionAndRotation(wall.position - wall.up * wall.lossyScale.y * 0.5f, wall.rotation);
            boulder.GetComponent<MeshFilter>().sharedMesh = ProceduralMeshes.Get("training_boulder");
            boulder.GetComponent<MeshRenderer>().sharedMaterial = materials.Prop;
            boulder.isStatic = true;
        }

        // ------------------------------------------------------------------------------------------- proxy + resources
        /// <summary>One far silhouette per band, shown only while the real band is not streamed in.</summary>
        private static void BuildProxySilhouette(Transform root, Materials materials, AbyssSegmentReference[] bands)
        {
            Transform proxy = new GameObject("CraterSilhouette").transform; proxy.SetParent(root, false);
            string[] paths = new string[bands.Length]; Renderer[] renderers = new Renderer[bands.Length];
            for (int band = 0; band < bands.Length; band++)
            {
                string id = "proxy_b" + band;
                float top = -band * AbyssWorldGenerator.BandHeight;
                GameObject go = new GameObject(id, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(proxy, false); go.isStatic = true;
                go.GetComponent<MeshFilter>().sharedMesh = AbyssWorldGenerator.BuildProxy(id, top, top - AbyssWorldGenerator.BandHeight);
                MeshRenderer r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = BandMaterial(materials, band); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                paths[band] = bands[band].ScenePath; renderers[band] = r;
            }
            proxy.gameObject.AddComponent<StreamedBandProxy>().Configure(paths, renderers);
        }

        private static void BuildWorldV2Resources(Transform root, Transform player, GameBalanceSO balance, List<ScatterInstance> scatter)
        {
            Transform resources = new GameObject("CraterResources").transform; resources.SetParent(root, false);
            int index = 0;
            void Node(string definition, string meshId, Vector3 position, float yaw)
            {
                ResourceNodeSO data = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(SOGenerators.NodesPath + definition + ".asset");
                if (data == null) return;
                Mesh mesh = MeshyDeposits.Resolve(meshId, out float scale); // Meshy deposit when modelled, else the rock kit
                GameObject go = new GameObject("Node_" + definition + "_" + index++, typeof(MeshFilter), typeof(MeshRenderer));
                go.layer = Constants.InteractableLayer; go.transform.SetParent(resources, false);
                go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                go.transform.localScale = Vector3.one * scale;
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(WorldMaterialFolder + (AbyssWorldGenerator.TwoSided(meshId) ? "Prop_Foliage" : "Prop_LowPoly") + ".mat");
                BoxCollider box = go.AddComponent<BoxCollider>(); box.center = mesh.bounds.center; box.size = Vector3.Max(mesh.bounds.size, Vector3.one * 0.5f);
                ExtractableNode node = go.AddComponent<ExtractableNode>(); node.Configure(data, renderer);
                go.AddComponent<DepthResourceVisibility>().Configure(node, player, balance);
            }
            System.Random random = new System.Random(77);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            float Theta() => Mathf.Deg2Rad * R(-180f, 180f);
            bool campClear = false; // set for the later passes only, so the earlier layout stays exactly as it was
            bool Free(Vector3 p)
            {
                if (MawPassage.NearMouth(p, 8f) || CaveNetwork.NearMouth(p, 6f)) return false;
                if (campClear)
                    foreach (FlatZone flat in AbyssCrater.Flats) // camps, gameplay pads and the guardian arena keep their ground
                        if (Mathf.Abs(p.y - flat.Centre.y) < 12f && new Vector2(p.x - flat.Centre.x, p.z - flat.Centre.z).magnitude < flat.Radius + 7f) return false;
                foreach (Vector4 l in landmarkFootprints) if (Mathf.Abs(p.y - l.y) < 12f && (new Vector2(p.x - l.x, p.z - l.z)).magnitude < l.w + 1f) return false;
                foreach (Lake lake in AbyssCrater.Lakes) { Vector3 c = AbyssCrater.LakeCentre(lake); if (Mathf.Abs(p.y - c.y) < 6f && (new Vector2(p.x - c.x, p.z - c.z)).magnitude < lake.Radius * 1.2f) return false; }
                return true;
            }
            void Spread(string definition, string mesh, int terraceFrom, int terraceTo, int perTerrace, float fractionFrom, float fractionTo)
            {
                for (int k = terraceFrom; k <= terraceTo; k++)
                    for (int n = 0, tries = 0; n < perTerrace && tries < perTerrace * 30; tries++)
                    {
                        float theta = Theta();
                        Vector3 lip = AbyssWorldGenerator.TerraceVertex(k, theta, 0f), back = AbyssWorldGenerator.TerraceVertex(k, theta, 1f);
                        if (new Vector2(lip.x - back.x, lip.z - back.z).magnitude < 7f) continue; // the bench pinches out here
                        Vector3 p = AbyssWorldGenerator.TerraceVertex(k, theta, R(fractionFrom, fractionTo));
                        if (!Free(p)) continue;
                        Node(definition, mesh, p + Vector3.up * 0.04f, R(0f, 360f)); n++;
                    }
            }
            Spread("quartz", "ore_quartz", 1, 5, 7, 0.7f, 0.95f);      // frost quartz at the foot of the gorge cliffs
            Spread("relic", "relic_geode", 1, 5, 2, 0.85f, 0.97f);      // ancient bronze half buried against the walls
            Spread("quartz", "ore_quartz", 6, 6, 8, 0.86f, 0.97f);     // and along the foot of the floor's ring cliff
            Spread("layer_1_relic", "relic_ice", 6, 6, 3, 0.9f, 0.97f); // the gorge floor keeps the relics
            Spread("quartz", "ore_quartz", 0, 0, 3, 0.6f, 0.9f);
            Spread("herb", "herb_plant", 7, 13, 8, 0.25f, 0.85f);      // medicinal plants all over the cavern jungle
            Spread("resin", "resin_node", 7, 13, 4, 0.4f, 0.9f);
            Spread("layer_2_relic", "jade_idol", 11, 13, 2, 0.88f, 0.97f);
            Spread("chitin", "ore_chitin", 14, 14, 42, 0.14f, 0.95f);  // chitin shed all over the sand
            Spread("relic", "relic_geode", 14, 14, 10, 0.2f, 0.92f);
            Spread("layer_3_relic", "relic_ash", 14, 14, 7, 0.16f, 0.9f);
            Spread("crystal", "ore_crystal", 15, 22, 5, 0.5f, 0.95f);  // ether crystals through the caverns
            Spread("crystal_shard", "ore_shard", 15, 22, 4, 0.3f, 0.9f);
            Spread("layer_4_relic", "relic_prism", 20, 22, 2, 0.86f, 0.97f); // memory prisms in the deepest halls
            Spread("herb", "herb_plant", 23, 23, 34, 0.14f, 0.92f);    // the garden's sweetest plants
            Spread("layer_5_relic", "relic_bloom", 23, 23, 12, 0.16f, 0.88f); // what lures the explorers this deep
            foreach (Vector4 spot in CaveNetwork.Loot) // the cave systems pay for the detour
            {
                Vector3 p = new Vector3(spot.x, spot.y, spot.z);
                if (spot.w > 0.5f) Node("layer_4_relic", "relic_prism", p, R(0f, 360f));
                else if (R(0f, 1f) < 0.6f) Node("crystal", "ore_crystal", p, R(0f, 360f));
                else Node("crystal_shard", "ore_shard", p, R(0f, 360f));
            }
            // springs beside the jungle pools, wood and herbs at the village forest edge
            foreach (Vector3 pool in poolCentres) Node("water", "spring", pool + Vector3.down * 0.12f, 0f);
            Vector2[] edge = { new Vector2(-62f, 40f), new Vector2(66f, 44f), new Vector2(-70f, 120f), new Vector2(72f, 118f), new Vector2(-10f, 150f), new Vector2(35f, 150f) };
            for (int i = 0; i < edge.Length; i++)
            {
                Vector3 p = new Vector3(edge[i].x, 0f, edge[i].y + AbyssCrater.HubOffsetZ);
                p.y = AbyssCrater.PlateauHeight(p.x, p.z, AbyssCrater.RadiusOf(p) - AbyssCrater.RimRadius(AbyssCrater.ThetaOf(p))) - 0.3f; // mesh interpolates between rings: sit slightly in the snow
                Node("wood", "wood_pile", p, i * 47f);
                Vector3 h = p + new Vector3(4f, 0f, 3f); h.y = AbyssCrater.PlateauHeight(h.x, h.z, AbyssCrater.RadiusOf(h) - AbyssCrater.RimRadius(AbyssCrater.ThetaOf(h))) - 0.3f;
                Node("herb", "herb_plant", h, i * 31f);
            }
            // hardy frost herbs sheltered on the gorge benches: bandages and torches stay craftable in layer 1 (last, so the stream above keeps its layout)
            Spread("herb", "herb_plant", 1, 6, 3, 0.3f, 0.8f);
            // playtest 4 (2026-12-14): more quartz, relics and herbs on every layer, away from camps and pads
            campClear = true;
            Spread("quartz", "ore_quartz", 0, 0, 3, 0.55f, 0.9f);
            Spread("quartz", "ore_quartz", 1, 6, 3, 0.55f, 0.95f);      // gear, pitons and repairs all eat quartz
            Spread("quartz", "ore_quartz", 7, 14, 2, 0.6f, 0.95f);
            Spread("herb", "herb_plant", 0, 0, 4, 0.3f, 0.8f);
            Spread("herb", "herb_plant", 1, 6, 3, 0.25f, 0.85f);
            Spread("herb", "herb_plant", 7, 13, 2, 0.25f, 0.85f);
            Spread("herb", "herb_plant", 15, 22, 1, 0.3f, 0.8f);
            Spread("layer_1_relic", "relic_ice", 2, 5, 1, 0.85f, 0.97f); // frost relics on the way down, not only on the gorge floor
            Spread("layer_1_relic", "relic_ice", 6, 6, 2, 0.85f, 0.97f);
            Spread("relic", "relic_geode", 6, 13, 1, 0.85f, 0.97f);
            Spread("layer_2_relic", "jade_idol", 8, 10, 1, 0.85f, 0.97f);
            Spread("layer_3_relic", "relic_ash", 14, 14, 4, 0.16f, 0.9f);
            Spread("layer_4_relic", "relic_prism", 15, 19, 1, 0.85f, 0.97f);
            Spread("layer_5_relic", "relic_geode", 23, 23, 4, 0.16f, 0.88f);
        }

        // ------------------------------------------------------------------------------------------- atmosphere
        private static void BuildAtmosphereV2(GameObject generated, Transform player, Camera view, AbyssLayerSO[] layers, GameBalanceSO balance, UIThemeSO theme)
        {
            Light sun = generated.GetComponentInChildren<Light>(true);
            foreach (Light l in generated.GetComponentsInChildren<Light>(true)) if (l.type == LightType.Directional) { sun = l; break; }
            sun.transform.rotation = Quaternion.Euler(34f, 18f, 0f); sun.shadows = LightShadows.Soft;
            Volume volume = generated.GetComponentInChildren<Volume>(true);
            Transform rig = new GameObject("AtmosphereRig").transform; rig.SetParent(view.transform, false);
            GameObject zoneObject = new GameObject("WindZone"); zoneObject.transform.SetParent(generated.transform, false);
            WindZone zone = zoneObject.AddComponent<WindZone>(); zone.mode = WindZoneMode.Directional;
            ParticleSystem[] systems =
            {
                Emitter("Snow", rig, new Vector3(0f, 14f, 6f), new Vector3(70f, 6f, 70f), 7f, new Vector2(0.05f, 0.12f), 1.3f, new Color(1f, 1f, 1f, 0.85f), false, theme, 0.8f),
                Emitter("Blizzard", rig, new Vector3(0f, 4f, 10f), new Vector3(60f, 14f, 60f), 2.2f, new Vector2(0.04f, 0.08f), 2f, new Color(0.95f, 0.98f, 1f, 0.45f), true, theme, 3f),
                Emitter("Rain", rig, new Vector3(0f, 16f, 6f), new Vector3(55f, 4f, 55f), 1.4f, new Vector2(0.025f, 0.04f), 22f, new Color(0.72f, 0.84f, 0.9f, 0.45f), true, theme, 0.3f),
                Emitter("Mist", rig, new Vector3(0f, 0f, 14f), new Vector3(70f, 20f, 70f), 9f, new Vector2(6f, 14f), 0.4f, new Color(0.85f, 0.95f, 0.9f, 0.09f), false, theme, 0.6f),
                Emitter("Spores", rig, new Vector3(0f, 0f, 8f), new Vector3(36f, 14f, 36f), 8f, new Vector2(0.04f, 0.09f), 0.25f, new Color(0.6f, 1f, 0.8f, 0.8f), false, theme, 0.2f),
                Emitter("Sand", rig, new Vector3(0f, 2f, 10f), new Vector3(50f, 12f, 50f), 3f, new Vector2(0.08f, 0.2f), 3f, theme.LayerAccent(3), true, theme, 2.5f),
                Emitter("Petals", rig, new Vector3(0f, 9f, 10f), new Vector3(46f, 10f, 46f), 9f, new Vector2(0.09f, 0.16f), 0.55f, new Color(1f, 0.78f, 0.88f, 0.95f), false, theme, 1.4f),
            };
            systems[4].transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // spores drift upward
            float[] rates = { 1400f, 900f, 2600f, 14f, 70f, 1200f, 170f };
            AudioSource wind = rig.gameObject.AddComponent<AudioSource>(); wind.clip = AmbienceClip("wind_loop", 0); wind.loop = true; wind.spatialBlend = 0f; wind.playOnAwake = true; wind.volume = 0f;
            GameObject rainObject = new GameObject("RainLoop"); rainObject.transform.SetParent(rig, false);
            AudioSource rain = rainObject.AddComponent<AudioSource>(); rain.clip = AmbienceClip("rain_loop", 1); rain.loop = true; rain.spatialBlend = 0f; rain.playOnAwake = true; rain.volume = 0f;
            AbyssAtmosphere.Profile[] profiles = new AbyssAtmosphere.Profile[7];
            profiles[0] = Look(new Color(0.76f, 0.83f, 0.9f), 70f, 330f, 280f, new Color(0.64f, 0.72f, 0.84f), new Color(0.52f, 0.57f, 0.65f), new Color(0.3f, 0.32f, 0.38f), new Color(1f, 0.95f, 0.88f), 1.25f, 0.3f, 0.45f, 0f, 0.45f, 0.08f, 0f, 0f, 0f, 0f, 0f, 0.3f, 0f);
            profiles[1] = Look(new Color(0.66f, 0.74f, 0.84f), 45f, 230f, 170f, new Color(0.6f, 0.68f, 0.82f), new Color(0.44f, 0.5f, 0.6f), new Color(0.2f, 0.23f, 0.3f), new Color(0.9f, 0.93f, 1f), 1.1f, 0.75f, 0.9f, 0f, 1f, 0.9f, 0f, 0f, 0f, 0f, 0f, 0.7f, 0f);
            profiles[2] = Look(new Color(0.34f, 0.46f, 0.38f), 30f, 175f, 130f, new Color(0.52f, 0.68f, 0.56f), new Color(0.34f, 0.45f, 0.35f), new Color(0.13f, 0.17f, 0.13f), new Color(0.82f, 1f, 0.78f), 0.32f, 0.22f, 0.3f, 1f, 0f, 0f, 1f, 0.85f, 0.65f, 0f, 0.25f, 0.18f, 0.7f);
            profiles[3] = Look(new Color(0.6f, 0.4f, 0.24f), 55f, 300f, 260f, new Color(0.72f, 0.5f, 0.32f), new Color(0.5f, 0.33f, 0.2f), new Color(0.22f, 0.13f, 0.08f), new Color(1f, 0.76f, 0.5f), 0.62f, 0.6f, 0.8f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 0.12f, 0.55f, 0f);
            profiles[4] = Look(new Color(0.09f, 0.09f, 0.2f), 24f, 140f, 105f, new Color(0.3f, 0.3f, 0.6f), new Color(0.18f, 0.2f, 0.42f), new Color(0.06f, 0.08f, 0.18f), new Color(0.6f, 0.7f, 1f), 0.12f, 0.08f, 0.2f, 0.15f, 0f, 0f, 0f, 0.25f, 0.7f, 0f, balance.BiomeBloomIntensity, 0.08f, 0f);
            profiles[5] = Look(new Color(0.88f, 0.76f, 0.84f), 42f, 235f, 180f, new Color(0.96f, 0.84f, 0.93f), new Color(0.8f, 0.74f, 0.74f), new Color(0.38f, 0.42f, 0.3f), new Color(1f, 0.91f, 0.84f), 1.08f, 0.16f, 0.25f, 0f, 0f, 0f, 0f, 0.28f, 0.85f, 0f, 0.2f, 0.1f, 0f); // beautiful, and it wants you to stay
            // almost black: the pale veins, the polyps and the pulse are the only light; a faint bruise in the fog keeps the shapes
            profiles[6] = Look(new Color(0.035f, 0.025f, 0.05f), 16f, 115f, 90f, new Color(0.11f, 0.1f, 0.18f), new Color(0.07f, 0.055f, 0.1f), new Color(0.03f, 0.02f, 0.035f), new Color(0.55f, 0.62f, 0.9f), 0.04f, 0.04f, 0.08f, 0.35f, 0f, 0f, 0f, 0.22f, 0.45f, 0f, balance.BiomeBloomIntensity * 1.2f, 0.05f, 0f);
            GradeLooks(profiles);
            LightLooks(profiles);
            ConfigureCameraLook(view);
            EnsureShadowQuality();
            EnsureVolumetricFeature();
            EnsureAmbientOcclusion();
            if (volume != null) volume.sharedProfile = EnsureWorldVolume(balance);
            EnsureSunShaftsFeature();
            AbyssAtmosphere atmosphere = generated.AddComponent<AbyssAtmosphere>();
            atmosphere.Configure(layers, profiles, player, sun, volume, zone, systems, rates, wind, rain, player.GetComponent<PlayerStatsModifier>());
            atmosphere.ConfigureCamera(view);
            view.clearFlags = CameraClearFlags.SolidColor; view.backgroundColor = profiles[0].fogColor; view.farClipPlane = profiles[0].fogFar + 25f;
            Material sky = EnsureShaderMaterial("Sky_Abyss", "Abyss/Sky"); // gradient, sun disc and drifting clouds over the open layers
            sky.enableInstancing = false; EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky; RenderSettings.sun = sun;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = profiles[0].fogColor;
            RenderSettings.fogStartDistance = profiles[0].fogNear; RenderSettings.fogEndDistance = profiles[0].fogFar;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = profiles[0].ambientSky; RenderSettings.ambientEquatorColor = profiles[0].ambientEquator; RenderSettings.ambientGroundColor = profiles[0].ambientGround;
        }

        private static AbyssAtmosphere.Profile Look(Color fog, float near, float far, float farBottom, Color sky, Color equator, Color ground, Color sunColor, float sunIntensity,
            float wind, float gust, float wet, float snow, float blizzard, float rain, float mist, float spores, float sand, float bloom, float windVolume, float rainVolume)
        {
            return new AbyssAtmosphere.Profile
            {
                fogColor = fog, fogNear = near, fogFar = far, fogFarBottom = farBottom, ambientSky = sky, ambientEquator = equator, ambientGround = ground,
                sunColor = sunColor, sunIntensity = sunIntensity, wind = wind, gustiness = gust, wetness = wet, snow = snow, blizzard = blizzard, rain = rain,
                mist = mist, spores = spores, sand = sand, bloom = bloom, windVolume = windVolume, rainVolume = rainVolume,
            };
        }

        private static ParticleSystem Emitter(string name, Transform parent, Vector3 offset, Vector3 box, float lifetime, Vector2 size, float speed, Color color, bool stretched, UIThemeSO theme, float windInfluence)
        {
            GameObject node = new GameObject(name, typeof(ParticleSystem)); node.transform.SetParent(parent, false);
            node.transform.localPosition = offset; node.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ParticleSystem particles = node.GetComponent<ParticleSystem>(); particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main; main.loop = true; main.prewarm = false; main.playOnAwake = true;
            main.startLifetime = lifetime; main.startSpeed = speed; main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = color; main.maxParticles = 6000; main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.ShapeModule shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(box.x, box.z, box.y);
            ParticleSystem.EmissionModule emission = particles.emission; emission.rateOverTime = 0f;
            ParticleSystem.ExternalForcesModule forces = particles.externalForces; forces.enabled = true; forces.multiplier = windInfluence;
            ParticleSystem.NoiseModule noise = particles.noise; noise.enabled = true; noise.strength = stretched ? 0.3f : 0.6f; noise.frequency = 0.25f; noise.scrollSpeed = 0.3f;
            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = EnsureBreathMaterial(theme);
            if (stretched) { renderer.renderMode = ParticleSystemRenderMode.Stretch; renderer.velocityScale = 0.06f; renderer.lengthScale = 2.5f; }
            return particles;
        }

        /// <summary>Procedural ambience loops (0 wind, 1 rain, 2 waterfall) written once as WAV.</summary>
        private static AudioClip AmbienceClip(string name, int kind)
        {
            string path = Constants.ProjectRoot + "/Audio/Ambience/" + name + ".wav";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                const int rate = 22050; int length = rate * 6;
                float[] samples = new float[length];
                System.Random random = new System.Random(kind + 5);
                float brown = 0f, lp = 0f, lp2 = 0f;
                for (int i = 0; i < length; i++)
                {
                    float white = (float)random.NextDouble() * 2f - 1f;
                    brown = Mathf.Clamp(brown + white * 0.02f, -1f, 1f) * 0.998f;
                    lp += (white - lp) * (kind == 1 ? 0.45f : 0.08f); lp2 += (lp - lp2) * 0.3f;
                    float t = i / (float)length;
                    float loopFade = Mathf.Sin(t * Mathf.PI); // seamless enough after the crossfade below
                    float s = kind == 0 ? brown * (0.6f + 0.4f * Mathf.Sin(t * Mathf.PI * 2f * 3f)) * 2.2f
                            : kind == 1 ? (white - lp2) * 0.35f + lp * 0.15f
                            : lp2 * 1.6f + brown * 0.9f;
                    samples[i] = s * Mathf.Lerp(0.85f, 1f, loopFade);
                }
                int fade = rate / 2; // crossfade tail into head for a clean loop
                for (int i = 0; i < fade; i++) { float w = i / (float)fade; samples[i] = samples[i] * w + samples[length - fade + i] * (1f - w); }
                float[] trimmed = new float[length - fade]; Array.Copy(samples, trimmed, trimmed.Length);
                using (BinaryWriter writer = new BinaryWriter(File.Create(path)))
                {
                    int bytes = trimmed.Length * 2;
                    writer.Write(new[] { 'R', 'I', 'F', 'F' }); writer.Write(36 + bytes); writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                    writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(rate); writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16);
                    writer.Write(new[] { 'd', 'a', 't', 'a' }); writer.Write(bytes);
                    foreach (float s in trimmed) writer.Write((short)(Mathf.Clamp(s, -1f, 1f) * 30000f));
                }
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static void RegisterBatch7Scenes(AbyssSegmentReference[] crater)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            void Add(string path) { if (!scenes.Exists(s => s.path == path)) scenes.Add(new EditorBuildSettingsScene(path, true)); }
            Add(Batch7ScenePath);
            foreach (AbyssSegmentReference s in crater) Add(s.ScenePath);
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
