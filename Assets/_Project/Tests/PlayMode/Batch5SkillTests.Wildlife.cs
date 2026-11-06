using System.Collections;
using Abyss.AI;
using Abyss.Core;
using Abyss.Systems;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    public sealed partial class Batch5SkillTests
    {
        private WildlifeFSM Creature(int layer, int member = 0)
        { WildlifeSpawner[] spawners = Object.FindObjectsByType<WildlifeSpawner>(FindObjectsSortMode.None); foreach (WildlifeSpawner spawn in spawners) if (spawn.GetActor(0).Definition.Layer == layer) return spawn.GetActor(member); Assert.Fail("Missing encounter"); return null; }
        private IEnumerator ApproachCreature(WildlifeFSM creature)
        {
            CharacterController capsule = inventory.GetComponent<CharacterController>(); capsule.enabled = false;
            inventory.transform.position = creature.transform.position + Vector3.forward * 1.2f; capsule.enabled = true;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(inventory.transform.position); Physics.SyncTransforms(); yield return Ready(); yield return null; yield return null;
        }
        /// <summary>Species and depth gating keep all ten actors outside the Hub and preserve actual deaths when leaving depth.</summary>
        [UnityTest]
        public IEnumerator WildlifeActivationDeathAndFiniteCorpseLoot()
        {
            Assert.That(Object.FindObjectsByType<WildlifeSpawner>(FindObjectsSortMode.None).Length, Is.EqualTo(5));
            WildlifeFSM wolf = Creature(1); Assert.That(wolf.GetComponent<CharacterController>().enabled, Is.False);
            yield return ApproachCreature(wolf); Assert.That(wolf.GetComponent<CharacterController>().enabled, Is.True);
            Assert.That(wolf.ReceiveDamage(100000f, inventory.transform.position), Is.GreaterThan(0f)); Assert.That(wolf.State, Is.EqualTo(WildlifeState.Dead));
            Assert.That(wolf.ReceiveDamage(1f, inventory.transform.position), Is.Zero);
            ExtractableNode[] drops = wolf.GetComponentsInChildren<ExtractableNode>(); Assert.That(drops.Length, Is.EqualTo(2)); Assert.That(drops[0].Available, Is.True);
            Assert.That(inventory.SelectTool(inventory.Find(inventory.ResolveItem("knife"))), Is.True);
            int meat = inventory.Count(inventory.ResolveItem("raw_meat")), pelts = inventory.Count(inventory.ResolveItem("wolf_pelt"));
            Assert.That(drops[0].IsFloatingDrop && drops[1].IsFloatingDrop, Is.True); // creature loot floats and is picked up by walking over it
            Assert.That(drops[0].TryExtract(inventory, stamina, inventory.GetComponent<EquipmentDegradationHandler>(), vitals, GameBootstrap.Instance.Balance), Is.False);
            Assert.That(drops[0].TryCollect(inventory), Is.True); Assert.That(drops[1].TryCollect(inventory), Is.True);
            Assert.That(inventory.Count(inventory.ResolveItem("raw_meat")), Is.EqualTo(meat + 1)); Assert.That(inventory.Count(inventory.ResolveItem("wolf_pelt")), Is.EqualTo(pelts + 1));
            Assert.That(drops[0].Available, Is.False); MoveToShrine(); GameBootstrap.Instance.Events.RaisePlayerTeleported(inventory.transform.position); yield return Ready(); yield return null;
            yield return ApproachCreature(wolf); Assert.That(wolf.IsAlive, Is.False); Assert.That(drops[0].Available, Is.False);
        }
        /// <summary>Ground bites are telegraphed: one step starts the wind-up, the bite lands when it ends.</summary>
        private static IEnumerator Strike(WildlifeFSM creature)
        {
            creature.Simulate(0.01f);
            float windup = GameBootstrap.Instance.Balance.WildlifeWindupSeconds;
            if (windup <= 0f) yield break;
            Assert.That(creature.IsWindingUp, Is.True);
            yield return new WaitForSeconds(windup + 0.05f); creature.Simulate(0.01f);
        }
        /// <summary>Layer 5 attacks use Tanned Skin before armor defense and apply resistance-aware Bleeding.</summary>
        [UnityTest]
        public IEnumerator FloralApexUsesRealMitigationAndBleeding()
        {
            UnlockBranch(10, 11); WildlifeFSM apex = Creature(5); Assert.That(apex, Is.InstanceOf<ApexPredatorAI>());
            yield return ApproachCreature(apex); apex.enabled = false; Creature(5, 1).SetEncounterActive(false);
            vitals.SetStat("health", 100f); apex.ReceiveDamage(1f, inventory.transform.position); float before = vitals.Health, defense = stats.Defense;
            yield return Strike(apex);
            float expected = apex.Definition.Damage * 0.8f * GameBootstrap.Instance.Balance.DefenseScale / (GameBootstrap.Instance.Balance.DefenseScale + defense);
            Assert.That(before - vitals.Health, Is.EqualTo(expected).Within(0.001f)); Assert.That(vitals.GetStatus(SurvivalStatus.Bleeding).Remaining, Is.GreaterThan(0f));
        }
        /// <summary>Poison ambushers telegraph detection, chase, attack and flee at low health.</summary>
        [UnityTest]
        public IEnumerator WildlifeTransitionsAndSonicSpecialAreFunctional()
        {
            WildlifeFSM insect = Creature(2); yield return ApproachCreature(insect); insect.enabled = false; Creature(2, 1).SetEncounterActive(false);
            Assert.That(insect.State == WildlifeState.Alert || insect.State == WildlifeState.Chase || insect.State == WildlifeState.Attack, Is.True);
            insect.ReceiveDamage(1f, inventory.transform.position); yield return Strike(insect); Assert.That(vitals.GetStatus(SurvivalStatus.Poison).Remaining, Is.GreaterThan(0f));
            insect.ReceiveDamage(insect.Health - insect.Definition.Health * 0.1f, inventory.transform.position); insect.Simulate(0.01f); Assert.That(insect.State, Is.EqualTo(WildlifeState.Flee));
            WildlifeFSM bat = Creature(4, 1); yield return ApproachCreature(bat); bat.enabled = false; Creature(4, 0).SetEncounterActive(false);
            vitals.SetStat("health", 100f); float before = stats.MovementMultiplier; bat.ReceiveDamage(1f, inventory.transform.position); bat.Simulate(0.01f);
            Assert.That(stats.MovementMultiplier, Is.LessThan(before));
        }
    }
}
