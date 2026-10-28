using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static GameObject Page(string name, Transform parent)
        {
            GameObject page = new GameObject(name, typeof(RectTransform)); page.transform.SetParent(parent, false);
            RectTransform r = (RectTransform)page.transform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return page;
        }
        private static void BuildEquipmentUI(GameObject rig, UIThemeSO theme, GameBalanceSO balance, EquipmentComponent equipment, InventoryComponent inventory, CraftingManager crafting)
        {
            InventoryUI screen = rig.GetComponentInChildren<InventoryUI>(true); Transform panel = screen.transform;
            Image backdrop = UIBuilder.CreatePanel("InventoryBackdrop", panel.parent, theme); RectTransform shade = backdrop.rectTransform;
            shade.anchorMin = Vector2.zero; shade.anchorMax = Vector2.one; shade.offsetMin = shade.offsetMax = Vector2.zero;
            backdrop.raycastTarget = false; backdrop.transform.SetSiblingIndex(panel.GetSiblingIndex()); backdrop.gameObject.SetActive(false);
            GameObject gearPage = Page("BackpackEquipmentPage", panel), craftPage = Page("CraftingPage", panel);
            Object.DestroyImmediate(panel.GetComponent<CraftingUI>());
            Transform[] children = new Transform[panel.childCount]; for (int i = 0; i < children.Length; i++) children[i] = panel.GetChild(i);
            for (int i = 0; i < children.Length; i++)
            {
                string n = children[i].name;
                if (n == "CraftTitle" || n == "Station" || n.StartsWith("Recipe")) Object.DestroyImmediate(children[i].gameObject);
                else if (n == "ItemGrid" || n == "Help" || n == "Weight" || n == "WeightFill" || n == "Sort") children[i].SetParent(gearPage.transform, false);
            }
            panel.Find("Title").GetComponent<UILocalizedLabel>().Configure("equipment.menu", panel.Find("Title").GetComponent<TMP_Text>());
            Place((RectTransform)gearPage.transform.Find("ItemGrid"), 30f, -190f, 830f, 570f);
            Place((RectTransform)gearPage.transform.Find("Help"), 30f, -140f, 830f, 44f);
            TMP_Text help = gearPage.transform.Find("Help").GetComponent<TMP_Text>(); help.enableAutoSizing = true; help.fontSizeMin = 14f; help.fontSizeMax = 18f;
            Place((RectTransform)gearPage.transform.Find("Weight"), 30f, -780f, 800f, 40f);
            Place((RectTransform)gearPage.transform.Find("WeightFill"), 30f, -825f, 800f, 18f);
            Place((RectTransform)panel.Find("Close"), 1510f, -885f, 250f, 50f);
            Button gearTab = UIBuilder.CreateButton("BackpackEquipmentTab", panel, theme, "equipment.tab"); Place((RectTransform)gearTab.transform, 30f, -80f, 480f, 48f);
            Button craftTab = UIBuilder.CreateButton("CraftingTab", panel, theme, "craft.title"); Place((RectTransform)craftTab.transform, 525f, -80f, 350f, 48f);
            Image gearMarker = SurvivalFill("Selected", gearTab.transform, theme, 0f, -44f, 480f, 4f);
            Image craftMarker = SurvivalFill("Selected", craftTab.transform, theme, 0f, -44f, 350f, 4f);
            InventoryTabs tabs = panel.gameObject.AddComponent<InventoryTabs>(); tabs.Configure(gearPage, craftPage, gearTab, craftTab, gearMarker.gameObject, craftMarker.gameObject, screen, backdrop.gameObject);
            SurvivalLabel("EquipmentTitle", gearPage.transform, theme, "equipment.title", 940f, -140f, 790f, 38f);
            // Silhouette joints remain visible around the five anatomically placed cards.
            SilhouettePart(gearPage.transform, theme, "Head", 1268f, -185f, 92f, 92f);
            SilhouettePart(gearPage.transform, theme, "Body", 1230f, -300f, 170f, 235f);
            SilhouettePart(gearPage.transform, theme, "LeftArm", 1160f, -315f, 60f, 260f);
            SilhouettePart(gearPage.transform, theme, "RightArm", 1410f, -315f, 60f, 260f);
            SilhouettePart(gearPage.transform, theme, "LeftLeg", 1238f, -540f, 65f, 240f);
            SilhouettePart(gearPage.transform, theme, "RightLeg", 1328f, -540f, 65f, 240f);
            EquipmentUI view = gearPage.AddComponent<EquipmentUI>();
            EquipmentSlotView[] slots = new EquipmentSlotView[EquipmentComponent.SlotCount];
            float[] x = { 1205f, 1205f, 1205f, 940f, 1480f }, y = { -185f, -350f, -515f, -650f, -350f };
            // Boots are directly below the legs; gloves occupy the right-hand position.
            x[(int)EquipmentSlot.Boots] = 1205f; y[(int)EquipmentSlot.Boots] = -680f;
            TooltipUI tooltip = rig.GetComponentInChildren<TooltipUI>(true);
            for (int i = 0; i < slots.Length; i++)
            {
                Image card = UIBuilder.CreatePanel("Equipment_" + SOGenerators.ArmorSuffix((EquipmentSlot)i), gearPage.transform, theme); Place(card.rectTransform, x[i], y[i], 220f, 145f);
                Button command = card.gameObject.AddComponent<Button>(); command.targetGraphic = card;
                SurvivalLabel("SlotName", card.transform, theme, "equipment." + SOGenerators.ArmorSuffix((EquipmentSlot)i), 8f, -5f, 204f, 28f);
                IconSlot icon = UIBuilder.CreateIconSlot("Piece", card.transform, theme); Place((RectTransform)icon.transform, 8f, -39f, 62f, 88f); Object.DestroyImmediate(icon.GetComponent<Button>());
                icon.SetTooltip(tooltip, "equipment.empty", "equipment.help");
                TMP_Text name = SurvivalLabel("Name", card.transform, theme, string.Empty, 80f, -38f, 132f, 51f); name.enableAutoSizing = true; name.fontSizeMin = 14f; name.fontSizeMax = 20f;
                TMP_Text condition = SurvivalLabel("Condition", card.transform, theme, string.Empty, 80f, -93f, 132f, 40f); condition.enableAutoSizing = true; condition.fontSizeMin = 12f; condition.fontSizeMax = 17f;
                slots[i] = card.gameObject.AddComponent<EquipmentSlotView>(); slots[i].Configure(view, (EquipmentSlot)i, icon, name, condition, command, theme);
            }
            TMP_Text summary = SurvivalLabel("EquipmentStats", gearPage.transform, theme, string.Empty, 1460f, -525f, 310f, 165f); summary.enableAutoSizing = true; summary.fontSizeMin = 15f; summary.fontSizeMax = 21f;
            TMP_Text comparison = SurvivalLabel("EquipmentComparison", gearPage.transform, theme, string.Empty, 935f, -525f, 255f, 135f); comparison.enableAutoSizing = true; comparison.fontSizeMin = 14f; comparison.fontSizeMax = 20f;
            TMP_Text bonus = SurvivalLabel("SetBonus", gearPage.transform, theme, string.Empty, 1460f, -710f, 310f, 145f); bonus.enableAutoSizing = true; bonus.fontSizeMin = 14f; bonus.fontSizeMax = 19f;
            view.Configure(equipment, screen, tooltip, balance, slots, summary, comparison, bonus);
            BuildEquipmentRecipes(craftPage.transform, theme, inventory, crafting);
            BuildColdFeedback(rig, gearPage.transform, theme, balance);
            gearPage.SetActive(true); craftPage.SetActive(false); craftMarker.gameObject.SetActive(false);
        }
        private static void SilhouettePart(Transform parent, UIThemeSO theme, string name, float x, float y, float w, float h)
        {
            Image image = UIBuilder.CreatePanel("Silhouette" + name, parent, theme); Place(image.rectTransform, x, y, w, h);
            image.GetComponent<UIStyle>().Configure(theme, UIStyle.Role.Accent, image); image.gameObject.AddComponent<CanvasGroup>().alpha = 0.18f; image.raycastTarget = false;
        }
        private static void BuildEquipmentRecipes(Transform parent, UIThemeSO theme, InventoryComponent inventory, CraftingManager crafting)
        {
            TMP_Text station = SurvivalLabel("Station", parent, theme, string.Empty, 30f, -145f, 1600f, 42f);
            Image frame = UIBuilder.CreatePanel("RecipeScroll", parent, theme); Place(frame.rectTransform, 30f, -205f, 1730f, 650f);
            GameObject viewport = Page("Viewport", frame.transform); viewport.AddComponent<RectMask2D>();
            GameObject content = new GameObject("Content", typeof(RectTransform)); content.transform.SetParent(viewport.transform, false);
            RectTransform rect = (RectTransform)content.transform; rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = Vector2.one; rect.pivot = new Vector2(0f, 1f); rect.sizeDelta = new Vector2(0f, crafting.RecipeCount * 120f); rect.anchoredPosition = Vector2.zero;
            ScrollRect scroll = frame.gameObject.AddComponent<ScrollRect>(); scroll.viewport = (RectTransform)viewport.transform; scroll.content = rect; scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 35f;
            CraftingRecipeView[] rows = new CraftingRecipeView[crafting.RecipeCount];
            for (int i = 0; i < rows.Length; i++)
            {
                CraftingRecipeSO recipe = crafting.GetRecipe(i);
                Button button = UIBuilder.CreateButton("Recipe" + i, content.transform, theme, string.Empty); Place((RectTransform)button.transform, 5f, -i * 120f - 4f, 1715f, 110f);
                TMP_Text title = button.GetComponentInChildren<TMP_Text>(); Place(title.rectTransform, 90f, -4f, 1120f, 36f); title.alignment = TextAlignmentOptions.Left;
                ItemDataSO definition = recipe.Result != null ? recipe.Result : recipe.ArmorRepairTarget != null ? recipe.ArmorRepairTarget : LoadItem("pickaxe");
                Image icon = UIBuilder.CreatePanel("RecipeIcon", button.transform, theme); Place(icon.rectTransform, 12f, -14f, 62f, 62f); icon.GetComponent<UIStyle>().Configure(theme, UIStyle.Role.Text, icon); icon.sprite = definition.Icon; icon.preserveAspect = true; icon.raycastTarget = false;
                SurvivalLabel("StationRequirement", button.transform, theme, recipe.Station == CraftingStation.City ? "station.city" : recipe.Station == CraftingStation.Camp ? "station.camp" : "station.backpack", 1250f, -4f, 440f, 36f);
                TMP_Text[] counts = new TMP_Text[recipe.IngredientCount];
                for (int j = 0; j < counts.Length; j++)
                {
                    TMP_Text name = SurvivalLabel("Ingredient" + j, button.transform, theme, recipe.GetIngredient(j).item.NameKey, 90f + j * 520f, -52f, 370f, 45f); name.enableAutoSizing = true; name.fontSizeMin = 15f; name.fontSizeMax = 21f;
                    counts[j] = SurvivalLabel("Count" + j, button.transform, theme, string.Empty, 465f + j * 520f, -52f, 125f, 45f);
                }
                rows[i] = button.gameObject.AddComponent<CraftingRecipeView>(); rows[i].Configure(button, title, counts, theme, crafting, i);
            }
            parent.gameObject.AddComponent<CraftingUI>().Configure(crafting, inventory, rows, station);
        }
        private static void BuildColdFeedback(GameObject rig, Transform gearPage, UIThemeSO theme, GameBalanceSO balance)
        {
            Transform hud = rig.transform.Find("HUD/SafeArea");
            string[] obsolete = { "Controls", "SurvivalControls" }; for (int i = 0; i < obsolete.Length; i++) { Transform old = hud.Find(obsolete[i]); if (old != null) Object.DestroyImmediate(old.gameObject); }
            Place((RectTransform)hud.Find("Load"), 30f, -435f, 420f, 40f);
            TMP_Text hint = SurvivalLabel("EquipmentControls", hud, theme, "equipment.controls", 30f, -490f, 690f, 145f); hint.enableAutoSizing = true; hint.fontSizeMin = 14f; hint.fontSizeMax = 19f;
            TMP_Text readout = SurvivalLabel("Temperature", hud, theme, string.Empty, 610f, -25f, 420f, 45f);
            Image gauge = SurvivalFill("Thermometer", hud, theme, 610f, -80f, 420f, 14f);
            Transform overlay = rig.transform.Find("Overlays/SafeArea");
            Image frost = UIBuilder.CreatePanel("FrostVignette", overlay, theme); RectTransform edge = frost.rectTransform; edge.anchorMin = Vector2.zero; edge.anchorMax = Vector2.one; edge.offsetMin = edge.offsetMax = Vector2.zero;
            Object.DestroyImmediate(frost.GetComponent<UIStyle>()); Object.DestroyImmediate(frost.GetComponent<Outline>()); frost.sprite = PlaceholderAssets.FrostSprite(); frost.raycastTarget = false; frost.color = new Color(1f, 1f, 1f, 0f);
            Transform player = rig.GetComponentInChildren<EquipmentComponent>().transform;
            GameObject vapor = new GameObject("ColdBreath", typeof(ParticleSystem)); vapor.transform.SetParent(player, false); vapor.transform.localPosition = new Vector3(0f, 1.67f, 0.3f);
            ParticleSystem breath = vapor.GetComponent<ParticleSystem>(); breath.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = breath.main; main.loop = true; main.playOnAwake = true; main.startLifetime = 1.1f; main.startSize = 0.12f; main.startSpeed = 0.35f; main.maxParticles = 16; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startColor = new Color(theme.Text.r, theme.Text.g, theme.Text.b, 0.18f);
            ParticleSystem.ShapeModule shape = breath.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 12f; shape.radius = 0.03f;
            ParticleSystem.EmissionModule emission = breath.emission; emission.rateOverTime = balance.BreathRate;
            breath.GetComponent<ParticleSystemRenderer>().sharedMaterial = EnsureBreathMaterial(theme);
            ColdFeedback feedback = hud.gameObject.AddComponent<ColdFeedback>(); feedback.Configure(balance, theme, gauge, readout, frost, breath);
            Button reduced = UIBuilder.CreateButton("ReducedColdEffects", gearPage, theme, "equipment.effects"); Place((RectTransform)reduced.transform, 940f, -880f, 510f, 48f); UnityEventTools.AddPersistentListener(reduced.onClick, feedback.ToggleReducedEffects);
        }
        private static Material EnsureBreathMaterial(UIThemeSO theme)
        {
            string path = Constants.ProjectRoot + "/Materials/ColdBreath.mat"; Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(material, path); }
            material.SetFloat("_Surface", 1f); material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetTexture("_BaseMap", PlaceholderAssets.BreathSprite().texture); EditorUtility.SetDirty(material);
            return material;
        }
    }
}
