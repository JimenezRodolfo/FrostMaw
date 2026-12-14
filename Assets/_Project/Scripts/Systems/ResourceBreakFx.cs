using Abyss.Core;
using UnityEngine;

namespace Abyss.Systems
{
    /// <summary>One shared particle system that bursts rock shards, wood chips or leaves where a resource breaks or an
    /// axe bites. Event-driven, no per-frame work.</summary>
    public sealed class ResourceBreakFx : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Shared burst particle system (world space, not looping).")] private ParticleSystem burst;
        [SerializeField, Tooltip("Colours: rock, wood, plant.")] private Color[] colors = { new Color(0.55f, 0.55f, 0.6f), new Color(0.55f, 0.38f, 0.2f), new Color(0.35f, 0.6f, 0.3f) };
        [SerializeField, Tooltip("Particles per break."), Range(1, 200)] private int breakCount = 40;
        [SerializeField, Tooltip("Particles per axe bite."), Range(1, 60)] private int chopCount = 10;
        [SerializeField, Tooltip("Burst speed range (m/s).")] private Vector2 speed = new Vector2(2f, 6f);
        private GameEvents events;

        /// <summary>Wires the generated burst system; called by BatchSceneBuilder.</summary>
        public void Configure(ParticleSystem system, Color rock, Color wood, Color plant) { burst = system; colors = new[] { rock, wood, plant }; }

        private void OnEnable()
        {
            events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (events == null) return;
            events.ResourceBroken += OnBroken; events.TreeChopped += OnChopped;
        }

        private void OnDisable() { if (events != null) { events.ResourceBroken -= OnBroken; events.TreeChopped -= OnChopped; } }

        private void OnBroken(Vector3 position, ResourceBreakKind kind) => Emit(position, (int)kind, breakCount, 1f);
        private void OnChopped(Vector3 position) => Emit(position, (int)ResourceBreakKind.Wood, chopCount, 0.6f);

        private void Emit(Vector3 position, int kind, int count, float force)
        {
            if (burst == null) return;
            Color c = colors != null && kind < colors.Length ? colors[kind] : Color.white;
            ParticleSystem.EmitParams p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                p.position = position + Random.insideUnitSphere * 0.3f;
                Vector3 dir = Random.insideUnitSphere; dir.y = Mathf.Abs(dir.y) + 0.4f;
                p.velocity = dir.normalized * Random.Range(speed.x, speed.y) * force;
                p.startColor = Color.Lerp(c, c * 0.6f, Random.value);
                p.startSize = Random.Range(0.06f, 0.18f) * (force + 0.4f);
                p.startLifetime = Random.Range(0.6f, 1.2f);
                p.rotation3D = Random.insideUnitSphere * 180f;
                burst.Emit(p, 1);
            }
        }
    }
}
