using System.Collections;
using Abyss.AI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    public sealed partial class Batch6HeartbeatTests
    {
        /// <summary>Every AI actor carries its animated creature; a wound plays Hit and a lethal blow plays Death without
        /// changing the unchanged AI rules.</summary>
        [UnityTest]
        public IEnumerator CreatureAnimatorFollowsWildlifeDamage()
        {
            int brains = Object.FindObjectsByType<WildlifeFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length
                + Object.FindObjectsByType<BlindVibrationAI>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length
                + Object.FindObjectsByType<TitanAI>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Assert.That(Object.FindObjectsByType<CreatureAnimator>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Is.EqualTo(brains));
            WildlifeFSM wolf = null;
            foreach (WildlifeFSM fsm in Object.FindObjectsByType<WildlifeFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (fsm.name == "frost_wolf") wolf = fsm;
            Assert.That(wolf, Is.Not.Null);
            CreatureAnimator driver = wolf.GetComponent<CreatureAnimator>();
            wolf.SetEncounterActive(true);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.That(wolf.ReceiveDamage(1f, wolf.transform.position + Vector3.forward), Is.GreaterThan(0f));
            yield return null; yield return null;
            Assert.That(driver.CurrentState, Is.EqualTo(Animator.StringToHash("Hit")));
            wolf.ReceiveDamage(10000f, wolf.transform.position);
            yield return null; yield return null;
            Assert.That(driver.CurrentState, Is.EqualTo(Animator.StringToHash("Death")));
        }
    }
}
