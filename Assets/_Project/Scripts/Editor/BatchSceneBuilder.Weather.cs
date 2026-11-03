using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static void BuildBiomeWeather(GameObject root, Transform explorer, AbyssLayerManager manager, AbyssLayerSO[] layers, GameBalanceSO balance, UIThemeSO theme)
        {
            root.AddComponent<WeatherHazardController>().Configure(manager, balance, explorer.GetComponent<PlayerStatsModifier>(), explorer.GetComponent<VitalsComponent>());
            Transform weather = new GameObject("WeatherRig").transform; weather.SetParent(explorer, false);
            ParticleSystem snow = BuildWeatherEmitter("Snow", weather, balance.SnowEmission, 1.5f, 0.1f, theme.Text, balance, theme);
            ParticleSystem rain = BuildWeatherEmitter("Rain", weather, balance.RainEmission, 12f, 0.03f, theme.LayerAccent(2), balance, theme);
            ParticleSystem sand = BuildWeatherEmitter("Sand", weather, balance.SandEmission, 4f, 0.15f, theme.LayerAccent(3), balance, theme);
            Volume volume = root.GetComponentInChildren<Volume>(true);
            VolumeProfile profile = SOGenerators.EnsureAsset<VolumeProfile>(Constants.ProjectRoot + "/ScriptableObjects/Balance/Batch4Volume.asset");
            if (!profile.TryGet(out Bloom bloom)) { bloom = profile.Add<Bloom>(false); AssetDatabase.AddObjectToAsset(bloom, profile); }
            bloom.intensity.Override(balance.BiomeBloomIntensity); EditorUtility.SetDirty(profile); volume.sharedProfile = profile;
            root.AddComponent<BiomeAtmosphere>().Configure(balance, theme, layers, root.GetComponentInChildren<Light>(), volume, snow, rain, sand, explorer.GetComponent<PlayerStatsModifier>());
        }
        private static ParticleSystem BuildWeatherEmitter(string name, Transform parent, float rate, float speed, float size, Color color, GameBalanceSO balance, UIThemeSO theme)
        {
            GameObject node = new GameObject(name, typeof(ParticleSystem)); node.transform.SetParent(parent, false);
            node.transform.localPosition = Vector3.up * balance.CameraHeight * 4f; node.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ParticleSystem particles = node.GetComponent<ParticleSystem>(); particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main; main.loop = true; main.prewarm = true; main.playOnAwake = false;
            main.startLifetime = balance.WeatherParticleLifetime; main.startSpeed = speed; main.startSize = size;
            main.startColor = color; main.maxParticles = balance.WeatherMaxParticles; main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.ShapeModule shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(balance.ShaftRadius * 2f, balance.ShaftRadius * 2f, 1f);
            ParticleSystem.EmissionModule emission = particles.emission; emission.rateOverTime = rate;
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = EnsureBreathMaterial(theme);
            return particles;
        }
    }
}


