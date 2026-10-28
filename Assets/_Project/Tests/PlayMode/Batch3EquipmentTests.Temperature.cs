using System.Collections;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Abyss.Tests
{
    public sealed partial class Batch3EquipmentTests
    {
        private TemperatureComponent temperature;
        private AbyssLayerSO hub, gorge;
        private readonly ArmorItemSO[] otherCity = new ArmorItemSO[4];
        private static AbyssLayerSO Layer(int id, float upper, float lower, float required)
        {
            AbyssLayerSO result = ScriptableObject.CreateInstance<AbyssLayerSO>();
            SerializedObject s = new SerializedObject(result);
            s.FindProperty("layerId").intValue = id; s.FindProperty("upperY").floatValue = upper; s.FindProperty("lowerY").floatValue = lower;
            s.FindProperty("cold").FindPropertyRelative("coldRequired").floatValue = required;
            s.ApplyModifiedPropertiesWithoutUndo(); return result;
        }
        private void AddClimate(float gorgeRequirement = 100f)
        {
            hub = Layer(0, 0f, -50f, 30f); gorge = Layer(1, -50f, -300f, gorgeRequirement);
            modifiers.gameObject.SetActive(false);
            temperature = modifiers.gameObject.AddComponent<TemperatureComponent>();
            temperature.Configure(GameBootstrap.Instance.Balance, equipment, modifiers, rig.GetComponentInChildren<VitalsComponent>(true), new[] { hub, gorge });
            modifiers.gameObject.SetActive(true);
            modifiers.transform.position = new Vector3(0f, -50f, 0f); temperature.Refresh();
        }
        private void FullCityClothes()
        {
            SerializedObject head = new SerializedObject(city); head.FindProperty("waterproof").floatValue = 0f; head.ApplyModifiedPropertiesWithoutUndo();
            // Re-equip after changing test data so the cached aggregate is refreshed.
            equipment.TryUnequip(EquipmentSlot.Head); equipment.TryEquip(inventory.Find(city));
            float[] warmth = { 18f, 12f, 8f, 6f };
            for (int i = 0; i < otherCity.Length; i++)
            {
                otherCity[i] = Armor("test_city_" + i, (EquipmentSlot)(i + 1), warmth[i], null);
                SerializedObject s = new SerializedObject(otherCity[i]); s.FindProperty("waterproof").floatValue = 0f; s.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(inventory.TryAdd(otherCity[i], 1), Is.True);
                Assert.That(equipment.TryEquip(inventory.Find(otherCity[i])), Is.True);
            }
        }
        private void DestroyClimateData()
        {
            if (hub != null) Object.Destroy(hub); if (gorge != null) Object.Destroy(gorge);
            for (int i = 0; i < otherCity.Length; i++) if (otherCity[i] != null) Object.Destroy(otherCity[i]);
        }
        /// <summary>GDD city insulation gives 48% exposure; wetness causes severe exposure and dry clothing recovers illness.</summary>
        [UnityTest]
        public IEnumerator CityThresholdLayerBoundaryWetnessAndRecovery()
        {
            FullCityClothes(); AddClimate();
            VitalsComponent vitals = rig.GetComponentInChildren<VitalsComponent>();
            Assert.That(equipment.Stats.Warmth, Is.EqualTo(52f));
            modifiers.transform.position = new Vector3(0f, -49.9f, 0f); temperature.Refresh();
            Assert.That(temperature.CurrentLayer.LayerId, Is.Zero); Assert.That(temperature.State.ColdExposure, Is.Zero);
            modifiers.transform.position = new Vector3(0f, -50f, 0f); temperature.Refresh();
            Assert.That(temperature.CurrentLayer.LayerId, Is.EqualTo(1));
            Assert.That(temperature.State.ColdExposure, Is.EqualTo(0.48f).Within(0.0001f));
            float hunger = vitals.Hunger; vitals.Simulate(60f);
            Assert.That(vitals.Hunger, Is.EqualTo(hunger - 1.46f).Within(0.002f));
            Assert.That(temperature.State.Hypothermia, Is.Zero);
            Assert.That(vitals.SetStat("wet", 1f), Is.True);
            Assert.That(temperature.State.EffectiveWarmth, Is.EqualTo(36.4f).Within(0.001f));
            Assert.That(temperature.State.ColdExposure, Is.EqualTo(0.636f).Within(0.001f));
            vitals.Simulate(1f); Assert.That(temperature.State.Hypothermia, Is.GreaterThan(0f));
            vitals.ClearStatus(SurvivalStatus.Wet); vitals.Simulate(1f);
            Assert.That(temperature.State.Hypothermia, Is.Zero);
            Assert.That(vitals.GetStatus(SurvivalStatus.Hypothermia).Severity, Is.Zero);
            yield return null;
        }
        /// <summary>Exact exposure boundaries remain safe; full illness damages health and composes with starvation and regen.</summary>
        [UnityTest]
        public IEnumerator ExposureBoundariesFullHypothermiaAndStarvation()
        {
            AddClimate(); VitalsComponent vitals = rig.GetComponentInChildren<VitalsComponent>();
            StaminaComponent stamina = rig.GetComponentInChildren<StaminaComponent>();
            modifiers.SetSkills(new PlayerStatsModifier.Contribution { warmth = 67f });
            Assert.That(temperature.State.ColdExposure, Is.EqualTo(0.25f));
            float food = vitals.Hunger; vitals.Simulate(60f);
            Assert.That(vitals.Hunger, Is.EqualTo(food - 1f).Within(0.002f));
            modifiers.SetSkills(new PlayerStatsModifier.Contribution { warmth = 42f });
            vitals.Simulate(1f); Assert.That(temperature.State.ColdExposure, Is.EqualTo(0.5f));
            Assert.That(temperature.State.Hypothermia, Is.Zero);
            modifiers.SetSkills(new PlayerStatsModifier.Contribution { warmth = 41f });
            vitals.Simulate(1f); Assert.That(temperature.State.Hypothermia, Is.GreaterThan(0f));
            modifiers.SetSkills(new PlayerStatsModifier.Contribution { warmth = 100f });
            vitals.Simulate(1f); Assert.That(temperature.State.Hypothermia, Is.Zero);
            modifiers.SetSkills(default); Assert.That(equipment.TryUnequip(EquipmentSlot.Head), Is.True);
            Assert.That(temperature.State.ColdExposure, Is.EqualTo(1f));
            float health = vitals.Health; vitals.Simulate(GameBootstrap.Instance.Balance.HypothermiaSeconds);
            Assert.That(temperature.State.Hypothermia, Is.EqualTo(1f));
            Assert.That(vitals.Health, Is.EqualTo(health - GameBootstrap.Instance.Balance.HypothermiaDamage).Within(0.001f));
            Assert.That(stamina.Maximum, Is.EqualTo(50f).Within(0.001f));
            vitals.SetStat("hunger", 0f); Assert.That(stamina.Maximum, Is.EqualTo(20f).Within(0.001f));
            stamina.SetCurrent(0f); stamina.SetContinuousDrain(0f, true); stamina.Simulate(1f);
            Assert.That(stamina.Current, Is.EqualTo(3.75f).Within(0.001f));
            temperature.enabled = false;
            Assert.That(stamina.Maximum, Is.EqualTo(40f).Within(0.001f));
            Assert.That(vitals.GetStatus(SurvivalStatus.Hypothermia).Severity, Is.Zero);
            yield return null;
        }
        /// <summary>Wet protection is piece weighted; complete sets protect only the first illness level and reduce extra cold hunger.</summary>
        [UnityTest]
        public IEnumerator WaterproofSetHungerAndFirstLevelImmunity()
        {
            for (int i = 0; i < frost.Length; i++)
            { inventory.TryAdd(frost[i], 1); equipment.TryEquip(inventory.Find(frost[i])); }
            AddClimate(400f); VitalsComponent vitals = rig.GetComponentInChildren<VitalsComponent>();
            vitals.ApplyStatus(SurvivalStatus.Wet, 1f);
            Assert.That(temperature.State.EffectiveWarmth, Is.EqualTo(85f).Within(0.001f));
            vitals.ClearStatus(SurvivalStatus.Wet);
            float food = vitals.Hunger; vitals.Simulate(60f);
            Assert.That(vitals.Hunger, Is.EqualTo(food - 1.425f).Within(0.002f));
            Assert.That(temperature.State.Hypothermia, Is.EqualTo(0.5f).Within(0.00001f));
            StaminaComponent stamina = rig.GetComponentInChildren<StaminaComponent>();
            Assert.That(stamina.Maximum, Is.EqualTo(100f).Within(0.001f));
            vitals.Simulate(1f); Assert.That(stamina.Maximum, Is.LessThan(100f));
            Assert.That(equipment.Wear(EquipmentSlot.Head, 100f), Is.True);
            Assert.That(equipment.Stats.FirstHypothermiaImmunity, Is.False);
            Assert.That(temperature.State.ColdExposure, Is.EqualTo(0.7875f).Within(0.0001f));
            yield return null;
        }
        /// <summary>Heat mirrors climate illness, doubles thirst at severe exposure and recovers when the requirement becomes zero.</summary>
        [UnityTest]
        public IEnumerator HeatMirrorZeroRequirementRecoveryAndPause()
        {
            AddClimate(); VitalsComponent vitals = rig.GetComponentInChildren<VitalsComponent>();
            SerializedObject s = new SerializedObject(gorge);
            s.FindProperty("cold").FindPropertyRelative("coldRequired").floatValue = 0f;
            s.FindProperty("cold").FindPropertyRelative("heatRequired").floatValue = 80f;
            s.ApplyModifiedPropertiesWithoutUndo(); temperature.Refresh();
            Assert.That(temperature.State.ColdExposure, Is.Zero); Assert.That(temperature.State.HeatExposure, Is.EqualTo(1f));
            float food = vitals.Hunger, water = vitals.Thirst, health = vitals.Health;
            vitals.Simulate(60f);
            Assert.That(temperature.State.HeatStroke, Is.EqualTo(1f));
            Assert.That(vitals.Hunger, Is.EqualTo(food - 1f).Within(0.002f));
            Assert.That(vitals.Thirst, Is.EqualTo(water - 2.8f).Within(0.002f));
            Assert.That(vitals.Health, Is.EqualTo(health - GameBootstrap.Instance.Balance.HeatStrokeDamage).Within(0.001f));
            Time.timeScale = 0f; float illness = temperature.State.HeatStroke; health = vitals.Health;
            yield return null; yield return null;
            Assert.That(temperature.State.HeatStroke, Is.EqualTo(illness)); Assert.That(vitals.Health, Is.EqualTo(health));
            Time.timeScale = 1f;
            modifiers.SetSkills(new PlayerStatsModifier.Contribution { heatResist = 80f });
            vitals.Simulate(30f); Assert.That(temperature.State.HeatStroke, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(rig.GetComponentInChildren<StaminaComponent>().Maximum, Is.EqualTo(100f).Within(0.001f));
        }
    }
}
