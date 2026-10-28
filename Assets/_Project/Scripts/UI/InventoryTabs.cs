using Abyss.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Switches the inventory screen between backpack/equipment and crafting pages.</summary>
    public sealed class InventoryTabs : MonoBehaviour
    {
        [Header("Generated pages")]
        [SerializeField, Tooltip("Backpack and paper-doll page.")] private GameObject gearPage;
        [SerializeField, Tooltip("Crafting scroll page.")] private GameObject craftingPage;
        [SerializeField, Tooltip("Backpack tab command.")] private Button gearButton;
        [SerializeField, Tooltip("Crafting tab command.")] private Button craftingButton;
        [SerializeField, Tooltip("Active backpack underline.")] private GameObject gearMarker;
        [SerializeField, Tooltip("Active crafting underline.")] private GameObject craftingMarker;
        [SerializeField, Tooltip("Owning inventory screen for drag cancellation.")] private InventoryUI inventory;
        [SerializeField, Tooltip("Full-screen menu backdrop.")] private GameObject backdrop;
        /// <summary>Whether crafting is the currently visible page.</summary>
        public bool CraftingVisible => craftingPage.activeSelf;
        /// <summary>Wires generated pages, tab commands and selection indicators.</summary>
        public void Configure(GameObject gear, GameObject craft, Button gearTab, Button craftTab, GameObject gearLine, GameObject craftLine, InventoryUI owner, GameObject shade)
        { gearPage = gear; craftingPage = craft; gearButton = gearTab; craftingButton = craftTab; gearMarker = gearLine; craftingMarker = craftLine; inventory = owner; backdrop = shade; }
        private void OnEnable() { gearButton.onClick.AddListener(ShowGear); craftingButton.onClick.AddListener(ShowCrafting); }
        private void OnDisable() { gearButton.onClick.RemoveListener(ShowGear); craftingButton.onClick.RemoveListener(ShowCrafting); }
        /// <summary>Shows backpack and anatomical armor slots.</summary>
        public void ShowGear() => Select(false);
        /// <summary>Shows the crafting recipe scroll page.</summary>
        public void ShowCrafting() => Select(true);
        /// <summary>Hides the backdrop when the inventory screen leaves the screen stack.</summary>
        public void Close() => backdrop.SetActive(false);
        private void Select(bool craft)
        {
            inventory.EndDrag(); inventory.Tooltip.Hide(); backdrop.SetActive(inventory.IsOpen);
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            bool hiddenFocus = selected != null && selected.transform.IsChildOf((craft ? gearPage : craftingPage).transform);
            gearPage.SetActive(!craft); craftingPage.SetActive(craft); gearMarker.SetActive(!craft); craftingMarker.SetActive(craft);
            if (hiddenFocus) EventSystem.current.SetSelectedGameObject((craft ? craftingButton : gearButton).gameObject);
            if (!craft) inventory.Refresh();
        }
    }
}
