using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Juice for a struck target: damped wobble away from the hit and a white flash (MaterialPropertyBlock, no material copies).</summary>
    public sealed class TargetHitReaction : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Feel tunables.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Visual that wobbles (not the hitbox owner).")] private Transform visual;
        [SerializeField, Tooltip("Renderer that flashes.")] private Renderer body;
        [SerializeField, Tooltip("Hit radius used to match impacts to this target (m)."), Min(0.1f)] private float radius = 1.2f;
        private MaterialPropertyBlock block;
        private GameEvents events;
        private Color baseColor;
        private Quaternion rest;
        private Vector3 axis = Vector3.right;
        private float remaining, strength;

        /// <summary>Current reaction progress (1 just hit, 0 settled).</summary>
        public float Reaction => balance != null && balance.TargetReactSeconds > 0f ? remaining / balance.TargetReactSeconds : 0f;

        /// <summary>Wires the reacting visual; called by BatchSceneBuilder.</summary>
        public void Configure(GameBalanceSO tuning, Transform wobble, Renderer flash) { balance = tuning; visual = wobble; body = flash; }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            if (visual != null) rest = visual.localRotation;
            if (body != null && body.sharedMaterial != null && body.sharedMaterial.HasProperty(BaseColorId)) baseColor = body.sharedMaterial.GetColor(BaseColorId);
        }

        private void OnEnable()
        {
            events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (events != null) events.CombatImpacted += OnImpact;
        }

        private void OnDisable() { if (events != null) events.CombatImpacted -= OnImpact; remaining = 0f; Apply(0f); }

        private void OnImpact(CombatImpact impact)
        {
            if (impact.Surface != ImpactSurface.Target || visual == null) return;
            Vector3 offset = impact.Point - visual.position; offset.y = 0f;
            if (offset.sqrMagnitude > radius * radius) return;
            Vector3 push = -impact.Normal; push.y = 0f;
            if (push.sqrMagnitude < 1e-6f) push = -offset;
            if (push.sqrMagnitude < 1e-6f) push = Vector3.forward;
            axis = visual.parent != null ? visual.parent.InverseTransformDirection(Vector3.Cross(Vector3.up, push.normalized)) : Vector3.Cross(Vector3.up, push.normalized);
            strength = impact.Heavy ? 1.6f : 1f;
            remaining = balance.TargetReactSeconds;
        }

        private void Update()
        {
            if (remaining <= 0f) return;
            remaining = Mathf.Max(0f, remaining - Time.deltaTime);
            Apply(Reaction);
        }

        private void Apply(float t)
        {
            if (visual != null)
            {
                float elapsed = balance != null ? balance.TargetReactSeconds * (1f - t) : 0f;
                float angle = balance != null ? balance.TargetWobbleDegrees * strength * t * Mathf.Cos(elapsed * 28f) : 0f; // damped spring
                visual.localRotation = Quaternion.AngleAxis(angle, axis) * rest;
            }
            if (body == null || block == null) return;
            body.GetPropertyBlock(block);
            float flash = Mathf.Clamp01((t - 0.55f) / 0.45f); // white pop in the first ~half of the reaction
            block.SetColor(BaseColorId, Color.Lerp(baseColor, Color.white, flash));
            body.SetPropertyBlock(block);
        }
    }
}
