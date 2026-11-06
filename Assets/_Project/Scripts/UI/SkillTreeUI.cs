using Abyss.Core;
using Abyss.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Event-driven three-branch skill graph; unlock rules remain in SkillTreeManager. A node is learned by holding it
    /// (or Learn, or Submit on a selected node) until its bar fills: a click only inspects.</summary>
    public sealed class SkillTreeUI : UIScreen
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Progression gameplay owner.")] private SkillTreeManager skills;
        [SerializeField, Tooltip("Screen stack.")] private UIManager manager;
        [SerializeField, Tooltip("Shared state palette.")] private UIThemeSO theme;
        [SerializeField, Tooltip("Fifteen fixed graph tiles.")] private SkillNodeView[] nodes;
        [SerializeField, Tooltip("Twelve prerequisite connecting lines.")] private Image[] links;
        [SerializeField, Tooltip("Resonance and selected-node detail.")] private TMP_Text points, detail;
        [SerializeField, Tooltip("Learn selected node and close screen.")] private Button learn, close;
        [SerializeField, Tooltip("Full-screen raycast blocker behind the menu.")] private GameObject backdrop;
        [SerializeField, Tooltip("Hold-to-learn behaviour of the Learn button.")] private SkillLearnHold learnHold;
        private GameEvents events;
        private LocalizationService localization;
        private int selected;
        private bool accessible;
        private int holdIndex = -1;
        private float holdTime;
        private bool pointerHolding, latched;
        private InputAction submit;
        /// <summary>Wires the hold-to-learn button; called by BatchSceneBuilder.</summary>
        public void ConfigureHold(SkillLearnHold button) => learnHold = button;
        /// <summary>Node currently being held, or -1.</summary>
        public int HoldingIndex => holdIndex;
        /// <summary>Current graph inspection index.</summary>
        public int SelectedIndex => selected;
        /// <summary>Wires all generated presentation references.</summary>
        public void ConfigureSkills(SkillTreeManager progression, UIManager stack, UIThemeSO palette, SkillNodeView[] tiles, Image[] edges,
            TMP_Text counter, TMP_Text description, Button unlock, Button exit, GameObject shade)
        { skills = progression; manager = stack; theme = palette; nodes = tiles; links = edges; points = counter; detail = description; learn = unlock; close = exit; backdrop = shade; }
        private void Awake() => events = GameBootstrap.Instance.Events;
        private void OnEnable()
        {
            events.SkillShrineOpened += Open; events.SkillsChanged += Refresh; events.EconomyChanged += Refresh; events.PlayerDied += Close;
            theme.Changed += Refresh;
            if (GameBootstrap.Instance.Services.TryGet(out localization)) localization.Changed += Refresh;
            close.onClick.AddListener(Close);
        }
        private void OnDisable()
        {
            if (events == null) return;
            events.SkillShrineOpened -= Open; events.SkillsChanged -= Refresh; events.EconomyChanged -= Refresh; events.PlayerDied -= Close;
            theme.Changed -= Refresh; if (localization != null) localization.Changed -= Refresh;
            close.onClick.RemoveListener(Close);
        }
        private void Open() { if (manager.CanOpenGameplayMenus && skills.CanAccess()) { manager.Push(this); Refresh(); } }
        protected override void OnOpen()
        {
            backdrop.SetActive(true); holdIndex = -1; holdTime = 0f; pointerHolding = false; latched = false;
            InputSystemUIInputModule module = EventSystem.current != null ? EventSystem.current.currentInputModule as InputSystemUIInputModule : null;
            submit = module != null && module.submit != null ? module.submit.action : null;
            latched = submit != null && submit.IsPressed(); // the button that opened the shrine must be released before it can learn
            Refresh();
        }
        protected override void OnClose() { if (backdrop != null) backdrop.SetActive(false); }
        private void Close() { if (IsOpen) manager.Pop(); }
        private void LateUpdate()
        {
            if (!IsOpen) return;
            bool now = skills.CanAccess(); if (now != accessible) { accessible = now; learn.interactable = now && skills.GetState(selected) == SkillNodeState.Available; }
        }
        /// <summary>Inspects a hovered or selected graph tile without spending any points.</summary>
        public void Inspect(int index)
        { if ((uint)index >= nodes.Length) return; selected = index; if (IsOpen) RefreshDetail(); }
        /// <summary>Starts holding a node (pointer down on the node or on Learn).</summary>
        public void BeginHold(int index)
        {
            if ((uint)index >= nodes.Length || latched) return;
            Inspect(index); if (holdIndex != index) holdTime = 0f;
            holdIndex = index; pointerHolding = true;
        }
        /// <summary>Releases the pointer hold.</summary>
        public void EndHold() { pointerHolding = false; }
        private bool CanLearn(int index) => (uint)index < nodes.Length && skills.CanAccess() && skills.GetState(index) == SkillNodeState.Available;
        private int SelectedTarget()
        {
            GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (current == null) return -1;
            if (current == learn.gameObject) return selected;
            for (int i = 0; i < nodes.Length; i++) if (nodes[i].Button.gameObject == current) return i;
            return -1;
        }
        private void Update()
        {
            if (!IsOpen) return;
            bool submitHeld = submit != null && submit.IsPressed();
            if (!submitHeld && !pointerHolding) latched = false; // a learned node needs a fresh press for the next one
            if (submitHeld && !pointerHolding && !latched)
            {
                int target = SelectedTarget();
                if (target >= 0 && target != holdIndex) { holdIndex = target; holdTime = 0f; Inspect(target); }
            }
            bool holding = holdIndex >= 0 && !latched && (pointerHolding || submitHeld);
            float seconds = GameBootstrap.Instance != null ? GameBootstrap.Instance.Balance.SkillHoldSeconds : 0.75f;
            if (holding && CanLearn(holdIndex))
            {
                holdTime += Time.unscaledDeltaTime;
                if (holdTime >= seconds) { int index = holdIndex; latched = true; holdTime = 0f; Learn(index); }
            }
            else holdTime = Mathf.Max(0f, holdTime - Time.unscaledDeltaTime * 3f); // released early: the bar drains
            float progress = Mathf.Clamp01(holdTime / Mathf.Max(0.05f, seconds));
            for (int i = 0; i < nodes.Length; i++) nodes[i].SetHold(i == holdIndex ? progress : 0f);
            if (learnHold != null) learnHold.SetHold(holdIndex == selected ? progress : 0f);
            if (holdTime <= 0f && !holding) holdIndex = -1;
        }
        private void Learn(int index)
        {
            if (skills.TryUnlock(index)) nodes[index].Punch();
            Refresh();
        }
        private void Refresh()
        {
            if (!IsOpen) return;
            accessible = skills.CanAccess(); points.text = string.Format(Loc.Get("skill.points"), skills.ResonancePoints);
            for (int i = 0; i < nodes.Length; i++)
            {
                SkillNodeSO node = skills.GetNode(i); SkillNodeState state = skills.GetState(i);
                Color color = state == SkillNodeState.Unlocked ? theme.Trail : state == SkillNodeState.Available ? theme.Accent : theme.Panel;
                nodes[i].Set(string.Format(Loc.Get("skill.node"), Loc.Get(node.NameKey), string.Format(Loc.Get("skill.cost"), node.Cost), Loc.Get(StateKey(state))), color, state == SkillNodeState.Locked ? theme.Text : theme.Panel);
                if (i % 5 != 0) links[i / 5 * 4 + i % 5 - 1].color = skills.IsUnlocked(i - 1) ? theme.Trail : theme.Outline;
            }
            RefreshDetail();
        }
        private void RefreshDetail()
        {
            SkillNodeSO node = skills.GetNode(selected);
            detail.text = string.Format(Loc.Get("skill.detail"), Loc.Get(node.NameKey), Loc.Get(node.DescriptionKey), string.Format(Loc.Get("skill.cost"), node.Cost), Loc.Get(StateKey(skills.GetState(selected))));
            learn.interactable = skills.CanAccess() && skills.GetState(selected) == SkillNodeState.Available;
        }
        private static string StateKey(SkillNodeState state) => state == SkillNodeState.Unlocked ? "skill.state.2" : state == SkillNodeState.Available ? "skill.state.1" : "skill.state.0";
    }
}
