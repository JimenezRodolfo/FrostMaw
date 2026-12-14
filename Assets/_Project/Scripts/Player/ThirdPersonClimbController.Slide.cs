using Abyss.Core;
using UnityEngine;

namespace Abyss.Player
{
    /// <summary>Ground contact and slope sliding. A stable ground sense (sphere contact plus a ring of rays, so low-poly
    /// creases read as one surface) keeps the feet on slopes while walking, tells standing from rubbing a wall, and turns
    /// steep ground into a momentum slide: gravity along the slope, snow friction and drag, steering across it, braking
    /// uphill, jumping off, a braking run-out on gentle ground. While sliding the capsule follows any facet, and if
    /// something really blocks it the slide gives control back instead of pinning the explorer.</summary>
    public sealed partial class ThirdPersonClimbController
    {
        private const float ProbeLift = 0.12f, RingRadius = 0.45f, RingHeight = 1f, RingLength = 2.4f, CapsuleFollowLimit = 89f;
        private static readonly Vector3[] Ring = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        private float walkSlopeLimit = 45f, walkStepOffset = 0.3f;
        private float steepTime, slideAirTime, wedgeTime, airTime, nextSpray;
        private Vector3 groundNormal = Vector3.up, groundContact = Vector3.up, slideNormal = Vector3.up, slideVelocity, stuckPoint;
        private const float RiseTolerance = 0.002f, FloorReach = 0.35f;
        private const int FootingMask = SurfaceMask | (1 << Constants.DefaultLayer) | (1 << Constants.InteractableLayer); // village floors, props and stations count as ground
        private static readonly Vector2[] Feet = { Vector2.zero, new Vector2(0.6f, 0f), new Vector2(-0.6f, 0f), new Vector2(0f, 0.6f), new Vector2(0f, -0.6f) };
        private float groundGap;
        private bool stuckArmed, onRock;
        private float rockTime;
        private Vector3 progressAnchor;
        private float progressTime;
        private int blockedWindows, wedgeNudges;
        private const int MaxWedgeNudges = 3;
        private const float WedgeNudge = 0.35f, WedgeFallLimit = -2f;

        /// <summary>Whether the explorer is sliding down a steep slope.</summary>
        public bool IsSliding => mode == TraversalMode.Sliding;
        /// <summary>Current slide velocity (world, m/s).</summary>
        public Vector3 SlideVelocity => slideVelocity;
        /// <summary>Smoothed normal of the slope being slid on.</summary>
        public Vector3 SlideNormal => slideNormal;
        /// <summary>Seconds since the feet last had real support.</summary>
        public float AirTime => airTime;

        private void CacheCapsuleLimits() { walkSlopeLimit = capsule.slopeLimit; walkStepOffset = capsule.stepOffset; }

        private void RestoreCapsuleLimits() { if (capsule == null) return; capsule.slopeLimit = walkSlopeLimit; capsule.stepOffset = walkStepOffset; }

        private void ResetSlide()
        {
            steepTime = slideAirTime = wedgeTime = airTime = progressTime = rockTime = 0f; blockedWindows = wedgeNudges = 0; stuckArmed = onRock = false;
            slideVelocity = Vector3.zero; slideNormal = groundNormal = Vector3.up;
        }

        /// <summary>Senses the surface under the capsule: gap to the nearest contact and a normal averaged over the feet.</summary>
        private bool SenseGround()
        {
            float bottom = capsule.radius, radius = bottom * 0.92f;
            Vector3 origin = transform.position + capsule.center + Vector3.down * (capsule.height * 0.5f - bottom) + Vector3.up * ProbeLift;
            float reach = ProbeLift + capsule.skinWidth + (bottom - radius) + balance.SlopeProbeDistance;
            int count = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, hits, reach, SurfaceMask, QueryTriggerInteraction.Ignore);
            float best = float.PositiveInfinity; Vector3 contact = Vector3.up, point = transform.position;
            for (int i = 0; i < count; i++)
                if (hits[i].distance > 0f && hits[i].distance < best) { best = hits[i].distance; contact = hits[i].normal; point = hits[i].point; }
            if (float.IsPositiveInfinity(best)) { groundGap = float.PositiveInfinity; groundContact = Vector3.up; return false; }
            groundGap = Mathf.Max(0f, best - ProbeLift - (bottom - radius) / Mathf.Max(0.25f, contact.y)); groundContact = contact;
            Vector3 sum = contact * 2f;
            for (int i = 0; i < Ring.Length; i++)
                if (Physics.Raycast(point + Ring[i] * RingRadius + Vector3.up * RingHeight, Vector3.down, out RaycastHit hit, RingLength, SurfaceMask, QueryTriggerInteraction.Ignore)
                    && hit.normal.y > 0.05f) sum += hit.normal;
            groundNormal = sum.sqrMagnitude > 1e-4f ? sum.normalized : contact;
            return true;
        }

        private float StartAngle => Mathf.Max(balance.SlopeStartAngle, walkSlopeLimit + 1f);

        /// <summary>Moves down along rock: out from the face, down, then the planned horizontal motion (and, when
        /// <paramref name="hug"/>, back onto the face). PhysX moves the vertical part of a step on its own and stops it on any
        /// contact facing even slightly up, so a capsule pressed on a wall that leans out hangs on it; clearing first by the drop
        /// (enough for any face too steep to stand on) lets it go down. The way back in stops at the rock: pushed into a
        /// gentler facet below, PhysX would slide the capsule up it and undo the descent.</summary>
        private CollisionFlags DescendAlong(Vector3 face, Vector3 motion, bool hug)
        {
            float drop = Mathf.Max(0f, -motion.y);
            Vector3 flat = motion; flat.y = 0f;
            Vector3 away = face; away.y = 0f; float h = away.magnitude;
            if (drop <= 0f || h < 1e-3f) return capsule.Move(motion);
            away /= h;
            float clear = drop + capsule.skinWidth * 1.5f, step = capsule.stepOffset;
            capsule.stepOffset = 0f; // a sideways move would otherwise lift the capsule and land it back on the face higher up
            CollisionFlags flags = capsule.Move(away * clear);
            flags |= capsule.Move(Vector3.down * drop);
            Vector3 back = hug ? flat - away * clear : flat;
            float inward = -Vector3.Dot(back, away);
            if (inward > 0f) { back += away * (inward - Mathf.Min(inward, FreeReach(-away, inward))); }
            if (back.sqrMagnitude > 1e-8f) flags |= capsule.Move(back);
            capsule.stepOffset = step;
            return flags;
        }

        /// <summary>How far the capsule can move along <paramref name="direction"/> (up to <paramref name="reach"/>) before
        /// it comes within its skin of rock.</summary>
        private float FreeReach(Vector3 direction, float reach)
        {
            float r = capsule.radius, skin = capsule.skinWidth, half = Mathf.Max(0f, capsule.height * 0.5f - r);
            Vector3 centre = transform.position + capsule.center;
            int count = Physics.CapsuleCastNonAlloc(centre + Vector3.down * half, centre + Vector3.up * half, r, direction, hits, reach + skin, SurfaceMask, QueryTriggerInteraction.Ignore);
            float free = reach;
            for (int i = 0; i < count; i++)
                if (hits[i].distance > 0f && !hits[i].collider.transform.IsChildOf(transform)) free = Mathf.Min(free, Mathf.Max(0f, hits[i].distance - skin));
            return free;
        }

        /// <summary>Whether the feet rest on walkable ground (the nearest contact or the floor right under the capsule).</summary>
        private bool HasWalkableSupport()
        {
            if (!SenseGround()) return false;
            return (groundGap <= balance.SlopeContactGap && Vector3.Angle(groundContact, Vector3.up) < StartAngle) || FloorUnderFeet();
        }

        /// <summary>Walkable floor within a short reach under the feet (centre and four points across the capsule base).</summary>
        private bool FloorUnderFeet()
        {
            float walkable = Mathf.Cos(StartAngle * Mathf.Deg2Rad), r = capsule.radius;
            Vector3 feet = transform.position + capsule.center + Vector3.down * (capsule.height * 0.5f);
            for (int i = 0; i < Feet.Length; i++)
            {
                Vector3 origin = feet + new Vector3(Feet[i].x * r, ProbeLift + capsule.skinWidth, Feet[i].y * r);
                if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, ProbeLift + capsule.skinWidth + FloorReach, FootingMask, QueryTriggerInteraction.Ignore) && hit.normal.y >= walkable) return true;
            }
            return false;
        }

        /// <summary>After the free move: keeps the feet on walkable slopes, starts slides, and decides standing vs airborne.</summary>
        private bool ResolveGround(Vector3 moved, float dt, out bool standing)
        {
            bool sensed = SenseGround();
            float slope = sensed ? Vector3.Angle(groundNormal, Vector3.up) : 0f;
            standing = capsule.isGrounded;
            if (!standing && mode == TraversalMode.Grounded && verticalSpeed <= 0f && sensed && slope < StartAngle)
            {
                float reach = Mathf.Min(balance.GroundStickDistance, 0.1f + moved.magnitude * 1.3f); // what this frame's stride can drop on a walkable slope
                if (groundGap <= reach) { capsule.Move(Vector3.down * (groundGap + capsule.skinWidth)); standing = capsule.isGrounded; }
            }
            if (stuckArmed && (transform.position - stuckPoint).sqrMagnitude > balance.SlopeRearmDistance * balance.SlopeRearmDistance) stuckArmed = false;
            bool steep = sensed && groundGap <= balance.SlopeContactGap && slope >= StartAngle && slope <= balance.SlopeWallAngle;
            if (steep && !stuckArmed && !dodging && !exhausted && !menus && !incapacitated && verticalSpeed <= 1f)
            {
                steepTime += dt;
                if (steepTime >= balance.SlopeEnterSeconds) { StartSlide(); return true; }
            }
            else steepTime = 0f;
            if (standing && sensed && slope > balance.SlopeWallAngle) standing = false; // rubbing a wall is not standing on it
            // PhysX reads any contact facing even slightly up as ground: resting on a wall face with no floor in reach is not standing
            if (standing && sensed && Vector3.Angle(groundContact, Vector3.up) > balance.SlopeWallAngle && !FloorUnderFeet()) standing = false;
            // held up by rock rather than ground (a jump that ends against a cliff): no step-ups or jumps from it, and after a
            // moment the explorer lets go and slides off instead of standing on the face
            onRock = standing && !steep && !FloorUnderFeet() && !(sensed && groundGap <= balance.SlopeContactGap && Vector3.Angle(groundContact, Vector3.up) < StartAngle);
            rockTime = onRock ? rockTime + dt : 0f;
            if (rockTime > balance.RockStandSeconds) standing = false;
            if (!standing && capsule.velocity.sqrMagnitude < 0.04f && sensed && groundGap <= balance.SlopeContactGap)
            {
                wedgeTime += dt;
                verticalSpeed = Mathf.Max(verticalSpeed, WedgeFallLimit); // no fall speed builds up while pinned
                if (wedgeTime >= balance.WedgeSeconds)
                {
                    bool rockContact = Vector3.Angle(groundContact, Vector3.up) >= StartAngle && !FloorUnderFeet();
                    Vector3 away = rockContact ? groundContact : groundNormal; away.y = 0f;
                    if ((slope >= StartAngle || rockContact) && wedgeNudges < MaxWedgeNudges && away.sqrMagnitude > 0.01f)
                    { wedgeNudges++; wedgeTime = 0f; capsule.Move(away.normalized * WedgeNudge); } // popped out of the crack so the fall or slide carries on
                    else standing = true; // nowhere to go: let the player walk, jump or grab out
                }
            }
            else if (standing) { wedgeTime = 0f; if (slope < StartAngle) wedgeNudges = 0; }
            airTime = standing ? 0f : airTime + dt;
            return false;
        }

        private void StartSlide()
        {
            slideNormal = groundNormal;
            float fall = trackingFall ? Mathf.Max(0f, fallPeakY - transform.position.y) : 0f;
            Vector3 carried = Vector3.ProjectOnPlane(planarVelocity + impulse + Vector3.up * verticalSpeed, slideNormal);
            float along = Vector3.Dot(carried, Downhill(slideNormal));
            slideVelocity = along >= balance.SlopeMinSpeed ? carried : Downhill(slideNormal) * balance.SlopeMinSpeed;
            steepTime = slideAirTime = wedgeTime = airTime = progressTime = 0f; blockedWindows = wedgeNudges = 0; progressAnchor = transform.position; verticalSpeed = 0f; impulse = Vector3.zero;
            SetCrouch(false);
            ChangeMode(TraversalMode.Sliding);
            trackingFall = false; fallPeakY = transform.position.y;
            if (fall > 0.5f) events?.RaisePlayerLanded(fall); // a long drop onto a slope still hurts; the slide takes over the animation
        }

        private Vector3 Downhill(Vector3 normal)
        {
            Vector3 downhill = Vector3.ProjectOnPlane(Vector3.down, normal);
            return downhill.sqrMagnitude > 1e-5f ? downhill.normalized : transform.forward;
        }

        private void MoveSlide(Vector2 input, bool jumping, float dt)
        {
            stamina.SetContinuousDrain(0f, false);
            bool contact = SenseGround() && groundGap <= balance.SlopeContactGap;
            if (contact) { slideNormal = Vector3.Slerp(slideNormal, groundNormal, 1f - Mathf.Exp(-balance.SlopeNormalSharpness * dt)).normalized; slideAirTime = 0f; }
            else slideAirTime += dt;
            if (jumping && stamina.TrySpend(balance.JumpCost))
            {
                Vector3 away = slideNormal; away.y = 0f;
                EndSlide(TraversalMode.Airborne);
                planarVelocity += away * balance.SlopeJumpPush;
                verticalSpeed = Mathf.Sqrt(-2f * balance.Gravity * balance.JumpHeight);
                events?.RaiseVibrationAction(VibrationAction.Jump, transform.position);
                return;
            }
            if (slideAirTime > balance.SlopeAirGrace || (contact && Vector3.Angle(groundNormal, Vector3.up) > balance.SlopeWallAngle + 4f)) { EndSlide(TraversalMode.Airborne); return; } // off the lip

            float angle = Vector3.Angle(slideNormal, Vector3.up) * Mathf.Deg2Rad, g = -balance.Gravity;
            Vector3 downhill = Downhill(slideNormal), across = Vector3.Cross(slideNormal, downhill).normalized;
            Vector3 forward = cameraTransform.forward; forward.y = 0f; forward.Normalize();
            Vector3 wish = forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x;
            float speed = slideVelocity.magnitude;
            Vector3 v = Vector3.ProjectOnPlane(slideVelocity, slideNormal);
            if (v.sqrMagnitude > 1e-4f) v = v.normalized * speed; // the surface turns the slide, it does not eat its speed
            v += downhill * (g * Mathf.Sin(angle) * dt);
            bool runout = angle * Mathf.Rad2Deg < balance.SlopeRunoutAngle;
            speed = v.magnitude;
            if (speed > 0.001f)
            {
                float resistance = g * Mathf.Cos(angle) * balance.SlopeFriction + balance.SlopeDrag * speed * speed
                    + Mathf.Max(0f, -Vector3.Dot(wish, downhill)) * balance.SlopeBrake + (runout ? balance.SlopeRunoutBrake : 0f);
                v *= Mathf.Max(0f, speed - resistance * dt) / speed;
            }
            float steer = Vector3.Dot(wish, across);
            v += across * (steer * balance.SlopeSteer * dt);
            if (Mathf.Abs(steer) < 0.1f) v -= across * (Vector3.Dot(v, across) * (1f - Mathf.Exp(-balance.SlopeSideDamping * dt)));
            v = Vector3.ClampMagnitude(v, balance.SlopeMaxSpeed);
            if (contact && !runout && v.sqrMagnitude < balance.SlopeMinSpeed * balance.SlopeMinSpeed) v = v.sqrMagnitude > 0.01f ? (v.normalized + downhill).normalized * balance.SlopeMinSpeed : downhill * balance.SlopeMinSpeed;
            if (contact && runout && v.magnitude <= balance.SlopeExitSpeed) { slideVelocity = v; EndSlide(TraversalMode.Grounded); return; } // back on foot, momentum kept
            verticalSpeed = contact ? 0f : verticalSpeed + balance.Gravity * dt; // short hops over bumps keep falling
            slideVelocity = v;

            Vector3 before = transform.position;
            // the hold-down is purely vertical: any push into the hill has a horizontal part that makes the capsule climb it
            capsule.Move((v + Vector3.down * (contact ? balance.SlopeStick : 0f) + Vector3.up * verticalSpeed) * dt);
            if (contact && SenseGround() && groundGap > capsule.skinWidth * 2f && groundGap <= Mathf.Min(balance.GroundStickDistance, 0.08f + v.magnitude * dt * 1.4f)
                && Vector3.Angle(groundNormal, Vector3.up) <= balance.SlopeWallAngle) capsule.Move(Vector3.down * groundGap); // ride over convex creases
            Vector3 real = (transform.position - before) / dt;
            float realSpeed = real.magnitude;
            if (realSpeed < v.magnitude * 0.7f) slideVelocity = Vector3.Lerp(v, real, 0.6f); // deflected by a rock or trunk: carry on where it pushed us
            progressTime += dt;
            if (progressTime >= balance.SlopeStuckSeconds * 0.6f) // judged on net travel: jittering in place never counts as sliding
            {
                float travelled = (transform.position - progressAnchor).magnitude, descended = progressAnchor.y - transform.position.y;
                bool blocked = travelled < balance.SlopeStuckSpeed * progressTime || (!runout && descended < 0.05f);
                blockedWindows = blocked ? blockedWindows + 1 : 0;
                progressAnchor = transform.position; progressTime = 0f;
                if (blockedWindows >= 2) { stuckPoint = transform.position; stuckArmed = true; slideVelocity = Vector3.zero; EndSlide(TraversalMode.Grounded); return; } // really blocked: hand control back
            }
            Vector3 face = slideVelocity; face.y = 0f;
            if (face.sqrMagnitude > 0.25f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face), 1f - Mathf.Exp(-balance.TurnSpeed * 0.6f * dt));
            trackingFall = false; fallPeakY = transform.position.y; // controlled descent: no fall height while in contact
            if (contact && realSpeed > 1.5f && Time.time >= nextSpray)
            {
                nextSpray = Time.time + balance.SlopeSprayInterval;
                events?.RaiseSlideSpray(transform.position, Mathf.Clamp01(realSpeed / balance.SlopeMaxSpeed));
            }
        }

        private void EndSlide(TraversalMode next)
        {
            planarVelocity = slideVelocity; planarVelocity.y = 0f;
            verticalSpeed = next == TraversalMode.Grounded ? -balance.GroundSnapSpeed : slideVelocity.y;
            steepTime = slideAirTime = airTime = progressTime = 0f; blockedWindows = 0;
            ChangeMode(next);
        }
    }
}
