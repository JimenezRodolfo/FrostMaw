using System.IO;
using Abyss.Core;
using Abyss.Systems;
using Abyss.UI;
using UnityEditor;
using UnityEngine;
namespace Abyss.EditorTools
{
    /// <summary>Deterministic code-generated training assets; final art remains in Batch 7.</summary>
    public static class PlaceholderAssets
    {
        private const string Folder = Constants.ProjectRoot + "/Sprites/Placeholders/";
        private const string MeshFolder = Constants.ProjectRoot + "/Models/Placeholders/";
        private const int IconSize = 64;
        /// <summary>Thickness of the shared rim slab, used to meet shaft walls without coplanar tops.</summary>
        public const float RimThickness = 1f;
        /// <summary>Assigns distinct 64x64 point-filtered placeholder sprites while preserving custom artwork.</summary>
        public static void BindIcons(UIThemeSO theme)
        {
            Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            GeneratedIconBindings.BindAvailable();
            string[] ids = AssetDatabase.FindAssets("t:ItemDataSO", new[] { SOGenerators.ItemsPath.TrimEnd('/'), SOGenerators.ArmorPath.TrimEnd('/') });
            for (int i = 0; i < ids.Length; i++)
            {
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(ids[i]));
                string current = AssetDatabase.GetAssetPath(item.Icon);
                if (item.Icon != null && !current.Contains("unity_builtin") && current != "Resources/unity_builtin_extra" && !current.StartsWith(Folder)) continue;
                Sprite icon = Icon(item, theme); SerializedObject s = new SerializedObject(item); s.FindProperty("icon").objectReferenceValue = icon;
                s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(item);
            }
        }
        private static Sprite Icon(ItemDataSO item, UIThemeSO theme)
        {
            string path = Folder + "icon_" + item.ItemId + ".asset";
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path); if (existing != null) return existing;
            Color[] pixels = new Color[IconSize * IconSize]; Color metal = theme.Text, wood = Color.Lerp(theme.Trail, theme.Panel, 0.45f);
            Color blue = theme.LayerAccent(1), green = theme.LayerAccent(2), red = theme.Warning;
            System.Action<int, int, int, int, Color> rect = (x, y, w, h, c) => { for (int py = y; py < y + h; py++) for (int px = x; px < x + w; px++) Put(pixels, px, py, c); };
            System.Action<Vector2, Vector2, float, Color> line = (a, b, radius, c) =>
            {
                for (int y = 3; y < 61; y++) for (int x = 3; x < 61; x++)
                { Vector2 p = new Vector2(x, y); Vector2 d = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1f, d.sqrMagnitude)); if ((p - a - d * t).sqrMagnitude <= radius * radius) Put(pixels, x, y, c); }
            };
            string id = item.ItemId;
            if (item is ArmorItemSO armor)
            {
                Color cloth = armor.Tier == 0 ? theme.Trail : theme.LayerAccent(armor.Tier);
                switch (armor.Slot)
                {
                    case EquipmentSlot.Head: rect(14, 17, 36, 34, cloth); rect(20, 50, 24, 6, metal); rect(23, 22, 18, 21, theme.Panel); rect(13, 14, 38, 7, metal); break;
                    case EquipmentSlot.Torso: rect(19, 10, 26, 40, cloth); rect(9, 27, 12, 22, cloth); rect(43, 27, 12, 22, cloth); rect(28, 42, 8, 11, theme.Panel); rect(30, 10, 4, 30, metal); break;
                    case EquipmentSlot.Legs: rect(16, 41, 32, 13, cloth); rect(16, 10, 13, 35, cloth); rect(35, 10, 13, 35, cloth); rect(16, 43, 32, 4, metal); break;
                    case EquipmentSlot.Boots: rect(10, 23, 16, 29, cloth); rect(10, 10, 22, 17, cloth); rect(35, 23, 16, 29, cloth); rect(35, 10, 23, 17, cloth); rect(9, 9, 24, 5, metal); rect(34, 9, 25, 5, metal); break;
                    default: rect(11, 15, 18, 27, cloth); rect(35, 15, 18, 27, cloth); rect(24, 28, 8, 15, cloth); rect(32, 28, 8, 15, cloth); rect(11, 10, 18, 7, metal); rect(35, 10, 18, 7, metal); break;
                }
            }
            else if (id.Contains("pickaxe")) { line(new Vector2(18, 10), new Vector2(42, 51), 4f, wood); line(new Vector2(10, 43), new Vector2(48, 53), 5f, metal); line(new Vector2(48, 53), new Vector2(55, 39), 3f, metal); }
            else if (id == "knife" || id == "spear") { line(new Vector2(16, 9), new Vector2(43, 45), id == "knife" ? 5f : 3f, wood); Diamond(pixels, 44, 46, id == "knife" ? 10 : 7, 13, metal); }
            else if (id == "wood") { line(new Vector2(14, 14), new Vector2(48, 41), 7f, wood); line(new Vector2(15, 27), new Vector2(44, 51), 6f, theme.Trail); }
            else if (id == "herb") { line(new Vector2(32, 10), new Vector2(32, 51), 3f, green); Diamond(pixels, 21, 27, 12, 8, green); Diamond(pixels, 43, 39, 12, 8, green); Diamond(pixels, 30, 51, 8, 9, theme.Accent); }
            else if (id == "quartz") { Diamond(pixels, 25, 32, 15, 24, theme.LayerAccent(4)); Diamond(pixels, 44, 27, 11, 17, blue); line(new Vector2(22, 23), new Vector2(25, 49), 2f, metal); }
            else if (id == "water" || id == "antidote") { rect(18, 12, 28, 32, id == "water" ? blue : green); rect(25, 43, 14, 10, metal); rect(24, 52, 16, 5, wood); rect(22, 18, 5, 20, metal); }
            else if (id == "raw_meat" || id == "cooked_meat") { Diamond(pixels, 29, 35, 19, 18, id == "raw_meat" ? red : wood); line(new Vector2(39, 24), new Vector2(51, 12), 4f, metal); }
            else if (id == "torch") { rect(27, 8, 10, 30, wood); Diamond(pixels, 32, 44, 14, 16, red); Diamond(pixels, 32, 42, 7, 10, theme.Trail); }
            else if (id == "piton") { line(new Vector2(13, 49), new Vector2(47, 15), 4f, metal); rect(12, 44, 19, 8, wood); line(new Vector2(18, 50), new Vector2(12, 54), 4f, metal); }
            else if (id == "bandage") { rect(12, 20, 40, 24, metal); rect(27, 22, 10, 20, red); rect(22, 27, 20, 10, red); }
            else if (id == "wolf_pelt") { rect(18, 17, 28, 32, wood); Diamond(pixels, 23, 50, 9, 9, metal); Diamond(pixels, 43, 50, 9, 9, metal); Diamond(pixels, 32, 17, 18, 10, wood); }
            else if (id == "repair_kit") { rect(12, 13, 40, 34, wood); rect(24, 46, 16, 6, metal); rect(28, 19, 8, 22, metal); rect(21, 26, 22, 8, metal); }
            else { Diamond(pixels, 32, 32, 23, 25, theme.Trail); Diamond(pixels, 32, 32, 13, 15, theme.LayerAccent(4)); rect(29, 24, 6, 16, metal); }
            Color[] outlined = (Color[])pixels.Clone();
            for (int y = 0; y < IconSize; y++) for (int x = 0; x < IconSize; x++)
            {
                if (pixels[y * IconSize + x].a > 0f) continue;
                for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++)
                    if ((uint)(x + dx) < IconSize && (uint)(y + dy) < IconSize && pixels[(y + dy) * IconSize + x + dx].a > 0f) outlined[y * IconSize + x] = theme.Outline;
            }
            return SaveSprite(path, IconSize, outlined);
        }
        private static void Put(Color[] p, int x, int y, Color c) { if ((uint)x < IconSize && (uint)y < IconSize) p[y * IconSize + x] = c; }
        private static void Diamond(Color[] pixels, int cx, int cy, int rx, int ry, Color color)
        { for (int y = cy - ry; y <= cy + ry; y++) for (int x = cx - rx; x <= cx + rx; x++) if (Mathf.Abs((float)(x - cx) / rx) + Mathf.Abs((float)(y - cy) / ry) <= 1f) Put(pixels, x, y, color); }
        private static Sprite SaveSprite(string path, int size, Color[] pixels)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)); AssetDatabase.Refresh();
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = Path.GetFileNameWithoutExtension(path) + "_texture", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels(pixels); texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size); sprite.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(sprite, path); AssetDatabase.AddObjectToAsset(texture, sprite); return sprite;
        }
        /// <summary>Creates a transparent-center frost edge sprite without external bitmap dependencies.</summary>
        public static Sprite FrostSprite()
        {
            string path = Folder + "frost_edge.asset"; Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path); if (sprite != null) return sprite;
            const int size = 128; Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            { float edge = Mathf.Max(Mathf.Abs(x / (size - 1f) * 2f - 1f), Mathf.Abs(y / (size - 1f) * 2f - 1f)); float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.65f, 1f, edge)); pixels[y * size + x] = new Color(1f, 1f, 1f, alpha); }
            return SaveSprite(path, size, pixels);
        }
        /// <summary>Creates a soft circular breath particle alpha mask.</summary>
        public static Sprite BreathSprite()
        {
            string path = Folder + "breath_mask.asset"; Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path); if (existing != null) return existing;
            const int size = 32; Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            { float radius = new Vector2(x / (size - 1f) * 2f - 1f, y / (size - 1f) * 2f - 1f).magnitude; pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - radius), 2f)); }
            return SaveSprite(path, size, pixels);
        }
        /// <summary>Updates a flat-shaded annular wedge with exact shared boundaries, avoiding intersecting rim boxes.</summary>
        public static Mesh RimMesh(float radius, int sides)
        {
            Directory.CreateDirectory(MeshFolder); AssetDatabase.Refresh();
            string path = MeshFolder + "hub_rim_wedge.asset"; Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { mesh = new Mesh { name = "HubRimWedge" }; AssetDatabase.CreateAsset(mesh, path); } else mesh.Clear();
            float half = Mathf.PI / sides; float inner = radius / Mathf.Cos(half), outer = (radius + 10f) / Mathf.Cos(half);
            Vector3 a = new Vector3(-Mathf.Sin(half) * inner, 0f, Mathf.Cos(half) * inner), b = new Vector3(Mathf.Sin(half) * inner, 0f, Mathf.Cos(half) * inner);
            Vector3 c = new Vector3(-Mathf.Sin(half) * outer, 0f, Mathf.Cos(half) * outer), d = new Vector3(Mathf.Sin(half) * outer, 0f, Mathf.Cos(half) * outer);
            Vector3 down = Vector3.down * RimThickness;
            mesh.vertices = new[] { a,c,d,b, a+down,b+down,d+down,c+down, a,b,b+down,a+down, c,c+down,d+down,d, a,a+down,c+down,c, b,d,d+down,b+down };
            int[] triangles = new int[36]; for (int i = 0; i < 6; i++) { int v = i * 4, t = i * 6; triangles[t] = v; triangles[t+1] = v+1; triangles[t+2] = v+2; triangles[t+3] = v; triangles[t+4] = v+2; triangles[t+5] = v+3; }
            mesh.triangles = triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds(); EditorUtility.SetDirty(mesh); return mesh;
        }
    }
}
