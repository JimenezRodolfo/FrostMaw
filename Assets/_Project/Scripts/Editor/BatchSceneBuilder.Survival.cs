using System;
using System.IO;
using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        /// <summary>Batch 2 cumulative playable scene path.</summary>
        public const string Batch2ScenePath = Constants.ProjectRoot + "/Scenes/Batch2_Survival.unity";
        /// <summary>Fully wired survival player rig.</summary>
        public const string Batch2PlayerPath = Constants.ProjectRoot + "/Prefabs/Player/Batch2PlayerRig.prefab";
        private const string SurvivalRoot = "__Batch2Generated";
        /// <summary>Generates the complete survival loop on top of the Batch 1 world.</summary>
        [MenuItem("Tools/Abyss/Build Batch 2 Playable")]
        public static void BuildBatch2() => UIBuilder.PrepareResources(BuildBatch2Ready, Debug.LogException);
        /// <summary>Synchronously generates survival data, UI, player and resource nodes.</summary>
        public static void BuildBatch2Ready()
        {
            ProjectSetup.Configure();
            if (!File.Exists(Batch1ScenePath) || !File.Exists(PlayerPrefabPath)) BuildReady();
            SOGenerators.GenerateSurvivalData(); AddSurvivalStrings();
            InputActionAsset actions = EnsureSurvivalActions();
            GameBalanceSO balance = SOGenerators.EnsureBalance();
            UIThemeSO theme = AssetDatabase.LoadAssetAtPath<UIThemeSO>(UIBuilder.ThemePath);
            Scene source = SceneManager.GetSceneByPath(Batch1ScenePath);
            bool openedSource = !source.IsValid() || !source.isLoaded;
            if (openedSource) source = EditorSceneManager.OpenScene(Batch1ScenePath, OpenSceneMode.Additive);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene unsaved = SceneManager.GetSceneAt(i); if (!string.IsNullOrEmpty(unsaved.path)) continue;
                if (unsaved.rootCount == 0) { EditorSceneManager.CloseScene(unsaved, true); continue; }
                string backup = AssetDatabase.GenerateUniqueAssetPath(Constants.ProjectRoot + "/Scenes/UntitledBeforeBatch2.unity");
                if (!EditorSceneManager.SaveScene(unsaved, backup)) throw new InvalidOperationException("Could not preserve the untitled scene.");
            }
            Scene scene = SceneManager.GetSceneByPath(Batch2ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                scene = File.Exists(Batch2ScenePath) ? EditorSceneManager.OpenScene(Batch2ScenePath, OpenSceneMode.Additive)
                    : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++) if (roots[i].name == SurvivalRoot) UnityEngine.Object.DestroyImmediate(roots[i]);
            GameObject generated = UnityEngine.Object.Instantiate(FindRoot(source, GeneratedRoot)); generated.name = SurvivalRoot;
            SceneManager.MoveGameObjectToScene(generated, scene);
            Transform oldRig = generated.transform.Find("Batch1PlayerRig"); if (oldRig != null) UnityEngine.Object.DestroyImmediate(oldRig.gameObject);
            GameObject rig = PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath), scene) as GameObject;
            PrefabUtility.UnpackPrefabInstance(rig, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); rig.name = "Batch2PlayerRig";
            Transform player = rig.GetComponentInChildren<ThirdPersonClimbController>().transform;
            PlayerStatsModifier stats = player.GetComponent<PlayerStatsModifier>();
            StaminaComponent stamina = player.GetComponent<StaminaComponent>();
            VitalsComponent vitals = player.gameObject.AddComponent<VitalsComponent>();
            vitals.Configure(balance, stats, stamina, player.GetComponent<ThirdPersonClimbController>());
            string[] itemIds = { "wood", "herb", "quartz", "raw_meat", "torch", "piton", "pickaxe", "improvised_pickaxe", "knife", "spear", "bronze_relic", "cooked_meat", "water", "bandage", "antidote" };
            ItemDataSO[] catalog = new ItemDataSO[itemIds.Length];
            for (int i = 0; i < catalog.Length; i++) catalog[i] = LoadItem(itemIds[i]);
            InventoryComponent inventory = player.gameObject.AddComponent<InventoryComponent>();
            inventory.Configure(balance, stats, catalog, new[]
            {
                Starter("pickaxe", 1), Starter("knife", 1), Starter("wood", 8), Starter("herb", 8), Starter("quartz", 4),
                Starter("raw_meat", 4), Starter("piton", balance.StarterPitons), Starter("cooked_meat", 2), Starter("water", 5), Starter("bandage", 2), Starter("antidote", 1)
            }, LoadItem("piton"));
            Material toolMaterial = AssetDatabase.LoadAssetAtPath<Material>(Constants.ProjectRoot + "/Materials/Rope.mat");
            GameObject intact = Primitive("IntactTool", PrimitiveType.Cube, player, new Vector3(0.5f, 1f, 0.3f), new Vector3(0.12f, 0.7f, 0.12f), toolMaterial, Constants.PlayerLayer);
            GameObject worn = Primitive("WornTool", PrimitiveType.Cube, player, new Vector3(0.5f, 1f, 0.3f), new Vector3(0.12f, 0.4f, 0.12f), toolMaterial, Constants.PlayerLayer);
            UnityEngine.Object.DestroyImmediate(intact.GetComponent<Collider>()); UnityEngine.Object.DestroyImmediate(worn.GetComponent<Collider>()); worn.SetActive(false);
            EquipmentDegradationHandler wear = player.gameObject.AddComponent<EquipmentDegradationHandler>(); wear.Configure(balance, inventory, intact, worn);
            string[] recipeIds = { "bandage", "antidote", "torch", "improvised_pickaxe", "piton", "cooked_meat", "spear", "repair" };
            CraftingRecipeSO[] recipes = new CraftingRecipeSO[recipeIds.Length];
            for (int i = 0; i < recipes.Length; i++) recipes[i] = AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>(SOGenerators.RecipesPath + recipeIds[i] + ".asset");
            CraftingManager crafting = player.gameObject.AddComponent<CraftingManager>(); crafting.Configure(inventory, vitals, recipes);
            SurvivalInteractionController interactions = player.gameObject.AddComponent<SurvivalInteractionController>();
            interactions.Configure(balance, inventory, vitals, stamina, wear, crafting, actions, new[]
            { (ConsumableItemSO)LoadItem("cooked_meat"), (ConsumableItemSO)LoadItem("water"), (ConsumableItemSO)LoadItem("bandage"), (ConsumableItemSO)LoadItem("antidote") });
            BuildSurvivalUI(rig, theme, balance, inventory, crafting, interactions, actions);
            UIBuilder.WireInputModule(rig.GetComponentInChildren<UnityEngine.InputSystem.UI.InputSystemUIInputModule>(), actions);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(rig, Batch2PlayerPath); UnityEngine.Object.DestroyImmediate(rig);
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject; instance.transform.SetParent(generated.transform, true);
            BuildSurvivalNodes(generated.transform, balance);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = theme.LayerAccent(0) * 0.65f;
            RenderSettings.fog = true; RenderSettings.fogColor = theme.LayerAccent(1); RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = balance.ShaftRadius * 2f; RenderSettings.fogEndDistance = balance.ShaftRadius * 12f;
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, Batch2ScenePath); AssetDatabase.SaveAssets();
            if (openedSource) EditorSceneManager.CloseScene(source, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Batch2ScenePath);
            Debug.Log("Abyss: Batch 2 survival scene built.");
        }
        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++) if (roots[i].name == name) return roots[i];
            throw new InvalidOperationException("Missing generated scene root: " + name);
        }
        private static ItemDataSO LoadItem(string id) => AssetDatabase.LoadAssetAtPath<ItemDataSO>(SOGenerators.ItemsPath + id + ".asset");
        private static InventoryComponent.StarterStack Starter(string id, int amount) => new InventoryComponent.StarterStack { item = LoadItem(id), amount = amount };
        private static InputActionAsset EnsureSurvivalActions()
        {
            InputActionAsset transient = InputActionAsset.FromJson(File.ReadAllText(UIBuilder.ActionsPath));
            InputActionMap gameplay = transient.FindActionMap("Gameplay", true), ui = transient.FindActionMap("UI", true);
            for (int i = 1; i <= 4; i++)
            {
                InputAction quick = gameplay.FindAction("Quick" + i);
                if (quick == null) quick = gameplay.AddAction("Quick" + i, InputActionType.Button, "<Keyboard>/" + i);
                for (int j = 0; j < quick.bindings.Count; j++)
                    if (quick.bindings[j].path == "<Keyboard>/digit" + i) quick.ChangeBinding(j).WithPath("<Keyboard>/" + i);
            }
            if (ui.FindAction("Inventory") == null)
            { InputAction toggle = ui.AddAction("Inventory", InputActionType.Button, "<Keyboard>/i"); toggle.AddBinding("<Gamepad>/select"); }
            if (gameplay.FindAction("CycleTool") == null) gameplay.AddAction("CycleTool", InputActionType.Value, "<Mouse>/scroll/y", expectedControlLayout: "Axis");
            if (ui.FindAction("RightClick") == null) ui.AddAction("RightClick", InputActionType.PassThrough, "<Mouse>/rightButton", expectedControlLayout: "Button");
            string json = transient.ToJson(); UnityEngine.Object.DestroyImmediate(transient);
            if (json != File.ReadAllText(UIBuilder.ActionsPath))
            { File.WriteAllText(UIBuilder.ActionsPath, json); AssetDatabase.ImportAsset(UIBuilder.ActionsPath, ImportAssetOptions.ForceSynchronousImport); }
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(UIBuilder.ActionsPath);
        }
        private static void BuildSurvivalNodes(Transform root, GameBalanceSO balance)
        {
            Material rock = AssetDatabase.LoadAssetAtPath<Material>(Constants.ProjectRoot + "/Materials/GreyboxRock.mat");
            Material herb = AssetDatabase.LoadAssetAtPath<Material>(Constants.ProjectRoot + "/Materials/Rope.mat");
            Transform resources = new GameObject("SurvivalResources").transform; resources.SetParent(root, false);
            Vector3 hub = new Vector3(0f, 0f, balance.ShaftRadius + 5f);
            NodeObject("wood", resources, hub + new Vector3(-2f, 0.5f, 0f), herb);
            NodeObject("herb", resources, hub + new Vector3(-2f, 0.5f, 2f), herb);
            NodeObject("water", resources, hub + new Vector3(2f, 0.5f, 0f), herb);
            NodeObject("meat", resources, hub + new Vector3(2f, 0.5f, 2f), rock);
            StationObject("HubForge", resources, hub + new Vector3(0f, 0.3f, 2f), rock, CraftingStation.City);
            for (int i = 2; i <= 10; i += 2)
            {
                float y = -i * balance.ShaftSegmentHeight;
                Vector3 ledge = new Vector3(0f, y + 0.6f, balance.ShaftRadius - 0.7f);
                NodeObject("quartz", resources, ledge + Vector3.left * 1.5f, rock);
                NodeObject("relic", resources, ledge + Vector3.right * 1.5f, herb);
                if (i == 2) StationObject("CookingStand", resources, ledge + Vector3.forward * 0.7f, rock, CraftingStation.Camp);
            }
        }
        private static void NodeObject(string id, Transform root, Vector3 position, Material material)
        {
            GameObject node = Primitive("Resource_" + id, PrimitiveType.Sphere, root, position, Vector3.one * 0.8f, material, Constants.InteractableLayer);
            node.GetComponent<Collider>().isTrigger = true;
            node.AddComponent<ExtractableNode>().Configure(AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(SOGenerators.NodesPath + id + ".asset"), node.GetComponent<Renderer>());
        }
        private static void StationObject(string name, Transform root, Vector3 position, Material material, CraftingStation station)
        {
            GameObject go = Primitive(name, PrimitiveType.Cube, root, position, new Vector3(1f, 0.6f, 1f), material, Constants.InteractableLayer);
            go.AddComponent<CraftingStationPoint>().Configure(station);
        }
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        { rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f); rect.pivot = new Vector2(0f, 1f); rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height); }
        private static TMP_Text SurvivalLabel(string name, Transform parent, UIThemeSO theme, string key, float x, float y, float width, float height)
        { TMP_Text text = UIBuilder.CreateLabel(name, parent, theme, key); Place(text.rectTransform, x, y, width, height); return text; }
        private static Image SurvivalFill(string name, Transform parent, UIThemeSO theme, float x, float y, float width, float height)
        {
            Image fill = UIBuilder.CreatePanel(name, parent, theme); Place(fill.rectTransform, x, y, width, height);
            fill.raycastTarget = false; fill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
            fill.GetComponent<UIStyle>().Configure(theme, UIStyle.Role.Accent, fill); return fill;
        }
        private static TMP_Text SurvivalBar(string name, Transform parent, UIThemeSO theme, string statId, float y)
        {
            StatBar bar = UIBuilder.CreateBar(name, parent, theme); Place((RectTransform)bar.transform, 30f, y, 320f, 36f);
            SerializedObject s = new SerializedObject(bar); s.FindProperty("statId").stringValue = statId; s.ApplyModifiedPropertiesWithoutUndo();
            TMP_Text value = SurvivalLabel("Value", bar.transform, theme, string.Empty, 0f, 0f, 320f, 36f); value.alignment = TextAlignmentOptions.Center; return value;
        }
        private static void BuildSurvivalUI(GameObject rig, UIThemeSO theme, GameBalanceSO balance, InventoryComponent inventory,
            CraftingManager crafting, SurvivalInteractionController interactions, InputActionAsset actions)
        {
            Transform hud = rig.transform.Find("HUD/SafeArea");
            Transform placeholder = hud.Find("IconSlot"); if (placeholder != null) UnityEngine.Object.DestroyImmediate(placeholder.gameObject);
            Place((RectTransform)hud.Find("HealthRecoveryHint"), 380f, -130f, 600f, 90f);
            // Retain the existing health/stamina bars while moving traversal labels below all vitals.
            string[] names = { "Depth", "Layer", "Pitons", "Interaction", "Controls" };
            for (int i = 0; i < names.Length; i++)
            { RectTransform rect = (RectTransform)hud.Find(names[i]); rect.anchoredPosition += Vector2.down * 115f; }
            TMP_Text food = SurvivalBar("HungerBar", hud, theme, "hunger", -130f);
            TMP_Text water = SurvivalBar("ThirstBar", hud, theme, "thirst", -180f);
            TMP_Text load = SurvivalLabel("Load", hud, theme, string.Empty, 30f, -620f, 400f, 40f);
            SurvivalLabel("SurvivalControls", hud, theme, "survival.controls", 30f, -665f, 900f, 120f);
            Image heldPanel = UIBuilder.CreatePanel("ToolDisplay", hud, theme);
            RectTransform heldRect = heldPanel.rectTransform; heldRect.anchorMin = heldRect.anchorMax = heldRect.pivot = Vector2.zero;
            heldRect.anchoredPosition = new Vector2(24f, 24f); heldRect.sizeDelta = new Vector2(430f, 150f); heldPanel.raycastTarget = false;
            IconSlot held = UIBuilder.CreateIconSlot("HeldTool", heldPanel.transform, theme); Place((RectTransform)held.transform, 12f, -15f, 80f, 80f);
            TMP_Text heldName = SurvivalLabel("ToolName", heldPanel.transform, theme, string.Empty, 105f, -12f, 313f, 38f);
            TMP_Text condition = SurvivalLabel("ToolCondition", heldPanel.transform, theme, string.Empty, 105f, -55f, 313f, 38f);
            TMP_Text wheelHint = SurvivalLabel("WheelHint", heldPanel.transform, theme, "survival.wheel", 105f, -100f, 313f, 42f);
            wheelHint.enableAutoSizing = true; wheelHint.fontSizeMin = 14f; wheelHint.fontSizeMax = 20f;
            Image quickPanel = UIBuilder.CreatePanel("Quickbar", hud, theme);
            RectTransform quickRect = quickPanel.rectTransform; quickRect.anchorMin = quickRect.anchorMax = new Vector2(0.5f, 0f);
            quickRect.pivot = new Vector2(0.5f, 0f); quickRect.anchoredPosition = new Vector2(0f, 24f); quickRect.sizeDelta = new Vector2(840f, 144f); quickPanel.raycastTarget = false;
            IconSlot[] quick = new IconSlot[4]; TMP_Text[] quickNames = new TMP_Text[4]; Image[] cooldowns = new Image[4];
            for (int i = 0; i < quick.Length; i++)
            {
                float x = 12f + i * 210f;
                SurvivalLabel("Key" + (i + 1), quickPanel.transform, theme, "quick." + (i + 1), x, -8f, 72f, 30f);
                quick[i] = UIBuilder.CreateIconSlot("Quick" + (i + 1), quickPanel.transform, theme); Place((RectTransform)quick[i].transform, x, -48f, 72f, 72f);
                cooldowns[i] = SurvivalFill("Cooldown", quick[i].transform, theme, 0f, 0f, 72f, 8f); cooldowns[i].fillAmount = 0f;
                quickNames[i] = SurvivalLabel("QuickName" + i, quickPanel.transform, theme, string.Empty, x + 82f, -42f, 112f, 90f);
                quickNames[i].enableAutoSizing = true; quickNames[i].fontSizeMin = 16f; quickNames[i].fontSizeMax = theme.TextSize;
            }
            hud.gameObject.AddComponent<SurvivalHUDController>().Configure(balance, inventory, interactions, food, water, load, heldName, condition, held, quick, quickNames, cooldowns);
            BuildStatusRows(hud, theme, rig.GetComponentInChildren<TooltipUI>()); BuildPickupRows(rig.transform.Find("Overlays/SafeArea"), theme);
            UIManager manager = rig.GetComponent<UIManager>();
            Transform menuParent = rig.transform.Find("Menus/SafeArea");
            Image panel = UIBuilder.CreatePanel("InventoryMenu", menuParent, theme);
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = panel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            panel.rectTransform.anchoredPosition = Vector2.zero; panel.rectTransform.sizeDelta = new Vector2(1805f, 972f);
            panel.gameObject.AddComponent<UIFitWithinParent>().Configure((RectTransform)menuParent, new Vector2(1805f, 972f));
            CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>(); InventoryUI screen = panel.gameObject.AddComponent<InventoryUI>();
            SurvivalLabel("Title", panel.transform, theme, "inventory.title", 30f, -20f, 650f, 50f);
            SurvivalLabel("Help", panel.transform, theme, "inventory.help", 30f, -70f, 830f, 70f);
            GridLayoutGroup grid = UIBuilder.CreateGrid("ItemGrid", panel.transform, theme, 6, new Vector2(125f, 130f));
            Place((RectTransform)grid.transform, 30f, -150f, 830f, 590f);
            InventorySlotView[] cells = new InventorySlotView[balance.InventorySlots];
            for (int i = 0; i < cells.Length; i++)
            {
                IconSlot icon = UIBuilder.CreateIconSlot("Slot" + i, grid.transform, theme);
                TMP_Text label = SurvivalLabel("ItemName", icon.transform, theme, string.Empty, 4f, -78f, 117f, 48f); label.enableAutoSizing = true; label.fontSizeMin = 12f; label.fontSizeMax = 20f;
                RectTransform iconRect = (RectTransform)icon.transform.Find("Icon"); iconRect.anchorMax = new Vector2(1f, 1f); iconRect.anchorMin = new Vector2(0f, 0.4f);
                cells[i] = icon.gameObject.AddComponent<InventorySlotView>(); cells[i].Configure(screen, i, icon, label, icon.GetComponent<Button>(),
                    SurvivalLabel("SelectedTool", icon.transform, theme, "inventory.selected", 4f, -4f, 117f, 25f).gameObject);
            }
            TMP_Text weight = SurvivalLabel("Weight", panel.transform, theme, string.Empty, 30f, -760f, 800f, 45f);
            Image weightFill = SurvivalFill("WeightFill", panel.transform, theme, 30f, -815f, 800f, 18f);
            Button sort = UIBuilder.CreateButton("Sort", panel.transform, theme, "inventory.sort"); Place((RectTransform)sort.transform, 30f, -865f, 250f, 50f);
            Button close = UIBuilder.CreateButton("Close", panel.transform, theme, "ui.close"); Place((RectTransform)close.transform, 580f, -865f, 250f, 50f);
            UnityEventTools.AddPersistentListener(close.onClick, manager.Pop);
            screen.Configure(group, cells[0].gameObject);
            IconSlot ghost = UIBuilder.CreateIconSlot("InventoryDrag", menuParent, theme);
            RectTransform ghostRect = (RectTransform)ghost.transform; ghostRect.anchorMin = ghostRect.anchorMax = ghostRect.pivot = new Vector2(0.5f, 0.5f);
            ghostRect.sizeDelta = new Vector2(125f, 130f);
            CanvasGroup ghostGroup = ghost.gameObject.AddComponent<CanvasGroup>(); ghostGroup.alpha = 0f; ghostGroup.blocksRaycasts = false; ghostGroup.interactable = false;
            TMP_Text ghostLabel = SurvivalLabel("ItemName", ghost.transform, theme, string.Empty, 4f, -78f, 117f, 48f);
            ghostLabel.enableAutoSizing = true; ghostLabel.fontSizeMin = 12f; ghostLabel.fontSizeMax = 20f;
            screen.ConfigureInventory(inventory, interactions, manager, actions, cells, weight, weightFill, rig.GetComponentInChildren<TooltipUI>(), sort, ghost, ghostGroup, ghostLabel);
            BuildRecipeRows(panel.transform, theme, inventory, crafting);
            SerializedObject ui = new SerializedObject(manager); SerializedProperty screens = ui.FindProperty("screens"); int n = screens.arraySize; screens.arraySize++;
            screens.GetArrayElementAtIndex(n).objectReferenceValue = screen; ui.ApplyModifiedPropertiesWithoutUndo();
            screen.Hide();
        }
        private static void BuildRecipeRows(Transform panel, UIThemeSO theme, InventoryComponent inventory, CraftingManager crafting)
        {
            SurvivalLabel("CraftTitle", panel, theme, "craft.title", 900f, -20f, 700f, 50f);
            TMP_Text station = SurvivalLabel("Station", panel, theme, string.Empty, 900f, -75f, 750f, 45f);
            CraftingRecipeView[] rows = new CraftingRecipeView[crafting.RecipeCount];
            for (int i = 0; i < rows.Length; i++)
            {
                CraftingRecipeSO recipe = crafting.GetRecipe(i);
                Button button = UIBuilder.CreateButton("Recipe" + i, panel, theme, string.Empty);
                Place((RectTransform)button.transform, 900f, -135f - i * 96f, 850f, 86f);
                TMP_Text title = button.GetComponentInChildren<TMP_Text>(); Place(title.rectTransform, 12f, -4f, 600f, 35f); title.alignment = TextAlignmentOptions.Left;
                SurvivalLabel("StationRequirement", button.transform, theme, recipe.Station == CraftingStation.City ? "station.city" : recipe.Station == CraftingStation.Camp ? "station.camp" : "station.backpack", 600f, -4f, 235f, 35f);
                TMP_Text[] counts = new TMP_Text[recipe.IngredientCount];
                for (int j = 0; j < counts.Length; j++)
                {
                    SurvivalLabel("IngredientName" + j, button.transform, theme, recipe.GetIngredient(j).item.NameKey, 12f + j * 410f, -43f, 280f, 35f);
                    counts[j] = SurvivalLabel("IngredientCount" + j, button.transform, theme, string.Empty, 290f + j * 410f, -43f, 120f, 35f);
                }
                rows[i] = button.gameObject.AddComponent<CraftingRecipeView>(); rows[i].Configure(button, title, counts, theme, crafting, i);
            }
            panel.gameObject.AddComponent<CraftingUI>().Configure(crafting, inventory, rows, station);
        }
        private static void BuildStatusRows(Transform hud, UIThemeSO theme, TooltipUI tooltip)
        {
            CanvasGroup[] groups = new CanvasGroup[5]; TMP_Text[] timers = new TMP_Text[5]; Image[] fills = new Image[5];
            string[] keys = { "status.bleeding", "status.poison", "status.hypothermia", "status.wet", "status.heat" };
            for (int i = 0; i < groups.Length; i++)
            {
                Image panel = UIBuilder.CreatePanel("Status" + i, hud, theme); Place(panel.rectTransform, 1050f + i * 165f, -30f, 155f, 85f);
                groups[i] = panel.gameObject.AddComponent<CanvasGroup>();
                panel.gameObject.AddComponent<LocalizedTooltipTrigger>().Configure(tooltip, keys[i], keys[i] + ".help");
                SurvivalLabel("Name", panel.transform, theme, keys[i], 6f, -4f, 145f, 35f);
                timers[i] = SurvivalLabel("Timer", panel.transform, theme, string.Empty, 6f, -38f, 145f, 35f);
                fills[i] = SurvivalFill("Severity", panel.transform, theme, 0f, -78f, 155f, 7f);
            }
            hud.gameObject.AddComponent<StatusIconBar>().Configure(groups, timers, fills);
        }
        private static void BuildPickupRows(Transform overlay, UIThemeSO theme)
        {
            Image[] icons = new Image[3]; TMP_Text[] names = new TMP_Text[3], counts = new TMP_Text[3]; CanvasGroup[] groups = new CanvasGroup[3];
            for (int i = 0; i < groups.Length; i++)
            {
                Image panel = UIBuilder.CreatePanel("Pickup" + i, overlay, theme); Place(panel.rectTransform, 1250f, -600f - i * 75f, 600f, 65f);
                groups[i] = panel.gameObject.AddComponent<CanvasGroup>();
                icons[i] = UIBuilder.CreatePanel("Icon", panel.transform, theme); icons[i].GetComponent<UIStyle>().Configure(theme, UIStyle.Role.Text, icons[i]); icons[i].preserveAspect = true; Place(icons[i].rectTransform, 6f, -6f, 52f, 52f);
                names[i] = SurvivalLabel("Name", panel.transform, theme, string.Empty, 70f, -10f, 400f, 45f);
                counts[i] = SurvivalLabel("Amount", panel.transform, theme, string.Empty, 480f, -10f, 100f, 45f);
            }
            overlay.gameObject.AddComponent<PickupToastQueue>().Configure(theme, icons, names, counts, groups);
        }
        /// <summary>Isolated CI generation, idempotency and reference validation entry point.</summary>
        public static void RunBatch2()
        {
            try
            {
                BuildBatch2Ready(); string guid = AssetDatabase.AssetPathToGUID(Batch2PlayerPath);
                int count = FindRoot(SceneManager.GetSceneByPath(Batch2ScenePath), SurvivalRoot).GetComponentsInChildren<Transform>(true).Length;
                BuildBatch2Ready();
                if (count != FindRoot(SceneManager.GetSceneByPath(Batch2ScenePath), SurvivalRoot).GetComponentsInChildren<Transform>(true).Length || guid != AssetDatabase.AssetPathToGUID(Batch2PlayerPath))
                    throw new InvalidOperationException("Batch 2 generation is not idempotent.");
                int errors = ProjectValidator.Validate() + Batch2ProjectValidator.ValidateAssets();
                if (errors != 0) throw new InvalidOperationException("Batch 2 validation failed: " + errors);
                File.WriteAllText("Batch2Validation.txt", "PASS: Batch 2 build, stable GUID/hierarchy, complete references and catalog validation."); EditorApplication.Exit(0);
            }
            catch (Exception exception) { Debug.LogException(exception); File.WriteAllText("Batch2Validation.txt", exception.ToString()); EditorApplication.Exit(1); }
        }
    }
}
