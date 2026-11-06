using Abyss.Core;
using Abyss.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Abyss.EditorTools
{
    public static partial class BatchSceneBuilder
    {
        private static GameObject BuildTargetMarker(Transform actor, MonoBehaviour receiver, string nameKey, float maximum, Transform view, UIThemeSO theme)
        {
            GameObject root = new GameObject("TargetMarker", typeof(RectTransform), typeof(Canvas)); root.transform.SetParent(actor, false);
            root.transform.localPosition = Vector3.up * 2.5f; root.transform.localScale = Vector3.one * 0.004f; ((RectTransform)root.transform).sizeDelta = new Vector2(440f, 100f);
            Canvas canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.sortingOrder = Constants.WorldCanvasOrder; canvas.worldCamera = view.GetComponent<Camera>();
            TMP_Text name = UIBuilder.CreateLabel("Species", root.transform, theme, nameKey); Place(name.rectTransform, 0f, 0f, 440f, 40f); name.alignment = TextAlignmentOptions.Center; name.fontSize = 27f;
            Image back = UIBuilder.CreatePanel("HealthBack", root.transform, theme); Place(back.rectTransform, 20f, -45f, 400f, 28f);
            Image fill = SurvivalFill("Health", back.transform, theme, 0f, 0f, 400f, 28f);
            TMP_Text value = DynamicShopLabel("HealthValue", back.transform, theme, 0f, 0f, 400f, 28f); value.fontSize = 22f; value.alignment = TextAlignmentOptions.Center;
            Object.DestroyImmediate(value.GetComponent<UIStyle>()); value.color = theme.Panel;
            root.AddComponent<CombatTargetMarker>().Configure(receiver, view, fill, value, maximum); return root;
        }
    }
}
