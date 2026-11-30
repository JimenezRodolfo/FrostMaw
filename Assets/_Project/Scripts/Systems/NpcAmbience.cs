using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Hub trader presence: desynchronised work loop, head turns toward a nearby explorer (after the animator,
    /// clamped and smoothed) and optional work effects fired by animation events (smith: sparks + anvil clang).</summary>
    public sealed class NpcAmbience : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Loop animator on this model.")] private Animator animator;
        [SerializeField, Tooltip("Head bone turned toward the explorer.")] private Transform head;
        [SerializeField, Tooltip("Explorer to acknowledge.")] private Transform player;
        [SerializeField, Tooltip("Sparks emitted on each hammer strike (optional).")] private ParticleSystem strikeSparks;
        [SerializeField, Tooltip("Positional work sound source (optional).")] private AudioSource voice;
        [SerializeField, Tooltip("Sound played on each strike (optional).")] private AudioClip strikeClip;
        [Header("Look at")]
        [SerializeField, Tooltip("Distance at which the trader looks at the explorer (m)."), Range(0f, 15f)] private float lookRadius = 4.5f;
        [SerializeField, Tooltip("Maximum head yaw toward the explorer (deg)."), Range(0f, 90f)] private float maxYaw = 55f;
        [SerializeField, Tooltip("Maximum head pitch toward the explorer (deg)."), Range(0f, 60f)] private float maxPitch = 20f;
        [SerializeField, Tooltip("Look blend sharpness (1/s)."), Range(0.5f, 20f)] private float lookSharpness = 4f;
        [SerializeField, Tooltip("Sparks per strike."), Range(0, 64)] private int sparksPerStrike = 12;
        private float lookWeight;
        private int strikes;

        /// <summary>Current look-at blend (0 working, 1 facing the explorer).</summary>
        public float LookWeight => lookWeight;
        /// <summary>Hammer strikes received from animation events since enable.</summary>
        public int Strikes => strikes;

        /// <summary>Wires the generated model; called by BatchSceneBuilder.</summary>
        public void Configure(Animator loop, Transform headBone, Transform explorer, ParticleSystem sparks, AudioSource source, AudioClip clang)
        { animator = loop; head = headBone; player = explorer; strikeSparks = sparks; voice = source; strikeClip = clang; }

        private void OnEnable()
        {
            strikes = 0;
            if (animator != null && animator.runtimeAnimatorController != null && animator.layerCount > 0)
                animator.Play(0, 0, Random.value); // traders never move in lockstep
        }

        /// <summary>Animation event from the smith loop at the hammer's contact frame.</summary>
        public void OnStrike()
        {
            strikes++;
            if (strikeSparks != null) strikeSparks.Emit(sparksPerStrike);
            if (voice != null && strikeClip != null) { voice.pitch = 1f + Random.Range(-0.06f, 0.06f); voice.PlayOneShot(strikeClip, 0.8f); }
        }

        private void LateUpdate()
        {
            if (head == null || player == null) return;
            Vector3 toPlayer = player.position + Vector3.up * 1.5f - head.position;
            bool near = toPlayer.sqrMagnitude <= lookRadius * lookRadius;
            lookWeight = Mathf.MoveTowards(lookWeight, near ? 1f : 0f, Time.deltaTime * lookSharpness * 0.5f);
            if (lookWeight <= 0f) return;
            Vector3 local = transform.InverseTransformDirection(toPlayer.normalized);
            float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -maxYaw, maxYaw);
            float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg, -maxPitch, maxPitch);
            float eased = lookWeight * lookWeight * (3f - 2f * lookWeight);
            Quaternion turn = Quaternion.AngleAxis(yaw * eased, transform.up) * Quaternion.AngleAxis(pitch * eased, transform.right);
            head.rotation = turn * head.rotation; // applied on top of the animated pose
        }
    }
}
