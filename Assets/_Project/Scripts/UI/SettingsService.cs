using System;
using Abyss.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Abyss.UI
{
    /// <summary>Player options persisted in PlayerPrefs and applied at boot: audio volumes, graphics and general preferences.</summary>
    [DefaultExecutionOrder(-700), DisallowMultipleComponent]
    public sealed class SettingsService : MonoBehaviour, ILookSettings, IAudioVolumes
    {
        /// <summary>Volume channels.</summary>
        public enum Channel { Master, Music, Effects, Ambience }
        private const string Prefix = "abyss.settings.";
        private static readonly int[] FrameCaps = { 30, 60, 120, 144, 0 };
        private static readonly float[] RenderScales = { 0.7f, 0.85f, 1f, 1f };
        private static readonly float[] ShadowDistances = { 45f, 90f, 150f, 230f };
        private static readonly int[] Msaa = { 1, 2, 4, 4 };
        /// <summary>Number of graphics presets (Low, Medium, High, Ultra).</summary>
        public const int QualityCount = 4;
        private UniversalRenderPipelineAsset pipeline;
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Screen effects owner (reduced effects).")] private EnvironmentFeedback feedback;
        private readonly float[] volumes = { 1f, 0.7f, 0.9f, 0.8f };
        private Resolution[] resolutions = Array.Empty<Resolution>();
        private LocalizationService localization;
        /// <summary>Raised after any option change.</summary>
        public event Action Changed;
        /// <summary>Graphics quality preset index.</summary>
        public int Quality { get; private set; }
        /// <summary>Selected resolution index.</summary>
        public int ResolutionIndex { get; private set; }
        /// <summary>Fullscreen window.</summary>
        public bool Fullscreen { get; private set; } = true;
        /// <summary>Vertical sync.</summary>
        public bool VSync { get; private set; } = true;
        /// <summary>Index in the frame cap list (last = unlimited).</summary>
        public int FrameCapIndex { get; private set; } = 1;
        /// <summary>Reduced screen effects.</summary>
        public bool ReducedEffects { get; private set; }
        /// <summary>Show tutorial pop-ups.</summary>
        public bool Tutorials { get; private set; } = true;
        /// <summary>Camera sensitivity multiplier.</summary>
        public float Sensitivity { get; private set; } = 1f;
        /// <summary>Number of selectable resolutions.</summary>
        public int ResolutionCount => resolutions.Length;
        /// <summary>Frame cap value (0 = unlimited).</summary>
        public int FrameCap => FrameCaps[FrameCapIndex];
        /// <summary>Wires optional presentation targets.</summary>
        public void Configure(EnvironmentFeedback effects) => feedback = effects;
        private void Awake()
        {
            GameBootstrap.Instance.Services.Register(this); GameBootstrap.Instance.Services.Register<ILookSettings>(this); GameBootstrap.Instance.Services.Register<IAudioVolumes>(this);
            resolutions = Screen.resolutions;
            for (int i = 0; i < volumes.Length; i++) volumes[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "volume." + i, volumes[i]));
            Quality = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "quality", 2), 0, QualityCount - 1);
            ResolutionIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "resolution", CurrentResolution()), 0, Mathf.Max(0, resolutions.Length - 1));
            Fullscreen = PlayerPrefs.GetInt(Prefix + "fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            VSync = PlayerPrefs.GetInt(Prefix + "vsync", 1) == 1;
            FrameCapIndex = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "framecap", 1), 0, FrameCaps.Length - 1);
            ReducedEffects = PlayerPrefs.GetInt(Prefix + "reduced", 0) == 1;
            Tutorials = PlayerPrefs.GetInt(Prefix + "tutorials", 1) == 1;
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "sensitivity", 1f), 0.3f, 2.5f);
        }
        private void OnDestroy() { GameBootstrap.Instance?.Services.Unregister(this); GameBootstrap.Instance?.Services.Unregister<ILookSettings>(this); }
        private void Start()
        {
            ApplyAudio(); ApplyGraphics(false);
            if (feedback != null && feedback.ReducedEffects != ReducedEffects) feedback.ToggleReducedEffects();
            if (GameBootstrap.Instance.Services.TryGet(out localization) && PlayerPrefs.HasKey(Prefix + "english")) localization.SetEnglish(PlayerPrefs.GetInt(Prefix + "english") == 1);
        }
        private int CurrentResolution()
        {
            for (int i = 0; i < resolutions.Length; i++) if (resolutions[i].width == Screen.width && resolutions[i].height == Screen.height) return i;
            return Mathf.Max(0, resolutions.Length - 1);
        }
        /// <summary>Reads a channel volume (0-1).</summary>
        public float GetVolume(Channel channel) => volumes[(int)channel];
        /// <summary>Effects volume (IAudioVolumes).</summary>
        public float EffectsVolume => volumes[(int)Channel.Effects];
        /// <summary>Ambience volume (IAudioVolumes).</summary>
        public float AmbienceVolume => volumes[(int)Channel.Ambience];
        /// <summary>Effective volume of a channel including master (for audio players).</summary>
        public float Effective(Channel channel) => channel == Channel.Master ? volumes[0] : volumes[(int)channel];
        /// <summary>Steps a channel volume by tenths.</summary>
        public void StepVolume(Channel channel, int direction)
        {
            int i = (int)channel; volumes[i] = Mathf.Clamp01(Mathf.Round(volumes[i] * 10f + direction) / 10f);
            PlayerPrefs.SetFloat(Prefix + "volume." + i, volumes[i]); ApplyAudio(); Commit();
        }
        private void ApplyAudio() => AudioListener.volume = volumes[0];
        /// <summary>Cycles the quality preset.</summary>
        public void StepQuality(int direction) { Quality = Wrap(Quality + direction, QualityCount); PlayerPrefs.SetInt(Prefix + "quality", Quality); ApplyGraphics(false); Commit(); }
        /// <summary>Cycles the resolution.</summary>
        public void StepResolution(int direction) { if (resolutions.Length == 0) return; ResolutionIndex = Wrap(ResolutionIndex + direction, resolutions.Length); PlayerPrefs.SetInt(Prefix + "resolution", ResolutionIndex); ApplyGraphics(true); Commit(); }
        /// <summary>Toggles fullscreen.</summary>
        public void ToggleFullscreen() { Fullscreen = !Fullscreen; PlayerPrefs.SetInt(Prefix + "fullscreen", Fullscreen ? 1 : 0); ApplyGraphics(true); Commit(); }
        /// <summary>Toggles vertical sync.</summary>
        public void ToggleVSync() { VSync = !VSync; PlayerPrefs.SetInt(Prefix + "vsync", VSync ? 1 : 0); ApplyGraphics(false); Commit(); }
        /// <summary>Cycles the frame cap.</summary>
        public void StepFrameCap(int direction) { FrameCapIndex = Wrap(FrameCapIndex + direction, FrameCaps.Length); PlayerPrefs.SetInt(Prefix + "framecap", FrameCapIndex); ApplyGraphics(false); Commit(); }
        /// <summary>Toggles reduced screen effects.</summary>
        public void ToggleReducedEffects()
        { ReducedEffects = !ReducedEffects; PlayerPrefs.SetInt(Prefix + "reduced", ReducedEffects ? 1 : 0); if (feedback != null && feedback.ReducedEffects != ReducedEffects) feedback.ToggleReducedEffects(); Commit(); }
        /// <summary>Toggles tutorial pop-ups.</summary>
        public void ToggleTutorials() { Tutorials = !Tutorials; PlayerPrefs.SetInt(Prefix + "tutorials", Tutorials ? 1 : 0); Commit(); }
        /// <summary>Steps camera sensitivity.</summary>
        public void StepSensitivity(int direction) { Sensitivity = Mathf.Clamp(Mathf.Round(Sensitivity * 10f + direction) / 10f, 0.3f, 2.5f); PlayerPrefs.SetFloat(Prefix + "sensitivity", Sensitivity); Commit(); }
        /// <summary>Toggles Spanish / English.</summary>
        public void ToggleLanguage()
        {
            if (localization == null && !GameBootstrap.Instance.Services.TryGet(out localization)) return;
            localization.SetEnglish(!localization.English); PlayerPrefs.SetInt(Prefix + "english", localization.English ? 1 : 0); Commit();
        }
        /// <summary>Whether the UI is in English.</summary>
        public bool English => localization != null && localization.English;
        /// <summary>Readable resolution caption.</summary>
        public string ResolutionCaption => resolutions.Length == 0 ? Screen.width + " x " + Screen.height : resolutions[ResolutionIndex].width + " x " + resolutions[ResolutionIndex].height;
        private void ApplyGraphics(bool resolution)
        {
            if (pipeline == null && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset source)
            { pipeline = Instantiate(source); pipeline.name = source.name + " (runtime)"; QualitySettings.renderPipeline = pipeline; } // a runtime copy: never edits the project asset
            if (pipeline != null) { pipeline.renderScale = RenderScales[Quality]; pipeline.shadowDistance = ShadowDistances[Quality]; pipeline.msaaSampleCount = Msaa[Quality]; }
            QualitySettings.vSyncCount = VSync ? 1 : 0; Application.targetFrameRate = VSync ? -1 : (FrameCap > 0 ? FrameCap : -1);
            if (resolution && resolutions.Length > 0 && !Application.isEditor)
                Screen.SetResolution(resolutions[ResolutionIndex].width, resolutions[ResolutionIndex].height, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            else if (!Application.isEditor) Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }
        private static int Wrap(int value, int count) => count <= 0 ? 0 : (value % count + count) % count;
        private void Commit() { PlayerPrefs.Save(); Changed?.Invoke(); }
    }
}
