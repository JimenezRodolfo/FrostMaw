using Abyss.Core;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Bounded notification queue with prebuilt visible rows and unscaled fades.</summary>
    public sealed class ToastQueue : MonoBehaviour
    {
        [Header("Bindings")]
        [SerializeField, Tooltip("Prebuilt notification labels.")] private TMP_Text[] labels;
        [SerializeField, Tooltip("Prebuilt opacity groups.")] private CanvasGroup[] groups;
        [SerializeField, Tooltip("Shared lifetime and fade timings.")] private UIThemeSO theme;
        [SerializeField, Tooltip("Maximum pending notifications."), Range(1, 64)] private int capacity = 16;
        [Header("Card icons (optional)")]
        [SerializeField, Tooltip("Icon per row (glass cards); empty for plain text rows.")] private Image[] icons;
        [SerializeField, Tooltip("Icon for warnings and failed actions.")] private Sprite warningIcon;
        [SerializeField, Tooltip("Icon for news (quests, progress).")] private Sprite infoIcon;
        [SerializeField, Tooltip("Warning icon tint.")] private Color warningTint = Color.white;
        [SerializeField, Tooltip("News icon tint.")] private Color infoTint = Color.white;
        private static readonly string[] WarningFragments = { "full", "broken", "worn", "need_", "tool_", "failed", "unavailable", "no_stamina", "disoriented" };
        private string[] pending;
        private float[] remaining;
        private int head;
        private int count;
        private GameEvents events;
        /// <summary>Wires prebuilt notification rows.</summary>
        public void Configure(TMP_Text[] textRows, CanvasGroup[] opacityRows, UIThemeSO source)
        { labels = textRows; groups = opacityRows; theme = source; }
        /// <summary>Adds per-row icons that switch between a warning and a news glyph by notification key.</summary>
        public void ConfigureIcons(Image[] rowIcons, Sprite warning, Sprite info, Color warningColor, Color infoColor)
        { icons = rowIcons; warningIcon = warning; infoIcon = info; warningTint = warningColor; infoTint = infoColor; }
        /// <summary>Whether a notification key reports a problem (failed action, full pack, broken gear).</summary>
        public static bool IsWarning(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            for (int i = 0; i < WarningFragments.Length; i++) if (key.IndexOf(WarningFragments[i], StringComparison.Ordinal) >= 0) return true;
            return false;
        }
        private void Awake()
        {
            pending = new string[capacity];
            remaining = new float[labels.Length];
            for (int i = 0; i < groups.Length; i++) { groups[i].alpha = 0f; groups[i].blocksRaycasts = false; }
        }
        private void OnEnable()
        {
            if (GameBootstrap.Instance != null) { events = GameBootstrap.Instance.Events; events.Notification += Enqueue; }
        }
        private void OnDisable() { if (events != null) events.Notification -= Enqueue; }
        /// <summary>Queues a localization key, dropping the oldest pending entry when full.</summary>
        public void Enqueue(string key)
        {
            if (pending == null || string.IsNullOrEmpty(key)) return;
            if (count == capacity) { pending[head] = null; head = (head + 1) % capacity; count--; }
            pending[(head + count) % capacity] = key; count++;
        }
        private void Update()
        {
            if (theme == null) return;
            for (int i = 0; i < remaining.Length; i++)
            {
                if (remaining[i] > 0f) remaining[i] = Mathf.Max(0f, remaining[i] - Time.unscaledDeltaTime);
                if (remaining[i] <= 0f && count > 0)
                {
                    labels[i].text = Loc.Get(pending[head]);
                    if (icons != null && i < icons.Length && icons[i] != null)
                    {
                        bool warning = IsWarning(pending[head]);
                        icons[i].sprite = warning ? warningIcon : infoIcon; icons[i].color = warning ? warningTint : infoTint;
                    }
                    pending[head] = null;
                    head = (head + 1) % capacity; count--; remaining[i] = theme.ToastDuration;
                }
                groups[i].alpha = Mathf.Clamp01(remaining[i] / theme.Transition);
            }
        }
    }
}
