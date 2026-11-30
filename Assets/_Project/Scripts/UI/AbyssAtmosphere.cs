using System;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Abyss.UI
{
    /// <summary>Per-layer look and weather for the open crater: one profile per layer (fog, trilight ambient, sun,
    /// wind, gusts, wetness, snow, blizzard streaks, rain, mist, spores, sand, bloom), blended continuously with depth
    /// toward the next layer so descending feels like sinking into the dark. Drives global shader wind/wetness, a
    /// WindZone, camera-following particles and ambience loops. Zero allocations per frame.</summary>
    public sealed class AbyssAtmosphere : MonoBehaviour
    {
        /// <summary>Authored look and weather of one layer.</summary>
        [Serializable]
        public struct Profile
        {
            [Tooltip("Fog colour (also the camera background: nothing past the fog is visible).")] public Color fogColor;
            [Tooltip("Distance where the fog starts (m).")] public float fogNear;
            [Tooltip("Distance where the fog is opaque at the layer top (m).")] public float fogFar;
            [Tooltip("Distance where the fog is opaque at the layer bottom (m).")] public float fogFarBottom;
            [Tooltip("Ambient sky / equator / ground.")] public Color ambientSky, ambientEquator, ambientGround;
            [Tooltip("Sun colour and intensity.")] public Color sunColor; public float sunIntensity;
            [Tooltip("Wind 0..1, gustiness 0..1, rain wetness 0..1.")] public float wind, gustiness, wetness;
            [Tooltip("Particle rates 0..1: snow, blizzard streaks, rain, mist, spores, sand.")] public float snow, blizzard, rain, mist, spores, sand;
            [Tooltip("Bloom intensity.")] public float bloom;
            [Tooltip("Ambience loop volumes: wind, rain.")] public float windVolume, rainVolume;
            [Tooltip("Sky rim light on silhouettes (0..1).")] public float rim;
            [Tooltip("Height fog density looking down (per metre) and its reach below the camera (m).")] public float heightFog, heightReach;
            [Tooltip("Colour grading: post exposure (EV), contrast and saturation (-100..100), white balance temperature (-100..100).")] public float exposure, contrast, saturation, temperature;
            [Tooltip("Vignette intensity (0..1).")] public float vignette;
            [Tooltip("Sun shaft strength (0 = none).")] public float shafts;
            [Tooltip("Open sky above (0 = cavern roof, 1 = the sky with its clouds is drawn).")] public float sky;
            [Tooltip("Zenith colour of the open sky (the horizon is the fog).")] public Color skyZenith;
            [Tooltip("Volumetric sunlight strength (0 = none).")] public float volumetric;
            [Tooltip("Falling petals rate 0..1.")] public float petals;
        }

        private static readonly int WindId = Shader.PropertyToID("_AbyssWind"), GustId = Shader.PropertyToID("_AbyssGust"), WetId = Shader.PropertyToID("_AbyssWetness"), LookId = Shader.PropertyToID("_AbyssLook"), ZenithId = Shader.PropertyToID("_AbyssSkyZenith"), HorizonId = Shader.PropertyToID("_AbyssSkyHorizon");
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Layer definitions (Y ranges).")] private AbyssLayerSO[] layers;
        [SerializeField, Tooltip("One profile per layer id (0 = hub).")] private Profile[] profiles;
        [SerializeField, Tooltip("Explorer (depth sampling).")] private Transform explorer;
        [SerializeField, Tooltip("Sun.")] private Light sun;
        [SerializeField, Tooltip("Post-processing volume (bloom).")] private Volume volume;
        [SerializeField, Tooltip("Wind zone pushing weather particles.")] private WindZone windZone;
        [SerializeField, Tooltip("Particles: snow, blizzard, rain, mist, spores, sand, petals.")] private ParticleSystem[] emitters = new ParticleSystem[7];
        [SerializeField, Tooltip("Max emission of each particle system (per second).")] private float[] maxRates = new float[7];
        [SerializeField, Tooltip("Looping wind ambience.")] private AudioSource windLoop;
        [SerializeField, Tooltip("Looping rain ambience.")] private AudioSource rainLoop;
        [SerializeField, Tooltip("Sand protection (goggles/skills) dims the sandstorm.")] private PlayerStatsModifier modifiers;
        [SerializeField, Tooltip("Gameplay camera: far plane follows the fog so hidden terrain is never rendered.")] private Camera view;
        [SerializeField, Tooltip("Extra far-plane distance past the opaque fog (m)."), Range(0f, 100f)] private float farMargin = 25f;
        [Header("Tuning")]
        [SerializeField, Tooltip("Blend speed toward the target look (1/s)."), Range(0.1f, 10f)] private float blendSpeed = 1.5f;
        [SerializeField, Tooltip("Gust noise frequency (Hz)."), Range(0.01f, 2f)] private float gustFrequency = 0.18f;
        [SerializeField, Tooltip("Wind direction drift (deg/s)."), Range(0f, 20f)] private float windDrift = 2.5f;
        [SerializeField, Tooltip("Fraction of a layer's depth after which its look starts leaning toward the next layer."), Range(0.5f, 1f)] private float edgeBlendFrom = 0.96f;
        private Profile current;
        private Bloom bloom;
        private ColorAdjustments grading;
        private WhiteBalance balance;
        private Vignette vignette;
        private bool initialized;
        private float windYaw = 35f;
        [Header("Surface day and night")]
        [SerializeField, Tooltip("Moonlight colour.")] private Color moonColor = new Color(0.55f, 0.65f, 1f);
        [SerializeField, Tooltip("Sun colour at sunrise and sunset.")] private Color duskSunColor = new Color(1f, 0.55f, 0.3f);
        [SerializeField, Tooltip("Fog and horizon colour at full night.")] private Color nightFogColor = new Color(0.04f, 0.06f, 0.11f);
        [SerializeField, Tooltip("Fog tint at sunrise and sunset.")] private Color duskFogColor = new Color(0.86f, 0.56f, 0.42f);
        [SerializeField, Tooltip("Sky zenith colour at full night.")] private Color nightZenithColor = new Color(0.01f, 0.02f, 0.06f);
        [SerializeField, Tooltip("Ambient tint at full night.")] private Color nightAmbientTint = new Color(0.55f, 0.65f, 1f);
        private DayNightCycle clock;
        private Quaternion baseSun;
        private bool sunCached;

        /// <summary>Current blended profile (tests).</summary>
        public Profile Current => current;
        private IAudioVolumes volumes;
        /// <summary>Current gust envelope 0..1.</summary>
        public float Gust { get; private set; }

        /// <summary>Wires generated assets; called by BatchSceneBuilder.</summary>
        public void Configure(AbyssLayerSO[] definitions, Profile[] looks, Transform target, Light light, Volume post, WindZone zone, ParticleSystem[] systems, float[] rates, AudioSource wind, AudioSource rain, PlayerStatsModifier stats)
        { layers = definitions; profiles = looks; explorer = target; sun = light; volume = post; windZone = zone; emitters = systems; maxRates = rates; windLoop = wind; rainLoop = rain; modifiers = stats; }

        /// <summary>Wires the gameplay camera whose far plane and background follow the fog; called by BatchSceneBuilder.</summary>
        public void ConfigureCamera(Camera camera) => view = camera;

        private void OnEnable()
        {
            if (volume != null && volume.profile != null)
            {
                volume.profile.TryGet(out bloom); volume.profile.TryGet(out grading); volume.profile.TryGet(out balance); volume.profile.TryGet(out vignette);
            }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            if (view != null) view.clearFlags = CameraClearFlags.SolidColor;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            for (int i = 0; i < emitters.Length; i++) if (emitters[i] != null && !emitters[i].isPlaying) emitters[i].Play(true);
            if (windLoop != null && !windLoop.isPlaying) windLoop.Play();
            if (rainLoop != null && !rainLoop.isPlaying) rainLoop.Play();
            initialized = false;
        }

        private void OnDisable()
        {
            Shader.SetGlobalVector(WindId, Vector4.zero); Shader.SetGlobalFloat(GustId, 0f); Shader.SetGlobalFloat(WetId, 0f); Shader.SetGlobalVector(LookId, Vector4.zero);
            SunShafts.Strength = 0f; VolumetricLight.Strength = 0f;
        }

        /// <summary>Samples the target profile for a world height (blends from this layer to the next with depth).</summary>
        public Profile Sample(float y)
        {
            int index = -1; float t = 0f;
            for (int i = 0; i < layers.Length; i++)
            {
                AbyssLayerSO layer = layers[i];
                if (layer == null || y > layer.UpperY || y < layer.LowerY) continue;
                index = Mathf.Clamp(layer.LayerId, 0, profiles.Length - 1);
                t = Mathf.InverseLerp(layer.UpperY, layer.LowerY, y);
                break;
            }
            if (index < 0) index = y > 0f ? 0 : profiles.Length - 1;
            Profile a = profiles[index];
            a.fogFar = Mathf.Lerp(a.fogFar, a.fogFarBottom, t);
            // the last few metres of a layer lean toward the next one so boundaries never pop
            float edge = Mathf.InverseLerp(edgeBlendFrom, 1f, t);
            if (edge > 0f && index + 1 < profiles.Length) a = Lerp(a, profiles[index + 1], edge * 0.5f);
            return a;
        }

        private void Update()
        {
            if (explorer == null || profiles == null || profiles.Length == 0) return;
            float dt = Time.deltaTime;
            Profile target = Sample(explorer.position.y);
            current = initialized ? Lerp(current, target, 1f - Mathf.Exp(-blendSpeed * dt)) : target;
            initialized = true;
            float time = Time.time;
            float noise = Mathf.PerlinNoise(time * gustFrequency, 3.7f);
            Gust = Mathf.Clamp01(Mathf.SmoothStep(0f, 1f, (noise - 0.35f) * 2.2f) * current.gustiness);
            windYaw += windDrift * dt * (Mathf.PerlinNoise(time * 0.05f, 9.1f) - 0.5f) * 2f;
            float yaw = windYaw * Mathf.Deg2Rad;
            Vector3 direction = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            float strength = current.wind;
            Shader.SetGlobalVector(WindId, new Vector4(direction.x, 0f, direction.z, strength));
            Shader.SetGlobalFloat(GustId, Gust);
            Shader.SetGlobalFloat(WetId, current.wetness);
            if (windZone != null)
            {
                windZone.transform.rotation = Quaternion.LookRotation(direction);
                windZone.windMain = strength * (1f + Gust * 2f) * 6f; windZone.windTurbulence = strength * 1.5f;
            }
            Profile shown = current;
            if (clock == null) GameBootstrap.Instance?.Services.TryGet(out clock);
            float surface = clock != null ? clock.SurfaceWeight(explorer.position.y) : 0f;
            if (surface > 0f) ApplyDayNight(ref shown, surface); // only the open surface has a sky that turns
            if (sun != null)
            {
                if (!sunCached) { baseSun = sun.transform.rotation; sunCached = true; }
                sun.transform.rotation = surface > 0f ? Quaternion.Slerp(baseSun, clock.LightRotation, surface) : baseSun;
            }
            RenderSettings.fogColor = shown.fogColor; RenderSettings.fogStartDistance = shown.fogNear; RenderSettings.fogEndDistance = shown.fogFar;
            if (view != null) { view.backgroundColor = shown.fogColor; view.farClipPlane = shown.fogFar + farMargin; }
            RenderSettings.ambientSkyColor = shown.ambientSky; RenderSettings.ambientEquatorColor = shown.ambientEquator; RenderSettings.ambientGroundColor = shown.ambientGround;
            if (sun != null) { sun.color = shown.sunColor; sun.intensity = shown.sunIntensity; }
            if (bloom != null) { bloom.active = shown.bloom > 0.01f; bloom.intensity.Override(shown.bloom); }
            if (grading != null) { grading.postExposure.Override(shown.exposure); grading.contrast.Override(shown.contrast); grading.saturation.Override(shown.saturation); }
            if (balance != null) balance.temperature.Override(shown.temperature);
            if (vignette != null) vignette.intensity.Override(shown.vignette);
            Shader.SetGlobalVector(LookId, new Vector4(shown.rim, shown.heightFog, shown.heightReach, 0f));
            SunShafts.Strength = shown.shafts;
            VolumetricLight.Strength = shown.volumetric;
            Shader.SetGlobalColor(ZenithId, shown.skyZenith); Shader.SetGlobalColor(HorizonId, shown.fogColor);
            if (view != null) view.clearFlags = shown.sky > 0.5f ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor; // open layers show the sky and its clouds
            float sandScale = modifiers != null ? Mathf.Lerp(1f, 0.4f, modifiers.SandProtection) : 1f;
            SetRate(0, shown.snow); SetRate(1, shown.blizzard * (0.35f + Gust)); SetRate(2, shown.rain);
            SetRate(3, shown.mist); SetRate(4, shown.spores); SetRate(5, shown.sand * sandScale); SetRate(6, shown.petals);
            if (volumes == null) GameBootstrap.Instance?.Services.TryGet(out volumes);
            float ambience = volumes != null ? volumes.AmbienceVolume : 1f; // Options > Sound > Ambience
            if (windLoop != null) { windLoop.volume = shown.windVolume * (0.6f + 0.6f * Gust) * ambience; windLoop.pitch = 0.85f + 0.3f * Gust; }
            if (rainLoop != null) rainLoop.volume = shown.rainVolume * ambience;
        }

        /// <summary>Darkens and tints a profile by the surface time of day (weight = how much of the surface look applies).</summary>
        private void ApplyDayNight(ref Profile p, float weight)
        {
            GameBalanceSO tuning = clock.Balance;
            float n = clock.Night * weight, d = clock.Dusk * weight;
            p.sunColor = Color.Lerp(Color.Lerp(p.sunColor, duskSunColor, d * 0.7f), moonColor, n);
            p.sunIntensity *= Mathf.Lerp(1f, tuning.NightSunScale, n);
            float ambient = Mathf.Lerp(1f, tuning.NightAmbientScale, n);
            p.ambientSky = Color.Lerp(p.ambientSky, p.ambientSky * nightAmbientTint * ambient, n);
            p.ambientEquator = Color.Lerp(p.ambientEquator, p.ambientEquator * nightAmbientTint * ambient, n);
            p.ambientGround = Color.Lerp(p.ambientGround, p.ambientGround * nightAmbientTint * ambient, n);
            p.fogColor = Color.Lerp(Color.Lerp(p.fogColor, duskFogColor, d * 0.35f), nightFogColor, n * 0.9f);
            p.skyZenith = Color.Lerp(Color.Lerp(p.skyZenith, duskFogColor * 0.6f, d * 0.25f), nightZenithColor, n);
            p.exposure += tuning.NightExposure * n;
            p.shafts *= 1f - n; p.volumetric *= 1f - n; p.rim *= 1f - n * 0.6f;
        }

        private void SetRate(int index, float amount)
        {
            if (emitters == null || index >= emitters.Length || emitters[index] == null) return;
            ParticleSystem.EmissionModule emission = emitters[index].emission;
            emission.rateOverTimeMultiplier = Mathf.Max(0f, amount) * maxRates[index];
        }

        private static Profile Lerp(Profile a, Profile b, float t)
        {
            Profile r;
            r.fogColor = Color.Lerp(a.fogColor, b.fogColor, t); r.fogNear = Mathf.Lerp(a.fogNear, b.fogNear, t);
            r.fogFar = Mathf.Lerp(a.fogFar, b.fogFar, t); r.fogFarBottom = Mathf.Lerp(a.fogFarBottom, b.fogFarBottom, t);
            r.ambientSky = Color.Lerp(a.ambientSky, b.ambientSky, t); r.ambientEquator = Color.Lerp(a.ambientEquator, b.ambientEquator, t); r.ambientGround = Color.Lerp(a.ambientGround, b.ambientGround, t);
            r.sunColor = Color.Lerp(a.sunColor, b.sunColor, t); r.sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t);
            r.wind = Mathf.Lerp(a.wind, b.wind, t); r.gustiness = Mathf.Lerp(a.gustiness, b.gustiness, t); r.wetness = Mathf.Lerp(a.wetness, b.wetness, t);
            r.snow = Mathf.Lerp(a.snow, b.snow, t); r.blizzard = Mathf.Lerp(a.blizzard, b.blizzard, t); r.rain = Mathf.Lerp(a.rain, b.rain, t);
            r.mist = Mathf.Lerp(a.mist, b.mist, t); r.spores = Mathf.Lerp(a.spores, b.spores, t); r.sand = Mathf.Lerp(a.sand, b.sand, t);
            r.bloom = Mathf.Lerp(a.bloom, b.bloom, t); r.windVolume = Mathf.Lerp(a.windVolume, b.windVolume, t); r.rainVolume = Mathf.Lerp(a.rainVolume, b.rainVolume, t);
            r.rim = Mathf.Lerp(a.rim, b.rim, t); r.heightFog = Mathf.Lerp(a.heightFog, b.heightFog, t); r.heightReach = Mathf.Lerp(a.heightReach, b.heightReach, t);
            r.exposure = Mathf.Lerp(a.exposure, b.exposure, t); r.contrast = Mathf.Lerp(a.contrast, b.contrast, t); r.saturation = Mathf.Lerp(a.saturation, b.saturation, t);
            r.temperature = Mathf.Lerp(a.temperature, b.temperature, t); r.vignette = Mathf.Lerp(a.vignette, b.vignette, t); r.shafts = Mathf.Lerp(a.shafts, b.shafts, t);
            r.sky = Mathf.Lerp(a.sky, b.sky, t); r.skyZenith = Color.Lerp(a.skyZenith, b.skyZenith, t); r.volumetric = Mathf.Lerp(a.volumetric, b.volumetric, t); r.petals = Mathf.Lerp(a.petals, b.petals, t);
            return r;
        }
    }
}
