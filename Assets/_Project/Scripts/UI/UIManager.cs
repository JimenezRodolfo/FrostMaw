using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss.UI
{
    /// <summary>Owns the menu stack, localization service and gameplay/UI input mode.</summary>
    [DefaultExecutionOrder(-900)]
    public sealed class UIManager : MonoBehaviour
    {
        [Header("Foundation")]
        [SerializeField, Tooltip("Generated action asset.")] private InputActionAsset actions;
        [SerializeField, Tooltip("Generated localized strings.")] private LocalizationTableSO strings;
        [SerializeField, Tooltip("Generated menu screens.")] private UIScreen[] screens;
        private readonly List<UIScreen> stack = new List<UIScreen>(16);
        private GameBootstrap bootstrap;
        private InputActionMap gameplay;
        private InputActionMap ui;
        private InputAction cancel;
        private CursorLockMode previousLock;
        private bool previousCursorVisible;
        /// <summary>Number of open menu screens.</summary>
        public int ScreenCount => stack.Count;
        /// <summary>Wires generated input, localization and screens.</summary>
        public void Configure(InputActionAsset input, LocalizationTableSO table, UIScreen[] views)
        { actions = input; strings = table; screens = views; }
        private void Awake()
        {
            bootstrap = GameBootstrap.Instance;
            if (bootstrap == null) { enabled = false; return; }
            bootstrap.Services.Register(this);
            bootstrap.Services.Register(new LocalizationService(strings));
            previousLock = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            gameplay = actions != null ? actions.FindActionMap("Gameplay") : null;
            ui = actions != null ? actions.FindActionMap("UI") : null;
            cancel = ui?.FindAction("Cancel");
            if (cancel != null) cancel.performed += OnCancel;
            if (screens != null) for (int i = 0; i < screens.Length; i++) if (screens[i] != null) screens[i].Hide();
        }
        private void OnEnable() { if (bootstrap != null) SetMode(false); }
        private void OnDisable()
        {
            CloseAll();
            gameplay?.Disable(); ui?.Disable();
            Cursor.lockState = previousLock; Cursor.visible = previousCursorVisible;
        }
        private void OnDestroy()
        {
            if (cancel != null) cancel.performed -= OnCancel;
            if (bootstrap != null) bootstrap.Services.Unregister(this);
        }
        private void OnCancel(InputAction.CallbackContext context)
        { if (stack.Count == 0) bootstrap.Events.RaisePauseRequested(); else if (stack[stack.Count - 1].CanCancel) Pop(); }
        /// <summary>Whether an optional flow owner allows inventory and other gameplay menus.</summary>
        public bool CanOpenGameplayMenus => !bootstrap.Services.TryGet(out GameStateManager flow) || flow.State == GameState.Playing;
        /// <summary>Pushes a unique screen and transfers input to menus.</summary>
        public void Push(UIScreen screen)
        {
            if (screen == null || stack.Contains(screen)) return;
            if (stack.Count > 0) stack[stack.Count - 1].Hide();
            stack.Add(screen); SetMode(true); screen.Show();
        }
        /// <summary>Closes the top screen and restores previous focus or gameplay.</summary>
        public void Pop()
        {
            if (stack.Count == 0) return;
            int last = stack.Count - 1;
            UIScreen closing = stack[last]; stack.RemoveAt(last); closing.Hide();
            if (stack.Count > 0) stack[stack.Count - 1].Show(); else SetMode(false);
        }
        /// <summary>Closes every menu and restores gameplay input.</summary>
        public void CloseAll()
        {
            while (stack.Count > 0) { int last = stack.Count - 1; UIScreen closing = stack[last]; stack.RemoveAt(last); closing.Hide(); } // removed first: IsStacked is false while closing
            SetMode(false);
        }
        /// <summary>Whether a screen is in the stack (open or covered by another screen).</summary>
        public bool IsStacked(UIScreen screen) => stack.Contains(screen);
        private void SetMode(bool menus)
        {
            if (menus) gameplay?.Disable(); else gameplay?.Enable();
            ui?.Enable();
            Cursor.lockState = menus ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = menus;
            bootstrap?.Events.RaiseInputModeChanged(menus);
        }
    }
}


