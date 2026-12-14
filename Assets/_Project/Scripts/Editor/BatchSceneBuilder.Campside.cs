using System.Collections.Generic;
using Abyss.Core;
using Abyss.EditorTools.World;
using Abyss.Systems;
using UnityEngine;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        // Batch 7 put each camp's relic (and resin/chitin) 2 m from the fire: inside the Meshy windbreak and tent, and inside
        // the camp's [E] radius, so pressing E beside it opened the camp instead of mining
        private const float CampsideNearest = 4.5f, CampsideFarthest = 7.5f, CampsideStep = 0.5f;

        /// <summary>Moves the depth nodes that belong to each camp onto the open bench beside it, clear of the camp kit,
        /// the rope, the spawn point and the waystones, and outside the camp interaction radius.</summary>
        private static void MoveCampsideNodes(GameObject generated, GameBalanceSO balance)
        {
            // the camp's own depth nodes, and any crater deposit that the terrace spread dropped onto a camp pad
            List<Transform> roots = new List<Transform>(); List<Vector4> stones = new List<Vector4>();
            foreach (Transform t in generated.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "PersistentDepthResources" || t.name == "CraterResources") roots.Add(t);
                if (t.parent != null && t.parent.name == "Waystones") stones.Add(new Vector4(t.position.x, t.position.y, t.position.z, 1.8f));
            }
            if (roots.Count == 0) return;
            CampDefinitionSO[] camps = WorldCamps(generated);
            float nearest = Mathf.Max(CampsideNearest, balance.InteractionRadius + 2.5f);
            foreach (var pad in CampPads)
            {
                if (pad.camp >= camps.Length || camps[pad.camp] == null) continue;
                CampDefinitionSO camp = camps[pad.camp];
                List<Transform> mine = new List<Transform>();
                foreach (Transform root in roots)
                    for (int i = 0; i < root.childCount; i++)
                    {
                        Transform node = root.GetChild(i); Vector3 d = node.position - camp.Position;
                        if (Mathf.Abs(d.y) < 3f && new Vector2(d.x, d.z).magnitude < nearest - 0.1f) mine.Add(node);
                    }
                if (mine.Count == 0) continue;
                List<Vector4> blocked = CampKitFootprint(camp);
                foreach (Vector4 s in stones) if ((new Vector3(s.x, s.y, s.z) - camp.Position).magnitude < 25f) blocked.Add(s);
                // walk along the bench (same terrace and depth fraction as the camp): never over the lip or into the back wall
                float theta = AbyssCrater.WidePadTheta(pad.terrace, pad.thetaDeg, 24f, 34f);
                int bowl = AbyssCrater.BowlOfTerrace(pad.terrace);
                float along = !AbyssCrater.IsPlain(bowl) ? 0.5f : pad.fraction >= 0f ? pad.fraction : AbyssCrater.FloorFractionAt(bowl, theta, AbyssCrater.RadiusIn(bowl, AbyssCrater.DropLanding));
                Vector3 Bench(float t) { Vector3 p = AbyssCrater.TerracePoint(pad.terrace, t, along); p.y = camp.Position.y; return p; } // the camp pad is flattened
                Vector3 probe = Bench(theta + 0.001f) - Bench(theta); probe.y = 0f;
                float perRadian = Mathf.Max(1f, probe.magnitude / 0.001f);
                foreach (Transform node in mine)
                {
                    Vector3 best = Vector3.zero; float bestScore = float.MinValue;
                    for (int side = -1; side <= 1; side += 2)
                        for (float metres = nearest; metres <= CampsideFarthest + 1e-3f; metres += CampsideStep)
                        {
                            Vector3 p = Bench(theta + side * metres / perRadian);
                            float clear = float.MaxValue;
                            foreach (Vector4 b in blocked) clear = Mathf.Min(clear, new Vector2(p.x - b.x, p.z - b.z).magnitude - b.w);
                            float score = Mathf.Min(clear, 2.5f) - (metres - nearest) * 0.2f; // clear first, then close to the fire
                            if (score > bestScore) { bestScore = score; best = p; }
                        }
                    float lift = node.position.y - camp.Position.y;
                    node.position = best + Vector3.up * lift;
                    blocked.Add(new Vector4(best.x, best.y, best.z, 1.4f)); // the next node keeps its distance
                    Debug.Log("BATCH9_CAMPSIDE " + camp.CampId + " " + node.name + " at " + node.position + " clearance " + bestScore.ToString("F2"));
                }
            }
        }

        /// <summary>Footprint discs (xyz + radius) of the camp kit, mirroring BuildCampSite's layout.</summary>
        private static List<Vector4> CampKitFootprint(CampDefinitionSO data)
        {
            Vector3 toEdge = data.RopeTop - data.Position; toEdge.y = 0f;
            Vector3 forward = toEdge.sqrMagnitude > 0.25f ? toEdge.normalized : Vector3.forward, right = Vector3.Cross(Vector3.up, forward);
            Vector3 o = data.Position;
            Vector4 Disc(Vector3 p, float r) => new Vector4(p.x, p.y, p.z, r);
            return new List<Vector4>
            {
                Disc(o, 1.2f), Disc(o + right * 1f, 1.1f), Disc(o - right * 1.5f + forward * 0.2f, 0.8f),
                Disc(o - forward * 2.6f - right * 0.8f, 1.6f), Disc(o - forward * 3f + right * 3.2f, 2.6f),
                Disc(data.RopeBottom, 0.9f), Disc(data.SpawnPosition, 0.8f),
            };
        }
    }
}
