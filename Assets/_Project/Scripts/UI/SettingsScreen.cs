using Abyss.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Options window with tabs (Sound, Graphics, Backdrop, General); every change applies and persists at once.</summary>
    public sealed class SettingsScreen : UIScreen
    {
        /// <summary>Stable option ids used by generated rows.</summary>
        public enum Option { Master, Music, Effects, Ambience, Quality, Resolution, Fullscreen, VSync, FrameCap, Language, Reduced, Tutorials, Sensitivity }
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Screen stack.")] private UIManager manager;
        [SerializeField, Tooltip("Persisted options.")] private SettingsService settings;
        [SerializeField, Tooltip("Tab buttons in page order.")] private Button[] tabs;
        [SerializeField, Tooltip("Tab pages in the same order.")] private GameObject[] pages;
        [SerializeField, Tooltip("All option rows.")] private SettingRow[] rows;
        [SerializeField, Tooltip("Close button.")] private Button close;
        [SerializeField, Tooltip("Full-screen veil.")] private GameObject backdrop;
        [SerializeField, Tooltip("Highlight colors: idle, selected tab.")] private Color tabIdle = new Color(1f, 1f, 1f, 0.55f), tabSelected = Color.white;
        private LocalizationService localization;
        private int page;
        /// <summary>Wires the generated window.</summary>
        public void ConfigureSettings(UIManager stack, SettingsService service, Button[] tabButtons, GameObject[] tabPages, SettingRow[] optionRows, Button exit, GameObject shade)
        { manager = stack; settings = service; tabs = tabButtons; pages = tabPages; rows = optionRows; close = exit; backdrop = shade; }
        private void Awake()
        {
            for (int i = 0; i < tabs.Length; i++) { int index = i; tabs[i].onClick.AddListener(() => Select(index)); }
        }
        private void OnEnable()
        {
            close.onClick.AddListener(Close); settings.Changed += Refresh;
            for (int i = 0; i < rows.Length; i++) rows[i].Stepped += Step;
            if (GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += Refresh;
        }
        private void OnDisable()
        {
            close.onClick.RemoveListener(Close); if (settings != null) settings.Changed -= Refresh;
            for (int i = 0; i < rows.Length; i++) rows[i].Stepped -= Step;
            if (localization != null) localization.Changed -= Refresh;
        }
        /// <summary>Opens the options over the current screen.</summary>
        public void Open() { if (!IsOpen) manager.Push(this); }
        private void Close() { if (IsOpen) manager.Pop(); }
        protected override void OnOpen() { if (backdrop != null) backdrop.SetActive(true); Select(page); }
        protected override void OnClose() { if (backdrop != null) backdrop.SetActive(false); }
        private void Select(int index)
        {
            page = Mathf.Clamp(index, 0, pages.Length - 1);
            for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == page);
            for (int i = 0; i < tabs.Length; i++) { Graphic g = tabs[i].targetGraphic; if (g != null) g.color = i == page ? tabSelected : tabIdle; }
            Refresh();
        }
        private void Step(int id, int direction)
        {
            switch ((Option)id)
            {
                case Option.Master: settings.StepVolume(SettingsService.Channel.Master, direction); break;
                case Option.Music: settings.StepVolume(SettingsService.Channel.Music, direction); break;
                case Option.Effects: settings.StepVolume(SettingsService.Channel.Effects, direction); break;
                case Option.Ambience: settings.StepVolume(SettingsService.Channel.Ambience, direction); break;
                case Option.Quality: settings.StepQuality(direction); break;
                case Option.Resolution: settings.StepResolution(direction); break;
                case Option.Fullscreen: settings.ToggleFullscreen(); break;
                case Option.VSync: settings.ToggleVSync(); break;
                case Option.FrameCap: settings.StepFrameCap(direction); break;
                case Option.Language: settings.ToggleLanguage(); break;
                case Option.Reduced: settings.ToggleReducedEffects(); break;
                case Option.Tutorials: settings.ToggleTutorials(); break;
                case Option.Sensitivity: settings.StepSensitivity(direction); break;
            }
        }
        private static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";
        private static string OnOff(bool v) => Loc.Get(v ? "settings.on" : "settings.off");
        private void Refresh()
        {
            if (!IsOpen) return;
            for (int i = 0; i < rows.Length; i++)
            {
                string text;
                switch ((Option)rows[i].OptionId)
                {
                    case Option.Master: text = Percent(settings.GetVolume(SettingsService.Channel.Master)); break;
                    case Option.Music: text = Percent(settings.GetVolume(SettingsService.Channel.Music)); break;
                    case Option.Effects: text = Percent(settings.GetVolume(SettingsService.Channel.Effects)); break;
                    case Option.Ambience: text = Percent(settings.GetVolume(SettingsService.Channel.Ambience)); break;
                    case Option.Quality: text = Loc.Get("settings.quality." + settings.Quality); break;
                    case Option.Resolution: text = settings.ResolutionCaption; break;
                    case Option.Fullscreen: text = OnOff(settings.Fullscreen); break;
                    case Option.VSync: text = OnOff(settings.VSync); break;
                    case Option.FrameCap: text = settings.FrameCap > 0 ? settings.FrameCap + " FPS" : Loc.Get("settings.unlimited"); break;
                    case Option.Language: text = settings.English ? "English" : "Español"; break;
                    case Option.Reduced: text = OnOff(settings.ReducedEffects); break;
                    case Option.Tutorials: text = OnOff(settings.Tutorials); break;
                    default: text = settings.Sensitivity.ToString("0.0") + "x"; break;
                }
                rows[i].SetValue(text);
            }
        }
    }
}
