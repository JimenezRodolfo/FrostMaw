using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Waystone travel menu: discovered destinations with their food cost (free downwards, food per layer climbed, paid from hunger then meals).</summary>
    public sealed class FastTravelScreen : UIScreen
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Screen stack.")] private UIManager manager;
        [SerializeField, Tooltip("Waystones, costs and travel.")] private FastTravelNetwork network;
        [SerializeField, Tooltip("Optional full-screen backdrop.")] private GameObject backdrop;
        [SerializeField, Tooltip("Destination rows.")] private Button[] rows = new Button[0];
        [SerializeField, Tooltip("Destination names.")] private TMP_Text[] names = new TMP_Text[0];
        [SerializeField, Tooltip("Destination costs.")] private TMP_Text[] costs = new TMP_Text[0];
        [SerializeField, Tooltip("Food carried readout.")] private TMP_Text food;
        [SerializeField, Tooltip("Close button.")] private Button close;
        private int[] rowStone;
        private int from = -1;
        private GameEvents events;

        /// <summary>Wires the generated menu; called by BatchSceneBuilder.</summary>
        public void ConfigureTravel(UIManager stack, FastTravelNetwork travel, GameObject veil, Button[] buttons, TMP_Text[] labels, TMP_Text[] prices, TMP_Text carried, Button exit)
        { manager = stack; network = travel; backdrop = veil; rows = buttons; names = labels; costs = prices; food = carried; close = exit; }

        private void Awake()
        {
            rowStone = new int[rows.Length];
            for (int i = 0; i < rows.Length; i++) { int slot = i; rows[i].onClick.AddListener(() => Choose(slot)); }
            if (close != null) close.onClick.AddListener(Close);
            if (backdrop != null) backdrop.SetActive(false);
        }

        private void OnEnable()
        {
            events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (events != null) { events.FastTravelRequested += Open; events.PlayerDied += Close; }
        }

        private void OnDisable()
        {
            if (events != null) { events.FastTravelRequested -= Open; events.PlayerDied -= Close; }
        }

        private void Open(int stone)
        {
            if (IsOpen || network == null || network.IsTravelling) return;
            from = stone; manager.Push(this);
            events.RaiseTutorialRequested("tutorial.travel");
        }

        private void Close() { if (IsOpen) manager.Pop(); }

        /// <inheritdoc/>
        protected override void OnOpen() { if (backdrop != null) backdrop.SetActive(true); Refresh(); }
        /// <inheritdoc/>
        protected override void OnClose() { if (backdrop != null) backdrop.SetActive(false); }

        private void Choose(int slot)
        {
            if (slot >= rows.Length || !rows[slot].interactable) return;
            int to = rowStone[slot];
            if (network.TryTravel(from, to)) manager.CloseAll();
            else { events.RaiseNotification("travel.no_food"); Refresh(); }
        }

        private void Refresh()
        {
            float carried = network.TravelBudget(); // spare hunger plus carried meals
            if (food != null) food.text = string.Format(Loc.Get("travel.budget"), Mathf.FloorToInt(network.HungerAvailable()), Mathf.FloorToInt(network.FoodAvailable()));
            int row = 0;
            for (int i = 0; i < network.Count && row < rows.Length; i++)
            {
                if (!network.IsDiscovered(i)) continue;
                rowStone[row] = i;
                names[row].text = string.Format(Loc.Get("travel.row"), Loc.Get(network.NameKey(i)), network.Layer(i));
                float cost = network.Cost(from, i);
                bool here = i == from, affordable = carried >= cost;
                costs[row].text = here ? Loc.Get("travel.here") : cost <= 0f ? Loc.Get("travel.free")
                    : string.Format(Loc.Get(affordable ? "travel.cost" : "travel.cost_short"), Mathf.CeilToInt(cost));
                rows[row].interactable = !here && affordable;
                rows[row].gameObject.SetActive(true);
                row++;
            }
            for (; row < rows.Length; row++) rows[row].gameObject.SetActive(false);
        }
    }
}
