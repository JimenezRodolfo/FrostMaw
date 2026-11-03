using Abyss.Core;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Abyss.Systems
{
    /// <summary>Cached NPC proximity interaction without per-frame searches or allocations.</summary>
    [DefaultExecutionOrder(110)]
    public sealed class HubInteractionController : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("NPCs in this persistent Hub.")] private HubEconomyTrader[] traders;
        [SerializeField, Tooltip("Generated interaction map.")] private InputActionAsset actions;
        private InputAction interact;
        private GameEvents events;
        private bool menus, promptOwned;
        /// <summary>Wires all city NPCs and interaction actions.</summary>
        public void Configure(HubEconomyTrader[] merchants, InputActionAsset input) { traders = merchants; actions = input; }
        private void Awake() { events = GameBootstrap.Instance.Events; interact = actions.FindAction("Gameplay/Interact", true); }
        private void OnEnable() => events.InputModeChanged += OnMenus;
        private void OnDisable() { if (events != null) events.InputModeChanged -= OnMenus; }
        private void OnMenus(bool value) => menus = value;
        private void Update()
        {
            if (menus || Time.timeScale <= 0f) return;
            HubEconomyTrader target = null;
            for (int i = 0; i < traders.Length; i++) if (traders[i] != null && traders[i].CanTrade) { target = traders[i]; break; }
            if (target != null)
            { promptOwned = true; events.RaiseInteractionChanged("shop.interact"); if (interact.WasPressedThisFrame()) target.Open(); }
            else if (promptOwned) { promptOwned = false; events.RaiseInteractionChanged("traversal.grab"); }
        }
    }
}
