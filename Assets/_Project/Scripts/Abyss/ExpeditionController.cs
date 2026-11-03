using System.Collections;
using System.Collections.Generic;
using System.IO;
using Abyss.Core;
using Abyss.Player;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Abyss.Systems
{
    /// <summary>Owns durable camp state, lossless death bags and queued persistence independently of terrain scenes.</summary>
    [DefaultExecutionOrder(50), DisallowMultipleComponent]
    public sealed partial class ExpeditionController : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Camp, durability and persistence tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Destination collision readiness.")] private AbyssLayerManager world;
        [SerializeField, Tooltip("Stable fixed camps in biome order; Hub first.")] private CampDefinitionSO[] definitions;
        [SerializeField, Tooltip("Player inventory.")] private InventoryComponent inventory;
        [SerializeField, Tooltip("Worn equipment retained on death.")] private EquipmentComponent equipment;
        [SerializeField, Tooltip("Vitals and the single survival clock.")] private VitalsComponent vitals;
        [SerializeField, Tooltip("Illness persistence and recovery.")] private TemperatureComponent temperature;
        [SerializeField, Tooltip("Skills, load and camp insulation.")] private PlayerStatsModifier modifiers;
        [SerializeField, Tooltip("Respawn stamina restoration.")] private StaminaComponent stamina;
        [SerializeField, Tooltip("Traversal reset on relocation.")] private ThirdPersonClimbController movement;
        [SerializeField, Tooltip("Generated interaction actions.")] private InputActionAsset actions;
        [SerializeField, Tooltip("Recoverable backpack prefab.")] private LootBag bagPrefab;
        [SerializeField, Tooltip("Persistent container outside all streamed terrain scenes.")] private Transform bagRoot;
        [SerializeField, Tooltip("One-shot Hub training chest.")] private EquipmentChest trainingChest;
        private readonly List<LootBag> bags = new List<LootBag>(8);
        private ItemStorage[] stashes;
        private bool[] founded;
        private GameEvents events;
        private GameServices services;
        private InputAction interact;
        private CharacterController capsule;
        private CraftingManager jobs;
        private Coroutine worker;
        private bool running, menus, deathPending, savePending, loadPending, respawnPending, respawning;
        private bool promptOwned, allowAutosave;
        private Vector3 deathPosition;
        private float respawnAt;
        private int lastCamp, openedCamp = -1;
        private string savePath;
        private ExpeditionSaveData progression = new ExpeditionSaveData();
        /// <summary>Provisional automatic recovery; the later death screen can take explicit ownership.</summary>
        public bool AutomaticRespawn { get; set; } = true;
        /// <summary>Deepest reached position in positive meters.</summary>
        public float DeepestDepth { get; private set; }
        /// <summary>Index of the last founded respawn camp.</summary>
        public int LastCampIndex => lastCamp;
        /// <summary>Camp currently owned by the stash screen, or -1.</summary>
        public int OpenedCampIndex => openedCamp;
        /// <summary>Number of stable camp definitions.</summary>
        public int CampCount => definitions.Length;
        /// <summary>Last completed disk operation result.</summary>
        public bool LastIoSucceeded { get; private set; }
        /// <summary>Whether a disk request is queued.</summary>
        public bool HasPendingIO => savePending || loadPending;
        /// <summary>Whether a dead player is waiting for destination collision.</summary>
        public bool IsRespawning => respawning;
        /// <summary>Current explicit save file path.</summary>
        public string SavePath => savePath;
        /// <summary>Backpack view for storage presentation.</summary>
        public InventoryComponent Inventory => inventory;
        /// <summary>Count of nonempty recoverable death bags.</summary>
        public int BagCount { get { int count = 0; for (int i = 0; i < bags.Count; i++) if (bags[i] != null && bags[i].HasLoot) count++; return count; } }
        /// <summary>Wires the complete persistent expedition before Awake.</summary>
        public void Configure(GameBalanceSO tuning, AbyssLayerManager manager, CampDefinitionSO[] camps, InventoryComponent backpack,
            EquipmentComponent armor, VitalsComponent survival, TemperatureComponent climate, PlayerStatsModifier stats,
            StaminaComponent energy, ThirdPersonClimbController locomotion, InputActionAsset input, LootBag prefab, Transform container, EquipmentChest chest)
        {
            balance = tuning; world = manager; definitions = camps; inventory = backpack; equipment = armor; vitals = survival;
            temperature = climate; modifiers = stats; stamina = energy; movement = locomotion; actions = input; bagPrefab = prefab; bagRoot = container; trainingChest = chest;
        }
        private void Awake()
        {
            if (balance == null || world == null || definitions == null || definitions.Length == 0 || inventory == null || equipment == null || vitals == null || temperature == null || modifiers == null || stamina == null || movement == null || actions == null || bagPrefab == null || bagRoot == null || trainingChest == null)
            { enabled = false; return; }
            services = GameBootstrap.Instance.Services; events = GameBootstrap.Instance.Events;
            founded = new bool[definitions.Length]; stashes = new ItemStorage[definitions.Length]; founded[0] = true;
            for (int i = 0; i < definitions.Length; i++) stashes[i] = new ItemStorage(balance.CampStashSlots);
            capsule = inventory.GetComponent<CharacterController>(); jobs = inventory.GetComponent<CraftingManager>(); interact = actions.FindAction("Gameplay/Interact", true);
            savePath = Path.Combine(Application.persistentDataPath, "expedition_v1.json"); allowAutosave = !File.Exists(savePath);
        }
        private void OnEnable()
        {
            if (services == null) return;
            services.Register(this); events.PlayerDied += OnDeath; events.InputModeChanged += SetMenus;
            running = true; worker = StartCoroutine(Work());
        }
        private void OnDisable()
        {
            running = false; if (worker != null) StopCoroutine(worker);
            if (events != null) { events.PlayerDied -= OnDeath; events.InputModeChanged -= SetMenus; }
            services?.Unregister(this); modifiers?.SetCampWarmth(0f);
        }
        private void SetMenus(bool value) => menus = value;
        private void OnDeath()
        {
            if (deathPending || respawning) return;
            deathPosition = inventory.transform.position; DeepestDepth = Mathf.Max(DeepestDepth, Mathf.Max(0f, -deathPosition.y));
            deathPending = true; respawnAt = Time.time + balance.RespawnDelay;
            if (openedCamp >= 0) { openedCamp = -1; events.RaiseCampOpened(string.Empty); }
        }
        private IEnumerator Work()
        {
            while (running)
            {
                if (deathPending) { ProcessDeath(); deathPending = false; }
                if (vitals.IsDead && !respawning && (respawnPending || (AutomaticRespawn && Time.time >= respawnAt)))
                {
                    respawnPending = false; respawning = true; Teleport(definitions[lastCamp].SpawnPosition);
                    while (running && !world.IsReady) yield return null;
                    if (!running) yield break;
                    temperature.RestoreIllness(0f, 0f); vitals.ResetForRespawn(); temperature.Refresh(); stamina.SetCurrent(stamina.Maximum);
                    respawning = false; if (allowAutosave) savePending = true; events.RaiseExpeditionChanged();
                }
                if (loadPending) { loadPending = false; LastIoSucceeded = LoadNow(); events.RaiseNotification(LastIoSucceeded ? "save.loaded" : "save.failed"); }
                if (savePending) { savePending = false; LastIoSucceeded = SaveNow(); events.RaiseNotification(LastIoSucceeded ? "save.saved" : "save.failed"); }
                yield return null;
            }
        }
        private void ProcessDeath()
        {
            LootBag bag = AcquireBag(); bag.transform.position = deathPosition;
            if (!inventory.TryDropAll(bag.Items)) { Debug.LogError("Death backpack transaction did not fit an empty bag.", this); return; }
            bag.gameObject.SetActive(bag.HasLoot); equipment.ApplyDeathWear(); events.RaiseExpeditionChanged();
        }
        private LootBag AcquireBag()
        {
            for (int i = 0; i < bags.Count; i++) if (bags[i] != null && !bags[i].HasLoot) return bags[i];
            LootBag bag = Instantiate(bagPrefab, bagRoot); bags.Add(bag); return bag;
        }
        private void Teleport(Vector3 position)
        {
            stamina.SetContinuousDrain(0f, true);
            bool wasEnabled = capsule.enabled; capsule.enabled = false; inventory.transform.position = position; capsule.enabled = wasEnabled;
            events.RaisePlayerTeleported(position); world.Refresh(); temperature.Refresh();
        }
        /// <summary>Requests recovery using the last founded camp, once the death backpack is committed.</summary>
        public void RequestRespawn(bool atHub = false) { if (vitals.IsDead && !respawning && !respawnPending) { if (atHub) lastCamp = 0; respawnPending = true; } }
        /// <summary>Moves the explorer (new expedition start, tutorial) and waits for streamed collision like a respawn.</summary>
        public void RelocatePlayer(Vector3 position) => Teleport(position);
        /// <summary>Starts a fresh profile: the next camp visit autosaves over any previous file.</summary>
        public void BeginNewProfile() { allowAutosave = true; }
        /// <summary>Founds a camp without proximity (new expedition start) and makes it the respawn point.</summary>
        public void FoundCampSilently(int index) { if ((uint)index >= definitions.Length) return; founded[index] = true; lastCamp = index; events.RaiseExpeditionChanged(); }
        /// <summary>Saves immediately ignoring camp proximity (new expedition creation and Extreme bookkeeping).</summary>
        public bool ForceSave()
        {
            if (vitals.IsDead || !world.IsReady) return false;
            ExpeditionSaveData data = CaptureState(); bool saved = ExpeditionSaveSerializer.TryWrite(savePath, data, balance.MaximumSaveBytes);
            if (saved) allowAutosave = true; return saved;
        }
        /// <summary>Deletes the save file (Extreme death).</summary>
        public void DeleteSave() { allowAutosave = false; savePending = false; try { if (File.Exists(savePath)) File.Delete(savePath); } catch (IOException exception) { Debug.LogException(exception, this); } }
        /// <summary>Whether a save file exists.</summary>
        public bool HasSaveFile => File.Exists(savePath);
        /// <summary>Overrides the explicit persistence destination for profiles or isolated tests.</summary>
        public void SetSavePath(string path) { savePath = Path.GetFullPath(path); allowAutosave = !File.Exists(savePath); }
        /// <summary>Queues a save outside Update; execution revalidates camp proximity.</summary>
        public void RequestSave() => savePending = true;
        /// <summary>Queues an explicit load outside input Update handlers.</summary>
        public void RequestLoad() { savePending = false; loadPending = true; }
        /// <summary>Reads a stable fixed camp definition.</summary>
        public CampDefinitionSO GetCamp(int index) => (uint)index < definitions.Length ? definitions[index] : null;
        /// <summary>Reads a camp's persistent storage.</summary>
        public ItemStorage GetStash(int index) => stashes != null && (uint)index < stashes.Length ? stashes[index] : null;
        /// <summary>Resolves a founded camp by stable save identity.</summary>
        public bool IsCampFounded(string id) { int index = FindCamp(id); return index >= 0 && founded[index]; }
        private int FindCamp(string id) { for (int i = 0; i < definitions.Length; i++) if (definitions[i].CampId == id) return i; return -1; }
        /// <summary>Reads a persistent bag by its session index, including reusable emptied bags.</summary>
        public LootBag GetBag(int index) => (uint)index < bags.Count ? bags[index] : null;
        private bool NearCamp(int index, float radius) => (uint)index < definitions.Length && (inventory.transform.position - definitions[index].Position).sqrMagnitude <= radius * radius;
        /// <summary>Founds a reachable camp, unlocks its rope, establishes respawn and queues an autosave.</summary>
        public bool UseCamp(int index)
        {
            if (vitals.IsDead || !world.IsReady || !NearCamp(index, balance.InteractionRadius)) return false;
            if (!founded[index]) events.RaiseCampFounded(definitions[index].CampId);
            founded[index] = true; lastCamp = openedCamp = index; if (allowAutosave) savePending = true;
            events.RaiseExpeditionChanged(); events.RaiseCampOpened(definitions[index].CampId); return true;
        }
        /// <summary>Transfers a whole selected stack between the currently reachable camp and backpack.</summary>
        public bool Transfer(int slot, bool withdraw)
        {
            if (vitals.IsDead || openedCamp < 0 || !founded[openedCamp] || !NearCamp(openedCamp, balance.InteractionRadius)) return false;
            ItemStorage stash = stashes[openedCamp]; ItemInstance item = withdraw ? stash.GetSlot(slot) : inventory.GetSlot(slot);
            if (item == null || item.IsEmpty) return false;
            bool success = withdraw ? inventory.TryWithdraw(stash, slot, item.Amount) : inventory.TryDeposit(stash, slot, item.Amount);
            if (success) { if (allowAutosave) savePending = true; events.RaiseExpeditionChanged(); } return success;
        }
        private void Update()
        {
            if (!vitals.IsDead && !respawning) DeepestDepth = Mathf.Max(DeepestDepth, Mathf.Max(0f, -inventory.transform.position.y));
            bool warm = false;
            for (int i = 0; i < definitions.Length; i++) if (founded[i] && NearCamp(i, balance.CampWarmthRadius)) { warm = true; break; }
            modifiers.SetCampWarmth(warm ? balance.CampWarmth : 0f);
            for (int i = 0; i < bags.Count; i++)
                if (bags[i] != null && bags[i].HasLoot)
                    bags[i].gameObject.SetActive(Mathf.Abs(bags[i].transform.position.y - inventory.transform.position.y) <= balance.StreamPreloadDistance);
            if (openedCamp >= 0 && !NearCamp(openedCamp, balance.InteractionRadius)) { openedCamp = -1; events.RaiseCampOpened(string.Empty); }
            if (menus || vitals.IsDead || !world.IsReady || Time.timeScale <= 0f) return;
            LootBag nearby = null; int camp = -1; float nearest = balance.InteractionRadius * balance.InteractionRadius;
            for (int i = 0; i < bags.Count; i++)
            {
                if (bags[i] == null || !bags[i].HasLoot || !bags[i].isActiveAndEnabled) continue;
                float distance = (bags[i].transform.position - inventory.transform.position).sqrMagnitude;
                if (distance <= nearest) { nearby = bags[i]; nearest = distance; }
            }
            if (nearby == null) for (int i = 0; i < definitions.Length; i++) if (NearCamp(i, balance.InteractionRadius)) { camp = i; break; }
            if (nearby != null || camp >= 0)
            {
                promptOwned = true; events.RaiseInteractionChanged(nearby != null ? "camp.recover" : "camp.use");
                if (interact.WasPressedThisFrame())
                {
                    if (nearby != null) { if (nearby.TryRecover(inventory)) savePending = allowAutosave && NearCamp(lastCamp, balance.InteractionRadius); else events.RaiseNotification("inventory.full"); }
                    else UseCamp(camp);
                }
            }
            else if (promptOwned) { promptOwned = false; events.RaiseInteractionChanged("traversal.grab"); }
        }
    }
}




