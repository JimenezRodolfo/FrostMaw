using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>One option row: caption, current value and previous/next buttons (keyboard and gamepad friendly).</summary>
    public sealed class SettingRow : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Value caption.")] private TMP_Text value;
        [SerializeField, Tooltip("Decrease / previous.")] private Button previous;
        [SerializeField, Tooltip("Increase / next.")] private Button next;
        [SerializeField, Tooltip("Option id routed by SettingsScreen.")] private int optionId;
        /// <summary>Raised with option id and direction (-1 or +1).</summary>
        public event Action<int, int> Stepped;
        /// <summary>Option id.</summary>
        public int OptionId => optionId;
        /// <summary>First selectable for navigation.</summary>
        public Button Previous => previous;
        /// <summary>Second selectable for navigation.</summary>
        public Button Next => next;
        /// <summary>Wires the generated row.</summary>
        public void Configure(int id, TMP_Text caption, Button left, Button right) { optionId = id; value = caption; previous = left; next = right; }
        private void OnEnable() { previous.onClick.AddListener(Back); next.onClick.AddListener(Forward); }
        private void OnDisable() { previous.onClick.RemoveListener(Back); next.onClick.RemoveListener(Forward); }
        private void Back() => Stepped?.Invoke(optionId, -1);
        private void Forward() => Stepped?.Invoke(optionId, 1);
        /// <summary>Shows the current value.</summary>
        public void SetValue(string text) { if (value.text != text) value.text = text; }
    }
}
