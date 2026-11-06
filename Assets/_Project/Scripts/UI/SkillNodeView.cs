using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Fixed graph button with hover and keyboard inspection routed to the skill screen; holding it learns the node.</summary>
    public sealed class SkillNodeView : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Owning view.")] private SkillTreeUI owner;
        [SerializeField, Tooltip("Stable branch/rank index.")] private int index;
        [SerializeField, Tooltip("Navigation button.")] private Button button;
        [SerializeField, Tooltip("Localized dynamic text.")] private TMP_Text label;
        [SerializeField, Tooltip("State-colored frame.")] private Image frame;
        [SerializeField, Tooltip("Hold progress fill.")] private Image hold;
        private float punch;
        /// <summary>Navigation target.</summary>
        public Button Button => button;
        /// <summary>Wires the hold progress fill.</summary>
        public void ConfigureHold(Image fill) { hold = fill; if (hold != null) hold.fillAmount = 0f; }
        /// <summary>Shows hold progress (0-1).</summary>
        public void SetHold(float progress) { if (hold != null && hold.fillAmount != progress) hold.fillAmount = progress; }
        /// <summary>Pops the tile when the node is learned.</summary>
        public void Punch() => punch = 1f;
        /// <summary>Starts a hold on this node.</summary>
        public void OnPointerDown(PointerEventData eventData) { if (eventData.button == PointerEventData.InputButton.Left) owner.BeginHold(index); }
        /// <summary>Ends the hold.</summary>
        public void OnPointerUp(PointerEventData eventData) => owner.EndHold();
        /// <summary>Leaving the tile cancels the hold.</summary>
        public void OnPointerExit(PointerEventData eventData) => owner.EndHold();
        private void Update()
        {
            if (punch <= 0f) return;
            punch = Mathf.Max(0f, punch - Time.unscaledDeltaTime * 3.5f);
            float s = 1f + 0.12f * Mathf.Sin(punch * Mathf.PI) * punch;
            transform.localScale = new Vector3(s, s, 1f);
        }
        /// <summary>Wires one graph slot.</summary>
        public void Configure(SkillTreeUI screen, int slot, Button control, TMP_Text text, Image background)
        { owner = screen; index = slot; button = control; label = text; frame = background; }
        private void OnEnable() => button.onClick.AddListener(Inspect);
        private void OnDisable() => button.onClick.RemoveListener(Inspect);
        private void Inspect() => owner.Inspect(index);
        /// <summary>Inspects a node when the pointer enters its tile.</summary>
        public void OnPointerEnter(PointerEventData eventData) => Inspect();
        /// <summary>Inspects a node when keyboard or gamepad focus changes.</summary>
        public void OnSelect(BaseEventData eventData) => Inspect();
        /// <summary>Refreshes label and state palette without rebuilding the graph.</summary>
        public void Set(string text, Color color, Color textColor)
        {
            label.text = text; label.color = textColor; frame.color = color;
            ColorBlock colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = Color.white; colors.selectedColor = Color.white; button.colors = colors;
        }
    }
}
