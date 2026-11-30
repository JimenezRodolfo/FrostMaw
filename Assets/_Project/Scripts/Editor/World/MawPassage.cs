using System.Collections.Generic;
using Abyss.Core;
using UnityEngine;

namespace Abyss.EditorTools.World
{
    /// <summary>A defined way down between two layers: a short cave (about 100 m) that opens at the foot of the cliff around
    /// the upper floor, hooks back under it through solid rock and comes out at the foot of the lower cavern's wall. Lanterns
    /// and glow props light the way in so the mouth reads as open from outside; cairns on the floor lead toward it. Builds the
    /// tunnel (walkable floor, climbable walls), toothed mouths in the style of each layer and the lights. Deterministic.</summary>
    public sealed class MawPassage
    {
        /// <summary>Tunnel floor width (m).</summary>
        public const float Width = 8f;
        /// <summary>Tunnel height at the crown (m).</summary>
        public const float Height = 7.1f;
        private const float Step = 2f, Protrude = 1.5f, LevelIn = 9f, LevelOut = 6f, ShellDepth = 7f, ShellOffset = 0.7f, LightSpacing = 13f, ChunkLength = 40f, MaxGradeDeg = 25f;
        private static readonly Vector2[] Section = // closed cross-section (x across, y up), floor first
        {
            new Vector2(-4f, 0f), new Vector2(-2f, -0.08f), new Vector2(0f, -0.1f), new Vector2(2f, -0.08f), new Vector2(4f, 0f),
            new Vector2(4.6f, 1.8f), new Vector2(4.4f, 3.8f), new Vector2(3.5f, 5.6f), new Vector2(1.8f, 6.8f), new Vector2(0f, Height),
            new Vector2(-1.8f, 6.8f), new Vector2(-3.5f, 5.6f), new Vector2(-4.4f, 3.8f), new Vector2(-4.6f, 1.8f),
        };
        private const int FloorEdges = 4; // edges 0..3 run across the floor

        /// <summary>Every passage, top to bottom (rebuilt with the terrain grid).</summary>
        public static readonly List<MawPassage> All = new List<MawPassage>();

        /// <summary>Which passage this is (0 gorge to jungle, 1 the open pass from the jungle to the basin).</summary>
        public int Index { get; private set; }
        /// <summary>Floor centreline from the upper mouth to the lower mouth (about 2 m steps).</summary>
        public readonly List<Vector3> Path = new List<Vector3>();
        /// <summary>Terrain foot of the upper mouth.</summary>
        public Vector3 Entrance { get; private set; }
        /// <summary>Terrain foot of the lower mouth.</summary>
        public Vector3 Exit { get; private set; }
        /// <summary>Horizontal direction into the rock at the upper mouth.</summary>
        public Vector3 EntranceInto { get; private set; }
        /// <summary>Horizontal direction into the rock at the lower mouth.</summary>
        public Vector3 ExitInto { get; private set; }
        /// <summary>Length of the centreline (m).</summary>
        public float Length { get; private set; }
        /// <summary>A wide open pass between two neighbouring caverns instead of a hooked cave.</summary>
        public bool IsBreach { get; private set; }
        private Vector3 entranceAcross, exitAcross;
        private float scaleX = 1f, scaleY = 1f;
        private float HalfWidth => Width * 0.5f * scaleX;
        private float MouthHeight => Height * scaleY;

        /// <summary>Computes every centreline from the prepared grid (called by <see cref="AbyssWorldGenerator.Prepare"/>).</summary>
        public static void PrepareAll()
        {
            All.Clear();
            for (int i = 0; i < AbyssCrater.Passages.Length; i++)
            {
                if (AbyssCrater.Passages[i].Kind == PassageKind.Drop) continue; // the hole above the Garden is part of the terrain
                MawPassage passage = new MawPassage { Index = i }; passage.Prepare(AbyssCrater.Passages[i]); All.Add(passage);
            }
        }

        private static float ColumnTheta(float theta) => AbyssWorldGenerator.ColumnOf(theta) * Mathf.PI * 2f / AbyssCrater.Columns;

        private void Prepare(PassageSpec spec)
        {
            float upperTheta = ColumnTheta(spec.EntranceDeg * Mathf.Deg2Rad), lowerTheta = ColumnTheta(spec.ExitDeg * Mathf.Deg2Rad);
            Entrance = AbyssWorldGenerator.TerraceVertex(AbyssCrater.Bowls[spec.Upper].Floor, upperTheta, 1f);
            Exit = AbyssWorldGenerator.TerraceVertex(AbyssCrater.Bowls[spec.Lower].First, lowerTheta, 1f);
            EntranceInto = AbyssCrater.Direction(upperTheta); ExitInto = AbyssCrater.Direction(lowerTheta);
            entranceAcross = Vector3.Cross(Vector3.up, EntranceInto).normalized; exitAcross = Vector3.Cross(Vector3.up, ExitInto).normalized;
            if (spec.Kind == PassageKind.Breach) { PrepareBreach(); return; }
            Vector3 a0 = Entrance - EntranceInto * Protrude, a1 = Entrance + EntranceInto * LevelIn;
            Vector3 b1 = Exit + ExitInto * 15f, b0 = Exit + ExitInto * 4f, x = Exit - ExitInto * Protrude;
            // the bend grows until the descent fits a comfortable walking grade, and no further: the cave stays short
            float needed = Mathf.Abs(Entrance.y - Exit.y) / Mathf.Tan(MaxGradeDeg * Mathf.Deg2Rad) + LevelIn + Protrude + LevelOut;
            List<Vector3> dense = null; float[] along = null; float total = 0f;
            for (float reach = 22f; reach <= 90f; reach += 3f)
            {
                Vector3 bend = (a1 + b1) * 0.5f + ExitInto * reach;
                Vector3[] control = { a0, a0, a1, bend, b1, b0, x, x };
                dense = new List<Vector3>();
                for (int c = 1; c < control.Length - 2; c++)
                {
                    int samples = Mathf.Max(2, Mathf.CeilToInt(Flat(control[c + 1] - control[c]).magnitude));
                    for (int i = 0; i < samples; i++) dense.Add(CatmullRom(control[c - 1], control[c], control[c + 1], control[c + 2], i / (float)samples));
                }
                dense.Add(x);
                along = new float[dense.Count];
                for (int i = 1; i < dense.Count; i++) along[i] = along[i - 1] + Flat(dense[i] - dense[i - 1]).magnitude;
                total = along[dense.Count - 1];
                if (total >= needed) break;
            }
            float next = 0f;
            for (int i = 0; i < dense.Count; i++)
            {
                if (along[i] < next && i < dense.Count - 1) continue;
                next = along[i] + Step;
                Vector3 p = dense[i];
                float grade = Mathf.InverseLerp(LevelIn + Protrude, total - LevelOut, along[i]);
                p.y = Mathf.Lerp(Entrance.y, Exit.y, Mathf.Lerp(grade, Mathf.SmoothStep(0f, 1f, grade), 0.2f)); // a steady walkable grade between level landings
                Path.Add(p);
            }
            float length = 0f; for (int i = 1; i < Path.Count; i++) length += (Path[i] - Path[i - 1]).magnitude;
            Length = length;
        }

        /// <summary>A straight, wide gap through the thin wall between the jungle and the basin: the floor eases down from one to the other.</summary>
        private void PrepareBreach()
        {
            IsBreach = true; scaleX = 5.4f; scaleY = 3.5f;
            Vector3 from = Entrance - EntranceInto * Protrude * 2f, to = Exit - ExitInto * Protrude * 2f;
            Vector3 across = Vector3.Cross(Vector3.up, Flat(to - from).normalized);
            float run = Flat(to - from).magnitude;
            int count = Mathf.Max(8, Mathf.CeilToInt(run / Step));
            for (int i = 0; i <= count; i++)
            {
                float t = i / (float)count;
                Vector3 p = Vector3.Lerp(from, to, t) + across * (Mathf.Sin(t * Mathf.PI) * 2.5f);
                p.y = Mathf.Lerp(Entrance.y, Exit.y, Mathf.SmoothStep(0f, 1f, t));
                Path.Add(p);
            }
            float length = 0f; for (int i = 1; i < Path.Count; i++) length += (Path[i] - Path[i - 1]).magnitude;
            Length = length;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        /// <summary>Whether a terrain wall facet lies in any mouth (cut so the caves open).</summary>
        public static bool Cuts(Vector3 centre, Vector3 normal)
        {
            if (normal.y > 0.62f) return false;
            for (int i = 0; i < All.Count; i++)
                if (All[i].InMouth(centre, All[i].Entrance, All[i].EntranceInto, All[i].entranceAcross) || All[i].InMouth(centre, All[i].Exit, All[i].ExitInto, All[i].exitAcross)) return true;
            return false;
        }

        private bool InMouth(Vector3 c, Vector3 foot, Vector3 into, Vector3 across)
        {
            Vector3 d = c - foot;
            if (d.y <= -1.5f || d.y >= MouthHeight + 1.2f) return false;
            float side = Vector3.Dot(d, across), depth = Vector3.Dot(d, into);
            return Mathf.Abs(side) < HalfWidth + 1.4f && depth > -3f && depth < (IsBreach ? 16f : 10f);
        }

        /// <summary>Whether a point lies in front of any mouth (keeps props, landmarks and nodes out of the doorways).</summary>
        public static bool NearMouth(Vector3 p, float radius)
        {
            for (int i = 0; i < All.Count; i++)
            {
                float reach = radius + (All[i].HalfWidth - Width * 0.5f);
                if (Near(p, All[i].Entrance - All[i].EntranceInto * 4f, reach) || Near(p, All[i].Exit - All[i].ExitInto * 4f, reach)) return true;
            }
            return false;
        }

        private static bool Near(Vector3 p, Vector3 m, float r) => Mathf.Abs(p.y - m.y) < 12f && new Vector2(p.x - m.x, p.z - m.z).magnitude < r;

        /// <summary>Builds every passage into the band roots.</summary>
        public static void BuildAll(Transform[] bandRoots, Material rock, Material prop, List<ScatterInstance> extra)
        {
            for (int i = 0; i < All.Count; i++) All[i].Build(bandRoots, rock, prop, extra);
        }

        private sealed class Lists
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Color> C = new List<Color>();
            public readonly List<int> T = new List<int>();
        }

        private static Color LayerTint(int layer)
        {
            switch (layer)
            {
                case 2: return new Color(0.8f, 1f, 0.7f);
                case 3: return new Color(1.1f, 0.88f, 0.64f);
                case 4: return new Color(0.74f, 0.78f, 1.15f);
                default: return new Color(0.84f, 0.93f, 1.08f);
            }
        }

        private void Build(Transform[] bandRoots, Material rock, Material prop, List<ScatterInstance> extra)
        {
            int n = Path.Count, m = Section.Length;
            Vector3[] side = new Vector3[n];
            float[] along = new float[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 t = Flat(Path[Mathf.Min(n - 1, i + 1)] - Path[Mathf.Max(0, i - 1)]);
                side[i] = Vector3.Cross(Vector3.up, t.sqrMagnitude > 1e-4f ? t.normalized : EntranceInto).normalized;
                along[i] = i == 0 ? 0f : along[i - 1] + (Path[i] - Path[i - 1]).magnitude;
            }
            Vector3[,] ring = new Vector3[n, m], shell = new Vector3[n, m];
            for (int i = 0; i < n; i++)
            {
                float flareReach = IsBreach ? 12f : 6f, flareAmount = IsBreach ? 0.3f : 0.16f;
                float flare = 1f + flareAmount * (Mathf.InverseLerp(flareReach, 0f, along[i]) + Mathf.InverseLerp(Length - flareReach, Length, along[i])); // the mouths open wider
                for (int k = 0; k < m; k++)
                {
                    Vector2 q = new Vector2(Section[k].x * scaleX, Section[k].y * scaleY), local;
                    float mid = 3.4f * scaleY, craggy = IsBreach ? 2.1f : 1f;
                    if (k > FloorEdges)
                    {
                        float rough = 1f + craggy * 0.1f * AbyssNoise.Perlin(along[i] * 0.13f + Index, k * 0.7f, 3.3f) + craggy * 0.05f * AbyssNoise.Perlin(along[i] * 0.5f, k * 1.3f, 8.1f + Index);
                        local = new Vector2(q.x * rough * flare, mid + (q.y - mid) * rough * flare);
                    }
                    else local = new Vector2(q.x * flare, q.y + 0.05f * AbyssNoise.Perlin(along[i] * 0.4f, k, 1.7f));
                    ring[i, k] = Path[i] + side[i] * local.x + Vector3.up * local.y;
                    Vector2 outward = (local - new Vector2(0f, mid)).normalized;
                    shell[i, k] = ring[i, k] + (side[i] * outward.x + Vector3.up * outward.y) * ShellOffset;
                }
            }
            Dictionary<long, Lists> buckets = new Dictionary<long, Lists>();
            bool flip = Vector3.Cross(ring[1, 2] - ring[0, 1], ring[0, 2] - ring[0, 1]).y < 0f; // inward normals: the first floor facet must face up
            for (int i = 0; i < n - 1; i++)
                for (int e = 0; e < m; e++)
                {
                    int a = e, b = (e + 1) % m;
                    bool floor = e < FloorEdges;
                    Quad(ring[i, a], ring[i, b], ring[i + 1, b], ring[i + 1, a], flip, i, e, floor, along[i], buckets);
                    bool mouth = along[i] < ShellDepth || along[i + 1] > Length - ShellDepth;
                    if (mouth && !floor) // a thick rock lip around both mouths, seen from outside
                    {
                        Quad(shell[i, a], shell[i, b], shell[i + 1, b], shell[i + 1, a], !flip, i, e + 100, false, along[i], buckets);
                        Quad(shell[i, a], shell[i, b], shell[i + 1, b], shell[i + 1, a], flip, i, e + 200, false, along[i], buckets);
                    }
                }
            foreach (int end in new[] { 0, n - 1 })
                for (int e = FloorEdges; e < m; e++)
                {
                    int a = e, b = (e + 1) % m;
                    Quad(ring[end, a], ring[end, b], shell[end, b], shell[end, a], false, end, e + 300, false, along[end], buckets);
                    Quad(ring[end, a], ring[end, b], shell[end, b], shell[end, a], true, end, e + 400, false, along[end], buckets);
                }
            foreach (KeyValuePair<long, Lists> bucket in buckets)
            {
                int segment = (int)(bucket.Key >> 8), band = (int)((bucket.Key >> 1) & 127); bool ground = (bucket.Key & 1) == 1;
                AbyssWorldGenerator.ChunkObject("maw" + Index + "_s" + segment + "_b" + band + (ground ? "_ground" : "_climb"), bandRoots[band], bucket.Value.V, bucket.Value.C, bucket.Value.T,
                    rock, ground ? Constants.GroundLayer : Constants.ClimbableLayer);
            }
            if (IsBreach) { DecorateBreach(bandRoots, side, extra); return; }
            BuildFrame("maw" + Index + "_frame_top", 0, EntranceInto, bandRoots, ring, prop);
            BuildFrame("maw" + Index + "_frame_low", n - 1, ExitInto, bandRoots, ring, prop);
            Decorate(bandRoots, side, along, extra);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool flip, int i, int e, bool floor, float along, Dictionary<long, Lists> buckets)
        {
            Tri(a, flip ? b : c, flip ? c : b, i, e, 0, floor, along, buckets);
            Tri(a, flip ? c : d, flip ? d : c, i, e, 1, floor, along, buckets);
        }

        private void Tri(Vector3 a, Vector3 b, Vector3 c, int i, int e, int half, bool floor, float along, Dictionary<long, Lists> buckets)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-6f) return;
            normal.Normalize();
            Vector3 centre = (a + b + c) / 3f;
            int band = AbyssWorldGenerator.BandOf(centre.y);
            bool ground = normal.y > 0.62f;
            long key = ((long)Mathf.FloorToInt(along / ChunkLength) << 8) | ((long)band << 1) | (ground ? 1L : 0L); // short chunks: lights and culling stay local
            if (!buckets.TryGetValue(key, out Lists lists)) buckets[key] = lists = new Lists();
            Color tint = Color.Lerp(LayerTint(Index + 1), LayerTint(Index + 2), Mathf.SmoothStep(0f, 1f, along / Length)); // the rock changes on the way down
            float facet = 0.84f + 0.24f * AbyssNoise.Hash(i * 31 + half + Index * 97, e * 7 + 3, 11);
            float shade = (floor ? 1f : 0.86f) * Mathf.Lerp(1.1f, 0.82f, Mathf.InverseLerp(1.5f, 16f, Mathf.Min(along, Length - along)));
            Color color = tint * facet * shade;
            color.a = 0f; // no snow or moss cover inside the rock
            int start = lists.V.Count;
            lists.V.Add(a); lists.V.Add(b); lists.V.Add(c);
            lists.C.Add(color); lists.C.Add(color); lists.C.Add(color);
            lists.T.Add(start); lists.T.Add(start + 1); lists.T.Add(start + 2);
        }

        /// <summary>The mouth: jagged rocks around the arch with fangs on the lintel, in the materials of the layer it opens into.</summary>
        private void BuildFrame(string id, int end, Vector3 into, Transform[] bandRoots, Vector3[,] ring, Material prop)
        {
            int m = Section.Length, layer = AbyssCrater.LayerAt(Path[end].y);
            MeshKit k = new MeshKit(id.Length * 97 + end + Index * 13);
            Vector3 mouth = Path[end];
            Color body, cover, fang, tip;
            switch (layer)
            {
                case 2: body = new Color(0.085f, 0.09f, 0.06f, 0f); cover = new Color(0.16f, 0.3f, 0.12f, 0f); fang = new Color(0.4f, 0.38f, 0.28f, 0f); tip = new Color(0.62f, 0.6f, 0.44f, 0f); break;
                case 3: body = new Color(0.2f, 0.12f, 0.07f, 0f); cover = new Color(0.62f, 0.44f, 0.24f, 0f); fang = new Color(0.78f, 0.7f, 0.54f, 0f); tip = new Color(0.95f, 0.9f, 0.76f, 0f); break;
                case 4: body = new Color(0.07f, 0.06f, 0.14f, 0f); cover = new Color(0.16f, 0.3f, 0.42f, 0f); fang = new Color(0.34f, 0.8f, 0.98f, 0.5f); tip = new Color(0.86f, 0.62f, 1f, 0.7f); break;
                default: body = new Color(0.085f, 0.095f, 0.125f, 0f); cover = new Color(0.72f, 0.78f, 0.86f, 0f); fang = new Color(0.62f, 0.84f, 0.97f, 0.22f); tip = new Color(0.86f, 0.96f, 1f, 0.34f); break;
            }
            for (int s = FloorEdges; s <= m; s++)
            {
                Vector3 p = ring[end, s % m];
                Vector3 radial = p - mouth; radial.y -= 3.4f; radial.Normalize();
                float size = k.Rand(1.05f, 1.7f);
                k.Rock(p + radial * (size * 0.95f) + into * k.Rand(0.4f, 1.3f), new Vector3(size * k.Rand(1f, 1.4f), size * k.Rand(0.9f, 1.25f), size * 0.9f), body * k.Rand(0.85f, 1.15f), cover, 0.35f, 0.3f);
            }
            for (int s = 7; s <= 11; s++) // fangs along the lintel, short enough to frame the opening instead of closing it
                for (int f = 0; f < 2; f++)
                {
                    Vector3 p = Vector3.Lerp(ring[end, s], ring[end, s + 1], k.Rand(0f, 1f)) - into * k.Rand(0.1f, 0.7f);
                    k.Tube(p + Vector3.up * 0.4f, p - Vector3.up * k.Rand(0.5f, 1.5f), k.Rand(0.18f, 0.32f), 0f, 5, fang, tip, 0f, 0f, 0f, true, false);
                }
            Mesh mesh = AbyssWorldGenerator.SaveMesh(k.Build(id), AbyssWorldGenerator.MeshFolder + id + ".asset");
            GameObject go = new GameObject(id, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(bandRoots[AbyssWorldGenerator.BandOf(mouth.y)], false); go.layer = Constants.ClimbableLayer; go.isStatic = true;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = prop;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>The jungle thins out into the sand across the pass: ferns and moss on one side, dunes, dry scrub and the first
        /// broken columns on the other, with the warm light of the basin spilling through.</summary>
        private void DecorateBreach(Transform[] bandRoots, Vector3[] side, List<ScatterInstance> extra)
        {
            Physics.SyncTransforms();
            int n = Path.Count;
            System.Random random = new System.Random(808);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int c = 0; c < 70; c++)
            {
                float t = R(0f, 1f), off = R(-0.8f, 0.8f) * HalfWidth;
                int i = Mathf.Clamp(Mathf.RoundToInt(t * (n - 1)), 0, n - 1);
                if (Mathf.Abs(off) < HalfWidth * 0.3f) continue; // the way through stays open
                Vector3 p = Ground(Path[i] + side[i] * off);
                string proto = t < 0.42f ? (c % 3 == 0 ? "fern" : c % 3 == 1 ? "broadleaf" : "moss_mound") : t < 0.62f ? "dry_shrub" : (c % 4 == 0 ? "sand_boulder" : "dry_shrub");
                extra.Add(new ScatterInstance { Proto = proto, Position = p, Rotation = Quaternion.Euler(0f, R(0f, 360f), 0f), Scale = R(0.8f, 1.5f), Class = proto == "moss_mound" || proto == "sand_boulder" ? 0 : 1 });
            }
            for (int c = -2; c <= 2; c++) // sand has blown through and piled up on the basin side
            {
                if (c == 0) continue;
                Vector3 p = Ground(Exit - ExitInto * R(2f, 11f) + exitAcross * (c * HalfWidth * 0.42f));
                extra.Add(new ScatterInstance { Proto = "dune_mound", Position = p, Rotation = Quaternion.Euler(0f, R(0f, 360f), 0f), Scale = R(0.9f, 1.6f), Class = 1 });
            }
            foreach (int s in new[] { -1, 1 }) // the gateway of a lost road: the ruins begin right here
                extra.Add(new ScatterInstance { Proto = "ruin_column_broken", Position = Ground(Exit - ExitInto * 17f + exitAcross * (s * HalfWidth * 0.72f)), Rotation = Quaternion.Euler(0f, R(0f, 360f), 0f), Scale = 1.5f, Class = 0 });
            AddLight(bandRoots, "PassJungleGlow", Path[Mathf.Min(3, n - 1)] + Vector3.up * 9f, new Color(0.62f, 0.95f, 0.66f), 42f, 9f);
            AddLight(bandRoots, "PassMidGlow", Path[n / 2] + Vector3.up * 11f, new Color(1f, 0.86f, 0.62f), 44f, 12f);
            AddLight(bandRoots, "PassBasinGlow", Path[Mathf.Max(0, n - 4)] + Vector3.up * 9f, new Color(1f, 0.74f, 0.42f), 46f, 16f);
        }

        private void Decorate(Transform[] bandRoots, Vector3[] side, float[] along, List<ScatterInstance> extra)
        {
            int n = Path.Count;
            Physics.SyncTransforms();
            // lanterns outside both mouths and just inside them, so the way in is visibly lit from the floor
            foreach ((Vector3 foot, Vector3 into, Vector3 across) in new[] { (Entrance, EntranceInto, entranceAcross), (Exit, ExitInto, exitAcross) })
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 p = Ground(foot - into * 4.5f + across * (s * 6.4f));
                    extra.Add(new ScatterInstance { Proto = "lantern_post", Position = p, Rotation = Quaternion.LookRotation(-into), Scale = 1f, Class = 0 });
                    AddLight(bandRoots, "MawLantern", p + Vector3.up * 2.4f, new Color(1f, 0.78f, 0.5f), 13f, 7f);
                }
            foreach (int i in new[] { 3, 6, n - 4, n - 7 })
            {
                if (i < 0 || i >= n) continue;
                float s = i % 2 == 0 ? 1f : -1f;
                Vector3 wall = Path[i] + side[i] * (s * 3.4f);
                extra.Add(new ScatterInstance { Proto = "lantern_post", Position = wall, Rotation = Quaternion.LookRotation(-side[i] * s), Scale = 0.9f, Class = 1 });
                AddLight(bandRoots, "MawInnerLantern", wall + Vector3.up * 2.4f - side[i] * (s * 0.6f), new Color(1f, 0.74f, 0.44f), 18f, 16f);
            }
            // a strong warm light deep inside each end: seen from outside, the cave clearly goes on
            foreach (int i in new[] { Mathf.Min(n - 1, 9), Mathf.Max(0, n - 10) })
                AddLight(bandRoots, "MawDepthLight", Path[i] + Vector3.up * 3.2f, new Color(1f, 0.76f, 0.48f), 26f, 30f);
            // glow crystals and fungi carry the light along the bend
            int count = 0;
            for (float d = 16f; d < Length - 14f; d += LightSpacing, count++)
            {
                int i = 0; while (i < n - 1 && along[i] < d) i++;
                float s = count % 2 == 0 ? 1f : -1f;
                int layer = AbyssCrater.LayerAt(Path[i].y);
                string proto = layer == 4 ? "crystal_small" : layer == 3 ? "obsidian_shard" : layer == 2 ? "mushroom_glow" : "ice_cluster";
                Color tone = layer == 4 ? new Color(0.5f, 0.75f, 1f) : layer == 3 ? new Color(1f, 0.66f, 0.36f) : layer == 2 ? new Color(0.55f, 1f, 0.72f) : new Color(0.6f, 0.86f, 1f);
                Vector3 wall = Path[i] + side[i] * (s * 3.3f);
                extra.Add(new ScatterInstance { Proto = proto, Position = wall + Vector3.up * 0.02f, Rotation = Quaternion.Euler(0f, d * 37f, 0f), Scale = 1.4f, Class = 1 });
                AddLight(bandRoots, "MawGlow", wall + Vector3.up * 1.6f - side[i] * (s * 0.8f), tone, 18f, 14f);
            }
            // pioneers' cairns across the upper floor point toward the cave without giving it away from afar
            for (int c = 1; c <= 3; c++)
            {
                Vector3 p = Ground(Entrance - EntranceInto * (32f + c * 40f) + entranceAcross * (c % 2 == 0 ? 7f : -6f));
                extra.Add(new ScatterInstance { Proto = "trail_marker", Position = p, Rotation = Quaternion.Euler(0f, c * 71f, 0f), Scale = 1.25f, Class = 1 });
            }
        }

        private static Vector3 Ground(Vector3 p)
        {
            int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer);
            return Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out RaycastHit hit, 14f, mask, QueryTriggerInteraction.Ignore) ? hit.point - Vector3.up * 0.05f : p;
        }

        private static void AddLight(Transform[] bandRoots, string name, Vector3 position, Color color, float range, float intensity)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(bandRoots[AbyssWorldGenerator.BandOf(position.y)], false);
            go.transform.position = position; go.isStatic = true;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point; light.color = color; light.range = range; light.intensity = intensity; light.shadows = LightShadows.None;
        }
    }
}
