using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Quest log (J): the accepted quests with briefing, objective progress and rewards. J (or Follow) on the
    /// highlighted quest makes the HUD tracker and the compass follow it. Completed quests are not listed.</summary>
    public sealed class QuestLogScreen : UIScreen
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Screen stack.")] private UIManager manager;
        [SerializeField, Tooltip("Quest state.")] private CampaignController campaign;
        [SerializeField, Tooltip("Backpack for target names.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Camp names.")] private ExpeditionController expedition;
        [SerializeField, Tooltip("Compass switched on when a quest is chosen.")] private ObjectiveCompass compass;
        [SerializeField, Tooltip("Quest row buttons.")] private Button[] rows = new Button[0];
        [SerializeField, Tooltip("Row captions.")] private TMP_Text[] rowLabels = new TMP_Text[0];
        [SerializeField, Tooltip("Detail texts: title, briefing, objective, rewards, key help.")] private TMP_Text detailTitle, detailBody, detailObjective, detailRewards, help;
        [SerializeField, Tooltip("Follow, previous page, next page, close.")] private Button action, previous, next, close;
        [SerializeField, Tooltip("Follow caption.")] private TMP_Text actionLabel;
        [SerializeField, Tooltip("Full-screen veil.")] private GameObject backdrop;
        private readonly int[] visible = new int[256];
        private int visibleCount, page, selected = -1;
        private GameObject lastHighlight;
        private InputAction toggle;
        private GameEvents events;
        private LocalizationService localization;
        private bool menus;

        /// <summary>Wires the generated log; called by BatchSceneBuilder.</summary>
        public void ConfigureLog(UIManager stack, CampaignController quests, InventoryComponent backpack, ExpeditionController session, ObjectiveCompass dial,
            Button[] list, TMP_Text[] labels, TMP_Text heading, TMP_Text briefing, TMP_Text goal, TMP_Text reward, TMP_Text keys,
            Button follow, TMP_Text followLabel, Button back, Button forward, Button exit, GameObject shade)
        {
            manager = stack; campaign = quests; inventory = backpack; expedition = session; compass = dial; rows = list; rowLabels = labels;
            detailTitle = heading; detailBody = briefing; detailObjective = goal; detailRewards = reward; help = keys;
            action = follow; actionLabel = followLabel; previous = back; next = forward; close = exit; backdrop = shade;
        }

        /// <summary>Quest index the explorer is pointing at (highlighted row, else the selected one), or -1.</summary>
        public int Highlighted
        {
            get
            {
                GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                for (int i = 0; i < rows.Length; i++)
                {
                    if (rows[i] == null || rows[i].gameObject != current) continue;
                    int index = page * rows.Length + i; if (index < visibleCount) return visible[index];
                }
                return selected;
            }
        }

        private void Awake()
        {
            events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            for (int i = 0; i < rows.Length; i++) { int slot = i; rows[i].onClick.AddListener(() => Choose(slot)); }
            toggle = new InputAction("QuestLog", InputActionType.Button, "<Keyboard>/j");
            toggle.AddBinding("<Gamepad>/dpad/left");
            toggle.performed += OnToggle;
            if (backdrop != null) backdrop.SetActive(false);
        }

        private void OnEnable()
        {
            toggle?.Enable();
            if (events == null) return;
            events.QuestsChanged += Refresh; events.ProgressionChanged += Refresh; events.InventoryChanged += Refresh; events.PlayerDied += Close; events.InputModeChanged += OnMenus;
            if (action != null) action.onClick.AddListener(FollowSelected);
            if (previous != null) previous.onClick.AddListener(Previous);
            if (next != null) next.onClick.AddListener(Next);
            if (close != null) close.onClick.AddListener(Close);
            if (GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += Refresh;
        }

        private void OnDisable()
        {
            toggle?.Disable();
            if (events == null) return;
            events.QuestsChanged -= Refresh; events.ProgressionChanged -= Refresh; events.InventoryChanged -= Refresh; events.PlayerDied -= Close; events.InputModeChanged -= OnMenus;
            if (action != null) action.onClick.RemoveListener(FollowSelected);
            if (previous != null) previous.onClick.RemoveListener(Previous);
            if (next != null) next.onClick.RemoveListener(Next);
            if (close != null) close.onClick.RemoveListener(Close);
            if (localization != null) localization.Changed -= Refresh;
        }

        private void OnDestroy() => toggle?.Dispose();
        private void OnMenus(bool value) => menus = value;

        private void OnToggle(InputAction.CallbackContext context)
        {
            if (manager == null || campaign == null || !campaign.isActiveAndEnabled) return;
            if (IsOpen)
            {
                if (context.control != null && context.control.device is Keyboard) Follow(Highlighted, true); // J again: follow the highlighted quest
                return; // the d-pad navigates while the log is open
            }
            if (menus || manager.ScreenCount > 0 || !manager.CanOpenGameplayMenus) return;
            page = 0; selected = -1; lastHighlight = null;
            manager.Push(this);
        }

        /// <summary>Follows a listed quest: the tracker and compass switch to it; closes the log when asked.</summary>
        public bool Follow(int quest, bool closeLog)
        {
            if (quest < 0 || !campaign.Track(quest)) return false;
            if (compass != null) compass.ShowMarker();
            events?.RaiseNotification("quest.tracked");
            if (closeLog) Close(); else Refresh();
            return true;
        }

        private void FollowSelected() => Follow(Highlighted, true);
        private void Close() { if (IsOpen) manager.Pop(); }
        private void Previous() { page = Mathf.Max(0, page - 1); Refresh(); }
        private void Next() { page++; Refresh(); }
        private void Choose(int slot) { int index = page * rows.Length + slot; if (index < visibleCount) { selected = visible[index]; Refresh(); } }

        /// <inheritdoc/>
        protected override void OnOpen() { if (backdrop != null) backdrop.SetActive(true); Refresh(); }
        /// <inheritdoc/>
        protected override void OnClose() { if (backdrop != null) backdrop.SetActive(false); }

        private void Update()
        {
            if (!IsOpen || EventSystem.current == null) return;
            GameObject current = EventSystem.current.currentSelectedGameObject; // keyboard / gamepad: details follow the highlight
            if (current == lastHighlight) return;
            lastHighlight = current;
            int quest = Highlighted;
            if (quest >= 0 && quest != selected) { selected = quest; Refresh(); }
        }

        // the followed quest first, then quests ready to hand in, then main quests, then side quests
        private int Rank(int quest)
        {
            if (campaign.IsTracked(quest)) return 0;
            QuestStatus state = campaign.GetStatus(quest);
            return state == QuestStatus.ReadyToTurnIn ? 1 : campaign.GetQuest(quest).Main ? 2 : 3;
        }

        private void Refresh()
        {
            if (!IsOpen || campaign == null) return;
            visibleCount = 0;
            int followed = campaign.TrackedQuest();
            for (int rank = 0; rank < 4; rank++)
                for (int i = 0; i < campaign.QuestCount && visibleCount < visible.Length; i++)
                {
                    QuestStatus state = campaign.GetStatus(i);
                    if ((state == QuestStatus.Active || state == QuestStatus.ReadyToTurnIn) && Rank(i) == rank) visible[visibleCount++] = i;
                }
            bool listed = false;
            for (int i = 0; i < visibleCount; i++) if (visible[i] == selected) listed = true;
            if (!listed) selected = visibleCount > 0 ? visible[0] : -1;
            int pages = Mathf.Max(1, Mathf.CeilToInt(visibleCount / (float)Mathf.Max(1, rows.Length))); page = Mathf.Clamp(page, 0, pages - 1);
            if (previous != null) previous.interactable = page > 0;
            if (next != null) next.interactable = page + 1 < pages;
            for (int i = 0; i < rows.Length; i++)
            {
                int index = page * rows.Length + i; bool used = index < visibleCount; rows[i].gameObject.SetActive(used);
                if (!used) continue;
                int q = visible[index]; QuestSO quest = campaign.GetQuest(q);
                rowLabels[i].text = (q == followed ? Loc.Get("quest.tracked_mark") : string.Empty) + Loc.Get("quest.status." + (int)campaign.GetStatus(q))
                    + (quest.Main ? Loc.Get("quest.main_mark") : string.Empty) + Loc.Get(quest.TitleKey);
            }
            if (help != null) help.text = Loc.Get("quest.log_help");
            if (selected < 0)
            {
                detailTitle.text = Loc.Get("quest.log_empty"); detailBody.text = detailObjective.text = detailRewards.text = string.Empty;
                if (action != null) action.gameObject.SetActive(false);
                return;
            }
            QuestSO pick = campaign.GetQuest(selected);
            detailTitle.text = Loc.Get(pick.TitleKey); detailBody.text = Loc.Get(pick.DescriptionKey);
            detailObjective.text = QuestText.Objective(campaign, selected, inventory, expedition); detailRewards.text = QuestText.Rewards(pick);
            if (action == null) return;
            bool following = selected == followed;
            action.gameObject.SetActive(true); action.interactable = !following;
            if (actionLabel != null) actionLabel.text = Loc.Get(following ? "quest.following" : "quest.track");
        }
    }
}
