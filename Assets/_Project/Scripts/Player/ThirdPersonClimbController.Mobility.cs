using Abyss.Core;
using UnityEngine;
using UnityEngine.InputSystem;
namespace Abyss.Player
{
    /// <summary>Dark Souls-style dodge roll (stamina, i-frames, committed direction) and BotW-style climb dash (Shift on a wall).</summary>
    public sealed partial class ThirdPersonClimbController : IEvasionState
    {
        private InputAction dodge;
        private bool dodging, dashing;
        private float dodgeTime, dodgeReadyAt, dashTime, dashReadyAt, dashDistance;
        private Vector3 dodgeDirection, planarVelocity;
        private Vector2 dashDirection;
        private bool exhausted;
        private float lastGroundedTime = float.NegativeInfinity, jumpBufferedAt = float.NegativeInfinity;

        /// <summary>Whether the explorer is rooted catching breath after running out of stamina on foot.</summary>
        public bool IsExhausted => exhausted;
        /// <summary>Current smoothed horizontal velocity (m/s).</summary>
        public Vector3 PlanarVelocity => planarVelocity;

        private void TickExhaustion(bool grounded)
        {
            if (!exhausted && grounded && mode == TraversalMode.Grounded && !dodging && stamina.IsDepleted)
            { exhausted = true; planarVelocity = Vector3.zero; events?.RaiseExhaustionChanged(true); }
            else if (exhausted && (stamina.Normalized >= balance.ExhaustRecoverFraction || mode != TraversalMode.Grounded || incapacitated))
            { exhausted = false; events?.RaiseExhaustionChanged(false); }
        }

        /// <summary>Whether a roll is in progress.</summary>
        public bool IsDodging => dodging;
        /// <summary>Whether a climb dash is in progress.</summary>
        public bool IsClimbDashing => dashing;
        /// <summary>True inside the roll's invulnerability window.</summary>
        public bool IsInvulnerable => dodging && dodgeTime >= balance.DodgeInvulnerableFrom && dodgeTime <= balance.DodgeInvulnerableTo;

        private void BindMobilityInput() => dodge = actions.FindAction("Gameplay/Dodge", false); // optional on pre-Batch-7 assets

        /// <summary>Starts a roll toward the camera-relative stick direction (or straight ahead); returns false if gated.</summary>
        public bool TryDodge(Vector3 worldDirection)
        {
            if (dodging || exhausted || mode != TraversalMode.Grounded || IsCrouched || incapacitated || menus || Time.time < dodgeReadyAt) return false;
            if (!stamina.TrySpend(balance.DodgeCost)) return false;
            worldDirection.y = 0f;
            dodgeDirection = worldDirection.sqrMagnitude > 0.01f ? worldDirection.normalized : transform.forward;
            dodging = true; dodgeTime = 0f;
            transform.rotation = Quaternion.LookRotation(dodgeDirection);
            events?.RaiseVibrationAction(VibrationAction.Jump, transform.position);
            events?.RaiseDodgeStarted(dodgeDirection);
            return true;
        }

        /// <summary>Starts a climb dash in wall-plane direction (x right, y up); returns false if gated.</summary>
        public bool TryClimbDash(Vector2 direction)
        {
            if (dashing || mode != TraversalMode.Climbing || incapacitated || menus || slipRemaining > 0f || Time.time < dashReadyAt) return false;
            if (!stamina.TrySpend(balance.ClimbDashCost * modifiers.ClimbJumpMultiplier)) return false;
            dashDirection = direction.sqrMagnitude > 0.04f ? direction.normalized : Vector2.up;
            dashDistance = Mathf.Lerp(balance.ClimbDashSideDistance, balance.ClimbDashDistance, Mathf.Abs(dashDirection.y));
            dashing = true; dashTime = 0f;
            events?.RaiseVibrationAction(VibrationAction.Jump, transform.position);
            events?.RaiseClimbDashed(dashDirection);
            return true;
        }

        private void ReadMobilityInput(Vector2 input)
        {
            if (menus || incapacitated) return;
            if (mode == TraversalMode.Grounded && dodge != null && dodge.WasPressedThisFrame())
            {
                Vector3 forward = cameraTransform.forward; forward.y = 0f; forward.Normalize();
                TryDodge(forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x);
            }
            // Shift on a wall dashes; Shift + down stays the Rapid Descent skill slide.
            if (mode == TraversalMode.Climbing && sprint.WasPressedThisFrame() && !(modifiers.HasRapidDescent && input.y < 0f)) TryClimbDash(input);
        }

        /// <summary>Roll ground speed: brisk start, settles at the end (integrates to exactly DodgeDistance).</summary>
        private float DodgeSpeed()
        {
            float p = Mathf.Clamp01(dodgeTime / balance.DodgeSeconds);
            return balance.DodgeDistance / balance.DodgeSeconds * 1.5f * (1f - p * p);
        }

        private void TickDodge(float dt)
        {
            if (!dodging) return;
            dodgeTime += dt;
            if (dodgeTime >= balance.DodgeSeconds || mode != TraversalMode.Grounded && mode != TraversalMode.Airborne) EndDodge();
        }

        private void EndDodge() { if (!dodging) return; dodging = false; dodgeReadyAt = Time.time + balance.DodgeCooldown; }

        /// <summary>Moves the climber along the wall during a dash; returns true while the dash owns movement.</summary>
        private bool MoveClimbDash(float dt)
        {
            if (!dashing) return false;
            stamina.SetContinuousDrain(0f, false);
            dashTime += dt;
            float p = Mathf.Clamp01(dashTime / balance.ClimbDashSeconds);
            float speed = 2f * (1f - p) * dashDistance / balance.ClimbDashSeconds; // fast launch easing into the catch
            Vector3 along = WallUp(wallNormal) * dashDirection.y + WallSide(wallNormal) * dashDirection.x;
            if (dashDirection.y > 0f && TryLedge()) { EndClimbDash(); return true; }
            if (!FollowWall(out RaycastHit hit)) { EndClimbDash(); ReleaseWall(); return true; }
            HoldWall(hit, dt);
            capsule.slopeLimit = dashDirection.y < -0.1f ? walkSlopeLimit : CapsuleFollowLimit; // same rule as climbing down
            Vector3 motion = along * (speed * dt) - wallNormal * HeldCorrection(dt, speed);
            CollisionFlags flags = dashDirection.y < 0f && motion.y < 0f ? DescendAlong(wallNormal, motion, true) : capsule.Move(motion);
            transform.rotation = WallFacing(wallNormal);
            if (dashDirection.y < 0f && LandedFromWall(flags))
            { EndClimbDash(); verticalSpeed = 0f; trackingFall = false; stamina.SetContinuousDrain(0f, true); events?.RaisePlayerLanded(0f); ChangeMode(TraversalMode.Grounded); return true; }
            if (dashTime >= balance.ClimbDashSeconds) EndClimbDash();
            return true;
        }

        private void EndClimbDash() { if (!dashing) return; dashing = false; dashReadyAt = Time.time + balance.ClimbDashCooldown; }

        private void ResetMobility()
        {
            dodging = dashing = false; dodgeTime = dashTime = 0f; planarVelocity = Vector3.zero; jumpBufferedAt = float.NegativeInfinity;
            if (exhausted) { exhausted = false; events?.RaiseExhaustionChanged(false); }
        }
    }
}
