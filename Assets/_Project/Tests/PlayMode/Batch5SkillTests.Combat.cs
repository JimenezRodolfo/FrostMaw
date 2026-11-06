using System.Collections;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    public sealed partial class Batch5SkillTests
    {
        private CombatTrainingDummy ApproachDummy()
        {
            CombatTrainingDummy dummy = Object.FindAnyObjectByType<CombatTrainingDummy>();
            CharacterController capsule = inventory.GetComponent<CharacterController>(); capsule.enabled = false;
            inventory.transform.SetPositionAndRotation(dummy.transform.position + Vector3.back * 1.8f, Quaternion.identity); capsule.enabled = true;
            Physics.SyncTransforms(); return dummy;
        }
        /// <summary>Melee charges stamina, deals one hit, wears the weapon and respects cooldown and menus.</summary>
        [Test]
        public void MeleeUsesExactWeaponStaminaAndCooldown()
        {
            CombatTrainingDummy dummy = ApproachDummy(); PlayerCombatController combat = inventory.GetComponent<PlayerCombatController>();
            CombatWeapon weapon = inventory.Weapon; float staminaBefore = stamina.Current;
            Assert.That(combat.TryAttack(Vector3.forward), Is.True); Assert.That(dummy.Health, Is.EqualTo(150f - weapon.Damage).Within(0.001f));
            Assert.That(stamina.Current, Is.EqualTo(staminaBefore - GameBootstrap.Instance.Balance.AttackStamina).Within(0.001f));
            Assert.That(inventory.Weapon.Condition, Is.LessThan(weapon.Condition)); Assert.That(combat.TryAttack(Vector3.forward), Is.False);
        }
        /// <summary>Undetected execution triples damage and avoids wear while still charging stamina.</summary>
        [Test]
        public void ExecutionDealsTripleWithoutDurabilityCost()
        {
            UnlockBranch(10, 14); CombatTrainingDummy dummy = ApproachDummy(); CombatWeapon weapon = inventory.Weapon;
            Assert.That(inventory.GetComponent<PlayerCombatController>().TryAttack(Vector3.forward), Is.True);
            Assert.That(dummy.Health, Is.EqualTo(150f - weapon.Damage * 3f).Within(0.001f)); Assert.That(inventory.Weapon.Condition, Is.EqualTo(weapon.Condition));
        }
        /// <summary>A bow projectile follows real physics queries and wears its captured instance after switching selection.</summary>
        [UnityTest]
        public IEnumerator ArrowHitsAfterSwitchingWeapon()
        {
            CombatTrainingDummy dummy = ApproachDummy(); Assert.That(inventory.SelectWeapon(inventory.Find(inventory.ResolveItem("bow"))), Is.True);
            ItemInstance bow = inventory.GetSlot(inventory.SelectedWeaponIndex); float before = bow.CurrentDurability;
            Assert.That(inventory.GetComponent<PlayerCombatController>().TryAttack(Vector3.forward), Is.True); inventory.CycleWeapon();
            for (int i = 0; i < 15; i++) yield return null;
            Assert.That(dummy.Health, Is.LessThan(150f)); Assert.That(bow.CurrentDurability, Is.LessThan(before)); Assert.That(inventory.Weapon.Id, Is.EqualTo("spear"));
        }
        /// <summary>Review Resonance is available immediately and the command tops up exactly the remaining tree cost.</summary>
        [Test]
        public void AuthorizedResonanceGrantNeverUnlocksOrDuplicatesLedgers()
        {
            Assert.That(economy.ResonancePoints, Is.EqualTo(45)); Assert.That(skills.TryUnlock(0), Is.True);
            ExpeditionSaveData data = session.CaptureState(); data.resonancePoints = 0; Assert.That(economy.TryRestore(data), Is.True);
            Object.FindAnyObjectByType<DebugCheatConsole>().Submit("resonance all");
            Assert.That(economy.ResonancePoints, Is.EqualTo(44)); Assert.That(skills.IsUnlocked(1), Is.False); Assert.That(economy.HasExtracted("bronze_relic"), Is.False);
        }
        /// <summary>Broken weapon instances cannot attack and weapon selection survives validated expedition restore.</summary>
        [Test]
        public void BrokenWeaponsAndSelectionSurviveRestore()
        {
            Assert.That(inventory.SelectWeapon(inventory.Find(inventory.ResolveItem("bow"))), Is.True);
            Assert.That(inventory.WearWeapon(inventory.Weapon, 10000f), Is.True); ExpeditionSaveData data = session.CaptureState();
            Assert.That(session.TryApplyState(data), Is.True); Assert.That(inventory.Weapon.Id, Is.EqualTo("bow")); Assert.That(inventory.Weapon.Usable, Is.False);
            Assert.That(inventory.GetComponent<PlayerCombatController>().TryAttack(Vector3.forward), Is.False);
            data.selectedWeapon = inventory.Find(inventory.ResolveItem("wood")); Assert.That(session.TryApplyState(data), Is.False);
        }
    }
}
