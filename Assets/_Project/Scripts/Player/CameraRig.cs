using Abyss.Core;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss.Player
{
    /// <summary>Third-person orbit and allocation-free collision positioning consumed by a Cinemachine camera.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class CameraRig : MonoBehaviour
    {
        private ILookSettings lookSettings;

        [Header("Bindings")]
        [SerializeField, Tooltip("Central camera tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Player feet transform.")] private Transform target;
        [SerializeField, Tooltip("Generated input actions.")] private InputActionAsset actions;
        [SerializeField, Tooltip("Cinemachine virtual camera driven by this rig.")] private CinemachineCamera orbitCamera;
        [SerializeField, Tooltip("Cinemachine camera active while climbing or supported.")] private CinemachineCamera climbCamera;
        private bool supported;
        private bool resolveDestination;
        private IAbyssWorldState streamedWorld;
        private readonly RaycastHit[] hits = new RaycastHit[12];
        private InputAction look;
        private GameEvents events;
        private float yaw, pitch;
        private bool menus;
        private float trauma, noiseTime, aimBlend, kick, baseFov, lookIdle, slideBlend, slideRush;
        private ThirdPersonClimbController movement;
        private bool aiming, reducedEffects;
        /// <summary>Current shake trauma (0-1).</summary>
        public float Trauma => trauma;
        /// <summary>Current aim zoom blend (0-1).</summary>
        public float AimBlend => aimBlend;
        /// <summary>Adds camera shake trauma (squared falloff); ignored with reduced effects.</summary>
        public void AddTrauma(float amount) { if (!reducedEffects && amount > 0f) trauma = Mathf.Clamp01(trauma + amount); }
        /// <summary>Kicks the view upward (crossbow recoil).</summary>
        public void Kick(float degrees) { if (!reducedEffects) kick += degrees; }
        /// <summary>Enters or leaves the over-the-shoulder aim view.</summary>
        public void SetAim(bool value) => aiming = value;
        /// <summary>Points the orbit camera (yaw, pitch in degrees), e.g. after moving the explorer.</summary>
        public void SetView(float yawDegrees, float pitchDegrees) { yaw = yawDegrees; pitch = Mathf.Clamp(pitchDegrees, balance.CameraMinPitch, balance.CameraMaxPitch); }
        /// <summary>Wires generated follow and camera references.</summary>
        public void Configure(GameBalanceSO tuning, Transform player, InputActionAsset input, CinemachineCamera camera, CinemachineCamera wallCamera)
        { balance = tuning; target = player; actions = input; orbitCamera = camera; climbCamera = wallCamera; }
        private void Awake()
        {
            if (balance == null || target == null || actions == null || orbitCamera == null || climbCamera == null) { enabled = false; return; }
            look = actions.FindAction("Gameplay/Look", true);
            yaw = target.eulerAngles.y; baseFov = orbitCamera.Lens.FieldOfView; movement = target.GetComponent<ThirdPersonClimbController>();
            if (GameBootstrap.Instance != null) { events = GameBootstrap.Instance.Events; GameBootstrap.Instance.Services.TryGet(out streamedWorld); }
        }
        private void OnEnable() { if (events != null) { events.InputModeChanged += SetMenu; events.TraversalChanged += SetTraversal; events.PlayerTeleported += OnTeleport; events.WorldReadyChanged += OnWorldReady; events.ReducedEffectsChanged += OnReducedEffects; } }
        private void OnDisable() { if (events != null) { events.InputModeChanged -= SetMenu; events.TraversalChanged -= SetTraversal; events.PlayerTeleported -= OnTeleport; events.WorldReadyChanged -= OnWorldReady; events.ReducedEffectsChanged -= OnReducedEffects; } }
        private void OnReducedEffects(bool value) { reducedEffects = value; if (value) { trauma = 0f; kick = 0f; } }
        private void OnTeleport(Vector3 position) => resolveDestination = true;
        private void OnWorldReady(bool ready) { if (ready) resolveDestination = true; }
        private void SetMenu(bool value) => menus = value;
        private void SetTraversal(TraversalMode mode)
        {
            bool next = mode == TraversalMode.Climbing || mode == TraversalMode.Anchored || mode == TraversalMode.Rope || mode == TraversalMode.Ledge;
            if (next && !supported) yaw = target.eulerAngles.y;
            supported = next; orbitCamera.enabled = !next; climbCamera.enabled = next;
        }
        private void LateUpdate()
        {
            if (!menus && Time.deltaTime > 0f)
            {
                Vector2 input = look.ReadValue<Vector2>();
                if (lookSettings == null) GameBootstrap.Instance?.Services.TryGet(out lookSettings);
                float sensitivity = (look.activeControl != null && look.activeControl.device is Gamepad ? balance.StickSensitivity * Time.deltaTime : balance.MouseSensitivity) * (lookSettings != null ? lookSettings.Sensitivity : 1f);
                yaw += input.x * sensitivity; pitch = Mathf.Clamp(pitch - input.y * sensitivity, balance.CameraMinPitch, balance.CameraMaxPitch);
                lookIdle = input.sqrMagnitude > 0.0001f ? 0f : lookIdle + Time.unscaledDeltaTime;
            }
            float unscaled = Time.unscaledDeltaTime;
            TickSlideView(unscaled);
            aimBlend = Mathf.Lerp(aimBlend, aiming && !supported ? 1f : 0f, 1f - Mathf.Exp(-balance.AimBlendSharpness * unscaled));
            kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-balance.ShotKickRecovery * unscaled));
            Quaternion rotation = Quaternion.Euler(pitch - kick, yaw, 0f);
            Vector3 pivot = target.position + Vector3.up * balance.CameraHeight;
            if (aimBlend > 0.001f) // over-the-shoulder pivot, probed so it never enters walls
            {
                Vector3 side = rotation * Vector3.right;
                pivot += side * ProbeDistance(pivot, side, balance.AimShoulderOffset * aimBlend);
            }
            Vector3 backwards = rotation * Vector3.back;
            float distance = Mathf.Lerp(supported ? balance.ClimbCameraDistance : balance.CameraDistance, balance.AimCameraDistance, aimBlend) + slideBlend * balance.SlopeCameraDistance;
            if (resolveDestination && (streamedWorld == null || streamedWorld.IsReady))
            {
                resolveDestination = false;
                float clearance = ProbeDistance(pivot, backwards, distance);
                if (clearance < balance.DestinationCameraClearance && ProbeDistance(pivot, -backwards, distance) > clearance)
                { yaw += 180f; rotation = Quaternion.Euler(pitch, yaw, 0f); backwards = rotation * Vector3.back; }
            }
            distance = ProbeDistance(pivot, backwards, distance);
            Vector3 position = pivot + backwards * distance;
            if (trauma > 0f) // trauma-squared Perlin shake on unscaled time so hit-stop freezes the world, not the camera
            {
                noiseTime += unscaled * balance.ShakeFrequency;
                float shake = trauma * trauma;
                rotation *= Quaternion.Euler(Noise(0f) * balance.ShakeMaxAngle * shake, Noise(17f) * balance.ShakeMaxAngle * shake, Noise(41f) * balance.ShakeMaxAngle * 0.5f * shake);
                position += rotation * new Vector3(Noise(71f), Noise(97f), 0f) * (balance.ShakeMaxOffset * shake);
                trauma = Mathf.Max(0f, trauma - balance.ShakeDecay * unscaled);
            }
            orbitCamera.transform.SetPositionAndRotation(position, rotation);
            climbCamera.transform.SetPositionAndRotation(position, rotation);
            LensSettings lens = orbitCamera.Lens; lens.FieldOfView = Mathf.Lerp(baseFov, balance.AimFieldOfView, aimBlend) + slideRush * balance.SlopeFovBoost; orbitCamera.Lens = lens;
        }
        /// <summary>While sliding the view settles behind the motion and above the slope (so it never digs into the hill behind
        /// the explorer), pulls back and widens with speed. Any look input takes over immediately.</summary>
        private void TickSlideView(float dt)
        {
            bool sliding = movement != null && movement.IsSliding;
            slideBlend = Mathf.MoveTowards(slideBlend, sliding ? 1f : 0f, dt * 2.5f);
            float rush = sliding ? Mathf.Clamp01(movement.SlideVelocity.magnitude / balance.SlopeMaxSpeed) : 0f;
            slideRush = reducedEffects ? 0f : Mathf.Lerp(slideRush, rush, 1f - Mathf.Exp(-4f * dt));
            if (!sliding || menus || lookIdle < balance.SlopeCameraIdle) return;
            Vector3 flat = movement.SlideVelocity; flat.y = 0f;
            if (flat.sqrMagnitude < 1f) return;
            float k = 1f - Mathf.Exp(-balance.SlopeCameraSharpness * dt);
            yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, k);
            float slope = Vector3.Angle(movement.SlideNormal, Vector3.up);
            pitch = Mathf.Lerp(pitch, Mathf.Clamp(slope * 0.7f + 6f, 12f, balance.CameraMaxPitch), k);
        }
        private float Noise(float seed) => Mathf.PerlinNoise(seed, noiseTime) * 2f - 1f;
        private float ProbeDistance(Vector3 pivot, Vector3 direction, float distance)
        {
            int count = Physics.SphereCastNonAlloc(pivot, balance.CameraRadius, direction, hits, distance,
                (1 << Constants.ClimbableLayer) | (1 << Constants.GroundLayer), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) distance = Mathf.Min(distance, Mathf.Max(balance.CameraRadius, hits[i].distance - balance.CameraRadius));
            return distance;
        }
    }
}




