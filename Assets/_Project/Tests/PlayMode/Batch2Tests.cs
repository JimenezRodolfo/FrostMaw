using System.Collections;
using Abyss.Core;
using Abyss.EditorTools;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Abyss.Tests
{
    /// <summary>Survival loop integration and transactional edge-case coverage.</summary>
    public sealed partial class Batch2Tests
    {
        private GameObject rig, world;
        private InventoryComponent inventory;
        private VitalsComponent vitals;
        private StaminaComponent stamina;
        private ThirdPersonClimbController movement;
        private EquipmentDegradationHandler degradation;
        private CraftingManager crafting;
        private SurvivalInteractionController interactions;
        private GameBalanceSO balance;
        private ExtractableNode node;
        private Keyboard keyboard;
        private InputSettings.UpdateMode previousUpdate;
        private InputSettings.BackgroundBehavior previousBackground;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditor;
        private float previousCapture;
        private static ItemDataSO Item(string id) => AssetDatabase.LoadAssetAtPath<ItemDataSO>(SOGenerators.ItemsPath + id + ".asset");
        private static CraftingRecipeSO Recipe(string id) => AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>(SOGenerators.RecipesPath + id + ".asset");
        /// <summary>Creates the fully wired generated player with a physical floor and ore node.</summary>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            previousCapture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            previousUpdate = InputSystem.settings.updateMode; previousBackground = InputSystem.settings.backgroundBehavior;
            previousEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>(); InputSystem.EnableDevice(keyboard);
            balance = AssetDatabase.LoadAssetAtPath<GameBalanceSO>(Constants.BalancePath);
            world = new GameObject("Batch2TestWorld");
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.transform.SetParent(world.transform, false);
            floor.layer = Constants.GroundLayer; floor.transform.position = Vector3.down * 0.5f; floor.transform.localScale = new Vector3(100f, 1f, 100f);
            GameObject ore = GameObject.CreatePrimitive(PrimitiveType.Sphere); ore.transform.SetParent(world.transform, false);
            ore.layer = Constants.InteractableLayer; ore.transform.position = new Vector3(0f, 0.7f, balance.ShaftRadius + 6f); ore.GetComponent<Collider>().isTrigger = true;
            ore.SetActive(false);
            node = ore.AddComponent<ExtractableNode>(); node.Configure(AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(SOGenerators.NodesPath + "quartz.asset"), ore.GetComponent<Renderer>()); ore.SetActive(true);
            rig = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BatchSceneBuilder.Batch2PlayerPath));
            inventory = rig.GetComponentInChildren<InventoryComponent>(); vitals = rig.GetComponentInChildren<VitalsComponent>();
            stamina = rig.GetComponentInChildren<StaminaComponent>(); movement = rig.GetComponentInChildren<ThirdPersonClimbController>();
            degradation = rig.GetComponentInChildren<EquipmentDegradationHandler>(); crafting = rig.GetComponentInChildren<CraftingManager>();
            interactions = rig.GetComponentInChildren<SurvivalInteractionController>();
            for (int i = 0; i < 20; i++) yield return null;
        }
        /// <summary>Restores the input, pause and timing state for subsequent regressions.</summary>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f; Time.captureDeltaTime = previousCapture;
            if (repairMouse != null) { InputSystem.RemoveDevice(repairMouse); repairMouse = null; }
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.updateMode = previousUpdate; InputSystem.settings.backgroundBehavior = previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditor;
            if (rig != null) Object.Destroy(rig); if (world != null) Object.Destroy(world);
            yield return null;
        }
        private void Press(params Key[] keys) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); InputSystem.Update(); }
        /// <summary>Checks per-minute drains, independent modifiers, starvation and paused time.</summary>
        [UnityTest]
        public IEnumerator VitalsTickStarvationRestorationAndPause()
        {
            float food = vitals.Hunger, water = vitals.Thirst;
            vitals.Simulate(60f);
            Assert.That(vitals.Hunger, Is.EqualTo(food - 1f).Within(0.002f));
            Assert.That(vitals.Thirst, Is.EqualTo(water - 1.4f).Within(0.002f));
            vitals.SetStat("hunger", 0f); Assert.That(stamina.Maximum, Is.EqualTo(40f).Within(0.001f));
            movement.GetComponent<PlayerStatsModifier>().SetSkills(new PlayerStatsModifier.Contribution { staminaBonus = 0.2f });
            Assert.That(stamina.Maximum, Is.EqualTo(48f).Within(0.001f));
            vitals.Restore(0f, 10f, 0f); Assert.That(stamina.Maximum, Is.EqualTo(120f).Within(0.001f));
            vitals.SetStat("thirst", 0f); float health = vitals.Health; vitals.Simulate(1f);
            Assert.That(vitals.Health, Is.EqualTo(health - balance.DehydrationDamage).Within(0.001f));
            Time.timeScale = 0f; food = vitals.Hunger;
            for (int i = 0; i < 10; i++) yield return null;
            Assert.That(vitals.Hunger, Is.EqualTo(food));
            Assert.That(vitals.SetStat("health", float.NaN), Is.False);
        }
        /// <summary>Checks sub-tick expiry, cures, god mode and single death/revival transitions.</summary>
        [UnityTest]
        public IEnumerator StatusDamageCuresAndSharedFallHealth()
        {
            int deaths = 0, revivals = 0;
            GameBootstrap.Instance.Events.PlayerDied += () => deaths++;
            GameBootstrap.Instance.Events.PlayerRevived += () => revivals++;
            vitals.ApplyStatus(SurvivalStatus.Bleeding, 0.5f); vitals.ApplyStatus(SurvivalStatus.Poison, 0.5f);
            vitals.Simulate(1f); Assert.That(vitals.Health, Is.EqualTo(98.5f).Within(0.001f));
            Assert.That(vitals.GetStatus(SurvivalStatus.Bleeding).Remaining, Is.Zero);
            vitals.ApplyStatus(SurvivalStatus.Bleeding, 30f); vitals.ApplyStatus(SurvivalStatus.Poison, 30f);
            Assert.That(interactions.ConsumeQuick(2), Is.True); Assert.That(vitals.GetStatus(SurvivalStatus.Bleeding).Remaining, Is.Zero);
            yield return new WaitForSeconds(balance.ConsumableCooldown + 0.05f);
            Assert.That(interactions.ConsumeQuick(3), Is.True); Assert.That(vitals.GetStatus(SurvivalStatus.Poison).Remaining, Is.Zero);
            rig.GetComponent<DebugCheatConsole>().Submit("god"); float health = vitals.Health;
            vitals.ApplyDamage(100f); Assert.That(vitals.Health, Is.EqualTo(health));
            yield return null;
            rig.GetComponent<DebugCheatConsole>().Submit("god");
            FallDamageHandler fall = movement.GetComponent<FallDamageHandler>(); fall.ApplyFall(balance.LethalFallHeight);
            Assert.That(vitals.Health, Is.Zero); Assert.That(fall.Health, Is.Zero); Assert.That(deaths, Is.EqualTo(1));
            fall.ApplyFall(balance.LethalFallHeight); vitals.ApplyDamage(100f); Assert.That(deaths, Is.EqualTo(1));
            rig.GetComponent<DebugCheatConsole>().Submit("set health 42"); Assert.That(vitals.Health, Is.EqualTo(42f)); Assert.That(revivals, Is.EqualTo(1));
            Assert.That(rig.transform.Find("HUD/SafeArea/HealthBar/HealthValue").GetComponent<TMP_Text>().text, Does.Contain("42"));
        }
        /// <summary>Checks all-or-nothing grants, slot moves, split stacks, relic depth and burden.</summary>
        [UnityTest]
        public IEnumerator InventoryTransactionsPreserveStateAndApplyBurden()
        {
            Assert.That(inventory.GiveItem("missing", 1), Is.False);
            Assert.That(inventory.TryAdd(Item("wood"), int.MaxValue), Is.False);
            Assert.That(inventory.Count(Item("wood")), Is.EqualTo(8));
            int from = inventory.Find(Item("wood")), empty = inventory.SlotCount - 1;
            Assert.That(inventory.Split(from, empty, 3), Is.True); Assert.That(inventory.GetSlot(empty).Amount, Is.EqualTo(3));
            Assert.That(inventory.Move(empty, from), Is.True); Assert.That(inventory.GetSlot(from).Amount, Is.EqualTo(8));
            Assert.That(inventory.TryAdd(Item("bronze_relic"), 1, 100f), Is.True);
            Assert.That(inventory.TryAdd(Item("bronze_relic"), 1, 200f), Is.True);
            int relic = inventory.Find(Item("bronze_relic")); Assert.That(inventory.GetSlot(relic).Amount, Is.EqualTo(1));
            Assert.That(inventory.GetSlot(relic).ExtractionDepth, Is.EqualTo(100f));
            ItemInstance tool = inventory.SelectedTool; inventory.Sort(); Assert.That(inventory.SelectedTool, Is.SameAs(tool));
            Assert.That(inventory.TryAdd(Item("quartz"), 99), Is.True);
            PlayerStatsModifier stats = movement.GetComponent<PlayerStatsModifier>();
            Assert.That(stats.MovementMultiplier, Is.LessThan(1f)); Assert.That(stats.DrainMultiplier, Is.GreaterThan(1f));
            Assert.That(inventory.TryRemove(Item("quartz"), 99), Is.True); Assert.That(stats.MovementMultiplier, Is.EqualTo(1f));
            yield return null;
        }
        /// <summary>Checks tool requirement, sixty actual hits, broken gating and repair.</summary>
        [UnityTest]
        public IEnumerator MineUntilPickaxeBreaksThenRepairAndContinue()
        {
            inventory.SelectTool(inventory.Find(Item("knife"))); int charges = node.Charges;
            Assert.That(node.TryExtract(inventory, stamina, degradation, vitals, balance), Is.False); Assert.That(node.Charges, Is.EqualTo(charges));
            inventory.SelectTool(inventory.Find(Item("pickaxe")));
            GameBalanceSO fast = Object.Instantiate(balance);
            SerializedObject s = new SerializedObject(fast); s.FindProperty("miningInterval").floatValue = 0.001f; s.ApplyModifiedPropertiesWithoutUndo();
            try
            {
                int quartz = inventory.Count(Item("quartz"));
                for (int i = 0; i < 60; i++)
                {
                    stamina.SetCurrent(stamina.Maximum); if (node.Charges <= 1) node.Refill(); // resource rocks are finite now: keep this one alive to wear the pickaxe out
                    Assert.That(node.TryExtract(inventory, stamina, degradation, vitals, fast), Is.True, "hit " + i);
                    if (i == 44) Assert.That(movement.transform.Find("IntactTool").gameObject.activeSelf, Is.True, "Exactly 25% remains intact.");
                    if (i == 45) Assert.That(movement.transform.Find("WornTool").gameObject.activeSelf, Is.True, "Below 25% uses the worn model.");
                    yield return null;
                }
                Assert.That(inventory.SelectedTool.IsBroken, Is.True); Assert.That(inventory.Count(Item("quartz")), Is.EqualTo(quartz + 60));
                Assert.That(node.TryExtract(inventory, stamina, degradation, vitals, fast), Is.False);
                Assert.That(inventory.TryCraft(Recipe("repair")), Is.True); Assert.That(inventory.SelectedTool.CurrentDurability, Is.EqualTo(30f));
                stamina.SetCurrent(stamina.Maximum); if (node.Charges <= 1) node.Refill(); Assert.That(node.TryExtract(inventory, stamina, degradation, vitals, fast), Is.True);
            }
            finally { Object.Destroy(fast); }
        }
        /// <summary>Checks full-backpack extraction leaves stamina, tool, node and ingredients untouched.</summary>
        [UnityTest]
        public IEnumerator FullInventoryExtractionAndCraftFailAtomically()
        {
            inventory.TryRemove(Item("quartz"), inventory.Count(Item("quartz")));
            while (inventory.TryAdd(Item("knife"), 1)) { }
            float staminaBefore = stamina.Current, wear = inventory.SelectedTool.CurrentDurability; int charges = node.Charges;
            Assert.That(node.TryExtract(inventory, stamina, degradation, vitals, balance), Is.False);
            Assert.That(stamina.Current, Is.EqualTo(staminaBefore)); Assert.That(inventory.SelectedTool.CurrentDurability, Is.EqualTo(wear)); Assert.That(node.Charges, Is.EqualTo(charges));
            int wood = inventory.Count(Item("wood")), herbs = inventory.Count(Item("herb"));
            Assert.That(inventory.TryCraft(Recipe("torch")), Is.False);
            Assert.That(inventory.Count(Item("wood")), Is.EqualTo(wood)); Assert.That(inventory.Count(Item("herb")), Is.EqualTo(herbs));
            yield return null;
        }
        /// <summary>Checks timed completion, station gates, cancellation and late ingredient changes.</summary>
        [UnityTest]
        public IEnumerator CraftingStationsAndCompletionRevalidation()
        {
            int wood = inventory.Count(Item("wood"));
            Assert.That(crafting.Begin(4), Is.True); Assert.That(crafting.Begin(0), Is.False);
            Assert.That(inventory.Count(Item("wood")), Is.EqualTo(wood)); crafting.Simulate(2f);
            Assert.That(inventory.Count(Item("piton")), Is.EqualTo(balance.StarterPitons + 2));
            Assert.That(crafting.Begin(5), Is.False); crafting.SetStation(CraftingStation.Camp);
            Assert.That(crafting.Begin(5), Is.True); int meat = inventory.Count(Item("raw_meat"));
            crafting.SetStation(CraftingStation.Backpack); Assert.That(crafting.IsBusy, Is.False); Assert.That(inventory.Count(Item("raw_meat")), Is.EqualTo(meat));
            crafting.SetStation(CraftingStation.City); Assert.That(crafting.Begin(6), Is.True); crafting.Simulate(2f);
            Assert.That(inventory.Count(Item("spear")), Is.EqualTo(1));
            Assert.That(crafting.Begin(0), Is.True); inventory.TryRemove(Item("herb"), inventory.Count(Item("herb")));
            crafting.Simulate(2f); Assert.That(crafting.IsBusy, Is.False); Assert.That(inventory.Count(Item("bandage")), Is.EqualTo(2));
            yield return null;
        }
        /// <summary>Verifies inventory grants, depletion and placement share one piton stock.</summary>
        [UnityTest]
        public IEnumerator PitonPlacementConsumesBackpackStock()
        {
            ItemDataSO piton = Item("piton"); PitonPlacer placer = movement.GetComponent<PitonPlacer>();
            Assert.That(inventory.TryRemove(piton, inventory.Count(piton)), Is.True); Assert.That(placer.Count, Is.Zero);
            CharacterController capsule = movement.GetComponent<CharacterController>(); capsule.enabled = false;
            Vector3 position = new Vector3(0f, 0.1f, 10f); movement.transform.SetPositionAndRotation(position, Quaternion.identity); capsule.enabled = true;
            GameBootstrap.Instance.Events.RaisePlayerTeleported(position);
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.SetParent(world.transform, true); wall.layer = Constants.ClimbableLayer;
            wall.transform.position = new Vector3(0f, 5f, 10.75f); wall.transform.localScale = new Vector3(10f, 10f, 0.2f);
            Physics.SyncTransforms(); yield return new WaitForSeconds(balance.RegrabDelay + 0.1f);
            Assert.That(movement.TryGrabWall(), Is.True); Assert.That(placer.TryPlace(), Is.False);
            Assert.That(inventory.GiveItem("piton", 2), Is.True); Assert.That(placer.Count, Is.EqualTo(2));
            Assert.That(placer.TryPlace(), Is.True); Assert.That(inventory.Count(piton), Is.EqualTo(1));
            Assert.That(placer.Count, Is.EqualTo(1)); Assert.That(movement.Mode, Is.EqualTo(TraversalMode.Anchored));
        }
        /// <summary>Exercises real inventory input, slot commands, quick keys and HUD values.</summary>
        [UnityTest]
        public IEnumerator InventoryInputGridAndQuickConsumables()
        {
            InventoryUI screen = rig.GetComponentInChildren<InventoryUI>(); UIManager manager = rig.GetComponent<UIManager>();
            Press(Key.I); yield return null; Press(); yield return null;
            Assert.That(screen.IsOpen, Is.True); Assert.That(manager.ScreenCount, Is.EqualTo(1));
            InputActionAsset actions = new SerializedObject(screen).FindProperty("actions").objectReferenceValue as InputActionAsset;
            Assert.That(actions.FindActionMap("Gameplay").enabled, Is.False);
            Assert.That(screen.GetComponentsInChildren<InventorySlotView>().Length, Is.EqualTo(balance.InventorySlots));
            int source = inventory.Find(Item("wood")), destination = inventory.SlotCount - 1;
            screen.BeginDrag(source); screen.DropTo(destination); Assert.That(inventory.GetSlot(destination).Data, Is.SameAs(Item("wood")));
            screen.Split(destination); Assert.That(inventory.GetSlot(destination).Amount, Is.EqualTo(4));
            Press(Key.I); yield return null; Press(); yield return null; Assert.That(screen.IsOpen, Is.False);
            vitals.SetStat("hunger", 0f); vitals.SetStat("thirst", 0f);
            Assert.That(actions.FindAction("Gameplay/Quick1").controls.Count, Is.GreaterThan(0), "Quick1 must resolve the physical number key.");
            int food = inventory.Count(Item("cooked_meat")); Press(Key.Digit1); yield return null; Press(); yield return null;
            Assert.That(inventory.Count(Item("cooked_meat")), Is.EqualTo(food - 1)); Assert.That(vitals.Hunger, Is.GreaterThan(0f));
            yield return new WaitForSeconds(balance.ConsumableCooldown + 0.05f);
            Press(Key.Digit2); yield return null; Press(); yield return null; Assert.That(vitals.Thirst, Is.GreaterThan(0f));
            Assert.That(rig.transform.Find("HUD/SafeArea/HungerBar/Value").GetComponent<TMP_Text>().text, Does.Contain("30"));
        }
    }
}




