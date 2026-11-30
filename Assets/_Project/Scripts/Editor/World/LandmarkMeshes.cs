using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;

namespace Abyss.EditorTools.World
{
    /// <summary>Large one-off landforms placed on the terraces (not instanced): rock pillars with flat tops, giant goblet
    /// platforms (Weeping Canopy) and colossal trees whose branches are walkable bridges. Each returns its root object with
    /// collision split into a Climbable body and a walkable Ground top.</summary>
    public static class LandmarkMeshes
    {
        private static Color K(float r, float g, float b, float a = 0f) => new Color(r, g, b, a);

        private static GameObject Part(string name, Transform parent, MeshKit kit, Material material, int layer, bool collide)
        {
            Mesh mesh = AbyssWorldGenerator.SaveMesh(kit.Build(name), AbyssWorldGenerator.MeshFolder + "lm_" + name + ".asset");
            GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false); go.layer = layer; go.isStatic = true;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (collide) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        /// <summary>Faceted rock pillar (mesa) rising from <paramref name="foot"/>; returns the world point at the centre of its top.</summary>
        public static Vector3 Pillar(string id, Vector3 foot, float height, float radius, Transform parent, Material rock, int seed, out GameObject root)
        {
            root = new GameObject("Pillar_" + id); root.transform.SetParent(parent, false); root.isStatic = true;
            MeshKit body = new MeshKit(seed), cap = new MeshKit(seed + 1);
            int sides = 10, rings = Mathf.Max(4, Mathf.CeilToInt(height / 7f));
            List<int[]> ringIds = new List<int[]>();
            float baseY = foot.y - 6f;
            Vector3[] topRing = new Vector3[sides];
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float y = Mathf.Lerp(baseY, foot.y + height, t);
                float taper = Mathf.Lerp(1.12f, 0.88f, t) * (1f + 0.08f * Mathf.Sin(t * 9f + seed));
                int[] ids = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    float n = 1f + AbyssNoise.Perlin(Mathf.Cos(a) * 2f + seed, t * 3f, Mathf.Sin(a) * 2f) * 0.22f;
                    Vector3 p = new Vector3(foot.x + Mathf.Cos(a) * radius * taper * n, y, foot.z + Mathf.Sin(a) * radius * taper * n);
                    float tone = 0.82f + 0.25f * AbyssNoise.Hash(seed, r, s);
                    ids[s] = body.Vert(p, K(tone, tone, tone), 0f, 0f);
                    if (r == rings) topRing[s] = p;
                }
                ringIds.Add(ids);
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    body.Quad(ringIds[r][s], ringIds[r + 1][s], ringIds[r + 1][n], ringIds[r][n]);
                }
            // flat, slightly domed top with a ragged lip (snow / moss via the terrain top cover)
            Vector3 centre = foot + Vector3.up * (height + 0.4f);
            int c0 = cap.Vert(centre, K(1f, 1f, 1f, 1f), 0f, 0f);
            int[] lip = new int[sides];
            for (int s = 0; s < sides; s++) lip[s] = cap.Vert(topRing[s] + Vector3.up * cap.Rand(-0.2f, 0.25f), K(1f, 1f, 1f, 1f), 0f, 0f);
            for (int s = 0; s < sides; s++) cap.Tri(c0, lip[(s + 1) % sides], lip[s]);
            Part("pillar_body_" + id, root.transform, body, rock, Constants.ClimbableLayer, true);
            Part("pillar_top_" + id, root.transform, cap, rock, Constants.GroundLayer, true);
            return centre;
        }

        /// <summary>Giant goblet: a curved stem carrying a wide mossy disc with a raised rim (walkable top).</summary>
        public static Vector3 Goblet(string id, Vector3 foot, float height, float discRadius, Transform parent, Material terrain, Material water, int seed, out GameObject root)
        {
            root = new GameObject("Goblet_" + id); root.transform.SetParent(parent, false); root.isStatic = true;
            MeshKit stem = new MeshKit(seed), disc = new MeshKit(seed + 3);
            Vector3 bend = new Vector3(stem.Rand(-1f, 1f), 0f, stem.Rand(-1f, 1f)).normalized * height * 0.08f;
            Vector3 prev = foot + Vector3.down * 4f; float stemRadius = Mathf.Clamp(discRadius * 0.18f, 2.2f, 4.5f);
            const int segments = 6;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 p = foot + Vector3.up * height * t + bend * Mathf.Sin(t * Mathf.PI);
                float r0 = stemRadius * Mathf.Lerp(1.25f, 0.85f, (i - 1) / (float)segments), r1 = stemRadius * Mathf.Lerp(1.25f, 0.85f, t);
                if (i == segments) r1 = stemRadius * 1.6f; // flares into the cup
                stem.Tube(prev, p, r0, r1, 8, K(0.55f, 0.52f, 0.42f), K(0.6f, 0.58f, 0.46f), 0f, 0f, 0f, false, false, 0.3f, 0.08f);
                prev = p;
            }
            Vector3 top = prev + Vector3.up * 0.6f;
            const int sides = 18;
            int centre = disc.Vert(top, K(1f, 1f, 1f, 1f), 0f, 0f);
            int[] inner = new int[sides], rim = new int[sides], outer = new int[sides], under = new int[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                float n = 1f + AbyssNoise.Perlin(Mathf.Cos(a) * 1.5f + seed, Mathf.Sin(a) * 1.5f, 0.7f) * 0.12f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                inner[s] = disc.Vert(top + d * discRadius * 0.82f * n + Vector3.down * 0.15f, K(1f, 1f, 1f, 1f), 0f, 0f);
                rim[s] = disc.Vert(top + d * discRadius * n + Vector3.up * 0.55f, K(0.95f, 1f, 0.95f, 1f), 0f, 0f);
                outer[s] = disc.Vert(top + d * discRadius * 1.04f * n + Vector3.down * 0.9f, K(0.7f, 0.72f, 0.6f), 0f, 0f);
                under[s] = disc.Vert(prev + d * stemRadius * 1.5f + Vector3.down * 0.5f, K(0.45f, 0.45f, 0.38f), 0f, 0f);
            }
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                disc.Tri(centre, inner[n], inner[s]);
                disc.Quad(inner[s], inner[n], rim[n], rim[s]);
                disc.Quad(rim[s], rim[n], outer[n], outer[s]);
                disc.Quad(outer[s], outer[n], under[n], under[s]);
            }
            Part("goblet_stem_" + id, root.transform, stem, terrain, Constants.ClimbableLayer, true);
            Part("goblet_cup_" + id, root.transform, disc, terrain, Constants.GroundLayer, true);
            // rain collects in the cup
            MeshKit pond = new MeshKit(seed + 7);
            int pc = pond.Vert(top + Vector3.up * 0.05f, K(1f, 1f, 1f, 0.9f), 0.5f, 0f);
            int first = pond.V.Count;
            for (int s = 0; s < sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                pond.V.Add(top + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * discRadius * 0.6f + Vector3.up * 0.05f); pond.C.Add(K(1f, 1f, 1f, 0.35f)); pond.U.Add(new Vector2(s / (float)sides, 0f));
            }
            for (int s = 0; s < sides; s++) pond.Tri(pc, first + (s + 1) % sides, first + s);
            GameObject p2 = Part("goblet_pond_" + id, root.transform, pond, water, 0, false);
            p2.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return top;
        }

        /// <summary>Colossal tree: buttressed trunk with walkable horizontal limbs ending in canopy clumps; returns limb tips.</summary>
        public static List<Vector3> GiantTree(string id, Vector3 foot, float height, Transform parent, Material bark, Material foliage, int seed, out GameObject root)
        {
            root = new GameObject("GiantTree_" + id); root.transform.SetParent(parent, false); root.isStatic = true;
            MeshKit trunk = new MeshKit(seed), limbs = new MeshKit(seed + 1), crown = new MeshKit(seed + 2);
            Color barkDark = K(0.3f, 0.22f, 0.16f), barkLight = K(0.46f, 0.34f, 0.24f);
            float radius = Mathf.Clamp(height * 0.055f, 4f, 7.5f);
            Vector3 prev = foot + Vector3.down * 5f;
            const int segments = 8;
            Vector3 drift = new Vector3(trunk.Rand(-1f, 1f), 0f, trunk.Rand(-1f, 1f)).normalized * height * 0.05f;
            List<Vector3> spine = new List<Vector3>();
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 p = foot + Vector3.up * height * t + drift * Mathf.Sin(t * Mathf.PI * 0.8f);
                trunk.Tube(prev, p, radius * Mathf.Lerp(1.35f, 0.55f, (i - 1) / (float)segments), radius * Mathf.Lerp(1.35f, 0.55f, t), 10, barkDark, barkLight, 0f, 0f, 0f, false, i == segments, t * 0.7f, 0.1f);
                spine.Add(p); prev = p;
            }
            for (int i = 0; i < 7; i++) // flaring buttress roots
            {
                float a = i / 7f * Mathf.PI * 2f + trunk.Rand(-0.2f, 0.2f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                trunk.Tube(foot + d * radius * 0.6f + Vector3.up * radius * 1.6f, foot + d * radius * trunk.Rand(2.6f, 3.6f) + Vector3.down * 1.5f, radius * 0.45f, radius * 0.18f, 6, barkDark, barkDark * 0.85f, 0f, 0f, 0f, false, true);
            }
            List<Vector3> tips = new List<Vector3>();
            int limbCount = 4;
            for (int b = 0; b < limbCount; b++)
            {
                float t = Mathf.Lerp(0.42f, 0.85f, b / (float)(limbCount - 1));
                Vector3 at = spine[Mathf.Clamp(Mathf.RoundToInt(t * segments) - 1, 0, segments - 1)];
                float a = b * 2.2f + seed;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0.08f, Mathf.Sin(a)).normalized;
                float length = limbs.Rand(32f, 48f), thick = radius * limbs.Rand(0.42f, 0.55f);
                Vector3 mid = at + dir * length * 0.55f + Vector3.up * 1.5f;
                Vector3 tip = at + dir * length + Vector3.up * limbs.Rand(3f, 7f);
                limbs.Tube(at, mid, thick, thick * 0.8f, 8, barkDark, barkLight, 0f, 0f, 0f, false, false, 0.3f, 0.06f);
                limbs.Tube(mid, tip, thick * 0.8f, thick * 0.45f, 8, barkLight, barkDark, 0f, 0f, 0f, false, true, 0.3f, 0.06f);
                tips.Add(tip + Vector3.up * thick * 0.45f);
                for (int c = 0; c < 5; c++)
                {
                    Vector3 p = tip + new Vector3(crown.Rand(-7f, 7f), crown.Rand(1f, 7f), crown.Rand(-7f, 7f));
                    float s = crown.Rand(5f, 8.5f);
                    crown.Blob(p, new Vector3(s, s * 0.7f, s), K(0.15f, 0.34f, 0.17f), K(0.38f, 0.62f, 0.27f), 0.6f, 0.15f);
                }
            }
            for (int c = 0; c < 7; c++)
            {
                Vector3 p = prev + new Vector3(crown.Rand(-12f, 12f), crown.Rand(-2f, 8f), crown.Rand(-12f, 12f));
                float s = crown.Rand(7f, 11f);
                crown.Blob(p, new Vector3(s, s * 0.7f, s), K(0.14f, 0.32f, 0.16f), K(0.36f, 0.6f, 0.26f), 0.6f, 0.12f);
            }
            Part("giant_trunk_" + id, root.transform, trunk, bark, Constants.ClimbableLayer, true);
            Part("giant_limbs_" + id, root.transform, limbs, bark, Constants.GroundLayer, true);
            GameObject canopy = Part("giant_crown_" + id, root.transform, crown, foliage, 0, false);
            canopy.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            for (int t = 0; t < tips.Count; t++)
            {
                GameObject soft = new GameObject("CrownCushion_" + t); soft.transform.SetParent(root.transform, false); soft.transform.position = tips[t] + Vector3.up * 4f;
                AbyssWorldGenerator.AddCushion(soft, CushionKind.Canopy, Vector3.zero, 12f); // falling into the crown slows the explorer
            }
            return tips;
        }
    }
}
