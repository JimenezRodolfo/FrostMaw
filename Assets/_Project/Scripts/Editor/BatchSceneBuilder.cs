using System;
using System.IO;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Abyss.EditorTools
{
    /// <summary>Builds the cumulative Batch 1 greybox and wires its complete player, camera and HUD.</summary>
    public static partial class BatchSceneBuilder
    {
        /// <summary>Generated playable scene path.</summary>
        public const string Batch1ScenePath = Constants.ProjectRoot + "/Scenes/Batch1_FrostGorge.unity";
        /// <summary>Generated complete player rig prefab path.</summary>
        public const string PlayerPrefabPath = Constants.ProjectRoot + "/Prefabs/Player/Batch1PlayerRig.prefab";
        private const string GeneratedRoot = "__Batch1Generated";
        /// <summary>Creates or updates the Batch 1 playable scene, preserving unrelated scene roots.</summary>
        [MenuItem("Tools/Abyss/Build Batch 1 Playable")]
        public static void BuildBatch1() => UIBuilder.PrepareResources(BuildReady, Debug.LogException);
        /// <summary>Synchronously rebuilds once the TMP resources are ready.</summary>
        public static void BuildReady()
        {
            ProjectSetup.Configure();
            GameBalanceSO balance = SOGenerators.EnsureBalance();
            ConfigureDebugSpawns(balance);
            if (!File.Exists(UIBuilder.ActionsPath)) UIBuilder.RebuildReady();
            InputActionAsset actions = EnsureTraversalActions();
            UIThemeSO theme = AssetDatabase.LoadAssetAtPath<UIThemeSO>(UIBuilder.ThemePath);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Constants.UiPrefabFolder + "/AbyssFoundation.prefab") == null)
            { UIBuilder.RebuildReady(); theme = AssetDatabase.LoadAssetAtPath<UIThemeSO>(UIBuilder.ThemePath); }
            AddStrings();
            Scene scene = SceneManager.GetSceneByPath(Batch1ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Scene active = SceneManager.GetActiveScene();
                if (string.IsNullOrEmpty(active.path) && active.rootCount == 0 && !File.Exists(Batch1ScenePath)) scene = active;
                else
                {
                    for (int i = 0; i < SceneManager.sceneCount; i++)
                    {
                        Scene opened = SceneManager.GetSceneAt(i);
                        if (string.IsNullOrEmpty(opened.path))
                        {
                            string backup = AssetDatabase.GenerateUniqueAssetPath(Constants.ProjectRoot + "/Scenes/UntitledBeforeBatch1.unity");
                            if (!EditorSceneManager.SaveScene(opened, backup)) throw new InvalidOperationException("Could not preserve the untitled scene.");
                        }
                    }
                    scene = File.Exists(Batch1ScenePath) ? EditorSceneManager.OpenScene(Batch1ScenePath, OpenSceneMode.Additive)
                        : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                }
            }
            SceneManager.SetActiveScene(scene);
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++) if (roots[i].name == GeneratedRoot) UnityEngine.Object.DestroyImmediate(roots[i]);
            GameObject generated = new GameObject(GeneratedRoot);
            GameObject world = new GameObject("SegmentedWorld"); world.transform.SetParent(generated.transform, false);
            Material rock = EnsureMaterial("GreyboxRock", theme.Panel);
            Material snow = EnsureMaterial("GreyboxSnow", theme.Text);
            Material ropeMaterial = EnsureMaterial("Rope", theme.Trail);
            BuildGeometry(world.transform, balance, rock, snow, ropeMaterial);
            AnchorPiton pitonPrefab = EnsurePitonPrefab(ropeMaterial);
            GameObject foundation = PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Constants.UiPrefabFolder + "/AbyssFoundation.prefab"), scene) as GameObject;
            PrefabUtility.UnpackPrefabInstance(foundation, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foundation.name = "Batch1PlayerRig";
            Transform player = foundation.transform.Find("DebugPlayerTarget"); player.name = "Explorer";
            player.position = new Vector3(0f, 0.1f, balance.ShaftRadius + 5f); player.rotation = Quaternion.Euler(0f, 180f, 0f);
            CharacterController capsule = player.gameObject.AddComponent<CharacterController>();
            capsule.height = 2f; capsule.radius = 0.35f; capsule.center = Vector3.up; capsule.skinWidth = 0.03f;
            GameObject model = Primitive("ExplorerGreybox", PrimitiveType.Capsule, player, new Vector3(0f, 1f, 0f), new Vector3(0.7f, 1f, 0.7f), snow, Constants.PlayerLayer);
            UnityEngine.Object.DestroyImmediate(model.GetComponent<Collider>());
            PlayerStatsModifier modifiers = player.GetComponent<PlayerStatsModifier>();
            StaminaComponent stamina = player.gameObject.AddComponent<StaminaComponent>(); stamina.Configure(balance, modifiers);
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CinemachineBrain));
            cameraObject.tag = "MainCamera"; cameraObject.transform.SetParent(foundation.transform, false);
            cameraObject.GetComponent<Camera>().nearClipPlane = 0.05f;
            GameObject virtualObject = new GameObject("OrbitClimbCamera", typeof(CinemachineCamera)); virtualObject.transform.SetParent(foundation.transform, false);
            CinemachineCamera virtualCamera = virtualObject.GetComponent<CinemachineCamera>();
            virtualCamera.transform.SetPositionAndRotation(player.position + new Vector3(0f, balance.CameraHeight, balance.CameraDistance), player.rotation);
            GameObject climbObject = new GameObject("ClimbCamera", typeof(CinemachineCamera)); climbObject.transform.SetParent(foundation.transform, false);
            CinemachineCamera climbCamera = climbObject.GetComponent<CinemachineCamera>(); climbCamera.enabled = false;
            GameObject orbit = new GameObject("CameraRig"); orbit.transform.SetParent(foundation.transform, false);
            orbit.AddComponent<CameraRig>().Configure(balance, player, actions, virtualCamera, climbCamera);
            ThirdPersonClimbController movement = player.gameObject.AddComponent<ThirdPersonClimbController>();
            movement.Configure(balance, stamina, modifiers, actions, cameraObject.transform);
            player.gameObject.AddComponent<FallDamageHandler>().Configure(balance, movement, stamina);
            Transform anchors = new GameObject("PlacedAnchors").transform; anchors.SetParent(foundation.transform, false);
            player.gameObject.AddComponent<PitonPlacer>().Configure(balance, movement, actions, pitonPrefab, anchors);
            RebindDebugTarget(foundation, player);
            BuildHud(foundation, theme, balance);
            UIBuilder.WireInputModule(foundation.GetComponentInChildren<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(), actions);
            Directory.CreateDirectory(Path.GetDirectoryName(PlayerPrefabPath)); AssetDatabase.Refresh();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(foundation, PlayerPrefabPath);
            UnityEngine.Object.DestroyImmediate(foundation);
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject; instance.transform.SetParent(generated.transform, true);
            GameObject sun = new GameObject("Sun", typeof(Light)); sun.transform.SetParent(generated.transform, false);
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f); sun.GetComponent<Light>().type = LightType.Directional; sun.GetComponent<Light>().intensity = 1.5f;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = theme.LayerAccent(0) * 0.65f;
            RenderSettings.fog = true; RenderSettings.fogColor = theme.LayerAccent(1); RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = balance.ShaftRadius * 2f; RenderSettings.fogEndDistance = balance.ShaftRadius * 12f;
            GameObject volume = new GameObject("GlobalVolume", typeof(Volume)); volume.transform.SetParent(generated.transform, false);
            volume.GetComponent<Volume>().isGlobal = true;
            volume.GetComponent<Volume>().sharedProfile = SOGenerators.EnsureAsset<VolumeProfile>(Constants.ProjectRoot + "/ScriptableObjects/Balance/Batch1Volume.asset");
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, Batch1ScenePath);
            AssetDatabase.SaveAssets();
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Batch1ScenePath);
            Debug.Log("Abyss: Batch 1 playable scene built.");
        }
        private static void ConfigureDebugSpawns(GameBalanceSO balance)
        {
            SerializedObject serialized = new SerializedObject(balance);
            SerializedProperty spawns = serialized.FindProperty("layerSpawns");
            spawns.GetArrayElementAtIndex(0).vector3Value = new Vector3(0f, 0.1f, balance.ShaftRadius + 5f);
            spawns.GetArrayElementAtIndex(1).vector3Value = new Vector3(0f, -TraversalConstants.FrostGorgeStartDepth + 0.1f, balance.ShaftRadius - 0.7f);
            serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(balance);
        }
        private static void BuildGeometry(Transform parent, GameBalanceSO balance, Material rock, Material snow, Material ropeMaterial)
        {
            const int sides = 24;
            float radius = balance.ShaftRadius;
            float width = 2f * (radius + 2f) * Mathf.Tan(Mathf.PI / sides);
            int segments = Mathf.CeilToInt(balance.GreyboxDepth / balance.ShaftSegmentHeight);
            for (int segment = 0; segment < segments; segment++)
            {
                Transform chunk = new GameObject("ShaftSegment_" + segment).transform; chunk.SetParent(parent, false);
                float top = -segment * balance.ShaftSegmentHeight;
                float height = Mathf.Min(balance.ShaftSegmentHeight, balance.GreyboxDepth + top);
                if (segment == 0) { top -= PlaceholderAssets.RimThickness; height -= PlaceholderAssets.RimThickness; }
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * 360f / sides;
                    Quaternion rotation = Quaternion.Euler(0f, angle, 0f);
                    GameObject wall = Primitive("ClimbableWall", PrimitiveType.Cube, chunk, rotation * (Vector3.forward * (radius + 1f)) + Vector3.up * (top - height * 0.5f), new Vector3(width, height, 2f), rock, Constants.ClimbableLayer);
                    wall.transform.rotation = rotation;
                }
                if (segment < segments - 1) Primitive("RestLedge", PrimitiveType.Cube, chunk, new Vector3(0f, top - height - 0.3f, radius - 0.7f), new Vector3(5f, 0.6f, 3f), snow, Constants.GroundLayer);
            }
            Mesh rimMesh = PlaceholderAssets.RimMesh(radius, sides);
            for (int side = 0; side < sides; side++)
            {
                Quaternion rotation = Quaternion.Euler(0f, side * 360f / sides, 0f);
                GameObject rim = new GameObject("HubRim", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider)); rim.transform.SetParent(parent, false); rim.layer = Constants.GroundLayer;
                rim.GetComponent<MeshFilter>().sharedMesh = rimMesh; rim.GetComponent<MeshCollider>().sharedMesh = rimMesh;
                rim.GetComponent<MeshRenderer>().sharedMaterial = snow; rim.transform.localRotation = rotation;
            }
            Primitive("BottomPlatform", PrimitiveType.Cube, parent, Vector3.down * (balance.GreyboxDepth + 0.5f), new Vector3(radius * 2f, 1f, radius * 2f), rock, Constants.GroundLayer);
            Primitive("TrainingWall", PrimitiveType.Cube, parent, new Vector3(7f, 2f, radius + 5f), new Vector3(4f, 4f, 1f), rock, Constants.ClimbableLayer);
            Vector3 topRope = new Vector3(4.5f, 4.5f, radius + 4f); Vector3 bottomRope = new Vector3(4.5f, 0.1f, radius + 4f);
            GameObject rope = Primitive("FixedTrainingRope", PrimitiveType.Cylinder, parent, (topRope + bottomRope) * 0.5f,
                new Vector3(0.08f, (topRope.y - bottomRope.y) * 0.5f, 0.08f), ropeMaterial, Constants.InteractableLayer);
            rope.GetComponent<Collider>().isTrigger = true;
            rope.AddComponent<FixedRope>().Configure(topRope, bottomRope);
        }
        private static GameObject Primitive(string name, PrimitiveType shape, Transform parent, Vector3 position, Vector3 scale, Material material, int layer)
        {
            GameObject go = GameObject.CreatePrimitive(shape); go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = position; go.transform.localScale = scale; go.layer = layer;
            go.GetComponent<Renderer>().sharedMaterial = material; return go;
        }
        private static Material EnsureMaterial(string name, Color color)
        {
            string path = Constants.ProjectRoot + "/Materials/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Directory.CreateDirectory(Path.GetDirectoryName(path)); AssetDatabase.Refresh();
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")); material.color = color;
            AssetDatabase.CreateAsset(material, path); return material;
        }
        private static AnchorPiton EnsurePitonPrefab(Material material)
        {
            string path = Constants.ProjectRoot + "/Prefabs/Traversal/AnchorPiton.prefab";
            Directory.CreateDirectory(Path.GetDirectoryName(path)); AssetDatabase.Refresh();
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "AnchorPiton"; go.layer = Constants.InteractableLayer;
            go.transform.localScale = Vector3.one * 0.25f; go.GetComponent<Collider>().isTrigger = true; go.GetComponent<Renderer>().sharedMaterial = material;
            go.AddComponent<AnchorPiton>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path); UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<AnchorPiton>();
        }
        private static void RebindDebugTarget(GameObject root, Transform player)
        {
            DebugCheatConsole console = root.GetComponent<DebugCheatConsole>();
            SerializedObject serialized = new SerializedObject(console); serialized.FindProperty("player").objectReferenceValue = player;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void BuildHud(GameObject root, UIThemeSO theme, GameBalanceSO balance)
        {
            Transform safe = root.transform.Find("HUD/SafeArea");
            StatBar stamina = safe.GetComponentInChildren<StatBar>();
            SerializedObject serialized = new SerializedObject(stamina); serialized.FindProperty("fadeWhenFull").boolValue = true; serialized.ApplyModifiedPropertiesWithoutUndo();
            StatBar health = UIBuilder.CreateBar("HealthBar", safe, theme);
            RectTransform healthRect = (RectTransform)health.transform;
            healthRect.anchorMin = healthRect.anchorMax = new Vector2(0f, 1f);
            healthRect.pivot = new Vector2(0f, 1f); healthRect.anchoredPosition = new Vector2(30f, -80f);
            SerializedObject healthBinding = new SerializedObject(health);
            healthBinding.FindProperty("statId").stringValue = "health"; healthBinding.ApplyModifiedPropertiesWithoutUndo();
            TMP_Text healthText = UIBuilder.CreateLabel("HealthValue", health.transform, theme, string.Empty);
            healthText.rectTransform.anchorMin = Vector2.zero; healthText.rectTransform.anchorMax = Vector2.one;
            healthText.rectTransform.offsetMin = healthText.rectTransform.offsetMax = Vector2.zero;
            healthText.alignment = TextAlignmentOptions.Center;
            TMP_Text recovery = Label("HealthRecoveryHint", safe, theme, new Vector2(380f, -80f), new Vector2(900f, 60f));
            TMP_Text depth = Label("Depth", safe, theme, new Vector2(30f, -135f), new Vector2(360f, 45f));
            TMP_Text layer = Label("Layer", safe, theme, new Vector2(30f, -180f), new Vector2(440f, 45f));
            TMP_Text pitons = Label("Pitons", safe, theme, new Vector2(30f, -225f), new Vector2(360f, 45f));
            TMP_Text prompt = Label("Interaction", safe, theme, new Vector2(30f, -270f), new Vector2(700f, 45f));
            TMP_Text help = Label("Controls", safe, theme, new Vector2(30f, -325f), new Vector2(900f, 180f));
            help.gameObject.AddComponent<UILocalizedLabel>().Configure("traversal.controls", help);
            Image gauge = UIBuilder.CreatePanel("DepthGauge", safe, theme); gauge.rectTransform.sizeDelta = new Vector2(16f, 300f);
            gauge.rectTransform.anchorMin = gauge.rectTransform.anchorMax = new Vector2(1f, 0.5f); gauge.rectTransform.anchoredPosition = new Vector2(-35f, 0f);
            gauge.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"); gauge.type = Image.Type.Filled;
            gauge.fillMethod = Image.FillMethod.Vertical; gauge.fillOrigin = (int)Image.OriginVertical.Top;
            gauge.GetComponent<UIStyle>().Configure(theme, UIStyle.Role.Accent, gauge);
            safe.gameObject.AddComponent<HUDController>().Configure(balance, depth, layer, prompt, pitons, gauge, healthText, recovery);
        }
        private static TMP_Text Label(string name, Transform parent, UIThemeSO theme, Vector2 position, Vector2 size)
        {
            TMP_Text text = UIBuilder.CreateLabel(name, parent, theme, string.Empty);
            RectTransform rect = text.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f); rect.anchoredPosition = position; rect.sizeDelta = size; return text;
        }
        private static InputActionAsset EnsureTraversalActions()
        {
            string json = File.ReadAllText(UIBuilder.ActionsPath);
            InputActionAsset asset = InputActionAsset.FromJson(json); InputActionMap map = asset.FindActionMap("Gameplay", true);
            AddButton(map, "Grab", "<Mouse>/leftButton", "<Gamepad>/leftTrigger");
            AddButton(map, "Release", "<Keyboard>/q", "<Gamepad>/buttonEast");
            AddButton(map, "PlacePiton", "<Keyboard>/p", "<Gamepad>/rightShoulder");
            string updated = asset.ToJson(); UnityEngine.Object.DestroyImmediate(asset);
            if (json != updated) { File.WriteAllText(UIBuilder.ActionsPath, updated); AssetDatabase.ImportAsset(UIBuilder.ActionsPath, ImportAssetOptions.ForceSynchronousImport); }
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(UIBuilder.ActionsPath);
        }
        private static void AddButton(InputActionMap map, string name, string keyboard, string gamepad)
        {
            if (map.FindAction(name) != null) return;
            map.AddAction(name, InputActionType.Button, keyboard, expectedControlLayout: "Button").AddBinding(gamepad);
        }
        private static void AddStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            SerializedObject serialized = new SerializedObject(table); SerializedProperty entries = serialized.FindProperty("entries");
            AddEntry(entries, "layer.hub", "Ciudad de Escarcha", "Frostpine Hub");
            AddEntry(entries, "layer.gorge", "Garganta de Escarcha", "Frost Gorge");
            AddEntry(entries, "hud.health", "Vida: {0:0} / {1:0}", "Health: {0:0} / {1:0}");
            AddEntry(entries, "hud.health_depleted", "Sin vida. F1: set health 100 para volver a moverte.", "No health. F1: set health 100 to move again.");
            AddEntry(entries, "traversal.anchor", "WASD / stick: volver a escalar | Sin dirección: descansar", "WASD / stick: resume climbing | No direction: rest");
            AddEntry(entries, "hud.depth", "Profundidad: {0:0} m", "Depth: {0:0} m");
            AddEntry(entries, "hud.pitons", "Pitones: {0:0}", "Pitons: {0:0}");
            AddEntry(entries, "traversal.interact", "E / X: usar cuerda o anclaje", "E / X: use rope or anchor");
            AddEntry(entries, "traversal.piton", "P / RB: colocar pitón y descansar", "P / RB: place piton and rest");
            AddEntry(entries, "traversal.grab", "Mantén clic izquierdo / LT junto a una pared para agarrarte", "Hold left click / LT near a wall to grab it");
            AddEntry(entries, "traversal.controls", "WASD: mover | Ratón: cámara | Shift: correr | Ctrl: agacharse\nEspacio: saltar | Clic izquierdo: agarrarse | Q: soltarse\nP: pitón | E: usar anclaje/cuerda | F1: consola\nConsola: set health 100 / set stamina 100", "WASD: move | Mouse: camera | Shift: sprint | Ctrl: crouch\nSpace: jump | Left click: grab | Q: release\nP: piton | E: use anchor/rope | F1: console\nConsole: set health 100 / set stamina 100");
            serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
        private static void AddEntry(SerializedProperty entries, string key, string es, string en)
        {
            for (int i = 0; i < entries.arraySize; i++) if (entries.GetArrayElementAtIndex(i).FindPropertyRelative("key").stringValue == key) return;
            int index = entries.arraySize; entries.InsertArrayElementAtIndex(index); SerializedProperty entry = entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("key").stringValue = key; entry.FindPropertyRelative("es").stringValue = es; entry.FindPropertyRelative("en").stringValue = en;
        }
        /// <summary>Adds or overwrites a localization entry (used when an item is renamed, e.g. bow -> crossbow).</summary>
        private static void SetEntry(SerializedProperty entries, string key, string es, string en)
        {
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("key").stringValue != key) continue;
                entry.FindPropertyRelative("es").stringValue = es; entry.FindPropertyRelative("en").stringValue = en;
                return;
            }
            AddEntry(entries, key, es, en);
        }
        /// <summary>CI build and idempotency check in an isolated project.</summary>
        public static void RunBatch1()
        {
            try
            {
                UIBuilder.RebuildReady();
                BuildReady(); string guid = AssetDatabase.AssetPathToGUID(PlayerPrefabPath);
                int before = GameObject.Find(GeneratedRoot).GetComponentsInChildren<Transform>(true).Length;
                BuildReady(); int after = GameObject.Find(GeneratedRoot).GetComponentsInChildren<Transform>(true).Length;
                if (before != after || guid != AssetDatabase.AssetPathToGUID(PlayerPrefabPath)) throw new InvalidOperationException("Batch 1 rebuild is not idempotent.");
                int errors = ProjectValidator.Validate();
                if (errors != 0) throw new InvalidOperationException("Project validation failed: " + errors);
                File.WriteAllText("Batch1Validation.txt", "PASS: Batch 1 build, base validation, stable prefab GUID and scene hierarchy.");
                EditorApplication.Exit(0);
            }
            catch (Exception exception) { Debug.LogException(exception); File.WriteAllText("Batch1Validation.txt", exception.ToString()); EditorApplication.Exit(1); }
        }
    }
}
