using Abyss.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Abyss.Player
{
    /// <summary>CharacterController traversal with allocation-free wall, ledge and clearance probes.</summary>
    [RequireComponent(typeof(CharacterController)), DisallowMultipleComponent]
    public sealed partial class ThirdPersonClimbController : MonoBehaviour
    {
        [Header("Generated Bindings")]
        [SerializeField, Tooltip("Central traversal tuning.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Modified stamina resource.")] private StaminaComponent stamina;
        [SerializeField, Tooltip("Cached equipment and skill modifiers.")] private PlayerStatsModifier modifiers;
        [SerializeField, Tooltip("Generated input action asset.")] private InputActionAsset actions;
        [SerializeField, Tooltip("Camera-relative movement reference.")] private Transform cameraTransform;
        private readonly RaycastHit[] hits = new RaycastHit[12];
        private readonly Collider[] overlaps = new Collider[12];
        private CharacterController capsule;
        private GameEvents events;
        private IAbyssWorldState streamedWorld;
        private InputAction move, jump, sprint, crouch, grab, release;
        private Vector3 wallNormal, wallPoint, impulse, anchorOrigin, ropeTop, ropeBottom, ropeStepOff;
        private float ropeLiftSpeed;
        private Vector3 ledgeStart, ledgeTarget;
        private float verticalSpeed, regrabTime, standingHeight, ledgeTime;
        private bool menus;
        private bool incapacitated, trackingFall, anchorInputArmed;
        private float fallPeakY;
        private float slipTimer, slipRemaining;
        private Vector2 anchorEntryInput;
        private int previousDepth = int.MinValue;
        private TraversalMode mode = TraversalMode.Airborne;
        private const int SurfaceMask = (1 << Constants.ClimbableLayer) | (1 << Constants.GroundLayer);
        private const int WallMask = SurfaceMask | (1 << Constants.DefaultLayer); // any rock, ground facet too steep to walk, prop or building
        private const int WallProbeLevels = 3;
        private const float InsideCornerDot = 0.95f; // a blocking face must turn at least ~18 deg from the held one to be a corner
        /// <summary>Current movement mode.</summary>
        public TraversalMode Mode => mode;
        /// <summary>Current wall outward normal.</summary>
        public Vector3 WallNormal => wallNormal;
        /// <summary>Last detected wall surface position.</summary>
        public Vector3 WallPoint => wallPoint;
        /// <summary>Whether a wall currently supports the player.</summary>
        public bool IsClimbing => mode == TraversalMode.Climbing;
        /// <summary>Whether the player is crouched.</summary>
        public bool IsCrouched { get; private set; }
        /// <summary>Real displacement of the last frame (m/s). Unlike the capsule velocity it survives the ground-snap correction.</summary>
        public Vector3 MotionVelocity { get; private set; }
        /// <summary>Whether grounded contact was detected by the capsule.</summary>
        public bool IsGrounded => capsule != null && capsule.isGrounded;
        /// <summary>Whether the crossbow aim stance is active (slow walk, body faces the camera).</summary>
        public bool IsAiming { get; private set; }
        /// <summary>Enters or leaves the aim stance; called by the combat controller.</summary>
        public void SetAimStance(bool aiming) => IsAiming = aiming;
        private float attackFacingUntil;
        /// <summary>Keeps the body squared to the camera for a moment after a melee attack, even while walking.</summary>
        public void HoldAttackFacing(float seconds) => attackFacingUntil = Mathf.Max(attackFacingUntil, Time.time + seconds);
        /// <summary>Whether the body currently faces the camera (aim stance or a recent attack).</summary>
        public bool FacingCamera => IsAiming || Time.time < attackFacingUntil;
        /// <summary>Adds a horizontal shove (attack lunge) that decays with impulse drag.</summary>
        public void AddImpulse(Vector3 velocity) { velocity.y = 0f; if (float.IsFinite(velocity.x) && float.IsFinite(velocity.z)) impulse += velocity; }
        /// <summary>Wires generated traversal dependencies before play.</summary>
        public void Configure(GameBalanceSO tuning, StaminaComponent resource, PlayerStatsModifier stats, InputActionAsset input, Transform view)
        { balance = tuning; stamina = resource; modifiers = stats; actions = input; cameraTransform = view; }
        private void Awake()
        {
            capsule = GetComponent<CharacterController>(); standingHeight = capsule.height; CacheCapsuleLimits();
            if (balance == null || stamina == null || modifiers == null || actions == null || cameraTransform == null) { enabled = false; return; }
            if (GameBootstrap.Instance != null) events = GameBootstrap.Instance.Events;
            move = actions.FindAction("Gameplay/Move", true); jump = actions.FindAction("Gameplay/Jump", true);
            sprint = actions.FindAction("Gameplay/Sprint", true); crouch = actions.FindAction("Gameplay/Crouch", true);
            grab = actions.FindAction("Gameplay/Grab", true); release = actions.FindAction("Gameplay/Release", true);
            BindMobilityInput();
        }
        private void OnEnable()
        {
            if (events == null) return;
            events.InputModeChanged += SetMenuMode; events.StaminaDepleted += OnDepleted; events.PlayerTeleported += OnTeleported;
        }
        private void OnDisable()
        {
            if (events != null) { events.InputModeChanged -= SetMenuMode; events.StaminaDepleted -= OnDepleted; events.PlayerTeleported -= OnTeleported; }
            if (stamina != null) stamina.SetContinuousDrain(0f, true);
            RestoreCapsuleLimits();
        }
        private void Start() { GameBootstrap.Instance?.Services.TryGet(out streamedWorld); GameBootstrap.Instance?.Services.Register<IEvasionState>(this); events?.RaiseTraversalChanged(mode); PublishDepth(); }
        private void OnDestroy() { if (GameBootstrap.Instance != null) GameBootstrap.Instance.Services.Unregister<IEvasionState>(this); }
        private void SetMenuMode(bool value) => menus = value;
        private void OnDepleted()
        {
            if (mode == TraversalMode.Climbing && modifiers.TryRecoverClimbing(stamina)) return;
            if (mode == TraversalMode.Climbing || mode == TraversalMode.Rope) ReleaseWall();
        }
        private void OnTeleported(Vector3 position)
        { ResetMobility(); ResetSlide(); verticalSpeed = 0f; impulse = Vector3.zero; trackingFall = false; fallPeakY = position.y; regrabTime = balance.RegrabDelay; ChangeMode(TraversalMode.Airborne); PublishDepth(); }
        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (streamedWorld != null && !streamedWorld.IsReady) { stamina.SetContinuousDrain(0f, false); return; }
            regrabTime = Mathf.Max(0f, regrabTime - dt);
            Vector3 frameStart = transform.position;
            if (mode == TraversalMode.Airborne || mode == TraversalMode.Grounded || mode == TraversalMode.Sliding) TickCushions(); else { InSnowDrift = false; currentCushion = null; }
            Vector2 input = menus || incapacitated ? Vector2.zero : Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
            bool jumping = !menus && !incapacitated && jump.WasPressedThisFrame();
            ReadMobilityInput(input);
            if (!menus && release.WasPressedThisFrame()) ReleaseWall();
            if (mode == TraversalMode.Ledge) MoveLedge(dt);
            else if (mode == TraversalMode.Anchored || mode == TraversalMode.Rope) MoveSupport(input, jumping, dt);
            else
            {
                if (!menus && !incapacitated && grab.IsPressed() && mode != TraversalMode.Climbing && regrabTime <= 0f) TryGrabWall();
                if (mode == TraversalMode.Climbing) MoveClimbing(input, jumping, dt);
                else if (mode == TraversalMode.Sliding) MoveSlide(input, jumping, dt);
                else MoveFree(input, jumping, dt);
            }
            TickDodge(dt);
            MotionVelocity = (transform.position - frameStart) / dt;
            PublishDepth();
        }
        private void MoveFree(Vector2 input, bool jumping, float dt)
        {
            bool grounded = mode == TraversalMode.Grounded; // real support only: touching a wall must not reset the fall
            if (grounded && verticalSpeed < 0f) verticalSpeed = -balance.GroundSnapSpeed;
            if (grounded && !onRock) lastGroundedTime = Time.time; // no coyote jump off a wall face
            capsule.stepOffset = onRock ? 0f : walkStepOffset; // the auto-step would walk the capsule up the face
            TickExhaustion(grounded);
            if (exhausted) { input = Vector2.zero; jumping = false; } // BotW: rooted, hands on knees, until stamina comes back
            if (!dodging) SetCrouch(!menus && crouch.IsPressed());
            Vector3 forward = cameraTransform.forward; forward.y = 0f; forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = forward * input.y + right * input.x;
            bool running = !menus && !IsAiming && sprint.IsPressed() && !IsCrouched && grounded && input.sqrMagnitude > 0f && !stamina.IsDepleted;
            float speed = IsCrouched ? balance.CrouchSpeed : running ? balance.SprintSpeed : balance.WalkSpeed;
            if (IsAiming) speed *= balance.AimMoveMultiplier;
            if (InSnowDrift && !dodging) speed *= balance.DriftWalkMultiplier;
            if (dodging) { direction = dodgeDirection; speed = DodgeSpeed(); running = false; jumping = false; } // committed roll
            stamina.SetContinuousDrain(running ? balance.SprintDrain : 0f, grounded);
            // Coyote time (jump just after stepping off an edge) and a jump buffer (press just before landing).
            if (jumping && !grounded) jumpBufferedAt = Time.time;
            bool coyote = grounded || (Time.time - lastGroundedTime <= balance.CoyoteSeconds && verticalSpeed <= 0f);
            bool wantsJump = jumping || (grounded && Time.time - jumpBufferedAt <= balance.JumpBufferSeconds);
            if (onRock) wantsJump = false; // no jumping off the face of a wall the capsule rests on
            if (wantsJump && coyote && !IsCrouched && !dodging && !exhausted && stamina.TrySpend(balance.JumpCost))
            {
                verticalSpeed = Mathf.Sqrt(-2f * balance.Gravity * balance.JumpHeight); grounded = false; jumpBufferedAt = lastGroundedTime = float.NegativeInfinity;
                events?.RaiseVibrationAction(VibrationAction.Jump, transform.position);
            }
            if (dodging) transform.rotation = Quaternion.LookRotation(dodgeDirection);
            else if (FacingCamera && forward.sqrMagnitude > 0f) // aim stance or attacking: body squares up to the camera, strafing instead of turning
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(forward), 1f - Mathf.Exp(-balance.AimTurnSharpness * dt));
            else if (direction.sqrMagnitude > 0f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 1f - Mathf.Exp(-balance.TurnSpeed * dt));
            if (!trackingFall) fallPeakY = transform.position.y;
            fallPeakY = Mathf.Max(fallPeakY, transform.position.y);
            verticalSpeed += balance.Gravity * dt;
            // Weighty but responsive: accelerate/brake toward the stick speed on the ground, keep momentum in the air.
            Vector3 desired = direction * speed * modifiers.MovementMultiplier;
            if (dodging || menus || incapacitated) planarVelocity = desired;
            else
            {
                float rate = !grounded ? balance.AirAcceleration
                    : desired.sqrMagnitude >= planarVelocity.sqrMagnitude && Vector3.Dot(desired, planarVelocity) >= 0f ? balance.GroundAcceleration : balance.GroundDeceleration;
                planarVelocity = Vector3.MoveTowards(planarVelocity, desired, rate * dt);
            }
            TickDriftPuff(planarVelocity.magnitude);
            Vector3 stride = (planarVelocity + impulse) * dt;
            Vector3 start = transform.position; float startY = start.y;
            CollisionFlags flags = capsule.Move(stride + Vector3.up * (verticalSpeed * dt));
            // the capsule's auto-step may lift it onto walkable ground only: pressed into rock (blocked, barely moving on) it would
            // step up facet after facet; running over a stone keeps its stride and is left alone
            float rise = transform.position.y - startY - Mathf.Max(0f, verticalSpeed * dt);
            Vector3 travelled = transform.position - start, meant = stride; travelled.y = meant.y = 0f;
            if (rise > RiseTolerance && (flags & CollisionFlags.Sides) != 0 && travelled.sqrMagnitude < meant.sqrMagnitude * 0.25f && !HasWalkableSupport())
                capsule.Move(Vector3.down * rise);
            // falling against rock: PhysX ends the fall on the face under the feet, which would hang the explorer on the wall
            float wanted = -verticalSpeed * dt, fallen = startY - transform.position.y;
            if (!grounded && wanted > 0f && fallen < wanted * 0.5f && (flags & CollisionFlags.Below) != 0 && !HasWalkableSupport())
            {
                Vector3 push = planarVelocity; push.y = 0f;
                Vector3 face = FindWall(push.sqrMagnitude > 0.01f ? push.normalized : transform.forward, out RaycastHit rock) ? rock.normal : groundContact; // the sensed contact for an edge
                if (Vector3.Angle(face, Vector3.up) > balance.SlopeWallAngle) flags |= DescendAlong(face, Vector3.down * (wanted - Mathf.Max(0f, fallen)), false); // gentler rock is a landing: the slide takes it
            }
            if ((flags & CollisionFlags.Sides) != 0) { Vector3 actual = capsule.velocity; actual.y = 0f; if (actual.sqrMagnitude < planarVelocity.sqrMagnitude) planarVelocity = actual; } // no stored push into walls
            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
            impulse = Vector3.MoveTowards(impulse, Vector3.zero, balance.ImpulseDrag * dt);
            if (ResolveGround(stride, dt, out bool standing)) return; // steep ground: the slide took over
            if (standing)
            {
                float fallHeight = Mathf.Max(0f, fallPeakY - transform.position.y);
                if (trackingFall || fallHeight > 0f) events?.RaisePlayerLanded(fallHeight);
                trackingFall = false;
            }
            else { trackingFall = true; fallPeakY = Mathf.Max(fallPeakY, transform.position.y); }
            ChangeMode(standing ? TraversalMode.Grounded : TraversalMode.Airborne);
        }
        /// <summary>Attempts to catch the wall in front of the player, respecting stamina and regrab cooldown.</summary>
        public bool TryGrabWall()
        {
            if (stamina.IsDepleted || regrabTime > 0f) return false;
            RaycastHit hit;
            bool found = FindWall(transform.forward, out hit);
            if (!found && mode == TraversalMode.Sliding) { Vector3 into = -groundNormal; into.y = 0f; found = into.sqrMagnitude > 1e-4f && FindWall(into.normalized, out hit); } // grab the slope the player slides on
            if (!found) return false;
            SetCrouch(false); if (IsCrouched) return false;
            wallNormal = hit.normal; wallPoint = hit.point; verticalSpeed = 0f; impulse = planarVelocity = Vector3.zero; slipTimer = slipRemaining = 0f;
            transform.rotation = WallFacing(wallNormal);
            ChangeMode(TraversalMode.Climbing); return true;
        }
        /// <summary>BotW rule: anything too steep to walk on is climbable rock, from slopes just past the walk limit to
        /// moderate overhangs, on terrain, props or buildings. Probes from hand height down to the shins so sloped rock
        /// whose upper part leans away is still found; the highest probe that touches wins.</summary>
        private bool FindWall(Vector3 direction, out RaycastHit nearest)
        {
            for (int level = 0; level < WallProbeLevels; level++)
                if (ProbeWall(Mathf.Lerp(balance.WallProbeHeight, balance.WallProbeLowHeight, level / (float)(WallProbeLevels - 1)), direction, balance.WallProbeDistance, out nearest)) return true;
            nearest = default; return false;
        }
        /// <summary>Nearest climbable surface hit by one probe at <paramref name="height"/> above the feet.</summary>
        private bool ProbeWall(float height, Vector3 direction, float reach, out RaycastHit nearest)
        {
            nearest = default;
            float steepest = Mathf.Cos(walkSlopeLimit * Mathf.Deg2Rad) + balance.WallSlopeMargin, distance = float.PositiveInfinity;
            int count = Physics.SphereCastNonAlloc(transform.position + Vector3.up * height, balance.WallProbeRadius, direction, hits,
                reach, WallMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = hits[i];
                if (h.distance <= 0f || h.collider.transform.IsChildOf(transform)) continue; // initial overlap has no usable normal
                if (h.normal.y > steepest || h.normal.y < -balance.WallNormalLimit || Vector3.Dot(h.normal, direction) >= 0f) continue;
                if (h.distance < distance) { nearest = h; distance = h.distance; }
            }
            return distance < float.PositiveInfinity;
        }
        /// <summary>Holds on while climbing: the face in front; when the rock under the climber eases into a gentler (still
        /// climbable) face that the level probes overshoot, that face probed down and into it from the shins; last, a longer
        /// probe at mid height where the rock bulges away from the hands.</summary>
        private bool FollowWall(out RaycastHit hit)
        {
            if (FindWall(-wallNormal, out hit)) return true;
            Vector3 into = -wallNormal; into.y = 0f;
            if (into.sqrMagnitude > 1e-4f && ProbeWall(balance.WallProbeLowHeight, (into.normalized + Vector3.down).normalized, balance.WallProbeDistance, out hit)) return true;
            return ProbeWall((balance.WallProbeHeight + balance.WallProbeLowHeight) * 0.5f, -wallNormal, balance.WallProbeDistance + balance.WallRegripReach, out hit);
        }
        /// <summary>Inside corners: when a side move is blocked by rock facing across the climb, the hold moves onto that face
        /// so the climber works round the corner instead of pressing into it.</summary>
        private void TurnInsideCorner(Vector3 side, Vector3 before, float step)
        {
            if (Vector3.Dot(transform.position - before, side) > step * 0.5f) return; // still travelling along the face
            if (!ProbeWall((balance.WallProbeHeight + balance.WallProbeLowHeight) * 0.5f, side, balance.WallProbeDistance, out RaycastHit hit)) return;
            if (Vector3.Dot(hit.normal, wallNormal) > InsideCornerDot) return; // the same face: something else blocks
            wallNormal = hit.normal; wallPoint = hit.point;
        }
        /// <summary>Takes a new wall contact: the held normal eases toward the facet (low-poly rock and overlapping rock meshes
        /// would otherwise flip it every frame and shake the climber in place).</summary>
        private void HoldWall(RaycastHit hit, float dt)
        {
            wallPoint = hit.point;
            wallNormal = Vector3.Slerp(wallNormal, hit.normal, 1f - Mathf.Exp(-balance.WallNormalSharpness * dt)).normalized;
        }
        /// <summary>Stand-off correction for this frame, rate-limited so the climber glides onto a new facet instead of snapping.</summary>
        private float HeldCorrection(float dt, float extraSpeed)
        {
            float limit = (balance.WallSnapSpeed + extraSpeed) * dt;
            return Mathf.Clamp(WallCorrection(), -limit, limit);
        }
        /// <summary>Unit direction "up the wall" inside its plane (vertical on a vertical wall).</summary>
        private Vector3 WallUp(Vector3 normal) { Vector3 up = Vector3.ProjectOnPlane(Vector3.up, normal); return up.sqrMagnitude > 1e-4f ? up.normalized : Vector3.up; }
        /// <summary>Unit horizontal direction along the wall, to the climber's right.</summary>
        private Vector3 WallSide(Vector3 normal) { Vector3 side = Vector3.Cross(normal, Vector3.up); return side.sqrMagnitude > 1e-4f ? side.normalized : transform.right; }
        /// <summary>Body facing on a wall: square to it horizontally, pitched toward it at most ClimbMaxPitch.</summary>
        private Quaternion WallFacing(Vector3 normal)
        {
            Vector3 flat = -normal; flat.y = 0f;
            if (flat.sqrMagnitude < 1e-4f) { flat = transform.forward; flat.y = 0f; }
            return Quaternion.LookRotation(Vector3.RotateTowards(flat.normalized, -normal, balance.ClimbMaxPitch * Mathf.Deg2Rad, 0f), Vector3.up);
        }
        /// <summary>Push along -normal that keeps the upright capsule at the stand-off gap: on slopes the feet touch first,
        /// under overhangs the head does, so the target feet-to-plane distance shifts by the capsule's reach.</summary>
        private float WallCorrection()
        {
            Vector3 feet = transform.position + Vector3.up * (capsule.center.y - capsule.height * 0.5f);
            float r = capsule.radius, ny = wallNormal.y;
            float target = balance.WallStandOff + (ny >= 0f ? -r * ny : (capsule.height - r) * -ny);
            return Vector3.Dot(wallPoint - feet, -wallNormal) - target;
        }
        private void MoveClimbing(Vector2 input, bool jumping, float dt)
        {
            if (MoveClimbDash(dt)) return;
            if (jumping && stamina.TrySpend(balance.WallJumpCost * modifiers.ClimbJumpMultiplier))
            {
                events?.RaiseVibrationAction(VibrationAction.Jump, transform.position);
                Vector3 outward = wallNormal; ReleaseWall(); impulse = outward * balance.WallJumpPush;
                verticalSpeed = Mathf.Sqrt(-2f * balance.Gravity * balance.JumpHeight); return;
            }
            if (!FollowWall(out RaycastHit hit))
            { if (input.y > 0f && TryLedge()) return; ReleaseWall(); return; }
            HoldWall(hit, dt);
            if (input.y > 0f && TryLedge()) return;
            float weather = modifiers.HasBiomeEnvironment ? modifiers.ClimbEnvironmentMultiplier : transform.position.y <= -TraversalConstants.FrostGorgeStartDepth ? balance.IceDrainMultiplier : 1f;
            float gripFactor = 1f / (1f + modifiers.Grip);
            stamina.SetContinuousDrain((input.sqrMagnitude > 0f ? balance.MovingClimbDrain : balance.IdleClimbDrain) * weather * gripFactor, false);
            Vector3 tangent = WallSide(wallNormal), climbUp = WallUp(wallNormal);
            bool sliding = modifiers.HasRapidDescent && input.y < 0f && !menus && sprint.IsPressed();
            float speed = sliding ? balance.RapidDescentSpeed : balance.ClimbSpeed;
            float correction = HeldCorrection(dt, speed);
            // BotW-style grip loss: climbing upward on wet/icy walls may slip; Grip (skills + gloves) lowers the odds.
            if (slipRemaining > 0f)
            {
                slipRemaining -= dt;
                capsule.slopeLimit = walkSlopeLimit;
                Vector3 slipMotion = -climbUp * (balance.ClimbSlipSpeed * dt) - wallNormal * correction;
                CollisionFlags slip = DescendAlong(wallNormal, slipMotion, true);
                if (LandedFromWall(slip))
                { slipRemaining = 0f; verticalSpeed = 0f; trackingFall = false; stamina.SetContinuousDrain(0f, true); events?.RaisePlayerLanded(0f); ChangeMode(TraversalMode.Grounded); }
                transform.rotation = WallFacing(wallNormal);
                return;
            }
            if (weather > 1f && input.y > 0f && !sliding)
            {
                slipTimer += dt;
                if (slipTimer >= balance.ClimbSlipInterval)
                {
                    slipTimer = 0f;
                    if (Random.value < balance.ClimbSlipChance * (weather - 1f) * gripFactor)
                    { slipRemaining = balance.ClimbSlipDuration; events?.RaiseClimbSlipped(); }
                }
            }
            else slipTimer = 0f;
            Vector3 before = transform.position; float step = speed * modifiers.MovementMultiplier * dt;
            capsule.slopeLimit = sliding || input.y < -0.05f ? walkSlopeLimit : CapsuleFollowLimit; // PhysX ends a downward move on anything under slopeLimit: going down, the face below must read as too steep to stand on so the capsule slides down it
            Vector3 motion = (climbUp * input.y + tangent * input.x) * step - wallNormal * correction;
            CollisionFlags collision = (sliding || input.y < -0.05f) && motion.y < 0f ? DescendAlong(wallNormal, motion, true) : capsule.Move(motion);
            if (input.x != 0f && (collision & CollisionFlags.Sides) != 0) TurnInsideCorner(tangent * Mathf.Sign(input.x), before, step * Mathf.Abs(input.x));
            if ((sliding || input.y < 0f) && LandedFromWall(collision)) // climbing down onto walkable ground steps off the wall
            { verticalSpeed = 0f; trackingFall = false; stamina.SetContinuousDrain(0f, true); events?.RaisePlayerLanded(0f); ChangeMode(TraversalMode.Grounded); }
            transform.rotation = WallFacing(wallNormal);
        }
        private bool TryLedge()
        {
            Vector3 into = -wallNormal; into.y = 0f; // level reach over the lip: a sloped wall's normal would aim the probe into the rock
            into = into.sqrMagnitude > 1e-4f ? into.normalized : transform.forward;
            Vector3 origin = transform.position + Vector3.up * balance.LedgeHeight + into * balance.LedgeReach;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, balance.LedgeHeight + balance.LedgeBelowFeet, SurfaceMask, QueryTriggerInteraction.Ignore); // down to the feet: a face easing into a walkable top is mantled, not dropped
            RaycastHit top = default; float nearest = float.PositiveInfinity, walkable = Mathf.Cos(walkSlopeLimit * Mathf.Deg2Rad); // the capsule limit is lifted while climbing
            for (int i = 0; i < count; i++)
                if (hits[i].normal.y >= walkable && hits[i].distance < nearest)
                { top = hits[i]; nearest = hits[i].distance; }
            if (nearest == float.PositiveInfinity) return false;
            // on a sloped top the upright capsule's lower sphere would dig into the rise: lift it clear, gravity settles it
            Vector3 target = top.point + Vector3.up * (capsule.skinWidth + capsule.radius * (1f / Mathf.Max(0.3f, top.normal.y) - 1f));
            if (!HasClearance(target, standingHeight) || !stamina.TrySpend(balance.LedgeCost)) return false;
            ledgeStart = transform.position; ledgeTarget = target; ledgeTime = 0f;
            stamina.SetContinuousDrain(0f, false); ChangeMode(TraversalMode.Ledge); return true;
        }
        private void MoveLedge(float dt)
        {
            stamina.SetContinuousDrain(0f, false); ledgeTime += dt;
            float t = Mathf.Clamp01(ledgeTime / balance.LedgeDuration);
            Vector3 high = new Vector3(ledgeStart.x, Mathf.Max(ledgeStart.y, ledgeTarget.y), ledgeStart.z);
            Vector3 desired = t < 0.5f ? Vector3.Lerp(ledgeStart, high, t * 2f) : Vector3.Lerp(high, ledgeTarget, (t - 0.5f) * 2f);
            capsule.Move(desired - transform.position);
            if (t >= 1f) { verticalSpeed = 0f; ChangeMode(TraversalMode.Airborne); }
        }
        private void SetCrouch(bool value)
        {
            if (IsCrouched == value) return;
            if (!value && !HasClearance(transform.position, standingHeight)) return;
            IsCrouched = value; capsule.height = value ? balance.CrouchedHeight : standingHeight;
            capsule.center = Vector3.up * capsule.height * 0.5f;
        }
        private bool HasClearance(Vector3 feet, float height)
        {
            float radius = capsule.radius;
            return Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (radius + capsule.skinWidth),
                feet + Vector3.up * (height - radius), radius - capsule.skinWidth, overlaps, SurfaceMask, QueryTriggerInteraction.Ignore) == 0;
        }
        /// <summary>Rests on a piton and enables controlled tether travel without stamina drain.</summary>
        public void RestAt(Vector3 origin)
        {
            anchorOrigin = origin; verticalSpeed = 0f;
            anchorEntryInput = move != null ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f) : Vector2.zero;
            anchorInputArmed = anchorEntryInput == Vector2.zero;
            stamina.SetContinuousDrain(0f, true); ChangeMode(TraversalMode.Anchored);
        }
        /// <summary>Attaches to a permanent rope between configured endpoints.</summary>
        public void AttachRope(Vector3 top, Vector3 bottom)
        {
            ropeLiftSpeed = 0f;
            ropeTop = top; ropeBottom = bottom; verticalSpeed = 0f;
            Vector3 line = top - bottom;
            float fraction = line.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(transform.position - bottom, line) / line.sqrMagnitude) : 0f;
            capsule.Move(Vector3.Lerp(bottom, top, fraction) - transform.position);
            ChangeMode(TraversalMode.Rope);
        }
        /// <summary>Attaches to a pioneers' hauling rope: no stamina cost, and the top sets the explorer down on solid ground.</summary>
        public void AttachLiftRope(Vector3 top, Vector3 bottom, Vector3 stepOff, float speed)
        {
            AttachRope(top, bottom);
            ropeStepOff = stepOff; ropeLiftSpeed = speed;
        }
        private void StepOffRope()
        {
            bool wasEnabled = capsule.enabled; capsule.enabled = false; transform.position = ropeStepOff; capsule.enabled = wasEnabled;
            verticalSpeed = 0f; trackingFall = false; fallPeakY = ropeStepOff.y; regrabTime = balance.RegrabDelay; ropeLiftSpeed = 0f;
            stamina.SetContinuousDrain(0f, false); ChangeMode(TraversalMode.Airborne);
        }
        private void MoveSupport(Vector2 input, bool jumping, float dt)
        {
            if (jumping) { ReleaseWall(); return; }
            bool rope = mode == TraversalMode.Rope;
            if (!rope)
            {
                if (input != anchorEntryInput) anchorInputArmed = true;
                if (!anchorInputArmed) input = Vector2.zero;
                if (input.sqrMagnitude > 0f && !stamina.IsDepleted && TryGrabWall())
                { MoveClimbing(input, false, dt); return; }
            }
            bool lift = rope && ropeLiftSpeed > 0f;
            stamina.SetContinuousDrain(rope && !lift && input.y > 0f ? balance.MovingClimbDrain : 0f, input.y == 0f || lift);
            float nextY = transform.position.y + input.y * (lift ? ropeLiftSpeed : rope ? balance.RopeSpeed : balance.TetherSpeed) * dt;
            if (lift && input.y > 0f && nextY >= ropeTop.y) { StepOffRope(); return; }
            if (lift && input.y < 0f && nextY <= ropeBottom.y) { ReleaseWall(); return; }
            nextY = rope ? Mathf.Clamp(nextY, ropeBottom.y, ropeTop.y) : Mathf.Clamp(nextY, anchorOrigin.y - balance.PitonTetherLength, anchorOrigin.y);
            capsule.Move(Vector3.up * (nextY - transform.position.y));
        }
        /// <summary>Releases all supports and starts the wall regrab cooldown.</summary>
        public void ReleaseWall()
        { if (mode == TraversalMode.Grounded || mode == TraversalMode.Airborne) return; verticalSpeed = 0f; regrabTime = balance.RegrabDelay; stamina.SetContinuousDrain(0f, false); ChangeMode(TraversalMode.Airborne); }
        /// <summary>Blocks traversal actions when fall health reaches zero and restores them on revival.</summary>
        public void SetIncapacitated(bool value)
        {
            incapacitated = value;
            if (value) ReleaseWall();
        }
        private void ChangeMode(TraversalMode value)
        {
            if (mode == value) return;
            bool follow = FollowsFacets(value);
            if (FollowsFacets(mode) && !follow) RestoreCapsuleLimits();
            // sliding, climbing and mantling: the capsule follows every facet. PhysX refuses upward moves while the capsule
            // touches a slope past slopeLimit, which pinned climbers on any rock between the walk limit and vertical.
            if (follow) { capsule.slopeLimit = CapsuleFollowLimit; capsule.stepOffset = 0f; }
            if (value != TraversalMode.Climbing) EndClimbDash();
            if (value != TraversalMode.Airborne && value != TraversalMode.Grounded) trackingFall = false;
            if (value == TraversalMode.Airborne && !trackingFall)
            { trackingFall = true; fallPeakY = transform.position.y; }
            mode = value; events?.RaiseTraversalChanged(value);
        }
        /// <summary>Whether a downward move on the wall reached walkable ground (sloped rock under the capsule is still wall).</summary>
        private bool LandedFromWall(CollisionFlags flags) => (flags & CollisionFlags.Below) != 0 && SenseGround() && Vector3.Angle(groundNormal, Vector3.up) < StartAngle;
        private static bool FollowsFacets(TraversalMode m) => m == TraversalMode.Sliding || m == TraversalMode.Climbing || m == TraversalMode.Ledge;
        private void PublishDepth()
        {
            int depth = Mathf.FloorToInt(Mathf.Max(0f, -transform.position.y));
            if (depth == previousDepth) return; previousDepth = depth; events?.RaiseDepthChanged(depth);
        }
    }
}
