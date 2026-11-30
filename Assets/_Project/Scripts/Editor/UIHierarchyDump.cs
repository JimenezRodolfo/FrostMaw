using System.IO;
using System.Text;
using Abyss.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Abyss.EditorTools
{
    /// <summary>Writes the generated UI hierarchy of the Batch 7 scene to a text file (layout reference for UI work).</summary>
    public static class UIHierarchyDump
    {
        private const string OutFile = "Tools/Validation/ui_hierarchy.txt";

        /// <summary>Batchmode entry point.</summary>
        public static void Run()
        {
            EditorSceneManager.OpenScene(BatchSceneBuilder.Batch7ScenePath, OpenSceneMode.Single);
            UIManager manager = Object.FindAnyObjectByType<UIManager>(FindObjectsInactive.Include);
            StringBuilder sb = new StringBuilder();
            foreach (string root in new[] { "HUD", "Overlays", "Menus" })
            {
                Transform canvas = manager.transform.Find(root);
                if (canvas == null) continue;
                sb.AppendLine("== " + root + " order " + canvas.GetComponent<Canvas>().sortingOrder + " mode " + canvas.GetComponent<Canvas>().renderMode);
                Write(canvas, sb, 0, root == "Menus" ? 2 : 3);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(OutFile));
            File.WriteAllText(OutFile, sb.ToString());
            EditorApplication.Exit(0);
        }

        private static void Write(Transform t, StringBuilder sb, int depth, int maxDepth)
        {
            RectTransform r = t as RectTransform;
            sb.Append(' ', depth * 2).Append(t.name);
            if (!t.gameObject.activeSelf) sb.Append(" [off]");
            if (r != null) sb.Append(" @").Append(r.anchorMin.x.ToString("0.#")).Append(',').Append(r.anchorMin.y.ToString("0.#")).Append(" pos ").Append(Mathf.RoundToInt(r.anchoredPosition.x)).Append(',').Append(Mathf.RoundToInt(r.anchoredPosition.y)).Append(" size ").Append(Mathf.RoundToInt(r.sizeDelta.x)).Append('x').Append(Mathf.RoundToInt(r.sizeDelta.y));
            foreach (Component c in t.GetComponents<MonoBehaviour>())
                if (c != null && !(c is Image) && !(c is Outline) && !(c is UIStyle) && !(c is LayoutElement) && !(c is TMP_Text) && !(c is UILocalizedLabel)) sb.Append(" <").Append(c.GetType().Name).Append('>');
            if (t.TryGetComponent(out UILocalizedLabel _) && t.TryGetComponent(out TMP_Text label)) sb.Append(" \"").Append(label.text.Replace('\n', ' ').Substring(0, Mathf.Min(38, label.text.Length))).Append('"');
            sb.AppendLine();
            if (depth >= maxDepth) return;
            for (int i = 0; i < t.childCount; i++) Write(t.GetChild(i), sb, depth + 1, maxDepth);
        }
    }
}
