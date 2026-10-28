using Abyss.Core;
using Abyss.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss.Systems
{
    /// <summary>Consumes pitons and selects nearby anchor or rope interactions without per-frame allocations.</summary>
    public sealed class PitonPlacer : MonoBehaviour
    {
        [Header("Generated Bindings")]
        [SerializeField, Tooltip("Piton stock and interaction tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Player traversal component.")] private ThirdPersonClimbController player;
        [SerializeField, Tooltip("Generated action asset.")] private InputActionAsset actions;
        [SerializeField, Tooltip("Anchor prefab with collider and visual.")] private AnchorPiton pitonPrefab;
        [SerializeField, Tooltip("Container for placed anchors.")] private Transform anchorRoot;
        private readonly Collider[] nearby = new Collider[16];
        private InputAction place, interact;
        private GameEvents events;
        private bool menus;
        private string previousHint;
        private int count, placedCount;
        private IPitonStock inventoryStock;
        private AnchorPiton[] stock;
        /// <summary>Remaining consumable pitons.</summary>
        public int Count => inventoryStock != null ? inventoryStock.PitonCount : count;
        /// <summary>Assigns all generated placement references.</summary>
        public void Configure(GameBalanceSO tuning, ThirdPersonClimbController movement, InputActionAsset input, AnchorPiton prefab, Transform container)
        { balance = tuning; player = movement; actions = input; pitonPrefab = prefab; anchorRoot = container; }
        private void Awake()
        {
            if (balance == null || player == null || actions == null || pitonPrefab == null || anchorRoot == null) { enabled = false; return; }
            count = balance.StarterPitons;
            if (GameBootstrap.Instance != null) GameBootstrap.Instance.Services.TryGet(out inventoryStock);
            stock = new AnchorPiton[inventoryStock != null ? balance.PitonPoolCapacity : count];
            for (int i = 0; i < stock.Length; i++)
            {
                stock[i] = Instantiate(pitonPrefab, anchorRoot);
                stock[i].gameObject.SetActive(false);
            }
            if (GameBootstrap.Instance != null) events = GameBootstrap.Instance.Events;
            place = actions.FindAction("Gameplay/PlacePiton", true); interact = actions.FindAction("Gameplay/Interact", true);
        }
        private void OnEnable() { if (events != null) events.InputModeChanged += SetMenu; }
        private void OnDisable() { if (events != null) events.InputModeChanged -= SetMenu; }
        private void SetMenu(bool value) => menus = value;
        private void Start() => events?.RaisePitonCountChanged(Count);
        private void Update()
        {
            if (menus || Time.timeScale <= 0f) return;
            int length = Physics.OverlapSphereNonAlloc(transform.position, balance.InteractionRadius, nearby,
                1 << Constants.InteractableLayer, QueryTriggerInteraction.Collide);
            Collider closest = null; float nearest = float.PositiveInfinity;
            for (int i = 0; i < length; i++)
            {
                // only anchors and ropes belong to this prompt: nodes, drops, NPCs and stations share the Interactable layer
                if (!nearby[i].TryGetComponent(out AnchorPiton _) && !nearby[i].TryGetComponent(out FixedRope _)) continue;
                float distance = (nearby[i].ClosestPoint(transform.position) - transform.position).sqrMagnitude;
                if (distance < nearest) { nearest = distance; closest = nearby[i]; }
            }
            string hint = player.Mode == TraversalMode.Anchored ? "traversal.anchor" : closest != null ? "traversal.interact" : player.IsClimbing ? "traversal.piton" : "traversal.grab";
            if (hint != previousHint) { previousHint = hint; events?.RaiseInteractionChanged(hint); }
            if (place.WasPressedThisFrame()) TryPlace();
            if (interact.WasPressedThisFrame() && closest != null)
            {
                if (closest.TryGetComponent(out AnchorPiton piton)) piton.Use(player);
                else if (closest.TryGetComponent(out FixedRope rope)) rope.Use(player);
            }
        }
        /// <summary>Places and consumes one piton only while attached to a climbable wall.</summary>
        public bool TryPlace()
        {
            if (!player.IsClimbing || Count <= 0 || placedCount >= stock.Length) return false;
            if (inventoryStock != null && !inventoryStock.ConsumePiton()) return false;
            AnchorPiton anchor = stock[placedCount++];
            anchor.transform.SetPositionAndRotation(player.WallPoint, Quaternion.LookRotation(player.WallNormal));
            anchor.gameObject.SetActive(true);
            anchor.Configure(player.transform.position); if (inventoryStock == null) count--;
            events?.RaisePitonCountChanged(Count); anchor.Use(player); return true;
        }
    }
}



