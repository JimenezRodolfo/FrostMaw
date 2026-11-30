using System;
using System.Collections;
using Abyss.AI;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.EditorTools.World;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Abyss.Tests
{
    /// <summary>The generated Frostpine crater: streamed bands, proximity cells, grounded sites and per-layer weather.</summary>
    public sealed class Batch7WorldTests
    {
        private Scene original, scene;
        private AbyssLayerManager world;
        private ThirdPersonClimbController movement;
        private ProximityStreamer streamer;
        private AbyssAtmosphere atmosphere;
        private float capture;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f; original = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync(BatchSceneBuilder.Batch7ScenePath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch7ScenePath);
            Object.FindAnyObjectByType<GameStateManager>().BeginPlaying();
            movement = Object.FindAnyObjectByType<ThirdPersonClimbController>(); movement.enabled = false;
            world = Object.FindAnyObjectByType<AbyssLayerManager>();
            streamer = Object.FindAnyObjectByType<ProximityStreamer>();
            atmosphere = Object.FindAnyObjectByType<AbyssAtmosphere>();
            Object.FindAnyObjectByType<ExpeditionController>().SetSavePath(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../ExpeditionTestSaves/" + Guid.NewGuid().ToString("N") + "/save.json")));
            yield return Ready();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f; Time.captureDeltaTime = capture;
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            float end = Time.realtimeSinceStartup + 20f;
            while (HasSegments() && Time.realtimeSinceStartup < end) yield return null;
        }

        private static bool HasSegments()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                string path = SceneManager.GetSceneAt(i).path;
                if (path.StartsWith(BatchSceneBuilder.WorldSegmentsPath, StringComparison.Ordinal) || path.StartsWith(BatchSceneBuilder.WorldSegmentsV2Path, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        private IEnumerator Ready()
        { float end = Time.realtimeSinceStartup + 20f; while (!world.IsReady && Time.realtimeSinceStartup < end) yield return null; Assert.That(world.IsReady, Is.True); }

        private void Teleport(Vector3 position)
        {
            CharacterController c = movement.GetComponent<CharacterController>(); c.enabled = false; movement.transform.position = position; c.enabled = true;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(position); world.Refresh();
        }

        private static bool Grounded(Vector3 p, float below)
        {
            int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer) | 1;
            return Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, below + 0.5f, mask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>The hub stands on the generated plateau, surrounded by the Meshy village and streamed forest cells.</summary>
        [UnityTest]
        public IEnumerator HubVillageStandsOnThePlateau()
        {
            yield return null; yield return null;
            Assert.That(Grounded(movement.transform.position, 1f), Is.True);
            Assert.That(GameObject.Find("FrostpineVillage"), Is.Not.Null);
            Assert.That(streamer.LoadedCells, Is.GreaterThan(20));
            streamer.RefreshAll();
            Assert.That(streamer.ActiveContentCells, Is.GreaterThan(0));
            Assert.That(Shader.GetGlobalVector("_AbyssWind").w, Is.GreaterThan(0.05f));
        }

        /// <summary>Sand rules the basin and spores the caverns, each with its own fog.</summary>
        [UnityTest]
        public IEnumerator DeepLayersHaveTheirOwnWeather()
        {
            Teleport(AbyssCrater.TerracePoint(14, 0.6f, 0.5f) + Vector3.up * 30f); yield return Ready();
            for (int i = 0; i < 240; i++) yield return null;
            Assert.That(atmosphere.Current.sand, Is.GreaterThan(0.5f));
            Teleport(AbyssCrater.TerracePoint(20, 0.6f, 0.5f) + Vector3.up * 3f); yield return Ready();
            for (int i = 0; i < 240; i++) yield return null;
            Assert.That(atmosphere.Current.spores, Is.GreaterThan(0.3f)); Assert.That(atmosphere.Current.sand, Is.LessThan(0.2f));
        }

        /// <summary>Descending streams the crater bands, keeps every terrace of the spiral solid and activates nearby detail only.</summary>
        [UnityTest]
        public IEnumerator SpiralDescentStreamsBandsAndNearbyDetail()
        {
            for (int k = 0; k < AbyssCrater.TerraceY.Length; k += 4)
            {
                Vector3 spot = AbyssCrater.TerracePoint(k, AbyssCrater.WidePadTheta(k, AbyssCrater.SpiralRampDeg(k + 1), 10f), 0.5f);
                Teleport(spot + Vector3.up * 3f); yield return Ready(); yield return null;
                Physics.SyncTransforms();
                Assert.That(Grounded(spot + Vector3.up * 8f, 16f), Is.True, "terrace " + k); // terrain within the terrace relief
                streamer.RefreshAll();
                int near = 0, far = 0;
                foreach (ProximityCell cell in ProximityCell.Registry)
                {
                    if (cell.Content == null) continue;
                    float d = Mathf.Sqrt(cell.SqrDistance(movement.transform.position));
                    if (cell.ContentActive) { near++; Assert.That(d, Is.LessThan(120f), cell.name + " active too far away"); }
                    else far++;
                }
                Assert.That(far, Is.GreaterThan(0));
            }
        }

        /// <summary>Snow and blizzard rule the gorge, rain and wetness the canopy; the look blends as the explorer sinks.</summary>
        [UnityTest]
        public IEnumerator LayerWeatherFollowsDepth()
        {
            Teleport(AbyssCrater.TerracePoint(4, 0.6f, 0.5f) + Vector3.up * 3f); yield return Ready();
            for (int i = 0; i < 240; i++) yield return null;
            Assert.That(atmosphere.Current.blizzard, Is.GreaterThan(0.5f));
            Assert.That(atmosphere.Current.snow, Is.GreaterThan(0.5f));
            float gorgeFog = RenderSettings.fogEndDistance;
            Teleport(AbyssCrater.TerracePoint(9, 0.6f, 0.5f) + Vector3.up * 3f); yield return Ready();
            for (int i = 0; i < 240; i++) yield return null;
            Assert.That(atmosphere.Current.rain, Is.GreaterThan(0.5f));
            Assert.That(Shader.GetGlobalFloat("_AbyssWetness"), Is.GreaterThan(0.5f));
            Assert.That(RenderSettings.fogEndDistance, Is.LessThan(gorgeFog)); // thicker, closer fog in the canopy
            Camera view = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            Assert.That(view.farClipPlane, Is.LessThan(RenderSettings.fogEndDistance + 60f)); // nothing hidden by fog is drawn
        }

        /// <summary>The console's cave commands land on solid ground, unharmed, on the right layer and facing the right way.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator CaveCommandsLandAtEachWayDown()
        {
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare();
            DebugCheatConsole console = Object.FindAnyObjectByType<DebugCheatConsole>(FindObjectsInactive.Include);
            VitalsComponent vitals = movement.GetComponent<VitalsComponent>();
            GameBalanceSO balance = GameBootstrap.Instance.Balance;
            movement.enabled = true;
            Assert.That(balance.TryGetCaveTeleport(0, false, out _, out _), Is.False);
            Assert.That(balance.TryGetCaveTeleport(6, false, out _, out _), Is.False);
            string far = string.Empty;
            for (int layer = 1; layer <= 5; layer++) // the cave, the open pass and the three sinkholes (the last one into the Dark Pulse)
                foreach (bool toExit in new[] { false, true })
                {
                    string label = "cave " + layer + (toExit ? " exit" : string.Empty);
                    Assert.That(balance.TryGetCaveTeleport(layer, toExit, out Vector3 point, out float yaw), Is.True, label);
                    float health = vitals.Health;
                    console.Submit(label);
                    yield return null; yield return Ready();
                    for (int frame = 0; frame < 60; frame++) yield return null;
                    Assert.That(movement.Mode, Is.EqualTo(TraversalMode.Grounded), label + " stands at " + movement.transform.position);
                    Vector3 drift = movement.transform.position - point;
                    Debug.Log("CaveTeleport " + label + " point " + point.ToString("F2") + " drift " + drift.ToString("F2"));
                    if (drift.magnitude >= 2f) far += label + " drifted " + drift.ToString("F2") + "; ";
                    Assert.That(vitals.Health, Is.GreaterThanOrEqualTo(health - 0.01f), label);
                    Assert.That(world.CurrentLayer.LayerId, Is.EqualTo(toExit ? layer + 1 : layer), label);
                    Assert.That(Vector3.Angle(movement.transform.forward, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward), Is.LessThan(1f), label);
                    if (layer > MawPassage.All.Count) continue;
                    MawPassage cave = MawPassage.All[layer - 1];
                    Vector3 mouth = toExit ? cave.Exit : cave.Entrance;
                    Vector3 eye = movement.transform.position + Vector3.up * 1.6f, target = mouth + Vector3.up * 1.6f;
                    int solid = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer) | 1;
                    Assert.That(Physics.Linecast(eye, target, solid, QueryTriggerInteraction.Ignore), Is.False, label + " has a clear view of the mouth");
                }
            Assert.That(far, Is.Empty);
        }

        /// <summary>Falling through the hole of the Prism Caverns ends unharmed in the Garden's bed of flowers.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator FallingThroughTheHoleLandsInTheFlowers()
        {
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare();
            VitalsComponent vitals = movement.GetComponent<VitalsComponent>();
            movement.enabled = true;
            Vector3 hole = new Vector3(AbyssCrater.DropLanding.x, AbyssCrater.ThroatTopY - 4f, AbyssCrater.DropLanding.z);
            Teleport(hole); yield return null; yield return Ready();
            float health = vitals.Health, end = Time.realtimeSinceStartup + 40f;
            yield return null;
            while (movement.Mode != TraversalMode.Grounded && Time.realtimeSinceStartup < end) yield return null;
            for (int i = 0; i < 20; i++) yield return null;
            Assert.That(movement.Mode, Is.EqualTo(TraversalMode.Grounded), "landed at " + movement.transform.position);
            Assert.That(world.CurrentLayer.LayerId, Is.EqualTo(5));
            Assert.That(new Vector2(movement.transform.position.x - AbyssCrater.DropLanding.x, movement.transform.position.z - AbyssCrater.DropLanding.z).magnitude, Is.LessThan(22f));
            Assert.That(vitals.Health, Is.GreaterThanOrEqualTo(health - 0.01f), "the flowers absorb the whole fall");
        }

        /// <summary>The desert's sinkhole ends unharmed on the sand bed of the Prism Caverns, and its rope hauls the explorer back up.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator SinkholeDropsOntoSandAndRopeLeadsBack()
        {
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare();
            VitalsComponent vitals = movement.GetComponent<VitalsComponent>();
            movement.enabled = true;
            Vector3 bed = AbyssCrater.DropLandingOf(0), sink = AbyssCrater.Bowls[2].Center;
            Teleport(new Vector3(sink.x, AbyssCrater.BasinThroatTopY - 4f, sink.z)); yield return null; yield return Ready();
            float health = vitals.Health, end = Time.realtimeSinceStartup + 60f;
            yield return null;
            while (!(movement.Mode == TraversalMode.Grounded && movement.transform.position.y < -1200f) && Time.realtimeSinceStartup < end) yield return null;
            for (int i = 0; i < 20; i++) yield return null;
            Assert.That(movement.Mode, Is.EqualTo(TraversalMode.Grounded), "landed at " + movement.transform.position);
            Assert.That(world.CurrentLayer.LayerId, Is.EqualTo(4));
            Assert.That(new Vector2(movement.transform.position.x - bed.x, movement.transform.position.z - bed.z).magnitude, Is.LessThan(22f));
            Assert.That(vitals.Health, Is.GreaterThanOrEqualTo(health - 0.01f), "the sand absorbs the whole fall");
            FixedRope rope = null;
            foreach (FixedRope candidate in Object.FindObjectsByType<FixedRope>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (candidate.name == "DropRope_0") rope = candidate;
            Assert.That(rope, Is.Not.Null);
            Assert.That(rope.Top.y, Is.GreaterThan(AbyssCrater.BasinThroatTopY));
            Assert.That(rope.Bottom.y, Is.LessThan(AbyssCrater.BasinCollarY));
            Assert.That(new Vector2(rope.Bottom.x - bed.x, rope.Bottom.z - bed.z).magnitude, Is.LessThan(WorldProps.BedRadius), "the rope hangs over the bed");
        }

        /// <summary>The Garden's central funnel still opens into the layer 6 shaft.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator GardenFunnelLeadsIntoLayerSix()
        {
            DebugCheatConsole console = Object.FindAnyObjectByType<DebugCheatConsole>(FindObjectsInactive.Include);
            console.Submit("god"); yield return null;
            movement.enabled = true;
            Teleport(new Vector3(0f, AbyssCrater.GardenThroatTopY - 2f, 0f)); yield return null; yield return Ready();
            float end = Time.realtimeSinceStartup + 40f;
            while (!(movement.Mode == TraversalMode.Grounded && movement.transform.position.y < AbyssCrater.HeartRoofY - 2f) && Time.realtimeSinceStartup < end) yield return null; // lands on the fungus bed of layer 6
            float reached = movement.transform.position.y;
            int layer = world.CurrentLayer != null ? world.CurrentLayer.LayerId : -1;
            console.Submit("god"); yield return null;
            Assert.That(reached, Is.LessThan(AbyssCrater.HeartRoofY - 2f), "fell through the funnel onto solid ground");
            Assert.That(new Vector2(movement.transform.position.x - AbyssCrater.DropLandingOf(2).x, movement.transform.position.z - AbyssCrater.DropLandingOf(2).z).magnitude, Is.LessThan(WorldProps.BedRadius + 4f), "landed on the bed under the funnel");
            Assert.That(movement.GetComponent<VitalsComponent>().Health, Is.GreaterThan(0f));
            Assert.That(layer, Is.EqualTo(6));
        }

        /// <summary>The Dark Pulse is a real layer: its camp stands on rock, the Guardian waits by the altar and the pit under it
        /// is open below the end of the world, where the ending begins.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator DarkPulseLeadsToTheFinalPit()
        {
            ExpeditionController expedition = Object.FindAnyObjectByType<ExpeditionController>(FindObjectsInactive.Include);
            CampDefinitionSO camp = expedition.GetCamp(6);
            Assert.That(camp, Is.Not.Null);
            movement.enabled = true;
            Assert.That(AbyssCrater.LayerAt(camp.SpawnPosition.y), Is.EqualTo(6));
            Teleport(camp.SpawnPosition); yield return null; yield return Ready();
            for (int i = 0; i < 30; i++) yield return null;
            Assert.That(movement.Mode, Is.EqualTo(TraversalMode.Grounded), "camp 6 stands on rock");
            Assert.That(world.CurrentLayer != null ? world.CurrentLayer.LayerId : -1, Is.EqualTo(6));
            FinalBossController guardian = Object.FindAnyObjectByType<FinalBossController>(FindObjectsInactive.Include);
            Vector3 altar = BatchSceneBuilder.AltarCentre, pit = BatchSceneBuilder.PitCentre;
            Assert.That(new Vector2(guardian.transform.position.x - altar.x, guardian.transform.position.z - altar.z).magnitude, Is.LessThan(20f), "the Guardian keeps the altar");
            Assert.That(new Vector2(guardian.transform.position.x - pit.x, guardian.transform.position.z - pit.z).magnitude, Is.GreaterThan(AbyssCrater.PitRadius + 2f), "and stays out of the pit");
            Teleport(altar + Vector3.up * 3f); yield return null; yield return Ready();
            int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer);
            Assert.That(Physics.Raycast(new Vector3(pit.x, AbyssCrater.HeartThroatTopY + 8f, pit.z), Vector3.down, out RaycastHit floor, 220f, mask, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(floor.point.y, Is.LessThan(-3000f), "the pit drops below the end of the world");
            Assert.That(Object.FindAnyObjectByType<HeartbeatVeinPulse>(FindObjectsInactive.Include), Is.Not.Null, "the veins follow the heartbeat");
        }

        /// <summary>Solid props have colliders in their cells; grass and flowers stay passable.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator SolidPropsCollideAndPlantsDoNot()
        {
            foreach (string solid in new[] { "rib_bones", "ruin_wall", "ruin_column", "ruin_arch", "obsidian_shard", "log_fallen", "crystal_small", "maw_flower" }) Assert.That(PropColliders.IsSolid(solid), Is.True, solid);
            foreach (string soft in new[] { "tall_grass", "flower_patch_a", "fern", "dry_shrub" }) Assert.That(PropColliders.IsSolid(soft), Is.False, soft);
            Assert.That(GameBootstrap.Instance.Balance.TryGetCaveTeleport(2, true, out Vector3 basin, out _), Is.True);
            Teleport(basin); yield return null; yield return Ready(); yield return null;
            int checkedRibs = 0;
            foreach (ProximityCell cell in ProximityCell.Registry)
            {
                bool ribs = false;
                foreach (InstanceBatch batch in cell.Batches) if (batch.mesh != null && batch.mesh.name == "rib_bones") ribs = true;
                if (!ribs) continue;
                Assert.That(cell.Content, Is.Not.Null, "a cell with bones has collision content");
                bool found = false;
                foreach (Transform child in cell.Content.GetComponentsInChildren<Transform>(true)) if (child.name == "rib_bones" && child.GetComponentsInChildren<BoxCollider>(true).Length >= 3) found = true;
                Assert.That(found, Is.True, "the ribcage has a spine and two walls of ribs");
                checkedRibs++;
            }
            Assert.That(checkedRibs, Is.GreaterThan(0));
        }

        /// <summary>The HUD is frosted glass, menus are opaque journal pages, with the scenic videos on the title screen and the controls tucked away.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator GlassInterfaceIsWired()
        {
            UIManager rig = Object.FindAnyObjectByType<UIManager>(FindObjectsInactive.Include);
            UIThemeSO theme = UnityEditor.AssetDatabase.LoadAssetAtPath<UIThemeSO>(UIBuilder.ThemePath);
            Assert.That(theme.GlassMaterial, Is.Not.Null); Assert.That(theme.GlassMaterial.shader.name, Is.EqualTo("Abyss/UIGlass"));
            UnityEngine.Rendering.Universal.ScriptableRendererData renderer = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.ScriptableRendererData>("Assets/Settings/PC_Renderer.asset");
            Assert.That(renderer.rendererFeatures.Exists(f => f is UIGlassFeature), Is.True, "the blur runs on the renderer");
            UnityEngine.UI.Image page = rig.transform.Find("Menus/SafeArea/InventoryMenu").GetComponent<UnityEngine.UI.Image>();
            Assert.That(page.material.shader.name, Is.Not.EqualTo("Abyss/UIGlass"), "menus are opaque paper, not glass");
            Assert.That(page.sprite, Is.EqualTo(UIJournalAssets.Paper)); Assert.That(page.color.a, Is.EqualTo(1f));
            MenuVideoBackdrop video = rig.GetComponentInChildren<MenuVideoBackdrop>(true);
            Assert.That(video, Is.Not.Null);
            Assert.That(new UnityEditor.SerializedObject(video).FindProperty("clips").arraySize, Is.EqualTo(BatchSceneBuilder.MenuVideoIds.Length));
            HudHelpToggle help = rig.GetComponentInChildren<HudHelpToggle>(true);
            Assert.That(help, Is.Not.Null); Assert.That(help.IsOpen, Is.False, "control text is off the screen until asked for");
            help.Toggle(); for (int i = 0; i < 90; i++) yield return null;
            Assert.That(rig.transform.Find("HUD/SafeArea/ControlsPanel").GetComponent<CanvasGroup>().alpha, Is.GreaterThan(0.9f));
            help.Toggle(); for (int i = 0; i < 90; i++) yield return null;
            Assert.That(rig.transform.Find("HUD/SafeArea/ControlsPanel").GetComponent<CanvasGroup>().alpha, Is.LessThan(0.1f));
        }

        /// <summary>The console speed command scales movement within its limits; the pickaxe swing is quick.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator SpeedCommandAndQuickPickaxe()
        {
            DebugCheatConsole console = Object.FindAnyObjectByType<DebugCheatConsole>(FindObjectsInactive.Include);
            PlayerStatsModifier modifiers = movement.GetComponent<PlayerStatsModifier>();
            GameBalanceSO balance = GameBootstrap.Instance.Balance;
            float normal = modifiers.MovementMultiplier;
            console.Submit("speed 3"); yield return null;
            Assert.That(modifiers.DebugSpeed, Is.EqualTo(3f));
            Assert.That(modifiers.MovementMultiplier, Is.EqualTo(normal * 3f).Within(0.001f));
            console.Submit("speed 99"); yield return null;
            Assert.That(modifiers.DebugSpeed, Is.EqualTo(3f), "out-of-range values are refused");
            console.Submit("speed 1"); yield return null;
            Assert.That(modifiers.MovementMultiplier, Is.EqualTo(normal).Within(0.001f));
            movement.enabled = true;
            for (int i = 0; i < 40; i++) yield return null;
            Assert.That(movement.Mode, Is.EqualTo(TraversalMode.Grounded));
            Animator animator = movement.GetComponentInChildren<Animator>();
            GameBootstrap.Instance.Events.RaiseVibrationAction(VibrationAction.Mining, movement.transform.position);
            float seen = 0f;
            for (int i = 0; i < 40 && seen <= 0f; i++)
            {
                yield return null;
                AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0), next = animator.GetNextAnimatorStateInfo(0);
                if (next.IsName("PickaxeSwing")) seen = next.length; else if (current.IsName("PickaxeSwing")) seen = current.length;
            }
            Assert.That(seen, Is.EqualTo(balance.PickaxeSwingSeconds).Within(0.03f), "swing length");
        }

        /// <summary>Layers are separate: each floor is closed and a short cave is a continuous walkable way into the next layer.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator EachLayerIsEnteredThroughItsCave()
        {
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare(); // the cave centrelines come from the exact terrain grid
            int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer) | 1;
            Assert.That(MawPassage.All.Count, Is.EqualTo(2)); // the cave and the open pass; the deeper layers are joined by sinkholes
            foreach (MawPassage passage in MawPassage.All)
            {
                BowlSpec upper = AbyssCrater.Bowls[passage.Index], lower = AbyssCrater.Bowls[passage.Index + 1];
                Vector3 floor = AbyssCrater.TerracePoint(upper.Floor, 2.5f, 0.5f);
                Teleport(floor + Vector3.up * 3f); yield return Ready(); yield return null; Physics.SyncTransforms();
                Assert.That(Physics.Raycast(floor + Vector3.up * 20f, Vector3.down, out RaycastHit hit, 40f, mask, QueryTriggerInteraction.Ignore), Is.True, "floor of layer " + (passage.Index + 1));
                if (!passage.IsBreach) Assert.That(hit.point.y, Is.GreaterThan(lower.CeilingY + 4f), "the floor is closed above the next layer");
                Assert.That(passage.Length, Is.LessThan(150f), "the way down stays short");
                Assert.That(AbyssCrater.LayerAt(passage.Path[0].y), Is.EqualTo(passage.Index + 1));
                Assert.That(AbyssCrater.LayerAt(passage.Path[passage.Path.Count - 1].y), Is.EqualTo(passage.Index + 2));
                for (int i = 0; i < passage.Path.Count; i += 10)
                {
                    Vector3 step = passage.Path[i];
                    Teleport(step + Vector3.up * 0.4f); yield return Ready(); yield return null; Physics.SyncTransforms();
                    Assert.That(Grounded(step + Vector3.up * 0.4f, 1.5f), Is.True, "cave " + passage.Index + " step " + i + " at " + step);
                }
            }
        }

        /// <summary>Camps of layers 1 and 2 sit on generated shelves and the crater resources rest on the ground.</summary>
        [UnityTest]
        public IEnumerator CampsAndResourcesAreGrounded()
        {
            ExpeditionController session = Object.FindAnyObjectByType<ExpeditionController>();
            for (int i = 1; i <= 4; i++)
            {
                Vector3 spawn = session.GetCamp(i).SpawnPosition;
                Teleport(spawn); yield return Ready(); yield return null; Physics.SyncTransforms();
                Assert.That(Grounded(spawn, 1.2f), Is.True, "camp " + i);
                int checkedNodes = 0;
                foreach (ExtractableNode node in Object.FindObjectsByType<ExtractableNode>(FindObjectsSortMode.None))
                {
                    if (!node.name.StartsWith("Node_", StringComparison.Ordinal) || Mathf.Abs(node.transform.position.y - spawn.y) > 60f) continue;
                    Assert.That(Grounded(node.transform.position + Vector3.up * 0.3f, 1.6f), Is.True, node.name);
                    checkedNodes++;
                }
                Assert.That(checkedNodes, Is.GreaterThan(0));
            }
        }
    }
}
