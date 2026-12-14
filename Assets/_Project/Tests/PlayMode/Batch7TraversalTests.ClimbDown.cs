using System.Collections;
using System.Reflection;
using System.Text;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.EditorTools.World;
using Abyss.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Abyss.Tests
{
    /// <summary>Climbing down the real terrain (holding back until the feet reach walkable ground) and jumping at walls
    /// without holding grab, which must never carry the explorer up the face by itself.</summary>
    public sealed partial class Batch7TraversalTests
    {
        /// <summary>Holding down on any climbable terrain keeps the climber moving until walkable ground or a real lip.</summary>
        [UnityTest, Timeout(1500000)]
        public IEnumerator ClimbingDownSteepTerrainWithoutSnagging()
        {
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare();
            System.Random random = new System.Random(9393);
            int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer);
            int solid = mask | (1 << Constants.DefaultLayer);
            StaminaComponent stamina = movement.GetComponent<StaminaComponent>();
            CharacterController body = movement.GetComponent<CharacterController>();
            int slips = 0; System.Action onSlip = () => slips++;
            GameBootstrap.Instance.Events.ClimbSlipped += onSlip;
            StringBuilder log = new StringBuilder("spot | layer | angle | outcome | drop m | snag s | detail\n");
            int spots = 0, noGrab = 0, snagged = 0, landed = 0, lostWall = 0, shots = 0;
            for (int attempt = 0; attempt < 9000 && spots < 40; attempt++)
            {
                int k = random.Next(0, AbyssCrater.TerraceY.Length);
                if (AbyssCrater.IsFirstUnderRoof(k)) continue;
                int layer = AbyssCrater.LayerAt(AbyssCrater.TerraceY[k]);
                if (spots < 20 && layer > 1) continue;
                int segment = AbyssCrater.CliffSegment(k), rows = AbyssCrater.SegmentRows[segment];
                int row = AbyssWorldGenerator.SegmentStart(segment) + 1 + random.Next(0, Mathf.Max(1, rows - 2)), column = random.Next(0, AbyssCrater.Columns);
                Vector3 probe = AbyssWorldGenerator.Grid(row, column);
                Vector3 estimate = Vector3.Cross(AbyssWorldGenerator.Grid(row, column + 1) - AbyssWorldGenerator.Grid(row, column - 1), AbyssWorldGenerator.Grid(row + 1, column) - AbyssWorldGenerator.Grid(row - 1, column));
                if (estimate.y < 0f) estimate = -estimate;
                float estimated = Vector3.Angle(estimate, Vector3.up);
                if (estimated < 50f || estimated > 88f) continue;
                Vector3 outward = estimate; outward.y = 0f; outward.Normalize();
                movement.enabled = false; Keys();
                Teleport(probe + outward * 3f + Vector3.up * 1.5f); yield return Ready(); yield return null; Physics.SyncTransforms();
                if (!Physics.Raycast(probe + outward * 4f + Vector3.up * 1f, -outward, out RaycastHit hit, 8f, mask, QueryTriggerInteraction.Ignore)) continue;
                float angle = Vector3.Angle(hit.normal, Vector3.up);
                if (angle < 50f || angle > 92f || Vector3.Dot(hit.normal, outward) < 0.3f) continue;
                Vector3 n = hit.normal, wallUp = Vector3.ProjectOnPlane(Vector3.up, n).normalized;
                Vector3 feet = hit.point + n * 0.55f - wallUp * 0.8f;
                float r = body.radius;
                if (Physics.CheckCapsule(feet + Vector3.up * (r + 0.05f), feet + Vector3.up * (body.height - r), r, solid, QueryTriggerInteraction.Ignore)) continue;
                spots++;
                Vector3 face = -n; face.y = 0f;
                Teleport(feet); movement.transform.rotation = Quaternion.LookRotation(face.normalized);
                movement.enabled = true;
                GameBootstrap.Instance.Events.RaisePlayerTeleported(feet); RegrabField.SetValue(movement, 0f);
                stamina.SetCurrent(100f);
                if (!movement.TryGrabWall()) { noGrab++; log.AppendLine(spots + " k" + k + " | " + layer + " | " + angle.ToString("F0") + " | NO GRAB | - | - | n " + n.ToString("F2")); continue; }
                rig.SetView(Quaternion.LookRotation(face).eulerAngles.y, 10f);
                float startY = movement.transform.position.y, t = 0f, snag = 0f, worstSnag = 0f, window = 0f; int slipsAtStart = slips;
                Vector3 windowStart = movement.transform.position; string detail = string.Empty;
                Keys(Key.S);
                while (t < 10f)
                {
                    yield return null;
                    float dt = Time.deltaTime; t += dt; window += dt; stamina.SetCurrent(100f);
                    if (movement.Mode != TraversalMode.Climbing) break;
                    if (window >= 0.5f)
                    {
                        bool still = (movement.transform.position - windowStart).magnitude < 0.12f && slips == slipsAtStart;
                        snag = still ? snag + window : 0f;
                        if (still && worstSnag == 0f) detail = Describe(body, solid);
                        worstSnag = Mathf.Max(worstSnag, snag);
                        if (still && shots < 4 && snag >= 1f) { shots++; CaptureView("climb_down_snag_" + spots + ".png"); }
                        window = 0f; windowStart = movement.transform.position; slipsAtStart = slips;
                    }
                    if (snag >= 2f) break;
                }
                string lost = movement.Mode == TraversalMode.Climbing ? string.Empty : Describe(body, solid);
                Keys();
                float drop = startY - movement.transform.position.y;
                string outcome;
                if (worstSnag >= 1f) { outcome = "SNAG"; snagged++; }
                else if (movement.Mode == TraversalMode.Grounded) { outcome = "landed"; landed++; }
                else if (movement.Mode == TraversalMode.Climbing) outcome = "climbing";
                else
                {
                    float releaseY = movement.transform.position.y, wait = 0f;
                    while (wait < 1.5f && movement.Mode == TraversalMode.Airborne) { yield return null; wait += Time.deltaTime; }
                    float settled = releaseY - movement.transform.position.y;
                    if (settled < 0.6f && movement.Mode != TraversalMode.Airborne) { outcome = "stepped down"; landed++; }
                    else { outcome = "LOST WALL"; lostWall++; }
                    detail = "then " + movement.Mode + " drop " + settled.ToString("F1") + " | " + lost;
                }
                log.AppendLine(spots + " k" + k + " | " + layer + " | " + angle.ToString("F0") + " | " + outcome + " | " + drop.ToString("F1") + " | " + worstSnag.ToString("F1") + " | " + detail);
                movement.ReleaseWall();
            }
            GameBootstrap.Instance.Events.ClimbSlipped -= onSlip;
            log.AppendLine("spots " + spots + ", no grab " + noGrab + ", snagged down " + snagged + ", lost wall " + lostWall + ", landed " + landed + ", slips " + slips);
            Report("traversal_climb_down.txt", log.ToString());
            Assert.That(spots, Is.GreaterThanOrEqualTo(25), log.ToString());
            Assert.That(noGrab, Is.EqualTo(0), log.ToString());
            Assert.That(snagged, Is.EqualTo(0), log.ToString());
            Assert.That(lostWall, Is.LessThanOrEqualTo(spots / 10), log.ToString());
        }

        /// <summary>Jumping at a cliff from the ground below it and pushing into it, without grab, rises no higher than the jump.</summary>
        [UnityTest, Timeout(1500000)]
        public IEnumerator JumpingAtAWallNeverClimbsItByItself()
        {
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare();
            System.Random random = new System.Random(5151);
            int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer);
            int solid = mask | (1 << Constants.DefaultLayer);
            StaminaComponent stamina = movement.GetComponent<StaminaComponent>();
            CharacterController body = movement.GetComponent<CharacterController>();
            GameBalanceSO balance = (GameBalanceSO)BalanceField.GetValue(movement);
            StringBuilder log = new StringBuilder("spot | layer | angle | rise m | modes | detail\n");
            int spots = 0, climbedAlone = 0;
            for (int attempt = 0; attempt < 12000 && spots < 30; attempt++)
            {
                int k = random.Next(0, AbyssCrater.TerraceY.Length);
                if (AbyssCrater.IsFirstUnderRoof(k)) continue;
                int layer = AbyssCrater.LayerAt(AbyssCrater.TerraceY[k]);
                if (spots < 15 && layer > 1) continue;
                int segment = AbyssCrater.CliffSegment(k), rows = AbyssCrater.SegmentRows[segment];
                int row = AbyssWorldGenerator.SegmentStart(segment) + random.Next(0, Mathf.Max(1, rows)), column = random.Next(0, AbyssCrater.Columns);
                Vector3 probe = AbyssWorldGenerator.Grid(row, column);
                Vector3 estimate = Vector3.Cross(AbyssWorldGenerator.Grid(row, column + 1) - AbyssWorldGenerator.Grid(row, column - 1), AbyssWorldGenerator.Grid(row + 1, column) - AbyssWorldGenerator.Grid(row - 1, column));
                if (estimate.y < 0f) estimate = -estimate;
                float estimated = Vector3.Angle(estimate, Vector3.up);
                if (estimated < 46f || estimated > 90f) continue;
                Vector3 outward = estimate; outward.y = 0f; outward.Normalize();
                movement.enabled = false; Keys();
                Teleport(probe + outward * 3f + Vector3.up * 1.5f); yield return Ready(); yield return null; Physics.SyncTransforms();
                // ground at the foot of the face: walkable, within reach of a run-up jump
                Vector3 stand = default; bool found = false; RaycastHit wall = default;
                for (float back = 1.2f; back <= 3.2f && !found; back += 0.5f)
                {
                    if (!Physics.Raycast(probe + outward * back + Vector3.up * 1.5f, Vector3.down, out RaycastHit floor, 6f, mask, QueryTriggerInteraction.Ignore)) continue;
                    if (floor.normal.y < Mathf.Cos(40f * Mathf.Deg2Rad)) continue;
                    if (!Physics.Raycast(floor.point + Vector3.up * 1.2f, -outward, out wall, back + 1.5f, mask, QueryTriggerInteraction.Ignore)) continue;
                    float wallAngle = Vector3.Angle(wall.normal, Vector3.up);
                    if (wallAngle < 50f || wall.distance < 0.6f || wall.distance > 2.2f) continue;
                    Vector3 feet = floor.point + Vector3.up * 0.05f; float r = body.radius;
                    if (Physics.CheckCapsule(feet + Vector3.up * (r + 0.1f), feet + Vector3.up * (body.height - r), r, solid, QueryTriggerInteraction.Ignore)) continue;
                    stand = feet; found = true;
                }
                if (!found) continue;
                spots++;
                Vector3 face = -wall.normal; face.y = 0f; face.Normalize();
                Teleport(stand); movement.transform.rotation = Quaternion.LookRotation(face);
                movement.enabled = true; GameBootstrap.Instance.Events.RaisePlayerTeleported(stand); RegrabField.SetValue(movement, 0f);
                rig.SetView(Quaternion.LookRotation(face).eulerAngles.y, 10f);
                float settle = 0f; while (settle < 1f && movement.Mode != TraversalMode.Grounded) { yield return null; settle += Time.deltaTime; }
                stamina.SetCurrent(100f);
                int rockFrames = 0;
                float startY = movement.transform.position.y, top = startY, rockTop = startY, t = 0f; StringBuilder modes = new StringBuilder(movement.Mode.ToString()); TraversalMode last = movement.Mode;
                Keys(Key.W, Key.Space); yield return null; Keys(Key.W);
                while (t < 3f)
                {
                    yield return null; t += Time.deltaTime; stamina.SetCurrent(100f);
                    top = Mathf.Max(top, movement.transform.position.y);
                    if (movement.Mode != last) { last = movement.Mode; modes.Append('>').Append(last); }
                    bool onFace = (movement.Mode == TraversalMode.Grounded || movement.Mode == TraversalMode.Sliding) && !WalkableUnderFeet(body, solid);
                    if (onFace) { rockTop = Mathf.Max(rockTop, movement.transform.position.y); if (movement.Mode == TraversalMode.Grounded && rockFrames++ == 0) modes.Append("(on rock)"); } // held up by the face itself
                    if (t > 0.6f && t < 0.7f) { Keys(Key.W, Key.Space); yield return null; t += Time.deltaTime; Keys(Key.W); } // a second jump against the face
                }
                Keys();
                float rise = top - startY;
                // jumping onto a real step, or hopping off a slide, is fine; gaining footing on the face above a jump's reach is the bug
                float held = rockTop - startY;
                bool alone = held > balance.JumpHeight + 0.6f || last == TraversalMode.Climbing || last == TraversalMode.Ledge;
                if (alone) climbedAlone++;
                log.AppendLine(spots + " k" + k + " | " + layer + " | " + Vector3.Angle(wall.normal, Vector3.up).ToString("F0") + " | " + rise.ToString("F2") + " / held " + held.ToString("F2") + " | " + modes + " | " + (alone ? "CLIMBED " + Describe(body, solid) : string.Empty));
                movement.ReleaseWall();
            }
            log.AppendLine("spots " + spots + ", climbed by itself " + climbedAlone + ", jump height " + balance.JumpHeight);
            Report("traversal_wall_jump.txt", log.ToString());
            Assert.That(spots, Is.GreaterThanOrEqualTo(12), log.ToString());
            Assert.That(climbedAlone, Is.EqualTo(0), log.ToString());
        }

        /// <summary>Walkable floor right under the capsule base (centre and four points across it).</summary>
        private static bool WalkableUnderFeet(CharacterController body, int mask)
        {
            Vector3 feet = body.transform.position + body.center + Vector3.down * (body.height * 0.5f);
            float r = body.radius * 0.6f, walkable = Mathf.Cos(46f * Mathf.Deg2Rad);
            Vector3[] offsets = { Vector3.zero, Vector3.right * r, Vector3.left * r, Vector3.forward * r, Vector3.back * r };
            foreach (Vector3 o in offsets)
                if (Physics.Raycast(feet + o + Vector3.up * 0.15f, Vector3.down, out RaycastHit hit, 0.5f, mask, QueryTriggerInteraction.Ignore) && hit.normal.y >= walkable) return true;
            return false;
        }
    }
}
