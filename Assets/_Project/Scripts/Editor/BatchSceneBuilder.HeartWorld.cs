using System;
using System.Collections.Generic;
using Abyss.AI;
using Abyss.Core;
using Abyss.EditorTools.World;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools
{
    /// <summary>The Dark Pulse (layer 6) in the Batch 7 world: the Guardian's altar beside the open pit, the heart at the
    /// bottom of the pit, colossal remains and glowing pod clusters on the benches, and the vein glow driven by the heartbeat.</summary>
    public static partial class BatchSceneBuilder
    {
        /// <summary>Distance from the pit's axis to the altar (m).</summary>
        private const float AltarFromAxis = 46f;
        /// <summary>Flattened ground around the altar: the Guardian's arena (m).</summary>
        private const float ArenaFlatRadius = 34f;
        /// <summary>Half width of the square the Guardian roams around the altar; it never reaches the pit (m).</summary>
        private const float GuardianArenaHalf = 17f;
        /// <summary>The heart hangs this far above the floor of the pit (m).</summary>
        private const float HeartAbovePitFloor = 16f;
        private static readonly Color PaleGlow = new Color(0.62f, 0.74f, 1f);

        private static BowlSpec HeartSpec => AbyssCrater.Bowls[AbyssCrater.HeartBowl];
        private static float AltarDeg => AbyssCrater.Passages[4].ExitDeg + 140f; // across the floor from where the explorer lands

        /// <summary>Centre of the altar platform on the floor of the Dark Pulse.</summary>
        public static Vector3 AltarCentre => HeartSpec.Center + AbyssCrater.Direction(AltarDeg * Mathf.Deg2Rad) * AltarFromAxis + Vector3.up * AbyssCrater.PlainY(AbyssCrater.HeartBowl);

        /// <summary>Axis of the final pit (y = 0).</summary>
        public static Vector3 PitCentre => new Vector3(HeartSpec.Center.x, 0f, HeartSpec.Center.z);

        /// <summary>Moves the Guardian, the heart and the ending's pit from the greybox shaft to the altar over the pit.</summary>
        private static void RelocateFinale(GameObject generated, GameBalanceSO balance)
        {
            Vector3 altar = AltarCentre, pit = PitCentre;
            Vector3 toPit = pit - altar; toPit.y = 0f; toPit.Normalize();
            Transform guardian = null, heart = null;
            foreach (Transform t in generated.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "HeartbeatGuardian") guardian = t;
                else if (t.name == "AbyssHeart") heart = t;
            }
            if (guardian != null)
            {
                guardian.position = altar + toPit * (HeartProps.AltarRadius + 1.5f) + Vector3.up * 0.05f; // between the altar and the pit
                BlindVibrationAI brain = guardian.GetComponent<BlindVibrationAI>();
                SerializedObject so = new SerializedObject(brain);
                so.FindProperty("arenaCenter").vector3Value = altar;
                so.FindProperty("arenaHalfSize").floatValue = GuardianArenaHalf;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (heart != null)
            {
                heart.position = new Vector3(pit.x, AbyssCrater.BottomY + HeartAbovePitFloor, pit.z);
                heart.localScale = Vector3.one * 6f;
                Light glow = heart.GetComponent<Light>();
                if (glow != null) { glow.range = 70f; glow.intensity = 7f; glow.color = PaleGlow; }
            }
            FinalDescentEndingTrigger ending = generated.GetComponentInChildren<FinalDescentEndingTrigger>(true);
            if (ending != null)
            {
                ending.ConfigurePit(pit, balance.HeartPitHalfWidth, altar - toPit * (HeartProps.AltarRadius + 7f) + Vector3.up * 0.3f);
                EditorUtility.SetDirty(ending);
            }
        }

        /// <summary>The veins of the Dark Pulse swell with every heartbeat.</summary>
        private static void WireVeinPulse(GameObject generated, GameBalanceSO balance)
        {
            HeartbeatPulseManager beat = generated.GetComponentInChildren<HeartbeatPulseManager>(true);
            if (beat == null) throw new InvalidOperationException("The heartbeat source is missing.");
            HeartbeatVeinPulse veins = beat.GetComponent<HeartbeatVeinPulse>();
            if (veins == null) veins = beat.gameObject.AddComponent<HeartbeatVeinPulse>();
            veins.Configure(beat, balance);
        }

        /// <summary>The altar over the pit, the glow rising from it, colossal remains and pod clusters on the benches.</summary>
        private static void BuildHeartFinale(Transform[] roots, Materials materials, List<ScatterInstance> extra)
        {
            Vector3 altar = AltarCentre, pit = PitCentre;
            Vector3 toPit = pit - altar; toPit.y = 0f; toPit.Normalize();
            int altarBand = AbyssWorldGenerator.BandOf(altar.y);
            Transform finale = new GameObject("GuardianAltar").transform; finale.SetParent(roots[altarBand], false);
            HeartProps.BuildAltar(altar, toPit, finale, materials.HeartProp);
            landmarkFootprints.Add(new Vector4(altar.x, altar.y, altar.z, ArenaFlatRadius - 4f)); // the arena stays clear
            HeartLight(roots, altar + Vector3.up * 9f, PaleGlow, 42f, 7f);
            Light rising = new GameObject("PitGlow").AddComponent<Light>(); // a pale glow climbs out of the pit
            rising.transform.SetParent(roots[AbyssWorldGenerator.BandOf(AbyssCrater.HeartThroatTopY - 40f)], false);
            rising.transform.position = new Vector3(pit.x, AbyssCrater.HeartThroatTopY - 40f, pit.z);
            rising.type = LightType.Point; rising.color = PaleGlow; rising.range = 95f; rising.intensity = 5f; rising.shadows = LightShadows.None;

            System.Random random = new System.Random(6606);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            bool Clear(Vector3 p, float radius)
            {
                if (OnTrail(p, radius)) return false;
                foreach (FlatZone f in AbyssCrater.Flats) if (Mathf.Abs(p.y - f.Centre.y) < 20f && new Vector2(p.x - f.Centre.x, p.z - f.Centre.z).magnitude < f.Radius + radius + 6f) return false;
                foreach (Vector4 l in landmarkFootprints) if (Mathf.Abs(p.y - l.y) < 20f && new Vector2(p.x - l.x, p.z - l.z).magnitude < l.w + radius + 4f) return false;
                return true;
            }
            BowlSpec bowl = HeartSpec;
            // colossal remains: the ribcages of what came down before, arching over the benches
            for (int k = bowl.First + 1; k < bowl.Floor; k++)
            {
                for (int attempt = 0, placed = 0; attempt < 40 && placed < 2; attempt++)
                {
                    float theta = R(-Mathf.PI, Mathf.PI);
                    if (AbyssCrater.TerraceWidth(k, theta) < 48f) continue;
                    Vector3 mid = AbyssWorldGenerator.TerraceVertex(k, theta, 0.5f);
                    if (!Clear(mid, 26f)) continue;
                    Vector3 spine = Vector3.Cross(Vector3.up, AbyssCrater.Direction(theta)).normalized, across = AbyssCrater.Direction(theta);
                    float scale = R(2.1f, 2.8f);
                    for (int r = -3; r <= 3; r++)
                    {
                        float shrink = 1f - Mathf.Abs(r) * 0.08f;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector3 foot = GroundAt(mid + spine * (r * 5.2f) + across * (side * 7f * shrink));
                            Vector3 tilt = Vector3.up * Mathf.Cos(27f * Mathf.Deg2Rad) - across * (side * Mathf.Sin(27f * Mathf.Deg2Rad));
                            Quaternion lean = Quaternion.FromToRotation(Vector3.up, tilt) * Quaternion.Euler(0f, R(0f, 360f), 0f); // tips arch over the spine
                            extra.Add(new ScatterInstance { Proto = "bone_spire", Position = foot + Vector3.down * 0.4f, Rotation = lean, Scale = scale * shrink, Class = 0 });
                        }
                    }
                    landmarkFootprints.Add(new Vector4(mid.x, mid.y, mid.z, 24f));
                    placed++;
                }
            }
            // pod clusters glowing on every bench and around the floor
            for (int k = bowl.First; k <= bowl.Floor; k++)
            {
                int wanted = k == bowl.Floor ? 8 : 4;
                for (int attempt = 0, placed = 0; attempt < 60 && placed < wanted; attempt++)
                {
                    float theta = R(-Mathf.PI, Mathf.PI);
                    Vector3 centre = AbyssWorldGenerator.TerraceVertex(k, theta, k == bowl.Floor ? R(0.25f, 0.7f) : 0.5f);
                    if (!Clear(centre, 9f)) continue;
                    int pods = random.Next(3, 6);
                    for (int i = 0; i < pods; i++)
                    {
                        float a = R(0f, Mathf.PI * 2f), d = R(1.5f, 6f);
                        extra.Add(new ScatterInstance { Proto = "heart_pod", Position = GroundAt(centre + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d)) + Vector3.down * 0.1f, Rotation = Quaternion.Euler(0f, R(0f, 360f), 0f), Scale = R(0.9f, 1.7f), Class = 0 });
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        float a = R(0f, Mathf.PI * 2f), d = R(2f, 9f);
                        extra.Add(new ScatterInstance { Proto = i % 3 == 0 ? "vein_tendril" : "pale_polyp", Position = GroundAt(centre + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d)) + Vector3.down * 0.05f, Rotation = Quaternion.Euler(0f, R(0f, 360f), 0f), Scale = R(1f, 1.8f), Class = 1 });
                    }
                    HeartLight(roots, centre + Vector3.up * 3.5f, PaleGlow, 26f, 6f);
                    landmarkFootprints.Add(new Vector4(centre.x, centre.y, centre.z, 8f));
                    placed++;
                }
            }
        }

        /// <summary>The console help names the fifth way down (the Garden's funnel) and the Guardian shortcut.</summary>
        private static void AddHeartWorldStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            SerializedObject s = new SerializedObject(table);
            SetEntry(s.FindProperty("entries"), "debug.help", "F1: consola | teleport 0-6 | cave 1-5 [exit] | endgame | speed 0.1-10 | god | give <id> <cantidad> | set <stat> <valor> | timescale 0-10", "F1: console | teleport 0-6 | cave 1-5 [exit] | endgame | speed 0.1-10 | god | give <id> <amount> | set <stat> <value> | timescale 0-10");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }

        /// <summary>A pale point light that only switches on in the proximity cells around the explorer.</summary>
        private static void HeartLight(Transform[] roots, Vector3 position, Color color, float range, float intensity)
        {
            GameObject cell = new GameObject("HeartLight"); cell.transform.SetParent(roots[AbyssWorldGenerator.BandOf(position.y)], false); cell.transform.position = position;
            GameObject detail = new GameObject("Detail"); detail.transform.SetParent(cell.transform, false); detail.transform.position = position;
            Light light = detail.AddComponent<Light>();
            light.type = LightType.Point; light.color = color; light.range = range; light.intensity = intensity; light.shadows = LightShadows.None;
            detail.SetActive(false);
            cell.AddComponent<ProximityCell>().Configure(new Bounds(position, Vector3.one * Mathf.Max(range, 12f)), detail, Array.Empty<InstanceBatch>(), 10f, 10f, 110f);
        }
    }
}
