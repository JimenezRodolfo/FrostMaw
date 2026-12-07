using System;
using System.Collections.Generic;
using Abyss.AI;
using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SettingsService = Abyss.UI.SettingsService;

namespace Abyss.EditorTools
{
    /// <summary>Batchmode check for Batch 9: rebuilds the Batch 7 world (with the Batch 9 pass) and verifies the wiring.</summary>
    public static class Batch9Validation
    {
        /// <summary>Entry point for -executeMethod; exits 0 on success, 1 on failure.</summary>
        public static void Run()
        {
            try
            {
                AssetDatabase.Refresh();
                BatchSceneBuilder.BuildBatch7WorldFromBatch6();
                List<string> errors = Check();
                foreach (string e in errors) Debug.LogError("BATCH9_FAIL " + e);
                Debug.Log(errors.Count == 0 ? "BATCH9_VALIDATION_OK" : "BATCH9_VALIDATION_FAILED " + errors.Count);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        private static List<string> Check()
        {
            List<string> errors = new List<string>();
            Scene scene = SceneManager.GetActiveScene();
            GameObject root = null;
            foreach (GameObject g in scene.GetRootGameObjects()) if (g.name == "__Batch7World") root = g;
            if (root == null) { errors.Add("no world root"); return errors; }
            void Need<T>(string what) where T : Component { if (root.GetComponentInChildren<T>(true) == null) errors.Add("missing " + what); }
            Need<CampaignController>("CampaignController"); Need<SettingsService>("SettingsService"); Need<SettingsScreen>("SettingsScreen");
            Need<NewGameScreen>("NewGameScreen"); Need<NewGameFlow>("NewGameFlow"); Need<IntroSequence>("IntroSequence");
            Need<TutorialDirector>("TutorialDirector"); Need<QuestBoardScreen>("QuestBoardScreen"); Need<QuestTrackerHUD>("QuestTrackerHUD");
            RoamingWildlifeDirector director = root.GetComponentInChildren<RoamingWildlifeDirector>(true);
            if (director == null || director.PoolSize < 20) errors.Add("roaming pool " + (director == null ? -1 : director.PoolSize));
            int quests = AssetDatabase.FindAssets("t:QuestSO").Length; if (quests < 25) errors.Add("quests " + quests);
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if ((t.name == "FrostpineSupplyChest" || t.name == "PracticeDummy" || t.name == "TrainingWall") && t.gameObject.activeSelf) errors.Add("test object active " + t.name);
                if (t.name.StartsWith("NPC_", StringComparison.Ordinal)) Debug.Log("BATCH9_NPC " + t.name + " " + t.position);
            }
            foreach (string id in new[] { "blizzard_harrier", "crag_ram", "weeping_toad", "moss_moth" })
            {
                Transform actor = root.transform.Find("RoamingWildlife/" + id);
                if (actor == null) errors.Add("no roamer " + id);
                else if (actor.Find("CreatureModel/CreatureRig") == null) errors.Add("no model " + id);
            }
            if (EditorSceneManager.GetActiveScene().isDirty) EditorSceneManager.SaveScene(scene);
            Abyss.UI.AudioDirector audio = root.GetComponentInChildren<Abyss.UI.AudioDirector>(true);
            if (audio == null) errors.Add("missing AudioDirector");
            else
            {
                SerializedObject so = new SerializedObject(audio);
                if (so.FindProperty("titleMusic").objectReferenceValue == null) errors.Add("no title music");
                SerializedProperty layers = so.FindProperty("layerMusic"), cues = so.FindProperty("cues");
                for (int i = 0; i < layers.arraySize; i++) if (layers.GetArrayElementAtIndex(i).objectReferenceValue == null) errors.Add("no layer music " + i);
                for (int i = 0; i < cues.arraySize; i++) if (cues.GetArrayElementAtIndex(i).objectReferenceValue == null) errors.Add("no cue " + i);
            }
            int voices = root.GetComponentsInChildren<Abyss.AI.CreatureVoice>(true).Length; if (voices < 10) errors.Add("creature voices " + voices);
            Abyss.UI.DiscoveryDirector discovery = root.GetComponentInChildren<Abyss.UI.DiscoveryDirector>(true);
            int placeCount = discovery == null ? -1 : new SerializedObject(discovery).FindProperty("places").arraySize;
            if (placeCount < 8) errors.Add("discovery places " + placeCount);
            Abyss.Systems.CampSite hubCamp = root.GetComponentInChildren<Abyss.Systems.CampSite>(true);
            if (hubCamp == null) errors.Add("no hub camp");
            else
            {
                if (hubCamp.transform.Find("camp_campfire/FoundedFire/Flames") == null) errors.Add("camp fire vfx missing");
                int kit = 0; foreach (string id in new[] { "camp_stash", "camp_windbreak", "bld_tent_explorer" }) if (hubCamp.transform.Find(id) != null) kit++;
                Debug.Log("BATCH9_CAMP kit=" + kit + " at " + hubCamp.transform.position);
                if (kit < 2) errors.Add("camp kit pieces " + kit);
                if (hubCamp.transform.position.z < 100f) errors.Add("hub camp not on the rim " + hubCamp.transform.position);
            }
            CheckFrontier(root, errors);
            CheckWayfinding(root, errors);
            Debug.Log("BATCH9_DISCOVERY places=" + placeCount);
            Debug.Log("BATCH9_AUDIO voices=" + voices + " buttons=" + root.GetComponentsInChildren<Abyss.UI.UIButtonSound>(true).Length);
            return errors;
        }

        /// <summary>Frontier pass: day/night, compass, toast cards, objective anchors, finite/floating nodes, axes and choppable trees.</summary>
        private static void CheckWayfinding(GameObject root, List<string> errors)
        {
            FastTravelNetwork travel = root.GetComponent<FastTravelNetwork>();
            int stones = 0;
            if (travel == null) errors.Add("fast travel network missing");
            else
            {
                SerializedObject s = new SerializedObject(travel);
                foreach (string field in new[] { "balance", "inventory", "expedition", "world", "movement", "vitals", "actions", "fade" })
                    if (s.FindProperty(field).objectReferenceValue == null) errors.Add("fast travel " + field + " missing");
                SerializedProperty list = s.FindProperty("stones"); stones = list.arraySize;
                if (stones != BatchSceneBuilder.WaystoneIds.Length) errors.Add("waystones " + stones);
                for (int i = 0; i < stones; i++)
                {
                    SerializedProperty stone = list.GetArrayElementAtIndex(i);
                    if (stone.FindPropertyRelative("visual").objectReferenceValue == null || stone.FindPropertyRelative("beacon").objectReferenceValue == null) errors.Add("waystone visual missing " + i);
                    if (stone.FindPropertyRelative("stone").vector3Value == Vector3.zero) errors.Add("waystone unplaced " + i);
                }
            }
            if (root.GetComponentInChildren<FastTravelScreen>(true) == null) errors.Add("travel menu missing");
            TutorialModal modal = root.GetComponentInChildren<TutorialModal>(true);
            if (modal == null || modal.ClipCount < 12) errors.Add("tutorial card clips " + (modal != null ? modal.ClipCount : -1));
            TutorialDirector director = root.GetComponentInChildren<TutorialDirector>(true);
            if (director == null || new SerializedObject(director).FindProperty("modal").objectReferenceValue == null) errors.Add("tutorial director has no card");
            ObjectiveAnchor[] anchors = root.GetComponentsInChildren<ObjectiveAnchor>(true);
            int places = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:QuestSO"))
            {
                QuestSO quest = AssetDatabase.LoadAssetAtPath<QuestSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (quest == null || quest.Objective != QuestObjective.ReachPlace) continue;
                places++; bool found = false;
                foreach (ObjectiveAnchor anchor in anchors) if (anchor.ObjectiveId == quest.TargetId) found = true;
                if (!found) errors.Add("quest place missing: " + quest.TargetId);
            }
            if (places < 3) errors.Add("layer-final place quests " + places);
            string villagers = BatchSceneBuilder.CheckVillagers(root); if (villagers != null) errors.Add(villagers);
            UIThemeSO journal = AssetDatabase.LoadAssetAtPath<UIThemeSO>(UIJournalAssets.ThemePath);
            Transform menus = root.GetComponentInChildren<UIManager>(true).transform.Find("Menus/SafeArea");
            int restyled = 0;
            foreach (UIStyle style in menus.GetComponentsInChildren<UIStyle>(true))
            {
                if (style.transform.IsChildOf(menus.Find("FlowBackdrop"))) continue;
                if (new SerializedObject(style).FindProperty("theme").objectReferenceValue != journal) errors.Add("menu not restyled: " + style.name);
                else restyled++;
            }
            foreach (Image image in menus.GetComponentsInChildren<Image>(true))
            {
                if (image.transform.IsChildOf(menus.Find("FlowBackdrop")) && image.transform != menus.Find("FlowBackdrop")) continue; // the title film
                Material material = image.material;
                if (material != null && material.shader != null && material.shader.name.Contains("Glass")) { errors.Add("glass left in menu: " + image.name); break; }
            }
            foreach (Selectable selectable in menus.GetComponentsInChildren<Selectable>(true))
                if (selectable.colors.normalColor.a < 1f || selectable.colors.disabledColor.a < 1f) { errors.Add("see-through button: " + selectable.name); break; }
            foreach (Transform child in menus)
            {
                if (!child.name.EndsWith("Backdrop")) continue;
                Image image = child.GetComponent<Image>();
                if (image == null || image.color.a < 1f || image.sprite != UIJournalAssets.Backdrop) errors.Add("see-through backdrop: " + child.name);
            }
            Debug.Log("BATCH9_WAYFINDING stones=" + stones + " clips=" + (modal != null ? modal.ClipCount : 0) + " places=" + places + " restyled=" + restyled);
        }

        private static void CheckFrontier(GameObject root, List<string> errors)
        {
            DayNightCycle clock = root.GetComponent<DayNightCycle>();
            if (clock == null || new SerializedObject(clock).FindProperty("balance").objectReferenceValue == null) errors.Add("day/night cycle not wired");
            ObjectiveCompass compass = root.GetComponentInChildren<ObjectiveCompass>(true);
            if (compass == null) errors.Add("missing ObjectiveCompass");
            else
            {
                SerializedObject so = new SerializedObject(compass);
                foreach (string field in new[] { "balance", "view", "explorer", "dial", "markerPivot", "markerGroup", "distance", "campaign", "expedition" })
                    if (so.FindProperty(field).objectReferenceValue == null) errors.Add("compass field " + field);
            }
            ToastQueue toasts = root.GetComponentInChildren<ToastQueue>(true);
            SerializedProperty toastIcons = toasts != null ? new SerializedObject(toasts).FindProperty("icons") : null;
            if (toastIcons == null || toastIcons.arraySize != 3) errors.Add("toast cards not built");
            int anchors = root.GetComponentsInChildren<ObjectiveAnchor>(true).Length; if (anchors < 4) errors.Add("objective anchors " + anchors);
            ResourceBreakFx fx = root.GetComponentInChildren<ResourceBreakFx>(true);
            if (fx == null || new SerializedObject(fx).FindProperty("burst").objectReferenceValue == null) errors.Add("resource break fx not wired");
            int floating = 0, water = 0, meshyDeposits = 0;
            foreach (ExtractableNode node in root.GetComponentsInChildren<ExtractableNode>(true))
            {
                ResourceNodeSO data = node.Definition;
                if (data == null) continue;
                MeshFilter drawn = node.GetComponent<MeshFilter>();
                if (drawn != null && drawn.sharedMesh != null && AssetDatabase.GetAssetPath(drawn.sharedMesh).StartsWith(World.MeshyDeposits.Folder, StringComparison.Ordinal)) meshyDeposits++;
                if (data.FloatingDrop)
                {
                    floating++;
                    FloatingDropVisual visual = node.GetComponent<FloatingDropVisual>();
                    if (visual == null || node.GetComponent<MeshRenderer>() != null || !node.GetComponent<Collider>().isTrigger) errors.Add("floating drop not converted " + node.name);
                }
                else if (data.RespawnSeconds > 0f) errors.Add("resource node refills " + data.name);
                if (data.name == "water" && node.gameObject.activeInHierarchy && node.transform.position.y > -300f) water++;
            }
            if (floating < 10) errors.Add("floating drops " + floating);
            if (water > 0) errors.Add("springs under the open sky " + water);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(World.MeshyDeposits.Folder + "deposit_ore_quartz.fbx") != null && meshyDeposits == 0) errors.Add("meshy deposits not bound");
            HeldToolVisuals held = root.GetComponentInChildren<HeldToolVisuals>(true);
            int axes = 0;
            if (held != null)
            {
                SerializedProperty bindings = new SerializedObject(held).FindProperty("bindings");
                for (int i = 0; i < bindings.arraySize; i++)
                {
                    ItemDataSO data = bindings.GetArrayElementAtIndex(i).FindPropertyRelative("definition").objectReferenceValue as ItemDataSO;
                    if (data != null && Array.IndexOf(SOGenerators.AxeIds, data.ItemId) >= 0 && bindings.GetArrayElementAtIndex(i).FindPropertyRelative("intact").objectReferenceValue != null) axes++;
                }
            }
            if (axes != SOGenerators.AxeIds.Length) errors.Add("held axes " + axes);
            int trees = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene band = SceneManager.GetSceneAt(i);
                if (!band.isLoaded) continue;
                foreach (GameObject g in band.GetRootGameObjects()) trees += g.GetComponentsInChildren<ChoppableTree>(true).Length;
            }
            Debug.Log("BATCH9_FRONTIER floating=" + floating + " anchors=" + anchors + " axes=" + axes + " meshyDeposits=" + meshyDeposits + " loadedTrees=" + trees);
        }
    }
}
