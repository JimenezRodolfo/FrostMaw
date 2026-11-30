using System;
using System.Collections.Generic;
using Abyss.Core;
using Abyss.EditorTools.World;
using Abyss.Systems;
using Abyss.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private struct PyramidSite { public Vector3 Foot; public float Base, Height, Yaw; public int Tiers; }
        private struct RuinQuarter { public Vector3 Centre; public float Radius, Yaw; public int Style; }
        private static readonly List<PyramidSite> pyramids = new List<PyramidSite>();
        private static readonly List<RuinQuarter> ruinQuarters = new List<RuinQuarter>();
        private const int BasinBowl = 2, GardenBowl = 4;

        // ------------------------------------------------------------------------------------------- planning
        /// <summary>Chooses every pyramid and ruin quarter of the basin and flattens their ground (runs before the terrain grid).</summary>
        private static void PlanBiomeSites()
        {
            pyramids.Clear(); ruinQuarters.Clear();
            BowlSpec basin = AbyssCrater.Bowls[BasinBowl];
            System.Random random = new System.Random(3303);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            float passDeg = AbyssCrater.Passages[1].ExitDeg;
            Vector3 sink = new Vector3(basin.Center.x, AbyssCrater.PlainY(BasinBowl), basin.Center.z);
            List<Vector3> doors = new List<Vector3>
            {
                AbyssCrater.TerracePoint(basin.First, passDeg * Mathf.Deg2Rad, 1f),
            };
            bool Free(Vector3 p, float radius)
            {
                foreach (Vector3 door in doors) if ((door - p).magnitude < radius + 46f) return false;
                if (new Vector2(p.x - sink.x, p.z - sink.z).magnitude < radius + 100f) return false; // the sinkhole's funnel stays open
                foreach (FlatZone f in AbyssCrater.Flats) if (Mathf.Abs(p.y - f.Centre.y) < 20f && new Vector2(p.x - f.Centre.x, p.z - f.Centre.z).magnitude < f.Radius + radius + 7f) return false;
                foreach (Lake lake in AbyssCrater.Lakes) { Vector3 c = AbyssCrater.LakeCentre(lake); if (Mathf.Abs(p.y - c.y) < 12f && new Vector2(p.x - c.x, p.z - c.z).magnitude < lake.Radius * 1.5f + radius + 3f) return false; }
                return !OnTrail(p, radius);
            }
            bool Pyramid(int k, float deg, float fraction, float size, int tiers)
            {
                Vector3 foot = AbyssCrater.TerracePoint(k, deg * Mathf.Deg2Rad, fraction);
                float pad = size * 0.74f + 5f;
                if (!Free(foot, pad)) return false;
                Vector3 toAxis = basin.Center - foot;
                pyramids.Add(new PyramidSite { Foot = foot, Base = size, Height = size * 0.64f, Tiers = tiers, Yaw = Mathf.Atan2(toAxis.x, toAxis.z) * Mathf.Rad2Deg });
                AbyssCrater.Flats.Add(new FlatZone { Centre = foot, Radius = pad, Name = "pyramid" });
                return true;
            }
            // the great necropolis on the floor, across from the pass
            float great = passDeg + 180f;
            Pyramid(basin.Floor, great, 0.58f, 104f, 12);
            Pyramid(basin.Floor, great + 34f, 0.66f, 62f, 8);
            Pyramid(basin.Floor, great - 36f, 0.64f, 50f, 7);
            Pyramid(basin.Floor, great + 70f, 0.5f, 38f, 6);
            int floorExtras = 0;
            for (int a = 0; a < 160 && floorExtras < 15; a++) if (Pyramid(basin.Floor, R(-180f, 180f), R(0.26f, 0.84f), R(28f, 62f), random.Next(5, 9))) floorExtras++;
            // smaller ones keep watch from the higher benches
            for (int k = basin.First; k < basin.Floor; k++)
            {
                int placed = 0;
                for (int a = 0; a < 60 && placed < 3; a++)
                {
                    float deg = R(-180f, 180f);
                    if (AbyssCrater.TerraceWidth(k, deg * Mathf.Deg2Rad) < 62f) continue;
                    if (Pyramid(k, deg, 0.5f, R(24f, 38f), random.Next(4, 7))) placed++;
                }
            }
            // ruined quarters everywhere there is room
            void Quarter(int k, float deg, float fraction, float radius)
            {
                Vector3 c = AbyssCrater.TerracePoint(k, deg * Mathf.Deg2Rad, fraction);
                if (!Free(c, radius)) return;
                ruinQuarters.Add(new RuinQuarter { Centre = c, Radius = radius, Yaw = R(0f, 360f), Style = ruinQuarters.Count });
                AbyssCrater.Flats.Add(new FlatZone { Centre = c, Radius = radius, Name = "ruins" });
            }
            for (int a = 0; a < 260 && ruinQuarters.Count < 36; a++) Quarter(basin.Floor, R(-180f, 180f), R(0.2f, 0.88f), R(14f, 27f));
            for (int k = basin.First; k < basin.Floor; k++)
            {
                int target = ruinQuarters.Count + 8;
                for (int a = 0; a < 80 && ruinQuarters.Count < target; a++)
                {
                    float deg = R(-180f, 180f), width = AbyssCrater.TerraceWidth(k, deg * Mathf.Deg2Rad);
                    if (width < 36f) continue;
                    Quarter(k, deg, R(0.3f, 0.7f), Mathf.Min(R(12f, 22f), width * 0.36f));
                }
            }
        }

        // ------------------------------------------------------------------------------------------- building
        private static Vector3 GroundAt(Vector3 p, float probe = 40f)
        {
            int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer);
            return BuildRaycast(p + Vector3.up * probe, probe * 2f, mask, out RaycastHit hit) ? hit.point : p;
        }

        /// <summary>Nearest hit straight down among the world being built only: the source Batch 6 scene stays open during the
        /// build, and its greybox shaft (encounter platforms at the origin) must never catch a placement.</summary>
        private static bool BuildRaycast(Vector3 from, float distance, int mask, out RaycastHit best)
        {
            best = default; bool found = false;
            Scene building = SceneManager.GetActiveScene();
            foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, distance, mask, QueryTriggerInteraction.Ignore))
                if (hit.collider.gameObject.scene == building && (!found || hit.distance < best.distance)) { best = hit; found = true; }
            return found;
        }

        /// <summary>Pyramids, ruined quarters, sandfalls, and the flower bed under the hole of the Prism Caverns.</summary>
        private static void BuildBiomes(Transform[] roots, Materials materials, List<ScatterInstance> extra, UIThemeSO theme)
        {
            Physics.SyncTransforms();
            BuildPyramids(roots, materials, extra);
            BuildRuinQuarters(extra);
            BuildSandFalls(roots, materials, theme, extra);
            BuildLandingBeds(roots, materials, extra);
            BuildHeartFinale(roots, materials, extra);
            BuildGardenGroves(extra);
            MawPassage pass = MawPassage.All[1];
            AddPlainTrail(extra, pass.Exit - pass.ExitInto * 30f, AbyssCrater.Bowls[BasinBowl].Center, 74f, AbyssCrater.PlainY(BasinBowl)); // pioneers' cairns lead across the sand to the sinkhole
            AddPlainTrail(extra, AbyssCrater.DropLanding, AbyssCrater.Bowls[GardenBowl].Center, 90f, AbyssCrater.PlainY(GardenBowl));
        }

        /// <summary>Seats a sand mound on uneven ground: tilted to the mean slope under it and sunk to its lowest edge, so no rim floats.</summary>
        private static void SettleMound(Vector3 foot, float scale, float yaw, out Vector3 position, out Quaternion rotation)
        {
            const float baseRadius = 6.6f;
            float reach = baseRadius * scale * 0.9f;
            Vector3[] ring = new Vector3[8];
            float sum = 0f;
            for (int i = 0; i < ring.Length; i++)
            {
                float a = i / (float)ring.Length * Mathf.PI * 2f;
                ring[i] = GroundAt(foot + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * reach, 30f);
                sum += ring[i].y;
            }
            Vector3 normal = Vector3.zero;
            for (int i = 0; i < 4; i++) normal += Vector3.Cross(ring[i + 4] - ring[i], ring[(i + 2) % 8] - ring[(i + 6) % 8]); // two crossing diameters span the slope
            if (normal.y < 0f) normal = -normal;
            normal = normal.sqrMagnitude > 1e-4f ? Vector3.Slerp(Vector3.up, normal.normalized, 0.85f) : Vector3.up;
            rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, yaw, 0f);
            float mean = sum / ring.Length, deepest = 0f;
            Vector3 centre = new Vector3(foot.x, mean, foot.z);
            for (int i = 0; i < ring.Length; i++) // how far below the tilted base each sample lies
                deepest = Mathf.Max(deepest, Vector3.Dot(centre - ring[i], normal));
            position = centre - normal * (deepest + 0.35f * scale);
        }

        /// <summary>Groves of the Garden: a giant blossom tree on a gentle rise, a ring of smaller ones and a carpet of flowers.</summary>
        private static void BuildGardenGroves(List<ScatterInstance> extra)
        {
            BowlSpec garden = AbyssCrater.Bowls[GardenBowl];
            System.Random random = new System.Random(5005);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            string[] fields = { "flower_field_pink", "flower_field_white", "flower_field_gold", "flower_field_lilac", "flower_field_blue" };
            int groves = 0;
            for (int attempt = 0; attempt < 400 && groves < 18; attempt++)
            {
                float theta = R(-Mathf.PI, Mathf.PI);
                Vector3 centre = GroundAt(AbyssCrater.TerracePoint(garden.Floor, theta, R(0.18f, 0.82f)));
                if ((centre - AbyssCrater.DropLanding).magnitude < 70f || OnTrail(centre, 14f)) continue;
                bool clear = true;
                foreach (FlatZone f in AbyssCrater.Flats) if (Mathf.Abs(centre.y - f.Centre.y) < 20f && new Vector2(centre.x - f.Centre.x, centre.z - f.Centre.z).magnitude < f.Radius + 22f) { clear = false; break; }
                foreach (Lake lake in AbyssCrater.Lakes) { Vector3 c = AbyssCrater.LakeCentre(lake); if (Mathf.Abs(centre.y - c.y) < 12f && new Vector2(centre.x - c.x, centre.z - c.z).magnitude < lake.Radius * 1.5f + 20f) clear = false; }
                foreach (Vector4 l in landmarkFootprints) if (Mathf.Abs(centre.y - l.y) < 20f && new Vector2(centre.x - l.x, centre.z - l.z).magnitude < l.w + 24f) clear = false;
                if (!clear) continue;
                extra.Add(new ScatterInstance { Proto = groves % 3 == 0 ? "blossom_tree" : groves % 3 == 1 ? "blossom_tree_weeping" : "blossom_tree_b", Position = centre + Vector3.down * 0.2f, Rotation = Quaternion.Euler(0f, R(0f, 360f), 0f), Scale = R(2.3f, 3.1f), Class = 0 });
                int ring = random.Next(4, 8);
                for (int i = 0; i < ring; i++)
                {
                    float a = i / (float)ring * Mathf.PI * 2f + R(-0.3f, 0.3f), d = R(13f, 22f);
                    Vector3 at = GroundAt(centre + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d));
                    extra.Add(new ScatterInstance { Proto = (i + groves) % 4 == 0 ? "blossom_tree_b" : (i + groves) % 4 == 1 ? "blossom_tree_tall" : (i + groves) % 4 == 2 ? "blossom_tree_weeping" : "blossom_tree", Position = at + Vector3.down * 0.1f, Rotation = Quaternion.Euler(0f, R(0f, 360f), 0f), Scale = R(0.9f, 1.4f), Class = 0 });
                }
                string field = fields[groves % fields.Length];
                for (int i = 0; i < 30; i++)
                {
                    float a = R(0f, Mathf.PI * 2f), d = R(4f, 26f);
                    Vector3 at = GroundAt(centre + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d));
                    extra.Add(new ScatterInstance { Proto = i % 6 == 0 ? fields[(groves + 2) % fields.Length] : field, Position = at + Vector3.down * 0.05f, Rotation = Quaternion.Euler(0f, R(0f, 360f), 0f), Scale = R(1f, 1.5f), Class = 1 });
                }
                landmarkFootprints.Add(new Vector4(centre.x, centre.y, centre.z, 9f));
                groves++;
            }
        }

        private static void AddPlainTrail(List<ScatterInstance> extra, Vector3 from, Vector3 to, float step, float plainY)
        {
            Vector3 flat = to - from; flat.y = 0f;
            float length = flat.magnitude - 62f;
            flat.Normalize();
            for (float d = 34f; d < length; d += step)
            {
                Vector3 p = new Vector3(from.x + flat.x * d, plainY, from.z + flat.z * d);
                bool busy = false;
                foreach (FlatZone f in AbyssCrater.Flats) if (Mathf.Abs(p.y - f.Centre.y) < 20f && new Vector2(p.x - f.Centre.x, p.z - f.Centre.z).magnitude < f.Radius + 2f) { busy = true; break; }
                foreach (Lake lake in AbyssCrater.Lakes) { Vector3 c = AbyssCrater.LakeCentre(lake); if (Mathf.Abs(p.y - c.y) < 12f && new Vector2(p.x - c.x, p.z - c.z).magnitude < lake.Radius * 1.3f) busy = true; }
                if (!busy) extra.Add(new ScatterInstance { Proto = "trail_marker", Position = GroundAt(p) + Vector3.down * 0.06f, Rotation = Quaternion.Euler(0f, d * 3.7f, 0f), Scale = 1.3f, Class = 1 });
            }
        }

        private static void Ruin(List<ScatterInstance> extra, string proto, Vector3 p, float yaw, float scale, int cls = 0)
        {
            Vector3 at = GroundAt(p) + Vector3.down * 0.08f;
            extra.Add(new ScatterInstance { Proto = proto, Position = at, Rotation = Quaternion.Euler(0f, yaw, 0f), Scale = scale, Class = cls });
        }

        private static void BuildPyramids(Transform[] roots, Materials materials, List<ScatterInstance> extra)
        {
            for (int i = 0; i < pyramids.Count; i++)
            {
                PyramidSite s = pyramids[i];
                int band = AbyssWorldGenerator.BandOf(s.Foot.y);
                Vector3 foot = GroundAt(s.Foot);
                WorldProps.BuildPyramid(i.ToString(), foot, s.Base, s.Height, s.Tiers, s.Yaw, roots[band], materials.Prop, 6100 + i);
                landmarkFootprints.Add(new Vector4(foot.x, foot.y, foot.z, s.Base * 0.72f + 3f));
                Quaternion q = Quaternion.Euler(0f, s.Yaw, 0f);
                for (int d = 0; d < 7; d++) // the desert is reclaiming it
                {
                    float a = d * 0.9f + i, reach = s.Base * 0.58f;
                    Vector3 p = foot + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * reach;
                    if (Vector3.Dot((p - foot).normalized, q * Vector3.forward) > 0.82f) continue; // the stair stays clear
                    float drift = s.Base * 0.03f + 0.7f;
                    SettleMound(GroundAt(p), drift, a * 57f, out Vector3 driftAt, out Quaternion driftTilt);
                    extra.Add(new ScatterInstance { Proto = "dune_mound", Position = driftAt, Rotation = driftTilt, Scale = drift, Class = 1 });
                }
                // two obelisks guard the foot of each stair
                Vector3 stairFoot = foot + q * Vector3.forward * (s.Base * 0.5f + s.Height * 0.72f + 7f);
                if (s.Base >= 44f)
                    foreach (int side in new[] { -1, 1 })
                        Ruin(extra, "ruin_obelisk", stairFoot + q * Vector3.right * (side * Mathf.Clamp(s.Base * 0.14f, 6f, 13f)), s.Yaw, s.Base >= 90f ? 1.5f : 1f);
            }
            if (pyramids.Count == 0) return;
            // the processional avenue of the great pyramid
            PyramidSite main = pyramids[0];
            Quaternion mainYaw = Quaternion.Euler(0f, main.Yaw, 0f);
            Vector3 start = main.Foot + mainYaw * Vector3.forward * (main.Base * 0.5f + main.Height * 0.72f + 16f);
            for (int n = 0; n < 11; n++)
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 p = start + mainYaw * new Vector3(side * 11f, 0f, n * 12f);
                    if (MawPassage.NearMouth(p, 10f)) continue;
                    Ruin(extra, n % 4 == 3 ? "ruin_column_broken" : "ruin_column", p, n * 37f, 1.25f);
                }
            Ruin(extra, "ruin_head", start + mainYaw * new Vector3(-27f, 0f, 44f), main.Yaw - 25f, 2.4f);
            Ruin(extra, "ruin_head", start + mainYaw * new Vector3(29f, 0f, 92f), main.Yaw + 30f, 2f);
        }

        private static void BuildRuinQuarters(List<ScatterInstance> extra)
        {
            foreach (RuinQuarter q in ruinQuarters)
            {
                System.Random random = new System.Random(7000 + q.Style);
                float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
                Quaternion yaw = Quaternion.Euler(0f, q.Yaw, 0f);
                Vector3 At(float x, float z) => q.Centre + yaw * new Vector3(x, 0f, z);
                float half = q.Radius * 0.62f;
                switch (q.Style % 4)
                {
                    case 0: // a roofless house with a doorway
                        Ruin(extra, "ruin_wall", At(0f, half), q.Yaw, half / 4.5f);
                        Ruin(extra, "ruin_wall", At(-half, 0f), q.Yaw + 90f, half / 4.5f);
                        Ruin(extra, "ruin_corner", At(half * 0.9f, -half * 0.9f), q.Yaw + 180f, half / 5f);
                        Ruin(extra, "ruin_arch", At(half, half * 0.1f), q.Yaw + 90f, 1f);
                        break;
                    case 1: // a colonnade around a court
                        for (int c = 0; c < 10; c++)
                        {
                            float a = c / 10f * Mathf.PI * 2f;
                            Ruin(extra, c % 3 == 2 ? "ruin_column_broken" : "ruin_column", At(Mathf.Cos(a) * half, Mathf.Sin(a) * half), a * 80f, R(0.9f, 1.2f));
                        }
                        Ruin(extra, "ruin_stairs", At(0f, 0f), q.Yaw, 1f);
                        break;
                    case 2: // a gate on a broken road
                        Ruin(extra, "ruin_arch", At(0f, 0f), q.Yaw, 1.5f);
                        Ruin(extra, "ruin_wall", At(-half - 3f, 0f), q.Yaw, 0.9f);
                        Ruin(extra, "ruin_wall", At(half + 3f, 0f), q.Yaw, 0.9f);
                        Ruin(extra, "ruin_obelisk", At(0f, half), q.Yaw, 0.85f);
                        break;
                    default: // a fallen temple front
                        for (int c = -2; c <= 2; c++) Ruin(extra, c == 1 ? "ruin_column_broken" : "ruin_column", At(c * half * 0.48f, half * 0.5f), c * 41f, 1.1f);
                        Ruin(extra, "ruin_corner", At(-half * 0.8f, -half * 0.5f), q.Yaw + 90f, half / 6f);
                        Ruin(extra, "ruin_head", At(half * 0.7f, -half * 0.5f), q.Yaw + R(-40f, 40f), 1.1f);
                        break;
                }
                int rubble = Mathf.RoundToInt(q.Radius * 0.5f);
                for (int b = 0; b < rubble; b++)
                {
                    float a = R(0f, Mathf.PI * 2f), r = q.Radius * Mathf.Sqrt(R(0.1f, 0.9f));
                    Ruin(extra, "ruin_block", At(Mathf.Cos(a) * r, Mathf.Sin(a) * r), R(0f, 360f), R(0.45f, 1.05f));
                }
                landmarkFootprints.Add(new Vector4(q.Centre.x, q.Centre.y, q.Centre.z, q.Radius * 0.9f));
            }
        }

        /// <summary>Sand pours from cracks in the roof down the desert's far walls like a dry waterfall, heaping into a dune at its foot.</summary>
        private static void BuildSandFalls(Transform[] roots, Materials materials, UIThemeSO theme, List<ScatterInstance> extra)
        {
            BowlSpec basin = AbyssCrater.Bowls[BasinBowl];
            System.Random random = new System.Random(5150);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            AudioClip rumble = AmbienceClip("wind_loop", 0);
            float passDeg = AbyssCrater.Passages[1].ExitDeg;
            const int slots = 30;
            for (int n = 0; n < slots; n++)
            {
                float deg = n / (float)slots * 360f + R(-4f, 4f);
                if (Mathf.Abs(Mathf.DeltaAngle(deg, passDeg)) < 16f) continue; // the pass stays clear
                float theta = deg * Mathf.Deg2Rad;
                string name = "sandfall_" + n;
                AbyssWorldGenerator.BuildFall(name, basin.First - 1, theta, R(12f, 32f), roots[7], materials.SandFall);
                Vector3 foot = GroundAt(AbyssWorldGenerator.TerraceVertex(basin.First, theta, 0.985f));
                float moundScale = R(1.2f, 2f);
                SettleMound(foot, moundScale, R(0f, 360f), out Vector3 moundAt, out Quaternion moundTilt);
                extra.Add(new ScatterInstance { Proto = "dune_mound", Position = moundAt, Rotation = moundTilt, Scale = moundScale, Class = 1 });
                landmarkFootprints.Add(new Vector4(foot.x, foot.y, foot.z, 8f));
                Transform landing = roots[Mathf.Max(7, AbyssWorldGenerator.BandOf(foot.y))];
                GameObject cell = new GameObject(name + "_cell"); cell.transform.SetParent(landing, false);
                GameObject detail = new GameObject("Detail"); detail.transform.SetParent(cell.transform, false);
                GameObject dust = new GameObject("Dust", typeof(ParticleSystem)); dust.transform.SetParent(detail.transform, false); dust.transform.position = foot + Vector3.up * 1.2f;
                ParticleSystem particles = dust.GetComponent<ParticleSystem>();
                ConfigureMist(particles, theme, 16f, 5f);
                ParticleSystem.MainModule main = particles.main; main.startColor = new Color(0.94f, 0.76f, 0.5f, 0.3f);
                AudioSource audio = detail.AddComponent<AudioSource>(); audio.transform.position = foot;
                audio.clip = rumble; audio.loop = true; audio.playOnAwake = true; audio.spatialBlend = 1f; audio.rolloffMode = AudioRolloffMode.Linear; audio.minDistance = 6f; audio.maxDistance = 60f; audio.volume = 0.6f; audio.pitch = 0.62f;
                detail.SetActive(false);
                cell.AddComponent<ProximityCell>().Configure(new Bounds(foot, Vector3.one * 24f), detail, Array.Empty<InstanceBatch>(), 10f, 10f, 85f);
            }
        }

        private struct DropRope { public Vector3 Top, Bottom, Exit; }
        private static readonly List<DropRope> dropRopes = new List<DropRope>();

        /// <summary>The soft beds under the sinkholes, the rock rims of their holes and the routes of the ropes back up.</summary>
        private static void BuildLandingBeds(Transform[] roots, Materials materials, List<ScatterInstance> extra)
        {
            dropRopes.Clear();
            BuildBed(roots, materials, extra, 0, "sand_mound", materials.Prop, CushionKind.SandPile, new Color(0.3f, 0.26f, 0.42f, 0f), new Color(0.2f, 0.18f, 0.34f, 0f), new Color(0.95f, 0.72f, 0.46f));
            BuildBed(roots, materials, extra, 1, "flower_mound", materials.Foliage, CushionKind.FlowerBed, new Color(0.34f, 0.26f, 0.42f, 0f), new Color(0.5f, 0.42f, 0.52f, 0f), new Color(1f, 0.86f, 0.92f));
            BuildBed(roots, materials, extra, 2, "heart_bed", materials.HeartFoliage, CushionKind.FlowerBed, new Color(0.12f, 0.08f, 0.13f, 0f), new Color(0.2f, 0.13f, 0.2f, 0f), new Color(0.62f, 0.72f, 1f));
            System.Random random = new System.Random(1818);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            Vector3 meadow = GroundAt(AbyssCrater.DropLanding);
            for (int i = 0; i < 90; i++) // a meadow so lovely you forget what you fell through
            {
                float a = R(0f, Mathf.PI * 2f), r = R(WorldProps.BedRadius + 1f, 50f);
                Vector3 p = GroundAt(meadow + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                string proto = i % 7 == 0 ? "bell_flower" : i % 2 == 0 ? "flower_patch_a" : "flower_patch_b";
                extra.Add(new ScatterInstance { Proto = proto, Position = p + Vector3.down * 0.05f, Rotation = Quaternion.Euler(0f, R(0f, 360f), 0f), Scale = R(1f, 2f), Class = 1 });
            }
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f, r = R(16f, 30f);
                extra.Add(new ScatterInstance { Proto = "blossom_vine", Position = new Vector3(meadow.x + Mathf.Cos(a) * r, AbyssCrater.CollarY + 3f, meadow.z + Mathf.Sin(a) * r), Rotation = Quaternion.Euler(0f, R(0f, 360f), 0f), Scale = R(0.9f, 1.6f), Class = 2 });
            }
            PlanRope(2, AbyssCrater.Passages[2].ExitDeg + 180f, null);
            PlanRope(3, AbyssCrater.Passages[3].ExitDeg + 180f, null);
            PlanRope(4, AbyssCrater.Passages[4].ExitDeg + 180f, null); // down onto the fungus bed of the Dark Pulse
        }

        private static void BuildBed(Transform[] roots, Materials materials, List<ScatterInstance> extra, int drop, string proto, Material material, CushionKind kind, Color rimInner, Color rimOuter, Color glow)
        {
            Vector3 landing = GroundAt(AbyssCrater.DropLandingOf(drop));
            int band = AbyssWorldGenerator.BandOf(landing.y);
            GameObject bed = PropObject(proto + "_bed", ProceduralMeshes.Get(proto), material, roots[band], landing + Vector3.down * 0.15f, Quaternion.identity);
            GameObject solid = new GameObject("BedBody"); solid.transform.SetParent(bed.transform, false); solid.layer = Constants.GroundLayer; solid.isStatic = true;
            solid.AddComponent<MeshCollider>().sharedMesh = ProceduralMeshes.Get("bed_body"); // land on it, then walk off it
            GameObject cushion = new GameObject("BedCushion"); cushion.transform.SetParent(bed.transform, false);
            AbyssWorldGenerator.AddCushion(cushion, kind, Vector3.down * 8f, WorldProps.BedRadius + 2f);
            landmarkFootprints.Add(new Vector4(landing.x, landing.y, landing.z, WorldProps.BedRadius + 2f));
            MeshKit rim = new MeshKit(1881 + drop);
            const int sides = 26;
            float collar = AbyssCrater.ThroatBottom(drop + 2);
            float[] radii = { AbyssCrater.PitRadius - 0.2f, 20f, 32f, 47f };
            float[] heights = { collar, collar + 3f, collar + 8f, collar + 18f }; // a cone of rock that rises through the roof, so its edge is clean
            int[,] ids = new int[radii.Length, sides];
            for (int r = 0; r < radii.Length; r++)
                for (int s = 0; s < sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f, wobble = r == 0 ? 1f : rim.Rand(0.97f, 1.05f);
                    Color tone = Color.Lerp(rimInner, rimOuter, r / 3f) * rim.Rand(0.9f, 1.08f); tone.a = 0f;
                    ids[r, s] = rim.Vert(new Vector3(landing.x + Mathf.Cos(a) * radii[r] * wobble, heights[r] + (r == 0 ? 0f : rim.Rand(-0.22f, 0.22f)), landing.z + Mathf.Sin(a) * radii[r] * wobble), tone, 0f, 0f);
                }
            for (int r = 0; r < radii.Length - 1; r++)
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    rim.Quad(ids[r, s], ids[r + 1, s], ids[r + 1, n], ids[r, n]); // faces the layer below
                }
            string rimId = "drop_rim_" + drop;
            Mesh rimMesh = AbyssWorldGenerator.SaveMesh(rim.Build(rimId), AbyssWorldGenerator.MeshFolder + rimId + ".asset");
            GameObject rimObject = PropObject(rimId, rimMesh, materials.Prop, roots[AbyssWorldGenerator.BandOf(collar)], Vector3.zero, Quaternion.identity);
            rimObject.layer = Constants.ClimbableLayer;
            GameObject lamp = new GameObject("LandingLight"); lamp.transform.SetParent(roots[band], false); lamp.transform.position = landing + Vector3.up * 16f;
            Light light = lamp.AddComponent<Light>(); light.type = LightType.Point; light.color = glow; light.range = 62f; light.intensity = 9f; light.shadows = LightShadows.None;
        }

        private static void PlanRope(int upperBowl, float deg, float? bottomY)
        {
            Vector3 axis = AbyssCrater.Bowls[upperBowl].Center, dir = AbyssCrater.Direction(deg * Mathf.Deg2Rad);
            Vector3 column = axis + dir * (AbyssCrater.PitRadius - 1.2f);
            float top = AbyssCrater.ThroatTop(upperBowl) + 1.8f, bottom = bottomY ?? (GroundBelow(new Vector3(column.x, AbyssCrater.ThroatBottom(upperBowl) - 1f, column.z)) + 0.1f);
            Vector3 exit = GroundAt(new Vector3(axis.x + dir.x * 27f, AbyssCrater.ThroatTop(upperBowl) + 12f, axis.z + dir.z * 27f)) + Vector3.up * 0.2f;
            dropRopes.Add(new DropRope { Top = new Vector3(column.x, top, column.z), Bottom = new Vector3(column.x, bottom, column.z), Exit = exit });
        }

        private static float GroundBelow(Vector3 p)
        {
            int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer);
            return BuildRaycast(p, 160f, mask, out RaycastHit hit) ? hit.point.y : p.y - 20f;
        }

        /// <summary>The pioneers' hauling ropes hang in every sinkhole (always loaded).</summary>
        private static void BuildDropRopes(Transform root, GameBalanceSO balance, UIThemeSO theme)
        {
            Transform parent = new GameObject("SinkholeRopes").transform; parent.SetParent(root, false);
            for (int i = 0; i < dropRopes.Count; i++)
            {
                DropRope r = dropRopes[i];
                GameObject rope = Primitive("DropRope_" + i, PrimitiveType.Cylinder, parent, (r.Top + r.Bottom) * 0.5f, new Vector3(0.14f, (r.Top.y - r.Bottom.y) * 0.5f, 0.14f), EnsureMaterial("Rope", theme.Trail), Constants.InteractableLayer);
                rope.GetComponent<Collider>().isTrigger = true;
                rope.AddComponent<FixedRope>().ConfigureLift(r.Top, r.Bottom, r.Exit, balance.HaulingRopeSpeed);
            }
        }

        /// <summary>In this scene every console teleport lands on the layer's real camp (earlier batch scenes keep the balance table).</summary>
        private static void WriteLayerDestinations(GameObject generated, CampDefinitionSO[] camps)
        {
            Vector3[] destinations = new Vector3[camps.Length];
            for (int i = 0; i < camps.Length; i++) destinations[i] = camps[i].SpawnPosition;
            foreach (DebugCheatConsole console in generated.GetComponentsInChildren<DebugCheatConsole>(true))
            {
                console.SetLayerDestinations(destinations);
                UnityEditor.EditorUtility.SetDirty(console);
            }
        }
    }
}
