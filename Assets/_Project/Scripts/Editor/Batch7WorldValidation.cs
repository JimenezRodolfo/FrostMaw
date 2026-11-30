using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Abyss.Core;
using Abyss.EditorTools.World;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Abyss.EditorTools
{
    /// <summary>Builds the Batch 7 world, validates it (streamed bands, shelves under every gameplay site, grounded ore nodes,
    /// village, atmosphere) and renders review captures to Tools/Validation/Batch7World/.</summary>
    public static class Batch7WorldValidation
    {
        private const string OutFolder = "Tools/Validation/Batch7World";

        /// <summary>Batchmode entry: build (from the saved Batch 6 scene), validate and capture.</summary>
        public static void Run() => Execute(true, true);

        /// <summary>Batchmode entry: full chain rebuild (Batches 1-7) then validate and capture.</summary>
        public static void RunFull() { try { BatchSceneBuilder.BuildBatch6Ready(); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); return; } Execute(true, true); }

        /// <summary>Menu entry: capture the current build without rebuilding.</summary>
        [MenuItem("Tools/Abyss/Capture Batch 7 World")]
        public static void CaptureFromMenu() => Execute(false, false);

        private static void Execute(bool build, bool exit)
        {
            StringBuilder report = new StringBuilder();
            try
            {
                Directory.CreateDirectory(OutFolder);
                if (build) { AssetDatabase.Refresh(); BatchSceneBuilder.BuildBatch7WorldFromBatch6(); }
                else { BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare(); } // captures and checks need the terrain grid
                Scene scene = EditorSceneManager.OpenScene(BatchSceneBuilder.Batch7ScenePath, OpenSceneMode.Single);
                AbyssLayerManager manager = Object.FindAnyObjectByType<AbyssLayerManager>();
                SerializedProperty segments = new SerializedObject(manager).FindProperty("segments");
                int crater = 0;
                for (int i = 0; i < segments.arraySize; i++)
                {
                    string path = segments.GetArrayElementAtIndex(i).FindPropertyRelative("scenePath").stringValue;
                    if (path.StartsWith(BatchSceneBuilder.WorldSegmentsV2Path, StringComparison.Ordinal)) { crater++; EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); }
                }
                if (crater != AbyssWorldGenerator.BandCount) throw new InvalidOperationException("Expected " + AbyssWorldGenerator.BandCount + " crater bands, found " + crater);
                Physics.SyncTransforms();
                int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer) | 1;
                bool Grounded(Vector3 p, float below) => Physics.Raycast(p + Vector3.up * 0.6f, Vector3.down, below + 0.6f, mask, QueryTriggerInteraction.Ignore);

                // gameplay sites
                ExpeditionController expedition = Object.FindAnyObjectByType<ExpeditionController>(FindObjectsInactive.Include);
                for (int c = 0; expedition.GetCamp(c) != null; c++)
                {
                    CampDefinitionSO camp = expedition.GetCamp(c); // the scene's camps (Batch 7 moves layers 1-2 onto terraces)
                    if (camp.SpawnPosition.y > AbyssCrater.BottomY && !Grounded(camp.SpawnPosition, 1.2f)) throw new InvalidOperationException("Camp " + c + " spawn has no ground at " + camp.SpawnPosition);
                }
                foreach (string pad in new[] { "WildlifeEncounter_1", "WildlifeEncounter_2", "WildlifeEncounter_3", "WildlifeEncounter_4", "TitanEncounter_1", "TitanEncounter_2", "TitanEncounter_3", "TitanEncounter_4", "BlindEncounter", "WildlifeEncounter_5", "TitanEncounter_5" })
                {
                    GameObject root = GameObject.Find(pad);
                    if (root == null && pad.EndsWith("_5")) continue;
                    if (root == null) throw new InvalidOperationException(pad + " is missing.");
                    if (AbyssCrater.RadiusOf(root.transform.position) < 30f && root.transform.position.y > AbyssCrater.BottomY && !pad.EndsWith("_1")) report.AppendLine(pad + " still near the old shaft");
                    if (!Grounded(root.transform.position + Vector3.up * 0.3f, 1.5f)) throw new InvalidOperationException(pad + " pad has no terrain under it.");
                }
                int ledges = 0; // walkable spiral route: every terrace has ground beside its ramp down from the village
                for (int k = 0; k < AbyssCrater.TerraceY.Length; k++)
                {
                    float theta = AbyssCrater.SpiralRampDeg(k + 1) * Mathf.Deg2Rad;
                    Vector3 p = AbyssWorldGenerator.TerraceVertex(k, AbyssCrater.WidePadTheta(k, AbyssCrater.SpiralRampDeg(k + 1), 10f), 0.5f);
                    if (!Grounded(p + Vector3.up * 0.3f, 1.5f)) throw new InvalidOperationException("Terrace " + k + " has no ground near its ramp at " + p);
                    ledges++;
                }
                // layers are separate: every floor is closed and every cavern has its roof
                for (int b = 0; b < 2; b++) // the gorge and the jungle end on closed floors
                    for (int i = 0; i < 36; i++)
                    {
                        float theta = i * 10f * Mathf.Deg2Rad, fraction = 0.15f + 0.07f * ((i * 7) % 10);
                        Vector3 p = AbyssWorldGenerator.TerraceVertex(AbyssCrater.Bowls[b].Floor, theta, fraction);
                        if (!Physics.Raycast(p + Vector3.up * 20f, Vector3.down, out RaycastHit hit, 40f, mask, QueryTriggerInteraction.Ignore) || hit.point.y < p.y - 6f)
                            throw new InvalidOperationException("Floor of layer " + (b + 1) + " is open at " + p);
                    }
                for (int b = 1; b < AbyssCrater.Bowls.Length; b++) // every cavern keeps its roof (the Garden's has one hole, above the flowers)
                    for (int i = 0; i < 36; i++)
                    {
                        float theta = i * 10f * Mathf.Deg2Rad;
                        int k = Mathf.Min(AbyssCrater.Bowls[b].First + 1 + i % 4, AbyssCrater.Bowls[b].Floor);
                        Vector3 below = AbyssCrater.TerracePoint(k, theta, 0.5f);
                        if (b >= 3 && new Vector2(below.x - AbyssCrater.DropLandingOf(b - 3).x, below.z - AbyssCrater.DropLandingOf(b - 3).z).magnitude < 34f) continue; // the hole of the layer above
                        if (!Physics.Raycast(below + Vector3.up * 2f, Vector3.up, out RaycastHit roof, 620f, mask, QueryTriggerInteraction.Ignore) || roof.point.y > AbyssCrater.Bowls[b].CeilingY + 12f)
                            throw new InvalidOperationException("Roof of layer " + (b + 1) + " is open above " + below);
                    }
                // the caves: floor all the way, headroom, walkable grade, both mouths open
                int mawSteps = 0; float longest = 0f, steepest = 0f;
                foreach (MawPassage passage in MawPassage.All)
                {
                    longest = Mathf.Max(longest, passage.Length);
                    for (int i = 0; i < passage.Path.Count; i += 2, mawSteps++)
                    {
                        Vector3 p = passage.Path[i];
                        if (!Physics.Raycast(p + Vector3.up, Vector3.down, 2.2f, 1 << Constants.GroundLayer, QueryTriggerInteraction.Ignore)) throw new InvalidOperationException("Passage " + passage.Index + " floor missing at " + p);
                        if (Physics.Raycast(p + Vector3.up * 0.6f, Vector3.up, 4.5f, mask, QueryTriggerInteraction.Ignore)) throw new InvalidOperationException("Passage " + passage.Index + " blocked overhead at " + p);
                        if (i + 2 < passage.Path.Count) { Vector3 d = passage.Path[i + 2] - p; steepest = Mathf.Max(steepest, Mathf.Atan2(Mathf.Abs(d.y), new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg); }
                    }
                    if (passage.Length > 150f) throw new InvalidOperationException("Passage " + passage.Index + " is too long: " + passage.Length);
                    foreach ((Vector3 foot, Vector3 into) in new[] { (passage.Entrance, passage.EntranceInto), (passage.Exit, passage.ExitInto) })
                        if (Physics.Raycast(foot - into * 3f + Vector3.up * (passage.IsBreach ? 8f : 1.6f), into, 9f, mask, QueryTriggerInteraction.Ignore)) // the pass climbs: look over its rising floor
                            throw new InvalidOperationException("Passage " + passage.Index + " mouth blocked at " + foot);
                }
                if (steepest > 40f) throw new InvalidOperationException("A passage is too steep to walk: " + steepest);
                // the plains: no big drops, and every sand mountain can be walked
                foreach (int plain in new[] { 2, 4 })
                {
                    Vector2 slope = AbyssWorldGenerator.SlopeStats(AbyssCrater.Bowls[plain].Floor, 42f);
                    report.AppendLine("plain of layer " + (plain + 1) + ": " + (slope.x * 100f).ToString("F2") + "% of facets over 42 deg, steepest " + slope.y.ToString("F1"));
                    if (slope.x > 0.012f) throw new InvalidOperationException("The plain of layer " + (plain + 1) + " is too steep to walk: " + slope);
                }
                foreach (FixedRope rope in Object.FindObjectsByType<FixedRope>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (rope.name.StartsWith("DropRope_", StringComparison.Ordinal) && rope.Top.y - rope.Bottom.y < 20f) throw new InvalidOperationException(rope.name + " does not span its sinkhole.");
                // the cave systems of the Prism Caverns: floor, headroom and walkable grade along every tunnel
                float caveSteepest = 0f; int caveProbes = 0;
                foreach (CaveTunnel tunnel in CaveNetwork.Tunnels)
                    for (int i = 0; i < tunnel.Path.Count; i += 2, caveProbes++)
                    {
                        Vector3 p = tunnel.Path[i];
                        if (!Physics.Raycast(p + Vector3.up, Vector3.down, 2.4f, 1 << Constants.GroundLayer, QueryTriggerInteraction.Ignore)) throw new InvalidOperationException("Cave floor missing at " + p);
                        if (Physics.Raycast(p + Vector3.up * 0.6f, Vector3.up, out RaycastHit lid, 3.6f, mask, QueryTriggerInteraction.Ignore)) report.AppendLine("low cave ceiling at " + p + " by " + lid.collider.name + " at " + lid.distance.ToString("F1"));
                        if (i + 1 < tunnel.Path.Count) { Vector3 d = tunnel.Path[i + 1] - p; caveSteepest = Mathf.Max(caveSteepest, Mathf.Atan2(Mathf.Abs(d.y), new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg); } // one step: a chord across a bend would overstate the grade
                    }
                if (CaveNetwork.Systems < 15) throw new InvalidOperationException("Too few cave systems: " + CaveNetwork.Systems);
                if (caveSteepest > 42f) throw new InvalidOperationException("A cave tunnel is too steep to walk: " + caveSteepest);
                report.AppendLine("cave systems " + CaveNetwork.Systems + ", grottoes " + CaveNetwork.Grottoes + ", tunnels " + CaveNetwork.Tunnels.Count + ", chambers " + CaveNetwork.Rooms.Count + ", cave triangles " + CaveNetwork.CaveTriangles + ", uncovered facets " + CaveNetwork.UncoveredFacets + ", steepest " + Mathf.RoundToInt(caveSteepest) + " deg, " + caveProbes + " probes");
                for (int drop = 0; drop < 3; drop++)
                    if (!Physics.Raycast(AbyssCrater.DropLandingOf(drop) + Vector3.up * 14f, Vector3.down, 28f, 1 << Constants.GroundLayer, QueryTriggerInteraction.Ignore)) throw new InvalidOperationException("No ground under landing bed " + drop);
                // the Dark Pulse: the altar stands on solid ground beside the open pit, and the pit drops below the end of the world
                Vector3 altarCentre = BatchSceneBuilder.AltarCentre, pitAxis = BatchSceneBuilder.PitCentre;
                if (!Physics.Raycast(altarCentre + Vector3.up * 4f, Vector3.down, 8f, mask, QueryTriggerInteraction.Ignore)) throw new InvalidOperationException("The Guardian's altar has no ground at " + altarCentre);
                if (!Physics.Raycast(new Vector3(pitAxis.x, AbyssCrater.HeartThroatTopY + 8f, pitAxis.z), Vector3.down, out RaycastHit pitFloor, 220f, mask, QueryTriggerInteraction.Ignore) || pitFloor.point.y > -3000f)
                    throw new InvalidOperationException("The final pit is blocked above the end of the world at " + pitAxis);
                GameObject guardianActor = GameObject.Find("HeartbeatGuardian");
                if (guardianActor == null || !Grounded(guardianActor.transform.position + Vector3.up * 0.3f, 1.5f)) throw new InvalidOperationException("The Guardian has no ground under it.");
                report.AppendLine("dark pulse: altar " + altarCentre + ", pit floor " + pitFloor.point.y.ToString("F1") + ", guardian " + guardianActor.transform.position);
                ThirdPersonClimbController player = Object.FindAnyObjectByType<ThirdPersonClimbController>(FindObjectsInactive.Include);
                if (!Grounded(player.transform.position, 1f)) throw new InvalidOperationException("Hub spawn has no ground.");

                // resources
                Dictionary<string, int> nodes = new Dictionary<string, int>();
                int floating = 0;
                foreach (ExtractableNode node in Object.FindObjectsByType<ExtractableNode>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (!node.name.StartsWith("Node_", StringComparison.Ordinal)) continue;
                    string id = node.name.Substring(5, node.name.LastIndexOf('_') - 5);
                    nodes[id] = nodes.TryGetValue(id, out int n) ? n + 1 : 1;
                    if (!Grounded(node.transform.position + Vector3.up * 0.3f, 1.6f)) { floating++; report.AppendLine("floating node " + node.name + " " + node.transform.position); }
                }
                int Count(string id) => nodes.TryGetValue(id, out int n) ? n : 0;
                if (Count("quartz") < 15 || Count("layer_1_relic") < 3 || Count("layer_2_relic") < 4 || Count("herb") < 15 || Count("resin") < 5 || Count("chitin") < 15 || Count("layer_3_relic") < 3 || Count("crystal") < 15 || Count("crystal_shard") < 10 || Count("layer_4_relic") < 3)
                    throw new InvalidOperationException("Too few crater resources: " + string.Join(", ", nodes));
                if (floating > 0) throw new InvalidOperationException(floating + " resource nodes float above the terrain.");

                // streaming content
                int cells = 0, instances = 0, detail = 0;
                foreach (ProximityCell cell in Object.FindObjectsByType<ProximityCell>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    cells++; instances += cell.InstanceCount;
                    if (cell.Content != null) { detail++; if (cell.Content.activeSelf) throw new InvalidOperationException(cell.name + " detail must start inactive."); }
                    foreach (InstanceBatch batch in cell.Batches) if (batch.mesh == null || batch.material == null || batch.matrices.Length > 1023) throw new InvalidOperationException(cell.name + " has an invalid batch.");
                }
                if (instances < 8000) throw new InvalidOperationException("Too few scattered props: " + instances);

                // village and atmosphere
                int buildings = 0;
                foreach (MeshCollider mc in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (mc.transform.parent != null && mc.transform.parent.parent != null && mc.transform.parent.parent.name == "FrostpineVillage" || (mc.transform.parent != null && mc.transform.parent.name == "FrostpineVillage")) buildings++;
                if (buildings < 20) throw new InvalidOperationException("Village buildings missing colliders: " + buildings);
                AbyssAtmosphere atmosphere = Object.FindAnyObjectByType<AbyssAtmosphere>();
                if (atmosphere == null || Object.FindAnyObjectByType<ProximityStreamer>() == null) throw new InvalidOperationException("Missing atmosphere or proximity streamer.");
                AbyssAtmosphere.Profile gorge = atmosphere.Sample(-200f), canopy = atmosphere.Sample(-450f), basin = atmosphere.Sample(-950f), caverns = atmosphere.Sample(-1500f);
                if (gorge.blizzard < 0.5f || gorge.snow < 0.5f || canopy.rain < 0.5f || canopy.wetness < 0.5f || basin.sand < 0.5f || caverns.spores < 0.3f) throw new InvalidOperationException("Layer weather profiles are wrong.");

                foreach (StreamedBandProxy far in Object.FindObjectsByType<StreamedBandProxy>(FindObjectsSortMode.None)) far.Refresh(); // every band is open here: no silhouettes over real terrain
                int shots = Capture(atmosphere);
                string summary = "PASS: " + crater + " crater bands, " + cells + " proximity cells (" + detail + " with detail), " + instances + " instanced props, " + ledges + " walkable terraces, " + MawPassage.All.Count + " caves (longest " + Mathf.RoundToInt(longest) + " m, steepest " + Mathf.RoundToInt(steepest) + " deg, " + mawSteps + " floor probes), "
                    + buildings + " village colliders, nodes " + string.Join(", ", nodes) + ", flipped tris " + AbyssWorldGenerator.FlippedTriangles + ", " + shots + " captures";
                File.WriteAllText(Path.Combine(OutFolder, "validation.txt"), summary + "\n" + report);
                Debug.Log(summary);
                if (exit) EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Directory.CreateDirectory(OutFolder);
                File.WriteAllText(Path.Combine(OutFolder, "validation.txt"), "FAIL: " + exception + "\n" + report);
                if (exit) EditorApplication.Exit(1);
            }
        }

        /// <summary>Batchmode diagnostic: lists large flat renderers around the hub plaza.</summary>
        public static void Diagnose()
        {
            EditorSceneManager.OpenScene(BatchSceneBuilder.Batch7ScenePath, OpenSceneMode.Single);
            StringBuilder sb = new StringBuilder();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Bounds b = r.bounds;
                if (b.center.y < -3f || b.center.y > 8f || b.size.magnitude < 3f || (new Vector2(b.center.x, b.center.z) - new Vector2(0f, AbyssCrater.HubOffsetZ + 17f)).magnitude > 30f) continue; // large objects around the plaza
                string path = r.name; for (Transform t = r.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
                sb.AppendLine(path + " size " + b.size + " centre " + b.center + " mat " + (r.sharedMaterial != null ? r.sharedMaterial.name : "-"));
            }
            Directory.CreateDirectory(OutFolder); File.WriteAllText(Path.Combine(OutFolder, "diagnose.txt"), sb.ToString());
            EditorApplication.Exit(0);
        }

        /// <summary>Validates and captures the saved world without rebuilding it (meshes rebuilt in the same session keep stale GPU data).</summary>
        public static void CaptureOnly() => Execute(false, true);

        /// <summary>Lays out the cave network alone and reports it (no world build).</summary>
        public static void DiagnoseCaves()
        {
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare();
            string rejected = CaveNetwork.Rejected;
            Debug.Log("CAVES systems " + CaveNetwork.Systems + " tunnels " + CaveNetwork.Tunnels.Count + " rooms " + CaveNetwork.Rooms.Count + " rejected: " + rejected.Substring(0, Mathf.Min(700, rejected.Length)));
            EditorApplication.Exit(0);
        }

        /// <summary>Probes every cave tunnel and chamber from inside: rays fan out across each tunnel section and around each hall.
        /// A ray that hits nothing (raycasts ignore back faces) means a hole or an inverted face the explorer can walk through.</summary>
        /// <summary>Explains the first cave probe misses: what a back-face-aware ray meets and the cave field along it.</summary>
        public static void DiagnoseCaveHoles()
        {
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare();
            EditorSceneManager.OpenScene(BatchSceneBuilder.Batch7ScenePath, OpenSceneMode.Single);
            for (int band = 11; band <= 18; band++) EditorSceneManager.OpenScene(BatchSceneBuilder.WorldSegmentsV2Path + "crater_band_" + band + ".unity", OpenSceneMode.Additive);
            Physics.SyncTransforms();
            int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer);
            StringBuilder report = new StringBuilder();
            int found = 0;
            for (int t = 0; t < CaveNetwork.Tunnels.Count && found < 8; t++)
            {
                CaveTunnel tunnel = CaveNetwork.Tunnels[t];
                for (int i = 3; i < tunnel.Path.Count - 3 && found < 8; i += 3)
                {
                    Vector3 along = (tunnel.Path[i + 1] - tunnel.Path[i - 1]).normalized, side = Vector3.Cross(Vector3.up, along).normalized, up = Vector3.Cross(along, side).normalized;
                    Vector3 centre = tunnel.Path[i] + Vector3.up * 3.2f * tunnel.Scale;
                    for (int r = 0; r < 12; r++)
                    {
                        float a = r / 12f * Mathf.PI * 2f;
                        Vector3 dir = (side * Mathf.Cos(a) + up * Mathf.Sin(a)).normalized;
                        if (Physics.Raycast(centre, dir, 8f * tunnel.Scale, mask, QueryTriggerInteraction.Ignore)) continue;
                        found++;
                        report.AppendLine("MISS tunnel " + t + " path " + i + "/" + tunnel.Path.Count + " mouth " + tunnel.HasMouth + " centre " + centre.ToString("F1") + " dir " + dir.ToString("F2") + " | at centre " + CaveNetwork.Describe(centre));
                        Physics.queriesHitBackfaces = true;
                        RaycastHit[] hits = Physics.RaycastAll(centre, dir, 40f, ~0, QueryTriggerInteraction.Ignore);
                        Physics.queriesHitBackfaces = false;
                        foreach (RaycastHit h in hits) report.AppendLine("   hit " + h.collider.name + " layer " + h.collider.gameObject.layer + " d " + h.distance.ToString("F1") + (Vector3.Dot(h.normal, dir) > 0f ? " BACKFACE" : " front"));
                        for (float d = 0f; d <= 24f; d += 2f) report.AppendLine("   d " + d + ": " + CaveNetwork.Describe(centre + dir * d) + " depthInRock " + AbyssWorldGenerator.DepthInRock(3, centre + dir * d).ToString("F1"));
                        break;
                    }
                }
            }
            foreach (CaveTunnel tunnel in CaveNetwork.Tunnels) // the floor check of the build, explained
                for (int i = 0; i < tunnel.Path.Count; i += 2)
                {
                    Vector3 p = tunnel.Path[i];
                    if (Physics.Raycast(p + Vector3.up, Vector3.down, 2.4f, 1 << Constants.GroundLayer, QueryTriggerInteraction.Ignore)) continue;
                    report.AppendLine("FLOOR tunnel " + CaveNetwork.Tunnels.IndexOf(tunnel) + " path " + i + "/" + tunnel.Path.Count + " mouth " + tunnel.HasMouth + " at " + p.ToString("F2") + " foot " + tunnel.Foot.ToString("F1"));
                    Physics.queriesHitBackfaces = true;
                    foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 6f, Vector3.down, 14f, ~0, QueryTriggerInteraction.Ignore))
                        report.AppendLine("   hit " + h.collider.name + " layer " + h.collider.gameObject.layer + " y " + h.point.y.ToString("F2") + " n " + h.normal.ToString("F2"));
                    Physics.queriesHitBackfaces = false;
                    for (float d = 3f; d >= -3f; d -= 0.5f) report.AppendLine("   dy " + d + ": " + CaveNetwork.Describe(p + Vector3.up * d));
                    if (++found > 14) break;
                }
            File.WriteAllText("Tools/Validation/Batch7World/cave_holes.txt", report.ToString());
            EditorApplication.Exit(0);
        }

        public static void ProbeCaves()
        {
            BatchSceneBuilder.RegisterWorldFlats(); AbyssWorldGenerator.Prepare();
            EditorSceneManager.OpenScene(BatchSceneBuilder.Batch7ScenePath, OpenSceneMode.Single);
            for (int band = 11; band <= 18; band++) EditorSceneManager.OpenScene(BatchSceneBuilder.WorldSegmentsV2Path + "crater_band_" + band + ".unity", OpenSceneMode.Additive);
            Physics.SyncTransforms();
            int mask = (1 << Constants.GroundLayer) | (1 << Constants.ClimbableLayer);
            StringBuilder report = new StringBuilder();
            int rays = 0, misses = 0, tunnelsWithHoles = 0;
            for (int t = 0; t < CaveNetwork.Tunnels.Count; t++)
            {
                CaveTunnel tunnel = CaveNetwork.Tunnels[t];
                int holes = 0; string first = string.Empty;
                for (int i = 3; i < tunnel.Path.Count - 3; i += 3)
                {
                    Vector3 along = (tunnel.Path[i + 1] - tunnel.Path[i - 1]).normalized, side = Vector3.Cross(Vector3.up, along).normalized, up = Vector3.Cross(along, side).normalized;
                    Vector3 centre = tunnel.Path[i] + Vector3.up * 3.2f * tunnel.Scale;
                    for (int r = 0; r < 12; r++)
                    {
                        float a = r / 12f * Mathf.PI * 2f;
                        Vector3 dir = (side * Mathf.Cos(a) + up * Mathf.Sin(a)).normalized;
                        rays++;
                        if (Physics.Raycast(centre, dir, 8f * tunnel.Scale, mask, QueryTriggerInteraction.Ignore)) continue;
                        misses++; holes++;
                        if (first.Length == 0) first = "path " + i + "/" + tunnel.Path.Count + " at " + centre.ToString("F1") + " dir " + dir.ToString("F2");
                    }
                }
                if (holes > 0) { tunnelsWithHoles++; report.AppendLine("tunnel " + t + (tunnel.HasMouth ? " mouth" : " gallery") + " scale " + tunnel.Scale.ToString("F2") + " misses " + holes + ": " + first); }
            }
            int roomsWithHoles = 0;
            for (int r = 0; r < CaveNetwork.Rooms.Count; r++)
            {
                CaveRoom room = CaveNetwork.Rooms[r];
                int holes = 0; string first = string.Empty;
                for (int e = 0; e < 3; e++)
                    for (int s = 0; s < 24; s++)
                    {
                        float a = s / 24f * Mathf.PI * 2f, lift = e * 0.35f;
                        Vector3 dir = new Vector3(Mathf.Cos(a), lift, Mathf.Sin(a)).normalized, origin = room.Centre + Vector3.up * 2.5f;
                        rays++;
                        if (Physics.Raycast(origin, dir, room.Radius * 1.4f + 120f, mask, QueryTriggerInteraction.Ignore)) continue;
                        misses++; holes++;
                        if (first.Length == 0) first = "dir " + dir.ToString("F2");
                    }
                if (holes > 0) { roomsWithHoles++; report.AppendLine("room " + r + " radius " + room.Radius.ToString("F0") + " doors " + room.Doors.Count + " misses " + holes + ": centre " + room.Centre.ToString("F1") + " " + first); }
            }
            report.Insert(0, "CAVE PROBE: " + rays + " rays, " + misses + " misses; tunnels with holes " + tunnelsWithHoles + "/" + CaveNetwork.Tunnels.Count + ", rooms with holes " + roomsWithHoles + "/" + CaveNetwork.Rooms.Count + "\n");
            File.WriteAllText("Tools/Validation/Batch7World/cave_probe.txt", report.ToString());
            EditorApplication.Exit(0);
        }

        /// <summary>Lists every collider along the axis of the Garden's funnel above the Dark Pulse's landing bed (diagnostics).</summary>
        public static void DiagnoseHeartLanding()
        {
            EditorSceneManager.OpenScene(BatchSceneBuilder.Batch7ScenePath, OpenSceneMode.Single);
            EditorSceneManager.OpenScene(BatchSceneBuilder.WorldSegmentsV2Path + "crater_band_24.unity", OpenSceneMode.Additive);
            Physics.SyncTransforms();
            Vector3 landing = AbyssCrater.DropLandingOf(2);
            System.Text.StringBuilder report = new System.Text.StringBuilder("landing " + landing.ToString("F2") + "\n");
            foreach (RaycastHit hit in Physics.RaycastAll(landing + Vector3.up * 40f, Vector3.down, 80f, ~0, QueryTriggerInteraction.Collide))
                report.AppendLine("hit " + hit.collider.name + " layer " + hit.collider.gameObject.layer + " trigger " + hit.collider.isTrigger + " y " + hit.point.y.ToString("F2") + " parent " + (hit.collider.transform.parent != null ? hit.collider.transform.parent.name : "-"));
            foreach (Collider c in Physics.OverlapSphere(landing + Vector3.up * 6f, 3f, ~0, QueryTriggerInteraction.Collide))
                report.AppendLine("near " + c.name + " layer " + c.gameObject.layer + " trigger " + c.isTrigger + " bounds " + c.bounds.ToString("F1"));
            Bounds column = new Bounds(new Vector3(landing.x, -2430f, landing.z), new Vector3(6f, 60f, 6f));
            EditorSceneManager.OpenScene(BatchSceneBuilder.Batch6ScenePath, OpenSceneMode.Single);
            foreach (Collider c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.bounds.Intersects(column)) report.AppendLine("batch6 " + c.name + " under " + (c.transform.parent != null ? c.transform.parent.name : "-") + " layer " + c.gameObject.layer + " active " + c.gameObject.activeInHierarchy + " bounds " + c.bounds.ToString("F1"));
            File.WriteAllText("Tools/Validation/Batch7World/heart_landing.txt", report.ToString());
            EditorApplication.Exit(0);
        }

        private static (string name, Vector3 eye, Vector3 target) SandfallView()
        {
            Vector3 fall = AbyssCrater.TerracePoint(17, 0f, 1f) + Vector3.up * 40f;
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (r.name.StartsWith("sandfall_", StringComparison.Ordinal) && !r.name.EndsWith("_cell", StringComparison.Ordinal) && r.bounds.size.y > 70f) { fall = r.bounds.center; break; }
            Vector3 toAxis = AbyssCrater.Bowls[2].Center - fall; toAxis.y = 0f;
            return ("basin_sandfall", fall + toAxis.normalized * 95f + Vector3.down * 30f, fall);
        }

        private static int Capture(AbyssAtmosphere atmosphere)
        {
            (string name, Vector3 eye, Vector3 target) CaveFromAcross(int index) // how a cave mouth reads from out over the shaft
            {
                CaveTunnel t = CaveNetwork.Tunnels[index];
                while (!t.HasMouth) t = CaveNetwork.Tunnels[++index % CaveNetwork.Tunnels.Count];
                return ("cave_far_" + index, t.Foot - t.Into * 95f + Vector3.up * 28f, t.Foot + Vector3.up * 8f);
            }
            (string name, Vector3 eye, Vector3 target) Over(string name, int terrace, float deg, float fraction, float back, float up, float aheadDeg, int aheadTerrace)
            {
                float theta = deg * Mathf.Deg2Rad;
                Vector3 at = AbyssCrater.TerracePoint(terrace, theta, fraction), dir = AbyssCrater.Direction(theta);
                Vector3 eye = at - dir * back + Vector3.up * up;
                return (name, eye, AbyssCrater.TerracePoint(aheadTerrace, aheadDeg * Mathf.Deg2Rad, 0.5f));
            }
            Vector3 hub = Vector3.forward * AbyssCrater.HubOffsetZ;
            MawPassage maw = MawPassage.All[0], ember = MawPassage.All[1];
            Vector3 sink = AbyssCrater.Bowls[2].Center + Vector3.up * AbyssCrater.PlainY(2), sandBed = AbyssCrater.DropLandingOf(0);
            Vector3 mawSide = Vector3.Cross(Vector3.up, maw.EntranceInto).normalized;
            Vector3 roofDir = AbyssCrater.Direction((AbyssCrater.Passages[0].ExitDeg + 60f) * Mathf.Deg2Rad);
            Vector3 cavernEye = AbyssCrater.Bowls[1].Center + roofDir * 300f + Vector3.up * (AbyssCrater.Bowls[1].CeilingY - 20f); // in the open air under the roof, above the treetops
            Lake lake = AbyssCrater.Lakes.Find(l => AbyssCrater.LayerAt(l.Centre.y) == 2 && !AbyssCrater.IsFloor(l.Terrace));
            Vector3 lakeCentre = AbyssCrater.LakeCentre(lake), lakeDir = AbyssCrater.Direction(lake.Theta);
            (string name, Vector3 eye, Vector3 target)[] views =
            {
                ("village", hub + new Vector3(60f, 35f, -6f), hub + new Vector3(0f, 4f, 55f)),
                ("village_forest", hub + new Vector3(10f, 70f, 230f), hub + new Vector3(0f, 0f, 40f)),
                ("plaza", hub + new Vector3(14f, 6f, 6f), hub + new Vector3(0f, 3f, 30f)),
                ("rim_into_abyss", hub + new Vector3(0f, 8f, 20f), new Vector3(0f, -160f, 250f)),
                Over("descent_ramp", 0, AbyssCrater.SpiralRampDeg(0) + 6f, 0.6f, 18f, 8f, AbyssCrater.SpiralRampDeg(1), 1),
                Over("gorge_camp1", 1, 66f, 0.55f, 32f, 14f, 90f, 2),
                Over("titan_gorge", 3, 150f, 0.5f, 34f, 16f, 150f, 3),
                Over("canopy_goblets", 8, -140f, 0.05f, 8f, 18f, -120f, 10),
                ("canopy_lake_fall", lakeCentre - lakeDir * 30f + Vector3.up * 14f, lakeCentre + lakeDir * 20f + Vector3.down * 30f),
                Over("canopy_overview", 8, 170f, 0.1f, 5f, 20f, -170f, 10),
                ("plateau_forest", hub + new Vector3(-150f, 40f, 120f), hub + new Vector3(-260f, 0f, 230f)),
                ("gorge_floor", AbyssCrater.TerracePoint(6, 150f * Mathf.Deg2Rad, 0.8f) + Vector3.up * 28f, AbyssCrater.TerracePoint(6, 0f, 0f)),
                ("maw_entrance", maw.Entrance - maw.EntranceInto * 22f + mawSide * 5f + Vector3.up * 3.2f, maw.Entrance + maw.EntranceInto * 4f + Vector3.up * 2.2f),
                ("maw_inside", maw.Path[6] + Vector3.up * 2.2f, maw.Path[16] + Vector3.up * 1.6f),
                ("maw_spiral", maw.Path[maw.Path.Count / 2] + Vector3.up * 2.2f, maw.Path[maw.Path.Count / 2 + 8] + Vector3.up * 1.4f),
                ("cavern_from_maw", maw.Exit - maw.ExitInto * 2f + Vector3.up * 2.5f, maw.Exit - maw.ExitInto * 70f + Vector3.down * 18f),
                ("cavern_roof", cavernEye, cavernEye + Vector3.up * 16f - roofDir * 60f),
                ("jungle_gate", ember.Entrance - ember.EntranceInto * 30f + Vector3.up * 5f, ember.Exit + Vector3.up * 8f),
                ("pass_inside", ember.Path[2] + Vector3.up * 5f, ember.Path[ember.Path.Count - 1] - ember.ExitInto * 40f + Vector3.up * 2f),
                ("basin_from_cave", ember.Exit - ember.ExitInto * 20f + Vector3.down * 2f + Vector3.up * 6f, ember.Exit - ember.ExitInto * 240f + Vector3.down * 110f),
                ("basin_dunes", AbyssCrater.TerracePoint(14, 2.4f, 0.55f) + Vector3.up * 26f, AbyssCrater.TerracePoint(14, 2.4f, 0.2f) + Vector3.up * 4f),
                ("basin_ridge", AbyssCrater.TerracePoint(14, -1.2f, 0.45f) + Vector3.up * 12f, AbyssCrater.TerracePoint(14, -0.8f, 0.7f) + Vector3.up * 8f),
                ("basin_oasis", AbyssCrater.TerracePoint(14, 2.2f, 0.25f) + Vector3.up * 16f, AbyssCrater.TerracePoint(14, 0f, 0f)),
                ("basin_pyramids", AbyssCrater.TerracePoint(14, (AbyssCrater.Passages[1].ExitDeg + 180f) * Mathf.Deg2Rad, 0.3f) + Vector3.up * 22f, AbyssCrater.TerracePoint(14, (AbyssCrater.Passages[1].ExitDeg + 180f) * Mathf.Deg2Rad, 0.58f) + Vector3.up * 18f),
                SandfallView(),
                ("basin_sinkhole", sink + new Vector3(58f, 20f, 40f), sink + Vector3.down * 14f),
                ("prism_sandbed", sandBed + new Vector3(30f, 16f, 22f), sandBed + Vector3.up * 3f),
                Over("prism_terraces", 20, AbyssCrater.Passages[2].ExitDeg + 100f, 0.6f, 26f, 14f, AbyssCrater.Passages[2].ExitDeg + 125f, 22),
                ("prism_throat", AbyssCrater.TerracePoint(22, 1.2f, 0.75f) + Vector3.up * 18f, AbyssCrater.Bowls[3].Center + Vector3.up * AbyssCrater.ThroatTopY),
                ("cave_mouth", CaveNetwork.Tunnels[0].Foot - CaveNetwork.Tunnels[0].Into * 18f + Vector3.up * 5f, CaveNetwork.Tunnels[0].Foot + Vector3.up * 3f),
                ("cave_tunnel", CaveNetwork.Tunnels[0].Path[5] + Vector3.up * 2f, CaveNetwork.Tunnels[0].Path[Mathf.Min(14, CaveNetwork.Tunnels[0].Path.Count - 1)] + Vector3.up * 1.6f),
                ("cave_chamber", CaveNetwork.Rooms[0].Centre + new Vector3(CaveNetwork.Rooms[0].Radius * 0.7f, 3f, 0f), CaveNetwork.Rooms[0].Centre + new Vector3(-CaveNetwork.Rooms[0].Radius, 3f, 2f)),
                ("garden_landing", AbyssCrater.DropLanding + new Vector3(32f, 18f, 26f), AbyssCrater.DropLanding + Vector3.up * 3f),
                ("garden_hole", AbyssCrater.DropLanding + new Vector3(18f, 4f, 14f), new Vector3(AbyssCrater.DropLanding.x, AbyssCrater.CollarY, AbyssCrater.DropLanding.z)),
                ("garden_meadow", AbyssCrater.DropLanding + Vector3.up * 26f, new Vector3(0f, AbyssCrater.PlainY(4), 0f)),
                Over("garden_terraces", 23, AbyssCrater.Passages[3].ExitDeg + 120f, 0.7f, 34f, 18f, AbyssCrater.Passages[3].ExitDeg + 150f, 23),
                ("garden_floor", AbyssCrater.TerracePoint(23, 1.1f, 0.5f) + Vector3.up * 24f, AbyssCrater.TerracePoint(23, 1.1f, 0.12f)),
                ("garden_eye", AbyssCrater.TerracePoint(23, 2f, 0.5f) + Vector3.up * 13f, AbyssCrater.TerracePoint(23, 2.25f, 0.32f) + Vector3.up * 5f),
                ("cave_mouth_near", CaveNetwork.Tunnels[0].Foot - CaveNetwork.Tunnels[0].Into * 40f + Vector3.up * 9f, CaveNetwork.Tunnels[0].Foot + Vector3.up * 6f),
                CaveFromAcross(0), CaveFromAcross(CaveNetwork.Tunnels.Count / 3), CaveFromAcross(CaveNetwork.Tunnels.Count * 2 / 3),
                ("cave_chamber_far", CaveNetwork.Rooms[2].Centre + new Vector3(CaveNetwork.Rooms[2].Radius * 0.85f, 5f, 0f), CaveNetwork.Rooms[2].Centre + new Vector3(-CaveNetwork.Rooms[2].Radius, 6f, 3f)),
                ("heart_landing", AbyssCrater.DropLandingOf(2) + new Vector3(30f, 16f, 24f), AbyssCrater.DropLandingOf(2) + Vector3.up * 3f),
                ("heart_overview", AbyssCrater.TerracePoint(24, (AbyssCrater.Passages[4].ExitDeg + 25f) * Mathf.Deg2Rad, 0.15f) + Vector3.up * 8f, AbyssCrater.Bowls[AbyssCrater.HeartBowl].Center + Vector3.up * -2700f),
                Over("heart_terraces", 26, AbyssCrater.Passages[4].ExitDeg + 60f, 0.6f, 30f, 12f, AbyssCrater.Passages[4].ExitDeg + 85f, 27),
                ("heart_altar", BatchSceneBuilder.AltarCentre - (BatchSceneBuilder.PitCentre - new Vector3(BatchSceneBuilder.AltarCentre.x, 0f, BatchSceneBuilder.AltarCentre.z)).normalized * 34f + Vector3.up * 14f, BatchSceneBuilder.AltarCentre + Vector3.up * 2f),
                ("heart_pit", new Vector3(BatchSceneBuilder.PitCentre.x + 26f, AbyssCrater.PlainY(AbyssCrater.HeartBowl) + 10f, BatchSceneBuilder.PitCentre.z + 6f), new Vector3(BatchSceneBuilder.PitCentre.x, AbyssCrater.BottomY + 12f, BatchSceneBuilder.PitCentre.z)),
            };
            GameObject camObject = new GameObject("WorldCaptureCamera");
            Camera cam = camObject.AddComponent<Camera>();
            cam.fieldOfView = 60f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 1500f; cam.clearFlags = CameraClearFlags.Skybox;
            UnityEngine.Rendering.Universal.UniversalAdditionalCameraData camData = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam);
            camData.renderPostProcessing = true; camData.requiresDepthTexture = true; // the shots show the graded look, shafts included
            RenderTexture rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt;
            Texture2D read = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            Light sun = null;
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) sun = l;
            Transform temp = new GameObject("__CaptureInstances").transform;
            int count = 0;
            foreach (var view in views)
            {
                for (int i = temp.childCount - 1; i >= 0; i--) Object.DestroyImmediate(temp.GetChild(i).gameObject);
                foreach (ProximityCell cell in Object.FindObjectsByType<ProximityCell>(FindObjectsSortMode.None))
                {
                    float d = Mathf.Sqrt(cell.Bounds.SqrDistance(view.eye));
                    if (d > 260f) continue;
                    foreach (InstanceBatch batch in cell.Batches)
                        foreach (Matrix4x4 m in batch.matrices)
                        {
                            GameObject go = new GameObject("i", typeof(MeshFilter), typeof(MeshRenderer));
                            go.transform.SetParent(temp, false);
                            go.transform.SetPositionAndRotation(m.GetColumn(3), m.rotation); go.transform.localScale = m.lossyScale;
                            go.GetComponent<MeshFilter>().sharedMesh = d > 115f && batch.farMesh != null ? batch.farMesh : batch.mesh;
                            go.GetComponent<MeshRenderer>().sharedMaterial = batch.material;
                        }
                }
                AbyssAtmosphere.Profile look = atmosphere.Sample(view.eye.y);
                Shader.SetGlobalVector("_AbyssLook", new Vector4(look.rim, look.heightFog, look.heightReach, 0f));
                SunShafts.Strength = look.shafts;
                if (sun != null) { sun.color = look.sunColor; sun.intensity = look.sunIntensity; RenderSettings.sun = sun; }
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = look.fogColor;
                RenderSettings.fogStartDistance = look.fogNear; RenderSettings.fogEndDistance = look.fogFar;
                cam.clearFlags = look.sky > 0.5f ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor; cam.backgroundColor = look.fogColor; cam.farClipPlane = look.fogFar + 25f;
                Shader.SetGlobalColor("_AbyssSkyZenith", look.skyZenith); Shader.SetGlobalColor("_AbyssSkyHorizon", look.fogColor); VolumetricLight.Strength = look.volumetric;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = look.ambientSky; RenderSettings.ambientEquatorColor = look.ambientEquator; RenderSettings.ambientGroundColor = look.ambientGround;
                if (sun != null) { sun.color = look.sunColor; sun.intensity = look.sunIntensity; }
                Shader.SetGlobalVector("_AbyssWind", new Vector4(0.6f, 0f, 0.8f, look.wind)); Shader.SetGlobalFloat("_AbyssWetness", look.wetness);
                camObject.transform.position = view.eye; camObject.transform.LookAt(view.target);
                cam.Render(); cam.Render();
                RenderTexture.active = rt; read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); read.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(OutFolder, view.name + ".png"), read.EncodeToPNG());
                count++;
            }
            Object.DestroyImmediate(temp.gameObject);
            Object.DestroyImmediate(camObject);
            return count;
        }
    }
}
