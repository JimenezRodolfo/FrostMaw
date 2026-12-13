using System.IO;
using Abyss.Core;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Abyss.EditorTools
{
    /// <summary>Polish pass art made by code (Sprites/UI/Polish): cartoon title-menu buttons with a snow cap and thick black
    /// outline (matching the FROSTMAW logo), a gold selection halo, a shade for the title film and the creature strike
    /// warning; plus outlined TextMeshPro material presets. Anti-aliased signed-distance shapes, idempotent.</summary>
    public static class UIPolishAssets
    {
        private const string SpriteFolder = Constants.ProjectRoot + "/Sprites/UI/Polish/";
        private const string MaterialFolder = Constants.ProjectRoot + "/Materials/UI/";
        /// <summary>Title logo supplied by the user (transparent PNG).</summary>
        public const string LogoPath = Constants.ProjectRoot + "/Sprites/UI/Logo/frostmaw_logo.png";
        private static readonly Color Outline = new Color(0.04f, 0.04f, 0.07f, 1f);
        private static readonly Color Snow = new Color(0.95f, 0.98f, 1f, 1f), SnowShade = new Color(0.74f, 0.86f, 0.97f, 1f);

        /// <summary>Idle title button.</summary>
        public static Sprite MenuButton => Load("menu_button.png");
        /// <summary>Hovered / selected title button.</summary>
        public static Sprite MenuButtonHot => Load("menu_button_hot.png");
        /// <summary>Pressed title button.</summary>
        public static Sprite MenuButtonPressed => Load("menu_button_pressed.png");
        /// <summary>Gold halo behind the selected inventory cell.</summary>
        public static Sprite GlowRing => Load("glow_ring.png");
        /// <summary>Vertical shade that darkens the bottom of the title film.</summary>
        public static Sprite Shade => Load("menu_shade.png");
        /// <summary>Red "!" shown over a creature winding up a bite.</summary>
        public static Sprite StrikeWarning => Load("strike_warning.png");
        /// <summary>Plain white fill sprite.</summary>
        public static Sprite Solid => Load("solid.png");
        /// <summary>Title logo.</summary>
        public static Sprite Logo => AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);

        private static bool ensured;
        private static Sprite Load(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder + file);

        /// <summary>Writes every sprite (and fixes the logo import). Safe to run on every build.</summary>
        public static void Ensure()
        {
            if (ensured && File.Exists(SpriteFolder + "solid.png")) return; // once per editor session (the batch builders call it twice)
            ensured = true;
            Directory.CreateDirectory(SpriteFolder); Directory.CreateDirectory(MaterialFolder);
            Save(ButtonTexture(new Color(0.22f, 0.33f, 0.5f), new Color(0.1f, 0.15f, 0.27f), 0f), "menu_button.png", new Vector4(52f, 34f, 52f, 46f));
            Save(ButtonTexture(new Color(1f, 0.7f, 0.26f), new Color(0.82f, 0.38f, 0.1f), 0f), "menu_button_hot.png", new Vector4(52f, 34f, 52f, 46f));
            Save(ButtonTexture(new Color(0.86f, 0.52f, 0.18f), new Color(0.6f, 0.26f, 0.07f), 4f), "menu_button_pressed.png", new Vector4(52f, 34f, 52f, 46f));
            Save(GlowTexture(), "glow_ring.png", Vector4.zero);
            Save(ShadeTexture(), "menu_shade.png", Vector4.zero);
            Save(WarningTexture(), "strike_warning.png", Vector4.zero);
            Texture2D solid = New(8, 8); for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) solid.SetPixel(x, y, Color.white); Save(solid, "solid.png", new Vector4(2f, 2f, 2f, 2f));
            if (File.Exists(LogoPath)) Import(LogoPath, Vector4.zero, true);
        }

        /// <summary>A copy of the font's material with a hard dark outline (and a drop for big numbers).</summary>
        public static Material OutlinedText(TMP_FontAsset font, string name, float width, bool drop)
        {
            string path = MaterialFolder + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (font == null || font.material == null) return material;
            if (material == null) { material = new Material(font.material); AssetDatabase.CreateAsset(material, path); }
            else { material.shader = font.material.shader; material.CopyPropertiesFromMaterial(font.material); }
            material.EnableKeyword("OUTLINE_ON"); material.SetFloat("_OutlineWidth", width); material.SetColor("_OutlineColor", Outline);
            material.SetFloat("_FaceDilate", width * 0.5f);
            if (drop)
            {
                material.EnableKeyword("UNDERLAY_ON"); material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.75f));
                material.SetFloat("_UnderlayOffsetX", 0.55f); material.SetFloat("_UnderlayOffsetY", -0.65f); material.SetFloat("_UnderlayDilate", width); material.SetFloat("_UnderlaySoftness", 0f);
            }
            else material.DisableKeyword("UNDERLAY_ON");
            EditorUtility.SetDirty(material);
            return material;
        }

        // ------------------------------------------------------------------------------------------- textures
        // rounded plate, thick black rim, hard drop shadow, vertical gradient body, wavy snow cap with an inked edge
        private static Texture2D ButtonTexture(Color top, Color bottom, float sink)
        {
            const int w = 512, h = 152; const float radius = 36f, rim = 7f;
            float left = 6f, right = w - 6f, lower = 16f - sink * 0.5f, upper = h - 8f - sink;
            Texture2D t = New(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float d = RoundedRect(px, py, left, lower, right, upper, radius);                  // inside distance
                    float shadow = RoundedRect(px, py, left + 2f, lower - 9f + sink, right + 2f, upper - 9f + sink, radius);
                    Color c = Color.clear;
                    float sa = Mathf.Clamp01(shadow + 0.5f) * 0.6f * (1f - sink / 8f);
                    if (sa > 0f) c = new Color(0f, 0f, 0f, sa);
                    float a = Mathf.Clamp01(d + 0.5f);
                    if (a <= 0f) { t.SetPixel(x, y, c); continue; }
                    Color body;
                    if (d < rim) body = Outline;
                    else
                    {
                        float v = Mathf.InverseLerp(lower + rim, upper - rim, py);
                        body = Color.Lerp(bottom, top, Mathf.SmoothStep(0f, 1f, v));
                        body *= 1f + (Hash(x / 3, y / 3) - 0.5f) * 0.035f; body.a = 1f;
                        if (py < lower + rim + 9f) body = Color.Lerp(body, bottom * 0.7f, 0.5f);                // shaded underside
                        float wave = 21f + 4.5f * Mathf.Sin(px * 0.075f) + 2.5f * Mathf.Sin(px * 0.21f + 1.3f) + 3f * Mathf.Max(0f, Mathf.Sin(px * 0.043f + 2f)) * 2f;
                        float snowEdge = upper - rim - wave;                                                     // lower boundary of the cap
                        if (py > snowEdge + 2.2f) body = Color.Lerp(SnowShade, Snow, Mathf.InverseLerp(snowEdge, upper - rim, py));
                        else if (py > snowEdge - 1.4f) body = Outline;                                           // inked edge under the snow
                        else if (py > snowEdge - 6f) body = Color.Lerp(body, body * 0.72f, 0.6f);                // the cap's shadow on the plate
                        body.a = 1f;
                        float aa = Mathf.Clamp01(d - rim + 0.5f); body = Color.Lerp(Outline, body, aa);           // smooth rim edge
                    }
                    Color o = Color.Lerp(c, body, a); o.a = Mathf.Max(c.a, a);
                    t.SetPixel(x, y, o);
                }
            return t;
        }

        private static Texture2D GlowTexture()
        {
            const int size = 160; Texture2D t = New(size, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size * 0.5f, dy = y + 0.5f - size * 0.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Exp(-Mathf.Pow((r - 62f) / 9f, 2f)), halo = Mathf.Exp(-Mathf.Pow((r - 62f) / 18f, 2f)) * 0.55f;
                    float a = Mathf.Clamp01(Mathf.Max(ring, halo)) * Mathf.Clamp01((size * 0.5f - r) / 6f);
                    t.SetPixel(x, y, new Color(1f, 0.83f, 0.36f, a));
                }
            return t;
        }

        private static Texture2D ShadeTexture()
        {
            const int w = 8, h = 256; Texture2D t = New(w, h);
            for (int y = 0; y < h; y++)
            {
                float v = y / (h - 1f); // 0 bottom, 1 top
                float a = Mathf.Lerp(0.62f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.75f, v)));
                for (int x = 0; x < w; x++) t.SetPixel(x, y, new Color(0.02f, 0.03f, 0.06f, a));
            }
            return t;
        }

        // round red badge, thick black outline, white "!" (bar + dot)
        private static Texture2D WarningTexture()
        {
            const int size = 128; Texture2D t = New(size, size);
            Color red = new Color(0.93f, 0.2f, 0.12f), redDark = new Color(0.66f, 0.08f, 0.05f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f, dx = px - 64f, dy = py - 64f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    float d = 60f - r; float a = Mathf.Clamp01(d + 0.5f);
                    if (a <= 0f) { t.SetPixel(x, y, Color.clear); continue; }
                    Color c = d < 8f ? Outline : Color.Lerp(redDark, red, Mathf.InverseLerp(10f, 118f, py));
                    if (d >= 8f) c = Color.Lerp(Outline, c, Mathf.Clamp01(d - 8f + 0.5f));
                    float bar = Capsule(px, py, 64f, 52f, 64f, 98f, 9.5f), dot = 9.5f - Mathf.Sqrt((px - 64f) * (px - 64f) + (py - 31f) * (py - 31f));
                    float mark = Mathf.Max(bar, dot);
                    if (mark > -3.5f) c = Color.Lerp(c, Outline, Mathf.Clamp01(mark + 3.5f + 0.5f));   // inked rim of the mark
                    if (mark > 0f) c = Color.Lerp(c, Color.white, Mathf.Clamp01(mark + 0.5f));
                    c.a = a; t.SetPixel(x, y, c);
                }
            return t;
        }

        // ------------------------------------------------------------------------------------------- shapes
        private static float RoundedRect(float px, float py, float x0, float y0, float x1, float y1, float r)
        {
            float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f, hx = (x1 - x0) * 0.5f - r, hy = (y1 - y0) * 0.5f - r;
            float qx = Mathf.Abs(px - cx) - hx, qy = Mathf.Abs(py - cy) - hy;
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f);
            return r - outside; // > 0 inside
        }

        private static float Capsule(float px, float py, float ax, float ay, float bx, float by, float r)
        {
            float vx = bx - ax, vy = by - ay, wx = px - ax, wy = py - ay;
            float t = Mathf.Clamp01((wx * vx + wy * vy) / (vx * vx + vy * vy));
            float dx = wx - vx * t, dy = wy - vy * t;
            return r - Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static float Hash(int x, int y)
        {
            unchecked { int n = x * 374761393 + y * 668265263; n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffff) / 65535f; }
        }

        private static Texture2D New(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false);

        private static void Save(Texture2D texture, string file, Vector4 border)
        {
            string path = SpriteFolder + file;
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Import(path, border, false);
        }

        private static void Import(string path, Vector4 border, bool mipmaps)
        {
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.spriteBorder = border;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = mipmaps; importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }
    }
}
