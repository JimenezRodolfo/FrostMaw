using Abyss.Core;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace Abyss.Player
{
    /// <summary>Procedural polish on top of the explorer's clips (Animation Rigging): while standing or walking slowly both feet
    /// plant on the real ground with two-bone IK and the pelvis drops to reach the lower foot, so the explorer never floats or
    /// sinks on slopes and steps; the head turns softly toward where the camera looks. Allocation-free.</summary>
    public sealed class FootPlanting : MonoBehaviour
    {
        [Header("Generated bindings")]
        [SerializeField, Tooltip("Explorer movement (mode and speed).")] private ThirdPersonClimbController movement;
        [SerializeField, Tooltip("Tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Left and right leg IK.")] private TwoBoneIKConstraint leftLeg, rightLeg;
        [SerializeField, Tooltip("Left and right foot IK targets.")] private Transform leftTarget, rightTarget;
        [SerializeField, Tooltip("Left and right knee hints.")] private Transform leftHint, rightHint;
        [SerializeField, Tooltip("Head aim constraint.")] private MultiAimConstraint headLook;
        [SerializeField, Tooltip("Point the head looks at.")] private Transform lookTarget;
        [SerializeField, Tooltip("Gameplay camera.")] private Transform view;
        [SerializeField, Tooltip("Explorer model root (the animator).")] private Transform model;
        private readonly RaycastHit[] hits = new RaycastHit[4];
        private float legWeight, lookWeight;

        /// <summary>How far the pelvis lowers so the lower foot reaches the ground (m); read by the animator driver.</summary>
        public float PelvisDrop { get; private set; }

        /// <summary>Wires the generated rig.</summary>
        public void Configure(ThirdPersonClimbController explorer, GameBalanceSO tuning, TwoBoneIKConstraint left, TwoBoneIKConstraint right, Transform leftFootTarget, Transform rightFootTarget,
            Transform leftKnee, Transform rightKnee, MultiAimConstraint look, Transform lookAt, Transform camera, Transform modelRoot)
        {
            movement = explorer; balance = tuning; leftLeg = left; rightLeg = right; leftTarget = leftFootTarget; rightTarget = rightFootTarget;
            leftHint = leftKnee; rightHint = rightKnee; headLook = look; lookTarget = lookAt; view = camera; model = modelRoot;
        }

        private void Update()
        {
            if (movement == null || balance == null || model == null) return;
            float dt = Time.deltaTime;
            Vector3 planar = movement.MotionVelocity; planar.y = 0f;
            bool grounded = movement.Mode == TraversalMode.Grounded;
            float wantLegs = grounded ? Mathf.Clamp01(1f - Mathf.InverseLerp(balance.FootPlantSpeedFull, balance.FootPlantSpeedNone, planar.magnitude)) : 0f;
            float k = 1f - Mathf.Exp(-balance.FootPlantSharpness * dt);
            legWeight = Mathf.Lerp(legWeight, wantLegs, k);
            float leftDrop = Plant(leftLeg, leftTarget, leftHint), rightDrop = Plant(rightLeg, rightTarget, rightHint);
            PelvisDrop = Mathf.Lerp(PelvisDrop, Mathf.Max(leftDrop, rightDrop) * legWeight, k);
            if (leftLeg != null) leftLeg.weight = legWeight;
            if (rightLeg != null) rightLeg.weight = legWeight;

            if (headLook == null || lookTarget == null || view == null) return;
            Vector3 aim = view.forward;
            float facing = Vector3.Dot(new Vector3(aim.x, 0f, aim.z).normalized, new Vector3(model.forward.x, 0f, model.forward.z).normalized);
            float wantLook = grounded && facing > -0.2f ? balance.HeadLookWeight * Mathf.InverseLerp(-0.2f, 0.4f, facing) : 0f; // never twist toward the back
            lookWeight = Mathf.Lerp(lookWeight, wantLook, k);
            headLook.weight = lookWeight;
            lookTarget.position = view.position + aim * 12f;
        }

        /// <summary>Puts one foot target on the ground under the foot; returns how far below the explorer's root that ground lies.</summary>
        private float Plant(TwoBoneIKConstraint leg, Transform target, Transform hint)
        {
            if (leg == null || target == null) return 0f;
            Transform foot = leg.data.tip, knee = leg.data.mid;
            if (foot == null) return 0f;
            Vector3 root = model.parent != null ? model.parent.position : model.position; // the explorer's root, not the model the pelvis drop moves
            Vector3 from = new Vector3(foot.position.x, root.y + balance.FootPlantReach, foot.position.z);
            int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer);
            int count = Physics.RaycastNonAlloc(from, Vector3.down, hits, balance.FootPlantReach * 2f, mask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; Vector3 point = foot.position;
            for (int i = 0; i < count; i++)
                if (hits[i].distance < best && hits[i].collider.attachedRigidbody == null) { best = hits[i].distance; point = hits[i].point; }
            if (best == float.MaxValue) return 0f;
            target.position = point + Vector3.up * balance.FootPlantHeight;
            if (hint != null && knee != null) hint.position = knee.position + model.forward * 0.6f;
            return Mathf.Clamp(root.y - point.y, 0f, balance.FootPlantReach);
        }
    }
}
