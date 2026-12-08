using UnityEngine;

namespace Abyss.EditorTools.World
{
    /// <summary>Distinct, readable rock models for resource deposits that used to be greybox shapes: a split geode with a glowing
    /// gold cluster for bronze relics and a dark heart-stone for the deepest relic. Vertex alpha marks the glowing parts.</summary>
    public static class ResourceRocks
    {
        private static Color K(float r, float g, float b, float a = 0f) => new Color(r, g, b, a);
        private static readonly Color Rock = K(0.3f, 0.29f, 0.33f), RockTop = K(0.55f, 0.56f, 0.6f), Gold = K(1f, 0.78f, 0.3f), Amber = K(0.95f, 0.55f, 0.18f);
        private static readonly Color Basalt = K(0.12f, 0.1f, 0.13f), Ember = K(1f, 0.25f, 0.3f), Bronze = K(0.62f, 0.44f, 0.22f);

        /// <summary>Mesh id used for a resource definition's deposit, or null when it keeps its own model.</summary>
        public static string MeshFor(string definition)
        {
            switch (definition)
            {
                case "quartz": return "ore_quartz";
                case "relic": return "relic_geode";
                case "layer_1_relic": return "relic_ice";
                case "layer_2_relic": return "jade_idol";
                case "layer_3_relic": return "relic_ash";
                case "layer_4_relic": return "relic_prism";
                case "layer_5_relic": return "relic_geode";
                case "layer_6_relic": return "relic_heartstone";
                case "crystal": return "ore_crystal";
                case "crystal_shard": return "ore_shard";
                case "chitin": return "ore_chitin";
                case "resin": return "resin_node";
                case "herb": return "herb_plant";
                case "wood": return "wood_pile";
                case "water": return "spring";
                default: return null;
            }
        }

        /// <summary>Builds a rock of this module; false when the id belongs elsewhere.</summary>
        public static bool TryBuild(string id, MeshKit k)
        {
            switch (id)
            {
                case "relic_geode": // a cracked boulder split open around a glowing gold cluster, bronze plates fused to its flanks
                    k.Rock(new Vector3(-0.32f, 0.38f, 0f), new Vector3(0.55f, 0.75f, 0.7f), Rock, RockTop, 0.35f, 0.3f);
                    k.Rock(new Vector3(0.34f, 0.32f, 0.05f), new Vector3(0.5f, 0.64f, 0.66f), Rock * 0.92f, RockTop, 0.35f, 0.3f);
                    k.Rock(new Vector3(0f, 0.12f, 0f), new Vector3(0.62f, 0.2f, 0.55f), Rock * 0.8f, Rock, 0f, 0.2f, 0);
                    for (int i = 0; i < 7; i++)
                    {
                        Vector3 dir = (Vector3.up + new Vector3(k.Rand(-0.55f, 0.55f), 0f, k.Rand(-0.5f, 0.5f))).normalized;
                        k.Crystal(new Vector3(k.Rand(-0.12f, 0.12f), 0.3f, k.Rand(-0.18f, 0.18f)), dir, k.Rand(0.45f, 1.05f), k.Rand(0.08f, 0.15f), i % 3 == 0 ? Amber : Gold, 0.85f);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i / 3f * Mathf.PI * 2f + 0.4f;
                        Vector3 p = new Vector3(Mathf.Cos(a) * 0.62f, 0.35f + i * 0.08f, Mathf.Sin(a) * 0.55f);
                        k.Rock(p, new Vector3(0.16f, 0.2f, 0.06f), Bronze, Bronze * 1.2f, 0f, 0.15f, 0, 0.25f);
                    }
                    return true;
                case "relic_heartstone": // black basalt knuckle cracked by pulsing red seams, one ember eye on top
                    k.Rock(Vector3.up * 0.45f, new Vector3(0.8f, 0.85f, 0.75f), Basalt, Basalt * 1.6f, 0.2f, 0.35f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i / 5f * Mathf.PI * 2f + k.Rand(-0.3f, 0.3f);
                        Vector3 d = new Vector3(Mathf.Cos(a), k.Rand(-0.2f, 0.5f), Mathf.Sin(a)).normalized;
                        k.Tube(Vector3.up * 0.45f + d * 0.42f, Vector3.up * 0.45f + d * 0.82f, 0.07f, 0.03f, 4, K(Ember.r, Ember.g, Ember.b, 0.7f), K(Ember.r, Ember.g, Ember.b, 0.95f), 0f, 0f, 0f, true, true);
                    }
                    k.Rock(Vector3.up * 1.15f, Vector3.one * 0.2f, K(Ember.r, Ember.g, Ember.b, 0.95f), K(1f, 0.6f, 0.5f, 0.95f), 0f, 0.1f, 0, 0.95f);
                    return true;
                case "stage_snow": // tutorial clip stage: a wide snowfield with a few drifts
                    k.Rock(Vector3.down * 0.45f, new Vector3(16f, 0.5f, 16f), K(0.84f, 0.88f, 0.95f), K(0.93f, 0.95f, 1f), 1f, 0.04f, 2);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i / 6f * Mathf.PI * 2f + 0.5f, r = k.Rand(5f, 11f);
                        k.Rock(new Vector3(Mathf.Cos(a) * r, -0.1f, Mathf.Sin(a) * r), new Vector3(k.Rand(1.2f, 2.4f), k.Rand(0.3f, 0.7f), k.Rand(1.2f, 2.4f)), K(0.86f, 0.9f, 0.96f), K(0.95f, 0.97f, 1f), 1f, 0.1f);
                    }
                    return true;
                case "stage_cliff": // tutorial clip stage: a climbable rock face (its front at z = 0, rising behind)
                    for (int row = 0; row < 4; row++)
                        for (int col = -2; col <= 2; col++)
                            k.Rock(new Vector3(col * 1.5f + k.Rand(-0.3f, 0.3f), 0.8f + row * 1.6f, 0.8f + k.Rand(-0.15f, 0.2f)), new Vector3(k.Rand(1f, 1.3f), k.Rand(1f, 1.2f), 0.9f), Rock, RockTop, row == 3 ? 0.6f : 0.15f, 0.3f);
                    return true;
                case "stage_piton": // tutorial clip stage: a steel piton driven along +Z, its eye ring outside the wall
                    k.Tube(Vector3.zero, Vector3.forward * 0.3f, 0.035f, 0.008f, 5, K(0.55f, 0.58f, 0.62f), K(0.4f, 0.42f, 0.46f), 0f, 0f, 0f, true, true);
                    k.Rock(Vector3.back * 0.04f, new Vector3(0.09f, 0.09f, 0.03f), K(0.6f, 0.62f, 0.66f), K(0.75f, 0.77f, 0.8f), 0f, 0.05f, 0);
                    k.Tube(Vector3.back * 0.04f, Vector3.back * 0.04f + Vector3.down * 0.9f, 0.012f, 0.012f, 4, K(0.75f, 0.55f, 0.3f), K(0.7f, 0.5f, 0.28f), 0f, 0f, 0f, false, false);
                    return true;
                case "waystone": // a carved pillar on a stepped plinth, rune grooves glowing faintly in its flanks
                    k.Rock(Vector3.up * 0.16f, new Vector3(1.15f, 0.22f, 1.15f), Rock * 0.85f, RockTop, 0.4f, 0.12f, 0);
                    k.Rock(Vector3.up * 0.38f, new Vector3(0.8f, 0.18f, 0.8f), Rock, RockTop, 0.5f, 0.1f, 0);
                    k.Tube(Vector3.up * 0.45f, Vector3.up * 2.55f, 0.42f, 0.27f, 6, Rock * 0.95f, RockTop * 0.9f, 0f, 0f, 0f, false, true);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i / 3f * Mathf.PI * 2f + 0.3f;
                        Vector3 face = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        for (int r = 0; r < 3; r++)
                            k.Rock(Vector3.up * (0.9f + r * 0.48f) + face * (0.38f - r * 0.035f), new Vector3(0.07f, 0.18f, 0.07f), K(0.35f, 0.7f, 0.95f, 0.55f), K(0.6f, 0.9f, 1f, 0.6f), 0f, 0.05f, 0, 0.55f);
                    }
                    k.Rock(Vector3.up * 2.62f, new Vector3(0.36f, 0.14f, 0.36f), Rock * 0.8f, RockTop, 0.3f, 0.08f, 0);
                    return true;
                case "waystone_beacon": // the awakened crystal floating over the pillar
                    k.Crystal(Vector3.up * 2.72f, Vector3.up, 0.95f, 0.2f, K(0.45f, 0.85f, 1f, 0.95f), 0.95f);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i / 4f * Mathf.PI * 2f;
                        k.Crystal(Vector3.up * 2.75f + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.12f, (Vector3.up + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.7f).normalized, 0.42f, 0.09f, K(0.6f, 0.92f, 1f, 0.9f), 0.9f);
                    }
                    return true;
                case "held_axe": HeldAxe(k, false, false); return true;
                case "held_axe_worn": HeldAxe(k, false, true); return true;
                case "held_axe_improvised": HeldAxe(k, true, false); return true;
                case "held_axe_improvised_worn": HeldAxe(k, true, true); return true;
                default: return false;
            }
        }

        /// <summary>Hand length of the held axe models (grip end at the origin, haft along +Y, blade toward +Z).</summary>
        public const float HeldAxeLength = 0.8f;

        private static void HeldAxe(MeshKit k, bool improvised, bool worn)
        {
            Color wood = improvised ? K(0.5f, 0.36f, 0.22f) : K(0.42f, 0.25f, 0.13f), woodDark = wood * 0.75f;
            Color steel = improvised ? K(0.62f, 0.7f, 0.78f) : K(0.5f, 0.54f, 0.6f), edge = improvised ? K(0.82f, 0.92f, 1f) : K(0.92f, 0.95f, 1f);
            if (worn) { wood *= 0.8f; steel *= 0.75f; edge *= 0.8f; }
            float top = HeldAxeLength;
            k.Tube(Vector3.zero, Vector3.up * top, 0.022f, 0.026f, 6, woodDark, wood, 0f, 0f, 0f, true, true);
            float headY = top - 0.13f;
            if (improvised) // a knapped quartz wedge lashed to the haft
            {
                Wedge(k, new Vector3(0f, headY, 0.02f), 0.2f, 0.16f, 0.05f, steel, edge, worn);
                for (int i = 0; i < 3; i++) k.Tube(new Vector3(-0.03f, headY - 0.06f + i * 0.045f, -0.03f), new Vector3(0.03f, headY - 0.06f + i * 0.045f, 0.03f), 0.032f, 0.032f, 6, K(0.72f, 0.58f, 0.36f), K(0.6f, 0.46f, 0.28f), 0f, 0f, 0f, true, true);
            }
            else // a forged bit with a short poll behind the eye
            {
                Wedge(k, new Vector3(0f, headY, 0.02f), 0.24f, 0.2f, 0.045f, steel, edge, worn);
                k.Tube(new Vector3(0f, headY, -0.07f), new Vector3(0f, headY, 0.03f), 0.04f, 0.045f, 6, steel * 0.85f, steel, 0f, 0f, 0f, true, true);
            }
        }

        /// <summary>Flat axe bit: thick at the eye, flaring and thinning to a bright edge toward +Z.</summary>
        private static void Wedge(MeshKit k, Vector3 eye, float reach, float flare, float thickness, Color body, Color edge, bool chipped)
        {
            float half = thickness * 0.5f, back = flare * 0.35f, front = flare * 0.5f;
            float chip = chipped ? flare * 0.18f : 0f;
            Vector3[] p =
            {
                eye + new Vector3(-half, -back, 0f), eye + new Vector3(half, -back, 0f), eye + new Vector3(half, back, 0f), eye + new Vector3(-half, back, 0f),
                eye + new Vector3(-0.004f, -front, reach), eye + new Vector3(0.004f, -front, reach), eye + new Vector3(0.004f, front - chip, reach - chip * 0.4f), eye + new Vector3(-0.004f, front - chip, reach - chip * 0.4f),
            };
            int[] v = new int[8];
            for (int i = 0; i < 8; i++) v[i] = k.Vert(p[i], i < 4 ? body : edge, 0f, 0f);
            k.Quad(v[0], v[3], v[2], v[1]); // eye face
            k.Quad(v[4], v[5], v[6], v[7]); // edge
            k.Quad(v[0], v[1], v[5], v[4]); // bottom
            k.Quad(v[3], v[7], v[6], v[2]); // top
            k.Quad(v[1], v[2], v[6], v[5]); // right cheek
            k.Quad(v[0], v[4], v[7], v[3]); // left cheek
        }
    }
}
