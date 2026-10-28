using Abyss.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Five prebuilt timed condition indicators refreshed by survival events.</summary>
    public sealed class StatusIconBar : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Condition groups in SurvivalStatus order.")] private CanvasGroup[] groups;
        [SerializeField, Tooltip("Remaining duration labels.")] private TMP_Text[] timers;
        [SerializeField, Tooltip("Condition severity fills.")] private Image[] fills;
        [SerializeField, Tooltip("Optional: active conditions stack here without gaps.")] private RectTransform[] rows;
        [SerializeField, Tooltip("Position of the first stacked row.")] private Vector2 stackOrigin;
        [SerializeField, Tooltip("Distance between stacked rows.")] private float stackStep;
        private GameEvents events;
        /// <summary>Wires fixed condition rows.</summary>
        public void Configure(CanvasGroup[] visibility, TMP_Text[] countdowns, Image[] severity)
        { groups = visibility; timers = countdowns; fills = severity; }
        /// <summary>Stacks active conditions in a column instead of fixed places.</summary>
        public void ConfigureStack(RectTransform[] condition, Vector2 origin, float step) { rows = condition; stackOrigin = origin; stackStep = step; }
        private void Restack()
        {
            if (rows == null) return;
            int shown = 0;
            for (int i = 0; i < rows.Length && i < groups.Length; i++)
                if (groups[i].alpha > 0f) rows[i].anchoredPosition = stackOrigin + Vector2.down * (stackStep * shown++);
        }
        private void OnEnable()
        {
            for (int i = 0; i < groups.Length; i++) { groups[i].alpha = 0f; groups[i].blocksRaycasts = false; }
            if (GameBootstrap.Instance != null) { events = GameBootstrap.Instance.Events; events.StatusChanged += OnStatus; }
        }
        private void OnDisable() { if (events != null) events.StatusChanged -= OnStatus; }
        private void OnStatus(StatusSnapshot snapshot)
        {
            int index = (int)snapshot.Status; if ((uint)index >= groups.Length) return;
            groups[index].alpha = snapshot.Remaining > 0f ? 1f : 0f; groups[index].blocksRaycasts = snapshot.Remaining > 0f;
            bool climate = snapshot.Status == SurvivalStatus.Hypothermia || snapshot.Status == SurvivalStatus.HeatStroke;
            timers[index].SetText(Loc.Get(climate ? "status.severity" : "status.timer"), climate ? snapshot.Severity * 100f : Mathf.Ceil(snapshot.Remaining)); fills[index].fillAmount = snapshot.Severity;
            Restack();
        }
    }
}
