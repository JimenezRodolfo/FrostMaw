using System.Collections;
using Abyss.Core;
using Abyss.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss.Systems
{
    /// <summary>Waystones: one in the village and one at the start of every layer. Walking near one discovers it and using
    /// it ([E]) opens the travel menu. Travelling down is free; climbing back up costs food: first from the hunger meter
    /// (above a reserve), then from meals in the backpack. Zero allocations per frame.</summary>
    public sealed class FastTravelNetwork : MonoBehaviour
    {
        /// <summary>One travel point.</summary>
        [System.Serializable]
        public struct Waystone
        {
            [Tooltip("Stable id saved with the expedition.")] public string id;
            [Tooltip("Localized place name key.")] public string nameKey;
            [Tooltip("Abyss layer (0 = village).")] public int layer;
            [Tooltip("Where the explorer arrives.")] public Vector3 arrival;
            [Tooltip("Facing on arrival (deg).")] public float yaw;
            [Tooltip("Stone position (use and discovery centre).")] public Vector3 stone;
            [Tooltip("Glow switched on once discovered.")] public GameObject beacon;
            [Tooltip("Stone model, set onto the streamed ground when it first loads.")] public Transform visual;
            [Tooltip("Placed exactly by the builder (no run-time snap).")] public bool placed;
        }

        [Header("Generated bindings")]
        [SerializeField, Tooltip("Radii, food cost and fade timing.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Backpack (food).")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Relocation and streaming wait.")] private ExpeditionController expedition;
        [SerializeField, Tooltip("Streamed world readiness.")] private AbyssLayerManager world;
        [SerializeField, Tooltip("Explorer movement, frozen while travelling.")] private ThirdPersonClimbController movement;
        [SerializeField, Tooltip("Death state.")] private VitalsComponent vitals;
        [SerializeField, Tooltip("Generated input (Gameplay/Interact).")] private InputActionAsset actions;
        [SerializeField, Tooltip("Full-screen black fade.")] private CanvasGroup fade;
        [SerializeField, Tooltip("Village first, then one per layer start.")] private Waystone[] stones = new Waystone[0];

        private bool[] discovered, grounded;
        private const float SnapLift = 8f, SnapReach = 24f, SnapRange = 150f;
        private static readonly int GroundMask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer); // terrain only: never a roof or a tree
        private InputAction interact;
        private GameEvents events;
        private GameServices services;
        private bool menus, promptOwned, travelling;
        private float nextPoll;

        /// <summary>Number of waystones.</summary>
        public int Count => stones.Length;
        /// <summary>Whether a journey is under way (fade and streaming wait).</summary>
        public bool IsTravelling => travelling;
        /// <summary>Localized name key of a waystone.</summary>
        public string NameKey(int index) => stones[index].nameKey;
        /// <summary>Layer of a waystone.</summary>
        public int Layer(int index) => stones[index].layer;
        /// <summary>Stable id of a waystone.</summary>
        public string Id(int index) => stones[index].id;
        /// <summary>Stone position of a waystone.</summary>
        public Vector3 StonePosition(int index) => stones[index].stone;
        /// <summary>Whether a waystone has been discovered (the village stone always is).</summary>
        public bool IsDiscovered(int index) => discovered != null && (uint)index < discovered.Length && discovered[index];

        /// <summary>Wires the generated network; called by BatchSceneBuilder.</summary>
        public void Configure(GameBalanceSO tuning, InventoryComponent backpack, ExpeditionController session, AbyssLayerManager streaming,
            ThirdPersonClimbController explorer, VitalsComponent survival, InputActionAsset input, CanvasGroup blackout, Waystone[] points)
        { balance = tuning; inventory = backpack; expedition = session; world = streaming; movement = explorer; vitals = survival; actions = input; fade = blackout; stones = points; }

        private void Awake()
        {
            discovered = new bool[stones.Length]; grounded = new bool[stones.Length];
            for (int i = 0; i < stones.Length; i++) grounded[i] = stones[i].placed;
            if (discovered.Length > 0) discovered[0] = true;
            interact = actions != null ? actions.FindAction("Gameplay/Interact") : null;
            if (fade != null) { fade.alpha = 0f; fade.blocksRaycasts = false; }
            RefreshBeacons();
        }

        private void OnEnable()
        {
            if (GameBootstrap.Instance == null) return;
            events = GameBootstrap.Instance.Events; services = GameBootstrap.Instance.Services;
            services.Register(this); events.InputModeChanged += OnMenus;
        }

        private void OnDisable()
        {
            if (events != null) events.InputModeChanged -= OnMenus;
            services?.Unregister(this);
        }

        private void OnMenus(bool value) => menus = value;

        private void Update()
        {
            if (events == null || travelling || inventory == null || (vitals != null && vitals.IsDead)) return;
            Vector3 at = inventory.transform.position;
            if (Time.unscaledTime >= nextPoll)
            {
                nextPoll = Time.unscaledTime + 0.25f;
                float discover = balance.WaystoneDiscoverRadius * balance.WaystoneDiscoverRadius;
                for (int i = 0; i < stones.Length; i++)
                {
                    if (!grounded[i] && world != null && world.IsReady && (stones[i].stone - at).sqrMagnitude <= SnapRange * SnapRange) Ground(i);
                    if (!discovered[i] && (stones[i].stone - at).sqrMagnitude <= discover) Discover(i);
                }
            }
            if (menus || Time.timeScale <= 0f) return;
            int near = -1; float best = balance.WaystoneUseRadius * balance.WaystoneUseRadius;
            for (int i = 0; i < stones.Length; i++)
            {
                float d = (stones[i].stone - at).sqrMagnitude;
                if (d <= best) { best = d; near = i; }
            }
            if (near >= 0)
            {
                promptOwned = true; events.RaiseInteractionChanged("travel.use");
                if (interact != null && interact.WasPressedThisFrame()) { if (!discovered[near]) Discover(near); events.RaiseFastTravelRequested(near); }
            }
            else if (promptOwned) { promptOwned = false; events.RaiseInteractionChanged("traversal.grab"); }
        }

        // the stones are placed from the world plan; the streamed terrain decides their exact height
        private void Ground(int index)
        {
            grounded[index] = true;
            if (!Physics.Raycast(stones[index].stone + Vector3.up * SnapLift, Vector3.down, out RaycastHit hit, SnapReach, GroundMask, QueryTriggerInteraction.Ignore)) return;
            stones[index].stone = hit.point;
            if (stones[index].visual != null) stones[index].visual.position = hit.point;
        }

        private static Vector3 OnGround(Vector3 point)
            => Physics.Raycast(point + Vector3.up * SnapLift, Vector3.down, out RaycastHit hit, SnapReach, GroundMask, QueryTriggerInteraction.Ignore) ? hit.point + Vector3.up * 0.15f : point;

        private void Discover(int index)
        {
            discovered[index] = true; RefreshBeacons();
            events.RaiseWaystoneDiscovered(stones[index].id); events.RaiseNotification("travel.discovered");
        }

        private void RefreshBeacons()
        {
            for (int i = 0; i < stones.Length; i++) if (stones[i].beacon != null) stones[i].beacon.SetActive(discovered != null && discovered[i]);
        }

        /// <summary>Food (hunger points) needed to go from one waystone to another: free downwards, paid per layer climbed.</summary>
        public float Cost(int from, int to)
        {
            if ((uint)from >= stones.Length || (uint)to >= stones.Length) return 0f;
            int climbed = stones[from].layer - stones[to].layer;
            return climbed > 0 ? climbed * balance.TravelFoodPerLayer : 0f;
        }

        /// <summary>Total food (hunger points) carried in the backpack.</summary>
        public float FoodAvailable()
        {
            float total = 0f;
            for (int i = 0; i < inventory.SlotCount; i++)
            {
                ItemInstance slot = inventory.GetSlot(i);
                if (slot != null && !slot.IsEmpty && slot.Data is ConsumableItemSO food && food.Food > 0f) total += food.Food * slot.Amount;
            }
            return total;
        }

        /// <summary>Hunger points the meter can give to a climb (everything above the travel reserve).</summary>
        public float HungerAvailable() => vitals != null && !vitals.IsDead ? Mathf.Max(0f, vitals.Hunger - balance.TravelHungerReserve) : 0f;

        /// <summary>Everything a climb can be paid with: spare hunger plus carried meals.</summary>
        public float TravelBudget() => HungerAvailable() + FoodAvailable();

        /// <summary>Whether the journey is possible now (both stones discovered, enough food to climb).</summary>
        public bool CanTravel(int from, int to)
            => !travelling && from != to && IsDiscovered(from) && IsDiscovered(to) && TravelBudget() >= Cost(from, to);

        /// <summary>Pays the food (hunger meter first, then the smallest meals) and starts the journey; false when it is not possible.</summary>
        public bool TryTravel(int from, int to)
        {
            if (!CanTravel(from, to) || (world != null && !world.IsReady)) return false;
            float owed = Cost(from, to);
            float fromMeter = Mathf.Min(owed, HungerAvailable());
            if (fromMeter > 0f && vitals.SpendHunger(fromMeter)) owed -= fromMeter;
            while (owed > 0.01f) // the rest comes from meals, smallest first
            {
                ConsumableItemSO cheapest = null;
                for (int i = 0; i < inventory.SlotCount; i++)
                {
                    ItemInstance slot = inventory.GetSlot(i);
                    if (slot == null || slot.IsEmpty || !(slot.Data is ConsumableItemSO food) || food.Food <= 0f) continue;
                    if (cheapest == null || food.Food < cheapest.Food) cheapest = food;
                }
                if (cheapest == null || !inventory.TryRemove(cheapest, 1)) return false; // checked above: cannot happen
                owed -= cheapest.Food;
            }
            if (promptOwned) { promptOwned = false; events.RaiseInteractionChanged("traversal.grab"); }
            StartCoroutine(Journey(stones[to]));
            return true;
        }

        private IEnumerator Journey(Waystone destination)
        {
            travelling = true;
            if (fade != null) fade.blocksRaycasts = true;
            yield return Fade(1f);
            bool wasMoving = movement != null && movement.enabled;
            if (movement != null) movement.enabled = false;
            expedition.RelocatePlayer(destination.arrival);
            inventory.transform.rotation = Quaternion.Euler(0f, destination.yaw, 0f);
            float end = Time.realtimeSinceStartup + 30f;
            while (world != null && !world.IsReady && Time.realtimeSinceStartup < end) yield return null;
            for (int i = 0; i < 8; i++) yield return null; // streamed colliders settle before the explorer can move
            if (!destination.placed) expedition.RelocatePlayer(OnGround(destination.arrival));
            if (movement != null) movement.enabled = wasMoving;
            yield return Fade(0f);
            if (fade != null) fade.blocksRaycasts = false;
            travelling = false;
            events.RaiseNotification("travel.arrived");
        }

        private IEnumerator Fade(float target)
        {
            if (fade == null) yield break;
            float speed = 1f / Mathf.Max(0.05f, balance.TravelFadeSeconds);
            while (!Mathf.Approximately(fade.alpha, target)) { fade.alpha = Mathf.MoveTowards(fade.alpha, target, Time.unscaledDeltaTime * speed); yield return null; }
        }

        /// <summary>Discovered waystone ids for the save file.</summary>
        public string[] Capture()
        {
            int count = 0; for (int i = 0; i < stones.Length; i++) if (discovered[i]) count++;
            string[] ids = new string[count]; count = 0;
            for (int i = 0; i < stones.Length; i++) if (discovered[i]) ids[count++] = stones[i].id;
            return ids;
        }

        /// <summary>Restores discovered waystones (null: older save, only the village stone).</summary>
        public void Restore(string[] ids)
        {
            for (int i = 0; i < discovered.Length; i++) discovered[i] = i == 0;
            if (ids != null)
                for (int i = 0; i < stones.Length; i++)
                    for (int k = 0; k < ids.Length; k++) if (ids[k] == stones[i].id) { discovered[i] = true; break; }
            RefreshBeacons();
        }
    }
}
