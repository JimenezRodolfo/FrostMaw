using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;

namespace Abyss.EditorTools.World
{
    /// <summary>Procedural props of the Scorched Basin ruins and the Deceiving Garden, plus the stepped pyramids.</summary>
    public static class WorldProps
    {
        private static Color K(float r, float g, float b, float a = 0f) => new Color(r, g, b, a);
        private static readonly Color Block = K(0.66f, 0.51f, 0.33f), BlockDark = K(0.4f, 0.28f, 0.18f), BlockTop = K(0.88f, 0.73f, 0.49f), Sand = K(0.86f, 0.66f, 0.39f), SandDark = K(0.66f, 0.46f, 0.26f);
        private static readonly Color Stem = K(0.3f, 0.5f, 0.28f), StemLight = K(0.52f, 0.74f, 0.38f), BarkPale = K(0.58f, 0.46f, 0.46f), BarkShade = K(0.34f, 0.26f, 0.3f);
        private static readonly Color PetalPink = K(0.98f, 0.62f, 0.76f), PetalDeep = K(0.84f, 0.36f, 0.56f), PetalLilac = K(0.76f, 0.62f, 0.96f), PetalWhite = K(0.99f, 0.93f, 0.92f), PetalGold = K(1f, 0.84f, 0.42f);
        private static readonly Color Bone = K(0.86f, 0.81f, 0.72f), Maw = K(0.36f, 0.05f, 0.12f);
        private static readonly Color MeadowRoot = K(0.3f, 0.5f, 0.22f), MeadowTip = K(0.74f, 0.86f, 0.42f);

        /// <summary>Axis-aligned (optionally yawed) box with one colour on its top face.</summary>
        public static void Box(MeshKit k, Vector3 c, Vector3 size, Color body, Color top, float yaw = 0f)
        {
            Vector3 h = size * 0.5f; Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 P(float x, float y, float z) => c + q * new Vector3(x * h.x, y * h.y, z * h.z);
            void Face(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col)
            {
                Color shade = col * k.Rand(0.92f, 1.06f); shade.a = col.a;
                int i0 = k.Vert(a, shade, 0f, 0f), i1 = k.Vert(b, shade, 0f, 0f), i2 = k.Vert(d, shade, 0f, 0f), i3 = k.Vert(e, shade, 0f, 0f);
                k.Quad(i0, i1, i2, i3);
            }
            Face(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), top);
            Face(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), body * 0.7f);
            Face(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), body);
            Face(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), body * 0.86f);
            Face(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), body * 0.94f);
            Face(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), body * 0.8f);
        }

        private static void Wall(MeshKit k, Vector3 origin, float length, float height, float thick, float yaw)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            const float course = 0.9f;
            int rows = Mathf.CeilToInt(height / course);
            for (int r = 0; r < rows; r++)
            {
                float x = -length * 0.5f + (r % 2 == 0 ? 0f : -0.6f);
                float limit = length * 0.5f * Mathf.Lerp(1f, k.Rand(0.35f, 0.95f), Mathf.Pow(r / (float)rows, 1.6f)); // the wall crumbles toward the top
                while (x < length * 0.5f)
                {
                    float w = Mathf.Min(k.Rand(1.3f, 2.2f), length * 0.5f - x);
                    float mid = x + w * 0.5f;
                    if (w > 0.25f && Mathf.Abs(mid) <= limit)
                        Box(k, origin + q * new Vector3(mid, course * (r + 0.5f), 0f), new Vector3(w - 0.04f, course - 0.03f, thick * k.Rand(0.92f, 1.04f)), Color.Lerp(Block, BlockDark, k.Rand(0f, 0.32f)), BlockTop, yaw);
                    x += w;
                }
            }
        }

        private static void Column(MeshKit k, Vector3 at, float height, float radius, bool broken)
        {
            Box(k, at + Vector3.up * 0.2f, new Vector3(radius * 3f, 0.4f, radius * 3f), BlockDark, Block);
            float top = broken ? height * k.Rand(0.35f, 0.75f) : height;
            int drums = Mathf.Max(2, Mathf.RoundToInt(top / 1.3f));
            for (int d = 0; d < drums; d++)
            {
                float y0 = 0.4f + (top - 0.4f) * d / drums, y1 = 0.4f + (top - 0.4f) * (d + 1) / drums;
                Vector3 off = new Vector3(k.Rand(-0.04f, 0.04f), 0f, k.Rand(-0.04f, 0.04f));
                k.Tube(at + off + Vector3.up * y0, at + off + Vector3.up * y1, radius * k.Rand(0.96f, 1.04f), radius * 0.95f, 8, Color.Lerp(Block, BlockDark, 0.25f), Block, 0f, 0f, 0f, false, true, 0.2f, 0.02f);
            }
            if (!broken) Box(k, at + Vector3.up * (height + 0.25f), new Vector3(radius * 2.9f, 0.5f, radius * 2.9f), Block, BlockTop);
        }

        private static void Flower(MeshKit k, Vector3 at, float height, Color bloom, float size) =>
            Bloom(k, at, height, bloom, size * 1.15f, k.Rand(0f, 1f) < 0.5f ? BloomKind.Cup : BloomKind.Daisy);

        private enum BloomKind { Cup, Daisy, Spike, Bell }

        /// <summary>One flower on a thin stem with real volume: a tulip-like cup, a ray of petals round a golden heart, a
        /// lavender spike of florets or a nodding bell. The whole head sways as one with the stem's tip.</summary>
        private static void Bloom(MeshKit k, Vector3 at, float height, Color bloom, float size, BloomKind kind)
        {
            int stem = k.V.Count;
            k.Tube(at, at + Vector3.up * height, 0.022f, 0.014f, 3, Stem, StemLight, 0f, 1f, 0.8f, false, false);
            if (k.Rand(0f, 1f) < 0.6f) k.Leaf(at + Vector3.up * height * 0.2f, new Vector3(k.Rand(-1f, 1f), 1.4f, k.Rand(-1f, 1f)).normalized, height * 0.45f, 0.07f, Stem, StemLight, 0f, 0.08f);
            k.SoftUp(stem, 0.85f); // stems and leaves shade like the meadow
            Vector3 head = at + Vector3.up * height;
            int petals = k.V.Count;
            Color heart = PetalGold; heart.a = 0.3f;
            switch (kind)
            {
                case BloomKind.Cup: // two rings of petals curving up into a cup
                    for (int p = 0; p < 6; p++)
                    {
                        float a = p / 6f * Mathf.PI * 2f, open = p % 2 == 0 ? 0.62f : 0.34f;
                        k.Leaf(head, new Vector3(Mathf.Cos(a) * open, 1f, Mathf.Sin(a) * open).normalized, size * 1.15f, size * 0.9f, bloom * 0.72f, bloom, 1f, -size * 0.06f);
                    }
                    break;
                case BloomKind.Daisy: // narrow rays round a golden heart
                    for (int p = 0; p < 11; p++)
                    {
                        float a = p / 11f * Mathf.PI * 2f + k.Rand(-0.08f, 0.08f);
                        k.Leaf(head, new Vector3(Mathf.Cos(a), 0.25f, Mathf.Sin(a)).normalized, size, size * 0.34f, bloom * 0.88f, bloom, 1f, size * 0.1f);
                    }
                    k.Rock(head + Vector3.up * 0.02f, new Vector3(size * 0.36f, size * 0.22f, size * 0.36f), heart, heart, 0f, 0.1f, 0, 0f, 1f, 0.8f);
                    break;
                case BloomKind.Spike: // lavender: florets climbing the top of the stem
                    for (int f = 0; f < 7; f++)
                    {
                        Color c = Color.Lerp(bloom, bloom * 0.72f, f / 7f);
                        k.Rock(head + Vector3.down * (f * size * 0.34f), Vector3.one * size * (0.32f - f * 0.014f), c, bloom, 0f, 0.25f, 0, 0f, 1f, 0.8f);
                    }
                    break;
                default: // a nodding bell on a curved pedicel
                    Vector3 hang = head + new Vector3(size * 0.6f, -size * 0.3f, 0f);
                    k.Tube(head, hang, 0.012f, 0.01f, 3, Stem, StemLight, 1f, 1f, 0.8f, false, false);
                    for (int p = 0; p < 5; p++)
                    {
                        float a = p / 5f * Mathf.PI * 2f;
                        k.Leaf(hang, new Vector3(Mathf.Cos(a) * 0.45f, -1f, Mathf.Sin(a) * 0.45f).normalized, size * 0.9f, size * 0.72f, bloom * 0.78f, bloom, 1f, 0f);
                    }
                    break;
            }
            Vector3 below = head + Vector3.down * size * 1.6f; // thin petals light as one soft, sunny head instead of facets turned from the sun
            k.Soften(petals, below, 0.8f, below, 0f);
        }

        /// <summary>A tuft of grass blades whose normals face up, so they shade exactly like the ground they grow from.</summary>
        private static void Tuft(MeshKit k, Vector3 at, int blades, float radius, float minLength, float maxLength, float width, Color root, Color tip, float lean)
        {
            int start = k.V.Count;
            for (int i = 0; i < blades; i++)
            {
                float a = k.Rand(0f, Mathf.PI * 2f), r = Mathf.Sqrt(k.Rand(0f, 1f)) * radius;
                Vector3 p = at + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), d = (Vector3.up + new Vector3(k.Rand(-lean, lean), 0f, k.Rand(-lean, lean))).normalized;
                float shade = k.Rand(0.86f, 1.1f);
                k.Leaf(p, d, k.Rand(minLength, maxLength), width, root * shade, tip * shade, 0f, 0.22f);
            }
            k.SoftUp(start, 0.92f);
        }

        /// <summary>A soft cloud of bloom: its normals spread from the heart of the whole crown, so the crown shades as one
        /// rounded, sunlit mass instead of a pile of facets.</summary>
        private static void Puff(MeshKit k, Vector3 at, Vector3 size, Color under, Color over, Vector3 heart, float soft)
        {
            int start = k.V.Count;
            k.Blob(at, size, under, over, 0.8f, 0.3f);
            k.Soften(start, heart, soft, at, 0.4f);
        }

        /// <summary>A blossom tree in the stylized-foliage manner: flared roots, a curving trunk that splits into limbs and twigs,
        /// each carrying soft clouds of bloom round one heart; weeping trees let strands of petals fall from the clouds and the
        /// tall form stacks its clouds up the leader. Fallen petals ring the foot.</summary>
        private static void BlossomTree(MeshKit k, float height, float spread, Color deep, Color light, int limbs, bool weeping, bool column)
        {
            Vector3 lean = new Vector3(k.Rand(-0.5f, 0.5f), 0f, k.Rand(-0.5f, 0.5f)) * (height / 9f);
            float girth = 0.4f + height * 0.022f;
            for (int r = 0; r < 5; r++) // roots flare into the ground
            {
                float a = r / 5f * Mathf.PI * 2f + k.Rand(-0.3f, 0.3f);
                k.Tube(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * girth * 2.6f + Vector3.down * 0.25f, Vector3.up * girth * 2.2f, girth * 0.32f, girth * 0.6f, 5, BarkShade, BarkPale, 0f, 0f, 0f, false, false);
            }
            Vector3 knee = Vector3.up * height * 0.28f + lean * 0.4f, fork = Vector3.up * height * (column ? 0.4f : 0.5f) + lean;
            k.Tube(Vector3.down * 0.3f, knee, girth * 1.2f, girth, 8, BarkShade, BarkPale, 0f, 0.05f, 0.03f, false, false, 0.6f, 0.08f);
            k.Tube(knee, fork, girth, girth * 0.72f, 8, BarkPale, BarkShade, 0.05f, 0.15f, 0.04f, false, false, 0.5f, 0.08f);
            Vector3 heart = fork + Vector3.up * spread * (column ? 1.1f : 0.55f);
            Color mid = Color.Lerp(deep, light, 0.55f), pale = Color.Lerp(light, PetalWhite, 0.4f);
            for (int l = 0; l < limbs; l++)
            {
                float a = l / (float)limbs * Mathf.PI * 2f + k.Rand(-0.35f, 0.35f);
                Vector3 outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float reach = spread * k.Rand(0.75f, 1f) * (column ? 0.55f : 1f);
                Vector3 elbow = fork + (outward * 0.55f + Vector3.up * k.Rand(0.55f, 0.85f)).normalized * reach * 0.6f;
                Vector3 tip = elbow + (outward + Vector3.up * k.Rand(0.15f, 0.5f)).normalized * reach * 0.55f;
                k.Tube(fork, elbow, girth * 0.62f, girth * 0.4f, 6, BarkPale, BarkShade, 0.15f, 0.4f, 0.08f, false, false);
                k.Tube(elbow, tip, girth * 0.4f, girth * 0.16f, 5, BarkShade, BarkPale, 0.4f, 0.7f, 0.15f, false, false);
                Vector3 twig = elbow + (Quaternion.Euler(0f, k.Rand(-55f, 55f), 0f) * outward * 0.6f + Vector3.up).normalized * reach * 0.45f;
                k.Tube(elbow, twig, girth * 0.25f, girth * 0.1f, 4, BarkPale, BarkShade, 0.4f, 0.7f, 0.15f, false, false);
                float s = spread * k.Rand(0.4f, 0.52f);
                Puff(k, tip + Vector3.up * s * 0.35f, new Vector3(s, s * 0.78f, s), deep, l % 3 == 0 ? pale : light, heart, 0.85f);
                Puff(k, twig + Vector3.up * s * 0.3f, new Vector3(s * 0.85f, s * 0.7f, s * 0.85f), deep, light, heart, 0.8f);
                if (!weeping) continue;
                for (int w = 0; w < 3; w++) // strands of bloom fall from the underside of the cloud
                {
                    Vector3 from = tip + new Vector3(k.Rand(-s, s) * 0.6f, -s * 0.35f, k.Rand(-s, s) * 0.6f);
                    k.Hanging(from, k.Rand(height * 0.25f, height * 0.42f), 0.5f, 6, mid, pale, 0.25f, 0.75f, light);
                }
            }
            float top = spread * (column ? 0.62f : 0.68f); // the crest and the shadowed heart fill the gaps between the limbs
            Puff(k, heart + Vector3.up * top * 0.35f, new Vector3(top, top * 0.8f, top), deep, pale, heart, 0.9f);
            Puff(k, heart - Vector3.up * top * 0.2f, new Vector3(top * 1.2f, top * 0.6f, top * 1.2f), deep * 0.8f, mid, heart, 0.9f);
            if (column) // the tall form: overlapping clouds taper up the leader into one slender flame of bloom
                for (int c = 0; c < 4; c++)
                {
                    float h = top * (1f - c * 0.17f);
                    Vector3 at = heart + Vector3.up * (top * (0.85f + c * 0.62f)) + new Vector3(k.Rand(-0.25f, 0.25f), 0f, k.Rand(-0.25f, 0.25f)) * top;
                    Puff(k, at, new Vector3(h, h * 1.05f, h), deep, c >= 2 ? pale : light, heart + Vector3.up * top * (0.6f + c * 0.62f), 0.9f);
                }
            for (int p = 0; p < 14; p++) // fallen petals ring the foot
            {
                float a = k.Rand(0f, Mathf.PI * 2f), r = k.Rand(1f, spread * 1.1f);
                k.Leaf(new Vector3(Mathf.Cos(a) * r, k.Rand(0.04f, 0.08f), Mathf.Sin(a) * r), new Vector3(k.Rand(-1f, 1f), 0.05f, k.Rand(-1f, 1f)).normalized, 0.24f, 0.18f, light, PetalWhite, 0f, 0f);
            }
        }

        /// <summary>A dense patch of one colour (with a few sparks of another) over green blades: fields of colour read from afar.</summary>
        private static void FlowerField(MeshKit k, Color main, Color deep, Color accent, BloomKind kind)
        {
            Tuft(k, Vector3.zero, 16, 2.3f, 0.32f, 0.7f, 0.1f, MeadowRoot, MeadowTip, 0.4f);
            for (int i = 0; i < 30; i++)
            {
                float a = k.Rand(0f, Mathf.PI * 2f), r = Mathf.Sqrt(k.Rand(0f, 1f)) * 2.3f;
                Color bloom = i % 9 == 0 ? accent : i % 3 == 0 ? deep : main;
                float size = kind == BloomKind.Spike ? k.Rand(0.12f, 0.16f) : k.Rand(0.15f, 0.23f);
                Bloom(k, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), k.Rand(0.28f, 0.66f) * (kind == BloomKind.Spike ? 1.3f : 1f), bloom, size, i % 9 == 0 && kind != BloomKind.Spike ? BloomKind.Daisy : kind);
            }
        }

        /// <summary>Builds a prop of this module; false when the id belongs elsewhere.</summary>
        public static bool TryBuild(string id, MeshKit k)
        {
            switch (id)
            {
                // ---- Scorched Basin ruins
                case "ruin_column": Column(k, Vector3.zero, 6.4f, 0.55f, false); return true;
                case "ruin_column_broken": Column(k, Vector3.zero, 6.4f, 0.55f, true); k.Rock(new Vector3(1.4f, 0.3f, 0.7f), new Vector3(0.7f, 0.42f, 0.6f), Block, BlockTop, 0.3f, 0.2f, 0); return true;
                case "ruin_wall": Wall(k, Vector3.zero, 9f, 4.5f, 1.1f, 0f); return true;
                case "ruin_corner": Wall(k, new Vector3(-3.4f, 0f, 0f), 7f, 3.8f, 1f, 0f); Wall(k, new Vector3(0f, 0f, 3.4f), 7f, 3.2f, 1f, 90f); return true;
                case "ruin_arch":
                    Box(k, new Vector3(-3.1f, 2.7f, 0f), new Vector3(1.5f, 5.4f, 1.6f), Block, BlockTop);
                    Box(k, new Vector3(3.1f, 2.7f, 0f), new Vector3(1.5f, 5.4f, 1.6f), Block, BlockTop);
                    Box(k, new Vector3(0f, 5.95f, 0f), new Vector3(8.4f, 1.1f, 1.9f), BlockDark, BlockTop);
                    Box(k, new Vector3(0f, 6.75f, 0f), new Vector3(5f, 0.5f, 1.5f), Block, BlockTop);
                    return true;
                case "ruin_block": Box(k, Vector3.up * 0.55f, new Vector3(2.2f, 1.1f, 1.5f), Block, BlockTop, k.Rand(-14f, 14f)); return true;
                case "ruin_stairs":
                    for (int s = 0; s < 6; s++) Box(k, new Vector3(0f, 0.2f + s * 0.4f, 2f - s * 0.8f), new Vector3(5f, 0.4f + s * 0.8f * 0f, 0.86f), Block, BlockTop);
                    return true;
                case "ruin_obelisk":
                    Box(k, Vector3.up * 0.45f, new Vector3(2.6f, 0.9f, 2.6f), BlockDark, Block);
                    k.Tube(Vector3.up * 0.9f, Vector3.up * 10.5f, 0.92f, 0.56f, 4, Block, BlockTop, 0f, 0f, 0f, false, false);
                    k.Tube(Vector3.up * 10.5f, Vector3.up * 11.8f, 0.56f, 0f, 4, BlockTop, K(1f, 0.82f, 0.46f, 0.3f), 0f, 0f, 0f, false, false);
                    return true;
                case "ruin_head": // a colossal stone head, buried to the neck
                    k.Rock(Vector3.up * 2.3f, new Vector3(2.3f, 2.9f, 2.5f), Block, BlockTop, 0.28f, 0.12f, 2);
                    Box(k, new Vector3(0f, 3.1f, 2.05f), new Vector3(3f, 0.3f, 0.5f), BlockDark, Block);
                    Box(k, new Vector3(0f, 2.2f, 2.45f), new Vector3(0.6f, 1.2f, 0.7f), Block, BlockTop);
                    Box(k, new Vector3(0f, 1.15f, 2.2f), new Vector3(1.3f, 0.22f, 0.4f), BlockDark, BlockDark);
                    Box(k, new Vector3(-0.85f, 2.82f, 2.15f), new Vector3(0.7f, 0.2f, 0.3f), BlockDark * 0.55f, BlockDark * 0.55f);
                    Box(k, new Vector3(0.85f, 2.82f, 2.15f), new Vector3(0.7f, 0.2f, 0.3f), BlockDark * 0.55f, BlockDark * 0.55f);
                    k.Tube(Vector3.up * 4.4f, Vector3.up * 6.6f, 2.1f, 0.5f, 6, BlockDark, Block, 0f, 0f, 0f, true, true);
                    return true;
                case "dune_mound": Mound(k, 6.6f, 1.8f, p => Color.Lerp(SandDark, Sand, 0.6f + 0.5f * AbyssNoise.Perlin(p.x * 0.5f, p.y, p.z * 0.5f))); return true;
                case "sand_mound": Mound(k, BedRadius, BedHeight, p => Color.Lerp(SandDark, Sand, 0.65f + 0.6f * AbyssNoise.Perlin(p.x * 0.14f, p.y * 0.3f, p.z * 0.14f))); return true;
                case "bed_body": Mound(k, BedRadius, BedHeight, p => Color.white); return true;
                // ---- Deceiving Garden
                case "blossom_tree": BlossomTree(k, 9.5f, 5.2f, PetalDeep * 0.8f, PetalPink, 6, false, false); return true;
                case "blossom_tree_b": BlossomTree(k, 8f, 4.6f, PetalLilac * 0.66f, Color.Lerp(PetalLilac, PetalWhite, 0.35f), 5, false, false); return true;
                case "blossom_tree_tall": BlossomTree(k, 16f, 3.6f, PetalDeep * 0.75f, Color.Lerp(PetalPink, PetalWhite, 0.3f), 4, false, true); return true; // slender, its crown high above the meadow
                case "blossom_tree_weeping": BlossomTree(k, 8.5f, 4.8f, PetalDeep * 0.85f, Color.Lerp(PetalPink, PetalWhite, 0.2f), 6, true, false); return true;
                case "blossom_shrub": // a low flowering bush between the trees: a green body under soft clouds of bloom
                {
                    Vector3 heart = Vector3.up * 0.9f;
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 1.7f + k.Rand(0f, 0.6f), r = i == 0 ? 0f : 0.8f, s = k.Rand(0.7f, 1f);
                        bool leaf = i == 0;
                        Puff(k, new Vector3(Mathf.Cos(a) * r, leaf ? 0.75f : 1.05f, Mathf.Sin(a) * r), new Vector3(s * (leaf ? 1.35f : 1f), s * 0.72f, s * (leaf ? 1.35f : 1f)), leaf ? Stem * 0.85f : PetalDeep * 0.85f, leaf ? StemLight : (i % 2 == 0 ? PetalPink : Color.Lerp(PetalPink, PetalWhite, 0.4f)), heart, 0.85f);
                    }
                    Tuft(k, Vector3.zero, 8, 1.4f, 0.3f, 0.6f, 0.1f, MeadowRoot, MeadowTip, 0.4f);
                    return true;
                }
                case "meadow_grass": Tuft(k, Vector3.zero, 30, 1.3f, 0.45f, 1.05f, 0.11f, MeadowRoot, MeadowTip, 0.45f); return true;
                case "pebbles": // small stones scattered over the ground: they break up the big flat facets
                    for (int i = 0; i < 6; i++)
                    {
                        float a = k.Rand(0f, Mathf.PI * 2f), r = k.Rand(0f, 1.1f), s = k.Rand(0.08f, 0.22f);
                        Color stone = K(0.5f, 0.48f, 0.46f) * k.Rand(0.75f, 1.15f);
                        k.Rock(new Vector3(Mathf.Cos(a) * r, s * 0.25f, Mathf.Sin(a) * r), new Vector3(s * 1.3f, s * 0.7f, s), stone, stone * 1.2f, 0.3f, 0.3f, 0);
                    }
                    return true;
                case "blossom_tree_far":
                {
                    k.Tube(Vector3.zero, Vector3.up * 5f, 0.5f, 0.32f, 5, BarkShade, BarkPale, 0f, 0.2f, 0.1f, false, false);
                    Vector3 heart = Vector3.up * 7.2f;
                    Puff(k, heart, new Vector3(4.2f, 2.8f, 4.2f), PetalDeep * 0.8f, PetalPink, heart, 0.9f);
                    Puff(k, heart + new Vector3(2.2f, 0.8f, 0.6f), new Vector3(2.6f, 2f, 2.6f), PetalDeep * 0.8f, Color.Lerp(PetalPink, PetalWhite, 0.3f), heart, 0.9f);
                    Puff(k, heart + new Vector3(-1.8f, 1.1f, -1.2f), new Vector3(2.4f, 1.9f, 2.4f), PetalDeep * 0.8f, PetalPink, heart, 0.9f);
                    return true;
                }
                case "flower_patch_a":
                    for (int i = 0; i < 16; i++) Flower(k, new Vector3(k.Rand(-1.5f, 1.5f), 0f, k.Rand(-1.5f, 1.5f)), k.Rand(0.28f, 0.62f), i % 3 == 0 ? PetalWhite : i % 3 == 1 ? PetalPink : PetalDeep, k.Rand(0.13f, 0.2f));
                    return true;
                case "flower_patch_b":
                    for (int i = 0; i < 16; i++) Flower(k, new Vector3(k.Rand(-1.5f, 1.5f), 0f, k.Rand(-1.5f, 1.5f)), k.Rand(0.28f, 0.62f), i % 3 == 0 ? PetalGold : i % 3 == 1 ? PetalLilac : PetalWhite, k.Rand(0.13f, 0.2f));
                    return true;
                case "tall_grass": Tuft(k, Vector3.zero, 16, 1.1f, 0.7f, 1.35f, 0.14f, Stem, StemLight, 0.35f); return true;
                case "winter_heather": // low heather blooming through the snow
                    for (int i = 0; i < 12; i++)
                    {
                        Vector3 at = new Vector3(k.Rand(-0.9f, 0.9f), 0f, k.Rand(-0.9f, 0.9f));
                        Flower(k, at, k.Rand(0.12f, 0.3f), i % 3 == 0 ? K(0.9f, 0.5f, 0.78f) : i % 3 == 1 ? K(0.72f, 0.42f, 0.82f) : K(0.98f, 0.82f, 0.9f), k.Rand(0.07f, 0.11f));
                    }
                    k.Blob(Vector3.up * 0.12f, new Vector3(0.9f, 0.22f, 0.9f), K(0.2f, 0.3f, 0.22f), K(0.32f, 0.42f, 0.3f), 0.3f, 0.3f);
                    return true;
                case "snow_berry_bush": // a dark round bush, red berries and a cap of snow
                    k.Blob(Vector3.up * 0.55f, new Vector3(1.1f, 0.75f, 1.1f), K(0.08f, 0.2f, 0.14f), K(0.16f, 0.32f, 0.2f), 0.4f, 0.35f);
                    k.Blob(Vector3.up * 0.95f, new Vector3(0.8f, 0.3f, 0.8f), K(0.9f, 0.93f, 0.98f), K(0.98f, 0.99f, 1f), 0.5f, 0.3f);
                    for (int i = 0; i < 14; i++)
                    {
                        float a = k.Rand(0f, Mathf.PI * 2f), h = k.Rand(0.2f, 0.85f);
                        k.Rock(new Vector3(Mathf.Cos(a) * 0.95f, h, Mathf.Sin(a) * 0.95f), Vector3.one * 0.07f, K(0.86f, 0.1f, 0.12f), K(1f, 0.3f, 0.3f), 0f, 0.1f, 0, 0.25f);
                    }
                    return true;
                case "flower_field_pink": FlowerField(k, PetalPink, PetalDeep, PetalWhite, BloomKind.Cup); return true; // tulips
                case "flower_field_white": FlowerField(k, PetalWhite, K(1f, 0.96f, 0.86f), PetalPink, BloomKind.Daisy); return true; // daisies
                case "flower_field_gold": FlowerField(k, PetalGold, K(1f, 0.7f, 0.3f), PetalWhite, BloomKind.Cup); return true; // buttercups
                case "flower_field_lilac": FlowerField(k, PetalLilac, K(0.6f, 0.46f, 0.92f), PetalWhite, BloomKind.Spike); return true; // lavender
                case "flower_field_blue": FlowerField(k, K(0.5f, 0.66f, 1f), K(0.36f, 0.5f, 0.96f), PetalWhite, BloomKind.Bell); return true; // bluebells
                case "frost_grass": Tuft(k, Vector3.zero, 16, 1.2f, 0.45f, 0.95f, 0.12f, K(0.5f, 0.52f, 0.42f), K(0.86f, 0.84f, 0.7f), 0.4f); return true; // pale tussocks poking through the snow of the gorge
                case "jungle_grass": Tuft(k, Vector3.zero, 18, 1.3f, 0.8f, 1.6f, 0.16f, K(0.14f, 0.32f, 0.12f), K(0.42f, 0.7f, 0.26f), 0.5f); return true; // lush blades under the canopy
                case "bell_flower":
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 at = new Vector3(k.Rand(-0.4f, 0.4f), 0f, k.Rand(-0.4f, 0.4f));
                        float h = k.Rand(1.2f, 2.2f); Vector3 head = at + Vector3.up * h;
                        k.Tube(at, head, 0.05f, 0.03f, 4, Stem, StemLight, 0f, 0.8f, 0.5f, false, false);
                        Color bell = K(0.95f, 0.82f, 1f, 0.7f);
                        k.Tube(head + Vector3.down * 0.34f, head, 0.26f, 0.05f, 6, bell, K(0.72f, 0.5f, 0.9f, 0.4f), 0.8f, 0.8f, 0.5f, false, false);
                    }
                    return true;
                case "white_stone": k.Rock(Vector3.up * 0.42f, new Vector3(1.25f, 0.8f, 1.05f), K(0.82f, 0.8f, 0.82f), K(0.6f, 0.78f, 0.5f), 0.55f, 0.28f); return true;
                case "maw_flower": // lovely from afar: up close the heart of the bloom is all teeth
                    k.Tube(Vector3.zero, Vector3.up * 1.7f, 0.2f, 0.13f, 6, Stem, StemLight, 0f, 0.5f, 0.2f, false, false);
                    for (int i = 0; i < 4; i++) { float a = i * 1.57f + 0.4f; k.Leaf(Vector3.up * 0.1f, new Vector3(Mathf.Cos(a), 0.3f, Mathf.Sin(a)).normalized, 2f, 0.8f, Stem, StemLight, 0f, 0.5f); }
                    Vector3 mawHead = Vector3.up * 1.75f;
                    for (int p = 0; p < 8; p++)
                    {
                        float a = p / 8f * Mathf.PI * 2f;
                        k.Leaf(mawHead, new Vector3(Mathf.Cos(a), 0.42f, Mathf.Sin(a)).normalized, 1.5f, 1f, PetalDeep, PetalPink, 0.8f, 0.25f);
                        Vector3 tooth = mawHead + new Vector3(Mathf.Cos(a) * 0.36f, 0.1f, Mathf.Sin(a) * 0.36f);
                        k.Tube(tooth, tooth + new Vector3(-Mathf.Cos(a) * 0.2f, 0.42f, -Mathf.Sin(a) * 0.2f), 0.08f, 0f, 4, Bone, Bone, 0.8f, 0.8f, 0.3f, true, false);
                    }
                    k.Rock(mawHead, new Vector3(0.42f, 0.2f, 0.42f), Maw, Maw * 1.3f, 0.3f, 0.1f, 0);
                    return true;
                case "skull_bones": // what the garden keeps under its flowers
                    k.Rock(new Vector3(0f, 0.26f, 0f), new Vector3(0.36f, 0.32f, 0.42f), Bone, Bone, 0f, 0.08f, 1);
                    k.Rock(new Vector3(-0.13f, 0.28f, 0.34f), Vector3.one * 0.09f, K(0.08f, 0.06f, 0.07f), K(0.08f, 0.06f, 0.07f), 0f, 0f, 0);
                    k.Rock(new Vector3(0.13f, 0.28f, 0.34f), Vector3.one * 0.09f, K(0.08f, 0.06f, 0.07f), K(0.08f, 0.06f, 0.07f), 0f, 0f, 0);
                    for (int i = 0; i < 4; i++) { float a = k.Rand(0f, Mathf.PI * 2f); Vector3 at = new Vector3(Mathf.Cos(a) * 0.8f, 0.06f, Mathf.Sin(a) * 0.8f); k.Tube(at, at + new Vector3(k.Rand(-0.7f, 0.7f), 0.04f, k.Rand(-0.7f, 0.7f)), 0.05f, 0.04f, 4, Bone * 0.9f, Bone, 0f, 0f, 0f, true, true); }
                    for (int i = 0; i < 4; i++) Flower(k, new Vector3(k.Rand(-0.9f, 0.9f), 0f, k.Rand(-0.9f, 0.9f)), k.Rand(0.2f, 0.42f), PetalPink, 0.13f);
                    return true;
                case "blossom_vine":
                    for (int i = 0; i < 4; i++) k.Hanging(new Vector3(k.Rand(-1f, 1f), 0f, k.Rand(-0.4f, 0.4f)), k.Rand(4f, 10f), 0.1f, 8, Stem, StemLight, 6f, 0.6f, PetalPink);
                    return true;
                case "flower_mound": // the soft bed under the hole of the Prism Caverns
                    Mound(k, BedRadius, BedHeight, at =>
                    {
                        float drift = Mathf.Clamp01(AbyssNoise.Perlin(at.x * 0.09f, at.y * 0.2f, at.z * 0.09f) * 1.5f + 0.5f);
                        return drift < 0.4f ? Color.Lerp(PetalWhite, PetalPink, drift / 0.4f) : drift < 0.72f ? Color.Lerp(PetalPink, PetalLilac, (drift - 0.4f) / 0.32f) : Color.Lerp(PetalLilac, PetalDeep, (drift - 0.72f) / 0.28f);
                    });
                    for (int i = 0; i < 520; i++)
                    {
                        float a = k.Rand(0f, Mathf.PI * 2f), r = Mathf.Sqrt(k.Rand(0f, 1f)) * (BedRadius - 1f);
                        Color bloom = i % 4 == 0 ? PetalWhite : i % 4 == 1 ? PetalPink : i % 4 == 2 ? PetalLilac : PetalGold;
                        Flower(k, new Vector3(Mathf.Cos(a) * r, MoundHeight(r, BedRadius, BedHeight) - 0.04f, Mathf.Sin(a) * r), k.Rand(0.26f, 0.55f), bloom, k.Rand(0.16f, 0.3f));
                    }
                    return true;
                case "relic_bloom":
                    k.Rock(Vector3.up * 0.25f, new Vector3(0.72f, 0.36f, 0.66f), K(0.82f, 0.8f, 0.82f), K(0.6f, 0.78f, 0.5f), 0.5f, 0.2f);
                    k.Tube(Vector3.up * 0.4f, Vector3.up * 1f, 0.14f, 0.2f, 6, K(0.9f, 0.72f, 0.3f, 0.5f), K(1f, 0.9f, 0.55f, 0.8f), 0f, 0f, 0f, false, true);
                    for (int p = 0; p < 6; p++) { float a = p / 6f * Mathf.PI * 2f; k.Leaf(Vector3.up, new Vector3(Mathf.Cos(a), 0.5f, Mathf.Sin(a)).normalized, 0.62f, 0.4f, K(1f, 0.86f, 0.5f, 0.4f), K(1f, 0.97f, 0.8f, 0.7f), 0f, 0.05f); }
                    return true;
                default: return false;
            }
        }

        /// <summary>Radius of the soft beds under the sinkholes.</summary>
        public const float BedRadius = 19f;
        /// <summary>Height of the soft beds under the sinkholes.</summary>
        public const float BedHeight = 5.6f;

        /// <summary>Height of a mound at a radius: zero slope at its edge, always gentle enough to walk.</summary>
        public static float MoundHeight(float r, float radius, float height)
        {
            float q = Mathf.Clamp01(1f - (r / radius) * (r / radius));
            return height * q * q;
        }

        /// <summary>A faceted low mound with a soft edge.</summary>
        public static void Mound(MeshKit k, float radius, float height, System.Func<Vector3, Color> tint)
        {
            const int rings = 10, sides = 30;
            Vector3 P(int ring, int side)
            {
                float a = (side % sides) / (float)sides * Mathf.PI * 2f, r = radius * ring / rings;
                float wobble = ring == rings ? 1f : 1f + 0.05f * AbyssNoise.Perlin(Mathf.Cos(a) * 2f, ring * 0.4f, Mathf.Sin(a) * 2f);
                float y = ring == rings ? -0.3f : MoundHeight(r, radius, height) + 0.1f * AbyssNoise.Perlin(Mathf.Cos(a) * 3f, ring * 0.7f, Mathf.Sin(a) * 3f);
                return new Vector3(Mathf.Cos(a) * r * wobble, y, Mathf.Sin(a) * r * wobble);
            }
            void Facet(Vector3 a, Vector3 b, Vector3 c)
            {
                float tone = k.Rand(0.95f, 1.04f); // colour drifts softly across the facets
                Color ca = tint(a) * tone, cb = tint(b) * tone, cc = tint(c) * tone; ca.a = cb.a = cc.a = 0f;
                int i0 = k.Vert(a, ca, 0f, 0f), i1 = k.Vert(b, cb, 0f, 0f), i2 = k.Vert(c, cc, 0f, 0f);
                k.Tri(i0, i1, i2);
            }
            for (int ring = 0; ring < rings; ring++)
                for (int s = 0; s < sides; s++)
                {
                    Vector3 inA = P(ring, s), inB = P(ring, s + 1), outA = P(ring + 1, s), outB = P(ring + 1, s + 1);
                    if (ring > 0) Facet(inA, inB, outB);
                    Facet(inA, outB, outA);
                }
        }

        /// <summary>Whether a prop renders with the two-sided foliage material.</summary>
        public static bool TwoSided(string id) => id == "frost_grass" || id == "blossom_shrub" || id == "meadow_grass" || id == "jungle_grass" || id == "winter_heather" || id.StartsWith("flower_field", System.StringComparison.Ordinal) || id.StartsWith("blossom_tree", System.StringComparison.Ordinal) || id == "flower_patch_a" || id == "flower_patch_b" || id == "tall_grass" || id == "blossom_vine" || id == "flower_mound" || id == "maw_flower" || id == "skull_bones" || id == "relic_bloom";

        /// <summary>Whether a tall prop should keep a far mesh.</summary>
        public static string FarProto(string id) => id.StartsWith("blossom_tree", System.StringComparison.Ordinal) ? "blossom_tree_far" : null;

        /// <summary>A stepped pyramid with a walkable stair up its front; returns the centre of its summit.</summary>
        public static Vector3 BuildPyramid(string id, Vector3 foot, float baseSize, float height, int tiers, float yaw, Transform parent, Material material, int seed)
        {
            MeshKit k = new MeshKit(seed);
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            float tierHeight = height / tiers, summit = baseSize * 0.16f;
            const float buried = 4f;
            for (int t = 0; t < tiers; t++)
            {
                float f = t / (float)tiers, side = Mathf.Lerp(baseSize, summit, f);
                float y0 = t == 0 ? -buried : t * tierHeight, y1 = (t + 1) * tierHeight;
                Color body = Color.Lerp(Block, BlockDark, t % 2 == 0 ? 0.08f : 0.3f);
                Box(k, foot + Vector3.up * ((y0 + y1) * 0.5f), new Vector3(side, y1 - y0, side), body, BlockTop, yaw);
            }
            Box(k, foot + Vector3.up * (height + 1f), new Vector3(summit * 0.62f, 2f, summit * 0.62f), BlockDark, K(1f, 0.82f, 0.46f, 0.32f), yaw);
            // the stair: a ramp of steps from the sand to the summit along the front face, gentle enough to walk
            float stairWidth = Mathf.Clamp(baseSize * 0.14f, 5f, 12f), run = Mathf.Max(height / Mathf.Tan(36f * Mathf.Deg2Rad), baseSize * 0.5f - summit * 0.5f + 4f);
            Vector3 front = q * Vector3.forward, across = q * Vector3.right;
            Vector3 topEdge = foot + front * (summit * 0.5f - 0.3f) + Vector3.up * height, bottomEdge = topEdge + front * run + Vector3.down * (height + 0.3f);
            int a = k.Vert(topEdge - across * stairWidth * 0.5f, BlockTop, 0f, 0f), b = k.Vert(topEdge + across * stairWidth * 0.5f, BlockTop, 0f, 0f);
            int c = k.Vert(bottomEdge + across * stairWidth * 0.5f, Block, 0f, 0f), d = k.Vert(bottomEdge - across * stairWidth * 0.5f, Block, 0f, 0f);
            k.Quad(a, b, c, d);
            Vector3 under = foot + front * (summit * 0.5f - 0.3f) + Vector3.down * 0.3f;
            foreach (int side in new[] { -1, 1 }) // cheeks of the stair
            {
                Vector3 s = across * (side * stairWidth * 0.5f);
                int p0 = k.Vert(topEdge + s, BlockDark, 0f, 0f), p1 = k.Vert(bottomEdge + s, BlockDark, 0f, 0f), p2 = k.Vert(under + s, BlockDark * 0.8f, 0f, 0f);
                if (side > 0) k.Tri(p0, p2, p1); else k.Tri(p0, p1, p2);
            }
            SplitIntoChunks("pyr_" + id, k, parent, material);
            return foot + Vector3.up * (height + 2f);
        }

        /// <summary>Splits a generated mesh into a walkable Ground object and a Climbable object, both with collision.</summary>
        public static void SplitIntoChunks(string id, MeshKit k, Transform parent, Material material)
        {
            List<Vector3> gv = new List<Vector3>(), cv = new List<Vector3>();
            List<Color> gc = new List<Color>(), cc = new List<Color>();
            List<int> gt = new List<int>(), ct = new List<int>();
            for (int i = 0; i < k.T.Count; i += 3)
            {
                Vector3 a = k.V[k.T[i]], b = k.V[k.T[i + 1]], c = k.V[k.T[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-8f) continue;
                bool ground = n.normalized.y > 0.62f;
                List<Vector3> v = ground ? gv : cv; List<Color> col = ground ? gc : cc; List<int> t = ground ? gt : ct;
                int s = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                col.Add(k.C[k.T[i]]); col.Add(k.C[k.T[i + 1]]); col.Add(k.C[k.T[i + 2]]);
                t.Add(s); t.Add(s + 1); t.Add(s + 2);
            }
            if (gt.Count > 0) AbyssWorldGenerator.ChunkObject(id + "_ground", parent, gv, gc, gt, material, Constants.GroundLayer);
            if (ct.Count > 0) AbyssWorldGenerator.ChunkObject(id + "_climb", parent, cv, cc, ct, material, Constants.ClimbableLayer);
        }
    }
}
