using System.Collections;
using System.IO;
using Abyss.EditorTools;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Abyss.Tests
{
    public sealed partial class Batch4StreamingTests
    {
        /// <summary>Rain wets before temperature, adds exactly 30% climbing cost and dries after leaving.</summary>
        [UnityTest]
        public IEnumerator RainWetClockAndWeatherResistanceCompose()
        {
            PlayerStatsModifier stats = explorer.GetComponent<PlayerStatsModifier>();
            VitalsComponent vitals = explorer.GetComponent<VitalsComponent>();
            Teleport(-300f);
            Assert.That(vitals.GetStatus(SurvivalStatus.Wet).Severity, Is.EqualTo(1f));
            Assert.That(stats.ClimbEnvironmentMultiplier, Is.EqualTo(1.3f).Within(0.0001f));
            Assert.That(temperature.State.EffectiveWarmth, Is.EqualTo(36.4f).Within(0.01f));
            stats.SetSkills(new PlayerStatsModifier.Contribution { environmentalPenaltyReduction = 0.5f });
            Assert.That(stats.ClimbEnvironmentMultiplier, Is.EqualTo(1.15f).Within(0.0001f));
            vitals.Simulate(10f);
            Assert.That(vitals.GetStatus(SurvivalStatus.Wet).Severity, Is.EqualTo(1f));
            Teleport(-50f);
            Assert.That(stats.ClimbEnvironmentMultiplier, Is.EqualTo(1.1f).Within(0.0001f));
            Assert.That(vitals.GetStatus(SurvivalStatus.Wet).Severity, Is.EqualTo(1f));
            vitals.Simulate(GameBootstrap.Instance.Balance.RainWetSeconds + 1f);
            Assert.That(vitals.GetStatus(SurvivalStatus.Wet).Severity, Is.Zero);
            Assert.That(temperature.State.EffectiveWarmth, Is.EqualTo(52f).Within(0.01f));
            Teleport(-1800f); Assert.That(stats.ClimbEnvironmentMultiplier, Is.EqualTo(1f));
            yield return WaitReady();
        }
        /// <summary>Desert thirst stays x2 with either zero or full heat insulation and never compounds to x4.</summary>
        [UnityTest]
        public IEnumerator DesertThirstIsDoubledExactlyOnce()
        {
            Teleport(-700f);
            VitalsComponent vitals = explorer.GetComponent<VitalsComponent>();
            float before = vitals.Thirst; vitals.Simulate(10f);
            Assert.That(before - vitals.Thirst, Is.EqualTo(GameBootstrap.Instance.Balance.ThirstPerMinute * 2f / 6f).Within(0.005f));
            explorer.GetComponent<PlayerStatsModifier>().SetSkills(new PlayerStatsModifier.Contribution { heatResist = 80f });
            Assert.That(temperature.State.HeatExposure, Is.Zero);
            before = vitals.Thirst; vitals.Simulate(10f);
            Assert.That(before - vitals.Thirst, Is.EqualTo(GameBootstrap.Instance.Balance.ThirstPerMinute * 2f / 6f).Within(0.005f));
            yield return WaitReady();
        }
        /// <summary>A real cavern crystal spends double pickaxe wear, with durability skills applied once.</summary>
        [UnityTest]
        public IEnumerator CrystalExtractionAndDurabilitySkillCompose()
        {
            Teleport(-1200f); yield return WaitReady();
            InventoryComponent inventory = explorer.GetComponent<InventoryComponent>();
            Assert.That(inventory.SelectedTool.Data is ToolItemSO tool && tool.Kind == ToolKind.Pickaxe, Is.True);
            ExtractableNode crystal = null;
            ExtractableNode[] nodes = Object.FindObjectsByType<ExtractableNode>(FindObjectsSortMode.None);
            for (int i = 0; i < nodes.Length; i++) if (nodes[i].name == "CrystalNode") crystal = nodes[i];
            Assert.That(crystal, Is.Not.Null);
            GameBalanceSO balance = GameBootstrap.Instance.Balance;
            StaminaComponent stamina = explorer.GetComponent<StaminaComponent>(); stamina.SetCurrent(stamina.Maximum);
            float before = inventory.SelectedTool.CurrentDurability;
            Assert.That(crystal.TryExtract(inventory, stamina, explorer.GetComponent<EquipmentDegradationHandler>(), explorer.GetComponent<VitalsComponent>(), balance), Is.True);
            Assert.That(before - inventory.SelectedTool.CurrentDurability, Is.EqualTo(balance.ToolWear * 2f).Within(0.0001f));
            explorer.GetComponent<PlayerStatsModifier>().SetSkills(new PlayerStatsModifier.Contribution { durabilityReduction = 0.5f });
            before = inventory.SelectedTool.CurrentDurability;
            Assert.That(explorer.GetComponent<EquipmentDegradationHandler>().UseTool(2f, true), Is.True);
            Assert.That(before - inventory.SelectedTool.CurrentDurability, Is.EqualTo(balance.ToolWear).Within(0.0001f));
        }
        private static void CaptureBiome(string name)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Batch4Review"));
            Directory.CreateDirectory(directory);
            Batch3ReviewRenderer.Capture(Path.Combine(directory, name + ".png"));
        }
        /// <summary>Layer events switch actual emitters, storm visibility, bloom and dark-light presentation.</summary>
        [UnityTest]
        public IEnumerator AtmosphereTracksRainSandBloomAndDarkness()
        {
            ParticleSystem rain = explorer.Find("WeatherRig/Rain").GetComponent<ParticleSystem>();
            ParticleSystem sand = explorer.Find("WeatherRig/Sand").GetComponent<ParticleSystem>();
            Teleport(-300f); Assert.That(rain.isPlaying, Is.True); Assert.That(sand.isPlaying, Is.False);
            yield return WaitReady(); CaptureBiome("rain");
            float clear = RenderSettings.fogEndDistance;
            Teleport(-700f); Assert.That(rain.isPlaying, Is.False); Assert.That(sand.isPlaying, Is.True);
            Assert.That(RenderSettings.fogEndDistance, Is.EqualTo(clear * GameBootstrap.Instance.Balance.SandstormVisibility).Within(0.01f));
            yield return WaitReady(); CaptureBiome("sand");
            Teleport(-1200f);
            Volume volume = Object.FindAnyObjectByType<Volume>(); Assert.That(volume.profile.TryGet(out Bloom bloom), Is.True);
            Assert.That(bloom.active, Is.True); Assert.That(sand.isPlaying, Is.False);
            yield return WaitReady(); CaptureBiome("crystal");
            Teleport(-2400f); Assert.That(Object.FindAnyObjectByType<Light>().intensity, Is.LessThan(0.1f));
            yield return WaitReady(); CaptureBiome("darkness");
            Teleport(-1800f); Assert.That(bloom.active, Is.False);
            Assert.That(Object.FindAnyObjectByType<Light>().intensity, Is.GreaterThan(1f));
            yield return WaitReady();
        }
    }
}


