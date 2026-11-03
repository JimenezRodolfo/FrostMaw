using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static void PresentationStretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static Image PortraitShape(string name, Transform parent, UIThemeSO theme, float x, float y, float width, float height, UIStyle.Role role)
        {
            Image image = UIBuilder.CreatePanel(name, parent, theme); Place(image.rectTransform, x, y, width, height);
            image.GetComponent<UIStyle>().Configure(theme, role, image, image.GetComponent<Outline>()); image.raycastTarget = false; return image;
        }
        private static PortraitDialogueController BuildPortrait(Transform panel, TMP_Text greeting, GameBalanceSO balance, UIThemeSO theme)
        {
            Place(greeting.rectTransform, 170f, -80f, 1390f, 90f);
            Image frame = PortraitShape("Portrait", panel, theme, 30f, -78f, 115f, 92f, UIStyle.Role.Panel);
            Image hood = PortraitShape("Hood", frame.transform, theme, 10f, -4f, 95f, 85f, UIStyle.Role.Accent);
            Image face = PortraitShape("Face", frame.transform, theme, 25f, -15f, 66f, 61f, UIStyle.Role.Trail);
            PortraitShape("HardShadow", face.transform, theme, 48f, 0f, 18f, 61f, UIStyle.Role.Panel);
            PortraitShape("LeftEye", face.transform, theme, 10f, -16f, 10f, 7f, UIStyle.Role.Panel);
            PortraitShape("RightEye", face.transform, theme, 35f, -16f, 10f, 7f, UIStyle.Role.Panel);
            Image mouth = PortraitShape("Mouth", face.transform, theme, 18f, -43f, 28f, 4f, UIStyle.Role.Panel);
            Button advance = UIBuilder.CreateButton("DialogueAdvance", panel, theme, "dialogue.advance"); Place((RectTransform)advance.transform, 1580f, -95f, 175f, 60f);
            PortraitDialogueController dialogue = frame.gameObject.AddComponent<PortraitDialogueController>(); dialogue.Configure(balance, greeting, face, hood, mouth, theme, advance);
            PortraitLibrarySO library = AssetDatabase.LoadAssetAtPath<PortraitLibrarySO>(BindGeneratedAssets.LibraryPath);
            if (library != null) BindGeneratedAssets.Wire(dialogue, library);
            return dialogue;
        }
        private static void BuildBatch4Presentation(GameObject generated, GameObject rig, GameBalanceSO balance, UIThemeSO theme)
        {
            GameStateManager flow = generated.AddComponent<GameStateManager>(); UIManager manager = rig.GetComponent<UIManager>();
            ExpeditionController expedition = generated.GetComponent<ExpeditionController>();
            Transform parent = rig.GetComponentInChildren<InventoryUI>(true).transform.parent;
            Image backdrop = UIBuilder.CreatePanel("FlowBackdrop", parent, theme); PresentationStretch(backdrop.rectTransform); backdrop.gameObject.SetActive(false);
            Image panel = UIBuilder.CreatePanel("GameFlow", parent, theme); RectTransform rect = panel.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f; rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(950f, 780f);
            panel.gameObject.AddComponent<UIFitWithinParent>().Configure((RectTransform)parent, rect.sizeDelta);
            CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>(); GameFlowScreen screen = panel.gameObject.AddComponent<GameFlowScreen>();
            TMP_Text title = DynamicShopLabel("Title", panel.transform, theme, 50f, -40f, 850f, 65f);
            TMP_Text help = DynamicShopLabel("Help", panel.transform, theme, 50f, -130f, 850f, 150f);
            Button primary = UIBuilder.CreateButton("Continue", panel.transform, theme, string.Empty); Place((RectTransform)primary.transform, 70f, -310f, 810f, 65f);
            Button load = UIBuilder.CreateButton("Load", panel.transform, theme, "camp.load"); Place((RectTransform)load.transform, 70f, -395f, 810f, 65f);
            Button menu = UIBuilder.CreateButton("Menu", panel.transform, theme, string.Empty); Place((RectTransform)menu.transform, 70f, -480f, 810f, 65f);
            Button language = UIBuilder.CreateButton("Language", panel.transform, theme, "flow.language"); Place((RectTransform)language.transform, 70f, -565f, 810f, 65f);
            TMP_Text actionCaption = primary.GetComponentInChildren<TMP_Text>(), menuCaption = menu.GetComponentInChildren<TMP_Text>();
            Object.DestroyImmediate(actionCaption.GetComponent<UILocalizedLabel>()); Object.DestroyImmediate(menuCaption.GetComponent<UILocalizedLabel>());
            screen.Configure(group, primary.gameObject); screen.ConfigureFlow(flow, manager, expedition, title, help, primary, actionCaption, load, menu, menuCaption, language, backdrop.gameObject);
            AddScreen(manager, screen); screen.Hide();
            TMP_Text[] texts = panel.GetComponentsInChildren<TMP_Text>(true); for (int i = 0; i < texts.Length; i++) { Vector3 p = texts[i].transform.localPosition; p.z = -0.01f; texts[i].transform.localPosition = p; }
            BuildEnvironmentFeedback(rig, balance, theme);
        }
        private static void AddScreen(UIManager manager, UIScreen screen)
        {
            SerializedObject s = new SerializedObject(manager); SerializedProperty views = s.FindProperty("screens"); int index = views.arraySize; views.arraySize++;
            views.GetArrayElementAtIndex(index).objectReferenceValue = screen; s.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void BuildEnvironmentFeedback(GameObject rig, GameBalanceSO balance, UIThemeSO theme)
        {
            ColdFeedback cold = rig.GetComponentInChildren<ColdFeedback>(true);
            Transform parent = rig.transform.Find("Overlays/SafeArea");
            Image wetRoot = UIBuilder.CreatePanel("EnvironmentFeedback", parent, theme); PresentationStretch(wetRoot.rectTransform); wetRoot.raycastTarget = false;
            wetRoot.color = Color.clear; Object.DestroyImmediate(wetRoot.GetComponent<UIStyle>()); Object.DestroyImmediate(wetRoot.GetComponent<Outline>());
            Image[] drops = new Image[8];
            for (int i = 0; i < drops.Length; i++)
            {
                drops[i] = UIBuilder.CreatePanel("Droplet_" + i, wetRoot.transform, theme); Object.DestroyImmediate(drops[i].GetComponent<UIStyle>()); Object.DestroyImmediate(drops[i].GetComponent<Outline>());
                RectTransform r = drops[i].rectTransform; r.anchorMin = r.anchorMax = new Vector2(i % 2 == 0 ? 0.03f : 0.97f, 0.18f + (i / 2) * 0.21f); r.sizeDelta = new Vector2(15f + i * 2f, 45f + i * 5f); r.anchoredPosition = Vector2.zero; drops[i].raycastTarget = false; drops[i].color = Color.clear;
            }
            Image heat = UIBuilder.CreatePanel("HeatHaze", wetRoot.transform, theme); PresentationStretch(heat.rectTransform); heat.raycastTarget = false; heat.color = Color.clear;
            Object.DestroyImmediate(heat.GetComponent<UIStyle>()); Object.DestroyImmediate(heat.GetComponent<Outline>());
            Image darkness = UIBuilder.CreatePanel("Darkness", wetRoot.transform, theme); PresentationStretch(darkness.rectTransform); darkness.raycastTarget = false; darkness.color = Color.clear; darkness.sprite = PlaceholderAssets.FrostSprite();
            Object.DestroyImmediate(darkness.GetComponent<UIStyle>()); Object.DestroyImmediate(darkness.GetComponent<Outline>());
            TMP_Text banner = DynamicShopLabel("LayerBanner", wetRoot.transform, theme, 600f, -110f, 720f, 65f); banner.alignment = TextAlignmentOptions.Center;
            CanvasGroup bannerGroup = banner.gameObject.AddComponent<CanvasGroup>(); bannerGroup.alpha = 0f; bannerGroup.blocksRaycasts = false;
            EnvironmentFeedback feedback = wetRoot.gameObject.AddComponent<EnvironmentFeedback>(); feedback.Configure(balance, theme, banner, bannerGroup, drops, heat, darkness, cold);
            Button oldEffects = rig.transform.Find("Menus/SafeArea").GetComponentInChildren<InventoryUI>(true).transform.Find("BackpackEquipmentPage/ReducedColdEffects")?.GetComponent<Button>();
            if (oldEffects != null) { UnityEditor.Events.UnityEventTools.RemovePersistentListener(oldEffects.onClick, 0); UnityEditor.Events.UnityEventTools.AddPersistentListener(oldEffects.onClick, feedback.ToggleReducedEffects); }
            Button effects = UIBuilder.CreateButton("ReducedEffects", rig.GetComponentInChildren<GameFlowScreen>(true).transform, theme, "flow.effects"); Place((RectTransform)effects.transform, 70f, -650f, 810f, 65f);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(effects.onClick, feedback.ToggleReducedEffects);
        }
        /// <summary>Adds menu, death, NPC context and accessibility strings without replacing authored text.</summary>
        public static void AddPresentationStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath); SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            AddEntry(e, "dialogue.advance", "Saltar / seguir", "Skip / next");
            AddEntry(e, "dialogue.merchant.detail", "Cada reliquia recuerda su profundidad de origen. Las primeras extracciones y las ventas grandes otorgan Resonancia.", "Each relic remembers its extraction depth. First extractions and large sales grant Resonance.");
            AddEntry(e, "dialogue.smith.detail", "Repara antes de bajar. Una pieza rota conserva su peso y deja de protegerte.", "Repair before descending. Broken armor retains its weight and stops protecting you.");
            AddEntry(e, "dialogue.tailor.detail", "La resina aísla de la lluvia; la quitina protege del calor. Puedes mezclar piezas.", "Resin insulates against rain; chitin protects against heat. You can mix pieces.");
            AddEntry(e, "flow.title", "Ecos de las Fauces Heladas", "Echoes of the Frost Maw"); AddEntry(e, "flow.paused", "Expedición en pausa", "Expedition paused"); AddEntry(e, "flow.dead", "Has caído", "You fell");
            AddEntry(e, "flow.help", "Continúa la expedición o carga tu último guardado. Esc pausa; I abre la mochila; E interactúa. Guarda en un campamento.", "Continue the expedition or load your last save. Esc pauses; I opens inventory; E interacts. Save at a camp.");
            AddEntry(e, "flow.death_hint", "Tu mochila permanece donde caíste. Conservas la ropa, con desgaste adicional. Vuelve a {0} o al refugio y recupera tu mochila.", "Your backpack remains where you fell. Worn gear is retained with extra wear. Return to {0} or the Hub and recover your backpack.");
            AddEntry(e, "flow.continue", "Continuar expedición", "Continue expedition"); AddEntry(e, "flow.respawn", "Reaparecer en último campamento", "Respawn at last camp"); AddEntry(e, "flow.hub", "Reaparecer en el refugio", "Respawn at Hub");
            AddEntry(e, "flow.menu", "Volver al título", "Return to title"); AddEntry(e, "flow.language", "Español / English", "Español / English"); AddEntry(e, "flow.effects", "Alternar efectos reducidos", "Toggle reduced effects");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
