using System;
using TMPro;
using UnityEngine;

namespace Abyss.UI
{
    /// <summary>Shared Neo-Cartoon palette, typography, spacing and animation timings.</summary>
    [CreateAssetMenu(menuName = "Abyss/UI Theme", fileName = "UITheme")]
    public sealed class UIThemeSO : ScriptableObject
    {
        [Header("Palette")]
        [SerializeField, Tooltip("Panel background.")] private Color panel = new Color(0.08f, 0.12f, 0.18f, 0.96f);
        [SerializeField, Tooltip("Primary readable text.")] private Color text = Color.white;
        [SerializeField, Tooltip("Primary interactive accent.")] private Color accent = new Color(0.25f, 0.8f, 0.95f);
        [SerializeField, Tooltip("Low-value warning.")] private Color warning = new Color(1f, 0.35f, 0.25f);
        [SerializeField, Tooltip("Damage trail.")] private Color trail = new Color(1f, 0.8f, 0.25f);
        [SerializeField, Tooltip("Thick outline and hard shadow.")] private Color outline = Color.black;
        [SerializeField, Tooltip("Layer-specific accents.")] private Color[] layerAccents =
        { new Color(0.6f, 0.8f, 1f), new Color(0.3f, 0.7f, 1f), new Color(0.3f, 0.8f, 0.5f),
          new Color(1f, 0.5f, 0.2f), new Color(0.7f, 0.4f, 1f), new Color(0.9f, 0.7f, 0.8f), new Color(0.7f, 0.9f, 0.9f) };
        [Header("Typography and Sprites")]
        [SerializeField, Tooltip("Shared TMP font asset.")] private TMP_FontAsset font;
        [SerializeField, Tooltip("Optional sliced panel sprite.")] private Sprite panelSprite;
        [SerializeField, Tooltip("Optional icon frame sprite.")] private Sprite iconFrame;
        [SerializeField, Tooltip("Base font size."), Range(12f, 64f)] private float textSize = 24f;
        [SerializeField, Tooltip("Layout spacing."), Range(0f, 64f)] private float spacing = 12f;
        [SerializeField, Tooltip("Outline width."), Range(0f, 12f)] private float outlineWidth = 3f;
        [Header("Glass")]
        [SerializeField, Tooltip("Frosted glass for panels.")] private Material glassMaterial;
        [SerializeField, Tooltip("Lighter frosted glass for full-screen veils.")] private Material veilMaterial;
        [SerializeField, Tooltip("Tint of slots, cards and buttons inside a panel.")] private Color cell = new Color(0.24f, 0.31f, 0.4f, 0.5f);
        [SerializeField, Tooltip("Tint of full-screen veils.")] private Color veil = new Color(0.03f, 0.05f, 0.09f, 0.22f);
        [SerializeField, Tooltip("Secondary, quieter text.")] private Color mutedText = new Color(0.78f, 0.84f, 0.9f);
        [SerializeField, Tooltip("Shape of buttons and cells (null = the panel sprite).")] private Sprite cellSprite;
        [SerializeField, Tooltip("Round item slot.")] private Sprite slotSprite;
        [SerializeField, Tooltip("Headings and titles.")] private Color heading = new Color(1f, 0.72f, 0.22f);
        [SerializeField, Tooltip("Health bar.")] private Color healthBar = new Color(1f, 0.33f, 0.4f);
        [SerializeField, Tooltip("Stamina bar.")] private Color staminaBar = new Color(0.56f, 0.95f, 0.45f);
        [SerializeField, Tooltip("Hunger bar.")] private Color hungerBar = new Color(1f, 0.67f, 0.27f);
        [SerializeField, Tooltip("Thirst bar.")] private Color thirstBar = new Color(0.33f, 0.73f, 1f);
        [Header("Animation")]
        [SerializeField, Tooltip("Default UI transition duration."), Range(0.01f, 2f)] private float transition = 0.18f;
        [SerializeField, Tooltip("Stat fill interpolation speed."), Range(0.1f, 30f)] private float fillSpeed = 10f;
        [SerializeField, Tooltip("Damage trail hold time."), Range(0f, 3f)] private float trailDelay = 0.4f;
        [SerializeField, Tooltip("Low stat threshold."), Range(0f, 1f)] private float lowThreshold = 0.25f;
        [SerializeField, Tooltip("Pulse frequency in radians per second."), Range(0f, 20f)] private float pulseSpeed = 6f;
        [SerializeField, Tooltip("Minimum pulse opacity."), Range(0f, 1f)] private float pulseMinimum = 0.5f;
        [SerializeField, Tooltip("Default toast lifetime."), Range(0.1f, 20f)] private float toastDuration = 3f;
        /// <summary>Raised when the theme changes in the Inspector.</summary>
        public event Action Changed;
        /// <summary>Panel color.</summary>
        public Color Panel => panel;
        /// <summary>Text color.</summary>
        public Color Text => text;
        /// <summary>Accent color.</summary>
        public Color Accent => accent;
        /// <summary>Warning color.</summary>
        public Color Warning => warning;
        /// <summary>Trail color.</summary>
        public Color Trail => trail;
        /// <summary>Outline color.</summary>
        public Color Outline => outline;
        /// <summary>Shared font.</summary>
        public TMP_FontAsset Font => font;
        /// <summary>Sliced panel sprite.</summary>
        public Sprite PanelSprite => panelSprite;
        /// <summary>Icon frame sprite.</summary>
        public Sprite IconFrame => iconFrame;
        /// <summary>Base font size.</summary>
        public float TextSize => textSize;
        /// <summary>Layout spacing.</summary>
        public float Spacing => spacing;
        /// <summary>Outline width.</summary>
        public float OutlineWidth => outlineWidth;
        /// <summary>UI transition duration.</summary>
        public float Transition => transition;
        /// <summary>Stat fill interpolation speed.</summary>
        public float FillSpeed => fillSpeed;
        /// <summary>Trail hold time.</summary>
        public float TrailDelay => trailDelay;
        /// <summary>Low-value threshold.</summary>
        public float LowThreshold => lowThreshold;
        /// <summary>Pulse angular frequency.</summary>
        public float PulseSpeed => pulseSpeed;
        /// <summary>Minimum pulse alpha.</summary>
        public float PulseMinimum => pulseMinimum;
        /// <summary>Toast display duration.</summary>
        public float ToastDuration => toastDuration;
        /// <summary>Frosted glass material of panels.</summary>
        public Material GlassMaterial => glassMaterial;
        /// <summary>Frosted glass material of full-screen veils.</summary>
        public Material VeilMaterial => veilMaterial;
        /// <summary>Tint of slots, cards and buttons.</summary>
        public Color Cell => cell;
        /// <summary>Tint of full-screen veils.</summary>
        public Color Veil => veil;
        /// <summary>Secondary text colour.</summary>
        public Color MutedText => mutedText;
        /// <summary>Health bar colour.</summary>
        public Color HealthBar => healthBar;
        /// <summary>Stamina bar colour.</summary>
        public Color StaminaBar => staminaBar;
        /// <summary>Hunger bar colour.</summary>
        public Color HungerBar => hungerBar;
        /// <summary>Thirst bar colour.</summary>
        public Color ThirstBar => thirstBar;
        /// <summary>Shape of buttons and cells (falls back to the panel sprite).</summary>
        public Sprite CellSprite => cellSprite != null ? cellSprite : panelSprite;
        /// <summary>Round item slot shape.</summary>
        public Sprite SlotSprite => slotSprite != null ? slotSprite : CellSprite;
        /// <summary>Heading and title colour.</summary>
        public Color Heading => heading;

        /// <summary>The explorer's-journal look: torn weathered paper for panels, dark cells and round slots, warm ink colours.</summary>
        public void ConfigurePaper(Sprite paper, Sprite cellShape, Sprite slot, Color panelTint, Color cellTint, Color veilTint, Color headingColor, Color textColor, Color muted, Color accentColor)
        {
            panelSprite = paper; iconFrame = cellShape; cellSprite = cellShape; slotSprite = slot; panel = panelTint; cell = cellTint; veil = veilTint;
            heading = headingColor; text = textColor; mutedText = muted; accent = accentColor; outlineWidth = 0f; Changed?.Invoke();
        }
        /// <summary>Switches every panel to the frosted-glass look; called by the UI asset generator.</summary>
        public void ConfigureGlass(Material glass, Material fullScreen, Sprite rounded, Color panelTint, Color cellTint)
        { glassMaterial = glass; veilMaterial = fullScreen; panelSprite = rounded; iconFrame = rounded; panel = panelTint; cell = cellTint; outlineWidth = 0f; Changed?.Invoke(); }
        /// <summary>Returns an optional layer accent.</summary>
        public Color LayerAccent(int index) => index >= 0 && index < layerAccents.Length ? layerAccents[index] : accent;
        /// <summary>Assigns the generated default font without replacing other tuning.</summary>
        public void SetDefaultFont(TMP_FontAsset value) { if (font == null) font = value; }
        private void OnValidate() => Changed?.Invoke();
    }
}
