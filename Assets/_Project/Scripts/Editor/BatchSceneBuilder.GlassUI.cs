using System.Collections.Generic;
using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        /// <summary>Folder of the pre-rendered scenic videos of the title screen.</summary>
        public const string MenuVideoFolder = Constants.ProjectRoot + "/Video/";
        /// <summary>Scenic clips, one per layer, in playback order.</summary>
        public static readonly string[] MenuVideoIds = { "menu_frostpine", "menu_gorge", "menu_jungle", "menu_desert", "menu_caverns", "menu_garden", "menu_heart" };
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f), BottomRight = new Vector2(1f, 0f), BottomLeft = Vector2.zero, TopRight = Vector2.one, TopCentre = new Vector2(0.5f, 1f), BottomCentre = new Vector2(0.5f, 0f);
        private static Material glassText, glassTitle;

        private static void Pin(RectTransform rect, Vector2 anchor, float x, float y, float width, float height)
        { rect.anchorMin = rect.anchorMax = rect.pivot = anchor; rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height); rect.localScale = Vector3.one; }

        private static RectTransform PinChild(Transform parent, string name, Vector2 anchor, float x, float y, float width, float height)
        {
            RectTransform rect = parent.Find(name) as RectTransform;
            if (rect != null) Pin(rect, anchor, x, y, width, height);
            return rect;
        }

        private static TMP_Text GlassLabel(Transform t, float size, Color color, TextAlignmentOptions alignment, FontStyles style = FontStyles.Normal, bool wrap = false)
        {
            TMP_Text text = t != null ? t.GetComponent<TMP_Text>() : null;
            if (text == null) return null;
            UIStyle old = text.GetComponent<UIStyle>(); if (old != null) Object.DestroyImmediate(old); // this label keeps its own size and colour
            text.enableAutoSizing = false; text.fontSize = size; text.color = color; text.alignment = alignment; text.fontStyle = style;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; text.overflowMode = wrap ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
            text.fontSharedMaterial = glassText;
            return text;
        }

        private static Image GlassCard(string name, Transform parent, UIThemeSO theme, UIStyle.Role role, Vector2 anchor, float x, float y, float width, float height)
        {
            Transform existing = parent.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            Image card = UIBuilder.CreatePanel(name, parent, theme); card.raycastTarget = false;
            card.GetComponent<UIStyle>().Configure(theme, role, card, card.GetComponent<Outline>());
            Pin(card.rectTransform, anchor, x, y, width, height);
            return card;
        }

        private static void SetRole(Graphic graphic, UIThemeSO theme, UIStyle.Role role)
        {
            if (graphic == null) return;
            UIStyle style = graphic.GetComponent<UIStyle>();
            if (style != null) style.Configure(theme, role, graphic, graphic.GetComponent<Outline>());
        }

        private static Image Glyph(string name, Transform parent, string id, Color color, Vector2 anchor, float x, float y, float size)
        {
            Transform existing = parent.Find(name);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>(); image.sprite = UIGlassAssets.Glyph(id); image.color = color; image.raycastTarget = false; image.preserveAspect = true;
            Pin(image.rectTransform, anchor, x, y, size, size);
            return image;
        }

        private static void GlassBar(Transform hud, string name, Color tint, float x, float y, float width, float height, string valueChild, float font, UIThemeSO theme)
        {
            RectTransform bar = hud.Find(name) as RectTransform;
            if (bar == null) return;
            Pin(bar, TopLeft, x, y, width, height);
            bar.GetComponent<StatBar>().SetTint(tint);
            SetRole(bar.GetComponent<Image>(), theme, UIStyle.Role.Cell);
            if (bar.GetComponent<Mask>() == null) bar.gameObject.AddComponent<Mask>().showMaskGraphic = true; // the fill keeps the rounded shape
            foreach (string part in new[] { "Trail", "Fill" })
            {
                Image fill = bar.Find(part).GetComponent<Image>();
                fill.sprite = UIGlassAssets.Solid; fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
            }
            Transform value = valueChild != null ? bar.Find(valueChild) : null;
            if (value != null)
            {
                RectTransform r = (RectTransform)value; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = Vector2.one * 0.5f; r.offsetMin = r.offsetMax = Vector2.zero;
                GlassLabel(value, font, theme.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            }
        }

        /// <summary>Turns the generated interface into frosted glass: title menu over scenic videos, a clean HUD and glass menus.</summary>
        private static void BuildGlassInterface(GameObject generated, UIThemeSO theme, GameBalanceSO balance, AbyssLayerSO[] layers)
        {
            UIGlassAssets.Ensure(theme);
            ConfigureExplorerTheme(theme); // weathered paper and warm ink before any label takes its colour
            AddGlassStrings();
            glassText = UIGlassAssets.TextMaterial(theme.Font, "TMP_GlassText", 0.12f, 0.45f, 0.45f, 0.62f);
            glassTitle = UIGlassAssets.TextMaterial(theme.Font, "TMP_GlassTitle", 0.2f, 0.7f, 0.7f, 0.8f);
            Transform rig = generated.GetComponentInChildren<UIManager>(true).transform;
            foreach (Selectable s in rig.GetComponentsInChildren<Selectable>(true)) if (s.targetGraphic != null) SetRole(s.targetGraphic, theme, UIStyle.Role.Cell);
            foreach (IconSlot slot in rig.GetComponentsInChildren<IconSlot>(true)) SetRole(slot.GetComponent<Image>(), theme, UIStyle.Role.Slot);
            Transform menus = rig.Find("Menus/SafeArea");
            foreach (string backdrop in new[] { "InventoryBackdrop", "CampBackdrop", "ShopBackdrop", "FlowBackdrop", "SkillBackdrop" })
                SetRole(menus.Find(backdrop)?.GetComponent<Image>(), theme, UIStyle.Role.Veil);
            foreach (UIStyle style in rig.GetComponentsInChildren<UIStyle>(true)) style.Apply();
            foreach (Outline line in rig.GetComponentsInChildren<Outline>(true)) line.enabled = false; // glass has a rim of light instead of ink
            foreach (GridLayoutGroup grid in menus.GetComponentsInChildren<GridLayoutGroup>(true)) { Image frame = grid.GetComponent<Image>(); if (frame != null) frame.enabled = false; } // cells float on the panel
            foreach (string menu in new[] { "InventoryMenu", "CampMenu", "ShopMenu", "SkillTree" })
            {
                Transform title = menus.Find(menu + "/Title");
                if (title != null) { GlassLabel(title, 38f, theme.Text, TextAlignmentOptions.Left, FontStyles.Bold).fontSharedMaterial = glassTitle; }
            }
            BuildGlassInventory(menus, theme);
            BuildGlassHud(rig, theme, balance, layers);
            BuildGlassTitle(generated, rig, menus, theme, layers);
            BuildExplorerInterface(rig, menus, theme);
        }

        private static void BuildGlassInventory(Transform menus, UIThemeSO theme)
        {
            Transform panel = menus.Find("InventoryMenu"), page = panel.Find("BackpackEquipmentPage");
            foreach (InventorySlotView cell in panel.GetComponentsInChildren<InventorySlotView>(true))
            {
                RectTransform marker = cell.transform.Find("SelectedTool") as RectTransform;
                if (marker == null) continue;
                Pin(marker, TopRight, -6f, -5f, 88f, 20f);
                GlassLabel(marker, 13f, theme.Accent, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            }
            RectTransform weight = page.Find("WeightFill") as RectTransform;
            if (weight != null)
            {
                Image track = GlassCard("WeightTrack", page, theme, UIStyle.Role.Cell, TopLeft, weight.anchoredPosition.x, weight.anchoredPosition.y, weight.sizeDelta.x, weight.sizeDelta.y);
                track.transform.SetSiblingIndex(weight.GetSiblingIndex());
                Image fill = weight.GetComponent<Image>(); fill.sprite = UIGlassAssets.Solid; fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
            }
            foreach (Transform t in panel.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Selected" || !t.TryGetComponent(out Image selected)) continue;
                selected.sprite = UIGlassAssets.Solid; selected.type = Image.Type.Simple;
            }
            foreach (string part in new[] { "Head", "Body", "LeftArm", "RightArm", "LeftLeg", "RightLeg" }) // on glass the figure reads as stray blobs behind the cards
                page.Find("Silhouette" + part)?.gameObject.SetActive(false);
            LayoutGlassEquipment(panel, page, theme);
        }

        /// <summary>Two tidy columns: body pieces top to bottom on the left; gloves, totals and help on the right.</summary>
        private static void LayoutGlassEquipment(Transform panel, Transform page, UIThemeSO theme)
        {
            const float left = 940f, right = 1360f, width = 400f, top = -185f, step = 160f, height = 145f, footer = -865f, inset = 14f;
            EquipmentSlot[] column = { EquipmentSlot.Head, EquipmentSlot.Torso, EquipmentSlot.Legs, EquipmentSlot.Boots };
            for (int i = 0; i < column.Length; i++) PlaceArmorCard(page, column[i], left, top - i * step, width, height);
            PlaceArmorCard(page, EquipmentSlot.Gloves, right, top, width, height);
            float totalsTop = top - step, totalsHeight = step + height, helpTop = top - 3f * step;
            GlassCard("EquipmentTotalsCard", page, theme, UIStyle.Role.Cell, TopLeft, right, totalsTop, width, totalsHeight).raycastTarget = false;
            GlassCard("EquipmentHelpCard", page, theme, UIStyle.Role.Cell, TopLeft, right, helpTop, width, height).raycastTarget = false;
            page.Find("EquipmentTotalsCard").SetSiblingIndex(page.Find("EquipmentStats").GetSiblingIndex());
            page.Find("EquipmentHelpCard").SetSiblingIndex(page.Find("SetBonus").GetSiblingIndex());
            Place((RectTransform)page.Find("EquipmentStats"), right + inset, totalsTop - inset * 0.5f, width - inset * 2f, 165f);
            Place((RectTransform)page.Find("EquipmentComparison"), right + inset, totalsTop - 172f, width - inset * 2f, totalsHeight - 180f);
            Place((RectTransform)page.Find("SetBonus"), right + inset, helpTop - inset * 0.5f, width - inset * 2f, height - inset);
            Place((RectTransform)page.Find("ReducedColdEffects"), left, footer, 510f, 50f);
            Place((RectTransform)panel.Find("Close"), 1510f, footer, 250f, 50f);
        }

        private static void PlaceArmorCard(Transform page, EquipmentSlot slot, float x, float y, float width, float height)
        {
            RectTransform card = (RectTransform)page.Find("Equipment_" + SOGenerators.ArmorSuffix(slot));
            Place(card, x, y, width, height);
            float textWidth = width - 88f; // the icon column stays where it is, the text takes the rest so durability holds one line
            Place((RectTransform)card.Find("Name"), 80f, -38f, textWidth, 51f);
            Place((RectTransform)card.Find("Condition"), 80f, -93f, textWidth, 40f);
        }

        private static void BuildGlassHud(Transform rig, UIThemeSO theme, GameBalanceSO balance, AbyssLayerSO[] layers)
        {
            Transform hud = rig.Find("HUD/SafeArea");
            // ---- vitals: one compact card, every bar with its own colour and icon
            Image vitals = GlassCard("VitalsCard", hud, theme, UIStyle.Role.Panel, TopLeft, 24f, -24f, 452f, 140f);
            vitals.transform.SetAsFirstSibling();
            Glyph("GlyphHealth", vitals.transform, "heart", theme.HealthBar, TopLeft, 16f, -14f, 30f);
            Glyph("GlyphStamina", vitals.transform, "bolt", theme.StaminaBar, TopLeft, 19f, -55f, 24f);
            Glyph("GlyphHunger", vitals.transform, "food", theme.HungerBar, TopLeft, 17f, -92f, 28f);
            Glyph("GlyphThirst", vitals.transform, "drop", theme.ThirstBar, TopLeft, 243f, -92f, 28f);
            GlassBar(hud, "HealthBar", theme.HealthBar, 80f, -38f, 382f, 30f, "HealthValue", 17f, theme);
            GlassBar(hud, "StatBar", theme.StaminaBar, 80f, -80f, 382f, 14f, null, 0f, theme);
            RectTransform stamina = hud.Find("StatBar") as RectTransform;
            if (stamina != null) { SerializedObject s = new SerializedObject(stamina.GetComponent<StatBar>()); s.FindProperty("fadeWhenFull").boolValue = false; s.ApplyModifiedPropertiesWithoutUndo(); }
            GlassBar(hud, "HungerBar", theme.HungerBar, 76f, -116f, 182f, 26f, "Value", 14f, theme);
            GlassBar(hud, "ThirstBar", theme.ThirstBar, 302f, -116f, 160f, 26f, "Value", 14f, theme);
            // ---- load and pitons as two small chips under the vitals
            Image load = GlassCard("LoadChip", hud, theme, UIStyle.Role.Panel, TopLeft, 24f, -172f, 268f, 42f);
            Glyph("GlyphLoad", load.transform, "pack", theme.MutedText, TopLeft, 12f, -9f, 24f);
            Image pitons = GlassCard("PitonChip", hud, theme, UIStyle.Role.Panel, TopLeft, 300f, -172f, 176f, 42f);
            Glyph("GlyphPiton", pitons.transform, "piton", theme.MutedText, TopLeft, 12f, -9f, 24f);
            load.transform.SetSiblingIndex(1); pitons.transform.SetSiblingIndex(2);
            PinChild(hud, "Load", TopLeft, 68f, -172f, 216f, 42f); GlassLabel(hud.Find("Load"), 16f, theme.Text, TextAlignmentOptions.MidlineLeft);
            PinChild(hud, "Pitons", TopLeft, 344f, -172f, 126f, 42f); GlassLabel(hud.Find("Pitons"), 16f, theme.Text, TextAlignmentOptions.MidlineLeft);
            // ---- conditions stack under the chips, only while active
            RectTransform[] rows = new RectTransform[5];
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = hud.Find("Status" + i) as RectTransform;
                if (rows[i] == null) continue;
                Pin(rows[i], TopLeft, 24f, -224f - i * 54f, 300f, 46f);
                PinChild(rows[i], "Name", TopLeft, 14f, -2f, 180f, 36f); GlassLabel(rows[i].Find("Name"), 16f, theme.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                PinChild(rows[i], "Timer", TopRight, -12f, -2f, 100f, 36f); GlassLabel(rows[i].Find("Timer"), 15f, theme.MutedText, TextAlignmentOptions.MidlineRight);
                PinChild(rows[i], "Severity", BottomLeft, 12f, 5f, 276f, 4f);
            }
            hud.GetComponent<StatusIconBar>().ConfigureStack(rows, new Vector2(24f, -224f), 54f);
            // ---- temperature, top centre
            Image temperature = GlassCard("TemperaturePill", hud, theme, UIStyle.Role.Panel, TopCentre, 0f, -24f, 520f, 62f);
            temperature.transform.SetSiblingIndex(3);
            Glyph("GlyphThermo", temperature.transform, "thermo", theme.Text, TopLeft, 16f, -14f, 34f);
            PinChild(hud, "Temperature", TopCentre, 20f, -28f, 440f, 28f); GlassLabel(hud.Find("Temperature"), 16f, theme.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            PinChild(hud, "Thermometer", TopCentre, 20f, -62f, 436f, 10f);
            Image gaugeFill = hud.Find("Thermometer")?.GetComponent<Image>(); if (gaugeFill != null) { gaugeFill.sprite = UIGlassAssets.Solid; gaugeFill.type = Image.Type.Filled; gaugeFill.fillMethod = Image.FillMethod.Horizontal; }
            Image thermoTrack = GlassCard("ThermometerTrack", hud, theme, UIStyle.Role.Cell, TopCentre, 20f, -62f, 436f, 10f);
            thermoTrack.transform.SetSiblingIndex(hud.Find("Thermometer").GetSiblingIndex());
            // ---- depth, top right, with a gauge coloured by layer
            Image depthCard = GlassCard("DepthCard", hud, theme, UIStyle.Role.Panel, TopRight, -24f, -24f, 330f, 104f);
            depthCard.transform.SetSiblingIndex(4);
            Glyph("GlyphDepth", depthCard.transform, "depth", theme.Accent, TopLeft, 18f, -18f, 30f);
            PinChild(hud, "Depth", TopRight, -38f, -30f, 262f, 46f); GlassLabel(hud.Find("Depth"), 36f, theme.Text, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            PinChild(hud, "Layer", TopRight, -38f, -82f, 300f, 32f); GlassLabel(hud.Find("Layer"), 18f, theme.Accent, TextAlignmentOptions.MidlineRight);
            const float gaugeHeight = 520f, gaugeTop = -150f;
            Image track = GlassCard("DepthTrack", hud, theme, UIStyle.Role.Panel, TopRight, -30f, gaugeTop, 16f, gaugeHeight);
            track.transform.SetSiblingIndex(5);
            float world = 0f; foreach (AbyssLayerSO l in layers) world = Mathf.Max(world, -l.LowerY);
            for (int i = 0; i < layers.Length; i++)
            {
                GameObject band = new GameObject("Layer" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); band.transform.SetParent(track.transform, false);
                Image img = band.GetComponent<Image>(); img.sprite = UIGlassAssets.Solid; img.raycastTarget = false;
                Color c = theme.LayerAccent(layers[i].LayerId); c.a = 0.82f; img.color = c;
                float top = -layers[i].UpperY / world * gaugeHeight, bottom = -layers[i].LowerY / world * gaugeHeight;
                Pin(img.rectTransform, TopLeft, 4f, -top - 0.5f, 8f, bottom - top - 1f);
            }
            RectTransform gauge = hud.Find("DepthGauge") as RectTransform;
            if (gauge != null) { Pin(gauge, TopRight, -34f, gaugeTop, 8f, gaugeHeight); Image g = gauge.GetComponent<Image>(); UIStyle st = g.GetComponent<UIStyle>(); if (st != null) Object.DestroyImmediate(st); g.sprite = UIGlassAssets.Solid; g.type = Image.Type.Filled; g.fillMethod = Image.FillMethod.Vertical; g.fillOrigin = (int)Image.OriginVertical.Top; g.color = new Color(1f, 1f, 1f, 0.34f); gauge.SetSiblingIndex(track.transform.GetSiblingIndex() + 1); }
            Transform oldMarker = hud.Find("DepthMarkerRoot"); if (oldMarker != null) Object.DestroyImmediate(oldMarker.gameObject);
            RectTransform markerRoot = new GameObject("DepthMarkerRoot", typeof(RectTransform)).GetComponent<RectTransform>(); markerRoot.SetParent(hud, false);
            Pin(markerRoot, TopRight, -22f, gaugeTop, 32f, gaugeHeight);
            Image marker = GlassCard("Marker", markerRoot, theme, UIStyle.Role.Text, TopLeft, 0f, 0f, 32f, 6f);
            marker.rectTransform.pivot = new Vector2(0f, 0.5f);
            // ---- heartbeat under the gauge area
            RectTransform heart = hud.Find("HeartbeatIndicator") as RectTransform;
            if (heart != null) Pin(heart, TopRight, -70f, -152f, 110f, 110f);
            // ---- quickbar, bottom centre
            RectTransform quick = hud.Find("Quickbar") as RectTransform;
            Pin(quick, BottomCentre, 0f, 22f, 476f, 118f);
            for (int i = 0; i < 4; i++)
            {
                float x = 18f + i * 112f;
                PinChild(quick, "Quick" + (i + 1), TopLeft, x, -10f, 104f, 74f);
                RectTransform key = PinChild(quick, "Key" + (i + 1), TopLeft, x + 4f, -12f, 34f, 22f);
                GlassLabel(key, 14f, theme.MutedText, TextAlignmentOptions.MidlineLeft, FontStyles.Bold); key.SetAsLastSibling();
                RectTransform name = PinChild(quick, "QuickName" + i, TopLeft, x - 2f, -88f, 108f, 24f);
                GlassLabel(name, 13f, theme.Text, TextAlignmentOptions.Center);
            }
            // ---- held tool, bottom left
            RectTransform tool = hud.Find("ToolDisplay") as RectTransform;
            Pin(tool, BottomLeft, 24f, 22f, 356f, 118f);
            PinChild(tool, "HeldTool", TopLeft, 12f, -12f, 94f, 94f);
            PinChild(tool, "ToolName", TopLeft, 118f, -12f, 228f, 32f); GlassLabel(tool.Find("ToolName"), 20f, theme.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            PinChild(tool, "ToolCondition", TopLeft, 118f, -46f, 228f, 26f); GlassLabel(tool.Find("ToolCondition"), 15f, theme.MutedText, TextAlignmentOptions.MidlineLeft);
            PinChild(tool, "WheelHint", TopLeft, 118f, -76f, 228f, 28f); GlassLabel(tool.Find("WheelHint"), 12f, theme.MutedText, TextAlignmentOptions.MidlineLeft);
            // ---- weapon, bottom right
            RectTransform weapon = hud.Find("WeaponDisplay") as RectTransform;
            if (weapon != null) Pin(weapon, BottomRight, -24f, 22f, 356f, 92f);
            PinChild(hud, "WeaponReadout", BottomRight, -40f, 68f, 324f, 32f); GlassLabel(hud.Find("WeaponReadout"), 19f, theme.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            PinChild(hud, "WeaponCondition", BottomRight, -40f, 34f, 324f, 26f); GlassLabel(hud.Find("WeaponCondition"), 15f, theme.MutedText, TextAlignmentOptions.MidlineLeft);
            // ---- contextual prompt, only when there is something to do
            Image pill = GlassCard("PromptPill", hud, theme, UIStyle.Role.Panel, BottomCentre, 0f, 158f, 620f, 48f);
            CanvasGroup pillGroup = pill.gameObject.AddComponent<CanvasGroup>(); pillGroup.alpha = 0f; pillGroup.blocksRaycasts = false;
            RectTransform prompt = hud.Find("Interaction") as RectTransform;
            prompt.SetParent(pill.transform, false); Pin(prompt, new Vector2(0.5f, 0.5f), 0f, 0f, 596f, 44f);
            GlassLabel(prompt, 18f, theme.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            hud.GetComponent<HUDController>().ConfigureGlass(pillGroup, marker.rectTransform, gaugeHeight, "hud.depth_short");
            PinChild(hud, "HealthRecoveryHint", TopCentre, 0f, -100f, 760f, 60f); GlassLabel(hud.Find("HealthRecoveryHint"), 20f, theme.Warning, TextAlignmentOptions.Center, FontStyles.Bold, true);
            // ---- the walls of control text move into a panel opened with H
            Image help = GlassCard("ControlsPanel", hud, theme, UIStyle.Role.Panel, new Vector2(0f, 0.5f), 24f, 40f, 620f, 460f);
            CanvasGroup helpGroup = help.gameObject.AddComponent<CanvasGroup>(); helpGroup.alpha = 0f; helpGroup.blocksRaycasts = false; helpGroup.interactable = false;
            TMP_Text helpTitle = UIBuilder.CreateLabel("ControlsTitle", help.transform, theme, "hud.help_title"); Place(helpTitle.rectTransform, 24f, -16f, 560f, 40f);
            GlassLabel(helpTitle.transform, 24f, theme.Text, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            float helpY = -62f;
            foreach (string label in new[] { "Controls", "SurvivalControls", "EquipmentControls", "CombatControls" })
            {
                Transform t = hud.Find(label);
                if (t == null) continue;
                t.SetParent(help.transform, false);
                Place((RectTransform)t, 24f, helpY, 572f, 124f); GlassLabel(t, 15f, theme.MutedText, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
                helpY -= 128f;
            }
            Image hint = GlassCard("ControlsHint", hud, theme, UIStyle.Role.Panel, BottomLeft, 24f, 150f, 190f, 36f);
            CanvasGroup hintGroup = hint.gameObject.AddComponent<CanvasGroup>(); hintGroup.blocksRaycasts = false;
            TMP_Text hintLabel = UIBuilder.CreateLabel("Label", hint.transform, theme, "hud.help_hint");
            Pin(hintLabel.rectTransform, new Vector2(0.5f, 0.5f), 0f, 0f, 178f, 32f); GlassLabel(hintLabel.transform, 14f, theme.MutedText, TextAlignmentOptions.Center);
            HudHelpToggle toggle = hud.GetComponent<HudHelpToggle>(); if (toggle == null) toggle = hud.gameObject.AddComponent<HudHelpToggle>();
            toggle.Configure(helpGroup, hintGroup);
            Transform toasts = rig.Find("Overlays/SafeArea/ToastQueue");
            if (toasts != null) ((RectTransform)toasts).anchoredPosition = new Vector2(-70f, -150f);
        }

        private static void BuildGlassTitle(GameObject generated, Transform rig, Transform menus, UIThemeSO theme, AbyssLayerSO[] layers)
        {
            Transform panel = menus.Find("GameFlow");
            RectTransform rect = (RectTransform)panel;
            UIFitWithinParent fit = panel.GetComponent<UIFitWithinParent>();
            if (fit != null) fit.ConfigureAnchored((RectTransform)menus, new Vector2(590f, 760f));
            Pin(rect, new Vector2(0f, 0.5f), 90f, 0f, 590f, 760f);
            TMP_Text title = GlassLabel(panel.Find("Title"), 50f, theme.Text, TextAlignmentOptions.TopLeft, FontStyles.Bold, true);
            title.fontSharedMaterial = glassTitle; title.lineSpacing = -14f; Place(title.rectTransform, 44f, -40f, 510f, 124f);
            TMP_Text help = GlassLabel(panel.Find("Help"), 17f, theme.MutedText, TextAlignmentOptions.TopLeft, FontStyles.Normal, true);
            Place(help.rectTransform, 44f, -166f, 502f, 76f);
            string[] order = { "Continue", "Load", "Language", "ReducedEffects", "Menu" };
            for (int i = 0; i < order.Length; i++)
            {
                RectTransform button = panel.Find(order[i]) as RectTransform;
                if (button == null) continue;
                Place(button, 44f, -262f - i * 94f, 502f, 80f);
                TMP_Text caption = button.GetComponentInChildren<TMP_Text>(true);
                GlassLabel(caption.transform, 22f, theme.Text, TextAlignmentOptions.Center, i == 0 ? FontStyles.Bold : FontStyles.Normal);
            }
            // ---- the moving background
            Transform backdrop = menus.Find("FlowBackdrop");
            foreach (string old in new[] { "MenuVideo", "MenuVignette", "MenuCaption" }) { Transform t = backdrop.Find(old); if (t != null) Object.DestroyImmediate(t.gameObject); }
            GameObject videoObject = new GameObject("MenuVideo", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)); videoObject.transform.SetParent(backdrop, false);
            RawImage surface = videoObject.GetComponent<RawImage>(); surface.raycastTarget = false; PresentationStretch(surface.rectTransform); surface.enabled = false;
            GameObject shadeObject = new GameObject("MenuVignette", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); shadeObject.transform.SetParent(backdrop, false);
            Image shade = shadeObject.GetComponent<Image>(); shade.sprite = UIGlassAssets.Vignette; shade.raycastTarget = false; PresentationStretch(shade.rectTransform); shade.enabled = false;
            TMP_Text caption2 = UIBuilder.CreateLabel("MenuCaption", backdrop, theme, string.Empty);
            Pin(caption2.rectTransform, BottomRight, -48f, 36f, 760f, 44f); GlassLabel(caption2.transform, 24f, theme.Text, TextAlignmentOptions.MidlineRight, FontStyles.Italic);
            CanvasGroup captionGroup = caption2.gameObject.AddComponent<CanvasGroup>(); captionGroup.alpha = 0f; captionGroup.blocksRaycasts = false;
            List<VideoClip> clips = new List<VideoClip>(); List<string> keys = new List<string>();
            for (int i = 0; i < MenuVideoIds.Length; i++)
            {
                VideoClip clip = AssetDatabase.LoadAssetAtPath<VideoClip>(MenuVideoFolder + MenuVideoIds[i] + ".mp4");
                if (clip == null) continue;
                clips.Add(clip);
                keys.Add(i < layers.Length ? layers[i].NameKey : "flow.title");
            }
            MenuVideoBackdrop video = backdrop.GetComponent<MenuVideoBackdrop>(); if (video == null) video = backdrop.gameObject.AddComponent<MenuVideoBackdrop>();
            video.Configure(generated.GetComponent<GameStateManager>(), surface, shade, caption2, captionGroup, clips.ToArray(), keys.ToArray(), Shader.Find("Hidden/Abyss/GlassBlur"));
        }

        private static void AddGlassStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            AddEntry(e, "hud.help_title", "Controles", "Controls");
            AddEntry(e, "hud.depth_short", "{0:0} m", "{0:0} m");
            AddEntry(e, "hud.help_hint", "H  ·  Controles", "H  ·  Controls");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
