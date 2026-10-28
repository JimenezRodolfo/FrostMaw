using UnityEngine;

namespace Abyss.Core
{
    public sealed partial class GameBalanceSO
    {
        [Header("Traversal Movement")]
        [SerializeField, Tooltip("Walking speed in meters per second."), Min(0f)] private float walkSpeed = 4f;
        [SerializeField, Tooltip("Sprint speed in meters per second."), Min(0f)] private float sprintSpeed = 7f;
        [SerializeField, Tooltip("Crouch speed in meters per second."), Min(0f)] private float crouchSpeed = 2f;
        [SerializeField, Tooltip("Climbing speed in meters per second."), Min(0f)] private float climbSpeed = 2f;
        [SerializeField, Tooltip("Vertical jump height."), Min(0f)] private float jumpHeight = 1.3f;
        [SerializeField, Tooltip("Gravity acceleration."), Range(-60f, -1f)] private float gravity = -22f;
        [SerializeField, Tooltip("Ground contact downward speed."), Min(0f)] private float groundSnapSpeed = 2f;
        [SerializeField, Tooltip("Character turn response."), Min(0.1f)] private float turnSpeed = 14f;
        [SerializeField, Tooltip("Sprint stamina per second."), Min(0f)] private float sprintDrain = 6f;
        [SerializeField, Tooltip("Ground jump stamina cost."), Min(0f)] private float jumpCost = 8f;
        [SerializeField, Tooltip("Crouched controller height."), Min(0.5f)] private float crouchedHeight = 1.2f;
        [Header("Wall Probes and Ledges")]
        [SerializeField, Tooltip("SphereCast radius."), Range(0.05f, 0.5f)] private float wallProbeRadius = 0.25f;
        [SerializeField, Tooltip("Wall probe length."), Min(0.1f)] private float wallProbeDistance = 0.9f;
        [SerializeField, Tooltip("Wall probe height above feet."), Min(0.1f)] private float wallProbeHeight = 1.2f;
        [SerializeField, Tooltip("Steepest climbable overhang: lowest allowed wall normal Y is minus this value."), Range(0f, 0.9f)] private float wallNormalLimit = 0.5f;
        [SerializeField, Tooltip("Lowest wall probe above feet (finds sloped rock whose upper part leans away)."), Min(0.05f)] private float wallProbeLowHeight = 0.45f;
        [SerializeField, Tooltip("Extra normal Y over the walkable slope limit still treated as climbable rock."), Range(0f, 0.2f)] private float wallSlopeMargin = 0f;
        [SerializeField, Tooltip("Maximum body pitch toward a sloped or overhanging wall (deg)."), Range(0f, 60f)] private float climbMaxPitch = 25f;
        [SerializeField, Tooltip("Desired capsule center distance from wall."), Min(0.1f)] private float wallStandOff = 0.48f;
        [SerializeField, Tooltip("Fastest pull toward the stand-off from the wall (m/s); damps shaking where rock meshes overlap the terrain."), Min(0.5f)] private float wallSnapSpeed = 4f;
        [SerializeField, Tooltip("How fast the held wall normal follows facet changes (1/s)."), Min(1f)] private float wallNormalSharpness = 12f;
        [SerializeField, Tooltip("Extra reach of the last-chance probe that keeps the hold where the rock bulges away."), Range(0f, 1.5f)] private float wallRegripReach = 0.6f;
        [SerializeField, Tooltip("Outward wall jump speed."), Min(0f)] private float wallJumpPush = 4f;
        [SerializeField, Tooltip("Wall regrab lockout after release."), Min(0f)] private float regrabDelay = 0.35f;
        [SerializeField, Tooltip("Horizontal impulse decay."), Min(0f)] private float impulseDrag = 8f;
        [SerializeField, Tooltip("Ledge check height above feet."), Min(0.5f)] private float ledgeHeight = 2.3f;
        [SerializeField, Tooltip("Distance over the ledge."), Min(0.1f)] private float ledgeReach = 0.9f;
        [SerializeField, Tooltip("How far below the feet a walkable top past the lip still counts as a ledge (gentle summits)."), Range(0f, 1f)] private float ledgeBelowFeet = 0.3f;
        [SerializeField, Tooltip("Ledge transition duration."), Min(0.05f)] private float ledgeDuration = 0.5f;
        [SerializeField, Tooltip("Ledge climb stamina cost."), Min(0f)] private float ledgeCost = 6f;
        [SerializeField, Tooltip("Ice climb drain multiplier before grip."), Min(1f)] private float iceDrainMultiplier = 1.2f;
        [Header("Anchors and Ropes")]
        [SerializeField, Tooltip("Starting pitons before inventory is introduced."), Min(0)] private int starterPitons = 8;
        [SerializeField, Tooltip("Interaction sphere radius."), Min(0.1f)] private float interactionRadius = 1.8f;
        [SerializeField, Tooltip("Controlled descent tether length."), Min(1f)] private float pitonTetherLength = 12f;
        [SerializeField, Tooltip("Controlled descent and ascent speed on a piton."), Min(0f)] private float tetherSpeed = 2f;
        [SerializeField, Tooltip("Fixed rope travel speed."), Min(0f)] private float ropeSpeed = 3f;
        [Header("Third Person Camera")]
        [SerializeField, Tooltip("Camera pivot height."), Min(0f)] private float cameraHeight = 1.5f;
        [SerializeField, Tooltip("Camera distance behind pivot."), Min(0.5f)] private float cameraDistance = 5f;
        [SerializeField, Tooltip("Mouse rotation degrees per pixel."), Range(0.01f, 2f)] private float mouseSensitivity = 0.12f;
        [SerializeField, Tooltip("Gamepad rotation degrees per second."), Min(1f)] private float stickSensitivity = 120f;
        [SerializeField, Tooltip("Minimum camera pitch."), Range(-89f, 0f)] private float cameraMinPitch = -55f;
        [SerializeField, Tooltip("Maximum camera pitch."), Range(0f, 89f)] private float cameraMaxPitch = 75f;
        [SerializeField, Tooltip("Camera collision probe radius."), Range(0.05f, 0.5f)] private float cameraRadius = 0.2f;
        [SerializeField, Tooltip("Camera follow distance while climbing or anchored."), Min(0.5f)] private float climbCameraDistance = 3.5f;
        /// <summary>Climbing camera distance.</summary>
        public float ClimbCameraDistance => climbCameraDistance;
        [Header("Greybox and HUD")]
        [SerializeField, Tooltip("Depth of Batch 1 bottom platform."), Min(50f)] private float greyboxDepth = 300f;
        [SerializeField, Tooltip("Shaft inner radius."), Min(5f)] private float shaftRadius = 12f;
        [SerializeField, Tooltip("Shaft segment height."), Min(5f)] private float shaftSegmentHeight = 25f;
        /// <summary>Walk speed.</summary>
        public float WalkSpeed => walkSpeed;
        /// <summary>Sprint speed.</summary>
        public float SprintSpeed => sprintSpeed;
        /// <summary>Crouch speed.</summary>
        public float CrouchSpeed => crouchSpeed;
        /// <summary>Climbing speed.</summary>
        public float ClimbSpeed => climbSpeed;
        /// <summary>Jump height.</summary>
        public float JumpHeight => jumpHeight;
        /// <summary>Downward acceleration.</summary>
        public float Gravity => gravity;
        /// <summary>Ground contact speed.</summary>
        public float GroundSnapSpeed => groundSnapSpeed;
        /// <summary>Character turn response.</summary>
        public float TurnSpeed => turnSpeed;
        /// <summary>Sprint drain rate.</summary>
        public float SprintDrain => sprintDrain;
        /// <summary>Ground jump cost.</summary>
        public float JumpCost => jumpCost;
        /// <summary>Crouched capsule height.</summary>
        public float CrouchedHeight => crouchedHeight;
        /// <summary>Wall probe radius.</summary>
        public float WallProbeRadius => wallProbeRadius;
        /// <summary>Wall probe distance.</summary>
        public float WallProbeDistance => wallProbeDistance;
        /// <summary>Wall probe origin height.</summary>
        public float WallProbeHeight => wallProbeHeight;
        /// <summary>Steepest climbable overhang (minus wall normal Y).</summary>
        public float WallNormalLimit => wallNormalLimit;
        /// <summary>Lowest wall probe height above feet.</summary>
        public float WallProbeLowHeight => wallProbeLowHeight;
        /// <summary>Normal Y margin over the walkable slope limit still climbable.</summary>
        public float WallSlopeMargin => wallSlopeMargin;
        /// <summary>Maximum body pitch toward a sloped wall (deg).</summary>
        public float ClimbMaxPitch => climbMaxPitch;
        /// <summary>Distance between feet axis and wall.</summary>
        public float WallStandOff => wallStandOff;
        /// <summary>Maximum stand-off correction speed while climbing (m/s).</summary>
        public float WallSnapSpeed => wallSnapSpeed;
        /// <summary>Wall normal smoothing rate while climbing (1/s).</summary>
        public float WallNormalSharpness => wallNormalSharpness;
        /// <summary>Extra reach of the last-chance wall probe.</summary>
        public float WallRegripReach => wallRegripReach;
        /// <summary>Wall jump outward speed.</summary>
        public float WallJumpPush => wallJumpPush;
        /// <summary>Regrab delay.</summary>
        public float RegrabDelay => regrabDelay;
        /// <summary>Horizontal impulse decay.</summary>
        public float ImpulseDrag => impulseDrag;
        /// <summary>Ledge probe height.</summary>
        public float LedgeHeight => ledgeHeight;
        /// <summary>Ledge inward travel distance.</summary>
        public float LedgeReach => ledgeReach;
        /// <summary>Depth below the feet at which a walkable top still counts as a ledge.</summary>
        public float LedgeBelowFeet => ledgeBelowFeet;
        /// <summary>Ledge motion duration.</summary>
        public float LedgeDuration => ledgeDuration;
        /// <summary>Ledge stamina cost.</summary>
        public float LedgeCost => ledgeCost;
        /// <summary>Ice stamina multiplier.</summary>
        public float IceDrainMultiplier => iceDrainMultiplier;
        /// <summary>Initial piton stock.</summary>
        public int StarterPitons => starterPitons;
        /// <summary>Nearby interaction radius.</summary>
        public float InteractionRadius => interactionRadius;
        /// <summary>Maximum piton tether travel.</summary>
        public float PitonTetherLength => pitonTetherLength;
        /// <summary>Piton tether movement speed.</summary>
        public float TetherSpeed => tetherSpeed;
        /// <summary>Fixed rope travel speed.</summary>
        public float RopeSpeed => ropeSpeed;
        /// <summary>Camera pivot height.</summary>
        public float CameraHeight => cameraHeight;
        /// <summary>Camera follow distance.</summary>
        public float CameraDistance => cameraDistance;
        /// <summary>Mouse sensitivity.</summary>
        public float MouseSensitivity => mouseSensitivity;
        /// <summary>Gamepad sensitivity.</summary>
        public float StickSensitivity => stickSensitivity;
        /// <summary>Lower camera pitch bound.</summary>
        public float CameraMinPitch => cameraMinPitch;
        /// <summary>Upper camera pitch bound.</summary>
        public float CameraMaxPitch => cameraMaxPitch;
        /// <summary>Camera obstacle probe radius.</summary>
        public float CameraRadius => cameraRadius;
        /// <summary>Batch 1 greybox depth.</summary>
        public float GreyboxDepth => greyboxDepth;
        /// <summary>Greybox shaft radius.</summary>
        public float ShaftRadius => shaftRadius;
        /// <summary>Segment height.</summary>
        public float ShaftSegmentHeight => shaftSegmentHeight;
    }
}

