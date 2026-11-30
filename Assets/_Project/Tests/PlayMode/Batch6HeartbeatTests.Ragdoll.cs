using System.Collections;
using Abyss.AI;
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
        /// <summary>A killed creature staggers briefly, then its baked ragdoll takes over the bones and falls under physics.</summary>
        [UnityTest]
        public IEnumerator CreatureGoesLimpWithRagdollOnDeath()
        {
            WildlifeFSM wolf = null;
            foreach (WildlifeFSM fsm in Object.FindObjectsByType<WildlifeFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (fsm.name == "frost_wolf") wolf = fsm;
            Assert.That(wolf, Is.Not.Null);
            RagdollRig ragdoll = wolf.GetComponent<CreatureAnimator>().Ragdoll;
            Assert.That(ragdoll, Is.Not.Null); Assert.That(ragdoll.IsActive, Is.False); Assert.That(ragdoll.Root.isKinematic, Is.True);
            Teleport(wolf.transform.position + Vector3.back * 5f); yield return Ready();
            wolf.SetEncounterActive(true);
            for (int i = 0; i < 3; i++) yield return null;
            Vector3 start = ragdoll.Root.position;
            wolf.ReceiveDamage(10000f, wolf.transform.position + wolf.transform.forward * 2f);
            float end = Time.time + Balance.CreatureRagdollDelay + 1f;
            while (!ragdoll.IsActive && Time.time < end) yield return null;
            Assert.That(ragdoll.IsActive, Is.True);
            Assert.That(ragdoll.GetComponent<Animator>().enabled, Is.False);
            Assert.That(ragdoll.Root.isKinematic, Is.False);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.That(Vector3.Distance(ragdoll.Root.position, start), Is.GreaterThan(0.02f));
        }

        /// <summary>The explorer collapses into a ragdoll on death and the animator takes the body back on respawn.</summary>
        [UnityTest]
        public IEnumerator ExplorerRagdollsOnDeathAndStandsBackUp()
        {
            RagdollRig ragdoll = movement.GetComponent<PlayerAnimatorDriver>().Ragdoll;
            Assert.That(ragdoll, Is.Not.Null); Assert.That(ragdoll.IsActive, Is.False);
            ExpeditionController expedition = Object.FindAnyObjectByType<ExpeditionController>(); expedition.AutomaticRespawn = false;
            Vitals.ApplyPhysicalDamage(100000f, movement.transform.position + movement.transform.forward);
            yield return null;
            Assert.That(Vitals.IsDead, Is.True);
            Assert.That(ragdoll.IsActive, Is.True); Assert.That(ragdoll.Root.isKinematic, Is.False);
            Vector3 start = ragdoll.Root.position;
            for (int i = 0; i < 30; i++) yield return null;
            Assert.That(Vector3.Distance(ragdoll.Root.position, start), Is.GreaterThan(0.02f));
            expedition.RequestRespawn();
            float end = Time.realtimeSinceStartup + 10f;
            while (Vitals.IsDead && Time.realtimeSinceStartup < end) yield return null;
            yield return null;
            Assert.That(Vitals.IsDead, Is.False);
            Assert.That(ragdoll.IsActive, Is.False); Assert.That(ragdoll.Root.isKinematic, Is.True);
            Assert.That(ragdoll.GetComponent<Animator>().enabled, Is.True);
        }

        /// <summary>A colossus notices the explorer, roars, commits a telegraphed slam on the spot it chose and hits only if the
        /// explorer is still inside the ring.</summary>
        [UnityTest]
        public IEnumerator TitanTelegraphsSlamThatCanBeDodged()
        {
            Assert.That(Object.FindObjectsByType<TitanAI>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Is.EqualTo(5));
            TitanAI mammoth = null;
            foreach (TitanAI titan in Object.FindObjectsByType<TitanAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (titan.Definition.ModelId == "frost_mammoth") mammoth = titan;
            Assert.That(mammoth, Is.Not.Null);
            mammoth.enabled = false; // drive the brain deterministically (no Update before the roar is observed)
            Teleport(mammoth.transform.position + mammoth.transform.forward * (mammoth.Definition.Reach - 1f) + Vector3.up * 0.1f); yield return Ready();
            yield return null; yield return null;
            mammoth.SetEncounterActive(true);
            Assert.That(mammoth.EncounterActive, Is.True);
            int roars = 0; System.Action<Vector3> onRoar = _ => roars++; GameBootstrap.Instance.Events.TitanAwakened += onRoar;
            try
            {
                mammoth.Simulate(0.01f); Assert.That(mammoth.State, Is.EqualTo(TitanState.Alert)); Assert.That(roars, Is.EqualTo(1));
                mammoth.Simulate(Balance.TitanAlertSeconds + 0.01f); Assert.That(mammoth.State, Is.EqualTo(TitanState.Chase));
                mammoth.Simulate(0.01f); Assert.That(mammoth.State, Is.EqualTo(TitanState.Windup));
                float health = Vitals.Health;
                mammoth.Simulate(mammoth.Definition.Windup + 0.01f);
                Assert.That(mammoth.State, Is.EqualTo(TitanState.Recover)); Assert.That(Vitals.Health, Is.LessThan(health));
                mammoth.Simulate(mammoth.Definition.Recover + 0.01f); mammoth.Simulate(0.01f);
                Assert.That(mammoth.State, Is.EqualTo(TitanState.Windup));
                Vector3 strike = mammoth.StrikePoint; health = Vitals.Health;
                Teleport(strike + (strike - mammoth.transform.position).normalized * (mammoth.Definition.SlamRadius + 1.5f)); // roll out of the ring
                mammoth.Simulate(mammoth.Definition.Windup + 0.01f);
                Assert.That(mammoth.State, Is.EqualTo(TitanState.Recover)); Assert.That(Vitals.Health, Is.EqualTo(health));
            }
            finally { GameBootstrap.Instance.Events.TitanAwakened -= onRoar; }
        }
    }
}
