using System;
using System.Collections.Generic;
using Abyss.Core;
using Abyss.Systems;
using UnityEngine;

namespace Abyss.EditorTools.World
{
    /// <summary>A round crystal chamber dug behind a cliff of the Prism Caverns.</summary>
    public sealed class CaveRoom
    {
        public Vector3 Centre;
        public float Radius, Height;
        /// <summary>Where tunnels break through the wall (x, y, z and half width in w).</summary>
        public readonly List<Vector4> Doors = new List<Vector4>();
    }

    /// <summary>A tunnel: from a mouth in a cliff (or a chamber) to a chamber.</summary>
    public sealed class CaveTunnel
    {
        public readonly List<Vector3> Path = new List<Vector3>();
        public float Scale = 1f;
        public bool HasMouth;
        public Vector3 Foot, Into, Across;
        public CaveRoom Room;
    }

    /// <summary>The cave systems of the Prism Caverns, the best way down its sheer walls: every system opens two or three mouths
    /// in the cliffs of a terrace, meets in a crystal chamber behind the wall, continues down to the terrace below and keeps a
    /// dead-end grotto with loot. The whole network is one watertight volume (a signed distance field meshed with surface
    /// nets), so no wall ever opens onto the void. Deterministic, prepared from the terrain grid.</summary>
    public static class CaveNetwork
    {
        private const int PrismBowl = 3;
        private const float Step = 2f, MaxGradeDeg = 27f, MaxWalkableDeg = 37f, MinBendRadius = 9f;
        /// <summary>Tunnel size range (1 = the old 8 m tube): wide halls that read from across the shaft.</summary>
        private const float TunnelMin = 1.9f, TunnelMax = 2.3f;
        /// <summary>Clearance between two tunnels' centrelines, and vertical reach of a tunnel when testing overlaps (m).</summary>
        private const float TunnelGap = 24f, TunnelReach = 18f;

        /// <summary>Every chamber.</summary>
        public static readonly List<CaveRoom> Rooms = new List<CaveRoom>();
        /// <summary>Every tunnel.</summary>
        public static readonly List<CaveTunnel> Tunnels = new List<CaveTunnel>();
        /// <summary>Floor spots inside chambers and grottoes for resources (w = 1 for the best loot).</summary>
        public static readonly List<Vector4> Loot = new List<Vector4>();
        /// <summary>Why routes were discarded in the last layout (diagnostics).</summary>
        public static string Rejected = string.Empty;
        /// <summary>Number of cave systems.</summary>
        public static int Systems { get; private set; }
        /// <summary>Number of crystal grottoes (a short level tunnel into one hall).</summary>
        public static int Grottoes { get; private set; }

        // ------------------------------------------------------------------------------------------- layout
        /// <summary>Lays out every system from the prepared terrain grid.</summary>
        public static void PrepareAll()
        {
            Rooms.Clear(); Tunnels.Clear(); Loot.Clear(); Systems = 0; Grottoes = 0; Rejected = string.Empty;
            BowlSpec bowl = AbyssCrater.Bowls[PrismBowl];
            System.Random random = new System.Random(4242);
            for (int k = bowl.First; k < bowl.Floor; k++)
            {
                int wanted = k == bowl.First ? 8 : 11, placed = 0;
                for (int attempt = 0; attempt < 3600 && placed < wanted; attempt++)
                {
                    float theta = Mathf.Deg2Rad * ((float)random.NextDouble() * 360f - 180f);
                    if (!Sheer(k, theta) || !Sheer(k + 1, theta)) continue;
                    if (AbyssCrater.TerraceWidth(k, theta) < 26f) continue;
                    Vector3 foot = AbyssWorldGenerator.TerraceVertex(k, theta, 1f), low = AbyssWorldGenerator.TerraceVertex(k + 1, theta, 1f);
                    if (MawPassage.NearMouth(foot, 44f) || MawPassage.NearMouth(low, 44f) || NearPad(foot) || NearPad(low) || (foot - AbyssCrater.DropLandingOf(0)).magnitude < 60f) continue;
                    if (AddSystem(k, theta, random)) { placed++; Systems++; }
                }
            }
            // crystal grottoes fill the walls between the systems: a short level tunnel into one glowing hall
            for (int k = bowl.First; k <= bowl.Floor - 1; k++)
                for (int attempt = 0, placed = 0; attempt < 2000 && placed < 7; attempt++)
                {
                    float theta = Mathf.Deg2Rad * ((float)random.NextDouble() * 360f - 180f);
                    if (!Sheer(k, theta) || AbyssCrater.TerraceWidth(k, theta) < 22f) continue;
                    Vector3 foot = AbyssWorldGenerator.TerraceVertex(k, theta, 1f);
                    if (MawPassage.NearMouth(foot, 44f) || NearPad(foot) || (foot - AbyssCrater.DropLandingOf(0)).magnitude < 60f) continue;
                    if (AddGrotto(k, theta, random)) { placed++; Grottoes++; }
                }
            BuildField();
        }

        private static bool AddGrotto(int k, float theta, System.Random random)
        {
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            Vector3 outward = AbyssCrater.Direction(ColumnTheta(theta)), across = Vector3.Cross(Vector3.up, outward).normalized;
            Vector3 foot = AbyssWorldGenerator.TerraceVertex(k, theta, 1f);
            float radius = R(15f, 21f), height = R(18f, 22f);
            Vector3 centre = foot + outward * (radius + R(18f, 28f)) + across * R(-6f, 6f);
            centre.y = foot.y + 0.6f;
            if (centre.y + height > RockAbove(k, theta) - 10f) return false;
            foreach (CaveRoom other in Rooms)
                if ((other.Centre - centre).magnitude < other.Radius + radius + 30f) return false;
            CaveRoom room = new CaveRoom { Centre = centre, Radius = radius, Height = height };
            CaveTunnel mouth = MouthTunnel(k, theta, room, -outward, R(TunnelMin, TunnelMax - 0.1f));
            List<CaveTunnel> made = new List<CaveTunnel> { mouth };
            if (Steepest(mouth) > MaxWalkableDeg || TightestBend(mouth) < MinBendRadius) { Rejected += "g:" + Mathf.RoundToInt(Steepest(mouth)) + " "; return false; }
            if (Collides(made, room, room)) return false;
            Vector3 door = mouth.Path[mouth.Path.Count - 1];
            room.Doors.Add(new Vector4(door.x, door.y, door.z, 4.2f * mouth.Scale));
            Rooms.Add(room); Tunnels.Add(mouth);
            for (int i = 0; i < 2; i++) { float a = R(0f, Mathf.PI * 2f); Loot.Add(new Vector4(centre.x + Mathf.Cos(a) * radius * 0.55f, centre.y + 0.05f, centre.z + Mathf.Sin(a) * radius * 0.55f, i == 0 ? 1f : 0f)); }
            return true;
        }

        private static bool Sheer(int k, float theta)
        {
            float drop = AbyssCrater.CliffTop(k) - AbyssCrater.CliffBottom(k);
            return AbyssCrater.Ramp(k, theta) < 0.02f && AbyssCrater.CliffRun(k, theta) < drop * 0.3f + 2f;
        }

        private static bool NearPad(Vector3 p)
        {
            foreach (FlatZone f in AbyssCrater.Flats)
                if (Mathf.Abs(p.y - f.Centre.y) < 18f && new Vector2(p.x - f.Centre.x, p.z - f.Centre.z).magnitude < f.Radius + 26f) return true;
            return false;
        }

        private static bool AddSystem(int k, float theta, System.Random random)
        {
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            Vector3 outward = AbyssCrater.Direction(ColumnTheta(theta)), across = Vector3.Cross(Vector3.up, outward).normalized;
            Vector3 upper = AbyssWorldGenerator.TerraceVertex(k, theta, 1f), lower = AbyssWorldGenerator.TerraceVertex(k + 1, theta, 1f);
            float radius = R(26f, 36f), height = R(17f, 24f), drop = upper.y - lower.y;
            Vector3 centre = upper + outward * (radius + R(42f, 58f)) + across * R(-10f, 10f); // far enough behind the wall for a walkable way in
            centre.y = upper.y - drop * 0.36f;
            if (centre.y + height > RockAbove(k, theta) - 10f) return false; // the dome stays inside the rock under the benches above
            foreach (CaveRoom other in Rooms)
                if ((other.Centre - centre).magnitude < other.Radius + radius + 40f) return false;
            CaveRoom room = new CaveRoom { Centre = centre, Radius = radius, Height = height };

            List<CaveTunnel> made = new List<CaveTunnel>();
            float side = random.NextDouble() < 0.5 ? 1f : -1f;
            CaveTunnel top = MouthTunnel(k, theta, room, Quaternion.Euler(0f, side * 34f, 0f) * -outward, R(TunnelMin, TunnelMax));
            float lowTheta = theta - side * Mathf.Deg2Rad * Mathf.Clamp(42f / Mathf.Max(30f, AbyssCrater.RadiusIn(PrismBowl, lower)) * Mathf.Rad2Deg, 3f, 20f);
            CaveTunnel down = Sheer(k + 1, lowTheta) ? MouthTunnel(k + 1, lowTheta, room, Quaternion.Euler(0f, -side * 34f, 0f) * -outward, R(TunnelMin, TunnelMax - 0.1f)) : null;
            if (top == null || down == null) return false;
            made.Add(top); made.Add(down);
            float secondTheta = theta + side * Mathf.Deg2Rad * Mathf.Clamp(74f / Mathf.Max(30f, AbyssCrater.RadiusIn(PrismBowl, upper)) * Mathf.Rad2Deg, 5f, 30f);
            if (Sheer(k, secondTheta) && !NearPad(AbyssWorldGenerator.TerraceVertex(k, secondTheta, 1f)) && !MawPassage.NearMouth(AbyssWorldGenerator.TerraceVertex(k, secondTheta, 1f), 44f))
            {
                CaveTunnel second = MouthTunnel(k, secondTheta, room, Quaternion.Euler(0f, side * 96f, 0f) * -outward, R(TunnelMin - 0.1f, TunnelMax - 0.2f));
                if (second != null) made.Add(second);
            }
            // a level gallery leads out of the chamber to a hidden grotto
            Vector3 galleryDir = Quaternion.Euler(0f, -side * R(120f, 165f), 0f) * -outward;
            float galleryLength = R(30f, 52f), grottoRadius = R(13f, 18f);
            Vector3 grottoCentre = centre + galleryDir * (radius + galleryLength + grottoRadius);
            CaveRoom grotto = new CaveRoom { Centre = grottoCentre, Radius = grottoRadius, Height = R(16f, 20f) };
            if (grottoCentre.y + grotto.Height > RockAbove(k, theta) - 10f) return false;
            foreach (CaveRoom other in Rooms)
                if ((other.Centre - grottoCentre).magnitude < other.Radius + grottoRadius + 30f) return false;
            CaveTunnel gallery = new CaveTunnel { Scale = 1.7f, Room = grotto };
            Vector3 doorA = centre + galleryDir * (radius - 1.4f), doorB = grottoCentre - galleryDir * (grottoRadius - 1.4f);
            FillPath(gallery, doorA, galleryDir, doorB, galleryDir, R(-5f, 5f));
            room.Doors.Add(new Vector4(doorA.x, doorA.y, doorA.z, 4.2f * gallery.Scale));
            grotto.Doors.Add(new Vector4(doorB.x, doorB.y, doorB.z, 4.2f * gallery.Scale));
            made.Add(gallery);
            for (int i = made.Count - 1; i >= 0; i--)
            {
                float steep = Steepest(made[i]), bendRadius = TightestBend(made[i]);
                if (steep <= MaxWalkableDeg && bendRadius >= MinBendRadius) continue; // no walls to walk up, no bends that pinch the tube shut
                Rejected += "t" + i + "/" + made.Count + ":" + Mathf.RoundToInt(steep) + "deg,r" + bendRadius.ToString("F1") + " ";
                if (made[i] != top && made[i] != down && made[i] != gallery) { made.RemoveAt(i); continue; } // the extra mouth is optional
                return false;
            }
            if (Collides(made, room, grotto)) return false; // systems never cut through each other
            foreach (CaveTunnel tunnel in made)
            {
                if (!tunnel.HasMouth) continue;
                Vector3 door = tunnel.Path[tunnel.Path.Count - 1];
                room.Doors.Add(new Vector4(door.x, door.y, door.z, 4.2f * tunnel.Scale));
            }
            Rooms.Add(room); Rooms.Add(grotto); Tunnels.AddRange(made);
            for (int i = 0; i < 3; i++) { float a = R(0f, Mathf.PI * 2f); Loot.Add(new Vector4(centre.x + Mathf.Cos(a) * radius * 0.6f, centre.y + 0.05f, centre.z + Mathf.Sin(a) * radius * 0.6f, 0f)); }
            Loot.Add(new Vector4(grottoCentre.x, grottoCentre.y + 0.05f, grottoCentre.z, 1f)); // the grotto keeps the best find
            return true;
        }

        private static float ColumnTheta(float theta) => AbyssWorldGenerator.ColumnOf(theta) * Mathf.PI * 2f / AbyssCrater.Columns;

        /// <summary>Lowest ground over the rock behind cliff k: the bench above it (or the cavern roof behind the first wall).</summary>
        private static float RockAbove(int k, float theta)
        {
            BowlSpec bowl = AbyssCrater.Bowls[PrismBowl];
            if (k <= bowl.First) return bowl.CeilingY;
            float lowest = float.MaxValue;
            for (int f = 0; f <= 4; f++) lowest = Mathf.Min(lowest, AbyssWorldGenerator.TerraceVertex(k - 1, theta, f * 0.25f).y);
            return lowest;
        }

        private static CaveTunnel MouthTunnel(int k, float theta, CaveRoom room, Vector3 doorDir, float scale)
        {
            Vector3 foot = AbyssWorldGenerator.TerraceVertex(k, theta, 1f), into = AbyssCrater.Direction(ColumnTheta(theta));
            doorDir.y = 0f; doorDir.Normalize();
            Vector3 door = room.Centre + doorDir * (room.Radius - 1.4f);
            CaveTunnel tunnel = new CaveTunnel { Scale = scale, HasMouth = true, Foot = foot, Into = into, Across = Vector3.Cross(Vector3.up, into).normalized, Room = room };
            FillPath(tunnel, foot - into * 1.5f, into, door, -doorDir, 0f);
            return tunnel;
        }

        /// <summary>A smooth route: a Hermite curve that leaves and arrives along the given directions, with a soft S added
        /// only as far as the drop needs extra length to stay walkable.</summary>
        private static void FillPath(CaveTunnel tunnel, Vector3 start, Vector3 startDir, Vector3 end, Vector3 endDir, float bend)
        {
            Vector3 flat = Horizontal(end - start);
            float span = flat.magnitude;
            Vector3 side = Vector3.Cross(Vector3.up, span > 1f ? flat / span : startDir).normalized;
            float needed = Mathf.Abs(start.y - end.y) / Mathf.Tan(MaxGradeDeg * Mathf.Deg2Rad) + 12f;
            Vector3 m0 = Horizontal(startDir).normalized * span * 0.9f, m1 = Horizontal(endDir).normalized * span * 0.9f;
            int samples = Mathf.Max(32, Mathf.CeilToInt(span * 2f));
            Vector3[] dense = new Vector3[samples + 1]; float[] along = new float[samples + 1];
            float sign = bend >= 0f ? 1f : -1f, total = 0f;
            for (float swing = Mathf.Abs(bend); swing <= span * 0.36f; swing += Mathf.Max(0.5f, span * 0.015f))
            {
                for (int i = 0; i <= samples; i++)
                {
                    float t = i / (float)samples, t2 = t * t, t3 = t2 * t;
                    Vector3 p = (2f * t3 - 3f * t2 + 1f) * start + (t3 - 2f * t2 + t) * m0 + (-2f * t3 + 3f * t2) * end + (t3 - t2) * m1;
                    dense[i] = p + side * (sign * swing * Mathf.Sin(t * Mathf.PI * 2f) * Mathf.Sin(t * Mathf.PI));
                    if (i > 0) along[i] = along[i - 1] + Horizontal(dense[i] - dense[i - 1]).magnitude;
                }
                total = along[samples];
                if (total >= needed) break;
            }
            float next = 0f;
            for (int i = 0; i <= samples; i++)
            {
                if (along[i] < next && i < samples) continue;
                if (i == samples && tunnel.Path.Count > 1 && total - along[Mathf.Max(0, i - 1)] < 0f) continue;
                next = along[i] + Step;
                Vector3 p = dense[i];
                float grade = Mathf.InverseLerp(6f, Mathf.Max(7f, total - 4f), along[i]);
                p.y = Mathf.Lerp(start.y, end.y, Mathf.Lerp(grade, Mathf.SmoothStep(0f, 1f, grade), 0.2f));
                tunnel.Path.Add(p);
            }
        }

        private static bool Close(Vector3 p, Vector3 c, float radius, float above)
        {
            float dy = p.y - c.y;
            return dy > -TunnelReach && dy < above + TunnelReach && (p.x - c.x) * (p.x - c.x) + (p.z - c.z) * (p.z - c.z) < radius * radius;
        }

        private static bool Collides(List<CaveTunnel> made, CaveRoom room, CaveRoom grotto)
        {
            const float roomMargin = 13f, doorway = 16f;
            foreach (CaveTunnel tunnel in made)
                foreach (Vector3 p in tunnel.Path)
                {
                    foreach (CaveRoom other in Rooms) if (Close(p, other.Centre, other.Radius + roomMargin, other.Height)) return true;
                    foreach (CaveTunnel other in Tunnels)
                        for (int i = 0; i < other.Path.Count; i += 2) if (Close(p, other.Path[i], TunnelGap, 0f)) return true;
                    if (tunnel.Room != grotto && Close(p, grotto.Centre, grotto.Radius + roomMargin, grotto.Height)) return true;
                    if (Close(p, room.Centre, room.Radius + doorway, room.Height)) continue; // inside its own chamber's doorway the tunnels meet
                    foreach (CaveTunnel sibling in made)
                    {
                        if (sibling == tunnel) continue;
                        for (int i = 0; i < sibling.Path.Count; i += 2)
                            if (!Close(sibling.Path[i], room.Centre, room.Radius + doorway, room.Height) && Close(p, sibling.Path[i], TunnelGap - 2f, 0f)) return true;
                    }
                }
            foreach (CaveTunnel other in Tunnels)
                for (int i = 0; i < other.Path.Count; i += 2)
                    if (Close(other.Path[i], room.Centre, room.Radius + roomMargin, room.Height) || Close(other.Path[i], grotto.Centre, grotto.Radius + roomMargin, grotto.Height)) return true;
            return false;
        }

        private static float TightestBend(CaveTunnel tunnel)
        {
            float tightest = float.MaxValue;
            for (int i = 1; i + 1 < tunnel.Path.Count; i++)
            {
                Vector3 before = Horizontal(tunnel.Path[i] - tunnel.Path[i - 1]), after = Horizontal(tunnel.Path[i + 1] - tunnel.Path[i]);
                if (before.magnitude < 0.5f || after.magnitude < 0.5f) continue;
                float turn = Vector3.Angle(before, after) * Mathf.Deg2Rad;
                if (turn > 0.01f) tightest = Mathf.Min(tightest, (before.magnitude + after.magnitude) * 0.5f / turn);
            }
            return tightest;
        }

        private static float Steepest(CaveTunnel tunnel)
        {
            float steepest = 0f;
            for (int i = 0; i + 1 < tunnel.Path.Count; i++)
            {
                Vector3 d = tunnel.Path[i + 1] - tunnel.Path[i];
                steepest = Mathf.Max(steepest, Mathf.Atan2(Mathf.Abs(d.y), Horizontal(d).magnitude) * Mathf.Rad2Deg);
            }
            return steepest;
        }

        private static Vector3 Horizontal(Vector3 v) { v.y = 0f; return v; }

        // ------------------------------------------------------------------------------------------- the cave volume
        // Every tunnel and chamber is a signed distance field: the air inside, wrapped in a shell of rock that bulges out of the
        // cliff as a hood round each mouth. The shell minus the air is meshed with surface nets on one fixed world lattice, so
        // walls, junctions and mouths are closed by construction: no wall ever opens onto the void, and every cliff facet a cave
        // cuts away has rock behind it.
        private enum PrimKind { Tunnel, Mouth, Chamber, Porch, Pillar }

        private struct Prim
        {
            public PrimKind Kind;
            /// <summary>Tunnel and mouth: floor points at both ends; chamber and pillar: floor centre (A); porch: centre (A) and radii across, up and deep (B).</summary>
            public Vector3 A, B, Into;
            /// <summary>Half width, half height and height of the section's middle above the floor (pillar: radius and height).</summary>
            public float W, H, Mid;
            /// <summary>The tube runs on past A and ends there flat (the first stretch behind a mouth): no rounded cap bulges out of the cliff.</summary>
            public bool OpenStart;
            /// <summary>Tunnel the segment belongs to: one tunnel has one floor, read from its segment nearest the point.</summary>
            public int Group;
        }

        private const float Cell = 2.4f, Shell = 6f, BucketSize = 24f, SmoothJoin = 2.5f, MouthReach = 22f, Influence = 14f;
        private const int Block = 16, Corners = Block + 2, Cells = Block + 1;
        private static readonly List<Prim> prims = new List<Prim>();
        private static readonly List<Bounds> primBounds = new List<Bounds>();
        private static readonly Dictionary<long, List<int>> primBuckets = new Dictionary<long, List<int>>();
        private static readonly List<Vector3> mouthFeet = new List<Vector3>();
        private static readonly float[] cornerS = new float[Corners * Corners * Corners];
        private static readonly bool[] cornerCave = new bool[Corners * Corners * Corners];
        private static readonly bool[] cellUsed = new bool[Cells * Cells * Cells];
        private static readonly Vector3[] cellPoint = new Vector3[Cells * Cells * Cells];

        /// <summary>Terrain facets that touched a cave but kept their place because the shell would not have covered the hole (diagnostics).</summary>
        public static int UncoveredFacets { get; private set; }
        /// <summary>Triangles of the cave meshes built last (diagnostics).</summary>
        public static int CaveTriangles { get; private set; }

        private static long BucketKey(int x, int y, int z) => ((long)(x & 0x1FFFFF) << 42) | ((long)(y & 0x1FFFFF) << 21) | (long)(z & 0x1FFFFF);
        private static long BucketKey(Vector3 p) => BucketKey(Mathf.FloorToInt(p.x / BucketSize), Mathf.FloorToInt(p.y / BucketSize), Mathf.FloorToInt(p.z / BucketSize));

        private static void BuildField()
        {
            prims.Clear(); primBounds.Clear(); primBuckets.Clear(); mouthFeet.Clear(); UncoveredFacets = 0;
            for (int g = 0; g < Tunnels.Count; g++)
            {
                CaveTunnel t = Tunnels[g];
                float w = 4.6f * t.Scale, h = 4.5f * t.Scale, mid = 2.6f * t.Scale;
                int n = t.Path.Count;
                for (int i = 0; i < n - 1; i += 2)
                    AddPrim(new Prim { Kind = PrimKind.Tunnel, A = t.Path[i], B = t.Path[Mathf.Min(i + 2, n - 1)], W = w, H = h, Mid = mid, OpenStart = i == 0 && t.HasMouth, Group = g });
                if (!t.HasMouth) continue;
                Vector3 start = t.Path[0];
                AddPrim(new Prim { Kind = PrimKind.Mouth, A = start, B = start - t.Into * MouthReach, W = w, H = h, Mid = mid });
                AddPrim(new Prim { Kind = PrimKind.Porch, A = t.Foot + Vector3.up * mid, B = new Vector3(w + 9f, h + 8f, 10f), Into = t.Into });
                mouthFeet.Add(t.Foot);
            }
            for (int r = 0; r < Rooms.Count; r++)
            {
                CaveRoom room = Rooms[r];
                AddPrim(new Prim { Kind = PrimKind.Chamber, A = room.Centre, W = room.Radius, H = room.Height });
                if (room.Radius < 22f) continue;
                int wanted = room.Radius > 30f ? 3 : 2;
                for (int c = 0, made = 0; c < 12 && made < wanted; c++) // great halls keep pillars where stalactite meets stalagmite
                {
                    float a = r * 2.39f + c * 2.1f, dist = room.Radius * (0.4f + 0.1f * (c % 3));
                    Vector3 foot = room.Centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * dist;
                    if (NearDoor(room, foot, 12f) || NearLoot(foot, 6f) || NearPillar(foot, 14f)) continue;
                    AddPrim(new Prim { Kind = PrimKind.Pillar, A = foot, W = 1.7f + 0.5f * (c % 3), H = room.Height * 1.25f });
                    made++;
                }
            }
        }

        private static void AddPrim(Prim q)
        {
            Bounds b;
            switch (q.Kind)
            {
                case PrimKind.Tunnel:
                case PrimKind.Mouth:
                    b = new Bounds(q.A, Vector3.zero); b.Encapsulate(q.B);
                    b.SetMinMax(b.min - new Vector3(q.W, 0f, q.W), b.max + new Vector3(q.W, q.Mid + q.H, q.W));
                    break;
                case PrimKind.Chamber:
                    b = new Bounds(q.A + Vector3.up * q.H * 0.5f, new Vector3(q.W * 2f, q.H, q.W * 2f));
                    break;
                case PrimKind.Porch:
                    b = new Bounds(q.A, Vector3.one * Mathf.Max(q.B.x, Mathf.Max(q.B.y, q.B.z)) * 2f);
                    break;
                default:
                    b = new Bounds(q.A + Vector3.up * q.H * 0.5f, new Vector3(q.W * 4f, q.H + 2f, q.W * 4f));
                    break;
            }
            b.Expand(Influence * 2f); // the shell, its roughness and the smooth joins reach this far
            int index = prims.Count;
            prims.Add(q); primBounds.Add(b);
            Vector3Int lo = Vector3Int.FloorToInt(b.min / BucketSize), hi = Vector3Int.FloorToInt(b.max / BucketSize);
            for (int x = lo.x; x <= hi.x; x++)
                for (int y = lo.y; y <= hi.y; y++)
                    for (int z = lo.z; z <= hi.z; z++)
                    {
                        long key = BucketKey(x, y, z);
                        if (!primBuckets.TryGetValue(key, out List<int> list)) primBuckets[key] = list = new List<int>();
                        list.Add(index);
                    }
        }

        private static bool NearLoot(Vector3 p, float distance)
        {
            foreach (Vector4 l in Loot) if (Mathf.Abs(l.y - p.y) < 4f && new Vector2(l.x - p.x, l.z - p.z).magnitude < distance) return true;
            return false;
        }

        private static bool NearPillar(Vector3 p, float distance)
        {
            foreach (Prim q in prims) if (q.Kind == PrimKind.Pillar && Mathf.Abs(q.A.y - p.y) < 4f && new Vector2(q.A.x - p.x, q.A.z - p.z).magnitude < distance) return true;
            return false;
        }

        private static float Rough(Vector3 p) => AbyssNoise.Perlin(p.x * 0.085f, p.y * 0.085f + 3.3f, p.z * 0.085f) * 2.4f + AbyssNoise.Perlin(p.x * 0.23f + 7.1f, p.y * 0.23f, p.z * 0.23f) * 0.8f;

        private static float SmoothMin(float a, float b, float k)
        {
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        /// <summary>The cave field at a point: <paramref name="air"/> is negative inside a tunnel, a chamber or a mouth,
        /// <paramref name="body"/> negative inside the rock shell, <paramref name="core"/> is the air the shell wraps.</summary>
        private static void Field(Vector3 p, out float air, out float body, out float core)
        {
            air = body = core = 1e4f;
            if (!primBuckets.TryGetValue(BucketKey(p), out List<int> list)) return;
            float rough = Rough(p), tunnels = 1e4f, halls = 1e4f, mouth = 1e4f, porch = 1e4f, pillar = 1e4f;
            int group = -1; float groupWall = 1e4f, groupFloor = 0f, groupBest = float.MaxValue;
            for (int n = 0; n < list.Count; n++)
            {
                Prim q = prims[list[n]];
                if (q.Kind == PrimKind.Tunnel || q.Kind == PrimKind.Mouth)
                {
                    Segment(q, p, out float wall, out float floorY, out float flatDist);
                    if (q.Kind == PrimKind.Mouth) { mouth = Mathf.Min(mouth, Mathf.Max(wall + rough, floorY - p.y)); continue; }
                    if (q.Group != group) // the segments of one tunnel come in a row: close the last tunnel, open this one
                    {
                        if (group >= 0) tunnels = Mathf.Min(tunnels, Mathf.Max(groupWall + rough, groupFloor - p.y));
                        group = q.Group; groupWall = 1e4f; groupBest = float.MaxValue;
                    }
                    groupWall = Mathf.Min(groupWall, wall);
                    if (flatDist < groupBest) { groupBest = flatDist; groupFloor = floorY; }
                }
                else if (q.Kind == PrimKind.Chamber)
                {
                    Vector3 off = p - q.A;
                    float hy = off.y; off.y = 0f;
                    float wall = (Mathf.Sqrt(off.sqrMagnitude / (q.W * q.W) + hy * hy / (q.H * q.H)) - 1f) * Mathf.Min(q.W, q.H);
                    halls = Mathf.Min(halls, Mathf.Max(wall + rough * 1.3f, q.A.y - p.y));
                }
                else if (q.Kind == PrimKind.Porch)
                {
                    Vector3 off = p - q.A, across = Vector3.Cross(Vector3.up, q.Into);
                    Vector3 l = new Vector3(Vector3.Dot(off, across) / q.B.x, off.y / q.B.y, Vector3.Dot(off, q.Into) / q.B.z);
                    porch = Mathf.Min(porch, (l.magnitude - 1f) * Mathf.Min(q.B.x, Mathf.Min(q.B.y, q.B.z)) + rough);
                }
                else
                {
                    float u = Mathf.Clamp01((p.y - q.A.y) / q.H), flare = 1f + 0.9f * (2f * u - 1f) * (2f * u - 1f);
                    pillar = Mathf.Min(pillar, new Vector2(p.x - q.A.x, p.z - q.A.z).magnitude - q.W * flare + rough * 0.35f);
                }
            }
            if (group >= 0) tunnels = Mathf.Min(tunnels, Mathf.Max(groupWall + rough, groupFloor - p.y));
            core = SmoothMin(tunnels, halls, SmoothJoin);
            air = Mathf.Max(Mathf.Min(core, mouth), -pillar);
            body = Mathf.Min(core - Shell, porch);
        }

        /// <summary>Field values at a point, for diagnostics.</summary>
        public static string Describe(Vector3 p)
        {
            Field(p, out float air, out float body, out float core);
            return "air " + air.ToString("F2") + " body " + body.ToString("F2") + " core " + core.ToString("F2") + " solid " + Mathf.Max(body, -air).ToString("F2");
        }

        /// <summary>One straight stretch of tube: its elliptic wall distance (cut flat behind a mouth's start), the floor height
        /// of the path under the point and the point's horizontal distance from the stretch (which picks the tunnel's floor).</summary>
        private static void Segment(Prim q, Vector3 p, out float wall, out float floorY, out float flatDist)
        {
            Vector3 c0 = q.A + Vector3.up * q.Mid, d = q.B - q.A;
            float len2 = Mathf.Max(1e-4f, d.sqrMagnitude), raw = Vector3.Dot(p - c0, d) / len2;
            float t = q.OpenStart ? Mathf.Min(raw, 1f) : Mathf.Clamp01(raw);
            Vector3 off = p - c0 - d * t;
            float hy = off.y; off.y = 0f;
            wall = (Mathf.Sqrt(off.sqrMagnitude / (q.W * q.W) + hy * hy / (q.H * q.H)) - 1f) * Mathf.Min(q.W, q.H);
            if (q.OpenStart && raw < 0f) wall = Mathf.Max(wall, -raw * Mathf.Sqrt(len2)); // cut flat at the mouth's start
            float flat2 = d.x * d.x + d.z * d.z, u = flat2 > 1e-4f ? Mathf.Clamp01(((p.x - q.A.x) * d.x + (p.z - q.A.z) * d.z) / flat2) : 0f;
            floorY = Mathf.Lerp(q.A.y, q.B.y, u);
            float fx = p.x - (q.A.x + d.x * u), fz = p.z - (q.A.z + d.z * u);
            flatDist = fx * fx + fz * fz;
        }

        private static float Value(Vector3 p, bool solid)
        {
            Field(p, out float air, out float body, out _);
            return solid ? Mathf.Max(body, -air) : air;
        }

        private static bool Inside(Vector3 p, bool solid) => solid ? Value(p, true) < 0f : Value(p, false) >= 0f;

        /// <summary>Walks from a point along a direction until it leaves the cave air (or, <paramref name="solid"/>, until it
        /// enters the rock shell) and returns that crossing.</summary>
        private static bool March(Vector3 from, Vector3 dir, float reach, bool solid, out Vector3 hit)
        {
            hit = from;
            if (Inside(from, solid)) return false;
            float lo = 0f;
            for (float d = 0.5f; d <= reach; d += 0.5f)
            {
                if (!Inside(from + dir * d, solid)) { lo = d; continue; }
                float hi = d;
                for (int k = 0; k < 6; k++) { float m = (lo + hi) * 0.5f; if (Inside(from + dir * m, solid)) hi = m; else lo = m; }
                hit = from + dir * hi;
                return true;
            }
            return false;
        }

        /// <summary>Unit normal of the surface at a point: out of the rock into the cave air (or out of the shell).</summary>
        private static Vector3 SurfaceNormal(Vector3 p, bool solid)
        {
            const float e = 0.6f;
            Vector3 g = new Vector3(Value(p + Vector3.right * e, solid) - Value(p - Vector3.right * e, solid),
                Value(p + Vector3.up * e, solid) - Value(p - Vector3.up * e, solid), Value(p + Vector3.forward * e, solid) - Value(p - Vector3.forward * e, solid));
            if (!solid) g = -g;
            return g.sqrMagnitude > 1e-8f ? g.normalized : Vector3.up;
        }

        // ------------------------------------------------------------------------------------------- terrain hooks
        /// <summary>Whether a terrain facet is cut away for a cave: it opens where it cuts into the air of a tunnel or chamber,
        /// and only when all its corners lie inside the rock shell, so the hole always has rock behind it.</summary>
        public static bool CutsFacet(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
        {
            if (prims.Count == 0) return false;
            if (!primBuckets.ContainsKey(BucketKey((a + b + c) / 3f)) && !primBuckets.ContainsKey(BucketKey(a)) && !primBuckets.ContainsKey(BucketKey(b)) && !primBuckets.ContainsKey(BucketKey(c))) return false;
            bool opens = false;
            for (int i = 0; i <= 4 && !opens; i++)
                for (int j = 0; i + j <= 4 && !opens; j++)
                {
                    Field(a + (b - a) * (i / 4f) + (c - a) * (j / 4f), out _, out _, out float core);
                    opens = core < -0.3f;
                }
            if (!opens) return false;
            Field(a, out _, out float ba, out _); Field(b, out _, out float bb, out _); Field(c, out _, out float bc, out _);
            if (ba < -0.2f && bb < -0.2f && bc < -0.2f) return true;
            UncoveredFacets++;
            return false;
        }

        /// <summary>Whether a point lies in front of any cave mouth.</summary>
        public static bool NearMouth(Vector3 p, float radius)
        {
            foreach (CaveTunnel t in Tunnels)
            {
                if (!t.HasMouth) continue;
                Vector3 m = t.Foot - t.Into * 4f;
                if (Mathf.Abs(p.y - m.y) < 8f * t.Scale + 4f && new Vector2(p.x - m.x, p.z - m.z).magnitude < radius + 4f * t.Scale) return true;
            }
            return false;
        }

        private static bool NearMouthFoot(Vector3 p, float radius)
        {
            foreach (Vector3 f in mouthFeet) if ((f - p).sqrMagnitude < radius * radius) return true;
            return false;
        }

        // ------------------------------------------------------------------------------------------- meshes
        private sealed class Lists
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Color> C = new List<Color>();
            public readonly List<int> T = new List<int>();
        }

        /// <summary>Meshes the whole cave volume (surface nets, block by block on one lattice) into the band roots and dresses
        /// every tunnel and chamber with crystals and light.</summary>
        public static void BuildAll(Transform[] bandRoots, Material rock, List<ScatterInstance> extra)
        {
            CaveTriangles = 0;
            HashSet<long> seen = new HashSet<long>();
            List<Vector3Int> blocks = new List<Vector3Int>();
            float span = Cell * Block;
            for (int i = 0; i < prims.Count; i++)
            {
                if (prims[i].Kind == PrimKind.Pillar) continue;
                Bounds b = primBounds[i];
                Vector3Int lo = Vector3Int.FloorToInt(b.min / span), hi = Vector3Int.FloorToInt(b.max / span);
                for (int x = lo.x; x <= hi.x; x++)
                    for (int y = lo.y; y <= hi.y; y++)
                        for (int z = lo.z; z <= hi.z; z++)
                            if (seen.Add(BucketKey(x, y, z))) blocks.Add(new Vector3Int(x, y, z));
            }
            Dictionary<long, Lists> meshes = new Dictionary<long, Lists>();
            foreach (Vector3Int block in blocks) MeshBlock(block, meshes);
            Flush("cave", meshes, bandRoots, rock);
            for (int i = 0; i < Tunnels.Count; i++) DressTunnel(i, Tunnels[i], bandRoots, extra);
            for (int i = 0; i < Rooms.Count; i++) DressRoom(i, Rooms[i], bandRoots, extra);
        }

        private static int CornerAt(int x, int y, int z) => (z * Corners + y) * Corners + x;
        private static int CellAt(int x, int y, int z) => (z * Cells + y) * Cells + x;

        /// <summary>Surface nets over one block: field values on its corners (plus a one-corner margin), one vertex per cell the
        /// surface crosses, one quad per crossed edge the block owns. Edges are owned by exactly one block and every value is a
        /// pure function of its world position, so neighbouring blocks stitch without a seam.</summary>
        private static void MeshBlock(Vector3Int block, Dictionary<long, Lists> meshes)
        {
            Vector3Int g0 = block * Block;
            bool solid = false, open = false;
            for (int z = 0; z < Corners; z++)
                for (int y = 0; y < Corners; y++)
                    for (int x = 0; x < Corners; x++)
                    {
                        Field(new Vector3(g0.x + x - 1, g0.y + y - 1, g0.z + z - 1) * Cell, out float air, out float body, out _);
                        float s = Mathf.Max(body, -air);
                        int i = CornerAt(x, y, z);
                        cornerS[i] = s; cornerCave[i] = -air >= body;
                        if (s < 0f) solid = true; else open = true;
                    }
            if (!solid || !open) return;
            for (int z = 0; z < Cells; z++)
                for (int y = 0; y < Cells; y++)
                    for (int x = 0; x < Cells; x++)
                    {
                        int c = CellAt(x, y, z), mask = 0;
                        cellUsed[c] = false;
                        for (int k = 0; k < 8; k++) if (cornerS[CornerAt(x + (k & 1), y + ((k >> 1) & 1), z + ((k >> 2) & 1))] < 0f) mask |= 1 << k;
                        if (mask == 0 || mask == 255) continue;
                        Vector3 sum = Vector3.zero; int count = 0;
                        for (int k = 0; k < 8; k++)
                            for (int bit = 1; bit <= 4; bit <<= 1)
                            {
                                if ((k & bit) != 0) continue;
                                int k2 = k | bit;
                                if (((mask >> k) & 1) == ((mask >> k2) & 1)) continue;
                                float s0 = cornerS[CornerAt(x + (k & 1), y + ((k >> 1) & 1), z + ((k >> 2) & 1))];
                                float s1 = cornerS[CornerAt(x + (k2 & 1), y + ((k2 >> 1) & 1), z + ((k2 >> 2) & 1))];
                                Vector3 p0 = new Vector3(k & 1, (k >> 1) & 1, (k >> 2) & 1), p1 = new Vector3(k2 & 1, (k2 >> 1) & 1, (k2 >> 2) & 1);
                                sum += p0 + (p1 - p0) * (s0 / (s0 - s1)); count++;
                            }
                        cellUsed[c] = true;
                        cellPoint[c] = (new Vector3(g0.x + x - 1, g0.y + y - 1, g0.z + z - 1) + sum / count) * Cell;
                    }
            for (int z = 1; z <= Block; z++)
                for (int y = 1; y <= Block; y++)
                    for (int x = 1; x <= Block; x++)
                    {
                        float s0 = cornerS[CornerAt(x, y, z)];
                        for (int axis = 0; axis < 3; axis++)
                        {
                            int nx = x + (axis == 0 ? 1 : 0), ny = y + (axis == 1 ? 1 : 0), nz = z + (axis == 2 ? 1 : 0);
                            float s1 = cornerS[CornerAt(nx, ny, nz)];
                            if ((s0 < 0f) == (s1 < 0f)) continue;
                            int c0, c1, c2, c3; // the four cells round this edge, in turn
                            if (axis == 0) { c0 = CellAt(x, y - 1, z - 1); c1 = CellAt(x, y, z - 1); c2 = CellAt(x, y, z); c3 = CellAt(x, y - 1, z); }
                            else if (axis == 1) { c0 = CellAt(x - 1, y, z - 1); c1 = CellAt(x, y, z - 1); c2 = CellAt(x, y, z); c3 = CellAt(x - 1, y, z); }
                            else { c0 = CellAt(x - 1, y - 1, z); c1 = CellAt(x, y - 1, z); c2 = CellAt(x, y, z); c3 = CellAt(x - 1, y, z); }
                            if (!cellUsed[c0] || !cellUsed[c1] || !cellUsed[c2] || !cellUsed[c3]) continue;
                            // the cells taken in this order wind to face +x, -y or +z; the quad must face out of the rock
                            bool flip = (axis == 1 ? -1 : 1) * (s0 < 0f ? 1 : -1) < 0;
                            bool cave = s0 < 0f ? cornerCave[CornerAt(nx, ny, nz)] : cornerCave[CornerAt(x, y, z)];
                            Quad(meshes, cellPoint[c0], cellPoint[c1], cellPoint[c2], cellPoint[c3], flip, cave);
                        }
                    }
        }

        /// <summary>Emits one surface-nets quad; the winding comes from the edge's axis and sign (topology), never from the
        /// quad's own possibly folded shape, so every face of the closed surface agrees.</summary>
        private static void Quad(Dictionary<long, Lists> meshes, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool flip, bool cave)
        {
            Vector3 centre = (a + b + c + d) * 0.25f;
            if (!cave && !NearMouthFoot(centre, 36f) && AbyssWorldGenerator.DepthInRock(PrismBowl, centre) > 12f) return; // the shell's outside deep in the rock: never seen
            if (flip) { Vector3 swap = b; b = d; d = swap; }
            Vector3 n = Vector3.Cross(b - a, c - a);
            int tile = ((Mathf.FloorToInt(centre.x / 64f) + 4096) & 8191) * 8192 + ((Mathf.FloorToInt(centre.z / 64f) + 4096) & 8191);
            Color tone = CaveTone(centre, cave, n.sqrMagnitude > 1e-8f ? n.normalized.y : 0f);
            Emit(meshes, a, b, c, tone, tile); Emit(meshes, a, c, d, tone, tile);
            CaveTriangles += 2;
        }

        private static void Emit(Dictionary<long, Lists> buckets, Vector3 a, Vector3 b, Vector3 c, Color color, int chunk)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-6f) return;
            bool ground = n.normalized.y > 0.62f;
            int band = Mathf.Min(AbyssWorldGenerator.BandOf((a.y + b.y + c.y) / 3f), 17);
            long key = ((long)chunk << 8) | ((long)band << 1) | (ground ? 1L : 0L);
            if (!buckets.TryGetValue(key, out Lists lists)) buckets[key] = lists = new Lists();
            int s = lists.V.Count;
            lists.V.Add(a); lists.V.Add(b); lists.V.Add(c);
            lists.C.Add(color); lists.C.Add(color); lists.C.Add(color);
            lists.T.Add(s); lists.T.Add(s + 1); lists.T.Add(s + 2);
        }

        private static void Flush(string id, Dictionary<long, Lists> buckets, Transform[] bandRoots, Material rock)
        {
            foreach (KeyValuePair<long, Lists> b in buckets)
            {
                int chunk = (int)(b.Key >> 8), band = (int)((b.Key >> 1) & 127); bool ground = (b.Key & 1) == 1;
                AbyssWorldGenerator.ChunkObject(id + "_c" + chunk + "_b" + band + (ground ? "_ground" : "_climb"), bandRoots[band], b.Value.V, b.Value.C, b.Value.T, rock, ground ? Constants.GroundLayer : Constants.ClimbableLayer);
            }
        }

        /// <summary>Vertex tone of a cave facet: level floors pale, walls banded with mineral strata, the hood and shell the cliff's
        /// own stone. Always under 1: only the shader's veins glow.</summary>
        private static Color CaveTone(Vector3 p, bool cave, float up)
        {
            float facet = 0.84f + 0.28f * AbyssNoise.Hash(Mathf.FloorToInt(p.x * 2f), Mathf.FloorToInt(p.y * 2f), Mathf.FloorToInt(p.z * 2f));
            Color c;
            if (!cave) c = new Color(0.8f, 0.82f, 0.98f); // the hood reads as the cliff's own lit stone
            else if (up > 0.62f) c = new Color(0.84f, 0.82f, 0.9f);
            else
            {
                float band = 0.5f + 0.5f * Mathf.Sin(p.y * 0.35f + AbyssNoise.Perlin(p.x * 0.03f, 1.7f, p.z * 0.03f) * 3f);
                c = Color.Lerp(new Color(0.66f, 0.68f, 0.9f), new Color(0.8f, 0.72f, 0.96f), band);
            }
            c *= facet;
            c.r = Mathf.Min(c.r, 0.99f); c.g = Mathf.Min(c.g, 0.99f); c.b = Mathf.Min(c.b, 0.99f); c.a = 0f;
            return c;
        }

        private static void DressTunnel(int index, CaveTunnel t, Transform[] bandRoots, List<ScatterInstance> extra)
        {
            int n = t.Path.Count;
            if (n < 3) return;
            float w = 4.6f * t.Scale, h = 4.5f * t.Scale, mid = 2.6f * t.Scale;
            Color glow = index % 2 == 0 ? new Color(0.45f, 0.82f, 1f) : new Color(0.86f, 0.52f, 1f);
            if (t.HasMouth) // the rock hood round the mouth wears an arch of glowing crystals that reads from across the shaft
            {
                Vector3 front = t.Foot - t.Into * (MouthReach + 4f);
                for (int c = 0; c < 9; c++)
                {
                    float a = Mathf.Lerp(-0.2f, Mathf.PI + 0.2f, c / 8f);
                    Vector3 start = front + t.Across * (Mathf.Cos(a) * (w + 2.5f)) + Vector3.up * (mid + Mathf.Sin(a) * (h + 2.5f));
                    if (!March(start, t.Into, MouthReach + 18f, true, out Vector3 hit)) continue;
                    Vector3 normal = SurfaceNormal(hit, true);
                    string proto = c % 3 == 0 ? "crystal_magenta" : c % 3 == 1 ? "crystal_large" : "crystal_small";
                    extra.Add(new ScatterInstance { Proto = proto, Position = hit - normal * 0.4f, Rotation = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(normal, Vector3.up, 0.3f).normalized) * Quaternion.Euler(0f, c * 47f + index * 13f, 0f), Scale = (c % 3 == 1 ? 0.95f : 0.8f) * t.Scale, Class = 0 });
                }
                for (int s = -2; s <= 2; s++) // glowing moss spills over the apron in front of the hood
                    extra.Add(new ScatterInstance { Proto = "glow_moss", Position = t.Foot - t.Into * (13f + Mathf.Abs(s) * 1.5f) + t.Across * (s * 2.6f * t.Scale), Rotation = Quaternion.Euler(0f, s * 70f + index, 0f), Scale = 1.6f, Class = 1 });
                AddLight(bandRoots, t.Path[Mathf.Min(n - 1, 4)] + Vector3.up * 4f * t.Scale, glow, 22f * t.Scale, 16f);
                AddLight(bandRoots, t.Foot - t.Into * 15f + Vector3.up * 6f * t.Scale, glow, 22f * t.Scale, 10f); // spills out of the mouth onto the terrace
            }
            float total = 0f, along = 0f, next = 12f;
            for (int i = 1; i < n; i++) total += (t.Path[i] - t.Path[i - 1]).magnitude;
            int count = 0;
            for (int i = 1; i < n - 1; i++) // crystal growths and glow along the foot of the walls
            {
                along += (t.Path[i] - t.Path[i - 1]).magnitude;
                if (along < next || along > total - 8f) continue;
                next = along + 13f;
                Vector3 dir = Horizontal(t.Path[i + 1] - t.Path[i - 1]);
                if (dir.sqrMagnitude < 1e-4f) continue;
                Vector3 side = Vector3.Cross(Vector3.up, dir.normalized) * (count % 2 == 0 ? 1f : -1f);
                if (!March(t.Path[i] + Vector3.up * 1.2f, side, w + 8f, false, out Vector3 wall)) { count++; continue; }
                Vector3 foot = new Vector3(wall.x, t.Path[i].y, wall.z) - side * 0.9f;
                extra.Add(new ScatterInstance { Proto = count % 3 == 0 ? "glow_moss" : "crystal_small", Position = foot, Rotation = Quaternion.Euler(0f, along * 41f, 0f), Scale = 0.75f * t.Scale, Class = 1 });
                if (count % 3 == 1) extra.Add(new ScatterInstance { Proto = "crystal_large", Position = foot - side * 0.8f, Rotation = Quaternion.Euler(0f, along * 17f, 0f), Scale = 0.6f * t.Scale, Class = 0 });
                if (count % 2 == 1) AddLight(bandRoots, foot + Vector3.up * 2.4f * t.Scale - side * 1.6f, count % 4 == 1 ? new Color(0.4f, 0.8f, 1f) : new Color(0.82f, 0.48f, 1f), 15f * t.Scale, 10f);
                count++;
            }
        }

        private static void DressRoom(int index, CaveRoom room, Transform[] bandRoots, List<ScatterInstance> extra)
        {
            int crystals = Mathf.RoundToInt(room.Radius * 0.9f);
            float grow = Mathf.Clamp(room.Radius / 15f, 1f, 2.2f); // crystals grow with the hall
            Vector3 eye = room.Centre + Vector3.up * 1.2f;
            for (int c = 0; c < crystals; c++) // a crystal garden along the foot of the wall
            {
                float a = c / (float)crystals * Mathf.PI * 2f + index;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                if (!March(eye, dir, room.Radius * 1.6f, false, out Vector3 wall)) continue;
                Vector3 at = new Vector3(wall.x, room.Centre.y, wall.z) - dir * 1.2f;
                if (NearDoor(room, at, 4.5f)) continue;
                string proto = c % 3 == 0 ? "crystal_large" : c % 3 == 1 ? "crystal_magenta" : "geode_rock";
                extra.Add(new ScatterInstance { Proto = proto, Position = at, Rotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f), Scale = (0.9f + (c % 4) * 0.22f) * grow, Class = 0 });
            }
            for (int c = 0; c < crystals / 2; c++) // and hanging from the dome
            {
                float a = c * 2.4f + index, r = room.Radius * (0.2f + 0.25f * (c % 3));
                if (!March(room.Centre + new Vector3(Mathf.Cos(a) * r, 2f, Mathf.Sin(a) * r), Vector3.up, room.Height * 1.5f, false, out Vector3 roof)) continue;
                extra.Add(new ScatterInstance { Proto = "crystal_hanging", Position = roof + Vector3.up * 0.3f, Rotation = Quaternion.Euler(0f, a * 57f, 0f), Scale = (0.8f + (c % 3) * 0.2f) * grow, Class = 2 });
            }
            for (int i = 0; i < prims.Count; i++) // crystals cluster round the foot of each pillar
            {
                Prim q = prims[i];
                if (q.Kind != PrimKind.Pillar || Mathf.Abs(q.A.y - room.Centre.y) > 1f || new Vector2(q.A.x - room.Centre.x, q.A.z - room.Centre.z).magnitude > room.Radius) continue;
                for (int s = 0; s < 3; s++)
                {
                    float a = s * 2.1f + i;
                    extra.Add(new ScatterInstance { Proto = s == 0 ? "crystal_magenta" : "crystal_large", Position = q.A + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (q.W * 1.9f + 0.4f), Rotation = Quaternion.Euler(0f, a * 57f, 0f), Scale = (0.8f + s * 0.2f) * grow, Class = 0 });
                }
            }
            Color glow = index % 2 == 0 ? new Color(0.42f, 0.84f, 1f) : new Color(0.86f, 0.5f, 1f);
            AddLight(bandRoots, room.Centre + Vector3.up * room.Height * 0.55f, glow, room.Radius * 2.1f, 30f);
            if (room.Radius > 20f) AddLight(bandRoots, room.Centre + Vector3.up * 3f, Color.Lerp(glow, Color.white, 0.3f), room.Radius * 1.3f, 12f); // the floor of a great hall
        }

        private static bool NearDoor(CaveRoom room, Vector3 p, float margin)
        {
            foreach (Vector4 d in room.Doors)
                if (new Vector2(p.x - d.x, p.z - d.z).magnitude < d.w + margin) return true;
            return false;
        }

        /// <summary>Lights live in proximity cells: only the caves around the explorer pay for them.</summary>
        private static void AddLight(Transform[] bandRoots, Vector3 position, Color color, float range, float intensity)
        {
            int band = Mathf.Min(AbyssWorldGenerator.BandOf(position.y), 17);
            GameObject cell = new GameObject("CaveLight"); cell.transform.SetParent(bandRoots[band], false); cell.transform.position = position;
            GameObject detail = new GameObject("Detail"); detail.transform.SetParent(cell.transform, false); detail.transform.position = position;
            Light light = detail.AddComponent<Light>();
            light.type = LightType.Point; light.color = color; light.range = range; light.intensity = intensity; light.shadows = LightShadows.None;
            detail.SetActive(false);
            cell.AddComponent<ProximityCell>().Configure(new Bounds(position, Vector3.one * Mathf.Max(range, 12f)), detail, Array.Empty<InstanceBatch>(), 10f, 10f, 85f);
        }
    }
}
