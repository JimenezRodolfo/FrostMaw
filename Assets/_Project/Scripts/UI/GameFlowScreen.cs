using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Main, pause and death presentation; expedition and flow services own all gameplay changes.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class GameFlowScreen : UIScreen
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Flow transitions.")] private GameStateManager flow;
        [SerializeField, Tooltip("Screen ownership.")] private UIManager manager;
        [SerializeField, Tooltip("Save/load and explicit respawn.")] private ExpeditionController expedition;
        [SerializeField, Tooltip("Headings and contextual guidance.")] private TMP_Text title, help;
        [SerializeField, Tooltip("Continue/respawn, load, title and language.")] private Button primary, load, mainMenu, language;
        [SerializeField, Tooltip("Dynamic primary button caption.")] private TMP_Text primaryLabel, menuLabel;
        [SerializeField, Tooltip("Full-screen background.")] private GameObject backdrop;
        [Header("Batch 9")]
        [SerializeField, Tooltip("New game, options and quit (title only for new game / quit).")] private Button newGame, options, quit;
        [SerializeField, Tooltip("Difficulty choice.")] private NewGameScreen newGameScreen;
        [SerializeField, Tooltip("Tabbed options.")] private SettingsScreen settingsScreen;
        [SerializeField, Tooltip("New expedition and Extreme ending.")] private NewGameFlow starter;
        [SerializeField, Tooltip("Buttons moved into Options (hidden here).")] private GameObject[] retired = System.Array.Empty<GameObject>();
        [SerializeField, Tooltip("Menu buttons in display order; visible ones are stacked without gaps.")] private RectTransform[] stacked = System.Array.Empty<RectTransform>();
        [SerializeField, Tooltip("Top of the stack and step between buttons (px).")] private float stackTop = -258f, stackStep = 82f;
        private CampaignController campaign;
        private GameEvents events;
        private LocalizationService localization;
        private bool switching, awaitingLoad, cinematic;
        private Vector2 helpSize, primaryPosition;
        private float helpFont;
        /// <summary>Root menu and death screens cannot be dismissed to reveal unowned gameplay.</summary>
        public override bool CanCancel => flow.State == GameState.Paused;
        /// <summary>Wires the generated main/pause/death screen.</summary>
        public void ConfigureFlow(GameStateManager state, UIManager stack, ExpeditionController session, TMP_Text heading, TMP_Text hint, Button action, TMP_Text caption, Button disk, Button menu, TMP_Text menuCaption, Button locale, GameObject shade)
        { flow = state; manager = stack; expedition = session; title = heading; help = hint; primary = action; primaryLabel = caption; load = disk; mainMenu = menu; menuLabel = menuCaption; language = locale; backdrop = shade; }
        /// <summary>Wires the Batch 9 title additions.</summary>
        public void ConfigureBatch9(Button begin, Button settings, Button exit, NewGameScreen difficulty, SettingsScreen optionsScreen, NewGameFlow flowStarter, GameObject[] moved)
        { newGame = begin; options = settings; quit = exit; newGameScreen = difficulty; settingsScreen = optionsScreen; starter = flowStarter; retired = moved ?? System.Array.Empty<GameObject>(); }
        /// <summary>Wires the button stack order and spacing.</summary>
        public void ConfigureStack(RectTransform[] order, float top, float step) { stacked = order ?? System.Array.Empty<RectTransform>(); stackTop = top; stackStep = step; }
        [SerializeField, Tooltip("Game logo shown on the title screen in place of the title text.")] private GameObject logo;
        [SerializeField, Tooltip("Paper box behind pause/death text; hidden on the title screen (buttons float over the film).")] private Image frame;
        /// <summary>Wires the title logo and the box it replaces; called by BatchSceneBuilder.</summary>
        public void ConfigureLogo(GameObject art, Image box) { logo = art; frame = box; }
        private bool Extreme => campaign != null || GameBootstrap.Instance.Services.TryGet(out campaign) ? campaign.Extreme : false;
        private bool FreshTitle => flow.State == GameState.Menu && !SessionLaunch.SessionDirty;
        private void Awake() { events = GameBootstrap.Instance.Events; expedition.AutomaticRespawn = false; helpSize = help.rectTransform.sizeDelta; primaryPosition = ((RectTransform)primary.transform).anchoredPosition; helpFont = help.fontSize; }
        private void OnEnable()
        {
            events.EndingCinematicChanged += OnCinematic; events.GameStateChanged += OnState; events.ExpeditionChanged += Refresh;
            GameBootstrap.Instance.Services.TryGet(out localization); if (localization != null) localization.Changed += Refresh;
            primary.onClick.AddListener(Continue); load.onClick.AddListener(Load); mainMenu.onClick.AddListener(Menu); language.onClick.AddListener(Language);
            if (newGame != null) newGame.onClick.AddListener(OpenNewGame); if (options != null) options.onClick.AddListener(OpenOptions); if (quit != null) quit.onClick.AddListener(Quit);
        }
        private void OnDisable()
        {
            if (events == null) return;
            events.EndingCinematicChanged -= OnCinematic; events.GameStateChanged -= OnState; events.ExpeditionChanged -= Refresh;
            if (localization != null) localization.Changed -= Refresh;
            primary.onClick.RemoveListener(Continue); load.onClick.RemoveListener(Load); mainMenu.onClick.RemoveListener(Menu); language.onClick.RemoveListener(Language);
            if (newGame != null) newGame.onClick.RemoveListener(OpenNewGame); if (options != null) options.onClick.RemoveListener(OpenOptions); if (quit != null) quit.onClick.RemoveListener(Quit);
        }
        private void OpenNewGame() { if (newGameScreen != null) newGameScreen.Open(); }
        private void OpenOptions() { if (settingsScreen != null) settingsScreen.Open(); }
        private static void Quit() { Application.Quit(); }
        private void Update()
        {
            if (!awaitingLoad || expedition.HasPendingIO) return;
            awaitingLoad = false; if (expedition.LastIoSucceeded) flow.BeginPlaying();
        }
        private void OnState(GameState state)
        {
            switching = true; manager.CloseAll(); switching = false;
            if (state == GameState.Playing) backdrop.SetActive(false); // also when this screen was covered (hidden) as the stack closed
            if (state != GameState.Playing && state != GameState.Boot && !(state == GameState.Ending && cinematic)) manager.Push(this);
        }
        private void OnCinematic(bool value) { cinematic = value; if (!value && flow.State == GameState.Ending) manager.Push(this); }
        protected override void OnOpen() { backdrop.SetActive(true); Refresh(); }
        protected override void OnClose()
        {
            if (manager.IsStacked(this)) return; // covered by Options / New game: keep the backdrop and the pause
            backdrop.SetActive(false); if (!switching && flow.State == GameState.Paused) flow.BeginPlaying(); }
        private void Continue()
        {
            if (flow.State == GameState.Dead && Extreme && starter != null) { primary.interactable = false; starter.EndExtremeRun(); return; }
            if (FreshTitle) { Load(); return; } // a fresh title resumes the saved expedition
            ContinueLive();
        }
        private void ContinueLive() { if (flow.State == GameState.Dead) { primary.interactable = mainMenu.interactable = false; expedition.RequestRespawn(); } else if (flow.State == GameState.Ending) flow.ShowMenu(); else flow.BeginPlaying(); }
        private void Load() { if (awaitingLoad) return; awaitingLoad = true; expedition.RequestLoad(); }
        private void Menu() { if (flow.State == GameState.Dead) { primary.interactable = mainMenu.interactable = false; expedition.RequestRespawn(true); } else flow.ShowMenu(); }
        private void Language() { if (localization != null) localization.SetEnglish(!localization.English); }
        private void Refresh()
        {
            if (!IsOpen) return;
            GameState state = flow.State; bool dead = state == GameState.Dead, ending = state == GameState.Ending;
            title.text = Loc.Get(ending ? "ending.victory" : dead ? "flow.dead" : state == GameState.Paused ? "flow.paused" : "flow.title");
            bool extremeDeath = dead && Extreme, fresh = FreshTitle;
            bool showLogo = logo != null && state == GameState.Menu; // pause, death and the ending keep their written heading
            if (logo != null && logo.activeSelf != showLogo) logo.SetActive(showLogo);
            title.enabled = !showLogo; help.enabled = !showLogo;
            if (frame != null) frame.enabled = logo == null || !showLogo;
            if (extremeDeath) title.text = Loc.Get("flow.extreme_dead");
            help.text = ending ? Loc.Get("ending.credits") : extremeDeath ? Loc.Get("flow.extreme_help") : dead ? string.Format(Loc.Get("flow.death_hint"), Loc.Get(expedition.GetCamp(expedition.LastCampIndex).NameKey)) : Loc.Get(fresh ? "flow.help_title" : "flow.help");
            primaryLabel.text = Loc.Get(ending ? "flow.menu" : extremeDeath ? "flow.extreme_title" : dead ? "flow.respawn" : "flow.continue"); primary.interactable = mainMenu.interactable = !expedition.IsRespawning;
            primary.gameObject.SetActive(!fresh || expedition.HasSaveFile);
            load.gameObject.SetActive(!dead && !ending && !fresh); mainMenu.gameObject.SetActive(state == GameState.Paused || (dead && !extremeDeath)); menuLabel.text = Loc.Get(dead ? "flow.hub" : "flow.menu"); language.gameObject.SetActive(false);
            if (newGame != null) newGame.gameObject.SetActive(state == GameState.Menu); if (quit != null) quit.gameObject.SetActive(state == GameState.Menu);
            if (options != null) options.gameObject.SetActive(!dead && !ending);
            for (int i = 0; i < retired.Length; i++) if (retired[i] != null) retired[i].SetActive(false);
            help.rectTransform.sizeDelta = ending ? new Vector2(helpSize.x, 310f) : helpSize;
            ((RectTransform)primary.transform).anchoredPosition = ending ? new Vector2(primaryPosition.x, -475f) : primaryPosition;
            help.fontSize = ending ? 22f : helpFont; help.enableAutoSizing = ending; help.fontSizeMin = 16f; help.fontSizeMax = 22f;
            if (ending) return;
            float y = stackTop;
            for (int i = 0; i < stacked.Length; i++)
            {
                RectTransform b = stacked[i];
                if (b == null || !b.gameObject.activeSelf) continue;
                b.anchoredPosition = new Vector2(b.anchoredPosition.x, y); y -= stackStep;
            }
        }
    }
}
