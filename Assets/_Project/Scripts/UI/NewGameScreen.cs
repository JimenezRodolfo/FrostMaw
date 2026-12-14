using Abyss.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Difficulty choice (Easy/Normal/Hard) with an Extreme single-life checkbox and an irreversible-choice warning.</summary>
    public sealed class NewGameScreen : UIScreen
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Screen stack.")] private UIManager manager;
        [SerializeField, Tooltip("Starts the expedition.")] private NewGameFlow flow;
        [SerializeField, Tooltip("Difficulty cards in Difficulty order.")] private Button[] cards;
        [SerializeField, Tooltip("Card descriptions in Difficulty order.")] private TMP_Text[] descriptions;
        [SerializeField, Tooltip("Extreme checkbox button and its caption.")] private Button extremeToggle;
        [SerializeField, Tooltip("Extreme caption.")] private TMP_Text extremeLabel;
        [SerializeField, Tooltip("Warning and summary.")] private TMP_Text warning;
        [SerializeField, Tooltip("Begin and back.")] private Button begin, back;
        [SerializeField, Tooltip("Full-screen veil.")] private GameObject backdrop;
        [SerializeField, Tooltip("Card tint: idle, selected.")] private Color idle = new Color(1f, 1f, 1f, 0.5f), selected = Color.white;
        private Difficulty choice = Difficulty.Normal;
        private bool extreme;
        private LocalizationService localization;
        /// <summary>Wires the generated screen.</summary>
        public void ConfigureNewGame(UIManager stack, NewGameFlow starter, Button[] difficultyCards, TMP_Text[] cardText, Button toggle, TMP_Text toggleText, TMP_Text notice, Button start, Button cancel, GameObject shade)
        { manager = stack; flow = starter; cards = difficultyCards; descriptions = cardText; extremeToggle = toggle; extremeLabel = toggleText; warning = notice; begin = start; back = cancel; backdrop = shade; }
        private void Awake() { for (int i = 0; i < cards.Length; i++) { Difficulty d = (Difficulty)i; cards[i].onClick.AddListener(() => { choice = d; Refresh(); }); } }
        private void OnEnable()
        {
            extremeToggle.onClick.AddListener(Toggle); begin.onClick.AddListener(Begin); back.onClick.AddListener(Close);
            if (GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += Refresh;
        }
        private void OnDisable()
        {
            extremeToggle.onClick.RemoveListener(Toggle); begin.onClick.RemoveListener(Begin); back.onClick.RemoveListener(Close);
            if (localization != null) localization.Changed -= Refresh;
        }
        /// <summary>Opens the difficulty choice.</summary>
        public void Open() { if (!IsOpen) { choice = Difficulty.Normal; extreme = false; manager.Push(this); } }
        protected override void OnOpen() { if (backdrop != null) backdrop.SetActive(true); Refresh(); }
        protected override void OnClose() { if (backdrop != null) backdrop.SetActive(false); }
        private void Toggle() { extreme = !extreme; Refresh(); }
        private void Close() { if (IsOpen) manager.Pop(); }
        private void Begin() { manager.CloseAll(); flow.StartNewExpedition(choice, extreme); }
        private void Refresh()
        {
            if (!IsOpen) return;
            for (int i = 0; i < cards.Length; i++)
            {
                Graphic g = cards[i].targetGraphic; if (g != null) g.color = i == (int)choice ? selected : idle;
                descriptions[i].text = Loc.Get("newgame.desc." + i);
            }
            extremeLabel.text = (extreme ? "[X]  " : "[  ]  ") + Loc.Get("newgame.extreme");
            warning.text = string.Format(Loc.Get("newgame.warning"), Loc.Get("newgame.difficulty." + (int)choice)) + (extreme ? "\n" + Loc.Get("newgame.extreme_warning") : string.Empty);
        }
    }
}
