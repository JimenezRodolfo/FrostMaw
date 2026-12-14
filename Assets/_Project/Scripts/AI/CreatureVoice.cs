using Abyss.Core;
using UnityEngine;

namespace Abyss.AI
{
    /// <summary>3D creature calls: a cry when the creature attacks (with a cooldown) and occasional idle calls while alive,
    /// scaled by the Effects volume.</summary>
    [RequireComponent(typeof(AudioSource)), DisallowMultipleComponent]
    public sealed class CreatureVoice : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Creature that owns the voice.")] private WildlifeFSM creature;
        [SerializeField, Tooltip("Call clip.")] private AudioClip call;
        [Header("Tuning")]
        [SerializeField, Tooltip("Minimum seconds between two cries."), Range(0.5f, 20f)] private float cooldown = 4f;
        [SerializeField, Tooltip("Random idle call interval (s)."), Min(1f)] private Vector2 idleInterval = new Vector2(14f, 30f);
        [SerializeField, Tooltip("Base loudness."), Range(0f, 1f)] private float loudness = 0.9f;
        private AudioSource source;
        private IAudioVolumes volumes;
        private float nextAllowed, nextIdle;

        /// <summary>Wires the creature and its call.</summary>
        public void Configure(WildlifeFSM owner, AudioClip clip) { creature = owner; call = clip; }
        private void Awake() { source = GetComponent<AudioSource>(); }
        private void OnEnable() { if (creature != null) creature.Attacked += Cry; nextIdle = Time.time + Random.Range(idleInterval.x, idleInterval.y); }
        private void OnDisable() { if (creature != null) creature.Attacked -= Cry; }
        private void Update()
        {
            if (Time.time < nextIdle || creature == null || !creature.IsAlive) return;
            nextIdle = Time.time + Random.Range(idleInterval.x, idleInterval.y);
            Cry();
        }
        private void Cry()
        {
            if (call == null || Time.time < nextAllowed) return;
            if (volumes == null) GameBootstrap.Instance?.Services.TryGet(out volumes);
            nextAllowed = Time.time + cooldown;
            source.pitch = Random.Range(0.92f, 1.08f);
            source.PlayOneShot(call, loudness * (volumes != null ? volumes.EffectsVolume : 1f));
        }
    }
}
