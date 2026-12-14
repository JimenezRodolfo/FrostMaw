using System;
using Abyss.AI;
using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Color HoldColor = new Color(1f, 0.76f, 0.26f, 0.55f);

        /// <summary>Very last pass: true-colour icons, roomy inventory cells (ring, centred name, count, wear bar, gold halo for
        /// the equipped tool), padded tooltips, hold-to-learn skill tiles, the logo title screen with cartoon buttons, louder
        /// damage numbers and creature hit reactions with a strike telegraph. Idempotent.</summary>
        private static void BuildPolish(GameObject generated, UIThemeSO theme, GameBalanceSO balance)
        {
            UIPolishAssets.Ensure();
            AddPolishStrings();
            Transform rig = generated.GetComponentInChildren<UIManager>(true).transform, menus = rig.Find("Menus/SafeArea");
            Material outlined = UIPolishAssets.OutlinedText(theme.Font, "TMP_PolishOutline", 0.24f, true);
            PolishIcons(rig);
            PolishInventory(menus, outlined);
            PolishTooltip(rig);
            PolishSkillTree(menus);
            PolishTitle(menus, outlined);
            PolishRibbonTitles(menus);
            PolishCombatFeedback(rig, outlined);
            PolishCreatures(generated, balance);
            BuildPlaytestFixes(generated, balance);
        }

        // ------------------------------------------------------------------------------------------- icons
        // item art was tinted with the text ink (dark silhouettes): icons draw in their own colours
        private static void PolishIcons(Transform rig)
        {
            foreach (Image image in rig.GetComponentsInChildren<Image>(true))
            {
                if (image.name.IndexOf("Icon", StringComparison.OrdinalIgnoreCase) < 0 && image.name.IndexOf("Portrait", StringComparison.OrdinalIgnoreCase) < 0) continue;
                UIStyle style = image.GetComponent<UIStyle>();
                if (style != null)
                {
                    if (style.StyleRole != UIStyle.Role.Text) continue;
                    SerializedObject s = new SerializedObject(style);
                    s.FindProperty("role").enumValueIndex = (int)UIStyle.Role.Icon; s.ApplyModifiedPropertiesWithoutUndo();
                    style.Apply();
                }
                else if (image.sprite == null && image.color.r + image.color.g + image.color.b < 1.2f) image.color = Color.white; // runtime-filled icon left dark
            }
        }

        // ------------------------------------------------------------------------------------------- inventory
        private static void PolishInventory(Transform menus, Material outlined)
        {
            Transform panel = menus.Find("InventoryMenu"); if (panel == null) return;
            Transform gridObject = FindDeep(panel, "ItemGrid");
            GridLayoutGroup grid = gridObject != null ? gridObject.GetComponent<GridLayoutGroup>() : null;
            if (grid != null) { grid.cellSize = new Vector2(125f, 138f); grid.spacing = new Vector2(12f, 6f); grid.childAlignment = TextAnchor.UpperLeft; }
            foreach (InventorySlotView cell in panel.GetComponentsInChildren<InventorySlotView>(true)) PolishCell((RectTransform)cell.transform, outlined, true);
            Transform ghost = menus.Find("InventoryDrag");
            if (ghost != null) { PolishCell((RectTransform)ghost, outlined, false); ((RectTransform)ghost).sizeDelta = new Vector2(125f, 138f); }
        }

        // a cell is a brass ring with the item inside, its count on the ring's lower right, the wear bar under the ring and
        // the name centred on one line below it; the equipped tool glows gold behind the ring
        private static void PolishCell(RectTransform cell, Material outlined, bool marker)
        {
            const float ring = 100f, top = -2f, centre = top - ring * 0.5f;
            Image root = cell.GetComponent<Image>();
            UIStyle rootStyle = cell.GetComponent<UIStyle>(); if (rootStyle != null) Object.DestroyImmediate(rootStyle);
            Outline rootLine = cell.GetComponent<Outline>(); if (rootLine != null) Object.DestroyImmediate(rootLine);
            if (root != null) { root.sprite = null; root.color = new Color(1f, 1f, 1f, 0f); root.raycastTarget = true; root.material = null; } // the whole cell stays clickable
            Transform oldRing = cell.Find("Ring"); if (oldRing != null) Object.DestroyImmediate(oldRing.gameObject);
            Image ringImage = new GameObject("Ring", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            ringImage.transform.SetParent(cell, false); ringImage.transform.SetSiblingIndex(0);
            ringImage.sprite = UIJournalAssets.Slot; ringImage.preserveAspect = true; ringImage.raycastTarget = false;
            Center(ringImage.rectTransform, 0f, centre, ring, ring);
            Button button = cell.GetComponent<Button>(); if (button != null) button.targetGraphic = ringImage;
            RectTransform icon = cell.Find("Icon") as RectTransform;
            if (icon != null) { Center(icon, 0f, centre, 62f, 62f); icon.SetSiblingIndex(1); }
            TMP_Text count = cell.Find("Count")?.GetComponent<TMP_Text>();
            if (count != null)
            {
                UIStyle style = count.GetComponent<UIStyle>(); if (style != null) Object.DestroyImmediate(style);
                Center(count.rectTransform, 34f, centre - 34f, 52f, 30f);
                count.alignment = TextAlignmentOptions.Center; count.enableAutoSizing = false; count.fontSize = 22f; count.fontStyle = FontStyles.Bold;
                count.color = Color.white; if (outlined != null) count.fontSharedMaterial = outlined; count.raycastTarget = false;
            }
            RectTransform wear = cell.Find("Durability") as RectTransform;
            if (wear != null) { wear.anchorMin = wear.anchorMax = TopCenter; wear.pivot = TopCenter; wear.anchoredPosition = new Vector2(0f, top - ring - 1f); wear.sizeDelta = new Vector2(70f, 5f); }
            TMP_Text name = cell.Find("ItemName")?.GetComponent<TMP_Text>();
            if (name != null)
            {
                RectTransform r = name.rectTransform; r.anchorMin = new Vector2(0f, 1f); r.anchorMax = Vector2.one; r.pivot = TopCenter;
                r.anchoredPosition = new Vector2(0f, top - ring - 8f); r.sizeDelta = new Vector2(-2f, 28f);
                name.alignment = TextAlignmentOptions.Center; name.textWrappingMode = TextWrappingModes.NoWrap; name.overflowMode = TextOverflowModes.Ellipsis;
                name.enableAutoSizing = true; name.fontSizeMin = 12f; name.fontSizeMax = 16f; name.fontStyle = FontStyles.Bold; name.color = UIJournalAssets.Ink;
                name.margin = Vector4.zero; name.raycastTarget = false;
            }
            if (!marker) return;
            Transform selected = cell.Find("SelectedTool"); if (selected == null) return;
            TMP_Text caption = selected.GetComponent<TMP_Text>();
            UILocalizedLabel localized = selected.GetComponent<UILocalizedLabel>(); if (localized != null) Object.DestroyImmediate(localized);
            if (caption != null) { caption.text = string.Empty; caption.raycastTarget = false; }
            RectTransform halo = (RectTransform)selected; Center(halo, 0f, centre, ring + 34f, ring + 34f); halo.SetSiblingIndex(0);
            Transform oldGlow = selected.Find("Glow"); if (oldGlow != null) Object.DestroyImmediate(oldGlow.gameObject);
            Image glow = new GameObject("Glow", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            glow.transform.SetParent(selected, false); glow.sprite = UIPolishAssets.GlowRing; glow.raycastTarget = false; PresentationStretch(glow.rectTransform);
        }

        private static void Center(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = TopCenter; rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height); rect.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------------------------------- tooltip
        private static void PolishTooltip(Transform rig)
        {
            Transform tip = rig.Find("Overlays/SafeArea/TooltipUI"); if (tip == null) return;
            RectTransform rect = (RectTransform)tip; rect.sizeDelta = new Vector2(460f, rect.sizeDelta.y);
            VerticalLayoutGroup layout = tip.GetComponent<VerticalLayoutGroup>();
            if (layout != null)
            {
                layout.padding = new RectOffset(32, 32, 28, 30); layout.spacing = 8f; layout.childAlignment = TextAnchor.UpperCenter;
                layout.childControlWidth = true; layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            }
            ContentSizeFitter fit = tip.GetComponent<ContentSizeFitter>(); if (fit == null) fit = tip.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained; fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            TMP_Text title = tip.Find("Title")?.GetComponent<TMP_Text>(), body = tip.Find("Body")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                title.alignment = TextAlignmentOptions.Center; title.fontStyle = FontStyles.Bold; title.enableAutoSizing = false; title.fontSize = 26f;
                title.color = UIJournalAssets.Crimson; title.textWrappingMode = TextWrappingModes.Normal;
            }
            if (body != null)
            {
                body.alignment = TextAlignmentOptions.Top; body.fontStyle = FontStyles.Normal; body.enableAutoSizing = false; body.fontSize = 20f;
                body.color = UIJournalAssets.Ink; body.textWrappingMode = TextWrappingModes.Normal; body.lineSpacing = -4f;
            }
        }

        // ------------------------------------------------------------------------------------------- skill tree
        private static void PolishSkillTree(Transform menus)
        {
            Transform panel = menus.Find("SkillTree"); if (panel == null) return;
            SkillTreeUI screen = panel.GetComponent<SkillTreeUI>();
            foreach (SkillNodeView node in panel.GetComponentsInChildren<SkillNodeView>(true)) node.ConfigureHold(HoldFill(node.transform, 9f));
            Transform learn = panel.Find("Learn"); if (learn == null || screen == null) return;
            SkillLearnHold hold = learn.GetComponent<SkillLearnHold>(); if (hold == null) hold = learn.gameObject.AddComponent<SkillLearnHold>();
            hold.Configure(screen, HoldFill(learn, 5f));
            screen.ConfigureHold(hold);
        }

        // gold bar that fills left to right over the tile while it is held
        private static Image HoldFill(Transform parent, float inset)
        {
            Transform old = parent.Find("HoldFill"); if (old != null) Object.DestroyImmediate(old.gameObject);
            Image fill = new GameObject("HoldFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            fill.transform.SetParent(parent, false); fill.transform.SetSiblingIndex(0);
            fill.sprite = UIPolishAssets.Solid; fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f; fill.color = HoldColor; fill.raycastTarget = false;
            RectTransform r = fill.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(inset, inset); r.offsetMax = new Vector2(-inset, -inset);
            return fill;
        }

        // ------------------------------------------------------------------------------------------- title
        private static void PolishTitle(Transform menus, Material outlined)
        {
            Transform panel = menus.Find("GameFlow"); if (panel == null) return;
            GameFlowScreen screen = panel.GetComponent<GameFlowScreen>();
            const float width = 640f, height = 940f, buttonWidth = 470f, buttonHeight = 84f, stackTop = -300f, stackStep = 96f;
            RectTransform rect = (RectTransform)panel;
            UIFitWithinParent fit = panel.GetComponent<UIFitWithinParent>(); if (fit != null) fit.ConfigureAnchored((RectTransform)menus, new Vector2(width, height));
            Pin(rect, Middle, 0f, -10f, width, height);
            // ---- the logo replaces the written title on the title screen
            Transform oldLogo = panel.Find("Logo"); if (oldLogo != null) Object.DestroyImmediate(oldLogo.gameObject);
            Image logo = new GameObject("Logo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            logo.transform.SetParent(panel, false); logo.sprite = UIPolishAssets.Logo; logo.preserveAspect = true; logo.raycastTarget = false;
            Pin(logo.rectTransform, TopCenter, 0f, 24f, 900f, 266f);
            logo.gameObject.AddComponent<UIIdleFloat>();
            Image box = panel.GetComponent<Image>(); if (box != null) box.enabled = false; // no paper box: the buttons float over the film / map table
            screen.ConfigureLogo(logo.gameObject, null);
            // ---- pause / death headings, centred over the stack in light ink
            TMP_Text title = panel.Find("Title")?.GetComponent<TMP_Text>(), help = panel.Find("Help")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                Place(title.rectTransform, 0f, -40f, width, 140f); title.alignment = TextAlignmentOptions.Top;
                title.color = UIJournalAssets.Cream; title.fontSize = 56f; if (outlined != null) title.fontSharedMaterial = outlined;
            }
            if (help != null)
            {
                Place(help.rectTransform, 20f, -186f, width - 40f, 96f); help.alignment = TextAlignmentOptions.Top;
                help.color = new Color(0.93f, 0.88f, 0.78f, 1f); help.fontSize = 20f;
            }
            // ---- cartoon buttons with a snow cap
            Sprite idle = UIPolishAssets.MenuButton, hot = UIPolishAssets.MenuButtonHot, pressed = UIPolishAssets.MenuButtonPressed;
            string[] order = { "Continue", "NewGame", "Load", "Options", "Menu", "Quit" };
            RectTransform[] stack = new RectTransform[order.Length];
            for (int i = 0; i < order.Length; i++)
            {
                RectTransform b = panel.Find(order[i]) as RectTransform; stack[i] = b;
                if (b == null) continue;
                Place(b, (width - buttonWidth) * 0.5f, stackTop - i * stackStep, buttonWidth, buttonHeight);
                Image plate = b.GetComponent<Image>();
                UIStyle style = b.GetComponent<UIStyle>(); if (style != null) Object.DestroyImmediate(style);
                Outline line = b.GetComponent<Outline>(); if (line != null) Object.DestroyImmediate(line);
                plate.sprite = idle; plate.type = Image.Type.Sliced; plate.pixelsPerUnitMultiplier = 1.5f; plate.color = Color.white; plate.material = null;
                Button button = b.GetComponent<Button>();
                button.transition = Selectable.Transition.SpriteSwap; button.targetGraphic = plate;
                button.spriteState = new SpriteState { highlightedSprite = hot, selectedSprite = hot, pressedSprite = pressed, disabledSprite = idle };
                TMP_Text label = b.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    UIStyle labelStyle = label.GetComponent<UIStyle>(); if (labelStyle != null) Object.DestroyImmediate(labelStyle);
                    RectTransform r = label.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
                    r.offsetMin = new Vector2(24f, 12f); r.offsetMax = new Vector2(-24f, -20f); // centred on the plate under the snow cap
                    label.alignment = TextAlignmentOptions.Center; label.enableAutoSizing = true; label.fontSizeMin = 20f; label.fontSizeMax = 30f;
                    label.fontStyle = FontStyles.Bold; label.characterSpacing = 2f; label.color = Color.white; label.margin = Vector4.zero;
                    label.textWrappingMode = TextWrappingModes.NoWrap; if (outlined != null) label.fontSharedMaterial = outlined;
                }
                MenuButtonJuice juice = b.GetComponent<MenuButtonJuice>(); if (juice == null) juice = b.gameObject.AddComponent<MenuButtonJuice>();
                juice.Configure(label, Color.white, new Color(1f, 0.95f, 0.78f));
            }
            screen.ConfigureStack(stack, stackTop, stackStep);
        }

        // ribbon headings start clear of the ribbon's notched end
        private static void PolishRibbonTitles(Transform menus)
        {
            foreach (Transform screen in menus)
            {
                if (screen.Find("TitleRibbon") == null) continue;
                TMP_Text title = screen.Find("Title")?.GetComponent<TMP_Text>();
                if (title != null) title.margin = new Vector4(30f, title.margin.y, title.margin.z, title.margin.w);
            }
        }

        // ------------------------------------------------------------------------------------------- combat
        private static void PolishCombatFeedback(Transform rig, Material outlined)
        {
            Transform hit = FindDeep(rig, "CombatHit"); // the floating damage numbers already show every hit
            if (hit != null)
            {
                CombatHUD hud = rig.GetComponentInChildren<CombatHUD>(true);
                if (hud != null) { SerializedObject s = new SerializedObject(hud); s.FindProperty("hit").objectReferenceValue = null; s.ApplyModifiedPropertiesWithoutUndo(); }
                Object.DestroyImmediate(hit.gameObject);
            }
            Transform popups = FindDeep(rig, "DamagePopups"); if (popups == null) return;
            foreach (TMP_Text label in popups.GetComponentsInChildren<TMP_Text>(true))
            {
                if (outlined != null) label.fontSharedMaterial = outlined;
                label.fontSize = 40f; label.rectTransform.sizeDelta = new Vector2(240f, 70f); label.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        private static void PolishCreatures(GameObject generated, GameBalanceSO balance)
        {
            Material sprite = StrikeWarningMaterial();
            foreach (WildlifeFSM fauna in generated.GetComponentsInChildren<WildlifeFSM>(true))
            {
                Transform model = fauna.transform.Find("CreatureModel"); if (model == null) continue;
                Renderer[] all = model.GetComponentsInChildren<Renderer>(true);
                System.Collections.Generic.List<Renderer> skins = new System.Collections.Generic.List<Renderer>(all.Length);
                float top = 0f;
                foreach (Renderer r in all)
                {
                    if (!(r is SkinnedMeshRenderer) && !(r is MeshRenderer)) continue;
                    skins.Add(r); top = Mathf.Max(top, r.bounds.max.y - fauna.transform.position.y);
                }
                Transform old = fauna.transform.Find("StrikeWarning"); if (old != null) Object.DestroyImmediate(old.gameObject);
                GameObject warning = new GameObject("StrikeWarning"); warning.transform.SetParent(fauna.transform, false);
                SpriteRenderer badge = warning.AddComponent<SpriteRenderer>(); badge.sprite = UIPolishAssets.StrikeWarning; badge.sortingOrder = 50;
                if (sprite != null) badge.sharedMaterial = sprite;
                Transform marker = new SerializedObject(fauna).FindProperty("marker")?.objectReferenceValue is GameObject m ? m.transform : null;
                float height = marker != null ? marker.localPosition.y + 0.6f : Mathf.Max(1.2f, top + 0.6f);
                warning.transform.localPosition = new Vector3(0f, height, 0f); warning.transform.localScale = Vector3.one * 0.5f;
                warning.SetActive(false);
                CreatureHitReaction reaction = fauna.GetComponent<CreatureHitReaction>(); if (reaction == null) reaction = fauna.gameObject.AddComponent<CreatureHitReaction>();
                reaction.Configure(balance, fauna, model, skins.ToArray(), warning.transform);
            }
        }

        private static Material StrikeWarningMaterial()
        {
            const string path = Constants.ProjectRoot + "/Materials/UI/StrikeWarning.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"); if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;
            System.IO.Directory.CreateDirectory(Constants.ProjectRoot + "/Materials/UI");
            material = new Material(shader) { name = "StrikeWarning" };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // ------------------------------------------------------------------------------------------- strings
        private static void AddPolishStrings()
        {
            LocalizationTableSO table = AssetDatabase.LoadAssetAtPath<LocalizationTableSO>(UIBuilder.StringsPath);
            SerializedObject s = new SerializedObject(table); SerializedProperty e = s.FindProperty("entries");
            SetEntry(e, SurvivalInteractionController.LootPrompt, "E / X: recoger botín", "E / X: pick up loot");
            SetEntry(e, "skill.learn", "Mantén para aprender", "Hold to learn");
            SetEntry(e, "skill.graph_help",
                "Aprende cada rama en orden. Mantén pulsado un nodo (o Aprender) hasta llenar la barra para desbloquearlo. Solo junto al altar.",
                "Learn each branch in order. Hold a node (or Learn) until its bar fills to unlock it. Only at the shrine.");
            Tut(e, "tutorial.level", "¡Puntos de Resonancia!",
                "Subiste de nivel y ganaste Puntos de Resonancia. Ve al Santuario de Resonancia del pueblo y pulsa E para abrir el árbol de habilidades. Mantén pulsada una habilidad hasta llenar la barra para aprenderla: cada rama se aprende en orden, de arriba abajo.",
                "Resonance Points!",
                "You levelled up and earned Resonance Points. Go to the Resonance Shrine in the village and press E to open the skill tree. Hold a skill until its bar fills to learn it: each branch is learned in order, top to bottom.",
                "[E] Santuario", "[E] Shrine");
            SetEntry(e, "tutorial.level.caps", "E=Santuario|Mantener=Aprender|Rama=En orden", "E=Shrine|Hold=Learn|Branch=In order");
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(table);
        }
    }
}
