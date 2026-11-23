using System;
using System.Collections.Generic;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private const string ExplorerModelRoot = Constants.ProjectRoot + "/Models/Explorer";
        private const string ArmorModelRoot = Constants.ProjectRoot + "/Models/Armor";
        private const string ItemModelRoot = Constants.ProjectRoot + "/Models/Items";
        /// <summary>Hand-held items with fitted pixel-art models (item id prefix of ItemDataSO files).</summary>
        public static readonly string[] HeldToolIds = { "pickaxe", "improvised_pickaxe", "knife" };
        /// <summary>Weapons with fitted pixel-art models.</summary>
        public static readonly string[] HeldWeaponIds = { "spear", "bow", "crystal_sword" };
        /// <summary>Armor set ids that have fitted skinned meshes (asset prefix of ArmorItemSO files).</summary>
        public static readonly string[] SkinnedArmorSets = { "city", "frostpine", "resin", "chitin", "crystal", "hunter", "silent" };
        /// <summary>Rigged base body (84-bone explorer skeleton) with maskable body regions.</summary>
        public const string BaseBodyPath = ExplorerModelRoot + "/player_base_body.fbx";
        private const string GameplayControllerPath = ExplorerModelRoot + "/player_explorer_gameplay.controller";
        private const string SkinnedExplorerName = "ExplorerSkinned";

        /// <summary>Folder holding a set's fitted armor FBX and textures.</summary>
        public static string ArmorSetFolder(string setId) => ArmorModelRoot + "/" + char.ToUpperInvariant(setId[0]) + setId.Substring(1);
        /// <summary>Path of the fitted armor FBX for a set and slot.</summary>
        public static string SkinnedArmorPath(string setId, EquipmentSlot slot) => ArmorSetFolder(setId) + "/armor_" + setId + "_" + SOGenerators.ArmorSuffix(slot) + ".fbx";

        /// <summary>Applies import settings for the skinned explorer body and fitted Frostpine armor.</summary>
        public static void PrepareSkinnedEquipmentAssets()
        {
            ConfigureSkinnedImporter(BaseBodyPath, ModelImporterAvatarSetup.CreateFromThisModel);
            foreach (string setId in SkinnedArmorSets)
                for (int i = 0; i < EquipmentComponent.SlotCount; i++)
                    if (AssetImporter.GetAtPath(SkinnedArmorPath(setId, (EquipmentSlot)i)) != null)
                        ConfigureSkinnedImporter(SkinnedArmorPath(setId, (EquipmentSlot)i), ModelImporterAvatarSetup.NoAvatar);
        }

        private static void ConfigureSkinnedImporter(string path, ModelImporterAvatarSetup avatar)
        {
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("Missing skinned model: " + path);
            bool dirty = importer.animationType != ModelImporterAnimationType.Generic || importer.avatarSetup != avatar
                || importer.importAnimation || importer.materialImportMode != ModelImporterMaterialImportMode.None;
            if (!dirty) return;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = avatar;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
        }

        private static Material EnsureTexturedMaterial(string materialPath, string texturePath, Color tint)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) throw new InvalidOperationException("Missing URP Unlit shader.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            ConfigurePixelTexture(texturePath);
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null) throw new InvalidOperationException("Missing texture: " + texturePath);
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Pixel-art texture import: point filter, no mipmaps, uncompressed (keeps hard texel edges).</summary>
        private static void ConfigurePixelTexture(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing texture: " + path);
            if (importer.filterMode == FilterMode.Point && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed) return;
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        /// <summary>Retargeted explorer action clips (BotW/MIA-referenced), one take per clip.</summary>
        public const string ActionsPath = ExplorerModelRoot + "/player_explorer_actions.fbx";
        private const string ActionImportMarker = "abyss-actions-v8";
        private static readonly string[] LoopingClips = { "Idle", "Walk", "Jog", "Sprint", "Fall", "ClimbUp", "ClimbDown", "ClimbLeft", "ClimbRight", "ClimbIdleL", "ClimbIdleR", "RopeHang", "RopeClimb", "CrouchWalk", "CrouchIdle", "CrossbowAim", "CatchBreath", "Slide" };

        /// <summary>Splits/renames the action takes (Explorer_X -> X), trims long one-shots and flags loops.</summary>
        public static void ConfigureActionImporter()
        {
            ModelImporter importer = AssetImporter.GetAtPath(ActionsPath) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("Missing explorer actions: " + ActionsPath);
            if (importer.userData == ActionImportMarker && importer.clipAnimations.Length > 0) return;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            List<ModelImporterClipAnimation> clips = new List<ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation take in importer.defaultClipAnimations)
            {
                int at = take.takeName.LastIndexOf("Explorer_", StringComparison.Ordinal);
                if (at < 0) continue;
                string name = take.takeName.Substring(at + 9);
                if (name == "AttackCombo")
                {
                    clips.Add(Slice(take, "Attack1", 0f, 0.34f)); clips.Add(Slice(take, "Attack2", 0.34f, 0.67f)); clips.Add(Slice(take, "Attack3", 0.67f, 1f));
                    continue;
                }
                float from = 0f, to = 1f;
                if (name == "LedgeClimbUp") from = 0.45f;
                else if (name == "UseItem") to = 0.55f;
                else if (name == "GetUp") from = 0.35f;
                clips.Add(Slice(take, name, from, to));
            }
            importer.clipAnimations = clips.ToArray();
            importer.userData = ActionImportMarker;
            importer.SaveAndReimport();
        }

        private static ModelImporterClipAnimation Slice(ModelImporterClipAnimation take, string name, float from, float to)
        {
            float length = take.lastFrame - take.firstFrame;
            return new ModelImporterClipAnimation
            {
                name = name, takeName = take.takeName,
                firstFrame = Mathf.Round(take.firstFrame + length * from), lastFrame = Mathf.Round(take.firstFrame + length * to),
                loopTime = Array.IndexOf(LoopingClips, name) >= 0, lockRootRotation = false, lockRootHeightY = false, lockRootPositionXZ = false
            };
        }

        private static AnimationClip ActionClip(string name)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(ActionsPath))
                if (asset is AnimationClip clip && clip.name == name) return clip;
            throw new InvalidOperationException("Missing action clip: " + name);
        }

        private static BlendTree ChildTree(AnimatorController controller, string name, string parameter)
        {
            BlendTree tree = new BlendTree { name = name, blendType = BlendTreeType.Simple1D, blendParameter = parameter, useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(tree, controller);
            return tree;
        }

        /// <summary>Builds the explorer controller: locomotion, crouch, air, BotW 2D climb blend, rope and one-shot states.</summary>
        private static AnimatorController EnsureGameplayController(GameBalanceSO balance, Transform maskRoot, out float[] durations)
        {
            ConfigureActionImporter();
            // Recreated each build so blend-tree sub-assets never accumulate (idempotent).
            AssetDatabase.DeleteAsset(GameplayControllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(GameplayControllerPath);
            foreach (string parameter in new[] { "Speed", "MoveScale", "ClimbX", "ClimbY", "ClimbFoot", "RopeMove" })
                controller.AddParameter(parameter, AnimatorControllerParameterType.Float);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            durations = new float[PlayerAnimatorDriver.StateNames.Length + PlayerAnimatorDriver.UpperStateNames.Length];
            for (int i = 0; i < PlayerAnimatorDriver.StateNames.Length; i++)
            {
                string stateName = PlayerAnimatorDriver.StateNames[i];
                AnimatorState state;
                if (stateName == "Locomotion" || stateName == "Crouch" || stateName == "Climb" || stateName == "Rope")
                {
                    state = controller.CreateBlendTreeInController(stateName, out BlendTree tree, 0);
                    tree.useAutomaticThresholds = false;
                    if (stateName == "Locomotion")
                    {
                        tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "Speed";
                        // thresholds = measured cycle ground speeds -> ~1x playback, no foot skating
                        tree.AddChild(ActionClip("Idle"), 0f);
                        tree.AddChild(ActionClip("Walk"), balance.WalkCycleSpeed);
                        tree.AddChild(ActionClip("Jog"), balance.JogCycleSpeed);
                        tree.AddChild(ActionClip("Sprint"), balance.SprintCycleSpeed);
                        state.speedParameterActive = true; state.speedParameter = "MoveScale";
                    }
                    else if (stateName == "Crouch")
                    {
                        tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "Speed";
                        tree.AddChild(ActionClip("CrouchIdle"), 0f);
                        tree.AddChild(ActionClip("CrouchWalk"), balance.CrouchCycleSpeed);
                        state.speedParameterActive = true; state.speedParameter = "MoveScale";
                    }
                    else if (stateName == "Climb")
                    {
                        // BotW: directional climb cycles blended by stick direction; idle has a mirrored twin for the last-moved side.
                        tree.blendType = BlendTreeType.FreeformDirectional2D; tree.blendParameter = "ClimbX"; tree.blendParameterY = "ClimbY";
                        BlendTree idle = ChildTree(controller, "ClimbIdle", "ClimbFoot");
                        idle.AddChild(ActionClip("ClimbIdleL"), 0f); idle.AddChild(ActionClip("ClimbIdleR"), 1f);
                        tree.AddChild(idle, Vector2.zero);
                        tree.AddChild(ActionClip("ClimbUp"), new Vector2(0f, 1f));
                        tree.AddChild(ActionClip("ClimbDown"), new Vector2(0f, -1f));
                        tree.AddChild(ActionClip("ClimbLeft"), new Vector2(-1f, 0f));
                        tree.AddChild(ActionClip("ClimbRight"), new Vector2(1f, 0f));
                    }
                    else
                    {
                        tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "RopeMove";
                        tree.AddChild(ActionClip("RopeHang"), 0f); tree.AddChild(ActionClip("RopeClimb"), 1f);
                    }
                    durations[i] = 1f;
                }
                else
                {
                    string clipName = stateName == "ClimbRest" ? "ClimbIdleL" : stateName == "AxeChop" ? "PickaxeSwing" : stateName; // the axe reuses the mining swing, faster
                    AnimationClip clip = ActionClip(clipName);
                    state = machine.AddState(stateName);
                    state.motion = clip;
                    durations[i] = clip.length;
                    if (stateName == "DodgeRoll" && balance.DodgeSeconds > 0f)
                    { state.speed = clip.length / balance.DodgeSeconds; durations[i] = balance.DodgeSeconds; } // roll anim spans the gameplay roll exactly
                    if (stateName == "PickaxeSwing" && balance.PickaxeSwingSeconds > 0f)
                    { state.speed = clip.length / balance.PickaxeSwingSeconds; durations[i] = balance.PickaxeSwingSeconds; } // a quick, snappy strike
                    if (stateName == "AxeChop" && balance.AxeChopSeconds > 0f)
                    { state.speed = clip.length / balance.AxeChopSeconds; durations[i] = balance.AxeChopSeconds; } // short woodcutter chop
                }
                if (stateName == "Locomotion") machine.defaultState = state;
            }
            AddUpperBodyLayer(controller, balance, maskRoot, durations);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        /// <summary>Crossbow layer masked to Spine02 and below (torso, arms, head) so legs keep the base locomotion while aiming.</summary>
        private static void AddUpperBodyLayer(AnimatorController controller, GameBalanceSO balance, Transform maskRoot, float[] durations)
        {
            // Paths must be relative to the Animator (clip bindings are "Armature/Hips/..."); AvatarMask.AddTransformPath
            // records scene-relative paths when the model sits inside a hierarchy, which silently matches nothing.
            AvatarMask mask = new AvatarMask { name = "UpperBodyMask" };
            Transform[] all = maskRoot.GetComponentsInChildren<Transform>(true);
            mask.transformCount = all.Length;
            for (int i = 0; i < all.Length; i++)
            {
                string path = AnimationUtility.CalculateTransformPath(all[i], maskRoot);
                mask.SetTransformPath(i, path);
                mask.SetTransformActive(i, path.EndsWith("/Spine02") || path.Contains("/Spine02/"));
            }
            AssetDatabase.AddObjectToAsset(mask, controller);
            controller.AddLayer("UpperBody");
            AnimatorControllerLayer[] layers = controller.layers;
            layers[PlayerAnimatorDriver.UpperLayer].avatarMask = mask;
            layers[PlayerAnimatorDriver.UpperLayer].defaultWeight = 0f;
            layers[PlayerAnimatorDriver.UpperLayer].blendingMode = AnimatorLayerBlendingMode.Override;
            controller.layers = layers;
            AnimatorStateMachine upper = controller.layers[PlayerAnimatorDriver.UpperLayer].stateMachine;
            int offset = PlayerAnimatorDriver.StateNames.Length;
            for (int i = 0; i < PlayerAnimatorDriver.UpperStateNames.Length; i++)
            {
                string name = PlayerAnimatorDriver.UpperStateNames[i];
                AnimatorState state = upper.AddState(name);
                if (name == "UpperEmpty") { upper.defaultState = state; durations[offset + i] = 0f; continue; }
                AnimationClip clip = ActionClip(name);
                state.motion = clip;
                durations[offset + i] = clip.length;
                if (name == "CrossbowReload" && balance.CrossbowReloadSeconds > 0f)
                {
                    state.speed = clip.length / balance.CrossbowReloadSeconds; // crank animation always matches the gameplay reload
                    durations[offset + i] = balance.CrossbowReloadSeconds;
                }
            }
        }

        private static void CollectBones(Transform root, Dictionary<string, Transform> bones)
        {
            if (!bones.ContainsKey(root.name)) bones.Add(root.name, root);
            for (int i = 0; i < root.childCount; i++) CollectBones(root.GetChild(i), bones);
        }

        private static GameObject SkinnedArmorPiece(string fbxPath, Transform parent, Dictionary<string, Transform> bones, Material material, string name)
        {
            GameObject source = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath));
            try
            {
                SkinnedMeshRenderer from = source.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if (from == null) throw new InvalidOperationException("Armor has no skinned mesh: " + fbxPath);
                Transform[] mapped = new Transform[from.bones.Length];
                for (int i = 0; i < mapped.Length; i++)
                    if (!bones.TryGetValue(from.bones[i].name, out mapped[i])) throw new InvalidOperationException("Armor bone missing on body: " + from.bones[i].name);
                GameObject piece = new GameObject(name) { layer = Constants.PlayerLayer };
                piece.transform.SetParent(parent, false);
                SkinnedMeshRenderer to = piece.AddComponent<SkinnedMeshRenderer>();
                to.sharedMesh = from.sharedMesh;
                to.bones = mapped;
                to.rootBone = bones[from.rootBone != null ? from.rootBone.name : "Hips"];
                to.localBounds = from.localBounds;
                to.sharedMaterial = material;
                to.updateWhenOffscreen = false;
                return piece;
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>Replaces the primitive mannequin with the skinned base body, animator and fitted Frostpine armor.</summary>
        private static void BuildSkinnedExplorer(Transform player, GameBalanceSO balance)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(BaseBodyPath);
            if (model == null) return; // optional Batch 7 art not present
            PrepareSkinnedEquipmentAssets();
            Transform mannequin = player.Find("ExplorerMannequin");
            if (mannequin != null) mannequin.gameObject.SetActive(false);
            Transform previous = player.Find(SkinnedExplorerName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(model, player);
            PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            body.name = SkinnedExplorerName;
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
            CollectBones(body.transform, bones);
            Vector3 facing = player.InverseTransformPoint(bones["headfront"].position) - player.InverseTransformPoint(bones["Head"].position);
            if (facing.z < 0f) body.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            foreach (Transform t in body.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Constants.PlayerLayer;
            Material skin = EnsureTexturedMaterial(ExplorerModelRoot + "/player_base_body.mat", ExplorerModelRoot + "/player_base_body_base_color.png", Color.white);
            foreach (SkinnedMeshRenderer r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.sharedMaterial = skin;
            Animator animator = body.GetComponent<Animator>();
            if (animator == null) animator = body.AddComponent<Animator>();
            animator.runtimeAnimatorController = EnsureGameplayController(balance, body.transform, out float[] clipDurations);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            EquipmentComponent equipment = player.GetComponent<EquipmentComponent>();
            SerializedObject visuals = new SerializedObject(player.GetComponent<ArmorVisuals>());
            SerializedProperty variants = visuals.FindProperty("variants");
            foreach (string setId in SkinnedArmorSets)
            {
                for (int i = 0; i < EquipmentComponent.SlotCount; i++)
                {
                    EquipmentSlot slot = (EquipmentSlot)i;
                    string fbx = SkinnedArmorPath(setId, slot);
                    GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                    ArmorItemSO data = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + setId + "_" + SOGenerators.ArmorSuffix(slot) + ".asset");
                    if (asset == null || data == null) continue;
                    string id = "armor_" + setId + "_" + SOGenerators.ArmorSuffix(slot), folder = ArmorSetFolder(setId);
                    string texture = folder + "/" + id + "_base_color.png";
                    GameObject intact = SkinnedArmorPiece(fbx, body.transform, bones, EnsureTexturedMaterial(folder + "/" + id + ".mat", texture, Color.white), id + "_intact");
                    GameObject worn = SkinnedArmorPiece(fbx, body.transform, bones, EnsureTexturedMaterial(folder + "/" + id + "_worn.mat", texture, balance.ArmorWornTint), id + "_worn");
                    if (slot == EquipmentSlot.Head)
                    {
                        // hoods are single open shells without lining: render both faces so the inside is not see-through
                        SetDoubleSided(intact.GetComponent<Renderer>().sharedMaterial);
                        SetDoubleSided(worn.GetComponent<Renderer>().sharedMaterial);
                    }
                    intact.SetActive(false); worn.SetActive(false);
                    // Catalog data keeps the primitive placeholders so earlier-batch scenes stay valid;
                    // fitted skinned pieces are bound only here, in the cumulative scene.
                    RestorePlaceholderMeshes(data);
                    for (int v = 0; v < variants.arraySize; v++)
                    {
                        SerializedProperty binding = variants.GetArrayElementAtIndex(v);
                        if (binding.FindPropertyRelative("definition").objectReferenceValue != data) continue;
                        DestroyBound(binding.FindPropertyRelative("intact"));
                        DestroyBound(binding.FindPropertyRelative("worn"));
                        binding.FindPropertyRelative("intact").objectReferenceValue = intact;
                        binding.FindPropertyRelative("worn").objectReferenceValue = worn;
                    }
                }
            }
            BuildHeldItems(player, body.transform, bones, balance);
            List<BodyRegionMask.Region> regions = BuildBodyRegions(body.transform);
            visuals.ApplyModifiedPropertiesWithoutUndo();
            body.AddComponent<BodyRegionMask>().Configure(equipment, regions.ToArray());
            PlayerAnimatorDriver driver = player.GetComponent<PlayerAnimatorDriver>();
            if (driver == null) driver = player.gameObject.AddComponent<PlayerAnimatorDriver>();
            driver.Configure(animator, player.GetComponent<ThirdPersonClimbController>(), player.GetComponent<CharacterController>(), player.GetComponent<StaminaComponent>(), balance, clipDurations);
            driver.ConfigureRagdoll(BuildExplorerRagdoll(body, animator, balance)); // death goes limp instead of a canned fall
        }

        /// <summary>Parses body_mask_[slot]__[set-set] renderers into mask regions (hidden while one of those sets is worn).</summary>
        private static List<BodyRegionMask.Region> BuildBodyRegions(Transform body)
        {
            List<BodyRegionMask.Region> regions = new List<BodyRegionMask.Region>();
            foreach (SkinnedMeshRenderer renderer in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                string name = renderer.name;
                if (!name.StartsWith("body_mask_", StringComparison.Ordinal)) continue;
                int split = name.IndexOf("__", StringComparison.Ordinal);
                if (split < 0) continue;
                string slotName = name.Substring(10, split - 10);
                EquipmentSlot slot = EquipmentSlot.Head; bool known = false;
                for (int i = 0; i < EquipmentComponent.SlotCount; i++)
                    if (SOGenerators.ArmorSuffix((EquipmentSlot)i) == slotName) { slot = (EquipmentSlot)i; known = true; }
                if (!known) continue;
                List<ArmorItemSO> covering = new List<ArmorItemSO>();
                foreach (string setId in name.Substring(split + 2).Split('-'))
                {
                    ArmorItemSO data = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + setId + "_" + slotName + ".asset");
                    if (data != null) covering.Add(data);
                }
                if (covering.Count > 0) regions.Add(new BodyRegionMask.Region { slot = slot, renderer = renderer, covering = covering.ToArray() });
            }
            return regions;
        }

        private static void RestorePlaceholderMeshes(ArmorItemSO data)
        {
            string folder = Constants.ProjectRoot + "/Prefabs/Placeholders/";
            GameObject intact = AssetDatabase.LoadAssetAtPath<GameObject>(folder + data.ItemId + "_intact.prefab");
            GameObject worn = AssetDatabase.LoadAssetAtPath<GameObject>(folder + data.ItemId + "_worn.prefab");
            if (intact == null || worn == null) return;
            SerializedObject definition = new SerializedObject(data);
            definition.FindProperty("intactMesh").objectReferenceValue = intact;
            definition.FindProperty("wornMesh").objectReferenceValue = worn;
            if (definition.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(data);
        }

        private static Transform Holder(string name, Transform parent)
        {
            Transform holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.gameObject.layer = Constants.PlayerLayer;
            return holder;
        }

        private static GameObject HeldModel(string id, Transform socket, Material material, string suffix)
        {
            string path = ItemModelRoot + "/item_" + id + ".fbx";
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) return null;
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer != null && (importer.materialImportMode != ModelImporterMaterialImportMode.None || importer.importAnimation))
            { importer.materialImportMode = ModelImporterMaterialImportMode.None; importer.importAnimation = false; importer.animationType = ModelImporterAnimationType.None; importer.SaveAndReimport(); }
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, socket);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "item_" + id + suffix;
            model.transform.localPosition = Vector3.zero; model.transform.localRotation = Quaternion.identity;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterial = material; r.gameObject.layer = Constants.PlayerLayer; }
            model.SetActive(false);
            return model;
        }

        /// <summary>Puts the fitted tool/weapon models in the explorer's right hand and rebinds Weapon/HeldTool visuals.</summary>
        private static void BuildHeldItems(Transform player, Transform body, Dictionary<string, Transform> bones, GameBalanceSO balance)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ItemModelRoot + "/item_pickaxe.fbx") == null) return;
            // Sockets are bone-parented empties exported from Blender (equipment_pilot/sockets.py): identical transforms
            // in Blender previews, the authored crossbow aim and Unity, with no handedness conversion in code.
            if (!bones.TryGetValue("RightHandSocket", out Transform hand) || !bones.TryGetValue("BackSocketWeapon", out Transform weaponBack)
                || !bones.TryGetValue("BackSocketTool", out Transform toolBack))
                throw new InvalidOperationException("player_base_body.fbx is missing the item socket empties.");
            Transform weaponHolder = Holder("WeaponHolder", weaponBack), toolHolder = Holder("ToolHolder", toolBack);
            Material Mat(string id, bool worn) => EnsureTexturedMaterial(ItemModelRoot + "/item_" + id + (worn ? "_worn.mat" : ".mat"),
                ItemModelRoot + "/item_" + id + "_base_color.png", worn ? balance.ArmorWornTint : Color.white);
            WeaponVisuals weapons = player.GetComponent<WeaponVisuals>();
            if (weapons != null)
            {
                SerializedProperty views = new SerializedObject(weapons).FindProperty("bindings");
                for (int v = 0; v < views.arraySize; v++)
                {
                    SerializedProperty binding = views.GetArrayElementAtIndex(v);
                    ItemDataSO data = binding.FindPropertyRelative("definition").objectReferenceValue as ItemDataSO;
                    if (data == null || Array.IndexOf(HeldWeaponIds, data.ItemId) < 0) continue;
                    GameObject intact = HeldModel(data.ItemId, weaponHolder, Mat(data.ItemId, false), "_intact"), worn = HeldModel(data.ItemId, weaponHolder, Mat(data.ItemId, true), "_worn");
                    if (intact == null) continue;
                    DestroyBound(binding.FindPropertyRelative("intact")); DestroyBound(binding.FindPropertyRelative("worn"));
                    binding.FindPropertyRelative("intact").objectReferenceValue = intact;
                    binding.FindPropertyRelative("worn").objectReferenceValue = worn;
                }
                views.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }
            List<HeldToolVisuals.Binding> tools = new List<HeldToolVisuals.Binding>();
            foreach (string id in HeldToolIds)
            {
                ItemDataSO data = LoadItem(id);
                GameObject intact = HeldModel(id, toolHolder, Mat(id, false), "_intact"), worn = HeldModel(id, toolHolder, Mat(id, true), "_worn");
                if (data != null && intact != null) tools.Add(new HeldToolVisuals.Binding { definition = data, intact = intact, worn = worn });
            }
            HeldToolVisuals held = player.GetComponent<HeldToolVisuals>();
            if (held == null) held = player.gameObject.AddComponent<HeldToolVisuals>();
            held.Configure(player.GetComponent<InventoryComponent>(), balance, tools.ToArray());
            HeldItemSwitcher switcher = player.GetComponent<HeldItemSwitcher>();
            if (switcher == null) switcher = player.gameObject.AddComponent<HeldItemSwitcher>();
            switcher.Configure(hand, weaponBack, toolBack, weaponHolder, toolHolder, player.GetComponent<InventoryComponent>(), balance);
            // The generic tool cubes stay for durability logic but are no longer drawn on the skinned explorer.
            foreach (string name in new[] { "IntactTool", "WornTool" })
            {
                Transform cube = player.Find(name);
                if (cube != null) foreach (Renderer r in cube.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
        }

        private static void SetDoubleSided(Material material)
        {
            if (!material.HasProperty("_Cull")) return;
            material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            material.doubleSidedGI = true;
            EditorUtility.SetDirty(material);
        }

        private static void DestroyBound(SerializedProperty property)
        {
            GameObject old = property.objectReferenceValue as GameObject;
            if (old != null && old.scene.IsValid()) Object.DestroyImmediate(old);
        }
    }
}
