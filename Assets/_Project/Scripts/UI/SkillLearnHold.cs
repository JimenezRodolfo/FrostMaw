using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>The skill screen's Learn button: holding it learns the inspected node (a click alone never spends).</summary>
    public sealed class SkillLearnHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Owning skill screen.")] private SkillTreeUI owner;
        [SerializeField, Tooltip("Hold progress fill.")] private Image fill;
        /// <summary>Wires the button; called by BatchSceneBuilder.</summary>
        public void Configure(SkillTreeUI screen, Image progress) { owner = screen; fill = progress; if (fill != null) fill.fillAmount = 0f; }
        /// <summary>Shows hold progress (0-1).</summary>
        public void SetHold(float progress) { if (fill != null && fill.fillAmount != progress) fill.fillAmount = progress; }
        /// <summary>Starts holding the inspected node.</summary>
        public void OnPointerDown(PointerEventData eventData) { if (eventData.button == PointerEventData.InputButton.Left && owner != null) owner.BeginHold(owner.SelectedIndex); }
        /// <summary>Ends the hold.</summary>
        public void OnPointerUp(PointerEventData eventData) { if (owner != null) owner.EndHold(); }
        /// <summary>Leaving the button cancels the hold.</summary>
        public void OnPointerExit(PointerEventData eventData) { if (owner != null) owner.EndHold(); }
    }
}
