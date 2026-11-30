using System;
using System.Collections.Generic;
using System.IO;
using Abyss.AI;
using Abyss.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private const string CreatureModelRoot = Constants.ProjectRoot + "/Models/Creatures";
        private const string CreatureAnimRoot = Constants.ProjectRoot + "/Animation/Creatures";
        private const string CreatureRigName = "CreatureRig";
        private const int MaxCreatureRagdollBodies = 18;
        /// <summary>Generated creature models (Tools/AssetWork/Batch7/creatures): one per wildlife species + blind hunter + Guardian.</summary>
        public static readonly string[] CreatureIds = { "frost_wolf", "white_raptor", "giant_insect", "tree_stalker", "rock_scorpion", "dune_worm", "mineral_golem", "sonic_bat", "floral_apex", "blind_seer", "guardian", "blizzard_harrier", "crag_ram", "weeping_toad", "moss_moth" };
        private static readonly string[] CreatureClipNames = { "Idle", "Walk", "Run", "Alert", "Attack", "Hit", "Death", "Windup" };
        private static readonly string[] LoopingCreatureClips = { "Idle", "Walk", "Run", "Alert", "Windup" };
        private static readonly string[] PlaceholderParts = { "FacetedBody", "FacingMuzzle", "EyelessBody", "HearingCrest" };

        /// <summary>Replaces placeholder fauna primitives with the Meshy creatures, rigged and animated in Blender, driven by the
        /// unchanged AI through CreatureAnimator. Runs on the Batch 6 scene after the explorer and traders.</summary>
        private static readonly Dictionary<string, (AnimatorController controller, float[] durations, bool windup)> creatureControllers =
            new Dictionary<string, (AnimatorController, float[], bool)>();

        private static void BuildCreatureModels(GameObject generated)
        {
            creatureControllers.Clear(); // one controller per species per build, shared by duplicates (two floral apexes)
            foreach (WildlifeFSM fauna in generated.GetComponentsInChildren<WildlifeFSM>(true))
                AttachCreature(fauna.gameObject, fauna.gameObject.name, "CreatureModel", fauna, null);
            foreach (BlindVibrationAI hunter in generated.GetComponentsInChildren<BlindVibrationAI>(true))
                AttachCreature(hunter.gameObject, hunter is FinalBossController ? "guardian" : "blind_seer", "BlindModel", null, hunter);
            foreach (TitanAI titan in generated.GetComponentsInChildren<TitanAI>(true))
                AttachCreature(titan.gameObject, titan.Definition.ModelId, "CreatureModel", null, null, titan);
        }

        [Serializable] private struct CreatureCycleSpeeds { public float walk, run; }

        private static void AttachCreature(GameObject actor, string id, string containerName, WildlifeFSM fauna, BlindVibrationAI hunter, TitanAI titan = null)
        {
            string fbx = CreatureModelRoot + "/" + id + ".fbx";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(fbx) == null) return; // optional art
            Transform container = actor.transform.Find(containerName);
            if (container == null) throw new InvalidOperationException(actor.name + " has no " + containerName);
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                Transform child = container.GetChild(i);
                if (child.name == CreatureRigName || Array.IndexOf(PlaceholderParts, child.name) >= 0) Object.DestroyImmediate(child.gameObject);
            }
            Dictionary<string, AnimationClip> clips = ConfigureCreatureImporter(fbx);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), container);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = CreatureRigName;
            model.transform.localPosition = id == "sonic_bat" ? Vector3.up * 1.1f : Vector3.zero; // the bat hovers over its patrol path
            model.transform.localRotation = Quaternion.identity;
            float scale = titan != null ? titan.Definition.ModelScale : 1f;
            if (titan != null) { model.transform.localScale = Vector3.one * scale; model.transform.localPosition = Vector3.down * titan.Definition.ModelSink; }
            Material material = EnsureTexturedMaterial(CreatureModelRoot + "/" + id + ".mat", CreatureModelRoot + "/" + id + "_base_color.png", Color.white);
            float top = 0f;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterial = material; r.gameObject.layer = Constants.EnemyLayer;
                top = Mathf.Max(top, r.bounds.max.y - actor.transform.position.y);
            }
            Animator animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            if (!creatureControllers.TryGetValue(id, out var entry))
            {
                AnimatorController made = CreatureController(id, clips, out float[] madeDurations, out bool madeWindup);
                entry = (made, madeDurations, madeWindup); creatureControllers[id] = entry;
            }
            animator.runtimeAnimatorController = entry.controller;
            float[] durations = entry.durations; bool windup = entry.windup;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            CreatureAnimator driver = actor.GetComponent<CreatureAnimator>();
            if (driver == null) driver = actor.AddComponent<CreatureAnimator>();
            driver.Configure(animator, fauna, hunter, durations, windup);
            if (titan != null) driver.ConfigureTitan(titan);
            TextAsset cycle = AssetDatabase.LoadAssetAtPath<TextAsset>(CreatureModelRoot + "/" + id + "_speeds.json");
            if (cycle != null) { CreatureCycleSpeeds speeds = JsonUtility.FromJson<CreatureCycleSpeeds>(cycle.text); driver.ConfigureCycleSpeeds(speeds.walk * scale, speeds.run * scale); }
            driver.ConfigureRagdoll(BuildCreatureRagdoll(model, animator, SOGenerators.EnsureBalance(), MaxCreatureRagdollBodies));
            // health marker floats above the real silhouette (the Guardian is far taller than its capsule)
            Object brain = fauna != null ? fauna : hunter != null ? (Object)hunter : titan;
            Transform marker = new SerializedObject(brain).FindProperty("marker").objectReferenceValue is GameObject m ? m.transform : null;
            if (marker != null && top > 0f) marker.localPosition = new Vector3(marker.localPosition.x, Mathf.Max(marker.localPosition.y, top + 0.4f), marker.localPosition.z);
        }

        private static Dictionary<string, AnimationClip> ConfigureCreatureImporter(string path)
        {
            ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(path);
            const string marker = "abyss-creature-v2";
            if (importer.userData != marker || importer.clipAnimations.Length == 0)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = true;
                List<ModelImporterClipAnimation> list = new List<ModelImporterClipAnimation>();
                foreach (ModelImporterClipAnimation take in importer.defaultClipAnimations)
                {
                    int at = take.takeName.LastIndexOf("C_", StringComparison.Ordinal);
                    if (at < 0) continue;
                    take.name = take.takeName.Substring(at + 2);
                    take.loopTime = Array.IndexOf(LoopingCreatureClips, take.name) >= 0;
                    take.lockRootRotation = take.lockRootHeightY = take.lockRootPositionXZ = false;
                    list.Add(take);
                }
                importer.clipAnimations = list.ToArray();
                importer.userData = marker;
                importer.SaveAndReimport();
            }
            Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview")) clips[clip.name] = clip;
            foreach (string required in new[] { "Idle", "Walk", "Run", "Alert", "Attack", "Hit", "Death" })
                if (!clips.ContainsKey(required)) throw new InvalidOperationException(path + " is missing clip " + required);
            return clips;
        }

        private static AnimatorController CreatureController(string id, Dictionary<string, AnimationClip> clips, out float[] durations, out bool windup)
        {
            Directory.CreateDirectory(CreatureAnimRoot);
            string path = CreatureAnimRoot + "/" + id + ".controller";
            AssetDatabase.DeleteAsset(path); // recreated each build (idempotent)
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (string name in CreatureClipNames)
            {
                if (!clips.TryGetValue(name, out AnimationClip clip)) continue;
                AnimatorState state = machine.AddState(name); state.motion = clip;
                if (name == "Idle") machine.defaultState = state;
            }
            durations = new[] { clips["Attack"].length, clips["Hit"].length, clips["Death"].length };
            windup = clips.ContainsKey("Windup");
            EditorUtility.SetDirty(controller);
            return controller;
        }
    }
}
