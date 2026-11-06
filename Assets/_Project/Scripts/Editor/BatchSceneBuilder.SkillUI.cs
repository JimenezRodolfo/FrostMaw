using Abyss.Core;
using Abyss.Player;
using Abyss.Systems;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static void BuildSkillPresentation(GameObject generated, Transform player, SkillTreeManager skills, GameBalanceSO balance, UIThemeSO theme)
        {
            GameObject rig = player.parent.gameObject;
            player.gameObject.AddComponent<SkillShrineInteraction>().Configure(skills, AssetDatabase.LoadAssetAtPath<InputActionAsset>(UIBuilder.ActionsPath));
            UIManager manager = rig.GetComponent<UIManager>(); Transform parent = rig.transform.Find("Menus/SafeArea");
            Image backdrop = UIBuilder.CreatePanel("SkillBackdrop", parent, theme); PresentationStretch(backdrop.rectTransform); backdrop.gameObject.SetActive(false);
            Image panel = UIBuilder.CreatePanel("SkillTree", parent, theme); RectTransform rect = panel.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f; rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(1800f, 960f);
            panel.gameObject.AddComponent<UIFitWithinParent>().Configure((RectTransform)parent, rect.sizeDelta);
            CanvasGroup group = panel.gameObject.AddComponent<CanvasGroup>(); SkillTreeUI screen = panel.gameObject.AddComponent<SkillTreeUI>();
            TMP_Text title = DynamicShopLabel("Title", panel.transform, theme, 30f, -20f, 1100f, 45f); title.text = string.Empty;
            title.gameObject.AddComponent<UILocalizedLabel>().Configure("skill.title", title);
            TMP_Text counter = DynamicShopLabel("Resonance", panel.transform, theme, 1270f, -20f, 480f, 45f);
            TMP_Text help = DynamicShopLabel("Help", panel.transform, theme, 30f, -80f, 1720f, 65f); help.fontSize = 23f;
            help.gameObject.AddComponent<UILocalizedLabel>().Configure("skill.graph_help", help);
            Image[] links = new Image[12]; SkillNodeView[] nodes = new SkillNodeView[15];
            for (int branch = 0; branch < 3; branch++)
            {
                float x = 30f + branch * 580f;
                TMP_Text heading = DynamicShopLabel("Branch_" + branch, panel.transform, theme, x, -155f, 550f, 45f);
                heading.fontSize = 27f; heading.alignment = TextAlignmentOptions.Center; heading.gameObject.AddComponent<UILocalizedLabel>().Configure("skill.branch." + branch, heading);
                for (int rank = 0; rank < 4; rank++)
                {
                    Image edge = UIBuilder.CreatePanel("Prerequisite_" + branch + "_" + rank, panel.transform, theme);
                    Place(edge.rectTransform, x + 269f, -290f - rank * 112f, 12f, 22f); edge.raycastTarget = false; UnityEngine.Object.DestroyImmediate(edge.GetComponent<UIStyle>());
                    links[branch * 4 + rank] = edge;
                }
                for (int rank = 0; rank < 5; rank++)
                {
                    int index = branch * 5 + rank;
                    Button button = UIBuilder.CreateButton("Node_" + index, panel.transform, theme, string.Empty);
                    Place((RectTransform)button.transform, x, -200f - rank * 112f, 550f, 90f);
                    TMP_Text label = button.GetComponentInChildren<TMP_Text>(); UnityEngine.Object.DestroyImmediate(label.GetComponent<UILocalizedLabel>());
                    UnityEngine.Object.DestroyImmediate(label.GetComponent<UIStyle>()); label.enableAutoSizing = true; label.fontSizeMin = 19f; label.fontSizeMax = 26f;
                    Image frame = button.GetComponent<Image>(); UnityEngine.Object.DestroyImmediate(frame.GetComponent<UIStyle>());
                    nodes[index] = button.gameObject.AddComponent<SkillNodeView>(); nodes[index].Configure(screen, index, button, label, frame);
                }
            }
            TMP_Text detail = DynamicShopLabel("SkillDetail", panel.transform, theme, 30f, -775f, 1710f, 105f); detail.fontSize = 23f;
            Button learn = UIBuilder.CreateButton("Learn", panel.transform, theme, "skill.learn"); Place((RectTransform)learn.transform, 30f, -890f, 550f, 55f);
            Button close = UIBuilder.CreateButton("Close", panel.transform, theme, "ui.close"); Place((RectTransform)close.transform, 1210f, -890f, 550f, 55f);
            for (int i = 0; i < nodes.Length; i++)
            {
                int branch = i / 5, rank = i % 5;
                Navigation nav = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnUp = rank > 0 ? nodes[i - 1].Button : close,
                    selectOnDown = rank < 4 ? nodes[i + 1].Button : learn,
                    selectOnLeft = branch > 0 ? nodes[i - 5].Button : close,
                    selectOnRight = branch < 2 ? nodes[i + 5].Button : learn };
                nodes[i].Button.navigation = nav;
            }
            learn.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = nodes[4].Button, selectOnRight = close, selectOnLeft = close, selectOnDown = nodes[0].Button };
            close.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = nodes[14].Button, selectOnLeft = learn, selectOnRight = learn, selectOnDown = nodes[10].Button };
            // hold-to-learn: a gold bar fills over the held tile (or Learn); a click only inspects
            UIPolishAssets.Ensure();
            for (int i = 0; i < nodes.Length; i++) nodes[i].ConfigureHold(HoldFill(nodes[i].transform, 9f));
            SkillLearnHold hold = learn.gameObject.AddComponent<SkillLearnHold>(); hold.Configure(screen, HoldFill(learn.transform, 5f)); screen.ConfigureHold(hold);
            screen.Configure(group, nodes[0].gameObject); screen.ConfigureSkills(skills, manager, theme, nodes, links, counter, detail, learn, close, backdrop.gameObject);
            // Store an internal-reference template; scene services are always bound by this builder.
            screen.ConfigureSkills(null, null, theme, nodes, links, counter, detail, learn, close, null);
            panel.GetComponent<UIFitWithinParent>().Configure(null, rect.sizeDelta);
            PrefabUtility.SaveAsPrefabAsset(panel.gameObject, Constants.UiPrefabFolder + "/SkillTree.prefab");
            panel.GetComponent<UIFitWithinParent>().Configure((RectTransform)parent, rect.sizeDelta);
            screen.ConfigureSkills(skills, manager, theme, nodes, links, counter, detail, learn, close, backdrop.gameObject);
            AddScreen(manager, screen); screen.Hide();
            Camera view = rig.GetComponentInChildren<Camera>(true);
            GameObject marker = new GameObject("ShrineMarker", typeof(RectTransform), typeof(Canvas)); marker.transform.SetParent(skills.Shrine, false);
            marker.transform.localPosition = Vector3.up * 1.7f; marker.transform.localScale = Vector3.one * 0.004f;
            ((RectTransform)marker.transform).sizeDelta = new Vector2(850f, 90f);
            Canvas canvas = marker.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = view; canvas.sortingOrder = Constants.WorldCanvasOrder;
            TMP_Text shrineLabel = UIBuilder.CreateLabel("Title", marker.transform, theme, "skill.shrine"); PresentationStretch(shrineLabel.rectTransform); shrineLabel.alignment = TextAlignmentOptions.Center;
            marker.AddComponent<WorldNpcMarker>().Configure(view, shrineLabel, "skill.shrine");
            BuildDamageFeedback(rig, player, view.transform, balance, theme);
        }
        private static void BuildDamageFeedback(GameObject rig, Transform player, Transform view, GameBalanceSO balance, UIThemeSO theme)
        {
            Transform parent = rig.transform.Find("Overlays/SafeArea");
            Image flash = UIBuilder.CreatePanel("DamageFlash", parent, theme); PresentationStretch(flash.rectTransform);
            UnityEngine.Object.DestroyImmediate(flash.GetComponent<UIStyle>()); UnityEngine.Object.DestroyImmediate(flash.GetComponent<Outline>()); flash.raycastTarget = false; flash.color = Color.clear;
            GameObject direction = new GameObject("IncomingHitDirection", typeof(RectTransform), typeof(CanvasGroup)); direction.transform.SetParent(parent, false);
            RectTransform bearing = (RectTransform)direction.transform; bearing.anchorMin = bearing.anchorMax = bearing.pivot = Vector2.one * 0.5f; bearing.sizeDelta = new Vector2(400f, 400f);
            CanvasGroup visibility = direction.GetComponent<CanvasGroup>(); visibility.alpha = 0f; visibility.interactable = visibility.blocksRaycasts = false;
            for (int i = 0; i < 2; i++)
            {
                Image arm = UIBuilder.CreatePanel("ArrowArm_" + i, direction.transform, theme); UnityEngine.Object.DestroyImmediate(arm.GetComponent<UIStyle>());
                arm.rectTransform.anchorMin = arm.rectTransform.anchorMax = Vector2.one * 0.5f;
                arm.rectTransform.anchoredPosition = new Vector2(i == 0 ? -12f : 12f, 205f); arm.rectTransform.sizeDelta = new Vector2(34f, 10f);
                arm.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 35f : -35f); arm.raycastTarget = false; arm.color = theme.Warning;
            }
            flash.gameObject.AddComponent<DamageFeedbackUI>().Configure(balance, theme, flash, bearing, visibility, player, view, rig.GetComponentInChildren<EnvironmentFeedback>(true));
        }
    }
}
