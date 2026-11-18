using System;
using System.Collections.Generic;
using System.IO;
using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private const string NpcModelRoot = Constants.ProjectRoot + "/Models/Npcs";
        private const string NpcAnimRoot = Constants.ProjectRoot + "/Animation/Npcs";
        private const string NpcModelName = "NpcModel";
        /// <summary>Hub trader ids with generated low-poly models (Tools/AssetWork/Batch7/npcs/build_npcs.py).</summary>
        public static readonly string[] NpcIds = { "merchant", "smith", "tailor", "cartographer", "elder" };
        private const float SmithStrikeTime = 28f / 48f; // hammer contact frame of the smith loop

        /// <summary>Replaces the capsule traders with their portrait-matched models, each running its own work loop.</summary>
        private static void BuildNpcModels(GameObject generated, Transform player, GameBalanceSO balance, UIThemeSO theme)
        {
            foreach (string id in NpcIds)
            {
                string fbx = NpcModelRoot + "/npc_" + id + ".fbx";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(fbx) == null) continue; // optional art
                Transform npc = FindDeep(generated.transform, "NPC_" + id);
                if (npc == null) throw new InvalidOperationException("Missing trader NPC_" + id);
                Transform old = npc.Find(NpcModelName); if (old != null) Object.DestroyImmediate(old.gameObject);
                Transform capsule = npc.Find("Body");
                if (capsule != null) { Renderer r = capsule.GetComponent<Renderer>(); if (r != null) r.enabled = false; } // collider keeps interaction
                AnimationClip clip = ConfigureNpcImporter(fbx, id);
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), npc);
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                model.name = NpcModelName;
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // faces its counter (-Z) and the plaza
                // Meshy body (pixelized 512 px atlas) + procedural work props (64 px palette) are separate skinned meshes.
                Material material = EnsureTexturedMaterial(NpcModelRoot + "/npc_" + id + ".mat", NpcModelRoot + "/npc_" + id + "_base_color.png", Color.white);
                string propsTexture = NpcModelRoot + "/npc_" + id + "_props_base_color.png";
                Material props = File.Exists(propsTexture) ? EnsureTexturedMaterial(NpcModelRoot + "/npc_" + id + "_props.mat", propsTexture, Color.white) : material;
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                { r.sharedMaterial = r.name.EndsWith("_props") ? props : material; r.shadowCastingMode = ShadowCastingMode.On; }
                Animator animator = model.GetComponent<Animator>();
                if (animator == null) animator = model.AddComponent<Animator>();
                animator.runtimeAnimatorController = NpcController(id, clip);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                ParticleSystem sparks = null; AudioSource voice = null; AudioClip clang = null;
                if (id == "smith")
                {
                    Material spark = ParticleMaterial("FX_Spark", VfxTexture("fx_pixel.png", 8, (x, y) => Color.white), true);
                    sparks = Particles("AnvilSparks", model.transform, spark, 0.2f, 0.45f, 2.5f, 5.5f, 0.06f, 2.2f, 50f, true, 64);
                    sparks.transform.localPosition = new Vector3(0.02f, 1.02f, 0.72f); // anvil face in model space (+Z forward)
                    sparks.transform.localRotation = Quaternion.LookRotation(Vector3.up);
                    ParticleSystem.MainModule main = sparks.main; main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.45f, 0.1f));
                    voice = model.AddComponent<AudioSource>(); voice.playOnAwake = false; voice.spatialBlend = 1f;
                    voice.rolloffMode = AudioRolloffMode.Linear; voice.minDistance = 2f; voice.maxDistance = 22f;
                    clang = Sfx("anvil", CombatSfx.Anvil);
                }
                Transform head = FindDeep(model.transform, "Head");
                model.AddComponent<NpcAmbience>().Configure(animator, head, player, sparks, voice, clang);
            }
        }

        private static AnimationClip ConfigureNpcImporter(string path, string id)
        {
            ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(path);
            string marker = "abyss-npc-v3";
            if (importer.userData != marker || importer.clipAnimations.Length == 0)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = true;
                List<ModelImporterClipAnimation> clips = new List<ModelImporterClipAnimation>();
                foreach (ModelImporterClipAnimation take in importer.defaultClipAnimations)
                {
                    take.name = "Npc_" + id + "_Loop"; take.loopTime = true; take.loopPose = false;
                    take.lockRootRotation = take.lockRootHeightY = take.lockRootPositionXZ = false;
                    if (id == "smith") take.events = new[] { new AnimationEvent { functionName = "OnStrike", time = SmithStrikeTime } };
                    clips.Add(take);
                    break;
                }
                importer.clipAnimations = clips.ToArray();
                importer.userData = marker;
                importer.SaveAndReimport();
            }
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview")) return clip;
            throw new InvalidOperationException("NPC model has no loop clip: " + path);
        }

        private static AnimatorController NpcController(string id, AnimationClip clip)
        {
            Directory.CreateDirectory(NpcAnimRoot);
            string path = NpcAnimRoot + "/npc_" + id + ".controller";
            AssetDatabase.DeleteAsset(path); // recreated each build (idempotent, no stale states)
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorState state = controller.layers[0].stateMachine.AddState("Loop");
            state.motion = clip;
            controller.layers[0].stateMachine.defaultState = state;
            EditorUtility.SetDirty(controller);
            return controller;
        }
    }

}
