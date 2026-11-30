using UnityEngine;
namespace Abyss.Core
{
    /// <summary>Physics ragdoll baked onto a skinned rig by BatchSceneBuilder. While alive the bodies are kinematic with
    /// their colliders off, so the Animator owns the bones; Activate hands the pose to physics (death), Deactivate restores
    /// the animated pose (respawn/revive). Ragdoll colliders live on their own layer and never block the player or AI.</summary>
    public sealed class RagdollRig : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Animator disabled while the ragdoll simulates.")] private Animator animator;
        [SerializeField, Tooltip("Ragdoll bodies, root (pelvis/body) first.")] private Rigidbody[] bodies;
        [SerializeField, Tooltip("One collider per body.")] private Collider[] colliders;
        [SerializeField, Tooltip("Balance tunables.")] private GameBalanceSO balance;
        private Transform[] pose;
        private Vector3[] savedPositions;
        private Quaternion[] savedRotations;
        private SkinnedMeshRenderer[] skins;
        private bool[] savedOffscreen;
        private bool active, frozen;
        private float settleAt;
        private static bool layersConfigured;

        /// <summary>True while the ragdoll owns the bones.</summary>
        public bool IsActive => active;
        /// <summary>Number of simulated bodies.</summary>
        public int BodyCount => bodies != null ? bodies.Length : 0;
        /// <summary>Root body (pelvis / main body), or null.</summary>
        public Rigidbody Root => BodyCount > 0 ? bodies[0] : null;

        /// <summary>Wires the generated bodies; called by BatchSceneBuilder.</summary>
        public void Configure(Animator target, Rigidbody[] rigidbodies, Collider[] shapes, GameBalanceSO tuning)
        { animator = target; bodies = rigidbodies; colliders = shapes; balance = tuning; }

        /// <summary>Makes ragdoll bodies ignore the player, enemies and interactables (idempotent; editor and runtime).</summary>
        public static void ConfigureLayerCollisions()
        {
            Physics.IgnoreLayerCollision(Constants.RagdollLayer, Constants.PlayerLayer, true);
            Physics.IgnoreLayerCollision(Constants.RagdollLayer, Constants.EnemyLayer, true);
            Physics.IgnoreLayerCollision(Constants.RagdollLayer, Constants.InteractableLayer, true);
            layersConfigured = true;
        }

        private void Awake()
        {
            if (!layersConfigured) ConfigureLayerCollisions();
            Transform root = animator != null ? animator.transform : transform;
            pose = root.GetComponentsInChildren<Transform>(true);
            savedPositions = new Vector3[pose.Length]; savedRotations = new Quaternion[pose.Length];
            skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            savedOffscreen = new bool[skins.Length];
            SetSimulated(false);
        }

        /// <summary>Goes limp: carries the given velocity and kicks the body part nearest the hit point.</summary>
        public void Activate(Vector3 velocity, Vector3 kick, Vector3 hitPoint)
        {
            if (active || BodyCount == 0) return;
            for (int i = 0; i < pose.Length; i++) { savedPositions[i] = pose[i].localPosition; savedRotations[i] = pose[i].localRotation; }
            for (int i = 0; i < skins.Length; i++) { savedOffscreen[i] = skins[i].updateWhenOffscreen; skins[i].updateWhenOffscreen = true; }
            if (animator != null) animator.enabled = false;
            active = true; frozen = false;
            SetSimulated(true);
            int nearest = 0; float best = float.MaxValue;
            for (int i = 0; i < bodies.Length; i++)
            {
                float d = (bodies[i].worldCenterOfMass - hitPoint).sqrMagnitude;
                if (d < best) { best = d; nearest = i; }
            }
            float spread = balance != null ? balance.RagdollKickSpread : 0.35f;
            for (int i = 0; i < bodies.Length; i++)
            {
                bodies[i].linearVelocity = velocity;
                bodies[i].AddForce(i == nearest ? kick : kick * spread, ForceMode.VelocityChange);
            }
            settleAt = Time.time + (balance != null ? balance.RagdollSettleSeconds : 7f);
        }

        /// <summary>Hands the bones back to the Animator at the pose they had when the ragdoll started.</summary>
        public void Deactivate()
        {
            if (!active) return;
            active = false; frozen = false;
            SetSimulated(false);
            for (int i = 0; i < pose.Length; i++) pose[i].SetLocalPositionAndRotation(savedPositions[i], savedRotations[i]);
            for (int i = 0; i < skins.Length; i++) skins[i].updateWhenOffscreen = savedOffscreen[i];
            if (animator != null) { animator.enabled = true; animator.Update(0f); }
        }

        private void FixedUpdate()
        {
            if (!active || frozen || Time.time < settleAt) return;
            frozen = true; // settled corpse: stop simulating, keep the pose
            for (int i = 0; i < bodies.Length; i++) { bodies[i].isKinematic = true; bodies[i].interpolation = RigidbodyInterpolation.None; }
        }

        private void SetSimulated(bool on)
        {
            if (bodies == null) return;
            for (int i = 0; i < bodies.Length; i++)
            {
                Rigidbody body = bodies[i];
                body.isKinematic = !on; body.detectCollisions = on;
                body.interpolation = on ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
                if (balance != null) { body.linearDamping = balance.RagdollLinearDamping; body.angularDamping = balance.RagdollAngularDamping; }
            }
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = on;
        }
    }
}
