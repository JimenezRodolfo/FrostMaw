using System;
using System.Globalization;
using Abyss.Core;
using Abyss.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss.UI
{
    /// <summary>Development-only command entry; gameplay hooks register through IDebugCheatTarget.</summary>
    public sealed class DebugCheatConsole : MonoBehaviour
    {
        [Header("Bindings")]
        [SerializeField, Tooltip("Console screen managed by the UI stack.")] private UIScreen screen;
        [SerializeField, Tooltip("Command entry field.")] private TMP_InputField input;
        [SerializeField, Tooltip("Localized command result label.")] private TMP_Text output;
        [SerializeField, Tooltip("Player or debug teleport target.")] private Transform player;
        [SerializeField, Tooltip("Central debug teleport destinations.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("This scene's teleport destinations; empty uses the balance table.")] private Vector3[] layerDestinations = Array.Empty<Vector3>();
        private InputAction toggle, submitAction;
        private bool refocusPending;
        private string lastSubmittedCommand;
        private int lastSubmittedFrame = -1;
        private GameServices services;
        private GameEvents events;
        private DebugCheatState state;
        private CharacterController controller;
        private CameraRig cameraRig;
        private PlayerStatsModifier modifiers;
        private const string ExitArgument = "exit";
        /// <summary>Sets this scene's teleport destinations (its real camps) over the balance table.</summary>
        public void SetLayerDestinations(Vector3[] destinations) => layerDestinations = destinations ?? Array.Empty<Vector3>();
        /// <summary>Wires console dependencies before play.</summary>
        public void Configure(UIScreen view, TMP_InputField field, TMP_Text label, Transform target, GameBalanceSO tuning)
        { screen = view; input = field; output = label; player = target; balance = tuning; }
        private void Awake()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GameBootstrap bootstrap = GameBootstrap.Instance;
            if (bootstrap == null) { enabled = false; return; }
            services = bootstrap.Services;
            events = bootstrap.Events;
            if (!services.TryGet(out state)) { state = new DebugCheatState(); services.Register(state); }
            if (player != null) { controller = player.GetComponent<CharacterController>(); modifiers = player.GetComponent<PlayerStatsModifier>(); }
            if (player != null && player.parent != null) cameraRig = player.parent.GetComponentInChildren<CameraRig>(true);
            toggle = new InputAction("DebugConsole", InputActionType.Button, "<Keyboard>/f1");
            toggle.AddBinding("<Keyboard>/backquote");
            toggle.performed += OnToggle;
            submitAction = new InputAction("DebugConsoleSubmit", InputActionType.Button, "<Keyboard>/enter");
            submitAction.AddBinding("<Keyboard>/numpadEnter"); submitAction.AddBinding("<Gamepad>/buttonSouth");
            submitAction.performed += OnSubmitPerformed;
#else
            if (screen != null) screen.Hide();
            enabled = false;
#endif
        }
        private void OnEnable()
        {
            toggle?.Enable(); submitAction?.Enable();
            if (input != null) input.onSubmit.AddListener(Submit);
        }
        private void OnDisable()
        {
            toggle?.Disable(); submitAction?.Disable();
            if (input != null) input.onSubmit.RemoveListener(Submit);
        }
        private void OnDestroy() { toggle?.Dispose(); submitAction?.Dispose(); }
        private void OnSubmitPerformed(InputAction.CallbackContext context)
        {
            if (screen != null && screen.IsOpen && input != null && input.isFocused) Submit(input.text);
        }
        private void LateUpdate()
        {
            if (!refocusPending || screen == null || !screen.IsOpen || input == null) return;
            refocusPending = false; input.Select(); input.ActivateInputField();
        }
        private void OnToggle(InputAction.CallbackContext context)
        {
            if (!services.TryGet(out UIManager manager) || screen == null) return;
            if (screen.IsOpen)
            {
                refocusPending = false;
                if (input != null) input.DeactivateInputField();
                manager.Pop();
            }
            else
            {
                manager.Push(screen);
                if (input != null) { input.Select(); input.ActivateInputField(); refocusPending = true; }
            }
        }
        /// <summary>Executes a command in development builds and displays a localized result.</summary>
        public void Submit(string command)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (string.IsNullOrWhiteSpace(command)) return;
            if (lastSubmittedFrame == Time.frameCount && lastSubmittedCommand == command) return;
            lastSubmittedFrame = Time.frameCount; lastSubmittedCommand = command;
            bool success = Execute(command);
            if (output != null) output.text = Loc.Get(success ? "debug.ok" : "debug.failed");
            if (input != null) { input.text = string.Empty; refocusPending = true; }
#endif
        }
        private bool Execute(string command)
        {
            if (services == null || string.IsNullOrWhiteSpace(command)) return false;
            string[] args = command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            switch (args[0].ToLowerInvariant())
            {
                case "teleport":
                    if (args.Length != 2 || player == null || balance == null ||
                        !int.TryParse(args[1], out int layer) || !TryLayerDestination(layer, out Vector3 position)) return false;
                    MovePlayer(position);
                    return true;
                case "cave": return TeleportToCave(args);
                case "speed":
                    if (args.Length != 2 || modifiers == null || balance == null || !float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float multiplier) ||
                        !float.IsFinite(multiplier) || multiplier < balance.DebugSpeedMin || multiplier > balance.DebugSpeedMax) return false;
                    modifiers.SetDebugSpeed(multiplier);
                    return true;
                case "endgame": return args.Length == 1 && services.TryGet(out IEndgameDebugTarget ending) && ending.TeleportToGuardian();
                case "resonance": return args.Length == 2 && args[1] == "all" && services.TryGet(out IResonanceDebugTarget progression) && progression.FillTreeResonance();
                case "god": state.GodMode = !state.GodMode; return true;
                case "give":
                    return args.Length == 3 && int.TryParse(args[2], out int count) && count > 0 &&
                        services.TryGet(out IDebugCheatTarget inventory) && inventory.GiveItem(args[1], count);
                case "set":
                    return args.Length == 3 && float.TryParse(args[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float value) &&
                        !float.IsNaN(value) && !float.IsInfinity(value) && services.TryGet(out IDebugCheatTarget vitals) && vitals.SetStat(args[1], value);
                case "timescale":
                    if (args.Length != 2 || !float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float speed) ||
                        float.IsNaN(speed) || float.IsInfinity(speed) || speed < 0f || speed > 10f) return false;
                    Time.timeScale = speed;
                    return true;
                default: return false;
            }
        }
        private bool TryLayerDestination(int layer, out Vector3 position)
        {
            if (layer >= 0 && layer < layerDestinations.Length) { position = layerDestinations[layer]; return true; }
            return balance.TryGetLayerSpawn(layer, out position);
        }
        // "cave <layer>" stands in front of the layer's way down; "cave <layer> exit" where it arrives on the next layer
        private bool TeleportToCave(string[] args)
        {
            bool toExit = args.Length == 3 && string.Equals(args[2], ExitArgument, StringComparison.OrdinalIgnoreCase);
            if ((args.Length != 2 && !toExit) || player == null || balance == null ||
                !int.TryParse(args[1], out int layer) || !balance.TryGetCaveTeleport(layer, toExit, out Vector3 position, out float yaw)) return false;
            player.rotation = Quaternion.Euler(0f, yaw, 0f);
            MovePlayer(position);
            if (cameraRig != null) cameraRig.SetView(yaw, balance.CaveViewPitch);
            return true;
        }
        private void MovePlayer(Vector3 position)
        {
            bool wasEnabled = controller != null && controller.enabled;
            if (wasEnabled) controller.enabled = false;
            player.position = position;
            if (wasEnabled) controller.enabled = true;
            events.RaisePlayerTeleported(position);
        }
    }
}
