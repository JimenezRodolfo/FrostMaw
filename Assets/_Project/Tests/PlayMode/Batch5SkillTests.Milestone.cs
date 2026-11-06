using System.Collections;
using System.IO;
using Abyss.AI;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    public sealed partial class Batch5SkillTests
    {
        /// <summary>The complete authored tree enables a real rear execution against fauna, preserves wear and produces a finite corpse.</summary>
        [UnityTest]
        public IEnumerator FullTreeRealFaunaExecutionAndCorpseMilestone()
        {
            Assert.That(economy.ResonancePoints, Is.EqualTo(45)); for (int i = 0; i < 15; i++) Assert.That(skills.TryUnlock(i), Is.True);
            Assert.That(economy.ResonancePoints, Is.Zero); WildlifeFSM wolf = Creature(1); yield return ApproachCreature(wolf);
            wolf.enabled = false; Creature(1, 1).SetEncounterActive(false); wolf.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            wolf.ReceiveDamage(1f, inventory.transform.position); Physics.SyncTransforms(); float before = wolf.Health; CombatWeapon weapon = inventory.Weapon;
            Assert.That(inventory.GetComponent<PlayerCombatController>().TryAttack(Vector3.back), Is.True);
            Assert.That(before - wolf.Health, Is.EqualTo(weapon.Damage * 1.15f * 3f).Within(0.001f)); Assert.That(inventory.Weapon.Condition, Is.EqualTo(weapon.Condition));
            yield return new WaitForSeconds(GameBootstrap.Instance.Balance.AttackCooldown + 0.05f);
            Assert.That(inventory.GetComponent<PlayerCombatController>().TryAttack(Vector3.back), Is.True); Assert.That(wolf.State, Is.EqualTo(WildlifeState.Dead));
            Assert.That(wolf.GetComponentsInChildren<ExtractableNode>()[0].Available, Is.True);
            Batch3ReviewRenderer.Capture(Path.GetFullPath(Path.Combine(Application.dataPath, "../Batch5FinalReview/fauna_combat.png")));
        }
        /// <summary>The actual right-button Input System binding fires a bow at the crosshair with parallax correction.</summary>
        [UnityTest]
        public IEnumerator RealRangedInputAndWeaponDisplay()
        {
            SetupSkillInput(); CombatTrainingDummy dummy = ApproachDummy(); Camera camera = Camera.main;
            Object.FindAnyObjectByType<CameraRig>().enabled = false; camera.GetComponent<Unity.Cinemachine.CinemachineBrain>().enabled = false;
            camera.transform.position = inventory.transform.position + Vector3.back * 5f + Vector3.up * 2f; camera.transform.LookAt(dummy.HitPosition);
            Assert.That(inventory.SelectWeapon(inventory.Find(inventory.ResolveItem("bow"))), Is.True);
            InputSystem.QueueStateEvent(skillMouse, new MouseState().WithButton(MouseButton.Right)); InputSystem.Update(); yield return null;
            InputSystem.QueueStateEvent(skillMouse, new MouseState()); InputSystem.Update(); for (int i = 0; i < 25; i++) yield return null;
            Assert.That(dummy.Health, Is.LessThan(150f)); Assert.That(inventory.Weapon.Condition, Is.LessThan(1f));
            Batch3ReviewRenderer.Capture(Path.GetFullPath(Path.Combine(Application.dataPath, "../Batch5FinalReview/hub_bow.png")));
        }
        /// <summary>Pre-combat schema-one JSON remains loadable when the new weapon fields are absent.</summary>
        [Test]
        public void OlderVersionOneSavesMigrateMissingWeaponSelection()
        {
            ExpeditionSaveData data = session.CaptureState();
            string json = JsonUtility.ToJson(data).Replace("\"combatDataVersion\":1,", string.Empty).Replace("\"selectedWeapon\":" + data.selectedWeapon + ",", string.Empty);
            Assert.That(ExpeditionSaveSerializer.TryParse(json, GameBootstrap.Instance.Balance.MaximumSaveBytes, out ExpeditionSaveData migrated), Is.True);
            Assert.That(migrated.selectedWeapon, Is.EqualTo(-1)); Assert.That(session.TryApplyState(migrated), Is.True);
        }
        /// <summary>Terrain blocks melee damage and a miss still spends stamina without durability loss.</summary>
        [Test]
        public void MeleeCannotHitThroughTerrain()
        {
            CombatTrainingDummy dummy = ApproachDummy(); GameObject barrier = GameObject.CreatePrimitive(PrimitiveType.Cube); barrier.layer = Constants.GroundLayer;
            try
            {
                barrier.transform.position = inventory.transform.position + Vector3.forward * 0.8f + Vector3.up;
                barrier.transform.localScale = new Vector3(3f, 3f, 0.2f); Physics.SyncTransforms(); CombatWeapon weapon = inventory.Weapon; float before = stamina.Current;
                Assert.That(inventory.GetComponent<PlayerCombatController>().TryAttack(Vector3.forward), Is.True);
                Assert.That(dummy.Health, Is.EqualTo(150f)); Assert.That(inventory.Weapon.Condition, Is.EqualTo(weapon.Condition)); Assert.That(stamina.Current, Is.LessThan(before));
            }
            finally { Object.DestroyImmediate(barrier); }
        }
    }
}
