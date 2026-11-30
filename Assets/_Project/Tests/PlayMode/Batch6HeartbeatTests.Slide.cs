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
        /// <summary>Falling into a snow drift or through a canopy reacts (event), and the drift takes most of the damage away.</summary>
        [UnityTest, Timeout(120000)]
        public IEnumerator SoftLandingsAbsorbTheFall()
        {
            GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            GameEvents events = GameBootstrap.Instance.Events; VitalsComponent vitals = movement.GetComponent<VitalsComponent>();
            int snowHits = 0, leafHits = 0;
            System.Action<Vector3, CushionKind, float> onCushion = (p, kind, strength) => { if (kind == CushionKind.SnowDrift) snowHits++; else leafHits++; };
            events.CushionImpact += onCushion;
            try
            {
                Vector3 ground = new Vector3(400f, 0f, 0f);
                platform.layer = Constants.GroundLayer; platform.transform.position = ground + Vector3.down * 0.25f; platform.transform.localScale = new Vector3(60f, 0.5f, 60f);
                Physics.SyncTransforms();
                float height = GameBootstrap.Instance.Balance.SafeFallHeight + (GameBootstrap.Instance.Balance.LethalFallHeight - GameBootstrap.Instance.Balance.SafeFallHeight) * 0.5f;
                IEnumerator Drop(Vector3 at)
                {
                    vitals.SetStat("health", GameBootstrap.Instance.Balance.MaxHealth);
                    Teleport(at + Vector3.up * height); movement.enabled = true;
                    float end = Time.realtimeSinceStartup + 8f; yield return null;
                    while (movement.Mode != TraversalMode.Grounded && Time.realtimeSinceStartup < end) yield return null;
                    yield return null;
                    Assert.That(movement.Mode, Is.EqualTo(TraversalMode.Grounded));
                }
                yield return Drop(ground + Vector3.left * 20f);
                float hard = GameBootstrap.Instance.Balance.MaxHealth - vitals.Health;
                Assert.That(hard, Is.GreaterThan(1f), "a bare fall hurts");
                GameObject drift = new GameObject("TestDrift"); drift.transform.position = ground;
                SphereCollider driftBody = drift.AddComponent<SphereCollider>(); driftBody.isTrigger = true; driftBody.radius = 3f; drift.layer = Constants.SoftLandingLayer;
                drift.AddComponent<SoftCushion>().Configure(CushionKind.SnowDrift, driftBody); drift.SetActive(false); drift.SetActive(true);
                Physics.SyncTransforms();
                yield return Drop(ground);
                float soft = GameBootstrap.Instance.Balance.MaxHealth - vitals.Health;
                Assert.That(snowHits, Is.EqualTo(1), "the drift reacts");
                Assert.That(soft, Is.LessThan(hard * 0.6f), "the drift absorbs the fall");
                Object.Destroy(drift); yield return null;
                GameObject canopy = new GameObject("TestCanopy"); canopy.transform.position = ground + Vector3.right * 20f + Vector3.up * 8f;
                SphereCollider crown = canopy.AddComponent<SphereCollider>(); crown.isTrigger = true; crown.radius = 4f; canopy.layer = Constants.SoftLandingLayer;
                canopy.AddComponent<SoftCushion>().Configure(CushionKind.Canopy, crown); canopy.SetActive(false); canopy.SetActive(true);
                Physics.SyncTransforms();
                yield return Drop(ground + Vector3.right * 20f);
                float leafy = GameBootstrap.Instance.Balance.MaxHealth - vitals.Health;
                Assert.That(leafHits, Is.EqualTo(1), "the canopy reacts");
                Assert.That(leafy, Is.LessThan(hard), "the canopy softens the fall");
                Assert.That(leafy, Is.GreaterThan(soft), "a canopy helps less than deep snow");
                Object.Destroy(canopy);
            }
            finally { events.CushionImpact -= onCushion; Object.Destroy(platform); movement.enabled = false; }
        }

        /// <summary>Standing on a 55 deg slope slides the explorer down (Sliding mode, no fall/land flicker, no fall damage)
        /// and the slide ends on the flat ground below with the explorer back on foot.</summary>
        [UnityTest]
        public IEnumerator SteepSlopeSlidesInsteadOfFalling()
        {
            GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube), ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            GameEvents events = GameBootstrap.Instance.Events;
            int slides = 0, airborneAfterSlide = 0; bool slid = false;
            System.Action<TraversalMode> onMode = m =>
            {
                if (m == TraversalMode.Sliding) { slides++; slid = true; }
                else if (m == TraversalMode.Airborne && slid) airborneAfterSlide++;
            };
            events.TraversalChanged += onMode;
            try
            {
                // an empty spot far from the hub: flat platform with a 55 deg ramp rising toward -x
                Vector3 foot = new Vector3(400f, 0f, 0f);
                platform.layer = ramp.layer = Constants.GroundLayer;
                platform.transform.position = foot + Vector3.down * 0.25f; platform.transform.localScale = new Vector3(40f, 0.5f, 40f);
                float a = 55f * Mathf.Deg2Rad;
                Vector3 up = new Vector3(-Mathf.Cos(a), Mathf.Sin(a), 0f), normal = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f);
                ramp.transform.SetPositionAndRotation(foot + up * 8f - normal * 0.25f, Quaternion.LookRotation(Vector3.Cross(up, normal), normal));
                ramp.transform.localScale = new Vector3(16f, 0.5f, 6f);
                Physics.SyncTransforms();
                Teleport(foot + up * 10f + normal * 0.6f); movement.enabled = true;
                VitalsComponent vitals = movement.GetComponent<VitalsComponent>();
                float health = vitals.Health;
                float end = Time.realtimeSinceStartup + 3f;
                while (!slid && Time.realtimeSinceStartup < end) yield return null;
                Assert.That(slid, Is.True, "steep ground starts a slide");
                Assert.That(movement.IsSliding, Is.True);
                end = Time.realtimeSinceStartup + 6f;
                while (movement.Mode != TraversalMode.Grounded && Time.realtimeSinceStartup < end) yield return null;
                Assert.That(movement.Mode, Is.EqualTo(TraversalMode.Grounded), "the slide runs out onto the flat ground");
                Assert.That(movement.transform.position.x, Is.GreaterThan(foot.x - 1f), "slid all the way down the ramp");
                Assert.That(airborneAfterSlide, Is.LessThanOrEqualTo(1), "no fall/land flicker while sliding");
                Assert.That(slides, Is.LessThanOrEqualTo(2));
                Assert.That(vitals.Health, Is.EqualTo(health).Within(0.01f), "a controlled slide does not hurt");
            }
            finally
            {
                events.TraversalChanged -= onMode;
                Object.Destroy(ramp); Object.Destroy(platform); movement.enabled = false;
            }
        }
    }
}
