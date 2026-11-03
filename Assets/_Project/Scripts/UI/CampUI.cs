using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Camp stash presentation routes whole-stack commands to the expedition transaction API.</summary>
    public sealed class CampUI : UIScreen
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Camp state and storage commands.")] private ExpeditionController expedition;
        [SerializeField, Tooltip("Screen ownership.")] private UIManager manager;
        [SerializeField, Tooltip("Existing backpack/crafting menu.")] private InventoryUI inventoryScreen;
        [SerializeField, Tooltip("Current camp title.")] private TMP_Text title;
        [SerializeField, Tooltip("Full-screen menu background.")] private GameObject backdrop;
        [SerializeField, Tooltip("Backpack transfer cells.")] private CampStorageCell[] backpack;
        [SerializeField, Tooltip("Stash transfer cells.")] private CampStorageCell[] stash;
        [SerializeField, Tooltip("Explicit atomic save.")] private Button save;
        [SerializeField, Tooltip("Explicit versioned load.")] private Button load;
        [SerializeField, Tooltip("Opens existing crafting recipes at the camp station.")] private Button cook;
        [SerializeField, Tooltip("Closes camp storage.")] private Button close;
        private GameEvents events;
        private LocalizationService localization;
        /// <summary>Wires the generated storage screen and its existing crafting target.</summary>
        public void ConfigureCamp(ExpeditionController session, UIManager stack, InventoryUI inventory, TMP_Text label, CampStorageCell[] packCells, CampStorageCell[] stashCells, Button saveButton, Button loadButton, Button cookButton, Button closeButton, GameObject shade)
        { expedition = session; manager = stack; inventoryScreen = inventory; title = label; backpack = packCells; stash = stashCells; save = saveButton; load = loadButton; cook = cookButton; close = closeButton; backdrop = shade; }
        private void Awake() => events = GameBootstrap.Instance.Events;
        private void OnEnable()
        {
            if (GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += Refresh;
            events.CampOpened += OpenCamp; events.ExpeditionChanged += Refresh; events.InventoryChanged += Refresh;
            save.onClick.AddListener(Save); load.onClick.AddListener(Load); cook.onClick.AddListener(Cook); close.onClick.AddListener(Close);
        }
        private void OnDisable()
        {
            if (events == null) return;
            if (localization != null) localization.Changed -= Refresh;
            events.CampOpened -= OpenCamp; events.ExpeditionChanged -= Refresh; events.InventoryChanged -= Refresh;
            save.onClick.RemoveListener(Save); load.onClick.RemoveListener(Load); cook.onClick.RemoveListener(Cook); close.onClick.RemoveListener(Close);
        }
        private void OpenCamp(string id)
        {
            if (string.IsNullOrEmpty(id)) { if (IsOpen) manager.Pop(); return; }
            manager.Push(this);
        }
        protected override void OnOpen() { backdrop.SetActive(true); Refresh(); }
        protected override void OnClose() { if (backdrop != null) backdrop.SetActive(false); }
        private void Save() => expedition.RequestSave();
        private void Load() => expedition.RequestLoad();
        private void Close() => manager.Pop();
        private void Cook()
        { manager.Pop(); manager.Push(inventoryScreen); inventoryScreen.GetComponent<InventoryTabs>().ShowCrafting(); }
        /// <summary>Forwards a fixed transfer cell command without owning inventory logic.</summary>
        public void Transfer(int index, bool withdraw)
        { if (!expedition.Transfer(index, withdraw)) events.RaiseNotification("camp.transfer_failed"); Refresh(); }
        private void Refresh()
        {
            if (!IsOpen || expedition.OpenedCampIndex < 0) return;
            title.text = Loc.Get(expedition.GetCamp(expedition.OpenedCampIndex).NameKey);
            ItemStorage contents = expedition.GetStash(expedition.OpenedCampIndex);
            for (int i = 0; i < backpack.Length; i++) backpack[i].Set(expedition.Inventory.GetSlot(i));
            for (int i = 0; i < stash.Length; i++) stash[i].Set(contents.GetSlot(i));
        }
    }
}

