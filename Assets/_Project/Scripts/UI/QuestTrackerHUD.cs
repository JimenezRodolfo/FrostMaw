using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>HUD corner: tracked quest objective plus explorer level and experience bar. Event-driven, no per-frame work.</summary>
    public sealed class QuestTrackerHUD : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Quest and level state.")] private CampaignController campaign;
        [SerializeField, Tooltip("Target names.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Camp names.")] private ExpeditionController expedition;
        [SerializeField, Tooltip("Quest title and objective.")] private TMP_Text questTitle, objective;
        [SerializeField, Tooltip("Level caption.")] private TMP_Text level;
        [SerializeField, Tooltip("Experience fill (Filled image).")] private Image experience;
        [SerializeField, Tooltip("Quest group shown only while a quest is tracked.")] private GameObject questGroup;
        private GameEvents events;
        private LocalizationService localization;
        /// <summary>Wires the generated HUD block.</summary>
        public void Configure(CampaignController progression, InventoryComponent backpack, ExpeditionController session, TMP_Text title, TMP_Text goal, TMP_Text levelLabel, Image bar, GameObject group)
        { campaign = progression; inventory = backpack; expedition = session; questTitle = title; objective = goal; level = levelLabel; experience = bar; questGroup = group; }
        private void Awake() => events = GameBootstrap.Instance.Events;
        private void OnEnable()
        {
            events.QuestsChanged += Refresh; events.ProgressionChanged += Refresh; events.InventoryChanged += Refresh;
            if (GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += Refresh;
            Refresh();
        }
        private void OnDisable()
        {
            if (events == null) return;
            events.QuestsChanged -= Refresh; events.ProgressionChanged -= Refresh; events.InventoryChanged -= Refresh;
            if (localization != null) localization.Changed -= Refresh;
        }
        private void Refresh()
        {
            if (campaign == null || !campaign.isActiveAndEnabled) return;
            int next = campaign.ExperienceToNext;
            level.text = string.Format(Loc.Get("progress.level_short"), campaign.Level);
            experience.fillAmount = next > 0 ? campaign.Experience / (float)next : 1f;
            int tracked = campaign.TrackedQuest(); questGroup.SetActive(tracked >= 0);
            if (tracked < 0) return;
            questTitle.text = Loc.Get(campaign.GetQuest(tracked).TitleKey);
            objective.text = QuestText.Objective(campaign, tracked, inventory, expedition);
        }
    }
}
