using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>BotW-style draw/sheath: weapon and tool ride on the back with empty hands; attacking draws the weapon
    /// for a few seconds, mining draws the tool, and both are sheathed while climbing, hanging or falling.</summary>
    public sealed class HeldItemSwitcher : MonoBehaviour
    {
        [Header("Generated sockets (bone-parented empties from player_base_body.fbx)")]
        [SerializeField, Tooltip("Right-hand grip socket.")] private Transform handSocket;
        [SerializeField, Tooltip("Back sheath for the weapon.")] private Transform weaponBack;
        [SerializeField, Tooltip("Back sheath for the tool.")] private Transform toolBack;
        [SerializeField, Tooltip("Parent of all weapon models.")] private Transform weaponHolder;
        [SerializeField, Tooltip("Parent of all tool models.")] private Transform toolHolder;
        [Header("State")]
        [SerializeField, Tooltip("Weapon/tool source.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Balance tunables.")] private GameBalanceSO balance;
        private GameEvents events;
        private float weaponUntil, toolUntil;
        private bool grounded = true;

        /// <summary>Wires sockets and holders; called by BatchSceneBuilder.</summary>
        public void Configure(Transform hand, Transform weaponSheath, Transform toolSheath, Transform weapons, Transform tools, InventoryComponent pack, GameBalanceSO tuning)
        { handSocket = hand; weaponBack = weaponSheath; toolBack = toolSheath; weaponHolder = weapons; toolHolder = tools; inventory = pack; balance = tuning; }

        private void OnEnable()
        {
            events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (events == null) return;
            events.WeaponChanged += Arrange; events.ToolChanged += Arrange; events.VibrationActionPerformed += OnAction;
            events.AttackPerformed += OnAttack; events.TraversalChanged += OnTraversal; events.PlayerDied += SheathAll;
            events.AimChanged += OnAim; events.CrossbowReloadChanged += OnAim;
        }

        private void OnDisable()
        {
            if (events == null) return;
            events.WeaponChanged -= Arrange; events.ToolChanged -= Arrange; events.VibrationActionPerformed -= OnAction;
            events.AttackPerformed -= OnAttack; events.TraversalChanged -= OnTraversal; events.PlayerDied -= SheathAll;
            events.AimChanged -= OnAim; events.CrossbowReloadChanged -= OnAim;
        }

        private void OnAim(bool active) { if (active) OnAttack(true); } // raising or cranking the crossbow draws it

        private void Start() => Arrange();

        private void OnAction(VibrationAction action, Vector3 position)
        {
            if ((action != VibrationAction.Mining && action != VibrationAction.Chop) || balance == null) return;
            toolUntil = Time.time + balance.ToolInHandSeconds; weaponUntil = 0f; Arrange();
        }

        private void OnAttack(bool ranged)
        {
            if (balance == null) return;
            weaponUntil = Time.time + balance.WeaponDrawSeconds; toolUntil = 0f; Arrange();
        }

        private void OnTraversal(TraversalMode mode) { grounded = mode == TraversalMode.Grounded; Arrange(); }

        private void SheathAll() { weaponUntil = toolUntil = 0f; Arrange(); }

        private void Update()
        {
            float now = Time.time;
            if ((toolUntil > 0f && now >= toolUntil) || (weaponUntil > 0f && now >= weaponUntil))
            {
                if (now >= toolUntil) toolUntil = 0f;
                if (now >= weaponUntil) weaponUntil = 0f;
                Arrange();
            }
        }

        private void Arrange()
        {
            if (handSocket == null || weaponBack == null || toolBack == null) return;
            bool toolDrawn = grounded && toolUntil > 0f;
            bool weaponDrawn = grounded && !toolDrawn && weaponUntil > 0f && inventory != null && inventory.Weapon.Usable;
            Place(toolHolder, toolDrawn ? handSocket : toolBack);
            Place(weaponHolder, weaponDrawn ? handSocket : weaponBack);
        }

        private static void Place(Transform holder, Transform socket)
        {
            if (holder == null || holder.parent == socket) return;
            holder.SetParent(socket, false);
            holder.localPosition = Vector3.zero; holder.localRotation = Quaternion.identity;
        }
    }
}
