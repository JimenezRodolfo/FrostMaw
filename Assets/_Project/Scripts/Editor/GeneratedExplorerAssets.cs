using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Abyss.EditorTools
{
    /// <summary>Prepares the generated explorer and a standalone art review scene.</summary>
    public static class GeneratedExplorerAssets
    {
        private const string Root = "Assets/_Project/Models/Explorer";
        private const string PrefabPath = Root + "/player_explorer_preview.prefab";
        private const string ScenePath = "Assets/_Project/Scenes/Batch7_ExplorerReview.unity";

        /// <summary>Imports the explorer, creates its material and animation preview, and validates the assets.</summary>
        [MenuItem("Tools/Abyss/Prepare Explorer Preview")]
        public static void Prepare()
        {
            const string texturePath = Root + "/player_explorer_base_color.png";
            AssetDatabase.Refresh();
            TextureImporter textureImporter = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            if (textureImporter == null) throw new InvalidOperationException("Missing explorer texture.");
            textureImporter.textureType = TextureImporterType.Default;
            textureImporter.filterMode = FilterMode.Point;
            textureImporter.textureCompression = TextureImporterCompression.Uncompressed;
            textureImporter.mipmapEnabled = false;
            textureImporter.wrapMode = TextureWrapMode.Clamp;
            textureImporter.npotScale = TextureImporterNPOTScale.None;
            textureImporter.SaveAndReimport();
            foreach (string name in new[] { "player_explorer", "player_explorer_walking", "player_explorer_running" })
            {
                ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(Root + "/" + name + ".fbx");
                if (importer == null) throw new InvalidOperationException("Missing explorer model: " + name);
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.animationCompression = ModelImporterAnimationCompression.Off;
                ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
                foreach (ModelImporterClipAnimation clip in clips)
                {
                    clip.loopTime = true;
                    clip.lockRootPositionXZ = true;
                    clip.lockRootHeightY = true;
                    clip.lockRootRotation = true;
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
            const string materialPath = Root + "/player_explorer.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) throw new InvalidOperationException("Missing URP Unlit shader.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
            material.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(material);
            const string controllerPath = Root + "/player_explorer_preview.controller";
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState state in machine.states) machine.RemoveState(state.state);
            controller.parameters = new[] { new AnimatorControllerParameter { name = "Speed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f } };
            AnimatorState walk = machine.AddState("Walk");
            walk.motion = FindClip(Root + "/player_explorer_walking.fbx");
            AnimatorState run = machine.AddState("Run");
            run.motion = FindClip(Root + "/player_explorer_running.fbx");
            machine.defaultState = walk;
            AnimatorStateTransition toRun = walk.AddTransition(run);
            toRun.hasExitTime = false;
            toRun.duration = 0.15f;
            toRun.AddCondition(AnimatorConditionMode.Greater, 1.5f, "Speed");
            AnimatorStateTransition toWalk = run.AddTransition(walk);
            toWalk.hasExitTime = false;
            toWalk.duration = 0.15f;
            toWalk.AddCondition(AnimatorConditionMode.Less, 1.5f, "Speed");
            EditorUtility.SetDirty(controller);
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/player_explorer.fbx");
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                instance.name = "ExplorerPreview";
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;
                Animator animator = instance.GetComponent<Animator>();
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
            AssetDatabase.SaveAssets();
            BuildReviewScene();
            Validate();
        }

        private static AnimationClip FindClip(string path)
        {
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal)) return clip;
            throw new InvalidOperationException("Missing explorer animation: " + path);
        }

        private static void BuildReviewScene()
        {
            Scene previous = SceneManager.GetActiveScene();
            bool additive = !string.IsNullOrEmpty(previous.path);
            if (!additive && !Application.isBatchMode && previous.rootCount > 0)
                throw new InvalidOperationException("Save the current untitled scene before preparing the explorer preview.");
            Scene review = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, additive ? NewSceneMode.Additive : NewSceneMode.Single);
            SceneManager.SetActiveScene(review);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            for (int i = 0; i < 2; i++)
            {
                GameObject actor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, review);
                actor.name = i == 0 ? "Explorer_Walk" : "Explorer_Run";
                actor.transform.position = new Vector3(i == 0 ? -0.75f : 0.75f, 0f, 0f);
                actor.transform.rotation = Quaternion.Euler(0f, i == 0 ? -20f : 20f, 0f);
                Animator animator = actor.GetComponent<Animator>();
                if (i == 1)
                {
                    const string runPath = Root + "/player_explorer_run_preview.controller";
                    AnimatorController run = AssetDatabase.LoadAssetAtPath<AnimatorController>(runPath);
                    if (run == null) run = AnimatorController.CreateAnimatorControllerAtPath(runPath);
                    AnimatorStateMachine machine = run.layers[0].stateMachine;
                    foreach (ChildAnimatorState state in machine.states) machine.RemoveState(state.state);
                    AnimatorState stateRun = machine.AddState("Run");
                    stateRun.motion = FindClip(Root + "/player_explorer_running.fbx");
                    machine.defaultState = stateRun;
                    animator.runtimeAnimatorController = run;
                    EditorUtility.SetDirty(run);
                }
            }
            Camera camera = new GameObject("ReviewCamera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0f, 1.25f, 5f);
            camera.transform.LookAt(new Vector3(0f, 0.9f, 0f));
            camera.orthographic = true;
            camera.orthographicSize = 1.25f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.30f, 0.39f, 0.52f);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(review, ScenePath);
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (additive) EditorSceneManager.CloseScene(review, true);
        }

        /// <summary>Checks the imported rig, triangle budget, material, clips and preview references.</summary>
        public static void Validate()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) throw new InvalidOperationException("Missing explorer preview prefab.");
            int triangles = 0;
            foreach (SkinnedMeshRenderer renderer in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh mesh = renderer.sharedMesh;
                for (int i = 0; i < mesh.subMeshCount; i++) triangles += (int)mesh.GetIndexCount(i) / 3;
                if (renderer.bones.Length == 0 || renderer.sharedMaterial == null || renderer.sharedMaterial.mainTexture == null)
                    throw new InvalidOperationException("Explorer has missing rig or material references.");
            }
            Animator animator = prefab.GetComponent<Animator>();
            if (triangles < 1 || triangles > 8000 || animator == null || animator.avatar == null || !animator.avatar.isValid || animator.runtimeAnimatorController == null)
                throw new InvalidOperationException("Explorer validation failed: " + triangles + " triangles.");
            if (FindClip(Root + "/player_explorer_walking.fbx").length <= 0f || FindClip(Root + "/player_explorer_running.fbx").length <= 0f)
                throw new InvalidOperationException("Explorer animation is empty.");
            ValidateMotion(prefab, FindClip(Root + "/player_explorer_walking.fbx"));
            ValidateMotion(prefab, FindClip(Root + "/player_explorer_running.fbx"));
            Directory.CreateDirectory("Tools/Validation");
            File.WriteAllText("Tools/Validation/Batch7ExplorerValidation.txt", "PASS: " + triangles + " triangles; valid generic rig; material, texture, walk/run clips and prefab references present. Both clips move at least four bones on the delivered prefab.\n");
            Debug.Log("Explorer asset validation passed: " + triangles + " triangles.");
        }

        private static void ValidateMotion(GameObject prefab, AnimationClip clip)
        {
            GameObject actor = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                Transform[] bones = actor.GetComponentInChildren<SkinnedMeshRenderer>().bones;
                Quaternion[] first = new Quaternion[bones.Length];
                clip.SampleAnimation(actor, clip.length * 0.25f);
                for (int i = 0; i < bones.Length; i++) first[i] = bones[i].localRotation;
                clip.SampleAnimation(actor, clip.length * 0.75f);
                int moving = 0;
                for (int i = 0; i < bones.Length; i++)
                {
                    float angle = Quaternion.Angle(first[i], bones[i].localRotation);
                    if (float.IsNaN(angle) || float.IsInfinity(angle)) throw new InvalidOperationException("Non-finite explorer animation.");
                    if (angle > 1f) moving++;
                }
                if (moving < 4) throw new InvalidOperationException("Explorer clip does not animate the delivered rig: " + clip.name);
                ValidateHands(actor, clip);
                ValidateCycle(actor, clip, bones);
            }
            finally { UnityEngine.Object.DestroyImmediate(actor); }
        }

        private static void ValidateHands(GameObject actor, AnimationClip clip)
        {
            SkinnedMeshRenderer renderer = actor.GetComponentInChildren<SkinnedMeshRenderer>();
            Transform[] bones = renderer.bones;
            Transform[] rest = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/player_explorer.fbx").GetComponentsInChildren<Transform>(true);
            Quaternion[] restRotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                Transform source = Array.Find(rest, bone => bone.name == bones[i].name);
                if (source == null) throw new InvalidOperationException("Missing source bind bone: " + bones[i].name);
                restRotations[i] = source.localRotation;
            }
            bool[] weighted = new bool[bones.Length];
            foreach (BoneWeight weight in renderer.sharedMesh.boneWeights)
            {
                if (weight.weight0 > 0.001f) weighted[weight.boneIndex0] = true;
                if (weight.weight1 > 0.001f) weighted[weight.boneIndex1] = true;
                if (weight.weight2 > 0.001f) weighted[weight.boneIndex2] = true;
                if (weight.weight3 > 0.001f) weighted[weight.boneIndex3] = true;
            }
            clip.SampleAnimation(actor, 0f);
            int fingers = 0;
            foreach (string side in new[] { "Left", "Right" })
                foreach (string digit in new[] { "Thumb", "Index", "Middle", "Ring", "Little" })
                    for (int joint = 1; joint <= (digit == "Thumb" ? 2 : 3); joint++)
                    {
                        string name = side + "Hand" + digit + joint;
                        int index = Array.FindIndex(bones, bone => bone != null && bone.name == name);
                        if (index < 0 || !weighted[index])
                            throw new InvalidOperationException("Missing weighted explorer finger: " + name);
                        if (Quaternion.Angle(restRotations[index], bones[index].localRotation) < 3f)
                            throw new InvalidOperationException("Explorer finger is not posed by the clip: " + name);
                        fingers++;
                    }
            Mesh baked = new Mesh();
            try
            {
                renderer.BakeMesh(baked);
                Vector3[] curled = baked.vertices;
                for (int i = 0; i < bones.Length; i++)
                    if (bones[i].name.Contains("Hand") && bones[i].name != "LeftHand" && bones[i].name != "RightHand")
                        bones[i].localRotation = restRotations[i];
                renderer.BakeMesh(baked);
                Vector3[] opened = baked.vertices;
                float displacement = 0f;
                for (int i = 0; i < curled.Length; i++)
                    displacement = Mathf.Max(displacement, renderer.transform.TransformVector(curled[i] - opened[i]).magnitude);
                if (displacement < 0.01f)
                    throw new InvalidOperationException("Explorer finger curves do not deform the delivered mesh: " + clip.name);
                Debug.Log("Explorer hand validation passed: " + fingers + " weighted phalanges; mesh displacement=" + displacement);
            }
            finally { UnityEngine.Object.DestroyImmediate(baked); }
        }

        private static void ValidateCycle(GameObject actor, AnimationClip clip, Transform[] bones)
        {
            Vector3[] positions = new Vector3[bones.Length];
            Quaternion[] rotations = new Quaternion[bones.Length];
            clip.SampleAnimation(actor, 0f);
            for (int i = 0; i < bones.Length; i++)
            {
                positions[i] = bones[i].localPosition;
                rotations[i] = bones[i].localRotation;
            }
            clip.SampleAnimation(actor, clip.length);
            for (int i = 0; i < bones.Length; i++)
                if (Vector3.Distance(positions[i], bones[i].localPosition) > 0.001f || Quaternion.Angle(rotations[i], bones[i].localRotation) > 0.2f)
                    throw new InvalidOperationException("Explorer loop seam is discontinuous: " + clip.name);
            SkinnedMeshRenderer renderer = actor.GetComponentInChildren<SkinnedMeshRenderer>();
            Mesh baked = new Mesh();
            float minimum = float.MaxValue, maximum = float.MinValue;
            try
            {
                for (int sample = 0; sample <= 32; sample++)
                {
                    clip.SampleAnimation(actor, clip.length * sample / 32f);
                    renderer.BakeMesh(baked);
                    foreach (Vector3 vertex in baked.vertices)
                    {
                        Vector3 world = renderer.transform.TransformPoint(vertex);
                        minimum = Mathf.Min(minimum, world.y);
                        maximum = Mathf.Max(maximum, world.y);
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(baked); }
            if (minimum < -0.005f || maximum > 1.95f || maximum < 1.5f)
                throw new InvalidOperationException("Explorer animation deforms outside the expected world-space bounds: " + clip.name + " min=" + minimum + " max=" + maximum);
            Debug.Log("Explorer loop and skinned ground validation passed: " + clip.name + " min=" + minimum + " max=" + maximum);
        }
    }
}
