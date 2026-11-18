using System;
using System.Collections.Generic;
using System.IO;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        /// <summary>Cumulative endgame scene with all previous batches.</summary>
        public const string Batch6ScenePath = Constants.ProjectRoot + "/Scenes/Batch6_Heartbeat.unity";
        private const string HeartbeatRoot = "__Batch6Generated";
        /// <summary>Builds the cumulative endgame playable.</summary>
        [MenuItem("Tools/Abyss/Build Batch 6 Playable")]
        public static void BuildBatch6() => UIBuilder.PrepareResources(BuildBatch6Ready, Debug.LogException);
        /// <summary>Regenerates the endgame scene while preserving generated asset identities.</summary>
        public static void BuildBatch6Ready()
        {
            SOGenerators.GenerateSilentEquipmentData(); BuildBatch5Ready(); AddHeartbeatStrings();
            Scene source = SceneManager.GetSceneByPath(Batch5ScenePath), scene = SceneManager.GetSceneByPath(Batch6ScenePath);
            if (!scene.IsValid() || !scene.isLoaded) scene = File.Exists(Batch6ScenePath) ? EditorSceneManager.OpenScene(Batch6ScenePath, OpenSceneMode.Additive) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            foreach (GameObject root in scene.GetRootGameObjects()) if (root.name == HeartbeatRoot) UnityEngine.Object.DestroyImmediate(root);
            GameObject generated = UnityEngine.Object.Instantiate(FindRoot(source, SkillsRoot)); generated.name = HeartbeatRoot; SceneManager.MoveGameObjectToScene(generated, scene);
            Transform player = generated.GetComponentInChildren<ThirdPersonClimbController>(true).transform;
            GameBalanceSO balance = SOGenerators.EnsureBalance(); UIThemeSO theme = AssetDatabase.LoadAssetAtPath<UIThemeSO>(UIBuilder.ThemePath);
            BuildSilentEquipment(player, theme); BuildHeartbeat(player, balance, theme); BuildEndgame(generated, player, balance, theme);
            BuildTitans(generated, player, balance, theme);
            BuildSkinnedExplorer(player, balance);
            BuildCombatFeel(generated, player, balance, theme);
            BuildNpcModels(generated, player, balance, theme);
            BuildCreatureModels(generated);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, Batch6ScenePath);
            List<EditorBuildSettingsScene> builds = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!builds.Exists(entry => entry.path == Batch6ScenePath)) { builds.Add(new EditorBuildSettingsScene(Batch6ScenePath, true)); EditorBuildSettings.scenes = builds.ToArray(); }
            EditorSceneManager.CloseScene(source, true); EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Batch6ScenePath); AssetDatabase.SaveAssets();
        }
        private static void BuildHeartbeat(Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            GameObject pulse = new GameObject("HeartbeatPulse"); pulse.transform.SetParent(player, false); pulse.transform.localPosition = Vector3.up * 3f;
            Light light = pulse.AddComponent<Light>(); light.type = LightType.Point; light.range = balance.ShaftRadius * 2f; light.color = theme.LayerAccent(6); light.enabled = false;
            AudioSource sound = pulse.AddComponent<AudioSource>(); sound.playOnAwake = false; sound.spatialBlend = 0f; sound.clip = HeartbeatClip();
            pulse.AddComponent<HeartbeatPulseManager>().Configure(balance, light, sound);
            player.gameObject.AddComponent<VibrationEmitter>().Configure(balance, player.GetComponent<ThirdPersonClimbController>(), player.GetComponent<PlayerStatsModifier>());
            Transform parent = player.parent.Find("HUD/SafeArea");
            parent.Find("EquipmentControls").GetComponent<UILocalizedLabel>().Configure("heartbeat.controls", parent.Find("EquipmentControls").GetComponent<TMPro.TMP_Text>());
            UnityEngine.UI.Image panel = UIBuilder.CreatePanel("HeartbeatIndicator", parent, theme); Place(panel.rectTransform, 1670f, -110f, 150f, 150f);
            UnityEngine.Object.DestroyImmediate(panel.GetComponent<UIStyle>()); UnityEngine.Object.DestroyImmediate(panel.GetComponent<UnityEngine.UI.Outline>());
            panel.sprite = HeartbeatRing(); panel.color = theme.LayerAccent(6); panel.raycastTarget = false;
            CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;
            TMPro.TMP_Text caption = DynamicShopLabel("HeartbeatCaption", panel.transform, theme, -65f, -145f, 280f, 48f); caption.fontSize = 18f; caption.alignment = TMPro.TextAlignmentOptions.Center;
            caption.gameObject.AddComponent<UILocalizedLabel>().Configure("heartbeat.hud", caption);
            panel.gameObject.AddComponent<HeartbeatHUD>().Configure(player.GetComponent<PlayerStatsModifier>(), theme, panel, group, player.parent.GetComponentInChildren<EnvironmentFeedback>(true));
        }
        private static Sprite HeartbeatRing()
        {
            string path = Constants.ProjectRoot + "/Sprites/UI/heartbeat_ring.png"; Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!File.Exists(path))
            {
                Texture2D texture = new Texture2D(128, 128, TextureFormat.RGBA32, false); Color[] colors = new Color[128 * 128];
                for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float d = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f)); colors[y * 128 + x] = d >= 51f && d <= 60f ? Color.white : Color.clear; }
                texture.SetPixels(colors); texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture); AssetDatabase.ImportAsset(path);
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.textureType = TextureImporterType.Sprite; importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        private static AudioClip HeartbeatClip()
        {
            string path = Constants.ProjectRoot + "/Audio/heartbeat_placeholder.wav"; Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (!File.Exists(path))
            {
                const int rate = 22050, count = rate / 2;
                using (BinaryWriter writer = new BinaryWriter(File.Open(path, FileMode.Create)))
                {
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + count * 2); writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(rate); writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16); writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count * 2);
                    for (int i = 0; i < count; i++) { float t = i / (float)rate; float first = Mathf.Exp(-t * 23f) * Mathf.Sin(t * Mathf.PI * 100f); float second = t > 0.18f ? Mathf.Exp(-(t - 0.18f) * 28f) * Mathf.Sin((t - 0.18f) * Mathf.PI * 85f) * 0.65f : 0f; writer.Write((short)(Mathf.Clamp(first + second, -1f, 1f) * 26000f)); }
                }
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        private static void AddHeartbeatStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath); SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            AddEntry(e, "ending.cinematic", "Cada latido guarda una memoria.\nAhora formas parte de ella.", "Every heartbeat holds a memory.\nNow you are part of it.");
            AddEntry(e, "blind.name", "Cazador ciego", "Blind Hunter"); AddEntry(e, "guardian.name", "Guardián del Latido", "Heartbeat Guardian");
            AddEntry(e, "guardian.phase2", "Guardián: el latido se acelera", "Guardian: the heartbeat quickens"); AddEntry(e, "guardian.phase3", "Guardián: aléjate de la onda", "Guardian: avoid the slam wave"); AddEntry(e, "guardian.defeated", "El Guardián ha caído. El conducto sigue abierto.", "The Guardian has fallen. The shaft remains open.");
            AddEntry(e, "heartbeat.controls", "Ctrl: agacharse y amortiguar pasos. El pico del latido amplifica el ruido ×3.\nF1: teleport 6 / endgame / resonance all\nEl conducto central permanece abierto: puedes evadir al Guardián.", "Ctrl: crouch and damp footsteps. Heartbeat peaks amplify noise ×3.\nF1: teleport 6 / endgame / resonance all\nThe central shaft remains open: you can evade the Guardian.");
            AddEntry(e, "heartbeat.hud", "Sincronía cardíaca", "Cardiac Synchrony");
            AddEntry(e, "ending.victory", "El corazón del abismo", "The Heart of the Abyss");
            AddEntry(e, "ending.credits", "Has cruzado el último umbral. El Latido guarda la memoria de quienes descendieron antes que tú.\n\nECHOES OF THE FROST MAW\nDiseño, programación y mundo: Project Frost Maw\nGracias por jugar.", "You crossed the final threshold. The Heartbeat holds the memory of those who descended before you.\n\nECHOES OF THE FROST MAW\nDesign, programming and world: Project Frost Maw\nThank you for playing.");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
        /// <summary>Checks two cumulative builds for identity, hierarchy and inherited contracts.</summary>
        public static void RunBatch6Validation()
        {
            try
            {
                BuildBatch6Ready(); int count = FindRoot(SceneManager.GetSceneByPath(Batch6ScenePath), HeartbeatRoot).GetComponentsInChildren<Transform>(true).Length;
                string guid = AssetDatabase.AssetPathToGUID(Batch6ScenePath); int scenes = EditorBuildSettings.scenes.Length;
                BuildBatch6Ready();
                if (count != FindRoot(SceneManager.GetSceneByPath(Batch6ScenePath), HeartbeatRoot).GetComponentsInChildren<Transform>(true).Length || guid != AssetDatabase.AssetPathToGUID(Batch6ScenePath) || scenes != EditorBuildSettings.scenes.Length) throw new InvalidOperationException("Batch 6 generation is not idempotent.");
                int errors = ProjectValidator.Validate(); if (errors != 0) throw new InvalidOperationException("Project validation errors: " + errors);
                File.WriteAllText("Batch6Validation.txt", "PASS: two cumulative builds preserve identity and hierarchy; inherited validation passes."); EditorApplication.Exit(0);
            }
            catch (Exception exception) { Debug.LogException(exception); File.WriteAllText("Batch6Validation.txt", exception.ToString()); EditorApplication.Exit(1); }
        }
    }
}
