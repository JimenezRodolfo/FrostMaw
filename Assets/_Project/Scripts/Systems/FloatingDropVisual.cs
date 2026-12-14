using Abyss.Core;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>Spinning, bobbing 2D item sprite over a floating drop with a rarity-coloured pulsing glow.
    /// Mirrors the node's visibility (the node toggles the sprite renderer). Zero allocations.</summary>
    public sealed class FloatingDropVisual : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Spin, bob and glow tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Item sprite quad (the node's visual).")] private Renderer sprite;
        [SerializeField, Tooltip("Spinning pivot holding the sprite.")] private Transform spinner;
        [SerializeField, Tooltip("Camera-facing glow quad.")] private Renderer glow;
        [SerializeField, Tooltip("Glow colour of this drop's rarity.")] private Color glowColor = Color.white;
        private MaterialPropertyBlock block;
        private float phase;
        private Camera view;

        /// <summary>Wires the generated drop; called by BatchSceneBuilder.</summary>
        public void Configure(GameBalanceSO tuning, Renderer itemSprite, Transform pivot, Renderer halo, Color tint)
        { balance = tuning; sprite = itemSprite; spinner = pivot; glow = halo; glowColor = tint; }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            phase = (transform.position.x * 0.37f + transform.position.z * 0.61f) % 6.2831f; // drops never bob in unison
        }

        private void LateUpdate()
        {
            if (balance == null || sprite == null || spinner == null) return;
            bool shown = sprite.enabled;
            if (glow != null && glow.enabled != shown) glow.enabled = shown;
            if (!shown) return;
            float t = Time.time;
            spinner.localPosition = Vector3.up * (balance.DropHoverHeight + Mathf.Sin((t * balance.DropBobSpeed * 6.2831f) + phase) * balance.DropBobHeight);
            spinner.localRotation = Quaternion.Euler(0f, t * balance.DropSpinSpeed + phase * 57.3f, 0f);
            if (glow == null) return;
            if (view == null) view = Camera.main;
            Transform halo = glow.transform;
            halo.position = spinner.position;
            if (view != null) halo.rotation = view.transform.rotation;
            float pulse = 0.75f + 0.25f * Mathf.Sin(t * balance.DropGlowPulse * 6.2831f + phase);
            halo.localScale = Vector3.one * (0.9f + 0.15f * pulse);
            Color c = glowColor; c.a *= pulse;
            block.SetColor(ColorId, c); glow.SetPropertyBlock(block);
        }
    }
}
