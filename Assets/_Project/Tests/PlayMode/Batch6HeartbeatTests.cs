using System;
using System.Collections;
using Abyss.Core;
using Abyss.EditorTools;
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
    /// <summary>Endgame contracts exercised against the generated cumulative scene.</summary>
    public sealed partial class Batch6HeartbeatTests
    {
        private Scene original, scene;
        private AbyssLayerManager world;
        private HeartbeatPulseManager pulse;
        private VibrationEmitter emitter;
        private PlayerStatsModifier stats;
        private ThirdPersonClimbController movement;
        private GameStateManager flow;
        private float capture;
        /// <summary>Loads an isolated endgame expedition and waits for its collision.</summary>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f; original = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync(BatchSceneBuilder.Batch6ScenePath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch6ScenePath);
            flow = Object.FindAnyObjectByType<GameStateManager>(); flow.BeginPlaying();
            movement = Object.FindAnyObjectByType<ThirdPersonClimbController>(); movement.enabled = false;
            pulse = Object.FindAnyObjectByType<HeartbeatPulseManager>(); emitter = movement.GetComponent<VibrationEmitter>(); stats = movement.GetComponent<PlayerStatsModifier>();
            world = Object.FindAnyObjectByType<AbyssLayerManager>();
            Object.FindAnyObjectByType<ExpeditionController>().SetSavePath(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../ExpeditionTestSaves/" + Guid.NewGuid().ToString("N") + "/save.json")));
            yield return Ready();
        }
        /// <summary>Releases the expedition and its additive terrain.</summary>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            RestoreEndgameInput(); Time.timeScale = 1f; Time.captureDeltaTime = capture;
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            float end = Time.realtimeSinceStartup + 15f;
            while (HasSegments() && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(HasSegments(), Is.False);
        }
        private static bool HasSegments()
        { for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).path.StartsWith(BatchSceneBuilder.WorldSegmentsPath, StringComparison.Ordinal)) return true; return false; }
        private IEnumerator Ready()
        { float end = Time.realtimeSinceStartup + 15f; while (!world.IsReady && Time.realtimeSinceStartup < end) yield return null; Assert.That(world.IsReady, Is.True); }
        private void Teleport(Vector3 position)
        { CharacterController c = movement.GetComponent<CharacterController>(); c.enabled = false; movement.transform.position = position; c.enabled = true; GameBootstrap.Instance.Events.RaisePlayerTeleported(position); world.Refresh(); }
        /// <summary>Only Layer 6 pulses, and leaving the biome clears amplification.</summary>
        [Test]
        public void PulseTransitionsAreSharedAndDepthGated()
        {
            Assert.That(pulse.Active, Is.False); int transitions = 0;
            Action<bool> handler = _ => transitions++; GameBootstrap.Instance.Events.HeartbeatPulse += handler;
            try
            {
                GameBootstrap.Instance.Events.RaiseLayerChanged(new LayerSnapshot(6, "layer.heartbeat", 2500f));
                Assert.That(pulse.Active && pulse.IsBeating, Is.True);
                pulse.Simulate(GameBootstrap.Instance.Balance.HeartbeatPeriod * 0.5f); Assert.That(pulse.IsBeating, Is.False);
                pulse.Simulate(GameBootstrap.Instance.Balance.HeartbeatPeriod * 0.5f); Assert.That(pulse.IsBeating, Is.True);
                GameBootstrap.Instance.Events.RaiseLayerChanged(new LayerSnapshot(0, "layer.hub", 0f));
                Assert.That(pulse.Active || pulse.IsBeating, Is.False); Assert.That(transitions, Is.EqualTo(4));
            }
            finally { GameBootstrap.Instance.Events.HeartbeatPulse -= handler; }
        }
        /// <summary>Peak amplifies all sources threefold; Muffled Step applies only to traversal.</summary>
        [Test]
        public void NoiseUsesSpecificSkillEquipmentAndPeakMultipliers()
        {
            stats.SetSkills(new PlayerStatsModifier.Contribution { traversalVibrationReduction = 0.4f });
            stats.SetEquipment(new PlayerStatsModifier.Contribution { vibrationReduction = 0.5f }, 0f);
            Assert.That(emitter.CalculateIntensity(20f, true), Is.EqualTo(6f).Within(0.001f));
            Assert.That(emitter.CalculateIntensity(20f, false), Is.EqualTo(10f).Within(0.001f));
            GameBootstrap.Instance.Events.RaiseLayerChanged(new LayerSnapshot(6, "layer.heartbeat", 2500f));
            Assert.That(emitter.CalculateIntensity(20f, true), Is.EqualTo(18f).Within(0.001f));
            Assert.That(emitter.CalculateIntensity(20f, false), Is.EqualTo(30f).Within(0.001f));
        }
        /// <summary>Noise is suppressed by pause, UI and death; teleporting never synthesizes footsteps.</summary>
        [UnityTest]
        public IEnumerator MenusPauseAndTeleportRemainSilent()
        {
            int count = 0; Action<Vector3, float> handler = (p, r) => count++; emitter.OnVibrationEmitted += handler;
            try
            {
                emitter.Emit(movement.transform.position, 10f, false); Assert.That(count, Is.EqualTo(1));
                GameBootstrap.Instance.Events.RaiseInputModeChanged(true); emitter.Emit(Vector3.zero, 10f, false); Assert.That(count, Is.EqualTo(1));
                GameBootstrap.Instance.Events.RaiseInputModeChanged(false); GameBootstrap.Instance.Events.RaiseLayerChanged(new LayerSnapshot(6, "layer.heartbeat", 2500f)); pulse.Simulate(0.2f); Time.timeScale = 0f; float phase = pulse.Phase; yield return null; emitter.Emit(Vector3.zero, 10f, false); Assert.That(count, Is.EqualTo(1)); Assert.That(pulse.Phase, Is.EqualTo(phase));
                Time.timeScale = 1f; Teleport(new Vector3(0f, -2424f, 10f)); yield return Ready(); yield return null; Assert.That(count, Is.EqualTo(1));
            }
            finally { emitter.OnVibrationEmitted -= handler; }
        }
        /// <summary>Cardiac Synchrony exposes the pulse only in Layer 6 and hides with menus.</summary>
        [Test]
        public void HeartbeatRingRequiresTheSkill()
        {
            HeartbeatHUD hud = Object.FindAnyObjectByType<HeartbeatHUD>();
            GameBootstrap.Instance.Events.RaiseLayerChanged(new LayerSnapshot(6, "layer.heartbeat", 2500f));
            Assert.That(hud.Visible, Is.False); stats.SetSkills(new PlayerStatsModifier.Contribution { cardiacSynchrony = true }); Assert.That(hud.Visible, Is.True);
            GameBootstrap.Instance.Events.RaiseInputModeChanged(true); Assert.That(hud.Visible, Is.False);
        }
    }
}
