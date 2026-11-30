using System;
using System.Collections.Generic;
using System.IO;
using Abyss.Core;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Abyss.EditorTools.World
{
    /// <summary>One scattered prop instance.</summary>
    public struct ScatterInstance
    {
        public string Proto;
        public Vector3 Position;
        public Quaternion Rotation;
        public float Scale;
        /// <summary>0 big (trees, boulders), 1 small (shrubs, ferns), 2 hanging (roots, vines, icicles).</summary>
        public int Class;
    }

    /// <summary>A triangle of generated terrain kept for scattering.</summary>
    public struct TerrainTri
    {
        public Vector3 A, B, C, Normal;
        public float Area;
        public int Layer;
        public bool Plateau;
    }

    /// <summary>Builds the Frostpine abyss (layers 0-2) as streamed low-poly chunks from a profile grid: every column runs
    /// through the same fixed rows per cliff, terrace and ceiling, so terrace lips and cliff feet stay crisp. The grid holds
    /// two separate bowls (the gorge down to its closed floor, then the jungle cavern from its ceiling to the throat) with
    /// no triangles between them; the Frost Maw cave is the only link. Chunks are split into walkable Ground and Climbable meshes and bucketed into 100 m
    /// bands; also builds the forested rim plateau, pioneer ledges, falls, lakes, light shafts, a far proxy and the
    /// scattered vegetation grouped into proximity cells. Deterministic, rebuilt in place.</summary>
    public static class AbyssWorldGenerator
    {
        public const string MeshFolder = Constants.ProjectRoot + "/Models/WorldV2/Terrain/";
        public const float BandHeight = 100f;
        public const int BandCount = 31;
        public const int SectorColumns = 30;
        public const float CellSize = 64f;
        private static readonly float[] PlateauRings = { 0f, 3f, 7f, 12f, 18f, 26f, 36f, 48f, 62f, 80f, 102f, 130f, 165f, 210f, 265f, 330f, 405f, 490f, 580f, 690f, 820f };
        private static Vector3[,] grid;
        private static Vector3[,] gridNormal;
        private static float[,] cavity;
        private static int[] segmentStart;
        private static int rows;
        private static bool[] breakAfter;     // no triangles between this row and the next: two separate layers
        private static int[] rowFirst, rowLast;
        private static Vector3[] rowAxis;
        private static int[] rowBowl;
        /// <summary>Triangles of every generated chunk (scatter input).</summary>
        public static readonly List<TerrainTri> Tris = new List<TerrainTri>(400000);
        /// <summary>Flipped triangle count of the last build (should stay 0).</summary>
        public static int FlippedTriangles;
        /// <summary>Flipped triangles per bowl of the last build.</summary>
        public static readonly int[] FlippedByBowl = new int[6];

        // ----------------------------------------------------------------------------------------------- grid
        /// <summary>Samples the whole profile grid once (call after the builder registered flat gameplay pads).</summary>
        public static void Prepare()
        {
            Tris.Clear(); FlippedTriangles = 0; Array.Clear(FlippedByBowl, 0, FlippedByBowl.Length);
            int[] segRows = AbyssCrater.SegmentRows;
            int segs = segRows.Length;
            segmentStart = new int[segs + 1];
            rows = AbyssCrater.TotalRows;
            breakAfter = new bool[rows]; rowFirst = new int[rows]; rowLast = new int[rows]; rowAxis = new Vector3[rows]; rowBowl = new int[rows];
            int[] closing = new int[segs];
            int row = 0;
            for (int s = 0; s < segs; s++)
            {
                segmentStart[s] = row;
                int bowlOfSegment = AbyssCrater.BowlOfSegment(s);
                Vector3 axis = AbyssCrater.Bowls[bowlOfSegment].Center;
                for (int i = 0; i < segRows[s]; i++) { rowAxis[row + i] = axis; rowBowl[row + i] = bowlOfSegment; }
                row += segRows[s]; closing[s] = -1;
                if (AbyssCrater.ClosesBowl(s)) { closing[s] = row; rowAxis[row] = axis; rowBowl[row] = bowlOfSegment; breakAfter[row] = true; row++; } // the floor's centre, or the hole's lip, closes this layer
            }
            segmentStart[segs] = row; rowAxis[row] = AbyssCrater.Bowls[AbyssCrater.Bowls.Length - 1].Center; rowBowl[row] = AbyssCrater.Bowls.Length - 1;
            if (row != rows - 1) throw new InvalidOperationException("Abyss grid rows mismatch: " + row + " vs " + (rows - 1));
            for (int i = 0, first = 0; i < rows; i++) { rowFirst[i] = first; if (breakAfter[i]) first = i + 1; }
            for (int i = rows - 1, last = rows - 1; i >= 0; i--) { if (breakAfter[i]) last = i; rowLast[i] = last; }
            int cols = AbyssCrater.Columns;
            grid = new Vector3[rows, cols];
            Vector2[] a = new Vector2[segs], b = new Vector2[segs];
            for (int j = 0; j < cols; j++)
            {
                float theta = j * Mathf.PI * 2f / cols;
                Vector3 dir = AbyssCrater.Direction(theta);
                AbyssCrater.Segments(theta, a, b);
                for (int s = 0; s < segs; s++)
                {
                    SegmentKind kind = AbyssCrater.KindOf(s);
                    int m = segRows[s];
                    Vector3 axis = rowAxis[segmentStart[s]];
                    float rough = kind == SegmentKind.Cliff ? 1f - 0.94f * AbyssCrater.Ramp(AbyssCrater.IndexOf(s), theta) : 1f; // ramps stay smooth underfoot
                    for (int i = 0; i < m; i++)
                    {
                        float t = i / (float)m;
                        float r = Mathf.Lerp(a[s].x, b[s].x, t), y = Mathf.Lerp(a[s].y, b[s].y, t);
                        if (kind == SegmentKind.Terrace && AbyssCrater.IsPlain(rowBowl[segmentStart[s]]) && AbyssCrater.IsFloor(AbyssCrater.IndexOf(s))) y = AbyssCrater.PlainProfile(rowBowl[segmentStart[s]], t, a[s].y, b[s].y);
                        Vector3 p = axis + dir * r + Vector3.up * y;
                        if (kind == SegmentKind.Cliff && i > 0)
                        {
                            // vertical ridges and gullies
                            float width = Mathf.Abs(a[s].x - b[s].x);
                            float amp = Mathf.Min(3.2f, 0.35f * width + 1.2f) * Mathf.Sin(t * Mathf.PI) * rough;
                            float ridge = AbyssNoise.Ridged(new Vector3(dir.x * 60f, y * 0.012f, dir.z * 60f), 3) - 0.5f;
                            float fine = AbyssNoise.Fbm(new Vector3(dir.x * 150f, y * 0.08f, dir.z * 150f), 2);
                            r += (ridge * 2.2f + fine * 0.8f) * amp;
                            p = axis + dir * r + Vector3.up * y;
                        }
                        else if (kind == SegmentKind.Terrace && i > 0)
                        {
                            float fade = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 0.6f);
                            p.y += AbyssCrater.TerraceRelief(p, AbyssCrater.IndexOf(s), fade);
                        }
                        else if (kind == SegmentKind.Ceiling && i > 0)
                        {
                            // the cavern roof hangs in ribs and stalactite knots, flush with the wall at its edge
                            float hang = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 0.5f); // zero at the dome centre and at the wall
                            hang *= AbyssCrater.DropRimFade(rowBowl[segmentStart[s]], p); // the roof lies flush around a sinkhole
                            float ribs = AbyssNoise.Ridged(new Vector3(p.x * 0.012f, 3.1f + y * 0.01f, p.z * 0.012f), 3);
                            float knots = Mathf.Max(0f, AbyssNoise.Fbm(new Vector3(p.x * 0.05f, 7.3f, p.z * 0.05f), 2));
                            p.y -= (ribs * 6f + knots * 5f) * hang;
                        }
                        grid[segmentStart[s] + i, j] = p;
                    }
                    if (closing[s] >= 0 && kind == SegmentKind.Throat) grid[closing[s], j] = axis + dir * b[s].x + Vector3.up * b[s].y;
                    else if (closing[s] >= 0)
                    {
                        Vector3 centre = axis + Vector3.up * b[s].y;
                        centre.y += AbyssCrater.TerraceRelief(centre, AbyssCrater.IndexOf(s), 0f); // the central lake levels it
                        grid[closing[s], j] = centre;
                    }
                }
                grid[rows - 1, j] = rowAxis[rows - 1] + Vector3.up * AbyssCrater.BottomY; // a shallow bowl closes the pit under the altar
            }
            gridNormal = new Vector3[rows, cols];
            cavity = new float[rows, cols];
            for (int i = 0; i < rows; i++)
            {
                int lo = rowFirst[i], hi = rowLast[i]; // never across two layers
                for (int j = 0; j < cols; j++)
                {
                    Vector3 dTheta = Grid(i, j + 1) - Grid(i, j - 1);
                    Vector3 dDown = Grid(Mathf.Min(hi, i + 1), j) - Grid(Mathf.Max(lo, i - 1), j);
                    Vector3 n = Vector3.Cross(dTheta, dDown);
                    gridNormal[i, j] = n.sqrMagnitude > 1e-8f ? n.normalized : (breakAfter[i] ? Vector3.up : Vector3.down);
                    Vector3 mean = (Grid(Mathf.Max(lo, i - 1), j) + Grid(Mathf.Min(hi, i + 1), j) + Grid(i, j - 1) + Grid(i, j + 1)) * 0.25f;
                    cavity[i, j] = Vector3.Dot(mean - Grid(i, j), gridNormal[i, j]); // > 0: recessed crack
                }
            }
            MawPassage.PrepareAll(); // the caves between layers need the exact grid (mouth positions)
            CaveNetwork.PrepareAll();
        }

        /// <summary>Steepness of a terrace: the share of its facets above a slope, and the steepest one (deg).</summary>
        public static Vector2 SlopeStats(int k, float limitDeg)
        {
            int s = AbyssCrater.TerraceSegment(k), first = segmentStart[s], m = AbyssCrater.SegmentRows[s];
            int over = 0, total = 0; float steepest = 0f;
            for (int i = first + 2; i < first + m - 2; i++)
                for (int j = 0; j < AbyssCrater.Columns; j += 2)
                {
                    Vector3 n = Vector3.Cross(Grid(i, j + 1) - Grid(i, j), Grid(i + 1, j) - Grid(i, j));
                    if (n.sqrMagnitude < 1e-6f) continue;
                    float deg = Mathf.Acos(Mathf.Clamp01(Mathf.Abs(n.normalized.y))) * Mathf.Rad2Deg;
                    steepest = Mathf.Max(steepest, deg); total++;
                    if (deg > limitDeg) over++;
                }
            return new Vector2(total > 0 ? over / (float)total : 0f, steepest);
        }

        /// <summary>Total grid rows.</summary>
        public static int Rows => rows;

        /// <summary>Grid vertex (row 0 = rim, last row = throat).</summary>
        public static Vector3 Grid(int row, int col) => grid[Mathf.Clamp(row, 0, rows - 1), Col(col)];

        /// <summary>First row of a profile segment (see <see cref="AbyssCrater.CliffSegment"/> / TerraceSegment).</summary>
        public static int SegmentStart(int segment) => segmentStart[segment];

        /// <summary>Column nearest to an angle.</summary>
        public static int ColumnOf(float theta) => Col(Mathf.RoundToInt(AbyssCrater.Wrap(theta) / (Mathf.PI * 2f) * AbyssCrater.Columns));

        /// <summary>Exact terrain vertex on terrace k (fraction 0 = lip toward the pit, 1 = foot of the cliff above).</summary>
        public static Vector3 TerraceVertex(int k, float theta, float fraction)
        {
            int s = AbyssCrater.TerraceSegment(k), m = AbyssCrater.SegmentRows[s];
            int row = segmentStart[s] + Mathf.Clamp(Mathf.RoundToInt((1f - fraction) * m), 0, m);
            return Grid(row, ColumnOf(theta));
        }

        private static int Col(int j) => ((j % AbyssCrater.Columns) + AbyssCrater.Columns) % AbyssCrater.Columns;

        /// <summary>Saves or replaces a mesh asset at a stable path.</summary>
        public static Mesh SaveMesh(Mesh mesh, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            existing.Clear(); EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); EditorUtility.SetDirty(existing);
            return existing;
        }

        // ----------------------------------------------------------------------------------------------- colouring
        private static Color WallColor(Vector3 p, Vector3 normal, int layer)
        {
            float n = AbyssNoise.Fbm(p * 0.05f, 2);
            Color c = Color.white * (0.92f + 0.14f * n);
            if (layer == 1)
            {
                float ice = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.5f, AbyssNoise.Perlin(p.x * 0.03f, p.y * 0.015f, p.z * 0.03f)));
                c = Color.Lerp(c, new Color(0.86f, 0.96f, 1.1f), ice * 0.3f);
            }
            else if (layer == 2)
            {
                float moss = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.0f, 0.45f, AbyssNoise.Perlin(p.x * 0.04f, p.y * 0.02f, p.z * 0.04f)));
                float streak = Mathf.Abs(AbyssNoise.Perlin(p.x * 0.2f, p.y * 0.01f, p.z * 0.2f));
                c = Color.Lerp(c, new Color(0.76f, 1.0f, 0.7f), moss * 0.35f) * (0.88f + streak * 0.24f);
            }
            else if (layer == 3)
            {
                float band = 0.5f + 0.5f * Mathf.Sin(p.y * 0.42f + AbyssNoise.Perlin(p.x * 0.012f, 3f, p.z * 0.012f) * 3.4f); // wind-cut sandstone strata
                c = Color.Lerp(c * new Color(1.02f, 0.92f, 0.82f), c * new Color(1.16f, 0.94f, 0.7f), band);
            }
            else if (layer == 4)
            {
                float vein = Mathf.Abs(AbyssNoise.Perlin(p.x * 0.045f, p.y * 0.03f, p.z * 0.045f));
                c = Color.Lerp(c * new Color(1.5f, 1.2f, 2f), c, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.09f, vein))); // glowing mineral veins
            }
            else if (layer == 5)
            {
                float bloom = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.2f, 0.45f, AbyssNoise.Perlin(p.x * 0.012f, p.y * 0.01f, p.z * 0.012f)));
                c = Color.Lerp(c * new Color(0.98f, 1.04f, 0.94f), c * new Color(1.1f, 0.98f, 1.08f), bloom); // drifts of pale blossom across the meadow
            }
            else if (layer == 6)
            {
                // black, faintly bruised stone (the glowing veins are drawn by the terrain shader); the raised veins read darker
                float bruise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.3f, 0.4f, AbyssNoise.Perlin(p.x * 0.02f, p.y * 0.015f, p.z * 0.02f)));
                c = Color.Lerp(c * new Color(0.58f, 0.52f, 0.62f), c * new Color(0.72f, 0.5f, 0.62f), bruise) * (1f - (normal.y > 0.62f ? AbyssCrater.VeinMask(p) * 0.35f : 0f));
            }
            c.a = normal.y < -0.15f ? 0f : 1f; // no top cover under overhangs
            return c;
        }

        private static Color Shade(Color c, float facet, float cav)
        {
            float occlusion = 1f - Mathf.Clamp01(cav * 0.3f) * 0.45f + Mathf.Clamp01(-cav * 0.2f) * 0.08f; // cracks dark, ridges a touch lighter
            return new Color(c.r * facet * occlusion, c.g * facet * occlusion, c.b * facet * occlusion, c.a);
        }

        // ----------------------------------------------------------------------------------------------- terrain chunks
        private sealed class ChunkLists
        {
            public readonly List<Vector3> GV = new List<Vector3>(), CV = new List<Vector3>();
            public readonly List<Color> GC = new List<Color>(), CC = new List<Color>();
            public readonly List<int> GT = new List<int>(), CT = new List<int>();
            public readonly List<Vector3> GN = new List<Vector3>(), CN = new List<Vector3>(); // smooth grid normals: grass and snow roll softly in the shader
        }

        /// <summary>Builds every terrain chunk into the band root that holds its height; returns the chunk count.</summary>
        public static int BuildTerrain(Transform[] bandRoots, Material[] bandMaterials)
        {
            int made = 0;
            for (int sector = 0; sector < AbyssCrater.Columns / SectorColumns; sector++)
            {
                ChunkLists[] bands = new ChunkLists[BandCount];
                for (int b = 0; b < BandCount; b++) bands[b] = new ChunkLists();
                int c0 = sector * SectorColumns, c1 = c0 + SectorColumns;
                for (int i = 0; i < rows - 1; i++)
                {
                    if (breakAfter[i]) continue; // a layer's floor and the next layer's roof never connect
                    for (int j = c0; j < c1; j++)
                    {
                        AddTri(i, j, i, j + 1, i + 1, j, bands);
                        AddTri(i, j + 1, i + 1, j + 1, i + 1, j, bands);
                    }
                }
                for (int b = 0; b < BandCount; b++)
                {
                    string id = "abyss_b" + b + "_s" + sector;
                    if (bands[b].GT.Count > 0) { ChunkObject(id + "_ground", bandRoots[b], bands[b].GV, bands[b].GC, bands[b].GT, bandMaterials[b], Constants.GroundLayer, bands[b].GN); made++; }
                    if (bands[b].CT.Count > 0) { ChunkObject(id + "_climb", bandRoots[b], bands[b].CV, bands[b].CC, bands[b].CT, bandMaterials[b], Constants.ClimbableLayer, bands[b].CN); made++; }
                }
            }
            return made;
        }

        private static void AddTri(int ia, int ja, int ib, int jb, int ic, int jc, ChunkLists[] bands)
        {
            Vector3 a = Grid(ia, ja), b = Grid(ib, jb), c = Grid(ic, jc);
            Vector3 normal = Vector3.Cross(b - a, c - a);
            float area = normal.magnitude * 0.5f;
            if (area < 0.02f) return; // collapsed rows at the floor centre / ceiling centre
            normal /= area * 2f;
            Vector3 centre = (a + b + c) / 3f;
            if (MawPassage.Cuts(centre, normal) || CaveNetwork.CutsFacet(a, b, c, normal)) return; // the Frost Maw mouths and the cave systems open in these walls
            int bowlOfTri = rowBowl[Mathf.Clamp(ia, 0, rows - 1)];
            if (AbyssCrater.InDropHole(bowlOfTri, centre) || AbyssCrater.InDropHole(bowlOfTri, a) || AbyssCrater.InDropHole(bowlOfTri, b) || AbyssCrater.InDropHole(bowlOfTri, c)) return; // the hole of the Prism Caverns: no facet pokes into it
            Vector3 outward = centre - rowAxis[Mathf.Clamp(ia, 0, rows - 1)]; outward.y = 0f;
            if (normal.y < 0.3f && normal.y > -0.5f && Vector3.Dot(normal, outward) > 0f) { FlippedTriangles++; FlippedByBowl[rowBowl[Mathf.Clamp(ia, 0, rows - 1)]]++; } // walls must face the axis
            int layer = AbyssCrater.LayerOfBowl(bowlOfTri, centre.y);
            bool ground = normal.y > 0.62f;
            ChunkLists lists = bands[AbyssCrater.BandOfBowl(bowlOfTri, centre.y, (int)BandHeight, BandCount)];
            List<Vector3> v = ground ? lists.GV : lists.CV; List<Color> col = ground ? lists.GC : lists.CC; List<int> t = ground ? lists.GT : lists.CT;
            List<Vector3> nl = ground ? lists.GN : lists.CN;
            int start = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            nl.Add(SmoothNormal(ia, ja, normal)); nl.Add(SmoothNormal(ib, jb, normal)); nl.Add(SmoothNormal(ic, jc, normal));
            float facet = 0.86f + 0.26f * AbyssNoise.Hash(ia * 7 + ja * 131, ib * 13 + jb, ic * 3 + jc); // per-facet tone: classic low-poly read
            col.Add(Shade(WallColor(a, gridNormal[Mathf.Clamp(ia, 0, rows - 1), Col(ja)], layer), facet, cavity[Mathf.Clamp(ia, 0, rows - 1), Col(ja)]));
            col.Add(Shade(WallColor(b, gridNormal[Mathf.Clamp(ib, 0, rows - 1), Col(jb)], layer), facet, cavity[Mathf.Clamp(ib, 0, rows - 1), Col(jb)]));
            col.Add(Shade(WallColor(c, gridNormal[Mathf.Clamp(ic, 0, rows - 1), Col(jc)], layer), facet, cavity[Mathf.Clamp(ic, 0, rows - 1), Col(jc)]));
            t.Add(start); t.Add(start + 1); t.Add(start + 2);
            Tris.Add(new TerrainTri { A = a, B = b, C = c, Normal = normal, Area = area, Layer = layer, Plateau = false });
        }

        /// <summary>The grid's smooth normal at a vertex, turned to the facet's side (never more than 75 degrees off it).</summary>
        private static Vector3 SmoothNormal(int i, int j, Vector3 facet)
        {
            Vector3 n = gridNormal[Mathf.Clamp(i, 0, rows - 1), Col(j)];
            if (Vector3.Dot(n, facet) < 0f) n = -n;
            return Vector3.Dot(n, facet) < 0.26f ? facet : n;
        }

        /// <summary>How deep a point lies inside the rock of a bowl's benches (m, negative in the open): the smaller of its depth
        /// under the ground at its radius and its distance behind the wall at its height, read from the terrain grid.</summary>
        public static float DepthInRock(int bowl, Vector3 p)
        {
            BowlSpec spec = AbyssCrater.Bowls[bowl];
            int first = Mathf.Min(segmentStart[AbyssCrater.CliffSegment(spec.First)], segmentStart[AbyssCrater.TerraceSegment(spec.First)]);
            int last = Mathf.Max(segmentStart[AbyssCrater.CliffSegment(spec.Floor) + 1], segmentStart[AbyssCrater.TerraceSegment(spec.Floor) + 1]) - 1;
            int j = ColumnOf(AbyssCrater.ThetaIn(bowl, p));
            float r = AbyssCrater.RadiusIn(bowl, p), ground = float.NaN, face = float.NaN;
            for (int i = Mathf.Max(0, first); i < Mathf.Min(rows - 1, last); i++)
            {
                Vector3 a = grid[i, j], b = grid[i + 1, j];
                float ra = AbyssCrater.RadiusIn(bowl, a), rb = AbyssCrater.RadiusIn(bowl, b);
                if (float.IsNaN(ground) && (r - ra) * (r - rb) <= 0f && Mathf.Abs(ra - rb) > 1e-3f) ground = Mathf.Lerp(a.y, b.y, (r - ra) / (rb - ra));
                if (float.IsNaN(face) && (p.y - a.y) * (p.y - b.y) <= 0f && Mathf.Abs(a.y - b.y) > 1e-3f) face = Mathf.Lerp(ra, rb, (p.y - a.y) / (b.y - a.y));
            }
            float down = float.IsNaN(ground) ? 0f : ground - p.y, back = float.IsNaN(face) ? 0f : r - face;
            return Mathf.Min(down, back);
        }

        /// <summary>Saves a vertex-coloured chunk mesh and creates its renderer + collider object on a physics layer.</summary>
        public static GameObject ChunkObject(string id, Transform parent, List<Vector3> v, List<Color> c, List<int> t, Material material, int layer, List<Vector3> normals = null)
        {
            Mesh mesh = new Mesh { name = id };
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(t, 0);
            if (normals != null && normals.Count == v.Count) mesh.SetNormals(normals); else mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, MeshFolder + id + ".asset");
            GameObject go = new GameObject(id, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            go.transform.SetParent(parent, false); go.layer = layer; go.isStatic = true;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshCollider>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        // ----------------------------------------------------------------------------------------------- plateau
        /// <summary>Rim plateau: polar rings starting exactly on the grid's rim row (seamless), forest hills, village flat.</summary>
        public static void BuildPlateau(Transform parent, Material material, Func<Vector3, float> pathMask)
        {
            int ringCount = PlateauRings.Length, cols = AbyssCrater.Columns;
            Vector3[,] ring = new Vector3[ringCount, cols];
            for (int j = 0; j < cols; j++)
            {
                float theta = j * Mathf.PI * 2f / cols;
                Vector3 dir = AbyssCrater.Direction(theta);
                float rim = AbyssCrater.RadiusOf(Grid(0, j));
                for (int k = 0; k < ringCount; k++)
                {
                    float d = PlateauRings[k] * (1f + 0.15f * AbyssNoise.Perlin(theta * 3f, k * 0.3f, 1.1f) * Mathf.InverseLerp(2f, 6f, k));
                    Vector3 p = dir * (rim + d);
                    p.y = k == 0 ? 0f : AbyssCrater.PlateauHeight(p.x, p.z, d);
                    ring[k, j] = p;
                }
            }
            int[] groups = { 0, 7, 12, 16, ringCount - 1 };
            for (int g = 0; g < groups.Length - 1; g++)
                for (int sector = 0; sector < cols / SectorColumns; sector++)
                {
                    ChunkLists lists = new ChunkLists();
                    for (int k = groups[g]; k < groups[g + 1]; k++)
                        for (int j = sector * SectorColumns; j < (sector + 1) * SectorColumns; j++)
                        {
                            Vector3 a = ring[k, j % cols], b = ring[k + 1, j % cols], c = ring[k, (j + 1) % cols], d = ring[k + 1, (j + 1) % cols];
                            PlateauTri(a, b, c, lists, pathMask);
                            PlateauTri(c, b, d, lists, pathMask);
                        }
                    string id = "plateau_g" + g + "_s" + sector;
                    if (lists.GT.Count > 0) ChunkObject(id + "_ground", parent, lists.GV, lists.GC, lists.GT, material, Constants.GroundLayer);
                    if (lists.CT.Count > 0) ChunkObject(id + "_climb", parent, lists.CV, lists.CC, lists.CT, material, Constants.ClimbableLayer);
                }
        }

        private static void PlateauTri(Vector3 a, Vector3 b, Vector3 c, ChunkLists lists, Func<Vector3, float> pathMask)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            float area = normal.magnitude * 0.5f;
            if (area < 1e-4f) return;
            normal /= area * 2f;
            if (normal.y < 0f) { (b, c) = (c, b); normal = -normal; }
            bool ground = normal.y > 0.62f;
            List<Vector3> v = ground ? lists.GV : lists.CV; List<Color> col = ground ? lists.GC : lists.CC; List<int> t = ground ? lists.GT : lists.CT;
            int start = v.Count;
            float facet = 0.93f + 0.12f * AbyssNoise.Hash(Mathf.RoundToInt(a.x * 3f), Mathf.RoundToInt(a.z * 3f), Mathf.RoundToInt(b.x));
            foreach (Vector3 p in new[] { a, b, c })
            {
                v.Add(p);
                float trodden = pathMask(p);
                Color tint = Color.white * facet * (0.95f + 0.08f * AbyssNoise.Perlin(p.x * 0.07f, 0f, p.z * 0.07f));
                tint = Color.Lerp(tint, new Color(0.86f, 0.8f, 0.74f), trodden * 0.8f); // packed, slightly dirty snow
                tint.a = 1f - trodden * 0.25f;
                col.Add(tint);
            }
            t.Add(start); t.Add(start + 1); t.Add(start + 2);
            Tris.Add(new TerrainTri { A = a, B = b, C = c, Normal = normal, Area = area, Layer = 0, Plateau = true });
        }

        // ----------------------------------------------------------------------------------------------- shelves
        /// <summary>A faceted rock shelf whose top is flat at the site height, tapering into the north cliff behind it.</summary>
        public static GameObject BuildOutcrop(WorldSite site, Transform parent, Material material, int seed)
        {
            MeshKit k = new MeshKit(seed);
            const int sides = 18;
            Vector3 top = site.Top;
            float hx = site.Size.x * 0.5f, hz = site.Size.y * 0.5f;
            Vector3 anchor = new Vector3(top.x, top.y, AbyssCrater.NorthWallZ + 3f);
            int centreTop = k.Vert(top, new Color(1f, 1f, 1f, 1f), 0f, 0f);
            int[] ringTop = new int[sides], ringLip = new int[sides], ringMid = new int[sides], ringLow = new int[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                float jitter = 1f + AbyssNoise.Perlin(Mathf.Cos(a) * 1.7f + seed, Mathf.Sin(a) * 1.7f, 0.3f) * 0.16f;
                float cx = Mathf.Sign(Mathf.Cos(a)) * Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), 0.5f), cz = Mathf.Sign(Mathf.Sin(a)) * Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 0.5f);
                Vector3 edge = top + new Vector3(cx * hx, 0f, cz * hz) * jitter;
                edge.y = top.y + k.Rand(-0.08f, 0.03f);
                ringTop[s] = k.Vert(edge, new Color(1f, 1f, 1f, 1f), 0f, 0f);
                Vector3 outward = edge - top; outward.y = 0f;
                ringLip[s] = k.Vert(edge + outward.normalized * 0.3f + Vector3.down * (0.5f + k.Rand(0f, 0.4f)), new Color(0.95f, 0.95f, 0.98f, 0.3f), 0f, 0f);
                ringMid[s] = k.Vert(Vector3.Lerp(edge, anchor, 0.3f) + Vector3.down * (site.Thickness * 0.45f * k.Rand(0.8f, 1.25f)), new Color(0.86f, 0.86f, 0.9f, 0f), 0f, 0f);
                ringLow[s] = k.Vert(Vector3.Lerp(edge, anchor, 0.7f) + Vector3.down * (site.Thickness * k.Rand(0.85f, 1.15f)), new Color(0.72f, 0.74f, 0.8f, 0f), 0f, 0f);
            }
            int bottom = k.Vert(anchor + Vector3.down * site.Thickness * 1.6f, new Color(0.7f, 0.72f, 0.78f, 0f), 0f, 0f);
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                k.Tri(centreTop, ringTop[n], ringTop[s]);
                k.Quad(ringTop[s], ringTop[n], ringLip[n], ringLip[s]);
                k.Quad(ringLip[s], ringLip[n], ringMid[n], ringMid[s]);
                k.Quad(ringMid[s], ringMid[n], ringLow[n], ringLow[s]);
                k.Tri(bottom, ringLow[s], ringLow[n]);
            }
            Mesh mesh = SaveMesh(k.Build("shelf_" + site.Name), MeshFolder + "shelf_" + site.Name + ".asset");
            GameObject go = new GameObject("Shelf_" + site.Name, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            go.transform.SetParent(parent, false); go.layer = Constants.GroundLayer; go.isStatic = true;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshCollider>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        // ----------------------------------------------------------------------------------------------- water
        /// <summary>A waterfall ribbon over cliff k+1, from the lip of terrace k down to terrace k+1; returns the foot point.</summary>
        public static Vector3 BuildFall(string id, int terrace, float theta, float width, Transform parent, Material material)
        {
            int col = ColumnOf(theta);
            int top = segmentStart[AbyssCrater.CliffSegment(terrace + 1)], bottom = segmentStart[AbyssCrater.TerraceSegment(terrace + 1)];
            Vector3 axis = rowAxis[top];
            float r = new Vector2(Grid(top, col).x - axis.x, Grid(top, col).z - axis.z).magnitude;
            int half = Mathf.Max(1, Mathf.RoundToInt(width * 0.5f / Mathf.Max(0.5f, r * Mathf.PI * 2f / AbyssCrater.Columns)));
            List<Vector3> v = new List<Vector3>(); List<Color> c = new List<Color>(); List<Vector2> uv = new List<Vector2>(); List<int> t = new List<int>();
            int across = half * 2 + 1;
            float length = 0f;
            for (int i = top - 1; i <= bottom; i++)
            {
                if (i > top - 1) length += (Grid(i, col) - Grid(i - 1, col)).magnitude;
                for (int s = 0; s < across; s++)
                {
                    int j = col - half + s;
                    Vector3 p = Grid(i, j);
                    Vector3 toPit = -new Vector3(p.x - axis.x, 0f, p.z - axis.z).normalized;
                    float bulge = Mathf.Sin(s / (float)(across - 1) * Mathf.PI);
                    v.Add(p + toPit * (0.9f + bulge * 0.5f) + Vector3.up * (i == top - 1 ? 0.25f : 0f));
                    c.Add(new Color(1f, 1f, 1f, Mathf.Clamp01(bulge * 1.8f)));
                    uv.Add(new Vector2(s / (float)(across - 1), length / Mathf.Max(width, 1f)));
                }
                if (i > top - 1)
                {
                    int a = (i - top) * across, b = (i - top + 1) * across;
                    for (int s = 0; s < across - 1; s++) { t.Add(a + s); t.Add(a + s + 1); t.Add(b + s); t.Add(a + s + 1); t.Add(b + s + 1); t.Add(b + s); }
                }
            }
            Mesh mesh = new Mesh { name = id };
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, MeshFolder + id + ".asset");
            GameObject go = new GameObject(id, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false); go.isStatic = true;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return TerraceVertex(terrace + 1, theta, 0.92f);
        }

        /// <summary>A flat water disc (pool or lake) at a point.</summary>
        public static GameObject BuildPool(string id, Vector3 centre, float radius, Transform parent, Material material)
        {
            MeshKit k = new MeshKit(id.Length);
            int mid = k.Vert(centre, new Color(1f, 1f, 1f, 0.9f), 0.5f, 0f);
            const int sides = 14; int first = k.V.Count;
            for (int s = 0; s < sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f, r = radius * k.Rand(0.82f, 1.05f);
                k.V.Add(centre + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r)); k.C.Add(new Color(1f, 1f, 1f, 0.4f)); k.U.Add(new Vector2(s / (float)sides, 0f));
            }
            for (int s = 0; s < sides; s++) k.Tri(mid, first + (s + 1) % sides, first + s);
            Mesh mesh = SaveMesh(k.Build(id), MeshFolder + id + ".asset");
            GameObject go = new GameObject(id, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false); go.isStatic = true;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>A volumetric-looking light shaft: two crossed additive quads along the sun direction.</summary>
        public static GameObject BuildLightShaft(string id, Vector3 start, Vector3 direction, float length, float width, Transform parent, Material material)
        {
            MeshKit k = new MeshKit(id.Length);
            Vector3 end = start + direction * length;
            Vector3 sideA = Vector3.Cross(direction, Vector3.up).normalized, sideB = Vector3.Cross(direction, sideA).normalized;
            foreach (Vector3 side in new[] { sideA, sideB })
            {
                int a = k.V.Count;
                k.V.Add(start - side * width * 0.5f); k.V.Add(start + side * width * 0.5f); k.V.Add(end + side * width * 0.8f); k.V.Add(end - side * width * 0.8f);
                k.C.Add(Color.white); k.C.Add(Color.white); k.C.Add(Color.white); k.C.Add(Color.white);
                k.U.Add(new Vector2(0f, 1f)); k.U.Add(new Vector2(1f, 1f)); k.U.Add(new Vector2(1f, 0f)); k.U.Add(new Vector2(0f, 0f));
                k.Tri(a, a + 1, a + 2); k.Tri(a, a + 2, a + 3);
            }
            Mesh mesh = SaveMesh(k.Build(id), MeshFolder + id + ".asset");
            GameObject go = new GameObject(id, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false); go.isStatic = true;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go;
        }

        // ----------------------------------------------------------------------------------------------- proxy
        /// <summary>Coarse, collider-free copy of the grid between two heights, sunk slightly under the real terrain.</summary>
        public static Mesh BuildProxy(string id, float topY, float bottomY)
        {
            const int colStep = 4, rowStep = 3;
            List<int> rowList = new List<int>();
            for (int i = 0, since = 0; i < rows; i++, since++)
                if (since >= rowStep || i == rows - 1 || breakAfter[i] || (i > 0 && breakAfter[i - 1])) { rowList.Add(i); since = 0; } // layer ends are always kept
            if (rowList[0] != 0) rowList.Insert(0, 0);
            int cols = AbyssCrater.Columns / colStep;
            List<Vector3> v = new List<Vector3>(); List<Color> c = new List<Color>(); List<int> t = new List<int>();
            int[,] index = new int[rowList.Count, cols]; // vertices are added on first use: each band keeps only its own
            for (int a = 0; a < rowList.Count; a++) for (int j = 0; j < cols; j++) index[a, j] = -1;
            int Vertex(int a, int j)
            {
                if (index[a, j] >= 0) return index[a, j];
                int i = rowList[a], col = j * colStep;
                Vector3 p = Grid(i, col) - gridNormal[i, col] * 1.4f;
                index[a, j] = v.Count; v.Add(p);
                c.Add(WallColor(p, gridNormal[i, col], AbyssCrater.LayerOfBowl(rowBowl[i], p.y)));
                return index[a, j];
            }
            for (int a = 0; a < rowList.Count - 1; a++)
                for (int j = 0; j < cols; j++)
                {
                    if (breakAfter[rowList[a]]) break; // no skin between two layers
                    int next = (j + 1) % cols;
                    float y = (Grid(rowList[a], j * colStep).y + Grid(rowList[a + 1], next * colStep).y) * 0.5f;
                    int proxyBand = AbyssCrater.BandOfBowl(rowBowl[rowList[a]], y, (int)BandHeight, BandCount);
                    if (proxyBand != BandOf(topY - 1f)) continue; // each surface stays with the band that streams it
                    int p0 = Vertex(a, j), p1 = Vertex(a, next), p2 = Vertex(a + 1, j), p3 = Vertex(a + 1, next);
                    t.Add(p0); t.Add(p1); t.Add(p2); t.Add(p1); t.Add(p3); t.Add(p2);
                }
            Mesh mesh = new Mesh { name = id, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return SaveMesh(mesh, MeshFolder + id + ".asset");
        }

        // ----------------------------------------------------------------------------------------------- scatter
        private struct ProtoChoice { public string Id; public float Weight, MinScale, MaxScale; public int Class; }

        private static readonly ProtoChoice[] PlateauForest =
        {
            new ProtoChoice { Id = "pine_a", Weight = 40, MinScale = 0.9f, MaxScale = 1.7f, Class = 0 },
            new ProtoChoice { Id = "pine_b", Weight = 32, MinScale = 0.85f, MaxScale = 1.6f, Class = 0 },
            new ProtoChoice { Id = "pine_c", Weight = 14, MinScale = 0.9f, MaxScale = 1.5f, Class = 0 },
            new ProtoChoice { Id = "pine_dead", Weight = 3, MinScale = 0.8f, MaxScale = 1.3f, Class = 0 },
            new ProtoChoice { Id = "boulder_a", Weight = 4, MinScale = 0.6f, MaxScale = 1.8f, Class = 0 },
            new ProtoChoice { Id = "shrub_snow", Weight = 6, MinScale = 0.7f, MaxScale = 1.3f, Class = 1 },
            new ProtoChoice { Id = "log_fallen", Weight = 1, MinScale = 0.8f, MaxScale = 1.2f, Class = 1 },
            new ProtoChoice { Id = "pine_sapling", Weight = 10, MinScale = 0.8f, MaxScale = 1.4f, Class = 0 },
            new ProtoChoice { Id = "snow_berry_bush", Weight = 6, MinScale = 0.8f, MaxScale = 1.4f, Class = 1 },
            new ProtoChoice { Id = "winter_heather", Weight = 8, MinScale = 0.9f, MaxScale = 1.6f, Class = 1 },
            new ProtoChoice { Id = "frost_grass", Weight = 12, MinScale = 0.8f, MaxScale = 1.5f, Class = 1 },
        };
        private static readonly ProtoChoice[] GorgeShelves =
        {
            new ProtoChoice { Id = "pine_frost", Weight = 26, MinScale = 0.7f, MaxScale = 1.4f, Class = 0 },
            new ProtoChoice { Id = "pine_c", Weight = 8, MinScale = 0.6f, MaxScale = 1.1f, Class = 0 },
            new ProtoChoice { Id = "pine_dead", Weight = 7, MinScale = 0.6f, MaxScale = 1.1f, Class = 0 },
            new ProtoChoice { Id = "boulder_a", Weight = 12, MinScale = 0.5f, MaxScale = 1.8f, Class = 0 },
            new ProtoChoice { Id = "boulder_b", Weight = 8, MinScale = 0.5f, MaxScale = 1.5f, Class = 0 },
            new ProtoChoice { Id = "shrub_snow", Weight = 18, MinScale = 0.6f, MaxScale = 1.3f, Class = 1 },
            new ProtoChoice { Id = "pebbles", Weight = 8, MinScale = 0.8f, MaxScale = 1.8f, Class = 1 },
            new ProtoChoice { Id = "ice_cluster", Weight = 14, MinScale = 0.6f, MaxScale = 1.8f, Class = 1 },
            new ProtoChoice { Id = "frost_grass", Weight = 22, MinScale = 0.8f, MaxScale = 1.6f, Class = 1 },
            new ProtoChoice { Id = "pine_sapling", Weight = 9, MinScale = 0.8f, MaxScale = 1.4f, Class = 0 },
            new ProtoChoice { Id = "snow_berry_bush", Weight = 7, MinScale = 0.8f, MaxScale = 1.4f, Class = 1 },
            new ProtoChoice { Id = "winter_heather", Weight = 10, MinScale = 0.9f, MaxScale = 1.6f, Class = 1 },
            new ProtoChoice { Id = "log_fallen", Weight = 4, MinScale = 0.7f, MaxScale = 1.1f, Class = 1 },
        };
        private static readonly ProtoChoice[] CanopyShelves =
        {
            new ProtoChoice { Id = "jungle_tree", Weight = 12, MinScale = 0.7f, MaxScale = 1.35f, Class = 0 },
            new ProtoChoice { Id = "jungle_tree_b", Weight = 9, MinScale = 0.6f, MaxScale = 1.2f, Class = 0 },
            new ProtoChoice { Id = "moss_mound", Weight = 10, MinScale = 0.6f, MaxScale = 1.8f, Class = 0 },
            new ProtoChoice { Id = "broadleaf", Weight = 22, MinScale = 0.7f, MaxScale = 1.6f, Class = 1 },
            new ProtoChoice { Id = "fern", Weight = 24, MinScale = 0.7f, MaxScale = 1.5f, Class = 1 },
            new ProtoChoice { Id = "mushroom_glow", Weight = 9, MinScale = 0.7f, MaxScale = 1.7f, Class = 1 },
            new ProtoChoice { Id = "flowers", Weight = 14, MinScale = 0.8f, MaxScale = 1.5f, Class = 1 },
            new ProtoChoice { Id = "jungle_grass", Weight = 26, MinScale = 0.8f, MaxScale = 1.7f, Class = 1 },
        };

        private static readonly ProtoChoice[] BasinShelves =
        {
            new ProtoChoice { Id = "sand_boulder", Weight = 18, MinScale = 0.6f, MaxScale = 2f, Class = 0 },
            new ProtoChoice { Id = "hoodoo", Weight = 8, MinScale = 0.7f, MaxScale = 1.7f, Class = 0 },
            new ProtoChoice { Id = "ash_cactus", Weight = 12, MinScale = 0.7f, MaxScale = 1.5f, Class = 0 },
            new ProtoChoice { Id = "rib_bones", Weight = 3, MinScale = 0.8f, MaxScale = 1.8f, Class = 0 },
            new ProtoChoice { Id = "dry_shrub", Weight = 28, MinScale = 0.7f, MaxScale = 1.5f, Class = 1 },
            new ProtoChoice { Id = "pebbles", Weight = 10, MinScale = 0.8f, MaxScale = 1.8f, Class = 1 },
            new ProtoChoice { Id = "obsidian_shard", Weight = 9, MinScale = 0.6f, MaxScale = 1.5f, Class = 1 },
        };
        private static readonly ProtoChoice[] GardenShelves =
        {
            new ProtoChoice { Id = "blossom_tree", Weight = 11, MinScale = 0.75f, MaxScale = 1.5f, Class = 0 },
            new ProtoChoice { Id = "blossom_tree_b", Weight = 8, MinScale = 0.75f, MaxScale = 1.4f, Class = 0 },
            new ProtoChoice { Id = "blossom_tree_tall", Weight = 6, MinScale = 0.85f, MaxScale = 1.3f, Class = 0 },
            new ProtoChoice { Id = "blossom_tree_weeping", Weight = 6, MinScale = 0.8f, MaxScale = 1.35f, Class = 0 },
            new ProtoChoice { Id = "blossom_shrub", Weight = 9, MinScale = 0.8f, MaxScale = 1.5f, Class = 1 },
            new ProtoChoice { Id = "pebbles", Weight = 4, MinScale = 0.8f, MaxScale = 1.6f, Class = 1 },
            new ProtoChoice { Id = "white_stone", Weight = 4, MinScale = 0.6f, MaxScale = 1.7f, Class = 0 },
            new ProtoChoice { Id = "maw_flower", Weight = 1.6f, MinScale = 0.85f, MaxScale = 1.5f, Class = 0 },
            new ProtoChoice { Id = "skull_bones", Weight = 2, MinScale = 0.8f, MaxScale = 1.4f, Class = 1 },
            new ProtoChoice { Id = "meadow_grass", Weight = 46, MinScale = 0.8f, MaxScale = 1.6f, Class = 1 },
            new ProtoChoice { Id = "flower_patch_a", Weight = 30, MinScale = 0.9f, MaxScale = 1.9f, Class = 1 },
            new ProtoChoice { Id = "flower_patch_b", Weight = 26, MinScale = 0.9f, MaxScale = 1.9f, Class = 1 },
            new ProtoChoice { Id = "bell_flower", Weight = 7, MinScale = 0.8f, MaxScale = 1.6f, Class = 1 },
        };
        private static readonly ProtoChoice[] PrismShelves =
        {
            new ProtoChoice { Id = "crystal_large", Weight = 11, MinScale = 0.7f, MaxScale = 1.8f, Class = 0 },
            new ProtoChoice { Id = "crystal_magenta", Weight = 8, MinScale = 0.7f, MaxScale = 1.6f, Class = 0 },
            new ProtoChoice { Id = "geode_rock", Weight = 14, MinScale = 0.6f, MaxScale = 1.8f, Class = 0 },
            new ProtoChoice { Id = "crystal_small", Weight = 30, MinScale = 0.7f, MaxScale = 1.6f, Class = 1 },
            new ProtoChoice { Id = "glow_moss", Weight = 24, MinScale = 0.8f, MaxScale = 1.8f, Class = 1 },
        };

        private static readonly ProtoChoice[] HeartShelves =
        {
            new ProtoChoice { Id = "bone_spire", Weight = 5, MinScale = 0.7f, MaxScale = 1.6f, Class = 0 },
            new ProtoChoice { Id = "heart_pod", Weight = 6, MinScale = 0.7f, MaxScale = 1.5f, Class = 0 },
            new ProtoChoice { Id = "rib_bones", Weight = 2, MinScale = 0.9f, MaxScale = 2f, Class = 0 },
            new ProtoChoice { Id = "obsidian_shard", Weight = 8, MinScale = 0.7f, MaxScale = 1.8f, Class = 1 },
            new ProtoChoice { Id = "vein_tendril", Weight = 22, MinScale = 0.8f, MaxScale = 1.9f, Class = 1 },
            new ProtoChoice { Id = "pale_polyp", Weight = 26, MinScale = 0.8f, MaxScale = 1.8f, Class = 1 },
        };

        /// <summary>Far-LOD mesh id for a prototype, or null.</summary>
        public static string FarProto(string id) => id == "pine_a" || id == "pine_b" || id == "pine_c" || id == "pine_frost" ? "pine_far" : id.StartsWith("jungle_tree", StringComparison.Ordinal) ? "jungle_tree_far" : WorldProps.FarProto(id);

        /// <summary>Whether a prototype uses the two-sided foliage material.</summary>
        public static bool TwoSided(string id) => id == "broadleaf" || id == "fern" || id == "vine_hanging" || id == "frozen_root" || id == "flowers" || id == "herb_plant" || id == "dry_shrub" || id == "glow_moss" || WorldProps.TwoSided(id) || HeartProps.TwoSided(id);

        /// <summary>Scatters vegetation and props over every generated triangle (deterministic).</summary>
        public static List<ScatterInstance> Scatter(Func<Vector3, bool> blocked)
        {
            List<ScatterInstance> result = new List<ScatterInstance>(80000);
            for (int index = 0; index < Tris.Count; index++)
            {
                TerrainTri tri = Tris[index];
                bool ground = tri.Normal.y > 0.62f;
                float density; ProtoChoice[] table;
                Vector3 centre = (tri.A + tri.B + tri.C) / 3f;
                if (tri.Plateau)
                {
                    float fromRim = AbyssCrater.RadiusOf(centre) - AbyssCrater.RimRadius(AbyssCrater.ThetaOf(centre));
                    float village = AbyssCrater.VillageMask(centre.x, centre.z);
                    float nearVillage = Mathf.InverseLerp(450f, 120f, (new Vector2(centre.x, centre.z) - new Vector2(0f, 60f + AbyssCrater.HubOffsetZ)).magnitude); // dense woods hug the town
                    float forest = Mathf.InverseLerp(4f, 22f, fromRim) * (1f - Mathf.InverseLerp(700f, 900f, fromRim) * 0.6f);
                    float clearing = Mathf.InverseLerp(-0.2f, 0.15f, AbyssNoise.Perlin(centre.x * 0.01f, 4.4f, centre.z * 0.01f)); // natural glades
                    density = ground ? Mathf.Lerp(0.008f, 0.016f, nearVillage) * forest * (1f - village * 0.8f) * Mathf.Lerp(0.35f, 1f, clearing) : 0f;
                    table = PlateauForest;
                }
                else if (ground)
                {
                    float grove = Mathf.Lerp(0.45f, 1.2f, Mathf.InverseLerp(-0.3f, 0.3f, AbyssNoise.Perlin(centre.x * 0.015f, centre.y * 0.02f, centre.z * 0.015f)));
                    density = (tri.Layer == 6 ? 0.012f : tri.Layer == 5 ? 0.03f : tri.Layer == 2 ? 0.024f : tri.Layer == 1 ? 0.024f : tri.Layer == 3 ? 0.0055f : tri.Layer == 4 ? 0.016f : 0.014f) * grove;
                    table = tri.Layer == 6 ? HeartShelves : tri.Layer == 5 ? GardenShelves : tri.Layer == 4 ? PrismShelves : tri.Layer == 3 ? BasinShelves : tri.Layer == 2 ? CanopyShelves : GorgeShelves;
                }
                else
                {
                    float hang = tri.Layer == 2 ? 0.003f : tri.Layer >= 3 ? 0.0006f : 0.0012f;
                    float under = tri.Normal.y < -0.3f ? (tri.Layer == 6 ? 0.004f : tri.Layer == 5 ? 0.0009f : tri.Layer == 2 ? 0.006f : tri.Layer == 4 ? 0.006f : tri.Layer == 3 ? 0.002f : 0.01f) : 0f;
                    density = hang + under; table = null;
                }
                float expected = density * tri.Area;
                int count = Mathf.FloorToInt(expected);
                if (AbyssNoise.Hash(index, 1) < expected - count) count++;
                for (int n = 0; n < count; n++)
                {
                    float u = AbyssNoise.Hash(index, n, 2), w = AbyssNoise.Hash(index, n, 3);
                    if (u + w > 1f) { u = 1f - u; w = 1f - w; }
                    Vector3 p = tri.A + (tri.B - tri.A) * u + (tri.C - tri.A) * w;
                    if (blocked(p)) continue;
                    float pick = AbyssNoise.Hash(index, n, 4), yaw = AbyssNoise.Hash(index, n, 5) * 360f, s = AbyssNoise.Hash(index, n, 6);
                    ScatterInstance inst;
                    if (table != null)
                    {
                        ProtoChoice choice = Pick(table, pick);
                        if (tri.Layer == 5)
                        {
                            bool clearing = AbyssNoise.Perlin(p.x * 0.007f, 7.7f, p.z * 0.007f) > 0.12f; // open meadows between the groves
                            if (choice.Id.StartsWith("flower_patch", StringComparison.Ordinal) || (clearing && (choice.Class == 0 || choice.Id == "meadow_grass")))
                                choice = new ProtoChoice { Id = GardenField(p), MinScale = 0.9f, MaxScale = 1.5f, Class = 1 }; // the Garden blooms in fields of one colour
                        }
                        float scale = Mathf.Lerp(choice.MinScale, choice.MaxScale, s * s);
                        if (tri.Layer <= 1 && scale >= 1.05f && choice.Id.StartsWith("boulder", StringComparison.Ordinal)) choice = new ProtoChoice { Id = "snow_drift", Class = 0 }; // the big snowy mounds are soft: fall into them
                        bool upright = choice.Class == 0 && choice.Id != "boulder_a" && choice.Id != "boulder_b" && choice.Id != "moss_mound" && choice.Id != "snow_drift" && choice.Id != "sand_boulder" && choice.Id != "geode_rock" && choice.Id != "white_stone";
                        Quaternion tilt = upright ? Quaternion.Euler(AbyssNoise.Hash(index, n, 7) * 6f - 3f, 0f, AbyssNoise.Hash(index, n, 8) * 6f - 3f) : Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, tri.Normal, 0.6f));
                        inst = new ScatterInstance { Proto = choice.Id, Position = p + Vector3.down * 0.08f, Rotation = tilt * Quaternion.Euler(0f, yaw, 0f), Scale = scale, Class = choice.Class };
                    }
                    else
                    {
                        bool under = tri.Normal.y < -0.3f;
                        string id = tri.Layer == 6 ? "vein_hanging" : tri.Layer == 5 ? "blossom_vine" : tri.Layer == 4 ? "crystal_hanging" : tri.Layer == 3 ? "rock_hanging" : tri.Layer == 2 ? "vine_hanging" : under ? "icicles" : "frozen_root";
                        Vector3 flat = new Vector3(tri.Normal.x, 0f, tri.Normal.z);
                        if (flat.sqrMagnitude < 1e-3f) flat = -new Vector3(p.x, 0f, p.z);
                        Quaternion facing = Quaternion.LookRotation(flat.normalized, Vector3.up);
                        inst = new ScatterInstance { Proto = id, Position = p - tri.Normal * 0.25f, Rotation = facing, Scale = Mathf.Lerp(0.7f, 1.4f, s), Class = 2 };
                    }
                    result.Add(inst);
                }
            }
            return result;
        }

        private static readonly string[] GardenFields = { "flower_field_pink", "flower_field_white", "flower_field_gold", "flower_field_lilac", "flower_field_blue" };

        /// <summary>Which colour field a point of the Garden lies in: broad, softly bordered zones of one colour.</summary>
        private static string GardenField(Vector3 p)
        {
            float zone = AbyssNoise.Perlin(p.x * 0.006f, 4.2f, p.z * 0.006f) * 0.5f + 0.5f + AbyssNoise.Perlin(p.x * 0.03f, 1.1f, p.z * 0.03f) * 0.08f;
            return GardenFields[Mathf.Clamp(Mathf.FloorToInt(zone * GardenFields.Length), 0, GardenFields.Length - 1)];
        }

        private static ProtoChoice Pick(ProtoChoice[] table, float value)
        {
            float total = 0f; foreach (ProtoChoice c in table) total += c.Weight;
            float x = value * total;
            foreach (ProtoChoice c in table) { if (x < c.Weight) return c; x -= c.Weight; }
            return table[table.Length - 1];
        }

        /// <summary>Band (segment) index holding a world height.</summary>
        public static int BandOf(float y) => Mathf.Clamp(Mathf.FloorToInt(-y / BandHeight), 0, BandCount - 1);

        /// <summary>Groups instances of one band into proximity cells under <paramref name="parent"/>.</summary>
        public static int BuildCells(int band, List<ScatterInstance> instances, Transform parent, Material solid, Material foliage)
        {
            Dictionary<Vector4, List<ScatterInstance>> groups = new Dictionary<Vector4, List<ScatterInstance>>();
            foreach (ScatterInstance inst in instances)
            {
                if (BandOf(inst.Position.y) != band) continue;
                Vector4 key = new Vector4(Mathf.Floor(inst.Position.x / CellSize), Mathf.Floor(inst.Position.y / CellSize), Mathf.Floor(inst.Position.z / CellSize), inst.Class);
                if (!groups.TryGetValue(key, out List<ScatterInstance> list)) groups[key] = list = new List<ScatterInstance>();
                list.Add(inst);
            }
            int cells = 0;
            foreach (KeyValuePair<Vector4, List<ScatterInstance>> pair in groups)
            {
                List<ScatterInstance> list = pair.Value;
                int cls = (int)pair.Key.w;
                GameObject cellObject = new GameObject("Cell_" + (int)pair.Key.x + "_" + (int)pair.Key.y + "_" + (int)pair.Key.z + "_c" + cls);
                cellObject.transform.SetParent(parent, false);
                GameObject content = null;
                Bounds bounds = new Bounds(list[0].Position, Vector3.one);
                Dictionary<string, List<Matrix4x4>> byProto = new Dictionary<string, List<Matrix4x4>>();
                List<(GameObject go, string proto, float scale, int index)> trees = new List<(GameObject, string, float, int)>();
                foreach (ScatterInstance inst in list)
                {
                    float reach = cls == 0 ? 12f * inst.Scale : cls == 2 ? 8f * inst.Scale : 2f * inst.Scale;
                    bounds.Encapsulate(new Bounds(inst.Position + (cls == 2 ? Vector3.down * reach * 0.5f : Vector3.up * reach * 0.5f), Vector3.one * reach * 2f));
                    if (!byProto.TryGetValue(inst.Proto, out List<Matrix4x4> m)) byProto[inst.Proto] = m = new List<Matrix4x4>();
                    m.Add(Matrix4x4.TRS(inst.Position, inst.Rotation, Vector3.one * inst.Scale));
                    if (PropColliders.IsSolid(inst.Proto))
                    {
                        if (content == null) { content = new GameObject("Detail"); content.transform.SetParent(cellObject.transform, false); }
                        PropColliders.Add(content.transform, inst);
                        if (TreeChopping.NodeFor(inst.Proto) != null) trees.Add((content.transform.GetChild(content.transform.childCount - 1).gameObject, inst.Proto, inst.Scale, m.Count - 1));
                    }
                }
                List<InstanceBatch> batches = new List<InstanceBatch>();
                Dictionary<string, int> firstBatch = new Dictionary<string, int>();
                foreach (KeyValuePair<string, List<Matrix4x4>> proto in byProto)
                    for (int start = 0; start < proto.Value.Count; start += 1023)
                    {
                        if (start == 0) firstBatch[proto.Key] = batches.Count;
                        string far = FarProto(proto.Key);
                        batches.Add(new InstanceBatch
                        {
                            mesh = ProceduralMeshes.Get(proto.Key), farMesh = far != null ? ProceduralMeshes.Get(far) : null,
                            material = TwoSided(proto.Key) ? foliage : solid,
                            matrices = proto.Value.GetRange(start, Mathf.Min(1023, proto.Value.Count - start)).ToArray(),
                            castShadows = cls == 0,
                        });
                    }
                if (content != null) content.SetActive(false);
                float draw = cls == 0 ? 270f : cls == 2 ? 150f : 95f; // nothing is drawn past the fog
                ProximityCell proximity = cellObject.AddComponent<ProximityCell>();
                proximity.Configure(bounds, content, batches.ToArray(), draw, cls == 0 ? 130f : draw, 75f);
                foreach (var tree in trees) // axe targets: the instance to hide when felled
                    TreeChopping.Attach(tree.go, tree.proto, tree.scale, proximity, firstBatch[tree.proto] + tree.index / 1023, tree.index % 1023);
                cells++;
            }
            return cells;
        }

        /// <summary>Adds a soft landing trigger (snow drift, canopy) to a generated object.</summary>
        public static void AddCushion(GameObject go, CushionKind kind, Vector3 centre, float radius)
        {
            go.layer = Constants.SoftLandingLayer;
            SphereCollider sphere = go.AddComponent<SphereCollider>(); sphere.isTrigger = true; sphere.center = centre; sphere.radius = radius;
            go.AddComponent<SoftCushion>().Configure(kind, sphere);
        }

    }
}
