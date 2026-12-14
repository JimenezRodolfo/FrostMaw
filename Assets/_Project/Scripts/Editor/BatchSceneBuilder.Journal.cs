using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static readonly Color TabIdle = new Color(0.82f, 0.76f, 0.66f, 1f), TabSelected = new Color(1f, 0.86f, 0.56f, 1f);
        private static readonly string[] RibbonlessMenus = { "GameFlow", "DebugConsole" }; // the title screen keeps its big two-line title

        /// <summary>Last interface pass: every menu screen becomes a page of the delver's journal (opaque parchment, leather
        /// tabs, brass slots, crimson title ribbons over a dark map-table backdrop). The HUD keeps its own theme. Idempotent.</summary>
        private static void BuildJournalInterface(GameObject generated, UIThemeSO baseTheme)
        {
            UIThemeSO journal = UIJournalAssets.EnsureTheme(baseTheme);
            Transform rig = generated.GetComponentInChildren<UIManager>(true).transform, menus = rig.Find("Menus/SafeArea");
            Material ink = baseTheme.Font != null ? baseTheme.Font.material : null; // plain glyphs: no glow or underlay on paper
            foreach (Transform child in menus)
            {
                if (child.name.EndsWith("Backdrop")) { JournalBackdrop(child); continue; }
                JournalScreen(child, journal, baseTheme, ink);
            }
            Transform tooltip = rig.Find("Overlays/SafeArea/TooltipUI");
            if (tooltip != null) JournalScreen(tooltip, journal, baseTheme, ink);
        }

        // the title film is a child of FlowBackdrop and draws over it: the map table only shows on pause and death
        private static void JournalBackdrop(Transform backdrop)
        {
            Image image = backdrop.GetComponent<Image>(); if (image == null) return;
            UIStyle style = image.GetComponent<UIStyle>(); if (style != null) Object.DestroyImmediate(style);
            image.sprite = UIJournalAssets.Backdrop; image.type = Image.Type.Simple; image.preserveAspect = false;
            image.color = Color.white; image.material = null; image.raycastTarget = true; // fully opaque: the menu hides the world
        }

        private static void JournalScreen(Transform screen, UIThemeSO journal, UIThemeSO glass, Material ink)
        {
            foreach (Image image in screen.GetComponentsInChildren<Image>(true)) // hand-built pieces without a style still carry glass sprites
            {
                Material material = image.material;
                if (material != null && (material == glass.GlassMaterial || material == glass.VeilMaterial)) image.material = null; // styled icons too
                if (image.GetComponent<UIStyle>() != null) continue;
                Sprite sprite = image.sprite;
                if (sprite != null && sprite == glass.PanelSprite) { image.sprite = journal.PanelSprite; image.type = Image.Type.Sliced; }
                else if (sprite != null && (sprite == glass.CellSprite || sprite == glass.IconFrame)) { image.sprite = journal.CellSprite; image.type = Image.Type.Sliced; }
                else if (sprite != null && sprite == glass.SlotSprite) { image.sprite = journal.SlotSprite; image.type = Image.Type.Simple; }
            }
            foreach (UIStyle style in screen.GetComponentsInChildren<UIStyle>(true))
            {
                style.Retheme(journal);
                if (style.StyleRole == UIStyle.Role.Veil) { Image veil = style.GetComponent<Image>(); if (veil != null) { veil.material = null; } }
                style.Apply();
            }
            foreach (Selectable selectable in screen.GetComponentsInChildren<Selectable>(true))
            {
                ColorBlock colors = selectable.colors;
                colors.normalColor = Color.white; colors.highlightedColor = TabSelected; colors.selectedColor = TabSelected;
                colors.pressedColor = new Color(0.86f, 0.7f, 0.46f, 1f); colors.disabledColor = new Color(0.72f, 0.68f, 0.62f, 1f);
                colors.colorMultiplier = 1f; colors.fadeDuration = 0.08f; selectable.colors = colors;
            }
            foreach (MonoBehaviour behaviour in screen.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null || behaviour is UIStyle) continue;
                SerializedObject s = new SerializedObject(behaviour); bool changed = false;
                SerializedProperty theme = s.FindProperty("theme");
                if (theme != null && theme.propertyType == SerializedPropertyType.ObjectReference && theme.objectReferenceValue is UIThemeSO) { theme.objectReferenceValue = journal; changed = true; }
                foreach ((string field, Color value) in new[] { ("idle", TabIdle), ("selected", TabSelected), ("tabIdle", TabIdle), ("tabSelected", TabSelected) })
                {
                    SerializedProperty color = s.FindProperty(field);
                    if (color != null && color.propertyType == SerializedPropertyType.Color) { color.colorValue = value; changed = true; }
                }
                if (changed) s.ApplyModifiedPropertiesWithoutUndo();
            }
            foreach (TMP_Text text in screen.GetComponentsInChildren<TMP_Text>(true))
            {
                if (!OnPaper(text.transform, screen)) continue;
                UIStyle style = text.GetComponent<UIStyle>(); if (style != null) Object.DestroyImmediate(style); // explicit ink colours from here on
                text.color = InkFor(text);
                if (ink != null && text.font == journal.Font) text.fontSharedMaterial = ink;
            }
            if (System.Array.IndexOf(RibbonlessMenus, screen.name) < 0) TitleRibbon(screen);
            else { TMP_Text title = screen.Find("Title")?.GetComponent<TMP_Text>(); if (title != null) title.color = UIJournalAssets.Crimson; }
        }

        // text sits on a page when a page, tab or slot is behind it in its own hierarchy
        private static bool OnPaper(Transform text, Transform screen)
        {
            for (Transform t = text; t != null; t = t.parent)
            {
                UIStyle style = t.GetComponent<UIStyle>(); Image image = t.GetComponent<Image>();
                if (image != null && style != null && (style.StyleRole == UIStyle.Role.Panel || style.StyleRole == UIStyle.Role.Cell || style.StyleRole == UIStyle.Role.Slot)) return true;
                if (t == screen) break;
            }
            return false;
        }

        // light glass-era colours turn into journal inks, keeping their meaning
        private static Color InkFor(TMP_Text text)
        {
            Color c = text.color;
            float luminance = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
            if (luminance < 0.45f) return c; // already dark
            Color.RGBToHSV(c, out float hue, out float saturation, out _);
            if (saturation > 0.45f)
            {
                if (hue < 0.04f || hue > 0.94f) return new Color(0.68f, 0.14f, 0.08f, c.a); // warnings
                if (hue < 0.17f) return ((text.fontStyle & FontStyles.Bold) != 0 && text.fontSize >= 30f ? UIJournalAssets.Crimson : UIJournalAssets.AccentInk) * new Color(1f, 1f, 1f, c.a);
                return Color.Lerp(c, UIJournalAssets.Ink, 0.6f);
            }
            return (luminance > 0.86f ? UIJournalAssets.Ink : UIJournalAssets.Sepia) * new Color(1f, 1f, 1f, c.a);
        }

        // a crimson ribbon across the top of the page behind the title (and anything else on that line)
        private static void TitleRibbon(Transform screen)
        {
            RectTransform panel = screen as RectTransform, title = screen.Find("Title") as RectTransform;
            Transform old = screen.Find("TitleRibbon"); if (old != null) Object.DestroyImmediate(old.gameObject);
            if (panel == null || title == null) return;
            TMP_Text titleText = title.GetComponent<TMP_Text>();
            if (screen.GetComponent<LayoutGroup>() != null) { if (titleText != null) titleText.color = UIJournalAssets.Crimson; return; } // laid-out titles keep a crimson heading
            Vector3[] corners = new Vector3[4]; title.GetWorldCorners(corners);
            float top = panel.InverseTransformPoint(corners[1]).y, bottom = panel.InverseTransformPoint(corners[0]).y;
            float margin = 10f, ribbonTop = top + margin - panel.rect.yMax, height = top - bottom + margin * 2f;
            if (-ribbonTop > 120f) { if (titleText != null) titleText.color = UIJournalAssets.Crimson; return; } // the title is not at the top of the page
            GameObject go = new GameObject("TitleRibbon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(screen, false); go.transform.SetSiblingIndex(title.GetSiblingIndex());
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            Image ribbon = go.GetComponent<Image>(); ribbon.sprite = UIJournalAssets.Ribbon; ribbon.type = Image.Type.Sliced; ribbon.raycastTarget = false;
            RectTransform r = ribbon.rectTransform; r.anchorMin = new Vector2(0f, 1f); r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0f, Mathf.Min(0f, ribbonTop)); r.sizeDelta = new Vector2(-36f, height);
            // everything written on the ribbon's line becomes light
            foreach (Transform child in screen)
            {
                if (!(child is RectTransform rect) || child.GetComponent<TMP_Text>() == null) continue;
                rect.GetWorldCorners(corners);
                float middle = (panel.InverseTransformPoint(corners[1]).y + panel.InverseTransformPoint(corners[0]).y) * 0.5f;
                if (middle > bottom - margin && middle < top + margin)
                    child.GetComponent<TMP_Text>().color = child == title ? UIJournalAssets.Cream : new Color(1f, 0.85f, 0.55f);
            }
        }
    }
}
