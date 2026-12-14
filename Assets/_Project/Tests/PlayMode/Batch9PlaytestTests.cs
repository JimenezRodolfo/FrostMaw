using System;
using System.Collections;
using System.Reflection;
using Abyss.AI;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Abyss.Tests
{
    /// <summary>Playtest fixes (2026-12-13): village-only return home, carried items count for gather quests, the J quest log,
    /// finished quests hidden on the board, waystone climbs paid with hunger, camp cooking stations and the axe chop state.</summary>
    public sealed class Batch9PlaytestTests
    {
        private Scene original, scene;
        private AbyssLayerManager world;
        private ThirdPersonClimbController movement;
        private CampaignController campaign;
        private InventoryComponent inventory;
        private float capture;
        private Keyboard keyboard;
        private InputSettings.UpdateMode oldMode;
        private InputSettings.BackgroundBehavior oldBackground;
        private InputSettings.EditorInputBehaviorInPlayMode oldEditor;
        private bool overridden;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            capture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f; original = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync(BatchSceneBuilder.Batch7ScenePath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch7ScenePath);
            Object.FindAnyObjectByType<GameStateManager>().BeginPlaying();
            movement = Object.FindAnyObjectByType<ThirdPersonClimbController>(); movement.enabled = false;
            world = Object.FindAnyObjectByType<AbyssLayerManager>();
            campaign = Object.FindAnyObjectByType<CampaignController>();
            inventory = movement.GetComponent<InventoryComponent>();
            Object.FindAnyObjectByType<ExpeditionController>().SetSavePath(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../ExpeditionTestSaves/" + Guid.NewGuid().ToString("N") + "/save.json")));
            float end = Time.realtimeSinceStartup + 20f; while (!world.IsReady && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(world.IsReady, Is.True);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            RestoreInput();
            Time.timeScale = 1f; Time.captureDeltaTime = capture;
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            yield return null;
        }

        private void SetupInput()
        {
            overridden = true; oldMode = InputSystem.settings.updateMode; oldBackground = InputSystem.settings.backgroundBehavior; oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(keyboard);
        }

        private void RestoreInput()
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard); keyboard = null;
            if (!overridden) return;
            InputSystem.settings.updateMode = oldMode; InputSystem.settings.backgroundBehavior = oldBackground; InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor; overridden = false;
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); InputSystem.Update(); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update(); yield return null;
        }

        private void Teleport(Vector3 position)
        {
            CharacterController c = movement.GetComponent<CharacterController>(); c.enabled = false; movement.transform.position = position; c.enabled = true;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(position); world.Refresh();
        }

        private static Transform Deep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        private static IEnumerator Wait(float seconds) { float end = Time.time + seconds; while (Time.time < end) yield return null; }

        private int Quest(string id)
        {
            for (int i = 0; i < campaign.QuestCount; i++) if (campaign.GetQuest(i).QuestId == id) return i;
            Assert.Fail("missing quest " + id); return -1;
        }

        private Vector3 Home()
        {
            Vector3 at = movement.transform.position;
            if (ObjectiveTargets.TryNearest(CampaignController.HomeAnchorId, at, out Vector3 elder)) return elder;
            return Object.FindAnyObjectByType<ExpeditionController>().GetCamp(0).Position;
        }

        private void ClearFood()
        {
            for (int i = 0; i < inventory.SlotCount; i++)
            {
                ItemInstance slot = inventory.GetSlot(i);
                if (slot != null && !slot.IsEmpty && slot.Data is ConsumableItemSO food && food.Food > 0f) inventory.TryRemove(food, slot.Amount);
            }
        }

        /// <summary>Return home is met in the village, not 43 m below it; pelts already in the pack count for the pelt quest.</summary>
        [UnityTest]
        public IEnumerator ReturnHomeNeedsTheVillageAndCarriedItemsCount()
        {
            campaign.BeginNew(Difficulty.Normal, false);
            int home = Quest("q_return_home"), pelts = Quest("q_wolf_pelts");
            Assert.That(campaign.GetStatus(home), Is.EqualTo(QuestStatus.Active));
            Vector3 elder = Home();
            Teleport(elder + new Vector3(3f, -43f, 3f)); yield return Wait(1.2f); // inside the hub depth band but on the cliff below
            Assert.That(campaign.GetStatus(home), Is.EqualTo(QuestStatus.Active), "43 m below the village is not home");
            Teleport(elder + new Vector3(2f, 0.3f, 2f)); yield return Wait(1.2f);
            Assert.That(campaign.GetStatus(home), Is.EqualTo(QuestStatus.ReadyToTurnIn));
            Assert.That(campaign.TurnIn(home), Is.True);
            ItemDataSO pelt = inventory.ResolveItem("wolf_pelt"); Assert.That(pelt, Is.Not.Null);
            inventory.TryRemove(pelt, inventory.Count(pelt));
            Assert.That(inventory.TryAdd(pelt, 2), Is.True);
            Assert.That(campaign.GetStatus(pelts), Is.EqualTo(QuestStatus.Available));
            Assert.That(campaign.Accept(pelts), Is.True);
            Assert.That(campaign.GetProgress(pelts), Is.EqualTo(2), "pelts carried before accepting count");
            Assert.That(inventory.TryAdd(pelt, campaign.GetQuest(pelts).Amount - 2), Is.True); yield return null;
            Assert.That(campaign.GetStatus(pelts), Is.EqualTo(QuestStatus.ReadyToTurnIn));
        }

        /// <summary>J opens the log of accepted quests, J follows the highlighted one; the Elder board hides finished quests.</summary>
        [UnityTest]
        public IEnumerator QuestLogFollowsWithJAndBoardHidesFinishedQuests()
        {
            campaign.BeginNew(Difficulty.Normal, false);
            int home = Quest("q_return_home");
            Teleport(Home() + new Vector3(2f, 0.3f, 2f)); yield return Wait(1.2f);
            Assert.That(campaign.TurnIn(home), Is.True);
            int wood = Quest("q_firewood"), pelts = Quest("q_wolf_pelts");
            Assert.That(campaign.Accept(wood) && campaign.Accept(pelts), Is.True);
            QuestLogScreen log = Object.FindAnyObjectByType<QuestLogScreen>(FindObjectsInactive.Include); Assert.That(log, Is.Not.Null);
            TutorialDirector tutorials = Object.FindAnyObjectByType<TutorialDirector>(); if (tutorials != null) tutorials.enabled = false; // no pop-up cards in the way
            Object.FindAnyObjectByType<UIManager>().CloseAll();
            SetupInput(); yield return null;
            yield return Press(Key.J); Assert.That(log.IsOpen, Is.True, "J opens the quest log");
            int highlighted = log.Highlighted; Assert.That(highlighted, Is.EqualTo(wood).Or.EqualTo(pelts));
            yield return Press(Key.J);
            Assert.That(log.IsOpen, Is.False, "J follows the highlighted quest and closes");
            Assert.That(campaign.TrackedQuest(), Is.EqualTo(highlighted));
            Assert.That(Object.FindAnyObjectByType<ObjectiveCompass>().Showing, Is.True, "the compass points at the followed quest");
            QuestBoardScreen board = Object.FindAnyObjectByType<QuestBoardScreen>(FindObjectsInactive.Include);
            GameBootstrap.Instance.Events.RaiseQuestBoardRequested(); yield return null;
            Assert.That(board.IsOpen, Is.True);
            string done = Loc.Get(campaign.GetQuest(home).TitleKey);
            for (int i = 0; ; i++)
            {
                Transform row = Deep(board.transform, "Quest" + i); if (row == null) break;
                if (row.gameObject.activeSelf) Assert.That(row.GetComponentInChildren<TMP_Text>(true).text, Does.Not.Contain(done), "finished quests stay off the board");
            }
            Object.FindAnyObjectByType<UIManager>().CloseAll();
        }

        /// <summary>Climbing by waystone with an empty pack is paid from the hunger meter above the reserve.</summary>
        [UnityTest]
        public IEnumerator WaystoneClimbPaysWithHunger()
        {
            FastTravelNetwork travel = Object.FindAnyObjectByType<FastTravelNetwork>(); VitalsComponent vitals = movement.GetComponent<VitalsComponent>();
            int village = -1, gorge = -1;
            for (int i = 0; i < travel.Count; i++) { if (travel.Layer(i) == 0 && village < 0) village = i; if (travel.Layer(i) == 1 && gorge < 0) gorge = i; }
            Assert.That(village >= 0 && gorge >= 0, Is.True);
            travel.Restore(new[] { travel.Id(village), travel.Id(gorge) });
            ClearFood(); Assert.That(travel.FoodAvailable(), Is.EqualTo(0f));
            Assert.That(vitals.SetStat("hunger", 93f), Is.True);
            float cost = travel.Cost(gorge, village); Assert.That(cost, Is.GreaterThan(0f));
            Assert.That(travel.CanTravel(gorge, village), Is.True, "93 hunger pays a one-layer climb");
            Assert.That(travel.TryTravel(gorge, village), Is.True);
            Assert.That(vitals.Hunger, Is.EqualTo(93f - cost).Within(0.5f));
            float end = Time.realtimeSinceStartup + 40f; while (travel.IsTravelling && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(travel.IsTravelling, Is.False);
            Assert.That(vitals.SetStat("hunger", GameBootstrap.Instance.Balance.TravelHungerReserve + cost - 1f), Is.True);
            Assert.That(travel.CanTravel(gorge, village), Is.False, "the reserve is never eaten");
        }

        /// <summary>A camp station that appears after start lets the explorer cook; food recipes lead the list; the axe has its own chop.</summary>
        [UnityTest]
        public IEnumerator LateCampStationsCookAndTheAxeChops()
        {
            CraftingManager crafting = movement.GetComponent<CraftingManager>();
            GameObject camp = new GameObject("TestCampStation"); camp.SetActive(false);
            camp.AddComponent<CraftingStationPoint>().Configure(CraftingStation.Camp);
            camp.transform.position = movement.transform.position; camp.SetActive(true);
            yield return null; yield return null;
            Assert.That(crafting.Station, Is.GreaterThanOrEqualTo(CraftingStation.Camp), "a station enabled after start is found");
            Object.Destroy(camp); yield return null;

            CraftingUI ui = Object.FindAnyObjectByType<CraftingUI>(FindObjectsInactive.Include); Assert.That(ui, Is.Not.Null);
            FieldInfo index = typeof(CraftingRecipeView).GetField("index", BindingFlags.NonPublic | BindingFlags.Instance);
            CraftingRecipeView top = null;
            foreach (CraftingRecipeView view in ui.GetComponentsInChildren<CraftingRecipeView>(true))
                if (top == null || ((RectTransform)view.transform).anchoredPosition.y > ((RectTransform)top.transform).anchoredPosition.y) top = view;
            CraftingRecipeSO first = crafting.GetRecipe((int)index.GetValue(top));
            Assert.That(first.Result is ConsumableItemSO food && food.Food > 0f, Is.True, "cooking leads the recipe list");

            PlayerAnimatorDriver driver = Object.FindAnyObjectByType<PlayerAnimatorDriver>(); Assert.That(driver, Is.Not.Null);
            Animator animator = (Animator)typeof(PlayerAnimatorDriver).GetField("animator", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(driver);
            Assert.That(animator.HasState(0, Animator.StringToHash("AxeChop")), Is.True, "the explorer has a chop state");

            foreach (WildlifeFSM creature in Object.FindObjectsByType<WildlifeFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                ExtractableNode node = creature.GetComponentInChildren<ExtractableNode>(true);
                if (node == null || string.IsNullOrEmpty(node.ObjectiveId)) continue;
                Assert.That(creature.Yields(node.ObjectiveId), Is.True, "creatures report what their corpse yields (compass)");
                yield break;
            }
        }

        /// <summary>Birds are plucked for feathers and every other beast gives a plain hide; the dropped pack and the piton have models.</summary>
        [UnityTest]
        public IEnumerator BirdsGiveFeathersBeastsGivePeltsAndDropsHaveModels()
        {
            int birds = 0, beasts = 0;
            foreach (WildlifeFSM creature in Object.FindObjectsByType<WildlifeFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string species = creature.ObjectiveId;
                if (species == "mineral_golem" || string.IsNullOrEmpty(species)) continue;
                bool bird = Array.IndexOf(BatchSceneBuilder.FeatheredSpecies, species) >= 0;
                if (bird) { birds++; Assert.That(creature.Yields("feather") && !creature.Yields("wolf_pelt"), Is.True, species + " is plucked for feathers"); }
                else if (creature.Yields("wolf_pelt")) beasts++;
                else Assert.That(creature.Yields("apex_pelt"), Is.True, species + " gives a hide");
            }
            Assert.That(birds, Is.GreaterThan(0)); Assert.That(beasts, Is.GreaterThan(0));
            Assert.That(Loc.Get("item.wolf_pelt"), Does.Not.Contain("lobo").And.Not.Contain("olf"), "the hide names no species");
            Assert.That(Loc.Get("item.feather"), Is.Not.EqualTo("item.feather"));

            LootBag bag = UnityEditor.AssetDatabase.LoadAssetAtPath<LootBag>(Constants.ProjectRoot + "/Prefabs/LootBag.prefab");
            AnchorPiton piton = UnityEditor.AssetDatabase.LoadAssetAtPath<AnchorPiton>(Constants.ProjectRoot + "/Prefabs/Traversal/AnchorPiton.prefab");
            Assert.That(bag.transform.Find("prop_loot_backpack"), Is.Not.Null, "the dropped pack uses its model");
            Assert.That(bag.transform.Find("DroppedPack"), Is.Null, "the greybox cube is gone");
            Assert.That(piton.transform.Find("prop_piton"), Is.Not.Null, "the piton uses its model");
            Assert.That(piton.GetComponent<MeshRenderer>(), Is.Null, "the greybox sphere is gone");
            Assert.That(piton.GetComponent<SphereCollider>().isTrigger, Is.True, "the piton can still be used");
            yield return null;
        }
    }
}
