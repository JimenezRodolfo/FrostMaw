using System;
using System.IO;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Abyss.EditorTools
{
    /// <summary>Batchmode check for the skinned base body and all fitted armor sets.</summary>
    public static class Batch7EquipmentPilotValidation
    {
        private const string ReportPath = "Tools/Validation/Batch7EquipmentPilotValidation.txt";

        /// <summary>Rebuilds the cumulative scene twice (idempotency) and validates skeleton binding, armor variants and body masks.</summary>
        public static void Run()
        {
            try
            {
                AssetDatabase.Refresh();
                BatchSceneBuilder.BuildBatch6Ready();
                BatchSceneBuilder.BuildBatch6Ready();
                string summary = Validate();
                int project = ProjectValidator.Validate();
                if (project != 0) throw new InvalidOperationException("ProjectValidator errors: " + project);
                Directory.CreateDirectory("Tools/Validation");
                File.WriteAllText(ReportPath, "PASS: " + summary + "\n");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Directory.CreateDirectory("Tools/Validation");
                File.WriteAllText(ReportPath, "FAIL: " + exception + "\n");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Checks the upper-body crossbow layer and every combat-feel component is generated and wired.</summary>
        private static string ValidateCombatFeel(Scene scene, Transform player, AnimatorController animController)
        {
            if (animController.layers.Length <= PlayerAnimatorDriver.UpperLayer) throw new InvalidOperationException("Missing upper-body animator layer.");
            AnimatorControllerLayer upper = animController.layers[PlayerAnimatorDriver.UpperLayer];
            if (upper.avatarMask == null) throw new InvalidOperationException("Upper-body layer has no avatar mask.");
            int active = 0; bool legsMasked = true, armMatchesClip = false;
            for (int i = 0; i < upper.avatarMask.transformCount; i++)
            {
                if (!upper.avatarMask.GetTransformActive(i)) continue;
                active++;
                string path = upper.avatarMask.GetTransformPath(i);
                if (path.Contains("UpLeg")) legsMasked = false;
                if (path == "Armature/Hips/Spine02/Spine01/Spine/RightShoulder/RightArm") armMatchesClip = true; // same path as the clip curves
            }
            if (active < 10 || !legsMasked) throw new InvalidOperationException("Upper-body mask must cover the spine/arms and exclude the legs.");
            if (!armMatchesClip) throw new InvalidOperationException("Upper-body mask paths are not relative to the Animator (clip curves would be ignored).");
            int upperStates = 0;
            foreach (ChildAnimatorState child in upper.stateMachine.states)
            {
                upperStates++;
                if (child.state.name != "UpperEmpty" && child.state.motion == null) throw new InvalidOperationException("Upper state without motion: " + child.state.name);
            }
            if (upperStates != PlayerAnimatorDriver.UpperStateNames.Length) throw new InvalidOperationException("Expected " + PlayerAnimatorDriver.UpperStateNames.Length + " upper states.");
            if (player.GetComponent<CombatFeelDirector>() == null) throw new InvalidOperationException("Missing CombatFeelDirector.");
            CombatImpactEffects effects = null; Abyss.UI.CrossbowReticle reticle = null; Abyss.UI.DamagePopups popups = null; TargetHitReaction dummyReaction = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (effects == null) effects = root.GetComponentInChildren<CombatImpactEffects>(true);
                if (reticle == null) reticle = root.GetComponentInChildren<Abyss.UI.CrossbowReticle>(true);
                if (popups == null) popups = root.GetComponentInChildren<Abyss.UI.DamagePopups>(true);
                CombatTrainingDummy dummy = root.GetComponentInChildren<CombatTrainingDummy>(true);
                if (dummy != null && dummyReaction == null) dummyReaction = dummy.GetComponent<TargetHitReaction>();
            }
            if (effects == null || reticle == null || popups == null || dummyReaction == null) throw new InvalidOperationException("Combat feel VFX/HUD/target reaction missing.");
            SerializedObject fx = new SerializedObject(effects);
            foreach (string clip in new[] { "swing", "hit", "heavy", "thunk", "shot", "aim", "crank", "loaded", "evade", "step", "land", "pant" })
                if (fx.FindProperty("clips." + clip).objectReferenceValue == null) throw new InvalidOperationException("Missing combat sound: " + clip);
            foreach (string system in new[] { "sparks", "flash", "dust" })
                if (fx.FindProperty(system).objectReferenceValue == null) throw new InvalidOperationException("Missing particle system: " + system);
            WeaponTrails trails = player.GetComponent<WeaponTrails>();
            int trailCount = trails != null ? new SerializedObject(trails).FindProperty("trails").arraySize : 0;
            if (trailCount < 4) throw new InvalidOperationException("Expected spear and sword trails (intact + worn), found " + trailCount);
            return "upper-body crossbow layer (" + active + " masked bones, aim/fire/reload), hit-stop/shake director, 3 particle systems + 12 synthesized SFX, roll + 4-way climb dash, " + trailCount + " weapon trails, animated sight, damage numbers, target reactions";
        }

        /// <summary>Every Hub trader shows its generated model with a looping clip, look-at and a hidden placeholder capsule.</summary>
        private static string ValidateNpcModels(Scene scene)
        {
            int models = 0, maxTris = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (NpcAmbience npc in root.GetComponentsInChildren<NpcAmbience>(true))
                {
                    Animator animator = npc.GetComponent<Animator>();
                    if (animator == null || animator.runtimeAnimatorController == null || animator.runtimeAnimatorController.animationClips.Length != 1)
                        throw new InvalidOperationException(npc.transform.parent.name + " has no loop animator.");
                    AnimationClip clip = animator.runtimeAnimatorController.animationClips[0];
                    if (!clip.isLooping || clip.length < 1f) throw new InvalidOperationException(clip.name + " must be a looping work cycle.");
                    if (npc.transform.parent.name == "NPC_smith" && clip.events.Length == 0) throw new InvalidOperationException("Smith loop needs its strike event.");
                    SerializedObject s = new SerializedObject(npc);
                    if (s.FindProperty("head").objectReferenceValue == null || s.FindProperty("player").objectReferenceValue == null) throw new InvalidOperationException("NPC look-at not wired.");
                    Transform body = npc.transform.parent.Find("Body");
                    if (body != null && body.GetComponent<Renderer>().enabled) throw new InvalidOperationException("Placeholder capsule still visible on " + npc.transform.parent.name);
                    int tris = 0; foreach (SkinnedMeshRenderer r in npc.GetComponentsInChildren<SkinnedMeshRenderer>(true)) tris += r.sharedMesh.triangles.Length / 3;
                    if (tris > 8000) throw new InvalidOperationException(npc.transform.parent.name + " exceeds the 8000-tri character budget: " + tris);
                    maxTris = Mathf.Max(maxTris, tris);
                    models++;
                }
            if (models != BatchSceneBuilder.NpcIds.Length) throw new InvalidOperationException("Expected " + BatchSceneBuilder.NpcIds.Length + " trader models, found " + models);
            return models + " animated trader models (max " + maxTris + " tris, looping work cycles, look-at, smith strike sparks)";
        }

        /// <summary>Every wildlife, blind hunter and the Guardian carries its animated Meshy creature with a full clip set.</summary>
        private static string ValidateCreatures(Scene scene)
        {
            int brains = 0, rigged = 0, maxTris = 0, titans = 0, ragdolls = 0; System.Collections.Generic.HashSet<string> species = new System.Collections.Generic.HashSet<string>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                int giants = root.GetComponentsInChildren<Abyss.AI.TitanAI>(true).Length; titans += giants;
                brains += root.GetComponentsInChildren<Abyss.AI.WildlifeFSM>(true).Length + root.GetComponentsInChildren<Abyss.AI.BlindVibrationAI>(true).Length + giants;
                foreach (Abyss.AI.CreatureAnimator driver in root.GetComponentsInChildren<Abyss.AI.CreatureAnimator>(true))
                {
                    Animator animator = new SerializedObject(driver).FindProperty("animator").objectReferenceValue as Animator;
                    if (animator == null || animator.runtimeAnimatorController == null) throw new InvalidOperationException(driver.name + " has no creature animator.");
                    if (animator.runtimeAnimatorController.animationClips.Length < 7) throw new InvalidOperationException(driver.name + " is missing creature clips.");
                    foreach (string placeholder in new[] { "FacetedBody", "FacingMuzzle", "EyelessBody", "HearingCrest" })
                        foreach (Transform t in driver.GetComponentsInChildren<Transform>(true)) if (t.name == placeholder) throw new InvalidOperationException(driver.name + " still shows placeholder " + placeholder);
                    foreach (SkinnedMeshRenderer r in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { maxTris = Mathf.Max(maxTris, r.sharedMesh.triangles.Length / 3); species.Add(r.sharedMesh.name); }
                    Abyss.Core.RagdollRig ragdoll = driver.Ragdoll;
                    if (ragdoll == null || ragdoll.BodyCount < 3 || ragdoll.gameObject != animator.gameObject) throw new InvalidOperationException(driver.name + " has no death ragdoll.");
                    foreach (Rigidbody body in animator.GetComponentsInChildren<Rigidbody>(true))
                        if (!body.isKinematic || body.gameObject.layer != Abyss.Core.Constants.RagdollLayer) throw new InvalidOperationException(driver.name + " ragdoll body " + body.name + " must start kinematic on the Ragdoll layer.");
                    foreach (Collider shape in animator.GetComponentsInChildren<Collider>(true))
                        if (shape.gameObject.layer == Abyss.Core.Constants.RagdollLayer && shape.enabled) throw new InvalidOperationException(driver.name + " ragdoll collider " + shape.name + " must start disabled.");
                    ragdolls++; rigged++;
                }
            }
            if (rigged != brains || rigged == 0) throw new InvalidOperationException("Creature models on " + rigged + " of " + brains + " AI actors.");
            if (titans != BatchSceneBuilder.TitanIds.Length) throw new InvalidOperationException("Expected " + BatchSceneBuilder.TitanIds.Length + " colossi, found " + titans + ".");
            return rigged + " animated creatures (" + species.Count + " species, " + titans + " colossi, " + ragdolls + " ragdolls, max " + maxTris + " tris)";
        }

        /// <summary>Validates the generated Batch 6 scene; returns a short summary.</summary>
        public static string Validate()
        {
            Scene scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch6ScenePath);
            if (!scene.IsValid()) throw new InvalidOperationException("Batch 6 scene not loaded.");
            ThirdPersonClimbController controller = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                controller = root.GetComponentInChildren<ThirdPersonClimbController>(true);
                if (controller != null) break;
            }
            if (controller == null) throw new InvalidOperationException("Player not found.");
            Transform player = controller.transform;
            int skinnedRoots = 0;
            for (int i = 0; i < player.childCount; i++) if (player.GetChild(i).name == "ExplorerSkinned") skinnedRoots++;
            if (skinnedRoots != 1) throw new InvalidOperationException("Expected exactly one ExplorerSkinned, found " + skinnedRoots);
            Transform body = player.Find("ExplorerSkinned");
            Animator animator = body.GetComponent<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isValid || animator.runtimeAnimatorController == null)
                throw new InvalidOperationException("Explorer animator/avatar invalid.");
            AnimatorController animController = animator.runtimeAnimatorController as AnimatorController;
            if (animController == null) throw new InvalidOperationException("Explorer controller missing.");
            int states = 0;
            foreach (ChildAnimatorState child in animController.layers[0].stateMachine.states)
            {
                states++;
                if (child.state.motion == null) throw new InvalidOperationException("State without motion: " + child.state.name);
            }
            if (states != PlayerAnimatorDriver.StateNames.Length) throw new InvalidOperationException("Expected " + PlayerAnimatorDriver.StateNames.Length + " animator states, found " + states);
            SerializedProperty durations = new SerializedObject(player.GetComponent<PlayerAnimatorDriver>()).FindProperty("durations");
            if (durations == null || durations.arraySize != states + PlayerAnimatorDriver.UpperStateNames.Length) throw new InvalidOperationException("Driver clip durations not wired.");
            string feel = ValidateCombatFeel(scene, player, animController) + "; " + ValidateNpcModels(scene) + "; " + ValidateCreatures(scene);
            if (player.GetComponent<PlayerAnimatorDriver>() == null) throw new InvalidOperationException("Missing PlayerAnimatorDriver.");
            Abyss.Core.RagdollRig explorerRagdoll = player.GetComponent<PlayerAnimatorDriver>().Ragdoll;
            if (explorerRagdoll == null || explorerRagdoll.BodyCount < 9) throw new InvalidOperationException("Explorer death ragdoll missing or incomplete.");
            Transform thigh = Find(body, "LeftUpLeg"), shin = Find(body, "LeftLeg");
            int moving = 0;
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                // cyclic locomotion/climb clips must visibly drive the base body's legs (proves path binding)
                if (clip.name != "Walk" && clip.name != "Jog" && clip.name != "Sprint"
                    && clip.name != "ClimbUp" && clip.name != "ClimbLeft" && clip.name != "CrouchWalk") continue;
                moving++;
                Quaternion restThigh = thigh.localRotation, restShin = shin.localRotation;
                float moved = 0f;
                for (int s = 1; s <= 4; s++)
                {
                    clip.SampleAnimation(body.gameObject, clip.length * s / 4f);
                    moved = Mathf.Max(moved, Quaternion.Angle(restThigh, thigh.localRotation), Quaternion.Angle(restShin, shin.localRotation));
                }
                thigh.localRotation = restThigh; shin.localRotation = restShin;
                if (moved < 10f) throw new InvalidOperationException(clip.name + " does not drive the base body legs (" + moved + " deg).");
            }
            if (moving < 6) throw new InvalidOperationException("Expected walk/jog/sprint/climb/crouch cycles in the controller, checked " + moving);
            Transform mannequin = player.Find("ExplorerMannequin");
            if (mannequin != null && mannequin.gameObject.activeSelf) throw new InvalidOperationException("Primitive mannequin still visible.");
            Vector3 front = player.InverseTransformPoint(Find(body, "headfront").position) - player.InverseTransformPoint(Find(body, "Head").position);
            if (front.z <= 0f) throw new InvalidOperationException("Explorer does not face player forward.");

            SerializedProperty variants = new SerializedObject(player.GetComponent<ArmorVisuals>()).FindProperty("variants");
            int fitted = 0, triangles = 0;
            foreach (string setId in BatchSceneBuilder.SkinnedArmorSets)
            for (int i = 0; i < EquipmentComponent.SlotCount; i++)
            {
                ArmorItemSO data = AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + setId + "_" + SOGenerators.ArmorSuffix((EquipmentSlot)i) + ".asset");
                for (int v = 0; v < variants.arraySize; v++)
                {
                    SerializedProperty binding = variants.GetArrayElementAtIndex(v);
                    if (binding.FindPropertyRelative("definition").objectReferenceValue != data) continue;
                    foreach (string field in new[] { "intact", "worn" })
                    {
                        GameObject view = binding.FindPropertyRelative(field).objectReferenceValue as GameObject;
                        SkinnedMeshRenderer smr = view != null ? view.GetComponent<SkinnedMeshRenderer>() : null;
                        if (smr == null || smr.sharedMesh == null || smr.sharedMaterial == null) throw new InvalidOperationException(data.ItemId + " " + field + " is not a skinned armor piece.");
                        Texture tex = smr.sharedMaterial.GetTexture("_BaseMap");
                        if (tex == null || tex.filterMode != FilterMode.Point || tex.width > 1024) throw new InvalidOperationException(data.ItemId + " texture is not a point-filtered pixel texture.");
                        foreach (Transform bone in smr.bones)
                            if (bone == null || !bone.IsChildOf(body)) throw new InvalidOperationException(data.ItemId + " bone not bound to the explorer skeleton.");
                        if (view.activeSelf) throw new InvalidOperationException(data.ItemId + " visual must start hidden.");
                        triangles = Mathf.Max(triangles, smr.sharedMesh.triangles.Length / 3);
                        fitted++;
                    }
                }
            }
            int expected = BatchSceneBuilder.SkinnedArmorSets.Length * EquipmentComponent.SlotCount * 2;
            if (fitted != expected) throw new InvalidOperationException("Expected " + expected + " fitted armor variants, found " + fitted);
            HeldToolVisuals held = player.GetComponent<HeldToolVisuals>();
            SerializedProperty heldBindings = held != null ? new SerializedObject(held).FindProperty("bindings") : null;
            if (heldBindings == null || heldBindings.arraySize != BatchSceneBuilder.HeldToolIds.Length) throw new InvalidOperationException("Held tool models not bound.");
            int heldModels = 0;
            foreach (string holderName in new[] { "WeaponHolder", "ToolHolder" })
                foreach (Transform child in Find(body, holderName)) { heldModels++; if (child.gameObject.activeSelf) throw new InvalidOperationException(child.name + " must start hidden."); }
            if (Find(body, "WeaponHolder").parent.name != "BackSocketWeapon" || Find(body, "ToolHolder").parent.name != "BackSocketTool") throw new InvalidOperationException("Weapon and tool must start sheathed on the back.");
            if (Find(body, "RightHandSocket").parent.name != "RightHand") throw new InvalidOperationException("Hand socket must be parented to the RightHand bone.");
            if (player.GetComponent<HeldItemSwitcher>() == null) throw new InvalidOperationException("Missing HeldItemSwitcher.");
            if (heldModels != (BatchSceneBuilder.HeldToolIds.Length + BatchSceneBuilder.HeldWeaponIds.Length) * 2) throw new InvalidOperationException("Expected 12 held item models, found " + heldModels);
            BodyRegionMask mask = body.GetComponent<BodyRegionMask>();
            SerializedProperty regions = mask != null ? new SerializedObject(mask).FindProperty("regions") : null;
            if (regions == null || regions.arraySize < EquipmentComponent.SlotCount) throw new InvalidOperationException("Expected body mask regions for every slot.");
            for (int r = 0; r < regions.arraySize; r++)
                if (regions.GetArrayElementAtIndex(r).FindPropertyRelative("renderer").objectReferenceValue == null) throw new InvalidOperationException("Body mask region without renderer.");
            int bodyTriangles = 0;
            foreach (SkinnedMeshRenderer smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.name.StartsWith("player_base_body", StringComparison.Ordinal) || smr.name.StartsWith("body_mask_", StringComparison.Ordinal))
                    bodyTriangles += smr.sharedMesh.triangles.Length / 3;
            if (bodyTriangles < 1 || bodyTriangles > 8000) throw new InvalidOperationException("Base body triangle budget exceeded: " + bodyTriangles);
            return "single ExplorerSkinned facing +Z, valid avatar, " + states + "-state explorer controller (2D climb blend, one-shots), PlayerAnimatorDriver; " + fitted + " intact/worn skinned armor variants (7 sets) bound to explorer bones (max piece tris " + triangles + "); 12 held tool/weapon models on FBX sockets (sheathed on back, drawn on use); " + regions.arraySize + " body mask regions; base body " + bodyTriangles + " tris; " + feel + "; rebuilt twice without duplicates; ProjectValidator 0 errors.";
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            throw new InvalidOperationException("Missing bone " + name);
        }
    }
}
