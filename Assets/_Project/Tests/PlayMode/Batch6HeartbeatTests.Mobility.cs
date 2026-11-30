using System.Collections;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    public sealed partial class Batch6HeartbeatTests
    {
        private IEnumerator Settle()
        {
            movement.enabled = true;
            float end = Time.realtimeSinceStartup + 5f;
            while (movement.Mode != TraversalMode.Grounded && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(movement.Mode, Is.EqualTo(TraversalMode.Grounded));
        }

        /// <summary>A roll spends stamina, covers its distance, is invulnerable early (hit negated, evade raised, slow motion
        /// restored afterwards) and vulnerable again after the window.</summary>
        [UnityTest]
        public IEnumerator DodgeRollMovesAndGrantsInvulnerability()
        {
            FaceDummy(4f); yield return Settle();
            GameBalanceSO balance = GameBootstrap.Instance.Balance; StaminaComponent stamina = movement.GetComponent<StaminaComponent>();
            VitalsComponent vitals = movement.GetComponent<VitalsComponent>(); GameEvents events = GameBootstrap.Instance.Events;
            int evaded = 0; System.Action<Vector3> onEvade = o => evaded++; events.DodgeEvaded += onEvade;
            try
            {
                Vector3 start = movement.transform.position; float before = stamina.Current;
                Assert.That(movement.TryDodge(Vector3.back), Is.True);
                Assert.That(stamina.Current, Is.EqualTo(before - balance.DodgeCost).Within(0.01f));
                Assert.That(movement.TryDodge(Vector3.back), Is.False, "no roll while rolling");
                float end = Time.realtimeSinceStartup + 3f;
                while (!movement.IsInvulnerable && Time.realtimeSinceStartup < end) yield return null;
                Assert.That(movement.IsInvulnerable, Is.True);
                float health = vitals.Health;
                Assert.That(vitals.ApplyPhysicalDamage(20f, movement.transform.position + Vector3.forward), Is.EqualTo(0f));
                Assert.That(vitals.Health, Is.EqualTo(health)); Assert.That(evaded, Is.EqualTo(1));
                end = Time.realtimeSinceStartup + 3f;
                while (movement.IsDodging && Time.realtimeSinceStartup < end) yield return null;
                Assert.That(movement.IsDodging, Is.False);
                Vector3 moved = movement.transform.position - start; moved.y = 0f;
                Assert.That(moved.magnitude, Is.GreaterThan(balance.DodgeDistance * 0.7f)); Assert.That(moved.z, Is.LessThan(0f));
                Assert.That(movement.IsInvulnerable, Is.False);
                Assert.That(vitals.ApplyPhysicalDamage(5f), Is.GreaterThan(0f), "vulnerable after the roll");
                yield return WaitForTimeScale();
            }
            finally { events.DodgeEvaded -= onEvade; }
        }

        /// <summary>Shift on a wall launches the climber along the wall by the dash distance and spends stamina.</summary>
        [UnityTest]
        public IEnumerator ClimbDashLaunchesUpTheWall()
        {
            FaceDummy(7f); yield return Settle();
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.layer = Constants.ClimbableLayer;
            try
            {
                GameBalanceSO balance = GameBootstrap.Instance.Balance; StaminaComponent stamina = movement.GetComponent<StaminaComponent>();
                movement.transform.rotation = Quaternion.LookRotation(Vector3.left);
                wall.transform.position = movement.transform.position + Vector3.left * 0.75f + Vector3.up * 4f; wall.transform.localScale = new Vector3(0.4f, 10f, 4f);
                Physics.SyncTransforms(); yield return null;
                Assert.That(movement.TryGrabWall(), Is.True); yield return null;
                float y = movement.transform.position.y, before = stamina.Current;
                Assert.That(movement.TryClimbDash(Vector2.up), Is.True);
                Assert.That(stamina.Current, Is.LessThan(before - balance.ClimbDashCost * 0.5f));
                float end = Time.realtimeSinceStartup + 3f;
                while (movement.IsClimbDashing && Time.realtimeSinceStartup < end) yield return null;
                Assert.That(movement.Mode, Is.EqualTo(TraversalMode.Climbing));
                Assert.That(movement.transform.position.y - y, Is.GreaterThan(balance.ClimbDashDistance * 0.7f));
                Assert.That(movement.TryClimbDash(Vector2.up), Is.False, "re-grip lockout");
            }
            finally { Object.Destroy(wall); movement.enabled = false; }
        }
    }
}
