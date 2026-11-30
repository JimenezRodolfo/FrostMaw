using System.Collections.Generic;
using UnityEngine;

namespace Abyss.EditorTools.World
{
    /// <summary>A flat rock shelf the generator must provide.</summary>
    public struct WorldSite
    {
        /// <summary>Top centre of the shelf.</summary>
        public Vector3 Top;
        /// <summary>Shelf size (x, z) in metres.</summary>
        public Vector2 Size;
        /// <summary>Rock thickness under the top (m).</summary>
        public float Thickness;
        /// <summary>Debug name.</summary>
        public string Name;
        public WorldSite(string name, Vector3 top, Vector2 size, float thickness) { Name = name; Top = top; Size = size; Thickness = thickness; }
    }

    /// <summary>A flattened gameplay pad on a terrace (camps, wildlife encounters, titan arenas).</summary>
    public struct FlatZone
    {
        public Vector3 Centre;
        public float Radius;
        public string Name;
    }

    /// <summary>A sunken lake on a terrace; in the gorge and the jungle its overflow pours down the next cliff.</summary>
    public struct Lake
    {
        public int Terrace;
        public float Theta, Fraction, Radius, Depth;
        /// <summary>Cached centre on its terrace.</summary>
        public Vector3 Centre;
    }

    /// <summary>Profile segment kinds of the abyss grid.</summary>
    public enum SegmentKind { Cliff, Terrace, Ceiling, Throat }

    /// <summary>One layer's space: a swept profile around its own vertical axis.</summary>
    public struct BowlSpec
    {
        /// <summary>First and last terrace index (the last one is the layer's floor).</summary>
        public int First, Floor;
        /// <summary>Nominal radius of the top edge and of the floor.</summary>
        public float TopRadius, FloorRadius;
        /// <summary>Height of the rock roof at its edge (bowl 0 is open to the sky).</summary>
        public float CeilingY;
        /// <summary>The bowl's axis (world, y = 0).</summary>
        public Vector3 Center;
    }

    /// <summary>How two layers are joined: a hooked cave, an open pass between neighbouring caverns, or a drop through a hole.</summary>
    public enum PassageKind { Cave, Breach, Drop }

    /// <summary>The defined way down from one layer to the next.</summary>
    public struct PassageSpec
    {
        /// <summary>How the two layers are joined.</summary>
        public PassageKind Kind;
        /// <summary>Upper and lower bowl.</summary>
        public int Upper, Lower;
        /// <summary>Angle of the entrance around the upper axis and of the exit around the lower axis (deg).</summary>
        public float EntranceDeg, ExitDeg;
    }

    /// <summary>Deterministic shape of the abyss, layers 0-6 (0 to -3060 m): six separate swept profiles, each around its own
    /// axis, so the layers never read as one crater. The Frost Gorge is open to the sky under the village; the Weeping Jungle
    /// lies under it behind a cave; the Scorched Basin is a vast flat cavern beside the jungle, joined by a wide open pass;
    /// the Prism Caverns lie under the basin behind a cave and funnel into a central hole; the hole opens in the roof of the
    /// Deceiving Garden, right above a bed of flowers. The Garden's funnel opens in the roof of the Dark Pulse, a black hall
    /// that steps down to the Guardian's floor and the pit under its altar (the Final Descent).</summary>
    public static class AbyssCrater
    {
        /// <summary>Plaza edge z of the original hub (before the Batch 7 move to the rim).</summary>
        public const float NorthWallZ = 12.5f;
        /// <summary>Rim radius below the village (north): the hub sits on the rim of a round bowl.</summary>
        public const float VillageRim = 700f;
        /// <summary>How far the original hub content moves north so its plaza edge lands on the rim.</summary>
        public static float HubOffsetZ => VillageRim - NorthWallZ;
        /// <summary>Throat radius at the bottom (meets the layer 5 shaft).</summary>
        public const float PitRadius = 12.5f;
        /// <summary>Bottom of the generated abyss: the floor of the pit under the Guardian's altar.</summary>
        public const float BottomY = -3060f;
        /// <summary>Roof of the Dark Pulse (layer 6), where the Garden ends.</summary>
        public const float HeartRoofY = -2400f;
        /// <summary>Lower lip of the Garden's funnel, hanging from the roof of the Dark Pulse.</summary>
        public const float HeartCollarY = -2412f;
        /// <summary>Height where the Dark Pulse's floor drops into the final pit.</summary>
        public const float HeartThroatTopY = -2948f;
        /// <summary>Height where the Prism Caverns funnel reaches its central hole.</summary>
        public const float ThroatTopY = -1786f;
        /// <summary>Lower lip of the hole, hanging from the Garden's roof.</summary>
        public const float CollarY = -1838f;
        /// <summary>Height where the Garden's funnel reaches the layer 6 shaft.</summary>
        public const float GardenThroatTopY = -1914f;
        /// <summary>Height where the desert's central sinkhole begins.</summary>
        public const float BasinThroatTopY = -757f;
        /// <summary>Lower lip of the sinkhole, hanging from the roof of the Prism Caverns.</summary>
        public const float BasinCollarY = -1219f;
        /// <summary>Dunes never rise into the jungle's height band (its rain stays out of the desert).</summary>
        private const float BasinDuneCeilingY = -703f;
        /// <summary>Solid rock between the jungle's wall and the basin's wall, crossed by the open pass (m).</summary>
        public const float BreachGap = 30f;
        /// <summary>Columns around each axis.</summary>
        public const int Columns = 720;
        /// <summary>Lateral offset between the two legs of a passage (m).</summary>
        public const float PassageSide = 24f;
        /// <summary>Solid rock between a passage's entrance and the lower layer's wall (m).</summary>
        public const float PassageGap = 34f;
        /// <summary>Terrace heights from the rim down (each terrace top; a cliff above each). Each bowl's last entry is its floor.</summary>
        public static readonly float[] TerraceY =
        {
            -30f, -75f, -115f, -165f, -205f, -250f, -292f,
            -338f, -395f, -450f, -510f, -570f, -630f, -686f,
            -706f,
            -1230f, -1295f, -1365f, -1440f, -1515f, -1590f, -1660f, -1730f,
            -1872f,
            -2455f, -2530f, -2608f, -2688f, -2768f, -2848f, -2928f,
        };
        private static readonly float[] TerraceWeight =
        {
            0.9f, 1.2f, 0.85f, 1.15f, 0.8f, 1f, 1f,
            1.1f, 1.05f, 1.1f, 0.9f, 1.2f, 0.9f, 1f,
            1f,
            1.1f, 0.9f, 1.25f, 0.85f, 1.15f, 1f, 0.9f, 1f,
            1f,
            1.15f, 0.9f, 1.2f, 0.85f, 1.1f, 1f, 1f,
        };
        private static readonly BowlSpec[] bowls =
        {
            new BowlSpec { First = 0, Floor = 6, TopRadius = VillageRim, FloorRadius = 300f },
            new BowlSpec { First = 7, Floor = 13, TopRadius = 540f, FloorRadius = 200f, CeilingY = -314f },
            new BowlSpec { First = 14, Floor = 14, TopRadius = 720f, FloorRadius = 60f, CeilingY = -655f },
            new BowlSpec { First = 15, Floor = 22, TopRadius = 500f, FloorRadius = 130f, CeilingY = -1206f },
            new BowlSpec { First = 23, Floor = 23, TopRadius = 900f, FloorRadius = 60f, CeilingY = -1826f },
            new BowlSpec { First = 24, Floor = 30, TopRadius = 600f, FloorRadius = 150f, CeilingY = HeartRoofY },
        };
        /// <summary>Bowl of the Dark Pulse (layer 6).</summary>
        public const int HeartBowl = 5;
        private static readonly PassageSpec[] passages = new PassageSpec[5];
        private static readonly Vector3[] dropLandings = new Vector3[3];
        private static int[] segmentRows, cliffSegments, terraceSegments, throatSegments, segmentIndex;
        private static SegmentKind[] segmentKinds;
        private static int[] ceilingSegments;
        private static int segmentCount, totalRows;
        private static readonly List<FlatZone> flats = new List<FlatZone>();
        private static List<Lake> lakes;
        private static List<FlatZone> mouthAprons;

        static AbyssCrater()
        {
            PlaceBelow(0, 172f);   // far side of the gorge from the village: the player has to cross the floor to find it
            PlaceBeside(1, -20f);  // far side of the jungle floor: the basin opens right behind its wall
            passages[2] = new PassageSpec { Kind = PassageKind.Drop, Upper = 2, Lower = 3 };
            passages[3] = new PassageSpec { Kind = PassageKind.Drop, Upper = 3, Lower = 4 };
            passages[4] = new PassageSpec { Kind = PassageKind.Drop, Upper = 4, Lower = 5 };
            BuildSegmentTable();
            PlaceDrops();          // each central sinkhole opens right above a soft landing on the next layer
        }

        private static void PlaceBeside(int p, float deg)
        {
            BowlSpec upper = bowls[p], lower = bowls[p + 1];
            lower.Center = upper.Center + Direction(deg * Mathf.Deg2Rad) * (upper.FloorRadius + BreachGap + lower.TopRadius);
            bowls[p + 1] = lower;
            passages[p] = new PassageSpec { Kind = PassageKind.Breach, Upper = p, Lower = p + 1, EntranceDeg = deg, ExitDeg = deg + 180f };
        }

        private static void SetExit(int passage, float deg) { PassageSpec spec = passages[passage]; spec.ExitDeg = deg; passages[passage] = spec; }

        /// <summary>The caverns hang so the desert's sinkhole drops onto their widest first bench, and their own hole over the Garden.</summary>
        private static void PlaceDrops()
        {
            Vector3 sink = bowls[2].Center;
            float toAxis = Mathf.Atan2(-sink.x, -sink.z) * Mathf.Rad2Deg, limit = bowls[4].TopRadius - 130f, bestScore = float.MinValue, bestDeg = toAxis + 180f;
            Vector3 bestCentre = sink;
            int k = bowls[3].First;
            Vector2[] a = new Vector2[segmentCount], b = new Vector2[segmentCount];
            for (float off = -44f; off <= 44f; off += 4f)
            {
                float around = toAxis + off + 180f; // the angle of the sinkhole around the caverns' axis
                SetExit(2, around);
                Segments(around * Mathf.Deg2Rad, a, b);
                int t = terraceSegments[k];
                float radius = (a[t].x + b[t].x) * 0.5f, width = Mathf.Abs(a[t].x - b[t].x);
                Vector3 centre = sink - Direction(around * Mathf.Deg2Rad) * radius; centre.y = 0f;
                if (RadiusOf(centre) > limit) continue;
                float score = Mathf.Min(width, 80f) - Mathf.Abs(off) * 0.15f;
                if (score > bestScore) { bestScore = score; bestDeg = around; bestCentre = centre; }
            }
            SetExit(2, bestDeg);
            BowlSpec prism = bowls[3]; prism.Center = bestCentre; bowls[3] = prism;
            dropLandings[0] = TerracePoint(k, bestDeg * Mathf.Deg2Rad, 0.5f);
            float gardenDeg = Mathf.Atan2(bestCentre.x, bestCentre.z) * Mathf.Rad2Deg;
            SetExit(3, gardenDeg);
            dropLandings[1] = TerracePoint(bowls[4].Floor, gardenDeg * Mathf.Deg2Rad, FloorFractionAt(4, gardenDeg * Mathf.Deg2Rad, RadiusOf(bestCentre)));
            // the Dark Pulse hangs so the Garden's funnel opens right above its widest first bench
            Vector3 gardenHole = bowls[4].Center;
            int first = bowls[HeartBowl].First;
            float heartScore = float.MinValue, heartDeg = 0f;
            Vector3 heartCentre = gardenHole;
            for (float around = -180f; around < 180f; around += 6f)
            {
                SetExit(4, around);
                Segments(around * Mathf.Deg2Rad, a, b);
                int t = terraceSegments[first];
                float radius = (a[t].x + b[t].x) * 0.5f, width = Mathf.Abs(a[t].x - b[t].x);
                float score = Mathf.Min(width, 90f) - Mathf.Abs(Mathf.DeltaAngle(around, 150f)) * 0.02f; // a broad bench; the hall opens away from the village side
                if (score <= heartScore) continue;
                heartScore = score; heartDeg = around;
                heartCentre = gardenHole - Direction(around * Mathf.Deg2Rad) * radius; heartCentre.y = 0f;
            }
            SetExit(4, heartDeg);
            BowlSpec heart = bowls[HeartBowl]; heart.Center = heartCentre; bowls[HeartBowl] = heart;
            dropLandings[2] = TerracePoint(first, heartDeg * Mathf.Deg2Rad, 0.5f);
        }

        private static void PlaceBelow(int p, float deg)
        {
            BowlSpec upper = bowls[p], lower = bowls[p + 1];
            Vector3 entrance = upper.Center + Direction(deg * Mathf.Deg2Rad) * upper.FloorRadius, outward = Direction(deg * Mathf.Deg2Rad), side = Direction((deg + 90f) * Mathf.Deg2Rad);
            lower.Center = entrance - outward * (lower.TopRadius + PassageGap) + side * PassageSide;
            bowls[p + 1] = lower;
            passages[p] = new PassageSpec { Kind = PassageKind.Cave, Upper = p, Lower = p + 1, EntranceDeg = deg, ExitDeg = deg };
        }

        private static void BuildSegmentTable()
        {
            int n = TerraceY.Length;
            List<SegmentKind> kinds = new List<SegmentKind>(); List<int> index = new List<int>();
            cliffSegments = new int[n]; terraceSegments = new int[n]; ceilingSegments = new int[bowls.Length]; throatSegments = new int[bowls.Length];
            for (int b = 0; b < bowls.Length; b++)
            {
                ceilingSegments[b] = -1;
                if (b > 0) { ceilingSegments[b] = kinds.Count; kinds.Add(SegmentKind.Ceiling); index.Add(b); }
                for (int k = bowls[b].First; k <= bowls[b].Floor; k++)
                {
                    cliffSegments[k] = kinds.Count; kinds.Add(SegmentKind.Cliff); index.Add(k);
                    terraceSegments[k] = kinds.Count; kinds.Add(SegmentKind.Terrace); index.Add(k);
                }
                throatSegments[b] = -1;
                if (HasThroat(b)) { throatSegments[b] = kinds.Count; kinds.Add(SegmentKind.Throat); index.Add(b); }
            }
            segmentKinds = kinds.ToArray(); segmentIndex = index.ToArray(); segmentCount = kinds.Count;
            segmentRows = new int[segmentCount]; totalRows = bowls.Length;
            for (int s = 0; s < segmentCount; s++)
            {
                int k = segmentIndex[s];
                if (segmentKinds[s] == SegmentKind.Ceiling) segmentRows[s] = 34;
                else if (segmentKinds[s] == SegmentKind.Throat) segmentRows[s] = Mathf.Max(3, Mathf.CeilToInt((ThroatTop(k) - ThroatBottom(k)) / 3.5f));
                else if (segmentKinds[s] == SegmentKind.Cliff) segmentRows[s] = Mathf.Max(3, Mathf.CeilToInt((CliffTop(k) - CliffBottom(k)) / (k >= bowls[2].First ? 4.5f : 3.5f)));
                else if (IsFloor(k)) segmentRows[s] = BowlOfTerrace(k) == 2 ? 104 : BowlOfTerrace(k) == 4 ? 124 : BowlOfTerrace(k) == HeartBowl ? 52 : 36; // the open plains need the detail for their dunes and hills
                else
                {
                    BowlSpec bowl = bowls[BowlOfTerrace(k)];
                    float width = (bowl.TopRadius - bowl.FloorRadius - (bowl.Floor - bowl.First + 1) * 15f) / Mathf.Max(1, bowl.Floor - bowl.First);
                    segmentRows[s] = Mathf.Max(4, Mathf.CeilToInt(width * TerraceWeight[k] / 7f));
                }
                totalRows += segmentRows[s];
            }
        }

        /// <summary>The layer spaces, top to bottom.</summary>
        public static BowlSpec[] Bowls => bowls;
        /// <summary>The defined ways down between layers.</summary>
        public static PassageSpec[] Passages => passages;
        /// <summary>Flattened gameplay pads (registered by the builder before generation).</summary>
        public static List<FlatZone> Flats => flats;
        /// <summary>Terrace lakes.</summary>
        public static List<Lake> Lakes { get { BuildLakes(); return lakes; } }
        /// <summary>Number of profile segments in the whole grid.</summary>
        public static int SegmentCount => segmentCount;
        /// <summary>Rows of every profile segment, fixed for all columns.</summary>
        public static int[] SegmentRows => segmentRows;
        /// <summary>Total profile rows, closing rows included.</summary>
        public static int TotalRows => totalRows;

        /// <summary>Layer id (0 hub, 1 gorge, 2 jungle, 3 basin, 4 caverns, 5 garden, 6 dark pulse) of a height.</summary>
        public static int LayerAt(float y) => y > -50f ? 0 : y > -300f ? 1 : y > -700f ? 2 : y > -1200f ? 3 : y > -1800f ? 4 : y > HeartRoofY ? 5 : 6;

        /// <summary>Point on the Garden's first terrace right under the hole of the Prism Caverns.</summary>
        public static Vector3 DropLanding => dropLandings[1];
        /// <summary>Soft landing under a sinkhole (0: desert into the caverns, 1: caverns into the Garden, 2: Garden into the Dark Pulse).</summary>
        public static Vector3 DropLandingOf(int drop) => dropLandings[drop];
        /// <summary>Whether a bowl ends in a central sinkhole instead of a closed floor.</summary>
        public static bool HasThroat(int bowl) => bowl >= 2;
        /// <summary>Height where a bowl's funnel reaches its throat.</summary>
        public static float ThroatTop(int bowl) => bowl == 2 ? BasinThroatTopY : bowl == 3 ? ThroatTopY : bowl == 4 ? GardenThroatTopY : HeartThroatTopY;
        /// <summary>Lower end of a bowl's throat.</summary>
        public static float ThroatBottom(int bowl) => bowl == 2 ? BasinCollarY : bowl == 3 ? CollarY : bowl == 4 ? HeartCollarY : BottomY;
        /// <summary>Profile segment of a bowl's throat, or -1.</summary>
        public static int ThroatSegment(int bowl) => throatSegments[bowl];
        /// <summary>Whether a roof facet of this bowl lies in the sinkhole of the layer above.</summary>
        public static bool InDropHole(int bowl, Vector3 p)
        {
            if (bowl < 3) return false;
            float collar = ThroatBottom(bowl - 1);
            Vector3 hole = dropLandings[bowl - 3];
            return p.y > collar - 3f && p.y < collar + 30f && new Vector2(p.x - hole.x, p.z - hole.z).magnitude < PitRadius + 2f;
        }
        /// <summary>Fades roof relief out around a sinkhole, so its rim sits flush.</summary>
        public static float DropRimFade(int bowl, Vector3 p)
        {
            if (bowl < 3) return 1f;
            Vector3 hole = dropLandings[bowl - 3];
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(46f, 95f, new Vector2(p.x - hole.x, p.z - hole.z).magnitude));
        }
        /// <summary>Whether a bowl is one broad open plain.</summary>
        public static bool IsPlain(int bowl) => bowl == 2 || bowl == 4 || bowl == HeartBowl;
        /// <summary>Base height of a plain.</summary>
        public static float PlainY(int bowl) => bowl == 2 ? -735f : bowl == 4 ? -1892f : TerraceY[bowls[HeartBowl].Floor];
        /// <summary>Height of a plain from its rim (t = 0) to its sinkhole (t = 1): a soft shoulder, level ground, a gentle funnel.</summary>
        public static float PlainProfile(int bowl, float t, float rimY, float throatY)
        {
            float plain = PlainY(bowl);
            if (t < 0.16f) return Mathf.Lerp(rimY, plain, Mathf.SmoothStep(0f, 1f, t / 0.16f));
            if (t < 0.9f) return plain;
            return Mathf.Lerp(plain, throatY, Mathf.SmoothStep(0f, 1f, (t - 0.9f) / 0.1f));
        }
        /// <summary>Terrace fraction (1 = rim, 0 = lip) of a radius on a bowl's floor.</summary>
        public static float FloorFractionAt(int bowl, float theta, float radius)
        {
            Vector2[] a = new Vector2[segmentCount], b = new Vector2[segmentCount];
            Segments(theta, a, b);
            int t = terraceSegments[bowls[bowl].Floor];
            return Mathf.Clamp01(Mathf.InverseLerp(b[t].x, a[t].x, radius));
        }
        /// <summary>Game layer of a bowl at a height (the gorge bowl spans the hub and layer 1).</summary>
        public static int LayerOfBowl(int bowl, float y) => bowl == 0 ? LayerAt(y) : bowl + 1;
        /// <summary>Streamed band a bowl's surface belongs to: the basin's roof and the Prism collar keep their own layer's band.</summary>
        public static int BandOfBowl(int bowl, float y, int bandHeight, int bandCount)
        {
            int band = Mathf.Clamp(Mathf.FloorToInt(-y / bandHeight), 0, bandCount - 1);
            if (bowl == 2) band = Mathf.Clamp(band, 7, 11);
            if (bowl == 3) band = Mathf.Min(band, 17);
            if (bowl == 4) band = Mathf.Min(band, 23); // the Garden's collar stays with the Garden
            return band;
        }
        /// <summary>Horizontal run of cliff k at an angle (small = sheer).</summary>
        public static float CliffRun(int k, float theta) => CliffWidth(k, theta);

        /// <summary>Unit horizontal direction for an angle measured from +Z toward +X.</summary>
        public static Vector3 Direction(float theta) => new Vector3(Mathf.Sin(theta), 0f, Mathf.Cos(theta));

        /// <summary>Wraps an angle to [-pi, pi].</summary>
        public static float Wrap(float a) => Mathf.Repeat(a + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;

        /// <summary>Angle of a world point around the world axis.</summary>
        public static float ThetaOf(Vector3 p) => Mathf.Atan2(p.x, p.z);

        /// <summary>Horizontal distance from the world axis.</summary>
        public static float RadiusOf(Vector3 p) => new Vector2(p.x, p.z).magnitude;

        /// <summary>Angle of a point around a bowl's axis.</summary>
        public static float ThetaIn(int bowl, Vector3 p) => Mathf.Atan2(p.x - bowls[bowl].Center.x, p.z - bowls[bowl].Center.z);

        /// <summary>Horizontal distance from a bowl's axis.</summary>
        public static float RadiusIn(int bowl, Vector3 p) => new Vector2(p.x - bowls[bowl].Center.x, p.z - bowls[bowl].Center.z).magnitude;

        /// <summary>Bowl holding terrace k (the throat cliff belongs to the last).</summary>
        public static int BowlOfTerrace(int k)
        {
            for (int b = 0; b < bowls.Length; b++) if (k <= bowls[b].Floor) return b;
            return bowls.Length - 1;
        }

        /// <summary>Bowl holding a point (the basin's upper rim shares its height range with the bottom of the jungle).</summary>
        public static int BowlAt(Vector3 p)
        {
            if (p.y > bowls[1].CeilingY + 8f) return 0;
            if (p.y > bowls[2].CeilingY + 8f) return 1;
            if (p.y > TerraceY[bowls[1].Floor] - 14f && RadiusIn(1, p) < bowls[1].FloorRadius + BreachGap * 0.5f) return 1;
            if (p.y > bowls[3].CeilingY + 8f) return 2;
            if (p.y > bowls[4].CeilingY + 8f) return 3;
            return p.y > bowls[HeartBowl].CeilingY + 8f ? 4 : HeartBowl;
        }

        /// <summary>Whether terrace k is the closed floor of its layer.</summary>
        public static bool IsFloor(int k) { foreach (BowlSpec b in bowls) if (b.Floor == k) return true; return false; }

        /// <summary>Whether terrace k is the first one under a cavern roof.</summary>
        public static bool IsFirstUnderRoof(int k) { for (int b = 1; b < bowls.Length; b++) if (bowls[b].First == k) return true; return false; }

        /// <summary>Rim radius at an angle: a round bowl with lobes and bays, exactly <see cref="VillageRim"/> under the village.</summary>
        public static float RimRadius(float theta)
        {
            float a = Mathf.Abs(Wrap(theta)) * Mathf.Rad2Deg;
            float wild = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8f, 35f, a));
            return VillageRim * (1f + (AbyssNoise.Fbm(new Vector3(Mathf.Sin(theta) * 3f, 0f, Mathf.Cos(theta) * 3f), 3) * 0.12f
                     + AbyssNoise.Perlin(Mathf.Sin(theta) * 1.2f, 3.3f, Mathf.Cos(theta) * 1.2f) * 0.1f) * wild); // lobes and bays
        }

        private static float DegFrom(float theta, float deg) => Mathf.Abs(Wrap(theta - deg * Mathf.Deg2Rad)) * Mathf.Rad2Deg;

        /// <summary>1 at a bowl's passage mouths (its entrance or its exit), fading out with the angle: mouths sit on exact radii and heights.</summary>
        private static float MouthMask(int bowl, float theta)
        {
            float d = 180f;
            if (bowl < passages.Length && passages[bowl].Kind != PassageKind.Drop) d = Mathf.Min(d, DegFrom(theta, passages[bowl].EntranceDeg));
            if (bowl > 0) d = Mathf.Min(d, DegFrom(theta, passages[bowl - 1].ExitDeg));
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(24f, 11f, d));
        }

        private static float FloorRadiusAt(int b, float theta)
        {
            float noise = AbyssNoise.Perlin(Mathf.Sin(theta) * 2f + b, 7.7f, Mathf.Cos(theta) * 2f) * 0.1f + AbyssNoise.Perlin(Mathf.Sin(theta) * 5f, 1.9f + b, Mathf.Cos(theta) * 5f) * 0.05f;
            return bowls[b].FloorRadius * (1f + noise * (1f - MouthMask(b, theta)));
        }

        private static float TopRadiusAt(int b, float theta)
        {
            if (b == 0) return RimRadius(theta);
            float noise = AbyssNoise.Perlin(Mathf.Sin(theta) * 2.3f + b, 4.4f, Mathf.Cos(theta) * 2.3f) * 0.08f + AbyssNoise.Perlin(Mathf.Sin(theta) * 6f, 8.2f + b, Mathf.Cos(theta) * 6f) * 0.04f;
            return bowls[b].TopRadius * (1f + noise * (1f - MouthMask(b, theta)));
        }

        /// <summary>Angle of the guaranteed walkable ramp down cliff k: from the village in the gorge, from the cave exit in each cavern.</summary>
        public static float SpiralRampDeg(int k)
        {
            int b = BowlOfTerrace(k);
            float deg = b == 0 ? (k == 0 ? 0f : k == 1 ? 30f : 5.5f + 52f * k) : k <= bowls[b].First ? passages[b - 1].ExitDeg : passages[b - 1].ExitDeg + 30f + 52f * (k - bowls[b].First - 1);
            return Mathf.Repeat(deg + 180f, 360f) - 180f;
        }

        /// <summary>World point on the rim.</summary>
        public static Vector3 RimPoint(float theta) => Direction(theta) * RimRadius(theta);

        /// <summary>Nominal top of cliff k (the first cliff of a cavern hangs from its roof).</summary>
        public static float CliffTop(int k)
        {
            if (k == 0) return 0f;
            for (int b = 1; b < bowls.Length; b++) if (bowls[b].First == k) return bowls[b].CeilingY;
            return TerraceY[k - 1];
        }

        /// <summary>Nominal bottom of cliff k (the last one drops into the throat).</summary>
        public static float CliffBottom(int k) => k < TerraceY.Length ? TerraceY[k] : BottomY;

        /// <summary>Profile segment of cliff k.</summary>
        public static int CliffSegment(int k) => cliffSegments[k];
        /// <summary>Profile segment of terrace k.</summary>
        public static int TerraceSegment(int k) => terraceSegments[k];
        /// <summary>Kind of a profile segment.</summary>
        public static SegmentKind KindOf(int segment) => segmentKinds[segment];
        /// <summary>Terrace or cliff index of a segment (the bowl index for a ceiling).</summary>
        public static int IndexOf(int segment) => segmentIndex[segment];
        /// <summary>Bowl of a profile segment.</summary>
        public static int BowlOfSegment(int segment) => segmentKinds[segment] == SegmentKind.Ceiling || segmentKinds[segment] == SegmentKind.Throat ? segmentIndex[segment] : BowlOfTerrace(segmentIndex[segment]);
        /// <summary>Whether a closing row (the floor's centre) follows this segment.</summary>
        public static bool ClosesBowl(int segment)
        {
            if (segmentKinds[segment] == SegmentKind.Throat) return segmentIndex[segment] != bowls.Length - 1;
            return segmentKinds[segment] == SegmentKind.Terrace && IsFloor(segmentIndex[segment]) && !HasThroat(BowlOfTerrace(segmentIndex[segment]));
        }

        /// <summary>0..1 ramp strength of cliff k at an angle (walkable switchbacks).</summary>
        public static float Ramp(int k, float theta)
        {
            int b = BowlOfTerrace(k);
            if (b > 0 && k == bowls[b].First) return 0f; // the wall under the roof: nothing walkable leads up to it
            if (k < TerraceY.Length && IsFloor(k) && b < passages.Length && passages[b].Kind != PassageKind.Drop && DegFrom(theta, passages[b].EntranceDeg) < 14f) return 0f; // the cave's cliff stays sheer around the mouth
            float spiral = DegFrom(theta, SpiralRampDeg(k));
            float best = k == 0
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(20f, 10f, spiral)) // the main descent: a broad apron right below the village
                : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(10f, 4.5f, spiral));
            int taluses = b == 3 ? 1 : 4; // the Prism Caverns stay sheer: their cave systems are the way down
            for (int n = 0; n < taluses; n++)
            {
                float centre = Mathf.Deg2Rad * (88f + ((k * 71 + n * 53) % 88));
                if (n % 2 == 1) centre = -centre;
                float width = 6f + ((k * 13 + n * 29) % 14); // 6-19 deg wide talus slopes
                float d = Mathf.Abs(Wrap(theta - centre)) * Mathf.Rad2Deg;
                best = Mathf.Max(best, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(width, width * 0.45f, d)));
            }
            return best;
        }

        /// <summary>Terrace height offset at an angle: terraces undulate instead of forming level rings (floors and first terraces barely).</summary>
        public static float TerraceOffset(int k, float theta)
        {
            if (k >= TerraceY.Length) return 0f;
            float o = AbyssNoise.Perlin(Mathf.Sin(theta) * 1.6f + k * 2.3f, Mathf.Cos(theta) * 1.6f, 4.1f) * 14f
                    + AbyssNoise.Perlin(Mathf.Sin(theta) * 4.5f + k * 5.1f, Mathf.Cos(theta) * 4.5f, 9.7f) * 10f; // undulating benches
            int calmBowl = BowlOfTerrace(k);
            if (calmBowl == 2) o *= 0.28f; else if (calmBowl == 4) o *= 0.5f; else if (calmBowl == HeartBowl) o *= 0.75f; // the basin and the garden lie far flatter than the rest
            if (IsFloor(k)) o *= 0.25f; else if (IsFirstUnderRoof(k)) o *= 0.4f;
            if (IsFloor(k) || IsFirstUnderRoof(k)) o *= 1f - MouthMask(BowlOfTerrace(k), theta); // the caves meet their floors at an exact height
            return o;
        }

        private static float CliffWidth(int k, float theta)
        {
            float drop = CliffTop(k) - CliffBottom(k);
            int b = BowlOfTerrace(k);
            float lean = Mathf.InverseLerp(-0.35f, 0.45f, AbyssNoise.Perlin(Mathf.Sin(theta) * 2.4f, k * 1.9f, Mathf.Cos(theta) * 2.4f));
            bool mouthCliff = k < TerraceY.Length && (IsFloor(k) || IsFirstUnderRoof(k));
            if (mouthCliff) lean *= 1f - MouthMask(b, theta); // sheer around the cave mouths
            if (IsFirstUnderRoof(k)) return drop * Mathf.Lerp(0.04f, 0.16f, lean) + 1f; // cavern wall under the roof
            float steep = drop * Mathf.Lerp(0.06f, 0.42f, lean) + 1.5f, ramp = drop / Mathf.Tan((k == 0 ? 22f : 27f) * Mathf.Deg2Rad); // sheer walls and comfortably walkable ramps
            return Mathf.Lerp(steep, ramp, Ramp(k, theta));
        }

        private static void Steps(float theta, int fromK, int toK, float outer, float inner, float startY, Vector2[] start, Vector2[] end)
        {
            int cliffs = toK - fromK + 1;
            float[] cliff = new float[cliffs]; float cliffSum = 0f;
            for (int i = 0; i < cliffs; i++) { cliff[i] = CliffWidth(fromK + i, theta); cliffSum += cliff[i]; }
            float usable = outer - inner - cliffSum;
            float minimum = (toK - fromK) * 14f;
            if (usable < minimum)
            {
                float scale = Mathf.Max(0.1f, (outer - inner - minimum) / cliffSum);
                usable = outer - inner;
                for (int i = 0; i < cliffs; i++) { cliff[i] *= scale; usable -= cliff[i]; }
            }
            float[] w = new float[cliffs]; float total = 0f;
            for (int k = fromK; k < toK; k++)
            {
                float vary = AbyssNoise.Perlin(Mathf.Sin(theta) * 2.2f + k * 3.1f, Mathf.Cos(theta) * 2.2f, 0.5f) * 0.9f
                           + AbyssNoise.Perlin(Mathf.Sin(theta) * 6.5f + k * 7.3f, Mathf.Cos(theta) * 6.5f, 2.5f) * 1.1f; // peninsulas and bays
                w[k - fromK] = TerraceWeight[k] * Mathf.Max(0.12f, 1f + 1.8f * vary); // terraces pinch out and widen into broad benches
                total += w[k - fromK];
            }
            float r = outer, y = startY;
            for (int k = fromK; k <= toK; k++)
            {
                int c = cliffSegments[k];
                start[c] = new Vector2(r, y);
                r -= cliff[k - fromK];
                y = TerraceY[k] + TerraceOffset(k, theta);
                end[c] = new Vector2(r, y);
                if (k == toK) break;
                int t = terraceSegments[k];
                float width = usable * w[k - fromK] / total;
                start[t] = new Vector2(r, y);
                r -= width; y -= Mathf.Min(4f, width * 0.05f); // gentle tilt toward the axis
                end[t] = new Vector2(r, y);
            }
        }

        /// <summary>Start and end (radius around the segment's bowl axis, height) of every profile segment of one column.</summary>
        public static void Segments(float theta, Vector2[] start, Vector2[] end)
        {
            for (int b = 0; b < bowls.Length; b++)
            {
                BowlSpec bowl = bowls[b];
                float top = TopRadiusAt(b, theta), startY = 0f;
                if (b > 0)
                {
                    startY = bowl.CeilingY - 2f + AbyssNoise.Perlin(Mathf.Sin(theta) * 3f + b, 2.2f, Mathf.Cos(theta) * 3f) * 4f;
                    start[ceilingSegments[b]] = new Vector2(0f, bowl.CeilingY + 4f);
                    end[ceilingSegments[b]] = new Vector2(top, startY);
                }
                Steps(theta, bowl.First, bowl.Floor, top, FloorRadiusAt(b, theta), startY, start, end);
                int f = terraceSegments[bowl.Floor];
                start[f] = end[cliffSegments[bowl.Floor]];
                if (!HasThroat(b)) end[f] = new Vector2(0f, TerraceY[bowl.Floor] - 3f);
                else
                {
                    end[f] = new Vector2(PitRadius + 1.5f, ThroatTop(b)); // this floor funnels down into its throat
                    int throat = throatSegments[b];
                    start[throat] = end[f]; end[throat] = new Vector2(PitRadius, ThroatBottom(b));
                }
            }
        }

        /// <summary>1 inside the flattened village area on the north plateau, 0 outside.</summary>
        public static float VillageMask(float x, float z)
        {
            float dx = x / 82f, dz = (z - 62f - HubOffsetZ) / 72f;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.08f, 0.82f, d));
        }

        /// <summary>Plateau height around the rim: rolling forested hills (the village stays flat), far mountains only.</summary>
        public static float PlateauHeight(float x, float z, float fromRim)
        {
            Vector3 p = new Vector3(x, 0f, z);
            float hills = AbyssNoise.Fbm(p * 0.006f + new Vector3(3f, 7f, 1f), 4) * 12f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(15f, 120f, fromRim));
            float lip = (0.6f + AbyssNoise.Perlin(x * 0.05f, z * 0.05f, 5f) * 1.0f) * Mathf.Exp(-fromRim / 10f) * Mathf.InverseLerp(0f, 3f, fromRim);
            float ridge = AbyssNoise.Ridged(p * 0.0025f + new Vector3(0f, 2f, 0f), 4);
            float mountains = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(850f, 1050f, fromRim)) * (6f + 20f * ridge); // only forested rises, no wall
            return Mathf.Lerp(hills + lip + mountains, 0f, VillageMask(x, z));
        }

        /// <summary>Terrace relief: gentle hills, lakes and flattened gameplay pads (vertical offset in metres).</summary>
        public static float TerraceRelief(Vector3 p, int terrace, float edgeFade)
        {
            float baseY = TerraceY[terrace];
            int reliefBowl = BowlOfTerrace(terrace);
            bool plainFloor = IsPlain(reliefBowl) && IsFloor(terrace); // only a plain's floor blends its pads over a long slope
            float calm = reliefBowl == 2 ? 0.28f : reliefBowl == 4 ? 0.55f : reliefBowl == HeartBowl ? 0.7f : 1f; // flat desert pans, gently rolling meadows
            float hills = (AbyssNoise.Fbm(p * 0.02f + new Vector3(0f, baseY * 0.01f, 0f), 3) * 2.6f + AbyssNoise.Perlin(p.x * 0.08f, baseY, p.z * 0.08f) * 0.6f) * calm;
            if (IsFloor(terrace)) hills += AbyssNoise.Fbm(p * 0.006f + new Vector3(5f, 1f, 2f + terrace), 3) * (reliefBowl == 2 ? 1.5f : reliefBowl == 4 ? 2.6f : reliefBowl == HeartBowl ? 2f : 5f); // rolling drifts across each floor
            if (reliefBowl == 2) hills += DuneHeight(p); else if (reliefBowl == 4) hills += MeadowHeight(p); else if (reliefBowl == HeartBowl) hills += VeinRidges(p);
            float y = hills * edgeFade;
            if (reliefBowl == 2) y = Mathf.Min(y, BasinDuneCeilingY - p.y);
            List<Lake> all = Lakes;
            for (int i = 0; i < all.Count; i++)
            {
                Lake lake = all[i];
                if (lake.Terrace != terrace) continue;
                Vector3 c = lake.Centre;
                float d = new Vector2(p.x - c.x, p.z - c.z).magnitude;
                float shore = BlendReach(plainFloor, lake.Radius);
                if (d > shore || Mathf.Abs(p.y - c.y) > 14f) continue;
                float basin = d < lake.Radius ? -lake.Depth * (1f - (d / lake.Radius) * (d / lake.Radius)) : 0f; // level shore, bowl bottom
                float m = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(shore, lake.Radius, d));
                y = Mathf.Lerp(y, c.y + basin - p.y, m);
            }
            foreach (FlatZone f in flats)
            {
                float d = new Vector2(p.x - f.Centre.x, p.z - f.Centre.z).magnitude;
                float reach = BlendReach(plainFloor, f.Radius);
                if (d < reach && Mathf.Abs(p.y - f.Centre.y) < 14f) // compare with the undulating terrace, not its nominal height
                {
                    float m = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(reach, f.Radius, d));
                    y = Mathf.Lerp(y, f.Centre.y - p.y, m); // exact pad height, independent of the terrace tilt
                }
            }
            List<FlatZone> aprons = MouthAprons;
            for (int i = 0; i < aprons.Count; i++)
            {
                FlatZone a = aprons[i];
                float d = new Vector2(p.x - a.Centre.x, p.z - a.Centre.z).magnitude;
                float apronReach = Mathf.Max(a.Radius * 1.6f, BlendReach(plainFloor, a.Radius));
                if (d >= apronReach || Mathf.Abs(p.y - a.Centre.y) >= 18f) continue;
                y = Mathf.Lerp(y, a.Centre.y - p.y, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(apronReach, a.Radius, d))); // the opening stays in plain view
            }
            return y;
        }

        /// <summary>A natural sand sea: broad walkable mountains, long crested dunes between them and fine wind ripples.</summary>
        private static float DuneHeight(Vector3 p)
        {
            float wx = p.x + AbyssNoise.Perlin(p.x * 0.0035f, 3.1f, p.z * 0.0035f) * 70f, wz = p.z + AbyssNoise.Perlin(p.x * 0.0035f, 9.7f, p.z * 0.0035f) * 70f;
            float massif = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.14f, 0.4f, AbyssNoise.Fbm(new Vector3(wx * 0.0038f, 1.3f, wz * 0.0038f), 2)));
            float crest = AbyssNoise.Ridged(new Vector3(wx * 0.0068f, 2.2f, wz * 0.0115f), 2);
            float ripple = AbyssNoise.Perlin(wx * 0.028f, 4.4f, wz * 0.045f);
            return massif * 19f + crest * massif * 8f + crest * 5f + ripple * 0.7f - 4f;
        }

        /// <summary>How far a flattened pad blends into the land around it: on the plains it melts into the dunes over a long, walkable slope.</summary>
        private static float BlendReach(bool plainFloor, float radius) => plainFloor ? Mathf.Max(radius * 1.5f, radius + 48f) : radius * 1.5f;

        /// <summary>Raised veins that wander across the benches of the Dark Pulse (low enough to step over).</summary>
        public static float VeinRidges(Vector3 p)
        {
            float wx = p.x + AbyssNoise.Perlin(p.x * 0.01f, 5.5f, p.z * 0.01f) * 30f, wz = p.z + AbyssNoise.Perlin(p.x * 0.01f, 8.8f, p.z * 0.01f) * 30f;
            float line = 1f - Mathf.Abs(AbyssNoise.Perlin(wx * 0.021f, 3.7f, wz * 0.021f)) * 9f;
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(line)) * 0.9f;
        }

        /// <summary>Whether a point lies on one of the raised veins of the Dark Pulse (for the glowing vertex tint).</summary>
        public static float VeinMask(Vector3 p)
        {
            float wx = p.x + AbyssNoise.Perlin(p.x * 0.01f, 5.5f, p.z * 0.01f) * 30f, wz = p.z + AbyssNoise.Perlin(p.x * 0.01f, 8.8f, p.z * 0.01f) * 30f;
            return Mathf.Clamp01(1f - Mathf.Abs(AbyssNoise.Perlin(wx * 0.021f, 3.7f, wz * 0.021f)) * 7f);
        }

        /// <summary>Soft rolling hills of the Garden.</summary>
        private static float MeadowHeight(Vector3 p) => AbyssNoise.Fbm(new Vector3(p.x * 0.0058f, 6.6f, p.z * 0.0058f), 2) * 11f + AbyssNoise.Perlin(p.x * 0.013f, 2.4f, p.z * 0.013f) * 3.2f
            + AbyssNoise.Perlin(p.x * 0.031f, 8.8f, p.z * 0.031f) * 0.8f; // broad rolling hills and soft swales

        /// <summary>Level ground in front of each cave mouth, at the exact height of its floor.</summary>
        private static List<FlatZone> MouthAprons
        {
            get
            {
                if (mouthAprons != null) return mouthAprons;
                mouthAprons = new List<FlatZone>();
                foreach (PassageSpec passage in passages)
                {
                    float lower = passage.ExitDeg * Mathf.Deg2Rad;
                    if (passage.Kind == PassageKind.Drop) { mouthAprons.Add(new FlatZone { Centre = dropLandings[passage.Upper - 2], Radius = 24f, Name = "landing_bed" }); continue; }
                    float upper = passage.EntranceDeg * Mathf.Deg2Rad, reach = passage.Kind == PassageKind.Breach ? 26f : 13f;
                    Vector3 entrance = TracePoint(bowls[passage.Upper].Floor, upper), exit = TracePoint(bowls[passage.Lower].First, lower);
                    mouthAprons.Add(new FlatZone { Centre = entrance - Direction(upper) * reach, Radius = reach, Name = "mouth_upper" });
                    mouthAprons.Add(new FlatZone { Centre = exit - Direction(lower) * reach, Radius = reach, Name = "mouth_lower" });
                }
                return mouthAprons;
            }
        }

        private static Vector3 TracePoint(int k, float theta) => TerracePoint(k, theta, 1f);

        /// <summary>Approximate terrace surface point (fraction 0 = lip toward the axis, 1 = foot of the cliff above).</summary>
        public static Vector3 TerracePoint(int k, float theta, float fraction)
        {
            Vector2[] a = new Vector2[segmentCount], b = new Vector2[segmentCount];
            Segments(theta, a, b);
            int t = terraceSegments[k];
            Vector2 q = Vector2.Lerp(b[t], a[t], fraction);
            int bowl = BowlOfTerrace(k);
            if (IsPlain(bowl) && k == bowls[bowl].Floor) q.y = PlainProfile(bowl, 1f - fraction, a[t].y, b[t].y);
            return bowls[bowl].Center + Direction(theta) * q.x + Vector3.up * q.y;
        }

        /// <summary>Horizontal width of terrace k at an angle.</summary>
        public static float TerraceWidth(int k, float theta)
        {
            Vector2[] a = new Vector2[segmentCount], b = new Vector2[segmentCount];
            Segments(theta, a, b);
            int t = terraceSegments[k];
            return Mathf.Abs(a[t].x - b[t].x);
        }

        /// <summary>Angle near <paramref name="preferredDeg"/> (within +-30 deg) where terrace k is widest, at least
        /// <paramref name="need"/> wide if possible, keeping clear of the cave mouths on that terrace.</summary>
        public static float WidePadTheta(int k, float preferredDeg, float need, float mouthClearance = 0f)
        {
            int bowl = BowlOfTerrace(k);
            float best = preferredDeg, bestScore = float.MinValue;
            for (float d = -30f; d <= 30f; d += 1f)
            {
                float deg = preferredDeg + d, w = TerraceWidth(k, deg * Mathf.Deg2Rad);
                float score = Mathf.Min(w, need * 1.6f) - Mathf.Abs(d) * 0.15f; // wide enough, close to the preferred angle
                if (mouthClearance > 0f)
                {
                    Vector3 at = TerracePoint(k, deg * Mathf.Deg2Rad, 0.5f);
                    if (bowl > 0 && (at - TerracePoint(bowls[bowl].First, passages[bowl - 1].ExitDeg * Mathf.Deg2Rad, 1f)).magnitude < mouthClearance) score -= 1000f;
                    if (bowl < passages.Length && passages[bowl].Kind != PassageKind.Drop && (at - TerracePoint(bowls[bowl].Floor, passages[bowl].EntranceDeg * Mathf.Deg2Rad, 1f)).magnitude < mouthClearance) score -= 1000f;
                    if (bowl >= 3 && (at - dropLandings[bowl - 3]).magnitude < mouthClearance) score -= 1000f;
                }
                if (score > bestScore) { bestScore = score; best = deg; }
            }
            return best * Mathf.Deg2Rad;
        }

        /// <summary>Centre of a lake on its terrace.</summary>
        public static Vector3 LakeCentre(Lake lake) => lake.Centre;

        private static void BuildLakes()
        {
            if (lakes != null) return;
            lakes = new List<Lake>();
            System.Random random = new System.Random(515);
            for (int b = 0; b < 2; b++) // the frozen eye and the jungle mere at the centre of each closed floor
                AddLake(new Lake { Terrace = bowls[b].Floor, Theta = 0f, Fraction = 0f, Radius = b == 0 ? 52f : 40f, Depth = 2.5f });
            for (int b = 0; b < bowls.Length; b++)
            {
                if (b == 3 || b == HeartBowl) continue; // no standing water among the crystals, nor in the dark
                for (int k = bowls[b].First + (b == 0 ? 1 : 0); k <= bowls[b].Floor; k++)
                {
                    bool floor = k == bowls[b].Floor;
                    int count = b == 4 ? 10 : b == 2 ? 6 : floor ? 4 : b == 1 ? 3 : 1; // waterlogged jungle, rare oases in the basin, mirror ponds in the garden
                    for (int i = 0; i < count; i++)
                    {
                        float radius = 9f + (float)random.NextDouble() * 9f, theta = 0f, width = 0f;
                        for (int attempt = 0; attempt < 24 && width < radius * 3.4f; attempt++) // look for a bench wide enough to hold it
                        {
                            float candidate = Mathf.Deg2Rad * (float)random.NextDouble() * 360f - Mathf.PI;
                            if (b == 0 && Mathf.Abs(candidate) < 2.1f) continue; // keep the gorge's lakes off the village side
                            if (MouthMask(b, candidate) > 0.01f) continue; // and away from the cave mouths
                            float w = TerraceWidth(k, candidate);
                            if (w > width) { width = w; theta = candidate; }
                        }
                        radius = Mathf.Min(radius, width * 0.3f);
                        if (radius < 5f) continue;
                        AddLake(new Lake { Terrace = k, Theta = theta, Fraction = floor ? 0.25f + (float)random.NextDouble() * 0.35f : 0.5f, Radius = radius, Depth = 3.5f });
                    }
                }
            }
        }

        private static void AddLake(Lake lake) { lake.Centre = TerracePoint(lake.Terrace, lake.Theta, lake.Fraction); lakes.Add(lake); }
    }
}
