using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools.World
{
    /// <summary>Small vertex-coloured mesh builder. uv0 = (sway weight 0 base..1 tip, flexibility); colour alpha = emission mask.</summary>
    public sealed class MeshKit
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<Vector2> U = new List<Vector2>();
        public readonly List<int> T = new List<int>();
        /// <summary>Per vertex: x = how much the authored normal replaces the facet normal in the prop shader (uv1).</summary>
        public readonly List<Vector2> U2 = new List<Vector2>();
        /// <summary>Authored normals (zero = keep the computed one).</summary>
        public readonly List<Vector3> N = new List<Vector3>();
        private System.Random random;

        public MeshKit(int seed) { random = new System.Random(seed); }
        public float Rand(float a, float b) => a + (float)random.NextDouble() * (b - a);

        public int Vert(Vector3 p, Color c, float sway, float flex) { V.Add(p); C.Add(c); U.Add(new Vector2(sway, flex)); U2.Add(Vector2.zero); N.Add(Vector3.zero); return V.Count - 1; }

        private void SyncSoft() { while (U2.Count < V.Count) { U2.Add(Vector2.zero); N.Add(Vector3.zero); } }

        /// <summary>Gives the vertices from <paramref name="from"/> on soft normals spreading from the heart of a whole crown,
        /// blended with their own puff's centre: stylized foliage that shades as one rounded mass.</summary>
        public void Soften(int from, Vector3 heart, float soft, Vector3 local, float localWeight)
        {
            SyncSoft();
            for (int i = from; i < V.Count; i++)
            {
                Vector3 a = V[i] - heart, b = V[i] - local;
                Vector3 n = Vector3.Lerp(a.sqrMagnitude > 1e-6f ? a.normalized : Vector3.up, b.sqrMagnitude > 1e-6f ? b.normalized : Vector3.up, localWeight);
                N[i] = n.sqrMagnitude > 1e-6f ? n.normalized : Vector3.up;
                U2[i] = new Vector2(soft, 0f);
            }
        }

        /// <summary>Points the normals from <paramref name="from"/> on straight up: grass shades exactly like the ground it grows from.</summary>
        public void SoftUp(int from, float soft)
        {
            SyncSoft();
            for (int i = from; i < V.Count; i++) { N[i] = Vector3.up; U2[i] = new Vector2(soft, 0f); }
        }
        public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        /// <summary>Frustum/cone between two centres (r1 = 0 gives a cone), optionally capped, with per-ring colour and sway.</summary>
        public void Tube(Vector3 a, Vector3 b, float r0, float r1, int sides, Color c0, Color c1, float sway0, float sway1, float flex, bool capBottom, bool capTop, float twist = 0f, float jitter = 0f)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 fwd = Vector3.Cross(side, axis);
            int start = V.Count;
            for (int ring = 0; ring < 2; ring++)
            {
                Vector3 centre = ring == 0 ? a : b; float r = ring == 0 ? r0 : r1;
                for (int s = 0; s < sides; s++)
                {
                    float ang = (s + (ring == 1 ? twist : 0f)) / sides * Mathf.PI * 2f;
                    float rr = r * (1f + Rand(-jitter, jitter));
                    Vert(centre + (side * Mathf.Cos(ang) + fwd * Mathf.Sin(ang)) * rr, ring == 0 ? c0 : c1, ring == 0 ? sway0 : sway1, flex);
                }
            }
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                Quad(start + s, start + sides + s, start + sides + n, start + n);
            }
            if (capBottom) { int centre = Vert(a, c0, sway0, flex); for (int s = 0; s < sides; s++) Tri(centre, start + (s + 1) % sides, start + s); }
            if (capTop && r1 > 0.0001f) { int centre = Vert(b, c1, sway1, flex); for (int s = 0; s < sides; s++) Tri(centre, start + sides + s, start + sides + (s + 1) % sides); }
        }

        /// <summary>Faceted rock: an icosphere with noisy radius, flattened bottom, colour blended toward a top cover.</summary>
        public void Rock(Vector3 centre, Vector3 scale, Color body, Color top, float topAmount, float noise, int subdivisions = 1, float emissive = 0f, float sway = 0f, float flex = 0f)
        {
            Mesh ico = Icosphere(subdivisions);
            int start = V.Count;
            Vector3[] verts = ico.vertices;
            float seed = Rand(0f, 100f);
            foreach (Vector3 v in verts)
            {
                float n = 1f + AbyssNoise.Perlin(v.x * 2.1f + seed, v.y * 2.1f, v.z * 2.1f) * noise;
                Vector3 p = Vector3.Scale(v * n, scale);
                if (p.y < -scale.y * 0.35f) p.y = -scale.y * 0.35f + (p.y + scale.y * 0.35f) * 0.2f;
                float cover = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.75f, v.y)) * topAmount;
                Color c = Color.Lerp(body * Rand(0.88f, 1.08f), top, cover); c.a = emissive;
                Vert(centre + p, c, sway, flex);
            }
            int[] tris = ico.triangles;
            for (int i = 0; i < tris.Length; i += 3) Tri(start + tris[i], start + tris[i + 1], start + tris[i + 2]);
            Object.DestroyImmediate(ico);
        }

        /// <summary>Elongated crystal (hexagonal prism with a pointed tip).</summary>
        public void Crystal(Vector3 basePoint, Vector3 direction, float length, float radius, Color c, float emissive)
        {
            Color lit = c; lit.a = emissive;
            Vector3 tipBase = basePoint + direction * (length * 0.75f);
            Tube(basePoint, tipBase, radius * 0.8f, radius, 6, lit, lit, 0f, 0f, 0f, true, false);
            Tube(tipBase, basePoint + direction * length, radius, 0f, 6, lit, lit * 1.15f, 0f, 0f, 0f, false, false);
        }

        /// <summary>A bent strip hanging from the origin (roots, vines), width w, n segments, optional leaves.</summary>
        public void Hanging(Vector3 start, float length, float width, int segments, Color c0, Color c1, float curl, float leafChance, Color leaf)
        {
            Vector3 p = start; Vector3 dir = Vector3.down; Vector3 side = Vector3.right * width * 0.5f;
            int prevL = Vert(p - side, c0, 0f, 1f), prevR = Vert(p + side, c0, 0f, 1f);
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                dir = Quaternion.Euler(Rand(-curl, curl), 0f, Rand(-curl, curl)) * dir;
                p += dir * (length / segments);
                Vector3 s = side * (1f - t * 0.6f);
                Color c = Color.Lerp(c0, c1, t);
                int l = Vert(p - s, c, t, 1f), r = Vert(p + s, c, t, 1f);
                Quad(prevL, l, r, prevR); Quad(prevR, r, l, prevL);
                if (Rand(0f, 1f) < leafChance)
                {
                    Vector3 off = new Vector3(Rand(-1f, 1f), Rand(-0.3f, 0.2f), Rand(-1f, 1f)).normalized * width * 2.2f;
                    int a = Vert(p, leaf, t, 1f), b = Vert(p + off + Vector3.up * width, leaf, t, 1f), d = Vert(p + off * 1.6f, leaf * 0.85f, t, 1f);
                    Tri(a, b, d); Tri(a, d, b);
                }
                prevL = l; prevR = r;
            }
        }

        /// <summary>Double-sided leaf/blade from a base point along a direction, slightly bent.</summary>
        public void Leaf(Vector3 basePoint, Vector3 direction, float length, float width, Color c0, Color c1, float sway0, float droop)
        {
            Vector3 side = Vector3.Cross(direction, Vector3.up).normalized * width * 0.5f;
            if (side.sqrMagnitude < 1e-6f) side = Vector3.right * width * 0.5f;
            Vector3 mid = basePoint + direction * (length * 0.5f) + Vector3.up * (length * 0.08f);
            Vector3 tip = basePoint + direction * length + Vector3.down * droop;
            int b = Vert(basePoint, c0, sway0, 0.6f), l = Vert(mid - side, Color.Lerp(c0, c1, 0.5f), Mathf.Lerp(sway0, 1f, 0.5f), 0.8f);
            int r = Vert(mid + side, Color.Lerp(c0, c1, 0.5f), Mathf.Lerp(sway0, 1f, 0.5f), 0.8f), t = Vert(tip, c1, 1f, 1f);
            Tri(b, l, t); Tri(b, t, r); Tri(b, t, l); Tri(b, r, t);
        }

        /// <summary>One drooping tier of needles: apex, shoulder ring, jagged outer tips and a closed underside.</summary>
        public void Skirt(Vector3 baseCentre, float height, float radius, int sides, Color under, Color body, Color tips, Color top, float sway0, float sway1, float flex)
        {
            int apex = Vert(baseCentre + Vector3.up * height, top, sway1, flex);
            int[] shoulder = new int[sides], outer = new int[sides], inner = new int[sides];
            float twist = Rand(0f, Mathf.PI * 2f);
            for (int s = 0; s < sides; s++)
            {
                float a = twist + s / (float)sides * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float clump = s % 2 == 0 ? Rand(1f, 1.18f) : Rand(0.72f, 0.88f); // alternating needle clumps
                float swayMid = Mathf.Lerp(sway0, sway1, 0.6f);
                shoulder[s] = Vert(baseCentre + d * radius * Rand(0.5f, 0.6f) + Vector3.up * height * Rand(0.48f, 0.56f), Color.Lerp(body, top, 0.55f), swayMid, flex);
                outer[s] = Vert(baseCentre + d * radius * clump + Vector3.down * height * Rand(0.05f, 0.16f) * clump, tips, sway0 + 0.05f, flex * 1.2f);
                inner[s] = Vert(baseCentre + d * radius * 0.32f + Vector3.up * height * 0.12f, under, sway0, flex);
            }
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                Tri(apex, shoulder[n], shoulder[s]);
                Quad(shoulder[s], shoulder[n], outer[n], outer[s]);
                Quad(outer[s], outer[n], inner[n], inner[s]);
            }
        }

        /// <summary>Faceted foliage blob (puffy canopy clump), lighter on top, swaying.</summary>
        public void Blob(Vector3 centre, Vector3 scale, Color bottom, Color top, float sway, float flex)
        {
            Mesh ico = Icosphere(1);
            int start = V.Count;
            float seed = Rand(0f, 100f);
            foreach (Vector3 v in ico.vertices)
            {
                float n = 1f + AbyssNoise.Perlin(v.x * 1.9f + seed, v.y * 1.9f, v.z * 1.9f) * 0.32f;
                Vector3 p = Vector3.Scale(v * n, scale);
                if (p.y < -scale.y * 0.45f) p.y = -scale.y * 0.45f + (p.y + scale.y * 0.45f) * 0.3f; // flattened underside
                Color c = Color.Lerp(bottom, top, Mathf.SmoothStep(0f, 1f, v.y * 0.5f + 0.5f)) * Rand(0.92f, 1.06f); c.a = 0f;
                Vert(centre + p, c, sway, flex);
            }
            int[] tris = ico.triangles;
            for (int i = 0; i < tris.Length; i += 3) Tri(start + tris[i], start + tris[i + 1], start + tris[i + 2]);
            Object.DestroyImmediate(ico);
        }

        public Mesh Build(string name)
        {
            Mesh mesh = new Mesh { name = name };
            if (V.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(V); mesh.SetColors(C); mesh.SetUVs(0, U); mesh.SetTriangles(T, 0);
            mesh.RecalculateNormals();
            SyncSoft();
            bool soft = false;
            for (int i = 0; i < U2.Count && !soft; i++) soft = U2[i].x > 0f;
            if (soft) // authored normals for crowns and blades; the shader blends them in by uv1.x
            {
                mesh.SetUVs(1, U2);
                Vector3[] normals = mesh.normals;
                for (int i = 0; i < normals.Length; i++) if (N[i] != Vector3.zero) normals[i] = N[i];
                mesh.normals = normals;
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh Icosphere(int subdivisions)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            List<Vector3> v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            List<int> f = new List<int> { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            for (int s = 0; s < subdivisions; s++)
            {
                Dictionary<long, int> mids = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                    if (mids.TryGetValue(key, out int m)) return m;
                    v.Add(((v[a] + v[b]) * 0.5f).normalized); mids[key] = v.Count - 1; return v.Count - 1;
                }
                List<int> next = new List<int>();
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = next;
            }
            Mesh mesh = new Mesh(); mesh.SetVertices(v); mesh.SetTriangles(f, 0);
            return mesh;
        }
    }

    /// <summary>Procedural low-poly props, vegetation and ore meshes saved under Models/WorldV2/Props (no Meshy).</summary>
    public static class ProceduralMeshes
    {
        /// <summary>Opaque palette colour (alpha 0 = no emission).</summary>
        private static Color K(float r, float g, float b) => new Color(r, g, b, 0f);
        public const string Folder = "Assets/_Project/Models/WorldV2/Props/";
        static readonly Color Bark = K(0.36f, 0.25f, 0.18f), BarkDark = K(0.24f, 0.17f, 0.13f);
        static readonly Color Needle = K(0.16f, 0.34f, 0.30f), NeedleDark = K(0.10f, 0.24f, 0.24f);
        static readonly Color Snow = K(0.93f, 0.96f, 1f), Ice = K(0.62f, 0.84f, 0.96f);
        static readonly Color Stone = K(0.46f, 0.49f, 0.55f), StoneWarm = K(0.45f, 0.40f, 0.34f), Granite = K(0.09f, 0.1f, 0.12f);
        static readonly Color Jungle = K(0.20f, 0.46f, 0.24f), JungleLight = K(0.42f, 0.66f, 0.30f), Moss = K(0.30f, 0.50f, 0.22f);

        static readonly Color Sandstone = K(0.46f, 0.31f, 0.19f), SandstoneDark = K(0.26f, 0.16f, 0.1f), SandTop = K(0.82f, 0.62f, 0.36f), Bone = K(0.78f, 0.71f, 0.56f);
        static readonly Color Cactus = K(0.3f, 0.36f, 0.2f), CactusDark = K(0.16f, 0.2f, 0.13f);
        static readonly Color Geode = K(0.09f, 0.08f, 0.16f), CrystalCyan = new Color(0.32f, 0.86f, 1f, 0f), CrystalMagenta = new Color(0.86f, 0.42f, 1f, 0f);

        /// <summary>A bunch of emissive crystal columns from one root.</summary>
        private static void PrismCluster(MeshKit k, Color tone, int count, float length, float radius)
        {
            k.Rock(Vector3.up * radius * 0.5f, new Vector3(radius * 2.4f, radius * 1.1f, radius * 2.2f), Geode, K(0.18f, 0.2f, 0.32f), 0.3f, 0.25f, 0);
            for (int i = 0; i < count; i++)
            {
                float spread = i == 0 ? 0.08f : 0.62f;
                Vector3 d = (Vector3.up + new Vector3(k.Rand(-spread, spread), 0f, k.Rand(-spread, spread))).normalized;
                Vector3 at = new Vector3(k.Rand(-radius, radius), radius * 0.4f, k.Rand(-radius, radius));
                k.Crystal(at, d, length * (i == 0 ? 1f : k.Rand(0.4f, 0.82f)), radius * (i == 0 ? 1f : k.Rand(0.45f, 0.8f)), Color.Lerp(tone, Color.white, k.Rand(0f, 0.08f)), k.Rand(0.22f, 0.42f));
            }
        }

        private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        /// <summary>Loads or (re)builds a prop mesh asset by id; idempotent.</summary>
        public static Mesh Get(string id)
        {
            if (cache.TryGetValue(id, out Mesh cached) && cached != null) return cached;
            Directory.CreateDirectory(Folder);
            string path = Folder + id + ".asset";
            int seed = 17; foreach (char ch in id) seed = seed * 31 + ch;
            MeshKit kit = new MeshKit(seed);
            Build(id, kit);
            Mesh fresh = kit.Build(id);
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) { AssetDatabase.CreateAsset(fresh, path); existing = fresh; }
            else { EditorUtility.CopySerialized(fresh, existing); Object.DestroyImmediate(fresh); EditorUtility.SetDirty(existing); }
            cache[id] = existing;
            return existing;
        }

        /// <summary>Clears the in-memory cache (start of each build).</summary>
        public static void ResetCache() => cache.Clear();

        private static void Build(string id, MeshKit k)
        {
            if (WorldProps.TryBuild(id, k) || HeartProps.TryBuild(id, k) || ResourceRocks.TryBuild(id, k)) return;
            switch (id)
            {
                case "pine_a": Pine(k, 12f, 3.1f, 6, 0.8f, Needle, true); break;
                case "pine_b": Pine(k, 10f, 2.6f, 5, 0.75f, K(0.14f, 0.3f, 0.24f), true); break;
                case "pine_c": Pine(k, 15f, 2.0f, 7, 0.86f, K(0.12f, 0.27f, 0.25f), true); break; // tall narrow fir
                case "pine_frost": Pine(k, 9f, 2.5f, 5, 0.78f, Color.Lerp(Needle, Ice, 0.35f), true); break;
                case "pine_far": k.Tube(Vector3.zero, Vector3.up * 2f, 0.14f, 0.12f, 4, BarkDark, Bark, 0f, 0.1f, 0.1f, false, false); k.Skirt(Vector3.up * 1.4f, 5.5f, 3f, 6, NeedleDark * 0.8f, NeedleDark, Needle, Color.Lerp(Needle, Snow, 0.7f), 0.1f, 0.5f, 0.4f); k.Skirt(Vector3.up * 5.2f, 6f, 2f, 6, NeedleDark * 0.8f, Needle, Needle, Snow, 0.5f, 1f, 0.5f); break;
                case "pine_dead": DeadPine(k); break;
                case "pine_sapling": Pine(k, 3.4f, 1.15f, 3, 0.78f, Needle, true); break;
                case "trail_marker": // pioneers' cairn with a red rag: readable through the fog at every ramp
                    k.Rock(Vector3.up * 0.22f, new Vector3(0.6f, 0.32f, 0.55f), Stone * 0.55f, Snow, 0.45f, 0.25f);
                    k.Rock(Vector3.up * 0.58f, new Vector3(0.4f, 0.24f, 0.36f), Stone * 0.5f, Snow, 0.45f, 0.25f);
                    k.Rock(Vector3.up * 0.84f, new Vector3(0.24f, 0.17f, 0.22f), Stone * 0.6f, Snow, 0.6f, 0.2f);
                    k.Tube(Vector3.up * 0.4f, Vector3.up * 2.5f, 0.06f, 0.045f, 5, BarkDark, Bark, 0f, 0.2f, 0.2f, false, true);
                    k.Rock(new Vector3(0.36f, 2.22f, 0f), new Vector3(0.36f, 0.2f, 0.035f), new Color(0.82f, 0.16f, 0.1f, 0f), new Color(0.82f, 0.16f, 0.1f, 0f), 0f, 0.08f, 0, 0.28f); break;
                // ---- Scorched Basin
                case "sand_boulder":
                    k.Rock(Vector3.up * 0.55f, new Vector3(1.4f, 1f, 1.2f), Sandstone, SandTop, 0.5f, 0.34f); break;
                case "hoodoo": // wind-eaten rock column with a balanced cap
                    k.Tube(Vector3.down * 0.2f, Vector3.up * 2.4f, 1.15f, 0.62f, 7, SandstoneDark, Sandstone, 0f, 0f, 0f, false, true, 0.4f, 0.16f);
                    k.Tube(Vector3.up * 2.3f, Vector3.up * 4.2f, 0.62f, 0.42f, 7, Sandstone, SandstoneDark, 0f, 0f, 0f, false, true, 0.4f, 0.18f);
                    k.Rock(Vector3.up * 4.7f, new Vector3(1.25f, 0.62f, 1.1f), SandstoneDark, SandTop, 0.65f, 0.28f); break;
                case "ash_cactus": // columnar succulent of the buried desert
                    k.Tube(Vector3.zero, Vector3.up * 3.2f, 0.34f, 0.22f, 6, CactusDark, Cactus, 0f, 0.3f, 0.1f, false, true, 0.3f, 0.05f);
                    for (int i = 0; i < 2; i++)
                    {
                        float a = i * Mathf.PI + k.Rand(-0.4f, 0.4f); Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), at = Vector3.up * k.Rand(1.1f, 1.8f);
                        k.Tube(at, at + d * 0.7f + Vector3.up * 0.15f, 0.16f, 0.15f, 5, CactusDark, Cactus, 0.2f, 0.3f, 0.1f, false, false);
                        k.Tube(at + d * 0.7f + Vector3.up * 0.15f, at + d * 0.75f + Vector3.up * 1.05f, 0.15f, 0.1f, 5, Cactus, Cactus, 0.3f, 0.45f, 0.1f, false, true);
                    }
                    k.Rock(Vector3.up * 3.25f, Vector3.one * 0.16f, new Color(0.95f, 0.5f, 0.2f, 0.45f), new Color(1f, 0.72f, 0.3f, 0.5f), 0.5f, 0.1f, 0, 0.45f); break;
                case "rib_bones": // the ribcage of something enormous, half buried
                    for (int i = 0; i < 6; i++)
                    {
                        float z = -2.6f + i * 1.05f, reach = 2.2f + 0.4f * Mathf.Sin(i * 0.6f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Vector3 a = new Vector3(s * 0.25f, 0f, z), b = new Vector3(s * reach, 1.9f, z + 0.1f), c = new Vector3(s * reach * 0.62f, 3.9f, z + 0.2f);
                            k.Tube(a, b, 0.17f, 0.13f, 5, Bone * 0.8f, Bone, 0f, 0f, 0f, false, false);
                            k.Tube(b, c, 0.13f, 0.03f, 5, Bone, Bone * 1.08f, 0f, 0f, 0f, false, false);
                        }
                    }
                    k.Tube(new Vector3(0f, 0.1f, -3f), new Vector3(0f, 0.15f, 3.1f), 0.26f, 0.18f, 6, Bone * 0.75f, Bone * 0.9f, 0f, 0f, 0f, true, true); break;
                case "dry_shrub":
                    for (int i = 0; i < 7; i++)
                    {
                        Vector3 d = new Vector3(k.Rand(-0.75f, 0.75f), k.Rand(0.6f, 1.1f), k.Rand(-0.75f, 0.75f));
                        k.Tube(Vector3.zero, d, 0.05f, 0.012f, 3, SandstoneDark, K(0.62f, 0.5f, 0.3f), 0f, 0.8f, 0.5f, false, false);
                    }
                    break;
                case "obsidian_shard":
                    k.Rock(Vector3.up * 0.14f, new Vector3(0.55f, 0.26f, 0.5f), SandstoneDark, SandTop, 0.4f, 0.3f);
                    for (int i = 0; i < 5; i++) k.Crystal(new Vector3(k.Rand(-0.25f, 0.25f), 0.18f, k.Rand(-0.25f, 0.25f)), (Vector3.up + new Vector3(k.Rand(-0.6f, 0.6f), 0f, k.Rand(-0.6f, 0.6f))).normalized, k.Rand(0.45f, 1f), k.Rand(0.07f, 0.13f), new Color(0.3f, 0.12f, 0.08f), 0.55f);
                    break;
                case "rock_hanging":
                    for (int i = 0; i < 3; i++) { Vector3 at = new Vector3(k.Rand(-0.5f, 0.5f), 0f, k.Rand(-0.5f, 0.5f)); k.Tube(at + Vector3.up * 0.2f, at + Vector3.down * k.Rand(1.2f, 3.4f), k.Rand(0.24f, 0.42f), 0f, 5, SandstoneDark, Sandstone, 0f, 0f, 0f, true, false); }
                    break;
                case "ore_chitin": k.Rock(Vector3.up * 0.3f, new Vector3(0.95f, 0.55f, 0.85f), Sandstone * 0.8f, SandTop, 0.4f, 0.3f); for (int i = 0; i < 5; i++) { float a = i / 5f * Mathf.PI * 2f; Vector3 d = new Vector3(Mathf.Cos(a), 0.75f, Mathf.Sin(a)).normalized; k.Tube(d * 0.25f + Vector3.up * 0.4f, d * 0.95f + Vector3.up * 0.55f, 0.18f, 0f, 5, K(0.24f, 0.32f, 0.2f), K(0.5f, 0.62f, 0.34f), 0f, 0f, 0f, true, false); } break;
                case "relic_ash": k.Rock(Vector3.up * 0.4f, new Vector3(0.75f, 0.6f, 0.7f), SandstoneDark, SandTop, 0.4f, 0.22f); k.Tube(Vector3.up * 0.5f, Vector3.up * 1.2f, 0.2f, 0.12f, 6, new Color(0.75f, 0.42f, 0.16f, 0.5f), new Color(1f, 0.7f, 0.3f, 0.8f), 0f, 0f, 0f, true, true); break;
                // ---- Prism Caverns
                case "crystal_large": PrismCluster(k, CrystalCyan, 7, 3.2f, 0.42f); break;
                case "crystal_magenta": PrismCluster(k, CrystalMagenta, 6, 2.6f, 0.36f); break;
                case "crystal_small": PrismCluster(k, Color.Lerp(CrystalCyan, CrystalMagenta, 0.35f), 5, 0.9f, 0.13f); break;
                case "geode_rock":
                    k.Rock(Vector3.up * 0.6f, new Vector3(1.35f, 1f, 1.2f), Geode, K(0.18f, 0.2f, 0.32f), 0.5f, 0.34f);
                    for (int i = 0; i < 6; i++) k.Crystal(new Vector3(k.Rand(-0.6f, 0.6f), 1.1f, k.Rand(-0.6f, 0.6f)), (Vector3.up + new Vector3(k.Rand(-0.7f, 0.7f), 0f, k.Rand(-0.7f, 0.7f))).normalized, k.Rand(0.45f, 1f), k.Rand(0.08f, 0.15f), i % 2 == 0 ? CrystalCyan : CrystalMagenta, 0.34f);
                    break;
                case "glow_moss":
                    for (int i = 0; i < 8; i++) { float a = i / 8f * Mathf.PI * 2f; k.Leaf(Vector3.up * 0.03f, new Vector3(Mathf.Cos(a), 0.14f, Mathf.Sin(a)).normalized, k.Rand(0.45f, 0.85f), k.Rand(0.25f, 0.4f), new Color(0.1f, 0.34f, 0.42f, 0.25f), new Color(0.36f, 0.9f, 0.9f, 0.5f), 0f, 0.1f); }
                    break;
                case "crystal_hanging":
                    for (int i = 0; i < 4; i++) { Vector3 at = new Vector3(k.Rand(-0.5f, 0.5f), 0.2f, k.Rand(-0.5f, 0.5f)); k.Crystal(at, (Vector3.down + new Vector3(k.Rand(-0.2f, 0.2f), 0f, k.Rand(-0.2f, 0.2f))).normalized, k.Rand(1f, 3.2f), k.Rand(0.12f, 0.26f), i % 2 == 0 ? CrystalCyan : CrystalMagenta, 0.34f); }
                    break;
                case "ore_crystal": k.Rock(Vector3.up * 0.3f, new Vector3(0.9f, 0.55f, 0.8f), Geode, K(0.18f, 0.2f, 0.32f), 0.4f, 0.3f); for (int i = 0; i < 7; i++) k.Crystal(new Vector3(k.Rand(-0.35f, 0.35f), 0.42f, k.Rand(-0.3f, 0.3f)), (Vector3.up + new Vector3(k.Rand(-0.6f, 0.6f), 0f, k.Rand(-0.6f, 0.6f))).normalized, k.Rand(0.55f, 1.25f), k.Rand(0.09f, 0.16f), CrystalCyan, 0.5f); break;
                case "ore_shard": k.Rock(Vector3.up * 0.2f, new Vector3(0.6f, 0.34f, 0.55f), Geode, K(0.18f, 0.2f, 0.32f), 0.4f, 0.3f); for (int i = 0; i < 4; i++) k.Crystal(new Vector3(k.Rand(-0.2f, 0.2f), 0.26f, k.Rand(-0.2f, 0.2f)), (Vector3.up + new Vector3(k.Rand(-0.6f, 0.6f), 0f, k.Rand(-0.6f, 0.6f))).normalized, k.Rand(0.35f, 0.7f), k.Rand(0.06f, 0.1f), CrystalMagenta, 0.5f); break;
                case "relic_prism": k.Rock(Vector3.up * 0.25f, new Vector3(0.7f, 0.36f, 0.65f), Geode, K(0.18f, 0.2f, 0.32f), 0.4f, 0.2f); k.Crystal(Vector3.up * 0.4f, Vector3.up, 1.5f, 0.32f, new Color(0.8f, 0.7f, 1f), 0.62f); k.Crystal(new Vector3(0.28f, 0.34f, 0.12f), new Vector3(0.4f, 1f, 0.1f).normalized, 0.8f, 0.14f, CrystalMagenta, 0.5f); break;
                case "snow_drift": // deep soft snow, taller than the explorer: fall into it
                    k.Rock(Vector3.up * 0.75f, new Vector3(3.1f, 1.95f, 2.7f), Snow, Snow, 1f, 0.16f, 2);
                    k.Rock(new Vector3(2.3f, 0.2f, 0.8f), new Vector3(1.7f, 0.95f, 1.5f), Snow, Snow, 1f, 0.2f);
                    k.Rock(new Vector3(-2f, 0.15f, -1f), new Vector3(1.5f, 0.8f, 1.6f), Snow, Snow, 1f, 0.2f); break;
                case "training_boulder": // hub climbing boulder dressing the 4x4x1 training wall collider
                    k.Rock(Vector3.up * 2f, new Vector3(2.45f, 2.3f, 0.95f), Granite, Snow, 0.22f, 0.28f, 2); // dark: the sunlit hub saturates light stone
                    k.Rock(new Vector3(-1.9f, 0.35f, 0.6f), new Vector3(0.9f, 0.6f, 0.8f), Granite * 1.1f, Snow, 0.45f, 0.3f);
                    k.Rock(new Vector3(2.1f, 0.3f, -0.5f), new Vector3(0.7f, 0.5f, 0.7f), Granite * 1.2f, Snow, 0.45f, 0.3f); break;
                case "boulder_a": k.Rock(Vector3.up * 0.6f, new Vector3(1.4f, 1f, 1.2f), Stone, Snow, 0.85f, 0.32f); break;
                case "boulder_b": k.Rock(Vector3.up * 0.9f, new Vector3(1.1f, 1.5f, 1.3f), Stone * 0.9f, Snow, 0.7f, 0.4f); break;
                case "shrub_snow": for (int i = 0; i < 4; i++) k.Rock(new Vector3(k.Rand(-0.6f, 0.6f), 0.35f, k.Rand(-0.6f, 0.6f)), Vector3.one * k.Rand(0.45f, 0.7f), NeedleDark, Snow, 0.9f, 0.3f, 0); break;
                case "log_fallen": k.Tube(new Vector3(-2.5f, 0.35f, 0f), new Vector3(2.5f, 0.3f, 0f), 0.38f, 0.32f, 7, Bark, BarkDark, 0f, 0f, 0f, true, true); k.Rock(new Vector3(0f, 0.62f, 0f), new Vector3(2.2f, 0.18f, 0.32f), Snow, Snow, 1f, 0.2f, 0); break;
                case "ice_cluster": for (int i = 0; i < 7; i++) k.Crystal(new Vector3(k.Rand(-0.6f, 0.6f), 0f, k.Rand(-0.6f, 0.6f)), (Vector3.up + new Vector3(k.Rand(-0.5f, 0.5f), 0f, k.Rand(-0.5f, 0.5f))).normalized, k.Rand(0.8f, 2.4f), k.Rand(0.12f, 0.26f), Ice, 0.25f); break;
                case "icicles": for (int i = 0; i < 9; i++) { Vector3 p = new Vector3(k.Rand(-1.2f, 1.2f), 0f, k.Rand(-0.4f, 0.4f)); k.Tube(p, p + Vector3.down * k.Rand(0.6f, 2.6f), k.Rand(0.07f, 0.16f), 0f, 5, Ice, Snow, 0f, 0f, 0f, true, false); } break;
                case "frozen_root": for (int i = 0; i < 3; i++) k.Hanging(new Vector3(k.Rand(-0.8f, 0.8f), 0f, 0f), k.Rand(4f, 8f), k.Rand(0.18f, 0.3f), 7, BarkDark, Color.Lerp(Bark, Ice, 0.5f), 14f, 0f, Ice); break;
                case "jungle_tree": JungleTree(k, 3); break;
                case "jungle_tree_b": JungleTree(k, 2); break;
                case "jungle_tree_far": k.Tube(Vector3.zero, Vector3.up * 13f, 0.9f, 0.55f, 5, BarkDark, Bark, 0f, 0.2f, 0.1f, false, false); k.Blob(Vector3.up * 15f, new Vector3(7f, 4.5f, 7f), Jungle * 0.7f, JungleLight, 0.8f, 0.3f); break;
                case "broadleaf": for (int i = 0; i < 7; i++) { float a = i / 7f * Mathf.PI * 2f + k.Rand(-0.2f, 0.2f); Vector3 d = new Vector3(Mathf.Cos(a), k.Rand(0.35f, 0.8f), Mathf.Sin(a)).normalized; k.Leaf(Vector3.up * 0.1f, d, k.Rand(1.2f, 2.1f), k.Rand(0.7f, 1f), Jungle * 0.8f, JungleLight, 0.1f, 0.35f); } break;
                case "fern": for (int i = 0; i < 9; i++) { float a = i / 9f * Mathf.PI * 2f; Vector3 d = new Vector3(Mathf.Cos(a), 0.55f, Mathf.Sin(a)).normalized; k.Leaf(Vector3.zero, d, k.Rand(0.9f, 1.4f), 0.35f, Moss * 0.8f, JungleLight * 1.1f, 0f, 0.5f); } break;
                case "mushroom_glow": for (int i = 0; i < 4; i++) { Vector3 p = new Vector3(k.Rand(-0.5f, 0.5f), 0f, k.Rand(-0.5f, 0.5f)); float h = k.Rand(0.35f, 1.1f); k.Tube(p, p + Vector3.up * h, 0.06f, 0.05f, 5, K(0.85f, 0.85f, 0.75f), K(0.9f, 0.9f, 0.8f), 0f, 0.3f, 0.2f, false, false); Color cap = new Color(0.25f, 0.95f, 0.85f, 1f); k.Tube(p + Vector3.up * (h - 0.05f), p + Vector3.up * (h + 0.22f), h * 0.45f, 0.02f, 7, cap * 0.8f, cap, 0.3f, 0.35f, 0.2f, true, false); } break;
                case "vine_hanging": for (int i = 0; i < 4; i++) k.Hanging(new Vector3(k.Rand(-1f, 1f), 0f, 0f), k.Rand(5f, 12f), 0.12f, 9, Moss * 0.7f, Jungle, 6f, 0.45f, JungleLight); break;
                case "moss_mound": k.Rock(Vector3.up * 0.25f, new Vector3(1.4f, 0.5f, 1.2f), StoneWarm * 0.8f, Moss, 1f, 0.35f); break;
                case "flowers": for (int i = 0; i < 6; i++) { Vector3 p = new Vector3(k.Rand(-0.4f, 0.4f), 0f, k.Rand(-0.4f, 0.4f)); float h = k.Rand(0.3f, 0.6f); k.Tube(p, p + Vector3.up * h, 0.02f, 0.015f, 3, Moss, Moss, 0f, 1f, 0.8f, false, false); Color bloom = i % 2 == 0 ? new Color(0.95f, 0.45f, 0.6f, 0.35f) : new Color(1f, 0.85f, 0.35f, 0.35f); k.Rock(p + Vector3.up * h, Vector3.one * 0.08f, bloom, bloom, 0f, 0.1f, 0, 0f, 1f, 0.8f); } break;
                case "lantern_post": LanternPost(k); break;
                case "fence": Fence(k); break;
                // ores and gatherables (ExtractableNode visuals)
                case "ore_quartz": k.Rock(Vector3.up * 0.35f, new Vector3(0.9f, 0.6f, 0.8f), Stone * 0.85f, Snow, 0.4f, 0.3f); for (int i = 0; i < 6; i++) k.Crystal(new Vector3(k.Rand(-0.35f, 0.35f), 0.45f, k.Rand(-0.3f, 0.3f)), (Vector3.up + new Vector3(k.Rand(-0.7f, 0.7f), 0f, k.Rand(-0.7f, 0.7f))).normalized, k.Rand(0.5f, 1.1f), k.Rand(0.08f, 0.15f), K(0.65f, 0.9f, 1f), 0.7f); break;
                case "ore_bronze": k.Rock(Vector3.up * 0.3f, new Vector3(0.9f, 0.55f, 0.8f), Stone * 0.8f, Snow, 0.3f, 0.3f); k.Tube(new Vector3(-0.1f, 0.35f, 0.1f), new Vector3(0.2f, 0.75f, -0.05f), 0.32f, 0.32f, 8, K(0.55f, 0.42f, 0.22f), K(0.35f, 0.55f, 0.45f), 0f, 0f, 0f, true, true); break;
                case "relic_ice": k.Rock(Vector3.up * 0.55f, new Vector3(0.7f, 0.9f, 0.7f), Ice * 0.9f, Snow, 0.5f, 0.2f, 1, 0.15f); k.Tube(new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0.95f, 0f), 0.16f, 0.1f, 6, new Color(0.62f, 0.45f, 0.2f, 0.4f), new Color(0.75f, 0.6f, 0.3f, 0.6f), 0f, 0f, 0f, true, true); break;
                case "herb_plant": for (int i = 0; i < 8; i++) { float a = i / 8f * Mathf.PI * 2f; k.Leaf(Vector3.up * 0.05f, new Vector3(Mathf.Cos(a), 0.9f, Mathf.Sin(a)).normalized, 0.55f, 0.22f, Moss, JungleLight, 0f, 0.15f); } for (int i = 0; i < 5; i++) k.Rock(new Vector3(k.Rand(-0.15f, 0.15f), 0.45f, k.Rand(-0.15f, 0.15f)), Vector3.one * 0.07f, new Color(0.9f, 0.2f, 0.25f, 0.3f), Color.white, 0f, 0.1f, 0); break;
                case "resin_node": k.Tube(Vector3.zero, Vector3.up * 0.9f, 0.45f, 0.4f, 7, BarkDark, Bark, 0f, 0f, 0f, false, true); for (int i = 0; i < 5; i++) k.Rock(new Vector3(k.Rand(-0.45f, 0.45f), k.Rand(0.3f, 0.85f), k.Rand(-0.45f, 0.45f)), Vector3.one * k.Rand(0.1f, 0.18f), new Color(1f, 0.62f, 0.15f, 0.55f), new Color(1f, 0.8f, 0.3f, 0.6f), 0.5f, 0.2f, 0, 0.55f); break;
                case "jade_idol": k.Tube(Vector3.zero, Vector3.up * 0.3f, 0.45f, 0.42f, 6, StoneWarm, StoneWarm, 0f, 0f, 0f, false, true); k.Tube(Vector3.up * 0.3f, Vector3.up * 0.95f, 0.22f, 0.18f, 6, new Color(0.25f, 0.65f, 0.45f, 0.25f), new Color(0.4f, 0.8f, 0.55f, 0.35f), 0f, 0f, 0f, false, true); k.Rock(Vector3.up * 1.1f, new Vector3(0.22f, 0.2f, 0.2f), new Color(0.3f, 0.75f, 0.5f, 0.4f), new Color(0.5f, 0.9f, 0.6f, 0.4f), 0.4f, 0.15f, 0); break;
                case "spring": for (int i = 0; i < 9; i++) { float a = i / 9f * Mathf.PI * 2f; k.Rock(new Vector3(Mathf.Cos(a) * 0.9f, 0.12f, Mathf.Sin(a) * 0.9f), new Vector3(0.32f, 0.22f, 0.32f), StoneWarm, Moss, 0.6f, 0.3f, 0); } int c0 = k.Vert(Vector3.up * 0.12f, new Color(0.35f, 0.75f, 0.85f, 0.45f), 0f, 0f); for (int i = 0; i < 10; i++) { float a0 = i / 10f * Mathf.PI * 2f, a1 = (i + 1) / 10f * Mathf.PI * 2f; int p0 = k.Vert(new Vector3(Mathf.Cos(a0) * 0.85f, 0.12f, Mathf.Sin(a0) * 0.85f), new Color(0.3f, 0.65f, 0.78f, 0.4f), 0f, 0f); int p1 = k.Vert(new Vector3(Mathf.Cos(a1) * 0.85f, 0.12f, Mathf.Sin(a1) * 0.85f), new Color(0.3f, 0.65f, 0.78f, 0.4f), 0f, 0f); k.Tri(c0, p1, p0); } break;
                case "wood_pile": for (int i = 0; i < 6; i++) { float y = 0.2f + (i / 3) * 0.36f; float x = (i % 3 - 1) * 0.4f + (i / 3) * 0.2f; k.Tube(new Vector3(x, y, -0.9f), new Vector3(x, y, 0.9f), 0.19f, 0.19f, 6, Bark, BarkDark, 0f, 0f, 0f, true, true); } break;
                default: k.Rock(Vector3.up * 0.5f, Vector3.one, Stone, Snow, 0.5f, 0.3f); break;
            }
        }

        /// <summary>Stylised conifer: visible trunk, drooping offset tiers of jagged needle skirts, snow resting on every
        /// tier's shoulders, a slight lean and a thin crown spike.</summary>
        private static void Pine(MeshKit k, float height, float radius, int tiers, float overlap, Color needle, bool snow)
        {
            Vector3 lean = new Vector3(k.Rand(-0.05f, 0.05f), 0f, k.Rand(-0.05f, 0.05f));
            k.Tube(Vector3.down * 0.3f, Vector3.up * height * 0.42f, 0.34f, 0.2f, 7, BarkDark, Bark, 0f, 0.12f, 0.1f, false, false, 0.3f, 0.12f);
            for (int r = 0; r < 4; r++) // root flare gripping the slope
            {
                float a = r * 1.5708f + k.Rand(-0.35f, 0.35f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                k.Tube(d * 0.12f + Vector3.up * 0.55f, d * k.Rand(0.8f, 1.15f) + Vector3.down * 0.25f, 0.17f, 0.05f, 4, BarkDark, BarkDark * 0.85f, 0f, 0f, 0f, false, false);
            }
            tiers += 2; // more, thinner tiers read as layered boughs instead of stacked cones
            float y = height * 0.15f;
            float tierHeight = (height - y) / (1f + (tiers - 1) * (1f - overlap)) * 1.05f;
            for (int i = 0; i < tiers; i++)
            {
                float f = i / (float)Mathf.Max(1, tiers - 1);
                float r = radius * Mathf.Lerp(1f, 0.2f, Mathf.Pow(f, 0.8f)) * k.Rand(0.88f, 1.1f);
                float h = tierHeight * Mathf.Lerp(1f, 0.72f, f);
                Vector3 c = Vector3.up * y + lean * y * 1.4f + new Vector3(k.Rand(-0.18f, 0.18f), 0f, k.Rand(-0.18f, 0.18f));
                Color dark = Color.Lerp(NeedleDark, needle, 0.2f) * k.Rand(0.9f, 1.05f), tips = Color.Lerp(needle, K(0.34f, 0.5f, 0.38f), 0.2f + 0.35f * f);
                Color top = snow ? Color.Lerp(needle, Snow, Mathf.Lerp(0.7f, 0.93f, f)) : Color.Lerp(needle, tips, 0.4f);
                float sway0 = y / height, sway1 = Mathf.Min(1f, (y + h) / height);
                k.Skirt(c, h, r, 9 + (i % 2), dark * 0.7f, dark, tips, top, sway0, sway1, 0.45f + f * 0.4f);
                if (i < tiers - 2) // side boughs break the silhouette
                    for (int b = 0; b < 2; b++)
                    {
                        float a = k.Rand(0f, Mathf.PI * 2f);
                        Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        k.Skirt(c + d * r * 0.5f + Vector3.down * h * 0.06f, h * 0.5f, r * 0.55f, 6, dark * 0.7f, dark, tips, top, sway0, sway1, 0.6f + f * 0.4f);
                    }
                if (snow && i % 2 == 0) // snow clumps resting on the boughs
                    for (int q = 0; q < 3; q++)
                    {
                        float a = k.Rand(0f, Mathf.PI * 2f);
                        Vector3 at = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * k.Rand(0.45f, 0.7f) + Vector3.up * h * 0.3f;
                        k.Rock(at, new Vector3(r * 0.22f, h * 0.09f, r * 0.2f), Snow, Snow, 1f, 0.25f, 0);
                    }
                y += h * (1f - overlap);
            }
            Vector3 crown = Vector3.up * (y + tierHeight * 0.45f) + lean * y * 1.4f;
            k.Tube(crown, crown + Vector3.up * height * 0.08f, 0.12f, 0f, 4, needle, snow ? Snow : needle, 0.95f, 1f, 0.8f, false, false);
        }

        private static void DeadPine(MeshKit k)
        {
            k.Tube(Vector3.zero, Vector3.up * 7f, 0.3f, 0.06f, 6, BarkDark, Color.Lerp(Bark, Snow, 0.3f), 0f, 1f, 0.15f, false, false, 0.3f, 0.12f);
            for (int i = 0; i < 6; i++)
            {
                float y = k.Rand(2f, 6.2f), a = k.Rand(0f, Mathf.PI * 2f);
                Vector3 b = Vector3.up * y, d = new Vector3(Mathf.Cos(a), k.Rand(0.1f, 0.5f), Mathf.Sin(a)).normalized;
                k.Tube(b, b + d * k.Rand(0.7f, 1.6f), 0.07f, 0.01f, 4, Bark, Snow, y / 7f, y / 7f + 0.1f, 0.3f, false, false);
            }
        }

        /// <summary>Broadleaf canopy tree: buttressed trunk splitting into branches, each ending in puffy faceted clumps,
        /// with lighter tops, darker undersides and a few hanging vines.</summary>
        private static void JungleTree(MeshKit k, int canopies)
        {
            float height = 14f + canopies * 2f;
            Vector3 lean = new Vector3(k.Rand(-0.1f, 0.1f), 0f, k.Rand(-0.1f, 0.1f));
            Vector3 knee = Vector3.up * height * 0.3f + lean * height * 0.2f + new Vector3(k.Rand(-0.6f, 0.6f), 0f, k.Rand(-0.6f, 0.6f));
            Vector3 fork = Vector3.up * height * 0.58f + lean * height * 0.5f;
            k.Tube(Vector3.down * 0.3f, knee, 1.05f, 0.78f, 8, BarkDark, Bark, 0f, 0.12f, 0.05f, false, false, 0.5f, 0.16f); // a trunk that bends on its way up
            k.Tube(knee, fork, 0.78f, 0.6f, 8, Bark, Color.Lerp(Bark, Moss, 0.3f), 0.12f, 0.25f, 0.05f, false, false, 0.4f, 0.14f);
            for (int i = 0; i < 6; i++) // buttress roots, solid wedges
            {
                float a = i / 6f * Mathf.PI * 2f + k.Rand(-0.25f, 0.25f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), side = new Vector3(-d.z, 0f, d.x) * 0.18f;
                Vector3 top = Vector3.up * k.Rand(2.4f, 3.8f) + d * 0.6f, foot = d * k.Rand(2.2f, 3.2f) + Vector3.down * 0.3f, inner = d * 0.7f + Vector3.down * 0.3f;
                int t0 = k.Vert(top + side, BarkDark, 0f, 0f), t1 = k.Vert(top - side, BarkDark, 0f, 0f), f0 = k.Vert(foot + side, BarkDark * 0.8f, 0f, 0f), f1 = k.Vert(foot - side, BarkDark * 0.8f, 0f, 0f);
                int i0 = k.Vert(inner + side, BarkDark, 0f, 0f), i1 = k.Vert(inner - side, BarkDark, 0f, 0f);
                k.Tri(t0, f0, i0); k.Tri(t0, i0, f0); k.Tri(t1, i1, f1); k.Tri(t1, f1, i1); k.Quad(t0, t1, f1, f0); k.Quad(t0, f0, f1, t1);
            }
            for (int e = 0; e < 3; e++) // epiphytes clinging to the trunk
            {
                float a = k.Rand(0f, Mathf.PI * 2f), at = k.Rand(0.25f, 0.85f);
                Vector3 on = Vector3.Lerp(knee, fork, at) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.7f;
                k.Blob(on, new Vector3(0.8f, 0.5f, 0.8f), Moss * 0.7f, JungleLight, 0.2f, 0.2f);
            }
            int branches = canopies + 3;
            for (int b = 0; b < branches; b++)
            {
                float a = b / (float)branches * Mathf.PI * 2f + k.Rand(-0.4f, 0.4f);
                Vector3 dir = new Vector3(Mathf.Cos(a), k.Rand(0.45f, 1f), Mathf.Sin(a)).normalized;
                Vector3 elbow = fork + dir * k.Rand(2.5f, 4f), tip = elbow + (dir + Vector3.up * 0.35f).normalized * k.Rand(2.5f, 4f);
                k.Tube(fork, elbow, 0.52f, 0.32f, 5, Bark, BarkDark, 0.25f, 0.45f, 0.2f, false, false);
                k.Tube(elbow, tip, 0.32f, 0.16f, 5, BarkDark, Bark, 0.45f, 0.65f, 0.2f, false, false);
                int clumps = 2 + (b % 2);
                for (int c = 0; c < clumps; c++) // layered umbrella clumps: broad, flat, lighter on top
                {
                    Vector3 at = tip + new Vector3(k.Rand(-2f, 2f), k.Rand(-0.4f, 1.2f), k.Rand(-2f, 2f));
                    float s = k.Rand(2.6f, 3.9f);
                    k.Blob(at, new Vector3(s, s * 0.52f, s), Jungle * 0.55f, Color.Lerp(JungleLight, K(0.58f, 0.78f, 0.36f), k.Rand(0f, 0.45f)), 0.75f + c * 0.08f, 0.35f);
                }
                k.Hanging(tip + Vector3.down * 1.2f, k.Rand(3f, 6.5f), 0.08f, 6, Jungle * 0.55f, Moss, 6f, 0.45f, JungleLight);
            }
            k.Blob(fork + Vector3.up * 5.8f, new Vector3(4.2f, 2.4f, 4.2f), Jungle * 0.58f, JungleLight * 1.05f, 1f, 0.35f);
        }

        private static void LanternPost(MeshKit k)
        {
            k.Tube(Vector3.zero, Vector3.up * 2.6f, 0.08f, 0.07f, 5, BarkDark, Bark, 0f, 0f, 0f, false, true);
            k.Tube(Vector3.up * 2.5f, new Vector3(0.55f, 2.6f, 0f), 0.04f, 0.04f, 4, Bark, Bark, 0f, 0f, 0f, true, true);
            Color glass = new Color(1f, 0.75f, 0.35f, 1f);
            k.Tube(new Vector3(0.55f, 2.1f, 0f), new Vector3(0.55f, 2.45f, 0f), 0.13f, 0.11f, 4, glass, glass, 0f, 0f, 0f, true, false);
            k.Tube(new Vector3(0.55f, 2.45f, 0f), new Vector3(0.55f, 2.62f, 0f), 0.17f, 0.02f, 4, BarkDark, BarkDark, 0f, 0f, 0f, true, false);
        }

        private static void Fence(MeshKit k)
        {
            for (int i = 0; i < 3; i++) k.Tube(new Vector3(i * 1.5f - 1.5f, 0f, 0f), new Vector3(i * 1.5f - 1.5f, 1.1f, 0f), 0.08f, 0.07f, 5, BarkDark, Bark, 0f, 0f, 0f, false, true);
            for (int r = 0; r < 2; r++) k.Tube(new Vector3(-1.6f, 0.45f + r * 0.45f, 0f), new Vector3(1.6f, 0.47f + r * 0.45f, 0f), 0.05f, 0.05f, 4, Bark, Bark, 0f, 0f, 0f, true, true);
        }
    }
}
