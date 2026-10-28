using UnityEngine;
using UnityEngine.EventSystems;

namespace Abyss.UI
{
    /// <summary>Base menu view controlled by UIManager's screen stack.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIScreen : MonoBehaviour
    {
        [Header("Screen")]
        [SerializeField, Tooltip("Generated visibility group.")] private CanvasGroup group;
        [SerializeField, Tooltip("Keyboard/gamepad default selection.")] private GameObject defaultSelection;
        /// <summary>Whether Cancel may dismiss this screen.</summary>
        public virtual bool CanCancel => true;
        /// <summary>Whether this screen is visible.</summary>
        public bool IsOpen { get; private set; }
        /// <summary>Sets generated references.</summary>
        public void Configure(CanvasGroup canvasGroup, GameObject selected) { group = canvasGroup; defaultSelection = selected; }
        /// <summary>Opens the screen and assigns navigation focus.</summary>
        public void Show()
        {
            if (IsOpen) return;
            IsOpen = true;
            group.alpha = 1f; group.interactable = true; group.blocksRaycasts = true;
            Focus(); OnOpen();
        }
        /// <summary>Restores keyboard and gamepad selection for this screen.</summary>
        public void Focus()
        {
            if (defaultSelection != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(defaultSelection);
        }
        /// <summary>Closes the screen without destroying its hierarchy.</summary>
        public void Hide()
        {
            bool wasOpen = IsOpen;
            IsOpen = false;
            if (group != null) { group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false; }
            if (wasOpen) OnClose();
        }
        /// <summary>Hook for event subscriptions and view refresh.</summary>
        protected virtual void OnOpen() { }
        /// <summary>Hook for view cleanup.</summary>
        protected virtual void OnClose() { }
    }
}

