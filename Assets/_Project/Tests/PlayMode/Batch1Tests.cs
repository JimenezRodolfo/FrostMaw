using System.Collections;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Abyss.Tests
{
    /// <summary>Integrated coverage of the generated traversal rig, resources and physical supports.</summary>
    public sealed class Batch1Tests
    {
        [Test]
        public void PlayerPrefabContainsEveryRequiredSystem()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BatchSceneBuilder.PlayerPrefabPath);
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponentsInChildren<CharacterController>(true).Length, Is.EqualTo(1));
            Assert.That(prefab.GetComponentInChildren<StaminaComponent>(true), Is.Not.Null);
            Assert.That(prefab.GetComponentInChildren<ThirdPersonClimbController>(true), Is.Not.Null);
            Assert.That(prefab.GetComponentInChildren<FallDamageHandler>(true), Is.Not.Null);
            Assert.That(prefab.GetComponentInChildren<PitonPlacer>(true), Is.Not.Null);
            Assert.That(prefab.GetComponentInChildren<CameraRig>(true), Is.Not.Null);
            Assert.That(prefab.GetComponentInChildren<HUDController>(true), Is.Not.Null);
        }
        [UnityTest]
        public IEnumerator TraversalRigRunsMovementResourcesWallsAnchorsAndRopes()
        {
            float previousCaptureDelta = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.layer = Constants.GroundLayer; ground.transform.position = Vector3.down * 0.5f;
            ground.transform.localScale = new Vector3(100f, 1f, 100f);
            GameObject rig = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BatchSceneBuilder.PlayerPrefabPath));
            ThirdPersonClimbController player = rig.GetComponentInChildren<ThirdPersonClimbController>();
            CharacterController capsule = player.GetComponent<CharacterController>();
            StaminaComponent stamina = player.GetComponent<StaminaComponent>();
            GameBalanceSO balance = GameBootstrap.Instance.Balance;
            UIManager ui = rig.GetComponent<UIManager>();
            InputSettings.EditorInputBehaviorInPlayMode previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSettings.BackgroundBehavior previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSettings.UpdateMode previousUpdate = InputSystem.settings.updateMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.EnableDevice(keyboard);
            Assert.That(keyboard, Is.Not.Null);
            yield return new WaitForSeconds(0.2f);
            Assert.That(player.Mode, Is.EqualTo(TraversalMode.Grounded));
            stamina.SetContinuousDrain(0f, true); stamina.SetCurrent(100f);
            Assert.That(stamina.TrySpend(20f), Is.True);
            stamina.Simulate(1f); Assert.That(stamina.Current, Is.EqualTo(80f).Within(0.001f));
            stamina.Simulate(1f); Assert.That(stamina.Current, Is.EqualTo(87.5f).Within(0.001f));
            Assert.That(stamina.TrySpend(200f), Is.False);
            Assert.That(stamina.TrySpend(-1f), Is.False);
            stamina.SetCurrent(100f);
            InputActionAsset playerActions = new SerializedObject(player).FindProperty("actions").objectReferenceValue as InputActionAsset;
            Assert.That(player.enabled, Is.True, "Locomotion must be enabled.");
            Assert.That(playerActions.FindAction("Gameplay/Move").enabled, Is.True, "Gameplay Move must be enabled.");
            float startZ = player.transform.position.z;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W)); InputSystem.Update();
            yield return new WaitForSeconds(0.2f);
            Assert.That(keyboard.wKey.isPressed, Is.True, "Injected W must be held.");
            Assert.That(playerActions.FindAction("Gameplay/Move").ReadValue<Vector2>().y, Is.GreaterThan(0f), "Move must read injected keyboard input.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update(); yield return null;
            Assert.That(player.transform.position.z, Is.LessThan(startZ - 0.3f));
            UIScreen screen = rig.GetComponentInChildren<UIScreen>(); ui.Push(screen);
            startZ = player.transform.position.z;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W)); InputSystem.Update();
            yield return new WaitForSeconds(0.15f);
            Assert.That(player.transform.position.z, Is.EqualTo(startZ).Within(0.01f));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update(); ui.CloseAll(); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftCtrl)); InputSystem.Update(); yield return new WaitForSeconds(0.1f);
            Assert.That(player.IsCrouched, Is.True);
            Assert.That(capsule.height, Is.EqualTo(balance.CrouchedHeight));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update(); yield return null;
            Assert.That(player.IsCrouched, Is.False);
            Vector3 wallFeet = new Vector3(0f, 0.1f, 10f);
            capsule.enabled = false; player.transform.SetPositionAndRotation(wallFeet, Quaternion.identity); capsule.enabled = true;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(wallFeet);
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = Constants.ClimbableLayer;
            wall.transform.position = new Vector3(0f, 5f, 10.75f); wall.transform.localScale = new Vector3(10f, 10f, 0.2f);
            Physics.SyncTransforms(); yield return new WaitForSeconds(balance.RegrabDelay + 0.1f);
            stamina.SetCurrent(100f);
            Assert.That(player.TryGrabWall(), Is.True);
            Assert.That(player.Mode, Is.EqualTo(TraversalMode.Climbing));
            float beforeDrain = stamina.Current; yield return new WaitForSeconds(0.2f);
            Assert.That(stamina.Current, Is.LessThan(beforeDrain));
            PitonPlacer pitons = player.GetComponent<PitonPlacer>();
            Assert.That(pitons.TryPlace(), Is.True);
            Assert.That(pitons.Count, Is.EqualTo(balance.StarterPitons - 1));
            Assert.That(player.Mode, Is.EqualTo(TraversalMode.Anchored));
            Assert.That(pitons.TryPlace(), Is.False);
            stamina.SetCurrent(10f); stamina.SetContinuousDrain(0f, true); stamina.Simulate(balance.RegenDelay + 1f);
            Assert.That(stamina.Current, Is.GreaterThan(10f));
            player.ReleaseWall(); yield return new WaitForSeconds(balance.RegrabDelay + 0.1f);
            stamina.SetCurrent(100f); Assert.That(player.TryGrabWall(), Is.True);
            stamina.SetCurrent(0f); Assert.That(player.Mode, Is.EqualTo(TraversalMode.Airborne));
            stamina.SetCurrent(100f);
            wall.transform.position = new Vector3(0f, 0.8f, 11.65f); wall.transform.localScale = new Vector3(10f, 1.6f, 2f);
            capsule.enabled = false; player.transform.SetPositionAndRotation(wallFeet, Quaternion.identity); capsule.enabled = true;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(wallFeet); Physics.SyncTransforms();
            yield return new WaitForSeconds(balance.RegrabDelay + 0.1f);
            Assert.That(player.TryGrabWall(), Is.True);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W)); InputSystem.Update(); yield return new WaitForSeconds(0.1f);
            Assert.That(player.Mode, Is.EqualTo(TraversalMode.Ledge));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update(); yield return new WaitForSeconds(balance.LedgeDuration + 0.15f);
            for (int frame = 0; frame < 120 && player.Mode != TraversalMode.Grounded; frame++) yield return null;
            Assert.That(player.transform.position.y, Is.GreaterThan(1.5f));
            Assert.That(player.Mode, Is.EqualTo(TraversalMode.Grounded), "Ledge completion feet: " + player.transform.position);
            GameObject ropeObject = new GameObject("TestRope"); FixedRope rope = ropeObject.AddComponent<FixedRope>();
            Vector3 ropeBase = new Vector3(-3f, 0.1f, 10f); rope.Configure(ropeBase + Vector3.up * 6f, ropeBase); rope.Use(player);
            float beforeRope = player.transform.position.y;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W)); InputSystem.Update(); yield return new WaitForSeconds(0.2f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update(); yield return null;
            Assert.That(player.Mode, Is.EqualTo(TraversalMode.Rope));
            Assert.That(player.transform.position.y, Is.GreaterThan(beforeRope));
            FallDamageHandler fall = player.GetComponent<FallDamageHandler>();
            Assert.That(fall.CalculateDamage(balance.SafeFallHeight), Is.Zero);
            Assert.That(fall.CalculateDamage(balance.LethalFallHeight), Is.EqualTo(balance.MaxHealth));
            Assert.That(fall.CalculateDamage((balance.SafeFallHeight + balance.LethalFallHeight) * 0.5f), Is.EqualTo(balance.MaxHealth * 0.5f).Within(0.001f));
            player.ReleaseWall();
            Vector3 drop = new Vector3(-5f, 12f, 10f);
            capsule.enabled = false; player.transform.position = drop; capsule.enabled = true;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(drop);
            yield return new WaitForSeconds(1.4f);
            Assert.That(player.Mode, Is.EqualTo(TraversalMode.Grounded));
            Assert.That(fall.Health, Is.LessThan(balance.MaxHealth));
            Assert.That(GameBootstrap.Instance.Services.TryGet(out DebugCheatState cheats), Is.True);
            cheats.GodMode = true; float beforeGod = fall.Health; fall.ApplyFall(balance.LethalFallHeight);
            Assert.That(fall.Health, Is.EqualTo(beforeGod));
            Time.captureDeltaTime = previousCaptureDelta;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.updateMode = previousUpdate;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            InputSystem.settings.backgroundBehavior = previousBackground;
            Object.Destroy(rig); Object.Destroy(ground); Object.Destroy(wall); Object.Destroy(ropeObject);
            yield return null;
        }
    }
}








