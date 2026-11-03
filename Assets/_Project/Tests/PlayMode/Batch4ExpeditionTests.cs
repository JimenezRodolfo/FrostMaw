using System;
using System.Collections;
using System.IO;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
namespace Abyss.Tests
{
    /// <summary>Real scene integration for camp transactions, death recovery and validated JSON persistence.</summary>
    public sealed partial class Batch4ExpeditionTests
    {
        private Scene original, scene;
        private ExpeditionController session;
        private AbyssLayerManager world;
        private InventoryComponent inventory;
        private EquipmentComponent equipment;
        private VitalsComponent vitals;
        private ThirdPersonClimbController movement;
        private UIManager ui;
        private Keyboard keyboard;
        private Mouse mouse;
        private bool inputOverridden;
        private InputSettings.UpdateMode previousUpdate;
        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditor;
        private float previousCapture;
        /// <summary>Uses a unique profile path; never touches the user's real save.</summary>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousCapture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            original = SceneManager.GetActiveScene();
            yield return SceneManager.LoadSceneAsync(BatchSceneBuilder.Batch4ScenePath, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByPath(BatchSceneBuilder.Batch4ScenePath);
            Object.FindAnyObjectByType<GameStateManager>().BeginPlaying();
            session = Object.FindAnyObjectByType<ExpeditionController>(); session.AutomaticRespawn = false;
            session.SetSavePath(Path.GetFullPath(Path.Combine(Application.dataPath, "../ExpeditionTestSaves/" + Guid.NewGuid().ToString("N") + "/save.json")));
            world = Object.FindAnyObjectByType<AbyssLayerManager>(); inventory = session.Inventory;
            equipment = inventory.GetComponent<EquipmentComponent>(); vitals = inventory.GetComponent<VitalsComponent>();
            movement = inventory.GetComponent<ThirdPersonClimbController>(); movement.enabled = false;
            GameBootstrap.Instance.Services.TryGet(out ui); yield return Ready();
        }
        /// <summary>Releases owned input devices and every scene owned by the expedition.</summary>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f; if (keyboard != null) InputSystem.RemoveDevice(keyboard); if (mouse != null) InputSystem.RemoveDevice(mouse);
            keyboard = null; mouse = null;
            Time.captureDeltaTime = previousCapture;
            if (inputOverridden) { InputSystem.settings.updateMode = previousUpdate; InputSystem.settings.backgroundBehavior = previousBackground; InputSystem.settings.editorInputBehaviorInPlayMode = previousEditor; }
            inputOverridden = false;
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            float deadline = Time.realtimeSinceStartup + 15f;
            while (HasSegments() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(HasSegments(), Is.False);
        }
        private static bool HasSegments()
        { for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).path.StartsWith(BatchSceneBuilder.WorldSegmentsPath, StringComparison.Ordinal)) return true; return false; }
        private IEnumerator Ready()
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            while (!world.IsReady && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(world.IsReady, Is.True); for (int i = 0; i < 8; i++) yield return null;
        }
        private void Teleport(Vector3 position)
        {
            ui.CloseAll(); CharacterController capsule = inventory.GetComponent<CharacterController>(); capsule.enabled = false;
            inventory.transform.position = position; capsule.enabled = true; GameBootstrap.Instance.Events.RaisePlayerTeleported(position); world.Refresh();
        }
        private IEnumerator Found(int index)
        {
            Teleport(session.GetCamp(index).SpawnPosition); yield return Ready(); Assert.That(session.UseCamp(index), Is.True); ui.CloseAll(); yield return null;
        }
        private void CustomizeTool()
        {
            ItemRecord[] records = inventory.CaptureState(); int index = inventory.SelectedToolIndex;
            records[index].maximumDurability = inventory.SelectedTool.Data.MaxDurability * 1.25f; records[index].currentDurability = 31.25f;
            Assert.That(inventory.TryRestoreState(records, index), Is.True);
        }
        private IEnumerator Respawn()
        {
            session.RequestRespawn(); float deadline = Time.realtimeSinceStartup + 15f;
            while ((vitals.IsDead || session.IsRespawning || !world.IsReady) && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(vitals.IsDead, Is.False); yield return Ready();
        }
        /// <summary>Death drops exact item condition/depth, retains worn gear with extra wear and recovers without duplication.</summary>
        [UnityTest]
        public IEnumerator DeathBagPreservesInstancesAndHubRespawn()
        {
            CustomizeTool(); ItemDataSO relic = inventory.ResolveItem("bronze_relic"); Assert.That(inventory.TryAdd(relic, 2, 632.5f), Is.True);
            ItemDataSO tool = inventory.SelectedTool.Data; float cap = inventory.SelectedTool.MaximumDurability;
            float worn = equipment.GetPiece(EquipmentSlot.Torso).CurrentDurability, maximum = equipment.GetPiece(EquipmentSlot.Torso).MaximumDurability;
            Vector3 death = new Vector3(0f, -150f, GameBootstrap.Instance.Balance.ShaftRadius - 0.7f);
            Teleport(death); yield return Ready(); vitals.ApplyDamage(10000f); for (int i = 0; i < 3; i++) yield return null;
            Assert.That(session.BagCount, Is.EqualTo(1)); LootBag bag = session.GetBag(0); Assert.That(bag.transform.position, Is.EqualTo(death));
            for (int i = 0; i < inventory.SlotCount; i++) Assert.That(inventory.GetSlot(i).IsEmpty, Is.True);
            Assert.That(equipment.GetPiece(EquipmentSlot.Torso).CurrentDurability, Is.EqualTo(worn - maximum * GameBootstrap.Instance.Balance.DeathArmorWear).Within(0.001f));
            Teleport(new Vector3(0f, -1000f, death.z)); yield return Ready();
            Assert.That(session.DeepestDepth, Is.EqualTo(150f), "Dead travel must not unlock deeper progression.");
            yield return Respawn(); Assert.That(inventory.transform.position, Is.EqualTo(session.GetCamp(0).SpawnPosition));
            Teleport(death); yield return Ready();
            while (inventory.TryAdd(tool, 1)) { }
            string full = JsonUtility.ToJson(session.CaptureState());
            Assert.That(bag.TryRecover(inventory), Is.False); Assert.That(JsonUtility.ToJson(session.CaptureState()), Is.EqualTo(full));
            for (int i = 0; i < inventory.SlotCount; i++) if (!inventory.GetSlot(i).IsEmpty) inventory.ConsumeSlot(i);
            Assert.That(bag.TryRecover(inventory), Is.True); Assert.That(bag.TryRecover(inventory), Is.False);
            Assert.That(session.BagCount, Is.Zero); int toolIndex = inventory.Find(tool);
            Assert.That(inventory.GetSlot(toolIndex).MaximumDurability, Is.EqualTo(cap)); Assert.That(inventory.GetSlot(toolIndex).CurrentDurability, Is.EqualTo(31.25f));
            Assert.That(inventory.Count(relic), Is.EqualTo(2)); Assert.That(inventory.GetSlot(inventory.Find(relic)).ExtractionDepth, Is.EqualTo(632.5f));
        }
        /// <summary>Full storage and full backpacks reject transfers atomically without repairing crafted instances.</summary>
        [UnityTest]
        public IEnumerator StashTransfersPreserveCapsAndRejectFullDestinations()
        {
            CustomizeTool(); ItemDataSO tool = inventory.SelectedTool.Data; float cap = inventory.SelectedTool.MaximumDurability;
            yield return Found(0); ItemStorage stash = session.GetStash(0);
            Assert.That(inventory.TryDeposit(stash, inventory.SelectedToolIndex, 1), Is.True);
            Assert.That(stash.GetSlot(0).MaximumDurability, Is.EqualTo(cap)); Assert.That(stash.GetSlot(0).CurrentDurability, Is.EqualTo(31.25f));
            for (int i = 1; i < stash.SlotCount; i++) { Assert.That(inventory.TryAdd(tool, 1), Is.True); Assert.That(inventory.TryDeposit(stash, inventory.Find(tool), 1), Is.True); }
            Assert.That(inventory.TryAdd(tool, 1), Is.True); int source = inventory.Find(tool); string before = JsonUtility.ToJson(session.CaptureState());
            Assert.That(inventory.TryDeposit(stash, source, 1), Is.False); Assert.That(JsonUtility.ToJson(session.CaptureState()), Is.EqualTo(before));
            while (inventory.TryAdd(tool, 1)) { }
            before = JsonUtility.ToJson(session.CaptureState()); Assert.That(inventory.TryWithdraw(stash, 0, 1), Is.False);
            Assert.That(JsonUtility.ToJson(session.CaptureState()), Is.EqualTo(before));
            Assert.That(inventory.TryRemove(tool, 1), Is.True); Assert.That(inventory.TryWithdraw(stash, 0, 1), Is.True);
            bool exact = false; for (int i = 0; i < inventory.SlotCount; i++) if (inventory.GetSlot(i).Data == tool && inventory.GetSlot(i).MaximumDurability == cap && inventory.GetSlot(i).CurrentDurability == 31.25f) exact = true;
            Assert.That(exact, Is.True);
        }
        /// <summary>Founded camps, cooking permissions and rope state survive unloading; recovery uses the last founded camp.</summary>
        [UnityTest]
        public IEnumerator FoundedCampCookingWarmthAndRespawnSurviveStreaming()
        {
            yield return Found(2); Assert.That(session.LastCampIndex, Is.EqualTo(2));
            yield return null; Assert.That(inventory.GetComponent<PlayerStatsModifier>().Warmth, Is.GreaterThan(100f));
            CampSite camp = FindCamp("camp_2"); Assert.That(camp.GetComponent<CraftingStationPoint>().isActiveAndEnabled, Is.True);
            Assert.That(inventory.GetComponent<CraftingManager>().Station, Is.EqualTo(CraftingStation.Camp));
            Teleport(session.GetCamp(0).SpawnPosition); yield return Ready(); Assert.That(FindCamp("camp_2"), Is.Null);
            Teleport(session.GetCamp(2).SpawnPosition); yield return Ready(); camp = FindCamp("camp_2"); Assert.That(camp.GetComponent<CraftingStationPoint>().isActiveAndEnabled, Is.True); // still founded after streaming (camps carry no fixed rope since Batch 9)
            vitals.ApplyDamage(10000f); for (int i = 0; i < 3; i++) yield return null; yield return Respawn();
            Assert.That(inventory.transform.position, Is.EqualTo(session.GetCamp(2).SpawnPosition)); Assert.That(vitals.GetStatus(SurvivalStatus.Bleeding).Severity, Is.Zero);
        }
        private static CampSite FindCamp(string id)
        { CampSite[] sites = Object.FindObjectsByType<CampSite>(FindObjectsSortMode.None); for (int i = 0; i < sites.Length; i++) if (sites[i].Definition.CampId == id) return sites[i]; return null; }
    }
}



