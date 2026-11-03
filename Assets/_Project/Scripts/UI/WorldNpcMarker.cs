using Abyss.Core;
using TMPro;
using UnityEngine;
namespace Abyss.UI
{
    /// <summary>Localized fixed NPC identity marker facing a cached camera.</summary>
    public sealed class WorldNpcMarker : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Explorer camera.")] private Camera view;
        [SerializeField, Tooltip("World-space NPC title.")] private TMP_Text label;
        [SerializeField, Tooltip("Stable localization key.")] private string nameKey;
        private LocalizationService localization;
        /// <summary>Wires a camera-facing NPC title before scene activation.</summary>
        public void Configure(Camera camera, TMP_Text text, string key) { view = camera; label = text; nameKey = key; }
        private void OnEnable() { if (GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += Refresh; Refresh(); }
        private void OnDisable() { if (localization != null) localization.Changed -= Refresh; }
        private void Refresh() => label.text = Loc.Get(nameKey);
        private void LateUpdate() { if (view != null) transform.rotation = view.transform.rotation; }
    }
}
