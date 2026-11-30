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
    /// <summary>Generated Batch 3 pointer interaction, transactional repair, protection, chest and layout coverage.</summary>
    public sealed class Batch3PlayableTests
    {
        private GameObject rig, floor;
        private InventoryComponent inventory;
        private EquipmentComponent equipment;
        private VitalsComponent vitals;
        private CraftingManager crafting;
        private Keyboard keyboard;
        private Mouse mouse;
        private Vector2 mousePosition;
        private InputSettings.UpdateMode oldUpdate;
        private InputSettings.BackgroundBehavior oldBackground;
        private InputSettings.EditorInputBehaviorInPlayMode oldEditor;
        private float oldCapture;
        private static ItemDataSO Item(string id) => AssetDatabase.LoadAssetAtPath<ItemDataSO>(SOGenerators.ItemsPath + id + ".asset");
        private static ArmorItemSO Armor(string id) => AssetDatabase.LoadAssetAtPath<ArmorItemSO>(SOGenerators.ArmorPath + id + ".asset");
        private static CraftingRecipeSO Recipe(string id) => AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>(SOGenerators.RecipesPath + id + ".asset");
        /// <summary>Creates the delivered rig with real Input System devices and a physical hub floor.</summary>
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            oldCapture = Time.captureDeltaTime; Time.captureDeltaTime = 1f / 60f;
            oldUpdate = InputSystem.settings.updateMode; oldBackground = InputSystem.settings.backgroundBehavior; oldEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>(); InputSystem.EnableDevice(keyboard); InputSystem.EnableDevice(mouse);
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.layer = Constants.GroundLayer; floor.transform.position = Vector3.down * 0.5f; floor.transform.localScale = new Vector3(100f, 1f, 100f);
            rig = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BatchSceneBuilder.Batch3PlayerPath));
            inventory = rig.GetComponentInChildren<InventoryComponent>(); equipment = rig.GetComponentInChildren<EquipmentComponent>(); vitals = rig.GetComponentInChildren<VitalsComponent>(); crafting = rig.GetComponentInChildren<CraftingManager>();
            for (int i = 0; i < 20; i++) yield return null;
        }
        /// <summary>Restores pause, timing, devices and session ownership.</summary>
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f; Time.captureDeltaTime = oldCapture;
            InputSystem.RemoveDevice(mouse); InputSystem.RemoveDevice(keyboard); InputSystem.settings.updateMode = oldUpdate; InputSystem.settings.backgroundBehavior = oldBackground; InputSystem.settings.editorInputBehaviorInPlayMode = oldEditor;
            Object.Destroy(rig); Object.Destroy(floor); yield return null;
        }
        private void Keys(params Key[] keys) { InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); InputSystem.Update(); }
        private void Pointer(Vector2 point, bool held = false, float scroll = 0f)
        {
            MouseState state = new MouseState { position = point, delta = point - mousePosition, scroll = new Vector2(0f, scroll) }.WithButton(MouseButton.Left, held);
            mousePosition = point; InputSystem.QueueStateEvent(mouse, state); InputSystem.Update();
        }
        private static Vector2 Center(Transform t) { RectTransform r = (RectTransform)t; return RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(r.rect.center)); }
        private IEnumerator Click(Transform target)
        { Vector2 p = Center(target); Pointer(p); yield return null; Pointer(p, true); yield return null; Pointer(p); yield return null; yield return null; }
        private int RecipeIndex(string id)
        { CraftingRecipeSO target = Recipe(id); for (int i = 0; i < crafting.RecipeCount; i++) if (crafting.GetRecipe(i) == target) return i; Assert.Fail("Missing recipe " + id); return -1; }
        /// <summary>Actual pointer tabs isolate crafting, preserve gameplay tool selection, compare candidates and equip/unequip anatomical slots.</summary>
        [UnityTest]
        public IEnumerator PointerTabsPaperDollCompareEquipAndDrag()
        {
            InventoryUI screen = rig.GetComponentInChildren<InventoryUI>(true); InventoryTabs tabs = screen.GetComponent<InventoryTabs>();
            Keys(Key.I); yield return null; Keys(); yield return null; Canvas.ForceUpdateCanvases();
            Assert.That(screen.IsOpen, Is.True); Assert.That(tabs.CraftingVisible, Is.False);
            LocalizationTableSO strings = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            Assert.That(strings.Get("equipment.menu", false), Does.Not.Contain("?")); Assert.That(strings.Get("item.frostpine_legs", false), Does.Not.Contain("?"));
            for (int i = 0; i < 3; i++) Assert.That(rig.transform.Find("Overlays/SafeArea/Pickup" + i).GetComponent<CanvasGroup>().alpha, Is.Zero);
            ArmorItemSO head = Armor("frostpine_head"); inventory.TryAdd(head, 1);
            Transform page = screen.transform.Find("BackpackEquipmentPage"), grid = page.Find("ItemGrid"); int slot = inventory.Find(head);
            Pointer(Center(grid.Find("Slot" + slot))); yield return null;
            Assert.That(page.Find("EquipmentComparison").GetComponent<TMP_Text>().text, Does.Contain("7"));
            yield return Click(grid.Find("Slot" + slot)); Assert.That(equipment.GetPiece(EquipmentSlot.Head).Data, Is.SameAs(head)); Assert.That(equipment.Stats.Warmth, Is.EqualTo(59f));
            yield return Click(page.Find("Equipment_head")); Assert.That(equipment.GetPiece(EquipmentSlot.Head).IsEmpty, Is.True);
            slot = inventory.Find(head); Vector2 from = Center(grid.Find("Slot" + slot)), to = Center(page.Find("Equipment_head"));
            Pointer(from); yield return null; Pointer(from, true); yield return null; Pointer(from + Vector2.right * 25f, true); yield return null;
            Assert.That(screen.IsDragging, Is.True); Pointer(to, true); yield return null; Pointer(to); yield return null; yield return null;
            Assert.That(equipment.GetPiece(EquipmentSlot.Head).Data, Is.SameAs(head)); Assert.That(screen.IsDragging, Is.False);
            ItemDataSO selected = inventory.SelectedTool.Data;
            yield return Click(screen.transform.Find("CraftingTab")); Assert.That(tabs.CraftingVisible, Is.True); Assert.That(page.gameObject.activeSelf, Is.False);
            ScrollRect scroll = screen.transform.Find("CraftingPage/RecipeScroll").GetComponent<ScrollRect>();
            Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));
            Pointer(Center(scroll.transform), scroll: -1200f); yield return null; Pointer(mousePosition); yield return null;
            Assert.That(scroll.verticalNormalizedPosition, Is.LessThan(1f)); Assert.That(inventory.SelectedTool.Data, Is.SameAs(selected));
            yield return Click(screen.transform.Find("BackpackEquipmentTab")); Assert.That(tabs.CraftingVisible, Is.False);
            inventory.TryRemove(Item("herb"), inventory.Count(Item("herb")));
            yield return Click(screen.transform.Find("CraftingTab"));
            Transform firstRecipe = screen.transform.Find("CraftingPage/RecipeScroll/Viewport/Content/Recipe" + RecipeIndex("antidote"));
            Assert.That(firstRecipe.GetComponent<Button>().interactable, Is.False, "Reopening crafting must revalidate ingredients changed in the other tab.");
            yield return Click(screen.transform.Find("Close")); Assert.That(screen.IsOpen, Is.False);
            Assert.That(screen.transform.parent.Find("InventoryBackdrop").gameObject.activeSelf, Is.False);
        }
        /// <summary>Camp and forge armor repairs preserve condition/cap and consume ingredients atomically, including late failures and backpack targets.</summary>
        [UnityTest]
        public IEnumerator AtomicArmorCraftAndRepair()
        {
            ArmorInstance head = equipment.GetPiece(EquipmentSlot.Head); equipment.Wear(EquipmentSlot.Head, head.MaximumDurability);
            inventory.TryAdd(Item("repair_kit"), 2); crafting.SetStation(CraftingStation.Camp);
            Assert.That(crafting.Begin(RecipeIndex("repair_city_head_camp")), Is.True); crafting.Simulate(2f);
            Assert.That(head.Condition, Is.EqualTo(0.5f)); Assert.That(inventory.Count(Item("repair_kit")), Is.EqualTo(1));
            Assert.That(crafting.Begin(RecipeIndex("repair_city_head_camp")), Is.True); inventory.TryRemove(Item("repair_kit"), 1); crafting.Simulate(2f);
            Assert.That(head.Condition, Is.EqualTo(0.5f));
            crafting.SetStation(CraftingStation.City); int wood = inventory.Count(Item("wood"));
            System.Action verifyCommit = () => { Assert.That(head.Condition, Is.EqualTo(1f)); Assert.That(inventory.Count(Item("wood")), Is.EqualTo(wood - 1)); };
            GameBootstrap.Instance.Events.EquipmentChanged += verifyCommit;
            Assert.That(crafting.Begin(RecipeIndex("repair_city_head_forge")), Is.True); crafting.Simulate(2f);
            GameBootstrap.Instance.Events.EquipmentChanged -= verifyCommit;
            Assert.That(head.Condition, Is.EqualTo(1f));
            equipment.Wear(EquipmentSlot.Head, head.MaximumDurability); equipment.TryUnequip(EquipmentSlot.Head);
            Assert.That(inventory.TryCraft(Recipe("repair_city_head_forge")), Is.True);
            Assert.That(inventory.GetSlot(inventory.Find(Armor("city_head"))).Condition, Is.EqualTo(1f));
            inventory.TryAdd(Item("wolf_pelt"), 5); inventory.TryAdd(Item("wood"), 5); inventory.TryAdd(Item("quartz"), 5);
            crafting.SetStation(CraftingStation.Backpack); Assert.That(crafting.Begin(RecipeIndex("frostpine_head")), Is.False);
            crafting.SetStation(CraftingStation.City); Assert.That(crafting.Begin(RecipeIndex("frostpine_head")), Is.True); crafting.Simulate(2f);
            ItemInstance result = inventory.GetSlot(inventory.Find(Armor("frostpine_head"))); Assert.That(result.Condition, Is.EqualTo(1f)); Assert.That(result.MaximumDurability, Is.EqualTo(GameBootstrap.Instance.Balance.TierOneArmorDurability));
            yield return null;
        }
        /// <summary>Defense mitigates physical hits, bleeding resistance composes with skills and god mode prevents both damage and wear.</summary>
        [UnityTest]
        public IEnumerator ProtectionWearAndBrokenVisuals()
        {
            GameBalanceSO b = GameBootstrap.Instance.Balance; float previous = vitals.Health, durability = equipment.GetPiece(EquipmentSlot.Torso).CurrentDurability;
            float expected = 25f * b.DefenseScale / (b.DefenseScale + equipment.Stats.Defense);
            Assert.That(vitals.ApplyPhysicalDamage(25f), Is.EqualTo(expected).Within(0.001f));
            Assert.That(vitals.Health, Is.EqualTo(previous - expected).Within(0.001f));
            Assert.That(equipment.GetPiece(EquipmentSlot.Torso).CurrentDurability, Is.EqualTo(durability - 25f * b.ArmorHitWear).Within(0.001f));
            for (int i = 0; i < 5; i++) { ArmorItemSO a = Armor("frostpine_" + SOGenerators.ArmorSuffix((EquipmentSlot)i)); inventory.TryAdd(a, 1); equipment.TryEquip(inventory.Find(a)); }
            vitals.ApplyStatus(SurvivalStatus.Bleeding, 1f); Assert.That(vitals.GetStatus(SurvivalStatus.Bleeding).Severity, Is.EqualTo(0.9f).Within(0.001f));
            GameBootstrap.Instance.Services.TryGet(out DebugCheatState cheats); cheats.GodMode = true; previous = vitals.Health; durability = equipment.GetPiece(EquipmentSlot.Torso).CurrentDurability;
            vitals.ApplyPhysicalDamage(100f); equipment.WearExposure(1f, 10f);
            Assert.That(vitals.Health, Is.EqualTo(previous)); Assert.That(equipment.GetPiece(EquipmentSlot.Torso).CurrentDurability, Is.EqualTo(durability));
            cheats.GodMode = false; Assert.That(vitals.SetStat("armor", 20f), Is.True);
            Assert.That(equipment.Stats.Warmth, Is.EqualTo(100f)); Assert.That(WornTorsoVisual().activeSelf, Is.True);
            vitals.SetStat("armor", 0f); Assert.That(equipment.Stats.Warmth, Is.Zero); Assert.That(equipment.Stats.FirstHypothermiaImmunity, Is.False);
            yield return null;
        }
        /// <summary>Worn Frostpine torso visual: the fitted skinned piece (Batch 7) or the legacy primitive placeholder.</summary>
        private GameObject WornTorsoVisual()
        {
            foreach (Transform t in equipment.GetComponentsInChildren<Transform>(true))
                if (t.name == "armor_frostpine_torso_worn" || t.name == "frostpine_torso_worn") return t.gameObject;
            Assert.Fail("Worn Frostpine torso visual not found.");
            return null;
        }
        /// <summary>A full backpack cannot partially empty or duplicate chest supplies.</summary>
        [UnityTest]
        public IEnumerator ChestBundleIsAllOrNothing()
        {
            GameObject chestObject = new GameObject("TestChest"), lid = new GameObject("Lid"); lid.transform.SetParent(chestObject.transform);
            EquipmentChest chest = chestObject.AddComponent<EquipmentChest>(); ArmorItemSO head = Armor("frostpine_head"), boots = Armor("frostpine_boots");
            chest.Configure(new[] { new InventoryComponent.StarterStack { item = head, amount = 1 }, new InventoryComponent.StarterStack { item = boots, amount = 1 } }, lid.transform);
            while (inventory.TryAdd(Item("pickaxe"), 1)) { }
            Assert.That(chest.TryOpen(inventory), Is.False); Assert.That(chest.Available, Is.True); Assert.That(inventory.Count(head), Is.Zero);
            inventory.TryRemove(Item("pickaxe"), 2); Assert.That(chest.TryOpen(inventory), Is.True); Assert.That(chest.Available, Is.False);
            Assert.That(chest.TryOpen(inventory), Is.False); Assert.That(inventory.Count(head), Is.EqualTo(1)); Assert.That(inventory.Count(boots), Is.EqualTo(1));
            Object.Destroy(chestObject); yield return null;
        }
        /// <summary>Both tabs fit HD and ultrawide safe areas, with body slots in anatomical order and no intersecting equipment cards.</summary>
        [UnityTest]
        public IEnumerator TabLayoutAtSupportedAspects()
        {
            InventoryUI screen = rig.GetComponentInChildren<InventoryUI>(true); GameObject host = new GameObject("LayoutHost", typeof(RectTransform)); host.SetActive(false);
            RectTransform area = (RectTransform)host.transform; GameObject copy = Object.Instantiate(screen.gameObject, area, false); RectTransform panel = (RectTransform)copy.transform;
            Vector2[] sizes = { new Vector2(1280f,720f), new Vector2(1920f,1080f), new Vector2(2560f,1080f), new Vector2(3440f,1440f) };
            for (int i = 0; i < sizes.Length; i++)
            {
                area.sizeDelta = sizes[i] / Mathf.Sqrt(sizes[i].x / 1920f * sizes[i].y / 1080f); area.ForceUpdateRectTransforms(); copy.GetComponent<UIFitWithinParent>().Configure(area, new Vector2(1805f,972f)); copy.GetComponent<UIFitWithinParent>().Fit();
                RectTransform[] content = { (RectTransform)copy.transform.Find("Close"), (RectTransform)copy.transform.Find("BackpackEquipmentTab"), (RectTransform)copy.transform.Find("CraftingTab"), (RectTransform)copy.transform.Find("CraftingPage/RecipeScroll") };
                for (int c = 0; c < content.Length; c++) Inside(area, content[c]);
                Transform page = copy.transform.Find("BackpackEquipmentPage");
                RectTransform head = (RectTransform)page.Find("Equipment_head"), torso = (RectTransform)page.Find("Equipment_torso"), legs = (RectTransform)page.Find("Equipment_legs"), boots = (RectTransform)page.Find("Equipment_boots");
                Assert.That(head.anchoredPosition.y, Is.GreaterThan(torso.anchoredPosition.y)); Assert.That(torso.anchoredPosition.y, Is.GreaterThan(legs.anchoredPosition.y)); Assert.That(legs.anchoredPosition.y, Is.GreaterThan(boots.anchoredPosition.y));
                for (int c = 0; c < 5; c++) Inside(panel, (RectTransform)page.Find("Equipment_" + SOGenerators.ArmorSuffix((EquipmentSlot)c)));
            }
            Object.Destroy(host); yield return null;
        }
        private static void Inside(RectTransform area, RectTransform child)
        {
            Vector3[] corners = new Vector3[4]; child.GetWorldCorners(corners);
            for (int i = 0; i < 4; i++) { Vector3 p = area.InverseTransformPoint(corners[i]); Assert.That(p.x, Is.InRange(area.rect.xMin - 1f, area.rect.xMax + 1f), child.name); Assert.That(p.y, Is.InRange(area.rect.yMin - 1f, area.rect.yMax + 1f), child.name); }
        }
    }
}
