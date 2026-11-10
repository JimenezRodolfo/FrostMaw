using Abyss.Core;
using Abyss.Player;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Completes a live central-shaft descent below world depth, plays an unscaled camera shot and returns safely to Hub.</summary>
    [DefaultExecutionOrder(150)]
    public sealed class FinalDescentEndingTrigger : MonoBehaviour, IEndgameDebugTarget
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Central ending and shaft tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Explorer capsule.")] private CharacterController player;
        [SerializeField, Tooltip("Living victory gate.")] private VitalsComponent vitals;
        [SerializeField, Tooltip("World depth and destination readiness.")] private AbyssLayerManager world;
        [SerializeField, Tooltip("Authoritative session flow.")] private GameStateManager flow;
        [SerializeField, Tooltip("Camera captured for the ending shot.")] private Camera view;
        [SerializeField, Tooltip("Cinemachine brain suspended for the authored shot.")] private Behaviour cameraBrain;
        [SerializeField, Tooltip("Normal orbit driver suspended during the shot.")] private CameraRig orbit;
        [SerializeField, Tooltip("Generated heart focal point.")] private Transform heart;
        [SerializeField, Tooltip("Safe destination after credits.")] private Vector3 hubSpawn;
        [Header("Final pit")]
        [SerializeField, Tooltip("Horizontal centre of the open shaft (world); the origin in the greybox shaft.")] private Vector3 shaftCentre;
        [SerializeField, Tooltip("Half width of the open shaft; 0 uses the balance value."), Min(0f)] private float shaftHalfWidth;
        [SerializeField, Tooltip("Development destination in front of the Guardian; zero uses the greybox arena.")] private Vector3 guardianSpot;
        private GameEvents events;
        private float elapsed;
        private bool brainEnabled, orbitEnabled;
        private Vector3 previousPosition;
        private Quaternion previousRotation;
        /// <summary>Whether the camera currently owns the ending shot.</summary>
        public bool IsRunning { get; private set; }
        /// <summary>Whether this descent already committed victory.</summary>
        public bool Completed { get; private set; }
        /// <summary>Wires all ending and safe-return dependencies before play.</summary>
        public void Configure(GameBalanceSO tuning, CharacterController explorer, VitalsComponent health, AbyssLayerManager layers, GameStateManager state, Camera camera, Behaviour brain, CameraRig rig, Transform focalPoint, Vector3 returnPosition)
        { balance = tuning; player = explorer; vitals = health; world = layers; flow = state; view = camera; cameraBrain = brain; orbit = rig; heart = focalPoint; hubSpawn = returnPosition; }
        /// <summary>Moves the final pit and the development arena destination (generated world).</summary>
        public void ConfigurePit(Vector3 centre, float halfWidth, Vector3 arenaSpot) { shaftCentre = centre; shaftHalfWidth = halfWidth; guardianSpot = arenaSpot; }
        private void Awake() { events = GameBootstrap.Instance.Events; }
        private void OnEnable() { events.GameStateChanged += OnState; GameBootstrap.Instance.Services.Register<IEndgameDebugTarget>(this); }
        private void OnDisable() { if (events != null) events.GameStateChanged -= OnState; GameBootstrap.Instance?.Services.Unregister<IEndgameDebugTarget>(this); RestoreCamera(); }
        private void Update()
        {
            if (!Completed) TryBegin();
            if (!IsRunning) return;
            elapsed += Time.unscaledDeltaTime; float t = Mathf.SmoothStep(0f, 1f, elapsed / balance.EndingSeconds);
            Vector3 start = heart.position + Vector3.up * 12f;
            view.transform.position = Vector3.Lerp(start, heart.position + Vector3.up * 4f + Vector3.back * 0.8f, t);
            view.transform.rotation = Quaternion.LookRotation(heart.position - view.transform.position, Vector3.forward);
            if (elapsed < balance.EndingSeconds) return;
            IsRunning = false; events.RaiseEndingCinematicChanged(false);
        }
        /// <summary>Commits victory once, only while alive, ready and strictly below the open central shaft.</summary>
        public bool TryBegin()
        {
            Vector3 p = player.transform.position;
            if (Completed || IsRunning || vitals.IsDead || !world.IsReady || flow.State != GameState.Playing || Time.timeScale <= 0f
                || !float.IsFinite(p.x) || !float.IsFinite(p.y) || !float.IsFinite(p.z) || p.y >= -world.WorldDepth
                || Mathf.Abs(p.x - shaftCentre.x) >= HalfWidth || Mathf.Abs(p.z - shaftCentre.z) >= HalfWidth) return false;
            Completed = IsRunning = true; elapsed = 0f;
            previousPosition = view.transform.position; previousRotation = view.transform.rotation;
            brainEnabled = cameraBrain.enabled; orbitEnabled = orbit.enabled; cameraBrain.enabled = false; orbit.enabled = false;
            events.RaiseEndingCinematicChanged(true); flow.BeginEnding(); return true;
        }
        private float HalfWidth => shaftHalfWidth > 0f ? shaftHalfWidth : balance.FinalShaftHalfWidth;
        private void RestoreCamera()
        {
            if (!Completed) return;
            if (cameraBrain != null) cameraBrain.enabled = brainEnabled; if (orbit != null) orbit.enabled = orbitEnabled; if (view != null) view.transform.SetPositionAndRotation(previousPosition, previousRotation);
        }
        /// <summary>Development-only quick route to the final arena, preserving the current expedition.</summary>
        public bool TeleportToGuardian()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (vitals.IsDead || Completed || flow.State != GameState.Playing) return false;
            Vector3 position = guardianSpot != Vector3.zero ? guardianSpot : new Vector3(0f, -world.WorldDepth + 0.1f, balance.ShaftRadius - 3f);
            bool wasEnabled = player.enabled; player.enabled = false; player.transform.position = position; player.enabled = wasEnabled;
            events.RaisePlayerTeleported(position); world.Refresh(); return true;
#else
            return false;
#endif
        }
        private void OnState(GameState state)
        {
            if (!Completed || state == GameState.Ending) return;
            RestoreCamera(); IsRunning = false; Completed = false; events.RaiseEndingCinematicChanged(false);
            // Credits return preserves inventory, skills and save files; no death transaction is involved.
            bool wasEnabled = player.enabled; player.enabled = false; player.transform.position = hubSpawn; player.enabled = wasEnabled;
            events.RaisePlayerTeleported(hubSpawn); world.Refresh();
        }
    }
}
