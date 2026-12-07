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
using Object = UnityEngine.Object;

namespace Abyss.Tests
{
    /// <summary>Climbing on the real terrain: grabs steep facets all over the abyss (half of them in the first two layers)
    /// and holds up, then sideways, measuring where the climber snags (holds the stick and does not move), lets go
    /// without reaching a top, or tops out.</summary>
    public sealed partial class Batch7TraversalTests
    {
        private static readonly FieldInfo RegrabField = typeof(ThirdPersonClimbController).GetField("regrabTime", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo BalanceField = typeof(ThirdPersonClimbController).GetField("balance", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>Holding up (then sideways) on any climbable terrain keeps the climber moving until a top or a real lip.</summary>
        [UnityTest, Timeout(1500000)]
        public IEnumerator ClimbingScalesSteepTerrainWithoutSnagging()
        {
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare();
            System.Random random = new System.Random(7171);
            int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer);
            int solid = mask | (1 << Constants.DefaultLayer);
            StaminaComponent stamina = movement.GetComponent<StaminaComponent>();
            CharacterController body = movement.GetComponent<CharacterController>();
            int slips = 0; System.Action onSlip = () => slips++;
            GameBootstrap.Instance.Events.ClimbSlipped += onSlip;
            StringBuilder log = new StringBuilder("spot | layer | angle | outcome | gain m | snag s | side m | side snag s | detail\n");
            int spots = 0, noGrab = 0, snaggedUp = 0, snaggedSide = 0, topped = 0, lostWall = 0, shots = 0;
            for (int attempt = 0; attempt < 9000 && spots < 40; attempt++)
            {
                int k = random.Next(0, AbyssCrater.TerraceY.Length);
                if (AbyssCrater.IsFirstUnderRoof(k)) continue;
                int layer = AbyssCrater.LayerAt(AbyssCrater.TerraceY[k]);
                if (spots < 20 && layer > 1) continue; // half the spots where the tutorial asks for the first climbs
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
                if (Physics.CheckCapsule(feet + Vector3.up * (r + 0.05f), feet + Vector3.up * (body.height - r), r, solid, QueryTriggerInteraction.Ignore)) continue; // no room to hang here
                spots++;
                Vector3 face = -n; face.y = 0f;
                Teleport(feet); movement.transform.rotation = Quaternion.LookRotation(face.normalized);
                movement.enabled = true;
                GameBootstrap.Instance.Events.RaisePlayerTeleported(feet); RegrabField.SetValue(movement, 0f);
                stamina.SetCurrent(100f);
                if (!movement.TryGrabWall()) { noGrab++; log.AppendLine(spots + " k" + k + " | " + layer + " | " + angle.ToString("F0") + " | NO GRAB | - | - | - | - | n " + n.ToString("F2")); continue; }
                rig.SetView(Quaternion.LookRotation(face).eulerAngles.y, 10f);
                float startY = movement.transform.position.y, t = 0f, snag = 0f, worstSnag = 0f, window = 0f; bool ledge = false; int slipsAtStart = slips;
                Vector3 windowStart = movement.transform.position, previous = windowStart; float path = 0f; string detail = string.Empty;
                Keys(Key.W);
                while (t < 9f)
                {
                    yield return null;
                    float dt = Time.deltaTime; t += dt; window += dt; stamina.SetCurrent(100f);
                    path += (movement.transform.position - previous).magnitude; previous = movement.transform.position;
                    if (movement.Mode == TraversalMode.Ledge) ledge = true;
                    if (movement.Mode != TraversalMode.Climbing && movement.Mode != TraversalMode.Ledge) break;
                    if (window >= 0.5f)
                    {
                        bool still = movement.Mode == TraversalMode.Climbing && (movement.transform.position - windowStart).magnitude < 0.12f && slips == slipsAtStart;
                        snag = still ? snag + window : 0f;
                        if (still && worstSnag == 0f) detail = "path " + path.ToString("F2") + " " + Describe(body, solid);
                        worstSnag = Mathf.Max(worstSnag, snag);
                        if (still && shots < 4 && snag >= 1f) { shots++; CaptureView("climb_snag_" + spots + ".png"); }
                        window = 0f; windowStart = movement.transform.position; slipsAtStart = slips; path = 0f;
                    }
                    if (snag >= 2f) break; // clearly stuck
                }
                string lost = movement.Mode == TraversalMode.Climbing || movement.Mode == TraversalMode.Ledge ? string.Empty : Describe(body, solid);
                Keys();
                float gain = movement.transform.position.y - startY, releaseY = movement.transform.position.y;
                string outcome;
                if (worstSnag >= 1f) { outcome = "SNAG"; snaggedUp++; }
                else if (ledge) { outcome = "top"; topped++; }
                else if (movement.Mode == TraversalMode.Climbing) outcome = "climbing";
                else
                {
                    bool standingAbove = movement.Mode == TraversalMode.Grounded && gain > 0.5f;
                    if (standingAbove) { outcome = "walked off top"; topped++; }
                    else
                    {
                        float wait = 0f; while (wait < 1.5f && movement.Mode == TraversalMode.Airborne) { yield return null; wait += Time.deltaTime; }
                        float settledDrop = releaseY - movement.transform.position.y;
                        if (settledDrop < 0.6f && movement.Mode != TraversalMode.Airborne) { outcome = "stepped onto top"; topped++; }
                        else { outcome = "LOST WALL"; lostWall++; }
                        detail = "then " + movement.Mode + " drop " + settledDrop.ToString("F1") + " | " + lost;
                    }
                }
                float side = 0f, sideSnag = 0f;
                if (movement.Mode == TraversalMode.Climbing && outcome != "SNAG")
                {
                    Vector3 sideStart = movement.transform.position; float st = 0f, sw = 0f, run = 0f; Vector3 ws = sideStart; int ss = slips;
                    Keys(Key.D);
                    while (st < 3f && movement.Mode == TraversalMode.Climbing)
                    {
                        yield return null;
                        float dt = Time.deltaTime; st += dt; sw += dt; stamina.SetCurrent(100f);
                        if (sw >= 0.5f)
                        {
                            bool still = (movement.transform.position - ws).magnitude < 0.12f && slips == ss;
                            run = still ? run + sw : 0f; sideSnag = Mathf.Max(sideSnag, run);
                            if (still && string.IsNullOrEmpty(detail)) detail = "side " + Describe(body, solid);
                            sw = 0f; ws = movement.transform.position; ss = slips;
                        }
                    }
                    Keys();
                    side = Vector3.ProjectOnPlane(movement.transform.position - sideStart, Vector3.up).magnitude;
                    if (sideSnag >= 1f) snaggedSide++;
                }
                log.AppendLine(spots + " k" + k + " | " + layer + " | " + angle.ToString("F0") + " | " + outcome + " | " + gain.ToString("F1") + " | " + worstSnag.ToString("F1") + " | " + side.ToString("F1") + " | " + sideSnag.ToString("F1") + " | " + detail);
                movement.ReleaseWall();
            }
            GameBootstrap.Instance.Events.ClimbSlipped -= onSlip;
            log.AppendLine("spots " + spots + ", no grab " + noGrab + ", snagged up " + snaggedUp + ", snagged sideways " + snaggedSide + ", lost wall " + lostWall + ", topped " + topped + ", slips " + slips);
            Report("traversal_climb.txt", log.ToString());
            Assert.That(spots, Is.GreaterThanOrEqualTo(25), log.ToString());
            Assert.That(noGrab, Is.EqualTo(0), log.ToString());
            Assert.That(snaggedUp, Is.EqualTo(0), log.ToString());
            Assert.That(snaggedSide, Is.LessThanOrEqualTo(spots / 20), log.ToString());
            Assert.That(lostWall, Is.LessThanOrEqualTo(spots / 20), log.ToString());
        }

        /// <summary>What holds the climber: last collision flags, wall normal and the solids touching the capsule.</summary>
        private string Describe(CharacterController body, int solid)
        {
            Transform t = movement.transform; float r = body.radius + 0.06f;
            Collider[] touching = Physics.OverlapCapsule(t.position + Vector3.up * r, t.position + Vector3.up * (body.height - r), r, solid, QueryTriggerInteraction.Ignore);
            StringBuilder s = new StringBuilder("flags " + body.collisionFlags + " n " + movement.WallNormal.ToString("F2") + " pos " + t.position.ToString("F1") + " touching");
            foreach (Collider c in touching) if (!c.transform.IsChildOf(t)) s.Append(' ').Append(c.name).Append('/').Append(LayerMask.LayerToName(c.gameObject.layer));
            s.Append(" any-layer");
            foreach (Collider c in Physics.OverlapCapsule(t.position + Vector3.up * r, t.position + Vector3.up * (body.height - r), r, ~(1 << Constants.PlayerLayer), QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(t) && (solid & (1 << c.gameObject.layer)) == 0) s.Append(' ').Append(c.name).Append('/').Append(LayerMask.LayerToName(c.gameObject.layer));
            if (Physics.Raycast(t.position + Vector3.up * (body.height - 0.1f), Vector3.up, out RaycastHit lid, 1.5f, solid, QueryTriggerInteraction.Ignore))
                s.Append(" lid ").Append(lid.distance.ToString("F2")).Append(" n ").Append(lid.normal.ToString("F2"));
            GameBalanceSO balance = (GameBalanceSO)BalanceField.GetValue(movement);
            for (int level = 0; level < 3; level++) // what each wall probe sees along the last wall normal
            {
                float height = Mathf.Lerp(balance.WallProbeHeight, balance.WallProbeLowHeight, level / 2f);
                s.Append(" | L").Append(level).Append(':');
                foreach (RaycastHit h in Physics.SphereCastAll(t.position + Vector3.up * height, balance.WallProbeRadius, -movement.WallNormal, balance.WallProbeDistance + 0.6f, solid, QueryTriggerInteraction.Ignore))
                    if (!h.collider.transform.IsChildOf(t)) s.Append(' ').Append(h.distance.ToString("F2")).Append('@').Append(h.normal.y.ToString("F2")).Append(h.collider.gameObject.layer == Constants.GroundLayer ? "g" : h.collider.gameObject.layer == Constants.ClimbableLayer ? "c" : "d");
            }
            Vector3 into = -movement.WallNormal; into.y = 0f; into.Normalize();
            s.Append(" | ledge:");
            foreach (RaycastHit h in Physics.RaycastAll(t.position + Vector3.up * balance.LedgeHeight + into * balance.LedgeReach, Vector3.down, balance.LedgeHeight + 1f, solid, QueryTriggerInteraction.Ignore))
                s.Append(' ').Append((h.point.y - t.position.y).ToString("F2")).Append('@').Append(h.normal.y.ToString("F2"));
            return s.ToString();
        }
    }
}
