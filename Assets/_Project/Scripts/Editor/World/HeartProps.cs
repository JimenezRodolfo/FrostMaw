using UnityEngine;

namespace Abyss.EditorTools.World
{
    /// <summary>Procedural props of the Dark Pulse (layer 6): pale glowing veins, flesh pods, bone spires, polyps, the soft bed
    /// under the Garden's funnel and the Guardian's altar. Vertex alpha marks the parts that glow (and pulse with the heartbeat).</summary>
    public static class HeartProps
    {
        private static Color K(float r, float g, float b, float a = 0f) => new Color(r, g, b, a);
        private static readonly Color Flesh = K(0.26f, 0.15f, 0.22f), FleshLight = K(0.46f, 0.27f, 0.36f), Bone = K(0.8f, 0.76f, 0.7f), BoneDark = K(0.5f, 0.46f, 0.44f);
        private static readonly Color Pale = K(0.8f, 0.88f, 1f, 0.95f), PaleSoft = K(0.62f, 0.7f, 0.92f, 0.55f), Stone = K(0.2f, 0.18f, 0.24f), StoneLight = K(0.34f, 0.3f, 0.38f);

        /// <summary>Radius and height of the Guardian's altar platform.</summary>
        public const float AltarRadius = 9f, AltarHeight = 1.2f;

        /// <summary>Builds a prop of this module; false when the id belongs elsewhere.</summary>
        public static bool TryBuild(string id, MeshKit k)
        {
            switch (id)
            {
                case "vein_tendril": // pale veins that rise out of the rock and curl, tips glowing
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i / 4f * Mathf.PI * 2f + k.Rand(-0.4f, 0.4f);
                        Vector3 p = new Vector3(Mathf.Cos(a) * k.Rand(0.2f, 0.7f), 0f, Mathf.Sin(a) * k.Rand(0.2f, 0.7f));
                        Vector3 dir = new Vector3(Mathf.Cos(a) * 0.4f, 1f, Mathf.Sin(a) * 0.4f).normalized;
                        float r = k.Rand(0.12f, 0.18f);
                        int segments = 5;
                        for (int s = 0; s < segments; s++)
                        {
                            float t = s / (float)segments;
                            Vector3 next = p + dir * k.Rand(0.45f, 0.7f);
                            Color c0 = Color.Lerp(Flesh, PaleSoft, t), c1 = Color.Lerp(Flesh, Pale, (s + 1f) / segments);
                            k.Tube(p, next, r * (1f - t * 0.7f), r * (1f - (s + 1f) / segments * 0.7f), 5, c0, c1, t * 0.5f, (s + 1f) / segments * 0.5f, 0.3f, s == 0, s == segments - 1);
                            p = next;
                            dir = (Quaternion.Euler(k.Rand(-30f, 30f), k.Rand(-40f, 40f), k.Rand(-30f, 30f)) * dir + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.35f).normalized;
                        }
                        k.Rock(p, Vector3.one * r * 1.6f, Pale, Pale, 0f, 0.1f, 0, 0.95f);
                    }
                    return true;
                case "heart_pod": // a flesh sac that glows from inside through its seams
                    k.Rock(Vector3.up * 1.05f, new Vector3(1.25f, 1.45f, 1.2f), Flesh, FleshLight, 0.4f, 0.22f, 2);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i / 5f * Mathf.PI * 2f + 0.3f;
                        Vector3 seam = new Vector3(Mathf.Cos(a) * 1.08f, 1.1f, Mathf.Sin(a) * 1.02f);
                        k.Tube(seam + Vector3.down * 0.75f, seam + Vector3.up * 0.65f, 0.13f, 0.08f, 4, PaleSoft, Pale, 0f, 0f, 0f, true, true);
                    }
                    k.Rock(Vector3.up * 2.45f, new Vector3(0.36f, 0.3f, 0.36f), Pale, Pale, 0f, 0.1f, 1, 0.9f);
                    for (int i = 0; i < 6; i++) // roots of vein gripping the ground
                    {
                        float a = k.Rand(0f, Mathf.PI * 2f);
                        Vector3 from = new Vector3(Mathf.Cos(a) * 0.9f, 0.35f, Mathf.Sin(a) * 0.9f);
                        k.Tube(from, from + new Vector3(Mathf.Cos(a) * k.Rand(1.2f, 2.2f), -0.3f, Mathf.Sin(a) * k.Rand(1.2f, 2.2f)), 0.16f, 0.05f, 4, Flesh, PaleSoft, 0f, 0f, 0f, false, false);
                    }
                    return true;
                case "bone_spire": // a tall spire of fused bone, ringed like a spine
                    {
                        Vector3 p = Vector3.zero, lean = new Vector3(k.Rand(-0.12f, 0.12f), 1f, k.Rand(-0.12f, 0.12f)).normalized;
                        const int drums = 7;
                        for (int d = 0; d < drums; d++)
                        {
                            float t = d / (float)drums, r0 = Mathf.Lerp(0.95f, 0.12f, t), r1 = Mathf.Lerp(0.95f, 0.12f, (d + 1f) / drums);
                            Vector3 next = p + lean * k.Rand(1.05f, 1.3f);
                            k.Tube(p, next, r0, r1, 6, Color.Lerp(BoneDark, Bone, t), Bone, 0f, 0f, 0f, d == 0, d == drums - 1, 0.2f, 0.06f);
                            if (d > 0 && d < drums - 1) k.Tube(p - lean * 0.08f, p + lean * 0.08f, r0 * 1.22f, r0 * 1.22f, 6, Bone, Bone, 0f, 0f, 0f, true, true); // vertebral ring
                            p = next;
                            lean = (Quaternion.Euler(k.Rand(-6f, 6f), 0f, k.Rand(-6f, 6f)) * lean).normalized;
                        }
                        k.Rock(Vector3.up * 0.2f, new Vector3(1.6f, 0.5f, 1.5f), Stone, StoneLight, 0.3f, 0.2f, 1);
                        k.Tube(Vector3.up * 0.6f, Vector3.up * 0.6f + new Vector3(0.9f, 1.6f, 0.2f), 0.08f, 0.05f, 4, PaleSoft, Pale, 0f, 0f, 0f, false, true); // a vein climbs it
                    }
                    return true;
                case "pale_polyp": // soft glowing polyps: passable, they light the way
                    for (int i = 0; i < 9; i++)
                    {
                        float a = k.Rand(0f, Mathf.PI * 2f), r = Mathf.Sqrt(k.Rand(0f, 1f)) * 0.9f, h = k.Rand(0.25f, 0.85f);
                        Vector3 at = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                        k.Tube(at, at + Vector3.up * h, 0.06f, 0.05f, 4, Flesh, FleshLight, 0f, 0.6f, 0.5f, false, false);
                        k.Rock(at + Vector3.up * (h + 0.07f), new Vector3(0.13f, 0.1f, 0.13f), Pale, Pale, 0f, 0.1f, 0, 0.9f);
                    }
                    return true;
                case "vein_hanging": // glowing strands from overhangs and the roof
                    for (int i = 0; i < 4; i++) k.Hanging(new Vector3(k.Rand(-1f, 1f), 0f, k.Rand(-0.4f, 0.4f)), k.Rand(5f, 12f), 0.12f, 8, Flesh, PaleSoft, 5f, 0.35f, Pale);
                    return true;
                case "heart_bed": // the soft bed of pale fungus under the Garden's funnel
                    WorldProps.Mound(k, WorldProps.BedRadius, WorldProps.BedHeight, at =>
                    {
                        float drift = Mathf.Clamp01(AbyssNoise.Perlin(at.x * 0.11f, at.y * 0.2f, at.z * 0.11f) * 1.4f + 0.5f);
                        return Color.Lerp(K(0.36f, 0.3f, 0.42f), K(0.72f, 0.74f, 0.86f), drift);
                    });
                    for (int i = 0; i < 260; i++)
                    {
                        float a = k.Rand(0f, Mathf.PI * 2f), r = Mathf.Sqrt(k.Rand(0f, 1f)) * (WorldProps.BedRadius - 1f), h = k.Rand(0.2f, 0.55f);
                        Vector3 at = new Vector3(Mathf.Cos(a) * r, WorldProps.MoundHeight(r, WorldProps.BedRadius, WorldProps.BedHeight) - 0.04f, Mathf.Sin(a) * r);
                        k.Tube(at, at + Vector3.up * h, 0.05f, 0.04f, 4, FleshLight, FleshLight, 0f, 0.5f, 0.4f, false, false);
                        k.Rock(at + Vector3.up * (h + 0.06f), new Vector3(0.12f, 0.08f, 0.12f), i % 3 == 0 ? Pale : PaleSoft, Pale, 0f, 0.1f, 0, i % 3 == 0 ? 0.95f : 0.6f);
                    }
                    return true;
                default: return false;
            }
        }

        /// <summary>Whether a prop renders with the two-sided foliage material.</summary>
        public static bool TwoSided(string id) => id == "vein_hanging" || id == "heart_bed";

        /// <summary>The Guardian's altar over the pit: a round dais of black stone, glowing runes and a ring of bone pillars,
        /// split into walkable Ground and Climbable chunks with collision. <paramref name="towardPit"/> points from the altar to the pit.</summary>
        public static void BuildAltar(Vector3 centre, Vector3 towardPit, Transform parent, Material material)
        {
            MeshKit k = new MeshKit(6606);
            const int sides = 28, steps = 4;
            float yaw = Mathf.Atan2(towardPit.x, towardPit.z) * Mathf.Rad2Deg;
            // the dais: four solid stepped drums, each one a single stride up, every face turned the right way
            for (int step = 0; step < steps; step++)
                Drum(k, centre, AltarRadius - step * 1.6f, -1.5f, AltarHeight * (step + 1) / steps, sides, Color.Lerp(Stone, StoneLight, step * 0.2f), Color.Lerp(StoneLight, Stone, 0.3f));
            for (int i = 0; i < sides; i += 2) // runes around the second ring
            {
                float a = i / (float)sides * Mathf.PI * 2f, r = AltarRadius - 2.4f;
                Vector3 at = centre + new Vector3(Mathf.Cos(a) * r, AltarHeight * 2f / steps + 0.03f, Mathf.Sin(a) * r);
                WorldProps.Box(k, at, new Vector3(0.3f, 0.06f, 0.9f), Pale, Pale, -a * Mathf.Rad2Deg);
            }
            WorldProps.Box(k, centre + Vector3.up * (AltarHeight + 0.5f), new Vector3(3.2f, 1f, 2.2f), Stone, StoneLight, yaw); // the slab
            WorldProps.Box(k, centre + Vector3.up * (AltarHeight + 1.03f), new Vector3(2.2f, 0.06f, 1.2f), Pale, Pale, yaw);
            for (int p = 1; p < 6; p++) // bone pillars, open toward the pit, curling inward like claws
            {
                float a = (yaw + p * 60f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), foot = centre + dir * (AltarRadius + 1.6f);
                float h = k.Rand(7f, 10f);
                Vector3 knee = foot + Vector3.up * h, tip = knee + Vector3.up * 1.8f - dir * 1.6f;
                Spike(k, foot + Vector3.down * 1.5f, knee, 0.8f, 0.42f, 7, BoneDark, Bone);
                Spike(k, knee, tip, 0.42f, 0.04f, 7, Bone, Bone);
                Spike(k, foot + Vector3.up * 2.5f - dir * 0.6f, knee - dir * 0.3f, 0.12f, 0.08f, 4, PaleSoft, Pale); // a vein climbs it
            }
            WorldProps.SplitIntoChunks("heart_altar", k, parent, material);
        }

        /// <summary>One triangle whose front face points along <paramref name="wanted"/> (Unity winding: clockwise from the front).</summary>
        private static void Face(MeshKit k, Vector3 a, Vector3 b, Vector3 c, Color colour, Vector3 wanted)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), wanted) < 0f) { Vector3 swap = b; b = c; c = swap; }
            Color tone = colour * k.Rand(0.93f, 1.05f); tone.a = colour.a;
            k.Tri(k.Vert(a, tone, 0f, 0f), k.Vert(b, tone, 0f, 0f), k.Vert(c, tone, 0f, 0f));
        }

        /// <summary>A closed round step: a top facing up and a wall facing out.</summary>
        private static void Drum(MeshKit k, Vector3 centre, float radius, float bottom, float top, int sides, Color wall, Color cap)
        {
            Vector3 lid = centre + Vector3.up * top;
            for (int s = 0; s < sides; s++)
            {
                float a0 = s / (float)sides * Mathf.PI * 2f, a1 = (s + 1) / (float)sides * Mathf.PI * 2f;
                Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 t0 = lid + d0 * radius, t1 = lid + d1 * radius, b0 = centre + d0 * radius + Vector3.up * bottom, b1 = centre + d1 * radius + Vector3.up * bottom;
                Vector3 outward = (d0 + d1).normalized;
                Face(k, t0, t1, b1, wall, outward); Face(k, t0, b1, b0, wall, outward);
                Face(k, lid, t0, t1, cap, Vector3.up);
            }
        }

        /// <summary>A closed tapered prism from <paramref name="from"/> to <paramref name="to"/>, faces turned outward, capped.</summary>
        private static void Spike(MeshKit k, Vector3 from, Vector3 to, float r0, float r1, int sides, Color c0, Color c1)
        {
            Vector3 axis = (to - from).normalized;
            Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized, fwd = Vector3.Cross(side, axis);
            Color mid = Color.Lerp(c0, c1, 0.5f);
            for (int s = 0; s < sides; s++)
            {
                float a0 = s / (float)sides * Mathf.PI * 2f, a1 = (s + 1) / (float)sides * Mathf.PI * 2f;
                Vector3 d0 = side * Mathf.Cos(a0) + fwd * Mathf.Sin(a0), d1 = side * Mathf.Cos(a1) + fwd * Mathf.Sin(a1);
                Vector3 p0 = from + d0 * r0, p1 = from + d1 * r0, q0 = to + d0 * r1, q1 = to + d1 * r1;
                Vector3 outward = (d0 + d1).normalized;
                Face(k, p0, p1, q1, mid, outward); Face(k, p0, q1, q0, mid, outward);
                Face(k, from, p1, p0, c0, -axis);
                if (r1 > 0.05f) Face(k, to, q0, q1, c1, axis);
            }
        }
    }
}
