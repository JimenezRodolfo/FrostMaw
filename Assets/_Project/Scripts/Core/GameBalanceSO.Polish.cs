using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Polish - skill tree")]
        [SerializeField, Tooltip("Seconds a skill node (or Learn) must be held to learn it."), Range(0.2f, 3f)] private float skillHoldSeconds = 0.75f;
        [Header("Polish - wildlife strikes")]
        [SerializeField, Tooltip("Wind-up before a ground creature's bite lands; 0 = instant (s)."), Range(0f, 1.5f)] private float wildlifeWindupSeconds = 0.45f;
        [SerializeField, Tooltip("Reach multiplier at the end of the wind-up: step further away to dodge the bite."), Range(1f, 3f)] private float wildlifeStrikeReach = 1.35f;
        [SerializeField, Tooltip("Knockback speed of a creature hit by the explorer (m/s)."), Range(0f, 15f)] private float wildlifeKnockback = 4.5f;
        [SerializeField, Tooltip("Knockback speed of the killing blow (m/s)."), Range(0f, 20f)] private float wildlifeKillKnockback = 7.5f;
        [SerializeField, Tooltip("How fast knockback dies out (1/s)."), Range(1f, 30f)] private float wildlifeKnockbackDrag = 9f;
        [SerializeField, Tooltip("White flash on a hit creature (s)."), Range(0f, 0.5f)] private float hitFlashSeconds = 0.12f;
        [SerializeField, Tooltip("Brightness of the hit flash (colour multiplier)."), Range(1f, 6f)] private float hitFlashStrength = 2.6f;
        [SerializeField, Tooltip("Squash and stretch of a hit creature (fraction)."), Range(0f, 0.5f)] private float hitPunchScale = 0.14f;
        [SerializeField, Tooltip("Squash recovery time (s)."), Range(0.05f, 1f)] private float hitPunchSeconds = 0.22f;
        [Header("Polish - animation blends")]
        [SerializeField, Tooltip("Blend back from a one-shot (attack, landing, hit) into locomotion (s)."), Range(0f, 0.6f)] private float animationExitBlend = 0.24f;
        [SerializeField, Tooltip("The return blend starts this long before the one-shot ends, so the clip tail overlaps it (s)."), Range(0f, 0.3f)] private float animationExitLead = 0.1f;
        [SerializeField, Tooltip("Blend into an attack (short: strikes read sharp) (s)."), Range(0f, 0.3f)] private float animationAttackBlend = 0.06f;
        [SerializeField, Tooltip("Blend between stances: walk, crouch, catch breath, slide (s)."), Range(0f, 0.6f)] private float animationStanceBlend = 0.26f;
        [SerializeField, Tooltip("Blend into the fall pose (s)."), Range(0f, 0.6f)] private float animationFallBlend = 0.22f;
        [SerializeField, Tooltip("Creature base-state cross-fade (s)."), Range(0f, 0.6f)] private float creatureCrossFade = 0.26f;

        /// <summary>Hold time to learn a skill.</summary>
        public float SkillHoldSeconds => skillHoldSeconds;
        /// <summary>Wind-up before a ground creature's bite.</summary>
        public float WildlifeWindupSeconds => wildlifeWindupSeconds;
        /// <summary>Reach multiplier when the wind-up resolves.</summary>
        public float WildlifeStrikeReach => wildlifeStrikeReach;
        /// <summary>Knockback speed of a normal hit.</summary>
        public float WildlifeKnockback => wildlifeKnockback;
        /// <summary>Knockback speed of a killing blow.</summary>
        public float WildlifeKillKnockback => wildlifeKillKnockback;
        /// <summary>Knockback decay rate.</summary>
        public float WildlifeKnockbackDrag => wildlifeKnockbackDrag;
        /// <summary>Hit flash duration.</summary>
        public float HitFlashSeconds => hitFlashSeconds;
        /// <summary>Hit flash brightness.</summary>
        public float HitFlashStrength => hitFlashStrength;
        /// <summary>Hit squash amount.</summary>
        public float HitPunchScale => hitPunchScale;
        /// <summary>Hit squash recovery.</summary>
        public float HitPunchSeconds => hitPunchSeconds;
        /// <summary>One-shot exit blend.</summary>
        public float AnimationExitBlend => animationExitBlend;
        /// <summary>One-shot exit lead.</summary>
        public float AnimationExitLead => animationExitLead;
        /// <summary>Attack entry blend.</summary>
        public float AnimationAttackBlend => animationAttackBlend;
        /// <summary>Stance change blend.</summary>
        public float AnimationStanceBlend => animationStanceBlend;
        /// <summary>Fall entry blend.</summary>
        public float AnimationFallBlend => animationFallBlend;
        /// <summary>Creature base-state cross-fade.</summary>
        public float CreatureCrossFade => creatureCrossFade;
    }
}
