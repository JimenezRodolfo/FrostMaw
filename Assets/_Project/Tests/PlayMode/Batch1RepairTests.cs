using System.Collections;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Abyss.Tests
{
    /// <summary>Regression tests for actual console editing, visible health and anchored wall transitions.</summary>
    public sealed class Batch1RepairTests
    {
        private GameObject rig, geometry;
        private Keyboard keyboard;
        private ThirdPersonClimbController player;
        private CharacterController capsule;
        private FallDamageHandler health;
        private InputSettings.UpdateMode previousUpdate;
        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditor;
        private float previousCapture;
        /// <summary>Creates a deterministic player and physical test floor.</summary>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousCapture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            previousUpdate = InputSystem.settings.updateMode; previousBackground = InputSystem.settings.backgroundBehavior;
            previousEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(keyboard);
            geometry = new GameObject("RepairTestGeometry");
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.SetParent(geometry.transform, false);
            floor.layer = Constants.GroundLayer; floor.transform.position = Vector3.down * 0.5f; floor.transform.localScale = new Vector3(100f, 1f, 100f);
            rig = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BatchSceneBuilder.PlayerPrefabPath));
            player = rig.GetComponentInChildren<ThirdPersonClimbController>(); capsule = player.GetComponent<CharacterController>();
            health = player.GetComponent<FallDamageHandler>();
            for (int frame = 0; frame < 20; frame++) yield return null;
        }
        /// <summary>Restores input and timing even when a regression assertion fails.</summary>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.updateMode = previousUpdate; InputSystem.settings.backgroundBehavior = previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditor; Time.captureDeltaTime = previousCapture;
            if (rig != null) Object.Destroy(rig); if (geometry != null) Object.Destroy(geometry);
            yield return null;
        }
        private void Press(params Key[] keys) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); InputSystem.Update(); }
        private void Teleport(Vector3 position)
        {
            capsule.enabled = false; player.transform.SetPositionAndRotation(position, Quaternion.identity); capsule.enabled = true;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(position); Physics.SyncTransforms();
        }
        /// <summary>Exercises F1, native TMP text editing, Return submission, close and reopen.</summary>
        [UnityTest]
        public IEnumerator ConsoleAcceptsTypedCommandsAndRefocusesOnReopen()
        {
            UIScreen screen = rig.GetComponentInChildren<UIScreen>(); TMP_InputField field = rig.GetComponentInChildren<TMP_InputField>();
            Press(Key.F1); yield return null; Press(); yield return null; yield return null;
            Assert.That(screen.IsOpen, Is.True); Assert.That(field.isFocused, Is.True);
            const string command = "set health 42";
            for (int i = 0; i < command.Length; i++) field.ProcessEvent(new Event { type = EventType.KeyDown, character = command[i] });
            Assert.That(field.text, Is.EqualTo(command));
            Press(Key.Enter); yield return null; Press(); yield return null;
            Assert.That(health.Health, Is.EqualTo(42f));
            TMP_Text label = rig.transform.Find("HUD/SafeArea/HealthBar/HealthValue").GetComponent<TMP_Text>();
            Assert.That(label.text, Does.Contain("42"));
            Press(Key.F1); yield return null; Press(); yield return null;
            Assert.That(screen.IsOpen, Is.False);
            Press(Key.F1); yield return null; Press(); yield return null; yield return null;
            Assert.That(screen.IsOpen, Is.True); Assert.That(field.isFocused, Is.True);
        }
        /// <summary>Verifies physical lethal landing, visible zero health, action blocking and revival.</summary>
        [UnityTest]
        public IEnumerator LandingUpdatesHealthHudAndBlocksMovementUntilRestored()
        {
            Teleport(new Vector3(0f, 40f, 10f));
            for (int frame = 0; frame < 300 && health.Health > 0f; frame++) yield return null;
            Assert.That(health.Health, Is.Zero);
            TMP_Text label = rig.transform.Find("HUD/SafeArea/HealthBar/HealthValue").GetComponent<TMP_Text>();
            Assert.That(label.text, Does.Contain("0 / 100"));
            Vector3 position = player.transform.position; Press(Key.W);
            for (int frame = 0; frame < 12; frame++) yield return null;
            Assert.That(player.transform.position.z, Is.EqualTo(position.z).Within(0.001f));
            rig.GetComponent<DebugCheatConsole>().Submit("set health 100");
            for (int frame = 0; frame < 12; frame++) yield return null;
            Assert.That(health.Health, Is.EqualTo(100f)); Assert.That(player.transform.position.z, Is.Not.EqualTo(position.z));
            Press();
        }
        /// <summary>Checks retained rest during held input and direct climbing in all four fresh directions.</summary>
        [UnityTest]
        public IEnumerator PitonResumesClimbingWithoutReleaseAndRetainsRestAtZeroStamina()
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.SetParent(geometry.transform, true);
            wall.layer = Constants.ClimbableLayer; wall.transform.position = new Vector3(0f, 10f, 1f); wall.transform.localScale = new Vector3(30f, 20f, 2f);
            Teleport(new Vector3(0f, 3f, -0.6f));
            for (int frame = 0; frame < 25; frame++) yield return null;
            Press(Key.W); Assert.That(player.TryGrabWall(), Is.True);
            Assert.That(player.GetComponent<PitonPlacer>().TryPlace(), Is.True);
            for (int frame = 0; frame < 3; frame++) yield return null;
            Assert.That(player.Mode, Is.EqualTo(TraversalMode.Anchored)); Press(); yield return null;
            Key[] directions = { Key.W, Key.D, Key.S, Key.A };
            for (int i = 0; i < directions.Length; i++)
            {
                player.RestAt(player.transform.position); Vector3 before = player.transform.position;
                Press(directions[i]); for (int frame = 0; frame < 3; frame++) yield return null;
                Assert.That(player.Mode, Is.EqualTo(TraversalMode.Climbing), directions[i].ToString());
                Assert.That((player.transform.position - before).sqrMagnitude, Is.GreaterThan(0f)); Press(); yield return null;
            }
            player.RestAt(player.transform.position); player.GetComponent<StaminaComponent>().SetCurrent(0f);
            Press(Key.D); yield return null;
            Assert.That(player.Mode, Is.EqualTo(TraversalMode.Anchored)); Press();
        }
    }
}


