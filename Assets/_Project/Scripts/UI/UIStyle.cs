using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.UI
{
    /// <summary>Applies shared theme changes to generated graphics.</summary>
    public sealed class UIStyle : MonoBehaviour
    {
        /// <summary>Available palette roles.</summary>
        public enum Role { Panel, Text, Accent, Warning, Trail, Outline, Cell, Veil, Slot, Icon }
        [Header("Style")]
        [SerializeField, Tooltip("Shared theme.")] private UIThemeSO theme;
        [SerializeField, Tooltip("Palette role.")] private Role role;
        [SerializeField, Tooltip("Generated graphic.")] private Graphic graphic;
        [SerializeField, Tooltip("Optional hard outline.")] private Outline border;
        /// <summary>Sets generated style dependencies.</summary>
        public void Configure(UIThemeSO source, Role value, Graphic target, Outline edge = null)
        { theme = source; role = value; graphic = target; border = edge; Apply(); }
        private void OnEnable() { if (theme != null) theme.Changed += Apply; Apply(); }
        /// <summary>Palette role of this graphic.</summary>
        public Role StyleRole => role;
        /// <summary>Switches to another theme (menus use the journal theme, the HUD keeps its own); editor builders.</summary>
        public void Retheme(UIThemeSO value)
        {
            if (isActiveAndEnabled && theme != null) theme.Changed -= Apply;
            theme = value;
            if (isActiveAndEnabled && theme != null) theme.Changed += Apply;
        }
        private void OnDisable() { if (theme != null) theme.Changed -= Apply; }
        /// <summary>Restyles this graphic from its shared theme.</summary>
        public void Apply()
        {
            if (theme == null || graphic == null) return;
            switch (role)
            {
                case Role.Panel: graphic.color = theme.Panel; break;
                case Role.Text: graphic.color = theme.Text; break;
                case Role.Accent: graphic.color = theme.Accent; break;
                case Role.Warning: graphic.color = theme.Warning; break;
                case Role.Trail: graphic.color = theme.Trail; break;
                case Role.Outline: graphic.color = theme.Outline; break;
                case Role.Cell: graphic.color = theme.Cell; break;
                case Role.Veil: graphic.color = theme.Veil; break;
                case Role.Slot: graphic.color = theme.Cell; break;
                case Role.Icon: graphic.color = Color.white; break; // item art keeps its own colours on any page
            }
            if (graphic.TryGetComponent(out Selectable selectable))
            {
                ColorBlock colors = selectable.colors;
                colors.highlightedColor = theme.Accent; colors.selectedColor = theme.Accent;
                colors.pressedColor = theme.Trail; colors.disabledColor = new Color(theme.Panel.r * 0.72f, theme.Panel.g * 0.7f, theme.Panel.b * 0.66f, theme.Panel.a); // dimmed, never see-through
                selectable.colors = colors;
            }
            if (graphic is TMP_Text label) { label.font = theme.Font; label.fontSize = theme.TextSize; }
            if ((role == Role.Panel || role == Role.Cell || role == Role.Veil || role == Role.Slot) && graphic is Image image)
            {
                if (role == Role.Slot) { if (theme.SlotSprite != null) { image.sprite = theme.SlotSprite; image.type = Image.Type.Simple; image.preserveAspect = true; } }
                else if (role == Role.Cell || role == Role.Veil) { if (theme.CellSprite != null) { image.sprite = theme.CellSprite; image.type = Image.Type.Sliced; } }
                else if (theme.PanelSprite != null) { image.sprite = theme.PanelSprite; image.type = Image.Type.Sliced; }
                image.material = role == Role.Veil ? theme.VeilMaterial : theme.GlassMaterial; // null (opaque paper themes) restores the default UI material
            }
            if (border != null) { border.enabled = theme.OutlineWidth > 0f; border.effectColor = theme.Outline; border.effectDistance = new Vector2(theme.OutlineWidth, -theme.OutlineWidth); }
        }
    }
}

