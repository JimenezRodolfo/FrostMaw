using System.IO;
using Abyss.Core;
using Abyss.Systems;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools
{
    public static partial class SOGenerators
    {
        /// <summary>Axe tools, weakest first.</summary>
        public static readonly string[] AxeIds = { "improvised_axe", "axe" };

        /// <summary>Axes, choppable tree definitions, finite resource nodes and floating creature drops. Idempotent:
        /// new assets are created once, the finite/floating rules are re-applied on every run.</summary>
        [MenuItem("Tools/Abyss/Generate Frontier Data")]
        public static void GenerateFrontierData()
        {
            GameBalanceSO balance = EnsureBalance();
            ItemDataSO wood = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "wood.asset");
            ItemDataSO quartz = AssetDatabase.LoadAssetAtPath<ItemDataSO>(ItemsPath + "quartz.asset");
            ToolItemSO improvised = Item<ToolItemSO>("improvised_axe", 1.4f, balance.AxeDurability * 0.6f);
            SetNew(improvised, s => { s.FindProperty("toolKind").enumValueIndex = (int)ToolKind.Axe; s.FindProperty("tier").intValue = 1; });
            ToolItemSO axe = Item<ToolItemSO>("axe", 1.8f, balance.AxeDurability);
            SetNew(axe, s => { s.FindProperty("toolKind").enumValueIndex = (int)ToolKind.Axe; s.FindProperty("tier").intValue = 2; });
            Recipe("improvised_axe", improvised, 1, CraftingStation.Backpack, new Ingredient { item = wood, amount = 2 }, new Ingredient { item = quartz, amount = 2 });
            Recipe("axe", axe, 1, CraftingStation.City, new Ingredient { item = wood, amount = 4 }, new Ingredient { item = quartz, amount = 5 });
            // trees: swings per unit scale, axe tier, wood per swing
            TreeNode("tree_sapling", wood, 1, 2, 1);
            TreeNode("tree_pine", wood, 1, 4, 1);
            TreeNode("tree_blossom", wood, 1, 4, 1);
            TreeNode("tree_frost", wood, 2, 5, 2); // frozen hard wood wants a real axe
            TreeNode("tree_giant", wood, 2, 8, 2); // the jungle giants too
            // nothing is endless: rocks, ores and plants break when used up and never refill
            Finite("quartz", 6, ResourceBreakKind.Rock); Finite("relic", 3, ResourceBreakKind.Rock); Finite("crystal", 5, ResourceBreakKind.Rock);
            Finite("crystal_shard", 4, ResourceBreakKind.Rock); Finite("chitin", 5, ResourceBreakKind.Rock);
            for (int i = 1; i <= 6; i++) Finite("layer_" + i + "_relic", 3, ResourceBreakKind.Rock);
            Finite("wood", 6, ResourceBreakKind.Wood); Finite("resin", 4, ResourceBreakKind.Wood);
            Finite("herb", 3, ResourceBreakKind.Plant); Finite("water", 6, ResourceBreakKind.Plant); Finite("meat", 4, ResourceBreakKind.Plant);
            // creature loot floats over the body and is picked up by walking through it
            FloatingDrop("corpse_meat", 0); FloatingDrop("corpse_pelt", 1); FloatingDrop("corpse_crystal", 2); FloatingDrop("corpse_apex", 3);
            BindAxeIcons(improvised, axe);
            EnsureOffer("merchant", axe, 30);
            newlyCreated.Clear(); EditorUtility.SetDirty(balance); AssetDatabase.SaveAssets();
        }

        private static void TreeNode(string id, ItemDataSO wood, int tier, int swings, int yield)
        {
            ResourceNodeSO node = EnsureAsset<ResourceNodeSO>(NodesPath + id + ".asset");
            SerializedObject s = new SerializedObject(node);
            s.FindProperty("drop").objectReferenceValue = wood; s.FindProperty("requiredTool").enumValueIndex = (int)ToolKind.Axe;
            s.FindProperty("minimumTier").intValue = tier; s.FindProperty("charges").intValue = swings; s.FindProperty("dropAmount").intValue = yield;
            s.FindProperty("respawnSeconds").floatValue = 0f; s.FindProperty("promptKey").stringValue = "survival.chop";
            s.FindProperty("durabilityMultiplier").floatValue = 1f; s.FindProperty("breakKind").enumValueIndex = (int)ResourceBreakKind.Wood;
            if (s.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(node);
        }

        private static void Finite(string id, int charges, ResourceBreakKind kind)
        {
            ResourceNodeSO node = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(NodesPath + id + ".asset");
            if (node == null) return;
            SerializedObject s = new SerializedObject(node);
            s.FindProperty("charges").intValue = charges; s.FindProperty("respawnSeconds").floatValue = 0f;
            s.FindProperty("breakKind").enumValueIndex = (int)kind;
            if (s.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(node);
        }

        private static void FloatingDrop(string id, int rarity)
        {
            ResourceNodeSO node = AssetDatabase.LoadAssetAtPath<ResourceNodeSO>(NodesPath + id + ".asset");
            if (node == null) return;
            SerializedObject s = new SerializedObject(node);
            s.FindProperty("floatingDrop").boolValue = true; s.FindProperty("rarity").intValue = rarity;
            s.FindProperty("requiredTool").enumValueIndex = (int)ToolKind.None; s.FindProperty("promptKey").stringValue = "survival.gather";
            if (s.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(node);
        }

        private static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

        /// <summary>Appends one offer to a trader catalogue when it is not listed yet.</summary>
        private static void EnsureOffer(string traderId, ItemDataSO item, int price)
        {
            TraderDefinitionSO trader = AssetDatabase.LoadAssetAtPath<TraderDefinitionSO>(TradersPath + traderId + ".asset");
            if (trader == null || item == null) return;
            SerializedObject s = new SerializedObject(trader);
            SerializedProperty offers = s.FindProperty("offers");
            for (int i = 0; i < offers.arraySize; i++) if (offers.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue == item) return;
            offers.arraySize++;
            SerializedProperty offer = offers.GetArrayElementAtIndex(offers.arraySize - 1);
            offer.FindPropertyRelative("item").objectReferenceValue = item;
            offer.FindPropertyRelative("amount").intValue = 1; offer.FindPropertyRelative("price").intValue = price;
            s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(trader);
        }

        /// <summary>64x64 pixel axe icons (placeholder art drawn in code: handle, head, edge and a black outline).</summary>
        private static void BindAxeIcons(ToolItemSO improvised, ToolItemSO axe)
        {
            string folder = Constants.ProjectRoot + "/Sprites/Icons/";
            Directory.CreateDirectory(folder);
            Sprite Make(string id, Color head, Color edge, Color handle, bool lashed)
            {
                string path = folder + "icon_tool_" + id + ".png";
                if (!File.Exists(path))
                {
                    Texture2D t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                    Color[] px = new Color[64 * 64];
                    void Put(int x, int y, Color c) { if (x >= 0 && x < 64 && y >= 0 && y < 64) px[y * 64 + x] = c; }
                    for (int i = 0; i < 40; i++) for (int w = -2; w <= 2; w++) Put(14 + i + w / 2, 10 + i + (w + 2) / 2 - 1, Shade(handle, w == 2 ? 0.7f : 1f)); // diagonal haft
                    for (int y = 0; y < 22; y++) for (int x = 0; x < 18; x++) // head on the upper end, blade facing up-left
                    {
                        float u = x / 17f, v = y / 21f;
                        bool inside = u > 0.15f && v > 0.08f + (1f - u) * 0.12f && v < 0.92f - (1f - u) * 0.12f;
                        if (!inside) continue;
                        Put(30 + x - y / 3, 36 + y - x / 2, u > 0.78f ? edge : Shade(head, 0.85f + 0.15f * v));
                    }
                    if (lashed) for (int i = 0; i < 6; i++) Put(40 + i, 44 - i, new Color(0.75f, 0.6f, 0.35f));
                    Color ink = new Color(0.05f, 0.04f, 0.04f, 1f);
                    Color[] outlined = (Color[])px.Clone();
                    for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                    {
                        if (px[y * 64 + x].a > 0.5f) continue;
                        bool near = false;
                        for (int dy = -1; dy <= 1 && !near; dy++) for (int dx = -1; dx <= 1; dx++)
                        { int nx = x + dx, ny = y + dy; if (nx >= 0 && nx < 64 && ny >= 0 && ny < 64 && px[ny * 64 + nx].a > 0.5f) { near = true; break; } }
                        if (near) outlined[y * 64 + x] = ink;
                    }
                    t.SetPixels(outlined); t.Apply();
                    File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                }
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            void Bind(ItemDataSO item, Sprite sprite)
            {
                if (item == null || sprite == null || item.Icon == sprite) return;
                SerializedObject s = new SerializedObject(item); s.FindProperty("icon").objectReferenceValue = sprite;
                s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(item);
            }
            Bind(improvised, Make("improvised_axe", new Color(0.62f, 0.66f, 0.72f), new Color(0.85f, 0.9f, 0.95f), new Color(0.5f, 0.33f, 0.18f), true));
            Bind(axe, Make("axe", new Color(0.45f, 0.5f, 0.58f), new Color(0.95f, 0.97f, 1f), new Color(0.42f, 0.24f, 0.12f), false));
        }
    }
}
