using System;
using System.Collections;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using UnityEditor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Abyss.Tests
{
    /// <summary>Real additive loading, boundary, lifecycle and allocation tests for the Batch 4 streaming checkpoint.</summary>
    public sealed partial class Batch4StreamingTests
    {
        private Scene original, world;
        private AbyssLayerManager manager;
        private ThirdPersonClimbController movement;
        private Transform explorer;
        private TemperatureComponent temperature;
        /// <summary>Loads the generated scene through the same additive API used in builds.</summary>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            original = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync(BatchSceneBuilder.Batch4ScenePath, LoadSceneMode.Additive);
            world = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch4ScenePath);
            Object.FindAnyObjectByType<GameStateManager>().BeginPlaying();
            manager = Object.FindAnyObjectByType<AbyssLayerManager>();
            movement = Object.FindAnyObjectByType<ThirdPersonClimbController>();
            explorer = movement.transform; temperature = explorer.GetComponent<TemperatureComponent>();
            movement.enabled = false;
            yield return WaitReady();
        }
        /// <summary>Unloads the owner and verifies that owned async segment scenes are released.</summary>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (world.IsValid() && world.isLoaded) yield return SceneManager.UnloadSceneAsync(world);
            float deadline = Time.realtimeSinceStartup + 15f;
            while (CountSegmentScenes() > 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(CountSegmentScenes(), Is.Zero, "Destroying the manager leaked owned additive scenes.");
        }
        private IEnumerator WaitReady()
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            while (!manager.IsReady && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(manager.IsReady, Is.True, "Destination collision did not finish streaming.");
            // Allow the worker to initiate unloads and Unity to complete them.
            for (int i = 0; i < 8; i++) yield return null;
        }
        private void Teleport(float y)
        {
            CharacterController capsule = explorer.GetComponent<CharacterController>(); capsule.enabled = false;
            explorer.position = new Vector3(0f, y, GameBootstrap.Instance.Balance.ShaftRadius - 0.7f); capsule.enabled = true;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(explorer.position);
            manager.Refresh(); temperature.Refresh();
        }
        private static int CountSegmentScenes()
        {
            int count = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).path.StartsWith(BatchSceneBuilder.WorldSegmentsPath, StringComparison.Ordinal)) count++;
            return count;
        }
        /// <summary>All seven biome bounds match climate, including exact shared boundaries and Final Descent.</summary>
        [UnityTest]
        public IEnumerator BoundariesEventsAndClimateAgree()
        {
            float[] depths = { 1f, -49.99f, -50f, -299.99f, -300f, -700f, -1200f, -1800f, -2400f, -3000f, -3000.01f };
            int[] ids = { 0, 0, 1, 1, 2, 3, 4, 5, 6, 6, -1 };
            int changes = 0; Action<LayerSnapshot> listener = value => changes++;
            GameBootstrap.Instance.Events.LayerChanged += listener;
            for (int i = 0; i < depths.Length; i++)
            {
                Teleport(depths[i]);
                Assert.That(manager.State.LayerId, Is.EqualTo(ids[i]), "Y=" + depths[i]);
                Assert.That(temperature.State.LayerId, Is.EqualTo(ids[i]));
                if (i > 0 && ids[i] != ids[i - 1])
                {
                SerializedObject hud = new SerializedObject(Object.FindAnyObjectByType<HUDController>());
                TMP_Text depth = (TMP_Text)hud.FindProperty("depthLabel").objectReferenceValue;
                Assert.That(depth.text, Does.Contain(Mathf.Max(0f, -depths[i]).ToString("0")));
                }
                int before = changes; manager.Refresh(); manager.Refresh(); Assert.That(changes, Is.EqualTo(before));
            }
            Assert.That(changes, Is.EqualTo(7));
            Teleport(-50f); Assert.That(manager.State.LayerId, Is.EqualTo(1));
            Teleport(2f); Assert.That(manager.State.LayerId, Is.Zero);
            GameBootstrap.Instance.Events.LayerChanged -= listener;
            yield return WaitReady();
        }
        /// <summary>Teleporting deep loads real collision and evicts distant scene objects within a bounded window.</summary>
        [UnityTest]
        public IEnumerator DeepTeleportLoadsCollisionAndUnloadsOldScenes()
        {
            Teleport(-1200f); Assert.That(manager.IsReady, Is.False);
            yield return WaitReady();
            Assert.That(manager.LoadedSegmentCount, Is.InRange(3, 5));
            Assert.That(CountSegmentScenes(), Is.EqualTo(manager.LoadedSegmentCount));
            Assert.That(SceneManager.GetSceneByPath(BatchSceneBuilder.WorldSegmentsPath + "layer_0_segment_0.unity").isLoaded, Is.False);
            Physics.SyncTransforms();
            Assert.That(Physics.Raycast(explorer.position + Vector3.up, Vector3.down, out RaycastHit hit, 3f, 1 << Constants.GroundLayer), Is.True);
            Assert.That(hit.collider.gameObject.scene.path, Does.StartWith(BatchSceneBuilder.WorldSegmentsPath));
            Teleport(0.1f); yield return WaitReady();
            Assert.That(manager.LoadedSegmentCount, Is.InRange(2, 3));
        }
        /// <summary>Rapid teleports during async loads converge to the newest window and survive disable/re-enable.</summary>
        [UnityTest]
        public IEnumerator RapidTeleportAndPendingDisableDoNotLeakScenes()
        {
            Teleport(-700f); yield return null;
            Teleport(-2400f); yield return null;
            manager.enabled = false; yield return null;
            Teleport(-1800f); manager.enabled = true;
            yield return WaitReady();
            Assert.That(manager.State.LayerId, Is.EqualTo(5));
            Assert.That(manager.LoadedSegmentCount, Is.InRange(3, 5));
            Assert.That(CountSegmentScenes(), Is.EqualTo(manager.LoadedSegmentCount));
        }
        /// <summary>Every biome entry has loaded walkable collision and Final Descent has its own floor.</summary>
        [UnityTest]
        public IEnumerator EveryBiomeEntryAndFinalFloorHaveCollision()
        {
            float[] entries = { -50f, -300f, -700f, -1200f, -1800f, -2400f };
            for (int i = 0; i < entries.Length; i++)
            {
                Teleport(entries[i]); yield return WaitReady(); Physics.SyncTransforms();
                Assert.That(manager.State.LayerId, Is.EqualTo(i + 1));
                Assert.That(Physics.Raycast(explorer.position + Vector3.up, Vector3.down, 3f, 1 << Constants.GroundLayer), Is.True, "Missing biome entry at " + entries[i]);
                Assert.That(manager.LoadedSegmentCount, Is.LessThanOrEqualTo(5));
                Assert.That(Vector3.Distance(Camera.main.transform.position, explorer.position + Vector3.up * GameBootstrap.Instance.Balance.CameraHeight), Is.GreaterThanOrEqualTo(GameBootstrap.Instance.Balance.DestinationCameraClearance));
            }
            Teleport(-2999.9f); yield return WaitReady();
            explorer.position = new Vector3(0f, -2999.9f, 0f); Physics.SyncTransforms();
            Assert.That(Physics.Raycast(explorer.position + Vector3.up, Vector3.down, out RaycastHit hit, 3f, 1 << Constants.GroundLayer), Is.True);
            Assert.That(hit.collider.name, Is.EqualTo("FinalPlatform"));
        }
        /// <summary>Per-frame height sampling performs no managed allocation after initialization.</summary>
        [UnityTest]
        public IEnumerator SteadySamplingDoesNotAllocate()
        {
            manager.Refresh();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) manager.Refresh();
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero);
            yield return null;
        }
        /// <summary>Traversal remains stationary while the destination window has no collision.</summary>
        [UnityTest]
        public IEnumerator MovementWaitsForStreamingAtDestination()
        {
            movement.enabled = true;
            Teleport(-2400f);
            Vector3 before = explorer.position;
            Assert.That(manager.IsReady, Is.False);
            yield return null;
            Assert.That(explorer.position, Is.EqualTo(before));
            movement.enabled = false;
            yield return WaitReady();
        }
    }
}







