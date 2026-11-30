using Abyss.Core;
using Abyss.EditorTools.World;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private const float CaveStandBack = 10f, CaveStandLift = 0.6f, FunnelStandFraction = 0.35f, FunnelOppositeDeg = 180f;
        private const float CaveLandingLift = 6f, SinkholeStandRadius = 40f;

        /// <summary>Recomputes the debug cave destinations from the terrain grid without rebuilding the world.</summary>
        [MenuItem("Tools/Abyss/Refresh Cave Teleports")]
        public static void RefreshCaveTeleports()
        {
            GameBalanceSO balance = SOGenerators.EnsureBalance();
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare();
            WriteCaveTeleports(balance);
            AssetDatabase.SaveAssets();
            Debug.Log("Abyss: " + AbyssCrater.Passages.Length + " cave teleports written.");
        }

        /// <summary>Stores a standing point on both sides of each way down: the cave, the open pass and the two sinkholes.</summary>
        private static void WriteCaveTeleports(GameBalanceSO balance)
        {
            PassageSpec[] ways = AbyssCrater.Passages;
            CaveTeleport[] points = new CaveTeleport[ways.Length]; // the cave, the open pass, then the two sinkholes
            for (int i = 0; i < ways.Length; i++)
            {
                PassageSpec spec = ways[i];
                if (spec.Kind != PassageKind.Drop)
                {
                    MawPassage cave = MawPassage.All[i];
                    points[i] = new CaveTeleport(StandPoint(cave.Entrance, cave.EntranceInto, AbyssCrater.Bowls[spec.Upper].Floor), YawOf(cave.EntranceInto),
                        StandPoint(cave.Exit, cave.ExitInto, AbyssCrater.Bowls[spec.Lower].First), YawOf(-cave.ExitInto));
                    continue;
                }
                float theta = (spec.ExitDeg + FunnelOppositeDeg) * Mathf.Deg2Rad;
                Vector3 rim = AbyssWorldGenerator.TerraceVertex(AbyssCrater.Bowls[spec.Upper].Floor, theta, AbyssCrater.FloorFractionAt(spec.Upper, theta, SinkholeStandRadius)) + Vector3.up * CaveStandLift;
                Vector3 toHole = AbyssCrater.Bowls[spec.Upper].Center - rim; toHole.y = 0f;
                Vector3 arrival = AbyssCrater.DropLandingOf(spec.Upper - 2) + Vector3.up * CaveLandingLift; // straight onto the soft bed
                Vector3 onward = AbyssCrater.Bowls[spec.Lower].Center - arrival; onward.y = 0f;
                points[i] = new CaveTeleport(rim, YawOf(toHole), arrival, YawOf(onward));
            }
            balance.SetCaveTeleports(points);
            EditorUtility.SetDirty(balance);
        }

        // the exact terrain vertex of the mouth's column closest to the standing distance: the ground is not level everywhere
        private static Vector3 StandPoint(Vector3 mouth, Vector3 into, int terrace)
        {
            Vector3 wanted = mouth - into * CaveStandBack, best = mouth;
            int segment = AbyssCrater.TerraceSegment(terrace), first = AbyssWorldGenerator.SegmentStart(segment);
            int column = AbyssWorldGenerator.ColumnOf(Mathf.Atan2(into.x, into.z));
            float bestGap = float.MaxValue;
            for (int row = first; row <= first + AbyssCrater.SegmentRows[segment]; row++)
            {
                Vector3 vertex = AbyssWorldGenerator.Grid(row, column);
                float gap = new Vector2(vertex.x - wanted.x, vertex.z - wanted.z).sqrMagnitude;
                if (gap < bestGap) { bestGap = gap; best = vertex; }
            }
            return best + Vector3.up * CaveStandLift;
        }

        private static float YawOf(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
    }
}
