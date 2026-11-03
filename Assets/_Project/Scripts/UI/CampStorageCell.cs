using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Fixed storage button; click transfers one complete stack through the camp screen.</summary>
    public sealed class CampStorageCell : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Command owner.")] private CampUI owner;
        [SerializeField, Tooltip("Whole-stack command button.")] private Button button;
        [SerializeField, Tooltip("Localized item and quantity.")] private TMP_Text label;
        [SerializeField, Tooltip("Fixed inventory or stash index."), Min(0)] private int index;
        [SerializeField, Tooltip("True for stash-to-backpack direction.")] private bool withdraw;
        /// <summary>Wires one fixed cell without closure allocations.</summary>
        public void Configure(CampUI screen, Button control, TMP_Text text, int slot, bool fromStash)
        { owner = screen; button = control; label = text; index = slot; withdraw = fromStash; }
        private void OnEnable() => button.onClick.AddListener(Click);
        private void OnDisable() => button.onClick.RemoveListener(Click);
        private void Click() => owner.Transfer(index, withdraw);
        /// <summary>Displays the current stack and disables empty transfer commands.</summary>
        public void Set(ItemInstance item)
        {
            bool occupied = item != null && !item.IsEmpty; button.interactable = occupied;
            label.text = occupied ? string.Format(Loc.Get("camp.stack"), Loc.Get(item.Data.NameKey), item.Amount, item.Condition * 100f) : Loc.Get("camp.empty");
        }
    }
}
