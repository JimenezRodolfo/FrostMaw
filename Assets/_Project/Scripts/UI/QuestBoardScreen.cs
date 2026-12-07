using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>The Elder's quest board: paged list (ready, available, active; finished quests are left out), briefing, rewards and accept / hand in.</summary>
    public sealed class QuestBoardScreen : UIScreen
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Screen stack.")] private UIManager manager;
        [SerializeField, Tooltip("Quest state.")] private CampaignController campaign;
        [SerializeField, Tooltip("Backpack for target names.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Camp names.")] private ExpeditionController expedition;
        [SerializeField, Tooltip("Quest row buttons.")] private Button[] rows;
        [SerializeField, Tooltip("Row captions.")] private TMP_Text[] rowLabels;
        [SerializeField, Tooltip("Detail texts: title, briefing, objective, rewards, level.")] private TMP_Text detailTitle, detailBody, detailObjective, detailRewards, level;
        [SerializeField, Tooltip("Accept / hand in, previous page, next page, close.")] private Button action, previous, next, close;
        [SerializeField, Tooltip("Action caption.")] private TMP_Text actionLabel;
        [SerializeField, Tooltip("Full-screen veil.")] private GameObject backdrop;
        [SerializeField, Tooltip("Elder dialogue portrait (optional).")] private PortraitDialogueController portrait;
        private readonly int[] visible = new int[256];
        private int visibleCount, page, selected = -1;
        private GameEvents events;
        private LocalizationService localization;
        /// <summary>Wires the generated board.</summary>
        public void ConfigureBoard(UIManager stack, CampaignController quests, InventoryComponent backpack, ExpeditionController session, Button[] list, TMP_Text[] labels,
            TMP_Text heading, TMP_Text briefing, TMP_Text goal, TMP_Text reward, TMP_Text levelLabel, Button commit, TMP_Text commitLabel, Button back, Button forward, Button exit, GameObject shade, PortraitDialogueController elder)
        {
            manager = stack; campaign = quests; inventory = backpack; expedition = session; rows = list; rowLabels = labels; detailTitle = heading; detailBody = briefing; detailObjective = goal; detailRewards = reward;
            level = levelLabel; action = commit; actionLabel = commitLabel; previous = back; next = forward; close = exit; backdrop = shade; portrait = elder;
        }
        private void Awake()
        {
            events = GameBootstrap.Instance.Events;
            for (int i = 0; i < rows.Length; i++) { int slot = i; rows[i].onClick.AddListener(() => Choose(slot)); }
        }
        private void OnEnable()
        {
            events.QuestBoardRequested += Open; events.QuestsChanged += Refresh; events.ProgressionChanged += Refresh; events.PlayerDied += Close;
            action.onClick.AddListener(Commit); previous.onClick.AddListener(Previous); next.onClick.AddListener(Next); close.onClick.AddListener(Close);
            if (GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += Refresh;
        }
        private void OnDisable()
        {
            if (events == null) return;
            events.QuestBoardRequested -= Open; events.QuestsChanged -= Refresh; events.ProgressionChanged -= Refresh; events.PlayerDied -= Close;
            action.onClick.RemoveListener(Commit); previous.onClick.RemoveListener(Previous); next.onClick.RemoveListener(Next); close.onClick.RemoveListener(Close);
            if (localization != null) localization.Changed -= Refresh;
        }
        private void Open()
        {
            if (IsOpen) return; page = 0; selected = -1;
            if (portrait != null) portrait.Begin("dialogue.elder", "dialogue.elder.detail", (int)TraderKind.Elder + 1);
            manager.Push(this); events.RaiseTutorialRequested("tutorial.quests");
        }
        private void Close() { if (IsOpen) manager.Pop(); }
        protected override void OnOpen() { if (backdrop != null) backdrop.SetActive(true); Refresh(); }
        protected override void OnClose() { if (backdrop != null) backdrop.SetActive(false); }
        private void Previous() { page = Mathf.Max(0, page - 1); Refresh(); }
        private void Next() { page++; Refresh(); }
        private void Choose(int slot) { int index = page * rows.Length + slot; if (index < visibleCount) { selected = visible[index]; Refresh(); } }
        private void Commit()
        {
            if (selected < 0) return;
            QuestStatus state = campaign.GetStatus(selected);
            if (state == QuestStatus.Available) campaign.Accept(selected); else if (state == QuestStatus.ReadyToTurnIn) campaign.TurnIn(selected);
            Refresh();
        }
        private static int Rank(QuestStatus s) => s == QuestStatus.ReadyToTurnIn ? 0 : s == QuestStatus.Available ? 1 : s == QuestStatus.Active ? 2 : 3;
        private void Refresh()
        {
            if (!IsOpen) return;
            visibleCount = 0;
            for (int rank = 0; rank < 3; rank++) // completed quests (rank 3) are not shown again
                for (int i = 0; i < campaign.QuestCount && visibleCount < visible.Length; i++)
                { QuestStatus s = campaign.GetStatus(i); if (s != QuestStatus.Locked && s != QuestStatus.Completed && Rank(s) == rank) visible[visibleCount++] = i; }
            bool listed = false;
            for (int i = 0; i < visibleCount; i++) if (visible[i] == selected) listed = true;
            if (!listed) selected = visibleCount > 0 ? visible[0] : -1; // a quest just handed in leaves the list
            int pages = Mathf.Max(1, Mathf.CeilToInt(visibleCount / (float)rows.Length)); page = Mathf.Clamp(page, 0, pages - 1);
            previous.interactable = page > 0; next.interactable = page + 1 < pages;
            for (int i = 0; i < rows.Length; i++)
            {
                int index = page * rows.Length + i; bool used = index < visibleCount; rows[i].gameObject.SetActive(used);
                if (!used) continue;
                int q = visible[index]; QuestSO quest = campaign.GetQuest(q);
                rowLabels[i].text = Loc.Get("quest.status." + (int)campaign.GetStatus(q)) + (quest.Main ? Loc.Get("quest.main_mark") : string.Empty) + Loc.Get(quest.TitleKey);
            }
            level.text = string.Format(Loc.Get("progress.level"), campaign.Level, campaign.Experience, campaign.ExperienceToNext);
            if (selected < 0) { detailTitle.text = Loc.Get("quest.none"); detailBody.text = detailObjective.text = detailRewards.text = string.Empty; action.gameObject.SetActive(false); return; }
            QuestSO pick = campaign.GetQuest(selected); QuestStatus status = campaign.GetStatus(selected);
            detailTitle.text = Loc.Get(pick.TitleKey); detailBody.text = Loc.Get(pick.DescriptionKey);
            detailObjective.text = QuestText.Objective(campaign, selected, inventory, expedition); detailRewards.text = QuestText.Rewards(pick);
            bool can = status == QuestStatus.Available || status == QuestStatus.ReadyToTurnIn;
            action.gameObject.SetActive(can); actionLabel.text = Loc.Get(status == QuestStatus.Available ? "quest.accept" : "quest.turn_in");
        }
    }
}
