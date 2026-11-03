using Abyss.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.UI
{
    /// <summary>Generated cartoon portrait with a code-native fallback and unscaled typewriter with expression switching and skip.</summary>
    public sealed class PortraitDialogueController : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Dialogue reveal tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Localized dialogue body.")] private TMP_Text body;
        [SerializeField, Tooltip("Prebuilt portrait face, hood and mouth.")] private Image face, hood, mouth;
        [SerializeField, Tooltip("Shared cartoon palette.")] private UIThemeSO theme;
        [SerializeField, Tooltip("Reveal/advance button.")] private Button advance;
        [SerializeField, Tooltip("Generated expression library; absent in legacy scenes.")] private PortraitLibrarySO portraits;
        [SerializeField, Tooltip("Untinted generated portrait surface.")] private Image portraitImage;
        private int identity;
        private string introKey, detailKey;
        private float revealed;
        private int length;
        private bool detail;
        /// <summary>Whether all characters in the current line are visible.</summary>
        public bool IsComplete => body.maxVisibleCharacters >= length;
        /// <summary>Current expression index: neutral or speaking.</summary>
        public int Expression { get; private set; }
        /// <summary>Wires a fixed portrait and typewriter without allocating during Update.</summary>
        public void Configure(GameBalanceSO tuning, TMP_Text text, Image skin, Image clothing, Image lips, UIThemeSO palette, Button skip)
        { balance = tuning; body = text; face = skin; hood = clothing; mouth = lips; theme = palette; advance = skip; }
        /// <summary>Displayed generated sprite, or null when a legacy placeholder is active.</summary>
        public Sprite CurrentPortrait => portraitImage != null && portraitImage.enabled ? portraitImage.sprite : null;
        /// <summary>Wires generated art while retaining the existing typewriter and input behavior.</summary>
        public void ConfigurePortraits(PortraitLibrarySO library, Image image)
        { portraits = library; portraitImage = image; ApplyPortrait(); }
        private void ApplyPortrait()
        {
            Sprite sprite = portraits != null ? portraits.Get(identity, Expression) : null;
            bool generated = sprite != null && portraitImage != null;
            if (portraitImage != null) { portraitImage.enabled = generated; portraitImage.sprite = sprite; portraitImage.color = Color.white; }
            if (hood != null) hood.gameObject.SetActive(!generated);
            if (face != null) face.gameObject.SetActive(!generated);
        }
        private void OnEnable() => advance.onClick.AddListener(Advance);
        private void OnDisable() => advance.onClick.RemoveListener(Advance);
        /// <summary>Starts an NPC's localized greeting and second contextual line.</summary>
        public void Begin(string greeting, string followup, int identity)
        { this.identity = identity; introKey = greeting; detailKey = followup; detail = false; hood.color = theme.LayerAccent(identity % 7); face.color = theme.Trail; SetLine(introKey); }
        private void SetLine(string key)
        { body.text = Loc.Get(key); body.ForceMeshUpdate(); length = body.textInfo.characterCount; revealed = 0f; body.maxVisibleCharacters = 0; SetExpression(0); }
        /// <summary>Rebuilds the current localized line when language changes.</summary>
        public void RefreshLanguage() { if (!string.IsNullOrEmpty(introKey)) SetLine(detail ? detailKey : introKey); }
        /// <summary>Reveals the current line immediately or advances to the contextual expression.</summary>
        public void Advance()
        { if (!IsComplete) { revealed = length; body.maxVisibleCharacters = length; SetExpression(0); } else { detail = !detail; SetLine(detail ? detailKey : introKey); SetExpression(detail ? 1 : 0); } }
        /// <summary>Changes the prebuilt mouth shape without instantiating portrait objects.</summary>
        public void SetExpression(int expression)
        { Expression = expression == 0 ? 0 : 1; RectTransform rect = mouth.rectTransform; Vector2 size = rect.sizeDelta; size.y = Expression == 0 ? 4f : 13f; rect.sizeDelta = size; ApplyPortrait(); }
        private void Update()
        {
            if (IsComplete) return;
            revealed += balance.DialogueCharactersPerSecond * Time.unscaledDeltaTime; body.maxVisibleCharacters = Mathf.Min(length, Mathf.FloorToInt(revealed));
            int expression = IsComplete ? 0 : (Mathf.FloorToInt(revealed) & 1); if (expression != Expression) SetExpression(expression);
        }
    }
}
