using Abyss.Core;
using TMPro;
using UnityEngine;

namespace Abyss.UI
{
    /// <summary>Refreshes a generated text label when the session language changes.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class UILocalizedLabel : MonoBehaviour
    {
        [Header("Localization")]
        [SerializeField, Tooltip("String table key.")] private string key;
        [SerializeField, Tooltip("Generated target label.")] private TMP_Text label;
        private LocalizationService service;
        /// <summary>Sets the generated key and label reference.</summary>
        public void Configure(string value, TMP_Text target) { key = value; label = target; }
        private void OnEnable()
        {
            if (GameBootstrap.Instance != null && GameBootstrap.Instance.Services.TryGet(out service)) service.Changed += Refresh;
            Refresh();
        }
        private void OnDisable() { if (service != null) service.Changed -= Refresh; }
        private void Refresh() { if (label != null) label.text = Loc.Get(key); }
    }
}
