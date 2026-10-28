using System.IO;
using Abyss.Core;
using Abyss.Player;
using Abyss.UI;
using TMPro;
using UnityEditor;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Abyss.EditorTools
{
    /// <summary>Idempotent uGUI foundation and reusable prefab generator.</summary>
    public static class UIBuilder
    {
        /// <summary>Generated theme location.</summary>
        public const string ThemePath = Constants.ProjectRoot + "/ScriptableObjects/UI/UITheme.asset";
        /// <summary>Generated localization location.</summary>
        public const string StringsPath = Constants.ProjectRoot + "/ScriptableObjects/UI/Localization.asset";
        /// <summary>Generated input action asset.</summary>
        public const string ActionsPath = Constants.ProjectRoot + "/Input/Abyss.inputactions";
        /// <summary>Rebuilds reusable prefabs and the fully wired foundation prefab.</summary>
        [MenuItem("Tools/Abyss/Rebuild UI")]
        public static void Rebuild() => PrepareResources(RebuildAllReady, Debug.LogException);
        private static void RebuildAllReady()
        {
            RebuildReady();
            if (File.Exists(BatchSceneBuilder.Batch6ScenePath)) { BatchSceneBuilder.BuildBatch6Ready(); return; }
            if (File.Exists(BatchSceneBuilder.Batch5ScenePath)) { BatchSceneBuilder.BuildBatch5Ready(); return; }
            if (File.Exists(BatchSceneBuilder.Batch4ScenePath)) { BatchSceneBuilder.BuildBatch4Ready(); return; }
            if (File.Exists(BatchSceneBuilder.Batch3ScenePath)) { BatchSceneBuilder.BuildBatch3Ready(); return; }
            if (File.Exists(BatchSceneBuilder.Batch2ScenePath)) { BatchSceneBuilder.BuildReady(); BatchSceneBuilder.BuildBatch2Ready(); }
        }
        /// <summary>Builds UI synchronously after TMP resources have finished importing.</summary>
        public static void RebuildReady()
        {
            ProjectSetup.Configure();
            GameBalanceSO balance = SOGenerators.EnsureBalance();
            UIThemeSO theme = SOGenerators.EnsureAsset<UIThemeSO>(ThemePath);
            theme.SetDefaultFont(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset"));
            if (theme.Font == null) throw new System.InvalidOperationException("TMP font resources could not be imported.");
            EditorUtility.SetDirty(theme);
            LocalizationTableSO strings = SOGenerators.EnsureAsset<LocalizationTableSO>(StringsPath);
            strings.Initialize(new[]
            {
                Entry("debug.title", "Consola de desarrollo", "Development console"),
                Entry("debug.help", "F1: consola | teleport 0-6 | cave 1-5 [exit] | endgame | speed 0.1-10 | god | give <id> <cantidad> | set <stat> <valor> | timescale 0-10", "F1: console | teleport 0-6 | cave 1-5 [exit] | endgame | speed 0.1-10 | god | give <id> <amount> | set <stat> <value> | timescale 0-10"),
                Entry("debug.command", "Escribe un comando...", "Enter a command..."),
                Entry("debug.ok", "Comando ejecutado.", "Command executed."),
                Entry("debug.failed", "Comando inválido o sistema no disponible.", "Invalid command or unavailable system."),
                Entry("ui.close", "Cerrar", "Close"),
                Entry("ui.stat", "Estamina", "Stamina"),
                Entry("ui.tooltip.title", "Ranura", "Slot"),
                Entry("ui.tooltip.body", "Aquí se mostrará el objeto equipado.", "The equipped item will appear here."),
                Entry("ui.ready", "Base de interfaz lista.", "UI foundation ready.")
            });
            EditorUtility.SetDirty(strings);
            InputActionAsset actions = EnsureActions();
            Directory.CreateDirectory(Constants.UiPrefabFolder);
            AssetDatabase.Refresh();
            GameObject root = new GameObject("AbyssFoundation");
            try
            {
                root.AddComponent<GameBootstrap>().Configure(balance);
                UIManager manager = root.AddComponent<UIManager>();
                Transform target = new GameObject("DebugPlayerTarget").transform;
                target.SetParent(root.transform, false);
                target.gameObject.layer = Constants.PlayerLayer;
                target.gameObject.tag = Constants.PlayerTag;
                target.gameObject.AddComponent<PlayerStatsModifier>();
                Canvas hud = CreateCanvas("HUD", root.transform, Constants.HudCanvasOrder, RenderMode.ScreenSpaceOverlay);
                Canvas menus = CreateCanvas("Menus", root.transform, Constants.MenuCanvasOrder, RenderMode.ScreenSpaceOverlay);
                Canvas overlays = CreateCanvas("Overlays", root.transform, Constants.OverlayCanvasOrder, RenderMode.ScreenSpaceOverlay);
                Canvas markers = CreateCanvas("WorldMarkers", root.transform, Constants.WorldCanvasOrder, RenderMode.WorldSpace);
                markers.GetComponent<RectTransform>().sizeDelta = new Vector2(1920f, 1080f);
                markers.transform.localScale = Vector3.one * 0.001f;
                Transform hudSafe = CreateSafeRoot(hud.transform);
                Transform menuSafe = CreateSafeRoot(menus.transform);
                Transform overlaySafe = CreateSafeRoot(overlays.transform);
                StatBar bar = CreateBar("StatBar", hudSafe, theme);
                RectTransform barRect = (RectTransform)bar.transform;
                barRect.anchorMin = barRect.anchorMax = new Vector2(0f, 1f);
                barRect.pivot = new Vector2(0f, 1f); barRect.anchoredPosition = new Vector2(30f, -30f);
                Save(bar.gameObject, "StatBar");
                IconSlot slot = CreateIconSlot("IconSlot", hudSafe, theme);
                RectTransform slotRect = (RectTransform)slot.transform;
                slotRect.anchorMin = slotRect.anchorMax = Vector2.zero;
                slotRect.pivot = Vector2.zero; slotRect.anchoredPosition = new Vector2(30f, 30f);
                Save(slot.gameObject, "IconSlot");
                TooltipUI tooltip = CreateTooltip(overlaySafe, theme);
                Save(tooltip.gameObject, "TooltipUI");
                slot.SetTooltip(tooltip, "ui.tooltip.title", "ui.tooltip.body");
                ToastQueue toasts = CreateToasts(overlaySafe, theme);
                Save(toasts.gameObject, "ToastQueue");
                Image panel = CreatePanel("DebugConsole", menuSafe, theme);
                RectTransform consoleRect = panel.rectTransform;
                consoleRect.anchorMin = new Vector2(0.1f, 0.25f); consoleRect.anchorMax = new Vector2(0.9f, 0.75f);
                consoleRect.offsetMin = consoleRect.offsetMax = Vector2.zero;
                CanvasGroup consoleGroup = panel.gameObject.AddComponent<CanvasGroup>();
                VerticalLayoutGroup layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(20, 20, 20, 20); layout.spacing = theme.Spacing;
                layout.childControlHeight = true; layout.childForceExpandHeight = false;
                CreateLabel("Title", panel.transform, theme, "debug.title");
                CreateLabel("Help", panel.transform, theme, "debug.help");
                TMP_InputField field = CreateInputField(panel.transform, theme);
                TMP_Text result = CreateLabel("Result", panel.transform, theme, "debug.help");
                Button close = CreateButton("Close", panel.transform, theme, "ui.close");
                UIScreen screen = panel.gameObject.AddComponent<UIScreen>();
                screen.Configure(consoleGroup, field.gameObject); screen.Hide();
                panel.gameObject.AddComponent<UIAnimator>().Configure(consoleRect, consoleGroup);
                UnityEditor.Events.UnityEventTools.AddPersistentListener(close.onClick, manager.Pop);
                Navigation inputNav = field.navigation; inputNav.mode = Navigation.Mode.Explicit;
                inputNav.selectOnDown = close; inputNav.selectOnUp = close; field.navigation = inputNav;
                Navigation closeNav = close.navigation; closeNav.mode = Navigation.Mode.Explicit;
                closeNav.selectOnUp = field; closeNav.selectOnDown = field; close.navigation = closeNav;
                manager.Configure(actions, strings, new[] { screen });
                root.AddComponent<DebugCheatConsole>().Configure(screen, field, result, target, balance);
                CreateEventSystem(root.transform, actions);
                Save(root, "AbyssFoundation");
            }
            finally { Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("Abyss: UI foundation and reusable prefabs rebuilt.");
        }
        private static LocalizationTableSO.Entry Entry(string key, string es, string en) =>
            new LocalizationTableSO.Entry { key = key, es = es, en = en };
        /// <summary>Imports TMP essentials asynchronously and continues only after assets are available.</summary>
        public static void PrepareResources(System.Action ready, System.Action<System.Exception> failed)
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset") != null)
            { ready(); return; }
            try
            {
                PackageInfo package = PackageInfo.FindForAssembly(typeof(TMP_Text).Assembly);
                string[] files = Directory.GetFiles(package.resolvedPath, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories);
                if (files.Length == 0) throw new FileNotFoundException("TMP Essential Resources.unitypackage");
                void Cleanup()
                {
                    AssetDatabase.importPackageCompleted -= Completed;
                    AssetDatabase.importPackageFailed -= Failed;
                    AssetDatabase.importPackageCancelled -= Cancelled;
                }
                void Completed(string packageName)
                {
                    Cleanup();
                    EditorApplication.delayCall += () =>
                    {
                        try { AssetDatabase.Refresh(); ready(); }
                        catch (System.Exception exception) { failed(exception); }
                    };
                }
                void Failed(string packageName, string error)
                { Cleanup(); failed(new System.InvalidOperationException(error)); }
                void Cancelled(string packageName)
                { Cleanup(); failed(new System.OperationCanceledException(packageName)); }
                AssetDatabase.importPackageCompleted += Completed;
                AssetDatabase.importPackageFailed += Failed;
                AssetDatabase.importPackageCancelled += Cancelled;
                AssetDatabase.ImportPackage(files[0], false);
            }
            catch (System.Exception exception) { failed(exception); }
        }
        private static void Save(GameObject value, string name) => PrefabUtility.SaveAsPrefabAsset(value, Constants.UiPrefabFolder + "/" + name + ".prefab");
        /// <summary>Creates a styled panel with a thick black outline.</summary>
        public static Image CreatePanel(string name, Transform parent, UIThemeSO theme)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            Outline border = go.AddComponent<Outline>();
            go.AddComponent<UIStyle>().Configure(theme, UIStyle.Role.Panel, image, border);
            return image;
        }
        /// <summary>Creates a localized TMP label.</summary>
        public static TMP_Text CreateLabel(string name, Transform parent, UIThemeSO theme, string key)
        {
            GameObject go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
            label.font = theme.Font; label.raycastTarget = false;
            label.text = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(StringsPath)?.Get(key, false) ?? key;
            go.AddComponent<UIStyle>().Configure(theme, UIStyle.Role.Text, label);
            if (!string.IsNullOrEmpty(key)) go.AddComponent<UILocalizedLabel>().Configure(key, label);
            LayoutElement layout = go.AddComponent<LayoutElement>(); layout.minHeight = theme.TextSize + theme.Spacing;
            return label;
        }
        /// <summary>Creates a localized button with a theme-based navigation highlight.</summary>
        public static Button CreateButton(string name, Transform parent, UIThemeSO theme, string key)
        {
            Image panel = CreatePanel(name, parent, theme);
            Button button = panel.gameObject.AddComponent<Button>();
            button.targetGraphic = panel;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white; colors.highlightedColor = theme.Accent; colors.selectedColor = theme.Accent;
            colors.pressedColor = theme.Trail; colors.disabledColor = theme.Panel; button.colors = colors;
            TMP_Text text = CreateLabel("Label", panel.transform, theme, key); Stretch(text.rectTransform);
            text.alignment = TextAlignmentOptions.Center;
            panel.gameObject.AddComponent<LayoutElement>().preferredHeight = theme.TextSize + theme.Spacing * 2f;
            return button;
        }
        /// <summary>Creates a cached, smoothed stat bar with a delayed damage trail.</summary>
        public static StatBar CreateBar(string name, Transform parent, UIThemeSO theme)
        {
            Image background = CreatePanel(name, parent, theme);
            background.rectTransform.sizeDelta = new Vector2(320f, 36f);
            CanvasGroup group = background.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false;
            Image trail = CreateFill("Trail", background.transform, theme, UIStyle.Role.Trail);
            Image fill = CreateFill("Fill", background.transform, theme, UIStyle.Role.Accent);
            StatBar bar = background.gameObject.AddComponent<StatBar>();
            bar.Configure(fill, trail, group, theme, "stamina");
            return bar;
        }
        private static Image CreateFill(string name, Transform parent, UIThemeSO theme, UIStyle.Role role)
        {
            Image image = CreatePanel(name, parent, theme);
            Object.DestroyImmediate(image.GetComponent<Outline>());
            image.GetComponent<UIStyle>().Configure(theme, role, image);
            Stretch(image.rectTransform); image.raycastTarget = false;
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Horizontal; image.fillAmount = 1f;
            return image;
        }
        /// <summary>Creates a reusable item icon slot with count and durability.</summary>
        public static IconSlot CreateIconSlot(string name, Transform parent, UIThemeSO theme)
        {
            Image panel = CreatePanel(name, parent, theme); panel.rectTransform.sizeDelta = new Vector2(80f, 80f);
            if (theme.IconFrame != null) panel.sprite = theme.IconFrame;
            panel.gameObject.AddComponent<Button>().targetGraphic = panel;
            Image icon = CreatePanel("Icon", panel.transform, theme); Stretch(icon.rectTransform);
            icon.GetComponent<UIStyle>().Configure(theme, UIStyle.Role.Icon, icon);
            icon.rectTransform.offsetMin = Vector2.one * theme.Spacing; icon.rectTransform.offsetMax = -Vector2.one * theme.Spacing;
            icon.raycastTarget = false; icon.enabled = false; icon.preserveAspect = true;
            TMP_Text count = CreateLabel("Count", panel.transform, theme, string.Empty); Stretch(count.rectTransform);
            count.alignment = TextAlignmentOptions.BottomRight;
            Image condition = CreateFill("Durability", panel.transform, theme, UIStyle.Role.Accent);
            condition.rectTransform.anchorMax = new Vector2(1f, 0f); condition.rectTransform.sizeDelta = new Vector2(0f, 6f);
            IconSlot slot = panel.gameObject.AddComponent<IconSlot>(); slot.Configure(icon, count, condition);
            return slot;
        }
        /// <summary>Creates a grid with fixed columns and theme spacing.</summary>
        public static GridLayoutGroup CreateGrid(string name, Transform parent, UIThemeSO theme, int columns, Vector2 cellSize)
        {
            Image panel = CreatePanel(name, parent, theme);
            GridLayoutGroup grid = panel.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = Mathf.Max(1, columns);
            grid.cellSize = cellSize; grid.spacing = Vector2.one * theme.Spacing;
            return grid;
        }
        private static TooltipUI CreateTooltip(Transform parent, UIThemeSO theme)
        {
            Image panel = CreatePanel("TooltipUI", parent, theme); panel.rectTransform.sizeDelta = new Vector2(420f, 180f);
            panel.raycastTarget = false;
            CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>(); group.blocksRaycasts = false;
            VerticalLayoutGroup layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16); layout.spacing = theme.Spacing;
            TMP_Text title = CreateLabel("Title", panel.transform, theme, string.Empty);
            TMP_Text body = CreateLabel("Body", panel.transform, theme, string.Empty);
            TooltipUI view = panel.gameObject.AddComponent<TooltipUI>(); view.Configure(group, title, body); return view;
        }
        private static ToastQueue CreateToasts(Transform parent, UIThemeSO theme)
        {
            GameObject go = new GameObject("ToastQueue", typeof(RectTransform)); go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f); rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-30f, -30f); rect.sizeDelta = new Vector2(460f, 200f);
            VerticalLayoutGroup layout = go.AddComponent<VerticalLayoutGroup>(); layout.spacing = theme.Spacing;
            TMP_Text[] labels = new TMP_Text[3]; CanvasGroup[] groups = new CanvasGroup[3];
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i] = CreateLabel("Toast" + i, go.transform, theme, string.Empty);
                groups[i] = labels[i].gameObject.AddComponent<CanvasGroup>(); groups[i].alpha = 0f; groups[i].blocksRaycasts = false;
            }
            ToastQueue queue = go.AddComponent<ToastQueue>(); queue.Configure(labels, groups, theme); return queue;
        }
        private static TMP_InputField CreateInputField(Transform parent, UIThemeSO theme)
        {
            Image panel = CreatePanel("Command", parent, theme);
            panel.gameObject.AddComponent<LayoutElement>().preferredHeight = theme.TextSize + theme.Spacing * 2f;
            TMP_InputField field = panel.gameObject.AddComponent<TMP_InputField>();
            GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(panel.transform, false); Stretch((RectTransform)viewport.transform);
            TMP_Text text = CreateLabel("Text", viewport.transform, theme, string.Empty); Stretch(text.rectTransform);
            Object.DestroyImmediate(text.GetComponent<UILocalizedLabel>());
            TMP_Text placeholder = CreateLabel("Placeholder", viewport.transform, theme, "debug.command"); Stretch(placeholder.rectTransform);
            field.textViewport = (RectTransform)viewport.transform; field.textComponent = text; field.placeholder = placeholder;
            field.targetGraphic = panel; field.fontAsset = theme.Font;
            field.lineType = TMP_InputField.LineType.SingleLine;
            return field;
        }
        private static Canvas CreateCanvas(string name, Transform parent, int order, RenderMode mode)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false); Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = mode; canvas.sortingOrder = order;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }
        private static Transform CreateSafeRoot(Transform parent)
        {
            GameObject go = new GameObject("SafeArea", typeof(RectTransform), typeof(UISafeArea));
            go.transform.SetParent(parent, false); Stretch((RectTransform)go.transform); return go.transform;
        }
        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero; }
        private static InputActionAsset EnsureActions()
        {
            InputActionAsset existing = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
            if (existing != null)
            {
                if (existing.FindAction("UI/RightClick") != null) return existing;
                InputActionAsset updated = InputActionAsset.FromJson(File.ReadAllText(ActionsPath));
                updated.FindActionMap("UI", true).AddAction("RightClick", InputActionType.PassThrough, "<Mouse>/rightButton", expectedControlLayout: "Button");
                File.WriteAllText(ActionsPath, updated.ToJson()); Object.DestroyImmediate(updated);
                AssetDatabase.ImportAsset(ActionsPath, ImportAssetOptions.ForceSynchronousImport);
                return AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
            }
            InputActionAsset asset = ScriptableObject.CreateInstance<InputActionAsset>();
            InputActionMap gameplay = asset.AddActionMap("Gameplay");
            InputAction move = gameplay.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");
            gameplay.AddAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2").AddBinding("<Gamepad>/rightStick");
            AddButton(gameplay, "Jump", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            AddButton(gameplay, "Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            AddButton(gameplay, "Crouch", "<Keyboard>/leftCtrl", "<Gamepad>/buttonEast");
            AddButton(gameplay, "Interact", "<Keyboard>/e", "<Gamepad>/buttonWest");
            InputActionMap ui = asset.AddActionMap("UI");
            ui.AddAction("Point", InputActionType.PassThrough, "<Pointer>/position", expectedControlLayout: "Vector2");
            ui.AddAction("Click", InputActionType.PassThrough, "<Mouse>/leftButton", expectedControlLayout: "Button");
            ui.AddAction("RightClick", InputActionType.PassThrough, "<Mouse>/rightButton", expectedControlLayout: "Button");
            ui.AddAction("ScrollWheel", InputActionType.PassThrough, "<Mouse>/scroll", expectedControlLayout: "Vector2");
            InputAction navigate = ui.AddAction("Navigate", InputActionType.PassThrough, expectedControlLayout: "Vector2");
            navigate.AddBinding("<Gamepad>/leftStick"); navigate.AddBinding("<Gamepad>/dpad");
            navigate.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            AddButton(ui, "Submit", "<Keyboard>/enter", "<Gamepad>/buttonSouth");
            AddButton(ui, "Cancel", "<Keyboard>/escape", "<Gamepad>/buttonEast");
            Directory.CreateDirectory(Path.GetDirectoryName(ActionsPath)); File.WriteAllText(ActionsPath, asset.ToJson());
            Object.DestroyImmediate(asset); AssetDatabase.ImportAsset(ActionsPath);
            return AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
        }
        private static void AddButton(InputActionMap map, string name, string keyboard, string gamepad)
        { map.AddAction(name, InputActionType.Button, keyboard, expectedControlLayout: "Button").AddBinding(gamepad); }
        private static void CreateEventSystem(Transform parent, InputActionAsset actions)
        {
            GameObject go = new GameObject("EventSystem", typeof(EventSystem)); go.transform.SetParent(parent, false);
            InputSystemUIInputModule module = go.AddComponent<InputSystemUIInputModule>();
            WireInputModule(module, actions);
        }
        /// <summary>Persists UI input references explicitly so generated prefabs retain pointer and navigation actions.</summary>
        public static void WireInputModule(InputSystemUIInputModule module, InputActionAsset actions)
        {
            SerializedObject serialized = new SerializedObject(module);
            serialized.FindProperty("m_ActionsAsset").objectReferenceValue = actions;
            string[] fields = { "m_PointAction", "m_LeftClickAction", "m_RightClickAction", "m_ScrollWheelAction", "m_MoveAction", "m_SubmitAction", "m_CancelAction" };
            string[] names = { "Point", "Click", "RightClick", "ScrollWheel", "Navigate", "Submit", "Cancel" };
            for (int i = 0; i < fields.Length; i++)
                if (actions.FindAction("UI/" + names[i]) != null) serialized.FindProperty(fields[i]).objectReferenceValue = Reference(actions, names[i]);
            serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(module);
        }
        private static InputActionReference Reference(InputActionAsset asset, string name)
        {
            string path = Constants.ProjectRoot + "/Input/UI_" + name + ".asset";
            InputActionReference reference = AssetDatabase.LoadAssetAtPath<InputActionReference>(path);
            if (reference == null) { reference = InputActionReference.Create(asset.FindAction("UI/" + name, true)); AssetDatabase.CreateAsset(reference, path); }
            else { reference.Set(asset.FindAction("UI/" + name, true)); EditorUtility.SetDirty(reference); }
            return reference;
        }
    }
}
