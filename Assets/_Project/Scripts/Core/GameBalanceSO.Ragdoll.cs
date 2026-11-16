using UnityEngine;
namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Ragdoll")]
        [SerializeField, Tooltip("Body density used to give each ragdoll capsule its mass (kg/m^3)."), Range(100f, 3000f)] private float ragdollDensity = 950f;
        [SerializeField, Tooltip("Velocity kick on the explorer's body part nearest the killing blow (m/s)."), Range(0f, 20f)] private float playerDeathImpulse = 3.2f;
        [SerializeField, Tooltip("Velocity kick on a creature's body part nearest the killing blow (m/s)."), Range(0f, 20f)] private float creatureDeathImpulse = 2.6f;
        [SerializeField, Tooltip("Share of the kick given to the rest of the body so it tumbles as one."), Range(0f, 1f)] private float ragdollKickSpread = 0.35f;
        [SerializeField, Tooltip("Creature death stagger before going limp (s)."), Range(0f, 1f)] private float creatureRagdollDelay = 0.14f;
        [SerializeField, Tooltip("Seconds of simulation before a settled ragdoll freezes into a static corpse."), Range(1f, 30f)] private float ragdollSettleSeconds = 7f;
        [SerializeField, Tooltip("Linear damping on ragdoll bodies."), Range(0f, 5f)] private float ragdollLinearDamping = 0.08f;
        [SerializeField, Tooltip("Angular damping on ragdoll bodies."), Range(0f, 10f)] private float ragdollAngularDamping = 0.9f;
        [SerializeField, Tooltip("Joint swing limit for limbs (deg)."), Range(5f, 90f)] private float ragdollSwingLimit = 38f;
        [SerializeField, Tooltip("Joint swing limit for spines, tails, necks and serpent bodies (deg)."), Range(5f, 90f)] private float ragdollChainLimit = 24f;
        [SerializeField, Tooltip("Joint twist limit (deg)."), Range(0f, 90f)] private float ragdollTwistLimit = 20f;

        /// <summary>Capsule density for ragdoll masses (kg/m^3).</summary>
        public float RagdollDensity => ragdollDensity;
        /// <summary>Explorer death kick (m/s).</summary>
        public float PlayerDeathImpulse => playerDeathImpulse;
        /// <summary>Creature death kick (m/s).</summary>
        public float CreatureDeathImpulse => creatureDeathImpulse;
        /// <summary>Fraction of the kick spread over the whole body.</summary>
        public float RagdollKickSpread => ragdollKickSpread;
        /// <summary>Creature death stagger before the ragdoll takes over (s).</summary>
        public float CreatureRagdollDelay => creatureRagdollDelay;
        /// <summary>Simulation time before a ragdoll freezes (s).</summary>
        public float RagdollSettleSeconds => ragdollSettleSeconds;
        /// <summary>Ragdoll linear damping.</summary>
        public float RagdollLinearDamping => ragdollLinearDamping;
        /// <summary>Ragdoll angular damping.</summary>
        public float RagdollAngularDamping => ragdollAngularDamping;
        /// <summary>Limb joint swing limit (deg).</summary>
        public float RagdollSwingLimit => ragdollSwingLimit;
        /// <summary>Chain joint swing limit (deg).</summary>
        public float RagdollChainLimit => ragdollChainLimit;
        /// <summary>Joint twist limit (deg).</summary>
        public float RagdollTwistLimit => ragdollTwistLimit;
    }
}
