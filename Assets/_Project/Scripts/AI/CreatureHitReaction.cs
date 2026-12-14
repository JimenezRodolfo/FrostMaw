using Abyss.Core;
using UnityEngine;
namespace Abyss.AI
{
    /// <summary>Combat readability on a creature: a white flash and a squash-and-stretch when it is hit, and a pulsing red
    /// tint plus a "!" over its head while it winds up a bite (step away or dodge). Material property blocks only, no allocations.</summary>
    public sealed class CreatureHitReaction : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Flash, squash and telegraph tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Creature brain.")] private WildlifeFSM wildlife;
        [SerializeField, Tooltip("Model container that squashes on hits.")] private Transform model;
        [SerializeField, Tooltip("Body renderers that flash.")] private Renderer[] renderers = new Renderer[0];
        [SerializeField, Tooltip("Wind-up warning over the head (billboard).")] private Transform warning;
        [SerializeField, Tooltip("Hit flash colour.")] private Color flashColor = Color.white;
        [SerializeField, Tooltip("Wind-up tint (multiplies the texture).")] private Color windupColor = new Color(1.9f, 0.5f, 0.42f, 1f);
        private MaterialPropertyBlock block;
        private Color[] baseColors;
        private Vector3 modelScale, warningScale;
        private float flash, punch, punchAmount;
        private bool tinted;
        private Camera view;

        /// <summary>Wires the generated creature; called by BatchSceneBuilder.</summary>
        public void Configure(GameBalanceSO tuning, WildlifeFSM brain, Transform body, Renderer[] skins, Transform alert)
        { balance = tuning; wildlife = brain; model = body; renderers = skins; warning = alert; }

        /// <summary>Whether the wind-up warning is showing (tests and validation).</summary>
        public bool WarningShown => warning != null && warning.gameObject.activeSelf;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                Material m = renderers[i] != null ? renderers[i].sharedMaterial : null;
                baseColors[i] = m != null && m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
            }
            if (model != null) modelScale = model.localScale;
            if (warning != null) { warningScale = warning.localScale; warning.gameObject.SetActive(false); }
        }

        private void OnEnable() { if (wildlife != null) wildlife.Damaged += OnDamaged; }

        private void OnDisable()
        {
            if (wildlife != null) wildlife.Damaged -= OnDamaged;
            flash = 0f; punch = 0f; Restore();
            if (model != null) model.localScale = modelScale;
            if (warning != null) warning.gameObject.SetActive(false);
        }

        private void OnDamaged(float amount, bool killed)
        {
            if (balance == null) return;
            flash = balance.HitFlashSeconds * (killed ? 1.6f : 1f);
            punch = 1f; punchAmount = balance.HitPunchScale * (killed ? 1.5f : 1f);
        }

        private void LateUpdate()
        {
            if (balance == null || wildlife == null) return;
            float dt = Time.unscaledDeltaTime; // reads through the hit-stop freeze
            bool alive = wildlife.IsAlive, winding = alive && wildlife.IsWindingUp;
            // ---- squash and stretch
            if (model != null)
            {
                if (punch > 0f && alive)
                {
                    punch = Mathf.Max(0f, punch - dt / Mathf.Max(0.05f, balance.HitPunchSeconds));
                    float wave = Mathf.Cos((1f - punch) * Mathf.PI * 2.5f) * punch * punch * punchAmount;
                    model.localScale = new Vector3(modelScale.x * (1f + wave), modelScale.y * (1f - wave), modelScale.z * (1f + wave));
                }
                else if (model.localScale != modelScale) { punch = 0f; model.localScale = modelScale; }
            }
            // ---- flash / wind-up tint
            if (flash > 0f) flash = Mathf.Max(0f, flash - dt);
            if (flash > 0f)
            {
                float k = Mathf.Clamp01(flash / Mathf.Max(0.01f, balance.HitFlashSeconds));
                Tint(Color.Lerp(Color.white, flashColor * balance.HitFlashStrength, k));
            }
            else if (winding)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 22f);
                Tint(Color.Lerp(Color.white, windupColor, 0.45f + 0.55f * pulse));
            }
            else Restore();
            // ---- the "!" warning
            if (warning != null)
            {
                if (warning.gameObject.activeSelf != winding) warning.gameObject.SetActive(winding);
                if (winding)
                {
                    if (view == null) view = Camera.main;
                    if (view != null) warning.rotation = Quaternion.LookRotation(warning.position - view.transform.position, Vector3.up);
                    float progress = wildlife.WindupProgress;
                    float pop = 1f + 0.35f * Mathf.Sin(Mathf.Clamp01(progress * 3f) * Mathf.PI) + 0.25f * progress;
                    warning.localScale = warningScale * pop;
                }
            }
        }

        private void Tint(Color multiplier)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                block.SetColor(BaseColorId, baseColors[i] * multiplier);
                renderers[i].SetPropertyBlock(block);
            }
            tinted = true;
        }

        private void Restore()
        {
            if (!tinted) return;
            tinted = false;
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].SetPropertyBlock(null);
        }
    }
}
