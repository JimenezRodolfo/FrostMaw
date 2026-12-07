using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using TMPro;
using UnityEngine;
namespace Abyss.UI
{
    /// <summary>Contextual control pop-ups (a side card with title, body and key hints, shown once each) triggered by what the
    /// explorer is doing. Place cards (Hub tour stops, camps) are requested by DiscoveryDirector on arrival. Allocation-free polling.</summary>
    public sealed class TutorialDirector : MonoBehaviour
    {
        private const int Capacity = 16;
        private const string HubWelcome = "tutorial.hub";
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Timings.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Seen flags and Hub tour state.")] private CampaignController campaign;
        [SerializeField, Tooltip("Tutorial toggle.")] private SettingsService settings;
        [SerializeField, Tooltip("Traversal state.")] private ThirdPersonClimbController movement;
        [SerializeField, Tooltip("Stamina state.")] private StaminaComponent stamina;
        [SerializeField, Tooltip("Pop-up card.")] private CanvasGroup card;
        [SerializeField, Tooltip("Card title, body and key line.")] private TMP_Text title, body, keys;
        [SerializeField, Tooltip("Card slide distance (px)."), Range(0f, 200f)] private float slide = 60f;
        [SerializeField, Tooltip("Blocking card with the action clip (tutorials that have one).")] private TutorialModal modal;
        private readonly string[] queue = new string[Capacity];
        private int head, count;
        private string current;
        private float shownUntil, nextAllowed, climbSince, poll;
        private Vector2 home;
        private GameEvents events;
        private RectTransform rect;
        /// <summary>Wires the generated pop-up.</summary>
        public void Configure(GameBalanceSO tuning, CampaignController progression, SettingsService options, ThirdPersonClimbController traversal, StaminaComponent energy, CanvasGroup group, TMP_Text heading, TMP_Text text, TMP_Text hint)
        { balance = tuning; campaign = progression; settings = options; movement = traversal; stamina = energy; card = group; title = heading; body = text; keys = hint; }
        /// <summary>Wires the blocking tutorial card.</summary>
        public void ConfigureModal(TutorialModal card) => modal = card;
        /// <summary>Raised when a card starts showing (pop-up sound).</summary>
        public event System.Action Shown;
        private void Awake() { events = GameBootstrap.Instance.Events; rect = (RectTransform)card.transform; home = rect.anchoredPosition; card.alpha = 0f; }
        private void OnEnable()
        {
            events.TutorialRequested += Request; events.InteractionChanged += OnInteraction; events.CombatTargetChanged += OnCombat;
            events.TemperatureChanged += OnTemperature; events.RelicExtracted += OnRelic; events.LevelGained += OnLevel; events.ItemGathered += OnGathered;
            events.CampFounded += OnCamp; events.QuestsChanged += OnQuests; events.WaystoneDiscovered += OnWaystone;
        }
        private void OnDisable()
        {
            events.TutorialRequested -= Request; events.InteractionChanged -= OnInteraction; events.CombatTargetChanged -= OnCombat;
            events.TemperatureChanged -= OnTemperature; events.RelicExtracted -= OnRelic; events.LevelGained -= OnLevel; events.ItemGathered -= OnGathered;
            events.CampFounded -= OnCamp; events.QuestsChanged -= OnQuests; events.WaystoneDiscovered -= OnWaystone;
        }
        private void OnInteraction(string key)
        {
            if (key == "camp.use") Request("tutorial.camp");
            else if (key == "fauna.skin") Request("tutorial.skin");
            else if (key == "survival.mine" || key == "survival.gather") Request("tutorial.gather");
            else if (key == "survival.chop") Request("tutorial.chop");
        }
        private void OnCombat(IDamageable target) { if (target != null && target.IsWildlife) Request("tutorial.combat"); }
        private void OnTemperature(TemperatureSnapshot snapshot) { if (snapshot.ColdExposure > 0.25f) Request("tutorial.cold"); else if (snapshot.HeatExposure > 0.25f) Request("tutorial.heat"); }
        private void OnRelic(string id) => Request("tutorial.relic");
        private void OnLevel(int level) => Request("tutorial.level");
        private void OnGathered(string id, int amount) => Request("tutorial.inventory");
        private void OnCamp(string id) => Request("tutorial.camp_founded");
        private void OnQuests()
        {
            if (campaign.HasElderBusiness && campaign.HubTourDone) Request("tutorial.elder_return");
            if (campaign.TrackedQuest() >= 0) Request("tutorial.compass");
        }
        private void OnWaystone(string id) => Request("tutorial.travel");
        /// <summary>Queues a pop-up unless it was already shown in this expedition.</summary>
        public void Request(string key)
        {
            if (string.IsNullOrEmpty(key) || campaign.HasSeenTutorial(key) || key == current || count >= Capacity) return;
            for (int i = 0; i < count; i++) if (queue[(head + i) % Capacity] == key) return;
            queue[(head + count) % Capacity] = key; count++;
        }
        private void Update()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (Time.timeScale > 0f && campaign.IntroDone && now >= poll) { poll = now + 0.25f; Poll(); }
            bool visible = current != null && now < shownUntil;
            if (current != null && !visible) { current = null; nextAllowed = now + balance.TutorialGap; }
            if (current == null && count > 0 && now >= nextAllowed && Time.timeScale > 0f) Show(Dequeue(), now);
            float target = visible ? 1f : 0f; card.alpha = Mathf.MoveTowards(card.alpha, target, dt * 4f);
            rect.anchoredPosition = home + Vector2.left * (slide * (1f - card.alpha));
        }
        private string Dequeue() { string key = queue[head]; queue[head] = null; head = (head + 1) % Capacity; count--; return key; }
        private void Show(string key, float now)
        {
            campaign.MarkTutorial(key);
            if (key == HubWelcome) campaign.HubTourDone = true; // the rookie has reached the village
            if (settings != null && !settings.Tutorials && !key.StartsWith("tutorial.hub")) return; // tours still play: they explain the village
            if (modal != null && modal.Has(key) && campaign.IntroDone) { nextAllowed = now + balance.TutorialGap; Shown?.Invoke(); modal.Open(key); return; } // paused until its button is pressed
            current = key; shownUntil = now + balance.TutorialSeconds; Shown?.Invoke();
            title.text = Loc.Get(key); body.text = Loc.Get(key + ".body"); keys.text = Loc.Get(key + ".keys");
        }
        private void Poll()
        {
            float depth = -movement.transform.position.y;
            if (movement.IsClimbing)
            {
                Request("tutorial.climb");
                if (climbSince <= 0f) climbSince = Time.time; else if (Time.time - climbSince > 4f) Request("tutorial.piton");
            }
            else climbSince = 0f;
            if (stamina.Normalized < 0.35f) Request("tutorial.stamina");
            if (movement.Mode == TraversalMode.Sliding) Request("tutorial.slide");
            if (depth > 60f) Request("tutorial.depth");
        }
    }
}
