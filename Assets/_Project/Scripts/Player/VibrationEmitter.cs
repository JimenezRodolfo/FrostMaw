using System;
using Abyss.Core;
using UnityEngine;
namespace Abyss.Player
{
    /// <summary>Actual-displacement footsteps and committed actions emit skill/equipment-modified hearing radii.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class VibrationEmitter : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Central sound tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Traversal and crouch state.")] private ThirdPersonClimbController movement;
        [SerializeField, Tooltip("Cached skills and boot dampening.")] private PlayerStatsModifier modifiers;
        private GameEvents events;
        private IHeartbeatState heartbeat;
        private IAbyssWorldState world;
        private IPlayerVitals vitals;
        private Vector3 previous;
        private float interval;
        private bool menus;
        /// <summary>Raised with each audible origin and calculated hearing radius.</summary>
        public event Action<Vector3, float> OnVibrationEmitted;
        /// <summary>Most recent emitted hearing radius.</summary>
        public float LastIntensity { get; private set; }
        /// <summary>Wires the generated emitter.</summary>
        public void Configure(GameBalanceSO tuning, ThirdPersonClimbController traversal, PlayerStatsModifier stats)
        { balance = tuning; movement = traversal; modifiers = stats; }
        private void Awake() { events = GameBootstrap.Instance.Events; previous = transform.position; }
        private void OnEnable()
        { events.VibrationActionPerformed += OnAction; events.PlayerTeleported += OnTeleport; events.InputModeChanged += OnMenus; }
        private void Start()
        { GameServices s = GameBootstrap.Instance.Services; s.TryGet(out heartbeat); s.TryGet(out world); s.TryGet(out vitals); }
        private void OnDisable()
        { if (events == null) return; events.VibrationActionPerformed -= OnAction; events.PlayerTeleported -= OnTeleport; events.InputModeChanged -= OnMenus; }
        private void OnTeleport(Vector3 position) { previous = position; interval = 0f; LastIntensity = 0f; }
        private void OnMenus(bool value) { menus = value; previous = transform.position; interval = 0f; }
        private bool CanEmit => !menus && Time.timeScale > 0f && vitals != null && vitals.Health > 0f && (world == null || world.IsReady);
        private void LateUpdate()
        {
            Vector3 displacement = transform.position - previous; previous = transform.position;
            float dt = Time.deltaTime;
            if (!CanEmit || dt <= 0f) return;
            interval -= dt;
            bool traversal = movement.Mode == TraversalMode.Grounded || movement.IsClimbing || movement.Mode == TraversalMode.Rope;
            if (!traversal || interval > 0f) return;
            if (!movement.IsClimbing && movement.Mode != TraversalMode.Rope) displacement.y = 0f;
            float speed = displacement.magnitude / dt;
            if (speed <= 0.05f) return;
            interval = balance.VibrationInterval; Emit(transform.position, speed * balance.MovementVibration, true);
        }
        private void OnAction(VibrationAction action, Vector3 origin)
        { Emit(origin, action == VibrationAction.Mining || action == VibrationAction.Chop ? balance.MiningVibration : action == VibrationAction.Combat ? balance.CombatVibration : balance.JumpVibration, false); }
        /// <summary>Calculates source-specific damping without publishing; traversal skills affect only movement.</summary>
        public float CalculateIntensity(float radius, bool traversal)
        {
            float result = radius * modifiers.VibrationMultiplier * (traversal ? modifiers.TraversalVibrationMultiplier : 1f);
            if (movement.IsCrouched) result *= balance.CrouchVibration;
            if (heartbeat != null && heartbeat.IsBeating) result *= balance.PeakVibrationMultiplier;
            return Mathf.Max(0f, result);
        }
        /// <summary>Publishes one finite hearing radius when live gameplay permits it.</summary>
        public void Emit(Vector3 origin, float radius, bool traversal)
        {
            if (!CanEmit || !float.IsFinite(radius) || !float.IsFinite(origin.x) || !float.IsFinite(origin.y) || !float.IsFinite(origin.z)) return;
            LastIntensity = CalculateIntensity(radius, traversal);
            if (LastIntensity <= 0f) return;
            events.RaiseVibrationEmitted(origin, LastIntensity); OnVibrationEmitted?.Invoke(origin, LastIntensity);
        }
    }
}
