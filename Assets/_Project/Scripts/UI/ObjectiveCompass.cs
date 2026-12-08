using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss.UI
{
    /// <summary>HUD compass (bottom right): the dial turns with the camera (north = the village side of the Maw) and V
    /// toggles a diamond pointing at the tracked quest's current objective, with its distance. Zero allocations per frame.</summary>
    public sealed class ObjectiveCompass : MonoBehaviour
    {
        /// <summary>Objective anchor ids placed on the hub NPCs.</summary>
        public const string ElderId = "npc_elder", MerchantId = "npc_merchant", SmithId = "npc_smith", TailorId = "npc_tailor";
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Refresh and arrival tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Gameplay camera (heading).")] private Transform view;
        [SerializeField, Tooltip("Explorer (distance origin).")] private Transform explorer;
        [SerializeField, Tooltip("Rotating dial with the cardinal letters.")] private RectTransform dial;
        [SerializeField, Tooltip("Rotating pivot of the objective diamond.")] private RectTransform markerPivot;
        [SerializeField, Tooltip("Objective diamond visibility.")] private CanvasGroup markerGroup;
        [SerializeField, Tooltip("Distance readout in the compass centre.")] private TMP_Text distance;
        [SerializeField, Tooltip("Quest state.")] private CampaignController campaign;
        [SerializeField, Tooltip("Camps (layer and depth objectives).")] private ExpeditionController expedition;
        [SerializeField, Tooltip("Marker fade speed (1/s)."), Range(1f, 30f)] private float fadeSpeed = 8f;
        [SerializeField, Tooltip("Dial letters kept upright while the dial turns.")] private RectTransform[] uprights;
        private InputAction toggle;
        private GameEvents events;
        private bool showing, hasTarget, menus;
        private Vector3 target;
        private float nextRefresh, shownMeters = -1f;
        private int shownBand = -2;

        /// <summary>Whether the objective marker is switched on.</summary>
        public bool Showing => showing;
        /// <summary>Whether an objective position is currently resolved.</summary>
        public bool HasTarget => hasTarget;
        /// <summary>Resolved objective position (valid when <see cref="HasTarget"/>).</summary>
        public Vector3 Target => target;

        /// <summary>Wires the generated compass; called by BatchSceneBuilder.</summary>
        public void Configure(GameBalanceSO tuning, Transform camera, Transform player, RectTransform rotatingDial, RectTransform pivot, CanvasGroup marker,
            TMP_Text readout, CampaignController quests, ExpeditionController camps)
        { balance = tuning; view = camera; explorer = player; dial = rotatingDial; markerPivot = pivot; markerGroup = marker; distance = readout; campaign = quests; expedition = camps; }

        /// <summary>Dial children (cardinal letters) that stay upright while the dial turns.</summary>
        public void ConfigureUprights(RectTransform[] letters) => uprights = letters;

        /// <summary>Switches the objective diamond on (a quest was just chosen to follow).</summary>
        public void ShowMarker() { showing = true; nextRefresh = 0f; Refresh(); }

        /// <summary>Shows or hides the objective diamond (V).</summary>
        public void Toggle() { showing = !showing; nextRefresh = 0f; if (showing) Refresh(); }

        private void Awake()
        {
            toggle = new InputAction("ObjectiveMarker", InputActionType.Button, "<Keyboard>/v");
            toggle.AddBinding("<Gamepad>/dpad/up");
            toggle.performed += OnToggle;
            if (markerGroup != null) markerGroup.alpha = 0f;
        }

        private void OnEnable()
        {
            toggle?.Enable();
            events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (events != null) { events.InputModeChanged += OnMenus; events.QuestsChanged += OnQuests; }
        }

        private void OnDisable()
        {
            toggle?.Disable();
            if (events != null) { events.InputModeChanged -= OnMenus; events.QuestsChanged -= OnQuests; }
        }

        private void OnDestroy() => toggle?.Dispose();
        private void OnMenus(bool value) => menus = value;
        private void OnQuests() => nextRefresh = 0f;
        private void OnToggle(InputAction.CallbackContext context) { if (!menus) Toggle(); }

        private void LateUpdate()
        {
            if (view == null || explorer == null || dial == null) return;
            float yaw = view.eulerAngles.y;
            dial.localRotation = Quaternion.Euler(0f, 0f, yaw); // north (+Z) sits at the top when looking north
            if (uprights != null)
            {
                Quaternion upright = Quaternion.Euler(0f, 0f, -yaw);
                for (int i = 0; i < uprights.Length; i++) if (uprights[i] != null) uprights[i].localRotation = upright;
            }
            float focus = showing && !menus ? balance.CompassFocusScale : 1f, scale = transform.localScale.x; // the compass grows while it points at the objective
            if (!Mathf.Approximately(scale, focus)) { scale = Mathf.MoveTowards(scale, focus, Time.unscaledDeltaTime * balance.CompassFocusSpeed * Mathf.Max(0.1f, balance.CompassFocusScale - 1f)); transform.localScale = new Vector3(scale, scale, 1f); }
            if (showing && Time.unscaledTime >= nextRefresh) Refresh();
            bool visible = showing && hasTarget;
            if (markerGroup != null) markerGroup.alpha = Mathf.MoveTowards(markerGroup.alpha, visible ? 1f : 0f, Time.unscaledDeltaTime * fadeSpeed);
            if (!visible) { SetDistance(-1f, 0); return; }
            Vector3 delta = target - explorer.position;
            float bearing = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            markerPivot.localRotation = Quaternion.Euler(0f, 0f, yaw - bearing);
            float flat = new Vector2(delta.x, delta.z).magnitude;
            int band = delta.y > balance.CompassArriveDistance * 2f ? 1 : delta.y < -balance.CompassArriveDistance * 2f ? -1 : 0;
            SetDistance(flat, band);
        }

        private void SetDistance(float meters, int band)
        {
            if (distance == null) return;
            if (meters < 0f) { if (shownMeters >= 0f || shownBand != -2) { distance.SetText(string.Empty); shownMeters = -1f; shownBand = -2; } return; }
            float rounded = Mathf.Round(meters);
            if (Mathf.Approximately(rounded, shownMeters) && band == shownBand) return;
            shownMeters = rounded; shownBand = band;
            distance.SetText(Loc.Get(band > 0 ? "compass.distance_up" : band < 0 ? "compass.distance_down" : "compass.distance"), rounded);
        }

        /// <summary>Resolves the tracked objective's position now.</summary>
        public void Refresh()
        {
            nextRefresh = Time.unscaledTime + (balance != null ? balance.CompassRefreshSeconds : 0.3f);
            hasTarget = explorer != null && campaign != null && Resolve(explorer.position, out target);
        }

        private bool Resolve(Vector3 from, out Vector3 position)
        {
            position = default;
            int index = campaign.TrackedQuest();
            if (index < 0) return campaign.HasElderBusiness && ObjectiveTargets.TryNearest(ElderId, from, out position);
            QuestSO quest = campaign.GetQuest(index);
            if (campaign.GetStatus(index) == QuestStatus.ReadyToTurnIn) return ObjectiveTargets.TryNearest(ElderId, from, out position);
            string id = quest.TargetId;
            switch (quest.Objective)
            {
                case QuestObjective.ReturnToHub: return ObjectiveTargets.TryNearest(ElderId, from, out position) || CampAt(0, out position);
                case QuestObjective.SellRelics:
                case QuestObjective.EarnCoins: return ObjectiveTargets.TryNearest(MerchantId, from, out position);
                case QuestObjective.CraftItem: return ObjectiveTargets.TryNearest(IsGarment(id) ? TailorId : SmithId, from, out position);
                case QuestObjective.FoundCamp: return CampById(id, out position) || CampAt(quest.Layer, out position);
                case QuestObjective.ReachDepth: return CampNearDepth(-quest.Amount, out position);
                default:
                    // the nearest node, tree or creature of that kind; for items, also the nearest creature that drops them
                    if (!string.IsNullOrEmpty(id) && (ObjectiveTargets.TryNearest(id, from, out position) || ObjectiveTargets.TryNearestYield(id, from, out position))) return true;
                    return CampAt(quest.Layer, out position); // not loaded yet: head for that layer's camp
            }
        }

        private static bool IsGarment(string id)
            => !string.IsNullOrEmpty(id) && (id.EndsWith("_torso") || id.EndsWith("_head") || id.EndsWith("_legs") || id.EndsWith("_boots") || id.EndsWith("_gloves"));

        private bool CampAt(int index, out Vector3 position)
        {
            CampDefinitionSO camp = expedition != null ? expedition.GetCamp(index) : null;
            position = camp != null ? camp.Position : default;
            return camp != null;
        }

        private bool CampById(string id, out Vector3 position)
        {
            position = default;
            if (expedition == null || string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < expedition.CampCount; i++)
            {
                CampDefinitionSO camp = expedition.GetCamp(i);
                if (camp != null && camp.CampId == id) { position = camp.Position; return true; }
            }
            return false;
        }

        private bool CampNearDepth(float y, out Vector3 position)
        {
            position = default; float best = float.PositiveInfinity;
            if (expedition == null) return false;
            for (int i = 1; i < expedition.CampCount; i++)
            {
                CampDefinitionSO camp = expedition.GetCamp(i);
                if (camp == null) continue;
                float d = Mathf.Abs(camp.Position.y - y);
                if (d < best) { best = d; position = camp.Position; }
            }
            return best < float.PositiveInfinity;
        }
    }
}
