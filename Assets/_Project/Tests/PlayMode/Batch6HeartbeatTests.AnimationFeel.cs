using System.Collections;
using Abyss.Core;
using Abyss.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
namespace Abyss.Tests
{
    public sealed partial class Batch6HeartbeatTests
    {
        private static Transform Bone(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        /// <summary>Holding the real aim button raises the crossbow through the upper-body layer (weight, state and the
        /// right hand actually lifted to the shoulder) and releasing plays the fire kick, then the reload.</summary>
        [UnityTest]
        public IEnumerator CrossbowAimDrivesUpperBodyLayer()
        {
            FaceDummy(5f); yield return Settle();
            SetUpEndgameInput(); feelMouse = InputSystem.AddDevice<Mouse>(); InputSystem.EnableDevice(feelMouse);
            try
            {
                Assert.That(Pack.SelectWeapon(Pack.Find(Pack.ResolveItem("bow"))), Is.True);
                Animator animator = movement.transform.Find("ExplorerSkinned").GetComponent<Animator>();
                Transform hand = Bone(animator.transform, "RightHand"); animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // batchmode never renders
                float end = Time.realtimeSinceStartup + 1f;
                while (Time.realtimeSinceStartup < end) { InputSystem.Update(); yield return null; }
                float idleHand = hand.position.y - movement.transform.position.y;
                InputSystem.QueueStateEvent(feelMouse, new MouseState().WithButton(MouseButton.Right)); InputSystem.Update(); yield return null;
                end = Time.realtimeSinceStartup + 0.8f;
                while (Time.realtimeSinceStartup < end) { InputSystem.Update(); yield return null; }
                float weight = animator.GetLayerWeight(PlayerAnimatorDriver.UpperLayer);
                AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(PlayerAnimatorDriver.UpperLayer);
                float aimHand = hand.position.y - movement.transform.position.y;
                Debug.Log("[AimDiag] layers=" + animator.layerCount + " weight=" + weight + " aimState=" + state.IsName("CrossbowAim") + " idleHand=" + idleHand + " aimHand=" + aimHand);
                Assert.That(animator.layerCount, Is.GreaterThan(PlayerAnimatorDriver.UpperLayer));
                Assert.That(weight, Is.GreaterThan(0.9f));
                Assert.That(state.IsName("CrossbowAim"), Is.True);
                Assert.That(aimHand, Is.GreaterThan(idleHand + 0.12f), "right hand must rise to the shoulder");
                InputSystem.QueueStateEvent(feelMouse, new MouseState()); InputSystem.Update(); yield return null; yield return null;
                AnimatorStateInfo fire = animator.GetCurrentAnimatorStateInfo(PlayerAnimatorDriver.UpperLayer);
                AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(PlayerAnimatorDriver.UpperLayer);
                Assert.That(fire.IsName("CrossbowFire") || next.IsName("CrossbowFire"), Is.True, "fire kick plays on release");
                end = Time.realtimeSinceStartup + 3f; bool reloaded = false;
                while (Time.realtimeSinceStartup < end && !reloaded)
                {
                    InputSystem.Update(); yield return null;
                    reloaded = animator.GetCurrentAnimatorStateInfo(PlayerAnimatorDriver.UpperLayer).IsName("CrossbowReload");
                }
                Assert.That(reloaded, Is.True, "reload plays after the kick");
            }
            finally { if (feelMouse != null) InputSystem.RemoveDevice(feelMouse); feelMouse = null; movement.enabled = false; }
        }

        /// <summary>Running dry on foot roots the explorer in the hands-on-knees breathing loop (no roll, attack or jump)
        /// until the configured fraction of stamina regenerates.</summary>
        [UnityTest]
        public IEnumerator ExhaustionRootsExplorerCatchingBreath()
        {
            FaceDummy(5f); yield return Settle();
            StaminaComponent stamina = movement.GetComponent<StaminaComponent>(); GameBalanceSO balance = GameBootstrap.Instance.Balance;
            Animator animator = movement.transform.Find("ExplorerSkinned").GetComponent<Animator>(); animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            stamina.SetCurrent(0f); yield return null; yield return null;
            Assert.That(movement.IsExhausted, Is.True);
            Assert.That(movement.TryDodge(Vector3.forward), Is.False);
            Assert.That(movement.GetComponent<PlayerCombatController>().CanAttack, Is.False);
            float end = Time.realtimeSinceStartup + 2f; bool breathing = false;
            while (!breathing && Time.realtimeSinceStartup < end) { yield return null; breathing = animator.GetCurrentAnimatorStateInfo(0).IsName("CatchBreath"); }
            Assert.That(breathing, Is.True, "hands-on-knees breathing loop");
            stamina.SetCurrent(stamina.Maximum * (balance.ExhaustRecoverFraction + 0.05f)); yield return null; yield return null;
            Assert.That(movement.IsExhausted, Is.False);
            movement.enabled = false;
        }

        /// <summary>Walking ramps speed up instead of snapping to it, and the locomotion cycle emits foot plants.</summary>
        [UnityTest]
        public IEnumerator WalkingAcceleratesAndPlantsFeet()
        {
            FaceDummy(9f); yield return Settle(); SetUpEndgameInput();
            movement.transform.Find("ExplorerSkinned").GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            int steps = 0; System.Action<Vector3, float> onStep = (p, i) => steps++;
            GameBootstrap.Instance.Events.Footstep += onStep;
            try
            {
                Keys(UnityEngine.InputSystem.Key.S); yield return null; yield return null;
                float early = movement.PlanarVelocity.magnitude;
                Assert.That(early, Is.GreaterThan(0f)); Assert.That(early, Is.LessThan(GameBootstrap.Instance.Balance.WalkSpeed * 0.95f), "speed builds up");
                float end = Time.realtimeSinceStartup + 2f, peak = 0f; // peak: the hub may put a wall behind the explorer
                while (Time.realtimeSinceStartup < end) { Keys(UnityEngine.InputSystem.Key.S); yield return null; peak = Mathf.Max(peak, movement.PlanarVelocity.magnitude); }
                Assert.That(peak, Is.GreaterThan(GameBootstrap.Instance.Balance.WalkSpeed * 0.8f));
                Assert.That(steps, Is.GreaterThanOrEqualTo(2), "foot plants from the walk cycle");
                Keys();
            }
            finally { GameBootstrap.Instance.Events.Footstep -= onStep; movement.enabled = false; }
        }
    }
}
