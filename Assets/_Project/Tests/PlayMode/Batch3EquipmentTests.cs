using System.Collections;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Abyss.Tests
{
    /// <summary>Real backpack/equipment transactions, mass, condition and matching-set regression coverage.</summary>
    public sealed partial class Batch3EquipmentTests
    {
        private GameObject container, rig;
        private InventoryComponent inventory;
        private EquipmentComponent equipment;
        private PlayerStatsModifier modifiers;
        private ArmorSetSO set;
        private ArmorItemSO city;
        private readonly ArmorItemSO[] frost = new ArmorItemSO[EquipmentComponent.SlotCount];
        private static ArmorItemSO Armor(string id, EquipmentSlot slot, float warmth, ArmorSetSO set)
        {
            ArmorItemSO item = ScriptableObject.CreateInstance<ArmorItemSO>();
            SerializedObject s = new SerializedObject(item);
            s.FindProperty("itemId").stringValue = id; s.FindProperty("nameKey").stringValue = "item." + id;
            s.FindProperty("slot").enumValueIndex = (int)slot; s.FindProperty("set").objectReferenceValue = set;
            s.FindProperty("warmth").floatValue = warmth; s.FindProperty("maxDurability").floatValue = 100f;
            s.FindProperty("waterproof").floatValue = 50f; s.FindProperty("weight").floatValue = 1f;
            s.FindProperty("carryBonus").floatValue = slot == EquipmentSlot.Torso ? 5f : 0f;
            s.ApplyModifiedPropertiesWithoutUndo(); return item;
        }
        /// <summary>Attaches configured equipment to the cumulative Batch 2 rig before Awake.</summary>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            set = ScriptableObject.CreateInstance<ArmorSetSO>();
            city = Armor("test_city", EquipmentSlot.Head, 8f, null);
            float[] warmth = { 15f, 35f, 25f, 15f, 10f };
            for (int i = 0; i < frost.Length; i++) frost[i] = Armor("test_frost_" + i, (EquipmentSlot)i, warmth[i], set);
            container = new GameObject("EquipmentTestContainer"); container.SetActive(false);
            rig = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BatchSceneBuilder.Batch2PlayerPath), container.transform);
            inventory = rig.GetComponentInChildren<InventoryComponent>(true);
            modifiers = rig.GetComponentInChildren<PlayerStatsModifier>(true);
            equipment = modifiers.gameObject.AddComponent<EquipmentComponent>();
            equipment.Configure(AssetDatabase.LoadAssetAtPath<GameBalanceSO>(Constants.BalancePath), inventory, modifiers, new[] { city });
            container.SetActive(true); yield return null;
            rig.GetComponentInChildren<ThirdPersonClimbController>().SetIncapacitated(true);
        }
        /// <summary>Removes runtime definitions and session objects.</summary>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            Object.Destroy(container); yield return null;
            DestroyClimateData();
            Object.Destroy(city); Object.Destroy(set);
            for (int i = 0; i < frost.Length; i++) Object.Destroy(frost[i]);
        }
        /// <summary>Full backpacks reject unequip but allow an atomic same-slot swap without mass or condition loss.</summary>
        [UnityTest]
        public IEnumerator FullBackpackSwapAndDurabilityRoundTrip()
        {
            Assert.That(equipment.Stats.Warmth, Is.EqualTo(8f));
            Assert.That(equipment.Stats.Weight, Is.EqualTo(1f));
            Assert.That(equipment.Wear(EquipmentSlot.Head, 81f), Is.True);
            Assert.That(inventory.TryAdd(frost[0], 1), Is.True);
            int index = inventory.Find(frost[0]);
            ToolItemSO pickaxe = AssetDatabase.LoadAssetAtPath<ToolItemSO>(SOGenerators.ItemsPath + "pickaxe.asset");
            while (inventory.TryAdd(pickaxe, 1)) { }
            float weight = inventory.Weight;
            Assert.That(equipment.TryUnequip(EquipmentSlot.Head), Is.False);
            Assert.That(equipment.GetPiece(EquipmentSlot.Head).Data, Is.SameAs(city));
            int changes = 0;
            System.Action onChanged = () =>
            {
                changes++;
                Assert.That(inventory.GetSlot(index).Data, Is.SameAs(city));
                Assert.That(equipment.Stats.Warmth, Is.EqualTo(15f));
                Assert.That(modifiers.Warmth, Is.EqualTo(15f));
            };
            GameBootstrap.Instance.Events.EquipmentChanged += onChanged;
            Assert.That(equipment.TryEquip(index), Is.True);
            GameBootstrap.Instance.Events.EquipmentChanged -= onChanged;
            Assert.That(changes, Is.EqualTo(1));
            Assert.That(inventory.Weight, Is.EqualTo(weight).Within(0.001f));
            Assert.That(inventory.GetSlot(index).CurrentDurability, Is.EqualTo(19f));
            Assert.That(inventory.GetSlot(index).MaximumDurability, Is.EqualTo(100f));
            yield return null;
        }
        /// <summary>Set bonuses activate at three/five intact pieces and disappear on break; broken mass remains.</summary>
        [UnityTest]
        public IEnumerator SetsBrokenStatsAndRepair()
        {
            for (int i = 0; i < frost.Length; i++)
            {
                Assert.That(inventory.TryAdd(frost[i], 1), Is.True);
                Assert.That(equipment.TryEquip(inventory.Find(frost[i])), Is.True);
                Assert.That(equipment.Stats.ColdHungerReduction, Is.EqualTo(i >= 2 ? 0.15f : 0f).Within(0.001f));
                Assert.That(equipment.Stats.FirstHypothermiaImmunity, Is.EqualTo(i == 4));
            }
            Assert.That(equipment.Stats.Warmth, Is.EqualTo(100f));
            Assert.That(equipment.Stats.WaterproofWarmth, Is.EqualTo(50f));
            Assert.That(inventory.Capacity, Is.EqualTo(GameBootstrap.Instance.Balance.CarryCapacity + 5f));
            float weight = inventory.Weight;
            Assert.That(equipment.Wear(EquipmentSlot.Torso, 100f), Is.True);
            Assert.That(equipment.Stats.Warmth, Is.EqualTo(65f));
            Assert.That(equipment.Stats.FirstHypothermiaImmunity, Is.False);
            Assert.That(equipment.Stats.ColdHungerReduction, Is.EqualTo(0.15f));
            Assert.That(equipment.Stats.Weight, Is.EqualTo(5f));
            Assert.That(inventory.Weight, Is.EqualTo(weight));
            Assert.That(modifiers.CarryBonus, Is.Zero);
            equipment.Wear(EquipmentSlot.Boots, 100f); equipment.Wear(EquipmentSlot.Gloves, 100f);
            Assert.That(equipment.Stats.ColdHungerReduction, Is.Zero);
            Assert.That(equipment.Repair(EquipmentSlot.Torso, 500f), Is.True);
            Assert.That(equipment.GetPiece(EquipmentSlot.Torso).CurrentDurability, Is.EqualTo(100f));
            Assert.That(equipment.Stats.ColdHungerReduction, Is.EqualTo(0.15f));
            yield return null;
        }
        /// <summary>Unequip and re-equip preserve worn and broken condition; invalid operations leave all state unchanged.</summary>
        [UnityTest]
        public IEnumerator WornBrokenTransfersAndInvalidRequests()
        {
            equipment.Wear(EquipmentSlot.Head, 76f);
            Assert.That(equipment.GetPiece(EquipmentSlot.Head).Condition, Is.EqualTo(0.24f));
            Assert.That(equipment.TryUnequip(EquipmentSlot.Head), Is.True);
            int index = inventory.Find(city);
            Assert.That(inventory.GetSlot(index).Condition, Is.EqualTo(0.24f));
            Assert.That(equipment.TryEquip(index), Is.True);
            equipment.Wear(EquipmentSlot.Head, 24f);
            Assert.That(equipment.Stats.Warmth, Is.Zero);
            Assert.That(equipment.TryUnequip(EquipmentSlot.Head), Is.True);
            Assert.That(equipment.TryEquip(inventory.Find(city)), Is.True);
            Assert.That(equipment.GetPiece(EquipmentSlot.Head).IsBroken, Is.True);
            Assert.That(equipment.TryEquip(-1), Is.False);
            Assert.That(equipment.TryEquip(inventory.SlotCount), Is.False);
            Assert.That(equipment.TryUnequip((EquipmentSlot)999), Is.False);
            Assert.That(equipment.Wear(EquipmentSlot.Head, float.NaN), Is.False);
            Assert.That(equipment.Repair(EquipmentSlot.Head, float.PositiveInfinity), Is.False);
            Assert.That(equipment.Stats.Weight, Is.EqualTo(1f));
            Assert.That(equipment.GetPiece(EquipmentSlot.Head).IsBroken, Is.True);
            yield return null;
        }
    }
}
