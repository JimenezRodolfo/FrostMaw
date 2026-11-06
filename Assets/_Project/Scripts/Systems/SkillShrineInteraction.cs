using Abyss.Core;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Abyss.Systems
{
    /// <summary>Allocation-free contextual shrine interaction using the shared gameplay action.</summary>
    public sealed class SkillShrineInteraction : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Validated progression service.")] private SkillTreeManager skills;
        [SerializeField, Tooltip("Generated gameplay actions.")] private InputActionAsset actions;
        private InputAction interact;
        private GameEvents events;
        private bool menus, showing;
        /// <summary>Wires the shrine interaction before play.</summary>
        public void Configure(SkillTreeManager progression, InputActionAsset input) { skills = progression; actions = input; }
        private void Awake() { interact = actions.FindAction("Gameplay/Interact", true); events = GameBootstrap.Instance.Events; }
        private void OnEnable() => events.InputModeChanged += OnMenus;
        private void OnDisable() { if (events != null) events.InputModeChanged -= OnMenus; }
        private void OnMenus(bool value) => menus = value;
        private void LateUpdate()
        {
            bool reachable = !menus && skills.CanAccess();
            if (reachable)
            {
                events.RaiseInteractionChanged("skill.shrine"); showing = true;
                if (interact.WasPressedThisFrame()) skills.RequestOpen();
            }
            else if (showing) { showing = false; events.RaiseInteractionChanged("traversal.grab"); }
        }
    }
}
