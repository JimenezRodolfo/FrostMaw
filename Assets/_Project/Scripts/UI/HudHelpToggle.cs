using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss.UI
{
    /// <summary>Keeps the controls reference off the screen until the player asks for it.</summary>
    public sealed class HudHelpToggle : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Controls panel.")] private CanvasGroup panel;
        [SerializeField, Tooltip("Small hint shown while the panel is closed.")] private CanvasGroup hint;
        [SerializeField, Tooltip("Fade speed (1/s)."), Range(1f, 30f)] private float fadeSpeed = 10f;
        private InputAction toggle;
        private bool open;

        /// <summary>Wires the generated panel.</summary>
        public void Configure(CanvasGroup controls, CanvasGroup closedHint) { panel = controls; hint = closedHint; }

        /// <summary>Whether the controls panel is open.</summary>
        public bool IsOpen => open;

        /// <summary>Opens or closes the controls panel.</summary>
        public void Toggle() => open = !open;

        private void Awake()
        {
            toggle = new InputAction("HudHelp", InputActionType.Button, "<Keyboard>/h");
            toggle.AddBinding("<Gamepad>/select");
            toggle.performed += OnToggle;
        }

        private void OnEnable() => toggle?.Enable();
        private void OnDisable() => toggle?.Disable();
        private void OnDestroy() => toggle?.Dispose();
        private void OnToggle(InputAction.CallbackContext context) => Toggle();

        private void Update()
        {
            float step = Time.unscaledDeltaTime * fadeSpeed;
            if (panel != null) panel.alpha = Mathf.MoveTowards(panel.alpha, open ? 1f : 0f, step);
            if (hint != null) hint.alpha = Mathf.MoveTowards(hint.alpha, open ? 0f : 1f, step);
        }
    }
}
