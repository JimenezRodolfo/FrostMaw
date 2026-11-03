using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Prebuilt shop command row; service logic stays in HubEconomyTrader.</summary>
    public sealed class ShopCell : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Owning screen.")] private ShopUI owner;
        [SerializeField, Tooltip("Command button.")] private Button button;
        [SerializeField, Tooltip("Localized dynamic description.")] private TMP_Text label;
        private int index;
        [SerializeField, Tooltip("Whether this row belongs to the service column.")] private bool right;
        /// <summary>Wires a fixed shop row.</summary>
        public void Configure(ShopUI screen, Button control, TMP_Text text, bool serviceColumn)
        { owner = screen; button = control; label = text; right = serviceColumn; }
        private void OnEnable() => button.onClick.AddListener(Click);
        private void OnDisable() => button.onClick.RemoveListener(Click);
        private void Click() => owner.Execute(index, right);
        /// <summary>Refreshes row content and its stable command index.</summary>
        public void Set(int command, string text, bool available)
        { index = command; label.text = text; button.interactable = available; }
    }
}
