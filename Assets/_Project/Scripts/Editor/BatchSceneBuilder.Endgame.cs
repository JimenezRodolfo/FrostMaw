using System.IO;
using Abyss.AI;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static void BuildEndgame(GameObject generated, Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            AbyssLayerManager world = generated.GetComponentInChildren<AbyssLayerManager>(true);
            BuildFinalSegment(world, balance, theme);
            CampDefinitionSO camp = SOGenerators.LoadCamps()[6];
            Vector3 entryCenter = new Vector3(0f, camp.Position.y, balance.ShaftRadius - 9f);
            GameObject entry = new GameObject("BlindEncounter"); entry.transform.SetParent(generated.transform, false); entry.transform.position = entryCenter;
            Primitive("BlindEncounterGround", PrimitiveType.Cube, entry.transform, Vector3.down * 0.3f, new Vector3(14f, 0.6f, 14f), EnsureMaterial("BlindEncounterGround", theme.LayerAccent(6)), Constants.GroundLayer);
            for (int i = 0; i < 2; i++) BuildBlind(entry.transform, player, balance, theme, entryCenter + new Vector3(i == 0 ? -3f : 3f, 0.05f, -2f), entryCenter, false);
            Vector3 arena = Vector3.down * world.WorldDepth;
            // WorldDepth is computed in Awake; use the authored final lower boundary in Edit Mode.
            SerializedObject layers = new SerializedObject(world); SerializedProperty segments = layers.FindProperty("segments"); arena.y = segments.GetArrayElementAtIndex(segments.arraySize - 1).FindPropertyRelative("lowerY").floatValue;
            BuildBlind(generated.transform, player, balance, theme, arena + Vector3.left * 6f + Vector3.up * 0.05f, arena, true);
            bool freshGlow = !File.Exists(Constants.ProjectRoot + "/Materials/AbyssHeartGlow.mat"); Material heartMaterial = EnsureMaterial("AbyssHeartGlow", theme.Accent);
            if (freshGlow) heartMaterial.SetColor("_EmissionColor", theme.LayerAccent(6) * 2f);
            // Keep URP's serialized GI flag consistent with the authored emission color after material upgrades.
            bool emissive = heartMaterial.GetColor("_EmissionColor").maxColorComponent > 0f;
            heartMaterial.globalIlluminationFlags = emissive ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            if (emissive) heartMaterial.EnableKeyword("_EMISSION"); else heartMaterial.DisableKeyword("_EMISSION"); EditorUtility.SetDirty(heartMaterial);
            GameObject heart = Primitive("AbyssHeart", PrimitiveType.Sphere, generated.transform, arena + Vector3.down * 15f, Vector3.one * 2.5f, heartMaterial, Constants.GroundLayer); Object.DestroyImmediate(heart.GetComponent<Collider>());
            Light glow = heart.AddComponent<Light>(); glow.type = LightType.Point; glow.range = 25f; glow.intensity = 5f; glow.color = theme.LayerAccent(6);
            Camera view = player.parent.GetComponentInChildren<Camera>(true);
            generated.AddComponent<FinalDescentEndingTrigger>().Configure(balance, player.GetComponent<CharacterController>(), player.GetComponent<VitalsComponent>(), world, generated.GetComponent<GameStateManager>(), view, view.GetComponent<CinemachineBrain>(), player.parent.GetComponentInChildren<CameraRig>(true), heart.transform, SOGenerators.LoadCamps()[0].SpawnPosition);
            UnityEngine.UI.Image caption = UIBuilder.CreatePanel("FinalDescentCaption", player.parent.Find("Overlays/SafeArea"), theme); Place(caption.rectTransform, 360f, -865f, 1200f, 145f); caption.raycastTarget = false;
            CanvasGroup group = caption.gameObject.AddComponent<CanvasGroup>(); CanvasGroup hudGroup = player.parent.Find("HUD").gameObject.AddComponent<CanvasGroup>(); caption.gameObject.AddComponent<EndingCinematicHUD>().Configure(group, hudGroup);
            TMPro.TMP_Text text = DynamicShopLabel("CinematicText", caption.transform, theme, 30f, -25f, 1140f, 95f); text.alignment = TMPro.TextAlignmentOptions.Center;
            text.gameObject.AddComponent<UILocalizedLabel>().Configure("ending.cinematic", text);
        }
        private static void BuildBlind(Transform parent, Transform player, GameBalanceSO balance, UIThemeSO theme, Vector3 spawn, Vector3 center, bool guardian)
        {
            GameObject actor = new GameObject(guardian ? "HeartbeatGuardian" : "BlindHunter"); actor.transform.SetParent(parent, false); actor.transform.position = spawn; actor.layer = Constants.EnemyLayer;
            CharacterController capsule = actor.AddComponent<CharacterController>(); capsule.height = guardian ? 3.2f : 2f; capsule.radius = guardian ? 0.75f : 0.45f; capsule.center = Vector3.up * capsule.height * 0.5f;
            BlindVibrationAI ai = guardian ? actor.AddComponent<FinalBossController>() : actor.AddComponent<BlindVibrationAI>();
            actor.AddComponent<CombatHitbox>().Configure(ai, capsule);
            GameObject model = new GameObject("BlindModel"); model.transform.SetParent(actor.transform, false);
            Material body = EnsureMaterial(guardian ? "GuardianStone" : "BlindHunterSkin", guardian ? theme.LayerAccent(4) : theme.LayerAccent(6));
            GameObject torso = Primitive("EyelessBody", PrimitiveType.Capsule, model.transform, capsule.center, guardian ? new Vector3(1.6f, 1.6f, 1.6f) : new Vector3(0.8f, 1f, 0.8f), body, Constants.EnemyLayer); Object.DestroyImmediate(torso.GetComponent<Collider>());
            GameObject muzzle = Primitive("HearingCrest", PrimitiveType.Cube, model.transform, capsule.center + Vector3.forward * (guardian ? 0.9f : 0.5f), guardian ? new Vector3(1.2f, 0.4f, 0.7f) : new Vector3(0.65f, 0.25f, 0.4f), EnsureMaterial("BlindCrest", theme.Panel), Constants.EnemyLayer); Object.DestroyImmediate(muzzle.GetComponent<Collider>());
            GameObject warning = Primitive("SlamTelegraph", PrimitiveType.Cylinder, actor.transform, Vector3.up * 0.04f, Vector3.one, EnsureMaterial("SlamTelegraph", theme.Warning), Constants.InteractableLayer); Object.DestroyImmediate(warning.GetComponent<Collider>()); warning.SetActive(false);
            ExtractableNode[] loot = new ExtractableNode[2];
            for (int i = 0; i < loot.Length; i++)
            {
                GameObject drop = Primitive("BlindCorpse_" + i, PrimitiveType.Cube, actor.transform, new Vector3(i == 0 ? -0.55f : 0.55f, 0.2f, 0f), Vector3.one * 0.35f, EnsureMaterial("CorpseYield", theme.Trail), Constants.InteractableLayer);
                loot[i] = drop.AddComponent<ExtractableNode>(); loot[i].Configure(AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(SOGenerators.NodesPath + (i == 0 ? "corpse_meat" : guardian ? "corpse_apex" : "corpse_pelt") + ".asset"), drop.GetComponent<Renderer>());
            }
            GameObject marker = BuildTargetMarker(actor.transform, ai, guardian ? "guardian.name" : "blind.name", guardian ? balance.GuardianHealth : balance.BlindHealth, player.parent.GetComponentInChildren<Camera>(true).transform, theme);
            marker.transform.localPosition = Vector3.up * (capsule.height + 0.5f);
            ai.Configure(balance, player.GetComponent<VitalsComponent>(), model, marker, warning, loot, center, guardian ? balance.ShaftRadius - 2f : 6f);
        }
        private static void BuildFinalSegment(AbyssLayerManager world, GameBalanceSO balance, UIThemeSO theme)
        {
            SerializedObject serialized = new SerializedObject(world); SerializedProperty segments = serialized.FindProperty("segments"); SerializedProperty last = segments.GetArrayElementAtIndex(segments.arraySize - 1);
            string sourcePath = last.FindPropertyRelative("scenePath").stringValue;
            const string path = WorldSegmentsPath + "batch6_final_segment.unity";
            Scene previous = SceneManager.GetActiveScene(); Scene source = EditorSceneManager.OpenScene(sourcePath, OpenSceneMode.Additive);
            Scene scene = SceneManager.GetSceneByPath(path); if (!scene.IsValid() || !scene.isLoaded) scene = File.Exists(path) ? EditorSceneManager.OpenScene(path, OpenSceneMode.Additive) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            foreach (GameObject existing in scene.GetRootGameObjects()) if (existing.name == "Batch6FinalSegment") Object.DestroyImmediate(existing);
            GameObject root = new GameObject("Batch6FinalSegment"); SceneManager.MoveGameObjectToScene(root, scene);
            foreach (GameObject original in source.GetRootGameObjects()) { GameObject clone = Object.Instantiate(original, root.transform); clone.name = original.name; }
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == "FinalPlatform") Object.DestroyImmediate(t.gameObject);
            float bottom = last.FindPropertyRelative("lowerY").floatValue, radius = balance.ShaftRadius, hole = balance.FinalShaftHalfWidth;
            Material floor = EnsureMaterial("GuardianFloor", theme.LayerAccent(6));
            for (int side = -1; side <= 1; side += 2)
            {
                Primitive("ShaftFloorSide", PrimitiveType.Cube, root.transform, new Vector3(side * (radius + hole) * 0.5f, bottom - 0.5f, 0f), new Vector3(radius - hole, 1f, radius * 2f), floor, Constants.GroundLayer);
                Primitive("ShaftFloorEnd", PrimitiveType.Cube, root.transform, new Vector3(0f, bottom - 0.5f, side * (radius + hole) * 0.5f), new Vector3(hole * 2f, 1f, radius - hole), floor, Constants.GroundLayer);
            }
            Primitive("FinalChamberFloor", PrimitiveType.Cube, root.transform, new Vector3(0f, bottom - 20f, 0f), new Vector3(radius * 2f, 1f, radius * 2f), floor, Constants.GroundLayer);
            EditorSceneManager.SaveScene(scene, path); EditorSceneManager.CloseScene(scene, true); EditorSceneManager.CloseScene(source, true); SceneManager.SetActiveScene(previous);
            last.FindPropertyRelative("scenePath").stringValue = path; serialized.ApplyModifiedPropertiesWithoutUndo();
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes); if (!scenes.Exists(s => s.path == path)) { scenes.Add(new EditorBuildSettingsScene(path, true)); EditorBuildSettings.scenes = scenes.ToArray(); }
        }
    }
}
