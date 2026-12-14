using System;
using System.Collections;
using System.Reflection;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Abyss.Tests
{
    /// <summary>Playtest fixes 3 (2026-12-14): camps save and load in the open crater, camp relics sit clear of the camp kit,
    /// and walking cuts the long idle fidget that a menu or dialogue left playing.</summary>
    public sealed class Batch9CampFixTests
    {
        private Scene original, scene;
        private AbyssLayerManager world;
        private ThirdPersonClimbController movement;
        private ExpeditionController expedition;
        private GameBalanceSO balance;
        private float capture;
        private Keyboard keyboard;
        private InputSettings.UpdateMode oldMode;
        private InputSettings.BackgroundBehavior oldBackground;
        private InputSettings.EditorInputBehaviorInPlayMode oldEditor;
        private bool overridden;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f; original = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync(BatchSceneBuilder.Batch7ScenePath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch7ScenePath);
            Object.FindAnyObjectByType<GameStateManager>().BeginPlaying();
            movement = Object.FindAnyObjectByType<ThirdPersonClimbController>();
            world = Object.FindAnyObjectByType<AbyssLayerManager>();
            expedition = Object.FindAnyObjectByType<ExpeditionController>();
            balance = GameBootstrap.Instance.Balance;
            expedition.SetSavePath(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../ExpeditionTestSaves/" + Guid.NewGuid().ToString("N") + "/save.json")));
            yield return Settle();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard); keyboard = null;
            if (overridden) { InputSystem.settings.updateMode = oldMode; InputSystem.settings.backgroundBehavior = oldBackground; InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor; overridden = false; }
            Time.timeScale = 1f; Time.captureDeltaTime = capture;
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            yield return null;
        }

        private IEnumerator Settle()
        {
            yield return null;
            float end = Time.realtimeSinceStartup + 30f; while ((!world.IsReady || !world.IsSettled) && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(world.IsReady, Is.True, "world streaming");
        }

        private IEnumerator StartAtTutorialCamp()
        {
            int camp = Mathf.Clamp(balance.TutorialStartCamp, 0, expedition.CampCount - 1);
            expedition.BeginNewProfile(); expedition.FoundCampSilently(camp); expedition.RelocatePlayer(expedition.GetCamp(camp).SpawnPosition);
            yield return Settle();
            float end = Time.time + 3f; while (movement.Mode != TraversalMode.Grounded && Time.time < end) yield return null;
        }

        /// <summary>The crater is hundreds of metres wide: the old shaft box refused every camp save and every load.</summary>
        [UnityTest]
        public IEnumerator TutorialCampSavesAndLoads()
        {
            yield return StartAtTutorialCamp();
            int camp = Mathf.Clamp(balance.TutorialStartCamp, 0, expedition.CampCount - 1);
            Assert.That(expedition.UseCamp(camp), Is.True, "the explorer starts within reach of the fire");
            Assert.That(expedition.SaveNow(), Is.True, "save refused: " + expedition.RejectReason);
            Vector3 saved = movement.transform.position;
            expedition.RelocatePlayer(saved + new Vector3(6f, 0.5f, 0f)); yield return Settle();
            Assert.That(expedition.LoadNow(), Is.True, "load refused: " + expedition.RejectReason);
            yield return Settle();
            Assert.That(Vector3.Distance(movement.transform.position, saved), Is.LessThan(1.5f), "the load puts the explorer back at the camp");
        }

        /// <summary>Camp relics and resin used to sit 2 m from the fire, inside the windbreak and tent and inside the camp's [E] radius.</summary>
        [Test]
        public void CampNodesSitClearOfTheCampKit()
        {
            Transform root = null;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t.name == "PersistentDepthResources") { root = t; break; }
            Assert.That(root, Is.Not.Null);
            int checkedNodes = 0;
            for (int c = 1; c < expedition.CampCount; c++)
            {
                CampDefinitionSO camp = expedition.GetCamp(c);
                for (int i = 0; i < root.childCount; i++)
                {
                    Vector3 d = root.GetChild(i).position - camp.Position; if (Mathf.Abs(d.y) > 3f) continue;
                    float flat = new Vector2(d.x, d.z).magnitude; if (flat > 12f) continue;
                    checkedNodes++;
                    Assert.That(flat, Is.GreaterThan(balance.InteractionRadius + 2f), root.GetChild(i).name + " at " + camp.CampId + " is inside the camp's reach");
                    Vector3 toEdge = camp.RopeTop - camp.Position; toEdge.y = 0f;
                    Vector3 forward = toEdge.sqrMagnitude > 0.25f ? toEdge.normalized : Vector3.forward, right = Vector3.Cross(Vector3.up, forward);
                    Vector3 tent = camp.Position - forward * 3f + right * 3.2f, windbreak = camp.Position - forward * 2.6f - right * 0.8f;
                    Vector3 p = root.GetChild(i).position;
                    Assert.That(new Vector2(p.x - tent.x, p.z - tent.z).magnitude, Is.GreaterThan(2.6f), root.GetChild(i).name + " clips the tent at " + camp.CampId);
                    Assert.That(new Vector2(p.x - windbreak.x, p.z - windbreak.z).magnitude, Is.GreaterThan(1.6f), root.GetChild(i).name + " clips the windbreak at " + camp.CampId);
                }
            }
            Assert.That(checkedNodes, Is.GreaterThan(0), "camp nodes found");
        }

        /// <summary>Standing still in a menu starts the 11 s idle fidget; walking must hand back to the locomotion cycle at once.</summary>
        [UnityTest]
        public IEnumerator WalkingCutsTheIdleFidget()
        {
            overridden = true; oldMode = InputSystem.settings.updateMode; oldBackground = InputSystem.settings.backgroundBehavior; oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(keyboard);
            yield return StartAtTutorialCamp();
            PlayerAnimatorDriver driver = Object.FindAnyObjectByType<PlayerAnimatorDriver>();
            Animator animator = (Animator)typeof(PlayerAnimatorDriver).GetField("animator", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(driver);
            FieldInfo oneShot = typeof(PlayerAnimatorDriver).GetField("oneShot", BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo play = typeof(PlayerAnimatorDriver).GetMethod("Play", BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(int), typeof(float) }, null);
            int fidget = Animator.StringToHash("IdleFidget"), locomotion = Animator.StringToHash("Locomotion");
            play.Invoke(driver, new object[] { fidget, 11.25f });
            for (int i = 0; i < 20; i++) yield return null;
            Assert.That((int)oneShot.GetValue(driver), Is.EqualTo(fidget), "fidget playing");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W)); InputSystem.Update();
            float end = Time.time + 0.6f; while (Time.time < end) { InputSystem.Update(); yield return null; }
            bool walking = animator.GetCurrentAnimatorStateInfo(0).shortNameHash == locomotion || animator.GetNextAnimatorStateInfo(0).shortNameHash == locomotion;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
            Assert.That(movement.MotionVelocity.magnitude, Is.GreaterThan(0.5f), "the explorer walked");
            Assert.That((int)oneShot.GetValue(driver), Is.Not.EqualTo(fidget), "walking ends the fidget");
            Assert.That(walking, Is.True, "the walk cycle plays while moving");
        }
    }
}
